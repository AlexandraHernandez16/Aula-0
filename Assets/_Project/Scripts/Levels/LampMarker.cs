using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>
    /// Marca una luminaria del estacionamiento infinito. No lleva luz propia: <see cref="ParkingWorld"/> asigna luces en
    /// tiempo real solo a las más cercanas al jugador y dibuja, para todas, su halo, su charco de luz en el asfalto y el
    /// tono cálido de la bruma.
    /// </summary>
    public class LampMarker : MonoBehaviour
    {
        public enum Kind { Road, Path, Glow }

        public Kind kind = Kind.Road;
        [Tooltip("Posiciones locales de las cabezas (donde nace la luz).")]
        public Vector3[] heads = { new Vector3(0f, 9f, 0f) };
        [ColorUsage(false)] public Color color = new Color(1f, 0.6f, 0.3f);
        public bool lit = true;
        public bool flicker;
        public float haloSize = 3.4f;
        [Tooltip("Radio (m) del charco de luz en el suelo (0 = sin charco).")]
        public float poolRadius = 7f;
        [Tooltip("Lente o difusor que se apaga si la luminaria está muerta.")]
        public Renderer lens;
        public int lensSlot = 2;
        [Tooltip("Material del lente encendido (se restaura al reciclar la luminaria).")]
        public Material litLens;
        [Tooltip("Material del lente apagado (si está vacío se usa el del kit).")]
        public Material unlitLens;
    }
}
