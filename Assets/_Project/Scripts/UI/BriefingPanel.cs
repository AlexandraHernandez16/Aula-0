using UnityEngine;
using UnityEngine.UI;
using Aula0.Core;
using Aula0.Levels;
using Aula0.Missions;

namespace Aula0.UI
{
    /// <summary>
    /// Pantalla de introducción de cada nivel (y Pausa > Instrucciones). Deliberadamente mínima: nombre del nivel,
    /// UNA frase con lo que hay que hacer y las cinco teclas que importan. Pausa el juego hasta que el jugador pulse Comenzar.
    /// </summary>
    public class BriefingPanel : MonoBehaviour
    {
        const int KeyCount = 5;

        GameObject panel;
        CanvasGroup group;
        Text levelTag, title, goal, startHint;
        readonly Text[] keyCaps = new Text[KeyCount];
        readonly Text[] keyNames = new Text[KeyCount];
        Button startButton;
        Text startLabel;
        bool pausedByBriefing;
        bool lastGamepad;

        public bool IsOpen { get; private set; }
        /// <summary>Fotograma en que se abrió: la pulsación que la abrió no debe cerrarla en el mismo fotograma.</summary>
        public int OpenedFrame { get; private set; } = -1;
        /// <summary>Se lanza al cerrar (con el botón, E/A o desde código). <c>GameUI</c> lo usa para volver a la pausa.</summary>
        public event System.Action Closed;

        public void Build(Transform canvas)
        {
            var root = UiFactory.Node("BriefingPanel", canvas);
            UiFactory.Fill(root);
            panel = root.gameObject;
            group = panel.AddComponent<CanvasGroup>();

            var dim = UiFactory.Box(root, "Dim", new Color(0.01f, 0.015f, 0.01f, 0.985f));
            UiFactory.Fill(dim.rectTransform);
            dim.raycastTarget = true;

            var center = new Vector2(0.5f, 0.5f);
            levelTag = UiFactory.Label(root, "LevelTag", "", 28, TextAnchor.MiddleCenter, UiFactory.Accent, Face.Ui);
            UiFactory.Place(levelTag.rectTransform, center, new Vector2(0f, 270f), new Vector2(1200f, 40f));
            title = UiFactory.Label(root, "Title", "", 92, TextAnchor.MiddleCenter, UiFactory.Ink, Face.Title);
            UiFactory.Place(title.rectTransform, center, new Vector2(0f, 175f), new Vector2(1600f, 120f));
            var rule = UiFactory.Box(root, "Rule", new Color(UiFactory.Accent.r, UiFactory.Accent.g, UiFactory.Accent.b, 0.7f));
            UiFactory.Place(rule.rectTransform, center, new Vector2(0f, 105f), new Vector2(260f, 3f));

            goal = UiFactory.Label(root, "Goal", "", 44, TextAnchor.MiddleCenter, UiFactory.Ink, Face.Body);
            UiFactory.Place(goal.rectTransform, center, new Vector2(0f, 0f), new Vector2(1180f, 190f));

            // Fila de teclas: la tecla arriba, lo que hace debajo.
            for (int i = 0; i < KeyCount; i++)
            {
                float x = (i - (KeyCount - 1) * 0.5f) * 280f;
                var cap = UiFactory.Box(root, "KeyCap" + i, new Color(0.10f, 0.13f, 0.09f, 1f));
                UiFactory.Place(cap.rectTransform, center, new Vector2(x, -190f), new Vector2(150f, 74f));
                var edge = UiFactory.Box(cap.transform, "Edge", new Color(UiFactory.Accent.r, UiFactory.Accent.g, UiFactory.Accent.b, 0.8f));
                edge.rectTransform.anchorMin = Vector2.zero;
                edge.rectTransform.anchorMax = new Vector2(1f, 0f);
                edge.rectTransform.offsetMin = Vector2.zero;
                edge.rectTransform.offsetMax = new Vector2(0f, 4f);
                keyCaps[i] = UiFactory.Label(cap.transform, "Key", "", 34, TextAnchor.MiddleCenter, UiFactory.Accent, Face.Ui);
                UiFactory.Fill(keyCaps[i].rectTransform);

                keyNames[i] = UiFactory.Label(root, "KeyName" + i, "", 28, TextAnchor.MiddleCenter, UiFactory.Dim, Face.Ui);
                UiFactory.Place(keyNames[i].rectTransform, center, new Vector2(x, -255f), new Vector2(260f, 36f));
            }

            startButton = UiFactory.MakeButton(root, "Comenzar", new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(460f, 74f), Close, 36);
            startLabel = startButton.GetComponentInChildren<Text>(true);
            startHint = UiFactory.Label(root, "StartHint", "", 22, TextAnchor.MiddleCenter, UiFactory.Dim, Face.Body);
            UiFactory.Place(startHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(700f, 30f));
            startButton.transform.SetAsLastSibling();

            panel.SetActive(false);
        }

