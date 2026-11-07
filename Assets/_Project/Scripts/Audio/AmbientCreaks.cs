using UnityEngine;

namespace Aula0.Audio
{
    /// <summary>Crujidos ocasionales de la estructura del edificio, lejos del jugador y a intervalos irregulares.</summary>
    public class AmbientCreaks : MonoBehaviour
    {
        [SerializeField] Vector2 intervalSeconds = new Vector2(25f, 60f);
        [SerializeField] Vector2 distanceRange = new Vector2(8f, 16f);

        float timer;

        void Start() => timer = Random.Range(intervalSeconds.x, intervalSeconds.y) * 0.5f;

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Random.Range(intervalSeconds.x, intervalSeconds.y);

            var cam = Camera.main;
            var lib = AudioService.Lib;
            if (cam == null || lib == null) return;

            Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(distanceRange.x, distanceRange.y);
            Vector3 pos = cam.transform.position + new Vector3(dir.x, 1f, dir.y);
            AudioService.PlaySfx(lib.buildingCreaks, pos, 0.55f, 30f, 0.1f);
        }
    }
}
