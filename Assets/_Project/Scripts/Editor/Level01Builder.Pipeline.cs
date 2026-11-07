using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aula0.UI;
using UnityEngine.Rendering;

namespace Aula0.EditorTools
{
    public static partial class Level01Builder
    {
        public const string MenuScenePath = EdUtil.Root + "/Scenes/MainMenu/MainMenu.unity";
        static readonly List<string> Report = new List<string>();

        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_build_report.txt");

        [MenuItem("Aula 0/Construir Nivel 1 (todo)")]
        public static void BuildAll()
        {
            Report.Clear();
            RenderSetup.Log.Clear();
            try
            {
                Report.Add("== Aula 0: construcción del Nivel 1 ==");
                ProjectScaffold.Run();
                TextureFactory.GenerateAll(false);
                MaterialFactory.CreateAll();
                Lib = AudioClipGenerator.Run(false);
                Data = DataAssetBuilder.Run();
                K = KitBuilder.Run(Data);
                Profile = RenderSetup.CreateVolumeProfile();
                VhsProfile = RenderSetup.CreateVhsProfile();
                RenderSetup.ConfigureRenderer();
                Report.AddRange(RenderSetup.Log);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                BuildLevelScene();
                BuildMainMenuScene();
                ConfigureBuildSettings();
                PlayStartSetup.Apply();
                ValidateScene();

                EditorSceneManager.OpenScene(ScenePath);
                StartBake();
            }
            catch (Exception e)
            {
                Report.Add("ERROR FATAL: " + e);
                Finish();
            }
        }

        /// <summary>
        /// Menú principal: pasillo de estanterías en penumbra con fluorescentes que parpadean y una silueta al fondo,
        /// con la cámara avanzando muy despacio. La interfaz la construye MainMenuController.
        /// </summary>
        static void BuildMainMenuScene()
        {
            EdUtil.EnsureFolder(EdUtil.Root + "/Scenes/MainMenu");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rng = new System.Random(77);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.04f, 0.035f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.075f;
            RenderSettings.fogColor = new Color(0.03f, 0.045f, 0.04f);

            var root = new GameObject("Corridor").transform;
            Box(root, "Floor", new Vector3(4.4f, 0.2f, 30f), "M_FloorMarble", new Vector3(0f, -0.2f, 13f), 0f, true);
            Box(root, "WallL", new Vector3(0.2f, 3.5f, 28f), "M_WallWhite", new Vector3(-2.2f, 0f, 12f), 0f, false);
            Box(root, "WallR", new Vector3(0.2f, 3.5f, 28f), "M_WallWhite", new Vector3(2.2f, 0f, 12f), 0f, false);
            Box(root, "WallEnd", new Vector3(4.6f, 3.5f, 0.2f), "M_WallWhite", new Vector3(0f, 0f, 26f), 0f, false);

            for (float z = 2f; z <= 26f; z += 4f) Inst(K.ceiling44Dead, root, 0f, 0f, z);

            var booksA = MaterialFactory.Get("M_BooksA");
            var booksB = MaterialFactory.Get("M_BooksB");
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 22; i++)
                {
                    var shelf = Inst(K.shelf, root, side * 1.0f, 0f, 1.5f + 0.45f + 0.9f * i, -90f);
                    var mat = rng.Next(2) == 0 ? booksA : booksB;
                    foreach (var r in shelf.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Books") r.sharedMaterial = mat;
                }

            foreach (float z in new[] { 5f, 11f, 17f, 22f }) Inst(K.fixtureFlicker, root, 0f, 0f, z);

            // Silueta del profesor al fondo del pasillo, solo visible cuando parpadean las luces.
            var teacher = Inst(K.teacher, root, 0f, 0f, 21f, 180f);
            UnityEngine.Object.DestroyImmediate(teacher.GetComponent<Aula0.AI.TeacherAI>());
            UnityEngine.Object.DestroyImmediate(teacher.GetComponent<UnityEngine.AI.NavMeshAgent>());

            var camGo = new GameObject("MenuCamera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            var urp = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            camGo.AddComponent<Aula0.Levels.MenuCameraDrift>();

            var vol = new GameObject("GlobalVolume_PostFx");
            var v = vol.AddComponent<UnityEngine.Rendering.Volume>();
            v.isGlobal = true; v.priority = 1f; v.sharedProfile = Profile;
            SetField(vol.AddComponent<Aula0.Levels.PostFxController>(), "volume", v);

            // Ambiente diegético (sin música): zumbido de fluorescentes y tono de sala.
            var hum = new GameObject("FluorescentHum").AddComponent<Aula0.Audio.AmbientEmitter>();
            hum.Configure(Lib.fluorescentHum, 0.3f, 1f, 40f, 0f);
            var tone = new GameObject("RoomTone").AddComponent<Aula0.Audio.AmbientEmitter>();
            tone.Configure(Lib.roomTone, 0.3f, 1f, 40f, 0f);

            new GameObject("MainMenu").AddComponent<MainMenuController>();
            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != MenuScenePath && s.path != ScenePath) scenes.Add(new EditorBuildSettingsScene(s.path, s.enabled)); // las demás escenas (Nivel 2...) conservan su estado
            EditorBuildSettings.scenes = scenes.ToArray();
            Report.Add("Build Settings: MainMenu (0), Level_01_Library (1). Las demás escenas conservan su estado.");
        }

