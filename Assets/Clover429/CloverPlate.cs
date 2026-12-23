using UnityEngine;
using UnityEngine.UI;

namespace Clover429
{
    /// <summary>
    /// One flat UI shape, for the Clover Knight menus: drawn from a few vertices, with no texture, so a whole shield
    /// screen costs a handful of triangles and no extra material. The shapes are a key (a bevelled button), the shield,
    /// a disc (also an ellipse in a non-square box), a ring (the gear), a crescent (the moon), or any convex outline
    /// given in Points (0..1 across the box). Shade darkens the bottom a little, so a face reads as lit from above.
    /// Raycast Target decides whether it can be pressed, like any UI graphic; a hit counts only inside the outline.
    /// </summary>
    // A graphic needs its CanvasRenderer to be drawn (and hit): the built-in ones ask for it themselves.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CloverPlate : MaskableGraphic
    {
        public enum Shape
        {
            Key,
            Shield,
            Disc,
            Ring,
            Crescent,
            Custom,
        }

        [SerializeField] private Shape shape = Shape.Key;
        [Tooltip("Custom only: the convex outline, 0..1 across the box, either way round.")]
        [SerializeField] private Vector2[] points;
        [Tooltip("How much darker the bottom edge is than the top (0 = flat).")]
        [Range(0f, 1f)]
        [SerializeField] private float shade = 0.25f;
        [Tooltip("Ring only: the hole's size, 0..1 of the outer size.")]
        [Range(0.05f, 0.95f)]
        [SerializeField] private float hole = 0.5f;

        private const int Segments = 28;

        /// <summary>The shield's outline (0..1), shared with whoever lays things out inside it.</summary>
        public static readonly Vector2[] ShieldOutline =
        {
            new(0.05f, 0.86f), new(0.35f, 0.94f), new(0.5f, 1f), new(0.65f, 0.94f), new(0.95f, 0.86f), new(1f, 0.69f),
            new(0.97f, 0.29f), new(0.82f, 0.11f), new(0.5f, 0f), new(0.18f, 0.11f), new(0.03f, 0.29f), new(0f, 0.69f),
        };

        private static readonly Vector2[] KeyOutline =
        {
            new(0f, 0.78f), new(0.045f, 1f), new(0.955f, 1f), new(1f, 0.78f),
            new(1f, 0.22f), new(0.955f, 0f), new(0.045f, 0f), new(0f, 0.22f),
        };

        private static readonly Vector2[] DiscOutline = MakeDisc();

        public Shape Kind
        {
            get => shape;
            set
            {
                shape = value;
                SetVerticesDirty();
            }
        }

        /// <summary>A convex outline (0..1 across the box); setting it makes the shape Custom.</summary>
        public Vector2[] Points
        {
            get => points;
            set
            {
                points = value;
                shape = Shape.Custom;
                SetVerticesDirty();
            }
        }

        public float Shade
        {
            get => shade;
            set
            {
                shade = Mathf.Clamp01(value);
                SetVerticesDirty();
            }
        }

        public float Hole
        {
            get => hole;
            set
            {
                hole = Mathf.Clamp(value, 0.05f, 0.95f);
                SetVerticesDirty();
            }
        }

        private static Vector2[] MakeDisc()
        {
            var disc = new Vector2[Segments];
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                disc[i] = new Vector2(0.5f + 0.5f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a));
            }
            return disc;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            switch (shape)
            {
                case Shape.Ring:
                    Strip(vh, r, Arc(0.5f, 0.5f, 0.5f, 0f, 360f), Arc(0.5f, 0.5f, 0.5f * hole, 0f, 360f));
                    return;
                case Shape.Crescent:
                    // A disc with a smaller disc taken out of its right side, opening to the right like a C. The two
                    // circles cross at 56 degrees on the outer one and 82 degrees on the inner one.
                    Strip(vh, r, Arc(0.5f, 0.5f, 0.5f, 56.3f, 303.7f), Arc(0.72f, 0.5f, 0.42f, 82.2f, 277.8f));
                    return;
            }

            var outline = shape switch
            {
                Shape.Shield => ShieldOutline,
                Shape.Disc => DiscOutline,
                Shape.Custom => points,
                _ => KeyOutline,
            };
            if (outline == null || outline.Length < 3) return;

            // A fan from the middle: every outline is convex.
            var middle = Vector2.zero;
            foreach (var p in outline) middle += p;
            middle /= outline.Length;
            vh.AddVert(Place(r, middle), Tint(middle.y), Vector2.zero);
            for (int i = 0; i < outline.Length; i++) vh.AddVert(Place(r, outline[i]), Tint(outline[i].y), Vector2.zero);
            for (int i = 0; i < outline.Length; i++) vh.AddTriangle(0, i + 1, 1 + (i + 1) % outline.Length);
        }

        // Quads between two lines of points with as many points each (a ring, a crescent).
        private void Strip(VertexHelper vh, Rect r, Vector2[] outer, Vector2[] inner)
        {
            for (int i = 0; i < outer.Length; i++)
            {
                vh.AddVert(Place(r, outer[i]), Tint(outer[i].y), Vector2.zero);
                vh.AddVert(Place(r, inner[i]), Tint(inner[i].y), Vector2.zero);
            }
            for (int i = 0; i + 1 < outer.Length; i++)
            {
                int a = i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }

        private static Vector2[] Arc(float x, float y, float radius, float fromDegrees, float toDegrees)
        {
            var arc = new Vector2[Segments + 1];
            for (int i = 0; i <= Segments; i++)
            {
                float a = Mathf.Lerp(fromDegrees, toDegrees, i / (float)Segments) * Mathf.Deg2Rad;
                arc[i] = new Vector2(x + radius * Mathf.Cos(a), y + radius * Mathf.Sin(a));
            }
            return arc;
        }

        /// <summary>
        /// Hit only inside the drawn outline, not the whole box: a pointer aimed past the shield's corner goes on to what is
        /// behind. A ring and a crescent take the whole box (only icons use them, never hit).
        /// </summary>
        public override bool Raycast(Vector2 sp, Camera eventCamera)
        {
            if (!base.Raycast(sp, eventCamera)) return false;
            var outline = shape switch
            {
                Shape.Shield => ShieldOutline,
                Shape.Disc => DiscOutline,
                Shape.Custom => points,
                Shape.Key => KeyOutline,
                _ => null,
            };
            if (outline == null || outline.Length < 3) return true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, sp, eventCamera, out var local)) return true;

            var r = rectTransform.rect;
            if (r.width <= 0f || r.height <= 0f) return false;
            var p = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
            return Inside(outline, p);
        }

        // Inside a convex outline (either way round): on the same side of every edge.
        private static bool Inside(Vector2[] outline, Vector2 p)
        {
            int side = 0;
            for (int i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                float cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
                if (Mathf.Abs(cross) < 1e-6f) continue;
                int s = cross > 0f ? 1 : -1;
                if (side == 0) side = s;
                else if (s != side) return false;
            }
            return true;
        }

        private static Vector2 Place(Rect r, Vector2 p) => r.min + Vector2.Scale(p, r.size);

        private Color32 Tint(float y)
        {
            float light = Mathf.Lerp(1f - shade, 1f, Mathf.Clamp01(y));
            var c = color;
            return new Color(c.r * light, c.g * light, c.b * light, c.a);
        }
    }
}
