using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Aula0.Interaction;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Estacionamiento infinito del Nivel 7. El mundo se divide en bloques de <see cref="ParkingKit.chunkSize"/> m que solo
    /// existen cerca del jugador: al acercarse se generan y al alejarse se reciclan (los autos, islas, palmeras y luminarias
    /// se reutilizan; no se crean ni destruyen). Cada bloque se genera de forma determinista con la semilla de la visita y
    /// sus coordenadas, así que volver a un lugar lo encuentra igual, pero cada visita al nivel es distinta.
    ///
    /// Además: zonas (normal, anómala, escasa), columnas con calles y alamedas de palmeras que no terminan, piezas especiales
    /// (plaza de la fuente de la UTEZ, fuentes rotas…), NavMesh reconstruido en segundo plano alrededor del jugador, luces en
    /// tiempo real solo para las luminarias cercanas (las demás: halo y charco de luz falso) y la colocación de la salida.
    /// La niebla oculta el borde: el jugador nunca ve dónde termina lo generado.
    /// </summary>
    [DefaultExecutionOrder(-1000)] // el NavMesh debe existir antes de que arranquen los guardias
    public class ParkingWorld : MonoBehaviour
    {
        public static ParkingWorld Instance { get; private set; }

        [SerializeField] ParkingKit kit;
        [Tooltip("-1 = semilla nueva en cada visita. Un valor fijo repite el mismo estacionamiento (pruebas y capturas).")]
        [SerializeField] int fixedSeed = -1;
        [Tooltip("Dónde empieza el jugador: el área inicial se genera alrededor antes del primer fotograma.")]
        [SerializeField] Vector3 initialCenter;
        [Tooltip("Radio (en bloques) en el que se generan bloques.")]
        [SerializeField] float loadRadius = 3.1f;
        [Tooltip("Radio (en bloques) a partir del cual se reciclan.")]
        [SerializeField] float unloadRadius = 3.9f;
        [Tooltip("Halos de luminarias más allá de los bloques generados (desactivado: el horizonte queda oscuro).")]
        [SerializeField] bool distantHalos;
        [Tooltip("Radio (en bloques) de los halos lejanos (solo luz, sin objetos).")]
        [SerializeField] int farHaloRadius = 6;
        [Range(0f, 0.5f)] [SerializeField] float setPieceChance = 0.14f;
        [Tooltip("Probabilidad de que una camioneta (SUV) intacta sea escondite. 1 = todas: regla fácil de aprender para el jugador.")]
        [Range(0f, 1f)] [SerializeField] float suvHideChance = 1f;

        [Header("NavMesh")]
        [SerializeField] float navExtent = 80f;
        [SerializeField] float navRebuildDistance = 14f;

        [Header("Luces cercanas (tiempo real)")]
        [SerializeField] int roadLights = 16;
        [SerializeField] int pathLights = 12;
        [SerializeField] float roadIntensity = 120f;
        [SerializeField] float pathIntensity = 20f;
        [SerializeField] float glowIntensity = 32f;

        [Header("Bruma")]
        [SerializeField] Color mistColor = new Color(0.46f, 0.55f, 0.72f);
        [SerializeField] int mistCardsPerChunk = 26;

        const int None = int.MinValue, StartPiece = -1, ExitPiece = -2;
        const int SubWhite = 0, SubYellow = 1, SubCrack = 2, SubOil = 3, SubBlob = 4, SubGlow = 5;

        public int Seed { get; private set; }
        public bool IsReady { get; private set; }
        public float ChunkSize => kit != null ? kit.chunkSize : 34f;
        public int LoadedChunkCount => chunks.Count;
        public int TotalBuilt { get; private set; }
        public bool HasExit => exitChunk.HasValue;
        public Vector3 ExitPoint { get; private set; }
        public bool ExitLoaded => exitChunk.HasValue && chunks.ContainsKey(exitChunk.Value);
        public bool IsLoaded(Vector2Int c) => chunks.ContainsKey(c);
        /// <summary>Lo que más tardó en generarse un bloque (ms) y el promedio (pruebas de rendimiento).</summary>
        public float MaxBuildMs { get; private set; }
        public float AvgBuildMs => TotalBuilt > 0 ? (float)(buildMsTotal / TotalBuilt) : 0f;
        double buildMsTotal;
        public IReadOnlyList<CarLights> ExitAvenue => exitAvenue;
        /// <summary>Atenuación global de las luminarias (temblor de la secuencia de salida).</summary>
        public float LightDim { get; set; } = 1f;

        public struct GuideCar
        {
            public CarLights lights;
            public long key;
        }

        class CarRef { public long key; public CarLights lights; public bool guide; }

        class Chunk
        {
            public Vector2Int c;
            public GameObject root;
            public string kind = "hileras";
            public bool anomalous;
            public readonly List<(GameObject go, GameObject prefab)> pooled = new List<(GameObject, GameObject)>();
            public readonly List<CarRef> cars = new List<CarRef>();
            public readonly List<LampMarker> lamps = new List<LampMarker>();
            public readonly List<SignatureAnchor> anchors = new List<SignatureAnchor>();
            public readonly List<Mesh> meshes = new List<Mesh>();
            public readonly List<Vector4> bumps = new List<Vector4>();
            public readonly List<(Vector3 pos, Color color)> tailHalos = new List<(Vector3, Color)>();
            public readonly List<HideSpot> hides = new List<HideSpot>();
        }

        class CarParts
        {
            public MeshFilter filter;
            public MeshRenderer renderer;
            public BoxCollider lower, cabin;
            public CarLights lights;
            public GameObject anchor;
            public Transform hidePoint, exitPoint;
            public HideSpot hide;
            public CarHuntTarget hunt;
        }

        /// <summary>Cajón reservado para uno de los autos únicos del objetivo de los autos (<see cref="CarHunt"/>).</summary>
        struct HuntStall { public int target, kind; }

        readonly Dictionary<long, HuntStall> huntStalls = new Dictionary<long, HuntStall>();
        readonly Dictionary<int, long> huntKeys = new Dictionary<int, long>();
        readonly HashSet<int> huntFound = new HashSet<int>();
        readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();
        readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
        readonly Dictionary<GameObject, CarParts> carParts = new Dictionary<GameObject, CarParts>();
        readonly HashSet<long> litCars = new HashSet<long>();
        readonly Dictionary<Vector2Int, (int piece, int rot)> forced = new Dictionary<Vector2Int, (int, int)>();
        readonly List<CarLights> exitAvenue = new List<CarLights>();
        Vector2Int? exitChunk;
        Transform worldRoot, poolRoot;
        Vector3[] islandHeads;
        float[] pieceWeights;

        // ---------------------------------------------------------------------------------------------------------
        // Ciclo de vida
        // ---------------------------------------------------------------------------------------------------------
        void Awake()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            Begin(fixedSeed >= 0 ? fixedSeed : Mathf.Abs(Environment.TickCount ^ (int)(DateTime.Now.Ticks & 0x7FFFFFFF)) % 1000000);
            GenerateAround(initialCenter, loadRadius);
            BuildNavMeshNow(initialCenter);
            CreateLightPool();
            RebuildFarHalos(ToChunk(initialCenter));
            IsReady = true;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (navInstance.valid) navInstance.Remove();
            Shader.SetGlobalFloat(HaloDimId, 0f);
            ClearAll();
        }

        /// <summary>Empieza un mundo nuevo con esa semilla (borra lo generado).</summary>
        public void Begin(int seed)
        {
            ClearAll();
            Seed = seed;
            forced.Clear();
            litCars.Clear();
            ClearHunt();
            exitChunk = null;
            exitAvenue.Clear();
            forced[Vector2Int.zero] = (StartPiece, 0);
            if (worldRoot == null)
            {
                worldRoot = new GameObject("Mundo").transform;
                worldRoot.SetParent(transform, false);
                poolRoot = new GameObject("Reserva").transform;
                poolRoot.SetParent(transform, false);
                poolRoot.gameObject.SetActive(false);
            }
            // Cabezas de la luminaria de las islas (para los halos lejanos sin instanciar nada).
            var heads = new List<Vector3>();
            var marker = kit.island != null ? kit.island.GetComponentInChildren<LampMarker>(true) : null;
            if (marker != null)
                foreach (var h in marker.heads) heads.Add(kit.island.transform.InverseTransformPoint(marker.transform.TransformPoint(h)));
            islandHeads = heads.ToArray();
            pieceWeights = new float[kit.setPieces != null ? kit.setPieces.Length : 0];
            for (int i = 0; i < pieceWeights.Length; i++)
            {
                var sp = kit.setPieces[i] != null ? kit.setPieces[i].GetComponent<ParkingSetPiece>() : null;
                pieceWeights[i] = sp != null ? sp.weight : 1f;
            }
        }

        /// <summary>Genera de inmediato todos los bloques dentro del radio (al cargar y en las herramientas del editor).</summary>
        public void GenerateAround(Vector3 center, float radiusChunks)
        {
            var pc = ToChunk(center);
            int r = Mathf.CeilToInt(radiusChunks);
            for (int dx = -r; dx <= r; dx++)
                for (int dz = -r; dz <= r; dz++)
                {
                    var c = new Vector2Int(pc.x + dx, pc.y + dz);
                    if (!chunks.ContainsKey(c) && ChunkDistance(c, center) <= radiusChunks) BuildChunk(c);
                }
        }

        /// <summary>Recicla todo lo generado.</summary>
        public void ClearAll()
        {
            foreach (var ch in new List<Chunk>(chunks.Values)) Unload(ch);
            chunks.Clear();
            if (farHalos != null) { Kill(farHalos); farHalos = null; }
        }

        /// <summary>
        /// Borra todo lo generado, incluida la reserva de objetos y el NavMesh (herramientas del editor: la escena se guarda
        /// sin estacionamiento, que se genera al jugar).
        /// </summary>
        public void Teardown()
        {
            ClearAll();
            RemoveNavMesh();
            pools.Clear();
            carParts.Clear();
            forced.Clear();
            ClearHunt();
            exitChunk = null;
            exitAvenue.Clear();
            if (worldRoot != null) Kill(worldRoot.gameObject);
            if (poolRoot != null) Kill(poolRoot.gameObject);
            if (lightRoot != null) Kill(lightRoot.gameObject);
            lightRoot = null;
            roadPool.Clear(); pathPool.Clear();
            worldRoot = poolRoot = null;
            lastHaloChunk = new Vector2Int(int.MinValue, int.MinValue);
            IsReady = false;
        }

        Vector3 Focus()
        {
            var p = PlayerRoot.Instance;
            return p != null ? p.transform.position : initialCenter;
        }

        void Update()
        {
            if (!IsReady) return;
            Vector3 focus = Focus();
            var pc = ToChunk(focus);

            // Reciclar lo que quedó lejos.
            List<Chunk> far = null;
            foreach (var ch in chunks.Values)
                if (ChunkDistance(ch.c, focus) > unloadRadius) (far ??= new List<Chunk>()).Add(ch);
            if (far != null) { foreach (var ch in far) { Unload(ch); chunks.Remove(ch.c); } navDirty = true; }

            // Generar el bloque faltante más cercano (uno por fotograma, para no trabar).
            int r = Mathf.CeilToInt(loadRadius);
            Vector2Int? best = null; float bestD = float.MaxValue;
            for (int dx = -r; dx <= r; dx++)
                for (int dz = -r; dz <= r; dz++)
                {
                    var c = new Vector2Int(pc.x + dx, pc.y + dz);
                    if (chunks.ContainsKey(c)) continue;
                    float d = ChunkDistance(c, focus);
                    if (d <= loadRadius && d < bestD) { bestD = d; best = c; }
                }
            if (best.HasValue) { BuildChunk(best.Value); navDirty = true; }

            if (pc != lastHaloChunk) RebuildFarHalos(pc);

            Vector3 flat = new Vector3(focus.x - navCenter.x, 0f, focus.z - navCenter.z);
            if ((navDirty && !best.HasValue) || flat.magnitude > navRebuildDistance) UpdateNavMeshAsync(focus);

            UpdateLights(focus);
        }

        // ---------------------------------------------------------------------------------------------------------
        // Coordenadas, hash y zonas
        // ---------------------------------------------------------------------------------------------------------
        public Vector2Int ToChunk(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x / ChunkSize), Mathf.RoundToInt(p.z / ChunkSize));
        public Vector3 Center(Vector2Int c) => new Vector3(c.x * ChunkSize, 0f, c.y * ChunkSize);
        float ChunkDistance(Vector2Int c, Vector3 p) => new Vector2(c.x * ChunkSize - p.x, c.y * ChunkSize - p.z).magnitude / ChunkSize;

        uint Hash(int x, int z, int salt)
        {
            unchecked
            {
                uint h = (uint)Seed * 0x9E3779B1u + 0x632BE5ABu;
                h ^= (uint)x * 0x85EBCA77u; h = (h << 13) | (h >> 19);
                h ^= (uint)z * 0xC2B2AE3Du; h = (h << 17) | (h >> 15);
                h ^= (uint)salt * 0x27D4EB2Fu;
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
                return h;
            }
        }

        float H01(int x, int z, int salt) => (Hash(x, z, salt) & 0xFFFFFF) / 16777216f;

        float Zone(int cx, int cz)
        {
            float fx = cx / 4f, fz = cz / 4f;
            int x0 = Mathf.FloorToInt(fx), z0 = Mathf.FloorToInt(fz);
            float tx = fx - x0, tz = fz - z0;
            tx = tx * tx * (3f - 2f * tx); tz = tz * tz * (3f - 2f * tz);
            float a = Mathf.Lerp(H01(x0, z0, 5), H01(x0 + 1, z0, 5), tx);
            float b = Mathf.Lerp(H01(x0, z0 + 1, 5), H01(x0 + 1, z0 + 1, 5), tx);
            return Mathf.Lerp(a, b, tz);
        }

        bool NearStart(Vector2Int c) => Mathf.Abs(c.x) <= 1 && Mathf.Abs(c.y) <= 1;
        bool IsAnomalous(Vector2Int c) => !NearStart(c) && Zone(c.x, c.y) > 0.64f;
        bool IsSparse(Vector2Int c) => !NearStart(c) && Zone(c.x, c.y) < 0.34f;
        bool IsDriveColumn(int cx) => Hash(cx, 0, 71) % 4 == 0;
        bool IsAlleyColumn(int cx) => cx != 0 && !IsDriveColumn(cx) && Hash(cx, 0, 73) % 9 == 2;

        int SetPieceAt(Vector2Int c, out int rot)
        {
            rot = 0;
            if (forced.TryGetValue(c, out var f)) { rot = f.rot; return f.piece; }
            if (NearStart(c) || pieceWeights == null || pieceWeights.Length == 0) return None;
            float v = H01(c.x, c.y, 11);
            if (v > setPieceChance) return None;
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    var n = new Vector2Int(c.x + dx, c.y + dz);
                    if (forced.ContainsKey(n)) return None;
                    if (!NearStart(n) && H01(n.x, n.y, 11) < v) return None; // la pieza más "fuerte" del vecindario gana
                }
            bool anom = IsAnomalous(c);
            float total = 0f;
            for (int i = 0; i < pieceWeights.Length; i++) if (Allowed(i, anom)) total += pieceWeights[i];
            if (total <= 0f) return None;
            float pick = H01(c.x, c.y, 12) * total;
            for (int i = 0; i < pieceWeights.Length; i++)
            {
                if (!Allowed(i, anom)) continue;
                pick -= pieceWeights[i];
                if (pick <= 0f)
                {
                    var sp = kit.setPieces[i].GetComponent<ParkingSetPiece>();
                    rot = sp == null || sp.allowRotation ? (int)(Hash(c.x, c.y, 13) % 4) : 0;
                    return i;
                }
            }
            return None;
        }

        bool Allowed(int i, bool anom)
        {
            var sp = kit.setPieces[i] != null ? kit.setPieces[i].GetComponent<ParkingSetPiece>() : null;
            return sp != null && (!sp.anomalousOnly || anom);
        }

        /// <summary>Descripción corta del bloque (para pruebas: comparar visitas).</summary>
        public string DescribeChunk(Vector2Int c)
        {
            int piece = SetPieceAt(c, out int rot);
            if (piece == StartPiece) return "inicio";
            if (piece == ExitPiece) return "salida";
            if (piece >= 0) return kit.setPieces[piece].name + "@" + rot;
            return (IsAnomalous(c) ? "anomalo" : IsSparse(c) ? "escaso" : "normal") + (IsAlleyColumn(c.x) ? "+alameda" : "") + (IsDriveColumn(c.x) ? "+calle" : "");
        }

        public string LayoutSignature(int radius)
        {
            var sb = new System.Text.StringBuilder();
            for (int x = -radius; x <= radius; x++) for (int z = -radius; z <= radius; z++) sb.Append(DescribeChunk(new Vector2Int(x, z))).Append('|');
            return sb.ToString();
        }

        // ---------------------------------------------------------------------------------------------------------
        // Reserva de objetos reciclables
        // ---------------------------------------------------------------------------------------------------------
        GameObject Get(GameObject prefab, Chunk ch)
        {
            if (!pools.TryGetValue(prefab, out var stack)) pools[prefab] = stack = new Stack<GameObject>();
            GameObject go = stack.Count > 0 ? stack.Pop() : Instantiate(prefab, poolRoot);
            go.transform.SetParent(ch.root.transform, false);
            go.SetActive(true);
            ch.pooled.Add((go, prefab));
            return go;
        }

        void Unload(Chunk ch)
        {
            foreach (var (go, prefab) in ch.pooled)
            {
                if (go == null) continue;
                go.SetActive(false);
                go.transform.SetParent(poolRoot, false);
                pools[prefab].Push(go);
            }
            ch.pooled.Clear();
            foreach (var m in ch.meshes) if (m != null) Kill(m);
            ch.meshes.Clear();
            if (ch.root != null) Kill(ch.root);
            if (exitChunk.HasValue && ch.c == exitChunk.Value) exitAvenue.Clear();
        }

        static void Kill(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        // ---------------------------------------------------------------------------------------------------------
        // Construcción de un bloque
        // ---------------------------------------------------------------------------------------------------------
        void BuildChunk(Vector2Int c)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            BuildChunkContent(c);
            watch.Stop();
            float ms = (float)watch.Elapsed.TotalMilliseconds;
            buildMsTotal += ms;
            if (Application.isPlaying && Time.frameCount > 5) MaxBuildMs = Mathf.Max(MaxBuildMs, ms);
        }

        void BuildChunkContent(Vector2Int c)
        {
            var ch = new Chunk { c = c };
            ch.root = new GameObject($"Bloque_{c.x}_{c.y}");
            ch.root.transform.SetParent(worldRoot, false);
            ch.root.transform.position = Center(c);
            ch.anomalous = IsAnomalous(c);
            var rng = new System.Random((int)(Hash(c.x, c.y, 1) & 0x7FFFFFFF));
            var deco = new Batch(6);
            var mist = new Batch(1);
            var halos = new Batch(1);
            bool ownsGround = false;

            int piece = SetPieceAt(c, out int rot);
            if (piece != None)
            {
                var prefab = piece == StartPiece ? kit.startPiece : piece == ExitPiece ? kit.exitPiece : kit.setPieces[piece];
                var go = Instantiate(prefab, Center(c), Quaternion.Euler(0f, rot * 90f, 0f), ch.root.transform);
                var sp = go.GetComponent<ParkingSetPiece>();
                ch.kind = sp != null ? sp.id : prefab.name;
                ownsGround = sp != null && sp.ownsGround;
                ch.lamps.AddRange(go.GetComponentsInChildren<LampMarker>(true));
                ch.anchors.AddRange(go.GetComponentsInChildren<SignatureAnchor>(true));
                foreach (var lamp in ch.lamps) ApplyLens(lamp);
                if (piece == ExitPiece)
                {
                    var cars = new List<CarLights>(go.GetComponentsInChildren<CarLights>(true));
                    cars.Sort((a, b) => go.transform.InverseTransformPoint(a.transform.position).z.CompareTo(go.transform.InverseTransformPoint(b.transform.position).z));
                    exitAvenue.Clear();
                    exitAvenue.AddRange(cars);
                }
                if (ch.anomalous && !ownsGround) BumpsFor(ch, rng, 1);
            }
            else
            {
                if (ch.anomalous) BumpsFor(ch, rng, 2 + rng.Next(2));
                BuildRows(ch, rng, deco, halos);
            }

            if (!ownsGround) BuildGround(ch);
            foreach (var lamp in ch.lamps)
            {
                if (!lamp.lit) continue;
                foreach (var h in lamp.heads)
                {
                    Vector3 wp = lamp.transform.TransformPoint(h);
                    halos.Billboard(wp - ch.root.transform.position - Vector3.up * 0.2f, lamp.haloSize * 0.8f, 0.006f, new Color(lamp.color.r, lamp.color.g, lamp.color.b, lamp.kind == LampMarker.Kind.Glow ? 0.2f : 0.15f));
                    if (lamp.poolRadius > 0.1f)
                    {
                        Vector3 local = wp - ch.root.transform.position;
                        float strength = lamp.kind == LampMarker.Kind.Road ? 0.55f : lamp.kind == LampMarker.Kind.Path ? 0.4f : 0.5f;
                        deco.Flat(SubGlow, new Vector3(local.x, GroundHeight(ch, local.x, local.z), local.z), lamp.poolRadius * 2f, lamp.poolRadius * 2f, 0f, new Color(lamp.color.r, lamp.color.g, lamp.color.b, strength), 0.03f);
                    }
                }
            }
            foreach (var (pos, color) in ch.tailHalos) halos.Billboard(pos - ch.root.transform.position, 0.75f, 0.02f, color);
            BuildMist(ch, rng, mist);

            // Una camioneta escondite cuya salida quedó tapada no se ofrece como escondite.
            if (ch.hides.Count > 0)
            {
                Physics.SyncTransforms();
                foreach (var h in ch.hides)
                {
                    if (h == null || h.ExitPoint == null) continue;
                    Vector3 e = h.ExitPoint.position;
                    h.enabled = !Physics.CheckCapsule(e + Vector3.up * 0.4f, e + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore);
                }
            }

            AddRenderer(ch, "Marcas", deco.ToMesh("Marcas", false, true), new[] { kit.paintWhite, kit.paintYellow, kit.crack, kit.oil, kit.blob, kit.groundGlow }, false);
            AddRenderer(ch, "Halos", halos.ToMesh("Halos", true, true, 400f), new[] { kit.halo }, false);
            AddRenderer(ch, "Bruma", mist.ToMesh("Bruma", true, true, 400f), new[] { kit.mist }, false);

            chunks[c] = ch;
            TotalBuilt++;
        }

        void AddRenderer(Chunk ch, string name, Mesh mesh, Material[] mats, bool shadows)
        {
            if (mesh == null) return;
            ch.meshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(ch.root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
        }

        Material Off(LampMarker lamp) => lamp.unlitLens != null ? lamp.unlitLens : kit.lensOff;

        void ApplyLens(LampMarker lamp)
        {
            if (lamp.lens == null) return;
            var mats = lamp.lens.sharedMaterials;
            if (lamp.lensSlot < 0 || lamp.lensSlot >= mats.Length) return;
            var want = lamp.lit ? lamp.litLens : Off(lamp);
            if (want == null || mats[lamp.lensSlot] == want) return;
            mats[lamp.lensSlot] = want;
            lamp.lens.sharedMaterials = mats;
        }

        // ---------- Suelo (con hundimientos en las zonas anómalas) ----------
        void BumpsFor(Chunk ch, System.Random rng, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float r = 3.5f + (float)rng.NextDouble() * 2.5f;
                float h = rng.NextDouble() < 0.75 ? -(0.4f + (float)rng.NextDouble() * 0.5f) : 0.25f + (float)rng.NextDouble() * 0.15f;
                // Lejos del borde del bloque para que el suelo empate con los vecinos.
                ch.bumps.Add(new Vector4(((float)rng.NextDouble() - 0.5f) * 18f, ((float)rng.NextDouble() - 0.5f) * 18f, r, h));
            }
        }

        float GroundHeight(Chunk ch, float lx, float lz)
        {
            float y = 0f;
            foreach (var b in ch.bumps)
            {
                float dx = lx - b.x, dz = lz - b.y;
                float d2 = (dx * dx + dz * dz) / (b.z * b.z);
                if (d2 < 5f) y += b.w * Mathf.Exp(-2.2f * d2);
            }
            return y;
        }

        Vector3 GroundNormal(Chunk ch, float lx, float lz)
        {
            const float e = 0.25f;
            float hx = GroundHeight(ch, lx + e, lz) - GroundHeight(ch, lx - e, lz);
            float hz = GroundHeight(ch, lx, lz + e) - GroundHeight(ch, lx, lz - e);
            return new Vector3(-hx / (2f * e), 1f, -hz / (2f * e)).normalized;
        }

        void BuildGround(Chunk ch)
        {
            var go = new GameObject("Asfalto");
            go.transform.SetParent(ch.root.transform, false);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = kit.asphalt;
            mr.lightProbeUsage = LightProbeUsage.Off;
            float S = ChunkSize, half = S * 0.5f;
            if (ch.bumps.Count == 0)
            {
                go.AddComponent<MeshFilter>().sharedMesh = kit.groundFlat;
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, -0.1f, 0f);
                bc.size = new Vector3(S, 0.2f, S);
                return;
            }
            int n = 34;
            var v = new List<Vector3>(); var nr = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float x = -half + S * i / n, z = -half + S * j / n;
                    v.Add(new Vector3(x, GroundHeight(ch, x, z), z));
                    nr.Add(GroundNormal(ch, x, z));
                    uv.Add(new Vector2((x + half) / S * 6f, (z + half) / S * 6f));
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(b);
                }
            var mesh = new Mesh { name = "AsfaltoHundido" };
            mesh.SetVertices(v); mesh.SetNormals(nr); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            ch.meshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // ---------- Hileras de cajones ----------
        void BuildRows(Chunk ch, System.Random rng, Batch deco, Batch halos)
        {
            var c = ch.c;
            bool drive = IsDriveColumn(c.x);
            bool alley = IsAlleyColumn(c.x);
            bool sparse = IsSparse(c);
            float fill = ch.anomalous ? 0.3f : sparse ? 0.12f : 0.4f; // liminal: más cajones vacíos que ocupados
            ch.kind = ch.anomalous ? "anomalo" : sparse ? "escaso" : "normal";
            int carIndex = 0;
            const float w = 2.6f, x0 = -16.9f;
            int row = 0;
            foreach (float zc in new[] { -8.5f, 8.5f })
            {
                // Algunas hileras son estacionamiento de motos (líneas amarillas), como frente a los edificios de la UTEZ.
                bool motoRow = kit.motos != null && kit.motos.Length > 0 && !ch.anomalous && !sparse && H01(c.x, c.y, 80 + row) < 0.14f;
                int lineSub = motoRow ? SubYellow : SubWhite;
                float runStart = float.NaN;
                for (int slot = 0; slot < 13; slot++)
                {
                    float xa = x0 + slot * w, xc = xa + w * 0.5f;
                    bool skip = (drive && slot <= 2) || (alley && slot >= 4 && slot <= 8);
                    bool island = slot == 6 && !alley;
                    if (skip || island)
                    {
                        if (!float.IsNaN(runStart)) { deco.Line(lineSub, new Vector3(runStart, 0, zc), new Vector3(xa, 0, zc), 0.12f, ch, this); runStart = float.NaN; }
                        if (island) Island(ch, xc, zc, row);
                        continue;
                    }
                    if (float.IsNaN(runStart)) runStart = xa;
                    deco.Line(lineSub, new Vector3(xa, 0, zc - 5f), new Vector3(xa, 0, zc + 5f), 0.12f, ch, this);
                    bool nextBreak = slot == 12 || (drive && slot + 1 <= 2) || (alley && slot + 1 >= 4 && slot + 1 <= 8) || (slot + 1 == 6 && !alley);
                    if (nextBreak)
                    {
                        deco.Line(lineSub, new Vector3(xa + w, 0, zc - 5f), new Vector3(xa + w, 0, zc + 5f), 0.12f, ch, this);
                        deco.Line(lineSub, new Vector3(runStart, 0, zc), new Vector3(xa + w, 0, zc), 0.12f, ch, this);
                        runStart = float.NaN;
                    }
                    foreach (float side in new[] { -1f, 1f })
                    {
                        if (huntStalls.Count > 0 && huntStalls.TryGetValue(CarKey(c, carIndex), out var hunt))
                            PlaceCar(ch, rng, deco, xc, zc + side * 2.5f, side, carIndex, hunt);
                        else if (motoRow) PlaceMotos(ch, rng, deco, xc, zc, side);
                        else if (rng.NextDouble() < fill) PlaceCar(ch, rng, deco, xc, zc + side * 2.5f, side, carIndex);
                        else if (sparse && rng.NextDouble() < 0.04) Vegetation(ch, rng, xc, zc + side * 2.5f);
                        carIndex++;
                    }
                }
                row++;
            }

            // Calles que cruzan (líneas amarillas a media calle) y alameda de palmeras que no termina.
            for (float x = -17f; x < 17f; x += 4f)
            {
                deco.Line(SubYellow, new Vector3(x, 0, 0f), new Vector3(x + 2f, 0, 0f), 0.13f, ch, this);
                deco.Line(SubYellow, new Vector3(x, 0, -17f + 0.02f), new Vector3(x + 2f, 0, -17f + 0.02f), 0.13f, ch, this);
            }
            if (drive) for (float z = -17f; z < 17f; z += 4f) deco.Line(SubYellow, new Vector3(-13f, 0, z), new Vector3(-13f, 0, z + 2f), 0.13f, ch, this);
            if (alley) Alley(ch, rng);

            // Grietas (más en las zonas anómalas) y, rara vez, un objeto de la universidad fuera de lugar.
            int cracks = ch.anomalous ? 9 : 3;
            for (int i = 0; i < cracks; i++)
                deco.Flat(SubCrack, new Vector3(R(rng, -16f, 16f), 0f, R(rng, -16f, 16f)), R(rng, 2f, 5f), R(rng, 2f, 5f), R(rng, 0f, 360f), Color.white, 0.012f, ch, this);
            if (kit.props != null && kit.props.Length > 0 && rng.NextDouble() < 0.07)
            {
                var prop = Get(kit.props[rng.Next(kit.props.Length)], ch);
                float px = R(rng, -12f, 12f), pz = rng.NextDouble() < 0.5 ? R(rng, -1.5f, 1.5f) : -15.5f;
                prop.transform.SetPositionAndRotation(ch.root.transform.position + new Vector3(px, GroundHeight(ch, px, pz), pz), Quaternion.Euler(0f, R(rng, 0f, 360f), 0f));
                ch.anchors.AddRange(prop.GetComponentsInChildren<SignatureAnchor>(true));
            }
        }

        static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void Island(Chunk ch, float xc, float zc, int row)
        {
            var go = Get(kit.island, ch);
            bool flip = H01(ch.c.x, ch.c.y, 30 + row) < 0.5f;
            go.transform.SetPositionAndRotation(ch.root.transform.position + new Vector3(xc, GroundHeight(ch, xc, zc), zc), Quaternion.Euler(0f, flip ? 180f : 0f, 0f));
            // Palmera (35 %), árbol de hoja ancha (35 %) o pasto solo.
            float v = H01(ch.c.x, ch.c.y, 60 + row);
            var palm = go.transform.Find("Palmera");
            if (palm != null) palm.gameObject.SetActive(v < 0.35f);
            var tree = go.transform.Find("Arbol");
            if (tree != null) tree.gameObject.SetActive(v >= 0.35f && v < 0.7f);
            foreach (var lamp in go.GetComponentsInChildren<LampMarker>(true))
            {
                lamp.lit = H01(ch.c.x, ch.c.y, 20 + row) < LampChance;
                lamp.flicker = lamp.lit && H01(ch.c.x, ch.c.y, 40 + row) < 0.06f;
                ApplyLens(lamp);
                ch.lamps.Add(lamp);
            }
            ch.anchors.AddRange(go.GetComponentsInChildren<SignatureAnchor>(false));
        }

        const float LampChance = 0.82f;

        void Palm(Chunk ch, System.Random rng, float x, float z)
        {
            if (kit.palms == null || kit.palms.Length == 0) return;
            var go = Get(kit.palms[rng.Next(kit.palms.Length)], ch);
            go.transform.SetPositionAndRotation(ch.root.transform.position + new Vector3(x, GroundHeight(ch, x, z), z), Quaternion.Euler(R(rng, -2f, 2f), R(rng, 0f, 360f), R(rng, -2f, 2f)));
            go.transform.localScale = Vector3.one * R(rng, 0.88f, 1.12f);
        }

        /// <summary>Palmera o árbol de hoja ancha en un cajón vacío (zonas escasas).</summary>
        void Vegetation(Chunk ch, System.Random rng, float x, float z)
        {
            if (kit.trees == null || kit.trees.Length == 0 || rng.NextDouble() < 0.5) { Palm(ch, rng, x, z); return; }
            var go = Get(kit.trees[rng.Next(kit.trees.Length)], ch);
            go.transform.SetPositionAndRotation(ch.root.transform.position + new Vector3(x, GroundHeight(ch, x, z), z), Quaternion.Euler(0f, R(rng, 0f, 360f), 0f));
            go.transform.localScale = Vector3.one * R(rng, 0.9f, 1.1f);
        }

        /// <summary>Dos motos por cajón (o ninguna), recargadas en su pata lateral y con el frente hacia el pasillo.</summary>
        void PlaceMotos(Chunk ch, System.Random rng, Batch deco, float xc, float zc, float side)
        {
            foreach (float dx in new[] { -0.65f, 0.65f })
            {
                if (rng.NextDouble() > 0.5) continue;
                float x = xc + dx + R(rng, -0.1f, 0.1f), z = zc + side * R(rng, 1.3f, 1.8f);
                var go = Get(kit.motos[rng.Next(kit.motos.Length)], ch);
                float yaw = (side > 0f ? 0f : 180f) + R(rng, -8f, 8f);
                go.transform.SetPositionAndRotation(ch.root.transform.position + new Vector3(x, GroundHeight(ch, x, z), z), Quaternion.Euler(0f, yaw, R(rng, 6f, 10f)));
                deco.Flat(SubBlob, new Vector3(x, GroundHeight(ch, x, z), z), 1.0f, 2.3f, yaw, new Color(0f, 0f, 0f, 0.6f), 0.02f);
            }
        }

        void Alley(Chunk ch, System.Random rng)
        {
            var seg = Get(kit.alleySegment, ch);
            seg.transform.SetPositionAndRotation(ch.root.transform.position, Quaternion.identity);
            for (int k = 0; k < 5; k++)
            {
                float z = -17f + 3.4f + k * 6.8f;
                foreach (float x in new[] { -3.25f, 3.25f })
                {
                    if ((k + (x > 0 ? 1 : 0)) % 2 == 0)
                    {
                        var p = Get(kit.palms[(k + (x > 0 ? 1 : 0)) % kit.palms.Length], ch);
                        p.transform.SetPositionAndRotation(ch.root.transform.position + new Vector3(x, 0.15f, z), Quaternion.Euler(0f, R(rng, 0f, 360f), 0f));
                        p.transform.localScale = Vector3.one * R(rng, 0.92f, 1.08f);
                    }
                    var l = Get(kit.pathLamp, ch);
                    l.transform.SetPositionAndRotation(ch.root.transform.position + new Vector3(x, 0.15f, z + 3.4f), Quaternion.Euler(0f, R(rng, 0f, 360f), 0f));
                    var lamp = l.GetComponent<LampMarker>();
                    if (lamp != null)
                    {
                        lamp.lit = H01(ch.c.x, ch.c.y, 50 + k * 2 + (x > 0 ? 1 : 0)) < 0.85f;
                        lamp.flicker = lamp.lit && rng.NextDouble() < 0.05;
                        ApplyLens(lamp);
                        ch.lamps.Add(lamp);
                    }
                }
            }
            ch.anchors.AddRange(seg.GetComponentsInChildren<SignatureAnchor>(true));
        }

        // ---------- Autos ----------
        enum Anomaly { None, Sunk, NoseDive, Floating, NoWheels, Cut, Stretched, Tiny, Tall, Upright, Crooked, Unloaded }

        CarParts Parts(GameObject go)
        {
            if (carParts.TryGetValue(go, out var p)) return p;
            p = new CarParts();
            var body = go.transform.Find("Body");
            p.filter = body.GetComponent<MeshFilter>();
            p.renderer = body.GetComponent<MeshRenderer>();
            var boxes = go.GetComponents<BoxCollider>();
            p.lower = boxes.Length > 0 ? boxes[0] : null;
            p.cabin = boxes.Length > 1 ? boxes[1] : null;
            p.lights = go.GetComponent<CarLights>();
            var anchor = go.GetComponentInChildren<SignatureAnchor>(true);
            p.anchor = anchor != null ? anchor.gameObject : null;
            p.hidePoint = go.transform.Find("HidePoint");
            p.exitPoint = go.transform.Find("ExitPoint");
            p.hide = go.GetComponent<HideSpot>();
            carParts[go] = p;
            return p;
        }

        int PickKind(System.Random rng)
        {
            float total = 0f;
            foreach (var k in kit.cars) total += k.weight;
            float pick = (float)rng.NextDouble() * total;
            for (int i = 0; i < kit.cars.Length; i++) { pick -= kit.cars[i].weight; if (pick <= 0f) return i; }
            return 0;
        }

        static long CarKey(Vector2Int c, int index) => ((long)(c.x & 0xFFFFF) << 40) | ((long)(c.y & 0xFFFFF) << 20) | (uint)index;

        void PlaceCar(Chunk ch, System.Random rng, Batch deco, float x, float z, float side, int index, HuntStall? huntStall = null)
        {
            // Un auto del objetivo de los autos: siempre su modelo y su color, intacto y sin escondite (se reconoce a simple vista).
            bool isHunt = huntStall.HasValue;
            int ki = isHunt ? huntStall.Value.kind : PickKind(rng);
            var kind = kit.cars[ki];
            bool backIn = rng.NextDouble() < 0.55;
            float yaw = (side > 0f ? (backIn ? 0f : 180f) : (backIn ? 180f : 0f)) + R(rng, -2.5f, 2.5f);
            var anomaly = Anomaly.None;
            if (!isHunt && ch.anomalous && rng.NextDouble() < 0.4) anomaly = (Anomaly)(1 + rng.Next(11));
            bool isSuv = kind.name == "SUV";
            bool hide = !isHunt && anomaly == Anomaly.None && isSuv && kit.suvHide != null && rng.NextDouble() < suvHideChance;
            bool doorOpen = !isHunt && anomaly == Anomaly.None && ki == 0 && kit.sedanDoorOpen != null && rng.NextDouble() < 0.03;
            bool tails = rng.NextDouble() < 0.07;
            bool glassLit = rng.NextDouble() < 0.05;
            bool parkedOn = rng.NextDouble() < 0.045; // alguien dejó los faros prendidos (sin conductor)

            var go = Get(doorOpen ? kit.sedanDoorOpen : hide ? kit.suvHide : kind.prefab, ch);
            var p = Parts(go);
            var t = go.transform;
            t.localScale = Vector3.one;
            p.filter.sharedMesh = kind.mesh;
            if (p.lower != null) { p.lower.center = kind.lowerCenter; p.lower.size = kind.lowerSize; }
            if (p.cabin != null) { p.cabin.center = kind.cabinCenter; p.cabin.size = kind.cabinSize; }

            Vector3 pos = new Vector3(x, GroundHeight(ch, x, z), z);
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, GroundNormal(ch, x, z)) * Quaternion.Euler(0f, yaw, 0f);
            bool onGround = true;
            switch (anomaly)
            {
                case Anomaly.Sunk:
                    pos.y -= R(rng, 0.55f, 0.9f); rot *= Quaternion.Euler(R(rng, -8f, 8f), 0f, R(rng, -10f, 10f)); onGround = false;
                    Debris(ch, rng, x, z, 2.4f); break;
                case Anomaly.NoseDive:
                    rot *= Quaternion.Euler(R(rng, 26f, 34f), 0f, R(rng, -6f, 6f)); pos.y -= 0.55f; onGround = false;
                    Debris(ch, rng, x, z, 2f); break;
                case Anomaly.Floating: pos.y += R(rng, 0.45f, 0.8f); rot *= Quaternion.Euler(R(rng, -3f, 3f), 0f, R(rng, -5f, 5f)); onGround = false; break;
                case Anomaly.NoWheels: p.filter.sharedMesh = kind.noWheels != null ? kind.noWheels : kind.mesh; pos.y -= kind.clearance; break;
                case Anomaly.Cut:
                    if (kind.cut != null)
                    {
                        p.filter.sharedMesh = kind.cut;
                        foreach (var bc in new[] { p.lower, p.cabin })
                        {
                            if (bc == null) continue;
                            float zMin = Mathf.Max(bc.center.z - bc.size.z * 0.5f, kind.cutZ), zMax = bc.center.z + bc.size.z * 0.5f;
                            if (zMax <= zMin + 0.05f) { bc.size = new Vector3(bc.size.x, bc.size.y, 0.05f); bc.center = new Vector3(bc.center.x, bc.center.y, zMax); continue; }
                            bc.center = new Vector3(bc.center.x, bc.center.y, (zMin + zMax) * 0.5f);
                            bc.size = new Vector3(bc.size.x, bc.size.y, zMax - zMin);
                        }
                    }
                    break;
                case Anomaly.Stretched: t.localScale = new Vector3(1f, 1f, R(rng, 1.45f, 1.7f)); break;
                case Anomaly.Tiny: t.localScale = Vector3.one * R(rng, 0.55f, 0.66f); break;
                case Anomaly.Tall: t.localScale = new Vector3(1f, R(rng, 1.5f, 1.8f), 1f); break;
                case Anomaly.Upright: rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f); pos.y += -kind.rearZ - 0.05f; onGround = false; break;
                case Anomaly.Crooked: rot *= Quaternion.Euler(0f, R(rng, 22f, 40f) * (rng.NextDouble() < 0.5 ? -1f : 1f), 0f); break;
            }
            t.SetPositionAndRotation(ch.root.transform.position + pos, rot);

            if (!doorOpen)
            {
                var mats = p.renderer.sharedMaterials;
                // El color característico es solo del ejemplar único del reto: las copias normales llevan un color común.
                bool signature = isHunt && kind.signaturePaints != null && kind.signaturePaints.Length > 0;
                mats[0] = signature ? kind.signaturePaints[rng.Next(kind.signaturePaints.Length)] : kit.paints[rng.Next(kit.paints.Length)];
                mats[1] = glassLit ? kit.glassLit : kit.glass;
                mats[6] = tails ? kit.tailOn : kit.tailOff;
                if (anomaly == Anomaly.Unloaded) for (int i = 0; i < mats.Length; i++) mats[i] = kit.unloaded;
                p.renderer.sharedMaterials = mats;
            }

            long key = CarKey(ch.c, index);
            bool normal = anomaly == Anomaly.None;
            if (isHunt)
            {
                if (p.hunt == null) p.hunt = go.AddComponent<CarHuntTarget>();
                p.hunt.Setup(huntStall.Value.target);
                p.hunt.enabled = !huntFound.Contains(huntStall.Value.target);
            }
            else if (p.hunt != null) { p.hunt.Setup(-1); p.hunt.enabled = false; }
            if (p.lights != null) p.lights.ResetState(tails && anomaly != Anomaly.Unloaded, normal && (parkedOn || litCars.Contains(key)));
            ch.cars.Add(new CarRef { key = key, lights = p.lights, guide = normal });
            if (p.anchor != null)
            {
                p.anchor.SetActive(normal);
                if (normal) ch.anchors.Add(p.anchor.GetComponent<SignatureAnchor>());
            }
            if (tails && anomaly != Anomaly.Unloaded)
                foreach (float sx in new[] { -1f, 1f })
                    ch.tailHalos.Add((t.TransformPoint(new Vector3(sx * (kind.halfWidth - 0.2f), kind.tailY, kind.rearZ - 0.05f)), new Color(1f, 0.08f, 0.05f, 0.55f)));

            if (hide && p.hidePoint != null && p.exitPoint != null)
            {
                // Se mira hacia el pasillo (frente si se estacionó de reversa, atrás si entró de frente).
                Vector3 local = t.InverseTransformDirection(new Vector3(0f, 0f, side));
                float dz = Mathf.Sign(local.z);
                p.hidePoint.localPosition = new Vector3(0f, 0.04f, dz * 0.9f);
                p.hidePoint.localRotation = Quaternion.Euler(0f, dz > 0f ? 0f : 180f, 0f);
                p.exitPoint.localPosition = new Vector3(0f, 0.05f, dz * ((kind.frontZ - kind.rearZ) * 0.5f + 0.8f));
                p.exitPoint.localRotation = p.hidePoint.localRotation;
                if (p.hide != null) { p.hide.enabled = true; ch.hides.Add(p.hide); }
            }

            if (onGround)
            {
                float len = kind.frontZ - kind.rearZ;
                deco.Flat(SubBlob, new Vector3(x, GroundHeight(ch, x, z), z), kind.halfWidth * 2.6f, len * 1.2f, yaw, new Color(0f, 0f, 0f, 0.75f), 0.02f);
                if (normal && rng.NextDouble() < 0.4) deco.Flat(SubOil, new Vector3(x + R(rng, -0.4f, 0.4f), 0f, z + R(rng, -0.6f, 0.6f)), R(rng, 0.5f, 1.1f), R(rng, 0.5f, 1.3f), R(rng, 0f, 360f), Color.white, 0.014f, ch, this);
            }
        }

        void Debris(Chunk ch, System.Random rng, float x, float z, float radius)
        {
            if (kit.debris == null) return;
            int n = 6 + rng.Next(4);
            for (int i = 0; i < n; i++)
            {
                float a = (float)(rng.NextDouble() * Math.PI * 2.0), r = radius * R(rng, 0.8f, 1.15f);
                float px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r;
                var go = Get(kit.debris, ch);
                go.transform.SetPositionAndRotation(ch.root.transform.position + new Vector3(px, GroundHeight(ch, px, pz) - 0.05f, pz),
                    Quaternion.Euler(R(rng, -25f, 25f), a * Mathf.Rad2Deg, R(rng, -25f, 25f)));
                go.transform.localScale = new Vector3(R(rng, 0.35f, 0.9f), R(rng, 0.08f, 0.16f), R(rng, 0.3f, 0.8f));
            }
        }

        // ---------- Objetivo de los autos únicos (find_cars) ----------
        void ClearHunt()
        {
            huntStalls.Clear();
            huntKeys.Clear();
            huntFound.Clear();
        }

        /// <summary>Índice del tipo de auto en el kit por su nombre (-1 si no existe).</summary>
        public int KindIndex(string kindName)
        {
            if (kit == null || kit.cars == null) return -1;
            for (int i = 0; i < kit.cars.Length; i++) if (kit.cars[i].name == kindName) return i;
            return -1;
        }

        static bool StallSkipped(bool drive, bool alley, int slot) => (drive && slot <= 2) || (alley && slot >= 4 && slot <= 8) || (slot == 6 && !alley);

        bool IsMotoRow(Vector2Int c, int row) => kit.motos != null && kit.motos.Length > 0 && !IsAnomalous(c) && !IsSparse(c) && H01(c.x, c.y, 80 + row) < 0.14f;

        /// <summary>Número de cajón (el mismo que lleva <see cref="BuildRows"/>) de esa hilera, posición y lado.</summary>
        int StallIndex(Vector2Int c, int row, int slot, float side)
        {
            bool drive = IsDriveColumn(c.x), alley = IsAlleyColumn(c.x);
            int idx = 0;
            for (int r = 0; r < 2; r++)
                for (int s = 0; s < 13; s++)
                {
                    if (StallSkipped(drive, alley, s)) continue;
                    if (r == row && s == slot) return idx + (side > 0f ? 1 : 0);
                    idx += 2;
                }
            return -1;
        }

        /// <summary>
        /// Reserva un cajón para el auto <paramref name="target"/> del reto (sustituye la reserva anterior de ese auto) en
        /// un bloque de hileras que aún no se ha generado, a <paramref name="minDist"/>-<paramref name="maxDist"/> m de
        /// <paramref name="from"/> y lejos de <paramref name="avoid"/>. El auto aparece cuando se genera ese bloque.
        /// </summary>
        public bool ReserveHuntStall(int target, string kindName, Vector3 from, float minDist, float maxDist,
            IList<Vector3> avoid, float minSeparation, System.Random rng, out Vector3 pos)
        {
            pos = Vector3.zero;
            int ki = KindIndex(kindName);
            if (ki < 0) return false;
            if (huntKeys.TryGetValue(target, out long old)) { huntStalls.Remove(old); huntKeys.Remove(target); }

            for (int attempt = 0; attempt < 300; attempt++)
            {
                float a = (float)(rng.NextDouble() * Math.PI * 2.0);
                float d = minDist + (float)rng.NextDouble() * (maxDist - minDist);
                var c = ToChunk(from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d);
                if (chunks.ContainsKey(c) || NearStart(c) || IsAnomalous(c) || SetPieceAt(c, out _) != None) continue;
                if (exitChunk.HasValue && (c - exitChunk.Value).sqrMagnitude <= 2) continue;
                bool sameChunk = false;
                foreach (var k in huntKeys.Values) if (ToChunkFromKey(k) == c) { sameChunk = true; break; }
                if (sameChunk) continue;

                int row = rng.Next(2);
                if (IsMotoRow(c, row)) continue;
                int slot = rng.Next(13);
                if (StallSkipped(IsDriveColumn(c.x), IsAlleyColumn(c.x), slot)) continue;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;

                float zc = row == 0 ? -8.5f : 8.5f, xc = -16.9f + slot * 2.6f + 1.3f;
                Vector3 p = Center(c) + new Vector3(xc, 0f, zc + side * 2.5f);
                Vector3 fd = p - from;
                float flat = new Vector2(fd.x, fd.z).magnitude;
                if (flat < minDist * 0.8f || flat > maxDist * 1.2f) continue;
                bool tooClose = false;
                if (avoid != null)
                    foreach (var q in avoid) if (new Vector2(q.x - p.x, q.z - p.z).magnitude < minSeparation) { tooClose = true; break; }
                if (tooClose) continue;

                long key = CarKey(c, StallIndex(c, row, slot, side));
                huntStalls[key] = new HuntStall { target = target, kind = ki };
                huntKeys[target] = key;
                pos = p;
                return true;
            }
            return false;
        }

        static Vector2Int ToChunkFromKey(long key)
        {
            int x = (int)((key >> 40) & 0xFFFFF), z = (int)((key >> 20) & 0xFFFFF);
            if (x >= 0x80000) x -= 0x100000;
            if (z >= 0x80000) z -= 0x100000;
            return new Vector2Int(x, z);
        }

        /// <summary>¿El auto <paramref name="target"/> tiene un cajón reservado? (Una pieza forzada encima lo anula.)</summary>
        public bool HasHuntStall(int target) => huntKeys.ContainsKey(target);

        /// <summary>Una pieza forzada (la salida, capturas) ocupa el bloque: los autos del reto que estaban ahí pierden su cajón.</summary>
        void DropHuntStallsAt(Vector2Int c)
        {
            if (huntKeys.Count == 0) return;
            var drop = new List<int>();
            foreach (var kv in huntKeys) if (ToChunkFromKey(kv.Value) == c) drop.Add(kv.Key);
            foreach (int t in drop) { huntStalls.Remove(huntKeys[t]); huntKeys.Remove(t); }
        }

        /// <summary>El auto ya se encontró: sigue en su sitio (el bloque se regenera igual), pero ya no se puede revisar.</summary>
        public void MarkHuntFound(int target)
        {
            huntFound.Add(target);
            foreach (var p in carParts.Values)
                if (p.hunt != null && p.hunt.TargetIndex == target) p.hunt.enabled = false;
        }

        /// <summary>Auto del reto generado ahora mismo (null si su bloque no está generado). Para pruebas.</summary>
        public CarHuntTarget FindHuntCar(int target)
        {
            if (!huntKeys.TryGetValue(target, out long key) || !chunks.ContainsKey(ToChunkFromKey(key))) return null;
            foreach (var p in carParts.Values)
                if (p.hunt != null && p.hunt.TargetIndex == target && p.hunt.gameObject.activeInHierarchy) return p.hunt;
            return null;
        }

        // ---------- Bruma ----------
        void BuildMist(Chunk ch, System.Random rng, Batch mist)
        {
            int count = mistCardsPerChunk + (ch.anomalous ? 10 : 0);
            for (int i = 0; i < count; i++)
            {
                float x = R(rng, -17f, 17f), z = R(rng, -17f, 17f);
                Vector3 world = ch.root.transform.position + new Vector3(x, 0f, z);
                float warm = 0f; Color lightCol = new Color(1f, 0.72f, 0.48f);
                foreach (var lamp in ch.lamps)
                {
                    if (!lamp.lit) continue;
                    Vector3 lp = lamp.transform.position;
                    float d2 = (lp.x - world.x) * (lp.x - world.x) + (lp.z - world.z) * (lp.z - world.z);
                    if (d2 < 400f) { float k = Mathf.Exp(-d2 / 72f); warm += k; if (k > 0.3f) lightCol = lamp.color; }
                }
                warm = Mathf.Clamp01(warm * 0.7f);
                Color col = Color.Lerp(mistColor, lightCol, warm * 0.8f);
                col.a = R(rng, 0.1f, 0.2f) * (ch.anomalous ? 1.35f : 1f) * (1f + warm * 0.35f);
                mist.MistCard(new Vector3(x, GroundHeight(ch, x, z) - 0.15f, z), R(rng, 6f, 12f), R(rng, 1.6f, 2.8f), col);
            }
        }

        // ---------------------------------------------------------------------------------------------------------
        // Halos lejanos (solo luz: las hileras de luminarias que no terminan)
        // ---------------------------------------------------------------------------------------------------------
        GameObject farHalos;
        Vector2Int lastHaloChunk = new Vector2Int(int.MinValue, int.MinValue);
        static readonly int HaloDimId = Shader.PropertyToID("_Aula0HaloDim");

        void RebuildFarHalos(Vector2Int pc)
        {
            lastHaloChunk = pc;
            var b = new Batch(1);
            var sodium = new Color(1f, 0.6f, 0.3f, 0.26f);
            int far = distantHalos ? farHaloRadius : 0; // sin halos lejanos solo queda el resplandor verde de la salida
            for (int dx = -far; dx <= far; dx++)
                for (int dz = -far; dz <= far; dz++)
                {
                    var c = new Vector2Int(pc.x + dx, pc.y + dz);
                    float d = new Vector2(dx, dz).magnitude;
                    if (d <= loadRadius - 0.4f || d > far) continue;
                    if (SetPieceAt(c, out _) != None) continue;
                    Vector3 center = Center(c);
                    if (!IsAlleyColumn(c.x))
                        for (int row = 0; row < 2; row++)
                        {
                            if (H01(c.x, c.y, 20 + row) >= LampChance) continue;
                            bool flip = H01(c.x, c.y, 30 + row) < 0.5f;
                            float zc = row == 0 ? -8.5f : 8.5f;
                            foreach (var h in islandHeads)
                            {
                                Vector3 local = flip ? new Vector3(-h.x, h.y, -h.z) : h;
                                b.Billboard(center + new Vector3(local.x, local.y - 0.2f, zc + local.z), 2.6f, 0.012f, sodium);
                            }
                        }
                    else
                        for (int k = 0; k < 5; k++)
                            foreach (float x in new[] { -3.25f, 3.25f })
                                if (H01(c.x, c.y, 50 + k * 2 + (x > 0 ? 1 : 0)) < 0.85f)
                                    b.Billboard(center + new Vector3(x, 3.8f, -17f + 6.8f + k * 6.8f), 1.5f, 0.012f, new Color(1f, 0.86f, 0.68f, 0.28f));
                }
            if (HasExit) b.Billboard(ExitPoint + new Vector3(0f, 6f, 0f), 9f, 0.02f, new Color(0.35f, 1f, 0.5f, 0.55f));
            var mesh = b.ToMesh("HalosLejanos", true, true, 600f);
            if (farHalos == null)
            {
                farHalos = new GameObject("HalosLejanos");
                farHalos.transform.SetParent(transform, false);
                farHalos.AddComponent<MeshFilter>();
                var mr = farHalos.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kit.halo;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
            }
            var mf = farHalos.GetComponent<MeshFilter>();
            if (mf.sharedMesh != null) Kill(mf.sharedMesh);
            mf.sharedMesh = mesh;
        }

        // ---------------------------------------------------------------------------------------------------------
        // Luces en tiempo real solo para las luminarias cercanas
        // ---------------------------------------------------------------------------------------------------------
        class PooledLight { public Light light; public float baseIntensity; public bool flicker; public float level = 1f, hold; public AudioSource buzz; }
        readonly List<PooledLight> roadPool = new List<PooledLight>(), pathPool = new List<PooledLight>();
        readonly List<(float d2, Vector3 pos, LampMarker lamp)> nearRoad = new List<(float, Vector3, LampMarker)>(), nearPath = new List<(float, Vector3, LampMarker)>();
        float lightTimer;

        Transform lightRoot;

        void CreateLightPool()
        {
            var root = new GameObject("LucesCercanas").transform;
            root.SetParent(transform, false);
            lightRoot = root;
            for (int i = 0; i < roadLights + pathLights; i++)
            {
                bool road = i < roadLights;
                var go = new GameObject(road ? "Spot" : "Point");
                go.transform.SetParent(root, false);
                var l = go.AddComponent<Light>();
                l.type = road ? LightType.Spot : LightType.Point;
                l.range = road ? 26f : 12f;
                if (road) { l.spotAngle = 125f; l.innerSpotAngle = 70f; go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); }
                l.shadows = LightShadows.None;
                l.enabled = false;
                var pl = new PooledLight { light = l };
                if (road && i < 4 && kit.lampBuzz != null)
                {
                    var src = go.AddComponent<AudioSource>();
                    src.clip = kit.lampBuzz; src.loop = true; src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Linear;
                    src.minDistance = 1.5f; src.maxDistance = 14f; src.volume = 0.28f * Core.GameSettings.AmbientVolume; src.dopplerLevel = 0f;
                    pl.buzz = src;
                }
                (road ? roadPool : pathPool).Add(pl);
            }
        }

        /// <summary>Asigna de inmediato las luces en tiempo real a las luminarias cercanas (capturas en el editor).</summary>
        public void RefreshLights(Vector3 focus)
        {
            if (lightRoot == null) CreateLightPool();
            lightTimer = 0f;
            UpdateLights(focus);
        }

        void UpdateLights(Vector3 focus)
        {
            lightTimer -= Time.deltaTime;
            if (lightTimer <= 0f)
            {
                lightTimer = 0.25f;
                nearRoad.Clear(); nearPath.Clear();
                foreach (var ch in chunks.Values)
                    foreach (var lamp in ch.lamps)
                    {
                        if (lamp == null || !lamp.lit) continue;
                        foreach (var h in lamp.heads)
                        {
                            Vector3 wp = lamp.transform.TransformPoint(h);
                            float d2 = (wp - focus).sqrMagnitude;
                            if (d2 > 75f * 75f) continue;
                            (lamp.kind == LampMarker.Kind.Road ? nearRoad : nearPath).Add((d2, wp, lamp));
                        }
                    }
                nearRoad.Sort((a, b) => a.d2.CompareTo(b.d2));
                nearPath.Sort((a, b) => a.d2.CompareTo(b.d2));
                Assign(roadPool, nearRoad);
                Assign(pathPool, nearPath);
            }
            foreach (var pool in new[] { roadPool, pathPool })
                foreach (var pl in pool)
                {
                    if (!pl.light.enabled) continue;
                    if (pl.flicker)
                    {
                        pl.hold -= Time.deltaTime;
                        if (pl.hold <= 0f)
                        {
                            float roll = UnityEngine.Random.value;
                            if (roll < 0.12f) { pl.level = UnityEngine.Random.Range(0f, 0.1f); pl.hold = UnityEngine.Random.Range(0.03f, 0.15f); }
                            else { pl.level = 0.85f + UnityEngine.Random.value * 0.15f; pl.hold = UnityEngine.Random.Range(0.08f, 1.2f); }
                        }
                    }
                    else pl.level = 1f;
                    pl.light.intensity = pl.baseIntensity * pl.level * LightDim;
                }
        }

        void Assign(List<PooledLight> pool, List<(float d2, Vector3 pos, LampMarker lamp)> near)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                var pl = pool[i];
                if (i >= near.Count) { pl.light.enabled = false; if (pl.buzz != null && pl.buzz.isPlaying) pl.buzz.Stop(); continue; }
                var (_, pos, lamp) = near[i];
                bool road = lamp.kind == LampMarker.Kind.Road;
                pl.light.transform.position = pos - Vector3.up * (road ? 0.15f : 0f);
                pl.light.color = lamp.color;
                pl.baseIntensity = road ? roadIntensity : lamp.kind == LampMarker.Kind.Glow ? glowIntensity : pathIntensity;
                pl.light.range = road ? 26f : lamp.kind == LampMarker.Kind.Glow ? 13f : 12f;
                pl.flicker = lamp.flicker;
                pl.light.enabled = true;
                if (pl.buzz != null && !pl.buzz.isPlaying) pl.buzz.Play();
            }
        }

        // ---------------------------------------------------------------------------------------------------------
        // NavMesh alrededor del jugador
        // ---------------------------------------------------------------------------------------------------------
        NavMeshData navData;
        NavMeshDataInstance navInstance;
        AsyncOperation navOp;
        Vector3 navCenter;
        bool navDirty;
        readonly List<NavMeshBuildSource> navSources = new List<NavMeshBuildSource>();
        readonly List<NavMeshBuildMarkup> navMarkups = new List<NavMeshBuildMarkup>();

        static NavMeshBuildSettings NavSettings()
        {
            var s = NavMesh.GetSettingsByID(0);
            s.agentRadius = 0.3f;
            s.agentHeight = 2.4f;
            s.agentClimb = 0.2f;
            s.agentSlope = 30f;
            s.minRegionArea = 14f;
            s.overrideVoxelSize = true;
            s.voxelSize = 0.1f;
            return s;
        }

        Bounds NavBounds(Vector3 c) => new Bounds(new Vector3(c.x, 2f, c.z), new Vector3(navExtent * 2f, 14f, navExtent * 2f));

        void CollectNavSources()
        {
            navSources.Clear();
            NavMeshBuilder.CollectSources(worldRoot, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, navMarkups, navSources);
        }

        /// <summary>Reconstruye el NavMesh de inmediato alrededor del punto (al cargar y en el editor).</summary>
        public void BuildNavMeshNow(Vector3 center) => BuildNavMeshNow(center, navExtent);

        /// <summary>Igual, con otro tamaño de área (el constructor valida rutas largas hasta la salida).</summary>
        public void BuildNavMeshNow(Vector3 center, float extent)
        {
            CollectNavSources();
            if (navData == null)
            {
                navData = new NavMeshData(0);
                navInstance = NavMesh.AddNavMeshData(navData);
            }
            var bounds = new Bounds(new Vector3(center.x, 2f, center.z), new Vector3(extent * 2f, 14f, extent * 2f));
            NavMeshBuilder.UpdateNavMeshData(navData, NavSettings(), navSources, bounds);
            navCenter = center;
            navDirty = false;
        }

        void UpdateNavMeshAsync(Vector3 center)
        {
            if (navData == null || (navOp != null && !navOp.isDone)) return;
            CollectNavSources();
            navOp = NavMeshBuilder.UpdateNavMeshDataAsync(navData, NavSettings(), navSources, NavBounds(center));
            navCenter = center;
            navDirty = false;
        }

        public void RemoveNavMesh()
        {
            if (navInstance.valid) navInstance.Remove();
            navData = null;
        }

        // ---------------------------------------------------------------------------------------------------------
        // API para la misión: firmas, faros y salida
        // ---------------------------------------------------------------------------------------------------------
        public void GetAnchors(List<SignatureAnchor> result)
        {
            result.Clear();
            foreach (var ch in chunks.Values)
                foreach (var a in ch.anchors)
                    if (a != null && a.gameObject.activeInHierarchy) result.Add(a);
        }

        public void GetGuideCars(List<GuideCar> result)
        {
            result.Clear();
            foreach (var ch in chunks.Values)
                foreach (var car in ch.cars)
                    if (car.guide && car.lights != null) result.Add(new GuideCar { lights = car.lights, key = car.key });
        }

        /// <summary>Apaga (o restaura) los lentes de todas las luminarias cargadas (temblor de la secuencia de salida).</summary>
        public void SetLampsDark(bool dark)
        {
            if (lampsDark == dark) return;
            lampsDark = dark;
            foreach (var ch in chunks.Values)
                foreach (var lamp in ch.lamps)
                {
                    if (lamp == null || lamp.lens == null || !lamp.lit) continue;
                    if (!dark) { ApplyLens(lamp); continue; }
                    var mats = lamp.lens.sharedMaterials;
                    if (lamp.lensSlot < 0 || lamp.lensSlot >= mats.Length || Off(lamp) == null) continue;
                    mats[lamp.lensSlot] = Off(lamp);
                    lamp.lens.sharedMaterials = mats;
                }
        }

        bool lampsDark;

        public void MarkLit(long key) => litCars.Add(key);
        public bool IsLit(long key) => litCars.Contains(key);

        /// <summary>Fuerza una pieza especial en un bloque (capturas y pruebas). Si el bloque ya existe, se regenera.</summary>
        public void ForceSetPiece(Vector2Int c, string id, int rot)
        {
            for (int i = 0; i < kit.setPieces.Length; i++)
            {
                var sp = kit.setPieces[i] != null ? kit.setPieces[i].GetComponent<ParkingSetPiece>() : null;
                if (sp == null || sp.id != id) continue;
                forced[c] = (i, rot);
                DropHuntStallsAt(c);
                Regenerate(c);
                return;
            }
            Debug.LogWarning("[ParkingWorld] No existe la pieza especial " + id);
        }

        /// <summary>Pone la salida en un bloque concreto (capturas y pruebas).</summary>
        public Vector3 ForceExit(Vector2Int c, int rot)
        {
            var exitLocal = kit.exitPiece.transform.Find("ExitPoint");
            forced[c] = (ExitPiece, rot);
            DropHuntStallsAt(c);
            exitChunk = c;
            ExitPoint = Center(c) + Quaternion.Euler(0f, rot * 90f, 0f) * (exitLocal != null ? exitLocal.localPosition : Vector3.zero);
            Regenerate(c);
            return ExitPoint;
        }

        void Regenerate(Vector2Int c)
        {
            if (!chunks.TryGetValue(c, out var ch)) return;
            Unload(ch);
            chunks.Remove(c);
            BuildChunk(c);
        }

        /// <summary>
        /// Elige un bloque que todavía no existe, a esa distancia y en una dirección al azar, y lo convierte en la salida
        /// (caseta y pluma, con la avenida orientada hacia el jugador). Devuelve el punto frente a la pluma.
        /// </summary>
        public Vector3 PlaceExit(Vector3 from, float minDistance, float maxDistance)
        {
            var rng = new System.Random((int)(Hash(Mathf.RoundToInt(from.x), Mathf.RoundToInt(from.z), 99) & 0x7FFFFFFF));
            var exitLocal = kit.exitPiece.transform.Find("ExitPoint");
            Vector3 local = exitLocal != null ? exitLocal.localPosition : Vector3.zero;
            for (int tries = 0; tries < 40; tries++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2.0);
                float d = Mathf.Lerp(minDistance, maxDistance, (float)rng.NextDouble());
                Vector3 p = from + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * d;
                var c = ToChunk(p);
                if (chunks.ContainsKey(c) || NearStart(c) || ChunkDistance(c, from) <= loadRadius + 0.3f) continue;
                // Gira la pieza (en pasos de 90°) para que la avenida empiece del lado del jugador (su -Z local mira hacia él).
                Vector3 toPlayer = from - Center(c);
                int bestRot = 0; float bestDot = -2f;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 approach = Quaternion.Euler(0f, k * 90f, 0f) * Vector3.back;
                    float dot = Vector3.Dot(approach, toPlayer.normalized);
                    if (dot > bestDot) { bestDot = dot; bestRot = k; }
                }
                Vector3 exitPoint = Center(c) + Quaternion.Euler(0f, bestRot * 90f, 0f) * local;
                float exitDistance = new Vector2(exitPoint.x - from.x, exitPoint.z - from.z).magnitude;
                if (tries < 30 && (exitDistance < minDistance || exitDistance > maxDistance)) continue;
                forced[c] = (ExitPiece, bestRot);
                DropHuntStallsAt(c);
                exitChunk = c;
                ExitPoint = exitPoint;
                RebuildFarHalos(ToChunk(from));
                return ExitPoint;
            }
            Debug.LogWarning("[ParkingWorld] No se encontró lugar para la salida.");
            return from;
        }

        // ---------------------------------------------------------------------------------------------------------
        // Mallas generadas en tiempo de ejecución (marcas del asfalto, halos y bruma de cada bloque)
        // ---------------------------------------------------------------------------------------------------------
        sealed class Batch
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color> col = new List<Color>();
            readonly List<Vector4> uv1 = new List<Vector4>();
            readonly List<int>[] sub;

            public Batch(int submeshes)
            {
                sub = new List<int>[submeshes];
                for (int i = 0; i < submeshes; i++) sub[i] = new List<int>();
            }

            void Add(Vector3 p, Vector2 t, Color c, Vector4 d) { v.Add(p); n.Add(Vector3.up); uv.Add(t); col.Add(c); uv1.Add(d); }

            void QuadUp(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                if (Vector3.Cross(b - a, c - a).y < 0f) { var tb = b; b = d; d = tb; var tu = ub; ub = ud; ud = tu; }
                int i = v.Count;
                Add(a, ua, color, Vector4.zero); Add(b, ub, color, Vector4.zero); Add(c, uc, color, Vector4.zero); Add(d, ud, color, Vector4.zero);
                sub[s].Add(i); sub[s].Add(i + 1); sub[s].Add(i + 2); sub[s].Add(i); sub[s].Add(i + 2); sub[s].Add(i + 3);
            }

            /// <summary>Raya pintada que sigue el relieve del bloque (coordenadas locales del bloque).</summary>
            public void Line(int s, Vector3 a, Vector3 b, float width, Chunk ch, ParkingWorld w)
            {
                Vector3 d = b - a; d.y = 0f;
                float len = d.magnitude;
                if (len < 0.01f) return;
                Vector3 side = Vector3.Cross(Vector3.up, d / len) * (width * 0.5f);
                int seg = ch.bumps.Count > 0 ? Mathf.Max(1, Mathf.CeilToInt(len / 1.5f)) : 1;
                for (int i = 0; i < seg; i++)
                {
                    Vector3 p0 = a + d * (i / (float)seg), p1 = a + d * ((i + 1) / (float)seg);
                    Vector3 Y(Vector3 p) => new Vector3(p.x, w.GroundHeight(ch, p.x, p.z) + 0.012f, p.z);
                    float u0 = len * i / seg / 4f, u1 = len * (i + 1) / seg / 4f;
                    QuadUp(s, Y(p0 - side), Y(p1 - side), Y(p1 + side), Y(p0 + side), Color.white, new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1));
                }
            }

            /// <summary>Cuadro plano sobre el suelo (si se da el bloque, la altura de cada esquina sigue el relieve).</summary>
            public void Flat(int s, Vector3 c, float sx, float sz, float yaw, Color color, float lift, Chunk ch = null, ParkingWorld w = null)
            {
                var r = Quaternion.Euler(0f, yaw, 0f);
                Vector3 P(float u, float q)
                {
                    var p = c + r * new Vector3(u * sx * 0.5f, 0f, q * sz * 0.5f);
                    p.y = (ch != null ? w.GroundHeight(ch, p.x, p.z) : c.y) + lift;
                    return p;
                }
                QuadUp(s, P(-1, -1), P(-1, 1), P(1, 1), P(1, -1), color, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            }

            public void Billboard(Vector3 center, float size, float grow, Color c)
            {
                int i = v.Count;
                foreach (var k in new[] { new Vector2(-0.5f, -0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, -0.5f) })
                    Add(center, k + new Vector2(0.5f, 0.5f), c, new Vector4(k.x, k.y, size, grow));
                sub[0].Add(i); sub[0].Add(i + 1); sub[0].Add(i + 2); sub[0].Add(i); sub[0].Add(i + 2); sub[0].Add(i + 3);
            }

            public void MistCard(Vector3 center, float width, float height, Color c)
            {
                int i = v.Count;
                foreach (var k in new[] { new Vector2(-0.5f, 0f), new Vector2(-0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f) })
                    Add(center, new Vector2(k.x + 0.5f, k.y), c, new Vector4(k.x, k.y, width, height));
                sub[0].Add(i); sub[0].Add(i + 1); sub[0].Add(i + 2); sub[0].Add(i); sub[0].Add(i + 2); sub[0].Add(i + 3);
            }

            public Mesh ToMesh(string name, bool withUv1, bool colors, float boundsSize = 0f)
            {
                if (v.Count == 0) return null;
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
                if (colors) m.SetColors(col);
                if (withUv1) m.SetUVs(1, uv1);
                m.subMeshCount = sub.Length;
                for (int i = 0; i < sub.Length; i++) m.SetTriangles(sub[i], i, false);
                m.RecalculateBounds();
                if (boundsSize > 0f) m.bounds = new Bounds(m.bounds.center, Vector3.one * boundsSize);
                return m;
            }
        }
    }
}
