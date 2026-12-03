using System.Collections;
using UnityEngine;
using Aula0.Core;

namespace Aula0.UI
{
    /// <summary>
    /// Raíz de la interfaz del nivel. Construye el canvas y todos los paneles y es el único que lee ESC / Tab / E para
    /// abrir y cerrar paneles, evitando que dos paneles reaccionen a la misma pulsación. Al empezar muestra la
    /// introducción del nivel (objetivo, pasos, controles y consejos).
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }

        HudController hud;
        ReadingPanel reading;
        NotesPanel notes;
        TerminalBreakerPanel breaker;
        PauseMenu pause;
        EndScreens end;
        BriefingPanel briefing;
        VhsOverlay vhs;

        bool briefingOverPause;

        public bool BriefingOpen => briefing != null && briefing.IsOpen;

        void Awake()
        {
            Instance = this;
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("GameCanvas", transform, 10);

            vhs = gameObject.AddComponent<VhsOverlay>();
            hud = gameObject.AddComponent<HudController>();
            reading = gameObject.AddComponent<ReadingPanel>();
            notes = gameObject.AddComponent<NotesPanel>();
            breaker = gameObject.AddComponent<TerminalBreakerPanel>();
            pause = gameObject.AddComponent<PauseMenu>();
            briefing = gameObject.AddComponent<BriefingPanel>();
            end = gameObject.AddComponent<EndScreens>();

            vhs.Build(canvas.transform); // debajo del HUD y de los paneles
            hud.Build(canvas.transform);
            reading.Build(canvas.transform);
            notes.Build(canvas.transform);
            breaker.Build(canvas.transform);
            pause.Build(canvas.transform);
            briefing.Build(canvas.transform);
            end.Build(canvas.transform);
            briefing.Closed += OnBriefingClosed;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        IEnumerator Start()
        {
            // Dos fotogramas para que LevelManager arranque la misión y luego se muestra la introducción del nivel.
            yield return null;
            yield return null;
            // Al volver a la biblioteca desde otro nivel no se repiten las instrucciones.
            if (Aula0.Levels.LevelManager.Instance != null && Aula0.Levels.LevelManager.Instance.SkipBriefing) yield break;
            ShowBriefing();
        }

        public void ShowBriefing()
        {
            // Desde Pausa > Instrucciones: se abren encima del menú (sigue en pausa) y al cerrarlas se vuelve a él.
            briefingOverPause = pause != null && pause.IsOpen;
            if (briefingOverPause) pause.SetCovered(true);
            briefing.Show(briefingOverPause);
        }

        void OnBriefingClosed()
        {
            if (!briefingOverPause) return;
            StartCoroutine(UncoverPauseNextFrame());
        }

        /// <summary>
        /// Un fotograma después, para que la misma pulsación (Enter / A) que cerró las instrucciones no active
        /// «Reanudar», que queda seleccionado al reaparecer el menú. Mientras, ESC no hace nada (sigue en pausa).
        /// </summary>
        IEnumerator UncoverPauseNextFrame()
        {
            yield return null;
            briefingOverPause = false;
            pause.SetCovered(false);
        }

        public void DismissBriefing() => briefing.Close();

        void Update()
        {
            hud.SetVisible(!briefing.IsOpen);
            if (briefing.IsOpen)
            {
                // Abiertas desde la pausa, ESC también regresa al menú.
                bool back = briefingOverPause && (PlayerInput.PausePressed || PlayerInput.CancelPressed);
                bool fresh = Time.frameCount > briefing.OpenedFrame; // la pulsación que la abrió no la cierra
                if (fresh && (back || PlayerInput.ConfirmPressed || PlayerInput.InteractPressed)) briefing.Close();
                return;
            }
            if (GameState.Captured) return;

            if (PlayerInput.PausePressed)
            {
                if (breaker != null && breaker.IsOpen) breaker.Close();
                else if (reading.IsOpen) reading.Close();
                else if (notes.IsOpen) notes.Close();
                else pause.Toggle();
            }
            else if (PlayerInput.CancelPressed && ((breaker != null && breaker.IsOpen) || reading.IsOpen || notes.IsOpen || pause.IsOpen))
            {
                if (breaker != null && breaker.IsOpen) breaker.Close();
                else if (reading.IsOpen) reading.Close();
                else if (notes.IsOpen) notes.Close();
                else pause.HandleEscape();
            }
            else if (reading.IsOpen && PlayerInput.InteractPressed && Time.frameCount > reading.OpenedFrame)
            {
                reading.Close();
            }
            else if (PlayerInput.NotesPressed)
            {
                if (notes.IsOpen) notes.Close();
                else if (GameState.PlayerControl) notes.Open();
            }
        }
    }
}
