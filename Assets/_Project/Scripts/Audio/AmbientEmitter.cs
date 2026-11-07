using UnityEngine;
using Aula0.Core;

namespace Aula0.Audio
{
    /// <summary>
    /// Sonido ambiental en bucle (zumbido de lámparas, ventiladores, ruido eléctrico, tono de sala).
    /// Es 3D salvo que spatialBlend sea 0. Su volumen depende del volumen de ambiente de las opciones.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmbientEmitter : MonoBehaviour
    {
        [SerializeField] AudioClip clip;
        [SerializeField, Range(0f, 1f)] float volume = 0.4f;
        [SerializeField] float minDistance = 2f;
        [SerializeField] float maxDistance = 12f;
        [SerializeField, Range(0f, 1f)] float spatialBlend = 1f;
        [SerializeField] float pitchJitter = 0.03f;

        AudioSource source;

        public void Configure(AudioClip newClip, float newVolume, float min, float max, float blend)
        {
            clip = newClip; volume = newVolume; minDistance = min; maxDistance = max; spatialBlend = blend;
        }

        void Start()
        {
            source = GetComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            ApplyVolume();
            GameSettings.Changed += ApplyVolume;
            if (clip != null)
            {
                source.time = Random.Range(0f, clip.length * 0.95f);
                source.Play();
            }
        }

        void OnDestroy() => GameSettings.Changed -= ApplyVolume;

        void ApplyVolume()
        {
            if (source != null) source.volume = volume * GameSettings.AmbientVolume;
        }
    }
}
