using UnityEngine;
using UnityEngine.SceneManagement;

namespace MergeConflict
{
    // Estado que sobrevive entre escenas (menú -> juego -> menú)
    public static class GameSession
    {
        public static LevelCatalog Catalog { get; private set; }
        public static int CurrentIndex { get; private set; } = -1;

        public static bool HasNext =>
            Catalog != null && CurrentIndex >= 0 && CurrentIndex + 1 < Catalog.levels.Count;

        public static void Play(LevelCatalog catalog, int index)
        {
            Catalog = catalog;
            CurrentIndex = index;
            SceneManager.LoadScene(catalog.gameSceneName);
        }

        // Devuelve el nivel elegido en el menú. Si arrancas la escena Game directamente
        // en el editor, devuelve false y el GameManager usa el nivel asignado en el Inspector.
        public static bool TryGetCurrentLevel(out LevelData level)
        {
            level = null;
            if (Catalog == null || CurrentIndex < 0 || CurrentIndex >= Catalog.levels.Count) return false;
            level = Catalog.levels[CurrentIndex];
            return true;
        }

        public static void Retry() { if (Catalog != null) Play(Catalog, CurrentIndex); else ReloadScene(); }

        public static void NextLevel()
        {
            if (HasNext && Catalog.IsUnlocked(CurrentIndex + 1)) Play(Catalog, CurrentIndex + 1);
            else ToMenu();
        }

        public static void ToMenu()
        {
            string menu = Catalog != null ? Catalog.menuSceneName : "LevelSelect";
            SceneManager.LoadScene(menu);
        }

        private static void ReloadScene() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
