using System.Collections;
using UnityEngine;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>
    /// Falsa «salida»: parece la salida del edificio, pero al cruzarla el jugador reaparece en un salón al azar
    /// (distorsión estilo Backrooms: los pasillos no llevan a donde deberían).
    /// Elige un destino distinto de los que están cerca de la propia puerta.
    /// </summary>
    public class RandomRoomDoor : Interactable
    {
        [Tooltip("Puntos de destino (uno por salón): su posición es dónde aparece el jugador y su giro en Y, hacia dónde mira.")]
        [SerializeField] Transform[] destinations;
        [Tooltip("Los destinos más cerca que esta distancia (m) de la puerta no se eligen.")]
        [SerializeField] float minDistance = 8f;
        [SerializeField] float fadeSeconds = 0.6f;

        bool busy;

        void Reset() => prompt = "Salir";

        public override bool CanInteract(PlayerInteractor who) => !busy && base.CanInteract(who);

        protected override bool OnInteract(PlayerInteractor who)
        {
            if (destinations == null || destinations.Length == 0) return false;
            StartCoroutine(Routine());
            return true;
        }

        IEnumerator Routine()
        {
            busy = true;
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.doorOpen, transform.position, 0.9f, 20f);

            GameState.PushUiLock(); // el jugador no puede moverse ni interactuar durante el fundido
            yield return ScreenFade.FadeOut(fadeSeconds);

            var dest = PickDestination();
            var player = PlayerRoot.Instance;
            if (player != null && dest != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = dest.position;
                if (cc != null) cc.enabled = true;
                if (player.Look != null) player.Look.SetYaw(dest.eulerAngles.y);
                else player.transform.rotation = Quaternion.Euler(0f, dest.eulerAngles.y, 0f);
            }

            yield return new WaitForSeconds(0.25f);
            yield return ScreenFade.FadeIn(fadeSeconds);
            GameState.PopUiLock();
            busy = false;
        }

        Transform PickDestination()
        {
            var options = new System.Collections.Generic.List<Transform>();
            foreach (var d in destinations)
                if (d != null && Vector3.Distance(d.position, transform.position) >= minDistance) options.Add(d);
            if (options.Count == 0)
                foreach (var d in destinations) if (d != null) options.Add(d);
            return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
        }
    }
}
