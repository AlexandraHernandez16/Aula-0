using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Aula0.UI
{
    public enum Face { Auto, Title, Ui, Body }

    /// <summary>
    /// Constructor de uGUI por código. Toda la interfaz se arma en ejecución con estos helpers, así no hay prefabs
    /// de UI con referencias frágiles y el estilo (tipografía de letrero institucional, tonos apagados) es único.
    /// Tipografías (Latin Modern, licencia GUST): versalitas serif para títulos, sans semicondensada para la
    /// interfaz y sans normal para párrafos.
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color Ink = new Color(0.88f, 0.91f, 0.82f, 1f);
        public static readonly Color Dim = new Color(0.88f, 0.91f, 0.82f, 0.62f);
        public static readonly Color PanelColor = new Color(0.03f, 0.04f, 0.03f, 0.94f);
        public static readonly Color Accent = new Color(0.78f, 0.84f, 0.38f, 1f);
        public static readonly Color Danger = new Color(0.78f, 0.2f, 0.15f, 1f);
        public static readonly Color ButtonColor = new Color(0.07f, 0.09f, 0.07f, 0.92f);

        static Font title, ui, body, fallback;

        static Font Fallback => fallback != null ? fallback : (fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        static Font Load(string path) { var f = Resources.Load<Font>(path); return f != null ? f : Fallback; }

        public static Font TitleFont => title != null ? title : (title = Load("Fonts/LM_RomanCaps"));
        public static Font UiFont => ui != null ? ui : (ui = Load("Fonts/LM_SansDemiCond"));
        public static Font BodyFont => body != null ? body : (body = Load("Fonts/LM_Sans"));
        public static Font Font => UiFont;

        public static Canvas CreateCanvas(string name, Transform parent, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f; // escala por altura: la maquetación (1080 de alto) se conserva en cualquier ventana
            return canvas;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Coloca un nodo anclado a un punto (pivote = ancla): pos es el desplazamiento desde ese punto.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static Image Box(Transform parent, string name, Color color)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string content, int size, TextAnchor align, Color color, Face face = Face.Auto, bool shadow = true)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = PickFont(face, size);
            t.text = content;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = face == Face.Body ? 1.12f : 1.05f;
            t.supportRichText = true;
            t.raycastTarget = false;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.7f);
                s.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        static Font PickFont(Face face, int size)
        {
            switch (face)
            {
                case Face.Title: return TitleFont;
                case Face.Body: return BodyFont;
                case Face.Ui: return UiFont;
                default: return size >= 56 ? TitleFont : UiFont;
            }
        }

        /// <summary>Botón estándar: placa oscura con filo de acento.</summary>
        public static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick, int fontSize = 32)
        {
            var rt = Node("Btn_" + label, parent);
            Place(rt, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = ButtonColor;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.6f, 1.7f, 1.2f, 1f);
            colors.pressedColor = new Color(0.7f, 0.75f, 0.5f, 1f);
            colors.selectedColor = colors.highlightedColor; // con el mando se navega por selección: debe verse igual que el mouse encima
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            var edge = Box(rt, "Edge", new Color(Accent.r, Accent.g, Accent.b, 0.85f));
            edge.rectTransform.anchorMin = Vector2.zero;
            edge.rectTransform.anchorMax = new Vector2(0f, 1f);
            edge.rectTransform.offsetMin = Vector2.zero;
            edge.rectTransform.offsetMax = new Vector2(4f, 0f);

            var text = Label(rt, "Label", label.ToUpperInvariant(), fontSize, TextAnchor.MiddleCenter, Ink, Face.Ui);
            Fill(text.rectTransform);
            rt.gameObject.AddComponent<ButtonSelectFx>().Setup(btn, text, edge);
            return btn;
        }

        /// <summary>Botón de menú principal: texto alineado a la izquierda con barra de acento que aparece al pasar el mouse.</summary>
        public static Button MakeMenuButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick)
        {
            var rt = Node("Menu_" + label, parent);
            Place(rt, anchor, pos, size);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);

            var bar = Box(rt, "Bar", new Color(Accent.r, Accent.g, Accent.b, 0f));
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.offsetMin = new Vector2(0f, 6f);
            bar.rectTransform.offsetMax = new Vector2(4f, -6f);

            var text = Label(rt, "Label", label.ToUpperInvariant(), 40, TextAnchor.MiddleLeft, Dim, Face.Ui);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(24f, 0f);
            text.rectTransform.offsetMax = Vector2.zero;

            var fx = rt.gameObject.AddComponent<MenuButtonFx>();
            fx.Setup(btn, text, bar);
            return btn;
        }

        public static Slider MakeSlider(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float min, float max, float value, UnityAction<float> onChange)
        {
            var root = Node("Slider", parent);
            Place(root, anchor, pos, size);

            var bg = Box(root, "Background", new Color(0.15f, 0.18f, 0.14f, 1f));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.65f);
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = Node("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.35f);
            fillArea.anchorMax = new Vector2(1f, 0.65f);
            fillArea.offsetMin = new Vector2(6f, 0f);
            fillArea.offsetMax = new Vector2(-6f, 0f);
            var fill = Box(fillArea, "Fill", Accent);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            var handleArea = Node("Handle Slide Area", root);
            Fill(handleArea);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
            var handle = Box(handleArea, "Handle", Ink);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(18f, 0f);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            var sc = slider.colors;
            sc.highlightedColor = sc.selectedColor = new Color(Accent.r / Ink.r, Accent.g / Ink.g, Accent.b / Ink.b, 1f); // la manija toma el color de acento al seleccionarla
            slider.colors = sc;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(onChange);
            return slider;
        }

        /// <summary>Degradado negro -> transparente para dar legibilidad al texto sobre la escena 3D.</summary>
        public static Sprite GradientSprite(bool horizontal)
        {
            const int n = 128;
            var tex = new Texture2D(horizontal ? n : 1, horizontal ? 1 : n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Pow(1f - i / (n - 1f), 1.6f);
                tex.SetPixel(horizontal ? i : 0, horizontal ? 0 : i, new Color(0f, 0f, 0f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Selecciona el primer botón activo de un panel para poder navegar con el mando / teclado.</summary>
        public static void SelectFirst(Transform root)
        {
            if (EventSystem.current == null || root == null) return;
            foreach (var b in root.GetComponentsInChildren<Button>(false))
                if (b.interactable) { EventSystem.current.SetSelectedGameObject(b.gameObject); return; }
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }

    /// <summary>
    /// Indicador de selección de <see cref="UiFactory.MakeButton"/>: al elegirlo con el mando (o pasar el mouse) el borde de
    /// acento se ensancha y se enciende, y el texto toma el color de acento.
    /// </summary>
    public class ButtonSelectFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        Button button;
        Text label;
        Image edge;
        bool hover, selected;
        float t;

        public void Setup(Button b, Text l, Image edgeImage) { button = b; label = l; edge = edgeImage; }

        public void OnPointerEnter(PointerEventData e) { if (button != null && button.interactable) hover = true; }
        public void OnPointerExit(PointerEventData e) => hover = false;
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;
        void OnDisable() { hover = selected = false; t = 0f; Apply(); }

        void Update()
        {
            bool on = (hover || selected) && button != null && button.interactable;
            t = Mathf.MoveTowards(t, on ? 1f : 0f, Time.unscaledDeltaTime * 9f);
            Apply();
        }

        void Apply()
        {
            if (edge == null || label == null) return;
            edge.rectTransform.offsetMax = new Vector2(Mathf.Lerp(4f, 12f, t), 0f);
            var c = UiFactory.Accent;
            edge.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.85f, 1f, t));
            label.color = Color.Lerp(UiFactory.Ink, c, t);
        }
    }

    /// <summary>Efecto del botón de menú principal: resalta el texto, lo desplaza y muestra la barra de acento.</summary>
    public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        Button button;
        Text label;
        Image bar;
        RectTransform labelRect;
        bool hover, selected;
        float t;

        public void Setup(Button b, Text l, Image barImage)
        {
            button = b; label = l; bar = barImage;
            labelRect = l.rectTransform;
        }

        public void OnPointerEnter(PointerEventData e) { if (button != null && button.interactable) hover = true; }
        public void OnPointerExit(PointerEventData e) => hover = false;
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;

        void Update()
        {
            if (button == null) return;
            bool on = (hover || selected) && button.interactable;
            t = Mathf.MoveTowards(t, on ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            var baseColor = button.interactable ? UiFactory.Dim : new Color(UiFactory.Dim.r, UiFactory.Dim.g, UiFactory.Dim.b, 0.25f);
            label.color = Color.Lerp(baseColor, UiFactory.Ink, t);
            labelRect.offsetMin = new Vector2(24f + 18f * t, 0f);
            var c = UiFactory.Accent;
            bar.color = new Color(c.r, c.g, c.b, t);
        }
    }
}
