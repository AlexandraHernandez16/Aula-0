using System.Collections;
using UnityEngine;
using Aula0.Core;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Segundo objetivo del Nivel 7 (decisión 2026-12-03; antes era un reto opcional): en el estacionamiento hay un ejemplar
    /// único de cada modelo con identidad (sedán GT amarillo, crossover azul y hatch deportivo verde lima). Las copias
    /// normales de esos modelos son muy raras y nunca llevan su color característico, así que el que tiene el color es el
    /// bueno. No brillan con la cámara: hay que reconocerlos y pulsar Interactuar. Al revisar los 3 se cumple
    /// <see cref="objectiveId"/>; como los objetivos van en orden, si aún faltan firmas queda diferido hasta reunirlas, y
    /// entonces aparece la salida (<see cref="HeadlightGuide"/>).
    ///
    /// Cada auto ocupa un cajón reservado en un bloque que todavía no existe, a cierta distancia del jugador y en una
    /// dirección al azar, como las firmas. Si el jugador se aleja demasiado de uno que no ha encontrado, se reubica cerca.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public class CarHunt : MonoBehaviour
    {
        public static CarHunt Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        [Tooltip("Objetivo de la misión que se cumple al revisar los autos (lleva el contador «(n/3)»).")]
        [SerializeField] string objectiveId = "find_cars";
        [Tooltip("Tipos de auto del kit (ParkingKit.CarKind.name), en orden.")]
        [SerializeField] string[] kinds = { "SedanGT", "Crossover", "HatchSport" };
        [Tooltip("Cómo se nombra cada auto en los avisos.")]
        [SerializeField] string[] labels = { "el sedán amarillo", "el crossover azul", "el hatch verde lima" };
        [Tooltip("Distancia (m) al jugador a la que se reserva cada auto.")]
        [SerializeField] Vector2 distance = new Vector2(70f, 150f);
        [Tooltip("Distancia mínima (m) entre dos autos del reto.")]
        [SerializeField] float minSeparation = 60f;
        [Tooltip("Si el jugador se aleja más que esto (m) de un auto que no ha encontrado, el auto se reubica cerca.")]
        [SerializeField] float relocateDistance = 220f;
        [Tooltip("Segundos tras empezar el nivel para avisar de los autos.")]
        [SerializeField] float introDelay = 12f;
        [Tooltip("-1 = aleatorio. Un valor fijo repite la elección (pruebas).")]
        [SerializeField] int debugSeed = -1;

        bool[] found, placed;
        Vector3[] positions;
        System.Random rng;

        public int Total => kinds.Length;
        public int FoundCount { get; private set; }
        public int Relocations { get; private set; }
        public bool IsFound(int i) => found != null && i >= 0 && i < found.Length && found[i];
        public bool IsPlaced(int i) => placed != null && i >= 0 && i < placed.Length && placed[i];
        public Vector3 TargetPosition(int i) => positions[i];
        public string Kind(int i) => kinds[i];

        void Awake()
        {
            Instance = this;
            found = new bool[kinds.Length];
            placed = new bool[kinds.Length];
            positions = new Vector3[kinds.Length];
            rng = debugSeed >= 0 ? new System.Random(debugSeed) : new System.Random(System.Environment.TickCount ^ 0x2F6B1C3);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        IEnumerator Start()
        {
            while (ParkingWorld.Instance == null || !ParkingWorld.Instance.IsReady || PlayerRoot.Instance == null) yield return null;
            for (int i = 0; i < kinds.Length; i++) Place(i);
            // Después de que la misión arrancó (StartMission borra los contadores).
            MissionManager.Instance?.SetProgress(objectiveId, FoundCount, kinds.Length);

            float wait = introDelay;
            while (wait > 0f) { wait -= Time.deltaTime; yield return null; }
            if (FoundCount < kinds.Length)
                GameEvents.RaiseToast($"En el estacionamiento hay un sedán amarillo, un crossover azul y un hatch verde lima únicos. Encuéntralos y revísalos ({PlayerInput.InteractLabel}).");

            var check = new WaitForSeconds(1f);
            while (FoundCount < kinds.Length)
            {
                yield return check;
                var world = ParkingWorld.Instance;
                var player = PlayerRoot.Instance;
                if (world == null || player == null) continue;
                Vector3 p = player.transform.position;
                for (int i = 0; i < kinds.Length; i++)
                {
                    if (found[i]) continue;
                    Vector3 d = positions[i] - p;
                    // Sin cajón (nunca se colocó o una pieza forzada, como la salida, ocupó su bloque) se coloca de nuevo.
                    bool lost = !placed[i] || !world.HasHuntStall(i);
                    // Si quedó muy lejos, se mueve cerca, pero solo si su bloque no está a la vista (no está generado).
                    bool far = new Vector2(d.x, d.z).magnitude > relocateDistance && !world.IsLoaded(world.ToChunk(positions[i]));
                    if ((lost || far) && Place(i)) Relocations++;
                }
            }
        }

        /// <summary>Reserva un cajón para el auto <paramref name="i"/>, lejos de los demás. Público para las pruebas.</summary>
        public bool Place(int i)
        {
            var world = ParkingWorld.Instance;
            var player = PlayerRoot.Instance;
            if (world == null || player == null) return false;
            var avoid = new System.Collections.Generic.List<Vector3>();
            for (int k = 0; k < kinds.Length; k++) if (k != i && placed[k] && !found[k]) avoid.Add(positions[k]);
            if (!world.ReserveHuntStall(i, kinds[i], player.transform.position, distance.x, distance.y, avoid, minSeparation, rng, out var pos)) return false;
            positions[i] = pos;
            placed[i] = true;
            return true;
        }

        public void OnFound(int i)
        {
            if (i < 0 || i >= kinds.Length || found[i]) return;
            found[i] = true;
            FoundCount++;
            ParkingWorld.Instance?.MarkHuntFound(i);
            GameEvents.RaiseToast($"Encontraste {labels[i]} ({FoundCount}/{kinds.Length}).");

            var mm = MissionManager.Instance;
            if (mm == null) return;
            mm.SetProgress(objectiveId, FoundCount, kinds.Length);
            if (FoundCount < kinds.Length) return;
            mm.Complete(objectiveId);
            // Los objetivos van en orden: si aún faltan firmas, este queda diferido y la salida espera.
            if (!mm.IsCompleted(objectiveId))
                GameEvents.RaiseToast($"Ya tienes los {kinds.Length} autos. Termina lo que falta para que aparezca la salida.");
        }
    }
}
