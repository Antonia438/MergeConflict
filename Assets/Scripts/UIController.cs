using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeConflict
{
    public class UIController : MonoBehaviour
    {
        [Header("Terminal")]
        [SerializeField] private TMP_Text terminalText;
        [SerializeField] private ScrollRect terminalScroll;
        [SerializeField] private float charsPerSecond = 60f;
        [SerializeField] private float lineDelay = 0.08f;
        [SerializeField] private float cursorBlinkRate = 0.5f;
        [SerializeField] private AudioSource keySound;       // opcional
        [SerializeField] private AudioClip[] keyClips;        // opcional

        [Header("Tablero")]
        [SerializeField] private Transform blocksContainer;
        [SerializeField] private ConflictBlockUI blockPrefab;
        [SerializeField] private TMP_Text fileHeaderPrefab;

        [Header("HUD")]
        [SerializeField] private Image integrityFill;        // Image tipo Filled
        [SerializeField] private TMP_Text integrityLabel;
        [SerializeField] private Button backButton;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;

        [Header("Colores (hex)")]
        [SerializeField] private string neon = "#39FF14";
        [SerializeField] private string error = "#FF1A33";
        [SerializeField] private string dim = "#1F9A0A";

        private readonly Queue<string> pending = new Queue<string>();
        private readonly StringBuilder history = new StringBuilder();
        private Coroutine typer;
        private bool skipRequested;
        private bool cursorOn = true;
        private string currentTyping = "";   // línea que se está escribiendo (para mostrar cursor)

        void Start()
        {
            var gm = GameManager.Instance;
            gm.OnTerminalLine += Enqueue;
            gm.OnIntegrityChanged += UpdateIntegrity;
            gm.OnVictory += () => StartCoroutine(ShowPanelAfterTyping(victoryPanel));
            gm.OnDefeat += () => StartCoroutine(ShowPanelAfterTyping(defeatPanel));

            victoryPanel.SetActive(false);
            defeatPanel.SetActive(false);
            if (backButton) backButton.onClick.AddListener(GameSession.ToMenu);

            BuildBoard(gm.Level);
            StartCoroutine(CursorBlink());
            typer = StartCoroutine(TypeLoop());

            gm.StartLevel(gm.Level);   // arranca DESPUÉS de suscribirnos
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                GameSession.ToMenu();
                return;
            }
            // Clic o Espacio = completar la línea actual al instante
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) skipRequested = true;
        }

        // ---------- Tablero ----------
        private void BuildBoard(LevelData level)
        {
            foreach (Transform c in blocksContainer) Destroy(c.gameObject);

            foreach (var file in level.files)
            {
                var header = Instantiate(fileHeaderPrefab, blocksContainer);
                header.text = $"// {file.fileName}";
                foreach (var conflict in file.conflicts)
                    Instantiate(blockPrefab, blocksContainer).Setup(conflict);
            }
        }

        // ---------- HUD ----------
        private void UpdateIntegrity(int current, int max)
        {
            float t = max > 0 ? (float)current / max : 0f;
            if (integrityFill) integrityFill.fillAmount = t;
            if (integrityLabel) integrityLabel.text = $"INTEGRIDAD DEL REPO {current}/{max}";
        }

        private IEnumerator ShowPanelAfterTyping(GameObject panel)
        {
            // Espera a que la terminal termine de escribir el mensaje final
            while (pending.Count > 0 || currentTyping.Length > 0) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            panel.SetActive(true);
        }

        // ---------- Terminal / máquina de escribir ----------
        private void Enqueue(string line) => pending.Enqueue(line);

        private IEnumerator TypeLoop()
        {
            while (true)
            {
                if (pending.Count == 0)
                {
                    RefreshText();       // mantiene el cursor parpadeando en reposo
                    yield return null;
                    continue;
                }

                string raw = pending.Dequeue();
                string line = Colorize(raw);
                currentTyping = line;
                skipRequested = false;

                // Se escribe el texto completo y se revela con maxVisibleCharacters:
                // así las etiquetas <color> no se "escriben" letra por letra.
                terminalText.text = history + line;
                terminalText.ForceMeshUpdate();
                int total = terminalText.textInfo.characterCount;
                int start = total - VisibleLength(line);
                float acc = 0f;
                int shown = start;

                while (shown < total)
                {
                    if (skipRequested) { shown = total; }
                    else
                    {
                        acc += Time.unscaledDeltaTime * charsPerSecond;
                        int step = Mathf.FloorToInt(acc);
                        if (step > 0) { shown = Mathf.Min(total, shown + step); acc -= step; PlayKey(); }
                    }
                    terminalText.maxVisibleCharacters = shown;
                    ScrollToBottom();
                    yield return null;
                }

                history.Append(line).Append('\n');
                currentTyping = "";
                terminalText.maxVisibleCharacters = int.MaxValue;
                RefreshText();
                ScrollToBottom();

                if (!skipRequested) yield return new WaitForSecondsRealtime(lineDelay);
            }
        }

        private void RefreshText()
        {
            terminalText.maxVisibleCharacters = int.MaxValue;
            terminalText.text = history + (cursorOn ? "<color=" + neon + ">█</color>" : " ");
        }

        private IEnumerator CursorBlink()
        {
            var wait = new WaitForSecondsRealtime(cursorBlinkRate);
            while (true) { cursorOn = !cursorOn; yield return wait; }
        }

        // Colorea según el contenido de la línea
        private string Colorize(string s)
        {
            if (s.StartsWith("$")) return $"<color={neon}>{s}</color>";
            if (s.StartsWith("error") || s.StartsWith("fatal") || s.StartsWith("timeout"))
                return $"<color={error}>{s}</color>";
            return $"<color={dim}>{s}</color>";
        }

        // Longitud sin etiquetas de rich text
        private static int VisibleLength(string s)
        {
            int n = 0; bool inTag = false;
            foreach (char c in s)
            {
                if (c == '<') inTag = true;
                else if (c == '>') inTag = false;
                else if (!inTag) n++;
            }
            return n;
        }

        private void PlayKey()
        {
            if (keySound && keyClips != null && keyClips.Length > 0)
                keySound.PlayOneShot(keyClips[Random.Range(0, keyClips.Length)], 0.4f);
        }

        private void ScrollToBottom()
        {
            if (!terminalScroll) return;
            Canvas.ForceUpdateCanvases();
            terminalScroll.verticalNormalizedPosition = 0f;
        }
    }
}
