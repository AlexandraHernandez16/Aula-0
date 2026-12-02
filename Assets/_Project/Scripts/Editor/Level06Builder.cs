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
    /// Construye la escena Level_06_Rectoria (menú «Aula 0 > Construir Nivel 6 (Rectoría)»).
    ///
    /// Rectoría es el checkpoint del juego: oficinas administrativas silenciosas, un profesor hostil, dos inofensivos y
    /// documentos que parecen cambiar cuando nadie los mira. Misión (plan de balanceo §4): una tarea, <c>stamp_expediente</c>,
    /// con tres pasos encadenados por bloqueos físicos (<see cref="MissionStepChain"/>: leer el registro del Archivo →
    /// aparece el expediente 06-R → al recogerlo aparece el sello de Secretaría), y la salida, <c>return_library</c>.
    ///
    /// Distribución (1 unidad = 1 m): vestíbulo y recepción al sur; un pasillo principal este-oeste; Archivo al oeste,
    /// Secretaría al este y Rectoría al norte, comunicada por un pasillo corto. Un pasillo trasero cierra el circuito por
    /// detrás de las tres oficinas. El jugador aparece en el vestíbulo, frente a la puerta sellada por la que entró.
    /// </summary>
    public static class Level06Builder
    {
        public const string SceneFolder = EdUtil.Root + "/Scenes/Levels/Level_06_Rectoria";
        public const string ScenePath = SceneFolder + "/Level_06_Rectoria.unity";

        const string LibraryKit = EdUtil.Root + "/Prefabs/Environment/LibraryKit";
        const string ClassroomKit = EdUtil.Root + "/Prefabs/Environment/ClassroomKit";
        const string OfficeKit = EdUtil.Root + "/Prefabs/Environment/OfficeKit";
        const string InteractFolder = EdUtil.Root + "/Prefabs/Interactables";
        const string TexFolder = EdUtil.Root + "/Art/Textures/Environment";
        const string MatFolder = EdUtil.Root + "/Art/Materials/Environment";
        const string PropsMatFolder = EdUtil.Root + "/Art/Materials/Props";
        const string DataFolder = EdUtil.Root + "/ScriptableObjects";

        const float H = KitBuilder.WallHeight;
        const float XMin = 0f, XMax = 30f, ZMin = 0f, ZMax = 24f;
        const float LobbyX1 = 12f, LobbyZ1 = 8f;
        const float CorrZ0 = 8f, CorrZ1 = 11f;
        const float ArchiveX1 = 11f, RoomZ0 = 11f, RoomZ1 = 21f;
        const float SecretX0 = 19f;
        const float RectorX0 = 11f, RectorX1 = 19f, RectorZ0 = 14f, RectorZ1 = 21f;
        const float SpurX0 = 11f, SpurX1 = 19f, SpurZ0 = 11f, SpurZ1 = 14f;
        const float BackX0 = 7f, BackX1 = 22f, BackZ0 = 21f, BackZ1 = 24f;

        static readonly Vector3 PlayerSpawn = new Vector3(6f, 0f, 2.0f);
        static readonly Vector3 ExitDoorPos = new Vector3(6f, 0f, 0f);
        static readonly Vector3 RegistryPos = new Vector3(2.8f, 0.757f, 13.2f);
        static readonly Vector3 ExpedientePos = new Vector3(9.3f, 0.757f, 17.5f);
        static readonly Vector3 StampPos = new Vector3(24.5f, 1.05f, 17.5f);

        const StaticEditorFlags Structure = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

        // ---------- Datos del nivel ----------
        class Kit
        {
            public GameObject wall1, wall2, wall4, pillar, doorFrame, doorFrameTall, window2, window4;
            public GameObject fixtureFlicker, fixtureLit, fixtureDead, signPlate, tableRect, tableOval, chair, sofa;
            public GameObject plant, cart, locker, lockerHide, computer, counter, clock, shelf, note, player, teacher, teacherHarmless;
            // Propios de Rectoría
            public GameObject deskRector, filingCabinet, framePortrait, frameRecognition, expediente;
        }

        static Kit K;
        static System.Random rng;
        static readonly List<string> Report = new List<string>();
        static Transform gWalls, gFloors, gCeil, gFurn, gProps, gInter, gLights, gAudio, gSys, gEnemies, gProbes, gHide;
        static LevelDefinition level6;
        static MissionDefinition mission6;
        static EnemyDefinition enemy6;
        static ItemDefinition expedienteItem;
        static NoteDefinition noteRegistry, noteAviso, noteActa;
        static VolumeProfile profile, vhsProfile;
        static AudioLibrary lib;
        static Volume vhsVolume;
        static GameObject stampStation, expedienteInScene, registryGlowing, registryRead;
        static int litCount, deadCount, flickerCount;

        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_build_l6_report.txt");

        // =====================================================================================================
        // Punto de entrada
        // =====================================================================================================
        [MenuItem("Aula 0/Construir Nivel 6 (Rectoría)")]
        public static void Build()
        {
            if (Lightmapping.isRunning) Lightmapping.Cancel();
            Report.Clear();
            litCount = deadCount = flickerCount = 0;
            try
            {
                Report.Add("== Aula 0: construcción del Nivel 6 (Rectoría) ==");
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
                EnsureClassroomFixtures();
                BuildData();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                BuildProps();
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
            K.wall1 = L(LibraryKit + "/Wall_1m.prefab"); K.wall2 = L(LibraryKit + "/Wall_2m.prefab"); K.wall4 = L(LibraryKit + "/Wall_4m.prefab");
            K.pillar = L(LibraryKit + "/Pillar_Terracotta.prefab"); K.doorFrame = L(LibraryKit + "/DoorFrame_09.prefab");
            K.window2 = L(LibraryKit + "/Window_2m.prefab"); K.window4 = L(LibraryKit + "/Window_4m.prefab");
            K.fixtureFlicker = L(LibraryKit + "/Fixture_Flicker.prefab"); K.signPlate = L(LibraryKit + "/Sign_Plate.prefab");
            K.tableRect = L(LibraryKit + "/Table_Rect.prefab"); K.tableOval = L(LibraryKit + "/Table_Oval.prefab");
            K.chair = L(LibraryKit + "/Chair.prefab"); K.sofa = L(LibraryKit + "/Sofa_1m.prefab");
            K.plant = L(LibraryKit + "/Plant.prefab"); K.cart = L(LibraryKit + "/BookCart.prefab");
            K.locker = L(LibraryKit + "/Locker.prefab"); K.lockerHide = L(InteractFolder + "/Locker_Hide.prefab");
            K.computer = L(LibraryKit + "/Computer.prefab"); K.counter = L(LibraryKit + "/Counter_1m.prefab");
            K.clock = L(LibraryKit + "/Clock_Stopped.prefab"); K.shelf = L(LibraryKit + "/Shelf_09.prefab");
            K.note = L(InteractFolder + "/Note_Paper.prefab");
            K.player = L(EdUtil.Root + "/Prefabs/Player/Player.prefab"); K.teacher = L(EdUtil.Root + "/Prefabs/Enemies/Teacher_Hostile.prefab");
            K.teacherHarmless = L(EdUtil.Root + "/Prefabs/Enemies/Teacher_Harmless.prefab"); // compartido (lo genera Level05Builder)

            // Estos tres pueden faltar si el Nivel 2 nunca se construyó: se crean en EnsureClassroomFixtures.
            K.doorFrameTall = AssetDatabase.LoadAssetAtPath<GameObject>(ClassroomKit + "/DoorFrame_Tall.prefab");
            K.fixtureLit = AssetDatabase.LoadAssetAtPath<GameObject>(ClassroomKit + "/Fixture_Lit.prefab");
            K.fixtureDead = AssetDatabase.LoadAssetAtPath<GameObject>(ClassroomKit + "/Fixture_Dead.prefab");

            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_PostProcess.asset");
            vhsProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_VHS.asset");
            lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(EdUtil.Root + "/Audio/AudioLibrary.asset");
            if (profile == null) missing.Add("Aula0_PostProcess.asset");
            if (vhsProfile == null) missing.Add("Aula0_VHS.asset");
            if (lib == null) missing.Add("AudioLibrary.asset");

            if (missing.Count > 0)
            {
                Report.Add("ERROR: faltan recursos del proyecto base. Ejecuta antes «Aula 0 > Construir Nivel 1 (todo)». Faltan:");
                foreach (var m in missing) Report.Add("  " + m);
                return false;
            }
            return true;
        }

        // =====================================================================================================
        // Texturas y materiales propios de Rectoría
        // =====================================================================================================
        static void BuildTexturesAndMaterials()
        {
            EdUtil.EnsureFolder(TexFolder); EdUtil.EnsureFolder(MatFolder); EdUtil.EnsureFolder(PropsMatFolder);

            var parquet = WriteTexture(TexFolder + "/Parquet_Albedo.png", 512, 512, ParquetPixels(512));
            var panel = WriteTexture(TexFolder + "/WallPanel_Albedo.png", 256, 256, WoodPanelPixels(256));
            var portrait = WriteTexture(TexFolder + "/Portrait_Rector_Albedo.png", 256, 320, PortraitPixels(256, 320));
            var recognition = WriteTexture(TexFolder + "/Recognition_Albedo.png", 256, 340, RecognitionPixels(256, 340));

            Lit("M_FloorParquet", MatFolder, Color.white, parquet, 0.35f);
            Lit("M_WallPanel", MatFolder, Color.white, panel, 0.25f);
            Lit("M_Portrait", PropsMatFolder, Color.white, portrait, 0.10f);
            Lit("M_Recognition", PropsMatFolder, Color.white, recognition, 0.08f);
            var gold = Lit("M_GoldFrame", PropsMatFolder, new Color(0.55f, 0.42f, 0.16f), null, 0.65f);
            gold.SetFloat("_Metallic", 0.75f);
            EditorUtility.SetDirty(gold);
            // Rótulos de salida: el Nivel 2 los crea, pero Rectoría no debe depender de que ese nivel se haya construido.
            var exitWhite = Lit("M_ExitWhite", MatFolder, new Color(0.95f, 0.98f, 0.95f), null, 0.2f);
            exitWhite.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(exitWhite);
            var exitGreen = Lit("M_ExitGreen", MatFolder, new Color(0.08f, 0.45f, 0.2f), null, 0.3f);
            exitGreen.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(exitGreen);
            AssetDatabase.SaveAssets();
            Report.Add("Texturas y materiales de Rectoría listos (parquet, panel de madera, retrato y reconocimiento).");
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

        /// <summary>Parquet oscuro: tablas de 0.25 m x 1 m, juntas marcadas y veta suave. La textura cubre 2 m x 2 m.</summary>
        static Color32[] ParquetPixels(int size)
        {
            var px = new Color32[size * size];
            int plankW = size / 8;          // 0.25 m
            int plankH = size / 2;          // 1 m
            for (int y = 0; y < size; y++)
            {
                int row = y / plankH;
                int shift = (row % 2) * (plankW / 2);
                for (int x = 0; x < size; x++)
                {
                    int bx = (x + shift) % plankW;
                    int bi = (x + shift) / plankW;
                    bool seam = bx < 2 || (y % plankH) < 2;
                    float v = (Hash01(bi, row, 21) - 0.5f) * 0.10f;
                    float grain = (Mathf.PerlinNoise((x + shift) * 0.035f, y * 0.012f) - 0.5f) * 0.08f;
                    float n = (Hash01(x, y, 23) - 0.5f) * 0.03f;
                    Color c = seam
                        ? new Color(0.12f, 0.075f, 0.04f)
                        : new Color(0.30f, 0.19f, 0.105f) * (1f + v + grain + n);
                    px[y * size + x] = ToC32(c);
                }
            }
            return px;
        }

        /// <summary>Panel de madera vertical: cuatro tableros con junta y veta. La textura cubre 1 m x 1 m.</summary>
        static Color32[] WoodPanelPixels(int size)
        {
            var px = new Color32[size * size];
            int panelW = size / 4;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int bx = x % panelW;
                    bool seam = bx < 3;
                    float grain = (Mathf.PerlinNoise(x * 0.09f, y * 0.015f) - 0.5f) * 0.10f;
                    float v = (Hash01(x / panelW, 0, 31) - 0.5f) * 0.06f;
                    Color c = seam
                        ? new Color(0.09f, 0.06f, 0.035f)
                        : new Color(0.26f, 0.16f, 0.09f) * (1f + grain + v);
                    px[y * size + x] = ToC32(c);
                }
            return px;
        }

        /// <summary>Retrato formal del Rector: silueta oscura, cuello claro, corbata roja y fondo sepia con viñeta.</summary>
        static Color32[] PortraitPixels(int w, int h)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.03f, y * 0.03f) - 0.5f) * 0.05f;
                    float vx = Mathf.Clamp01(1f - Mathf.Abs(x - w * 0.5f) / (w * 0.72f));
                    float vy = Mathf.Clamp01(1f - Mathf.Abs(y - h * 0.5f) / (h * 0.8f));
                    float vignette = vx * vy;
                    Color c = new Color(0.17f, 0.125f, 0.085f) * (0.75f + 0.45f * vignette) + new Color(n, n, n);
                    px[y * w + x] = ToC32(c);
                }

            void Rect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++) px[y * w + x] = ToC32(c);
            }
            void Ellipse(float cx, float cy, float rx, float ry, Color c)
            {
                int x0 = Mathf.FloorToInt(cx - rx), x1 = Mathf.CeilToInt(cx + rx);
                int y0 = Mathf.FloorToInt(cy - ry), y1 = Mathf.CeilToInt(cy + ry);
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++)
                    {
                        float dx = (x - cx) / rx, dy = (y - cy) / ry;
                        if (dx * dx + dy * dy <= 1f) px[y * w + x] = ToC32(c);
                    }
            }

            // Hombros y saco oscuro.
            Rect((int)(w * 0.14f), 0, (int)(w * 0.86f), (int)(h * 0.36f), new Color(0.07f, 0.07f, 0.08f));
            // Camisa clara y corbata.
            Rect((int)(w * 0.43f), (int)(h * 0.10f), (int)(w * 0.57f), (int)(h * 0.40f), new Color(0.78f, 0.74f, 0.66f));
            Rect((int)(w * 0.47f), (int)(h * 0.10f), (int)(w * 0.53f), (int)(h * 0.38f), new Color(0.42f, 0.07f, 0.07f));
            // Cuello y cabeza.
            Rect((int)(w * 0.44f), (int)(h * 0.34f), (int)(w * 0.56f), (int)(h * 0.42f), new Color(0.62f, 0.50f, 0.38f));
            Ellipse(w * 0.5f, h * 0.60f, w * 0.16f, h * 0.15f, new Color(0.55f, 0.42f, 0.31f));
            // Pelo y sombra de los ojos.
            Ellipse(w * 0.5f, h * 0.69f, w * 0.17f, h * 0.09f, new Color(0.10f, 0.085f, 0.07f));
            Rect((int)(w * 0.40f), (int)(h * 0.60f), (int)(w * 0.60f), (int)(h * 0.615f), new Color(0.25f, 0.19f, 0.14f));
            // Placa oscura en la base del retrato.
            Rect((int)(w * 0.22f), (int)(h * 0.02f), (int)(w * 0.78f), (int)(h * 0.075f), new Color(0.12f, 0.09f, 0.05f));
            return px;
        }

        /// <summary>Reconocimiento en papel crema: encabezado, renglones, sello rojo y firma. La textura cubre la hoja.</summary>
        static Color32[] RecognitionPixels(int w, int h)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.04f, y * 0.04f) - 0.5f) * 0.05f;
                    px[y * w + x] = ToC32(new Color(0.91f + n, 0.88f + n, 0.78f + n));
                }

            void Rect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++) px[y * w + x] = ToC32(c);
            }
            void Disc(float cx, float cy, float r, Color c)
            {
                int ir = Mathf.CeilToInt(r) + 1;
                for (int dy = -ir; dy <= ir; dy++)
                    for (int dx = -ir; dx <= ir; dx++)
                    {
                        if (dx * dx + dy * dy > r * r) continue;
                        int x = Mathf.RoundToInt(cx) + dx, y = Mathf.RoundToInt(cy) + dy;
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        px[y * w + x] = ToC32(c);
                    }
            }

            var ink = new Color(0.22f, 0.20f, 0.17f);
            var gold = new Color(0.62f, 0.47f, 0.16f);
            // Marco fino.
            Rect(6, 6, w - 6, 8, gold); Rect(6, h - 8, w - 6, h - 6, gold);
            Rect(6, 6, 8, h - 6, gold); Rect(w - 8, 6, w - 6, h - 6, gold);
            // Encabezado.
            Rect(30, h - 42, w - 30, h - 36, ink);
            Rect(46, h - 58, w - 46, h - 54, ink);
            // Renglones del cuerpo.
            for (int i = 0; i < 7; i++)
            {
                int y = h - 92 - i * 22;
                int x1 = 30 + 90 + (int)(Hash01(i, 3, 41) * 90f);
                Rect(30, y, Mathf.Min(w - 30, x1), y + 2, new Color(0.42f, 0.40f, 0.36f));
            }
            // Sello rojo con aro dorado.
            Disc(w - 64, 64, 27f, new Color(0.55f, 0.10f, 0.08f));
            Disc(w - 64, 64, 22f, new Color(0.72f, 0.17f, 0.12f));
            Disc(w - 64, 64, 16f, new Color(0.55f, 0.10f, 0.08f));
            Rect(w - 82, 62, w - 46, 65, gold);
            // Línea de firma.
            Rect(30, 42, w - 110, 44, new Color(0.35f, 0.33f, 0.30f));
            return px;
        }

        // =====================================================================================================
        // Kit propio de Rectoría (prefabs)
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

        static void EnsureClassroomFixtures()
        {
            EdUtil.EnsureFolder(ClassroomKit);
            if (K.doorFrameTall == null)
            {
                var frame = new GameObject("DoorFrame_Tall");
                KitBuilder.Part(frame.transform, "JambL", new Vector3(0.08f, 2.55f, 0.24f), "M_DoorWood", new Vector3(-0.51f, 0f, 0f), true);
                KitBuilder.Part(frame.transform, "JambR", new Vector3(0.08f, 2.55f, 0.24f), "M_DoorWood", new Vector3(0.51f, 0f, 0f), true);
                KitBuilder.Part(frame.transform, "Header", new Vector3(1.1f, H - 2.55f, 0.2f), "M_WallWhite", new Vector3(0f, 2.55f, 0f), true);
                K.doorFrameTall = SavePrefab(frame, ClassroomKit, true);
            }
            if (K.fixtureLit == null)
            {
                var lit = new GameObject("Fixture_Lit");
                KitBuilder.Part(lit.transform, "Panel", new Vector3(1.2f, 0.06f, 0.3f), "M_Plafon", new Vector3(0f, H - 0.06f, 0f));
                var lightGo = new GameObject("AreaLight");
                lightGo.transform.SetParent(lit.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, H - 0.08f, 0f);
                lightGo.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Rectangle;
                light.areaSize = new Vector2(1.2f, 0.3f);
                light.color = new Color(0.83f, 0.97f, 0.78f);
                light.intensity = 10f;
                light.range = 10f;
                light.lightmapBakeType = LightmapBakeType.Baked;
                light.shadows = LightShadows.None;
                K.fixtureLit = SavePrefab(lit, ClassroomKit, true);
            }
            if (K.fixtureDead == null)
            {
                var dead = new GameObject("Fixture_Dead");
                KitBuilder.Part(dead.transform, "Panel", new Vector3(1.2f, 0.06f, 0.3f), "M_PlafonDead", new Vector3(0f, H - 0.06f, 0f));
                K.fixtureDead = SavePrefab(dead, ClassroomKit, true);
            }
        }

        static void BuildProps()
        {
            EdUtil.EnsureFolder(OfficeKit);
            EdUtil.EnsureFolder(InteractFolder);

            // Escritorio ejecutivo: frente abierto (+Z) para poder esconderse debajo.
            var desk = new GameObject("Desk_Rector");
            var dt = desk.transform;
            KitBuilder.Part(dt, "Top", new Vector3(2.0f, 0.06f, 0.9f), "M_Wood", new Vector3(0f, 0.76f, 0f), true);
            KitBuilder.Part(dt, "SideL", new Vector3(0.06f, 0.76f, 0.86f), "M_Wood", new Vector3(-0.94f, 0f, 0f), true);
            KitBuilder.Part(dt, "SideR", new Vector3(0.06f, 0.76f, 0.86f), "M_Wood", new Vector3(0.94f, 0f, 0f), true);
            // Sin panel trasero: así se puede uno esconder debajo y mirar hacia la puerta.
            KitBuilder.Part(dt, "Drawer", new Vector3(0.52f, 0.18f, 0.03f), "M_Wood", new Vector3(0f, 0.53f, 0.45f));
            KitBuilder.Part(dt, "Handle", new Vector3(0.18f, 0.03f, 0.02f), "M_MetalCream", new Vector3(0f, 0.53f, 0.47f));
            K.deskRector = SavePrefab(desk, OfficeKit, true);

            // Archivero metálico de tres cajones (frente +Z).
            var cabinet = new GameObject("FilingCabinet");
            var ct = cabinet.transform;
            KitBuilder.Part(ct, "Body", new Vector3(0.55f, 1.35f, 0.65f), "M_LockerGray", Vector3.zero, true);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.22f + i * 0.42f;
                KitBuilder.Part(ct, "Drawer" + i, new Vector3(0.49f, 0.36f, 0.02f), "M_LockerGray", new Vector3(0f, y, 0.335f));
                KitBuilder.Part(ct, "Handle" + i, new Vector3(0.16f, 0.025f, 0.02f), "M_CartMetal", new Vector3(0f, y + 0.10f, 0.35f));
            }
            K.filingCabinet = SavePrefab(cabinet, OfficeKit, true);

            K.framePortrait = FramePrefab("Frame_Portrait", 1.0f, 1.3f, "M_Portrait", true);
            K.frameRecognition = FramePrefab("Frame_Recognition", 0.66f, 0.86f, "M_Recognition", false);

            K.expediente = BuildExpedientePrefab();
            Report.Add("Kit de Rectoría: escritorio ejecutivo, archivero, retrato, reconocimiento y expediente.");
        }

        static GameObject FramePrefab(string name, float w, float h, string paperMaterial, bool plaque)
        {
            var root = new GameObject(name);
            // El marco se centra en el origen del prefab (el resto de piezas del kit nacen en el suelo).
            KitBuilder.Part(root.transform, "Frame", new Vector3(w, h, 0.04f), "M_GoldFrame", new Vector3(0f, -h * 0.5f, 0f));
            var paper = GameObject.CreatePrimitive(PrimitiveType.Quad);
            paper.name = "Paper";
            UnityEngine.Object.DestroyImmediate(paper.GetComponent<Collider>());
            paper.transform.SetParent(root.transform, false);
            paper.transform.localPosition = new Vector3(0f, 0f, 0.025f);
            paper.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            paper.transform.localScale = new Vector3(w * 0.86f, h * 0.88f, 1f);
            var mr = paper.GetComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialFactory.Get(paperMaterial);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            if (plaque)
            {
                KitBuilder.Part(root.transform, "Plaque", new Vector3(0.5f, 0.12f, 0.02f), "M_GoldFrame", new Vector3(0f, -h * 0.5f + 0.06f, 0.03f));
                var text = KitBuilder.Text(root.transform, "RECTOR", 0.055f, new Color(0.10f, 0.07f, 0.03f), new Vector3(0f, -h * 0.5f + 0.12f, 0.045f));
                text.alignment = TextAlignment.Center;
            }
            return SavePrefab(root, OfficeKit, true);
        }

        static GameObject BuildExpedientePrefab()
        {
            var root = new GameObject("Item_Expediente");
            KitBuilder.Part(root.transform, "FolderBack", new Vector3(0.28f, 0.006f, 0.36f), "M_Paper", new Vector3(0f, 0f, 0f));
            KitBuilder.Part(root.transform, "FolderFront", new Vector3(0.28f, 0.006f, 0.36f), "M_Paper", new Vector3(0f, 0.008f, 0f));
            KitBuilder.Part(root.transform, "Label", new Vector3(0.20f, 0.002f, 0.03f), "M_SignRed", new Vector3(0f, 0.014f, 0.12f));

            var paper = GameObject.CreatePrimitive(PrimitiveType.Quad);
            paper.name = "Sheet";
            UnityEngine.Object.DestroyImmediate(paper.GetComponent<Collider>());
            paper.transform.SetParent(root.transform, false);
            paper.transform.localPosition = new Vector3(0f, 0.013f, 0f);
            paper.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            paper.transform.localScale = new Vector3(0.21f, 0.29f, 1f);
            var mr = paper.GetComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialFactory.Get("M_Recognition");
            mr.shadowCastingMode = ShadowCastingMode.Off;
            AddBoxCollider(root, new Vector3(0.30f, 0.06f, 0.40f), new Vector3(0f, 0.03f, 0f));

            var pick = root.AddComponent<PickupItem>();
            EdUtil.Set(pick, "item", expedienteItem);
            EdUtil.Set(pick, "prompt", "Recoger expediente");
            EdUtil.Set(pick, "completesObjectiveId", "");

            // Paso 2 de la tarea principal: brilla mientras el objetivo activo es stamp_expediente (solo se ve al estar activo).
            var target = root.AddComponent<ObjectiveTarget>();
            EdUtil.Set(target, "objectiveId", "stamp_expediente");
            EdUtil.Set(target, "label", "Expediente");
            EdUtil.Set(target, "markerOffset", new Vector3(0f, 0.20f, 0f));
            EdUtil.Set(target, "glowColor", new Color(1f, 0.82f, 0.25f) * 1.5f);

            var reveal = root.AddComponent<CameraRevealable>();
            EdUtil.Set(reveal, "auraMaterial", MaterialFactory.Get("M_CameraAura"));
            EdUtil.Set(reveal, "auraSize", 0.6f);
            return SavePrefab(root, InteractFolder, false);
        }

        // =====================================================================================================
        // Datos: misión, expediente, notas, enemigo y LevelDefinition
        // =====================================================================================================
        static void BuildData()
        {
            EdUtil.EnsureFolder(DataFolder + "/Items"); EdUtil.EnsureFolder(DataFolder + "/Notes");
            EdUtil.EnsureFolder(DataFolder + "/Missions"); EdUtil.EnsureFolder(DataFolder + "/Enemies");

            expedienteItem = EdUtil.LoadOrCreate<ItemDefinition>(DataFolder + "/Items/Item_Expediente.asset");
            expedienteItem.id = "expediente";
            expedienteItem.displayName = "Expediente 06-R";
            expedienteItem.persists = false;
            expedienteItem.description = "Tu expediente académico. Falta el sello de Secretaría.";
            EditorUtility.SetDirty(expedienteItem);

            noteRegistry = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Registro_Rectoria.asset");
            noteRegistry.id = "registro_rectoria";
            noteRegistry.title = "Registro de expedientes";
            noteRegistry.optional = false;
            noteRegistry.body = @"REGISTRO DE EXPEDIENTES

Alumno: ____________________
Trámite: hoja de no adeudo
Expediente: 06-R

El expediente se resguarda en el Archivo, pasillo norte.
No lo pierdas de vista.";
            EditorUtility.SetDirty(noteRegistry);

            noteAviso = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Rectoria_Aviso.asset");
            noteAviso.id = "rectoria_aviso";
            noteAviso.title = "Aviso interno";
            noteAviso.optional = true;
            noteAviso.body = @"AVISO

Los documentos de esta oficina no deben moverse de lugar.
Si encuentra un expediente abierto, ciérrelo.
Si encuentra su nombre escrito, no lo lea dos veces.";
            EditorUtility.SetDirty(noteAviso);

            noteActa = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Rectoria_Acta.asset");
            noteActa.id = "rectoria_acta";
            noteActa.title = "Acta 06";
            noteActa.optional = true;
            noteActa.body = @"ACTA 06

Se autoriza el trámite.
Se desautoriza el trámite.
Se autoriza el trámite.

La sesión queda abierta hasta que el solicitante deje de mirar.";
            EditorUtility.SetDirty(noteActa);

            enemy6 = EdUtil.LoadOrCreate<EnemyDefinition>(DataFolder + "/Enemies/Enemy_ProfesorHostil_Nivel6.asset");
            enemy6.patrolSpeed = 1.25f;
            enemy6.investigateSpeed = 1.85f;
            // Plan de balanceo §3.4 (Nivel 6, Medio): visión 14, alerta 1.10, persecución 3.5, pérdida de vista 3.5 s.
            enemy6.chaseSpeed = 3.5f;
            enemy6.viewDistance = 14f;
            enemy6.awarenessPerSecond = 1.10f;
            enemy6.loseSightSeconds = 3.5f;
            EditorUtility.SetDirty(enemy6);

            mission6 = EdUtil.LoadOrCreate<MissionDefinition>(DataFolder + "/Missions/Mission_Level06.asset");
            mission6.id = "m06_rectoria";
            mission6.title = "Recoge tu expediente y séllalo en Secretaría.";
            mission6.summary = "El Archivo guarda tu expediente. Secretaría debe sellarlo antes de que puedas volver a la biblioteca.";
            mission6.objectives = new[]
            {
                // Una tarea principal con 3 pasos internos (registro → expediente → sello) y la salida explícita.
                new ObjectiveDefinition
                {
                    id = "stamp_expediente",
                    description = "Consulta el REGISTRO del Archivo, recoge tu EXPEDIENTE 06-R y séllalo en SECRETARÍA.",
                    hint = "El registro está en la mesa de consulta del Archivo. Después aparecerá tu expediente; el sello solo funciona con el expediente en mano.",
                    targetLabel = "Expediente"
                },
                new ObjectiveDefinition
                {
                    id = "return_library",
                    description = "Sal por la puerta de la entrada de la Rectoría.",
                    hint = "Sigue los letreros verdes de SALIDA hasta el vestíbulo.",
                    targetLabel = "Salida"
                },
            };
            EditorUtility.SetDirty(mission6);

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(EdUtil.Root + "/Resources/LevelCatalog.asset");
            if (catalog == null) throw new Exception("No existe Resources/LevelCatalog.asset. Ejecuta antes «Construir Nivel 1 (todo)».");

            level6 = catalog.Get(6);
            if (level6 == null) throw new Exception("El catálogo no tiene el Nivel 6.");
            level6.displayName = "Rectoría";
            level6.sceneName = "Level_06_Rectoria";
            level6.mission = mission6;
            level6.teacherCount = 3;          // plan de balanceo §3.4: 1 hostil + 2 inofensivos
            level6.isCheckpoint = true;
            level6.isHub = false;
            level6.returnsToHub = true;
            level6.hasReturnPoint = false;
            level6.briefingIntro = "Recoge tu expediente en el Archivo y séllalo en Secretaría. No todos los profesores son peligrosos: escóndete si te ven.";
            level6.completionMessage = "Tu expediente quedó sellado. La biblioteca te espera: cualquier puerta lleva al Nivel 7.";
            EditorUtility.SetDirty(level6);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Report.Add("Datos: Nivel 6 (misión stamp_expediente → return_library con 3 pasos, expediente, 3 notas, 1 hostil + 2 inofensivos, checkpoint y regreso al hub).");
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

        static void BuildScene()
        {
            rng = new System.Random(606);
            EdUtil.EnsureFolder(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            gWalls = Group("Environment_Walls"); gFloors = Group("Environment_Floors"); gCeil = Group("Environment_Ceiling");
            gFurn = Group("Furniture"); gProps = Group("Props_Narrative"); gInter = Group("Interactables");
            gLights = Group("Lighting"); gAudio = Group("Audio"); gSys = Group("_Systems"); gEnemies = Group("Enemies");
            gProbes = Group("Probes"); gHide = Group("HideSpots");

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.095f, 0.08f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.030f;
            RenderSettings.fogColor = new Color(0.055f, 0.050f, 0.042f);
            RenderSettings.reflectionIntensity = 0.65f;

            BuildFloorsAndCeilings();
            BuildWalls();
            BuildLobby();
            BuildCorridor();
            BuildArchive();
            BuildSecretaria();
            BuildRectoria();
            BuildBackCorridor();
            BuildExitDoor();
            BuildSystems();
            BuildPlayer();
            BuildAudio();
            BuildProbes();
            BuildNavMeshAndTeacher();

            Report.Add($"Luminarias: {litCount} encendidas, {deadCount} apagadas, {flickerCount} parpadeantes.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Report.Add("Escena guardada: " + ScenePath);
        }

        // ---------- Suelos y techos ----------
        static void Floor(string name, float x0, float z0, float x1, float z1, string material, SurfaceTag.Kind kind, float tileMeters)
        {
            var go = Box(gFloors, name, new Vector3(x1 - x0, 0.2f, z1 - z0), material, new Vector3((x0 + x1) * 0.5f, -0.2f, (z0 + z1) * 0.5f), true, new Vector2(tileMeters, tileMeters));
            go.AddComponent<SurfaceTag>().kind = kind;
        }

        static void Ceiling(string name, float x0, float z0, float x1, float z1)
        {
            Box(gCeil, name, new Vector3(x1 - x0, 0.1f, z1 - z0), "M_Ceiling", new Vector3((x0 + x1) * 0.5f, H, (z0 + z1) * 0.5f), false, new Vector2(2f, 2f));
        }

        static readonly Vector2[] FlickerSpots =
        {
            new Vector2(6f, 9.5f), new Vector2(15f, 9.5f), new Vector2(26f, 9.5f),
            new Vector2(3f, 16f), new Vector2(15f, 22.5f), new Vector2(24f, 17.5f),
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
                if (rng.NextDouble() < 0.30) go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() * 12.0 - 6.0));
            }
        }

        static void BuildFloorsAndCeilings()
        {
            Floor("Floor_Lobby", XMin, ZMin, LobbyX1, LobbyZ1, "M_FloorMarble", SurfaceTag.Kind.Marble, 1.5f);
            Ceiling("Ceiling_Lobby", XMin, ZMin, LobbyX1, LobbyZ1);
            Floor("Floor_Corredor", XMin, CorrZ0, XMax, CorrZ1, "M_FloorMarble", SurfaceTag.Kind.Marble, 1.5f);
            Ceiling("Ceiling_Corredor", XMin, CorrZ0, XMax, CorrZ1);
            Floor("Floor_Archivo", XMin, RoomZ0, ArchiveX1, RoomZ1, "M_FloorTile", SurfaceTag.Kind.Tile, 1.2f);
            Ceiling("Ceiling_Archivo", XMin, RoomZ0, ArchiveX1, RoomZ1);
            Floor("Floor_Secretaria", SecretX0, RoomZ0, XMax, RoomZ1, "M_FloorCarpet", SurfaceTag.Kind.Carpet, 2f);
            Ceiling("Ceiling_Secretaria", SecretX0, RoomZ0, XMax, RoomZ1);
            Floor("Floor_Rectoria", RectorX0, RectorZ0, RectorX1, RectorZ1, "M_FloorParquet", SurfaceTag.Kind.Carpet, 2f);
            Ceiling("Ceiling_Rectoria", RectorX0, RectorZ0, RectorX1, RectorZ1);
            Floor("Floor_Spur", SpurX0, SpurZ0, SpurX1, SpurZ1, "M_FloorParquet", SurfaceTag.Kind.Carpet, 2f);
            Ceiling("Ceiling_Spur", SpurX0, SpurZ0, SpurX1, SpurZ1);
            Floor("Floor_BackCorridor", BackX0, BackZ0, BackX1, BackZ1, "M_FloorTile", SurfaceTag.Kind.Tile, 1.2f);
            Ceiling("Ceiling_BackCorridor", BackX0, BackZ0, BackX1, BackZ1);

            // Vestíbulo: dos luminarias sobre la recepción.
            Fixture(3f, 4f, true, 0.86f); Fixture(9f, 4f, true, 0.78f);
            // Pasillo principal: una luminaria cada 4 m.
            for (float x = 2f; x <= 28f; x += 4f) Fixture(x, 9.5f, true, 0.82f);
            // Antesala de Rectoría.
            Fixture(15f, 12.5f, true, 0.65f);
            // Archivo: cuatro luminarias.
            Fixture(3f, 16f, true, 0.72f); Fixture(8f, 16f, true, 0.72f);
            Fixture(3f, 19.5f, true, 0.62f); Fixture(8f, 19.5f, true, 0.62f);
            // Secretaría.
            Fixture(22f, 14f, true, 0.78f); Fixture(27f, 14f, true, 0.78f);
            Fixture(22f, 19f, true, 0.68f); Fixture(27f, 19f, true, 0.68f);
            // Rectoría.
            Fixture(13f, 16f, true, 0.82f); Fixture(17f, 16f, true, 0.82f);
            Fixture(13f, 19.5f, true, 0.75f); Fixture(17f, 19.5f, true, 0.75f);
            // Pasillo trasero.
            Fixture(10f, 22.5f, true, 0.68f); Fixture(15f, 22.5f, true, 0.68f); Fixture(20f, 22.5f, true, 0.68f);
        }

        // ---------- Muros ----------
        struct Op { public float at, width; public int type; }
        static Op DoorOp(float at) => new Op { at = at, width = 1.1f, type = 0 };
        static Op GapOp(float at, float width) => new Op { at = at, width = width, type = 2 };

        static void WallRun(float x0, float z0, float x1, float z1, params Op[] ops)
        {
            var a = new Vector2(x0, z0);
            var b = new Vector2(x1, z1);
            float length = Vector2.Distance(a, b);
            if (length < 0.001f) return;
            var dir = (b - a) / length;
            float yaw = -Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            Array.Sort(ops, (p, q) => p.at.CompareTo(q.at));
            float cursor = 0f;
            foreach (var op in ops)
            {
                if (op.at > cursor + 0.001f) Solid(a, dir, yaw, cursor, op.at - cursor);
                Vector2 c = a + dir * (op.at + op.width * 0.5f);
                if (op.type == 0) Inst(K.doorFrameTall, gWalls, c.x, 0f, c.y, yaw);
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

        static void BuildWalls()
        {
            // Fachada sur del vestíbulo, con el hueco de la puerta que vuelve a la biblioteca.
            WallRun(XMin, ZMin, LobbyX1, ZMin, GapOp(5.45f, 1.1f));
            // Muro oeste exterior (vestíbulo y Archivo).
            WallRun(XMin, ZMin, XMin, RoomZ1);
            // Muro este del vestíbulo.
            WallRun(LobbyX1, ZMin, LobbyX1, LobbyZ1);
            // Muro sur del pasillo principal: abertura amplia al vestíbulo.
            WallRun(XMin, CorrZ0, XMax, CorrZ0, GapOp(3f, 6f));
            // Muro norte del pasillo: puerta del Archivo, abertura al pasillo de Rectoría y puerta de Secretaría.
            WallRun(XMin, CorrZ1, XMax, CorrZ1, DoorOp(7.9f), GapOp(13f, 4f), DoorOp(25.45f));
            // Muro norte de las tres oficinas y lado sur del pasillo trasero.
            WallRun(XMin, RoomZ1, XMax, RoomZ1, DoorOp(7.9f), DoorOp(17.45f), DoorOp(20.45f));
            // Muro este exterior (pasillo y Secretaría).
            WallRun(XMax, CorrZ0, XMax, RoomZ1);
            // Separación Archivo / Rectoría y Rectoría / Secretaría (también cierran la antesala).
            WallRun(ArchiveX1, RoomZ0, ArchiveX1, RoomZ1);
            WallRun(SecretX0, RoomZ0, SecretX0, RoomZ1);
            // Muro sur de Rectoría, con la puerta de la antesala.
            WallRun(RectorX0, RectorZ0, RectorX1, RectorZ0, DoorOp(3.45f));
            // Pasillo trasero: fondo y tapas laterales.
            WallRun(BackX0, BackZ1, BackX1, BackZ1);
            WallRun(BackX0, BackZ0, BackX0, BackZ1);
            WallRun(BackX1, BackZ0, BackX1, BackZ1);

            // Dintel sobre la abertura de Rectoría (deja 2.7 m libres: el agente mide 2.4 m).
            Box(gWalls, "Header_Rectoria", new Vector3(4f, 0.8f, 0.2f), "M_WallWhite", new Vector3(15f, 2.7f, CorrZ1), true, new Vector2(1f, 1f));

            // Postes en las esquinas principales para cerrar las juntas.
            foreach (var p in new[]
            {
                new Vector2(XMin, ZMin), new Vector2(LobbyX1, ZMin), new Vector2(LobbyX1, LobbyZ1),
                new Vector2(XMin, CorrZ0), new Vector2(XMin, CorrZ1), new Vector2(ArchiveX1, CorrZ1),
                new Vector2(SpurX0, CorrZ1), new Vector2(SpurX1, CorrZ1), new Vector2(SecretX0, CorrZ1),
                new Vector2(XMax, CorrZ0), new Vector2(XMax, CorrZ1), new Vector2(XMin, RoomZ1),
                new Vector2(BackX0, RoomZ1), new Vector2(ArchiveX1, RoomZ1), new Vector2(SecretX0, RoomZ1),
                new Vector2(BackX1, RoomZ1), new Vector2(XMax, RoomZ1), new Vector2(BackX0, BackZ1),
                new Vector2(BackX1, BackZ1), new Vector2(RectorX0, RectorZ0), new Vector2(RectorX1, RectorZ0),
                new Vector2(SpurX0, SpurZ1), new Vector2(SpurX1, SpurZ1),
            })
                Box(gWalls, "Post", new Vector3(0.2f, H, 0.2f), "M_WallWhite", new Vector3(p.x, 0f, p.y), true, new Vector2(1f, 1f));
        }

        // ---------- Utilidades de mobiliario ----------
        static GameObject Desk(Transform parent, Vector3 pos, float yaw)
        {
            return Inst(K.tableRect, parent, pos.x, pos.y, pos.z, yaw);
        }

        static GameObject Chair(Transform parent, Vector3 pos, float yaw)
        {
            return Inst(K.chair, parent, pos.x, pos.y, pos.z, yaw);
        }

        static GameObject Shelf(Transform parent, Vector3 pos, float yaw)
        {
            return Inst(K.shelf, parent, pos.x, pos.y, pos.z, yaw);
        }

        static GameObject Sign(Transform parent, Vector3 pos, float yaw, float w, float h, string text, string material = "M_SignPlate", float capHeight = 0.1f)
        {
            var root = new GameObject("Sign_" + text.Replace("\n", "_"));
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            KitBuilder.Part(root.transform, "Plate", new Vector3(w, h, 0.03f), material, new Vector3(0f, -h * 0.5f, 0f));
            var tm = KitBuilder.Text(root.transform, text, capHeight, new Color(0.03f, 0.03f, 0.03f), new Vector3(0f, 0f, 0.02f));
            tm.alignment = TextAlignment.Center;
            return root;
        }

        /// <param name="glowObjectiveId">Si se indica, la nota brilla mientras ese objetivo está activo (no lo completa).</param>
        static GameObject PlaceNote(NoteDefinition note, Vector3 pos, float yaw, string prompt, string glowObjectiveId, string label)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.note, gInter);
            go.name = "Note_" + note.id;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            var rn = go.GetComponent<ReadableNote>();
            EdUtil.Set(rn, "note", note);
            EdUtil.Set(rn, "prompt", prompt);
            EdUtil.Set(rn, "completesObjectiveId", "");
            if (!string.IsNullOrEmpty(glowObjectiveId))
            {
                var target = go.AddComponent<ObjectiveTarget>();
                EdUtil.Set(target, "objectiveId", glowObjectiveId);
                EdUtil.Set(target, "label", label ?? "Objetivo");
                EdUtil.Set(target, "markerOffset", new Vector3(0f, 0.16f, 0f));
                EdUtil.Set(target, "glowColor", new Color(1f, 0.82f, 0.25f) * 1.5f);
            }
            return go;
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

        static void Locker(float x, float z, float yaw)
        {
            var go = Inst(K.lockerHide, gHide, x, 0f, z, yaw);
            go.name = $"Locker_Hide_{x:0}_{z:0}";
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            MakeHideSpot(go, new Vector3(x, 0f, z), yaw, new Vector3(x, 0f, z) + fwd * 0.95f, 1.55f, "Esconderse", 55f);
        }

        static void DeskLamp(Vector3 pos)
        {
            var root = new GameObject("DeskLamp");
            root.transform.SetParent(gProps, false);
            root.transform.position = pos;
            KitBuilder.Part(root.transform, "Base", new Vector3(0.14f, 0.02f, 0.14f), "M_MetalCream", Vector3.zero);
            KitBuilder.Part(root.transform, "Stem", new Vector3(0.025f, 0.34f, 0.025f), "M_MetalCream", new Vector3(0f, 0.02f, 0f));
            KitBuilder.Part(root.transform, "Shade", new Vector3(0.20f, 0.09f, 0.20f), "M_Plafon", new Vector3(0f, 0.34f, 0f));
            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.31f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.84f, 0.58f);
            l.intensity = 1.3f;
            l.range = 2.6f;
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
        }

        static GameObject PlaceFrame(GameObject prefab, Vector3 pos, float yaw, bool unseen)
        {
            var go = Inst(prefab, gProps, pos.x, pos.y, pos.z, yaw);
            if (unseen) go.AddComponent<UnseenTurner>();
            return go;
        }

        // ---------- Vestíbulo y recepción ----------
        static void BuildLobby()
        {
            // Mostrador de recepción contra el muro este.
            for (int i = 0; i < 3; i++) Inst(K.counter, gFurn, 11.35f, 0f, 2.5f + i, -90f);
            Inst(K.computer, gFurn, 11.0f, 1.05f, 3.5f, -90f);
            Sign(gProps, new Vector3(11.82f, 2.4f, 3.5f), -90f, 1.6f, 0.38f, "RECEPCIÓN", "M_SignPlate", 0.10f);

            // Sala de espera.
            Inst(K.sofa, gFurn, 2.0f, 0f, 5.6f, 90f);
            Chair(gFurn, new Vector3(2.0f, 0f, 3.5f), 90f);
            Chair(gFurn, new Vector3(2.0f, 0f, 4.4f), 90f);
            Inst(K.tableOval, gFurn, 3.8f, 0f, 5.4f);

            Inst(K.plant, gFurn, 0.7f, 0f, 0.7f);
            Inst(K.plant, gFurn, 11.3f, 0f, 0.7f);
            Inst(K.plant, gFurn, 0.7f, 0f, 7.3f);

            // Directorio junto a la abertura del pasillo.
            Sign(gProps, new Vector3(1.5f, 2.0f, 7.88f), 180f, 2.0f, 0.8f, "DIRECTORIO\nARCHIVO · SECRETARÍA · RECTORÍA", "M_SignPlate", 0.11f);
            Inst(K.clock, gProps, 6.0f, 2.6f, 7.88f, 180f);

            // Zócalo de madera en el muro de recepción.
            Box(gProps, "Wainscot_Recepcion", new Vector3(0.05f, 1.1f, 6.4f), "M_WallPanel", new Vector3(11.85f, 0f, 4.0f), false, new Vector2(6.4f, 1.1f), 0f, true);
        }

        // ---------- Pasillo principal ----------
        static void BuildCorridor()
        {
            Sign(gProps, new Vector3(8.45f, 2.7f, 10.88f), 180f, 1.3f, 0.32f, "ARCHIVO", "M_SignPlate", 0.10f);
            Sign(gProps, new Vector3(26f, 2.7f, 10.88f), 180f, 1.5f, 0.32f, "SECRETARÍA", "M_SignPlate", 0.09f);
            Sign(gProps, new Vector3(15f, 2.85f, 10.88f), 180f, 1.5f, 0.32f, "RECTORÍA", "M_SignPlate", 0.10f);

            Inst(K.sofa, gFurn, 22.0f, 0f, 8.45f, 0f);
            Inst(K.plant, gFurn, 29.2f, 0f, 8.6f);
            Inst(K.cart, gFurn, 17.5f, 0f, 10.4f, 15f);

            // Casillero de suministros donde esconderse.
            Locker(1.0f, 10.65f, 180f);

            // Cuadros que cambian cuando no se miran.
            PlaceFrame(K.frameRecognition, new Vector3(12.0f, 2.0f, 8.11f), 0f, false);
            PlaceFrame(K.frameRecognition, new Vector3(20.0f, 2.0f, 8.11f), 0f, true);

            // Silla sola al fondo del pasillo: gira hacia el jugador cuando no la ve.
            var chair = Chair(gFurn, new Vector3(28.5f, 0f, 10.35f), 270f);
            chair.AddComponent<UnseenTurner>();
        }

        // ---------- Archivo ----------
        static void BuildArchive()
        {
            // Mesa de consulta con el registro, al sur de las estanterías.
            Desk(gFurn, new Vector3(2.8f, 0f, 13.2f), 0f);
            // Paso 1: el registro brilla hasta leerlo; entonces se cambia por la misma nota sin brillo (MissionStepChain).
            registryGlowing = PlaceNote(noteRegistry, RegistryPos, 15f, "Leer registro", "stamp_expediente", "Registro");
            registryRead = PlaceNote(noteRegistry, RegistryPos, 15f, "Leer registro", null, null);
            registryRead.name = "Note_registro_rectoria_leido";
            registryRead.SetActive(false);
            DeskLamp(new Vector3(3.4f, 0.75f, 12.9f));
            Chair(gFurn, new Vector3(2.8f, 0f, 14.3f), 180f);

            // Tres filas de estanterías a lo largo del Archivo (pasillos de ~1.9 m).
            foreach (float x in new[] { 1.5f, 4.0f, 6.5f })
                foreach (float z in new[] { 15.0f, 15.9f, 16.8f, 17.7f, 18.6f, 19.5f })
                    Shelf(gFurn, new Vector3(x, 0f, z), 90f);

            // Mesa del expediente, en el lado este despejado.
            Desk(gFurn, new Vector3(9.3f, 0f, 17.5f), 0f);
            // Paso 2: el expediente aparece al leer el registro.
            expedienteInScene = Inst(K.expediente, gInter, ExpedientePos.x, ExpedientePos.y, ExpedientePos.z, 0f);
            expedienteInScene.SetActive(false);
            Chair(gFurn, new Vector3(9.3f, 0f, 18.6f), 180f);
            PlaceNote(noteAviso, new Vector3(9.85f, 0.757f, 17.25f), -10f, "Leer aviso", null, null);

            // Archiveros contra el muro norte.
            for (int i = 0; i < 3; i++) Inst(K.filingCabinet, gFurn, 1.5f + i * 0.6f, 0f, 20.65f, 180f);

            Locker(0.45f, 19.5f, 90f);
            Inst(K.cart, gFurn, 5.8f, 0f, 12.3f, 20f);
        }

        // ---------- Secretaría ----------
        static void BuildSecretaria()
        {
            for (int i = 0; i < 3; i++) Inst(K.counter, gFurn, 23.5f + i, 0f, 17.5f, 0f);
            BuildStampStation(StampPos, 0f);

            var backDesk = Desk(gFurn, new Vector3(25.0f, 0f, 19.5f), 0f);
            Inst(K.computer, gFurn, 25.0f, 0.75f, 19.4f, 180f);
            Chair(gFurn, new Vector3(25.0f, 0f, 18.8f), 0f);
            MakeHideSpot(backDesk, new Vector3(25.0f, 0f, 19.5f), 180f, new Vector3(25.0f, 0f, 18.35f), 0.55f, "Esconderse bajo el escritorio", 70f);

            // Sillas de espera frente al mostrador.
            for (int i = 0; i < 3; i++) Chair(gFurn, new Vector3(23.5f + i, 0f, 15.5f), 0f);

            for (int i = 0; i < 3; i++) Inst(K.filingCabinet, gFurn, 29.45f, 0f, 14.0f + i * 0.6f, -90f);
            Sign(gProps, new Vector3(29.88f, 2.4f, 17.5f), -90f, 1.7f, 0.38f, "SECRETARÍA", "M_SignPlate", 0.09f);
            Inst(K.clock, gProps, 21.0f, 2.6f, 11.12f, 0f);
            Inst(K.plant, gFurn, 19.6f, 0f, 20.4f);
            Inst(K.plant, gFurn, 29.4f, 0f, 20.4f);
            PlaceFrame(K.frameRecognition, new Vector3(29.88f, 2.0f, 16.0f), -90f, true);
            Locker(29.4f, 12.0f, -90f);
        }

        static GameObject BuildStampStation(Vector3 pos, float yaw)
        {
            var root = new GameObject("StampStation");
            root.transform.SetParent(gInter, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            KitBuilder.Part(root.transform, "Paper", new Vector3(0.30f, 0.006f, 0.40f), "M_Paper", new Vector3(0f, 0.003f, 0f));
            KitBuilder.Part(root.transform, "StampRubber", new Vector3(0.13f, 0.015f, 0.13f), "M_SignRed", new Vector3(0f, 0.010f, 0.05f));
            KitBuilder.Part(root.transform, "StampBase", new Vector3(0.16f, 0.03f, 0.16f), "M_Wood", new Vector3(0f, 0.020f, 0.05f));
            KitBuilder.Part(root.transform, "StampHandle", new Vector3(0.05f, 0.12f, 0.05f), "M_Wood", new Vector3(0f, 0.050f, 0.05f));
            KitBuilder.Part(root.transform, "StampKnob", new Vector3(0.09f, 0.04f, 0.09f), "M_Wood", new Vector3(0f, 0.170f, 0.05f));
            AddBoxCollider(root, new Vector3(0.34f, 0.22f, 0.44f), new Vector3(0f, 0.11f, 0.02f));

            var stamp = root.AddComponent<StampInteractable>();
            EdUtil.Set(stamp, "prompt", "Sellar expediente");
            EdUtil.Set(stamp, "completesObjectiveId", "stamp_expediente");
            EdUtil.Set(stamp, "requiredItemId", "expediente");
            EdUtil.Set(stamp, "toast", "Tu expediente quedó sellado. Vuelve a la entrada de la Rectoría.");

            var target = root.AddComponent<ObjectiveTarget>();
            EdUtil.Set(target, "objectiveId", "stamp_expediente");
            EdUtil.Set(target, "label", "Sello");
            EdUtil.Set(target, "markerOffset", new Vector3(0f, 0.35f, 0f));
            EdUtil.Set(target, "glowColor", new Color(1f, 0.75f, 0.25f) * 1.5f);

            root.SetActive(false);
            stampStation = root;
            return root;
        }

        // ---------- Rectoría ----------
        static void BuildRectoria()
        {
            var desk = Inst(K.deskRector, gFurn, 13.5f, 0f, 19.5f, 0f);
            var rectorChair = Chair(gFurn, new Vector3(13.5f, 0f, 20.4f), 180f);
            rectorChair.AddComponent<UnseenTurner>();
            MakeHideSpot(desk, new Vector3(13.5f, 0f, 19.5f), 180f, new Vector3(13.5f, 0f, 18.45f), 0.55f, "Esconderse bajo el escritorio", 70f);

            // Estanterías laterales.
            foreach (float z in new[] { 15.5f, 17.5f, 19.5f })
            {
                Shelf(gFurn, new Vector3(11.45f, 0f, z), 90f);
                Shelf(gFurn, new Vector3(18.55f, 0f, z), 90f);
            }

            // Zona de espera.
            Inst(K.sofa, gFurn, 12.3f, 0f, 16.0f, 90f);
            Inst(K.tableOval, gFurn, 14.0f, 0f, 16.0f);
            Chair(gFurn, new Vector3(15.5f, 0f, 16.0f), 270f);

            // Retrato del Rector sobre el escritorio: gira hacia el jugador cuando no lo mira.
            PlaceFrame(K.framePortrait, new Vector3(13.5f, 2.2f, 20.88f), 180f, true);
            PlaceFrame(K.frameRecognition, new Vector3(18.88f, 2.0f, 16.5f), -90f, true);
            PlaceFrame(K.frameRecognition, new Vector3(18.88f, 2.0f, 18.5f), -90f, false);
            Inst(K.clock, gProps, 17.5f, 2.6f, 14.12f, 0f);

            BuildDeskDocuments();

            var cornerChair = Chair(gFurn, new Vector3(17.8f, 0f, 15.0f), 200f);
            cornerChair.AddComponent<UnseenTurner>();
            Inst(K.filingCabinet, gFurn, 12.0f, 0f, 20.5f, 90f);

            // Paneles de madera en los muros laterales.
            Box(gProps, "Panel_Oeste_Rectoria", new Vector3(0.05f, 2.4f, 6.6f), "M_WallPanel", new Vector3(11.15f, 0f, 17.5f), false, new Vector2(6.6f, 2.4f), 0f, true);
            Box(gProps, "Panel_Este_Rectoria", new Vector3(0.05f, 2.4f, 6.6f), "M_WallPanel", new Vector3(18.85f, 0f, 17.5f), false, new Vector2(6.6f, 2.4f), 0f, true);
        }

        static void BuildDeskDocuments()
        {
            var positions = new GameObject("DeskDocPositions").transform;
            positions.SetParent(gProps, false);
            positions.position = new Vector3(12.7f, 0.78f, 19.4f);

            var p0 = new GameObject("P0").transform;
            p0.SetParent(positions, false);
            p0.position = new Vector3(12.7f, 0.78f, 19.4f);
            p0.rotation = Quaternion.Euler(0f, 12f, 0f);
            var p1 = new GameObject("P1").transform;
            p1.SetParent(positions, false);
            p1.position = new Vector3(14.3f, 0.78f, 19.6f);
            p1.rotation = Quaternion.Euler(0f, -18f, 0f);

            var docs = new GameObject("DeskDocuments");
            docs.transform.SetParent(gProps, false);
            docs.transform.position = p0.position;
            docs.transform.rotation = p0.rotation;
            KitBuilder.Part(docs.transform, "Folder", new Vector3(0.34f, 0.008f, 0.46f), "M_Recognition", Vector3.zero);
            KitBuilder.Part(docs.transform, "Stack", new Vector3(0.32f, 0.02f, 0.44f), "M_Paper", new Vector3(0f, 0.008f, 0f));

            var mover = docs.AddComponent<UnseenMover>();
            EdUtil.Set(mover, "positions", positions);
            EdUtil.Set(mover, "minPlayerDistance", 3.5f);
        }

        // ---------- Pasillo trasero ----------
        static void BuildBackCorridor()
        {
            for (int i = 0; i < 3; i++)
            {
                Inst(K.filingCabinet, gFurn, 10.0f + i * 0.6f, 0f, 23.65f, 180f);
                Inst(K.filingCabinet, gFurn, 17.0f + i * 0.6f, 0f, 23.65f, 180f);
            }
            Inst(K.cart, gFurn, 14.5f, 0f, 23.3f, 15f);
            var chair = Chair(gFurn, new Vector3(20.0f, 0f, 23.3f), 200f);
            chair.AddComponent<UnseenTurner>();
            Locker(8.5f, 23.3f, 90f);

            // Cuadro que se mueve por la pared cuando nadie lo mira.
            var positions = new GameObject("FramePositions").transform;
            positions.SetParent(gProps, false);
            positions.position = new Vector3(15f, 2.0f, 23.88f);
            foreach (var x in new[] { 12f, 18f })
            {
                var p = new GameObject("P").transform;
                p.SetParent(positions, false);
                p.position = new Vector3(x, 2.0f, 23.88f);
                p.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
            var frame = Inst(K.frameRecognition, gProps, 15f, 2.0f, 23.88f, 180f);
            var mover = frame.AddComponent<UnseenMover>();
            EdUtil.Set(mover, "positions", positions);
            EdUtil.Set(mover, "minPlayerDistance", 4f);
        }

        // ---------- Puerta de salida (reaparece al sellar el expediente) ----------
        static void GuideSign(Transform parent, Vector3 pos, float yaw, Vector3 worldDir, bool down = false)
        {
            var sign = new GameObject("GuideSign").transform;
            sign.SetParent(parent, false);
            sign.position = pos;
            sign.rotation = Quaternion.Euler(0f, yaw, 0f);

            KitBuilder.Part(sign, "Plate", new Vector3(1.15f, 0.32f, 0.03f), "M_ExitGreen", Vector3.zero);
            KitBuilder.Text(sign, "SALIDA", 0.1f, Color.white, new Vector3(-0.22f, 0.16f, 0.02f));

            var arrow = new GameObject("Arrow").transform;
            arrow.SetParent(sign, false);
            arrow.localPosition = new Vector3(0.38f, 0.16f, 0.02f);
            float dot = Vector3.Dot(worldDir.normalized, sign.right);
            arrow.localRotation = Quaternion.Euler(0f, 0f, down ? -90f : (dot >= 0f ? 0f : 180f));
            KitBuilder.Part(arrow, "Shaft", new Vector3(0.34f, 0.05f, 0.02f), "M_ExitWhite", new Vector3(-0.06f, -0.025f, 0f));
            KitBuilder.Part(arrow, "HeadA", new Vector3(0.16f, 0.05f, 0.02f), "M_ExitWhite", new Vector3(0.05f, 0.026f, 0f), false, null, new Vector3(0f, 0f, -40f));
            KitBuilder.Part(arrow, "HeadB", new Vector3(0.16f, 0.05f, 0.02f), "M_ExitWhite", new Vector3(0.05f, -0.076f, 0f), false, null, new Vector3(0f, 0f, 40f));

            var glow = new GameObject("Glow");
            glow.transform.SetParent(sign, false);
            glow.transform.localPosition = new Vector3(0f, 0.16f, 0.55f);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.45f, 1f, 0.6f); l.intensity = 1.6f; l.range = 3.4f;
            l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
        }

        static GameObject BuildExitGuide()
        {
            var root = new GameObject("ExitGuide").transform;
            root.SetParent(gProps, false);
            Vector3 west = Vector3.left, south = Vector3.back;
            const float y = 2.65f;
            const float off = 0.115f;

            // Pasillo principal: pared norte, de cara al sur, flecha al oeste.
            GuideSign(root, new Vector3(26f, y, CorrZ1 - off), 180f, west);
            GuideSign(root, new Vector3(18f, y, CorrZ1 - off), 180f, west);
            GuideSign(root, new Vector3(10f, y, CorrZ1 - off), 180f, west);
            // Vestíbulo: pared este, de cara al oeste, flecha al sur.
            GuideSign(root, new Vector3(LobbyX1 - off, y, 5.5f), -90f, south);
            // Sobre la puerta de salida.
            GuideSign(root, new Vector3(6f, 2.95f, ZMin + off), 0f, south, true);

            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        static void BuildExitDoor()
        {
            var group = new GameObject("ExitToLibrary").transform;
            group.SetParent(gInter, false);

            var patch = Box(group, "WallPatch_ExitDoor", new Vector3(1.1f, H, 0.2f), "M_WallWhite", ExitDoorPos, true, new Vector2(1f, 1f));

            var door = new GameObject("ExitDoor");
            door.transform.SetParent(group, false);
            door.transform.position = ExitDoorPos;
            Inst(K.doorFrame, door.transform, ExitDoorPos.x, 0f, ExitDoorPos.z, 0f);
            var leaf = KitBuilder.Part(door.transform, "Leaf", new Vector3(0.9f, 2.05f, 0.04f), "M_DoorWood", Vector3.zero, true);
            leaf.transform.position = ExitDoorPos;
            var exit = leaf.AddComponent<LevelExitDoor>();
            EdUtil.Set(exit, "prompt", "Volver a la biblioteca");
            EdUtil.Set(exit, "completesObjectiveId", "return_library");
            var exitTarget = leaf.AddComponent<ObjectiveTarget>();
            EdUtil.Set(exitTarget, "objectiveId", "return_library");
            EdUtil.Set(exitTarget, "label", "Salida");
            EdUtil.Set(exitTarget, "glow", false);
            EdUtil.Set(exitTarget, "markerOffset", new Vector3(0f, 1.2f, 0f));
            var sign = Box(door.transform, "Sign_Biblioteca", new Vector3(0.9f, 0.22f, 0.03f), "M_ExitGreen", new Vector3(ExitDoorPos.x, 2.2f, 0.115f), false);
            KitBuilder.Text(sign.transform, "BIBLIOTECA", 0.075f, Color.white, new Vector3(0f, 0.11f, 0.02f));
            var glow = new GameObject("ExitGlow");
            glow.transform.SetParent(door.transform, false);
            glow.transform.position = new Vector3(ExitDoorPos.x, 2.0f, 0.9f);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.5f, 1f, 0.7f); l.intensity = 2.2f; l.range = 4f; l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            door.SetActive(false);

            var guide = BuildExitGuide();

            var gate = new GameObject("ExitGate");
            gate.transform.SetParent(gSys, false);
            var og = gate.AddComponent<ObjectiveGate>();
            EdUtil.Set(og, "objectiveId", "stamp_expediente");
            EdUtil.SetObjects(og, "activate", new UnityEngine.Object[] { door, guide });
            EdUtil.SetObjects(og, "deactivate", new UnityEngine.Object[] { patch });
            EdUtil.Set(og, "toast", "Expediente sellado. Vuelve a la entrada de la Rectoría.");
        }

        // ---------- Sistemas, jugador, audio y sondas ----------
        static void BuildSystems()
        {
            var sys = gSys.gameObject;
            var audio = sys.AddComponent<AudioService>();
            EdUtil.Set(audio, "library", lib);
            sys.AddComponent<MissionManager>();
            var lm = sys.AddComponent<LevelManager>();
            EdUtil.Set(lm, "level", level6);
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

            // Pasos internos de stamp_expediente: registro → expediente → sello (bloqueos físicos, no objetivos).
            var chainGo = new GameObject("ExpedienteSteps");
            chainGo.transform.SetParent(gSys, false);
            var chain = chainGo.AddComponent<MissionStepChain>();
            EdUtil.Set(chain, "objectiveId", "stamp_expediente");
            EdUtil.Set(chain, "totalSteps", 3);
            var so = new SerializedObject(chain);
            var stepsProp = so.FindProperty("steps");
            stepsProp.arraySize = 2;
            void SetStep(int i, string label, string noteId, string itemId, GameObject[] on, GameObject[] off, string toast)
            {
                var e = stepsProp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("label").stringValue = label;
                e.FindPropertyRelative("noteId").stringValue = noteId;
                e.FindPropertyRelative("itemId").stringValue = itemId;
                var a = e.FindPropertyRelative("activate"); a.arraySize = on.Length;
                for (int k = 0; k < on.Length; k++) a.GetArrayElementAtIndex(k).objectReferenceValue = on[k];
                var d = e.FindPropertyRelative("deactivate"); d.arraySize = off.Length;
                for (int k = 0; k < off.Length; k++) d.GetArrayElementAtIndex(k).objectReferenceValue = off[k];
                e.FindPropertyRelative("toast").stringValue = toast;
            }
            SetStep(0, "Leer el registro", noteRegistry.id, "", new[] { expedienteInScene, registryRead }, new[] { registryGlowing },
                "El registro indica el pasillo norte del Archivo. Busca tu expediente.");
            SetStep(1, "Recoger el expediente", "", expedienteItem.id, new[] { stampStation }, new GameObject[0],
                "Lleva el expediente a Secretaría y séllalo.");
            so.ApplyModifiedPropertiesWithoutUndo();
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
            Emitter("RoomTone", lib.roomTone, new Vector3(15f, 1.6f, 15f), 0.22f, 1f, 70f, 0f);
            int i = 0;
            foreach (var p in new[] { new Vector3(6, 3.3f, 9.5f), new Vector3(18, 3.3f, 9.5f), new Vector3(27, 3.3f, 9.5f),
                                      new Vector3(3, 3.3f, 16f), new Vector3(8, 3.3f, 19f), new Vector3(22, 3.3f, 15f),
                                      new Vector3(27, 3.3f, 19f), new Vector3(13, 3.3f, 17f), new Vector3(17, 3.3f, 17f),
                                      new Vector3(15, 3.3f, 22.5f) })
                Emitter("FluorescentHum_" + i++, lib.fluorescentHum, p, 0.32f, 2f, 10f, 1f);
            i = 0;
            foreach (var p in new[] { new Vector3(12, 3.2f, 9.5f), new Vector3(15, 3.2f, 15f), new Vector3(24, 3.2f, 22.5f) })
                Emitter("ElectricNoise_" + i++, lib.electricNoise, p, 0.28f, 2f, 9f, 1f);

            Reverb("Reverb_Vestibulo", new Vector3(6f, 1.7f, 4f), 8f, 14f, AudioReverbPreset.Room);
            Reverb("Reverb_Pasillo", new Vector3(15f, 1.7f, 9.5f), 20f, 30f, AudioReverbPreset.Hallway);
            Reverb("Reverb_Archivo", new Vector3(5f, 1.7f, 16f), 8f, 12f, AudioReverbPreset.Room);
            Reverb("Reverb_Secretaria", new Vector3(24f, 1.7f, 16f), 8f, 12f, AudioReverbPreset.Room);
            Reverb("Reverb_Rectoria", new Vector3(15f, 1.7f, 17.5f), 6f, 10f, AudioReverbPreset.Room);
        }

        static void BuildProbes()
        {
            var lp = new GameObject("LightProbes");
            lp.transform.SetParent(gProbes, false);
            var group = lp.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            for (float x = 1f; x <= 29f; x += 3f)
                for (float z = 1f; z <= 23f; z += 3f)
                    foreach (float y in new[] { 0.9f, 1.9f }) pts.Add(new Vector3(x, y, z));
            group.probePositions = pts.ToArray();

            foreach (var (name, c, size) in new[] {
                ("ReflectionProbe_Sur", new Vector3(15f, 1.75f, 5.5f), new Vector3(32f, 3.5f, 12f)),
                ("ReflectionProbe_Norte", new Vector3(15f, 1.75f, 18.5f), new Vector3(32f, 3.5f, 14f)) })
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

        // ---------- NavMesh y profesores (1 hostil + 2 inofensivos) ----------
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

        static void BuildNavMeshAndTeacher()
        {
            var center = new Vector3(15f, 1.75f, 12f);
            var size = new Vector3(32f, 6f, 26f);
            var bounds = new Bounds(center, size);
            var data = LevelNavMesh.Build(bounds);
            string path = SceneFolder + "/Level_06_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);

            var holder = new GameObject("NavMesh");
            holder.transform.SetParent(gSys, false);
            var lnm = holder.AddComponent<LevelNavMesh>();
            EdUtil.Set(lnm, "data", data);
            EdUtil.Set(lnm, "boundsCenter", center);
            EdUtil.Set(lnm, "boundsSize", size);

            // Un solo recorrido en bucle: pasillo → Secretaría → pasillo trasero → Rectoría → antesala → pasillo → Archivo → pasillo trasero → Secretaría.
            var route = MakeRoute("Route_Rectoria",
                new Vector2(28f, 9.5f), new Vector2(25.45f, 9.5f), new Vector2(25.45f, 12.5f),
                new Vector2(22f, 15f), new Vector2(20.45f, 18.5f), new Vector2(20.45f, 22.5f),
                new Vector2(17.45f, 22.5f), new Vector2(17.45f, 19.5f), new Vector2(17.5f, 16.5f),
                new Vector2(16f, 15.2f), new Vector2(14.45f, 14.6f), new Vector2(14.45f, 12.5f),
                new Vector2(15f, 9.5f), new Vector2(7.9f, 9.5f), new Vector2(7.9f, 12.5f),
                new Vector2(7.5f, 15f), new Vector2(7.5f, 19.5f), new Vector2(7.9f, 22.5f),
                new Vector2(12f, 22.5f), new Vector2(20.45f, 22.5f), new Vector2(20.45f, 18.5f),
                new Vector2(22f, 15f), new Vector2(25.45f, 12.5f), new Vector2(25.45f, 9.5f),
                new Vector2(28f, 9.5f));

            SpawnTeacher("Profesor_Rectoria", new Vector3(28f, 0f, 9.5f), route);

            // Plan de balanceo §3.4: 2 profesores inofensivos con ruta propia (prefab compartido Teacher_Harmless).
            // A: vestíbulo ↔ pasillo principal (oeste). B: Rectoría ↔ pasillo trasero ↔ Secretaría.
            var routeA = MakeRoute("Route_Inofensivo_Vestibulo",
                new Vector2(3.5f, 3.0f), new Vector2(8.5f, 3.0f), new Vector2(8.5f, 6.5f), new Vector2(6f, 9.5f),
                new Vector2(13f, 9.5f), new Vector2(6f, 9.5f), new Vector2(3.5f, 6.5f));
            var routeB = MakeRoute("Route_Inofensivo_Rectoria",
                new Vector2(15f, 17.5f), new Vector2(17.45f, 19.5f), new Vector2(17.45f, 22.5f), new Vector2(20.45f, 22.5f),
                new Vector2(20.45f, 18.5f), new Vector2(22f, 15f), new Vector2(20.45f, 18.5f), new Vector2(20.45f, 22.5f),
                new Vector2(12f, 22.5f), new Vector2(17.45f, 22.5f), new Vector2(17.45f, 19.5f));
            SpawnHarmless("Profesor_Inofensivo_Vestibulo", new Vector3(3.5f, 0f, 3.0f), routeA);
            SpawnHarmless("Profesor_Inofensivo_Rectoria", new Vector3(15f, 0f, 17.5f), routeB);
            ValidateNavMesh(data, route, routeA, routeB);
        }

        static void SpawnTeacher(string name, Vector3 pos, PatrolRoute route)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.teacher, gEnemies);
            go.name = name;
            go.transform.position = pos;
            var ai = go.GetComponent<TeacherAI>();
            EdUtil.Set(ai, "definition", enemy6);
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
            EdUtil.Set(ai, "walkSpeed", 1.0f);
            // RF-26: andar calmado y sin tics (ajustes en la instancia; el prefab compartido no se toca).
            var visual = go.GetComponentInChildren<TeacherVisual>(true);
            if (visual != null)
            {
                foreach (var (f, val) in new[] { ("armSwingDegrees", 14f), ("legSwingDegrees", 20f), ("ticThreshold", 1f), ("ticAmount", 0f), ("torsoLean", 2f), ("neckTilt", 3f) })
                {
                    var so = new SerializedObject(visual);
                    if (so.FindProperty(f) != null) EdUtil.Set(visual, f, val);
                }
            }
        }

        static bool PathOk(Vector3 a, Vector3 b)
        {
            if (!NavMesh.SamplePosition(a, out NavMeshHit ha, 1.5f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(b, out NavMeshHit hb, 1.5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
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

                var checks = new (string label, Vector3 pos)[]
                {
                    ("Registro", new Vector3(2.8f, 0f, 12.4f)),
                    ("Expediente", new Vector3(8.2f, 0f, 17.5f)),
                    ("Sello", new Vector3(24.5f, 0f, 16.6f)),
                    ("Puerta de salida", new Vector3(6f, 0f, 1.2f)),
                };
                int unreachable = 0;
                foreach (var (label, pos) in checks)
                    if (!PathOk(PlayerSpawn, pos))
                    {
                        unreachable++;
                        Report.Add($"  ERROR: '{label}' ({pos.x:0.0}, {pos.z:0.0}) no es alcanzable desde el inicio.");
                    }
                Report.Add($"Puntos de misión: {checks.Length}; {unreachable} inalcanzables.");

                foreach (var route in routes)
                {
                    int bad = 0;
                    for (int i = 0; i < route.Count; i++)
                        if (!PathOk(route.GetPoint(0), route.GetPoint(i))) bad++;
                    Report.Add((bad == 0 ? "" : "ERROR: ") + $"Ruta {route.name}: {route.Count} puntos, {bad} fuera de la red.");
                }

                bool exitOk = PathOk(new Vector3(15f, 0f, 9.5f), new Vector3(6f, 0f, 1.5f));
                Report.Add(exitOk ? "La puerta de salida es alcanzable desde el pasillo." : "ERROR: la puerta de salida no es alcanzable.");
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
                scenes.Insert(idx >= 0 ? idx + 1 : scenes.Count, new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            Report.Add("Build Settings: Nivel 6 añadido y habilitado (el resto se conserva).");
        }

        static void StartBake()
        {
            try
            {
                string path = SceneFolder + "/Level_06_LightingSettings.lighting";
                AssetDatabase.DeleteAsset(path);
#pragma warning disable CS0618
                var ls = new LightingSettings
                {
                    lightmapper = LightingSettings.Lightmapper.UnityComputeGPU,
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

                Lightmapping.bakeCompleted += OnBakeCompleted;
                if (Lightmapping.BakeAsync())
                {
                    Report.Add("Iluminación: horneado iniciado (puede tardar varios minutos).");
                    WriteReport();
                }
                else
                {
                    Lightmapping.bakeCompleted -= OnBakeCompleted;
                    Report.Add("AVISO: este equipo no pudo iniciar el horneado de luz (en macOS suele faltar Rosetta). " +
                               "La escena queda jugable con luces en tiempo real; vuelve a hornear en el equipo de build.");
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
            foreach (var line in Report) Debug.Log("[Aula0 N6] " + line);
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Permite lanzar la construcción del Nivel 6 sin tocar el editor: crea Library/aula0_build_l6.request.</summary>
    [InitializeOnLoad]
    static class Level06AutoBuild
    {
        static double nextPoll;
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_build_l6.request");

        static Level06AutoBuild() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(RequestFile);
            Level06Builder.Build();
        }
    }
}
