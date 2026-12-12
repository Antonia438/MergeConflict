using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MergeConflict
{
    public class LevelSelectMenu : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private Transform buttonsContainer;
        [SerializeField] private LevelButtonUI levelButtonPrefab;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Button resetButton;
        [SerializeField] private TMP_Text resetButtonLabel;
        [SerializeField] private Button backButton;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private bool confirmingReset;

        void Start()
        {
            resetButton.onClick.AddListener(OnResetPressed);
            if (backButton) backButton.onClick.AddListener(OnBackPressed);
            Refresh();
        }

        private void OnBackPressed() => SceneManager.LoadScene(mainMenuSceneName);

        private void Refresh()
        {
            foreach (Transform c in buttonsContainer) Destroy(c.gameObject);

            int total = 0, done = 0;
            for (int i = 0; i < catalog.levels.Count; i++)
            {
                var level = catalog.levels[i];
                if (level == null)
                {
                    Debug.LogWarning($"[LevelSelect] La ranura {i} del catálogo '{catalog.name}' está vacía (None). Asigna un LevelData o elimínala.");
                    continue;
                }
                Instantiate(levelButtonPrefab, buttonsContainer).Setup(catalog, i);
                total++;
                if (SaveSystem.IsCompleted(level.Id)) done++;
            }

            progressText.text = $"$ git log --merged\n{done}/{total} ramas fusionadas";
            confirmingReset = false;
            resetButtonLabel.text = "rm -rf progreso";
        }

        // Doble pulsación para no borrar el progreso por accidente
        private void OnResetPressed()
        {
            if (!confirmingReset)
            {
                confirmingReset = true;
                resetButtonLabel.text = "seguro? (pulsa de nuevo)";
                CancelInvoke(nameof(CancelReset));
                Invoke(nameof(CancelReset), 3f);
                return;
            }
            SaveSystem.ResetAll();
            Refresh();
        }

        private void CancelReset()
        {
            confirmingReset = false;
            resetButtonLabel.text = "rm -rf progreso";
        }
    }
}
