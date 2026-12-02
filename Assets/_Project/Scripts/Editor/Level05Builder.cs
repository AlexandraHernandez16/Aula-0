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
    /// Construye la escena Level_05_CECADEC (menú «Aula 0 > Construir Nivel 5 (CECADEC)»)
    /// recreando fielmente la arquitectura real del edificio CECADEC de la UTEZ (según videos de referencia):
    ///
    /// - Edificio lineal de 2 pisos:
    ///     * Planta Baja (Y = 0.0 m)
    ///     * Planta Alta (Y = 3.6 m)
    /// - Estructura real con UN SOLO PASILLO CENTRAL amplio y recto por piso (X: 0..36 m, Z: -1.7..+1.7 m, ancho 3.4 m).
    /// - Fachada y Vestíbulo Principal al oeste (X: 0..6 m):
    ///     * Marquesina terracota exterior («CECADEC · UTEZ»), rampa azul y columnas de estuco crema.
    ///     * Puertas dobles de cancelería negra y vidrio hacia el exterior.
    ///     * Área de espera con bancas metálicas azules de 3 plazas, mesita baja caoba, botes de basura cilíndricos grises,
    ///       módulo de recepción/vigilancia, bebedero metálico de pared y extintor.
    /// - Escalera Principal amplia en el lado sur (X: 14..22 m) con 20 escalones, huella gris, descanso con ventanal,
    ///   pretil blanco y pasamanos tubular rojo/vino, conectando directamente ambos pisos para jugador y enemigos.
    /// - Salones a los lados del pasillo con cancelería negra y ventanales de vidrio:
    ///     * Planta Baja Norte: LAB-IOT (Terminal Maestra 1), LAB-C1 (Cómputo), SALA-SRV (Site de Servidores - Terminal Maestra 2).
    ///     * Planta Baja Sur: SANITARIOS (azulejo azul cobalto, escondites), ESCALERA PRINCIPAL, COORDINACIÓN ACADÉMICA.
    ///     * Planta Alta Norte: LAB-REDES (TI / Redes - Terminal Maestra 3), AULA-DOBLE (Capacitación), SALA DE MAESTROS.
    ///     * Planta Alta Sur: LAB-ROBÓTICA (Club de Robótica LEGO «I ♥ Robots»), ESCALERA (desembarco), LAB-CDS (Software).
    /// - Sistema de puertas 100% limpio y libre de bloqueos:
    ///     * Vanos de 1.2 m de ancho totalmente despejados sin ningún obstáculo físico.
    ///     * Pizarrón blanco (Whiteboard) montado en la pared del fondo del aula, NUNCA en la puerta.
    ///     * Placas de aula sobre el dintel sin colisión.
    ///     * Franjas de vinil colocadas sobre los paneles de vidrio fijos.
    /// - Minijuego interactivo de cortacircuitos para apagar las 3 terminales anómalas (2 en PB, 1 en PA).
    /// </summary>
    public static class Level05Builder
    {
        public const string SceneFolder = EdUtil.Root + "/Scenes/Levels/Level_05_CECADEC";
        public const string ScenePath = SceneFolder + "/Level_05_CECADEC.unity";

        const string CecadecKitFolder = EdUtil.Root + "/Prefabs/Environment/CecadecKit";
        const string ClassroomKitFolder = EdUtil.Root + "/Prefabs/Environment/ClassroomKit";
        const string InteractFolder = EdUtil.Root + "/Prefabs/Interactables";
        const string LibraryKitFolder = EdUtil.Root + "/Prefabs/Environment/LibraryKit";
        const string EnemyFolder = EdUtil.Root + "/Prefabs/Enemies";
        const string TexFolder = EdUtil.Root + "/Art/Textures/Environment";
        const string MatFolder = EdUtil.Root + "/Art/Materials/Environment";
        const string PropMatFolder = EdUtil.Root + "/Art/Materials/Props";
        const string CharMatFolder = EdUtil.Root + "/Art/Materials/Characters";
        const string DataFolder = EdUtil.Root + "/ScriptableObjects";

        // Dimensiones del edificio real
        const float H = 3.3f;                 // Altura libre de techos
        const float SlabH = 0.3f;             // Espesor de losa
        const float FloorStepY = H + SlabH;   // 3.6 m entre pisos
        const float BuildingLength = 36f;     // X: 0 a 36 m
        const float HallHalfW = 1.7f;         // Pasillo central: Z de -1.7 a +1.7 m (ancho 3.4 m)
        const float RoomDepth = 6.8f;         // Profundidad de salones norte (Z: +1.7 a +8.5) y sur (Z: -8.5 a -1.7)
        const float ZNorthWall = HallHalfW + RoomDepth; // +8.5 m
        const float ZSouthWall = -HallHalfW - RoomDepth; // -8.5 m

        static readonly Vector3 PlayerSpawn = new Vector3(18.0f, 0.08f, 7.0f);
        static readonly Vector3 ExitDoorPos = new Vector3(0.08f, 0f, 0f);

        const StaticEditorFlags Structure = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

        class Kit
        {
            public GameObject wall1, wall2, wall4, pillar, doorFrame, window2, window4, fixtureFlicker, signPlate, tableRect, chair, plant, cart, locker, lockerHide, note, player, teacherHostile;
            public GameObject whiteboard, extinguisher, fixtureLit, fixtureDead, doorFrameTall;
            public GameObject cubicleDual, serverRack, machineUnit, ambientComputer, objectiveTerminal, teacherHarmless;
            public GameObject blueBench3, mahoganyLowTable, receptionPodium, trashCanGrey, waterFountain, blueChair, labGlassWall2m, labDoorTall;
        }

        class Room
        {
            public int floor; // 0 = PB, 1 = PA
            public string number, bannerTitle, variant, board;
            public float x0, x1;
            public bool isNorth; // true = norte (+Z), false = sur (-Z)
            public float doorX;
            public bool hasObjectiveTerminal;
            public string terminalLabel;

            public float Y0 => floor * FloorStepY;
            public float WallZ => isNorth ? HallHalfW : -HallHalfW;
            public float BackWallZ => isNorth ? ZNorthWall : ZSouthWall;
            public Vector3 Center => new Vector3((x0 + x1) * 0.5f, Y0, isNorth ? (HallHalfW + ZNorthWall) * 0.5f : (-HallHalfW + ZSouthWall) * 0.5f);
            public float DoorYaw => isNorth ? 180f : 0f;
            public float FaceYaw => isNorth ? 0f : 180f;
        }

        // Distribución real de CECADEC de 2 pisos a lo largo del pasillo central
        static readonly Room[] Rooms =
        {
            // ==================== PLANTA BAJA (Y = 0.0 m) ====================
            new Room { floor = 0, isNorth = true,  x0 = 0f,  x1 = 6f,  doorX = 3.0f,  number = "LAB-C1",      bannerTitle = "Laboratorio de Cómputo y Desarrollo 1 · Territorio de Calidad", variant = "comp_lab", board = "SESIÓN ACTIVA: ROOT\nNO DESCONECTAR" },
            new Room { floor = 0, isNorth = true,  x0 = 6f,  x1 = 15f, doorX = 10.5f, number = "LAB-IOT",     bannerTitle = "Laboratorio para la programación en soluciones de internet de las cosas (IoT)", variant = "comp_lab", board = "IOT SENSOR GRID\nPROCESO: 0x05 ACTIVO", hasObjectiveTerminal = true, terminalLabel = "Terminal Maestra LAB-IOT (Planta Baja)" },
            // X: 15..21 m Norte en PB es el Pasillo / Vestíbulo de Entrada Principal frente a las escaleras
            new Room { floor = 0, isNorth = true,  x0 = 21f, x1 = 33f, doorX = 27.0f, number = "SALA-SRV",    bannerTitle = "Site de Servidores y Telecomunicaciones · Acceso Restringido", variant = "server_room", board = "SERVIDOR CENTRAL PB\nPING 127.0.0.1: VIVO", hasObjectiveTerminal = true, terminalLabel = "Rack Maestro SALA-SRV (Planta Baja)" },
            new Room { floor = 0, isNorth = false, x0 = 6f,  x1 = 14f, doorX = 10.0f, number = "SANITARIOS",  bannerTitle = "Sanitarios Hombres / Mujeres · Planta Baja", variant = "restroom", board = "" },
            new Room { floor = 0, isNorth = false, x0 = 22f, x1 = 33f, doorX = 27.5f, number = "COORDINACIÓN",bannerTitle = "Coordinación Académica CECADEC", variant = "office", board = "GUARDIA NOCTURNA\nNO APAGAR SERVIDORES" },

            // ==================== PLANTA ALTA (Y = 3.6 m) ====================
            new Room { floor = 1, isNorth = true,  x0 = 6f,  x1 = 15f, doorX = 10.5f, number = "LAB-REDES",   bannerTitle = "AULA DE CAPACITACIÓN EN TI I · Redes y Ciberseguridad", variant = "comp_lab", board = "PUERTO 0 ABIERTO\nTRÁFICO ANÓMALO", hasObjectiveTerminal = true, terminalLabel = "Nodo Maestro LAB-REDES (Planta Alta)" },
            new Room { floor = 1, isNorth = true,  x0 = 15f, x1 = 24f, doorX = 19.5f, number = "AULA-DOBLE",  bannerTitle = "AULA DE CAPACITACIÓN · Aula doble · Prohibido introducir alimentos", variant = "comp_lab", board = "while (true) {\n  compilar_sombra();\n}" },
            new Room { floor = 1, isNorth = true,  x0 = 24f, x1 = 33f, doorX = 28.5f, number = "SALA-MAESTROS",bannerTitle = "SALA DE MAESTROS · Personal Autorizado", variant = "office", board = "NO MIRES\nLAS PANTALLAS" },
            new Room { floor = 1, isNorth = false, x0 = 6f,  x1 = 14f, doorX = 10.0f, number = "LAB-ROBÓTICA",bannerTitle = "I ♥ Robots · LEGO · IEEE · Club de Robótica CECADEC", variant = "robotics_lego", board = "I ♥ ROBOTS\nSENSORES: 100% ACTIVOS" },
            new Room { floor = 1, isNorth = false, x0 = 22f, x1 = 33f, doorX = 27.5f, number = "LAB-CDS",     bannerTitle = "Centro de Desarrollo de Software (CDS) · Planta Alta", variant = "comp_lab", board = "PROYECTO: AULA_0\nMODIFICÁNDOSE SOLO" },
        };

        static Kit K;
        static System.Random rng;
        static readonly List<string> Report = new List<string>();
        static Transform gWalls, gFloors, gCeil, gFurn, gProps, gInter, gLights, gAudio, gSys, gEnemies, gProbes, gHide;
        static readonly List<(string label, Vector3 pos)> ObjectiveTerminalPositions = new List<(string, Vector3)>();
        static LevelDefinition level5;
        static MissionDefinition mission5;
        static EnemyDefinition enemy5;
        static NoteDefinition noteA, noteB;
        static VolumeProfile profile, vhsProfile;
        static AudioLibrary lib;
        static Volume vhsVolume;
        static int litCount, deadCount, flickerCount, ambientCompCount, objectiveTermCount;

        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_build_l5_report.txt");

        [MenuItem("Aula 0/Construir Nivel 5 (CECADEC)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetBool("Aula0_PendingBuildL5", true);
                EditorApplication.isPlaying = false;
                Debug.Log("[Aula0 N5] Saliendo de modo Play para construir el Nivel 5...");
                return;
            }
            if (Lightmapping.isRunning) Lightmapping.Cancel();
            Report.Clear();
            ObjectiveTerminalPositions.Clear();
            litCount = deadCount = flickerCount = ambientCompCount = objectiveTermCount = 0;
            try
            {
                Report.Add("== Aula 0: construcción del Nivel 5 (CECADEC — Edificio Real de 2 Pisos) ==");
                BuildTexturesAndMaterials();
                BuildCecadecKit();
                BuildData();
                BuildScene();
                ConfigureBuildSettings();
                StartBake();
                Finish();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Report.Add("ERROR: " + ex.Message);
                WriteReport();
            }
        }

        [MenuItem("Aula 0/Probar Nivel 5 (CECADEC)")]
        public static void PlayLevel05()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogWarning("[Aula0] Escena no encontrada. Construyendo Nivel 5...");
                Build();
                return;
            }
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var open = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (open.isDirty) EditorSceneManager.SaveScene(open);
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorSceneManager.playModeStartScene = sceneAsset;
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Aula 0/Restaurar inicio desde Menú Principal")]
        public static void RestoreMainMenuStart()
        {
            PlayStartSetup.Apply();
            Debug.Log("[Aula0] El botón Play volverá a arrancar desde MainMenu.");
        }

        static void BuildTexturesAndMaterials()
        {
            EdUtil.EnsureFolder(TexFolder);
            EdUtil.EnsureFolder(MatFolder);
            EdUtil.EnsureFolder(PropMatFolder);
            EdUtil.EnsureFolder(CharMatFolder);

            var tileWhite = WriteTexture(TexFolder + "/Cecadec_TileWhite_Albedo.png", 256, 256, CeramicTilePixels(256, new Color(0.89f, 0.89f, 0.87f), new Color(0.55f, 0.54f, 0.52f)));
            var tileBorder = WriteTexture(TexFolder + "/Cecadec_TileBorder_Albedo.png", 256, 256, CeramicTilePixels(256, new Color(0.74f, 0.67f, 0.56f), new Color(0.48f, 0.43f, 0.36f)));
            var tileCobalt = WriteTexture(TexFolder + "/Cecadec_TileCobalt_Albedo.png", 256, 256, CobaltWallPixels(256));
            var tileTerracotta = WriteTexture(TexFolder + "/Cecadec_TileTerracotta_Albedo.png", 256, 256, CeramicTilePixels(256, new Color(0.68f, 0.42f, 0.28f), new Color(0.42f, 0.26f, 0.18f)));
            var codeGreen = WriteTexture(TexFolder + "/Screen_CodeGreen_Albedo.png", 256, 256, CodeScreenPixels(256, 256, true));
            var codeAmber = WriteTexture(TexFolder + "/Screen_CodeAmber_Albedo.png", 256, 256, CodeScreenPixels(256, 256, false));
            var serverFront = WriteTexture(TexFolder + "/Server_Rack_Albedo.png", 256, 512, ServerRackPixels(256, 512));

            Lit("M_CecadecFloorWhite", MatFolder, Color.white, tileWhite, 0.58f);
            Lit("M_CecadecFloorBorder", MatFolder, Color.white, tileBorder, 0.52f);
            Lit("M_TileCobaltBlue", MatFolder, Color.white, tileCobalt, 0.68f);
            Lit("M_TileTerracotta", MatFolder, Color.white, tileTerracotta, 0.38f);
            Lit("M_Whiteboard", MatFolder, new Color(0.88f, 0.90f, 0.88f), null, 0.55f);

            Lit("M_FacadeTerracotta", MatFolder, new Color(0.77f, 0.31f, 0.21f), null, 0.18f);
            Lit("M_FacadeStuccoCream", MatFolder, new Color(0.88f, 0.81f, 0.68f), null, 0.12f);
            Lit("M_BlackBaseboard", MatFolder, new Color(0.09f, 0.09f, 0.10f), null, 0.35f);
            Lit("M_HandrailRed", MatFolder, new Color(0.56f, 0.12f, 0.14f), null, 0.62f);
            Lit("M_StairTreadGrey", MatFolder, new Color(0.46f, 0.44f, 0.41f), null, 0.28f);
            Lit("M_MahoganyWood", PropMatFolder, new Color(0.38f, 0.15f, 0.13f), null, 0.44f);
            Lit("M_CecadecBlue", PropMatFolder, new Color(0.14f, 0.27f, 0.52f), null, 0.45f);
            Lit("M_UtezNavy", PropMatFolder, new Color(0.06f, 0.18f, 0.36f), null, 0.32f);
            Lit("M_UtezTeal", PropMatFolder, new Color(0.08f, 0.48f, 0.52f), null, 0.35f);
            Lit("M_TrashGrey", PropMatFolder, new Color(0.52f, 0.53f, 0.52f), null, 0.25f);
            Lit("M_StainlessSteel", PropMatFolder, new Color(0.82f, 0.84f, 0.85f), null, 0.88f, 0.90f);
            Lit("M_MachineMetal", PropMatFolder, new Color(0.24f, 0.28f, 0.26f), null, 0.40f, 0.65f);
            Lit("M_PodiumBeige", PropMatFolder, new Color(0.82f, 0.77f, 0.66f), null, 0.22f);

            Lit("M_ScreenCodeGreen", PropMatFolder, Color.white, codeGreen, 0.75f, 0f, new Color(0.15f, 1.25f, 0.35f) * 1.8f);
            Lit("M_ScreenCodeAmber", PropMatFolder, Color.white, codeAmber, 0.75f, 0f, new Color(1.35f, 0.75f, 0.12f) * 1.8f);
            Lit("M_TerminalLedOn", PropMatFolder, Color.green, null, 0.5f, 0f, Color.green * 2.5f);
            Lit("M_TerminalLedAmber", PropMatFolder, new Color(1f, 0.6f, 0f), null, 0.5f, 0f, new Color(1f, 0.6f, 0f) * 2.5f);
            Lit("M_ServerRack", PropMatFolder, Color.white, serverFront, 0.60f, 0.45f, new Color(0.2f, 0.8f, 0.3f) * 0.4f);
            Lit("M_TeacherSweaterHarmless", CharMatFolder, new Color(0.18f, 0.28f, 0.38f), null, 0.1f);

            Report.Add("Materiales reales de CECADEC listos.");
        }

        static Texture2D WriteTexture(string path, int w, int h, Color32[] pixels)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.SetPixels32(pixels);
            tex.Apply(true);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Color32[] CeramicTilePixels(int size, Color tile, Color grout)
        {
            var px = new Color32[size * size];
            int border = Mathf.Max(2, size / 64);
            var cT = (Color32)tile;
            var cG = (Color32)grout;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool isGrout = x < border || x >= size - border || y < border || y >= size - border;
                    px[y * size + x] = isGrout ? cG : cT;
                }
            return px;
        }

        static Color32[] CobaltWallPixels(int size)
        {
            var px = new Color32[size * size];
            var colTile = (Color32)new Color(0.08f, 0.22f, 0.55f);
            var colGrout = (Color32)new Color(0.75f, 0.78f, 0.82f);
            int tw = size / 4;
            int g = 2;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int row = y / tw;
                    int xOff = (row % 2 == 1) ? (tw / 2) : 0;
                    int lx = (x + xOff) % tw;
                    int ly = y % tw;
                    bool isG = lx < g || ly < g;
                    px[y * size + x] = isG ? colGrout : colTile;
                }
            return px;
        }

        static Color32[] CodeScreenPixels(int w, int h, bool green)
        {
            var px = new Color32[w * h];
            var bg = (Color32)new Color(0.01f, 0.02f, 0.03f);
            var fg = green ? (Color32)new Color(0.18f, 0.95f, 0.28f) : (Color32)new Color(1f, 0.65f, 0.12f);
            var dim = green ? (Color32)new Color(0.06f, 0.35f, 0.12f) : (Color32)new Color(0.45f, 0.25f, 0.05f);
            var r = new System.Random(402);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            for (int line = 12; line < h - 14; line += 12)
            {
                int indent = (r.Next(0, 4)) * 14 + 10;
                int len = r.Next(60, w - indent - 16);
                for (int x = indent; x < indent + len; x++)
                {
                    if (r.NextDouble() < 0.22) { x += r.Next(4, 9); continue; }
                    Color32 c = (r.NextDouble() < 0.82) ? fg : dim;
                    for (int dy = 0; dy < 7 && line + dy < h; dy++)
                        if (r.NextDouble() < 0.65) px[(line + dy) * w + x] = c;
                }
            }
            return px;
        }

        static Color32[] ServerRackPixels(int w, int h)
        {
            var px = new Color32[w * h];
            var metal = (Color32)new Color(0.07f, 0.08f, 0.09f);
            var slot = (Color32)new Color(0.12f, 0.13f, 0.15f);
            var ledG = (Color32)new Color(0.15f, 0.95f, 0.35f);
            var ledA = (Color32)new Color(1f, 0.65f, 0.08f);
            var ledB = (Color32)new Color(0.2f, 0.5f, 1f);
            var r = new System.Random(901);
            for (int i = 0; i < px.Length; i++) px[i] = metal;
            for (int u = 20; u < h - 20; u += 32)
            {
                for (int y = u; y < u + 26 && y < h; y++)
                    for (int x = 16; x < w - 16; x++) px[y * w + x] = slot;
                for (int ledX = 24; ledX < 72; ledX += 8)
                {
                    Color32 c = (r.Next(3)) switch { 0 => ledG, 1 => ledA, _ => ledB };
                    for (int dy = 0; dy < 3; dy++)
                        for (int dx = 0; dx < 3; dx++)
                            px[(u + 12 + dy) * w + (ledX + dx)] = c;
                }
            }
            return px;
        }

        static Material Lit(string name, string folder, Color color, Texture2D tex, float smooth = 0.5f, float metal = 0f, Color? emission = null)
        {
            string path = folder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path) ?? new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            m.enableInstancing = true;
            if (!File.Exists(path)) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject SavePrefab(GameObject root, string folder, bool environment)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!environment) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, Structure);
                if (t.TryGetComponent<MeshRenderer>(out var mr)) mr.receiveGI = ReceiveGI.LightProbes;
            }
            string path = folder + "/" + root.name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static void AddBoxCollider(GameObject go, Vector3 size, Vector3 center)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            bc.center = center;
        }

        static Transform Pivot(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        public static GameObject Prim(Transform parent, string name, PrimitiveType type, Vector3 size, string material, Vector3 pos, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            if (rot.HasValue) go.transform.localEulerAngles = rot.Value;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialFactory.Get(material);
            mr.receiveGI = ReceiveGI.LightProbes;
            GameObjectUtility.SetStaticEditorFlags(go, Structure);
            return go;
        }

        static void BuildCecadecKit()
        {
            EdUtil.EnsureFolder(CecadecKitFolder);
            EdUtil.EnsureFolder(ClassroomKitFolder);

            // Puerta con cancelería negra y vano 100% libre de 1.2 m
            var labDoor = new GameObject("LabDoor_Tall");
            KitBuilder.Part(labDoor.transform, "JambL", new Vector3(0.07f, 2.55f, 0.22f), "M_BlackBaseboard", new Vector3(-0.565f, 0f, 0f), true);
            KitBuilder.Part(labDoor.transform, "JambR", new Vector3(0.07f, 2.55f, 0.22f), "M_BlackBaseboard", new Vector3(0.565f, 0f, 0f), true);
            KitBuilder.Part(labDoor.transform, "TransomFrame", new Vector3(1.2f, 0.05f, 0.22f), "M_BlackBaseboard", new Vector3(0f, 2.55f, 0f), true);
            KitBuilder.Part(labDoor.transform, "HeaderWall", new Vector3(1.2f, H - 2.60f, 0.20f), "M_WallWhite", new Vector3(0f, 2.60f, 0f), true);
            // Hoja abierta abatida 90° contra la pared interior SIN collider para no bloquear paso
            var leafPivot = Pivot(labDoor.transform, "OpenLeaf", new Vector3(-0.53f, 0f, 0.1f));
            leafPivot.localEulerAngles = new Vector3(0f, 90f, 0f);
            KitBuilder.Part(leafPivot, "FrameL", new Vector3(0.05f, 2.45f, 0.04f), "M_BlackBaseboard", new Vector3(0.025f, 0f, 0f));
            KitBuilder.Part(leafPivot, "FrameR", new Vector3(0.05f, 2.45f, 0.04f), "M_BlackBaseboard", new Vector3(0.925f, 0f, 0f));
            KitBuilder.Part(leafPivot, "FrameMid", new Vector3(0.85f, 0.05f, 0.04f), "M_BlackBaseboard", new Vector3(0.475f, 1.02f, 0f));
            KitBuilder.Part(leafPivot, "FrameTop", new Vector3(0.85f, 0.05f, 0.04f), "M_BlackBaseboard", new Vector3(0.475f, 2.40f, 0f));
            KitBuilder.Part(leafPivot, "LowerWhitePanel", new Vector3(0.85f, 1.02f, 0.02f), "M_WallWhite", new Vector3(0.475f, 0f, 0f));
            KitBuilder.Part(leafPivot, "UpperGlass", new Vector3(0.85f, 1.33f, 0.015f), "M_GlassClear", new Vector3(0.475f, 1.07f, 0f));
            SavePrefab(labDoor, CecadecKitFolder, true);

            // Cancelería negra con vidrio (módulo de 2m)
            var gw = new GameObject("LabGlassWall_2m");
            KitBuilder.Part(gw.transform, "BaseboardA", new Vector3(2.0f, 0.10f, 0.21f), "M_BlackBaseboard", Vector3.zero, false);
            KitBuilder.Part(gw.transform, "KneeWall", new Vector3(2.0f, 0.95f, 0.19f), "M_WallWhite", new Vector3(0f, 0.10f, 0f), false);
            KitBuilder.Part(gw.transform, "SillBlack", new Vector3(2.0f, 0.05f, 0.21f), "M_BlackBaseboard", new Vector3(0f, 1.05f, 0f), false);
            KitBuilder.Part(gw.transform, "MullionL", new Vector3(0.05f, 1.65f, 0.20f), "M_BlackBaseboard", new Vector3(-0.975f, 1.10f, 0f), false);
            KitBuilder.Part(gw.transform, "MullionC", new Vector3(0.05f, 1.65f, 0.20f), "M_BlackBaseboard", new Vector3(0f, 1.10f, 0f), false);
            KitBuilder.Part(gw.transform, "MullionR", new Vector3(0.05f, 1.65f, 0.20f), "M_BlackBaseboard", new Vector3(0.975f, 1.10f, 0f), false);
            KitBuilder.Part(gw.transform, "TopBarBlack", new Vector3(2.0f, 0.05f, 0.21f), "M_BlackBaseboard", new Vector3(0f, 2.75f, 0f), false);
            KitBuilder.Part(gw.transform, "GlassPaneL", new Vector3(0.925f, 1.65f, 0.02f), "M_GlassClear", new Vector3(-0.487f, 1.10f, 0f), false);
            KitBuilder.Part(gw.transform, "GlassPaneR", new Vector3(0.925f, 1.65f, 0.02f), "M_GlassClear", new Vector3(0.487f, 1.10f, 0f), false);
            KitBuilder.Part(gw.transform, "HeaderWall", new Vector3(2.0f, H - 2.80f, 0.19f), "M_WallWhite", new Vector3(0f, 2.80f, 0f), false);
            AddBoxCollider(gw, new Vector3(2.0f, H, 0.20f), new Vector3(0f, H * 0.5f, 0f));
            SavePrefab(gw, CecadecKitFolder, true);

            // Cubículo doble caoba
            var cub = new GameObject("CecadecCubicle_Dual");
            KitBuilder.Part(cub.transform, "Desktop", new Vector3(2.20f, 0.04f, 0.85f), "M_MahoganyWood", new Vector3(0f, 0.73f, 0f), true);
            KitBuilder.Part(cub.transform, "DividerScreen", new Vector3(0.035f, 0.45f, 0.85f), "M_MahoganyWood", new Vector3(0f, 0.77f, 0f), true);
            KitBuilder.Part(cub.transform, "LegL", new Vector3(0.045f, 0.73f, 0.82f), "M_Dark", new Vector3(-1.07f, 0f, 0f), true);
            KitBuilder.Part(cub.transform, "LegR", new Vector3(0.045f, 0.73f, 0.82f), "M_Dark", new Vector3(1.07f, 0f, 0f), true);
            KitBuilder.Part(cub.transform, "LegC", new Vector3(0.045f, 0.73f, 0.82f), "M_Dark", new Vector3(0f, 0f, 0f), true);
            KitBuilder.Part(cub.transform, "ModestyBack", new Vector3(2.18f, 0.42f, 0.025f), "M_Dark", new Vector3(0f, 0.31f, -0.40f));
            // Torres EVOTEC
            KitBuilder.Part(cub.transform, "EvotecTowerL", new Vector3(0.18f, 0.42f, 0.42f), "M_ComputerBody", new Vector3(-0.95f, 0f, 0.10f), true);
            KitBuilder.Part(cub.transform, "EvotecTowerR", new Vector3(0.18f, 0.42f, 0.42f), "M_ComputerBody", new Vector3(0.15f, 0f, 0.10f), true);
            SavePrefab(cub, CecadecKitFolder, true);

            // Silla azul
            var chair = new GameObject("Chair_CecadecBlue");
            KitBuilder.Part(chair.transform, "Seat", new Vector3(0.44f, 0.045f, 0.42f), "M_CecadecBlue", new Vector3(0f, 0.45f, 0f), true);
            KitBuilder.Part(chair.transform, "Backrest", new Vector3(0.42f, 0.38f, 0.035f), "M_CecadecBlue", new Vector3(0f, 0.68f, -0.19f), true);
            KitBuilder.Part(chair.transform, "LegFL", new Vector3(0.03f, 0.45f, 0.03f), "M_Dark", new Vector3(-0.19f, 0f, 0.18f));
            KitBuilder.Part(chair.transform, "LegFR", new Vector3(0.03f, 0.45f, 0.03f), "M_Dark", new Vector3(0.19f, 0f, 0.18f));
            KitBuilder.Part(chair.transform, "LegBL", new Vector3(0.03f, 0.45f, 0.03f), "M_Dark", new Vector3(-0.19f, 0f, -0.18f));
            KitBuilder.Part(chair.transform, "LegBR", new Vector3(0.03f, 0.45f, 0.03f), "M_Dark", new Vector3(0.19f, 0f, -0.18f));
            AddBoxCollider(chair, new Vector3(0.48f, 0.88f, 0.48f), new Vector3(0f, 0.44f, 0f));
            SavePrefab(chair, CecadecKitFolder, true);

            // Banca azul 3 plazas
            var bench = new GameObject("Bench_Blue3Seat");
            KitBuilder.Part(bench.transform, "ChromeBar", new Vector3(1.78f, 0.05f, 0.05f), "M_StainlessSteel", new Vector3(0f, 0.38f, -0.05f), true);
            KitBuilder.Part(bench.transform, "LegL", new Vector3(0.06f, 0.38f, 0.52f), "M_StainlessSteel", new Vector3(-0.84f, 0f, 0f), true);
            KitBuilder.Part(bench.transform, "LegR", new Vector3(0.06f, 0.38f, 0.52f), "M_StainlessSteel", new Vector3(0.84f, 0f, 0f), true);
            foreach (float bx in new[] { -0.58f, 0f, 0.58f })
            {
                KitBuilder.Part(bench.transform, "SeatPad", new Vector3(0.50f, 0.045f, 0.44f), "M_CecadecBlue", new Vector3(bx, 0.43f, 0.04f));
                KitBuilder.Part(bench.transform, "BackPad", new Vector3(0.50f, 0.40f, 0.04f), "M_CecadecBlue", new Vector3(bx, 0.65f, -0.18f));
            }
            AddBoxCollider(bench, new Vector3(1.85f, 0.85f, 0.58f), new Vector3(0f, 0.43f, 0f));
            SavePrefab(bench, CecadecKitFolder, true);

            // Mesita baja caoba
            var tbl = new GameObject("Table_MahoganyLow");
            KitBuilder.Part(tbl.transform, "Top", new Vector3(0.85f, 0.04f, 0.65f), "M_MahoganyWood", new Vector3(0f, 0.42f, 0f), true);
            KitBuilder.Part(tbl.transform, "LegFL", new Vector3(0.045f, 0.42f, 0.045f), "M_MahoganyWood", new Vector3(-0.38f, 0f, 0.28f));
            KitBuilder.Part(tbl.transform, "LegFR", new Vector3(0.045f, 0.42f, 0.045f), "M_MahoganyWood", new Vector3(0.38f, 0f, 0.28f));
            KitBuilder.Part(tbl.transform, "LegBL", new Vector3(0.045f, 0.42f, 0.045f), "M_MahoganyWood", new Vector3(-0.38f, 0f, -0.28f));
            KitBuilder.Part(tbl.transform, "LegBR", new Vector3(0.045f, 0.42f, 0.045f), "M_MahoganyWood", new Vector3(0.38f, 0f, -0.28f));
            AddBoxCollider(tbl, new Vector3(0.86f, 0.45f, 0.66f), new Vector3(0f, 0.225f, 0f));
            SavePrefab(tbl, CecadecKitFolder, true);

            // Módulo de recepción
            var pod = new GameObject("Reception_Podium");
            KitBuilder.Part(pod.transform, "PodiumColumn", new Vector3(0.76f, 1.15f, 0.55f), "M_PodiumBeige", new Vector3(-0.55f, 0f, 0f), true);
            KitBuilder.Part(pod.transform, "DeskTop", new Vector3(1.30f, 0.045f, 0.72f), "M_CounterTop", new Vector3(0.32f, 0.73f, 0f), true);
            KitBuilder.Part(pod.transform, "DeskLegR", new Vector3(0.05f, 0.73f, 0.68f), "M_Dark", new Vector3(0.92f, 0f, 0f), true);
            KitBuilder.Part(pod.transform, "Modesty", new Vector3(1.20f, 0.45f, 0.025f), "M_Dark", new Vector3(0.32f, 0.24f, 0.32f));
            SavePrefab(pod, CecadecKitFolder, true);

            // Bote cilíndrico gris
            var can = new GameObject("TrashCan_Grey");
            Prim(can.transform, "Body", PrimitiveType.Cylinder, new Vector3(0.44f, 0.36f, 0.44f), "M_TrashGrey", new Vector3(0f, 0.36f, 0f));
            Prim(can.transform, "LidRim", PrimitiveType.Cylinder, new Vector3(0.47f, 0.03f, 0.47f), "M_TrashGrey", new Vector3(0f, 0.73f, 0f));
            KitBuilder.Part(can.transform, "GreenSticker", new Vector3(0.14f, 0.16f, 0.01f), "M_ExitGreen", new Vector3(0f, 0.42f, 0.225f));
            AddBoxCollider(can, new Vector3(0.46f, 0.76f, 0.46f), new Vector3(0f, 0.38f, 0f));
            SavePrefab(can, CecadecKitFolder, true);

            // Bebedero metálico de pared
            var wf = new GameObject("WaterFountain_Wall");
            Prim(wf.transform, "ChillerBody", PrimitiveType.Cylinder, new Vector3(0.36f, 0.26f, 0.32f), "M_StainlessSteel", new Vector3(0f, 0.78f, 0.16f));
            Prim(wf.transform, "Basin", PrimitiveType.Cylinder, new Vector3(0.34f, 0.03f, 0.30f), "M_StainlessSteel", new Vector3(0f, 1.05f, 0.16f));
            KitBuilder.Part(wf.transform, "Spout", new Vector3(0.03f, 0.07f, 0.03f), "M_StainlessSteel", new Vector3(0f, 1.08f, 0.08f));
            AddBoxCollider(wf, new Vector3(0.38f, 0.62f, 0.36f), new Vector3(0f, 0.82f, 0.16f));
            SavePrefab(wf, CecadecKitFolder, true);

            // Pizarrón blanco
            var wb = new GameObject("Whiteboard");
            KitBuilder.Part(wb.transform, "Frame", new Vector3(3.3f, 1.25f, 0.05f), "M_MetalCream", new Vector3(0f, 0.95f, 0f));
            KitBuilder.Part(wb.transform, "Surface", new Vector3(3.2f, 1.15f, 0.02f), "M_Whiteboard", new Vector3(0f, 1.0f, 0.03f));
            KitBuilder.Part(wb.transform, "Tray", new Vector3(3.0f, 0.04f, 0.1f), "M_MetalCream", new Vector3(0f, 0.93f, 0.06f));
            SavePrefab(wb, ClassroomKitFolder, true);

            // Extintor de pared
            var ex = new GameObject("Extinguisher_Wall");
            KitBuilder.Part(ex.transform, "Sign", new Vector3(0.30f, 0.40f, 0.015f), "M_SignRed", new Vector3(0f, 1.55f, 0f));
            KitBuilder.Text(ex.transform, "EXTINTOR", 0.03f, Color.white, new Vector3(0f, 1.9f, 0.01f));
            KitBuilder.Part(ex.transform, "Body", new Vector3(0.16f, 0.50f, 0.16f), "M_SignRed", new Vector3(0f, 0.95f, 0.1f));
            KitBuilder.Part(ex.transform, "Head", new Vector3(0.1f, 0.08f, 0.1f), "M_Dark", new Vector3(0f, 1.45f, 0.1f));
            AddBoxCollider(ex, new Vector3(0.2f, 0.6f, 0.2f), new Vector3(0f, 1.2f, 0.1f));
            SavePrefab(ex, ClassroomKitFolder, true);

            // Luminarias de plafón
            var lit = new GameObject("Fixture_Lit");
            KitBuilder.Part(lit.transform, "Housing", new Vector3(1.22f, 0.06f, 0.62f), "M_MetalCream", new Vector3(0f, H - 0.03f, 0f));
            KitBuilder.Part(lit.transform, "Diffuser", new Vector3(1.18f, 0.01f, 0.58f), "M_Plafon", new Vector3(0f, H - 0.035f, 0f));
            var l = lit.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.92f, 0.95f, 1.0f);
            l.intensity = 2.4f;
            l.range = 7.5f;
            l.shadows = LightShadows.Soft;
            l.lightmapBakeType = LightmapBakeType.Mixed;
            SavePrefab(lit, ClassroomKitFolder, true);

            var dead = new GameObject("Fixture_Dead");
            KitBuilder.Part(dead.transform, "Housing", new Vector3(1.22f, 0.06f, 0.62f), "M_MetalCream", new Vector3(0f, H - 0.03f, 0f));
            KitBuilder.Part(dead.transform, "Diffuser", new Vector3(1.18f, 0.01f, 0.58f), "M_PlafonDead", new Vector3(0f, H - 0.035f, 0f));
            SavePrefab(dead, ClassroomKitFolder, true);

            // Rack de servidores
            var srv = new GameObject("Server_Rack");
            KitBuilder.Part(srv.transform, "Body", new Vector3(0.85f, 2.15f, 0.95f), "M_Dark", Vector3.zero, true);
            KitBuilder.Part(srv.transform, "Front", new Vector3(0.81f, 2.05f, 0.02f), "M_ServerRack", new Vector3(0f, 0.05f, 0.48f));
            SavePrefab(srv, CecadecKitFolder, true);

            BuildAnomalousComputerPrefab(false);
            BuildAnomalousComputerPrefab(true);
            BuildHarmlessTeacherPrefab();
        }

        static void BuildAnomalousComputerPrefab(bool isObjective)
        {
            string name = isObjective ? "Terminal_Maestra_Cecadec" : "Computer_Anomalous_Ambient";
            var root = new GameObject(name);

            KitBuilder.Part(root.transform, "Base", new Vector3(0.24f, 0.02f, 0.20f), "M_Dark", Vector3.zero);
            KitBuilder.Part(root.transform, "Neck", new Vector3(0.045f, 0.16f, 0.04f), "M_Dark", new Vector3(0f, 0.02f, 0f));
            KitBuilder.Part(root.transform, "Bezel", new Vector3(0.56f, 0.36f, 0.045f), "M_ComputerBody", new Vector3(0f, 0.18f, 0f));
            var scr = KitBuilder.Part(root.transform, "Screen", new Vector3(0.52f, 0.32f, 0.005f), isObjective ? "M_ScreenCodeAmber" : "M_ScreenCodeGreen", new Vector3(0f, 0.20f, 0.024f));
            var led = KitBuilder.Part(root.transform, "PowerLed", new Vector3(0.012f, 0.012f, 0.004f), isObjective ? "M_TerminalLedAmber" : "M_TerminalLedOn", new Vector3(0.24f, 0.03f, 0.024f));
            KitBuilder.Part(root.transform, "Keyboard", new Vector3(0.44f, 0.015f, 0.15f), "M_ComputerBody", new Vector3(0f, 0f, 0.26f));
            KitBuilder.Part(root.transform, "Mouse", new Vector3(0.065f, 0.025f, 0.10f), "M_ComputerBody", new Vector3(0.28f, 0f, 0.26f));

            var sLightGo = new GameObject("ScreenGlow");
            sLightGo.transform.SetParent(root.transform, false);
            sLightGo.transform.localPosition = new Vector3(0f, 0.35f, 0.32f);
            var sl = sLightGo.AddComponent<Light>();
            sl.type = LightType.Point;
            sl.color = isObjective ? new Color(1f, 0.7f, 0.2f) : new Color(0.25f, 1f, 0.4f);
            sl.intensity = 1.6f;
            sl.range = 2.6f;
            sl.shadows = LightShadows.None;

            var humGo = new GameObject("HumSource");
            humGo.transform.SetParent(root.transform, false);
            humGo.transform.localPosition = Vector3.up * 0.35f;
            var aSrc = humGo.AddComponent<AudioSource>();
            aSrc.playOnAwake = true;
            aSrc.loop = true;
            aSrc.spatialBlend = 1f;
            aSrc.minDistance = 0.8f;
            aSrc.maxDistance = 8f;
            aSrc.volume = 0.32f;

            AddBoxCollider(root, new Vector3(0.6f, 0.55f, 0.55f), new Vector3(0f, 0.25f, 0.15f));

            var term = root.AddComponent<AnomalousTerminal>();
            EdUtil.Set(term, "screenRenderer", scr.GetComponent<MeshRenderer>());
            EdUtil.Set(term, "ledRenderer", led.GetComponent<MeshRenderer>());
            EdUtil.Set(term, "activeScreenMaterial", MaterialFactory.Get(isObjective ? "M_ScreenCodeAmber" : "M_ScreenCodeGreen"));
            EdUtil.Set(term, "offScreenMaterial", MaterialFactory.Get("M_Dark"));
            EdUtil.Set(term, "activeLedMaterial", MaterialFactory.Get(isObjective ? "M_TerminalLedAmber" : "M_TerminalLedOn"));
            EdUtil.Set(term, "offLedMaterial", MaterialFactory.Get("M_Dark"));
            EdUtil.Set(term, "screenLight", sl);
            EdUtil.Set(term, "humSource", aSrc);
            EdUtil.Set(term, "isObjectiveTerminal", isObjective);
            EdUtil.Set(term, "startsTurnedOn", true);
            EdUtil.Set(term, "selfTurnOnRadius", 4.8f);

            SavePrefab(root, CecadecKitFolder, false);
        }

        static void BuildHarmlessTeacherPrefab()
        {
            var root = new GameObject("Enemy_ProfesorInofensivo");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 2.15f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0, 1.08f, 0);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var torso = KitBuilder.Part(visual.transform, "Torso", new Vector3(0.42f, 0.85f, 0.26f), "M_TeacherSweaterHarmless", new Vector3(0, 1.15f, 0));
            var neck = Pivot(torso.transform, "Neck", new Vector3(0, 0.85f, 0));
            KitBuilder.Part(neck, "Head", new Vector3(0.18f, 0.26f, 0.20f), "M_TeacherSkin", new Vector3(0, 0.15f, 0));
            var legL = KitBuilder.Part(visual.transform, "LegL", new Vector3(0.12f, 0.95f, 0.12f), "M_TeacherPants", new Vector3(-0.13f, 0f, 0));
            var legR = KitBuilder.Part(visual.transform, "LegR", new Vector3(0.12f, 0.95f, 0.12f), "M_TeacherPants", new Vector3(0.13f, 0f, 0));

            var tv = visual.AddComponent<TeacherVisual>();
            EdUtil.Set(tv, "leftLeg", legL);
            EdUtil.Set(tv, "rightLeg", legR);
            EdUtil.Set(tv, "torso", torso);
            EdUtil.Set(tv, "neck", neck);

            var eyes = new GameObject("Eyes");
            eyes.transform.SetParent(root.transform, false);
            eyes.transform.localPosition = new Vector3(0, 1.95f, 0.15f);

            var ai = root.AddComponent<HarmlessTeacherAI>();
            SavePrefab(root, EnemyFolder, false);
        }

        static void BuildData()
        {
            EdUtil.EnsureFolder(DataFolder + "/Levels");
            EdUtil.EnsureFolder(DataFolder + "/Missions");
            EdUtil.EnsureFolder(DataFolder + "/Enemies");
            EdUtil.EnsureFolder(DataFolder + "/Notes");

            // El catálogo es la fuente de verdad (DataAssetBuilder crea los LevelDefinition en ScriptableObjects/Missions).
            // Los demás constructores usan catalog.Get; antes este escribía en un duplicado de /Levels que el juego no lee.
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(EdUtil.Root + "/Resources/LevelCatalog.asset");
            if (catalog == null) throw new Exception("No existe Resources/LevelCatalog.asset.");
            level5 = catalog.Get(5);
            if (level5 == null) throw new Exception("El catálogo no tiene el Nivel 5.");
            level5.levelIndex = 5;
            level5.sceneName = "Level_05_CECADEC";
            level5.displayName = "Nivel 5 — CECADEC";
            level5.briefingIntro = "Edificio real CECADEC UTEZ (2 pisos). Apaga las 3 terminales maestras anómalas y sal por el vestíbulo.";
            level5.briefingTips = "Usa el minijuego de disyuntores (E) para estabilizar el voltaje sin generar chispas.";
            level5.completionMessage = "Has sobrevivido a CECADEC y restaurado el flujo de energía.";
            level5.teacherCount = 2; // 1 hostil + 1 inofensivo (sin cambio respecto a la escena actual)
            level5.returnsToHub = true;

            mission5 = EdUtil.LoadOrCreate<MissionDefinition>(DataFolder + "/Missions/Mission_Level05.asset");
            mission5.id = "mission_cecadec";
            mission5.title = "CECADEC — El Edificio de las Máquinas";
            mission5.summary = "Apaga las 3 terminales anómalas en ambas plantas y escapa por la entrada principal.";
            mission5.objectives = new[]
            {
                new ObjectiveDefinition { id = "shutdown_terminals", description = "Apaga las 3 terminales maestras anómalas (2 en PB, 1 en PA)", hint = "Busca en LAB-IOT, SALA-SRV y LAB-REDES; usa E para el minijuego de voltaje.", targetLabel = "Terminal Maestra" },
                new ObjectiveDefinition { id = "return_library", description = "Usa la llave en la puerta de cristal al fondo oeste del pasillo", hint = "Ya tienes la llave. Ve a la puerta de cristal en el extremo oeste de Planta Baja.", targetLabel = "Salida CECADEC" },
            };
            EditorUtility.SetDirty(mission5);
            level5.mission = mission5;
            EditorUtility.SetDirty(level5);
            EditorUtility.SetDirty(catalog);

            enemy5 = EdUtil.LoadOrCreate<EnemyDefinition>(DataFolder + "/Enemies/Enemy_ProfesorHostil_Nivel5.asset");
            // Plan de balanceo §3.4 (Nivel 5, Medio): ve 12 m con campo de 90°, nota al jugador en 1 s, persigue a 3.3 m/s
            // (antes 4.2: más rápido que el jugador corriendo) y tarda 3.5 s en perderlo. El resto de campos se conserva.
            enemy5.patrolSpeed = 1.8f;
            enemy5.chaseSpeed = 3.3f;
            enemy5.viewDistance = 12f;
            enemy5.fieldOfView = 90f;
            enemy5.awarenessPerSecond = 1.00f;
            enemy5.loseSightSeconds = 3.5f;
            EditorUtility.SetDirty(enemy5);

            noteA = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Cecadec_A.asset");
            noteA.id = "cecadec_note_iot";
            noteA.title = "Bitácora LAB-IOT — Servidores Fantasma";
            noteA.body = "14/Nov/2026 — 23:40\nLas computadoras del CECADEC siguen encendiéndose tras el corte general. En las pantallas se compila un código que nadie escribió.\nEl profesor de redes sigue caminando por el pasillo central como si aún hubiera clases.";
            EditorUtility.SetDirty(noteA);

            noteB = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Cecadec_B.asset");
            noteB.id = "cecadec_note_cds";
            noteB.title = "Registro LAB-CDS (Planta Alta)";
            noteB.body = "15/Nov/2026 — 02:15\nEl tablero de disyuntores no responde. Para apagar cada máquina anómala es necesario estabilizar los 3 pulsos de voltaje en verde.\nCuidado: si fallas la sincronización, saltará una chispa que alertará a los profesores de guardia.";
            EditorUtility.SetDirty(noteB);

            AssetDatabase.SaveAssets();

            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_PostProcess.asset");
            vhsProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_VHS.asset");
            lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(EdUtil.Root + "/Audio/AudioLibrary.asset");

            // Cargar prefabs del kit
            var L = (System.Func<string, GameObject>)AssetDatabase.LoadAssetAtPath<GameObject>;
            K = new Kit
            {
                player = L(KitFolder + "/Player.prefab"),
                teacherHostile = L(EnemyFolder + "/Teacher_Hostile.prefab"),
                teacherHarmless = L(EnemyFolder + "/Teacher_Harmless.prefab"),
                signPlate = L(LibraryKitFolder + "/Sign_Plate.prefab"),
                tableRect = L(LibraryKitFolder + "/Table_Rect.prefab"),
                chair = L(LibraryKitFolder + "/Chair.prefab"),
                whiteboard = L(ClassroomKitFolder + "/Whiteboard.prefab"),
                extinguisher = L(ClassroomKitFolder + "/Extinguisher_Wall.prefab"),
                fixtureLit = L(ClassroomKitFolder + "/Fixture_Lit.prefab"),
                fixtureDead = L(ClassroomKitFolder + "/Fixture_Dead.prefab"),
                cubicleDual = L(CecadecKitFolder + "/CecadecCubicle_Dual.prefab"),
                blueChair = L(CecadecKitFolder + "/Chair_CecadecBlue.prefab"),
                blueBench3 = L(CecadecKitFolder + "/Bench_Blue3Seat.prefab"),
                mahoganyLowTable = L(CecadecKitFolder + "/Table_MahoganyLow.prefab"),
                receptionPodium = L(CecadecKitFolder + "/Reception_Podium.prefab"),
                trashCanGrey = L(CecadecKitFolder + "/TrashCan_Grey.prefab"),
                waterFountain = L(CecadecKitFolder + "/WaterFountain_Wall.prefab"),
                labGlassWall2m = L(CecadecKitFolder + "/LabGlassWall_2m.prefab"),
                labDoorTall = L(CecadecKitFolder + "/LabDoor_Tall.prefab"),
                serverRack = L(CecadecKitFolder + "/Server_Rack.prefab"),
                ambientComputer = L(CecadecKitFolder + "/Computer_Anomalous_Ambient.prefab"),
                objectiveTerminal = L(CecadecKitFolder + "/Terminal_Maestra_Cecadec.prefab"),
                lockerHide = L(LibraryKitFolder + "/Locker_Hide.prefab"),
                note = L(InteractFolder + "/Interactable_Note.prefab")
            };
        }

        static string KitFolder => EdUtil.Root + "/Prefabs/Player";

        static GameObject Inst(GameObject prefab, Transform parent, float x, float y, float z, float yaw = 0f)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static GameObject Box(Transform parent, string name, Vector3 size, string material, Vector3 pos, bool collider = true, Vector2? uv = null, float yaw = 0f, bool furniture = false)
        {
            var go = KitBuilder.Part(parent, name, size, material, Vector3.zero, collider, uv);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            GameObjectUtility.SetStaticEditorFlags(go, Structure);
            if (furniture) go.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
            return go;
        }

        static Transform Group(string name) => new GameObject(name).transform;

        static void BuildScene()
        {
            rng = new System.Random(5025);
            EdUtil.EnsureFolder(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            gWalls = Group("Environment_Walls");
            gFloors = Group("Environment_Floors");
            gCeil = Group("Environment_Ceiling");
            gFurn = Group("Furniture");
            gProps = Group("Props_Narrative");
            gInter = Group("Interactables");
            gLights = Group("Lighting");
            gAudio = Group("Audio");
            gSys = Group("_Systems");
            gEnemies = Group("Enemies");
            gProbes = Group("Probes");
            gHide = Group("HideSpots");

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.065f, 0.080f, 0.072f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.032f;
            RenderSettings.fogColor = new Color(0.040f, 0.055f, 0.045f);
            RenderSettings.reflectionIntensity = 0.65f;

            // Construir pisos y techos
            BuildFloorsAndCeilings();

            // Construir paredes y cancelería real
            BuildWallsAndGlass();

            // Construir escalera principal y fachada exterior
            BuildStaircaseAndFacade();

            // Amueblar salones y pasillo
            DecorateHallwayAndRooms();

            // Puerta de salida y sistemas
            BuildExitDoor();
            BuildSystems();
            BuildPlayer();
            BuildAudio();
            BuildProbes();
            BuildNavMeshAndTeachers();

            Report.Add($"Luminarias (2 pisos): {litCount} encendidas, {deadCount} apagadas, {flickerCount} parpadeantes.");
            Report.Add($"Computadoras que se encienden solas: {ambientCompCount} ambientales + {objectiveTermCount} terminales maestras.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Report.Add("Escena CECADEC de 2 pisos guardada: " + ScenePath);
        }

        static void FloorSlab(string name, float x0, float z0, float x1, float z1, float yTop, string mat = "M_CecadecFloorWhite")
        {
            var go = Box(gFloors, name, new Vector3(x1 - x0, SlabH, z1 - z0), mat, new Vector3((x0 + x1) * 0.5f, yTop - SlabH, (z0 + z1) * 0.5f), true, new Vector2(1.2f, 1.2f));
            go.AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Tile;
        }

        static void CeilingPanel(string name, float x0, float z0, float x1, float z1, float yCeil)
        {
            var go = Box(gCeil, name, new Vector3(x1 - x0, 0.08f, z1 - z0), "M_Ceiling", new Vector3((x0 + x1) * 0.5f, yCeil, (z0 + z1) * 0.5f), false, new Vector2(2f, 2f));
            go.AddComponent<NavMeshIgnore>();
        }

        static void Fixture(float x, float yFloor, float z, float litChance, float flickerChance = 0.22f)
        {
            double roll = rng.NextDouble();
            bool lit = roll < litChance;
            bool flicker = !lit && roll < litChance + flickerChance;
            var go = Inst((lit || flicker) ? K.fixtureLit : K.fixtureDead, gCeil, x, yFloor, z, 0f);
            go.AddComponent<NavMeshIgnore>();
            if (lit || flicker)
            {
                var l = go.GetComponentInChildren<Light>();
                if (l != null) l.intensity *= 0.78f;
                if (flicker && l != null)
                {
                    var fl = go.AddComponent<FlickerLight>();
                    EdUtil.Set(fl, "lightSource", l);
                    var mr = go.GetComponentInChildren<MeshRenderer>();
                    if (mr != null) EdUtil.Set(fl, "panel", mr);
                    EdUtil.Set(fl, "baseIntensity", l.intensity);
                    flickerCount++;
                }
                else litCount++;
            }
            else deadCount++;
        }

        static void BuildFloorsAndCeilings()
        {
            for (int floor = 0; floor <= 1; floor++)
            {
                float y0 = floor * FloorStepY;
                float yCeil = y0 + H;
                string tag = floor == 0 ? "PB" : "PA";

                // 1. Pasillo Central (X: 0..36 m, Z: -1.7..+1.7 m)
                FloorSlab($"Floor_{tag}_PasilloCentral", 0f, -HallHalfW, BuildingLength, HallHalfW, y0, "M_CecadecFloorWhite");
                // Cenefa perimetral beige a ambos lados del pasillo (0.5m)
                Box(gFloors, $"Border_{tag}_S", new Vector3(BuildingLength, 0.005f, 0.50f), "M_CecadecFloorBorder", new Vector3(BuildingLength * 0.5f, y0, -HallHalfW + 0.25f), false);
                Box(gFloors, $"Border_{tag}_N", new Vector3(BuildingLength, 0.005f, 0.50f), "M_CecadecFloorBorder", new Vector3(BuildingLength * 0.5f, y0, HallHalfW - 0.25f), false);
                CeilingPanel($"Ceiling_{tag}_PasilloCentral", 0f, -HallHalfW, BuildingLength, HallHalfW, yCeil);

                // Luminarias del pasillo estilo Biblioteca: ~42% encendidas suaves, ~22% parpadeando, ~36% apagadas
                for (float lx = 3.5f; lx <= 33f; lx += 3.5f) Fixture(lx, y0, 0f, 0.42f, 0.22f);

                // 2. Salones norte y sur
                foreach (var r in Rooms)
                {
                    if (r.floor != floor) continue;
                    string fMat = r.variant == "restroom" ? "M_TileTerracotta" : "M_CecadecFloorWhite";
                    float zStart = r.isNorth ? HallHalfW : ZSouthWall;
                    float zEnd = r.isNorth ? ZNorthWall : -HallHalfW;

                    FloorSlab($"Floor_{tag}_{r.number}", r.x0, zStart, r.x1, zEnd, y0, fMat);
                    CeilingPanel($"Ceiling_{tag}_{r.number}", r.x0, zStart, r.x1, zEnd, yCeil);

                    // Luces dentro del salón: tenues o parpadeando para que brillen las pantallas anómalas
                    Fixture((r.x0 + r.x1) * 0.5f, y0, (zStart + zEnd) * 0.5f, 0.25f, 0.25f);
                }

                // 3. Pasillo / Vestíbulo de Entrada Principal en Planta Baja (frente a las escaleras: X: 15..21 m, Z: +1.7..+8.5 m)
                if (floor == 0)
                {
                    FloorSlab("Floor_PB_PasilloEntrada", 15f, HallHalfW, 21f, ZNorthWall, y0, "M_CecadecFloorWhite");
                    Box(gFloors, "Border_PB_Entrada_W", new Vector3(0.50f, 0.005f, RoomDepth), "M_CecadecFloorBorder", new Vector3(15.25f, y0, (HallHalfW + ZNorthWall) * 0.5f), false);
                    Box(gFloors, "Border_PB_Entrada_E", new Vector3(0.50f, 0.005f, RoomDepth), "M_CecadecFloorBorder", new Vector3(20.75f, y0, (HallHalfW + ZNorthWall) * 0.5f), false);
                    CeilingPanel("Ceiling_PB_PasilloEntrada", 15f, HallHalfW, 21f, ZNorthWall, yCeil);
                    Fixture(18.0f, y0, 5.1f, 0.35f, 0.45f);
                }
            }
        }

        static void BuildWallsAndGlass()
        {
            for (int floor = 0; floor <= 1; floor++)
            {
                float y0 = floor * FloorStepY;
                string tag = floor == 0 ? "PB" : "PA";

                // 1. Muros exteriores perimetrales
                // Muro exterior Norte (Z = +8.5 m, X: 0..36 m) con vano de acceso principal en PB frente a las escaleras (X: 16.5..19.5 m)
                if (floor == 0)
                {
                    Box(gWalls, "ExtWall_N_PB_W", new Vector3(16.5f, H, 0.20f), "M_WallWhite", new Vector3(8.25f, y0, ZNorthWall), true);
                    Box(gWalls, "ExtWall_N_PB_E", new Vector3(16.5f, H, 0.20f), "M_WallWhite", new Vector3(27.75f, y0, ZNorthWall), true);
                    Box(gWalls, "ExtWall_N_PB_Header", new Vector3(3.0f, H - 2.55f, 0.20f), "M_WallWhite", new Vector3(18.0f, y0 + 2.55f, ZNorthWall), true);
                }
                else
                {
                    Box(gWalls, $"ExtWall_N_{tag}", new Vector3(BuildingLength, H, 0.20f), "M_WallWhite", new Vector3(BuildingLength * 0.5f, y0, ZNorthWall), true);
                }
                // Muro exterior Sur (Z = -8.5 m, X: 0..36 m)
                Box(gWalls, $"ExtWall_S_{tag}", new Vector3(BuildingLength, H, 0.20f), "M_WallWhite", new Vector3(BuildingLength * 0.5f, y0, ZSouthWall), true);
                // Muro exterior Este (X = 36 m, Z: -8.5..+8.5 m)
                Box(gWalls, $"ExtWall_E_{tag}", new Vector3(0.20f, H, ZNorthWall - ZSouthWall), "M_WallWhite", new Vector3(BuildingLength, y0, 0f), true);
                // Muro exterior Oeste (X = 0 m, Z: -8.5..+8.5 m): en PB deja el vano del pasillo central (Z: -1.7..+1.7) para la puerta de cristal de salida
                if (floor == 0)
                {
                    Box(gWalls, "ExtWall_W_PB_S", new Vector3(0.20f, H, -HallHalfW - ZSouthWall), "M_WallWhite", new Vector3(0f, y0, (ZSouthWall - HallHalfW) * 0.5f), true);
                    Box(gWalls, "ExtWall_W_PB_N", new Vector3(0.20f, H, ZNorthWall - HallHalfW), "M_WallWhite", new Vector3(0f, y0, (ZNorthWall + HallHalfW) * 0.5f), true);
                    Box(gWalls, "ExtWall_W_PB_Header", new Vector3(0.20f, H - 2.55f, HallHalfW * 2f), "M_WallWhite", new Vector3(0f, y0 + 2.55f, 0f), true);
                }
                else
                {
                    Box(gWalls, $"ExtWall_W_{tag}", new Vector3(0.20f, H, ZNorthWall - ZSouthWall), "M_WallWhite", new Vector3(0f, y0, 0f), true);
                }

                // Choclo negro perimetral
                Box(gWalls, $"Baseboard_ExtN_{tag}", new Vector3(BuildingLength, 0.10f, 0.22f), "M_BlackBaseboard", new Vector3(BuildingLength * 0.5f, y0, ZNorthWall), false);
                Box(gWalls, $"Baseboard_ExtS_{tag}", new Vector3(BuildingLength, 0.10f, 0.22f), "M_BlackBaseboard", new Vector3(BuildingLength * 0.5f, y0, ZSouthWall), false);

                // 2. Muros divisorios entre salones (a lo largo de Z)
                foreach (var r in Rooms)
                {
                    if (r.floor != floor) continue;
                    float zMid = r.isNorth ? (HallHalfW + ZNorthWall) * 0.5f : (-HallHalfW + ZSouthWall) * 0.5f;
                    string wMat = r.variant == "restroom" ? "M_TileCobaltBlue" : "M_WallWhite";
                    Box(gWalls, $"Wall_Div_W_{r.number}_{tag}", new Vector3(0.18f, H, RoomDepth), wMat, new Vector3(r.x0, y0, zMid), true);
                    Box(gWalls, $"Wall_Div_E_{r.number}_{tag}", new Vector3(0.18f, H, RoomDepth), wMat, new Vector3(r.x1, y0, zMid), true);
                }

                // 3. Muros hacia el Pasillo Central (con cancelería de vidrio y puertas totalmente libres)
                // Lado Norte (Z = +1.7 m)
                BuildCorridorWallWithDoors(floor, true, y0);

                // Lado Sur (Z = -1.7 m)
                BuildCorridorWallWithDoors(floor, false, y0);
            }
        }

        static void BuildCorridorWallWithDoors(int floor, bool isNorth, float y0)
        {
            float wallZ = isNorth ? HallHalfW : -HallHalfW;
            string tag = floor == 0 ? "PB" : "PA";
            string side = isNorth ? "Norte" : "Sur";

            // Pared del extremo oeste (X: 0..6 m) cuando no hay salón asignado allí
            if (!(floor == 0 && isNorth))
            {
                string vName = isNorth ? "N" : "S";
                Box(gWalls, $"Wall_Vestibulo_{vName}_{tag}", new Vector3(6f, 2.45f, 0.18f), "M_WallWhite", new Vector3(3f, y0, wallZ), true);
                Box(gWalls, $"Glass_Vestibulo_{vName}_{tag}", new Vector3(5.8f, 0.65f, 0.03f), "M_GlassClear", new Vector3(3f, y0 + 2.50f, wallZ), false);
                Box(gWalls, $"Top_Vestibulo_{vName}_{tag}", new Vector3(6f, H - 3.15f, 0.18f), "M_WallWhite", new Vector3(3f, y0 + 3.15f, wallZ), false);
                Box(gWalls, $"Base_Vestibulo_{vName}_{tag}", new Vector3(6f, 0.10f, 0.20f), "M_BlackBaseboard", new Vector3(3f, y0, wallZ), false);
            }

            // En PB Norte frente a las escaleras (X: 15..21 m): vano abierto del Pasillo de Entrada Principal
            if (floor == 0 && isNorth)
            {
                Box(gWalls, "Entrada_Header_PB", new Vector3(6.0f, H - 2.65f, 0.18f), "M_WallWhite", new Vector3(18.0f, y0 + 2.65f, wallZ), true);
                var eSign = Box(gProps, "EntradaSign_PB", new Vector3(1.5f, 0.28f, 0.02f), "M_CecadecBlue", new Vector3(18.0f, y0 + 2.80f, wallZ - 0.10f), false);
                var eTxt = KitBuilder.Text(eSign.transform, "ENTRADA PRINCIPAL", 0.05f, Color.white, new Vector3(0f, 0.14f, -0.015f));
                eTxt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                eTxt.alignment = TextAlignment.Center;
            }

            // Muros y cancelería para cada salón
            foreach (var r in Rooms)
            {
                if (r.floor != floor || r.isNorth != isNorth) continue;

                float doorW = 1.2f;
                float doorLeft = r.doorX - doorW * 0.5f;
                float doorRight = r.doorX + doorW * 0.5f;

                // Sección izquierda del muro del salón
                float leftLen = doorLeft - r.x0;
                if (leftLen > 0.1f)
                {
                    float leftC = (r.x0 + doorLeft) * 0.5f;
                    if (r.variant == "restroom")
                    {
                        // Sanitarios: muro sólido completo de piso a techo (sin ventanas hacia el pasillo)
                        Box(gWalls, $"Solid_L_{r.number}_{tag}", new Vector3(leftLen, H, 0.18f), "M_WallWhite", new Vector3(leftC, y0, wallZ), true);
                    }
                    else
                    {
                        // Cancelería de vidrio hacia el salón
                        Box(gWalls, $"Knee_L_{r.number}_{tag}", new Vector3(leftLen, 0.95f, 0.18f), "M_WallWhite", new Vector3(leftC, y0, wallZ), true);
                        Box(gWalls, $"Sill_L_{r.number}_{tag}", new Vector3(leftLen, 0.05f, 0.20f), "M_BlackBaseboard", new Vector3(leftC, y0 + 0.95f, wallZ), false);
                        Box(gWalls, $"Glass_L_{r.number}_{tag}", new Vector3(leftLen - 0.04f, 1.50f, 0.03f), "M_GlassClear", new Vector3(leftC, y0 + 1.0f, wallZ), false);
                        Box(gWalls, $"Header_L_{r.number}_{tag}", new Vector3(leftLen, H - 2.50f, 0.18f), "M_WallWhite", new Vector3(leftC, y0 + 2.50f, wallZ), true);
                    }
                    Box(gWalls, $"Base_L_{r.number}_{tag}", new Vector3(leftLen, 0.10f, 0.20f), "M_BlackBaseboard", new Vector3(leftC, y0, wallZ), false);

                    // Franja institucional de vinil sobre el vidrio
                    if (r.variant != "restroom")
                    {
                        var bRoot = new GameObject($"Vinyl_{r.number}").transform;
                        bRoot.SetParent(gProps, false);
                        bRoot.position = new Vector3(leftC, y0 + 2.10f, wallZ + (isNorth ? -0.095f : 0.095f));
                        bRoot.rotation = Quaternion.Euler(0f, isNorth ? 180f : 0f, 0f);
                        KitBuilder.Part(bRoot, "WhiteBand", new Vector3(Mathf.Min(leftLen - 0.1f, 1.8f), 0.20f, 0.008f), "M_WallWhite", Vector3.zero, false);
                        KitBuilder.Part(bRoot, "NavyBand", new Vector3(Mathf.Min(leftLen - 0.1f, 1.8f), 0.04f, 0.010f), "M_UtezNavy", new Vector3(0f, -0.08f, 0.002f), false);
                        var tm = KitBuilder.Text(bRoot, r.bannerTitle, 0.026f, new Color(0.1f, 0.15f, 0.25f), new Vector3(0f, 0.04f, 0.006f));
                        tm.alignment = TextAlignment.Center;
                    }
                }

                // VANO DE LA PUERTA (doorLeft .. doorRight): 100% LIMPIO
                // Marco de puerta de aluminio negro
                Box(gWalls, $"Jamb_L_{r.number}_{tag}", new Vector3(0.06f, 2.50f, 0.20f), "M_BlackBaseboard", new Vector3(doorLeft + 0.03f, y0, wallZ), true);
                Box(gWalls, $"Jamb_R_{r.number}_{tag}", new Vector3(0.06f, 2.50f, 0.20f), "M_BlackBaseboard", new Vector3(doorRight - 0.03f, y0, wallZ), true);
                Box(gWalls, $"Transom_{r.number}_{tag}", new Vector3(doorW, 0.05f, 0.20f), "M_BlackBaseboard", new Vector3(r.doorX, y0 + 2.50f, wallZ), true);
                Box(gWalls, $"DoorHeader_{r.number}_{tag}", new Vector3(doorW, H - 2.55f, 0.18f), "M_WallWhite", new Vector3(r.doorX, y0 + 2.55f, wallZ), true);

                // Hoja de puerta abatida hacia adentro a 90° contra la pared interior (SIN collider)
                float leafZ = wallZ + (isNorth ? 0.45f : -0.45f);
                var leaf = KitBuilder.Part(gWalls, $"OpenDoorLeaf_{r.number}", new Vector3(0.04f, 2.40f, 0.90f), "M_BlackBaseboard", new Vector3(doorLeft + 0.05f, y0, leafZ), false);
                KitBuilder.Part(leaf.transform, "GlassPane", new Vector3(0.02f, 1.20f, 0.75f), "M_GlassClear", new Vector3(0f, 1.15f, 0f), false);
                KitBuilder.Part(leaf.transform, "WhitePanel", new Vector3(0.02f, 0.95f, 0.75f), "M_WallWhite", new Vector3(0f, 0.05f, 0f), false);

                // Rótulo con el número/nombre del aula SOBRE el dintel de la puerta (sin colisión)
                var plate = Inst(K.signPlate, gProps, r.doorX, y0 + 2.70f, wallZ + (isNorth ? -0.10f : 0.10f), isNorth ? 180f : 0f);
                if (plate != null)
                {
                    var tm = plate.GetComponentInChildren<TextMesh>();
                    if (tm != null) tm.text = r.number;
                    // Asegurar que no tenga colliders
                    foreach (var col in plate.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(col);
                }

                // Sección derecha del muro del salón
                float rightLen = r.x1 - doorRight;
                if (rightLen > 0.1f)
                {
                    float rightC = (doorRight + r.x1) * 0.5f;
                    if (r.variant == "restroom")
                    {
                        Box(gWalls, $"Solid_R_{r.number}_{tag}", new Vector3(rightLen, H, 0.18f), "M_WallWhite", new Vector3(rightC, y0, wallZ), true);
                    }
                    else
                    {
                        Box(gWalls, $"Knee_R_{r.number}_{tag}", new Vector3(rightLen, 0.95f, 0.18f), "M_WallWhite", new Vector3(rightC, y0, wallZ), true);
                        Box(gWalls, $"Sill_R_{r.number}_{tag}", new Vector3(rightLen, 0.05f, 0.20f), "M_BlackBaseboard", new Vector3(rightC, y0 + 0.95f, wallZ), false);
                        Box(gWalls, $"Glass_R_{r.number}_{tag}", new Vector3(rightLen - 0.04f, 1.50f, 0.03f), "M_GlassClear", new Vector3(rightC, y0 + 1.0f, wallZ), false);
                        Box(gWalls, $"Header_R_{r.number}_{tag}", new Vector3(rightLen, H - 2.50f, 0.18f), "M_WallWhite", new Vector3(rightC, y0 + 2.50f, wallZ), true);
                    }
                    Box(gWalls, $"Base_R_{r.number}_{tag}", new Vector3(rightLen, 0.10f, 0.20f), "M_BlackBaseboard", new Vector3(rightC, y0, wallZ), false);
                }
            }

            // Cubo de Escalera Principal en el lado Sur (X: 14..22 m)
            if (!isNorth)
            {
                // Vano completo de 7.6 m de ancho abierto (X: 14.2 a 21.8 m) para ambos tiros de escalera
                Box(gWalls, $"Stair_Header_{tag}", new Vector3(7.6f, H - 2.65f, 0.18f), "M_WallWhite", new Vector3(18.0f, y0 + 2.65f, wallZ), true);

                // Letrero «ESCALERA A PLANTA ALTA / BAJA»
                var stSign = Box(gProps, $"StairSign_{tag}", new Vector3(1.4f, 0.28f, 0.02f), "M_CecadecBlue", new Vector3(18.0f, y0 + 2.80f, wallZ + 0.10f), false);
                var sText = KitBuilder.Text(stSign.transform, floor == 0 ? "ESCALERA · PLANTA ALTA" : "ESCALERA · PLANTA BAJA", 0.05f, Color.white, new Vector3(0f, 0.14f, 0.015f));
                sText.alignment = TextAlignment.Center;
            }

            // Muro al fondo del pasillo (X = 33..36 m)
            float endLen = 3.0f;
            float endC = 34.5f;
            Box(gWalls, $"Wall_End_{side}_{tag}", new Vector3(endLen, H, 0.18f), "M_WallWhite", new Vector3(endC, y0, wallZ), true);
            Box(gWalls, $"Base_End_{side}_{tag}", new Vector3(endLen, 0.10f, 0.20f), "M_BlackBaseboard", new Vector3(endC, y0, wallZ), false);
        }

        static void BuildStaircaseAndFacade()
        {
            // 1. Fachada exterior de CECADEC al Norte del Pasillo de Entrada (X: 18 m, Z > +8.5 m)
            var ext = new GameObject("Cecadec_ExteriorFacade").transform;
            ext.SetParent(gProps, false);
            // Explanada de concreto y rampa azul frente a la entrada
            Box(ext, "ExteriorSidewalk", new Vector3(7.0f, 0.20f, 7.5f), "M_StairTreadGrey", new Vector3(18.0f, -0.20f, ZNorthWall + 3.8f), false);
            Box(ext, "BlueAccessRamp", new Vector3(1.8f, 0.08f, 3.0f), "M_CecadecBlue", new Vector3(16.8f, -0.04f, ZNorthWall + 2.0f), false);
            // Columnas exteriores de estuco crema y faldón terracota
            Box(ext, "PillarCreamL", new Vector3(0.85f, FloorStepY + H, 0.95f), "M_FacadeStuccoCream", new Vector3(16.0f, 0f, ZNorthWall + 0.35f), false);
            Box(ext, "PillarCreamR", new Vector3(0.85f, FloorStepY + H, 0.95f), "M_FacadeStuccoCream", new Vector3(20.0f, 0f, ZNorthWall + 0.35f), false);
            Box(ext, "TerracottaHeader", new Vector3(5.2f, 1.15f, 0.65f), "M_FacadeTerracotta", new Vector3(18.0f, 2.65f, ZNorthWall + 0.30f), false);
            KitBuilder.Text(ext, "CECADEC · UTEZ", 0.20f, Color.white, new Vector3(18.0f, 3.2f, ZNorthWall + 0.66f)).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            // Cielo nocturno azulado y Luna visibles a través de las puertas de cristal y ventanales (estilo Biblioteca)
            Box(ext, "NightSky_West", new Vector3(0.1f, 14f, 24f), "M_NightSky", new Vector3(-7.5f, -1f, 0f), false);
            Box(ext, "NightSky_North", new Vector3(24f, 14f, 0.1f), "M_NightSky", new Vector3(18f, -1f, ZNorthWall + 9.5f), false);
            Box(ext, "NightSky_South", new Vector3(24f, 14f, 0.1f), "M_NightSky", new Vector3(18f, -1f, ZSouthWall - 9.5f), false);
            foreach (var moonPos in new[] { new Vector3(-7.2f, 2.8f, 0.4f), new Vector3(18.5f, 3.4f, ZNorthWall + 9.2f) })
            {
                var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                moon.name = "Moon";
                UnityEngine.Object.DestroyImmediate(moon.GetComponent<Collider>());
                moon.transform.SetParent(ext, false);
                moon.transform.position = moonPos;
                moon.transform.localScale = Vector3.one * 1.15f;
                moon.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Get("M_Moon");
                moon.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // 2. Escalera Principal de 2 Tiros con Descanso (X: 14..22 m, Z: -1.7..-8.5 m)
            var root = new GameObject("Stairwell_Principal").transform;
            root.SetParent(gFloors, false);

            float x0 = 14f, x1 = 22f;
            float zHall = -HallHalfW; // -1.7 m
            float zBack = ZSouthWall;  // -8.5 m
            float midLandingZ = -6.2f;
            float midY = FloorStepY * 0.5f; // 1.8 m

            // Piso del descanso en PB y techo en PA
            FloorSlab("Stair_Floor_PB", x0, zBack, x1, zHall, 0f, "M_CecadecFloorBorder");
            CeilingPanel("Stair_Ceiling_PA", x0, zBack, x1, zHall, FloorStepY + H);

            // Muros perimetrales del cubo de escalera
            Box(gWalls, "Stair_Wall_W", new Vector3(0.20f, FloorStepY + H, RoomDepth), "M_WallWhite", new Vector3(x0, 0f, (zHall + zBack) * 0.5f), true);
            Box(gWalls, "Stair_Wall_E", new Vector3(0.20f, FloorStepY + H, RoomDepth), "M_WallWhite", new Vector3(x1, 0f, (zHall + zBack) * 0.5f), true);
            // Gran ventanal al exterior en el muro sur del descanso
            Box(gWalls, "Stair_WindowGlass", new Vector3(7.2f, 2.8f, 0.04f), "M_GlassClear", new Vector3(18f, midY + 0.4f, zBack + 0.10f), false);
            Box(gWalls, "Stair_WindowFrame", new Vector3(7.4f, 2.9f, 0.08f), "M_BlackBaseboard", new Vector3(18f, midY + 0.4f, zBack + 0.10f), true);

            // Descanso intermedio a Y = 1.8 m (Z: -6.2m a -8.4m, X: 14.2m a 21.8m)
            FloorSlab("Stair_Landing_Mid", 14.2f, zBack + 0.10f, 21.8f, midLandingZ, midY, "M_CecadecFloorBorder");

            // Divisor central / ojo de escalera en X = 18.0 m
            Box(root, "Stair_CenterDivider", new Vector3(0.18f, midY + 0.95f, Mathf.Abs(midLandingZ - zHall)), "M_WallWhite", new Vector3(18.0f, midY * 0.5f, (zHall + midLandingZ) * 0.5f), true);
            Box(root, "Stair_CenterHandrail", new Vector3(0.08f, 0.08f, Mathf.Abs(midLandingZ - zHall)), "M_HandrailRed", new Vector3(18.0f, midY + 1.05f, (zHall + midLandingZ) * 0.5f), false);

            float flightW = 3.35f;
            float flight1CenterX = 16.1f;
            float flight2CenterX = 19.9f;
            float rampRunZ = Mathf.Abs(midLandingZ - (zHall - 0.25f)); // 4.25 m
            float rampLen = Mathf.Sqrt(rampRunZ * rampRunZ + midY * midY);
            float pitchDeg = Mathf.Atan2(midY, rampRunZ) * Mathf.Rad2Deg; // 22.9°

            // --- TRAMO 1 (OESTE): Sube de PB (Y=0, Z=-1.95m) hacia el Sur hasta el Descanso (Y=1.8m, Z=-6.2m) ---
            // En Unity (+Z = Norte), una rotación positiva en X (+pitchDeg) inclina +Z hacia abajo y -Z hacia arriba.
            var r1Go = new GameObject("Stair_Flight1_Ramp");
            r1Go.transform.SetParent(root, false);
            r1Go.transform.position = new Vector3(flight1CenterX, (0f + midY) * 0.5f - 0.06f, (zHall - 0.25f + midLandingZ) * 0.5f);
            r1Go.transform.rotation = Quaternion.Euler(pitchDeg, 0f, 0f);
            var col1 = r1Go.AddComponent<BoxCollider>();
            col1.size = new Vector3(flightW, 0.12f, rampLen);
            r1Go.AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Tile;

            // --- TRAMO 2 (ESTE): Sube del Descanso (Y=1.8m, Z=-6.2m) hacia el Norte hasta Planta Alta (Y=3.6m, Z=-1.95m) ---
            // Una rotación negativa en X (-pitchDeg) inclina +Z (Norte) hacia arriba y -Z (Sur) hacia abajo.
            var r2Go = new GameObject("Stair_Flight2_Ramp");
            r2Go.transform.SetParent(root, false);
            r2Go.transform.position = new Vector3(flight2CenterX, (midY + FloorStepY) * 0.5f - 0.06f, (midLandingZ + zHall - 0.25f) * 0.5f);
            r2Go.transform.rotation = Quaternion.Euler(-pitchDeg, 0f, 0f);
            var col2 = r2Go.AddComponent<BoxCollider>();
            col2.size = new Vector3(flightW, 0.12f, rampLen);
            r2Go.AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Tile;

            // Conector horizontal de piso en Planta Alta frente al Tramo 2 (Y = 3.6m) para desembarco directo
            FloorSlab("PA_Stair_LandingPad", 18.2f, zHall - 0.30f, 21.8f, zHall, FloorStepY, "M_CecadecFloorBorder");

            // Escalones visuales con huella gris y contrahuella blanca (sin collider para tránsito 100% suave)
            var stepsGo = new GameObject("Stair_StepsVisual");
            stepsGo.transform.SetParent(root, false);
            stepsGo.AddComponent<NavMeshIgnore>();

            int numSteps = 11;
            float stepDz = (midLandingZ - (zHall - 0.25f)) / numSteps;
            float stepDy = midY / numSteps;
            for (int s = 0; s < numSteps; s++)
            {
                // Escalones Tramo 1 (sube al sur)
                float sy1 = s * stepDy;
                float sz1 = (zHall - 0.25f) + (s + 0.5f) * stepDz;
                Box(stepsGo.transform, $"F1_Tread_{s}", new Vector3(flightW, 0.04f, Mathf.Abs(stepDz) + 0.04f), "M_StairTreadGrey", new Vector3(flight1CenterX, sy1 + stepDy - 0.02f, sz1), false);
                Box(stepsGo.transform, $"F1_Riser_{s}", new Vector3(flightW, stepDy, 0.03f), "M_WallWhite", new Vector3(flight1CenterX, sy1, sz1), false);

                // Escalones Tramo 2 (sube al norte)
                float sy2 = midY + s * stepDy;
                float sz2 = midLandingZ - (s + 0.5f) * stepDz;
                Box(stepsGo.transform, $"F2_Tread_{s}", new Vector3(flightW, 0.04f, Mathf.Abs(stepDz) + 0.04f), "M_StairTreadGrey", new Vector3(flight2CenterX, sy2 + stepDy - 0.02f, sz2), false);
                Box(stepsGo.transform, $"F2_Riser_{s}", new Vector3(flightW, stepDy, 0.03f), "M_WallWhite", new Vector3(flight2CenterX, sy2, sz2), false);
            }

            // Barandal de seguridad en Planta Alta ÚNICAMENTE sobre el Tramo 1 (Oeste) para evitar caídas hacia PB
            // El Tramo 2 (Este) queda 100% abierto y despejado para que el jugador y el profesor salgan directo al pasillo
            Box(gWalls, "PA_StairGuardrail_West", new Vector3(3.8f, 1.05f, 0.12f), "M_WallWhite", new Vector3(16.0f, FloorStepY, zHall - 0.10f), true);
            Box(gWalls, "PA_StairHandrail_West", new Vector3(3.8f, 0.06f, 0.06f), "M_HandrailRed", new Vector3(16.0f, FloorStepY + 1.05f, zHall - 0.10f), false);
        }

        static void DecorateHallwayAndRooms()
        {
            // 1. Decoración del Pasillo de Entrada Principal (frente a las escaleras: X: 15..21 m, Z: +1.7..+8.5 m) y Pasillo Central
            // Bancas de espera azules y mesita caoba sobre el muro oeste del vestíbulo de entrada
            Inst(K.blueBench3, gFurn, 15.65f, 0f, 4.2f, 90f);
            Inst(K.mahoganyLowTable, gFurn, 15.65f, 0f, 6.0f, 90f);
            // Mostrador de recepción/vigilancia sobre el lado este del pasillo de entrada (mirando hacia el pasillo -X)
            var pod = Inst(K.receptionPodium, gFurn, 20.30f, 0f, 4.5f, 270f);
            SpawnAmbientComputer(new Vector3(20.30f, 0.77f, 4.5f), 270f, true);
            MakeHideSpot(pod, new Vector3(20.30f, 0f, 4.5f), 270f, new Vector3(19.50f, 0f, 4.5f), 0.55f, "Esconderse tras el módulo de recepción", 95f);
            // Bebedero y extintor en el pasillo de entrada / pasillo central
            Inst(K.waterFountain, gProps, 15.14f, 0f, 2.4f, 90f);
            Inst(K.extinguisher, gProps, 20.86f, 0f, 2.4f, 270f);
            // Botes de reciclaje junto a la entrada
            Inst(K.trashCanGrey, gFurn, 20.45f, 0f, 7.2f, 0f);
            Inst(K.trashCanGrey, gFurn, 20.45f, 0f, 6.6f, 0f);

            // Mural institucional azul «UTEZ · TERRITORIO DE CALIDAD» en el pasillo central
            var mural = Box(gProps, "Mural_UTEZ", new Vector3(2.6f, 1.2f, 0.03f), "M_UtezNavy", new Vector3(12.5f, 1.7f, HallHalfW - 0.08f), false);
            var mText = KitBuilder.Text(mural.transform, "UTEZ\nTERRITORIO DE CALIDAD\nCECADEC", 0.09f, Color.white, new Vector3(0f, 0.15f, 0.02f));
            mText.alignment = TextAlignment.Center;

            // Bancas adicionales en pasillo
            Inst(K.blueBench3, gFurn, 4.5f, 0f, -HallHalfW + 0.40f, 0f);
            Inst(K.blueBench3, gFurn, 21.0f, FloorStepY, HallHalfW - 0.40f, 180f);
            Inst(K.blueBench3, gFurn, 8.5f, FloorStepY, -HallHalfW + 0.40f, 0f);

            // En Planta Alta al fondo del pasillo (X = 33.5 m): escritorio ejecutivo negro
            var deskPA = Box(gFurn, "ExecutiveDesk_PA", new Vector3(1.6f, 0.76f, 0.8f), "M_BlackBaseboard", new Vector3(33.5f, FloorStepY, 0f), true);
            Inst(K.blueChair, gFurn, 34.4f, FloorStepY, 0f, 180f);

            // 2. Amueblado detallado de cada salón
            foreach (var r in Rooms)
            {
                // PIZARRÓN BLANCO MONTADO EN LA PARED DEL FONDO (no aplica para sanitarios)
                if (r.variant != "restroom")
                {
                    float boardZ = r.BackWallZ + (r.isNorth ? -0.06f : 0.06f);
                    float boardYaw = r.isNorth ? 180f : 0f;
                    var wb = Inst(K.whiteboard, gFurn, (r.x0 + r.x1) * 0.5f, r.Y0, boardZ, boardYaw);
                    if (wb != null)
                    {
                        wb.name = $"Whiteboard_{r.number}";
                        var txt = KitBuilder.Text(wb.transform, r.board, 0.15f, new Color(0.05f, 0.20f, 0.12f), new Vector3(0f, 1.58f, 0.045f));
                        txt.alignment = TextAlignment.Center;
                    }
                }

                // Amueblar según variante
                switch (r.variant)
                {
                    case "comp_lab":
                        // Cubículos bien espaciados según el ancho del salón (1 al centro en salones de 6 m, 2 laterales en salones de 9+ m)
                        float cx = (r.x0 + r.x1) * 0.5f;
                        if (r.x1 - r.x0 <= 6.5f)
                        {
                            SpawnMahoganyCubicle(r, cx, 3.8f);
                        }
                        else
                        {
                            SpawnMahoganyCubicle(r, cx - 2.35f, 3.6f);
                            SpawnMahoganyCubicle(r, cx + 2.35f, 3.6f);
                        }

                        // Si tiene terminal objetivo maestra: escritorio maestro al fondo del salón
                        if (r.hasObjectiveTerminal)
                        {
                            float termZ = r.isNorth ? HallHalfW + 5.6f : -HallHalfW - 5.6f;
                            var hDesk = Inst(K.tableRect, gFurn, cx, r.Y0, termZ, r.isNorth ? 0f : 180f);
                            Vector3 tPos = new Vector3(cx, r.Y0 + 0.75f, termZ);
                            var termGo = Inst(K.objectiveTerminal, gInter, tPos.x, tPos.y, tPos.z, r.isNorth ? 180f : 0f);
                            termGo.name = "Terminal_Maestra_" + r.number;
                            AttachCameraReveal(termGo, 0.85f);
                            ObjectiveTerminalPositions.Add((r.terminalLabel, new Vector3(cx, r.Y0, termZ)));
                            objectiveTermCount++;

                            float hideYaw = r.isNorth ? 180f : 0f;
                            Vector3 hideExit = hDesk.transform.position + (r.isNorth ? Vector3.back : Vector3.forward) * 0.95f;
                            MakeHideSpot(hDesk, hDesk.transform.position, hideYaw, hideExit, 0.5f, "Esconderse bajo el escritorio", 95f);
                        }
                        break;

                    case "server_room":
                        // Racks de servidores laterales con amplio pasillo central
                        float sx = (r.x0 + r.x1) * 0.5f;
                        foreach (float rx in new[] { r.x0 + 1.6f, r.x1 - 1.6f })
                        {
                            Inst(K.serverRack, gFurn, rx, r.Y0, r.isNorth ? HallHalfW + 2.8f : -HallHalfW - 2.8f, 0f);
                            Inst(K.serverRack, gFurn, rx, r.Y0, r.isNorth ? HallHalfW + 5.0f : -HallHalfW - 5.0f, 180f);
                        }
                        if (r.hasObjectiveTerminal)
                        {
                            float termZ = r.isNorth ? HallHalfW + 4.8f : -HallHalfW - 4.8f;
                            Inst(K.tableRect, gFurn, sx, r.Y0, termZ, r.isNorth ? 0f : 180f);
                            Vector3 tPos = new Vector3(sx, r.Y0 + 0.75f, termZ);
                            var termGo = Inst(K.objectiveTerminal, gInter, tPos.x, tPos.y, tPos.z, r.isNorth ? 180f : 0f);
                            termGo.name = "Terminal_Maestra_" + r.number;
                            AttachCameraReveal(termGo, 0.85f);
                            ObjectiveTerminalPositions.Add((r.terminalLabel, new Vector3(sx, r.Y0, termZ)));
                            objectiveTermCount++;
                        }
                        break;

                    case "restroom":
                        // Baños privados: puerta despejada, lavabos y espejo sobre el muro lateral Este (r.x1), y 2 cubículos al fondo
                        float sinkX = r.x1 - 0.42f;
                        float sinkCenterZ = -HallHalfW - 2.35f;
                        // Espejo con marco metálico en muro Este
                        Box(gProps, "MirrorFrame_Restroom", new Vector3(0.04f, 1.06f, 2.66f), "M_BlackBaseboard", new Vector3(r.x1 - 0.12f, r.Y0 + 1.22f, sinkCenterZ), false);
                        Box(gProps, "Mirror_Restroom", new Vector3(0.05f, 0.94f, 2.54f), "M_Mirror", new Vector3(r.x1 - 0.13f, r.Y0 + 1.22f, sinkCenterZ), false);
                        // Barra de lavabos pegada al muro Este (deja 100% libre la entrada del baño)
                        Box(gFurn, "SinkCounter", new Vector3(0.62f, 0.80f, 2.70f), "M_CounterTop", new Vector3(sinkX, r.Y0, sinkCenterZ), true);
                        foreach (float szOff in new[] { -0.70f, 0.70f })
                        {
                            // Ovalín blanco y grifo metálico
                            Box(gFurn, "SinkBasin", new Vector3(0.40f, 0.06f, 0.55f), "M_WallWhite", new Vector3(sinkX, r.Y0 + 0.80f, sinkCenterZ + szOff), false);
                            Box(gFurn, "SinkFaucet", new Vector3(0.05f, 0.16f, 0.05f), "M_StairTreadGrey", new Vector3(r.x1 - 0.22f, r.Y0 + 0.82f, sinkCenterZ + szOff), false);
                            Box(gFurn, "SinkSpout", new Vector3(0.14f, 0.04f, 0.04f), "M_StairTreadGrey", new Vector3(r.x1 - 0.28f, r.Y0 + 0.95f, sinkCenterZ + szOff), false);
                        }
                        // Secador de manos en pared Oeste del baño
                        Box(gProps, "HandDryer", new Vector3(0.18f, 0.28f, 0.24f), "M_WallWhite", new Vector3(r.x0 + 0.16f, r.Y0 + 1.15f, -HallHalfW - 2.0f), false);

                        // 2 cubículos de sanitario reales al fondo (ZSouthWall) con puerta entreabierta hacia el pasillo del baño
                        foreach (float stX in new[] { r.x0 + 2.0f, r.x1 - 2.0f })
                        {
                            float stallZ0 = ZSouthWall + 0.15f;
                            float stallW = 1.40f;
                            float stallD = 1.55f;
                            // Mamparas divisorias izquierda y derecha
                            Box(gFurn, "StallPartition_L", new Vector3(0.06f, 2.00f, stallD), "M_MetalCream", new Vector3(stX - stallW * 0.5f, r.Y0, stallZ0 + stallD * 0.5f), true);
                            Box(gFurn, "StallPartition_R", new Vector3(0.06f, 2.00f, stallD), "M_MetalCream", new Vector3(stX + stallW * 0.5f, r.Y0, stallZ0 + stallD * 0.5f), true);
                            // Dintel y puerta entreabierta hacia adentro para poder asomarse (sin bloquear la vista)
                            Box(gFurn, "StallDoorAjar", new Vector3(0.75f, 1.85f, 0.05f), "M_MetalCream", new Vector3(stX - 0.42f, r.Y0 + 0.12f, stallZ0 + stallD - 0.28f), false, null, 58f);
                            // Inodoro blanco (base + taza + tanque)
                            Box(gFurn, "ToiletBase", new Vector3(0.36f, 0.36f, 0.48f), "M_WallWhite", new Vector3(stX, r.Y0, stallZ0 + 0.38f), false);
                            Box(gFurn, "ToiletSeat", new Vector3(0.42f, 0.06f, 0.48f), "M_WallWhite", new Vector3(stX, r.Y0 + 0.36f, stallZ0 + 0.40f), false);
                            Box(gFurn, "ToiletTank", new Vector3(0.44f, 0.40f, 0.20f), "M_WallWhite", new Vector3(stX, r.Y0 + 0.38f, stallZ0 + 0.16f), false);
                            // Escondite dentro del cubículo mirando hacia afuera por la puerta entreabierta
                            var hideAnchor = new GameObject("HideStall_" + stX.ToString("0.0"));
                            hideAnchor.transform.SetParent(gHide, false);
                            hideAnchor.transform.position = new Vector3(stX + 0.15f, r.Y0, stallZ0 + 0.90f);
                            AddBoxCollider(hideAnchor, new Vector3(0.95f, 1.4f, 0.95f), new Vector3(0f, 0.7f, 0f));
                            MakeHideSpot(hideAnchor, new Vector3(stX + 0.15f, r.Y0, stallZ0 + 0.90f), 0f, new Vector3(stX + 0.25f, r.Y0, stallZ0 + 2.05f), 0.95f, "Esconderse en el cubículo", 95f);
                        }
                        break;

                    case "robotics_lego":
                        // Club de robótica LEGO IEEE: calcomanías en cancelería y mesas con prototipos
                        float robX = (r.x0 + r.x1) * 0.5f;
                        Inst(K.tableRect, gFurn, robX - 1.8f, r.Y0, -HallHalfW - 3.5f, 0f);
                        Inst(K.tableRect, gFurn, robX + 1.8f, r.Y0, -HallHalfW - 3.5f, 0f);
                        Inst(K.blueChair, gFurn, robX - 1.8f, r.Y0, -HallHalfW - 4.1f, 0f);
                        Inst(K.blueChair, gFurn, robX + 1.8f, r.Y0, -HallHalfW - 4.1f, 0f);
                        SpawnAmbientComputer(new Vector3(robX - 1.8f, r.Y0 + 0.75f, -HallHalfW - 3.5f), 0f);
                        break;

                    case "office":
                        // Coordinación / Sala de Maestros: escritorios, sillones y notas
                        float offX = (r.x0 + r.x1) * 0.5f;
                        var oDesk = Inst(K.tableRect, gFurn, offX, r.Y0, r.isNorth ? HallHalfW + 3.5f : -HallHalfW - 3.5f, 0f);
                        Inst(K.blueChair, gFurn, offX, r.Y0, r.isNorth ? HallHalfW + 4.2f : -HallHalfW - 4.2f, r.isNorth ? 180f : 0f);
                        SpawnAmbientComputer(new Vector3(offX, r.Y0 + 0.75f, r.isNorth ? HallHalfW + 3.5f : -HallHalfW - 3.5f), 0f);
                        float offHideYaw = r.isNorth ? 180f : 0f;
                        Vector3 offExit = oDesk.transform.position + (r.isNorth ? Vector3.back : Vector3.forward) * 0.90f;
                        MakeHideSpot(oDesk, oDesk.transform.position, offHideYaw, offExit, 0.5f, "Esconderse bajo el escritorio", 95f);

                        // Nota de lore
                        if (r.floor == 0 && noteA != null) PlaceNote(noteA, new Vector3(offX + 0.4f, r.Y0 + 0.76f, r.isNorth ? HallHalfW + 3.5f : -HallHalfW - 3.5f), 15f);
                        else if (r.floor == 1 && noteB != null) PlaceNote(noteB, new Vector3(offX + 0.4f, r.Y0 + 0.76f, r.isNorth ? HallHalfW + 3.5f : -HallHalfW - 3.5f), -20f);
                        break;
                }
            }
        }

        static void SpawnMahoganyCubicle(Room r, float cx, float distFromHall)
        {
            float cz = r.isNorth ? HallHalfW + distFromHall : -HallHalfW - distFromHall;
            float cyaw = r.isNorth ? 0f : 180f;
            Inst(K.cubicleDual, gFurn, cx, r.Y0, cz, cyaw);
            // Sillas
            float chairZ = r.isNorth ? cz + 0.75f : cz - 0.75f;
            Inst(K.blueChair, gFurn, cx - 0.55f, r.Y0, chairZ, cyaw + 180f);
            Inst(K.blueChair, gFurn, cx + 0.55f, r.Y0, chairZ, cyaw + 180f);
            // Computadoras sobre el escritorio
            SpawnAmbientComputer(new Vector3(cx - 0.55f, r.Y0 + 0.75f, cz), cyaw);
            SpawnAmbientComputer(new Vector3(cx + 0.55f, r.Y0 + 0.75f, cz), cyaw);
        }

        static void SpawnAmbientComputer(Vector3 pos, float yaw, bool startsOn = false)
        {
            var comp = Inst(K.ambientComputer, gFurn, pos.x, pos.y, pos.z, yaw);
            if (comp != null)
            {
                var term = comp.GetComponent<AnomalousTerminal>();
                if (term != null) EdUtil.Set(term, "startsTurnedOn", startsOn);
                ambientCompCount++;
            }
        }

        static HideSpot MakeHideSpot(GameObject host, Vector3 hidePos, float yaw, Vector3 exitPos, float cameraHeight, string prompt, float lookRange)
        {
            var hp = new GameObject("HidePoint");
            hp.transform.SetParent(host.transform, true);
            hp.transform.position = hidePos;
            hp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var ep = new GameObject("ExitPoint");
            ep.transform.SetParent(host.transform, true);
            ep.transform.position = exitPos;

            var spot = host.AddComponent<HideSpot>();
            EdUtil.Set(spot, "hidePoint", hp.transform);
            EdUtil.Set(spot, "exitPoint", ep.transform);
            EdUtil.Set(spot, "cameraHeight", cameraHeight);
            EdUtil.Set(spot, "lookRange", lookRange);
            EdUtil.Set(spot, "prompt", prompt);
            return spot;
        }

        static void AttachCameraReveal(GameObject go, float auraSize)
        {
            if (go == null) return;
            var reveal = go.AddComponent<CameraRevealable>();
            EdUtil.Set(reveal, "auraMaterial", MaterialFactory.Get("M_CameraAura"));
            EdUtil.Set(reveal, "auraSize", auraSize);
        }

        static void PlaceNote(NoteDefinition note, Vector3 pos, float yaw)
        {
            var go = Inst(K.note, gProps, pos.x, pos.y, pos.z, yaw);
            if (go != null)
            {
                var rn = go.GetComponent<ReadableNote>();
                if (rn != null) EdUtil.Set(rn, "note", note);
            }
        }

        static void BuildExitDoor()
        {
            var group = new GameObject("Exit_Door_System").transform;
            group.SetParent(gInter, false);

            // Puertas de cristal fijas en el vestíbulo de entrada (Norte, Z = +8.5 m, frente a las escaleras) donde respawnea el jugador
            var mainEnt = new GameObject("EntranceGlassDoors_Fixed");
            mainEnt.transform.SetParent(gWalls, false);
            mainEnt.transform.position = new Vector3(18.0f, 0f, ZNorthWall - 0.06f);
            AddBoxCollider(mainEnt, new Vector3(3.0f, 2.55f, 0.14f), new Vector3(0f, 1.275f, 0f));
            KitBuilder.Part(mainEnt.transform, "Frame_L", new Vector3(0.10f, 2.55f, 0.12f), "M_BlackBaseboard", new Vector3(-1.45f, 0f, 0f), false);
            KitBuilder.Part(mainEnt.transform, "Frame_R", new Vector3(0.10f, 2.55f, 0.12f), "M_BlackBaseboard", new Vector3(1.45f, 0f, 0f), false);
            KitBuilder.Part(mainEnt.transform, "Frame_Top", new Vector3(3.0f, 0.10f, 0.12f), "M_BlackBaseboard", new Vector3(0f, 2.45f, 0f), false);
            KitBuilder.Part(mainEnt.transform, "Frame_Bot", new Vector3(3.0f, 0.10f, 0.12f), "M_BlackBaseboard", new Vector3(0f, 0f, 0f), false);
            KitBuilder.Part(mainEnt.transform, "CenterMullion", new Vector3(0.06f, 2.35f, 0.10f), "M_BlackBaseboard", new Vector3(0f, 0.10f, 0f), false);
            KitBuilder.Part(mainEnt.transform, "Glass_L", new Vector3(1.36f, 2.35f, 0.03f), "M_GlassClear", new Vector3(-0.71f, 0.10f, 0f), false);
            KitBuilder.Part(mainEnt.transform, "Glass_R", new Vector3(1.36f, 2.35f, 0.03f), "M_GlassClear", new Vector3(0.71f, 0.10f, 0f), false);

            // Puerta de cristal de SALIDA SIEMPRE visible al fondo oeste del pasillo central (X = 0.08, Z = 0)
            var door = new GameObject("ExitDoor");
            door.transform.SetParent(group, false);
            door.transform.position = ExitDoorPos;

            // Vano exterior tenue detrás de la puerta para que se note el cristal transparente
            var extFloor = Box(door.transform, "ExteriorStep", new Vector3(3.0f, 0.2f, 3.6f), "M_StairTreadGrey", new Vector3(-1.5f, -0.2f, 0f), false);

            // Hoja interactiva (GameObject con BoxCollider transparente + marco fino alrededor + cristales reales)
            var leaf = new GameObject("Leaf");
            leaf.transform.SetParent(door.transform, false);
            AddBoxCollider(leaf, new Vector3(0.14f, 2.40f, 2.30f), new Vector3(0f, 1.20f, 0f));

            // Marco negro fino (postes laterales, dintel, zócalo inferior, parteluz central y manijas cromadas)
            KitBuilder.Part(leaf.transform, "Frame_L", new Vector3(0.10f, 2.45f, 0.08f), "M_BlackBaseboard", new Vector3(0f, 0f, -1.12f), false);
            KitBuilder.Part(leaf.transform, "Frame_R", new Vector3(0.10f, 2.45f, 0.08f), "M_BlackBaseboard", new Vector3(0f, 0f, 1.12f), false);
            KitBuilder.Part(leaf.transform, "Frame_Top", new Vector3(0.10f, 0.08f, 2.32f), "M_BlackBaseboard", new Vector3(0f, 2.37f, 0f), false);
            KitBuilder.Part(leaf.transform, "Frame_Bot", new Vector3(0.10f, 0.12f, 2.32f), "M_BlackBaseboard", new Vector3(0f, 0f, 0f), false);
            KitBuilder.Part(leaf.transform, "CenterMullion", new Vector3(0.08f, 2.25f, 0.06f), "M_BlackBaseboard", new Vector3(0f, 0.12f, 0f), false);
            KitBuilder.Part(leaf.transform, "Handle_L", new Vector3(0.14f, 0.36f, 0.03f), "M_StairTreadGrey", new Vector3(0.03f, 1.00f, -0.14f), false);
            KitBuilder.Part(leaf.transform, "Handle_R", new Vector3(0.14f, 0.36f, 0.03f), "M_StairTreadGrey", new Vector3(0.03f, 1.00f, 0.14f), false);

            // Cristales transparentes limpios (sin caja negra detrás)
            KitBuilder.Part(leaf.transform, "Glass_L", new Vector3(0.025f, 2.25f, 1.04f), "M_GlassClear", new Vector3(0f, 0.12f, -0.56f), false);
            KitBuilder.Part(leaf.transform, "Glass_R", new Vector3(0.025f, 2.25f, 1.04f), "M_GlassClear", new Vector3(0f, 0.12f, 0.56f), false);

            // Luz nocturna tenue afuera de la puerta para que se distinga la silueta del cristal desde el pasillo
            var extLightGo = new GameObject("ExitExteriorMoonGlow");
            extLightGo.transform.SetParent(door.transform, false);
            extLightGo.transform.position = new Vector3(-1.4f, 2.1f, 0f);
            var extL = extLightGo.AddComponent<Light>();
            extL.type = LightType.Point;
            extL.color = new Color(0.35f, 0.50f, 0.72f);
            extL.intensity = 1.6f;
            extL.range = 6.5f;

            var exit = leaf.AddComponent<LevelExitDoor>();
            EdUtil.Set(exit, "requiredObjectiveId", "shutdown_terminals");
            EdUtil.Set(exit, "lockedPrompt", "Puerta de cristal (Cerrada — Necesitas la llave)");
            EdUtil.Set(exit, "lockedToast", "Está cerrada con llave. Apaga las 3 terminales maestras para obtener la llave de salida.");
            EdUtil.Set(exit, "prompt", "Usar llave y salir de CECADEC");
            EdUtil.Set(exit, "completesObjectiveId", "return_library");
            AttachCameraReveal(leaf, 1.25f);

            // Indicador luminoso que se enciende en verde cuando consigues la llave al apagar las 3 terminales
            var unlockedVisuals = new GameObject("ExitUnlockedVisuals");
            unlockedVisuals.transform.SetParent(door.transform, false);
            var sign = Box(unlockedVisuals.transform, "Sign_Biblioteca", new Vector3(0.04f, 0.28f, 1.5f), "M_ExitGreen", new Vector3(0.14f, 2.45f, 0f), false);
            KitBuilder.Text(sign.transform, "SALIDA · LLAVE LISTA", 0.075f, Color.white, new Vector3(0.03f, 0.14f, 0f)).transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            var glow = new GameObject("ExitGlow");
            glow.transform.SetParent(unlockedVisuals.transform, false);
            glow.transform.position = new Vector3(0.95f, 2.2f, 0f);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.35f, 1f, 0.5f);
            l.intensity = 2.6f;
            l.range = 6.0f;
            unlockedVisuals.SetActive(false);

            var ogGo = new GameObject("ObjectiveGate_Exit");
            ogGo.transform.SetParent(group, false);
            var og = ogGo.AddComponent<ObjectiveGate>();
            EdUtil.Set(og, "objectiveId", "shutdown_terminals");
            EdUtil.SetObjects(og, "deactivate", new UnityEngine.Object[0]);
            EdUtil.SetObjects(og, "activate", new UnityEngine.Object[] { unlockedVisuals });
            EdUtil.Set(og, "toast", "¡Obtuviste la Llave de CECADEC! Ve a la puerta de cristal al fondo oeste para salir.");
        }

        static void BuildSystems()
        {
            var sys = gSys.gameObject;
            var audio = sys.AddComponent<AudioService>();
            EdUtil.Set(audio, "library", lib);
            sys.AddComponent<MissionManager>();
            var lm = sys.AddComponent<LevelManager>();
            EdUtil.Set(lm, "level", level5);
            EdUtil.Set(lm, "completeWhenMissionEnds", false);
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
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // mirando al sur desde la entrada hacia las escaleras y el pasillo central
            EdUtil.Set(player.GetComponent<HandCamera>(), "vhsVolume", vhsVolume);
        }

        static void BuildAudio()
        {
            void Emit(string name, AudioClip clip, Vector3 pos, float vol, float min, float max, float blend)
            {
                if (clip == null) return;
                var ego = new GameObject(name);
                ego.transform.SetParent(gAudio, false);
                ego.transform.position = pos;
                ego.AddComponent<AmbientEmitter>().Configure(clip, vol, min, max, blend);
            }

            Emit("RoomTone", lib.roomTone, new Vector3(18f, 3.5f, 0f), 0.25f, 1f, 70f, 0f);
            Emit("FluorescentHum_PB", lib.fluorescentHum, new Vector3(15f, 3.1f, 0f), 0.30f, 2f, 12f, 1f);
            Emit("FluorescentHum_PA", lib.fluorescentHum, new Vector3(15f, FloorStepY + 3.1f, 0f), 0.30f, 2f, 12f, 1f);
            Emit("ElectricNoise_SitePB", lib.electricNoise, new Vector3(28.5f, 1.8f, 5f), 0.32f, 2f, 11f, 1f);
            Emit("ElectricNoise_LabPA", lib.electricNoise, new Vector3(27.5f, FloorStepY + 1.8f, -5f), 0.28f, 2f, 10f, 1f);

            foreach (var (rName, rPos) in new[] { ("Reverb_PB", new Vector3(18f, 1.6f, 0f)), ("Reverb_PA", new Vector3(18f, FloorStepY + 1.6f, 0f)) })
            {
                var rGo = new GameObject(rName);
                rGo.transform.SetParent(gAudio, false);
                rGo.transform.position = rPos;
                var rz = rGo.AddComponent<AudioReverbZone>();
                rz.minDistance = 14f;
                rz.maxDistance = 26f;
                rz.reverbPreset = AudioReverbPreset.Hallway;
            }
        }

        static void BuildProbes()
        {
            for (int floor = 0; floor <= 1; floor++)
            {
                float y = floor * FloorStepY + 1.6f;
                var rpGo = new GameObject($"ReflectionProbe_F{floor}");
                rpGo.transform.SetParent(gProbes, false);
                rpGo.transform.position = new Vector3(18f, y, 0f);
                var rp = rpGo.AddComponent<ReflectionProbe>();
                rp.size = new Vector3(BuildingLength + 4f, H + 0.5f, RoomDepth * 2f + HallHalfW * 2f + 2f);
                rp.mode = ReflectionProbeMode.Baked;
            }

            var lpg = new GameObject("LightProbeGroup").AddComponent<LightProbeGroup>();
            lpg.transform.SetParent(gProbes, false);
            var pts = new List<Vector3>();
            for (int f = 0; f <= 1; f++)
            {
                float baseY = f * FloorStepY;
                for (float py = baseY + 0.6f; py <= baseY + 2.8f; py += 1.2f)
                    for (float px = 2f; px <= 34f; px += 4f)
                        for (float pz = ZSouthWall + 1f; pz <= ZNorthWall - 1f; pz += 3.5f)
                            pts.Add(new Vector3(px, py, pz));
            }
            lpg.probePositions = pts.ToArray();
            Report.Add($"Light Probes (2 pisos): {pts.Count}.");
        }

        static void BuildNavMeshAndTeachers()
        {
            var bounds = new Bounds(new Vector3(18f, FloorStepY * 0.5f, 0f), new Vector3(BuildingLength + 8f, FloorStepY * 2f + 8f, RoomDepth * 2f + HallHalfW * 2f + 8f));
            var data = LevelNavMesh.Build(bounds);
            string meshPath = SceneFolder + "/Level_05_NavMesh.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(data, meshPath);

            var holder = new GameObject("NavMesh");
            holder.transform.SetParent(gSys, false);
            var lnm = holder.AddComponent<LevelNavMesh>();
            EdUtil.Set(lnm, "data", data);
            EdUtil.Set(lnm, "boundsCenter", bounds.center);
            EdUtil.Set(lnm, "boundsSize", bounds.size);

            Report.Add("NavMesh de 2 pisos horneado y asignado a LevelNavMesh.");

            // 1 SOLO Profesor Hostil que arranca en PLANTA ALTA (no se ve al iniciar en PB) y patrulla ambos pisos
            var rHostilUnico = MakeRoute("Route_Hostil_Unico",
                new Vector3(27.5f, FloorStepY, 0f),
                new Vector3(27.5f, FloorStepY, -HallHalfW - 3.2f), // revisa LAB-CDS (PA)
                new Vector3(27.5f, FloorStepY, 0f),
                new Vector3(10.5f, FloorStepY, 0f),
                new Vector3(10.5f, FloorStepY, HallHalfW + 3.2f),  // revisa LAB-REDES (PA)
                new Vector3(10.5f, FloorStepY, 0f),
                new Vector3(19.9f, FloorStepY, -2.0f),    // baja por Tramo 2
                new Vector3(19.9f, 1.8f, -6.5f),          // descanso
                new Vector3(16.1f, 1.8f, -6.5f),          // giro hacia Tramo 1
                new Vector3(16.1f, 0f, -2.0f),            // llega a PB
                new Vector3(16.1f, 0f, 0f),
                new Vector3(27.0f, 0f, 0f),
                new Vector3(27.0f, 0f, HallHalfW + 3.2f), // revisa SALA-SRV (PB)
                new Vector3(27.0f, 0f, 0f),
                new Vector3(10.5f, 0f, 0f),
                new Vector3(10.5f, 0f, HallHalfW + 3.2f), // revisa LAB-IOT (PB)
                new Vector3(10.5f, 0f, 0f),
                new Vector3(16.1f, 0f, -2.0f),            // sube de regreso por Tramo 1
                new Vector3(16.1f, 1.8f, -6.5f),
                new Vector3(19.9f, 1.8f, -6.5f),
                new Vector3(19.9f, FloorStepY, -2.0f)     // regresa a PA
            );

            SpawnHostileTeacher("ProfesorHostil_CECADEC", new Vector3(27.5f, FloorStepY, 0f), rHostilUnico);

            // 1 SOLO Profesor Inofensivo patrullando tranquilamente
            var rInofensivoUnico = MakeRoute("Route_Inofensivo_Unico",
                new Vector3(12f, 0f, 0f),
                new Vector3(27.5f, 0f, 0f),
                new Vector3(27.5f, 0f, -HallHalfW - 3.0f),
                new Vector3(12f, 0f, 0f)
            );

            SpawnHarmlessTeacher("ProfesorInofensivo_CECADEC", new Vector3(15f, 0f, 0f), rInofensivoUnico);

            ValidateNavMesh(data);
        }

        static void ValidateNavMesh(NavMeshData data)
        {
            var inst = NavMesh.AddNavMeshData(data);
            try
            {
                var tri = NavMesh.CalculateTriangulation();
                Report.Add($"NavMesh validación: {tri.vertices.Length} vértices, {tri.indices.Length / 3} triángulos.");
                bool spawnOk = NavMesh.SamplePosition(PlayerSpawn, out NavMeshHit spawnHit, 1.5f, NavMesh.AllAreas);
                Report.Add(spawnOk ? "Jugador: aparece sobre el NavMesh." : "ERROR: PlayerSpawn fuera del NavMesh.");

                int unreachable = 0;
                foreach (var (label, pos) in ObjectiveTerminalPositions)
                {
                    if (!NavMesh.SamplePosition(pos, out NavMeshHit termHit, 2.5f, NavMesh.AllAreas))
                    {
                        unreachable++;
                        Report.Add($"ERROR terminal '{label}' ({pos}) fuera del NavMesh.");
                        continue;
                    }
                    var path = new NavMeshPath();
                    if (!spawnOk || !NavMesh.CalculatePath(spawnHit.position, termHit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    {
                        unreachable++;
                        Report.Add($"ERROR terminal '{label}' inalcanzable desde PlayerSpawn (status={path.status}).");
                    }
                }
                Report.Add($"Terminales maestras verificadas: {ObjectiveTerminalPositions.Count}; inalcanzables: {unreachable}.");
                if (ObjectiveTerminalPositions.Count != 3)
                    Report.Add($"ERROR: el Nivel 5 debe tener 3 terminales maestras, hay {ObjectiveTerminalPositions.Count}.");
            }
            finally { inst.Remove(); }
        }

        static PatrolRoute MakeRoute(string name, params Vector3[] points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gEnemies, false);
            var route = go.AddComponent<PatrolRoute>();
            for (int i = 0; i < points.Length; i++)
            {
                var pt = new GameObject($"P_{i}");
                pt.transform.SetParent(go.transform, false);
                pt.transform.position = points[i];
            }
            return route;
        }

        static void SpawnHostileTeacher(string name, Vector3 pos, PatrolRoute route)
        {
            var go = Inst(K.teacherHostile, gEnemies, pos.x, pos.y, pos.z, 0f);
            if (go == null) return;
            go.name = name;
            var ai = go.GetComponent<TeacherAI>();
            if (ai != null)
            {
                EdUtil.Set(ai, "route", route);
                EdUtil.Set(ai, "definition", enemy5);
            }
        }

        static void SpawnHarmlessTeacher(string name, Vector3 pos, PatrolRoute route)
        {
            var go = Inst(K.teacherHarmless, gEnemies, pos.x, pos.y, pos.z, 0f);
            if (go == null) return;
            go.name = name;
            var ai = go.GetComponent<HarmlessTeacherAI>();
            if (ai != null) EdUtil.Set(ai, "route", route);
        }

        static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    scenes[i].enabled = true;
                    found = true;
                    break;
                }
            }
            if (!found) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Report.Add("Build Settings: Level_05_CECADEC habilitado.");
        }

        static void StartBake()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            Lightmapping.bakeCompleted += OnBakeCompleted;
            Lightmapping.BakeAsync();
            Report.Add("Iluminación: horneado iniciado.");
        }

        static void OnBakeCompleted()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            Debug.Log("[Aula0 N5] Horneado de iluminación completado.");
            WriteReport();
        }

        static void WriteReport()
        {
            try
            {
                // ReportFile es una ruta absoluta del proyecto: EnsureFolder espera rutas de Assets/ y falla en silencio.
                Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                File.WriteAllLines(ReportFile, Report);
            }
            catch (Exception e) { Debug.LogWarning("[Aula0 N5] No se pudo escribir el informe: " + e.Message); }
        }

        static void Finish()
        {
            WriteReport();
            AssetDatabase.SaveAssets();
            Debug.Log("[Aula0 N5] Construcción de CECADEC de 2 pisos completada exitosamente.");
        }
    }

    [InitializeOnLoad]
    static class Level05AutoBuild
    {
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_build_l5.request");

        static Level05AutoBuild()
        {
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (SessionState.GetBool("Aula0_PendingBuildL5", false))
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    SessionState.SetBool("Aula0_PendingBuildL5", false);
                    Level05Builder.Build();
                }
                return;
            }
            if (File.Exists(RequestFile))
            {
                try { File.Delete(RequestFile); } catch {}
                Level05Builder.Build();
            }
        }
    }
}
