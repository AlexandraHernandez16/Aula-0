using UnityEngine;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Hace brillar sutilmente un objeto cuando la linterna lo ilumina (pistas ambientales).
    /// Es solo visual; la interacción exige la linterna con <c>requiresFlashlight</c> en el Interactable.
    /// </summary>
    public class FlashlightReveal : MonoBehaviour
    {
        [SerializeField] Renderer target;
        [SerializeField, ColorUsage(false, true)] Color glow = new Color(0.9f, 1f, 0.55f) * 0.9f;
        [SerializeField] float checkInterval = 0.1f;

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        Interactable interactable;
        float timer, level;
        bool lit;

        void Awake()
        {
            if (target == null) target = GetComponentInChildren<Renderer>();
            interactable = GetComponentInParent<Interactable>();
            block = new MaterialPropertyBlock();
            if (target != null) target.material.EnableKeyword("_EMISSION");
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = checkInterval;
                var flash = Flashlight.Instance;
                Vector3 p = interactable != null ? interactable.FocusPoint : transform.position;
                lit = flash != null && flash.Illuminates(p);
            }

            level = Mathf.MoveTowards(level, lit ? 1f : 0f, Time.deltaTime * 4f);
            if (target == null) return;
            target.GetPropertyBlock(block);
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 3f);
            block.SetColor(EmissionColor, glow * (level * pulse));
            target.SetPropertyBlock(block);
        }
    }
}
