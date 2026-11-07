using UnityEngine;
using Aula0.Core;

namespace Aula0.Audio
{
    /// <summary>
    /// Punto único para reproducir efectos 3D con un pool de AudioSources. Aplica el volumen de efectos de las opciones.
    /// Los sonidos ambientales viven aparte (<see cref="AmbientEmitter"/>) con su propio volumen: es la separación
    /// ambiente / efectos pedida, resuelta por código hasta que exista un AudioMixer.
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        static AudioService instance;

        [SerializeField] AudioLibrary library;
        [SerializeField] int poolSize = 16;

        AudioSource[] pool;
        int next;

        public static AudioLibrary Lib => instance != null ? instance.library : null;

        void Awake()
        {
            instance = this;
            pool = new AudioSource[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("Sfx_" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.dopplerLevel = 0f;
                pool[i] = src;
            }
        }

        void OnDestroy() { if (instance == this) instance = null; }

        public static void PlaySfx(AudioClip[] clips, Vector3 position, float volume = 1f, float maxDistance = 25f, float pitchVariance = 0.06f)
        {
            if (instance == null || clips == null || clips.Length == 0) return;
            instance.Play(clips[Random.Range(0, clips.Length)], position, volume, maxDistance, pitchVariance, 1f);
        }

        public static void PlaySfx(AudioClip[] clips, Vector3 position, float volume, float maxDistance, float pitchVariance, float basePitch)
        {
            if (instance == null || clips == null || clips.Length == 0) return;
            instance.Play(clips[Random.Range(0, clips.Length)], position, volume, maxDistance, pitchVariance, basePitch);
        }

        /// <summary>Efecto sin posición (interfaz, captura).</summary>
        public static void Play2D(AudioClip[] clips, float volume = 1f)
        {
            if (instance == null || clips == null || clips.Length == 0) return;
            var src = instance.NextSource();
            src.transform.position = Vector3.zero;
            src.spatialBlend = 0f;
            src.clip = clips[Random.Range(0, clips.Length)];
            src.volume = volume * GameSettings.SfxVolume;
            src.pitch = 1f;
            src.Play();
        }

        void Play(AudioClip clip, Vector3 position, float volume, float maxDistance, float pitchVariance, float basePitch)
        {
            if (clip == null) return;
            var src = NextSource();
            src.transform.position = position;
            src.spatialBlend = 1f;
            src.minDistance = 1.5f;
            src.maxDistance = maxDistance;
            src.clip = clip;
            src.volume = volume * GameSettings.SfxVolume;
            src.pitch = basePitch * (1f + Random.Range(-pitchVariance, pitchVariance));
            src.Play();
        }

        AudioSource NextSource()
        {
            for (int i = 0; i < pool.Length; i++)
            {
                var candidate = pool[(next + i) % pool.Length];
                if (!candidate.isPlaying) { next = (next + i + 1) % pool.Length; return candidate; }
            }
            var s = pool[next];
            next = (next + 1) % pool.Length;
            return s;
        }
    }
}
