using UnityEngine;
using Aula0.Player;

namespace Aula0.Missions
{
    /// <summary>
    /// Objetivo de "reunir N objetos": cuenta los objetos recogidos (por id), muestra el progreso (1/2) junto al objetivo
    /// y lo completa cuando están todos, en cualquier orden.
    /// </summary>
    [DefaultExecutionOrder(100)] // después de LevelManager.Start (que reinicia la misión)
    public class MissionItemGoal : MonoBehaviour
    {
        [SerializeField] string objectiveId = "collect_items";
        [SerializeField] string[] itemIds = { "flashlight", "no_adeudo" };

        Aula0.Inventory.PlayerInventory inventory;

        void Start()
        {
            var player = PlayerRoot.Instance;
            inventory = player != null ? player.Inventory : null;
            if (inventory == null) return;
            inventory.ItemAdded += OnItemAdded;
            Refresh();
        }

        void OnDestroy()
        {
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
        }

        void OnItemAdded(Aula0.Inventory.ItemDefinition item) => Refresh();

        void Refresh()
        {
            var mm = MissionManager.Instance;
            if (mm == null || inventory == null) return;
            int have = 0;
            foreach (var id in itemIds) if (inventory.HasItem(id)) have++;
            mm.SetProgress(objectiveId, have, itemIds.Length);
            if (have >= itemIds.Length) mm.Complete(objectiveId);
        }
    }
}
