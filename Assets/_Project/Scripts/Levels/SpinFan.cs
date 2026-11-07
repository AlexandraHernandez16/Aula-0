using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>Ventilador de techo: gira lentamente con ligeras variaciones de velocidad.</summary>
    public class SpinFan : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 110f;
        float seed;

        void Awake() => seed = Random.value * 20f;

        void Update()
        {
            float wobble = 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 0.2f, seed);
            transform.Rotate(0f, degreesPerSecond * wobble * Time.deltaTime, 0f, Space.Self);
        }
    }
}
