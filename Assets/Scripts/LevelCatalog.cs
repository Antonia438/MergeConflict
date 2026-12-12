using System.Collections.Generic;
using UnityEngine;

namespace MergeConflict
{
    [CreateAssetMenu(menuName = "MergeConflict/Level Catalog")]
    public class LevelCatalog : ScriptableObject
    {
        public List<LevelData> levels = new List<LevelData>();
        public string menuSceneName = "LevelSelect";
        public string gameSceneName = "Game";

        [Tooltip("Solo para pruebas: desbloquea todos los niveles")]
        public bool unlockAll = false;

        public bool IsUnlocked(int index)
        {
            if (index < 0 || index >= levels.Count || levels[index] == null) return false;
            if (unlockAll) return true;

            // Se desbloquea al completar el nivel anterior (ignorando ranuras vacías)
            for (int i = index - 1; i >= 0; i--)
                if (levels[i] != null) return SaveSystem.IsCompleted(levels[i].Id);
            return true;   // es el primer nivel válido
        }
    }
}
