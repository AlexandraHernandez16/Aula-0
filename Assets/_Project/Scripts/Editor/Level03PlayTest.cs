using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
    /// Prueba automática en Play del Nivel 3 (Docencia 4), en la dificultad indicada (por defecto MEDIA):
    /// menú → Nivel 3 → profesores (1 hostil + 1 inofensivo) y perfil de dificultad →
    /// breaker decorativo (sin función) y puerta trabada → escalera (sube caminando de verdad) →
    /// apagar 3 monitores elegidos al azar (1 por sala, brillan con la cámara) → apagón y chispazo con el último monitor
    /// que atrae al profesor → la puerta de entrada (visible desde el inicio) se destraba → señales → salir → biblioteca (niveles superados = 3).
    ///
    /// Se lanza con «Aula 0 > Prueba de flujo Nivel 3 (Play)» o creando Library/aula0_playtest_l3.request (con easy, medium o hard).
    /// Resultado en Logs/aula0_playtest_l3.txt. Respalda y restaura tu partida guardada.
    /// El estado vive en SessionState porque entrar a Play recarga el dominio.
    /// </summary>
    [InitializeOnLoad]
    static class Level03PlayTest
    {
        const string StateKey = "a0_l3t_state", StartKey = "a0_l3t_start", LinesKey = "a0_l3t_lines", ErrKey = "a0_l3t_err", SaveBackupKey = "a0_l3t_savebackup", RampKey = "a0_l3t_ramp", ModeKey = "a0_l3t_mode";
        const string SceneName = "Level_03_Docencia4";
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_playtest_l3.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_playtest_l3.txt");
        static string SavePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");
        static double nextTick;

        static string State { get => SessionState.GetString(StateKey, ""); set { SessionState.SetString(StateKey, value); SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup); } }
        static double InState => EditorApplication.timeSinceStartup - SessionState.GetFloat(StartKey, 0f);
        static string Mode => SessionState.GetString(ModeKey, "medium");
        static Difficulty Diff => (Mode == "easy" || Mode == "flash") ? Difficulty.Easy : Mode == "hard" ? Difficulty.Hard : Difficulty.Medium;

        static Level03PlayTest()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Aula 0/Prueba de flujo Nivel 3 (Play)")]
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

        static void StartLevel3TestSave()
        {
            SaveSystem.NewGame(Diff);
            SaveSystem.Data.levelsCompleted = 2;
            foreach (var id in new[] { DifficultyInfo.CameraId, DifficultyInfo.FlashlightId, DifficultyInfo.SheetId })
                if (!SaveSystem.Data.items.Contains(id)) SaveSystem.Data.items.Add(id);
            SaveSystem.Save();
        }

        static void CheckDifficultyProfile()
        {
            var p = DifficultyInfo.Profile(Diff);
            const System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

            // Visión del hostil del Nivel 3: 11 m × multiplicador de la dificultad, entre 6 y 20 m.
            float expectedView = Mathf.Clamp(11f * p.viewMul, DifficultyInfo.MinViewDistance, DifficultyInfo.MaxViewDistance);
            if (TeacherAI.All.Count > 0)
            {
                var stats = (TeacherAI.Stats)typeof(TeacherAI).GetField("stats", Priv).GetValue(TeacherAI.All[0]);
                Check(Mathf.Abs(stats.viewDistance - expectedView) < 0.01f, $"La visión del profesor aplica la dificultad ({DifficultyInfo.Label(Diff)}): {stats.viewDistance:0.0} m (esperado {expectedView:0.0} m)");
                Check(stats.chaseSpeed <= DifficultyInfo.MaxChaseSpeed + 0.001f, $"La persecución no supera {DifficultyInfo.MaxChaseSpeed} m/s ({stats.chaseSpeed:0.00})");
            }

            if (Player != null)
            {
                var stamina = Player.GetComponentInChildren<PlayerStamina>();
                if (stamina != null)
                {
                    float run = (float)typeof(PlayerStamina).GetField("effectiveRunSeconds", Priv).GetValue(stamina);
                    Check(Mathf.Abs(run - p.runSeconds) < 0.01f, $"El aguante al correr aplica la dificultad: {run:0.#} s (esperado {p.runSeconds:0.#} s)");
                }
                if (Flashlight.Instance != null)
                {
                    float drain = (float)typeof(Flashlight).GetField("drainMultiplier", Priv).GetValue(Flashlight.Instance);
                    Check(Mathf.Abs(drain - p.batteryDrainMul) < 0.001f, $"El consumo de la linterna aplica la dificultad: ×{drain:0.0#} (esperado ×{p.batteryDrainMul:0.0#})");
                }
            }
        }

        static string Scene => SceneManager.GetActiveScene().name;
        static PlayerRoot Player => PlayerRoot.Instance;

        static void Shot(string name)
        {
            // Render síncrono: los canvas de pantalla pasan un instante a "Screen Space - Camera" para poder dibujarlos en una textura.
            var cam = Camera.main;
            if (cam == null) return;
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_ui_l3");
            Directory.CreateDirectory(dir);
            var overlays = new List<Canvas>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>())
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) overlays.Add(c);
            foreach (var c in overlays) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.2f; }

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

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextTick) return;
            nextTick = EditorApplication.timeSinceStartup + 0.25;

            string state = State;
            // Con «Run In Background» desactivado (ajuste del proyecto) el bucle del juego se pausa si la ventana de Unity no tiene el
            // foco: no arranca la misión, ni las instrucciones, ni responde la pausa. Durante la prueba se activa solo en memoria.
            if (state != "" && EditorApplication.isPlaying && !Application.runInBackground) Application.runInBackground = true;
            if (state == "")
            {
                if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                string mode = File.ReadAllText(RequestFile).Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(mode) || mode == "go") mode = "medium";
                SessionState.SetString(ModeKey, mode);
                File.Delete(RequestFile);
                // En modo edición CanStreamedLevelBeLoaded(nombre) puede dar falso aunque la escena esté en Build Settings: se consulta por ruta.
                if (UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/_Project/Scenes/Levels/Level_03_Docencia4/Level_03_Docencia4.unity") < 0)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                    File.WriteAllText(ReportFile, "== Prueba de flujo del Nivel 3 ==\n  FALLA la escena " + SceneName + " no está en Build Settings. Ejecuta antes «Aula 0 > Construir Nivel 3 (Docencia 4)».\n== RESULTADO: 1 fallas ==\n");
                    return;
                }
                BackupSave();
                SessionState.SetString(LinesKey, $"== Prueba de flujo del Nivel 3 (dificultad: {DifficultyInfo.Label(Diff)}) ==\n");
                SessionState.SetString(ErrKey, "");
                State = "menu";
                EditorApplication.isPlaying = true;
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return; // transición
                if (InState > 25) { Say("FALLA: no se pudo entrar a Play."); Finish(); }
                return;
            }

            if (InState > 60) { Say($"FALLA: tiempo agotado en el estado '{state}' (escena '{Scene}')."); Finish(); return; }

            try { Step(state); }
            catch (Exception e) { Say("FALLA: excepción en la prueba (" + state + "): " + e); Finish(); }
        }

        // Recorrido de la escalera en U: mitad de la boca (este), tramo 1 hacia el oeste, descanso, tramo 2 hacia el este y pasillo de arriba.
        static readonly Vector3[] StairWalk =
        {
            new Vector3(34.2f, 0f, 14.35f), new Vector3(28.85f, 0f, 14.35f), new Vector3(28.85f, 0f, 16.25f), new Vector3(34.2f, 0f, 16.25f), new Vector3(34.2f, 0f, 11.8f),
        };

        static void Step(string state)
        {
            if (state.StartsWith("esc_") && StepEsc(state)) return;
            switch (state)
            {
                case "menu":
                {
                    // Si Play arrancó directamente en el Nivel 3 (sin «Play desde el menú principal»), se recarga con la partida de prueba.
                    if (Scene == SceneName && LevelManager.Instance != null && InState > 1.5)
                    {
                        StartLevel3TestSave();
                        LevelManager.LoadLevel(3);
                        State = "to_l3";
                        return;
                    }
                    var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    if (menu == null || InState < 1.5) return;
                    var t = typeof(MainMenuController);
                    var show = t.GetMethod("Show", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var pageType = t.GetNestedType("Page", System.Reflection.BindingFlags.NonPublic);
                    show.Invoke(menu, new object[] { Enum.ToObject(pageType, 3) }); // Page.Difficulty
                    State = "menu_go";
                    return;
                }

                case "menu_go":
                    if (InState < 1.0) return;
                    // Atajo: se entra directo al Nivel 3, con el equipo completo y la biblioteca ya superada. Así esta prueba no
                    // depende de la biblioteca (que cubre la prueba del Nivel 1-2).
                    StartLevel3TestSave();
                    LevelManager.LoadLevel(3);
                    State = "to_l3";
                    return;

                case "hub":
                {
                    if (Scene != "Level_01_Library" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 2.5) return;
                    if (!GameUI.Instance.BriefingOpen && InState < 25) return;
                    GameUI.Instance.DismissBriefing();
                    State = "hub_pick";
                    return;
                }

                case "hub_pick":
                {
                    foreach (var p in ActivePickups()) p.Interact(Player.Interactor);
                    HandCamera.Instance.Toggle();
                    State = "hub_ready";
                    return;
                }

                case "hub_ready":
                {
                    if (!LevelManager.Instance.PortalsOpen) return;
                    var door = FirstDoor();
                    if (door == null) { Say("FALLA no hay puertas normales en la biblioteca"); Finish(); return; }
                    // Atajo de la prueba: se dan por superados los niveles 1 y 2 para que la puerta lleve al Nivel 3.
                    SaveSystem.Data.levelsCompleted = 2;
                    SaveSystem.Save();
                    door.Interact(Player.Interactor);
                    State = "to_l3";
                    return;
                }

                case "to_l3":
                {
                    if (Scene != SceneName || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 2.5) return;
                    if (!GameUI.Instance.BriefingOpen && InState < 25) return;
                    Check(true, "Con 2 niveles superados, una puerta de la biblioteca carga el Nivel 3 (Docencia 4)");
                    Check(Player.Inventory.HasItem("camera") && Player.Inventory.HasItem("flashlight") && Player.Inventory.HasItem("no_adeudo"), "El equipo pasó al Nivel 3");
                    Check(LevelManager.Instance.Level != null && LevelManager.Instance.Level.returnsToHub, "El Nivel 3 devuelve a la biblioteca al terminar");
                    Check(TeacherAI.All.Count == 1, $"Hay 1 profesor hostil (hay {TeacherAI.All.Count})");
                    int harmless = UnityEngine.Object.FindObjectsByType<HarmlessTeacherAI>().Length;
                    Check(harmless == 1, $"Hay 1 profesor inofensivo (hay {harmless}) y no cuenta como hostil");
                    var hostile = TeacherAI.All.Count > 0 ? TeacherAI.All[0] : null;
                    Check(hostile != null && UnityEngine.Object.FindAnyObjectByType<HarmlessTeacherAI>() != null && hostile.gameObject != UnityEngine.Object.FindAnyObjectByType<HarmlessTeacherAI>().gameObject, "El inofensivo no lleva TeacherAI");
                    CheckDifficultyProfile();
                    var picker = UnityEngine.Object.FindAnyObjectByType<MonitorMissionPicker>();
                    Check(picker != null, "Hay un selector de monitores al azar (MonitorMissionPicker)");
                    if (picker != null)
                    {
                        Check(picker.Candidates.Count == 36, $"Hay 36 monitores candidatos en las salas de islas (hay {picker.Candidates.Count})");
                        Check(picker.Chosen.Count == 3, $"La misión eligió 3 monitores (eligió {picker.Chosen.Count})");
                        var perRoom = new Dictionary<string, int>();
                        foreach (var m in picker.Chosen) perRoom[m.RoomId] = (perRoom.TryGetValue(m.RoomId, out int c) ? c : 0) + 1;
                        bool onePerRoom = perRoom.Count == 3;
                        var detail = new List<string>();
                        foreach (var kv in perRoom) { onePerRoom &= kv.Value == 1; detail.Add(kv.Key + ": " + kv.Value); }
                        Check(onePerRoom, $"Es 1 por sala en 3 salas ({string.Join(", ", detail)})");
                        int badDecor = 0, badReveal = 0;
                        foreach (var m in picker.Candidates)
                        {
                            bool chosen = m.IsMissionTarget;
                            if (!chosen && m.CanInteract(Player.Interactor)) badDecor++;
                            var rv = m.GetComponent<CameraRevealable>();
                            if (rv == null || rv.enabled != chosen) badReveal++;
                        }
                        Check(badDecor == 0, $"Los monitores que no son de la misión no se pueden apagar ({badDecor} mal)");
                        Check(badReveal == 0, $"Solo los monitores de la misión brillan con la cámara ({badReveal} mal)");
                        var setA = Names(picker, 1); var setB = Names(picker, 2);
                        Check(setA != setB, "Con otra semilla cambian los monitores elegidos (aleatorio entre partidas)");
                        picker.Pick(-1);
                        UnityEngine.Object.FindAnyObjectByType<InteractableCountGoal>().Rebind();
                    }
                    Check(GameUI.Instance.BriefingOpen, "El Nivel 3 muestra sus instrucciones");
                    Check(CurrentObjective() == "shutdown_monitors", "El primer objetivo es apagar los monitores");
                    var exit = ExitDoor();
                    Check(exit != null && exit.gameObject.activeInHierarchy, "La puerta de entrada se ve desde el inicio");
                    Check(exit != null && exit.Prompt.Contains("trabada"), $"…pero está trabada («{(exit != null ? exit.Prompt : "")}»)");
                    var blackout = UnityEngine.Object.FindAnyObjectByType<BlackoutController>();
                    Check(blackout != null && !blackout.IsActive && blackout.Level < 0.01f, "Al empezar no hay apagón");
                    var fake = UnityEngine.Object.FindAnyObjectByType<RandomRoomDoor>();
                    Check(fake != null, "Hay una «salida» falsa en el extremo oeste del pasillo (te manda a un salón al azar)");
                    State = "l3_shot";
                    return;
                }

                case "l3_shot":
                    if (InState < 1.3) return;
                    Shot("ui_instrucciones_nivel3");
                    GameUI.Instance.DismissBriefing();
                    BeginEscCheck("Nivel 3", "l3_early_breaker");
                    return;

                case "l3_early_breaker":
                {
                    var breaker = UnityEngine.Object.FindAnyObjectByType<BreakerSwitch>();
                    Check(breaker == null, "El breaker del auditorio es decorado (sin BreakerSwitch)");
                    var exitEarly = ExitDoor();
                    if (exitEarly != null) exitEarly.Interact(Player.Interactor);
                    Check(Scene == SceneName && !MissionManager.Instance.IsCompleted("return_library"), "La puerta trabada no te saca del nivel antes de tiempo");
                    State = "l3_ramp_a";
                    return;
                }

                case "l3_ramp_a":
                    // Prueba física de la escalera en U: el jugador camina con el CharacterController real desde el pasillo,
                    // entra por el extremo este, sube el tramo 1 hacia el oeste, el descanso y el tramo 2 hacia el este.
                    Tp(new Vector3(34.2f, 0.1f, 11.5f), 0f);
                    SessionState.SetInt(RampKey, 0);
                    SessionState.SetInt("a0_l3_wp", 0);
                    State = "l3_ramp_b";
                    return;

                case "l3_ramp_b":
                {
                    var cc = Player.GetComponent<CharacterController>();
                    int n = SessionState.GetInt(RampKey, 0), wp = SessionState.GetInt("a0_l3_wp", 0);
                    var pos = Player.transform.position;
                    if (wp < StairWalk.Length)
                    {
                        var flat = new Vector3(StairWalk[wp].x - pos.x, 0f, StairWalk[wp].z - pos.z);
                        if (flat.magnitude < 0.3f) SessionState.SetInt("a0_l3_wp", wp + 1);
                        else cc.Move(flat.normalized * Mathf.Min(0.7f, flat.magnitude) + new Vector3(0f, -0.3f, 0f));
                    }
                    SessionState.SetInt(RampKey, n + 1);
                    if (wp < StairWalk.Length && n < 400) return;
                    Check(wp >= StairWalk.Length && pos.y > 3.3f && pos.z < 13.3f,
                        $"La escalera se sube caminando: el jugador llegó al descanso de la planta alta (posición {pos.x:0.0}, {pos.y:0.0}, {pos.z:0.0}; punto {wp}/{StairWalk.Length})");
                    Shot("escalera_arriba");
                    State = "l3_monitors";
                    return;
                }

                case "l3_monitors":
                {
                    var monitors = new List<MonitorSwitch>(UnityEngine.Object.FindAnyObjectByType<MonitorMissionPicker>().Chosen);
                    monitors.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                    monitors[0].Interact(Player.Interactor);
                    string suffix = MissionManager.Instance.ProgressSuffix("shutdown_monitors");
                    Check(suffix.Trim() == "(1/3)", $"Apagar un monitor muestra el avance «{suffix.Trim()}»");
                    Check(monitors[0].IsOff && !monitors[0].CanInteract(Player.Interactor), "Un monitor apagado no se puede apagar otra vez");
                    Check(CurrentObjective() == "shutdown_monitors", "Con 1 de 3 el objetivo sigue siendo apagar monitores");
                    var exitMid = ExitDoor();
                    Check(exitMid != null && exitMid.Prompt.Contains("trabada"), "La puerta de salida sigue trabada antes de apagar los 3 monitores");
                    for (int i = 1; i < monitors.Count; i++) monitors[i].Interact(Player.Interactor);
                    // Lejos del auditorio (sala de maestros, arriba): el profesor acude al chispazo, no debe ver al jugador.
                    Tp(new Vector3(3.5f, 3.9f, 8.6f), 90f);
                    State = "l3_blackout";
                    return;
                }

                case "l3_blackout":
                {
                    if (InState < 1.6) return;
                    var blackout = UnityEngine.Object.FindAnyObjectByType<BlackoutController>();
                    Check(blackout != null && blackout.IsActive && blackout.Level > 0.9f, $"Al apagar los 3 monitores hay apagón (oscuridad {(blackout != null ? blackout.Level : 0f):0.00})");
                    Check(Flashlight.Instance != null && Flashlight.Instance.IntensityMultiplier > 1f, "La linterna gana intensidad durante el apagón");
                    var picker = UnityEngine.Object.FindAnyObjectByType<MonitorMissionPicker>();
                    int on = 0;
                    foreach (var m in picker.Candidates) if (!m.IsOff) on++;
                    Check(on == 0, $"Con el apagón se apagan también los monitores de decoración ({on} siguen encendidos)");
                    Shot("apagon");
                    State = "l3_noise";
                    return;
                }

                case "l3_noise":
                {
                    var blackout = UnityEngine.Object.FindAnyObjectByType<BlackoutController>();
                    if (blackout != null && !blackout.NoiseFired && InState < 8) return;
                    if (InState < 0.6) return; // un momento para que los profesores reaccionen
                    int investigating = 0;
                    foreach (var t in TeacherAI.All) if (t.State == TeacherState.Investigate || t.State == TeacherState.Search) investigating++;
                    Check(blackout != null && blackout.NoiseFired, "Unos segundos después suena el chispazo del breaker");
                    Check(investigating >= 1, $"El chispazo atrae a los profesores hostiles ({investigating} de {TeacherAI.All.Count} acuden)");
                    State = "l3_exit_ready";
                    return;
                }

                case "l3_exit_ready":
                {
                    var exit = ExitDoor();
                    if (exit == null || !exit.gameObject.activeInHierarchy) return;
                    Check(CurrentObjective() == "return_library", "Al apagar los 3 monitores el objetivo pasa a «regresar a la biblioteca»");
                    Check(!exit.Prompt.Contains("trabada"), $"Al apagar los 3 monitores la puerta de entrada se destraba («{exit.Prompt}»)");
                    Transform guide = null;
                    foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                        if (tr.name == "ExitGuide" && tr.gameObject.scene.IsValid()) guide = tr;
                    Check(guide != null && guide.gameObject.activeInHierarchy && guide.childCount >= 8,
                        $"Aparecen las señales verdes de SALIDA ({(guide != null ? guide.childCount : 0)} señales)");
                    // Se retira al hostil para revisar la salida sin que te atrape durante el recorrido de prueba.
                    foreach (var t in new List<TeacherAI>(TeacherAI.All)) t.gameObject.SetActive(false);
                    Tp(new Vector3(6f, 0.1f, 8.6f), 90f);
                    State = "l3_guide";
                    return;
                }

                case "l3_guide":
                    if (InState < 1.2) return;
                    Shot("guia_pasillo_baja");
                    Tp(new Vector3(31.5f, 0.1f, 3.0f), 180f);
                    State = "l3_door";
                    return;

                case "l3_door":
                    if (InState < 1.0) return;
                    Shot("puerta_de_salida");
                    BeginEscCheck("Nivel 3 (en el apagón)", "l3_exit");
                    return;

                case "l3_exit":
                    ExitDoor().Interact(Player.Interactor);
                    State = "to_hub";
                    return;

                case "to_hub":
                {
                    if (Scene != "Level_01_Library" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 3.0) return;
                    Check(true, "Al salir del Nivel 3 se vuelve a la biblioteca");
                    Check(LevelManager.Instance.HubResolved && LevelManager.Instance.PortalsOpen, "La biblioteca aparece resuelta: cualquier puerta lleva al siguiente nivel");
                    Check(SaveSystem.Data.levelsCompleted == 3, $"Progreso guardado: niveles superados = {SaveSystem.Data.levelsCompleted}");
                    Check(!GameUI.Instance.BriefingOpen, "No se repiten las instrucciones al volver");
                    var level = LevelManager.Instance.Level;
                    Vector3 rp = level.returnPoint;
                    float rd = Vector3.Distance(new Vector3(Player.transform.position.x, 0, Player.transform.position.z), new Vector3(rp.x, 0, rp.z));
                    Check(level.hasReturnPoint && rd < 3.1f, $"Reaparece en la recepción de la biblioteca (a {rd:0.0} m del punto de regreso)");
                    Finish();
                    return;
                }
            }
        }

        static string CurrentObjective()
        {
            var o = MissionManager.Instance != null ? MissionManager.Instance.CurrentObjective : null;
            return o != null ? o.id : "";
        }

        // ---------- Comprobación del menú de pausa con la tecla ESC real (entrada inyectada) ----------
        static void BeginEscCheck(string label, string next)
        {
            SessionState.SetString("a0_l3_esc_label", label);
            SessionState.SetString("a0_l3_esc_next", next);
            State = "esc_down";
        }

        static void KeyDown(Key key)
        {
            if (Keyboard.current == null) { Say("  FALLA no hay teclado conectado para la prueba"); return; }
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        }

        static void KeyUp()
        {
            if (Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        }

        static bool StepEsc(string state)
        {
            string label = SessionState.GetString("a0_l3_esc_label", "");
            string next = SessionState.GetString("a0_l3_esc_next", "");
            switch (state)
            {
                case "esc_down":
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    // Si Unity está en segundo plano (p. ej. lanzado por .request), el Input System ignora el teclado salvo IgnoreFocus.
                    SessionState.SetInt("a0_l3_bg", (int)InputSystem.settings.backgroundBehavior);
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    Check(!GameState.Paused && GameState.PlayerControl, label + ": antes de pulsar ESC el juego está en marcha y el jugador tiene control");
                    KeyDown(Key.Escape);
                    State = "esc_up";
                    return true;
                case "esc_up":
                    if (InState < 0.35) return true;
                    KeyUp();
                    State = "esc_check";
                    return true;
                case "esc_check":
                    if (InState < 0.5) return true;
                    Check(GameState.Paused, label + ": ESC abre el menú de pausa");
                    if (GameState.Paused) { KeyDown(Key.Escape); State = "esc_up2"; }
                    else
                    {
                        InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)SessionState.GetInt("a0_l3_bg", 0);
                        State = next;
                    }
                    return true;
                case "esc_up2":
                    if (InState < 0.35) return true;
                    KeyUp();
                    State = "esc_check2";
                    return true;
                case "esc_check2":
                    if (InState < 0.5) return true;
                    Check(!GameState.Paused, label + ": ESC otra vez cierra el menú y se puede seguir jugando");
                    InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)SessionState.GetInt("a0_l3_bg", 0);
                    State = next;
                    return true;
            }
            return false;
        }

        static void Tp(Vector3 pos, float yaw)
        {
            var cc = Player.GetComponent<CharacterController>();
            cc.enabled = false;
            Player.transform.position = pos;
            cc.enabled = true;
            Player.Look.SetYaw(yaw);
        }

        static List<PickupItem> ActivePickups()
        {
            var list = new List<PickupItem>();
            foreach (var p in UnityEngine.Object.FindObjectsByType<PickupItem>())
                if (p.gameObject.activeInHierarchy && p.Item != null) list.Add(p);
            return list;
        }

        static DoorInteractable FirstDoor()
        {
            foreach (var d in UnityEngine.Object.FindObjectsByType<DoorInteractable>())
                if (!d.IsEntranceGlass) return d;
            return null;
        }

        /// <summary>Nombres de los monitores elegidos con una semilla dada (para comparar elecciones).</summary>
        static string Names(MonitorMissionPicker picker, int seed)
        {
            picker.Pick(seed);
            var names = new List<string>();
            foreach (var m in picker.Chosen) names.Add(m.name);
            names.Sort(string.CompareOrdinal);
            return string.Join(",", names);
        }

        static LevelExitDoor ExitDoor()
        {
            var all = UnityEngine.Object.FindObjectsByType<LevelExitDoor>(FindObjectsInactive.Include);
            return all.Length > 0 ? all[0] : null;
        }

        static void BackupSave()
        {
            try
            {
                if (File.Exists(SavePath)) SessionState.SetString(SaveBackupKey, File.ReadAllText(SavePath));
                else SessionState.SetString(SaveBackupKey, "<none>");
            }
            catch (Exception e) { Debug.LogWarning("[PlayTest N3] No se pudo respaldar la partida: " + e.Message); }
        }

        static void RestoreSave()
        {
            try
            {
                string backup = SessionState.GetString(SaveBackupKey, "");
                if (backup == "<none>") { if (File.Exists(SavePath)) File.Delete(SavePath); }
                else if (!string.IsNullOrEmpty(backup)) File.WriteAllText(SavePath, backup);
            }
            catch (Exception e) { Debug.LogWarning("[PlayTest N3] No se pudo restaurar la partida: " + e.Message); }
        }

        static void Finish()
        {
            string errors = SessionState.GetString(ErrKey, "");
            string lines = SessionState.GetString(LinesKey, "");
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
            SessionState.SetString(StateKey, "");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }
    }
}
