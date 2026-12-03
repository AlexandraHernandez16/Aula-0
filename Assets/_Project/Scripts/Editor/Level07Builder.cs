using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Interaction;
using Aula0.Inventory;
using Aula0.Levels;
using Aula0.Missions;
using Aula0.Player;
using Aula0.UI;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Construye el Nivel 7, «Estacionamiento infinito» (menú «Aula 0 > Construir Nivel 7 (Estacionamiento)»).
    ///
    /// Igual que <see cref="Level02Builder"/>: NO regenera el proyecto base. Carga el jugador, el audio y los kits existentes
    /// por AssetDatabase y solo escribe lo propio del Nivel 7, con prefijo L07_ y carpetas propias: mallas, texturas,
    /// materiales, audio, prefabs (autos, palmeras, luminarias, firmas, guardias y las piezas del estacionamiento), el
    /// <see cref="ParkingKit"/>, la escena, misión, firmas, notas, enemigo y su perfil de post-proceso. Del catálogo solo
    /// toca el <c>Level_07</c> que ya existe.
    ///
    /// El estacionamiento es infinito y distinto en cada visita: la escena solo trae sistemas, jugador, guardias y el
    /// horizonte; <see cref="ParkingWorld"/> genera alrededor del jugador bloques de 34 m (hileras, zonas anómalas, alamedas
    /// y piezas especiales como la plaza de la fuente de la UTEZ) y recicla los que quedan lejos. Las firmas aparecen de una
    /// en una (<see cref="ProgressiveSignatureSpawner"/>) y, con la última, la salida aparece lejos y los faros guían hasta
    /// ella (<see cref="HeadlightGuide"/>). La luz es en tiempo real (no hay nada que hornear salvo el ambiente del cielo).
    /// </summary>
    public static partial class Level07Builder
    {
        public const string SceneFolder = EdUtil.Root + "/Scenes/Levels/Level_07_Estacionamiento";
        public const string ScenePath = SceneFolder + "/Level_07_Estacionamiento.unity";
        public const string SceneName = "Level_07_Estacionamiento";

        const string PrefabFolder = EdUtil.Root + "/Prefabs/Level07";
        const string ModelFolder = EdUtil.Root + "/Art/Models/Level07";
        const string TexFolder = EdUtil.Root + "/Art/Textures/Level07";
        const string MatFolder = EdUtil.Root + "/Art/Materials/Level07";
        const string AudioFolder = EdUtil.Root + "/Audio/Level07";
        const string DataFolder = EdUtil.Root + "/ScriptableObjects";
        const string PostFolder = EdUtil.Root + "/Settings/PostProcessing";
        const string LibraryKitFolder = EdUtil.Root + "/Prefabs/Environment/LibraryKit";
        const string ClassroomKitFolder = EdUtil.Root + "/Prefabs/Environment/ClassroomKit";
        const string InteractFolder = EdUtil.Root + "/Prefabs/Interactables";

        /// <summary>Sobre el andador techado de la pieza de inicio (su losa está 12 cm sobre el asfalto).</summary>
        public static readonly Vector3 PlayerSpawn = new Vector3(0f, 0.13f, -12.5f);

        /// <summary>Hay una construcción en curso (incluye el horneado asíncrono).</summary>
        public static bool IsRunning { get; private set; }
        public static bool LastBuildOk { get; private set; }

        static readonly List<string> Report = new List<string>();
        static int errorCount;
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_build_l7_report.txt");

        static LevelDefinition level7;
        static MissionDefinition mission7;
        static EnemyDefinition enemy7;
        static readonly ItemDefinition[] firmaItems = new ItemDefinition[4];
        static NoteDefinition noteTicket, noteLog;
        static VolumeProfile postProfile, vhsProfile;
        static AudioLibrary lib;
        static GameObject playerPrefab, notePrefab, doorFramePrefab, signPlatePrefab, deskPrefab, whiteboardPrefab, lockerPrefab, chairPrefab, cartPrefab, shelfPrefab;

        static void Err(string msg) { errorCount++; Report.Add("ERROR: " + msg); }

        // =====================================================================================================
        // Punto de entrada
        // =====================================================================================================
        [MenuItem("Aula 0/Construir Nivel 7 (Estacionamiento)")]
        public static void Build() => Build(true);

        /// <summary>Construye el nivel. bake=false omite el horneado de luz (más rápido, para iterar).</summary>
        public static void Build(bool bake)
        {
            if (IsRunning) { Debug.LogWarning("[Aula0 N7] Ya hay una construcción en curso."); return; }
            if (Lightmapping.isRunning) Lightmapping.Cancel();
            IsRunning = true;
            LastBuildOk = false;
            errorCount = 0;
            Report.Clear();
            Mats.Clear(); Texs.Clear(); Clips.Clear(); Cars.Clear(); BoxCache.Clear();
            try
            {
                Report.Add("== Aula 0: construcción del Nivel 7 (Estacionamiento infinito, generado por bloques) ==");
                Report.Add("Fecha: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                {
                    var open = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                    if (open.isDirty && open.path != ScenePath)
                    {
                        Report.Add($"ABORTADO: la escena abierta '{open.name}' tiene cambios sin guardar. Guárdala o descártala y vuelve a construir.");
                        errorCount++;
                        Finish();
                        return;
                    }
                }
                if (!LoadShared()) { Finish(); return; }

                BuildTextures();
                BuildMaterials();
                BuildAudio();
                BuildData();
                BuildPostProfile();
                BuildPrefabs();
                BuildKit();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                BuildScene();
                ValidateWorld();
                EditorSceneManager.SaveOpenScenes();
                ConfigureBuildSettings();
                if (bake) StartBake();
                else
                {
                    Report.Add("Iluminación: horneado OMITIDO (construcción rápida).");
                    Finish();
                }
            }
            catch (Exception e)
            {
                Err("FATAL: " + e);
                Finish();
            }
        }

        static GameObject LoadPrefab(string path, List<string> missing, bool required = true)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null && required) missing.Add(path);
            return go;
        }

        static bool LoadShared()
        {
            var missing = new List<string>();
            playerPrefab = LoadPrefab(EdUtil.Root + "/Prefabs/Player/Player.prefab", missing);
            notePrefab = LoadPrefab(InteractFolder + "/Note_Paper.prefab", missing);
            doorFramePrefab = LoadPrefab(LibraryKitFolder + "/DoorFrame_09.prefab", missing);
            signPlatePrefab = LoadPrefab(LibraryKitFolder + "/Sign_Plate.prefab", missing);
            chairPrefab = LoadPrefab(LibraryKitFolder + "/Chair.prefab", missing);
            lockerPrefab = LoadPrefab(LibraryKitFolder + "/Locker.prefab", missing);
            cartPrefab = LoadPrefab(LibraryKitFolder + "/BookCart.prefab", missing, false);
            shelfPrefab = LoadPrefab(LibraryKitFolder + "/Shelf_09.prefab", missing, false);
            deskPrefab = LoadPrefab(ClassroomKitFolder + "/StudentDesk.prefab", missing, false);
            whiteboardPrefab = LoadPrefab(ClassroomKitFolder + "/Whiteboard.prefab", missing, false);
            vhsProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFolder + "/Aula0_VHS.asset");
            lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(EdUtil.Root + "/Audio/AudioLibrary.asset");
            if (vhsProfile == null) missing.Add(PostFolder + "/Aula0_VHS.asset");
            if (lib == null) missing.Add(EdUtil.Root + "/Audio/AudioLibrary.asset");
            foreach (var m in new[] { "M_SignatureA", "M_SignatureB", "M_CameraAura", "M_SignText", "M_BrickYellow", "M_DoorWood" })
                if (AssetDatabase.LoadAssetAtPath<Material>(EdUtil.Root + "/Art/Materials/Props/" + m + ".mat") == null &&
                    AssetDatabase.LoadAssetAtPath<Material>(EdUtil.Root + "/Art/Materials/Environment/" + m + ".mat") == null) missing.Add(m + ".mat");
            if (deskPrefab == null || whiteboardPrefab == null) Report.Add("Aviso: falta el kit del salón (StudentDesk/Whiteboard del Nivel 2); se omiten esos objetos.");
            if (missing.Count > 0)
            {
                Err("faltan recursos compartidos (Nivel 1 / Nivel 2). Construye antes esos niveles. Faltan:");
                foreach (var m in missing) Report.Add("  " + m);
                return false;
            }
            return true;
        }

        // =====================================================================================================
        // Datos: firmas, notas, enemigo, misión y LevelDefinition existente
        // =====================================================================================================
        static void BuildData()
        {
            string[] descriptions =
            {
                "Una firma en una hoja húmeda de rocío. La tinta no se corrió.",
                "Firma con el sello de vigilancia encima, como si alguien la hubiera revisado.",
                "La hoja huele a gasolina. El trazo sigue la línea de un cajón.",
                "Firma doblada en cuatro, dejada justo donde alguien la iba a buscar.",
            };
            for (int i = 0; i < 4; i++)
            {
                var item = EdUtil.LoadOrCreate<ItemDefinition>($"{DataFolder}/Items/Item_FirmaEst{i + 1}.asset");
                item.id = "firma_est_" + (i + 1);
                item.displayName = "Firma del estacionamiento";
                item.description = descriptions[i];
                item.persists = false;
                EditorUtility.SetDirty(item);
                firmaItems[i] = item;
            }

            noteTicket = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Estacionamiento_Boleto.asset");
            noteTicket.id = "estacionamiento_boleto"; noteTicket.title = "Boleto de estacionamiento"; noteTicket.optional = true;
            noteTicket.body = "UTEZ — ESTACIONAMIENTO ALUMNOS\n\nENTRADA: 19:42\nSALIDA: —\nTIEMPO: —\n\nCONSERVE SU BOLETO.\nSIN BOLETO NO HAY SALIDA.";
            noteLog = EdUtil.LoadOrCreate<NoteDefinition>(DataFolder + "/Notes/Note_Estacionamiento_Bitacora.asset");
            noteLog.id = "estacionamiento_bitacora"; noteLog.title = "Bitácora de rondas"; noteLog.optional = true;
            noteLog.body = "Ronda 1: sin novedad.\nRonda 2: sin novedad.\nRonda 3: el cielo no ha cambiado.\nRonda 4: sin novedad.\n…\nRonda 41: hay alguien que no es de aquí.\n\nNo dejarlo salir sin sus firmas.\nSi lo ves, no apagues la linterna.";
            EditorUtility.SetDirty(noteTicket); EditorUtility.SetDirty(noteLog);

            // Guardia corrompido: Fase 3 del GDD (patrulla más rápido y errático); detección pensada para un espacio abierto con niebla.
            string enemyPath = DataFolder + "/Enemies/Enemy_GuardiaCorrupto_Nivel7.asset";
            bool isNew = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(enemyPath) == null;
            enemy7 = EdUtil.LoadOrCreate<EnemyDefinition>(enemyPath);
            if (isNew)
            {
                enemy7.patrolSpeed = 1.7f; enemy7.investigateSpeed = 2.2f; enemy7.chaseSpeed = 3.3f;
                enemy7.viewDistance = 16f; enemy7.fieldOfView = 110f; enemy7.instantDetectRange = 2.5f; enemy7.awarenessPerSecond = 0.85f;
                enemy7.lightMultiplier = 2.2f; enemy7.crouchMultiplier = 0.5f; enemy7.runMultiplier = 1.5f;
                enemy7.hearingMultiplier = 1.1f; enemy7.lightNoticeRange = 22f;
                enemy7.investigateLookSeconds = 2.5f; enemy7.loseSightSeconds = 3.0f; enemy7.searchSeconds = 10f; enemy7.searchRadius = 9f; enemy7.catchDistance = 1.2f;
                enemy7.waypointWait = new Vector2(0.3f, 1.6f); enemy7.randomWaypointChance = 0.3f;
            }
            // Plan de balanceo §3.4 (Nivel 7, Medio): se aplican siempre, también sobre un asset existente.
            enemy7.viewDistance = 15f; enemy7.awarenessPerSecond = 1.10f; enemy7.chaseSpeed = 3.5f;
            enemy7.loseSightSeconds = 3.0f; enemy7.lightNoticeRange = 18f;
            EditorUtility.SetDirty(enemy7);

            mission7 = EdUtil.LoadOrCreate<MissionDefinition>(DataFolder + "/Missions/Mission_Level07.asset");
            mission7.id = "m07_estacionamiento";
            mission7.title = "Reúne las 4 firmas, encuentra los 3 autos únicos y sal del estacionamiento.";
            mission7.summary = "El estacionamiento no termina. Las firmas aparecen de una en una; los autos únicos (amarillo, azul y verde) hay que reconocerlos a simple vista. Cuando tengas todo, el propio estacionamiento te señalará la salida.";
            // Decisión 2026-12-03 (Δ plan §4): el Nivel 7 tiene dos tareas, firmas y autos, más la salida.
            mission7.objectives = new[]
            {
                new ObjectiveDefinition { id = "collect_signatures_est", description = "Encuentra las 4 FIRMAS en el estacionamiento.",
                    hint = "Aparecen de una en una y brillan en verde con la cámara, incluso a lo lejos. Busca en los cofres, las fuentes, las bancas y las luminarias.", targetLabel = "" },
                new ObjectiveDefinition { id = "find_cars", description = "Encuentra y revisa los 3 AUTOS únicos: el sedán amarillo, el crossover azul y el hatch verde lima.",
                    hint = "No brillan con la cámara: reconócelos por su color. Las copias normales de esos modelos nunca llevan esos colores.", targetLabel = "" },
                new ObjectiveDefinition { id = "exit_parking", description = "Sigue los faros hasta la caseta de salida.",
                    hint = "Los autos encienden sus faros por delante de ti. El resplandor verde sobre la niebla es la caseta.", targetLabel = "" },
            };
            EditorUtility.SetDirty(mission7);

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(EdUtil.Root + "/Resources/LevelCatalog.asset");
            if (catalog == null) throw new Exception("No existe Resources/LevelCatalog.asset.");
            level7 = catalog.Get(7);
            if (level7 == null) throw new Exception("El catálogo no tiene el Nivel 7.");
            if (level7.sceneName != SceneName) Report.Add($"Aviso: Level_07.sceneName era «{level7.sceneName}»; se corrige a «{SceneName}».");
            level7.sceneName = SceneName;
            level7.mission = mission7;
            // Δ GDD: 1 guardia hostil + 2 inofensivos (decisión 2026-11-23) + 1 guardia de las firmas (decisión 2026-12-03).
            level7.teacherCount = 4;
            level7.isHub = false;
            level7.returnsToHub = true;
            level7.briefingIntro = "Encuentra las 4 firmas, que brillan con la cámara, y los 3 autos únicos: amarillo, azul y verde. Si el guardia te ve, escóndete bajo una camioneta.";
            level7.completionMessage = "Cruzaste la pluma. Detrás de ti, los faros se apagan uno por uno.\n\nLa biblioteca te espera.";
            EditorUtility.SetDirty(level7);
            AssetDatabase.SaveAssets();
            Report.Add("Datos: Mission_Level07 (3 objetivos: firmas, autos y salida), 4 firmas (firma_est_1..4), 2 notas, Enemy_GuardiaCorrupto_Nivel7 y Level_07 (escena, misión, textos).");
        }

        static void BuildPostProfile()
        {
            string path = PostFolder + "/L07_BlueHour_PostProcess.asset";
            postProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (postProfile == null)
            {
                postProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(postProfile, path);
            }
            foreach (var c in postProfile.components.ToArray()) { postProfile.components.Remove(c); UnityEngine.Object.DestroyImmediate(c, true); }

            T Add<T>() where T : VolumeComponent
            {
                var c = postProfile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, postProfile);
                return c;
            }
            var tone = Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            var color = Add<ColorAdjustments>();
            color.postExposure.Override(0.55f); color.contrast.Override(12f); color.saturation.Override(-4f); color.colorFilter.Override(new Color(0.93f, 0.97f, 1.04f));
            var wb = Add<WhiteBalance>(); wb.temperature.Override(-12f); wb.tint.Override(2f);
            var split = Add<SplitToning>(); split.shadows.Override(new Color(0.32f, 0.42f, 0.7f)); split.highlights.Override(new Color(0.9f, 0.68f, 0.45f)); split.balance.Override(-15f);
            var bloom = Add<Bloom>(); bloom.threshold.Override(0.9f); bloom.intensity.Override(0.75f); bloom.scatter.Override(0.75f); bloom.tint.Override(new Color(1f, 0.92f, 0.82f));
            var vignette = Add<Vignette>(); vignette.color.Override(Color.black); vignette.intensity.Override(0.3f); vignette.smoothness.Override(0.45f);
            var grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.22f); grain.response.Override(0.8f);
            var lens = Add<LensDistortion>(); lens.intensity.Override(0f);
            var ca = Add<ChromaticAberration>(); ca.intensity.Override(0.06f);
            EditorUtility.SetDirty(postProfile);
            AssetDatabase.SaveAssets();
            Report.Add("Post-proceso propio: L07_BlueHour_PostProcess (ACES, balance frío, tonos divididos azul/ámbar, bloom para los halos).");
        }

        // =====================================================================================================
        // Sistemas, jugador y audio
        // =====================================================================================================
        static Volume vhsVolume;

        static ProgressiveSignatureSpawner signatureSpawner;

        static void BuildSystems()
        {
            var sys = gSys.gameObject;
            var audio = sys.AddComponent<AudioService>();
            EdUtil.Set(audio, "library", lib);
            sys.AddComponent<MissionManager>();
            var lm = sys.AddComponent<LevelManager>();
            EdUtil.Set(lm, "level", level7);
            EdUtil.Set(lm, "completeWhenMissionEnds", false);
            var goal = sys.AddComponent<MissionItemGoal>();
            EdUtil.Set(goal, "objectiveId", "collect_signatures_est");
            SetStrings(goal, "itemIds", new[] { "firma_est_1", "firma_est_2", "firma_est_3", "firma_est_4" });
            sys.AddComponent<GameUI>();
            var creaks = sys.AddComponent<AmbientCreaks>();
            EdUtil.Set(creaks, "intervalSeconds", new Vector2(60f, 120f));
            EdUtil.Set(creaks, "distanceRange", new Vector2(18f, 30f));
            sys.AddComponent<SignTextBinder>();
            var atmo = sys.AddComponent<BlueHourAtmosphere>();
            EdUtil.Set(atmo, "fallbackBackground", FogColor);

            // Firmas: una a la vez, a 45-75 m del jugador, en un punto de apoyo alcanzable.
            var spawnerGo = new GameObject("SignatureSpawner");
            spawnerGo.transform.SetParent(gSys, false);
            var spawner = spawnerGo.AddComponent<ProgressiveSignatureSpawner>();
            EdUtil.SetObjects(spawner, "signaturePrefabs", Firmas);
            signatureSpawner = spawner; // lo vigila el guardia de las firmas (BuildGuards)

            var vol = new GameObject("GlobalVolume_PostFx");
            vol.transform.SetParent(gSys, false);
            var v = vol.AddComponent<Volume>();
            v.isGlobal = true; v.priority = 1f; v.sharedProfile = postProfile;
            var pfx = vol.AddComponent<PostFxController>();
            EdUtil.Set(pfx, "volume", v);

            var vhs = new GameObject("VHS_Volume");
            vhs.transform.SetParent(gSys, false);
            vhsVolume = vhs.AddComponent<Volume>();
            vhsVolume.isGlobal = true; vhsVolume.priority = 10f; vhsVolume.weight = 0f; vhsVolume.sharedProfile = vhsProfile;

            // Avisos: al reunir las firmas y al tener también los autos (la salida no existe hasta entonces: ParkingWorld la
            // coloca lejos). Si los autos ya estaban revisados, los dos avisos salen seguidos.
            var sigGate = new GameObject("SignaturesGate");
            sigGate.transform.SetParent(gSys, false);
            var sg = sigGate.AddComponent<ObjectiveGate>();
            EdUtil.Set(sg, "objectiveId", "collect_signatures_est");
            EdUtil.SetObjects(sg, "activate", new UnityEngine.Object[0]);
            EdUtil.SetObjects(sg, "deactivate", new UnityEngine.Object[0]);
            EdUtil.Set(sg, "toast", "Tienes las 4 firmas.");
            EdUtil.Set(sg, "doorSound", false);

            var gate = new GameObject("ExitGate");
            gate.transform.SetParent(gSys, false);
            var og = gate.AddComponent<ObjectiveGate>();
            EdUtil.Set(og, "objectiveId", "find_cars");
            EdUtil.SetObjects(og, "activate", new UnityEngine.Object[0]);
            EdUtil.SetObjects(og, "deactivate", new UnityEngine.Object[0]);
            EdUtil.Set(og, "toast", "Tienes las firmas y los 3 autos. El estacionamiento te está señalando la salida.");
            EdUtil.Set(og, "doorSound", false);

            var guideGo = new GameObject("HeadlightGuide");
            guideGo.transform.SetParent(gSys, false);
            var guide = guideGo.AddComponent<HeadlightGuide>();
            EdUtil.Set(guide, "objectiveId", "find_cars");
            EdUtil.SetObjects(guide, "tremorClips", ClipSet("l07_tremor"));
            EdUtil.SetObjects(guide, "headlightClips", ClipSet("l07_headlight_on"));

            // Segundo objetivo (find_cars): un ejemplar único de cada modelo con identidad, lejos y al azar.
            var huntGo = new GameObject("CarHunt");
            huntGo.transform.SetParent(gSys, false);
            EdUtil.Set(huntGo.AddComponent<CarHunt>(), "objectiveId", "find_cars");

            var oneShots = new GameObject("AmbientOneShots");
            oneShots.transform.SetParent(gSys, false);
            var os = oneShots.AddComponent<AmbientOneShots>();
            var so = new SerializedObject(os);
            var groups = so.FindProperty("groups");
            var defs = new (string name, AudioClip[] clips, Vector2 interval, Vector2 dist, float vol, float max, float h)[]
            {
                ("Autos lejanos", ClipSet("l07_distant_car_1", "l07_distant_car_2", "l07_distant_car_3"), new Vector2(35f, 80f), new Vector2(60f, 90f), 0.55f, 140f, 1f),
                ("Portazos", ClipSet("l07_car_door_1", "l07_car_door_2"), new Vector2(50f, 110f), new Vector2(30f, 60f), 0.5f, 110f, 1f),
                ("Metal", ClipSet("l07_metal_1", "l07_metal_2", "l07_metal_3"), new Vector2(40f, 95f), new Vector2(25f, 55f), 0.42f, 100f, 2f),
            };
            groups.arraySize = defs.Length;
            for (int i = 0; i < defs.Length; i++)
            {
                var g = groups.GetArrayElementAtIndex(i);
                g.FindPropertyRelative("name").stringValue = defs[i].name;
                var clips = g.FindPropertyRelative("clips");
                clips.arraySize = defs[i].clips.Length;
                for (int k = 0; k < defs[i].clips.Length; k++) clips.GetArrayElementAtIndex(k).objectReferenceValue = defs[i].clips[k];
                g.FindPropertyRelative("intervalSeconds").vector2Value = defs[i].interval;
                g.FindPropertyRelative("distance").vector2Value = defs[i].dist;
                g.FindPropertyRelative("volume").floatValue = defs[i].vol;
                g.FindPropertyRelative("maxDistance").floatValue = defs[i].max;
                g.FindPropertyRelative("pitchVariance").floatValue = 0.08f;
                g.FindPropertyRelative("height").floatValue = defs[i].h;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetStrings(UnityEngine.Object target, string field, string[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Err($"{target.GetType().Name} no tiene el campo '{field}'."); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildPlayer()
        {
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "Player";
            player.transform.position = PlayerSpawn + Vector3.up * 0.05f;
            player.transform.rotation = Quaternion.identity;
            EdUtil.Set(player.GetComponent<HandCamera>(), "vhsVolume", vhsVolume);
        }

        static void Emitter(string name, AudioClip clip, Vector3 pos, float volume, float min, float max, float blend)
        {
            if (clip == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(gAudio, false);
            go.transform.position = pos;
            go.AddComponent<AmbientEmitter>().Configure(clip, volume, min, max, blend);
        }

        static void BuildAudioScene()
        {
            // Viento, zumbido grave y reverberación viajan con el jugador (el estacionamiento no tiene centro).
            var follow = gAudio.gameObject.AddComponent<HorizonFollower>();
            EdUtil.Set(follow, "follow", 1f);
            Emitter("Viento", Clips["l07_wind_loop"], new Vector3(0f, 2f, 0f), 0.3f, 1f, 500f, 0f);
            Emitter("Drone", Clips["l07_drone_loop"], new Vector3(0f, 2f, 0f), 0.13f, 1f, 500f, 0f);
            var rz = new GameObject("Reverb_Estacionamiento");
            rz.transform.SetParent(gAudio, false);
            var zone = rz.AddComponent<AudioReverbZone>();
            zone.minDistance = 150f; zone.maxDistance = 220f; zone.reverbPreset = AudioReverbPreset.ParkingLot;
        }

        // =====================================================================================================
        // Validación: se genera el estacionamiento con varias semillas y se revisa lo que el jugador necesita
        // =====================================================================================================
        static readonly int[] ValidationSeeds = { 1234, 777, 4242, 9001, 31337, 5 };

        static bool Sample(Vector3 p, float radius, out Vector3 hit)
        {
            if (NavMesh.SamplePosition(p, out NavMeshHit h, radius, NavMesh.AllAreas)) { hit = h.position; return true; }
            hit = p;
            return false;
        }

        static bool PathOk(Vector3 a, Vector3 b, float radius, out float length)
        {
            length = 0f;
            if (!Sample(a, radius, out var pa) || !Sample(b, radius, out var pb)) return false;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(pa, pb, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return true;
        }

        /// <summary>
        /// Punto de pie (NavMesh, alcanzable desde <paramref name="from"/>) desde el que el ojo del jugador (1.6 m) queda a
        /// menos de 2.3 m del objeto. Mismo criterio que <see cref="ProgressiveSignatureSpawner"/>; la prueba de flujo lo usa.
        /// </summary>
        public static bool ReachableStand(Vector3 from, Vector3 target, out Vector3 stand, out float reach)
        {
            foreach (float r in new[] { 0f, 0.8f, 1.3f, 1.8f })
                for (int k = 0; k < (r == 0f ? 1 : 8); k++)
                {
                    Vector3 probe = target + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * r;
                    probe.y = target.y - 0.4f;
                    if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, 1.2f, NavMesh.AllAreas)) continue;
                    reach = Vector3.Distance(hit.position + Vector3.up * 1.6f, target);
                    if (reach > 2.3f) continue;
                    if (!PathOk(from, hit.position, 2f, out _)) continue;
                    stand = hit.position;
                    return true;
                }
            stand = target; reach = 99f;
            return false;
        }

        static void ValidateWorld()
        {
            Physics.SyncTransforms();
            var anchors = new List<SignatureAnchor>();
            var layouts = new HashSet<string>();
            int worstAnchors = int.MaxValue, worstGuide = int.MaxValue;
            float worstHideP90 = 0f;
            double totalMs = 0; int totalChunks = 0;
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerRoot>();
            try
            {
                foreach (int seed in ValidationSeeds)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    world.Begin(seed);
                    world.GenerateAround(PlayerSpawn, 2.6f);
                    sw.Stop();
                    totalMs += sw.Elapsed.TotalMilliseconds; totalChunks += world.LoadedChunkCount;
                    layouts.Add(world.LayoutSignature(4));
                    Physics.SyncTransforms();
                    world.BuildNavMeshNow(PlayerSpawn, 90f);
                    string tag = $"Semilla {seed}";

                    if (!Sample(PlayerSpawn, 1.5f, out _)) Err($"{tag}: la aparición del jugador no está sobre el NavMesh.");
                    foreach (var col in Physics.OverlapCapsule(PlayerSpawn + Vector3.up * 0.4f, PlayerSpawn + Vector3.up * 1.5f, 0.32f, ~0, QueryTriggerInteraction.Ignore))
                        if (col.GetComponentInParent<PlayerRoot>() == null) Err($"{tag}: la aparición del jugador choca con «{col.name}».");
                    foreach (var (name, p) in new[] { ("guardia", HostileStart), ("guardia de las firmas", WatcherStart), ("inofensivo 1", HarmlessStartA), ("inofensivo 2", HarmlessStartB) })
                        if (!Sample(p, 4f, out _)) Err($"{tag}: el {name} empieza fuera del NavMesh ({p.x:0}, {p.z:0}).");

                    // Firmas: puntos de apoyo a 45-75 m que se pueden tomar de pie.
                    world.GetAnchors(anchors);
                    int inRange = 0, reachable = 0;
                    int insideCabin = 0;
                    foreach (var a in anchors)
                    {
                        Vector3 ap = a.transform.position;
                        // Ningún punto de firma de un auto puede quedar dentro de su cabina (detrás del vidrio).
                        var carLights = a.GetComponentInParent<CarLights>();
                        if (carLights != null)
                        {
                            var boxes = carLights.GetComponents<BoxCollider>();
                            if (boxes.Length > 1)
                            {
                                Vector3 lp = carLights.transform.InverseTransformPoint(ap) - boxes[1].center;
                                Vector3 h = boxes[1].size * 0.5f - Vector3.one * 0.05f;
                                // Bajo el techo y dentro de la planta de la cabina (incluye la línea de cintura, donde caía el de la van).
                                if (Mathf.Abs(lp.x) < h.x && Mathf.Abs(lp.z) < h.z && lp.y < h.y) insideCabin++;
                            }
                        }
                        float d = new Vector2(ap.x - PlayerSpawn.x, ap.z - PlayerSpawn.z).magnitude;
                        if (d < 45f || d > 75f) continue;
                        inRange++;
                        if (reachable < 12 && ReachableStand(PlayerSpawn, ap, out _, out _)) reachable++;
                    }
                    if (insideCabin > 0) Err($"{tag}: {insideCabin} puntos de firma quedaron dentro de la cabina de un auto (inalcanzables).");
                    worstAnchors = Mathf.Min(worstAnchors, reachable);
                    if (reachable < 4) Err($"{tag}: solo {reachable} puntos de firma alcanzables a 45-75 m (de {inRange}).");

                    // Escondites: la salida de cada camioneta debe quedar libre y caminable.
                    int hides = 0, hideOk = 0;
                    var usable = new List<Vector3>();
                    foreach (var h in UnityEngine.Object.FindObjectsByType<HideSpot>())
                    {
                        if (h.ExitPoint == null || h.GetComponentInParent<ParkingWorld>() == null) continue;
                        hides++;
                        Vector3 e = h.ExitPoint.position;
                        bool clear = !Physics.CheckCapsule(e + Vector3.up * 0.4f, e + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore);
                        if (clear && Sample(e, 1f, out _)) { hideOk++; if (h.enabled) usable.Add(h.transform.position); }
                    }
                    if (hides == 0) Err($"{tag}: no hay camionetas escondite cerca del inicio.");
                    // Qué tan lejos queda el escondite más cercano desde cualquier punto a ≤ 60 m del inicio (rejilla de 6 m).
                    var nearest = new List<float>();
                    for (float gx = -60f; gx <= 60f; gx += 6f)
                        for (float gz = -60f; gz <= 60f; gz += 6f)
                        {
                            if (gx * gx + gz * gz > 3600f) continue;
                            Vector3 q = PlayerSpawn + new Vector3(gx, 0f, gz);
                            float best = 999f;
                            foreach (var u in usable) best = Mathf.Min(best, new Vector2(u.x - q.x, u.z - q.z).magnitude);
                            nearest.Add(best);
                        }
                    nearest.Sort();
                    float hideAvg = 0f; foreach (float n in nearest) hideAvg += n; hideAvg /= Mathf.Max(1, nearest.Count);
                    float hideP90 = nearest.Count > 0 ? nearest[Mathf.Min(nearest.Count - 1, (int)(nearest.Count * 0.9f))] : 999f;
                    worstHideP90 = Mathf.Max(worstHideP90, hideP90);
                    if (hideP90 > 30f) Err($"{tag}: en el 10 % de los puntos el escondite más cercano está a más de 30 m ({hideP90:0} m).");

                    // Salida: a 130-170 m, alcanzable, y con autos que puedan encender sus faros por el camino.
                    Vector3 exit = world.PlaceExit(PlayerSpawn, 130f, 170f);
                    Vector3 mid = (PlayerSpawn + exit) * 0.5f;
                    world.GenerateAround(mid, 3.4f);
                    world.GenerateAround(exit, 1.6f);
                    Physics.SyncTransforms();
                    world.BuildNavMeshNow(mid, 125f);
                    bool exitOk = PathOk(PlayerSpawn, exit, 4f, out float len);
                    if (!exitOk) Err($"{tag}: la salida ({exit.x:0}, {exit.z:0}) no es alcanzable desde el inicio.");
                    int guide = exitOk ? CountGuideCars(PlayerSpawn, exit) : 0;
                    worstGuide = Mathf.Min(worstGuide, guide);
                    if (exitOk && guide < 6) Err($"{tag}: solo {guide} autos podrían encender sus faros camino a la salida.");
                    string hunt = ValidateHunt(tag, seed);
                    Report.Add($"  {tag}: {world.LoadedChunkCount} bloques; inicio rodeado de «{world.DescribeChunk(new Vector2Int(1, 1))}», «{world.DescribeChunk(new Vector2Int(-2, 1))}»…; " +
                               $"{reachable}+ firmas alcanzables a 45-75 m; {hideOk}/{hides} escondites con salida libre (el más cercano: {hideAvg:0} m en promedio, {hideP90:0} m en el 90 % de los puntos); salida a {Vector3.Distance(PlayerSpawn, exit):0} m " +
                               $"({(exitOk ? $"ruta de {len:0} m, {guide} autos para los faros" : "INALCANZABLE")}); reto de autos: {hunt}.");
                }
                if (layouts.Count < ValidationSeeds.Length) Err($"solo {layouts.Count} distribuciones distintas con {ValidationSeeds.Length} semillas: cada visita debería verse diferente.");
                else Report.Add($"Cada semilla produjo una distribución distinta ({layouts.Count}/{ValidationSeeds.Length}).");
                Report.Add($"Generación en el editor: {totalMs / Mathf.Max(1, totalChunks):0.0} ms por bloque (en juego se genera uno por fotograma).");
                Report.Add($"Peor caso: {worstAnchors} firmas alcanzables cerca del inicio; {worstGuide} autos para los faros; escondite más cercano a ≤ {worstHideP90:0} m en el 90 % de los puntos.");
            }
            catch (Exception e) { Err("validación del estacionamiento: " + e); }
            finally
            {
                world.Teardown();
                if (player != null) player.transform.position = PlayerSpawn + Vector3.up * 0.05f;
            }
        }

        static readonly string[] HuntKinds = { "SedanGT", "Crossover", "HatchSport" };
        static readonly string[] HuntPaints = { "Yellow", "ElectricBlue", "Lime" };

        /// <summary>
        /// Objetivo de los autos (<see cref="CarHunt"/>): reserva los 3 autos únicos como en el juego (70-150 m, separados ≥ 60 m),
        /// genera sus bloques y comprueba que aparecen con su modelo y su color, que se pueden revisar y que hay suelo
        /// caminable al lado.
        /// </summary>
        static string ValidateHunt(string tag, int seed)
        {
            var rng = new System.Random(seed);
            var placed = new List<Vector3>();
            int ok = 0;
            for (int i = 0; i < HuntKinds.Length; i++)
            {
                if (!world.ReserveHuntStall(i, HuntKinds[i], PlayerSpawn, 70f, 150f, placed, 60f, rng, out var pos))
                {
                    Err($"{tag}: no se encontró cajón para el auto único «{HuntKinds[i]}».");
                    continue;
                }
                placed.Add(pos);
                world.GenerateAround(pos, 0.8f);
                Physics.SyncTransforms();
                var car = world.FindHuntCar(i);
                if (car == null) { Err($"{tag}: el auto único «{HuntKinds[i]}» no apareció en su cajón ({pos.x:0}, {pos.z:0})."); continue; }
                var body = car.transform.Find("Body");
                var mesh = body != null ? body.GetComponent<MeshFilter>().sharedMesh : null;
                var paint = body != null ? body.GetComponent<MeshRenderer>().sharedMaterials[0] : null;
                if (mesh != Cars[HuntKinds[i]].mesh) Err($"{tag}: el auto único {i} no tiene el modelo «{HuntKinds[i]}» ({(mesh != null ? mesh.name : "sin malla")}).");
                else if (paint == null || paint.name != "M_L07_Paint_" + HuntPaints[i]) Err($"{tag}: el auto único «{HuntKinds[i]}» no lleva su color ({(paint != null ? paint.name : "sin material")}).");
                else if (!car.enabled) Err($"{tag}: el auto único «{HuntKinds[i]}» no se puede revisar.");
                else if (Vector3.Distance(car.transform.position, pos) > 3f) Err($"{tag}: el auto único «{HuntKinds[i]}» quedó lejos de su cajón.");
                else
                {
                    world.BuildNavMeshNow(pos, 24f);
                    bool stand = false;
                    foreach (var dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                        if (Sample(pos + dir * 2.6f, 0.9f, out _)) { stand = true; break; }
                    if (!stand) Err($"{tag}: no hay suelo caminable junto al auto único «{HuntKinds[i]}».");
                    else ok++;
                }
            }
            for (int a = 0; a < placed.Count; a++)
                for (int b = a + 1; b < placed.Count; b++)
                    if (Vector3.Distance(placed[a], placed[b]) < 59f) Err($"{tag}: dos autos únicos quedaron a {Vector3.Distance(placed[a], placed[b]):0} m (mínimo 60).");
            return $"{ok}/{HuntKinds.Length} autos únicos en su cajón";
        }

        /// <summary>Autos que miran hacia la ruta (o están pegados a ella) a menos de 12 m: los que la guía podría encender.</summary>
        static int CountGuideCars(Vector3 from, Vector3 to)
        {
            if (!Sample(from, 3f, out var a) || !Sample(to, 4f, out var b)) return 0;
            var nav = new NavMeshPath();
            if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, nav)) return 0;
            var cars = new List<ParkingWorld.GuideCar>();
            world.GetGuideCars(cars);
            var buckets = new HashSet<int>();
            int count = 0;
            foreach (var c in cars)
            {
                Vector3 p = c.lights.FrontPoint;
                float best = float.MaxValue, along = 0f, acc = 0f; Vector3 q = p;
                for (int i = 1; i < nav.corners.Length; i++)
                {
                    Vector3 s0 = nav.corners[i - 1], s1 = nav.corners[i];
                    Vector3 ab = s1 - s0; ab.y = 0f;
                    float u = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(new Vector3(p.x - s0.x, 0f, p.z - s0.z), ab) / ab.sqrMagnitude) : 0f;
                    Vector3 qq = s0 + (s1 - s0) * u;
                    float d = new Vector2(p.x - qq.x, p.z - qq.z).magnitude;
                    if (d < best) { best = d; q = qq; along = acc + ab.magnitude * u; }
                    acc += ab.magnitude;
                }
                if (best > 12f) continue;
                Vector3 toRoute = new Vector3(q.x - p.x, 0f, q.z - p.z);
                Vector3 fwd = new Vector3(c.lights.Forward.x, 0f, c.lights.Forward.z).normalized;
                bool facing = toRoute.magnitude <= 0.8f || Vector3.Dot(fwd, toRoute.normalized) >= 0.05f;
                if (!facing && best > 6f) continue;
                count++;
                buckets.Add(Mathf.FloorToInt(along / 9f));
            }
            return count;
        }

        // =====================================================================================================
        // Build Settings, iluminación y cierre
        // =====================================================================================================
        static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
                if (scenes[i].path == ScenePath) { scenes[i] = new EditorBuildSettingsScene(ScenePath, true); found = true; }
            if (!found)
            {
                // Después del último nivel anterior que exista (orden solo cosmético: se carga por nombre).
                int idx = -1;
                for (int i = 0; i < scenes.Count; i++)
                    foreach (var prev in new[] { "Level_01_", "Level_02_", "Level_03_", "Level_04_", "Level_05_", "Level_06_" })
                        if (scenes[i].path.Contains("/" + prev)) idx = Mathf.Max(idx, i);
                scenes.Insert(idx >= 0 ? idx + 1 : scenes.Count, new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            int enabled = 0;
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) enabled++;
            Report.Add($"Build Settings: Nivel 7 añadido y habilitado ({enabled} escenas habilitadas; el resto se conserva).");
        }

        static void StartBake()
        {
            try
            {
                string path = SceneFolder + "/Level_07_LightingSettings.lighting";
                AssetDatabase.DeleteAsset(path);
#pragma warning disable CS0618
                var ls = new LightingSettings
                {
                    lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                    bakedGI = false, // todo es tiempo real: solo se hornean el ambiente y el reflejo del cielo
                    realtimeGI = false,
                    autoGenerate = false,
                    mixedBakeMode = MixedLightingMode.IndirectOnly,
                    lightmapResolution = 1.6f,
                    lightmapMaxSize = 2048,
                    lightmapPadding = 2,
                    directSampleCount = 32,
                    indirectSampleCount = 128,
                    environmentSampleCount = 128,
                    indirectScale = 1.3f,
                    maxBounces = 2,
                    compressLightmaps = true,
                    ao = true,
                    aoMaxDistance = 1.4f,
                    aoExponentDirect = 0.2f,
                    aoExponentIndirect = 1f,
                    directionalityMode = LightmapsMode.NonDirectional
                };
#pragma warning restore CS0618
                AssetDatabase.CreateAsset(ls, path);
                Lightmapping.lightingSettings = ls;
                EditorSceneManager.SaveOpenScenes();
                Report.Add("Iluminación: se genera solo el ambiente del cielo (sin lightmaps: el estacionamiento se crea al jugar).");
                WriteReport();
                bakeStarted = EditorApplication.timeSinceStartup;
                Lightmapping.bakeCompleted += OnBakeCompleted;
                if (!Lightmapping.BakeAsync())
                {
                    Lightmapping.bakeCompleted -= OnBakeCompleted;
                    Err("Lightmapping.BakeAsync() no pudo iniciar el horneado.");
                    Finish();
                }
            }
            catch (Exception e)
            {
                Err("en la configuración del horneado: " + e);
                Finish();
            }
        }

        static double bakeStarted;

        static void OnBakeCompleted()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            try
            {
                Report.Add($"Iluminación: horneado completado en {EditorApplication.timeSinceStartup - bakeStarted:0} s. Lightmaps: {LightmapSettings.lightmaps.Length}.");
                EditorSceneManager.SaveOpenScenes();
            }
            catch (Exception e) { Err("tras el horneado: " + e); }
            Finish();
        }

        static void WriteReport()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportFile));
                File.WriteAllLines(ReportFile, Report);
            }
            catch (Exception e) { Debug.LogError("No se pudo escribir el informe: " + e.Message); }
        }

        static void Finish()
        {
            LastBuildOk = errorCount == 0;
            Report.Add(errorCount == 0 ? "== RESULTADO: construcción sin errores ==" : $"== RESULTADO: {errorCount} errores ==");
            WriteReport();
            foreach (var line in Report) Debug.Log("[Aula0 N7] " + line);
            AssetDatabase.SaveAssets();
            IsRunning = false;
        }
    }

    /// <summary>Permite lanzar la construcción del Nivel 7 sin tocar el editor: crea Library/aula0_build_l7.request.</summary>
    [InitializeOnLoad]
    static class Level07AutoBuild
    {
        static double nextPoll;
        static string RequestFile => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_build_l7.request");

        static Level07AutoBuild() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestFile)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || Level07Builder.IsRunning) return;
            string content = File.ReadAllText(RequestFile);
            File.Delete(RequestFile);
            Level07Builder.Build(!content.Contains("nobake"));
        }
    }
}
