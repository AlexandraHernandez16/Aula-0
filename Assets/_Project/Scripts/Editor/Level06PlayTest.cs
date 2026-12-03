using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Aula0.AI;
using Aula0.Core;
using Aula0.Interaction;
using Aula0.Levels;
using Aula0.Missions;
using Aula0.Player;
using Aula0.UI;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Prueba de flujo del Nivel 6 (Rectoría) y del checkpoint (Fase 4 del plan de balanceo, §7).
    ///
    /// Recorrido (dificultad Medio, con 5 niveles superados):
    ///  1. Entrar al Nivel 6 marca el checkpoint. Hay 1 hostil + 2 inofensivos; la misión es stamp_expediente → return_library;
    ///     el expediente, el sello y la salida están ocultos al empezar; el hostil tiene los valores del plan (§3.4).
    ///  2. Ser atrapado → «Reintentar» recarga Rectoría (no la biblioteca) conservando el equipo y el progreso.
    ///  3. Completar: leer el registro → aparece el expediente → recogerlo → aparece el sello → sellar → aparece la salida →
    ///     cruzarla vuelve a la biblioteca con el Nivel 6 superado.
    ///  4. Desde la biblioteca, una puerta-portal lleva al Nivel 7, con el guardia en los valores del plan.
    ///
    /// «Aula 0 > Prueba de flujo Nivel 6 (Play)» o Library/aula0_playtest_l6.request.
    /// Informe en Logs/aula0_playtest_l6.txt y capturas en Logs/shots_ui_l6/. Respalda y restaura tu partida.
    /// </summary>
    [InitializeOnLoad]
    static class Level06PlayTest
    {
        const string P = "a0_l6pt_";
        const string StateKey = P + "state", StartKey = P + "start", LinesKey = P + "lines", ErrKey = P + "err", SaveBackupKey = P + "savebackup";
        const string SceneName = "Level_06_Rectoria";
        const string LibraryScene = "Level_01_Library";

        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_playtest_l6.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_playtest_l6.txt");
        static string ShotsDir => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_ui_l6");
        static string SavePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");
        static double nextTick;

        static string State { get => SessionState.GetString(StateKey, ""); set { SessionState.SetString(StateKey, value); SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup); } }
        static double InState => EditorApplication.timeSinceStartup - SessionState.GetFloat(StartKey, 0f);
        static string Scene => SceneManager.GetActiveScene().name;
        static PlayerRoot Player => PlayerRoot.Instance;

        // Momento en que terminó de cargar una escena pedida por la prueba (no basta con el nombre: puede estar ya abierta).
        static bool sceneLoaded;
        static double sceneLoadedAt;

        static Level06PlayTest()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Aula 0/Prueba de flujo Nivel 6 (Play)")]
        static void Menu() => File.WriteAllText(RequestFile, "go");

        static void OnLog(string condition, string stack, LogType type)
        {
            if (State == "" || (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)) return;
            string cur = SessionState.GetString(ErrKey, "");
            if (cur.Split('\n').Length > 25) return;
            SessionState.SetString(ErrKey, cur + "[" + type + "] " + condition + "\n");
        }

        static void Say(string line) => SessionState.SetString(LinesKey, SessionState.GetString(LinesKey, "") + line + "\n");
        static void Check(bool ok, string what) => Say((ok ? "  OK   " : "  FALLA ") + what);

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextTick) return;
            nextTick = EditorApplication.timeSinceStartup + 0.1;

            string state = State;
            if (state == "")
            {
                if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(RequestFile);
                BackupSave();
                SessionState.SetString(LinesKey, "== Prueba de flujo Nivel 6 (Rectoría) y checkpoint ==\n");
                SessionState.SetString(ErrKey, "");
                State = "boot";
                EditorApplication.isPlaying = true;
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (InState > 25) { Say("FALLA: no se pudo entrar a Play."); Finish(); }
                return;
            }

            if (InState > 60) { Say($"FALLA: tiempo agotado en el estado '{state}' (escena '{Scene}')."); Finish(); return; }

            try { Step(state); }
            catch (Exception e) { Say("FALLA: excepción en la prueba (" + state + "): " + e); Finish(); }
        }

        static void Step(string state)
        {
            switch (state)
            {
                case "boot":
                    // Que Play siga avanzando aunque el editor no tenga el foco (solo durante esta sesión de Play).
                    Application.runInBackground = true;
                    if (InState < 1.5) return;
                    SaveSystem.NewGame(Difficulty.Medium);
                    SaveSystem.AddItem(DifficultyInfo.FlashlightId);
                    SaveSystem.AddItem(DifficultyInfo.SheetId);
                    SaveSystem.Data.levelsCompleted = 5;  // como si se viniera de la biblioteca tras el Nivel 5
                    SaveSystem.Save();
                    Check(!SaveSystem.Data.checkpointReached && SaveSystem.RestartLevelIndex == 1, "Antes de entrar a Rectoría no hay checkpoint (reinicio en el Nivel 1)");
                    Load(6);
                    State = "l6";
                    return;

                // ---------- 1. Entrar: checkpoint, profesores, misión y estado inicial ----------
                case "l6":
                {
                    if (!InScene(SceneName, 3.0)) return;
                    CloseBriefing();
                    Say("-- Entrar a Rectoría --");
                    Check(SaveSystem.Data.checkpointReached && SaveSystem.Data.currentLevel == 6 && SaveSystem.RestartLevelIndex == SaveSystem.CheckpointLevel,
                        "Al entrar al Nivel 6 se marca el checkpoint");
                    var level = LevelManager.Instance.Level;
                    Check(level.isCheckpoint && level.returnsToHub && level.teacherCount == 3, $"LevelDefinition: checkpoint, regresa a la biblioteca, teacherCount = {level.teacherCount} (esperado 3)");

                    var hostiles = UnityEngine.Object.FindObjectsByType<TeacherAI>();
                    var harmless = UnityEngine.Object.FindObjectsByType<HarmlessTeacherAI>();
                    Check(hostiles.Length == 1 && harmless.Length == 2, $"Profesores en escena: {hostiles.Length} hostil(es) + {harmless.Length} inofensivo(s) (esperado 1 + 2)");
                    bool onNav = true;
                    foreach (var h in harmless) onNav &= h.GetComponent<NavMeshAgent>() != null && h.GetComponent<NavMeshAgent>().isOnNavMesh;
                    Check(onNav, "Los inofensivos están sobre el NavMesh");

                    if (hostiles.Length > 0)
                    {
                        var def = Definition(hostiles[0]);
                        Check(def != null && Mathf.Approximately(def.viewDistance, 14f) && Mathf.Approximately(def.awarenessPerSecond, 1.10f) &&
                              Mathf.Approximately(def.chaseSpeed, 3.5f) && Mathf.Approximately(def.loseSightSeconds, 3.5f),
                            def != null ? $"Hostil según el plan §3.4: visión {def.viewDistance}, alerta {def.awarenessPerSecond}, persecución {def.chaseSpeed}, pérdida de vista {def.loseSightSeconds} s (esperado 14 / 1.10 / 3.5 / 3.5)" : "El hostil no tiene EnemyDefinition");
                    }

                    var mission = MissionManager.Instance.Mission;
                    string ids = mission != null ? string.Join(", ", Array.ConvertAll(mission.objectives, o => o.id)) : "";
                    Check(ids == "stamp_expediente, return_library", $"Misión: una tarea + salida ({ids})");
                    Check(CurrentObjective() == "stamp_expediente", "El objetivo activo es sellar el expediente");
                    Check(!Active(FindPickup()) && !Active(FindStamp()) && !Active(FindExit()), "El expediente, el sello y la salida están ocultos al empezar");
                    Check(Active(FindRegistry(true)), "El registro (paso 1) está en la mesa del Archivo");
                    Shot("01_rectoria_inicio");

                    // ---------- 2. Ser atrapado ----------
                    if (hostiles.Length > 0) { SessionState.SetString(P + "items", string.Join(",", SaveSystem.Data.items)); ForceCapture(hostiles[0]); }
                    State = "captured";
                    return;
                }
                case "captured":
                    if (InState < 2.5) return;
                    Say("-- Captura dentro de Rectoría --");
                    Check(GameState.Captured, "El hostil atrapa al jugador");
                    Check(SaveSystem.RestartLevelIndex == 6 && SaveSystem.Data.currentLevel == 6, "La captura reinicia desde el checkpoint (Nivel 6)");
                    Shot("02_pantalla_captura");
                    sceneLoaded = false;
                    SceneManager.sceneLoaded -= OnSceneLoaded;
                    SceneManager.sceneLoaded += OnSceneLoaded;
                    LevelManager.Instance.RestartAfterCapture(); // lo mismo que «Reintentar»
                    State = "l6_again";
                    return;

                case "l6_again":
                {
                    if (!sceneLoaded || EditorApplication.timeSinceStartup - sceneLoadedAt < 3.0 || LevelManager.Instance == null || Player == null) return;
                    Check(Scene == SceneName, $"«Reintentar» vuelve a cargar Rectoría, no la biblioteca (escena: {Scene})");
                    if (Scene != SceneName) { State = "finish"; return; }
                    CloseBriefing();
                    Check(!GameState.Captured, "Sin estado de captura tras reiniciar");
                    Check(SaveSystem.Data.levelsCompleted == 5 && SaveSystem.Data.checkpointReached, $"Con checkpoint se conserva el progreso (superados {SaveSystem.Data.levelsCompleted})");
                    Check(Player.Inventory.HasItem("camera") && Player.Inventory.HasItem("flashlight") && Player.Inventory.HasItem("no_adeudo"),
                        $"Se conserva el equipo ({SessionState.GetString(P + "items", "")})");
                    Freeze();

                    // La cámara resalta los objetos de la tarea, igual que en los demás niveles (sin marcadores HUD).
                    var handCam = HandCamera.Instance;
                    if (handCam != null && handCam.Unlocked) handCam.Toggle();
                    State = "l6_camera";
                    return;
                }
                case "l6_camera":
                {
                    if (InState < 1.2) return;
                    int revealed = 0;
                    foreach (var r in CameraRevealable.All) if (r.IsRevealed) revealed++;
                    Check(revealed >= 1, $"La cámara revela los objetos de la tarea ({revealed} de {CameraRevealable.All.Count})");
                    Shot("05_camara_registro");
                    var handCam = HandCamera.Instance;
                    if (handCam != null && handCam.IsOn) handCam.Toggle();

                    // ---------- 3. Completar Rectoría ----------
                    Say("-- Completar la misión --");
                    var stamp = FindStamp();
                    Check(!Active(stamp), "El sello no se puede usar sin el expediente (está oculto)");
                    var registry = FindRegistry(true);
                    if (registry == null) { Say("  FALLA No se encontró el registro."); State = "finish"; return; }
                    registry.Interact(Player.Interactor);
                    State = "read";
                    return;
                }
                case "read":
                {
                    if (InState < 0.6) return;
                    CloseReading();
                    var chain = UnityEngine.Object.FindAnyObjectByType<MissionStepChain>();
                    Check(chain != null && chain.StepsDone == 1, "Leer el registro cumple el paso 1");
                    Check(Active(FindPickup()), "…y aparece el expediente 06-R");
                    Check(!Active(FindRegistry(true)) && Active(FindRegistry(false)), "…el registro inicial se desactiva (queda la copia leída en la mesa)");
                    Check(CurrentObjective() == "stamp_expediente", "Leer no es un objetivo propio: la tarea sigue siendo sellar");
                    FindPickup().Interact(Player.Interactor);
                    State = "picked";
                    return;
                }
                case "picked":
                {
                    if (InState < 0.6) return;
                    var chain = UnityEngine.Object.FindAnyObjectByType<MissionStepChain>();
                    Check(Player.Inventory.HasItem("expediente") && chain.StepsDone == 2, "Recoger el expediente cumple el paso 2");
                    Check(Active(FindStamp()), "…y aparece el sello de Secretaría");
                    FindStamp().Interact(Player.Interactor);
                    State = "stamped";
                    return;
                }
                case "stamped":
                {
                    if (InState < 1.0) return;
                    Check(MissionManager.Instance.IsCompleted("stamp_expediente") && CurrentObjective() == "return_library", "Sellar completa la tarea y el objetivo pasa a la salida");
                    var exit = FindExit();
                    Check(Active(exit), "La puerta de salida aparece al sellar");
                    Shot("03_salida");
                    if (exit == null) { State = "finish"; return; }
                    sceneLoaded = false;
                    SceneManager.sceneLoaded -= OnSceneLoaded;
                    SceneManager.sceneLoaded += OnSceneLoaded;
                    exit.Interact(Player.Interactor);
                    State = "hub";
                    return;
                }

                // ---------- 4. Biblioteca y puerta al Nivel 7 ----------
                case "hub":
                {
                    if (!InScene(LibraryScene, 3.0)) return;
                    CloseBriefing();
                    Say("-- Regreso a la biblioteca --");
                    Check(SaveSystem.Data.levelsCompleted == 6 && SaveSystem.Data.returnFromLevel == 6, $"El Nivel 6 queda superado (superados {SaveSystem.Data.levelsCompleted}, vuelve de {SaveSystem.Data.returnFromLevel})");
                    Check(LevelManager.Instance.PortalsOpen, "Las puertas de la biblioteca ya son portales");
                    Shot("04_biblioteca");
                    DoorInteractable door = null;
                    foreach (var d in UnityEngine.Object.FindObjectsByType<DoorInteractable>())
                        if (!d.IsEntranceGlass && d.gameObject.activeInHierarchy) { door = d; break; }
                    if (door == null) { Say("  FALLA No hay puerta-portal en la biblioteca."); State = "finish"; return; }
                    var next = LevelCatalog.Instance.Get(7);
                    SessionState.SetString(P + "l7", next != null ? next.sceneName : "");
                    sceneLoaded = false;
                    SceneManager.sceneLoaded -= OnSceneLoaded;
                    SceneManager.sceneLoaded += OnSceneLoaded;
                    door.Interact(Player.Interactor);
                    State = "l7";
                    return;
                }
                case "l7":
                {
                    string l7 = SessionState.GetString(P + "l7", "");
                    if (!InScene(l7, 3.0)) return;
                    Say("-- Nivel 7 --");
                    Check(LevelManager.Instance.Level.levelIndex == 7, $"La puerta de la biblioteca lleva al Nivel 7 ({Scene})");
                    Check(SaveSystem.Data.checkpointReached && SaveSystem.RestartLevelIndex == 6, "El checkpoint del Nivel 6 se mantiene");
                    TeacherAI guard = null;
                    foreach (var t in UnityEngine.Object.FindObjectsByType<TeacherAI>()) { guard = t; break; }
                    var def = guard != null ? Definition(guard) : null;
                    Check(def != null && Mathf.Approximately(def.viewDistance, 15f) && Mathf.Approximately(def.awarenessPerSecond, 1.10f) &&
                          Mathf.Approximately(def.chaseSpeed, 3.5f) && Mathf.Approximately(def.loseSightSeconds, 3.0f) && Mathf.Approximately(def.lightNoticeRange, 18f),
                        def != null ? $"Guardia según el plan §3.4: visión {def.viewDistance}, alerta {def.awarenessPerSecond}, persecución {def.chaseSpeed}, pérdida de vista {def.loseSightSeconds} s, aviso de linterna {def.lightNoticeRange} m (esperado 15 / 1.10 / 3.5 / 3.0 / 18)" : "No hay guardia hostil en el Nivel 7");
                    State = "finish";
                    return;
                }

                case "finish":
                    Finish();
                    return;
            }
        }

        // ---------- Utilidades ----------

        static void Load(int index)
        {
            sceneLoaded = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ScreenFade.RequestFadeIn();
            LevelManager.LoadLevel(index);
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            sceneLoaded = true;
            sceneLoadedAt = EditorApplication.timeSinceStartup;
        }

        static bool InScene(string name, double settle) =>
            sceneLoaded && EditorApplication.timeSinceStartup - sceneLoadedAt > settle && !string.IsNullOrEmpty(name) &&
            Scene == name && LevelManager.Instance != null && Player != null;

        static void CloseBriefing()
        {
            if (GameUI.Instance != null && GameUI.Instance.BriefingOpen) GameUI.Instance.DismissBriefing();
        }

        static void CloseReading()
        {
            foreach (var r in UnityEngine.Object.FindObjectsByType<ReadingPanel>())
                if (r.IsOpen) r.Close();
        }

        static string CurrentObjective()
        {
            var mm = MissionManager.Instance;
            return mm != null && mm.CurrentObjective != null ? mm.CurrentObjective.id : "";
        }

        static bool Active(Component c) => c != null && c.gameObject.activeInHierarchy;

        static T[] FindAll<T>() where T : UnityEngine.Object => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        static PickupItem FindPickup()
        {
            foreach (var p in FindAll<PickupItem>()) if (p.Item != null && p.Item.id == "expediente") return p;
            return null;
        }

        static StampInteractable FindStamp()
        {
            var all = FindAll<StampInteractable>();
            return all.Length > 0 ? all[0] : null;
        }

        static LevelExitDoor FindExit()
        {
            var all = FindAll<LevelExitDoor>();
            return all.Length > 0 ? all[0] : null;
        }

        /// <summary>El registro: la copia inicial (paso 1) o la que queda tras leerlo (sin marcadores HUD).</summary>
        static ReadableNote FindRegistry(bool initial)
        {
            foreach (var n in FindAll<ReadableNote>())
            {
                string expected = initial ? "Note_registro_rectoria" : "Note_registro_rectoria_leido";
                if (n.name == expected) return n;
            }
            return null;
        }

        static EnemyDefinition Definition(TeacherAI t) =>
            typeof(TeacherAI).GetField("definition", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(t) as EnemyDefinition;

        /// <summary>La captura real (<c>TeacherAI.Capture</c>): mismo estado, sonido y evento que en el juego.</summary>
        static void ForceCapture(TeacherAI t)
        {
            var m = typeof(TeacherAI).GetMethod("Capture", BindingFlags.Instance | BindingFlags.NonPublic);
            if (m == null) { Say("  FALLA No se encontró TeacherAI.Capture."); return; }
            m.Invoke(t, null);
        }

        /// <summary>Detiene al hostil (sin IA ni movimiento) para recorrer la misión sin interrupciones.</summary>
        static void Freeze()
        {
            foreach (var h in UnityEngine.Object.FindObjectsByType<TeacherAI>())
            {
                var agent = h.GetComponent<NavMeshAgent>();
                if (agent != null && agent.isOnNavMesh) { agent.isStopped = true; agent.velocity = Vector3.zero; }
                h.enabled = false;
            }
        }

        static void Shot(string name)
        {
            try
            {
                Directory.CreateDirectory(ShotsDir);
                ScreenCapture.CaptureScreenshot(Path.Combine(ShotsDir, name + ".png"));
            }
            catch (Exception e) { Debug.LogWarning("[Level06PlayTest] No se pudo guardar la captura: " + e.Message); }
        }

        static void BackupSave()
        {
            try { SessionState.SetString(SaveBackupKey, File.Exists(SavePath) ? File.ReadAllText(SavePath) : "<none>"); }
            catch (Exception e) { Debug.LogWarning("[Level06PlayTest] No se pudo respaldar la partida: " + e.Message); }
        }

        static void RestoreSave()
        {
            try
            {
                string backup = SessionState.GetString(SaveBackupKey, "");
                if (backup == "<none>") { if (File.Exists(SavePath)) File.Delete(SavePath); }
                else if (!string.IsNullOrEmpty(backup)) File.WriteAllText(SavePath, backup);
            }
            catch (Exception e) { Debug.LogWarning("[Level06PlayTest] No se pudo restaurar la partida: " + e.Message); }
        }

        static void Finish()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            string errors = SessionState.GetString(ErrKey, "");
            string lines = SessionState.GetString(LinesKey, "");
            int fails = 0;
            foreach (var l in lines.Split('\n')) if (l.Contains("FALLA")) fails++;
            lines += errors.Length == 0 ? "Consola: sin errores ni excepciones durante la prueba.\n" : "Consola: ERRORES durante la prueba:\n" + errors;
            lines += fails == 0 && errors.Length == 0 ? "== RESULTADO: TODO CORRECTO ==\n" : $"== RESULTADO: {fails} fallas, {(errors.Length == 0 ? "sin" : "con")} errores de consola ==\n";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                File.WriteAllText(ReportFile, lines, new UTF8Encoding(false));
            }
            catch (Exception e) { Debug.LogError(e); }

            RestoreSave();
            SessionState.SetString(StateKey, "");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }
    }
}
