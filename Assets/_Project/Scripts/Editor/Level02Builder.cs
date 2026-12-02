using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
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
    /// Construye la escena Level_02_Docencia1 (menú «Aula 0 > Construir Nivel 2 (Docencia 1)»).
    ///
    /// A diferencia de <see cref="Level01Builder"/>, NO regenera el proyecto: reutiliza el kit, el jugador, el profesor, el audio y
    /// el post-proceso que ya existen, y solo escribe lo del Nivel 2 (escena, kit de salón, materiales/texturas propios, misión,
    /// firmas, notas) y los pequeños ajustes de datos del Nivel 1 (biblioteca como hub, instrucciones breves).
    ///
    /// Distribución (1 unidad = 1 m): tres pasillos largos (S, M, N) unidos por dos conectores (O, E) forman una retícula con
    /// bucles; los salones (7x7 m) cuelgan de los pasillos en damero, así que hay muros ciegos y salas inaccesibles. El jugador
    /// aparece en el salón de la esquina suroeste; la puerta por la que «entró» se cierra y desaparece, y reaparece al reunir
    /// las firmas.
    /// </summary>
    public static class Level02Builder
    {
        public const string SceneFolder = EdUtil.Root + "/Scenes/Levels/Level_02_Docencia1";
        public const string ScenePath = SceneFolder + "/Level_02_Docencia1.unity";

        const string KitFolder = EdUtil.Root + "/Prefabs/Environment/ClassroomKit";
        const string InteractFolder = EdUtil.Root + "/Prefabs/Interactables";
        const string LibraryKitFolder = EdUtil.Root + "/Prefabs/Environment/LibraryKit";
        const string TexFolder = EdUtil.Root + "/Art/Textures/Environment";
        const string SignTexFolder = EdUtil.Root + "/Art/Textures/Signage";
        const string MatFolder = EdUtil.Root + "/Art/Materials/Environment";
        const string DataFolder = EdUtil.Root + "/ScriptableObjects";

        const float H = KitBuilder.WallHeight;
        const float RoomSize = 7f;
        const float CorrW = 3.2f;
        const float XMin = -3.2f, XMax = 45.2f;                 // extremos de los pasillos largos (incluye los conectores)
        const float ZS0 = 7f, ZS1 = 10.2f, ZM0 = 17.2f, ZM1 = 20.4f, ZN0 = 27.4f, ZN1 = 30.6f;
        static readonly float[] RowZ = { 0f, 10.2f, 20.4f, 30.6f };
        static readonly Vector3 PlayerSpawn = new Vector3(3.5f, 0f, 1.5f);
        static readonly Vector3 ExitDoorPos = new Vector3(3.5f, 0f, 0f);

        const StaticEditorFlags Structure = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

        // ---------- Datos del nivel ----------
        class Kit
        {
            public GameObject wall1, wall2, wall4, pillar, doorFrame, window2, window4, fixtureFlicker, signPlate, tableRect, chair, plant, cart, locker, lockerHide, note, player, teacher;
            // Propios del Nivel 2
            public GameObject desk, whiteboard, extinguisher, fixtureLit, fixtureDead, firma1, firma2, doorFrameTall;
        }

        class Room
        {
            public int row, col;
            public bool doorNorth;
            public string number, variant, board;
            public bool start;
            public float X0 => col * RoomSize;
            public float Z0 => RowZ[row];
            public bool FarSouth => doorNorth;                       // la puerta al norte => el pizarrón está al sur
            public float WallZ => doorNorth ? Z0 + RoomSize : Z0;     // muro del pasillo
            public Vector3 Center => new Vector3(X0 + RoomSize * 0.5f, 0f, Z0 + RoomSize * 0.5f);
            public Vector3 Local(float u, float d) => new Vector3(X0 + RoomSize * 0.5f + u, 0f, FarSouth ? Z0 + d : Z0 + RoomSize - d);
            public float FaceYaw => FarSouth ? 180f : 0f;             // hacia el pizarrón
            public float DoorYaw => FarSouth ? 0f : 180f;             // hacia la puerta
        }

        static readonly Room[] Rooms =
        {
            new Room { row = 0, col = 0, doorNorth = true,  number = "205",  variant = "start",  board = "BIENVENIDO\nDOCENCIA 1", start = true },
            new Room { row = 0, col = 2, doorNorth = true,  number = "207",  variant = "normal", board = "EXAMEN\n340" },
            new Room { row = 0, col = 4, doorNorth = true,  number = "340",  variant = "ceiling", board = "AL REVÉS" },
            new Room { row = 1, col = 1, doorNorth = false, number = "205",  variant = "normal", board = "205 = 340" },
            new Room { row = 1, col = 3, doorNorth = false, number = "212",  variant = "backwards", board = "VOLTEA" },
            new Room { row = 1, col = 5, doorNorth = true,  number = "205",  variant = "pile",   board = "NO ME\nOLVIDES" },
            new Room { row = 2, col = 0, doorNorth = false, number = "340",  variant = "normal", board = "FIRMAS HASTA\nLAS 25:00" },
            new Room { row = 2, col = 2, doorNorth = false, number = "207",  variant = "giant",  board = "SIGUE LA CLASE" },
            new Room { row = 2, col = 4, doorNorth = true,  number = "000",  variant = "lone",   board = "NO HAY SALIDA" },
            new Room { row = 3, col = 1, doorNorth = false, number = "2-05", variant = "normal", board = "2-05" },
            new Room { row = 3, col = 3, doorNorth = false, number = "212",  variant = "normal", board = "¿DÓNDE ESTÁ\nLA SALIDA?" },
            new Room { row = 3, col = 5, doorNorth = false, number = "340",  variant = "normal", board = "340" },
        };

        static Kit K;
        static System.Random rng;
        static readonly List<string> Report = new List<string>();
        static Transform gWalls, gFloors, gCeil, gFurn, gProps, gInter, gLights, gAudio, gSys, gEnemies, gProbes, gSpawn, gHide;
        static readonly List<(string label, Vector3 pos, Quaternion rot, GameObject go)> SigPoints = new List<(string, Vector3, Quaternion, GameObject)>();
        static LevelDefinition level2;
        static MissionDefinition mission2;
        static EnemyDefinition enemy2;
        static ItemDefinition firmaItem1, firmaItem2;
        static NoteDefinition noteA, noteB;
        static VolumeProfile profile, vhsProfile;
        static AudioLibrary lib;
        static Volume vhsVolume;
        static int litCount, deadCount, flickerCount;

        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_build_l2_report.txt");

        // =====================================================================================================
        // Punto de entrada
        // =====================================================================================================
        [MenuItem("Aula 0/Construir Nivel 2 (Docencia 1)")]
        public static void Build()
        {
            if (Lightmapping.isRunning) Lightmapping.Cancel();
            Report.Clear();
            SigPoints.Clear();
            litCount = deadCount = flickerCount = 0;
            try
            {
                Report.Add("== Aula 0: construcción del Nivel 2 (Docencia 1) ==");
                for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                {
                    var open = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                    if (open.isDirty && open.path != ScenePath) // la propia escena del Nivel 2 se sobrescribe, no importa que esté sucia
                    {
                        Report.Add($"ABORTADO: la escena abierta '{open.name}' tiene cambios sin guardar. Guárdala (Ctrl+S) o descártala y vuelve a lanzar la construcción.");
                        Finish();
                        return;
                    }
                }
                if (!LoadKit()) { Finish(); return; }

                BuildTexturesAndMaterials();
                BuildClassroomKit();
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
            K.plant = L(LibraryKitFolder + "/Plant.prefab"); K.cart = L(LibraryKitFolder + "/BookCart.prefab");
            K.locker = L(LibraryKitFolder + "/Locker.prefab"); K.lockerHide = L(InteractFolder + "/Locker_Hide.prefab");
            K.note = L(InteractFolder + "/Note_Paper.prefab");
            K.player = L(EdUtil.Root + "/Prefabs/Player/Player.prefab"); K.teacher = L(EdUtil.Root + "/Prefabs/Enemies/Teacher_Hostile.prefab");

            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_PostProcess.asset");
            vhsProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_VHS.asset");
            lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(EdUtil.Root + "/Audio/AudioLibrary.asset");
            if (profile == null) missing.Add("Aula0_PostProcess.asset");
            if (vhsProfile == null) missing.Add("Aula0_VHS.asset");
            if (lib == null) missing.Add("AudioLibrary.asset");

            if (missing.Count > 0)
            {
                Report.Add("ERROR: faltan recursos del kit del Nivel 1. Ejecuta antes «Aula 0 > Construir Nivel 1 (todo)». Faltan:");
                foreach (var m in missing) Report.Add("  " + m);
                return false;
            }
            return true;
        }

        // =====================================================================================================
        // Texturas y materiales propios del Nivel 2
        // =====================================================================================================
        static void BuildTexturesAndMaterials()
        {
            EdUtil.EnsureFolder(TexFolder); EdUtil.EnsureFolder(SignTexFolder); EdUtil.EnsureFolder(MatFolder);

            var tile = WriteTexture(TexFolder + "/Hall_Tile_Albedo.png", 256, 256, TilePixels(256));
            var brick = WriteTexture(TexFolder + "/Brick_Yellow_Albedo.png", 512, 512, BrickPixels(512));
            var sigA = WriteTexture(SignTexFolder + "/Firma_A_Albedo.png", 256, 362, SignaturePixels(256, 362, 3));
            var sigB = WriteTexture(SignTexFolder + "/Firma_B_Albedo.png", 256, 362, SignaturePixels(256, 362, 8));

            Lit("M_FloorTileBeige", MatFolder, new Color(1f, 1f, 1f), tile, 0.4f);
            Lit("M_BrickYellow", MatFolder, new Color(1f, 1f, 1f), brick, 0.12f);
            Lit("M_Whiteboard", MatFolder, new Color(0.86f, 0.88f, 0.84f), null, 0.55f);
            Lit("M_SignatureA", EdUtil.Root + "/Art/Materials/Props", Color.white, sigA, 0.1f);
            Lit("M_SignatureB", EdUtil.Root + "/Art/Materials/Props", Color.white, sigB, 0.1f);
            var white = Lit("M_ExitWhite", MatFolder, new Color(0.95f, 0.98f, 0.95f), null, 0.2f);
            white.SetColor("_EmissionColor", new Color(0.9f, 1f, 0.92f) * 1.2f);
            white.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(white);
            var green = Lit("M_ExitGreen", MatFolder, new Color(0.08f, 0.45f, 0.2f), null, 0.3f);
            green.SetColor("_EmissionColor", new Color(0.1f, 0.9f, 0.35f) * 1.1f);
            green.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(green);
            AssetDatabase.SaveAssets();
            Report.Add("Texturas y materiales del Nivel 2 listos (baldosa beige, ladrillo amarillo, pizarrón, firmas).");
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

        /// <summary>Baldosa beige de 60 cm con junta oscura. La textura cubre 1.2 m (2x2 baldosas).</summary>
        static Color32[] TilePixels(int size)
        {
            var px = new Color32[size * size];
            int cell = size / 2;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int tx = x % cell, ty = y % cell;
                    bool grout = tx < 3 || ty < 3;
                    float tileVar = (Hash01(x / cell, y / cell, 5) - 0.5f) * 0.06f;
                    float noise = (Hash01(x, y, 9) - 0.5f) * 0.045f + (Mathf.PerlinNoise(x * 0.06f, y * 0.06f) - 0.5f) * 0.08f;
                    Color c = grout ? new Color(0.46f, 0.43f, 0.36f) : new Color(0.80f, 0.74f, 0.60f) * (1f + tileVar + noise);
                    px[y * size + x] = ToC32(c);
                }
            return px;
        }

        /// <summary>Ladrillo amarillo (hiladas de 6 cm, ladrillos de 25 cm, trabado). La textura cubre 1 m x 1 m.</summary>
        static Color32[] BrickPixels(int size)
        {
            var px = new Color32[size * size];
            int rows = 16, rowH = size / rows, brickW = size / 4;
            for (int y = 0; y < size; y++)
            {
                int row = y / rowH;
                int shift = (row % 2) * (brickW / 2);
                for (int x = 0; x < size; x++)
                {
                    int bx = (x + shift) % brickW;
                    int bi = (x + shift) / brickW;
                    bool mortar = bx < 3 || (y % rowH) < 3;
                    float v = (Hash01(bi, row, 2) - 0.5f) * 0.12f + (Hash01(x, y, 4) - 0.5f) * 0.05f;
                    Color c = mortar ? new Color(0.78f, 0.74f, 0.60f) : new Color(0.86f, 0.71f, 0.36f) * (1f + v);
                    px[y * size + x] = ToC32(c);
                }
            }
            return px;
        }

        /// <summary>Hoja con renglones y, abajo, una firma a tinta azul (curva de bucles distinta según la semilla).</summary>
        static Color32[] SignaturePixels(int w, int h, int seed)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.04f + seed, y * 0.04f) - 0.5f) * 0.06f;
                    px[y * w + x] = ToC32(new Color(0.91f + n, 0.89f + n, 0.80f + n));
                }

            void Rect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++) px[y * w + x] = ToC32(c);
            }
            void Stamp(float cx, float cy, float r, Color c)
            {
                int ir = Mathf.CeilToInt(r) + 1;
                for (int dy = -ir; dy <= ir; dy++)
                    for (int dx = -ir; dx <= ir; dx++)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d > r) continue;
                        int x = Mathf.RoundToInt(cx) + dx, y = Mathf.RoundToInt(cy) + dy;
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        px[y * w + x] = ToC32(c);
                    }
            }

            var gray = new Color(0.55f, 0.55f, 0.52f);
            Rect(24, h - 36, 150, h - 26, new Color(0.30f, 0.30f, 0.30f)); // encabezado
            for (int i = 0; i < 7; i++) Rect(24, h - 70 - i * 20, 24 + 120 + (int)(Hash01(i, seed, 1) * 90f), h - 67 - i * 20, gray);
            Rect(24, 78, w - 24, 80, gray);                                  // línea de firma

            var ink = new Color(0.08f, 0.13f, 0.50f);
            float baseY = 110f;
            int loops = 7 + seed % 3;
            for (float t = 0f; t <= 1f; t += 0.0015f)
            {
                float x = Mathf.Lerp(34f, w - 34f, t);
                float y = baseY + Mathf.Sin(t * loops * Mathf.PI) * 20f * (1f - t * 0.45f) + Mathf.Sin(t * 29f + seed) * 6f + Mathf.Cos(t * 11f) * 8f;
                Stamp(x, y, 2.3f, ink);
            }
            return px;
        }

        // =====================================================================================================
        // Kit del salón (prefabs propios del Nivel 2)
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

        static void BuildClassroomKit()
        {
            EdUtil.EnsureFolder(KitFolder);

            // Pupitre: silla con paleta (frente +Z, paleta a la derecha), como en las fotos de referencia.
            var desk = new GameObject("StudentDesk");
            var t = desk.transform;
            KitBuilder.Part(t, "Seat", new Vector3(0.42f, 0.04f, 0.40f), "M_ChairPlastic", new Vector3(0f, 0.43f, -0.05f));
            KitBuilder.Part(t, "Back", new Vector3(0.42f, 0.30f, 0.03f), "M_ChairPlastic", new Vector3(0f, 0.50f, -0.26f), false, null, new Vector3(-6f, 0f, 0f));
            foreach (var lx in new[] { -0.18f, 0.18f })
                foreach (var lz in new[] { -0.22f, 0.10f })
                    KitBuilder.Part(t, "Leg", new Vector3(0.03f, 0.43f, 0.03f), "M_Dark", new Vector3(lx, 0f, lz));
            KitBuilder.Part(t, "ArmPost", new Vector3(0.03f, 0.74f, 0.03f), "M_Dark", new Vector3(0.24f, 0f, 0.05f));
            KitBuilder.Part(t, "Tablet", new Vector3(0.56f, 0.03f, 0.38f), "M_Wood", new Vector3(0.30f, 0.74f, 0.10f));
            KitBuilder.Part(t, "BookRack", new Vector3(0.36f, 0.02f, 0.26f), "M_Dark", new Vector3(0.0f, 0.27f, 0.12f));
            AddBoxCollider(desk, new Vector3(0.46f, 0.5f, 0.46f), new Vector3(0f, 0.25f, -0.04f));
            AddBoxCollider(desk, new Vector3(0.56f, 0.8f, 0.38f), new Vector3(0.30f, 0.4f, 0.10f));
            K.desk = SavePrefab(desk, KitFolder, true);

            // Marco de puerta alto: el agente de navegación de los profesores mide 2.4 m y el marco de la biblioteca solo deja 2.1 m.
            var frame = new GameObject("DoorFrame_Tall");
            KitBuilder.Part(frame.transform, "JambL", new Vector3(0.08f, 2.55f, 0.24f), "M_DoorWood", new Vector3(-0.51f, 0f, 0f), true);
            KitBuilder.Part(frame.transform, "JambR", new Vector3(0.08f, 2.55f, 0.24f), "M_DoorWood", new Vector3(0.51f, 0f, 0f), true);
            KitBuilder.Part(frame.transform, "Header", new Vector3(1.1f, H - 2.55f, 0.2f), "M_WallWhite", new Vector3(0f, 2.55f, 0f), true);
            K.doorFrameTall = SavePrefab(frame, KitFolder, true);

            // Pizarrón blanco (frente +Z): marco, superficie y charola.
            var wb = new GameObject("Whiteboard");
            KitBuilder.Part(wb.transform, "Frame", new Vector3(3.3f, 1.25f, 0.05f), "M_MetalCream", new Vector3(0f, 0.95f, 0f));
            KitBuilder.Part(wb.transform, "Surface", new Vector3(3.2f, 1.15f, 0.02f), "M_Whiteboard", new Vector3(0f, 1.0f, 0.03f));
            KitBuilder.Part(wb.transform, "Tray", new Vector3(3.0f, 0.04f, 0.1f), "M_MetalCream", new Vector3(0f, 0.93f, 0.06f));
            K.whiteboard = SavePrefab(wb, KitFolder, true);

            // Extintor con su letrero rojo (frente +Z, contra la pared).
            var ex = new GameObject("Extinguisher_Wall");
            KitBuilder.Part(ex.transform, "Sign", new Vector3(0.30f, 0.40f, 0.015f), "M_SignRed", new Vector3(0f, 1.55f, 0f));
            KitBuilder.Text(ex.transform, "EXTINTOR", 0.03f, Color.white, new Vector3(0f, 1.9f, 0.01f));
            KitBuilder.Part(ex.transform, "Body", new Vector3(0.16f, 0.50f, 0.16f), "M_SignRed", new Vector3(0f, 0.95f, 0.1f));
            KitBuilder.Part(ex.transform, "Head", new Vector3(0.1f, 0.08f, 0.1f), "M_Dark", new Vector3(0f, 1.45f, 0.1f));
            AddBoxCollider(ex, new Vector3(0.2f, 0.6f, 0.2f), new Vector3(0f, 1.2f, 0.1f));
            K.extinguisher = SavePrefab(ex, KitFolder, true);

            // Luminarias fijas: encendida (luz de área horneada) y apagada.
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
            K.fixtureLit = SavePrefab(lit, KitFolder, true);

            var dead = new GameObject("Fixture_Dead");
            KitBuilder.Part(dead.transform, "Panel", new Vector3(1.2f, 0.06f, 0.3f), "M_PlafonDead", new Vector3(0f, H - 0.06f, 0f));
            K.fixtureDead = SavePrefab(dead, KitFolder, true);

            // Firmas de profesores (hoja plana, cara hacia +Y): brillan en verde con la cámara de mano.
            K.firma1 = SignaturePrefab("Item_Firma1", "M_SignatureA", "firma_1", "Recoger firma");
            K.firma2 = SignaturePrefab("Item_Firma2", "M_SignatureB", "firma_2", "Recoger firma");
            Report.Add("Kit del salón: pupitre, pizarrón, extintor, luminarias y 2 firmas.");
        }

        static GameObject SignaturePrefab(string name, string material, string itemId, string prompt)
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

            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(DataFolder + "/Items/Item_" + (itemId == "firma_1" ? "Firma1" : "Firma2") + ".asset");
            var pick = root.AddComponent<PickupItem>();
            EdUtil.Set(pick, "item", item);
            EdUtil.Set(pick, "prompt", prompt);
            var reveal = root.AddComponent<CameraRevealable>();
            EdUtil.Set(reveal, "auraMaterial", MaterialFactory.Get("M_CameraAura"));
            EdUtil.Set(reveal, "auraSize", 0.6f);
            return SavePrefab(root, InteractFolder, false);
        }

        // =====================================================================================================
        // Datos: objetos, notas, misión, enemigo y ajustes de los niveles 1 y 2
        // =====================================================================================================
        static void BuildData()
        {
            EdUtil.EnsureFolder(DataFolder + "/Items"); EdUtil.EnsureFolder(DataFolder + "/Notes");
            EdUtil.EnsureFolder(DataFolder + "/Missions"); EdUtil.EnsureFolder(DataFolder + "/Enemies");

            firmaItem1 = EdUtil.LoadOrCreate<ItemDefinition>(DataFolder + "/Items/Item_Firma1.asset");
            firmaItem1.id = "firma_1"; firmaItem1.displayName = "Firma de la Profa. Adriana"; firmaItem1.persists = false;
            firmaItem1.description = "Una de las firmas que necesitas en tu hoja de no adeudo.";
            firmaItem2 = EdUtil.LoadOrCreate<ItemDefinition>(DataFolder + "/Items/Item_Firma2.asset");
            firmaItem2.id = "firma_2"; firmaItem2.displayName = "Firma del Dr. Hugo"; firmaItem2.persists = false;
            firmaItem2.description = "La segunda firma que necesitas en tu hoja de no adeudo.";
            EditorUtility.SetDirty(firmaItem1); EditorUtility.SetDirty(firmaItem2);
            AssetDatabase.SaveAssets();
            // Las firmas apuntan a estos assets: los prefabs se regeneran después de crearlos.
            K.firma1 = SignaturePrefab("Item_Firma1", "M_SignatureA", "firma_1", "Recoger firma");
            K.firma2 = SignaturePrefab("Item_Firma2", "M_SignatureB", "firma_2", "Recoger firma");

            noteA = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Docencia_A.asset");
            noteA.id = "docencia_a"; noteA.title = "Nota de un estudiante"; noteA.optional = true;
            noteA.body = "Tercera vez que paso por el salón 205.\nLos números no tienen sentido: 205, 207, 340, 205…\n\nNo corras. Los profesores te oyen desde lejos.\n\nSi ves la luz parpadear, escóndete.";
            noteB = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Docencia_B.asset");
            noteB.id = "docencia_b"; noteB.title = "Lista de asistencia"; noteB.optional = true;
            noteB.body = "PRESENTES: 0\nAUSENTES: todos\n\nEl profesor sigue pasando lista aunque nadie responda.\n\nNo contestes cuando te llame.";
            EditorUtility.SetDirty(noteA); EditorUtility.SetDirty(noteB);

            string enemyPath = DataFolder + "/Enemies/Enemy_ProfesorHostil_Nivel2.asset";
            enemy2 = EdUtil.LoadOrCreate<EnemyDefinition>(enemyPath);
            // Valores del Nivel 2 según docs/PLAN_BALANCEO.md §3.4 (el más suave: 1 hostil). Se escriben en cada construcción
            // para que el verificador de la curva (Aula 0 > Verificar curva de dificultad) y el juego lean siempre lo mismo.
            enemy2.patrolSpeed = 1.2f; enemy2.investigateSpeed = 1.8f; enemy2.chaseSpeed = 3.0f;
            enemy2.viewDistance = 11f; enemy2.awarenessPerSecond = 0.85f; enemy2.loseSightSeconds = 3.5f;
            EditorUtility.SetDirty(enemy2);

            mission2 = EdUtil.LoadOrCreate<MissionDefinition>(DataFolder + "/Missions/Mission_Level02.asset");
            mission2.id = "m02_docencia1";
            mission2.title = "Reúne las 2 firmas y regresa a la biblioteca.";
            mission2.summary = "Las firmas de tus profesores están repartidas por Docencia 1. Cuando las tengas, la puerta por la que entraste vuelve a aparecer.";
            mission2.objectives = new[]
            {
                new ObjectiveDefinition { id = "collect_signatures", description = "Encuentra las 2 FIRMAS de tus profesores.",
                    hint = "Brillan en verde con la cámara. Pueden estar en una pared, en el piso o sobre una mesa de algún salón.", targetLabel = "" },
                new ObjectiveDefinition { id = "return_library", description = "Regresa al salón por donde entraste.",
                    hint = "Sigue las señales verdes de SALIDA hasta el salón donde empezaste (esquina suroeste): allí ha vuelto a aparecer la puerta.", targetLabel = "" },
            };
            EditorUtility.SetDirty(mission2);

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(EdUtil.Root + "/Resources/LevelCatalog.asset");
            if (catalog == null) throw new Exception("No existe Resources/LevelCatalog.asset. Ejecuta antes «Construir Nivel 1 (todo)».");

            level2 = catalog.Get(2);
            if (level2 == null) throw new Exception("El catálogo no tiene el Nivel 2.");
            level2.sceneName = "Level_02_Docencia1";
            level2.mission = mission2;
            level2.teacherCount = 1;
            level2.returnsToHub = true;
            level2.isHub = false;
            level2.briefingIntro = "Encuentra las 2 firmas de tus profesores. Brillan con la cámara. Si te ven, te persiguen: escóndete.";
            level2.completionMessage = "Tienes las dos firmas. La biblioteca te espera: ahora cualquier puerta lleva al Nivel 3, Docencia 4.";
            EditorUtility.SetDirty(level2);

            // Nivel 1: la biblioteca es el hub (las puertas llevan al siguiente nivel) y las instrucciones son breves.
            var level1 = catalog.Get(1);
            if (level1 != null)
            {
                level1.isHub = true;
                level1.returnsToHub = false;
                level1.briefingIntro = "Reúne tu equipo: cámara, linterna y hoja de no adeudo. Con la cámara los verás brillar.";
                // Al volver de otro nivel el jugador reaparece en la zona de recepción (frente al mostrador, mirando hacia él).
                level1.hasReturnPoint = true;
                level1.returnPoint = new Vector3(23.5f, 0f, 9.2f);
                level1.returnYaw = 180f;
                EditorUtility.SetDirty(level1);
                if (level1.mission != null && level1.mission.objectives != null)
                {
                    foreach (var o in level1.mission.objectives)
                        if (o.id == "find_camera") o.completedByItemId = "camera";
                    EditorUtility.SetDirty(level1.mission);
                }
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Report.Add("Datos: Nivel 2 (misión, 2 firmas, 2 notas, enemigo) y ajustes del Nivel 1 (hub, instrucciones breves, cámara inicial).");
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
            rng = new System.Random(2027);
            EdUtil.EnsureFolder(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            gWalls = Group("Environment_Walls"); gFloors = Group("Environment_Floors"); gCeil = Group("Environment_Ceiling");
            gFurn = Group("Furniture"); gProps = Group("Props_Narrative"); gInter = Group("Interactables");
            gLights = Group("Lighting"); gAudio = Group("Audio"); gSys = Group("_Systems"); gEnemies = Group("Enemies");
            gProbes = Group("Probes"); gSpawn = Group("SignatureSpawnPoints"); gHide = Group("HideSpots");

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.09f, 0.1f, 0.085f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.032f;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.045f);
            RenderSettings.reflectionIntensity = 0.7f;

            BuildFloorsAndCeilings();
            BuildCorridorWalls();
            BuildRoomShells();
            BuildPillarsAndPosts();
            foreach (var r in Rooms) FillRoom(r);
            BuildCorridorDecor();
            BuildExitDoor();
            BuildSignaturePoints();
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

        static readonly Vector2[] FlickerSpots =
        {
            new Vector2(14, 8.6f), new Vector2(26, 8.6f), new Vector2(30, 18.8f), new Vector2(10, 18.8f), new Vector2(6, 29f), new Vector2(34, 29f),
            new Vector2(-1.6f, 24.6f), new Vector2(43.6f, 12.6f), new Vector2(43.6f, 28.6f),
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
                if (rng.NextDouble() < 0.35) go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() * 14.0 - 7.0)); // luminaria torcida
            }
        }

        static void BuildFloorsAndCeilings()
        {
            // Pasillos largos (x 0..42) y conectores (x -3.2..0 y 42..45.2, de z 7 a 30.6).
            var hz = new[] { (ZS0, ZS1), (ZM0, ZM1), (ZN0, ZN1) };
            int i = 0;
            foreach (var (z0, z1) in hz)
            {
                string n = i == 0 ? "S" : i == 1 ? "M" : "N";
                Floor("Floor_Pasillo" + n, 0f, z0, 42f, z1);
                Ceiling("Ceiling_Pasillo" + n, 0f, z0, 42f, z1);
                float zc = (z0 + z1) * 0.5f;
                for (float x = 2f; x <= 40f; x += 4f) Fixture(x, zc, true, 0.8f);
                i++;
            }
            Floor("Floor_ConectorO", XMin, ZS0, 0f, ZN1); Ceiling("Ceiling_ConectorO", XMin, ZS0, 0f, ZN1);
            Floor("Floor_ConectorE", 42f, ZS0, XMax, ZN1); Ceiling("Ceiling_ConectorE", 42f, ZS0, XMax, ZN1);
            for (float z = 8.6f; z <= 30f; z += 4f) { Fixture(-1.6f, z, false, 0.8f); Fixture(43.6f, z, false, 0.8f); }

            foreach (var r in Rooms)
            {
                Floor($"Floor_Salon{r.number}_{r.row}{r.col}", r.X0, r.Z0, r.X0 + RoomSize, r.Z0 + RoomSize);
                Ceiling($"Ceiling_Salon{r.number}_{r.row}{r.col}", r.X0, r.Z0, r.X0 + RoomSize, r.Z0 + RoomSize);
                foreach (float u in new[] { -1.75f, 1.75f })
                    foreach (float v in new[] { -1.75f, 1.75f })
                        Fixture(r.Center.x + u, r.Center.z + v, true, r.start ? 0.95f : 0.6f);
            }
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

        /// <summary>Muro de un pasillo: cada salón que se abre a él aporta ventana-puerta-ventana (la banda de vidrio de las fotos).</summary>
        static void CorridorWall(float xStart, float xEnd, float z)
        {
            var ops = new List<Op>();
            foreach (var r in Rooms)
            {
                if (Mathf.Abs(r.WallZ - z) > 0.01f) continue;
                float b = r.X0 - xStart;
                ops.Add(WinOp(b, 2f));
                ops.Add(DoorOp(b + 2.95f));
                ops.Add(WinOp(b + 5f, 2f));
            }
            WallRun(xStart, z, xEnd, z, ops.ToArray());
        }

        static void BuildCorridorWalls()
        {
            CorridorWall(XMin, XMax, ZS0);   // pasillo S, lado sur (salones A)
            CorridorWall(0f, 42f, ZS1);      // pasillo S, lado norte (salones B hacia el sur)
            CorridorWall(0f, 42f, ZM0);      // pasillo M, lado sur
            CorridorWall(0f, 42f, ZM1);      // pasillo M, lado norte
            CorridorWall(0f, 42f, ZN0);      // pasillo N, lado sur
            CorridorWall(XMin, XMax, ZN1);   // pasillo N, lado norte (salones D)

            // Muros exteriores de los conectores y muros ciegos entre conector y salones.
            WallRun(XMin, ZS0, XMin, ZN1);
            WallRun(XMax, ZS0, XMax, ZN1);
            foreach (float x in new[] { 0f, 42f })
            {
                WallRun(x, ZS1, x, ZM0);
                WallRun(x, ZM1, x, ZN0);
            }
        }

        static bool OnConnectorLine(float x, float z0) => (Mathf.Abs(x) < 0.01f || Mathf.Abs(x - 42f) < 0.01f) && (Mathf.Abs(z0 - RowZ[1]) < 0.01f || Mathf.Abs(z0 - RowZ[2]) < 0.01f);

        /// <summary>Paredes propias de cada salón: fondo (solo filas A y D), lateral oeste con ventanas y lateral este de ladrillo.</summary>
        static void BuildRoomShells()
        {
            foreach (var r in Rooms)
            {
                float x0 = r.X0, x1 = r.X0 + RoomSize, z0 = r.Z0, z1 = r.Z0 + RoomSize;

                // Muro del fondo: solo cuando da al exterior (filas A y D); en B y C coincide con el muro del pasillo vecino.
                if (r.row == 0 || r.row == 3)
                {
                    float zf = r.FarSouth ? z0 : z1;
                    if (r.start) WallRun(x0, zf, x1, zf, GapOp(2.95f, 1.1f));
                    else WallRun(x0, zf, x1, zf);
                }

                if (!OnConnectorLine(x0, z0)) WallRun(x0, z0, x0, z1, WinOp(1.5f, 4f));
                if (!OnConnectorLine(x1, z0))
                    Box(gWalls, $"Ladrillo_{r.number}_{r.row}{r.col}", new Vector3(0.2f, H, RoomSize), "M_BrickYellow", new Vector3(x1, 0f, (z0 + z1) * 0.5f), true, new Vector2(1f, 1f));

                // Postes de esquina para cerrar la junta de los muros.
                foreach (var cx in new[] { x0, x1 })
                    foreach (var cz in new[] { z0, z1 })
                        Box(gWalls, "Post", new Vector3(0.2f, H, 0.2f), "M_WallWhite", new Vector3(cx, 0f, cz), true, new Vector2(1f, 1f));
            }
        }

        static void BuildPillarsAndPosts()
        {
            // Columnas de terracota pegadas a los muros de los pasillos, a cada 7 m (entre salón y salón).
            foreach (var (z, corridorNorth) in new[] { (ZS0, true), (ZS1, false), (ZM0, true), (ZM1, false), (ZN0, true), (ZN1, false) })
                for (int k = 1; k <= 5; k++)
                    Inst(K.pillar, gWalls, 7f * k, 0f, z + (corridorNorth ? 0.27f : -0.27f));

            // Esquinas de los conectores.
            foreach (var p in new[]
            {
                new Vector2(XMin + 0.25f, ZS0 + 0.25f), new Vector2(XMax - 0.25f, ZS0 + 0.25f), new Vector2(XMin + 0.25f, ZN1 - 0.25f), new Vector2(XMax - 0.25f, ZN1 - 0.25f),
                new Vector2(0.25f, ZS1 + 0.25f), new Vector2(41.75f, ZS1 + 0.25f), new Vector2(0.25f, ZM0 - 0.25f), new Vector2(41.75f, ZM0 - 0.25f),
                new Vector2(0.25f, ZM1 + 0.25f), new Vector2(41.75f, ZM1 + 0.25f), new Vector2(0.25f, ZN0 - 0.25f), new Vector2(41.75f, ZN0 - 0.25f),
            })
                Inst(K.pillar, gWalls, p.x, 0f, p.y);
        }

        // ---------- Salones ----------
        static GameObject Desk(Transform parent, Vector3 pos, float yaw, float scale = 1f)
        {
            var go = Inst(K.desk, parent, pos.x, pos.y, pos.z, yaw);
            if (!Mathf.Approximately(scale, 1f)) go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static void FillRoom(Room r)
        {
            // Pizarrón en el muro del fondo (en el salón de inicio se corre para dejar libre la puerta que desaparece).
            float boardU = r.start ? 1.9f : 0f;
            var board = Inst(K.whiteboard, gFurn, r.Local(boardU, 0.12f).x, 0f, r.Local(boardU, 0.12f).z, r.DoorYaw);
            if (r.start) board.transform.localScale = new Vector3(0.74f, 1f, 1f);
            board.name = $"Whiteboard_{r.number}_{r.row}{r.col}";
            var text = KitBuilder.Text(board.transform, r.board, 0.2f, new Color(0.04f, 0.07f, 0.22f), new Vector3(0f, 1.58f, 0.045f));
            text.alignment = TextAlignment.Center;

            // Número del salón sobre la puerta, hacia el pasillo.
            var plate = Inst(K.signPlate, gProps, r.Center.x, 3.0f, r.WallZ + (r.doorNorth ? 0.115f : -0.115f), r.doorNorth ? 0f : 180f);
            plate.GetComponentInChildren<TextMesh>().text = r.number;

            float[] us = { -2.1f, 0f, 2.1f };
            float[] ds = { 3.0f, 4.4f, 5.8f };

            switch (r.variant)
            {
                case "start":
                case "normal":
                    foreach (var d in ds) foreach (var u in us) Desk(gFurn, r.Local(u, d), r.FaceYaw);
                    if (!r.start) TeacherDesk(r);
                    break;

                case "backwards":
                    foreach (var d in ds) foreach (var u in us) Desk(gFurn, r.Local(u, d), r.DoorYaw);
                    TeacherDesk(r);
                    break;

                case "ceiling":
                    // Pupitres pegados al techo, patas hacia abajo.
                    foreach (var d in ds) foreach (var u in us)
                    {
                        var p = r.Local(u, d);
                        var go = Inst(K.desk, gFurn, p.x, H, p.z, r.FaceYaw);
                        go.transform.rotation = Quaternion.Euler(180f, r.FaceYaw, 0f);
                    }
                    TeacherDesk(r);
                    break;

                case "pile":
                    for (int i = 0; i < 16; i++)
                    {
                        float ang = (float)(rng.NextDouble() * Math.PI * 2.0), rad = (float)(rng.NextDouble() * 0.9);
                        var c = r.Center;
                        var go = Inst(K.desk, gFurn, c.x + Mathf.Cos(ang) * rad, (i / 5) * 0.62f, c.z + Mathf.Sin(ang) * rad, (float)(rng.NextDouble() * 360.0));
                        if (i / 5 > 0) go.transform.rotation = Quaternion.Euler((float)(rng.NextDouble() * 50.0 - 25.0), (float)(rng.NextDouble() * 360.0), (float)(rng.NextDouble() * 50.0 - 25.0));
                    }
                    break;

                case "giant":
                    foreach (var u in us)
                    {
                        Desk(gFurn, r.Local(u, 3.2f), r.FaceYaw, 0.55f);
                        Desk(gFurn, r.Local(u, 5.6f), r.FaceYaw, 0.55f);
                    }
                    foreach (var u in new[] { -2.1f, 2.1f })
                    {
                        var p = r.Local(u, 4.4f);
                        var chair = Inst(K.chair, gFurn, p.x, 0f, p.z, r.FaceYaw);
                        chair.transform.localScale = Vector3.one * 2.3f;
                    }
                    TeacherDesk(r);
                    break;

                case "lone":
                    Desk(gFurn, r.Center, r.DoorYaw);
                    foreach (var (u, d) in new[] { (-2.8f, 2.2f), (2.8f, 2.2f), (-2.8f, 4.8f), (2.8f, 4.8f), (-2.8f, 3.5f), (2.8f, 3.5f) })
                    {
                        var p = r.Local(u, d);
                        var chair = Inst(K.chair, gFurn, p.x, 0f, p.z, Mathf.Atan2(r.Center.x - p.x, r.Center.z - p.z) * Mathf.Rad2Deg);
                        chair.AddComponent<UnseenTurner>();
                    }
                    break;
            }

            // Notas de ambiente en dos salones.
            if (r.row == 2 && r.col == 0) PlaceNote(noteA, r.Local(-0.5f, 1.25f), 20f);
            if (r.row == 3 && r.col == 3) PlaceNote(noteB, r.Local(0.55f, 1.2f), -15f);

            // Puntos de aparición de firmas: mesa del profesor, un pupitre y el suelo.
            if (r.variant == "normal" || r.variant == "backwards" || r.variant == "giant")
                SigPoint("Mesa del profesor " + r.number, r.Local(0.55f, 1.2f) + Vector3.up * 0.752f, Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f));
            if (r.variant == "normal" || r.variant == "backwards" || r.variant == "start")
            {
                var dp = r.Local(2.1f, 3.0f);
                Vector3 offset = Quaternion.Euler(0f, r.FaceYaw, 0f) * new Vector3(0.30f, 0.775f, 0.10f);
                SigPoint("Pupitre " + r.number, dp + offset, Quaternion.Euler(0f, r.FaceYaw + 8f, 0f));
            }
            if (!r.start && r.variant != "lone") SigPoint("Piso del salón " + r.number, r.Local(-2.6f, 2.0f) + Vector3.up * 0.006f, Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f));
        }

        static void TeacherDesk(Room r)
        {
            var p = r.Local(0f, 1.2f);
            var desk = Inst(K.tableRect, gFurn, p.x, 0f, p.z, 0f);
            desk.name = $"TeacherDesk_{r.number}_{r.row}{r.col}";
            var chairPos = r.Local(0f, 0.55f);
            Inst(K.chair, gFurn, chairPos.x, 0f, chairPos.z, r.DoorYaw);

            // Se puede uno meter debajo del escritorio del profesor.
            var exit = r.Local(1.4f, 1.2f);
            MakeHideSpot(desk, new Vector3(p.x, 0f, p.z), r.DoorYaw, exit, 0.5f, "Esconderse bajo el escritorio", 75f);
        }

        static void PlaceNote(NoteDefinition note, Vector3 pos, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.note, gInter);
            go.name = "Note_" + note.id;
            go.transform.position = new Vector3(pos.x, 0.757f, pos.z);
            go.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            var rn = go.GetComponent<ReadableNote>();
            EdUtil.Set(rn, "note", note);
            EdUtil.Set(rn, "prompt", "Leer nota");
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

        // ---------- Decoración y distorsión de los pasillos ----------
        static void Locker(float x, float z, float yaw)
        {
            var go = Inst(K.lockerHide, gHide, x, 0f, z, yaw);
            go.name = $"Locker_Hide_{x:0}_{z:0}";
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            MakeHideSpot(go, new Vector3(x, 0f, z), yaw, new Vector3(x, 0f, z) + fwd * 0.95f, 1.55f, "Esconderse", 55f);
        }

        static void Extinguisher(float x, float z, float yaw)
        {
            Inst(K.extinguisher, gProps, x, 0f, z, yaw);
        }

        static void BuildCorridorDecor()
        {
            // Casilleros donde esconderse (frente +Z local): contra los muros ciegos de los pasillos.
            Locker(3.5f, ZS1 - 0.43f, 180f);   Locker(38.5f, ZS1 - 0.43f, 180f);
            Locker(10.5f, ZS0 + 0.43f, 0f);    Locker(24.5f, ZS0 + 0.43f, 0f);
            Locker(3.5f, ZM0 + 0.43f, 0f);     Locker(17.5f, ZM0 + 0.43f, 0f);
            Locker(24.5f, ZM1 - 0.43f, 180f);  Locker(17.5f, ZN0 + 0.43f, 0f);
            Locker(38.5f, ZN0 + 0.43f, 0f);    Locker(3.5f, ZN1 - 0.43f, 180f);
            Locker(XMin + 0.43f, 14f, 90f);    Locker(XMax - 0.43f, 24f, -90f);

            // Extintores con su letrero rojo.
            Extinguisher(3.5f, ZS1 - 0.11f, 180f);   Extinguisher(24.5f, ZM0 + 0.11f, 0f);
            Extinguisher(10.5f, ZN0 + 0.11f, 0f);    Extinguisher(31.5f, ZM1 - 0.11f, 180f);

            // Plantas en las esquinas de los conectores.
            foreach (var p in new[] { new Vector2(-2.7f, 8.0f), new Vector2(44.7f, 29.6f), new Vector2(44.7f, 8.0f) })
                Inst(K.plant, gFurn, p.x, 0f, p.y);

            // DISTORSIÓN 1: hilera de pupitres mirando a la pared; tres giran hacia ti cuando no los ves.
            for (int i = 0; i < 6; i++)
            {
                var go = Desk(gFurn, new Vector3(15f + i, 0f, ZS1 - 0.45f), 0f);
                if (i % 2 == 0) go.AddComponent<UnseenTurner>();
            }
            // DISTORSIÓN 2: montón de pupitres amontonados en una esquina del conector oeste.
            for (int i = 0; i < 9; i++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2.0), rad = (float)(rng.NextDouble() * 0.6);
                var go = Desk(gFurn, new Vector3(-2.45f + Mathf.Cos(ang) * rad, (i / 4) * 0.6f, 28.8f + Mathf.Sin(ang) * rad), (float)(rng.NextDouble() * 360.0));
                if (i / 4 > 0) go.transform.rotation = Quaternion.Euler((float)(rng.NextDouble() * 40.0 - 20.0), (float)(rng.NextDouble() * 360.0), (float)(rng.NextDouble() * 40.0 - 20.0));
            }
            // DISTORSIÓN 3: pupitres cruzados que cortan a medias el conector este.
            Desk(gFurn, new Vector3(43.0f, 0f, 14.2f), 90f);
            Inst(K.chair, gFurn, 44.7f, 0f, 13.4f, 200f);
            // DISTORSIÓN 4: una silla sola, de frente, al fondo de cada pasillo largo (idéntica en los tres: el mismo pasillo repetido).
            foreach (float zc in new[] { 8.6f, 18.8f, 29.0f })
            {
                var go = Inst(K.chair, gFurn, 38.5f, 0f, zc, 270f);
                go.AddComponent<UnseenTurner>();
            }
            // Carritos de libros abandonados.
            Inst(K.cart, gFurn, 31.0f, 0f, 18.8f, 20f);
            Inst(K.cart, gFurn, 6.0f, 0f, 29.0f, -35f);

            // Letreros repetidos en los pasillos largos (la misma señal en los tres).
            foreach (var (z, yaw) in new[] { (ZS0 + 0.115f, 0f), (ZM0 + 0.115f, 0f), (ZN0 + 0.115f, 0f) })
            {
                var sign = Inst(K.signPlate, gProps, 35f, 2.7f, z, yaw);
                sign.GetComponentInChildren<TextMesh>().text = "PASILLO A";
            }

        }

        // ---------- Señales verdes de SALIDA (aparecen al reunir las firmas) ----------
        /// <summary>
        /// Letrero verde luminoso de salida de emergencia con una flecha. <paramref name="worldDir"/> es la dirección (horizontal) a la
        /// que apunta la flecha; con <paramref name="down"/> apunta hacia abajo (sobre la puerta). Mira hacia +Z local girado <paramref name="yaw"/>.
        /// </summary>
        static void GuideSign(Transform parent, Vector3 pos, float yaw, Vector3 worldDir, bool down = false)
        {
            var sign = new GameObject("GuideSign").transform;
            sign.SetParent(parent, false);
            sign.position = pos;
            sign.rotation = Quaternion.Euler(0f, yaw, 0f);

            KitBuilder.Part(sign, "Plate", new Vector3(1.15f, 0.32f, 0.03f), "M_ExitGreen", new Vector3(0f, -0.16f, 0f));
            KitBuilder.Text(sign, "SALIDA", 0.1f, Color.white, new Vector3(-0.22f, 0f, 0.02f));

            // Flecha: se construye apuntando a +X local y se gira al ángulo que corresponda.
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

        /// <summary>
        /// Todas las señales llevan hacia el salón de inicio (esquina suroeste): los pasillos largos hacia el oeste, los conectores hacia el
        /// sur y, junto a la puerta del salón, una flecha hacia abajo. Empiezan ocultas (las activa el <c>ObjectiveGate</c>).
        /// </summary>
        static GameObject BuildExitGuide()
        {
            var root = new GameObject("ExitGuide").transform;
            root.SetParent(gProps, false);
            Vector3 west = Vector3.left, south = Vector3.back, east = Vector3.right;
            const float y = 2.65f;
            const float off = 0.115f; // separación respecto al muro

            // Sobre la puerta del salón de inicio.
            GuideSign(root, new Vector3(3.5f, 3.3f, ZS0 + off), 0f, south, true);
            // Pasillo S (rumbo al oeste): muro norte, de cara al sur.
            GuideSign(root, new Vector3(31.5f, y, ZS1 - off), 180f, west);
            GuideSign(root, new Vector3(17.5f, y, ZS1 - off), 180f, west);
            GuideSign(root, new Vector3(1.2f, y, ZS1 - off), 180f, east);   // al llegar del conector oeste: hacia la puerta
            // Pasillo M: muro sur, de cara al norte.
            GuideSign(root, new Vector3(31.5f, y, ZM0 + off), 0f, west);
            GuideSign(root, new Vector3(10.5f, y, ZM0 + off), 0f, west);
            // Pasillo N: muro sur, de cara al norte.
            GuideSign(root, new Vector3(38.5f, y, ZN0 + off), 0f, west);
            GuideSign(root, new Vector3(24.5f, y, ZN0 + off), 0f, west);
            // Conector este: muro este, de cara al oeste, hacia el sur.
            foreach (float z in new[] { 26f, 19f, 11f }) GuideSign(root, new Vector3(XMax - off, y, z), -90f, south);
            // Conector oeste: muro oeste, de cara al este, hacia el sur.
            foreach (float z in new[] { 26f, 19f, 12f }) GuideSign(root, new Vector3(XMin + off, y, z), 90f, south);

            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // ---------- Puerta de salida (reaparece al reunir las firmas) ----------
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
            var sign = Box(door.transform, "Sign_Biblioteca", new Vector3(0.9f, 0.22f, 0.03f), "M_ExitGreen", new Vector3(ExitDoorPos.x, 2.2f, 0.115f), false);
            KitBuilder.Text(sign.transform, "BIBLIOTECA", 0.075f, Color.white, new Vector3(0f, 0.11f, 0.02f)).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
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
            EdUtil.Set(og, "objectiveId", "collect_signatures");
            EdUtil.SetObjects(og, "activate", new UnityEngine.Object[] { door, guide }); // la puerta primero: de ella sale el sonido
            EdUtil.SetObjects(og, "deactivate", new UnityEngine.Object[] { patch });
            EdUtil.Set(og, "toast", "Tienes las dos firmas. Sigue las señales verdes de SALIDA hasta tu salón.");

            var slam = new GameObject("DoorSlamOnStart");
            slam.transform.SetParent(gSys, false);
            slam.transform.position = ExitDoorPos + Vector3.up;
            slam.AddComponent<DoorSlamOnStart>();
        }

        // ---------- Firmas ----------
        static void SigPoint(string label, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("SigSpawn_" + label);
            go.transform.SetParent(gSpawn, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var sp = go.AddComponent<ItemSpawnPoint>();
            EdUtil.Set(sp, "label", label);
            SigPoints.Add((label, pos, rot, go));
        }

        /// <summary>Firma pegada a una pared: la hoja mira hacia la normal (nx, nz).</summary>
        static void WallSig(string label, float x, float y, float z, float nx, float nz)
        {
            float yaw = Mathf.Atan2(nx, nz) * Mathf.Rad2Deg;
            SigPoint(label, new Vector3(x + nx * 0.03f, y, z + nz * 0.03f), Quaternion.Euler(90f, yaw, 0f));
        }

        static void BuildSignaturePoints()
        {
            // En el piso de los pasillos.
            foreach (var p in new[] { new Vector2(30f, 8.0f), new Vector2(8f, 19.4f), new Vector2(35f, 18.2f), new Vector2(14f, 29.6f), new Vector2(38f, 28.4f), new Vector2(-1.9f, 22f), new Vector2(43.2f, 10f) })
                SigPoint("Piso del pasillo", new Vector3(p.x, 0.006f, p.y), Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f));

            // Pegadas a las paredes ciegas de los pasillos.
            WallSig("Pared del pasillo", 5.5f, 1.45f, ZS1 - 0.1f, 0f, -1f);
            WallSig("Pared del pasillo", 12.0f, 1.45f, ZS0 + 0.1f, 0f, 1f);
            WallSig("Pared del pasillo", 9.0f, 1.45f, ZM0 + 0.1f, 0f, 1f);
            WallSig("Pared del pasillo", 26.0f, 1.45f, ZM1 - 0.1f, 0f, -1f);
            WallSig("Pared del pasillo", 5.0f, 1.45f, ZN0 + 0.1f, 0f, 1f);
            WallSig("Pared del pasillo", 5.0f, 1.45f, ZN1 - 0.1f, 0f, -1f);
            // En los conectores los casilleros ocupan z = 14 (oeste) y z = 24 (este): las firmas van a otra altura del muro,
            // nunca a la misma z (antes coincidían y quedaban detrás del casillero, sin poder verse).
            WallSig("Pared del conector", XMin + 0.1f, 1.45f, 11.6f, 1f, 0f);
            WallSig("Pared del conector", XMax - 0.1f, 1.45f, 22.0f, -1f, 0f);

            // En los muros de ladrillo de algunos salones (cara hacia el oeste).
            foreach (var (row, col, z) in new[] { (0, 2, 3.5f), (3, 1, 34.1f), (2, 0, 23.9f) })
            {
                float x = col * RoomSize + RoomSize - 0.1f;
                WallSig("Pared de ladrillo", x, 1.3f, z, -1f, 0f);
            }
        }

        /// <summary>
        /// Una firma que queda detrás de un casillero, dentro de un muro o tapada por un mueble no se ve nunca y el jugador
        /// no puede terminar el nivel. Cada punto debe (1) no tener ningún collider donde va la hoja y (2) verse a ojo de jugador
        /// desde varios sitios del NavMesh. Los que fallan se descartan (no llegan a la escena) y se listan en el informe.
        /// </summary>
        static void ValidateSignatureVisibility()
        {
            const int MinViews = 4;
            var discarded = new List<string>();
            for (int i = SigPoints.Count - 1; i >= 0; i--)
            {
                var (label, pos, rot, go) = SigPoints[i];
                Vector3 n = rot * Vector3.up;
                Vector3 target = pos + n * 0.07f;   // por encima de la hoja (su collider mide 5 cm) y del collider simplificado del soporte

                // (1) La hoja (≈ 21 × 30 cm) no debe atravesar ni quedar bajo nada: se comprueba una losa fina justo encima de su soporte.
                var hits = Physics.OverlapBox(pos + n * 0.07f, new Vector3(0.12f, 0.012f, 0.16f), rot, ~0, QueryTriggerInteraction.Ignore);
                string blockedBy = null;
                foreach (var h in hits) { blockedBy = h.transform.root == h.transform ? h.name : h.transform.root.name + "/" + h.name; break; }

                // (2) Vistas libres desde puntos del NavMesh, a la altura de los ojos y de frente a la hoja.
                int views = 0, probes = 0;
                var blockers = new Dictionary<string, int>();
                if (blockedBy == null)
                    foreach (float radius in new[] { 1.0f, 1.7f, 2.5f, 3.5f })
                        for (int a = 0; a < 360; a += 30)
                        {
                            var probe = new Vector3(pos.x, 0f, pos.z) + Quaternion.Euler(0f, a, 0f) * Vector3.forward * radius;   // el NavMesh está a nivel del suelo
                            if (!NavMesh.SamplePosition(probe, out NavMeshHit nh, 0.4f, NavMesh.AllAreas)) continue;
                            var eye = nh.position + Vector3.up * 1.6f;
                            Vector3 to = eye - target;
                            float dist = to.magnitude;
                            if (Vector3.Dot(to / dist, n) < 0.25f) continue;      // la hoja no se ve de canto ni por detrás
                            probes++;
                            if (!Physics.Linecast(eye, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) || hit.distance > dist - 0.08f) views++;
                            else { string bn = hit.collider.name; blockers[bn] = blockers.TryGetValue(bn, out int c) ? c + 1 : 1; }
                        }

                if (blockedBy != null || views < MinViews)
                {
                    discarded.Add($"{label} ({pos.x:0.0}, {pos.y:0.00}, {pos.z:0.0}): " + (blockedBy != null ? "tapada por «" + blockedBy + "»" : $"solo {views} vistas libres de {probes} puntos de observación" + DescribeBlockers(blockers)));
                    if (go != null) UnityEngine.Object.DestroyImmediate(go);
                    SigPoints.RemoveAt(i);
                }
            }
            discarded.Reverse();
            foreach (var d in discarded) Report.Add("  ERROR de diseño: firma oculta, se descarta -> " + d);
            Report.Add($"Visibilidad de las firmas: {SigPoints.Count} puntos con ≥ {MinViews} vistas libres; {discarded.Count} descartados por quedar ocultos.");
            if (SigPoints.Count < 10) Report.Add("ERROR: quedan menos de 10 puntos de firma visibles; revisa el plano.");
        }

        static string DescribeBlockers(Dictionary<string, int> blockers)
        {
            if (blockers.Count == 0) return "";
            var parts = new List<string>();
            foreach (var kv in blockers) parts.Add(kv.Key + " ×" + kv.Value);
            return " (tapan: " + string.Join(", ", parts) + ")";
        }

        // ---------- Sistemas, jugador, audio y sondas ----------
        static void BuildSystems()
        {
            var sys = gSys.gameObject;
            var audio = sys.AddComponent<AudioService>();
            EdUtil.Set(audio, "library", lib);
            sys.AddComponent<MissionManager>();
            var lm = sys.AddComponent<LevelManager>();
            EdUtil.Set(lm, "level", level2);
            EdUtil.Set(lm, "completeWhenMissionEnds", false);
            var goal = sys.AddComponent<MissionItemGoal>();
            EdUtil.Set(goal, "objectiveId", "collect_signatures");
            SetStrings(goal, "itemIds", new[] { "firma_1", "firma_2" });
            sys.AddComponent<GameUI>();
            sys.AddComponent<AmbientCreaks>();
            sys.AddComponent<SignTextBinder>();

            var spawnerGo = new GameObject("SignatureSpawner");
            spawnerGo.transform.SetParent(gSys, false);
            var spawner = spawnerGo.AddComponent<SignatureSpawner>();
            EdUtil.SetObjects(spawner, "signaturePrefabs", new UnityEngine.Object[] { K.firma1, K.firma2 });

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
            Emitter("RoomTone", lib.roomTone, new Vector3(21f, 1.6f, 18.8f), 0.22f, 1f, 70f, 0f);
            int i = 0;
            foreach (var p in new[] { new Vector3(14, 3.3f, 8.6f), new Vector3(30, 3.3f, 8.6f), new Vector3(8, 3.3f, 18.8f), new Vector3(34, 3.3f, 18.8f),
                                      new Vector3(14, 3.3f, 29f), new Vector3(36, 3.3f, 29f), new Vector3(-1.6f, 3.3f, 20f), new Vector3(43.6f, 3.3f, 20f) })
                Emitter("FluorescentHum_" + i++, lib.fluorescentHum, p, 0.32f, 2f, 10f, 1f);
            i = 0;
            foreach (var p in new[] { new Vector3(21, 3.2f, 8.6f), new Vector3(21, 3.2f, 29f), new Vector3(-1.6f, 3.2f, 12f) })
                Emitter("ElectricNoise_" + i++, lib.electricNoise, p, 0.28f, 2f, 9f, 1f);

            Reverb("Reverb_PasilloS", new Vector3(21f, 1.7f, 8.6f), 18f, 28f, AudioReverbPreset.Hallway);
            Reverb("Reverb_PasilloM", new Vector3(21f, 1.7f, 18.8f), 18f, 28f, AudioReverbPreset.Hallway);
            Reverb("Reverb_PasilloN", new Vector3(21f, 1.7f, 29f), 18f, 28f, AudioReverbPreset.Hallway);
            Reverb("Reverb_Salones", new Vector3(21f, 1.7f, 18.8f), 6f, 10f, AudioReverbPreset.Room);
        }

        static void BuildProbes()
        {
            var lp = new GameObject("LightProbes");
            lp.transform.SetParent(gProbes, false);
            var group = lp.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            for (float x = -2.5f; x <= 44.5f; x += 3f)
                for (float z = 0.5f; z <= 37.5f; z += 3f)
                    foreach (float y in new[] { 0.9f, 1.9f }) pts.Add(new Vector3(x, y, z));
            group.probePositions = pts.ToArray();

            foreach (var (name, c, size) in new[] { ("ReflectionProbe_Sur", new Vector3(21f, 1.75f, 9f), new Vector3(52f, 3.5f, 20f)), ("ReflectionProbe_Norte", new Vector3(21f, 1.75f, 29f), new Vector3(52f, 3.5f, 20f)) })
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
            var bounds = new Bounds(new Vector3(21f, 1.75f, 18.8f), new Vector3(54f, 6f, 42f));
            var data = LevelNavMesh.Build(bounds);
            string path = SceneFolder + "/Level_02_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);

            var holder = new GameObject("NavMesh");
            holder.transform.SetParent(gSys, false);
            var lnm = holder.AddComponent<LevelNavMesh>();
            EdUtil.Set(lnm, "data", data);
            EdUtil.Set(lnm, "boundsCenter", new Vector3(21f, 1.75f, 18.8f));
            EdUtil.Set(lnm, "boundsSize", new Vector3(54f, 6f, 42f));

            // Un solo profesor hostil (Nivel 2 = el más suave): una ronda que recorre el anillo sur y el norte,
            // con desvíos a algunos salones, y vuelve por el conector oeste.
            var patrol = MakeRoute("Route_Unica",
                new Vector2(-1.6f, 8.6f), new Vector2(10.5f, 8.6f), new Vector2(10.5f, 13.5f), new Vector2(10.5f, 8.6f), new Vector2(21f, 8.6f),
                new Vector2(31.5f, 8.6f), new Vector2(31.5f, 3.5f), new Vector2(31.5f, 8.6f), new Vector2(43.6f, 8.6f),
                new Vector2(43.6f, 18.8f), new Vector2(21f, 18.8f), new Vector2(3.5f, 18.8f), new Vector2(3.5f, 24f), new Vector2(3.5f, 18.8f),
                new Vector2(21f, 18.8f), new Vector2(43.6f, 18.8f),
                new Vector2(43.6f, 29f), new Vector2(31.5f, 29f), new Vector2(31.5f, 24f), new Vector2(31.5f, 29f),
                new Vector2(10.5f, 29f), new Vector2(10.5f, 34f), new Vector2(10.5f, 29f), new Vector2(-1.6f, 29f), new Vector2(-1.6f, 18.8f));

            SpawnTeacher("Profesor_1", new Vector3(43.6f, 0f, 12f), patrol);

            ValidateNavMesh(data, patrol);
        }

        static void SpawnTeacher(string name, Vector3 pos, PatrolRoute route)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.teacher, gEnemies);
            go.name = name;
            go.transform.position = pos;
            var ai = go.GetComponent<TeacherAI>();
            EdUtil.Set(ai, "definition", enemy2);
            EdUtil.Set(ai, "route", route);
        }

        static bool PathOk(Vector3 a, Vector3 b)
        {
            if (!NavMesh.SamplePosition(a, out NavMeshHit ha, 1.5f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(b, out NavMeshHit hb, 1.5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        static void ValidateNavMesh(NavMeshData data, PatrolRoute patrol)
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
                foreach (var (label, pos, _, _) in SigPoints)
                    if (!PathOk(PlayerSpawn, new Vector3(pos.x, 0f, pos.z)))
                    {
                        unreachable++;
                        Report.Add($"  ERROR: la firma '{label}' ({pos.x:0.0}, {pos.z:0.0}) no es alcanzable desde el inicio.");
                    }
                Report.Add($"Puntos de firma: {SigPoints.Count}; {unreachable} inalcanzables.");
                ValidateSignatureVisibility();

                foreach (var route in new[] { patrol })
                {
                    int bad = 0;
                    for (int i = 0; i < route.Count; i++)
                        if (!PathOk(route.GetPoint(0), route.GetPoint(i))) bad++;
                    Report.Add($"Ruta {route.name}: {route.Count} puntos, {bad} fuera de la red.");
                }

                bool exitOk = PathOk(new Vector3(21f, 0f, 18.8f), ExitDoorPos + new Vector3(0f, 0f, 1.5f));
                Report.Add(exitOk ? "La puerta de salida es alcanzable desde el centro del nivel." : "ERROR: la puerta de salida no es alcanzable.");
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
                int idx = scenes.FindIndex(s => s.path.EndsWith("Level_01_Library.unity"));
                scenes.Insert(idx >= 0 ? idx + 1 : scenes.Count, new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            Report.Add("Build Settings: Nivel 2 añadido y habilitado (el resto se conserva).");
        }

        static void StartBake()
        {
            try
            {
                string path = SceneFolder + "/Level_02_LightingSettings.lighting";
                AssetDatabase.DeleteAsset(path);
#pragma warning disable CS0618 // mismos ajustes que el Nivel 1 (ProgressiveCPU funciona aunque Unity lo marque como obsoleto)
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
            foreach (var line in Report) Debug.Log("[Aula0 N2] " + line);
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Permite lanzar la construcción del Nivel 2 sin tocar el editor: crea Library/aula0_build_l2.request.</summary>
    [InitializeOnLoad]
    static class Level02AutoBuild
    {
        static double nextPoll;
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_build_l2.request");

        static Level02AutoBuild() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(RequestFile);
            Level02Builder.Build();
        }
    }
}
