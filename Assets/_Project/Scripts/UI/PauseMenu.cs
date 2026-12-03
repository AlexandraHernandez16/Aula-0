using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Aula0.Core;
using Aula0.Levels;
using Aula0.Missions;

namespace Aula0.UI
{
    /// <summary>
    /// Menú de pausa (ESC): muestra el objetivo actual con su pista (el HUD no lo enseña por defecto), el nivel y el
    /// checkpoint, y los botones Reanudar, Misión completa, Instrucciones, Opciones y Salir al menú principal.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        enum Page { Main, Mission, Options }

        GameObject root;
        GameObject mainPage, missionPage, optionsPage;
        Text levelText, missionText, objectiveText;
        OptionsPage options;
        Page page;

        public bool IsOpen { get; private set; }

        public void Build(Transform canvas)
        {
            root = UiFactory.Node("PauseMenu", canvas).gameObject;
            UiFactory.Fill((RectTransform)root.transform);
            var dim = UiFactory.Box(root.transform, "Dim", new Color(0f, 0f, 0f, 0.7f));
            UiFactory.Fill(dim.rectTransform);

            var title = UiFactory.Label(root.transform, "Title", "PAUSA", 84, TextAnchor.MiddleCenter, UiFactory.Accent, Face.Title);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 430f), new Vector2(800f, 90f));
            levelText = UiFactory.Label(root.transform, "Level", "", 26, TextAnchor.MiddleCenter, UiFactory.Dim);
            UiFactory.Place(levelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 365f), new Vector2(900f, 40f));

            BuildMain();
            BuildMission();
            BuildOptions();
            root.SetActive(false);
        }

        void BuildMain()
        {
            mainPage = UiFactory.Node("Main", root.transform).gameObject;
            var rt = (RectTransform)mainPage.transform;
            UiFactory.Fill(rt);
            var c = new Vector2(0.5f, 0.5f);

            // Objetivo actual: es lo primero que se ve al pausar (el HUD ya no lo muestra salvo que se pida en Opciones).
            var box = UiFactory.Box(rt, "ObjectiveBox", new Color(0.02f, 0.03f, 0.02f, 0.66f));
            UiFactory.Place(box.rectTransform, c, new Vector2(0f, 225f), new Vector2(900f, 220f)); // cabe una pista de 3 renglones
            var edge = UiFactory.Box(box.rectTransform, "Edge", UiFactory.Accent);
            edge.rectTransform.anchorMin = Vector2.zero;
            edge.rectTransform.anchorMax = new Vector2(0f, 1f);
            edge.rectTransform.offsetMin = Vector2.zero;
            edge.rectTransform.offsetMax = new Vector2(5f, 0f);
            objectiveText = UiFactory.Label(box.rectTransform, "Text", "", 30, TextAnchor.MiddleLeft, UiFactory.Ink, Face.Ui);
            UiFactory.Fill(objectiveText.rectTransform);
            objectiveText.rectTransform.offsetMin = new Vector2(30f, 8f);
            objectiveText.rectTransform.offsetMax = new Vector2(-20f, -8f);

            UiFactory.MakeButton(rt, "Reanudar", c, new Vector2(0f, 55f), new Vector2(560f, 64f), Resume);
            UiFactory.MakeButton(rt, "Misión completa", c, new Vector2(0f, -20f), new Vector2(560f, 64f), () => Show(Page.Mission));
            UiFactory.MakeButton(rt, "Instrucciones", c, new Vector2(0f, -95f), new Vector2(560f, 64f), () => { if (GameUI.Instance != null) GameUI.Instance.ShowBriefing(); });
            UiFactory.MakeButton(rt, "Opciones", c, new Vector2(0f, -170f), new Vector2(560f, 64f), () => Show(Page.Options));
            UiFactory.MakeButton(rt, "Salir al menú principal", c, new Vector2(0f, -245f), new Vector2(560f, 64f), () => { Resume(); LevelManager.LoadMainMenu(); });
        }

        /// <summary>Objetivo en curso con su progreso y pista, igual que el panel del HUD.</summary>
        void RefreshObjective()
        {
            var mm = MissionManager.Instance;
            var current = mm != null ? mm.CurrentObjective : null;
            if (current == null)
            {
                objectiveText.text = mm != null && mm.Mission != null && mm.TotalCount > 0
                    ? "<color=#C7D661><size=23>OBJETIVOS CUMPLIDOS</size></color>\nNo queda nada pendiente."
                    : "<color=#C7D661><size=23>OBJETIVO</size></color>\nExplora.";
                return;
            }
            string hint = string.IsNullOrEmpty(current.hint) ? "" : "\n<size=23><color=#E0E8D19E>" + current.hint + "</color></size>";
            objectiveText.text = $"<color=#C7D661><size=23>OBJETIVO {mm.CompletedCount + 1} DE {mm.TotalCount}</size></color>\n"
                                 + current.description + mm.ProgressSuffix(current.id) + hint;
        }

        void BuildMission()
        {
            missionPage = UiFactory.Node("Mission", root.transform).gameObject;
            var rt = (RectTransform)missionPage.transform;
            UiFactory.Fill(rt);
            missionText = UiFactory.Label(rt, "Text", "", 32, TextAnchor.UpperLeft, UiFactory.Ink, Face.Body);
            UiFactory.Place(missionText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1100f, 440f));
            UiFactory.MakeButton(rt, "Volver", new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(360f, 60f), () => Show(Page.Main));
        }

        void BuildOptions()
        {
            options = new OptionsPage(root.transform, () => Show(Page.Main));
            optionsPage = options.Root;
        }

        public void Toggle()
        {
            if (IsOpen) HandleEscape();
            else Open();
        }

        /// <summary>ESC dentro del menú: vuelve a la página principal o reanuda.</summary>
        public void HandleEscape()
        {
            if (page != Page.Main) Show(Page.Main);
            else Resume();
        }

        void Open()
        {
            if (GameState.Captured) return;
            IsOpen = true;
            root.SetActive(true);
            GameState.SetPaused(true);
            Show(Page.Main);
        }

        public void Resume()
        {
            if (!IsOpen) return;
            IsOpen = false;
            root.SetActive(false);
            GameState.SetPaused(false);
        }

        /// <summary>
        /// Oculta el menú sin cerrarlo (sigue en pausa) mientras otra pantalla lo tapa, p. ej. Instrucciones; al
        /// destaparlo vuelve a la página principal.
        /// </summary>
        public void SetCovered(bool covered)
        {
            if (!IsOpen) return;
            root.SetActive(!covered);
            if (!covered) Show(Page.Main);
        }

        void Show(Page next)
        {
            page = next;
            mainPage.SetActive(next == Page.Main);
            missionPage.SetActive(next == Page.Mission);
            optionsPage.SetActive(next == Page.Options);

            if (next == Page.Main) { RefreshLevelInfo(); RefreshObjective(); }
            if (next == Page.Mission) RefreshMission();
            if (next == Page.Options) options.Refresh();
            UiFactory.SelectFirst(next == Page.Main ? mainPage.transform : next == Page.Mission ? missionPage.transform : optionsPage.transform);
        }

        void RefreshLevelInfo()
        {
            var lm = LevelManager.Instance;
            int index = lm != null && lm.Level != null ? lm.Level.levelIndex : 1;
            string checkpoint = SaveSystem.Data.checkpointReached ? "checkpoint alcanzado" : $"checkpoint en el Nivel {SaveSystem.CheckpointLevel}: pendiente";
            string name = lm != null && lm.Level != null ? lm.Level.displayName : "";
            int total = LevelCatalog.Instance != null && LevelCatalog.Instance.levels != null ? LevelCatalog.Instance.levels.Length : 8;
            levelText.text = $"Nivel {index} / {total} · {name} · {checkpoint}";
        }

        void RefreshMission()
        {
            var mm = MissionManager.Instance;
            if (mm == null || mm.Mission == null) { missionText.text = "Sin misión activa."; return; }

            var sb = new StringBuilder();
            sb.AppendLine(mm.Mission.title);
            sb.AppendLine($"Objetivos cumplidos: {mm.CompletedCount} de {mm.TotalCount}\n");
            foreach (var o in mm.Mission.objectives)
            {
                bool done = mm.IsCompleted(o.id);
                string counter = done ? "" : mm.ProgressSuffix(o.id); // p. ej. " (1/2)" firmas reunidas, igual que en el HUD
                sb.AppendLine((done ? "<color=#8FA060>[x]  " + o.description + "</color>" : "[  ]  " + o.description + counter));
                if (!done && !string.IsNullOrEmpty(o.hint) && o == mm.CurrentObjective) sb.AppendLine("<size=24><color=#C7D561>      " + o.hint + "</color></size>");
            }
            missionText.text = sb.ToString();
        }
    }
}
