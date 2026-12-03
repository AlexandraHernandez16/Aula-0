using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Interaction;
using Aula0.Inventory;
using Aula0.Levels;
using Aula0.Player;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Nivel 7 — kit del estacionamiento infinito y escena. El estacionamiento no se arma aquí: lo genera
    /// <see cref="ParkingWorld"/> en tiempo de ejecución, por bloques de 34 m, con una semilla distinta en cada visita.
    /// Aquí se construyen las piezas que usa (isla con luminaria, alameda, objetos fuera de lugar, escombro) y las piezas
    /// especiales de un bloque entero (inicio, plaza de la fuente de la UTEZ, fuentes rotas, objetos transportados y la
    /// salida), el <see cref="ParkingKit"/> que las reúne y una escena casi vacía: sistemas, jugador, guardias, horizonte.
    /// Cada pieza se arma con su centro en el origen (el centro del bloque) y debe caber en ±17 m.
    /// </summary>
    public static partial class Level07Builder
    {
        const float ChunkSize = 34f, Half = 17f;

        static System.Random rng;
        static Transform gSys, gEnemies, gAudio, gHorizon;
        static ParkingKit kit;
        static ParkingWorld world;
        static readonly List<string> PieceNotes = new List<string>();

        // =====================================================================================================
        // Utilidades de colocación (todas en coordenadas del bloque: la raíz de cada pieza está en el origen)
        // =====================================================================================================
        static float Rf(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static string RandomPaint()
        {
            double r = rng.NextDouble();
            return r < 0.25 ? "White" : r < 0.45 ? "Silver" : r < 0.63 ? "Gray" : r < 0.78 ? "Black" : r < 0.85 ? "Red" : r < 0.92 ? "Blue" : r < 0.97 ? "Beige" : "Green";
        }

        static string RandomKind()
        {
            double r = rng.NextDouble();
            // Los modelos con identidad (sedán GT, crossover, hatch deportivo) no salen en las piezas: son el objetivo
            // de los autos únicos (CarHunt) y sus copias normales son muy raras.
            return r < 0.42 ? "Sedan" : r < 0.66 ? "Hatch" : r < 0.87 ? "SUV" : "Van";
        }

        static Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            if (parent != null) t.SetParent(parent, false);
            return t;
        }

        /// <summary>Copia (no instancia de prefab) para que cada pieza sea autónoma.</summary>
        static GameObject Clone(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = UnityEngine.Object.Instantiate(prefab, parent);
            go.name = prefab.name;
            go.transform.SetPositionAndRotation(pos, rot);
            return go;
        }

        static GameObject Box(Transform parent, string name, Vector3 size, Material mat, Vector3 basePos, float yaw = 0f, bool collider = true, Vector3? euler = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;
            go.transform.rotation = euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = L07Box(size.x, size.y, size.z);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (collider) { var bc = go.AddComponent<BoxCollider>(); bc.size = size; bc.center = new Vector3(0f, size.y * 0.5f, 0f); }
            return go;
        }

        static void Anchor(Transform parent, string label, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("Anchor_" + label);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            EdUtil.Set(go.AddComponent<SignatureAnchor>(), "label", label);
        }

        static void FlatAnchor(Transform parent, string label, Vector3 pos) => Anchor(parent, label, pos, Quaternion.Euler(0f, Rf(0f, 360f), 0f));

        /// <summary>Firma pegada a una superficie vertical: la cara de la hoja (+Y del punto) mira hacia la normal.</summary>
        static void WallAnchor(Transform parent, string label, Vector3 pos, Vector3 normal)
        {
            normal.y = 0f; normal.Normalize();
            float yaw = Mathf.Atan2(normal.x, normal.z) * Mathf.Rad2Deg;
            Anchor(parent, label, pos + normal * 0.02f, Quaternion.Euler(90f, yaw, 0f));
        }

        enum LampState { Lit, Dead, Flicker }

        static GameObject Lamp(Transform parent, GameObject prefab, Vector3 pos, float yaw, LampState state = LampState.Lit)
        {
            var go = Clone(prefab, parent, pos, Quaternion.Euler(0f, yaw, 0f));
            var m = go.GetComponent<LampMarker>();
            m.lit = state != LampState.Dead;
            m.flicker = state == LampState.Flicker;
            var mats = m.lens.sharedMaterials;
            mats[m.lensSlot] = m.lit ? m.litLens : m.unlitLens;
            m.lens.sharedMaterials = mats;
            return go;
        }

        static GameObject Palm(Transform parent, Vector3 pos, int variant = -1, float tilt = 0f)
        {
            var prefab = (variant < 0 ? rng.Next(3) : variant) switch { 0 => palmA, 1 => palmB, _ => palmC };
            var go = Clone(prefab, parent, pos, Quaternion.Euler(Rf(-2f, 2f) + tilt, Rf(0f, 360f), Rf(-2f, 2f)));
            go.transform.localScale = Vector3.one * Rf(0.88f, 1.12f);
            return go;
        }

        /// <summary>Auto fijo de una pieza (no se recicla ni guía con sus faros, salvo los de la avenida de salida).</summary>
        static GameObject PieceCar(Transform parent, string kind, Vector3 pos, float yaw, string paint = null, bool tails = false, bool anchor = true)
        {
            var go = Clone(Cars[kind].prefab, parent, pos, Quaternion.Euler(0f, yaw, 0f));
            var body = go.transform.Find("Body").GetComponent<MeshRenderer>();
            // El color característico de los modelos con identidad es solo de los autos del reto (se pide explícito).
            var mats = CarMaterials(paint ?? RandomPaint());
            if (tails) mats[SubTail] = M("M_L07_TailOn");
            body.sharedMaterials = mats;
            if (tails) EdUtil.Set(go.GetComponent<CarLights>(), "taillightsOnAtStart", true);
            var hood = go.transform.Find("Anchor_Cofre"); // la van no tiene
            if (!anchor && hood != null) hood.gameObject.SetActive(false);
            return go;
        }

        /// <summary>Quita los faros a un auto que no debe encenderlos (anómalo o de decorado).</summary>
        static void StripLights(GameObject car)
        {
            var cl = car.GetComponent<CarLights>();
            if (cl == null) return;
            UnityEngine.Object.DestroyImmediate(car.transform.Find("Beam").gameObject);
            UnityEngine.Object.DestroyImmediate(cl);
        }

        /// <summary>Camioneta escondite fija: el jugador mira hacia <paramref name="towardWorld"/> (el pasillo).</summary>
        static GameObject HideCar(Transform parent, Vector3 pos, float yaw, Vector3 towardWorld, string paint = null)
        {
            var go = Clone(suvHidePrefab, parent, pos, Quaternion.Euler(0f, yaw, 0f));
            var body = go.transform.Find("Body").GetComponent<MeshRenderer>();
            body.sharedMaterials = CarMaterials(paint ?? RandomPaint());
            var s = Cars["SUV"].spec;
            Vector3 local = go.transform.InverseTransformDirection(towardWorld);
            local.y = 0f;
            bool lateral = Mathf.Abs(local.x) > Mathf.Abs(local.z);
            Vector3 dir = lateral ? new Vector3(Mathf.Sign(local.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(local.z));
            var look = Quaternion.LookRotation(dir);
            var hp = go.transform.Find("HidePoint");
            var ep = go.transform.Find("ExitPoint");
            hp.localPosition = dir * (lateral ? 0.3f : 0.9f) + new Vector3(0f, 0.04f, 0f);
            hp.localRotation = look;
            ep.localPosition = dir * (lateral ? s.halfWidth + 0.75f : s.Length * 0.5f + 0.8f) + new Vector3(0f, 0.05f, 0f);
            ep.localRotation = look;
            return go;
        }

        static void OpenDoor(Transform car, CarSpec s)
        {
            // Puerta del conductor abierta: hueco negro en el costado, la hoja girada y la luz de cortesía encendida.
            float zFront = s.doorSeams[0], zBack = s.doorSeams.Length > 1 ? s.doorSeams[1] : s.doorSeams[0] - 1.1f;
            float y0 = s.clearance + 0.12f, y1 = s.beltY + 0.45f;
            var hole = new MB(1);
            float hx = -(s.halfWidth + 0.012f);
            hole.Quad(0, new Vector3(hx, y0, zBack), new Vector3(hx, y1, zBack), new Vector3(hx, y1, zFront), new Vector3(hx, y0, zFront), Vector3.left);
            Renderable(car, "DoorHole", SaveMesh(hole.ToMesh("L07_DoorHole_" + s.name)), M("M_L07_Void"));
            var hinge = new GameObject("DoorHinge").transform;
            hinge.SetParent(car, false);
            hinge.localPosition = new Vector3(-s.halfWidth, 0f, zFront);
            hinge.localRotation = Quaternion.Euler(0f, -58f, 0f);
            var leaf = new MB(2);
            leaf.Box(0, new Vector3(-0.04f, (y0 + s.beltY) * 0.5f, -(zFront - zBack) * 0.5f), new Vector3(0.07f, s.beltY - y0, zFront - zBack));
            leaf.Box(1, new Vector3(-0.04f, (s.beltY + y1) * 0.5f, -(zFront - zBack) * 0.5f), new Vector3(0.03f, y1 - s.beltY, zFront - zBack - 0.1f));
            var leafGo = Renderable(hinge, "Door", SaveMesh(leaf.ToMesh("L07_DoorLeaf_" + s.name)), car.Find("Body").GetComponent<MeshRenderer>().sharedMaterials[0], M("M_L07_CarGlassLit"));
            var bc = leafGo.AddComponent<BoxCollider>();
            bc.center = new Vector3(-0.04f, (y0 + y1) * 0.5f, -(zFront - zBack) * 0.5f);
            bc.size = new Vector3(0.08f, y1 - y0, zFront - zBack);
            var lamp = new GameObject("DomeLight");
            lamp.transform.SetParent(car, false);
            lamp.transform.localPosition = new Vector3(0f, s.beltY + 0.3f, (zFront + zBack) * 0.5f);
            var l = lamp.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.82f, 0.55f); l.intensity = 1.4f; l.range = 3.5f;
            l.lightmapBakeType = LightmapBakeType.Realtime; l.shadows = LightShadows.None;
            var glass = car.Find("Body").GetComponent<MeshRenderer>();
            var mats = glass.sharedMaterials;
            mats[SubGlass] = M("M_L07_CarGlassLit");
            glass.sharedMaterials = mats;
            var halo = new MB(1);
            halo.Billboard(new Vector3(-s.halfWidth - 0.3f, s.beltY + 0.2f, (zFront + zBack) * 0.5f), 1.1f, 0.02f, new Color(1f, 0.8f, 0.55f, 0.35f));
            var hgo = Renderable(car, "HaloCortesia", SaveMesh(halo.ToMesh("L07_Halo_DoorOpen", false, true, true, new Bounds(Vector3.zero, Vector3.one * 50f))), M("M_L07_Halo"));
            hgo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Debris(Transform parent, Vector3 c, float radius, Func<float, float, float> h = null)
        {
            // Asfalto roto y levantado alrededor de algo que se hunde.
            int n = 9 + rng.Next(5);
            for (int i = 0; i < n; i++)
            {
                float a = (float)(rng.NextDouble() * Math.PI * 2.0);
                float r = radius * Rf(0.8f, 1.15f);
                float px = c.x + Mathf.Cos(a) * r, pz = c.z + Mathf.Sin(a) * r;
                var go = Clone(debrisPrefab, parent, new Vector3(px, (h != null ? h(px, pz) : 0f) - 0.06f, pz), Quaternion.Euler(Rf(-25f, 25f), a * Mathf.Rad2Deg, Rf(-25f, 25f)));
                go.transform.localScale = new Vector3(Rf(0.35f, 0.9f), Rf(0.08f, 0.16f), Rf(0.3f, 0.8f));
            }
        }

        /// <summary>Marcas del asfalto de una pieza (líneas, grietas, manchas) en una sola malla.</summary>
        sealed class Marks
        {
            public readonly MB mb = new MB(4);
            public Func<float, float, float> height = (x, z) => 0f;

            public void Line(int sub, Vector3 a, Vector3 b, float width = 0.12f)
            {
                Vector3 d = b - a; d.y = 0f;
                float len = d.magnitude;
                if (len < 0.01f) return;
                Vector3 side = Vector3.Cross(Vector3.up, d / len) * (width * 0.5f);
                int seg = Mathf.Max(1, Mathf.CeilToInt(len / 1.5f));
                for (int i = 0; i < seg; i++)
                {
                    Vector3 p0 = a + d * (i / (float)seg), p1 = a + d * ((i + 1) / (float)seg);
                    Vector3 Y(Vector3 p) => new Vector3(p.x, height(p.x, p.z) + 0.012f, p.z);
                    float u0 = len * i / seg / 4f, u1 = len * (i + 1) / seg / 4f;
                    mb.Quad(sub, Y(p0 - side), Y(p1 - side), Y(p1 + side), Y(p0 + side), Vector3.up, new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1));
                }
            }

            public void Quad(int sub, Vector3 c, float sx, float sz, float yaw)
            {
                var r = Quaternion.Euler(0f, yaw, 0f);
                Vector3 P(float u, float v) { var p = c + r * new Vector3(u * sx * 0.5f, 0, v * sz * 0.5f); p.y = height(p.x, p.z) + 0.01f; return p; }
                mb.Quad(sub, P(-1, -1), P(-1, 1), P(1, 1), P(1, -1), Vector3.up, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            }

            public void Save(Transform parent, string meshName)
            {
                if (mb.v.Count == 0) return;
                var go = Renderable(parent, "Marcas", SaveMesh(mb.ToMesh(meshName)), M("M_L07_Paint"), M("M_L07_PaintYellow"), M("M_L07_Crack"), M("M_L07_Oil"));
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        const int DecWhite = 0, DecYellow = 1, DecCrack = 2, DecOil = 3;

        static void Cracks(Marks marks, int count, float extent)
        {
            for (int i = 0; i < count; i++) marks.Quad(DecCrack, new Vector3(Rf(-extent, extent), 0, Rf(-extent, extent)), Rf(2f, 5f), Rf(2f, 5f), Rf(0f, 360f));
        }

        static void PaintText(Transform parent, string text, Vector3 pos, float yaw, float cap, Color color)
        {
            var holder = new GameObject("Pintura_" + text);
            holder.transform.SetParent(parent, false);
            holder.transform.position = new Vector3(pos.x, pos.y + 0.015f, pos.z);
            holder.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            var tm = KitBuilder.Text(holder.transform, text, cap, color, Vector3.zero);
            tm.transform.localRotation = Quaternion.identity;
            tm.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static GameObject Sign(Transform parent, string text, Vector3 pos, float yaw, Material plate, Color textColor, float width = 0.9f, float height = 0.6f, float postHeight = 2.2f, float cap = 0.12f)
        {
            var root = new GameObject("Letrero_" + text.Replace("\n", " "));
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Box(root.transform, "Poste", new Vector3(0.07f, postHeight, 0.07f), M("M_L07_Pole"), pos, yaw, true);
            Box(root.transform, "Placa", new Vector3(width, height, 0.03f), plate, pos + Vector3.up * postHeight + root.transform.forward * 0.05f, yaw, false);
            var tm = KitBuilder.Text(root.transform, text, cap, textColor, new Vector3(0f, postHeight + height * 0.5f, 0.07f));
            tm.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return root;
        }

        static void Note(Transform parent, NoteDefinition note, Vector3 pos, float yaw)
        {
            var go = Clone(notePrefab, parent, pos + Vector3.up * 0.007f, Quaternion.Euler(90f, yaw, 0f));
            go.name = "Nota_" + note.id;
            var rn = go.GetComponent<ReadableNote>();
            if (rn == null) { Err("Note_Paper no tiene ReadableNote."); return; }
            EdUtil.Set(rn, "note", note);
            EdUtil.Set(rn, "prompt", "Leer nota");
        }

        static void RedBench(Transform parent, Vector3 pos, float yaw, Vector3? tilt = null, bool collider = true)
        {
            var root = new GameObject("EstructuraRoja").transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt ?? Vector3.zero);
            var mb = new MB(1);
            mb.Box(0, new Vector3(0f, 0.22f, 0f), new Vector3(2.0f, 0.44f, 0.7f));
            mb.Box(0, new Vector3(0f, 0.7f, -0.28f), new Vector3(2.0f, 0.52f, 0.14f));
            mb.Box(0, new Vector3(-0.92f, 0.5f, 0f), new Vector3(0.16f, 1.0f, 0.7f));
            Renderable(root, "Bloque", SaveMesh(mb.ToMesh("L07_RedBench", true)), M("M_L07_RedUtez"));
            if (!collider) return;
            // Tres cajas que siguen la forma: el asiento queda libre para apoyar una firma encima.
            AddBox(root.gameObject, new Vector3(0f, 0.22f, 0f), new Vector3(2.0f, 0.44f, 0.7f));
            AddBox(root.gameObject, new Vector3(0f, 0.7f, -0.28f), new Vector3(2.0f, 0.52f, 0.14f));
            AddBox(root.gameObject, new Vector3(-0.92f, 0.5f, 0f), new Vector3(0.16f, 1.0f, 0.7f));
        }

        static readonly Dictionary<string, Mesh> FountainCache = new Dictionary<string, Mesh>();
        static Mesh FountainMeshCached(string name, float radius, bool water, bool dry, float from = 0f, float to = 360f, bool center = true)
        {
            if (FountainCache.TryGetValue(name, out var m) && m != null) return m;
            m = FountainMesh(name, radius, water, dry, from, to, center);
            FountainCache[name] = m;
            return m;
        }

        static Mesh FountainCenterMesh()
        {
            if (FountainCache.TryGetValue("center", out var cached) && cached != null) return cached;
            var mb = new MB(5);
            mb.Cylinder(1, new Vector3(0, -0.25f, 0), new Vector3(0, 0.55f, 0), 1.45f, 1.4f, 24);
            mb.Cylinder(0, new Vector3(0, 0.55f, 0), new Vector3(0, 1.35f, 0), 0.36f, 0.3f, 12);
            mb.Lathe(0, Vector3.zero, new[] { new Vector2(0.3f, 1.35f), new Vector2(1.3f, 1.55f), new Vector2(1.4f, 1.7f), new Vector2(1.25f, 1.7f), new Vector2(0.4f, 1.56f) }, 24);
            var m = SaveMesh(mb.ToMesh("L07_Fountain_Center", true));
            FountainCache["center"] = m;
            return m;
        }

        static Material[] FountainMats(bool dry, bool lit = true) => new[] { M("M_L07_Concrete"), M("M_L07_RedUtez"), dry ? M("M_L07_BasinDry") : lit ? M("M_L07_WaterLit") : M("M_L07_Water"), M("M_L07_FrozenJet"), M("M_L07_BasinDry") };

        /// <summary>Anillo de cajas que aproxima el borde de la fuente (NavMesh y física), solo en el arco que existe.</summary>
        static void FountainColliders(Transform fountain, float radius, float arcTo, float arcFrom = 0f)
        {
            int seg = 20;
            float span = arcTo - arcFrom;
            for (int i = 0; i < seg; i++)
            {
                float a = (arcFrom + span * (i + 0.5f) / seg) * Mathf.Deg2Rad;
                float r = radius + 0.22f;
                var go = new GameObject("BordeCollider");
                go.transform.SetParent(fountain, false);
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                go.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                // La caja termina justo en la cara superior del borde (0.45 m): una firma apoyada ahí se puede recoger.
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.1f, 0f);
                bc.size = new Vector3(0.5f, 0.7f, 2f * Mathf.PI * r * (span / 360f) / seg + 0.15f);
            }
            if (span >= 359f)
            {
                var inner = new GameObject("AguaCollider");
                inner.transform.SetParent(fountain, false);
                var bc = inner.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.1f, 0f);
                bc.size = new Vector3(radius * 1.35f, 0.7f, radius * 1.35f);
            }
        }

        static Vector3 Rim(Vector3 center, float radius, float deg, float y = 0.452f) =>
            center + new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad) * (radius + 0.22f), y, Mathf.Sin(deg * Mathf.Deg2Rad) * (radius + 0.22f));

        static GameObject Fountain(Transform parent, string name, Mesh mesh, Material[] mats, Vector3 pos, Quaternion rot, float radius, float arcTo = 360f, float arcFrom = 0f)
        {
            var f = Renderable(parent, name, mesh, mats);
            f.transform.SetPositionAndRotation(pos, rot);
            FountainColliders(f.transform, radius, arcTo, arcFrom);
            return f;
        }

        static GameObject Glow(Transform parent, string name, Vector3 pos, Color color, float haloSize, float pool, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var m = go.AddComponent<LampMarker>();
            m.kind = LampMarker.Kind.Glow;
            m.heads = new[] { new Vector3(0f, height, 0f) };
            m.color = color;
            m.haloSize = haloSize;
            m.poolRadius = pool;
            m.lens = null;
            return go;
        }

        static GameObject Piece(string id, float weight = 1f, bool ownsGround = false, bool rotate = true, bool anomalousOnly = false)
        {
            var root = new GameObject("L07_Pieza_" + id);
            var sp = root.AddComponent<ParkingSetPiece>();
            sp.id = id; sp.weight = weight; sp.ownsGround = ownsGround; sp.allowRotation = rotate; sp.anomalousOnly = anomalousOnly;
            return root;
        }

        static GameObject SavePiece(GameObject root)
        {
            int anchors = root.GetComponentsInChildren<SignatureAnchor>(true).Length;
            int lamps = root.GetComponentsInChildren<LampMarker>(true).Length;
            // Nada debe salir del bloque (los vecinos generan sus propias hileras hasta el borde).
            var b = new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            foreach (var c in root.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger) continue;
                Physics.SyncTransforms();
                if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
            }
            if (any && (b.min.x < -Half - 0.05f || b.max.x > Half + 0.05f || b.min.z < -Half - 0.05f || b.max.z > Half + 0.05f))
                Err($"la pieza {root.name} se sale del bloque: x {b.min.x:0.0}..{b.max.x:0.0}, z {b.min.z:0.0}..{b.max.z:0.0}.");
            PieceNotes.Add($"  {root.name}: {anchors} puntos de firma, {lamps} luminarias.");
            return SavePrefab(root, root.name);
        }

        // =====================================================================================================
        // Kit: piezas reciclables
        // =====================================================================================================
        static GameObject islandPrefab, alleyPrefab, debrisPrefab, startPiece, exitPiece;
        static readonly List<GameObject> propPrefabs = new List<GameObject>();
        static readonly List<GameObject> setPieces = new List<GameObject>();

        static void BuildKit()
        {
            rng = new System.Random(707);
            PieceNotes.Clear(); propPrefabs.Clear(); setPieces.Clear(); FountainCache.Clear();

            // Escombro: cubo unitario de asfalto (se escala al colocarlo).
            var deb = new GameObject("L07_Escombro");
            var dr = Renderable(deb.transform, "Cubo", L07Box(1f, 1f, 1f), M("M_L07_Asphalt"));
            dr.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            debrisPrefab = SavePrefab(deb, "L07_Escombro");

            // Isla entre las dos mitades de una hilera: guarnición amarilla (como los camellones de la UTEZ), pasto, luminaria
            // doble LED y, según ParkingWorld, una palmera de tronco encalado, un árbol de hoja ancha o nada; agave al centro.
            var isl = new GameObject("L07_Isla");
            Box(isl.transform, "Isla", new Vector3(2.3f, 0.15f, 9.6f), M("M_L07_CurbYellow"), Vector3.zero);
            Box(isl.transform, "IslaPasto", new Vector3(2.0f, 0.02f, 9.3f), M("M_L07_Grass"), new Vector3(0f, 0.15f, 0f), 0f, false);
            Lamp(isl.transform, roadLampDouble, new Vector3(0f, 0.15f, -2.6f), 0f);
            var islPalm = Palm(isl.transform, new Vector3(0f, 0.15f, 2.6f), 0);
            islPalm.name = "Palmera"; // ParkingWorld la deja solo en parte de las islas
            WallAnchor(isl.transform, "Poste de luminaria", new Vector3(0f, 1.6f, -2.6f + 0.112f), Vector3.forward);
            FlatAnchor(islPalm.transform, "Pie de palmera", new Vector3(0.55f, 0.172f, 3.3f));
            var islTree = Tree(isl.transform, new Vector3(0f, 0.15f, 2.6f), 1);
            islTree.name = "Arbol";
            FlatAnchor(islTree.transform, "Pie del árbol", new Vector3(0.6f, 0.172f, 3.4f));
            Clone(agavePrefab, isl.transform, new Vector3(0.2f, 0.16f, 0.1f), Quaternion.Euler(0f, 30f, 0f));
            islandPrefab = SavePrefab(isl, "L07_Isla");

            // Tramo de alameda (34 m): camino central entre dos franjas de pasto. ParkingWorld pone palmeras y luminarias.
            var al = new GameObject("L07_Alameda");
            Box(al.transform, "Camino", new Vector3(4f, 0.12f, ChunkSize), M("M_L07_Concrete"), Vector3.zero);
            foreach (float x in new[] { -3.25f, 3.25f })
            {
                Box(al.transform, "Guarnicion", new Vector3(2.5f, 0.15f, ChunkSize), M("M_L07_CurbYellow"), new Vector3(x, 0f, 0f));
                Box(al.transform, "Pasto", new Vector3(2.2f, 0.02f, ChunkSize - 0.3f), M("M_L07_Grass"), new Vector3(x, 0.15f, 0f), 0f, false);
                foreach (float z in new[] { -15f, 1.6f, 12f }) Clone(agavePrefab, al.transform, new Vector3(x - Mathf.Sign(x) * 0.7f, 0.16f, z), Quaternion.Euler(0f, z * 37f, 0f));
            }
            Box(al.transform, "BancaAlameda", new Vector3(0.5f, 0.45f, 1.8f), M("M_L07_Bench"), new Vector3(1.55f, 0.12f, 8.5f));
            FlatAnchor(al.transform, "Banca de la alameda", new Vector3(1.55f, 0.578f, 8.2f));
            FlatAnchor(al.transform, "Camino de la alameda", new Vector3(-0.6f, 0.126f, -11f));
            alleyPrefab = SavePrefab(al, "L07_Alameda");

            BuildProps();
            BuildStartPiece();
            BuildPlazaPiece();
            BuildDryFountainPiece();
            BuildSunkFountainPiece();
            BuildDisplacedFountainPiece();
            BuildTransportedPiece();
            BuildAccessPiece();
            BuildExitPiece();
            BuildKitAsset();
            Report.Add("Kit del estacionamiento infinito (Prefabs/Level07):");
            foreach (var n in PieceNotes) Report.Add(n);
        }

        // ---------- Objetos de la universidad fuera de lugar (aparecen al azar en los pasillos) ----------
        static void BuildProps()
        {
            // Casilleros de la biblioteca en medio del asfalto (firma en una puerta).
            var lk = new GameObject("L07_Prop_Casilleros");
            GameObject second = null;
            for (int i = 0; i < 4; i++)
            {
                var l = Clone(lockerPrefab, lk.transform, new Vector3(-0.93f + i * 0.62f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                if (i == 1) second = l;
            }
            Physics.SyncTransforms();
            var lb = second.GetComponentInChildren<Collider>().bounds;
            WallAnchor(lk.transform, "Casilleros transportados", new Vector3(lb.center.x, 1.25f, lb.min.z - 0.005f), Vector3.back);
            propPrefabs.Add(SavePrefab(lk, "L07_Prop_Casilleros"));

            // Pizarrón abandonado: "ESTACIONAMIENTO C / CUPO: SIN LÍMITE".
            if (whiteboardPrefab != null)
            {
                var wbRoot = new GameObject("L07_Prop_Pizarron");
                var wb = Clone(whiteboardPrefab, wbRoot.transform, new Vector3(0f, 0.3f, 0f), Quaternion.identity);
                foreach (float dx in new[] { -1.4f, 1.4f }) Box(wbRoot.transform, "PataPizarron", new Vector3(0.06f, 1.4f, 0.06f), M("M_L07_SteelGray"), new Vector3(dx, 0f, -0.06f));
                var txt = KitBuilder.Text(wb.transform, "ESTACIONAMIENTO C\nCUPO: SIN LÍMITE", 0.12f, new Color(0.08f, 0.1f, 0.3f), new Vector3(0f, 1.8f, 0.06f));
                txt.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                // El pizarrón mira hacia +z (su cara frontal): la firma va pegada abajo a la derecha.
                WallAnchor(wbRoot.transform, "Pizarrón abandonado", new Vector3(1.05f, 1.55f, 0.06f), Vector3.forward);
                propPrefabs.Add(SavePrefab(wbRoot, "L07_Prop_Pizarron"));
            }

            // Sillas mirando hacia la niebla, como esperando una clase.
            var ch = new GameObject("L07_Prop_Sillas");
            for (int i = 0; i < 3; i++) Clone(chairPrefab, ch.transform, new Vector3(-1.2f + i * 1.2f, 0f, 0f), Quaternion.identity);
            FlatAnchor(ch.transform, "Frente a las sillas", new Vector3(0f, 0.016f, 0.9f));
            if (deskPrefab != null) Clone(deskPrefab, ch.transform, new Vector3(0f, 0f, 2.6f), Quaternion.Euler(0f, 180f, 0f));
            propPrefabs.Add(SavePrefab(ch, "L07_Prop_Sillas"));

            // Parquímetro con la pantalla encendida.
            var pq = new GameObject("L07_Prop_Parquimetro");
            Box(pq.transform, "Parquimetro", new Vector3(0.4f, 1.4f, 0.3f), M("M_L07_SteelGray"), Vector3.zero);
            Box(pq.transform, "Pantalla", new Vector3(0.28f, 0.2f, 0.02f), M("M_L07_BoothGlass"), new Vector3(0f, 1.05f, -0.16f), 0f, false);
            WallAnchor(pq.transform, "Parquímetro", new Vector3(0f, 0.75f, -0.16f), Vector3.back);
            propPrefabs.Add(SavePrefab(pq, "L07_Prop_Parquimetro"));

            // Banca solitaria.
            var bn = new GameObject("L07_Prop_Banca");
            Box(bn.transform, "Banca", new Vector3(1.8f, 0.45f, 0.5f), M("M_L07_Bench"), Vector3.zero);
            FlatAnchor(bn.transform, "Banca solitaria", new Vector3(0.3f, 0.456f, 0f));
            propPrefabs.Add(SavePrefab(bn, "L07_Prop_Banca"));
        }

        // ---------- Inicio: la puerta de Docencia 1, el andador techado, el paradero y la fuente incompleta ----------
        static void BuildStartPiece()
        {
            var root = Piece("inicio", 0f, false, false);
            var t = root.transform;
            var marks = new Marks();

            // Fragmento de fachada de Docencia 1 con la puerta por la que "entró" el jugador.
            var wallMat = MaterialFactory.Get("M_BrickYellow");
            Box(t, "Fachada_Docencia1_Izq", new Vector3(2.45f, 3.5f, 0.3f), wallMat, new Vector3(-1.8f, 0f, -15.1f));
            Box(t, "Fachada_Docencia1_Der", new Vector3(2.45f, 3.5f, 0.3f), wallMat, new Vector3(1.8f, 0f, -15.1f));
            Box(t, "Fachada_Docencia1_Dintel", new Vector3(1.15f, 1.4f, 0.3f), wallMat, new Vector3(0f, 2.1f, -15.1f));
            Clone(doorFramePrefab, t, new Vector3(0f, 0f, -15.1f), Quaternion.identity);
            Box(t, "Puerta_Cerrada", new Vector3(0.9f, 2.05f, 0.05f), MaterialFactory.Get("M_DoorWood"), new Vector3(0f, 0f, -15.12f));
            var sign = Clone(signPlatePrefab, t, new Vector3(0f, 2.75f, -14.93f), Quaternion.identity);
            var tm = sign.GetComponentInChildren<TextMesh>();
            if (tm != null) tm.text = "DOCENCIA 1";

            // Andador techado con columnas rojas: termina de golpe frente a la fuente incompleta.
            Box(t, "Andador", new Vector3(3.4f, 0.12f, 18f), M("M_L07_Concrete"), new Vector3(0f, 0f, -6f));
            Box(t, "Andador_Techo", new Vector3(4.0f, 0.12f, 16.5f), M("M_L07_SteelGray"), new Vector3(0f, 2.95f, -6.6f), 0f, false);
            for (float z = -13f; z <= 1.1f; z += 4f)
                foreach (float x in new[] { -1.75f, 1.75f })
                    Box(t, "Columna", new Vector3(0.18f, 2.95f, 0.18f), M("M_L07_SteelRed"), new Vector3(x, 0.12f, z));
            // Plafones bajo el techo: uno parpadea (luz propia, solo aquí), otro está muerto.
            var panel = Box(t, "Plafon", new Vector3(1.2f, 0.05f, 0.3f), M("M_L07_LampFlicker"), new Vector3(0f, 2.88f, -9f), 0f, false);
            var lgo = new GameObject("Light");
            lgo.transform.SetParent(panel.transform, false);
            lgo.transform.position = new Vector3(0f, 2.8f, -9f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = WarmWhite; l.intensity = 4f; l.range = 7f; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
            var fl = panel.AddComponent<FlickerLight>();
            EdUtil.Set(fl, "lightSource", l);
            EdUtil.Set(fl, "panel", panel.GetComponent<MeshRenderer>());
            EdUtil.Set(fl, "baseIntensity", 4f);
            EdUtil.Set(fl, "emission", WarmWhite * 3.2f);
            var buzz = lgo.AddComponent<AudioSource>();
            buzz.clip = Clips["l07_lamp_buzz_loop"]; buzz.loop = true; buzz.playOnAwake = true; buzz.spatialBlend = 1f;
            buzz.rolloffMode = AudioRolloffMode.Linear; buzz.minDistance = 1.5f; buzz.maxDistance = 11f; buzz.volume = 0.25f; buzz.dopplerLevel = 0f;
            Box(t, "Plafon_Muerto", new Vector3(1.2f, 0.05f, 0.3f), M("M_L07_PathGlobeOff"), new Vector3(0f, 2.88f, -2f), 0f, false);
            Palm(t, new Vector3(-5.5f, 0f, 2.5f), 0); Palm(t, new Vector3(6f, 0f, 1.5f), 2);
            Tree(t, new Vector3(-14.2f, 0f, 13.2f), 0); Tree(t, new Vector3(14.2f, 0f, 14.2f), 2);

            // Paradero "RUTA UTEZ" (firma en la banca y el boleto de estacionamiento).
            var stop = Group("Paradero", t);
            Box(stop, "Piso", new Vector3(3.2f, 0.12f, 1.8f), M("M_L07_Concrete"), new Vector3(-11f, 0f, -6f));
            foreach (float z in new[] { -7.4f, -4.6f }) Box(stop, "Poste", new Vector3(0.08f, 2.5f, 0.08f), M("M_L07_SteelGray"), new Vector3(-11.6f, 0.12f, z));
            Box(stop, "Techo", new Vector3(1.9f, 0.08f, 3.4f), M("M_L07_SteelGray"), new Vector3(-11.1f, 2.6f, -6f), 0f, false);
            Box(stop, "Respaldo", new Vector3(0.04f, 1.6f, 3.0f), M("M_L07_CarGlass"), new Vector3(-11.65f, 0.7f, -6f));
            Box(stop, "Banca", new Vector3(0.45f, 0.45f, 2.4f), M("M_L07_Bench"), new Vector3(-11.3f, 0.12f, -6f));
            Sign(stop, "RUTA\nUTEZ", new Vector3(-9.6f, 0f, -8.2f), 90f, M("M_L07_SignWhite"), new Color(0.5f, 0.06f, 0.05f), 0.55f, 0.55f, 2.2f, 0.12f);
            FlatAnchor(t, "Banca del paradero", new Vector3(-11.3f, 0.575f, -5.4f));
            Note(t, noteTicket, new Vector3(-11.25f, 0.57f, -6.6f), 70f);

            // Fuente incompleta: medio anillo, el centro flota y faltan estructuras rojas.
            var fc = new Vector3(0f, 0f, 9.4f);
            Fountain(t, "Fuente_Incompleta", FountainMeshCached("L07_Fountain_Incomplete", 4.8f, false, true, 40f, 255f, false), FountainMats(true), fc, Quaternion.identity, 4.8f, 255f, 40f);
            var center = Renderable(t, "Fuente_Incompleta_Centro", FountainCenterMesh(), FountainMats(true));
            center.transform.SetPositionAndRotation(fc + new Vector3(0.6f, 1.25f, -0.4f), Quaternion.Euler(4f, 30f, -3f));
            AddBox(center, new Vector3(0f, 0.7f, 0f), new Vector3(2.9f, 1.95f, 2.9f)); // flota, pero no se atraviesa
            RedBench(t, new Vector3(3.9f, 0f, 15.5f), 200f);
            RedBench(t, new Vector3(-5.6f, 1.9f, 12.4f), 118f, new Vector3(12f, 0f, 20f), false);
            FlatAnchor(t, "Borde de la fuente incompleta", Rim(fc, 4.8f, 100f));

            // Unos pocos autos: hilera corta al este, una combi atravesada, uno con la puerta abierta y una camioneta escondite.
            for (int i = 0; i <= 4; i++)
            {
                float x = 6.3f + i * 2.6f;
                marks.Line(DecWhite, new Vector3(x, 0, -14.5f), new Vector3(x, 0, -9.5f));
                if (i < 4 && rng.NextDouble() < 0.8) PieceCar(t, RandomKind(), new Vector3(x + 1.3f, 0f, -12f), 0f);
            }
            PieceCar(t, "Van", new Vector3(-9.5f, 0f, 4.5f), 90f, "White");
            var door = Clone(sedanDoorPrefab, t, new Vector3(9.5f, 0f, 11f), Quaternion.Euler(0f, 35f, 0f));
            door.name = "Sedan_PuertaAbierta";
            HideCar(t, new Vector3(12.5f, 0f, 2.5f), 270f, Vector3.left, "Black");
            HideCar(t, new Vector3(-13.5f, 0f, -13f), 90f, Vector3.right, "Gray");
            Sign(t, "ESTACIONAMIENTO\nE-3", new Vector3(4.4f, 0f, -13.6f), 180f, M("M_L07_SignBlue"), Color.white, 1.2f, 0.6f, 2.3f, 0.1f);
            Lamp(t, pathLamp, new Vector3(-6.5f, 0f, -3f), 0f);
            Lamp(t, pathLamp, new Vector3(6.5f, 0f, 5.5f), 0f);
            Lamp(t, pathLamp, new Vector3(-7f, 0f, 14f), 0f, LampState.Dead);
            Lamp(t, roadLampSingle, new Vector3(9f, 0f, -16.2f), 0f);
            Lamp(t, roadLampSingle, new Vector3(-9f, 0f, 16.2f), 180f);
            // Techado de lámina sobre la hilera corta (foto 4), barreras de obra y la señal de cruce peatonal (foto 2).
            Clone(canopyPrefab, t, new Vector3(8.9f, 0f, -12f), Quaternion.identity);
            Clone(canopyPrefab, t, new Vector3(14.1f, 0f, -12f), Quaternion.identity);
            Barriers(t, new Vector3(-6f, 0f, -9f), 90f, 3);
            CrossingSign(t, new Vector3(2.6f, 0f, 3.4f), 180f);
            Cracks(marks, 6, 15f);
            marks.Save(t, "L07_Marks_Inicio");
            startPiece = SavePiece(root);
        }

        // ---------- Plaza de la fuente de la UTEZ ----------
        static void BuildPlazaPiece()
        {
            var root = Piece("plaza_utez", 1.3f);
            var t = root.transform;
            Vector3 c = Vector3.zero;
            // Plataforma de concreto circular (radio 15) y cuadrantes de pasto entre los caminos.
            var plaza = new MB(2);
            plaza.Lathe(0, c, new[] { new Vector2(15f, 0f), new Vector2(15f, 0.12f), new Vector2(0.01f, 0.12f) }, 48);
            for (int q = 0; q < 4; q++)
                plaza.Lathe(1, c, new[] { new Vector2(14.3f, 0.12f), new Vector2(14.3f, 0.16f), new Vector2(8.9f, 0.16f), new Vector2(8.9f, 0.12f) }, 10, q * 90f + 8f, q * 90f + 82f);
            var plazaGo = Renderable(t, "Plaza_Fuente", SaveMesh(plaza.ToMesh("L07_Plaza", true)), M("M_L07_Concrete"), M("M_L07_Grass"));
            var pm = new MB(1);
            pm.Lathe(0, c, new[] { new Vector2(15f, 0f), new Vector2(15f, 0.12f), new Vector2(0.01f, 0.12f) }, 32);
            plazaGo.AddComponent<MeshCollider>().sharedMesh = SaveMesh(pm.ToMesh("L07_Plaza_Collider"));

            // La fuente: aparentemente normal, pero el agua está congelada a medio chorro. Iluminada desde dentro.
            Fountain(t, "Fuente_UTEZ", FountainMeshCached("L07_Fountain_Plaza", 5f, true, false), FountainMats(false), c + Vector3.up * 0.12f, Quaternion.identity, 5f);
            Glow(t, "Resplandor_Fuente", c, new Color(1f, 0.6f, 0.32f), 8.5f, 7f, 2.4f);
            FlatAnchor(t, "Borde de la fuente UTEZ", Rim(c, 5f, 215f, 0.12f + 0.452f));

            int b = 0;
            foreach (float a in new[] { 45f, 135f, 225f, 315f })
            {
                Vector3 p = c + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 7.1f, 0.12f, Mathf.Sin(a * Mathf.Deg2Rad) * 7.1f);
                RedBench(t, p, 90f - a + 180f);
                if (b++ == 1) FlatAnchor(t, "Banca roja", p + new Vector3(0f, 0.445f, 0f) + Quaternion.Euler(0f, 90f - a + 180f, 0f) * new Vector3(0.4f, 0f, 0.1f));
            }
            int k = 0;
            for (float a = 22.5f; a < 360f; a += 45f)
            {
                Vector3 p = c + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 11.4f, 0.16f, Mathf.Sin(a * Mathf.Deg2Rad) * 11.4f);
                Lamp(t, pathLamp, p, 0f, k == 3 ? LampState.Dead : k == 6 ? LampState.Flicker : LampState.Lit);
                k++;
            }
            int pk = 0;
            foreach (float a in new[] { 30f, 75f, 150f, 210f, 255f, 330f })
            {
                Vector3 p = c + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 13.2f, 0.16f, Mathf.Sin(a * Mathf.Deg2Rad) * 13.2f);
                Palm(t, p, pk % 3);
                if (pk == 3) FlatAnchor(t, "Pie de palmera de la plaza", p + new Vector3(0.55f, 0.005f, 0.3f));
                pk++;
            }

            // Letrero monumental "UTEZ" en la orilla sur de la plaza.
            var mono = Group("Monumento_UTEZ", t);
            Box(mono, "Bloque", new Vector3(4.4f, 1.1f, 0.7f), M("M_L07_RedUtez"), new Vector3(0f, 0f, -15.9f));
            var t1 = KitBuilder.Text(mono, "UTEZ", 0.42f, new Color(0.9f, 0.9f, 0.86f), new Vector3(0f, 0.62f, -16.26f));
            t1.transform.localRotation = Quaternion.identity;
            var t2 = KitBuilder.Text(mono, "UNIVERSIDAD TECNOLÓGICA EMILIANO ZAPATA", 0.06f, new Color(0.85f, 0.85f, 0.8f), new Vector3(0f, 0.2f, -16.26f));
            t2.transform.localRotation = Quaternion.identity;
            WallAnchor(t, "Monumento UTEZ", new Vector3(1.6f, 0.55f, -16.26f), Vector3.back);

            // Lo que rodea a la fuente real (foto 1): alas rojas en V sobre el pasto, el bloque «2030» y, al fondo, la barda de
            // pilares de piedra con reja roja.
            foreach (float a in new[] { 45f, 225f })
                RedWings(t, c + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 11.2f, 0.16f, Mathf.Sin(a * Mathf.Deg2Rad) * 11.2f), 90f - a);
            Block2030(t, c + new Vector3(Mathf.Cos(100f * Mathf.Deg2Rad) * 6.6f, 0.12f, Mathf.Sin(100f * Mathf.Deg2Rad) * 6.6f), 190f);
            StoneFence(t, new Vector3(-12.5f, 0f, 16.3f), new Vector3(12.5f, 0f, 16.3f));
            // Árboles de hoja ancha en las esquinas del bloque, fuera de la plaza (lejos de los faroles).
            int tv = 0;
            foreach (var (x, z) in new[] { (-14.6f, 13.8f), (14.6f, 13.8f), (-14.6f, -13.6f), (14.6f, -13.6f) }) Tree(t, new Vector3(x, 0f, z), tv++);
            setPieces.Add(SavePiece(root));
        }

        // ---------- Fuente seca, sillas mirando la niebla ----------
        static void BuildDryFountainPiece()
        {
            var root = Piece("fuente_seca", 1f);
            var t = root.transform;
            var marks = new Marks();
            var fc = new Vector3(-4f, 0f, 4f);
            Fountain(t, "Fuente_Seca", FountainMeshCached("L07_Fountain_Dry", 3.8f, false, true), FountainMats(true), fc, Quaternion.identity, 3.8f);
            FlatAnchor(t, "Borde de la fuente seca", Rim(fc, 3.8f, 300f));
            for (int i = 0; i < 6; i++) marks.Quad(DecCrack, fc + new Vector3(Rf(-2f, 2f), 0, Rf(-2f, 2f)), Rf(1.5f, 3f), Rf(1.5f, 3f), Rf(0f, 360f));
            Lamp(t, pathLamp, new Vector3(1.5f, 0f, 4f), 0f, LampState.Dead);
            Lamp(t, pathLamp, new Vector3(8f, 0f, 9f), 0f);
            Lamp(t, pathLamp, new Vector3(-9f, 0f, -2f), 0f, LampState.Flicker);
            Box(t, "BancaSolitaria", new Vector3(1.8f, 0.45f, 0.5f), M("M_L07_Bench"), new Vector3(6f, 0f, -3f), 90f);
            FlatAnchor(t, "Banca junto a la fuente seca", new Vector3(6f, 0.456f, -3.4f));
            for (int i = 0; i < 3; i++) Clone(chairPrefab, t, new Vector3(-6f + i * 1.2f, 0f, -9f), Quaternion.Euler(0f, 180f, 0f));
            FlatAnchor(t, "Frente a las sillas", new Vector3(-4.8f, 0.016f, -9.9f));
            Tree(t, new Vector3(-12f, 0f, -8f)); Tree(t, new Vector3(11f, 0f, 10f)); Palm(t, new Vector3(-13f, 0f, 12f), 2, -12f);
            PieceCar(t, "Hatch", new Vector3(-11f, 0f, -13.5f), 42f, "Beige");
            var crooked = PieceCar(t, "Sedan", new Vector3(10f, 0f, -11f), 175f, null, true, false);
            StripLights(crooked);
            // Caminos que aparecen y desaparecen.
            foreach (var (x0, z0, x1, z1) in new[] { (-15f, 9f, -9f, 15f), (3f, -15f, 3f, -7f), (12f, 2f, 15f, 5f) })
            {
                var d = new Vector3(x1 - x0, 0, z1 - z0);
                Box(t, "CaminoTrunco", new Vector3(2f, 0.1f, d.magnitude), M("M_L07_Concrete"), new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            }
            // Líneas de cajones que no llevan a ninguna parte.
            for (int i = 0; i < 6; i++) marks.Line(DecWhite, new Vector3(5f + i * 2.6f, 0, 12f), new Vector3(5f + i * 2.6f + 0.6f, 0, 16.5f));
            Cracks(marks, 10, 15f);
            marks.Save(t, "L07_Marks_FuenteSeca");
            setPieces.Add(SavePiece(root));
        }

        // ---------- Fuente hundida (zona anómala: el asfalto se traga la fuente y los autos) ----------
        static void BuildSunkFountainPiece()
        {
            var root = Piece("fuente_hundida", 1.1f, true, true, true);
            var t = root.transform;
            var bumps = new[] { new Vector4(0f, 0f, 8.5f, -0.9f), new Vector4(9f, -8f, 3.8f, -0.6f), new Vector4(-9f, 7.5f, 3.2f, 0.3f), new Vector4(-8f, -9f, 3.5f, -0.5f) };
            float H(float x, float z)
            {
                float y = 0f;
                foreach (var b in bumps)
                {
                    float dx = x - b.x, dz = z - b.y;
                    float d2 = (dx * dx + dz * dz) / (b.z * b.z);
                    if (d2 < 6f) y += b.w * Mathf.Exp(-2.2f * d2);
                }
                // Los bordes del bloque quedan a nivel con los vecinos.
                float edge = Mathf.Clamp01((Half - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))) / 2.5f);
                return y * edge;
            }
            Vector3 Normal(float x, float z)
            {
                const float e = 0.25f;
                return new Vector3(-(H(x + e, z) - H(x - e, z)) / (2 * e), 1f, -(H(x, z + e) - H(x, z - e)) / (2 * e)).normalized;
            }
            int n = 34;
            var v = new List<Vector3>(); var nr = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float x = -Half + ChunkSize * i / n, z = -Half + ChunkSize * j / n;
                    v.Add(new Vector3(x, H(x, z), z)); nr.Add(Normal(x, z)); uv.Add(new Vector2((x + Half) / ChunkSize * 6f, (z + Half) / ChunkSize * 6f));
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(b);
                }
            var mesh = new Mesh { name = "L07_Ground_Hundido" };
            mesh.SetVertices(v); mesh.SetNormals(nr); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            mesh = SaveMesh(mesh);
            var ground = Renderable(t, "Asfalto_Hundido", mesh, M("M_L07_Asphalt"));
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;

            var f = Fountain(t, "Fuente_Hundida", FountainMeshCached("L07_Fountain_Sunk", 4.5f, true, false), FountainMats(false, false), new Vector3(0f, H(0f, 0f) - 0.55f, 0f), Quaternion.Euler(9f, 20f, -6f), 4.5f);
            Debris(t, Vector3.zero, 5.6f, H);
            Vector3 rimLocal = new Vector3(Mathf.Cos(200f * Mathf.Deg2Rad) * 4.72f, 0.452f, Mathf.Sin(200f * Mathf.Deg2Rad) * 4.72f);
            Anchor(t, "Borde de la fuente hundida", f.transform.TransformPoint(rimLocal), f.transform.rotation);

            var sunk = PieceCar(t, "SUV", new Vector3(9f, H(9f, -8f) - 0.7f, -8f), 25f, null, false, false);
            sunk.transform.rotation = Quaternion.Euler(-7f, 25f, 9f);
            StripLights(sunk);
            Anchor(t, "Techo del auto hundido", sunk.transform.TransformPoint(new Vector3(0f, Cars["SUV"].spec.RoofY + 0.006f, -0.8f)), sunk.transform.rotation);
            Debris(t, new Vector3(9f, 0f, -8f), 2.6f, H);
            var dive = PieceCar(t, "Sedan", new Vector3(-10f, -0.55f, 2f), 300f, null, false, false);
            dive.transform.rotation = Quaternion.Euler(0f, 300f, 0f) * Quaternion.Euler(30f, 0f, -4f);
            StripLights(dive);
            var floating = PieceCar(t, "Hatch", new Vector3(10f, 0.65f, 9f), 160f, null, false, false);
            floating.transform.rotation = Quaternion.Euler(2f, 160f, -4f);
            StripLights(floating);
            var unloaded = PieceCar(t, "SUV", new Vector3(-11f, 0f, -12f), 90f, null, false, false);
            var ur = unloaded.transform.Find("Body").GetComponent<MeshRenderer>();
            var um = ur.sharedMaterials; for (int i = 0; i < um.Length; i++) um[i] = M("M_L07_Unloaded"); ur.sharedMaterials = um;
            StripLights(unloaded);
            Palm(t, new Vector3(12f, H(12f, 2f) - 6.5f, 2f), 0, -6f); // hundida hasta la copa
            Lamp(t, pathLamp, new Vector3(-4f, H(-4f, 12f), 12f), 0f, LampState.Flicker);
            Lamp(t, roadLampSingle, new Vector3(13f, 0f, -15.5f), 0f);
            var marks = new Marks { height = H };
            // Una espiral de pintura y un cajón que cruza el pasillo.
            for (int k = 0; k < 18; k++)
            {
                float a0 = k * 0.6f, a1 = (k + 1) * 0.6f, r0 = 0.6f + k * 0.18f, r1 = 0.6f + (k + 1) * 0.18f;
                marks.Line(DecWhite, new Vector3(-10f + Mathf.Cos(a0) * r0, 0, 12f + Mathf.Sin(a0) * r0), new Vector3(-10f + Mathf.Cos(a1) * r1, 0, 12f + Mathf.Sin(a1) * r1));
            }
            marks.Line(DecWhite, new Vector3(4f, 0, -15f), new Vector3(8f, 0, -11f));
            for (int i = 0; i < 12; i++) marks.Quad(DecCrack, new Vector3(Rf(-15f, 15f), 0, Rf(-15f, 15f)), Rf(2f, 6f), Rf(2f, 6f), Rf(0f, 360f));
            marks.Save(t, "L07_Marks_FuenteHundida");
            setPieces.Add(SavePiece(root));
        }

        // ---------- Fuente desplazada: la cuenca en un lugar, el centro en otro, el agua de pie ----------
        static void BuildDisplacedFountainPiece()
        {
            var root = Piece("fuente_desplazada", 1f);
            var t = root.transform;
            Fountain(t, "Fuente_Desplazada", FountainMeshCached("L07_Fountain_Basin", 4f, true, false, 0f, 360f, false), FountainMats(false, false), new Vector3(-5f, 0f, 4f), Quaternion.identity, 4f);
            var c5 = Renderable(t, "Fuente_Desplazada_Centro", FountainCenterMesh(), FountainMats(true));
            c5.transform.position = new Vector3(4.5f, 0.25f, -4.5f);
            AddBox(c5, new Vector3(0f, 0.6f, 0f), new Vector3(2.8f, 1.6f, 2.8f));
            RedBench(t, new Vector3(-10.5f, 0.98f, 10f), 30f, new Vector3(180f, 0f, 0f));
            FlatAnchor(t, "Estructura roja volcada", new Vector3(-10.5f, 0.99f, 10f));
            RedBench(t, new Vector3(-1f, 2.3f, 9f), 75f, new Vector3(0f, 0f, 24f), false);
            var disc = new MB(1);
            disc.Lathe(0, Vector3.zero, new[] { new Vector2(2.2f, 0f), new Vector2(0.01f, 0f) }, 28);
            disc.Lathe(0, Vector3.zero, new[] { new Vector2(0.01f, -0.01f), new Vector2(2.2f, -0.01f) }, 28);
            var water = Renderable(t, "Agua_De_Pie", SaveMesh(disc.ToMesh("L07_Water_Disc")), M("M_L07_Water"));
            water.transform.SetPositionAndRotation(new Vector3(-3f, 2.3f, -2f), Quaternion.Euler(90f, 25f, 0f));
            Tree(t, new Vector3(9f, 0f, -12f), 0); Palm(t, new Vector3(-12f, 0f, -10f), 2); Palm(t, new Vector3(12f, 0f, 9f), 1);
            Lamp(t, pathLamp, new Vector3(3f, 0f, 10f), 0f);
            Lamp(t, pathLamp, new Vector3(-9f, 0f, -3f), 0f, LampState.Dead);
            Lamp(t, pathLamp, new Vector3(10f, 0f, 2f), 0f);
            Sign(t, "NO HAY\nSALIDA", new Vector3(13f, 0f, -14.5f), 180f, M("M_L07_SignRed"), Color.white, 0.8f, 0.55f, 2.2f, 0.1f);
            Box(t, "Parquimetro", new Vector3(0.4f, 1.4f, 0.3f), M("M_L07_SteelGray"), new Vector3(8f, 0f, 12f));
            Box(t, "Parquimetro_Pantalla", new Vector3(0.28f, 0.2f, 0.02f), M("M_L07_BoothGlass"), new Vector3(8f, 1.05f, 12f - 0.16f), 0f, false);
            WallAnchor(t, "Parquímetro", new Vector3(8f, 0.75f, 12f - 0.16f), Vector3.back);
            PieceCar(t, "SUV", new Vector3(-12.5f, 0f, -15f + 2.4f), 0f);
            var marks = new Marks();
            Cracks(marks, 8, 15f);
            marks.Save(t, "L07_Marks_FuenteDesplazada");
            setPieces.Add(SavePiece(root));
        }

        // ---------- Objetos universitarios trasladados por accidente ----------
        static void BuildTransportedPiece()
        {
            var root = Piece("transportados", 0.9f);
            var t = root.transform;
            for (int i = 0; i < 5; i++) Clone(lockerPrefab, t, new Vector3(-4f + i * 0.62f, 0f, -4f), Quaternion.Euler(0f, 180f, 0f));
            WallAnchor(t, "Casilleros en el asfalto", new Vector3(-3.38f, 1.25f, -4.27f), Vector3.back);
            if (whiteboardPrefab != null)
            {
                Clone(whiteboardPrefab, t, new Vector3(7f, 0.3f, 5f), Quaternion.Euler(0f, -90f, 0f));
                foreach (float dz in new[] { -1.4f, 1.4f }) Box(t, "PataPizarron", new Vector3(0.06f, 1.4f, 0.06f), M("M_L07_SteelGray"), new Vector3(7.06f, 0f, 5f + dz));
                WallAnchor(t, "Pizarrón en el estacionamiento", new Vector3(6.94f, 1.55f, 5f + 1.05f), Vector3.left);
            }
            for (int i = 0; i < 4; i++) Clone(chairPrefab, t, new Vector3(-8f + i * 1.2f, 0f, 9f), Quaternion.identity);
            FlatAnchor(t, "Frente a las sillas", new Vector3(-6.2f, 0.016f, 9.9f));
            if (deskPrefab != null) Clone(deskPrefab, t, new Vector3(-6.2f, 0f, 12f), Quaternion.Euler(0f, 180f, 0f));
            if (cartPrefab != null) Clone(cartPrefab, t, new Vector3(10f, 0f, -9f), Quaternion.Euler(0f, 30f, 0f));
            Lamp(t, pathLamp, new Vector3(2f, 0f, 2f), 0f, LampState.Flicker);
            Lamp(t, pathLamp, new Vector3(-12f, 0f, -12f), 0f);
            Tree(t, new Vector3(12f, 0f, 13f), 1);
            var marks = new Marks();
            // Cajones pintados sin autos, que se tuercen.
            for (int i = 0; i < 8; i++)
            {
                float x = -15f + i * 2.6f;
                marks.Line(DecWhite, new Vector3(x, 0, -16f), new Vector3(x + i * 0.25f, 0, -11f));
            }
            Cracks(marks, 8, 15f);
            marks.Save(t, "L07_Marks_Transportados");
            setPieces.Add(SavePiece(root));
        }

        // ---------- Salida: avenida de autos en batería, caseta de vigilancia y pluma ----------
        static void BuildExitPiece()
        {
            var root = Piece("salida", 0f, false, true);
            var t = root.transform;
            var marks = new Marks();
            // La avenida corre a lo largo de z: el jugador llega por -z (ParkingWorld gira la pieza hacia él).
            marks.Line(DecWhite, new Vector3(-3.5f, 0, -17f), new Vector3(-3.5f, 0, 14.5f));
            marks.Line(DecWhite, new Vector3(3.5f, 0, -17f), new Vector3(3.5f, 0, 14.5f));
            for (float z = -16f; z < 13f; z += 4f) marks.Line(DecYellow, new Vector3(0f, 0, z), new Vector3(0f, 0, z + 2f), 0.14f);
            PaintText(t, "SALIDA", new Vector3(0f, 0f, 9.5f), 0f, 1.1f, new Color(0.85f, 0.85f, 0.8f));
            int slot = 0;
            for (float z = -14.5f; z <= 9.6f; z += 3.3f, slot++)
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * 6.8f, yaw = side < 0 ? 60f : -60f;
                    Vector3 dirL = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                    Vector3 lineC = new Vector3(x, 0, z + 1.65f);
                    marks.Line(DecWhite, lineC - dirL * 2.3f, lineC + dirL * 2.3f);
                    if ((slot + (side < 0 ? 0 : 2)) % 4 == 3) continue; // huecos para cruzar
                    if (slot == 4 && side < 0) { HideCar(t, new Vector3(x, 0f, z), yaw, Vector3.right); continue; }
                    PieceCar(t, slot % 5 == 2 ? "SUV" : RandomKind(), new Vector3(x, 0f, z), yaw, null, rng.NextDouble() < 0.15, false);
                }
            foreach (float z in new[] { -12f, 2f }) Lamp(t, roadLampSingle, new Vector3(-5f, 0f, z), 90f);
            foreach (float z in new[] { -5f, 9f }) Lamp(t, roadLampSingle, new Vector3(5f, 0f, z), -90f);

            // Caseta de vigilancia: luz verdosa encendida y nadie dentro.
            var booth = Group("Caseta_Vigilancia", t);
            Vector3 bp = new Vector3(-7.4f, 0f, 13.2f);
            Box(booth, "Piso", new Vector3(3.4f, 0.15f, 3.4f), M("M_L07_Curb"), bp, 0f, false);
            Box(booth, "MuroBajo", new Vector3(3f, 1.0f, 3f), M("M_L07_BoothWall"), bp + Vector3.up * 0.15f, 0f, false);
            Box(booth, "Ventanas", new Vector3(2.96f, 1.2f, 2.96f), M("M_L07_BoothGlass"), bp + Vector3.up * 1.15f, 0f, false);
            foreach (var (dx, dz) in new[] { (-1.45f, -1.45f), (1.45f, -1.45f), (-1.45f, 1.45f), (1.45f, 1.45f) })
                Box(booth, "Esquina", new Vector3(0.12f, 1.25f, 0.12f), M("M_L07_BoothWall"), bp + new Vector3(dx, 1.15f, dz), 0f, false);
            Box(booth, "Techo", new Vector3(4f, 0.2f, 4f), M("M_L07_BoothWall"), bp + Vector3.up * 2.4f, 0f, false);
            Box(booth, "Repisa", new Vector3(3.2f, 0.05f, 0.36f), M("M_L07_Curb"), new Vector3(bp.x, 1.15f, bp.z - 1.5f - 0.17f), 0f, false);
            var boothText = KitBuilder.Text(booth, "CASETA DE VIGILANCIA", 0.11f, new Color(0.1f, 0.1f, 0.1f), bp + new Vector3(0f, 2.5f, -2.02f));
            boothText.transform.rotation = Quaternion.identity;
            var boothCol = booth.gameObject.AddComponent<BoxCollider>();
            boothCol.center = bp + Vector3.up * 1.3f;
            boothCol.size = new Vector3(3.1f, 2.6f, 3.1f);
            Glow(booth, "LuzCaseta", bp, new Color(0.6f, 1f, 0.7f), 4f, 3f, 1.8f);
            Note(t, noteLog, new Vector3(bp.x + 0.9f, 1.2f, bp.z - 1.5f - 0.17f), 180f);

            // Pluma levantada (la salida solo existe cuando ya tienes las firmas) y la línea de salida.
            Box(t, "Pluma_Poste", new Vector3(0.45f, 1.1f, 0.45f), M("M_L07_BarrierPost"), new Vector3(-4.1f, 0f, 14.7f));
            Box(t, "Pluma_Brazo", new Vector3(7.6f, 0.12f, 0.12f), M("M_L07_Barrier"), new Vector3(-3.95f, 4.76f, 14.7f), 0f, false, new Vector3(0f, 0f, 82f));
            var exitTrigger = new GameObject("SalidaEstacionamiento");
            exitTrigger.transform.SetParent(t, false);
            exitTrigger.transform.position = new Vector3(0f, 0f, 14.7f);
            var ec = exitTrigger.AddComponent<BoxCollider>();
            ec.center = new Vector3(0f, 1.1f, 0f);
            ec.size = new Vector3(7.5f, 2.2f, 0.4f);
            var exitDoor = exitTrigger.AddComponent<LevelExitDoor>();
            EdUtil.Set(exitDoor, "prompt", "Salir del estacionamiento");
            EdUtil.Set(exitDoor, "completesObjectiveId", "exit_parking");
            EdUtil.Set(exitDoor, "requiredObjectiveId", "find_cars"); // va después de las firmas: implica las dos tareas
            EdUtil.Set(exitDoor, "lockedPrompt", "Pluma de salida");
            EdUtil.Set(exitDoor, "lockedToast", "Todavía te faltan firmas o autos.");
            var marker = new GameObject("ExitPoint");
            marker.transform.SetParent(t, false);
            marker.transform.position = new Vector3(0f, 0f, 13.5f);

            // Cerca a lo ancho del bloque: solo se sale por la pluma.
            var fenceMb = new MB(2);
            void FenceRun(Vector3 a, Vector3 b)
            {
                Vector3 d = b - a;
                float len = d.magnitude;
                Vector3 dir = d / len;
                Vector3 sideN = Vector3.Cross(Vector3.up, dir);
                fenceMb.Quad(0, a, a + Vector3.up * 2.3f, b + Vector3.up * 2.3f, b, sideN, new Vector2(0, 0), new Vector2(0, 2.3f / 1.2f), new Vector2(len / 1.2f, 2.3f / 1.2f), new Vector2(len / 1.2f, 0));
                for (float s = 0f; s <= len + 0.01f; s += 3f) fenceMb.Cylinder(1, a + dir * s, a + dir * s + Vector3.up * 2.4f, 0.04f, 0.04f, 6);
                fenceMb.Cylinder(1, a + Vector3.up * 2.3f, b + Vector3.up * 2.3f, 0.025f, 0.025f, 5);
                var col = new GameObject("CercaCollider");
                col.transform.SetParent(t, false);
                col.transform.position = (a + b) * 0.5f;
                col.transform.rotation = Quaternion.LookRotation(dir);
                var bc = col.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 1.5f, 0f);
                bc.size = new Vector3(0.15f, 3f, len);
            }
            FenceRun(new Vector3(-16.9f, 0f, 15.4f), new Vector3(-3.8f, 0f, 15.4f));
            FenceRun(new Vector3(3.8f, 0f, 15.4f), new Vector3(16.9f, 0f, 15.4f));
            Renderable(t, "Cerca", SaveMesh(fenceMb.ToMesh("L07_Fence_Salida")), M("M_L07_Fence"), M("M_L07_FencePost"));

            // Pórtico con el letrero de SALIDA encendido.
            foreach (float x in new[] { -4.4f, 4.4f }) Box(t, "Portico_Poste", new Vector3(0.25f, 5.2f, 0.25f), M("M_L07_SteelGray"), new Vector3(x, 0f, 16.2f));
            Box(t, "Portico_Viga", new Vector3(9.2f, 0.3f, 0.3f), M("M_L07_SteelGray"), new Vector3(0f, 5.2f, 16.2f), 0f, false);
            Box(t, "Letrero_Salida", new Vector3(3.2f, 0.9f, 0.08f), M("M_L07_SignGreen"), new Vector3(0f, 4.25f, 16.05f), 0f, false);
            var txt = KitBuilder.Text(t, "SALIDA", 0.34f, Color.white, new Vector3(0f, 4.7f, 16.0f));
            txt.transform.rotation = Quaternion.identity;
            var sl = new GameObject("LuzLetrero");
            sl.transform.SetParent(t, false);
            sl.transform.SetPositionAndRotation(new Vector3(0f, 4.2f, 14.8f), Quaternion.Euler(60f, 180f, 0f));
            var spot = sl.AddComponent<Light>();
            spot.type = LightType.Spot; spot.color = new Color(0.45f, 1f, 0.6f); spot.intensity = 5f; spot.range = 12f; spot.spotAngle = 90f; spot.innerSpotAngle = 50f;
            spot.shadows = LightShadows.None; spot.lightmapBakeType = LightmapBakeType.Realtime;
            var halo = new MB(1);
            halo.Billboard(new Vector3(0f, 4.25f, 15.8f), 5f, 0.02f, new Color(0.4f, 1f, 0.55f, 0.45f));
            var hgo = Renderable(t, "HaloLetrero", SaveMesh(halo.ToMesh("L07_Halo_Salida", false, true, true, new Bounds(Vector3.zero, Vector3.one * 100f))), M("M_L07_Halo"));
            hgo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Sign(t, "SALIDA", new Vector3(-4.6f, 0f, -15.5f), 180f, M("M_L07_SignBlue"), Color.white, 0.9f, 0.35f, 2.3f, 0.1f);
            Barriers(t, new Vector3(6.5f, 0f, 14.2f), 0f, 2);
            CrossingSign(t, new Vector3(4.2f, 0f, -14f), 180f);
            marks.Save(t, "L07_Marks_Salida");
            exitPiece = SavePiece(root);
        }

        // ---------- El kit que lee ParkingWorld ----------
        static void BuildKitAsset()
        {
            kit = EdUtil.LoadOrCreate<ParkingKit>(PrefabFolder + "/L07_ParkingKit.asset");
            kit.chunkSize = ChunkSize;
            var kinds = new List<ParkingKit.CarKind>();
            // El sedán va primero (ParkingWorld usa el tipo 0 para el sedán con la puerta abierta). Los tres últimos son los
            // modelos con identidad: un ejemplar único de cada uno, con su color, es el objetivo de los autos (CarHunt); las copias
            // normales salen muy rara vez (~1 % cada modelo) y siempre con un color común, para no confundir.
            // Las SUV (todas son escondite) son ~28 % de los autos, para que siempre haya una cerca.
            foreach (var (name, weight) in new[] { ("Sedan", 0.37f), ("Hatch", 0.21f), ("SUV", 0.28f), ("Van", 0.11f),("SedanGT", 0.011f), ("Crossover", 0.011f), ("HatchSport", 0.011f) })
            {
                var k = Cars[name];
                var boxes = k.prefab.GetComponents<BoxCollider>();
                kinds.Add(new ParkingKit.CarKind
                {
                    name = name, prefab = k.prefab, weight = weight, mesh = k.mesh, noWheels = k.noWheels, cut = k.cut, cutZ = k.cutZ,
                    halfWidth = k.spec.halfWidth, frontZ = k.spec.frontZ, rearZ = k.spec.rearZ, tailY = k.spec.tailY, clearance = k.spec.clearance, roofY = k.spec.RoofY,
                    lowerCenter = boxes[0].center, lowerSize = boxes[0].size, cabinCenter = boxes[1].center, cabinSize = boxes[1].size,
                    signaturePaints = k.signaturePaint != null ? new[] { M("M_L07_Paint_" + k.signaturePaint) } : new Material[0],
                });
            }
            kit.cars = kinds.ToArray();
            kit.suvHide = suvHidePrefab;
            kit.sedanDoorOpen = sedanDoorPrefab;
            // Pintura con la proporción de un estacionamiento real (muchos blancos, grises y negros).
            var paints = new List<Material>();
            foreach (var (p, count) in new[] { ("White", 5), ("Silver", 4), ("Gray", 4), ("Black", 3), ("Red", 1), ("Blue", 1), ("Beige", 1), ("Green", 1) })
                for (int i = 0; i < count; i++) paints.Add(M("M_L07_Paint_" + p));
            kit.paints = paints.ToArray();
            kit.unloaded = M("M_L07_Unloaded"); kit.tailOn = M("M_L07_TailOn"); kit.tailOff = M("M_L07_TailOff");
            kit.glass = M("M_L07_CarGlass"); kit.glassLit = M("M_L07_CarGlassLit");
            kit.island = islandPrefab;
            kit.alleySegment = alleyPrefab;
            kit.palms = new[] { palmA, palmB, palmC };
            kit.trees = treePrefabs;
            kit.motos = motoPrefabs;
            kit.pathLamp = pathLamp;
            kit.debris = debrisPrefab;
            kit.props = propPrefabs.ToArray();
            kit.startPiece = startPiece;
            kit.exitPiece = exitPiece;
            kit.setPieces = setPieces.ToArray();

            var mb = new MB(1);
            mb.Quad(0, new Vector3(-Half, 0, -Half), new Vector3(-Half, 0, Half), new Vector3(Half, 0, Half), new Vector3(Half, 0, -Half), Vector3.up,
                new Vector2(0, 0), new Vector2(0, 6), new Vector2(6, 6), new Vector2(6, 0));
            var ground = mb.ToMesh("L07_Ground_Chunk");
            ground.RecalculateTangents();
            kit.groundFlat = SaveMesh(ground);
            kit.asphalt = M("M_L07_Asphalt");
            kit.paintWhite = M("M_L07_Paint"); kit.paintYellow = M("M_L07_PaintYellow"); kit.crack = M("M_L07_Crack"); kit.oil = M("M_L07_Oil");
            kit.blob = M("M_L07_Blob"); kit.groundGlow = M("M_L07_GroundGlow");
            kit.halo = M("M_L07_Halo"); kit.mist = M("M_L07_Mist"); kit.lensOff = M("M_L07_SodiumLensOff");
            kit.lampBuzz = Clips["l07_lamp_buzz_loop"];
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            Report.Add($"ParkingKit: {kit.cars.Length} tipos de auto, {kit.props.Length} objetos fuera de lugar, {kit.setPieces.Length} piezas especiales + inicio y salida.");
        }

        // =====================================================================================================
        // Escena: sistemas, jugador, guardias, horizonte. El estacionamiento lo genera ParkingWorld al cargar.
        // =====================================================================================================
        static void BuildScene()
        {
            rng = new System.Random(708);
            EdUtil.EnsureFolder(SceneFolder);
            // El NavMesh ya no se hornea: lo reconstruye ParkingWorld alrededor del jugador.
            if (AssetDatabase.DeleteAsset(SceneFolder + "/Level_07_NavMesh.asset")) Report.Add("Se borró el NavMesh horneado de la versión anterior (ahora se genera al jugar).");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            gSys = Group("_Systems"); gEnemies = Group("Enemies"); gAudio = Group("Audio"); gHorizon = Group("Horizonte");

            RenderSettings.skybox = M("M_L07_Sky");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0118f; // menos densa: se ve más lejos (ParkingWorld genera hasta ~105 m)
            RenderSettings.fogColor = FogColor;
            RenderSettings.reflectionIntensity = 0.4f; // sin sondas horneadas el cielo se reflejaba como un espejo
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.sun = null;

            // El generador.
            var worldGo = new GameObject("ParkingWorld");
            world = worldGo.AddComponent<ParkingWorld>();
            EdUtil.Set(world, "kit", kit);
            EdUtil.Set(world, "initialCenter", PlayerSpawn);
            var surface = worldGo.AddComponent<SurfaceTag>();
            surface.kind = SurfaceTag.Kind.Tile;
            surface.footstepOverride = ClipSet("l07_step_asphalt_1", "l07_step_asphalt_2", "l07_step_asphalt_3", "l07_step_asphalt_4");

            var slam = new GameObject("DoorSlamOnStart");
            slam.transform.SetParent(gSys, false);
            slam.transform.position = new Vector3(0f, 1f, -14.9f);
            slam.AddComponent<DoorSlamOnStart>();

            BuildHorizon();
            BuildSystems();
            BuildPlayer();
            BuildAudioScene();
            BuildGuards();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Report.Add("Escena guardada: " + ScenePath + " (sin estacionamiento: se genera al cargar).");
        }

        /// <summary>Lo que rodea al jugador sin importar a dónde camine: suelo lejano bajo la niebla y siluetas de edificios.</summary>
        static void BuildHorizon()
        {
            // Asfalto lejano (sin colisión), un poco por debajo de los bloques: la niebla nunca deja ver dónde terminan.
            var far = new GameObject("AsfaltoLejano");
            far.transform.SetParent(gHorizon, false);
            var mb = new MB(1);
            const float e = 360f;
            mb.Quad(0, new Vector3(-e, -0.07f, -e), new Vector3(-e, -0.07f, e), new Vector3(e, -0.07f, e), new Vector3(e, -0.07f, -e), Vector3.up,
                new Vector2(-e / 6f, -e / 6f), new Vector2(-e / 6f, e / 6f), new Vector2(e / 6f, e / 6f), new Vector2(e / 6f, -e / 6f));
            var farMesh = mb.ToMesh("L07_Ground_Far");
            farMesh.RecalculateTangents();
            var fr = Renderable(far.transform, "Plano", SaveMesh(farMesh), M("M_L07_Asphalt"));
            fr.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var ff = far.AddComponent<HorizonFollower>();
            EdUtil.Set(ff, "follow", 1f);
            EdUtil.Set(ff, "snap", 6f);

            // Siluetas de edificios: se acercan muy despacio al caminar hacia ellas (paralaje), nunca se alcanzan.
            var sil = new GameObject("Siluetas");
            sil.transform.SetParent(gHorizon, false);
            var sf = sil.AddComponent<HorizonFollower>();
            EdUtil.Set(sf, "follow", 0.97f);
            var buildings = new (Vector3 pos, Vector3 size, float yaw)[]
            {
                (new Vector3(-120f, 0f, 185f), new Vector3(70f, 12f, 16f), 4f), (new Vector3(-30f, 0f, 215f), new Vector3(48f, 9f, 18f), -6f),
                (new Vector3(60f, 0f, 200f), new Vector3(36f, 17f, 20f), 12f), (new Vector3(150f, 0f, 170f), new Vector3(60f, 10f, 14f), 35f),
                (new Vector3(205f, 0f, 40f), new Vector3(18f, 22f, 60f), 0f), (new Vector3(195f, 0f, -80f), new Vector3(16f, 9f, 50f), -10f),
                (new Vector3(90f, 0f, -200f), new Vector3(80f, 14f, 18f), 8f), (new Vector3(-60f, 0f, -220f), new Vector3(52f, 11f, 16f), -3f),
                (new Vector3(-190f, 0f, -110f), new Vector3(20f, 16f, 54f), 20f), (new Vector3(-210f, 0f, 30f), new Vector3(18f, 10f, 70f), -5f),
                (new Vector3(-160f, 0f, 130f), new Vector3(26f, 26f, 22f), 15f),
            };
            foreach (var bld in buildings)
            {
                var go = new GameObject("SiluetaEdificio");
                go.transform.SetParent(sil.transform, false);
                go.transform.SetPositionAndRotation(bld.pos, Quaternion.Euler(0f, bld.yaw, 0f));
                go.AddComponent<MeshFilter>().sharedMesh = L07Box(bld.size.x, bld.size.y, bld.size.z, 6f);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = M("M_L07_Silhouette");
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.lightProbeUsage = LightProbeUsage.Off;
            }
        }

        // ---------- Guardias: 1 hostil y 2 inofensivos con rutas que acompañan al jugador, y 1 hostil que ronda la firma ----------
        static PatrolRoute MakeRoute(string name, int points, Vector2 radius, float recenter, float offset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(gEnemies, false);
            var route = go.AddComponent<PatrolRoute>();
            for (int i = 0; i < points; i++)
            {
                var wp = new GameObject("WP_" + i);
                wp.transform.SetParent(go.transform, false);
                float a = (offset + i * 360f / points) * Mathf.Deg2Rad;
                wp.transform.position = PlayerSpawn + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius.y;
            }
            var dyn = go.AddComponent<DynamicPatrolRoute>();
            EdUtil.Set(dyn, "radius", radius);
            EdUtil.Set(dyn, "recenterDistance", recenter);
            EdUtil.Set(dyn, "angleOffset", offset);
            return route;
        }

        static PatrolRoute routeHostile, routeWatcher, routeHarmlessA, routeHarmlessB;
        static readonly Vector3 HostileStart = new Vector3(-30f, 0f, 0f);
        /// <summary>Solo hasta que aparezca la primera firma: entonces reaparece junto a ella.</summary>
        static readonly Vector3 WatcherStart = new Vector3(30f, 0f, 0f);
        static readonly Vector3 HarmlessStartA = new Vector3(30f, 0f, -17f);
        static readonly Vector3 HarmlessStartB = new Vector3(-8f, 0f, 51f);

        static void BuildGuards()
        {
            routeHostile = MakeRoute("Route_Guardia", 7, new Vector2(18f, 42f), 24f, 0f);
            routeHarmlessA = MakeRoute("Route_Inofensivo_1", 6, new Vector2(22f, 50f), 30f, 60f);
            routeHarmlessB = MakeRoute("Route_Inofensivo_2", 6, new Vector2(22f, 50f), 30f, 200f);

            var hostile = (GameObject)PrefabUtility.InstantiatePrefab(guardHostile, gEnemies);
            hostile.name = "Guardia_Corrompido";
            hostile.transform.position = HostileStart;
            var ai = hostile.GetComponent<TeacherAI>();
            EdUtil.Set(ai, "definition", enemy7);
            EdUtil.Set(ai, "route", routeHostile);

            // Guardia de las firmas (decisión 2026-12-03): mismo prefab y mismos valores que el hostil; su ruta rodea la
            // firma activa (anillo de 8-22 m) y su correa lo ancla a ella (SignatureWatcher).
            routeWatcher = MakeRoute("Route_Guardia_Firmas", 6, new Vector2(8f, 22f), 24f, 120f);
            var watcher = (GameObject)PrefabUtility.InstantiatePrefab(guardHostile, gEnemies);
            watcher.name = "Guardia_Firmas";
            watcher.transform.position = WatcherStart;
            var wai = watcher.GetComponent<TeacherAI>();
            EdUtil.Set(wai, "definition", enemy7);
            EdUtil.Set(wai, "route", routeWatcher);
            var sw = watcher.AddComponent<SignatureWatcher>();
            EdUtil.Set(sw, "spawner", signatureSpawner);
            EdUtil.Set(sw, "route", routeWatcher.GetComponent<DynamicPatrolRoute>());

            foreach (var (name, pos, route) in new[] { ("Guardia_Inofensivo_1", HarmlessStartA, routeHarmlessA), ("Guardia_Inofensivo_2", HarmlessStartB, routeHarmlessB) })
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(guardHarmless, gEnemies);
                g.name = name;
                g.transform.position = pos;
                EdUtil.Set(g.GetComponent<HarmlessTeacherAI>(), "route", route);
            }
            Report.Add("Guardias: 1 hostil (TeacherAI + GuardScreamer + GuardRadioSweep + GuardLeash) y 2 inofensivos, con rutas (DynamicPatrolRoute) que se recolocan alrededor del jugador, y 1 hostil de las firmas (SignatureWatcher) que ronda la firma activa.");
        }
    }
}
