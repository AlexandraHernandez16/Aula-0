using UnityEngine;
using Aula0.Audio;
using Aula0.Core;

namespace Aula0.Player
{
    /// <summary>Pasos del jugador por distancia recorrida, con variación según la superficie (mármol, alfombra, loseta).</summary>
    public class PlayerFootsteps : MonoBehaviour
    {
        [SerializeField] float walkStride = 0.78f;
        [SerializeField] float runStride = 1.05f;
        [SerializeField] float crouchStride = 0.6f;

        PlayerMotor motor;
        float travelled;

        void Awake() => motor = GetComponent<PlayerMotor>();

        void Update()
        {
            var lib = AudioService.Lib;
            if (lib == null || motor == null || !motor.Controller.enabled || !motor.IsMoving || !motor.Controller.isGrounded) return;

            travelled += motor.Speed * Time.deltaTime;
            float stride = motor.IsRunning ? runStride : motor.IsCrouching ? crouchStride : walkStride;
            if (travelled < stride) return;
            travelled = 0f;

            AudioClip[] clips = lib.footstepsMarble;
            if (RaycastUtil.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 1f, out RaycastHit hit, transform))
            {
                var tag = hit.collider.GetComponentInParent<SurfaceTag>();
                if (tag != null)
                {
                    if (tag.footstepOverride != null && tag.footstepOverride.Length > 0) clips = tag.footstepOverride;
                    else clips = tag.kind == SurfaceTag.Kind.Carpet ? lib.footstepsCarpet : tag.kind == SurfaceTag.Kind.Tile ? lib.footstepsTile : lib.footstepsMarble;
                }
            }

            float volume = motor.IsRunning ? 0.9f : motor.IsCrouching ? 0.25f : 0.5f;
            AudioService.PlaySfx(clips, transform.position, volume, 18f);
        }
    }
}
