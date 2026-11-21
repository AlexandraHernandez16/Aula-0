using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Levels;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Puerta por la que se sale de un nivel que regresa a la biblioteca (<see cref="LevelDefinition.returnsToHub"/>).
    /// Opcionalmente puede permanecer siempre visible y requerir un objetivo previo (p. ej. obtener la llave al apagar las terminales).
    /// </summary>
    public class LevelExitDoor : Interactable
    {
        [Tooltip("Si se indica, el jugador debe haber completado este objetivo para abrir la puerta (simula requerir llave).")]
        [SerializeField] string requiredObjectiveId;
        [SerializeField] string lockedPrompt = "Puerta de cristal (Cerrada — Requiere llave)";
        [SerializeField] string lockedToast = "Está cerrada con llave. Completa el objetivo para conseguirla.";

        void Reset() => prompt = "Volver a la biblioteca";

        bool IsUnlocked =>
            string.IsNullOrEmpty(requiredObjectiveId) ||
            (MissionManager.Instance != null && MissionManager.Instance.IsCompleted(requiredObjectiveId));

        public override string Prompt => IsUnlocked ? prompt : lockedPrompt;

        protected override bool OnInteract(PlayerInteractor who)
        {
            if (!IsUnlocked)
            {
                var aLib = AudioService.Lib;
                if (aLib != null) AudioService.PlaySfx(aLib.interact, transform.position, 0.7f, 12f);
                GameEvents.RaiseToast(lockedToast);
                return false;
            }

            var levels = LevelManager.Instance;
            if (levels == null) return false;
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.doorOpen, transform.position, 0.9f, 20f);
            levels.CompleteLevel();
            return true;
        }
    }
}
