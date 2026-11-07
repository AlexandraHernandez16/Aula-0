using UnityEngine;
using Aula0.Missions;

namespace Aula0.Levels
{
    /// <summary>Datos de un nivel del juego (1..10). Un nivel sin escena se trata como "próximamente".</summary>
    [CreateAssetMenu(menuName = "Aula 0/Nivel", fileName = "Level_")]
    public class LevelDefinition : ScriptableObject
    {
        public int levelIndex = 1;
        public string displayName;
        public string sceneName;
        public MissionDefinition mission;
        [Tooltip("Profesores totales del nivel (tabla de escalado del GDD, sección 7).")]
        public int teacherCount = 1;
        public bool isCheckpoint;

        [Header("Cómo se entra y se sale")]
        [Tooltip("Biblioteca (Nivel 1): al cumplir la misión, cualquier puerta lleva al siguiente nivel y se vuelve a este al terminarlo.")]
        public bool isHub;
        [Tooltip("Al terminar el nivel el jugador regresa a la biblioteca (hub) en lugar de pasar directo al siguiente. Verdadero por defecto: todos los niveles salvo la biblioteca regresan a ella.")]
        public bool returnsToHub = true;

        [Header("Regreso al hub")]
        [Tooltip("Si está activo, al volver a este nivel desde otro (la biblioteca) el jugador reaparece en 'returnPoint' en lugar de junto a la puerta que cruzó.")]
        public bool hasReturnPoint;
        [Tooltip("Posición del suelo donde reaparece el jugador al volver (en la biblioteca: la zona de recepción).")]
        public Vector3 returnPoint;
        [Tooltip("Hacia dónde mira el jugador al reaparecer (grados, 0 = +Z).")]
        public float returnYaw;

        [Header("Introducción del nivel (se muestra al empezar)")]
        [Tooltip("UNA o dos frases: qué hay que hacer. Es lo único que se lee en la pantalla de instrucciones, así que sé breve.")]
        [TextArea(2, 4)] public string briefingIntro;
        [Tooltip("Ya no se muestra en la pantalla de instrucciones (queda por compatibilidad).")]
        [TextArea(2, 6)] public string briefingTips;
        [Tooltip("Texto de la pantalla final cuando termina el nivel y el siguiente aún no existe.")]
        [TextArea(3, 8)] public string completionMessage;
    }
}
