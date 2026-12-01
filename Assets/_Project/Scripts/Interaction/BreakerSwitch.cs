using UnityEngine;
using Aula0.Audio;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Interruptor general (breaker). Solo funciona cuando ya se cumplió <c>requiredObjectiveId</c>;
    /// antes no hace nada. Al bajarlo completa <c>completesObjectiveId</c>.
    /// </summary>
    public class BreakerSwitch : Interactable
    {
        [Tooltip("Objetivo que debe estar cumplido antes de poder usar el breaker.")]
        [SerializeField] string requiredObjectiveId;
        [SerializeField] Transform lever;
        [SerializeField] float leverAngle = -70f;
        [SerializeField] GameObject[] disableOnPulled;

        bool pulled;

        bool Ready
        {
            get
            {
                if (string.IsNullOrEmpty(requiredObjectiveId)) return true;
                var mm = MissionManager.Instance;
                return mm != null && mm.IsCompleted(requiredObjectiveId);
            }
        }

        public override string Prompt => pulled ? "Breaker bajado" : Ready ? "Bajar el breaker" : "Breaker (sin energía que cortar)";

        void Reset()
        {
            prompt = "Bajar el breaker";
            singleUse = true;
        }

        public override bool CanInteract(PlayerInteractor who) => !pulled && base.CanInteract(who);

        protected override bool OnInteract(PlayerInteractor who)
        {
            if (!Ready) return false; // no cuenta como usado ni completa nada
            pulled = true;
            if (lever != null) lever.localRotation = Quaternion.Euler(leverAngle, 0f, 0f) * lever.localRotation;
            foreach (var go in disableOnPulled) if (go != null) go.SetActive(false);
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.interact, transform.position, 1f, 30f, 0.02f, 0.6f);
            return true;
        }
    }
}
