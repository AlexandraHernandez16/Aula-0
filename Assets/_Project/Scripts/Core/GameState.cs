using UnityEngine;

namespace Aula0.Core
{
    /// <summary>
    /// Estado global de la partida: pausa, bloqueo por UI, captura y cursor.
    /// Es estático para sobrevivir al cambio de escena sin referencias rígidas.
    /// </summary>
    public static class GameState
    {
        static int uiLocks;

        /// <summary>
        /// Atenuación global de halos y charcos de luz que usa el Nivel 7 durante el temblor (<c>HeadlightGuide</c>). Es un valor
        /// global de shader: sobrevive a la recarga de escena si el nivel se cierra a media animación (p. ej. al ser atrapado).
        /// </summary>
        static readonly int HaloDimId = Shader.PropertyToID("_Aula0HaloDim");

        public static bool Paused { get; private set; }
        public static bool Captured { get; private set; }
        public static bool UiLocked => uiLocks > 0;
        /// <summary>El jugador puede moverse, mirar e interactuar.</summary>
        public static bool PlayerControl => !Paused && !UiLocked && !Captured;

        public static void ResetForScene()
        {
            Paused = false;
            Captured = false;
            uiLocks = 0;
            // Los efectos de persecución solo los baja un profesor hostil: si la escena nueva no tiene ninguno (la biblioteca
            // tras ser atrapado), se quedarían encendidos (viñeta, grano, distorsión y sacudida).
            GameEvents.ChaseIntensity = 0f;
            GameEvents.CameraShake = 0f;
            // Estáticos que sobreviven a la recarga y no son de ningún objeto de la escena nueva.
            Shader.SetGlobalFloat(HaloDimId, 0f);
            AudioListener.pause = false;
            Time.timeScale = 1f;
            ApplyCursor();
        }

        public static void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            ApplyCursor();
        }

        public static void PushUiLock() { uiLocks++; ApplyCursor(); }
        /// <summary>Fotograma en que se liberó por última vez un bloqueo de UI: la misma pulsación que cierra un panel no debe activar al jugador.</summary>
        public static int UiUnlockedFrame { get; private set; } = -1;

        public static void PopUiLock() { uiLocks = Mathf.Max(0, uiLocks - 1); UiUnlockedFrame = Time.frameCount; ApplyCursor(); }

        public static void SetCaptured(bool captured)
        {
            Captured = captured;
            ApplyCursor();
        }

        /// <summary>Cursor bloqueado durante el juego; libre cuando hay un menú.</summary>
        public static void ApplyCursor()
        {
            bool free = Paused || UiLocked || Captured;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Paused = false;
            Captured = false;
            uiLocks = 0;
            UiUnlockedFrame = -1;
        }
    }
}
