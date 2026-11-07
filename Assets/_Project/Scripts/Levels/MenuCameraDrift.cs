using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>Cámara lenta del menú principal: avanza y retrocede por el pasillo con un ligero balanceo, como alguien que duda.</summary>
    public class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField] Vector3 origin = new Vector3(0f, 1.62f, 0.5f);
        [SerializeField] float travel = 3.2f;
        [SerializeField] float cycleSeconds = 70f;

        void Start() => transform.position = origin;

        void Update()
        {
            float t = Time.time / cycleSeconds * Mathf.PI * 2f;
            float forward = (1f - Mathf.Cos(t)) * 0.5f * travel;
            float sway = Mathf.Sin(Time.time * 0.31f) * 0.12f;
            float bob = Mathf.Sin(Time.time * 1.1f) * 0.012f;
            transform.position = origin + new Vector3(sway, bob, forward);

            float yaw = Mathf.Sin(Time.time * 0.17f) * 4.5f;
            float pitch = Mathf.Sin(Time.time * 0.23f + 1f) * 1.2f;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
