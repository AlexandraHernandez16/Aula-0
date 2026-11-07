using UnityEngine;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>Detalle de ambiente: una silla gira hacia el jugador, pero solo cuando éste no la está mirando.</summary>
    public class UnseenTurner : MonoBehaviour
    {
        [SerializeField] float triggerDistance = 9f;
        [SerializeField] float turnDegreesPerSecond = 40f;

        Renderer rend;

        void Start() => rend = GetComponentInChildren<Renderer>();

        void Update()
        {
            var player = PlayerRoot.Instance;
            var cam = Camera.main;
            if (player == null || cam == null) return;

            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            if (to.magnitude > triggerDistance || to.sqrMagnitude < 0.01f) return;
            if (rend != null && ViewUtil.IsInView(cam, rend.bounds)) return;

            Quaternion target = Quaternion.LookRotation(to);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnDegreesPerSecond * Time.deltaTime);
        }
    }
}
