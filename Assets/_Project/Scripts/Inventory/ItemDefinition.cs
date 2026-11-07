using UnityEngine;

namespace Aula0.Inventory
{
    /// <summary>Objeto narrativo (gafete, baterías...). No es equipo de combate.</summary>
    [CreateAssetMenu(menuName = "Aula 0/Objeto", fileName = "Item_")]
    public class ItemDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea(2, 5)] public string description;
        [Tooltip("Si es verdadero, el objeto pasa de un nivel a otro y se guarda en la partida (cámara, linterna, hoja). Las firmas de un nivel no.")]
        public bool persists = true;
    }
}
