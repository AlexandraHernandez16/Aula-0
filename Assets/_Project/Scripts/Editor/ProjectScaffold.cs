using UnityEditor;

namespace Aula0.EditorTools
{
    /// <summary>Crea la estructura de carpetas de Assets/_Project descrita en el prompt (no toca nada existente).</summary>
    public static class ProjectScaffold
    {
        static readonly string[] Folders =
        {
            "Art/References/Level_01_Library",
            "Art/Materials/Environment", "Art/Materials/Props", "Art/Materials/Characters",
            "Art/Textures/Environment", "Art/Textures/Decals", "Art/Textures/Signage",
            "Art/Models/Blockout", "Art/Models/Environment", "Art/Models/Props",
            "Art/Animations",
            "Audio/Ambient", "Audio/SFX", "Audio/Footsteps",
            "Prefabs/Player", "Prefabs/Environment/LibraryKit", "Prefabs/Interactables", "Prefabs/Enemies",
            "Scenes/MainMenu", "Scenes/Levels/Level_01_Library", "Scenes/UI",
            "Scripts/Core", "Scripts/Player", "Scripts/Interaction", "Scripts/Inventory", "Scripts/Missions",
            "Scripts/AI", "Scripts/Audio", "Scripts/UI", "Scripts/Levels", "Scripts/Editor",
            "ScriptableObjects/Missions", "ScriptableObjects/Items", "ScriptableObjects/Enemies", "ScriptableObjects/Notes",
            "Settings/Rendering", "Settings/PostProcessing",
            "Resources"
        };

        public static void Run()
        {
            foreach (var f in Folders) EdUtil.EnsureFolder(EdUtil.Root + "/" + f);
            AssetDatabase.Refresh();
        }
    }
}
