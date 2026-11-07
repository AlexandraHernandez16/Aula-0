using System;
using System.Collections.Generic;
using UnityEngine;
using Aula0.Core;
using Aula0.Interaction;

namespace Aula0.Levels
{
    /// <summary>
    /// Coloca los tres objetos del nivel (cámara, linterna y hoja de no adeudo) en ubicaciones aleatorias distintas cada vez
    /// que se carga el nivel. La cámara solo puede aparecer en puntos "difíciles"; los otros dos, en cualquier punto.
    /// Solo coloca los objetos que el jugador todavía no tiene (la dificultad fácil y media los dan desde el inicio).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class ItemSpawner : MonoBehaviour
    {
        [SerializeField] GameObject cameraPrefab;
        [SerializeField] GameObject flashlightPrefab;
        [SerializeField] GameObject sheetPrefab;
        [Tooltip("-1 = aleatorio en cada carga. Un valor fijo repite la misma colocación (solo para pruebas).")]
        [SerializeField] int debugSeed = -1;

        readonly List<GameObject> spawned = new List<GameObject>();

        public GameObject CameraItem { get; private set; }
        public GameObject FlashlightItem { get; private set; }
        public GameObject SheetItem { get; private set; }
        public ItemSpawnPoint CameraPoint { get; private set; }
        public ItemSpawnPoint FlashlightPoint { get; private set; }
        public ItemSpawnPoint SheetPoint { get; private set; }

        void Awake() => Respawn(debugSeed);

        /// <summary>Retira los objetos actuales y los vuelve a sortear (seed &lt; 0: aleatorio).</summary>
        public void Respawn(int seed)
        {
            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
            CameraItem = FlashlightItem = SheetItem = null;
            CameraPoint = FlashlightPoint = SheetPoint = null;

            var rng = seed >= 0 ? new System.Random(seed) : new System.Random(Environment.TickCount ^ (Time.frameCount * 7919));
            bool needCamera = !Owned(cameraPrefab), needFlashlight = !Owned(flashlightPrefab), needSheet = !Owned(sheetPrefab);
            int needed = (needCamera ? 1 : 0) + (needFlashlight ? 1 : 0) + (needSheet ? 1 : 0);
            if (needed == 0) return;

            var all = new List<ItemSpawnPoint>(FindObjectsByType<ItemSpawnPoint>());
            var hard = all.FindAll(p => p.Hard);
            if (all.Count < needed || (needCamera && hard.Count < 1))
            {
                Debug.LogError("[ItemSpawner] Faltan puntos de aparición (se necesitan al menos 3, uno de ellos difícil).");
                return;
            }

            if (needCamera)
            {
                CameraPoint = hard[rng.Next(hard.Count)];
                all.Remove(CameraPoint);
                CameraItem = Place(cameraPrefab, CameraPoint, rng);
            }
            if (needFlashlight)
            {
                FlashlightPoint = all[rng.Next(all.Count)];
                all.Remove(FlashlightPoint);
                FlashlightItem = Place(flashlightPrefab, FlashlightPoint, rng);
            }
            if (needSheet)
            {
                SheetPoint = all[rng.Next(all.Count)];
                SheetItem = Place(sheetPrefab, SheetPoint, rng);
            }
        }

        /// <summary>El jugador ya lleva este objeto (dificultad o nivel anterior): no hace falta colocarlo.</summary>
        static bool Owned(GameObject prefab)
        {
            var pickup = prefab != null ? prefab.GetComponent<PickupItem>() : null;
            return pickup != null && pickup.Item != null && SaveSystem.HasItem(pickup.Item.id);
        }

        GameObject Place(GameObject prefab, ItemSpawnPoint point, System.Random rng)
        {
            var go = Instantiate(prefab, point.transform.position, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
            go.name = prefab.name;
            spawned.Add(go);
            return go;
        }
    }
}
