using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.AI
{
    public enum TeacherState { Patrol, Investigate, Chase, Search, ReturnToPatrol, Capture }

    /// <summary>
    /// Profesor hostil. Máquina de estados: Patrullaje → Investigación → Persecución → Búsqueda →
    /// Regreso al patrullaje, y Captura al alcanzar al jugador. Navega con NavMesh y percibe por
    /// vista (cono + línea de visión), luz de la linterna y ruido de las carreras.
    /// Los valores salen de <see cref="EnemyDefinition"/> y se ajustan con el perfil de dificultad de la partida
    /// (<see cref="Effective"/>), sin modificar el asset, que es compartido entre profesores.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class TeacherAI : MonoBehaviour
    {
        public static readonly List<TeacherAI> All = new List<TeacherAI>();

        /// <summary>Algún profesor persigue al jugador y lo está viendo (impide esconderse).</summary>
        public static bool IsChasingWithSight
        {
            get
            {
                foreach (var t in All) if (t.State == TeacherState.Chase && t.CanSeePlayer) return true;
                return false;
            }
        }

        /// <summary>Valores de percepción y persecución ya ajustados por la dificultad.</summary>
        public readonly struct Stats
        {
            public readonly float viewDistance, lightNoticeRange, hearing, awarenessPerSecond, loseSightSeconds, searchSeconds, chaseSpeed;

            public Stats(float viewDistance, float lightNoticeRange, float hearing, float awarenessPerSecond, float loseSightSeconds, float searchSeconds, float chaseSpeed)
            {
                this.viewDistance = viewDistance; this.lightNoticeRange = lightNoticeRange; this.hearing = hearing;
                this.awarenessPerSecond = awarenessPerSecond; this.loseSightSeconds = loseSightSeconds;
                this.searchSeconds = searchSeconds; this.chaseSpeed = chaseSpeed;
            }
        }

        /// <summary>
        /// Valores efectivos de un profesor para una dificultad: multiplicadores de <see cref="DifficultyProfile"/> sobre
        /// la definición, con visión entre 6 y 20 m y persecución ≤ 3.5 m/s (3.8 solo el Profesor Principal).
        /// Función pura: la usan también <c>DetectionProbe</c> y el verificador de la curva.
        /// </summary>
        public static Stats Effective(EnemyDefinition def, Difficulty difficulty, bool boss = false)
        {
            var p = DifficultyInfo.Profile(difficulty);
            float cap = boss ? DifficultyInfo.MaxBossChaseSpeed : DifficultyInfo.MaxChaseSpeed;
            return new Stats(
                Mathf.Clamp(def.viewDistance * p.viewMul, DifficultyInfo.MinViewDistance, DifficultyInfo.MaxViewDistance),
                def.lightNoticeRange * p.lightNoticeMul,
                def.hearingMultiplier * p.hearingMul,
                def.awarenessPerSecond * p.alertMul,
                def.loseSightSeconds * p.loseSightMul,
                def.searchSeconds * p.searchMul,
                Mathf.Min(def.chaseSpeed * p.chaseMul, cap));
        }

        [SerializeField] EnemyDefinition definition;
        [SerializeField] PatrolRoute route;
        [SerializeField] Transform eyes;

        /// <summary>Convención: el jefe del Nivel 8 se llama «ProfesorPrincipal» (puede perseguir a 3.8 m/s).</summary>
        bool IsBoss => name.StartsWith("ProfesorPrincipal");
        Stats stats;

        NavMeshAgent agent;
        PlayerRoot player;

        public TeacherState State { get; private set; } = TeacherState.Patrol;
        public bool CanSeePlayer { get; private set; }
        public float Awareness => awareness;

        float awareness, unseenTimer, stateTimer, waitTimer, searchTimer, lightCooldown, noiseCooldown, repathTimer, stepDistance, stuckTimer;
        float noiseSeed;
        int waypointIndex;
        bool waiting, arrivedAtStimulus, rushInvestigate;
        Vector3 lastKnown;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            noiseSeed = Random.value * 100f;
            if (definition != null) stats = Effective(definition, SaveSystem.CurrentDifficulty, IsBoss);
        }

        void Start()
        {
            if (eyes == null) eyes = transform;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) agent.Warp(hit.position);
            else Debug.LogError("[TeacherAI] " + name + " no está sobre un NavMesh. ¿Falta generar el NavMesh del nivel?", this);

            EnterPatrol();
        }

        void Update()
        {
            if (!agent.isOnNavMesh) return;
            if (player == null) { player = PlayerRoot.Instance; if (player == null) return; }
            if (State == TeacherState.Capture) return;

            float dt = Time.deltaTime;
            lightCooldown -= dt;
            noiseCooldown -= dt;

            Perceive(dt);

            switch (State)
            {
                case TeacherState.Patrol: UpdatePatrol(dt); break;
                case TeacherState.Investigate: UpdateInvestigate(dt); break;
                case TeacherState.Chase: UpdateChase(dt); break;
                case TeacherState.Search: UpdateSearch(dt); break;
                case TeacherState.ReturnToPatrol: UpdateReturn(dt); break;
            }

            PlayFootsteps(dt);
        }

        void LateUpdate()
        {
            // Un solo profesor escribe el estado global de persecución (postprocesado y sacudida de cámara).
            if (All.Count == 0 || All[0] != this || player == null) return;
            float chase = 0f, shake = 0f;
            foreach (var t in All)
            {
                if (t.State == TeacherState.Chase || t.State == TeacherState.Capture)
                {
                    chase = 1f;
                    float d = Vector3.Distance(t.transform.position, player.transform.position);
                    shake = Mathf.Max(shake, Mathf.Clamp01(1f - d / 7f));
                }
                else if (t.awareness > 0.3f) chase = Mathf.Max(chase, t.awareness * 0.4f);
            }
            GameEvents.ChaseIntensity = Mathf.MoveTowards(GameEvents.ChaseIntensity, chase, Time.deltaTime * (chase > GameEvents.ChaseIntensity ? 1.5f : 0.5f));
            GameEvents.CameraShake = Mathf.MoveTowards(GameEvents.CameraShake, shake, Time.deltaTime * 3f);
        }

        // ---------- Percepción ----------

        void Perceive(float dt)
        {
            var def = definition;
            bool hidden = player.Hide != null && player.Hide.IsHidden;
            Vector3 eye = eyes.position;
            Vector3 target = player.TargetPoint;
            Vector3 to = target - eye;
            float distance = to.magnitude;

            bool los = false, inFov = false;
            if (!hidden && distance <= stats.viewDistance)
            {
                Vector3 flat = Vector3.ProjectOnPlane(to, Vector3.up);
                inFov = distance < 1.5f || Vector3.Angle(transform.forward, flat) <= def.fieldOfView * 0.5f;
                los = inFov && HasLineOfSight(eye, target);
            }
            CanSeePlayer = !hidden && inFov && los;

            var flash = Flashlight.Instance;
            bool lightOn = flash != null && flash.IsOn;

            if (CanSeePlayer)
            {
                float gain = stats.awarenessPerSecond * Mathf.Lerp(1.6f, 0.5f, Mathf.Clamp01(distance / stats.viewDistance));
                if (lightOn) gain *= def.lightMultiplier;
                if (player.Motor.IsCrouching) gain *= def.crouchMultiplier;
                if (player.Motor.IsRunning) gain *= def.runMultiplier;
                awareness = distance <= def.instantDetectRange ? 1f : awareness + gain * dt;
                lastKnown = player.transform.position;
            }
            else awareness -= 0.5f * dt;
            awareness = Mathf.Clamp01(awareness);

            if (hidden) { awareness = 0f; return; }
            if (awareness >= 1f && State != TeacherState.Chase) { EnterChase(); return; }
            if (State == TeacherState.Chase) return;

            // Luz de la linterna con línea de visión (aunque esté fuera del cono visual).
            if (lightOn && lightCooldown <= 0f && distance <= stats.lightNoticeRange && HasLineOfSight(eye, flash.Spot.transform.position))
            {
                lightCooldown = 4f;
                Stimulus(player.transform.position);
                return;
            }

            // Ruido: correr se oye lejos; sin línea de visión el radio se reduce.
            float radius = player.Noise.CurrentRadius * stats.hearing;
            if (radius > 0f && noiseCooldown <= 0f)
            {
                float flatDistance = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up).magnitude;
                if (flatDistance <= radius * (los ? 1f : 0.6f))
                {
                    noiseCooldown = 1.2f;
                    Stimulus(player.transform.position);
                }
            }
        }

        bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<PlayerRoot>() != null;
            return true;
        }

        void Stimulus(Vector3 position, bool rush = false)
        {
            if (State == TeacherState.Chase || State == TeacherState.Capture) return;
            lastKnown = position;
            EnterInvestigate(position, rush);
        }

        /// <summary>
        /// Notifica un ruido fuerte puntual (p. ej. chispazo eléctrico al fallar el minijuego de cortacircuitos en CECADEC)
        /// para que los profesores hostiles dentro del radio acudan a investigar esa posición.
        /// Si <paramref name="rush"/> es true, corren rápido hasta la fuente del ruido y vuelven a caminar tras revisar.
        /// </summary>
        public static void NotifyLoudNoise(Vector3 position, float maxDistance = 24f, bool rush = false)
        {
            foreach (var t in All)
            {
                if (t == null) continue;
                float d = Vector3.Distance(t.transform.position, position);
                if (d <= maxDistance * (t.definition != null ? t.stats.hearing : 1f))
                {
                    t.Stimulus(position, rush);
                }
            }
        }

        // ---------- Estados ----------

        void EnterPatrol()
        {
            State = TeacherState.Patrol;
            agent.isStopped = false;
            agent.speed = definition.patrolSpeed;
            waiting = false;
            stuckTimer = 0f;
            if (route != null && route.Count > 0)
            {
                waypointIndex = route.NearestIndex(transform.position);
                agent.SetDestination(route.GetPoint(waypointIndex));
            }
        }

        void UpdatePatrol(float dt)
        {
            agent.speed = definition.patrolSpeed * Stutter(0.85f, 1.15f);
            if (route == null || route.Count == 0) return;

            if (waiting)
            {
                waitTimer -= dt;
                if (waitTimer > 0f) return;
                waiting = false;
                agent.isStopped = false;
                waypointIndex = Random.value < definition.randomWaypointChance ? Random.Range(0, route.Count) : (waypointIndex + 1) % route.Count;
                agent.SetDestination(route.GetPoint(waypointIndex));
                stuckTimer = 0f;
                return;
            }

            stuckTimer += dt;
            if (HasArrived() || stuckTimer > 25f)
            {
                waiting = true;
                waitTimer = Random.Range(definition.waypointWait.x, definition.waypointWait.y);
                agent.isStopped = true;
            }
        }

        void EnterInvestigate(Vector3 position, bool rush = false)
        {
            State = TeacherState.Investigate;
            rushInvestigate = rush;
            agent.isStopped = false;
            agent.speed = rushInvestigate ? stats.chaseSpeed : definition.investigateSpeed;
            arrivedAtStimulus = false;
            stateTimer = definition.investigateLookSeconds;
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
            else agent.SetDestination(position);
        }

        void UpdateInvestigate(float dt)
        {
            float spd = rushInvestigate ? stats.chaseSpeed : definition.investigateSpeed;
            agent.speed = spd * Stutter(0.85f, 1.2f);
            if (!arrivedAtStimulus)
            {
                if (HasArrived()) { arrivedAtStimulus = true; rushInvestigate = false; agent.isStopped = true; }
                return;
            }
            transform.Rotate(0f, 70f * dt, 0f);
            stateTimer -= dt;
            if (stateTimer <= 0f) EnterSearch(stats.searchSeconds * 0.5f);
        }

        void EnterChase()
        {
            State = TeacherState.Chase;
            agent.isStopped = false;
            awareness = 1f;
            unseenTimer = 0f;
            repathTimer = 0f;
            lastKnown = player.transform.position;
        }

        void UpdateChase(float dt)
        {
            agent.speed = stats.chaseSpeed * Stutter(0.85f, 1.15f);
            bool hidden = player.Hide != null && player.Hide.IsHidden;

            if (CanSeePlayer) unseenTimer = 0f; else unseenTimer += dt;

            repathTimer -= dt;
            if (repathTimer <= 0f)
            {
                repathTimer = 0.15f;
                agent.SetDestination(CanSeePlayer ? player.transform.position : lastKnown);
            }

            if (!hidden && IsWithinCatchRange())
            {
                Capture();
                return;
            }

            bool atLastKnown = HasArrived() && !CanSeePlayer;
            if (unseenTimer > stats.loseSightSeconds || (hidden && (atLastKnown || unseenTimer > 1f)) || atLastKnown && unseenTimer > 1f)
                EnterSearch(stats.searchSeconds);
        }

        bool IsWithinCatchRange()
        {
            Vector3 d = player.transform.position - transform.position;
            return Mathf.Abs(d.y) < 1.8f && new Vector2(d.x, d.z).magnitude <= definition.catchDistance;
        }

        void EnterSearch(float seconds)
        {
            State = TeacherState.Search;
            agent.isStopped = false;
            agent.speed = definition.investigateSpeed;
            searchTimer = seconds;
            waiting = false;
            PickSearchPoint();
        }

        void UpdateSearch(float dt)
        {
            agent.speed = definition.investigateSpeed * Stutter(0.85f, 1.2f);
            searchTimer -= dt;
            if (searchTimer <= 0f) { EnterReturn(); return; }

            if (waiting)
            {
                waitTimer -= dt;
                transform.Rotate(0f, 55f * dt, 0f);
                if (waitTimer <= 0f) { waiting = false; agent.isStopped = false; PickSearchPoint(); }
            }
            else if (HasArrived())
            {
                waiting = true;
                waitTimer = Random.Range(1f, 1.8f);
                agent.isStopped = true;
            }
        }

        void PickSearchPoint()
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 candidate = lastKnown + Random.insideUnitSphere * definition.searchRadius;
                candidate.y = lastKnown.y;
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                    return;
                }
            }
            agent.SetDestination(lastKnown);
        }

        void EnterReturn()
        {
            State = TeacherState.ReturnToPatrol;
            agent.isStopped = false;
            agent.speed = definition.patrolSpeed;
            if (route != null && route.Count > 0) agent.SetDestination(route.GetPoint(route.NearestIndex(transform.position)));
        }

        void UpdateReturn(float dt)
        {
            agent.speed = definition.patrolSpeed * Stutter(0.85f, 1.15f);
            if (route == null || route.Count == 0 || HasArrived()) EnterPatrol();
        }

        void Capture()
        {
            State = TeacherState.Capture;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;

            Vector3 flat = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);

            GameState.SetCaptured(true);
            if (player.Hide != null) player.Hide.ForceRelease();
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.capture, player.transform.position, 1f, 30f, 0.02f);
            GameEvents.RaisePlayerCaptured();
        }

        // ---------- Utilidades ----------

        bool HasArrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;

        /// <summary>Velocidad "antinatural": varía de forma irregular, sin transiciones suaves.</summary>
        float Stutter(float min, float max) => Mathf.Lerp(min, max, Mathf.PerlinNoise(Time.time * 1.3f, noiseSeed));

        void PlayFootsteps(float dt)
        {
            float speed = agent.velocity.magnitude;
            if (speed < 0.2f) return;
            stepDistance += speed * dt;
            float stride = (State == TeacherState.Chase || (State == TeacherState.Investigate && rushInvestigate)) ? 1.5f : 1.0f;
            if (stepDistance < stride) return;
            stepDistance = 0f;
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.teacherSteps, transform.position, 0.9f, 24f, 0.1f, 0.78f);
        }

        void OnDrawGizmosSelected()
        {
            if (definition == null) return;
            Gizmos.color = Color.yellow;
            Vector3 p = (eyes != null ? eyes : transform).position;
            float view = Application.isPlaying ? stats.viewDistance : definition.viewDistance;
            Gizmos.DrawRay(p, Quaternion.Euler(0f, -definition.fieldOfView * 0.5f, 0f) * transform.forward * view);
            Gizmos.DrawRay(p, Quaternion.Euler(0f, definition.fieldOfView * 0.5f, 0f) * transform.forward * view);
        }
    }
}
