using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aula0.AI;
using Aula0.Interaction;
using Aula0.Levels;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Renderiza capturas del Nivel 7 a Logs/shots_l7. Como el estacionamiento se genera al jugar, aquí se genera en el editor
    /// con una semilla fija y se fuerzan las piezas especiales alrededor del inicio para verlas todas: inicio, hileras, zonas
    /// anómalas, plaza de la fuente de la UTEZ, fuentes rotas, objetos transportados, salida, el escondite bajo una camioneta,
    /// el guardia, el screamer y los faros. No guarda nada: al terminar vuelve a abrir la escena tal como estaba.
    /// Menú «Aula 0 > Capturas del Nivel 7» o Library/aula0_shots_l7.request.
    /// </summary>
    [InitializeOnLoad]
    public static class Level07Shots
    {
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_shots_l7.request");
        static string OutFolder => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_l7");
        static double nextPoll;

        const int Seed = 1234;
        const float C = 34f; // tamaño del bloque

        static Level07Shots() => EditorApplication.update += Poll;

        [MenuItem("Aula 0/Capturas del Nivel 7")]
        static void Menu() => File.WriteAllText(RequestFile, "go");

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile) || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (Lightmapping.isRunning || Level07Builder.IsRunning) return;
            File.Delete(RequestFile);
            Run();
        }

        static Vector3 V(float cx, float cz, float x, float y, float z) => new Vector3(cx * C + x, y, cz * C + z);

        public static void Run()
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), Level07Builder.ScenePath)))
            {
                Debug.LogError("[Aula0 N7] No existe la escena del Nivel 7. Constrúyela antes.");
                return;
            }
            EditorSceneManager.OpenScene(Level07Builder.ScenePath);
            Directory.CreateDirectory(OutFolder);
            foreach (var old in Directory.GetFiles(OutFolder, "*.png")) File.Delete(old);
            var log = new List<string>();

            var world = Object.FindAnyObjectByType<ParkingWorld>();
            if (world == null) { Debug.LogError("[Aula0 N7] La escena no tiene ParkingWorld."); return; }
            world.Begin(Seed);
            // Escaparate: cada pieza especial en un bloque cercano al inicio.
            world.ForceSetPiece(new Vector2Int(2, 0), "plaza_utez", 0);
            world.ForceSetPiece(new Vector2Int(-2, 0), "fuente_seca", 0);
            world.ForceSetPiece(new Vector2Int(0, 2), "fuente_hundida", 0);
            world.ForceSetPiece(new Vector2Int(2, 2), "fuente_desplazada", 0);
            world.ForceSetPiece(new Vector2Int(-2, 2), "transportados", 0);
            world.ForceSetPiece(new Vector2Int(-2, -2), "acceso_muros", 0);
            Vector3 exit = world.ForceExit(new Vector2Int(0, -3), 2);
            world.GenerateAround(Vector3.zero, 3.2f);
            world.GenerateAround(V(0, -3, 0, 0, 0), 1.2f);
            Physics.SyncTransforms();
            log.Add("Semilla " + Seed + ": " + world.LoadedChunkCount + " bloques. Alrededor del inicio: " +
                    world.DescribeChunk(new Vector2Int(1, 0)) + ", " + world.DescribeChunk(new Vector2Int(-1, 1)) + ", " + world.DescribeChunk(new Vector2Int(1, -1)));

            var cam = MakeCamera();
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            void Shot(string name, Vector3 pos, Vector3 target)
            {
                world.RefreshLights(pos);
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos));
                Render(cam, rt, tex, name);
            }

            // Vista cenital (sin niebla) de los bloques generados.
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            world.RefreshLights(Vector3.zero);
            cam.orthographic = true;
            cam.orthographicSize = 95f;
            cam.farClipPlane = 400f;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 200f, 0f), Quaternion.Euler(90f, 0f, 0f));
            Render(cam, rt, tex, "00_bloques_cenital");
            cam.orthographic = false;
            cam.farClipPlane = 260f;
            RenderSettings.fog = fog;

            Vector3 spawn = Level07Builder.PlayerSpawn + Vector3.up * 1.55f;
            Shot("01_aparicion_hacia_el_norte", spawn, spawn + new Vector3(0f, 0.05f, 20f));
            Shot("02_puerta_de_docencia_a_la_espalda", spawn + new Vector3(0.5f, 0f, 2.5f), V(0, 0, 0, 1.6f, -15.1f));
            Shot("03_fuente_incompleta_y_paradero", V(0, 0, -4f, 1.65f, -1f), V(0, 0, 0f, 1.2f, 9.4f));
            Shot("04_hileras_hacia_el_este", V(0, 0, 16f, 1.65f, 17f), V(4, 0, 0f, 1.4f, 17f));
            Shot("05_hileras_hacia_el_oeste", V(-1, 0, 16f, 1.65f, 0f), V(-4, 0, 0f, 1.6f, 0f));
            Shot("06_luminarias_en_la_niebla", V(0, -1, 0f, 1.65f, 0f), V(-3, -1, 0f, 5f, 0f));
            Shot("07_plaza_fuente_utez", V(2, 0, -14f, 1.65f, -14f), V(2, 0, 0f, 2f, 0f));
            Shot("08_plaza_fuente_de_cerca", V(2, 0, 8.5f, 1.8f, -8.5f), V(2, 0, 0f, 2f, 0f));
            Shot("09_fuente_seca_y_sillas", V(-2, 0, 6f, 1.65f, -16f), V(-2, 0, -4f, 0.6f, 4f));
            Shot("10_fuente_hundida", V(0, 2, 12f, 1.65f, -15f), V(0, 2, 0f, 0f, 0f));
            Shot("11_fuente_desplazada", V(2, 2, 10f, 1.65f, -14f), V(2, 2, -3f, 1.6f, 2f));
            Shot("12_objetos_transportados", V(-2, 2, -3f, 1.65f, -14f), V(-2, 2, -1f, 1.2f, 0f));
            Shot("13_avenida_de_salida", exit + new Vector3(0f, 1.65f, 28f), exit + new Vector3(0f, 2f, 0f));
            // La pieza de salida está girada 180° (se llega desde el norte): la caseta queda al este de la avenida.
            Shot("14_caseta_y_pluma", exit + new Vector3(-3f, 1.65f, 7f), exit + new Vector3(3f, 1.4f, -1.5f));
            Shot("15_horizonte_norte", V(0, 1, 0f, 1.65f, 0f), V(0, 6, 0f, 8f, 0f));

            // Detalles tomados de las fotos de la universidad.
            Shot("16a_acceso_muro_de_piedra", V(-2, -2, 6f, 1.65f, -3f), V(-2, -2, -6f, 1.3f, 12f));
            Shot("16b_plaza_alas_y_barda", V(2, 0, -6f, 1.65f, 4f), V(2, 0, 2f, 1.2f, 16f));
            Transform Find(string prefix)
            {
                foreach (var tr in world.GetComponentsInChildren<Transform>(false))
                    if (tr.name.StartsWith(prefix) && Vector3.Distance(tr.position, Vector3.zero) > 20f) return tr;
                return null;
            }
            var moto = Find("L07_Moto");
            if (moto != null)
            {
                Vector3 m = moto.position;
                Shot("16c_hilera_de_motos", m + moto.forward * 6f + moto.right * 2.5f + Vector3.up * 1.6f, m + Vector3.up * 0.6f);
                log.Add($"Motos capturadas en ({m.x:0}, {m.z:0}).");
            }
            // Farol de globo de la plaza, de cerca.
            Vector3 globe = V(2, 0, Mathf.Cos(22.5f * Mathf.Deg2Rad) * 11.4f, 3.71f, Mathf.Sin(22.5f * Mathf.Deg2Rad) * 11.4f);
            Shot("16f_farol_de_globo", globe + new Vector3(-2.6f, -1.6f, -2.2f), globe);
            var tree = Find("Arbol");
            if (tree != null)
            {
                Vector3 p = tree.position;
                Shot("16d_isla_con_arbol_y_agave", p + new Vector3(5f, 1.6f, -7f), p + Vector3.up * 2.5f);
                Shot("16e_luminaria_led", p + new Vector3(3f, 1.6f, -9f), p + new Vector3(0f, 8.5f, -4.6f));
            }

            // Una zona anómala (si la semilla tiene una cerca) y una alameda.
            for (int r = 1; r <= 4; r++)
            {
                bool found = false;
                for (int x = -r; x <= r && !found; x++)
                    for (int z = -r; z <= r && !found; z++)
                    {
                        var c = new Vector2Int(x, z);
                        if (!world.IsLoaded(c)) continue;
                        string d = world.DescribeChunk(c);
                        if (!d.StartsWith("anomalo")) continue;
                        Shot("16_zona_anomala", V(x, z, -12f, 1.65f, 0f), V(x, z, 10f, 0.6f, -6f));
                        log.Add($"Zona anómala capturada en el bloque ({x}, {z}).");
                        found = true;
                    }
                if (found) break;
            }
            for (int x = -3; x <= 3; x++)
            {
                var c = new Vector2Int(x, -1);
                if (!world.IsLoaded(c) || !world.DescribeChunk(c).Contains("alameda")) continue;
                Shot("17_alameda", V(x, -1, 0f, 1.75f, -16f), V(x, -1, 0f, 3.5f, 14f));
                log.Add($"Alameda capturada en el bloque ({x}, -1).");
                break;
            }

            // Desde debajo de una camioneta escondite.
            HideSpot spot = null;
            foreach (var h in Object.FindObjectsByType<HideSpot>()) if (h.GetComponentInParent<ParkingWorld>() != null) { spot = h; break; }
            if (spot != null && spot.HidePoint != null)
            {
                world.RefreshLights(spot.HidePoint.position);
                cam.transform.SetPositionAndRotation(spot.HidePoint.position + Vector3.up * spot.CameraHeight, spot.HidePoint.rotation);
                Render(cam, rt, tex, "18_bajo_la_camioneta");
                log.Add("Escondite capturado: " + spot.name);
            }

            // Faros: los autos de las dos hileras que bordean el pasillo central del bloque (1, 0) y miran hacia él.
            int lit = 0;
            foreach (var car in Object.FindObjectsByType<CarLights>())
            {
                Vector3 p = car.transform.position;
                if (p.x < C * 0.5f || p.x > C * 3.5f || Mathf.Abs(p.z) > 14f) continue;
                bool facesAisle = (p.z < 0f && car.transform.forward.z > 0.5f) || (p.z > 0f && car.transform.forward.z < -0.5f);
                if (!facesAisle) continue;
                car.SetHeadlights(true);
                lit++;
            }
            foreach (var car in world.ExitAvenue) if (car != null) car.SetHeadlights(true);
            Shot("19_faros_marcando_la_ruta", V(0, 0, 16f, 1.65f, 0f), V(3, 0, 0f, 1f, 0f));
            Shot("20_avenida_encendida", exit + new Vector3(0f, 1.65f, 30f), exit + new Vector3(0f, 1.8f, 0f));
            log.Add($"Faros encendidos en el pasillo: {lit}; avenida: {world.ExitAvenue.Count}");

            // Los tres modelos con identidad (sedán GT amarillo, crossover azul y hatch verde lima), en el pasillo iluminado.
            var showcase = new GameObject("Muestra_Modelos");
            int shown = 0;
            foreach (var (prefabName, paint, x) in new[] { ("L07_Car_SedanGT", "Yellow", 28.5f), ("L07_Car_Crossover", "ElectricBlue", 34.6f), ("L07_Car_HatchSport", "Lime", 40.7f) })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Level07/" + prefabName + ".prefab");
                var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Level07/M_L07_Paint_" + paint + ".mat");
                if (prefab == null || mat == null) { log.Add("Falta el modelo " + prefabName); continue; }
                var car = Object.Instantiate(prefab, showcase.transform);
                car.transform.SetPositionAndRotation(new Vector3(x, 0f, 1.2f), Quaternion.Euler(0f, 270f, 0f));
                var body = car.transform.Find("Body").GetComponent<MeshRenderer>();
                var mats = body.sharedMaterials; mats[0] = mat; body.sharedMaterials = mats;
                shown++;
            }
            Shot("25_modelos_nuevos_de_frente", new Vector3(23.5f, 1.35f, -2.2f), new Vector3(31f, 0.75f, 1.2f));
            Shot("26_modelos_nuevos_de_lado", new Vector3(34.6f, 1.45f, -3.1f), new Vector3(34.6f, 0.8f, 1.2f));
            Object.DestroyImmediate(showcase);
            log.Add($"Modelos nuevos en la muestra: {shown}/3");

            // Comparación: las mismas vistas tal cual, sin halos (billboards de luminarias y faros) y sin halos ni bloom.
            // Se conservan las luces reales y los charcos de luz en el suelo.
            var compare = new (string name, Vector3 pos, Vector3 target)[]
            {
                ("faros_pasillo", V(0, 0, 16f, 1.65f, 0f), V(3, 0, 0f, 1f, 0f)),
                ("avenida", exit + new Vector3(0f, 1.65f, 30f), exit + new Vector3(0f, 1.8f, 0f)),
                ("luminarias_niebla", V(0, -1, 0f, 1.65f, 0f), V(-3, -1, 0f, 5f, 0f)),
                ("hileras", V(0, 0, 16f, 1.65f, 17f), V(4, 0, 0f, 1.4f, 17f)),
            };
            var haloMats = new HashSet<Material>
            {
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Level07/M_L07_Halo.mat"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Level07/M_L07_HaloCar.mat"),
            };
            var halos = new List<Renderer>();
            foreach (var r in Object.FindObjectsByType<Renderer>())
                foreach (var m in r.sharedMaterials)
                    if (m != null && haloMats.Contains(m) && r.enabled) { halos.Add(r); break; }
            UnityEngine.Rendering.Universal.Bloom bloom = null;
            var volume = Object.FindAnyObjectByType<UnityEngine.Rendering.Volume>();
            if (volume != null && volume.sharedProfile != null) volume.sharedProfile.TryGet(out bloom);
            bool bloomWas = bloom != null && bloom.active;
            foreach (var (variant, halosOn, bloomOn) in new[] { ("1_actual", true, true), ("2_sin_halos", false, true), ("3_sin_halos_ni_bloom", false, false) })
            {
                foreach (var r in halos) r.enabled = halosOn;
                if (bloom != null) bloom.active = bloomOn && bloomWas;
                foreach (var v in compare) Shot($"C_{v.name}_{variant}", v.pos, v.target);
            }
            foreach (var r in halos) r.enabled = true;
            if (bloom != null) bloom.active = bloomWas;
            log.Add($"Comparación de brillo: {halos.Count} mallas de halos, bloom {(bloom != null ? "encontrado" : "no encontrado")}.");

            // El guardia de cerca, con una pose de su animación procedural.
            var guard = Object.FindAnyObjectByType<TeacherAI>();
            if (guard != null)
            {
                Vector3 gp = V(-1, 0, 4f, 0f, 0f);
                guard.transform.SetPositionAndRotation(gp, Quaternion.Euler(0f, 90f, 0f));
                Pose(guard.transform);
                Vector3 camPos = gp + new Vector3(4.2f, 1.65f, 0f);
                Shot("21_guardia_de_cerca", camPos, gp + Vector3.up * 1.5f);
                camPos = gp + new Vector3(12f, 1.65f, 0.7f);
                Shot("22_guardia_en_la_niebla", camPos, gp + Vector3.up * 1.2f);

                // Modelo del screamer frente a la cámara (como durante la captura).
                if (PrefabUtility.IsPartOfPrefabInstance(guard.gameObject))
                    PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(guard.gameObject), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var rig = guard.transform.Find("ScreamerRig");
                if (rig != null)
                {
                    cam.transform.SetPositionAndRotation(gp + new Vector3(20f, 1.65f, 0f), Quaternion.Euler(0f, -90f, 0f));
                    rig.gameObject.SetActive(true);
                    rig.SetParent(cam.transform, false);
                    rig.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    var jaw = rig.Find("Head/Jaw");
                    if (jaw != null) jaw.localRotation = Quaternion.Euler(50f, 0f, 0f);
                    rig.localPosition = new Vector3(0f, -0.08f, 0.9f);
                    cam.fieldOfView = 60f;
                    Render(cam, rt, tex, "23_screamer_lejos");
                    rig.localPosition = new Vector3(0f, -0.08f, 0.38f);
                    cam.fieldOfView = 54f;
                    Render(cam, rt, tex, "24_screamer_cerca");
                    cam.fieldOfView = 70f;
                    rig.SetParent(guard.transform, false);
                    rig.gameObject.SetActive(false);
                }
            }

            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            world.Teardown();
            log.Add("Capturas: " + Directory.GetFiles(OutFolder, "*.png").Length);
            File.WriteAllLines(Path.Combine(OutFolder, "done.txt"), log);
            // Descarta los cambios hechos para las capturas.
            EditorSceneManager.OpenScene(Level07Builder.ScenePath);
        }

        static Camera MakeCamera()
        {
            var go = new GameObject("ShotCamera");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 260f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.requiresDepthOption = UnityEngine.Rendering.Universal.CameraOverrideOption.On;
            return cam;
        }

        static void Render(Camera cam, RenderTexture rt, Texture2D tex, string name)
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutFolder, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
        }

        static void Pose(Transform guard)
        {
            Transform F(string path) => guard.Find(path);
            var neck = F("Visual/Hips/Torso/Neck");
            if (neck != null) neck.localRotation = Quaternion.Euler(34f, 0f, 6f);
            var head = F("Visual/Hips/Torso/Neck/Head");
            if (head != null) head.localRotation = Quaternion.Euler(0f, -12f, 26f);
            var torso = F("Visual/Hips/Torso");
            if (torso != null) torso.localRotation = Quaternion.Euler(14f, 6f, -4f);
            var armR = F("Visual/Hips/Torso/ArmR");
            if (armR != null) armR.localRotation = Quaternion.Euler(-18f, 0f, -4f);
            var foreR = F("Visual/Hips/Torso/ArmR/ForeArmR");
            if (foreR != null) foreR.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            var legL = F("Visual/Hips/LegL");
            if (legL != null) legL.localRotation = Quaternion.Euler(-18f, 0f, 2f);
            var shinL = F("Visual/Hips/LegL/ShinL");
            if (shinL != null) shinL.localRotation = Quaternion.Euler(30f, 0f, 0f);
        }
    }
}
