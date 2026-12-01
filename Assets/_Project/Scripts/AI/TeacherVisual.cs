using UnityEngine;
using UnityEngine.AI;

namespace Aula0.AI
{
    /// <summary>
    /// Animación procedural del modelo provisional: brazos largos que cuelgan y se balancean, torso ladeado
    /// y cuello con pequeños tics. Movimiento ligeramente antinatural, sin clips de animación.
    /// </summary>
    public class TeacherVisual : MonoBehaviour
    {
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;
        [SerializeField] Transform leftLeg;
        [SerializeField] Transform rightLeg;
        [SerializeField] Transform neck;
        [SerializeField] Transform torso;
        [Tooltip("Rodillas (opcional): se flexionan al dar el paso para un andar agachado.")]
        [SerializeField] Transform leftKnee;
        [SerializeField] Transform rightKnee;

        [Header("Estilo de movimiento (el profesor inofensivo usa valores más calmados)")]
        [Tooltip("Grados de balanceo de los brazos al caminar.")]
        [SerializeField] float armSwingDegrees = 22f;
        [Tooltip("Grados de balanceo de las piernas al caminar.")]
        [SerializeField] float legSwingDegrees = 28f;
        [Tooltip("Umbral del ruido que dispara un tic del cuello (1 = nunca).")]
        [SerializeField, Range(0f, 1f)] float ticThreshold = 0.72f;
        [Tooltip("Multiplicador de la amplitud de los tics del cuello y el torso (0 = sin tics).")]
        [SerializeField] float ticAmount = 1f;
        [Tooltip("Inclinación del torso hacia adelante.")]
        [SerializeField] float torsoLean = 6f;
        [Tooltip("Inclinación del cuello hacia adelante.")]
        [SerializeField] float neckTilt = 10f;
        [Tooltip("Ángulo base de los brazos (grados). Con el torso muy inclinado, un valor negativo los deja colgando casi a plomo. 0 = sin cambio.")]
        [SerializeField] float armRestAngle = 0f;
        [Tooltip("Apertura lateral de los brazos (grados): positivo = hacia el cuerpo (valor original 4), negativo = hacia afuera.")]
        [SerializeField] float armSplay = 4f;
        [Header("Andar torcido (0 = sin cambio)")]
        [Tooltip("0 = paso parejo; 1 = cojera muy marcada: la pierna izquierda da pasos más cortos.")]
        [SerializeField, Range(0f, 1f)] float limp = 0f;
        [Tooltip("Grados que el cuerpo se bambolea de lado a lado al caminar.")]
        [SerializeField] float bodyRoll = 0f;
        [Tooltip("Ladeo fijo de la cabeza (grados).")]
        [SerializeField] float headRoll = 0f;
        [Tooltip("Grados que la cabeza cuelga y se balancea al caminar.")]
        [SerializeField] float headLoll = 0f;
        [Tooltip("Flexión fija de las rodillas (grados). 0 = sin cambio.")]
        [SerializeField] float kneeBase = 0f;
        [Tooltip("Flexión extra de la rodilla de la pierna que se adelanta (grados).")]
        [SerializeField] float kneeSwing = 0f;
        [Tooltip("Velocidad de los pasos (1 = normal; menos de 1 = pasos largos y lentos).")]
        [SerializeField] float stepRate = 1f;

        NavMeshAgent agent;
        float phase, seed;

        void Awake()
        {
            agent = GetComponentInParent<NavMeshAgent>();
            seed = Random.value * 50f;
        }

        void Update()
        {
            float speed = agent != null ? agent.velocity.magnitude : 0f;
            phase += Time.deltaTime * Mathf.Lerp(2.2f, 6.5f, Mathf.Clamp01(speed / 3f)) * stepRate * (speed > 0.15f ? 1f : 0f);

            float swing = Mathf.Clamp01(speed / 1.5f);
            float armSwing = Mathf.Sin(phase) * armSwingDegrees * swing;
            float legSwing = Mathf.Sin(phase) * legSwingDegrees * swing;
            float leftStride = 1f - limp * 0.45f;

            // Irregularidad: tics bruscos en lugar de interpolación suave.
            float tic = Mathf.PerlinNoise(Time.time * 2.4f, seed) > ticThreshold ? ticAmount : 0f;
            float idleSway = Mathf.Sin(Time.time * 0.8f + seed) * 4f;

            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(armSwing + idleSway + armRestAngle, 0f, armSplay);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-armSwing - idleSway + armRestAngle, 0f, -armSplay);
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(-legSwing * leftStride, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            if (leftKnee != null) leftKnee.localRotation = Quaternion.Euler(kneeBase + Mathf.Max(0f, -Mathf.Cos(phase)) * kneeSwing * swing, 0f, 0f);
            if (rightKnee != null) rightKnee.localRotation = Quaternion.Euler(kneeBase + Mathf.Max(0f, Mathf.Cos(phase)) * kneeSwing * swing, 0f, 0f);
            if (torso != null) torso.localRotation = Quaternion.Euler(torsoLean, Mathf.Sin(phase * 0.5f) * 5f * swing, 3f + tic * 4f + Mathf.Sin(phase) * bodyRoll * swing);
            if (neck != null) neck.localRotation = Quaternion.Euler(neckTilt + tic * 14f + Mathf.Abs(Mathf.Cos(phase)) * headLoll * swing, 0f, Mathf.Sin(Time.time * 0.6f + seed) * 9f + tic * 12f + headRoll + Mathf.Sin(phase + 1f) * headLoll * swing);
        }
    }
}
