using UnityEngine;
using UnityEngine.AI;
using Aula0.Player;

namespace Aula0.AI
{
    /// <summary>
    /// Ruta de patrullaje que acompaña al jugador en un nivel sin bordes (estacionamiento infinito, Nivel 7). Mueve los hijos
    /// de la <see cref="PatrolRoute"/> (sus waypoints) a un anillo alrededor del jugador cada vez que este se aleja lo
    /// suficiente o pasa cierto tiempo. <see cref="TeacherAI"/> y <see cref="HarmlessTeacherAI"/> no cambian: siguen leyendo
    /// los waypoints de su ruta, que simplemente ya no están quietos.
    /// </summary>
    [RequireComponent(typeof(PatrolRoute))]
    public class DynamicPatrolRoute : MonoBehaviour
    {
        [Tooltip("Radio (m) del anillo de waypoints alrededor del jugador.")]
        [SerializeField] Vector2 radius = new Vector2(18f, 42f);
        [Tooltip("Se recoloca cuando el jugador se aleja esto (m) del centro anterior…")]
        [SerializeField] float recenterDistance = 26f;
        [Tooltip("…o cada tantos segundos.")]
        [SerializeField] float recenterSeconds = 50f;
        [Tooltip("Desfase del anillo (grados) para que dos rutas no coincidan.")]
        [SerializeField] float angleOffset;

        PatrolRoute route;
        Vector3 center;
        float timer;
        bool placed;

        public int Recenters { get; private set; }
        public Vector3 Center => center;

        void Awake() => route = GetComponent<PatrolRoute>();

        void Start() => Recenter();

        void Update()
        {
            var player = PlayerRoot.Instance;
            if (player == null) return;
            timer += Time.deltaTime;
            Vector3 p = player.transform.position;
            if (!placed || timer > recenterSeconds || new Vector2(p.x - center.x, p.z - center.z).magnitude > recenterDistance) Recenter();
        }

        /// <summary>Reparte los waypoints alrededor del jugador sobre el NavMesh. Público para la prueba de flujo.</summary>
        public void Recenter()
        {
            var player = PlayerRoot.Instance;
            if (player == null || route == null || route.Count == 0) return;
            timer = 0f;
            center = player.transform.position;
            int n = route.Count, ok = 0;
            float spin = Random.Range(0f, 360f) + angleOffset;
            for (int i = 0; i < n; i++)
            {
                float a = (spin + i * 360f / n + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                for (int tries = 0; tries < 4; tries++)
                {
                    float r = Random.Range(radius.x, radius.y);
                    Vector3 p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 6f, NavMesh.AllAreas)) continue;
                    transform.GetChild(i).position = hit.position;
                    ok++;
                    break;
                }
            }
            placed = ok > 0;
            if (placed) Recenters++;
        }
    }
}
