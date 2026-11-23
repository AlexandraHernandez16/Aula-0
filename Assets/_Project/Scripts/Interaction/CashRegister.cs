using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Caja registradora de la cafetería: con los tickets reunidos (<see cref="requiredObjectiveId"/>), el jugador paga su
    /// cuenta y la caja sella su hoja de no adeudo (completa <c>completesObjectiveId</c>). Antes de eso solo avisa qué falta.
    /// </summary>
    public class CashRegister : Interactable
    {
        [Tooltip("Objetivo que debe estar cumplido para poder pagar (reunir los tickets).")]
        [SerializeField] string requiredObjectiveId = "collect_tickets";
        [SerializeField] string lockedPrompt = "Caja (te faltan tickets)";
        [SerializeField] string lockedToast = "Primero junta tus tickets pendientes.";
        [SerializeField] string paidToast = "Pagado. Tu hoja de no adeudo ya tiene el sello de la cafetería.";

        bool paid;

        bool Ready
        {
            get
            {
                if (string.IsNullOrEmpty(requiredObjectiveId)) return true;
                var mm = MissionManager.Instance;
                return mm != null && mm.IsCompleted(requiredObjectiveId);
            }
        }

        public override string Prompt => paid ? "Cuenta pagada" : Ready ? prompt : lockedPrompt;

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
