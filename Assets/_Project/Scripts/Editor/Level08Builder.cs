using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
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
    /// Construye la escena Level_08_CDS (menú «Aula 0 > Construir Nivel 8 (CDS)»). Último nivel del juego (PLAN_BALANCEO §1).
    ///
    /// Al igual que <see cref="Level02Builder"/>, reutiliza el kit de la biblioteca y el del salón, y solo escribe lo propio del
    /// CDS: materiales/texturas, prefabs (islas de 4 escritorios, oficinas con vidrio esmerilado, estantería de figurines,
    /// cafeteras, letrero de cumpleaños del mes, pared de cumpleaños, panel de recordatorios, garrafón, mini refri, mesa de
    /// juntas), misión con 5 firmas + panel + puerta oculta, y 3 docentes: hostil + inofensivo + Profesor Principal (jefe).
    ///
    /// Distribución (1 m = 1 unidad): hall 50 × 26 m con franja norte 50 × 8 m (sala de juntas + CDS Food + entrada clausurada
    /// + hueco de escaleras). Pared este con 9 oficinas (abandonada en la esquina sur; Stamfer, Rogel, Carsimax, Bahena, Coker,
    /// Mireles -funkos/cafeteras-, Nath; Narváez más ancha en la esquina norte) + área norte del pasillo con dispensador de
    /// agua, letrero de cumpleaños del mes y panel de recordatorios. Pared sur: pared de cumpleaños con guirnalda colorida;
    /// detrás, oculta por un <c>ObjectiveGate</c>, la puerta real de salida del juego (victoria final).
    /// </summary>
    public static class Level08Builder
    {
        public const string SceneFolder = EdUtil.Root + "/Scenes/Levels/Level_08_CDS";
        public const string ScenePath = SceneFolder + "/Level_08_CDS.unity";

        const string KitFolder = EdUtil.Root + "/Prefabs/Environment/CdsKit";
        const string InteractFolder = EdUtil.Root + "/Prefabs/Interactables";
        const string LibraryKitFolder = EdUtil.Root + "/Prefabs/Environment/LibraryKit";
        const string ClassroomKitFolder = EdUtil.Root + "/Prefabs/Environment/ClassroomKit";
        const string TexFolder = EdUtil.Root + "/Art/Textures/Environment";
        const string MatFolder = EdUtil.Root + "/Art/Materials/Environment";
        const string DataFolder = EdUtil.Root + "/ScriptableObjects";

        const float H = KitBuilder.WallHeight;               // 3.5 m

        // --- Dimensiones del CDS (ampliadas en la iteración del 2026-11-17 para que el nivel sea pasable) ---
        const float HallMinX = 0f, HallMaxX = 50f;           // hall más ancho (antes 42)
        const float HallSouthZ = 0f, HallNorthZ = 26f;       // hall más profundo (antes 22)
        const float NorthMaxZ = 34f;                         // franja norte (sala de juntas + CDS Food + entrada + escaleras)
        const float MeetingMaxX = 14f;
        const float FoodMaxX = 28f;
        const float StairsMinX = 40f;
        const float OfficesX0 = 40f;                         // pared este con 9 oficinas de 10 m de fondo (X=40..50) + área norte dispensador

        // Islas 3x4 = 12 cubículos (antes 2x4 = 8). Spacing 12 m en X, 5 m en Z.
        static readonly float[] IslandCols = { 9f, 21f, 33f };
        static readonly float[] IslandRows = { 3.5f, 8.5f, 13.5f, 18.5f };

        // Área norte del pasillo (Z=23..26): dispensador de agua, letrero de cumpleaños del mes y panel de recordatorios.
        const float DispenserAreaZ0 = 23f;
        const float DispenserAreaZ1 = 26f;

        // 9 oficinas en pared este (Z=0..23), todas abiertas. Narváez (esquina norte) es 3 m; las demás 2.5 m.
        static readonly OfficeDef[] Offices =
        {
            new OfficeDef { label = "Oficina abandonada", z = 1.25f,  variant = "abandoned", open = true, width = 2.5f },
            new OfficeDef { label = "Ulises Stamfer",     z = 3.75f,  variant = "empty",     open = true, width = 2.5f },
            new OfficeDef { label = "Jazmín Rogel",       z = 6.25f,  variant = "empty",     open = true, width = 2.5f },
            new OfficeDef { label = "Carsimax",           z = 8.75f,  variant = "empty",     open = true, width = 2.5f },
            new OfficeDef { label = "Mauro Bahena",       z = 11.25f, variant = "empty",     open = true, width = 2.5f },
            new OfficeDef { label = "Coker",              z = 13.75f, variant = "empty",     open = true, width = 2.5f },
            new OfficeDef { label = "Mireles",            z = 16.25f, variant = "funkos",    open = true, width = 2.5f },
            new OfficeDef { label = "Nath",               z = 18.75f, variant = "empty",     open = true, width = 2.5f },
            new OfficeDef { label = "Narváez",            z = 21.5f,  variant = "papers",    open = true, width = 3.0f },
        };

        static readonly Vector3 PlayerSpawn = new Vector3(25f, 0f, 30.5f);   // franja norte, lejos de cualquier docente
        const float PlayerYaw = 180f;
        static readonly Vector3 ExitDoorPos = new Vector3(25f, 0f, HallSouthZ);

        const StaticEditorFlags Structure = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

        class OfficeDef
        {
            public string label;
            public float z;         // centro de la oficina
            public string variant;  // papers | funkos | empty | abandoned
            public bool open;
            public float width = 2.5f;  // fondo en Z de la oficina (Narváez usa 3.0 m)
        }

        class Kit10
        {
            public GameObject wall1, wall2, wall4, pillar, doorFrame, window2, window4;
            public GameObject fixtureFlicker, signPlate, chair, plant, locker, lockerHide, note, player, teacher, teacherHarmless;
            public GameObject deskStudent, whiteboard, fixtureLit, fixtureDead, doorFrameTall;      // del ClassroomKit
            // Propios del CDS
            public GameObject island, officeDoor, officeDesk, officeChair, shelfFunkos, dirtyDishes, paperStack, meetingTable, miniFridge, waterJug, cabinet, reminderBoard, birthdayWall, coffeeMaker, birthdayMonthSign, firma1, firma2, firma3, firma4, firma5;
        }

        static Kit10 K;
        static System.Random rng;
        static readonly List<string> Report = new List<string>();
        static Transform gWalls, gFloors, gCeil, gFurn, gProps, gInter, gLights, gAudio, gSys, gEnemies, gProbes, gSpawn, gHide;
        static readonly List<(string label, Vector3 pos)> SigPoints = new List<(string, Vector3)>();
        static LevelDefinition level8;
        static MissionDefinition mission8;
        static EnemyDefinition enemyHostile, enemyBoss;
        static ItemDefinition firmaItem1, firmaItem2, firmaItem3, firmaItem4, firmaItem5;
        static NoteDefinition noteReminder, noteMonitorA, noteMonitorB;
        static VolumeProfile profile, vhsProfile;
        static AudioLibrary lib;
        static Volume vhsVolume;
        static int litCount, deadCount, flickerCount;

        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_build_l8_report.txt");

        // =====================================================================================================
        // Punto de entrada
        // =====================================================================================================
        [MenuItem("Aula 0/Construir Nivel 8 (CDS)")]
        public static void Build()
        {
            if (Lightmapping.isRunning) Lightmapping.Cancel();
            Report.Clear();
            SigPoints.Clear();
            litCount = deadCount = flickerCount = 0;
            try
            {
                Report.Add("== Aula 0: construcción del Nivel 8 (CDS) ==");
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

                BuildTexturesAndMaterials();
                BuildCdsKit();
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
            K = new Kit10();
            var missing = new List<string>();
            GameObject L(string path)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) missing.Add(path);
                return go;
            }
            // Del kit base de la biblioteca
            K.wall1 = L(LibraryKitFolder + "/Wall_1m.prefab"); K.wall2 = L(LibraryKitFolder + "/Wall_2m.prefab"); K.wall4 = L(LibraryKitFolder + "/Wall_4m.prefab");
            K.pillar = L(LibraryKitFolder + "/Pillar_Terracotta.prefab"); K.doorFrame = L(LibraryKitFolder + "/DoorFrame_09.prefab");
            K.window2 = L(LibraryKitFolder + "/Window_2m.prefab"); K.window4 = L(LibraryKitFolder + "/Window_4m.prefab");
            K.fixtureFlicker = L(LibraryKitFolder + "/Fixture_Flicker.prefab"); K.signPlate = L(LibraryKitFolder + "/Sign_Plate.prefab");
            K.chair = L(LibraryKitFolder + "/Chair.prefab"); K.plant = L(LibraryKitFolder + "/Plant.prefab");
            K.locker = L(LibraryKitFolder + "/Locker.prefab"); K.lockerHide = L(InteractFolder + "/Locker_Hide.prefab");
            K.note = L(InteractFolder + "/Note_Paper.prefab");
            K.player = L(EdUtil.Root + "/Prefabs/Player/Player.prefab"); K.teacher = L(EdUtil.Root + "/Prefabs/Enemies/Teacher_Hostile.prefab");
            K.teacherHarmless = L(EdUtil.Root + "/Prefabs/Enemies/Teacher_Harmless.prefab");

            // Del kit del salón (ClassroomKit)
            K.deskStudent = L(ClassroomKitFolder + "/StudentDesk.prefab");
            K.whiteboard = L(ClassroomKitFolder + "/Whiteboard.prefab");
            K.fixtureLit = L(ClassroomKitFolder + "/Fixture_Lit.prefab");
            K.fixtureDead = L(ClassroomKitFolder + "/Fixture_Dead.prefab");
            K.doorFrameTall = L(ClassroomKitFolder + "/DoorFrame_Tall.prefab");

            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_PostProcess.asset");
            vhsProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_VHS.asset");
            lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(EdUtil.Root + "/Audio/AudioLibrary.asset");
            if (profile == null) missing.Add("Aula0_PostProcess.asset");
            if (vhsProfile == null) missing.Add("Aula0_VHS.asset");
            if (lib == null) missing.Add("AudioLibrary.asset");

            if (missing.Count > 0)
            {
                Report.Add("ERROR: faltan recursos del kit base. Ejecuta antes «Aula 0 > Construir Nivel 1 (todo)» y luego «Construir Nivel 2 (Docencia 1)». Faltan:");
                foreach (var m in missing) Report.Add("  " + m);
                return false;
            }
            return true;
        }

        // =====================================================================================================
        // Texturas y materiales propios del Nivel 8
        // =====================================================================================================
        static void BuildTexturesAndMaterials()
        {
            EdUtil.EnsureFolder(TexFolder); EdUtil.EnsureFolder(MatFolder);

            var birthday = WriteTexture(TexFolder + "/Cds_Birthday_Albedo.png", 512, 256, BirthdayPixels(512, 256));
            var frosted = WriteTexture(TexFolder + "/Cds_GlassFrosted_Albedo.png", 256, 256, FrostedPixels(256));
            var code = WriteTexture(TexFolder + "/Cds_ScreenCode_Albedo.png", 384, 256, ScreenCodePixels(384, 256));
            var cork = WriteTexture(TexFolder + "/Cds_Cork_Albedo.png", 256, 256, CorkPixels(256));
            var carpetGray = WriteTexture(TexFolder + "/Cds_CarpetGray_Albedo.png", 256, 256, CarpetPixels(256));
            var deskRed = WriteTexture(TexFolder + "/Cds_DeskRed_Albedo.png", 256, 256, DeskRedPixels(256));

            Lit("M_CdsBirthday", MatFolder, Color.white, birthday, 0.35f);
            var frostedMat = Lit("M_CdsGlassFrosted", MatFolder, new Color(0.78f, 0.82f, 0.82f), frosted, 0.55f);
            frostedMat.SetColor("_EmissionColor", new Color(0.12f, 0.13f, 0.13f));
            frostedMat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(frostedMat);
            var codeMat = Lit("M_CdsScreenCode", MatFolder, Color.white, code, 0.2f);
            codeMat.SetColor("_EmissionColor", new Color(0.1f, 0.85f, 0.4f) * 1.4f);
            codeMat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(codeMat);
            Lit("M_CdsCork", MatFolder, new Color(0.85f, 0.75f, 0.55f), cork, 0.15f);
            Lit("M_CdsCarpetGray", MatFolder, new Color(0.9f, 0.9f, 0.9f), carpetGray, 0.25f);
            Lit("M_CdsDeskRed", MatFolder, Color.white, deskRed, 0.45f);
            Lit("M_CdsOfficeWallPeach", MatFolder, new Color(0.96f, 0.86f, 0.80f), null, 0.2f);
            Lit("M_CdsOfficeWallYellow", MatFolder, new Color(0.98f, 0.92f, 0.70f), null, 0.2f);
            // Pared de la oficina abandonada: beige descolorido tirando a gris verdoso (humedad, polvo, abandono).
            Lit("M_CdsOfficeWallAbandoned", MatFolder, new Color(0.44f, 0.46f, 0.40f), null, 0.06f);
            // Capa de polvo gris claro (se pone sobre escritorios y papeles tirados).
            Lit("M_CdsDust", MatFolder, new Color(0.66f, 0.62f, 0.54f), null, 0.08f);
            Lit("M_CdsCeilingGrid", MatFolder, new Color(0.88f, 0.88f, 0.86f), null, 0.3f);
            Lit("M_CdsWhitePlate", MatFolder, new Color(0.90f, 0.92f, 0.90f), null, 0.5f);
            // Azul saturado de los cubículos de las islas (como en CDS_01 y CDS_03).
            Lit("M_CdsCubicleBlue", MatFolder, new Color(0.14f, 0.26f, 0.60f), null, 0.35f);
            // Baldosa blanca brillante del hall principal (tipo CDS real: piso grande blanco con juntas discretas).
            var floorWhite = WriteTexture(TexFolder + "/Cds_FloorWhite_Albedo.png", 256, 256, FloorWhitePixels(256));
            Lit("M_CdsFloorWhite", MatFolder, Color.white, floorWhite, 0.45f);
            // Figurines: paleta de colores saturados, un material por color (los funkos son simples cubos coloridos low-poly).
            Lit("M_CdsFigureBlue", MatFolder, new Color(0.18f, 0.35f, 0.75f), null, 0.4f);
            Lit("M_CdsFigureRed", MatFolder, new Color(0.78f, 0.18f, 0.24f), null, 0.4f);
            Lit("M_CdsFigureGreen", MatFolder, new Color(0.22f, 0.62f, 0.3f), null, 0.4f);
            Lit("M_CdsFigureYellow", MatFolder, new Color(0.92f, 0.78f, 0.22f), null, 0.4f);
            Lit("M_CdsFigurePurple", MatFolder, new Color(0.52f, 0.28f, 0.72f), null, 0.4f);
            AssetDatabase.SaveAssets();
            Report.Add("Texturas y materiales propios del CDS listos (cumpleaños, vidrio esmerilado, código, corcho, moqueta gris, escritorio rojo, paleta de figurines).");
        }

        static Material Lit(string name, string folder, Color color, Texture2D albedo, float smoothness)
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
            m.SetTexture("_BaseMap", albedo);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D WriteTexture(string assetPath, int w, int h, Color32[] pixels)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1274126177;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        static Color32 ToC32(Color c) => new Color32((byte)Mathf.Clamp(c.r * 255f, 0, 255), (byte)Mathf.Clamp(c.g * 255f, 0, 255), (byte)Mathf.Clamp(c.b * 255f, 0, 255), 255);

        /// <summary>Pared de cumpleaños: franjas de guirnalda arriba y letras colgantes.</summary>
        static Color32[] BirthdayPixels(int w, int h)
        {
            var px = new Color32[w * h];
            // Fondo beige institucional, como las paredes.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.015f, y * 0.015f) - 0.5f) * 0.05f;
                    px[y * w + x] = ToC32(new Color(0.88f + n, 0.82f + n, 0.72f + n));
                }
            // Guirnalda: triángulos de colores alternos colgando del borde superior.
            var colors = new[] { new Color(0.85f, 0.25f, 0.28f), new Color(0.95f, 0.78f, 0.20f), new Color(0.22f, 0.60f, 0.78f), new Color(0.3f, 0.65f, 0.35f), new Color(0.58f, 0.30f, 0.72f) };
            int triW = 36, triH = 54;
            for (int t = 0; t * triW < w; t++)
            {
                var c = colors[t % colors.Length];
                int x0 = t * triW, x1 = x0 + triW;
                for (int y = 0; y < triH; y++)
                {
                    float f = 1f - (float)y / triH;  // 1 en la base del triángulo, 0 en la punta
                    int half = (int)(triW * 0.5f * (1f - y / (float)triH));
                    int cx = (x0 + x1) / 2;
                    for (int x = cx - half; x < cx + half; x++)
                        if (x >= 0 && x < w && y < h) px[y * w + x] = ToC32(c);
                }
                // Cordel oscuro arriba.
                for (int x = Mathf.Max(0, x0 - 1); x < Mathf.Min(w, x1 + 1); x++) px[(h - 3) * w + x] = ToC32(new Color(0.15f, 0.12f, 0.1f));
            }
            // Letras colgantes "CUMPLEAÑOS" simuladas como manchas cuadradas: no se leen, solo dan color.
            string letters = "FELIZ RETORNO";
            int lw = 20;
            int startX = (w - letters.Length * (lw + 4)) / 2;
            for (int i = 0; i < letters.Length; i++)
            {
                int x0 = startX + i * (lw + 4);
                int y0 = 90, y1 = 150;
                var c = colors[i % colors.Length];
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x0 + lw; x++)
                        if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = ToC32(c);
            }
            return px;
        }

        /// <summary>Vidrio esmerilado: ruido suave con rayas verticales.</summary>
        static Color32[] FrostedPixels(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.15f;
                    float stripe = Mathf.Sin(x * 0.12f) * 0.03f;
                    float v = 0.78f + n + stripe;
                    px[y * size + x] = ToC32(new Color(v, v + 0.02f, v));
                }
            return px;
        }

        /// <summary>Monitor con «código» (líneas horizontales de colores verdes y naranjas).</summary>
        static Color32[] ScreenCodePixels(int w, int h)
        {
            var px = new Color32[w * h];
            var bg = new Color(0.05f, 0.09f, 0.07f);
            var fg1 = new Color(0.4f, 1f, 0.5f);
            var fg2 = new Color(1f, 0.8f, 0.3f);
            var fg3 = new Color(0.6f, 0.9f, 1f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) px[y * w + x] = ToC32(bg);
            int lineH = 10, pad = 8;
            for (int row = 0; row * lineH < h - pad; row++)
            {
                int y = row * lineH + pad;
                int indent = (int)(Hash01(row, 3, 1) * 40);
                int len = (int)(60 + Hash01(row, 3, 2) * (w - 120 - indent));
                var c = row % 7 == 0 ? fg2 : row % 5 == 0 ? fg3 : fg1;
                for (int x = indent; x < indent + len; x++)
                    for (int dy = 0; dy < 5; dy++)
                        if (x >= 0 && x < w && y + dy < h) px[(y + dy) * w + x] = ToC32(c);
            }
            // Cursor rojo parpadeante estático.
            for (int dy = 0; dy < 10; dy++) for (int dx = 0; dx < 6; dx++) px[(h - 20 + dy) * w + (20 + dx)] = ToC32(new Color(1f, 0.3f, 0.3f));
            return px;
        }

        /// <summary>Corcho beige con perforaciones oscuras.</summary>
        static Color32[] CorkPixels(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.12f, y * 0.12f) - 0.5f) * 0.2f;
                    float grain = (Hash01(x, y, 11) - 0.5f) * 0.12f;
                    Color c = new Color(0.82f + n + grain, 0.70f + n + grain, 0.48f + n + grain);
                    if (Hash01(x / 8, y / 8, 7) > 0.92f) c *= 0.4f;    // perforación
                    px[y * size + x] = ToC32(c);
                }
            return px;
        }

        /// <summary>Moqueta gris jaspeada para la zona de las islas.</summary>
        static Color32[] CarpetPixels(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n1 = (Mathf.PerlinNoise(x * 0.25f, y * 0.25f) - 0.5f) * 0.1f;
                    float n2 = (Hash01(x, y, 13) - 0.5f) * 0.09f;
                    float v = 0.55f + n1 + n2;
                    px[y * size + x] = ToC32(new Color(v, v, v * 0.98f));
                }
            return px;
        }

        /// <summary>Baldosa blanca brillante del hall del CDS (juntas discretas tipo mármol institucional).</summary>
        static Color32[] FloorWhitePixels(int size)
        {
            var px = new Color32[size * size];
            int cell = size / 2;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int tx = x % cell, ty = y % cell;
                    bool grout = tx < 2 || ty < 2;
                    float tileVar = (Hash01(x / cell, y / cell, 11) - 0.5f) * 0.03f;
                    float micro = (Mathf.PerlinNoise(x * 0.05f, y * 0.05f) - 0.5f) * 0.04f;
                    Color c = grout ? new Color(0.78f, 0.78f, 0.80f) : new Color(0.93f, 0.93f, 0.95f) * (1f + tileVar + micro);
                    px[y * size + x] = ToC32(c);
                }
            return px;
        }

        /// <summary>Rojo vinoso para los escritorios de las oficinas y las mesas de las islas.</summary>
        static Color32[] DeskRedPixels(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float grain = (Mathf.PerlinNoise(x * 0.015f, y * 0.11f) - 0.5f) * 0.08f;
                    float micro = (Hash01(x, y, 29) - 0.5f) * 0.04f;
                    px[y * size + x] = ToC32(new Color(0.55f + grain + micro, 0.14f + grain * 0.4f, 0.14f + grain * 0.3f));
                }
            return px;
        }

        // =====================================================================================================
        // Kit propio del CDS
        // =====================================================================================================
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

        static void BuildCdsKit()
        {
            EdUtil.EnsureFolder(KitFolder);

            // Isla-cubículo de 4 puestos con PANELES ALTOS AZULES (~2 m) que cubren al jugador tras los paneles,
            // fuera de la línea de visión del profesor. El cubículo tiene 2 entradas: por el oeste y por el este,
            // con huecos de 0.8 m en el centro de cada panel; así el jugador entra, se agacha y el agente IA no lo ve.
            var island = new GameObject("Island_4Desks");
            // Plataforma de mesa (superficie plana por debajo de los paneles).
            KitBuilder.Part(island.transform, "Top", new Vector3(2.4f, 0.06f, 2.4f), "M_CdsDeskRed", new Vector3(0f, 0.74f, 0f));
            // Divisores internos cruciformes (1.5 m) con los monitores de "código" encima a la altura del rostro.
            KitBuilder.Part(island.transform, "Divider_X", new Vector3(2.4f, 1.5f, 0.06f), "M_CdsCubicleBlue", new Vector3(0f, 0.8f, 0f), true);
            KitBuilder.Part(island.transform, "Divider_Z", new Vector3(0.06f, 1.5f, 2.4f), "M_CdsCubicleBlue", new Vector3(0f, 0.8f, 0f), true);
            // Monitores integrados en los divisores (uno por puesto). Apoyados en el top del desk (Y=0.80) con un stand bajo.
            foreach (var m in new[] {
                ("Monitor_NW", -0.55f, 0.04f), ("Monitor_NE", 0.55f, 0.04f),
                ("Monitor_SW", -0.55f, -0.04f), ("Monitor_SE", 0.55f, -0.04f)
            })
            {
                KitBuilder.Part(island.transform, m.Item1 + "_Stand", new Vector3(0.08f, 0.14f,  0.1f),  "M_Dark",         new Vector3(m.Item2, 0.80f, m.Item3));  // Y=0.80..0.94
                KitBuilder.Part(island.transform, m.Item1,            new Vector3(0.52f, 0.34f,  0.04f), "M_CdsScreenCode", new Vector3(m.Item2, 0.94f, m.Item3));  // Y=0.94..1.28
            }
            // Paneles perimetrales NORTE y SUR (cerrados, altos, 2 m): cubren al jugador DESDE el pasillo largo.
            KitBuilder.Part(island.transform, "Panel_N", new Vector3(2.4f, 2.0f, 0.06f), "M_CdsCubicleBlue", new Vector3(0f, 0.8f, 1.2f), true);
            KitBuilder.Part(island.transform, "Panel_S", new Vector3(2.4f, 2.0f, 0.06f), "M_CdsCubicleBlue", new Vector3(0f, 0.8f, -1.2f), true);
            // Paneles OESTE y ESTE con hueco de 1.0 m en el centro para entrar/salir. Hago cada panel en 2 trozos.
            KitBuilder.Part(island.transform, "Panel_W_N", new Vector3(0.06f, 2.0f, 0.7f), "M_CdsCubicleBlue", new Vector3(-1.2f, 0.8f, 0.85f), true);
            KitBuilder.Part(island.transform, "Panel_W_S", new Vector3(0.06f, 2.0f, 0.7f), "M_CdsCubicleBlue", new Vector3(-1.2f, 0.8f, -0.85f), true);
            KitBuilder.Part(island.transform, "Panel_E_N", new Vector3(0.06f, 2.0f, 0.7f), "M_CdsCubicleBlue", new Vector3(1.2f, 0.8f, 0.85f), true);
            KitBuilder.Part(island.transform, "Panel_E_S", new Vector3(0.06f, 2.0f, 0.7f), "M_CdsCubicleBlue", new Vector3(1.2f, 0.8f, -0.85f), true);
            // Patas (visuales).
            foreach (var cx in new[] { -1.15f, 1.15f })
                foreach (var cz in new[] { -1.15f, 1.15f })
                    KitBuilder.Part(island.transform, "Leg", new Vector3(0.08f, 0.74f, 0.08f), "M_Dark", new Vector3(cx, 0f, cz));
            K.island = SavePrefab(island, KitFolder, true);

            // Silla de oficina azul con ruedas (pivote abajo). Las ruedas rozan el piso (Y=0), la columna sube hasta el asiento sin brecha.
            var ochair = new GameObject("OfficeChair_Blue");
            // Ruedas: pegadas al piso.
            foreach (var (dx, dz) in new[] { (-0.3f, 0.3f), (0.3f, 0.3f), (-0.3f, -0.3f), (0.3f, -0.3f) })
                KitBuilder.Part(ochair.transform, "Caster", new Vector3(0.1f, 0.06f, 0.1f), "M_Dark", new Vector3(dx, 0f, dz));                 // Y=0..0.06
            // Columna: desde la base (Y=0.06, encima de las ruedas) hasta el asiento (Y=0.45).
            KitBuilder.Part(ochair.transform, "Column", new Vector3(0.08f, 0.39f, 0.08f), "M_Dark", new Vector3(0f, 0.06f, 0f));                 // Y=0.06..0.45
            KitBuilder.Part(ochair.transform, "Seat",   new Vector3(0.48f, 0.08f, 0.48f), "M_ChairPlastic", new Vector3(0f, 0.45f, 0f));         // Y=0.45..0.53
            KitBuilder.Part(ochair.transform, "Back",   new Vector3(0.48f, 0.55f, 0.06f), "M_ChairPlastic", new Vector3(0f, 0.53f, -0.21f));     // Y=0.53..1.08
            AddBoxCollider(ochair, new Vector3(0.6f, 1.1f, 0.6f), new Vector3(0f, 0.55f, -0.05f));
            K.officeChair = SavePrefab(ochair, KitFolder, true);

            // Escritorio rojo de las oficinas. Convención bottom-pivot: TODAS las Y son la base del mesh.
            // Top del escritorio a Y=0.81 (pata Y=0..0.75 + tablero Y=0.75..0.81). Monitor stand apoyado en Y=0.81, monitor sobre stand.
            var odesk = new GameObject("OfficeDesk");
            KitBuilder.Part(odesk.transform, "Top",          new Vector3(1.6f, 0.06f, 0.8f),  "M_CdsDeskRed",   new Vector3(0f,    0.75f, 0f));       // Y=0.75..0.81
            KitBuilder.Part(odesk.transform, "Apron_Front",  new Vector3(1.6f, 0.2f,  0.04f), "M_CdsDeskRed",   new Vector3(0f,    0.55f, 0.36f));    // Y=0.55..0.75
            KitBuilder.Part(odesk.transform, "Apron_Side_L", new Vector3(0.04f, 0.75f, 0.8f), "M_CdsDeskRed",   new Vector3(-0.78f, 0f,  0f));        // Y=0..0.75
            KitBuilder.Part(odesk.transform, "Apron_Side_R", new Vector3(0.04f, 0.75f, 0.8f), "M_CdsDeskRed",   new Vector3(0.78f,  0f,  0f));        // Y=0..0.75
            KitBuilder.Part(odesk.transform, "MonitorStand", new Vector3(0.1f, 0.2f,  0.12f), "M_Dark",         new Vector3(0.45f, 0.81f, -0.08f));   // Y=0.81..1.01 (apoyado en top)
            KitBuilder.Part(odesk.transform, "Monitor",      new Vector3(0.62f, 0.38f, 0.04f), "M_CdsScreenCode", new Vector3(0.45f, 1.01f, -0.08f));// Y=1.01..1.39 (sobre el stand)
            AddBoxCollider(odesk, new Vector3(1.6f, 0.82f, 0.8f), new Vector3(0f, 0.41f, 0f));
            K.officeDesk = SavePrefab(odesk, KitFolder, true);

            // Puerta con vidrio esmerilado + letrero amarillo del profesor. SIN colliders: el muro X=40 ya tiene su GapOp (2 m),
            // el OfficeDoor_Glass es solo marco visual. El marco mide 2 m de ancho para TAPAR por completo el hueco del GapOp
            // (antes medía 1 m y dejaba ranuras visuales de 0.5 m a cada lado).
            var oframe = new GameObject("OfficeDoor_Glass");
            KitBuilder.Part(oframe.transform, "JambL",  new Vector3(0.08f, 2.8f,       0.24f), "M_DoorWood",        new Vector3(-0.96f, 0f,   0f));
            KitBuilder.Part(oframe.transform, "JambR",  new Vector3(0.08f, 2.8f,       0.24f), "M_DoorWood",        new Vector3(0.96f,  0f,   0f));
            KitBuilder.Part(oframe.transform, "Header", new Vector3(2.0f,  H - 2.8f,   0.2f),  "M_WallWhite",       new Vector3(0f,     2.8f, 0f));
            // Cristal esmerilado: ocupa TODO el hueco (ancho 1.84 m entre jambs, alto 2.7 m, apoyado en el piso).
            KitBuilder.Part(oframe.transform, "Glass",  new Vector3(1.84f, 2.7f,       0.03f), "M_CdsGlassFrosted", new Vector3(0f,     0f,   0f));
            KitBuilder.Part(oframe.transform, "Plate",  new Vector3(0.60f, 0.22f,      0.02f), "M_CdsOfficeWallYellow", new Vector3(0f, 2.50f, 0.11f));
            K.officeDoor = SavePrefab(oframe, KitFolder, true);

            // Estantería de la oficina de Mireles: 4 repisas con MEZCLA de figurines coleccionables (tipo funko),
            // mini-libros verticales y trofeos redondos. Convención de pivote: TODAS las Y son la BASE del mesh (no el centro).
            var shelf = new GameObject("ShelfFunkos");
            const float shelfH = 2.5f;
            KitBuilder.Part(shelf.transform, "Frame_Back",   new Vector3(2.4f,  shelfH, 0.04f), "M_Dark", new Vector3(0f,   0f, 0f));
            KitBuilder.Part(shelf.transform, "Frame_Side_L", new Vector3(0.05f, shelfH, 0.32f), "M_Dark", new Vector3(-1.2f, 0f, 0.16f));
            KitBuilder.Part(shelf.transform, "Frame_Side_R", new Vector3(0.05f, shelfH, 0.32f), "M_Dark", new Vector3(1.2f,  0f, 0.16f));
            KitBuilder.Part(shelf.transform, "Frame_Top",    new Vector3(2.44f, 0.04f,  0.34f), "M_Dark", new Vector3(0f,  shelfH, 0.15f));
            var shelfMats = new[] { "M_CdsFigureBlue", "M_CdsFigureRed", "M_CdsFigureGreen", "M_CdsFigureYellow", "M_CdsFigurePurple" };
            for (int row = 0; row < 4; row++)
            {
                // Planks a Y = 0.40, 0.95, 1.50, 2.05 (base del plank). El plank tiene grosor 0.03.
                float plankY = 0.40f + row * 0.55f;
                KitBuilder.Part(shelf.transform, "Shelf_" + row, new Vector3(2.38f, 0.03f, 0.3f), "M_Dark", new Vector3(0f, plankY, 0.15f));
                float yTop = plankY + 0.03f;      // superficie donde se apoyan los figurines
                for (int i = 0; i < 9; i++)
                {
                    float fx = -1.02f + i * 0.255f;
                    float jitter = Mathf.Repeat(i * 0.37f + row * 0.11f, 1f);
                    var mat = shelfMats[(i + row * 3) % shelfMats.Length];
                    int kind = (i * 3 + row * 2 + (int)(jitter * 7f)) % 5;
                    if (kind == 0)
                    {
                        // Funko: cuerpo cúbico corto + cabeza grande redonda.
                        const float bodyH = 0.18f;
                        KitBuilder.Part(shelf.transform, "Funko_body_" + row + "_" + i, new Vector3(0.13f, bodyH, 0.13f), mat, new Vector3(fx, yTop,          0.14f));
                        KitBuilder.Part(shelf.transform, "Funko_head_" + row + "_" + i, new Vector3(0.19f, 0.17f, 0.19f), mat, new Vector3(fx, yTop + bodyH,  0.14f));
                    }
                    else if (kind == 1)
                    {
                        // Figurín articulado delgado: torso alto + cabeza pequeña.
                        float bodyH = 0.26f + jitter * 0.04f;
                        KitBuilder.Part(shelf.transform, "Fig_body_" + row + "_" + i, new Vector3(0.08f, bodyH, 0.08f), mat, new Vector3(fx, yTop,          0.14f));
                        KitBuilder.Part(shelf.transform, "Fig_head_" + row + "_" + i, new Vector3(0.11f, 0.1f,  0.11f), mat, new Vector3(fx, yTop + bodyH,  0.14f));
                    }
                    else if (kind == 2)
                    {
                        // Mini-libro vertical (como merchandise tipo artbook).
                        KitBuilder.Part(shelf.transform, "Book_" + row + "_" + i, new Vector3(0.045f, 0.3f, 0.19f), mat, new Vector3(fx, yTop, 0.14f));
                    }
                    else if (kind == 3)
                    {
                        // Trofeo: base dorada + esfera de color encima.
                        const float baseH = 0.08f;
                        KitBuilder.Part(shelf.transform, "Trophy_base_" + row + "_" + i, new Vector3(0.1f,  baseH, 0.1f),  "M_MetalCream", new Vector3(fx, yTop,         0.14f));
                        KitBuilder.Part(shelf.transform, "Trophy_ball_" + row + "_" + i, new Vector3(0.13f, 0.13f, 0.13f), mat,            new Vector3(fx, yTop + baseH, 0.14f));
                    }
                    else
                    {
                        // Chibi: cuerpito bajo + cabezota.
                        const float bodyH = 0.11f;
                        KitBuilder.Part(shelf.transform, "Chibi_body_" + row + "_" + i, new Vector3(0.11f, bodyH, 0.11f), mat, new Vector3(fx, yTop,         0.14f));
                        KitBuilder.Part(shelf.transform, "Chibi_head_" + row + "_" + i, new Vector3(0.18f, 0.2f,  0.18f), mat, new Vector3(fx, yTop + bodyH, 0.14f));
                    }
                }
            }
            AddBoxCollider(shelf, new Vector3(2.5f, shelfH, 0.36f), new Vector3(0f, shelfH * 0.5f, 0.15f));
            K.shelfFunkos = SavePrefab(shelf, KitFolder, true);

            // Cafetera moka: base ancha metálica + cuerpo cilíndrico + tapa oscura. Pivote abajo (Y es base del mesh).
            var cm = new GameObject("CoffeeMaker");
            KitBuilder.Part(cm.transform, "Base",   new Vector3(0.14f, 0.10f,  0.14f), "M_Dark",       new Vector3(0f,   0f,    0f));     // Y=0..0.10
            KitBuilder.Part(cm.transform, "Belt",   new Vector3(0.15f, 0.025f, 0.15f), "M_MetalCream", new Vector3(0f,   0.10f, 0f));     // Y=0.10..0.125
            KitBuilder.Part(cm.transform, "Pot",    new Vector3(0.12f, 0.14f,  0.12f), "M_MetalCream", new Vector3(0f,   0.125f, 0f));    // Y=0.125..0.265
            KitBuilder.Part(cm.transform, "Handle", new Vector3(0.05f, 0.05f,  0.1f),  "M_Dark",       new Vector3(0.09f, 0.17f, 0f));    // asa a la altura media del pot
            KitBuilder.Part(cm.transform, "Spout",  new Vector3(0.04f, 0.04f,  0.08f), "M_Dark",       new Vector3(-0.08f, 0.22f, 0f));   // pico cerca de la boca del pot
            KitBuilder.Part(cm.transform, "Lid",    new Vector3(0.10f, 0.03f,  0.10f), "M_Dark",       new Vector3(0f,   0.265f, 0f));    // Y=0.265..0.295
            AddBoxCollider(cm, new Vector3(0.2f, 0.30f, 0.16f), new Vector3(0f, 0.15f, 0f));
            K.coffeeMaker = SavePrefab(cm, KitFolder, true);

            // Letrero de cumpleaños del mes: tablero blanco enmarcado con 4 globitos pegados arriba.
            // Pivote abajo: la Y de cada pieza es su BASE. El texto se añade en la escena con KitBuilder.Text.
            var bms = new GameObject("BirthdayMonthSign");
            KitBuilder.Part(bms.transform, "Frame", new Vector3(1.6f, 1.1f, 0.04f), "M_DoorWood", new Vector3(0f, 0f, 0f));            // Y=0..1.1
            KitBuilder.Part(bms.transform, "Board", new Vector3(1.5f, 1.0f, 0.015f), "M_Paper",    new Vector3(0f, 0.05f, 0.025f));    // Y=0.05..1.05 (margen 5 cm)
            var ballColors = new[] { "M_CdsFigureRed", "M_CdsFigureBlue", "M_CdsFigureYellow", "M_CdsFigureGreen", "M_CdsFigurePurple" };
            for (int i = 0; i < 4; i++)
            {
                string c = ballColors[i % ballColors.Length];
                float bx = -0.6f + i * 0.4f;
                KitBuilder.Part(bms.transform, "Balloon_" + i, new Vector3(0.1f, 0.12f, 0.1f), c, new Vector3(bx, 0.95f, 0.035f));              // Y=0.95..1.07
                KitBuilder.Part(bms.transform, "BalloonString_" + i, new Vector3(0.006f, 0.1f, 0.006f), "M_Dark", new Vector3(bx, 0.85f, 0.035f));// Y=0.85..0.95
            }
            AddBoxCollider(bms, new Vector3(1.6f, 1.1f, 0.06f), new Vector3(0f, 0.55f, 0f));
            K.birthdayMonthSign = SavePrefab(bms, KitFolder, true);

            // Platos sucios: pila de tres platos + una taza y un tenedor. Detalle de ambientación en la oficina de Mireles.
            var dishes = new GameObject("DirtyDishes");
            for (int i = 0; i < 3; i++)
            {
                float y = 0.02f + i * 0.025f;
                KitBuilder.Part(dishes.transform, "Plate_" + i, new Vector3(0.22f, 0.015f, 0.22f), "M_Porcelain", new Vector3(i * 0.015f, y, i * 0.005f));
            }
            KitBuilder.Part(dishes.transform, "Mug_Body", new Vector3(0.09f, 0.11f, 0.09f), "M_Porcelain", new Vector3(0.18f, 0.055f, 0.02f));
            KitBuilder.Part(dishes.transform, "Mug_Handle", new Vector3(0.03f, 0.06f, 0.03f), "M_Porcelain", new Vector3(0.24f, 0.055f, 0.02f));
            KitBuilder.Part(dishes.transform, "Fork", new Vector3(0.12f, 0.01f, 0.025f), "M_MetalCream", new Vector3(-0.12f, 0.025f, 0.09f), false, null, new Vector3(0f, 18f, 0f));
            // Mancha de café simulada con un plato marrón plano (manchón).
            KitBuilder.Part(dishes.transform, "Stain", new Vector3(0.25f, 0.002f, 0.18f), "M_Dark", new Vector3(0.05f, 0.001f, -0.1f), false, null, new Vector3(0f, 25f, 0f));
            AddBoxCollider(dishes, new Vector3(0.6f, 0.2f, 0.4f), new Vector3(0.05f, 0.1f, 0f));
            K.dirtyDishes = SavePrefab(dishes, KitFolder, true);

            // Pila gigante de hojas (oficina de Narváez).
            var papers = new GameObject("PaperStack");
            for (int i = 0; i < 24; i++)
            {
                float y = 0.01f + i * 0.015f;
                float offX = (Mathf.PerlinNoise(i * 0.41f, 0f) - 0.5f) * 0.05f;
                float offZ = (Mathf.PerlinNoise(0f, i * 0.41f) - 0.5f) * 0.05f;
                float yaw = (Mathf.PerlinNoise(i * 0.19f, 7f) - 0.5f) * 6f;
                KitBuilder.Part(papers.transform, "Sheet_" + i, new Vector3(0.21f, 0.004f, 0.297f), "M_Paper", new Vector3(offX, y, offZ), false, null, new Vector3(0f, yaw, 0f));
            }
            // Una segunda pila a la derecha, más baja.
            for (int i = 0; i < 12; i++)
            {
                float y = 0.01f + i * 0.015f;
                KitBuilder.Part(papers.transform, "Sheet2_" + i, new Vector3(0.21f, 0.004f, 0.297f), "M_Paper", new Vector3(0.33f, y, 0.02f));
            }
            AddBoxCollider(papers, new Vector3(0.8f, 0.5f, 0.45f), new Vector3(0.15f, 0.25f, 0f));
            K.paperStack = SavePrefab(papers, KitFolder, true);

            // Mesa ovalada de la sala de juntas (6 personas).
            var mt = new GameObject("MeetingTable");
            KitBuilder.Part(mt.transform, "Top", new Vector3(2.4f, 0.06f, 1.2f), "M_Wood", new Vector3(0f, 0.75f, 0f));
            KitBuilder.Part(mt.transform, "Base_L", new Vector3(0.6f, 0.73f, 0.6f), "M_Dark", new Vector3(-0.9f, 0f, 0f));
            KitBuilder.Part(mt.transform, "Base_R", new Vector3(0.6f, 0.73f, 0.6f), "M_Dark", new Vector3(0.9f, 0f, 0f));
            AddBoxCollider(mt, new Vector3(2.5f, 0.82f, 1.3f), new Vector3(0f, 0.4f, 0f));
            K.meetingTable = SavePrefab(mt, KitFolder, true);

            // Mini refrigerador blanco. Pivote abajo: cuerpo apoyado en el piso (Y=0..0.85).
            var fridge = new GameObject("MiniFridge");
            KitBuilder.Part(fridge.transform, "Body",   new Vector3(0.55f, 0.85f, 0.55f), "M_CdsWhitePlate", new Vector3(0f,    0f,    0f));       // Y=0..0.85
            KitBuilder.Part(fridge.transform, "Handle", new Vector3(0.04f, 0.3f,  0.04f), "M_Dark",          new Vector3(0.22f, 0.35f, 0.28f));    // Y=0.35..0.65
            AddBoxCollider(fridge, new Vector3(0.6f, 0.85f, 0.6f), new Vector3(0f, 0.425f, 0f));
            K.miniFridge = SavePrefab(fridge, KitFolder, true);

            // Garrafón de agua. Pivote abajo: base apoyada en el piso.
            var jug = new GameObject("WaterJug");
            KitBuilder.Part(jug.transform, "Base",   new Vector3(0.38f, 0.98f, 0.38f), "M_CdsWhitePlate", new Vector3(0f, 0f,    0f));    // Y=0..0.98
            KitBuilder.Part(jug.transform, "Bottle", new Vector3(0.32f, 0.5f,  0.32f), "M_GlassClear",    new Vector3(0f, 0.98f, 0f));    // Y=0.98..1.48
            KitBuilder.Part(jug.transform, "Cap",    new Vector3(0.1f,  0.06f, 0.1f),  "M_Dark",          new Vector3(0f, 1.48f, 0f));    // Y=1.48..1.54
            AddBoxCollider(jug, new Vector3(0.42f, 1.54f, 0.42f), new Vector3(0f, 0.77f, 0f));
            K.waterJug = SavePrefab(jug, KitFolder, true);

            // Gabinete beige alto. Pivote abajo: cuerpo del piso hasta Y=2.0.
            var cab = new GameObject("Cabinet");
            KitBuilder.Part(cab.transform, "Body",    new Vector3(1.0f,  2.0f,  0.42f), "M_CdsWhitePlate", new Vector3(0f,    0f,    0f));       // Y=0..2.0
            KitBuilder.Part(cab.transform, "DoorL",   new Vector3(0.48f, 1.95f, 0.02f), "M_Dark",          new Vector3(-0.24f, 0.025f, 0.22f));  // Y=0.025..1.975
            KitBuilder.Part(cab.transform, "DoorR",   new Vector3(0.48f, 1.95f, 0.02f), "M_Dark",          new Vector3(0.24f,  0.025f, 0.22f));
            KitBuilder.Part(cab.transform, "HandleL", new Vector3(0.04f, 0.08f, 0.04f), "M_MetalCream",    new Vector3(-0.05f, 1.0f,   0.24f));  // Y=1.0..1.08 (altura cómoda)
            KitBuilder.Part(cab.transform, "HandleR", new Vector3(0.04f, 0.08f, 0.04f), "M_MetalCream",    new Vector3(0.05f,  1.0f,   0.24f));
            AddBoxCollider(cab, new Vector3(1.0f, 2.0f, 0.44f), new Vector3(0f, 1.0f, 0f));
            K.cabinet = SavePrefab(cab, KitFolder, true);

            // Panel de recordatorios. Pivote abajo: marco Y=0..1.4 (local). Se coloca a Y=0.9 en la escena para que quede a altura legible.
            var board = new GameObject("ReminderBoard");
            KitBuilder.Part(board.transform, "Frame", new Vector3(2.4f, 1.4f, 0.04f), "M_DoorWood", new Vector3(0f, 0f,    0f));    // Y=0..1.4
            KitBuilder.Part(board.transform, "Cork",  new Vector3(2.3f, 1.3f, 0.02f), "M_CdsCork",  new Vector3(0f, 0.05f, 0.03f)); // Y=0.05..1.35
            // Pequeñas hojas colgadas: 4 columnas × 2 filas dentro del cork.
            var paperColors = new[] { "M_Paper", "M_CdsFigureYellow", "M_Paper", "M_Paper", "M_CdsFigureBlue" };
            int ix = 0;
            for (int cx = 0; cx < 4; cx++)
                for (int cy = 0; cy < 2; cy++)
                {
                    float px = -0.9f + cx * 0.6f;
                    float py = 0.20f + cy * 0.65f;      // filas a Y=0.20 y Y=0.85 (dentro del cork Y=0.05..1.35)
                    var mat = paperColors[ix++ % paperColors.Length];
                    KitBuilder.Part(board.transform, "Pin_" + cx + "_" + cy, new Vector3(0.28f, 0.34f, 0.008f), mat, new Vector3(px, py, 0.05f));
                }
            AddBoxCollider(board, new Vector3(2.4f, 1.4f, 0.1f), new Vector3(0f, 0.7f, 0f));
            K.reminderBoard = SavePrefab(board, KitFolder, true);

            // Pared de cumpleaños: lienzo apoyado en el piso (Y=0..2.8).
            var bw = new GameObject("BirthdayWall");
            KitBuilder.Part(bw.transform, "Panel", new Vector3(10f, 2.8f, 0.04f), "M_CdsBirthday", new Vector3(0f, 0f, 0f), false, new Vector2(1f, 1f));
            K.birthdayWall = SavePrefab(bw, KitFolder, true);

            // Firmas (hojas planas que brillan con la cámara) — comparten la estructura del Nivel 2 pero con IDs propios.
            K.firma1 = CdsSignaturePrefab("Item_FirmaCds1", "M_SignatureA", "firma_cds_1", "Recoger firma");
            K.firma2 = CdsSignaturePrefab("Item_FirmaCds2", "M_SignatureB", "firma_cds_2", "Recoger firma");
            K.firma3 = CdsSignaturePrefab("Item_FirmaCds3", "M_SignatureA", "firma_cds_3", "Recoger firma");
            K.firma4 = CdsSignaturePrefab("Item_FirmaCds4", "M_SignatureB", "firma_cds_4", "Recoger firma");
            K.firma5 = CdsSignaturePrefab("Item_FirmaCds5", "M_SignatureA", "firma_cds_5", "Recoger firma");

            Report.Add("Kit propio del CDS: isla 4p, silla de oficina, escritorio rojo, puerta de vidrio esmerilado, estantería de figurines variada, platos sucios, pila de hojas, cafetera, letrero de cumpleaños del mes, mesa de juntas, mini refri, garrafón, gabinete, panel de recordatorios, pared de cumpleaños y 5 firmas.");
        }

        static GameObject CdsSignaturePrefab(string name, string material, string itemId, string prompt)
        {
            var root = new GameObject(name);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Sheet";
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            quad.transform.localPosition = new Vector3(0f, 0.003f, 0f);
            quad.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(0.21f, 0.297f, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialFactory.Get(material);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            AddBoxCollider(root, new Vector3(0.26f, 0.05f, 0.34f), new Vector3(0f, 0.025f, 0f));

            var itemPath = DataFolder + "/Items/Item_" + name.Substring("Item_".Length) + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(itemPath);
            var pick = root.AddComponent<PickupItem>();
            EdUtil.Set(pick, "item", item);
            EdUtil.Set(pick, "prompt", prompt);
            var reveal = root.AddComponent<CameraRevealable>();
            EdUtil.Set(reveal, "auraMaterial", MaterialFactory.Get("M_CameraAura"));
            EdUtil.Set(reveal, "auraSize", 0.6f);
            return SavePrefab(root, InteractFolder, false);
        }

        // =====================================================================================================
        // Datos: objetos, notas, misión, enemigos y ajustes del Nivel 8
        // =====================================================================================================
        static void BuildData()
        {
            EdUtil.EnsureFolder(DataFolder + "/Items"); EdUtil.EnsureFolder(DataFolder + "/Notes");
            EdUtil.EnsureFolder(DataFolder + "/Missions"); EdUtil.EnsureFolder(DataFolder + "/Enemies");

            // Las 5 firmas se reparten aleatoriamente entre 9 ubicaciones (SignatureSpawner), así que el displayName no se liga a
            // una oficina concreta. Cada una tiene una descripción distinta para variedad.
            firmaItem1 = EdUtil.LoadOrCreate<ItemDefinition>(DataFolder + "/Items/Item_FirmaCds1.asset");
            firmaItem1.id = "firma_cds_1"; firmaItem1.displayName = "Firma del CDS"; firmaItem1.persists = false;
            firmaItem1.description = "Una firma olvidada sobre un escritorio. La tinta aún huele a reciente.";
            firmaItem2 = EdUtil.LoadOrCreate<ItemDefinition>(DataFolder + "/Items/Item_FirmaCds2.asset");
            firmaItem2.id = "firma_cds_2"; firmaItem2.displayName = "Firma del CDS"; firmaItem2.persists = false;
            firmaItem2.description = "Firma arrugada bajo una pila de hojas. El trazo tiembla.";
            firmaItem3 = EdUtil.LoadOrCreate<ItemDefinition>(DataFolder + "/Items/Item_FirmaCds3.asset");
            firmaItem3.id = "firma_cds_3"; firmaItem3.displayName = "Firma del CDS"; firmaItem3.persists = false;
            firmaItem3.description = "Una firma olvidada sobre la mesa de juntas. Alguien escribió encima.";
            firmaItem4 = EdUtil.LoadOrCreate<ItemDefinition>(DataFolder + "/Items/Item_FirmaCds4.asset");
            firmaItem4.id = "firma_cds_4"; firmaItem4.displayName = "Firma del CDS"; firmaItem4.persists = false;
            firmaItem4.description = "Firma con restos de café seco. Huele a oficina vacía.";
            firmaItem5 = EdUtil.LoadOrCreate<ItemDefinition>(DataFolder + "/Items/Item_FirmaCds5.asset");
            firmaItem5.id = "firma_cds_5"; firmaItem5.displayName = "Firma del CDS"; firmaItem5.persists = false;
            firmaItem5.description = "Firma tachada y vuelta a firmar. Como si dudara de su propio nombre.";
            EditorUtility.SetDirty(firmaItem1); EditorUtility.SetDirty(firmaItem2); EditorUtility.SetDirty(firmaItem3); EditorUtility.SetDirty(firmaItem4); EditorUtility.SetDirty(firmaItem5);
            AssetDatabase.SaveAssets();
            // Las firmas apuntan a estos assets: los prefabs se regeneran después de crearlos.
            K.firma1 = CdsSignaturePrefab("Item_FirmaCds1", "M_SignatureA", "firma_cds_1", "Recoger firma");
            K.firma2 = CdsSignaturePrefab("Item_FirmaCds2", "M_SignatureB", "firma_cds_2", "Recoger firma");
            K.firma3 = CdsSignaturePrefab("Item_FirmaCds3", "M_SignatureA", "firma_cds_3", "Recoger firma");
            K.firma4 = CdsSignaturePrefab("Item_FirmaCds4", "M_SignatureB", "firma_cds_4", "Recoger firma");
            K.firma5 = CdsSignaturePrefab("Item_FirmaCds5", "M_SignatureA", "firma_cds_5", "Recoger firma");

            noteReminder = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Cds_Reminder.asset");
            noteReminder.id = "cds_reminder"; noteReminder.title = "Panel de recordatorios"; noteReminder.optional = false;
            noteReminder.body = "PRÓXIMAS ENTREGAS:\n  · Firmas de salida — URGENTE\n  · Cumpleaños de nadie — hoy\n\nLa puerta de atrás solo se abre con las tres firmas.\nNo olvides pasar por la sala de juntas.";
            noteMonitorA = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Cds_MonitorA.asset");
            noteMonitorA.id = "cds_monitor_a"; noteMonitorA.title = "Monitor de la isla 3"; noteMonitorA.optional = true;
            noteMonitorA.body = "// TODO: terminar el reporte antes de salir\n// WARN: ¿quién abrió este archivo?\n// > player: aún aquí\n// > player: aún aquí\n// > player: aún aquí";
            noteMonitorB = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Cds_MonitorB.asset");
            noteMonitorB.id = "cds_monitor_b"; noteMonitorB.title = "Monitor de la oficina"; noteMonitorB.optional = true;
            noteMonitorB.body = "ERROR 0: alumno no encontrado\nERROR 0: alumno no encontrado\nERROR 0: alumno no encontrado\n\n(El cursor parpadea sobre tu nombre.)";
            EditorUtility.SetDirty(noteReminder); EditorUtility.SetDirty(noteMonitorA); EditorUtility.SetDirty(noteMonitorB);

            // Hostil del CDS: valores explícitos (PLAN_BALANCEO §3.4). No se derivan del Nivel 2: el CDS es el último nivel y necesita
            // su propia IA sin arrastrar cambios de otros niveles. Loseight 2.5 s da ventana de escape al romper visión.
            string hostilPath = DataFolder + "/Enemies/Enemy_ProfesorHostil_Nivel8.asset";
            enemyHostile = EdUtil.LoadOrCreate<EnemyDefinition>(hostilPath);
            enemyHostile.patrolSpeed = 1.35f;
            enemyHostile.investigateSpeed = 1.9f;
            enemyHostile.chaseSpeed = 3.5f;
            enemyHostile.viewDistance = 14f;
            enemyHostile.fieldOfView = 100f;
            enemyHostile.instantDetectRange = 2.5f;
            enemyHostile.awarenessPerSecond = 1.2f;
            enemyHostile.lightMultiplier = 2f;
            enemyHostile.crouchMultiplier = 0.55f;
            enemyHostile.runMultiplier = 1.5f;
            enemyHostile.hearingMultiplier = 1f;
            enemyHostile.lightNoticeRange = 14f;
            enemyHostile.investigateLookSeconds = 2.5f;
            enemyHostile.loseSightSeconds = 2.5f;
            enemyHostile.searchSeconds = 8f;
            enemyHostile.searchRadius = 6f;
            enemyHostile.catchDistance = 1.1f;
            enemyHostile.waypointWait = new Vector2(0.6f, 2.2f);
            enemyHostile.randomWaypointChance = 0.2f;
            EditorUtility.SetDirty(enemyHostile);

            // Profesor Principal (jefe, PLAN_BALANCEO §3.4): más rápido, mayor visión y conciencia que el hostil normal.
            // El único profesor que supera 3.5 m/s (jugador corre a 3.5).
            string bossPath = DataFolder + "/Enemies/Enemy_ProfesorPrincipal_Nivel8.asset";
            enemyBoss = EdUtil.LoadOrCreate<EnemyDefinition>(bossPath);
            enemyBoss.patrolSpeed = 1.8f;
            enemyBoss.investigateSpeed = 2.4f;
            enemyBoss.chaseSpeed = 3.8f;
            enemyBoss.viewDistance = 16f;
            enemyBoss.fieldOfView = 100f;
            enemyBoss.instantDetectRange = 2.5f;
            enemyBoss.awarenessPerSecond = 1.4f;
            enemyBoss.lightMultiplier = 2f;
            enemyBoss.crouchMultiplier = 0.55f;
            enemyBoss.runMultiplier = 1.5f;
            enemyBoss.hearingMultiplier = 1f;
            enemyBoss.lightNoticeRange = 14f;
            enemyBoss.investigateLookSeconds = 2.5f;
            enemyBoss.loseSightSeconds = 3f;
            enemyBoss.searchSeconds = 8f;
            enemyBoss.searchRadius = 6f;
            enemyBoss.catchDistance = 1.1f;
            enemyBoss.waypointWait = new Vector2(0.6f, 2.2f);
            enemyBoss.randomWaypointChance = 0.2f;
            EditorUtility.SetDirty(enemyBoss);

            mission8 = EdUtil.LoadOrCreate<MissionDefinition>(DataFolder + "/Missions/Mission_Level08.asset");
            mission8.id = "m08_cds";
            mission8.title = "Encuentra la salida real del CDS.";
            mission8.summary = "Reúne las 5 firmas repartidas por el CDS, lee el panel de recordatorios y cruza la puerta oculta detrás de la pared de cumpleaños.";
            mission8.objectives = new[]
            {
                new ObjectiveDefinition { id = "collect_signatures_cds", description = "Encuentra las 5 FIRMAS del CDS.",
                    hint = "Están repartidas entre las oficinas y la sala de juntas. Brillan en verde con la cámara.", targetLabel = "" },
                new ObjectiveDefinition { id = "read_reminder", description = "Lee el panel de recordatorios.",
                    hint = "El panel de corcho está junto al dispensador de agua, al norte del pasillo de oficinas.", targetLabel = "" },
                new ObjectiveDefinition { id = "reach_exit", description = "Cruza la puerta real del CDS.",
                    hint = "La salida está oculta detrás de la pared de cumpleaños.", targetLabel = "" },
            };
            EditorUtility.SetDirty(mission8);

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(EdUtil.Root + "/Resources/LevelCatalog.asset");
            if (catalog == null) throw new Exception("No existe Resources/LevelCatalog.asset. Ejecuta antes «Construir Nivel 1 (todo)».");

            level8 = catalog.Get(8);
            if (level8 == null) throw new Exception("El catálogo no tiene el Nivel 8 (CDS).");
            level8.levelIndex = 8;
            level8.displayName = "CDS";
            level8.sceneName = "Level_08_CDS";
            level8.mission = mission8;
            level8.teacherCount = 3;        // PLAN_BALANCEO §3.4: hostil + inofensivo + Profesor Principal.
            level8.returnsToHub = false;    // nivel final: no vuelve a la biblioteca
            level8.isHub = false;
            level8.isCheckpoint = false;
            level8.briefingIntro = "Encuentra la salida real del CDS. Reúne las 5 firmas y cruza la puerta oculta.";
            level8.completionMessage = "Cruzaste la puerta real del CDS.\n\nEl campus respira tranquilo otra vez. Volviste a casa.\n\nFin de Aula 0.";
            EditorUtility.SetDirty(level8);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Report.Add("Datos del Nivel 8 listos (5 firmas, 3 notas, misión de 3 objetivos, hostil + jefe con valores explícitos).");
        }

        // =====================================================================================================
        // Escena
        // =====================================================================================================
        static Transform Group(string name) => new GameObject(name).transform;

        static GameObject Inst(GameObject prefab, Transform parent, float x, float y, float z, float yaw = 0f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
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

        static void SetStrings(UnityEngine.Object target, string field, string[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Report.Add($"ERROR: {target.GetType().Name} no tiene el campo '{field}'."); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildScene()
        {
            rng = new System.Random(20_26);
            EdUtil.EnsureFolder(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            gWalls = Group("Environment_Walls"); gFloors = Group("Environment_Floors"); gCeil = Group("Environment_Ceiling");
            gFurn = Group("Furniture"); gProps = Group("Props_Narrative"); gInter = Group("Interactables");
            gLights = Group("Lighting"); gAudio = Group("Audio"); gSys = Group("_Systems"); gEnemies = Group("Enemies");
            gProbes = Group("Probes"); gSpawn = Group("SignatureSpawnPoints"); gHide = Group("HideSpots");

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.09f, 0.075f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.028f;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.045f);
            RenderSettings.reflectionIntensity = 0.7f;

            BuildFloorsAndCeilings();
            BuildPerimeterWalls();
            BuildOfficeShells();
            BuildNorthZone();
            BuildIslands();
            BuildOfficeInteriors();
            BuildDispenserArea();
            BuildPaneledDecor();
            BuildBirthdayWallAndExit();
            BuildHideSpots();
            BuildSystems();
            BuildPlayer();
            BuildAudio();
            BuildProbes();
            BuildNavMeshAndTeachers();

            Report.Add($"Luminarias: {litCount} encendidas, {deadCount} apagadas, {flickerCount} parpadeantes.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Report.Add("Escena guardada: " + ScenePath);
        }

        // ---------- Suelos, techos y luminarias ----------
        // Coinciden con la grid de BuildFloorsAndCeilings (X = 3+6k, Z = 3+5.5k y Z = 26 en la franja norte).
        static readonly Vector2[] FlickerSpots =
        {
            new Vector2(9f, 8.5f),   // isla NW-centro
            new Vector2(21f, 16f),   // justo frente a Mireles
            new Vector2(33f, 18.5f), // pasillo frente a Nath
            new Vector2(15f, 3f),    // esquina SW frente a la oficina abandonada
            new Vector2(27f, 18.5f), // esquina NE
            new Vector2(3f, 14f),    // pegado a los gabinetes del oeste
            new Vector2(39f, 24.5f), // sobre el área del dispensador (luz macabra junto al letrero)
            new Vector2(39f, 26f),   // franja norte, zona de escaleras
        };

        static void Fixture(float x, float z, bool alongX, float litChance)
        {
            bool flicker = false;
            foreach (var f in FlickerSpots) if (Mathf.Abs(f.x - x) < 1.1f && Mathf.Abs(f.y - z) < 1.1f) { flicker = true; break; }
            float yaw = alongX ? 0f : 90f;
            if (flicker)
            {
                Inst(K.fixtureFlicker, gLights, x, 0f, z, yaw);
                flickerCount++;
                return;
            }
            bool lit = rng.NextDouble() < litChance;
            var go = Inst(lit ? K.fixtureLit : K.fixtureDead, gCeil, x, 0f, z, yaw);
            if (lit) litCount++;
            else
            {
                deadCount++;
                if (rng.NextDouble() < 0.35) go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() * 14.0 - 7.0));
            }
        }

        static void BuildFloorsAndCeilings()
        {
            // Hall principal (islas + pasillo de oficinas): BALDOSA BLANCA BRILLANTE como las fotos reales del CDS.
            float hallW = HallMaxX - HallMinX;
            float hallD = HallNorthZ - HallSouthZ;
            float hallCx = (HallMinX + HallMaxX) * 0.5f;
            float hallCz = (HallSouthZ + HallNorthZ) * 0.5f;
            var hall = Box(gFloors, "Floor_Hall", new Vector3(hallW, 0.2f, hallD), "M_CdsFloorWhite", new Vector3(hallCx, -0.2f, hallCz), true, new Vector2(2.4f, 2.4f));
            hall.AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Tile;
            Box(gCeil, "Ceiling_Hall", new Vector3(hallW, 0.1f, hallD), "M_CdsCeilingGrid", new Vector3(hallCx, H, hallCz), false, new Vector2(3f, 3f));

            // Franja norte (entrada + sala de juntas + CDS Food): mismo piso blanco para consistencia visual.
            float northD = NorthMaxZ - HallNorthZ;
            float northCz = (HallNorthZ + NorthMaxZ) * 0.5f;
            var north = Box(gFloors, "Floor_North", new Vector3(hallW, 0.2f, northD), "M_CdsFloorWhite", new Vector3(hallCx, -0.2f, northCz), true, new Vector2(2.4f, 2.4f));
            north.AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Tile;
            Box(gCeil, "Ceiling_North", new Vector3(hallW, 0.1f, northD), "M_CdsCeilingGrid", new Vector3(hallCx, H, northCz), false, new Vector2(3f, 3f));

            // Luminarias: rejilla ajustada al nuevo tamaño (X cada 6 m, Z cada 5 m en el hall; 1 fila en la franja norte).
            for (int gx = 0; gx < 9; gx++)
                for (int gz = 0; gz < 5; gz++)
                    Fixture(3f + gx * 6f, 3f + gz * 5f, true, 0.82f);
            for (int gx = 0; gx < 9; gx++)
                Fixture(3f + gx * 6f, 30f, true, 0.85f);
        }

        // ---------- Muros ----------
        struct Op { public float at, width; public int type; }
        static Op DoorOp(float at) => new Op { at = at, width = 1.1f, type = 0 };
        static Op TallDoorOp(float at) => new Op { at = at, width = 1.1f, type = 3 };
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
                if (op.type == 0) Inst(K.doorFrame, gWalls, c.x, 0f, c.y, yaw);
                else if (op.type == 3) Inst(K.doorFrameTall, gWalls, c.x, 0f, c.y, yaw);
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

        static void BuildPerimeterWalls()
        {
            // Oeste completo.
            WallRun(HallMinX, HallSouthZ, HallMinX, NorthMaxZ);
            // Este completo (de 0 a 30). Las oficinas se "pegan" por dentro; su fondo lo da este muro.
            WallRun(HallMaxX, HallSouthZ, HallMaxX, NorthMaxZ);
            // Sur (pared de cumpleaños): aquí dejamos un GapOp central (X=24..26) donde irá la puerta oculta.
            WallRun(HallMinX, HallSouthZ, HallMaxX, HallSouthZ, GapOp(24f, 2f));
            // Norte: muro completo con la entrada clausurada (muro ciego); el hueco de escaleras es también muro.
            WallRun(HallMinX, NorthMaxZ, HallMaxX, NorthMaxZ);

            // Postes de esquina.
            foreach (var p in new[] { new Vector2(HallMinX, HallSouthZ), new Vector2(HallMinX, NorthMaxZ), new Vector2(HallMaxX, HallSouthZ), new Vector2(HallMaxX, NorthMaxZ) })
                Box(gWalls, "Post", new Vector3(0.25f, H, 0.25f), "M_WallWhite", new Vector3(p.x, 0f, p.y), true, new Vector2(1f, 1f));

            // Divisor norte-centro: separa la franja norte del hall principal (50 m de largo). Ventanales de 4 m y 3 pasos.
            WallRun(HallMinX, HallNorthZ, HallMaxX, HallNorthZ,
                WinOp(1f, 4f),                  // ventanal sala de juntas (oeste)
                WinOp(6f, 4f),                  // ventanal CDS Food
                GapOp(14f, 4f),                 // paso: CDS Food al hall
                WinOp(19f, 4f),                 // ventanal zona islas
                GapOp(27f, 4f),                 // paso principal frente a la entrada (centro)
                WinOp(32f, 4f),                 // ventanal este
                GapOp(41f, 2.5f),               // paso al pasillo de oficinas (desde escaleras) — ampliado de 2 a 2.5 m
                WinOp(45f, 4f));                // ventanal pasillo oficinas

            // Divisor sala de juntas (vertical, X = 14). GapOp al norte: entrada desde el CDS Food. Puerta ampliada de 1.2 a 2.5 m.
            WallRun(MeetingMaxX, HallNorthZ, MeetingMaxX, NorthMaxZ, WinOp(1f, 2f), GapOp(4f, 2.5f));
            // Divisor CDS Food / zona escaleras (vertical, X = 28).
            WallRun(FoodMaxX, HallNorthZ, FoodMaxX, NorthMaxZ, WinOp(2f, 2f));
            // Divisor hueco de escaleras (vertical, X = 40), cerrado (no se puede subir).
            WallRun(StairsMinX, HallNorthZ, StairsMinX, NorthMaxZ);
        }

        // ---------- Oficinas ----------
        static void BuildOfficeShells()
        {
            // Pasillo frente a las oficinas: X=40..50. Oficinas de ancho variable (ver Offices[]). Al norte, Z=23..26 queda como
            // área del dispensador/panel/letrero (no es oficina).
            // Divisores horizontales DERIVADOS de Offices (perpendiculares al muro X=40):
            //   z = 0, 2.5, 5, 7.5, 10, 12.5, 15, 17.5, 20, 23, 26.
            var divSet = new HashSet<float> { HallSouthZ, HallNorthZ, DispenserAreaZ0 };
            foreach (var o in Offices)
            {
                divSet.Add(o.z - o.width * 0.5f);
                divSet.Add(o.z + o.width * 0.5f);
            }
            var divList = new List<float>(divSet); divList.Sort();
            foreach (var z in divList)
                if (z > HallSouthZ && z < HallNorthZ)
                    WallRun(OfficesX0, z, HallMaxX, z);

            // Muro X=40 completo (Z=0..26) en una sola pasada. Cada oficina abierta aporta un GapOp de 2 m centrado en su zMid;
            // el área norte del dispensador (Z=23..26) aporta un GapOp ancho que la deja completamente abierta al hall.
            // El prefab K.officeDoor instancia su propio marco encima (sin colliders, decorativo).
            var ops = new List<Op>();
            foreach (var o in Offices)
                if (o.open)
                    ops.Add(GapOp(o.z - 1.0f, 2.0f));  // hueco de 2 m centrado en zMid
            // Área del dispensador: hueco generoso para que se vea como extensión del hall.
            ops.Add(GapOp(DispenserAreaZ0 + 0.2f, (DispenserAreaZ1 - DispenserAreaZ0) - 0.4f));
            WallRun(OfficesX0, HallSouthZ, OfficesX0, HallNorthZ, ops.ToArray());

            // Prefabs visuales de puerta y letreros por oficina.
            foreach (var o in Offices)
            {
                float zMid = o.z;
                if (!o.open) continue;
                var door = Inst(K.officeDoor, gWalls, OfficesX0, 0f, zMid, -90f);
                door.name = $"OfficeDoor_{o.label}";
                var text = KitBuilder.Text(door.transform, o.label, 0.07f, new Color(0.2f, 0.15f, 0.08f), new Vector3(0f, 1.80f, 0.12f));
                text.alignment = TextAlignment.Center;
                // La oficina abandonada además luce un cartel "FUERA DE SERVICIO" descolorido.
                if (o.variant == "abandoned")
                {
                    var sign = Inst(K.signPlate, gProps, OfficesX0 - 0.115f, 2.1f, zMid, 90f);
                    var tm = sign.GetComponentInChildren<TextMesh>();
                    tm.text = "FUERA DE\nSERVICIO";
                    tm.color = new Color(0.4f, 0.4f, 0.4f);
                }
            }
        }

        static void BuildOfficeInteriors()
        {
            foreach (var o in Offices)
            {
                if (!o.open) continue;
                float zMid = o.z;
                float xMid = (OfficesX0 + HallMaxX) * 0.5f;
                float wHalf = o.width * 0.5f;

                // Pared interior pintada de color (ambiente de oficina) adosada al muro este.
                string wallMat =
                    o.variant == "funkos"    ? "M_CdsOfficeWallYellow" :
                    o.variant == "abandoned" ? "M_CdsOfficeWallAbandoned" :
                                                "M_CdsOfficeWallPeach";
                // Panel adosado al muro de fondo (X=50): ancho = width - 0.2 m (deja 10 cm a cada lado contra divisores).
                Box(gWalls, $"OfficeBack_{o.label}", new Vector3(0.02f, H - 0.1f, o.width - 0.2f), wallMat, new Vector3(HallMaxX - 0.1f, 0f, zMid), false, null, 0f, false);
                // Paneles decorativos en los dos muros divisorios (al sur y al norte).
                Box(gWalls, $"OfficeWallS_{o.label}", new Vector3(8.5f, H - 0.1f, 0.02f), wallMat, new Vector3(xMid, 0f, zMid - wHalf + 0.1f), false, null, 0f, false);
                Box(gWalls, $"OfficeWallN_{o.label}", new Vector3(8.5f, H - 0.1f, 0.02f), wallMat, new Vector3(xMid, 0f, zMid + wHalf - 0.1f), false, null, 0f, false);

                // Escritorio rojo centrado, mirando al oeste (al jugador que entra).
                var desk = Inst(K.officeDesk, gFurn, xMid + 0.4f, 0f, zMid, 90f);
                desk.name = $"OfficeDesk_{o.label}";

                if (o.variant == "abandoned")
                {
                    BuildAbandonedOffice(o, xMid, zMid, desk);
                }
                else
                {
                    // Sillas: una del profesor (detrás del escritorio) + una visitante (enfrente).
                    // La silla visitor estaba a zMid+0.3 y chocaba con el exitPoint del escondite (atasco en oficinas empty como Mauro).
                    // La muevo a zMid+0.75 (fuera del eje E/O que usa el jugador al salir de bajo el escritorio).
                    Inst(K.officeChair, gFurn, xMid + 1.2f, 0f, zMid, 270f);
                    Inst(K.officeChair, gFurn, xMid - 0.3f, 0f, zMid + 0.75f, 180f);
                    // Escondite bajo el escritorio: el exitPoint se corre al oeste (xMid-1.0) para salir en zona libre entre el desk y
                    // la pared sur de la oficina, lejos de la silla visitor y de los muebles auxiliares (AuxShelf, mesita, etc.).
                    MakeHideSpot(desk, new Vector3(xMid + 0.4f, 0f, zMid), 180f, new Vector3(xMid - 1.0f, 0f, zMid), 0.5f, "Esconderse bajo el escritorio", 75f);

                    if (o.variant == "funkos")      BuildMirelesOffice(xMid, zMid);
                    else if (o.variant == "papers") BuildNarvaezOffice(xMid, zMid);
                    else                            BuildEmptyOffice(o, xMid, zMid);
                }
            }
        }

        static void BuildAbandonedOffice(OfficeDef o, float xMid, float zMid, GameObject desk)
        {
            // Oficina abandonada: silla del profesor volcada, gabinete tirado, papeles en el piso, polvo sobre todo.
            var fallenChair = Inst(K.officeChair, gFurn, xMid + 1.1f, 0f, zMid - 0.3f, 270f);
            fallenChair.transform.rotation = Quaternion.Euler(80f, 270f, 10f);
            fallenChair.name = "FallenChair_Abandoned";
            // Al quedar la silla volcada en el piso, su collider estrangula el voxel del NavMesh dentro de la oficina. Lo quitamos.
            if (fallenChair.TryGetComponent<Collider>(out var fallenChairCol)) UnityEngine.Object.DestroyImmediate(fallenChairCol);

            // Gabinete pequeño volcado al fondo (sin colliders para que el agente IA no se atore).
            var fallen = Box(gFurn, "FallenCabinet_Abandoned", new Vector3(0.4f, 0.9f, 0.5f), "M_CdsWhitePlate", new Vector3(xMid - 1.2f, 0f, zMid - 0.6f), false, null, 0f, true);
            fallen.transform.rotation = Quaternion.Euler(0f, 25f, 72f);

            // Papeles tirados por el piso (planos, sin collider).
            for (int i = 0; i < 9; i++)
            {
                float px = xMid - 2.0f + (float)(rng.NextDouble() * 3.8);
                float pz = zMid - 1.0f + (float)(rng.NextDouble() * 2.0);
                Box(gFurn, $"FloorPaper_Abandoned_{i}", new Vector3(0.21f, 0.004f, 0.297f), "M_Paper", new Vector3(px, 0.006f, pz), false, null, (float)(rng.NextDouble() * 360.0), true);
            }

            // Polvo: una capa muy delgada gris sobre el escritorio (desk top = Y=0.81).
            Box(gFurn, "Dust_Desk_Abandoned", new Vector3(1.4f, 0.004f, 0.7f), "M_CdsDust", new Vector3(xMid + 0.4f, 0.81f, zMid), false, null, 0f, true);

            // Taza rota olvidada sobre el escritorio (dos pedazos, apoyados en el top a Y=0.81).
            KitBuilder.Part(gFurn, "BrokenMug_A_Abandoned", new Vector3(0.08f, 0.05f, 0.08f), "M_Porcelain", new Vector3(xMid + 0.2f, 0.81f, zMid + 0.1f));
            KitBuilder.Part(gFurn, "BrokenMug_B_Abandoned", new Vector3(0.05f, 0.04f, 0.06f), "M_Porcelain", new Vector3(xMid + 0.35f, 0.81f, zMid + 0.2f));

            // Escondite igual: bajo el escritorio (aún sirve como refugio). ExitPoint al oeste, lejos del gabinete tirado.
            MakeHideSpot(desk, new Vector3(xMid + 0.4f, 0f, zMid), 180f, new Vector3(xMid - 1.0f, 0f, zMid), 0.5f, "Esconderse bajo el escritorio", 75f);
            // Sin SigPoint: la oficina abandonada no tiene firma.
        }

        static void BuildMirelesOffice(float xMid, float zMid)
        {
            // Oficina de Mireles (funkos): estantería al fondo, 3 cafeteras en el escritorio, 2 pilas de platos sucios, nota de monitor.
            Inst(K.shelfFunkos, gFurn, xMid + 0.5f, 0f, zMid - 0.9f, 0f).name = "ShelfFunkos_Mireles";

            // El escritorio rojo tiene su superficie a Y=0.81 (Top centrado en Y=0.75 con grosor 0.06, pivote abajo). Lo que va encima
            // debe apoyarse a Y=0.81, no a Y=0.78 (o quedaría parcialmente hundido en el escritorio).
            const float deskTopY = 0.81f;

            // 3 cafeteras en fila al borde oeste del escritorio.
            for (int i = 0; i < 3; i++)
            {
                var coffee = Inst(K.coffeeMaker, gFurn, xMid - 0.55f + i * 0.23f, deskTopY, zMid + 0.25f, (float)(rng.NextDouble() * 50.0 - 25.0));
                coffee.name = "CoffeeMaker_Mireles_" + i;
            }

            // Platos sucios: una pila sobre el escritorio + otra sobre una mesita auxiliar al suroeste.
            var dishes1 = Inst(K.dirtyDishes, gFurn, xMid - 0.05f, deskTopY, zMid - 0.15f, (float)(rng.NextDouble() * 30.0 - 15.0));
            dishes1.name = "DirtyDishes_Mireles_1";

            // Mesita auxiliar de 0.65 m de alto: su superficie queda a Y=0.65 (pivote abajo).
            // Mesita auxiliar: se corre más al norte (zMid+0.9) para dejar el corredor del exitPoint (xMid-1.0, zMid) libre.
            Box(gFurn, "SideTable_Mireles", new Vector3(0.7f, 0.65f, 0.45f), "M_Wood", new Vector3(xMid - 1.1f, 0f, zMid + 0.9f), true, null, 0f, true);
            var dishes2 = Inst(K.dirtyDishes, gFurn, xMid - 1.1f, 0.65f, zMid + 0.9f, (float)(rng.NextDouble() * 360.0));
            dishes2.name = "DirtyDishes_Mireles_2";

            // Notas y firma.
            PlaceNote(noteMonitorB, new Vector3(xMid + 1.0f, 1.1f, zMid - 0.2f), 180f);
            SigPoint("Oficina de Mireles", new Vector3(xMid - 0.9f, 0.006f, zMid - 0.25f), Quaternion.Euler(0f, 180f, 0f));
        }

        static void BuildNarvaezOffice(float xMid, float zMid)
        {
            // Oficina de Narváez (papers): Narváez es más ancha (3 m). Muebles al fondo (z=zMid-1.1) y silla extra al norte,
            // dejando el corredor del exitPoint libre.
            Box(gFurn, "AuxTable_Narvaez", new Vector3(1.6f, 0.7f, 0.6f), "M_CdsDeskRed", new Vector3(xMid - 1.8f, 0f, zMid - 1.1f), true, null, 0f, true);
            Inst(K.paperStack, gFurn, xMid - 1.8f, 0.70f, zMid - 1.1f, 0f).name = "PaperStack_Narvaez";
            Inst(K.cabinet, gFurn, xMid + 1.5f, 0f, zMid - 1.2f, 180f).name = "Cabinet_Narvaez";
            Inst(K.officeChair, gFurn, xMid - 0.4f, 0f, zMid + 0.9f, 180f).name = "VisitorChair_Extra_Narvaez";
            SigPoint("Oficina de Narváez", new Vector3(xMid - 0.5f, 0.006f, zMid - 0.4f), Quaternion.Euler(0f, 90f, 0f));
        }

        static void BuildEmptyOffice(OfficeDef o, float xMid, float zMid)
        {
            // Oficinas de profesor común (Stamfer, Rogel, Carsimax, Bahena, Coker, Nath): escritorio + gabinete pequeño + firma.
            // El gabinete auxiliar se pega al FONDO (xMid-1.7, zMid-1.0) para liberar el corredor del exitPoint en (xMid-1.0, zMid).
            Box(gFurn, $"AuxShelf_{o.label}", new Vector3(0.6f, 1.2f, 0.4f), "M_CdsWhitePlate", new Vector3(xMid - 1.7f, 0f, zMid - 1.0f), true, null, 0f, true);
            SigPoint($"Oficina de {o.label}", new Vector3(xMid - 0.5f, 0.006f, zMid - 0.2f), Quaternion.Euler(0f, 0f, 0f));
        }

        // ---------- Área norte del pasillo de oficinas: dispensador + letrero de cumpleaños del mes + panel de recordatorios ----------
        static void BuildDispenserArea()
        {
            float xMid = (OfficesX0 + HallMaxX) * 0.5f;        // 45
            float zMid = (DispenserAreaZ0 + DispenserAreaZ1) * 0.5f;  // 24.5

            // Panel de recordatorios: en la pared NORTE del área (Z=26), al fondo, mirando al jugador que entra desde el hall.
            // Antes estaba en el muro X=40 pero su collider chocaba con el GapOp de entrada. Y=0.9 → el panel va a Y=0.9..2.3.
            float reminderX = 44f;
            var board = Inst(K.reminderBoard, gProps, reminderX, 0.9f, DispenserAreaZ1 - 0.1f, 180f);
            board.name = "ReminderBoard_CDS";
            PlaceNote(noteReminder, new Vector3(reminderX, 1.3f, DispenserAreaZ1 - 0.22f), 180f, completesObjectiveId: "read_reminder");

            // Dispensador de agua: al centro del área, apoyado en el piso (Y=0..1.54).
            var jug = Inst(K.waterJug, gFurn, xMid - 1.2f, 0f, zMid - 0.4f, 0f);
            jug.name = "WaterJug_DispenserArea";

            // Letrero de cumpleaños del mes: pegado a la pared este (X=50), mirando al oeste. Base a Y=1.0 → top a Y=2.1.
            var bms = Inst(K.birthdayMonthSign, gProps, HallMaxX - 0.08f, 1.0f, zMid, -90f);
            bms.name = "BirthdayMonthSign";
            var title = KitBuilder.Text(bms.transform, "CUMPLEAÑOS\nDEL MES", 0.075f, new Color(0.08f, 0.09f, 0.4f), new Vector3(0f, 0.78f, -0.03f));
            title.alignment = TextAlignment.Center;
            var names = KitBuilder.Text(bms.transform, "· Mireles\n· Narváez\n· Coker", 0.055f, new Color(0.15f, 0.15f, 0.15f), new Vector3(0f, 0.38f, -0.03f));
            names.alignment = TextAlignment.Center;

            // Mesita baja con un vaso descartable debajo del letrero (sabor al "corner cumpleañero" real).
            Box(gFurn, "BdayStool_DispenserArea", new Vector3(0.55f, 0.55f, 0.55f), "M_Wood", new Vector3(HallMaxX - 0.6f, 0f, zMid), true, null, 0f, true);
            KitBuilder.Part(gFurn, "BdayCup_DispenserArea", new Vector3(0.08f, 0.1f, 0.08f), "M_Porcelain", new Vector3(HallMaxX - 0.6f, 0.55f, zMid - 0.1f));
        }

        // ---------- Franja norte: sala de juntas, CDS Food, entrada y escaleras ----------
        static void BuildNorthZone()
        {
            float midZ = (HallNorthZ + NorthMaxZ) * 0.5f;

            // Sala de juntas (X=0..14, Z=26..34): mesa ovalada 6 personas.
            var meet = Inst(K.meetingTable, gFurn, 7f, 0f, midZ + 1f, 0f);
            meet.name = "MeetingTable";
            foreach (var p in new[] { new Vector2(7f, midZ - 0.6f), new Vector2(7f, midZ + 2.6f), new Vector2(4f, midZ + 1f), new Vector2(10f, midZ + 1f) })
                Inst(K.officeChair, gFurn, p.x, 0f, p.y, p.x < 7f ? 90f : (p.x > 7f ? 270f : (p.y < midZ ? 0f : 180f)));
            SigPoint("Sala de juntas", new Vector3(4.5f, 0.006f, midZ - 0.5f), Quaternion.Euler(0f, 20f, 0f));
            var board = Inst(K.whiteboard, gFurn, 3f, 0f, NorthMaxZ - 0.2f, 180f);
            KitBuilder.Text(board.transform, "¿QUIÉN FALTA?", 0.11f, new Color(0.04f, 0.07f, 0.22f), new Vector3(0f, 1.82f, 0.045f));
            // Pizarrón dinámico: muestra la pista del objetivo actual (DynamicHintBoard la reescribe en runtime
            // desde MissionManager.CurrentObjective). Así el jugador no depende solo del tracker del HUD.
            var hintTm = KitBuilder.Text(board.transform, "...", 0.06f, new Color(0.08f, 0.10f, 0.14f), new Vector3(0f, 1.18f, 0.045f));
            hintTm.name = "HintText";
            var hintBoard = board.AddComponent<DynamicHintBoard>();
            EdUtil.Set(hintBoard, "target", hintTm);
            EdUtil.Set(hintBoard, "completedText", "PUERTA REAL ABIERTA\n→ al sur, tras la pared de cumpleaños");

            // CDS Food (X=14..28, Z=26..34): 4 mesas, barra, garrafón, mini refri.
            for (int i = 0; i < 4; i++)
            {
                float cx = 16f + i * 3f;
                Box(gFurn, "FoodTable_" + i, new Vector3(1.2f, 0.72f, 1.2f), "M_Wood", new Vector3(cx, 0f, midZ + 0.5f), true, null, 0f, true);
                Inst(K.chair, gFurn, cx - 0.8f, 0f, midZ + 0.5f, 90f);
                Inst(K.chair, gFurn, cx + 0.8f, 0f, midZ + 0.5f, 270f);
            }
            Box(gFurn, "FoodCounter", new Vector3(12f, 1.05f, 0.5f), "M_CounterTop", new Vector3(21f, 0f, NorthMaxZ - 0.5f), true, null, 0f, true);
            Inst(K.waterJug, gFurn, 17f, 1.05f, NorthMaxZ - 0.5f, 0f);
            Inst(K.miniFridge, gFurn, 25f, 1.05f, NorthMaxZ - 0.5f, 0f);

            // Hueco de escaleras (X=28..40).
            var stairPlate = Inst(K.signPlate, gProps, 34f, 2.4f, NorthMaxZ - 0.12f, 180f);
            stairPlate.GetComponentInChildren<TextMesh>().text = "ESCALERAS\nCERRADAS";
            Box(gFurn, "StairRail", new Vector3(10f, 1.1f, 0.05f), "M_MetalCream", new Vector3(34f, 0f, NorthMaxZ - 1.5f), true, null, 0f, true);

            // Entrada clausurada (X=40..50).
            var entryPlate = Inst(K.signPlate, gProps, 45f, 2.4f, NorthMaxZ - 0.12f, 180f);
            entryPlate.GetComponentInChildren<TextMesh>().text = "ENTRADA CDS\nCERRADA";

            // Gabinetes alineados en la pared oeste (obstáculos de hall para esconderse detrás).
            foreach (var z in new[] { 3.5f, 7f, 10.5f, 14f, 17.5f, 21f })
                Inst(K.cabinet, gFurn, HallMinX + 0.3f, 0f, z, 90f).name = $"Cabinet_W_{z:0}";

            // (Antes había garrafón y mini refri en la esquina SE del hall, pero ahora caen DENTRO de la oficina abandonada —
            //  el dispensador vive en BuildDispenserArea, en el área norte del pasillo).
        }

        // ---------- Islas de escritorios ----------
        static void BuildIslands()
        {
            // SigPoints extras en los pasillos ENTRE cubículos para que las firmas no siempre caigan en oficinas.
            for (int cx = 0; cx < IslandCols.Length; cx++)
                for (int rz = 0; rz < IslandRows.Length - 1; rz++)
                {
                    float midZ = (IslandRows[rz] + IslandRows[rz + 1]) * 0.5f;
                    SigPoint($"Pasillo cubículos {cx}-{rz}", new Vector3(IslandCols[cx], 0.006f, midZ), Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f));
                }

            int idx = 0;
            for (int cx = 0; cx < IslandCols.Length; cx++)
                for (int rz = 0; rz < IslandRows.Length; rz++)
                {
                    float x = IslandCols[cx];
                    float z = IslandRows[rz];
                    idx++;
                    // Distorsión Backrooms sutil: solo una isla con sillas "encantadas" (giran si no las ves).
                    bool haunted = idx == 7;
                    var island = Inst(K.island, gFurn, x, 0f, z, 0f);
                    island.name = $"Island_{cx}_{rz}";

                    // 4 sillas de oficina dentro del cubículo (una por puesto, cerca del divisor central mirando al monitor).
                    foreach (var (dx, dz, yaw) in new[] { (-0.55f, 0.55f, 180f), (0.55f, 0.55f, 180f), (-0.55f, -0.55f, 0f), (0.55f, -0.55f, 0f) })
                    {
                        var ch = Inst(K.officeChair, gFurn, x + dx, 0f, z + dz, yaw);
                        if (haunted) ch.AddComponent<UnseenTurner>();  // la silla gira si no la ves
                    }

                    // Escondite DENTRO del cubículo (el jugador entra por los huecos E/O del panel exterior y se oculta tras los paneles altos).
                    var hide = new Vector3(x + 0.5f, 0f, z);
                    var exit = new Vector3(x + 1.9f, 0f, z);
                    MakeHideSpot(island, hide, 90f, exit, 0.6f, "Esconderse en el cubículo", 60f);

                    // Nota de "código ajeno" sobre uno de los monitores de la isla 3.
                    if (idx == 3) PlaceNote(noteMonitorA, new Vector3(x + 0.85f, 1.1f, z), -90f);
                }
        }

        // ---------- Pasillo frente a oficinas: obstáculos (el panel de recordatorios se arma en BuildDispenserArea) ----------
        static void BuildPaneledDecor()
        {
            // CASILLEROS a lo largo del pasillo frente a oficinas (más escondites). Se colocan fuera de los GapOps de entrada:
            //   GapOps (Z): 0.25-2.25, 2.75-4.75, 5.25-7.25, 7.75-9.75, 10.25-12.25, 12.75-14.75, 15.25-17.25, 17.75-19.75, 20.5-22.5.
            Locker(OfficesX0 - 0.43f, 4.9f, 90f);     // entre Stamfer y Rogel
            Locker(OfficesX0 - 0.43f, 10.0f, 90f);    // entre Carsimax y Bahena
            Locker(OfficesX0 - 0.43f, 15.0f, 90f);    // entre Coker y Mireles
            Locker(OfficesX0 - 0.43f, 20.1f, 90f);    // entre Nath y Narváez
            Locker(37f, HallSouthZ + 1.2f, 180f);     // frente a la pared de cumpleaños (antes en la esquina SE, ahora ocupada por la oficina abandonada)

            // Columnas estructurales distribuidas por el hall (obstáculos físicos para bloquear visión del docente).
            foreach (var p in new[] { new Vector2(15f, 6f), new Vector2(27f, 6f), new Vector2(15f, 16f), new Vector2(27f, 16f), new Vector2(15f, 21f), new Vector2(27f, 21f) })
                Box(gWalls, "Pillar_" + p.x + "_" + p.y, new Vector3(0.6f, H, 0.6f), "M_CdsCubicleBlue", new Vector3(p.x, 0f, p.y), true, new Vector2(1f, 1f));

            // Plantas en esquinas y zonas abiertas. Ya no se pone una en (49, 1) porque ahora ahí vive la oficina abandonada.
            foreach (var p in new[] { new Vector2(1f, 1f), new Vector2(37f, 3f), new Vector2(1f, 33f), new Vector2(49f, 33f), new Vector2(15f, 25f), new Vector2(27f, 25f), new Vector2(3f, 11f) })
                Inst(K.plant, gFurn, p.x, 0f, p.y);

            // Distorsión: sillas de oficina al borde oeste con una que gira si no la ves.
            for (int i = 0; i < 4; i++)
            {
                var ch = Inst(K.officeChair, gFurn, 3.5f + i * 0.9f, 0f, 24f, 0f);
                if (i % 2 == 0) ch.AddComponent<UnseenTurner>();
            }

            // Pila de pupitres amontonados en la esquina SW (antes estaba en SE, pero ahora ahí vive la oficina abandonada).
            for (int i = 0; i < 6; i++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2.0);
                float rad = (float)(rng.NextDouble() * 0.6);
                var go = Inst(K.deskStudent, gFurn, 2.5f + Mathf.Cos(ang) * rad, (i / 3) * 0.55f, HallSouthZ + 2.5f + Mathf.Sin(ang) * rad, (float)(rng.NextDouble() * 360.0));
                if (i / 3 > 0) go.transform.rotation = Quaternion.Euler((float)(rng.NextDouble() * 40.0 - 20.0), (float)(rng.NextDouble() * 360.0), (float)(rng.NextDouble() * 40.0 - 20.0));
            }

            // Letreros de SALIDA repetidos en los pasillos.
            foreach (var p in new[] { new Vector2(12f, HallSouthZ + 0.12f), new Vector2(30f, HallSouthZ + 0.12f), new Vector2(18f, HallNorthZ - 0.12f) })
            {
                var sign = Inst(K.signPlate, gProps, p.x, 2.7f, p.y, p.y < 10f ? 0f : 180f);
                sign.GetComponentInChildren<TextMesh>().text = "SALIDA\n→";
            }
        }

        // ---------- Pared de cumpleaños + puerta oculta (victoria final) ----------
        static void BuildBirthdayWallAndExit()
        {
            // La pared de cumpleaños cubre la pared sur (X=0..50), con una franja central (X=24..26) que desaparece al completar la misión.
            // Lado oeste: 0..24 (24 m, prefab de 10 m escalado 2.4x). Pivote abajo → panel Y=0..2.8.
            var panelW = Inst(K.birthdayWall, gProps, 12f, 0f, HallSouthZ + 0.15f, 0f);
            panelW.name = "BirthdayWall_W";
            panelW.transform.localScale = new Vector3(2.4f, 1f, 1f);
            // Lado este: 26..50 (24 m).
            var panelE = Inst(K.birthdayWall, gProps, 38f, 0f, HallSouthZ + 0.15f, 0f);
            panelE.name = "BirthdayWall_E";
            panelE.transform.localScale = new Vector3(2.4f, 1f, 1f);
            // Franja central (24..26): panel que desaparece al completar la misión. Pivote abajo → Y=0..2.8.
            var patch = Box(gProps, "BirthdayWall_Patch", new Vector3(2f, 2.8f, 0.06f), "M_CdsBirthday", new Vector3(25f, 0f, HallSouthZ + 0.15f), true, new Vector2(1f, 1f));

            // 6 globos de helio colgando en guirnalda a lo largo de la pared (visibles como manchas de color).
            var balloonColors = new[] { "M_CdsFigureRed", "M_CdsFigureBlue", "M_CdsFigureYellow", "M_CdsFigureGreen", "M_CdsFigurePurple" };
            for (int i = 0; i < 6; i++)
            {
                float bx = 4f + i * 8.4f;
                var b = new GameObject("Balloon_" + i);
                b.transform.SetParent(gProps, false);
                b.transform.position = new Vector3(bx, 2.4f + (i % 2) * 0.15f, HallSouthZ + 0.35f);
                KitBuilder.Part(b.transform, "Body", new Vector3(0.32f, 0.38f, 0.32f), balloonColors[i % balloonColors.Length], Vector3.zero);
                KitBuilder.Part(b.transform, "String", new Vector3(0.01f, 1.0f, 0.01f), "M_Dark", new Vector3(0f, -0.65f, 0f));
            }
            // Un globo rojo extra que "cambia de sitio" si no lo miras (UnseenMover).
            var balloon = new GameObject("Balloon_Ghost");
            balloon.transform.SetParent(gProps, false);
            balloon.transform.position = new Vector3(8.5f, 2.3f, HallSouthZ + 0.35f);
            KitBuilder.Part(balloon.transform, "Body", new Vector3(0.28f, 0.34f, 0.28f), "M_CdsFigureRed", Vector3.zero);
            KitBuilder.Part(balloon.transform, "String", new Vector3(0.01f, 0.9f, 0.01f), "M_Dark", new Vector3(0f, -0.6f, 0f));
            var mover = balloon.AddComponent<UnseenMover>();
            var positions = new GameObject("Positions");
            positions.transform.SetParent(balloon.transform, false);
            foreach (var p in new[] { new Vector3(17f, 2.3f, HallSouthZ + 0.35f), new Vector3(33f, 2.3f, HallSouthZ + 0.35f), new Vector3(42f, 2.3f, HallSouthZ + 0.35f) })
            {
                var pt = new GameObject("Pos");
                pt.transform.SetParent(positions.transform, false);
                pt.transform.position = p;
            }
            EdUtil.Set(mover, "positions", positions.transform);

            // Letras "FELIZ RETORNO" centradas en X=25.
            string phrase = "FELIZ  RETORNO";
            float letterW = 1.5f;
            float startX = 25f - (phrase.Length - 1) * letterW * 0.5f;
            for (int i = 0; i < phrase.Length; i++)
            {
                if (phrase[i] == ' ') continue;
                var mat = balloonColors[i % balloonColors.Length];
                KitBuilder.Part(gProps, "BirthdayLetter_" + i, new Vector3(1.1f, 1.2f, 0.06f), mat, new Vector3(startX + i * letterW, 1.9f, HallSouthZ + 0.30f));
            }

            // Puerta oculta (empieza inactiva; se activa al reunir las firmas + leer el panel).
            var door = new GameObject("ExitDoor_Real");
            door.transform.SetParent(gInter, false);
            Inst(K.doorFrame, door.transform, ExitDoorPos.x, 0f, ExitDoorPos.z, 0f);
            var leaf = KitBuilder.Part(door.transform, "Leaf", new Vector3(0.9f, 2.05f, 0.04f), "M_DoorWood", Vector3.zero, true);
            leaf.transform.position = ExitDoorPos;
            var exit = leaf.AddComponent<LevelExitDoor>();
            EdUtil.Set(exit, "prompt", "Salir del CDS");
            EdUtil.Set(exit, "completesObjectiveId", "reach_exit");

            var sign = Box(door.transform, "Sign_Salida", new Vector3(0.9f, 0.22f, 0.03f), "M_ExitGreen", new Vector3(ExitDoorPos.x, 2.2f, 0.115f), false);
            KitBuilder.Text(sign.transform, "SALIDA REAL", 0.07f, Color.white, new Vector3(0f, 0.11f, 0.02f)).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var glow = new GameObject("ExitGlow");
            glow.transform.SetParent(door.transform, false);
            glow.transform.position = new Vector3(ExitDoorPos.x, 2.0f, 0.9f);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.5f, 1f, 0.7f); l.intensity = 2.4f; l.range = 4.5f;
            l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
            door.SetActive(false);

            // ObjectiveGate: al leer el panel (último objetivo antes de la puerta), activa la puerta y quita el parche.
            var gate = new GameObject("ExitGate_CDS");
            gate.transform.SetParent(gSys, false);
            var og = gate.AddComponent<ObjectiveGate>();
            EdUtil.Set(og, "objectiveId", "read_reminder");
            EdUtil.SetObjects(og, "activate", new UnityEngine.Object[] { door });
            EdUtil.SetObjects(og, "deactivate", new UnityEngine.Object[] { patch });
            EdUtil.Set(og, "toast", "La pared se abrió. Cruza la puerta real del CDS.");
        }

        // ---------- Puntos de firmas ----------
        static void SigPoint(string label, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("SigSpawn_" + label);
            go.transform.SetParent(gSpawn, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var sp = go.AddComponent<ItemSpawnPoint>();
            EdUtil.Set(sp, "label", label);
            SigPoints.Add((label, pos));
        }

        // ---------- Escondites extra ----------
        static void BuildHideSpots()
        {
            // Los escondites principales ya están colocados en oficinas, cubículos de las islas y casilleros.
            // Añado 3 gabinetes "detrás" como escondite extra en el lado oeste del hall.
            foreach (var z in new[] { 11f, 15f, 19f })
            {
                var cab = Inst(K.cabinet, gHide, HallMinX + 0.3f, 0f, z, 90f);
                cab.name = $"Cabinet_Hide_{z:0}";
                Vector3 hide = new Vector3(HallMinX + 0.8f, 0f, z);
                Vector3 exit = new Vector3(HallMinX + 1.7f, 0f, z);
                MakeHideSpot(cab, hide, 90f, exit, 1.5f, "Esconderse detrás del gabinete", 55f);
            }
        }

        static void PlaceNote(NoteDefinition note, Vector3 pos, float yaw, string completesObjectiveId = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.note, gInter);
            go.name = "Note_" + note.id;
            go.transform.position = new Vector3(pos.x, pos.y, pos.z);
            go.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            var rn = go.GetComponent<ReadableNote>();
            EdUtil.Set(rn, "note", note);
            EdUtil.Set(rn, "prompt", "Leer");
            if (!string.IsNullOrEmpty(completesObjectiveId)) EdUtil.Set(rn, "completesObjectiveId", completesObjectiveId);
        }

        static void Locker(float x, float z, float yaw)
        {
            var go = Inst(K.lockerHide, gHide, x, 0f, z, yaw);
            go.name = $"Locker_Hide_{x:0}_{z:0}";
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            MakeHideSpot(go, new Vector3(x, 0f, z), yaw, new Vector3(x, 0f, z) + fwd * 0.95f, 1.55f, "Esconderse", 55f);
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

        // ---------- Sistemas, jugador, audio y sondas ----------
        static void BuildSystems()
        {
            var sys = gSys.gameObject;
            var audio = sys.AddComponent<AudioService>();
            EdUtil.Set(audio, "library", lib);
            sys.AddComponent<MissionManager>();
            var lm = sys.AddComponent<LevelManager>();
            EdUtil.Set(lm, "level", level8);
            EdUtil.Set(lm, "completeWhenMissionEnds", false);
            var goal = sys.AddComponent<MissionItemGoal>();
            EdUtil.Set(goal, "objectiveId", "collect_signatures_cds");
            SetStrings(goal, "itemIds", new[] { "firma_cds_1", "firma_cds_2", "firma_cds_3", "firma_cds_4", "firma_cds_5" });
            sys.AddComponent<GameUI>();
            sys.AddComponent<AmbientCreaks>();
            sys.AddComponent<SignTextBinder>();

            var spawnerGo = new GameObject("SignatureSpawner");
            spawnerGo.transform.SetParent(gSys, false);
            var spawner = spawnerGo.AddComponent<SignatureSpawner>();
            EdUtil.SetObjects(spawner, "signaturePrefabs", new UnityEngine.Object[] { K.firma1, K.firma2, K.firma3, K.firma4, K.firma5 });
            EdUtil.Set(spawner, "minSeparation", 3f);  // con 18 SigPoints (oficinas + pasillos entre cubículos + sala) hay espacio de sobra para 5 firmas separadas 3 m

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
            player.transform.rotation = Quaternion.Euler(0f, PlayerYaw, 0f);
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
            Emitter("RoomTone", lib.roomTone, new Vector3(25f, 1.6f, 13f), 0.22f, 1f, 90f, 0f);
            int i = 0;
            foreach (var p in new[] { new Vector3(9, 3.3f, 8.5f), new Vector3(21, 3.3f, 8.5f), new Vector3(33, 3.3f, 8.5f), new Vector3(9, 3.3f, 18.5f), new Vector3(21, 3.3f, 18.5f), new Vector3(33, 3.3f, 18.5f),
                                      new Vector3(7f, 3.3f, 30f), new Vector3(21f, 3.3f, 30f), new Vector3(45f, 3.3f, 14f) })
                Emitter("FluorescentHum_" + i++, lib.fluorescentHum, p, 0.3f, 2f, 10f, 1f);
            i = 0;
            foreach (var p in new[] { new Vector3(25f, 3.2f, 13f), new Vector3(45f, 3.2f, 20f) })
                Emitter("ElectricNoise_" + i++, lib.electricNoise, p, 0.28f, 2f, 9f, 1f);

            Reverb("Reverb_Hall", new Vector3(25f, 1.7f, 13f), 25f, 40f, AudioReverbPreset.Hallway);
            Reverb("Reverb_Norte", new Vector3(25f, 1.7f, 30f), 16f, 24f, AudioReverbPreset.Room);
            Reverb("Reverb_Oficinas", new Vector3(45f, 1.7f, 14f), 8f, 12f, AudioReverbPreset.Room);
        }

        static void BuildProbes()
        {
            var lp = new GameObject("LightProbes");
            lp.transform.SetParent(gProbes, false);
            var group = lp.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            for (float x = 0.5f; x <= 49.5f; x += 3f)
                for (float z = 0.5f; z <= 33.5f; z += 3f)
                    foreach (float y in new[] { 0.9f, 1.9f }) pts.Add(new Vector3(x, y, z));
            group.probePositions = pts.ToArray();

            foreach (var (name, c, size) in new[] { ("ReflectionProbe_Hall", new Vector3(25f, 1.75f, 13f), new Vector3(54f, 3.5f, 28f)), ("ReflectionProbe_Norte", new Vector3(25f, 1.75f, 30f), new Vector3(54f, 3.5f, 10f)) })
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
        static PatrolRoute MakeRoute(string name, params Vector2[] points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gEnemies, false);
            var route = go.AddComponent<PatrolRoute>();
            int i = 0;
            foreach (var p in points)
            {
                var wp = new GameObject("WP_" + i++);
                wp.transform.SetParent(go.transform, false);
                wp.transform.position = new Vector3(p.x, 0f, p.y);
            }
            return route;
        }

        static void BuildNavMeshAndTeachers()
        {
            // Nivel ampliado (50×34 m): bounds más grandes para que el NavMesh cubra todo.
            var boundsCenter = new Vector3(25f, 1.75f, 17f);
            var boundsSize = new Vector3(54f, 6f, 40f);
            var bounds = new Bounds(boundsCenter, boundsSize);
            var data = LevelNavMesh.Build(bounds);
            string path = SceneFolder + "/Level_08_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);

            var holder = new GameObject("NavMesh");
            holder.transform.SetParent(gSys, false);
            var lnm = holder.AddComponent<LevelNavMesh>();
            EdUtil.Set(lnm, "data", data);
            EdUtil.Set(lnm, "boundsCenter", boundsCenter);
            EdUtil.Set(lnm, "boundsSize", boundsSize);

            // 3 docentes (PLAN_BALANCEO §3.4): 1 hostil + 1 inofensivo + Profesor Principal.
            //
            // Hostil: patrulla fija por el hall principal (cubre islas y zona de oficinas).
            // Aparición: esquina SW, a ~34 m de PlayerSpawn (25, 30.5).
            var hostilRoute = MakeRoute("Route_ProfesorHostil",
                new Vector2(25f, 2f), new Vector2(15f, 7f), new Vector2(25f, 11f), new Vector2(35f, 7f),
                new Vector2(25f, 2f), new Vector2(15f, 16f), new Vector2(25f, 20f), new Vector2(35f, 16f));
            SpawnHostile("ProfesorHostil", new Vector3(5f, 0f, 3f), hostilRoute, enemyHostile);

            // Inofensivo: ronda la franja norte entre sala de juntas, CDS Food y el pasillo de oficinas.
            // Aparición: norte del hall, sobre el divisor central con el pasillo frente a oficinas.
            var harmlessRoute = MakeRoute("Route_ProfesorInofensivo",
                new Vector2(7f, 30f), new Vector2(21f, 30f), new Vector2(45f, 24.5f),
                new Vector2(35f, 16f), new Vector2(45f, 8f), new Vector2(35f, 4f));
            SpawnHarmless("ProfesorInofensivo", new Vector3(12f, 0f, 30f), harmlessRoute);

            // Profesor Principal (jefe): usa DynamicPatrolRoute (radio 4-10 m, se recoloca cada 25 s) para "conocer la posición
            // aproximada del jugador" sin tocar TeacherAI (PLAN_BALANCEO §6.1 Fase 5). Aparece a >30 m del jugador.
            // Spawn: (45, 0, 3) → sqrt((25-45)² + (30.5-3)²) ≈ 34 m.
            var bossRoute = MakeRoute("Route_ProfesorPrincipal",
                new Vector2(45f, 3f), new Vector2(45f, 12f), new Vector2(45f, 20f), new Vector2(35f, 22f),
                new Vector2(25f, 20f), new Vector2(15f, 15f));
            var bossAgent = SpawnHostile("ProfesorPrincipal", new Vector3(45f, 0f, 3f), bossRoute, enemyBoss);
            var dyn = bossRoute.gameObject.AddComponent<DynamicPatrolRoute>();
            EdUtil.Set(dyn, "radius", new Vector2(4f, 10f));
            EdUtil.Set(dyn, "recenterDistance", 10f);
            EdUtil.Set(dyn, "recenterSeconds", 25f);
            bossAgent.transform.localScale = Vector3.one * 1.25f;   // El jefe es visualmente más grande.

            ValidateNavMesh(data, hostilRoute, harmlessRoute, bossRoute);
        }

        static GameObject SpawnHostile(string name, Vector3 pos, PatrolRoute route, EnemyDefinition def)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.teacher, gEnemies);
            go.name = name;
            go.transform.position = pos;
            var ai = go.GetComponent<TeacherAI>();
            EdUtil.Set(ai, "definition", def);
            EdUtil.Set(ai, "route", route);
            return go;
        }

        static GameObject SpawnHarmless(string name, Vector3 pos, PatrolRoute route)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.teacherHarmless, gEnemies);
            go.name = name;
            go.transform.position = pos;
            var ai = go.GetComponent<HarmlessTeacherAI>();
            EdUtil.Set(ai, "route", route);
            return go;
        }

        static bool PathOk(Vector3 a, Vector3 b)
        {
            if (!NavMesh.SamplePosition(a, out NavMeshHit ha, 1.5f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(b, out NavMeshHit hb, 1.5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        /// <summary>Diagnóstico: reporta la causa exacta de la falla (sin NavMesh cerca, sin path, path incompleto).</summary>
        static string PathDiagnose(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out NavMeshHit hFrom, 1.5f, NavMesh.AllAreas)) return "origen fuera de NavMesh";
            float rTry = 1.5f;
            NavMeshHit hTo;
            if (!NavMesh.SamplePosition(to, out hTo, rTry, NavMesh.AllAreas))
            {
                rTry = 3.0f;
                if (!NavMesh.SamplePosition(to, out hTo, rTry, NavMesh.AllAreas))
                    return $"NavMesh no llega a menos de 3 m del destino ({to.x:0.00}, {to.z:0.00})";
                return $"NavMesh existe cerca pero a >1.5 m del destino (encontrado a ({hTo.position.x:0.00}, {hTo.position.z:0.00}), distancia {Vector3.Distance(hTo.position, to):0.00} m)";
            }
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(hFrom.position, hTo.position, NavMesh.AllAreas, path)) return "CalculatePath devolvió false";
            if (path.status == NavMeshPathStatus.PathPartial) return $"path parcial ({path.corners.Length} corners)";
            if (path.status == NavMeshPathStatus.PathInvalid) return "path invalid (regiones de NavMesh desconectadas)";
            return $"path OK ({path.corners.Length} corners)";
        }

        static void ValidateNavMesh(NavMeshData data, params PatrolRoute[] routes)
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
                foreach (var (label, pos) in SigPoints)
                {
                    var target = new Vector3(pos.x, 0f, pos.z);
                    if (!PathOk(PlayerSpawn, target))
                    {
                        unreachable++;
                        Report.Add($"  ERROR: la firma '{label}' ({pos.x:0.0}, {pos.z:0.0}) no es alcanzable. Diagnóstico: {PathDiagnose(PlayerSpawn, target)}");
                    }
                }
                Report.Add($"Puntos de firma: {SigPoints.Count}; {unreachable} inalcanzables.");

                foreach (var route in routes)
                {
                    int bad = 0;
                    for (int i = 0; i < route.Count; i++)
                        if (!PathOk(route.GetPoint(0), route.GetPoint(i))) bad++;
                    Report.Add($"Ruta {route.name}: {route.Count} puntos, {bad} fuera de la red.");
                }

                bool exitOk = PathOk(new Vector3(25f, 0f, 17f), ExitDoorPos + new Vector3(0f, 0f, 1.5f));
                Report.Add(exitOk ? "La puerta de salida real es alcanzable desde el centro del nivel." : "ERROR: la puerta de salida real no es alcanzable.");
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
            if (!found) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Report.Add("Build Settings: Nivel 8 añadido y habilitado (el resto se conserva).");
        }

        static void StartBake()
        {
            try
            {
                string path = SceneFolder + "/Level_08_LightingSettings.lighting";
                AssetDatabase.DeleteAsset(path);
#pragma warning disable CS0618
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
            foreach (var line in Report) Debug.Log("[Aula0 N10] " + line);
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Permite lanzar la construcción del Nivel 8 sin tocar el editor: crea Library/aula0_build_l8.request.</summary>
    [InitializeOnLoad]
    static class Level08AutoBuild
    {
        static double nextPoll;
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_build_l8.request");

        static Level08AutoBuild() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(RequestFile);
            Level08Builder.Build();
        }
    }
}
