using UnityEngine;
using Aula0.Core;

namespace Aula0.Player
{
    /// <summary>
    /// Movimiento en primera persona sobre CharacterController: caminar, correr (con resistencia) y agacharse.
    /// Todo depende de Time.deltaTime; las velocidades se editan en el Inspector.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Velocidades (m/s)")]
        [SerializeField] float walkSpeed = 1.4f;
        [SerializeField] float runSpeed = 3.5f;
        [SerializeField] float crouchSpeed = 0.8f;
        [SerializeField] float acceleration = 14f;

        [Header("Cuerpo (m)")]
        [SerializeField] float standHeight = 1.8f;
        [SerializeField] float crouchHeight = 1.1f;
        [SerializeField] float heightChangeSpeed = 3f;

        [Header("Física")]
        [SerializeField] float gravity = -18f;

        CharacterController controller;
        PlayerStamina stamina;
        PlayerHide hide;
        Vector3 horizontal;
        float vertical;

        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsMoving { get; private set; }
        public float Speed { get; private set; }
        public CharacterController Controller => controller;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            stamina = GetComponent<PlayerStamina>();
            hide = GetComponent<PlayerHide>();
            controller.height = standHeight;
            controller.center = new Vector3(0f, standHeight * 0.5f, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool control = GameState.PlayerControl && (hide == null || !hide.IsBusy);

            Vector2 input = control ? PlayerInput.Move : Vector2.zero;

            bool wantCrouch = control && PlayerInput.CrouchHeld;
            if (!wantCrouch && IsCrouching && !CanStandUp()) wantCrouch = true;
            IsCrouching = wantCrouch;
            AdjustHeight(dt);

            bool moving = input.sqrMagnitude > 0.01f;
            bool wantRun = control && moving && PlayerInput.SprintHeld && !IsCrouching && input.y > -0.1f
                           && stamina != null && stamina.CanRun;
            if (stamina != null) stamina.Tick(wantRun, dt);
            if (stamina != null && !stamina.CanRun) PlayerInput.CancelSprint(); // sin aliento, L3 hay que volver a pulsarlo

            if (!controller.enabled) { horizontal = Vector3.zero; IsMoving = false; IsRunning = false; Speed = 0f; return; }

            float target = IsCrouching ? crouchSpeed : wantRun ? runSpeed : walkSpeed;
            Vector3 wish = (transform.right * input.x + transform.forward * input.y) * target;
            horizontal = Vector3.MoveTowards(horizontal, wish, acceleration * dt);

            if (controller.isGrounded && vertical < 0f) vertical = -2f;
            vertical += gravity * dt;

            controller.Move((horizontal + Vector3.up * vertical) * dt);

            Speed = horizontal.magnitude;
            IsMoving = Speed > 0.1f;
            IsRunning = wantRun && IsMoving;
        }

        void AdjustHeight(float dt)
        {
            if (!controller.enabled) return;
            float targetHeight = IsCrouching ? crouchHeight : standHeight;
            float h = Mathf.MoveTowards(controller.height, targetHeight, heightChangeSpeed * dt);
            controller.height = h;
            controller.center = new Vector3(0f, h * 0.5f, 0f);
        }

        bool CanStandUp()
        {
            float radius = controller.radius * 0.95f;
            Vector3 bottom = transform.position + Vector3.up * (controller.height - radius);
            return !Physics.CheckSphere(bottom + Vector3.up * (standHeight - controller.height + 0.02f), radius, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
