using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>Lista de los 8 niveles del juego (1-7 + CDS). Se carga desde Resources para no depender de la escena actual.</summary>
    [CreateAssetMenu(menuName = "Aula 0/Catálogo de niveles", fileName = "LevelCatalog")]
    public class LevelCatalog : ScriptableObject
    {
        public const string ResourcePath = "LevelCatalog";

        public LevelDefinition[] levels;

        [Tooltip("Canciones del menú, la biblioteca, la persecución y cada nivel. La asigna «Aula 0 > Configurar música».")]
        public Aula0.Audio.MusicLibrary music;

        static LevelCatalog cached;
        public static LevelCatalog Instance => cached != null ? cached : (cached = Resources.Load<LevelCatalog>(ResourcePath));

        /// <summary>Nivel marcado como hub (la biblioteca), o null.</summary>
        public LevelDefinition Hub
        {
            get
            {
                if (levels == null) return null;
                foreach (var l in levels) if (l != null && l.isHub) return l;
                return null;
            }
        }

        public LevelDefinition Get(int levelIndex)
        {
            if (levels == null) return null;
            foreach (var l in levels) if (l != null && l.levelIndex == levelIndex) return l;
            return null;
        }
    }
}
