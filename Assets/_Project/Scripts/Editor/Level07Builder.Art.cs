using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Nivel 7 — texturas procedurales, materiales y audio sintetizado. Todo con prefijo L07_ en carpetas propias
    /// (Art/Textures/Level07, Art/Materials/Level07, Audio/Level07) para no chocar con los demás niveles.
    /// </summary>
    public static partial class Level07Builder
    {
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> Texs = new Dictionary<string, Texture2D>();

        static Material M(string name)
        {
            if (Mats.TryGetValue(name, out var m) && m != null) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>(MatFolder + "/" + name + ".mat");
            if (m == null) throw new Exception("Falta el material " + name);
            Mats[name] = m;
            return m;
        }

        // =====================================================================================================
        // Texturas
        // =====================================================================================================
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1274126177;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        /// <summary>Ruido de valor periódico (repite cada "period" celdas): sirve para texturas que se repiten sin costuras.</summary>
        static float TileNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
            int Wrap(int a) => ((a % period) + period) % period;
            float a00 = Hash(Wrap(x0), Wrap(y0), seed), a10 = Hash(Wrap(x0 + 1), Wrap(y0), seed);
            float a01 = Hash(Wrap(x0), Wrap(y0 + 1), seed), a11 = Hash(Wrap(x0 + 1), Wrap(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a00, a10, sx), Mathf.Lerp(a01, a11, sx), sy);
        }

        static float Fbm(float u, float v, int baseCells, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int cells = baseCells;
            for (int o = 0; o < octaves; o++)
            {
                sum += TileNoise(u * cells, v * cells, cells, seed + o * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                cells *= 2;
            }
            return sum / norm;
        }

        static Color32 C32(Color c) => new Color32((byte)Mathf.Clamp(c.r * 255f, 0, 255), (byte)Mathf.Clamp(c.g * 255f, 0, 255), (byte)Mathf.Clamp(c.b * 255f, 0, 255), (byte)Mathf.Clamp(c.a * 255f, 0, 255));

        static Texture2D WriteTex(string name, int w, int h, Func<int, int, Color> pixel, bool sRGB = true, bool normalMap = false, bool alpha = false, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            EdUtil.EnsureFolder(TexFolder);
            string path = TexFolder + "/" + name + ".png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = C32(pixel(x, y));
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = sRGB && !normalMap;
            imp.alphaIsTransparency = alpha;
            imp.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.wrapMode = wrap;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
            var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Texs[name] = t2;
            return t2;
        }

        static void BuildTextures()
        {
            const int A = 512;
            // Asfalto: base oscura, agregado fino, manchas grandes, zonas pulidas por el uso (más lisas, como húmedas).
            // El relieve usa ruido suave (no un valor al azar por píxel): con ruido por píxel el asfalto brillaba como escarcha.
            Func<int, int, float> asphaltH = (x, y) => Fbm(x / (float)A, y / (float)A, 48, 3, 11) * 0.75f + Fbm(x / (float)A, y / (float)A, 10, 3, 12) * 0.25f;
            WriteTex("L07_Asphalt_Albedo", A, A, (x, y) =>
            {
                float u = x / (float)A, v = y / (float)A;
                float big = Fbm(u, v, 3, 3, 5);
                float grain = Fbm(u, v, 64, 2, 7);
                float stones = Hash(x / 3, y / 3, 9) > 0.95f ? 0.04f : 0f;
                float patch = Mathf.SmoothStep(0.6f, 0.66f, Fbm(u + 0.7f, v, 2, 3, 15)) * -0.025f; // parches de reparación
                float g = 0.1f + (big - 0.5f) * 0.05f + (grain - 0.5f) * 0.035f + stones + patch;
                return new Color(g * 0.97f, g * 0.98f, g * 1.04f, 1f);
            });
            WriteTex("L07_Asphalt_MS", A, A, (x, y) =>
            {
                float u = x / (float)A, v = y / (float)A;
                float wet = Mathf.SmoothStep(0.55f, 0.72f, Fbm(u + 0.3f, v, 4, 3, 21));
                float s = 0.16f + wet * 0.42f + (Fbm(u, v, 32, 2, 13) - 0.5f) * 0.06f;
                return new Color(0f, 0f, 0f, s);
            }, false);
            WriteTex("L07_Asphalt_Normal", A, A, (x, y) =>
            {
                float c = asphaltH(x, y), r = asphaltH((x + 1) % A, y), u = asphaltH(x, (y + 1) % A);
                var n = new Vector3((c - r) * 3f, (c - u) * 3f, 1f).normalized;
                return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }, false, true);

            // Pintura de cajones desgastada (alfa recortado).
            WriteTex("L07_Paint", 256, 64, (x, y) =>
            {
                float wear = Fbm(x / 256f, y / 64f, 6, 4, 31) + Hash(x, y, 2) * 0.25f;
                return new Color(1f, 1f, 1f, wear > 0.52f ? 1f : 0f);
            }, true, false, true);
            WriteTex("L07_Crack", 256, 256, (x, y) =>
            {
                float u = x / 256f, v = y / 256f;
                float n = Fbm(u, v, 4, 4, 41);
                float line = Mathf.Abs(n - 0.5f);
                float n2 = Mathf.Abs(Fbm(u + 0.2f, v, 7, 3, 43) - 0.5f);
                bool crack = line < 0.012f || (n2 < 0.008f && Fbm(u, v, 2, 2, 45) > 0.55f);
                return new Color(0.02f, 0.02f, 0.025f, crack ? 1f : 0f);
            }, true, false, true);
            WriteTex("L07_Oil", 128, 128, (x, y) =>
            {
                float dx = x / 64f - 1f, dy = y / 64f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) + (Fbm(x / 128f, y / 128f, 4, 3, 51) - 0.5f) * 0.5f;
                return new Color(0.01f, 0.012f, 0.015f, d < 0.75f && Hash(x, y, 4) > d * 0.6f ? 1f : 0f);
            }, true, false, true, TextureWrapMode.Clamp);
            WriteTex("L07_Grass", 256, 256, (x, y) =>
            {
                float u = x / 256f, v = y / 256f;
                float n = Fbm(u, v, 8, 4, 61);
                float blade = Hash(x, y, 62);
                float g = 0.5f + (n - 0.5f) * 0.6f + (blade - 0.5f) * 0.35f;
                return new Color(0.11f * g, 0.2f * g + 0.02f, 0.1f * g, 1f);
            });
            WriteTex("L07_Concrete", 256, 256, (x, y) =>
            {
                float u = x / 256f, v = y / 256f;
                float n = Fbm(u, v, 6, 4, 71) * 0.7f + Hash(x, y, 72) * 0.3f;
                bool joint = x % 128 < 2 || y % 128 < 2;
                float g = joint ? 0.33f : 0.52f + (n - 0.5f) * 0.12f;
                return new Color(g, g * 0.99f, g * 0.97f, 1f);
            });
            WriteTex("L07_Frond", 128, 256, (x, y) =>
            {
                float u = x / 127f - 0.5f, v = y / 255f;
                float rib = Mathf.Abs(u) < 0.03f ? 1f : 0f;
                // Folíolos diagonales desde el raquis hacia los bordes.
                float diag = Mathf.Repeat(v * 22f - Mathf.Abs(u) * 3.2f, 1f);
                bool leaf = diag < 0.55f && Mathf.Abs(u) < 0.48f * (1f - v * 0.25f);
                float shade = 0.8f + Hash(x / 3, y / 7, 81) * 0.3f;
                return new Color(0.28f * shade, 0.42f * shade, 0.2f * shade, (leaf || rib > 0f) ? 1f : 0f);
            }, true, false, true);
            WriteTex("L07_Bark", 128, 256, (x, y) =>
            {
                float ring = Mathf.Repeat(y / 256f * 18f, 1f) < 0.18f ? 0.65f : 1f;
                float n = 0.8f + Hash(x / 2, y, 91) * 0.3f;
                return new Color(0.33f * ring * n, 0.27f * ring * n, 0.21f * ring * n, 1f);
            });
            // Halo radial: núcleo intenso y resplandor amplio (la luz dispersa en la niebla).
            WriteTex("L07_Radial", 128, 128, (x, y) =>
            {
                float dx = x / 63.5f - 1f, dy = y / 63.5f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(Mathf.Exp(-d * d * 18f) * 0.9f + Mathf.Pow(Mathf.Clamp01(1f - d), 2.4f) * 0.35f);
                return new Color(1f, 1f, 1f, a);
            }, true, false, true, TextureWrapMode.Clamp);
            WriteTex("L07_Noise", 256, 256, (x, y) =>
            {
                float n = Fbm(x / 256f, y / 256f, 4, 5, 101);
                return new Color(n, n, n, 1f);
            }, false);
            WriteTex("L07_Static", 256, 144, (x, y) =>
            {
                float n = Hash(x, y, 111);
                float line = Hash(0, y, 112) > 0.92f ? 0.5f : 0f;
                float g = Mathf.Clamp01(n * 0.8f + line);
                return new Color(g, g * 0.95f, g * 0.95f, 0.6f + n * 0.4f);
            }, true, false, true);
            WriteTex("L07_Fence", 128, 128, (x, y) =>
            {
                // Malla ciclónica: rombos de alambre.
                float u = x / 128f * 6f, v = y / 128f * 6f;
                float a = Mathf.Abs(Mathf.Repeat(u + v, 1f) - 0.5f), b = Mathf.Abs(Mathf.Repeat(u - v, 1f) - 0.5f);
                bool wire = a > 0.44f || b > 0.44f;
                return new Color(0.6f, 0.62f, 0.62f, wire ? 1f : 0f);
            }, true, false, true);
            WriteTex("L07_Plate", 128, 48, (x, y) =>
            {
                if (y > 38) return new Color(0.15f, 0.28f, 0.55f, 1f);
                bool glyph = y > 10 && y < 32 && x > 10 && x < 118 && (x / 9) % 2 == 0 && Hash(x / 9, y / 5, 121) > 0.3f;
                return glyph ? new Color(0.08f, 0.08f, 0.1f, 1f) : new Color(0.86f, 0.86f, 0.82f, 1f);
            });
            WriteTex("L07_Barrier", 256, 32, (x, y) =>
            {
                bool red = (x / 32) % 2 == 0;
                return red ? new Color(0.65f, 0.06f, 0.05f, 1f) : new Color(0.9f, 0.9f, 0.86f, 1f);
            });
            BuildCampusTextures();
            WriteTex("L07_Windows", 256, 256, (x, y) =>
            {
                int cx = x / 16, cy = y / 32;
                bool frame = x % 16 < 4 || y % 32 < 10;
                bool lit = !frame && Hash(cx, cy, 131) > 0.9f;
                return new Color(1f, 1f, 1f, lit ? 1f : 0f);
            }, true, false, true);
        }

        // =====================================================================================================
        // Materiales
        // =====================================================================================================
        static Material Lit(string name, Color color, float smooth, float metal = 0f, string albedo = null, string normal = null, string ms = null, float bump = 1f)
        {
            EdUtil.EnsureFolder(MatFolder);
            string path = MatFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", albedo != null ? Texs[albedo] : null);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetTexture("_BumpMap", normal != null ? Texs[normal] : null);
            m.SetFloat("_BumpScale", bump);
            if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", ms != null ? Texs[ms] : null);
            if (ms != null) m.EnableKeyword("_METALLICSPECGLOSSMAP"); else m.DisableKeyword("_METALLICSPECGLOSSMAP");
            m.SetColor("_EmissionColor", Color.black);
            m.DisableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            // Opaco por defecto (por si el asset existía con otra configuración).
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_Cull", 2f);
            m.renderQueue = -1;
            m.SetShaderPassEnabled("ShadowCaster", true);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        static Material Emissive(Material m, Color hdr, bool bakedEmissive = true)
        {
            m.SetColor("_EmissionColor", hdr);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = bakedEmissive ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material AlphaClip(Material m, float cutoff = 0.5f, bool doubleSided = true)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_Cull", doubleSided ? 0f : 2f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Transparent(Material m)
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
            return m;
        }

        static Material Custom(string name, string shaderName)
        {
            EdUtil.EnsureFolder(MatFolder);
            string path = MatFolder + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new Exception("No se encontró el shader " + shaderName + " (¿no compiló?).");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.enableInstancing = false;
            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        // Paleta de la hora azul (lineal ≈ sRGB de los Color): cielo y niebla comparten el color del horizonte.
        static readonly Color SkyZenith = new Color(0.02f, 0.045f, 0.15f);
        static readonly Color SkyMid = new Color(0.055f, 0.12f, 0.31f);
        static readonly Color SkyHorizon = new Color(0.16f, 0.25f, 0.45f);
        static readonly Color FogColor = new Color(0.14f, 0.215f, 0.39f);
        static readonly Color WarmWhite = new Color(1f, 0.86f, 0.68f);

        static readonly string[] PaintNames = { "White", "Silver", "Gray", "Black", "Red", "Blue", "Beige", "Green", "Yellow", "ElectricBlue", "Lime" };

        static void BuildMaterials()
        {
            // _Smoothness escala el brillo del mapa: sin luz horneada, a 1 el asfalto parecía mojado bajo los faros y las luminarias.
            Lit("M_L07_Asphalt", Color.white, 0.45f, 0f, "L07_Asphalt_Albedo", "L07_Asphalt_Normal", "L07_Asphalt_MS", 0.3f);
            AlphaClip(Lit("M_L07_Paint", new Color(0.78f, 0.78f, 0.74f), 0.3f, 0f, "L07_Paint"), 0.5f, false);
            AlphaClip(Lit("M_L07_PaintYellow", new Color(0.72f, 0.56f, 0.12f), 0.3f, 0f, "L07_Paint"), 0.5f, false);
            AlphaClip(Lit("M_L07_Crack", Color.white, 0.2f, 0f, "L07_Crack"), 0.5f, false);
            AlphaClip(Lit("M_L07_Oil", Color.white, 0.85f, 0f, "L07_Oil"), 0.5f, false);
            Lit("M_L07_Grass", Color.white, 0.12f, 0f, "L07_Grass");
            Lit("M_L07_Concrete", Color.white, 0.18f, 0f, "L07_Concrete");
            Lit("M_L07_Curb", new Color(0.82f, 0.82f, 0.8f), 0.2f, 0f, "L07_Concrete");
            Lit("M_L07_RedUtez", new Color(0.52f, 0.07f, 0.06f), 0.28f);
            Lit("M_L07_RedFaded", new Color(0.36f, 0.09f, 0.08f), 0.15f);
            Lit("M_L07_DarkSoil", new Color(0.06f, 0.05f, 0.04f), 0.05f);

            // Los tres últimos son los colores característicos de los modelos con identidad (amarillo, azul eléctrico y verde lima).
            var paints = new[] { new Color(0.74f, 0.75f, 0.74f), new Color(0.5f, 0.52f, 0.55f), new Color(0.26f, 0.27f, 0.29f), new Color(0.035f, 0.035f, 0.04f),
                                 new Color(0.4f, 0.05f, 0.05f), new Color(0.1f, 0.17f, 0.32f), new Color(0.55f, 0.5f, 0.4f), new Color(0.13f, 0.22f, 0.18f),
                                 new Color(0.9f, 0.62f, 0.02f), new Color(0.03f, 0.24f, 0.66f), new Color(0.5f, 0.78f, 0.04f) };
            for (int i = 0; i < PaintNames.Length; i++) Lit("M_L07_Paint_" + PaintNames[i], paints[i], 0.72f, i == 1 ? 0.55f : 0.1f);
            Lit("M_L07_Unloaded", new Color(0.5f, 0.5f, 0.5f), 0f);
            Lit("M_L07_CarGlass", new Color(0.015f, 0.022f, 0.035f), 0.95f);
            Emissive(Lit("M_L07_CarGlassLit", new Color(0.05f, 0.04f, 0.03f), 0.9f), new Color(0.45f, 0.32f, 0.18f));
            Lit("M_L07_CarTrim", new Color(0.035f, 0.035f, 0.04f), 0.35f);
            Lit("M_L07_Tire", new Color(0.03f, 0.03f, 0.032f), 0.2f);
            Lit("M_L07_Rim", new Color(0.42f, 0.43f, 0.45f), 0.75f, 0.8f);
            Lit("M_L07_HeadOff", new Color(0.55f, 0.57f, 0.56f), 0.92f, 0.2f);
            Emissive(Lit("M_L07_HeadOn", new Color(0.95f, 0.92f, 0.85f), 0.9f), new Color(1f, 0.93f, 0.78f) * 2.2f, false);
            Lit("M_L07_TailOff", new Color(0.22f, 0.025f, 0.025f), 0.85f);
            Emissive(Lit("M_L07_TailOn", new Color(0.45f, 0.04f, 0.03f), 0.85f), new Color(1f, 0.05f, 0.03f) * 4f);
            Lit("M_L07_Plate", Color.white, 0.4f, 0f, "L07_Plate");
            Lit("M_L07_Void", new Color(0.006f, 0.006f, 0.008f), 0f);

            Lit("M_L07_Bark", Color.white, 0.1f, 0f, "L07_Bark");
            AlphaClip(Lit("M_L07_Frond", Color.white, 0.25f, 0f, "L07_Frond"), 0.45f);
            AlphaClip(Lit("M_L07_DryFrond", new Color(1.5f, 0.95f, 0.6f), 0.1f, 0f, "L07_Frond"), 0.45f);

            Lit("M_L07_Pole", new Color(0.38f, 0.4f, 0.41f), 0.45f, 0.6f);
            Lit("M_L07_Housing", new Color(0.06f, 0.065f, 0.07f), 0.4f, 0.3f);
            // Difusor de las luminarias de calle (el nombre es histórico: ahora son LED blancas, como en la universidad).
            Emissive(Lit("M_L07_SodiumLens", new Color(0.9f, 0.94f, 1f), 0.8f), StreetLed * 5f);
            Lit("M_L07_SodiumLensOff", new Color(0.22f, 0.23f, 0.24f), 0.8f);
            Lit("M_L07_PathPole", new Color(0.72f, 0.73f, 0.72f), 0.45f, 0.2f);
            Lit("M_L07_PathCap", new Color(0.07f, 0.07f, 0.075f), 0.4f);
            Emissive(Lit("M_L07_PathGlobe", new Color(0.95f, 0.94f, 0.9f), 0.5f), GlobeWhite * 3.4f);
            Lit("M_L07_PathGlobeOff", new Color(0.4f, 0.41f, 0.42f), 0.5f);
            Emissive(Lit("M_L07_LampFlicker", new Color(0.95f, 0.92f, 0.86f), 0.5f), WarmWhite * 3.2f, false);

            Lit("M_L07_Water", new Color(0.02f, 0.06f, 0.12f), 0.96f);
            Emissive(Transparent(Lit("M_L07_FrozenJet", new Color(0.8f, 0.7f, 0.6f, 0.38f), 0.95f)), new Color(1f, 0.5f, 0.2f) * 0.55f, false);
            Emissive(Lit("M_L07_WaterLit", new Color(0.03f, 0.05f, 0.08f), 0.96f), new Color(1f, 0.48f, 0.2f) * 0.16f);
            Lit("M_L07_BasinDry", new Color(0.24f, 0.23f, 0.2f), 0.08f, 0f, "L07_Concrete");

            AlphaClip(Lit("M_L07_Fence", Color.white, 0.5f, 0.6f, "L07_Fence"), 0.5f);
            Lit("M_L07_FencePost", new Color(0.4f, 0.41f, 0.42f), 0.5f, 0.6f);
            Lit("M_L07_BoothWall", new Color(0.7f, 0.7f, 0.68f), 0.2f, 0f, "L07_Concrete");
            Emissive(Lit("M_L07_BoothGlass", new Color(0.05f, 0.07f, 0.06f), 0.9f), new Color(0.35f, 0.5f, 0.38f) * 0.8f);
            Lit("M_L07_Barrier", Color.white, 0.4f, 0f, "L07_Barrier");
            Lit("M_L07_BarrierPost", new Color(0.7f, 0.58f, 0.1f), 0.35f);
            Emissive(Lit("M_L07_SignGreen", new Color(0.03f, 0.25f, 0.1f), 0.3f), new Color(0.08f, 0.75f, 0.3f) * 0.75f, false);
            Lit("M_L07_SignGreenOff", new Color(0.05f, 0.18f, 0.08f), 0.3f);
            Lit("M_L07_SignBlue", new Color(0.08f, 0.17f, 0.42f), 0.35f);
            Lit("M_L07_SignWhite", new Color(0.82f, 0.82f, 0.78f), 0.3f);
            Lit("M_L07_SignRed", new Color(0.55f, 0.05f, 0.05f), 0.35f);
            Lit("M_L07_SteelRed", new Color(0.45f, 0.06f, 0.05f), 0.4f, 0.3f);
            Lit("M_L07_SteelGray", new Color(0.3f, 0.31f, 0.32f), 0.4f, 0.5f);
            Lit("M_L07_Bench", new Color(0.32f, 0.21f, 0.12f), 0.25f);
            Lit("M_L07_Bush", new Color(0.06f, 0.12f, 0.07f), 0.15f);

            // Guardia corrompido.
            Lit("M_L07_GuardShirt", new Color(0.07f, 0.09f, 0.16f), 0.18f);
            Lit("M_L07_GuardPants", new Color(0.035f, 0.035f, 0.045f), 0.15f);
            Lit("M_L07_GuardSkin", new Color(0.36f, 0.39f, 0.34f), 0.2f);
            Lit("M_L07_GuardTeeth", new Color(0.62f, 0.58f, 0.42f), 0.2f);
            Lit("M_L07_GuardBlack", new Color(0.015f, 0.015f, 0.018f), 0.45f);
            Lit("M_L07_GuardBadge", new Color(0.62f, 0.5f, 0.22f), 0.7f, 0.9f);
            Lit("M_L07_GuardPatch", new Color(0.55f, 0.55f, 0.5f), 0.2f);
            Lit("M_L07_GuardRot", new Color(0.01f, 0.012f, 0.012f), 0.8f);
            Emissive(Lit("M_L07_GuardEye", new Color(0.9f, 0.92f, 0.95f), 0.9f), new Color(0.9f, 0.95f, 1f) * 2.5f, false);
            Emissive(Lit("M_L07_GuardLens", new Color(1f, 0.92f, 0.78f), 0.9f), new Color(1f, 0.86f, 0.62f) * 3f, false);
            Emissive(Lit("M_L07_GuardLed", new Color(0.3f, 0.02f, 0.02f), 0.6f), Color.black, false);
            Emissive(Lit("M_L07_ScreamerSkin", new Color(0.36f, 0.37f, 0.4f), 0.55f), new Color(0.012f, 0.014f, 0.02f), false);
            Lit("M_L07_ScreamerMouth", new Color(0.004f, 0f, 0f), 0.2f);
            Lit("M_L07_ScreamerTeeth", new Color(0.62f, 0.58f, 0.46f), 0.55f);
            Lit("M_L07_ScreamerGum", new Color(0.22f, 0.03f, 0.04f), 0.6f);

            // Shaders propios.
            var sky = Custom("M_L07_Sky", "Aula0/BlueHourSky");
            sky.SetColor("_ZenithColor", SkyZenith);
            sky.SetColor("_MidColor", SkyMid);
            sky.SetColor("_HorizonColor", SkyHorizon);
            sky.SetColor("_GroundColor", FogColor * 0.75f);
            sky.SetColor("_GlowColor", new Color(0.55f, 0.42f, 0.4f));
            sky.SetVector("_GlowDirection", new Vector4(0.35f, 0f, -1f, 0f));
            sky.SetFloat("_GlowStrength", 0.32f);
            sky.SetFloat("_HorizonSharpness", 7f);
            sky.SetFloat("_Exposure", 1f);

            var halo = Custom("M_L07_Halo", "Aula0/LightHalo");
            halo.SetTexture("_MainTex", Texs["L07_Radial"]);
            halo.SetFloat("_Intensity", 1f);
            halo.SetVector("_NearFade", new Vector4(0.4f, 3f, 0, 0));
            halo.SetVector("_FarFade", new Vector4(160f, 250f, 0, 0));
            var haloCar = Custom("M_L07_HaloCar", "Aula0/LightHalo");
            haloCar.SetTexture("_MainTex", Texs["L07_Radial"]);
            haloCar.SetVector("_NearFade", new Vector4(0.3f, 2f, 0, 0));
            haloCar.SetVector("_FarFade", new Vector4(120f, 200f, 0, 0));
            haloCar.SetFloat("_TowardCamera", 0.25f);

            var beam = Custom("M_L07_BeamHead", "Aula0/LightBeam");
            beam.SetColor("_Color", new Color(1f, 0.92f, 0.75f, 0.04f));
            beam.SetFloat("_Falloff", 1.5f);
            beam.SetFloat("_EdgePower", 2.4f);
            var beamFl = Custom("M_L07_BeamFlashlight", "Aula0/LightBeam");
            beamFl.SetColor("_Color", new Color(1f, 0.88f, 0.66f, 0.16f));
            beamFl.SetFloat("_Falloff", 1.3f);
            beamFl.SetFloat("_EdgePower", 2.0f);

            // Charco de luz de las luminarias (aditivo) y sombra difusa bajo los autos: sin luz horneada, el suelo los necesita.
            var glow = Custom("M_L07_GroundGlow", "Aula0/GroundDecal");
            glow.SetTexture("_MainTex", Texs["L07_Radial"]);
            glow.SetFloat("_Intensity", 0.32f);
            glow.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            glow.SetFloat("_DstBlend", (float)BlendMode.One);
            glow.SetFloat("_Additive", 1f);
            var blob = Custom("M_L07_Blob", "Aula0/GroundDecal");
            blob.SetTexture("_MainTex", Texs["L07_Radial"]);
            blob.SetFloat("_Intensity", 0.85f);
            blob.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            blob.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            blob.SetFloat("_Additive", 0f);

            var mist = Custom("M_L07_Mist", "Aula0/GroundMist");
            mist.SetTexture("_NoiseTex", Texs["L07_Noise"]);
            mist.SetFloat("_Density", 1.3f);
            mist.SetFloat("_NoiseScale", 0.06f);
            mist.SetVector("_Drift", new Vector4(0.6f, 0.25f, 0.012f, 0f));
            mist.SetFloat("_HeightPower", 1.6f);
            mist.SetFloat("_Softness", 0.8f);
            mist.SetVector("_NearFade", new Vector4(1.5f, 7f, 0, 0));
            mist.SetVector("_FarFade", new Vector4(55f, 95f, 0, 0));

            var sil = Custom("M_L07_Silhouette", "Aula0/FarSilhouette");
            sil.SetColor("_Color", new Color(0.035f, 0.05f, 0.1f));
            sil.SetColor("_HazeColor", SkyHorizon);
            sil.SetFloat("_Haze", 0.58f);
            sil.SetTexture("_WindowTex", Texs["L07_Windows"]);
            // Las cajas tienen UV en múltiplos de 6 m: una repetición de la textura cada ~24 m (ventanas de ~1.5 m, pisos de ~2.6 m).
            sil.SetTextureScale("_WindowTex", new Vector2(0.25f, 0.35f));
            sil.SetColor("_WindowColor", new Color(1f, 0.78f, 0.5f));
            sil.SetFloat("_WindowStrength", 0.4f);

            BuildCampusMaterials();
            AssetDatabase.SaveAssets();
            Report.Add("Materiales del Nivel 7: " + Mats.Count + " (Art/Materials/Level07).");
        }

        // =====================================================================================================
        // Audio sintetizado (sin música ni voces)
        // =====================================================================================================
        const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

        static AudioClip[] ClipSet(params string[] names)
        {
            var list = new List<AudioClip>();
            foreach (var n in names) if (Clips.TryGetValue(n, out var c) && c != null) list.Add(c);
            return list.ToArray();
        }

        static void WriteClip(string name, float[] samples, bool loop = false)
        {
            EdUtil.EnsureFolder(AudioFolder);
            string path = AudioFolder + "/" + name + ".wav";
            string full = Path.Combine(Directory.GetCurrentDirectory(), path);
            using (var fs = new FileStream(full, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataBytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' }); w.Write(16);
                w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(dataBytes);
                foreach (var s in samples) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp != null && loop)
            {
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.CompressedInMemory;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
            Clips[name] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static float Rnd(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        static float[] Normalize(float[] s, float peak)
        {
            float max = 0.0001f;
            foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float g = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= g;
            return s;
        }

        /// <summary>Hace que el final empalme con el principio (bucle sin chasquido).</summary>
        static float[] Loop(float[] s, int fade)
        {
            var o = new float[s.Length - fade];
            for (int i = 0; i < o.Length; i++) o[i] = s[i];
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                o[i] = s[i] * t + s[o.Length + i] * (1f - t);
            }
            return o;
        }

        static void BuildAudio()
        {
            // Viento lejano: ruido marrón con ráfagas lentas y un silbido apenas audible.
            {
                var r = new System.Random(701);
                int n = Rate * 14;
                var s = new float[n];
                float brown = 0f, band = 0f, band2 = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    brown = Mathf.Clamp(brown + Rnd(r) * 0.02f, -1f, 1f) * 0.998f;
                    float gust = 0.55f + 0.3f * Mathf.Sin(t * 0.43f) + 0.15f * Mathf.Sin(t * 1.27f + 1f);
                    float cutoff = 0.02f + 0.03f * gust;
                    band += (Rnd(r) - band) * cutoff;
                    band2 += (band - band2) * cutoff;
                    s[i] = brown * 0.6f + band2 * 2.2f * gust;
                }
                WriteClip("l07_wind_loop", Normalize(Loop(s, Rate), 0.7f), true);
            }
            // Drone grave (dos senoidales que baten) con ruido muy filtrado.
            {
                var r = new System.Random(702);
                int n = Rate * 12;
                var s = new float[n];
                float lp = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    lp += (Rnd(r) - lp) * 0.004f;
                    s[i] = Mathf.Sin(2f * Mathf.PI * 41f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 43.5f * t) * 0.4f + Mathf.Sin(2f * Mathf.PI * 82.3f * t) * 0.12f + lp * 3f;
                }
                WriteClip("l07_drone_loop", Normalize(Loop(s, Rate), 0.6f), true);
            }
            // Zumbido eléctrico de luminaria (120 Hz con armónicos y chisporroteo).
            {
                var r = new System.Random(703);
                int n = Rate * 4;
                var s = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float hum = (float)Math.Tanh(Mathf.Sin(2f * Mathf.PI * 120f * t) * 3f) * 0.4f + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.2f + Mathf.Sin(2f * Mathf.PI * 360f * t) * 0.08f;
                    float crackle = r.NextDouble() < 0.0006 ? Rnd(r) * 0.8f : 0f;
                    s[i] = hum * (0.85f + 0.15f * Mathf.Sin(t * 0.7f)) + crackle;
                }
                WriteClip("l07_lamp_buzz_loop", Normalize(Loop(s, Rate / 4), 0.5f), true);
            }
            // Autos lejanos que pasan por una calle que no existe.
            for (int k = 0; k < 3; k++)
            {
                var r = new System.Random(710 + k);
                float dur = 6f + k;
                int n = (int)(Rate * dur);
                var s = new float[n];
                float lp = 0f, lp2 = 0f, phase = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float x = (t / dur - 0.5f) * 2f;
                    float env = Mathf.Exp(-x * x * 4.5f);
                    lp += (Rnd(r) - lp) * 0.03f;
                    lp2 += (lp - lp2) * 0.05f;
                    float f = (70f + k * 12f) * (1.08f - 0.16f * (t / dur));
                    phase += f / Rate;
                    float engine = (Mathf.Repeat(phase, 1f) * 2f - 1f) * 0.25f;
                    s[i] = (lp2 * 6f + engine * 0.5f) * env;
                }
                WriteClip("l07_distant_car_" + (k + 1), Normalize(s, 0.8f));
            }
            // Portazos lejanos de auto.
            for (int k = 0; k < 2; k++)
            {
                var r = new System.Random(720 + k);
                int n = (int)(Rate * 1.4f);
                var s = new float[n];
                var echo = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float thump = Mathf.Sin(2f * Mathf.PI * (62f + k * 9f) * t) * Mathf.Exp(-t * 18f);
                    float burst = i < 1800 ? Rnd(r) * (1f - i / 1800f) * 0.5f : 0f;
                    float latch = Mathf.Abs(t - 0.04f) < 0.004f ? Rnd(r) * 0.6f : 0f;
                    s[i] = thump + burst + latch;
                }
                int d = (int)(Rate * 0.19f);
                for (int i = 0; i < n; i++) echo[i] = s[i] + (i >= d ? echo[i - d] * 0.38f : 0f);
                WriteClip("l07_car_door_" + (k + 1), Normalize(echo, 0.75f));
            }
            // Golpes metálicos (parciales inarmónicos) y traqueteo de la malla ciclónica.
            for (int k = 0; k < 3; k++)
            {
                var r = new System.Random(730 + k);
                int n = (int)(Rate * 2.2f);
                var s = new float[n];
                float baseF = 260f + k * 85f;
                float[] ratios = { 1f, 2.76f, 5.4f, 8.93f };
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float v = 0f;
                    for (int p = 0; p < ratios.Length; p++) v += Mathf.Sin(2f * Mathf.PI * baseF * ratios[p] * t + p) * Mathf.Exp(-t * (2.2f + p * 1.8f)) / (p + 1);
                    if (k == 2) v *= 0.4f + 0.6f * (Mathf.Repeat(t * 11f, 1f) < 0.15f ? 1f : 0f) * Mathf.Exp(-t * 1.5f);
                    float hit = i < 600 ? Rnd(r) * (1f - i / 600f) : 0f;
                    s[i] = v + hit * 0.5f;
                }
                WriteClip("l07_metal_" + (k + 1), Normalize(s, 0.7f));
            }
            // Radio del guardia: pitido corto, estática con silenciador (sin voces).
            for (int k = 0; k < 3; k++)
            {
                var r = new System.Random(740 + k);
                float dur = 0.9f + k * 0.35f;
                int n = (int)(Rate * dur);
                var s = new float[n];
                float hp = 0f, lp = 0f, prev = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float w = Rnd(r);
                    hp = 0.92f * (hp + w - prev); prev = w;
                    lp += (hp - lp) * 0.35f;
                    float gate = Mathf.PerlinNoise(t * 9f, k * 3.1f) > 0.38f ? 1f : 0.15f;
                    float beep = t < 0.07f ? Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.6f : 0f;
                    float tail = t > dur - 0.12f ? Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.35f * Mathf.Clamp01((dur - t) / 0.12f) : 0f;
                    float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((dur - t) / 0.05f);
                    s[i] = ((float)Math.Tanh(lp * 2.5f) * gate * 0.7f + beep + tail) * env;
                }
                WriteClip("l07_radio_" + (k + 1), Normalize(s, 0.8f));
            }
            // Pasos en asfalto: golpe sordo con arenilla.
            for (int k = 0; k < 4; k++)
            {
                var r = new System.Random(750 + k);
                int n = (int)(Rate * 0.22f);
                var s = new float[n];
                float lp = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    lp += (Rnd(r) - lp) * 0.3f;
                    float body = Mathf.Sin(2f * Mathf.PI * (75f + k * 6f) * t) * Mathf.Exp(-t * 40f);
                    float grit = r.NextDouble() < 0.02 * Mathf.Exp(-t * 18f) ? Rnd(r) * 0.8f : 0f;
                    s[i] = lp * Mathf.Exp(-t * 30f) * 1.4f + body * 0.6f + grit;
                }
                WriteClip("l07_step_asphalt_" + (k + 1), Normalize(s, 0.75f));
            }
            // Faro que se enciende: relevador y zumbido breve.
            {
                var r = new System.Random(760);
                int n = (int)(Rate * 0.7f);
                var s = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float clunk = Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 30f) + (i < 400 ? Rnd(r) * (1f - i / 400f) * 0.7f : 0f);
                    float hum = Mathf.Sin(2f * Mathf.PI * 100f * t) * Mathf.Clamp01(t * 8f) * Mathf.Exp(-t * 4f) * 0.25f;
                    s[i] = clunk + hum;
                }
                WriteClip("l07_headlight_on", Normalize(s, 0.75f));
            }
            // Temblor del estacionamiento: crecida y golpe grave con retumbo.
            {
                var r = new System.Random(770);
                int n = (int)(Rate * 3.2f);
                var s = new float[n];
                float lp = 0f, phase = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    lp += (Rnd(r) - lp) * 0.01f;
                    float swell = t < 0.45f ? Mathf.Pow(t / 0.45f, 3f) : 0f;
                    float f = 48f - 16f * Mathf.Clamp01((t - 0.45f) / 1.5f);
                    phase += f / Rate;
                    float boom = t >= 0.45f ? Mathf.Sin(2f * Mathf.PI * phase) * Mathf.Exp(-(t - 0.45f) * 1.6f) : 0f;
                    s[i] = lp * 8f * (swell + (t >= 0.45f ? Mathf.Exp(-(t - 0.45f) * 1.1f) : 0f)) + boom * 1.2f;
                }
                WriteClip("l07_tremor", Normalize(s, 0.85f));
            }
            // Grito del screamer: golpe, chillido de voces desafinadas que tiemblan, estática de radio y gruñido grave.
            // Se satura con tanh y se normaliza a 0.89 para que sea agresivo sin recortar la mezcla.
            {
                var r = new System.Random(780);
                float dur = 1.9f;
                int n = (int)(Rate * dur);
                var s = new float[n];
                float[] voices = { 690f, 733f, 1046f, 1131f, 1580f };
                var phases = new float[voices.Length];
                float growlPhase = 0f, hp = 0f, prevW = 0f, lp = 0f, jitter = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    if (i % 220 == 0) jitter = Rnd(r);
                    float active = t < 1.06f ? 1f : Mathf.Clamp01(1f - (t - 1.06f) / 0.06f);
                    float attack = Mathf.Clamp01((t - 0.03f) / 0.03f);
                    float rise = 1f + 0.22f * Mathf.Clamp01(t / 0.35f) + 0.05f * Mathf.Sin(t * 37f) + jitter * 0.03f;
                    float shriek = 0f;
                    for (int v = 0; v < voices.Length; v++)
                    {
                        phases[v] += voices[v] * rise * (1f + 0.012f * Mathf.Sin(t * (29f + v * 7f))) / Rate;
                        float saw = Mathf.Repeat(phases[v], 1f) * 2f - 1f;
                        shriek += saw / voices.Length;
                    }
                    float w = Rnd(r);
                    hp = 0.9f * (hp + w - prevW); prevW = w;
                    lp += (hp - lp) * 0.4f;
                    float stat = lp * (Mathf.PerlinNoise(t * 22f, 0.5f) > 0.4f ? 1f : 0.3f);
                    growlPhase += (68f + 14f * Mathf.Sin(t * 9f)) / Rate;
                    float growl = (float)Math.Tanh((Mathf.Repeat(growlPhase, 1f) * 2f - 1f) * 3f);
                    float impact = Mathf.Sin(2f * Mathf.PI * 46f * t) * Mathf.Exp(-t * 7f) * 1.4f + (i < 2600 ? Rnd(r) * (1f - i / 2600f) : 0f);
                    float mix = shriek * 1.1f * attack * active + stat * 0.45f * active + growl * 0.35f * active + impact;
                    // Cola tras el corte a negro: solo un retumbo grave que se apaga.
                    if (t > 1.12f) mix += Mathf.Sin(2f * Mathf.PI * 38f * t) * Mathf.Exp(-(t - 1.12f) * 3f) * 0.35f;
                    s[i] = (float)Math.Tanh(mix * 1.8f);
                }
                WriteClip("l07_scream", Normalize(s, 0.89f));
            }
            AssetDatabase.SaveAssets();
            Report.Add("Audio del Nivel 7: " + Clips.Count + " clips sintetizados (Audio/Level07, sin música ni voces).");
        }
    }
}
