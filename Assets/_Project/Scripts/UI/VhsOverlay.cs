using UnityEngine;
using UnityEngine.UI;
using Aula0.Core;
using Aula0.Levels;
using Aula0.Player;

namespace Aula0.UI
{
    /// <summary>
    /// Superposición de cámara VHS mientras la cámara de mano está activa: líneas de barrido, ruido de cinta, bandas de
    /// seguimiento que bajan por la pantalla, esquinas de visor, indicador REC y contador de tiempo. Se desvanece con
    /// el peso del filtro de la cámara; el resto del look (aberración cromática, grano, tinte) lo pone el Volume VHS.
    /// </summary>
    public class VhsOverlay : MonoBehaviour
    {
        RectTransform canvasRect;
        CanvasGroup group;
        RawImage scanlines, noise;
        RectTransform bandA, bandB;
        Image recDot;
        Text rec, timecode, tape;
        Texture2D noiseTexture;
        float noiseTimer, recordedSeconds;

        public void Build(Transform canvas)
        {
            canvasRect = (RectTransform)canvas;
            var root = UiFactory.Node("VhsOverlay", canvas);
            UiFactory.Fill(root);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            // Líneas de barrido: textura 1x4 que se repite cada 4 px de pantalla.
            var lineTex = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            lineTex.SetPixels(new[] { new Color(0, 0, 0, 0f), new Color(0.1f, 0.08f, 0f, 0.13f), new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.03f) });
            lineTex.Apply();
            scanlines = NewRaw(root, "Scanlines", lineTex);

            // Ruido de cinta: se desplaza al azar cada pocos fotogramas.
            noiseTexture = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color[128 * 128];
            for (int i = 0; i < px.Length; i++) { float v = 0.35f + Random.value * 0.65f; px[i] = new Color(v, v * 0.95f, v * 0.7f, Random.value * 0.07f); }
            noiseTexture.SetPixels(px);
            noiseTexture.Apply();
            noise = NewRaw(root, "Noise", noiseTexture);

            // Bandas de seguimiento (tracking) que recorren la pantalla.
            bandA = NewBand(root, "BandA", 150f, 0.045f);
            bandB = NewBand(root, "BandB", 60f, 0.03f);

            // Esquinas del visor.
            const float m = 70f, len = 70f, th = 4f;
            Corner(root, new Vector2(0, 1), new Vector2(m, -m), len, th, 1, -1);
            Corner(root, new Vector2(1, 1), new Vector2(-m, -m), len, th, -1, -1);
            Corner(root, new Vector2(0, 0), new Vector2(m, m), len, th, 1, 1);
            Corner(root, new Vector2(1, 0), new Vector2(-m, m), len, th, -1, 1);

