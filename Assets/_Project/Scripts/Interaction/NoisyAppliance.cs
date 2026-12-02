using System;
using UnityEngine;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Equipo de cocina encendido (estufa, refrigerador, cafetera, extractor...). Mientras está encendido hace un ruido
    /// intermitente que atrae a los profesores hostiles cercanos (<see cref="TeacherAI.NotifyLoudNoise"/>, sin carrera) y
    /// tapa sus pasos. El jugador puede apagarlo una vez con E para callarlo (en el Nivel 4 ya no es objetivo: es solo un
    /// señuelo); el evento <see cref="Switched"/> sigue disponible para quien quiera contarlo.
    /// </summary>
    public class NoisyAppliance : Interactable
    {
        [Tooltip("Segundos entre ruidos (mínimo y máximo).")]
        [SerializeField] Vector2 noiseInterval = new Vector2(6f, 12f);
        [Tooltip("Radio (m) en el que los profesores hostiles oyen el ruido.")]
        [SerializeField] float noiseRadius = 14f;
        [SerializeField] float noiseVolume = 0.9f;
        [Tooltip("Tono base del ruido (más grave = más pesado).")]
        [SerializeField] float noisePitch = 0.7f;
        [Tooltip("Zumbido continuo del equipo (un AmbientEmitter); se desactiva al apagarlo.")]
        [SerializeField] GameObject loop;
        [Tooltip("Piloto o luz del equipo; se apaga con él.")]
        [SerializeField] Light indicator;
        [Tooltip("Partes que se ven «encendidas» (pantallas, resistencias); toman offMaterial al apagarlo.")]
        [SerializeField] Renderer[] litParts;
        [SerializeField] Material offMaterial;

        float timer;

        public bool IsOff { get; private set; }
        public event Action<NoisyAppliance> Switched;

        void Reset()
        {
            prompt = "Apagar";
            singleUse = true;
        }

        void Start() => timer = UnityEngine.Random.Range(1.5f, Mathf.Max(2f, noiseInterval.y));

        void Update()
        {
            if (IsOff) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = UnityEngine.Random.Range(noiseInterval.x, noiseInterval.y);
            MakeNoise();
        }

        /// <summary>Un golpe de ruido: sonido y aviso a los profesores cercanos. Público para las pruebas.</summary>
        public void MakeNoise()
        {
            var lib = AudioService.Lib;
            if (lib != null)
            {
                AudioService.PlaySfx(lib.flickerBuzz, transform.position, noiseVolume, noiseRadius + 6f, 0.08f, noisePitch);
                AudioService.PlaySfx(lib.doorClose, transform.position, noiseVolume * 0.6f, noiseRadius + 6f, 0.1f, noisePitch);
            }
            TeacherAI.NotifyLoudNoise(transform.position, noiseRadius, rush: false);
        }

        public override bool CanInteract(PlayerInteractor who) => !IsOff && base.CanInteract(who);

        protected override bool OnInteract(PlayerInteractor who)
        {
            IsOff = true;
            if (loop != null) loop.SetActive(false);
            if (indicator != null) indicator.enabled = false;
            if (litParts != null && offMaterial != null)
                foreach (var r in litParts) if (r != null) r.sharedMaterial = offMaterial;
            // Deja de brillar con la cámara y borra el resplandor que hubiera quedado.
            var reveal = GetComponent<CameraRevealable>();
            if (reveal != null && reveal.enabled)
            {
                reveal.enabled = false;
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "CameraAura") r.enabled = false;
                    else r.SetPropertyBlock(null);
                }
            }
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.interact, transform.position, 0.8f, 12f);
            Switched?.Invoke(this);
            return true;
        }
    }
}
