using System;
using UnityEngine;
using UnityEngine.Rendering;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Mantiene el aspecto de la biblioteca (hub) igual en cada visita.
    ///
    /// Por qué existe: al volver de otros niveles la biblioteca se veía azulada (sobre todo con la linterna). Los niveles
    /// dejan estado que sobrevive al cambio de escena o que se escribe en la escena equivocada mientras la anterior se
    /// destruye: valores globales de shader, la sonda de ambiente y el reflejo por defecto calculados con el cielo de la hora
    /// azul del Nivel 7, <c>RenderSettings</c> restaurados desde un <c>OnDestroy</c> que ya corre con la biblioteca activa...
    ///
    /// Qué hace al entrar a la biblioteca:
    ///  1. Compara el ambiente actual (niebla, ambiente, reflejos, cielo) con el de referencia y, si difiere, lo restablece.
    ///     Lo repite durante los primeros fotogramas por si un <c>OnDestroy</c> tardío del nivel anterior lo vuelve a pisar.
    ///     La referencia la guarda en la escena <c>Aula 0 > Biblioteca: colocar figuras</c> (este componente va en
    ///     <c>_LibraryFigures</c>); si la escena no lo lleva, <see cref="LevelManager"/> lo añade y usa la primera visita.
    ///  2. Pide a Unity recalcular el ambiente (<see cref="DynamicGI.UpdateEnvironment"/>) para descartar la sonda de
    ///     ambiente y el reflejo por defecto que dejó un nivel con cielo.
    ///  3. Reasigna el color cálido y la intensidad de la linterna (sin editar <c>Flashlight.cs</c>, que es de otra fase).
    /// Cada tipo de corrección se avisa una vez en consola para poder rastrear el origen.
    /// </summary>
    [DefaultExecutionOrder(100)] // después de Flashlight.Start
    public class LibraryLookGuard : MonoBehaviour
    {
        /// <summary>Color de la linterna del prefab del jugador (cálido). Si cambia en el prefab, cambia aquí.</summary>
        public static readonly Color FlashlightColor = new Color(1f, 0.97f, 0.85f, 1f);

        const int EnforceFrames = 15;

        [Serializable]
        public struct Look
        {
            public bool fog;
            public FogMode fogMode;
            public Color fogColor;
            public float fogDensity, fogStart, fogEnd;
            public AmbientMode ambientMode;
            public Color ambientSky, ambientEquator, ambientGround;
            public float ambientIntensity, reflectionIntensity;
            public Material skybox;
        }

        [Tooltip("Ambiente de referencia de la biblioteca, guardado por el instalador de las figuras con la escena abierta.")]
        [SerializeField] bool hasSceneLook;
        [SerializeField] Look sceneLook;
        [Tooltip("Recalcular el ambiente al entrar (descarta la sonda de ambiente del nivel anterior).")]
        [SerializeField] bool refreshEnvironment = true;

        // Respaldo si la escena no trae referencia: la primera visita de la sesión.
        static bool hasSessionLook;
        static Look sessionLook;

        /// <summary>Correcciones aplicadas en esta visita (lo lee la prueba de regresión).</summary>
        public int Corrections { get; private set; }
        public bool HasReference => hasSceneLook || hasSessionLook;

        int frames;
        bool warnedLook, warnedColor, warnedIntensity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            hasSessionLook = false;
            sessionLook = default;
        }

        /// <summary>Guarda el ambiente actual como referencia (lo llama el instalador con la escena de la biblioteca abierta).</summary>
        public void StoreCurrentAsReference()
        {
            sceneLook = Capture();
            hasSceneLook = true;
        }

        void Start()
        {
            if (!hasSceneLook && !hasSessionLook)
            {
                sessionLook = Capture();
                hasSessionLook = true;
            }
            Enforce();
            if (refreshEnvironment) DynamicGI.UpdateEnvironment();
        }

        void LateUpdate()
        {
            if (frames >= EnforceFrames) return;
            frames++;
            Enforce();
        }

        void Enforce()
        {
            var reference = hasSceneLook ? sceneLook : sessionLook;
            if ((hasSceneLook || hasSessionLook) && !Same(Capture(), reference))
            {
                if (!warnedLook) Debug.LogWarning("[LibraryLookGuard] El ambiente de la biblioteca (niebla/ambiente/reflejos/cielo) no coincidía con el de referencia; se restablece. Origen probable: un nivel anterior que escribe RenderSettings al destruirse.");
                warnedLook = true;
                Apply(reference);
                Corrections++;
                if (refreshEnvironment) DynamicGI.UpdateEnvironment();
            }

            var flash = Flashlight.Instance;
            var spot = flash != null ? flash.Spot : null;
            if (spot == null) return;
            if (!Near(spot.color, FlashlightColor) || spot.useColorTemperature)
            {
                if (!warnedColor) Debug.LogWarning($"[LibraryLookGuard] La linterna llegó a la biblioteca con color {spot.color} (temperatura de color {(spot.useColorTemperature ? "activa" : "inactiva")}); se restablece el color cálido.");
                warnedColor = true;
                spot.useColorTemperature = false;
                spot.color = FlashlightColor;
                Corrections++;
            }
            if (!Mathf.Approximately(flash.IntensityMultiplier, 1f))
            {
                if (!warnedIntensity) Debug.LogWarning($"[LibraryLookGuard] La linterna llegó con multiplicador de intensidad {flash.IntensityMultiplier}; se restablece a 1.");
                warnedIntensity = true;
                flash.IntensityMultiplier = 1f;
                Corrections++;
            }
        }

        public static Look Capture() => new Look
        {
            fog = RenderSettings.fog,
            fogMode = RenderSettings.fogMode,
            fogColor = RenderSettings.fogColor,
            fogDensity = RenderSettings.fogDensity,
            fogStart = RenderSettings.fogStartDistance,
            fogEnd = RenderSettings.fogEndDistance,
            ambientMode = RenderSettings.ambientMode,
            ambientSky = RenderSettings.ambientSkyColor,
            ambientEquator = RenderSettings.ambientEquatorColor,
            ambientGround = RenderSettings.ambientGroundColor,
            ambientIntensity = RenderSettings.ambientIntensity,
            reflectionIntensity = RenderSettings.reflectionIntensity,
            skybox = RenderSettings.skybox,
        };

        static void Apply(Look l)
        {
            RenderSettings.fog = l.fog;
            RenderSettings.fogMode = l.fogMode;
            RenderSettings.fogColor = l.fogColor;
            RenderSettings.fogDensity = l.fogDensity;
            RenderSettings.fogStartDistance = l.fogStart;
            RenderSettings.fogEndDistance = l.fogEnd;
            RenderSettings.ambientMode = l.ambientMode;
            RenderSettings.ambientSkyColor = l.ambientSky;
            RenderSettings.ambientEquatorColor = l.ambientEquator;
            RenderSettings.ambientGroundColor = l.ambientGround;
            RenderSettings.ambientIntensity = l.ambientIntensity;
            RenderSettings.reflectionIntensity = l.reflectionIntensity;
            RenderSettings.skybox = l.skybox;
        }

        static bool Same(Look a, Look b) =>
            a.fog == b.fog && a.fogMode == b.fogMode && Near(a.fogColor, b.fogColor) &&
            Mathf.Abs(a.fogDensity - b.fogDensity) < 1e-4f &&
            Mathf.Abs(a.fogStart - b.fogStart) < 0.01f && Mathf.Abs(a.fogEnd - b.fogEnd) < 0.01f &&
            a.ambientMode == b.ambientMode && Near(a.ambientSky, b.ambientSky) &&
            Near(a.ambientEquator, b.ambientEquator) && Near(a.ambientGround, b.ambientGround) &&
            Mathf.Abs(a.ambientIntensity - b.ambientIntensity) < 1e-3f &&
            Mathf.Abs(a.reflectionIntensity - b.reflectionIntensity) < 1e-3f &&
            a.skybox == b.skybox;

        static bool Near(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f && Mathf.Abs(a.b - b.b) < 0.004f;
    }
}
