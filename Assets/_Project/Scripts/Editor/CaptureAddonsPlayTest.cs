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
using Aula0.Player;
using Aula0.UI;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Prueba de la Fase 6 del plan de balanceo: la cámara revela al hostil y el susto de captura.
    ///
    /// Recorrido (dificultad Medio, que empieza con la cámara) en el Nivel 2:
    ///  1. Cada hostil recibe <see cref="HostileCameraReveal"/> y <see cref="CaptureScreamer"/>; se coloca un profesor
    ///     inofensivo (<c>Teacher_Harmless.prefab</c>) junto al jugador y se comprueba que no recibe nada.
    ///  2. Con los hostiles congelados: cámara encendida a ~5 m → revelado; a ~11 m en Difícil (alcance 8) → no; en Medio
    ///     (alcance 15) → sí; cámara apagada → no.
    ///  3. Captura → el susto se dispara (<c>PlayCount</c> +1, capa en pantalla, estrobo) y la capa se retira después.
    ///  4. «Reintentar» → biblioteca sin estado de captura.
    ///  5. Nivel 2 otra vez, el hostil se renombra <c>ProfesorPrincipal</c> y se activa «Reducir parpadeos»: captura →
    ///     variante grande y ningún cuadro de estrobo.
    ///
    /// «Aula 0 > Prueba de cámara y susto de captura (Play)» o Library/aula0_test_captura.request.
    /// Informe en Logs/aula0_capture_addons.txt y capturas en Logs/shots_captura/. Respalda y restaura tu partida y la
    /// opción «Reducir parpadeos».
    /// </summary>
    [InitializeOnLoad]
    static class CaptureAddonsPlayTest
    {
        const string Prefix = "a0_cap_";
        const string StateKey = Prefix + "state", StartKey = Prefix + "start", LinesKey = Prefix + "lines", ErrKey = Prefix + "err",
            SaveBackupKey = Prefix + "savebackup", FlashBackupKey = Prefix + "flash";
        const string LibraryScene = "Level_01_Library";
        const string HarmlessPrefab = "Assets/_Project/Prefabs/Enemies/Teacher_Harmless.prefab";

        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_test_captura.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_capture_addons.txt");
        static string ShotsDir => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_captura");
        static string SavePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");
        static double nextTick;

        static string State { get => SessionState.GetString(StateKey, ""); set { SessionState.SetString(StateKey, value); SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup); } }
        static double InState => EditorApplication.timeSinceStartup - SessionState.GetFloat(StartKey, 0f);
        static string Scene => SceneManager.GetActiveScene().name;
        static PlayerRoot Player => PlayerRoot.Instance;

        static CaptureAddonsPlayTest()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Aula 0/Prueba de cámara y susto de captura (Play)")]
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
        static void SetInt(string k, int v) => SessionState.SetInt(Prefix + k, v);
        static int Int(string k) => SessionState.GetInt(Prefix + k, 0);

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
                SessionState.SetInt(FlashBackupKey, GameSettings.ReduceFlashing ? 1 : 0);
                SessionState.SetString(LinesKey, "== Prueba de cámara y susto de captura (Fase 6) ==\n");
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

            if (InState > 45) { Say($"FALLA: tiempo agotado en el estado '{state}' (escena '{Scene}')."); Finish(); return; }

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
                    GameSettings.ReduceFlashing = false;
                    LoadLevel2();
                    State = "l2";
                    return;

                // ---------- 1. Complementos en los hostiles, nada en el inofensivo ----------
                case "l2":
                {
                    if (!InLevel2(3.0)) return;
                    Say("-- Nivel 2: complementos --");
                    CloseBriefing();
                    var hostiles = FindHostiles();
                    Check(hostiles.Length > 0, $"Hay profesores hostiles en la escena ({hostiles.Length})");
                    bool all = hostiles.Length > 0;
                    foreach (var h in hostiles)
                        all &= h.GetComponent<HostileCameraReveal>() != null && h.GetComponent<CaptureScreamer>() != null;
                    Check(all, "Cada hostil tiene HostileCameraReveal y CaptureScreamer (TeacherAddonBootstrap)");
                    FreezeHostiles(hostiles);

                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HarmlessPrefab);
                    Check(prefab != null, "Se cargó Teacher_Harmless.prefab");
                    if (prefab != null && NavMesh.SamplePosition(Player.transform.position + Player.transform.forward * 3f, out var hit, 4f, NavMesh.AllAreas))
                    {
                        var harmless = UnityEngine.Object.Instantiate(prefab, hit.position, Quaternion.identity);
                        harmless.name = "PruebaInofensivo";
                    }
                    else Say("  FALLA No se pudo colocar el profesor inofensivo de prueba.");

                    var cam = HandCamera.Instance;
                    Check(cam != null && cam.Unlocked, "En Medio el jugador tiene la cámara");
                    if (cam == null || !cam.Unlocked)
                        Say($"  INFO cámara={(cam != null ? "sí" : "null")}, objetos guardados=[{string.Join(",", SaveSystem.Data.items)}], dificultad={SaveSystem.CurrentDifficulty}, jugador={(Player != null ? Player.name : "null")}, escena={Scene}");
                    if (cam != null && !cam.IsOn) cam.Toggle();

                    var target = hostiles.Length > 0 ? hostiles[0] : null;
                    if (target == null) { State = "finish"; return; }
                    target_ = target;
                    PlacePlayer(target.transform, 5f);
                    State = "rev_near";
                    return;
                }

                // ---------- 2. Alcance de la cámara según la dificultad ----------
                case "rev_near":
                {
                    if (InState < 1.6) return; // da tiempo al TeacherAddonBootstrap (cada 1 s) de revisar al inofensivo
                    Say("-- Revelado con la cámara --");
                    var t = Target();
                    var rev = t != null ? t.GetComponent<HostileCameraReveal>() : null;
                    float d = Dist(t);
                    Check(rev != null && rev.IsRevealed, $"Medio, a {d:0.0} m (alcance {(rev != null ? rev.CurrentRange : 0):0}): el hostil se revela");
                    var harmless = GameObject.Find("PruebaInofensivo");
                    Check(harmless != null && harmless.GetComponentInChildren<HostileCameraReveal>() == null && harmless.GetComponentInChildren<CaptureScreamer>() == null,
                        "El profesor inofensivo no recibe revelado ni susto");
                    Shot("01_revelado_medio_cerca");
                    SaveSystem.Data.difficulty = (int)Difficulty.Hard;
                    PlacePlayer(t.transform, 11f);
                    State = "rev_far_hard";
                    return;
                }
                case "rev_far_hard":
                {
                    if (InState < 1.0) return;
                    var t = Target();
                    var rev = t.GetComponent<HostileCameraReveal>();
                    float d = Dist(t);
                    Check(d > rev.CurrentRange + 0.5f ? !rev.IsRevealed : false, $"Difícil, a {d:0.0} m (alcance {rev.CurrentRange:0}): el hostil NO se revela");
                    Shot("02_dificil_lejos");
                    SaveSystem.Data.difficulty = (int)Difficulty.Medium;
                    State = "rev_far_medium";
                    return;
                }
                case "rev_far_medium":
                {
                    if (InState < 1.0) return;
                    var t = Target();
                    var rev = t.GetComponent<HostileCameraReveal>();
                    float d = Dist(t);
                    Check(d < rev.CurrentRange - 1f && rev.IsRevealed, $"Medio, a {d:0.0} m (alcance {rev.CurrentRange:0}): el hostil se revela");
                    HandCamera.Instance.Toggle();
                    State = "rev_off";
                    return;
                }
                case "rev_off":
                {
                    if (InState < 1.0) return;
                    var rev = Target().GetComponent<HostileCameraReveal>();
                    Check(!HandCamera.Instance.IsOn && !rev.IsRevealed, "Con la cámara apagada el hostil no se revela");
                    PlacePlayer(Target().transform, 2.5f);
                    State = "cap";
                    return;
                }

                // ---------- 3. Susto de captura ----------
                case "cap":
                    if (InState < 0.5) return;
                    Say("-- Susto de captura --");
                    SetInt("plays", CaptureScreamer.PlayCount);
                    ForceCapture(Target());
                    State = "cap_check";
                    return;
                case "cap_check":
                {
                    if (InState < 0.5) return;
                    var scr = Target().GetComponent<CaptureScreamer>();
                    Check(CaptureScreamer.PlayCount == Int("plays") + 1 && scr.IsPlaying, "La captura dispara el susto del hostil");
                    Check(GameObject.Find("CaptureScreamer") != null, "La capa del susto está en pantalla");
                    Check(!CaptureScreamer.LastRunWasBoss, "Variante normal (no es el Profesor Principal)");
                    Shot("03_susto");
                    State = "cap_end";
                    return;
                }
                case "cap_end":
                {
                    if (InState < 2.2) return;
                    var t = Target();
                    var scr = t.GetComponent<CaptureScreamer>();
                    Check(!scr.IsPlaying && GameObject.Find("CaptureScreamer") == null, "La capa del susto se retiró");
                    Check(CaptureScreamer.LastRunStrobeFrames > 0, $"Con «Reducir parpadeos» apagado hubo estrobo ({CaptureScreamer.LastRunStrobeFrames} cuadros)");
                    bool visible = false;
                    foreach (var r in t.GetComponentsInChildren<Renderer>()) if (r.enabled && r.name != "HostileCameraAura") { visible = true; break; }
                    Check(visible, "El cuerpo del profesor vuelve a verse");
                    Check(GameState.Captured, "Queda la pantalla de captura");
                    Shot("04_pantalla_captura");
                    LevelManager.Instance.RestartAfterCapture(); // lo mismo que «Reintentar»
                    State = "lib";
                    return;
                }

                // ---------- 4. Reinicio ----------
                case "lib":
                    if (Scene != LibraryScene || Player == null || InState < 2.5) return;
                    Say("-- Reinicio --");
                    Check(!GameState.Captured, "Tras «Reintentar» se carga la biblioteca sin estado de captura");
                    // La biblioteca vuelve a estar por resolver: su BriefingPanel pausa el juego con las instrucciones (esperado).
                    Say($"  INFO pausa={GameState.Paused} (las instrucciones de la biblioteca pausan al reiniciar desde el Nivel 1)");
                    Check(GameObject.Find("CaptureScreamer") == null, "No queda capa del susto");
                    LoadLevel2();
                    State = "l2b";
                    return;

                // ---------- 5. Profesor Principal y «Reducir parpadeos» ----------
                case "l2b":
                {
                    if (!InLevel2(3.0)) return;
                    Say("-- Variante del Profesor Principal con «Reducir parpadeos» --");
                    CloseBriefing();
                    var hostiles = FindHostiles();
                    FreezeHostiles(hostiles);
                    var t = hostiles.Length > 0 ? hostiles[0] : null;
                    if (t == null) { Say("  FALLA No hay hostil al volver al Nivel 2."); State = "finish"; return; }
                    t.name = CaptureScreamer.BossName;
                    target_ = t;
                    GameSettings.ReduceFlashing = true;
                    PlacePlayer(t.transform, 2.5f);
                    SetInt("plays", CaptureScreamer.PlayCount);
                    State = "cap2";
                    return;
                }
                case "cap2":
                    if (InState < 0.5) return;
                    ForceCapture(Target());
                    State = "cap2_check";
                    return;
                case "cap2_check":
                    if (InState < 0.5) return;
                    Check(CaptureScreamer.PlayCount == Int("plays") + 1 && CaptureScreamer.LastRunWasBoss, "ProfesorPrincipal usa la variante grande");
                    Shot("05_susto_profesor_principal_sin_parpadeos");
                    State = "cap2_end";
                    return;
                case "cap2_end":
                    if (InState < 2.2) return;
                    Check(CaptureScreamer.LastRunStrobeFrames == 0, "Con «Reducir parpadeos» no hay ningún cuadro de estrobo");
                    Check(GameObject.Find("CaptureScreamer") == null, "La capa del susto se retiró");
                    State = "finish";
                    return;

                case "finish":
                    Finish();
                    return;
            }
        }

        // ---------- Utilidades ----------

        // Momento en que terminó de cargar la escena pedida (no basta con el nombre: el editor pudo tenerla ya abierta).
        static bool level2Loaded;
        static double level2LoadedAt;

        static void LoadLevel2()
        {
            level2Loaded = false;
            SceneManager.sceneLoaded -= OnLevel2Loaded;
            SceneManager.sceneLoaded += OnLevel2Loaded;
            ScreenFade.RequestFadeIn();
            LevelManager.LoadLevel(2);
        }

        static void OnLevel2Loaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnLevel2Loaded;
            level2Loaded = true;
            level2LoadedAt = EditorApplication.timeSinceStartup;
        }

        static bool InLevel2(double settle)
        {
            var catalog = LevelCatalog.Instance;
            var def = catalog != null ? catalog.Get(2) : null;
            return level2Loaded && EditorApplication.timeSinceStartup - level2LoadedAt > settle &&
                def != null && Scene == def.sceneName && LevelManager.Instance != null && Player != null;
        }

        /// <summary>Cierra el panel de instrucciones del nivel (pausa el juego y tapa la escena en las capturas).</summary>
        static void CloseBriefing()
        {
            foreach (var b in UnityEngine.Object.FindObjectsByType<BriefingPanel>())
                if (b.IsOpen) b.Close();
        }

        static TeacherAI[] FindHostiles() => UnityEngine.Object.FindObjectsByType<TeacherAI>();

        // Profesor bajo prueba. Basta un campo estático: en Play no hay recarga de dominio.
        static TeacherAI target_;
        static TeacherAI Target() => target_;

        /// <summary>Detiene a los hostiles (sin IA ni movimiento) para que no persigan ni atrapen durante la prueba.</summary>
        static void FreezeHostiles(TeacherAI[] hostiles)
        {
            foreach (var h in hostiles)
            {
                var agent = h.GetComponent<NavMeshAgent>();
                if (agent != null && agent.isOnNavMesh) { agent.isStopped = true; agent.velocity = Vector3.zero; }
                h.enabled = false;
            }
        }

        /// <summary>La captura real (<c>TeacherAI.Capture</c>): mismo estado, sonido y evento que en el juego.</summary>
        static void ForceCapture(TeacherAI t)
        {
            var m = typeof(TeacherAI).GetMethod("Capture", BindingFlags.Instance | BindingFlags.NonPublic);
            if (m == null) { Say("  FALLA No se encontró TeacherAI.Capture."); return; }
            m.Invoke(t, null);
        }

        static float Dist(TeacherAI t) =>
            t == null || Player == null ? -1f : Vector3.Distance(Player.EyeTransform.position, t.transform.position + Vector3.up * 1.3f);

        /// <summary>Coloca al jugador sobre el NavMesh a unos <paramref name="meters"/> del profesor, mirándolo.</summary>
        static void PlacePlayer(Transform teacher, float meters)
        {
            Vector3 best = Vector3.zero;
            float bestErr = float.MaxValue;
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                var probe = teacher.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * meters;
                if (!NavMesh.SamplePosition(probe, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - teacher.position.y) > 1f) continue;
                float err = Mathf.Abs(Vector3.Distance(hit.position, teacher.position) - meters);
                if (err < bestErr) { bestErr = err; best = hit.position; }
            }
            if (bestErr == float.MaxValue) { Say($"  FALLA No hay un punto del NavMesh a {meters} m del profesor."); return; }

            var cc = Player.GetComponent<CharacterController>();
            cc.enabled = false;
            Player.transform.position = best;
            cc.enabled = true;
            var flat = Vector3.ProjectOnPlane(teacher.position - best, Vector3.up);
            Player.Look.SetYaw(Quaternion.LookRotation(flat).eulerAngles.y);
        }

        static void Shot(string name)
        {
            try
            {
                Directory.CreateDirectory(ShotsDir);
                ScreenCapture.CaptureScreenshot(Path.Combine(ShotsDir, name + ".png"));
            }
            catch (Exception e) { Debug.LogWarning("[CaptureAddonsPlayTest] No se pudo guardar la captura: " + e.Message); }
        }

        static void BackupSave()
        {
            try { SessionState.SetString(SaveBackupKey, File.Exists(SavePath) ? File.ReadAllText(SavePath) : "<none>"); }
            catch (Exception e) { Debug.LogWarning("[CaptureAddonsPlayTest] No se pudo respaldar la partida: " + e.Message); }
        }

        static void RestoreSave()
        {
            try
            {
                string backup = SessionState.GetString(SaveBackupKey, "");
                if (backup == "<none>") { if (File.Exists(SavePath)) File.Delete(SavePath); }
                else if (!string.IsNullOrEmpty(backup)) File.WriteAllText(SavePath, backup);
            }
            catch (Exception e) { Debug.LogWarning("[CaptureAddonsPlayTest] No se pudo restaurar la partida: " + e.Message); }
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
                File.WriteAllText(ReportFile, lines, new UTF8Encoding(false));
            }
            catch (Exception e) { Debug.LogError(e); }

            GameSettings.ReduceFlashing = SessionState.GetInt(FlashBackupKey, 0) != 0;
            RestoreSave();
            SessionState.SetString(StateKey, "");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }
    }
}
