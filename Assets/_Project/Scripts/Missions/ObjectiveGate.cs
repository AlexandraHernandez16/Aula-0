using UnityEngine;
using Aula0.Audio;
using Aula0.Core;

namespace Aula0.Missions
{
    /// <summary>
    /// Cambia el escenario cuando se cumple un objetivo: activa unos objetos (p. ej. la puerta de salida que reaparece)
    /// y desactiva otros (el muro que la tapaba). Va en un objeto que siempre está activo.
    /// </summary>
    public class ObjectiveGate : MonoBehaviour
    {
        [SerializeField] string objectiveId;
        [SerializeField] GameObject[] activate;
        [SerializeField] GameObject[] deactivate;
        [Tooltip("Aviso breve al cumplirse el objetivo (vacío = ninguno).")]
        [SerializeField] string toast;
        [Tooltip("Sonido de puerta en el primer objeto activado.")]
        [SerializeField] bool doorSound = true;

        MissionManager missions;

        void Start()
        {
            missions = MissionManager.Instance;
            if (missions == null) return;
            if (missions.IsCompleted(objectiveId)) { Apply(false); return; }
            missions.ObjectiveCompleted += OnObjective;
        }

        void OnDestroy()
        {
            if (missions != null) missions.ObjectiveCompleted -= OnObjective;
        }

        void OnObjective(ObjectiveDefinition objective)
        {
            if (objective.id == objectiveId) Apply(true);
        }

        void Apply(bool announce)
        {
            foreach (var go in deactivate) if (go != null) go.SetActive(false);
            foreach (var go in activate) if (go != null) go.SetActive(true);
            if (!announce) return;

            if (!string.IsNullOrEmpty(toast)) GameEvents.RaiseToast(toast);
            var lib = AudioService.Lib;
            if (doorSound && lib != null && activate != null && activate.Length > 0 && activate[0] != null)
                AudioService.PlaySfx(lib.doorOpen, activate[0].transform.position, 1f, 40f);
        }
    }
}
