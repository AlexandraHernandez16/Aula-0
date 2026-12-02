using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Nivel 7 — generadores de mallas low-poly (estilo del GDD: sombreado plano, pocas caras): autos por perfil extruido,
    /// palmeras, luminarias, la fuente de la UTEZ, partes del guardia, conos de luz, halos y bancos de niebla.
    /// Todas se guardan como assets en Art/Models/Level07 (prefijo L07_) y se reescriben en cada construcción conservando su GUID.
    /// </summary>
    public static partial class Level07Builder
    {
        // =====================================================================================================
        // Constructor de mallas con submallas y sombreado plano
        // =====================================================================================================
        sealed class MB
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color> col = new List<Color>();
            public readonly List<Vector4> uv1 = new List<Vector4>();
            public readonly List<int>[] sub;
            public Color color = Color.white;

            public MB(int submeshes)
            {
                sub = new List<int>[Mathf.Max(1, submeshes)];
                for (int i = 0; i < sub.Length; i++) sub[i] = new List<int>();
            }

            int Add(Vector3 p, Vector3 normal, Vector2 t)
            {
                v.Add(p); n.Add(normal); uv.Add(t); col.Add(color); uv1.Add(Vector4.zero);
                return v.Count - 1;
            }

            /// <summary>Triángulo plano; si se da una dirección "hacia afuera", se corrige el sentido para que mire hacia ella.</summary>
            public void Tri(int s, Vector3 a, Vector3 b, Vector3 c, Vector3? outward = null, Vector2? ua = null, Vector2? ub = null, Vector2? uc = null)
            {
                Vector3 nrm = Vector3.Cross(b - a, c - a);
                if (nrm.sqrMagnitude < 1e-12f) return;
                if (outward.HasValue && Vector3.Dot(nrm, outward.Value) < 0f) { var tmp = b; b = c; c = tmp; var tu = ub; ub = uc; uc = tu; nrm = -nrm; }
                nrm.Normalize();
                int i0 = Add(a, nrm, ua ?? Vector2.zero), i1 = Add(b, nrm, ub ?? new Vector2(1, 0)), i2 = Add(c, nrm, uc ?? new Vector2(1, 1));
                sub[s].Add(i0); sub[s].Add(i1); sub[s].Add(i2);
            }

            /// <summary>Cuadro a-b-c-d (en orden alrededor de la cara).</summary>
            public void Quad(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3? outward = null, Vector2? ua = null, Vector2? ub = null, Vector2? uc = null, Vector2? ud = null)
            {
                Vector3 nrm = Vector3.Cross(b - a, c - a);
                if (nrm.sqrMagnitude < 1e-12f) nrm = Vector3.Cross(c - a, d - a);
                if (outward.HasValue && Vector3.Dot(nrm, outward.Value) < 0f)
                {
                    var tb = b; b = d; d = tb; var tu = ub; ub = ud; ud = tu; nrm = -nrm;
                }
                nrm.Normalize();
                int i0 = Add(a, nrm, ua ?? new Vector2(0, 0)), i1 = Add(b, nrm, ub ?? new Vector2(0, 1)), i2 = Add(c, nrm, uc ?? new Vector2(1, 1)), i3 = Add(d, nrm, ud ?? new Vector2(1, 0));
                sub[s].Add(i0); sub[s].Add(i1); sub[s].Add(i2);
                sub[s].Add(i0); sub[s].Add(i2); sub[s].Add(i3);
            }

            /// <summary>Caja orientada (centro, tamaño, rotación). UV en metros (escala uvScale).</summary>
            public void Box(int s, Vector3 center, Vector3 size, Quaternion rot, float uvScale = 1f)
            {
                Vector3 h = size * 0.5f;
                Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
                var faces = new[]
                {
                    (P(-1,-1, 1), P(-1, 1, 1), P( 1, 1, 1), P( 1,-1, 1), rot * Vector3.forward, size.x, size.y),
                    (P( 1,-1,-1), P( 1, 1,-1), P(-1, 1,-1), P(-1,-1,-1), rot * Vector3.back, size.x, size.y),
                    (P( 1,-1, 1), P( 1, 1, 1), P( 1, 1,-1), P( 1,-1,-1), rot * Vector3.right, size.z, size.y),
                    (P(-1,-1,-1), P(-1, 1,-1), P(-1, 1, 1), P(-1,-1, 1), rot * Vector3.left, size.z, size.y),
                    (P(-1, 1, 1), P(-1, 1,-1), P( 1, 1,-1), P( 1, 1, 1), rot * Vector3.up, size.x, size.z),
                    (P(-1,-1,-1), P(-1,-1, 1), P( 1,-1, 1), P( 1,-1,-1), rot * Vector3.down, size.x, size.z),
                };
                foreach (var f in faces)
                {
                    float u = f.Item6 * uvScale, w = f.Item7 * uvScale;
                    Quad(s, f.Item1, f.Item2, f.Item3, f.Item4, f.Item5, new Vector2(0, 0), new Vector2(0, w), new Vector2(u, w), new Vector2(u, 0));
                }
            }

            public void Box(int s, Vector3 center, Vector3 size) => Box(s, center, size, Quaternion.identity);

            /// <summary>Tronco de pirámide rectangular de pie (base en y0, ancho/fondo abajo y arriba).</summary>
            public void Taper(int s, Vector3 baseCenter, float w0, float d0, float w1, float d1, float height, Quaternion rot)
            {
                Vector3 P(float x, float y, float z) => baseCenter + rot * new Vector3(x, y, z);
                var b = new[] { P(-w0 / 2, 0, -d0 / 2), P(w0 / 2, 0, -d0 / 2), P(w0 / 2, 0, d0 / 2), P(-w0 / 2, 0, d0 / 2) };
                var t = new[] { P(-w1 / 2, height, -d1 / 2), P(w1 / 2, height, -d1 / 2), P(w1 / 2, height, d1 / 2), P(-w1 / 2, height, d1 / 2) };
                Vector3 c = baseCenter + rot * new Vector3(0, height * 0.5f, 0);
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Quad(s, b[i], t[i], t[j], b[j], ((b[i] + b[j] + t[i] + t[j]) * 0.25f) - c);
                }
                Quad(s, t[0], t[1], t[2], t[3], rot * Vector3.up);
                Quad(s, b[0], b[1], b[2], b[3], rot * Vector3.down);
            }

            /// <summary>Cilindro (o cono truncado) entre a y b. smooth = normales suaves en el costado.</summary>
            public void Cylinder(int s, Vector3 a, Vector3 b, float ra, float rb, int sides, bool caps = true, bool smooth = false, float angleOffset = 0f)
            {
                Vector3 axis = b - a;
                if (axis.sqrMagnitude < 1e-8f) return;
                Vector3 dir = axis.normalized;
                Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
                Vector3 side2 = Vector3.Cross(dir, side);
                Vector3 Ring(float r, float ang) => side * (Mathf.Cos(ang) * r) + side2 * (Mathf.Sin(ang) * r);
                for (int i = 0; i < sides; i++)
                {
                    float a0 = angleOffset + i * Mathf.PI * 2f / sides, a1 = angleOffset + (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 p0 = a + Ring(ra, a0), p1 = a + Ring(ra, a1), q0 = b + Ring(rb, a0), q1 = b + Ring(rb, a1);
                    Vector3 outward = Ring(1f, (a0 + a1) * 0.5f);
                    if (!smooth) Quad(s, p0, q0, q1, p1, outward, new Vector2(i / (float)sides, 0), new Vector2(i / (float)sides, 1), new Vector2((i + 1) / (float)sides, 1), new Vector2((i + 1) / (float)sides, 0));
                    else
                    {
                        Vector3 n0 = Ring(1f, a0), n1 = Ring(1f, a1);
                        int i0 = Add(p0, n0, new Vector2(i / (float)sides, 0)), i1 = Add(q0, n0, new Vector2(i / (float)sides, 1));
                        int i2 = Add(q1, n1, new Vector2((i + 1) / (float)sides, 1)), i3 = Add(p1, n1, new Vector2((i + 1) / (float)sides, 0));
                        Vector3 nrm = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]);
                        if (Vector3.Dot(nrm, outward) >= 0f) { sub[s].Add(i0); sub[s].Add(i1); sub[s].Add(i2); sub[s].Add(i0); sub[s].Add(i2); sub[s].Add(i3); }
                        else { sub[s].Add(i0); sub[s].Add(i2); sub[s].Add(i1); sub[s].Add(i0); sub[s].Add(i3); sub[s].Add(i2); }
                    }
                    if (caps)
                    {
                        if (ra > 0.0001f) Tri(s, a, p0, p1, -dir);
                        if (rb > 0.0001f) Tri(s, b, q0, q1, dir);
                    }
                }
            }

            /// <summary>Superficie de revolución alrededor de Y (perfil r,y), centrada en "center".</summary>
            public void Lathe(int s, Vector3 center, Vector2[] profile, int sides, float angleFrom = 0f, float angleTo = 360f, bool outwardIsUp = false)
            {
                float a0r = angleFrom * Mathf.Deg2Rad, a1r = angleTo * Mathf.Deg2Rad;
                for (int i = 0; i < sides; i++)
                {
                    float t0 = Mathf.Lerp(a0r, a1r, i / (float)sides), t1 = Mathf.Lerp(a0r, a1r, (i + 1) / (float)sides);
                    for (int k = 0; k < profile.Length - 1; k++)
                    {
                        Vector2 pa = profile[k], pb = profile[k + 1];
                        Vector3 A0 = center + new Vector3(Mathf.Cos(t0) * pa.x, pa.y, Mathf.Sin(t0) * pa.x);
                        Vector3 A1 = center + new Vector3(Mathf.Cos(t1) * pa.x, pa.y, Mathf.Sin(t1) * pa.x);
                        Vector3 B0 = center + new Vector3(Mathf.Cos(t0) * pb.x, pb.y, Mathf.Sin(t0) * pb.x);
                        Vector3 B1 = center + new Vector3(Mathf.Cos(t1) * pb.x, pb.y, Mathf.Sin(t1) * pb.x);
                        // Normal del perfil en 2D (girada 90°): hacia afuera del sólido de revolución.
                        Vector2 e = pb - pa;
                        Vector2 n2 = new Vector2(e.y, -e.x);
                        float mid = (t0 + t1) * 0.5f;
                        Vector3 outward = new Vector3(Mathf.Cos(mid) * n2.x, n2.y, Mathf.Sin(mid) * n2.x);
                        if (outwardIsUp) outward = -outward;
                        if ((A0 - A1).sqrMagnitude < 1e-10f) Tri(s, A0, B0, B1, outward);
                        else if ((B0 - B1).sqrMagnitude < 1e-10f) Tri(s, A0, B0, A1, outward);
                        else Quad(s, A0, B0, B1, A1, outward);
                    }
                }
            }

            /// <summary>Polígono plano (convexo o no) triangulado por recorte de orejas.</summary>
            public void Polygon(int s, IList<Vector3> pts, Vector3 outward, Func<Vector3, Vector2> uvOf = null)
            {
                var idx = new List<int>();
                for (int i = 0; i < pts.Count; i++) idx.Add(i);
                // Proyección al plano perpendicular a "outward".
                Vector3 nn = outward.normalized;
                Vector3 ax = Vector3.Cross(nn, Mathf.Abs(nn.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                Vector3 ay = Vector3.Cross(nn, ax);
                Vector2 P2(int i) => new Vector2(Vector3.Dot(pts[i], ax), Vector3.Dot(pts[i], ay));
                float area = 0f;
                for (int i = 0; i < pts.Count; i++) { var p = P2(i); var q = P2((i + 1) % pts.Count); area += p.x * q.y - q.x * p.y; }
                bool ccw = area > 0f;
                int guard = 0;
                while (idx.Count > 3 && guard++ < 500)
                {
                    bool clipped = false;
                    for (int k = 0; k < idx.Count; k++)
                    {
                        int i0 = idx[(k + idx.Count - 1) % idx.Count], i1 = idx[k], i2 = idx[(k + 1) % idx.Count];
                        Vector2 a = P2(i0), b = P2(i1), c = P2(i2);
                        float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                        if (ccw ? cross <= 1e-7f : cross >= -1e-7f) continue;
                        bool inside = false;
                        foreach (int j in idx)
                        {
                            if (j == i0 || j == i1 || j == i2) continue;
                            if (PointInTri(P2(j), a, b, c)) { inside = true; break; }
                        }
                        if (inside) continue;
                        Tri(s, pts[i0], pts[i1], pts[i2], outward, uvOf?.Invoke(pts[i0]), uvOf?.Invoke(pts[i1]), uvOf?.Invoke(pts[i2]));
                        idx.RemoveAt(k);
                        clipped = true;
                        break;
                    }
                    if (!clipped) break;
                }
                if (idx.Count == 3) Tri(s, pts[idx[0]], pts[idx[1]], pts[idx[2]], outward, uvOf?.Invoke(pts[idx[0]]), uvOf?.Invoke(pts[idx[1]]), uvOf?.Invoke(pts[idx[2]]));
            }

            static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
            {
                float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
                float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
                float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
                bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                return !(neg && pos);
            }

            /// <summary>Cuadro "billboard": todos los vértices en el centro; la esquina, el tamaño y el crecimiento van en uv1.</summary>
            public void Billboard(Vector3 center, float size, float grow, Color c)
            {
                int start = v.Count;
                var corners = new[] { new Vector2(-0.5f, -0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, -0.5f) };
                foreach (var k in corners)
                {
                    v.Add(center); n.Add(Vector3.up); uv.Add(k + new Vector2(0.5f, 0.5f)); col.Add(c);
                    uv1.Add(new Vector4(k.x, k.y, size, grow));
                }
                sub[0].Add(start); sub[0].Add(start + 1); sub[0].Add(start + 2);
                sub[0].Add(start); sub[0].Add(start + 2); sub[0].Add(start + 3);
            }

            /// <summary>Banco de niebla: base en "center", esquina x de -0.5 a 0.5 e y de 0 a 1, ancho y alto en uv1.</summary>
            public void MistCard(Vector3 center, float width, float height, Color c)
            {
                int start = v.Count;
                var corners = new[] { new Vector2(-0.5f, 0f), new Vector2(-0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f) };
                foreach (var k in corners)
                {
                    v.Add(center); n.Add(Vector3.up); uv.Add(new Vector2(k.x + 0.5f, k.y)); col.Add(c);
                    uv1.Add(new Vector4(k.x, k.y, width, height));
                }
                sub[0].Add(start); sub[0].Add(start + 1); sub[0].Add(start + 2);
                sub[0].Add(start); sub[0].Add(start + 2); sub[0].Add(start + 3);
            }

            public Mesh ToMesh(string name, bool lightmapUV = false, bool keepUv1 = false, bool colors = false, Bounds? bounds = null)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                if (colors) m.SetColors(col);
                if (keepUv1) m.SetUVs(1, uv1);
                m.subMeshCount = sub.Length;
                for (int i = 0; i < sub.Length; i++) m.SetTriangles(sub[i], i, true);
                if (lightmapUV && !keepUv1)
                {
                    UnwrapParam.SetDefaults(out UnwrapParam unwrap);
                    unwrap.packMargin = 0.01f;
                    Unwrapping.GenerateSecondaryUVSet(m, unwrap);
                }
                m.RecalculateBounds();
                if (bounds.HasValue) m.bounds = bounds.Value;
                return m;
            }
        }

        static readonly Dictionary<string, Mesh> BoxCache = new Dictionary<string, Mesh>();

        /// <summary>
        /// Caja con pivote en la base, UV en metros (una repetición cada <paramref name="meters"/>) y UV2 de lightmap. Igual que
        /// MeshFactory.Box pero guardada en Art/Models/Level07 para no llenar la carpeta compartida Blockout.
        /// </summary>
        static Mesh L07Box(float w, float h, float d, float meters = 1f)
        {
            string key = string.Format(System.Globalization.CultureInfo.InvariantCulture, "L07_Box_{0:0.###}x{1:0.###}x{2:0.###}_m{3:0.##}", w, h, d, meters).Replace('.', 'p');
            if (BoxCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(ModelFolder + "/" + key + ".asset");
            if (existing != null) { BoxCache[key] = existing; return existing; }
            var mb = new MB(1);
            mb.Box(0, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), Quaternion.identity, 1f / meters);
            var mesh = SaveMesh(mb.ToMesh(key, true));
            BoxCache[key] = mesh;
            return mesh;
        }

        static Mesh SaveMesh(Mesh mesh)
        {
            if (AssetDatabase.Contains(mesh)) return mesh; // ya es un asset (no copiar sobre sí misma)
            EdUtil.EnsureFolder(ModelFolder);
            string path = ModelFolder + "/" + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            existing.name = mesh.name;
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }

        // =====================================================================================================
        // Autos: perfil lateral (z adelante, y arriba) extruido a lo ancho
        // =====================================================================================================
        // Submallas: 0 carrocería (color), 1 vidrio, 2 molduras/negro, 3 llanta, 4 rin/cromo, 5 faros, 6 calaveras, 7 placas, 8 interior/corte.
        public const int SubBody = 0, SubGlass = 1, SubTrim = 2, SubTire = 3, SubRim = 4, SubHead = 5, SubTail = 6, SubPlate = 7, SubVoid = 8, CarSubmeshes = 9;

        class CarSpec
        {
            public string name;
            public float halfWidth, cabinHalfBelt, cabinHalfRoof, clearance, wheelR, wheelBase, wheelX, wheelW = 0.22f;
            public Vector2[] lower;   // perfil de la carrocería baja (polígono cerrado)
            public Vector2[] cabin;   // perfil de la cabina (polígono cerrado, sobre la línea de cintura)
            public float[] doorSeams; // z de las juntas de puertas
            public float headY, tailY, frontZ, rearZ, beltY, hoodY;
            public bool suv;
            // Rasgos de los modelos con identidad propia (sedán GT, crossover, hatch deportivo). Todo apagado por defecto: los
            // autos genéricos no cambian.
            public bool twoToneRoof;   // techo y postes negros
            public bool cladding;      // molduras negras en arcos y faldones
            public bool bigGrille;     // parrilla grande trapezoidal con patrón de celdas
            public bool chromeGrille;  // celdas de la parrilla cromadas (si no, negras)
            public bool slimLights;    // faros delgados y alargados
            public bool boomerang;     // luz diurna vertical bajo el faro
            public bool silverSkid;    // protector plateado bajo la defensa
            public bool spoiler;       // alerón sobre el medallón
            public bool lightBar;      // calaveras unidas por una barra
            public float Length => frontZ - rearZ;
            public float RoofY { get { float m = 0; foreach (var p in cabin) m = Mathf.Max(m, p.y); return m; } }
        }

        static CarSpec Sedan() => new CarSpec
        {
            name = "Sedan", halfWidth = 0.88f, cabinHalfBelt = 0.8f, cabinHalfRoof = 0.66f, clearance = 0.17f, wheelR = 0.31f, wheelBase = 2.62f, wheelX = 0.76f,
            lower = new[] { new Vector2(2.05f, 0.17f), new Vector2(2.22f, 0.22f), new Vector2(2.25f, 0.46f), new Vector2(2.18f, 0.7f), new Vector2(1.95f, 0.8f), new Vector2(0.85f, 0.9f),
                            new Vector2(-1.3f, 0.92f), new Vector2(-2.08f, 0.87f), new Vector2(-2.22f, 0.7f), new Vector2(-2.25f, 0.43f), new Vector2(-2.2f, 0.22f), new Vector2(-2.05f, 0.17f) },
            cabin = new[] { new Vector2(0.85f, 0.9f), new Vector2(0.05f, 1.4f), new Vector2(-0.95f, 1.42f), new Vector2(-1.32f, 0.92f) },
            doorSeams = new[] { 0.95f, -0.25f, -1.25f }, headY = 0.62f, tailY = 0.72f, frontZ = 2.25f, rearZ = -2.25f, beltY = 0.9f, hoodY = 0.82f,
        };

        static CarSpec Hatch() => new CarSpec
        {
            name = "Hatch", halfWidth = 0.85f, cabinHalfBelt = 0.78f, cabinHalfRoof = 0.66f, clearance = 0.16f, wheelR = 0.3f, wheelBase = 2.45f, wheelX = 0.74f,
            lower = new[] { new Vector2(1.82f, 0.16f), new Vector2(1.97f, 0.21f), new Vector2(2.0f, 0.45f), new Vector2(1.93f, 0.68f), new Vector2(1.72f, 0.78f), new Vector2(0.75f, 0.88f),
                            new Vector2(-1.9f, 0.9f), new Vector2(-1.98f, 0.82f), new Vector2(-2.0f, 0.45f), new Vector2(-1.95f, 0.21f), new Vector2(-1.82f, 0.16f) },
            cabin = new[] { new Vector2(0.75f, 0.88f), new Vector2(-0.05f, 1.43f), new Vector2(-1.5f, 1.45f), new Vector2(-1.9f, 0.92f) },
            doorSeams = new[] { 0.8f, -0.4f }, headY = 0.6f, tailY = 0.72f, frontZ = 2.0f, rearZ = -2.0f, beltY = 0.88f, hoodY = 0.8f,
        };

        static CarSpec Suv() => new CarSpec
        {
            name = "SUV", halfWidth = 0.96f, cabinHalfBelt = 0.9f, cabinHalfRoof = 0.8f, clearance = 0.5f, wheelR = 0.42f, wheelBase = 2.85f, wheelX = 0.83f, wheelW = 0.28f, suv = true,
            lower = new[] { new Vector2(2.2f, 0.5f), new Vector2(2.36f, 0.55f), new Vector2(2.4f, 0.85f), new Vector2(2.32f, 1.1f), new Vector2(2.1f, 1.2f), new Vector2(1.05f, 1.27f),
                            new Vector2(-2.15f, 1.28f), new Vector2(-2.36f, 1.22f), new Vector2(-2.4f, 0.85f), new Vector2(-2.36f, 0.55f), new Vector2(-2.2f, 0.5f) },
            cabin = new[] { new Vector2(1.05f, 1.27f), new Vector2(0.3f, 1.88f), new Vector2(-2.05f, 1.9f), new Vector2(-2.25f, 1.3f) },
            doorSeams = new[] { 1.1f, -0.15f, -1.4f }, headY = 1.0f, tailY = 1.12f, frontZ = 2.4f, rearZ = -2.4f, beltY = 1.27f, hoodY = 1.2f,
        };

        static CarSpec Van() => new CarSpec
        {
            name = "Van", halfWidth = 0.95f, cabinHalfBelt = 0.92f, cabinHalfRoof = 0.84f, clearance = 0.22f, wheelR = 0.33f, wheelBase = 3.0f, wheelX = 0.82f,
            lower = new[] { new Vector2(2.2f, 0.22f), new Vector2(2.45f, 0.25f), new Vector2(2.48f, 0.6f), new Vector2(2.42f, 1.0f),
                            new Vector2(-2.4f, 1.05f), new Vector2(-2.45f, 0.6f), new Vector2(-2.42f, 0.25f), new Vector2(-2.2f, 0.22f) },
            cabin = new[] { new Vector2(2.42f, 1.0f), new Vector2(1.95f, 1.95f), new Vector2(-2.36f, 2.0f), new Vector2(-2.42f, 1.05f) },
            doorSeams = new[] { 1.5f, 0.6f, -0.9f }, headY = 0.72f, tailY = 0.85f, frontZ = 2.48f, rearZ = -2.45f, beltY = 1.0f, hoodY = 1.0f,
        };

        /// <summary>Sedán deportivo bajo de techo inclinado (estilo de los sedanes GT amarillos).</summary>
        static CarSpec GtSedan() => new CarSpec
        {
            name = "SedanGT", halfWidth = 0.92f, cabinHalfBelt = 0.82f, cabinHalfRoof = 0.64f, clearance = 0.15f, wheelR = 0.32f, wheelBase = 2.68f, wheelX = 0.8f, wheelW = 0.24f,
            lower = new[] { new Vector2(2.15f, 0.15f), new Vector2(2.32f, 0.2f), new Vector2(2.37f, 0.4f), new Vector2(2.3f, 0.6f), new Vector2(2.02f, 0.72f), new Vector2(0.8f, 0.85f),
                            new Vector2(-1.55f, 0.9f), new Vector2(-2.22f, 0.86f), new Vector2(-2.33f, 0.7f), new Vector2(-2.37f, 0.42f), new Vector2(-2.3f, 0.2f), new Vector2(-2.15f, 0.15f) },
            cabin = new[] { new Vector2(0.8f, 0.85f), new Vector2(-0.1f, 1.36f), new Vector2(-0.85f, 1.38f), new Vector2(-1.9f, 0.9f) },
            doorSeams = new[] { 0.85f, -0.35f, -1.4f }, headY = 0.62f, tailY = 0.76f, frontZ = 2.37f, rearZ = -2.37f, beltY = 0.85f, hoodY = 0.78f,
            bigGrille = true, slimLights = true, lightBar = true,
        };

        /// <summary>Crossover compacto y alto con techo negro y molduras (estilo de los crossovers azules).</summary>
        static CarSpec Crossover() => new CarSpec
        {
            name = "Crossover", halfWidth = 0.89f, cabinHalfBelt = 0.84f, cabinHalfRoof = 0.72f, clearance = 0.25f, wheelR = 0.34f, wheelBase = 2.5f, wheelX = 0.77f, wheelW = 0.24f,
            lower = new[] { new Vector2(1.85f, 0.25f), new Vector2(1.98f, 0.3f), new Vector2(2.0f, 0.6f), new Vector2(1.95f, 0.88f), new Vector2(1.74f, 0.98f), new Vector2(0.78f, 1.05f),
                            new Vector2(-1.85f, 1.06f), new Vector2(-1.98f, 0.98f), new Vector2(-2.0f, 0.6f), new Vector2(-1.97f, 0.3f), new Vector2(-1.85f, 0.25f) },
            cabin = new[] { new Vector2(0.78f, 1.05f), new Vector2(0.08f, 1.55f), new Vector2(-1.55f, 1.58f), new Vector2(-1.95f, 1.08f) },
            doorSeams = new[] { 0.85f, -0.3f, -1.3f }, headY = 0.86f, tailY = 0.95f, frontZ = 2.0f, rearZ = -2.0f, beltY = 1.05f, hoodY = 0.98f,
            twoToneRoof = true, cladding = true, bigGrille = true, chromeGrille = true, slimLights = true, boomerang = true, silverSkid = true,
        };

        /// <summary>Hatchback compacto deportivo con alerón y bajos negros (estilo de los hatch verde lima).</summary>
        static CarSpec HatchSport() => new CarSpec
        {
            name = "HatchSport", halfWidth = 0.87f, cabinHalfBelt = 0.8f, cabinHalfRoof = 0.66f, clearance = 0.17f, wheelR = 0.31f, wheelBase = 2.55f, wheelX = 0.75f,
            lower = new[] { new Vector2(1.9f, 0.17f), new Vector2(2.05f, 0.22f), new Vector2(2.08f, 0.46f), new Vector2(2.0f, 0.68f), new Vector2(1.78f, 0.8f), new Vector2(0.78f, 0.9f),
                            new Vector2(-1.95f, 0.95f), new Vector2(-2.05f, 0.88f), new Vector2(-2.08f, 0.5f), new Vector2(-2.03f, 0.22f), new Vector2(-1.9f, 0.17f) },
            cabin = new[] { new Vector2(0.78f, 0.9f), new Vector2(-0.05f, 1.42f), new Vector2(-1.5f, 1.44f), new Vector2(-1.98f, 0.95f) },
            doorSeams = new[] { 0.85f, -0.35f, -1.4f }, headY = 0.68f, tailY = 0.84f, frontZ = 2.08f, rearZ = -2.08f, beltY = 0.9f, hoodY = 0.82f,
            cladding = true, slimLights = true, spoiler = true,
        };

        /// <summary>Recorta un polígono 2D (z,y) y se queda con la parte z >= cutZ (autos "cortados").</summary>
        static Vector2[] ClipFront(Vector2[] poly, float cutZ)
        {
            var output = new List<Vector2>();
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                bool ina = a.x >= cutZ, inb = b.x >= cutZ;
                if (ina) output.Add(a);
                if (ina != inb)
                {
                    float t = (cutZ - a.x) / (b.x - a.x);
                    output.Add(Vector2.Lerp(a, b, t));
                }
            }
            return output.ToArray();
        }

        /// <summary>Extruye un perfil cerrado (z,y) a lo ancho, con media anchura por vértice. Las caras laterales van a "sideSub".</summary>
        static void Extrude(MB mb, Vector2[] prof, Func<Vector2, float> halfW, int sideSub, Func<int, int> edgeSub, float cutZ = float.NegativeInfinity)
        {
            if (prof.Length < 3) return;
            Vector2 c2 = Vector2.zero;
            foreach (var p in prof) c2 += p;
            c2 /= prof.Length;
            var left = new List<Vector3>();
            var right = new List<Vector3>();
            foreach (var p in prof) { float w = halfW(p); left.Add(new Vector3(-w, p.y, p.x)); right.Add(new Vector3(w, p.y, p.x)); }
            mb.Polygon(sideSub, right, Vector3.right);
            mb.Polygon(sideSub, left, Vector3.left);
            for (int i = 0; i < prof.Length; i++)
            {
                int j = (i + 1) % prof.Length;
                Vector2 mid = (prof[i] + prof[j]) * 0.5f;
                Vector3 outward = new Vector3(0f, mid.y - c2.y, mid.x - c2.x);
                bool onCut = Mathf.Abs(prof[i].x - cutZ) < 0.001f && Mathf.Abs(prof[j].x - cutZ) < 0.001f;
                int s = onCut ? SubVoid : edgeSub(i);
                float len = Vector2.Distance(prof[i], prof[j]);
                mb.Quad(s, left[i], left[j], right[j], right[i], outward, new Vector2(0, 0), new Vector2(0, len), new Vector2(1, len), new Vector2(1, 0));
            }
        }

        /// <summary>
        /// Genera la malla de un auto. wheels=false: carrocería sin ruedas. cutZ: corta todo lo que quede detrás de cutZ
        /// (auto "a medio cargar") y tapa el corte con negro. unloaded=true se usa con un único material gris (sin texturas).
        /// </summary>
        static Mesh CarMesh(CarSpec c, string meshName, bool wheels = true, float cutZ = float.NegativeInfinity)
        {
            var mb = new MB(CarSubmeshes);
            bool cut = !float.IsNegativeInfinity(cutZ);
            var lower = cut ? ClipFront(c.lower, cutZ) : c.lower;
            var cabin = cut ? ClipFront(c.cabin, cutZ) : c.cabin;

            // Carrocería baja: esquinas redondeadas en planta (más angosta en los extremos).
            Func<Vector2, float> lowerW = p =>
            {
                float endT = Mathf.Max(Mathf.InverseLerp(c.frontZ - 0.25f, c.frontZ, p.x), Mathf.InverseLerp(c.rearZ + 0.25f, c.rearZ, p.x));
                return c.halfWidth * Mathf.Lerp(1f, 0.9f, endT);
            };
            int lowerCount = lower.Length;
            Extrude(mb, lower, lowerW, SubBody, i =>
            {
                Vector2 a = lower[i], b = lower[(i + 1) % lowerCount];
                float my = (a.y + b.y) * 0.5f;
                if (my < c.clearance + 0.12f) return SubTrim;                       // fondo y faldón
                if (Mathf.Abs(a.x - b.x) < 0.35f && my < c.clearance + 0.38f) return SubTrim; // defensas
                return SubBody;
            }, cut ? cutZ : float.NegativeInfinity);

            // Cabina: vidrio a los lados y en parabrisas/medallón; techo del color de la carrocería.
            float roofY = c.RoofY;
            Func<Vector2, float> cabinW = p => Mathf.Lerp(c.cabinHalfBelt, c.cabinHalfRoof, Mathf.InverseLerp(c.beltY, roofY, p.y));
            if (cabin.Length >= 3)
            {
                int cabinCount = cabin.Length;
                Extrude(mb, cabin, cabinW, SubGlass, i =>
                {
                    Vector2 a = cabin[i], b = cabin[(i + 1) % cabinCount];
                    if (Mathf.Abs(a.y - roofY) < 0.06f && Mathf.Abs(b.y - roofY) < 0.06f) return c.twoToneRoof ? SubTrim : SubBody; // techo
                    if (a.y < c.beltY + 0.05f && b.y < c.beltY + 0.05f) return SubBody;                 // base oculta
                    return SubGlass;
                }, cut ? cutZ : float.NegativeInfinity);

                // Postes A, B y C del color de la carrocería sobre los vidrios laterales.
                float roofFront = float.MinValue, roofRear = float.MaxValue;
                foreach (var p in cabin) if (Mathf.Abs(p.y - roofY) < 0.06f) { roofFront = Mathf.Max(roofFront, p.x); roofRear = Mathf.Min(roofRear, p.x); }
                float baseFront = float.MinValue, baseRear = float.MaxValue;
                foreach (var p in cabin) if (p.y < c.beltY + 0.05f) { baseFront = Mathf.Max(baseFront, p.x); baseRear = Mathf.Min(baseRear, p.x); }
                foreach (float sx in new[] { -1f, 1f })
                {
                    void Pillar(float zBase, float zTop, float width)
                    {
                        if (cut && Mathf.Min(zBase, zTop) - width < cutZ) return;
                        float wb = cabinW(new Vector2(0, c.beltY)) + 0.008f, wt = cabinW(new Vector2(0, roofY)) + 0.008f;
                        var a = new Vector3(sx * wb, c.beltY, zBase - width * 0.5f);
                        var b = new Vector3(sx * wt, roofY - 0.01f, zTop - width * 0.5f);
                        var cc = new Vector3(sx * wt, roofY - 0.01f, zTop + width * 0.5f);
                        var d = new Vector3(sx * wb, c.beltY, zBase + width * 0.5f);
                        mb.Quad(c.twoToneRoof ? SubTrim : SubBody, a, b, cc, d, new Vector3(sx, 0.2f, 0f));
                    }
                    if (baseFront > float.MinValue && roofFront > float.MinValue)
                    {
                        Pillar(baseFront - 0.06f, roofFront - 0.06f, 0.12f);                 // A
                        Pillar(baseRear + 0.06f, roofRear + 0.06f, 0.16f);                   // C
                        float mid = (roofFront + roofRear) * 0.5f + 0.1f;
                        Pillar(mid, mid, 0.1f);                                              // B
                    }
                }
            }

            // Ruedas con rin y arcos oscuros.
            if (wheels)
            {
                foreach (float wz in new[] { c.wheelBase * 0.5f, -c.wheelBase * 0.5f })
                {
                    if (cut && wz + c.wheelR < cutZ) continue;
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        float x0 = sx * (c.wheelX - c.wheelW * 0.5f), x1 = sx * (c.wheelX + c.wheelW * 0.5f);
                        var a = new Vector3(x0, c.wheelR, wz);
                        var b = new Vector3(x1, c.wheelR, wz);
                        mb.Cylinder(SubTire, a, b, c.wheelR, c.wheelR, 12, true, false, Mathf.PI / 12f);
                        mb.Cylinder(SubRim, b + new Vector3(sx * 0.004f, 0, 0), b + new Vector3(sx * 0.012f, 0, 0), c.wheelR * 0.58f, c.wheelR * 0.5f, 10, true);
                        // Arco: media corona oscura sobre la rueda, pegada al costado.
                        float sideX = sx * (c.halfWidth + 0.006f);
                        for (int k = 0; k < 8; k++)
                        {
                            float t0 = Mathf.PI * k / 8f, t1 = Mathf.PI * (k + 1) / 8f;
                            float r0 = c.wheelR + 0.03f, r1 = c.wheelR + (c.cladding ? 0.17f : 0.11f);
                            var p0 = new Vector3(sideX, c.wheelR + Mathf.Sin(t0) * r0, wz + Mathf.Cos(t0) * r0);
                            var p1 = new Vector3(sideX, c.wheelR + Mathf.Sin(t1) * r0, wz + Mathf.Cos(t1) * r0);
                            var q0 = new Vector3(sideX, c.wheelR + Mathf.Sin(t0) * r1, wz + Mathf.Cos(t0) * r1);
                            var q1 = new Vector3(sideX, c.wheelR + Mathf.Sin(t1) * r1, wz + Mathf.Cos(t1) * r1);
                            if (q0.y > c.beltY - 0.05f || q1.y > c.beltY - 0.05f) continue;
                            if (Mathf.Min(p0.y, p1.y) < c.clearance + 0.02f) continue; // bajo la carrocería quedaría flotando
                            mb.Quad(SubTrim, p0, q0, q1, p1, new Vector3(sx, 0, 0));
                        }
                    }
                }
            }

            // Detalles: juntas de puertas, manijas, espejos, faros, calaveras, parrilla y placas.
            foreach (float sx in new[] { -1f, 1f })
            {
                float sideX = sx * (c.halfWidth + 0.005f);
                foreach (float z in c.doorSeams)
                {
                    if (cut && z < cutZ) continue;
                    float y0 = c.clearance + 0.12f, y1 = c.beltY - 0.04f;
                    mb.Quad(SubTrim, new Vector3(sideX, y0, z - 0.008f), new Vector3(sideX, y1, z - 0.008f), new Vector3(sideX, y1, z + 0.008f), new Vector3(sideX, y0, z + 0.008f), new Vector3(sx, 0, 0));
                    mb.Box(SubTrim, new Vector3(sx * (c.halfWidth + 0.012f), c.beltY - 0.15f, z - 0.25f), new Vector3(0.02f, 0.03f, 0.14f));
                }
                if (!cut || c.cabin[0].x > cutZ)
                {
                    float mz = c.cabin[0].x - 0.12f;
                    mb.Box(SubBody, new Vector3(sx * (c.cabinHalfBelt + 0.1f), c.beltY + 0.08f, mz), new Vector3(0.12f, 0.1f, 0.06f));
                }
            }
            float frontFaceZ = c.frontZ - 0.01f;
            if (!c.slimLights)
                foreach (float sx in new[] { -1f, 1f })
                    mb.Box(SubHead, new Vector3(sx * (c.halfWidth - 0.24f), c.headY, frontFaceZ - 0.01f), new Vector3(0.34f, c.suv ? 0.15f : 0.12f, 0.05f));
            if (!c.bigGrille) mb.Box(SubTrim, new Vector3(0f, c.headY - 0.02f, frontFaceZ), new Vector3(c.halfWidth * 0.75f, 0.13f, 0.03f));
            StyleDetails(mb, c, frontFaceZ, cut, cutZ);
            mb.Box(SubPlate, new Vector3(0f, c.clearance + 0.2f, c.frontZ + 0.012f), new Vector3(0.34f, 0.11f, 0.012f));
            if (!cut || c.rearZ > cutZ)
            {
                foreach (float sx in new[] { -1f, 1f })
                    mb.Box(SubTail, new Vector3(sx * (c.halfWidth - 0.2f), c.tailY, c.rearZ + 0.02f), new Vector3(0.3f, c.suv ? 0.18f : 0.11f, 0.05f));
                mb.Box(SubPlate, new Vector3(0f, c.tailY - 0.2f, c.rearZ - 0.012f), new Vector3(0.34f, 0.11f, 0.012f));
                if (c.lightBar) mb.Box(SubTail, new Vector3(0f, c.tailY + 0.03f, c.rearZ + 0.012f), new Vector3(c.halfWidth * 1.5f, 0.035f, 0.04f));
            }

            // Bajos de la camioneta: largueros y escape (se ven al esconderse debajo).
            if (c.suv)
            {
                foreach (float sx in new[] { -0.45f, 0.45f })
                    mb.Box(SubTrim, new Vector3(sx, c.clearance - 0.06f, 0f), new Vector3(0.1f, 0.1f, c.Length * 0.8f));
                mb.Cylinder(SubRim, new Vector3(0.3f, c.clearance - 0.12f, -0.5f), new Vector3(0.3f, c.clearance - 0.12f, c.rearZ + 0.05f), 0.04f, 0.04f, 6);
                mb.Box(SubTrim, new Vector3(0f, c.clearance - 0.02f, 0f), new Vector3(c.halfWidth * 1.6f, 0.02f, c.Length * 0.85f));
            }

            return SaveMesh(mb.ToMesh("L07_Car_" + meshName));
        }

        /// <summary>
        /// Rasgos de los modelos con identidad (sedán GT, crossover, hatch deportivo): faros delgados en ángulo, parrilla grande
        /// con patrón de celdas, luces diurnas, molduras, protector plateado y alerón. Sin logotipos ni nombres de marca.
        /// </summary>
        static void StyleDetails(MB mb, CarSpec c, float frontFaceZ, bool cut, float cutZ)
        {
            if (c.slimLights)
                foreach (float sx in new[] { -1f, 1f })
                    mb.Box(SubHead, new Vector3(sx * (c.halfWidth - 0.3f), c.headY + 0.06f, frontFaceZ - 0.02f), new Vector3(0.46f, 0.055f, 0.05f), Quaternion.Euler(0f, 0f, sx * -7f));
            if (c.boomerang)
                foreach (float sx in new[] { -1f, 1f })
                {
                    mb.Box(SubHead, new Vector3(sx * (c.halfWidth - 0.1f), c.headY - 0.17f, frontFaceZ - 0.015f), new Vector3(0.045f, 0.24f, 0.04f));
                    mb.Box(SubHead, new Vector3(sx * (c.halfWidth - 0.17f), c.headY - 0.3f, frontFaceZ - 0.015f), new Vector3(0.16f, 0.04f, 0.04f));
                }
            if (c.bigGrille)
            {
                // Base negra trapezoidal y una cuadrícula de celdas inclinadas (cromadas o negras) que sugiere el patrón hexagonal.
                float gy = c.headY - 0.16f, gh = 0.34f, gw = c.halfWidth * 1.15f;
                mb.Taper(SubVoid, new Vector3(0f, gy - gh * 0.5f, frontFaceZ - 0.01f), gw * 0.82f, 0.05f, gw, 0.05f, gh, Quaternion.identity);
                int sub = c.chromeGrille ? SubRim : SubTrim;
                for (int row = 0; row < 4; row++)
                    for (int col = 0; col < 9; col++)
                    {
                        float t = row / 3f;
                        float x = (col - 4 + (row % 2) * 0.5f) * gw * Mathf.Lerp(0.085f, 0.1f, t);
                        float y = gy - gh * 0.38f + row * gh * 0.24f;
                        mb.Box(sub, new Vector3(x, y, frontFaceZ + 0.02f), new Vector3(0.06f, 0.035f, 0.012f), Quaternion.Euler(0f, 0f, (row + col) % 2 == 0 ? 25f : -25f));
                    }
                mb.Box(SubTrim, new Vector3(0f, c.clearance + 0.12f, frontFaceZ + 0.005f), new Vector3(c.halfWidth * 1.35f, 0.09f, 0.04f));
            }
            if (c.silverSkid) mb.Box(SubRim, new Vector3(0f, c.clearance + 0.04f, frontFaceZ - 0.04f), new Vector3(c.halfWidth * 1.25f, 0.07f, 0.14f), Quaternion.Euler(-20f, 0f, 0f));
            if (c.cladding)
                foreach (float sx in new[] { -1f, 1f })
                    mb.Box(SubTrim, new Vector3(sx * (c.halfWidth + 0.008f), c.clearance + 0.1f, (c.frontZ + c.rearZ) * 0.5f), new Vector3(0.02f, 0.13f, c.wheelBase - c.wheelR * 2.2f));
            if (c.spoiler)
            {
                float roofRear = float.MaxValue, roofY = c.RoofY;
                foreach (var p in c.cabin) if (Mathf.Abs(p.y - roofY) < 0.06f) roofRear = Mathf.Min(roofRear, p.x);
                if (!cut || roofRear > cutZ)
                    mb.Box(SubTrim, new Vector3(0f, roofY - 0.01f, roofRear - 0.12f), new Vector3(c.cabinHalfRoof * 2.05f, 0.04f, 0.32f), Quaternion.Euler(8f, 0f, 0f));
            }
        }

        // =====================================================================================================
        // Palmera (tronco curvo, corona de frondas en arco y faldón de hojas secas)
        // =====================================================================================================
        static Mesh PalmMesh(string meshName, float height, float lean, int seed)
        {
            var rnd = new System.Random(seed);
            var mb = new MB(4); // 0 tronco, 1 frondas, 2 hojas secas, 3 base encalada (como las palmeras de la universidad)
            int rings = 14;
            Vector3 Spine(float t) => new Vector3(lean * t * t, height * t, lean * 0.3f * t * t);
            for (int i = 0; i < rings; i++)
            {
                float t0 = i / (float)rings, t1 = (i + 1) / (float)rings;
                float r0 = Mathf.Lerp(0.3f, 0.19f, t0) + (i % 2 == 0 ? 0.025f : 0f);
                float r1 = Mathf.Lerp(0.3f, 0.19f, t1) + ((i + 1) % 2 == 0 ? 0.025f : 0f);
                mb.Cylinder(Spine(t1).y <= 1.4f ? 3 : 0, Spine(t0), Spine(t1), r0, r1, 8, false, false, i * 0.2f);
            }
            Vector3 top = Spine(1f);
            mb.Cylinder(2, top - new Vector3(0, 0.35f, 0), top + new Vector3(0, 0.45f, 0), 0.32f, 0.2f, 8, true);

            // Frondas: cintas que suben y caen en arco.
            int fronds = 15;
            for (int f = 0; f < fronds; f++)
            {
                float ang = f * Mathf.PI * 2f / fronds + (float)rnd.NextDouble() * 0.3f;
                float length = 2.6f + (float)rnd.NextDouble() * 0.9f;
                float lift = 0.45f + (float)rnd.NextDouble() * 0.35f;
                Vector3 dirH = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 side = Vector3.Cross(Vector3.up, dirH).normalized;
                int seg = 7;
                Vector3 prevC = top + Vector3.up * 0.35f;
                float prevW = 0.05f;
                for (int k = 1; k <= seg; k++)
                {
                    float t = k / (float)seg;
                    float elev = Mathf.Lerp(lift, -0.9f, t * t);
                    Vector3 cpos = top + Vector3.up * 0.35f + dirH * (length * t) + Vector3.up * (Mathf.Sin(elev) * length * t * 0.55f);
                    float w = 0.55f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)) + 0.05f;
                    Vector3 sideTilt = (side + Vector3.up * 0.15f).normalized;
                    var a = prevC - sideTilt * prevW; var b = prevC + sideTilt * prevW;
                    var cc = cpos + sideTilt * w; var d = cpos - sideTilt * w;
                    float v0 = (k - 1) / (float)seg, v1 = t;
                    mb.Quad(1, a, d, cc, b, Vector3.up, new Vector2(0, v0), new Vector2(0, v1), new Vector2(1, v1), new Vector2(1, v0));
                    prevC = cpos; prevW = w;
                }
            }
            // Faldón de hojas secas colgando bajo la corona.
            for (int f = 0; f < 9; f++)
            {
                float ang = f * Mathf.PI * 2f / 9f + 0.2f;
                Vector3 dirH = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 side = Vector3.Cross(Vector3.up, dirH).normalized;
                Vector3 a0 = top + dirH * 0.25f, a1 = top + dirH * 0.75f - Vector3.up * 1.5f;
                mb.Quad(2, a0 - side * 0.12f, a1 - side * 0.32f, a1 + side * 0.32f, a0 + side * 0.12f, dirH);
            }
            return SaveMesh(mb.ToMesh(meshName));
        }

        // =====================================================================================================
        // Fuente (cuenca circular con borde rojo, estructura central de columna y tazón, chorro congelado)
        // =====================================================================================================
        // Submallas: 0 concreto, 1 rojo, 2 agua, 3 chorro congelado, 4 cuenca seca/manchada.
        static Mesh FountainMesh(string meshName, float radius, bool water, bool dry, float arcFrom = 0f, float arcTo = 360f, bool withCenter = true)
        {
            var mb = new MB(5);
            int sides = 36;
            float rim = 0.45f;
            // Borde rojo (anillo con caras exterior, superior e interior).
            mb.Lathe(1, Vector3.zero, new[] { new Vector2(radius + 0.45f, 0f), new Vector2(radius + 0.45f, rim), new Vector2(radius, rim), new Vector2(radius, -0.25f) }, sides, arcFrom, arcTo);
            // Fondo de la cuenca.
            mb.Lathe(dry ? 4 : 0, Vector3.zero, new[] { new Vector2(radius, -0.25f), new Vector2(0.01f, -0.25f) }, sides, arcFrom, arcTo);
            if (water) mb.Lathe(2, Vector3.zero, new[] { new Vector2(radius, 0.24f), new Vector2(0.01f, 0.24f) }, sides, arcFrom, arcTo);
            if (arcTo - arcFrom < 359f)
            {
                // Corte limpio del anillo incompleto: la geometría "dejó de cargarse".
                foreach (float a in new[] { arcFrom, arcTo })
                {
                    float r = a * Mathf.Deg2Rad;
                    Vector3 d = new Vector3(Mathf.Cos(r), 0, Mathf.Sin(r));
                    var p0 = d * radius + Vector3.up * -0.25f; var p1 = d * (radius + 0.45f);
                    var p2 = d * (radius + 0.45f) + Vector3.up * rim; var p3 = d * radius + Vector3.up * rim;
                    Vector3 tangent = new Vector3(-Mathf.Sin(r), 0, Mathf.Cos(r)) * (a == arcFrom ? -1f : 1f);
                    mb.Quad(4, p0, p1, p2, p3, tangent);
                }
            }
            if (withCenter)
            {
                // Base cilíndrica roja, columna, tazón superior y su borde.
                mb.Cylinder(1, new Vector3(0, -0.25f, 0), new Vector3(0, 0.55f, 0), 1.55f, 1.5f, 24);
                mb.Cylinder(0, new Vector3(0, 0.55f, 0), new Vector3(0, 1.35f, 0), 0.38f, 0.32f, 12);
                mb.Lathe(0, Vector3.zero, new[] { new Vector2(0.3f, 1.35f), new Vector2(1.35f, 1.55f), new Vector2(1.45f, 1.72f), new Vector2(1.3f, 1.72f), new Vector2(0.4f, 1.58f) }, 24);
                if (water && !dry)
                {
                    mb.Lathe(2, Vector3.zero, new[] { new Vector2(1.3f, 1.68f), new Vector2(0.01f, 1.68f) }, 24);
                    // Chorro congelado: una aguja translúcida y arcos que caen, detenidos en el aire.
                    mb.Cylinder(3, new Vector3(0, 1.68f, 0), new Vector3(0, 4.3f, 0), 0.16f, 0.015f, 10, false, true);
                    mb.Cylinder(3, new Vector3(0, 1.68f, 0), new Vector3(0, 2.6f, 0), 0.32f, 0.12f, 10, false, true);
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * Mathf.PI * 2f / 8f;
                        Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                        Vector3 prev = dir * 0.25f + Vector3.up * 2.0f;
                        for (int s = 1; s <= 6; s++)
                        {
                            float t = s / 6f;
                            Vector3 p = dir * (0.25f + t * 1.15f) + Vector3.up * (2.0f + Mathf.Sin(t * Mathf.PI * 0.85f) * 0.6f - t * t * 0.55f);
                            mb.Cylinder(3, prev, p, 0.04f * (1 - t * 0.6f), 0.04f * (1 - t * 0.6f) * 0.85f, 5, false, true);
                            prev = p;
                        }
                    }
                }
            }
            return SaveMesh(mb.ToMesh(meshName, true));
        }

        // =====================================================================================================
        // Conos de luz, halos y bruma
        // =====================================================================================================
        /// <summary>Cono abierto a lo largo de +Z (uv.y = 0 en la fuente y 1 en la punta).</summary>
        static Mesh ConeMesh(string meshName, float length, float r0, float r1, int sides = 14)
        {
            var mb = new MB(1);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0), d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                Vector3 p0 = d0 * r0, p1 = d1 * r0, q0 = d0 * r1 + Vector3.forward * length, q1 = d1 * r1 + Vector3.forward * length;
                int start = mb.v.Count;
                mb.v.Add(p0); mb.n.Add(d0); mb.uv.Add(new Vector2(0, 0)); mb.col.Add(Color.white); mb.uv1.Add(Vector4.zero);
                mb.v.Add(q0); mb.n.Add(d0); mb.uv.Add(new Vector2(0, 1)); mb.col.Add(Color.white); mb.uv1.Add(Vector4.zero);
                mb.v.Add(q1); mb.n.Add(d1); mb.uv.Add(new Vector2(1, 1)); mb.col.Add(Color.white); mb.uv1.Add(Vector4.zero);
                mb.v.Add(p1); mb.n.Add(d1); mb.uv.Add(new Vector2(1, 0)); mb.col.Add(Color.white); mb.uv1.Add(Vector4.zero);
                mb.sub[0].Add(start); mb.sub[0].Add(start + 1); mb.sub[0].Add(start + 2);
                mb.sub[0].Add(start); mb.sub[0].Add(start + 2); mb.sub[0].Add(start + 3);
            }
            return SaveMesh(mb.ToMesh(meshName));
        }

        static Mesh HaloMesh(string meshName, List<(Vector3 pos, float size, float grow, Color color)> halos)
        {
            var mb = new MB(1);
            foreach (var h in halos) mb.Billboard(h.pos, h.size, h.grow, h.color);
            var b = new Bounds(Vector3.zero, new Vector3(800f, 200f, 800f));
            return SaveMesh(mb.ToMesh(meshName, false, true, true, b));
        }

        static Mesh MistMesh(string meshName, List<(Vector3 pos, float w, float h, Color c)> cards)
        {
            var mb = new MB(1);
            foreach (var c in cards) mb.MistCard(c.pos, c.w, c.h, c.c);
            var b = new Bounds(Vector3.zero, new Vector3(800f, 60f, 800f));
            return SaveMesh(mb.ToMesh(meshName, false, true, true, b));
        }
    }
}
