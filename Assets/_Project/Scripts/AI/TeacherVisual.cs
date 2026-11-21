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
            phase += Time.deltaTime * Mathf.Lerp(2.2f, 6.5f, Mathf.Clamp01(speed / 3f)) * (speed > 0.15f ? 1f : 0f);

            float swing = Mathf.Clamp01(speed / 1.5f);
            float armSwing = Mathf.Sin(phase) * armSwingDegrees * swing;
            float legSwing = Mathf.Sin(phase) * legSwingDegrees * swing;

            // Irregularidad: tics bruscos en lugar de interpolación suave.
            float tic = Mathf.PerlinNoise(Time.time * 2.4f, seed) > ticThreshold ? ticAmount : 0f;
            float idleSway = Mathf.Sin(Time.time * 0.8f + seed) * 4f;

            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(armSwing + idleSway, 0f, 4f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-armSwing - idleSway, 0f, -4f);
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            if (torso != null) torso.localRotation = Quaternion.Euler(torsoLean, Mathf.Sin(phase * 0.5f) * 5f * swing, 3f + tic * 4f);
            if (neck != null) neck.localRotation = Quaternion.Euler(neckTilt + tic * 14f, 0f, Mathf.Sin(Time.time * 0.6f + seed) * 9f + tic * 12f);
        }
    }
}
