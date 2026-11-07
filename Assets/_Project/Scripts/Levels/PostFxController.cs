using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aula0.Core;

namespace Aula0.Levels
{
    /// <summary>
    /// Controla el Volume global en ejecución: aplica el brillo de las opciones e intensifica viñeta, grano y una leve
    /// distorsión de lente durante la persecución (sin música). Trabaja sobre una copia del perfil para no modificar el asset.
    /// </summary>
    public class PostFxController : MonoBehaviour
    {
        [SerializeField] Volume volume;
        [SerializeField] float chaseVignette = 0.55f;
        [SerializeField] float chaseGrain = 0.6f;
        [SerializeField] float chaseLensDistortion = -0.28f;

        Vignette vignette;
        FilmGrain grain;
        LensDistortion lens;
        ColorAdjustments color;
        float baseVignette, baseGrain, baseSaturation, baseExposure;

        void Start()
        {
            if (volume == null) volume = GetComponent<Volume>();
            if (volume == null) return;

            var profile = volume.profile; // instancia propia
            profile.TryGet(out vignette);
            profile.TryGet(out grain);
            profile.TryGet(out lens);
            profile.TryGet(out color);

            if (vignette != null) baseVignette = vignette.intensity.value;
            if (grain != null) baseGrain = grain.intensity.value;
            if (color != null) { baseSaturation = color.saturation.value; baseExposure = color.postExposure.value; }
        }

        void Update()
        {
            float chase = GameEvents.ChaseIntensity;
            if (vignette != null) vignette.intensity.value = Mathf.Lerp(baseVignette, chaseVignette, chase);
            if (grain != null) grain.intensity.value = Mathf.Lerp(baseGrain, chaseGrain, chase);
            if (lens != null) lens.intensity.value = chaseLensDistortion * chase;
            if (color != null)
            {
                color.postExposure.value = baseExposure + (GameSettings.Brightness - 1f) * 1.6f;
                color.saturation.value = Mathf.Lerp(baseSaturation, baseSaturation - 18f, chase);
            }
        }
    }
}