        // ---------- Validación automática de la escena ----------
        static void ValidateScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            int missingScripts = 0, nullRefs = 0, roots = 0, musicSources = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                roots++;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    foreach (var mb in t.GetComponents<MonoBehaviour>())
                    {
                        if (mb == null) continue;
                        if (mb.GetType().Namespace == null || !mb.GetType().Namespace.StartsWith("Aula0")) continue;
                        var so = new SerializedObject(mb);
                        var it = so.GetIterator();
                        while (it.NextVisible(true))
                            if (it.propertyType == SerializedPropertyType.ObjectReference && it.name != "m_Script" && it.objectReferenceValue == null)
                            {
                                nullRefs++;
                                Report.Add($"  AVISO referencia vacía: {GetPath(t)} / {mb.GetType().Name}.{it.name}");
                            }
                    }
                    var src = t.GetComponent<AudioSource>();
                    if (src != null && src.clip != null && src.clip.name.ToLowerInvariant().Contains("music")) musicSources++;
                }
            }
            Report.Add($"Validación: {roots} raíces, {missingScripts} scripts faltantes, {nullRefs} referencias vacías, {musicSources} fuentes de música.");
            AuditFloating();

            var cc = AssetDatabase.LoadAssetAtPath<GameObject>(EdUtil.Root + "/Prefabs/Player/Player.prefab").GetComponent<CharacterController>();
            Report.Add($"Escala jugador: CharacterController alto {cc.height} m, radio {cc.radius} m; cámara a 1.65 m. Techo 3.5 m; estantería 2.1x0.9x0.6 m; puerta 0.9x2.1 m; mesa 0.75 m; silla 0.45 m; mostrador 1.05 m.");
        }

        /// <summary>
        /// Busca objetos sueltos que no tocan el suelo ni otra superficie. Los montados en pared o techo
        /// (rótulos, relojes, lavabos, ventiladores...) se omiten por nombre.
        /// </summary>
        static void AuditFloating()
        {
            Physics.SyncTransforms();
            string[] mounted = { "Sign", "Plate", "Clock", "Ghost", "Urinal", "Sink", "Mirror", "Screen", "Cubicle_Door", "Fan", "Beam", "Fixture", "Spot", "Poste", "ImpossibleBook" };
            var suspicious = new List<string>();
            int checkedCount = 0;
            foreach (var groupName in new[] { "Furniture", "Props_Narrative", "Interactables" })
            {
                var group = GameObject.Find(groupName);
                if (group == null) continue;
                foreach (Transform child in group.transform)
                {
                    var rs = child.GetComponentsInChildren<MeshRenderer>();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    checkedCount++;
                    if (b.min.y <= 0.04f) continue;

                    bool skip = false;
                    foreach (var m in mounted) if (child.name.Contains(m)) { skip = true; break; }
                    if (skip) continue;

                    bool touching = false;
                    foreach (var c in Physics.OverlapSphere(new Vector3(b.center.x, b.min.y - 0.012f, b.center.z), 0.025f, ~0, QueryTriggerInteraction.Ignore))
                        if (!c.transform.IsChildOf(child)) { touching = true; break; }
                    if (touching) continue;

                    var hits = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.01f, b.center.z), Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore);
                    float support = float.MaxValue;
                    foreach (var h in hits)
                        if (!h.collider.transform.IsChildOf(child) && h.distance < support) support = h.distance;
                    if (support > 0.06f) suspicious.Add($"{child.name} (base a {b.min.y:0.00} m, apoyo a {(support == float.MaxValue ? "ninguno" : support.ToString("0.00") + " m")})");
                }
            }
            Report.Add($"Auditoría de objetos flotantes: {checkedCount} revisados, {suspicious.Count} sospechosos.");
            foreach (var n in suspicious) Report.Add("  FLOTANTE? " + n);
        }

        static string GetPath(Transform t)
        {
            var sb = new StringBuilder(t.name);
            while (t.parent != null) { t = t.parent; sb.Insert(0, t.name + "/"); }
            return sb.ToString();
        }

        // ---------- Iluminación: bake de lightmaps + reflection probes, y oclusión ----------
        static void StartBake()
        {
            try
            {
                string path = SceneFolder + "/Level_01_LightingSettings.lighting";
                AssetDatabase.DeleteAsset(path);
                var ls = new LightingSettings
                {
                    lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                    bakedGI = true,
                    realtimeGI = false,
                    autoGenerate = false,
                    mixedBakeMode = MixedLightingMode.IndirectOnly,
                    lightmapResolution = 14f,
                    lightmapMaxSize = 1024,
                    lightmapPadding = 2,
                    directSampleCount = 32,
                    indirectSampleCount = 96,
                    environmentSampleCount = 64,
                    indirectScale = 1.6f,
                    maxBounces = 3,
                    compressLightmaps = true,
                    ao = false,
                    directionalityMode = LightmapsMode.NonDirectional
                };
                AssetDatabase.CreateAsset(ls, path);
                Lightmapping.lightingSettings = ls;
                EditorSceneManager.SaveOpenScenes();

                Report.Add("Iluminación: horneado iniciado (CPU progresivo, 14 texels/m, luz mixta con lightmaps para lo estático).");
                Lightmapping.bakeCompleted += OnBakeCompleted;
                if (!Lightmapping.BakeAsync())
                {
                    Lightmapping.bakeCompleted -= OnBakeCompleted;
                    Report.Add("ERROR: Lightmapping.BakeAsync() no pudo iniciar el horneado.");
                    Finish();
                }
            }
            catch (Exception e)
            {
                Report.Add("ERROR en la configuración del horneado: " + e);
                Finish();
            }
        }

        /// <summary>Retoma el final del proceso (guardar y oclusión) si el editor recargó scripts durante el horneado.</summary>
        public static void ResumeAfterBake()
        {
            Report.Clear();
            Report.Add("== Aula 0: finalización tras el horneado ==");
            try
            {
                Report.Add($"Escena abierta: {SceneManager.GetActiveScene().path}. Lightmaps: {LightmapSettings.lightmaps.Length}.");
                EditorSceneManager.SaveOpenScenes();
                StaticOcclusionCulling.GenerateInBackground();
                Report.Add("Occlusion culling: generación iniciada.");
                EditorApplication.update += WaitForOcclusion;
            }
            catch (Exception e) { Report.Add("ERROR: " + e); Finish(); }
        }

        static void OnBakeCompleted()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            try
            {
                Report.Add($"Iluminación: horneado completado. Lightmaps: {LightmapSettings.lightmaps.Length}.");
                EditorSceneManager.SaveOpenScenes();
                StaticOcclusionCulling.GenerateInBackground();
                Report.Add("Occlusion culling: generación iniciada.");
                EditorApplication.update += WaitForOcclusion;
            }
            catch (Exception e)
            {
                Report.Add("ERROR tras el horneado: " + e);
                Finish();
            }
        }

        static void WaitForOcclusion()
        {
            if (StaticOcclusionCulling.isRunning) return;
            EditorApplication.update -= WaitForOcclusion;
            try
            {
                EditorSceneManager.SaveOpenScenes();
                Report.Add("Occlusion culling: completado.");
            }
            catch (Exception e) { Report.Add("ERROR guardando tras la oclusión: " + e); }
            Finish();
        }

        static void Finish()
        {
            Report.Add("== Fin ==");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                File.WriteAllLines(ReportFile, Report);
            }
            catch (Exception e) { Debug.LogError("No se pudo escribir el informe: " + e.Message); }
            foreach (var line in Report) Debug.Log("[Aula0] " + line);
            AssetDatabase.SaveAssets();
        }
    }
}
