using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.UI
{
    /// <summary>
    /// Susto de captura de los profesores hostiles (Fase 6 del plan de balanceo, §1.6). Es solo la presentación: escucha
    /// <see cref="GameEvents.PlayerCaptured"/> y, si quien atrapó al jugador es este profesor, durante ~1.9 s su cara embiste
    /// la cámara con estrobo rojo, estática y un grito sintético; después se funde y deja ver la pantalla de captura de
    /// siempre. El reinicio y el checkpoint no se tocan (<c>EndScreens</c> prepara su pantalla debajo).
    ///
    /// Misma secuencia que <see cref="GuardScreamer"/> (el guardia del Nivel 7 conserva el suyo). La cara de primer plano y el
    /// grito se generan en tiempo de ejecución, sin assets: primitivas con los materiales del propio profesor (piel, ojos,
    /// lentes, dientes…) y un grito sintetizado. Si el objeto se llama <c>ProfesorPrincipal</c> usa la variante grande con
    /// grito grave. Con <see cref="GameSettings.ReduceFlashing"/> el estrobo se cambia por un tinte rojo fijo.
    /// Lo añade <c>TeacherAddonBootstrap</c> a todo hostil sin <see cref="GuardScreamer"/>; los inofensivos nunca lo llevan.
    /// </summary>
    public class CaptureScreamer : MonoBehaviour
    {
        public const string BossName = "ProfesorPrincipal";

        [SerializeField] TeacherAI ai;
        [SerializeField, Range(0f, 1f)] float screamVolume = 0.95f;
        [SerializeField] float jawOpenDegrees = 55f;
        [Tooltip("Ladeo fijo de la cabeza (grados, eje Z), como el modelo de la criatura.")]
        [SerializeField] float headTilt = 25f;

        /// <summary>Veces que se ha mostrado el susto en esta sesión (para la prueba).</summary>
        public static int PlayCount { get; private set; }
        /// <summary>Cuadros de estrobo de la última vez (0 con «Reducir parpadeos»), para la prueba.</summary>
        public static int LastRunStrobeFrames { get; private set; }
        /// <summary>La última vez se usó la variante grande del Profesor Principal.</summary>
        public static bool LastRunWasBoss { get; private set; }

        static AudioClip screamNormal, screamGrave;
        static Texture2D staticTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            PlayCount = 0;
            LastRunStrobeFrames = 0;
            LastRunWasBoss = false;
            screamNormal = null;
            screamGrave = null;
            staticTexture = null;
        }

        public bool IsPlaying { get; private set; }

        Transform rig, rigHead, jaw;
        GameObject overlay;
        PlayerLook look;
        readonly List<Renderer> hiddenBody = new List<Renderer>();

        void OnEnable() => GameEvents.PlayerCaptured += OnCaptured;

        void OnDisable()
        {
            GameEvents.PlayerCaptured -= OnCaptured;
            Cleanup();
        }

        void Awake()
        {
            if (ai == null) ai = GetComponent<TeacherAI>();
        }

        void OnCaptured()
        {
            if (ai == null || ai.State != TeacherState.Capture || IsPlaying || GetComponent<GuardScreamer>() != null) return;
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
            bool boss = name == BossName;
            bool reduce = GameSettings.ReduceFlashing;
            LastRunWasBoss = boss;
            LastRunStrobeFrames = 0;
            StopGenericCaptureSound();

            if (rig == null) BuildRig();
            rig.localScale = Vector3.one * (boss ? 1.25f : 1f);
            float near = boss ? 0.62f : 0.5f, start = boss ? 1.6f : 1.35f, punch = boss ? 0.4f : 0.32f;

            // Capa de pantalla por encima de toda la interfaz (la pantalla de captura se prepara debajo).
            var canvas = UiFactory.CreateCanvas("CaptureScreamer", null, 900);
            overlay = canvas.gameObject;
            var red = UiFactory.Box(canvas.transform, "Rojo", new Color(0.55f, 0f, 0f, 0f));
            UiFactory.Fill(red.rectTransform);
            red.raycastTarget = false;
            var stat = new GameObject("Estatica", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            stat.transform.SetParent(canvas.transform, false);
            UiFactory.Fill(stat.rectTransform);
            stat.texture = StaticTexture();
            stat.color = new Color(1f, 1f, 1f, 0f);
            stat.raycastTarget = false;
            var black = UiFactory.Box(canvas.transform, "Negro", Color.black);
            UiFactory.Fill(black.rectTransform);
            black.raycastTarget = false;

            var src = overlay.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.playOnAwake = false;
            src.clip = boss ? GraveScream() : NormalScream();
            src.volume = screamVolume * GameSettings.SfxVolume;
            src.ignoreListenerPause = true;
            src.Play();

            rig.SetParent(cam.transform, false);
            rig.localRotation = Quaternion.Euler(0f, 180f, 0f);
            rig.localPosition = new Vector3(0f, -0.08f, start);

            float t = 0f, snap = 0f, statSnap = 0f;
            Quaternion headJitter = Quaternion.identity;
            Vector3 posJitter = Vector3.zero;
            bool bodyHidden = false;
            while (t < 1.95f)
            {
                t += Time.unscaledDeltaTime;
                snap -= Time.unscaledDeltaTime;
                statSnap -= Time.unscaledDeltaTime;
                if (snap <= 0f)
                {
                    // Sacudidas a saltos (sin interpolar): movimiento brusco y antinatural.
                    snap = Random.Range(0.025f, 0.07f);
                    float k = t < 1.05f ? 1f : 0.4f;
                    headJitter = Quaternion.Euler(Random.Range(-9f, 9f) * k, Random.Range(-12f, 12f) * k, Random.Range(-14f, 14f) * k);
                    posJitter = new Vector3(Random.Range(-0.03f, 0.03f), Random.Range(-0.025f, 0.025f), Random.Range(-0.02f, 0.02f)) * k;
                }

                if (t < 0.05f)
                {
                    black.color = Color.black; // corte a negro de un instante antes de la embestida
                }
                else if (t < 1.08f)
                {
                    if (!bodyHidden) { HideBody(); bodyHidden = true; }
                    if (!rig.gameObject.activeSelf) rig.gameObject.SetActive(true);

                    // Embestida: de lejos a centímetros en 0.18 s, se queda encima y al final da un segundo golpe.
                    float lunge = Mathf.Clamp01((t - 0.05f) / 0.18f);
                    lunge = 1f - Mathf.Pow(1f - lunge, 3f);
                    float z = Mathf.Lerp(start, near, lunge);
                    if (t > 0.9f) z = Mathf.Lerp(near, punch, Mathf.Clamp01((t - 0.9f) / 0.08f));
                    rig.localPosition = new Vector3(0f, -0.08f, z) + posJitter;
                    rigHead.localRotation = headJitter * Quaternion.Euler(0f, 0f, headTilt);
                    jaw.localRotation = Quaternion.Euler(Mathf.Lerp(4f, jawOpenDegrees, Mathf.Clamp01((t - 0.06f) / 0.14f)) + Random.Range(-4f, 4f), 0f, 0f);
                    if (look != null) look.SetFovScale(Mathf.Lerp(1f, 0.74f, lunge));

                    if (reduce)
                    {
                        // Sin destellos: tinte rojo fijo y estática que cambia despacio.
                        black.color = new Color(0f, 0f, 0f, 0f);
                        red.color = new Color(0.6f, 0f, 0f, 0.32f);
                        if (statSnap <= 0f) { statSnap = 0.2f; stat.uvRect = new Rect(Random.value, Random.value, 1.6f, 0.9f); }
                        stat.color = new Color(1f, 1f, 1f, 0.16f);
                    }
                    else
                    {
                        // Estrobo: cuadros negros intermitentes, tinte rojo y estática.
                        bool strobe = t > 0.25f && Mathf.Repeat(t * 13f, 1f) < 0.22f;
                        if (strobe) LastRunStrobeFrames++;
                        black.color = new Color(0f, 0f, 0f, strobe ? Random.Range(0.35f, 0.75f) : 0f);
                        red.color = new Color(0.6f, 0f, 0f, Mathf.Lerp(0.45f, 0.12f, Mathf.Clamp01((t - 0.05f) / 0.25f)) + (strobe ? 0.12f : 0f));
                        stat.color = new Color(1f, 1f, 1f, 0.18f + Random.value * 0.14f);
                        stat.uvRect = new Rect(Random.value, Random.value, 1.6f, 0.9f);
                    }
                }
                else if (t < 1.5f)
                {
                    // Corte seco a negro.
                    if (rig.gameObject.activeSelf) ResetRig();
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

        void HideBody()
        {
            hiddenBody.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (rig != null && r.transform.IsChildOf(rig)) continue;
                if (!r.enabled) continue;
                r.enabled = false;
                hiddenBody.Add(r);
            }
        }

        void ShowBody()
        {
            foreach (var r in hiddenBody) if (r != null) r.enabled = true;
            hiddenBody.Clear();
        }

        void StopGenericCaptureSound()
        {
            // El grito ya incluye el golpe de la captura: se corta el efecto genérico para que no se sumen y saturen.
            var lib = AudioService.Lib;
            if (lib == null || lib.capture == null || lib.capture.Length == 0) return;
            foreach (var s in FindObjectsByType<AudioSource>())
                if (s.isPlaying && System.Array.IndexOf(lib.capture, s.clip) >= 0) s.Stop();
        }

        void ResetRig()
        {
            if (rig == null) return;
            rig.gameObject.SetActive(false);
            rig.SetParent(transform, false);
        }

        void Cleanup()
        {
            if (look != null) look.SetFovScale(1f);
            ResetRig();
            ShowBody();
            if (overlay != null) Destroy(overlay);
            overlay = null;
            IsPlaying = false;
        }

        // ---------- Cara de primer plano (primitivas) ----------

        Dictionary<string, Material> mats;
        Shader litShader;

        /// <summary>Material del propio profesor cuyo nombre termina en <paramref name="suffix"/> (p. ej. «_Skin»); si no hay, uno liso.</summary>
        Material Mat(string suffix, Color fallback, bool glow = false)
        {
            if (mats == null)
            {
                mats = new Dictionary<string, Material>();
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        if (litShader == null && m.shader != null && m.shader.name.Contains("Lit")) litShader = m.shader;
                        mats[m.name.Replace(" (Instance)", "")] = m;
                    }
            }
            foreach (var kv in mats) if (kv.Key.EndsWith(suffix)) return kv.Value;
            string key = "__fallback" + suffix;
            if (mats.TryGetValue(key, out var made)) return made;

            var shader = glow ? Shader.Find("Universal Render Pipeline/Unlit") : null;
            if (shader == null) shader = litShader != null ? litShader : Shader.Find("Universal Render Pipeline/Lit");
            made = new Material(shader) { name = "M_CaptureScreamer" + suffix + " (runtime)" };
            if (made.HasProperty("_BaseColor")) made.SetColor("_BaseColor", fallback);
            made.color = fallback;
            mats[key] = made;
            return made;
        }

        static Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static void Part(Transform parent, PrimitiveType type, string name, Material mat, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        /// <summary>
        /// Cara del profesor hostil en primer plano (PRD/plan §6.2): cráneo ovalado y alargado de piel gris verdosa, cuencas
        /// hundidas con ojos blancos brillantes sin pupila, lentes de dos aros torcidos, boca desgarrada con dientes irregulares
        /// (la mandíbula se abre de golpe), mechones finos, cuello de camisa con corbata y dos manos de dedos larguísimos en garra.
        /// La cara mira a +Z (durante el susto el rig se gira 180° frente a la cámara).
        /// </summary>
        void BuildRig()
        {
            Material skin = Mat("_Skin", new Color(0.604f, 0.584f, 0.518f));
            Material shirt = Mat("_Shirt", new Color(0.710f, 0.682f, 0.612f));
            Material dark = Mat("_Dark", new Color(0.071f, 0.063f, 0.063f));
            Material socket = Mat("_Socket", new Color(0.015f, 0.015f, 0.015f));
            Material eye = Mat("_Eye", Color.white, true);
            Material glasses = Mat("_Glasses", new Color(0.02f, 0.02f, 0.02f));
            Material mouth = Mat("_Mouth", new Color(0.05f, 0.01f, 0.01f));
            Material gums = Mat("_Gums", new Color(0.09f, 0.02f, 0.02f));
            Material teeth = Mat("_Teeth", new Color(0.62f, 0.57f, 0.42f));
            Material hair = Mat("_Hair", new Color(0.071f, 0.063f, 0.063f));
            Material tie = Mat("_Tie", new Color(0.071f, 0.063f, 0.063f));

            rig = new GameObject("CaptureScreamerRig").transform;
            rig.SetParent(transform, false);
            rig.localPosition = new Vector3(0f, 1.8f, 0f);

            rigHead = Pivot(rig, "Head", Vector3.zero);
            // Cráneo ovalado y alargado (0.22 × 0.30 × 0.24 del modelo, un poco exagerado para el primer plano).
            Part(rigHead, PrimitiveType.Sphere, "RigSkull", skin, new Vector3(0f, 0.04f, 0f), new Vector3(0.27f, 0.42f, 0.3f));
            // Mejillas hundidas.
            Part(rigHead, PrimitiveType.Cube, "RigCheekL", socket, new Vector3(-0.1f, -0.02f, 0.11f), new Vector3(0.03f, 0.08f, 0.01f), new Vector3(0f, -28f, 0f));
            Part(rigHead, PrimitiveType.Cube, "RigCheekR", socket, new Vector3(0.1f, -0.02f, 0.11f), new Vector3(0.03f, 0.08f, 0.01f), new Vector3(0f, 28f, 0f));
            // Cuencas hundidas, desparejas, con ojos completamente blancos y brillantes (sin pupila).
            Part(rigHead, PrimitiveType.Sphere, "RigSocketL", socket, new Vector3(-0.062f, 0.095f, 0.115f), new Vector3(0.085f, 0.075f, 0.05f));
            Part(rigHead, PrimitiveType.Sphere, "RigSocketR", socket, new Vector3(0.064f, 0.085f, 0.115f), new Vector3(0.075f, 0.068f, 0.05f));
            Part(rigHead, PrimitiveType.Sphere, "RigEyeL", eye, new Vector3(-0.062f, 0.095f, 0.142f), new Vector3(0.036f, 0.032f, 0.02f));
            Part(rigHead, PrimitiveType.Sphere, "RigEyeR", eye, new Vector3(0.064f, 0.085f, 0.142f), new Vector3(0.032f, 0.029f, 0.02f));

            // Lentes de dos aros finos y un puente, torcidos sobre la cara.
            var glassesPivot = Pivot(rigHead, "RigGlasses", new Vector3(0f, 0.09f, 0.158f));
            glassesPivot.localRotation = Quaternion.Euler(0f, 0f, 9f);
            foreach (float cx in new[] { -0.064f, 0.064f })
                for (int g = 0; g < 10; g++)
                {
                    float ang = g / 10f * Mathf.PI * 2f;
                    var c = new Vector3(cx + Mathf.Cos(ang) * 0.05f, Mathf.Sin(ang) * 0.05f, 0f);
                    Part(glassesPivot, PrimitiveType.Cube, "RigRim", glasses, c, new Vector3(0.033f, 0.0045f, 0.0045f), new Vector3(0f, 0f, ang * Mathf.Rad2Deg + 90f));
                }
            Part(glassesPivot, PrimitiveType.Cube, "RigBridge", glasses, new Vector3(0f, 0.01f, 0f), new Vector3(0.03f, 0.0045f, 0.0045f));

            // Boca desgarrada: las comisuras se abren hacia las mejillas.
            Part(rigHead, PrimitiveType.Cube, "RigMouth", mouth, new Vector3(0f, -0.08f, 0.118f), new Vector3(0.22f, 0.085f, 0.05f));
            Part(rigHead, PrimitiveType.Cube, "RigMouthCornerL", mouth, new Vector3(-0.105f, -0.055f, 0.1f), new Vector3(0.06f, 0.02f, 0.04f), new Vector3(0f, -20f, -18f));
            Part(rigHead, PrimitiveType.Cube, "RigMouthCornerR", mouth, new Vector3(0.105f, -0.05f, 0.1f), new Vector3(0.06f, 0.02f, 0.04f), new Vector3(0f, 20f, 22f));
            for (int i = 0; i < 11; i++)
            {
                // Dientes de arriba: irregulares, unos más largos que otros.
                float x = -0.09f + i * 0.018f;
                float len = 0.03f + (i % 3) * 0.012f + (i == 2 || i == 8 ? 0.018f : 0f);
                Part(rigHead, PrimitiveType.Cube, "RigToothTop", teeth, new Vector3(x, -0.045f - len * 0.5f, 0.142f), new Vector3(0.012f, len, 0.012f), new Vector3(0f, 0f, (i - 5) * 3f));
            }
            // Mechones finos que cuelgan.
            for (int i = 0; i < 12; i++)
            {
                float a = (i / 11f - 0.5f) * 2.4f;
                var p = new Vector3(Mathf.Sin(a) * 0.12f, 0.2f - Mathf.Abs(Mathf.Sin(a)) * 0.05f, Mathf.Cos(a) * 0.04f - 0.02f);
                Part(rigHead, PrimitiveType.Cube, "RigHair", hair, p, new Vector3(0.008f, 0.16f + (i % 3) * 0.04f, 0.008f), new Vector3(Random.Range(-15f, 15f), 0f, a * 25f + Random.Range(-10f, 10f)));
            }

            jaw = Pivot(rigHead, "Jaw", new Vector3(0f, -0.08f, 0.04f));
            Part(jaw, PrimitiveType.Cube, "RigJaw", skin, new Vector3(0f, -0.07f, 0.02f), new Vector3(0.19f, 0.06f, 0.15f));
            Part(jaw, PrimitiveType.Cube, "RigMouthLow", mouth, new Vector3(0f, -0.03f, 0.08f), new Vector3(0.2f, 0.05f, 0.05f));
            Part(jaw, PrimitiveType.Cube, "RigGums", gums, new Vector3(0f, -0.045f, 0.088f), new Vector3(0.18f, 0.018f, 0.02f));
            for (int i = 0; i < 10; i++)
            {
                float x = -0.08f + i * 0.018f;
                float len = 0.025f + ((i + 1) % 3) * 0.011f;
                Part(jaw, PrimitiveType.Cube, "RigToothLow", teeth, new Vector3(x, -0.04f + len * 0.5f, 0.105f), new Vector3(0.012f, len, 0.012f), new Vector3(0f, 0f, (i - 4.5f) * -3f));
            }

            // Cuello largo, cuello de camisa y corbata pegada al pecho.
            Part(rig, PrimitiveType.Cylinder, "RigNeck", skin, new Vector3(0f, -0.28f, -0.03f), new Vector3(0.1f, 0.1f, 0.1f));
            Part(rig, PrimitiveType.Cube, "RigCollar", shirt, new Vector3(0f, -0.48f, -0.08f), new Vector3(0.72f, 0.22f, 0.26f));
            Part(rig, PrimitiveType.Cube, "RigTie", tie != null ? tie : dark, new Vector3(0f, -0.5f, 0.055f), new Vector3(0.07f, 0.3f, 0.02f));

            // Dos manos de dedos larguísimos y delgados, abiertas como garra, que entran por los lados.
            foreach (float side in new[] { -1f, 1f })
            {
                var hand = Pivot(rig, side < 0 ? "RigHandL" : "RigHandR", new Vector3(side * 0.27f, -0.2f, 0.12f));
                hand.localRotation = Quaternion.Euler(-12f, -side * 22f, side * 15f);
                Part(hand, PrimitiveType.Cube, "RigPalm", skin, Vector3.zero, new Vector3(0.1f, 0.12f, 0.035f));
                for (int f = 0; f < 4; f++)
                {
                    float fx = -0.04f + f * 0.027f;
                    float len = 0.28f + (f == 1 || f == 2 ? 0.06f : 0f);
                    var finger = Pivot(hand, "RigFinger", new Vector3(fx, 0.05f + f % 2 * 0.01f, 0.01f));
                    finger.localRotation = Quaternion.Euler(-14f + f * 5f, (f - 1.5f) * -9f, 0f);
                    // Tres falanges en garra: cada una se dobla un poco más hacia la cámara.
                    var joint = finger;
                    float[] seg = { len * 0.45f, len * 0.35f, len * 0.2f };
                    for (int s = 0; s < 3; s++)
                    {
                        Part(joint, PrimitiveType.Cube, "RigPhalanx", skin, new Vector3(0f, 0f, seg[s] * 0.5f), new Vector3(0.012f - s * 0.002f, 0.012f - s * 0.002f, seg[s]));
                        joint = Pivot(joint, "RigKnuckle", new Vector3(0f, 0f, seg[s]));
                        joint.localRotation = Quaternion.Euler(22f, 0f, 0f);
                    }
                }
            }

            // Luz fría desde abajo y contraluz rojo (las mismas del susto del guardia).
            var under = new GameObject("RigLightUnder");
            under.transform.SetParent(rig, false);
            under.transform.localPosition = new Vector3(0f, -0.32f, 0.42f);
            var lu = under.AddComponent<Light>();
            lu.type = LightType.Point; lu.color = new Color(0.72f, 0.82f, 1f); lu.intensity = 0.55f; lu.range = 1.2f; lu.shadows = LightShadows.None;
            var rim = new GameObject("RigLightRim");
            rim.transform.SetParent(rig, false);
            rim.transform.localPosition = new Vector3(0.25f, 0.3f, -0.25f);
            var lr = rim.AddComponent<Light>();
            lr.type = LightType.Point; lr.color = new Color(1f, 0.15f, 0.1f); lr.intensity = 0.8f; lr.range = 1.2f; lr.shadows = LightShadows.None;

            foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = gameObject.layer;
            rig.gameObject.SetActive(false);
        }

        // ---------- Grito y estática sintéticos ----------

        static AudioClip NormalScream() => screamNormal != null ? screamNormal : (screamNormal = Synthesize("CaptureScream (runtime)", 560f, 380f, 0.35f));
        static AudioClip GraveScream() => screamGrave != null ? screamGrave : (screamGrave = Synthesize("CaptureScreamGrave (runtime)", 230f, 140f, 0.45f));

        /// <summary>
        /// Grito sintético de ~1.7 s: tres sierras desafinadas que caen de tono con vibrato irregular, ruido, un golpe grave
        /// al inicio y saturación. <paramref name="noise"/> controla lo áspero del grito.
        /// </summary>
        static AudioClip Synthesize(string clipName, float f0, float f1, float noise)
        {
            const int rate = 44100;
            const float length = 1.7f;
            int n = (int)(rate * length);
            var data = new float[n];
            float p1 = 0f, p2 = 0f, p3 = 0f, thump = 0f;
            var rng = new System.Random(clipName.Length * 7919);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float glide = Mathf.Lerp(f0, f1, Mathf.SmoothStep(0f, 1f, t / length));
                float vib = 1f + 0.045f * Mathf.Sin(t * 2f * Mathf.PI * 7.3f) + 0.02f * Mathf.Sin(t * 2f * Mathf.PI * 2.1f);
                float f = glide * vib;
                p1 = Mathf.Repeat(p1 + f / rate, 1f);
                p2 = Mathf.Repeat(p2 + f * 1.009f / rate, 1f);
                p3 = Mathf.Repeat(p3 + f * 1.497f / rate, 1f);
                float saw = (p1 * 2f - 1f) + (p2 * 2f - 1f) * 0.8f + (p3 * 2f - 1f) * 0.45f;
                float hiss = ((float)rng.NextDouble() * 2f - 1f) * noise;
                thump += 2f * Mathf.PI * Mathf.Lerp(90f, 40f, Mathf.Clamp01(t / 0.25f)) / rate;
                float hit = Mathf.Sin(thump) * Mathf.Exp(-t * 9f) * 1.4f;
                float env = Mathf.Clamp01(t / 0.015f) * (t < 1.15f ? 1f : Mathf.Clamp01(1f - (t - 1.15f) / (length - 1.15f)));
                float x = (saw * 0.45f + hiss) * env + hit;
                data[i] = (float)System.Math.Tanh(x * 2.6f) * 0.85f;
            }
            var clip = AudioClip.Create(clipName, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static Texture2D StaticTexture()
        {
            if (staticTexture != null) return staticTexture;
            const int w = 256, h = 144;
            staticTexture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "CaptureStatic (runtime)", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                // Bandas horizontales más claras, como una cinta VHS dañada.
                float band = Random.value < 0.06f ? 0.35f : 0f;
                for (int x = 0; x < w; x++)
                {
                    // Nieve dispersa: la mayoría de los puntos son transparentes para que la cara se vea a través.
                    float n = Mathf.Clamp01(Mathf.Pow(Random.value, 3f) + band);
                    byte v = (byte)(n * 255f);
                    px[y * w + x] = new Color32(v, v, v, v);
                }
            }
            staticTexture.SetPixels32(px);
            staticTexture.Apply(false, true);
            return staticTexture;
        }
    }
}
