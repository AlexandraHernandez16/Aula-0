using System;
using UnityEditor;
using UnityEngine;
using Aula0.Interaction;
using Aula0.Inventory;
using Aula0.Levels;

namespace Aula0.EditorTools
{
    public static partial class Level01Builder
    {
        // ---------- Mobiliario ----------
        static void BuildFurniture()
        {
            Shelves();
            ReadingTables();
            Reception();
            Sofas();
            Rooms();
            Misc();
        }

        /// <summary>Una hilera de estantes dobles de 0.9 m. (x,z) es el extremo inicial y la línea central de la hilera.</summary>
        static void ShelfRun(float x, float z, bool alongX, int modules)
        {
            var booksA = MaterialFactory.Get("M_BooksA");
            var booksB = MaterialFactory.Get("M_BooksB");
            for (int i = 0; i < modules; i++)
            {
                float off = 0.45f + 0.9f * i;
                var go = alongX ? Inst(K.shelf, gFurn, x + off, 0f, z, 0f) : Inst(K.shelf, gFurn, x, 0f, z + off, -90f);
                var mat = rng.Next(2) == 0 ? booksA : booksB;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                    if (r.name == "Books") r.sharedMaterial = mat;
            }
            float end = 0.9f * modules + 0.02f;
            if (alongX) Inst(K.shelfCap, gFurn, x + end, 0f, z, 0f);
            else Inst(K.shelfCap, gFurn, x, 0f, z + end, -90f);
        }

        static void ShelfSign(float x, float y, float z, float yaw, string text)
        {
            var go = Inst(K.signPlate, gProps, x, y, z, yaw);
            go.GetComponentInChildren<TextMesh>().text = text;
        }

        static void Shelves()
        {
            // Bloque izquierdo: 3 hileras con pasillos de 1.2 m. La hilera 1 toca el muro del auditorio.
            const float r1 = 16.1f, r2 = 14.3f, r3 = 12.5f;
            ShelfRun(1.0f, r1, true, 13); // 13 módulos: deja libre la puerta del auditorio (X 13.0-14.1)
            ShelfRun(1.0f, r2, true, 14);
            ShelfRun(1.0f, r3, true, 14);

            // Letreros de clasificación repetidos a propósito (cada pasillo muestra QA–QD y PC–QA).
            foreach (float sx in new[] { 12.4f, 2.2f })
            {
                ShelfSign(sx, 1.95f, r1 - 0.31f, 180f, "PC–QA");
                ShelfSign(sx, 1.95f, r2 + 0.31f, 0f, "QA–QD");     // pasillo A (señuelo)
                ShelfSign(sx, 1.95f, r2 - 0.31f, 180f, "QA–QD");   // pasillo B (correcto: cerrado al fondo)
                ShelfSign(sx, 1.95f, r3 + 0.31f, 0f, "PC–QA");
                ShelfSign(sx, 1.95f, r3 - 0.31f, 180f, "TA–TK");
            }

            // Cierre del pasillo B (sin salida) y carrito que sirve de escondite.
            Box(gFurn, "Shelf_DeadEnd", new Vector3(0.04f, 2.1f, 1.2f), "M_MetalCream", new Vector3(0.98f, 0f, 13.4f), 0f, true, null, true);
            var deadEndCart = Inst(K.cart, gFurn, 1.9f, 0f, 13.4f, 90f);
            deadEndCart.name = "BookCart_DeadEnd";

            // Columnas verticales junto a las mesas y a la sala de cómputo.
            ShelfRun(15.3f, 14.7f, false, 5);
            ShelfSign(15.61f, 1.95f, 15.5f, 90f, "QA–QD");
            ShelfRun(30.45f, 17.4f, false, 5); // empieza en Z 17.4: deja libre la puerta de la sala de cómputo (Z 16.2-17.3)
            ShelfSign(30.14f, 1.95f, 19.6f, -90f, "TA–TK");

            // Hilera sobre la sala de juntas.
            ShelfRun(6.6f, 7.9f, true, 9);

            Plate("COLECCIÓN GENERAL", 2.6f, 0.34f, 0.13f, new Vector3(7.5f, 2.85f, 16.28f), 180f);
            Plate("AUDITORIO", 1.5f, 0.3f, 0.13f, new Vector3(13.55f, 2.55f, 16.29f), 180f);
            Plate("SALA DE CÓMPUTO", 1.8f, 0.3f, 0.12f, new Vector3(30.79f, 2.55f, 16.75f), -90f);
            Plate("COLECCIÓN GENERAL", 2.6f, 0.34f, 0.13f, new Vector3(10.5f, 2.55f, 8.22f), 0f);
        }

