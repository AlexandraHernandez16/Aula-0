using UnityEngine;

namespace Aula0.AI
{
    /// <summary>Parámetros de un profesor hostil. Cada nivel puede usar su propia variante sin tocar el código.</summary>
    [CreateAssetMenu(menuName = "Aula 0/Enemigo (profesor hostil)", fileName = "Enemy_")]
    public class EnemyDefinition : ScriptableObject
    {
        [Header("Velocidades (m/s)")]
        public float patrolSpeed = 1.2f;
        public float investigateSpeed = 1.8f;
        public float chaseSpeed = 3.0f;

        [Header("Visión")]
        public float viewDistance = 12f;
        [Range(40f, 180f)] public float fieldOfView = 100f;
        [Tooltip("Dentro de esta distancia y a la vista, la detección es instantánea.")]
        public float instantDetectRange = 2.5f;
        [Tooltip("Velocidad con la que sube la alerta (1 = detecta en 1 s a la vista).")]
        public float awarenessPerSecond = 0.9f;
        public float lightMultiplier = 2f;
        public float crouchMultiplier = 0.55f;
        public float runMultiplier = 1.5f;

        [Header("Oído / luz")]
        [Tooltip("Multiplica el radio de ruido del jugador (nivel 8 usa más para oír ruido leve).")]
        public float hearingMultiplier = 1f;
        [Tooltip("Distancia a la que nota la linterna encendida con línea de visión.")]
        public float lightNoticeRange = 14f;

        [Header("Estados")]
        public float investigateLookSeconds = 2.5f;
        public float loseSightSeconds = 3.5f;
        public float searchSeconds = 8f;
        public float searchRadius = 6f;
        public float catchDistance = 1.1f;

        [Header("Patrullaje")]
        public Vector2 waypointWait = new Vector2(0.6f, 2.2f);
        [Range(0f, 1f)] public float randomWaypointChance = 0.2f;
    }
}
