using UnityEngine;

namespace Aula0.Audio
{
    /// <summary>
    /// Catálogo de clips (SOLO efectos y ambiente diegético, nunca música). Cualquier campo vacío es seguro:
    /// el juego funciona aunque falten los recursos definitivos.
    /// </summary>
    [CreateAssetMenu(menuName = "Aula 0/Biblioteca de audio", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Pasos")]
        public AudioClip[] footstepsMarble;
        public AudioClip[] footstepsCarpet;
        public AudioClip[] footstepsTile;
        public AudioClip[] teacherSteps;

        [Header("Interacción")]
        public AudioClip[] doorOpen;
        public AudioClip[] doorClose;
        public AudioClip[] interact;
        public AudioClip[] pickup;
        public AudioClip[] flashlightOn;
        public AudioClip[] flashlightOff;
        public AudioClip[] turnstile;
        public AudioClip[] hideEnter;
        public AudioClip[] capture;
        public AudioClip[] cameraOn;
        public AudioClip[] cameraOff;

        [Header("Ambiente")]
        public AudioClip[] flickerBuzz;
        public AudioClip[] buildingCreaks;
        public AudioClip fluorescentHum;
        public AudioClip electricNoise;
        public AudioClip roomTone;
        public AudioClip fanHum;
        [Tooltip("Siseo de cinta en bucle mientras la cámara está activa.")]
        public AudioClip vhsHiss;
    }
}
