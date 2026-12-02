using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Entradas para ejecutar las herramientas del Nivel 7 con Unity en modo batch (sin ventana), SOLO con el editor cerrado:
    ///   Unity.exe -batchmode -projectPath "…" -executeMethod Aula0.EditorTools.Level07Batch.Build -logFile …
    /// No usar -quit: estos métodos esperan a que termine el trabajo asíncrono (horneado, Play) y cierran Unity ellos mismos
    /// con código 0 (bien) o 1 (fallas). Con el editor abierto usa los menús o los archivos Library/*.request.
    ///  - Build / BuildNoBake: construye el Nivel 7 (con o sin horneado de luz).
    ///  - Shots: capturas del Nivel 7 en Logs/shots_l7.
    ///  - PlayTest: prueba de flujo del Nivel 7 en Play (Logs/aula0_playtest_l7.txt).
    ///  - Request: lanza cualquier herramienta por archivo de petición y espera su informe
    ///    (-a0request aula0_playtest_l3.request -a0report Logs/aula0_playtest_l3.txt [-a0content medium] [-a0timeout 900]).
    /// </summary>
    public static class Level07Batch
    {
        static double deadline;

        static void Exit(int code)
        {
            Debug.Log("[Aula0 batch] Fin con código " + code);
            EditorApplication.Exit(code);
        }

        static void Wait(Func<bool> done, Func<int> code, double timeoutSeconds)
        {
            deadline = EditorApplication.timeSinceStartup + timeoutSeconds;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (done()) { EditorApplication.update -= tick; Exit(code()); return; }
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    EditorApplication.update -= tick;
                    Debug.LogError("[Aula0 batch] Tiempo agotado.");
                    Exit(2);
                }
            };
            EditorApplication.update += tick;
        }

        public static void Build()
        {
            Level07Builder.Build(true);
            Wait(() => !Level07Builder.IsRunning, () => Level07Builder.LastBuildOk ? 0 : 1, 3600);
        }

        public static void BuildNoBake()
        {
            Level07Builder.Build(false);
            Wait(() => !Level07Builder.IsRunning, () => Level07Builder.LastBuildOk ? 0 : 1, 1200);
        }

        /// <summary>Construye (con o sin horneado según -a0bake 0/1) y, al terminar, saca las capturas en la misma sesión.</summary>
        public static void BuildAndShots()
        {
            bool bake = Arg("-a0bake", "1") != "0";
            Level07Builder.Build(bake);
            Wait(() => !Level07Builder.IsRunning, () =>
            {
                try { Level07Shots.Run(); }
                catch (Exception e) { Debug.LogError(e); return 1; }
                return Level07Builder.LastBuildOk ? 0 : 1;
            }, 3600);
        }

        /// <summary>Construye (horneado según -a0bake), saca capturas y, si la construcción no tuvo errores, corre la prueba de flujo.</summary>
        public static void BuildShotsAndPlayTest()
        {
            bool bake = Arg("-a0bake", "1") != "0";
            Level07Builder.Build(bake);
            deadline = EditorApplication.timeSinceStartup + 3600;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (Level07Builder.IsRunning && EditorApplication.timeSinceStartup < deadline) return;
                EditorApplication.update -= tick;
                try { Level07Shots.Run(); } catch (Exception e) { Debug.LogError(e); }
                if (!Level07Builder.LastBuildOk) { Exit(1); return; }
                Level07PlayTest.StartFromBatch();
            };
            EditorApplication.update += tick;
        }

        public static void Shots()
        {
            try { Level07Shots.Run(); Exit(0); }
            catch (Exception e) { Debug.LogError(e); Exit(1); }
        }

        public static void PlayTest()
        {
            Level07PlayTest.StartFromBatch();
            // El estado de la prueba sobrevive a la recarga de dominio (SessionState); al terminar la propia prueba cierra Unity.
        }

        static string Arg(string name, string fallback = null)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return fallback;
        }

        /// <summary>Lanza una herramienta por su archivo de petición y espera a que su informe se reescriba.</summary>
        public static void Request()
        {
            string request = Arg("-a0request");
            string report = Arg("-a0report");
            string content = Arg("-a0content", "go");
            double timeout = double.Parse(Arg("-a0timeout", "900"), System.Globalization.CultureInfo.InvariantCulture);
            if (string.IsNullOrEmpty(request) || string.IsNullOrEmpty(report)) { Debug.LogError("Faltan -a0request o -a0report."); Exit(3); return; }
            string reportPath = Path.Combine(Directory.GetCurrentDirectory(), report);
            DateTime before = File.Exists(reportPath) ? File.GetLastWriteTimeUtc(reportPath) : DateTime.MinValue;
            SessionState.SetString("a0_batch_report", reportPath);
            SessionState.SetString("a0_batch_before", before.Ticks.ToString());
            // Opcional: -a0final "texto" => el informe solo cuenta como terminado cuando contiene ese texto (p. ej. "== Fin ==" en las construcciones que hornean).
            SessionState.SetString("a0_batch_final", Arg("-a0final", ""));
            SessionState.SetFloat("a0_batch_deadline", (float)(EditorApplication.timeSinceStartup + timeout));
            File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "Library", request), content);
            RequestWaiter.Arm();
        }

        /// <summary>Espera el informe de una petición incluso a través de recargas de dominio (entrar/salir de Play).</summary>
        [InitializeOnLoad]
        static class RequestWaiter
        {
            static double next;
            static RequestWaiter() { if (!string.IsNullOrEmpty(SessionState.GetString("a0_batch_report", ""))) Arm(); }

            public static void Arm() { EditorApplication.update -= Tick; EditorApplication.update += Tick; }

            static void Tick()
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + 1.0;
                string report = SessionState.GetString("a0_batch_report", "");
                if (string.IsNullOrEmpty(report)) { EditorApplication.update -= Tick; return; }
                long before = long.Parse(SessionState.GetString("a0_batch_before", "0"));
                bool written = File.Exists(report) && File.GetLastWriteTimeUtc(report).Ticks > before;
                string finalMarker = SessionState.GetString("a0_batch_final", "");
                if (written && !string.IsNullOrEmpty(finalMarker))
                {
                    try { written = File.ReadAllText(report).Contains(finalMarker); } catch (IOException) { written = false; }
                }
                bool timeout = EditorApplication.timeSinceStartup > SessionState.GetFloat("a0_batch_deadline", 0f);
                if ((!written && !timeout) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                SessionState.SetString("a0_batch_report", "");
                EditorApplication.update -= Tick;
                if (timeout && !written) { Debug.LogError("[Aula0 batch] Tiempo agotado esperando " + report); Exit(2); return; }
                string text = File.ReadAllText(report);
                Exit(text.Contains("FALLA") || text.Contains("ERROR") ? 1 : 0);
            }
        }
    }
}
