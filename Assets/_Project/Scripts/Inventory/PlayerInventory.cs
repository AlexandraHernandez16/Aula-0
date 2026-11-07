using System;
using System.Collections.Generic;
using UnityEngine;
using Aula0.Core;

namespace Aula0.Inventory
{
    /// <summary>Objetos y notas que lleva el jugador. Vive en el prefab del jugador.</summary>
    public class PlayerInventory : MonoBehaviour
    {
        readonly HashSet<string> items = new HashSet<string>();
        readonly List<NoteDefinition> notes = new List<NoteDefinition>();

        public IReadOnlyList<NoteDefinition> Notes => notes;
        public event Action Changed;
        /// <summary>Se dispara al recoger un objeto nuevo (la cámara y la linterna se activan con esto).</summary>
        public event Action<ItemDefinition> ItemAdded;

        void Awake()
        {
            // El equipo que ya llevaba el jugador (dificultad o niveles anteriores). Se carga en Awake para que la cámara
            // y la linterna lo vean al iniciar y queden desbloqueadas sin avisos.
            foreach (var id in SaveSystem.Data.items) items.Add(id);
        }

        public bool HasItem(string id) => items.Contains(id);

        public void AddItem(ItemDefinition item)
        {
            if (item == null || !items.Add(item.id)) return;
            if (item.persists) SaveSystem.AddItem(item.id);
            GameEvents.RaiseToast("Recogiste: " + item.displayName);
            Changed?.Invoke();
            ItemAdded?.Invoke(item);
        }

        public bool RemoveItem(string id)
        {
            bool removed = items.Remove(id);
            if (removed) { SaveSystem.RemoveItem(id); Changed?.Invoke(); }
            return removed;
        }

        public bool HasNote(string id)
        {
            foreach (var n in notes) if (n.id == id) return true;
            return false;
        }

        public void AddNote(NoteDefinition note)
        {
            if (note == null || HasNote(note.id)) return;
            notes.Add(note);
            SaveSystem.RegisterNote(note.id);
            Changed?.Invoke();
        }
    }
}
