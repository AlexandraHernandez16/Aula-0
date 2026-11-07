using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Aula0.Core;
using Aula0.Inventory;
using Aula0.Player;

namespace Aula0.UI
{
    /// <summary>Inventario de notas y pistas (Tab): lista a la izquierda, texto completo a la derecha.</summary>
    public class NotesPanel : MonoBehaviour
    {
        GameObject panel;
        Text closeHint;
        RectTransform listRoot;
        Text bodyTitle;
        Text bodyText;
        readonly List<GameObject> entries = new List<GameObject>();

        public bool IsOpen { get; private set; }

        public void Build(Transform canvas)
        {
            var root = UiFactory.Node("NotesPanel", canvas);
            UiFactory.Fill(root);
            panel = root.gameObject;

            var dim = UiFactory.Box(root, "Dim", new Color(0f, 0f, 0f, 0.6f));
            UiFactory.Fill(dim.rectTransform);

            var window = UiFactory.Box(root, "Window", UiFactory.PanelColor);
            UiFactory.Place(window.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 760f));

            var header = UiFactory.Label(window.transform, "Header", "NOTAS Y PISTAS", 38, TextAnchor.UpperLeft, UiFactory.Accent);
            UiFactory.Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -28f), new Vector2(600f, 50f));
            var hint = UiFactory.Label(window.transform, "Hint", "[Tab] cerrar", 22, TextAnchor.UpperRight, UiFactory.Dim);
            closeHint = hint;
            UiFactory.Place(hint.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -34f), new Vector2(300f, 40f));

            listRoot = UiFactory.Node("List", window.transform);
            UiFactory.Place(listRoot, new Vector2(0f, 1f), new Vector2(40f, -100f), new Vector2(420f, 620f));

            bodyTitle = UiFactory.Label(window.transform, "BodyTitle", "", 34, TextAnchor.UpperLeft, UiFactory.Ink);
            UiFactory.Place(bodyTitle.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -100f), new Vector2(820f, 50f));
            bodyText = UiFactory.Label(window.transform, "BodyText", "", 28, TextAnchor.UpperLeft, UiFactory.Ink);
            UiFactory.Place(bodyText.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -160f), new Vector2(820f, 540f));

            panel.SetActive(false);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            panel.SetActive(true);
            closeHint.text = $"[{PlayerInput.NotesLabel}] cerrar";
            GameState.PushUiLock();
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            panel.SetActive(false);
            GameState.PopUiLock();
        }

        void Refresh()
        {
            foreach (var e in entries) Destroy(e);
            entries.Clear();

            var inventory = PlayerRoot.Instance != null ? PlayerRoot.Instance.Inventory : null;
            if (inventory == null || inventory.Notes.Count == 0)
            {
                bodyTitle.text = "";
                bodyText.text = "Aún no has encontrado nada.\n\nLas notas, letreros y horarios que leas se archivarán aquí.";
                return;
            }

            float y = 0f;
            foreach (var note in inventory.Notes)
            {
                var captured = note;
                var btn = UiFactory.MakeButton(listRoot, note.title, new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(420f, 56f), () => Show(captured), 24);
                entries.Add(btn.gameObject);
                y -= 64f;
            }
            Show(inventory.Notes[inventory.Notes.Count - 1]);
        }

        void Show(NoteDefinition note)
        {
            bodyTitle.text = note.title;
            bodyText.text = note.body;
        }
    }
}
