using System.Collections.Generic;
using UnityEngine;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Objeto que solo se resalta cuando la cámara de mano está activa: pulso de emisión verde y un halo que se ve
    /// a través de las paredes (shader con ZTest Always) y se atenúa con la distancia. Sin cámara no hay ninguna pista:
    /// por eso encontrar la cámara es lo más difícil.
    /// </summary>
    public class CameraRevealable : MonoBehaviour
    {
        public static readonly List<CameraRevealable> All = new List<CameraRevealable>();

        [SerializeField] Material auraMaterial;
        [SerializeField] float auraSize = 0.7f;
        [SerializeField] Vector3 auraOffset = new Vector3(0f, 0.08f, 0f);
        [SerializeField] float maxDistance = 26f;
        [SerializeField, ColorUsage(false, true)] Color glow = new Color(0.35f, 1f, 0.7f) * 1.6f;
        [SerializeField] Color auraColor = new Color(0.4f, 1f, 0.75f, 1f);

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int Tint = Shader.PropertyToID("_Tint");

        Renderer[] bodies;
        Renderer aura;
        Transform auraTransform;
        MaterialPropertyBlock bodyBlock, auraBlock;
        float level;

        /// <summary>Resaltado visible ahora mismo (para pruebas y HUD).</summary>
        public bool IsRevealed => level > 0.05f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            bodyBlock = new MaterialPropertyBlock();
            auraBlock = new MaterialPropertyBlock();
            bodies = GetComponentsInChildren<MeshRenderer>();
            foreach (var r in bodies) r.material.EnableKeyword("_EMISSION");

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "CameraAura";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = auraOffset;
            auraTransform = go.transform;
            aura = go.GetComponent<MeshRenderer>();
            aura.sharedMaterial = auraMaterial;
            aura.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            aura.receiveShadows = false;
            aura.enabled = false;
        }

        void Update()
        {
            var cam = HandCamera.Instance;
            bool on = cam != null && cam.IsOn;
            level = Mathf.MoveTowards(level, on ? 1f : 0f, Time.unscaledDeltaTime * 3.5f);

            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 4f);
            foreach (var r in bodies)
            {
                if (r == null || r == aura) continue;
                r.GetPropertyBlock(bodyBlock);
                bodyBlock.SetColor(EmissionColor, glow * (level * pulse));
                r.SetPropertyBlock(bodyBlock);
            }

            var player = PlayerRoot.Instance;
            var camera = player != null && player.Look != null ? player.Look.Camera : null;
            if (camera == null || level < 0.01f) { aura.enabled = false; return; }

            float distance = Vector3.Distance(camera.transform.position, transform.position);
            float fade = Mathf.Clamp01((maxDistance - distance) / 6f);
            aura.enabled = fade > 0.01f;
            if (!aura.enabled) return;

            // Halo orientado a la cámara; crece con la distancia para seguir viéndose de lejos.
            auraTransform.rotation = Quaternion.LookRotation(auraTransform.position - camera.transform.position, camera.transform.up);
            float size = auraSize * (0.8f + distance * 0.1f) * (0.9f + 0.1f * pulse);
            auraTransform.localScale = new Vector3(size, size, 1f);

            aura.GetPropertyBlock(auraBlock);
            var c = auraColor;
            c.a = level * fade * (0.55f + 0.45f * pulse);
            auraBlock.SetColor(Tint, c);
            aura.SetPropertyBlock(auraBlock);
        }
    }
}
