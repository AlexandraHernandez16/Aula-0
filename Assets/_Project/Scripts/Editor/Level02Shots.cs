using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Renderiza capturas del Nivel 2 desde puntos clave (con lightmaps y postprocesado) a Logs/shots_l2 para revisar pasillos,
    /// salones y distorsiones sin entrar al juego. Menú «Aula 0 > Capturas del Nivel 2» o Library/aula0_shots_l2.request.
    /// Espera a que termine el horneado de luz.
    /// </summary>
    [InitializeOnLoad]
    static class Level02Shots
    {
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_shots_l2.request");
        static string OutFolder => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_l2");
        static double nextPoll;

        static readonly (string name, Vector3 pos, Vector3 target)[] Views =
        {
            ("01_spawn", new Vector3(3.5f, 1.65f, 1.5f), new Vector3(3.5f, 1.5f, 6.5f)),
            ("02_salon_inicio_pizarron", new Vector3(5.8f, 1.65f, 5.6f), new Vector3(5.2f, 1.2f, 0.2f)),
            ("03_pasillo_S_largo", new Vector3(-1.0f, 1.65f, 8.6f), new Vector3(32.0f, 1.5f, 8.6f)),
            ("04_pasillo_M_hacia_oeste", new Vector3(30.0f, 1.65f, 18.8f), new Vector3(-1.6f, 1.5f, 18.8f)),
            ("05_hilera_pupitres", new Vector3(11.0f, 1.65f, 8.2f), new Vector3(17.5f, 0.8f, 9.7f)),
            ("06_salon_normal_207", new Vector3(17.5f, 1.65f, 6.6f), new Vector3(17.5f, 1.2f, 0.5f)),
            ("07_salon_techo_340", new Vector3(31.5f, 1.65f, 6.6f), new Vector3(31.5f, 2.2f, 0.5f)),
            ("08_salon_gigante_207", new Vector3(17.5f, 1.65f, 21.0f), new Vector3(17.5f, 1.2f, 27.0f)),
            ("09_salon_pila_205", new Vector3(38.5f, 1.65f, 16.8f), new Vector3(38.5f, 0.8f, 12.0f)),
            ("10_salon_solitario_000", new Vector3(31.5f, 1.65f, 27.0f), new Vector3(31.5f, 1.2f, 22.0f)),
            ("11_conector_oeste_pila", new Vector3(-1.6f, 1.65f, 21.0f), new Vector3(-1.6f, 1.0f, 30.0f)),
            ("12_conector_este", new Vector3(43.6f, 1.65f, 20.0f), new Vector3(43.6f, 0.8f, 13.0f)),
            ("13_casillero_pasillo", new Vector3(8.0f, 1.65f, 8.6f), new Vector3(10.5f, 1.3f, 7.4f)),
            ("14_salon_ladrillo_ventana", new Vector3(17.5f, 1.65f, 3.5f), new Vector3(21.0f, 1.5f, 3.5f)),
            ("15_cruce_pasillos", new Vector3(-1.6f, 1.65f, 12.0f), new Vector3(8.0f, 1.5f, 8.6f)),
            ("16_pasillo_N_largo", new Vector3(-1.0f, 1.65f, 29.0f), new Vector3(32.0f, 1.5f, 29.0f)),
        };

        static Level02Shots() => EditorApplication.update += Poll;

        [MenuItem("Aula 0/Capturas del Nivel 2")]
        static void Menu() => File.WriteAllText(RequestFile, "go");

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile) || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (Lightmapping.isRunning) return; // se espera al horneado
            File.Delete(RequestFile);
            Run();
        }

        static void Run()
        {
            EditorSceneManager.OpenScene(Level02Builder.ScenePath);
            Directory.CreateDirectory(OutFolder);
            foreach (var old in Directory.GetFiles(OutFolder, "*.png")) File.Delete(old);

            var go = new GameObject("TempShotCamera");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 90f;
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
                cam.transform.rotation = Quaternion.LookRotation(v.target - v.pos);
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