        static void Plate(string text, float w, float h, float cap, Vector3 pos, float yaw)
        {
            var root = new GameObject("Sign_" + text);
            root.transform.SetParent(gProps, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            KitBuilder.Part(root.transform, "Plate", new Vector3(w, h, 0.02f), "M_SignPlate", new Vector3(0f, -h * 0.5f, 0f));
            KitBuilder.Text(root.transform, text, cap, new Color(0.01f, 0.01f, 0.01f), new Vector3(0f, 0f, 0.012f));
        }

        static void ChairsAround(float cx, float cz, int perSide, float spacing, float offsetZ)
        {
            for (int i = 0; i < perSide; i++)
            {
                float x = cx + (i - (perSide - 1) * 0.5f) * spacing;
                Inst(K.chair, gFurn, x, 0f, cz + offsetZ, 180f);
                Inst(K.chair, gFurn, x, 0f, cz - offsetZ, 0f);
            }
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
            SetField(spot, "hidePoint", hp.transform);
            SetField(spot, "exitPoint", ep.transform);
            SetField(spot, "cameraHeight", cameraHeight);
            SetField(spot, "lookRange", lookRange);
            SetField(spot, "prompt", prompt);
            return spot;
        }

        static void ReadingTables()
        {
            // Área central (8 mesas ovaladas, 2 columnas x 4) bajo las ventanas del fondo.
            foreach (float cx in new[] { 20.9f, 25.3f })
                foreach (float cz in new[] { 20.2f, 18.2f, 16.2f, 14.2f })
                {
                    Inst(K.tableOval, gFurn, cx, 0f, cz);
                    ChairsAround(cx, cz, 3, 0.55f, 0.75f);
                }

            // Mesas de lectura bajo las estanterías (lado izquierdo).
            foreach (var p in new[] { new Vector2(2.3f, 10.2f), new Vector2(9.5f, 10.2f), new Vector2(12.9f, 10.2f), new Vector2(1.8f, 8.0f) })
            {
                Inst(K.tableOval, gFurn, p.x, 0f, p.y);
                ChairsAround(p.x, p.y, 3, 0.55f, 0.75f);
            }

            // Mesa rectangular con escondite: el jugador se mete debajo.
            var hideTable = Inst(K.tableRect, gFurn, 4.7f, 0f, 8.0f);
            hideTable.name = "Table_Rect_Reading";
            Inst(K.chair, gFurn, 4.2f, 0f, 8.75f, 180f);
            Inst(K.chair, gFurn, 5.1f, 0f, 8.75f, 180f);
            Inst(K.chair, gFurn, 4.3f, 0f, 6.95f, 15f);
        }

        static void Reception()
        {
            // Mueble de recepción: anillo CERRADO con una abertura para el personal en el lado este (Z 6.35-7.5).
            for (int i = 0; i < 7; i++)
            {
                Inst(K.counter, gFurn, 20.6f + i, 0f, 5.0f, 0f);    // lado sur (hacia la entrada)
                Inst(K.counter, gFurn, 20.6f + i, 0f, 7.8f, 180f);  // lado norte (hacia los sillones)
            }
            Inst(K.counter, gFurn, 20.425f, 0f, 5.85f, 90f);        // extremo oeste, cerrado
            Inst(K.counter, gFurn, 20.425f, 0f, 6.9f, 90f);
            Inst(K.counter, gFurn, 26.775f, 0f, 5.85f, -90f);       // extremo este: solo un tramo, el hueco es la abertura

            foreach (float x in new[] { 22.0f, 23.6f, 25.2f })
            {
                Inst(K.computer, gFurn, x, 1.05f, 5.1f, 0f);        // monitor y teclado de cara al personal (norte)
                Inst(K.chair, gFurn, x, 0f, 6.4f, 180f);
            }

            // Torniquetes con barandales a cada lado del carril: entrada (izquierda) y salida (derecha).
            Railing(16.95f, 3.0f, 6.2f); Railing(18.65f, 3.0f, 6.2f);
            Railing(27.7f, 3.0f, 6.2f); Railing(29.45f, 3.0f, 6.2f);

            var entry = Inst(K.turnstile, gInter, 17.3f, 0f, 3.8f, 90f);
            entry.name = "Turnstile_Entrada";
            UnityEngine.Object.DestroyImmediate(entry.GetComponent<ExitTurnstile>());

            var exit = Inst(K.turnstile, gInter, 28.1f, 0f, 3.8f, 90f);
            exit.name = "Turnstile_Salida";
            UnityEngine.Object.DestroyImmediate(exit.GetComponent<ExitTurnstile>()); // en el Nivel 1 la salida no funciona: las puertas ya no llevan a ningún lado
        }

        /// <summary>Barandal metálico delgado (1.0 m) a lo largo de Z, como en el modelo.</summary>
        static void Railing(float x, float z0, float z1)
        {
            Box(gFurn, "Barandal", new Vector3(0.04f, 1.0f, z1 - z0), "M_CartMetal", new Vector3(x, 0f, (z0 + z1) * 0.5f), 0f, true, null, true);
        }

        static void Sofas()
        {
            // Hilera de tres sillones (2.0 + 1.5 + 2.0 m) frente a la recepción y dos laterales mirando al centro.
            foreach (var (x, w) in new[] { (21.6f, 2.0f), (23.35f, 1.5f), (25.1f, 2.0f) })
                Inst(K.sofa, gFurn, x, 0f, 10.8f, 180f).transform.localScale = new Vector3(w, 1f, 1f);
            Inst(K.sofa, gFurn, 20.0f, 0f, 11.1f, 90f).transform.localScale = new Vector3(1.6f, 1f, 1f);
            Inst(K.sofa, gFurn, 27.2f, 0f, 11.1f, -90f).transform.localScale = new Vector3(1.6f, 1f, 1f);
            foreach (var p in new[] { new Vector2(19.6f, 12.4f), new Vector2(27.6f, 12.4f), new Vector2(19.8f, 9.5f), new Vector2(27.4f, 9.5f) })
                Inst(K.plant, gFurn, p.x, 0f, p.y);
        }

        static void Rooms()
        {
            // Sala de juntas: mesa ovalada horizontal con 5 sillas por lado y una en cada extremo.
            var big = Inst(K.tableOval, gFurn, 10.7f, 0f, 3.2f);
            big.transform.localScale = new Vector3(2f, 1f, 1.45f);
            ChairsAround(10.7f, 3.2f, 5, 0.72f, 1.0f);
            Inst(K.chair, gFurn, 8.6f, 0f, 3.2f, 90f);
            Inst(K.chair, gFurn, 12.8f, 0f, 3.2f, -90f);

            // Sala y oficina (izquierda): escritorios con computadora.
            Inst(K.tableRect, gFurn, 1.6f, 0f, 2.6f, 90f);
            Inst(K.chair, gFurn, 0.9f, 0f, 2.6f, 90f); Inst(K.chair, gFurn, 2.3f, 0f, 2.6f, -90f);
            Inst(K.chair, gFurn, 0.9f, 0f, 1.7f, 90f); Inst(K.chair, gFurn, 2.3f, 0f, 3.5f, -90f);
            Inst(K.tableRect, gFurn, 4.8f, 0f, 1.3f);
            Inst(K.computer, gFurn, 4.8f, 0.75f, 1.3f, 180f);
            Inst(K.chair, gFurn, 4.8f, 0f, 2.1f, 180f);

            // Sala y oficina (derecha, 3.2 m de ancho).
            Inst(K.tableRect, gFurn, 34.6f, 0f, 15.0f, 90f);
            Inst(K.chair, gFurn, 33.8f, 0f, 15.0f, 90f); Inst(K.chair, gFurn, 35.4f, 0f, 15.0f, -90f);
            Inst(K.computer, gFurn, 34.6f, 0.75f, 15.0f, 90f);
            Inst(K.tableRect, gFurn, 34.8f, 0f, 11.6f, 90f);
            Inst(K.computer, gFurn, 34.8f, 0.75f, 11.6f, 90f);
            Inst(K.chair, gFurn, 35.6f, 0f, 11.6f, -90f);

            Bathrooms();

            // Auditorio: escenario con pantalla y atril, y 10 filas de butacas reales en dos bloques de 4 con pasillo central.
            Box(gFurn, "Stage", new Vector3(2.6f, 0.4f, 5.2f), "M_Wood", new Vector3(1.6f, 0f, 19.2f), 0f, true, null, true);
            Box(gFurn, "Screen_Frame", new Vector3(0.08f, 2.4f, 3.8f), "M_Dark", new Vector3(0.22f, 0.4f, 19.2f), 0f, false, null, true);
            Box(gFurn, "Screen_Panel", new Vector3(0.03f, 2.2f, 3.6f), "M_ScreenWhite", new Vector3(0.28f, 0.5f, 19.2f), 0f, false, null, true);
            Box(gFurn, "Lectern", new Vector3(0.6f, 1.1f, 0.5f), "M_Wood", new Vector3(2.5f, 0.4f, 19.2f), 0f, true, null, true);
            foreach (float sz in AuditoriumSeatZ)
                for (int row = 0; row < AuditoriumRows; row++)
                    Inst(K.seat, gFurn, AuditoriumRowX(row), 0.02f, sz, -90f);

            // Sala de cómputo (nivel 8, bloqueada): tres escritorios largos con 6 computadoras y sillas.
            foreach (float z in new[] { 20.9f, 19.6f, 18.3f })
            {
                var desk = Inst(K.tableRect, gFurn, 33.4f, 0f, z);
                desk.transform.localScale = new Vector3(2.6f, 1f, 0.9f);
                for (int i = 0; i < 6; i++)
                {
                    Inst(K.computer, gFurn, 31.7f + i * 0.7f, 0.75f, z, 180f);
                    Inst(K.chair, gFurn, 31.7f + i * 0.7f, 0f, z - 0.75f, 0f);
                }
            }
        }

        /// <summary>Baños (3.2 x 3.7 m): hombres al norte (cubículos con inodoro, mingitorios, lavabos) y mujeres al sur.</summary>
        const int AuditoriumRows = 10;
        static readonly float[] AuditoriumSeatZ = { 16.93f, 17.45f, 17.97f, 18.49f, 19.91f, 20.43f, 20.95f, 21.47f }; // pasillo central en Z 18.75-19.65
        static float AuditoriumRowX(int row) => 4.4f + 0.85f * row;

        static void Bathrooms()
        {
            // Hombres (Z 4.5-8.3): 3 cubículos pegados al muro norte, mingitorios en el muro sur, lavabos con espejo al este.
            foreach (float x in new[] { 34.0f, 35.0f })
                Box(gFurn, "Cubicle_Wall", new Vector3(0.04f, 1.8f, 1.5f), "M_LockerGray", new Vector3(x, 0f, 7.45f), 0f, true, null, true);
            foreach (float x in new[] { 33.5f, 34.5f, 35.5f })
            {
                Inst(K.toilet, gFurn, x, 0f, 7.85f, 180f);
                Box(gFurn, "Cubicle_Door", new Vector3(0.84f, 1.55f, 0.03f), "M_LockerGray", new Vector3(x, 0.25f, 6.72f), 0f, true, null, true);
            }
            Inst(K.urinal, gFurn, 33.6f, 0.65f, 4.72f, 0f);
            Inst(K.urinal, gFurn, 34.5f, 0.65f, 4.72f, 0f);
            Inst(K.sink, gFurn, 35.65f, 0f, 5.75f, -90f);

            // Mujeres (Z 1-4.5): 3 cubículos pegados al muro sur, lavabos con espejo al norte.
            foreach (float x in new[] { 34.0f, 35.0f })
                Box(gFurn, "Cubicle_Wall", new Vector3(0.04f, 1.8f, 1.5f), "M_LockerGray", new Vector3(x, 0f, 1.85f), 0f, true, null, true);
            foreach (float x in new[] { 33.5f, 34.5f, 35.5f })
            {
                Inst(K.toilet, gFurn, x, 0f, 1.45f, 0f);
                Box(gFurn, "Cubicle_Door", new Vector3(0.84f, 1.55f, 0.03f), "M_LockerGray", new Vector3(x, 0.25f, 2.58f), 0f, true, null, true);
            }
            Inst(K.sink, gFurn, 34.0f, 0f, 4.2f, 180f);
        }

        /// <summary>Baja o sube el objeto hasta que su punto más bajo toque el suelo (evita que algo quede flotando).</summary>
        static void SnapToFloor(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) return;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            go.transform.position += Vector3.up * (0.002f - b.min.y);
        }

