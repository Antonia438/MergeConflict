using UnityEngine;
using UnityEngine.UI;

namespace MergeConflict
{
    // Ponlo en los paneles de victoria / derrota y asigna los botones que tengan
    public class EndPanelButtons : MonoBehaviour
    {
        [SerializeField] private Button nextButton;   // solo victoria
        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;

        void Awake()
        {
            if (retryButton) retryButton.onClick.AddListener(GameSession.Retry);
            if (menuButton) menuButton.onClick.AddListener(GameSession.ToMenu);
            if (nextButton) nextButton.onClick.AddListener(GameSession.NextLevel);
        }

        void OnEnable()
        {
            // Oculta "Siguiente" si no hay más niveles
            if (nextButton) nextButton.gameObject.SetActive(GameSession.HasNext);
        }
    }
}
