using UnityEngine;
using Aula0.Interaction;
using Aula0.Inventory;

namespace Aula0.Player
{
    /// <summary>
    /// Raíz del jugador: expone sus componentes a la IA, la UI y las interacciones sin que éstos
    /// tengan referencias a la escena. Solo hay un jugador por escena.
    /// </summary>
    public class PlayerRoot : MonoBehaviour
    {
        public static PlayerRoot Instance { get; private set; }

        public PlayerMotor Motor { get; private set; }
        public PlayerLook Look { get; private set; }
        public PlayerHide Hide { get; private set; }
        public PlayerNoise Noise { get; private set; }
        public PlayerStamina Stamina { get; private set; }
        public PlayerInventory Inventory { get; private set; }
        public PlayerInteractor Interactor { get; private set; }

        public Transform EyeTransform => Look != null && Look.Camera != null ? Look.Camera.transform : transform;

        /// <summary>Punto al que apuntan los profesores (pecho; más bajo si está agachado).</summary>
        public Vector3 TargetPoint => transform.position + Vector3.up * (Motor != null && Motor.IsCrouching ? 0.65f : 1.15f);

        void Awake()
        {
            Instance = this;
            Motor = GetComponent<PlayerMotor>();
            Look = GetComponent<PlayerLook>();
            Hide = GetComponent<PlayerHide>();
            Noise = GetComponent<PlayerNoise>();
            Stamina = GetComponent<PlayerStamina>();
            Inventory = GetComponent<PlayerInventory>();
            Interactor = GetComponent<PlayerInteractor>();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
