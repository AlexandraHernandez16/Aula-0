using UnityEngine;
using Aula0.Audio;
using Aula0.Levels;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Puerta por la que se sale de un nivel que regresa a la biblioteca (<see cref="LevelDefinition.returnsToHub"/>).
    /// Suele estar desactivada hasta cumplir la misión (ver <c>ObjectiveGate</c>).
    /// </summary>
    public class LevelExitDoor : Interactable
    {
        void Reset() => prompt = "Volver a la biblioteca";

        protected override bool OnInteract(PlayerInteractor who)
        {
            var levels = LevelManager.Instance;
            if (levels == null) return false;
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.doorOpen, transform.position, 0.9f, 20f);
            levels.CompleteLevel();
            return true;
        }
    }
}
