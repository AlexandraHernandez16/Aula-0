using UnityEngine;

namespace Aula0.Inventory
{
    /// <summary>Nota, letrero o documento legible. Se archiva en el inventario de notas (Tab).</summary>
    [CreateAssetMenu(menuName = "Aula 0/Nota", fileName = "Note_")]
    public class NoteDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea(4, 14)] public string body;
        [Tooltip("Las notas opcionales solo expanden el lore y no bloquean el progreso.")]
        public bool optional;
    }
}
