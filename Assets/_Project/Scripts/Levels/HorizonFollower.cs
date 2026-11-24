using UnityEngine;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Lleva consigo, en el plano horizontal, lo que debe estar siempre "alrededor" del jugador en un nivel sin bordes:
    /// siluetas de edificios en el horizonte, zona de reverberación, emisores de viento… Para que las siluetas no parezcan
    /// pegadas a la cámara, se mueven solo una fracción del desplazamiento (paralaje).
    /// </summary>
    public class HorizonFollower : MonoBehaviour
    {
        [Tooltip("1 = sigue al jugador por completo; 0.9 = las siluetas se acercan muy despacio al caminar hacia ellas.")]
        [Range(0f, 1f)] [SerializeField] float follow = 1f;
        [Tooltip("Si es mayor que 0, se mueve en saltos de este tamaño (m): un suelo con textura no parece resbalar.")]
        [SerializeField] float snap;

        Vector3 origin, playerOrigin;
        bool hasOrigin;

        void LateUpdate()
        {
            var player = PlayerRoot.Instance;
            if (player == null) return;
            Vector3 p = player.transform.position;
            if (!hasOrigin) { origin = transform.position; playerOrigin = p; hasOrigin = true; }
            Vector3 d = (p - playerOrigin) * follow;
            if (snap > 0f) { d.x = Mathf.Round(d.x / snap) * snap; d.z = Mathf.Round(d.z / snap) * snap; }
            transform.position = new Vector3(origin.x + d.x, origin.y, origin.z + d.z);
        }
    }
}
