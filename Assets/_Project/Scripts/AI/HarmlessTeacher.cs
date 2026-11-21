using UnityEngine;
using UnityEngine.AI;
using Aula0.Audio;

namespace Aula0.AI
{
    /// <summary>
    /// Profesor inofensivo (RF-25): patrulla su ruta y se queda un rato en cada punto, pero ignora por completo
    /// al jugador (no ve, no oye, no persigue ni captura). Se parece al hostil; la diferencia, aprendible pero
    /// sutil, es su paso regular (sin "arrastre" distorsionado) y un movimiento más calmado (RF-26, RF-28).
    /// Deliberadamente NO usa <see cref="TeacherAI"/>, para no entrar en <c>TeacherAI.All</c> (persecución,
    /// intensidad de cámara, bloqueo de escondites).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class HarmlessTeacher : MonoBehaviour
    {
        [SerializeField] EnemyDefinition definition;
        [SerializeField] PatrolRoute route;

        NavMeshAgent agent;
        float waitTimer, stuckTimer, stepDistance;
        int waypointIndex;
        bool waiting;

        void Awake() => agent = GetComponent<NavMeshAgent>();

        void Start()
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) agent.Warp(hit.position);
            else Debug.LogError("[HarmlessTeacher] " + name + " no está sobre un NavMesh. ¿Falta generar el NavMesh del nivel?", this);

            agent.speed = definition != null ? definition.patrolSpeed : 1.1f;
            if (route != null && route.Count > 0)
            {
                waypointIndex = route.NearestIndex(transform.position);
                agent.SetDestination(route.GetPoint(waypointIndex));
            }
        }

        void Update()
        {
            if (route == null || route.Count == 0 || !agent.isOnNavMesh) return;
            float dt = Time.deltaTime;

            if (waiting)
            {
                waitTimer -= dt;
                if (waitTimer <= 0f)
                {
                    waiting = false;
                    agent.isStopped = false;
                    waypointIndex = (waypointIndex + 1) % route.Count;
                    agent.SetDestination(route.GetPoint(waypointIndex));
                    stuckTimer = 0f;
                }
            }
            else
            {
                stuckTimer += dt;
                if ((!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f) || stuckTimer > 25f)
                {
                    waiting = true;
                    var wait = definition != null ? definition.waypointWait : new Vector2(2f, 4f);
                    waitTimer = Random.Range(wait.x, wait.y);
                    agent.isStopped = true;
                }
            }

            PlayFootsteps(dt);
        }

        void PlayFootsteps(float dt)
        {
            float speed = agent.velocity.magnitude;
            if (speed < 0.2f) return;
            stepDistance += speed * dt;
            if (stepDistance < 0.9f) return;
            stepDistance = 0f;
            var lib = AudioService.Lib;
            // Pasos regulares: clips de pasos normales a tono natural (el hostil usa teacherSteps a tono grave).
            if (lib != null) AudioService.PlaySfx(lib.footstepsTile, transform.position, 0.8f, 20f, 0.05f, 1f);
        }
    }
}
