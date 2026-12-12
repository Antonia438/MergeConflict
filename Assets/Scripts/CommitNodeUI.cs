using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeConflict
{
    public enum NodeState { Normal, Ghost, Pending, Resolved }

    // Prefab: raíz (RectTransform) con hijo "circle" (Image), hash, mensaje y un "HEAD" opcional
    public class CommitNodeUI : MonoBehaviour
    {
        [SerializeField] private Image circle;
        [SerializeField] private TMP_Text hashText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private GameObject headBadge;
        [SerializeField] private Color errorColor = new Color(1f, 0.1f, 0.2f);
        [SerializeField] private float ghostAlpha = 0.28f;

        public CommitNode Data { get; private set; }
        public NodeState State { get; private set; } = NodeState.Normal;

        private CanvasGroup group;
        private Color branchColor;

        public void Setup(CommitNode data, Color color)
        {
            Data = data;
            branchColor = color;
            if (!group) group = GetComponent<CanvasGroup>();
            if (!group) group = gameObject.AddComponent<CanvasGroup>();

            hashText.text = data.id;
            messageText.text = data.message;
            if (headBadge) headBadge.SetActive(data.isHead);
            circle.color = color;
        }

        // Devuelve true si el estado cambió
        public bool SetState(NodeState s)
        {
            if (s == State) return false;
            State = s;
            group.alpha = s == NodeState.Ghost ? ghostAlpha : 1f;
            if (s != NodeState.Pending) circle.color = branchColor;
            return true;
        }

        void Update()
        {
            if (State != NodeState.Pending) return;
            float t = (Mathf.Sin(Time.unscaledTime * 6f) + 1f) * 0.5f;
            circle.color = Color.Lerp(branchColor, errorColor, t);
        }

        public void Punch() => StartCoroutine(PunchRoutine());
        public void Shake() => StartCoroutine(ShakeRoutine());
        public void FadeOut() => StartCoroutine(FadeRoutine());

        private IEnumerator PunchRoutine()
        {
            const float dur = 0.28f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Sin(t / dur * Mathf.PI);
                transform.localScale = Vector3.one * (1f + 0.45f * k);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }

        private IEnumerator ShakeRoutine()
        {
            var rt = circle.rectTransform;
            Vector2 basePos = rt.anchoredPosition;
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = basePos + new Vector2(Random.Range(-6f, 6f), Random.Range(-6f, 6f));
                yield return null;
            }
            rt.anchoredPosition = basePos;
        }

        private IEnumerator FadeRoutine()
        {
            float start = group.alpha;
            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, 0.12f, t / 0.8f);
                yield return null;
            }
            group.alpha = 0.12f;
        }
    }
}
