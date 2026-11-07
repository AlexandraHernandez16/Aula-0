using UnityEngine;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Raycast desde la cámara: detecta el <see cref="Interactable"/> enfocado y lo activa con E / A.
    /// Si el rayo exacto no encuentra nada, un barrido con un radio pequeño ayuda a apuntar a objetos chicos
    /// (hojas, la cámara, la linterna) apoyados sobre mesas o suelo, sin permitir atravesar paredes.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] float maxDistance = 2.4f;
        [Tooltip("Radio del barrido de ayuda para objetos pequeños (m).")]
        [SerializeField] float assistRadius = 0.12f;

        static readonly RaycastHit[] sweepBuffer = new RaycastHit[32];
        PlayerRoot root;

        public Interactable Target { get; private set; }
        public PlayerRoot Root => root != null ? root : (root = GetComponent<PlayerRoot>());

        void Update()
        {
            var hide = Root.Hide;
            Target = null;

            if (!GameState.PlayerControl) return;

            if (hide != null && hide.IsHidden)
            {
                if (PlayerInput.InteractPressed) hide.Exit();
                return;
            }
            if (hide != null && hide.IsBusy) return;

            var cam = Root.Look != null ? Root.Look.Camera : null;
            if (cam == null) return;

            Vector3 origin = cam.transform.position, dir = cam.transform.forward;
            bool hitSomething = RaycastUtil.Raycast(origin, dir, maxDistance, out RaycastHit hit, transform);
            if (hitSomething)
            {
                var candidate = hit.collider.GetComponentInParent<Interactable>();
                if (candidate != null && candidate.enabled && candidate.CanInteract(this)) Target = candidate;
            }

            if (Target == null) Target = SweepAssist(origin, dir, hitSomething ? hit.distance : maxDistance);

            // Si en este mismo fotograma se acaba de cerrar un panel con E/A, esa pulsación ya se gastó (evita reabrir la nota).
            if (Target != null && PlayerInput.InteractPressed && Time.frameCount != GameState.UiUnlockedFrame) Target.Interact(this);
        }

        /// <summary>Busca un interactuable cerca del rayo, pero nunca detrás de lo que bloquea la vista.</summary>
        Interactable SweepAssist(Vector3 origin, Vector3 dir, float blockerDistance)
        {
            int n = Physics.SphereCastNonAlloc(origin, assistRadius, dir, sweepBuffer, maxDistance, ~0, QueryTriggerInteraction.Ignore);
            Interactable best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = sweepBuffer[i];
                if (h.collider.transform.IsChildOf(transform) || h.distance > blockerDistance + 0.25f) continue;
                var c = h.collider.GetComponentInParent<Interactable>();
                if (c == null || !c.enabled || !c.CanInteract(this)) continue;
                if (h.distance < bestDistance) { best = c; bestDistance = h.distance; }
            }
            return best;
        }
    }
}
