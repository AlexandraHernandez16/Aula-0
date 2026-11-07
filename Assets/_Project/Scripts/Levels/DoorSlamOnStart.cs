using System.Collections;
using UnityEngine;
using Aula0.Audio;
using Aula0.Core;

namespace Aula0.Levels
{
    /// <summary>
    /// Al empezar el nivel, cuando el jugador recupera el control, suena la puerta cerrándose a sus espaldas:
    /// la puerta por la que entró ya no está.
    /// </summary>
    public class DoorSlamOnStart : MonoBehaviour
    {
        [SerializeField] float delay = 0.5f;

        IEnumerator Start()
        {
            // Espera a que termine la pantalla de instrucciones.
            yield return new WaitForSecondsRealtime(0.1f);
            while (!GameState.PlayerControl) yield return null;
            yield return new WaitForSeconds(delay);
            var lib = AudioService.Lib;
            if (lib != null) AudioService.PlaySfx(lib.doorClose, transform.position, 1f, 30f, 0.02f, 0.8f);
        }
    }
}
