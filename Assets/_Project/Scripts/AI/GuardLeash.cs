using UnityEngine;
using UnityEngine.AI;
using Aula0.Player;

namespace Aula0.AI
{
    /// <summary>
    /// Mantiene a un guardia cerca del jugador en un nivel sin bordes (Nivel 7). El NavMesh solo existe alrededor del
    /// jugador: si el guardia se queda muy lejos (o fuera del NavMesh tras una reconstrucción), reaparece en un punto
    /// caminable a cierta distancia, de preferencia a espaldas del jugador y nunca a la vista. No interfiere con la
    /// persecución, la búsqueda ni la captura.
    ///
    /// Con un ancla (<see cref="SetAnchor"/>, p. ej. la firma activa) la correa mide desde el ancla: si el guardia se aleja
    /// de ella, reaparece a su alrededor, fuera de la vista y nunca encima del jugador. Si alrededor del ancla todavía no hay
    /// NavMesh (el jugador está lejos) y el guardia quedó fuera del NavMesh, vuelve a la correa normal hasta que se pueda.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardLeash : MonoBehaviour
    {
        [Tooltip("Más lejos que esto (m) del jugador, el guardia se recoloca.")]
        [SerializeField] float maxDistance = 72f;
        [Tooltip("Distancia (m) al jugador del punto donde reaparece.")]
        [SerializeField] Vector2 respawnDistance = new Vector2(38f, 55f);
        [SerializeField] float checkSeconds = 1f;
        [Header("Con ancla (guardia de las firmas, Nivel 7)")]
        [Tooltip("Más lejos que esto (m) del ancla, el guardia vuelve a ella.")]
        [SerializeField] float anchorMaxDistance = 35f;
        [Tooltip("Distancia (m) al ancla del punto donde reaparece.")]
        [SerializeField] Vector2 anchorRespawnDistance = new Vector2(8f, 22f);
        [Tooltip("Nunca reaparece a menos de esto (m) del jugador.")]
        [SerializeField] float minPlayerDistance = 25f;
        [Tooltip("Si no hay otro sitio, puede reaparecer en el campo de visión, pero solo a más de esto (m): la niebla lo oculta.")]
        [SerializeField] float seenOkDistance = 40f;

        NavMeshAgent agent;
        TeacherAI hostile;
        float timer;
        bool hasAnchor;
        Vector3 anchor;

        public int Relocations { get; private set; }
        public bool HasAnchor => hasAnchor;
        public Vector3 Anchor => anchor;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            hostile = GetComponent<TeacherAI>();
        }

        /// <summary>Ancla la correa a un punto (<c>null</c> = al jugador, como siempre).</summary>
        public void SetAnchor(Vector3? point)
        {
            hasAnchor = point.HasValue;
            if (hasAnchor) anchor = point.Value;
            timer = 0f; // se revisa en el siguiente fotograma
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = checkSeconds;
            var player = PlayerRoot.Instance;
            if (player == null) return;
            if (hostile != null && agent.isOnNavMesh && hostile.State != TeacherState.Patrol && hostile.State != TeacherState.ReturnToPatrol) return;

            if (hasAnchor)
            {
                Vector3 da = transform.position - anchor;
                if (agent.isOnNavMesh && new Vector2(da.x, da.z).magnitude <= anchorMaxDistance) return;
                if (RelocateNearAnchor()) return;
                if (agent.isOnNavMesh) return; // espera a que haya NavMesh junto al ancla
            }

            Vector3 d = transform.position - player.transform.position;
            if (agent.isOnNavMesh && new Vector2(d.x, d.z).magnitude <= maxDistance) return;
            Relocate();
        }

        /// <summary>Busca un punto caminable lejos de la vista del jugador y lleva ahí al guardia. Público para pruebas.</summary>
        public bool Relocate()
        {
            var player = PlayerRoot.Instance;
            if (player == null) return false;
            Vector3 p = player.transform.position;
            var cam = Camera.main;
            Vector3 look = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : player.transform.forward;
            if (!NavMesh.SamplePosition(p, out NavMeshHit start, 3f, NavMesh.AllAreas)) return false;
            for (int tries = 0; tries < 24; tries++)
            {
                // Las primeras tentativas, a espaldas del jugador; después, cualquier lado fuera de su campo de visión.
                float spread = tries < 10 ? 70f : 125f;
                float a = Random.Range(-spread, spread);
                Vector3 dir = Quaternion.Euler(0f, 180f + a, 0f) * (look.sqrMagnitude > 0.01f ? look : Vector3.forward);
                Vector3 q = p + dir * Random.Range(respawnDistance.x, respawnDistance.y);
                if (TryWarp(q, start.position, cam, false)) return true;
            }
            return false;
        }

        /// <summary>
        /// Lleva al guardia a un punto caminable alrededor del ancla, conectado con el jugador, a más de
        /// <see cref="minPlayerDistance"/> de él y fuera de su vista (o muy lejos, entre la niebla). Público para pruebas.
        /// </summary>
        public bool RelocateNearAnchor()
        {
            var player = PlayerRoot.Instance;
            if (player == null || !hasAnchor) return false;
            Vector3 p = player.transform.position;
            var cam = Camera.main;
            if (!NavMesh.SamplePosition(p, out NavMeshHit start, 3f, NavMesh.AllAreas)) return false;
            for (int tries = 0; tries < 30; tries++)
            {
                float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                Vector3 q = anchor + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(anchorRespawnDistance.x, anchorRespawnDistance.y);
                if (TryWarp(q, start.position, cam, tries >= 18)) return true;
            }
            return false;
        }

        bool TryWarp(Vector3 q, Vector3 playerOnNav, Camera cam, bool allowSeenFar)
        {
            if (!NavMesh.SamplePosition(q, out NavMeshHit hit, 6f, NavMesh.AllAreas)) return false;
            float toPlayer = new Vector2(hit.position.x - playerOnNav.x, hit.position.z - playerOnNav.z).magnitude;
            if (hasAnchor && toPlayer < minPlayerDistance) return false;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(hit.position, playerOnNav, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            if (cam != null)
            {
                Vector3 v = cam.WorldToViewportPoint(hit.position + Vector3.up);
                bool seen = v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f;
                if (seen && !(allowSeenFar && toPlayer >= seenOkDistance)) return false;
            }
            agent.Warp(hit.position);
            if (agent.isOnNavMesh) agent.ResetPath();
            Relocations++;
            return true;
        }
    }
}
