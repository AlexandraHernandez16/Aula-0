using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Aula0.Audio;

namespace Aula0.AI
{
    /// <summary>
    /// Profesor inofensivo (GDD §12 y §21, RF-25/RF-26/RF-28).
    /// Patrulla o permanece en su ruta fija sobre el NavMesh ignorando por completo al jugador
    /// (incluso si lo ilumina con la linterna o pasa corriendo a su lado). Su función es generar
    /// incertidumbre visual frente a los profesores hostiles, diferenciándose por un paso constante
    /// sin tics erráticos y cadencia de pasos regular.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class HarmlessTeacherAI : MonoBehaviour
    {
        public static readonly List<HarmlessTeacherAI> All = new List<HarmlessTeacherAI>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        [SerializeField] PatrolRoute route;
        [Tooltip("Velocidad constante de caminata durante su rutina docente.")]
        [SerializeField] float walkSpeed = 1.15f;
        [Tooltip("Segundos que permanece detenido en cada punto revisando notas o pizarrón.")]
        [SerializeField] Vector2 routinePauseSeconds = new Vector2(2.5f, 5.0f);

        NavMeshAgent agent;
        int waypointIndex;
        bool pausing;
        float pauseTimer;
        float stepDistance;
        float stuckTimer;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
        }

        void Start()
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                agent.Warp(hit.position);

            agent.speed = walkSpeed;
            if (route != null && route.Count > 0)
            {
                waypointIndex = route.NearestIndex(transform.position);
                agent.isStopped = false;
                agent.SetDestination(route.GetPoint(waypointIndex));
            }
        }

        void Update()
        {
            if (agent == null || !agent.isOnNavMesh || route == null || route.Count == 0) return;

            float dt = Time.deltaTime;
            agent.speed = walkSpeed;

            if (pausing)
            {
                pauseTimer -= dt;
                // Pequeño giro suave de rutina docente (como si revisara un monitor o pizarrón)
                transform.Rotate(0f, Mathf.Sin(Time.time * 1.1f) * 14f * dt, 0f);
                if (pauseTimer <= 0f)
                {
                    pausing = false;
                    agent.isStopped = false;
                    waypointIndex = (waypointIndex + 1) % route.Count;
                    agent.SetDestination(route.GetPoint(waypointIndex));
                    stuckTimer = 0f;
                }
                return;
            }

            stuckTimer += dt;
            bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;
            if (arrived || stuckTimer > 25f)
            {
                pausing = true;
                pauseTimer = Random.Range(routinePauseSeconds.x, routinePauseSeconds.y);
                agent.isStopped = true;
            }

            PlayRegularFootsteps(dt);
        }

        void PlayRegularFootsteps(float dt)
        {
            float speed = agent.velocity.magnitude;
            if (speed < 0.2f) return;
            stepDistance += speed * dt;
            if (stepDistance < 1.15f) return;
            stepDistance = 0f;
            var lib = AudioService.Lib;
            // Pasos regulares (tono 1.0f sin distorsión grave) para que el jugador atento pueda distinguirlos
            if (lib != null) AudioService.PlaySfx(lib.teacherSteps, transform.position, 0.65f, 18f, 0.03f, 1.0f);
        }
    }
}
