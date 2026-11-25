using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aula0.EditorTools
{
    /// <summary>
    /// «Aula 0 > Probar Nivel 7 (Estacionamiento)»: entra a Play directo en el estacionamiento, sin pasar por el menú ni la
    /// biblioteca. LevelManager ya da cámara, linterna y hoja de no adeudo en los niveles que no son la biblioteca.
    /// Respalda la partida guardada antes de entrar y la restaura al salir de Play (el nivel autoguarda), y al salir
    /// devuelve el botón Play a su comportamiento normal (arrancar desde el menú principal).
    /// </summary>
    [InitializeOnLoad]
    static class Level07QuickPlay
    {
        const string Key = "a0_l7_quickplay";
        static string SavePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");

        static Level07QuickPlay() => EditorApplication.playModeStateChanged += OnPlayMode;

        [MenuItem("Aula 0/Probar Nivel 7 (Estacionamiento)")]
        static void Play()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), Level07Builder.ScenePath)))
            {
                EditorUtility.DisplayDialog("Nivel 7", "No existe la escena del Nivel 7. Constrúyela con «Aula 0 > Construir Nivel 7 (Estacionamiento)».", "Aceptar");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Key + "_save", File.Exists(SavePath) ? File.ReadAllText(SavePath) : "<none>");
            SessionState.SetBool(Key, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Level07Builder.ScenePath);
            EditorApplication.isPlaying = true;
        }

        static void OnPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key, false)) return;
            SessionState.SetBool(Key, false);
            PlayStartSetup.Apply();
            try
            {
                string backup = SessionState.GetString(Key + "_save", "");
                if (backup == "<none>") { if (File.Exists(SavePath)) File.Delete(SavePath); }
                else if (!string.IsNullOrEmpty(backup)) File.WriteAllText(SavePath, backup);
                Debug.Log("[Aula0] Prueba del Nivel 7 terminada: se restauró tu partida guardada.");
            }
            catch (System.Exception e) { Debug.LogWarning("[Aula0] No se pudo restaurar la partida: " + e.Message); }
        }
    }
}
