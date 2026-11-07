using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>
    /// Posible ubicación de un objeto de misión. El origen del transform está sobre la superficie donde se apoyará el
    /// objeto (mesa, escritorio, suelo...). Los puntos "difíciles" (rincones, salas, baños) se reservan para la cámara.
    /// </summary>
    public class ItemSpawnPoint : MonoBehaviour
    {
        [SerializeField] string label;
        [Tooltip("Lugar difícil de encontrar: solo estos puntos pueden alojar la cámara.")]
        [SerializeField] bool hard;

        public string Label => label;
        public bool Hard => hard;

        void OnDrawGizmos()
        {
            Gizmos.color = hard ? new Color(1f, 0.35f, 0.2f) : new Color(0.3f, 0.9f, 0.5f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.06f, 0.08f);
        }
    }
}
