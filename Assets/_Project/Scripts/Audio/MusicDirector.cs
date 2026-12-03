using UnityEngine;
using UnityEngine.SceneManagement;
using Aula0.AI;
using Aula0.Core;
using Aula0.Levels;

namespace Aula0.Audio
{
    /// <summary>
    /// Música del juego. Se crea sola al arrancar (como <see cref="TeacherAddonBootstrap"/>) y sobrevive a los cambios de
    /// escena, así que no hay que tocar escenas, prefabs ni constructores. Elige la pista por la escena activa con
    /// <see cref="MusicLibrary"/> (vía <c>LevelCatalog.music</c>): menú, biblioteca (hub) o la del nivel. Mientras algún
    /// <see cref="TeacherAI"/> está en persecución, funde a la pista de persecución y, al terminar (con unos segundos de
    /// margen), vuelve a la del nivel. Al ser atrapado se silencia rápido para dejar solo el susto de captura.
    /// Las pistas son 2D y su volumen es: volumen de la pista × volumen de música de las opciones.
    /// </summary>
    public class MusicDirector : MonoBehaviour
    {
        const float CrossfadeSeconds = 2f;
        const float ChaseInSeconds = 0.6f;
        const float ChaseOutSeconds = 3f;
        const float ChaseHoldSeconds = 4f;
        const float CaptureMuteSeconds = 0.35f;
        const float UnmuteSeconds = 1.5f;

        static MusicDirector instance;

        readonly AudioSource[] layers = new AudioSource[2];
        readonly float[] layerFade = new float[2];
        readonly float[] layerVolume = new float[2];
        int activeLayer;

        AudioSource chaseSource;
        float chaseMix;
        float chaseHold;
        float master = 1f;

        static MusicLibrary Library
        {
            get
            {
                var catalog = LevelCatalog.Instance;
                return catalog != null ? catalog.music : null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (instance == null)
            {
                var go = new GameObject("_MusicDirector") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(go);
                instance = go.AddComponent<MusicDirector>();
            }
            instance.SelectFor(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive || instance == null) return;
            instance.SelectFor(scene);
        }

        void Awake()
        {
            for (int i = 0; i < layers.Length; i++) layers[i] = NewSource("Music_" + i);
            chaseSource = NewSource("Music_Chase");
        }

        void OnDestroy() { if (instance == this) instance = null; }

        AudioSource NewSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            src.priority = 0; // la música nunca se queda sin voz por los efectos
            src.volume = 0f;
            return src;
        }

        /// <summary>Elige la pista de la escena: menú, biblioteca o nivel. Sin pista, funde a silencio.</summary>
        void SelectFor(Scene scene)
        {
            var lib = Library;
            AudioClip clip = null;
            float volume = 0f;
            if (lib != null)
            {
                if (scene.name == LevelManager.MainMenuScene) { clip = lib.menu; volume = lib.menuVolume; }
                else
                {
                    var level = FindLevel(scene.name);
                    if (level != null && level.isHub) { clip = lib.hub; volume = lib.hubVolume; }
                    else if (level != null) { clip = lib.ClipFor(level.levelIndex); volume = lib.levelVolume; }
                }
            }

            // Escena nueva: la persecución anterior no sigue (al reintentar tras una captura se recarga el nivel).
            chaseHold = 0f;
            SetBase(clip, volume);
        }

        static LevelDefinition FindLevel(string sceneName)
        {
            var catalog = LevelCatalog.Instance;
            if (catalog == null || catalog.levels == null) return null;
            foreach (var l in catalog.levels)
                if (l != null && l.sceneName == sceneName) return l;
            return null;
        }

        void SetBase(AudioClip clip, float volume)
        {
            var current = layers[activeLayer];
            if (clip != null && current.clip == clip && current.isPlaying)
            {
                layerVolume[activeLayer] = volume; // misma canción (p. ej. reintentar el nivel): sigue sin cortes
                return;
            }
            activeLayer = 1 - activeLayer;
            var next = layers[activeLayer];
            next.Stop();
            next.clip = clip;
            layerVolume[activeLayer] = volume;
            layerFade[activeLayer] = 0f;
            if (clip != null) next.Play();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var lib = Library;

            // Persecución: cualquier hostil (también el guardia del Nivel 7) en estado Chase.
            bool chasing = false;
            for (int i = 0; i < TeacherAI.All.Count; i++)
            {
                var t = TeacherAI.All[i];
                if (t != null && t.State == TeacherState.Chase) { chasing = true; break; }
            }
            if (chasing) chaseHold = ChaseHoldSeconds;
            else chaseHold = Mathf.Max(0f, chaseHold - dt);

            bool hasChaseClip = lib != null && lib.chase != null;
            float chaseTarget = hasChaseClip && (chasing || chaseHold > 0f) ? 1f : 0f;
            chaseMix = Mathf.MoveTowards(chaseMix, chaseTarget, dt / (chaseTarget > chaseMix ? ChaseInSeconds : ChaseOutSeconds));
            if (chaseTarget > 0f && !chaseSource.isPlaying)
            {
                chaseSource.clip = lib.chase;
                chaseSource.time = 0f;
                chaseSource.Play();
            }
            else if (chaseMix <= 0f && chaseSource.isPlaying) chaseSource.Stop();

            // Captura: silencio rápido para que se oiga solo el susto; vuelve con la escena siguiente.
            float masterTarget = GameState.Captured ? 0f : 1f;
            master = Mathf.MoveTowards(master, masterTarget, dt / (masterTarget < master ? CaptureMuteSeconds : UnmuteSeconds));

            float music = GameSettings.MusicVolume * master;
            for (int i = 0; i < layers.Length; i++)
            {
                layerFade[i] = Mathf.MoveTowards(layerFade[i], i == activeLayer ? 1f : 0f, dt / CrossfadeSeconds);
                if (i != activeLayer && layerFade[i] <= 0f && layers[i].isPlaying) layers[i].Stop();
                layers[i].volume = layerVolume[i] * layerFade[i] * (1f - chaseMix) * music;
            }
            chaseSource.volume = (lib != null ? lib.chaseVolume : 0f) * chaseMix * music;
        }
    }
}
