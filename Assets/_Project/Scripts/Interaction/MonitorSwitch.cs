using System;
using UnityEngine;
using Aula0.Audio;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Monitor de un laboratorio de cómputo que el jugador apaga con E. Cambia el material de la pantalla
    /// y avisa con <see cref="Switched"/> (lo cuenta <c>InteractableCountGoal</c>).
    /// </summary>
    public class MonitorSwitch : Interactable
    {
        [SerializeField] Renderer screen;
        [SerializeField] Material offMaterial;
        [SerializeField] Light screenLight;
        [Tooltip("Sala a la que pertenece (MonitorMissionPicker elige N monitores por sala).")]
        [SerializeField] string roomId;

        public bool IsOff { get; private set; }
        public string RoomId => roomId;
        /// <summary>Si es uno de los monitores que pide la misión. Los demás son decoración: encendidos y sin interacción.</summary>
        public bool IsMissionTarget { get; private set; } = true;
        public event Action<MonitorSwitch> Switched;

        void Reset()
        {
            prompt = "Apagar monitor";
            singleUse = true;
        }

        public override bool CanInteract(PlayerInteractor who) => IsMissionTarget && !IsOff && base.CanInteract(who);

        /// <summary>Lo marca (o desmarca) como objetivo de la misión; solo los objetivos brillan con la cámara.</summary>
        public void SetMissionTarget(bool on)
        {
            IsMissionTarget = on;
            SetReveal(on && !IsOff);
        }

        /// <summary>Activa o desactiva el brillo de la cámara; al desactivarlo borra el resplandor que hubiera quedado.</summary>
        void SetReveal(bool on)
        {
            var reveal = GetComponent<CameraRevealable>();
            if (reveal == null || reveal.enabled == on) return;
            reveal.enabled = on;
            if (on) return;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "CameraAura") r.enabled = false;
                else r.SetPropertyBlock(null);
            }
        }

        /// <summary>Apagón: apaga la pantalla sin contar para la misión (no dispara <see cref="Switched"/>).</summary>
        public void PowerOff()
        {
            if (IsOff) return;
            IsOff = true;
            ApplyOffVisuals();
        }

        void ApplyOffVisuals()
        {
            if (screen != null && offMaterial != null) screen.sharedMaterial = offMaterial;
            if (screenLight != null) screenLight.enabled = false;
            SetReveal(false);
        }

        protected override bool OnInteract(PlayerInteractor who)
        {
            IsOff = true;
            ApplyOffVisuals();
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.interact, transform.position, 0.8f, 12f);
            Switched?.Invoke(this);
            return true;
        }
    }
}
