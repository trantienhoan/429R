using UnityEngine;
using UnityEngine.UI;

namespace Clover429
{
    /// <summary>
    /// A small drawn picture in one mesh, no texture: the raised clover on its gold-edged badge (a panel's crest), a wrapped
    /// candy (a reward), a warning triangle (a risk, SURE?), a padlock (shut off), a star (as far as it goes). Drawn in its
    /// box, whatever its size. Never a raycast target.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CloverIcon : MaskableGraphic
    {
        public enum Kind { Crest, Candy, Warning, Lock, Star, Badge }

        [SerializeField] private Kind kind;

        private const int Round = 12;
        private Rect box;

        public static CloverIcon Make(Transform parent, string name, Kind kind, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var icon = go.AddComponent<CloverIcon>();
            icon.raycastTarget = false;
            icon.kind = kind;
            icon.color = colour;
            return icon;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            box = rectTransform.rect;
            switch (kind)
            {
                case Kind.Crest: Crest(vh); break;
                case Kind.Candy: Candy(vh); break;
                case Kind.Warning: Warning(vh); break;
                case Kind.Lock: Lock(vh); break;
                case Kind.Star: Star(vh); break;
                default: Badge(vh); break;
            }
        }

        // The badge stands on the rim's middle: the rim thickens towards it on both sides.
        private void Crest(VertexHelper vh)
        {
            Poly(vh, CloverLook.GoldLine, -1.36f, -0.14f, -0.6f, 0.1f, 0.6f, 0.1f, 1.36f, -0.14f);
            Poly(vh, CloverLook.GoldLight, -1.3f, -0.15f, -0.6f, 0.075f, 0.6f, 0.075f, 1.3f, -0.15f);
            Poly(vh, CloverLook.Gold, -1.2f, -0.17f, -0.6f, 0.03f, 0.6f, 0.03f, 1.2f, -0.17f);
            Octagon(vh, 0f, -0.05f, 0.56f, 0.56f, 0.2f, new Color(0f, 0.03f, 0.02f, 0.5f));
            Octagon(vh, 0f, 0f, 0.53f, 0.53f, 0.19f, CloverLook.GoldLine);
            Octagon(vh, 0f, 0.008f, 0.5f, 0.5f, 0.18f, CloverLook.GoldLight);
            Octagon(vh, 0f, -0.008f, 0.485f, 0.485f, 0.175f, CloverLook.Gold);
            Octagon(vh, 0f, 0f, 0.41f, 0.41f, 0.15f, CloverLook.GoldDark);
            Octagon(vh, 0f, 0f, 0.385f, 0.385f, 0.14f, CloverLook.Deep);
            Poly(vh, CloverLook.LeafDark, 0.0f, 0f, 0.06f, 0f, 0.17f, -0.27f, 0.1f, -0.29f);
            for (int layer = 0; layer < 3; layer++)
                for (int i = 0; i < 3; i++) Leaf(vh, 90f + i * 120f, layer);
        }

        // A heart-shaped leaf, its tip in the clover's middle: two discs and a triangle.
        private void Leaf(VertexHelper vh, float angle, int layer)
        {
            const float size = 0.27f;
            var up = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var side = new Vector2(up.y, -up.x);
            var from = new Vector2(0f, 0.02f);
            var c = layer == 0 ? CloverLook.LeafDark : layer == 1 ? CloverLook.Leaf : CloverLook.LeafLight;
            float s = size * (layer == 0 ? 1.18f : layer == 1 ? 1f : 0.4f), out_ = size * (layer == 2 ? 0.74f : 0.66f);
            Disc(vh, from + up * out_ + side * (size * 0.26f), 0.31f * s, c);
            Disc(vh, from + up * out_ - side * (size * 0.26f), 0.31f * s, c);
            if (layer == 2) return;
            var a = from + up * (out_ - 0.06f * s) + side * (0.55f * s);
            var b = from + up * (out_ - 0.06f * s) - side * (0.55f * s);
            Poly(vh, c, a.x, a.y, b.x, b.y, from.x, from.y);
        }

        private void Candy(VertexHelper vh)
        {
            Color dark = CloverLook.Hex(0x2E8F2A), mid = CloverLook.Leaf, high = CloverLook.LeafLight;
            Poly(vh, dark, -0.2f, 0f, -0.5f, 0.24f, -0.42f, 0f);
            Poly(vh, mid, -0.2f, 0f, -0.42f, 0f, -0.5f, -0.24f);
            Poly(vh, mid, 0.2f, 0f, 0.42f, 0f, 0.5f, 0.24f);
            Poly(vh, dark, 0.2f, 0f, 0.5f, -0.24f, 0.42f, 0f);
            Octagon(vh, 0f, 0f, 0.28f, 0.25f, 0.13f, dark);
            Octagon(vh, 0f, 0.02f, 0.25f, 0.215f, 0.11f, mid);
            Poly(vh, high, -0.16f, 0.16f, 0.05f, 0.19f, -0.02f, 0.07f, -0.19f, 0.05f);
        }

        // Rounded a little at its corners; the sign cut out dark.
        private void Warning(VertexHelper vh)
        {
            Poly(vh, CloverLook.Peach, -0.06f, 0.44f, 0.06f, 0.44f, 0.49f, -0.33f, 0.43f, -0.43f, -0.43f, -0.43f, -0.49f, -0.33f);
            Poly(vh, CloverLook.StepDark, -0.065f, 0.2f, 0.065f, 0.2f, 0.04f, -0.12f, -0.04f, -0.12f);
            Octagon(vh, 0f, -0.25f, 0.06f, 0.06f, 0.025f, CloverLook.StepDark);
        }

        private void Lock(VertexHelper vh)
        {
            Octagon(vh, 0f, 0.12f, 0.27f, 0.32f, 0.15f, Color.white);
            Octagon(vh, 0f, 0.12f, 0.15f, 0.2f, 0.09f, CloverLook.Hex(0x0A2B20));
            Octagon(vh, 0f, -0.18f, 0.4f, 0.28f, 0.08f, Color.white);
            Octagon(vh, 0f, -0.16f, 0.07f, 0.09f, 0.03f, CloverLook.Hex(0x0A2B20));
        }

        private void Star(VertexHelper vh)
        {
            int middle = vh.currentVertCount;
            Add(vh, Vector2.zero, Color.white);
            for (int i = 0; i < 10; i++)
            {
                float a = (90f - i * 36f) * Mathf.Deg2Rad, far = i % 2 == 0 ? 0.5f : 0.22f;
                Add(vh, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, Color.white);
            }
            for (int i = 0; i < 10; i++) vh.AddTriangle(middle, middle + 1 + i, middle + 1 + (i + 1) % 10);
        }

        // A round gold-ringed inset in its own colour, for a white sign on it.
        private void Badge(VertexHelper vh)
        {
            var own = color;
            Disc(vh, new Vector2(0f, -0.03f), 0.52f, new Color(0f, 0.03f, 0.02f, 0.5f), true);
            Disc(vh, Vector2.zero, 0.5f, CloverLook.GoldDark, true);
            Disc(vh, new Vector2(0f, 0.01f), 0.48f, CloverLook.Gold, true);
            Disc(vh, Vector2.zero, 0.415f, CloverLook.StepDark, true);
            Disc(vh, Vector2.zero, 0.39f, own, true);
        }

        // -------------------------------------------------------------------------------------------- the shapes

        private void Octagon(VertexHelper vh, float x, float y, float halfWide, float halfHigh, float corner, Color c) =>
            Poly(vh, c, x - halfWide, y + halfHigh - corner, x - halfWide + corner, y + halfHigh, x + halfWide - corner, y + halfHigh, x + halfWide, y + halfHigh - corner,
                x + halfWide, y - halfHigh + corner, x + halfWide - corner, y - halfHigh, x - halfWide + corner, y - halfHigh, x - halfWide, y - halfHigh + corner);

        private void Disc(VertexHelper vh, Vector2 at, float radius, Color c, bool plain = false)
        {
            int n = plain ? 28 : Round, first = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Add(vh, at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, c, plain);
            }
            for (int i = 1; i + 1 < n; i++) vh.AddTriangle(first, first + i, first + i + 1);
        }

        // A convex outline, x and y in turn (-0.5 to 0.5 is the box).
        private void Poly(VertexHelper vh, Color c, params float[] xy)
        {
            int first = vh.currentVertCount;
            for (int i = 0; i + 1 < xy.Length; i += 2) Add(vh, new Vector2(xy[i], xy[i + 1]), c);
            for (int i = 1; i + 1 < xy.Length / 2; i++) vh.AddTriangle(first, first + i, first + i + 1);
        }

        private void Add(VertexHelper vh, Vector2 at, Color c, bool plain = false)
        {
            if (!plain) c *= color;
            else c.a *= color.a;
            vh.AddVert(box.center + Vector2.Scale(at, box.size), c, Vector2.zero);
        }
    }
}
