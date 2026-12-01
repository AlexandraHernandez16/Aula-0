using UnityEngine;
using UnityEngine.AI;
using Aula0.Audio;
using Aula0.Core;

namespace Aula0.AI
{
    /// <summary>
    /// Animación procedural del guardia de seguridad corrompido (Nivel 7), sin clips: cojera, brazos larguísimos que cuelgan
    /// hasta las rodillas, cuello doblado hacia delante y espasmos bruscos de la cabeza. Al perseguir se encorva más y
    /// estira los brazos hacia el jugador. La linterna de la mano derecha parpadea como si se estuviera muriendo.
    /// El guardia inofensivo usa la misma silueta con valores calmados (sin espasmos, linterna estable): la diferencia
    /// es sutil pero se aprende (GDD §12, RF-26).
    /// </summary>
    public class GuardVisual : MonoBehaviour
    {
        [Header("Huesos (pivotes del modelo)")]
        [SerializeField] Transform hips;
        [SerializeField] Transform torso;
        [SerializeField] Transform neck;
        [SerializeField] Transform head;
        [SerializeField] Transform armL;
        [SerializeField] Transform armR;
        [SerializeField] Transform foreArmL;
        [SerializeField] Transform foreArmR;
        [SerializeField] Transform legL;
        [SerializeField] Transform legR;
        [SerializeField] Transform shinL;
        [SerializeField] Transform shinR;

        [Header("Estilo de movimiento")]
        [Tooltip("Grados de balanceo de los brazos al caminar.")]
        [SerializeField] float armSwingDegrees = 16f;
        [Tooltip("Grados de balanceo de las piernas al caminar.")]
        [SerializeField] float legSwingDegrees = 30f;
        [Tooltip("0 = paso parejo; 1 = cojera muy marcada de la pierna izquierda.")]
        [SerializeField, Range(0f, 1f)] float limp = 0.45f;
        [Tooltip("Umbral del ruido que dispara un espasmo de la cabeza (1 = nunca).")]
        [SerializeField, Range(0f, 1f)] float spasmThreshold = 0.7f;
        [Tooltip("Multiplicador de la amplitud de los espasmos (0 = sin espasmos).")]
        [SerializeField] float spasmAmount = 1f;
        [Tooltip("Inclinación del torso hacia adelante (grados).")]
        [SerializeField] float torsoLean = 12f;
        [Tooltip("Inclinación del cuello hacia adelante (grados): la cabeza cuelga por delante del pecho.")]
        [SerializeField] float neckTilt = 34f;
        [Tooltip("Ladeo fijo de la cabeza (grados).")]
        [SerializeField] float headRoll = 14f;
        [Tooltip("Ángulo base de los brazos (grados). Con el torso muy inclinado, un valor negativo los deja colgando casi a plomo. 0 = sin cambio; si no es 0, los brazos también compensan la inclinación extra al perseguir.")]
        [SerializeField] float armRestAngle = 0f;
        [Tooltip("Levante (X) y giro (Y) fijos de la cabeza, además del ladeo. 0 = sin cambio.")]
        [SerializeField] float headPitchBase = 0f;
        [SerializeField] float headYawBase = 0f;

        [Header("Linterna")]
        [SerializeField] Light flashlight;
        [SerializeField] Renderer flashlightLens;
        [SerializeField] Renderer flashlightBeam;
        [SerializeField] float flashlightIntensity = 5f;
        [Tooltip("Parpadeo de linterna moribunda (hostil). Desactivado = luz estable (inofensivo).")]
        [SerializeField] bool flickeringFlashlight = true;
        [SerializeField, ColorUsage(false, true)] Color lensEmission = new Color(1f, 0.86f, 0.62f) * 3f;

        [Header("Radio")]
        [SerializeField] Renderer radioLed;
        [Tooltip("Fuente 3D con atenuación lineal en el cinturón del guardia (la estática se oye de lejos).")]
        [SerializeField] AudioSource radioSource;
        [SerializeField] AudioClip[] radioBursts;
        [SerializeField] Vector2 radioIntervalSeconds = new Vector2(22f, 48f);
        [SerializeField, Range(0f, 1f)] float radioVolume = 0.35f;

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int Intensity = Shader.PropertyToID("_Intensity");

