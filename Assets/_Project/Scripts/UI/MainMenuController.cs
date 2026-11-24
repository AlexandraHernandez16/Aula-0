using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Aula0.Core;
using Aula0.Levels;

namespace Aula0.UI
{
    /// <summary>
    /// Menú principal sobre un fondo 3D (pasillo de estanterías con fluorescentes que parpadean). Opciones: Nueva partida,
    /// Continuar, Cómo jugar, Opciones y Salir. Silencioso: sin música, solo el ambiente de la escena.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        GameObject mainPage, howPage, diffPage, optionsDim;
        Page current = Page.Main;
        OptionsPage options;
        Image fade;
        Button continueButton;

        public Button ContinueButton => continueButton;

        void Awake()
        {
            GameState.ResetForScene();
            AudioListener.pause = false;
            GameSettings.ApplyAtStartup();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UiFactory.EnsureEventSystem();

            var canvas = UiFactory.CreateCanvas("MenuCanvas", transform, 0);
            var root = (RectTransform)canvas.transform;

            // Degradados para que el texto se lea sobre la escena 3D.
            var left = UiFactory.Box(root, "ShadeLeft", Color.white);
            left.sprite = UiFactory.GradientSprite(true);
            left.rectTransform.anchorMin = Vector2.zero;
            left.rectTransform.anchorMax = new Vector2(0.72f, 1f);
            left.rectTransform.offsetMin = left.rectTransform.offsetMax = Vector2.zero;
            var bottom = UiFactory.Box(root, "ShadeBottom", Color.white);
            bottom.sprite = UiFactory.GradientSprite(false);
            bottom.rectTransform.anchorMin = Vector2.zero;
            bottom.rectTransform.anchorMax = new Vector2(1f, 0.28f);
            bottom.rectTransform.offsetMin = bottom.rectTransform.offsetMax = Vector2.zero;

            BuildMain(root);
            BuildHowTo(root);
            BuildDifficulty(root);

            optionsDim = UiFactory.Box(root, "OptionsDim", new Color(0.01f, 0.015f, 0.01f, 0.88f)).gameObject;
            UiFactory.Fill((RectTransform)optionsDim.transform);
            options = new OptionsPage(root, () => Show(Page.Main));
            options.Root.SetActive(false);
            optionsDim.SetActive(false);

            fade = UiFactory.Box(root, "Fade", Color.black);
            UiFactory.Fill(fade.rectTransform);
            StartCoroutine(FadeIn());
            UiFactory.SelectFirst(mainPage.transform);
        }

        void Update()
        {
            // B / Esc vuelven al menú principal desde "Cómo jugar" y "Opciones".
            if (current != Page.Main && PlayerInput.CancelPressed) Show(Page.Main);
        }

        enum Page { Main, HowTo, Options, Difficulty }

        void BuildMain(Transform root)
        {
            var rt = UiFactory.Node("Main", root);
            UiFactory.Fill(rt);
            mainPage = rt.gameObject;
            var tl = new Vector2(0f, 1f);

            var title = UiFactory.Label(rt, "Title", "AULA 0", 190, TextAnchor.UpperLeft, UiFactory.Ink, Face.Title);
            UiFactory.Place(title.rectTransform, tl, new Vector2(120f, -90f), new Vector2(1000f, 230f));
            title.gameObject.AddComponent<UiFlicker>();
            var rule = UiFactory.Box(rt, "Rule", new Color(UiFactory.Accent.r, UiFactory.Accent.g, UiFactory.Accent.b, 0.8f));
            UiFactory.Place(rule.rectTransform, tl, new Vector2(128f, -332f), new Vector2(560f, 3f));
            var sub = UiFactory.Label(rt, "Subtitle", "TERROR PSICOLÓGICO EN EL CAMPUS", 30, TextAnchor.UpperLeft, UiFactory.Dim, Face.Ui);
            UiFactory.Place(sub.rectTransform, tl, new Vector2(128f, -350f), new Vector2(900f, 40f));

            float y = -450f;
            const float step = 84f;
            var size = new Vector2(620f, 76f);
            UiFactory.MakeMenuButton(rt, "Nueva partida", tl, new Vector2(120f, y), size, () => Show(Page.Difficulty)); y -= step;
            continueButton = UiFactory.MakeMenuButton(rt, "Continuar", tl, new Vector2(120f, y), size, Continue); y -= step;
            continueButton.interactable = SaveSystem.HasSave;
            UiFactory.MakeMenuButton(rt, "Cómo jugar", tl, new Vector2(120f, y), size, () => Show(Page.HowTo)); y -= step;
            UiFactory.MakeMenuButton(rt, "Opciones", tl, new Vector2(120f, y), size, () => Show(Page.Options)); y -= step;
            UiFactory.MakeMenuButton(rt, "Salir", tl, new Vector2(120f, y), size, Quit); y -= step;

            var credit = UiFactory.Label(rt, "Credit", "CREADO POR  <color=#C7D561>LEGACY DEVS</color>", 30, TextAnchor.LowerLeft, UiFactory.Ink, Face.Ui);
            UiFactory.Place(credit.rectTransform, new Vector2(0f, 0f), new Vector2(128f, 52f), new Vector2(900f, 40f));
            var version = UiFactory.Label(rt, "Version", "VERSIÓN DE DEMOSTRACIÓN  ·  NIVELES 1 Y 2", 22, TextAnchor.LowerRight, UiFactory.Dim, Face.Ui);
            UiFactory.Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(-60f, 52f), new Vector2(900f, 30f));

