using System;
using System.Collections.Generic;
using UnityEngine;
using Aula0.Core;

namespace Aula0.Missions
{
    /// <summary>
    /// Progreso de la misión activa. Los objetivos se completan en orden; si el jugador dispara uno antes de tiempo
    /// (p. ej. lee una pista antes de tiempo) queda diferido y se aplica solo cuando los anteriores terminan,
    /// así nunca hay soft-locks.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        readonly HashSet<string> completed = new HashSet<string>();
        readonly HashSet<string> deferred = new HashSet<string>();
        readonly Dictionary<string, Vector2Int> progress = new Dictionary<string, Vector2Int>();

        public MissionDefinition Mission { get; private set; }
        public int CompletedCount => completed.Count;
        public int TotalCount => Mission != null && Mission.objectives != null ? Mission.objectives.Length : 0;
        public bool IsMissionComplete => TotalCount > 0 && completed.Count >= TotalCount;

        public event Action<MissionDefinition> MissionStarted;
        public event Action<ObjectiveDefinition> ObjectiveCompleted;
        public event Action<MissionDefinition> MissionCompleted;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <param name="alreadyCompleted">La misión ya se cumplió en una visita anterior (p. ej. al volver a la biblioteca): arranca terminada y sin avisos.</param>
        public void StartMission(MissionDefinition mission, bool alreadyCompleted = false)
        {
            Mission = mission;
            completed.Clear();
            deferred.Clear();
            progress.Clear();

            if (alreadyCompleted && mission != null && mission.objectives != null)
            {
                foreach (var o in mission.objectives) completed.Add(o.id);
                MissionStarted?.Invoke(mission);
                return;
            }

            MissionStarted?.Invoke(mission);

            // Objetivos que el jugador ya cumple por el equipo que lleva (dificultad fácil/media o niveles anteriores).
            if (mission != null && mission.objectives != null)
            {
                foreach (var o in mission.objectives)
                    if (!string.IsNullOrEmpty(o.completedByItemId) && SaveSystem.HasItem(o.completedByItemId)) deferred.Add(o.id);
                ApplyDeferred();
            }
        }

        public bool IsCompleted(string objectiveId) => completed.Contains(objectiveId);

        /// <summary>Contador visible junto al objetivo (p. ej. "(1/2)").</summary>
        public void SetProgress(string objectiveId, int current, int total) => progress[objectiveId] = new Vector2Int(current, total);

        public string ProgressSuffix(string objectiveId) =>
            progress.TryGetValue(objectiveId, out var p) ? $" ({p.x}/{p.y})" : "";

        /// <summary>Primer objetivo sin completar, o null si la misión terminó.</summary>
        public ObjectiveDefinition CurrentObjective
        {
            get
            {
                if (Mission == null) return null;
                foreach (var o in Mission.objectives) if (!completed.Contains(o.id)) return o;
                return null;
            }
        }

        /// <summary>
        /// Completa el objetivo solo si pertenece a la misión actual (sin avisar si no existe). Para disparadores genéricos que
        /// funcionan en cualquier nivel, como activar la cámara: el Nivel 1 tiene ese objetivo y el Nivel 2 no.
        /// </summary>
        public void CompleteIfPresent(string objectiveId)
        {
            if (Mission == null || FindObjective(objectiveId) == null) return;
            Complete(objectiveId);
        }

        public void Complete(string objectiveId)
        {
            if (Mission == null || string.IsNullOrEmpty(objectiveId) || completed.Contains(objectiveId)) return;
            if (FindObjective(objectiveId) == null)
            {
                Debug.LogWarning($"[MissionManager] El objetivo '{objectiveId}' no existe en la misión '{Mission.id}'. ¿Typo en el ID?");
                return;
            }
            deferred.Add(objectiveId);
            ApplyDeferred();
        }

        void ApplyDeferred()
        {
            bool progressed = true;
            while (progressed)
            {
                progressed = false;
                var current = CurrentObjective;
                if (current != null && deferred.Remove(current.id))
                {
                    completed.Add(current.id);
                    ObjectiveCompleted?.Invoke(current);
                    progressed = true;
                    if (IsMissionComplete) MissionCompleted?.Invoke(Mission);
                }
            }
        }

        ObjectiveDefinition FindObjective(string id)
        {
            foreach (var o in Mission.objectives) if (o.id == id) return o;
            return null;
        }
    }
}
