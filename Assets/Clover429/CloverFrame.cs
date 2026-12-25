using UnityEngine;
using UnityEngine.UI;

namespace Clover429
{
    /// <summary>
    /// One Clover plaque in one mesh: a cut-cornered face with its edge drawn as bevelled bands round it, lit from above.
    /// No texture, no material of its own, nothing overdrawn, so a whole board batches like one panel. Four kinds: the
    /// outer Panel (gold rim, dark inner step, soft shadow), a Card (thin emerald edge), a Key (a raised button) and a Bar
    /// (a track or its gold fill). A card or key shows how it stands by its shape too, not only its colour: pointed at, a
    /// thick bright gold edge and a glow; pressed, sunk under its edge; shut off, flat with a hairline edge; asking SURE?,
    /// red with a double edge. It's built once and again only when its state or size changes. Never a raycast target.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CloverFrame : MaskableGraphic
    {
        public enum Kind { Panel, Card, Key, Bar }
        public enum State { Idle, Hover, Press, Off, Sure, Lit }

        [SerializeField] private Kind kind;
        [SerializeField] private State state;
        [Tooltip("How far the corners are cut, panel units.")]
        [SerializeField] private float cut = 22f;
        [Tooltip("A short stripe of the choice's own colour on the bottom edge (clear: none).")]
        [SerializeField] private Color accent = Color.clear;
        [Tooltip("A gold key (the one main thing to press), or a gold bar (a fill).")]
        [SerializeField] private bool gold;

        private static readonly Vector2[] outer = new Vector2[8], inner = new Vector2[8];
        // How much light each edge of the outline takes, clockwise from the top left corner (1: from above).
        private static readonly float[] light = { 0.85f, 1f, 0.72f, 0.42f, 0.14f, 0f, 0.3f, 0.6f };

        public State Now => state;

        public static CloverFrame Make(Transform parent, string name, Kind kind, float cut)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var frame = go.AddComponent<CloverFrame>();
            frame.raycastTarget = false;
            frame.kind = kind;
            frame.cut = cut;
            CloverLook.Stretch(frame.rectTransform);
            return frame;
        }

        public void Show(State now)
        {
            if (state == now) return;
            state = now;
            SetVerticesDirty();
        }

        public Color Accent
        {
            get => accent;
            set
            {
                // (Bright enough to read on dark green, whatever the old card colour was.)
                Color.RGBToHSV(value, out float h, out float s, out float v);
                // Red is for what can't be undone: a red card's stripe (HEAL) is pink.
                if (h > 0.9f || h < 0.02f) (h, s, v) = (0.94f, Mathf.Min(s, 0.5f), 1f);
                var c = Color.HSVToRGB(h, Mathf.Min(s, 0.8f), Mathf.Max(v, 0.85f));
                c.a = value.a > 0f ? 1f : 0f;
                if (accent == c) return;
                accent = c;
                SetVerticesDirty();
            }
        }

        public bool Gold
        {
            get => gold;
            set
            {
                if (gold == value) return;
                gold = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width <= 0.5f || r.height <= 0.5f) return;
            switch (kind)
            {
                case Kind.Panel: Panel(vh, r); break;
                case Kind.Card: Card(vh, r); break;
                case Kind.Key: Key(vh, r); break;
                default: Bar(vh, r); break;
            }
        }

        private void Panel(VertexHelper vh, Rect r)
        {
            Soft(vh, new Rect(r.x, r.y - 6f, r.width, r.height), -12f, 6f, new Color(0f, 0.03f, 0.02f, 0.55f));
            Band(vh, r, -1.2f, 0.4f, CloverLook.GoldLine, CloverLook.GoldLine, CloverLook.GoldLine);
            Band(vh, r, 0.4f, 3.8f, CloverLook.Gold, CloverLook.GoldLight, CloverLook.GoldDark);
            Band(vh, r, 3.8f, 6.8f, CloverLook.GoldWarm, CloverLook.GoldDark, CloverLook.Gold);
            Band(vh, r, 6.8f, 10.5f, CloverLook.Step, CloverLook.StepDark, CloverLook.Shade);
            Fill(vh, r, 10.5f, CloverLook.Enamel, CloverLook.Deep);
        }

