using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Renderiza capturas del Nivel 1 desde puntos clave (con lightmaps, postprocesado y SSAO) a Logs/shots para revisar
    /// la composición sin entrar al juego. Menú "Aula 0 > Capturas del Nivel 1" o Library/aula0_shots.request.
    /// </summary>
    [InitializeOnLoad]
    static class ScreenshotTool
    {
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_shots.request");
        static string OutFolder => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots");
        static double nextPoll;

        static readonly (string name, Vector3 pos, Vector3 target)[] Views =
        {
            ("01_spawn", new Vector3(11.2f, 1.65f, 8.4f), new Vector3(20f, 1.4f, 9.5f)),
            ("02_recepcion", new Vector3(18.5f, 1.65f, 10.5f), new Vector3(24f, 1.2f, 6f)),
            ("03_pasillo_A", new Vector3(12.8f, 1.65f, 15.1f), new Vector3(3f, 1.5f, 15.1f)),
            ("04_pasillo_B_cerrado", new Vector3(10f, 1.65f, 13.4f), new Vector3(1.5f, 1.2f, 13.4f)),
            ("05_mesas_lectura", new Vector3(22.8f, 1.65f, 11.8f), new Vector3(23.1f, 1.5f, 19f)),
            ("06_entrada", new Vector3(23.5f, 1.65f, 2.5f), new Vector3(23.5f, 2.0f, 0f)),
            ("07_auditorio_vidrio", new Vector3(16.8f, 1.65f, 18.3f), new Vector3(10f, 1.2f, 18.5f)),
            ("08_sala_juntas", new Vector3(14.0f, 1.65f, 8.2f), new Vector3(10.7f, 1.0f, 3.2f)),
            ("09_torniquete_salida", new Vector3(28.8f, 1.65f, 7.5f), new Vector3(28.6f, 0.9f, 3.9f)),
            ("10_panoramica", new Vector3(1.5f, 3.3f, 1.0f), new Vector3(28f, 0f, 14f)),
            ("11_casilleros_techo", new Vector3(17.5f, 1.65f, 5.55f), new Vector3(15.35f, 1.8f, 5.55f)),
            ("12_mesas_izquierda", new Vector3(13.5f, 1.65f, 7.8f), new Vector3(3f, 1.0f, 9.5f)),
            ("13_letrero_QA", new Vector3(4.6f, 1.65f, 13.4f), new Vector3(2.2f, 1.95f, 13.7f)),
            ("14_fachada_exterior", new Vector3(23f, 1.8f, -6f), new Vector3(23f, 2.1f, -0.3f)),
            ("15_carrito_pasillo", new Vector3(4.5f, 1.65f, 13.4f), new Vector3(1.9f, 0.87f, 13.4f)),
            ("16_casillero_escondite", new Vector3(17.4f, 1.65f, 6.65f), new Vector3(15.4f, 1.2f, 6.65f)),
            ("17_butacas_pasillo", new Vector3(13.0f, 1.65f, 19.2f), new Vector3(4.0f, 0.8f, 19.2f)),
            ("34_butacas_cerca", new Vector3(9.4f, 1.4f, 19.2f), new Vector3(7.0f, 0.5f, 17.9f)),
            ("35_auditorio_escenario", new Vector3(11.0f, 1.65f, 19.2f), new Vector3(1.5f, 1.2f, 19.2f)),
            ("19_recepcion_anillo", new Vector3(23.6f, 3.2f, 10.2f), new Vector3(23.6f, 0.5f, 6.4f)),
            ("20_banos_hombres", new Vector3(33.2f, 1.65f, 5.4f), new Vector3(35.0f, 1.0f, 7.6f)),
            ("21_banos_mujeres", new Vector3(33.2f, 1.65f, 3.6f), new Vector3(35.0f, 1.0f, 1.8f)),
            ("22_sillones", new Vector3(23.6f, 1.65f, 15.0f), new Vector3(23.6f, 0.8f, 10.8f)),
            ("23_sala_computo", new Vector3(31.4f, 1.65f, 16.4f), new Vector3(34.5f, 1.0f, 19.5f)),
            ("24_auditorio_interior", new Vector3(13.2f, 1.65f, 21.4f), new Vector3(2.0f, 1.0f, 18.5f)),
            ("25_mesas_cerca", new Vector3(9.5f, 1.65f, 8.7f), new Vector3(9.5f, 0.8f, 10.2f)),
            ("26_planta", new Vector3(19.8f, 1.1f, 8.2f), new Vector3(19.8f, 0.5f, 9.5f)),
            ("31_puerta_auditorio_sur", new Vector3(13.8f, 1.65f, 13.9f), new Vector3(13.55f, 1.3f, 16.4f)),
            ("32_puerta_computo_cerca", new Vector3(28.6f, 1.65f, 16.8f), new Vector3(30.9f, 1.3f, 16.75f)),
            ("33_ventana_fondo", new Vector3(23.1f, 1.65f, 12.0f), new Vector3(23.1f, 2.8f, 22.0f)),
            ("27_puerta_computo", new Vector3(27.5f, 1.65f, 20.8f), new Vector3(30.9f, 1.2f, 21.0f)),
            ("28_computo_interior", new Vector3(31.4f, 1.65f, 21.4f), new Vector3(34.5f, 1.0f, 18.2f)),
            ("29_papel_suelo", new Vector3(11.0f, 0.9f, 12.6f), new Vector3(11.0f, 0.0f, 11.6f)),
            ("30_puerta_auditorio", new Vector3(18.0f, 1.65f, 20.0f), new Vector3(14.8f, 1.2f, 20.0f)),
            ("18_torniquete_cerca", new Vector3(28.7f, 1.5f, 5.6f), new Vector3(28.5f, 0.9f, 3.8f)),
        };

        static ScreenshotTool() => EditorApplication.update += Poll;

        [MenuItem("Aula 0/Capturas del Nivel 1")]
        static void Menu() => File.WriteAllText(RequestFile, "go");

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile) || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            File.Delete(RequestFile);
            Run();
        }

        static void Run()
        {
            EditorSceneManager.OpenScene(Level01Builder.ScenePath);
            Directory.CreateDirectory(OutFolder);

            var go = new GameObject("TempShotCamera");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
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
            File.WriteAllText(Path.Combine(OutFolder, "done.txt"), Views.Length + " capturas");
        }
    }
}
