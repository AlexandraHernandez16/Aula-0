using UnityEditor;
using UnityEngine;
using Aula0.AI;
using Aula0.Inventory;
using Aula0.Levels;
using Aula0.Missions;

namespace Aula0.EditorTools
{
    /// <summary>Crea los ScriptableObjects de datos del Nivel 1 y el catálogo de los 8 niveles (1-7 + CDS).</summary>
    public static class DataAssetBuilder
    {
        const string NotesFolder = EdUtil.Root + "/ScriptableObjects/Notes";
        const string ItemsFolder = EdUtil.Root + "/ScriptableObjects/Items";
        const string MissionsFolder = EdUtil.Root + "/ScriptableObjects/Missions";
        const string EnemiesFolder = EdUtil.Root + "/ScriptableObjects/Enemies";
        const string LevelsFolder = EdUtil.Root + "/ScriptableObjects/Missions";

        public class Data
        {
            public NoteDefinition silence, hours, student, cameraNote;
            public ItemDefinition camera, flashlight, sheet;
            public MissionDefinition mission;
            public EnemyDefinition teacher;
            public LevelDefinition level1;
            public LevelCatalog catalog;
        }

        public static Data Run()
        {
            var d = new Data();

            // Restos del diseño anterior (registro, ficha y gafete): ya no existen en el juego.
            foreach (var stale in new[]
            {
                NotesFolder + "/Note_Registro.asset", NotesFolder + "/Note_Ficha.asset", ItemsFolder + "/Item_Gafete.asset",
                EdUtil.Root + "/Prefabs/Interactables/Gafete.prefab"
            })
                AssetDatabase.DeleteAsset(stale);

            d.silence = Note("Note_Silencio", "silencio", "Aviso de silencio",
                "SILENCIO\n\nEsta noche la biblioteca ya no es la de siempre.\n\nNo grites.\nNo corras.\n\nLas puertas ya no llevan a donde deberían: no abras ninguna hasta tener tu hoja de no adeudo.\nLo que hay del otro lado no es amable.", true);

            d.hours = Note("Note_Horario", "horario", "Horario de la biblioteca",
                "BIBLIOTECA UTEZ · HORARIO\n\nLUN–VIE   7:00 – 21:00\nSÁB       9:00 – 14:00\nDOM      25:00 – 07:00\n\nGuarda silencio, por favor.", true);

            d.student = Note("Note_Estudiante", "estudiante1", "Nota de un estudiante",
                "Es la tercera vez que paso por el mismo pasillo.\nTodos los letreros dicen QA–QD.\n\nDejé mi chamarra en una silla.\nCuando volví, la silla estaba mirando hacia mí.\n\nSi lees esto, no te quedes quieto bajo la luz.", true);

            d.cameraNote = Note("Note_Camara", "estudiante2", "Otra nota de un estudiante",
                "Escondí mi cámara de mano donde nadie suele mirar.\n\nCuando la encendí, la pantalla mostraba cosas que a simple vista no están: papeles, herramientas… todo brillaba en verde, incluso detrás de las paredes.\n\nSi la encuentras, úsala.\nSi no, no te pierdas.", true);

            d.camera = Item("Item_Camara", "camera", "Cámara de mano",
                "Una cámara de video antigua. Al activarla (C / Y) todo se ve con filtro VHS y los objetos importantes brillan en verde.");
            d.flashlight = Item("Item_Linterna", "flashlight", "Linterna",
                "Tu linterna. Se enciende con F (X en el mando) y se agota con el uso.");
            d.sheet = Item("Item_HojaNoAdeudo", "no_adeudo", "Hoja de no adeudo",
                "La hoja donde tienes que reunir las firmas de tus profesores. Sin ella no puedes egresar.");

            d.mission = LoadOrCreate<MissionDefinition>(MissionsFolder + "/Mission_Level01.asset");
            d.mission.id = "m01_library";
            d.mission.title = "Reúne tu equipo: encuentra la cámara, la linterna y tu hoja de no adeudo.";
            d.mission.summary = "La biblioteca es el punto de encuentro. Antes de abrir cualquier puerta necesitas tu equipo.";
            d.mission.objectives = new[]
            {
                Obj("find_camera", "Encuentra la CÁMARA DE MANO. Está escondida en algún lugar de la biblioteca.",
                    "Nada la señala y cambia de lugar en cada partida. Revisa mesas, escritorios, salas, baños y rincones, y mira a distintas alturas: encima, debajo y detrás de las cosas.", "", "camera"),
                Obj("use_camera", "Activa la cámara (C, o Y en el mando).",
                    "Con la cámara activa verás todo con filtro VHS y los objetos importantes brillarán en verde.", ""),
                Obj("collect_items", "Encuentra la LINTERNA y la HOJA DE NO ADEUDO.",
                    "Con la cámara activada ambos brillan en verde, incluso detrás de paredes y estantes. Camina hasta ellos y recógelos con E (A en el mando).", ""),
            };
            EditorUtility.SetDirty(d.mission);

            d.teacher = LoadOrCreate<EnemyDefinition>(EnemiesFolder + "/Enemy_ProfesorHostil_Nivel1.asset");

            BuildLevels(d);
            AssetDatabase.SaveAssets();
            return d;
        }

