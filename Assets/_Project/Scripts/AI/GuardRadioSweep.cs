using UnityEngine;
using UnityEngine.AI;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.AI
{
    /// <summary>
    /// Ritmo del Nivel 7: el estacionamiento es enorme y solo hay un guardia hostil. Cada cierto tiempo su radio suelta
    /// estática y el guardia va a revisar una zona APROXIMADA cerca del jugador (nunca su posición exacta), usando el mismo
    /// estímulo que un ruido fuerte (<see cref="TeacherAI.NotifyLoudNoise"/>). La estática se oye desde donde está el guardia,
    /// así que es una pista diegética: el jugador sabe que viene y desde dónde.
    /// No hace nada si el jugador está escondido, si el guardia ya está cerca o si ya investiga o persigue.
    /// </summary>
    [RequireComponent(typeof(TeacherAI))]
    public class GuardRadioSweep : MonoBehaviour
    {
        [Tooltip("Segundos entre una llamada de radio y la siguiente.")]
        [SerializeField] Vector2 intervalSeconds = new Vector2(55f, 95f);
        [Tooltip("Espera antes de la primera llamada (deja explorar con calma al principio).")]
        [SerializeField] float firstDelay = 75f;
        [Tooltip("Distancia del punto a revisar respecto al jugador (m): nunca su posición exacta.")]
        [SerializeField] Vector2 offsetRange = new Vector2(14f, 26f);
        [Tooltip("Solo se activa si el guardia está más lejos que esto del jugador (m).")]
        [SerializeField] float minDistanceToGuard = 28f;
        [SerializeField] AudioClip[] radioClips;

        TeacherAI ai;
        GuardVisual visual;
        float timer;

        /// <summary>Última zona que la radio mandó revisar (para pruebas y depuración).</summary>
        public Vector3 LastSweepPoint { get; private set; }
        public int SweepCount { get; private set; }

        void Awake()
        {
            ai = GetComponent<TeacherAI>();
            timer = firstDelay;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;

            var player = PlayerRoot.Instance;
            if (player == null || !GameState.PlayerControl || (player.Hide != null && player.Hide.IsBusy))
            {
                timer = 10f;
                return;
            }
            if (ai.State != TeacherState.Patrol && ai.State != TeacherState.ReturnToPatrol)
            {
                timer = 15f;
                return;
            }
            if (Vector3.Distance(transform.position, player.transform.position) < minDistanceToGuard)
            {
                timer = 20f;
                return;
            }

            timer = Random.Range(intervalSeconds.x, intervalSeconds.y);
            TrySweep(player.transform.position);
        }

        /// <summary>Manda al guardia a revisar una zona aproximada alrededor de <paramref name="around"/>.</summary>
        public bool TrySweep(Vector3 around)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(offsetRange.x, offsetRange.y);
                Vector3 candidate = around + new Vector3(dir.x, 0f, dir.y);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 4f, NavMesh.AllAreas)) continue;

                if (radioClips != null && radioClips.Length > 0)
                {
                    var clip = radioClips[Random.Range(0, radioClips.Length)];
                    if (visual == null) visual = GetComponentInChildren<GuardVisual>();
                    if (visual != null) visual.PlayRadio(clip, 0.9f);
                    else AudioService.PlaySfx(radioClips, transform.position + Vector3.up * 1.3f, 0.9f, 45f, 0.05f);
                }
                LastSweepPoint = hit.position;
                SweepCount++;
                TeacherAI.NotifyLoudNoise(hit.position, 100000f);
                return true;
            }
            return false;
        }
    }
}
