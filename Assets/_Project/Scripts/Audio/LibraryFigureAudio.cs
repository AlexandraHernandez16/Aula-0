using System.Collections.Generic;
using UnityEngine;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.Audio
{
    /// <summary>
    /// Sonido de las figuras de la biblioteca: un dron grave que crece al acercarse a la figura más próxima, cortado por
    /// silencios largos, y un crujido cuando una figura se movió o giró sin que el jugador la viera. Sin voces ni susurros
    /// (GDD §23). El dron se sintetiza al arrancar: no usa assets.
    /// </summary>
    public class LibraryFigureAudio : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float droneVolume = 0.35f;
        [Tooltip("Distancia (m) a la que el dron se oye completo.")]
        [SerializeField] float fullDistance = 2.5f;
        [Tooltip("Distancia (m) a partir de la cual el dron ya no se oye.")]
        [SerializeField] float silentDistance = 9f;
        [Tooltip("Segundos que suena el dron antes de un silencio (mín., máx.).")]
        [SerializeField] Vector2 soundSeconds = new Vector2(14f, 32f);
        [Tooltip("Segundos de silencio (mín., máx.).")]
        [SerializeField] Vector2 silenceSeconds = new Vector2(6f, 16f);
        [SerializeField, Range(0f, 1f)] float creakVolume = 0.45f;
        [SerializeField] float creakCooldown = 5f;

        static AudioClip droneClip;

        readonly List<Transform> figures = new List<Transform>();
        readonly List<Pose> lastPose = new List<Pose>();
        AudioSource drone;
        float gate = 1f, phaseTimer, creakTimer;
        bool silent;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => droneClip = null;

        /// <summary>Figuras activas que se vigilan (las pasa <c>LibraryFigureSpawner</c>).</summary>
        public void Track(IReadOnlyList<GameObject> active)
        {
            figures.Clear();
            lastPose.Clear();
            foreach (var f in active)
            {
                if (f == null) continue;
                figures.Add(f.transform);
                lastPose.Add(new Pose(f.transform.position, f.transform.rotation));
            }
            phaseTimer = Random.Range(soundSeconds.x, soundSeconds.y);
        }

        void Start()
        {
            var go = new GameObject("FigureDrone");
            go.transform.SetParent(transform, false);
            drone = go.AddComponent<AudioSource>();
            drone.clip = DroneClip();
            drone.loop = true;
            drone.playOnAwake = false;
            drone.spatialBlend = 0.65f; // se ubica, pero sin desaparecer del todo al girar la cabeza
            drone.rolloffMode = AudioRolloffMode.Linear;
            drone.minDistance = 1f;
            drone.maxDistance = silentDistance + 4f;
            drone.dopplerLevel = 0f;
            drone.volume = 0f;
            drone.Play();
        }

        void Update()
        {
            if (drone == null || figures.Count == 0) return;
            var player = PlayerRoot.Instance;
            if (player == null) return;

            // Figura más cercana: el dron sale de ella.
            Transform nearest = null;
            float best = float.MaxValue;
            foreach (var f in figures)
            {
                if (f == null || !f.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(f.position, player.transform.position);
                if (d < best) { best = d; nearest = f; }
            }
            if (nearest == null) { drone.volume = 0f; return; }
            drone.transform.position = nearest.position + Vector3.up * 1.6f;

            // Alternancia sonido / silencio, con fundidos lentos.
            phaseTimer -= Time.deltaTime;
            if (phaseTimer <= 0f)
            {
                silent = !silent;
                phaseTimer = silent ? Random.Range(silenceSeconds.x, silenceSeconds.y) : Random.Range(soundSeconds.x, soundSeconds.y);
            }
            gate = Mathf.MoveTowards(gate, silent ? 0f : 1f, Time.deltaTime / 2.5f);

            float proximity = 1f - Mathf.InverseLerp(fullDistance, silentDistance, best);
            drone.volume = droneVolume * proximity * proximity * gate * GameSettings.AmbientVolume;

            // Crujido cuando una figura cambió de pose a escondidas.
            creakTimer -= Time.deltaTime;
            for (int i = 0; i < figures.Count; i++)
            {
                var f = figures[i];
                if (f == null) continue;
                var prev = lastPose[i];
                bool moved = (f.position - prev.position).sqrMagnitude > 0.04f || Quaternion.Angle(f.rotation, prev.rotation) > 20f;
                if (!moved) continue;
                lastPose[i] = new Pose(f.position, f.rotation);
                if (creakTimer > 0f) continue;
                var lib = AudioService.Lib;
                if (lib != null && lib.buildingCreaks != null && lib.buildingCreaks.Length > 0)
                    AudioService.PlaySfx(lib.buildingCreaks, f.position + Vector3.up * 1.2f, creakVolume, 14f, 0.12f, 0.8f);
                creakTimer = creakCooldown;
            }
        }

        /// <summary>
        /// Dron de 6 s que encaja en bucle: dos senos graves casi iguales (batido lento), un armónico apagado y un pulso de
        /// amplitud. Todas las frecuencias completan ciclos enteros en 6 s, así que el bucle no hace clic.
        /// </summary>
        static AudioClip DroneClip()
        {
            if (droneClip != null) return droneClip;
            const int rate = 22050;
            const float seconds = 6f;
            int n = (int)(rate * seconds);
            var data = new float[n];
            var rng = new System.Random(1701);
            float noise = 0f;
            int fade = rate / 4; // el rumor (lo único que no es periódico) entra y sale en 0.25 s para que el bucle no salte
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float a = Mathf.Sin(2f * Mathf.PI * 41f * t);
                float b = Mathf.Sin(2f * Mathf.PI * (41f + 1f / 3f) * t);   // batido de 1/3 Hz (2 ciclos en 6 s)
                float c = Mathf.Sin(2f * Mathf.PI * 123f * t) * 0.18f;
                float pulse = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * (1f / 6f) * t);
                noise = noise * 0.995f + ((float)rng.NextDouble() * 2f - 1f) * 0.005f; // rumor grave
                float window = Mathf.Clamp01(Mathf.Min(i, n - 1 - i) / (float)fade);
                data[i] = ((a + b) * 0.32f + c + noise * 2.2f * window) * pulse;
            }
            droneClip = AudioClip.Create("L01_Figura_Dron", n, 1, rate, false);
            droneClip.SetData(data, 0);
            return droneClip;
        }
    }
}
