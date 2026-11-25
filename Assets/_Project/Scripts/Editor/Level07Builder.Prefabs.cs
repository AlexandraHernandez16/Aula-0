using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Aula0.AI;
using Aula0.Interaction;
using Aula0.Inventory;
using Aula0.Levels;
using Aula0.UI;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Nivel 7 — prefabs propios (Prefabs/Level07): autos, palmeras, luminarias, firmas y los guardias (hostil e inofensivo).
    /// </summary>
    public static partial class Level07Builder
    {
        class CarKind
        {
            public string name;
            public CarSpec spec;
            public GameObject prefab;
            public Mesh mesh, noWheels, cut;
            public float cutZ;
        }

        static readonly Dictionary<string, CarKind> Cars = new Dictionary<string, CarKind>();
        static GameObject palmA, palmB, palmC, roadLampSingle, roadLampDouble, pathLamp, guardHostile, guardHarmless, suvHidePrefab, sedanDoorPrefab;
        static readonly GameObject[] Firmas = new GameObject[4];
        static Mesh coneHead, coneFlash;

        static GameObject SavePrefab(GameObject root, string name)
        {
            EdUtil.EnsureFolder(PrefabFolder);
            root.name = name;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject Renderable(Transform parent, string name, Mesh mesh, params Material[] mats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            return go;
        }

        static BoxCollider AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.center = center;
            bc.size = size;
            return bc;
        }

        static Material[] CarMaterials(string paint)
        {
            return new[] { M("M_L07_Paint_" + paint), M("M_L07_CarGlass"), M("M_L07_CarTrim"), M("M_L07_Tire"), M("M_L07_Rim"), M("M_L07_HeadOff"), M("M_L07_TailOff"), M("M_L07_Plate"), M("M_L07_Void") };
        }

        static void BuildPrefabs()
        {
            coneHead = ConeMesh("L07_Cone_Headlight", 11f, 0.09f, 2.3f);
            coneFlash = ConeMesh("L07_Cone_Flashlight", 7.5f, 0.04f, 1.7f);

            foreach (var spec in new[] { Sedan(), Hatch(), Suv(), Van() })
            {
                var kind = new CarKind { name = spec.name, spec = spec };
                kind.mesh = CarMesh(spec, spec.name);
                kind.noWheels = CarMesh(spec, spec.name + "_SinRuedas", false);
                kind.cutZ = spec.name == "Van" ? 0.4f : spec.name == "SUV" ? 0.1f : -0.1f;
                kind.cut = CarMesh(spec, spec.name + "_Cortado", true, kind.cutZ);
                kind.prefab = CarPrefab(spec, kind.mesh, "L07_Car_" + spec.name);
                Cars[spec.name] = kind;
            }
            suvHidePrefab = CarPrefab(Cars["SUV"].spec, Cars["SUV"].mesh, "L07_Car_SUV_Escondite", hide: true);
            sedanDoorPrefab = CarPrefab(Cars["Sedan"].spec, Cars["Sedan"].mesh, "L07_Car_Sedan_PuertaAbierta", doorOpen: true);

            palmA = PalmPrefab("L07_Palm_A", PalmMesh("L07_Palm_A", 11.5f, 0.6f, 11));
            palmB = PalmPrefab("L07_Palm_B", PalmMesh("L07_Palm_B", 9f, -0.9f, 12));
            palmC = PalmPrefab("L07_Palm_C", PalmMesh("L07_Palm_C", 13.5f, 1.3f, 13));

            // Luminarias como las de la UTEZ: postes LED de cabeza plana en las calles y faroles de globo en plazas y alamedas.
            var roadSingle = LedLampMesh("L07_RoadLamp_Single", false, 9f);
            var roadDouble = LedLampMesh("L07_RoadLamp_Double", true, 9f);
            var path = GlobeLampMesh("L07_PathLamp", 3.55f);
            var roadMats = new[] { M("M_L07_PoleWhite"), M("M_L07_Pole"), M("M_L07_SodiumLens") };
            roadLampSingle = LampPrefab("L07_RoadLamp_Single", roadSingle, roadMats, 0.24f,
                LampMarker.Kind.Road, new[] { new Vector3(0f, 9.1f, 2.05f) }, StreetLed, 2.6f, 7f, M("M_L07_SodiumLens"), M("M_L07_SodiumLensOff"));
            roadLampDouble = LampPrefab("L07_RoadLamp_Double", roadDouble, roadMats, 0.24f,
                LampMarker.Kind.Road, new[] { new Vector3(0f, 9.1f, 2.05f), new Vector3(0f, 9.1f, -2.05f) }, StreetLed, 2.6f, 7f, M("M_L07_SodiumLens"), M("M_L07_SodiumLensOff"));
            pathLamp = LampPrefab("L07_PathLamp", path, new[] { M("M_L07_PoleWhite"), M("M_L07_PathCap"), M("M_L07_PathGlobe") }, 0.16f,
                LampMarker.Kind.Path, new[] { new Vector3(0f, 3.55f, 0f) }, GlobeWhite, 1.5f, 5f, M("M_L07_PathGlobe"), M("M_L07_PathGlobeOff"));

            for (int i = 0; i < 4; i++) Firmas[i] = SignaturePrefab(i);

            guardHostile = GuardPrefab(true);
            guardHarmless = GuardPrefab(false);
            Report.Add("Prefabs del Nivel 7: 4 tipos de vehículo (+ sin ruedas, cortados, camioneta escondite y sedán con la puerta abierta), 3 palmeras, 3 luminarias, 4 firmas, guardia hostil e inofensivo.");
            BuildCampusPrefabs();
        }

        // ---------- Autos ----------
        /// <summary>Altura (local) del borde superior de la carrocería baja en esa z (para apoyar una firma en el cofre).</summary>
        static float TopY(CarSpec s, float z)
        {
            float best = 0f;
            for (int i = 0; i < s.lower.Length; i++)
            {
                Vector2 a = s.lower[i], b = s.lower[(i + 1) % s.lower.Length];
                if (z < Mathf.Min(a.x, b.x) || z > Mathf.Max(a.x, b.x) || Mathf.Abs(b.x - a.x) < 0.0001f) continue;
                best = Mathf.Max(best, Mathf.Lerp(a.y, b.y, (z - a.x) / (b.x - a.x)));
            }
            return best;
        }

        static GameObject CarPrefab(CarSpec s, Mesh mesh, string prefabName, bool hide = false, bool doorOpen = false)
        {
            var root = new GameObject(prefabName);
            var body = Renderable(root.transform, "Body", mesh, CarMaterials(doorOpen ? "Blue" : "White"));
            body.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;

            // Dos cajas: carrocería baja (del suelo al cofre, así nadie camina por debajo) y cabina. El cofre queda libre para
            // poder recoger una firma apoyada en él.
            AddBox(root, new Vector3(0f, s.hoodY * 0.5f, (s.frontZ + s.rearZ) * 0.5f), new Vector3(s.halfWidth * 2f, s.hoodY, s.Length));
            float cabFront = float.MinValue, cabRear = float.MaxValue;
            foreach (var p in s.cabin) { cabFront = Mathf.Max(cabFront, p.x); cabRear = Mathf.Min(cabRear, p.x); }
            AddBox(root, new Vector3(0f, (s.hoodY + s.RoofY) * 0.5f, (cabFront + cabRear) * 0.5f), new Vector3(s.cabinHalfBelt * 2f, s.RoofY - s.hoodY, cabFront - cabRear));

            var front = new GameObject("Front");
            front.transform.SetParent(root.transform, false);
            front.transform.localPosition = new Vector3(0f, s.headY, s.frontZ + 0.05f);

            // Haz de los faros: dos conos, halos y una luz real que ilumina la ruta (se activa en la secuencia de salida).
            var beam = new GameObject("Beam");
            beam.transform.SetParent(root.transform, false);
            var halos = new List<(Vector3, float, float, Color)>();
            foreach (float sx in new[] { -1f, 1f })
            {
                Vector3 lp = new Vector3(sx * (s.halfWidth - 0.24f), s.headY, s.frontZ + 0.03f);
                var cone = Renderable(beam.transform, "Cone", coneHead, M("M_L07_BeamHead"));
                cone.transform.localPosition = lp;
                cone.transform.localRotation = Quaternion.Euler(7f, sx * 4f, 0f);
                var mr = cone.GetComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = LightProbeUsage.Off;
                halos.Add((lp + new Vector3(0, 0, 0.08f), 0.65f, 0.018f, new Color(1f, 0.93f, 0.8f, 0.28f)));
            }
            var haloGo = Renderable(beam.transform, "Halos", HaloMesh("L07_Halos_Car_" + s.name, halos), M("M_L07_HaloCar"));
            var hmr = haloGo.GetComponent<MeshRenderer>();
            hmr.shadowCastingMode = ShadowCastingMode.Off; hmr.receiveShadows = false; hmr.lightProbeUsage = LightProbeUsage.Off;
            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(beam.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, s.headY + 0.1f, s.frontZ + 0.2f);
            lightGo.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Spot; l.color = new Color(1f, 0.92f, 0.78f); l.intensity = 1.6f; l.range = 15f; l.spotAngle = 58f; l.innerSpotAngle = 26f;
            l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
            beam.SetActive(false);

            var cl = root.AddComponent<CarLights>();
            EdUtil.Set(cl, "body", body.GetComponent<MeshRenderer>());
            EdUtil.Set(cl, "headlightSlot", SubHead);
            EdUtil.Set(cl, "taillightSlot", SubTail);
            EdUtil.Set(cl, "headlightOn", M("M_L07_HeadOn"));
            EdUtil.Set(cl, "headlightOff", M("M_L07_HeadOff"));
            EdUtil.Set(cl, "taillightOn", M("M_L07_TailOn"));
            EdUtil.Set(cl, "taillightOff", M("M_L07_TailOff"));
            EdUtil.Set(cl, "beam", beam);
            EdUtil.Set(cl, "front", front.transform);

            // Punto de apoyo para una firma: sobre el cofre, un poco descentrado, siguiendo la pendiente.
            float hz = s.frontZ - 0.95f;
            float y0 = TopY(s, hz - 0.2f), y1 = TopY(s, hz + 0.2f);
            var anchor = new GameObject("Anchor_Cofre");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = new Vector3(0.12f, TopY(s, hz) + 0.006f, hz);
            anchor.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(y1 - y0, 0.4f) * Mathf.Rad2Deg, 0f, 0f);
            EdUtil.Set(anchor.AddComponent<SignatureAnchor>(), "label", "Cofre de un auto");

            if (hide)
            {
                // ParkingWorld orienta estos puntos hacia el pasillo cada vez que recicla la camioneta.
                var hp = new GameObject("HidePoint");
                hp.transform.SetParent(root.transform, false);
                hp.transform.localPosition = new Vector3(0f, 0.04f, 0.9f);
                var ep = new GameObject("ExitPoint");
                ep.transform.SetParent(root.transform, false);
                ep.transform.localPosition = new Vector3(0f, 0.05f, s.Length * 0.5f + 0.8f);
                var spot = root.AddComponent<HideSpot>();
                EdUtil.Set(spot, "prompt", "Esconderse bajo la camioneta");
                EdUtil.Set(spot, "hidePoint", hp.transform);
                EdUtil.Set(spot, "exitPoint", ep.transform);
                EdUtil.Set(spot, "cameraHeight", 0.27f);
                EdUtil.Set(spot, "lookRange", 55f);
            }
            if (doorOpen) OpenDoor(root.transform, s);
            return SavePrefab(root, prefabName);
        }

        // ---------- Palmeras y luminarias ----------
        static GameObject PalmPrefab(string name, Mesh mesh)
        {
            var root = new GameObject(name);
            var r = Renderable(root.transform, "Palm", mesh, M("M_L07_Bark"), M("M_L07_Frond"), M("M_L07_DryFrond"), M("M_L07_Whitewash"));
            r.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
            AddBox(root, new Vector3(0f, 1.5f, 0f), new Vector3(0.55f, 3f, 0.55f));
            return SavePrefab(root, name);
        }

        static GameObject LampPrefab(string name, Mesh mesh, Material[] mats, float poleWidth, LampMarker.Kind kind, Vector3[] heads, Color color, float haloSize, float pool, Material litLens, Material unlitLens)
        {
            var root = new GameObject(name);
            var r = Renderable(root.transform, "Lamp", mesh, mats);
            r.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
            AddBox(root, new Vector3(0f, 1.5f, 0f), new Vector3(poleWidth + 0.1f, 3f, poleWidth + 0.1f));
            // Sin luz propia: ParkingWorld asigna luces en tiempo real solo a las luminarias cercanas.
            var marker = root.AddComponent<LampMarker>();
            marker.kind = kind;
            marker.heads = heads;
            marker.color = color;
            marker.haloSize = haloSize;
            marker.poolRadius = pool;
            marker.lens = r.GetComponent<MeshRenderer>();
            marker.lensSlot = 2;
            marker.litLens = litLens;
            marker.unlitLens = unlitLens;
            return SavePrefab(root, name);
        }

        // ---------- Firmas ----------
        static GameObject SignaturePrefab(int i)
        {
            string name = "Item_FirmaEst" + (i + 1);
            var root = new GameObject(name);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Sheet";
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            quad.transform.localPosition = new Vector3(0f, 0.003f, 0f);
            quad.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(0.21f, 0.297f, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialFactory.Get(i % 2 == 0 ? "M_SignatureA" : "M_SignatureB");
            mr.shadowCastingMode = ShadowCastingMode.Off;
            AddBox(root, new Vector3(0f, 0.025f, 0f), new Vector3(0.26f, 0.05f, 0.34f));
            var pick = root.AddComponent<PickupItem>();
            EdUtil.Set(pick, "item", firmaItems[i]);
            EdUtil.Set(pick, "prompt", "Recoger firma");
            var reveal = root.AddComponent<CameraRevealable>();
            EdUtil.Set(reveal, "auraMaterial", MaterialFactory.Get("M_CameraAura"));
            EdUtil.Set(reveal, "auraSize", 0.6f);
            EdUtil.Set(reveal, "maxDistance", 110f); // la cámara es la brújula: se ve desde lejos a través de la niebla
            return SavePrefab(root, name);
        }

        // ---------- Guardia corrompido ----------
        static Transform Pivot(Transform parent, string name, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            return go.transform;
        }

        static GameObject Part(Transform parent, string name, Material mat, Action<MB> build, bool shadows = true)
        {
            var mb = new MB(1);
            build(mb);
            var mesh = SaveMesh(mb.ToMesh("L07_Guard_" + name));
            var go = Renderable(parent, name, mesh, mat);
            if (!shadows) go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static GameObject GuardPrefab(bool hostile)
        {
            string prefabName = hostile ? "L07_Guard_Corrupted" : "L07_Guard_Harmless";
            var root = new GameObject(prefabName);
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f; agent.height = 2.3f; agent.speed = 1.6f; agent.acceleration = 10f; agent.angularSpeed = 240f;
            agent.stoppingDistance = 0.1f; agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var v = visual.transform;
            Material shirt = M("M_L07_GuardShirt"), pants = M("M_L07_GuardPants"), skin = M("M_L07_GuardSkin"), black = M("M_L07_GuardBlack");
            Material badge = M("M_L07_GuardBadge"), patch = M("M_L07_GuardPatch"), rot = M("M_L07_GuardRot");

            var hips = Pivot(v, "Hips", new Vector3(0f, 1.12f, 0f));
            Part(hips, "Belt", black, mb => { mb.Box(0, new Vector3(0, 0, 0), new Vector3(0.42f, 0.12f, 0.26f)); mb.Box(0, new Vector3(-0.23f, -0.1f, 0.02f), new Vector3(0.07f, 0.18f, 0.1f)); });
            Part(hips, "Buckle", badge, mb => mb.Box(0, new Vector3(0, 0, 0.135f), new Vector3(0.07f, 0.05f, 0.01f)));
            Part(hips, "Radio", black, mb => { mb.Box(0, new Vector3(0.2f, -0.01f, -0.13f), new Vector3(0.08f, 0.14f, 0.05f)); mb.Cylinder(0, new Vector3(0.22f, 0.06f, -0.13f), new Vector3(0.22f, 0.24f, -0.13f), 0.008f, 0.006f, 5); });
            var led = Part(hips, "RadioLed", M("M_L07_GuardLed"), mb => mb.Box(0, new Vector3(0.2f, 0.05f, -0.105f), new Vector3(0.015f, 0.015f, 0.006f)), false);

            Transform LegChain(float side, out Transform shin)
            {
                var leg = Pivot(hips, side < 0 ? "LegL" : "LegR", new Vector3(side * 0.11f, -0.04f, 0f));
                Part(leg, "Thigh" + (side < 0 ? "L" : "R"), pants, mb => mb.Taper(0, new Vector3(0, -0.56f, 0), 0.13f, 0.14f, 0.17f, 0.18f, 0.56f, Quaternion.identity));
                shin = Pivot(leg, side < 0 ? "ShinL" : "ShinR", new Vector3(0f, -0.56f, 0f));
                Part(shin, "Shin" + (side < 0 ? "L" : "R"), pants, mb => mb.Taper(0, new Vector3(0, -0.48f, 0), 0.1f, 0.11f, 0.13f, 0.14f, 0.48f, Quaternion.identity));
                Part(shin, "Boot" + (side < 0 ? "L" : "R"), black, mb => mb.Box(0, new Vector3(0, -0.46f, 0.05f), new Vector3(0.13f, 0.1f, 0.29f)));
                return leg;
            }
            var legL = LegChain(-1f, out var shinL);
            var legR = LegChain(1f, out var shinR);

            var torso = Pivot(hips, "Torso", new Vector3(0f, 0.06f, 0f));
            Part(torso, "Chest", shirt, mb =>
            {
                mb.Taper(0, Vector3.zero, 0.36f, 0.22f, 0.52f, 0.26f, 0.7f, Quaternion.identity);
                mb.Box(0, new Vector3(0.03f, 0.71f, 0f), new Vector3(0.3f, 0.06f, 0.2f), Quaternion.Euler(0, 0, -6f)); // hombros desparejos
                mb.Box(0, new Vector3(0.04f, 0.56f, -0.13f), new Vector3(0.4f, 0.28f, 0.16f), Quaternion.Euler(-22f, 0, 8f));  // joroba
            });
            Part(torso, "Badge", badge, mb => mb.Box(0, new Vector3(-0.12f, 0.5f, 0.135f), new Vector3(0.07f, 0.08f, 0.012f)));
            Part(torso, "Patches", patch, mb => { mb.Box(0, new Vector3(-0.27f, 0.6f, 0f), new Vector3(0.04f, 0.1f, 0.09f)); mb.Box(0, new Vector3(0.27f, 0.6f, 0f), new Vector3(0.04f, 0.1f, 0.09f)); mb.Box(0, new Vector3(0.12f, 0.48f, 0.134f), new Vector3(0.1f, 0.025f, 0.01f)); });
            Part(torso, "Rot", rot, mb =>
            {
                // Manchas negras brillantes: el uniforme se está pudriendo desde dentro.
                mb.Box(0, new Vector3(0.08f, 0.25f, 0.125f), new Vector3(0.14f, 0.18f, 0.01f), Quaternion.Euler(0, 0, 18f));
                mb.Box(0, new Vector3(-0.15f, 0.12f, 0.115f), new Vector3(0.08f, 0.09f, 0.01f));
                mb.Box(0, new Vector3(0.2f, 0.55f, -0.13f), new Vector3(0.12f, 0.2f, 0.01f));
                mb.Box(0, new Vector3(-0.05f, 0.4f, -0.125f), new Vector3(0.1f, 0.12f, 0.01f));
            });

            Transform ArmChain(float side, out Transform fore, bool flashlightHand)
            {
                string sfx = side < 0 ? "L" : "R";
                var arm = Pivot(torso, "Arm" + sfx, new Vector3(side * 0.29f, side < 0 ? 0.68f : 0.64f, 0f));
                Part(arm, "UpperArm" + sfx, shirt, mb => mb.Taper(0, new Vector3(0, -0.52f, 0), 0.08f, 0.08f, 0.115f, 0.115f, 0.52f, Quaternion.identity));
                fore = Pivot(arm, "ForeArm" + sfx, new Vector3(0f, -0.52f, 0f));
                Part(fore, "Sleeve" + sfx, shirt, mb => mb.Taper(0, new Vector3(0, -0.12f, 0), 0.09f, 0.09f, 0.085f, 0.085f, 0.12f, Quaternion.identity));
                Part(fore, "ForeArmSkin" + sfx, skin, mb =>
                {
                    mb.Taper(0, new Vector3(0, -0.68f, 0), 0.045f, 0.045f, 0.065f, 0.065f, 0.58f, Quaternion.identity);
                    mb.Box(0, new Vector3(0, -0.74f, 0f), new Vector3(0.085f, 0.12f, 0.04f));
                    if (!flashlightHand)
                        for (int f = 0; f < 4; f++)
                        {
                            float fx = -0.03f + f * 0.02f;
                            mb.Box(0, new Vector3(fx, -0.9f - (f % 2) * 0.02f, 0.01f + f * 0.004f), new Vector3(0.016f, 0.24f, 0.016f), Quaternion.Euler(-8f - f * 3f, 0, 0));
                        }
                });
                return arm;
            }
            var armL = ArmChain(-1f, out var foreL, false);
            var armR = ArmChain(1f, out var foreR, true);

            // Linterna en la mano derecha, apuntando hacia adelante y abajo.
            var flash = Pivot(foreR, "Flashlight", new Vector3(0f, -0.78f, 0.04f));
            flash.localRotation = Quaternion.Euler(40f, 0f, 0f);
            Part(flash, "FlashBody", black, mb => mb.Cylinder(0, new Vector3(0, 0, -0.1f), new Vector3(0, 0, 0.14f), 0.024f, 0.034f, 8));
            var lens = Part(flash, "FlashLens", M("M_L07_GuardLens"), mb => mb.Cylinder(0, new Vector3(0, 0, 0.14f), new Vector3(0, 0, 0.15f), 0.033f, 0.033f, 8), false);
            var spot = new GameObject("Spot");
            spot.transform.SetParent(flash, false);
            spot.transform.localPosition = new Vector3(0f, 0f, 0.16f);
            var sl = spot.AddComponent<Light>();
            sl.type = LightType.Spot; sl.color = new Color(1f, 0.88f, 0.68f); sl.intensity = hostile ? 7f : 6f; sl.range = 14f; sl.spotAngle = 44f; sl.innerSpotAngle = 18f;
            sl.shadows = LightShadows.None; sl.lightmapBakeType = LightmapBakeType.Realtime;
            var beamGo = Renderable(flash, "Beam", coneFlash, M("M_L07_BeamFlashlight"));
            beamGo.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            var bmr = beamGo.GetComponent<MeshRenderer>();
            bmr.shadowCastingMode = ShadowCastingMode.Off; bmr.receiveShadows = false; bmr.lightProbeUsage = LightProbeUsage.Off;

            var neck = Pivot(torso, "Neck", new Vector3(0f, 0.7f, 0.03f));
            Part(neck, "NeckMesh", skin, mb => mb.Taper(0, Vector3.zero, 0.075f, 0.075f, 0.06f, 0.06f, 0.38f, Quaternion.identity));
            var head = Pivot(neck, "Head", new Vector3(0f, 0.36f, 0f));
            Part(head, "Skull", skin, mb => { mb.Taper(0, Vector3.zero, 0.15f, 0.18f, 0.17f, 0.2f, 0.27f, Quaternion.identity); mb.Box(0, new Vector3(0, 0.02f, 0.06f), new Vector3(0.13f, 0.06f, 0.1f)); });
            Part(head, "Cap", shirt, mb => mb.Taper(0, new Vector3(0, 0.22f, 0), 0.2f, 0.23f, 0.18f, 0.21f, 0.1f, Quaternion.identity));
            Part(head, "Brim", black, mb => mb.Box(0, new Vector3(0, 0.225f, 0.15f), new Vector3(0.2f, 0.016f, 0.12f), Quaternion.Euler(-10f, 0, 0)));
            Part(head, "CapBadge", badge, mb => mb.Box(0, new Vector3(0, 0.285f, 0.113f), new Vector3(0.04f, 0.04f, 0.01f)));
            Part(head, "Mouth", rot, mb => { mb.Box(0, new Vector3(0, 0.08f, 0.101f), new Vector3(0.022f, 0.16f, 0.01f)); mb.Box(0, new Vector3(0.02f, 0.03f, 0.1f), new Vector3(0.09f, 0.012f, 0.01f), Quaternion.Euler(0, 0, -20f)); });
            Part(head, "Eyes", M("M_L07_GuardEye"), mb => { mb.Box(0, new Vector3(-0.045f, 0.17f, 0.1f), new Vector3(0.012f, 0.012f, 0.006f)); mb.Box(0, new Vector3(0.05f, 0.165f, 0.1f), new Vector3(0.01f, 0.01f, 0.006f)); }, false);

            // Mira desde 2 m (la cabeza cuelga por delante del pecho): agachado tras un auto, el jugador queda cubierto.
            var eyes = Pivot(root.transform, "Eyes", new Vector3(0f, 2.0f, 0.25f));

            var radioSrc = hips.gameObject.AddComponent<AudioSource>();
            radioSrc.playOnAwake = false; radioSrc.spatialBlend = 1f; radioSrc.rolloffMode = AudioRolloffMode.Linear;
            radioSrc.minDistance = 3f; radioSrc.maxDistance = 70f; radioSrc.dopplerLevel = 0f;

            var gv = visual.AddComponent<GuardVisual>();
            EdUtil.Set(gv, "hips", hips); EdUtil.Set(gv, "torso", torso); EdUtil.Set(gv, "neck", neck); EdUtil.Set(gv, "head", head);
            EdUtil.Set(gv, "armL", armL); EdUtil.Set(gv, "armR", armR); EdUtil.Set(gv, "foreArmL", foreL); EdUtil.Set(gv, "foreArmR", foreR);
            EdUtil.Set(gv, "legL", legL); EdUtil.Set(gv, "legR", legR); EdUtil.Set(gv, "shinL", shinL); EdUtil.Set(gv, "shinR", shinR);
            EdUtil.Set(gv, "flashlight", sl); EdUtil.Set(gv, "flashlightLens", lens.GetComponent<MeshRenderer>()); EdUtil.Set(gv, "flashlightBeam", bmr);
            EdUtil.Set(gv, "radioLed", led.GetComponent<MeshRenderer>());
            EdUtil.Set(gv, "radioSource", radioSrc);
            EdUtil.SetObjects(gv, "radioBursts", ClipSet("l07_radio_1", "l07_radio_2", "l07_radio_3"));
            EdUtil.Set(gv, "flashlightIntensity", hostile ? 7f : 6f);
            if (!hostile)
            {
                // Mismo modelo, andar calmado: sin espasmos, linterna estable, sin cojera marcada (diferencia sutil, GDD §12).
                EdUtil.Set(gv, "flickeringFlashlight", false);
                EdUtil.Set(gv, "spasmAmount", 0f);
                EdUtil.Set(gv, "limp", 0.1f);
                EdUtil.Set(gv, "neckTilt", 24f);
                EdUtil.Set(gv, "headRoll", 4f);
                EdUtil.Set(gv, "torsoLean", 8f);
                EdUtil.Set(gv, "radioVolume", 0.2f);
            }

            if (hostile)
            {
                var ai = root.AddComponent<TeacherAI>();
                EdUtil.Set(ai, "eyes", eyes);
                var sweep = root.AddComponent<GuardRadioSweep>();
                EdUtil.SetObjects(sweep, "radioClips", ClipSet("l07_radio_1", "l07_radio_2", "l07_radio_3"));
                var rig = BuildScreamerRig(root.transform, out var jaw, out var rigHead);
                var scr = root.AddComponent<GuardScreamer>();
                EdUtil.Set(scr, "ai", ai);
                EdUtil.Set(scr, "rig", rig);
                EdUtil.Set(scr, "jaw", jaw);
                EdUtil.Set(scr, "rigHead", rigHead);
                EdUtil.Set(scr, "bodyVisual", visual);
                EdUtil.Set(scr, "scream", Clips["l07_scream"]);
                EdUtil.Set(scr, "staticTexture", Texs["L07_Static"]);
            }
            else
            {
                var harmless = root.AddComponent<HarmlessTeacherAI>();
                EdUtil.Set(harmless, "walkSpeed", 1.25f);
                EdUtil.Set(harmless, "routinePauseSeconds", new Vector2(2f, 4.5f));
            }

            // El estacionamiento no tiene bordes: si el guardia queda muy lejos del jugador, reaparece fuera de su vista.
            var leash = root.AddComponent<GuardLeash>();
            if (!hostile) EdUtil.Set(leash, "respawnDistance", new Vector2(30f, 55f));

            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                if (mr.lightProbeUsage != LightProbeUsage.Off) mr.receiveGI = ReceiveGI.LightProbes;
            return SavePrefab(root, prefabName);
        }

        /// <summary>
        /// Modelo de primer plano para el screamer: cabeza alargada y pálida bajo la gorra del uniforme, cuencas vacías con un
        /// punto de luz, boca desgarrada con dos filas de dientes (la mandíbula se abre de golpe) y dos manos de dedos larguísimos
        /// que entran por los lados. Iluminado desde abajo con luz fría y un contraluz rojo.
        /// </summary>
        static Transform BuildScreamerRig(Transform parent, out Transform jaw, out Transform head)
        {
            var rig = new GameObject("ScreamerRig").transform;
            rig.SetParent(parent, false);
            rig.localPosition = new Vector3(0f, 1.8f, 0f);
            Material skin = M("M_L07_ScreamerSkin"), mouth = M("M_L07_ScreamerMouth"), teeth = M("M_L07_ScreamerTeeth"), gum = M("M_L07_ScreamerGum");
            Material shirt = M("M_L07_GuardShirt"), black = M("M_L07_GuardBlack"), badge = M("M_L07_GuardBadge"), rot = M("M_L07_GuardRot");

            head = Pivot(rig, "Head", Vector3.zero);
            Part(head, "RigSkull", skin, mb =>
            {
                // Cráneo alargado y angosto: la cara es demasiado larga para ser humana.
                mb.Lathe(0, Vector3.zero, new[] { new Vector2(0.001f, -0.26f), new Vector2(0.1f, -0.235f), new Vector2(0.15f, -0.08f), new Vector2(0.162f, 0.09f), new Vector2(0.148f, 0.25f), new Vector2(0.1f, 0.36f), new Vector2(0.001f, 0.4f) }, 12);
            });
            Part(head, "RigCap", shirt, mb => mb.Cylinder(0, new Vector3(0, 0.27f, -0.01f), new Vector3(0, 0.41f, -0.01f), 0.175f, 0.165f, 12));
            Part(head, "RigBrim", black, mb => mb.Box(0, new Vector3(0, 0.272f, 0.19f), new Vector3(0.32f, 0.02f, 0.2f), Quaternion.Euler(-14f, 0, 0)));
            Part(head, "RigCapBadge", badge, mb => mb.Box(0, new Vector3(0, 0.35f, 0.17f), new Vector3(0.055f, 0.055f, 0.012f)));
            // Cuencas profundas y redondas, desparejas, con un punto de luz al fondo.
            Part(head, "RigSockets", mouth, mb =>
            {
                mb.Cylinder(0, new Vector3(-0.066f, 0.095f, 0.185f), new Vector3(-0.066f, 0.095f, 0.13f), 0.042f, 0.03f, 12);
                mb.Cylinder(0, new Vector3(0.07f, 0.08f, 0.185f), new Vector3(0.07f, 0.08f, 0.13f), 0.036f, 0.026f, 12);
            });
            Part(head, "RigPupils", M("M_L07_GuardEye"), mb => { mb.Box(0, new Vector3(-0.062f, 0.093f, 0.185f), new Vector3(0.007f, 0.007f, 0.004f)); mb.Box(0, new Vector3(0.073f, 0.078f, 0.185f), new Vector3(0.005f, 0.005f, 0.004f)); }, false);
            // Regueros negros desde los ojos y grietas en la piel.
            Part(head, "RigCracks", rot, mb =>
            {
                mb.Box(0, new Vector3(-0.07f, 0.0f, 0.172f), new Vector3(0.012f, 0.17f, 0.008f), Quaternion.Euler(0, 0, -4f));
                mb.Box(0, new Vector3(-0.058f, -0.02f, 0.17f), new Vector3(0.006f, 0.12f, 0.008f), Quaternion.Euler(0, 0, 6f));
                mb.Box(0, new Vector3(0.072f, 0.0f, 0.17f), new Vector3(0.01f, 0.15f, 0.008f), Quaternion.Euler(0, 0, 3f));
                mb.Box(0, new Vector3(0.03f, 0.17f, 0.168f), new Vector3(0.005f, 0.09f, 0.006f), Quaternion.Euler(0, 0, 25f));
                mb.Box(0, new Vector3(-0.12f, 0.03f, 0.14f), new Vector3(0.005f, 0.12f, 0.006f), Quaternion.Euler(0, 0, -30f));
                mb.Box(0, new Vector3(0.125f, 0.01f, 0.14f), new Vector3(0.005f, 0.1f, 0.006f), Quaternion.Euler(0, 0, 40f));
                // Mejillas hundidas.
                mb.Box(0, new Vector3(-0.11f, -0.02f, 0.13f), new Vector3(0.03f, 0.08f, 0.01f), Quaternion.Euler(0, -25f, 0));
                mb.Box(0, new Vector3(0.11f, -0.02f, 0.13f), new Vector3(0.03f, 0.08f, 0.01f), Quaternion.Euler(0, 25f, 0));
            });
            // Boca desgarrada: la comisura se abre hacia las mejillas.
            Part(head, "RigMouthTop", mouth, mb =>
            {
                mb.Box(0, new Vector3(0f, -0.05f, 0.125f), new Vector3(0.26f, 0.08f, 0.05f)); // detrás de los dientes
                mb.Box(0, new Vector3(-0.13f, -0.03f, 0.13f), new Vector3(0.07f, 0.025f, 0.04f), Quaternion.Euler(0, 0, -18f));
                mb.Box(0, new Vector3(0.13f, -0.025f, 0.13f), new Vector3(0.07f, 0.025f, 0.04f), Quaternion.Euler(0, 0, 22f));
            });
            Part(head, "RigTeethTop", teeth, mb =>
            {
                for (int i = 0; i < 13; i++)
                {
                    float x = -0.12f + i * 0.02f;
                    float len = 0.035f + (i % 3) * 0.016f + (i == 3 || i == 9 ? 0.02f : 0f);
                    mb.Taper(0, new Vector3(x, -0.03f - len, 0.175f), 0.003f, 0.003f, 0.016f, 0.01f, len, Quaternion.Euler(0, 0, (i - 6) * 2f));
                }
            });

            jaw = Pivot(head, "Jaw", new Vector3(0f, -0.06f, 0.06f));
            Part(jaw, "RigJaw", skin, mb => mb.Taper(0, new Vector3(0, -0.2f, 0.02f), 0.1f, 0.12f, 0.25f, 0.17f, 0.16f, Quaternion.identity));
            Part(jaw, "RigMouthLow", mouth, mb => mb.Box(0, new Vector3(0f, -0.04f, 0.085f), new Vector3(0.24f, 0.08f, 0.05f)));
            Part(jaw, "RigGum", gum, mb => mb.Box(0, new Vector3(0f, -0.065f, 0.112f), new Vector3(0.24f, 0.022f, 0.03f)));
            Part(jaw, "RigTeethLow", teeth, mb =>
            {
                for (int i = 0; i < 12; i++)
                {
                    float x = -0.11f + i * 0.02f;
                    float len = 0.03f + ((i + 1) % 3) * 0.014f;
                    mb.Taper(0, new Vector3(x, -0.055f, 0.138f), 0.014f, 0.01f, 0.003f, 0.003f, len, Quaternion.Euler(0, 0, (i - 5.5f) * -2f));
                }
            });

            Part(rig, "RigCollar", shirt, mb => { mb.Box(0, new Vector3(0, -0.46f, -0.08f), new Vector3(0.78f, 0.2f, 0.28f)); mb.Cylinder(0, new Vector3(0, -0.36f, -0.02f), new Vector3(0, -0.18f, 0f), 0.07f, 0.06f, 8); });
            Part(rig, "RigChestBadge", badge, mb => mb.Box(0, new Vector3(-0.2f, -0.42f, 0.065f), new Vector3(0.08f, 0.09f, 0.012f)));
            foreach (float side in new[] { -1f, 1f })
            {
                var hand = Pivot(rig, side < 0 ? "RigHandL" : "RigHandR", new Vector3(side * 0.27f, -0.2f, 0.12f));
                hand.localRotation = Quaternion.Euler(-12f, -side * 22f, side * 15f);
                Part(hand, side < 0 ? "RigPalmL" : "RigPalmR", skin, mb =>
                {
                    mb.Box(0, Vector3.zero, new Vector3(0.1f, 0.12f, 0.035f));
                    for (int f = 0; f < 4; f++)
                    {
                        // Dedos larguísimos y delgados, abiertos como garra, con la punta doblada hacia la cámara.
                        float fx = -0.04f + f * 0.027f;
                        float len = 0.3f + (f == 1 || f == 2 ? 0.08f : 0f);
                        var rot = Quaternion.Euler(-14f + f * 5f, (f - 1.5f) * -9f, 0);
                        Vector3 b0 = new Vector3(fx, 0.04f + f % 2 * 0.01f, 0.01f);
                        mb.Box(0, b0 + rot * new Vector3(0, 0, len * 0.5f), new Vector3(0.012f, 0.012f, len), rot);
                        var tipRot = rot * Quaternion.Euler(35f, 0, 0);
                        mb.Box(0, b0 + rot * new Vector3(0, 0, len) + tipRot * new Vector3(0, 0, 0.04f), new Vector3(0.01f, 0.01f, 0.08f), tipRot);
                    }
                });
            }

            // Luz fría desde abajo y contraluz rojo.
            var under = new GameObject("RigLightUnder");
            under.transform.SetParent(rig, false);
            under.transform.localPosition = new Vector3(0f, -0.32f, 0.42f);
            var lu = under.AddComponent<Light>();
            lu.type = LightType.Point; lu.color = new Color(0.72f, 0.82f, 1f); lu.intensity = 0.55f; lu.range = 1.2f; lu.shadows = LightShadows.None; lu.lightmapBakeType = LightmapBakeType.Realtime;
            var rim = new GameObject("RigLightRim");
            rim.transform.SetParent(rig, false);
            rim.transform.localPosition = new Vector3(0.25f, 0.3f, -0.25f);
            var lr = rim.AddComponent<Light>();
            lr.type = LightType.Point; lr.color = new Color(1f, 0.12f, 0.08f); lr.intensity = 2.4f; lr.range = 1.4f; lr.shadows = LightShadows.None; lr.lightmapBakeType = LightmapBakeType.Realtime;

            foreach (var mr in rig.GetComponentsInChildren<MeshRenderer>(true)) { mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; }
            rig.gameObject.SetActive(false);
            return rig;
        }
    }
}
