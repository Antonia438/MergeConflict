using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MergeConflict
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text playButtonLabel;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private string levelSelectSceneName = "LevelSelect";

        void Start()
        {
            if (playButton) playButton.onClick.AddListener(OnPlayPressed);
            if (levelSelectButton) levelSelectButton.onClick.AddListener(OnLevelSelectPressed);
            if (quitButton) quitButton.onClick.AddListener(OnQuitPressed);

            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (catalog == null) return;

            int total = 0, done = 0;
            for (int i = 0; i < catalog.levels.Count; i++)
            {
                var lvl = catalog.levels[i];
                if (lvl == null) continue;
                total++;
                if (SaveSystem.IsCompleted(lvl.Id)) done++;
            }

            if (statusText)
                statusText.text = $"$ git status  // {done}/{total} ramas fusionadas";

            if (playButtonLabel)
                playButtonLabel.text = done > 0 && done < total ? "[ CONTINUAR ]" : "[ JUGAR ]";
        }

        public void OnPlayPressed()
        {
            if (catalog == null || catalog.levels.Count == 0)
            {
                OnLevelSelectPressed();
                return;
            }

            // Busca el primer nivel desbloqueado y aún sin completar; si todos están hechos, abre el 1.º
            int target = -1;
            int firstValid = -1;
            for (int i = 0; i < catalog.levels.Count; i++)
            {
                var lvl = catalog.levels[i];
                if (lvl == null) continue;
                if (firstValid < 0) firstValid = i;
                if (catalog.IsUnlocked(i) && !SaveSystem.IsCompleted(lvl.Id))
                {
                    target = i;
                    break;
                }
            }

            if (target < 0) target = firstValid;
            if (target >= 0) GameSession.Play(catalog, target);
            else OnLevelSelectPressed();
        }

        public void OnLevelSelectPressed()
        {
            string scene = catalog != null && !string.IsNullOrEmpty(catalog.menuSceneName)
                ? catalog.menuSceneName
                : levelSelectSceneName;
            SceneManager.LoadScene(scene);
        }

        public void OnQuitPressed()
        {
            Debug.Log("[MainMenu] Saliendo del juego...");
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
