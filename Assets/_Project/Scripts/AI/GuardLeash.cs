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
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardLeash : MonoBehaviour
    {
        [Tooltip("Más lejos que esto (m) del jugador, el guardia se recoloca.")]
        [SerializeField] float maxDistance = 72f;
        [Tooltip("Distancia (m) al jugador del punto donde reaparece.")]
        [SerializeField] Vector2 respawnDistance = new Vector2(38f, 55f);
        [SerializeField] float checkSeconds = 1f;

        NavMeshAgent agent;
        TeacherAI hostile;
        float timer;

        public int Relocations { get; private set; }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            hostile = GetComponent<TeacherAI>();
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = checkSeconds;
            var player = PlayerRoot.Instance;
            if (player == null) return;
            if (hostile != null && agent.isOnNavMesh && hostile.State != TeacherState.Patrol && hostile.State != TeacherState.ReturnToPatrol) return;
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
                if (!NavMesh.SamplePosition(q, out NavMeshHit hit, 6f, NavMesh.AllAreas)) continue;
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(hit.position, start.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                if (cam != null)
                {
                    Vector3 v = cam.WorldToViewportPoint(hit.position + Vector3.up);
                    if (v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f) continue;
                }
                agent.Warp(hit.position);
                if (agent.isOnNavMesh) agent.ResetPath();
                Relocations++;
                return true;
            }
            return false;
        }
    }
}