        NavMeshAgent agent;
        TeacherAI ai;
        MaterialPropertyBlock block;
        float phase, seed, radioTimer, flickerLevel = 1f, flickerHold;
        float spasmRoll, spasmYaw, spasmPitch, spasmHold;

        public float FlashlightLevel => flickerLevel;

        void Awake()
        {
            agent = GetComponentInParent<NavMeshAgent>();
            ai = GetComponentInParent<TeacherAI>();
            block = new MaterialPropertyBlock();
            seed = Random.value * 50f;
            radioTimer = Random.Range(radioIntervalSeconds.x, radioIntervalSeconds.y);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float speed = agent != null ? agent.velocity.magnitude : 0f;
            bool hunting = ai != null && (ai.State == TeacherState.Chase || ai.State == TeacherState.Capture);
            float alert = ai != null ? Mathf.Max(ai.Awareness, hunting ? 1f : 0f) : 0f;

            phase += dt * Mathf.Lerp(2.0f, 6.4f, Mathf.Clamp01(speed / 3.3f)) * (speed > 0.12f ? 1f : 0f);
            float swing = Mathf.Clamp01(speed / 1.4f);
            float s = Mathf.Sin(phase);
            float c = Mathf.Cos(phase);

            // Cojera: la pierna izquierda da un paso más corto y la cadera se hunde de ese lado.
            float leftStride = 1f - limp * 0.45f;
            float hipDrop = s < 0f ? -limp * 0.07f * Mathf.Abs(s) * swing : 0f;
            if (hips != null)
            {
                hips.localPosition = new Vector3(hips.localPosition.x, hipsBaseY + hipDrop + Mathf.Abs(c) * 0.03f * swing, hips.localPosition.z);
                hips.localRotation = Quaternion.Euler(0f, s * 7f * swing, (s < 0f ? -limp * 9f : 2f) * swing);
            }
            if (legL != null) legL.localRotation = Quaternion.Euler(-s * legSwingDegrees * swing * leftStride, 0f, 2f);
            if (legR != null) legR.localRotation = Quaternion.Euler(s * legSwingDegrees * swing, 0f, -2f);
            if (shinL != null) shinL.localRotation = Quaternion.Euler(Mathf.Max(0f, -c) * 48f * swing + 6f, 0f, 0f);
            if (shinR != null) shinR.localRotation = Quaternion.Euler(Mathf.Max(0f, c) * 48f * swing + 6f, 0f, 0f);

            // Espasmos: se mantienen unos fotogramas y saltan sin interpolar (movimiento antinatural).
            spasmHold -= dt;
            if (spasmHold <= 0f)
            {
                bool spasm = spasmAmount > 0f && Mathf.PerlinNoise(Time.time * 1.9f, seed) > spasmThreshold - alert * 0.12f;
                spasmRoll = spasm ? Random.Range(-48f, 48f) * spasmAmount : 0f;
                spasmYaw = spasm ? Random.Range(-35f, 35f) * spasmAmount : 0f;
                spasmPitch = spasm ? Random.Range(-10f, 22f) * spasmAmount : 0f;
                spasmHold = spasm ? Random.Range(0.06f, 0.32f) : Random.Range(0.12f, 0.4f);
            }

            float lean = torsoLean + (hunting ? 16f : 0f) + alert * 6f;
            if (torso != null) torso.localRotation = Quaternion.Euler(lean, Mathf.Sin(phase * 0.5f) * 6f * swing + spasmYaw * 0.2f, -4f + spasmRoll * 0.08f);
            if (neck != null) neck.localRotation = Quaternion.Euler(neckTilt - (hunting ? 14f : 0f) + spasmPitch, spasmYaw * 0.4f, Mathf.Sin(Time.time * 0.5f + seed) * 6f);
            if (head != null) head.localRotation = Quaternion.Euler(spasmPitch * 0.5f + headPitchBase, spasmYaw + headYawBase, headRoll + spasmRoll);

            // Brazos: cuelgan casi rectos y se balancean poco; al perseguir se levantan hacia delante como si fueran a agarrar.
            float reach = hunting ? 1f : 0f;
            float armL0 = -s * armSwingDegrees * swing + Mathf.Sin(Time.time * 0.7f + seed) * 3f;
            float armR0 = s * armSwingDegrees * swing * 0.6f;
            float rest = armRestAngle != 0f ? armRestAngle - (lean - torsoLean) : 0f;
            if (armL != null) armL.localRotation = Quaternion.Euler(Mathf.Lerp(armL0 + 6f + rest, -62f + s * 10f + rest, reach), 0f, 5f);
            if (armR != null) armR.localRotation = Quaternion.Euler(Mathf.Lerp(armR0 - 14f + rest, -48f - s * 8f + rest, reach), 0f, -4f);
            if (foreArmL != null) foreArmL.localRotation = Quaternion.Euler(Mathf.Lerp(-8f + Mathf.Max(0f, s) * -12f, -20f, reach), 0f, 0f);
            if (foreArmR != null) foreArmR.localRotation = Quaternion.Euler(Mathf.Lerp(-32f, -24f, reach), 0f, 0f);

            UpdateFlashlight(dt, alert);
            UpdateRadio(dt);
        }

