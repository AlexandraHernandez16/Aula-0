using System;
using UnityEngine;

namespace Aula0.Audio
{
    /// <summary>
    /// Canciones del juego (separadas de <see cref="AudioLibrary"/>, que es solo de efectos y ambiente). La usa
    /// <see cref="MusicDirector"/> y la referencia <c>LevelCatalog.music</c>. La crea y rellena
    /// «Aula 0 > Configurar música» (solo llena los campos vacíos: los cambios hechos a mano se conservan).
    /// Cualquier campo vacío es seguro: esa escena simplemente no tiene música.
    /// </summary>
    [CreateAssetMenu(menuName = "Aula 0/Biblioteca de música", fileName = "MusicLibrary")]
    public class MusicLibrary : ScriptableObject
    {
        [Serializable]
        public struct LevelTrack
        {
            [Tooltip("Índice del nivel (2-8). La biblioteca (hub) usa 'hub' y no hace falta listarla aquí.")]
            public int levelIndex;
            public AudioClip clip;
        }

        [Header("Pistas fijas")]
        [Tooltip("Menú principal.")]
        public AudioClip menu;
        [Tooltip("Biblioteca (Nivel 1, el hub).")]
        public AudioClip hub;
        [Tooltip("Mientras un profesor hostil (o el guardia) te persigue. Sustituye a la pista del nivel con un fundido.")]
        public AudioClip chase;

        [Header("Pista de cada nivel")]
        public LevelTrack[] levels;

        [Header("Volumen de cada tipo de pista (se multiplica por el volumen de música de las opciones)")]
        [Range(0f, 1f)] public float menuVolume = 1f;
        [Range(0f, 1f)]
        public float hubVolume = 1f;
        [Range(0f, 1f)]
        public float levelVolume = 1f;
        [Range(0f, 1f)] public float chaseVolume = 1f;

        /// <summary>Pista del nivel indicado, o null si no tiene.</summary>
        public AudioClip ClipFor(int levelIndex)
        {
            if (levels == null) return null;
            foreach (var t in levels) if (t.levelIndex == levelIndex) return t.clip;
            return null;
        }
    }
}
