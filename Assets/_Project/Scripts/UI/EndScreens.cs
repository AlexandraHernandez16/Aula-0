using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Aula0.Core;
using Aula0.Levels;

namespace Aula0.UI
{
    /// <summary>Pantalla de captura (derrota con reinicio) y pantalla provisional de transición entre niveles.</summary>
    public class EndScreens : MonoBehaviour
    {
        GameObject capturePanel, transitionPanel;
        Image captureFade;
        Text captureInfo, transitionTitle, transitionBody;

        public void Build(Transform canvas)
        {
            var c = new Vector2(0.5f, 0.5f);

            capturePanel = UiFactory.Node("CaptureScreen", canvas).gameObject;
            UiFactory.Fill((RectTransform)capturePanel.transform);
            captureFade = UiFactory.Box(capturePanel.transform, "Fade", new Color(0f, 0f, 0f, 0f));
            UiFactory.Fill(captureFade.rectTransform);
            captureFade.raycastTarget = true;
            var title = UiFactory.Label(capturePanel.transform, "Title", "TE ATRAPARON", 80, TextAnchor.MiddleCenter, new Color(0.75f, 0.2f, 0.15f));
            UiFactory.Place(title.rectTransform, c, new Vector2(0f, 170f), new Vector2(1200f, 120f));
            captureInfo = UiFactory.Label(capturePanel.transform, "Info", "", 28, TextAnchor.MiddleCenter, UiFactory.Dim);
            UiFactory.Place(captureInfo.rectTransform, c, new Vector2(0f, 80f), new Vector2(1000f, 50f));
            UiFactory.MakeButton(capturePanel.transform, "Reintentar", c, new Vector2(0f, -20f), new Vector2(420f, 70f), Retry);
            UiFactory.MakeButton(capturePanel.transform, "Menú principal", c, new Vector2(0f, -110f), new Vector2(420f, 70f), LevelManager.LoadMainMenu);
            capturePanel.SetActive(false);

            transitionPanel = UiFactory.Node("TransitionScreen", canvas).gameObject;
            UiFactory.Fill((RectTransform)transitionPanel.transform);
            var bg = UiFactory.Box(transitionPanel.transform, "Bg", new Color(0.01f, 0.015f, 0.01f, 1f));
            UiFactory.Fill(bg.rectTransform);
            bg.raycastTarget = true;
            transitionTitle = UiFactory.Label(transitionPanel.transform, "Title", "", 60, TextAnchor.MiddleCenter, UiFactory.Accent);
            UiFactory.Place(transitionTitle.rectTransform, c, new Vector2(0f, 150f), new Vector2(1400f, 100f));
            transitionBody = UiFactory.Label(transitionPanel.transform, "Body", "", 30, TextAnchor.UpperCenter, UiFactory.Ink);
            UiFactory.Place(transitionBody.rectTransform, c, new Vector2(0f, 40f), new Vector2(1100f, 200f));
            UiFactory.MakeButton(transitionPanel.transform, "Volver al menú principal", c, new Vector2(0f, -140f), new Vector2(520f, 70f), LevelManager.LoadMainMenu);
            transitionPanel.SetActive(false);
        }

        void OnEnable()
        {
            GameEvents.PlayerCaptured += OnCaptured;
            GameEvents.LevelTransitionRequested += OnTransition;
        }

        void OnDisable()
        {
            GameEvents.PlayerCaptured -= OnCaptured;
            GameEvents.LevelTransitionRequested -= OnTransition;
        }

        void OnCaptured() => StartCoroutine(CaptureRoutine());

        IEnumerator CaptureRoutine()
        {
            yield return new WaitForSecondsRealtime(0.9f);
            // Reiniciar desde el Nivel 1 deja la partida como al empezar (equipo inicial de la dificultad), también para "Continuar".
            if (!SaveSystem.Data.checkpointReached) SaveSystem.RestartRun();
            SaveSystem.SetCurrentLevel(SaveSystem.RestartLevelIndex);
            int restart = SaveSystem.RestartLevelIndex;
            captureInfo.text = restart > 1 ? $"Reinicias desde el checkpoint del Nivel {restart}." : "Reinicias desde el Nivel 1.";
            capturePanel.SetActive(true);
            UiFactory.SelectFirst(capturePanel.transform);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f)
            {
                captureFade.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t) * 0.92f);
                yield return null;
            }
            GameState.ApplyCursor();
        }

        void Retry()
        {
            if (LevelManager.Instance != null) LevelManager.Instance.RestartAfterCapture();
            else LevelManager.LoadLevel(1);
        }

        void OnTransition(string title, string message)
        {
            transitionTitle.text = title;
            transitionBody.text = message;
            transitionPanel.SetActive(true);
            UiFactory.SelectFirst(transitionPanel.transform);
            GameState.PushUiLock();
        }
    }
}
