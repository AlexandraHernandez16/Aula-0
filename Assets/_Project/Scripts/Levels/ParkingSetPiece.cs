using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>
    /// Pieza especial del estacionamiento infinito (plaza de la fuente de la UTEZ, fuente seca, hundida, desplazada…).
    /// Ocupa un bloque entero; <see cref="ParkingWorld"/> la coloca al azar, nunca junto a otra pieza especial.
    /// </summary>
    public class ParkingSetPiece : MonoBehaviour
    {
        public string id = "pieza";
        [Tooltip("Probabilidad relativa frente a las demás piezas especiales.")]
        public float weight = 1f;
        [Tooltip("Trae su propio suelo (p. ej. un hundimiento): el bloque no pone asfalto plano.")]
        public bool ownsGround;
        [Tooltip("Puede girarse 90/180/270° al colocarse.")]
        public bool allowRotation = true;
        [Tooltip("Solo en zonas anómalas (el asfalto ya se está hundiendo).")]
        public bool anomalousOnly;
    }
}
