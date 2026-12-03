using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Aula0.Audio;
using Aula0.Levels;

namespace Aula0.EditorTools
{
    /// <summary>
    /// «Aula 0 > Configurar música» (o Library/aula0_music.request): deja lista la música del juego.
    ///  - Ajusta la importación de las canciones de <c>Audio/Music</c> (streaming, Vorbis) para no cargarlas enteras en memoria.
    ///  - Crea <c>Audio/Music/MusicLibrary.asset</c> y le asigna menú, biblioteca, persecución y la pista de cada nivel.
    ///    Solo llena campos vacíos: si alguien cambia una pista a mano en el inspector, se conserva.
    ///  - Enlaza la biblioteca en <c>Resources/LevelCatalog.asset</c> (campo <c>music</c>) si está vacío.
    /// Se ejecuta sola una vez por sesión del editor si el catálogo aún no tiene música. Es idempotente y no toca escenas,
    /// prefabs ni otros assets. Informe en Logs/aula0_music_report.txt.
    /// </summary>
    [InitializeOnLoad]
    static class MusicSetup
    {
        public const string Folder = EdUtil.Root + "/Audio/Music";
        const string LibraryPath = Folder + "/MusicLibrary.asset";
        const string CatalogPath = EdUtil.Root + "/Resources/LevelCatalog.asset";
        const string AutoKey = "a0_music_auto_checked";

        const string MenuFile = "menu";
        const string HubFile = "biblioteca";
        const string ChaseFile = "chased_by_monster";

        /// <summary>
        /// Reparto de las demás canciones entre los niveles 2-8: se alternan para que dos niveles seguidos nunca suenen
        /// igual (entre uno y otro siempre se pasa por la biblioteca, que tiene la suya).
        /// </summary>
        static readonly (int level, string file)[] LevelTracks =
        {
            (2, "random1"), // Docencia 1
            (3, "random2"), // Docencia 4
            (4, "random4"), // Cafetería
            (5, "random1"), // CECADEC
            (6, "random2"), // Rectoría (checkpoint)
            (7, "random4"), // Estacionamiento infinito
            (8, "random1"), // CDS (final)
        };

        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_music.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_music_report.txt");

        static double nextPoll;

        static MusicSetup() => EditorApplication.update += Poll;

        [MenuItem("Aula 0/Configurar música")]
        static void Menu() => File.WriteAllText(RequestFile, "go");

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            if (File.Exists(RequestFile)) { File.Delete(RequestFile); Run(); return; }

            // Primera vez en esta sesión: si el catálogo aún no tiene música y las canciones están importadas, configúrala.
            if (SessionState.GetBool(AutoKey, false)) return;
            SessionState.SetBool(AutoKey, true);
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog != null && catalog.music == null && Clip(MenuFile) != null) Run();
        }

        static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{file}.mp3");

        /// <summary>Ajustes de importación de una canción. Devuelve true si hubo que cambiarlos.</summary>
        public static bool ApplyImportSettings(AudioImporter imp)
        {
            var s = imp.defaultSampleSettings;
            bool changed = s.loadType != AudioClipLoadType.Streaming
                || s.compressionFormat != AudioCompressionFormat.Vorbis
                || !Mathf.Approximately(s.quality, 0.6f)
                || imp.forceToMono;
            if (!changed) return false;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            imp.defaultSampleSettings = s;
            imp.forceToMono = false;
            return true;
        }

        static void Run()
        {
            var report = new List<string> { "== Aula 0: configurar música ==" };
            bool ok = true;

            // 1) Importación de todas las canciones de la carpeta.
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                report.Add($"FALLA: no existe {Folder}. Copia ahí las canciones (.mp3).");
                Write(report);
                return;
            }
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is AudioImporter imp && ApplyImportSettings(imp))
                {
                    imp.SaveAndReimport();
                    report.Add($"Importación ajustada (streaming, Vorbis 60 %): {path}");
                }
            }

            // 2) Biblioteca de música: solo se llenan los campos vacíos.
            var lib = EdUtil.LoadOrCreate<MusicLibrary>(LibraryPath);
            if (lib.menu == null) lib.menu = Clip(MenuFile);
            if (lib.hub == null) lib.hub = Clip(HubFile);
            if (lib.chase == null) lib.chase = Clip(ChaseFile);

            var tracks = new List<MusicLibrary.LevelTrack>(lib.levels ?? new MusicLibrary.LevelTrack[0]);
            foreach (var (level, file) in LevelTracks)
            {
                int idx = tracks.FindIndex(t => t.levelIndex == level);
                if (idx < 0) tracks.Add(new MusicLibrary.LevelTrack { levelIndex = level, clip = Clip(file) });
                else if (tracks[idx].clip == null) tracks[idx] = new MusicLibrary.LevelTrack { levelIndex = level, clip = Clip(file) };
            }
            tracks.Sort((a, b) => a.levelIndex.CompareTo(b.levelIndex));
            lib.levels = tracks.ToArray();
            EditorUtility.SetDirty(lib);

            // 3) Enlace en el catálogo (lo lee MusicDirector en tiempo de ejecución).
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null) { report.Add($"FALLA: no existe {CatalogPath}."); ok = false; }
            else
            {
                if (catalog.music == null) { catalog.music = lib; EditorUtility.SetDirty(catalog); report.Add("Catálogo: biblioteca de música enlazada."); }
                else if (catalog.music != lib) report.Add($"Aviso: el catálogo ya usa otra biblioteca de música ({AssetDatabase.GetAssetPath(catalog.music)}); no se cambia.");
            }
            AssetDatabase.SaveAssets();

            // 4) Resumen.
            report.Add("");
            ok &= Line(report, "Menú", lib.menu, lib.menuVolume);
            ok &= Line(report, "Biblioteca (hub)", lib.hub, lib.hubVolume);
            ok &= Line(report, "Persecución", lib.chase, lib.chaseVolume);
            for (int level = 2; level <= 8; level++)
            {
                string name = catalog != null && catalog.Get(level) != null ? catalog.Get(level).displayName : "";
                ok &= Line(report, $"Nivel {level} {name}".TrimEnd(), lib.ClipFor(level), lib.levelVolume);
            }
            report.Add("");
            report.Add(ok ? "Resultado: música configurada." : "Resultado: hay pistas sin asignar (ver FALLA arriba).");
            report.Add("== Fin ==");
            Write(report);
        }

        static bool Line(List<string> report, string label, AudioClip clip, float volume)
        {
            if (clip == null) { report.Add($"FALLA: {label}: sin pista."); return false; }
            report.Add($"{label}: {clip.name} ({(int)(clip.length / 60f)}:{(int)(clip.length % 60f):00}, volumen {volume:0.00})");
            return true;
        }

        static void Write(List<string> report)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
            File.WriteAllText(ReportFile, string.Join("\n", report) + "\n");
            Debug.Log("[Música]\n" + string.Join("\n", report));
        }
    }

    /// <summary>Las canciones de <c>Audio/Music</c> se importan en streaming desde la primera vez.</summary>
    class MusicImportSettings : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(MusicSetup.Folder + "/")) return;
            MusicSetup.ApplyImportSettings((AudioImporter)assetImporter);
        }
    }
}
