namespace Aula0.Core
{
    /// <summary>
    /// Dificultad de la partida. Solo cambia con qué equipo empieza el jugador en la biblioteca (Nivel 1):
    /// la cámara resalta en verde la linterna y la hoja de no adeudo, así que con ella buscar el resto es fácil.
    /// </summary>
    public enum Difficulty { Easy = 0, Medium = 1, Hard = 2 }

    public static class DifficultyInfo
    {
        // IDs de los objetos clave (los mismos que usan ItemDefinition, HandCamera y Flashlight).
        public const string CameraId = "camera";
        public const string FlashlightId = "flashlight";
        public const string SheetId = "no_adeudo";

        public static string Label(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy: return "Fácil";
                case Difficulty.Medium: return "Medio";
                default: return "Difícil";
            }
        }

        /// <summary>Una frase corta para el menú de selección.</summary>
        public static string Summary(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy: return "Empiezas con la cámara, la linterna y tu hoja de no adeudo.";
                case Difficulty.Medium: return "Empiezas con la cámara. Con ella, lo demás se encuentra fácil.";
                default: return "Empiezas sin nada. Tienes que buscar los tres objetos.";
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
