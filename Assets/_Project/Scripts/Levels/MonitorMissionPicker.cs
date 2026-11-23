using System.Collections.Generic;
using UnityEngine;
using Aula0.Interaction;

namespace Aula0.Levels
{
    /// <summary>
    /// Elige al azar qué monitores pide la misión: <see cref="perRoom"/> por sala (según <see cref="MonitorSwitch.RoomId"/>).
    /// Los elegidos brillan con la cámara y se pueden apagar; el resto se queda encendido como decoración.
    /// Así la ruta cambia en cada partida (mismo patrón que <see cref="SignatureSpawner"/>).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class MonitorMissionPicker : MonoBehaviour
    {
        [Tooltip("Todos los monitores que pueden salir en la misión.")]
        [SerializeField] MonitorSwitch[] candidates;
        [Tooltip("Cuántos monitores de la misión hay en cada sala.")]
        [SerializeField] int perRoom = 4;
        [Tooltip("-1 = aleatorio en cada carga. Un valor fijo repite la elección (solo para depurar).")]
        [SerializeField] int debugSeed = -1;

        readonly List<MonitorSwitch> chosen = new List<MonitorSwitch>();
        public IReadOnlyList<MonitorSwitch> Chosen => chosen;
        public IReadOnlyList<MonitorSwitch> Candidates => candidates;

        void Awake() => Pick(debugSeed);

        /// <summary>Vuelve a elegir. <paramref name="seed"/> &lt; 0 = aleatorio.</summary>
        public void Pick(int seed)
        {
            chosen.Clear();
            if (candidates == null) return;
            var rng = seed >= 0 ? new System.Random(seed) : new System.Random(System.Guid.NewGuid().GetHashCode());

            var rooms = new Dictionary<string, List<MonitorSwitch>>();
            var order = new List<string>();
            foreach (var m in candidates)
            {
                if (m == null) continue;
                string key = m.RoomId ?? "";
                if (!rooms.TryGetValue(key, out var list)) { list = new List<MonitorSwitch>(); rooms[key] = list; order.Add(key); }
                list.Add(m);
            }

            foreach (var key in order)
            {
                var list = rooms[key];
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (list[i], list[j]) = (list[j], list[i]);
                }
                int n = Mathf.Min(perRoom, list.Count);
                if (n < perRoom) Debug.LogWarning($"[MonitorMissionPicker] La sala '{key}' solo tiene {list.Count} monitores (se pedían {perRoom}).", this);
                for (int i = 0; i < list.Count; i++)
                {
                    bool pick = i < n;
                    list[i].SetMissionTarget(pick);
                    if (pick) chosen.Add(list[i]);
                }
            }
        }
    }
}
