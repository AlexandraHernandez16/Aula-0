using System;
using UnityEngine;

namespace Aula0.Missions
{
    [Serializable]
    public class ObjectiveDefinition
    {
        public string id;
        [TextArea(1, 3)] public string description;
        [Tooltip("Pista corta sobre cómo cumplir el objetivo (se muestra bajo el objetivo en pantalla).")]
        [TextArea(1, 4)] public string hint;
        [Tooltip("Nombre del marcador en pantalla.")]
        public string targetLabel;
        [Tooltip("Si el jugador ya tiene este objeto al empezar la misión (por la dificultad o por un nivel anterior), el objetivo se da por cumplido.")]
        public string completedByItemId;
    }

    /// <summary>Misión de un nivel: lista ordenada de objetivos. Se comunica solo con notas y letreros.</summary>
    [CreateAssetMenu(menuName = "Aula 0/Misión", fileName = "Mission_")]
    public class MissionDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea(2, 4)] public string summary;
        public ObjectiveDefinition[] objectives;
    }
}
