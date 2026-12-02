using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Interaction;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Apagón al cumplirse un objetivo (Nivel 3: apagar los monitores). La luz de las lámparas está horneada, así que se simula:
    /// un Volume oscurece la escena, los paneles de las lámparas se apagan, se cortan los fluorescentes que parpadean y los
    /// monitores, y la linterna gana intensidad para compensar. Unos segundos después un chispazo atrae a los profesores
    /// hostiles hacia el breaker (<see cref="TeacherAI.NotifyLoudNoise"/>): investigan el ruido, no al jugador.
    /// Va en un objeto que siempre está activo.
    /// </summary>
    public class BlackoutController : MonoBehaviour
    {
        [SerializeField] string objectiveId = "shutdown_monitors";
        [Tooltip("Volume global con el perfil de apagón; empieza con weight 0.")]
        [SerializeField] Volume volume;
        [SerializeField] float fadeSeconds = 1.2f;
        [Tooltip("Paneles emisivos de las lámparas encendidas.")]
        [SerializeField] Renderer[] panels;
        [SerializeField] Material offPanelMaterial;
        [Tooltip("Fluorescentes que parpadean: se detienen, se apaga su luz y su panel queda apagado.")]
        [SerializeField] FlickerLight[] flickers;
        [Tooltip("Luces de tiempo real que se apagan (p. ej. las de la escalera).")]
        [SerializeField] Light[] lights;
        [Tooltip("Monitores que se apagan con el corte (sin contar para la misión).")]
        [SerializeField] MonitorSwitch[] monitors;
        [Tooltip("Multiplicador de la linterna durante el apagón.")]
        [SerializeField] float flashlightBoost = 2.5f;
        [Header("Chispazo")]
        [SerializeField] Transform noiseSource;
        [Tooltip("Segundos entre bajar el breaker y el chispazo que atrae a los profesores (ventaja del jugador).")]
        [SerializeField] float noiseDelay = 3f;
        [Tooltip("Radio (m) en el que los profesores hostiles oyen el chispazo.")]
        [SerializeField] float noiseRadius = 60f;

        MissionManager missions;

        public bool IsActive { get; private set; }
        /// <summary>Peso actual del oscurecimiento (0-1).</summary>
        public float Level => volume != null ? volume.weight : (IsActive ? 1f : 0f);
        /// <summary>Ya sonó el chispazo y se avisó a los profesores.</summary>
        public bool NoiseFired { get; private set; }
        public float NoiseDelay => noiseDelay;

        void Start()
        {
            if (volume != null) volume.weight = 0f;
            missions = MissionManager.Instance;
            if (missions == null) return;
            if (missions.IsCompleted(objectiveId)) { Apply(instant: true); return; }
            missions.ObjectiveCompleted += OnObjective;
        }

        void OnDestroy()
        {
            if (missions != null) missions.ObjectiveCompleted -= OnObjective;
        }

        void OnObjective(ObjectiveDefinition objective)
        {
            if (objective.id == objectiveId) Apply(instant: false);
        }

        void Apply(bool instant)
        {
            if (IsActive) return;
            IsActive = true;

            if (offPanelMaterial != null && panels != null)
                foreach (var r in panels) if (r != null) r.sharedMaterial = offPanelMaterial;
            if (flickers != null)
                foreach (var f in flickers)
                {
                    if (f == null) continue;
                    f.enabled = false;
                    foreach (var l in f.GetComponentsInChildren<Light>(true)) l.enabled = false;
                    foreach (var r in f.GetComponentsInChildren<Renderer>(true))
                    {
                        r.SetPropertyBlock(null);
                        if (offPanelMaterial != null) r.sharedMaterial = offPanelMaterial;
                    }
                }
            if (lights != null)
                foreach (var l in lights) if (l != null) l.enabled = false;
            if (monitors != null)
                foreach (var m in monitors) if (m != null) m.PowerOff();
            if (Flashlight.Instance != null) Flashlight.Instance.IntensityMultiplier = flashlightBoost;

            if (instant)
            {
                if (volume != null) volume.weight = 1f;
                NoiseFired = true;
                return;
            }
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            var lib = AudioService.Lib;
            var pos = noiseSource != null ? noiseSource.position : transform.position;
            if (lib != null) AudioService.PlaySfx(lib.flickerBuzz, pos, 0.9f, 20f);

            float t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.deltaTime;
                if (volume != null) volume.weight = Mathf.Clamp01(t / Mathf.Max(0.01f, fadeSeconds));
                yield return null;
            }
            if (volume != null) volume.weight = 1f;

            float wait = noiseDelay - fadeSeconds;
            if (wait > 0f) yield return new WaitForSeconds(wait);

            if (lib != null)
            {
                AudioService.PlaySfx(lib.flickerBuzz, pos, 1f, 40f);
                AudioService.PlaySfx(lib.doorClose, pos, 0.9f, 40f);
            }
            TeacherAI.NotifyLoudNoise(pos, noiseRadius, rush: true);
            NoiseFired = true;
        }
    }
}
