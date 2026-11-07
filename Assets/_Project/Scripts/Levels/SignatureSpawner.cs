using System.Collections.Generic;
using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>
    /// Coloca las firmas de profesores del nivel en puntos al azar (pared, suelo, mesa de un salón...). Cada punto es un
    /// <see cref="ItemSpawnPoint"/> cuya rotación orienta la hoja: plana sobre el suelo o una mesa, o pegada a una pared.
    /// Las firmas se reparten lejos unas de otras para obligar a recorrer el nivel.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class SignatureSpawner : MonoBehaviour
    {
        [Tooltip("Una firma por prefab (cada una con su propio id de objeto).")]
        [SerializeField] GameObject[] signaturePrefabs;
        [Tooltip("Distancia mínima entre dos firmas (m).")]
        [SerializeField] float minSeparation = 14f;
        [Tooltip("-1 = aleatorio en cada carga. Un valor fijo repite la colocación (solo para pruebas).")]
        [SerializeField] int debugSeed = -1;

        readonly List<GameObject> spawned = new List<GameObject>();
        public IReadOnlyList<GameObject> Spawned => spawned;

        void Awake() => Respawn(debugSeed);

        public void Respawn(int seed)
        {
            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
            if (signaturePrefabs == null || signaturePrefabs.Length == 0) return;

            var rng = seed >= 0 ? new System.Random(seed) : new System.Random(System.Environment.TickCount ^ (Time.frameCount * 7919));
            var free = new List<ItemSpawnPoint>(FindObjectsByType<ItemSpawnPoint>());
            if (free.Count < signaturePrefabs.Length)
            {
                Debug.LogError("[SignatureSpawner] Faltan puntos de aparición para las firmas.");
                return;
            }

            var chosen = new List<ItemSpawnPoint>();
            foreach (var prefab in signaturePrefabs)
            {
                var candidates = free.FindAll(p => chosen.TrueForAll(c => Vector3.Distance(c.transform.position, p.transform.position) >= minSeparation));
                if (candidates.Count == 0) candidates = free; // nivel pequeño: se relaja la separación
                var point = candidates[rng.Next(candidates.Count)];
                free.Remove(point);
                chosen.Add(point);

                var go = Instantiate(prefab, point.transform.position, point.transform.rotation);
                go.name = prefab.name;
                spawned.Add(go);
            }
        }
    }
}
