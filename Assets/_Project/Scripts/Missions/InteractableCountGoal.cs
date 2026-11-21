using UnityEngine;
using Aula0.Interaction;

namespace Aula0.Missions
{
    /// <summary>
    /// Objetivo de "apagar todos los monitores": cuenta los <see cref="MonitorSwitch"/> apagados, muestra
    /// el progreso (3/12) junto al objetivo y lo completa cuando están todos.
    /// </summary>
    [DefaultExecutionOrder(100)] // después de LevelManager.Start (que reinicia la misión)
    public class InteractableCountGoal : MonoBehaviour
    {
        [SerializeField] string objectiveId = "shutdown_monitors";
        [SerializeField] MonitorSwitch[] monitors;

        int off;

        void Start()
        {
            if (monitors == null) return;
            foreach (var m in monitors) if (m != null) m.Switched += OnSwitched;
            Refresh();
        }

        void OnDestroy()
        {
            if (monitors == null) return;
            foreach (var m in monitors) if (m != null) m.Switched -= OnSwitched;
        }

        void OnSwitched(MonitorSwitch m) => Refresh();

        void Refresh()
        {
            var mm = MissionManager.Instance;
            if (mm == null || monitors == null || monitors.Length == 0) return;
            off = 0;
            foreach (var m in monitors) if (m != null && m.IsOff) off++;
            mm.SetProgress(objectiveId, off, monitors.Length);
            if (off >= monitors.Length) mm.Complete(objectiveId);
        }
    }
}