        static void Misc()
        {
            foreach (var p in new[] { new Vector2(1.0f, 6.9f), new Vector2(14.3f, 17.0f), new Vector2(18.2f, 20.8f), new Vector2(31.6f, 12.0f) })
                Inst(K.plant, gFurn, p.x, 0f, p.y);

            // Carritos abandonados en los pasillos.
            Inst(K.cart, gFurn, 18.5f, 0f, 9.0f, 20f);
            Inst(K.cart, gFurn, 29.5f, 0f, 12.5f, -35f);

            // Desorden: sillas caídas y libros en el suelo.
            foreach (var p in new[] { new Vector3(5.6f, 9.4f, 40f), new Vector3(16.0f, 13.5f, -20f), new Vector3(27.5f, 16.0f, 110f) })
            {
                var c = Inst(K.chair, gFurn, p.x, 0.2f, p.y, p.z);
                c.transform.rotation = Quaternion.Euler(84f, p.z, 0f);
                SnapToFloor(c); // apoyada de verdad en el suelo, no flotando
            }
            for (int i = 0; i < 9; i++)
            {
                float x = 3f + (float)rng.NextDouble() * 24f;
                float z = 7.5f + (float)rng.NextDouble() * 6f;
                if (x > 14.2f && x < 20.5f && z < 8.8f) continue;
                Box(gProps, "Book_Floor", new Vector3(0.2f, 0.035f, 0.28f), "M_BooksA", new Vector3(x, 0f, z), (float)rng.NextDouble() * 360f, false, new Vector2(1f, 0.25f), true);
            }

            // Relojes detenidos (3:07).
            Inst(K.clock, gProps, 15.11f, 2.88f, 6.0f, 90f);
            Inst(K.clock, gProps, 0.11f, 2.88f, 9.5f, 90f);
            Inst(K.clock, gProps, 35.89f, 2.88f, 6.9f, -90f);

            // Torre de libros imposible sobre una mesa.
            for (int i = 0; i < 12; i++)
                Box(gProps, "ImpossibleBook", new Vector3(0.2f, 0.035f, 0.14f), "M_BooksB", new Vector3(12.9f + (i % 2) * 0.012f, 0.754f + i * 0.036f, 10.2f), i * 31f, false, new Vector2(1f, 0.25f), true);

            // Letrero "SILENCIO" en el pilar junto a la sala de juntas.
            Plate("SILENCIO", 0.7f, 0.2f, 0.09f, new Vector3(15.52f, 1.9f, 7.35f), 90f);

            // Ventiladores de techo.
            foreach (var p in new[] { new Vector2(23.1f, 19.2f), new Vector2(23.1f, 12.9f), new Vector2(8f, 9.4f), new Vector2(10.7f, 3.2f) })
                Inst(K.fan, gProps, p.x, 0f, p.y);

            // Fantasmas de papel: dos fijos y dos que cambian de lugar cuando nadie mira.
            var spots = new GameObject("GhostSpots").transform;
            spots.SetParent(gProps, false);
            foreach (var s in new[]
            {
                new Vector4(6.0f, 1.4f, 15.82f, 180f), new Vector4(9.0f, 1.2f, 12.78f, 0f), new Vector4(15.58f, 1.6f, 16.5f, 90f),
                new Vector4(12.0f, 1.5f, 14.02f, 180f), new Vector4(30.17f, 1.4f, 20.0f, -90f), new Vector4(4.2f, 1.6f, 14.58f, 0f)
            })
            {
                var t = new GameObject("Spot").transform;
                t.SetParent(spots, false);
                t.position = new Vector3(s.x, s.y, s.z);
                t.rotation = Quaternion.Euler(0f, s.w, 0f);
            }
            Inst(K.ghost, gProps, 3.5f, 1.5f, 14.02f, 180f);
            Inst(K.ghost, gProps, 13.4f, 1.2f, 14.58f, 0f);
            foreach (var start in new[] { new Vector4(6.0f, 1.4f, 15.82f, 180f), new Vector4(15.58f, 1.6f, 16.5f, 90f) })
            {
                var g = Inst(K.ghost, gProps, start.x, start.y, start.z, start.w);
                var mover = g.AddComponent<UnseenMover>();
                SetField(mover, "positions", spots);
            }

            // Sillas que giran hacia el jugador cuando no las mira.
            int turned = 0;
            foreach (var chair in gFurn.GetComponentsInChildren<Transform>())
            {
                if (chair.name != "Chair" || chair.position.x < 19f || chair.position.z < 13f) continue;
                if (rng.NextDouble() > 0.28) continue;
                // Un objeto que se mueve en ejecución no puede ser estático (static batching).
                foreach (var t in chair.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                chair.gameObject.AddComponent<UnseenTurner>();
                if (++turned >= 5) break;
            }
        }
    }
}
