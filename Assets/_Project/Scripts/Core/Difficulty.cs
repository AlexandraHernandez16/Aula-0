namespace Aula0.Core
{
    /// <summary>
    /// Dificultad de la partida. Decide con qué equipo empieza el jugador (Nivel 1) y, en todos los niveles,
    /// el perfil de percepción de los profesores, el aguante al correr y el consumo de la linterna
    /// (<see cref="DifficultyProfile"/>). Tabla de valores: docs/PLAN_BALANCEO.md §3.5.
    /// </summary>
    public enum Difficulty { Easy = 0, Medium = 1, Hard = 2 }

    /// <summary>
    /// Multiplicadores de dificultad. Son TODAS las variables de dificultad del juego: no añadas otras sin acordarlo.
    /// <see cref="TeacherAI"/> los aplica sobre los valores de <c>EnemyDefinition</c> sin modificar el asset (es compartido).
    /// </summary>
    public readonly struct DifficultyProfile
    {
        /// <summary>Distancia de visión del profesor.</summary>
        public readonly float viewMul;
        /// <summary>Distancia a la que nota la luz de la linterna.</summary>
        public readonly float lightNoticeMul;
        /// <summary>Oído (radio al que oye correr y los ruidos fuertes).</summary>
        public readonly float hearingMul;
        /// <summary>Velocidad con que se pone en alerta.</summary>
        public readonly float alertMul;
        /// <summary>Segundos sin ver al jugador antes de abandonar la persecución.</summary>
        public readonly float loseSightMul;
        /// <summary>Segundos que busca tras perderlo.</summary>
        public readonly float searchMul;
        /// <summary>Velocidad de persecución.</summary>
        public readonly float chaseMul;
        /// <summary>Segundos de carrera continua del jugador.</summary>
        public readonly float runSeconds;
        /// <summary>Consumo de batería de la linterna.</summary>
        public readonly float batteryDrainMul;
        /// <summary>Alcance (m) de la cámara de mano para ver al hostil (lo aplica la Fase 6; vive aquí como dato único).</summary>
        public readonly float cameraReach;

        public DifficultyProfile(float viewMul, float lightNoticeMul, float hearingMul, float alertMul, float loseSightMul,
            float searchMul, float chaseMul, float runSeconds, float batteryDrainMul, float cameraReach)
        {
            this.viewMul = viewMul; this.lightNoticeMul = lightNoticeMul; this.hearingMul = hearingMul; this.alertMul = alertMul;
            this.loseSightMul = loseSightMul; this.searchMul = searchMul; this.chaseMul = chaseMul; this.runSeconds = runSeconds;
            this.batteryDrainMul = batteryDrainMul; this.cameraReach = cameraReach;
        }
    }

    public static class DifficultyInfo
    {
        // IDs de los objetos clave (los mismos que usan ItemDefinition, HandCamera y Flashlight).
        public const string CameraId = "camera";
        public const string FlashlightId = "flashlight";
        public const string SheetId = "no_adeudo";

        /// <summary>Límites de la visión efectiva de un profesor (m), después de aplicar la dificultad.</summary>
        public const float MinViewDistance = 6f;
        public const float MaxViewDistance = 20f;
        /// <summary>Velocidad máxima de persecución: el jugador corre a 3.5 m/s; solo el Profesor Principal llega a 3.8.</summary>
        public const float MaxChaseSpeed = 3.5f;
        public const float MaxBossChaseSpeed = 3.8f;

        static readonly DifficultyProfile EasyProfile = new DifficultyProfile(0.65f, 0.6f, 0.7f, 0.8f, 0.8f, 0.8f, 0.95f, 7f, 0.7f, 25f);
        static readonly DifficultyProfile MediumProfile = new DifficultyProfile(1f, 1f, 1f, 1f, 1f, 1f, 1f, 5f, 1f, 15f);
        static readonly DifficultyProfile HardProfile = new DifficultyProfile(1.25f, 1.2f, 1.2f, 1.2f, 1.2f, 1.25f, 1f, 4f, 1.3f, 8f);

        /// <summary>Perfil de una dificultad concreta (lo usan las herramientas del editor y las pruebas).</summary>
        public static DifficultyProfile Profile(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy: return EasyProfile;
                case Difficulty.Medium: return MediumProfile;
                default: return HardProfile;
            }
        }

        /// <summary>Perfil de la partida en curso.</summary>
        public static DifficultyProfile CurrentProfile => Profile(SaveSystem.CurrentDifficulty);

        public static string Label(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy: return "Fácil";
                case Difficulty.Medium: return "Medio";
                default: return "Difícil";
            }
        }

        /// <summary>Texto corto para el menú de selección: equipo inicial y qué cambia en los niveles (coincide con el perfil real).</summary>
        public static string Summary(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy:
                    return "Empiezas con cámara, linterna y hoja. Los profesores ven menos, te notan despacio y aguantas más corriendo (7 s).";
                case Difficulty.Medium:
                    return "Empiezas solo con la cámara. Con ella, lo demás se encuentra fácil. Profesores y aguante normales (5 s).";
                default:
                    return "Empiezas sin nada. Los profesores ven más lejos, te notan rápido y aguantas poco corriendo (4 s).";
            }
        }

        /// <summary>Objetos que el jugador ya lleva al empezar una partida.</summary>
        public static string[] StartingItems(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy: return new[] { CameraId, FlashlightId, SheetId };
                case Difficulty.Medium: return new[] { CameraId };
                default: return new string[0];
            }
        }
    }
}
