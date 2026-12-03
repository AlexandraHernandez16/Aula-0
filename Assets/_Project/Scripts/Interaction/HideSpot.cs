using UnityEngine;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>Escondite (bajo una mesa, dentro de un casillero, tras un carrito). E para entrar y E para salir.</summary>
    public class HideSpot : Interactable
    {
        [Tooltip("Dónde queda el jugador (pies) y hacia dónde mira.")]
        [SerializeField] Transform hidePoint;
        [Tooltip("Dónde aparece el jugador al salir.")]
        [SerializeField] Transform exitPoint;
        [SerializeField] float cameraHeight = 0.55f;
        [Tooltip("Sin uso desde 2026-12-03: todos los escondites permiten girar 360° (PlayerHide). Se conserva porque los constructores lo escriben.")]
        [SerializeField] float lookRange = 60f;
        [SerializeField] bool available = true;

        public Transform HidePoint => hidePoint;
        public Transform ExitPoint => exitPoint;
        public float CameraHeight => cameraHeight;
        public float LookRange => lookRange;
        public bool Occupied { get; set; }

        void Reset() => prompt = "Esconderse";

        public override bool CanInteract(PlayerInteractor who)
        {
            if (!available || Occupied || GameState.Captured) return false;
            return base.CanInteract(who);
        }

        protected override bool OnInteract(PlayerInteractor who)
        {
            var hide = who.Root.Hide;
            if (hide == null) return false;

            if (TeacherAI.IsChasingWithSight)
            {
                GameEvents.RaiseToast("No puedes esconderte: te está viendo.");
                return false;
            }

            if (!hide.Enter(this)) return false;
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.hideEnter, transform.position, 0.5f, 8f);
            return true;
        }
    }
}
