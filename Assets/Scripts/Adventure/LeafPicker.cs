using System;
using Clover429;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Adventure
{
    /// <summary>One leaf on a board (a picture of its own, drawn as a shape): full, or only its edge.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class LeafIcon : MaskableGraphic
    {
        public bool Hollow;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var box = rectTransform.rect;
            const int n = 14;
            float edge = Hollow ? 0.72f : 0f;
            // Pointed at the top, round below, with a short stalk.
            Vector2 Edge(int i, float size)
            {
                float t = i / (float)n * 2f;
                float side = t <= 1f ? 1f : -1f, up = t <= 1f ? t : 2f - t;
                float wide = Mathf.Sin(Mathf.Pow(up, 0.72f) * Mathf.PI) * 0.36f;
                return box.center + new Vector2(side * wide * size * box.width, ((up - 0.42f) * size * 0.84f + 0.03f) * box.height);
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Edge(i, 1f), b = Edge(i + 1, 1f), c = Edge(i + 1, edge), d = Edge(i, edge);
                Quad(vh, a, b, c, d);
            }
            float w = box.width * 0.035f;
            var foot = box.center + Vector2.up * (-0.32f * box.height);
            Quad(vh, foot + new Vector2(-w, 0f), foot + new Vector2(w, 0f), foot + new Vector2(w * 3f, -0.16f * box.height), foot + new Vector2(w, -0.16f * box.height));
        }

        private void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int n = vh.currentVertCount;
            foreach (var p in new[] { a, b, c, d }) vh.AddVert(p, color, Vector4.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    /// <summary>
    /// The leaves under The Path on the free Fairy's card: how hard the next run is (Green Challenge). The hollow leaf is the
    /// calm run, each full one a level the slot has; the lit ones are the level that's on. A click is the choice: nothing asks again.
    /// </summary>
    public class LeafPicker : MonoBehaviour
    {
        public const float Tall = 44f;
        private const float Wide = 40f, Apart = 46f;

        private readonly LeafIcon[] leaves = new LeafIcon[GreenChallenge.Highest + 1];
        private TMPro.TMP_Text word;
        private int most = -1, now = -1;

        public static LeafPicker Make(Transform parent, Action<GameObject, Graphic, UnityEngine.Events.UnityAction> clickable, Func<Transform, TMPro.TMP_Text> text)
        {
            var go = new GameObject("Leaves", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<LeafPicker>();
            for (int i = 0; i < made.leaves.Length; i++)
            {
                int level = i;
                var leaf = new GameObject("Leaf " + i, typeof(RectTransform), typeof(CanvasRenderer));
                leaf.layer = go.layer;
                leaf.transform.SetParent(go.transform, false);
                var icon = made.leaves[i] = leaf.AddComponent<LeafIcon>();
                icon.Hollow = i == 0;
                icon.raycastTarget = true;
                var rect = icon.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = new Vector2(Wide, Tall);
                clickable(leaf, icon, () => GreenChallenge.Choose(level));
            }
            made.word = text(go.transform);
            return made;
        }

        /// <summary>Shown when there's something to choose.</summary>
        public static bool Wanted => GreenChallenge.Most > 0;

        private void Update()
        {
            int top = GreenChallenge.Most, at = GreenChallenge.Next;
            if (top == most && at == now) return;
            most = top;
            now = at;
            var box = ((RectTransform)transform).rect;
            float words = 118f, all = (top + 1) * Apart + words, left = (box.width - all) * 0.5f;
            for (int i = 0; i < leaves.Length; i++)
            {
                leaves[i].gameObject.SetActive(i <= top);
                leaves[i].rectTransform.anchoredPosition = new Vector2(left + i * Apart, 0f);
                // (Its button's tint goes over this one.)
                leaves[i].color = i == 0 ? at == 0 ? new Color(0.7f, 1f, 0.6f) : new Color(0.32f, 0.5f, 0.34f)
                    : i <= at ? new Color(0.45f, 1f, 0.35f) : new Color(0.16f, 0.34f, 0.18f);
                leaves[i].SetVerticesDirty();
            }
            word.text = GreenChallenge.Names[Mathf.Clamp(at, 0, GreenChallenge.Names.Length - 1)];
            var rect = word.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(words, Tall);
            rect.anchoredPosition = new Vector2(left + (top + 1) * Apart + 4f, 0f);
        }
    }
}
