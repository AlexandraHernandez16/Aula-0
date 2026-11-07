using UnityEngine;

namespace Aula0.Player
{
    /// <summary>
    /// Ruido que emite el jugador. Los profesores hostiles lo consultan: correr se oye lejos,
    /// caminar poco, agachado casi nada y escondido nada.
    /// </summary>
    public class PlayerNoise : MonoBehaviour
    {
        [SerializeField] float runRadius = 9f;
        [SerializeField] float walkRadius = 3.5f;
        [SerializeField] float crouchRadius = 1.2f;

        /// <summary>Radio actual (m) dentro del cual un profesor puede oír al jugador.</summary>
        public float CurrentRadius { get; private set; }

        PlayerMotor motor;
        PlayerHide hide;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            hide = GetComponent<PlayerHide>();
        }

        void Update()
        {
            if (hide != null && hide.IsHidden) { CurrentRadius = 0f; return; }
            if (motor == null || !motor.IsMoving) { CurrentRadius = 0f; return; }
            CurrentRadius = motor.IsRunning ? runRadius : motor.IsCrouching ? crouchRadius : walkRadius;
        }
    }
}
