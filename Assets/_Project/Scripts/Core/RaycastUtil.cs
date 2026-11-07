using UnityEngine;

namespace Aula0.Core
{
    /// <summary>
    /// Raycasts que ignoran los colliders del propio jugador. Los rayos nacen dentro de la cápsula del
    /// CharacterController (cámara, linterna, pies) y, al mirar muy hacia abajo, la golpean a pocos centímetros.
    /// </summary>
    public static class RaycastUtil
    {
        static readonly RaycastHit[] buffer = new RaycastHit[64];

        /// <summary>Primer impacto (no trigger) que no pertenezca a <paramref name="ignoreRoot"/>.</summary>
        public static bool Raycast(Vector3 origin, Vector3 direction, float maxDistance, out RaycastHit best, Transform ignoreRoot)
        {
            int n = Physics.RaycastNonAlloc(origin, direction, buffer, maxDistance, ~0, QueryTriggerInteraction.Ignore);
            best = default;
            float bestDistance = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = buffer[i];
                if (ignoreRoot != null && h.collider.transform.IsChildOf(ignoreRoot)) continue;
                if (h.distance < bestDistance) { bestDistance = h.distance; best = h; found = true; }
            }
            return found;
        }

        public static bool Linecast(Vector3 from, Vector3 to, out RaycastHit hit, Transform ignoreRoot)
        {
            Vector3 d = to - from;
            float length = d.magnitude;
            if (length < 0.0001f) { hit = default; return false; }
            return Raycast(from, d / length, length, out hit, ignoreRoot);
        }
    }
}
