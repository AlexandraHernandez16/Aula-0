using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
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
    /// Prueba automática en Play del Nivel 7 (Estacionamiento infinito), en dificultad FÁCIL:
    /// menú → biblioteca → (niveles 1-6 superados) una puerta carga el Nivel 7 → ambiente (cielo, niebla,
    /// plano lejano) → el estacionamiento se generó alrededor del jugador (pieza de inicio, bloques, NavMesh) → una sola firma,
    /// lejos, visible con la cámara → guardia hostil + 2 inofensivos con rutas que siguen al jugador → caminar con el
    /// CharacterController → el guardia patrulla, investiga (ruido y radio), persigue, busca y vuelve → escondite bajo una
    /// camioneta → captura: screamer y reinicio → de vuelta al Nivel 7: la distribución cambió → alejarse 230 m (los bloques
    /// se generan y reciclan, sin borde) → los inofensivos no se quedan atrás → 4 firmas, una tras otra → la salida aparece
    /// lejos → seguir los faros hasta la avenida y la pluma → biblioteca (niveles superados = 7).
    ///
    /// Menú «Aula 0 > Prueba de flujo Nivel 7 (Play)» o Library/aula0_playtest_l7.request. Resultado en
    /// Logs/aula0_playtest_l7.txt y capturas en Logs/shots_ui_l7. Respalda y restaura tu partida guardada.
    /// </summary>
    [InitializeOnLoad]
    static class Level07PlayTest
    {
        const string P = "a0_l7t_";
        const string SceneName = Level07Builder.SceneName;
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_playtest_l7.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_playtest_l7.txt");
        static string SavePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");
        static double nextTick;

        static string State { get => SessionState.GetString(P + "state", ""); set { SessionState.SetString(P + "state", value); SessionState.SetFloat(P + "start", (float)EditorApplication.timeSinceStartup); } }
        static double InState => EditorApplication.timeSinceStartup - SessionState.GetFloat(P + "start", 0f);
        static int Int(string k) => SessionState.GetInt(P + k, 0);
        static void SetInt(string k, int v) => SessionState.SetInt(P + k, v);
        static Vector3 Vec(string k) => SessionState.GetVector3(P + k, Vector3.zero);
        static void SetVec(string k, Vector3 v) => SessionState.SetVector3(P + k, v);

        static Level07PlayTest()
        {
            EditorApplication.update += Tick;
            EditorApplication.update += SampleFrame;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Aula 0/Prueba de flujo Nivel 7 (Play)")]
        static void Menu() => File.WriteAllText(RequestFile, "go");

        public static void StartFromBatch()
        {
            SessionState.SetInt(P + "batch", 1);
            File.WriteAllText(RequestFile, "go");
        }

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
        /// <summary>El guardia hostil de siempre (no el de las firmas, que se apaga al empezar para no interferir con el guion).</summary>
        static TeacherAI Guard => TeacherAI.All.Find(t => t != null && t.GetComponent<SignatureWatcher>() == null);

        static void Shot(string name)
        {
            var cam = Camera.main;
            if (cam == null) return;
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_ui_l7");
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

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextTick) return;
            nextTick = EditorApplication.timeSinceStartup + 0.2;

            string state = State;
            if (state != "" && EditorApplication.isPlaying && !Application.runInBackground) Application.runInBackground = true;
            if (state == "")
            {
                if (Int("exit_pending") == 1 && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    SetInt("exit_pending", 0);
                    int code = Int("exit_code");
                    SetInt("batch", 0);
                    Debug.Log("[PlayTest N7] Cierre en modo batch con código " + code);
                    EditorApplication.Exit(code);
                    return;
                }
                if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(RequestFile);
                if (SceneUtility.GetBuildIndexByScenePath(Level07Builder.ScenePath) < 0)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                    File.WriteAllText(ReportFile, "== Prueba de flujo del Nivel 7 ==\n  FALLA la escena " + SceneName + " no está en Build Settings. Construye antes el Nivel 7.\n== RESULTADO: 1 fallas ==\n");
                    if (Int("batch") == 1) EditorApplication.Exit(1);
                    return;
                }
                BackupSave();
                SessionState.SetString(P + "lines", "== Prueba de flujo del Nivel 7 (dificultad: fácil) ==\n");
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

        // ---------- Utilidades ----------
        static void Tp(Vector3 pos, float yaw)
        {
            var cc = Player.GetComponent<CharacterController>();
            cc.enabled = false;
            Player.transform.position = pos;
            cc.enabled = true;
            Player.Look.SetYaw(yaw);
        }

        static void LookAt(Vector3 target)
        {
            Vector3 d = target - Player.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) Player.Look.SetYaw(Quaternion.LookRotation(d).eulerAngles.y);
        }

        static bool OnNav(Vector3 p, float r, out Vector3 hit)
        {
            if (NavMesh.SamplePosition(p, out NavMeshHit h, r, NavMesh.AllAreas)) { hit = h.position; return true; }
            hit = p; return false;
        }

        static void WarpGuard(Vector3 pos, Vector3 lookAt)
        {
            var g = Guard;
            if (g == null) return;
            var agent = g.GetComponent<NavMeshAgent>();
            if (OnNav(pos, 3f, out var p)) agent.Warp(p);
            Vector3 d = lookAt - g.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) g.transform.rotation = Quaternion.LookRotation(d);
        }

        static string CurrentObjective()
        {
            var o = MissionManager.Instance != null ? MissionManager.Instance.CurrentObjective : null;
            return o != null ? o.id : "";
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

        static GameObject FindActive(string name)
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.name == name && t.gameObject.scene.IsValid() && t.gameObject.activeInHierarchy) return t.gameObject;
            return null;
        }

        static bool Exists(string name)
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.name == name && t.gameObject.scene.IsValid()) return true;
            return false;
        }

        // ---------- Recorrido ----------
        static ParkingWorld World => ParkingWorld.Instance;
        static ProgressiveSignatureSpawner Spawner => UnityEngine.Object.FindAnyObjectByType<ProgressiveSignatureSpawner>();
        static HeadlightGuide Guide => UnityEngine.Object.FindAnyObjectByType<HeadlightGuide>();
        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>Punto caminable a cierta distancia del jugador, en la dirección indicada (o cerca de ella).</summary>
        static bool NavAround(Vector3 from, Vector3 dir, float distance, out Vector3 p)
        {
            for (int k = 0; k < 12; k++)
            {
                Vector3 d = Quaternion.Euler(0f, (k % 2 == 0 ? 1 : -1) * k * 15f, 0f) * dir.normalized;
                if (OnNav(from + d * distance, 4f, out p)) return true;
            }
            p = from;
            return false;
        }

        static int CountPooled<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include).Length;

        static void Step(string state)
        {
            if (state.StartsWith("esc_") && StepEsc(state)) return;
            switch (state)
            {
                case "menu":
                {
                    if (InState < 1.5) return;
                    if (UnityEngine.Object.FindAnyObjectByType<MainMenuController>() == null && LevelManager.Instance == null) return;
                    if (UnityEngine.Object.FindAnyObjectByType<MainMenuController>() != null)
                    {
                        if (InState < 2.2) return; // termina el fundido de entrada
                        Shot("00_menu_principal");
                    }
                    // Partida de prueba: fácil (cámara, linterna y hoja) y niveles 1-6 superados: la siguiente puerta es el Nivel 7.
                    SaveSystem.NewGame(Difficulty.Easy);
                    SaveSystem.Data.levelsCompleted = 6;
                    SaveSystem.Save();
                    LevelManager.LoadLevel(1);
                    State = "hub";
                    return;
                }

                case "hub":
                {
                    if (Scene != "Level_01_Library" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 2.5) return;
                    if (GameUI.Instance.BriefingOpen) GameUI.Instance.DismissBriefing();
                    Check(LevelManager.Instance.PortalsOpen, "Con 6 niveles superados, la biblioteca está resuelta: las puertas son portales");
                    var door = FirstDoor();
                    if (door == null) { Say("FALLA no hay puertas normales en la biblioteca"); Finish(); return; }
                    door.Interact(Player.Interactor);
                    State = "to_l7";
                    return;
                }

                case "to_l7":
                {
                    if (Scene != SceneName || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 2.5) return;
                    if (!GameUI.Instance.BriefingOpen && InState < 25) return;
                    if (Spawner == null || Spawner.SpawnedCount < 1) { if (InState < 20) return; }
                    Check(true, "Con los niveles 1-6 superados, la puerta de la biblioteca lleva al Nivel 7 (Estacionamiento)");
                    var lvl = LevelManager.Instance.Level;
                    Check(lvl != null && lvl.levelIndex == 7 && lvl.returnsToHub && !lvl.isHub, "Level_07: índice 7, devuelve a la biblioteca");
                    Check(Player.Inventory.HasItem("camera") && Player.Inventory.HasItem("flashlight") && Player.Inventory.HasItem("no_adeudo"), "El equipo pasó al Nivel 7");
                    Check(GameUI.Instance.BriefingOpen, "El Nivel 7 muestra sus instrucciones breves");
                    Check(CurrentObjective() == "collect_signatures_est", "El primer objetivo es reunir las firmas del estacionamiento");

                    // Ambiente de hora azul.
                    var cam = Player.Look.Camera;
                    var atmo = UnityEngine.Object.FindAnyObjectByType<BlueHourAtmosphere>();
                    Check(atmo != null && atmo.ConfiguredCamera == cam, "BlueHourAtmosphere configuró la cámara del jugador");
                    Check(cam.farClipPlane >= 200f && cam.clearFlags == CameraClearFlags.Skybox, $"Cielo visible y plano lejano largo ({cam.farClipPlane:0} m, {cam.clearFlags})");
                    var urp = cam.GetUniversalAdditionalCameraData();
                    Check(urp != null && urp.requiresDepthOption == CameraOverrideOption.On, "La cámara pide textura de profundidad (bruma y haces suaves)");
                    Check(RenderSettings.fog && RenderSettings.fogMode == FogMode.ExponentialSquared && RenderSettings.skybox != null && RenderSettings.skybox.shader.name == "Aula0/BlueHourSky", "Niebla exponencial y cielo de hora azul");

                    // Estacionamiento generado alrededor del jugador.
                    var w = World;
                    Check(w != null && w.IsReady, "ParkingWorld generó el estacionamiento antes del primer fotograma");
                    if (w == null) { Finish(); return; }
                    Check(w.IsLoaded(Vector2Int.zero) && w.DescribeChunk(Vector2Int.zero) == "inicio", "El jugador aparece en la pieza de inicio (puerta de Docencia 1 y andador)");
                    Check(w.LoadedChunkCount >= 15 && w.LoadedChunkCount <= 69, $"Bloques cargados alrededor del jugador: {w.LoadedChunkCount}");
                    Check(OnNav(Player.transform.position, 1.5f, out _), "El jugador aparece sobre el NavMesh (generado al cargar)");
                    Check(Physics.Raycast(Player.transform.position + Vector3.up, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore), "Hay suelo con colisión bajo el jugador");
                    SetInt("seed1", w.Seed);
                    SessionState.SetString(P + "layout1", w.LayoutSignature(3));
                    Say($"  ·    Semilla de esta visita: {w.Seed}. Bloques vecinos: {w.DescribeChunk(new Vector2Int(1, 0))}, {w.DescribeChunk(new Vector2Int(-1, 1))}, {w.DescribeChunk(new Vector2Int(0, 1))}…");
                    SetInt("cars_start", CountPooled<CarLights>());

                    // Enemigos.
                    Check(TeacherAI.All.Count == 2, $"Hay 2 guardias hostiles: el de siempre y el de las firmas (hay {TeacherAI.All.Count})");
                    var watcher = UnityEngine.Object.FindAnyObjectByType<SignatureWatcher>();
                    Check(watcher != null && watcher.GetComponent<GuardScreamer>() != null && watcher.GetComponent<GuardLeash>() != null && watcher.Route != null,
                          "El guardia de las firmas tiene screamer, correa y ruta propia");
                    if (watcher != null)
                    {
                        var cur = Spawner != null ? Spawner.Current : null;
                        bool snapped = cur != null && watcher.SnapToCurrent();
                        float dw = cur != null ? Flat(watcher.transform.position, cur.transform.position) : -1f;
                        float dp = Flat(watcher.transform.position, Player.transform.position);
                        Check(cur != null && snapped && watcher.Watched == cur && dw <= 23f && dp >= 25f,
                              $"El guardia de las firmas reaparece junto a la firma activa ({dw:0} m de ella, {dp:0} m del jugador)");
                        Check(watcher.Route.HasFocus && Flat(watcher.Route.Center, cur != null ? cur.transform.position : Vector3.zero) < 1.5f && watcher.GetComponent<GuardLeash>().HasAnchor,
                              "Su ruta rodea la firma activa y su correa está anclada a ella");
                        // El resto del guion (patrulla, investigación, persecución, escondite y captura) usa al guardia de siempre.
                        watcher.gameObject.SetActive(false);
                    }
                    int harmless = UnityEngine.Object.FindObjectsByType<HarmlessTeacherAI>().Length;
                    Check(harmless == 2, $"Hay 2 guardias inofensivos (hay {harmless})");
                    var g = Guard;
                    Check(g != null && g.GetComponent<GuardScreamer>() != null && g.GetComponent<GuardRadioSweep>() != null && g.GetComponentInChildren<GuardVisual>() != null, "El guardia hostil tiene screamer, radio y animación propia");
                    Check(g != null && g.GetComponent<NavMeshAgent>().isOnNavMesh, "El guardia hostil está sobre el NavMesh generado");
                    foreach (var h in UnityEngine.Object.FindObjectsByType<HarmlessTeacherAI>())
                    {
                        var hv = h.GetComponentInChildren<GuardVisual>();
                        Check(hv != null && h.GetComponent<TeacherAI>() == null && h.GetComponent<GuardScreamer>() == null && h.GetComponent<GuardLeash>() != null, $"{h.name}: mismo modelo de guardia, sin IA hostil ni screamer, con correa");
                    }
                    int routes = 0;
                    foreach (var r in UnityEngine.Object.FindObjectsByType<DynamicPatrolRoute>())
                    {
                        var pr = r.GetComponent<PatrolRoute>();
                        float maxD = 0f;
                        for (int i = 0; i < pr.Count; i++) maxD = Mathf.Max(maxD, Flat(pr.GetPoint(i), Player.transform.position));
                        if (r.Recenters > 0 && maxD < 60f) routes++;
                    }
                    Check(routes == 3, $"Las 3 rutas de patrullaje se colocaron alrededor del jugador ({routes})");

                    // Firmas: una sola a la vez, a distancia y visible con la cámara.
                    var sp = Spawner;
                    Check(sp != null && sp.SpawnedCount == 1 && sp.Current != null && sp.Current.activeInHierarchy, $"Hay UNA firma colocada (de {(sp != null ? sp.Total : 0)})");
                    if (sp != null && sp.Current != null)
                    {
                        float d = Flat(sp.Current.transform.position, Player.transform.position);
                        Check(d >= 30f && d <= 100f, $"La primera firma está lejos: a {d:0} m, en «{(sp.CurrentAnchor != null ? sp.CurrentAnchor.label : "?")}»");
                        Check(sp.Current.GetComponent<CameraRevealable>() != null, "La firma se revela con la cámara (CameraRevealable)");
                    }
                    var guide = Guide;
                    Check(guide != null && !guide.Started && !w.HasExit, "La secuencia de faros existe, no ha empezado y la salida todavía no existe");
                    Check(ExitDoor() == null, "No hay salida en el estacionamiento hasta reunir las firmas");
                    int hides = 0;
                    foreach (var h in UnityEngine.Object.FindObjectsByType<HideSpot>()) if (h.isActiveAndEnabled) hides++;
                    Check(hides >= 2, $"Hay camionetas escondite cerca ({hides})");
                    State = "l7_shot";
                    return;
                }

                case "l7_shot":
                    if (InState < 1.2) return;
                    Shot("01_instrucciones_nivel7");
                    GameUI.Instance.DismissBriefing();
                    SetInt("walk_n", 0);
                    State = "l7_walk";
                    return;

                case "l7_walk":
                {
                    // Camina de verdad con el CharacterController por el andador (sube su borde de 12 cm) hasta su final.
                    var cc = Player.GetComponent<CharacterController>();
                    Vector3 target = new Vector3(0f, 0f, 2.3f);
                    Vector3 flat = new Vector3(target.x - Player.transform.position.x, 0f, target.z - Player.transform.position.z);
                    int n = Int("walk_n");
                    SetInt("walk_n", n + 1);
                    if (flat.magnitude > 0.4f && n < 300) { cc.Move(flat.normalized * Mathf.Min(0.6f, flat.magnitude) + Vector3.down * 0.3f); return; }
                    Check(flat.magnitude <= 0.4f, $"El jugador camina por el andador hasta su final ({Player.transform.position.x:0.0}, {Player.transform.position.y:0.00}, {Player.transform.position.z:0.0})");
                    Player.Look.SetYaw(0f);
                    State = "l7_walk_shot";
                    return;
                }

                case "l7_walk_shot":
                    if (InState < 0.8) return;
                    Shot("02_fin_del_andador");
                    BeginEscCheck("Nivel 7", "l7_pad");
                    return;

                // ---------- Mando: L3 se pulsa una vez para correr ----------
                case "l7_pad":
                {
                    if (Application.isBatchMode)
                    {
                        SessionState.SetInt(P + "bg_pad", (int)InputSystem.settings.backgroundBehavior);
                        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    }
                    var pad = InputSystem.AddDevice<Gamepad>("PruebaL3");
                    pad.MakeCurrent();
                    Player.Look.SetYaw(180f); // de regreso por el andador: hay espacio libre
                    InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, 1f) }.WithButton(GamepadButton.LeftStick));
                    State = "l7_pad_up";
                    return;
                }

                case "l7_pad_up":
                    if (InState < 0.25) return;
                    InputSystem.QueueStateEvent(Gamepad.current, new GamepadState { leftStick = new Vector2(0f, 1f) });
                    State = "l7_pad_running";
                    return;

                case "l7_pad_running":
                {
                    if (InState < 0.6) return;
                    var motor = Player.GetComponent<PlayerMotor>();
                    Check(Aula0.Core.PlayerInput.SprintHeld && motor.IsRunning, $"Mando: pulsar L3 una vez basta para correr (sin mantenerlo; corriendo: {motor.IsRunning})");
                    InputSystem.QueueStateEvent(Gamepad.current, new GamepadState());
                    State = "l7_pad_stop";
                    return;
                }

                case "l7_pad_stop":
                {
                    if (InState < 0.8) return;
                    Check(!Aula0.Core.PlayerInput.SprintHeld, "Mando: al soltar el stick se deja de correr");
                    foreach (var d in new List<InputDevice>(InputSystem.devices)) if (d.name.StartsWith("PruebaL3")) InputSystem.RemoveDevice(d);
                    if (Application.isBatchMode) InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)SessionState.GetInt(P + "bg_pad", 0);
                    State = "l7_camera";
                    return;
                }

                case "l7_camera":
                {
                    if (HandCamera.Instance == null) { Check(false, "Hay cámara de mano"); State = "l7_patrol"; return; }
                    if (!HandCamera.Instance.IsOn) HandCamera.Instance.Toggle();
                    LookAt(Spawner.Current.transform.position);
                    State = "l7_camera_check";
                    return;
                }

                case "l7_camera_check":
                {
                    if (InState < 1.2) return;
                    var sig = Spawner.Current;
                    var r = sig.GetComponent<CameraRevealable>();
                    var aura = sig.transform.Find("CameraAura");
                    float d = Vector3.Distance(Player.Look.Camera.transform.position, sig.transform.position);
                    Check(r != null && r.IsRevealed && aura != null && aura.GetComponent<Renderer>().enabled,
                        $"Con la cámara encendida, la firma brilla y su halo se ve a través de la niebla desde {d:0} m");
                    Shot("03_camara_revela_la_firma_lejana");
                    HandCamera.Instance.Toggle();
                    SetVec("guard_pos", Guard.transform.position);
                    var h = UnityEngine.Object.FindAnyObjectByType<HarmlessTeacherAI>();
                    SetVec("harmless_pos", h != null ? h.transform.position : Vector3.zero);
                    State = "l7_patrol";
                    return;
                }

                case "l7_patrol":
                {
                    if (InState < 5) return;
                    var g = Guard;
                    float moved = Vector3.Distance(g.transform.position, Vec("guard_pos"));
                    Check(moved > 2f && (g.State == TeacherState.Patrol || g.State == TeacherState.ReturnToPatrol), $"El guardia patrulla (se movió {moved:0.0} m, estado {g.State})");
                    var h = UnityEngine.Object.FindAnyObjectByType<HarmlessTeacherAI>();
                    float hm = h != null ? Vector3.Distance(h.transform.position, Vec("harmless_pos")) : 0f;
                    Check(hm > 1f, $"Un guardia inofensivo sigue su ronda ({hm:0.0} m)");
                    Vector3 noise = g.transform.position + g.transform.right * 8f;
                    if (OnNav(noise, 4f, out var n)) noise = n;
                    TeacherAI.NotifyLoudNoise(noise, 60f);
                    State = "l7_investigate";
                    return;
                }

                case "l7_investigate":
                {
                    if (InState < 0.5) return;
                    var g = Guard;
                    Check(g.State == TeacherState.Investigate, $"Un ruido fuerte lo hace investigar (estado {g.State})");
                    var sweep = g.GetComponent<GuardRadioSweep>();
                    if (NavAround(Player.transform.position, Vector3.left, 40f, out var far)) WarpGuard(far, Player.transform.position);
                    int before = sweep.SweepCount;
                    bool ok = sweep.TrySweep(Player.transform.position);
                    float d = Vector3.Distance(sweep.LastSweepPoint, Player.transform.position);
                    Check(ok && sweep.SweepCount == before + 1 && d >= 10f && d <= 30f, $"La radio lo manda a una zona aproximada cerca del jugador (a {d:0.0} m de él, nunca a su posición exacta)");
                    State = "l7_hide";
                    return;
                }

                case "l7_hide":
                {
                    HideSpot best = null; float bd = float.MaxValue;
                    foreach (var s in UnityEngine.Object.FindObjectsByType<HideSpot>())
                    {
                        float d = Flat(s.transform.position, Player.transform.position);
                        if (d < bd) { bd = d; best = s; }
                    }
                    if (best == null) { Check(false, "Hay un escondite bajo una camioneta"); State = "l7_chase"; return; }
                    if (NavAround(best.transform.position, Vector3.right, 35f, out var far)) WarpGuard(far, best.transform.position);
                    Tp(best.ExitPoint.position + Vector3.up * 0.05f, best.ExitPoint.eulerAngles.y + 180f);
                    best.Interact(Player.Interactor);
                    State = "l7_hidden";
                    return;
                }

                case "l7_hidden":
                {
                    if (InState < 0.8) return;
                    var hide = Player.Hide;
                    Check(hide.IsHidden, "E bajo la camioneta: el jugador queda escondido");
                    Check(hide.Spot != null && hide.Spot.CameraHeight < 0.4f && Player.transform.position.y < 0.25f, $"La vista queda a ras de suelo, bajo la carrocería (pies a {Player.transform.position.y:0.00} m)");
                    WarpGuard(Player.transform.position + Player.transform.forward * 3f, Player.transform.position);
                    State = "l7_hidden_shot";
                    return;
                }

                case "l7_hidden_shot":
                    if (InState < 0.6) return;
                    Shot("04_escondido_bajo_la_camioneta");
                    State = "l7_hidden_wait";
                    return;

                case "l7_hidden_wait":
                {
                    if (InState < 3.0) return;
                    var g = Guard;
                    Check(!GameState.Captured && g.State != TeacherState.Chase && g.State != TeacherState.Capture && !g.CanSeePlayer && g.Awareness < 0.01f,
                        $"Con el jugador escondido el guardia a 3 m no lo detecta (estado {g.State}, alerta {g.Awareness:0.00})");
                    if (NavAround(Player.transform.position, Vector3.right, 35f, out var far)) WarpGuard(far, Player.transform.position);
                    Player.Hide.Exit();
                    State = "l7_unhide";
                    return;
                }

                case "l7_unhide":
                {
                    if (InState < 1.0) return;
                    var hide = Player.Hide;
                    var cc = Player.GetComponent<CharacterController>();
                    Check(!hide.IsBusy && cc.enabled, "Al salir del escondite se recupera el control");
                    Vector3 before = Player.transform.position;
                    cc.Move(Player.transform.forward * 0.6f + Vector3.down * 0.2f);
                    float moved = Flat(before, Player.transform.position);
                    Check(moved > 0.3f, $"La salida del escondite está libre: el jugador no queda atorado (avanzó {moved:0.00} m)");
                    State = "l7_chase";
                    return;
                }

                case "l7_chase":
                {
                    // Bajo el andador techado: el guardia lo ve de frente a 5 m con la linterna encendida.
                    var flash = Flashlight.Instance;
                    if (flash != null && !flash.IsOn) flash.Toggle();
                    Tp(new Vector3(0f, 0.17f, -4f), 180f);
                    WarpGuard(new Vector3(0f, 0.12f, -9f), Player.transform.position);
                    State = "l7_chase_check";
                    return;
                }

                case "l7_chase_check":
                {
                    var g = Guard;
                    if (g.State != TeacherState.Chase && InState < 4) return;
                    Check(g.State == TeacherState.Chase, $"Al verlo, el guardia lo persigue (estado {g.State})");
                    Shot("05_persecucion");
                    var flash = Flashlight.Instance;
                    if (flash != null && flash.IsOn) flash.Toggle();
                    // El jugador "escapa": lejos y fuera de su vista.
                    if (NavAround(Player.transform.position, new Vector3(1f, 0f, 1f), 55f, out var far)) Tp(far + Vector3.up * 0.05f, 45f);
                    State = "l7_search";
                    return;
                }

                case "l7_search":
                {
                    var g = Guard;
                    if (g.State != TeacherState.Search && InState < 20) return;
                    Check(g.State == TeacherState.Search, $"Al perderlo de vista, el guardia lo busca (estado {g.State})");
                    State = "l7_return";
                    return;
                }

                case "l7_return":
                {
                    var g = Guard;
                    if (g.State != TeacherState.ReturnToPatrol && g.State != TeacherState.Patrol && InState < 25) return;
                    Check(g.State == TeacherState.ReturnToPatrol || g.State == TeacherState.Patrol, $"Después de buscar, vuelve a su ronda (estado {g.State})");
                    State = "l7_capture";
                    return;
                }

                case "l7_capture":
                {
                    Tp(new Vector3(0f, 0.17f, -4f), 180f);
                    WarpGuard(new Vector3(0f, 0.12f, -5.4f), Player.transform.position);
                    SetInt("screams_before", GuardScreamer.PlayCount);
                    State = "l7_captured";
                    return;
                }

                case "l7_captured":
                {
                    if (!GameState.Captured && InState < 5) return;
                    Check(GameState.Captured, "El guardia atrapa al jugador al alcanzarlo");
                    var scr = Guard != null ? Guard.GetComponent<GuardScreamer>() : null;
                    Check(GuardScreamer.PlayCount == Int("screams_before") + 1 && scr != null && scr.IsPlaying, "La captura dispara el screamer del guardia");
                    State = "l7_scream_shot";
                    return;
                }

                case "l7_scream_shot":
                    if (InState < 0.15) return;
                    Shot("06_screamer");
                    State = "l7_capture_screen";
                    return;

                case "l7_capture_screen":
                {
                    var scr = Guard != null ? Guard.GetComponent<GuardScreamer>() : null;
                    if ((scr != null && scr.IsPlaying) && InState < 6) return;
                    if (InState < 0.4) return;
                    Check(scr == null || !scr.IsPlaying, "El screamer termina solo (≈2 s)");
                    Check(FindActive("CaptureScreen") != null, "Después aparece la pantalla de captura de siempre");
                    Check(FindActive("GuardScreamer") == null, "La capa del screamer se retiró");
                    // Flujo global sin cambios: al entrar a un nivel >= 6 se marca el checkpoint del Nivel 6 (SaveSystem.SetCurrentLevel).
                    Check(SaveSystem.Data.checkpointReached && SaveSystem.RestartLevelIndex == SaveSystem.CheckpointLevel && SaveSystem.Data.currentLevel == SaveSystem.CheckpointLevel,
                        $"La captura reinicia desde el checkpoint del Nivel 6 (nivel guardado {SaveSystem.Data.currentLevel}, checkpoint {SaveSystem.Data.checkpointReached})");
                    Check(SaveSystem.Data.levelsCompleted == 6 && SaveSystem.HasItem("camera"), $"Con checkpoint se conservan el equipo y el progreso (superados {SaveSystem.Data.levelsCompleted})");
                    Shot("07_pantalla_de_captura");
                    LevelManager.Instance.RestartAfterCapture();
                    State = "after_capture";
                    return;
                }

                case "after_capture":
                {
                    if (LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 2.5) return;
                    if (Scene != "Level_06_Rectoria" && InState < 30) return;
                    // El Nivel 6 (Rectoría) existe: «Reintentar» debe cargar el checkpoint, nunca la biblioteca.
                    Check(Scene == "Level_06_Rectoria" && LevelManager.Instance.Level.levelIndex == SaveSystem.CheckpointLevel,
                        $"«Reintentar» carga el checkpoint (Nivel 6, Rectoría); escena cargada: {Scene}");
                    Check(Player.Inventory.HasItem("camera") && Player.Inventory.HasItem("flashlight"), "Se reinicia con el equipo");
                    Say("  ·    El resto de la prueba vuelve por la biblioteca.");
                    LevelManager.LoadLevel(1);
                    State = "after_capture_hub";
                    return;
                }

                case "after_capture_hub":
                {
                    if (Scene != "Level_01_Library" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 1.5) return;
                    if (GameUI.Instance.BriefingOpen) GameUI.Instance.DismissBriefing();
                    foreach (var p in ActivePickups()) p.Interact(Player.Interactor);
                    if (HandCamera.Instance != null && !HandCamera.Instance.IsOn) HandCamera.Instance.Toggle();
                    State = "hub_again";
                    return;
                }

                case "hub_again":
                {
                    if (!LevelManager.Instance.PortalsOpen) return;
                    if (HandCamera.Instance != null && HandCamera.Instance.IsOn) HandCamera.Instance.Toggle();
                    SaveSystem.Data.levelsCompleted = 6;
                    SaveSystem.Save();
                    FirstDoor().Interact(Player.Interactor);
                    State = "to_l7_again";
                    return;
                }

                case "to_l7_again":
                {
                    if (Scene != SceneName || LevelManager.Instance == null || Player == null || GameUI.Instance == null || World == null || InState < 2.5) return;
                    if (GameUI.Instance.BriefingOpen) GameUI.Instance.DismissBriefing();
                    Check(true, "De vuelta en el Nivel 7 tras la captura");
                    var w = World;
                    string layout = w.LayoutSignature(3);
                    Check(w.Seed != Int("seed1") && layout != SessionState.GetString(P + "layout1", ""),
                        $"Cada visita es distinta: semilla {Int("seed1")} → {w.Seed}, y cambió la distribución de bloques alrededor del inicio");
                    Check(w.DescribeChunk(Vector2Int.zero) == "inicio", "…pero siempre se empieza en la misma pieza de inicio");
                    // Para probar la carga de bloques, las firmas, los faros y la salida sin interferencias se retira a los dos
                    // guardias hostiles (ya se probaron arriba); los inofensivos se quedan para comprobar que no se pierden.
                    foreach (var t in new List<TeacherAI>(TeacherAI.All)) t.gameObject.SetActive(false);
                    SetInt("hop", 0);
                    SetInt("max_chunks", w.LoadedChunkCount);
                    SetInt("built0", w.TotalBuilt);
                    frameMax = 0f; frameSum = 0f; frameCount = 0;
                    State = "l7_stream";
                    return;
                }

                // ---------- Mundo infinito: alejarse ~230 m del inicio en saltos de 28 m ----------
                case "l7_stream":
                {
                    var w = World;
                    int hop = Int("hop");
                    SetInt("max_chunks", Mathf.Max(Int("max_chunks"), w.LoadedChunkCount));
                    if (hop > 0)
                    {
                        // Espera a que el bloque bajo el jugador exista y el NavMesh lo cubra.
                        bool ground = Physics.Raycast(Player.transform.position + Vector3.up * 2f, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore);
                        bool nav = OnNav(Player.transform.position, 2.5f, out _);
                        if ((!ground || !nav) && InState < 8) return;
                        if (!ground || !nav) Check(false, $"Salto {hop}: {(ground ? "" : "sin suelo ")}{(nav ? "" : "sin NavMesh ")}bajo el jugador tras 8 s");
                        if (InState < 1.6) return;
                    }
                    if (hop >= 8)
                    {
                        Vector3 pp = Player.transform.position;
                        float dist = Flat(pp, Level07Builder.PlayerSpawn);
                        Check(dist > 200f, $"El jugador se alejó {dist:0} m del inicio sin encontrar un borde");
                        Check(!w.IsLoaded(Vector2Int.zero), "La pieza de inicio quedó atrás y se recicló");
                        Check(Int("max_chunks") <= 69, $"Nunca hubo más de 69 bloques cargados (máximo {Int("max_chunks")})");
                        Check(w.TotalBuilt - Int("built0") >= 20, $"Se generaron {w.TotalBuilt - Int("built0")} bloques nuevos por el camino");
                        int cars = CountPooled<CarLights>();
                        Check(cars <= Int("cars_start") * 3 + 60, $"Los autos se reciclan en lugar de acumularse ({Int("cars_start")} al inicio, {cars} ahora, contando la reserva)");
                        Check(w.MaxBuildMs < 60f, $"Generar un bloque tarda poco: {w.AvgBuildMs:0.0} ms en promedio, {w.MaxBuildMs:0.0} ms el peor (uno por fotograma)");
                        if (frameCount > 0) Say($"  ·    Fotogramas durante la caminata (modo {(Application.isBatchMode ? "batch" : "editor")}): {frameSum / frameCount * 1000f:0.0} ms en promedio, {frameMax * 1000f:0} ms el peor.");
                        Shot("08_lejos_del_inicio");
                        State = "l7_leash";
                        return;
                    }
                    Vector3 dir = new Vector3(1f, 0f, 0.35f).normalized;
                    Vector3 target = Level07Builder.PlayerSpawn + dir * (28f * (hop + 1));
                    target.z = Mathf.Round(target.z / 17f) * 17f; // sobre un pasillo (centro o borde de un bloque)
                    // Primero sobre el NavMesh si ya existe ahí; si no, a nivel del suelo (el bloque se genera en un momento).
                    Vector3 p = OnNav(target, 6f, out var hit) ? hit : new Vector3(target.x, 0.6f, target.z);
                    Tp(p + Vector3.up * 0.05f, Quaternion.LookRotation(dir).eulerAngles.y);
                    SetInt("hop", hop + 1);
                    State = "l7_stream";
                    return;
                }

                case "l7_leash":
                {
                    // Los guardias inofensivos no se quedan atrás: reaparecen cerca, fuera de la vista.
                    bool allNear = true; float worst = 0f;
                    foreach (var h in UnityEngine.Object.FindObjectsByType<HarmlessTeacherAI>())
                    {
                        float d = Flat(h.transform.position, Player.transform.position);
                        worst = Mathf.Max(worst, d);
                        if (d > 80f || !h.GetComponent<NavMeshAgent>().isOnNavMesh) allNear = false;
                    }
                    if (!allNear && InState < 12) return;
                    var sp = Spawner;
                    if (sp.Current != null && sp.Relocations == 0 && InState < 14) return;
                    int relocations = 0;
                    foreach (var l in UnityEngine.Object.FindObjectsByType<GuardLeash>()) relocations += l.Relocations;
                    Check(allNear, $"Los guardias inofensivos siguen cerca del jugador (el más lejano a {worst:0} m; {relocations} reapariciones)");
                    float sd = sp.Current != null ? Flat(sp.Current.transform.position, Player.transform.position) : 999f;
                    Check(sp.Relocations >= 1 && sd <= 110f, $"La firma que quedó lejos reapareció a la vista de la cámara ({sp.Relocations} veces; ahora a {sd:0} m)");
                    SetInt("sig", sp.SpawnedCount - 1);
                    SetInt("hunt", 0); SetInt("hunt_tp", 0);
                    State = "l7_hunt";
                    return;
                }

                // ---------- Segundo objetivo: los 3 autos únicos (se revisan antes que las firmas: queda diferido) ----------
                case "l7_hunt":
                {
                    var hunt = CarHunt.Instance;
                    var w = World;
                    int i = Int("hunt");
                    if (hunt == null) { Check(false, "Existe el objetivo de los autos (CarHunt)"); State = "l7_approach"; return; }
                    if (i == 0 && Int("hunt_tp") == 0)
                    {
                        Check(hunt.Total == 3 && hunt.FoundCount == 0, $"Objetivo de los autos: 3 autos únicos por encontrar ({hunt.FoundCount}/{hunt.Total})");
                        bool allPlaced = true;
                        for (int k = 0; k < hunt.Total; k++) allPlaced &= hunt.IsPlaced(k);
                        Check(allPlaced, "Los 3 autos tienen un cajón reservado en el estacionamiento");
                        Say($"  ·    Tras alejarse {Flat(Player.transform.position, Level07Builder.PlayerSpawn):0} m del inicio, los autos que quedaron atrás se reubicaron {hunt.Relocations} veces.");
                        int generic = 0, genericPaint = 0;
                        foreach (var car in UnityEngine.Object.FindObjectsByType<CarLights>())
                        {
                            if (car.GetComponentInParent<ParkingWorld>() == null || !car.gameObject.activeInHierarchy) continue;
                            var ht = car.GetComponent<CarHuntTarget>();
                            if (ht != null && ht.TargetIndex >= 0) continue;
                            var body = car.transform.Find("Body");
                            var mesh = body != null ? body.GetComponent<MeshFilter>().sharedMesh : null;
                            if (mesh == null || !(mesh.name.Contains("SedanGT") || mesh.name.Contains("Crossover") || mesh.name.Contains("HatchSport"))) continue;
                            generic++;
                            string paint = body.GetComponent<MeshRenderer>().sharedMaterials[0].name;
                            if (paint.Contains("Yellow") || paint.Contains("ElectricBlue") || paint.Contains("Lime")) genericPaint++;
                        }
                        Check(genericPaint == 0, $"Las copias normales de esos modelos son raras y nunca llevan el color de los autos únicos ({generic} copias a la vista, {genericPaint} con el color)");
                    }
                    if (i >= hunt.Total)
                    {
                        var mm = MissionManager.Instance;
                        Check(hunt.FoundCount == hunt.Total, $"Se encontraron los {hunt.Total} autos ({hunt.FoundCount}/{hunt.Total})");
                        Check(mm.ProgressSuffix("find_cars").Trim() == $"({hunt.Total}/{hunt.Total})", $"El objetivo de los autos muestra el avance «{mm.ProgressSuffix("find_cars").Trim()}»");
                        Check(CurrentObjective() == "collect_signatures_est" && !mm.IsCompleted("collect_signatures_est") && !mm.IsCompleted("find_cars"),
                            "Los objetivos van en orden: con los autos antes que las firmas, «find_cars» queda diferido y siguen pidiéndose las firmas");
                        Check(ExitDoor() == null && !w.HasExit, "Encontrar los autos sin las firmas no hace aparecer la salida");
                        State = "l7_approach";
                        return;
                    }
                    Vector3 pos = hunt.TargetPosition(i);
                    if (Int("hunt_tp") == 0)
                    {
                        // Como haría el jugador: llega a unos 18 m del auto y espera a que se genere su bloque.
                        Vector3 toward = pos - Player.transform.position; toward.y = 0f;
                        Vector3 target = pos - toward.normalized * 18f;
                        target.z = Mathf.Round(target.z / 17f) * 17f;
                        Vector3 p = OnNav(target, 6f, out var hit) ? hit : new Vector3(target.x, 0.6f, target.z);
                        Tp(p + Vector3.up * 0.05f, Quaternion.LookRotation(toward.sqrMagnitude > 0.01f ? toward : Vector3.forward).eulerAngles.y);
                        SetInt("hunt_tp", 1);
                        return;
                    }
                    var carHunt = w.FindHuntCar(i);
                    bool nav = OnNav(pos, 4f, out _);
                    if ((carHunt == null || !nav) && InState < 10) return;
                    if (carHunt == null) { Check(false, $"Auto único {i + 1} ({hunt.Kind(i)}): apareció en su cajón"); SetInt("hunt", i + 1); SetInt("hunt_tp", 0); State = "l7_hunt"; return; }
                    if (InState < 0.6) return;
                    var bodyT = carHunt.transform.Find("Body");
                    string paintName = bodyT != null ? bodyT.GetComponent<MeshRenderer>().sharedMaterials[0].name : "?";
                    string meshName = bodyT != null ? bodyT.GetComponent<MeshFilter>().sharedMesh.name : "?";
                    Check(meshName.Contains(hunt.Kind(i)) && carHunt.enabled && carHunt.GetComponentInChildren<CameraRevealable>() == null,
                        $"Auto único {i + 1}: «{hunt.Kind(i)}» ({meshName}, {paintName}), se puede revisar y no brilla con la cámara");
                    // De pie junto al auto, mirándolo.
                    Vector3 stand = Vector3.zero; bool found = false;
                    foreach (float r in new[] { 2.4f, 2.9f, 3.4f })
                    {
                        for (int k = 0; k < 8 && !found; k++)
                        {
                            Vector3 probe = carHunt.transform.position + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * r;
                            if (!OnNav(probe, 0.6f, out var h)) continue;
                            if (Physics.CheckCapsule(h + Vector3.up * 0.4f, h + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                            stand = h; found = true;
                        }
                        if (found) break;
                    }
                    Check(found, $"Auto único {i + 1}: hay dónde pararse junto a él");
                    if (found) { Tp(stand + Vector3.up * 0.05f, 0f); LookAt(carHunt.transform.position); }
                    if (i == 0) Shot("08b_auto_unico");
                    carHunt.Interact(Player.Interactor);
                    Check(hunt.IsFound(i) && hunt.FoundCount == i + 1 && !carHunt.enabled, $"Revisarlo cuenta para el objetivo ({hunt.FoundCount}/{hunt.Total}) y ya no se puede revisar otra vez");
                    SetInt("hunt", i + 1); SetInt("hunt_tp", 0);
                    State = "l7_hunt";
                    return;
                }

                case "l7_approach":
                {
                    // Como haría el jugador siguiendo el brillo: si la firma quedó lejos, se acerca a unos 40 m y espera el NavMesh.
                    var sig = Spawner.Current;
                    if (sig == null) { State = "l7_collect"; return; }
                    float d = Flat(sig.transform.position, Player.transform.position);
                    if (d > 70f && Int("approached") == 0)
                    {
                        Vector3 toward = sig.transform.position - Player.transform.position; toward.y = 0f;
                        Vector3 target = sig.transform.position - toward.normalized * 40f;
                        Vector3 p = OnNav(target, 8f, out var hit) ? hit : new Vector3(target.x, 0.6f, target.z);
                        Tp(p + Vector3.up * 0.05f, Quaternion.LookRotation(toward).eulerAngles.y);
                        SetInt("approached", 1);
                        return;
                    }
                    if (Int("approached") == 1 && InState < 3.5) return;
                    SetInt("approached", 0);
                    State = "l7_collect";
                    return;
                }

                // ---------- Firmas: una a la vez ----------
                case "l7_collect":
                {
                    var sp = Spawner;
                    int i = Int("sig");
                    if (i >= sp.Total) { State = "l7_guide_check"; return; }
                    if (sp.SpawnedCount < i + 1 || sp.Current == null || !sp.Current.activeInHierarchy) { if (InState < 15) return; Check(false, $"Apareció la firma {i + 1}"); Finish(); return; }
                    if (InState < 0.4) return;
                    var sig = sp.Current;
                    float d = Flat(sig.transform.position, Player.transform.position);
                    int others = 0;
                    foreach (var pk in ActivePickups()) if (pk.Item != null && pk.Item.id.StartsWith("firma_est") && pk.gameObject != sig) others++;
                    Check(others == 0, $"Firma {i + 1}: es la única firma en el estacionamiento");
                    bool reach = Level07Builder.ReachableStand(Player.transform.position, sig.transform.position, out var near, out float eye);
                    Check(reach, $"Firma {i + 1} en «{(sp.CurrentAnchor != null ? sp.CurrentAnchor.label : "?")}», a {d:0} m: se llega caminando y queda al alcance de la mano ({eye:0.00} m del ojo)");
                    Tp(near + Vector3.up * 0.05f, 0f);
                    LookAt(sig.transform.position);
                    sig.GetComponent<PickupItem>().Interact(Player.Interactor);
                    string suffix = MissionManager.Instance.ProgressSuffix("collect_signatures_est").Trim();
                    if (i < 3) Check(suffix == $"({i + 1}/4)", $"Recoger la firma {i + 1} muestra el avance «{suffix}»");
                    if (i == 0) Shot("09_firma_en_la_mano");
                    SetInt("sig", i + 1);
                    if (i == sp.Total - 1) SetVec("last_sig", Player.transform.position);
                    State = "l7_collect";
                    return;
                }

                // ---------- Salida y faros ----------
                case "l7_guide_check":
                {
                    var guide = Guide;
                    if (!guide.ExitPlaced && InState < 6) return;
                    Check(MissionManager.Instance.IsCompleted("collect_signatures_est") && MissionManager.Instance.IsCompleted("find_cars") && CurrentObjective() == "exit_parking",
                        "Con las 4 firmas (y los autos ya revisados) se aplica «find_cars» y el objetivo pasa a «sigue los faros hasta la salida»");
                    Check(guide.Started && guide.ExitPlaced, "Al tomar la última firma con los autos ya revisados: temblor y la salida aparece");
                    float d = Flat(guide.ExitPoint, Vec("last_sig"));
                    Check(d >= 125f && d <= 175f, $"La salida apareció lejos, a {d:0} m (fuera de los bloques cargados: {!World.ExitLoaded})");
                    SetInt("hop", 0);
                    SetInt("lit_seen", 0);
                    State = "l7_guide_walk";
                    return;
                }

                case "l7_guide_walk":
                {
                    var guide = Guide;
                    var w = World;
                    if (InState < 2.2) return; // tiempo para que se enciendan faros por delante
                    int hop = Int("hop");
                    if (hop == 1) Shot("10_faros_por_delante");
                    // Autos con los faros encendidos por delante del jugador, junto a la ruta.
                    guide.BuildPath(Player.transform.position);
                    int ahead = 0;
                    foreach (var c in UnityEngine.Object.FindObjectsByType<CarLights>())
                    {
                        if (!c.HeadlightsOn) continue;
                        float dc = Flat(c.FrontPoint, Player.transform.position);
                        if (dc < 70f && Vector3.Dot(c.FrontPoint - Player.transform.position, guide.ExitPoint - Player.transform.position) > 0f) ahead++;
                    }
                    SetInt("lit_seen", Mathf.Max(Int("lit_seen"), ahead));
                    float toExit = Flat(Player.transform.position, guide.ExitPoint);
                    if (toExit < 12f || hop >= 14)
                    {
                        Check(toExit < 12f, $"Siguiendo la ruta se llega a la salida en {hop} tramos (a {toExit:0} m)");
                        Check(guide.LitCount >= 6, $"Por el camino se encendieron {guide.LitCount} autos (máximo {Int("lit_seen")} a la vez por delante del jugador)");
                        Check(guide.Finished && guide.AvenueLit >= 6, $"Al acercarse se encendió la avenida de salida ({guide.AvenueLit} autos)");
                        State = "l7_exit_view";
                        return;
                    }
                    // Avanza unos 22 m por la ruta del NavMesh (como si caminara siguiendo los faros).
                    var path = guide.Path;
                    Vector3 next = path[path.Count - 1];
                    float left = 22f;
                    for (int k = 1; k < path.Count; k++)
                    {
                        float seg = Vector3.Distance(path[k - 1], path[k]);
                        if (seg >= left) { next = Vector3.Lerp(path[k - 1], path[k], left / seg); break; }
                        left -= seg;
                    }
                    if (toExit < 25f && OnNav(guide.ExitPoint, 3f, out var e)) next = e;
                    Vector3 look = next - Player.transform.position; look.y = 0f;
                    Tp(next + Vector3.up * 0.05f, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look).eulerAngles.y : 0f);
                    SetInt("hop", hop + 1);
                    State = "l7_guide_walk";
                    return;
                }

                case "l7_exit_view":
                {
                    var exit = ExitDoor();
                    if (exit == null) { Check(false, "La pieza de salida tiene su pluma (LevelExitDoor)"); Finish(); return; }
                    // Mira hacia la pluma desde unos metros antes.
                    Vector3 toward = exit.transform.forward;
                    Vector3 stand = exit.transform.position - toward * 7f;
                    if (OnNav(stand, 3f, out var s)) stand = s;
                    Tp(stand + Vector3.up * 0.05f, Quaternion.LookRotation(toward).eulerAngles.y);
                    State = "l7_exit";
                    return;
                }

                case "l7_exit":
                {
                    if (InState < 0.8) return;
                    Shot("11_avenida_y_pluma");
                    var exit = ExitDoor();
                    Check(exit.Prompt.Contains("Salir"), $"La pluma ya deja salir («{exit.Prompt}»)");
                    exit.Interact(Player.Interactor);
                    State = "to_hub";
                    return;
                }

                case "to_hub":
                {
                    if (Scene != "Level_01_Library" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 3.0) return;
                    Check(true, "Al cruzar la pluma se vuelve a la biblioteca");
                    Check(MissionManager.Instance != null, "La biblioteca carga su misión");
                    Check(SaveSystem.Data.levelsCompleted == 7, $"Progreso guardado: niveles superados = {SaveSystem.Data.levelsCompleted}");
                    Check(LevelManager.Instance.HubResolved && LevelManager.Instance.PortalsOpen, "La biblioteca aparece resuelta: cualquier puerta lleva al siguiente nivel");
                    Check(!GameUI.Instance.BriefingOpen, "No se repiten las instrucciones al volver");
                    var level = LevelManager.Instance.Level;
                    Vector3 rp = level.returnPoint;
                    float rd = Flat(Player.transform.position, rp);
                    Check(level.hasReturnPoint && rd < 3.1f, $"Reaparece en la recepción de la biblioteca (a {rd:0.0} m del punto de regreso)");
                    Finish();
                    return;
                }
            }
        }

        // Tiempos de fotograma durante la caminata (se miden en cada actualización del editor, no solo en los pasos).
        static float frameMax, frameSum;
        static int frameCount;

        static void SampleFrame()
        {
            if (!EditorApplication.isPlaying || State != "l7_stream") return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || dt > 1f) return;
            frameMax = Mathf.Max(frameMax, dt); frameSum += dt; frameCount++;
        }

        // ---------- ESC real (entrada inyectada) ----------
        static void BeginEscCheck(string label, string next)
        {
            SessionState.SetString(P + "esc_label", label);
            SessionState.SetString(P + "esc_next", next);
            State = "esc_down";
        }

        static void KeyDown(Key key)
        {
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        }

        static void KeyUp()
        {
            if (Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        }

        static bool StepEsc(string state)
        {
            string label = SessionState.GetString(P + "esc_label", "");
            string next = SessionState.GetString(P + "esc_next", "");
            switch (state)
            {
                case "esc_down":
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    // En modo batch no hay ventana con foco y el Input System desactiva el teclado: solo durante la prueba se ignora el foco.
                    if (Application.isBatchMode)
                    {
                        SessionState.SetInt(P + "bg", (int)InputSystem.settings.backgroundBehavior);
                        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    }
                    Check(!GameState.Paused && GameState.PlayerControl, label + ": antes de pulsar ESC el juego está en marcha");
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
                        if (Application.isBatchMode) InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)SessionState.GetInt(P + "bg", 0);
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
                    Check(!GameState.Paused, label + ": ESC otra vez cierra el menú");
                    if (GameState.Paused) GameState.SetPaused(false);
                    if (Application.isBatchMode) InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)SessionState.GetInt(P + "bg", 0);
                    State = next;
                    return true;
            }
            return false;
        }

        // ---------- Partida guardada y cierre ----------
        static void BackupSave()
        {
            try { SessionState.SetString(P + "save", File.Exists(SavePath) ? File.ReadAllText(SavePath) : "<none>"); }
            catch (Exception e) { Debug.LogWarning("[PlayTest N7] No se pudo respaldar la partida: " + e.Message); }
        }

        static void RestoreSave()
        {
            try
            {
                string backup = SessionState.GetString(P + "save", "");
                if (backup == "<none>") { if (File.Exists(SavePath)) File.Delete(SavePath); }
                else if (!string.IsNullOrEmpty(backup)) File.WriteAllText(SavePath, backup);
            }
            catch (Exception e) { Debug.LogWarning("[PlayTest N7] No se pudo restaurar la partida: " + e.Message); }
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
            if (Int("batch") == 1)
            {
                SetInt("exit_pending", 1);
                SetInt("exit_code", fails == 0 && errors.Length == 0 ? 0 : 1);
            }
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }
    }
}
