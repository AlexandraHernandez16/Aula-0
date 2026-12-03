using System;
using UnityEngine;

namespace Aula0.Core
{
    /// <summary>Opciones del jugador persistidas en PlayerPrefs (sensibilidad, brillo, volúmenes, objetivo en pantalla).</summary>
    public static class GameSettings
    {
        const string KeySens = "a0_sensitivity";
        const string KeyBright = "a0_brightness";
        const string KeyQuality = "a0_quality";              // obsoleta: solo para borrarla
        const string KeySfx = "a0_sfx";
        const string KeyAmbient = "a0_ambient";
        const string KeyMusic = "a0_music";
        const string KeyShowObjective = "a0_show_objective";
        const string KeyReduceFlashing = "a0_reduce_flashing"; // obsoleta: solo para borrarla

        public static event Action Changed;

        static bool reduceFlashing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { reduceFlashing = false; }

        /// <summary>
        /// Sustituye el estrobo del susto de captura (<c>CaptureScreamer</c>, unos 13 destellos por segundo) por un
        /// tinte rojo fijo. Ya no está en Opciones (decisión 2026-12-03): siempre empieza apagado y no se guarda;
        /// solo lo activa la prueba automática de captura.
        /// </summary>
        public static bool ReduceFlashing
        {
            get => reduceFlashing;
            set { reduceFlashing = value; Changed?.Invoke(); }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(KeySens, 1f);
            set { PlayerPrefs.SetFloat(KeySens, Mathf.Clamp(value, 0.1f, 3f)); Changed?.Invoke(); }
        }

        /// <summary>0.5 (oscuro) .. 1.5 (claro). 1 = valor del perfil de postprocesado.</summary>
        public static float Brightness
        {
            get => PlayerPrefs.GetFloat(KeyBright, 1f);
            set { PlayerPrefs.SetFloat(KeyBright, Mathf.Clamp(value, 0.5f, 1.5f)); Changed?.Invoke(); }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KeySfx, 1f);
            set { PlayerPrefs.SetFloat(KeySfx, Mathf.Clamp01(value)); Changed?.Invoke(); }
        }

        public static float AmbientVolume
        {
            get => PlayerPrefs.GetFloat(KeyAmbient, 1f);
            set { PlayerPrefs.SetFloat(KeyAmbient, Mathf.Clamp01(value)); Changed?.Invoke(); }
        }

        /// <summary>Volumen de las canciones (menú, biblioteca, niveles y persecución). Lo aplica <c>MusicDirector</c>.</summary>
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KeyMusic, 1f);
            set { PlayerPrefs.SetFloat(KeyMusic, Mathf.Clamp01(value)); Changed?.Invoke(); }
        }

        /// <summary>
        /// Si el objetivo actual se ve siempre en el HUD (arriba a la izquierda). Por defecto no (decisión 2026-12-03,
        /// por misterio y ambientación): el objetivo se consulta en el menú de pausa.
        /// </summary>
        public static bool ShowObjectiveHud
        {
            get => PlayerPrefs.GetInt(KeyShowObjective, 0) != 0;
            set { PlayerPrefs.SetInt(KeyShowObjective, value ? 1 : 0); Changed?.Invoke(); }
        }

        /// <summary>
        /// La calidad gráfica ya no se elige en Opciones (decisión 2026-12-03): se usa la del proyecto. Borra las
        /// preferencias de versiones anteriores (calidad y «Reducir parpadeos») para que no queden fijas sin forma de cambiarlas.
        /// </summary>
        public static void ApplyAtStartup()
        {
            if (PlayerPrefs.HasKey(KeyQuality)) PlayerPrefs.DeleteKey(KeyQuality);
            if (PlayerPrefs.HasKey(KeyReduceFlashing)) PlayerPrefs.DeleteKey(KeyReduceFlashing);
        }
    }
}
