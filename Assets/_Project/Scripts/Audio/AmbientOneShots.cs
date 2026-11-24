using UnityEngine;
using Aula0.Core;

namespace Aula0.Audio
{
    /// <summary>
    /// Sonidos sueltos lejanos alrededor del jugador (autos que pasan por una calle que no existe, portazos, golpes metálicos,
    /// ráfagas de viento). Cada grupo tiene sus propios clips, intervalo y distancia, así no depende de la AudioLibrary global.
    /// Usa sus propias fuentes con atenuación lineal: con la logarítmica de <see cref="AudioService"/> un sonido a 50 m
    /// apenas se oiría. Su volumen sigue el volumen de ambiente de las opciones. Pensado para exteriores (Nivel 7).
    /// </summary>
    public class AmbientOneShots : MonoBehaviour
    {
        [System.Serializable]
        public class Group
        {
            public string name = "Grupo";
            public AudioClip[] clips;
            [Tooltip("Segundos entre un sonido y el siguiente.")]
            public Vector2 intervalSeconds = new Vector2(30f, 70f);
            [Tooltip("Distancia al jugador (m).")]
            public Vector2 distance = new Vector2(30f, 60f);
            [Range(0f, 1f)] public float volume = 0.5f;
            [Tooltip("A partir de esta distancia ya no se oye (atenuación lineal).")]
            public float maxDistance = 120f;
            [Range(0f, 0.5f)] public float pitchVariance = 0.08f;
            [Tooltip("Altura del sonido sobre el suelo (m).")]
            public float height = 1f;
            [HideInInspector] public float timer;
        }

        [SerializeField] Group[] groups;
        [SerializeField] int voices = 4;

        AudioSource[] pool;
        int next;

        void Start()
        {
            pool = new AudioSource[Mathf.Max(1, voices)];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject("OneShot_" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.dopplerLevel = 0f;
                src.minDistance = 4f;
                pool[i] = src;
            }
            if (groups == null) return;
            foreach (var g in groups) g.timer = Random.Range(g.intervalSeconds.x, g.intervalSeconds.y) * Random.Range(0.25f, 0.7f);
        }

        void Update()
        {
            if (groups == null || pool == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var g in groups)
            {
                g.timer -= Time.deltaTime;
                if (g.timer > 0f) continue;
                g.timer = Random.Range(g.intervalSeconds.x, g.intervalSeconds.y);
                if (g.clips == null || g.clips.Length == 0) continue;

                Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(g.distance.x, g.distance.y);
                var src = pool[next];
                next = (next + 1) % pool.Length;
                src.transform.position = new Vector3(cam.transform.position.x + dir.x, g.height, cam.transform.position.z + dir.y);
                src.maxDistance = Mathf.Max(g.maxDistance, g.distance.y + 10f);
                src.clip = g.clips[Random.Range(0, g.clips.Length)];
                src.pitch = 1f + Random.Range(-g.pitchVariance, g.pitchVariance);
                src.volume = g.volume * GameSettings.AmbientVolume;
                src.Play();
            }
        }
    }
}
