using System;
using UnityEngine;
using Aula0.Audio;
using Aula0.Core;

namespace Aula0.Player
{
    /// <summary>
    /// Linterna (tecla F): Spot Light con cookie, batería 0-100 %, consumo ~1 % cada 2 s,
    /// recarga lenta apagada, bloqueo con batería agotada y parpadeo con batería baja.
    /// Expone <see cref="Illuminates"/> para revelar pistas y para que la IA reaccione a la luz.
    /// </summary>
    public class Flashlight : MonoBehaviour
    {
        public static Flashlight Instance { get; private set; }

        [SerializeField] Light spot;

        [Header("Luz")]
        [SerializeField] float intensity = 9f;
        [SerializeField] float range = 14f;
        [SerializeField] float spotAngle = 58f;
        [SerializeField] float innerSpotAngle = 24f;

        [Header("Batería (%)")]
        [Tooltip("Consumo base (1 % cada 2 s en dificultad media); se multiplica por el perfil de dificultad.")]
        [SerializeField] float drainPerSecond = 0.5f;
        [SerializeField] float rechargePerSecond = 0.12f;  // muy lenta
        [SerializeField] float lowBatteryThreshold = 15f;

        [Header("Disponibilidad")]
        [Tooltip("Si es falso, la linterna debe encontrarse como objeto (id 'flashlight') antes de poder usarla.")]
        [SerializeField] bool startsUnlocked;
        [SerializeField] string itemId = "flashlight";

        public float Battery { get; private set; } = 100f;
        public bool Unlocked { get; private set; }
        public bool IsOn { get; private set; }
        public Light Spot => spot;
        /// <summary>Multiplicador de intensidad (p. ej. el apagón del Nivel 3 lo sube para compensar el oscurecimiento).</summary>
        public float IntensityMultiplier { get; set; } = 1f;

        public event Action<bool> Toggled;

        float drainMultiplier = 1f;

        void Awake()
        {
            Instance = this;
            drainMultiplier = DifficultyInfo.CurrentProfile.batteryDrainMul;
            if (spot != null)
            {
                spot.type = LightType.Spot;
                spot.intensity = intensity;
                spot.range = range;
                spot.spotAngle = spotAngle;
                spot.innerSpotAngle = innerSpotAngle;
                spot.enabled = false;
            }
        }

        void Start()
        {
            Unlocked = startsUnlocked;
            var inventory = GetComponentInParent<Aula0.Inventory.PlayerInventory>();
            if (inventory == null) return;
            if (inventory.HasItem(itemId)) Unlocked = true;
            inventory.ItemAdded += OnItemAdded;
        }

        void OnItemAdded(Aula0.Inventory.ItemDefinition item)
        {
            if (item.id != itemId || Unlocked) return;
            Unlocked = true;
            GameEvents.RaiseToast($"Ya puedes usar la linterna: presiona {PlayerInput.FlashlightLabel}");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            var inventory = GetComponentInParent<Aula0.Inventory.PlayerInventory>();
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
        }

        void Update()
        {
            if (GameState.PlayerControl && PlayerInput.FlashlightPressed) Toggle();

            float dt = Time.deltaTime;
            if (IsOn)
            {
                Battery = Mathf.Max(0f, Battery - drainPerSecond * drainMultiplier * dt);
                if (Battery <= 0f) SetOn(false, silent: false);
                else if (spot != null)
                {
                    float flicker = 1f;
                    if (Battery < lowBatteryThreshold)
                    {
                        float k = Mathf.PerlinNoise(Time.time * 18f, 3.1f);
                        flicker = k < 0.3f ? 0.15f : Mathf.Lerp(0.55f, 1f, k);
                    }
                    spot.intensity = intensity * flicker * IntensityMultiplier;
                }
            }
            else
            {
                Battery = Mathf.Min(100f, Battery + rechargePerSecond * dt);
            }
        }

        public void Toggle()
        {
            if (!Unlocked)
            {
                GameEvents.RaiseToast("Todavía no tienes una linterna. Búscala.");
                return;
            }
            if (!IsOn && Battery <= 0.01f)
            {
                GameEvents.RaiseToast("La batería está agotada");
                return;
            }
            SetOn(!IsOn, silent: false);
        }

        void SetOn(bool on, bool silent)
        {
            if (IsOn == on) return;
            IsOn = on;
            if (spot != null) spot.enabled = on;
            if (!silent && AudioService.Lib != null)
                AudioService.PlaySfx(on ? AudioService.Lib.flashlightOn : AudioService.Lib.flashlightOff, transform.position, 0.7f, 10f);
            Toggled?.Invoke(on);
        }

        /// <summary>¿El haz alcanza este punto? (rango, ángulo del cono y línea de visión).</summary>
        public bool Illuminates(Vector3 point)
        {
            if (!IsOn || spot == null) return false;
            Vector3 origin = spot.transform.position;
            Vector3 to = point - origin;
            float distance = to.magnitude;
            if (distance > spot.range) return false;
            if (Vector3.Angle(spot.transform.forward, to) > spot.spotAngle * 0.5f) return false;
            if (RaycastUtil.Linecast(origin, point, out RaycastHit hit, transform.root))
                return hit.distance >= distance - 0.45f; // tolera la superficie del propio objeto
            return true;
        }
    }
}
