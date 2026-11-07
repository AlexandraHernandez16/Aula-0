using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using Aula0.AI;
using Aula0.Core;
using Aula0.Interaction;
using Aula0.Levels;
using Aula0.Missions;
using Aula0.Player;
using Aula0.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Prueba de humo en modo Play (sin teclado): comprueba que el nivel arranca y que misión, linterna, interacción,
    /// objetos aleatorios, cámara con filtro VHS, recogida, mando y final de nivel funcionan de extremo a extremo.
    /// Se lanza con "Aula 0 > Prueba de humo (Play)" o creando Library/aula0_smoke.request.
    /// </summary>
    [InitializeOnLoad]
    static class PlayModeSmokeTest
    {
        const string Flag = "aula0_smoke_running";
        static readonly List<string> Report = new List<string>();
        static IEnumerator routine;
        static double waitUntil, realStart;
        static int errors, fails;

        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_smoke.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_smoke_report.txt");

        static string StopFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_stop.request");

        static bool running, previousRunInBackground;
        static double nextPoll;

        // Funciona con y sin "Reload Domain" en Enter Play Mode Options (este proyecto lo tiene desactivado).
        static PlayModeSmokeTest()
        {
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged += OnPlayState;
            if (SessionState.GetBool(Flag, false) && EditorApplication.isPlaying && !running) TryStart();
        }

        /// <summary>Solo arranca si el Play fue lanzado hace poco; una sesión Play vieja se cierra para no probar un estado a medias.</summary>
        static void TryStart()
        {
            double age = EditorApplication.timeSinceStartup - SessionState.GetFloat(Flag + "_t", -1000f);
            if (age < 30.0) { StartRun(); return; }
            SessionState.SetBool(Flag, false);
            EditorApplication.ExitPlaymode();
        }

        [MenuItem("Aula 0/Prueba de humo (Play)")]
        static void MenuStart() => File.WriteAllText(RequestFile, "go");

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;

            if (File.Exists(StopFile))
            {
                File.Delete(StopFile);
                if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
                return;
            }
            string vhsRequest = Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_vhs.request");
            if (File.Exists(vhsRequest) && !EditorApplication.isPlaying && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
            {
                File.Delete(vhsRequest);
                RenderSetup.CreateVhsProfile();
                Debug.Log("[Aula0] Perfil del filtro VHS regenerado.");
            }
            string finishRequest = Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_finish.request");
            if (File.Exists(finishRequest) && !EditorApplication.isPlaying && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
            {
                File.Delete(finishRequest);
                Level01Builder.ResumeAfterBake();
            }
            if (running || !File.Exists(RequestFile)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlaying) return;

            string mode = File.ReadAllText(RequestFile).Trim();
            File.Delete(RequestFile);
            SessionState.SetString(Flag + "_mode", mode);
            // Con "Reload Scene" desactivado el estado de una corrida anterior puede quedar en memoria (p. ej. gafete recogido):
            // se abre otra escena primero para forzar la recarga desde disco.
            EditorSceneManager.OpenScene(Level01Builder.MenuScenePath);
            EditorSceneManager.OpenScene(Level01Builder.ScenePath);
            if (mode == "menu") PlayStartSetup.Apply(); else PlayStartSetup.Clear(); // "menu": empieza como lo haría el usuario
            SessionState.SetBool(Flag, true);
            SessionState.SetFloat(Flag + "_t", (float)EditorApplication.timeSinceStartup);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayState(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false) && !running) TryStart();
            if (state == PlayModeStateChange.EnteredEditMode && running)
            {
                Report.Add("Prueba interrumpida: se salió del modo Play antes de terminar.");
                Finish();
            }
        }

        static void StartRun()
        {
            running = true;
            previousRunInBackground = Application.runInBackground;
            Application.runInBackground = true; // sin foco, Unity pausa el juego salvo que se active
            Report.Clear();
            errors = fails = 0;
            waitUntil = 0;
            realStart = EditorApplication.timeSinceStartup;
            Application.logMessageReceived += OnLog;
            string runMode = SessionState.GetString(Flag + "_mode", "");
            routine = runMode == "menu" ? TestMenu() : runMode == "order" ? TestOrder() : runMode == "pad" ? TestPad() : runMode == "capture" ? TestCapture() : Test();
            EditorApplication.update += Tick;
        }

        static void OnLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errors++;
                Report.Add($"  [{type}] {condition}");
            }
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup - realStart > 420.0)
            {
                fails++;
                Report.Add("  FAIL  Tiempo máximo de la prueba superado (el juego va demasiado lento en segundo plano).");
                Finish();
                return;
            }
            if (Time.timeAsDouble < waitUntil) return; // las esperas son en tiempo de JUEGO, no de reloj
            try
            {
                if (!routine.MoveNext()) { Finish(); return; }
                waitUntil = Time.timeAsDouble + (routine.Current is float f ? f : 0f);
            }
            catch (Exception e)
            {
                fails++;
                Report.Add("EXCEPCIÓN en la prueba: " + e);
                Finish();
            }
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            running = false;
            Application.runInBackground = previousRunInBackground;
            if (pad != null) { UnityEngine.InputSystem.InputSystem.RemoveDevice(pad); pad = null; }
            Report.Add($"== Resultado: {fails} fallos, {errors} errores/excepciones de consola ==");
            Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
            File.WriteAllLines(ReportFile, Report);
            SessionState.SetBool(Flag, false);
            PlayStartSetup.Apply();
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        }

        static void Check(bool ok, string what)
        {
            if (!ok) fails++;
            Report.Add((ok ? "  PASS  " : "  FAIL  ") + what);
        }

        static void Teleport(PlayerRoot p, Vector3 pos, float yaw, float pitch = 0f)
        {
            var cc = p.GetComponent<CharacterController>();
            cc.enabled = false;
            p.transform.position = pos;
            cc.enabled = true;
            p.Look.SetYaw(yaw);
            typeof(PlayerLook).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p.Look, pitch);
        }

        /// <summary>Orienta la cámara hacia un punto del mundo (yaw y pitch calculados desde la posición real).</summary>
        static void AimAt(PlayerRoot p, Vector3 point)
        {
            Vector3 eye = p.EyeTransform.position;
            Vector3 d = point - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            p.Look.SetYaw(yaw);
            typeof(PlayerLook).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p.Look, pitch);
        }

        static string Diagnose(PlayerRoot p)
        {
            var cam = p.Look.Camera.transform;
            string hit = RaycastUtil.Raycast(cam.position, cam.forward, 3f, out RaycastHit h, p.transform) ? $"{h.collider.name} (padre {h.collider.transform.parent?.name}) a {h.distance:0.00} m" : "nada";
            return $"pos={p.transform.position:0.00} cam={cam.position:0.00} fwd={cam.forward:0.00} control={GameState.PlayerControl} uiLock={GameState.UiLocked} golpea: {hit}";
        }

        static IEnumerator Realtime(double seconds)
        {
            double end = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < end) yield return null;
        }

        static void Shot(string name)
        {
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots");
            Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
        }

        /// <summary>Flujo completo como lo vive el jugador: Play -> menú -> Nueva partida -> introducción del nivel.</summary>
        static IEnumerator TestMenu()
        {
            Report.Add("== Aula 0: prueba del menú principal ==");
            for (int i = 0; i < 25; i++) yield return null;

            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
            Check(menu != null && SceneManager.GetActiveScene().name == "MainMenu", "Al pulsar Play lo primero que aparece es el menú principal");

            bool tempText = false, credit = false, title = false;
            foreach (var t in Resources.FindObjectsOfTypeAll<Text>())
            {
                if (!t.gameObject.scene.IsValid()) continue;
                string x = t.text;
                if (x.Contains("°C") || x.Contains("10 °") || x.Contains("10°")) tempText = true;
                if (x.Contains("LEGACY DEVS")) credit = true;
                if (x.Contains("AULA 0")) title = true;
            }
            Check(title, "El menú muestra el título AULA 0");
            Check(!tempText, "El menú no menciona la temperatura (10 °C)");
            Check(credit, "El menú indica 'Creado por LEGACY DEVS'");
            Check(UiFactory.TitleFont != null && UiFactory.TitleFont.name.Contains("LM_RomanCaps") && UiFactory.UiFont.name.Contains("LM_SansDemiCond"),
                "Se usan las tipografías propias (Latin Modern), no la fuente por defecto");
            Check(UnityEngine.Object.FindObjectsByType<FlickerLight>().Length >= 3, "El fondo 3D tiene fluorescentes parpadeantes");
            Check(EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null, "El menú principal tiene un botón seleccionado (se maneja con el mando)");

            // Capturas de pantalla reales del juego (menú, introducción, HUD) para revisar el diseño.
            yield return Realtime(3.0);
            Shot("menu_principal");
            yield return Realtime(0.6);

            if (menu != null) menu.NewGame();
            double t0 = EditorApplication.timeSinceStartup;
            while (SceneManager.GetActiveScene().name != "Level_01_Library" && EditorApplication.timeSinceStartup - t0 < 40) yield return null;
            for (int i = 0; i < 25; i++) yield return null;

            Check(SceneManager.GetActiveScene().name == "Level_01_Library", "Nueva partida carga el Nivel 1");
            var ui = GameUI.Instance;
            Check(ui != null && ui.BriefingOpen, "El Nivel 1 empieza con la introducción de instrucciones");
            Check(EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null, "La introducción deja un botón seleccionado (se puede iniciar con el mando)");
            yield return Realtime(1.2);
            Shot("introduccion_nivel");
            yield return Realtime(0.6);
            if (ui != null) ui.DismissBriefing();
            yield return null;
            yield return 1.0f;
            yield return Realtime(0.8);
            Shot("hud_objetivo");
            yield return Realtime(0.6);
            Check(PlayerRoot.Instance != null && MissionManager.Instance != null && MissionManager.Instance.Mission != null, "El jugador y la misión están listos tras Comenzar");
            // Entrando por el menú (como el jugador): leer y cerrar una nota con el mando.
            pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            for (int i = 0; i < 10; i++) yield return null;
            var nc = NoteCloseCheck(PlayerRoot.Instance, "Entrando por el menú");
            while (nc.MoveNext()) yield return nc.Current;
            Check(ui != null, "GameUI presente");
        }

        // ---------- Utilidades del Nivel 1 nuevo ----------
        static Vector3 StandNear(Vector3 p) =>
            NavMesh.SamplePosition(new Vector3(p.x, 0f, p.z), out NavMeshHit h, 3f, NavMesh.AllAreas) ? h.position : new Vector3(p.x, 0f, p.z);

        static bool grabbed;
        static string grabInfo;

        /// <summary>Coloca al jugador en el punto transitable más cercano al objeto, lo apunta y comprueba que el raycast lo selecciona.</summary>
        static IEnumerator Aim(PlayerRoot player, GameObject item)
        {
            grabbed = false;
            var col = item.GetComponentInChildren<Collider>();
            Vector3 center = col != null ? col.bounds.center : item.transform.position + Vector3.up * 0.05f;
            // Primero el punto transitable más cercano; si desde ahí no se ve (p. ej. detrás de un respaldo o una pared),
            // se prueban otros puntos transitables a su alrededor, como haría un jugador que rodea el obstáculo.
            var stands = new List<Vector3> { StandNear(item.transform.position) };
            foreach (float radius in new[] { 0.9f, 1.4f, 1.9f })
                for (int a = 0; a < 360; a += 45)
                {
                    var o = item.transform.position + Quaternion.Euler(0f, a, 0f) * Vector3.forward * radius;
                    if (NavMesh.SamplePosition(new Vector3(o.x, 0f, o.z), out NavMeshHit h, 0.25f, NavMesh.AllAreas)) stands.Add(h.position);
                }
            grabInfo = "";
            foreach (var stand in stands)
            {
                Teleport(player, stand, 0f);
                yield return 0.15f;
                AimAt(player, center);
                yield return 0.2f;
                var t = player.Interactor.Target;
                if (t != null && t.gameObject == item) { grabbed = true; grabInfo = ""; yield break; }
                if (grabInfo.Length == 0) grabInfo = $"objetivo={(t != null ? t.name : "nada")}; {Diagnose(player)}";
            }
        }

        static void PickUp(PlayerRoot player, GameObject item)
        {
            var pick = item.GetComponent<PickupItem>();
            if (pick != null) pick.Interact(player.Interactor);
        }

        static void BasicSceneChecks(PlayerRoot player, MissionManager mm)
        {
            Check(player != null, "Jugador presente en la escena");
            Check(mm != null && mm.Mission != null && mm.TotalCount == 3, "Misión de 3 objetivos (cámara → activarla → linterna y hoja): " + (mm != null && mm.Mission != null ? mm.Mission.title : "(ninguna)"));
            Check(LevelManager.Instance != null && LevelManager.Instance.Level != null, "LevelManager con LevelDefinition");
            Check(Flashlight.Instance != null && !Flashlight.Instance.Unlocked, "La linterna empieza bloqueada: hay que encontrarla");
            Check(HandCamera.Instance != null && !HandCamera.Instance.Unlocked, "La cámara empieza bloqueada: hay que encontrarla");
            Check(TeacherAI.All.Count == 0, "No hay ningún profesor en el Nivel 1");
            Check(ObjectiveTarget.All.Count == 0, "Sin punteros ni marcadores: ningún objetivo se señala en pantalla");
            Check(GameObject.Find("ObjectiveTracker") != null, "El objetivo actual y su pista se muestran en el HUD");
            Check(GameObject.Find("GameCanvas") != null && UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null, "HUD (canvas) y EventSystem creados");
            Check(Camera.main != null && Camera.main.GetComponent<AudioListener>() != null, "Cámara principal con AudioListener");
        }

        static IEnumerator DismissBriefing()
        {
            for (int i = 0; i < 20; i++) yield return null; // el tiempo de juego se detiene mientras la introducción pausa el juego
            var ui = GameUI.Instance;
            Check(ui != null && ui.BriefingOpen, "La introducción del nivel (objetivo, pasos, controles) aparece al empezar");
            Check(GameState.Paused, "El juego queda en pausa mientras se lee la introducción");
            if (ui != null) ui.DismissBriefing();
            yield return null;
            yield return 1.0f;
            Check(ui != null && !ui.BriefingOpen && !GameState.Paused, "Al pulsar Comenzar el juego se reanuda");
        }

        static IEnumerator Test()
        {
            Report.Add("== Aula 0: prueba de humo en Play (Nivel 1: cámara, linterna y hoja de no adeudo) ==");
            var brief = DismissBriefing();
            while (brief.MoveNext()) yield return brief.Current;

            var player = PlayerRoot.Instance;
            var mm = MissionManager.Instance;
            var spawner = UnityEngine.Object.FindAnyObjectByType<ItemSpawner>();
            BasicSceneChecks(player, mm);

            bool music = false;
            foreach (var s in UnityEngine.Object.FindObjectsByType<AudioSource>())
                if (s.clip != null && s.clip.name.ToLowerInvariant().Contains("music")) music = true;
            Check(!music, "Ninguna fuente de audio usa música");
            Check(Mathf.Abs(player.transform.position.y) < 0.15f, $"Jugador apoyado en el suelo (y={player.transform.position.y:0.00})");
            Check(Mathf.Abs(player.GetComponent<CharacterController>().height - 1.8f) < 0.01f, "CharacterController 1.8 m");
            Check(Mathf.Abs(player.EyeTransform.position.y - 1.65f) < 0.1f, $"Cámara a la altura de los ojos (y={player.EyeTransform.position.y:0.00})");

            // --- Puertas: solo las de vidrio de la entrada principal deben estar selladas ---
            int locked = 0, doors = 0;
            string lockedNames = "";
            foreach (var d in UnityEngine.Object.FindObjectsByType<DoorInteractable>())
            {
                doors++;
                if ((bool)typeof(DoorInteractable).GetField("locked", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(d))
                {
                    locked++;
                    lockedNames += d.name + " ";
                }
            }
            Check(locked == 2 && lockedNames.Contains("Door_Glass"), $"Solo las 2 puertas de vidrio de la entrada están selladas ({locked} de {doors}: {lockedNames.Trim()})");

            // --- Butacas reales en el auditorio ---
            int seats = 0, boxSeats = 0;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>())
            {
                if (t.name.StartsWith("Seat_Auditorium")) seats++;
                if (t.name == "Seat" && t.parent != null && t.parent.name == "Furniture") boxSeats++;
            }
            Check(seats >= 80 && boxSeats == 0, $"El auditorio tiene {seats} butacas modeladas (respaldo, asiento y reposabrazos) y ningún cubo");

            // --- Los tres objetos se colocan al azar: la cámara solo en lugares difíciles ---
            Check(spawner != null && spawner.CameraItem != null && spawner.FlashlightItem != null && spawner.SheetItem != null, "ItemSpawner colocó la cámara, la linterna y la hoja de no adeudo");
            var points = UnityEngine.Object.FindObjectsByType<ItemSpawnPoint>();
            int hardPoints = 0;
            foreach (var p in points) if (p.Hard) hardPoints++;
            Check(points.Length >= 25 && hardPoints >= 8, $"{points.Length} lugares posibles ({hardPoints} difíciles para la cámara)");
            Check(spawner.CameraPoint.Hard, "La cámara está en un lugar difícil: " + spawner.CameraPoint.Label);
            Check(spawner.CameraItem.GetComponent<CameraRevealable>() == null, "La cámara no tiene brillo ni marcador: encontrarla es lo más difícil");
            Check(CameraRevealable.All.Count == 2 && CameraRevealable.All.TrueForAll(r => !r.IsRevealed), "Sin la cámara nada brilla: la linterna y la hoja no están resaltadas");

            // --- Cada lugar posible es alcanzable y se puede señalar con el raycast ---
            var sheetPrefab = (GameObject)typeof(ItemSpawner).GetField("sheetPrefab", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(spawner);
            spawner.CameraItem.SetActive(false); spawner.FlashlightItem.SetActive(false); spawner.SheetItem.SetActive(false);
            var failures = new List<string>();
            int total = 0;
            foreach (var sp in points)
            {
                total++;
                var temp = UnityEngine.Object.Instantiate(sheetPrefab, sp.transform.position, Quaternion.Euler(0f, 37f, 0f));
                yield return null;
                var aim = Aim(player, temp);
                while (aim.MoveNext()) yield return aim.Current;
                if (!grabbed) failures.Add($"{sp.Label} ({sp.transform.position.x:0.0}, {sp.transform.position.y:0.00}, {sp.transform.position.z:0.0}): {grabInfo}");
                UnityEngine.Object.Destroy(temp);
            }
            Check(failures.Count == 0, $"Los {total} lugares posibles se pueden alcanzar y señalar desde un punto transitable ({failures.Count} fallos)");
            foreach (var f in failures) Report.Add("        " + f);

            // --- Aleatoriedad ---
            var combos = new HashSet<string>();
            bool allHard = true, allDistinct = true;
            for (int i = 0; i < 14; i++)
            {
                spawner.Respawn(-1);
                yield return 0.12f;
                allHard &= spawner.CameraPoint.Hard;
                allDistinct &= spawner.CameraPoint != spawner.FlashlightPoint && spawner.CameraPoint != spawner.SheetPoint && spawner.FlashlightPoint != spawner.SheetPoint;
                combos.Add(spawner.CameraPoint.transform.position.ToString("0.00") + "|" + spawner.FlashlightPoint.transform.position.ToString("0.00") + "|" + spawner.SheetPoint.transform.position.ToString("0.00"));
            }
            Check(allHard && allDistinct, "En 14 sorteos la cámara siempre cae en un lugar difícil y los tres objetos en lugares distintos");
            Check(combos.Count >= 9, $"La colocación cambia en cada carga ({combos.Count} combinaciones distintas en 14 sorteos)");
            yield return 0.3f;

            // --- Antes de tener el equipo ---
            Teleport(player, new Vector3(11.2f, 0f, 8.4f), 90f);
            yield return 0.5f;
            Flashlight.Instance.Toggle();
            HandCamera.Instance.Toggle();
            yield return 0.3f;
            Check(!Flashlight.Instance.IsOn && !HandCamera.Instance.IsOn, "Sin linterna ni cámara no se pueden usar (solo aparece un aviso)");
            Shot("nivel_sin_camara");
            yield return Realtime(0.5);

            // --- Una nota de ambiente se sigue pudiendo leer ---
            var noteGo = GameObject.Find("Note_estudiante2");
            Check(noteGo != null, "La nota que insinúa la cámara existe sobre una mesa");
            if (noteGo != null)
            {
                var an = Aim(player, noteGo);
                while (an.MoveNext()) yield return an.Current;
                Check(grabbed, "Raycast señala la nota de la mesa: " + grabInfo);
                var note = noteGo.GetComponent<ReadableNote>();
                if (note != null) note.Interact(player.Interactor);
                yield return Realtime(0.4);
                Shot("nota_estudiante");
                UnityEngine.Object.FindAnyObjectByType<ReadingPanel>().Close();
                yield return Realtime(0.3);
                Check(player.Inventory.HasNote("estudiante2"), "Leer la nota la archiva en el inventario");
            }

            // --- 1) Encontrar la cámara ---
            var camItem = spawner.CameraItem;
            var ac = Aim(player, camItem);
            while (ac.MoveNext()) yield return ac.Current;
            Check(grabbed, $"Raycast señala la cámara ({spawner.CameraPoint.Label}): " + grabInfo);
            Shot("camara_en_su_sitio");
            yield return Realtime(0.5);
            PickUp(player, camItem);
            yield return 0.3f;
            Check(player.Inventory.HasItem("camera") && HandCamera.Instance.Unlocked && mm.IsCompleted("find_camera"), "Recoger la cámara la añade al inventario, la desbloquea y completa 'Encuentra la cámara'");

            // --- 2) Activarla: filtro VHS + resaltado ---
            HandCamera.Instance.Toggle();
            yield return 1.2f;
            yield return Realtime(0.8);
            var vhs = GameObject.Find("VHS_Volume");
            var vhsVolume = vhs != null ? vhs.GetComponent<UnityEngine.Rendering.Volume>() : null;
            Check(HandCamera.Instance.IsOn && HandCamera.Instance.Weight > 0.9f, $"La cámara se activa (peso del filtro {HandCamera.Instance.Weight:0.00})");
            Check(vhsVolume != null && vhsVolume.weight > 0.9f && vhsVolume.sharedProfile != null && vhsVolume.sharedProfile.components.Count >= 5, "El Volume de postprocesado VHS se mezcla al 100 % (aberración, grano, distorsión, color, viñeta)");
            Check(mm.IsCompleted("use_camera"), "Activar la cámara completa 'Activa la cámara'");
            Check(CameraRevealable.All.TrueForAll(r => r.IsRevealed), "Con la cámara activa la linterna y la hoja de no adeudo se resaltan");

            var flash = spawner.FlashlightItem;
            var sheet = spawner.SheetItem;
            Teleport(player, new Vector3(11.2f, 0f, 8.4f), 90f);
            yield return 0.4f;
            AimAt(player, new Vector3(20f, 1.3f, 9.5f));
            yield return Realtime(0.6);
            Shot("camara_vhs_sala");
            yield return Realtime(0.4);
            AimAt(player, flash.transform.position + Vector3.up * 0.05f);
            yield return Realtime(0.6);
            Shot("camara_vhs_resalta_linterna");
            yield return Realtime(0.4);
            AimAt(player, sheet.transform.position + Vector3.up * 0.05f);
            yield return Realtime(0.6);
            Shot("camara_vhs_resalta_hoja");
            yield return Realtime(0.4);

            // --- 3) Recoger linterna y hoja ---
            var af = Aim(player, flash);
            while (af.MoveNext()) yield return af.Current;
            Check(grabbed, $"Raycast señala la linterna ({spawner.FlashlightPoint.Label}): " + grabInfo);
            Shot("linterna_cerca");
            yield return Realtime(0.4);
            PickUp(player, flash);
            yield return 0.3f;
            Check(player.Inventory.HasItem("flashlight") && Flashlight.Instance.Unlocked, "Recoger la linterna la desbloquea");
            Check(!mm.IsCompleted("collect_items"), "Con solo la linterna el objetivo final sigue pendiente");
            Flashlight.Instance.Toggle();
            yield return 2.0f;
            Check(Flashlight.Instance.IsOn && Flashlight.Instance.Battery < 100f, $"La linterna ya funciona y gasta batería ({Flashlight.Instance.Battery:0.0}%)");
            Flashlight.Instance.Toggle();

            var ash = Aim(player, sheet);
            while (ash.MoveNext()) yield return ash.Current;
            Check(grabbed, $"Raycast señala la hoja de no adeudo ({spawner.SheetPoint.Label}): " + grabInfo);
            Shot("hoja_cerca");
            yield return Realtime(0.4);
            PickUp(player, sheet);
            yield return 0.5f;
            Check(player.Inventory.HasItem("no_adeudo"), "Recoger la hoja la añade al inventario");
            Check(mm.IsCompleted("collect_items") && mm.IsMissionComplete, $"Misión completa ({mm.CompletedCount}/{mm.TotalCount})");
            yield return 4.5f;
            Check(LevelManager.Instance.LevelFinished && GameObject.Find("TransitionScreen") != null, "Al completar la misión el nivel termina con su pantalla final");
            Shot("nivel_completado");
            yield return Realtime(0.5);
            GameState.PopUiLock();
        }

        /// <summary>Orden inverso: linterna y hoja primero, cámara después. No debe haber soft-lock.</summary>
        static IEnumerator TestOrder()
        {
            Report.Add("== Aula 0: prueba del orden inverso (linterna y hoja antes que la cámara) ==");
            var brief = DismissBriefing();
            while (brief.MoveNext()) yield return brief.Current;

            var player = PlayerRoot.Instance;
            var mm = MissionManager.Instance;
            var spawner = UnityEngine.Object.FindAnyObjectByType<ItemSpawner>();
            var flash = spawner.FlashlightItem;
            var sheet = spawner.SheetItem;
            var cam = spawner.CameraItem;

            var a1 = Aim(player, flash);
            while (a1.MoveNext()) yield return a1.Current;
            Check(grabbed, "Se puede señalar la linterna sin tener la cámara: " + grabInfo);
            PickUp(player, flash);
            yield return 0.3f;
            var a2 = Aim(player, sheet);
            while (a2.MoveNext()) yield return a2.Current;
            Check(grabbed, "Se puede señalar la hoja sin tener la cámara: " + grabInfo);
            PickUp(player, sheet);
            yield return 0.5f;
            Check(player.Inventory.HasItem("flashlight") && player.Inventory.HasItem("no_adeudo"), "Linterna y hoja recogidas antes que la cámara");
            Check(mm.CompletedCount == 0 && !mm.IsMissionComplete, "El objetivo final queda diferido hasta cumplir los pasos anteriores (sin soft-lock)");

            var a3 = Aim(player, cam);
            while (a3.MoveNext()) yield return a3.Current;
            Check(grabbed, "Se puede señalar la cámara: " + grabInfo);
            PickUp(player, cam);
            yield return 0.3f;
            Check(mm.IsCompleted("find_camera") && !mm.IsMissionComplete, "Al encontrar la cámara avanza solo ese paso");
            HandCamera.Instance.Toggle();
            yield return 1.0f;
            Check(mm.IsCompleted("use_camera") && mm.IsMissionComplete, $"Al activar la cámara se aplica el paso diferido y la misión queda completa ({mm.CompletedCount}/{mm.TotalCount})");
            yield return 4.5f;
            Check(LevelManager.Instance.LevelFinished, "El nivel termina");
            GameState.PopUiLock();
        }

        // ---------- Mando ----------
        static UnityEngine.InputSystem.Gamepad pad;

        static void QueuePad(Vector2 left, Vector2 right, params UnityEngine.InputSystem.LowLevel.GamepadButton[] buttons)
        {
            var st = new UnityEngine.InputSystem.LowLevel.GamepadState { leftStick = left, rightStick = right };
            foreach (var b in buttons) st.buttons |= 1u << (int)b;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, st);
        }

        /// <summary>Mantiene los sticks inclinados (reenviando el estado en cada fotograma: sin foco real Unity reinicia los mandos).</summary>
        static IEnumerator Hold(Vector2 left, Vector2 right, double seconds)
        {
            double end = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < end)
            {
                QueuePad(left, right);
                yield return null;
            }
            QueuePad(Vector2.zero, Vector2.zero);
            yield return Realtime(0.2);
        }

        static IEnumerator Press(params UnityEngine.InputSystem.LowLevel.GamepadButton[] buttons)
        {
            QueuePad(Vector2.zero, Vector2.zero, buttons);
            yield return Realtime(0.15);
            QueuePad(Vector2.zero, Vector2.zero);
            yield return Realtime(0.15);
        }

        /// <summary>Todo el recorrido con un mando virtual: introducción, mover, mirar, recoger, cámara, linterna, pausa y notas.</summary>
        static IEnumerator TestPad()
        {
            Report.Add("== Aula 0: prueba con mando (gamepad virtual) ==");
            pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            for (int i = 0; i < 20; i++) yield return null;
            var B = UnityEngine.InputSystem.LowLevel.GamepadButton.South;
            var Bc = UnityEngine.InputSystem.LowLevel.GamepadButton.East;
            var X = UnityEngine.InputSystem.LowLevel.GamepadButton.West;
            var Y = UnityEngine.InputSystem.LowLevel.GamepadButton.North;
            var Start = UnityEngine.InputSystem.LowLevel.GamepadButton.Start;
            var Select = UnityEngine.InputSystem.LowLevel.GamepadButton.Select;

            var ui = GameUI.Instance;
            Check(ui != null && ui.BriefingOpen, "La introducción aparece");
            var press0 = Press(Y); // un botón cualquiera para que se detecte el mando
            while (press0.MoveNext()) yield return press0.Current;
            Check(Aula0.Core.PlayerInput.UsingGamepad && Aula0.Core.PlayerInput.InteractLabel == "A" && Aula0.Core.PlayerInput.CameraLabel == "Y",
                $"Al usar el mando las ayudas muestran sus botones (interactuar={Aula0.Core.PlayerInput.InteractLabel}, cámara={Aula0.Core.PlayerInput.CameraLabel})");
            Check(EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null, "La introducción tiene un botón seleccionado: se maneja con el mando sin ratón");
            var pa = Press(B);
            while (pa.MoveNext()) yield return pa.Current;
            yield return Realtime(0.8);
            Check(ui != null && !ui.BriefingOpen && !GameState.Paused, "Con A se pulsa Comenzar y el juego arranca");

            var player = PlayerRoot.Instance;
            var mm = MissionManager.Instance;
            var spawner = UnityEngine.Object.FindAnyObjectByType<ItemSpawner>();

            // Mover con el stick izquierdo
            Teleport(player, new Vector3(11.2f, 0f, 8.4f), 90f);
            yield return Realtime(0.5);
            Vector3 p0 = player.transform.position;
            string diag = "";
            double moveEnd = EditorApplication.timeSinceStartup + 1.5;
            while (EditorApplication.timeSinceStartup < moveEnd)
            {
                QueuePad(new Vector2(0f, 1f), Vector2.zero);
                yield return null;
                if (diag.Length == 0 && EditorApplication.timeSinceStartup > moveEnd - 1.0) diag = $"stick={pad.leftStick.ReadValue()} Move={Aula0.Core.PlayerInput.Move}";
            }
            QueuePad(Vector2.zero, Vector2.zero);
            yield return Realtime(0.3);
            float forward = Vector3.Dot(player.transform.position - p0, player.transform.forward);
            Check(forward > 1.0f, $"El stick izquierdo mueve al jugador hacia delante ({forward:0.0} m en 1.5 s; {diag})");

            // Mirar con el stick derecho
            float y0 = player.transform.eulerAngles.y;
            var look = Hold(Vector2.zero, new Vector2(1f, 0f), 0.5);
            while (look.MoveNext()) yield return look.Current;
            float turned = Mathf.Abs(Mathf.DeltaAngle(y0, player.transform.eulerAngles.y));
            Check(turned > 15f, $"El stick derecho gira la cámara ({turned:0} grados en 0.5 s)");

            // Cámara y linterna aún bloqueadas
            var py = Press(Y);
            while (py.MoveNext()) yield return py.Current;
            var px = Press(X);
            while (px.MoveNext()) yield return px.Current;
            Check(!HandCamera.Instance.IsOn && !Flashlight.Instance.IsOn, "Y y X no hacen nada hasta encontrar la cámara y la linterna");

            // Recoger la cámara con A
            var ac = Aim(player, spawner.CameraItem);
            while (ac.MoveNext()) yield return ac.Current;
            Check(grabbed, "Se apunta a la cámara: " + grabInfo);
            var pick = Press(B);
            while (pick.MoveNext()) yield return pick.Current;
            Check(player.Inventory.HasItem("camera"), "A recoge la cámara");

            // Cámara con Y
            var pcam = Press(Y);
            while (pcam.MoveNext()) yield return pcam.Current;
            yield return Realtime(0.8);
            Check(HandCamera.Instance.IsOn && mm.IsCompleted("use_camera"), "Y activa la cámara (filtro VHS)");
            Shot("mando_camara_vhs");
            yield return Realtime(0.4);
            pcam = Press(Y);
            while (pcam.MoveNext()) yield return pcam.Current;
            Check(!HandCamera.Instance.IsOn, "Y vuelve a apagar la cámara");

            // Linterna con X
            var af = Aim(player, spawner.FlashlightItem);
            while (af.MoveNext()) yield return af.Current;
            pick = Press(B);
            while (pick.MoveNext()) yield return pick.Current;
            Check(player.Inventory.HasItem("flashlight"), "A recoge la linterna");
            var pf = Press(X);
            while (pf.MoveNext()) yield return pf.Current;
            Check(Flashlight.Instance.IsOn, "X enciende la linterna");
            pf = Press(X);
            while (pf.MoveNext()) yield return pf.Current;
            Check(!Flashlight.Instance.IsOn, "X apaga la linterna");

            // Pausa con Start, navegación y cancelar con B
            var ps = Press(Start);
            while (ps.MoveNext()) yield return ps.Current;
            yield return Realtime(0.4);
            Check(GameState.Paused, "Start abre la pausa");
            Check(EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null, "El menú de pausa tiene un botón seleccionado para el mando");
            Shot("mando_pausa");
            var pb = Press(Bc);
            while (pb.MoveNext()) yield return pb.Current;
            yield return Realtime(0.4);
            Check(!GameState.Paused, "B cierra la pausa");

            // Notas con Select y cancelar con B
            var pn = Press(Select);
            while (pn.MoveNext()) yield return pn.Current;
            yield return Realtime(0.4);
            Check(GameState.UiLocked, "Select abre las notas");
            Shot("mando_notas");
            pb = Press(Bc);
            while (pb.MoveNext()) yield return pb.Current;
            yield return Realtime(0.4);
            Check(!GameState.UiLocked, "B cierra las notas");

            // Leer una nota y cerrarla con A (misma ruta que E en teclado): no debe reabrirse en el mismo fotograma
            var noteGo = GameObject.Find("Note_estudiante2");
            var reading = UnityEngine.Object.FindAnyObjectByType<ReadingPanel>();
            if (noteGo != null)
            {
                var an = Aim(player, noteGo);
                while (an.MoveNext()) yield return an.Current;
                var po = Press(B);
                while (po.MoveNext()) yield return po.Current;
                Check(reading.IsOpen, "A abre la nota apuntada");
                int reopenFails = 0;
                for (int k = 0; k < 3; k++)
                {
                    var pc = Press(B);
                    while (pc.MoveNext()) yield return pc.Current;
                    yield return Realtime(0.3);
                    if (reading.IsOpen) reopenFails++;
                    if (reading.IsOpen) reading.Close();
                    var pr = Press(B);   // vuelve a abrirla para repetir
                    while (pr.MoveNext()) yield return pr.Current;
                    if (!reading.IsOpen) { reopenFails++; }
                }
                Check(reopenFails == 0, "Cerrar la nota con A (como E en teclado) la cierra y no se vuelve a abrir sola");
                if (reading.IsOpen) reading.Close();
                yield return Realtime(0.3);
            }

            // Hoja y fin del nivel con el mando
            var ash = Aim(player, spawner.SheetItem);
            while (ash.MoveNext()) yield return ash.Current;
            pick = Press(B);
            while (pick.MoveNext()) yield return pick.Current;
            Check(player.Inventory.HasItem("no_adeudo") && mm.IsMissionComplete, "A recoge la hoja y la misión se completa");
            yield return 4.5f;
            Check(LevelManager.Instance.LevelFinished && GameObject.Find("TransitionScreen") != null, "La pantalla final tiene un botón seleccionado: " + (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null));
            GameState.PopUiLock();
        }

        /// <summary>Lee la nota de la mesa con A y la cierra con A varias veces: no debe reabrirse sola (equivale a E en teclado).</summary>
        static IEnumerator NoteCloseCheck(PlayerRoot player, string label)
        {
            var south = UnityEngine.InputSystem.LowLevel.GamepadButton.South;
            var noteGo = GameObject.Find("Note_estudiante2");
            var reading = UnityEngine.Object.FindAnyObjectByType<ReadingPanel>();
            if (noteGo == null || reading == null) { Check(false, label + ": falta la nota o el panel"); yield break; }
            var an = Aim(player, noteGo);
            while (an.MoveNext()) yield return an.Current;
            var po = Press(south);
            while (po.MoveNext()) yield return po.Current;
            Check(reading.IsOpen, label + ": A abre la nota apuntada");
            int fails = 0;
            for (int k = 0; k < 4; k++)
            {
                var pc = Press(south);
                while (pc.MoveNext()) yield return pc.Current;
                yield return Realtime(0.3);
                if (reading.IsOpen) { fails++; reading.Close(); }
                var pr = Press(south);
                while (pr.MoveNext()) yield return pr.Current;
                if (!reading.IsOpen) fails++;
            }
            Check(fails == 0, label + ": cerrar la nota con A/E la cierra y no se reabre sola");
            if (reading.IsOpen) reading.Close();
            yield return Realtime(0.3);
        }

        /// <summary>Regresión de la mecánica del profesor (para los niveles siguientes): se crea uno en tiempo de ejecución y debe perseguir y capturar.</summary>
        static IEnumerator TestCapture()
        {
            Report.Add("== Aula 0: regresión de persecución y captura (profesor creado en la prueba) ==");
            var brief = DismissBriefing();
            while (brief.MoveNext()) yield return brief.Current;

            var player = PlayerRoot.Instance;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EdUtil.Root + "/Prefabs/Enemies/Teacher_Hostile.prefab");
            var def = AssetDatabase.LoadAssetAtPath<ScriptableObject>(EdUtil.Root + "/ScriptableObjects/Enemies/Enemy_ProfesorHostil_Nivel1.asset");
            Check(prefab != null && def != null, "Existen el prefab del profesor y su definición");

            var holder = new GameObject("tmp_holder");
            holder.SetActive(false);
            var inst = UnityEngine.Object.Instantiate(prefab, holder.transform);
            var ai = inst.GetComponent<TeacherAI>();
            typeof(TeacherAI).GetField("definition", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(ai, def);
            inst.transform.SetParent(null);
            inst.transform.position = new Vector3(11.2f, 0f, 12.0f);
            inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            UnityEngine.Object.Destroy(holder);
            inst.SetActive(true);
            yield return 0.5f;

            var agent = inst.GetComponent<NavMeshAgent>();
            Check(agent != null && agent.isOnNavMesh, "El profesor creado en la prueba está sobre el NavMesh");
            Teleport(player, new Vector3(11.2f, 0f, 8.4f), 0f);
            agent.updateRotation = false;
            inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            yield return 6f;
            Check(ai.State == TeacherState.Chase || ai.State == TeacherState.Capture, $"El profesor detecta y persigue (estado {ai.State})");
            yield return 6f;
            Check(GameState.Captured && ai.State == TeacherState.Capture, "Captura: el contacto termina la partida");
            yield return 1.5f;
            Check(GameObject.Find("CaptureScreen") != null, "Pantalla de captura visible con opción de reintentar");
            Check(EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null, "La pantalla de captura tiene un botón seleccionado para el mando");
            Shot("captura");
            yield return Realtime(0.4);
            Check(SaveSystem.RestartLevelIndex == 1, "Reinicio desde el Nivel 1");
            agent.updateRotation = true;
        }
    }
}
