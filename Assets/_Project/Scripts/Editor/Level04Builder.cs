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
    /// Construye la escena Level_04_Cafeteria (menú «Aula 0 > Construir Nivel 4 (Cafetería)»).
    ///
    /// Igual que <see cref="Level02Builder"/>, NO regenera el proyecto: reutiliza el kit de la biblioteca y el del salón (que
    /// crea el constructor del Nivel 2: ejecútalo antes) y solo escribe lo propio del Nivel 4.
    ///
    /// Cafetería «El Balcón»: una plataforma elevada de 25.8 x 22.3 m a 3.5 m del suelo, con columnas en el perímetro, techo
    /// de lámina alto, escalera de acceso al oeste y 12 mesas largas (4.95 x 1.30 m, 10 sillas cada una, algunas chuecas).
    /// El ACOMODO es el del plano del equipo:
    ///  - Oeste: barandal con el acceso (y la escalera, que baja); norte: barandal al oeste y muro de carga.
    ///  - Noreste: barra en L (caja de cobro y refrigeradores) con pasillo de servicio, y detrás la cocina (estufa, tarjas,
    ///    refrigerador); al fondo (este), la cocina industrial.
    ///  - Este: lavamanos con espejo; sureste: la plataforma tiene una muesca (barandal); sur: muro de carga.
    /// Coordenadas: x hacia el este desde el borde oeste de la plataforma, z hacia el norte desde el borde sur, piso en y = 0.
    ///
    /// Misión: recoger 3 tickets (al azar, brillan con la cámara) → pagarlos en la caja → salir por el acceso, trabado
    /// hasta pagar. Los 5 equipos ruidosos de la cocina siguen como señuelos que atraen a los profesores, pero ya no son
    /// objetivo. 1 profesor hostil + 1 inofensivo.
    /// </summary>
    public static class Level04Builder
    {
        public const string SceneFolder = EdUtil.Root + "/Scenes/Levels/Level_04_Cafeteria";
        public const string ScenePath = SceneFolder + "/Level_04_Cafeteria.unity";

        const string ClassroomKitFolder = EdUtil.Root + "/Prefabs/Environment/ClassroomKit";
        const string InteractFolder = EdUtil.Root + "/Prefabs/Interactables";
        const string LibraryKitFolder = EdUtil.Root + "/Prefabs/Environment/LibraryKit";
        const string EnemyPrefabFolder = EdUtil.Root + "/Prefabs/Enemies";
        const string L04PrefabFolder = EdUtil.Root + "/Prefabs/Level04";
        const string MatFolder = EdUtil.Root + "/Art/Materials/Environment";
        const string L04MatFolder = EdUtil.Root + "/Art/Materials/Environment/Level04";
        const string DataFolder = EdUtil.Root + "/ScriptableObjects";

        const float H = KitBuilder.WallHeight;      // techo del cuarto de la cocina industrial
        const float WallT = 0.25f;
        // Plataforma: 25.8 x 22.3 m, con la muesca sureste del plano.
        const float PW = 25.8f, PD = 22.3f;
        const float NotchX = 18.6f, NotchZ = 4.65f;
        const float Elev = 3.5f;                    // altura de la plataforma sobre el suelo
        // Nave alta: columnas de ~10 m y techo de lámina a dos aguas (cumbrera este-oeste).
        const float EaveY = 10.1f;                  // aleros (cima de las columnas)
        const float RidgeY = 16.0f;                 // cumbrera
        const float WallLowH = 4.3f;                // muros de carga hasta aquí; arriba, banda de vidrio azul translúcido
        const float TieY = 7.0f;                    // tirantes de las armaduras
        static float RoofAt(float z) => EaveY + (RidgeY - EaveY) * Mathf.Clamp(Mathf.Min(z, PD - z), 0f, PD * 0.5f) / (PD * 0.5f);
        const float AccZ0 = 10.7f, AccZ1 = 13.3f, AccZ = 12f;   // acceso oeste
        const float NorthWallX = 6.5f;              // al norte: barandal de 0 a 6.5, muro de 6.5 a 25.8
        // Barra en L y cocina
        const float BarX0 = 9.8f, BarX1 = 19.8f;    // barra de cobro (de cara al sur)
        const float BarZ0 = 16.3f, BarZ1 = 17.4f;
        const float LegX0 = 18.6f;                  // brazo de la barra (de cara al oeste), x 18.6..19.8
        const float KitchenZ0 = 11.2f;              // muro sur de la cocina (separa los lavamanos)
        // Cocina industrial del fondo (fuera de la plataforma, al este)
        const float BackX1 = 30f, BackZ0 = 13.5f;
        const float BackDoorZ = 19.0f;

        static readonly Vector3 PlayerSpawn = new Vector3(1.4f, 0f, AccZ);
        static readonly Vector3 ExitDoorPos = new Vector3(0f, 0f, AccZ);

        const StaticEditorFlags Structure = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

        class Kit
        {
            public GameObject fixtureFlicker, signPlate, lockerHide, note, player, teacher, teacherHarmless, doorFrame;
            public GameObject fixtureLit, fixtureDead, extinguisher;
            // Propios del Nivel 4
            public GameObject table, chair, drinksFridge, wallFridge, stove, sinkCounter, washbasin, register, coffee, dishwasher, display, trash, shelf;
            public GameObject ticket1, ticket2, ticket3;
        }

        // Mesas (posición local y giro). Las dos que chocaban con la barra en L
        // (fila norte, x 11.2 y 16.3) se volvieron mesas volteadas (BuildFallenTables).
        static readonly Vector3[] Tables =
        {
            new Vector3(2.4f, 18.0f, 110.3f), new Vector3(7.0f, 18.0f, 90f),
            new Vector3(3.6f, 11.35f, 76.5f), new Vector3(7.45f, 11.5f, 82.5f), new Vector3(11.95f, 11.5f, 89.9f), new Vector3(17.0f, 11.5f, 89.9f),
            new Vector3(2.74f, 4.85f, 90f), new Vector3(7.3f, 3.2f, 90f), new Vector3(11.8f, 4.9f, 90f), new Vector3(16.86f, 4.85f, 63.5f),
        };

        static Kit K;
        static System.Random rng;
        static readonly List<string> Report = new List<string>();
        static Transform gWalls, gFloors, gCeil, gFurn, gProps, gInter, gLights, gAudio, gSys, gEnemies, gProbes, gHide, gSpawn;
        static readonly List<NoisyAppliance> Appliances = new List<NoisyAppliance>();
        static readonly List<Vector3> TicketPoints = new List<Vector3>();
        static LevelDefinition level4;
        static MissionDefinition mission4;
        static EnemyDefinition enemyHostile4;
        static NoteDefinition noteA, noteB;
        static ItemDefinition[] ticketItems;
        static VolumeProfile profile, vhsProfile;
        static AudioLibrary lib;
        static Volume vhsVolume;
        static int litCount, deadCount, flickerCount, chairCount, hideCount;
        static Material mConcrete, mLamina, mFridgeLight, mBurner, mLedRed, mLedOff, mBark, mSoil, mSky, mTableTop, mTicket, mTicketBand;
        static Material mStruct, mWallGray, mBlueGlass, mChairBlue, mShopFacade, mAwning, mFridgeGlass, mLeaf;
        static Material[] mProducts;

        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_build_l4_report.txt");

        // =====================================================================================================
        // Punto de entrada
        // =====================================================================================================
        [MenuItem("Aula 0/Construir Nivel 4 (Cafetería)")]
        public static void Build()
        {
            if (Lightmapping.isRunning) Lightmapping.Cancel();
            Report.Clear();
            Appliances.Clear();
            TicketPoints.Clear();
            litCount = deadCount = flickerCount = chairCount = hideCount = 0;
            try
            {
                Report.Add("== Aula 0: construcción del Nivel 4 (Cafetería «El Balcón») ==");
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
            K.fixtureFlicker = L(LibraryKitFolder + "/Fixture_Flicker.prefab"); K.signPlate = L(LibraryKitFolder + "/Sign_Plate.prefab");
            K.doorFrame = L(LibraryKitFolder + "/DoorFrame_09.prefab");
            K.lockerHide = L(InteractFolder + "/Locker_Hide.prefab"); K.note = L(InteractFolder + "/Note_Paper.prefab");
            K.player = L(EdUtil.Root + "/Prefabs/Player/Player.prefab"); K.teacher = L(EnemyPrefabFolder + "/Teacher_Hostile.prefab");
            K.teacherHarmless = L(EnemyPrefabFolder + "/Teacher_Harmless.prefab"); // compartido (lo genera Level05Builder)
            // Kit del salón: lo crea «Construir Nivel 2». Aquí solo se carga.
            K.fixtureLit = L(ClassroomKitFolder + "/Fixture_Lit.prefab"); K.fixtureDead = L(ClassroomKitFolder + "/Fixture_Dead.prefab");
            K.extinguisher = L(ClassroomKitFolder + "/Extinguisher_Wall.prefab");

            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_PostProcess.asset");
            vhsProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EdUtil.Root + "/Settings/PostProcessing/Aula0_VHS.asset");
            lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(EdUtil.Root + "/Audio/AudioLibrary.asset");
            if (profile == null) missing.Add("Aula0_PostProcess.asset");
            if (vhsProfile == null) missing.Add("Aula0_VHS.asset");
            if (lib == null) missing.Add("AudioLibrary.asset");

            if (missing.Count > 0)
            {
                Report.Add("ERROR: faltan recursos. Ejecuta antes «Aula 0 > Construir Nivel 2 (Docencia 1)» (crea el kit del salón). Faltan:");
                foreach (var m in missing) Report.Add("  " + m);
                return false;
            }
            return true;
        }

        // =====================================================================================================
        // Materiales y prefabs propios del Nivel 4
        // =====================================================================================================
        static Material LitMat(string name, Color color, float smoothness, float metallic = 0f)
        {
            string path = L04MatFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material emisivo. BakedEmissive: con None, la validación de URP apaga _EMISSION.</summary>
        static Material EmissiveMat(string name, Color baseColor, Color emission)
        {
            var m = LitMat(name, baseColor, 0.2f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material transparente (URP Lit, superficie «Transparent», mezcla alfa).</summary>
        static Material TransparentMat(string name, Color color, float smoothness)
        {
            var m = LitMat(name, color, smoothness);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildMaterials()
        {
            EdUtil.EnsureFolder(L04MatFolder);
            // Paleta: todo gris (piso, estructura metálica, mesas gris claro), sillas azules, paneles de vidrio azul
            // translúcido, local de cobro café rojizo con toldo azul.
            mConcrete = LitMat("M_L04_Concrete", new Color(0.6f, 0.6f, 0.58f), 0.15f);
            mLamina = LitMat("M_L04_Lamina", new Color(0.55f, 0.56f, 0.58f), 0.4f, 0.5f);
            mTableTop = LitMat("M_L04_TableTop", new Color(0.71f, 0.71f, 0.71f), 0.3f);
            mStruct = LitMat("M_L04_Structure", new Color(0.62f, 0.63f, 0.64f), 0.35f, 0.3f);
            mWallGray = LitMat("M_L04_WallGray", new Color(0.66f, 0.66f, 0.65f), 0.12f);
            // Azul claro: un azul oscuro se ve negro con la luz tenue del juego.
            mChairBlue = LitMat("M_L04_ChairBlue", new Color(0.2f, 0.3f, 0.78f), 0.45f);
            mShopFacade = LitMat("M_L04_ShopFacade", new Color(0.45f, 0.23f, 0.19f), 0.2f);
            mAwning = LitMat("M_L04_Awning", new Color(0.14f, 0.22f, 0.52f), 0.25f);
            mBlueGlass = TransparentMat("M_L04_BlueGlass", new Color(0.56f, 0.7f, 0.92f, 0.62f), 0.85f);
            mBlueGlass.EnableKeyword("_EMISSION");
            mBlueGlass.SetColor("_EmissionColor", new Color(0.06f, 0.1f, 0.2f));
            mBlueGlass.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            // Vidrio verdoso, casi transparente y poco reflejante para que se vean las bebidas.
            mFridgeGlass = TransparentMat("M_L04_FridgeGlass", new Color(0.11f, 0.26f, 0.24f, 0.14f), 0.3f);
            mFridgeGlass.SetFloat("_EnvironmentReflections", 0f);
            mFridgeGlass.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mLeaf = EmissiveMat("M_L04_Leaf", new Color(0.1f, 0.16f, 0.09f), new Color(0.03f, 0.06f, 0.035f));
            var prodCols = new[] { new Color(0.75f, 0.12f, 0.1f), new Color(0.95f, 0.55f, 0.1f), new Color(0.95f, 0.85f, 0.2f), new Color(0.2f, 0.6f, 0.25f), new Color(0.15f, 0.35f, 0.8f), new Color(0.9f, 0.9f, 0.88f) };
            mProducts = new Material[prodCols.Length];
            for (int i = 0; i < prodCols.Length; i++) mProducts[i] = LitMat("M_L04_Product" + i, prodCols[i], 0.5f);
            mFridgeLight = EmissiveMat("M_L04_FridgeLight", new Color(0.7f, 0.85f, 0.9f), new Color(0.55f, 0.75f, 0.85f) * 1.4f);
            mBurner = EmissiveMat("M_L04_Burner", new Color(0.4f, 0.15f, 0.05f), new Color(1f, 0.35f, 0.08f) * 2.2f);
            mLedRed = EmissiveMat("M_L04_LedRed", new Color(0.5f, 0.05f, 0.05f), new Color(1f, 0.1f, 0.05f) * 2f);
            mLedOff = LitMat("M_L04_LedOff", new Color(0.08f, 0.08f, 0.08f), 0.3f);
            // Ticket: material OPACO propio. M_PaperSheet es un decal con recorte por alfa (casi todo el quad queda transparente).
            mTicket = LitMat("M_L04_Ticket", new Color(0.96f, 0.93f, 0.82f), 0.25f);
            mTicketBand = LitMat("M_L04_TicketBand", new Color(0.80f, 0.08f, 0.08f), 0.25f);
            mBark = EmissiveMat("M_L04_Bark", new Color(0.13f, 0.1f, 0.08f), new Color(0.04f, 0.035f, 0.03f));
            mSoil = LitMat("M_L04_ForestFloor", new Color(0.06f, 0.08f, 0.05f), 0.05f);
            mSky = EmissiveMat("M_L04_NightSky", new Color(0.02f, 0.03f, 0.06f), new Color(0.12f, 0.2f, 0.4f) * 1.6f);
            AssetDatabase.SaveAssets();
            Report.Add("Materiales del Nivel 4 listos (concreto, lámina, refrigeradores, quemadores, bosque).");
        }

        static GameObject SavePrefab(GameObject root, string folder)
        {
            EdUtil.EnsureFolder(folder);
            string path = folder + "/" + root.name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Caja con un material del proyecto (por nombre) o propio (objeto).</summary>
        static GameObject P(Transform parent, string name, Vector3 size, object mat, Vector3 localPos, bool collider = false)
        {
            var go = KitBuilder.Part(parent, name, size, mat as string ?? "M_WallWhite", localPos, collider);
            if (mat is Material m) go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static void AddBoxCollider(GameObject go, Vector3 size, Vector3 center)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            bc.center = center;
        }

        /// <summary>Piezas del nivel (todas miran hacia +z local; base en y = 0).</summary>
        static void BuildLevelPrefabs()
        {
            EdUtil.EnsureFolder(L04PrefabFolder);

            // Mesa del comedor: 4.95 x 0.85 x 1.30; eje largo en x local.
            var t = new GameObject("L04_DiningTable");
            P(t.transform, "Top", new Vector3(4.95f, 0.05f, 1.3f), mTableTop, new Vector3(0f, 0.8f, 0f));
            P(t.transform, "Apron", new Vector3(4.7f, 0.1f, 1.1f), mTableTop, new Vector3(0f, 0.7f, 0f));
            foreach (var sx in new[] { -2.25f, 2.25f }) foreach (var sz in new[] { -0.48f, 0.48f })
                P(t.transform, "Leg", new Vector3(0.12f, 0.72f, 0.12f), mTableTop, new Vector3(sx, 0f, sz));
            AddBoxCollider(t, new Vector3(4.95f, 0.85f, 1.3f), new Vector3(0f, 0.425f, 0f));
            K.table = SavePrefab(t, L04PrefabFolder);

            // Silla de plástico: 0.67 x 1.0 x 0.6. Mira hacia +z.
            var c = new GameObject("L04_ChairPlastic");
            // Silla «monobloc» azul con descansabrazos.
            P(c.transform, "Seat", new Vector3(0.5f, 0.05f, 0.46f), mChairBlue, new Vector3(0f, 0.42f, 0.03f));
            var back = P(c.transform, "Back", new Vector3(0.5f, 0.5f, 0.05f), mChairBlue, new Vector3(0f, 0.45f, -0.22f));
            back.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            foreach (var sx in new[] { -0.26f, 0.26f })
            {
                P(c.transform, "Arm", new Vector3(0.05f, 0.04f, 0.42f), mChairBlue, new Vector3(sx, 0.64f, 0f));
                P(c.transform, "ArmSide", new Vector3(0.04f, 0.2f, 0.34f), mChairBlue, new Vector3(sx, 0.45f, 0.02f));
            }
            foreach (var sx in new[] { -0.22f, 0.22f }) foreach (var sz in new[] { -0.2f, 0.22f })
            {
                var leg = P(c.transform, "Leg", new Vector3(0.06f, 0.43f, 0.06f), mChairBlue, new Vector3(sx, 0f, sz));
                leg.transform.localRotation = Quaternion.Euler(sz > 0f ? 6f : -6f, 0f, sx > 0f ? -5f : 5f);
            }
            AddBoxCollider(c, new Vector3(0.5f, 0.95f, 0.5f), new Vector3(0f, 0.475f, 0f));
            K.chair = SavePrefab(c, L04PrefabFolder);

            // Refrigerador de bebidas: 0.94 x 2.30 x 1.05, puerta de vidrio iluminada.
            var f = new GameObject("L04_DrinksFridge");
            // Cuerpo con hueco al frente: la luz interior, las bebidas y el vidrio quedan a la vista.
            P(f.transform, "Body", new Vector3(0.94f, 2.3f, 0.8f), "M_WallWhite", new Vector3(0f, 0f, -0.12f));
            foreach (var sx in new[] { -0.44f, 0.44f }) P(f.transform, "Marco", new Vector3(0.06f, 2.3f, 0.24f), "M_WallWhite", new Vector3(sx, 0f, 0.38f));
            P(f.transform, "Zoclo", new Vector3(0.94f, 0.4f, 0.24f), "M_WallWhite", new Vector3(0f, 0f, 0.38f));
            P(f.transform, "Remate", new Vector3(0.94f, 0.35f, 0.24f), "M_WallWhite", new Vector3(0f, 1.95f, 0.38f));
            P(f.transform, "LitFront", new Vector3(0.82f, 1.55f, 0.02f), mFridgeLight, new Vector3(0f, 0.4f, 0.3f));
            int prod = 0;
            for (float y = 0.47f; y < 1.9f; y += 0.36f)
            {
                P(f.transform, "Shelf", new Vector3(0.76f, 0.02f, 0.12f), "M_MetalCream", new Vector3(0f, y, 0.42f));
                for (float x = -0.32f; x <= 0.33f; x += 0.08f)
                    P(f.transform, "Bebida", new Vector3(0.06f, 0.2f, 0.06f), mProducts[(prod++ * 7 + (int)(y * 10f)) % mProducts.Length], new Vector3(x, y + 0.02f, 0.44f));
            }
            P(f.transform, "Glass", new Vector3(0.8f, 1.52f, 0.015f), mFridgeGlass, new Vector3(0f, 0.44f, 0.5f));
            P(f.transform, "Sign", new Vector3(0.9f, 0.28f, 0.03f), "M_SignRed", new Vector3(0f, 1.98f, 0.49f));
            AddBoxCollider(f, new Vector3(0.94f, 2.3f, 1.05f), new Vector3(0f, 1.15f, 0f));
            K.drinksFridge = SavePrefab(f, L04PrefabFolder);

            // Refrigerador de pared de dos puertas: 1.53 x 2.44 x 1.03.
            var wf = new GameObject("L04_WallFridge");
            P(wf.transform, "Body", new Vector3(1.53f, 2.44f, 0.8f), "M_StainlessSteel", new Vector3(0f, 0f, -0.12f));
            foreach (var sx in new[] { -0.735f, 0f, 0.735f }) P(wf.transform, "Marco", new Vector3(0.06f, 2.44f, 0.24f), "M_StainlessSteel", new Vector3(sx, 0f, 0.38f));
            P(wf.transform, "Zoclo", new Vector3(1.53f, 0.38f, 0.24f), "M_StainlessSteel", new Vector3(0f, 0f, 0.38f));
            P(wf.transform, "Remate", new Vector3(1.53f, 0.34f, 0.24f), "M_StainlessSteel", new Vector3(0f, 2.1f, 0.38f));
            foreach (var sx in new[] { -0.37f, 0.37f })
            {
                P(wf.transform, "LitDoor", new Vector3(0.68f, 1.72f, 0.02f), mFridgeLight, new Vector3(sx, 0.38f, 0.3f));
                int pr = 0;
                for (float y = 0.5f; y < 2.0f; y += 0.4f)
                    for (float x = -0.28f; x <= 0.29f; x += 0.09f)
                        P(wf.transform, "Producto", new Vector3(0.07f, 0.22f, 0.07f), mProducts[(pr++ * 5 + (int)(y * 10f) + (sx > 0 ? 2 : 0)) % mProducts.Length], new Vector3(sx + x, y, 0.43f));
                P(wf.transform, "Glass", new Vector3(0.7f, 1.72f, 0.015f), mFridgeGlass, new Vector3(sx, 0.39f, 0.5f));
            }
            AddBoxCollider(wf, new Vector3(1.53f, 2.44f, 1.03f), new Vector3(0f, 1.22f, 0f));
            K.wallFridge = SavePrefab(wf, L04PrefabFolder);

            // Estufa industrial de 4 quemadores con campana.
            var s = new GameObject("L04_Stove");
            P(s.transform, "Body", new Vector3(1.8f, 0.88f, 0.85f), "M_StainlessSteel", Vector3.zero);
            P(s.transform, "Top", new Vector3(1.8f, 0.04f, 0.85f), "M_Dark", new Vector3(0f, 0.88f, 0f));
            foreach (var sx in new[] { -0.45f, 0.45f }) foreach (var sz in new[] { -0.2f, 0.2f })
                P(s.transform, "LitBurner", new Vector3(0.28f, 0.02f, 0.28f), mBurner, new Vector3(sx, 0.92f, sz));
            P(s.transform, "Hood", new Vector3(1.9f, 0.45f, 0.95f), "M_StainlessSteel", new Vector3(0f, 1.95f, -0.05f));
            P(s.transform, "Duct", new Vector3(0.4f, 0.9f, 0.4f), "M_StainlessSteel", new Vector3(0f, 2.4f, -0.2f));
            AddBoxCollider(s, new Vector3(1.8f, 0.92f, 0.85f), new Vector3(0f, 0.46f, 0f));
            K.stove = SavePrefab(s, L04PrefabFolder);

            // Tarja (fregadero de acero) sobre mueble.
            var sk = new GameObject("L04_SinkCounter");
            P(sk.transform, "Cabinet", new Vector3(1.6f, 0.88f, 0.65f), "M_StainlessSteel", Vector3.zero);
            foreach (var sx in new[] { -0.38f, 0.38f }) P(sk.transform, "Basin", new Vector3(0.6f, 0.03f, 0.45f), "M_Dark", new Vector3(sx, 0.885f, 0f));
            P(sk.transform, "Faucet", new Vector3(0.05f, 0.35f, 0.05f), "M_MetalCream", new Vector3(0f, 0.88f, -0.25f));
            AddBoxCollider(sk, new Vector3(1.6f, 0.9f, 0.65f), new Vector3(0f, 0.45f, 0f));
            K.sinkCounter = SavePrefab(sk, L04PrefabFolder);

            // Lavamanos con espejo (para el muro: el espejo queda en la cara trasera).
            var wb = new GameObject("L04_Washbasin");
            P(wb.transform, "Counter", new Vector3(0.7f, 0.82f, 0.5f), "M_Porcelain", Vector3.zero);
            P(wb.transform, "Basin", new Vector3(0.45f, 0.03f, 0.32f), "M_Dark", new Vector3(0f, 0.825f, 0.02f));
            P(wb.transform, "Faucet", new Vector3(0.04f, 0.22f, 0.04f), "M_MetalCream", new Vector3(0f, 0.82f, -0.18f));
            P(wb.transform, "Mirror", new Vector3(0.65f, 0.85f, 0.02f), "M_Mirror", new Vector3(0f, 1.15f, -0.24f));
            AddBoxCollider(wb, new Vector3(0.7f, 0.85f, 0.5f), new Vector3(0f, 0.425f, 0f));
            K.washbasin = SavePrefab(wb, L04PrefabFolder);

            // Caja registradora.
            var reg = new GameObject("L04_CashRegister");
            P(reg.transform, "Base", new Vector3(0.45f, 0.14f, 0.4f), "M_Dark", Vector3.zero);
            P(reg.transform, "Screen", new Vector3(0.3f, 0.2f, 0.03f), "M_ScreenOn", new Vector3(0f, 0.18f, -0.1f));
            K.register = SavePrefab(reg, L04PrefabFolder);

            // Cafetera grande: 1.04 x 0.82 x 0.69, con piloto rojo.
            var cm = new GameObject("L04_CoffeeMachine");
            P(cm.transform, "Body", new Vector3(1.04f, 0.82f, 0.62f), "M_MachineMetal", Vector3.zero);
            P(cm.transform, "Tray", new Vector3(0.8f, 0.04f, 0.2f), "M_Dark", new Vector3(0f, 0.1f, 0.35f));
            foreach (var sx in new[] { -0.25f, 0.25f }) P(cm.transform, "LitLed", new Vector3(0.08f, 0.05f, 0.02f), mLedRed, new Vector3(sx, 0.62f, 0.32f));
            AddBoxCollider(cm, new Vector3(1.04f, 0.82f, 0.69f), new Vector3(0f, 0.41f, 0f));
            K.coffee = SavePrefab(cm, L04PrefabFolder);

            // Lavavajillas industrial (cocina del fondo).
            var dw = new GameObject("L04_Dishwasher");
            P(dw.transform, "Body", new Vector3(1.2f, 1.5f, 0.8f), "M_StainlessSteel", Vector3.zero);
            P(dw.transform, "Hood", new Vector3(1.25f, 0.5f, 0.85f), "M_StainlessSteel", new Vector3(0f, 1.5f, 0f));
            P(dw.transform, "LitLed", new Vector3(0.12f, 0.06f, 0.02f), mLedRed, new Vector3(0.4f, 1.3f, 0.41f));
            AddBoxCollider(dw, new Vector3(1.2f, 2.0f, 0.85f), new Vector3(0f, 1.0f, 0f));
            K.dishwasher = SavePrefab(dw, L04PrefabFolder);

            // Vitrina de vidrio para la barra: 2.4 x 0.55 x 0.55.
            var dp = new GameObject("L04_FoodDisplay");
            P(dp.transform, "Base", new Vector3(2.4f, 0.06f, 0.55f), "M_StainlessSteel", Vector3.zero);
            P(dp.transform, "Glass", new Vector3(2.36f, 0.48f, 0.5f), "M_GlassClear", new Vector3(0f, 0.06f, 0f));
            P(dp.transform, "Lid", new Vector3(2.4f, 0.03f, 0.55f), "M_StainlessSteel", new Vector3(0f, 0.54f, 0f));
            for (int i = 0; i < 8; i++)
                P(dp.transform, "Comida", new Vector3(0.22f, 0.1f, 0.3f), mProducts[(i * 3 + 1) % mProducts.Length], new Vector3(-1.0f + i * 0.28f, 0.07f, 0f));
            K.display = SavePrefab(dp, L04PrefabFolder);

            // Bote de basura.
            var tr = new GameObject("L04_TrashBin");
            P(tr.transform, "Body", new Vector3(0.6f, 0.92f, 0.6f), "M_TrashGrey", Vector3.zero);
            P(tr.transform, "Lid", new Vector3(0.64f, 0.05f, 0.64f), "M_Dark", new Vector3(0f, 0.92f, 0f));
            AddBoxCollider(tr, new Vector3(0.64f, 0.97f, 0.64f), new Vector3(0f, 0.485f, 0f));
            K.trash = SavePrefab(tr, L04PrefabFolder);

            // Anaquel con cajas (cocina del fondo).
            var sh = new GameObject("L04_Shelf");
            foreach (var y in new[] { 0.1f, 0.8f, 1.5f }) P(sh.transform, "Board", new Vector3(1.8f, 0.04f, 0.5f), "M_LockerGray", new Vector3(0f, y, 0f));
            foreach (var sx in new[] { -0.88f, 0.88f }) P(sh.transform, "Post", new Vector3(0.04f, 2.0f, 0.5f), "M_LockerGray", new Vector3(sx, 0f, 0f));
            for (int i = 0; i < 5; i++) P(sh.transform, "Box", new Vector3(0.32f, 0.3f, 0.38f), "M_PaperSheet", new Vector3(-0.7f + i * 0.35f, 0.14f + (i % 2) * 0.7f, 0f));
            AddBoxCollider(sh, new Vector3(1.8f, 2.0f, 0.5f), new Vector3(0f, 1f, 0f));
            K.shelf = SavePrefab(sh, L04PrefabFolder);

            Report.Add("Prefabs del Nivel 4: mesa, silla, refrigeradores, estufa, tarja, lavamanos, caja, cafetera, lavavajillas, vitrina, bote y anaquel.");
        }

        static GameObject TicketPrefab(int n)
        {
            var root = new GameObject("Item_Ticket" + n);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Sheet";
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            // Antes 9 x 16 cm, blanco sobre mesas gris claro: no se distinguía. Ahora 14 x 30 cm (como media hoja) con una
            // franja roja en un extremo, que contrasta con las mesas, la barra y el piso.
            quad.transform.localPosition = new Vector3(0f, 0.003f, 0f);
            quad.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(0.14f, 0.30f, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mTicket;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var band = GameObject.CreatePrimitive(PrimitiveType.Quad);
            band.name = "Franja";
            UnityEngine.Object.DestroyImmediate(band.GetComponent<Collider>());
            band.transform.SetParent(root.transform, false);
            band.transform.localPosition = new Vector3(0f, 0.0045f, 0.115f);
            band.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            band.transform.localScale = new Vector3(0.14f, 0.07f, 1f);
            var bmr = band.GetComponent<MeshRenderer>();
            bmr.sharedMaterial = mTicketBand;
            bmr.shadowCastingMode = ShadowCastingMode.Off;
            AddBoxCollider(root, new Vector3(0.22f, 0.06f, 0.34f), new Vector3(0f, 0.03f, 0f));
            var pick = root.AddComponent<PickupItem>();
            EdUtil.Set(pick, "item", ticketItems[n - 1]);
            EdUtil.Set(pick, "prompt", "Recoger ticket");
            var reveal = root.AddComponent<CameraRevealable>();
            EdUtil.Set(reveal, "auraMaterial", MaterialFactory.Get("M_CameraAura"));
            EdUtil.Set(reveal, "auraSize", 0.7f);
            return SavePrefab(root, L04PrefabFolder);
        }

        // =====================================================================================================
        // Datos: tickets, notas, misión y enemigo
        // =====================================================================================================
        static void BuildData()
        {
            EdUtil.EnsureFolder(DataFolder + "/Items"); EdUtil.EnsureFolder(DataFolder + "/Notes");
            EdUtil.EnsureFolder(DataFolder + "/Missions"); EdUtil.EnsureFolder(DataFolder + "/Enemies");

            ticketItems = new ItemDefinition[3];
            string[] food = { "torta de jamón", "café americano", "chilaquiles" };
            for (int i = 0; i < 3; i++)
            {
                var it = EdUtil.LoadOrCreate<ItemDefinition>(DataFolder + $"/Items/Item_Ticket{i + 1}.asset");
                it.id = "ticket_" + (i + 1); it.displayName = $"Ticket #{i + 1}"; it.persists = false;
                it.description = $"Un ticket de tu cuenta pendiente en la cafetería: «{food[i]}». La hora impresa es 25:0{i}.";
                EditorUtility.SetDirty(it);
                ticketItems[i] = it;
            }
            AssetDatabase.SaveAssets();
            K.ticket1 = TicketPrefab(1); K.ticket2 = TicketPrefab(2); K.ticket3 = TicketPrefab(3);

            noteA = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Cafeteria_A.asset");
            noteA.id = "cafeteria_a"; noteA.title = "Cuentas pendientes (pegado en la caja)"; noteA.optional = true;
            noteA.body = "ALUMNOS CON ADEUDO:\n— torta de jamón\n— café americano\n— chilaquiles\n\nSin pagar no se sella la hoja de no adeudo.\n\nLa cocina hace ruido: apágala si puedes antes de cobrar.";
            noteB = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Cafeteria_B.asset");
            noteB.id = "cafeteria_b"; noteB.title = "Reporte de la cocina"; noteB.optional = true;
            noteB.body = "El lavavajillas del fondo arranca solo a las 25:00.\n\nUno de los profesores viene todos los días por café y no hace nada. Los otros sí.";
            EditorUtility.SetDirty(noteA); EditorUtility.SetDirty(noteB);

            string hostilePath = DataFolder + "/Enemies/Enemy_ProfesorHostil_Nivel4.asset";
            enemyHostile4 = EdUtil.LoadOrCreate<EnemyDefinition>(hostilePath);
            // Plan de balanceo §3.4 (Nivel 4, Medio): campo de 90°, ve 12 m, nota al jugador en 1 s, corre a 3.2 m/s,
            // investiga el origen de un ruido 3.5 s y tarda 3.5 s en perderlo. El resto de campos se conserva. Los equipos
            // de la cocina siguen sirviendo de señuelo (NotifyLoudNoise), aunque ya no son objetivo de la misión.
            enemyHostile4.patrolSpeed = 1.45f; enemyHostile4.investigateSpeed = 2.0f; enemyHostile4.chaseSpeed = 3.2f;
            enemyHostile4.viewDistance = 12f; enemyHostile4.fieldOfView = 90f; enemyHostile4.awarenessPerSecond = 1.00f;
            enemyHostile4.investigateLookSeconds = 3.5f; enemyHostile4.searchSeconds = 10f; enemyHostile4.loseSightSeconds = 3.5f;
            EditorUtility.SetDirty(enemyHostile4);

            mission4 = EdUtil.LoadOrCreate<MissionDefinition>(DataFolder + "/Missions/Mission_Level04.asset");
            mission4.id = "m04_cafeteria";
            mission4.title = "Paga tu cuenta en la cafetería.";
            mission4.summary = "Tu hoja de no adeudo necesita el sello de la cafetería y tienes 3 consumos sin pagar. Junta tus tickets, págalos en la caja y sal por el acceso. Los equipos de la cocina hacen ruido que atrae a los profesores: apágalos si quieres ir más seguro.";
            mission4.objectives = new[]
            {
                new ObjectiveDefinition { id = "pay_bill", description = "Paga tu cuenta: junta 3 TICKETS y págalos en la CAJA.",
                    hint = "Torta, café y chilaquiles: están sobre las mesas, las barras y la cocina. La cámara los hace brillar.", targetLabel = "" },
                new ObjectiveDefinition { id = "return_library", description = "Sal por el acceso de la escalera.",
                    hint = "El acceso está al oeste, por donde entraste. Con el sello de la cafetería ya no está trabado.", targetLabel = "" },
            };
            EditorUtility.SetDirty(mission4);

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(EdUtil.Root + "/Resources/LevelCatalog.asset");
            if (catalog == null) throw new Exception("No existe Resources/LevelCatalog.asset.");
            level4 = catalog.Get(4);
            if (level4 == null) throw new Exception("El catálogo no tiene el Nivel 4.");
            level4.sceneName = "Level_04_Cafeteria";
            level4.displayName = "Cafetería";
            level4.mission = mission4;
            level4.teacherCount = 2;
            level4.returnsToHub = true;
            level4.isHub = false;
            level4.briefingIntro = "Tu hoja de no adeudo necesita el sello de la cafetería: junta tus 3 tickets y págalos en la caja. El ruido de los equipos atrae al profesor.";
            level4.completionMessage = "Cuenta pagada: tu hoja de no adeudo ya tiene el sello de la cafetería. La biblioteca te espera; cualquier puerta te lleva al siguiente edificio.";
            EditorUtility.SetDirty(level4);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Report.Add("Datos: Nivel 4 (misión de 2 objetivos: pay_bill → return_library; 3 tickets, 2 notas, 1 hostil + 1 inofensivo, 5 equipos como señuelos).");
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

        /// <summary>Caja estructural (estática, aporta GI). mat: nombre de material del proyecto o Material propio.</summary>
        static GameObject Box(Transform parent, string name, Vector3 size, object mat, Vector3 pos, bool collider = true, float yaw = 0f, Vector2? uv = null)
        {
            var go = KitBuilder.Part(parent, name, size, mat as string ?? "M_WallWhite", Vector3.zero, collider, uv);
            if (mat is Material m) go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            GameObjectUtility.SetStaticEditorFlags(go, Structure);
            return go;
        }

        static void BuildScene()
        {
            rng = new System.Random(4404);
            EdUtil.EnsureFolder(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            gWalls = Group("Environment_Walls"); gFloors = Group("Environment_Floors"); gCeil = Group("Environment_Roof");
            gFurn = Group("Furniture"); gProps = Group("Props_Narrative"); gInter = Group("Interactables");
            gLights = Group("Lighting"); gAudio = Group("Audio"); gSys = Group("_Systems"); gEnemies = Group("Enemies");
            gProbes = Group("Probes"); gHide = Group("HideSpots"); gSpawn = Group("TicketSpawnPoints");

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.11f, 0.115f, 0.11f);   // nave abierta: un poco más de luz ambiente
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.028f;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.045f);
            RenderSettings.reflectionIntensity = 0.7f;

            BuildPlatform();
            BuildWallsAndColumns();
            BuildRailingsAndStairs();
            BuildRoofAndLights();
            BuildBarAndKitchen();
            BuildBackKitchen();
            BuildWashbasins();
            BuildDining();
            BuildFallenTables();
            BuildProps();
            BuildForest();
            BuildExitDoor();
            BuildSystems();
            BuildPlayer();
            BuildAudio();
            BuildProbes();
            BuildNavMeshAndTeachers();

            Report.Add($"Mesas: {Tables.Length} en pie + 2 volteadas = 12; sillas: {chairCount}; escondites: {hideCount}.");
            Report.Add($"Equipos ruidosos (señuelos, no objetivo): {Appliances.Count}. Puntos para tickets: {TicketPoints.Count}.");
            Report.Add($"Luminarias: {litCount} encendidas, {deadCount} apagadas, {flickerCount} parpadeantes.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Report.Add("Escena guardada: " + ScenePath);
        }

        // ---------- Plataforma ----------
        static void BuildPlatform()
        {
            // Losas de la plataforma (de y = -3.5 a 0): la parte norte completa y la sur hasta la muesca.
            var n = Box(gFloors, "Plataforma_Norte", new Vector3(PW, Elev, PD - NotchZ), mConcrete, new Vector3(PW * 0.5f, -Elev, (NotchZ + PD) * 0.5f), true, 0f, new Vector2(6f, 4f));
            var s = Box(gFloors, "Plataforma_Sur", new Vector3(NotchX, Elev, NotchZ), mConcrete, new Vector3(NotchX * 0.5f, -Elev, NotchZ * 0.5f), true, 0f, new Vector2(4f, 1f));
            var b = Box(gFloors, "Piso_CocinaFondo", new Vector3(BackX1 - PW, Elev, PD - BackZ0), "M_FloorTileBeige", new Vector3((PW + BackX1) * 0.5f, -Elev, (BackZ0 + PD) * 0.5f), true, 0f, new Vector2(3f, 7f));
            foreach (var go in new[] { n, s, b }) go.AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Tile;
            // Las diagonales punteadas del plano (proyección del techo) como juntas del concreto.
            float diag = Mathf.Sqrt(PW * PW + PD * PD);
            float ang = Mathf.Atan2(PD, PW) * Mathf.Rad2Deg;
            foreach (var yaw in new[] { -ang, ang })
            {
                var j = KitBuilder.Part(gFloors, "Junta", new Vector3(diag * 0.92f, 0.005f, 0.04f), "M_Dark", Vector3.zero);
                j.transform.position = new Vector3(PW * 0.5f, 0.002f, PD * 0.5f);
                j.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        // ---------- Muros y columnas ----------
        /// <summary>Muro recto (alineado a x o a z) de a a b, de altura h, con vanos (centro a lo largo del muro, ancho, dintel).</summary>
        static void Wall(string name, float x0, float z0, float x1, float z1, float h, params (float at, float w, float head)[] gaps)
        {
            bool alongX = Mathf.Abs(z1 - z0) < 0.01f;
            float len = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
            float sx = alongX ? Mathf.Min(x0, x1) : x0, sz = alongX ? z0 : Mathf.Min(z0, z1);
            Vector3 At(float along, float y) => alongX ? new Vector3(sx + along, y, sz) : new Vector3(sx, y, sz + along);
            float yaw = alongX ? 0f : 90f;
            var list = new List<(float at, float w, float head)>(gaps);
            list.Sort((a, b) => a.at.CompareTo(b.at));
            float cur = 0f;
            foreach (var g in list)
            {
                float g0 = g.at - g.w * 0.5f, g1 = g.at + g.w * 0.5f;
                if (g0 > cur + 0.01f) Box(gWalls, name, new Vector3(g0 - cur, h, WallT), mWallGray, At((cur + g0) * 0.5f, 0f), true, yaw, new Vector2((g0 - cur) / 2f, h / 2f));
                Box(gWalls, name + "_Dintel", new Vector3(g.w, h - g.head, WallT), mWallGray, At(g.at, g.head), true, yaw);
                cur = g1;
            }
            if (cur < len - 0.01f) Box(gWalls, name, new Vector3(len - cur, h, WallT), mWallGray, At((cur + len) * 0.5f, 0f), true, yaw, new Vector2((len - cur) / 2f, h / 2f));
        }

        static void Column(float x, float z, float h)
        {
            Box(gWalls, "Columna", new Vector3(0.87f, h, 0.73f), mStruct, new Vector3(x, 0f, z), true);
        }

        /// <summary>Panel de vidrio azul translúcido de WallLowH a los aleros, con travesaños de la estructura.</summary>
        static void GlassBand(float x0, float z0, float x1, float z1)
        {
            bool alongX = Mathf.Abs(z1 - z0) < 0.01f;
            float len = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
            var c = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
            float yaw = alongX ? 0f : 90f;
            var glass = Box(gWalls, "Banda_Vidrio_Azul", new Vector3(len, EaveY - WallLowH - 0.3f, 0.05f), mBlueGlass, c + Vector3.up * (WallLowH + 0.15f), false, yaw);
            GameObjectUtility.SetStaticEditorFlags(glass, StaticEditorFlags.BatchingStatic);   // transparente: no aporta GI
            Box(gWalls, "Travesano_Bajo", new Vector3(len, 0.3f, 0.35f), mStruct, c + Vector3.up * WallLowH, false, yaw);
            Box(gWalls, "Travesano_Alto", new Vector3(len, 0.5f, 0.4f), mStruct, c + Vector3.up * (EaveY - 0.5f), false, yaw);
            int posts = Mathf.Max(1, Mathf.RoundToInt(len / 4.1f));
            for (int i = 1; i < posts; i++)
            {
                float t = i / (float)posts;
                var p = new Vector3(Mathf.Lerp(x0, x1, t), WallLowH, Mathf.Lerp(z0, z1, t));
                Box(gWalls, "Montante", new Vector3(0.12f, EaveY - WallLowH, 0.12f), mStruct, p, false);
            }
        }

        static void BuildWallsAndColumns()
        {
            // Muros de carga (hasta el techo de lámina).
            Wall("Muro_Sur", 0f, 0f, NotchX, 0f, WallLowH);
            Wall("Muro_Muesca", NotchX, 0f, NotchX, NotchZ, WallLowH);
            Wall("Muro_Norte", NorthWallX, PD, PW, PD, WallLowH);
            Wall("Muro_Este", PW, NotchZ, PW, PD, WallLowH, (BackDoorZ - NotchZ, 1.2f, 2.6f));     // puerta a la cocina del fondo
            Wall("Muro_Cocina_Sur", LegX0, KitchenZ0, PW, KitchenZ0, WallLowH);                    // separa los lavamanos
            // Banda alta de vidrio azul translúcido sobre los muros de carga y el barandal sureste.
            foreach (var (x0, z0, x1, z1) in new[] { (0f, 0f, NotchX, 0f), (NotchX, 0f, NotchX, NotchZ), (NotchX, NotchZ, PW, NotchZ), (PW, NotchZ, PW, PD), (NorthWallX, PD, PW, PD) })
                GlassBand(x0, z0, x1, z1);
            // Cuarto de la cocina industrial del fondo (techo bajo).
            Wall("Fondo_Norte", PW, PD, BackX1, PD, H);
            Wall("Fondo_Este", BackX1, BackZ0, BackX1, PD, H);
            Wall("Fondo_Sur", PW, BackZ0, BackX1, BackZ0, H);
            Box(gCeil, "Fondo_Techo", new Vector3(BackX1 - PW, 0.1f, PD - BackZ0), "M_Ceiling", new Vector3((PW + BackX1) * 0.5f, H, (BackZ0 + PD) * 0.5f), false, 0f, new Vector2(2f, 4f));

            // Columnas del perímetro (las del plano).
            foreach (var p in new[] {
                new Vector2(0f, 0f), new Vector2(9.3f, 0f), new Vector2(NotchX, 0f), new Vector2(NotchX, NotchZ), new Vector2(PW, NotchZ),
                new Vector2(PW, PD), new Vector2(NorthWallX, PD), new Vector2(0f, PD), new Vector2(0f, AccZ0 - 0.25f), new Vector2(0f, AccZ1 + 0.25f),
                new Vector2(0f, 5.2f), new Vector2(0f, 17.8f), new Vector2(16f, PD) })
                Column(p.x, p.y, EaveY);
        }

        // ---------- Barandales y escalera de acceso ----------
        /// <summary>Barandal abierto de a a b (sobre el piso): postes y pasamanos rojos y un collider invisible de su altura.</summary>
        static void Railing(string name, Vector3 a, Vector3 b, float height)
        {
            if (b.x < a.x || (Mathf.Approximately(b.x, a.x) && b.z < a.z)) { var t = a; a = b; b = t; }
            var dir = b - a;
            float len = dir.magnitude;
            var rot = Quaternion.FromToRotation(Vector3.right, dir / len);
            var up = rot * Vector3.up;
            var mid = (a + b) * 0.5f;
            var block = KitBuilder.Part(gWalls, name + "_Collider", new Vector3(len, height, 0.1f), "M_WallWhite", Vector3.zero, true);
            block.transform.rotation = rot;
            block.transform.position = mid;
            block.GetComponent<MeshRenderer>().enabled = false;
            foreach (float hh in new[] { height, height * 0.5f })
            {
                var rail = KitBuilder.Part(gProps, name + "_Pasamanos", new Vector3(len, 0.06f, 0.08f), "M_WallWhite", Vector3.zero);
                rail.GetComponent<MeshRenderer>().sharedMaterial = mStruct;
                rail.transform.rotation = rot;
                rail.transform.position = mid + up * hh;
            }
            int posts = Mathf.Max(2, Mathf.CeilToInt(len / 1.2f) + 1);
            for (int i = 0; i < posts; i++)
            {
                var post = KitBuilder.Part(gProps, name + "_Poste", new Vector3(0.07f, height, 0.07f), "M_WallWhite", Vector3.zero);
                post.GetComponent<MeshRenderer>().sharedMaterial = mStruct;
                post.transform.position = Vector3.Lerp(a, b, i / (float)(posts - 1));
            }
        }

        static void BuildRailingsAndStairs()
        {
            const float rh = 1.0f;
            Railing("Barandal_Oeste_Sur", new Vector3(0.05f, 0f, 0.3f), new Vector3(0.05f, 0f, AccZ0 - 0.55f), rh);
            Railing("Barandal_Oeste_Norte", new Vector3(0.05f, 0f, AccZ1 + 0.55f), new Vector3(0.05f, 0f, PD - 0.3f), rh);
            Railing("Barandal_Norte", new Vector3(0.3f, 0f, PD - 0.05f), new Vector3(NorthWallX - 0.3f, 0f, PD - 0.05f), rh);
            Railing("Barandal_Sureste", new Vector3(NotchX + 0.3f, 0f, NotchZ + 0.05f), new Vector3(PW - 0.3f, 0f, NotchZ + 0.05f), rh);

            // Escalera de acceso (exterior, decorativa: la puerta del acceso la cierra): baja 3.5 m hacia el oeste.
            const float run = 7f, w = 2.6f;
            float len = Mathf.Sqrt(run * run + Elev * Elev);
            float ang = Mathf.Atan2(Elev, run) * Mathf.Rad2Deg;
            var ramp = KitBuilder.Part(gFloors, "Escalera_Acceso", new Vector3(len, 0.2f, w), "M_StairTreadGrey", Vector3.zero, true, new Vector2(len / 1.2f, w / 1.2f));
            ramp.transform.rotation = Quaternion.Euler(0f, 0f, ang);   // sube hacia +x
            var nrm = new Vector3(-Mathf.Sin(ang * Mathf.Deg2Rad), Mathf.Cos(ang * Mathf.Deg2Rad), 0f);
            ramp.transform.position = new Vector3(-run * 0.5f, -Elev * 0.5f, AccZ) - nrm * 0.2f;
            GameObjectUtility.SetStaticEditorFlags(ramp, Structure);
            for (float t = 0.3f; t < len - 0.2f; t += 0.3f)
                KitBuilder.Part(ramp.transform, "Peldano", new Vector3(0.07f, 0.012f, w), "M_Dark", new Vector3(-len * 0.5f + t, 0.2f, 0f));
            // Pretiles macizos de concreto a los lados, en lugar de barandal.
            foreach (float dz in new[] { -w * 0.5f - 0.15f, w * 0.5f + 0.15f })
            {
                var par = KitBuilder.Part(gWalls, "Pretil_Escalera", new Vector3(len + 0.6f, 1.2f + 0.4f, 0.3f), "M_WallWhite", Vector3.zero, true);
                par.GetComponent<MeshRenderer>().sharedMaterial = mWallGray;
                par.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                par.transform.position = new Vector3(-run * 0.5f, -Elev * 0.5f, AccZ + dz) - nrm * 0.4f;
                GameObjectUtility.SetStaticEditorFlags(par, Structure);
            }
            Report.Add($"Escalera de acceso: {len:0.0} m, {ang:0.0}° (exterior, decorativa).");
        }

        // ---------- Techo de lámina y luminarias ----------
        static void Fixture(float x, float z, float litChance, bool forceLit = false)
        {
            // Lámparas colgadas del techo de lámina: el panel queda a ~3.6 m y un cable sube hasta la lámina.
            bool underKiosk = (x > BarX0 - 0.8f && z > BarZ0 - 0.8f) || (x > LegX0 - 0.8f && z > KitchenZ0);
            float y = underKiosk ? -0.3f : 0.15f;   // bajo la losa del local (3.3 m) o colgada de la nave
            if (!forceLit && rng.NextDouble() < 0.08)
            {
                Inst(K.fixtureFlicker, gLights, x, y, z, 0f);
                flickerCount++;
            }
            else
            {
                bool lit = forceLit || rng.NextDouble() < litChance;
                Inst(lit ? K.fixtureLit : K.fixtureDead, gCeil, x, y, z, 0f);
                if (lit) litCount++; else deadCount++;
            }
            if (underKiosk) return;
            float top = z > 0f && z < PD ? Mathf.Min(RoofAt(z), TieY) : TieY;   // cuelga del tirante o de la lámina
            KitBuilder.Part(gCeil, "Cable", new Vector3(0.02f, top - (H + y), 0.02f), "M_Dark", new Vector3(x, H + y, z));
        }

        /// <summary>Pieza inclinada en el plano y-z (faldones y pares de las armaduras), de (z0, y0) a (z1, y1), centrada en x.</summary>
        static GameObject Slope(Transform parent, string name, float x, float w, float thick, float z0, float y0, float z1, float y1, Material mat, bool gi)
        {
            float run = z1 - z0, rise = y1 - y0, len = Mathf.Sqrt(run * run + rise * rise);
            var rot = Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0f, 0f);
            var go = KitBuilder.Part(parent, name, new Vector3(w, thick, len), "M_WallWhite", Vector3.zero);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.transform.rotation = rot;
            go.transform.position = new Vector3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f) - rot * new Vector3(0f, thick * 0.5f, 0f);
            GameObjectUtility.SetStaticEditorFlags(go, gi ? Structure : StaticEditorFlags.BatchingStatic);
            return go;
        }

        /// <summary>
        /// Techo de lámina a dos aguas: aleros a 10 m, cumbrera a 16 m (eje este-oeste), armaduras en
        /// cada línea de columnas (tirante, pares y pendolón) y gabletes macizos en los extremos este y oeste. El alero
        /// también cubre la muesca (la «proyección» del plano).
        /// </summary>
        static void BuildGableRoof()
        {
            float half = PD * 0.5f, over = 1.2f, rise = RidgeY - EaveY;
            float yOver = EaveY - rise * over / half;
            Slope(gCeil, "Faldon_Sur", PW * 0.5f, PW + 2f, 0.12f, -over, yOver, half, RidgeY, mLamina, true);
            Slope(gCeil, "Faldon_Norte", PW * 0.5f, PW + 2f, 0.12f, PD + over, yOver, half, RidgeY, mLamina, true);
            Box(gCeil, "Cumbrera", new Vector3(PW + 2f, 0.25f, 0.5f), mStruct, new Vector3(PW * 0.5f, RidgeY - 0.1f, half), false);
            // Vigas de alero (sobre las columnas) y armaduras.
            Box(gCeil, "Viga_Alero_Sur", new Vector3(PW + 0.6f, 0.6f, 0.4f), mStruct, new Vector3(PW * 0.5f, EaveY - 0.6f, 0f), false);
            Box(gCeil, "Viga_Alero_Norte", new Vector3(PW + 0.6f, 0.6f, 0.4f), mStruct, new Vector3(PW * 0.5f, EaveY - 0.6f, PD), false);
            foreach (var x in new[] { 0.2f, 8.6f, 17.2f, PW - 0.2f })
            {
                Box(gCeil, "Tirante", new Vector3(0.45f, 1.0f, PD), mStruct, new Vector3(x, TieY, half), false);
                Slope(gCeil, "Par_Sur", x, 0.35f, 0.45f, 0f, EaveY - 0.5f, half, RidgeY - 0.3f, mStruct, false);
                Slope(gCeil, "Par_Norte", x, 0.35f, 0.45f, PD, EaveY - 0.5f, half, RidgeY - 0.3f, mStruct, false);
                Box(gCeil, "Pendolon", new Vector3(0.3f, RidgeY - TieY - 1.3f, 0.3f), mStruct, new Vector3(x, TieY + 1f, half), false);
                // Diagonales de la armadura.
                foreach (var zf in new[] { 0.25f, 0.75f })
                {
                    var bottom = new Vector3(x, TieY + 1f, PD * zf);
                    var topZ = PD * (zf < 0.5f ? 0.37f : 0.63f);
                    Slope(gCeil, "Diagonal", x, 0.2f, 0.2f, bottom.z, bottom.y, topZ, RoofAt(topZ) - 0.5f, mStruct, false);
                }
            }
            // Gabletes macizos (triángulos) en los extremos.
            var gable = GableMesh();
            foreach (var x in new[] { 0f, PW })
            {
                var g = new GameObject("Gablete");
                g.transform.SetParent(gWalls, false);
                g.transform.position = new Vector3(x, EaveY, 0f);
                g.transform.localScale = new Vector3(0.3f, rise, PD);
                g.AddComponent<MeshFilter>().sharedMesh = gable;
                var mr = g.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mWallGray;
                mr.receiveGI = ReceiveGI.LightProbes;
                GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            }
        }

        /// <summary>Prisma triangular unitario (x -0.5..0.5, y 0..1, z 0..1, vértice en z 0.5): gablete. Caras por ambos lados.</summary>
        static Mesh GableMesh()
        {
            string folder = EdUtil.Root + "/Art/Models/Level04";
            string path = folder + "/L04_Gable.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            EdUtil.EnsureFolder(folder);
            var v = new List<Vector3>();
            var t = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(i); t.Add(i + 1); t.Add(i + 2);
                i = v.Count; v.Add(a); v.Add(c); v.Add(b); t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }
            foreach (var x in new[] { -0.5f, 0.5f }) Tri(new Vector3(x, 0f, 0f), new Vector3(x, 1f, 0.5f), new Vector3(x, 0f, 1f));
            var m = new Mesh { name = "L04_Gable" };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void BuildRoofAndLights()
        {
            BuildGableRoof();

            foreach (var x in new[] { 2.6f, 7.2f, 11.8f, 16.4f, 21.6f, 24.4f })
                foreach (var z in new[] { 2.4f, 7.4f, 12.2f, 16.0f, 20.0f })
                {
                    if (x > NotchX && z < NotchZ) continue;                                  // muesca: sin techo encima
                    bool kitchen = x > BarX1 && z > KitchenZ0;
                    bool washbasins = x > NotchX && z < KitchenZ0;                          // lavamanos: siempre con luz
                    Fixture(x, z, kitchen || washbasins ? 1f : 0.72f, kitchen || washbasins);
                }
            // Cocina del fondo: plafón normal en el techo bajo.
            Inst(K.fixtureLit, gCeil, 27.9f, 0f, 17.8f, 90f); litCount++;
        }

        // ---------- Barra en L, refrigeradores y cocina ----------
        /// <summary>Mueble de barra con cubierta (alto 0.95 m).</summary>
        static GameObject Counter(string name, float x0, float z0, float x1, float z1, Material facade = null)
        {
            var g = new GameObject(name).transform;
            g.SetParent(gFurn, false);
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, w = x1 - x0, d = z1 - z0;
            Box(g, name + "_Mueble", new Vector3(w - 0.06f, 0.9f, d - 0.06f), (object)facade ?? "M_StainlessSteel", new Vector3(cx, 0f, cz), true);
            Box(g, name + "_Cubierta", new Vector3(w, 0.05f, d), "M_CounterTop", new Vector3(cx, 0.9f, cz), false);
            return g.gameObject;
        }

        /// <summary>
        /// Convierte una instancia en equipo ruidoso (señuelo, no objetivo): collider y zumbido propio. NO brilla con la
        /// cámara: ese brillo es solo de los objetivos (tickets); en la cocina parecía una pista falsa. El ruido es raro y de
        /// corto alcance (radio de 5 a 8 m, uno cada 30-60 s por equipo): si fuera constante y de ~20 m, cubriría todo el comedor y
        /// mandaría al hostil a investigar la cocina una y otra vez, sin dejarlo salir.
        /// </summary>
        static NoisyAppliance MakeAppliance(GameObject go, string prompt, float noiseRadius, AudioClip hum, float humVolume)
        {
            if (go.GetComponent<Collider>() == null) AddBoxCollider(go, new Vector3(1f, 1.2f, 1f), new Vector3(0f, 0.6f, 0f));
            var na = go.AddComponent<NoisyAppliance>();
            EdUtil.Set(na, "prompt", prompt);
            EdUtil.Set(na, "singleUse", true);
            EdUtil.Set(na, "noiseRadius", noiseRadius);
            EdUtil.Set(na, "noiseInterval", new Vector2(30f, 60f));
            var lit = new List<UnityEngine.Object>();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("Lit")) lit.Add(r);
            EdUtil.SetObjects(na, "litParts", lit.ToArray());
            EdUtil.Set(na, "offMaterial", mLedOff);
            if (hum != null)
            {
                var loop = new GameObject("Zumbido");
                loop.transform.SetParent(go.transform, false);
                loop.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                loop.AddComponent<AmbientEmitter>().Configure(hum, humVolume, 1f, 9f, 1f);
                EdUtil.Set(na, "loop", loop);
            }
            Appliances.Add(na);
            return na;
        }

        static void TicketPoint(string label, Vector3 pos, float yaw = 0f)
        {
            var go = new GameObject("TicketSpawn_" + label);
            go.transform.SetParent(gSpawn, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            EdUtil.Set(go.AddComponent<ItemSpawnPoint>(), "label", label);
            TicketPoints.Add(pos);
        }

        /// <summary>
        /// Techo bajo del local (barra, pasillo de servicio y cocina) con toldo azul al frente, como un kiosco.
        /// Se apoya en postes delgados en las esquinas del frente.
        /// </summary>
        static void BuildKioskRoof()
        {
            const float y = 3.3f;
            var g = new GameObject("Local_Cobro").transform;
            g.SetParent(gWalls, false);
            // Losa sobre la barra de cobro y el pasillo de servicio, y sobre el brazo y la cocina.
            Box(g, "Losa_Barra", new Vector3(BarX1 - BarX0 + 0.8f, 0.2f, PD - BarZ0 + 0.8f), mShopFacade, new Vector3((BarX0 + BarX1) * 0.5f - 0.4f, y, (BarZ0 + PD) * 0.5f - 0.4f), false);
            Box(g, "Losa_Cocina", new Vector3(PW - LegX0 + 0.8f, 0.2f, PD - KitchenZ0), mShopFacade, new Vector3((LegX0 + PW) * 0.5f - 0.4f, y, (KitchenZ0 + PD) * 0.5f), false);
            // Toldo azul inclinado al frente de la barra (sur) y del brazo (oeste).
            var front = Slope(g, "Toldo_Frente", (BarX0 + BarX1) * 0.5f - 0.4f, BarX1 - BarX0 + 0.8f, 0.06f, BarZ0 - 1.5f, y - 0.45f, BarZ0 - 0.4f, y + 0.05f, mAwning, false);
            var side = KitBuilder.Part(g, "Toldo_Brazo", new Vector3(1.1f, 0.06f, BarZ0 - KitchenZ0), "M_WallWhite", Vector3.zero);
            side.GetComponent<MeshRenderer>().sharedMaterial = mAwning;
            side.transform.rotation = Quaternion.Euler(0f, 0f, -24f);
            side.transform.position = new Vector3(LegX0 - 0.95f, y - 0.2f, (KitchenZ0 + BarZ0) * 0.5f);
            Box(g, "Faldon_Toldo", new Vector3(BarX1 - BarX0 + 0.8f, 0.3f, 0.04f), mAwning, new Vector3((BarX0 + BarX1) * 0.5f - 0.4f, y - 0.75f, BarZ0 - 1.5f), false);
            foreach (var p in new[] { new Vector2(BarX0 - 0.8f, BarZ0 - 0.4f), new Vector2(LegX0 - 0.15f, BarZ0 - 0.4f), new Vector2(LegX0 - 0.15f, KitchenZ0 + 0.2f) })
                Box(g, "Poste_Local", new Vector3(0.12f, y, 0.12f), mStruct, new Vector3(p.x, 0f, p.y), true);
            _ = front;
        }

        static void BuildBarAndKitchen()
        {
            // Barra de cobro (de cara al sur) y brazo (de cara al oeste): la «L» del plano.
            // Barra en L con aspecto de local de cobro: frente café rojizo y toldo azul.
            var barra = Counter("Barra_Cobro", BarX0, BarZ0, BarX1, BarZ1, mShopFacade);
            // Escondite agachado detrás de la barra de cobro (del lado del pasillo de servicio).
            MakeHideSpot(barra, new Vector3(14.2f, 0f, BarZ1 + 0.45f), 180f, new Vector3(14.2f, 0f, BarZ1 + 1.4f), 0.6f, "Agacharse detrás de la barra", 70f);
            hideCount++;
            Counter("Barra_Brazo", LegX0, KitchenZ0 + 0.13f, BarX1, BarZ0, mShopFacade);
            BuildKioskRoof();
            var reg = Inst(K.register, gInter, 11.6f, 0.95f, (BarZ0 + BarZ1) * 0.5f, 180f);
            reg.name = "Caja_Registradora";
            AddBoxCollider(reg, new Vector3(0.5f, 0.4f, 0.45f), new Vector3(0f, 0.2f, 0f));
            var cash = reg.AddComponent<CashRegister>();
            EdUtil.Set(cash, "prompt", "Pagar los tickets");
            EdUtil.Set(cash, "singleUse", true);
            SetStrings(cash, "requiredItemIds", new[] { "ticket_1", "ticket_2", "ticket_3" });
            EdUtil.Set(cash, "progressObjectiveId", "pay_bill");
            EdUtil.Set(cash, "completesObjectiveId", "pay_bill");
            Inst(K.display, gFurn, 15.6f, 0.95f, (BarZ0 + BarZ1) * 0.5f, 180f);
            var caja = Box(gProps, "Letrero_Caja", new Vector3(1.0f, 0.3f, 0.04f), "M_SignRed", new Vector3(11.6f, 2.6f, BarZ0 + 0.1f), false);
            // KitBuilder.Text deja el texto mirando a +z (lo gira 180°); con rotación cero mira a -z y se lee desde el comedor (sur).
            KitBuilder.Text(caja.transform, "CAJA", 0.12f, Color.white, new Vector3(0f, 0.15f, -0.03f)).transform.localRotation = Quaternion.identity;
            KitBuilder.Part(gProps, "Cable", new Vector3(0.02f, 0.4f, 0.02f), "M_Dark", new Vector3(11.6f, 2.9f, BarZ0 + 0.1f));   // cuelga del toldo
            TicketPoint("BarraCobro", new Vector3(13.4f, 0.955f, (BarZ0 + BarZ1) * 0.5f), 20f);
            TicketPoint("BarraBrazo", new Vector3((LegX0 + BarX1) * 0.5f, 0.955f, 13.2f), 80f);

            // Refrigeradores contra el muro norte, tras la barra (de cara al sur): 6 de bebidas y 2 de pared.
            float zf = PD - WallT * 0.5f - 0.55f;
            int i = 0;
            foreach (var x in new[] { 10.4f, 11.4f, 12.4f, 13.4f, 14.4f, 15.4f })
            {
                var fr = Inst(K.drinksFridge, gFurn, x, 0f, zf, 180f);
                fr.name = "Refrigerador_Bebidas_" + (++i);
                if (i == 4) MakeAppliance(fr, "Apagar refrigerador", 6f, lib.fanHum, 0.35f);
            }
            Inst(K.wallFridge, gFurn, 16.85f, 0f, zf, 180f);
            Inst(K.wallFridge, gFurn, 18.45f, 0f, zf, 180f);
            // Estación de café (el cuadro pequeño del plano junto al muro norte).
            Counter("Mueble_Cafe", 19.5f, 19.4f, 21.6f, 20.9f);
            var cafe = Inst(K.coffee, gFurn, 20.55f, 0.95f, 20.15f, 180f);
            cafe.name = "Cafetera";
            MakeAppliance(cafe, "Apagar cafetera", 5f, lib.electricNoise, 0.3f);

            // Cocina (detrás del brazo de la barra): estufa y tarja contra el muro este, fregadero doble junto al brazo,
            // refrigerador y mesa de trabajo contra el muro sur de la cocina.
            float xe = PW - WallT * 0.5f;
            var stove = Inst(K.stove, gFurn, xe - 0.45f, 0f, 16.9f, 270f);   // libre el vano de la puerta del fondo (z 18.4-19.6)
            stove.name = "Estufa";
            MakeAppliance(stove, "Apagar estufa", 8f, lib.fanHum, 0.45f);
            Inst(K.sinkCounter, gFurn, xe - 0.35f, 0f, 14.3f, 270f).name = "Tarja_Este";
            Inst(K.sinkCounter, gFurn, BarX1 + 0.35f, 0f, 16.0f, 90f).name = "Fregadero_Doble";
            var kf = Inst(K.wallFridge, gFurn, 24.2f, 0f, KitchenZ0 + WallT * 0.5f + 0.53f, 0f);
            kf.name = "Refrigerador_Cocina";
            MakeAppliance(kf, "Apagar refrigerador", 6f, lib.fanHum, 0.35f);
            Counter("Mesa_Trabajo", 20.6f, KitchenZ0 + 0.15f, 23.2f, KitchenZ0 + 0.85f);
            Counter("Mueble_Cocina_Oeste", BarX1, 12.9f, BarX1 + 0.7f, 14.5f);
            // Alacena de la cocina (escondite), junto al muro sur de la cocina.
            Locker(BarX1 + 0.35f, KitchenZ0 + WallT * 0.5f + 0.9f, 90f);
            TicketPoint("MesaTrabajo", new Vector3(21.6f, 0.955f, KitchenZ0 + 0.5f), 140f);
            TicketPoint("MuebleCafe", new Vector3(21.2f, 0.955f, 19.7f), 60f);

            // Letrero de la cafetería sobre los refrigeradores.
            var sign = Box(gProps, "Letrero_Cafeteria", new Vector3(5.6f, 0.6f, 0.05f), "M_UtezNavy", new Vector3(14.6f, 2.75f, PD - WallT * 0.5f - 0.04f), false);
            KitBuilder.Text(sign.transform, "CAFETERÍA EL BALCÓN", 0.16f, Color.white, new Vector3(0f, 0.3f, -0.035f)).transform.localRotation = Quaternion.identity;
            PlaceNote(noteA, new Vector3(12.4f, 0f, (BarZ0 + BarZ1) * 0.5f), 10f, 0.955f);
        }

        // ---------- Cocina industrial del fondo ----------
        static void BuildBackKitchen()
        {
            var dw = Inst(K.dishwasher, gFurn, 28.6f, 0f, PD - WallT * 0.5f - 0.43f, 180f);
            dw.name = "Lavavajillas_Industrial";
            MakeAppliance(dw, "Apagar lavavajillas", 6f, lib.electricNoise, 0.45f);
            Inst(K.shelf, gFurn, BackX1 - WallT * 0.5f - 0.27f, 0f, 16.0f, 270f);
            Inst(K.shelf, gFurn, 27.2f, 0f, BackZ0 + WallT * 0.5f + 0.27f, 0f);
            Locker(BackX1 - WallT * 0.5f - 0.43f, 19.6f, 270f);
            Locker(26.2f, BackZ0 + WallT * 0.5f + 0.43f, 0f);
            TicketPoint("Anaquel", new Vector3(27.2f, 0.84f, BackZ0 + WallT * 0.5f + 0.27f), 0f);
            PlaceNote(noteB, new Vector3(BackX1 - WallT * 0.5f - 0.27f, 0f, 16.4f), 270f, 0.84f);  // sobre el anaquel del muro este
        }

        // ---------- Lavamanos y espejos ----------
        static void BuildWashbasins()
        {
            float xe = PW - WallT * 0.5f - 0.25f;
            foreach (var z in new[] { 7.2f, 9.3f })
                Inst(K.washbasin, gFurn, xe, 0f, z, 270f).name = "Lavamanos";
            TicketPoint("Lavamanos", new Vector3(xe, 0.85f, 8.25f), 90f);
        }

        // ---------- Comedor: las 12 mesas ----------
        static bool OnPlatform(Vector3 p, float margin)
        {
            if (p.x < margin || p.x > PW - margin || p.z < margin || p.z > PD - margin) return false;
            if (p.x > NotchX - margin && p.z < NotchZ + margin) return false;
            if (p.x > BarX0 - margin && p.z > BarZ0 - margin) return false;            // barra, pasillo de servicio, refrigeradores
            if (p.x > LegX0 - margin && p.z > KitchenZ0 - margin) return false;         // brazo y cocina
            return true;
        }

        static void BuildDining()
        {
            int idx = 0;
            foreach (var t in Tables)
            {
                idx++;
                var pos = new Vector3(t.x, 0f, t.y);
                float yaw = t.z;
                var table = Inst(K.table, gFurn, pos.x, 0f, pos.z, yaw);
                table.name = "Mesa_" + idx;
                var rot = Quaternion.Euler(0f, yaw, 0f);
                // 10 sillas: 4 por lado y una en cada cabecera, mirando a la mesa, con un poco de desorden.
                var seats = new List<(Vector3 local, float yawLocal)>();
                foreach (var a in new[] { -1.8f, -0.6f, 0.6f, 1.8f }) { seats.Add((new Vector3(a, 0f, 0.95f), 180f)); seats.Add((new Vector3(a, 0f, -0.95f), 0f)); }
                seats.Add((new Vector3(2.8f, 0f, 0f), -90f)); seats.Add((new Vector3(-2.8f, 0f, 0f), 90f));
                foreach (var (local, yl) in seats)
                {
                    var jitter = new Vector3((float)(rng.NextDouble() - 0.5) * 0.2f, 0f, (float)(rng.NextDouble() - 0.5) * 0.2f);
                    var wp = pos + rot * (local + jitter);
                    if (!OnPlatform(wp, 0.4f)) continue;
                    var ch = Inst(K.chair, gFurn, wp.x, 0f, wp.z, yaw + yl + (float)(rng.NextDouble() * 30.0 - 15.0));
                    if (rng.NextDouble() < 0.06)
                    {
                        // Alguna silla tirada.
                        ch.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 90f);
                        ch.transform.position += Vector3.up * 0.25f;
                    }
                    chairCount++;
                }
                // Un ticket puede aparecer sobre cualquier mesa.
                TicketPoint("Mesa_" + idx, pos + rot * new Vector3((float)(rng.NextDouble() - 0.5) * 3f, 0.855f, 0f), yaw + (float)(rng.NextDouble() * 60.0));
                // Bajo cualquier mesa se puede esconder uno (el comedor es abierto: hacen falta muchos escondites).
                {
                    var exit = pos + rot * new Vector3(0f, 0f, 1.65f);
                    MakeHideSpot(table, pos, yaw + 90f, exit, 0.5f, "Esconderse bajo la mesa", 70f);
                    hideCount++;
                }
            }
        }

        /// <summary>Las dos mesas que no caben junto a la barra en L: tiradas, como parte del desorden.</summary>
        static void BuildFallenTables()
        {
            var a = Inst(K.table, gFurn, 14.6f, 0.65f, 0.75f, 0f);
            a.name = "Mesa_Volteada_Sur";
            a.transform.rotation = Quaternion.Euler(90f, 0f, 0f);            // de canto contra el muro sur
            var b = Inst(K.table, gFurn, 21.9f, 0f, 5.75f, 4f);
            b.name = "Mesa_Volteada_Sureste";
            b.transform.rotation = Quaternion.Euler(0f, 4f, 180f);
            b.transform.position = new Vector3(21.9f, 0.85f, 5.75f);         // patas arriba junto al barandal
            foreach (var go in new[] { a, b }) foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        static void BuildProps()
        {
            var bin = Inst(K.trash, gFurn, 8.2f, 0f, 21.1f, 0f);
            bin.name = "Bote_Basura";
            TicketPoint("BoteBasura", new Vector3(8.2f, 0.975f, 21.1f), 30f);
            Inst(K.trash, gFurn, 0.8f, 0f, 1.0f, 0f);
            Inst(K.extinguisher, gProps, NorthWallX + 1.2f, 0f, PD - WallT * 0.5f - 0.02f, 180f);
        }

        // ---------- Utilidades de mobiliario ----------
        static void PlaceNote(NoteDefinition note, Vector3 pos, float yaw, float height)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.note, gInter);
            go.name = "Note_" + note.id;
            go.transform.position = new Vector3(pos.x, height, pos.z);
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

        static void Locker(float x, float z, float yaw)
        {
            var go = Inst(K.lockerHide, gHide, x, 0f, z, yaw);
            go.name = $"Locker_Hide_{x:0}_{z:0}";
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            MakeHideSpot(go, new Vector3(x, 0f, z), yaw, new Vector3(x, 0f, z) + fwd * 0.95f, 1.55f, "Esconderse", 55f);
            hideCount++;
        }

        // ---------- Bosque y cielo alrededor (patrón del Nivel 3) ----------
        static void BuildForest()
        {
            var g = new GameObject("Exterior_Bosque").transform;
            g.SetParent(gProps, false);
            var r = new System.Random(4411);
            Unstatic(Box(g, "Terreno", new Vector3(110f, 0.1f, 110f), mSoil, new Vector3(PW * 0.5f, -Elev - 0.1f, PD * 0.5f), false));

            int trees = 0;
            for (int i = 0; i < 1500 && trees < 110; i++)
            {
                float x = -40f + (float)r.NextDouble() * (PW + 80f);
                float z = -40f + (float)r.NextDouble() * (PD + 80f);
                // Alrededor de la plataforma, a 8-35 m del borde, y sin tapar la escalera de acceso.
                float dx = Mathf.Max(0f, Mathf.Max(-x, x - BackX1)), dz = Mathf.Max(0f, Mathf.Max(-z, z - PD));
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < 8f || d > 35f) continue;
                if (x < 0f && Mathf.Abs(z - AccZ) < 6f && x > -16f) continue;
                // Árbol frondoso: tronco alto y copa de varias esferas.
                float h = 8f + (float)r.NextDouble() * 6f;
                var t = new GameObject("Arbol").transform;
                t.SetParent(g, false);
                t.position = new Vector3(x, -Elev, z);
                Unstatic(BoxM(t, "Tronco", new Vector3(0.45f, h * 0.6f, 0.45f), mBark, new Vector3(x, -Elev, z)));
                int blobs = 3 + r.Next(3);
                for (int k = 0; k < blobs; k++)
                {
                    float rad = h * (0.22f + (float)r.NextDouble() * 0.12f);
                    var off = new Vector3((float)(r.NextDouble() - 0.5) * h * 0.4f, h * (0.62f + (float)r.NextDouble() * 0.22f), (float)(r.NextDouble() - 0.5) * h * 0.4f);
                    var c = KitBuilder.Prim(t, "Copa", PrimitiveType.Sphere, new Vector3(rad * 2f, rad * 1.6f, rad * 2f), "M_WallWhite", off);
                    var mr = c.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = mLeaf;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    Unstatic(c);
                }
                trees++;
            }
            // Telones de cielo nocturno en los cuatro lados y una luna.
            float cx = PW * 0.5f, cz = PD * 0.5f, far = 45f;
            Unstatic(BoxM(g, "Cielo_N", new Vector3(140f, 50f, 0.1f), mSky, new Vector3(cx, -10f, cz + far)));
            Unstatic(BoxM(g, "Cielo_S", new Vector3(140f, 50f, 0.1f), mSky, new Vector3(cx, -10f, cz - far)));
            var e = BoxM(g, "Cielo_E", new Vector3(140f, 50f, 0.1f), mSky, new Vector3(cx + far, -10f, cz)); e.transform.rotation = Quaternion.Euler(0f, 90f, 0f); Unstatic(e);
            var w = BoxM(g, "Cielo_O", new Vector3(140f, 50f, 0.1f), mSky, new Vector3(cx - far, -10f, cz)); w.transform.rotation = Quaternion.Euler(0f, 90f, 0f); Unstatic(w);
            var moon = AssetDatabase.LoadAssetAtPath<Material>(MatFolder + "/M_Moon.mat");
            if (moon != null) Unstatic(BoxM(g, "Luna", new Vector3(2f, 2f, 0.05f), moon, new Vector3(cx - 10f, 14f, cz + far - 0.3f)));
            Report.Add($"Bosque: {trees} árboles frondosos alrededor de la plataforma y cielo nocturno en los cuatro lados.");
        }

        static GameObject BoxM(Transform parent, string name, Vector3 size, Material mat, Vector3 pos)
        {
            var go = KitBuilder.Part(parent, name, size, "M_WallWhite", Vector3.zero, false);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.transform.position = pos;
            return go;
        }

        /// <summary>Exterior decorativo: sin GI ni ocultación (no entra al lightmap), pero sí batching.</summary>
        static void Unstatic(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        // ---------- Puerta del acceso (salida, trabada hasta pagar la cuenta) ----------
        static void BuildExitDoor()
        {
            var group = new GameObject("ExitToLibrary").transform;
            group.SetParent(gInter, false);
            var door = new GameObject("ExitDoor");
            door.transform.SetParent(group, false);
            door.transform.position = ExitDoorPos;
            Inst(K.doorFrame, door.transform, ExitDoorPos.x, 0f, ExitDoorPos.z, 90f);
            var leaf = KitBuilder.Part(door.transform, "Leaf", new Vector3(0.9f, 2.05f, 0.04f), "M_DoorWood", Vector3.zero, true);
            leaf.transform.position = ExitDoorPos;
            leaf.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var exit = leaf.AddComponent<LevelExitDoor>();
            EdUtil.Set(exit, "prompt", "Volver a la biblioteca");
            EdUtil.Set(exit, "completesObjectiveId", "return_library");
            EdUtil.Set(exit, "requiredObjectiveId", "pay_bill");
            EdUtil.Set(exit, "lockedPrompt", "Acceso (trabado)");
            EdUtil.Set(exit, "lockedToast", "No abre. Primero paga tu cuenta en la caja.");
            // Rejas a los lados de la puerta para cerrar el ancho del acceso.
            foreach (var (z0, z1) in new[] { (AccZ0 - 0.25f, AccZ - 0.5f), (AccZ + 0.5f, AccZ1 + 0.25f) })
                Box(group, "Reja_Acceso", new Vector3(z1 - z0, 2.1f, 0.06f), mStruct, new Vector3(0f, 0f, (z0 + z1) * 0.5f), true, 90f);
            // Sin letrero: en medio del barandal parecía que la cafetería daba a la biblioteca. La luz verde avisa que ya abre.
            var glow = new GameObject("ExitGlow");
            glow.transform.SetParent(door.transform, false);
            glow.transform.position = new Vector3(0.9f, 2.0f, AccZ);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.5f, 1f, 0.7f); l.intensity = 2.2f; l.range = 4f; l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            glow.SetActive(false);

            var gate = new GameObject("ExitGate");
            gate.transform.SetParent(gSys, false);
            var og = gate.AddComponent<ObjectiveGate>();
            EdUtil.Set(og, "objectiveId", "pay_bill");
            EdUtil.SetObjects(og, "activate", new UnityEngine.Object[] { glow });
            EdUtil.SetObjects(og, "deactivate", new UnityEngine.Object[0]);
            EdUtil.Set(og, "toast", "El acceso de la escalera ya no está trabado.");

            var slam = new GameObject("DoorSlamOnStart");
            slam.transform.SetParent(gSys, false);
            slam.transform.position = ExitDoorPos + Vector3.up;
            slam.AddComponent<DoorSlamOnStart>();
        }

        // ---------- Sistemas, jugador, audio y sondas ----------
        static void SetStrings(UnityEngine.Object target, string field, string[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Report.Add($"ERROR: {target.GetType().Name} no tiene el campo '{field}'."); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildSystems()
        {
            var sys = gSys.gameObject;
            var audio = sys.AddComponent<AudioService>();
            EdUtil.Set(audio, "library", lib);
            sys.AddComponent<MissionManager>();
            var lm = sys.AddComponent<LevelManager>();
            EdUtil.Set(lm, "level", level4);
            EdUtil.Set(lm, "completeWhenMissionEnds", false);

            // Los equipos de la cocina ya no son objetivo: no se crea ApplianceGoal. Siguen haciendo ruido como señuelos.
            // El progreso de los tickets lo lleva la propia caja (CashRegister) como paso interno de pay_bill.
            var spawnerGo = new GameObject("TicketSpawner");
            spawnerGo.transform.SetParent(gSys, false);
            var spawner = spawnerGo.AddComponent<SignatureSpawner>();
            EdUtil.SetObjects(spawner, "signaturePrefabs", new UnityEngine.Object[] { K.ticket1, K.ticket2, K.ticket3 });
            EdUtil.Set(spawner, "minSeparation", 6f);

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
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // mirando al comedor (este)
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
            Emitter("RoomTone", lib.roomTone, new Vector3(PW * 0.5f, 1.6f, PD * 0.5f), 0.2f, 1f, 60f, 0f);
            int i = 0;
            foreach (var p in new[] { new Vector3(5f, 3.5f, 6f), new Vector3(13f, 3.5f, 9f), new Vector3(6f, 3.5f, 17f) })
                Emitter("FluorescentHum_" + i++, lib.fluorescentHum, p, 0.28f, 2f, 10f, 1f);
            // La cocina industrial suena aunque no se vea (GDD §9).
            Emitter("Cocina_Ventilacion", lib.fanHum, new Vector3(22.5f, 2.5f, 16f), 0.3f, 2f, 14f, 1f);
            Reverb("Reverb_Comedor", new Vector3(PW * 0.5f, 1.7f, PD * 0.5f), 12f, 22f, AudioReverbPreset.Hangar);
            Reverb("Reverb_CocinaFondo", new Vector3(27.9f, 1.7f, 17.9f), 2f, 5f, AudioReverbPreset.Bathroom);
        }

        static void BuildProbes()
        {
            var lp = new GameObject("LightProbes");
            lp.transform.SetParent(gProbes, false);
            var group = lp.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            for (float x = 0.5f; x <= BackX1 - 0.5f; x += 2.5f)
                for (float z = 0.5f; z <= PD - 0.5f; z += 2.5f)
                    foreach (float y in new[] { 0.6f, 1.8f, 3.4f }) pts.Add(new Vector3(x, y, z));
            group.probePositions = pts.ToArray();
            var go = new GameObject("ReflectionProbe_Comedor");
            go.transform.SetParent(gProbes, false);
            go.transform.position = new Vector3(PW * 0.5f, 2.2f, PD * 0.5f);
            var rp = go.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked;
            rp.size = new Vector3(PW + 6f, 5f, PD + 2f);
            rp.resolution = 128;
            rp.boxProjection = true;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ReflectionProbeStatic);
            Report.Add($"Light Probes: {pts.Count}. Reflection Probes: 1 (horneada).");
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

        static Vector3 Pt(float x, float z) => new Vector3(x, 0f, z);

        static Vector3[] OutAndBack(params Vector3[] p)
        {
            var list = new List<Vector3>(p);
            for (int i = p.Length - 2; i >= 1; i--) list.Add(p[i]);
            return list.ToArray();
        }

        static void BuildNavMeshAndTeachers()
        {
            var center = new Vector3(BackX1 * 0.5f, 1.2f, PD * 0.5f);
            var size = new Vector3(BackX1 + 4f, 5f, PD + 4f);
            var data = LevelNavMesh.Build(new Bounds(center, size));
            string path = SceneFolder + "/Level_04_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            var holder = new GameObject("NavMesh");
            holder.transform.SetParent(gSys, false);
            var lnm = holder.AddComponent<LevelNavMesh>();
            EdUtil.Set(lnm, "data", data);
            EdUtil.Set(lnm, "boundsCenter", center);
            EdUtil.Set(lnm, "boundsSize", size);

            // Plan §3.4: 1 hostil + 1 inofensivo. El hostil recorre la cocina, el pasillo tras la barra y TODO el comedor
            // (pasillos entre mesas, junto a la barra y al costado este), así que sale a buscar al jugador donde están los
            // tickets. Los puntos del comedor van en pasillos libres (≥ 1.3 m de las mesas) y se validan sobre el piso.
            var routeB = MakeRoute("Route_Patrulla", OutAndBack(
                Pt(22.5f, 14.5f), Pt(22.5f, 18.6f), Pt(19.0f, 18.9f), Pt(14.0f, 18.9f), Pt(10.2f, 18.9f),   // cocina y pasillo tras la barra
                Pt(9.6f, 15.2f), Pt(13.2f, 15.2f),                                                          // sale al comedor, junto a la barra
                Pt(14.4f, 8.2f), Pt(21.2f, 8.8f), Pt(14.4f, 3.4f),                                          // pasillo este-central, costado este y fondo sur
                Pt(9.7f, 4.5f), Pt(9.7f, 9.8f),                                                             // pasillo central
                Pt(5.0f, 8.0f), Pt(5.0f, 15.6f)));                                                          // costado oeste, hacia el acceso
            // Inofensivo: «viene por café»; da vueltas por el noroeste del comedor, despacio.
            var routeD = MakeRoute("Route_Inofensivo", OutAndBack(
                Pt(4.8f, 21.2f), Pt(9.0f, 19.8f), Pt(9.6f, 15.2f), Pt(9.6f, 8.0f), Pt(5.0f, 8.0f), Pt(5.0f, 15.6f)));

            SpawnHostile("Profesor_Hostil_1", routeB.GetPoint(0), routeB);
            SpawnHarmless("Profesor_Inofensivo_1", routeD.GetPoint(0), routeD);

            ValidateNavMesh(data, new[] { routeB, routeD });
        }

        static void SpawnHostile(string name, Vector3 pos, PatrolRoute route)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K.teacher, gEnemies);
            go.name = name;
            go.transform.position = pos;
            var ai = go.GetComponent<TeacherAI>();
            EdUtil.Set(ai, "definition", enemyHostile4);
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

        /// <summary>Punto del piso delante de un objeto (para comprobar que se puede llegar a él).</summary>
        static Vector3 Front(Transform t, float dist) => new Vector3(t.position.x, 0f, t.position.z) + t.rotation * Vector3.forward * dist;

        /// <summary>
        /// Descarta los puntos de ticket donde la hoja quedaría tapada: con un collider encima (enterrada en un mueble) o
        /// visible desde menos de 4 puntos del piso a altura de ojos (detrás de la barra, de un refrigerador, de un casillero...).
        /// Se mira a 7 cm sobre la hoja para no confundirla con los colliders simplificados de mesas y barras. Requiere el
        /// NavMesh cargado (lo llama <see cref="ValidateNavMesh"/>).
        /// </summary>
        static void ValidateTicketVisibility()
        {
            int ok = 0;
            var drop = new List<Transform>();
            foreach (Transform sp in gSpawn)
            {
                // Se apoya la hoja en la superficie real: las piezas tienen el pivote en la base, así que una altura mal
                // calculada deja el ticket enterrado (era el caso de las mesas: 0.83 m con la tapa a 0.85 m) y solo asoma el
                // collider de recogida: sale «Recoger ticket» pero la hoja no se ve.
                if (Physics.Raycast(sp.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit floorHit, 0.8f, ~0, QueryTriggerInteraction.Ignore))
                {
                    // Solo se SUBE, nunca se baja: en barras y mostradores el collider (0.90 m) es más bajo que la cubierta visible
                    // (0.95 m, sin collider), así que bajar el punto al collider enterraría el ticket.
                    float y = floorHit.point.y + 0.004f;
                    if (y > sp.position.y + 0.002f)
                    {
                        Report.Add($"  Punto de ticket «{sp.name}» subido hasta «{floorHit.collider.name}»: altura {sp.position.y:0.000} → {y:0.000}.");
                        sp.position = new Vector3(sp.position.x, y, sp.position.z);
                    }
                }
                var n = sp.rotation * Vector3.up;
                var target = sp.position + n * 0.07f;
                var blockers = Physics.OverlapBox(target, new Vector3(0.12f, 0.012f, 0.16f), sp.rotation, ~0, QueryTriggerInteraction.Ignore);
                if (blockers.Length > 0)
                {
                    drop.Add(sp);
                    Report.Add($"  Punto de ticket «{sp.name}» descartado: queda dentro de «{blockers[0].name}».");
                    continue;
                }
                int views = 0;
                foreach (float r in new[] { 1.0f, 1.7f, 2.5f, 3.5f })
                    for (int k = 0; k < 12; k++)
                    {
                        float ang = k * 30f * Mathf.Deg2Rad;
                        var probe = new Vector3(sp.position.x, 0f, sp.position.z) + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
                        if (!NavMesh.SamplePosition(probe, out NavMeshHit h, 0.4f, NavMesh.AllAreas) || h.position.y > 0.2f) continue;
                        var eye = h.position + Vector3.up * 1.6f;
                        if (Vector3.Dot(n, (eye - target).normalized) < 0.25f) continue;
                        if (!Physics.Linecast(eye, target, ~0, QueryTriggerInteraction.Ignore)) views++;
                    }
                if (views < 4)
                {
                    drop.Add(sp);
                    Report.Add($"  Punto de ticket «{sp.name}» descartado: solo se ve desde {views} puntos del piso.");
                }
                else ok++;
            }
            foreach (var sp in drop) UnityEngine.Object.DestroyImmediate(sp.gameObject);
            Report.Add($"Puntos de ticket visibles: {ok}; descartados: {drop.Count}." + (ok < 10 ? " AVISO: quedan menos de 10 puntos." : ""));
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

                int bad = 0;
                foreach (var a in Appliances)
                    if (!PathOk(PlayerSpawn, Front(a.transform, 1.0f))) { bad++; Report.Add($"  ERROR: el equipo «{a.name}» no es alcanzable."); }
                Report.Add($"Equipos ruidosos (señuelos): {Appliances.Count}; {bad} inalcanzables desde el inicio.");

                bad = 0;
                // Los tickets están sobre muebles: basta con poder llegar al piso a menos de 2 m (al alcance de la mano).
                foreach (var p in TicketPoints)
                {
                    // Se busca piso navegable alrededor del mueble (no el islote de red que queda encima de mesas y barras).
                    bool near = false;
                    for (int k = 0; k < 24 && !near; k++)
                    {
                        float ang = k % 12 * 30f * Mathf.Deg2Rad, rad = k < 12 ? 1.3f : 1.9f;
                        var q = new Vector3(p.x + Mathf.Cos(ang) * rad, 0f, p.z + Mathf.Sin(ang) * rad);
                        near = NavMesh.SamplePosition(q, out NavMeshHit hit, 0.35f, NavMesh.AllAreas) && hit.position.y < 0.2f && PathOk(PlayerSpawn, hit.position);
                    }
                    if (!near) { bad++; Report.Add($"  ERROR: el punto de ticket ({p.x:0.0}, {p.z:0.0}) queda fuera de alcance."); }
                }
                Report.Add($"Puntos de ticket: {TicketPoints.Count}; {bad} fuera de alcance.");
                ValidateTicketVisibility();

                Report.Add(PathOk(new Vector3(28f, 0f, 17f), PlayerSpawn + new Vector3(0.6f, 0f, 0f))
                    ? "La salida es alcanzable desde la cocina del fondo." : "ERROR: la salida no es alcanzable desde la cocina del fondo.");
                foreach (var route in routes)
                {
                    int off = 0;
                    for (int i = 0; i < route.Count; i++) if (!PathOk(route.GetPoint(0), route.GetPoint(i))) off++;
                    Report.Add($"Ruta {route.name}: {route.Count} puntos, {off} fuera de la red.");

                    // Cada punto debe quedar sobre el piso (no en el islote de red de una mesa) y a un paso de la red.
                    int notFloor = 0, dining = 0;
                    float longest = 0f;
                    for (int i = 0; i < route.Count; i++)
                    {
                        var p = route.GetPoint(i);
                        bool onFloor = NavMesh.SamplePosition(p, out NavMeshHit hp, 0.6f, NavMesh.AllAreas) && hp.position.y < 0.3f;
                        if (!onFloor) { notFloor++; Report.Add($"  ERROR: el punto {i} de {route.name} ({p.x:0.0}, {p.z:0.0}) no está sobre el piso."); }
                        if (p.z < BarZ0 && !(p.x > LegX0 && p.z > KitchenZ0)) dining++;   // comedor: al sur de la barra y fuera de la cocina
                        if (i > 0 && NavMesh.SamplePosition(route.GetPoint(i - 1), out NavMeshHit ha, 1.5f, NavMesh.AllAreas) && NavMesh.SamplePosition(p, out NavMeshHit hb, 1.5f, NavMesh.AllAreas))
                        {
                            var path = new NavMeshPath();
                            if (NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                            {
                                float len = 0f;
                                for (int c = 1; c < path.corners.Length; c++) len += Vector3.Distance(path.corners[c - 1], path.corners[c]);
                                longest = Mathf.Max(longest, len);
                            }
                        }
                    }
                    Report.Add($"  {route.name}: {notFloor} puntos fuera del piso; {dining} de {route.Count} puntos en el comedor; tramo más largo {longest:0.0} m.");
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
                int idx = scenes.FindIndex(s => s.path.EndsWith("Level_03_Docencia4.unity"));
                if (idx < 0) idx = scenes.FindIndex(s => s.path.EndsWith("Level_02_Docencia1.unity"));
                if (idx < 0) idx = scenes.FindIndex(s => s.path.EndsWith("Level_01_Library.unity"));
                scenes.Insert(idx >= 0 ? idx + 1 : scenes.Count, new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            Report.Add("Build Settings: Nivel 4 añadido y habilitado (el resto se conserva).");
        }

        static void StartBake()
        {
            try
            {
                string path = SceneFolder + "/Level_04_LightingSettings.lighting";
                AssetDatabase.DeleteAsset(path);
#pragma warning disable CS0618 // mismos ajustes que los demás niveles (ProgressiveCPU funciona aunque Unity lo marque como obsoleto)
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
            foreach (var line in Report) Debug.Log("[Aula0 N4] " + line);
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Permite lanzar la construcción del Nivel 4 sin tocar el editor: crea Library/aula0_build_l4.request.</summary>
    [InitializeOnLoad]
    static class Level04AutoBuild
    {
        static double nextPoll;
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_build_l4.request");

        static Level04AutoBuild() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(RequestFile);
            Level04Builder.Build();
        }
    }
}
