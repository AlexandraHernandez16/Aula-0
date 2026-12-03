using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Aula0.Core;
using Aula0.Interaction;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.UI
{
    /// <summary>
    /// HUD: indicador de interacción con la tecla E, batería de linterna, resistencia, avisos, el objetivo actual con su
    /// pista (arriba a la izquierda; solo con <see cref="GameSettings.ShowObjectiveHud"/>) y marcadores en pantalla que
    /// señalan lo que hay que buscar.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        class Marker
        {
            public RectTransform root;
            public Text label;
            public CanvasGroup group;
        }

        RectTransform canvasRect;
        Image crosshair;
        Text prompt;
        Image batteryFill;
        Text batteryLabel;
        CanvasGroup staminaGroup;
        Image staminaFill;
        CanvasGroup toastGroup;
        Text toastText;

        GameObject tracker;
        CanvasGroup hudGroup;
        Text trackerHeader, trackerGoal, trackerHint;
        string trackerKey = "";
        readonly List<Marker> markers = new List<Marker>();

        readonly Queue<string> toasts = new Queue<string>();
        float toastTimer;
        bool subscribed;

        public void Build(Transform canvas)
        {
            canvasRect = (RectTransform)canvas;
            var root = UiFactory.Node("Hud", canvas);
            UiFactory.Fill(root);
            hudGroup = root.gameObject.AddComponent<CanvasGroup>();

            // Punto central + indicación de interacción
            crosshair = UiFactory.Box(root, "Crosshair", new Color(1f, 1f, 1f, 0.35f));
            UiFactory.Place(crosshair.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
            prompt = UiFactory.Label(root, "Prompt", "", 34, TextAnchor.MiddleCenter, UiFactory.Ink);
            UiFactory.Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -64f), new Vector2(900f, 54f));

            BuildTracker(root);
            for (int i = 0; i < 3; i++) markers.Add(BuildMarker(root, i));

            // Batería (inferior derecha)
            var battery = UiFactory.Node("Battery", root);
            UiFactory.Place(battery, new Vector2(1f, 0f), new Vector2(-40f, 36f), new Vector2(240f, 44f));
            batteryLabel = UiFactory.Label(battery, "Label", "LINTERNA 100%", 22, TextAnchor.LowerRight, UiFactory.Dim);
            batteryLabel.rectTransform.anchorMin = new Vector2(0f, 0.4f);
            batteryLabel.rectTransform.anchorMax = Vector2.one;
            batteryLabel.rectTransform.offsetMin = batteryLabel.rectTransform.offsetMax = Vector2.zero;
            var batteryBg = UiFactory.Box(battery, "Bg", new Color(1f, 1f, 1f, 0.12f));
            batteryBg.rectTransform.anchorMin = Vector2.zero;
            batteryBg.rectTransform.anchorMax = new Vector2(1f, 0.3f);
            batteryBg.rectTransform.offsetMin = batteryBg.rectTransform.offsetMax = Vector2.zero;
            batteryFill = UiFactory.Box(batteryBg.transform, "Fill", Color.white);
            batteryFill.rectTransform.anchorMin = Vector2.zero;
            batteryFill.rectTransform.anchorMax = Vector2.one;
            batteryFill.rectTransform.offsetMin = batteryFill.rectTransform.offsetMax = Vector2.zero;
            // Barra por anclas: Image.Type.Filled solo funciona con sprite y estas barras son rectángulos de color.

            // Resistencia (centro inferior, discreta)
            var stamina = UiFactory.Node("Stamina", root);
            UiFactory.Place(stamina, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(240f, 6f));
            staminaGroup = stamina.gameObject.AddComponent<CanvasGroup>();
            staminaGroup.alpha = 0f;
            var staminaBg = UiFactory.Box(stamina, "Bg", new Color(1f, 1f, 1f, 0.12f));
            UiFactory.Fill(staminaBg.rectTransform);
            staminaFill = UiFactory.Box(stamina, "Fill", new Color(0.85f, 0.9f, 0.75f, 0.8f));
            UiFactory.Fill(staminaFill.rectTransform);
            staminaFill.rectTransform.pivot = new Vector2(0f, 0.5f); // se vacía de derecha a izquierda

            // Avisos
            var toastRoot = UiFactory.Node("Toast", root);
            UiFactory.Place(toastRoot, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1000f, 80f));
            toastGroup = toastRoot.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastText = UiFactory.Label(toastRoot, "Text", "", 32, TextAnchor.UpperCenter, UiFactory.Ink);
            UiFactory.Fill(toastText.rectTransform);
        }

        void BuildTracker(Transform root)
        {
            var rt = UiFactory.Node("ObjectiveTracker", root);
            tracker = rt.gameObject;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(48f, -44f);
            rt.sizeDelta = new Vector2(700f, 0f);

            // Fondo y filo de acento fuera del layout; los textos fluyen en vertical y el panel crece según su contenido.
            var bg = UiFactory.Box(rt, "Bg", new Color(0.02f, 0.03f, 0.02f, 0.66f));
            UiFactory.Fill(bg.rectTransform);
            bg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var edge = UiFactory.Box(rt, "Edge", UiFactory.Accent);
            edge.rectTransform.anchorMin = Vector2.zero;
            edge.rectTransform.anchorMax = new Vector2(0f, 1f);
            edge.rectTransform.offsetMin = Vector2.zero;
            edge.rectTransform.offsetMax = new Vector2(5f, 0f);
            edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(26, 20, 12, 14);
            v.spacing = 4f;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            rt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            trackerHeader = UiFactory.Label(rt, "Header", "OBJETIVO", 23, TextAnchor.UpperLeft, UiFactory.Accent, Face.Ui);
            trackerGoal = UiFactory.Label(rt, "Goal", "", 30, TextAnchor.UpperLeft, UiFactory.Ink, Face.Ui);
            trackerHint = UiFactory.Label(rt, "Hint", "", 23, TextAnchor.UpperLeft, UiFactory.Dim, Face.Body);
        }

        Marker BuildMarker(Transform root, int index)
        {
            var rt = UiFactory.Node("Marker" + index, root);
            UiFactory.Place(rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 120f));
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var diamond = UiFactory.Box(rt, "Diamond", UiFactory.Accent);
            UiFactory.Place(diamond.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(26f, 26f));
            diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var ring = UiFactory.Box(rt, "Ring", new Color(0f, 0f, 0f, 0.55f));
            UiFactory.Place(ring.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(36f, 36f));
            ring.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            ring.transform.SetAsFirstSibling();

            var label = UiFactory.Label(rt, "Label", "", 28, TextAnchor.UpperCenter, UiFactory.Accent, Face.Ui);
            UiFactory.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(240f, 70f));
            return new Marker { root = rt, label = label, group = group };
        }

        void OnEnable() => GameEvents.Toast += Enqueue;
        void OnDisable()
        {
            GameEvents.Toast -= Enqueue;
            if (MissionManager.Instance != null) MissionManager.Instance.ObjectiveCompleted -= OnObjective;
        }

        void Enqueue(string message) => toasts.Enqueue(message);

        void OnObjective(ObjectiveDefinition objective)
        {
            var m = MissionManager.Instance;
            toasts.Enqueue($"Objetivo completado ({m.CompletedCount}/{m.TotalCount})");
        }

        void Update()
        {
            if (!subscribed && MissionManager.Instance != null)
            {
                MissionManager.Instance.ObjectiveCompleted += OnObjective;
                subscribed = true;
            }

            var player = PlayerRoot.Instance;
            UpdatePrompt(player);
            UpdateTracker();
            UpdateMarkers(player);
            UpdateBattery();
            UpdateStamina(player);
            UpdateToast();
        }

        /// <summary>Oculta todo el HUD (p. ej. mientras se lee la introducción del nivel).</summary>
        public void SetVisible(bool visible) { if (hudGroup != null) hudGroup.alpha = visible ? 1f : 0f; }

        void UpdateTracker()
        {
            var mm = MissionManager.Instance;
            var current = mm != null ? mm.CurrentObjective : null;
            // Solo si el jugador lo pide en Opciones; si no, el objetivo se consulta en el menú de pausa.
            tracker.SetActive(current != null && GameSettings.ShowObjectiveHud);
            if (current == null) return;

            string suffix = mm.ProgressSuffix(current.id);
            string key = current.id + mm.CompletedCount + suffix;
            if (key == trackerKey) return;
            trackerKey = key;
            trackerHeader.text = $"OBJETIVO {mm.CompletedCount + 1} DE {mm.TotalCount}";
            trackerGoal.text = current.description + suffix;
            trackerHint.text = current.hint;
        }

        void UpdateMarkers(PlayerRoot player)
        {
            var cam = player != null && player.Look != null ? player.Look.Camera : null;
            int used = 0;
            if (cam != null && GameState.PlayerControl)
            {
                foreach (var target in ObjectiveTarget.All)
                {
                    if (used >= markers.Count) break;
                    if (!target.IsActive) continue;
                    DrawMarker(markers[used++], target, cam, player);
                }
            }
            for (int i = used; i < markers.Count; i++) markers[i].group.alpha = 0f;
        }

        void DrawMarker(Marker m, ObjectiveTarget target, Camera cam, PlayerRoot player)
        {
            Vector3 world = target.MarkerPosition;
            Vector3 sp = cam.WorldToScreenPoint(world);
            bool behind = sp.z < 0f;
            if (behind) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }

            const float marginX = 140f, marginTop = 120f, marginBottom = 160f;
            bool offscreen = behind || sp.x < marginX || sp.x > Screen.width - marginX || sp.y < marginBottom || sp.y > Screen.height - marginTop;
            sp.x = Mathf.Clamp(sp.x, marginX, Screen.width - marginX);
            sp.y = Mathf.Clamp(behind ? marginBottom : sp.y, marginBottom, Screen.height - marginTop);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out Vector2 local);
            m.root.anchoredPosition = local;

            float distance = Vector3.Distance(player.transform.position, world);
            m.label.text = $"{target.Label}\n<size=22>{Mathf.RoundToInt(distance)} m</size>";
            // Si ya lo tienes delante y muy cerca, el marcador se atenúa para no estorbar la interacción.
            m.group.alpha = !offscreen && distance < 2.2f ? 0.3f : 0.95f;
        }

        void UpdatePrompt(PlayerRoot player)
        {
            string text = "";
            bool active = false;
            if (player != null && GameState.PlayerControl)
            {
                if (player.Hide != null && player.Hide.IsHidden && !player.Hide.IsBusy) { text = $"[{PlayerInput.InteractLabel}] Salir del escondite"; active = true; }
                else if (player.Interactor != null && player.Interactor.Target != null)
                {
                    text = $"[{PlayerInput.InteractLabel}] " + player.Interactor.Target.Prompt;
                    active = true;
                }
            }
            prompt.text = text;
            crosshair.color = active ? new Color(0.9f, 1f, 0.6f, 0.9f) : new Color(1f, 1f, 1f, 0.3f);
            crosshair.rectTransform.sizeDelta = Vector2.one * (active ? 12f : 6f);
        }

        void UpdateBattery()
        {
            var flash = Flashlight.Instance;
            bool has = flash != null && flash.Unlocked;
            batteryLabel.transform.parent.gameObject.SetActive(has); // sin linterna no hay batería que mostrar
            if (!has) return;
            float b = flash.Battery;
            SetBar(batteryFill, b / 100f);
            batteryLabel.text = "LINTERNA " + Mathf.CeilToInt(b) + $"%   [{PlayerInput.FlashlightLabel}]";

            Color c = b > 40f ? Color.white : b > 15f ? new Color(1f, 0.9f, 0.35f) : Color.Lerp(new Color(0.9f, 0.1f, 0.1f), Color.white, Mathf.Sin(Time.unscaledTime * 12f) > 0f ? 0.1f : 0f);
            batteryFill.color = c;
            batteryLabel.color = flash.IsOn ? UiFactory.Ink : UiFactory.Dim;
        }

        /// <summary>Largo de una barra: el borde derecho del relleno se mueve entre 0 y 1 del ancho del fondo.</summary>
        static void SetBar(Image fill, float amount)
        {
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        void UpdateStamina(PlayerRoot player)
        {
            if (player == null || player.Stamina == null) return;
            var s = player.Stamina;
            SetBar(staminaFill, s.Normalized);
            float target = (s.IsRunning || s.Normalized < 0.995f) ? 1f : 0f;
            staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, target, Time.unscaledDeltaTime * 3f);
            staminaFill.color = s.Exhausted ? new Color(0.9f, 0.4f, 0.3f, 0.9f) : new Color(0.85f, 0.9f, 0.75f, 0.8f);
        }

        void UpdateToast()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                float fade = Mathf.Clamp01(Mathf.Min(toastTimer, 3.4f - toastTimer) * 3f);
                toastGroup.alpha = fade;
                return;
            }
            toastGroup.alpha = 0f;
            if (toasts.Count > 0)
            {
                toastText.text = toasts.Dequeue();
                toastTimer = 3.4f;
            }
        }
    }
}
