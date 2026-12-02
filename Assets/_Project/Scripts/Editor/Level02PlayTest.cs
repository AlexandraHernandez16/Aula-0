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
    /// Prueba automática en Play del flujo de los niveles 1 y 2 en dificultad MEDIA:
    /// menú → elegir dificultad → biblioteca (cámara de inicio, solo faltan linterna y hoja) → recoger → puerta (portal) →
    /// Nivel 2 (1 profesor hostil, 2 firmas, equipo conservado) → recoger firmas (reaparece la puerta) → salir → biblioteca
    /// (reaparece en la sala, sin instrucciones) → cualquier puerta → pantalla provisional del Nivel 3.
    ///
    /// Se lanza con «Aula 0 > Prueba de flujo Nivel 1-2 (Play)» o creando Library/aula0_playtest_l2.request.
    /// Resultado en Logs/aula0_playtest_l2.txt. Respalda y restaura tu partida guardada.
    /// El estado vive en SessionState porque entrar a Play recarga el dominio.
    /// </summary>
    [InitializeOnLoad]
    static class Level02PlayTest
    {
        const string StateKey = "a0_l2t_state", StartKey = "a0_l2t_start", LinesKey = "a0_l2t_lines", ErrKey = "a0_l2t_err", SaveBackupKey = "a0_l2t_savebackup", ModeKey = "a0_l2t_mode";
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_playtest_l2.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_playtest_l2.txt");
        static string SavePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");
        static double nextTick;

        static string State { get => SessionState.GetString(StateKey, ""); set { SessionState.SetString(StateKey, value); SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup); } }
        static double InState => EditorApplication.timeSinceStartup - SessionState.GetFloat(StartKey, 0f);

        static Level02PlayTest()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Aula 0/Prueba de flujo Nivel 1-2 (Play)")]
        static void Menu() => File.WriteAllText(RequestFile, "go");

        static void OnLog(string condition, string stack, LogType type)
        {
            if (State == "" || (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)) return;
            string cur = SessionState.GetString(ErrKey, "");
            if (cur.Split('\n').Length > 25) return;
            SessionState.SetString(ErrKey, cur + "[" + type + "] " + condition + "\n");
        }

        static void Say(string line)
        {
            SessionState.SetString(LinesKey, SessionState.GetString(LinesKey, "") + line + "\n");
        }

        static void Check(bool ok, string what) => Say((ok ? "  OK   " : "  FALLA ") + what);

        /// <summary>
        /// Fase 1: comprueba en Play que la dificultad elegida llegó a la IA, al aguante y a la linterna
        /// (lee por reflexión los valores efectivos que cada componente calculó al cargar el nivel).
        /// </summary>
        static void CheckDifficultyProfile()
        {
            var p = DifficultyInfo.Profile(Diff);
            const System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

            // Visión del hostil del Nivel 2: 11 m × multiplicador de la dificultad, entre 6 y 20 m.
            float expectedView = Mathf.Clamp(11f * p.viewMul, DifficultyInfo.MinViewDistance, DifficultyInfo.MaxViewDistance);
            if (TeacherAI.All.Count > 0)
            {
                var statsField = typeof(TeacherAI).GetField("stats", Priv);
                var stats = (TeacherAI.Stats)statsField.GetValue(TeacherAI.All[0]);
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
        static string Mode => SessionState.GetString(ModeKey, "medium");
        static Difficulty Diff => (Mode == "easy" || Mode == "flash") ? Difficulty.Easy : Mode == "hard" ? Difficulty.Hard : Difficulty.Medium;

        static void Shot(string name)
        {
            // Render síncrono: los canvas de pantalla pasan un instante a "Screen Space - Camera" para poder dibujarlos en una textura.
            var cam = Camera.main;
            if (cam == null) return;
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_ui");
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
            if (state == "")
            {
                if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                string mode = File.ReadAllText(RequestFile).Trim().ToLowerInvariant();
                if (mode != "easy" && mode != "hard" && mode != "flash") mode = "medium";
                File.Delete(RequestFile);
                BackupSave();
                SessionState.SetString(ModeKey, mode);
                SessionState.SetString(LinesKey, "== Prueba de flujo (dificultad: " + mode + ") ==\n");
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

        static PlayerRoot Player => PlayerRoot.Instance;

        static void Step(string state)
        {
            if (state.StartsWith("esc_") && StepEsc(state)) return;
            switch (state)
            {
                case "menu":
                {
                    var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    if (menu == null || InState < 1.5) return;
                    Check(true, "El menú principal (con la página de dificultad) se construye sin errores");
                    var t = typeof(MainMenuController);
                    var show = t.GetMethod("Show", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var pageType = t.GetNestedType("Page", System.Reflection.BindingFlags.NonPublic);
                    show.Invoke(menu, new object[] { Enum.ToObject(pageType, 3) }); // Page.Difficulty
                    State = "menu_shot";
                    return;
                }

                case "menu_shot":
                {
                    if (InState < 1.2) return;
                    Shot("ui_dificultad");
                    UnityEngine.Object.FindAnyObjectByType<MainMenuController>().StartGame(Diff);
                    State = "hub";
                    return;
                }

                case "hub":
                {
                    if (Scene != "Level_01_Library" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 2.5) return;
                    if (!GameUI.Instance.BriefingOpen && InState < 25) return; // las instrucciones aparecen un par de fotogramas después
                    Check(SaveSystem.CurrentDifficulty == Diff, "La dificultad elegida quedó en la partida: " + DifficultyInfo.Label(Diff));
                    Check(LevelManager.Instance.Level != null && LevelManager.Instance.Level.isHub, "El Nivel 1 está marcado como hub");
                    bool cam = Player.Inventory.HasItem("camera"), fl = Player.Inventory.HasItem("flashlight"), sheet = Player.Inventory.HasItem("no_adeudo");
                    var pickups = ActivePickups();
                    switch (Diff)
                    {
                        case Difficulty.Easy:
                            Check(cam && fl && sheet, "Fácil: empieza con la cámara, la linterna y la hoja de no adeudo");
                            Check(pickups.Count == 0, $"Fácil: no hay nada que buscar (hay {pickups.Count} objetos sueltos)");
                            Check(HandCamera.Instance.Unlocked && Flashlight.Instance.Unlocked, "Fácil: cámara y linterna desbloqueadas desde el inicio");
                            break;
                        case Difficulty.Medium:
                            Check(cam && !fl && !sheet, "Medio: empieza solo con la cámara");
                            Check(HandCamera.Instance.Unlocked, "Medio: la cámara está desbloqueada desde el inicio");
                            Check(pickups.Count == 2 && !pickups.Exists(p => p.Item.id == "camera"), $"Medio: solo hay que encontrar 2 objetos y ninguno es la cámara (hay {pickups.Count})");
                            break;
                        default:
                            Check(!cam && !fl && !sheet, "Difícil: empieza sin ningún objeto");
                            Check(pickups.Count == 3 && pickups.Exists(p => p.Item.id == "camera"), $"Difícil: hay que encontrar los 3 objetos, cámara incluida (hay {pickups.Count})");
                            break;
                    }
                    int doors = 0, noSpot = 0;
                    var badDoors = new List<string>();
                    foreach (var dr in UnityEngine.Object.FindObjectsByType<DoorInteractable>())
                    {
                        if (dr.IsEntranceGlass) continue;
                        doors++;
                        if (!LevelManager.TryFindReturnSpot(dr, out _, out _)) { noSpot++; badDoors.Add(dr.Id); }
                    }
                    Check(noSpot == 0, $"Al volver, el jugador cabe junto a CADA puerta de la biblioteca ({doors} puertas, {noSpot} sin hueco{(noSpot > 0 ? ": " + string.Join(", ", badDoors) : "")})");
                    Check(GameUI.Instance.BriefingOpen, "La pantalla de instrucciones se muestra al empezar");
                    Check(!LevelManager.Instance.PortalsOpen, "Las puertas todavía no son portales (falta cumplir la misión)");
                    if (Mode != "medium") CheckDifficultyProfile();   // aguante y linterna ya existen en la biblioteca; el profesor se comprueba en el Nivel 2 (modo medio)
                    State = Mode == "flash" ? "flash_a" : "hub_shot";
                    return;
                }

                case "flash_a":
                {
                    if (InState < 0.5) return;
                    GameUI.Instance.DismissBriefing();
                    var f = Flashlight.Instance;
                    f.Toggle();
                    var spot = f.Spot;
                    Say($"Linterna: encendida={f.IsOn}, tipo={spot.type}, intensidad={spot.intensity}, rango={spot.range}, ángulo={spot.spotAngle}/{spot.innerSpotAngle}, cookie={(spot.cookie != null ? spot.cookie.name : "ninguna")}, sombras={spot.shadows}");
                    Say($"Render: pipeline={(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name : "ninguno")}, calidad={QualitySettings.names[QualitySettings.GetQualityLevel()]}, luces extra por objeto={QualitySettings.pixelLightCount}");
                    Tp(new Vector3(22.8f, 0f, 11.8f), 0f);
                    State = "flash_b";
                    return;
                }

                case "flash_b":
                {
                    if (InState < 1.0) return;
                    Shot("flash_abierto");
                    Tp(new Vector3(9.0f, 0f, 8.0f), 0f);
                    State = "flash_c";
                    return;
                }

                case "flash_c":
                {
                    if (InState < 1.0) return;
                    Shot("flash_cerca_mesas");
                    Tp(new Vector3(23.0f, 0f, 19.5f), 180f);
                    State = "flash_d";
                    return;
                }

                case "flash_d":
                {
                    if (InState < 1.0) return;
                    Shot("flash_hacia_sur");
                    Finish();
                    return;
                }

                case "hub_shot":
                {
                    if (InState < 1.3) return;
                    Shot("ui_instrucciones_nivel1");
                    GameUI.Instance.DismissBriefing();
                    BeginEscCheck("Biblioteca", "hub_pick");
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
                    Check(MissionManager.Instance.IsMissionComplete, "Con el equipo reunido y la cámara usada, la misión del Nivel 1 se cumple");
                    var door = FirstDoor();
                    Check(door != null, "Hay puertas normales en la biblioteca");
                    if (door == null || Mode != "medium") { Finish(); return; }
                    SessionState.SetString("a0_l2t_door", door.Id);
                    door.Interact(Player.Interactor);
                    State = "to_l2";
                    return;
                }

                case "to_l2":
                {
                    if (Scene != "Level_02_Docencia1" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 2.5) return;
                    if (!GameUI.Instance.BriefingOpen && InState < 25) return;
                    Check(true, "Al abrir una puerta con el equipo reunido se carga el Nivel 2 (Docencia 1)");
                    Check(SaveSystem.Data.lastDoorId == SessionState.GetString("a0_l2t_door", "?"), "Se recordó por qué puerta de la biblioteca entró");
                    Check(Player.Inventory.HasItem("camera") && Player.Inventory.HasItem("flashlight") && Player.Inventory.HasItem("no_adeudo"), "El equipo (cámara, linterna, hoja) pasó al Nivel 2");
                    Check(HandCamera.Instance.Unlocked && Flashlight.Instance.Unlocked, "La cámara y la linterna siguen desbloqueadas");
                    Check(TeacherAI.All.Count == 1, $"Hay 1 profesor hostil (hay {TeacherAI.All.Count})");
                    CheckDifficultyProfile();
                    var sigs = ActivePickups().FindAll(p => p.Item.id.StartsWith("firma"));
                    Check(sigs.Count == 2, $"Hay 2 firmas repartidas por el nivel (hay {sigs.Count})");
                    if (sigs.Count == 2) Check(Vector3.Distance(sigs[0].transform.position, sigs[1].transform.position) > 8f, "Las 2 firmas están lejos una de otra");
                    Check(CameraRevealable.All.Count >= 2, "Las firmas brillan con la cámara (tienen CameraRevealable)");
                    Check(GameUI.Instance.BriefingOpen, "El Nivel 2 muestra sus instrucciones");
                    Check(MissionManager.Instance.CurrentObjective != null && MissionManager.Instance.CurrentObjective.id == "collect_signatures", "El primer objetivo es reunir las firmas");
                    var exit = ExitDoor();
                    Check(exit != null && !exit.gameObject.activeInHierarchy, "La puerta de regreso no existe todavía");
                    State = "l2_shot";
                    return;
                }

                case "l2_shot":
                {
                    if (InState < 1.3) return;
                    Shot("ui_instrucciones_nivel2");
                    GameUI.Instance.DismissBriefing();
                    BeginEscCheck("Nivel 2", "l2_pick");
                    return;
                }

                case "l2_pick":
                {
                    foreach (var sig in ActivePickups().FindAll(p => p.Item.id.StartsWith("firma"))) sig.Interact(Player.Interactor);
                    State = "l2_sigs";
                    return;
                }

                case "l2_sigs":
                {
                    var exit = ExitDoor();
                    if (exit == null || !exit.gameObject.activeInHierarchy) return;
                    Check(MissionManager.Instance.CurrentObjective != null && MissionManager.Instance.CurrentObjective.id == "return_library", "Con las 2 firmas, el objetivo pasa a «regresar a la biblioteca»");
                    Check(true, "Al reunir las firmas la puerta de salida reaparece");
                    Check(!SaveSystem.HasItem("firma_1") && !SaveSystem.HasItem("firma_2"), "Las firmas no se guardan como equipo permanente");

                    Transform guide = null;
                    foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                        if (tr.name == "ExitGuide" && tr.gameObject.scene.IsValid()) guide = tr;
                    Check(guide != null && guide.gameObject.activeInHierarchy && guide.childCount >= 10,
                        $"Al reunir las firmas aparecen las señales verdes de SALIDA ({(guide != null ? guide.childCount : 0)} señales)");

                    Tp(new Vector3(24f, 0f, 8.6f), 270f); // pasillo S mirando al oeste
                    State = "l2_guide_a";
                    return;
                }

                case "l2_guide_a":
                {
                    if (InState < 1.2) return;
                    Shot("guia_1_pasillo_S");
                    Tp(new Vector3(36f, 0f, 18.8f), 270f); // pasillo M mirando al oeste
                    State = "l2_guide_b";
                    return;
                }

                case "l2_guide_b":
                {
                    if (InState < 1.0) return;
                    Shot("guia_2_pasillo_M");
                    Tp(new Vector3(-1.6f, 0f, 21f), 180f); // conector oeste mirando al sur
                    State = "l2_guide_c";
                    return;
                }

                case "l2_guide_c":
                {
                    if (InState < 1.0) return;
                    Shot("guia_3_conector_oeste");
                    Tp(new Vector3(3.5f, 0f, 9.6f), 180f); // pasillo S frente al salón de inicio
                    State = "l2_guide_d";
                    return;
                }

                case "l2_guide_d":
                {
                    if (InState < 1.0) return;
                    Shot("guia_4_puerta_del_salon");
                    BeginEscCheck("Nivel 2 (con las firmas reunidas)", "l2_exit");
                    return;
                }

                case "l2_exit":
                {
                    ExitDoor().Interact(Player.Interactor);
                    State = "to_hub";
                    return;
                }

                case "to_hub":
                {
                    if (Scene != "Level_01_Library" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 3.0) return;
                    Check(true, "Al salir del Nivel 2 se vuelve a la biblioteca");
                    Check(LevelManager.Instance.HubResolved && LevelManager.Instance.PortalsOpen, "La biblioteca aparece resuelta: cualquier puerta lleva al siguiente nivel");
                    Check(SaveSystem.Data.levelsCompleted == 2, $"Progreso guardado: niveles superados = {SaveSystem.Data.levelsCompleted}");
                    Check(!GameUI.Instance.BriefingOpen, "No se repiten las instrucciones al volver");
                    Check(ActivePickups().Count == 0, "No vuelven a aparecer objetos en la biblioteca");
                    var level = LevelManager.Instance.Level;
                    Vector3 rp = level.returnPoint;
                    float rd = Vector3.Distance(new Vector3(Player.transform.position.x, 0, Player.transform.position.z), new Vector3(rp.x, 0, rp.z));
                    Check(level.hasReturnPoint && rd < 3.1f, $"Al volver, el jugador reaparece en la recepción de la biblioteca (a {rd:0.0} m del punto de regreso, posición {Player.transform.position.x:0.0}, {Player.transform.position.z:0.0})");
                    float yawDiff = Mathf.Abs(Mathf.DeltaAngle(Player.transform.eulerAngles.y, level.returnYaw));
                    Check(yawDiff < 5f, $"Mira hacia el mostrador (diferencia de ángulo {yawDiff:0} grados)");
                    Shot("recepcion_al_volver");
                    BeginEscCheck("Biblioteca (de regreso)", "hub_door2");
                    return;
                }

                case "hub_door2":
                {
                    var door = FirstDoor();
                    if (door != null) door.Interact(Player.Interactor);
                    State = "end_screen";
                    return;
                }

                case "end_screen":
                {
                    if (Application.CanStreamedLevelBeLoaded("Level_03_Docencia4"))
                    {
                        // Con el Nivel 3 construido, la puerta de la biblioteca ya no lleva a la pantalla provisional.
                        if (Scene != "Level_03_Docencia4" || LevelManager.Instance == null || Player == null || InState < 2.5) return;
                        Check(true, "Una puerta de la biblioteca lleva al Nivel 3 (Docencia 4), que ya existe");
                        Finish();
                        return;
                    }
                    if (!LevelManager.Instance.LevelFinished) return;
                    var screen = GameObject.Find("TransitionScreen");
                    if (screen == null || !screen.activeInHierarchy) return;
                    Check(true, "Una puerta de la biblioteca lleva al Nivel 3, que aún no existe: se muestra la pantalla provisional");
                    Finish();
                    return;
                }
            }
        }

        // ---------- Comprobación del menú de pausa con la tecla ESC real (entrada inyectada) ----------
        static void BeginEscCheck(string label, string next)
        {
            SessionState.SetString("a0_esc_label", label);
            SessionState.SetString("a0_esc_next", next);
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
            string label = SessionState.GetString("a0_esc_label", "");
            switch (state)
            {
                case "esc_down":
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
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
                    else State = SessionState.GetString("a0_esc_next", "");
                    return true;
                case "esc_up2":
                    if (InState < 0.35) return true;
                    KeyUp();
                    State = "esc_check2";
                    return true;
                case "esc_check2":
                    if (InState < 0.5) return true;
                    Check(!GameState.Paused, label + ": ESC otra vez cierra el menú y se puede seguir jugando");
                    State = SessionState.GetString("a0_esc_next", "");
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

        static LevelExitDoor ExitDoor()
        {
            var all = UnityEngine.Object.FindObjectsByType<LevelExitDoor>(FindObjectsInactive.Include);
            return all.Length > 0 ? all[0] : null;
        }

        static void BackupSave()
        {
            try
            {
                if (File.Exists(SavePath)) { SessionState.SetString(SaveBackupKey, File.ReadAllText(SavePath)); }
                else SessionState.SetString(SaveBackupKey, "<none>");
            }
            catch (Exception e) { Debug.LogWarning("[PlayTest] No se pudo respaldar la partida: " + e.Message); }
        }

        static void RestoreSave()
        {
            try
            {
                string backup = SessionState.GetString(SaveBackupKey, "");
                if (backup == "<none>") { if (File.Exists(SavePath)) File.Delete(SavePath); }
                else if (!string.IsNullOrEmpty(backup)) File.WriteAllText(SavePath, backup);
            }
            catch (Exception e) { Debug.LogWarning("[PlayTest] No se pudo restaurar la partida: " + e.Message); }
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
