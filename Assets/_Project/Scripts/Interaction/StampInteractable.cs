using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Inventory;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Sello de Secretaría. Solo se puede usar con el expediente en el inventario y completa su objetivo al interactuar.
    /// El objeto permanece oculto hasta que el jugador recoge el expediente (lo activa un <c>ObjectiveGate</c>).
    /// </summary>
    public class StampInteractable : Interactable
    {
        [Tooltip("Objeto que debe llevar el jugador para poder sellar.")]
        [SerializeField] string requiredItemId = "expediente";
        [Tooltip("Aviso breve al sellar.")]
        [SerializeField] string toast = "Tu expediente quedó sellado.";

        void Reset() => prompt = "Sellar expediente";

        public override bool CanInteract(PlayerInteractor who)
        {
            if (who == null || who.Root == null || who.Root.Inventory == null) return false;
            if (!string.IsNullOrEmpty(requiredItemId) && !who.Root.Inventory.HasItem(requiredItemId)) return false;
            return base.CanInteract(who);
        }

        protected override bool OnInteract(PlayerInteractor who)
        {
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.interact, transform.position, 0.9f, 12f);
            if (!string.IsNullOrEmpty(toast)) GameEvents.RaiseToast(toast);
            return true;
        }
    }
}
