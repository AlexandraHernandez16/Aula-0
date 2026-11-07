using UnityEngine;
using Aula0.Core;

namespace Aula0.Player
{
    /// <summary>
    /// Cámara en primera persona: giro horizontal libre, límite vertical, head-bob sutil, altura según la postura
    /// y sacudida discreta cerca de un profesor hostil. El cuerpo gira en Y, la cámara cabecea en X.
    /// </summary>
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] Transform cameraRoot;
        [SerializeField] Camera playerCamera;

        [Header("Cámara")]
        [SerializeField] float fieldOfView = 70f;
        [SerializeField] float degreesPerPixel = 0.1f;
        [Tooltip("Velocidad de giro con el stick derecho (grados por segundo a tope).")]
        [SerializeField] float stickDegreesPerSecond = 170f;
        [SerializeField] float pitchLimit = 85f;
        [SerializeField] float eyeOffsetBelowTop = 0.15f;

        [Header("Head-bob")]
        [SerializeField] float walkBobAmplitude = 0.022f;
        [SerializeField] float runBobAmplitude = 0.045f;
        [SerializeField] float bobFrequency = 7.5f;

        PlayerMotor motor;
        CharacterController controller;
        PlayerHide hide;

        float yaw, pitch, bobTime, bobAmount, eyeHeight = 1.65f;
        float? eyeHeightOverride;
        float fovScale = 1f, currentFovScale = 1f;
        bool limited;
        float limitCenter, limitRange;

        public Camera Camera => playerCamera;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            controller = GetComponent<CharacterController>();
            hide = GetComponent<PlayerHide>();
            yaw = transform.eulerAngles.y;
            if (playerCamera != null) playerCamera.fieldOfView = fieldOfView;
        }

        public void SetYaw(float degrees) { yaw = degrees; transform.rotation = Quaternion.Euler(0f, yaw, 0f); }

        /// <summary>Restringe la mirada (escondites): giro ±range alrededor de centerYaw.</summary>
        public void SetLookLimit(float centerYaw, float range) { limited = true; limitCenter = centerYaw; limitRange = range; }
        public void ClearLookLimit() => limited = false;
        public void SetEyeHeightOverride(float? height) => eyeHeightOverride = height;

        /// <summary>Multiplica el campo de visión (la cámara de mano lo estrecha un poco).</summary>
        public void SetFovScale(float scale) => fovScale = scale;

        void Update()
        {
            if (GameState.PlayerControl)
            {
                Vector2 delta = PlayerInput.Look * degreesPerPixel * GameSettings.MouseSensitivity
                                + PlayerInput.LookStick * stickDegreesPerSecond * GameSettings.MouseSensitivity * Time.deltaTime;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
                if (limited)
                {
                    float rel = Mathf.DeltaAngle(limitCenter, yaw);
                    yaw = limitCenter + Mathf.Clamp(rel, -limitRange, limitRange);
                    pitch = Mathf.Clamp(pitch, -50f, 50f);
                }
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void LateUpdate()
        {
            if (cameraRoot == null) return;

            currentFovScale = Mathf.Lerp(currentFovScale, fovScale, 1f - Mathf.Exp(-6f * Time.deltaTime));
            if (playerCamera != null) playerCamera.fieldOfView = fieldOfView * currentFovScale;

            float targetEye = eyeHeightOverride ?? (controller.height - eyeOffsetBelowTop);
            eyeHeight = Mathf.Lerp(eyeHeight, targetEye, 1f - Mathf.Exp(-12f * Time.deltaTime));

            bool moving = motor != null && motor.IsMoving && (hide == null || !hide.IsBusy);
            float targetAmp = moving ? (motor.IsRunning ? runBobAmplitude : walkBobAmplitude) : 0.003f;
            bobAmount = Mathf.Lerp(bobAmount, targetAmp, 1f - Mathf.Exp(-8f * Time.deltaTime));
            float speed = moving ? motor.Speed : 0.4f;
            bobTime += Time.deltaTime * bobFrequency * Mathf.Clamp(speed / 1.4f, 0.3f, 2.4f);

            Vector3 bob = new Vector3(Mathf.Cos(bobTime * 0.5f) * bobAmount * 0.6f, Mathf.Sin(bobTime) * bobAmount, 0f);
            Vector3 shake = GameEvents.CameraShake > 0.01f ? Random.insideUnitSphere * (0.012f * GameEvents.CameraShake) : Vector3.zero;

            cameraRoot.localPosition = new Vector3(0f, eyeHeight, 0f) + bob + shake;
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
