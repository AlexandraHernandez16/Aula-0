using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Renderiza capturas del Nivel 4 desde puntos clave (con lightmaps y postprocesado) a Logs/shots_l4, para revisar la
    /// cafetería contra el plano: acceso oeste, comedor, barra en L, cocina, cocina del fondo, lavamanos, muesca sureste y bosque.
    /// Menú «Aula 0 > Capturas del Nivel 4» o Library/aula0_shots_l4.request. Espera a que termine el horneado de luz.
    /// </summary>
    [InitializeOnLoad]
    static class Level04Shots
    {
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_shots_l4.request");
        static string OutFolder => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_l4");
        static double nextPoll;

        static readonly (string name, Vector3 pos, Vector3 target)[] Views =
        {
            ("01_spawn_acceso_hacia_el_comedor", new Vector3(1.4f, 1.65f, 12.0f), new Vector3(14.0f, 1.2f, 12.0f)),
            ("02_puerta_del_acceso", new Vector3(5.0f, 1.65f, 12.0f), new Vector3(0.0f, 1.4f, 12.0f)),
            ("03_comedor_desde_el_suroeste", new Vector3(1.0f, 2.6f, 1.0f), new Vector3(14.0f, 0.8f, 14.0f)),
            ("04_barra_en_L_y_caja", new Vector3(9.0f, 1.65f, 13.0f), new Vector3(15.0f, 1.0f, 18.5f)),
            ("05_pasillo_de_servicio_refrigeradores", new Vector3(9.4f, 1.65f, 19.0f), new Vector3(20.0f, 1.2f, 19.0f)),
            ("06_cocina_estufa_y_tarjas", new Vector3(20.8f, 1.65f, 19.5f), new Vector3(25.0f, 1.0f, 14.0f)),
            ("07_cocina_del_fondo", new Vector3(26.4f, 1.65f, 19.0f), new Vector3(29.5f, 1.0f, 15.5f)),
            ("08_lavamanos_y_espejo", new Vector3(20.0f, 1.65f, 8.2f), new Vector3(25.8f, 1.3f, 8.2f)),
            ("09_muesca_sureste_y_barandal", new Vector3(16.0f, 1.65f, 9.0f), new Vector3(24.0f, 0.8f, 3.0f)),
            ("10_comedor_hacia_el_oeste_y_bosque", new Vector3(17.0f, 1.65f, 8.0f), new Vector3(-6.0f, 1.0f, 12.0f)),
            ("11_vista_alta_desde_la_esquina_noroeste", new Vector3(0.8f, 6.5f, 21.4f), new Vector3(16.0f, 0.0f, 6.0f)),
            ("13_exterior_suroeste", new Vector3(-6.0f, 7.0f, -6.0f), new Vector3(12.0f, 3.0f, 12.0f)),
            ("12_escalera_de_acceso_desde_abajo", new Vector3(-14.0f, -1.5f, 12.0f), new Vector3(8.0f, 2.0f, 12.0f)),
        };

        static Level04Shots() => EditorApplication.update += Poll;

        [MenuItem("Aula 0/Capturas del Nivel 4")]
        static void Menu() => File.WriteAllText(RequestFile, "go");

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile) || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (Lightmapping.isRunning) return;
            File.Delete(RequestFile);
            Run();
        }

        static void Run()
        {
            EditorSceneManager.OpenScene(Level04Builder.ScenePath);
            Directory.CreateDirectory(OutFolder);
            foreach (var old in Directory.GetFiles(OutFolder, "*.png")) File.Delete(old);

            var go = new GameObject("TempShotCamera") { hideFlags = HideFlags.HideAndDontSave }; // no ensucia la escena
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            foreach (var v in Views)
            {
                cam.transform.position = v.pos;
                cam.transform.rotation = Quaternion.LookRotation(v.target - v.pos, Mathf.Abs((v.target - v.pos).normalized.y) > 0.95f ? Vector3.forward : Vector3.up);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(OutFolder, v.name + ".png"), tex.EncodeToPNG());
            }
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            File.WriteAllText(Path.Combine(OutFolder, "done.txt"), Views.Length + " capturas, lightmaps: " + LightmapSettings.lightmaps.Length);
        }
    }
}
