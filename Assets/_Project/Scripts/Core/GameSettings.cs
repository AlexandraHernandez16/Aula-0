using System;
using UnityEngine;

namespace Aula0.Core
{
    /// <summary>Opciones del jugador persistidas en PlayerPrefs (sensibilidad, brillo, calidad, volúmenes).</summary>
    public static class GameSettings
    {
        const string KeySens = "a0_sensitivity";
        const string KeyBright = "a0_brightness";
        const string KeyQuality = "a0_quality";
        const string KeySfx = "a0_sfx";
        const string KeyAmbient = "a0_ambient";
        const string KeyMusic = "a0_music";
        const string KeyReduceFlashing = "a0_reduce_flashing";

        public static event Action Changed;

        /// <summary>
        /// Accesibilidad: sustituye el estrobo del susto de captura (<c>CaptureScreamer</c>, unos 13 destellos por segundo)
        /// por un tinte rojo fijo. No afecta al susto del guardia del Nivel 7 (<c>GuardScreamer</c>).
        /// </summary>
        public static bool ReduceFlashing
        {
            get => PlayerPrefs.GetInt(KeyReduceFlashing, 0) != 0;
            set { PlayerPrefs.SetInt(KeyReduceFlashing, value ? 1 : 0); Changed?.Invoke(); }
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

        public static int QualityLevel
        {
            get => PlayerPrefs.GetInt(KeyQuality, QualitySettings.GetQualityLevel());
            set
            {
                int level = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
                PlayerPrefs.SetInt(KeyQuality, level);
                QualitySettings.SetQualityLevel(level, true);
                Changed?.Invoke();
            }
        }

        public static string QualityName => QualitySettings.names[Mathf.Clamp(QualityLevel, 0, QualitySettings.names.Length - 1)];

        public static void ApplyAtStartup()
        {
            if (PlayerPrefs.HasKey(KeyQuality))
                QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality), 0, QualitySettings.names.Length - 1), true);
        }
    }
}
