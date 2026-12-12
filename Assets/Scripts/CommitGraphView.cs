using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeConflict
{
    public class CommitGraphView : MonoBehaviour
    {
        [Header("Estructura")]
        [SerializeField] private GameObject panelRoot;          // se oculta en niveles sin grafo
        [SerializeField] private RectTransform content;          // Content de un ScrollRect
        [SerializeField] private RectTransform edgesRoot;        // hijos de content (edges se dibujan debajo)
        [SerializeField] private RectTransform nodesRoot;
        [SerializeField] private TMP_Text titleText;             // opcional: "$ git cherry-pick ..."

        [Header("Prefabs")]
        [SerializeField] private CommitNodeUI nodePrefab;
        [SerializeField] private Image edgePrefab;               // una Image blanca/plana
        [SerializeField] private TMP_Text branchLabelPrefab;

        [Header("Layout")]
        [SerializeField] private float spacingX = 150f;
        [SerializeField] private float spacingY = 120f;
        [SerializeField] private float padding = 70f;
        [SerializeField] private float labelColumnWidth = 150f;
        [SerializeField] private float edgeThickness = 4f;
        [SerializeField] private float ghostAlpha = 0.28f;

        private class EdgeView { public Image img; public string childId; public Color color; }

        private readonly Dictionary<string, CommitNodeUI> nodes = new Dictionary<string, CommitNodeUI>();
        private readonly List<EdgeView> edges = new List<EdgeView>();
        private readonly HashSet<string> resolved = new HashSet<string>();
        private CommitGraphData graph;

        void Start()
        {
            var gm = GameManager.Instance;
            graph = gm.Level.graph;

            if (graph == null || !graph.HasContent)
            {
                panelRoot.SetActive(false);
                return;
            }

            panelRoot.SetActive(true);
            Build(gm.Level);
            gm.OnConflictResolved += HandleConflictResolved;
            gm.OnVictory += HandleVictory;
        }

        void OnDestroy()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnConflictResolved -= HandleConflictResolved;
            GameManager.Instance.OnVictory -= HandleVictory;
        }

        // ---------- Construcción ----------
        private void Build(LevelData level)
        {
            nodes.Clear();
            edges.Clear();

            foreach (var rt in new[] { content, edgesRoot, nodesRoot })
            {
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            }
            edgesRoot.anchoredPosition = nodesRoot.anchoredPosition = Vector2.zero;
            foreach (Transform c in edgesRoot) Destroy(c.gameObject);
            foreach (Transform c in nodesRoot) Destroy(c.gameObject);

            if (titleText) titleText.text = $"$ git {OperationName(level.operation)}  {level.branchIncoming} -> {level.branchCurrent}";

            var colors = graph.branches.ToDictionary(b => b.name, b => b.color);
            int maxCol = graph.commits.Max(c => c.column);
            int maxLane = graph.commits.Max(c => c.lane);
            content.sizeDelta = new Vector2(
                labelColumnWidth + padding * 2 + maxCol * spacingX,
                padding * 2 + maxLane * spacingY);

            // Etiquetas de rama (ancladas arriba-izquierda como Position() para alinear con cada carril)
            foreach (var b in graph.branches)
            {
                var label = Instantiate(branchLabelPrefab, nodesRoot);
                var rt = label.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1f);
                rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = new Vector2(8f, -(padding + b.lane * spacingY));
                label.text = b.name;
                label.color = b.color;
            }

            // Nodos
            foreach (var c in graph.commits)
            {
                Color col = colors.TryGetValue(c.branch, out var cc) ? cc : Color.green;
                var ui = Instantiate(nodePrefab, nodesRoot);
                var rt = (RectTransform)ui.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = Position(c);
                ui.Setup(c, col);
                nodes[c.id] = ui;
            }

            // Aristas (hijo -> padre)
            foreach (var c in graph.commits)
            {
                foreach (var pid in c.parents)
                {
                    if (!nodes.TryGetValue(pid, out var parentUI)) { Debug.LogWarning($"[Graph] Padre '{pid}' no existe (commit {c.id})"); continue; }
                    edges.Add(CreateEdge(Position(parentUI.Data), Position(c), colors.TryGetValue(c.branch, out var ec) ? ec : Color.green, c.id));
                }
            }

            ValidateConflictIds(level);
            RefreshStates(false);
        }

        private Vector2 Position(CommitNode n) =>
            new Vector2(labelColumnWidth + padding + n.column * spacingX, -(padding + n.lane * spacingY));

        private EdgeView CreateEdge(Vector2 from, Vector2 to, Color color, string childId)
        {
            var img = Instantiate(edgePrefab, edgesRoot);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 0.5f);          // la arista crece desde el origen
            Vector2 d = to - from;
            rt.anchoredPosition = from;
            rt.sizeDelta = new Vector2(d.magnitude, edgeThickness);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            img.color = color;
            return new EdgeView { img = img, childId = childId, color = color };
        }

        private void ValidateConflictIds(LevelData level)
        {
            var known = new HashSet<string>(level.files.SelectMany(f => f.conflicts).Select(c => c.id));
            foreach (var n in graph.commits)
                foreach (var id in n.conflictIds)
                    if (!known.Contains(id))
                        Debug.LogWarning($"[Graph] El commit {n.id} apunta al conflicto '{id}', que no existe en los archivos del nivel.");
        }

        // ---------- Estados ----------
        private void RefreshStates(bool animate)
        {
            foreach (var kv in nodes)
            {
                var d = kv.Value.Data;
                bool ghost = !string.IsNullOrEmpty(d.revealAfter) && !resolved.Contains(d.revealAfter);
                bool pending = d.conflictIds.Any(id => !resolved.Contains(id));
                bool hadConflicts = d.conflictIds.Count > 0;

                NodeState prev = kv.Value.State;
                NodeState next = ghost ? NodeState.Ghost
                               : pending ? NodeState.Pending
                               : hadConflicts ? NodeState.Resolved
                               : NodeState.Normal;

                bool changed = kv.Value.SetState(next);
                if (animate && changed && (next == NodeState.Resolved || prev == NodeState.Ghost))
                    kv.Value.Punch();
            }

            // Las aristas heredan la transparencia de su nodo hijo
            foreach (var e in edges)
            {
                bool ghost = nodes[e.childId].State == NodeState.Ghost;
                var c = e.color; c.a = ghost ? ghostAlpha : 1f;
                e.img.color = c;
            }
        }

        private void HandleConflictResolved(ConflictBlock block, bool ok)
        {
            if (ok)
            {
                resolved.Add(block.id);
                RefreshStates(true);
            }
            else
            {
                foreach (var n in nodes.Values)
                    if (n.Data.conflictIds.Contains(block.id)) n.Shake();
            }
        }

        private void HandleVictory() => StartCoroutine(VictoryWave());

        private IEnumerator VictoryWave()
        {
            foreach (var n in nodes.Values.OrderBy(n => n.Data.column))
            {
                if (n.Data.orphanedOnWin) n.FadeOut(); else n.Punch();
                yield return new WaitForSecondsRealtime(0.08f);
            }
        }

        private static string OperationName(GitOperation op)
        {
            switch (op)
            {
                case GitOperation.Rebase: return "rebase";
                case GitOperation.CherryPick: return "cherry-pick";
                case GitOperation.DivergentMerge: return "merge --no-ff";
                default: return "merge";
            }
        }
    }
}
