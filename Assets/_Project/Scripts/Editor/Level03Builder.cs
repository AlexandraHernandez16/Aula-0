using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Interaction;
using Aula0.Inventory;
using Aula0.Levels;
using Aula0.Missions;
using Aula0.Player;
using Aula0.UI;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Construye la escena Level_03_Docencia4 (menú «Aula 0 > Construir Nivel 3 (Docencia 4)»).
    ///
    /// Igual que <see cref="Level02Builder"/>, NO regenera el proyecto: reutiliza el kit de la biblioteca y el kit del salón
    /// (que crea el constructor del Nivel 2, así que hay que haberlo ejecutado antes), y solo escribe lo propio del Nivel 3.
    ///
    /// Réplica del edificio Docencia 4 de la UTEZ. Fuente de verdad: las FOTOS del edificio real y el croquis del equipo
    /// (las fotos mandan sobre el croquis). Las medidas son las de Docencia 1: módulo de 7 m (salones de 7 x 7 m), pasillo de
    /// 3.2 m, muros de 3.5 m y la planta alta a 3.8 m. El edificio mide 42 x 17.2 m = 6 módulos de ancho (columnas c0..c5).
    ///  - Planta baja. Sur (z 0..7): 4 salas de cómputo (c0..c3), el vestíbulo de entrada (c4, fachada de vidrio con escalones
    ///    y barandal rojo por fuera) y la sala de internet (c5). Pasillo z 7..10.2 de punta a punta (x 0..42) con una «salida»
    ///    falsa en el extremo oeste; pasada la escalera sigue entre la sala de internet (sur) y, al norte, una fila de baños
    ///    (entrada desde el pasillo, al pie de la escalera) y detrás Soporte técnico, con cancel de vidrio hacia el pasillo.
    ///    Norte (z 10.2..17.2): sala de cómputo (c0), auditorio (c1..c2, con el breaker), baños (c3), escalera (c4, justo
    ///    enfrente de la entrada, con un ventanal de piso a techo al norte que da al bosque) y baños + Soporte (c5).
    ///  - Escalera en U en c4: un descanso abierto al pasillo (z 10.2..13.4) y dos tramos contra el muro norte (z 13.4..17.2).
    ///    Se sube por el extremo este: tramo 1 hacia el oeste, descanso, tramo 2 hacia el este, y una franja de piso arriba
    ///    (x 33.4..35) lleva al descanso de la planta alta.
    ///  - Planta alta. Sur: sala de cómputo doble (c0..c1), 3 aulas y oficinas. Pasillo con la sala de maestros al oeste y el
    ///    baño de docentes al este. Norte: dos salas de cómputo dobles, el hueco de la escalera y oficinas.
    ///  - Mobiliario según las fotos: abajo, bancas largas con monitores; arriba, islas de mesas de madera; sala de internet con
    ///    cubículos de mamparas grises; columnas de terracota entre las ventanas.
    ///
    /// Misión: apagar los 12 monitores de las salas de cómputo de arriba (4 por sala) → bajar el breaker del auditorio (abajo)
    /// → volver por la puerta de entrada, que reaparece.
    /// </summary>
    public static class Level03Builder
    {
        public const string SceneFolder = EdUtil.Root + "/Scenes/Levels/Level_03_Docencia4";
        public const string ScenePath = SceneFolder + "/Level_03_Docencia4.unity";

        const string ClassroomKitFolder = EdUtil.Root + "/Prefabs/Environment/ClassroomKit";
        const string InteractFolder = EdUtil.Root + "/Prefabs/Interactables";
        const string LibraryKitFolder = EdUtil.Root + "/Prefabs/Environment/LibraryKit";
        const string EnemyPrefabFolder = EdUtil.Root + "/Prefabs/Enemies";
        const string L03PrefabFolder = EdUtil.Root + "/Prefabs/Level03";
        const string MatFolder = EdUtil.Root + "/Art/Materials/Environment";
        const string L03MatFolder = EdUtil.Root + "/Art/Materials/Environment/Level03";
        const string DataFolder = EdUtil.Root + "/ScriptableObjects";

        const float H = KitBuilder.WallHeight;
        const float WallT = KitBuilder.WallThickness;
        const float UpperY = 3.8f;                 // cara superior del piso de la planta alta (igual que Docencia 1: el techo mide 3.5 m)
        const float ZC0 = 7f, ZC1 = 10.2f, ZN = 17.2f;   // pasillo (z 7..10.2) y fondo del edificio
        const float StairX0 = 28f, StairX1 = 35f;  // módulo de la escalera (c4)
        const float StairZ0 = 13.4f;               // los tramos van de z 13.4 a 17.2; delante queda el descanso
        const float StairTopX = 33.4f;             // los tramos llegan hasta aquí; de 33.4 a 35 hay una franja de piso arriba
        const float LaneS = 14.35f, LaneN = 16.25f, LaneW = 1.7f;  // carriles de los dos tramos
        const float SupportX = 38.5f;              // planta baja, este: baños (x 35..38.5) y detrás Soporte técnico (38.5..42)
        const float SupportDoorX = 41.0f;          // vano del cancel de vidrio de Soporte técnico

        static readonly Vector3 PlayerSpawn = new Vector3(31.5f, 0f, 2.0f);     // en el vestíbulo, recién entrado, mirando a la escalera
        static readonly Vector3 ExitDoorPos = new Vector3(31.5f, 0f, 0f);       // la puerta de entrada (reaparece al final)
        static readonly Vector3 BreakerPos = new Vector3(20.9f, 1.25f, 15.4f);  // pared este del auditorio

        const StaticEditorFlags Structure = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

        // ---------- Datos del nivel ----------
        class Kit
        {
            public GameObject wall1, wall2, wall4, pillar, doorFrame, window2, window4, fixtureFlicker, signPlate, tableRect, chair, plant, locker, lockerHide, note, computer, seat, player, teacher;
            public GameObject desk, whiteboard, extinguisher, fixtureLit, fixtureDead, doorFrameTall;
            // Propios del Nivel 3
            public GameObject monitor, breaker, teacherHarmless, ghost;
        }

        class Rm
        {
            public int floor;                 // 0 = planta baja, 1 = planta alta
            public string number, kind, board;
            public float x0, z0, x1, z1;      // rectángulo en el que se coloca el mobiliario
            public char side;                 // lado del rectángulo donde está la puerta: N, S, E o W (oeste)
            public float doorAt = float.NaN;  // posición de la puerta a lo largo de su muro (por defecto, el centro)
            public float wallAt = float.NaN;  // coordenada del muro de la puerta (por defecto, el borde del rectángulo)

            public bool AlongX => side == 'N' || side == 'S';
            public float W => AlongX ? x1 - x0 : z1 - z0;     // ancho (a lo largo del muro de la puerta)
            public float D => AlongX ? z1 - z0 : x1 - x0;     // fondo (de la pared del pizarrón a la puerta)
            public Vector3 Center => new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);

            /// <summary>u = desplazamiento lateral (hacia +x si la puerta está al norte o sur; hacia +z si está al este u oeste);
            /// d = distancia a la pared del pizarrón (el fondo, opuesta a la puerta).</summary>
            public Vector3 Local(float u, float d)
            {
                switch (side)
                {
                    case 'N': return new Vector3(Center.x + u, 0f, z0 + d);
                    case 'S': return new Vector3(Center.x + u, 0f, z1 - d);
                    case 'W': return new Vector3(x1 - d, 0f, Center.z + u);
                    default: return new Vector3(x0 + d, 0f, Center.z + u);
                }
            }

            public float FaceYaw => side == 'N' ? 180f : side == 'S' ? 0f : side == 'W' ? 90f : 270f;   // hacia el pizarrón
            public float DoorYaw => side == 'N' ? 0f : side == 'S' ? 180f : side == 'W' ? 270f : 90f;   // hacia la puerta
            public float InwardYawFromPlusU => AlongX ? 270f : 180f;                                     // mirar al interior desde la pared del lado +u
            public float YBase => floor == 1 ? UpperY : 0f;
        }

        static Rm R(int floor, string number, string kind, string board, float x0, float z0, float x1, float z1, char side, float doorAt = float.NaN, float wallAt = float.NaN)
            => new Rm { floor = floor, number = number, kind = kind, board = board, x0 = x0, z0 = z0, x1 = x1, z1 = z1, side = side, doorAt = doorAt, wallAt = wallAt };

        static readonly Rm[] Rooms =
        {
            // Planta baja, sur (puerta al pasillo, al norte)
            R(0, "CC-1",      "lab",       "SESIÓN 3\nNO GUARDES",      0, 0, 7, 7, 'N', 3.5f),
            R(0, "CC-2",      "lab",       "SIN SEÑAL",                 7, 0, 14, 7, 'N', 10.5f),
            R(0, "CC-3",      "lab",       "NO APAGUES\nLA COMPU",      14, 0, 21, 7, 'N', 17.5f),
            R(0, "CC-4",      "lab",       "RESPALDA TU\nPROYECTO",     21, 0, 28, 7, 'N', 24.5f),
            R(0, "INTERNET",  "internet",  "SIN SEÑAL",                 35, 0, 42, 7, 'N', 38.5f),
            // Planta baja, norte (puerta al pasillo, al sur)
            R(0, "CC-5",      "lab",       "FIRMAS HASTA\nLAS 25:00",   0, 10.2f, 7, 17.2f, 'S', 3.5f),
            R(0, "AUDITORIO", "aud",       "",                          7, 10.2f, 21, 17.2f, 'S', 14f),
            // Baños a los dos lados del pie de la escalera: viendo la escalera, uno a la izquierda (puerta en el muro oeste del
            // descanso) y otro a la derecha (muro este).
            R(0, "BAÑOS",     "bath",      "",                          21, 10.2f, 28, 17.2f, 'E', 11.8f),
            R(0, "BAÑOS",     "bath",      "",                          35, 10.2f, SupportX, 17.2f, 'W', 11.8f),
            R(0, "SOPORTE",   "support",   "",                          SupportX, 10.2f, 42, 17.2f, 'S', SupportDoorX),
            // Planta alta, sur
            R(1, "CC-6",      "mission",   "APAGA TODO\nAL SALIR",      0, 0, 14, 7, 'N', 10.5f),
            R(1, "412",       "normal",    "412 = 205",                 14, 0, 21, 7, 'N', 17.5f),
            R(1, "413",       "backwards", "VOLTEA",                    21, 0, 28, 7, 'N', 24.5f),
            R(1, "414",       "normal",    "¿QUIÉN ENCENDIÓ\nLOS MONITORES?", 28, 0, 35, 7, 'N', 31.5f),
            R(1, "OFICINAS",  "office",    "SOLO PERSONAL\nAUTORIZADO", 35, 0, 42, 7, 'N', 36.5f),
            // Planta alta, extremos del pasillo
            R(1, "MAESTROS",  "staff",     "JUNTA A LAS\n25:00",        0, 7, 7, 10.2f, 'E', 8.6f),
            R(1, "BAÑO",      "bath",      "",                          38, 7, 42, 10.2f, 'W', 8.6f),
            // Planta alta, norte
            R(1, "CC-7",      "mission",   "SIN SEÑAL",                 0, 10.2f, 14, 17.2f, 'S', 10.5f),
            R(1, "CC-8",      "mission",   "NO APAGUES\nLA COMPU",      14, 10.2f, 28, 17.2f, 'S', 21f),
            R(1, "OFICINAS",  "office",    "FIRMAS HASTA\nLAS 25:00",   35, 10.2f, 42, 17.2f, 'S', 36.5f),
        };

        static Kit K;
        static System.Random rng;
        static float yb; // base vertical de la planta que se está construyendo
        static readonly List<string> Report = new List<string>();
        static Transform gWalls, gFloors, gCeil, gFurn, gProps, gInter, gLights, gAudio, gSys, gEnemies, gProbes, gHide;
        static readonly List<MonitorSwitch> Monitors = new List<MonitorSwitch>();
        static readonly List<Vector3> MonitorPoints = new List<Vector3>();
        static LevelDefinition level3;
        static MissionDefinition mission3;
        static EnemyDefinition enemyHostile3;
        static NoteDefinition noteA, noteB;
        static VolumeProfile profile, vhsProfile;
        static AudioLibrary lib;
        static Volume vhsVolume;
        static int litCount, deadCount, flickerCount;
        // Apagón (mejora 2) y sustos (mejora 4)
        static readonly List<Renderer> LitPanels = new List<Renderer>();
        static readonly List<FlickerLight> Flickers = new List<FlickerLight>();
        static readonly List<Light> BlackoutLights = new List<Light>();
        static GameObject breakerGo, blackoutGhost;
        static VolumeProfile blackoutProfile;
        const string BlackoutProfilePath = EdUtil.Root + "/Settings/PostProcessing/Aula0_Blackout_L03.asset";

        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_build_l3_report.txt");

        // =====================================================================================================
        // Punto de entrada
        // =====================================================================================================
        [MenuItem("Aula 0/Construir Nivel 3 (Docencia 4)")]
        public static void Build()
        {
            if (Lightmapping.isRunning) Lightmapping.Cancel();
            Report.Clear();
            Monitors.Clear();
            MonitorPoints.Clear();
            LitPanels.Clear(); Flickers.Clear(); BlackoutLights.Clear();
            breakerGo = blackoutGhost = null;
            litCount = deadCount = flickerCount = 0;
            yb = 0f;
            try
            {
                Report.Add("== Aula 0: construcción del Nivel 3 (Docencia 4) ==");
                for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                {
                    var open = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                    if (open.isDirty && open.path != ScenePath)
                    {
                        Report.Add($"ABORTADO: la escena abierta '{open.name}' tiene cambios sin guardar. Guárdala (Ctrl+S) o descártala y vuelve a lanzar la construcción.");
                        Finish();
                        return;
                    }
                }
                if (!LoadKit()) { Finish(); return; }

                BuildMaterials();
                BuildBlackoutProfile();
                BuildLevelPrefabs();
                BuildData();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                BuildScene();
                ConfigureBuildSettings();
                StartBake();
            }
            catch (Exception e)
            {
                Report.Add("ERROR FATAL: " + e);
                Finish();
            }
        }

        static bool LoadKit()
        {
            K = new Kit();
            var missing = new List<string>();
            GameObject L(string path)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) missing.Add(path);
                return go;
            }
            K.wall1 = L(LibraryKitFolder + "/Wall_1m.prefab"); K.wall2 = L(LibraryKitFolder + "/Wall_2m.prefab"); K.wall4 = L(LibraryKitFolder + "/Wall_4m.prefab");
            K.pillar = L(LibraryKitFolder + "/Pillar_Terracotta.prefab"); K.doorFrame = L(LibraryKitFolder + "/DoorFrame_09.prefab");
            K.window2 = L(LibraryKitFolder + "/Window_2m.prefab"); K.window4 = L(LibraryKitFolder + "/Window_4m.prefab");
            K.fixtureFlicker = L(LibraryKitFolder + "/Fixture_Flicker.prefab"); K.signPlate = L(LibraryKitFolder + "/Sign_Plate.prefab");
            K.tableRect = L(LibraryKitFolder + "/Table_Rect.prefab"); K.chair = L(LibraryKitFolder + "/Chair.prefab");
            K.plant = L(LibraryKitFolder + "/Plant.prefab"); K.locker = L(LibraryKitFolder + "/Locker.prefab");
            K.computer = L(LibraryKitFolder + "/Computer.prefab"); K.seat = L(LibraryKitFolder + "/Seat_Auditorium.prefab");
            K.lockerHide = L(InteractFolder + "/Locker_Hide.prefab"); K.note = L(InteractFolder + "/Note_Paper.prefab");
            K.ghost = L(LibraryKitFolder + "/GhostPaper.prefab");
            K.player = L(EdUtil.Root + "/Prefabs/Player/Player.prefab"); K.teacher = L(EnemyPrefabFolder + "/Teacher_Hostile.prefab");
            // Profesor inofensivo compartido (lo genera Level05Builder y está versionado): no se regenera aquí.
            K.teacherHarmless = L(EnemyPrefabFolder + "/Teacher_Harmless.prefab");

            // Kit del salón: lo crea «Construir Nivel 2». Aquí solo se carga, no se regenera.
            K.desk = L(ClassroomKitFolder + "/StudentDesk.prefab"); K.doorFrameTall = L(ClassroomKitFolder + "/DoorFrame_Tall.prefab");
            K.whiteboard = L(ClassroomKitFolder + "/Whiteboard.prefab"); K.extinguisher = L(ClassroomKitFolder + "/Extinguisher_Wall.prefab");
            K.fixtureLit = L(ClassroomKitFolder + "/Fixture_Lit.prefab"); K.fixtureDead = L(ClassroomKitFolder + "/Fixture_Dead.prefab");

            foreach (var mat in new[] { "M_FloorTileBeige", "M_ExitWhite", "M_ExitGreen" })
                if (AssetDatabase.LoadAssetAtPath<Material>(MatFolder + "/" + mat + ".mat") == null) missing.Add(MatFolder + "/" + mat + ".mat");

            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_PostProcess.asset");
            vhsProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_VHS.asset");
            lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(EdUtil.Root + "/Audio/AudioLibrary.asset");
            if (profile == null) missing.Add("Aula0_PostProcess.asset");
            if (vhsProfile == null) missing.Add("Aula0_VHS.asset");
            if (lib == null) missing.Add("AudioLibrary.asset");

            if (missing.Count > 0)
            {
                Report.Add("ERROR: faltan recursos. Ejecuta antes «Aula 0 > Construir Nivel 2 (Docencia 1)» (crea el kit del salón y sus materiales). Faltan:");
                foreach (var m in missing) Report.Add("  " + m);
                return false;
            }
            return true;
        }

        // =====================================================================================================
        // Materiales y prefabs propios del Nivel 3
        // =====================================================================================================
        static Material LitMat(string name, string folder, Color color, float smoothness)
        {
            string path = folder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildMaterials()
        {
            EdUtil.EnsureFolder(L03MatFolder);
            LitMat("M_L03_BreakerBox", L03MatFolder, new Color(0.38f, 0.40f, 0.38f), 0.45f);
            LitMat("M_L03_FacadeRed", L03MatFolder, new Color(0.62f, 0.2f, 0.16f), 0.15f);   // fachada (foto)
            LitMat("M_L03_Ochre", L03MatFolder, new Color(0.78f, 0.6f, 0.33f), 0.15f);       // pilastras (foto)
            AssetDatabase.SaveAssets();
            Report.Add("Materiales del Nivel 3 listos (caja del breaker, fachada).");
        }

        /// <summary>Perfil del apagón: oscurece y desatura (la luz horneada no se puede apagar en ejecución).</summary>
        static void BuildBlackoutProfile()
        {
            blackoutProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BlackoutProfilePath);
            if (blackoutProfile == null)
            {
                blackoutProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(blackoutProfile, BlackoutProfilePath);
            }
            if (!blackoutProfile.TryGet(out ColorAdjustments color)) color = blackoutProfile.Add<ColorAdjustments>(true);
            color.active = true;
            color.postExposure.Override(-2.3f);
            color.saturation.Override(-35f);
            if (!blackoutProfile.TryGet(out Vignette vignette)) vignette = blackoutProfile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.Override(0.45f);
            vignette.smoothness.Override(0.5f);
            // Los componentes viven como sub-assets del perfil.
            foreach (var c in blackoutProfile.components)
                if (c != null && !AssetDatabase.Contains(c)) AssetDatabase.AddObjectToAsset(c, blackoutProfile);
            EditorUtility.SetDirty(blackoutProfile);
            AssetDatabase.SaveAssets();
            Report.Add("Perfil de apagón: " + BlackoutProfilePath + " (exposición −2.3, saturación −35, viñeta 0.45).");
        }

        static GameObject SavePrefab(GameObject root, string folder)
        {
            EdUtil.EnsureFolder(folder);
            string path = folder + "/" + root.name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static void BuildLevelPrefabs()
        {
            // Monitor apagable (el Computer de la biblioteca + collider + MonitorSwitch).
            var mon = new GameObject("L03_Monitor");
            var comp = (GameObject)PrefabUtility.InstantiatePrefab(K.computer, mon.transform);
            comp.transform.localPosition = Vector3.zero;
            comp.transform.localRotation = Quaternion.identity;
            var bc = mon.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.54f, 0.42f, 0.34f);
            bc.center = new Vector3(0f, 0.25f, 0.08f);
            var ms = mon.AddComponent<MonitorSwitch>();
            Renderer screen = null;
            foreach (var r in comp.GetComponentsInChildren<MeshRenderer>(true)) if (r.name == "Screen") screen = r;
            if (screen == null) Report.Add("AVISO: el prefab Computer no tiene un hijo 'Screen'; el monitor no cambiará de aspecto al apagarse.");
            EdUtil.Set(ms, "screen", screen);
            EdUtil.Set(ms, "offMaterial", MaterialFactory.Get("M_ScreenOff"));
            EdUtil.Set(ms, "prompt", "Apagar monitor");
            EdUtil.Set(ms, "singleUse", true);
            // Mejora 1: los monitores de la misión brillan con la cámara. Empieza deshabilitado; MonitorMissionPicker lo activa.
            var reveal = mon.AddComponent<CameraRevealable>();
            EdUtil.Set(reveal, "auraMaterial", MaterialFactory.Get("M_CameraAura"));
            EdUtil.Set(reveal, "auraOffset", new Vector3(0f, 0.3f, 0f));
            EdUtil.Set(reveal, "auraSize", 0.5f);
            reveal.enabled = false;
            K.monitor = SavePrefab(mon, L03PrefabFolder);

            // Breaker: caja metálica con una palanca.
            var br = new GameObject("L03_Breaker");
            var boxMat = AssetDatabase.LoadAssetAtPath<Material>(L03MatFolder + "/M_L03_BreakerBox.mat");
            var body = KitBuilder.Part(br.transform, "Body", new Vector3(0.55f, 0.8f, 0.14f), "M_MetalCream", new Vector3(0f, -0.4f, 0f));
            if (boxMat != null) body.GetComponent<MeshRenderer>().sharedMaterial = boxMat;
            var plate = KitBuilder.Part(br.transform, "Plate", new Vector3(0.4f, 0.55f, 0.02f), "M_Dark", new Vector3(0f, -0.28f, 0.075f));
            var pivot = new GameObject("Lever");
            pivot.transform.SetParent(br.transform, false);
            pivot.transform.localPosition = new Vector3(0f, -0.1f, 0.1f);
            KitBuilder.Part(pivot.transform, "Handle", new Vector3(0.05f, 0.26f, 0.05f), "M_SignRed", new Vector3(0f, 0f, 0f));
            KitBuilder.Text(br.transform, "GENERAL", 0.035f, Color.white, new Vector3(0f, 0.0f, 0.082f));
            var bbc = br.AddComponent<BoxCollider>();
            bbc.size = new Vector3(0.6f, 0.85f, 0.4f);
            bbc.center = new Vector3(0f, -0.4f, 0.14f);
            var bs = br.AddComponent<BreakerSwitch>();
            EdUtil.Set(bs, "prompt", "Bajar el breaker");
            EdUtil.Set(bs, "singleUse", true);
            EdUtil.Set(bs, "requiredObjectiveId", "shutdown_monitors");
            EdUtil.Set(bs, "completesObjectiveId", "pull_breaker");
            EdUtil.Set(bs, "lever", pivot.transform);
            K.breaker = SavePrefab(br, L03PrefabFolder);

            if (K.teacherHarmless == null || K.teacherHarmless.GetComponent<HarmlessTeacherAI>() == null)
                Report.Add("ERROR: falta Prefabs/Enemies/Teacher_Harmless.prefab con HarmlessTeacherAI (viene de develop / Level05Builder).");
            Report.Add("Prefabs del Nivel 3: L03_Monitor y L03_Breaker (el inofensivo usa el Teacher_Harmless compartido).");
        }

        // =====================================================================================================
        // Datos: notas, misión, enemigos y ajustes del Nivel 3 / Nivel 2
        // =====================================================================================================
        static void BuildData()
        {
            EdUtil.EnsureFolder(DataFolder + "/Notes"); EdUtil.EnsureFolder(DataFolder + "/Missions"); EdUtil.EnsureFolder(DataFolder + "/Enemies");

            noteA = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Docencia4_A.asset");
            noteA.id = "docencia4_a"; noteA.title = "Pegada en el pizarrón"; noteA.optional = true;
            noteA.body = "Apagué todos los monitores de las salas de arriba y las luces siguieron prendidas.\n\nEl tablero general está en el auditorio. Si lo bajas, todo se calla.\n\nNo corras por la escalera: se oye hasta abajo.";
            noteB = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Docencia4_B.asset");
            noteB.id = "docencia4_b"; noteB.title = "Aviso de la sala de profesores"; noteB.optional = true;
            noteB.body = "SE RECUERDA A LOS ALUMNOS:\n\nLos laboratorios se entregan APAGADOS.\n\nUno de los profesores de este piso no persigue a nadie. Fíjate cómo camina.";
            EditorUtility.SetDirty(noteA); EditorUtility.SetDirty(noteB);

            string hostilePath = DataFolder + "/Enemies/Enemy_ProfesorHostil_Nivel3.asset";
            bool hostileNew = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(hostilePath) == null;
            enemyHostile3 = EdUtil.LoadOrCreate<EnemyDefinition>(hostilePath);
            if (hostileNew)
            {
                enemyHostile3.patrolSpeed = 1.45f; enemyHostile3.investigateSpeed = 2.0f; enemyHostile3.chaseSpeed = 3.3f;
                enemyHostile3.viewDistance = 13f; enemyHostile3.awarenessPerSecond = 1.05f;
                EditorUtility.SetDirty(enemyHostile3);
            }

            mission3 = EdUtil.LoadOrCreate<MissionDefinition>(DataFolder + "/Missions/Mission_Level03.asset");
            mission3.id = "m03_docencia4";
            mission3.title = "Apaga el laboratorio, baja el breaker y sal.";
            mission3.summary = "Alguien dejó encendidos los monitores de las salas de cómputo de arriba. Apágalos, baja el breaker del auditorio y regresa por donde entraste.";
            mission3.objectives = new[]
            {
                new ObjectiveDefinition { id = "shutdown_monitors", description = "Apaga los 12 MONITORES de las salas de cómputo de la planta alta.",
                    hint = "La escalera está enfrente de la entrada, cruzando el pasillo. Arriba hay tres salas de cómputo con 4 monitores cada una: CC-6, CC-7 y CC-8.", targetLabel = "" },
                new ObjectiveDefinition { id = "pull_breaker", description = "Baja el BREAKER del auditorio.",
                    hint = "El auditorio está en la planta baja, al norte del pasillo. El tablero está en la pared este, junto al escenario.", targetLabel = "" },
                new ObjectiveDefinition { id = "return_library", description = "Sal por la puerta de entrada.",
                    hint = "Sigue las señales verdes de SALIDA hasta la entrada del edificio (vestíbulo, planta baja): con la corriente cortada, la puerta ya no está trabada.", targetLabel = "" },
            };
            EditorUtility.SetDirty(mission3);

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(EdUtil.Root + "/Resources/LevelCatalog.asset");
            if (catalog == null) throw new Exception("No existe Resources/LevelCatalog.asset. Ejecuta antes «Construir Nivel 1 (todo)».");

            level3 = catalog.Get(3);
            if (level3 == null) throw new Exception("El catálogo no tiene el Nivel 3.");
            level3.sceneName = "Level_03_Docencia4";
            level3.mission = mission3;
            level3.teacherCount = 3;
            level3.returnsToHub = true;
            level3.isHub = false;
            level3.briefingIntro = "Apaga los monitores de las salas de cómputo de arriba; la cámara te dice cuáles. Uno de los profesores no te hará nada: no corras a ciegas.";
            level3.completionMessage = "Todo está apagado. La biblioteca te espera: cualquier puerta te lleva al siguiente edificio.";
            EditorUtility.SetDirty(level3);

            // El Nivel 2 ya no es el final de la demostración: su mensaje se actualiza.
            var level2 = catalog.Get(2);
            if (level2 != null)
            {
                level2.completionMessage = "Tienes las dos firmas. La biblioteca te espera: ahora cualquier puerta lleva al Nivel 3, Docencia 4.";
                EditorUtility.SetDirty(level2);
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Report.Add("Datos: Nivel 3 (misión de 3 objetivos, 2 notas, enemigo hostil; el inofensivo usa el prefab compartido) y mensaje de cierre del Nivel 2.");
        }

        // =====================================================================================================
        // Escena
        // =====================================================================================================
        static Transform Group(string name) => new GameObject(name).transform;

        static GameObject Inst(GameObject prefab, Transform parent, float x, float y, float z, float yaw = 0f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = new Vector3(x, y + yb, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static GameObject Box(Transform parent, string name, Vector3 size, string material, Vector3 pos, bool collider = true, Vector2? uv = null, float yaw = 0f, bool furniture = false)
        {
            var go = KitBuilder.Part(parent, name, size, material, Vector3.zero, collider, uv);
            go.transform.position = new Vector3(pos.x, pos.y + yb, pos.z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            GameObjectUtility.SetStaticEditorFlags(go, Structure);
            if (furniture) go.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
            return go;
        }

        static void BuildScene()
        {
            rng = new System.Random(2028);
            EdUtil.EnsureFolder(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            gWalls = Group("Environment_Walls"); gFloors = Group("Environment_Floors"); gCeil = Group("Environment_Ceiling");
            gFurn = Group("Furniture"); gProps = Group("Props_Narrative"); gInter = Group("Interactables");
            gLights = Group("Lighting"); gAudio = Group("Audio"); gSys = Group("_Systems"); gEnemies = Group("Enemies");
            gProbes = Group("Probes"); gHide = Group("HideSpots");

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.09f, 0.1f, 0.085f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.03f;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.045f);
            RenderSettings.reflectionIntensity = 0.7f;

            foreach (int floor in new[] { 0, 1 })
            {
                yb = floor == 1 ? UpperY : 0f;
                BuildFloorsAndCeilings(floor);
                BuildWalls(floor);
                BuildPillars(floor);
                foreach (var r in Rooms) if (r.floor == floor) FillRoom(r);
                BuildCorridorDecor(floor);
            }
            yb = 0f;
            BuildStairs();
            BuildEntrance();
            BuildForest();
            BuildAuditorium();
            BuildScares();
            BuildExitDoor();
            BuildRandomExitDoor();
            BuildSystems();
            BuildPlayer();
            BuildAudio();
            BuildProbes();
            BuildNavMeshAndTeachers();

            Report.Add($"Luminarias: {litCount} encendidas, {deadCount} apagadas, {flickerCount} parpadeantes.");
            Report.Add($"Monitores candidatos: {Monitors.Count}; la misión elige 4 por sala al azar en cada partida.");
            Report.Add($"Apagón: {LitPanels.Count} paneles, {Flickers.Count} parpadeantes y {BlackoutLights.Count} luces de tiempo real se apagan.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Report.Add("Escena guardada: " + ScenePath);
        }

        // ---------- Suelos y techos ----------
        static void Floor(string name, float x0, float z0, float x1, float z1)
        {
            var go = Box(gFloors, name, new Vector3(x1 - x0, 0.2f, z1 - z0), "M_FloorTileBeige", new Vector3((x0 + x1) * 0.5f, -0.2f, (z0 + z1) * 0.5f), true, new Vector2(1.2f, 1.2f));
            go.AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Tile;
        }

        static void Ceiling(string name, float x0, float z0, float x1, float z1)
        {
            Box(gCeil, name, new Vector3(x1 - x0, 0.1f, z1 - z0), "M_Ceiling", new Vector3((x0 + x1) * 0.5f, H, (z0 + z1) * 0.5f), false, new Vector2(2f, 2f));
        }

        static void Fixture(float x, float z, bool alongX, float litChance, bool forceFlicker = false)
        {
            float yaw = alongX ? 0f : 90f;
            // El sorteo se hace siempre, para no cambiar la secuencia aleatoria (y así el resto del nivel) al forzar un parpadeo.
            bool randomFlicker = rng.NextDouble() < 0.05;
            if (randomFlicker || forceFlicker)
            {
                if (!randomFlicker) rng.NextDouble(); // consume el sorteo de «encendida» que se habría hecho
                var fl = Inst(K.fixtureFlicker, gLights, x, 0f, z, yaw);
                var fc = fl.GetComponent<FlickerLight>();
                if (fc != null) Flickers.Add(fc);
                flickerCount++;
                return;
            }
            bool lit = rng.NextDouble() < litChance;
            var go = Inst(lit ? K.fixtureLit : K.fixtureDead, gCeil, x, 0f, z, yaw);
            if (lit)
            {
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) if (r.name == "Panel") LitPanels.Add(r);
            }
            if (lit) litCount++;
            else
            {
                deadCount++;
                if (rng.NextDouble() < 0.35) go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() * 14.0 - 7.0));
            }
        }

        static void RoomFixtures(Rm r, float chance)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt(r.W / 3.5f)), nz = Mathf.Max(1, Mathf.RoundToInt(r.D / 3.5f));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    Fixture(r.x0 + (i + 0.5f) * r.W / nx, r.z0 + (j + 0.5f) * r.D / nz, true, chance);
        }

        struct Rc
        {
            public string n; public float x0, z0, x1, z1;
            public Rc(string n, float x0, float z0, float x1, float z1) { this.n = n; this.x0 = x0; this.z0 = z0; this.x1 = x1; this.z1 = z1; }
        }

        // Rectángulos de piso y techo de cada planta.
        static readonly Rc[] Rects0 =
        {
            new Rc("Pasillo", 0, ZC0, 35, ZC1), new Rc("Vestibulo", 28, 0, 35, ZC0),
            new Rc("CC1", 0, 0, 7, 7), new Rc("CC2", 7, 0, 14, 7), new Rc("CC3", 14, 0, 21, 7), new Rc("CC4", 21, 0, 28, 7),
            new Rc("Internet", 35, 0, 42, ZC0), new Rc("PasilloEste", 35, ZC0, 42, ZC1),
            new Rc("CC5", 0, ZC1, 7, ZN), new Rc("Auditorio", 7, ZC1, 21, ZN), new Rc("BanosO", 21, ZC1, 28, ZN),
            new Rc("Descanso", 28, ZC1, 35, StairZ0), new Rc("Escalera", 28, StairZ0, 35, ZN), new Rc("BanosE", 35, ZC1, SupportX, ZN),
            new Rc("Soporte", SupportX, ZC1, 42, ZN),
        };

        static readonly Rc[] Rects1 =
        {
            new Rc("Pasillo", 7, ZC0, 38, ZC1), new Rc("Maestros", 0, ZC0, 7, ZC1), new Rc("BanoDocentes", 38, ZC0, 42, ZC1),
            new Rc("CC6", 0, 0, 14, 7), new Rc("A412", 14, 0, 21, 7), new Rc("A413", 21, 0, 28, 7), new Rc("A414", 28, 0, 35, 7),
            new Rc("OficinasS", 35, 0, 42, 7),
            new Rc("CC7", 0, ZC1, 14, ZN), new Rc("CC8", 14, ZC1, 28, ZN), new Rc("Descanso", 28, ZC1, 35, StairZ0),
            new Rc("Franja", StairTopX, StairZ0, 35, ZN), new Rc("OficinasN", 35, ZC1, 42, ZN),
        };

        static void BuildFloorsAndCeilings(int floor)
        {
            string f = "_P" + floor;
            foreach (var c in floor == 0 ? Rects0 : Rects1)
            {
                Floor("Floor_" + c.n + f, c.x0, c.z0, c.x1, c.z1);
                if (c.n != "Escalera") Ceiling("Ceiling_" + c.n + f, c.x0, c.z0, c.x1, c.z1); // abajo no hay techo sobre la escalera
                if (c.n == "Escalera" || c.n == "Franja") continue;
                if (c.n.StartsWith("Pasillo"))
                {
                    float zc = (c.z0 + c.z1) * 0.5f;
                    // Mejora 4: arriba, dos fluorescentes del pasillo parpadean siempre.
                    for (float x = c.x0 + 2f; x <= c.x1 - 1f; x += 4f)
                        Fixture(x, zc, true, 0.8f, floor == 1 && (Mathf.Approximately(x, 13f) || Mathf.Approximately(x, 25f)));
                }
                else
                {
                    int nx = Mathf.Max(1, Mathf.RoundToInt((c.x1 - c.x0) / 3.5f)), nz = Mathf.Max(1, Mathf.RoundToInt((c.z1 - c.z0) / 3.5f));
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++)
                            Fixture(c.x0 + (i + 0.5f) * (c.x1 - c.x0) / nx, c.z0 + (j + 0.5f) * (c.z1 - c.z0) / nz, true, (c.n == "Vestibulo" || c.n == "Descanso") ? 0.95f : 0.6f,
                                floor == 1 && c.n == "Descanso" && i == 0 && j == 0); // el descanso de arriba: parpadeo fijo
                }
            }
            if (floor == 1) Ceiling("Ceiling_Escalera_P1", StairX0, StairZ0, StairTopX, ZN); // el hueco de la escalera: sin piso, con techo
        }

        // ---------- Muros ----------
        struct Op { public float at, width; public int type; }
        static Op DoorOp(float at) => new Op { at = at, width = 1.1f, type = 0 };
        static Op WinOp(float at, float width) => new Op { at = at, width = width, type = 1 };
        static Op GapOp(float at, float width) => new Op { at = at, width = width, type = 2 };

        static void WallRun(float x0, float z0, float x1, float z1, params Op[] ops)
        {
            var a = new Vector2(x0, z0);
            var b = new Vector2(x1, z1);
            float length = Vector2.Distance(a, b);
            var dir = (b - a) / length;
            float yaw = -Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            Array.Sort(ops, (p, q) => p.at.CompareTo(q.at));
            float cursor = 0f;
            foreach (var op in ops)
            {
                if (op.at > cursor + 0.001f) Solid(a, dir, yaw, cursor, op.at - cursor);
                Vector2 c = a + dir * (op.at + op.width * 0.5f);
                if (op.type == 0) Inst(K.doorFrameTall, gWalls, c.x, 0f, c.y, yaw);
                else if (op.type == 1) Inst(op.width > 3f ? K.window4 : K.window2, gWalls, c.x, 0f, c.y, yaw);
                cursor = op.at + op.width;
            }
            if (cursor < length - 0.001f) Solid(a, dir, yaw, cursor, length - cursor);
        }

        static void Solid(Vector2 a, Vector2 dir, float yaw, float start, float length)
        {
            float pos = start, remaining = length;
            while (remaining > 0.001f)
            {
                float step = remaining >= 3.999f ? 4f : remaining >= 1.999f ? 2f : remaining >= 0.999f ? 1f : remaining;
                var prefab = step > 3.5f ? K.wall4 : step > 1.5f ? K.wall2 : K.wall1;
                Vector2 c = a + dir * (pos + step * 0.5f);
                var go = Inst(prefab, gWalls, c.x, 0f, c.y, yaw);
                if (step < 0.999f) go.transform.localScale = new Vector3(step, 1f, 1f);
                pos += step;
                remaining -= step;
            }
        }

        static readonly HashSet<string> wallPosts = new HashSet<string>();

        static void Post(float x, float z)
        {
            string key = $"{x:0.00}_{z:0.00}_{yb:0}";
            if (!wallPosts.Add(key)) return;
            Box(gWalls, "Post", new Vector3(0.2f, H, 0.2f), "M_WallWhite", new Vector3(x, 0f, z), true, new Vector2(1f, 1f));
        }

        /// <summary>Tramo de muro con aberturas, más postes en sus extremos para cerrar las juntas.</summary>
        static void W(float x0, float z0, float x1, float z1, List<Op> ops = null)
        {
            WallRun(x0, z0, x1, z1, ops != null ? ops.ToArray() : new Op[0]);
            Post(x0, z0);
            Post(x1, z1);
        }

        /// <summary>Puerta centrada en <paramref name="c"/> (coordenada absoluta) en un tramo que empieza en <paramref name="start"/>.</summary>
        static Op Dc(float c, float start) => DoorOp(c - 0.55f - start);

        /// <summary>Frente de un salón en el muro del pasillo: ventana-puerta-ventana (o solo la puerta si es angosto).</summary>
        static void Front(List<Op> ops, float c, float start, bool windows)
        {
            if (windows) ops.Add(WinOp(c - 3.0f - start, 2f));
            ops.Add(Dc(c, start));
            if (windows) ops.Add(WinOp(c + 1.0f - start, 2f));
        }

        /// <summary>Ventanas de 2 m cada 3 m en un muro exterior, entre <paramref name="from"/> y <paramref name="to"/>.</summary>
        static void Wins(List<Op> ops, float from, float to, float start)
        {
            for (float p = from + 1.0f; p + 2f <= to - 0.5f; p += 3f) ops.Add(WinOp(p - start, 2f));
        }

        static void BuildWalls(int floor)
        {
            if (floor == 0) wallPosts.Clear();
            List<Op> o;
            if (floor == 0)
            {
                // ----- Muros exteriores (el tramo del vestíbulo es la fachada de vidrio: BuildEntrance) -----
                o = new List<Op>(); Wins(o, 0, 7, 0); Wins(o, 7, 14, 0); Wins(o, 14, 21, 0); Wins(o, 21, 28, 0);
                W(0, 0, 28, 0, o);
                Ventanal("Internet_Ventanal", 35f, 42f, 0f, H, 0.9f, 0.25f, new float[0]); // sala de internet: da al bosque del sur
                Post(35f, 0f); Post(42f, 0f);
                o = new List<Op>(); Wins(o, 0, 7, 0); Wins(o, 21, 28, 0);
                W(0, ZN, StairX0, ZN, o);                                        // norte (el tramo de la escalera es un muro alto)
                o = new List<Op>(); Wins(o, 35, 42, StairTopX); W(StairTopX, ZN, 42, ZN, o);
                o = new List<Op>(); Wins(o, 0, 7, 0); o.Add(Dc(8.6f, 0)); Wins(o, ZC1, ZN, 0);
                W(0, 0, 0, ZN, o);                                               // oeste, con la «salida» falsa al fondo del pasillo
                o = new List<Op>(); Wins(o, 0, ZC1, 0); Wins(o, ZC1, ZN, 0);
                W(42, 0, 42, ZN, o);                                             // este

                // ----- Pasillo, lado sur: frentes de CC-1..CC-4; el vestíbulo se abre al pasillo -----
                o = new List<Op>(); Front(o, 3.5f, 0, true); Front(o, 10.5f, 0, true); Front(o, 17.5f, 0, true); Front(o, 24.5f, 0, true);
                W(0, ZC0, StairX0, ZC0, o);
                W(StairX0, 0, StairX0, ZC0);                                     // oeste del vestíbulo
                W(35, 0, 35, ZC0);                                               // este del vestíbulo (el pasillo sigue hacia el este)
                o = new List<Op>(); Front(o, 38.5f, 35f, true); W(35, ZC0, 42, ZC0, o); // sala de internet: frente al pasillo nuevo
                // Puertas internas entre salas de cómputo (rutas de huida)
                foreach (float x in new[] { 7f, 14f, 21f }) { o = new List<Op>(); o.Add(Dc(3.5f, 0)); W(x, 0, x, ZC0, o); }

                // ----- Pasillo, lado norte: CC-5, auditorio (puerta doble) y baños; el descanso de la escalera se abre al pasillo -----
                o = new List<Op>(); Front(o, 3.5f, 0, true); o.Add(DoorOp(12.9f)); o.Add(DoorOp(14.0f));
                W(0, ZC1, StairX0, ZC1, o);
                W(7, ZC1, 7, ZN); W(21, ZC1, 21, ZN);
                o = new List<Op>(); o.Add(Dc(11.8f, ZC1)); W(StairX0, ZC1, StairX0, StairZ0, o); // baños del oeste: puerta al descanso
                // Pasillo nuevo, lado norte: fila de baños (entrada al pie de la escalera) y Soporte técnico con cancel de vidrio.
                W(35, ZC1, SupportX, ZC1);                                       // baños del este: ciego hacia el pasillo
                W(SupportX, ZC1, 42, ZC1, new List<Op> { GapOp(0.1f, 42f - SupportX - 0.2f) }); // el hueco lo llena el cancel
                o = new List<Op>(); o.Add(Dc(11.8f, ZC1)); W(35, ZC1, 35, ZN, o); // baños del este: puerta al descanso
                W(SupportX, ZC1, SupportX, ZN);                                  // baños / Soporte técnico
                // Cancel de vidrio a la entrada de la zona este (internet y Soporte técnico), atravesando el pasillo.
                GlassPartition("Cancel_ZonaEste", new Vector2(35f, ZC0 + 0.1f), new Vector2(35f, ZC1 - 0.1f), (ZC1 - ZC0) * 0.5f - 0.1f);
            }
            else
            {
                // ----- Muros exteriores -----
                o = new List<Op>(); Wins(o, 0, 14, 0); Wins(o, 14, 21, 0); Wins(o, 21, 28, 0); Wins(o, 28, 35, 0); Wins(o, 35, 42, 0);
                W(0, 0, 42, 0, o);
                o = new List<Op>(); Wins(o, 0, 14, 0); Wins(o, 14, 28, 0); W(0, ZN, StairX0, ZN, o);
                o = new List<Op>(); Wins(o, 35, 42, StairTopX); W(StairTopX, ZN, 42, ZN, o);
                o = new List<Op>(); Wins(o, 0, 7, 0); Wins(o, ZC1, ZN, 0); W(0, 0, 0, ZN, o);
                o = new List<Op>(); Wins(o, 0, 7, 0); Wins(o, ZC1, ZN, 0); W(42, 0, 42, ZN, o);

                // ----- Pasillo, lado sur: CC-6, aulas 412-414 y la puerta de las oficinas del sur -----
                o = new List<Op>(); Front(o, 10.5f, 0, true); Front(o, 17.5f, 0, true); Front(o, 24.5f, 0, true); Front(o, 31.5f, 0, true); o.Add(Dc(36.5f, 0));
                W(0, ZC0, 42, ZC0, o);
                foreach (float x in new[] { 14f, 21f, 28f }) { o = new List<Op>(); o.Add(Dc(3.5f, 0)); W(x, 0, x, ZC0, o); }
                W(35, 0, 35, ZC0);

                // ----- Extremos del pasillo: sala de maestros (oeste) y baño de docentes (este) -----
                o = new List<Op>(); o.Add(Dc(8.6f, ZC0)); W(7, ZC0, 7, ZC1, o);
                o = new List<Op>(); o.Add(Dc(8.6f, ZC0)); W(38, ZC0, 38, ZC1, o);

                // ----- Pasillo, lado norte: CC-7, CC-8; descanso abierto; puerta de las oficinas del norte -----
                o = new List<Op>(); Front(o, 10.5f, 0, true); Front(o, 21f, 0, true);
                W(0, ZC1, StairX0, ZC1, o);
                o = new List<Op>(); o.Add(Dc(36.5f, 35f)); W(35, ZC1, 42, ZC1, o);
                o = new List<Op>(); o.Add(Dc(13.7f, ZC1)); W(14, ZC1, 14, ZN, o); // puerta interna CC-7 / CC-8
                W(StairX0, ZC1, StairX0, StairZ0); W(35, ZC1, 35, ZN);
            }
        }

        static Material L03Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(L03MatFolder + "/" + name + ".mat");

        static GameObject BoxMat(Transform parent, string name, Vector3 size, Material mat, Vector3 pos, bool collider)
        {
            var go = Box(parent, name, size, "M_WallWhite", pos, collider, new Vector2(1f, 1f));
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Entrada (fachada sur del vestíbulo, x 28..35), como en la foto: vidrio de piso a 2.6 m con perfiles oscuros, puerta
        /// al centro (la que desaparece y reaparece), dintel; por fuera una franja roja, pilastras ocres, un descanso con escalones
        /// y barandal rojo. La escalera interior queda justo enfrente, cruzando el pasillo.
        /// </summary>
        static void BuildEntrance()
        {
            yb = 0f;
            var g = new GameObject("Entrada").transform;
            g.SetParent(gWalls, false);
            var red = L03Mat("M_L03_FacadeRed");
            var ochre = L03Mat("M_L03_Ochre");

            // Vidrio y perfiles (la puerta va en x 30.95..32.05)
            Box(g, "Vidrio_O", new Vector3(2.75f, 2.55f, 0.06f), "M_GlassClear", new Vector3(29.575f, 0.05f, 0f), true, new Vector2(1f, 1f));
            Box(g, "Vidrio_E", new Vector3(2.75f, 2.55f, 0.06f), "M_GlassClear", new Vector3(33.425f, 0.05f, 0f), true, new Vector2(1f, 1f));
            foreach (float x in new[] { 28.15f, 29.55f, 30.95f, 32.05f, 33.45f, 34.85f })
                Box(g, "Perfil", new Vector3(0.08f, 2.6f, 0.1f), "M_Dark", new Vector3(x, 0f, 0f), true, new Vector2(1f, 1f));
            Box(g, "Perfil_Sup", new Vector3(7f, 0.08f, 0.1f), "M_Dark", new Vector3(31.5f, 2.55f, 0f), false, new Vector2(1f, 1f));
            Box(g, "Perfil_Inf", new Vector3(7f, 0.06f, 0.1f), "M_Dark", new Vector3(31.5f, 0f, 0f), false, new Vector2(1f, 1f));
            Box(g, "Dintel", new Vector3(7f, H - 2.63f, 0.2f), "M_WallWhite", new Vector3(31.5f, 2.63f, 0f), true, new Vector2(2f, 1f));
            Post(StairX0, 0f); Post(35f, 0f);

            // Por fuera: franja roja con el letrero, pilastras ocres, descanso, escalones y barandal rojo.
            if (red != null) BoxMat(g, "Franja_Roja", new Vector3(8.4f, 0.95f, 0.12f), red, new Vector3(31.5f, 2.6f, -0.17f), false);
            if (ochre != null)
                foreach (float x in new[] { 27.6f, 35.4f }) BoxMat(g, "Pilastra", new Vector3(0.6f, H + 0.3f, 0.7f), ochre, new Vector3(x, -0.6f, -0.25f), false);
            Box(g, "Descanso_Exterior", new Vector3(7.6f, 0.15f, 2.4f), "M_FloorTileBeige", new Vector3(31.5f, -0.15f, -1.3f), false, new Vector2(3f, 1f));
            for (int i = 1; i <= 3; i++)
                Box(g, "Escalon", new Vector3(7.6f, 0.15f, 0.32f), "M_FloorTileBeige", new Vector3(31.5f, -0.15f - 0.15f * i, -2.5f - 0.32f * (i - 1) - 0.16f), false, new Vector2(3f, 1f));
            if (red != null)
            {
                foreach (float x in new[] { 27.9f, 35.1f })
                {
                    BoxMat(g, "Barandal", new Vector3(0.05f, 0.05f, 3.4f), red, new Vector3(x, 0.95f, -1.7f), false);
                    foreach (float z in new[] { -0.4f, -1.7f, -3.0f }) BoxMat(g, "Poste", new Vector3(0.05f, 1.0f, 0.05f), red, new Vector3(x, -0.05f, z), false);
                }
            }
            var go = new GameObject("Luz_Exterior");
            go.transform.SetParent(g, false);
            go.transform.position = new Vector3(31.5f, 2.9f, -1.6f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.75f, 0.8f, 0.9f); l.intensity = 1.2f; l.range = 6f;
            l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
        }

        /// <summary>Columnas de terracota por dentro del muro exterior, entre ventana y ventana (como en las fotos de las salas).</summary>
        static void ExtCols(float from, float to, float fixedCoord, bool alongX, float inward)
        {
            for (float p = from + 1.0f; p + 5f <= to - 0.5f; p += 3f)
            {
                float c = p + 2.5f;
                if (Mathf.Abs(c - (from + to) * 0.5f) < 1.9f) continue; // el centro del muro del fondo es del pizarrón
                if (alongX) Inst(K.pillar, gWalls, c, 0f, fixedCoord + inward * 0.27f);
                else Inst(K.pillar, gWalls, fixedCoord + inward * 0.27f, 0f, c);
            }
        }

        static void BuildPillars(int floor)
        {
            // Columnas de terracota del pasillo, donde se juntan dos salones con su muro (cada 7 m, como en Docencia 1).
            if (floor == 0)
            {
                foreach (float x in new[] { 7f, 14f, 21f }) Inst(K.pillar, gWalls, x, 0f, ZC0 + 0.27f);
                foreach (float x in new[] { 7f, 21f }) Inst(K.pillar, gWalls, x, 0f, ZC1 - 0.27f);
                foreach (var (a, b) in new[] { (0f, 7f), (7f, 14f), (14f, 21f), (21f, 28f) }) ExtCols(a, b, 0f, true, 1f); // 35..42: ventanal de internet
                foreach (var (a, b) in new[] { (0f, 7f), (21f, 28f), (35f, 42f) }) ExtCols(a, b, ZN, true, -1f);
                ExtCols(0f, ZC1, 42f, false, -1f);
            }
            else
            {
                foreach (float x in new[] { 14f, 21f, 28f }) Inst(K.pillar, gWalls, x, 0f, ZC0 + 0.27f);
                Inst(K.pillar, gWalls, 14f, 0f, ZC1 - 0.27f);
                foreach (var (a, b) in new[] { (0f, 14f), (14f, 21f), (21f, 28f), (28f, 35f), (35f, 42f) }) ExtCols(a, b, 0f, true, 1f);
                foreach (var (a, b) in new[] { (0f, 14f), (14f, 28f), (35f, 42f) }) ExtCols(a, b, ZN, true, -1f);
            }
        }

        // ---------- Salones ----------
        static GameObject Desk(Transform parent, Vector3 pos, float yaw, float scale = 1f)
        {
            var go = Inst(K.desk, parent, pos.x, pos.y, pos.z, yaw);
            if (!Mathf.Approximately(scale, 1f)) go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static void FillRoom(Rm r)
        {
            string tag = $"{r.number}_P{r.floor}";

            // Pizarrón en la pared del fondo (no en el auditorio ni en los baños).
            if (r.kind != "aud" && r.kind != "bath" && r.kind != "staff" && r.kind != "internet") // internet: en los muros laterales
            {
                var bp = r.Local(0f, 0.12f);
                var board = Inst(K.whiteboard, gFurn, bp.x, 0f, bp.z, r.DoorYaw);
                board.name = "Whiteboard_" + tag;
                var text = KitBuilder.Text(board.transform, r.board, 0.2f, new Color(0.04f, 0.07f, 0.22f), new Vector3(0f, 1.58f, 0.045f));
                text.alignment = TextAlignment.Center;
            }

            // Nombre del salón sobre la puerta, del lado del pasillo.
            float da = float.IsNaN(r.doorAt) ? (r.AlongX ? r.Center.x : r.Center.z) : r.doorAt;
            Vector3 pp; float py;
            switch (r.side)
            {
                case 'N': pp = new Vector3(da, 3.0f, (float.IsNaN(r.wallAt) ? r.z1 : r.wallAt) + 0.115f); py = 0f; break;
                case 'S': pp = new Vector3(da, 3.0f, (float.IsNaN(r.wallAt) ? r.z0 : r.wallAt) - 0.115f); py = 180f; break;
                case 'W': pp = new Vector3((float.IsNaN(r.wallAt) ? r.x0 : r.wallAt) - 0.115f, 3.0f, da); py = 270f; break;
                default: pp = new Vector3((float.IsNaN(r.wallAt) ? r.x1 : r.wallAt) + 0.115f, 3.0f, da); py = 90f; break;
            }
            var plate = Inst(K.signPlate, gProps, pp.x, pp.y, pp.z, py);
            plate.GetComponentInChildren<TextMesh>().text = r.number;

            switch (r.kind)
            {
                case "normal":
                case "backwards":
                {
                    int n = Mathf.Max(1, Mathf.FloorToInt((r.W - 0.7f) / 2.1f));
                    float yaw = r.kind == "backwards" ? r.DoorYaw : r.FaceYaw;
                    foreach (var d in new[] { 3.0f, 4.4f, 5.8f })
                    {
                        if (d > r.D - 1.8f) continue;
                        for (int i = 0; i < n; i++)
                            Desk(gFurn, r.Local((i - (n - 1) * 0.5f) * 2.1f, d), yaw);
                    }
                    TeacherDesk(r, 0f);
                    break;
                }
                case "lab":
                    FillBenchLab(r);
                    break;
                case "mission":
                    FillIslandLab(r);
                    break;
                case "internet":
                    FillInternet(r);
                    break;
                case "staff":
                    FillStaffRoom(r);
                    break;
                case "office":
                    TeacherDesk(r, -1.7f);
                    TeacherDesk(r, 1.7f);
                    break;
                case "bath":
                    FillBath(r);
                    break;
                case "support":
                    FillSupport(r);
                    break;
                case "aud":
                    break; // se llena en BuildAuditorium
            }

            if (r.kind == "lab" && r.number == "CC-1") PlaceNote(noteA, r.Local(0.55f, 1.2f), 20f);
        }

        /// <summary>
        /// Soporte técnico (planta baja, detrás de los baños): cancel de vidrio hacia el pasillo, con un vano de puerta
        /// (sin hoja, para que los profesores puedan pasar), un mostrador detrás del vidrio y mesas con equipo en reparación.
        /// </summary>
        static void FillSupport(Rm r)
        {
            GlassPartition("Cancel_SoporteTecnico", new Vector2(SupportX + 0.1f, ZC1), new Vector2(42f - 0.1f, ZC1), SupportDoorX - SupportX - 0.1f,
                "SOPORTE TÉCNICO", -1f);

            // Mostrador detrás del vidrio, mesas con equipo abierto y un archivero.
            // Mostrador pegado al muro de los baños (oeste), visible a través del vidrio y lejos del vano.
            Box(gFurn, "Mostrador", new Vector3(2.0f, 1.0f, 0.5f), "M_CounterTop", new Vector3(SupportX + 0.4f, 0f, ZC1 + 2.0f), true, new Vector2(1f, 1f), 90f);
            foreach (float u in new[] { -0.8f, 0.8f })
            {
                var t = r.Local(u, 1.4f);
                Inst(K.tableRect, gFurn, t.x, 0f, t.z, r.AlongX ? 0f : 90f);
                Inst(K.computer, gFurn, t.x, 0.75f, t.z, r.FaceYaw + 180f);
            }
            // Mesa por fuera de Soporte técnico: en la zona este del pasillo, contra el muro ciego de los baños (a la izquierda
            // del cancel de Soporte visto desde la entrada), con su equipo mirando al pasillo. Sin silla para no estrechar el paso.
            Inst(K.tableRect, gFurn, 37.0f, 0f, ZC1 - WallT * 0.5f - 0.42f, 0f).name = "Mesa_Soporte_Exterior";
            Inst(K.computer, gFurn, 37.0f, 0.75f, ZC1 - WallT * 0.5f - 0.3f, 180f);
            var c = r.Local(1.2f, 3.4f);
            Inst(K.chair, gFurn, c.x, 0f, c.z, r.FaceYaw + (float)(rng.NextDouble() * 40.0 - 20.0));
        }

        /// <summary>
        /// Cancel de vidrio de <paramref name="a"/> a <paramref name="b"/> (planta baja): zoclo, vidrio con perfiles oscuros, un
        /// vano de puerta sin hoja centrado a <paramref name="doorAlong"/> m de <paramref name="a"/> (cabezal a 2.6 m: pasan los
        /// profesores) y un cabezal macizo hasta el techo. <paramref name="labelSide"/>: -1 = letrero hacia el -z local del tramo
        /// (para un tramo a lo largo de +x, el sur), +1 = el lado contrario.
        /// </summary>
        static void GlassPartition(string name, Vector2 a, Vector2 b, float doorAlong, string label = null, float labelSide = -1f)
        {
            const float glassTop = 2.6f;
            var g = new GameObject(name).transform;
            g.SetParent(gWalls, false);
            float len = Vector2.Distance(a, b);
            var dir = (b - a) / len;
            float yaw = -Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Vector3 At(float along, float y) { var p = a + dir * along; return new Vector3(p.x, y, p.y); }
            var rot = Quaternion.Euler(0f, yaw, 0f);
            float d0 = doorAlong - 0.55f, d1 = doorAlong + 0.55f;
            foreach (var (s0, s1) in new[] { (0f, d0), (d1, len) })
            {
                if (s1 - s0 < 0.05f) continue;
                float w = s1 - s0, c = (s0 + s1) * 0.5f;
                Box(g, "Zoclo", new Vector3(w, 0.12f, 0.08f), "M_Dark", At(c, 0f), true, new Vector2(1f, 1f), yaw);
                Box(g, "Vidrio", new Vector3(w, glassTop - 0.12f, 0.03f), "M_GlassClear", At(c, 0.12f), true, new Vector2(1f, 1f), yaw);
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 1.1f));
                for (int i = 0; i <= n; i++)
                    Box(g, "Perfil", new Vector3(0.05f, glassTop, 0.07f), "M_Dark", At(Mathf.Clamp(s0 + w * i / n, s0 + 0.025f, s1 - 0.025f), 0f), false, new Vector2(1f, 1f), yaw);
            }
            foreach (float d in new[] { d0, d1 }) Box(g, "Jamba", new Vector3(0.06f, glassTop, 0.1f), "M_Dark", At(d, 0f), true, new Vector2(1f, 1f), yaw);
            Box(g, "Travesaño", new Vector3(len, 0.06f, 0.1f), "M_Dark", At(len * 0.5f, glassTop - 0.03f), false, new Vector2(1f, 1f), yaw);
            Box(g, "Cabezal", new Vector3(len, H - glassTop, WallT), "M_WallWhite", At(len * 0.5f, glassTop), true, new Vector2(1f, 1f), yaw);
            if (string.IsNullOrEmpty(label)) return;
            // Letrero sobre el tramo de vidrio más largo, del lado indicado.
            float lc = d0 > len - d1 ? d0 * 0.5f : (d1 + len) * 0.5f;
            var sign = Box(g, "Letrero", new Vector3(Mathf.Min(1.9f, Mathf.Max(d0, len - d1) - 0.1f), 0.24f, 0.03f), "M_Dark",
                At(lc, glassTop + 0.25f) + rot * new Vector3(0f, 0f, labelSide * (WallT * 0.5f + 0.02f)), false, null, yaw);
            var text = KitBuilder.Text(sign.transform, label, 0.055f, Color.white, new Vector3(0f, 0.12f, labelSide * 0.02f));
            text.transform.localRotation = labelSide < 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
        }

        /// <summary>Baños: mamparas perpendiculares a la pared del fondo que forman cubículos; el resto queda libre.</summary>
        static void FillBath(Rm r)
        {
            int n = Mathf.Clamp(Mathf.FloorToInt((r.W - 1.5f) / 1.0f), 1, 6);
            for (int i = 0; i <= n; i++)
            {
                float u = (i - n * 0.5f) * 1.0f;
                var p = r.Local(u, 0.8f);
                var size = r.AlongX ? new Vector3(0.05f, 1.8f, 1.6f) : new Vector3(1.6f, 1.8f, 0.05f);
                Box(gProps, "Mampara", size, "M_WallWhite", new Vector3(p.x, 0.1f, p.z), true, new Vector2(1f, 1f));
            }
        }

        static void TeacherDesk(Rm r, float u)
        {
            var p = r.Local(u, 1.2f);
            var desk = Inst(K.tableRect, gFurn, p.x, 0f, p.z, 0f);
            desk.name = $"TeacherDesk_{r.number}_P{r.floor}_{u:0}";
            var chairPos = r.Local(u, 0.55f);
            Inst(K.chair, gFurn, chairPos.x, 0f, chairPos.z, r.DoorYaw);

            // Se puede uno meter debajo del escritorio del profesor.
            var exit = r.Local(u + 1.4f, 1.2f);
            MakeHideSpot(desk, new Vector3(p.x, 0f, p.z), r.DoorYaw, exit, 0.5f, "Esconderse bajo el escritorio", 75f);
        }

        /// <summary>Mesa larga (cubierta clara y patas oscuras) a lo largo del eje lateral de la sala, centrada en (u, d).</summary>
        static void Bench(Rm r, float u, float d, float length, float depth, string top)
        {
            var c = r.Local(u, d);
            var size = r.AlongX ? new Vector3(length, 0.04f, depth) : new Vector3(depth, 0.04f, length);
            Box(gFurn, "Banca", size, top, new Vector3(c.x, 0.72f, c.z), true, new Vector2(1f, 1f), 0f, true);
            foreach (float k in new[] { -0.5f, 0.5f })
            {
                var lp = r.Local(u + k * (length - 0.2f), d);
                var legSize = r.AlongX ? new Vector3(0.05f, 0.72f, depth - 0.1f) : new Vector3(depth - 0.1f, 0.72f, 0.05f);
                Box(gFurn, "Pata", legSize, "M_Dark", new Vector3(lp.x, 0f, lp.z), true, new Vector2(1f, 1f), 0f, true);
            }
        }

        /// <summary>
        /// Sala de cómputo de la planta baja (foto): filas de bancas largas, paralelas al ventanal, con monitores mirando hacia
        /// la puerta y sillas del lado de la puerta. Se deja 1 m libre en cada extremo de la fila para pasar.
        /// </summary>
        static void FillBenchLab(Rm r)
        {
            float len = r.W - 2.0f;
            int seats = Mathf.Max(2, Mathf.FloorToInt(len / 1.2f));
            for (float d = 2.6f; d <= r.D - 1.5f + 0.01f; d += 1.9f)
            {
                Bench(r, 0f, d, len, 0.7f, "M_CounterTop");
                for (int i = 0; i < seats; i++)
                {
                    float u = (i - (seats - 1) * 0.5f) * (len / seats);
                    var pc = r.Local(u, d - 0.05f);
                    Inst(K.computer, gFurn, pc.x, 0.76f, pc.z, r.DoorYaw);
                    if (rng.NextDouble() < 0.6)
                    {
                        var cp = r.Local(u, d + 0.55f);
                        Inst(K.chair, gFurn, cp.x, 0f, cp.z, r.FaceYaw + (float)(rng.NextDouble() * 30.0 - 15.0));
                    }
                }
            }
            TeacherDesk(r, 0f);
        }

        /// <summary>
        /// Sala de cómputo de la planta alta (foto): islas de dos mesas de madera espalda con espalda y monitores a los dos lados.
        /// Una fila de islas a media sala. De los monitores, 4 por sala son los apagables de la misión (3 salas = 12).
        /// </summary>
        static void FillIslandLab(Rm r)
        {
            int islands = Mathf.Max(1, Mathf.FloorToInt((r.W - 1.0f) / 4.2f));
            float pitch = (r.W - 1.0f) / islands;
            float dMid = r.D * 0.5f + 0.4f;
            int k = 0, picked = 0;
            for (int i = 0; i < islands; i++)
            {
                float u = (i - (islands - 1) * 0.5f) * pitch;
                foreach (int side in new[] { -1, 1 })
                {
                    float d = dMid + side * 0.4f;
                    var tp = r.Local(u, d);
                    var table = Inst(K.tableRect, gFurn, tp.x, 0f, tp.z, r.AlongX ? 0f : 90f);
                    table.name = $"Isla_{r.number}_P{r.floor}_{i}_{side}";
                    // Del lado del pizarrón (side -1) la persona se sienta mirando a la puerta; del otro, mirando al pizarrón.
                    float screenYaw = side < 0 ? r.FaceYaw : r.DoorYaw;
                    float seatYaw = side < 0 ? r.DoorYaw : r.FaceYaw;
                    float seatD = d + side * 0.7f;
                    foreach (float du in new[] { -0.42f, 0.42f })
                    {
                        var p = r.Local(u + du, d + side * 0.1f);
                        // Mejora 3: todos los puestos son candidatos; MonitorMissionPicker elige 4 por sala en cada partida.
                        var go = Inst(K.monitor, gInter, p.x, 0.75f, p.z, screenYaw);
                        go.name = $"Monitor_{r.number}_{Monitors.Count + 1:00}";
                        var msw = go.GetComponent<MonitorSwitch>();
                        EdUtil.Set(msw, "roomId", r.number);
                        Monitors.Add(msw);
                        MonitorPoints.Add(new Vector3(p.x, yb, p.z) + Quaternion.Euler(0f, screenYaw, 0f) * new Vector3(0f, 0f, 0.9f));
                        picked++;
                        k++;
                        if (rng.NextDouble() < 0.75)
                        {
                            var cp = r.Local(u + du, seatD);
                            Inst(K.chair, gFurn, cp.x, 0f, cp.z, seatYaw + (float)(rng.NextDouble() * 20.0 - 10.0));
                        }
                    }
                }
            }
            if (picked < 4) Debug.LogWarning($"[Level03Builder] La sala {r.number} solo tiene {picked} monitores de la misión.");
            TeacherDesk(r, 0f);
        }

        /// <summary>
        /// Sala de internet (foto): filas de cubículos con mamparas grises (una trasera y separadores cada 1.2 m) y una computadora
        /// por cubículo; las filas son paralelas al pizarrón.
        /// </summary>
        static void FillInternet(Rm r)
        {
            float len = r.W - 2.0f;
            int seats = Mathf.Max(2, Mathf.FloorToInt(len / 1.2f));
            float cell = len / seats;
            for (float d = 2.4f; d <= r.D - 1.6f + 0.01f; d += 2.1f)
            {
                Bench(r, 0f, d, len, 0.7f, "M_CounterTop");
                var back = r.Local(0f, d - 0.37f);
                var backSize = r.AlongX ? new Vector3(len, 0.55f, 0.04f) : new Vector3(0.04f, 0.55f, len);
                Box(gFurn, "Mampara_Trasera", backSize, "M_LockerGray", new Vector3(back.x, 0.76f, back.z), true, new Vector2(1f, 1f), 0f, true);
                for (int i = 0; i <= seats; i++)
                {
                    float u = -len * 0.5f + i * cell;
                    var mp = r.Local(u, d);
                    var size = r.AlongX ? new Vector3(0.04f, 0.5f, 0.7f) : new Vector3(0.7f, 0.5f, 0.04f);
                    Box(gFurn, "Mampara", size, "M_LockerGray", new Vector3(mp.x, 0.76f, mp.z), false, new Vector2(1f, 1f), 0f, true);
                }
                for (int i = 0; i < seats; i++)
                {
                    float u = -len * 0.5f + (i + 0.5f) * cell;
                    var pc = r.Local(u, d - 0.08f);
                    Inst(K.computer, gFurn, pc.x, 0.76f, pc.z, r.DoorYaw);
                    if (rng.NextDouble() < 0.65)
                    {
                        var cp = r.Local(u, d + 0.6f);
                        Inst(K.chair, gFurn, cp.x, 0f, cp.z, r.FaceYaw + (float)(rng.NextDouble() * 24.0 - 12.0));
                    }
                }
            }
            TeacherDesk(r, 0f);
            // Pizarrones en los muros izquierdo y derecho vistos desde la puerta (oeste y este); al fondo está el ventanal.
            float zc = (r.z0 + r.z1) * 0.5f;
            foreach (var (x, yaw, msg) in new[] { (r.x0 + 0.12f, 90f, "NO HAY RED"), (r.x1 - 0.12f, 270f, r.board) })
            {
                var board = Inst(K.whiteboard, gFurn, x, 0f, zc, yaw);
                board.name = "Whiteboard_Internet";
                KitBuilder.Text(board.transform, msg, 0.2f, new Color(0.04f, 0.07f, 0.22f), new Vector3(0f, 1.58f, 0.045f)).alignment = TextAlignment.Center;
            }
        }

        static void FillStaffRoom(Rm r)
        {
            // Sala angosta (7 x 3.2 m): mesa de juntas a lo largo, sillas a los lados, un casillero al fondo (escondite).
            var c = r.Local(0f, r.D * 0.5f);
            var big = Inst(K.tableRect, gFurn, c.x, 0f, c.z, r.AlongX ? 90f : 0f);
            big.transform.localScale = new Vector3(1.8f, 1f, 1.1f);
            big.name = "Mesa_Juntas";
            foreach (float d in new[] { r.D * 0.5f - 0.9f, r.D * 0.5f + 0.9f })
                foreach (int s in new[] { -1, 1 })
                {
                    var p = r.Local(s * 0.85f, d);
                    Inst(K.chair, gFurn, p.x, 0f, p.z, s > 0 ? r.InwardYawFromPlusU : r.InwardYawFromPlusU + 180f);
                }
            var l1 = r.Local(0f, 0.43f);
            Locker(l1.x, l1.z, r.DoorYaw);
            PlaceNote(noteB, r.Local(0.2f, r.D * 0.5f), -10f, 0.78f);
        }

        static void PlaceNote(NoteDefinition note, Vector3 pos, float yaw, float height = 0.757f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.note, gInter);
            go.name = "Note_" + note.id;
            go.transform.position = new Vector3(pos.x, height + yb, pos.z);
            go.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            var rn = go.GetComponent<ReadableNote>();
            EdUtil.Set(rn, "note", note);
            EdUtil.Set(rn, "prompt", "Leer nota");
        }

        static HideSpot MakeHideSpot(GameObject host, Vector3 hidePos, float yaw, Vector3 exitPos, float cameraHeight, string prompt, float lookRange)
        {
            var hp = new GameObject("HidePoint");
            hp.transform.SetParent(host.transform, true);
            hp.transform.position = hidePos + Vector3.up * yb;
            hp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var ep = new GameObject("ExitPoint");
            ep.transform.SetParent(host.transform, true);
            ep.transform.position = exitPos + Vector3.up * yb;

            var spot = host.AddComponent<HideSpot>();
            EdUtil.Set(spot, "hidePoint", hp.transform);
            EdUtil.Set(spot, "exitPoint", ep.transform);
            EdUtil.Set(spot, "cameraHeight", cameraHeight);
            EdUtil.Set(spot, "lookRange", lookRange);
            EdUtil.Set(spot, "prompt", prompt);
            return spot;
        }

        static void Locker(float x, float z, float yaw)
        {
            var go = Inst(K.lockerHide, gHide, x, 0f, z, yaw);
            go.name = $"Locker_Hide_P{(yb > 0f ? 1 : 0)}_{x:0}_{z:0}";
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            MakeHideSpot(go, new Vector3(x, 0f, z), yaw, new Vector3(x, 0f, z) + fwd * 0.95f, 1.55f, "Esconderse", 55f);
        }

        static void BuildCorridorDecor(int floor)
        {
            if (floor == 0)
            {
                // Casilleros (escondites) contra los tramos ciegos: el muro del auditorio y las paredes del vestíbulo.
                Locker(10.0f, ZC1 - 0.43f, 180f);  Locker(18.0f, ZC1 - 0.43f, 180f);
                Locker(StairX0 + 0.43f, 5.2f, 90f); Locker(35f - 0.43f, 5.6f, -90f);
                Inst(K.extinguisher, gProps, 11.4f, 0f, ZC1 - 0.11f, 180f);
                Inst(K.plant, gFurn, 1.0f, 0f, ZC1 - 0.5f);
                // DISTORSIÓN: una silla sola, de frente, hacia la «salida» del extremo oeste del pasillo.
                var chair = Inst(K.chair, gFurn, 3.5f, 0f, 8.6f, 270f);
                chair.AddComponent<UnseenTurner>();
                var sign = Inst(K.signPlate, gProps, 20.2f, 2.7f, ZC1 - 0.115f, 180f);
                sign.GetComponentInChildren<TextMesh>().text = "PASILLO D";
            }
            else
            {
                Locker(16.8f, ZC1 - 0.43f, 180f);  Locker(26.8f, ZC1 - 0.43f, 180f);
                Inst(K.extinguisher, gProps, 8.0f, 0f, ZC1 - 0.11f, 180f);
                Inst(K.plant, gFurn, 37.5f, 0f, ZC0 + 0.5f);
                // DISTORSIÓN: dos sillas de frente a lo largo del pasillo; giran hacia ti cuando no las ves.
                foreach (float x in new[] { 17f, 25f })
                {
                    var chair = Inst(K.chair, gFurn, x, 0f, 8.6f, 270f);
                    chair.AddComponent<UnseenTurner>();
                }
            }
        }

        // ---------- Escalera ----------
        /// <summary>Un tramo de escalera (rampa con peldaños pintados) a lo largo de x, de (xa, ya) a (xb, yb_), centrado en z = zc.</summary>
        static void Flight(string name, float xa, float ya, float xb, float yb_, float zc, float width)
        {
            float run = Mathf.Abs(xb - xa), rise = yb_ - ya;
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float len = Mathf.Sqrt(run * run + rise * rise);
            float rad = angle * Mathf.Deg2Rad;
            bool toPlusX = xb > xa;
            var mid = new Vector3((xa + xb) * 0.5f, (ya + yb_) * 0.5f, zc);
            // El origen del Part está en la cara inferior: se baja 0.2 m a lo largo de la normal de la cara superior.
            var normal = toPlusX ? new Vector3(-Mathf.Sin(rad), Mathf.Cos(rad), 0f) : new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
            var ramp = KitBuilder.Part(gFloors, name, new Vector3(len, 0.2f, width), "M_FloorTileBeige", Vector3.zero, true, new Vector2(len / 1.2f, width / 1.2f));
            ramp.transform.position = mid - normal * 0.2f;
            ramp.transform.rotation = Quaternion.Euler(0f, 0f, toPlusX ? angle : -angle);
            GameObjectUtility.SetStaticEditorFlags(ramp, Structure);
            ramp.AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Tile;
            for (float t = 0.3f; t < len - 0.2f; t += 0.3f)
            {
                var strip = KitBuilder.Part(ramp.transform, "Peldano", new Vector3(0.07f, 0.012f, width), "M_Dark", new Vector3(-len * 0.5f + t, 0.2f, 0f));
                GameObjectUtility.SetStaticEditorFlags(strip, Structure);
            }
            Report.Add($"{name}: {len:0.0} m, {Mathf.Abs(angle):0.0}° (el NavMesh admite 30°).");
        }

        /// <summary>
        /// Barandal abierto de a a b (puntos sobre el piso o los peldaños, en coordenadas del mundo): postes y pasamanos rojos
        /// como el de la entrada, y un collider invisible de la altura del barandal para que nadie se caiga ni lo cruce.
        /// </summary>
        static void Railing(string name, Vector3 a, Vector3 b, float height)
        {
            if (b.x < a.x) { var t = a; a = b; b = t; } // de oeste a este: así el «arriba» del barandal queda hacia arriba
            var dir = b - a;
            float len = dir.magnitude;
            var rot = Quaternion.FromToRotation(Vector3.right, dir / len);
            var up = rot * Vector3.up;
            var mid = (a + b) * 0.5f;

            var block = KitBuilder.Part(gWalls, name + "_Collider", new Vector3(len, height, 0.1f), "M_WallWhite", Vector3.zero, true);
            block.transform.rotation = rot;
            block.transform.position = mid;
            block.GetComponent<MeshRenderer>().enabled = false;

            foreach (float h in new[] { height, height * 0.5f })
            {
                var rail = KitBuilder.Part(gProps, name + "_Pasamanos", new Vector3(len, 0.05f, 0.06f), "M_SignRed", Vector3.zero);
                rail.transform.rotation = rot;
                rail.transform.position = mid + up * h;
            }
            int posts = Mathf.Max(2, Mathf.CeilToInt(len / 1.0f) + 1);
            for (int i = 0; i < posts; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)(posts - 1));
                var post = KitBuilder.Part(gProps, name + "_Poste", new Vector3(0.05f, height, 0.05f), "M_SignRed", Vector3.zero);
                post.transform.position = p;
            }
        }

        /// <summary>
        /// Frente de la escalera (lado del descanso): una zanca maciza bajo el tramo 1 (cierra el hueco de abajo, para que nadie
        /// pase bajo los peldaños) y barandales abiertos encima, sobre el descanso intermedio y, arriba, en el borde del hueco.
        /// Así los peldaños se ven desde la entrada.
        /// </summary>
        static void StairBalustrades(float x0)
        {
            yb = 0f;
            float run = StairTopX - x0, rise = UpperY * 0.5f;
            float ang = Mathf.Atan2(rise, run);
            float len = Mathf.Sqrt(run * run + rise * rise);
            var nrm = new Vector3(Mathf.Sin(ang), Mathf.Cos(ang), 0f);   // normal de los peldaños (el tramo sube hacia -x)
            var surfMid = new Vector3((StairTopX + x0) * 0.5f, rise * 0.5f, StairZ0 + 0.05f);
            const float depth = 3.0f;
            var zanca = KitBuilder.Part(gWalls, "Escalera_Zanca", new Vector3(len, depth, 0.12f), "M_WallWhite", Vector3.zero, true, new Vector2(len / 2f, 1f));
            zanca.transform.rotation = Quaternion.Euler(0f, 0f, -ang * Mathf.Rad2Deg);
            zanca.transform.position = surfMid - nrm * depth;
            GameObjectUtility.SetStaticEditorFlags(zanca, Structure);

            float z = StairZ0 + 0.05f;
            Railing("Barandal_Tramo1", new Vector3(StairTopX, 0f, z), new Vector3(x0, rise, z), 0.95f);
            Railing("Barandal_Descanso", new Vector3(x0, rise, z), new Vector3(StairX0 + 0.1f, rise, z), 0.95f);
            Railing("Barandal_Hueco", new Vector3(StairX0 + 0.1f, UpperY, StairZ0), new Vector3(StairTopX, UpperY, StairZ0), 1.0f);
        }

        /// <summary>
        /// Escalera en U en el módulo c4 (x 28..35), justo enfrente de la entrada. Delante, el descanso (z 10.2..13.4) se abre al
        /// pasillo en las dos plantas. Los tramos van contra el muro norte: el tramo 1 (carril sur) sube hacia el oeste desde el
        /// extremo este, el descanso intermedio (y 1.9) está al oeste, y el tramo 2 (carril norte) vuelve hacia el este hasta
        /// x = 33.4, donde una franja de piso (x 33.4..35) lleva al descanso de arriba. El hueco lo cierran muros altos.
        /// </summary>
        static void BuildStairs()
        {
            yb = 0f;
            float tall = UpperY + H;

            // Muros altos (del suelo al techo de la planta alta) en el norte y el oeste del hueco. El frente (lado del descanso)
            // queda abierto, con barandales: así la escalera se ve desde la entrada.
            BuildStairWindow(tall);
            Box(gWalls, "Escalera_Muro_Oeste", new Vector3(0.2f, tall, ZN - StairZ0), "M_WallWhite", new Vector3(StairX0, 0f, (StairZ0 + ZN) * 0.5f), true, new Vector2(2f, 2f));

            float x0 = StairX0 + 1.6f; // fin del descanso intermedio (x 28.1..29.6)
            Flight("Escalera_Tramo_1", StairTopX, 0f, x0, UpperY * 0.5f, LaneS, LaneW);
            StairBalustrades(x0);
            Flight("Escalera_Tramo_2", x0, UpperY * 0.5f, StairTopX, UpperY, LaneN, LaneW);
            Box(gFloors, "Escalera_Descanso", new Vector3(x0 - StairX0 - 0.1f, UpperY * 0.5f, ZN - StairZ0 - 0.2f), "M_FloorTileBeige", new Vector3((StairX0 + 0.1f + x0) * 0.5f, 0f, (StairZ0 + ZN) * 0.5f), true, new Vector2(1f, 1f)).AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Tile;
            // Divisor entre carriles; la parte baja llega hasta x = 35 (bajo la franja) para cerrar el hueco bajo el tramo 2.
            float zDiv = (LaneS + LaneN) * 0.5f;
            // Entre carriles, barandales abiertos (no un muro): desde el pie de la escalera y desde arriba se ve el ventanal del
            // norte y el bosque a través del hueco. El collider de cada barandal impide caer del tramo 2; el hueco bajo el tramo 2
            // queda cerrado (descanso al oeste, divisor bajo al este, antepecho al norte).
            Railing("Barandal_Tramo1_Norte", new Vector3(StairTopX, 0f, zDiv - 0.06f), new Vector3(x0, UpperY * 0.5f, zDiv - 0.06f), 0.95f);
            Railing("Barandal_Tramo2_Sur", new Vector3(x0, UpperY * 0.5f, zDiv + 0.06f), new Vector3(StairTopX, UpperY, zDiv + 0.06f), 0.95f);
            Box(gWalls, "Escalera_Divisor_Bajo", new Vector3(StairX1 - StairTopX, UpperY - 0.2f, 0.2f), "M_WallWhite", new Vector3((StairTopX + StairX1) * 0.5f, 0f, zDiv), true, new Vector2(1f, 1f));

            foreach (var p in new[] { new Vector3(31f, 2.7f, LaneS), new Vector3(31f, 3.7f, LaneN), new Vector3(31f, UpperY + 2.6f, zDiv) })
            {
                var go = new GameObject("StairLight");
                go.transform.SetParent(gLights, false);
                go.transform.position = p;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(0.83f, 0.97f, 0.78f); l.intensity = 2.2f; l.range = 7f;
                l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
                BlackoutLights.Add(l);
            }
        }

        /// <summary>
        /// Ventanal de piso a techo detrás de la escalera (muro norte del hueco, las dos plantas): antepecho, vidrio con
        /// parteluces y un travesaño a la altura de la losa. Por fuera se ve el bosque (<see cref="BuildForest"/>).
        /// </summary>
        static void BuildStairWindow(float tall)
        {
            Ventanal("Escalera_Ventanal", StairX0, StairTopX, ZN, tall, 0.9f, 0.5f, new[] { UpperY * 0.5f + 1.1f, UpperY + 1.0f });
            Box(gWalls, "Losa_Canto", new Vector3(StairTopX - StairX0 - 0.6f, 0.25f, 0.1f), "M_WallWhite", new Vector3((StairX0 + StairTopX) * 0.5f, UpperY - 0.2f, ZN), false, new Vector2(1f, 1f));
        }

        /// <summary>
        /// Ventanal en un muro a lo largo de x (z fijo), del piso (yb) a <paramref name="tall"/>: antepecho, jambas, dintel,
        /// parteluces y travesaños. El vidrio solo es collider: con el material transparente el interior iluminado se reflejaba y
        /// lavaba la vista del exterior (comprobado con capturas); los marcos bastan para leerlo como ventanal.
        /// </summary>
        static void Ventanal(string name, float x0, float x1, float z, float tall, float sill, float head, float[] transoms)
        {
            var g = new GameObject(name).transform;
            g.SetParent(gWalls, false);
            const float side = 0.3f;
            float gx0 = x0 + side, gx1 = x1 - side, cx = (x0 + x1) * 0.5f, w = x1 - x0;
            Box(g, "Antepecho", new Vector3(w, sill, WallT), "M_WallWhite", new Vector3(cx, 0f, z), true, new Vector2(2f, 1f));
            Box(g, "Dintel", new Vector3(w, head, WallT), "M_WallWhite", new Vector3(cx, tall - head, z), true, new Vector2(2f, 1f));
            Box(g, "Jamba_Oeste", new Vector3(side, tall, WallT), "M_WallWhite", new Vector3(x0 + side * 0.5f, 0f, z), true, new Vector2(1f, 2f));
            Box(g, "Jamba_Este", new Vector3(side, tall, WallT), "M_WallWhite", new Vector3(x1 - side * 0.5f, 0f, z), true, new Vector2(1f, 2f));
            float gh = tall - head - sill;
            var glass = Box(g, "Vidrio", new Vector3(gx1 - gx0, gh, 0.03f), "M_GlassClear", new Vector3(cx, sill, z), true, new Vector2(1f, 1f));
            glass.GetComponent<MeshRenderer>().enabled = false;
            int n = Mathf.Max(2, Mathf.RoundToInt((gx1 - gx0) / 1.2f));
            for (int i = 1; i < n; i++)
                Box(g, "Parteluz", new Vector3(0.06f, gh, 0.08f), "M_MetalCream", new Vector3(gx0 + (gx1 - gx0) * i / n, sill, z), false, new Vector2(1f, 1f));
            foreach (float y in transoms)
                Box(g, "Travesaño", new Vector3(gx1 - gx0, 0.06f, 0.08f), "M_MetalCream", new Vector3(cx, y, z), false, new Vector2(1f, 1f));
        }

        /// <summary>
        /// Bosque detrás del edificio (al norte): terreno, pinos de troncos y conos apilados, y un telón de cielo nocturno
        /// al fondo. Se ve sobre todo por el ventanal de la escalera, pero también por las ventanas del norte. Usa su propio
        /// generador aleatorio para no alterar la distribución del resto del nivel. No aporta GI (no infla el lightmap).
        /// </summary>
        static void BuildForest()
        {
            yb = 0f;
            var g = new GameObject("Exterior_Bosque").transform;
            g.SetParent(gProps, false);
            var bark = LitMat("M_L03_Bark", L03MatFolder, new Color(0.13f, 0.1f, 0.08f), 0.1f);
            var pine = LitMat("M_L03_Pine", L03MatFolder, new Color(0.07f, 0.13f, 0.08f), 0.1f);
            // Afuera no hay luces: un brillo tenue «de luna» para que los pinos no sean manchas negras contra la niebla.
            foreach (var (m, e) in new[] { (bark, new Color(0.04f, 0.035f, 0.03f)), (pine, new Color(0.035f, 0.07f, 0.06f)) })
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", e);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // con None, la validación de URP apaga _EMISSION (el exterior no aporta GI)
                EditorUtility.SetDirty(m);
            }
            var soil = LitMat("M_L03_ForestFloor", L03MatFolder, new Color(0.06f, 0.08f, 0.05f), 0.05f);
            var cone = ConeMesh();
            var r = new System.Random(4411);

            var ground = BoxMat(g, "Terreno", new Vector3(90f, 0.1f, 40f), soil, new Vector3(21f, -0.1f, ZN + 20f), false);
            Unstatic(ground);
            Unstatic(BoxMat(g, "Terreno_Sur", new Vector3(90f, 0.1f, 40f), soil, new Vector3(21f, -0.12f, -20f), false));

            int trees = 0, north = 0;
            for (int i = 0; i < 900 && trees < 150; i++)
            {
                // Primero el bosque del norte (tras la escalera) y luego el del sur (frente al ventanal de internet y la entrada).
                bool south = north >= 85;
                float x = south ? 12f + (float)r.NextDouble() * 50f : -12f + (float)r.NextDouble() * 66f;
                // Entre 10 y 24 m del muro y no muy altos: así el cielo se ve por encima de las copas desde los ventanales.
                float dz = 10f + (float)(r.NextDouble() * r.NextDouble()) * 14f;
                float z = south ? -dz + 2f : ZN + dz; // al sur, desde 8 m: deja libre la explanada de la entrada
                float h = 4.5f + (float)r.NextDouble() * 5f;
                if (!south) north++;
                var t = new GameObject("Pino").transform;
                t.SetParent(g, false);
                t.position = new Vector3(x, 0f, z);
                t.rotation = Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f);
                var trunk = BoxMat(t, "Tronco", new Vector3(0.28f, h * 0.45f, 0.28f), bark, new Vector3(x, 0f, z), false);
                Unstatic(trunk);
                int tiers = 3;
                for (int k = 0; k < tiers; k++)
                {
                    float f = (float)k / tiers;
                    float radius = Mathf.Lerp(1.9f, 0.8f, f) * (0.8f + (float)r.NextDouble() * 0.4f);
                    float th = h * 0.42f;
                    var c = new GameObject("Copa");
                    c.transform.SetParent(t, false);
                    c.transform.position = new Vector3(x, h * (0.22f + 0.25f * k), z);
                    c.transform.localScale = new Vector3(radius, th, radius);
                    c.AddComponent<MeshFilter>().sharedMesh = cone;
                    var mr = c.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = pine;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                trees++;
            }

            // Telón de cielo nocturno y luna detrás de los árboles (se ven a través de la niebla).
            // Cielo propio del Nivel 3, más luminoso que M_NightSky: los pinos se leen como siluetas contra él a través de la niebla.
            var sky = LitMat("M_L03_NightSky", L03MatFolder, new Color(0.02f, 0.03f, 0.06f), 0f);
            sky.EnableKeyword("_EMISSION");
            sky.SetColor("_EmissionColor", new Color(0.12f, 0.2f, 0.4f) * 1.6f);
            sky.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // con None, la validación de URP apaga _EMISSION (el exterior no aporta GI)
            EditorUtility.SetDirty(sky);
            var moon = AssetDatabase.LoadAssetAtPath<Material>(EdUtil.Root + "/Art/Materials/Environment/M_Moon.mat");
            Unstatic(BoxMat(g, "Cielo", new Vector3(120f, 40f, 0.1f), sky, new Vector3(21f, -2f, ZN + 36f), false));
            if (moon != null) Unstatic(BoxMat(g, "Luna", new Vector3(1.6f, 1.6f, 0.05f), moon, new Vector3(37f, 13f, ZN + 35.8f), false));
            Unstatic(BoxMat(g, "Cielo_Sur", new Vector3(120f, 40f, 0.1f), sky, new Vector3(21f, -2f, -36f), false));
            Report.Add($"Bosque: {north} pinos al norte (tras la escalera) y {trees - north} al sur (ventanal de internet y entrada), con telón de cielo nocturno.");
        }

        /// <summary>Exterior decorativo: sin GI ni ocultación (no entra al lightmap), pero sí batching.</summary>
        static void Unstatic(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Cono unitario (radio 1, alto 1, base en y = 0) para las copas de los pinos; se guarda como asset.</summary>
        static Mesh ConeMesh()
        {
            string folder = EdUtil.Root + "/Art/Models/Level03";
            string path = folder + "/L03_Cone.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            EdUtil.EnsureFolder(folder);
            const int seg = 10;
            var v = new List<Vector3>(); var tris = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                int b = v.Count;
                v.Add(p0); v.Add(Vector3.up); v.Add(p1);         // lado (caras planas: aspecto low-poly)
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(Vector3.zero);       // base
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            }
            var m = new Mesh { name = "L03_Cone" };
            m.SetVertices(v); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ---------- Auditorio (planta baja) ----------
        static void BuildAuditorium()
        {
            yb = 0f;
            Rm aud = null;
            foreach (var r in Rooms) if (r.kind == "aud") aud = r;

            // Butacas de cara al escenario (norte): pasillo central alineado con la puerta doble. A la derecha del pasillo
            // hay una columna menos: así queda libre la franja pegada a la pared este, donde está el breaker.
            foreach (float d in new[] { 2.8f, 4.0f, 5.2f })
            {
                foreach (float u in new[] { -5.1f, -3.9f, -2.7f, -1.5f, 1.5f, 2.7f, 3.9f }) // aud.W = 14
                {
                    var p = aud.Local(u, d);
                    Inst(K.seat, gFurn, p.x, 0f, p.z, aud.FaceYaw);
                }
            }

            // Estrado del profesor: mesa con escondite debajo, junto al fondo.
            var t = aud.Local(-1.5f, 1.0f);
            var table = Inst(K.tableRect, gFurn, t.x, 0f, t.z, 0f);
            table.name = "Estrado_Mesa";
            MakeHideSpot(table, new Vector3(t.x, 0f, t.z), aud.FaceYaw, new Vector3(t.x - 1.4f, 0f, t.z), 0.5f, "Esconderse bajo el estrado", 75f);
            var screen = Box(gProps, "Pantalla_Proyector", new Vector3(4.6f, 2.4f, 0.05f), "M_Whiteboard", new Vector3(aud.Center.x - 1.5f, 0.9f, aud.z1 - 0.15f), false);
            KitBuilder.Text(screen.transform, "SIN SEÑAL", 0.25f, new Color(0.1f, 0.1f, 0.3f), new Vector3(0f, 1.2f, -0.03f)).transform.localRotation = Quaternion.identity;

            // El breaker, en la pared este junto al escenario (mira hacia el oeste).
            var breaker = Inst(K.breaker, gInter, BreakerPos.x, BreakerPos.y, BreakerPos.z, -90f);
            breaker.name = "Breaker_General";
            breakerGo = breaker;
            Inst(K.extinguisher, gProps, aud.x1 - 0.11f, 0f, aud.z0 + 2.4f, -90f);
        }

        // ---------- Señales verdes de SALIDA (aparecen al bajar el breaker) ----------
        static void GuideSign(Transform parent, Vector3 pos, float yaw, Vector3 worldDir, bool down = false)
        {
            var sign = new GameObject("GuideSign").transform;
            sign.SetParent(parent, false);
            sign.position = pos;
            sign.rotation = Quaternion.Euler(0f, yaw, 0f);

            KitBuilder.Part(sign, "Plate", new Vector3(1.15f, 0.32f, 0.03f), "M_ExitGreen", new Vector3(0f, -0.16f, 0f));
            KitBuilder.Text(sign, "SALIDA", 0.1f, Color.white, new Vector3(-0.22f, 0f, 0.02f));

            var arrow = new GameObject("Arrow").transform;
            arrow.SetParent(sign, false);
            arrow.localPosition = new Vector3(0.38f, 0f, 0.02f);
            float dot = Vector3.Dot(worldDir.normalized, sign.right);
            arrow.localRotation = Quaternion.Euler(0f, 0f, down ? -90f : (dot >= 0f ? 0f : 180f));
            KitBuilder.Part(arrow, "Shaft", new Vector3(0.34f, 0.05f, 0.02f), "M_ExitWhite", new Vector3(-0.06f, -0.025f, 0f));
            KitBuilder.Part(arrow, "HeadA", new Vector3(0.16f, 0.05f, 0.02f), "M_ExitWhite", new Vector3(0.05f, 0.026f, 0f), false, null, new Vector3(0f, 0f, -40f));
            KitBuilder.Part(arrow, "HeadB", new Vector3(0.16f, 0.05f, 0.02f), "M_ExitWhite", new Vector3(0.05f, -0.076f, 0f), false, null, new Vector3(0f, 0f, 40f));

            var glow = new GameObject("Glow");
            glow.transform.SetParent(sign, false);
            glow.transform.localPosition = new Vector3(0f, -0.1f, 0.55f);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.45f, 1f, 0.6f); l.intensity = 1.6f; l.range = 3.4f;
            l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
        }

        /// <summary>Todas las señales llevan hacia la entrada (vestíbulo, planta baja). Empiezan ocultas (las activa el <c>ObjectiveGate</c>).</summary>
        static GameObject BuildExitGuide()
        {
            var root = new GameObject("ExitGuide").transform;
            root.SetParent(gProps, false);
            Vector3 west = Vector3.left, south = Vector3.back, east = Vector3.right, north = Vector3.forward;
            const float y = 2.65f;
            const float off = 0.115f;

            // Sobre la puerta de entrada, por dentro, y en la pared oeste del vestíbulo.
            GuideSign(root, new Vector3(31.5f, 3.05f, off + 0.05f), 0f, south, true);
            GuideSign(root, new Vector3(StairX0 + off, y, 4.5f), 90f, south);
            // Planta baja, pasillo rumbo al este (al vestíbulo): muro del auditorio.
            foreach (float x in new[] { 9.0f, 19.0f }) GuideSign(root, new Vector3(x, y, ZC1 - off), 180f, east);
            // Planta alta, pasillo rumbo al este (a la escalera): muro norte.
            foreach (float x in new[] { 15.5f, 25.5f }) GuideSign(root, new Vector3(x, UpperY + y, ZC1 - off), 180f, east);
            // Planta alta, descanso: hacia la franja y la escalera, que baja.
            GuideSign(root, new Vector3(35f - off, UpperY + y, 11.8f), -90f, north);
            GuideSign(root, new Vector3(StairX0 + off, UpperY + y, 11.8f), 90f, north);

            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // ---------- Sustos (mejora 4) ----------
        /// <summary>
        /// Hojas que cambian de sitio cuando no las miras (pasillo alto), sillas que giran en las salas de islas y una hoja
        /// en el pasillo bajo que solo aparece con el apagón, camino a la salida.
        /// </summary>
        static void BuildScares()
        {
            yb = 0f;
            int movers = 0, turners = 0;

            // Pasillo alto: tramos ciegos del muro norte (x 14.5-16.2 y 24.5-26.2, medidos con rayos). La cara del muro está
            // a 0.1 m del eje; la hoja va 1.5 cm por delante. El quad mira al sur con yaw 0.
            var upper = new GameObject("GhostSpots_PasilloAlto").transform;
            upper.SetParent(gProps, false);
            foreach (var x in new[] { 14.9f, 15.9f, 24.9f, 25.9f })
                Spot(upper, new Vector3(x, UpperY + 1.5f, ZC1 - 0.115f), 0f);
            foreach (int i in new[] { 0, 2 })
            {
                var t = upper.GetChild(i);
                Mover(t.position, t.rotation, upper, new Vector2(25f, 60f));
                movers++;
            }

            // Pasillo bajo: tramos ciegos del muro norte, camino a la salida. Solo existe tras el apagón (ObjectiveGate).
            var lower = new GameObject("GhostSpots_PasilloBajo").transform;
            lower.SetParent(gProps, false);
            foreach (var x in new[] { 8.6f, 12.0f, 19.4f, 22.4f }) // el extintor está en x 11.4
                Spot(lower, new Vector3(x, 1.5f, ZC1 - 0.115f), 0f);
            var first = lower.GetChild(1);
            blackoutGhost = Mover(first.position, first.rotation, lower, new Vector2(6f, 15f));
            blackoutGhost.name = "GhostPaper_Apagon";
            blackoutGhost.SetActive(false);
            movers++;

            // Sillas de las salas de islas que giran hacia ti cuando no las ves (2 por sala).
            foreach (var r in Rooms)
            {
                if (r.kind != "mission") continue;
                int n = 0;
                foreach (Transform t in gFurn)
                {
                    if (n >= 2) break;
                    if (t.name != K.chair.name || t.GetComponent<UnseenTurner>() != null) continue;
                    var p = t.position;
                    if (p.y < UpperY - 0.1f || p.x < r.x0 || p.x > r.x1 || p.z < r.z0 || p.z > r.z1) continue;
                    ClearStatic(t.gameObject);
                    t.gameObject.AddComponent<UnseenTurner>();
                    n++; turners++;
                }
            }
            Report.Add($"Sustos: {movers} hojas que se mueven (1 solo con el apagón), {turners} sillas que giran en las salas de islas, {flickerCount} fluorescentes parpadeantes.");
        }

        static void Spot(Transform parent, Vector3 pos, float yaw)
        {
            var t = new GameObject("Spot").transform;
            t.SetParent(parent, false);
            t.position = pos;
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        static GameObject Mover(Vector3 pos, Quaternion rot, Transform spots, Vector2 interval)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(K.ghost, gProps);
            g.transform.SetPositionAndRotation(pos, rot);
            ClearStatic(g);
            var mover = g.AddComponent<UnseenMover>();
            EdUtil.Set(mover, "positions", spots);
            EdUtil.Set(mover, "intervalSeconds", new Vector2(interval.x, interval.y));
            return g;
        }

        /// <summary>Un objeto que se mueve en ejecución no puede ser estático (static batching).</summary>
        static void ClearStatic(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        // ---------- Puerta de salida (visible desde el inicio; se abre al bajar el breaker) ----------
        static void BuildExitDoor()
        {
            yb = 0f;
            var group = new GameObject("ExitToLibrary").transform;
            group.SetParent(gInter, false);

            var door = new GameObject("ExitDoor");
            door.transform.SetParent(group, false);
            door.transform.position = ExitDoorPos;
            Inst(K.doorFrame, door.transform, ExitDoorPos.x, 0f, ExitDoorPos.z, 0f);
            var leaf = KitBuilder.Part(door.transform, "Leaf", new Vector3(0.9f, 2.05f, 0.04f), "M_DoorWood", Vector3.zero, true);
            leaf.transform.position = ExitDoorPos;
            var exit = leaf.AddComponent<LevelExitDoor>();
            EdUtil.Set(exit, "prompt", "Volver a la biblioteca");
            EdUtil.Set(exit, "completesObjectiveId", "return_library");
            // Mejora 5: la puerta se ve desde el principio, pero está trabada hasta bajar el breaker.
            EdUtil.Set(exit, "requiredObjectiveId", "pull_breaker");
            EdUtil.Set(exit, "lockedPrompt", "Puerta de entrada (trabada)");
            EdUtil.Set(exit, "lockedToast", "No abre. Algo la mantiene trabada mientras haya corriente.");
            var sign = Box(door.transform, "Sign_Biblioteca", new Vector3(0.9f, 0.22f, 0.03f), "M_ExitGreen", new Vector3(ExitDoorPos.x, 2.2f, 0.115f), false);
            KitBuilder.Text(sign.transform, "BIBLIOTECA", 0.075f, Color.white, new Vector3(0f, 0.11f, 0.02f)).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var glow = new GameObject("ExitGlow");
            glow.transform.SetParent(door.transform, false);
            glow.transform.position = new Vector3(ExitDoorPos.x, 2.0f, 0.9f);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.5f, 1f, 0.7f); l.intensity = 2.2f; l.range = 4f; l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            glow.SetActive(false); // la luz verde se enciende al bajar el breaker

            var guide = BuildExitGuide();

            var gate = new GameObject("ExitGate");
            gate.transform.SetParent(gSys, false);
            var og = gate.AddComponent<ObjectiveGate>();
            EdUtil.Set(og, "objectiveId", "pull_breaker");
            var act = new List<UnityEngine.Object> { glow, guide }; // la luz de la puerta primero: de ahí sale el sonido
            if (blackoutGhost != null) act.Add(blackoutGhost);
            EdUtil.SetObjects(og, "activate", act.ToArray());
            EdUtil.SetObjects(og, "deactivate", new UnityEngine.Object[0]);
            EdUtil.Set(og, "toast", "Se fue la luz. La puerta de entrada ya no está trabada: sigue las señales verdes.");

            var slam = new GameObject("DoorSlamOnStart");
            slam.transform.SetParent(gSys, false);
            slam.transform.position = ExitDoorPos + Vector3.up;
            slam.AddComponent<DoorSlamOnStart>();
        }

        // ---------- Salida falsa del extremo oeste del pasillo (te manda a un salón al azar) ----------
        static void BuildRandomExitDoor()
        {
            yb = 0f;
            var group = new GameObject("SalidaOeste_SalonAlAzar").transform;
            group.SetParent(gInter, false);
            var pos = new Vector3(0f, 0f, 8.6f);

            var leaf = KitBuilder.Part(group, "Leaf", new Vector3(0.9f, 2.05f, 0.04f), "M_DoorWood", Vector3.zero, true);
            leaf.transform.position = pos;
            leaf.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var door = leaf.AddComponent<RandomRoomDoor>();
            EdUtil.Set(door, "prompt", "Salir");

            var sign = Box(group, "Sign_Salida", new Vector3(0.9f, 0.22f, 0.03f), "M_ExitGreen", new Vector3(0.115f, 2.2f, 8.6f), false);
            sign.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            KitBuilder.Text(sign.transform, "SALIDA", 0.09f, Color.white, new Vector3(0f, 0.11f, 0.02f));
            var glow = new GameObject("ExitGlow");
            glow.transform.SetParent(group, false);
            glow.transform.position = new Vector3(0.9f, 2.0f, 8.6f);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.5f, 1f, 0.7f); l.intensity = 1.6f; l.range = 3.6f; l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;

            // Un destino por salón (a 1.7 m de la puerta, de cara al interior), en las dos plantas.
            var dests = new List<UnityEngine.Object>();
            foreach (var r in Rooms)
            {
                if (r.kind == "bath") continue;
                var p = r.Local(0f, r.D - 1.7f);
                var go = new GameObject($"Destino_{r.number}_P{r.floor}");
                go.transform.SetParent(group, false);
                go.transform.position = new Vector3(p.x, r.YBase + 0.05f, p.z);
                go.transform.rotation = Quaternion.Euler(0f, r.FaceYaw, 0f);
                dests.Add(go.transform);
            }
            EdUtil.SetObjects(door, "destinations", dests.ToArray());
        }

        // ---------- Sistemas, jugador, audio y sondas ----------
        static void BuildSystems()
        {
            var sys = gSys.gameObject;
            var audio = sys.AddComponent<AudioService>();
            EdUtil.Set(audio, "library", lib);
            sys.AddComponent<MissionManager>();
            var lm = sys.AddComponent<LevelManager>();
            EdUtil.Set(lm, "level", level3);
            EdUtil.Set(lm, "completeWhenMissionEnds", false);

            var monObjs = new UnityEngine.Object[Monitors.Count];
            for (int i = 0; i < Monitors.Count; i++) monObjs[i] = Monitors[i];
            var picker = sys.AddComponent<MonitorMissionPicker>();
            EdUtil.SetObjects(picker, "candidates", monObjs);
            EdUtil.Set(picker, "perRoom", 4);
            var goal = sys.AddComponent<InteractableCountGoal>();
            EdUtil.Set(goal, "objectiveId", "shutdown_monitors");
            EdUtil.Set(goal, "picker", picker);

            // Mejora 2: apagón al bajar el breaker.
            var bo = new GameObject("Blackout_Volume");
            bo.transform.SetParent(gSys, false);
            var bv = bo.AddComponent<Volume>();
            bv.isGlobal = true;
            bv.priority = 5f;
            bv.weight = 0f;
            bv.sharedProfile = blackoutProfile;
            var blackout = bo.AddComponent<BlackoutController>();
            EdUtil.Set(blackout, "objectiveId", "pull_breaker");
            EdUtil.Set(blackout, "volume", bv);
            EdUtil.SetObjects(blackout, "panels", LitPanels.ConvertAll(r => (UnityEngine.Object)r).ToArray());
            EdUtil.Set(blackout, "offPanelMaterial", MaterialFactory.Get("M_PlafonDead"));
            EdUtil.SetObjects(blackout, "flickers", Flickers.ConvertAll(f => (UnityEngine.Object)f).ToArray());
            EdUtil.SetObjects(blackout, "lights", BlackoutLights.ConvertAll(l => (UnityEngine.Object)l).ToArray());
            EdUtil.SetObjects(blackout, "monitors", monObjs);
            EdUtil.Set(blackout, "noiseSource", breakerGo != null ? breakerGo.transform : null);
            if (breakerGo == null) Report.Add("AVISO: no hay breaker; el chispazo saldrá del Volume del apagón.");

            sys.AddComponent<GameUI>();
            sys.AddComponent<AmbientCreaks>();
            sys.AddComponent<SignTextBinder>();

            var vol = new GameObject("GlobalVolume_PostFx");
            vol.transform.SetParent(gSys, false);
            var v = vol.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 1f;
            v.sharedProfile = profile;
            var pfx = vol.AddComponent<PostFxController>();
            EdUtil.Set(pfx, "volume", v);

            var vhs = new GameObject("VHS_Volume");
            vhs.transform.SetParent(gSys, false);
            vhsVolume = vhs.AddComponent<Volume>();
            vhsVolume.isGlobal = true;
            vhsVolume.priority = 10f;
            vhsVolume.weight = 0f;
            vhsVolume.sharedProfile = vhsProfile;
        }

        static void BuildPlayer()
        {
            var player = (GameObject)PrefabUtility.InstantiatePrefab(K.player);
            player.name = "Player";
            player.transform.position = PlayerSpawn;
            player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            EdUtil.Set(player.GetComponent<HandCamera>(), "vhsVolume", vhsVolume);
        }

        static void Emitter(string name, AudioClip clip, Vector3 pos, float volume, float min, float max, float blend)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gAudio, false);
            go.transform.position = pos;
            go.AddComponent<AmbientEmitter>().Configure(clip, volume, min, max, blend);
        }

        static void Reverb(string name, Vector3 pos, float min, float max, AudioReverbPreset preset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gAudio, false);
            go.transform.position = pos;
            var z = go.AddComponent<AudioReverbZone>();
            z.minDistance = min; z.maxDistance = max; z.reverbPreset = preset;
        }

        static void BuildAudio()
        {
            Emitter("RoomTone_P0", lib.roomTone, new Vector3(21f, 1.6f, 8.6f), 0.22f, 1f, 60f, 0f);
            Emitter("RoomTone_P1", lib.roomTone, new Vector3(21f, UpperY + 1.6f, 8.6f), 0.22f, 1f, 60f, 0f);
            int i = 0;
            foreach (var x in new[] { 6f, 18f, 30f })
                foreach (var y in new[] { 3.3f, UpperY + 3.3f })
                    Emitter("FluorescentHum_" + i++, lib.fluorescentHum, new Vector3(x, y, 8.6f), 0.32f, 2f, 10f, 1f);
            // El zumbido eléctrico viene de las salas de cómputo de la misión (arriba) y de la sala de internet (abajo).
            i = 0;
            foreach (var p in new[] { new Vector3(7f, UpperY + 2.4f, 3.5f), new Vector3(7f, UpperY + 2.4f, 13.7f), new Vector3(21f, UpperY + 2.4f, 13.7f), new Vector3(38.5f, 2.4f, 5f) })
                Emitter("ElectricNoise_" + i++, lib.electricNoise, p, 0.3f, 2f, 9f, 1f);

            Reverb("Reverb_PasilloP0", new Vector3(17.5f, 1.7f, 8.6f), 14f, 24f, AudioReverbPreset.Hallway);
            Reverb("Reverb_PasilloP1", new Vector3(21f, UpperY + 1.7f, 8.6f), 14f, 24f, AudioReverbPreset.Hallway);
            Reverb("Reverb_Auditorio", new Vector3(14f, 1.7f, 13.7f), 5f, 10f, AudioReverbPreset.Auditorium);
            Reverb("Reverb_Escalera", new Vector3(31.5f, 3.5f, 15.3f), 4f, 8f, AudioReverbPreset.StoneCorridor);
        }

        static void BuildProbes()
        {
            var lp = new GameObject("LightProbes");
            lp.transform.SetParent(gProbes, false);
            var group = lp.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            for (float x = 0.5f; x <= 41.5f; x += 3f)
                for (float z = 0.5f; z <= 16.7f; z += 3f)
                    foreach (float y in new[] { 0.9f, 1.9f, UpperY + 0.9f, UpperY + 1.9f }) pts.Add(new Vector3(x, y, z));
            group.probePositions = pts.ToArray();

            foreach (var (name, c, size) in new[]
            {
                ("ReflectionProbe_Baja", new Vector3(21f, 1.75f, 8.6f), new Vector3(44f, 3.5f, 19f)),
                ("ReflectionProbe_Alta", new Vector3(21f, UpperY + 1.75f, 8.6f), new Vector3(44f, 3.5f, 19f)),
            })
            {
                var go = new GameObject(name);
                go.transform.SetParent(gProbes, false);
                go.transform.position = c;
                var rp = go.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Baked;
                rp.size = size;
                rp.resolution = 128;
                rp.boxProjection = true;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ReflectionProbeStatic);
            }
            Report.Add($"Light Probes: {pts.Count}. Reflection Probes: 2 (horneadas).");
        }

        // ---------- NavMesh y profesores ----------
        static PatrolRoute MakeRoute(string name, params Vector3[] points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gEnemies, false);
            var route = go.AddComponent<PatrolRoute>();
            int i = 0;
            foreach (var p in points)
            {
                var wp = new GameObject("WP_" + i++);
                wp.transform.SetParent(go.transform, false);
                wp.transform.position = p;
            }
            return route;
        }

        static Vector3 P0(float x, float z) => new Vector3(x, 0f, z);
        static Vector3 P1(float x, float z) => new Vector3(x, UpperY, z);
        /// <summary>Punto sobre el tramo 1 de la escalera (sube hacia el oeste): la altura sigue la pendiente.</summary>
        static Vector3 S1(float x) => new Vector3(x, Mathf.Clamp01((StairTopX - x) / (StairTopX - StairX0 - 1.6f)) * UpperY * 0.5f, LaneS);
        /// <summary>Punto sobre el tramo 2 (sube hacia el este).</summary>
        static Vector3 S2(float x) => new Vector3(x, UpperY * 0.5f + Mathf.Clamp01((x - StairX0 - 1.6f) / (StairTopX - StairX0 - 1.6f)) * UpperY * 0.5f, LaneN);

        /// <summary>Ida y vuelta: el profesor recorre los puntos y regresa por los mismos.</summary>
        static Vector3[] OutAndBack(params Vector3[] p)
        {
            var list = new List<Vector3>(p);
            for (int i = p.Length - 2; i >= 1; i--) list.Add(p[i]);
            return list.ToArray();
        }

        static void BuildNavMeshAndTeachers()
        {
            var center = new Vector3(21f, UpperY * 0.5f + 1.8f, 8.6f);
            var size = new Vector3(50f, 12f, 22f);
            var data = LevelNavMesh.Build(new Bounds(center, size));
            string path = SceneFolder + "/Level_03_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);

            var holder = new GameObject("NavMesh");
            holder.transform.SetParent(gSys, false);
            var lnm = holder.AddComponent<LevelNavMesh>();
            EdUtil.Set(lnm, "data", data);
            EdUtil.Set(lnm, "boundsCenter", center);
            EdUtil.Set(lnm, "boundsSize", size);

            // Hostil A: planta baja (pasillo, salas de cómputo, vestíbulo, internet, descanso, baños, auditorio).
            var routeA = MakeRoute("Route_Baja", OutAndBack(
                P0(1.5f, 8.6f), P0(3.5f, 4.2f), P0(10.5f, 4.2f), P0(17.5f, 4.2f), P0(24.5f, 4.2f), P0(31.5f, 3.5f), P0(38.5f, 8.6f), P0(39.5f, 4.0f),
                P0(40.2f, 14.0f), P0(36.8f, 14.8f), P0(31.5f, 11.8f), P0(24.5f, 13.7f), P0(14f, 13.0f), P0(3.5f, 11.2f)));
            // Hostil B: planta alta (maestros, salas de cómputo, aulas, oficinas, baño de docentes, descanso).
            var routeB = MakeRoute("Route_Alta", OutAndBack(
                P1(9.5f, 8.6f), P1(4f, 8.6f), P1(10.5f, 4.6f), P1(17.5f, 4.5f), P1(24.5f, 4.5f), P1(31.5f, 4.5f), P1(36.5f, 8.6f),
                P1(38.5f, 4f), P1(38.5f, 14f), P1(40f, 8.6f), P1(31.5f, 11.8f), P1(19f, 11.3f), P1(9f, 11.3f)));
            // Inofensivo: sube y baja la escalera (así no se sabe en qué planta está).
            float landX = StairX0 + 0.85f;
            var routeC = MakeRoute("Route_Escalera", OutAndBack(
                P0(20f, 8.6f), P0(31.5f, 11.8f), P0(34.2f, 12.6f), S1(33.0f), S1(31.0f), S1(29.9f), new Vector3(landX, UpperY * 0.5f, (LaneS + LaneN) * 0.5f),
                S2(30.0f), S2(32.0f), S2(33.2f), P1(34.2f, 16.2f), P1(34.2f, 12.0f), P1(20f, 8.6f)));

            SpawnHostile("Profesor_Hostil_1", routeA.GetPoint(4), routeA);
            SpawnHostile("Profesor_Hostil_2", routeB.GetPoint(0), routeB);
            SpawnHarmless("Profesor_Inofensivo_1", routeC.GetPoint(0), routeC);

            ValidateNavMesh(data, new[] { routeA, routeB, routeC });
        }

        static void SpawnHostile(string name, Vector3 pos, PatrolRoute route)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.teacher, gEnemies);
            go.name = name;
            go.transform.position = pos;
            var ai = go.GetComponent<TeacherAI>();
            EdUtil.Set(ai, "definition", enemyHostile3);
            EdUtil.Set(ai, "route", route);
        }

        static void SpawnHarmless(string name, Vector3 pos, PatrolRoute route)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.teacherHarmless, gEnemies);
            go.name = name;
            go.transform.position = pos;
            var ai = go.GetComponent<HarmlessTeacherAI>();
            if (ai == null) { Report.Add("ERROR: " + name + " no tiene HarmlessTeacherAI."); return; }
            EdUtil.Set(ai, "route", route);
            // Ajustes propios del Nivel 3 sobre la instancia (el prefab compartido no se toca):
            // más lento y con pausas largas en la escalera, para que se distinga del hostil por el ritmo.
            EdUtil.Set(ai, "walkSpeed", 1.0f);
            EdUtil.Set(ai, "routinePauseSeconds", new Vector2(3f, 6f));
            // RF-26: el prefab compartido no guarda los parámetros de TeacherVisual (quedan los del hostil, con tics).
            // Se ajustan en la instancia para que se distinga por un andar calmado y sin tics.
            var visual = go.GetComponentInChildren<TeacherVisual>(true);
            if (visual != null)
            {
                EdUtil.Set(visual, "armSwingDegrees", 14f);
                EdUtil.Set(visual, "legSwingDegrees", 20f);
                EdUtil.Set(visual, "ticThreshold", 1f);
                EdUtil.Set(visual, "ticAmount", 0f);
                EdUtil.Set(visual, "torsoLean", 2f);
                EdUtil.Set(visual, "neckTilt", 3f);
            }
            else Report.Add("AVISO: " + name + " no tiene TeacherVisual; no se pudo calmar su andar.");
        }

        static bool PathOk(Vector3 a, Vector3 b)
        {
            if (!NavMesh.SamplePosition(a, out NavMeshHit ha, 1.5f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(b, out NavMeshHit hb, 1.5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        static void ValidateNavMesh(NavMeshData data, PatrolRoute[] routes)
        {
            var inst = NavMesh.AddNavMeshData(data);
            try
            {
                var tri = NavMesh.CalculateTriangulation();
                Report.Add($"NavMesh: {tri.vertices.Length} vértices, {tri.indices.Length / 3} triángulos.");
                Physics.SyncTransforms();

                bool spawnOk = NavMesh.SamplePosition(PlayerSpawn, out _, 1.5f, NavMesh.AllAreas);
                Report.Add(spawnOk ? "Jugador: aparece sobre el NavMesh." : "ERROR: el punto de aparición del jugador no está sobre el NavMesh.");

                int unreachable = 0;
                foreach (var pos in MonitorPoints)
                    if (!PathOk(PlayerSpawn, pos))
                    {
                        unreachable++;
                        Report.Add($"  ERROR: un monitor ({pos.x:0.0}, {pos.y:0.0}, {pos.z:0.0}) no es alcanzable desde el inicio (¿escalera?).");
                    }
                Report.Add($"Monitores: {MonitorPoints.Count}; {unreachable} inalcanzables desde el inicio.");

                var breakerFront = new Vector3(BreakerPos.x - 1.1f, 0f, BreakerPos.z);
                Report.Add(PathOk(PlayerSpawn, breakerFront) ? "El breaker es alcanzable desde el inicio." : "ERROR: el breaker no es alcanzable desde el inicio.");

                var labDoor = MonitorPoints.Count > 0 ? MonitorPoints[0] : P1(7f, 3.5f);
                Report.Add(PathOk(labDoor, ExitDoorPos + new Vector3(0f, 0f, 1.5f))
                    ? "La puerta de salida es alcanzable desde el laboratorio de la misión (bajando la escalera)."
                    : "ERROR: la puerta de salida no es alcanzable desde el laboratorio de la misión.");

                foreach (var route in routes)
                {
                    int bad = 0;
                    for (int i = 0; i < route.Count; i++)
                        if (!PathOk(route.GetPoint(0), route.GetPoint(i))) bad++;
                    Report.Add($"Ruta {route.name}: {route.Count} puntos, {bad} fuera de la red (o sin camino entre plantas).");
                }
            }
            finally { inst.Remove(); }
        }

        // =====================================================================================================
        // Build Settings, iluminación y cierre
        // =====================================================================================================
        static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
                if (scenes[i].path == ScenePath) { scenes[i] = new EditorBuildSettingsScene(ScenePath, true); found = true; }
            if (!found)
            {
                int idx = scenes.FindIndex(s => s.path.EndsWith("Level_02_Docencia1.unity"));
                if (idx < 0) idx = scenes.FindIndex(s => s.path.EndsWith("Level_01_Library.unity"));
                scenes.Insert(idx >= 0 ? idx + 1 : scenes.Count, new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            Report.Add("Build Settings: Nivel 3 añadido y habilitado (el resto se conserva).");
        }

        static void StartBake()
        {
            try
            {
                string path = SceneFolder + "/Level_03_LightingSettings.lighting";
                AssetDatabase.DeleteAsset(path);
#pragma warning disable CS0618 // mismos ajustes que los niveles 1 y 2 (ProgressiveCPU funciona aunque Unity lo marque como obsoleto)
                var ls = new LightingSettings
                {
                    lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                    bakedGI = true,
                    realtimeGI = false,
                    autoGenerate = false,
                    mixedBakeMode = MixedLightingMode.IndirectOnly,
                    lightmapResolution = 9f,
                    lightmapMaxSize = 1024,
                    lightmapPadding = 2,
                    directSampleCount = 24,
                    indirectSampleCount = 64,
                    environmentSampleCount = 32,
                    indirectScale = 1.5f,
                    maxBounces = 2,
                    compressLightmaps = true,
                    ao = false,
                    directionalityMode = LightmapsMode.NonDirectional
                };
#pragma warning restore CS0618
                AssetDatabase.CreateAsset(ls, path);
                Lightmapping.lightingSettings = ls;
                EditorSceneManager.SaveOpenScenes();

                Report.Add("Iluminación: horneado iniciado (puede tardar varios minutos).");
                WriteReport();
                Lightmapping.bakeCompleted += OnBakeCompleted;
                if (!Lightmapping.BakeAsync())
                {
                    Lightmapping.bakeCompleted -= OnBakeCompleted;
                    Report.Add("ERROR: Lightmapping.BakeAsync() no pudo iniciar el horneado.");
                    Finish();
                }
            }
            catch (Exception e)
            {
                Report.Add("ERROR en la configuración del horneado: " + e);
                Finish();
            }
        }

        static void OnBakeCompleted()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            try
            {
                Report.Add($"Iluminación: horneado completado. Lightmaps: {LightmapSettings.lightmaps.Length}.");
                EditorSceneManager.SaveOpenScenes();
            }
            catch (Exception e) { Report.Add("ERROR tras el horneado: " + e); }
            Finish();
        }

        static void WriteReport()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                File.WriteAllLines(ReportFile, Report);
            }
            catch (Exception e) { Debug.LogError("No se pudo escribir el informe: " + e.Message); }
        }

        static void Finish()
        {
            Report.Add("== Fin ==");
            WriteReport();
            foreach (var line in Report) Debug.Log("[Aula0 N3] " + line);
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Permite lanzar la construcción del Nivel 3 sin tocar el editor: crea Library/aula0_build_l3.request.</summary>
    [InitializeOnLoad]
    static class Level03AutoBuild
    {
        static double nextPoll;
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_build_l3.request");

        static Level03AutoBuild() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(RequestFile);
            Level03Builder.Build();
        }
    }
}
