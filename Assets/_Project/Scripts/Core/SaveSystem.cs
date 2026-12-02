using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Aula0.Core
{
    [Serializable]
    public class SaveData
    {
        public int currentLevel = 1;
        public bool checkpointReached;
        public List<string> notes = new List<string>();

        // --- Dificultad y progreso de la partida (añadido con los niveles 1-2) ---
        [Tooltip("Dificultad elegida (0 fácil, 1 medio, 2 difícil). Los guardados antiguos cuentan como difícil.")]
        public int difficulty = 2;
        /// <summary>Objetos clave que lleva el jugador (cámara, linterna, hoja). Pasan de un nivel a otro.</summary>
        public List<string> items = new List<string>();
        /// <summary>Último nivel superado dentro de la vuelta a la biblioteca (0 = ninguno).</summary>
        public int levelsCompleted;
        /// <summary>Nivel del que acaba de volver el jugador a la biblioteca (0 = no viene de ningún nivel).</summary>
        public int returnFromLevel;
        /// <summary>Puerta de la biblioteca por la que entró al último nivel (el jugador reaparece en esa sala).</summary>
        public string lastDoorId = "";
    }

    /// <summary>
    /// Autoguardado en JSON. El único checkpoint es el Nivel 6 (Rectoría) y se marca al ENTRAR a él
    /// (<see cref="SetCurrentLevel"/>, plan de balanceo §7): atrapado antes se reinicia en el Nivel 1 con el equipo
    /// inicial; atrapado dentro de Rectoría o después, se reinicia en el 6 conservando el equipo. Lo verifica Level06PlayTest.
    /// </summary>
    public static class SaveSystem
    {
        public const int CheckpointLevel = 6;

        static SaveData data;
        static string FilePath => Path.Combine(Application.persistentDataPath, "aula0_save.json");

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static bool HasSave => File.Exists(FilePath);
        public static int RestartLevelIndex => Data.checkpointReached ? CheckpointLevel : 1;

        public static void Load()
        {
            data = new SaveData();
            try
            {
                if (File.Exists(FilePath)) data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) ?? new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] No se pudo leer el guardado: " + e.Message);
            }
        }

        public static void Save()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning("[SaveSystem] No se pudo guardar: " + e.Message); }
        }

        public static Difficulty CurrentDifficulty => (Difficulty)Mathf.Clamp(Data.difficulty, 0, 2);

        /// <summary>Partida nueva: la dificultad decide con qué objetos empieza el jugador.</summary>
        public static void NewGame(Difficulty difficulty)
        {
            data = new SaveData { difficulty = (int)difficulty };
            data.items.AddRange(DifficultyInfo.StartingItems(difficulty));
            Save();
        }

        public static void NewGame() => NewGame(Difficulty.Hard);

        /// <summary>Reinicio desde el Nivel 1 tras ser atrapado: mismo equipo inicial y biblioteca otra vez por resolver.</summary>
        public static void RestartRun()
        {
            var d = CurrentDifficulty;
            Data.items.Clear();
            Data.items.AddRange(DifficultyInfo.StartingItems(d));
            Data.levelsCompleted = 0;
            Data.returnFromLevel = 0;
            Data.lastDoorId = "";
            Save();
        }

        public static bool HasItem(string id) => !string.IsNullOrEmpty(id) && Data.items.Contains(id);

        public static void AddItem(string id)
        {
            if (string.IsNullOrEmpty(id) || Data.items.Contains(id)) return;
            Data.items.Add(id);
            Save();
        }

        public static void RemoveItem(string id)
        {
            if (Data.items.Remove(id)) Save();
        }

        /// <summary>El jugador cruza una puerta de la biblioteca hacia el siguiente nivel.</summary>
        public static void EnterLevelThrough(string doorId, int hubLevel)
        {
            Data.lastDoorId = doorId ?? "";
            Data.returnFromLevel = 0;
            Data.levelsCompleted = Mathf.Max(Data.levelsCompleted, hubLevel);
            Save();
        }

        /// <summary>El jugador superó un nivel y vuelve a la biblioteca.</summary>
        public static void CompleteLevel(int level)
        {
            Data.levelsCompleted = Mathf.Max(Data.levelsCompleted, level);
            Data.returnFromLevel = level;
            Save();
        }

        public static void SetCurrentLevel(int level)
        {
            Data.currentLevel = level;
            if (level >= CheckpointLevel) Data.checkpointReached = true;
            Save();
        }

        public static void RegisterNote(string id)
        {
            if (Data.notes.Contains(id)) return;
            Data.notes.Add(id);
            Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => data = null;
    }
}
