using System.Collections.Generic;
using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Interaction;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Figuras inmóviles de la biblioteca: siluetas humanas equivocadas (muy altas, pálidas, sin rasgos, cabeza ladeada) de
    /// espaldas entre las estanterías o sentadas leyendo con el libro al revés. No persiguen ni dañan: no tienen IA ni
    /// NavMeshAgent. Solo giran (<see cref="UnseenTurner"/>) o se cambian de sitio 1-2 m (<see cref="UnseenMover"/>) cuando el
    /// jugador no las ve.
    ///
    /// Cantidad: <see cref="BaseCount"/> en la primera visita y una más por cada nivel completado fuera de la biblioteca,
    /// hasta <see cref="MaxCount"/>. No depende de la dificultad. Se eligen al azar en cada visita entre los
    /// <see cref="FigureAnchor"/> que estén a <see cref="minDistanceFromDoors"/> m o más de las puertas-portal y de la recepción.
    ///
    /// Va en el objeto <c>_LibraryFigures</c> de la escena de la biblioteca, que crea <c>Aula 0 > Biblioteca: colocar figuras</c>.
    /// </summary>
    public class LibraryFigureSpawner : MonoBehaviour
    {
        public const int BaseCount = 3;
        public const int MaxCount = 8;

        [SerializeField] FigureAnchor[] anchors;
        [Tooltip("Distancia mínima (m) a cualquier puerta-portal de la biblioteca.")]
        [SerializeField] float minDistanceFromDoors = 3f;
        [Tooltip("Rectángulo (X, Z) del mostrador de recepción: las figuras quedan a la distancia mínima o más.")]
        [SerializeField] Rect receptionArea = new Rect(20.2f, 4.6f, 6.8f, 3.6f);
        [SerializeField] float minDistanceFromReception = 3f;
        [Tooltip("Distancia mínima al jugador al aparecer (para no taparle el paso al entrar).")]
        [SerializeField] float minDistanceFromPlayer = 2.5f;

        readonly List<GameObject> active = new List<GameObject>();

        public static LibraryFigureSpawner Instance { get; private set; }
        public IReadOnlyList<GameObject> Active => active;
        public int ActiveCount => active.Count;
        public FigureAnchor[] Anchors => anchors;
        public float MinDistanceFromDoors => minDistanceFromDoors;
        public float MinDistanceFromReception => minDistanceFromReception;
        public Rect ReceptionArea => receptionArea;

        /// <summary>
        /// Figuras para una partida con <paramref name="levelsCompleted"/> (<see cref="SaveData.levelsCompleted"/>). La biblioteca
        /// cuenta como nivel 1 al cruzar su primera puerta, por eso los niveles completados fuera de ella son levelsCompleted - 1.
        /// </summary>
        public static int ExpectedCount(int levelsCompleted) =>
            Mathf.Clamp(BaseCount + Mathf.Max(0, levelsCompleted - 1), BaseCount, MaxCount);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            if (anchors == null) return;
            foreach (var a in anchors)
                if (a != null && a.Figure != null) a.Figure.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            int count = ExpectedCount(SaveSystem.Data.levelsCompleted);
            var valid = ValidAnchors(DoorCenters());
            var player = PlayerRoot.Instance;
            if (player != null)
                valid.RemoveAll(a => Flat(a.transform.position - player.transform.position).magnitude < minDistanceFromPlayer);

            var chosen = Choose(valid, count, new System.Random(System.Environment.TickCount));
            foreach (var a in chosen)
            {
                a.Figure.SetActive(true);
                active.Add(a.Figure);
            }
            if (chosen.Count < count)
                Debug.LogWarning($"[LibraryFigureSpawner] Se pedían {count} figuras y solo hay {chosen.Count} puntos válidos. Vuelve a ejecutar «Aula 0 > Biblioteca: colocar figuras».");

            var sound = GetComponent<LibraryFigureAudio>();
            if (sound != null) sound.Track(active);
        }

        /// <summary>Muestra u oculta las figuras activas (para las pruebas y las capturas; no cambia cuáles están).</summary>
        public void SetVisible(bool visible)
        {
            foreach (var f in active)
                if (f != null)
                    foreach (var r in f.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }

        /// <summary>Centros de las puertas que funcionan como portal (todas menos las de cristal de la entrada).</summary>
        public static List<Vector3> DoorCenters()
        {
            var list = new List<Vector3>();
            foreach (var d in FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include))
                if (!d.IsEntranceGlass) list.Add(d.Center);
            return list;
        }

        /// <summary>Puntos con figura que cumplen las distancias mínimas a puertas y recepción.</summary>
        public List<FigureAnchor> ValidAnchors(List<Vector3> doorCenters)
        {
            var list = new List<FigureAnchor>();
            if (anchors == null) return list;
            foreach (var a in anchors)
                if (a != null && a.Figure != null && IsClear(a.transform.position, doorCenters, receptionArea, minDistanceFromDoors, minDistanceFromReception))
                    list.Add(a);
            return list;
        }

        public static bool IsClear(Vector3 p, List<Vector3> doorCenters, Rect reception, float minDoor, float minReception)
        {
            foreach (var c in doorCenters)
                if (Flat(p - c).magnitude < minDoor) return false;
            float dx = Mathf.Max(reception.xMin - p.x, 0f, p.x - reception.xMax);
            float dz = Mathf.Max(reception.yMin - p.z, 0f, p.z - reception.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz) >= minReception;
        }

        /// <summary>
        /// Elige <paramref name="count"/> puntos alternando de pie y sentadas (para que haya de los dos tipos) en orden aleatorio.
        /// Es estático para que las capturas del editor elijan igual con una semilla fija.
        /// </summary>
        public static List<FigureAnchor> Choose(List<FigureAnchor> valid, int count, System.Random rng)
        {
            var standing = new List<FigureAnchor>();
            var seated = new List<FigureAnchor>();
            foreach (var a in valid) (a.Kind == FigureAnchor.Pose.Standing ? standing : seated).Add(a);
            Shuffle(standing, rng);
            Shuffle(seated, rng);

            var result = new List<FigureAnchor>();
            int s = 0, t = 0;
            bool standingTurn = true;
            while (result.Count < count && (s < standing.Count || t < seated.Count))
            {
                if ((standingTurn && s < standing.Count) || t >= seated.Count) result.Add(standing[s++]);
                else result.Add(seated[t++]);
                standingTurn = !standingTurn;
            }
            return result;
        }

        static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
