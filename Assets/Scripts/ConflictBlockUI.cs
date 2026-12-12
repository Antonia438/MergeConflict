using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeConflict
{
    // Se pone en un prefab de "bloque de conflicto" (panel con 2 textos y 3 botones)
    public class ConflictBlockUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text currentText;
        [SerializeField] private TMP_Text incomingText;
        [SerializeField] private TMP_InputField manualInput;
        [SerializeField] private Button acceptCurrentBtn;
        [SerializeField] private Button acceptIncomingBtn;
        [SerializeField] private Button manualMergeBtn;
        [SerializeField] private Image border;

        [Header("Pistas (opcional)")]
        [SerializeField] private Button hintButton;   // 4.º botón del prefab

        [SerializeField] private Color neonGreen = new Color(0.22f, 1f, 0.08f);
        [SerializeField] private Color errorRed = new Color(1f, 0.1f, 0.2f);
        [SerializeField] private Color lockedColor = new Color(0.25f, 0.3f, 0.25f);

        private ConflictBlock block;

        public void Setup(ConflictBlock b)
        {
            block = b;
            currentText.text = "<<<<<<< HEAD\n" + b.currentCode;
            incomingText.text = b.incomingCode + "\n>>>>>>> incoming";
            manualInput.text = b.currentCode + "\n" + b.incomingCode; // punto de partida editable
            manualInput.gameObject.SetActive(false);

            acceptCurrentBtn.onClick.AddListener(() => Submit(Resolution.AcceptCurrent));
            acceptIncomingBtn.onClick.AddListener(() => Submit(Resolution.AcceptIncoming));
            manualMergeBtn.onClick.AddListener(OnManualPressed);

            // Botón de pista: busca HintSystem en la escena, lo llama si existe
            if (hintButton != null)
            {
                bool hasHint = !string.IsNullOrWhiteSpace(b.hint);
                hintButton.gameObject.SetActive(hasHint);
                if (hasHint)
                    hintButton.onClick.AddListener(OnHintPressed);
            }

            GameManager.Instance.OnConflictResolved += HandleResolved;
            RefreshLock();
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnConflictResolved -= HandleResolved;
        }

        private bool solved;

        private void HandleResolved(ConflictBlock b, bool ok)
        {
            if (b == block && ok) solved = true;
            RefreshLock();
        }

        // Los bloques con dependencias pendientes se ven apagados y no se pueden pulsar
        private void RefreshLock()
        {
            if (solved) return;
            bool available = GameManager.Instance.IsAvailable(block);
            acceptCurrentBtn.interactable = acceptIncomingBtn.interactable = manualMergeBtn.interactable = available;
            if (hintButton != null) hintButton.interactable = available;
            border.color = available ? neonGreen : lockedColor;
        }

        private void OnHintPressed()
        {
            var hs = FindObjectOfType<HintSystem>();
            if (hs != null) hs.ShowHint(block);
            else GameManager.Instance?.EmitTerminalLine($"// pista: {block.hint}");
        }

        private bool editing;
        private void OnManualPressed()
        {
            if (!editing) { editing = true; manualInput.gameObject.SetActive(true); return; }
            Submit(Resolution.ManualMerge); // segundo clic = confirmar
        }

        private void Submit(Resolution r)
        {
            bool ok = GameManager.Instance.TryResolve(block, r, manualInput.text);
            border.color = ok ? neonGreen : errorRed;
            if (ok)
            {
                acceptCurrentBtn.interactable = acceptIncomingBtn.interactable = manualMergeBtn.interactable = false;
            }
        }
    }
}
