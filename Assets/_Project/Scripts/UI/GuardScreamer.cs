using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.UI
{
    /// <summary>
    /// Screamer de la captura del guardia corrompido (Nivel 7). Es SOLO la presentación de la captura: escucha
    /// <see cref="GameEvents.PlayerCaptured"/> y, si quien atrapó al jugador es este guardia, durante ~1.9 s pone su cara
    /// a centímetros de la cámara con una embestida brusca, estrobo rojo, estática y un grito sintético; después funde a
    /// negro y deja ver la pantalla de captura de siempre. El reinicio (<c>EndScreens</c>, <c>SaveSystem.RestartRun</c>,
    /// checkpoint del Nivel 6) no se toca: esa pantalla ya se está preparando debajo mientras dura el susto.
    /// </summary>
    public class GuardScreamer : MonoBehaviour
    {
        [SerializeField] TeacherAI ai;
        [Tooltip("Modelo de primer plano (cara, gorra, manos). Empieza inactivo; se cuelga de la cámara durante el susto.")]
        [SerializeField] Transform rig;
        [Tooltip("Mandíbula del modelo de primer plano (se abre de golpe).")]
        [SerializeField] Transform jaw;
        [Tooltip("Cabeza del modelo de primer plano (sacudidas).")]
        [SerializeField] Transform rigHead;
        [Tooltip("Ladeo fijo de la cabeza (grados, eje Z) que se suma a las sacudidas. 0 = sin cambio.")]
        [SerializeField] float headTilt = 0f;
        [Tooltip("Cuerpo normal del guardia: se oculta mientras su cara está en primer plano.")]
        [SerializeField] GameObject bodyVisual;
        [SerializeField] AudioClip scream;
        [SerializeField, Range(0f, 1f)] float screamVolume = 0.95f;
        [Tooltip("Textura de estática para la pantalla.")]
        [SerializeField] Texture2D staticTexture;
        [SerializeField] float jawOpenDegrees = 58f;

        /// <summary>Veces que se ha mostrado el screamer en esta sesión (para la prueba de flujo).</summary>
        public static int PlayCount { get; private set; }
        public bool IsPlaying { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => PlayCount = 0;

        Transform rigHome;
        GameObject overlay;
        PlayerLook look;

        void OnEnable() => GameEvents.PlayerCaptured += OnCaptured;

        void OnDisable()
        {
            GameEvents.PlayerCaptured -= OnCaptured;
            Cleanup();
        }

        void Awake()
        {
            if (ai == null) ai = GetComponent<TeacherAI>();
            if (rig != null) { rigHome = rig.parent; rig.gameObject.SetActive(false); }
        }

        void OnCaptured()
        {
            if (ai == null || ai.State != TeacherState.Capture || IsPlaying) return;
            var player = PlayerRoot.Instance;
            var cam = player != null && player.Look != null ? player.Look.Camera : null;
            if (cam == null) return;
            look = player.Look;
            StartCoroutine(Run(cam));
        }

        IEnumerator Run(Camera cam)
        {
            IsPlaying = true;
            PlayCount++;
            StopGenericCaptureSound();

            // Capa de pantalla por encima de toda la interfaz (la pantalla de captura se prepara debajo).
            var canvas = UiFactory.CreateCanvas("GuardScreamer", null, 900);
            overlay = canvas.gameObject;
            var red = UiFactory.Box(canvas.transform, "Rojo", new Color(0.55f, 0f, 0f, 0f));
            UiFactory.Fill(red.rectTransform);
            red.raycastTarget = false;
            var stat = new GameObject("Estatica", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            stat.transform.SetParent(canvas.transform, false);
            UiFactory.Fill(stat.rectTransform);
            stat.texture = staticTexture;
            stat.color = new Color(1f, 1f, 1f, 0f);
            stat.raycastTarget = false;
            var black = UiFactory.Box(canvas.transform, "Negro", Color.black);
            UiFactory.Fill(black.rectTransform);
            black.raycastTarget = false;

            var src = overlay.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.playOnAwake = false;
            src.clip = scream;
            src.volume = screamVolume * GameSettings.SfxVolume;
            src.ignoreListenerPause = true;
            if (scream != null) src.Play();

            if (rig != null)
            {
                rig.SetParent(cam.transform, false);
                rig.localRotation = Quaternion.Euler(0f, 180f, 0f);
                rig.localPosition = new Vector3(0f, -0.08f, 1.3f);
            }

            float t = 0f;
            float snap = 0f;
            Quaternion headJitter = Quaternion.identity;
            Vector3 posJitter = Vector3.zero;
            bool bodyHidden = false;
            while (t < 1.95f)
            {
                t += Time.unscaledDeltaTime;
                snap -= Time.unscaledDeltaTime;
                if (snap <= 0f)
                {
                    // Sacudidas a saltos (sin interpolar): el movimiento brusco y antinatural del guardia.
                    snap = Random.Range(0.025f, 0.07f);
                    float k = t < 1.05f ? 1f : 0.4f;
                    headJitter = Quaternion.Euler(Random.Range(-9f, 9f) * k, Random.Range(-12f, 12f) * k, Random.Range(-16f, 16f) * k);
                    posJitter = new Vector3(Random.Range(-0.03f, 0.03f), Random.Range(-0.025f, 0.025f), Random.Range(-0.02f, 0.02f)) * k;
                }

                if (t < 0.05f)
                {
                    black.color = Color.black; // corte a negro de un instante antes de la embestida
                }
                else if (t < 1.08f)
                {
                    if (!bodyHidden && bodyVisual != null) { bodyVisual.SetActive(false); bodyHidden = true; }
                    if (rig != null && !rig.gameObject.activeSelf) rig.gameObject.SetActive(true);

                    // Embestida: de 1.3 m a 0.36 m en 0.18 s, se queda encima y al final da un segundo golpe a 0.2 m.
                    float lunge = Mathf.Clamp01((t - 0.05f) / 0.18f);
                    lunge = 1f - Mathf.Pow(1f - lunge, 3f);
                    float z = Mathf.Lerp(1.3f, 0.36f, lunge);
                    if (t > 0.9f) z = Mathf.Lerp(0.36f, 0.2f, Mathf.Clamp01((t - 0.9f) / 0.08f));
                    if (rig != null) rig.localPosition = new Vector3(0f, -0.08f, z) + posJitter;
                    if (rigHead != null) rigHead.localRotation = headJitter * Quaternion.Euler(0f, 0f, headTilt);
                    if (jaw != null) jaw.localRotation = Quaternion.Euler(Mathf.Lerp(4f, jawOpenDegrees, Mathf.Clamp01((t - 0.06f) / 0.14f)) + Random.Range(-4f, 4f), 0f, 0f);
                    if (look != null) look.SetFovScale(Mathf.Lerp(1f, 0.74f, lunge));

                    // Estrobo: cuadros negros intermitentes, tinte rojo y estática.
                    bool strobe = t > 0.25f && Mathf.Repeat(t * 13f, 1f) < 0.22f;
                    black.color = new Color(0f, 0f, 0f, strobe ? Random.Range(0.35f, 0.75f) : 0f);
                    red.color = new Color(0.6f, 0f, 0f, Mathf.Lerp(0.45f, 0.12f, Mathf.Clamp01((t - 0.05f) / 0.25f)) + (strobe ? 0.12f : 0f));
                    stat.color = new Color(1f, 1f, 1f, 0.18f + Random.value * 0.14f);
                    stat.uvRect = new Rect(Random.value, Random.value, 1.6f, 0.9f);
                }
                else if (t < 1.5f)
                {
                    // Corte seco a negro y silencio visual.
                    if (rig != null && rig.gameObject.activeSelf) ResetRig();
                    if (look != null) look.SetFovScale(1f);
                    black.color = Color.black;
                    red.color = new Color(0f, 0f, 0f, 0f);
                    stat.color = new Color(1f, 1f, 1f, 0f);
                }
                else
                {
                    // Se funde y deja ver la pantalla de captura de siempre.
                    black.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01((t - 1.5f) / 0.45f));
                }
                yield return null;
            }

            Cleanup();
        }

        void StopGenericCaptureSound()
        {
            // El grito ya incluye el golpe de la captura: se corta el efecto genérico para que no se sumen y saturen.
            var lib = AudioService.Lib;
            if (lib == null || lib.capture == null || lib.capture.Length == 0) return;
            foreach (var src in FindObjectsByType<AudioSource>())
                if (src.isPlaying && System.Array.IndexOf(lib.capture, src.clip) >= 0) src.Stop();
        }

        void ResetRig()
        {
            if (rig == null) return;
            rig.gameObject.SetActive(false);
            rig.SetParent(rigHome, false);
        }

        void Cleanup()
        {
            if (look != null) look.SetFovScale(1f);
            ResetRig();
            if (bodyVisual != null && IsPlaying) bodyVisual.SetActive(true);
            if (overlay != null) Destroy(overlay);
            overlay = null;
            IsPlaying = false;
        }
    }
}
