using Clover429;
using Game.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Leveling
{
    /// <summary>
    /// Two small clover marks at the bottom of a level-up card (docs/429-Hands-and-Tips.md, 2026-12-24): the first fills as
    /// the first fist bump counts, both with the second (the Level Up menu opens). They empty when the second comes too late.
    /// Only a look: Fist Bump decides. Off: Hands Feedback's Level Up Marks.
    /// </summary>
    [DisallowMultipleComponent]
    public class BumpMarks : MonoBehaviour
    {
        // On the card's panel, in its units.
        private const float Size = 54f, Gap = 22f, Up = 40f;

        private CloverMark first, second;
        private bool done;

        /// <summary>Puts them on this card (none when they're off).</summary>
        public static BumpMarks Add(UnlockCard card)
        {
            var settings = HandsFeedbackSettings.I;
            if (card == null || settings == null || !settings.levelUpMarks) return null;
            var marks = card.gameObject.AddComponent<BumpMarks>();
            marks.first = marks.Make("Bump 1", -(Size + Gap) * 0.5f);
            marks.second = marks.Make("Bump 2", (Size + Gap) * 0.5f);
            return marks;
        }

        /// <summary>How many are filled (tests).</summary>
        public int Filled => (first != null && first.Filled ? 1 : 0) + (second != null && second.Filled ? 1 : 0);

        private CloverMark Make(string named, float x)
        {
            var go = new GameObject(named, typeof(RectTransform)) { layer = gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(Size, Size);
            rect.anchoredPosition = new Vector2(x, Up);
            var mark = go.AddComponent<CloverMark>();
            mark.raycastTarget = false;
            return mark;
        }

        private void OnEnable() => FistBump.DoubleBumped += OnDone;
        private void OnDisable() => FistBump.DoubleBumped -= OnDone;
        private void OnDone() => done = true;

        private void Update()
        {
            first.Filled = done || FistBump.FirstDone;
            second.Filled = done;
        }
    }

    /// <summary>A small clover: only its edge, or filled.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class CloverMark : MaskableGraphic
    {
        private const int Round = 18;
        private bool filled;

        public bool Filled
        {
            get => filled;
            set
            {
                if (filled == value) return;
                filled = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var area = GetPixelAdjustedRect();
            float r = Mathf.Min(area.width, area.height) * 0.5f;
            var middle = area.center;
            // Gold edge, then the leaf green or the empty dark inside it.
            Leaves(vh, middle, r, 0f, CloverLook.Gold);
            Leaves(vh, middle, r, r * 0.1f, filled ? CloverLook.LeafLight : CloverLook.Deep);
        }

        // Three round leaves and a stem, each smaller by 'inset'.
        private void Leaves(VertexHelper vh, Vector2 middle, float r, float inset, Color colour)
        {
            Color32 c = colour * color;
            float leaf = r * 0.46f - inset;
            var stemTop = middle + new Vector2(-r * 0.09f + inset * 0.6f, 0f);
            Quad(vh, new Vector2(middle.x - r * 0.1f + inset * 0.6f, middle.y - r + inset), new Vector2(middle.x + r * 0.1f - inset * 0.6f, stemTop.y), c);
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + i * 120f) * Mathf.Deg2Rad;
                Disc(vh, middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * 0.5f) + new Vector2(0f, r * 0.04f), leaf, c);
            }
            Disc(vh, middle, r * 0.24f, c);
        }

        private static void Disc(VertexHelper vh, Vector2 at, float r, Color32 c)
        {
            int from = vh.currentVertCount;
            vh.AddVert(at, c, Vector2.zero);
            for (int i = 0; i <= Round; i++)
            {
                float a = i * 2f * Mathf.PI / Round;
                vh.AddVert(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, c, Vector2.zero);
                if (i > 0) vh.AddTriangle(from, from + i + 1, from + i);
            }
        }

        private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Color32 c)
        {
            int from = vh.currentVertCount;
            vh.AddVert(a, c, Vector2.zero);
            vh.AddVert(new Vector2(a.x, b.y), c, Vector2.zero);
            vh.AddVert(b, c, Vector2.zero);
            vh.AddVert(new Vector2(b.x, a.y), c, Vector2.zero);
            vh.AddTriangle(from, from + 1, from + 2);
            vh.AddTriangle(from, from + 2, from + 3);
        }
    }
}
