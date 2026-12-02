using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Aula0.Core;
using Aula0.Interaction;
using Aula0.Levels;
using Aula0.Player;
using Aula0.UI;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Prueba de regresión de la biblioteca (Fase 7): pantalla negra tras perder y biblioteca/linterna azul al volver.
    ///
    /// Recorrido (dificultad Fácil, para tener la linterna): biblioteca en su primera visita → Nivel 3 (linterna y cámara
    /// encendidas) → regreso → Nivel 7 → regreso → Nivel 2 con el velo del fundido puesto a negro, captura simulada y
    /// «Reintentar» → biblioteca. En cada visita a la biblioteca: el jugador se coloca en el punto de regreso mirando a la
    /// recepción, con la linterna encendida, la cámara apagada, las figuras ocultas y los fluorescentes que parpadean
    /// congelados, y se renderiza su cámara. Compara con la primera visita:
    ///  - luminancia media dentro de ±20 %;
    ///  - relación azul/rojo no mayor a 1.15 veces la de la primera visita.
    /// Además comprueba que no queda velo negro, el número de figuras (3 / 5 / 8 / 3) y deja un diagnóstico (RenderSettings,
    /// sonda de ambiente, linterna, cámara, Volumes y valores finales de la pila de postproceso) con las líneas que cambian
    /// respecto a la primera visita: ahí está el origen si el defecto reaparece.
    ///
    /// «Aula 0 > Prueba de aspecto de la biblioteca (Play)» o Library/aula0_test_biblioteca.request.
    /// Informe en Logs/aula0_library_look.txt y capturas en Logs/shots_biblioteca_look/. Respalda y restaura tu partida.
    /// </summary>
    [InitializeOnLoad]
    static class LibraryLookTest
    {
        const string StateKey = "a0_llt_state", StartKey = "a0_llt_start", LinesKey = "a0_llt_lines", ErrKey = "a0_llt_err", SaveBackupKey = "a0_llt_savebackup";
        const string LibraryScene = "Level_01_Library";
        static readonly Vector3 MeasurePoint = new Vector3(23.5f, 0f, 9.2f); // punto de regreso (recepción)
        const float MeasureYaw = 180f;
        static readonly string[] Visits = { "primera_visita", "tras_nivel_3", "tras_nivel_7", "tras_captura" };

        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_test_biblioteca.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_library_look.txt");
        static string ShotsDir => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_biblioteca_look");
        static string SavePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");
        static double nextTick;

        static string State { get => SessionState.GetString(StateKey, ""); set { SessionState.SetString(StateKey, value); SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup); } }
        static double InState => EditorApplication.timeSinceStartup - SessionState.GetFloat(StartKey, 0f);
        static string Scene => SceneManager.GetActiveScene().name;
        static PlayerRoot Player => PlayerRoot.Instance;

        static LibraryLookTest()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Aula 0/Prueba de aspecto de la biblioteca (Play)")]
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
            nextTick = EditorApplication.timeSinceStartup + 0.25;

            string state = State;
            if (state == "")
            {
                if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(RequestFile);
                BackupSave();
                SessionState.SetString(LinesKey, "== Prueba de aspecto de la biblioteca (Fase 7) ==\n");
                SessionState.SetString(ErrKey, "");
                foreach (var v in Visits) SessionState.EraseString("a0_llt_m_" + v);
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

        static bool InLibrary(double settle) =>
            Scene == LibraryScene && LevelManager.Instance != null && LevelManager.Instance.Level != null &&
            LevelManager.Instance.Level.isHub && Player != null && InState > settle;

        static void Step(string state)
        {
            switch (state)
            {
                case "menu":
                {
                    var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    if (menu != null && InState > 1.2) { menu.StartGame(Difficulty.Easy); State = "v1"; return; }
                    if (menu == null && InState > 3)
                    {
                        // Play arrancó en otra escena: partida nueva y biblioteca directamente.
                        SaveSystem.NewGame(Difficulty.Easy);
                        LevelManager.LoadLevel(1);
                        State = "v1";
                    }
                    return;
                }

                // ---------- (a) primera visita ----------
                case "v1":
                    if (!InLibrary(3.0)) return;
                    Say("-- Biblioteca, primera visita --");
                    CommonLibraryChecks(0);
                    PrepareMeasure();
                    State = "v1_m";
                    return;
                case "v1_m":
                    if (InState < 0.9) return;
                    Measure(Visits[0]);
                    State = GoTo(3) ? "l3" : "go7";
                    return;

                // ---------- (b) volver del Nivel 3 ----------
                case "l3":
                    if (!InLevel(3, 4.0)) return;
                    UseLightAndCamera();
                    State = "l3_wait";
                    return;
                case "l3_wait":
                    if (InState < 2.5) return;
                    LevelManager.Instance.CompleteLevel();
                    State = "v3";
                    return;
                case "v3":
                    if (!InLibrary(3.5)) return;
                    Say("-- Biblioteca, de vuelta del Nivel 3 --");
                    Check(LevelManager.Instance.HubResolved, "Se volvió a la biblioteca como regreso (sin repetir instrucciones)");
                    CommonLibraryChecks(SaveSystem.Data.levelsCompleted);
                    PrepareMeasure();
                    State = "v3_m";
                    return;
                case "v3_m":
                    if (InState < 0.9) return;
                    Measure(Visits[1]);
                    State = "go7";
                    return;

                // ---------- (b) volver del Nivel 7 ----------
                case "go7":
                    State = GoTo(7) ? "l7" : "go2";
                    return;
                case "l7":
                {
                    if (!InLevel(7, 6.0)) return;
                    var world = ParkingWorld.Instance;
                    if (world != null && !world.IsReady) return;
                    UseLightAndCamera();
                    State = "l7_wait";
                    return;
                }
                case "l7_wait":
                    if (InState < 3.0) return;
                    LevelManager.Instance.CompleteLevel();
                    State = "v7";
                    return;
                case "v7":
                    if (!InLibrary(3.5)) return;
                    Say("-- Biblioteca, de vuelta del Nivel 7 --");
                    CommonLibraryChecks(SaveSystem.Data.levelsCompleted);
                    PrepareMeasure();
                    State = "v7_m";
                    return;
                case "v7_m":
                    if (InState < 0.9) return;
                    Measure(Visits[2]);
                    State = "go2";
                    return;

                // ---------- (c) captura con el velo a negro y reinicio ----------
                case "go2":
                    State = GoTo(2) ? "l2" : "finish";
                    return;
                case "l2":
                    if (!InLevel(2, 3.0)) return;
                    UseLightAndCamera();
                    // Simula un fundido a negro interrumpido (p. ej. ser atrapado al cruzar una puerta con fundido).
                    LevelManager.Instance.StartCoroutine(ScreenFade.FadeOut(0.1f));
                    State = "l2_cap";
                    return;
                case "l2_cap":
                    if (InState < 0.8) return;
                    Say("-- Captura simulada en el Nivel 2 con el velo del fundido puesto --");
                    Check(ScreenFade.VeilAlpha > 0.9f, $"Simulación: el velo negro está puesto antes de la captura (opacidad {ScreenFade.VeilAlpha:0.00})");
                    GameState.SetCaptured(true);
                    GameEvents.RaisePlayerCaptured();
                    State = "l2_retry";
                    return;
                case "l2_retry":
                    if (InState < 2.5) return;
                    Check(GameState.Captured, "La captura quedó registrada (pantalla de captura)");
                    LevelManager.Instance.RestartAfterCapture(); // lo mismo que el botón «Reintentar»
                    State = "vC";
                    return;
                case "vC":
                    if (!InLibrary(3.5)) return;
                    Say("-- Biblioteca tras ser atrapado y reiniciar --");
                    Check(!GameState.Captured && Mathf.Approximately(Time.timeScale, 1f), "El estado de captura y la escala de tiempo se reiniciaron");
                    CommonLibraryChecks(SaveSystem.Data.levelsCompleted);
                    PrepareMeasure();
                    State = "vC_m";
                    return;
                case "vC_m":
                    if (InState < 0.9) return;
                    Measure(Visits[3]);
                    State = "finish";
                    return;

                case "finish":
                    Compare();
                    Finish();
                    return;
            }
        }

        // ---------- Pasos ----------

        static bool GoTo(int index)
        {
            var catalog = LevelCatalog.Instance;
            var def = catalog != null ? catalog.Get(index) : null;
            if (def == null || string.IsNullOrEmpty(def.sceneName) || !Application.CanStreamedLevelBeLoaded(def.sceneName))
            {
                Say($"  FALLA El Nivel {index} no se puede cargar (¿está en Build Settings?): se omite esa visita.");
                return false;
            }
            // Como al cruzar una puerta-portal de la biblioteca.
            string door = "";
            foreach (var d in UnityEngine.Object.FindObjectsByType<DoorInteractable>())
                if (!d.IsEntranceGlass) { door = d.Id; break; }
            if (Scene == LibraryScene) SaveSystem.EnterLevelThrough(door, 1);
            ScreenFade.RequestFadeIn();
            LevelManager.LoadLevel(index);
            SessionState.SetString("a0_llt_target", def.sceneName);
            return true;
        }

        static bool InLevel(int index, double settle) =>
            Scene == SessionState.GetString("a0_llt_target", "") && LevelManager.Instance != null && Player != null && InState > settle;

        static void UseLightAndCamera()
        {
            var flash = Flashlight.Instance;
            if (flash != null && flash.Unlocked && !flash.IsOn) flash.Toggle();
            var cam = HandCamera.Instance;
            if (cam != null && cam.Unlocked && !cam.IsOn) cam.Toggle();
        }

        static void CommonLibraryChecks(int levelsCompleted)
        {
            Check(ScreenFade.VeilAlpha < 0.01f, $"No queda velo negro del fundido (opacidad {ScreenFade.VeilAlpha:0.00})");
            Check(Mathf.Approximately(Shader.GetGlobalFloat("_Aula0HaloDim"), 0f), "El valor global _Aula0HaloDim está en 0");

            var guard = UnityEngine.Object.FindAnyObjectByType<LibraryLookGuard>();
            Check(guard != null && guard.HasReference, "La biblioteca tiene LibraryLookGuard con ambiente de referencia");

            var spawner = LibraryFigureSpawner.Instance;
            if (spawner == null)
            {
                Check(false, "La biblioteca tiene _LibraryFigures (ejecuta «Aula 0 > Biblioteca: colocar figuras»)");
                return;
            }
            int expected = LibraryFigureSpawner.ExpectedCount(levelsCompleted);
            Check(spawner.ActiveCount == expected, $"Figuras: {spawner.ActiveCount} (se esperaban {expected} con levelsCompleted = {levelsCompleted})");
            var doors = LibraryFigureSpawner.DoorCenters();
            bool far = true;
            foreach (var f in spawner.Active)
                if (!LibraryFigureSpawner.IsClear(f.transform.position, doors, spawner.ReceptionArea, spawner.MinDistanceFromDoors - 0.05f, spawner.MinDistanceFromReception - 0.05f)) far = false;
            Check(far, "Todas las figuras están a 3 m o más de las puertas-portal y de la recepción");
            bool harmless = true;
            foreach (var f in spawner.Active)
                if (f.GetComponentInChildren<Aula0.AI.TeacherAI>(true) != null || f.GetComponentInChildren<UnityEngine.AI.NavMeshAgent>(true) != null) harmless = false;
            Check(harmless, "Ninguna figura lleva TeacherAI ni NavMeshAgent");
        }

        static void PrepareMeasure()
        {
            var cc = Player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Player.transform.position = MeasurePoint;
            if (cc != null) cc.enabled = true;
            Player.Look.SetYaw(MeasureYaw);

            var flash = Flashlight.Instance;
            if (flash != null && flash.Unlocked && !flash.IsOn) flash.Toggle();
            var cam = HandCamera.Instance;
            if (cam != null && cam.IsOn) cam.Toggle();

            if (LibraryFigureSpawner.Instance != null) LibraryFigureSpawner.Instance.SetVisible(false);
            foreach (var f in UnityEngine.Object.FindObjectsByType<FlickerLight>())
            {
                f.enabled = false;
                foreach (var l in f.GetComponentsInChildren<Light>(true)) l.enabled = false;
                foreach (var r in f.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(null);
            }
        }

        static void Measure(string name)
        {
            var cam = Player.Look.Camera;
            const int w = 640, h = 360;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = prev;

            double r = 0, g = 0, b = 0;
            var px = tex.GetPixels32();
            foreach (var p in px) { r += p.r; g += p.g; b += p.b; }
            r /= px.Length * 255.0; g /= px.Length * 255.0; b /= px.Length * 255.0;
            double lum = 0.2126 * r + 0.7152 * g + 0.0722 * b;
            double ratio = b / Math.Max(r, 0.005);

            Directory.CreateDirectory(ShotsDir);
            File.WriteAllBytes(Path.Combine(ShotsDir, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(tex);

            var ci = CultureInfo.InvariantCulture;
            SessionState.SetString("a0_llt_m_" + name, lum.ToString("R", ci) + ";" + ratio.ToString("R", ci));
            SessionState.SetString("a0_llt_d_" + name, Diagnostics());
            Say($"  Medición «{name}»: luminancia {lum:0.0000}, azul/rojo {ratio:0.000} (R {r:0.000} G {g:0.000} B {b:0.000})");
        }

        /// <summary>Estado de render que puede cambiar entre visitas, una propiedad por línea (para comparar).</summary>
        static string Diagnostics()
        {
            var sb = new StringBuilder();
            void L(string k, object v) => sb.Append(k).Append(" = ").Append(Convert.ToString(v, CultureInfo.InvariantCulture)).Append('\n');

            L("RenderSettings.fog", $"{RenderSettings.fog} {RenderSettings.fogMode} {RenderSettings.fogColor} densidad {RenderSettings.fogDensity:0.#####}");
            L("RenderSettings.ambientMode", RenderSettings.ambientMode);
            L("RenderSettings.ambientLight", RenderSettings.ambientLight);
            L("RenderSettings.ambientIntensity", RenderSettings.ambientIntensity.ToString("0.###"));
            L("RenderSettings.reflectionIntensity", RenderSettings.reflectionIntensity.ToString("0.###"));
            L("RenderSettings.defaultReflectionMode", RenderSettings.defaultReflectionMode);
            L("RenderSettings.skybox", RenderSettings.skybox != null ? RenderSettings.skybox.name : "ninguno");
            var probe = RenderSettings.ambientProbe;
            var dirs = new[] { Vector3.up, Vector3.down, Vector3.forward };
            var cols = new Color[3];
            probe.Evaluate(dirs, cols);
            L("Sonda de ambiente (arriba)", Rgb(cols[0]));
            L("Sonda de ambiente (abajo)", Rgb(cols[1]));
            L("Sonda de ambiente (horizonte)", Rgb(cols[2]));
            L("LightmapSettings.lightmaps", LightmapSettings.lightmaps.Length);
            L("_Aula0HaloDim", Shader.GetGlobalFloat("_Aula0HaloDim"));

            var flash = Flashlight.Instance;
            if (flash != null && flash.Spot != null)
            {
                L("Linterna.color", Rgb(flash.Spot.color));
                L("Linterna.useColorTemperature", flash.Spot.useColorTemperature);
                L("Linterna.intensity", flash.Spot.intensity.ToString("0.##"));
                L("Linterna.IntensityMultiplier", flash.IntensityMultiplier);
                L("Linterna.cookie", flash.Spot.cookie != null ? flash.Spot.cookie.name : "ninguna");
            }
            var cam = Player.Look.Camera;
            L("Cámara.clearFlags", cam.clearFlags);
            L("Cámara.backgroundColor", Rgb(cam.backgroundColor));
            L("Cámara.farClipPlane", cam.farClipPlane);
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) L("Cámara.renderPostProcessing", data.renderPostProcessing);

            var volumes = new List<string>();
            foreach (var v in UnityEngine.Object.FindObjectsByType<Volume>())
                if (v.isActiveAndEnabled && v.weight > 0.001f)
                    volumes.Add($"{v.name} [{(v.sharedProfile != null ? v.sharedProfile.name : "sin perfil")}] peso {v.weight:0.##} prioridad {v.priority}");
            volumes.Sort(StringComparer.Ordinal);
            L("Volumes activos", string.Join(" | ", volumes));

            var stack = VolumeManager.instance.stack;
            var ca = stack.GetComponent<ColorAdjustments>();
            if (ca != null) L("Pila: ColorAdjustments", $"filtro {Rgb(ca.colorFilter.value)} exposición {ca.postExposure.value:0.##} saturación {ca.saturation.value:0.#} matiz {ca.hueShift.value:0.#}");
            var wb = stack.GetComponent<WhiteBalance>();
            if (wb != null) L("Pila: WhiteBalance", $"temperatura {wb.temperature.value:0.#} tinte {wb.tint.value:0.#}");
            var st = stack.GetComponent<SplitToning>();
            if (st != null) L("Pila: SplitToning", $"sombras {Rgb(st.shadows.value)} luces {Rgb(st.highlights.value)}");
            var lgg = stack.GetComponent<LiftGammaGain>();
            if (lgg != null) L("Pila: LiftGammaGain", $"lift {lgg.lift.value} gamma {lgg.gamma.value} gain {lgg.gain.value}");

            var guard = UnityEngine.Object.FindAnyObjectByType<LibraryLookGuard>();
            L("LibraryLookGuard.correcciones", guard != null ? guard.Corrections : -1);
            return sb.ToString();
        }

        static string Rgb(Color c) => string.Format(CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###}, {2:0.###})", c.r, c.g, c.b);

        static void Compare()
        {
            Say("-- Comparación con la primera visita --");
            var ci = CultureInfo.InvariantCulture;
            string baseRaw = SessionState.GetString("a0_llt_m_" + Visits[0], "");
            if (baseRaw == "") { Say("  FALLA No hay medición de la primera visita."); return; }
            var bp = baseRaw.Split(';');
            double baseLum = double.Parse(bp[0], ci), baseRatio = double.Parse(bp[1], ci);
            string baseDiag = SessionState.GetString("a0_llt_d_" + Visits[0], "");

            for (int i = 1; i < Visits.Length; i++)
            {
                string raw = SessionState.GetString("a0_llt_m_" + Visits[i], "");
                if (raw == "") { Say($"  FALLA No hay medición «{Visits[i]}»."); continue; }
                var p = raw.Split(';');
                double lum = double.Parse(p[0], ci), ratio = double.Parse(p[1], ci);
                double dl = baseLum > 1e-6 ? (lum - baseLum) / baseLum : 0;
                Check(Math.Abs(dl) <= 0.20, $"«{Visits[i]}»: luminancia {lum:0.0000} vs {baseLum:0.0000} ({dl * 100:+0.0;-0.0} %, máx. ±20 %)");
                Check(ratio <= baseRatio * 1.15, $"«{Visits[i]}»: azul/rojo {ratio:0.000} vs {baseRatio:0.000} (×{ratio / Math.Max(baseRatio, 1e-6):0.00}, máx. ×1.15)");
            }

            Say("-- Diagnóstico de la primera visita --");
            foreach (var line in baseDiag.Split('\n')) if (line.Length > 0) Say("    " + line);
            for (int i = 1; i < Visits.Length; i++)
            {
                string diag = SessionState.GetString("a0_llt_d_" + Visits[i], "");
                if (diag == "") continue;
                var baseLines = new HashSet<string>(baseDiag.Split('\n'));
                var diffs = new List<string>();
                foreach (var line in diag.Split('\n')) if (line.Length > 0 && !baseLines.Contains(line)) diffs.Add(line);
                Say($"-- Diferencias «{Visits[i]}» respecto a la primera visita: {(diffs.Count == 0 ? "ninguna" : diffs.Count.ToString())} --");
                foreach (var d in diffs) Say("    " + d);
            }
        }

        // ---------- Partida guardada y cierre ----------

        static void BackupSave()
        {
            try { SessionState.SetString(SaveBackupKey, File.Exists(SavePath) ? File.ReadAllText(SavePath) : "<none>"); }
            catch (Exception e) { Debug.LogWarning("[LibraryLookTest] No se pudo respaldar la partida: " + e.Message); }
        }

        static void RestoreSave()
        {
            try
            {
                string backup = SessionState.GetString(SaveBackupKey, "");
                if (backup == "<none>") { if (File.Exists(SavePath)) File.Delete(SavePath); }
                else if (!string.IsNullOrEmpty(backup)) File.WriteAllText(SavePath, backup);
            }
            catch (Exception e) { Debug.LogWarning("[LibraryLookTest] No se pudo restaurar la partida: " + e.Message); }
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

            RestoreSave();
            SessionState.SetString(StateKey, "");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }
    }
}
