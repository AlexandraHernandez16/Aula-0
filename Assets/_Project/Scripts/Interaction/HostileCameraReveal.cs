using System.Collections.Generic;
using UnityEngine;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// La cámara de mano revela al profesor hostil (Fase 6 del plan de balanceo, §1.5). Con la cámara encendida y el hostil
    /// dentro del alcance, su cuerpo se tiñe de un rojo pulsante, una luz roja tenue lo acompaña y un halo rojo con parpadeo
    /// estilo VHS se ve a través de las paredes (shader <c>Aula0/CameraAura</c>, el mismo de los objetos que brillan con la
    /// cámara). Sin icono, marcador ni cambio en el HUD: la pista solo existe dentro del lente.
    /// Lo añade <c>TeacherAddonBootstrap</c> a todo objeto con <c>TeacherAI</c> (también al guardia del Nivel 7 y al
    /// Profesor Principal); los inofensivos nunca lo llevan. El alcance depende de la dificultad de la partida.
    /// </summary>
    public class HostileCameraReveal : MonoBehaviour
    {
        public static readonly List<HostileCameraReveal> All = new List<HostileCameraReveal>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            All.Clear();
            radial = null;
            auraMaterial = null;
            shaderMissingWarned = false;
        }

        [Header("Alcance de la cámara para ver al hostil (m), según la dificultad")]
        [SerializeField] float rangeEasy = 25f;
        [SerializeField] float rangeMedium = 15f;
        [SerializeField] float rangeHard = 8f;
        [Tooltip("Metros antes del límite del alcance en los que el efecto se desvanece.")]
        [SerializeField] float edgeFade = 2f;

        [Header("Aspecto")]
        [SerializeField] Color tintColor = new Color(0.95f, 0.08f, 0.06f, 1f);
        [Tooltip("Cuánto se tiñe el cuerpo de rojo en el pico del pulso (0..1).")]
        [SerializeField, Range(0f, 1f)] float tintAmount = 0.7f;
        [SerializeField] Color auraColor = new Color(1f, 0.12f, 0.08f, 1f);
        [SerializeField] float auraScale = 1.15f;
        [SerializeField] float lightIntensity = 1.6f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        static Texture2D radial;
        static Material auraMaterial;
        static bool shaderMissingWarned;

        readonly List<Renderer> bodies = new List<Renderer>();
        readonly List<Color> baseColors = new List<Color>();
        MaterialPropertyBlock block;
        Renderer aura;
        Transform auraTransform;
        Light glowLight;
        Vector3 localCenter;
        float height = 2f;
        float level, glitchTimer, glitchAlpha = 1f, glitchShift, seed;
        bool tintApplied;

        /// <summary>El efecto se ve ahora mismo (para pruebas).</summary>
        public bool IsRevealed => level > 0.05f;

        /// <summary>Alcance actual según la dificultad de la partida.</summary>
        public float CurrentRange
        {
            get
            {
                switch (SaveSystem.CurrentDifficulty)
                {
                    case Difficulty.Easy: return rangeEasy;
                    case Difficulty.Medium: return rangeMedium;
                    default: return rangeHard;
                }
            }
        }

        void OnEnable() => All.Add(this);

        void OnDisable()
        {
            All.Remove(this);
            level = 0f;
            ApplyTint(0f);
            if (aura != null) aura.enabled = false;
            if (glowLight != null) glowLight.enabled = false;
        }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            seed = Random.value * 50f;

            // Cuerpo: solo renderers con material Lit que tenga color base (no la linterna, el haz ni el LED del guardia).
            var bounds = new Bounds(transform.position + Vector3.up, Vector3.zero);
            bool any = false;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty(BaseColor) || m.shader == null || !m.shader.name.Contains("Lit")) continue;
                bodies.Add(r);
                baseColors.Add(m.GetColor(BaseColor));
                if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
            }
            localCenter = transform.InverseTransformPoint(bounds.center);
            height = Mathf.Max(1.2f, bounds.size.y);

            BuildAura();

            var lightGo = new GameObject("CameraRevealLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = localCenter + Vector3.forward * 0.4f;
            glowLight = lightGo.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = tintColor;
            glowLight.range = height * 1.3f;
            glowLight.intensity = 0f;
            glowLight.shadows = LightShadows.None;
            glowLight.enabled = false;
        }

        void BuildAura()
        {
            if (auraMaterial == null)
            {
                var shader = Shader.Find("Aula0/CameraAura");
                if (shader == null)
                {
                    if (!shaderMissingWarned) Debug.LogWarning("[HostileCameraReveal] No se encontró el shader Aula0/CameraAura en la build: el hostil se revela sin halo.");
                    shaderMissingWarned = true;
                    return;
                }
                auraMaterial = new Material(shader) { name = "M_HostileCameraAura (runtime)" };
                auraMaterial.SetTexture(MainTex, RadialTexture());
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "HostileCameraAura";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localCenter;
            auraTransform = go.transform;
            aura = go.GetComponent<MeshRenderer>();
            aura.sharedMaterial = auraMaterial;
            aura.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            aura.receiveShadows = false;
            aura.enabled = false;
        }

        /// <summary>Degradado radial (alfa) para el halo; se genera una vez en tiempo de ejecución.</summary>
        static Texture2D RadialTexture()
        {
            if (radial != null) return radial;
            const int size = 64;
            radial = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "HostileAuraRadial (runtime)", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    // Óvalo vertical: el halo envuelve una silueta alta, no una esfera.
                    float d = Mathf.Sqrt(dx * dx * 1.0f + dy * dy * 0.55f);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
                }
            radial.SetPixels32(px);
            radial.Apply(false, true);
            return radial;
        }

        void Update()
        {
            var cam = HandCamera.Instance;
            var player = PlayerRoot.Instance;
            var view = player != null && player.Look != null ? player.Look.Camera : null;
            bool on = cam != null && cam.IsOn && view != null && !GameState.Captured;

            float target = 0f;
            float distance = 0f;
            if (on)
            {
                distance = Vector3.Distance(view.transform.position, transform.TransformPoint(localCenter));
                float range = CurrentRange;
                target = distance > range ? 0f : Mathf.Clamp01((range - distance) / Mathf.Max(0.01f, edgeFade));
            }
            level = Mathf.MoveTowards(level, target, Time.unscaledDeltaTime * 3.5f);

            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 5f + seed);
            UpdateGlitch();
            ApplyTint(level * pulse * glitchAlpha);

            if (glowLight != null)
            {
                glowLight.enabled = level > 0.01f;
                glowLight.intensity = lightIntensity * level * pulse * glitchAlpha;
            }

            if (aura == null) return;
            aura.enabled = level > 0.01f && view != null;
            if (!aura.enabled) return;

            // Halo orientado a la cámara, con saltos laterales y cortes como una cinta VHS dañada.
            Vector3 center = transform.TransformPoint(localCenter) + view.transform.right * glitchShift;
            auraTransform.position = center;
            auraTransform.rotation = Quaternion.LookRotation(center - view.transform.position, view.transform.up);
            float s = height * auraScale * (0.92f + 0.08f * pulse) * (1f + Mathf.Min(distance, 30f) * 0.015f);
            auraTransform.localScale = new Vector3(s * 0.75f / Mathf.Max(0.01f, transform.lossyScale.x), s / Mathf.Max(0.01f, transform.lossyScale.y), 1f);

            aura.GetPropertyBlock(block);
            var c = auraColor;
            c.a = level * glitchAlpha * (0.5f + 0.5f * pulse);
            block.SetColor(Tint, c);
            aura.SetPropertyBlock(block);
        }

        void UpdateGlitch()
        {
            glitchTimer -= Time.unscaledDeltaTime;
            if (glitchTimer > 0f) return;
            // La mayoría de los cuadros la imagen es estable; a ratos se corta o salta de lado.
            float roll = Random.value;
            if (roll < 0.12f) { glitchAlpha = Random.Range(0.05f, 0.3f); glitchShift = 0f; glitchTimer = Random.Range(0.03f, 0.08f); }
            else if (roll < 0.3f) { glitchAlpha = 1f; glitchShift = Random.Range(-0.12f, 0.12f) * height * 0.3f; glitchTimer = Random.Range(0.04f, 0.1f); }
            else { glitchAlpha = 1f; glitchShift = 0f; glitchTimer = Random.Range(0.12f, 0.5f); }
        }

        void ApplyTint(float amount)
        {
            if (block == null) return;
            if (amount <= 0.001f && !tintApplied) return;
            for (int i = 0; i < bodies.Count; i++)
            {
                var r = bodies[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColor, Color.Lerp(baseColors[i], tintColor, Mathf.Clamp01(amount) * tintAmount));
                r.SetPropertyBlock(block);
            }
            tintApplied = amount > 0.001f;
        }
    }
}
