using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>
    /// Detalle de ambiente: el objeto (p. ej. un fantasma de papel) cambia de lugar solo cuando el jugador
    /// no lo está mirando. Los destinos son los hijos de <c>positions</c>.
    /// </summary>
    public class UnseenMover : MonoBehaviour
    {
        [SerializeField] Transform positions;
        [SerializeField] Vector2 intervalSeconds = new Vector2(25f, 70f);
        [SerializeField] float minPlayerDistance = 4f;

        Renderer rend;
        float timer;
        int current = -1;

        void Start()
        {
            rend = GetComponentInChildren<Renderer>();
            timer = Random.Range(intervalSeconds.x, intervalSeconds.y);
        }

        void Update()
        {
            if (positions == null || positions.childCount < 2) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;

            var cam = Camera.main;
            if (cam == null) return;
            if (rend != null && ViewUtil.IsInView(cam, rend.bounds)) return;
            if (Vector3.Distance(cam.transform.position, transform.position) < minPlayerDistance) return;

            int next;
            do { next = Random.Range(0, positions.childCount); } while (next == current);
            var target = positions.GetChild(next);

            // No aparecer a la vista: el destino tampoco puede estar en el frustum.
            if (rend != null && ViewUtil.IsInView(cam, new Bounds(target.position, rend.bounds.size))) { timer = 2f; return; }

            current = next;
            transform.SetPositionAndRotation(target.position, target.rotation);
            timer = Random.Range(intervalSeconds.x, intervalSeconds.y);
        }
    }
}
