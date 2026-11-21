using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Interaction;
using Aula0.Levels;
using Aula0.Player;
using Aula0.Inventory;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Construye los prefabs reutilizables: kit modular de la biblioteca (pivotes en la base, medidas a cuadrícula de 0.5 m),
    /// jugador y profesor hostil. Todo con mallas de cajas (UV en metros) y materiales PBR; sustituible por modelos finales.
    /// </summary>
    public static class KitBuilder
    {
        const string KitFolder = EdUtil.Root + "/Prefabs/Environment/LibraryKit";
        const string PlayerFolder = EdUtil.Root + "/Prefabs/Player";
        const string EnemyFolder = EdUtil.Root + "/Prefabs/Enemies";
        const string InteractFolder = EdUtil.Root + "/Prefabs/Interactables";

        public const float WallHeight = 3.5f;
        public const float WallThickness = 0.2f;

        // Estático estructural (se hornea en lightmap) vs. mobiliario (recibe luz de Light Probes).
        const StaticEditorFlags StructureFlags = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

        public class Kit
        {
            public GameObject wall1, wall2, wall4, pillar, beam4, doorFrame, doorLeaf, glassDoor;
            public GameObject window2, window4, ceiling44, ceiling42, ceiling44Dead, fixtureFlicker, fan;
            public GameObject shelf, shelfCap, signPlate, tableOval, tableRect, chair, sofa, cart, computer, counter, locker, lockerHide;
            public GameObject turnstile, clock, plant, note, ghost, player, teacher, toilet, sink, urinal;
            public GameObject seat, itemCamera, itemFlashlight, itemSheet;
        }

        public static Kit Run(DataAssetBuilder.Data data)
        {
            EdUtil.EnsureFolder(KitFolder); EdUtil.EnsureFolder(PlayerFolder); EdUtil.EnsureFolder(EnemyFolder); EdUtil.EnsureFolder(InteractFolder);
            var k = new Kit();

            k.wall1 = Wall("Wall_1m", 1f); k.wall2 = Wall("Wall_2m", 2f); k.wall4 = Wall("Wall_4m", 4f);
            k.pillar = Pillar(); k.beam4 = Beam();
            k.doorFrame = DoorFrame(); k.doorLeaf = DoorLeaf(); k.glassDoor = GlassDoor();
            k.window2 = Window("Window_2m", 2f); k.window4 = Window("Window_4m", 4f);
            k.ceiling44 = Ceiling("CeilingPanel_4x4", 4f, true); k.ceiling42 = Ceiling("CeilingPanel_4x2", 2f, true); k.ceiling44Dead = Ceiling("CeilingPanel_4x4_Dead", 4f, false);
            k.fixtureFlicker = FlickerFixture(); k.fan = Fan();
            k.shelf = Shelf(); k.shelfCap = ShelfCap(); k.signPlate = SignPlate();
            k.tableOval = TableOval(); k.tableRect = TableRect(); k.chair = Chair(); k.sofa = Sofa();
            k.cart = Cart(); k.computer = Computer(); k.counter = Counter(); k.locker = Locker(); k.lockerHide = LockerHide();
            k.turnstile = Turnstile(); k.clock = Clock(); k.plant = Plant();
            k.toilet = Toilet(); k.sink = Sink(); k.urinal = Urinal();
            k.note = Note(); k.ghost = Ghost(); k.seat = Seat();
            k.itemCamera = ItemCamera(data); k.itemFlashlight = ItemFlashlight(data); k.itemSheet = ItemSheet(data);
            k.player = Player(); k.teacher = Teacher();
            AssetDatabase.SaveAssets();
            return k;
        }

        // ---------- Utilidades ----------
        static GameObject Save(GameObject root, string folder, StaticEditorFlags flags, bool furniture)
        {
            ApplyStatic(root, flags, furniture);
            string path = folder + "/" + root.name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void ApplyStatic(GameObject root, StaticEditorFlags flags, bool furniture)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
                if (furniture && t.TryGetComponent<MeshRenderer>(out var mr)) mr.receiveGI = ReceiveGI.LightProbes;
            }
        }

        public static GameObject Part(Transform parent, string name, Vector3 size, string material, Vector3 localPos, bool collider = false, Vector2? uv = null, Vector3? euler = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            var uvm = uv ?? Vector2.one;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Box(size.x, size.y, size.z, uvm.x, uvm.y);
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Get(material);
            if (collider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = size;
                bc.center = new Vector3(0f, size.y * 0.5f, 0f);
            }
            return go;
        }

        public static GameObject Prim(Transform parent, string name, PrimitiveType type, Vector3 scale, string material, Vector3 localPos, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            go.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Get(material);
            return go;
        }

        static void AddBox(GameObject go, Vector3 size, Vector3 center)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size; bc.center = center;
        }

        /// <summary>Texto 3D (TextMesh): capHeight es la altura aproximada de una mayúscula en metros.</summary>
        public static TextMesh Text(Transform parent, string text, float capHeight, Color color, Vector3 localPos, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            var font = AssetDatabase.LoadAssetAtPath<Font>(EdUtil.Root + "/Resources/Fonts/LM_SansDemiCond.otf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = capHeight / (0.07f * 64f);
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = style;
            tm.color = color;
            tm.text = text;
            // El texto de un TextMesh mira hacia -Z; se gira 180° para que, como las placas, su cara frontal sea +Z.
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            go.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Get("M_SignText");
            return tm;
        }

        static GameObject Empty(string name) => new GameObject(name);

        // ---------- Estructura ----------
        static GameObject Wall(string name, float length)
        {
            var go = Part(null, name, new Vector3(length, WallHeight, WallThickness), "M_WallWhite", Vector3.zero, true);
            return Save(go, KitFolder, StructureFlags, false);
        }

        static GameObject Pillar()
        {
            var go = Part(null, "Pillar_Terracotta", new Vector3(0.5f, WallHeight, 0.5f), "M_Terracotta", Vector3.zero, true);
            return Save(go, KitFolder, StructureFlags, false);
        }

        static GameObject Beam()
        {
            var go = Part(null, "Beam_Terracotta_4m", new Vector3(4f, 0.4f, 0.4f), "M_Terracotta", Vector3.zero, false);
            return Save(go, KitFolder, StructureFlags, false);
        }

        /// <summary>Marco de puerta de 1.1 m de ancho (hueco útil 0.94 m) con dintel de muro por encima de 2.1 m.</summary>
        static GameObject DoorFrame()
        {
            var root = Empty("DoorFrame_09");
            Part(root.transform, "JambL", new Vector3(0.08f, 2.1f, 0.24f), "M_DoorWood", new Vector3(-0.51f, 0, 0), true);
            Part(root.transform, "JambR", new Vector3(0.08f, 2.1f, 0.24f), "M_DoorWood", new Vector3(0.51f, 0, 0), true);
            Part(root.transform, "Header", new Vector3(1.1f, 1.4f, WallThickness), "M_WallWhite", new Vector3(0, 2.1f, 0), true);
            return Save(root, KitFolder, StructureFlags, false);
        }

        /// <summary>Hoja de puerta con bisagra en el origen (el script va en la bisagra).</summary>
        static GameObject DoorLeaf()
        {
            var root = Empty("Door_Leaf");
            var leaf = Part(root.transform, "Leaf", new Vector3(0.9f, 2.05f, 0.04f), "M_DoorWood", new Vector3(0.45f, 0, 0), true);
            Part(leaf.transform, "Handle", new Vector3(0.12f, 0.03f, 0.1f), "M_CartMetal", new Vector3(0.36f, 1.0f, 0f));
            root.AddComponent<DoorInteractable>();
            return Save(root, InteractFolder, 0, true);
        }

        static GameObject GlassDoor()
        {
            var root = Empty("Door_Glass");
            var leaf = Part(root.transform, "Leaf", new Vector3(1.4f, 2.2f, 0.04f), "M_GlassClear", new Vector3(0.7f, 0, 0), true);
            Part(leaf.transform, "FrameTop", new Vector3(1.4f, 0.06f, 0.06f), "M_MetalCream", new Vector3(0f, 2.14f, 0f));
            Part(leaf.transform, "FrameBottom", new Vector3(1.4f, 0.08f, 0.06f), "M_MetalCream", Vector3.zero);
            Part(leaf.transform, "FrameSide", new Vector3(0.06f, 2.2f, 0.06f), "M_MetalCream", new Vector3(-0.67f, 0f, 0f));
            Part(leaf.transform, "FrameSideB", new Vector3(0.06f, 2.2f, 0.06f), "M_MetalCream", new Vector3(0.67f, 0f, 0f));
            root.AddComponent<DoorInteractable>();
            return Save(root, InteractFolder, 0, true);
        }

        /// <summary>Muro con banda de ventana a media altura-alta; el cristal es negro azulado (sin exterior visible).</summary>
        static GameObject Window(string name, float length)
        {
            var root = Empty(name);
            Part(root.transform, "Lower", new Vector3(length, 2.3f, WallThickness), "M_WallWhite", Vector3.zero);
            // Cristal real (transparente) con parteluces: el exterior se ve como una noche azul oscura.
            Part(root.transform, "Glass", new Vector3(length, 1.0f, 0.03f), "M_GlassClear", new Vector3(0, 2.3f, 0));
            for (float x = -length * 0.5f; x <= length * 0.5f + 0.01f; x += 1.0f)
                Part(root.transform, "Mullion", new Vector3(0.05f, 1.0f, 0.07f), "M_MetalCream", new Vector3(Mathf.Clamp(x, -length * 0.5f + 0.025f, length * 0.5f - 0.025f), 2.3f, 0));
            Part(root.transform, "FrameTop", new Vector3(length, 0.05f, 0.08f), "M_MetalCream", new Vector3(0, 3.25f, 0));
            Part(root.transform, "Upper", new Vector3(length, 0.2f, WallThickness), "M_WallWhite", new Vector3(0, 3.3f, 0));
            Part(root.transform, "Sill", new Vector3(length, 0.04f, 0.3f), "M_MetalCream", new Vector3(0, 2.28f, 0));
            AddBox(root, new Vector3(length, WallHeight, WallThickness), new Vector3(0, WallHeight * 0.5f, 0));
            return Save(root, KitFolder, StructureFlags, false);
        }

        static GameObject Ceiling(string name, float depth, bool lit)
        {
            var root = Empty(name);
            Part(root.transform, "Slab", new Vector3(4f, 0.1f, depth), "M_Ceiling", new Vector3(0, WallHeight, 0), false, new Vector2(2f, 2f));
            Part(root.transform, "Fixture", new Vector3(1.2f, 0.06f, 0.3f), lit ? "M_Plafon" : "M_PlafonDead", new Vector3(0, WallHeight - 0.06f, 0));
            if (lit)
            {
                var lightGo = new GameObject("AreaLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0, WallHeight - 0.08f, 0);
                lightGo.transform.localEulerAngles = new Vector3(90f, 0, 0);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Rectangle;
                light.areaSize = new Vector2(1.2f, 0.3f);
                light.color = new Color(0.83f, 0.97f, 0.78f); // ~4500 K con tinte verde
                light.intensity = 10f;
                light.range = 10f;
                light.lightmapBakeType = LightmapBakeType.Baked;
                light.shadows = LightShadows.None;
            }
            return Save(root, KitFolder, StructureFlags, false);
        }

        /// <summary>Plafón con parpadeo irregular: luz y emisión dinámicas (no horneadas).</summary>
        static GameObject FlickerFixture()
        {
            var root = Empty("Fixture_Flicker");
            var panel = Part(root.transform, "Fixture", new Vector3(1.2f, 0.06f, 0.3f), "M_Plafon", new Vector3(0, WallHeight - 0.06f, 0));
            var lightGo = new GameObject("PointLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0, WallHeight - 0.35f, 0);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.83f, 0.97f, 0.78f);
            light.intensity = 3.0f;
            light.range = 8.0f;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            light.shadows = LightShadows.None;

            var flicker = root.AddComponent<FlickerLight>();
            EdUtil.Set(flicker, "lightSource", light);
            EdUtil.Set(flicker, "panel", panel.GetComponent<MeshRenderer>());
            EdUtil.Set(flicker, "baseIntensity", 3.0f);
            return Save(root, KitFolder, 0, false);
        }

        static GameObject Fan()
        {
            var root = Empty("Fan_Ceiling");
            Part(root.transform, "Rod", new Vector3(0.04f, 0.3f, 0.04f), "M_Dark", new Vector3(0, WallHeight - 0.3f, 0));
            var rotor = Empty("Rotor");
            rotor.transform.SetParent(root.transform, false);
            rotor.transform.localPosition = new Vector3(0, WallHeight - 0.34f, 0);
            Part(rotor.transform, "Hub", new Vector3(0.22f, 0.08f, 0.22f), "M_Dark", Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                var arm = Empty("Blade" + i);
                arm.transform.SetParent(rotor.transform, false);
                arm.transform.localEulerAngles = new Vector3(0, i * 90f, 0);
                Part(arm.transform, "Blade", new Vector3(0.7f, 0.015f, 0.14f), "M_MetalCream", new Vector3(0.5f, 0.03f, 0), false, null, new Vector3(0, 0, 4f));
            }
            rotor.AddComponent<SpinFan>();
            return Save(root, KitFolder, 0, false);
        }

        // ---------- Mobiliario ----------
        static GameObject Shelf()
        {
            var root = Empty("Shelf_09");
            var t = root.transform;
            Part(t, "Spine", new Vector3(0.9f, 2.1f, 0.03f), "M_MetalCream", Vector3.zero);
            Part(t, "PostL", new Vector3(0.03f, 2.1f, 0.6f), "M_MetalCream", new Vector3(-0.435f, 0, 0));
            Part(t, "Base", new Vector3(0.9f, 0.12f, 0.6f), "M_MetalCream", Vector3.zero);
            Part(t, "Top", new Vector3(0.9f, 0.03f, 0.6f), "M_MetalCream", new Vector3(0, 2.07f, 0));
            float[] boards = { 0.50f, 0.90f, 1.30f, 1.70f };
            foreach (var y in boards) Part(t, "Board", new Vector3(0.9f, 0.025f, 0.6f), "M_MetalCream", new Vector3(0, y, 0));
            float[] levels = { 0.12f, 0.525f, 0.925f, 1.325f, 1.725f };
            foreach (var y in levels)
                foreach (var side in new[] { -1f, 1f })
                    Part(t, "Books", new Vector3(0.86f, 0.30f, 0.25f), "M_BooksA", new Vector3(0.01f, y, side * 0.145f), false, new Vector2(1f, 0.25f));
            AddBox(root, new Vector3(0.9f, 2.1f, 0.6f), new Vector3(0, 1.05f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject ShelfCap()
        {
            var root = Empty("ShelfEnd_Cap");
            Part(root.transform, "Cap", new Vector3(0.04f, 2.1f, 0.62f), "M_MetalCream", Vector3.zero);
            AddBox(root, new Vector3(0.04f, 2.1f, 0.62f), new Vector3(0, 1.05f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        /// <summary>Placa de letrero (pivote en el centro de la placa, texto hacia +Z).</summary>
        static GameObject SignPlate()
        {
            var root = Empty("Sign_Plate");
            var plate = Part(root.transform, "Plate", new Vector3(0.56f, 0.2f, 0.015f), "M_SignPlate", new Vector3(0, -0.1f, 0));
            Text(root.transform, "QA–QD", 0.085f, new Color(0.01f, 0.01f, 0.01f), new Vector3(0, 0, 0.009f));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject TableOval()
        {
            var root = Empty("Table_Oval");
            var top = Prim(root.transform, "Top", PrimitiveType.Cylinder, new Vector3(1.8f, 0.02f, 1.1f), "M_Wood", new Vector3(0, 0.73f, 0));
            Part(root.transform, "Pedestal", new Vector3(0.14f, 0.72f, 0.14f), "M_Dark", Vector3.zero, true);
            Part(root.transform, "Foot", new Vector3(0.6f, 0.04f, 0.4f), "M_Dark", Vector3.zero);
            var c = Empty("TopCollider");
            c.transform.SetParent(root.transform, false);
            AddBox(c, new Vector3(1.8f, 0.04f, 1.1f), new Vector3(0, 0.73f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject TableRect()
        {
            var root = Empty("Table_Rect");
            Part(root.transform, "Top", new Vector3(1.6f, 0.04f, 0.8f), "M_Wood", new Vector3(0, 0.71f, 0), true);
            foreach (var sx in new[] { -0.74f, 0.74f })
                foreach (var sz in new[] { -0.34f, 0.34f })
                    Part(root.transform, "Leg", new Vector3(0.05f, 0.71f, 0.05f), "M_Dark", new Vector3(sx, 0, sz), true);
            return Save(root, KitFolder, StructureFlags, true);
        }

        /// <summary>Silla de respaldo alto (negra): asiento a 0.45 m, respaldo hasta ~1.0 m.</summary>
        static GameObject Chair()
        {
            var root = Empty("Chair");
            Part(root.transform, "Seat", new Vector3(0.44f, 0.05f, 0.44f), "M_ChairPlastic", new Vector3(0, 0.41f, 0));
            Part(root.transform, "Back", new Vector3(0.44f, 0.55f, 0.06f), "M_ChairPlastic", new Vector3(0, 0.46f, -0.2f));
            Part(root.transform, "Column", new Vector3(0.05f, 0.41f, 0.05f), "M_Dark", Vector3.zero);
            Part(root.transform, "Base", new Vector3(0.4f, 0.03f, 0.4f), "M_Dark", Vector3.zero);
            AddBox(root, new Vector3(0.44f, 1.0f, 0.44f), new Vector3(0, 0.5f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject Sofa()
        {
            var root = Empty("Sofa_1m");
            Part(root.transform, "Base", new Vector3(1.0f, 0.42f, 0.85f), "M_LeatherWine", Vector3.zero);
            Part(root.transform, "Back", new Vector3(1.0f, 0.5f, 0.2f), "M_LeatherWine", new Vector3(0, 0.42f, -0.325f));
            Part(root.transform, "ArmL", new Vector3(0.12f, 0.28f, 0.65f), "M_LeatherWine", new Vector3(-0.44f, 0.42f, 0.1f));
            Part(root.transform, "ArmR", new Vector3(0.12f, 0.28f, 0.65f), "M_LeatherWine", new Vector3(0.44f, 0.42f, 0.1f));
            AddBox(root, new Vector3(1.0f, 0.9f, 0.85f), new Vector3(0, 0.45f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject Cart()
        {
            var root = Empty("BookCart");
            foreach (var sx in new[] { -0.38f, 0.38f })
                foreach (var sz in new[] { -0.18f, 0.18f })
                {
                    Part(root.transform, "Post", new Vector3(0.03f, 0.9f, 0.03f), "M_CartMetal", new Vector3(sx, 0.05f, sz));
                    Prim(root.transform, "Wheel", PrimitiveType.Cylinder, new Vector3(0.09f, 0.015f, 0.09f), "M_Dark", new Vector3(sx, 0.045f, sz), new Vector3(0, 0, 90f));
                }
            foreach (var y in new[] { 0.15f, 0.5f, 0.85f }) Part(root.transform, "Shelf", new Vector3(0.8f, 0.02f, 0.4f), "M_CartMetal", new Vector3(0, y, 0));
            Part(root.transform, "BooksLow", new Vector3(0.72f, 0.24f, 0.32f), "M_BooksB", new Vector3(0, 0.17f, 0), false, new Vector2(1f, 0.25f));
            Part(root.transform, "BooksMid", new Vector3(0.6f, 0.24f, 0.32f), "M_BooksA", new Vector3(-0.08f, 0.52f, 0), false, new Vector2(1f, 0.25f));
            // Collider por debajo de la repisa superior (0.87 m): lo que se apoya arriba (el gafete) queda fuera y se puede señalar.
            AddBox(root, new Vector3(0.8f, 0.8f, 0.4f), new Vector3(0, 0.45f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject Computer()
        {
            var root = Empty("Computer");
            Part(root.transform, "Stand", new Vector3(0.12f, 0.12f, 0.1f), "M_ComputerBody", Vector3.zero);
            Part(root.transform, "Monitor", new Vector3(0.5f, 0.32f, 0.04f), "M_ComputerBody", new Vector3(0, 0.12f, 0));
            Part(root.transform, "Screen", new Vector3(0.45f, 0.27f, 0.005f), "M_ScreenOn", new Vector3(0, 0.145f, 0.022f));
            Part(root.transform, "Keyboard", new Vector3(0.42f, 0.015f, 0.15f), "M_ComputerBody", new Vector3(0, 0, 0.26f));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject Counter()
        {
            var root = Empty("Counter_1m");
            Part(root.transform, "Body", new Vector3(1f, 0.97f, 0.55f), "M_Wood", Vector3.zero);
            Part(root.transform, "Top", new Vector3(1f, 0.08f, 0.65f), "M_CounterTop", new Vector3(0, 0.97f, 0));
            AddBox(root, new Vector3(1f, 1.05f, 0.65f), new Vector3(0, 0.525f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject Locker()
        {
            var root = Empty("Locker");
            Part(root.transform, "Body", new Vector3(0.4f, 1.8f, 0.5f), "M_LockerGray", Vector3.zero);
Part(root.transform, "Split", new Vector3(0.4f, 0.02f, 0.012f), "M_Dark", new Vector3(0, 0.9f, 0.253f)); // dos niveles
            Part(root.transform, "HandleLow", new Vector3(0.03f, 0.1f, 0.02f), "M_CartMetal", new Vector3(0.12f, 0.45f, 0.26f));
            Part(root.transform, "HandleHigh", new Vector3(0.03f, 0.1f, 0.02f), "M_CartMetal", new Vector3(0.12f, 1.35f, 0.26f));
            Part(root.transform, "Vent", new Vector3(0.24f, 0.03f, 0.01f), "M_Dark", new Vector3(0, 1.62f, 0.255f));
            AddBox(root, new Vector3(0.4f, 1.8f, 0.5f), new Vector3(0, 0.9f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        /// <summary>Casillero hueco (abierto al frente, +Z) donde cabe el jugador. La hoja queda abierta.</summary>
        static GameObject LockerHide()
        {
            var root = Empty("Locker_Hide");
            Part(root.transform, "Back", new Vector3(0.62f, 1.9f, 0.03f), "M_LockerGray", new Vector3(0, 0, -0.295f), true);
            Part(root.transform, "SideL", new Vector3(0.03f, 1.9f, 0.62f), "M_LockerGray", new Vector3(-0.295f, 0, 0), true);
            Part(root.transform, "SideR", new Vector3(0.03f, 1.9f, 0.62f), "M_LockerGray", new Vector3(0.295f, 0, 0), true);
            Part(root.transform, "Top", new Vector3(0.62f, 0.03f, 0.62f), "M_LockerGray", new Vector3(0, 1.9f, 0), true);
            Part(root.transform, "Floor", new Vector3(0.62f, 0.03f, 0.62f), "M_LockerGray", Vector3.zero);
            var hinge = Empty("DoorHinge");
            hinge.transform.SetParent(root.transform, false);
            hinge.transform.localPosition = new Vector3(0.31f, 0, 0.31f);
            hinge.transform.localEulerAngles = new Vector3(0, 115f, 0);
            Part(hinge.transform, "Door", new Vector3(0.62f, 1.85f, 0.03f), "M_LockerGray", new Vector3(-0.31f, 0, 0));
            return Save(root, InteractFolder, StructureFlags, true);
        }

        /// <summary>Inodoro (frente +Z, tanque contra la pared en -Z).</summary>
        static GameObject Toilet()
        {
            var root = Empty("Toilet");
            Part(root.transform, "Tank", new Vector3(0.4f, 0.4f, 0.16f), "M_Porcelain", new Vector3(0, 0.4f, -0.3f));
            Part(root.transform, "Base", new Vector3(0.28f, 0.28f, 0.3f), "M_Porcelain", new Vector3(0, 0, -0.1f));
            Part(root.transform, "Bowl", new Vector3(0.36f, 0.14f, 0.5f), "M_Porcelain", new Vector3(0, 0.28f, -0.02f));
            Part(root.transform, "Seat", new Vector3(0.34f, 0.025f, 0.4f), "M_Dark", new Vector3(0, 0.42f, 0.02f));
            AddBox(root, new Vector3(0.4f, 0.8f, 0.6f), new Vector3(0, 0.4f, -0.05f));
            return Save(root, KitFolder, StructureFlags, true);
        }

        /// <summary>Lavabos con espejo: 1.6 m de mueble con dos tarjas y espejo en la pared (-Z).</summary>
        static GameObject Sink()
        {
            var root = Empty("Sink_Mirror_1.6m");
            Part(root.transform, "Cabinet", new Vector3(1.6f, 0.8f, 0.5f), "M_CounterTop", new Vector3(0, 0, 0));
            foreach (var x in new[] { -0.4f, 0.4f })
            {
                Part(root.transform, "Basin", new Vector3(0.36f, 0.02f, 0.28f), "M_Porcelain", new Vector3(x, 0.8f, 0.02f));
                Part(root.transform, "Tap", new Vector3(0.03f, 0.12f, 0.03f), "M_CartMetal", new Vector3(x, 0.82f, -0.14f));
            }
            Part(root.transform, "Mirror", new Vector3(1.5f, 0.9f, 0.02f), "M_Mirror", new Vector3(0, 1.1f, -0.24f));
            AddBox(root, new Vector3(1.6f, 0.82f, 0.5f), new Vector3(0, 0.41f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        /// <summary>Mingitorio de pared (frente +Z).</summary>
        static GameObject Urinal()
        {
            var root = Empty("Urinal");
            Part(root.transform, "Bowl", new Vector3(0.3f, 0.55f, 0.24f), "M_Porcelain", Vector3.zero);
            Part(root.transform, "Flush", new Vector3(0.06f, 0.06f, 0.04f), "M_CartMetal", new Vector3(0, 0.6f, -0.08f));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject Turnstile()
        {
            var root = Empty("Turnstile");
            Part(root.transform, "Body", new Vector3(0.2f, 1.0f, 0.5f), "M_MetalCream", Vector3.zero, true);
            Part(root.transform, "Reader", new Vector3(0.1f, 0.18f, 0.06f), "M_Dark", new Vector3(0, 1.0f, 0));
            Part(root.transform, "Led", new Vector3(0.03f, 0.03f, 0.02f), "M_Plafon", new Vector3(0, 1.14f, 0.035f));
            var arm = Empty("Arm");
            arm.transform.SetParent(root.transform, false);
            arm.transform.localPosition = new Vector3(0, 0.88f, 0);
            Part(arm.transform, "Bar", new Vector3(0.04f, 0.04f, 1.05f), "M_CartMetal", new Vector3(0, 0, 0.525f), true);
            var ts = root.AddComponent<ExitTurnstile>();
            EdUtil.Set(ts, "arm", arm.transform);
            return Save(root, InteractFolder, 0, true);
        }

        static GameObject Clock()
        {
            var root = Empty("Clock_Stopped");
            Part(root.transform, "Face", new Vector3(0.36f, 0.36f, 0.03f), "M_ClockFace", new Vector3(0, -0.18f, 0));
            Part(root.transform, "Hour", new Vector3(0.015f, 0.09f, 0.01f), "M_Dark", new Vector3(0.0f, 0f, 0.02f), false, null, new Vector3(0, 0, -95f));
            Part(root.transform, "Minute", new Vector3(0.01f, 0.14f, 0.01f), "M_Dark", new Vector3(0f, 0f, 0.025f), false, null, new Vector3(0, 0, -42f));
            return Save(root, KitFolder, StructureFlags, true);
        }

        /// <summary>
        /// Planta de interior: maceta cónica, tierra, tallos y hojas alargadas que nacen del centro de la maceta
        /// (nada flota). Dos tonos de verde para dar volumen.
        /// </summary>
        static GameObject Plant()
        {
            var root = Empty("Plant");
            Prim(root.transform, "Pot", PrimitiveType.Cylinder, new Vector3(0.38f, 0.15f, 0.38f), "M_Pot", new Vector3(0, 0.15f, 0));
            Prim(root.transform, "PotRim", PrimitiveType.Cylinder, new Vector3(0.42f, 0.02f, 0.42f), "M_Pot", new Vector3(0, 0.29f, 0));
            Prim(root.transform, "Soil", PrimitiveType.Cylinder, new Vector3(0.34f, 0.01f, 0.34f), "M_Soil", new Vector3(0, 0.30f, 0));
            AddBox(root, new Vector3(0.4f, 0.3f, 0.4f), new Vector3(0, 0.15f, 0));

            // Tallos centrales que sostienen el follaje alto.
            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 120f + 20f;
                var stem = Pivot(root.transform, "StemPivot" + i, new Vector3(0, 0.3f, 0));
                stem.localEulerAngles = new Vector3(0, yaw, 0);
                var tilt = Pivot(stem, "Tilt", Vector3.zero);
                tilt.localEulerAngles = new Vector3(-72f, 0, 0);
                Part(tilt, "Stem", new Vector3(0.018f, 0.5f, 0.018f), "M_PlantStem", Vector3.zero, false, null, new Vector3(90f, 0, 0));
            }

            // Hojas: elipsoides alargados que parten del centro de la maceta, con distinta inclinación y tamaño.
            var rng = new System.Random(11);
            for (int i = 0; i < 16; i++)
            {
                float yaw = i * (360f / 16f) + (float)rng.NextDouble() * 14f;
                float tiltDeg = 28f + (float)rng.NextDouble() * 48f;   // 28..76° sobre la horizontal
                float length = 0.26f + (float)rng.NextDouble() * 0.2f;
                bool dark = i % 2 == 0;

                var pivot = Pivot(root.transform, "Leaf" + i, new Vector3(0, 0.3f + (float)rng.NextDouble() * 0.05f, 0));
                pivot.localEulerAngles = new Vector3(0, yaw, 0);
                var inner = Pivot(pivot, "Tilt", Vector3.zero);
                inner.localEulerAngles = new Vector3(-tiltDeg, 0, 0);
                Prim(inner, "Blade", PrimitiveType.Sphere, new Vector3(0.12f, 0.012f, length), dark ? "M_PlantLeafDark" : "M_PlantLeaf", new Vector3(0, 0, length * 0.5f));
            }
            // Penacho central.
            Prim(root.transform, "Crown", PrimitiveType.Sphere, new Vector3(0.22f, 0.2f, 0.22f), "M_PlantLeafDark", new Vector3(0, 0.38f, 0));
            return Save(root, KitFolder, StructureFlags, true);
        }

        // ---------- Interactuables ----------
        static GameObject Note()
        {
            var root = Empty("Note_Paper");
            Part(root.transform, "Paper", new Vector3(0.3f, 0.21f, 0.006f), "M_Paper", new Vector3(0, -0.105f, 0));
            AddBox(root, new Vector3(0.36f, 0.27f, 0.05f), new Vector3(0, -0.105f, 0.02f));
            root.AddComponent<ReadableNote>();
            var reveal = root.AddComponent<FlashlightReveal>();
            EdUtil.Set(reveal, "target", root.transform.Find("Paper").GetComponent<MeshRenderer>());
            return Save(root, InteractFolder, 0, true);
        }

        /// <summary>
        /// Cámara de mano (camcorder) tirada sobre una superficie: cuerpo, lente, visor, asa y un LED rojo de grabación.
        /// Nada la resalta: hay que encontrarla a simple vista.
        /// </summary>
        static GameObject ItemCamera(DataAssetBuilder.Data data)
        {
            var root = Empty("Item_Camera");
            var t = root.transform;
            var rot = new Vector3(90f, 0f, 0f);
            Part(t, "Body", new Vector3(0.17f, 0.075f, 0.075f), "M_CameraBody", Vector3.zero);
            Prim(t, "Lens", PrimitiveType.Cylinder, new Vector3(0.05f, 0.03f, 0.05f), "M_CameraBody", new Vector3(0f, 0.04f, 0.0675f), rot);
            Prim(t, "Glass", PrimitiveType.Cylinder, new Vector3(0.042f, 0.003f, 0.042f), "M_Lens", new Vector3(0f, 0.04f, 0.0985f), rot);
            Part(t, "Viewfinder", new Vector3(0.035f, 0.03f, 0.05f), "M_CameraBody", new Vector3(-0.045f, 0.075f, -0.01f));
            Part(t, "Grip", new Vector3(0.08f, 0.012f, 0.03f), "M_Dark", new Vector3(0.02f, 0.075f, 0.01f));
            Part(t, "RecLed", new Vector3(0.012f, 0.012f, 0.004f), "M_RecLed", new Vector3(0.06f, 0.05f, 0.0395f));
            AddBox(root, new Vector3(0.2f, 0.12f, 0.15f), new Vector3(0f, 0.06f, 0.03f));
            var pick = root.AddComponent<PickupItem>();
            EdUtil.Set(pick, "item", data.camera);
            EdUtil.Set(pick, "prompt", "Recoger cámara de mano");
            EdUtil.Set(pick, "completesObjectiveId", "find_camera");
            return Save(root, InteractFolder, 0, true);
        }

        /// <summary>Linterna de mano tirada de lado (eje a lo largo de +Z). Brilla en verde solo con la cámara activa.</summary>
        static GameObject ItemFlashlight(DataAssetBuilder.Data data)
        {
            var root = Empty("Item_Flashlight");
            var t = root.transform;
            var rot = new Vector3(90f, 0f, 0f);
            Prim(t, "Barrel", PrimitiveType.Cylinder, new Vector3(0.042f, 0.07f, 0.042f), "M_FlashMetal", new Vector3(0f, 0.021f, 0f), rot);
            Prim(t, "Head", PrimitiveType.Cylinder, new Vector3(0.062f, 0.02f, 0.062f), "M_FlashMetal", new Vector3(0f, 0.031f, 0.09f), rot);
            Prim(t, "Lens", PrimitiveType.Cylinder, new Vector3(0.054f, 0.0015f, 0.054f), "M_ScreenWhite", new Vector3(0f, 0.031f, 0.1115f), rot);
            Prim(t, "Cap", PrimitiveType.Cylinder, new Vector3(0.046f, 0.006f, 0.046f), "M_FlashRubber", new Vector3(0f, 0.021f, -0.073f), rot);
            Part(t, "Switch", new Vector3(0.014f, 0.008f, 0.025f), "M_FlashRubber", new Vector3(0f, 0.042f, -0.01f));
            AddBox(root, new Vector3(0.1f, 0.08f, 0.26f), new Vector3(0f, 0.04f, 0.02f));
            var pick = root.AddComponent<PickupItem>();
            EdUtil.Set(pick, "item", data.flashlight);
            EdUtil.Set(pick, "prompt", "Recoger linterna");
            AddReveal(root, 0.55f);
            return Save(root, InteractFolder, 0, true);
        }

        /// <summary>Hoja de no adeudo (A4) apoyada sobre una superficie. Brilla en verde solo con la cámara activa.</summary>
        static GameObject ItemSheet(DataAssetBuilder.Data data)
        {
            var root = Empty("Item_NoAdeudo");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Sheet";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            quad.transform.localPosition = new Vector3(0f, 0.002f, 0f);
            quad.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(0.21f, 0.297f, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialFactory.Get("M_SheetNoAdeudo");
            mr.shadowCastingMode = ShadowCastingMode.Off;
            AddBox(root, new Vector3(0.26f, 0.05f, 0.34f), new Vector3(0f, 0.025f, 0f));
            var pick = root.AddComponent<PickupItem>();
            EdUtil.Set(pick, "item", data.sheet);
            EdUtil.Set(pick, "prompt", "Recoger hoja de no adeudo");
            AddReveal(root, 0.6f);
            return Save(root, InteractFolder, 0, true);
        }

        static void AddReveal(GameObject root, float auraSize)
        {
            var reveal = root.AddComponent<CameraRevealable>();
            EdUtil.Set(reveal, "auraMaterial", MaterialFactory.Get("M_CameraAura"));
            EdUtil.Set(reveal, "auraSize", auraSize);
        }

        /// <summary>
        /// Butaca de auditorio (frente +Z): bastidores laterales con reposabrazos, asiento tapizado y respaldo inclinado.
        /// Asiento a 0.50 m del suelo; los colliders cubren el cuerpo del asiento y el respaldo.
        /// </summary>
        static GameObject Seat()
        {
            var root = Empty("Seat_Auditorium");
            var t = root.transform;
            foreach (var sx in new[] { -0.235f, 0.235f })
            {
                Part(t, "Side", new Vector3(0.03f, 0.58f, 0.44f), "M_Dark", new Vector3(sx, 0f, 0.02f));
                Part(t, "Armrest", new Vector3(0.06f, 0.035f, 0.38f), "M_Dark", new Vector3(sx, 0.58f, 0.03f));
            }
            Part(t, "Cushion", new Vector3(0.43f, 0.09f, 0.44f), "M_SeatFabric", new Vector3(0f, 0.41f, 0.02f));
            Part(t, "Back", new Vector3(0.43f, 0.5f, 0.08f), "M_SeatFabric", new Vector3(0f, 0.46f, -0.2f), false, null, new Vector3(-8f, 0f, 0f));
            AddBox(root, new Vector3(0.5f, 0.5f, 0.46f), new Vector3(0f, 0.25f, 0.02f));
            AddBox(root, new Vector3(0.43f, 0.5f, 0.1f), new Vector3(0f, 0.72f, -0.21f));
            return Save(root, KitFolder, StructureFlags, true);
        }

        static GameObject Ghost()
        {
            var root = Empty("GhostPaper");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Quad";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            quad.transform.localScale = new Vector3(0.24f, 0.36f, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Get("M_GhostPaper");
            quad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return Save(root, KitFolder, 0, false);
        }

        // ---------- Jugador ----------
        static GameObject Player()
        {
            var root = new GameObject("Player");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0);
            cc.skinWidth = 0.03f; cc.stepOffset = 0.3f; cc.slopeLimit = 40f; cc.minMoveDistance = 0f;

            var camRoot = new GameObject("CameraRoot");
            camRoot.transform.SetParent(root.transform, false);
            camRoot.transform.localPosition = new Vector3(0, 1.65f, 0);

            var camGo = new GameObject("PlayerCamera") { tag = "MainCamera" };
            camGo.transform.SetParent(camRoot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            var urp = camGo.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urp.renderShadows = true;

            var flashGo = new GameObject("Flashlight");
            flashGo.transform.SetParent(camRoot.transform, false);
            flashGo.transform.localPosition = new Vector3(0.1f, -0.08f, 0.15f);
            var spot = flashGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.97f, 0.85f);
            spot.intensity = 9f; spot.range = 14f; spot.spotAngle = 58f; spot.innerSpotAngle = 24f;
            spot.shadows = LightShadows.Soft;
            spot.lightmapBakeType = LightmapBakeType.Realtime;
            spot.cookie = TextureFactory.Load("Flashlight_Cookie");
            spot.enabled = false;
            var flash = flashGo.AddComponent<Flashlight>();
            EdUtil.Set(flash, "spot", spot);

            root.AddComponent<PlayerStamina>();
            root.AddComponent<PlayerHide>();
            root.AddComponent<PlayerMotor>();
            root.AddComponent<PlayerNoise>();
            root.AddComponent<PlayerInventory>();
            root.AddComponent<HandCamera>();
            root.AddComponent<PlayerInteractor>();
            root.AddComponent<PlayerFootsteps>();
            var look = root.AddComponent<PlayerLook>();
            EdUtil.Set(look, "cameraRoot", camRoot.transform);
            EdUtil.Set(look, "playerCamera", cam);
            root.AddComponent<PlayerRoot>();

            return Save(root, PlayerFolder, 0, false);
        }

        // ---------- Profesor hostil (modelo provisional low-poly, ~2.35 m, proporciones distorsionadas) ----------
        static GameObject Teacher()
        {
            var root = new GameObject("Teacher_Hostile");
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f; agent.height = 2.3f; agent.speed = 1.2f; agent.acceleration = 10f; agent.angularSpeed = 220f;
            agent.stoppingDistance = 0.1f; agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            var visual = Empty("Visual");
            visual.transform.SetParent(root.transform, false);

            var legL = Pivot(visual.transform, "LegL", new Vector3(-0.1f, 1.0f, 0));
            var legR = Pivot(visual.transform, "LegR", new Vector3(0.1f, 1.0f, 0));
            foreach (var leg in new[] { legL, legR })
            {
                Part(leg, "Leg", new Vector3(0.14f, 0.95f, 0.16f), "M_TeacherPants", new Vector3(0, -1.0f, 0));
                Part(leg, "Shoe", new Vector3(0.15f, 0.07f, 0.28f), "M_Dark", new Vector3(0, -1.0f, 0.05f));
            }

            var torso = Pivot(visual.transform, "Torso", new Vector3(0, 1.0f, 0));
            Part(torso, "Chest", new Vector3(0.42f, 0.85f, 0.22f), "M_TeacherSweater", Vector3.zero);
            Part(torso, "Collar", new Vector3(0.2f, 0.06f, 0.2f), "M_TeacherShirt", new Vector3(0, 0.83f, 0));

            var armL = Pivot(torso, "ArmL", new Vector3(-0.28f, 0.8f, 0));
            var armR = Pivot(torso, "ArmR", new Vector3(0.28f, 0.8f, 0));
            foreach (var arm in new[] { armL, armR })
            {
                Part(arm, "Arm", new Vector3(0.08f, 1.15f, 0.08f), "M_TeacherSweater", new Vector3(0, -1.15f, 0));
                Part(arm, "Hand", new Vector3(0.09f, 0.2f, 0.06f), "M_TeacherSkin", new Vector3(0, -1.35f, 0));
            }

            var neck = Pivot(torso, "Neck", new Vector3(0, 0.85f, 0));
            Part(neck, "NeckMesh", new Vector3(0.08f, 0.3f, 0.08f), "M_TeacherSkin", Vector3.zero);
            Part(neck, "Head", new Vector3(0.17f, 0.26f, 0.2f), "M_TeacherSkin", new Vector3(0, 0.3f, 0));

            var eyes = Empty("Eyes");
            eyes.transform.SetParent(root.transform, false);
            eyes.transform.localPosition = new Vector3(0, 2.2f, 0.12f);

            var tv = visual.AddComponent<TeacherVisual>();
            EdUtil.Set(tv, "leftArm", armL); EdUtil.Set(tv, "rightArm", armR);
            EdUtil.Set(tv, "leftLeg", legL); EdUtil.Set(tv, "rightLeg", legR);
            EdUtil.Set(tv, "neck", neck); EdUtil.Set(tv, "torso", torso);

            var ai = root.AddComponent<TeacherAI>();
            EdUtil.Set(ai, "eyes", eyes.transform);

            return Save(root, EnemyFolder, 0, false);
        }

        static Transform Pivot(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }
    }
}
