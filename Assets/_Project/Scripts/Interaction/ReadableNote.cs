using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Inventory;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>Nota, letrero, horario o documento: se lee en pantalla y se archiva en el inventario (Tab).</summary>
    public class ReadableNote : Interactable
    {
        [SerializeField] NoteDefinition note;

        void Reset() => prompt = "Leer";

        protected override bool OnInteract(PlayerInteractor who)
        {
            if (note == null) return false;
            who.Root.Inventory.AddNote(note);
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.pickup, transform.position, 0.5f, 8f);
            GameEvents.RaiseNoteRead(note);
            return true;
        }
    }
}
