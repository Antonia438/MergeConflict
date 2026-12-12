using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeConflict
{
    public class LevelButtonUI : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text titleText;     // "01  Nivel 1"
        [SerializeField] private TMP_Text detailText;    // ramas / mejor tiempo
        [SerializeField] private TMP_Text starsText;     // "[*][*][ ]"
        [SerializeField] private GameObject lockedOverlay;

        public void Setup(LevelCatalog catalog, int index)
        {
            var level = catalog.levels[index];
            bool unlocked = catalog.IsUnlocked(index);
            var rec = SaveSystem.GetRecord(level.Id);

            titleText.text = $"{index + 1:00}  {level.levelName}";
            button.interactable = unlocked;
            if (lockedOverlay) lockedOverlay.SetActive(!unlocked);

            if (!unlocked)
            {
                detailText.text = "fatal: acceso denegado (resuelve el nivel anterior)";
                starsText.text = "[ ][ ][ ]";
            }
            else
            {
                string merge = $"git merge {level.branchIncoming} -> {level.branchCurrent}";
                detailText.text = (rec != null && rec.completed)
                    ? $"{merge}\nmejor: {FormatTime(rec.bestTime)}"
                    : merge;
                starsText.text = BuildStars(rec?.stars ?? 0);
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => GameSession.Play(catalog, index));
        }

        private static string BuildStars(int n)
        {
            string s = "";
            for (int i = 0; i < 3; i++) s += i < n ? "[*]" : "[ ]";
            return s;
        }

        private static string FormatTime(float t)
        {
            int m = Mathf.FloorToInt(t / 60f);
            int s = Mathf.FloorToInt(t % 60f);
            return $"{m:00}:{s:00}";
        }
    }
}
