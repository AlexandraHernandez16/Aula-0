using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>
    /// Lugar posible de una figura inmóvil de la biblioteca (<see cref="LibraryFigureSpawner"/>). Lo coloca la herramienta
    /// <c>Aula 0 > Biblioteca: colocar figuras</c>, que deja también la figura (inactiva) como hija y, si puede moverse, los
    /// pasos a los que <see cref="UnseenMover"/> la cambia cuando el jugador no la ve (hijo «Pasos»).
    /// </summary>
    public class FigureAnchor : MonoBehaviour
    {
        public enum Pose { Standing, Seated }

        [SerializeField] Pose pose;
        [Tooltip("Figura colocada en este punto (empieza inactiva; la activa el spawner).")]
        [SerializeField] GameObject figure;

        public Pose Kind => pose;
        public GameObject Figure => figure;

        void OnDrawGizmos()
        {
            Gizmos.color = pose == Pose.Standing ? new Color(0.85f, 0.85f, 0.8f) : new Color(0.6f, 0.7f, 0.9f);
            float h = pose == Pose.Standing ? 2.45f : 1.9f;
            Gizmos.DrawWireCube(transform.position + Vector3.up * h * 0.5f, new Vector3(0.45f, h, 0.45f));
            Gizmos.DrawLine(transform.position + Vector3.up * 1.5f, transform.position + Vector3.up * 1.5f + transform.forward * 0.6f);
        }
    }
}