        float hipsBaseY;
        bool hipsCached;

        void Start()
        {
            if (hips != null && !hipsCached) { hipsBaseY = hips.localPosition.y; hipsCached = true; }
        }

        void UpdateFlashlight(float dt, float alert)
        {
            if (flickeringFlashlight)
            {
                flickerHold -= dt;
                if (flickerHold <= 0f)
                {
                    // Linterna moribunda: casi siempre encendida, con bajones y apagones cortos; más inestable cuando está alerta.
                    float roll = Random.value;
                    float dropChance = 0.07f + alert * 0.18f;
                    if (roll < dropChance) { flickerLevel = Random.Range(0f, 0.12f); flickerHold = Random.Range(0.03f, 0.14f); }
                    else if (roll < dropChance * 2.2f) { flickerLevel = Random.Range(0.35f, 0.7f); flickerHold = Random.Range(0.05f, 0.2f); }
                    else { flickerLevel = 0.88f + Random.value * 0.12f; flickerHold = Random.Range(0.25f, 1.6f); }
                }
            }
            else flickerLevel = 0.95f + 0.05f * Mathf.PerlinNoise(Time.time * 3f, seed);

            if (flashlight != null) flashlight.intensity = flashlightIntensity * flickerLevel;
            if (flashlightLens != null)
            {
                flashlightLens.GetPropertyBlock(block);
                block.SetColor(EmissionColor, lensEmission * flickerLevel);
                flashlightLens.SetPropertyBlock(block);
            }
            if (flashlightBeam != null)
            {
                flashlightBeam.GetPropertyBlock(block);
                block.SetFloat(Intensity, flickerLevel);
                flashlightBeam.SetPropertyBlock(block);
            }
        }

        void UpdateRadio(float dt)
        {
            if (radioLed != null)
            {
                bool on = Mathf.Repeat(Time.time + seed, 2.4f) < 0.12f;
                radioLed.GetPropertyBlock(block);
                block.SetColor(EmissionColor, on ? new Color(2.2f, 0.12f, 0.08f) : Color.black);
                radioLed.SetPropertyBlock(block);
            }

            if (radioBursts == null || radioBursts.Length == 0) return;
            radioTimer -= dt;
            if (radioTimer > 0f) return;
            radioTimer = Random.Range(radioIntervalSeconds.x, radioIntervalSeconds.y);
            PlayRadio(radioBursts[Random.Range(0, radioBursts.Length)], radioVolume);
        }

        /// <summary>Estática de la radio del cinturón (también la usa <see cref="GuardRadioSweep"/>).</summary>
        public void PlayRadio(AudioClip clip, float volume)
        {
            if (clip == null) return;
            if (radioSource != null) radioSource.PlayOneShot(clip, volume * GameSettings.SfxVolume);
            else AudioService.PlaySfx(new[] { clip }, transform.position + Vector3.up * 1.2f, volume, 30f, 0.05f);
        }
    }
}
