using System;
using UnityEngine;
using UnityEngine.Rendering;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Inventory;
using Aula0.Missions;

namespace Aula0.Player
{
    /// <summary>
    /// Cámara de mano (objeto que hay que encontrar). Una vez recogida se activa/desactiva con C / Y: aplica un filtro VHS
    /// (Volume de postprocesado + superposición de interfaz), estrecha el campo de visión y hace brillar los objetos
    /// importantes (<see cref="Aula0.Interaction.CameraRevealable"/>), incluso detrás de obstáculos.
    /// </summary>
    public class HandCamera : MonoBehaviour
    {
        public static HandCamera Instance { get; private set; }

        [SerializeField] Volume vhsVolume;
        [SerializeField] string itemId = "camera";
        [SerializeField, Range(0.6f, 1f)] float fovScale = 0.82f;
        [SerializeField] float blendSpeed = 5f;

        PlayerInventory inventory;
        PlayerLook look;
        AudioSource hiss;
        bool activated;

        public bool Unlocked { get; private set; }
        public bool IsOn { get; private set; }
        /// <summary>0..1: cuánto del filtro está aplicado (para fundidos).</summary>
        public float Weight { get; private set; }

        public event Action<bool> Toggled;

        void Awake()
        {
            Instance = this;
            inventory = GetComponent<PlayerInventory>();
            look = GetComponent<PlayerLook>();
            if (vhsVolume != null) vhsVolume.weight = 0f;
        }

        void Start()
        {
            hiss = gameObject.AddComponent<AudioSource>();
            hiss.playOnAwake = false;
            hiss.loop = true;
            hiss.spatialBlend = 0f;
            hiss.volume = 0f;
            if (AudioService.Lib != null) hiss.clip = AudioService.Lib.vhsHiss;

            if (inventory == null) return;
            if (inventory.HasItem(itemId)) Unlocked = true;
            inventory.ItemAdded += OnItemAdded;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
        }

        void OnItemAdded(ItemDefinition item)
        {
            if (item.id != itemId || Unlocked) return;
            Unlocked = true;
            GameEvents.RaiseToast($"Encontraste la cámara. Presiona {PlayerInput.CameraLabel} para activarla.");
        }

        void Update()
        {
            if (GameState.PlayerControl && PlayerInput.CameraPressed) Toggle();

            // Se apaga sola si el jugador es atrapado.
            if (IsOn && GameState.Captured) SetOn(false, silent: true);

            Weight = Mathf.MoveTowards(Weight, IsOn ? 1f : 0f, Time.unscaledDeltaTime * blendSpeed);
            if (vhsVolume != null) vhsVolume.weight = Weight;
            if (look != null) look.SetFovScale(Mathf.Lerp(1f, fovScale, Weight));

            if (hiss != null)
            {
                hiss.volume = Weight * 0.12f * GameSettings.SfxVolume;
                if (Weight > 0.01f && !hiss.isPlaying && hiss.clip != null) hiss.Play();
                else if (Weight <= 0.01f && hiss.isPlaying) hiss.Stop();
            }
        }

        public void Toggle()
        {
            if (!Unlocked)
            {
                GameEvents.RaiseToast("Todavía no tienes una cámara. Es lo primero que debes encontrar.");
                return;
            }
            SetOn(!IsOn, silent: false);
        }

        void SetOn(bool on, bool silent)
        {
            if (IsOn == on) return;
            IsOn = on;
            var lib = AudioService.Lib;
            if (!silent && lib != null) AudioService.PlaySfx(on ? lib.cameraOn : lib.cameraOff, transform.position, 0.8f, 10f);
            Toggled?.Invoke(on);

            if (on && !activated)
            {
                activated = true;
                if (MissionManager.Instance != null) MissionManager.Instance.CompleteIfPresent("use_camera");
            }
        }
    }
}
