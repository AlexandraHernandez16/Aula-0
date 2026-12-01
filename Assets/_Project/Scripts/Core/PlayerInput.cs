using UnityEngine;
using UnityEngine.InputSystem;

namespace Aula0.Core
{
    /// <summary>
    /// Lectura centralizada de entrada (Input System): teclado + mouse y mando (gamepad) a la vez.
    /// Ningún otro script toca Keyboard/Mouse/Gamepad directamente, así el remapeo se resuelve en un solo lugar.
    /// El mando usa el esquema estándar: stick izq. mover, stick der. mirar, L3 correr, B agacharse, A interactuar,
    /// X linterna, Y cámara, Select notas, Start pausa. En el mando, L3 se PULSA una vez para correr (no hay que mantenerlo):
    /// se deja de correr al soltar el stick, al agacharse, al volver a pulsar L3 o al agotarse el aliento. El gatillo
    /// izquierdo sigue funcionando manteniéndolo, y en el teclado Shift se mantiene como siempre.
    /// </summary>
    public static class PlayerInput
    {
        const float StickDeadzone = 0.18f;

        static bool usingGamepad;
        static int lastRefreshFrame = -1;
        static bool sprintToggled, stickButtonWasDown;
        static float stickIdleSince = -1f;

        // Se evalúa en cada actualización de entrada: una pulsación breve de un botón no se perdería entre consultas.
        // (Con "Reload Domain" desactivado el evento estático se vuelve a registrar sin duplicarse.)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            usingGamepad = false;
            lastRefreshFrame = -1;
            sprintToggled = stickButtonWasDown = false;
            stickIdleSince = -1f;
            InputSystem.onAfterUpdate -= Refresh;
            InputSystem.onAfterUpdate += Refresh;
            InputSystem.onAfterUpdate -= UpdateSprintToggle;
            InputSystem.onAfterUpdate += UpdateSprintToggle;
        }

        /// <summary>
        /// L3 del mando como interruptor de correr. Se detecta el flanco con estado propio (no wasPressedThisFrame), así
        /// no importa cuántas veces se llame en el mismo fotograma.
        /// </summary>
        static void UpdateSprintToggle()
        {
            var gp = Gamepad.current;
            if (gp == null) { sprintToggled = stickButtonWasDown = false; return; }
            bool down = gp.leftStickButton.isPressed;
            if (down && !stickButtonWasDown) sprintToggled = !sprintToggled;
            stickButtonWasDown = down;
            if (!sprintToggled) { stickIdleSince = -1f; return; }

            // Soltar el stick (más de un instante) o agacharse termina la carrera.
            bool idle = ApplyDeadzone(gp.leftStick.ReadValue()).sqrMagnitude < 0.04f;
            if (!idle) stickIdleSince = -1f;
            else if (stickIdleSince < 0f) stickIdleSince = Time.unscaledTime;
            else if (Time.unscaledTime - stickIdleSince > 0.3f) sprintToggled = false;
            if (gp.buttonEast.isPressed) sprintToggled = false;
        }

        /// <summary>Termina la carrera activada con L3 (p. ej. al agotarse el aliento).</summary>
        public static void CancelSprint() => sprintToggled = false;

        /// <summary>El último dispositivo usado es un mando (para mostrar "A" en vez de "E", etc.).</summary>
        public static bool UsingGamepad
        {
            get
            {
                if (lastRefreshFrame != Time.frameCount) { lastRefreshFrame = Time.frameCount; Refresh(); }
                return usingGamepad;
            }
        }

        static void Refresh()
        {
            var gp = Gamepad.current;
            var kb = Keyboard.current;
            var ms = Mouse.current;
            if (gp != null && (gp.leftStick.ReadValue().sqrMagnitude > 0.25f || gp.rightStick.ReadValue().sqrMagnitude > 0.25f || AnyGamepadButton(gp)))
                usingGamepad = true;
            else if ((kb != null && kb.anyKey.isPressed) || (ms != null && (ms.delta.ReadValue().sqrMagnitude > 4f || ms.leftButton.isPressed)))
                usingGamepad = false;
        }

        static bool AnyGamepadButton(Gamepad g) =>
            g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed ||
            g.startButton.isPressed || g.selectButton.isPressed || g.leftShoulder.isPressed || g.rightShoulder.isPressed ||
            g.leftStickButton.isPressed || g.dpad.ReadValue().sqrMagnitude > 0.1f;

        static Vector2 ApplyDeadzone(Vector2 v) => v.magnitude < StickDeadzone ? Vector2.zero : v;

        // ---------- Etiquetas para el HUD (según el dispositivo en uso) ----------
        public static string InteractLabel => UsingGamepad ? "A" : "E";
        public static string FlashlightLabel => UsingGamepad ? "X" : "F";
        public static string CameraLabel => UsingGamepad ? "Y" : "C";
        public static string NotesLabel => UsingGamepad ? "Select" : "Tab";
        public static string ConfirmLabel => UsingGamepad ? "A" : "ENTER, ESPACIO o E";

        // ---------- Movimiento y cámara ----------
        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                var k = Keyboard.current;
                if (k != null)
                    v = new Vector2(
                        (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f),
                        (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f));
                var gp = Gamepad.current;
                if (gp != null) v += ApplyDeadzone(gp.leftStick.ReadValue());
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        /// <summary>Giro del mouse en píxeles por fotograma.</summary>
        public static Vector2 Look => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;

        /// <summary>Stick derecho (-1..1) con curva de respuesta: precisión fina cerca del centro.</summary>
        public static Vector2 LookStick
        {
            get
            {
                var gp = Gamepad.current;
                if (gp == null) return Vector2.zero;
                var v = ApplyDeadzone(gp.rightStick.ReadValue());
                return v.sqrMagnitude < 0.0001f ? Vector2.zero : v.normalized * Mathf.Pow(v.magnitude, 1.7f);
            }
        }

        // ---------- Acciones ----------
        public static bool SprintHeld =>
            (Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)) ||
            (Gamepad.current != null && (sprintToggled || Gamepad.current.leftTrigger.ReadValue() > 0.5f));

        public static bool CrouchHeld =>
            (Keyboard.current != null && (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed)) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.isPressed);

        public static bool FlashlightPressed =>
            (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);

        public static bool CameraPressed =>
            (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

        public static bool InteractPressed =>
            (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static bool NotesPressed =>
            (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame);

        public static bool ConfirmPressed =>
            (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)) ||
            (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame));

        public static bool PausePressed =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        /// <summary>Cancelar / volver en paneles (Esc o B).</summary>
        public static bool CancelPressed =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
    }
}
