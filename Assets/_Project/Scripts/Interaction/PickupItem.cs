using UnityEngine;
using Aula0.Audio;
using Aula0.Inventory;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>Objeto coleccionable (gafete, batería...). Se añade al inventario y desaparece de la escena.</summary>
    public class PickupItem : Interactable
    {
        [SerializeField] ItemDefinition item;

        public ItemDefinition Item => item;

        void Reset() => prompt = "Recoger";

        protected override bool OnInteract(PlayerInteractor who)
        {
            if (item == null) return false;
            who.Root.Inventory.AddItem(item);
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.pickup, transform.position, 0.7f, 10f);
            gameObject.SetActive(false);
            return true;
        }
    }
}
