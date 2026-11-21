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
            if (pause != null && pause.IsOpen) pause.Resume();
            briefing.Show();
        }

        public void DismissBriefing() => briefing.Close();

        void Update()
        {
            hud.SetVisible(!briefing.IsOpen);
            if (briefing.IsOpen)
            {
                if (PlayerInput.ConfirmPressed || PlayerInput.InteractPressed) briefing.Close();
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
