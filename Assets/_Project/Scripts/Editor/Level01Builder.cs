using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Interaction;
using Aula0.Inventory;
using Aula0.Levels;
using Aula0.Missions;
using Aula0.Player;
using Aula0.UI;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Construye la escena Level_01_Library a partir del render con etiquetas de la biblioteca UTEZ.
    /// Coordenadas: 1 unidad = 1 m. X: 0 (izquierda) a 36 (derecha). Z: 0 (fachada / entrada) a 22 (muro del fondo).
    /// </summary>
    public static partial class Level01Builder
    {
        public const string SceneFolder = EdUtil.Root + "/Scenes/Levels/Level_01_Library";
        public const string ScenePath = SceneFolder + "/Level_01_Library.unity";

        const float W = 36f, D_ = 22f; // ancho (X) y fondo (Z) del edificio
        const StaticEditorFlags Structure = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

        static KitBuilder.Kit K;
        static DataAssetBuilder.Data Data;
        static AudioLibrary Lib;
        static VolumeProfile Profile, VhsProfile;
        static Transform gWalls, gFloors, gCeil, gFurn, gProps, gInter, gLights, gAudio, gSys, gEnemies, gProbes, gZones, gSpawn;
        static System.Random rng;

        // ---------- Escena ----------
        static void BuildLevelScene()
        {
            rng = new System.Random(2026);
            EdUtil.EnsureFolder(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            gWalls = Group("Environment_Walls"); gFloors = Group("Environment_Floors"); gCeil = Group("Environment_Ceiling");
            gFurn = Group("Furniture"); gProps = Group("Props_Narrative"); gInter = Group("Interactables");
            gLights = Group("Lighting"); gAudio = Group("Audio"); gSys = Group("_Systems"); gEnemies = Group("Enemies");
            gProbes = Group("Probes"); gZones = Group("Triggers"); gSpawn = Group("ItemSpawnPoints");

            ConfigureRenderSettings();
            BuildFloors();
            BuildCeilingAndLights();
            BuildWalls();
            BuildFurniture();
            BuildInteractables();
            BuildSystems();
            BuildCharacters();
            BuildAudio();
            BuildProbes();
            BuildNavMesh();
            BuildDecals();
            BuildPaperSheets();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static Transform Group(string name)
        {
            var g = new GameObject(name);
            return g.transform;
        }

        static void ConfigureRenderSettings()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.085f, 0.1f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.03f;
            RenderSettings.fogColor = new Color(0.045f, 0.06f, 0.05f);
            RenderSettings.reflectionIntensity = 0.8f;
        }

        // ---------- Helpers de colocación ----------
        static GameObject Inst(GameObject prefab, Transform parent, float x, float y, float z, float yaw = 0f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static GameObject Box(Transform parent, string name, Vector3 size, string material, Vector3 pos, float yaw = 0f, bool collider = true, Vector2? uv = null, bool furniture = false)
        {
            var go = KitBuilder.Part(parent, name, size, material, Vector3.zero, collider, uv);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            GameObjectUtility.SetStaticEditorFlags(go, Structure);
            if (furniture) go.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
            return go;
        }

        static void SetField(UnityEngine.Object target, string field, object value) => EdUtil.Set(target, field, value);

        // ---------- Suelos ----------
        static void BuildFloors()
        {
            var main = Box(gFloors, "Floor_Main", new Vector3(W, 0.2f, D_), "M_FloorMarble", new Vector3(W / 2f, -0.2f, D_ / 2f));
            main.AddComponent<SurfaceTag>().kind = SurfaceTag.Kind.Marble;

            Overlay("Floor_SalaJuntas", 6.5f, 0.1f, 14.9f, 6.9f, "M_FloorCarpet", SurfaceTag.Kind.Carpet);
            Overlay("Floor_SalaOficinaIzq", 0.1f, 0.1f, 6.3f, 5.7f, "M_FloorCarpet", SurfaceTag.Kind.Carpet);
            Overlay("Floor_Auditorio", 0.1f, 16.5f, 14.7f, 21.9f, "M_FloorCarpet", SurfaceTag.Kind.Carpet);
            Overlay("Floor_Computo", 31.0f, 16.1f, 35.9f, 21.9f, "M_FloorCarpet", SurfaceTag.Kind.Carpet);
            Overlay("Floor_SalaDer", 32.9f, 14.1f, 35.9f, 15.9f, "M_FloorCarpet", SurfaceTag.Kind.Carpet);
            Overlay("Floor_OficinaDer", 32.9f, 9.5f, 35.9f, 13.7f, "M_FloorCarpet", SurfaceTag.Kind.Carpet);
            Overlay("Floor_BanoA", 32.9f, 4.6f, 35.9f, 8.2f, "M_FloorTile", SurfaceTag.Kind.Tile);
            Overlay("Floor_BanoB", 32.9f, 1.1f, 35.9f, 4.4f, "M_FloorTile", SurfaceTag.Kind.Tile);
        }

        static void Overlay(string name, float x0, float z0, float x1, float z1, string mat, SurfaceTag.Kind kind)
        {
            var go = Box(gFloors, name, new Vector3(x1 - x0, 0.02f, z1 - z0), mat, new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f));
            go.AddComponent<SurfaceTag>().kind = kind;
        }

        // ---------- Techo y luces fluorescentes ----------
        static readonly Vector2[] FlickerCells = { new Vector2(6, 14), new Vector2(10, 14), new Vector2(22, 10), new Vector2(18, 18), new Vector2(26, 14), new Vector2(10, 6), new Vector2(34, 10) };

        static void BuildCeilingAndLights()
        {
            int flickers = 0;
            for (int row = 0; row < 6; row++)
            {
                float cz = row < 5 ? 2f + row * 4f : 21f;
                bool half = row == 5;
                for (int col = 0; col < 9; col++)
                {
                    float cx = 2f + col * 4f;
                    bool flicker = Array.Exists(FlickerCells, c => Mathf.Approximately(c.x, cx) && Mathf.Approximately(c.y, cz));
                    float litChance = LitChance(cx, cz);
                    bool lit = !flicker && rng.NextDouble() < litChance;

                    GameObject panel;
                    if (lit) panel = Inst(half ? K.ceiling42 : K.ceiling44, gCeil, cx, 0f, cz);
                    else
                    {
                        panel = Inst(K.ceiling44Dead, gCeil, cx, 0f, cz);
                        if (half) panel.transform.localScale = new Vector3(1f, 1f, 0.5f);
                    }
                    if (flicker)
                    {
                        Inst(K.fixtureFlicker, gLights, cx, 0f, cz);
                        flickers++;
                    }
                }
            }

            // Vigas de terracota sobre la zona de sillones y recepción (referencia: vigas terracota del render).
            for (int i = 0; i < 4; i++) Inst(K.beam4, gCeil, 18f + i * 4f, 3.1f, 11f);          // transversales (eje X)
            for (int i = 0; i < 3; i++) Inst(K.beam4, gCeil, 20f + i * 4f, 3.1f, 7f, 90f);       // longitudinales (eje Z)
            Report.Add($"Techo: 54 paneles; {flickers} fluorescentes parpadeantes.");
        }

        static float LitChance(float cx, float cz)
        {
            if (cx < 14.8f && cz > 16.4f) return 0.85f;         // auditorio (accesible)
            if (cx > 30.9f && cz > 16f) return 0.85f;            // sala de cómputo (accesible)
            if (cx < 15f && cz > 11.5f && cz < 16.5f) return 0.6f;  // bloque de estanterías: algo más oscuro, sin zonas ciegas
            if (cx > 32.8f) return 0.9f;                            // baños y oficinas
            return 0.95f;
        }
    }
}
