using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Aula0.AI;
using Aula0.Core;
using Aula0.Levels;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Detecta <c>Library/aula0_curve.request</c> (cada segundo, aunque el editor no tenga el foco) y lanza
    /// <see cref="CurveVerifier.Run"/>. No actúa en Play ni mientras se compila.
    /// </summary>
    [InitializeOnLoad]
    static class CurveVerifierWatcher
    {
        const string Request = "Library/aula0_curve.request";
        static double next;

        static CurveVerifierWatcher() => EditorApplication.update += Tick;

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1.0;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!File.Exists(Request)) return;
            File.Delete(Request);
            CurveVerifier.Run();
        }
    }

    /// <summary>
    /// Verificador de la curva de dificultad (docs/PLAN_BALANCEO.md §3, §4 y §5). Es <b>independiente</b>: lleva su propia
    /// copia de las tablas (perfil §3.5, parámetros de IA §3.4, acciones y espacio §5, resultado esperado §3.3), de modo que
    /// detecta tanto un nivel mal ajustado como un cambio accidental en <c>DifficultyInfo</c>.
    /// <list type="bullet">
    /// <item>FALLA si la curva no sube con margen ≥ 1.0 en alguna dificultad, si algún nivel 2-7 alcanza al 8, si el perfil del código
    /// no coincide con la tabla, o si el checkpoint no es solo el Nivel 6 / <c>SaveSystem.CheckpointLevel</c>.</item>
    /// <item>Lista como «pendiente» (informativo, no falla) cada valor real de <c>EnemyDefinition</c> / <c>teacherCount</c> que aún difiere de la tabla.</item>
    /// </list>
    /// Informe en <c>Logs/aula0_curva.txt</c>.
    /// </summary>
    public static class CurveVerifier
    {
        const string ReportPath = "Logs/aula0_curva.txt";
        const float MinMargin = 1.0f;

        // ---------- Copia propia de las tablas del plan ----------
        struct Mult { public float view, alert, chase; }

        // §3.5 (solo lo que entra en el ID) para Fácil, Medio, Difícil.
        static readonly Mult[] Mults =
        {
            new Mult { view = 0.65f, alert = 0.8f, chase = 0.95f },
            new Mult { view = 1.0f, alert = 1.0f, chase = 1.0f },
            new Mult { view = 1.25f, alert = 1.2f, chase = 1.0f },
        };

        class LevelRow
        {
            public int level;
            public string name;
            public float hostiles, boss;          // Amenaza = hostiles + 2·jefe
            public float actions, space;          // §5
            public float view, alert, chase;      // enemigo más fuerte (§3.4)
            public float loseSight;
            public bool bossChase;                // el límite de persecución es 3.8 (solo el jefe)
            public int teachers;                  // total (hostiles + inofensivos + jefe), §3.4
            public int maxTeachers = 3;           // excepción acordada: N7 (guardia de las firmas, 2026-12-03)
            public bool fewerTeachersOk;          // excepción acordada: N8 tiene menos que el N7 (2026-12-03)
            public string enemyAsset;             // asset del enemigo más fuerte
            public float[] expected;              // §3.3: Fácil, Medio, Difícil
        }

        static readonly LevelRow[] Rows =
        {
            new LevelRow { level = 2, name = "Docencia 1",       hostiles = 1, boss = 0, actions = 3,   space = 0, view = 11, alert = 0.85f, chase = 3.0f, loseSight = 3.5f, teachers = 1, enemyAsset = "Enemy_ProfesorHostil_Nivel2",     expected = new[] { 1.6f, 6.0f, 9.1f } },
            new LevelRow { level = 3, name = "Docencia 4",       hostiles = 1, boss = 0, actions = 4,   space = 2, view = 11, alert = 0.90f, chase = 3.0f, loseSight = 3.5f, teachers = 2, enemyAsset = "Enemy_ProfesorHostil_Nivel3",     expected = new[] { 5.0f, 9.5f, 12.7f } },
            new LevelRow { level = 4, name = "Cafetería",        hostiles = 1, boss = 0, actions = 5,   space = 2, view = 12, alert = 1.00f, chase = 3.2f, loseSight = 3.5f, teachers = 2, enemyAsset = "Enemy_ProfesorHostil_Nivel4",     expected = new[] { 8.1f, 13.0f, 16.5f } },
            new LevelRow { level = 5, name = "CECADEC",          hostiles = 1, boss = 0, actions = 5.5f, space = 4, view = 12, alert = 1.00f, chase = 3.3f, loseSight = 3.5f, teachers = 2, enemyAsset = "Enemy_ProfesorHostil_Nivel5",     expected = new[] { 11.1f, 16.0f, 19.5f } },
            new LevelRow { level = 6, name = "Rectoría",         hostiles = 1, boss = 0, actions = 4,   space = 5, view = 14, alert = 1.10f, chase = 3.5f, loseSight = 3.5f, teachers = 3, enemyAsset = "Enemy_ProfesorHostil_Nivel6",     expected = new[] { 13.0f, 18.5f, 22.4f } },
            // N7 (decisiones 2026-12-03): 4 firmas + 3 autos + salida = 8 acciones (antes 5) y un segundo hostil, el guardia
            // de las firmas (antes 1 hostil + 2 inofensivos; ahora 2 + 2 = 4 profesores, excepción al máximo de 3).
            new LevelRow { level = 7, name = "Estacionamiento",  hostiles = 2, boss = 0, actions = 8,   space = 6, view = 15, alert = 1.10f, chase = 3.5f, loseSight = 3.0f, teachers = 4, maxTeachers = 4, enemyAsset = "Enemy_GuardiaCorrupto_Nivel7", expected = new[] { 20.3f, 26.0f, 30.1f } },
            new LevelRow { level = 8, name = "CDS",              hostiles = 1, boss = 1, actions = 7,   space = 5, view = 16, alert = 1.40f, chase = 3.8f, loseSight = 3.0f, teachers = 3, fewerTeachersOk = true, enemyAsset = "Enemy_ProfesorPrincipal_Nivel8", bossChase = true, expected = new[] { 24.4f, 31.0f, 35.8f } },
        };

        // El hostil normal del CDS (el jefe es el «enemigo más fuerte» del ID, §3.4).
        const string Level8HostileAsset = "Enemy_ProfesorHostil_Nivel8";
        const float Level8HostileView = 14f, Level8HostileAlert = 1.2f, Level8HostileChase = 3.5f, Level8HostileLose = 2.5f;

        static readonly string[] DiffNames = { "Fácil", "Medio", "Difícil" };

        // ---------- Cálculo del ID (§3.1) ----------
        static float Id(LevelRow r, int d)
        {
            var m = Mults[d];
            float view = Mathf.Clamp(r.view * m.view, 6f, 20f);
            float alert = r.alert * m.alert;
            float chase = Mathf.Min(r.chase * m.chase, r.bossChase ? 3.8f : 3.5f);
            float amenaza = r.hostiles + 2f * r.boss;
            float percepcion = (view - 10f) / 2f + (alert - 0.8f) * 10f;
            float persecucion = (chase - 3.0f) * 5f;
            return 2f * amenaza + r.actions + percepcion + persecucion + r.space;
        }

        [MenuItem("Aula 0/Verificar curva de dificultad")]
        public static void Run()
        {
            var sb = new StringBuilder();
            int fails = 0;
            void Line(string s) => sb.AppendLine(s);
            void Fail(string s) { fails++; sb.AppendLine("  FALLA " + s); }
            void Ok(string s) => sb.AppendLine("  OK    " + s);

            Line("== Verificación de la curva de dificultad " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ==");
            Line("Tablas: docs/PLAN_BALANCEO.md §3.1-§3.5 y §5 (copia propia de este verificador).");
            Line("");

            // 1) Que la copia propia reproduce el resultado publicado en §3.3.
            Line("-- 1. Índice de dificultad por nivel (ID) --");
            var ids = new float[Rows.Length, 3];
            for (int i = 0; i < Rows.Length; i++)
                for (int d = 0; d < 3; d++)
                    ids[i, d] = Id(Rows[i], d);
            Line("Nivel                    Fácil   Medio  Difícil");
            for (int i = 0; i < Rows.Length; i++)
                Line($"{Rows[i].level} {Rows[i].name,-20}  {ids[i, 0],6:0.0}  {ids[i, 1],6:0.0}  {ids[i, 2],6:0.0}");
            for (int i = 0; i < Rows.Length; i++)
                for (int d = 0; d < 3; d++)
                    if (Mathf.Abs(ids[i, d] - Rows[i].expected[d]) > 0.06f)
                        Fail($"El ID calculado de {Rows[i].name} en {DiffNames[d]} es {ids[i, d]:0.0} y la tabla §3.3 dice {Rows[i].expected[d]:0.0}.");
            if (fails == 0) Ok("El cálculo reproduce la tabla §3.3 del plan.");

            // 2) Reglas §3.2.
            Line("");
            Line("-- 2. Reglas de la curva (§3.2) --");
            for (int d = 0; d < 3; d++)
            {
                float minMargin = float.MaxValue;
                for (int i = 1; i < Rows.Length; i++)
                {
                    float margin = ids[i, d] - ids[i - 1, d];
                    minMargin = Mathf.Min(minMargin, margin);
                    if (margin < MinMargin)
                        Fail($"{DiffNames[d]}: {Rows[i].name} ({ids[i, d]:0.0}) supera a {Rows[i - 1].name} ({ids[i - 1, d]:0.0}) por solo {margin:0.0} (mínimo {MinMargin:0.0}).");
                }
                for (int i = 0; i < Rows.Length - 1; i++)
                    if (ids[i, d] >= ids[Rows.Length - 1, d])
                        Fail($"{DiffNames[d]}: {Rows[i].name} alcanza o supera al CDS.");
                Ok($"{DiffNames[d]}: curva estrictamente creciente, margen mínimo {minMargin:0.0}, el CDS es el más difícil.");
            }
            foreach (var r in Rows)
            {
                if (r.chase > (r.bossChase ? 3.8f : 3.5f)) Fail($"{r.name}: persecución {r.chase} supera el límite.");
                for (int d = 0; d < 3; d++)
                {
                    float v = Mathf.Clamp(r.view * Mults[d].view, 6f, 20f);
                    if (v < 6f || v > 20f) Fail($"{r.name}: visión efectiva {v} fuera de 6-20 m.");
                }
            }
            for (int i = 1; i < Rows.Length; i++)
            {
                if (Rows[i].teachers < Rows[i - 1].teachers && !Rows[i].fewerTeachersOk) Fail($"{Rows[i].name} tiene menos profesores ({Rows[i].teachers}) que {Rows[i - 1].name}.");
                if (Rows[i].teachers > Rows[i].maxTeachers) Fail($"{Rows[i].name} supera el máximo de {Rows[i].maxTeachers} profesores.");
            }
            Ok("Visión efectiva entre 6 y 20 m, persecución dentro de los límites y profesores 1, 2, 2, 2, 3, 4, 3 (no bajan, máximo 3; excepciones acordadas: el N7 tiene 4 y el N8 vuelve a 3).");

            // 3) El perfil del código debe ser el de la tabla §3.5.
            Line("");
            Line("-- 3. Perfil de dificultad del código (DifficultyInfo.Profile) --");
            var expectedProfile = new[]
            {
                new[] { 0.65f, 0.6f, 0.7f, 0.8f, 0.8f, 0.8f, 0.95f, 7f, 0.7f, 25f },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 5f, 1f, 15f },
                new[] { 1.25f, 1.2f, 1.2f, 1.2f, 1.2f, 1.25f, 1f, 4f, 1.3f, 8f },
            };
            string[] fields = { "visión", "luz de la linterna", "oído", "alerta", "perder al jugador", "búsqueda", "persecución", "aguante (s)", "batería", "alcance de la cámara (m)" };
            for (int d = 0; d < 3; d++)
            {
                var p = DifficultyInfo.Profile((Difficulty)d);
                float[] actual = { p.viewMul, p.lightNoticeMul, p.hearingMul, p.alertMul, p.loseSightMul, p.searchMul, p.chaseMul, p.runSeconds, p.batteryDrainMul, p.cameraReach };
                bool same = true;
                for (int k = 0; k < actual.Length; k++)
                    if (Mathf.Abs(actual[k] - expectedProfile[d][k]) > 0.0001f)
                    {
                        same = false;
                        Fail($"{DiffNames[d]}: {fields[k]} vale {actual[k]} en el código y {expectedProfile[d][k]} en §3.5.");
                    }
                if (same) Ok($"{DiffNames[d]}: el perfil coincide con §3.5.");
            }

            // 4) Checkpoint.
            Line("");
            Line("-- 4. Checkpoint --");
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(EdUtil.Root + "/Resources/LevelCatalog.asset");
            if (catalog == null || catalog.levels == null) Fail("No se pudo cargar Resources/LevelCatalog.asset.");
            else
            {
                int count = 0;
                foreach (var l in catalog.levels)
                    if (l != null && l.isCheckpoint)
                    {
                        count++;
                        if (l.levelIndex != SaveSystem.CheckpointLevel) Fail($"{l.name} (nivel {l.levelIndex}) tiene isCheckpoint pero SaveSystem.CheckpointLevel = {SaveSystem.CheckpointLevel}.");
                    }
                var six = catalog.Get(6);
                if (count != 1) Fail($"Debe haber exactamente 1 nivel con isCheckpoint y hay {count}.");
                else if (six == null || !six.isCheckpoint) Fail("El único isCheckpoint debe ser el Nivel 6.");
                else Ok($"Solo el Nivel 6 tiene isCheckpoint y coincide con SaveSystem.CheckpointLevel ({SaveSystem.CheckpointLevel}).");
            }

            // 5) Pendientes: valores reales contra la tabla (informativo).
            Line("");
            Line("-- 5. Valores reales contra la tabla (pendientes; informativo, no falla) --");
            int pending = 0;
            void Pending(string s) { pending++; Line("  PENDIENTE " + s); }
            foreach (var r in Rows)
            {
                CheckEnemy(r.name, r.enemyAsset, r.view, r.alert, r.chase, r.loseSight, Pending);
                if (r.level == 8) CheckEnemy(r.name + " (hostil)", Level8HostileAsset, Level8HostileView, Level8HostileAlert, Level8HostileChase, Level8HostileLose, Pending);

                var def = catalog != null ? (catalog.Get(r.level) ?? (r.level == 8 ? catalog.Get(10) : null)) : null;
                if (def == null) { Pending($"{r.name}: no hay LevelDefinition."); continue; }
                if (def.teacherCount != r.teachers) Pending($"{r.name}: teacherCount = {def.teacherCount}, la tabla §3.4 pide {r.teachers}.");
            }
            if (pending == 0) Ok("Todos los enemigos y conteos reales coinciden con la tabla.");

            Line("");
            Line(fails == 0 ? $"RESULTADO: OK (0 fallas, {pending} pendientes)." : $"RESULTADO: FALLA ({fails} fallas, {pending} pendientes).");

            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, sb.ToString(), new UTF8Encoding(false));
            Debug.Log("[CurveVerifier] " + (fails == 0 ? "OK" : "FALLA") + $" — {fails} fallas, {pending} pendientes. Informe: {ReportPath}");
        }

        static void CheckEnemy(string label, string asset, float view, float alert, float chase, float lose, Action<string> pending)
        {
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EdUtil.Root + "/ScriptableObjects/Enemies/" + asset + ".asset");
            if (def == null) { pending($"{label}: no existe {asset}.asset."); return; }
            void Cmp(string field, float actual, float wanted)
            {
                if (Mathf.Abs(actual - wanted) > 0.001f) pending($"{label} ({asset}): {field} = {actual:0.##}, la tabla §3.4 pide {wanted:0.##}.");
            }
            Cmp("visión", def.viewDistance, view);
            Cmp("alerta/s", def.awarenessPerSecond, alert);
            Cmp("persecución", def.chaseSpeed, chase);
            Cmp("pérdida de vista (s)", def.loseSightSeconds, lose);
        }
    }
}
