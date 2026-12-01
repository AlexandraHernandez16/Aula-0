using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Aula0.Levels;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Nivel 7 — detalles tomados de las fotos de los estacionamientos de la UTEZ: luminarias LED blancas de poste moderno,
    /// faroles de globo, palmeras con la base del tronco encalada, árboles de hoja ancha, agaves, guarniciones amarillas y
    /// rojas, muros de piedra volcánica y muros rojos, motos, barreras naranjas, tambos y techados de lámina. Solo arte y
    /// prefabs: la generación del mundo (<see cref="ParkingWorld"/>) los coloca igual que al resto del kit.
    /// </summary>
    public static partial class Level07Builder
    {
        /// <summary>LED frío de las luminarias de calle de la universidad (las fotos no muestran luz de sodio).</summary>
        static readonly Color StreetLed = new Color(0.86f, 0.92f, 1f);
        /// <summary>Faroles de globo de la plaza: blanco apenas cálido.</summary>
        static readonly Color GlobeWhite = new Color(1f, 0.95f, 0.88f);

        static GameObject[] treePrefabs, motoPrefabs;
        static GameObject agavePrefab, canopyPrefab, barrierPrefab, drumPrefab;

        // =====================================================================================================
        // Texturas y materiales
        // =====================================================================================================
        static void BuildCampusTextures()
        {
            // Piedra volcánica con junta clara (muros de contención del estacionamiento): celdas de Voronoi periódicas.
            const int S = 256, Cells = 7;
            var feat = new Vector2[Cells, Cells];
            for (int i = 0; i < Cells; i++)
                for (int j = 0; j < Cells; j++)
                    feat[i, j] = new Vector2((i + 0.15f + Hash(i, j, 201) * 0.7f) / Cells, (j + 0.15f + Hash(i, j, 202) * 0.7f) / Cells);
            WriteTex("L07_StoneWall", S, S, (x, y) =>
            {
                float u = x / (float)S, v = y / (float)S;
                int ci = Mathf.FloorToInt(u * Cells), cj = Mathf.FloorToInt(v * Cells);
                float d1 = 9f, d2 = 9f; int best = 0;
                for (int di = -1; di <= 1; di++)
                    for (int dj = -1; dj <= 1; dj++)
                    {
                        int ii = ((ci + di) % Cells + Cells) % Cells, jj = ((cj + dj) % Cells + Cells) % Cells;
                        Vector2 f = feat[ii, jj] + new Vector2(Mathf.Floor((ci + di) / (float)Cells), Mathf.Floor((cj + dj) / (float)Cells));
                        float d = (f - new Vector2(u, v)).magnitude;
                        if (d < d1) { d2 = d1; d1 = d; best = ii * 31 + jj; }
                        else if (d < d2) d2 = d;
                    }
                bool mortar = d2 - d1 < 0.012f;
                float pores = Hash(x, y, 203) > 0.93f ? -0.04f : 0f;
                float stone = 0.12f + Hash(best, 0, 204) * 0.12f + (Fbm(u, v, 24, 2, 205) - 0.5f) * 0.06f + pores;
                float m = 0.5f + (Fbm(u, v, 32, 2, 206) - 0.5f) * 0.1f;
                return mortar ? new Color(m, m * 0.98f, m * 0.94f, 1f) : new Color(stone, stone * 1.02f, stone * 1.05f, 1f);
            });
            // Aplanado (muros rojos): manchas suaves y escurrimientos.
            WriteTex("L07_Stucco", 256, 256, (x, y) =>
            {
                float u = x / 256f, v = y / 256f;
                float g = 0.82f + (Fbm(u, v, 5, 4, 211) - 0.5f) * 0.25f + (Hash(x, y, 212) - 0.5f) * 0.06f;
                float streak = Mathf.SmoothStep(0.62f, 0.7f, Fbm(u * 0.3f, v * 4f, 3, 3, 213)) * -0.12f;
                g += streak;
                return new Color(g, g, g, 1f);
            });
            // Follaje (copas de los árboles): manchas de hojas en verdes oscuros con algunos brillos.
            WriteTex("L07_Foliage", 256, 256, (x, y) =>
            {
                float u = x / 256f, v = y / 256f;
                float n = Fbm(u, v, 12, 4, 221);
                float leaf = Hash(x / 3, y / 3, 222);
                float g = 0.55f + (n - 0.5f) * 0.8f + (leaf > 0.86f ? 0.25f : 0f) - (leaf < 0.12f ? 0.2f : 0f);
                return new Color(0.17f * g, 0.36f * g + 0.02f, 0.12f * g, 1f);
            });
            // Lámina acanalada (techados).
            WriteTex("L07_Corrugated", 128, 128, (x, y) =>
            {
                float s = 0.75f + 0.2f * Mathf.Sin(x / 128f * Mathf.PI * 2f * 12f) + (Hash(x / 4, y / 8, 231) - 0.5f) * 0.05f;
                float rust = Fbm(x / 128f, y / 128f, 4, 3, 232) > 0.72f ? -0.15f : 0f;
                return new Color(s + rust * 0.5f, s + rust * 0.8f, s + rust, 1f);
            });
        }

        static void BuildCampusMaterials()
        {
            Lit("M_L07_StoneWall", Color.white, 0.15f, 0f, "L07_StoneWall");
            Lit("M_L07_StuccoRed", new Color(0.56f, 0.13f, 0.09f), 0.12f, 0f, "L07_Stucco");
            Lit("M_L07_CurbYellow", new Color(0.82f, 0.64f, 0.1f), 0.25f, 0f, "L07_Concrete");
            Lit("M_L07_CurbRed", new Color(0.66f, 0.09f, 0.06f), 0.25f, 0f, "L07_Concrete");
            Lit("M_L07_Whitewash", new Color(0.88f, 0.88f, 0.84f), 0.1f);
            Lit("M_L07_Foliage", Color.white, 0.12f, 0f, "L07_Foliage");
            Lit("M_L07_FoliageAlt", new Color(0.78f, 0.95f, 0.66f), 0.12f, 0f, "L07_Foliage");
            Lit("M_L07_TreeBark", new Color(0.62f, 0.58f, 0.54f), 0.1f, 0f, "L07_Bark");
            Lit("M_L07_OrangePlastic", new Color(0.95f, 0.3f, 0.04f), 0.35f);
            Lit("M_L07_WhiteBand", new Color(0.92f, 0.92f, 0.9f), 0.45f);
            Lit("M_L07_RubberBlack", new Color(0.03f, 0.03f, 0.03f), 0.2f);
            Lit("M_L07_PoleWhite", new Color(0.8f, 0.82f, 0.82f), 0.45f, 0.25f);
            Lit("M_L07_Agave", new Color(0.32f, 0.46f, 0.4f), 0.35f);
            Lit("M_L07_SignYellow", new Color(0.88f, 0.68f, 0.05f), 0.4f);
            Lit("M_L07_Corrugated", new Color(0.85f, 0.86f, 0.85f), 0.35f, 0.4f, "L07_Corrugated");
        }

        // =====================================================================================================
        // Mallas
        // =====================================================================================================
        /// <summary>
        /// Luminaria de calle LED de la UTEZ: poste cónico gris claro, brazo recto y cabeza plana rectangular con el difusor
        /// abajo. Submallas: 0 poste, 1 carcasa, 2 difusor (el que se apaga). La cabeza queda en (0, ~9.1, ±2.05).
        /// </summary>
        static Mesh LedLampMesh(string meshName, bool doubleArm, float height)
        {
            var mb = new MB(3);
            mb.Box(0, new Vector3(0, 0.04f, 0), new Vector3(0.42f, 0.08f, 0.42f));
            mb.Cylinder(0, Vector3.zero, new Vector3(0, height, 0), 0.11f, 0.06f, 12, true, true);
            foreach (float dir in doubleArm ? new[] { 1f, -1f } : new[] { 1f })
            {
                mb.Cylinder(0, new Vector3(0, height - 0.05f, 0), new Vector3(0, height + 0.12f, dir * 1.72f), 0.045f, 0.04f, 8, true, true);
                var head = new Vector3(0, height + 0.14f, dir * 2.05f);
                mb.Box(1, head, new Vector3(0.32f, 0.09f, 0.78f), Quaternion.Euler(dir * -4f, 0f, 0f));
                mb.Box(2, head + new Vector3(0, -0.055f, 0), new Vector3(0.26f, 0.014f, 0.66f), Quaternion.Euler(dir * -4f, 0f, 0f));
            }
            return SaveMesh(mb.ToMesh(meshName));
        }

        /// <summary>Farol de globo blanco de la plaza (foto 1). Submallas: 0 poste, 1 collarín, 2 globo. Globo en (0, height, 0).</summary>
        static Mesh GlobeLampMesh(string meshName, float height)
        {
            var mb = new MB(3);
            mb.Cylinder(0, Vector3.zero, new Vector3(0, 0.35f, 0), 0.1f, 0.08f, 10);
            mb.Cylinder(0, new Vector3(0, 0.35f, 0), new Vector3(0, height - 0.24f, 0), 0.045f, 0.04f, 10, true, true);
            mb.Cylinder(1, new Vector3(0, height - 0.27f, 0), new Vector3(0, height - 0.19f, 0), 0.06f, 0.09f, 12);
            const float r = 0.22f;
            var profile = new Vector2[9];
            for (int k = 0; k <= 8; k++)
            {
                float a = Mathf.Lerp(-90f, 90f, k / 8f) * Mathf.Deg2Rad;
                profile[k] = new Vector2(Mathf.Max(0.001f, Mathf.Cos(a) * r), height + Mathf.Sin(a) * r);
            }
            mb.Lathe(2, Vector3.zero, profile, 14);
            return SaveMesh(mb.ToMesh(meshName));
        }

        /// <summary>Esfera deformada de caras planas (copas de árbol, arbustos).</summary>
        static void Blob(MB mb, int s, Vector3 c, Vector3 radii, System.Random rnd, int lon = 7, int lat = 4)
        {
            var k = new float[lon, lat + 1];
            for (int j = 0; j <= lat; j++)
            {
                float pole = (float)rnd.NextDouble();
                for (int i = 0; i < lon; i++) k[i, j] = (j == 0 || j == lat) ? 0.9f + pole * 0.15f : 0.82f + (float)rnd.NextDouble() * 0.3f;
            }
            Vector3 P(int i, int j)
            {
                float th = Mathf.PI * j / lat, ph = Mathf.PI * 2f * i / lon;
                var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * k[i % lon, j];
                return c + Vector3.Scale(d, radii);
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    Vector3 a = P(i, j), b = P(i + 1, j), cc = P(i + 1, j + 1), d = P(i, j + 1);
                    Vector3 mid = (a + b + cc + d) * 0.25f - c;
                    if (j == 0) mb.Tri(s, a, cc, d, mid);
                    else if (j == lat - 1) mb.Tri(s, a, b, cc, mid);
                    else mb.Quad(s, a, b, cc, d, mid);
                }
        }

        /// <summary>
        /// Árbol de hoja ancha (almendro / laurel de las fotos 3 y 4): tronco con la base encalada, ramas y copa de varios
        /// grumos aplanados. Submallas: 0 corteza, 1 follaje, 2 follaje claro, 3 encalado.
        /// </summary>
        static Mesh TreeMesh(string meshName, float height, float crown, int seed)
        {
            var rnd = new System.Random(seed);
            var mb = new MB(4);
            float trunkTop = height * 0.42f;
            Vector3 lean = new Vector3((float)rnd.NextDouble() - 0.5f, 0f, (float)rnd.NextDouble() - 0.5f) * 0.5f;
            Vector3 top = new Vector3(0f, trunkTop, 0f) + lean;
            mb.Cylinder(3, Vector3.zero, new Vector3(0, 1.1f, 0) + lean * (1.1f / trunkTop), 0.23f, 0.2f, 9);
            mb.Cylinder(0, new Vector3(0, 1.1f, 0) + lean * (1.1f / trunkTop), top, 0.2f, 0.15f, 9);
            int branches = 3 + rnd.Next(2);
            for (int b = 0; b < branches; b++)
            {
                float ang = b * Mathf.PI * 2f / branches + (float)rnd.NextDouble() * 0.6f;
                Vector3 end = top + new Vector3(Mathf.Cos(ang) * crown * 0.5f, height * (0.2f + (float)rnd.NextDouble() * 0.12f), Mathf.Sin(ang) * crown * 0.5f);
                mb.Cylinder(0, top, end, 0.12f, 0.05f, 6);
            }
            // Copa frondosa y redondeada (almendros y laureles de los estacionamientos): muchos grumos pequeños repartidos en un
            // elipsoide un poco más ancho que alto, con un núcleo que tapa los huecos.
            Vector3 cc = new Vector3(0f, height * 0.7f, 0f) + lean;
            float cy = height * 0.24f;
            Blob(mb, 1, cc, new Vector3(crown * 0.78f, cy * 0.85f, crown * 0.78f), rnd, 9, 5);
            int blobs = 13 + rnd.Next(4);
            for (int i = 0; i < blobs; i++)
            {
                // Puntos sobre la superficie del elipsoide (más en la parte alta y en el contorno, donde se ven).
                float ang = (i + (float)rnd.NextDouble() * 0.6f) * Mathf.PI * 2f * 0.618f;
                float el = Mathf.Lerp(-0.35f, 1f, (float)rnd.NextDouble());
                float hr = Mathf.Sqrt(1f - el * el * 0.6f);
                Vector3 p = cc + new Vector3(Mathf.Cos(ang) * crown * 0.72f * hr, el * cy, Mathf.Sin(ang) * crown * 0.72f * hr);
                float rr = crown * (0.3f + (float)rnd.NextDouble() * 0.14f);
                Blob(mb, i % 3 == 0 ? 2 : 1, p, new Vector3(rr, rr * 0.8f, rr), rnd, 8, 5);
            }
            return SaveMesh(mb.ToMesh(meshName));
        }

        /// <summary>Agave (foto 2): roseta de hojas carnosas y puntiagudas, con las dos caras.</summary>
        static Mesh AgaveMesh(string meshName, int seed)
        {
            var rnd = new System.Random(seed);
            var mb = new MB(1);
            int leaves = 16;
            for (int i = 0; i < leaves; i++)
            {
                float ang = i * Mathf.PI * 2f / leaves + (float)rnd.NextDouble() * 0.3f;
                float len = 0.55f + (float)rnd.NextDouble() * 0.35f;
                float up = (i % 2 == 0 ? 55f : 35f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(ang) * Mathf.Cos(up));
                Vector3 side = Vector3.Cross(Vector3.up, new Vector3(dir.x, 0f, dir.z)).normalized * 0.07f;
                Vector3 a = new Vector3(0f, 0.05f, 0f) - side, b = new Vector3(0f, 0.05f, 0f) + side, mid = dir * len * 0.45f, tip = dir * len;
                Vector3 n = Vector3.Cross(side, dir).normalized;
                foreach (float f in new[] { 1f, -1f })
                {
                    mb.Quad(0, a, mid - side * 1.2f, mid + side * 1.2f, b, n * f);
                    mb.Tri(0, mid - side * 1.2f, tip, mid + side * 1.2f, n * f);
                }
            }
            return SaveMesh(mb.ToMesh(meshName));
        }

        /// <summary>Moto estacionada (foto 3). Submallas: 0 pintura, 1 negro, 2 llantas, 3 cromo, 4 faro.</summary>
        static Mesh MotoMesh(string meshName, bool scooter)
        {
            var mb = new MB(5);
            foreach (float z in new[] { 0.68f, -0.68f })
            {
                mb.Cylinder(2, new Vector3(-0.055f, 0.3f, z), new Vector3(0.055f, 0.3f, z), 0.3f, 0.3f, 14);
                mb.Cylinder(3, new Vector3(-0.065f, 0.3f, z), new Vector3(0.065f, 0.3f, z), 0.16f, 0.16f, 10);
            }
            if (scooter)
            {
                // Motoneta: piso plano entre las ruedas y carenado delantero.
                mb.Box(0, new Vector3(0, 0.38f, -0.05f), new Vector3(0.36f, 0.12f, 0.9f));
                mb.Taper(0, new Vector3(0, 0.32f, 0.5f), 0.4f, 0.3f, 0.3f, 0.22f, 0.7f, Quaternion.Euler(-12f, 0, 0));
                mb.Taper(0, new Vector3(0, 0.45f, -0.45f), 0.42f, 0.7f, 0.38f, 0.6f, 0.32f, Quaternion.identity);
                mb.Box(1, new Vector3(0, 0.82f, -0.4f), new Vector3(0.3f, 0.08f, 0.62f));
            }
            else
            {
                mb.Box(1, new Vector3(0, 0.45f, 0f), new Vector3(0.16f, 0.18f, 1.1f));
                mb.Box(1, new Vector3(0, 0.42f, -0.02f), new Vector3(0.3f, 0.3f, 0.45f));
                mb.Taper(0, new Vector3(0, 0.6f, 0.22f), 0.32f, 0.5f, 0.24f, 0.38f, 0.22f, Quaternion.identity);
                mb.Box(1, new Vector3(0, 0.8f, -0.32f), new Vector3(0.27f, 0.08f, 0.58f));
                mb.Taper(0, new Vector3(0, 0.66f, -0.68f), 0.22f, 0.36f, 0.1f, 0.3f, 0.16f, Quaternion.Euler(-10f, 0, 0));
            }
            foreach (float x in new[] { -0.08f, 0.08f }) mb.Cylinder(3, new Vector3(x, 0.3f, 0.68f), new Vector3(x, 0.96f, 0.5f), 0.022f, 0.022f, 6);
            mb.Cylinder(1, new Vector3(-0.38f, 1.02f, 0.47f), new Vector3(0.38f, 1.02f, 0.47f), 0.018f, 0.018f, 6);
            mb.Box(4, new Vector3(0, 0.9f, 0.6f), new Vector3(0.15f, 0.12f, 0.06f));
            return SaveMesh(mb.ToMesh(meshName));
        }

        /// <summary>Barrera plástica naranja rellena de agua (fotos 2 y 4). Submallas: 0 naranja, 1 franja blanca.</summary>
        static Mesh BarrierMesh(string meshName)
        {
            var mb = new MB(2);
            mb.Taper(0, Vector3.zero, 1.2f, 0.5f, 1.12f, 0.2f, 0.78f, Quaternion.identity);
            mb.Box(0, new Vector3(0, 0.8f, 0), new Vector3(1.1f, 0.06f, 0.16f));
            foreach (float z in new[] { -0.19f, 0.19f })
                mb.Box(1, new Vector3(0, 0.55f, z * 0.62f), new Vector3(1.0f, 0.07f, 0.02f), Quaternion.Euler(z > 0 ? -13f : 13f, 0f, 0f));
            return SaveMesh(mb.ToMesh(meshName));
        }

        /// <summary>Tambo de tránsito naranja con franjas blancas. Submallas: 0 naranja, 1 blanco, 2 base de hule.</summary>
        static Mesh DrumMesh(string meshName)
        {
            var mb = new MB(3);
            mb.Cylinder(2, Vector3.zero, new Vector3(0, 0.08f, 0), 0.4f, 0.4f, 14);
            float y = 0.08f;
            float[] bands = { 0.2f, 0.12f, 0.18f, 0.12f, 0.2f };
            for (int i = 0; i < bands.Length; i++)
            {
                float r0 = Mathf.Lerp(0.3f, 0.27f, y), r1 = Mathf.Lerp(0.3f, 0.27f, y + bands[i]);
                mb.Cylinder(i % 2 == 0 ? 0 : 1, new Vector3(0, y, 0), new Vector3(0, y + bands[i], 0), r0, r1, 14, i == bands.Length - 1);
                y += bands[i];
            }
            return SaveMesh(mb.ToMesh(meshName));
        }

        /// <summary>Techado de un módulo (foto 4): marco de tubo blanco y lámina acanalada inclinada. Submallas: 0 marco, 1 lámina.</summary>
        static Mesh CanopyMesh(string meshName, float width, float depth)
        {
            var mb = new MB(2);
            float hx = width * 0.5f, hz = depth * 0.5f, hFront = 2.6f, hBack = 2.35f;
            foreach (float x in new[] { -hx, hx })
                foreach (float z in new[] { -hz, hz })
                {
                    float h = z > 0 ? hFront : hBack;
                    mb.Box(0, new Vector3(x, h * 0.5f, z), new Vector3(0.08f, h, 0.08f));
                }
            foreach (float z in new[] { -hz, hz }) mb.Box(0, new Vector3(0, (z > 0 ? hFront : hBack) - 0.05f, z), new Vector3(width, 0.08f, 0.08f));
            float slope = Mathf.Atan2(hFront - hBack, depth) * Mathf.Rad2Deg;
            mb.Box(1, new Vector3(0, (hFront + hBack) * 0.5f + 0.02f, 0), new Vector3(width + 0.3f, 0.03f, depth + 0.4f), Quaternion.Euler(-slope, 0f, 0f), 0.5f);
            return SaveMesh(mb.ToMesh(meshName));
        }

        // =====================================================================================================
        // Prefabs
        // =====================================================================================================
        static void BuildCampusPrefabs()
        {
            var trees = new List<GameObject>();
            foreach (var (name, h, crown, seed) in new[] { ("L07_Tree_A", 7.5f, 3.2f, 301), ("L07_Tree_B", 6.2f, 2.8f, 302), ("L07_Tree_C", 8.5f, 3.6f, 303) })
            {
                var root = new GameObject(name);
                var r = Renderable(root.transform, "Tree", TreeMesh(name, h, crown, seed), M("M_L07_TreeBark"), M("M_L07_Foliage"), M("M_L07_FoliageAlt"), M("M_L07_Whitewash"));
                r.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
                AddBox(root, new Vector3(0f, 1.5f, 0f), new Vector3(0.45f, 3f, 0.45f));
                trees.Add(SavePrefab(root, name));
            }
            treePrefabs = trees.ToArray();

            var ag = new GameObject("L07_Agave");
            Renderable(ag.transform, "Agave", AgaveMesh("L07_Agave", 311), M("M_L07_Agave")).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            agavePrefab = SavePrefab(ag, "L07_Agave");

            var motos = new List<GameObject>();
            foreach (var (name, paint, scooter) in new[] { ("L07_Moto_Negra", "Black", false), ("L07_Moto_Roja", "Red", false), ("L07_Moto_Blanca", "White", true), ("L07_Moto_Azul", "Blue", false) })
            {
                var root = new GameObject(name);
                Renderable(root.transform, "Body", MotoMesh(scooter ? "L07_Moto_Scooter" : "L07_Moto", scooter),
                    M("M_L07_Paint_" + paint), M("M_L07_CarTrim"), M("M_L07_Tire"), M("M_L07_Rim"), M("M_L07_HeadOff"));
                AddBox(root, new Vector3(0f, 0.55f, 0f), new Vector3(0.62f, 1.1f, 1.95f));
                motos.Add(SavePrefab(root, name));
            }
            motoPrefabs = motos.ToArray();

            var bar = new GameObject("L07_Barrera");
            Renderable(bar.transform, "Barrera", BarrierMesh("L07_Barrera"), M("M_L07_OrangePlastic"), M("M_L07_WhiteBand"));
            AddBox(bar, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 0.45f));
            barrierPrefab = SavePrefab(bar, "L07_Barrera");

            var drum = new GameObject("L07_Tambo");
            Renderable(drum.transform, "Tambo", DrumMesh("L07_Tambo"), M("M_L07_OrangePlastic"), M("M_L07_WhiteBand"), M("M_L07_RubberBlack"));
            AddBox(drum, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 1f, 0.6f));
            drumPrefab = SavePrefab(drum, "L07_Tambo");

            var can = new GameObject("L07_Techado");
            Renderable(can.transform, "Techado", CanopyMesh("L07_Techado", 5.2f, 5.6f), M("M_L07_PoleWhite"), M("M_L07_Corrugated"));
            foreach (float x in new[] { -2.6f, 2.6f })
                foreach (float z in new[] { -2.8f, 2.8f })
                    AddBox(can, new Vector3(x, 1.2f, z), new Vector3(0.1f, 2.4f, 0.1f));
            canopyPrefab = SavePrefab(can, "L07_Techado");
            Report.Add("Detalles de la UTEZ: 3 árboles de hoja ancha, agave, 4 motos, barrera naranja, tambo, techado de lámina; luminarias LED y faroles de globo.");
        }

        static GameObject Tree(Transform parent, Vector3 pos, int variant = -1)
        {
            var prefab = treePrefabs[variant < 0 ? rng.Next(treePrefabs.Length) : variant % treePrefabs.Length];
            var go = Clone(prefab, parent, pos, Quaternion.Euler(0f, Rf(0f, 360f), 0f));
            go.transform.localScale = Vector3.one * Rf(0.9f, 1.1f);
            return go;
        }

        // =====================================================================================================
        // Elementos de las piezas especiales
        // =====================================================================================================
        /// <summary>Alas rojas en V junto a la fuente (foto 1): dos planos inclinados que se abren hacia arriba.</summary>
        static void RedWings(Transform parent, Vector3 pos, float yaw)
        {
            var root = Group("AlasRojas", parent);
            root.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                var wing = Box(root, "Ala", new Vector3(0.14f, 1.25f, 2.2f), M("M_L07_RedUtez"), pos, 0f, false,
                    new Vector3(0f, yaw + s * 22f, s * 28f));
                wing.transform.position = pos + Quaternion.Euler(0f, yaw, 0f) * new Vector3(s * 0.32f, 0.05f, 0f);
            }
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.6f, 0f);
            col.size = new Vector3(1.6f, 1.2f, 2.2f);
        }

        /// <summary>Bloque rojo con la placa «2030» (foto 1).</summary>
        static void Block2030(Transform parent, Vector3 pos, float yaw)
        {
            var root = Group("Bloque2030", parent);
            root.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Box(root, "Bloque", new Vector3(1.3f, 1.15f, 0.7f), M("M_L07_RedUtez"), pos, yaw);
            var plate = Box(root, "Placa", new Vector3(0.9f, 0.32f, 0.02f), M("M_L07_SignWhite"), pos + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.72f, -0.36f), yaw, false);
            var tm = KitBuilder.Text(root, "2030", 0.2f, new Color(0.12f, 0.12f, 0.12f), new Vector3(0f, 0.88f, -0.375f));
            tm.transform.localRotation = Quaternion.identity;
        }

        /// <summary>Barda de pilares de piedra volcánica con reja roja de tablillas (fondo de la foto 1).</summary>
        static void StoneFence(Transform parent, Vector3 a, Vector3 b)
        {
            var root = Group("BardaPiedra", parent);
            Vector3 d = b - a; float len = d.magnitude; Vector3 dir = d / len;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 3.6f));
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = a + d * (i / (float)n);
                Box(root, "Pilar", new Vector3(0.6f, 1.5f, 0.6f), M("M_L07_StoneWall"), p, yaw);
                if (i == n) break;
                Vector3 q = a + d * ((i + 0.5f) / (float)n);
                float span = len / n - 0.6f;
                Box(root, "Zocalo", new Vector3(0.35f, 0.35f, span), M("M_L07_StoneWall"), q, yaw, false);
                for (float s = -span * 0.5f + 0.1f; s < span * 0.5f; s += 0.22f)
                    Box(root, "Tablilla", new Vector3(0.05f, 1.0f, 0.12f), M("M_L07_StuccoRed"), q + dir * s + Vector3.up * 0.35f, yaw, false);
            }
            var col = new GameObject("BardaCollider");
            col.transform.SetParent(root, false);
            col.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(dir));
            var bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.75f, 0f);
            bc.size = new Vector3(0.6f, 1.5f, len + 0.6f);
        }

        /// <summary>Barreras naranjas y un par de tambos (obra o acceso cerrado).</summary>
        static void Barriers(Transform parent, Vector3 pos, float yaw, int count = 3, bool drums = true)
        {
            var r = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < count; i++)
                Clone(barrierPrefab, parent, pos + r * new Vector3((i - (count - 1) * 0.5f) * 1.25f, 0f, 0f), Quaternion.Euler(0f, yaw + Rf(-4f, 4f), 0f));
            if (!drums) return;
            Clone(drumPrefab, parent, pos + r * new Vector3(count * 0.65f + 0.6f, 0f, Rf(-0.3f, 0.3f)), Quaternion.Euler(0f, Rf(0f, 360f), 0f));
            Clone(drumPrefab, parent, pos + r * new Vector3(-count * 0.65f - 0.6f, 0f, Rf(-0.3f, 0.3f)), Quaternion.Euler(0f, Rf(0f, 360f), 0f));
        }

        /// <summary>Señal de cruce peatonal (rombo amarillo, foto 2).</summary>
        static void CrossingSign(Transform parent, Vector3 pos, float yaw)
        {
            var root = Group("SenalPeatonal", parent);
            root.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Box(root, "Poste", new Vector3(0.06f, 2.3f, 0.06f), M("M_L07_PoleWhite"), pos, yaw);
            Box(root, "Rombo", new Vector3(0.6f, 0.6f, 0.03f), M("M_L07_SignYellow"), pos + Vector3.up * 2.05f + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, 0.05f), 0f, false,
                new Vector3(0f, yaw, 45f));
        }

        // ---------- Pieza especial: acceso con muros (foto 5) ----------
        static void BuildAccessPiece()
        {
            var root = Piece("acceso_muros", 1.1f);
            var t = root.transform;
            var marks = new Marks();
            // Muro de contención de piedra volcánica y, encima, una terraza con pasto y muros rojos.
            Box(t, "MuroPiedra", new Vector3(26f, 1.0f, 0.5f), M("M_L07_StoneWall"), new Vector3(-3f, 0f, 11.75f));
            Box(t, "MuroPiedra_Lateral", new Vector3(0.5f, 1.0f, 18f), M("M_L07_StoneWall"), new Vector3(-15.75f, 0f, 3f));
            Box(t, "Terraza", new Vector3(26f, 1.0f, 4.6f), M("M_L07_Concrete"), new Vector3(-3f, 0f, 14.3f));
            Box(t, "TerrazaPasto", new Vector3(25.6f, 0.03f, 4.2f), M("M_L07_Grass"), new Vector3(-3f, 1.0f, 14.3f), 0f, false);
            Box(t, "MuroRojo_A", new Vector3(11f, 2.5f, 0.3f), M("M_L07_StuccoRed"), new Vector3(-9.5f, 1.0f, 16.3f));
            Box(t, "MuroRojo_B", new Vector3(7f, 2.0f, 0.3f), M("M_L07_StuccoRed"), new Vector3(4.5f, 1.0f, 16.3f));
            Box(t, "MuroRojo_Remate", new Vector3(0.3f, 2.5f, 4f), M("M_L07_StuccoRed"), new Vector3(-4.2f, 1.0f, 14.3f));
            Tree(t, new Vector3(-12f, 1.03f, 14f), 0);
            Tree(t, new Vector3(1.5f, 1.03f, 14.6f), 2);
            Clone(agavePrefab, t, new Vector3(-7f, 1.03f, 13.4f), Quaternion.identity);
            FlatAnchor(t, "Sobre el muro de piedra", new Vector3(-6f, 1.006f, 11.65f));
            WallAnchor(t, "Muro de piedra", new Vector3(5f, 0.6f, 11.5f - 0.02f), Vector3.back);

            // Cajones frente al muro, con líneas amarillas, como en la foto.
            for (int i = 0; i <= 9; i++)
            {
                float x = -14.5f + i * 2.6f;
                marks.Line(DecYellow, new Vector3(x, 0, 11.4f), new Vector3(x, 0, 6.4f));
            }
            PieceCar(t, "SUV", new Vector3(-10.6f, 0f, 8.9f), 180f, "Silver");
            PieceCar(t, "Sedan", new Vector3(-8f, 0f, 8.9f), 180f, "Gray");
            PieceCar(t, "Hatch", new Vector3(3.7f, 0f, 8.9f), 180f, null, true);
            HideCar(t, new Vector3(6.3f, 0f, 8.9f), 180f, Vector3.back);
            // Luminaria potente en la orilla (la de la foto) y una muerta.
            Lamp(t, roadLampSingle, new Vector3(-1.6f, 1.0f, 12.6f), 180f);
            Lamp(t, pathLamp, new Vector3(-14.8f, 0f, -12f), 0f, LampState.Dead);
            // Asfalto viejo: grietas largas y una hoja de árbol suelta.
            for (int i = 0; i < 18; i++) marks.Quad(DecCrack, new Vector3(Rf(-15f, 15f), 0, Rf(-15f, 6f)), Rf(2f, 6f), Rf(2f, 6f), Rf(0f, 360f));
            Barriers(t, new Vector3(10f, 0f, -12f), 90f, 2);
            Tree(t, new Vector3(13.5f, 0f, -14f), 1);
            marks.Save(t, "L07_Marks_Acceso");
            setPieces.Add(SavePiece(root));
        }
    }
}
