using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Interaction;
using Aula0.Inventory;
using Aula0.Levels;
using Aula0.Missions;
using Aula0.Player;
using Aula0.UI;

namespace Aula0.EditorTools
{
    public static partial class Level01Builder
    {
        static readonly Vector3 PlayerSpawn = new Vector3(11.2f, 0f, 8.4f);
        // Puntos de aparición de los tres objetos (la cámara solo en los "difíciles"). Se registran al construir y se validan.
        struct SpawnSpec { public string label; public bool hard; public Vector3 pos; }
        static readonly List<SpawnSpec> SpawnSpecs = new List<SpawnSpec>();
        static Volume vhsVolume;

        // ---------- Interactuables y misión ----------
        static GameObject PlaceNote(NoteDefinition note, Vector3 pos, Vector3 euler, string prompt, string objective, bool needsLight)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.note, gInter);
            go.name = "Note_" + note.id;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            var rn = go.GetComponent<ReadableNote>();
            SetField(rn, "note", note);
            SetField(rn, "prompt", prompt);
            SetField(rn, "completesObjectiveId", objective ?? "");
            SetField(rn, "requiresFlashlight", needsLight);
            return go;
        }

        static void BuildInteractables()
        {
            // Notas opcionales (ambiente y pistas). No hay marcadores ni objetivos señalados: lo importante lo muestra la cámara.
            PlaceNote(Data.silence, new Vector3(9.5f, 0.757f, 10.2f), new Vector3(90, 20, 0), "Leer aviso", null, false);
            PlaceNote(Data.student, new Vector3(2.5f, 0.757f, 10.2f), new Vector3(90, -15, 0), "Leer nota", null, false);
            PlaceNote(Data.hours, new Vector3(26.78f, 1.057f, 5.85f), new Vector3(90, -100, 0), "Leer horario", null, false);
            PlaceNote(Data.cameraNote, new Vector3(25.8f, 0.757f, 14.5f), new Vector3(90, 35, 0), "Leer nota", null, false);

            // Casilleros: gabinetes de dos niveles junto a la sala de juntas y junto a la entrada, y uno abierto.
            for (int i = 0; i < 3; i++) Inst(K.locker, gFurn, 15.35f, 0f, 5.15f + i * 0.4f, 90f);
            for (int i = 0; i < 6; i++) Inst(K.locker, gFurn, 31.2f + i * 0.4f, 0f, 0.35f, 0f);
            var locker = Inst(K.lockerHide, gFurn, 15.42f, 0f, 6.65f, 90f);
            locker.name = "Locker_Open";

            BuildSpawnPoints();
        }

        static void SpawnPoint(string label, bool hard, float x, float y, float z)
        {
            var go = new GameObject("ItemSpawn_" + label);
            go.transform.SetParent(gSpawn, false);
            go.transform.position = new Vector3(x, y, z);
            var sp = go.AddComponent<ItemSpawnPoint>();
            SetField(sp, "label", label);
            SetField(sp, "hard", hard);
            SpawnSpecs.Add(new SpawnSpec { label = label, hard = hard, pos = go.transform.position });
        }

        /// <summary>
        /// Lugares posibles de los tres objetos. Cada "y" es la superficie real donde se apoya (mesa 0.75, mostrador 1.05, carrito 0.87,
        /// casillero 1.80, butaca 0.52...). La cámara solo sale en puntos difíciles; la linterna y la hoja, en cualquiera.
        /// </summary>
        static void BuildSpawnPoints()
        {
            SpawnSpecs.Clear();

            // ----- Fáciles: mesas, mostrador, carritos y escritorios -----
            foreach (var p in new[] { new Vector2(20.9f, 20.2f), new Vector2(25.3f, 18.2f), new Vector2(20.9f, 16.2f), new Vector2(20.9f, 14.2f), new Vector2(25.3f, 20.2f), new Vector2(25.3f, 16.2f) })
                SpawnPoint("Mesa central", false, p.x - 0.35f, 0.75f, p.y + 0.12f);
            SpawnPoint("Mesa de lectura", false, 1.9f, 0.75f, 10.4f);
            SpawnPoint("Mesa de lectura", false, 9.0f, 0.75f, 10.0f);
            SpawnPoint("Mesa de lectura", false, 13.55f, 0.75f, 10.35f);
            SpawnPoint("Mesa de lectura", false, 2.2f, 0.75f, 8.1f);
            SpawnPoint("Mostrador", false, 24.4f, 1.05f, 4.98f);
            SpawnPoint("Mostrador", false, 26.3f, 1.05f, 5.0f);
            SpawnPoint("Mostrador", false, 23.0f, 1.05f, 7.85f);
            SpawnPoint("Carrito de libros", false, 18.5f, 0.87f, 9.0f);
            SpawnPoint("Carrito de libros", false, 29.5f, 0.87f, 12.5f);
            SpawnPoint("Escritorio de oficina", false, 1.6f, 0.75f, 3.0f);
            SpawnPoint("Escritorio de oficina", false, 5.3f, 0.75f, 1.45f);
            SpawnPoint("Mostrador", false, 21.0f, 1.05f, 4.98f);
            SpawnPoint("Escritorio de oficina", false, 34.7f, 0.75f, 12.15f);
            SpawnPoint("Mesa de la sala de juntas", false, 11.6f, 0.75f, 3.3f);

            // ----- Difíciles (cámara): rincones, alturas incómodas, salas y baños -----
            SpawnPoint("Carrito del pasillo sin salida", true, 1.9f, 0.87f, 13.4f);
            SpawnPoint("Sobre los casilleros (sala de juntas)", true, 15.35f, 1.80f, 5.55f);
            SpawnPoint("Sobre los casilleros (entrada)", true, 32.0f, 1.80f, 0.35f);
            SpawnPoint("Bajo la mesa rectangular", true, 5.1f, 0.0f, 7.8f);
            SpawnPoint("Lavabo del baño", true, 35.65f, 0.80f, 5.75f);
            SpawnPoint("Rincón de la sala de cómputo", true, 35.5f, 0.02f, 16.5f);
            SpawnPoint("Atril del auditorio", true, 2.5f, 1.50f, 19.2f);
            SpawnPoint("Escenario del auditorio", true, 2.4f, 0.40f, 17.6f);
            foreach (var (row, z) in new[] { (2, 18.49f), (5, 19.91f), (7, 17.97f), (9, 20.43f), (0, 19.91f), (4, 18.49f) })
                SpawnPoint("Butaca del auditorio", true, AuditoriumRowX(row), 0.52f, z);
        }

        // ---------- Sistemas ----------
        static void BuildSystems()
        {
            var sys = gSys.gameObject;
            var audio = sys.AddComponent<AudioService>();
            SetField(audio, "library", Lib);
            sys.AddComponent<MissionManager>();
            var lm = sys.AddComponent<LevelManager>();
            SetField(lm, "level", Data.level1);
            SetField(lm, "completeWhenMissionEnds", true);
            sys.AddComponent<MissionItemGoal>();
            sys.AddComponent<GameUI>();
            sys.AddComponent<AmbientCreaks>();
            sys.AddComponent<SignTextBinder>();

            // Los tres objetos se colocan al azar en cada carga entre los puntos "ItemSpawn_*".
            var spawner = new GameObject("ItemSpawner");
            spawner.transform.SetParent(gSys, false);
            var sp = spawner.AddComponent<ItemSpawner>();
            SetField(sp, "cameraPrefab", K.itemCamera);
            SetField(sp, "flashlightPrefab", K.itemFlashlight);
            SetField(sp, "sheetPrefab", K.itemSheet);

            var vol = new GameObject("GlobalVolume_PostFx");
            vol.transform.SetParent(gSys, false);
            var v = vol.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 1f;
            v.sharedProfile = Profile;
            var pfx = vol.AddComponent<PostFxController>();
            SetField(pfx, "volume", v);

            // Filtro VHS de la cámara de mano: se mezcla sobre el principal con el peso que le da HandCamera.
            var vhs = new GameObject("VHS_Volume");
            vhs.transform.SetParent(gSys, false);
            vhsVolume = vhs.AddComponent<Volume>();
            vhsVolume.isGlobal = true;
            vhsVolume.priority = 10f;
            vhsVolume.weight = 0f;
            vhsVolume.sharedProfile = VhsProfile;
        }

        // ---------- Jugador (la biblioteca no tiene profesores) ----------
        static void BuildCharacters()
        {
            var player = (GameObject)PrefabUtility.InstantiatePrefab(K.player);
            player.name = "Player";
            player.transform.position = PlayerSpawn;
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            SetField(player.GetComponent<HandCamera>(), "vhsVolume", vhsVolume);
        }

        // ---------- Audio ambiental diegético (sin música) ----------
        static void Emitter(string name, AudioClip clip, Vector3 pos, float volume, float min, float max, float blend)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gAudio, false);
            go.transform.position = pos;
            var e = go.AddComponent<AmbientEmitter>();
            e.Configure(clip, volume, min, max, blend);
        }

        static void BuildAudio()
        {
            Emitter("RoomTone", Lib.roomTone, new Vector3(18f, 1.6f, 11f), 0.22f, 1f, 50f, 0f);
            int i = 0;
            foreach (var p in new[]
            {
                new Vector3(6, 3.3f, 14), new Vector3(10, 3.3f, 14), new Vector3(22, 3.3f, 10), new Vector3(18, 3.3f, 18), new Vector3(26, 3.3f, 14),
                new Vector3(10, 3.3f, 6), new Vector3(34, 3.3f, 10), new Vector3(20, 3.3f, 4), new Vector3(30, 3.3f, 6), new Vector3(24, 3.3f, 20)
            })
                Emitter("FluorescentHum_" + i++, Lib.fluorescentHum, p, 0.32f, 2f, 10f, 1f);

            i = 0;
            foreach (var p in new[] { new Vector3(10, 3.2f, 14), new Vector3(22, 3.2f, 10), new Vector3(18, 3.2f, 18) })
                Emitter("ElectricNoise_" + i++, Lib.electricNoise, p, 0.28f, 2f, 9f, 1f);

            i = 0;
            foreach (var p in new[] { new Vector3(23.1f, 3.1f, 19.2f), new Vector3(23.1f, 3.1f, 12.9f), new Vector3(8f, 3.1f, 9.4f), new Vector3(10.7f, 3.1f, 3.2f) })
                Emitter("CeilingFan_" + i++, Lib.fanHum, p, 0.3f, 1.5f, 7f, 1f);

            Reverb("Reverb_Sala", new Vector3(18f, 1.75f, 11f), 14f, 22f, AudioReverbPreset.Hallway);
            Reverb("Reverb_SalaJuntas", new Vector3(10.7f, 1.5f, 3.5f), 4.5f, 6.5f, AudioReverbPreset.Room);
            Reverb("Reverb_Banos", new Vector3(35f, 1.5f, 4.7f), 2.5f, 4f, AudioReverbPreset.Bathroom);
            Reverb("Reverb_Auditorio", new Vector3(8f, 1.5f, 19f), 6f, 9f, AudioReverbPreset.Auditorium);
        }

        static void Reverb(string name, Vector3 pos, float min, float max, AudioReverbPreset preset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gAudio, false);
            go.transform.position = pos;
            var z = go.AddComponent<AudioReverbZone>();
            z.minDistance = min;
            z.maxDistance = max;
            z.reverbPreset = preset;
        }

        // ---------- Light Probes y Reflection Probes ----------
        static void BuildProbes()
        {
            var lp = new GameObject("LightProbes");
            lp.transform.SetParent(gProbes, false);
            var group = lp.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            for (float x = 1f; x <= 35f; x += 2.5f)
                for (float z = 1f; z <= 21f; z += 2.5f)
                    foreach (float y in new[] { 0.9f, 1.9f }) pts.Add(new Vector3(x, y, z));
            group.probePositions = pts.ToArray();

            ReflectionProbe("ReflectionProbe_Sala", new Vector3(22f, 1.75f, 11f), new Vector3(32f, 3.5f, 22f), 1);
            ReflectionProbe("ReflectionProbe_SalaJuntas", new Vector3(10.7f, 1.75f, 3.5f), new Vector3(8.6f, 3.5f, 7f), 2);
            ReflectionProbe("ReflectionProbe_Estantes", new Vector3(7.5f, 1.75f, 14f), new Vector3(15f, 3.5f, 5f), 2);
            Report.Add($"Light Probes: {pts.Count}. Reflection Probes: 3 (horneadas).");
        }

        static void ReflectionProbe(string name, Vector3 center, Vector3 size, int importance)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gProbes, false);
            go.transform.position = center;
            var rp = go.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked;
            rp.size = size;
            rp.resolution = 128;
            rp.boxProjection = true;
            rp.importance = importance;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ReflectionProbeStatic);
        }

        // ---------- NavMesh ----------
        static void BuildNavMesh()
        {
            var bounds = new Bounds(new Vector3(18f, 1.75f, 11f), new Vector3(40f, 6f, 26f));
            var data = LevelNavMesh.Build(bounds);
            string path = SceneFolder + "/Level_01_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);

            var holder = new GameObject("NavMesh");
            holder.transform.SetParent(gSys, false);
            var lnm = holder.AddComponent<LevelNavMesh>();
            SetField(lnm, "data", data);

            ValidateNavMesh(data);
        }

        static void ValidateNavMesh(NavMeshData data)
        {
            var inst = NavMesh.AddNavMeshData(data);
            try
            {
                var tri = NavMesh.CalculateTriangulation();
                Report.Add($"NavMesh: {tri.vertices.Length} vértices, {tri.indices.Length / 3} triángulos (agente radio {LevelNavMesh.AgentRadius} m, alto {LevelNavMesh.AgentHeight} m).");

                var spawn = PlayerSpawn;
                Physics.SyncTransforms();
                int unsupported = 0, unreachable = 0;
                foreach (var sp in SpawnSpecs)
                {
                    bool supported = Physics.Raycast(sp.pos + Vector3.up * 0.15f, Vector3.down, out RaycastHit hit, 0.4f, ~0, QueryTriggerInteraction.Ignore)
                                     && Mathf.Abs(hit.point.y - sp.pos.y) < 0.035f;
                    if (!supported) { unsupported++; Report.Add($"  ERROR punto de aparición '{sp.label}' ({sp.pos.x:0.0}, {sp.pos.y:0.00}, {sp.pos.z:0.0}) sin superficie de apoyo."); }
                    // Las salas con puerta cerrada forman islas en el NavMesh: basta con que haya suelo transitable cerca (el alcance real lo comprueba la prueba de humo).
                    if (!NavMesh.SamplePosition(new Vector3(sp.pos.x, 0f, sp.pos.z), out NavMeshHit near, 2.5f, NavMesh.AllAreas)) { unreachable++; Report.Add($"  ERROR punto de aparición '{sp.label}' ({sp.pos.x:0.0}, {sp.pos.z:0.0}): lejos de cualquier zona transitable."); }
                }
                int hardCount = SpawnSpecs.FindAll(p => p.hard).Count;
                Report.Add($"Puntos de aparición: {SpawnSpecs.Count} ({hardCount} difíciles para la cámara); {unsupported} sin apoyo, {unreachable} lejos del suelo transitable.");
            }
            finally { inst.Remove(); }
        }

        static Vector3 ToNav(Vector2 p) => new Vector3(p.x, 0f, p.y);

        static bool PathOk(Vector3 a, Vector3 b, out float length)
        {
            length = 0f;
            if (!NavMesh.SamplePosition(a, out NavMeshHit ha, 1.5f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(b, out NavMeshHit hb, 1.5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return true;
        }

        // ---------- Decals (desgaste) ----------
        static void BuildDecals()
        {
            var shader = Shader.Find("Shader Graphs/Decal");
            if (shader == null) { Report.Add("Decals: el shader 'Shader Graphs/Decal' no está disponible; se omiten los decals."); return; }

            var stain = DecalMaterial("Decal_Stain", "Decal_Stain", shader, new Color(0.6f, 0.55f, 0.5f, 1f));
            var dust = DecalMaterial("Decal_Dust", "Decal_Dust", shader, new Color(0.7f, 0.68f, 0.6f, 1f));

            var root = new GameObject("Decals").transform;
            int n = 0;
            foreach (var d in new[]
            {
                (stain, 23.5f, 8.8f, 1.6f, 30f), (stain, 8.0f, 9.0f, 2.0f, 80f), (stain, 3.5f, 13.4f, 1.2f, 10f), (stain, 16.8f, 10.6f, 1.0f, 140f),
                (stain, 30.5f, 9.0f, 1.8f, 60f), (dust, 7.0f, 13.4f, 2.4f, 0f), (dust, 20.0f, 6.5f, 2.2f, 20f), (dust, 10.0f, 15.1f, 2.0f, 0f),
                (dust, 25.0f, 16.0f, 2.6f, 45f)
            })
            {
                var go = new GameObject("Decal_" + n++);
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(d.Item2, 0.5f, d.Item3);
                go.transform.rotation = Quaternion.Euler(90f, d.Item5, 0f);
                var proj = go.AddComponent<DecalProjector>();
                proj.material = d.Item1;
                proj.size = new Vector3(d.Item4, d.Item4, 1f);
            }
            Report.Add($"Decals: {n} proyectores (manchas y polvo).");
        }

        /// <summary>Hojas sueltas en el suelo: quads opacos (alpha clip) apoyados sobre el piso, no decals translúcidos.</summary>
        static void BuildPaperSheets()
        {
            var mat = MaterialFactory.Get("M_PaperSheet");
            var root = new GameObject("PaperSheets").transform;
            int n = 0;
            foreach (var p in new[]
            {
                new Vector3(11.0f, 11.6f, 25f), new Vector3(19.5f, 9.4f, 110f), new Vector3(5.0f, 15.1f, 70f), new Vector3(22.0f, 7.9f, 5f),
                new Vector3(14.8f, 17.5f, 160f), new Vector3(9.2f, 8.8f, 200f), new Vector3(24.5f, 13.6f, 40f), new Vector3(3.6f, 11.3f, 130f)
            })
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "PaperSheet_" + n++;
                UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.transform.SetParent(root, false);
                quad.transform.position = new Vector3(p.x, 0.006f, p.y);
                quad.transform.rotation = Quaternion.Euler(90f, p.z, 0f);
                quad.transform.localScale = Vector3.one * 0.55f;
                var r = quad.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Report.Add($"Hojas sueltas: {n} (geometría opaca).");
        }

        static Material DecalMaterial(string name, string texName, Shader shader, Color tint)
        {
            string path = EdUtil.Root + "/Art/Materials/Environment/M_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            var tex = TextureFactory.Load(texName);
            foreach (var prop in new[] { "Base_Map", "_BaseMap" }) if (m.HasProperty(prop)) m.SetTexture(prop, tex);
            foreach (var prop in new[] { "Base_Color", "_BaseColor" }) if (m.HasProperty(prop)) m.SetColor(prop, tint);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
