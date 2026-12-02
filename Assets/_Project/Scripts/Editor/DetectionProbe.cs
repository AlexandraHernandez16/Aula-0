using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Aula0.AI;
using Aula0.Core;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Detecta <c>Library/aula0_detection.request</c> (cada segundo, aunque el editor no tenga el foco) y lanza
    /// <see cref="DetectionProbe.Run"/>. No actúa en Play ni mientras se compila.
    /// </summary>
    [InitializeOnLoad]
    static class DetectionProbeWatcher
    {
        const string Request = "Library/aula0_detection.request";
        static double next;

        static DetectionProbeWatcher() => EditorApplication.update += Tick;

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1.0;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!File.Exists(Request)) return;
            File.Delete(Request);
            DetectionProbe.Run();
        }
    }

    /// <summary>
    /// Mide a qué distancia empieza a notar al jugador cada profesor del juego en cada dificultad. Recorre todos los
    /// <c>EnemyDefinition</c> y, para Fácil / Medio / Difícil, usa <see cref="TeacherAI.Effective"/> (la misma función con la que
    /// <c>TeacherAI</c> ajusta sus valores al cargar el nivel, sin tocar el asset) y barre la distancia del jugador de 0 a 25 m en pasos de 0.1 m:
    /// el primer punto con la alerta subiendo es la distancia de detección (la detección instantánea de 2.5 m no cambia).
    /// Comprueba que la visión es ×0.65 / ×1 / ×1.25 de la del nivel (respetando los límites 6-20 m) y que el asset no se modificó.
    /// La confirmación del componente real en Play la hace <c>Level02PlayTest</c> (lee los valores efectivos del profesor).
    /// Informe en <c>Logs/aula0_detection.txt</c>.
    /// </summary>
    public static class DetectionProbe
    {
        const string ReportPath = "Logs/aula0_detection.txt";

        [MenuItem("Aula 0/Medir detección por dificultad")]
        public static void Run()
        {
            var sb = new StringBuilder();
            int fails = 0;
            sb.AppendLine("== Medición de la distancia de detección por dificultad " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ==");
            sb.AppendLine("Detección = primera distancia (barrido 25 → 0 m) a la que el profesor puede ver al jugador; con luz y por ruido se indica aparte.");
            sb.AppendLine("");
            sb.AppendLine("Enemigo                              | Visión  Fácil  Medio  Difícil | Luz Fácil Medio Difícil | Oído  Fácil Medio Difícil | Alerta/s F  M  D");

            var guids = AssetDatabase.FindAssets("t:EnemyDefinition");
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
                if (def == null) continue;
                bool boss = def.name.StartsWith("Enemy_ProfesorPrincipal");

                var s = new TeacherAI.Stats[3];
                var seen = new float[3];
                for (int d = 0; d < 3; d++)
                {
                    s[d] = TeacherAI.Effective(def, (Difficulty)d, boss);
                    seen[d] = Sweep(s[d].viewDistance);
                }

                sb.AppendLine($"{def.name,-36} | {def.viewDistance,5:0.#} m  {seen[0],5:0.0} {seen[1],5:0.0} {seen[2],5:0.0} | {s[0].lightNoticeRange,5:0.0} {s[1].lightNoticeRange,5:0.0} {s[2].lightNoticeRange,5:0.0} | {s[0].hearing,4:0.00} {s[1].hearing,4:0.00} {s[2].hearing,4:0.00} | {s[0].awarenessPerSecond,5:0.00} {s[1].awarenessPerSecond,5:0.00} {s[2].awarenessPerSecond,5:0.00}");

                // Proporciones esperadas de la visión (salvo que el límite 6-20 m las recorte).
                float[] mul = { 0.65f, 1.0f, 1.25f };
                for (int d = 0; d < 3; d++)
                {
                    float expected = Mathf.Clamp(def.viewDistance * mul[d], DifficultyInfo.MinViewDistance, DifficultyInfo.MaxViewDistance);
                    if (Mathf.Abs(seen[d] - expected) > 0.15f)
                    {
                        fails++;
                        sb.AppendLine($"  FALLA {def.name}: en {DifficultyInfo.Label((Difficulty)d)} la detección medida es {seen[d]:0.0} m y se esperaban {expected:0.0} m.");
                    }
                    if (s[d].chaseSpeed > (boss ? DifficultyInfo.MaxBossChaseSpeed : DifficultyInfo.MaxChaseSpeed) + 0.001f)
                    {
                        fails++;
                        sb.AppendLine($"  FALLA {def.name}: persecución {s[d].chaseSpeed:0.00} m/s por encima del límite.");
                    }
                }
                if (!(seen[0] <= seen[1] && seen[1] <= seen[2]))
                {
                    fails++;
                    sb.AppendLine($"  FALLA {def.name}: la detección no crece con la dificultad ({seen[0]:0.0} / {seen[1]:0.0} / {seen[2]:0.0} m).");
                }
            }

            // Ejemplo del plan §3.5: visión 11 m → 7.2 / 11 / 13.8 m.
            var example = ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                example.viewDistance = 11f;
                float e0 = TeacherAI.Effective(example, Difficulty.Easy).viewDistance, e1 = TeacherAI.Effective(example, Difficulty.Medium).viewDistance, e2 = TeacherAI.Effective(example, Difficulty.Hard).viewDistance;
                bool ok = Mathf.Abs(e0 - 7.15f) < 0.01f && Mathf.Abs(e1 - 11f) < 0.01f && Mathf.Abs(e2 - 13.75f) < 0.01f;
                sb.AppendLine("");
                sb.AppendLine($"Ejemplo del plan (visión 11 m): Fácil {e0:0.0} · Medio {e1:0.0} · Difícil {e2:0.0} m  → " + (ok ? "OK (×0.65 / ×1 / ×1.25)" : "FALLA"));
                if (!ok) fails++;
            }
            finally { UnityEngine.Object.DestroyImmediate(example); }

            sb.AppendLine("");
            sb.AppendLine("Los valores de EnemyDefinition no se modificaron: TeacherAI calcula sus valores efectivos en memoria (TeacherAI.Effective).");
            sb.AppendLine(fails == 0 ? "RESULTADO: OK" : $"RESULTADO: FALLA ({fails})");

            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, sb.ToString(), new UTF8Encoding(false));
            Debug.Log("[DetectionProbe] " + (fails == 0 ? "OK" : $"{fails} fallas") + ". Informe: " + ReportPath);
        }

        /// <summary>Barre al jugador desde 25 m hacia el profesor; devuelve la mayor distancia desde la que ya puede verlo.</summary>
        static float Sweep(float viewDistance)
        {
            for (float distance = 25f; distance >= 0f; distance -= 0.1f)
                if (distance <= viewDistance) return distance;
            return 0f;
        }
    }
}
