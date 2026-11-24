using System.Collections;
using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>
    /// Faros y calaveras de un auto del estacionamiento (Nivel 7). Los faros se encienden por código (secuencia de salida)
    /// cambiando el material de su parte de la malla y activando el haz (conos de luz, halos y una luz real). Las calaveras
    /// pueden empezar encendidas: autos sin conductor con las luces traseras prendidas.
    /// </summary>
    public class CarLights : MonoBehaviour
    {
        [SerializeField] Renderer body;
        [Tooltip("Índice del material de los faros en la malla del auto.")]
        [SerializeField] int headlightSlot = 5;
        [Tooltip("Índice del material de las calaveras en la malla del auto.")]
        [SerializeField] int taillightSlot = 6;
        [SerializeField] Material headlightOn;
        [SerializeField] Material headlightOff;
        [SerializeField] Material taillightOn;
        [SerializeField] Material taillightOff;
        [Tooltip("Haz de los faros (conos, halos y luz). Empieza inactivo.")]
        [SerializeField] GameObject beam;
        [Tooltip("Punto al frente del auto, a la altura de los faros.")]
        [SerializeField] Transform front;
        [SerializeField] bool taillightsOnAtStart;

        bool initialized;

        public bool HeadlightsOn { get; private set; }
        public bool TaillightsOn { get; private set; }
        public Vector3 FrontPoint => front != null ? front.position : transform.position + transform.forward * 2.2f;
        public Vector3 Forward => transform.forward;

        void Start()
        {
            if (initialized) return; // ya lo configuró ParkingWorld al sacarlo de la reserva
            SetTaillights(taillightsOnAtStart);
            if (beam != null && !HeadlightsOn) beam.SetActive(false);
        }

        /// <summary>
        /// Estado inmediato al reciclar el auto (estacionamiento infinito): corta cualquier parpadeo en curso y deja las
        /// calaveras y los faros como se pide.
        /// </summary>
        public void ResetState(bool taillights, bool headlights)
        {
            initialized = true;
            StopAllCoroutines();
            SetTaillights(taillights);
            SetHeadlights(headlights);
        }

        /// <summary>Enciende los faros con el parpadeo del relevador (la corrutina vive en el propio auto).</summary>
        public void TurnOn()
        {
            if (HeadlightsOn) return;
            if (isActiveAndEnabled) StartCoroutine(FlickerOn());
            else SetHeadlights(true);
        }

        public void SetHeadlights(bool on)
        {
            HeadlightsOn = on;
            SetSlot(headlightSlot, on ? headlightOn : headlightOff);
            if (beam != null) beam.SetActive(on);
        }

        public void SetTaillights(bool on)
        {
            TaillightsOn = on;
            SetSlot(taillightSlot, on ? taillightOn : taillightOff);
        }

        /// <summary>Encendido con un par de parpadeos, como un relevador que duda.</summary>
        public IEnumerator FlickerOn()
        {
            HeadlightsOn = true;
            float[] pattern = { 0.06f, 0.09f, 0.05f, 0.16f };
            bool on = true;
            foreach (float wait in pattern)
            {
                SetSlot(headlightSlot, on ? headlightOn : headlightOff);
                if (beam != null) beam.SetActive(on);
                yield return new WaitForSeconds(wait);
                on = !on;
            }
            SetHeadlights(true);
        }

        void SetSlot(int slot, Material material)
        {
            if (body == null || material == null) return;
            var mats = body.sharedMaterials;
            if (slot < 0 || slot >= mats.Length || mats[slot] == material) return;
            mats[slot] = material;
            body.sharedMaterials = mats;
        }
    }
}
