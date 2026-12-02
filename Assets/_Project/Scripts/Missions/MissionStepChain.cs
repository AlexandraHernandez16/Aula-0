using System;
using UnityEngine;
using Aula0.Core;
using Aula0.Inventory;
using Aula0.Player;

namespace Aula0.Missions
{
    /// <summary>
    /// Pasos internos de una sola tarea principal (contrato de misión, plan de balanceo §4): los pasos no son objetivos,
    /// se encadenan con bloqueos físicos. Cada paso se cumple al leer una nota (<see cref="Step.noteId"/>) o al tener un
    /// objeto (<see cref="Step.itemId"/>); entonces activa lo que desbloquea (el siguiente objeto a usar) y desactiva lo que
    /// ya no hace falta. Los pasos van en orden y muestran el progreso junto al objetivo («(1/3)»). El último paso
    /// (p. ej. el sello) suele completar el objetivo por su cuenta con <c>Interactable.completesObjectiveId</c>.
    /// Ejemplo: Rectoría (registro → expediente 06-R → sello) con el objetivo <c>stamp_expediente</c>.
    /// </summary>
    [DefaultExecutionOrder(100)] // después de LevelManager.Start (que arranca la misión)
    public class MissionStepChain : MonoBehaviour
    {
        [Serializable]
        public class Step
        {
            [Tooltip("Nombre del paso (solo para el inspector y los informes).")]
            public string label;
            [Tooltip("Se cumple al leer esta nota (id de NoteDefinition). Vacío = no aplica.")]
            public string noteId;
            [Tooltip("Se cumple al tener este objeto (id de ItemDefinition). Vacío = no aplica.")]
            public string itemId;
            [Tooltip("Se activan al cumplir el paso (lo que desbloquea el siguiente).")]
            public GameObject[] activate;
            [Tooltip("Se desactivan al cumplir el paso.")]
            public GameObject[] deactivate;
            [Tooltip("Aviso breve al cumplir el paso (vacío = ninguno).")]
            public string toast;
        }

        [Tooltip("Objetivo de misión al que pertenecen los pasos (para mostrar el progreso).")]
        [SerializeField] string objectiveId;
        [Tooltip("Total de pasos de la tarea, contando el último que completa el objetivo (p. ej. 3 con el sello).")]
        [SerializeField] int totalSteps = 3;
        [SerializeField] Step[] steps;

        PlayerInventory inventory;
        int done;

        /// <summary>Pasos cumplidos (para pruebas).</summary>
        public int StepsDone => done;

        void Start()
        {
            var player = PlayerRoot.Instance;
            inventory = player != null ? player.Inventory : null;
            GameEvents.NoteRead += OnNoteRead;
            if (inventory != null) inventory.ItemAdded += OnItemAdded;
            Advance(false);
            ShowProgress();
        }

        void OnDestroy()
        {
            GameEvents.NoteRead -= OnNoteRead;
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
        }

        void OnNoteRead(NoteDefinition note) => Advance(true);
        void OnItemAdded(ItemDefinition item) => Advance(true);

        bool IsMet(Step s)
        {
            if (inventory == null) return false;
            if (!string.IsNullOrEmpty(s.noteId) && inventory.HasNote(s.noteId)) return true;
            if (!string.IsNullOrEmpty(s.itemId) && inventory.HasItem(s.itemId)) return true;
            return false;
        }

        void Advance(bool announce)
        {
            if (steps == null) return;
            bool changed = false;
            while (done < steps.Length && IsMet(steps[done]))
            {
                var s = steps[done];
                if (s.deactivate != null) foreach (var go in s.deactivate) if (go != null) go.SetActive(false);
                if (s.activate != null) foreach (var go in s.activate) if (go != null) go.SetActive(true);
                if (announce && !string.IsNullOrEmpty(s.toast)) GameEvents.RaiseToast(s.toast);
                done++;
                changed = true;
            }
            if (changed) ShowProgress();
        }

        void ShowProgress()
        {
            var mm = MissionManager.Instance;
            if (mm == null || string.IsNullOrEmpty(objectiveId)) return;
            mm.SetProgress(objectiveId, Mathf.Min(done, totalSteps), Mathf.Max(totalSteps, done));
        }
    }
}
