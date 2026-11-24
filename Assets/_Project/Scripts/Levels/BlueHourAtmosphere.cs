using UnityEngine;
using UnityEngine.Rendering.Universal;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Ambiente de hora azul del Nivel 7 (estacionamiento abierto). La cámara del prefab del jugador está pensada para
    /// interiores: borra con negro y ve 60 m. Aquí, solo en este nivel y en tiempo de ejecución (sin tocar el prefab), se
    /// dibuja el cielo, se alarga el plano lejano para que las hileras de luminarias se pierdan en la niebla y se pide la
    /// textura de profundidad (la bruma baja y los haces de luz se funden suavemente con el suelo).
    /// La niebla "respira" muy despacio: el tiempo está detenido, pero el aire no del todo.
    /// </summary>
    public class BlueHourAtmosphere : MonoBehaviour
    {
        [SerializeField] float farClip = 260f;
        [Tooltip("Variación de la densidad de la niebla (0.08 = ±8 %).")]
        [SerializeField, Range(0f, 0.3f)] float fogBreath = 0.08f;
        [SerializeField] float breathPeriodSeconds = 47f;
        [Tooltip("Color de fondo si no hubiera cielo (debe parecerse al horizonte).")]
        [SerializeField] Color fallbackBackground = new Color(0.12f, 0.19f, 0.34f);

        float baseDensity;
        Camera configured;

        public Camera ConfiguredCamera => configured;

        void Start()
        {
            baseDensity = RenderSettings.fogDensity;
            Configure();
        }

        void LateUpdate()
        {
            if (configured == null) Configure();
            if (baseDensity > 0f && breathPeriodSeconds > 0.1f)
                RenderSettings.fogDensity = baseDensity * (1f + fogBreath * Mathf.Sin(Time.time * Mathf.PI * 2f / breathPeriodSeconds));
        }

        void OnDestroy()
        {
            if (baseDensity > 0f) RenderSettings.fogDensity = baseDensity;
        }

        void Configure()
        {
            var player = PlayerRoot.Instance;
            var cam = player != null && player.Look != null ? player.Look.Camera : null;
            if (cam == null) return;
            cam.farClipPlane = farClip;
            cam.backgroundColor = fallbackBackground;
            cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.requiresDepthOption = CameraOverrideOption.On;
            configured = cam;
        }
    }
}
