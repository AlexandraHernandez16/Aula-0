namespace Aula0.UI
{
    /// <summary>Textos de ayuda compartidos (menú principal, introducción de nivel y pausa) para que las instrucciones sean siempre las mismas.</summary>
    public static class GameGuide
    {
        public const string Studio = "Creado por LEGACY DEVS";

        public const string Premise =
            "Esta noche la universidad ya no es la misma. Reúne las firmas de tu hoja de no adeudo y encuentra la salida. " +
            "No hay combate: solo sigilo.";

        /// <summary>Cada línea muestra la tecla y el botón del mando.</summary>
        public static readonly string[] Controls =
        {
            "<b>W A S D</b> / <b>Stick izq.</b>  Moverte",
            "<b>Mouse</b> / <b>Stick der.</b>  Mirar",
            "<b>Shift</b> (mantener) / <b>L3</b> (pulsar una vez)  Correr (se cansa y hace ruido)",
            "<b>Ctrl</b> / <b>B</b>  Agacharte (más sigilo)",
            "<b>E</b> / <b>A</b>  Interactuar, recoger, esconderte",
            "<b>F</b> / <b>X</b>  Linterna (cuando la tengas)",
            "<b>C</b> / <b>Y</b>  Cámara de mano (cuando la tengas)",
            "<b>Tab</b> / <b>Select</b>  Notas y pistas",
            "<b>Esc</b> / <b>Start</b>  Pausa y objetivo actual",
        };

        /// <summary>Consejos generales (menú «Cómo jugar»).</summary>
        public const string Survival =
            "•  La cámara hace brillar en verde lo importante.\n" +
            "•  Correr y la linterna te delatan: camina o agáchate.\n" +
            "•  Acércate a un casillero o una mesa y presiona E para esconderte.";

        /// <summary>Consejos del Nivel 1 (la biblioteca no tiene enemigos).</summary>
        public const string Level1Tips =
            "•  Aquí no te persigue nadie: explora con calma, pero fíjate bien.\n" +
            "•  La CÁMARA es lo más difícil de encontrar y nada la señala. Revisa mesas, escritorios, salas, baños y rincones. Siempre está en un lugar distinto.\n" +
            "•  Con la cámara activada (C o Y en el mando) la LINTERNA y la HOJA DE NO ADEUDO brillan en verde, incluso detrás de paredes y estantes.\n" +
            "•  Recoge cada objeto con E (A en el mando). Sin linterna no podrás iluminar, así que búscala pronto.";

        public static string ControlsBlock()
        {
            return string.Join("\n", Controls);
        }
    }
}
