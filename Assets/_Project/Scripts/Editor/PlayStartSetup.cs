using UnityEditor;
using UnityEditor.SceneManagement;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Al pulsar Play en Unity siempre arranca el menú principal, sin importar qué escena esté abierta
    /// (Edit > Project Settings > Editor > "Play Mode Start Scene" equivalente, aplicado por código).
    /// </summary>
    [InitializeOnLoad]
    public static class PlayStartSetup
    {
        static PlayStartSetup() => EditorApplication.delayCall += Apply;

        public static void Apply()
        {
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(Level01Builder.MenuScenePath);
            if (menu != null) EditorSceneManager.playModeStartScene = menu;
        }

        /// <summary>Para pruebas que necesitan arrancar directamente en el nivel.</summary>
        public static void Clear() => EditorSceneManager.playModeStartScene = null;
    }
}
