using System.Collections.Generic;
using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Missions;
using Aula0.Player;
using Aula0.UI;

namespace Aula0.Interaction
{
    /// <summary>
    /// Máquina o computadora de CECADEC que se enciende sola al acercarse el jugador y muestra
    /// código extraño no escrito por él (GDD §9, Nivel 5 — CECADEC).
    ///
    /// Si <see cref="isObjectiveTerminal"/> es true, al interactuar (E) abre el minijuego de
    /// Cortacircuitos / Sincronización de Pulso (<see cref="TerminalBreakerPanel"/>) donde el jugador
    /// debe detener 3 barras de voltaje en la zona verde para apagarla (si falla, produce un chispazo
    /// que alerta a los profesores cercanos).
    /// </summary>
    public class AnomalousTerminal : Interactable
    {
        public static readonly List<AnomalousTerminal> All = new List<AnomalousTerminal>();
        static int shutDownCount;
        static int totalObjectiveTerminals;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            All.Clear();
            shutDownCount = 0;
            totalObjectiveTerminals = 0;
        }

        [Tooltip("Si es true, esta máquina forma parte de las 4 terminales maestras que el jugador debe apagar mediante el minijuego.")]
        [SerializeField] bool isObjectiveTerminal = true;
        [Tooltip("Si es true, la computadora ya inicia encendida desde el arranque de la escena.")]
        [SerializeField] bool startsTurnedOn;
        [Tooltip("Distancia a la que el monitor se enciende solo cuando el jugador se acerca.")]
        [SerializeField] float selfTurnOnRadius = 8.5f;

        [SerializeField] MeshRenderer screenRenderer;
        [SerializeField] MeshRenderer ledRenderer;
        [SerializeField] Material activeScreenMaterial;
        [SerializeField] Material offScreenMaterial;
        [SerializeField] Material activeLedMaterial;
        [SerializeField] Material offLedMaterial;
        [SerializeField] Light screenLight;
        [SerializeField] AudioSource humSource;
        [SerializeField] TextMesh codeOverlayText;

        bool turnedOnByItself;
        bool shutDown;
        float flickerSeed;

        public bool IsObjectiveTerminal => isObjectiveTerminal;
        public bool IsShutDown => shutDown;

        void Reset()
        {
            prompt = "Cortar energía de terminal anómala";
            singleUse = false; // Permite reintentar si el jugador aborta el minijuego con ESC
        }

        void OnEnable()
        {
            All.Add(this);
            if (isObjectiveTerminal) RecalculateTotals();
        }

        void OnDisable()
        {
            All.Remove(this);
            if (isObjectiveTerminal) RecalculateTotals();
        }

        static void RecalculateTotals()
        {
            int total = 0, done = 0;
            foreach (var t in All)
            {
                if (!t.isObjectiveTerminal) continue;
                total++;
                if (t.shutDown) done++;
            }
            totalObjectiveTerminals = total;
            shutDownCount = done;
        }

        void Awake()
        {
            singleUse = false;
            prompt = "Cortar energía de terminal anómala";
            if (string.IsNullOrEmpty(completesObjectiveId)) completesObjectiveId = "shutdown_terminals";
            flickerSeed = Random.value * 100f;
            if (isObjectiveTerminal || startsTurnedOn)
            {
                ActivateAnomalousScreen(false);
            }
            else
            {
                SetVisualState(false);
            }
        }

        void Update()
        {
            if (shutDown) return;

            var player = PlayerRoot.Instance;
            if (!turnedOnByItself && player != null)
            {
                float dist = Vector3.Distance(player.transform.position, transform.position);
                if (dist <= selfTurnOnRadius)
                {
                    ActivateAnomalousScreen(true);
                }
            }

            if (turnedOnByItself && screenLight != null)
            {
                float pulse = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 6f, flickerSeed);
                screenLight.intensity = (isObjectiveTerminal ? 1.85f : 1.05f) * pulse;
            }
        }

        void ActivateAnomalousScreen(bool playSound)
        {
            turnedOnByItself = true;
            SetVisualState(true);
            if (playSound)
            {
                var lib = AudioService.Lib;
                if (lib != null) AudioService.PlaySfx(lib.flickerBuzz, transform.position, 0.55f, 12f);
            }
        }

        void SetVisualState(bool active)
        {
            if (screenRenderer != null)
            {
                if (active && activeScreenMaterial != null) screenRenderer.sharedMaterial = activeScreenMaterial;
                else if (!active && offScreenMaterial != null) screenRenderer.sharedMaterial = offScreenMaterial;
            }
            if (ledRenderer != null)
            {
                if (active && activeLedMaterial != null) ledRenderer.sharedMaterial = activeLedMaterial;
                else if (!active && offLedMaterial != null) ledRenderer.sharedMaterial = offLedMaterial;
            }
            if (screenLight != null) screenLight.enabled = active;
            if (humSource != null)
            {
                if (active && AudioService.Lib != null && humSource.clip == null)
                    humSource.clip = AudioService.Lib.electricNoise;
                if (active && humSource.clip != null && !humSource.isPlaying) humSource.Play();
                else if (!active && humSource.isPlaying) humSource.Stop();
            }
            if (codeOverlayText != null) codeOverlayText.gameObject.SetActive(active);
        }

        public override bool CanInteract(PlayerInteractor who)
        {
            if (!isObjectiveTerminal || shutDown) return false;
            return base.CanInteract(who);
        }

        protected override bool OnInteract(PlayerInteractor who)
        {
            if (!isObjectiveTerminal || shutDown) return false;

            // Si existe el panel del minijuego de Cortacircuitos, lo abrimos y esperamos a que complete las 3 fases.
            if (TerminalBreakerPanel.Instance != null)
            {
                TerminalBreakerPanel.Instance.Open(this);
                return false; // No consumimos ni completamos el objetivo hasta superar el minijuego
            }

            CompleteShutdown();
            return false;
        }

        /// <summary>Llamado por <see cref="TerminalBreakerPanel"/> al detener con éxito las 3 fases de voltaje en la zona verde.</summary>
        public void CompleteShutdown()
        {
            if (shutDown) return;
            shutDown = true;
            SetVisualState(false);

            if (TryGetComponent<CameraRevealable>(out var reveal)) reveal.enabled = false;
            if (TryGetComponent<ObjectiveTarget>(out var target)) target.enabled = false;

            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.interact, transform.position, 0.9f, 14f);

            RecalculateTotals();
            string objId = string.IsNullOrEmpty(completesObjectiveId) ? "shutdown_terminals" : completesObjectiveId;
            MissionManager.Instance?.SetProgress(objId, shutDownCount, totalObjectiveTerminals);

            if (shutDownCount < totalObjectiveTerminals)
            {
                GameEvents.RaiseToast($"Terminal anómala apagada ({shutDownCount}/{totalObjectiveTerminals}).");
            }
            else
            {
                GameEvents.RaiseToast($"¡Todas las terminales anómalas apagadas ({shutDownCount}/{totalObjectiveTerminals})!");
                MissionManager.Instance?.Complete(objId);
            }
        }
    }
}
