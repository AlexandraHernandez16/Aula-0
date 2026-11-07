using System.Collections.Generic;
using UnityEngine;
using Aula0.Missions;

namespace Aula0.Interaction
{
    /// <summary>
    /// Marca algo que el jugador debe buscar para un objetivo concreto. Mientras ese objetivo es el activo:
    /// el objeto brilla con pulso cálido, emite una luz suave y el HUD dibuja un marcador con la distancia.
    /// Cuando el objetivo se cumple, todo se apaga. Así el jugador novato siempre sabe qué buscar.
    /// </summary>
    public class ObjectiveTarget : MonoBehaviour
    {
        public static readonly List<ObjectiveTarget> All = new List<ObjectiveTarget>();

        [SerializeField] string objectiveId;
        [SerializeField] string label = "Objetivo";
        [Tooltip("Desplazamiento del marcador respecto al objeto (m).")]
        [SerializeField] Vector3 markerOffset = new Vector3(0f, 0.45f, 0f);
        [Tooltip("Brillo pulsante sobre el objeto (los volúmenes sin malla solo usan el marcador).")]
        [SerializeField] bool glow = true;
        [SerializeField, ColorUsage(false, true)] Color glowColor = new Color(1f, 0.82f, 0.25f) * 1.4f;

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        Renderer[] renderers;
        MaterialPropertyBlock block;
        Light glowLight;
        float level;

        public string ObjectiveId => objectiveId;
        public string Label => label;
        public Vector3 MarkerPosition
        {
            get
            {
                var col = GetComponentInChildren<Collider>();
                Vector3 p = col != null ? col.bounds.center : transform.position;
                return p + markerOffset;
            }
        }

        public bool IsActive
        {
            get
            {
                var mm = MissionManager.Instance;
                if (mm == null) return false;
                var current = mm.CurrentObjective;
                return current != null && current.id == objectiveId;
            }
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (!glow) return;
            renderers = GetComponentsInChildren<MeshRenderer>();
            foreach (var r in renderers) r.material.EnableKeyword("_EMISSION");

            var go = new GameObject("ObjectiveGlow");
            go.transform.SetParent(transform, false);
            go.transform.position = MarkerPosition - markerOffset + Vector3.up * 0.25f;
            glowLight = go.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = new Color(1f, 0.85f, 0.45f);
            glowLight.range = 2.6f;
            glowLight.intensity = 0f;
            glowLight.shadows = LightShadows.None;
            glowLight.enabled = false;
        }

        void Update()
        {
            if (!glow || renderers == null) return;
            bool on = IsActive;
            level = Mathf.MoveTowards(level, on ? 1f : 0f, Time.deltaTime * 3f);
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 3.2f);

            if (glowLight != null)
            {
                glowLight.enabled = level > 0.01f;
                glowLight.intensity = 2.4f * level * (0.6f + 0.4f * pulse);
            }
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionColor, glowColor * (level * pulse));
                r.SetPropertyBlock(block);
            }
        }
    }
}
