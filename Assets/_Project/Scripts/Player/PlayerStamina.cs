using UnityEngine;
using Aula0.Core;

namespace Aula0.Player
{
    /// <summary>
    /// Resistencia al correr: 7 / 5 / 4 s de carrera continua según la dificultad (fácil / medio / difícil)
    /// y 8 s para recuperarse completa.
    /// Al agotarse no se puede correr hasta recuperar un umbral (evita el efecto "tartamudeo").
    /// </summary>
    public class PlayerStamina : MonoBehaviour
    {
        [Tooltip("Solo se usa si no hay perfil de dificultad; en partida manda DifficultyInfo.CurrentProfile.runSeconds.")]
        [SerializeField] float runSeconds = 5f;
        [SerializeField] float recoverSeconds = 8f;
        [SerializeField, Range(0f, 1f)] float resumeThreshold = 0.2f;

        float effectiveRunSeconds;

        void Awake() => effectiveRunSeconds = Mathf.Max(0.5f, DifficultyInfo.CurrentProfile.runSeconds);

        public float Normalized { get; private set; } = 1f;
        public bool Exhausted { get; private set; }
        public bool IsRunning { get; private set; }
        public bool CanRun => !Exhausted && Normalized > 0f;

        public void Tick(bool running, float dt)
        {
            IsRunning = running;
            Normalized += (running ? -1f / (effectiveRunSeconds > 0f ? effectiveRunSeconds : runSeconds) : 1f / recoverSeconds) * dt;
            Normalized = Mathf.Clamp01(Normalized);

            if (Normalized <= 0f) Exhausted = true;
            else if (Exhausted && Normalized >= resumeThreshold) Exhausted = false;
        }
    }
}
