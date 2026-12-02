using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aula0.Audio;
using Aula0.Levels;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Figuras inmóviles de la biblioteca (Fase 7 del plan de balanceo).
    ///
    /// «Aula 0 > Biblioteca: colocar figuras» (o Library/aula0_figures_l1.request):
    ///  - genera el modelo y los materiales propios con prefijo <c>L01_Figura_</c> (mallas low-poly de caras planas, sin
    ///    textura, estilo PS1) y dos prefabs: de pie (de espaldas entre estanterías) y sentada (leyendo con el libro al revés);
    ///  - abre la escena de la biblioteca y crea UN solo objeto nuevo, <c>_LibraryFigures</c>, con el spawner, el sonido, el
    ///    guardián del aspecto (guarda el ambiente de la escena como referencia) y los <see cref="FigureAnchor"/> con su
    ///    figura inactiva. Cada punto y cada «paso» se valida: sin chocar con muebles, con suelo y a 3 m o más de las
    ///    puertas-portal y de la recepción. Las sentadas se ajustan a la silla real más cercana;
    ///  - NO toca <c>Level01Builder</c> ni vuelve a hornear: las figuras son dinámicas (sondas de luz).
    /// Informe en Logs/aula0_figures_l1_report.txt. Es idempotente: reemplaza <c>_LibraryFigures</c> si ya existe.
    ///
    /// «Aula 0 > Capturas de las figuras de la biblioteca» (o Library/aula0_shots_figures.request): fotografía la biblioteca
    /// con 3, 6 y 8 figuras y cada figura de cerca, en Logs/shots_figuras/. No guarda cambios en la escena.
    /// </summary>
    [InitializeOnLoad]
    static class LibraryFiguresBuilder
    {
        const string ModelFolder = EdUtil.Root + "/Art/Models/Level01";
        const string MatFolder = EdUtil.Root + "/Art/Materials/Level01";
        const string PrefabFolder = EdUtil.Root + "/Prefabs/Level01";
        const string StandingPrefabPath = PrefabFolder + "/L01_Figura_DePie.prefab";
        const string SeatedPrefabPath = PrefabFolder + "/L01_Figura_Sentada.prefab";
        public const string RootName = "_LibraryFigures";

        static string InstallRequest => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_figures_l1.request");
        static string ShotsRequest => Path.Combine(Directory.GetCurrentDirectory(), "Library", "aula0_shots_figures.request");
        static string ReportFile => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "aula0_figures_l1_report.txt");
        static string ShotsFolder => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots_figuras");
        static string ShotsReportFile => Path.Combine(ShotsFolder, "done.txt");

        static readonly Color SkinColor = new Color(0.86f, 0.85f, 0.81f);   // pálida, casi sin color
        static readonly Color RobeColor = new Color(0.60f, 0.59f, 0.56f);   // bata gris lisa
        static readonly Color CoverColor = new Color(0.24f, 0.10f, 0.08f);
        static readonly Color PagesColor = new Color(0.80f, 0.78f, 0.70f);

        // ---------- Puntos de la biblioteca (X 0-36, Z 0-22; ver Level01Builder.Furniture) ----------

        struct Spec
        {
            public string name;
            public FigureAnchor.Pose pose;
            public Vector2 pos;     // (x, z)
            public float yaw;       // hacia dónde mira la figura
            public Vector2[] steps; // pasos de 1-2 m (solo de pie)
        }

        static Spec Stand(string name, float x, float z, float yaw, params Vector2[] steps) =>
            new Spec { name = name, pose = FigureAnchor.Pose.Standing, pos = new Vector2(x, z), yaw = yaw, steps = steps };

        static Spec Seat(string name, float x, float z, float yaw) =>
            new Spec { name = name, pose = FigureAnchor.Pose.Seated, pos = new Vector2(x, z), yaw = yaw, steps = new Vector2[0] };

        static readonly Spec[] Specs =
        {
            // De pie, de espaldas al pasillo, casi pegadas a los libros. Los pasos las acercan al lado por el que entra el jugador.
            Stand("PasilloA_Oeste", 6.0f, 15.45f, 0f, new Vector2(7.2f, 15.45f), new Vector2(7.9f, 15.3f)),
            Stand("PasilloA_Centro", 9.0f, 14.95f, 180f, new Vector2(10.0f, 14.95f), new Vector2(10.5f, 15.1f)),
            Stand("Estantes_Sur_Oeste", 4.0f, 11.85f, 0f, new Vector2(4.9f, 11.6f), new Vector2(5.6f, 11.4f)),
            Stand("Estantes_Sur_Centro", 8.0f, 11.85f, 0f, new Vector2(7.0f, 11.6f), new Vector2(6.4f, 11.4f)),
            Stand("Columna_Estantes", 15.85f, 19.0f, -90f, new Vector2(16.6f, 19.0f), new Vector2(17.2f, 18.7f)),
            Stand("Estantes_Computo", 29.9f, 20.2f, 90f, new Vector2(29.2f, 20.0f), new Vector2(28.6f, 19.6f)),
            Stand("Ventanal_Fondo", 22.9f, 21.35f, 0f, new Vector2(23.1f, 20.7f), new Vector2(23.1f, 20.0f)),
            Stand("Estante_SalaJuntas", 9.0f, 8.55f, 180f, new Vector2(8.0f, 8.6f), new Vector2(7.3f, 8.7f)),
            Stand("Esquina_Fondo", 17.0f, 21.3f, 0f, new Vector2(17.0f, 20.6f), new Vector2(16.8f, 20.0f)),
            // Sentadas en sillas reales de las mesas de lectura (Level01Builder.ReadingTables), mirando a la mesa.
            Seat("Mesa_Central_A", 20.35f, 18.95f, 180f),
            Seat("Mesa_Central_B", 25.85f, 13.45f, 0f),
            Seat("Mesa_Central_C", 25.3f, 20.95f, 180f),
            Seat("Mesa_Central_D", 20.9f, 13.45f, 0f),
            Seat("Mesa_Lectura_Centro", 9.5f, 10.95f, 180f),
            Seat("Mesa_Lectura_Oeste", 2.85f, 9.45f, 0f),
        };

        static readonly List<string> Report = new List<string>();
        static double nextPoll;

        static LibraryFiguresBuilder() => EditorApplication.update += Poll;

        [MenuItem("Aula 0/Biblioteca: colocar figuras")]
        static void InstallMenu() => File.WriteAllText(InstallRequest, "go");

        [MenuItem("Aula 0/Capturas de las figuras de la biblioteca")]
        static void ShotsMenu() => File.WriteAllText(ShotsRequest, "go");

        /// <summary>Solo precompila las variantes de shader de las figuras (no guarda la escena). Ver <see cref="WarmShaders"/>.</summary>
        [MenuItem("Aula 0/Biblioteca: precompilar shaders de las figuras")]
        static void WarmMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Figuras biblioteca] Sal de Play antes de precompilar."); return; }
            Report.Clear();
            Report.Add("== Aula 0: precompilar shaders de las figuras ==");
            if (!OpenLibrary()) { Debug.Log(string.Join("\n", Report)); return; }
            var spawner = Object.FindAnyObjectByType<LibraryFigureSpawner>(FindObjectsInactive.Include);
            if (spawner == null) Report.Add("FALLA: la escena no tiene _LibraryFigures. Ejecuta antes «Aula 0 > Biblioteca: colocar figuras».");
            else WarmShaders(new List<FigureAnchor>(spawner.Anchors));
            EditorSceneManager.OpenScene(Level01Builder.ScenePath, OpenSceneMode.Single); // descarta las activaciones temporales
            Debug.Log("[Figuras biblioteca]\n" + string.Join("\n", Report));
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(InstallRequest)) { File.Delete(InstallRequest); Install(); }
            else if (File.Exists(ShotsRequest)) { File.Delete(ShotsRequest); Shots(); }
        }

        // =====================================================================================================
        // Instalación
        // =====================================================================================================

        static void Install()
        {
            Report.Clear();
            Report.Add("== Aula 0: figuras de la biblioteca (Fase 7) ==");
            try
            {
                if (!OpenLibrary()) { WriteReport(); return; }

                var mats = BuildMaterials();
                var standing = BuildStandingPrefab(mats);
                var seated = BuildSeatedPrefab(mats);
                AssetDatabase.SaveAssets();

                var scene = EditorSceneManager.GetActiveScene();
                foreach (var old in scene.GetRootGameObjects())
                    if (old.name == RootName) Object.DestroyImmediate(old);

                var root = new GameObject(RootName);
                var guard = root.AddComponent<LibraryLookGuard>();
                guard.StoreCurrentAsReference();
                Report.Add($"Ambiente de referencia guardado: niebla {RenderSettings.fogDensity:0.###} {RenderSettings.fogColor}, ambiente {RenderSettings.ambientMode} {RenderSettings.ambientLight}.");
                root.AddComponent<LibraryFigureAudio>();
                var spawner = root.AddComponent<LibraryFigureSpawner>();

                Physics.SyncTransforms();
                var doors = LibraryFigureSpawner.DoorCenters();
                Report.Add($"Puertas-portal encontradas: {doors.Count}.");
                var chairs = FindChairs();

                var anchors = new List<FigureAnchor>();
                int standingCount = 0, seatedCount = 0;
                foreach (var spec in Specs)
                {
                    var anchor = PlaceAnchor(spec, root.transform, standing, seated, doors, chairs, spawner);
                    if (anchor == null) continue;
                    anchors.Add(anchor);
                    if (spec.pose == FigureAnchor.Pose.Standing) standingCount++; else seatedCount++;
                }
                EdUtil.SetObjects(spawner, "anchors", anchors.ToArray());

                Report.Add($"Puntos válidos: {anchors.Count} ({standingCount} de pie, {seatedCount} sentadas). Hacen falta {LibraryFigureSpawner.MaxCount} como mínimo.");
                Report.Add(anchors.Count >= LibraryFigureSpawner.MaxCount ? "OK   Hay puntos suficientes para el máximo de figuras." : "FALLA Faltan puntos válidos para el máximo de figuras.");

                WarmShaders(anchors); // deja las figuras inactivas otra vez

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Report.Add("Escena guardada: " + scene.path);
            }
            catch (System.Exception e)
            {
                Report.Add("FALLA: excepción: " + e);
                Debug.LogException(e);
            }
            WriteReport();
        }

        static bool OpenLibrary()
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var open = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (open.isDirty)
                {
                    Report.Add($"ABORTADO: la escena abierta '{open.name}' tiene cambios sin guardar. Guárdala (Ctrl+S) o descártala y vuelve a lanzar la herramienta.");
                    return false;
                }
            }
            var active = EditorSceneManager.GetActiveScene();
            if (active.path != Level01Builder.ScenePath) EditorSceneManager.OpenScene(Level01Builder.ScenePath, OpenSceneMode.Single);
            return true;
        }

        static FigureAnchor PlaceAnchor(Spec spec, Transform root, GameObject standingPrefab, GameObject seatedPrefab,
                                        List<Vector3> doors, List<Transform> chairs, LibraryFigureSpawner spawner)
        {
            var pos = new Vector3(spec.pos.x, 0f, spec.pos.y);
            float yaw = spec.yaw;

            if (spec.pose == FigureAnchor.Pose.Seated)
            {
                var chair = NearestChair(chairs, pos, 0.4f);
                if (chair == null)
                {
                    Report.Add($"  OMITIDO {spec.name}: no hay una silla a menos de 0.4 m de ({spec.pos.x}, {spec.pos.y}).");
                    return null;
                }
                pos = new Vector3(chair.position.x, 0f, chair.position.z);
                yaw = chair.eulerAngles.y;
            }

            if (!LibraryFigureSpawner.IsClear(pos, doors, spawner.ReceptionArea, spawner.MinDistanceFromDoors, spawner.MinDistanceFromReception))
            {
                Report.Add($"  OMITIDO {spec.name}: a menos de {spawner.MinDistanceFromDoors} m de una puerta-portal o de la recepción.");
                return null;
            }
            if (spec.pose == FigureAnchor.Pose.Standing && !FreeStandingSpot(pos, out string why))
            {
                Report.Add($"  OMITIDO {spec.name}: {why}.");
                return null;
            }

            var go = new GameObject("Figura_" + spec.name);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var anchor = go.AddComponent<FigureAnchor>();

            var figure = (GameObject)PrefabUtility.InstantiatePrefab(spec.pose == FigureAnchor.Pose.Standing ? standingPrefab : seatedPrefab, go.transform);
            figure.transform.localPosition = Vector3.zero;
            figure.transform.localRotation = Quaternion.identity;
            EdUtil.Set(anchor, "pose", (int)spec.pose);
            EdUtil.Set(anchor, "figure", figure);

            string stepsInfo = "";
            if (spec.pose == FigureAnchor.Pose.Standing)
            {
                var steps = new GameObject("Pasos");
                steps.transform.SetParent(go.transform, false);
                var home = new GameObject("Paso_0");
                home.transform.SetParent(steps.transform, false);
                int ok = 0;
                for (int i = 0; i < spec.steps.Length; i++)
                {
                    var p = new Vector3(spec.steps[i].x, 0f, spec.steps[i].y);
                    float d = Vector3.Distance(p, pos);
                    bool clear = LibraryFigureSpawner.IsClear(p, doors, spawner.ReceptionArea, spawner.MinDistanceFromDoors, spawner.MinDistanceFromReception);
                    if (d < 0.8f || d > 2.2f || !clear || !FreeStandingSpot(p, out _))
                    {
                        stepsInfo += $" paso {i + 1} descartado;";
                        continue;
                    }
                    var step = new GameObject("Paso_" + (i + 1));
                    step.transform.SetParent(steps.transform, false);
                    step.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
                    ok++;
                }
                EdUtil.Set(figure.GetComponent<UnseenMover>(), "positions", steps.transform);
                stepsInfo = $" {ok} pasos válidos;" + stepsInfo;
            }

            figure.SetActive(false);
            Report.Add($"  OK   {spec.name} ({(spec.pose == FigureAnchor.Pose.Standing ? "de pie" : "sentada")}) en ({pos.x:0.00}, {pos.z:0.00}), mira a {yaw:0}°;{stepsInfo}");
            return anchor;
        }

        /// <summary>Hueco para una figura de pie: cápsula de 0.22 m sin muebles ni muros y con suelo debajo.</summary>
        static bool FreeStandingSpot(Vector3 p, out string why)
        {
            if (Physics.CheckCapsule(p + Vector3.up * 0.3f, p + Vector3.up * 2.2f, 0.22f, ~0, QueryTriggerInteraction.Ignore))
            {
                why = "choca con muebles o muros";
                return false;
            }
            if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore))
            {
                why = "no hay suelo debajo";
                return false;
            }
            why = "";
            return true;
        }

        static List<Transform> FindChairs()
        {
            var list = new List<Transform>();
            foreach (var t in Object.FindObjectsByType<Transform>())
                if (t.name == "Chair" && PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) list.Add(t);
            return list;
        }

        static Transform NearestChair(List<Transform> chairs, Vector3 near, float maxDistance)
        {
            Transform best = null;
            float bestD = maxDistance;
            foreach (var c in chairs)
            {
                // Solo sillas en pie (las caídas del desorden están giradas sobre X).
                if (Vector3.Angle(c.up, Vector3.up) > 5f) continue;
                var d = new Vector2(c.position.x - near.x, c.position.z - near.z).magnitude;
                if (d <= bestD) { bestD = d; best = c; }
            }
            return best;
        }

        // =====================================================================================================
        // Materiales y modelos
        // =====================================================================================================

        struct Mats { public Material skin, robe, cover, pages; }

        static Mats BuildMaterials()
        {
            EdUtil.EnsureFolder(MatFolder);
            return new Mats
            {
                skin = Lit("L01_Figura_Piel", SkinColor),
                robe = Lit("L01_Figura_Ropa", RobeColor),
                cover = Lit("L01_Figura_Libro", CoverColor),
                pages = Lit("L01_Figura_Hojas", PagesColor),
            };
        }

        /// <summary>URP/Lit mate, sin brillo ni reflejos (mismo criterio que los profesores).</summary>
        static Material Lit(string name, Color color)
        {
            string path = MatFolder + "/" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// De pie (2.47 m): piernas finas, bata larga y estrecha, hombros caídos, brazos largos rectos y pegados al cuerpo (no
        /// llegan al suelo ni tienen garras: silueta distinta a la del profesor hostil), cuello demasiado largo y cabeza ovalada
        /// lisa, sin rasgos, ladeada 27°. Mira a +Z (de espaldas al jugador cuando está frente a un estante).
        /// </summary>
        static GameObject BuildStandingPrefab(Mats mats)
        {
            const int Skin = 0, Robe = 1;
            var b = new FlatMesh(2);
            foreach (float s in new[] { -1f, 1f })
            {
                b.Segment(Skin, new Vector3(s * 0.085f, 0.04f, 0f), new Vector3(s * 0.09f, 1.2f, 0f), 0.04f, 0.07f, 6);       // pierna
                b.Box(Skin, new Vector3(s * 0.085f, 0.025f, 0.06f), new Vector3(0.08f, 0.05f, 0.22f), Quaternion.identity); // pie
                b.Segment(Robe, new Vector3(s * 0.2f, 1.9f, 0f), new Vector3(s * 0.235f, 1.38f, 0.01f), 0.055f, 0.045f, 6); // brazo (manga)
                b.Segment(Skin, new Vector3(s * 0.235f, 1.38f, 0.01f), new Vector3(s * 0.24f, 0.88f, 0.03f), 0.035f, 0.03f, 6); // antebrazo
                b.Segment(Skin, new Vector3(s * 0.24f, 0.88f, 0.03f), new Vector3(s * 0.24f, 0.64f, 0.04f), 0.03f, 0.01f, 5);  // mano sin dedos
            }
            b.Segment(Robe, new Vector3(0f, 0.5f, 0f), new Vector3(0f, 1.96f, -0.01f), 0.235f, 0.19f, 8, 0.62f);              // bata
            b.Segment(Robe, new Vector3(-0.21f, 1.9f, -0.01f), new Vector3(0.21f, 1.9f, -0.01f), 0.06f, 0.06f, 6);            // hombros caídos
            b.Segment(Skin, new Vector3(0f, 1.94f, -0.01f), new Vector3(0.025f, 2.2f, 0.03f), 0.042f, 0.036f, 6);            // cuello largo
            b.Ellipsoid(Skin, new Vector3(0.05f, 2.33f, 0.04f), new Vector3(0.105f, 0.155f, 0.12f), Quaternion.Euler(6f, 0f, -27f), 6, 8); // cabeza
            var mesh = SaveMesh("L01_Figura_DePie", b.ToMesh("L01_Figura_DePie"));

            var root = new GameObject("L01_Figura_DePie");
            var body = new GameObject("Cuerpo");
            body.transform.SetParent(root.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            body.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.skin, mats.robe };

            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.22f;
            col.height = 2.45f;
            col.center = new Vector3(0f, 1.225f, 0f);

            var turner = root.AddComponent<UnseenTurner>();
            EdUtil.Set(turner, "triggerDistance", 8f);
            EdUtil.Set(turner, "turnDegreesPerSecond", 35f);
            var mover = root.AddComponent<UnseenMover>();
            EdUtil.Set(mover, "intervalSeconds", new Vector2(20f, 55f));
            EdUtil.Set(mover, "minPlayerDistance", 5f);

            return SavePrefab(root, StandingPrefabPath);
        }

        /// <summary>
        /// Sentada (su cabeza queda a ~2 m: demasiado alta para estar sentada). Torso largo, piernas finas, libro abierto
        /// sostenido frente al pecho con el título de la tapa al revés. La cabeza cuelga de «CuelloPivote», que gira hacia el
        /// jugador cuando no la mira (<see cref="UnseenTurner"/>). Sin colisionador: la silla ya tiene el suyo.
        /// </summary>
        static GameObject BuildSeatedPrefab(Mats mats)
        {
            const int Skin = 0, Robe = 1, Cover = 2, Pages = 3;
            var b = new FlatMesh(4);
            foreach (float s in new[] { -1f, 1f })
            {
                b.Segment(Skin, new Vector3(s * 0.09f, 0.53f, -0.02f), new Vector3(s * 0.095f, 0.55f, 0.52f), 0.075f, 0.06f, 6); // muslo
                b.Segment(Skin, new Vector3(s * 0.095f, 0.55f, 0.52f), new Vector3(s * 0.1f, 0.04f, 0.58f), 0.055f, 0.04f, 6);  // espinilla
                b.Box(Skin, new Vector3(s * 0.1f, 0.025f, 0.64f), new Vector3(0.08f, 0.05f, 0.22f), Quaternion.identity);       // pie
                b.Segment(Robe, new Vector3(s * 0.2f, 1.44f, -0.07f), new Vector3(s * 0.22f, 1.02f, 0.08f), 0.05f, 0.045f, 6);  // brazo
                b.Segment(Skin, new Vector3(s * 0.22f, 1.02f, 0.08f), new Vector3(s * 0.11f, 1.16f, 0.36f), 0.035f, 0.03f, 6); // antebrazo
                b.Segment(Skin, new Vector3(s * 0.11f, 1.16f, 0.36f), new Vector3(s * 0.08f, 1.24f, 0.42f), 0.03f, 0.012f, 5); // mano
            }
            b.Segment(Robe, new Vector3(0f, 0.5f, -0.04f), new Vector3(0f, 1.5f, -0.08f), 0.23f, 0.19f, 8, 0.62f);          // torso con bata
            b.Box(Robe, new Vector3(0f, 0.6f, 0.18f), new Vector3(0.36f, 0.12f, 0.42f), Quaternion.identity);                  // regazo
            b.Segment(Robe, new Vector3(-0.2f, 1.44f, -0.07f), new Vector3(0.2f, 1.44f, -0.07f), 0.06f, 0.06f, 6);           // hombros

            // Libro abierto en V hacia la figura (tapas hacia fuera), inclinado hacia su cara.
            var bookCenter = new Vector3(0f, 1.2f, 0.43f);
            var bookRot = Quaternion.Euler(-35f, 0f, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                var boardRot = bookRot * Quaternion.Euler(0f, s * 15f, 0f);
                b.Box(Cover, bookCenter + boardRot * new Vector3(s * 0.075f, 0f, 0f), new Vector3(0.15f, 0.22f, 0.012f), boardRot);
                b.Box(Pages, bookCenter + boardRot * new Vector3(s * 0.072f, 0f, -0.016f), new Vector3(0.14f, 0.21f, 0.022f), boardRot);
            }
            var bodyMesh = SaveMesh("L01_Figura_Sentada_Cuerpo", b.ToMesh("L01_Figura_Sentada_Cuerpo"));

            var hb = new FlatMesh(1);
            hb.Segment(0, Vector3.zero, new Vector3(0.02f, 0.24f, 0.06f), 0.042f, 0.036f, 6);                                       // cuello
            hb.Ellipsoid(0, new Vector3(0.05f, 0.36f, 0.12f), new Vector3(0.105f, 0.155f, 0.12f), Quaternion.Euler(28f, 0f, -24f), 6, 8); // cabeza
            var headMesh = SaveMesh("L01_Figura_Sentada_Cabeza", hb.ToMesh("L01_Figura_Sentada_Cabeza"));

            var root = new GameObject("L01_Figura_Sentada");
            var body = new GameObject("Cuerpo");
            body.transform.SetParent(root.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            body.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.skin, mats.robe, mats.cover, mats.pages };

            // Título de la tapa, al revés (girado 180° sobre su eje).
            var cover = bookRot * Quaternion.Euler(0f, 15f, 0f);
            var title = new GameObject("TituloAlReves");
            title.transform.SetParent(root.transform, false);
            title.transform.localPosition = bookCenter + cover * new Vector3(0.075f, 0f, 0.008f);
            title.transform.localRotation = cover * Quaternion.Euler(0f, 0f, 180f);
            KitBuilder.Text(title.transform, "REGLAMENTO", 0.018f, new Color(0.75f, 0.66f, 0.45f), Vector3.zero);

            var pivot = new GameObject("CuelloPivote");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.5f, -0.08f);
            var head = new GameObject("Cabeza");
            head.transform.SetParent(pivot.transform, false);
            head.AddComponent<MeshFilter>().sharedMesh = headMesh;
            head.AddComponent<MeshRenderer>().sharedMaterial = mats.skin;
            var turner = pivot.AddComponent<UnseenTurner>();
            EdUtil.Set(turner, "triggerDistance", 7f);
            EdUtil.Set(turner, "turnDegreesPerSecond", 50f);

            return SavePrefab(root, SeatedPrefabPath);
        }

        static Mesh SaveMesh(string name, Mesh built)
        {
            EdUtil.EnsureFolder(ModelFolder);
            string path = ModelFolder + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(built, path);
                return built;
            }
            existing.Clear();
            EditorUtility.CopySerialized(built, existing);
            existing.name = name;
            Object.DestroyImmediate(built);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static GameObject SavePrefab(GameObject root, string path)
        {
            EdUtil.EnsureFolder(PrefabFolder);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponent<TextMesh>() != null) { r.shadowCastingMode = ShadowCastingMode.Off; continue; }
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Report.Add("Prefab: " + path);
            return prefab;
        }

        /// <summary>Malla de caras planas (cada triángulo con su propia normal), con una submalla por material.</summary>
        class FlatMesh
        {
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<int>[] tris;

            public FlatMesh(int subMeshes)
            {
                tris = new List<int>[subMeshes];
                for (int i = 0; i < subMeshes; i++) tris[i] = new List<int>();
            }

            /// <summary>Triángulo orientado hacia fuera de <paramref name="inside"/> (Unity: horario visto de frente).</summary>
            void Tri(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f) { (b, c) = (c, b); n = -n; }
                n.Normalize();
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                normals.Add(n); normals.Add(n); normals.Add(n);
                tris[sub].Add(i); tris[sub].Add(i + 1); tris[sub].Add(i + 2);
            }

            /// <summary>Prisma cónico de <paramref name="sides"/> lados entre dos puntos; squash aplana la sección (pecho/espalda).</summary>
            public void Segment(int sub, Vector3 from, Vector3 to, float rFrom, float rTo, int sides, float squash = 1f)
            {
                var axis = (to - from).normalized;
                var reference = Mathf.Abs(Vector3.Dot(axis, Vector3.forward)) > 0.9f ? Vector3.up : Vector3.forward;
                var u = Vector3.Cross(axis, reference).normalized;
                var v = Vector3.Cross(u, axis).normalized;
                if (Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.7f) { u = Vector3.right; v = Vector3.Cross(u, axis).normalized; if (Vector3.Dot(v, Vector3.forward) < 0f) v = -v; }

                var ringA = new Vector3[sides];
                var ringB = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float ang = (i + 0.5f) / sides * Mathf.PI * 2f;
                    var dir = u * Mathf.Cos(ang) + v * Mathf.Sin(ang) * squash;
                    ringA[i] = from + dir * rFrom;
                    ringB[i] = to + dir * rTo;
                }
                var mid = (from + to) * 0.5f;
                // Punto "interior" de una cara lateral: su centro proyectado sobre el eje (robusto en prismas largos y finos).
                Vector3 OnAxis(Vector3 p) => from + axis * Vector3.Dot(p - from, axis);
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    Tri(sub, ringA[i], ringB[i], ringB[j], OnAxis((ringA[i] + ringB[i] + ringB[j]) / 3f));
                    Tri(sub, ringA[i], ringB[j], ringA[j], OnAxis((ringA[i] + ringB[j] + ringA[j]) / 3f));
                    Tri(sub, from, ringA[i], ringA[j], mid);
                    Tri(sub, to, ringB[j], ringB[i], mid);
                }
            }

            public void Ellipsoid(int sub, Vector3 center, Vector3 radii, Quaternion rot, int lat, int lon)
            {
                Vector3 P(int la, int lo)
                {
                    float theta = la / (float)lat * Mathf.PI;          // 0 arriba, PI abajo
                    float phi = lo / (float)lon * Mathf.PI * 2f;
                    var unit = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    return center + rot * Vector3.Scale(unit, radii);
                }
                for (int la = 0; la < lat; la++)
                    for (int lo = 0; lo < lon; lo++)
                    {
                        var a = P(la, lo); var b = P(la, lo + 1); var c = P(la + 1, lo + 1); var d = P(la + 1, lo);
                        Tri(sub, a, b, c, center);
                        Tri(sub, a, c, d, center);
                    }
            }

            public void Box(int sub, Vector3 center, Vector3 size, Quaternion rot)
            {
                var h = size * 0.5f;
                Vector3 C(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
                var c = new[] { C(-1, -1, -1), C(1, -1, -1), C(1, 1, -1), C(-1, 1, -1), C(-1, -1, 1), C(1, -1, 1), C(1, 1, 1), C(-1, 1, 1) };
                int[,] faces = { { 0, 1, 2, 3 }, { 5, 4, 7, 6 }, { 4, 0, 3, 7 }, { 1, 5, 6, 2 }, { 3, 2, 6, 7 }, { 4, 5, 1, 0 } };
                for (int f = 0; f < 6; f++)
                {
                    Tri(sub, c[faces[f, 0]], c[faces[f, 1]], c[faces[f, 2]], center);
                    Tri(sub, c[faces[f, 0]], c[faces[f, 2]], c[faces[f, 3]], center);
                }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(verts);
                m.SetNormals(normals);
                m.subMeshCount = tris.Length;
                for (int i = 0; i < tris.Length; i++) m.SetTriangles(tris[i], i);
                m.RecalculateBounds();
                return m;
            }
        }

        // =====================================================================================================
        // Capturas con 3, 6 y 8 figuras
        // =====================================================================================================

        static readonly (string name, Vector3 pos, Vector3 target)[] Views =
        {
            ("panoramica_oeste", new Vector3(1.5f, 2.9f, 1.0f), new Vector3(20f, 0.8f, 16f)),
            ("panoramica_este", new Vector3(34.5f, 2.9f, 21.0f), new Vector3(10f, 0.8f, 9f)),
            ("estanterias", new Vector3(18.5f, 2.4f, 12.8f), new Vector3(6f, 1.2f, 14.5f)),
            ("mesas_centrales", new Vector3(23.1f, 2.4f, 11.5f), new Vector3(23.1f, 1.0f, 20f)),
        };

        static void Shots()
        {
            Report.Clear();
            Report.Add("== Aula 0: capturas de las figuras de la biblioteca ==");
            try
            {
                if (!OpenLibrary()) { WriteReport(ShotsReportFile); return; }
                var spawner = Object.FindAnyObjectByType<LibraryFigureSpawner>(FindObjectsInactive.Include);
                if (spawner == null)
                {
                    Report.Add("FALLA: la escena no tiene _LibraryFigures. Ejecuta antes «Aula 0 > Biblioteca: colocar figuras».");
                    WriteReport(ShotsReportFile);
                    return;
                }
                Directory.CreateDirectory(ShotsFolder);
                Physics.SyncTransforms();
                var valid = spawner.ValidAnchors(LibraryFigureSpawner.DoorCenters());
                Report.Add($"Puntos válidos: {valid.Count}.");
                WarmShaders(new List<FigureAnchor>(spawner.Anchors));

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

                List<FigureAnchor> chosen = null;
                foreach (int count in new[] { 3, 6, 8 })
                {
                    SetAll(spawner, false);
                    chosen = LibraryFigureSpawner.Choose(valid, count, new System.Random(1234 + count));
                    foreach (var a in chosen) a.Figure.SetActive(true);
                    Report.Add($"{count} figuras: {string.Join(", ", chosen.ConvertAll(a => a.name))}");
                    foreach (var v in Views) Render(cam, rt, tex, v.pos, v.target, $"{count}_figuras_{v.name}");
                }

                // De cerca: todas las de la última tanda (8). De pie, desde atrás (como las ve el jugador); sentadas, desde la mesa.
                if (chosen != null)
                    foreach (var a in chosen)
                    {
                        var t = a.transform;
                        bool standing = a.Kind == FigureAnchor.Pose.Standing;
                        var pos = t.position + (standing ? -t.forward * 2.6f : t.forward * 2.2f) + Vector3.up * 1.6f;
                        var target = t.position + Vector3.up * (standing ? 1.5f : 1.3f);
                        Render(cam, rt, tex, pos, target, "cerca_" + a.name);
                    }

                RenderTexture.active = null;
                cam.targetTexture = null;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                Report.Add("Capturas en " + ShotsFolder);
            }
            catch (System.Exception e)
            {
                Report.Add("FALLA: excepción: " + e);
                Debug.LogException(e);
            }
            // Se reabre la escena para descartar los cambios de las capturas (figuras activadas).
            EditorSceneManager.OpenScene(Level01Builder.ScenePath, OpenSceneMode.Single);
            WriteReport(ShotsReportFile);
        }

        // =====================================================================================================
        // Precompilación de variantes de shader
        // =====================================================================================================

        /// <summary>
        /// En el editor, la primera vez que hace falta una variante de shader nueva Unity la compila en segundo plano y,
        /// mientras tanto, dibuja el objeto con un shader provisional CIAN PLANO. Con los materiales nuevos de las figuras eso
        /// pasaba al encender la linterna por primera vez (foco con sombras suaves y cookie: variante nueva de URP/Lit).
        /// Aquí se renderiza cada figura con y sin una luz igual a la linterna, con la compilación asíncrona desactivada, para
        /// que esas variantes queden en la caché de shaders antes de jugar. En una build no existe el shader provisional.
        /// </summary>
        static void WarmShaders(List<FigureAnchor> anchors)
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(EdUtil.Root + "/Prefabs/Player/Player.prefab");
            var source = player != null ? player.GetComponentInChildren<Light>(true) : null;

            var camGo = new GameObject("TempWarmCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var lightGo = new GameObject("TempWarmFlashlight");
            lightGo.transform.SetParent(camGo.transform, false);
            var spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            if (source != null)
            {
                spot.color = source.color;
                spot.intensity = source.intensity;
                spot.range = source.range;
                spot.spotAngle = source.spotAngle;
                spot.innerSpotAngle = source.innerSpotAngle;
                spot.cookie = source.cookie;
                spot.shadows = source.shadows;
            }
            else
            {
                spot.color = LibraryLookGuard.FlashlightColor;
                spot.intensity = 9f;
                spot.range = 14f;
                spot.spotAngle = 58f;
                spot.shadows = LightShadows.Soft;
            }

            var rt = new RenderTexture(320, 180, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            bool async = ShaderUtil.allowAsyncCompilation;
            int rendered = 0;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                foreach (var a in anchors)
                {
                    if (a == null || a.Figure == null) continue;
                    a.Figure.SetActive(true);
                    var t = a.transform;
                    var pos = t.position + t.forward * 2.5f + Vector3.up * 1.6f;
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(t.position + Vector3.up * 1.3f - pos));
                    foreach (bool lit in new[] { false, true })
                    {
                        spot.enabled = lit;
                        cam.Render();
                    }
                    a.Figure.SetActive(false);
                    rendered++;
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                cam.targetTexture = null;
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(rt);
            }
            Report.Add($"Variantes de shader precompiladas con {rendered} figuras (con y sin luz de linterna){(source == null ? "; AVISO: no se encontró la luz del prefab del jugador, se usó una aproximada" : "")}.");
        }

        static void SetAll(LibraryFigureSpawner spawner, bool active)
        {
            foreach (var a in spawner.Anchors)
                if (a != null && a.Figure != null) a.Figure.SetActive(active);
        }

        static void Render(Camera cam, RenderTexture rt, Texture2D tex, Vector3 pos, Vector3 target, string name)
        {
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(target - pos);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(ShotsFolder, name + ".png"), tex.EncodeToPNG());
        }

        static void WriteReport() => WriteReport(ReportFile);

        static void WriteReport(string file)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, string.Join("\n", Report) + "\n", new UTF8Encoding(false));
            }
            catch (System.Exception e) { Debug.LogException(e); }
            Debug.Log("[Figuras biblioteca]\n" + string.Join("\n", Report));
        }
    }
}