            // Indicador REC y datos de la cinta.
            recDot = UiFactory.Box(root, "RecDot", new Color(0.95f, 0.1f, 0.1f, 1f));
            recDot.sprite = CircleSprite();
            UiFactory.Place(recDot.rectTransform, new Vector2(1f, 1f), new Vector2(-250f, -92f), new Vector2(28f, 28f));
            rec = UiFactory.Label(root, "Rec", "REC", 44, TextAnchor.MiddleLeft, Color.white, Face.Ui);
            UiFactory.Place(rec.rectTransform, new Vector2(1f, 1f), new Vector2(-208f, -92f), new Vector2(160f, 50f));
            timecode = UiFactory.Label(root, "Timecode", "00:00:00", 40, TextAnchor.MiddleLeft, Color.white, Face.Ui);
            UiFactory.Place(timecode.rectTransform, new Vector2(0f, 0f), new Vector2(100f, 100f), new Vector2(400f, 50f));
            tape = UiFactory.Label(root, "Tape", "SP   AULA 0 · " + TapeLevelName(), 30, TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.8f), Face.Ui);
            UiFactory.Place(tape.rectTransform, new Vector2(1f, 0f), new Vector2(-100f, 100f), new Vector2(700f, 40f));
        }

        void Start() => RefreshTape();

        void RefreshTape()
        {
            if (tape != null) tape.text = "SP   AULA 0 · " + TapeLevelName();
        }

        /// <summary>Nombre corto del nivel actual para la etiqueta de la cinta (1 Biblioteca … 8 CDS).</summary>
        static string TapeLevelName()
        {
            var level = LevelManager.Instance != null ? LevelManager.Instance.Level : null;
            switch (level != null ? level.levelIndex : 0)
            {
                case 1: return "BIBLIOTECA";
                case 2: return "DOCENCIA 1";
                case 3: return "DOCENCIA 4";
                case 4: return "CAFETERÍA";
                case 5: return "CECADEC";
                case 6: return "RECTORÍA";
                case 7: return "ESTACIONAMIENTO";
                case 8: return "CDS";
                default: return "AULA 0";
            }
        }

        static RawImage NewRaw(Transform parent, string name, Texture tex)
        {
            var rt = UiFactory.Node(name, parent);
            UiFactory.Fill(rt);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            return raw;
        }

        static RectTransform NewBand(Transform parent, string name, float height, float alpha)
        {
            var img = UiFactory.Box(parent, name, new Color(1f, 1f, 1f, alpha));
            img.sprite = UiFactory.GradientSprite(false);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, height);
            return rt;
        }

        static void Corner(Transform parent, Vector2 anchor, Vector2 pos, float len, float th, float dx, float dy)
        {
            var h = UiFactory.Box(parent, "CornerH", new Color(1f, 1f, 1f, 0.85f));
            h.rectTransform.anchorMin = h.rectTransform.anchorMax = anchor;
            h.rectTransform.pivot = new Vector2(dx > 0 ? 0f : 1f, dy > 0 ? 0f : 1f);
            h.rectTransform.anchoredPosition = pos;
            h.rectTransform.sizeDelta = new Vector2(len, th);
            var v = UiFactory.Box(parent, "CornerV", new Color(1f, 1f, 1f, 0.85f));
            v.rectTransform.anchorMin = v.rectTransform.anchorMax = anchor;
            v.rectTransform.pivot = h.rectTransform.pivot;
            v.rectTransform.anchoredPosition = pos;
            v.rectTransform.sizeDelta = new Vector2(th, len);
        }

        static Sprite CircleSprite()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 12f)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        void Update()
        {
            var cam = HandCamera.Instance;
            float w = cam != null && !GameState.Paused ? cam.Weight : 0f;
            group.alpha = w;
            if (w < 0.01f) return;

            float dt = Time.unscaledDeltaTime;
            scanlines.uvRect = new Rect(0f, Time.unscaledTime * 0.35f, 1f, Screen.height / 4f);

            noiseTimer -= dt;
            if (noiseTimer <= 0f)
            {
                noiseTimer = 0.045f;
                noise.uvRect = new Rect(Random.value, Random.value, Screen.width / 128f, Screen.height / 128f);
            }

            MoveBand(bandA, 0.16f, 0f);
            MoveBand(bandB, 0.31f, 0.37f);

            recordedSeconds += dt;
            int s = (int)recordedSeconds;
            timecode.text = $"{s / 3600:00}:{s / 60 % 60:00}:{s % 60:00}";
            bool blink = Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.8f;
            recDot.enabled = blink;
            rec.color = new Color(1f, 1f, 1f, blink ? 1f : 0.55f);
        }

        void MoveBand(RectTransform band, float speed, float phase)
        {
            float t = Mathf.Repeat(Time.unscaledTime * speed + phase, 1f);
            float y = Mathf.Lerp(150f, -canvasRect.rect.height - 150f, t);
            float jitter = Mathf.PerlinNoise(Time.unscaledTime * 3f, phase * 10f) * 40f - 20f;
            band.anchoredPosition = new Vector2(jitter, y);
        }
    }
}
