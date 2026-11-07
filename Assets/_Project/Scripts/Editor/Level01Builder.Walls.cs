using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aula0.Interaction;

namespace Aula0.EditorTools
{
    public static partial class Level01Builder
    {
        enum Op { Door, Window, Glass, Gap }

        struct Opening
        {
            public float at, width;
            public Op type;
            public bool locked, flip;
            public string message;

            public static Opening Door(float at, bool locked = false, string message = null, bool flip = false) =>
                new Opening { at = at, width = 1.1f, type = Op.Door, locked = locked, message = message, flip = flip };
            public static Opening Window(float at, float width) => new Opening { at = at, width = width, type = Op.Window };
            public static Opening Glass(float at, float width) => new Opening { at = at, width = width, type = Op.Glass };
            public static Opening Gap(float at, float width) => new Opening { at = at, width = width, type = Op.Gap };
        }

        static void BuildWalls()
        {
            // Perímetro. Frente (Z=0): ventanas de Sala/Oficina y el hueco de la entrada principal (X 20.5-26.5).
            WallRun(0, 0, 36, 0,
                Opening.Window(1f, 4f), Opening.Window(5f, 2f), Opening.Gap(20.5f, 6f));
            EntranceDoors();
            // Fondo (Z=22): bandas de ventanas altas con vidrio oscuro (sin exterior visible).
            WallRun(0, 22, 36, 22,
                Opening.Window(6f, 4f), Opening.Window(10f, 4f), Opening.Window(14f, 4f),
                Opening.Window(18f, 4f), Opening.Window(22f, 4f), Opening.Window(26f, 4f));
            WallRun(0, 0, 0, 22);
            WallRun(36, 0, 36, 22);

            // Auditorio (nivel 9): bloqueado, visible por el vidrio.
            // Auditorio: la puerta está en el muro sur, junto al extremo de las estanterías (no del lado de las mesas);
            // el muro este solo tiene un cancel de vidrio.
            WallRun(0, 16.4f, 14.8f, 16.4f, Opening.Door(13.0f));
            WallRun(14.8f, 16.4f, 14.8f, 22, Opening.Glass(0.8f, 2.2f));
            // Sala de cómputo (nivel 8): bloqueada.
            // La puerta está en el muro oeste (da a la sala de lectura, no a la oficina vecina).
            WallRun(30.9f, 16, 30.9f, 22, Opening.Door(0.2f)); // Z 16.2-17.3: visible desde la sala, rotulada
            WallRun(30.9f, 16, 36, 16);

            // Sala, oficina y baños del lado derecho (3.2 m de ancho, como en el modelo de referencia).
            // Cancel de vidrio hacia la sala de lectura, con puerta.
            WallRun(32.8f, 14, 32.8f, 16, Opening.Door(0.2f), Opening.Glass(1.3f, 0.7f));
            WallRun(32.8f, 14, 36, 14);
            WallRun(32.8f, 9.4f, 32.8f, 13.8f, Opening.Glass(0f, 1.4f), Opening.Door(1.5f), Opening.Glass(2.6f, 1.8f));
            WallRun(32.8f, 9.4f, 36, 9.4f);
            WallRun(32.8f, 13.8f, 36, 13.8f);
            // Baños mujeres (sur, Z 1-4.5) y hombres (norte, Z 4.5-8.3), puertas hacia la sala.
            WallRun(32.8f, 1, 32.8f, 8.3f, Opening.Door(2.0f), Opening.Door(4.0f));
            WallRun(32.8f, 4.5f, 36, 4.5f);
            WallRun(32.8f, 8.3f, 36, 8.3f);
            WallRun(32.8f, 1, 36, 1);

            // Sala y oficina de la esquina inferior izquierda (cancel de vidrio hacia el pasillo).
            WallRun(3.2f, 0, 3.2f, 5.8f);
            WallRun(0, 5.8f, 6.4f, 5.8f,
                Opening.Door(0.6f), Opening.Glass(1.7f, 1.5f), Opening.Door(4.0f), Opening.Glass(5.1f, 1.3f));

            // Sala de juntas: cancel de vidrio al norte con puerta.
            WallRun(6.4f, 0, 6.4f, 7.0f);
            WallRun(15, 0, 15, 7.0f);
            WallRun(6.4f, 7.0f, 15, 7.0f,
                Opening.Glass(0f, 6.9f), Opening.Door(6.9f), Opening.Glass(8.0f, 0.6f));

            // Pilares y marcos de terracota (esquinas, fachada, fondo).
            foreach (var p in new[]
            {
                new Vector2(0.25f, 0.25f), new Vector2(35.75f, 0.25f), new Vector2(0.25f, 21.75f), new Vector2(35.75f, 21.75f),
                new Vector2(16.5f, 0.25f), new Vector2(29.5f, 0.25f), new Vector2(18f, 21.75f), new Vector2(30f, 21.75f),
                new Vector2(0.25f, 16.4f), new Vector2(35.75f, 13.8f), new Vector2(35.75f, 9.2f), new Vector2(35.75f, 4.4f), new Vector2(15.25f, 7.35f)
            })
                Inst(K.pillar, gWalls, p.x, 0f, p.y);

            BuildFacade();
        }

