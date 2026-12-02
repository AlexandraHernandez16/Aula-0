using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Aula0.Core
{
    /// <summary>
    /// Fundido a negro entre escenas. El velo vive en un canvas que sobrevive al cambio de escena: así no hay un
    /// destello entre la escena que se cierra y la que se abre. Quien carga la escena pide el fundido de entrada
    /// con <see cref="RequestFadeIn"/> y la escena nueva lo consume con <see cref="ConsumeFadeIn"/>.
    /// Como el velo sobrevive al cambio de escena, una escena que arranca SIN fundido pendiente debe quitarlo
    /// (<see cref="Clear"/>; lo hace <c>LevelManager.Start</c>): si no, un fundido a negro interrumpido (p. ej. ser atrapado
    /// durante el fundido de una puerta) deja la pantalla negra para siempre tras reiniciar.
    /// </summary>
    public static class ScreenFade
    {
        static GameObject host;
        static Image veil;
        static bool pendingFadeIn;

        public static void RequestFadeIn() => pendingFadeIn = true;

        /// <summary>Opacidad actual del velo (0 = no hay velo). Lo usan las pruebas para detectar una pantalla negra que se quedó puesta.</summary>
        public static float VeilAlpha => veil != null ? veil.color.a : 0f;

        /// <summary>Hay un fundido de entrada pedido que la escena nueva todavía no consume.</summary>
        public static bool FadeInPending => pendingFadeIn;

        public static bool ConsumeFadeIn()
        {
            bool value = pendingFadeIn;
            pendingFadeIn = false;
            return value;
        }

        static Image EnsureVeil()
        {
            if (veil != null) return veil;
            host = new GameObject("ScreenFade");
            Object.DontDestroyOnLoad(host);
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;

            var go = new GameObject("Veil");
            go.transform.SetParent(host.transform, false);
            veil = go.AddComponent<Image>();
            veil.color = new Color(0f, 0f, 0f, 0f);
            veil.raycastTarget = false;
            var rt = veil.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return veil;
        }

        public static IEnumerator FadeOut(float seconds)
        {
            var v = EnsureVeil();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                v.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            v.color = Color.black;
        }

        public static IEnumerator FadeIn(float seconds)
        {
            var v = EnsureVeil();
            v.color = Color.black;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                v.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            Clear();
        }

        /// <summary>Quita el velo (se usa al terminar el fundido o si la escena siguiente no llega a cargarse).</summary>
        public static void Clear()
        {
            if (host != null) Object.Destroy(host);
            host = null;
            veil = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            host = null;
            veil = null;
            pendingFadeIn = false;
        }
    }
}