        private void Card(VertexHelper vh, Rect r)
        {
            switch (state)
            {
                case State.Hover:
                case State.Lit:
                    if (state == State.Hover) Soft(vh, r, -11f, 1f, new Color(1f, 0.82f, 0.3f, 0.6f));
                    Gilt(vh, r, 6f);
                    Band(vh, r, 6f, 8f, CloverLook.StepDark, CloverLook.StepDark, CloverLook.StepDark);
                    Fill(vh, r, 8f, CloverLook.Hex(0x0F5A42), CloverLook.Hex(0x0A3F2D));
                    break;
                case State.Press:
                    // Sunk: the edge's shadow falls on the face from above.
                    Gilt(vh, r, 4f);
                    Band(vh, r, 4f, 12f, CloverLook.Step, CloverLook.StepDark, CloverLook.Enamel);
                    Fill(vh, r, 12f, CloverLook.Hex(0x05301F), CloverLook.Deep);
                    break;
                case State.Off:
                    Band(vh, r, 0f, 1.4f, CloverLook.Dull, CloverLook.Dull, CloverLook.Dull);
                    Fill(vh, r, 1.4f, CloverLook.Hex(0x0A2B20), CloverLook.Hex(0x08231A));
                    return;
                case State.Sure:
                    Warn(vh, r);
                    return;
                default:
                    Band(vh, r, 0f, 3.4f, CloverLook.EmeraldLight, CloverLook.Hex(0x23A57D), CloverLook.Emerald);
                    Band(vh, r, 3.4f, 5.4f, CloverLook.StepDark, CloverLook.StepDark, CloverLook.StepDark);
                    Fill(vh, r, 5.4f, CloverLook.Hex(0x083C2A), CloverLook.Hex(0x062D1F));
                    break;
            }
            Stripe(vh, r, state == State.Press ? 12f : 8f);
        }

        private void Key(VertexHelper vh, Rect r)
        {
            var top = gold ? CloverLook.Gold : CloverLook.Hex(0x127A5B);
            var low = gold ? CloverLook.Hex(0xE0A92C) : CloverLook.Hex(0x0A5540);
            switch (state)
            {
                case State.Hover:
                case State.Lit:
                    Soft(vh, r, -10f, 1f, new Color(1f, 0.82f, 0.3f, 0.6f));
                    Side(vh, r);
                    Gilt(vh, r, 5f);
                    Band(vh, r, 5f, 6.6f, CloverLook.StepDark, CloverLook.StepDark, CloverLook.StepDark);
                    Fill(vh, r, 6.6f, gold ? CloverLook.GoldLight : CloverLook.Hex(0x1A9670), gold ? CloverLook.Gold : CloverLook.Emerald);
                    break;
                case State.Press:
                    Gilt(vh, r, 3f);
                    Band(vh, r, 3f, 8.5f, CloverLook.Shade, CloverLook.StepDark, gold ? CloverLook.GoldDark : CloverLook.Emerald);
                    Fill(vh, r, 8.5f, gold ? CloverLook.GoldDark : CloverLook.Deep, gold ? CloverLook.Hex(0xC8941F) : CloverLook.Enamel);
                    break;
                case State.Off:
                    Band(vh, r, 0f, 1.4f, CloverLook.Dull, CloverLook.Dull, CloverLook.Dull);
                    Fill(vh, r, 1.4f, CloverLook.Hex(0x0A2B20), CloverLook.Hex(0x08231A));
                    return;
                case State.Sure:
                    Warn(vh, r);
                    return;
                default:
                    Side(vh, r);
                    Band(vh, r, 0f, 2.6f, gold ? CloverLook.Gold : CloverLook.EmeraldLight, gold ? CloverLook.GoldLight : CloverLook.Hex(0x35B98F),
                        gold ? CloverLook.GoldDark : CloverLook.Hex(0x0A4F3A));
                    Fill(vh, r, 2.6f, top, low);
                    break;
            }
            Stripe(vh, r, 5f);
        }

        private void Bar(VertexHelper vh, Rect r)
        {
            if (gold)
            {
                Band(vh, r, 0f, 1.6f, CloverLook.Gold, CloverLook.GoldLight, CloverLook.GoldDark);
                Fill(vh, r, 1.6f, CloverLook.GoldLight, CloverLook.Hex(0xE8B436));
                return;
            }
            Band(vh, r, 0f, 1.6f, CloverLook.Emerald, CloverLook.StepDark, CloverLook.EmeraldLight);
            Fill(vh, r, 1.6f, CloverLook.StepDark, CloverLook.Shade);
        }

        // Bright gold, bevelled out and in.
        private void Gilt(VertexHelper vh, Rect r, float wide)
        {
            Band(vh, r, 0f, wide * 0.5f, CloverLook.Gold, CloverLook.GoldLight, CloverLook.GoldWarm);
            Band(vh, r, wide * 0.5f, wide, CloverLook.Gold, CloverLook.GoldWarm, CloverLook.GoldLight);
        }

