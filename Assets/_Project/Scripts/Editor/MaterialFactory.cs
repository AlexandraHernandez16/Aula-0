using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aula0.EditorTools
{
    /// <summary>Materiales PBR URP/Lit del juego (albedo + normal + metálico/rugosidad), con GPU Instancing.</summary>
    public static class MaterialFactory
    {
        const string Env = EdUtil.Root + "/Art/Materials/Environment";
        const string Props = EdUtil.Root + "/Art/Materials/Props";
        const string Chars = EdUtil.Root + "/Art/Materials/Characters";

        public static Material Get(string name)
        {
            if (name == "M_Glass") name = "M_GlassClear";
            foreach (var folder in new[] { Env, Props, Chars })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(folder + "/" + name + ".mat");
                if (m != null) return m;
            }
            Debug.LogError("[MaterialFactory] Material no encontrado: " + name);
            return null;
        }

        public static void CreateAll()
        {
            EdUtil.EnsureFolder(Env); EdUtil.EnsureFolder(Props); EdUtil.EnsureFolder(Chars);
            var T = (System.Func<string, Texture2D>)TextureFactory.Load;

            // Entorno (colores desaturados + terracota)
            Lit(Env, "M_FloorMarble", Color.white, T("Floor_Marble_Albedo"), T("Floor_Marble_Normal"), T("Floor_Marble_MS"), 1f, 0f, 0.6f);
            Lit(Env, "M_FloorCarpet", Color.white, T("Carpet_Albedo"), T("Carpet_Normal"), null, 0.03f, 0f, 0.8f);
            Lit(Env, "M_FloorTile", Color.white, T("TileBath_Albedo"), T("TileBath_Normal"), null, 0.55f, 0f, 0.6f);
            Lit(Env, "M_WallWhite", Color.white, T("Wall_Plaster_Albedo"), T("Wall_Plaster_Normal"), null, 0.08f, 0f, 0.5f);
            Lit(Env, "M_Terracotta", Color.white, T("Terracotta_Albedo"), T("Terracotta_Normal"), null, 0.25f, 0f, 0.8f);
            Lit(Env, "M_MetalCream", Color.white, T("MetalCream_Albedo"), T("MetalCream_Normal"), T("MetalCream_MS"), 1f, 0f, 0.5f);
            Lit(Env, "M_Ceiling", Color.white, T("Ceiling_Tile_Albedo"), T("Ceiling_Tile_Normal"), null, 0.05f, 0f, 0.6f);
            // Mesas y escritorios: color naranja LISO (sin textura), como en el modelo de referencia.
            Lit(Env, "M_Wood", new Color(0.62f, 0.40f, 0.20f), null, null, null, 0.3f, 0f, 1f);
            Lit(Env, "M_CounterTop", new Color(0.80f, 0.78f, 0.70f), null, null, null, 0.35f, 0f, 1f);
            Lit(Env, "M_Porcelain", new Color(0.82f, 0.82f, 0.78f), null, null, null, 0.65f, 0f, 1f);
            Lit(Env, "M_Mirror", new Color(0.35f, 0.42f, 0.42f), null, null, null, 0.97f, 0.6f, 1f);
            Lit(Env, "M_ScreenWhite", new Color(0.62f, 0.64f, 0.62f), null, null, null, 0.3f, 0f, 1f);
            Lit(Env, "M_BooksA", Color.white, T("Books_A_Albedo"), null, null, 0.15f, 0f, 1f);
            Lit(Env, "M_BooksB", Color.white, T("Books_B_Albedo"), null, null, 0.15f, 0f, 1f);
            Lit(Env, "M_GlassDark", new Color(0.008f, 0.012f, 0.018f), null, null, null, 0.95f, 0f, 1f);
            var clear = Lit(Env, "M_GlassClear", new Color(0.55f, 0.65f, 0.62f, 0.13f), null, null, null, 0.92f, 0f, 1f);
            SetTransparent(clear);
            var plafon = Lit(Env, "M_Plafon", new Color(0.85f, 0.92f, 0.8f), null, null, null, 0.4f, 0f, 1f);
            SetEmission(plafon, new Color(0.82f, 1f, 0.7f) * 1.6f);
            Lit(Env, "M_PlafonDead", new Color(0.55f, 0.57f, 0.52f), null, null, null, 0.3f, 0f, 1f);
            Lit(Env, "M_SignRed", new Color(0.50f, 0.07f, 0.08f), null, null, null, 0.35f, 0f, 1f);
            Lit(Env, "M_SignPlate", new Color(0.78f, 0.76f, 0.66f), null, null, null, 0.2f, 0f, 1f);
            Lit(Env, "M_Dark", new Color(0.06f, 0.06f, 0.065f), null, null, null, 0.3f, 0f, 1f);

            // Props
            Lit(Props, "M_ChairPlastic", new Color(0.07f, 0.07f, 0.08f), null, null, null, 0.35f, 0f, 1f);
            Lit(Props, "M_LeatherWine", new Color(0.24f, 0.04f, 0.07f), null, null, null, 0.5f, 0f, 1f);
            Lit(Props, "M_DoorWood", new Color(0.30f, 0.20f, 0.12f), T("Wood_Albedo"), T("Wood_Normal"), null, 0.3f, 0f, 0.4f);
            Lit(Props, "M_LockerGray", new Color(0.36f, 0.40f, 0.36f), null, null, null, 0.5f, 0.5f, 1f);
            Lit(Props, "M_CartMetal", new Color(0.55f, 0.56f, 0.54f), null, null, null, 0.55f, 0.7f, 1f);
            Lit(Props, "M_ComputerBody", new Color(0.55f, 0.56f, 0.53f), null, null, null, 0.4f, 0f, 1f);
            var screen = Lit(Props, "M_ScreenOn", new Color(0.02f, 0.03f, 0.03f), null, null, null, 0.8f, 0f, 1f);
            SetEmission(screen, new Color(0.15f, 0.55f, 0.5f) * 0.6f);
            Lit(Props, "M_ScreenOff", new Color(0.015f, 0.018f, 0.02f), null, null, null, 0.9f, 0f, 1f);
            Lit(Props, "M_Paper", new Color(0.82f, 0.80f, 0.70f), null, null, null, 0.1f, 0f, 1f);
            Lit(Props, "M_PlantGreen", new Color(0.17f, 0.40f, 0.13f), null, null, null, 0.2f, 0f, 1f);
            Lit(Props, "M_PlantLeaf", new Color(0.30f, 0.58f, 0.20f), null, null, null, 0.45f, 0f, 1f);
            Lit(Props, "M_PlantLeafDark", new Color(0.16f, 0.38f, 0.12f), null, null, null, 0.4f, 0f, 1f);
            Lit(Props, "M_PlantStem", new Color(0.22f, 0.34f, 0.12f), null, null, null, 0.25f, 0f, 1f);
            Lit(Props, "M_Soil", new Color(0.12f, 0.08f, 0.05f), null, null, null, 0.05f, 0f, 1f);
            Lit(Props, "M_Pot", new Color(0.32f, 0.17f, 0.10f), null, null, null, 0.2f, 0f, 1f);
            Lit(Props, "M_ClockFace", new Color(0.75f, 0.74f, 0.68f), null, null, null, 0.3f, 0f, 1f);
            var ghost = Lit(Props, "M_GhostPaper", Color.white, TextureFactory.Load("Ghost_Paper"), null, null, 0.05f, 0f, 1f);
            SetAlphaClip(ghost);

            // Exterior nocturno visto a través de las ventanas.
            var sky = Lit(Env, "M_NightSky", new Color(0.01f, 0.015f, 0.03f), null, null, null, 0f, 0f, 1f);
            SetEmission(sky, new Color(0.035f, 0.065f, 0.15f));
            var moon = Lit(Env, "M_Moon", new Color(0.8f, 0.85f, 0.95f), null, null, null, 0f, 0f, 1f);
            SetEmission(moon, new Color(0.75f, 0.85f, 1.0f) * 2.2f);

            // Objetos de la misión (cámara de mano, linterna, hoja de no adeudo) y butacas del auditorio.
            Lit(Props, "M_CameraBody", new Color(0.05f, 0.05f, 0.056f), null, null, null, 0.45f, 0.2f, 1f);
            Lit(Props, "M_Lens", new Color(0.015f, 0.025f, 0.045f), null, null, null, 0.97f, 0f, 1f);
            var led = Lit(Props, "M_RecLed", new Color(0.6f, 0.04f, 0.04f), null, null, null, 0.5f, 0f, 1f);
            SetEmission(led, new Color(1.6f, 0.08f, 0.08f));
            Lit(Props, "M_FlashMetal", new Color(0.30f, 0.32f, 0.34f), null, null, null, 0.6f, 0.85f, 1f);
            Lit(Props, "M_FlashRubber", new Color(0.05f, 0.05f, 0.05f), null, null, null, 0.2f, 0f, 1f);
            Lit(Props, "M_SheetNoAdeudo", Color.white, TextureFactory.Load("NoAdeudo_Sheet"), null, null, 0.1f, 0f, 1f);
            Lit(Props, "M_SeatFabric", new Color(0.32f, 0.07f, 0.09f), null, null, null, 0.22f, 0f, 1f);

            string auraPath = Props + "/M_CameraAura.mat";
            var auraShader = Shader.Find("Aula0/CameraAura");
            if (auraShader == null) Debug.LogError("[MaterialFactory] No se encontró el shader Aula0/CameraAura.");
            else
            {
                var aura = AssetDatabase.LoadAssetAtPath<Material>(auraPath);
                if (aura == null) { aura = new Material(auraShader); AssetDatabase.CreateAsset(aura, auraPath); }
                aura.shader = auraShader;
                aura.SetTexture("_MainTex", TextureFactory.Load("Aura_Radial"));
                aura.SetColor("_Tint", new Color(0.4f, 1f, 0.75f, 1f));
                EditorUtility.SetDirty(aura);
            }

            var sheet = Lit(Props, "M_PaperSheet", Color.white, TextureFactory.Load("Decal_Paper"), null, null, 0.05f, 0f, 1f);
            SetAlphaClip(sheet);

            // Personajes (profesor)
            Lit(Chars, "M_TeacherSweater", new Color(0.20f, 0.23f, 0.19f), null, null, null, 0.1f, 0f, 1f);
            Lit(Chars, "M_TeacherPants", new Color(0.10f, 0.10f, 0.12f), null, null, null, 0.1f, 0f, 1f);
            Lit(Chars, "M_TeacherSkin", new Color(0.52f, 0.49f, 0.44f), null, null, null, 0.15f, 0f, 1f);
            Lit(Chars, "M_TeacherShirt", new Color(0.60f, 0.60f, 0.55f), null, null, null, 0.1f, 0f, 1f);

            // Material de los rótulos 3D: shader con prueba de profundidad; el atlas de la fuente se enlaza en ejecución (SignTextBinder).
            string signPath = Props + "/M_SignText.mat";
            var sign = AssetDatabase.LoadAssetAtPath<Material>(signPath);
            var signShader = Shader.Find("Aula0/WorldText");
            if (signShader == null) Debug.LogError("[MaterialFactory] No se encontró el shader Aula0/WorldText.");
            else
            {
                if (sign == null) { sign = new Material(signShader); AssetDatabase.CreateAsset(sign, signPath); }
                sign.shader = signShader;
                var signFont = AssetDatabase.LoadAssetAtPath<Font>(EdUtil.Root + "/Resources/Fonts/LM_SansDemiCond.otf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                sign.mainTexture = signFont.material.mainTexture;
                EditorUtility.SetDirty(sign);
            }

            AssetDatabase.SaveAssets();
        }

        static Material Lit(string folder, string name, Color color, Texture2D albedo, Texture2D normal, Texture2D ms, float smoothness, float metallic, float bumpScale)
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
            m.SetFloat("_Metallic", metallic);

            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", bumpScale);
            SetKeyword(m, "_NORMALMAP", normal != null);

            m.SetTexture("_MetallicGlossMap", ms);
            SetKeyword(m, "_METALLICSPECGLOSSMAP", ms != null);

            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void SetKeyword(Material m, string keyword, bool on)
        {
            if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
        }

        static void SetEmission(Material m, Color hdr)
        {
            m.SetColor("_EmissionColor", hdr);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            EditorUtility.SetDirty(m);
        }

        static void SetTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(m);
        }

        static void SetAlphaClip(Material m)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.SetFloat("_Cull", 0f); // doble cara
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
        }
    }
}
