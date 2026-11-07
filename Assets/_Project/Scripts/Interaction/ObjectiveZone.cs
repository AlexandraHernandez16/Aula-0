using UnityEngine;
using Aula0.Missions;
using Aula0.Player;

namespace Aula0.Interaction
{
    /// <summary>Volumen disparador: completa un objetivo cuando el jugador entra (explorar, encontrar la salida...).</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ObjectiveZone : MonoBehaviour
    {
        [SerializeField] string objectiveId;

        bool done;

        void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (done || other.GetComponentInParent<PlayerRoot>() == null) return;
            done = true;
            if (MissionManager.Instance != null) MissionManager.Instance.Complete(objectiveId);
        }
    }
}
