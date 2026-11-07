using UnityEngine;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Base de todo lo que el jugador puede usar con E (notas, puertas, objetos, escondites, torniquete...).
    /// Un único sistema extensible: las subclases solo implementan <see cref="OnInteract"/>.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] protected string prompt = "Interactuar";
        [Tooltip("Objetivo de misión que se completa al interactuar con éxito (vacío = ninguno).")]
        [SerializeField] protected string completesObjectiveId;
        [Tooltip("Solo se puede usar mientras la linterna lo ilumina (pistas ocultas).")]
        [SerializeField] protected bool requiresFlashlight;
        [SerializeField] protected bool singleUse;

        bool used;
        Collider focusCollider;

        public virtual string Prompt => prompt;
        public bool RequiresFlashlight => requiresFlashlight;

        /// <summary>Punto que debe iluminar la linterna para revelar la pista.</summary>
        public Vector3 FocusPoint
        {
            get
            {
                if (focusCollider == null) focusCollider = GetComponentInChildren<Collider>();
                return focusCollider != null ? focusCollider.bounds.center : transform.position;
            }
        }

        public virtual bool CanInteract(PlayerInteractor who)
        {
            if (singleUse && used) return false;
            if (requiresFlashlight)
            {
                var flash = Flashlight.Instance;
                if (flash == null || !flash.Illuminates(FocusPoint)) return false;
            }
            return true;
        }

        public void Interact(PlayerInteractor who)
        {
            if (!CanInteract(who)) return;
            if (!OnInteract(who)) return;
            used = true;
            if (!string.IsNullOrEmpty(completesObjectiveId) && MissionManager.Instance != null)
                MissionManager.Instance.Complete(completesObjectiveId);
        }

        /// <returns>true si la interacción tuvo éxito (cuenta como usada y completa el objetivo).</returns>
        protected abstract bool OnInteract(PlayerInteractor who);
    }
}
