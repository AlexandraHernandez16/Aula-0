using System.Collections;
using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Levels;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Puerta con bisagra. Este script va en el pivote de la bisagra; la hoja es hija con su collider.
    /// Si está bloqueada muestra un aviso (p. ej. Auditorio y Sala de cómputo pertenecen a otros niveles).
    /// </summary>
    public class DoorInteractable : Interactable
    {
        [SerializeField] bool locked;
        [SerializeField] string lockedMessage = "Está cerrada con llave.";
        [SerializeField] float openAngle = 95f;
        [SerializeField] float openSeconds = 0.9f;

        bool isOpen, moving;
        Quaternion closedRot, openRot;

        public override string Prompt => locked ? "Puerta bloqueada" : isOpen ? "Cerrar" : "Abrir";

        /// <summary>Identificador estable de la puerta dentro de su escena (posición de la bisagra).</summary>
        public string Id => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.0}_{1:0.0}", transform.position.x, transform.position.z);
        /// <summary>Las puertas de cristal de la entrada principal nunca son portales: afuera solo hay oscuridad.</summary>
        public bool IsEntranceGlass => name.StartsWith("Door_Glass");
        /// <summary>Centro del hueco de la puerta (cerrada) y dirección perpendicular al muro.</summary>
        public Vector3 Center => transform.position + transform.right * 0.45f;
        public Vector3 Normal => transform.forward;

        void Reset() => prompt = "Abrir";

        void Awake()
        {
            closedRot = transform.localRotation;
            openRot = closedRot * Quaternion.Euler(0f, openAngle, 0f);
        }

        public void SetLocked(bool value) => locked = value;

        public override bool CanInteract(PlayerInteractor who) => !moving;

        protected override bool OnInteract(PlayerInteractor who)
        {
            // En la biblioteca, con el equipo reunido, cualquier puerta lleva al siguiente nivel.
            var levels = LevelManager.Instance;
            if (levels != null && levels.TryUsePortal(this)) return true;

            var lib = AudioService.Lib;
            if (locked)
            {
                GameEvents.RaiseToast(lockedMessage);
                if (lib != null) AudioService.PlaySfx(lib.interact, transform.position, 0.6f, 10f);
                return false;
            }
            StartCoroutine(Swing(!isOpen));
            return true;
        }

        /// <summary>Se abre un instante y se cierra de golpe (el jugador "entró"): precede al cambio de nivel.</summary>
        public IEnumerator PortalSequence()
        {
            moving = true;
            var lib = AudioService.Lib;
            if (!isOpen && lib != null) AudioService.PlaySfx(lib.doorOpen, transform.position, 0.8f, 18f);
            Quaternion start = transform.localRotation;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.45f)
            {
                transform.localRotation = Quaternion.Slerp(start, openRot, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.3f);
            if (lib != null) AudioService.PlaySfx(lib.doorClose, transform.position, 1f, 25f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.14f)
            {
                transform.localRotation = Quaternion.Slerp(openRot, closedRot, t);
                yield return null;
            }
            transform.localRotation = closedRot;
            isOpen = false;
            moving = false;
        }

        IEnumerator Swing(bool open)
        {
            moving = true;
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(open ? lib.doorOpen : lib.doorClose, transform.position, 0.8f, 18f);

            Quaternion from = transform.localRotation, to = open ? openRot : closedRot;
            for (float t = 0f; t < 1f; t += Time.deltaTime / openSeconds)
            {
                transform.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            transform.localRotation = to;
            isOpen = open;
            moving = false;
        }
    }
}
