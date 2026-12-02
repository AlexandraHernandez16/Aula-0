using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aula0.Core;
using Aula0.Interaction;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Un LevelManager por escena de nivel: arranca la misión, autoguarda, resuelve el avance y el reinicio tras una captura.
    ///
    /// Flujo de niveles:
    ///  - La biblioteca (Nivel 1, <see cref="LevelDefinition.isHub"/>) es el punto de encuentro. Al reunir el equipo, CUALQUIER
    ///    puerta se convierte en un portal: se cierra sola y empieza el siguiente nivel.
    ///  - Los niveles con <see cref="LevelDefinition.returnsToHub"/> (Nivel 2 en adelante) terminan devolviendo al jugador a
    ///    la misma sala de la biblioteca por la que entró, y desde ahí cualquier puerta lleva al nivel siguiente.
    /// Reutilizable en todos los niveles.
    /// </summary>
    [DefaultExecutionOrder(-900)] // antes que ItemSpawner (-500) y que el resto de sistemas
    public class LevelManager : MonoBehaviour
    {
        public const string MainMenuScene = "MainMenu";

        public static LevelManager Instance { get; private set; }

        [SerializeField] LevelDefinition level;
        [Tooltip("Termina el nivel automáticamente al completar la misión (no aplica a la biblioteca: allí manda la puerta).")]
        [SerializeField] bool completeWhenMissionEnds;
        [SerializeField] float completionDelay = 3.5f;

        public LevelDefinition Level => level;
        public bool LevelFinished { get; private set; }

        /// <summary>La biblioteca ya se resolvió en esta partida (el jugador vuelve de otro nivel o ya lo cruzó).</summary>
        public bool HubResolved { get; private set; }
        /// <summary>No mostrar las instrucciones al entrar (p. ej. al volver a la biblioteca).</summary>
        public bool SkipBriefing => HubResolved;
        /// <summary>Las puertas de la biblioteca ya llevan al siguiente nivel.</summary>
        public bool PortalsOpen => level != null && level.isHub &&
            (HubResolved || (MissionManager.Instance != null && MissionManager.Instance.IsMissionComplete));

        bool busy;

        void Awake()
        {
            Instance = this;
            GameState.ResetForScene();
            AudioListener.pause = false;
            GameSettings.ApplyAtStartup();
            if (level != null && level.isHub) HubResolved = SaveSystem.Data.levelsCompleted >= level.levelIndex;
            if (level != null && !level.isHub && level.levelIndex > 1)
            {
                // Garantiza que al probar directamente un nivel avanzado (como Nivel 5 CECADEC),
                // el jugador cuente con su equipo base (cámara, linterna y hoja de no adeudo).
                SaveSystem.AddItem("camera");
                SaveSystem.AddItem("flashlight");
                SaveSystem.AddItem("no_adeudo");
            }
        }

        void Start()
        {
            // El velo del fundido vive fuera de la escena. Si quien cargó esta escena pidió fundido, se hace; si no, se quita
            // cualquier velo que haya quedado de la escena anterior (fundido interrumpido por una captura, una escena que no
            // llegó a consumirlo...). Antes de la comprobación de "level": también aplica a una escena sin LevelDefinition.
            if (ScreenFade.ConsumeFadeIn()) StartCoroutine(ScreenFade.FadeIn(1.1f));
            else ScreenFade.Clear();

            if (level == null) return;
            SaveSystem.SetCurrentLevel(level.levelIndex);

            // Biblioteca: restablece lo que otros niveles pueden dejar alterado al volver (color de la linterna, ambiente).
            // Normalmente viene en la escena (objeto _LibraryFigures); si no, se añade aquí y toma la primera visita como referencia.
            if (level.isHub && FindAnyObjectByType<LibraryLookGuard>() == null) gameObject.AddComponent<LibraryLookGuard>();

            var mm = MissionManager.Instance;
            if (mm != null && level.mission != null)
            {
                mm.StartMission(level.mission, HubResolved);
                if (level.isHub) mm.MissionCompleted += OnHubMissionCompleted;
                else if (completeWhenMissionEnds) mm.MissionCompleted += OnMissionCompleted;
            }

            if (HubResolved && SaveSystem.Data.returnFromLevel > 0) PlaceAtReturnDoor();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.MissionCompleted -= OnMissionCompleted;
                MissionManager.Instance.MissionCompleted -= OnHubMissionCompleted;
            }
        }

        void OnMissionCompleted(MissionDefinition mission) => StartCoroutine(CompleteAfterDelay());

        void OnHubMissionCompleted(MissionDefinition mission) =>
            GameEvents.RaiseToast("Ya tienes todo. Abre cualquier puerta.");

        IEnumerator CompleteAfterDelay()
        {
            yield return new WaitForSeconds(completionDelay);
            CompleteLevel();
        }

        // ---------- Biblioteca: puertas como portales ----------

        /// <summary>Llamado por <see cref="DoorInteractable"/>. Devuelve true si la puerta se usó como portal.</summary>
        public bool TryUsePortal(DoorInteractable door)
        {
            if (level == null || !level.isHub || LevelFinished || busy) return false;
            if (!PortalsOpen || door.IsEntranceGlass) return false;
            StartCoroutine(PortalRoutine(door));
            return true;
        }

        IEnumerator PortalRoutine(DoorInteractable door)
        {
            busy = true;
            int target = Mathf.Max(level.levelIndex, SaveSystem.Data.levelsCompleted) + 1;
            int completed = Mathf.Max(level.levelIndex, SaveSystem.Data.levelsCompleted);
            SaveSystem.EnterLevelThrough(door.Id, level.levelIndex);

            FreezePlayer();
            // La puerta se abre un instante y se cierra de golpe a espaldas del jugador.
            yield return door.PortalSequence();
            yield return ScreenFade.FadeOut(0.7f);
            yield return GoToLevel(target, completed);
        }

        /// <summary>Carga el nivel pedido o, si todavía no existe, busca el siguiente nivel construido en el catálogo.</summary>
        IEnumerator GoToLevel(int targetIndex, int completedIndex)
        {
            var catalog = LevelCatalog.Instance;
            var next = catalog != null ? catalog.Get(targetIndex) : null;
            if (next == null || string.IsNullOrEmpty(next.sceneName) || !Application.CanStreamedLevelBeLoaded(next.sceneName))
            {
                if (catalog != null && catalog.levels != null)
                {
                    for (int idx = targetIndex + 1; idx <= catalog.levels.Length; idx++)
                    {
                        var candidate = catalog.Get(idx);
                        if (candidate != null && !string.IsNullOrEmpty(candidate.sceneName) && Application.CanStreamedLevelBeLoaded(candidate.sceneName))
                        {
                            next = candidate;
                            break;
                        }
                    }
                }
            }
            if (next != null && !string.IsNullOrEmpty(next.sceneName) && Application.CanStreamedLevelBeLoaded(next.sceneName))
            {
                ScreenFade.RequestFadeIn();
                SceneManager.LoadScene(next.sceneName);
                yield break;
            }

            // Transición provisional: el siguiente nivel todavía no está construido.
            LevelFinished = true;
            var done = catalog != null ? catalog.Get(completedIndex) : null;
            string title = next != null ? $"Nivel {next.levelIndex}: {next.displayName}" : "Fin de la demostración";
            string message = done != null && !string.IsNullOrEmpty(done.completionMessage) ? done.completionMessage : "Este nivel todavía no está disponible.";
            GameEvents.RaiseLevelTransition(title, message);
            yield return ScreenFade.FadeIn(0.5f);
        }

        /// <summary>
        /// Al volver de otro nivel el jugador reaparece en el punto de regreso del nivel (la recepción de la biblioteca) o, si el
        /// nivel no define uno, dentro de la sala cuya puerta cruzó.
        /// </summary>
        void PlaceAtReturnDoor()
        {
            var player = PlayerRoot.Instance;
            if (player == null) return;

            if (level.hasReturnPoint)
            {
                if (TryFindClearSpot(level.returnPoint, out Vector3 point)) Teleport(player, point, level.returnYaw);
                else Debug.LogWarning("[LevelManager] El punto de regreso del nivel está ocupado o sin suelo; el jugador aparece en el punto de inicio.");
                return;
            }

            string id = SaveSystem.Data.lastDoorId;
            if (string.IsNullOrEmpty(id)) return;
            DoorInteractable found = null;
            foreach (var d in FindObjectsByType<DoorInteractable>()) if (d.Id == id) { found = d; break; }
            if (found == null) return;

            if (TryFindReturnSpot(found, out Vector3 spot, out float yaw)) Teleport(player, spot, yaw);
            else Debug.LogWarning("[LevelManager] No se encontró un hueco libre junto a la puerta " + id + "; el jugador aparece en el punto de inicio.");
        }

        /// <summary>Busca un hueco libre (sin colisiones y con suelo) en el punto o, si está ocupado, en sus alrededores.</summary>
        public static bool TryFindClearSpot(Vector3 around, out Vector3 spot)
        {
            Physics.SyncTransforms();
            for (float radius = 0f; radius <= 2.5f; radius += 0.5f)
            {
                int steps = radius < 0.01f ? 1 : 8;
                for (int i = 0; i < steps; i++)
                {
                    Vector3 p = around + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * radius;
                    if (Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.5f, 0.32f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    spot = p;
                    return true;
                }
            }
            spot = Vector3.zero;
            return false;
        }

        /// <summary>
        /// Busca dónde dejar al jugador al volver por una puerta: primero dentro de la sala (el lado más cerrado, porque las salas
        /// son pequeñas y la biblioteca es un espacio abierto) y, si está lleno de muebles, fuera. En cada lado prueba varias
        /// distancias y desplazamientos laterales hasta encontrar un hueco libre, con suelo y sin paredes de por medio.
        /// </summary>
        public static bool TryFindReturnSpot(DoorInteractable door, out Vector3 spot, out float yaw)
        {
            Vector3 center = door.Center;
            Vector3 normal = door.Normal;
            Vector3 right = door.transform.right;
            Physics.SyncTransforms();
            Vector3 inside = Openness(center + normal * 1.3f) <= Openness(center - normal * 1.3f) ? normal : -normal;

            foreach (var side in new[] { inside, -inside })
                foreach (float dist in new[] { 1.4f, 1.0f, 1.9f, 2.4f, 3.0f })
                    foreach (float lateral in new[] { 0f, 0.5f, -0.5f, 1.0f, -1.0f })
                    {
                        Vector3 p = center + side * dist + right * lateral;
                        p.y = door.transform.position.y;
                        if (Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.5f, 0.32f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (Physics.Linecast(center + side * 0.35f + Vector3.up, p + Vector3.up, ~0, QueryTriggerInteraction.Ignore)) continue;
                        spot = p;
                        yaw = Quaternion.LookRotation(-side, Vector3.up).eulerAngles.y;
                        return true;
                    }
            spot = Vector3.zero;
            yaw = 0f;
            return false;
        }

        static float Openness(Vector3 point)
        {
            float sum = 0f;
            Vector3 origin = point + Vector3.up;
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                sum += Physics.Raycast(origin, dir, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 12f;
            }
            return sum;
        }

        static void Teleport(PlayerRoot player, Vector3 position, float yaw)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = position;
            if (cc != null) cc.enabled = true;
            if (player.Look != null) player.Look.SetYaw(yaw);
            else player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void FreezePlayer()
        {
            GameState.PushUiLock();       // el jugador no puede moverse ni interactuar durante el fundido
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }

        // ---------- Fin de nivel ----------

        /// <summary>Llamado por la salida del nivel cuando la misión se completó.</summary>
        public void CompleteLevel()
        {
            if (LevelFinished || level == null || busy) return;
            LevelFinished = true;

            if (level.returnsToHub)
            {
                StartCoroutine(ReturnToHub());
                return;
            }

            var catalog = LevelCatalog.Instance;
            var next = catalog != null ? catalog.Get(level.levelIndex + 1) : null;
            if (next != null && !string.IsNullOrEmpty(next.sceneName) && Application.CanStreamedLevelBeLoaded(next.sceneName))
            {
                SceneManager.LoadScene(next.sceneName);
                return;
            }

            // Transición provisional: el siguiente nivel todavía no está construido.
            string title = next != null ? $"Nivel {next.levelIndex}: {next.displayName}" : "Fin de la demostración";
            string message = !string.IsNullOrEmpty(level.completionMessage) ? level.completionMessage : "Este nivel todavía no está disponible.";
            GameEvents.RaiseLevelTransition(title, message);
        }

        IEnumerator ReturnToHub()
        {
            busy = true;
            SaveSystem.CompleteLevel(level.levelIndex);
            FreezePlayer();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return ScreenFade.FadeOut(0.8f);
            ScreenFade.RequestFadeIn();
            var catalog = LevelCatalog.Instance;
            var hub = catalog != null ? catalog.Hub : null;
            LoadLevel(hub != null ? hub.levelIndex : 1);
        }

        public void RestartAfterCapture()
        {
            // Reiniciar desde el Nivel 1 devuelve el equipo inicial de la dificultad; desde el checkpoint se conserva.
            if (!SaveSystem.Data.checkpointReached) SaveSystem.RestartRun();
            // La pantalla de captura deja la imagen casi negra: la escena del reinicio entra con fundido desde negro
            // (y, si algo dejó el velo puesto, ese fundido lo retira).
            ScreenFade.RequestFadeIn();
            LoadLevel(SaveSystem.RestartLevelIndex);
        }

        public static void LoadLevel(int levelIndex)
        {
            var catalog = LevelCatalog.Instance;
            var def = catalog != null ? catalog.Get(levelIndex) : null;
            if (def == null || !Application.CanStreamedLevelBeLoaded(def.sceneName))
            {
                Debug.LogWarning($"[LevelManager] El nivel {levelIndex} no se puede cargar (¿la escena está en Build Settings?). Se carga el Nivel 1.");
                def = catalog != null ? catalog.Get(1) : null;
            }
            if (def != null) SceneManager.LoadScene(def.sceneName);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static void LoadMainMenu()
        {
            GameState.ResetForScene();
            AudioListener.pause = false;
            ScreenFade.Clear();
            if (Application.CanStreamedLevelBeLoaded(MainMenuScene)) SceneManager.LoadScene(MainMenuScene);
            else Debug.LogWarning("[LevelManager] La escena MainMenu no está en Build Settings.");
        }
    }
}