        static void WallRun(float x0, float z0, float x1, float z1, params Opening[] ops)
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
                PlaceOpening(a, dir, yaw, op);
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

        static void PlaceOpening(Vector2 a, Vector2 dir, float yaw, Opening op)
        {
            Vector2 c = a + dir * (op.at + op.width * 0.5f);
            switch (op.type)
            {
                case Op.Door:
                    Inst(K.doorFrame, gWalls, c.x, 0f, c.y, yaw);
                    Vector2 hinge = c - dir * 0.45f;
                    var leaf = Inst(K.doorLeaf, gInter, hinge.x, 0f, hinge.y, yaw);
                    var door = leaf.GetComponent<DoorInteractable>();
                    SetField(door, "locked", op.locked);
                    if (!string.IsNullOrEmpty(op.message)) SetField(door, "lockedMessage", op.message);
                    if (op.flip) SetField(door, "openAngle", -95f);
                    break;
                case Op.Window:
                    Inst(op.width > 3f ? K.window4 : K.window2, gWalls, c.x, 0f, c.y, yaw);
                    break;
                case Op.Glass:
                    GlassPanel(c, yaw, op.width);
                    break;
            }
        }

        static void GlassPanel(Vector2 c, float yaw, float width)
        {
            Box(gWalls, "GlassRail", new Vector3(width, 0.1f, 0.1f), "M_MetalCream", new Vector3(c.x, 0f, c.y), yaw, false);
            Box(gWalls, "Glass", new Vector3(width, 2.5f, 0.04f), "M_GlassClear", new Vector3(c.x, 0.1f, c.y), yaw, true);
            Box(gWalls, "GlassTop", new Vector3(width, 0.9f, 0.2f), "M_WallWhite", new Vector3(c.x, 2.6f, c.y), yaw, true);
        }

        /// <summary>Puertas de vidrio de la entrada principal: selladas, no conducen a la realidad.</summary>
        static void EntranceDoors()
        {
            GlassPanel(new Vector2(21.3f, 0f), 0f, 1.6f);
            GlassPanel(new Vector2(25.7f, 0f), 0f, 1.6f);
            Box(gWalls, "EntranceHeader", new Vector3(2.8f, 1.3f, 0.2f), "M_WallWhite", new Vector3(23.5f, 2.2f, 0f));
            Box(gWalls, "EntranceJambL", new Vector3(0.08f, 2.2f, 0.24f), "M_MetalCream", new Vector3(22.06f, 0f, 0f));
            Box(gWalls, "EntranceJambR", new Vector3(0.08f, 2.2f, 0.24f), "M_MetalCream", new Vector3(24.94f, 0f, 0f));

            foreach (var (x, yaw) in new[] { (22.1f, 0f), (24.9f, 180f) })
            {
                var d = Inst(K.glassDoor, gInter, x, 0f, 0.0f, yaw);
                var door = d.GetComponent<DoorInteractable>();
                SetField(door, "locked", true);
                SetField(door, "lockedMessage", "Las puertas no se abren. Afuera solo hay oscuridad.");
            }
        }

        /// <summary>Cielo nocturno y luna tras las ventanas (sin geometría visible del exterior).</summary>
        static void BuildExterior()
        {
            var root = new GameObject("Exterior").transform;
            Box(root, "NightSky_Back", new Vector3(36f, 12f, 0.1f), "M_NightSky", new Vector3(18f, -1f, 24.5f), 0f, false);
            Box(root, "NightSky_Front", new Vector3(14f, 12f, 0.1f), "M_NightSky", new Vector3(4f, -1f, -3.5f), 0f, false);
            var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moon.name = "Moon";
            UnityEngine.Object.DestroyImmediate(moon.GetComponent<Collider>());
            moon.transform.SetParent(root, false);
            moon.transform.position = new Vector3(23.1f, 3.4f, 24.2f);
            moon.transform.localScale = Vector3.one * 1.3f;
            moon.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Get("M_Moon");
            moon.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Fachada: marquesina roja con el letrero "BIBLIOTECA UTEZ" (visible desde dentro a través del vidrio).</summary>
        static void BuildFacade()
        {
            Box(gWalls, "Marquesina", new Vector3(13f, 0.18f, 2.2f), "M_SignRed", new Vector3(23f, 3.1f, -1.2f));
            // Postes que sostienen el letrero (antes quedaba colgando sin apoyo).
            Box(gWalls, "Poste_Letrero", new Vector3(0.3f, 3.1f, 0.3f), "M_Terracotta", new Vector3(16.7f, 0f, -0.5f));
            Box(gWalls, "Poste_Letrero", new Vector3(0.3f, 3.1f, 0.3f), "M_Terracotta", new Vector3(29.3f, 0f, -0.5f));
            BuildExterior();
            var banner = Box(gWalls, "Letrero_Fachada", new Vector3(13f, 1.0f, 0.25f), "M_SignRed", new Vector3(23f, 2.1f, -0.3f));
            // El texto debe leerse desde fuera (hacia -Z): rotación por defecto del TextMesh.
            KitBuilder.Text(banner.transform, "BIBLIOTECA UTEZ", 0.5f, Color.white, new Vector3(0f, 0.5f, -0.14f), TextAnchor.MiddleCenter)
                .transform.localRotation = Quaternion.identity;
        }
    }
}