        // ---------- Ciclo de vida ----------
        /// <param name="fromPause">Abierta desde Pausa &gt; Instrucciones: el botón dice «Volver» en lugar de «Comenzar».</param>
        public void Show(bool fromPause = false)
        {
            if (IsOpen) return;
            if (startLabel != null) startLabel.text = fromPause ? "VOLVER" : "COMENZAR";
            var level = LevelManager.Instance != null ? LevelManager.Instance.Level : null;
            var mission = MissionManager.Instance != null ? MissionManager.Instance.Mission : null;

            int totalLevels = LevelCatalog.Instance != null && LevelCatalog.Instance.levels != null ? LevelCatalog.Instance.levels.Length : 8;
            levelTag.text = level != null ? $"NIVEL {level.levelIndex} DE {totalLevels}" : "AULA 0";
            title.text = level != null ? level.displayName.ToUpperInvariant() : "AULA 0";
            // Los nombres largos (p. ej. «Biblioteca / Centro de información») se achican para caber en una sola línea.
            title.fontSize = title.text.Length > 26 ? 54 : title.text.Length > 18 ? 74 : 92;
            goal.text = level != null && !string.IsNullOrEmpty(level.briefingIntro) ? level.briefingIntro
                      : mission != null ? mission.title
                      : "Sobrevive y encuentra la salida.";

            ApplyInputLabels();

            panel.SetActive(true);
            IsOpen = true;
            OpenedFrame = Time.frameCount;
            pausedByBriefing = !GameState.Paused;
            if (pausedByBriefing) GameState.SetPaused(true);
            GameState.ApplyCursor();
            UiFactory.SelectFirst(panel.transform);
            StartCoroutine(FadeIn());
        }

        /// <summary>
        /// El briefing puede abrirse al cargar un nivel desde un botón del menú pulsado con mouse: en ese momento
        /// <see cref="PlayerInput.UsingGamepad"/> es false aunque el jugador tenga un control conectado. Mientras la
        /// pantalla está abierta, refrescamos las etiquetas si el usuario toca el mando (o vuelve al teclado).
        /// </summary>
        void Update()
        {
            if (!IsOpen) return;
            if (PlayerInput.UsingGamepad != lastGamepad) ApplyInputLabels();
        }

        void ApplyInputLabels()
        {
            bool pad = PlayerInput.UsingGamepad;
            lastGamepad = pad;
            SetKey(0, pad ? "Stick" : "W A S D", "Moverte");
            SetKey(1, pad ? "L3" : "Shift", "Correr");
            SetKey(2, PlayerInput.InteractLabel, "Interactuar");
            SetKey(3, PlayerInput.CameraLabel, "Cámara");
            SetKey(4, PlayerInput.FlashlightLabel, "Linterna");
            startHint.text = "Presiona " + PlayerInput.ConfirmLabel;
        }

        void SetKey(int i, string key, string caption)
        {
            keyCaps[i].text = key;
            keyNames[i].text = caption;
        }

        System.Collections.IEnumerator FadeIn()
        {
            group.alpha = 0f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.45f)
            {
                group.alpha = Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }
            group.alpha = 1f;
        }

        public void Close()
        {
            if (!IsOpen) return;
            StopAllCoroutines();
            panel.SetActive(false);
            IsOpen = false;
            if (pausedByBriefing) GameState.SetPaused(false);
            pausedByBriefing = false;
            Closed?.Invoke();
        }
    }
}
