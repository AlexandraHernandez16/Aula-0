using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Detecta <c>Library/aula0_monster.request</c> (cada segundo, aunque el editor no tenga el foco) y lanza
    /// <see cref="MonsterShots.Run"/>. No actúa en Play ni mientras se compila.
    /// </summary>
    [InitializeOnLoad]
    static class MonsterShotsWatcher
    {
        const string Request = "Library/aula0_monster.request";
        static double next;

        static MonsterShotsWatcher()
        {
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1.0;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!File.Exists(Request)) return;
            File.Delete(Request);
            MonsterShots.Run();
        }
    }

    /// <summary>
    /// Aplica el aspecto de los profesores (<see cref="TeacherModelBuilder"/>), mide la silueta del monstruo en su pose horneada
    /// y toma capturas de frente, perfil, tres cuartos y primeros planos (cabeza y mano) con una escena de previsualización
    /// aislada (no toca la escena abierta). Salidas: <c>Logs/aula0_monster_report.txt</c> y <c>Logs/shots_monster/*.png</c>.
    /// La figura de 1.8 m de la derecha es la referencia de escala (el jugador).
    /// </summary>
    public static class MonsterShots
    {
        const string ReportPath = "Logs/aula0_monster_report.txt";
        const string ShotsDir = "Logs/shots_monster";

        [MenuItem("Aula 0/Capturas del monstruo")]
        public static void Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Informe del monstruo " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            try
            {
                TeacherModelBuilder.ApplyToPrefabs();
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TeacherModelBuilder.MonsterPrefab);
                if (prefab == null) throw new Exception("No existe " + TeacherModelBuilder.MonsterPrefab);
                Directory.CreateDirectory(ShotsDir);
                Shoot(prefab, sb);
                ShootExtra(sb, TeacherModelBuilder.HarmlessPrefab, "07_inofensivo");
                ShootExtra(sb, EdUtil.Root + "/Prefabs/Level07/L07_Guard_Corrupted.prefab", "09_guardia_hostil");
                ShootExtra(sb, EdUtil.Root + "/Prefabs/Level07/L07_Guard_Harmless.prefab", "10_guardia_inofensivo");
                sb.AppendLine("OK");
            }
            catch (Exception e)
            {
                sb.AppendLine("ERROR: " + e);
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, sb.ToString());
            Debug.Log("[MonsterShots] Informe en " + ReportPath);
        }

        static void Shoot(GameObject prefab, StringBuilder sb)
        {
            var pru = new PreviewRenderUtility();
            try
            {
                pru.camera.clearFlags = CameraClearFlags.SolidColor;
                pru.camera.backgroundColor = new Color(0.13f, 0.12f, 0.08f);
                pru.camera.nearClipPlane = 0.05f;
                pru.camera.farClipPlane = 60f;
                pru.ambientColor = new Color(0.30f, 0.29f, 0.22f);
                pru.lights[0].intensity = 0.85f;
                pru.lights[0].color = new Color(1f, 0.95f, 0.78f);
                pru.lights[0].transform.rotation = Quaternion.Euler(50f, -25f, 0f);
                pru.lights[1].intensity = 0.45f;
                pru.lights[1].color = new Color(0.8f, 0.85f, 0.9f);
                pru.lights[1].transform.rotation = Quaternion.Euler(20f, 150f, 0f);

                var monster = pru.InstantiatePrefabInScene(prefab);
                monster.transform.position = Vector3.zero;
                monster.transform.rotation = Quaternion.identity;

                var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.36f, 0.34f, 0.24f) };
                floorMat.SetFloat("_Smoothness", 0f);
                var refMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.25f, 0.4f, 0.55f) };
                refMat.SetFloat("_Smoothness", 0f);
                var floor = Prop("Floor", "Cube.fbx", floorMat, new Vector3(0f, -0.01f, 0f), new Vector3(12f, 0.02f, 12f));
                var player = Prop("Referencia 1.8 m", "Cube.fbx", refMat, new Vector3(1.7f, 0.9f, -1.6f), new Vector3(0.45f, 1.8f, 0.3f));
                pru.AddSingleGO(floor);
                pru.AddSingleGO(player);

                Measure(sb, monster);

                var head = monster.transform.Find("Visual/Hips/Torso/Chest/Neck/Head");
                Vector3 hp = head != null ? head.position : new Vector3(0f, 2.2f, 1f);
                var handL = FindDeep(monster.transform, "HandL");

                Capture(pru, "01_frente", new Vector3(0f, 1.5f, 7.0f), new Vector3(0f, 1.3f, 0f), 28f, 640, 900);
                Capture(pru, "02_perfil", new Vector3(7.0f, 1.5f, 0f), new Vector3(0f, 1.3f, 0.4f), 28f, 640, 900);
                Capture(pru, "03_tres_cuartos", new Vector3(4.6f, 1.9f, 4.6f), new Vector3(0f, 1.3f, 0.3f), 28f, 640, 900);
                Capture(pru, "04_cabeza", hp + new Vector3(0.35f, 0.08f, 1.15f), hp + new Vector3(0f, 0.06f, 0f), 30f, 640, 640);
                if (handL != null)
                    Capture(pru, "05_mano", handL.position + new Vector3(-0.9f, 0.25f, 0.9f), handL.position + new Vector3(0f, -0.15f, 0.05f), 30f, 640, 640);
                Capture(pru, "06_contrapicado", new Vector3(1.2f, 0.3f, 3.2f), new Vector3(0f, 1.9f, 0.6f), 55f, 640, 900);

                Object.DestroyImmediate(floorMat);
                Object.DestroyImmediate(refMat);
                sb.AppendLine("Capturas en " + ShotsDir + ": 01_frente, 02_perfil, 03_tres_cuartos, 04_cabeza, 05_mano, 06_contrapicado");
            }
            finally
            {
                pru.Cleanup();
            }
        }

        /// <summary>Capturas de un prefab real de enemigo (profesor inofensivo, guardias) con su IA desactivada porque no hay Play.</summary>
        static void ShootExtra(StringBuilder sb, string path, string tag)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { sb.AppendLine("Sin " + path + ": se omiten sus capturas."); return; }
            var pru = new PreviewRenderUtility();
            try
            {
                pru.camera.clearFlags = CameraClearFlags.SolidColor;
                pru.camera.backgroundColor = new Color(0.13f, 0.12f, 0.08f);
                pru.camera.nearClipPlane = 0.05f;
                pru.camera.farClipPlane = 60f;
                pru.ambientColor = new Color(0.30f, 0.29f, 0.22f);
                pru.lights[0].intensity = 0.85f;
                pru.lights[0].color = new Color(1f, 0.95f, 0.78f);
                pru.lights[0].transform.rotation = Quaternion.Euler(50f, -25f, 0f);
                pru.lights[1].intensity = 0.45f;
                pru.lights[1].transform.rotation = Quaternion.Euler(20f, 150f, 0f);
                var harmless = pru.InstantiatePrefabInScene(prefab);
                harmless.transform.position = Vector3.zero;
                harmless.transform.rotation = Quaternion.identity;
                var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.36f, 0.34f, 0.24f) };
                floorMat.SetFloat("_Smoothness", 0f);
                pru.AddSingleGO(Prop("Floor", "Cube.fbx", floorMat, new Vector3(0f, -0.01f, 0f), new Vector3(12f, 0.02f, 12f)));
                var bounds = new Bounds(Vector3.zero, Vector3.zero);
                bool first = true;
                foreach (var r in harmless.GetComponentsInChildren<MeshRenderer>())
                {
                    if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
                }
                foreach (var r in harmless.GetComponentsInChildren<MeshRenderer>())
                    if (r.sharedMaterial != null && r.sharedMaterial.name == "M_L07_GuardBadge") sb.AppendLine("  [" + r.name + " padre " + r.transform.parent.name + "] " + r.bounds.center.ToString("0.00") + " tamaño " + r.bounds.size.ToString("0.00"));
                foreach (var r in harmless.GetComponentsInChildren<MeshRenderer>())
                    if (r.name == "Badge") sb.AppendLine("  Placa en " + r.bounds.center.ToString("0.00") + "; Chest en " + FindDeep(harmless.transform, "Chest").position.ToString("0.00") + "; Hips en " + FindDeep(harmless.transform, "Hips").position.ToString("0.00"));
                sb.AppendLine("--- " + tag + ": altura " + bounds.max.y.ToString("0.00") + " m, suelo en " + bounds.min.y.ToString("0.00"));
                Capture(pru, tag + "_frente", new Vector3(0f, 1.5f, 7.0f), new Vector3(0f, 1.25f, 0f), 28f, 640, 900);
                Capture(pru, tag + "_tres_cuartos", new Vector3(4.6f, 1.9f, 4.6f), new Vector3(0f, 1.25f, 0.2f), 28f, 640, 900);
                // Cara de primer plano del susto (si el prefab la tiene): se oculta el cuerpo y se ladea la cabeza como en el juego.
                var screamer = FindDeep(harmless.transform, "ScreamerRig");
                if (screamer != null)
                {
                    var body = FindDeep(harmless.transform, "Visual");
                    if (body != null) body.gameObject.SetActive(false);
                    screamer.gameObject.SetActive(true);
                    var h = FindDeep(screamer, "Head");
                    if (h != null) h.localRotation = Quaternion.Euler(0f, 0f, 25f);
                    Capture(pru, tag + "_screamer", screamer.position + new Vector3(0.1f, 0.03f, 1.0f), screamer.position, 38f, 640, 640);
                }
                Object.DestroyImmediate(floorMat);
            }
            finally
            {
                pru.Cleanup();
            }
        }

        static GameObject Prop(string name, string builtinMesh, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = new GameObject(name);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>(builtinMesh);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.transform.position = pos;
            go.transform.localScale = scale;
            return go;
        }

        static void Capture(PreviewRenderUtility pru, string file, Vector3 camPos, Vector3 target, float fov, int w, int h)
        {
            var cam = pru.camera;
            cam.transform.position = camPos;
            cam.transform.LookAt(target);
            cam.fieldOfView = fov;
            pru.BeginStaticPreview(new Rect(0, 0, w, h));
            cam.Render();
            var tex = pru.EndStaticPreview();
            File.WriteAllBytes(ShotsDir + "/" + file + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var r = FindDeep(root.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        /// <summary>Mide la silueta de la pose horneada contra las especificaciones.</summary>
        static void Measure(StringBuilder sb, GameObject monster)
        {
            var renderers = monster.GetComponentsInChildren<MeshRenderer>();
            var all = new Bounds(monster.transform.position, Vector3.zero);
            bool first = true;
            float soleY = float.MaxValue, lowFinger = float.MaxValue, headTop = float.MinValue;
            foreach (var r in renderers)
            {
                if (first) { all = r.bounds; first = false; } else all.Encapsulate(r.bounds);
                if (r.name == "FootMesh") soleY = Mathf.Min(soleY, r.bounds.min.y);
                if (r.name == "FingerMesh") lowFinger = Mathf.Min(lowFinger, r.bounds.min.y);
                var p = r.transform.parent;
                if (p != null && p.name == "Head" && (r.name == "Skull" || r.name == "Hair")) headTop = Mathf.Max(headTop, r.bounds.max.y);
            }
            sb.AppendLine("--- Silueta de la pose horneada (metros)");
            sb.AppendLine("Triángulos de todas las piezas: " + CountTriangles(monster));
            sb.AppendLine("Altura de la silueta (suelo a punto más alto): " + (all.max.y - soleY).ToString("0.00") + " (la cabeza cuelga por delante; la altura erguida sería ~2.9-3.0)");
            sb.AppendLine("Suelas de los pies a y = " + soleY.ToString("0.000") + " (debe ser ~0)");
            sb.AppendLine("Dedos más bajos a " + (lowFinger - soleY).ToString("0.00") + " m del suelo (objetivo 0.15)");
            sb.AppendLine("Cabeza (parte más alta) a " + (headTop - soleY).ToString("0.00") + " m");
            sb.AppendLine("Extensión hacia adelante (z): de " + all.min.z.ToString("0.00") + " a " + all.max.z.ToString("0.00") + "; ancho (x): " + all.size.x.ToString("0.00"));
            var hips = FindDeep(monster.transform, "Hips");
            var neck = FindDeep(monster.transform, "Neck");
            var head = FindDeep(monster.transform, "Head");
            if (hips != null) sb.AppendLine("Pelvis a y = " + (hips.position.y - soleY).ToString("0.00") + " (objetivo ~1.3)");
            if (neck != null) sb.AppendLine("Base del cuello a y = " + (neck.position.y - soleY).ToString("0.00") + ", z = " + neck.position.z.ToString("0.00"));
            if (head != null) sb.AppendLine("Pivote de la cabeza a y = " + (head.position.y - soleY).ToString("0.00") + ", z = " + head.position.z.ToString("0.00") + ", giro Z " + head.localEulerAngles.z.ToString("0") + "°, Y " + head.localEulerAngles.y.ToString("0") + "°");
            var torso = FindDeep(monster.transform, "Torso");
            if (torso != null) sb.AppendLine("Inclinación de la columna (X): " + torso.localEulerAngles.x.ToString("0") + "°");
            var elbow = FindDeep(monster.transform, "ForearmL");
            if (elbow != null) sb.AppendLine("Flexión del codo (X): " + elbow.localEulerAngles.x.ToString("0") + "° (359-360 - valor = grados hacia adelante)");
        }

        static int CountTriangles(GameObject go)
        {
            int n = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null) n += mf.sharedMesh.triangles.Length / 3;
            return n;
        }
    }
}