            // TEMPORAL (solo editor y builds de desarrollo): atajo para probar el nivel en construcción sin pasar por la biblioteca.
            if (Application.isEditor || Debug.isDebugBuild)
            {
                var test = LevelCatalog.Instance != null ? LevelCatalog.Instance.Get(TestLevelIndex) : null;
                string testName = test != null && !string.IsNullOrEmpty(test.displayName) ? test.displayName : "";
                UiFactory.MakeButton(rt, $"Prueba: Nivel {TestLevelIndex}  {testName}", new Vector2(1f, 0f), new Vector2(-60f, 100f), new Vector2(560f, 60f),
                    () => StartTestLevel(TestLevelIndex), 24);
            }
        }

        /// <summary>TEMPORAL: nivel al que lleva el atajo de prueba del menú principal. Cámbialo (o quita el botón) cuando ya no haga falta.</summary>
        const int TestLevelIndex = 7;

        /// <summary>
        /// TEMPORAL: partida nueva en fácil (cámara, linterna y hoja) con los niveles anteriores marcados como superados, directo al
        /// nivel pedido. Sobrescribe la partida guardada, igual que «Nueva partida»; al terminar el nivel se vuelve a la biblioteca.
        /// </summary>
        public void StartTestLevel(int levelIndex)
        {
            SaveSystem.NewGame(Difficulty.Easy);
            SaveSystem.Data.levelsCompleted = Mathf.Max(0, levelIndex - 1);
            SaveSystem.Save();
            LevelManager.LoadLevel(levelIndex);
        }

        void BuildHowTo(Transform root)
        {
            var rt = UiFactory.Node("HowTo", root);
            UiFactory.Fill(rt);
            howPage = rt.gameObject;
            var dim = UiFactory.Box(rt, "Dim", new Color(0.01f, 0.015f, 0.01f, 0.9f));
            UiFactory.Fill(dim.rectTransform);
            dim.raycastTarget = true;
            var tl = new Vector2(0f, 1f);

            var title = UiFactory.Label(rt, "Title", "CÓMO JUGAR", 96, TextAnchor.UpperLeft, UiFactory.Ink, Face.Title);
            UiFactory.Place(title.rectTransform, tl, new Vector2(150f, -60f), new Vector2(1200f, 120f));
            var rule = UiFactory.Box(rt, "Rule", new Color(UiFactory.Accent.r, UiFactory.Accent.g, UiFactory.Accent.b, 0.6f));
            UiFactory.Place(rule.rectTransform, tl, new Vector2(150f, -184f), new Vector2(1620f, 2f));

            var premise = UiFactory.Label(rt, "Premise", GameGuide.Premise, 28, TextAnchor.UpperLeft, UiFactory.Ink, Face.Body);
            UiFactory.Place(premise.rectTransform, tl, new Vector2(150f, -214f), new Vector2(780f, 330f));

            var ch = UiFactory.Label(rt, "CH", "CONTROLES", 24, TextAnchor.UpperLeft, UiFactory.Dim, Face.Ui);
            UiFactory.Place(ch.rectTransform, tl, new Vector2(1010f, -214f), new Vector2(700f, 30f));
            var controls = UiFactory.Label(rt, "Controls", GameGuide.ControlsBlock(), 28, TextAnchor.UpperLeft, UiFactory.Ink, Face.Ui);
            UiFactory.Place(controls.rectTransform, tl, new Vector2(1010f, -250f), new Vector2(780f, 300f));

            var sh = UiFactory.Label(rt, "SH", "CÓMO SOBREVIVIR", 24, TextAnchor.UpperLeft, UiFactory.Dim, Face.Ui);
            UiFactory.Place(sh.rectTransform, tl, new Vector2(150f, -560f), new Vector2(700f, 30f));
            var tips = UiFactory.Label(rt, "Tips", GameGuide.Survival, 26, TextAnchor.UpperLeft, UiFactory.Ink, Face.Body);
            UiFactory.Place(tips.rectTransform, tl, new Vector2(150f, -596f), new Vector2(1640f, 330f));

            UiFactory.MakeButton(rt, "Volver", new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(420f, 70f), () => Show(Page.Main), 34);
            howPage.SetActive(false);
        }

        /// <summary>Elección de dificultad al empezar una partida nueva: cambia con qué equipo se empieza.</summary>
        void BuildDifficulty(Transform root)
        {
            var rt = UiFactory.Node("Difficulty", root);
            UiFactory.Fill(rt);
            diffPage = rt.gameObject;
            var dim = UiFactory.Box(rt, "Dim", new Color(0.01f, 0.015f, 0.01f, 0.92f));
            UiFactory.Fill(dim.rectTransform);
            dim.raycastTarget = true;
            var tl = new Vector2(0f, 1f);

            var title = UiFactory.Label(rt, "Title", "DIFICULTAD", 96, TextAnchor.UpperLeft, UiFactory.Ink, Face.Title);
            UiFactory.Place(title.rectTransform, tl, new Vector2(150f, -60f), new Vector2(1200f, 120f));
            var rule = UiFactory.Box(rt, "Rule", new Color(UiFactory.Accent.r, UiFactory.Accent.g, UiFactory.Accent.b, 0.6f));
            UiFactory.Place(rule.rectTransform, tl, new Vector2(150f, -184f), new Vector2(1620f, 2f));

            float y = -300f;
            foreach (var d in new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard })
            {
                var chosen = d;
                UiFactory.MakeMenuButton(rt, DifficultyInfo.Label(d), tl, new Vector2(150f, y), new Vector2(440f, 88f), () => StartGame(chosen));
                var desc = UiFactory.Label(rt, "Desc_" + d, DifficultyInfo.Summary(d), 32, TextAnchor.MiddleLeft, UiFactory.Dim, Face.Body);
                UiFactory.Place(desc.rectTransform, tl, new Vector2(640f, y), new Vector2(1150f, 88f));
                y -= 150f;
            }

            UiFactory.MakeButton(rt, "Volver", new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(420f, 70f), () => Show(Page.Main), 34);
            diffPage.SetActive(false);
        }

        void Show(Page page)
        {
            mainPage.SetActive(page == Page.Main || page == Page.Options);
            howPage.SetActive(page == Page.HowTo);
            diffPage.SetActive(page == Page.Difficulty);
            optionsDim.SetActive(page == Page.Options);
            options.Root.SetActive(page == Page.Options);
            if (page == Page.Options) options.Refresh();
            current = page;
            UiFactory.SelectFirst(page == Page.HowTo ? howPage.transform : page == Page.Difficulty ? diffPage.transform : page == Page.Options ? options.Root.transform : mainPage.transform);
        }

        IEnumerator FadeIn()
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.6f)
            {
                fade.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            fade.gameObject.SetActive(false);
        }

        /// <summary>Empieza una partida nueva con la dificultad elegida.</summary>
        public void StartGame(Difficulty difficulty)
        {
            SaveSystem.NewGame(difficulty);
            LevelManager.LoadLevel(1);
        }

        /// <summary>Partida nueva en difícil (empiezas sin nada): es el comportamiento original y el que usan las pruebas automáticas.</summary>
        public void NewGame() => StartGame(Difficulty.Hard);

        public void Continue() => LevelManager.LoadLevel(SaveSystem.Data.currentLevel);

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
