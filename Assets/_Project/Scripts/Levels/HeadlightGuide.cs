using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Aula0.Audio;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Secuencia de salida del estacionamiento infinito (Nivel 7): al reunir las firmas y los 3 autos, el propio estacionamiento señala el
    /// camino. Sin mapa ni brújula: es una guía diegética, como las señales verdes del Nivel 2.
    /// 1) Temblor: las luminarias se apagan un instante y suena un golpe grave.
    /// 2) La salida (caseta y pluma) aparece lejos, en una dirección al azar (<see cref="ParkingWorld.PlaceExit"/>), y su
    ///    resplandor verde se ve por encima de la niebla.
    /// 3) Mientras el jugador avanza, los autos que miran hacia la ruta del NavMesh (del jugador hacia la salida) encienden
    ///    sus faros uno tras otro, siempre por delante de él. Los que ya encendieron se quedan así aunque el bloque se recicle.
    /// 4) Al acercarse a la salida, se enciende en ola la avenida de autos que lleva a la pluma.
    /// </summary>
    public class HeadlightGuide : MonoBehaviour
    {
        [Tooltip("Objetivo que dispara la secuencia: el último antes de la salida (los autos, que van después de las firmas).")]
        [SerializeField] string objectiveId = "find_cars";
        [Tooltip("Distancia (m) a la que aparece la salida.")]
        [SerializeField] Vector2 exitDistance = new Vector2(130f, 170f);
        [Tooltip("Hasta dónde (m, a lo largo de la ruta) se encienden autos por delante del jugador.")]
        [SerializeField] float lookAhead = 60f;
        [Tooltip("Distancia máxima (m) entre el frente de un auto y la ruta para que la ilumine.")]
        [SerializeField] float corridorWidth = 12f;
        [Tooltip("Si en un tramo no hay autos mirando hacia la ruta, se usan los que están a menos de esto aunque miren de lado.")]
        [SerializeField] float sideWidth = 6f;
        [Tooltip("Largo (m) de cada tramo de ruta y autos encendidos por tramo.")]
        [SerializeField] float stretch = 9f;
        [SerializeField] int carsPerStretch = 2;
        [SerializeField] float stepSeconds = 0.24f;
        [SerializeField] float tremorSeconds = 1.8f;
        [Tooltip("Distancia (m) a la salida a la que se enciende la avenida.")]
        [SerializeField] float avenueDistance = 85f;
        [SerializeField] AudioClip[] tremorClips;
        [SerializeField] AudioClip[] headlightClips;

        static readonly int HaloDim = Shader.PropertyToID("_Aula0HaloDim");

        readonly List<Vector3> path = new List<Vector3>();
        readonly List<ParkingWorld.GuideCar> cars = new List<ParkingWorld.GuideCar>();
        MissionManager missions;

        public bool Started { get; private set; }
        /// <summary>La avenida de salida ya se encendió.</summary>
        public bool Finished { get; private set; }
        public bool ExitPlaced { get; private set; }
        public Vector3 ExitPoint { get; private set; }
        /// <summary>Autos que encendieron sus faros (sin contar la avenida).</summary>
        public int LitCount { get; private set; }
        public int AvenueLit { get; private set; }
        public IReadOnlyList<Vector3> Path => path;

        void Start()
        {
            missions = MissionManager.Instance;
            if (missions == null) return;
            if (missions.IsCompleted(objectiveId)) { StartCoroutine(Run(false)); return; }
            missions.ObjectiveCompleted += OnObjective;
        }

        void OnDestroy()
        {
            if (missions != null) missions.ObjectiveCompleted -= OnObjective;
            Shader.SetGlobalFloat(HaloDim, 0f);
        }

        void OnObjective(ObjectiveDefinition objective)
        {
            if (objective.id == objectiveId && !Started) StartCoroutine(Run(true));
        }

        IEnumerator Run(bool tremor)
        {
            Started = true;
            var world = ParkingWorld.Instance;
            while (world == null || !world.IsReady) { yield return null; world = ParkingWorld.Instance; }
            var player = PlayerRoot.Instance;
            Vector3 from = player != null ? player.transform.position : world.transform.position;

            // 1) Temblor: el estacionamiento "respira" y se apaga un instante.
            if (tremor)
            {
                if (tremorClips != null && tremorClips.Length > 0) AudioService.PlaySfx(tremorClips, from + Vector3.up * 2f, 1f, 60f, 0f);
                float t = 0f;
                while (t < tremorSeconds)
                {
                    t += Time.deltaTime;
                    float k = t / tremorSeconds;
                    float level = k < 0.25f ? 1f - k / 0.25f : k < 0.7f ? (Random.value < 0.25f ? 0.6f : 0.05f) : Mathf.Clamp01((k - 0.7f) / 0.3f);
                    level = Mathf.Max(0.04f, level);
                    world.LightDim = level;
                    world.SetLampsDark(level < 0.5f);
                    Shader.SetGlobalFloat(HaloDim, 1f - level);
                    yield return null;
                }
                world.LightDim = 1f;
                world.SetLampsDark(false);
                Shader.SetGlobalFloat(HaloDim, 0f);
            }

            // 2) La salida aparece lejos, en un bloque que todavía no existe.
            player = PlayerRoot.Instance;
            from = player != null ? player.transform.position : from;
            ExitPoint = world.PlaceExit(from, exitDistance.x, exitDistance.y);
            ExitPlaced = true;

            // 3) Faros por delante del jugador, hasta que se encienda la avenida (y después, por si se desvía).
            while (true)
            {
                player = PlayerRoot.Instance;
                if (player == null) { yield return null; continue; }
                Vector3 p = player.transform.position;
                if (!Finished && world.ExitLoaded && Flat(p - ExitPoint) < avenueDistance)
                {
                    yield return Avenue(world);
                    continue;
                }
                var car = NextCar(p);
                if (car.lights == null) { yield return new WaitForSeconds(0.5f); continue; }
                world.MarkLit(car.key);
                car.lights.TurnOn();
                LitCount++;
                if (headlightClips != null && headlightClips.Length > 0) AudioService.PlaySfx(headlightClips, car.lights.FrontPoint, 0.75f, 30f, 0.08f);
                yield return new WaitForSeconds(stepSeconds);
            }
        }

        IEnumerator Avenue(ParkingWorld world)
        {
            foreach (var car in new List<CarLights>(world.ExitAvenue))
            {
                if (car == null || car.HeadlightsOn) continue;
                car.TurnOn();
                AvenueLit++;
                if (headlightClips != null && headlightClips.Length > 0) AudioService.PlaySfx(headlightClips, car.FrontPoint, 0.6f, 30f, 0.08f);
                yield return new WaitForSeconds(stepSeconds * 0.55f);
            }
            Finished = true;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>
        /// Ruta del NavMesh desde <paramref name="from"/> hacia la salida. Si la salida está fuera del NavMesh cargado, la ruta
        /// va hacia el punto más lejano en esa dirección. Público para la prueba de flujo.
        /// </summary>
        public void BuildPath(Vector3 from)
        {
            path.Clear();
            Vector3 to = ExitPoint;
            Vector3 dir = to - from; dir.y = 0f;
            float dist = dir.magnitude;
            if (dist > 70f) to = from + dir / dist * 70f;
            var nav = new NavMeshPath();
            bool ok = NavMesh.SamplePosition(from, out NavMeshHit a, 4f, NavMesh.AllAreas);
            NavMeshHit b = default;
            if (ok)
            {
                ok = false;
                foreach (float r in new[] { 4f, 10f, 18f })
                    if (NavMesh.SamplePosition(to, out b, r, NavMesh.AllAreas)) { ok = true; break; }
            }
            if (ok && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, nav) && nav.status != NavMeshPathStatus.PathInvalid && nav.corners.Length >= 2)
                path.AddRange(nav.corners);
            else { path.Add(from); path.Add(to); }
        }

        /// <summary>Siguiente auto por encender por delante del jugador (o ninguno). Público para la prueba de flujo.</summary>
        public ParkingWorld.GuideCar NextCar(Vector3 from)
        {
            var world = ParkingWorld.Instance;
            if (world == null || !ExitPlaced) return default;
            BuildPath(from);
            var cumulative = new float[path.Count];
            for (int i = 1; i < path.Count; i++) cumulative[i] = cumulative[i - 1] + Vector3.Distance(path[i - 1], path[i]);

            world.GetGuideCars(cars);
            var perStretch = new Dictionary<int, int>();
            ParkingWorld.GuideCar best = default, bestSide = default;
            float bestS = float.MaxValue, bestSideS = float.MaxValue;
            // Primero se cuentan los que ya alumbran cada tramo; luego, el más cercano al jugador con lugar en su tramo.
            foreach (var c in cars)
            {
                if (!c.lights.HeadlightsOn || !world.IsLit(c.key)) continue;
                Closest(c.lights.FrontPoint, cumulative, out float s, out float d, out _);
                if (d > corridorWidth || s > lookAhead) continue;
                int bucket = Mathf.FloorToInt(s / stretch);
                perStretch.TryGetValue(bucket, out int n);
                perStretch[bucket] = n + 1;
            }
            foreach (var c in cars)
            {
                if (c.lights.HeadlightsOn || world.IsLit(c.key) || !c.lights.gameObject.activeInHierarchy) continue;
                Vector3 front = c.lights.FrontPoint;
                Closest(front, cumulative, out float s, out float d, out Vector3 q);
                if (d > corridorWidth || s > lookAhead) continue;
                if (s < 0.01f && Vector3.Dot(front - path[0], path[1] - path[0]) < 0f) continue; // detrás del jugador
                int bucket = Mathf.FloorToInt(s / stretch);
                perStretch.TryGetValue(bucket, out int n);
                if (n >= carsPerStretch) continue;
                Vector3 toRoute = Vector3.ProjectOnPlane(q - front, Vector3.up);
                Vector3 fwd = Vector3.ProjectOnPlane(c.lights.Forward, Vector3.up).normalized;
                bool facing = toRoute.magnitude <= 0.8f || Vector3.Dot(fwd, toRoute.normalized) >= 0.05f;
                if (facing) { if (s < bestS) { bestS = s; best = c; } }
                else if (d <= sideWidth && s < bestSideS) { bestSideS = s; bestSide = c; }
            }
            if (best.lights != null) return best;
            // Un tramo sin autos que miren a la ruta: se usa uno de lado, pero solo si no hay otro mirando más adelante.
            return bestSide;
        }

        void Closest(Vector3 point, float[] cumulative, out float along, out float distance, out Vector3 closest)
        {
            along = 0f; distance = float.MaxValue; closest = point;
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 a = path[i - 1], b = path[i];
                Vector3 ab = b - a;
                float len2 = Vector3.ProjectOnPlane(ab, Vector3.up).sqrMagnitude;
                float u = len2 > 0.0001f ? Mathf.Clamp01(Vector3.Dot(Vector3.ProjectOnPlane(point - a, Vector3.up), Vector3.ProjectOnPlane(ab, Vector3.up)) / len2) : 0f;
                Vector3 q = a + ab * u;
                float d = Vector3.ProjectOnPlane(point - q, Vector3.up).magnitude;
                if (d < distance) { distance = d; along = cumulative[i - 1] + Vector3.Distance(a, b) * u; closest = q; }
            }
        }
    }
}
