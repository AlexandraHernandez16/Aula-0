using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Renderiza capturas del Nivel 3 desde puntos clave (con lightmaps y postprocesado) a Logs/shots_l3 para revisar las dos
    /// plantas, la escalera, el auditorio y el laboratorio de la misión sin entrar al juego.
    /// Menú «Aula 0 > Capturas del Nivel 3» o Library/aula0_shots_l3.request. Espera a que termine el horneado de luz.
    /// </summary>
    [InitializeOnLoad]
    static class Level03Shots
    {
        const float Up = 3.8f; // y de la planta alta

        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_shots_l3.request");
        static string OutFolder => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_l3");
        static double nextPoll;

        static readonly (string name, Vector3 pos, Vector3 target)[] Views =
        {
            ("01_spawn_vestibulo_hacia_la_escalera", new Vector3(31.5f, 1.65f, 2.0f), new Vector3(31.5f, 1.8f, 15.0f)),
            ("02_puerta_de_entrada", new Vector3(31.5f, 1.65f, 6.0f), new Vector3(31.5f, 1.6f, -2.0f)),
            ("03_pasillo_baja_hacia_oeste", new Vector3(30.0f, 1.65f, 8.6f), new Vector3(1.0f, 1.5f, 8.6f)),
            ("04_salida_oeste", new Vector3(8.0f, 1.65f, 8.6f), new Vector3(0.1f, 1.8f, 8.6f)),
            ("05_auditorio_desde_la_puerta", new Vector3(14.0f, 1.65f, 10.8f), new Vector3(14.0f, 1.5f, 17.0f)),
            ("06_breaker", new Vector3(18.6f, 1.65f, 14.2f), new Vector3(20.9f, 1.25f, 15.4f)),
            ("07_lab_CC1_bancas", new Vector3(3.5f, 1.65f, 6.6f), new Vector3(3.5f, 1.0f, 0.5f)),
            ("08_sala_de_internet", new Vector3(35.6f, 1.65f, 3.5f), new Vector3(41.5f, 1.0f, 5.0f)),
            ("09_descanso_y_escalera", new Vector3(31.5f, 1.65f, 9.0f), new Vector3(31.5f, 2.2f, 14.5f)),
            ("10_escalera_tramo_1", new Vector3(34.4f, 1.65f, 14.35f), new Vector3(29.0f, 2.6f, 14.35f)),
            ("11_descanso_y_tramo_2", new Vector3(28.85f, 3.55f, 15.3f), new Vector3(33.4f, 4.6f, 16.25f)),
            ("12_pasillo_alto_hacia_oeste", new Vector3(34.0f, Up + 1.65f, 8.6f), new Vector3(1.0f, Up + 1.5f, 8.6f)),
            ("13_descanso_alto", new Vector3(31.5f, Up + 1.65f, 8.0f), new Vector3(34.2f, Up + 1.4f, 16.0f)),
            ("14_cc6_mision_islas", new Vector3(10.5f, Up + 1.65f, 6.6f), new Vector3(7.0f, Up + 0.9f, 1.0f)),
            ("15_sala_de_maestros", new Vector3(6.6f, Up + 1.65f, 8.6f), new Vector3(0.5f, Up + 1.2f, 8.6f)),
            ("16_cc8_mision_islas", new Vector3(21.0f, Up + 1.65f, 10.6f), new Vector3(21.0f, Up + 0.9f, 16.8f)),
            ("17_aula_413", new Vector3(24.5f, Up + 1.65f, 6.6f), new Vector3(24.5f, Up + 1.2f, 0.5f)),
            ("18_oficinas_y_bano_docentes", new Vector3(30.0f, Up + 1.65f, 8.6f), new Vector3(41.5f, Up + 1.4f, 8.6f)),
            ("19_pasillo_este_banos_e_internet", new Vector3(30.5f, 1.65f, 8.6f), new Vector3(42.0f, 1.4f, 8.9f)),
            ("20_cancel_soporte_tecnico", new Vector3(39.0f, 1.65f, 7.6f), new Vector3(40.5f, 1.3f, 12.5f)),
            ("21_ventanal_bosque_desde_descanso", new Vector3(31.5f, 1.65f, 11.0f), new Vector3(31.0f, 3.4f, 20.0f)),
            ("22_ventanal_bosque_desde_arriba", new Vector3(31.0f, Up + 1.65f, 11.5f), new Vector3(31.0f, Up + 0.2f, 25.0f)),
            ("23_banos_izquierda_y_derecha_al_pie", new Vector3(31.5f, 1.65f, 8.0f), new Vector3(31.5f, 1.5f, 14.0f)),
            ("25_mesa_fuera_de_soporte", new Vector3(36.2f, 1.65f, 7.6f), new Vector3(40.0f, 1.0f, 10.4f)),
            ("26_internet_ventanal_bosque", new Vector3(38.5f, 1.65f, 6.4f), new Vector3(38.5f, 1.6f, -6.0f)),
            ("24_cancel_entrada_zona_este", new Vector3(31.0f, 1.65f, 8.0f), new Vector3(36.0f, 1.4f, 8.8f)),
        };

        static Level03Shots() => EditorApplication.update += Poll;

        [MenuItem("Aula 0/Capturas del Nivel 3")]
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
            EditorSceneManager.OpenScene(Level03Builder.ScenePath);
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
