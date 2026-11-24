using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Aula0.Core;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Firmas del estacionamiento infinito (Nivel 7): aparecen <b>una a la vez</b>. Cada firma se coloca en un punto de apoyo
    /// (<see cref="SignatureAnchor"/>: cofre de un auto, borde de una fuente, banca…) a cierta distancia del jugador y en una
    /// dirección al azar, siempre alcanzable por el NavMesh. Al recogerla aparece la siguiente. Se ven desde lejos con la
    /// cámara (<c>CameraRevealable</c>), así que la cámara es la brújula.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public class ProgressiveSignatureSpawner : MonoBehaviour
    {
        [Tooltip("Una firma por prefab, en el orden en que aparecen.")]
        [SerializeField] GameObject[] signaturePrefabs;
        [Tooltip("Distancia (m) al jugador a la que aparece cada firma.")]
        [SerializeField] Vector2 distance = new Vector2(45f, 75f);
        [Tooltip("Segundos entre recoger una firma y que aparezca la siguiente.")]
        [SerializeField] float nextDelay = 1.2f;
        [Tooltip("Alcance del brazo del jugador (para comprobar que la hoja se puede tomar de pie).")]
        [SerializeField] float reach = 2.3f;
        [SerializeField] string[] toasts =
        {
            "Otra firma apareció en algún lugar del estacionamiento. Usa la cámara.",
            "Quedan dos. La cámara las encuentra a través de la niebla.",
            "Falta una.",
        };
        [Tooltip("Si el jugador se aleja más que esto (m) de la firma actual (fuera del alcance de la cámara), la firma reaparece cerca de él: en un estacionamiento sin bordes nunca se pierde.")]
        [SerializeField] float relocateDistance = 125f;
        [Tooltip("-1 = aleatorio. Un valor fijo repite la elección (pruebas).")]
        [SerializeField] int debugSeed = -1;

        readonly List<SignatureAnchor> anchors = new List<SignatureAnchor>();
        readonly List<Vector3> placed = new List<Vector3>();
        readonly List<SignatureAnchor> used = new List<SignatureAnchor>();
        System.Random rng;

        public GameObject Current { get; private set; }
        public SignatureAnchor CurrentAnchor { get; private set; }
        /// <summary>Firmas colocadas hasta ahora (0..4).</summary>
        public int SpawnedCount { get; private set; }
        public int Total => signaturePrefabs != null ? signaturePrefabs.Length : 0;
        public IReadOnlyList<Vector3> Placed => placed;
        /// <summary>Punto de pie desde el que se alcanza la firma actual.</summary>
        public Vector3 CurrentStand { get; private set; }
        /// <summary>Veces que una firma cambió de lugar porque el jugador se alejó demasiado.</summary>
        public int Relocations { get; private set; }

        void Start()
        {
            rng = debugSeed >= 0 ? new System.Random(debugSeed) : new System.Random(System.Environment.TickCount ^ 0x5F3759DF);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            while (ParkingWorld.Instance == null || !ParkingWorld.Instance.IsReady) yield return null;
            var inv = PlayerRoot.Instance != null ? PlayerRoot.Instance.Inventory : null;
            for (int i = 0; i < Total; i++)
            {
                var prefab = signaturePrefabs[i];
                var pick = prefab != null ? prefab.GetComponent<Interaction.PickupItem>() : null;
                if (pick != null && pick.Item != null && inv != null && inv.HasItem(pick.Item.id)) continue;
                if (i > 0) yield return new WaitForSeconds(nextDelay);
                // Si justo no hay un lugar válido (el NavMesh se está reconstruyendo), se reintenta en un momento.
                while (!SpawnNext(i)) yield return new WaitForSeconds(0.5f);
                if (i > 0 && i - 1 < toasts.Length) GameEvents.RaiseToast(toasts[i - 1]);
                float far = 0f;
                while (Current != null && Current.activeInHierarchy)
                {
                    var p = PlayerRoot.Instance;
                    Vector3 d = p != null ? Current.transform.position - p.transform.position : Vector3.zero;
                    far = new Vector2(d.x, d.z).magnitude > relocateDistance ? far + Time.deltaTime : 0f;
                    if (far > 2f)
                    {
                        // Lejos y fuera de la vista de la cámara: la firma se va a otro punto cerca del jugador.
                        Destroy(Current);
                        Current = null;
                        if (placed.Count > 0) placed.RemoveAt(placed.Count - 1);
                        while (!SpawnNext(i)) yield return new WaitForSeconds(0.5f);
                        Relocations++;
                        far = 0f;
                    }
                    yield return null;
                }
            }
        }

        /// <summary>Coloca la firma número <paramref name="index"/>. Público para la prueba de flujo.</summary>
        public bool SpawnNext(int index)
        {
            var world = ParkingWorld.Instance;
            var player = PlayerRoot.Instance;
            if (world == null || player == null) return false;
            Vector3 from = player.transform.position;
            world.GetAnchors(anchors);

            // Mejor candidato: dentro del rango de distancia, lejos de las firmas anteriores y alcanzable. Se relaja el rango
            // si no aparece ninguno (zona escasa o NavMesh a medio reconstruir).
            foreach (float relax in new[] { 1f, 0.75f, 0.55f })
            {
                float min = distance.x * relax, max = distance.y + (1f - relax) * 20f;
                var candidates = new List<SignatureAnchor>();
                foreach (var a in anchors)
                {
                    if (a == null || used.Contains(a)) continue;
                    Vector3 p = a.transform.position;
                    float d = new Vector2(p.x - from.x, p.z - from.z).magnitude;
                    if (d < min || d > max) continue;
                    bool tooClose = false;
                    foreach (var q in placed) if ((q - p).sqrMagnitude < 30f * 30f) { tooClose = true; break; }
                    if (!tooClose) candidates.Add(a);
                }
                // Orden al azar; se toma el primero que pase la prueba de alcance (caro: NavMesh).
                for (int i = candidates.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (candidates[i], candidates[j]) = (candidates[j], candidates[i]); }
                int tries = 0;
                foreach (var a in candidates)
                {
                    if (++tries > 24) break;
                    if (!Reachable(from, a.transform.position, out var stand)) continue;
                    Place(index, a, stand);
                    return true;
                }
            }
            return false;
        }

        void Place(int index, SignatureAnchor anchor, Vector3 stand)
        {
            var prefab = signaturePrefabs[index];
            // Gira la hoja al azar sobre su propia cara (la +Y del punto de apoyo).
            var rot = anchor.transform.rotation * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            var go = Instantiate(prefab, anchor.transform.position, rot);
            go.name = prefab.name;
            Current = go;
            CurrentAnchor = anchor;
            CurrentStand = stand;
            used.Add(anchor);
            placed.Add(anchor.transform.position);
            SpawnedCount = index + 1;
        }

        bool Reachable(Vector3 from, Vector3 target, out Vector3 stand)
        {
            stand = target;
            if (!NavMesh.SamplePosition(from, out NavMeshHit start, 3f, NavMesh.AllAreas)) return false;
            foreach (float r in new[] { 0f, 0.8f, 1.3f, 1.8f })
                for (int k = 0; k < (r == 0f ? 1 : 8); k++)
                {
                    Vector3 probe = target + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * r;
                    probe.y = target.y - 0.4f;
                    if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, 1.2f, NavMesh.AllAreas)) continue;
                    if (Vector3.Distance(hit.position + Vector3.up * 1.6f, target) > reach) continue;
                    var path = new NavMeshPath();
                    if (!NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    stand = hit.position;
                    return true;
                }
            return false;
        }
    }
}
