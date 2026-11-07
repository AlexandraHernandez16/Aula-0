using UnityEngine;
using Aula0.Audio;

namespace Aula0.Levels
{
    /// <summary>
    /// Fluorescente que parpadea de forma irregular (no periódica): tramos estables de duración aleatoria
    /// interrumpidos por ráfagas de apagones cortos. Modula la luz y la emisión del plafón.
    /// </summary>
    public class FlickerLight : MonoBehaviour
    {
        [SerializeField] Light lightSource;
        [SerializeField] Renderer panel;
        [SerializeField] float baseIntensity = 3.0f;
        [SerializeField, ColorUsage(false, true)] Color emission = new Color(0.82f, 1f, 0.7f) * 1.6f;
        [SerializeField] Vector2 steadySeconds = new Vector2(3f, 11f);
        [SerializeField] float burstChance = 1f;

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        float timer, level = 1f, noiseSeed;
        int togglesLeft;
        bool bursting;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            noiseSeed = Random.value * 100f;
            timer = Random.Range(0.5f, steadySeconds.y);
        }

        void Update()
        {
            timer -= Time.deltaTime;

            if (!bursting)
            {
                level = 0.96f + 0.04f * Mathf.PerlinNoise(Time.time * 6f, noiseSeed);
                if (timer <= 0f)
                {
                    if (Random.value <= burstChance) StartBurst();
                    else timer = Random.Range(steadySeconds.x, steadySeconds.y);
                }
            }
            else if (timer <= 0f)
            {
                if (togglesLeft-- <= 0)
                {
                    bursting = false;
                    level = 1f;
                    timer = Random.Range(steadySeconds.x, steadySeconds.y);
                }
                else
                {
                    level = Random.value < 0.55f ? Random.Range(0f, 0.08f) : Random.Range(0.35f, 1f);
                    timer = Random.Range(0.025f, 0.2f);
                }
            }
            Apply();
        }

        void StartBurst()
        {
            bursting = true;
            togglesLeft = Random.Range(3, 9);
            timer = 0f;
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.flickerBuzz, transform.position, 0.5f, 14f, 0.1f);
        }

        void Apply()
        {
            if (lightSource != null) lightSource.intensity = baseIntensity * level;
            if (panel != null)
            {
                panel.GetPropertyBlock(block);
                block.SetColor(EmissionColor, emission * level);
                panel.SetPropertyBlock(block);
            }
        }
    }
}
