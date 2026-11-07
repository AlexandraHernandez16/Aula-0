using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Aula0.AI
{
    /// <summary>Excluye un collider (techo, trigger decorativo) de la generación del NavMesh.</summary>
    public class NavMeshIgnore : MonoBehaviour { }

    /// <summary>
    /// Mantiene el NavMesh del nivel. Usa los datos horneados en el editor (agente delgado, radio 0.3 m, para que
    /// el profesor entre en pasillos de 1.0 m) y, si faltan, los genera al iniciar con los mismos parámetros.
    /// </summary>
    [DefaultExecutionOrder(-1000)] // el NavMesh debe existir antes de que se habiliten los NavMeshAgent
    public class LevelNavMesh : MonoBehaviour
    {
        public const float AgentRadius = 0.3f;
        public const float AgentHeight = 2.4f;

        [SerializeField] NavMeshData data;
        [SerializeField] Vector3 boundsCenter = new Vector3(18f, 1.75f, 11f);
        [SerializeField] Vector3 boundsSize = new Vector3(42f, 8f, 28f);

        NavMeshDataInstance instance;

        public NavMeshData Data => data;

        void OnEnable()
        {
            if (data == null)
            {
                data = Build(new Bounds(boundsCenter, boundsSize));
                Debug.LogWarning("[LevelNavMesh] No había NavMesh horneado; se generó en tiempo de ejecución.");
            }
            if (data != null) instance = NavMesh.AddNavMeshData(data);
        }

        void OnDisable() => instance.Remove();

        /// <summary>Genera NavMesh con las colliders no-trigger de la escena. Lo usa también el editor para hornearlo.</summary>
        public static NavMeshData Build(Bounds bounds)
        {
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = AgentRadius;
            settings.agentHeight = AgentHeight;
            settings.agentClimb = 0.2f;
            settings.agentSlope = 30f;
            settings.minRegionArea = 0.5f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = AgentRadius / 3f;

            var sources = new List<NavMeshBuildSource>();
            foreach (var col in FindObjectsByType<Collider>())
            {
                if (col.isTrigger || !col.enabled || !col.gameObject.activeInHierarchy) continue;
                if (col.GetComponentInParent<NavMeshIgnore>() != null) continue;
                if (col is BoxCollider box)
                {
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Box,
                        size = box.size,
                        transform = Matrix4x4.TRS(col.transform.TransformPoint(box.center), col.transform.rotation, col.transform.lossyScale),
                        area = 0
                    });
                }
                else if (col is MeshCollider mc && mc.sharedMesh != null && mc.sharedMesh.isReadable)
                {
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Mesh,
                        sourceObject = mc.sharedMesh,
                        transform = col.transform.localToWorldMatrix,
                        area = 0
                    });
                }
            }
            return NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        }
    }
}
