using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace MergeConflict
{
    /// <summary>
    /// Sistema de pistas: cada pista cuesta hintCostIntegrity puntos de integridad.
    /// Adjunta este componente al mismo GameObject que UIController,
    /// o a cualquier GameObject activo en la escena Game.
    /// </summary>
    public class HintSystem : MonoBehaviour
    {
        [Header("Configuración")]
        [Tooltip("Coste en integridad por pedir una pista. 0 = gratis.")]
        public int hintCostIntegrity = 1;

        [Header("Panel de pistas (opcional)")]
        [Tooltip("Panel que muestra la pista actual. Se activa/desactiva automáticamente.")]
        public GameObject hintPanel;
        [Tooltip("Texto donde se escribe la pista.")]
        public TMP_Text hintText;
        [Tooltip("Botón de cerrar el panel de pista.")]
        public Button closeButton;

        [Header("Duración auto-cierre (0 = manual)")]
        public float autoCloseSeconds = 0f;

        // Referencia al GameManager singleton
        private GameManager gm;

        // Bloque para el que se mostró la última pista
        private ConflictBlock currentBlock;

        // Corrutina de auto-cierre activa
        private Coroutine autoCloseCoroutine;

        // ── Ciclo de vida ────────────────────────────────────────────────────

        private void Awake()
        {
            gm = GameManager.Instance;
        }

        private void Start()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseHintPanel);

            if (hintPanel != null)
                hintPanel.SetActive(false);
        }

        // ── API pública ──────────────────────────────────────────────────────

        /// <summary>
        /// Muestra la pista del bloque indicado y descuenta integridad si costosa > 0.
        /// Llama desde ConflictBlockUI.hintButton.onClick.
        /// </summary>
        public void ShowHint(ConflictBlock block)
        {
            if (block == null) return;

            if (string.IsNullOrWhiteSpace(block.hint))
            {
                GameManager.Instance?.EmitTerminalLine("// no hay pista disponible para este conflicto");
                return;
            }

            currentBlock = block;
            if (gm == null) gm = GameManager.Instance;

            bool freeHints = gm != null && gm.Level != null && gm.Level.freeHints;

            // Descontar integridad si tiene coste (salvo niveles con pistas gratis)
            if (!freeHints && hintCostIntegrity > 0 && gm != null)
            {
                gm.ApplyHintCost(hintCostIntegrity);
                gm.EmitTerminalLine($"// coste de pista: -{hintCostIntegrity} integridad");
            }
            else if (freeHints)
            {
                gm.EmitTerminalLine("// pista gratis (tutorial)");
            }

            // Emitir en la terminal también
            GameManager.Instance?.EmitTerminalLine($"// pista: {block.hint}");

            // Mostrar en panel si existe
            if (hintPanel != null && hintText != null)
            {
                hintText.text = block.hint;
                hintPanel.SetActive(true);

                if (autoCloseSeconds > 0f)
                {
                    if (autoCloseCoroutine != null)
                        StopCoroutine(autoCloseCoroutine);
                    autoCloseCoroutine = StartCoroutine(AutoClose(autoCloseSeconds));
                }
            }
        }

        /// <summary>Cierra el panel de pistas manualmente.</summary>
        public void CloseHintPanel()
        {
            if (autoCloseCoroutine != null)
            {
                StopCoroutine(autoCloseCoroutine);
                autoCloseCoroutine = null;
            }
            if (hintPanel != null)
                hintPanel.SetActive(false);
        }

        // ── Privado ──────────────────────────────────────────────────────────

        private IEnumerator AutoClose(float delay)
        {
            yield return new WaitForSeconds(delay);
            CloseHintPanel();
        }
    }
}
