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

        public bool IsOff { get; private set; }
        public event Action<MonitorSwitch> Switched;

        void Reset()
        {
            prompt = "Apagar monitor";
            singleUse = true;
        }

        public override bool CanInteract(PlayerInteractor who) => !IsOff && base.CanInteract(who);

        protected override bool OnInteract(PlayerInteractor who)
        {
            IsOff = true;
            if (screen != null && offMaterial != null) screen.sharedMaterial = offMaterial;
            if (screenLight != null) screenLight.enabled = false;
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.interact, transform.position, 0.8f, 12f);
            Switched?.Invoke(this);
            return true;
        }
    }
}