        // SURE?: red, gold edge outside, a second light edge inside.
        private void Warn(VertexHelper vh, Rect r)
        {
            Soft(vh, r, -11f, 1f, new Color(1f, 0.35f, 0.2f, 0.6f));
            Gilt(vh, r, 5f);
            Band(vh, r, 5f, 8f, CloverLook.DangerDark, CloverLook.DangerDark, CloverLook.DangerDark);
            Band(vh, r, 8f, 10f, CloverLook.Peach, CloverLook.Peach, CloverLook.Peach);
            Fill(vh, r, 10f, CloverLook.Danger, CloverLook.Hex(0x7E231C));
        }

        // A key's own thickness, under its face.
        private void Side(VertexHelper vh, Rect r)
        {
            Band(vh, new Rect(r.x, r.y - 4.5f, r.width, r.height + 2f), -2.5f, 4f, CloverLook.Step, CloverLook.StepDark, CloverLook.StepDark);
        }

        private void Stripe(VertexHelper vh, Rect r, float up)
        {
            if (accent.a <= 0f) return;
            float w = Mathf.Min(64f, r.width * 0.3f), h = 4f, x = r.center.x, y = r.yMin + up;
            int at = vh.currentVertCount;
            Vert(vh, new Vector2(x - w * 0.5f, y + h), accent);
            Vert(vh, new Vector2(x + w * 0.5f, y + h), accent);
            Vert(vh, new Vector2(x + w * 0.5f - h, y), accent * new Color(0.8f, 0.8f, 0.8f, 1f));
            Vert(vh, new Vector2(x - w * 0.5f + h, y), accent * new Color(0.8f, 0.8f, 0.8f, 1f));
            vh.AddTriangle(at, at + 1, at + 2);
            vh.AddTriangle(at, at + 2, at + 3);
        }

        // -------------------------------------------------------------------------------------------- the shapes

        // The outline this far in from the box (below 0: outside it), each band as wide at the corners as along the sides.
        private void Outline(Vector2[] into, Rect r, float inset)
        {
            float x0 = r.xMin + inset, x1 = r.xMax - inset, y0 = r.yMin + inset, y1 = r.yMax - inset;
            float most = Mathf.Max(0f, Mathf.Min(x1 - x0, y1 - y0) * 0.5f);
            float c = Mathf.Clamp(cut - inset * 0.586f, 0f, most);
            into[0] = new Vector2(x0, y1 - c);
            into[1] = new Vector2(x0 + c, y1);
            into[2] = new Vector2(x1 - c, y1);
            into[3] = new Vector2(x1, y1 - c);
            into[4] = new Vector2(x1, y0 + c);
            into[5] = new Vector2(x1 - c, y0);
            into[6] = new Vector2(x0 + c, y0);
            into[7] = new Vector2(x0, y0 + c);
        }

        // One bevelled band: every side in one flat colour, by the light it takes.
        private void Band(VertexHelper vh, Rect r, float from, float to, Color mid, Color high, Color low)
        {
            Outline(outer, r, from);
            Outline(inner, r, to);
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                float l = light[i];
                var c = l > 0.5f ? Color.Lerp(mid, high, l * 2f - 1f) : Color.Lerp(low, mid, l * 2f);
                Quad(vh, outer[i], outer[j], inner[j], inner[i], c, c);
            }
        }

        // A soft edge: clear outside, the colour inside.
        private void Soft(VertexHelper vh, Rect r, float from, float to, Color c)
        {
            Outline(outer, r, from);
            Outline(inner, r, to);
            var clear = new Color(c.r, c.g, c.b, 0f);
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                Quad(vh, outer[i], outer[j], inner[j], inner[i], clear, c);
            }
        }

        private void Fill(VertexHelper vh, Rect r, float inset, Color top, Color bottom)
        {
            Outline(outer, r, inset);
            int at = vh.currentVertCount;
            float y0 = r.yMin + inset, tall = Mathf.Max(0.01f, r.height - 2f * inset);
            Vert(vh, r.center, Color.Lerp(bottom, top, 0.5f));
            for (int i = 0; i < 8; i++) Vert(vh, outer[i], Color.Lerp(bottom, top, (outer[i].y - y0) / tall));
            for (int i = 0; i < 8; i++) vh.AddTriangle(at, at + 1 + i, at + 1 + (i + 1) % 8);
        }

        private void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color outside, Color inside)
        {
            int at = vh.currentVertCount;
            Vert(vh, a, outside);
            Vert(vh, b, outside);
            Vert(vh, c, inside);
            Vert(vh, d, inside);
            vh.AddTriangle(at, at + 1, at + 2);
            vh.AddTriangle(at, at + 2, at + 3);
        }

        private void Vert(VertexHelper vh, Vector2 at, Color c) => vh.AddVert(at, c * color, Vector2.zero);
    }
}
