using System.IO;
using UnityEditor;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Permite lanzar la construcción sin tocar el editor: si existe Library/aula0_build.request, la ejecuta una vez
    /// y borra el archivo (se comprueba cada segundo). El menú "Aula 0 > Construir Nivel 1 (todo)" hace lo mismo a mano.
    /// </summary>
    [InitializeOnLoad]
    static class AutoBuild
    {
        static double nextPoll;

        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_build.request");

        static AutoBuild() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;

            if (!File.Exists(RequestFile)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;

            File.Delete(RequestFile);
            Level01Builder.BuildAll();
        }
    }
}
