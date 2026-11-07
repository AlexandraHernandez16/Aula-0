using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Texturas procedurales seamless (512 px por metro) en la paleta del juego: mármol beige, muro blanco, terracota,
    /// metal crema, plafón de techo, alfombra, loseta, madera, atlas de lomos de libros, fantasma de papel,
    /// cookie de linterna y decals. Sustituibles después por texturas hechas de las fotos reales.
    /// </summary>
    public static class TextureFactory
    {
        public const string EnvFolder = EdUtil.Root + "/Art/Textures/Environment";
        public const string DecalFolder = EdUtil.Root + "/Art/Textures/Decals";
        public const string SignFolder = EdUtil.Root + "/Art/Textures/Signage";

        enum Kind { Color, Data, Normal, Cookie, Alpha }

        // ---------- Ruido seamless ----------
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        static float ValueNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = ((x0 % period) + period) % period, xb = (xa + 1) % period;
            int ya = ((y0 % period) + period) % period, yb = (ya + 1) % period;
            float a = Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx);
            float b = Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx);
            return Mathf.Lerp(a, b, fy);
        }

        /// <summary>fBm periódico en [0,1): u,v normalizados a la textura.</summary>
        static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int period = basePeriod;
            for (int o = 0; o < octaves; o++)
            {
                sum += ValueNoise(u * period, v * period, period, seed + o * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                period *= 2;
            }
            return sum / norm;
        }

        // ---------- API ----------
        public static Texture2D Load(string name)
        {
            foreach (var folder in new[] { EnvFolder, DecalFolder, SignFolder })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + name + ".png");
                if (t != null) return t;
            }
            return null;
        }

        public static void GenerateAll(bool force)
        {
            EdUtil.EnsureFolder(EnvFolder);
            EdUtil.EnsureFolder(DecalFolder);
            EdUtil.EnsureFolder(SignFolder);

            var jobs = new (string name, string folder, Kind kind, Func<Color[]> make, int w, int h)[]
            {
                ("Floor_Marble_Albedo", EnvFolder, Kind.Color, () => Marble(0), 512, 512),
                ("Floor_Marble_Normal", EnvFolder, Kind.Normal, () => Marble(1), 512, 512),
                ("Floor_Marble_MS", EnvFolder, Kind.Data, () => Marble(2), 512, 512),
                ("Wall_Plaster_Albedo", EnvFolder, Kind.Color, () => Plaster(0), 512, 512),
                ("Wall_Plaster_Normal", EnvFolder, Kind.Normal, () => Plaster(1), 512, 512),
                ("Terracotta_Albedo", EnvFolder, Kind.Color, () => Terracotta(0), 512, 512),
                ("Terracotta_Normal", EnvFolder, Kind.Normal, () => Terracotta(1), 512, 512),
                ("MetalCream_Albedo", EnvFolder, Kind.Color, () => MetalCream(0), 512, 512),
                ("MetalCream_Normal", EnvFolder, Kind.Normal, () => MetalCream(1), 512, 512),
                ("MetalCream_MS", EnvFolder, Kind.Data, () => MetalCream(2), 512, 512),
                ("Ceiling_Tile_Albedo", EnvFolder, Kind.Color, () => CeilingTile(0), 512, 512),
                ("Ceiling_Tile_Normal", EnvFolder, Kind.Normal, () => CeilingTile(1), 512, 512),
                ("Carpet_Albedo", EnvFolder, Kind.Color, () => Carpet(0), 512, 512),
                ("Carpet_Normal", EnvFolder, Kind.Normal, () => Carpet(1), 512, 512),
                ("TileBath_Albedo", EnvFolder, Kind.Color, () => TileBath(0), 512, 512),
                ("TileBath_Normal", EnvFolder, Kind.Normal, () => TileBath(1), 512, 512),
                ("Wood_Albedo", EnvFolder, Kind.Color, () => Wood(0), 512, 512),
                ("Wood_Normal", EnvFolder, Kind.Normal, () => Wood(1), 512, 512),
                ("Books_A_Albedo", EnvFolder, Kind.Color, () => Books(11), 1024, 256),
                ("Books_B_Albedo", EnvFolder, Kind.Color, () => Books(57), 1024, 256),
                ("Ghost_Paper", SignFolder, Kind.Alpha, Ghost, 128, 192),
                ("Flashlight_Cookie", EnvFolder, Kind.Cookie, Cookie, 256, 256),
                ("Decal_Stain", DecalFolder, Kind.Alpha, () => DecalBlob(5, 0.9f), 256, 256),
                ("Decal_Dust", DecalFolder, Kind.Alpha, () => DecalBlob(9, 0.45f), 256, 256),
                ("Decal_Paper", DecalFolder, Kind.Alpha, Paper, 256, 256),
                ("NoAdeudo_Sheet", SignFolder, Kind.Color, NoAdeudoSheet, 256, 362),
                ("Aura_Radial", EnvFolder, Kind.Alpha, AuraRadial, 128, 128),
            };

            foreach (var j in jobs)
            {
                string path = j.folder + "/" + j.name + ".png";
                if (!force && File.Exists(path)) continue;
                Write(path, j.make(), j.w, j.h, j.kind);
            }
            AssetDatabase.Refresh();
        }

        static void Write(string assetPath, Color[] pixels, int w, int h, Kind kind)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, kind != Kind.Color);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

            var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.wrapMode = TextureWrapMode.Repeat;
            switch (kind)
            {
                case Kind.Color: imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; break;
                case Kind.Data: imp.textureType = TextureImporterType.Default; imp.sRGBTexture = false; imp.alphaSource = TextureImporterAlphaSource.FromInput; break;
                case Kind.Normal: imp.textureType = TextureImporterType.NormalMap; break;
                case Kind.Alpha:
                    imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true;
                    imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = true;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    break;
                case Kind.Cookie:
                    imp.textureType = TextureImporterType.Cookie; imp.wrapMode = TextureWrapMode.Clamp;
                    imp.alphaSource = TextureImporterAlphaSource.FromGrayScale; imp.alphaIsTransparency = false;
                    break;
            }
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }

        // ---------- Helpers de pixel ----------
        static Color[] NewBuffer(int w, int h) => new Color[w * h];

        static Color[] NormalFromHeight(float[] height, int w, int h, float strength)
        {
            var px = NewBuffer(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float l = height[y * w + (x + w - 1) % w], r = height[y * w + (x + 1) % w];
                    float d = height[((y + h - 1) % h) * w + x], u = height[((y + 1) % h) * w + x];
                    var n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    px[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            return px;
        }

        static Color Tint(Color baseColor, float variation, float n) => baseColor * (1f - variation + n * variation * 2f) + new Color(0, 0, 0, 1);

        // mode: 0 = albedo, 1 = normal, 2 = metallic(R)/smoothness(A)
        static Color[] Marble(int mode)
        {
            const int S = 512, T = 256, G = 3;
            var albedo = NewBuffer(S, S); var height = new float[S * S]; var ms = NewBuffer(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int tx = x % T, ty = y % T;
                    bool grout = tx < G || ty < G;
                    float tileVar = Hash(x / T, y / T, 3);
                    float n = Fbm(x / (float)S, y / (float)S, 3, 4, 7);
                    float vein = Mathf.Abs(Fbm(x / (float)S, y / (float)S, 2, 3, 19) - 0.5f);
                    Color c = new Color(0.80f, 0.75f, 0.64f) * (0.93f + tileVar * 0.07f + (n - 0.5f) * 0.1f);
                    if (vein < 0.008f) c *= 0.965f; // vetas muy sutiles (antes formaban bucles visibles)
                    if (grout) c = new Color(0.52f, 0.50f, 0.45f);
                    c.a = 1f;
                    albedo[y * S + x] = c;
                    height[y * S + x] = grout ? 0f : 0.9f + n * 0.1f;
                    ms[y * S + x] = new Color(0f, 0f, 0f, grout ? 0.15f : 0.72f);
                }
            return mode == 0 ? albedo : mode == 1 ? NormalFromHeight(height, S, S, 6f) : ms;
        }

        static Color[] Plaster(int mode)
        {
            const int S = 512;
            var albedo = NewBuffer(S, S); var height = new float[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Fbm(x / (float)S, y / (float)S, 4, 5, 23);
                    float speck = Hash(x, y, 5) > 0.985f ? -0.05f : 0f;
                    Color c = new Color(0.84f, 0.83f, 0.78f) * (0.95f + (n - 0.5f) * 0.09f + speck);
                    c.a = 1f;
                    albedo[y * S + x] = c;
                    height[y * S + x] = n;
                }
            return mode == 0 ? albedo : NormalFromHeight(height, S, S, 2.5f);
        }

        static Color[] Terracotta(int mode)
        {
            const int S = 512;
            var albedo = NewBuffer(S, S); var height = new float[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Fbm(x / (float)S, y / (float)S, 3, 5, 41);
                    float streak = Fbm(x / (float)S, y / (float)S * 0.25f, 8, 2, 77);
                    Color c = new Color(0.52f, 0.27f, 0.20f) * (0.88f + n * 0.2f + (streak - 0.5f) * 0.08f);
                    c.a = 1f;
                    albedo[y * S + x] = c;
                    height[y * S + x] = n;
                }
            return mode == 0 ? albedo : NormalFromHeight(height, S, S, 3f);
        }

        static Color[] MetalCream(int mode)
        {
            const int S = 512;
            var albedo = NewBuffer(S, S); var height = new float[S * S]; var ms = NewBuffer(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float line = Hash(0, y, 91) * 0.05f + Fbm(x / (float)S * 0.25f, y / (float)S, 2, 2, 5) * 0.04f;
                    float n = Fbm(x / (float)S, y / (float)S, 6, 3, 13);
                    Color c = new Color(0.80f, 0.76f, 0.62f) * (0.94f + line + (n - 0.5f) * 0.06f);
                    c.a = 1f;
                    albedo[y * S + x] = c;
                    height[y * S + x] = line * 4f;
                    ms[y * S + x] = new Color(0.4f, 0f, 0f, 0.45f - line * 1.5f);
                }
            return mode == 0 ? albedo : mode == 1 ? NormalFromHeight(height, S, S, 1.2f) : ms;
        }

        static Color[] CeilingTile(int mode)
        {
            const int S = 512, T = 128;
            var albedo = NewBuffer(S, S); var height = new float[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool line = x % T < 2 || y % T < 2;
                    float hole = Hash(x / 3, y / 3, 17) > 0.8f ? -0.07f : 0f;
                    Color c = line ? new Color(0.5f, 0.5f, 0.47f) : new Color(0.80f, 0.80f, 0.76f) * (1f + hole);
                    c.a = 1f;
                    albedo[y * S + x] = c;
                    height[y * S + x] = line ? 0f : 1f + hole;
                }
            return mode == 0 ? albedo : NormalFromHeight(height, S, S, 3f);
        }

        static Color[] Carpet(int mode)
        {
            const int S = 512;
            var albedo = NewBuffer(S, S); var height = new float[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float fine = ValueNoise(x / 4f, y / 4f, S / 4, 3);
                    float mid = Fbm(x / (float)S, y / (float)S, 8, 3, 29);
                    Color c = new Color(0.27f, 0.31f, 0.31f) * (0.9f + fine * 0.14f + (mid - 0.5f) * 0.08f);
                    c.a = 1f;
                    albedo[y * S + x] = c;
                    height[y * S + x] = fine;
                }
            return mode == 0 ? albedo : NormalFromHeight(height, S, S, 2f);
        }

        static Color[] TileBath(int mode)
        {
            const int S = 512, T = 128, G = 3;
            var albedo = NewBuffer(S, S); var height = new float[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool grout = x % T < G || y % T < G;
                    float n = Fbm(x / (float)S, y / (float)S, 5, 3, 61);
                    Color c = grout ? new Color(0.42f, 0.44f, 0.42f) : new Color(0.64f, 0.69f, 0.66f) * (0.95f + (n - 0.5f) * 0.1f + Hash(x / T, y / T, 8) * 0.04f);
                    c.a = 1f;
                    albedo[y * S + x] = c;
                    height[y * S + x] = grout ? 0f : 1f;
                }
            return mode == 0 ? albedo : NormalFromHeight(height, S, S, 5f);
        }

        static Color[] Wood(int mode)
        {
            const int S = 512;
            var albedo = NewBuffer(S, S); var height = new float[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S;
                    float warp = Fbm(u, v * 0.3f, 3, 3, 33) * 3f;
                    float grain = 0.5f + 0.5f * Mathf.Sin((u * 14f + warp) * Mathf.PI * 2f);
                    Color c = Color.Lerp(new Color(0.55f, 0.34f, 0.17f), new Color(0.68f, 0.45f, 0.24f), grain * 0.6f + Fbm(u, v, 6, 2, 3) * 0.3f);
                    c.a = 1f;
                    albedo[y * S + x] = c;
                    height[y * S + x] = grain;
                }
            return mode == 0 ? albedo : NormalFromHeight(height, S, S, 1.5f);
        }

        static Color[] Books(int seed)
        {
            const int W = 1024, H = 256;
            var px = NewBuffer(W, H);
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.025f, 0.025f, 0.025f, 1f);

            Color[] palette =
            {
                new Color(0.45f, 0.16f, 0.14f), new Color(0.14f, 0.20f, 0.34f), new Color(0.28f, 0.33f, 0.18f), new Color(0.62f, 0.50f, 0.22f),
                new Color(0.33f, 0.22f, 0.14f), new Color(0.50f, 0.50f, 0.46f), new Color(0.15f, 0.33f, 0.34f), new Color(0.22f, 0.14f, 0.24f),
                new Color(0.70f, 0.66f, 0.55f)
            };

            var rng = new System.Random(seed);
            int x0 = 0;
            while (x0 < W)
            {
                int width = Mathf.Min(rng.Next(9, 26), W - x0);
                int top = rng.Next(0, 5) == 0 ? rng.Next(18, 60) : rng.Next(0, 10);
                Color baseColor = palette[rng.Next(palette.Length)] * (0.85f + (float)rng.NextDouble() * 0.3f);
                baseColor.a = 1f;
                bool label = rng.Next(0, 3) == 0;
                int labelY = rng.Next(80, 150);
                for (int x = 0; x < width; x++)
                    for (int y = 0; y < H - top; y++)
                    {
                        Color c = baseColor;
                        float rel = y / (float)H;
                        if ((y > 22 && y < 30) || (y > 38 && y < 42) || (y > H - top - 36 && y < H - top - 30)) c = Color.Lerp(c, new Color(0.75f, 0.65f, 0.35f), 0.55f);
                        if (label && y > labelY && y < labelY + 46 && x > 2 && x < width - 2) c = new Color(0.78f, 0.75f, 0.64f);
                        if (x == 0 || x == width - 1) c *= 0.45f;
                        c *= 0.9f + 0.1f * (1f - Mathf.Abs(x - width * 0.5f) / (width * 0.5f)) + rel * 0.0f;
                        c.a = 1f;
                        px[y * W + x0 + x] = c;
                    }
                x0 += width;
            }
            return px;
        }

        static Color[] Ghost()
        {
            const int W = 128, H = 192;
            var px = NewBuffer(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // y crece hacia arriba en la textura: la cabeza queda arriba.
                    float yy = H - 1 - y;
                    float cx = x - 64f;
                    float wave = 172f + 8f * Mathf.Sin(x * 0.22f);
                    bool inside;
                    if (yy <= 70f) inside = cx * cx + (yy - 70f) * (yy - 70f) < 52f * 52f;
                    else inside = Mathf.Abs(cx) < 52f && yy < wave;

                    float alpha = inside ? 1f : 0f;
                    Color c = new Color(0.92f, 0.92f, 0.88f, alpha);
                    // ojos y boca (huecos oscuros)
                    float e1 = Mathf.Pow((x - 45f) / 9f, 2) + Mathf.Pow((yy - 72f) / 15f, 2);
                    float e2 = Mathf.Pow((x - 83f) / 9f, 2) + Mathf.Pow((yy - 72f) / 15f, 2);
                    float m = Mathf.Pow((x - 64f) / 7f, 2) + Mathf.Pow((yy - 112f) / 13f, 2);
                    if (inside && (e1 < 1f || e2 < 1f || m < 1f)) c = new Color(0.05f, 0.05f, 0.05f, 1f);
                    px[y * W + x] = c;
                }
            return px;
        }

        static Color[] Cookie()
        {
            const int S = 256;
            var px = NewBuffer(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - S * 0.5f) / (S * 0.5f), dy = (y - S * 0.5f) / (S * 0.5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float theta = (Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 1f) % 1f;
                    float edge = 0.78f + 0.14f * ValueNoise(theta * 9f, 0.5f, 9, 4) + 0.05f * ValueNoise(theta * 27f, 1.5f, 27, 8);
                    float i = 1f - Mathf.SmoothStep(edge - 0.32f, edge, r);
                    float streak = 0.88f + 0.12f * ValueNoise(theta * 14f + r * 2f, r * 6f, 14, 12);
                    float core = 0.85f + 0.15f * (1f - r);
                    float v = Mathf.Clamp01(i * streak * core);
                    px[y * S + x] = new Color(v, v, v, v);
                }
            return px;
        }

        static Color[] DecalBlob(int seed, float strength)
        {
            const int S = 256;
            var px = NewBuffer(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - S * 0.5f) / (S * 0.5f), dy = (y - S * 0.5f) / (S * 0.5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = Fbm(x / (float)S, y / (float)S, 4, 4, seed);
                    float a = Mathf.Clamp01((0.75f - r + (n - 0.5f) * 0.9f) * 2.2f) * strength;
                    px[y * S + x] = new Color(0.18f, 0.15f, 0.11f, a);
                }
            return px;
        }

        /// <summary>Hoja de no adeudo (A4): cabecera oscura, filas con casilla de sello, texto y línea de firma.</summary>
        static Color[] NoAdeudoSheet()
        {
            const int W = 256, H = 362;
            var px = NewBuffer(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = Fbm(x / (float)W, y / (float)H, 6, 3, 14);
                    px[y * W + x] = new Color(0.93f, 0.92f, 0.86f) * (0.96f + n * 0.06f) + new Color(0, 0, 0, 1);
                }
            Color ink = new Color(0.18f, 0.2f, 0.24f, 1f), gray = new Color(0.55f, 0.55f, 0.55f, 1f), head = new Color(0.13f, 0.28f, 0.27f, 1f);
            FillRect(px, W, 0, H - 64, W, H, head);
            FillRect(px, W, 28, H - 30, W - 28, H - 20, new Color(0.9f, 0.92f, 0.88f, 1f));   // título
            FillRect(px, W, 70, H - 48, W - 70, H - 42, new Color(0.7f, 0.78f, 0.74f, 1f));   // subtítulo
            for (int row = 0; row < 6; row++)
            {
                int y0 = H - 100 - row * 46;
                FrameRect(px, W, 22, y0 - 4, 46, y0 + 20, ink, 2);                         // casilla de sello
                FillRect(px, W, 58, y0 + 8, 58 + 70 + (row % 3) * 14, y0 + 14, gray);        // texto del área
                FillRect(px, W, 140, y0 - 2, W - 22, y0, ink);                              // línea de firma
            }
            FillRect(px, W, 22, 24, W - 22, 26, ink);
            FillRect(px, W, 22, 12, 120, 18, gray);
            return px;
        }

        static void FillRect(Color[] px, int w, int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = Mathf.Max(0, y0); y < y1 && y * w < px.Length; y++)
                for (int x = Mathf.Max(0, x0); x < x1 && x < w; x++) px[y * w + x] = c;
        }

        static void FrameRect(Color[] px, int w, int x0, int y0, int x1, int y1, Color c, int t)
        {
            FillRect(px, w, x0, y0, x1, y0 + t, c); FillRect(px, w, x0, y1 - t, x1, y1, c);
            FillRect(px, w, x0, y0, x0 + t, y1, c); FillRect(px, w, x1 - t, y0, x1, y1, c);
        }

        /// <summary>Halo suave con núcleo y anillo, para resaltar objetos con la cámara.</summary>
        static Color[] AuraRadial()
        {
            const int S = 128;
            var px = NewBuffer(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                    float core = Mathf.Exp(-r * r * 7f);
                    float ring = 0.55f * Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.07f, 2f));
                    float a = Mathf.Clamp01(core + ring) * Mathf.Clamp01((1f - r) * 6f);
                    px[y * S + x] = new Color(1f, 1f, 1f, a);
                }
            return px;
        }

        static Color[] Paper()
        {
            const int S = 256;
            var px = NewBuffer(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool inside = x > 58 && x < 198 && y > 28 && y < 228;
                    bool line = inside && y > 60 && y < 205 && (y % 14 < 2) && x > 72 && x < 184 - (int)(Hash(y / 14, 0, 4) * 40f);
                    Color c = line ? new Color(0.25f, 0.25f, 0.28f, 1f) : new Color(0.88f, 0.87f, 0.80f, inside ? 1f : 0f);
                    px[y * S + x] = c;
                }
            return px;
        }
    }
}
