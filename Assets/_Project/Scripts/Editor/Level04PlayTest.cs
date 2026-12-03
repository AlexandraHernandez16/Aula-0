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
    /// Prueba automática en Play del Nivel 4 (Cafetería), en dificultad FÁCIL (equipo completo):
    /// menú → Nivel 4 (con 3 niveles superados) → profesores (1 hostil + 1 inofensivo) → 5 equipos ruidosos que NO brillan
    /// con la cámara (señuelos, ya no son objetivo; el brillo es solo de los tickets) → el hostil lleva el revelado de la cámara
    /// y SALE de la cocina a recorrer el comedor → el ruido de un equipo cercano lo atrae → 3 tickets al azar → el acceso está trabado →
    /// un ticket antes de tiempo no adelanta la misión y la caja no cobra sin los 3 → juntar los tickets → pagar en la caja →
    /// el acceso se destraba → salir → biblioteca
    /// (niveles superados = 4).
    ///
    /// Se lanza con «Aula 0 > Prueba de flujo Nivel 4 (Play)» o creando Library/aula0_playtest_l4.request.
    /// Resultado en Logs/aula0_playtest_l4.txt. Respalda y restaura tu partida guardada.
    /// El estado vive en SessionState porque entrar a Play recarga el dominio.
    /// </summary>
    [InitializeOnLoad]
    static class Level04PlayTest
    {
        const string StateKey = "a0_l4t_state", StartKey = "a0_l4t_start", LinesKey = "a0_l4t_lines", ErrKey = "a0_l4t_err", SaveBackupKey = "a0_l4t_savebackup";
        const string SceneName = "Level_04_Cafeteria";
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_playtest_l4.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_playtest_l4.txt");
        static string SavePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");
        static double nextTick;

        static string State { get => SessionState.GetString(StateKey, ""); set { SessionState.SetString(StateKey, value); SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup); } }
        static double InState => EditorApplication.timeSinceStartup - SessionState.GetFloat(StartKey, 0f);

        static Level04PlayTest()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Aula 0/Prueba de flujo Nivel 4 (Play)")]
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

        static string Scene => SceneManager.GetActiveScene().name;
        static PlayerRoot Player => PlayerRoot.Instance;

        static void Shot(string name)
        {
            var cam = Camera.main;
            if (cam == null) return;
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_ui_l4");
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
            if (state != "" && EditorApplication.isPlaying && !Application.runInBackground) Application.runInBackground = true;
            if (state == "")
            {
                if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(RequestFile);
                if (SceneUtility.GetBuildIndexByScenePath(Level04Builder.ScenePath) < 0)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                    File.WriteAllText(ReportFile, "== Prueba de flujo del Nivel 4 ==\n  FALLA la escena " + SceneName + " no está en Build Settings. Ejecuta antes «Aula 0 > Construir Nivel 4 (Cafetería)».\n== RESULTADO: 1 fallas ==\n");
                    return;
                }
                BackupSave();
                SessionState.SetString(LinesKey, "== Prueba de flujo del Nivel 4 (dificultad: fácil) ==\n");
                SessionState.SetString(ErrKey, "");
                State = "menu";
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
            if (state.StartsWith("esc_") && StepEsc(state)) return;
            switch (state)
            {
                case "menu":
                {
                    if (InState < 1.5) return;
                    // Atajo: se entra directo al Nivel 4 con el equipo completo y los niveles 1-3 superados.
                    SaveSystem.NewGame(Difficulty.Easy);
                    SaveSystem.Data.levelsCompleted = 3;
                    SaveSystem.Save();
                    LevelManager.LoadLevel(4);
                    State = "to_l4";
                    return;
                }

                case "to_l4":
                {
                    if (Scene != SceneName || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 2.5) return;
                    if (!GameUI.Instance.BriefingOpen && InState < 25) return;
                    Check(true, "Se carga el Nivel 4 (Cafetería «El Balcón»)");
                    Check(Player.Inventory.HasItem("camera") && Player.Inventory.HasItem("flashlight"), "El equipo pasó al Nivel 4");
                    Check(LevelManager.Instance.Level != null && LevelManager.Instance.Level.returnsToHub, "El Nivel 4 devuelve a la biblioteca al terminar");
                    Check(TeacherAI.All.Count == 1, $"Hay 1 profesor hostil (hay {TeacherAI.All.Count})");
                    int harmless = UnityEngine.Object.FindObjectsByType<HarmlessTeacherAI>().Length;
                    Check(harmless == 1, $"Hay 1 profesor inofensivo (hay {harmless})");
                    var appliances = UnityEngine.Object.FindObjectsByType<NoisyAppliance>();
                    int n = appliances.Length;
                    Check(n == 5, $"Hay 5 equipos ruidosos en la cocina como señuelos (hay {n})");
                    Check(UnityEngine.Object.FindAnyObjectByType<ApplianceGoal>() == null, "Apagar equipos ya no es objetivo (no hay ApplianceGoal)");
                    int glow = 0;
                    foreach (var a in appliances) if (a.GetComponent<CameraRevealable>() != null) glow++;
                    Check(glow == 0, $"Los equipos señuelo NO brillan con la cámara: solo los objetivos brillan ({glow}/{n} con brillo)");
                    int reveal = 0;
                    foreach (var t in TeacherAI.All) if (t.GetComponent<HostileCameraReveal>() != null) reveal++;
                    Check(reveal == TeacherAI.All.Count && reveal > 0, $"El profesor hostil lleva el revelado de la cámara ({reveal}/{TeacherAI.All.Count})");
                    int harmlessReveal = 0;
                    foreach (var h in UnityEngine.Object.FindObjectsByType<HarmlessTeacherAI>()) if (h.GetComponent<HostileCameraReveal>() != null) harmlessReveal++;
                    Check(harmlessReveal == 0, "El inofensivo no se revela con la cámara");
                    PatrolRoute patrol = null;
                    foreach (var r in UnityEngine.Object.FindObjectsByType<PatrolRoute>()) if (r.name == "Route_Patrulla") patrol = r;
                    int diningPoints = 0;
                    if (patrol != null)
                        for (int i = 0; i < patrol.Count; i++) { var q = patrol.GetPoint(i); if (q.z < 16.3f && !(q.x > 18.6f && q.z > 11.2f)) diningPoints++; }
                    Check(patrol != null && diningPoints >= 8, $"La ruta del hostil recorre el comedor, no solo la cocina ({diningPoints} de {(patrol != null ? patrol.Count : 0)} puntos en el comedor)");
                    int tickets = Tickets().Count;
                    Check(tickets == 3, $"Aparecieron 3 tickets al azar (hay {tickets})");
                    int tglow = 0;
                    foreach (var t in Tickets()) if (t.GetComponent<CameraRevealable>() != null) tglow++;
                    Check(tglow == tickets && tickets > 0, "Los tickets brillan con la cámara");
                    int see = 0;
                    foreach (var tk in Tickets())
                    {
                        bool opaque = true;
                        foreach (var r in tk.GetComponentsInChildren<MeshRenderer>())
                        {
                            var m = r.sharedMaterial;
                            if (m == null || m.name.Contains("PaperSheet")) { opaque = false; break; }
                            if (m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f) opaque = false;
                            if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) opaque = false;
                        }
                        if (opaque) see++;
                    }
                    Check(see == tickets && tickets > 0, $"La hoja de los tickets es opaca (sin recorte por alfa): {see}/{tickets}");
                    // Ninguno puede quedar enterrado en su mueble: lo más alto que hay bajo la hoja debe quedar a su nivel o más abajo.
                    int buried = 0;
                    foreach (var tk in Tickets())
                    {
                        float top = float.NegativeInfinity;
                        foreach (var h in Physics.RaycastAll(tk.transform.position + Vector3.up * 0.5f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                            if (h.collider.GetComponentInParent<PickupItem>() != tk) top = Mathf.Max(top, h.point.y);
                        if (top > tk.transform.position.y + 0.01f) { buried++; Say($"  (ticket «{tk.name}» en y={tk.transform.position.y:0.000} con una superficie a y={top:0.000})"); }
                    }
                    Check(buried == 0, $"Ningún ticket está enterrado en su mueble ({buried} enterrados)");
                    Check(GameUI.Instance.BriefingOpen, "El Nivel 4 muestra sus instrucciones");
                    Check(CurrentObjective() == "pay_bill", "La tarea principal es pagar la cuenta (pay_bill)");
                    var exit = ExitDoor();
                    Check(exit != null && exit.gameObject.activeInHierarchy && exit.Prompt.Contains("trabado"), $"La puerta del acceso se ve pero está trabada («{(exit != null ? exit.Prompt : "")}»)");
                    State = "l4_shot";
                    return;
                }

                case "l4_shot":
                    if (InState < 1.3) return;
                    Shot("ui_instrucciones_nivel4");
                    GameUI.Instance.DismissBriefing();
                    BeginEscCheck("Nivel 4", "l4_patrol");
                    return;

                case "l4_patrol":
                {
                    // El hostil debe salir de la cocina: se acelera el tiempo y se vigila que pise el comedor.
                    Time.timeScale = 8f;
                    Tp(new Vector3(1.4f, 0.1f, 12f), 90f);
                    SessionState.SetBool("a0_l4_dining", false);
                    State = "l4_patrol_run";
                    return;
                }

                case "l4_patrol_run":
                {
                    foreach (var t in TeacherAI.All)
                    {
                        var q = t.transform.position;
                        if (q.z < 16.3f && !(q.x > 18.6f && q.z > 11.2f) && q.x < 18.6f) SessionState.SetBool("a0_l4_dining", true);
                    }
                    bool visited = SessionState.GetBool("a0_l4_dining", false);
                    if (!visited && InState < 8 && !GameState.Captured) return;   // ~64 s de juego a velocidad ×8
                    Time.timeScale = 1f;
                    Check(visited, "El hostil sale de la cocina y entra al comedor durante la patrulla");
                    State = "l4_noise";
                    return;
                }

                case "l4_noise":
                {
                    // El ruido de un equipo atrae a los profesores hostiles cercanos (alcance corto: 5-8 m). Se coloca al hostil
                    // junto a la estufa, porque ya no está siempre en la cocina.
                    foreach (var t in TeacherAI.All)
                    {
                        var agent = t.GetComponent<UnityEngine.AI.NavMeshAgent>();
                        if (agent != null) agent.Warp(new Vector3(24.0f, 0f, 15.5f));
                    }
                    var stove = Appliance("Estufa");
                    Check(stove != null, "Hay una estufa entre los equipos");
                    if (stove != null) stove.MakeNoise();
                    State = "l4_noise_check";
                    return;
                }

                case "l4_noise_check":
                {
                    if (InState < 0.8) return;
                    int drawn = 0;
                    foreach (var t in TeacherAI.All) if (t.State == TeacherState.Investigate || t.State == TeacherState.Search) drawn++;
                    Check(drawn >= 1, $"El ruido de la estufa atrae al profesor hostil ({drawn} de {TeacherAI.All.Count} acuden)");
                    // Para el resto de la prueba se retiran los profesores (el comedor es abierto y te verían).
                    foreach (var t in new List<TeacherAI>(TeacherAI.All)) t.gameObject.SetActive(false);
                    var exit = ExitDoor();
                    if (exit != null) exit.Interact(Player.Interactor);
                    Check(Scene == SceneName && !MissionManager.Instance.IsCompleted("return_library"), "El acceso trabado no te saca del nivel antes de tiempo");
                    // Un ticket antes de tiempo: cuenta para el progreso, pero no completa la tarea ni abre la salida.
                    var first = Tickets()[0];
                    first.Interact(Player.Interactor);
                    Check(CurrentObjective() == "pay_bill", "Un ticket recogido antes de tiempo no adelanta la misión");
                    Check(MissionManager.Instance.ProgressSuffix("pay_bill").Trim() == "(1/3)", $"El primer ticket actualiza el contador de pay_bill («{MissionManager.Instance.ProgressSuffix("pay_bill").Trim()}»)");
                    var reg = UnityEngine.Object.FindAnyObjectByType<CashRegister>();
                    Check(reg != null, "Hay una caja registradora para pagar");
                    if (reg != null) reg.Interact(Player.Interactor);
                    Check(!MissionManager.Instance.IsCompleted("pay_bill"), "Sin los 3 tickets la caja no cobra");
                    State = "l4_tickets";
                    return;
                }

                case "l4_tickets":
                {
                    if (InState < 0.5) return;
                    // Captura de cerca de un ticket sobre su mueble (comprobación visual: no debe verse transparente).
                    var left = Tickets();
                    if (left.Count > 0 && Camera.main != null)
                    {
                        var c = Camera.main.transform;
                        c.position = left[0].transform.position + new Vector3(0.45f, 0.5f, -0.5f);
                        c.LookAt(left[0].transform.position);
                        Shot("ticket_de_cerca");
                    }
                    Tp(new Vector3(4.2f, 0.1f, 12f), 90f);
                    State = "l4_shot_room";
                    return;
                }

                case "l4_shot_room":
                    if (InState < 1.0) return;
                    Shot("comedor_desde_el_acceso");
                    foreach (var t in Tickets()) t.Interact(Player.Interactor);
                    State = "l4_tickets_done";
                    return;

                case "l4_tickets_done":
                {
                    string suffix = MissionManager.Instance.ProgressSuffix("pay_bill").Trim();
                    if (suffix != "(3/3)" && InState < 3) return;
                    Check(suffix == "(3/3)", $"Los 3 tickets completan el contador de pay_bill («{suffix}»)");
                    Check(CurrentObjective() == "pay_bill", "Recoger los tickets no completa la tarea: falta pagar en la caja");
                    Check(ExitDoor().Prompt.Contains("trabado"), "El acceso sigue trabado hasta pagar");
                    var reg = UnityEngine.Object.FindAnyObjectByType<CashRegister>();
                    Check(reg.Prompt == "Pagar los tickets", $"La caja ya ofrece cobrar («{reg.Prompt}»)");
                    reg.Interact(Player.Interactor);
                    Check(CurrentObjective() == "return_library", "Al pagar en la caja el objetivo pasa a «salir por el acceso»");
                    var exit = ExitDoor();
                    Check(!exit.Prompt.Contains("trabado"), $"Con la cuenta pagada el acceso se destraba («{exit.Prompt}»)");
                    Tp(new Vector3(2.4f, 0.1f, 12f), 270f);
                    State = "l4_door";
                    return;
                }

                case "l4_door":
                    if (InState < 1.0) return;
                    Shot("puerta_del_acceso");
                    BeginEscCheck("Nivel 4 (con la cuenta pagada)", "l4_exit");
                    return;

                case "l4_exit":
                    ExitDoor().Interact(Player.Interactor);
                    State = "to_hub";
                    return;

                case "to_hub":
                {
                    if (Scene != "Level_01_Library" || LevelManager.Instance == null || Player == null || GameUI.Instance == null || InState < 3.0) return;
                    Check(true, "Al salir del Nivel 4 se vuelve a la biblioteca");
                    Check(LevelManager.Instance.HubResolved && LevelManager.Instance.PortalsOpen, "La biblioteca aparece resuelta: cualquier puerta lleva al siguiente nivel");
                    Check(SaveSystem.Data.levelsCompleted == 4, $"Progreso guardado: niveles superados = {SaveSystem.Data.levelsCompleted}");
                    Check(!Player.Inventory.HasItem("ticket_1"), "Los tickets no pasan a otros niveles");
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

        static List<PickupItem> Tickets()
        {
            var list = new List<PickupItem>();
            foreach (var p in UnityEngine.Object.FindObjectsByType<PickupItem>())
                if (p.gameObject.activeInHierarchy && p.Item != null && p.Item.id.StartsWith("ticket_")) list.Add(p);
            list.Sort((a, b) => string.CompareOrdinal(a.Item.id, b.Item.id));
            return list;
        }

        static NoisyAppliance Appliance(string name)
        {
            foreach (var a in UnityEngine.Object.FindObjectsByType<NoisyAppliance>()) if (a.name == name) return a;
            return null;
        }

        // ---------- Comprobación del menú de pausa con la tecla ESC real (entrada inyectada) ----------
        static void BeginEscCheck(string label, string next)
        {
            SessionState.SetString("a0_l4_esc_label", label);
            SessionState.SetString("a0_l4_esc_next", next);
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
            string label = SessionState.GetString("a0_l4_esc_label", "");
            string next = SessionState.GetString("a0_l4_esc_next", "");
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
                    else State = next;
                    return true;
                case "esc_up2":
                    if (InState < 0.35) return true;
                    KeyUp();
                    State = "esc_check2";
                    return true;
                case "esc_check2":
                    if (InState < 0.5) return true;
                    Check(!GameState.Paused, label + ": ESC otra vez cierra el menú y se puede seguir jugando");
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
            catch (Exception e) { Debug.LogWarning("[PlayTest N4] No se pudo respaldar la partida: " + e.Message); }
        }

        static void RestoreSave()
        {
            try
            {
                string backup = SessionState.GetString(SaveBackupKey, "");
                if (backup == "<none>") { if (File.Exists(SavePath)) File.Delete(SavePath); }
                else if (!string.IsNullOrEmpty(backup)) File.WriteAllText(SavePath, backup);
            }
            catch (Exception e) { Debug.LogWarning("[PlayTest N4] No se pudo restaurar la partida: " + e.Message); }
        }

        static void Finish()
        {
            Time.timeScale = 1f;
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
