using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Inventory;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Caja registradora de la cafetería: con los tickets reunidos, el jugador paga su cuenta y la caja sella su hoja
    /// de no adeudo (completa <c>completesObjectiveId</c>, que en el Nivel 4 es <c>pay_bill</c>). Antes de eso solo avisa
    /// qué falta. La barra de progreso de ese objetivo se actualiza al recoger cada ticket: juntarlos es un paso interno
    /// de la tarea, no un objetivo de la misión.
    /// </summary>
    public class CashRegister : Interactable
    {
        [Tooltip("Ids de los tickets que hay que reunir antes de pagar.")]
        [SerializeField] string[] requiredItemIds = { "ticket_1", "ticket_2", "ticket_3" };
        [Tooltip("Objetivo cuya barra de progreso muestran los tickets; se completa al pagar.")]
        [SerializeField] string progressObjectiveId = "pay_bill";
        [SerializeField] string lockedPrompt = "Caja (te faltan tickets)";
        [SerializeField] string lockedToast = "Primero junta tus tickets pendientes.";
        [SerializeField] string paidToast = "Pagado. Tu hoja de no adeudo ya tiene el sello de la cafetería.";

        bool paid;
        PlayerInventory inventory;

        int RequiredCount => requiredItemIds != null ? requiredItemIds.Length : 0;

        int HeldCount
        {
            get
            {
                if (inventory == null || requiredItemIds == null) return 0;
                int held = 0;
                foreach (var id in requiredItemIds)
                    if (!string.IsNullOrEmpty(id) && inventory.HasItem(id)) held++;
                return held;
            }
        }

        bool Ready => RequiredCount > 0 && HeldCount >= RequiredCount;

        public override string Prompt => paid ? "Cuenta pagada" : Ready ? prompt : lockedPrompt;

        void Start()
        {
            var player = PlayerRoot.Instance;
            inventory = player != null ? player.Inventory : null;
            if (inventory != null) inventory.ItemAdded += OnItemAdded;
            Refresh();
        }

        void OnDestroy()
        {
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
        }

        void OnItemAdded(ItemDefinition item) => Refresh();

        void Refresh()
        {
            if (string.IsNullOrEmpty(progressObjectiveId)) return;
            MissionManager.Instance?.SetProgress(progressObjectiveId, HeldCount, RequiredCount);
        }

        void Reset()
        {
            prompt = "Pagar los tickets";
            singleUse = true;
        }

        public override bool CanInteract(PlayerInteractor who) => !paid && base.CanInteract(who);

        protected override bool OnInteract(PlayerInteractor who)
        {
            var lib = AudioService.Lib;
            if (!Ready)
            {
                if (lib != null) AudioService.PlaySfx(lib.interact, transform.position, 0.6f, 10f);
                GameEvents.RaiseToast(lockedToast);
                return false; // no cuenta como usada ni completa nada
            }
            paid = true;
            Refresh();
            if (lib != null)
            {
                AudioService.PlaySfx(lib.pickup, transform.position, 0.9f, 12f);
                AudioService.PlaySfx(lib.interact, transform.position, 0.8f, 12f);
            }
            GameEvents.RaiseToast(paidToast);
            return true;
        }
    }
}
