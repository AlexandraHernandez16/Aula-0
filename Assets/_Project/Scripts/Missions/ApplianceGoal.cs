using UnityEngine;
using Aula0.Interaction;

namespace Aula0.Missions
{
    /// <summary>
    /// Objetivo de "apagar los equipos": cuenta los <see cref="NoisyAppliance"/> apagados, muestra el progreso (2/5) junto
    /// al objetivo y lo completa cuando están todos.
    /// </summary>
    [DefaultExecutionOrder(100)] // después de LevelManager.Start (que reinicia la misión)
    public class ApplianceGoal : MonoBehaviour
    {
        [SerializeField] string objectiveId = "shutdown_kitchen";
        [SerializeField] NoisyAppliance[] appliances;

        public NoisyAppliance[] Appliances => appliances;

        void Start()
        {
            if (appliances == null) return;
            foreach (var a in appliances) if (a != null) a.Switched += OnSwitched;
            Refresh();
        }

        void OnDestroy()
        {
            if (appliances == null) return;
            foreach (var a in appliances) if (a != null) a.Switched -= OnSwitched;
        }

        void OnSwitched(NoisyAppliance a) => Refresh();

        void Refresh()
        {
            var mm = MissionManager.Instance;
            if (mm == null || appliances == null || appliances.Length == 0) return;
            int off = 0;
            foreach (var a in appliances) if (a != null && a.IsOff) off++;
            mm.SetProgress(objectiveId, off, appliances.Length);
            if (off >= appliances.Length) mm.Complete(objectiveId);
        }
    }
}
