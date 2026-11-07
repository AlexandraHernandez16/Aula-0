using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>Utilidad para saber si el jugador está mirando un objeto (para los detalles que cambian "a escondidas").</summary>
    public static class ViewUtil
    {
        static readonly Plane[] planes = new Plane[6];

        public static bool IsInView(Camera cam, Bounds bounds)
        {
            if (cam == null) return false;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            return GeometryUtility.TestPlanesAABB(planes, bounds);
        }
    }
}
