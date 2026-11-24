using UnityEngine;

namespace Aula0.Player
{
    /// <summary>Marca un suelo con su tipo de superficie para variar los pasos.</summary>
    public class SurfaceTag : MonoBehaviour
    {
        public enum Kind { Marble, Carpet, Tile }
        public Kind kind = Kind.Marble;
        [Tooltip("Pasos propios de esta superficie (p. ej. el asfalto del Nivel 7). Si está vacío se usan los del tipo.")]
        public AudioClip[] footstepOverride;
    }
}
