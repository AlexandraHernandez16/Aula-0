using System.Collections;
using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Levels;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Torniquete de salida: exige el gafete de acceso. Al validarlo gira el brazo, suena y avanza de nivel.
    /// </summary>
    public class ExitTurnstile : Interactable
    {
        [SerializeField] string requiredItemId = "gafete";
        [SerializeField] Transform arm;
        [SerializeField] float openDelay = 1.4f;

        bool unlocked;

        public override string Prompt => unlocked ? "Pasar" : "Usar gafete";

        void Reset() => prompt = "Usar gafete";

        protected override bool OnInteract(PlayerInteractor who)
        {
            if (unlocked) return false;

            if (!who.Root.Inventory.HasItem(requiredItemId))
            {
                GameEvents.RaiseToast("El lector exige tu gafete de acceso.");
                var lib0 = AudioService.Lib;
                if (lib0 != null) AudioService.PlaySfx(lib0.interact, transform.position, 0.6f, 10f);
                return false;
            }

            unlocked = true;
            who.Root.Inventory.RemoveItem(requiredItemId);
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.turnstile, transform.position, 1f, 20f);
            StartCoroutine(Release());
            return true;
        }

        IEnumerator Release()
        {
            GameEvents.RaiseToast("Acceso concedido.");
            if (arm != null)
            {
                Quaternion from = arm.localRotation, to = from * Quaternion.Euler(0f, 90f, 0f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
                {
                    arm.localRotation = Quaternion.Slerp(from, to, t);
                    yield return null;
                }
            }
            yield return new WaitForSeconds(openDelay);
            if (LevelManager.Instance != null) LevelManager.Instance.CompleteLevel();
        }
    }
}
