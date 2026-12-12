using System;
using System.Linq;
using UnityEngine;

namespace MergeConflict
{
    public class GameManager : MonoBehaviour
    {
        public enum State { Playing, Won, Lost }

        public static GameManager Instance { get; private set; }

        [SerializeField] private LevelData level;

        public State CurrentState { get; private set; } = State.Playing;
        public int Integrity { get; private set; }
        public LevelData Level => level;

        // La UI se suscribe a estos eventos
        public event Action<string> OnTerminalLine;     // para imprimir en la "terminal"
        public event Action<int, int> OnIntegrityChanged; // actual, máximo
        public event Action<ConflictBlock, bool> OnConflictResolved;
        public event Action OnVictory;
        public event Action OnDefeat;

        private readonly System.Collections.Generic.HashSet<string> solved = new();
        private float timer;
        public float Elapsed { get; private set; }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            if (GameSession.TryGetCurrentLevel(out var selected)) level = selected;
        }

        public void StartLevel(LevelData data)
        {
            level = data;
            solved.Clear();
            Integrity = level.maxIntegrity;
            timer = level.timeLimitSeconds;
            Elapsed = 0f;
            CurrentState = State.Playing;

            Print($"$ git checkout {level.branchCurrent}");
            foreach (var step in level.preSteps) Print($"$ {step}");
            Print($"$ git merge {level.branchIncoming}");
            Print($"CONFLICTO: {TotalConflicts()} conflicto(s) encontrado(s). Resuelvelos y haz commit.");
            if (level.tutorialLines != null)
                foreach (var line in level.tutorialLines) Print(line);
            OnIntegrityChanged?.Invoke(Integrity, level.maxIntegrity);
        }

        void Update()
        {
            if (CurrentState != State.Playing) return;
            Elapsed += Time.deltaTime;

            if (level.timeLimitSeconds <= 0f) return;
            timer -= Time.deltaTime;
            if (timer <= 0f) Lose("timeout: tiempo agotado, merge abortado");
        }

        public bool TryResolve(ConflictBlock block, Resolution choice, string manualText = "")
        {
            if (CurrentState != State.Playing || solved.Contains(block.id)) return false;

            if (!IsAvailable(block))
            {
                var missing = string.Join(", ", block.dependsOn.Where(d => !solved.Contains(d)));
                Print($"error: {block.id} bloqueado. Resuelve primero: {missing}");
                return false;   // sin penalización: es un bloqueo, no un error de resolución
            }

            bool ok = Validate(block, choice, manualText);
            if (ok) solved.Add(block.id); // registrar antes del evento para que ConflictBlockUI.RefreshLock() desbloquee dependientes

            OnConflictResolved?.Invoke(block, ok);

            if (ok)
            {
                Print($"$ git add  # {block.id} resuelto ({ChoiceLabel(choice)})");
                if (solved.Count >= TotalConflicts()) Win();
            }
            else
            {
                Integrity -= block.damageOnFail;
                Print($"error: resolucion incorrecta en {block.id}. Integridad del repo: {Mathf.Max(Integrity,0)}/{level.maxIntegrity}");
                OnIntegrityChanged?.Invoke(Mathf.Max(Integrity, 0), level.maxIntegrity);
                if (Integrity <= 0) Lose("fatal: repositorio corrupto");
            }
            return ok;
        }

        public bool IsAvailable(ConflictBlock b) => b.dependsOn.All(d => solved.Contains(d));

        private bool Validate(ConflictBlock b, Resolution choice, string manualText)
        {
            if (choice != b.correctResolution) return false;
            if (choice != Resolution.ManualMerge) return true;

            string text = manualText ?? "";
            if (b.forbiddenTokens.Any(t => text.Contains(t))) return false;
            return b.requiredTokens.All(t => Normalize(text).Contains(Normalize(t)));
        }

        private static string Normalize(string s) =>
            string.Concat((s ?? "").Where(c => !char.IsWhiteSpace(c)));

        private int TotalConflicts() => level.files.Sum(f => f.conflicts.Count);

        private void Win()
        {
            CurrentState = State.Won;
            SaveSystem.RecordCompletion(level.Id, Integrity, level.maxIntegrity, Elapsed);
            Print("$ git commit -m \"Merge " + level.branchIncoming + "\"");
            Print("Merge completado con exito (estrategia 'ort'). LISTO.");
            OnVictory?.Invoke();
        }

        private static string ChoiceLabel(Resolution r)
        {
            switch (r)
            {
                case Resolution.AcceptCurrent:  return "Aceptar HEAD";
                case Resolution.AcceptIncoming: return "Aceptar entrante";
                case Resolution.ManualMerge:    return "Merge manual";
                default:                        return r.ToString();
            }
        }

        private void Lose(string reason)
        {
            CurrentState = State.Lost;
            Print(reason);
            OnDefeat?.Invoke();
        }

        private void Print(string line) => OnTerminalLine?.Invoke(line);

        // ── API pública para sistemas externos (HintSystem, etc.) ─────────────

        /// <summary>Emite una línea en la terminal desde cualquier sistema externo.</summary>
        public void EmitTerminalLine(string line) => Print(line);

        /// <summary>
        /// Descuenta integridad como coste de pedir una pista.
        /// No puede dejar la integridad por debajo de 0 de forma silenciosa:
        /// si llega a 0 dispara la derrota igual que un fallo normal.
        /// </summary>
        public void ApplyHintCost(int cost)
        {
            if (CurrentState != State.Playing || cost <= 0) return;
            Integrity = Mathf.Max(0, Integrity - cost);
            OnIntegrityChanged?.Invoke(Integrity, level.maxIntegrity);
            if (Integrity <= 0) Lose("fatal: repositorio corrupto");
        }
    }
}
