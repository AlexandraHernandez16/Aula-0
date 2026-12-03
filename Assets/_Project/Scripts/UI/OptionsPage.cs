using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Aula0.Core;

namespace Aula0.UI
{
    /// <summary>Página de opciones compartida por el menú de pausa y el menú principal.</summary>
    public class OptionsPage
    {
        readonly Text qualityLabel;
        readonly Text flashingLabel;
        public GameObject Root { get; }

        public OptionsPage(Transform parent, UnityAction onBack)
        {
            var rt = UiFactory.Node("Options", parent);
            UiFactory.Fill(rt);
            Root = rt.gameObject;
            var c = new Vector2(0.5f, 0.5f);

            AddRow(rt, "Sensibilidad del mouse", 230f, 0.1f, 3f, GameSettings.MouseSensitivity, v => GameSettings.MouseSensitivity = v);
            AddRow(rt, "Brillo", 160f, 0.5f, 1.5f, GameSettings.Brightness, v => GameSettings.Brightness = v);
            AddRow(rt, "Volumen de efectos", 90f, 0f, 1f, GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);
            AddRow(rt, "Volumen de ambiente", 20f, 0f, 1f, GameSettings.AmbientVolume, v => GameSettings.AmbientVolume = v);
            AddRow(rt, "Volumen de música", -50f, 0f, 1f, GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);

            qualityLabel = UiFactory.Label(rt, "QualityLabel", "", 28, TextAnchor.MiddleLeft, UiFactory.Ink);
            UiFactory.Place(qualityLabel.rectTransform, c, new Vector2(-250f, -120f), new Vector2(430f, 44f));
            UiFactory.MakeButton(rt, "Cambiar calidad", c, new Vector2(230f, -120f), new Vector2(400f, 56f), CycleQuality, 26);

            // Accesibilidad: el susto de captura cambia el estrobo por un tinte rojo fijo.
            flashingLabel = UiFactory.Label(rt, "ReduceFlashingLabel", "", 28, TextAnchor.MiddleLeft, UiFactory.Ink);
            UiFactory.Place(flashingLabel.rectTransform, c, new Vector2(-250f, -190f), new Vector2(430f, 44f));
            UiFactory.MakeButton(rt, "Cambiar", c, new Vector2(230f, -190f), new Vector2(400f, 56f), ToggleFlashing, 26);

            UiFactory.MakeButton(rt, "Volver", c, new Vector2(0f, -280f), new Vector2(360f, 60f), onBack);
            Refresh();
        }

        static void AddRow(RectTransform parent, string label, float y, float min, float max, float value, UnityAction<float> onChange)
        {
            var c = new Vector2(0.5f, 0.5f);
            var text = UiFactory.Label(parent, "Label_" + label, label, 28, TextAnchor.MiddleLeft, UiFactory.Ink);
            UiFactory.Place(text.rectTransform, c, new Vector2(-250f, y), new Vector2(430f, 44f));
            UiFactory.MakeSlider(parent, c, new Vector2(230f, y), new Vector2(400f, 40f), min, max, value, onChange);
        }

        void CycleQuality()
        {
            GameSettings.QualityLevel = (GameSettings.QualityLevel + 1) % QualitySettings.names.Length;
            Refresh();
        }

        void ToggleFlashing()
        {
            GameSettings.ReduceFlashing = !GameSettings.ReduceFlashing;
            Refresh();
        }

        public void Refresh()
        {
            qualityLabel.text = "Calidad gráfica: " + GameSettings.QualityName;
            flashingLabel.text = "Reducir parpadeos: " + (GameSettings.ReduceFlashing ? "Sí" : "No");
        }
    }
}
