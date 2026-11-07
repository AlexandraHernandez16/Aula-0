using System.Collections;
using UnityEngine;
using Aula0.Core;
using Aula0.Interaction;

namespace Aula0.Player
{
    /// <summary>
    /// Estado "escondido": el jugador se coloca en el escondite, pierde el movimiento, la mirada queda limitada
    /// y los profesores no pueden verlo. Al salir hay 0.5 s de vulnerabilidad (animación de salida).
    /// </summary>
    public class PlayerHide : MonoBehaviour
    {
        const float EnterSeconds = 0.45f;
        const float ExitSeconds = 0.5f;

        CharacterController controller;
        PlayerLook look;
        bool transitioning;

        public HideSpot Spot { get; private set; }
        /// <summary>Indetectable para la IA.</summary>
        public bool IsHidden { get; private set; }
        /// <summary>Sin control del jugador (escondido o en transición de entrada/salida).</summary>
        public bool IsBusy => IsHidden || transitioning;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            look = GetComponent<PlayerLook>();
        }

        public bool Enter(HideSpot spot)
        {
            if (IsBusy || GameState.Captured || spot == null || spot.HidePoint == null) return false;
            StartCoroutine(EnterRoutine(spot));
            return true;
        }

        public void Exit()
        {
            if (!IsHidden || transitioning || GameState.Captured) return;
            StartCoroutine(ExitRoutine());
        }

        /// <summary>Saca al jugador del escondite de golpe (captura, reinicio).</summary>
        public void ForceRelease()
        {
            StopAllCoroutines();
            transitioning = false;
            IsHidden = false;
            if (Spot != null) Spot.Occupied = false;
            if (controller != null) controller.enabled = true;
            if (look != null) { look.ClearLookLimit(); look.SetEyeHeightOverride(null); }
        }

        IEnumerator EnterRoutine(HideSpot spot)
        {
            Spot = spot;
            spot.Occupied = true;
            IsHidden = true; // indetectable desde el primer instante
            transitioning = true;
            controller.enabled = false;

            Vector3 startPos = transform.position;
            Vector3 endPos = spot.HidePoint.position;
            float startYaw = transform.eulerAngles.y;
            float endYaw = spot.HidePoint.eulerAngles.y;

            look.SetEyeHeightOverride(spot.CameraHeight);
            for (float t = 0f; t < 1f; t += Time.deltaTime / EnterSeconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(startPos, endPos, k);
                look.SetYaw(Mathf.LerpAngle(startYaw, endYaw, k));
                yield return null;
            }
            transform.position = endPos;
            look.SetYaw(endYaw);
            look.SetLookLimit(endYaw, spot.LookRange);
            transitioning = false;
        }

        IEnumerator ExitRoutine()
        {
            transitioning = true;
            IsHidden = false; // vulnerable mientras sale
            look.ClearLookLimit();

            Vector3 startPos = transform.position;
            Vector3 endPos = Spot.ExitPoint != null ? Spot.ExitPoint.position : startPos;
            for (float t = 0f; t < 1f; t += Time.deltaTime / ExitSeconds)
            {
                transform.position = Vector3.Lerp(startPos, endPos, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            transform.position = endPos;
            look.SetEyeHeightOverride(null);
            controller.enabled = true;
            Spot.Occupied = false;
            transitioning = false;
        }
    }
}
