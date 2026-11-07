using System;
using UnityEngine;
using Aula0.Inventory;

namespace Aula0.Core
{
    /// <summary>
    /// Bus de eventos global. Desacopla los sistemas (IA, misiones, HUD) sin referencias entre escenas.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Mensaje breve en pantalla (aviso discreto).</summary>
        public static event Action<string> Toast;
        /// <summary>Abre el panel de lectura de una nota.</summary>
        public static event Action<NoteDefinition> NoteRead;
        /// <summary>Un profesor hostil atrapó al jugador.</summary>
        public static event Action PlayerCaptured;
        /// <summary>Se pide mostrar la pantalla de transición provisional (nivel aún no existe).</summary>
        public static event Action<string, string> LevelTransitionRequested;

        /// <summary>0..1 intensidad de persecución, la escribe la IA y la lee el postprocesado.</summary>
        public static float ChaseIntensity;
        /// <summary>0..1 sacudida de cámara por cercanía de un profesor hostil.</summary>
        public static float CameraShake;

        public static void RaiseToast(string message) => Toast?.Invoke(message);
        public static void RaiseNoteRead(NoteDefinition note) => NoteRead?.Invoke(note);
        public static void RaisePlayerCaptured() => PlayerCaptured?.Invoke();
        public static void RaiseLevelTransition(string title, string message) => LevelTransitionRequested?.Invoke(title, message);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Toast = null;
            NoteRead = null;
            PlayerCaptured = null;
            LevelTransitionRequested = null;
            ChaseIntensity = 0f;
            CameraShake = 0f;
        }
    }
}
