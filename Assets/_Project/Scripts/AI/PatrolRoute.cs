using UnityEngine;

namespace Aula0.AI
{
    /// <summary>Ruta de patrullaje: los hijos de este objeto son los waypoints (en orden).</summary>
    public class PatrolRoute : MonoBehaviour
    {
        public int Count => transform.childCount;
        public Vector3 GetPoint(int index) => transform.GetChild(Mathf.Abs(index) % Mathf.Max(1, Count)).position;

        public int NearestIndex(Vector3 from)
        {
            int best = 0; float bestSqr = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                float sqr = (transform.GetChild(i).position - from).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; best = i; }
            }
            return best;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.2f);
            for (int i = 0; i < Count; i++)
            {
                Vector3 a = transform.GetChild(i).position;
                Vector3 b = transform.GetChild((i + 1) % Count).position;
                Gizmos.DrawSphere(a, 0.15f);
                Gizmos.DrawLine(a, b);
            }
        }
    }
}
