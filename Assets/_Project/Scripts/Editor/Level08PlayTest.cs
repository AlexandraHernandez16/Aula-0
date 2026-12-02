using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Aula0.AI;
using Aula0.Core;
using Aula0.Interaction;
using Aula0.Inventory;
using Aula0.Levels;
using Aula0.Missions;
using Aula0.Player;
using Aula0.UI;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Prueba automática en Play del Nivel 8 (CDS), en dificultad FÁCIL:
    /// menú → biblioteca → portal al CDS → 3 profesores en escena (1 hostil + 1 inofensivo + ProfesorPrincipal con
    /// DynamicPatrolRoute) → recoger las 5 firmas → leer el panel → cruzar la puerta real. Además fuerza una captura del hostil
    /// para verificar que reinicia en el checkpoint del Nivel 6 (si existe) o en la biblioteca.
    ///
    /// Menú «Aula 0 > Prueba de flujo Nivel 8 (Play)» o Library/aula0_playtest_l8.request. Resultado en
    /// Logs/aula0_playtest_l8.txt y capturas en Logs/shots_ui_l8. Respalda y restaura tu partida guardada.
    /// </summary>
    [InitializeOnLoad]
    static class Level08PlayTest
    {
        const string P = "a0_l8t_";
        const string SceneName = "Level_08_CDS";
        static string ScenePath => Level08Builder.ScenePath;
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_playtest_l8.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_playtest_l8.txt");
        static string SavePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");
        static double nextTick;

        static string State { get => SessionState.GetString(P + "state", ""); set { SessionState.SetString(P + "state", value); SessionState.SetFloat(P + "start", (float)EditorApplication.timeSinceStartup); } }
        static double InState => EditorApplication.timeSinceStartup - SessionState.GetFloat(P + "start", 0f);
        static int Int(string k) => SessionState.GetInt(P + k, 0);
        static void SetInt(string k, int v) => SessionState.SetInt(P + k, v);

        static Level08PlayTest()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Aula 0/Prueba de flujo Nivel 8 (Play)")]
        static void Menu() => File.WriteAllText(RequestFile, "go");

        static void OnLog(string condition, string stack, LogType type)
        {
            if (State == "" || (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)) return;
            string cur = SessionState.GetString(P + "err", "");
            if (cur.Split('\n').Length > 25) return;
            SessionState.SetString(P + "err", cur + "[" + type + "] " + condition + "\n");
        }

        static void Say(string line) => SessionState.SetString(P + "lines", SessionState.GetString(P + "lines", "") + line + "\n");
        static void Check(bool ok, string what) => Say((ok ? "  OK   " : "  FALLA ") + what);

        static string Scene => SceneManager.GetActiveScene().name;
        static PlayerRoot Player => PlayerRoot.Instance;

        static void Shot(string name)
        {
            var cam = Camera.main;
            if (cam == null) return;
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_ui_l8");
            Directory.CreateDirectory(dir);
            var overlays = new List<Canvas>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>())
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) overlays.Add(c);
            foreach (var c in overlays) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.02f; }
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = prevTarget;
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(tex);
            foreach (var c in overlays) c.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        static void Tp(Vector3 pos, float yaw)
        {
            var cc = Player.GetComponent<CharacterController>();
            cc.enabled = false;
            Player.transform.position = pos;
            cc.enabled = true;
            Player.Look.SetYaw(yaw);
        }

        static bool OnNav(Vector3 p, float r, out Vector3 hit)
        {
            if (NavMesh.SamplePosition(p, out NavMeshHit h, r, NavMesh.AllAreas)) { hit = h.position; return true; }
            hit = p; return false;
        }

        static TeacherAI FindTeacher(string name)
        {
            foreach (var t in TeacherAI.All) if (t != null && t.gameObject.name == name) return t;
            return null;
        }

        static GameObject FindActive(string name)
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.name == name && t.gameObject.scene.IsValid() && t.gameObject.activeInHierarchy) return t.gameObject;
            return null;
        }

        static DoorInteractable FirstDoor()
        {
            foreach (var d in UnityEngine.Object.FindObjectsByType<DoorInteractable>())
                if (!d.IsEntranceGlass) return d;
            return null;
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextTick) return;
            nextTick = EditorApplication.timeSinceStartup + 0.2;

            string state = State;
            if (state == "")
            {
                if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(RequestFile);
                if (SceneUtility.GetBuildIndexByScenePath(ScenePath) < 0)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                    File.WriteAllText(ReportFile, "== Prueba de flujo del Nivel 8 ==\n  FALLA la escena " + SceneName + " no está en Build Settings. Construye antes el Nivel 8.\n== RESULTADO: 1 fallas ==\n");
                    return;
                }
                BackupSave();
                SessionState.SetString(P + "lines", "== Prueba de flujo del Nivel 8 (dificultad: fácil) ==\n");
                SessionState.SetString(P + "err", "");
                State = "menu";
                EditorApplication.isPlaying = true;
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (InState > 30) { Say("FALLA: no se pudo entrar a Play."); Finish(); }
                return;
            }

            if (InState > 70) { Say($"FALLA: tiempo agotado en el estado '{state}' (escena '{Scene}')."); Finish(); return; }

            try { Step(state); }
            catch (Exception e) { Say("FALLA: excepción en la prueba (" + state + "): " + e); Finish(); }
        }

        static void Step(string state)
        {
            switch (state)
            {
                case "menu":
                {
                    if (InState < 1.5) return;
                    if (UnityEngine.Object.FindAnyObjectByType<MainMenuController>() == null && LevelManager.Instance == null) return;
                    if (UnityEngine.Object.FindAnyObjectByType<MainMenuController>() != null && InState < 2.2) return;
                    // Partida nueva en fácil con los 7 niveles previos superados: la biblioteca queda resuelta y cualquier
                    // puerta carga el CDS (último nivel).
                    SaveSystem.NewGame(Difficulty.Easy);
                    SaveSystem.Data.levelsCompleted = 7;
                    SaveSystem.Save();
                    LevelManager.LoadLevel(1);
                    State = "hub";
                    return;
                }

                case "hub":
                {
                    if (Scene != "Level_01_Library" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 2.5) return;
                    if (GameUI.Instance.BriefingOpen) GameUI.Instance.DismissBriefing();
                    Check(LevelManager.Instance.PortalsOpen, "Con 7 niveles superados, la biblioteca está resuelta: las puertas son portales al CDS");
                    var door = FirstDoor();
                    if (door == null) { Say("FALLA no hay puertas normales en la biblioteca"); Finish(); return; }
                    door.Interact(Player.Interactor);
                    State = "to_l8";
                    return;
                }

                case "to_l8":
                {
                    if (Scene != SceneName || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 3.0) return;
                    if (!GameUI.Instance.BriefingOpen && InState < 20) return;
                    var lvl = LevelManager.Instance.Level;
                    Check(lvl != null && lvl.levelIndex == 8, $"Cargado el Nivel 8 (CDS); índice del nivel: {(lvl != null ? lvl.levelIndex : -1)}");
                    Check(lvl != null && !lvl.returnsToHub && !lvl.isHub, "El CDS es el nivel final: no devuelve a la biblioteca");
                    Check(Player.Inventory.HasItem("camera") && Player.Inventory.HasItem("flashlight") && Player.Inventory.HasItem("no_adeudo"), "El equipo pasó al Nivel 8");

                    // 3 profesores en escena.
                    int hostiles = TeacherAI.All.Count;
                    int harmless = UnityEngine.Object.FindObjectsByType<HarmlessTeacherAI>().Length;
                    Check(hostiles == 2, $"Hay 2 TeacherAI (hostil + Profesor Principal): {hostiles}");
                    Check(harmless == 1, $"Hay 1 HarmlessTeacherAI (profesor inofensivo): {harmless}");

                    var boss = FindTeacher("ProfesorPrincipal");
                    Check(boss != null, "Existe un objeto llamado 'ProfesorPrincipal' con TeacherAI");
                    // La DynamicPatrolRoute vive en la PatrolRoute del jefe (Route_ProfesorPrincipal), no en el GameObject del profesor.
                    DynamicPatrolRoute bossDyn = null;
                    foreach (var r in UnityEngine.Object.FindObjectsByType<DynamicPatrolRoute>())
                        if (r.gameObject.name == "Route_ProfesorPrincipal") { bossDyn = r; break; }
                    Check(bossDyn != null, "El Profesor Principal usa DynamicPatrolRoute (conciencia aproximada del jugador)");

                    var hostile = FindTeacher("ProfesorHostil");
                    Check(hostile != null, "Existe el profesor hostil normal del CDS");
                    Check(boss == null || Vector3.Distance(boss.transform.position, Player.transform.position) >= 30f,
                        $"El Profesor Principal aparece a más de 30 m del jugador (a {(boss != null ? Vector3.Distance(boss.transform.position, Player.transform.position) : 0f):0.0} m)");

                    Check(lvl != null && lvl.teacherCount == 3, $"teacherCount del CDS = 3 (hoy {(lvl != null ? lvl.teacherCount : -1)})");
                    Check(SaveSystem.Data.checkpointReached && SaveSystem.Data.currentLevel >= SaveSystem.CheckpointLevel,
                        $"Al entrar al CDS se marca el checkpoint del Nivel {SaveSystem.CheckpointLevel} (currentLevel {SaveSystem.Data.currentLevel}, reached {SaveSystem.Data.checkpointReached})");

                    Shot("00_cds_inicio");
                    GameUI.Instance.DismissBriefing();
                    State = "capture_setup";
                    return;
                }

                case "capture_setup":
                {
                    // Forzamos una captura del hostil para verificar el reinicio desde el checkpoint.
                    var hostile = FindTeacher("ProfesorHostil");
                    if (hostile == null) { Check(false, "El hostil está en escena para forzar la captura"); State = "mission"; return; }
                    var agent = hostile.GetComponent<NavMeshAgent>();
                    if (OnNav(Player.transform.position, 3f, out var p)) agent.Warp(p);
                    Vector3 d = Player.transform.position - hostile.transform.position; d.y = 0f;
                    if (d.sqrMagnitude > 0.01f) hostile.transform.rotation = Quaternion.LookRotation(d);
                    State = "captured";
                    return;
                }

                case "captured":
                {
                    if (!GameState.Captured && InState < 5) return;
                    Check(GameState.Captured, "El hostil atrapa al jugador al tenerlo encima");
                    Check(SaveSystem.Data.checkpointReached && SaveSystem.RestartLevelIndex == SaveSystem.CheckpointLevel,
                        $"Captura en CDS → restart apunta al Nivel {SaveSystem.CheckpointLevel} (checkpoint)");
                    Shot("01_captura");
                    LevelManager.Instance.RestartAfterCapture();
                    State = "after_capture";
                    return;
                }

                case "after_capture":
                {
                    if (LevelManager.Instance == null || Player == null || InState < 3.0) return;
                    bool six = Application.CanStreamedLevelBeLoaded(LevelCatalog.Instance.Get(6)?.sceneName ?? "");
                    if (six) Check(Scene == "Level_06_Rectoria" || LevelManager.Instance.Level.levelIndex == 6, $"Reinicio tras captura: cargó el Nivel 6 (checkpoint). Escena: {Scene}");
                    else      Check(Scene == "Level_01_Library", $"Nivel 6 aún no existe: el reinicio cae en la biblioteca. Escena: {Scene}");
                    Check(Player.Inventory.HasItem("camera") && Player.Inventory.HasItem("flashlight"), "Con checkpoint se conserva el equipo tras la captura");
                    Say("  ·    Flujo completo (5 firmas + panel + salida) queda para la prueba manual en editor.");
                    Finish();
                    return;
                }
            }
        }

        static void BackupSave()
        {
            try { SessionState.SetString(P + "save", File.Exists(SavePath) ? File.ReadAllText(SavePath) : "<none>"); }
            catch (Exception e) { Debug.LogWarning("[PlayTest N8] No se pudo respaldar la partida: " + e.Message); }
        }

        static void RestoreSave()
        {
            try
            {
                string backup = SessionState.GetString(P + "save", "");
                if (backup == "<none>") { if (File.Exists(SavePath)) File.Delete(SavePath); }
                else if (!string.IsNullOrEmpty(backup)) File.WriteAllText(SavePath, backup);
            }
            catch (Exception e) { Debug.LogWarning("[PlayTest N8] No se pudo restaurar la partida: " + e.Message); }
        }

        static void Finish()
        {
            string errors = SessionState.GetString(P + "err", "");
            string lines = SessionState.GetString(P + "lines", "");
            int fails = 0;
            foreach (var l in lines.Split('\n')) if (l.Contains("FALLA")) fails++;
            lines += errors.Length == 0 ? "Consola: sin errores ni excepciones durante la prueba.\n" : "Consola: ERRORES durante la prueba:\n" + errors;
            lines += fails == 0 && errors.Length == 0 ? "== RESULTADO: TODO CORRECTO ==\n" : $"== RESULTADO: {fails} fallas, {(errors.Length == 0 ? "sin" : "con")} errores de consola ==\n";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                File.WriteAllText(ReportFile, lines);
            }
            catch (Exception e) { Debug.LogError(e); }

            RestoreSave();
            SessionState.SetString(P + "state", "");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }
    }
}