        static void BuildLevels(Data d)
        {
            // El juego tiene 8 niveles (decisión 2026-12-01, PLAN_BALANCEO §1). Salas de cómputo y Auditorio se cancelaron.
            string[] names =
            {
                "Biblioteca / Centro de información", "Docencia 1", "Docencia 4", "Cafetería", "CECADEC",
                "Rectoría (checkpoint)", "Estacionamiento infinito", "CDS"
            };
            string[] scenes = { "Level_01_Library", "Level_02_Docencia1", "Level_03_Docencia4", "Level_04_Cafeteria", "Level_05_CECADEC",
                                "Level_06_Rectoria", "Level_07_Estacionamiento", "Level_08_CDS" };
            // Profesores por nivel (PLAN_BALANCEO §3.4): 0, 1, 2, 2, 2, 3, 3, 3. La cuenta final se decide en cada LevelNNBuilder.
            int[] teachers = { 0, 1, 2, 2, 2, 3, 3, 3 };

            var all = new LevelDefinition[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = $"{LevelsFolder}/Level_{i + 1:00}.asset";
                // Un nivel que ya existe NO se pisa: sus nombres, escena y ajustes los pueden haber tocado sus responsables.
                bool isNew = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path) == null;
                var level = LoadOrCreate<LevelDefinition>(path);
                level.levelIndex = i + 1;
                if (isNew || string.IsNullOrEmpty(level.sceneName))
                {
                    level.displayName = names[i];
                    level.sceneName = scenes[i];
                    level.teacherCount = teachers[i];
                    level.isCheckpoint = i == 5;
                    level.returnsToHub = i >= 1;   // todos los niveles salvo la biblioteca devuelven al jugador a la biblioteca
                }
                level.isHub = i == 0;              // la biblioteca es el hub: sus puertas llevan al siguiente nivel
                if (i == 0) level.mission = d.mission;
                EditorUtility.SetDirty(level);
                all[i] = level;
            }
            d.level1 = all[0];
            if (!all[0].hasReturnPoint)
            {
                // Al volver de otro nivel el jugador reaparece en la recepción de la biblioteca.
                all[0].hasReturnPoint = true;
                all[0].returnPoint = new Vector3(23.5f, 0f, 9.2f);
                all[0].returnYaw = 180f;
            }
            // Textos del Nivel 1: breves (solo se leen una frase y las teclas). Solo se escriben si están vacíos.
            if (string.IsNullOrEmpty(all[0].briefingIntro)) all[0].briefingIntro = "Reúne tu equipo: cámara, linterna y hoja de no adeudo. Con la cámara los verás brillar.";
            if (string.IsNullOrEmpty(all[0].completionMessage)) all[0].completionMessage = "Tienes la linterna y tu hoja de no adeudo. Las puertas de la biblioteca ya no llevan a donde deberían: detrás de cada una hay un lugar nuevo y un profesor que debe firmar tu hoja.\n\nAquí termina esta parte de la demostración.";
            EditorUtility.SetDirty(all[0]);

            d.catalog = LoadOrCreate<LevelCatalog>(EdUtil.Root + "/Resources/LevelCatalog.asset");
            d.catalog.levels = all;
            EditorUtility.SetDirty(d.catalog);
        }

        static NoteDefinition Note(string file, string id, string title, string body, bool optional)
        {
            var n = LoadOrCreate<NoteDefinition>($"{NotesFolder}/{file}.asset");
            n.id = id; n.title = title; n.body = body; n.optional = optional;
            EditorUtility.SetDirty(n);
            return n;
        }

        static ItemDefinition Item(string file, string id, string displayName, string description)
        {
            var item = LoadOrCreate<ItemDefinition>($"{ItemsFolder}/{file}.asset");
            item.id = id; item.displayName = displayName; item.description = description;
            EditorUtility.SetDirty(item);
            return item;
        }

        static ObjectiveDefinition Obj(string id, string text, string hint = "", string label = "", string completedByItemId = "") =>
            new ObjectiveDefinition { id = id, description = text, hint = hint, targetLabel = label, completedByItemId = completedByItemId };

        static T LoadOrCreate<T>(string path) where T : ScriptableObject => EdUtil.LoadOrCreate<T>(path);
    }
}
