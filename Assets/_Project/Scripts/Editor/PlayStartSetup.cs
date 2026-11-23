using UnityEditor;
using UnityEditor.SceneManagement;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Al pulsar Play en Unity arranca el menú principal, sin importar qué escena esté abierta
    /// (Edit > Project Settings > Editor > "Play Mode Start Scene" equivalente, aplicado por código).
    /// Se puede desactivar por persona con «Aula 0 > Play desde el menú principal»: entonces Play arranca en la escena abierta.
    /// La preferencia vive en EditorPrefs (no se versiona) y está activada por defecto.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayStartSetup
    {
        const string MenuPath = "Aula 0/Play desde el menú principal";
        const string PrefKey = "Aula0.PlayDesdeMenu";

        static PlayStartSetup() => EditorApplication.delayCall += Apply;

        static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        public static void Apply()
        {
            if (!Enabled) { EditorSceneManager.playModeStartScene = null; return; }
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(Level01Builder.MenuScenePath);
            if (menu != null) EditorSceneManager.playModeStartScene = menu;
        }

        [MenuItem(MenuPath)]
        static void Toggle()
        {
            Enabled = !Enabled;
            Apply();
        }

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        /// <summary>Para pruebas que necesitan arrancar directamente en el nivel.</summary>
        public static void Clear() => EditorSceneManager.playModeStartScene = null;
    }
}
