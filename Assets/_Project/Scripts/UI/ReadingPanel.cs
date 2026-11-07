using UnityEngine;
using UnityEngine.UI;
using Aula0.Core;
using Aula0.Inventory;

namespace Aula0.UI
{
    /// <summary>Panel de lectura de una nota o letrero. Se cierra con E o ESC (lo gestiona GameUI).</summary>
    public class ReadingPanel : MonoBehaviour
    {
        GameObject panel;
        Text closeHint;
        Text title;
        Text body;

        public bool IsOpen { get; private set; }
        public int OpenedFrame { get; private set; }

        public void Build(Transform canvas)
        {
            var root = UiFactory.Node("ReadingPanel", canvas);
            UiFactory.Fill(root);
            panel = root.gameObject;

            var dim = UiFactory.Box(root, "Dim", new Color(0f, 0f, 0f, 0.55f));
            UiFactory.Fill(dim.rectTransform);

            var paper = UiFactory.Box(root, "Paper", new Color(0.8f, 0.78f, 0.66f, 0.97f));
            UiFactory.Place(paper.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 640f));

            title = UiFactory.Label(paper.transform, "Title", "", 40, TextAnchor.UpperLeft, new Color(0.12f, 0.1f, 0.08f));
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(800f, 60f));
            body = UiFactory.Label(paper.transform, "Body", "", 30, TextAnchor.UpperLeft, new Color(0.15f, 0.13f, 0.1f));
            UiFactory.Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 440f));
            var hint = UiFactory.Label(paper.transform, "Hint", "[E] cerrar", 22, TextAnchor.LowerRight, new Color(0.25f, 0.22f, 0.18f));
            closeHint = hint;
            UiFactory.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-30f, 20f), new Vector2(300f, 40f));

            panel.SetActive(false);
        }

        void OnEnable() => GameEvents.NoteRead += Open;
        void OnDisable() => GameEvents.NoteRead -= Open;

        public void Open(NoteDefinition note)
        {
            if (note == null || IsOpen) return;
            closeHint.text = $"[{PlayerInput.InteractLabel}] cerrar";
            title.text = note.title;
            body.text = note.body;
            panel.SetActive(true);
            IsOpen = true;
            OpenedFrame = Time.frameCount;
            GameState.PushUiLock();
        }

        public void Close()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            IsOpen = false;
            GameState.PopUiLock();
        }
    }
}
