using UnityEngine;

namespace Game.Tower
{
    /// <summary>
    /// The round tower's own shapes (plan/art/429-Last-Tower.md, 2026-12-28): one round watchtower with one row of windows, from its
    /// foot to its deck in one painted mesh, nothing round it and nothing over it. All from the middle of its foot, y up, the first
    /// side at +Z. What tells how a side is doing is made apart: the shields in the deck and the crack in the wall under each.
    /// </summary>
    public static class TowerMasonry
    {
        /// <summary>The wall's middle distance, its foot's, and where the wall ends under the deck.</summary>
        public const float Wall = 1.175f, Foot = 1.325f, FootHigh = 0.25f;
        /// <summary>Where a side's shield lies in the deck: metres from its middle, and its height.</summary>
        public const float InlayAt = 1.36f, InlaySize = 0.44f;

        // (The deck's edge is what they stand by: rounder.)
        private const int Sides = 24, Fine = 48;
        private const float Each = 360f / Sides, Half = Each * 0.5f, Courses = 6f;

        // (The brief's palette, the stones a little lighter and greyer: the light over the field is blue.)
        private static readonly Color32 Shadow = TowerPainter.Hex(0x303858), Face = TowerPainter.Hex(0x6A7492), Bevel = TowerPainter.Hex(0x9BA8C6),
            Oak = TowerPainter.Hex(0xC17A39), OakDark = TowerPainter.Hex(0x7A4524), Under = TowerPainter.Hex(0x2C2434), Gold = TowerPainter.Hex(0xF0AE37), GoldDark = TowerPainter.Hex(0xA86E1E),
            Shine = TowerPainter.Hex(0xFFE18B), Jade = TowerPainter.Hex(0x076443), Pale = TowerPainter.Hex(0xD3C6B2), PaleDark = TowerPainter.Hex(0x8F8478), Corbel = TowerPainter.Hex(0xB4B0B8),
            CorbelDark = TowerPainter.Hex(0x6E6C80), Snow = TowerPainter.Hex(0xF4F8FF), SnowLow = TowerPainter.Hex(0xCCDDF9), Black = TowerPainter.Hex(0x10142A);

        // A place on the 24-sided round: its flat sides look to 0, 15, 30 ... degrees.
        private static Vector3 On(float degrees, float r, float y)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
        }

        // A band round it from one circle to another: outside, on top or below, as it comes.
        private static void Band(TowerPainter m, float r0, float y0, float r1, float y1, Vector3 looks, Color32 c0, Color32 c1, float unlike = 0f, int sides = Sides)
        {
            float one = 360f / sides;
            for (int i = 0; i < sides; i++)
            {
                float a = i * one - Half, b = a + one, k = 1f + unlike * Mathf.Sin(i * 2.7f);
                var way = On(a + one * 0.5f, 1f, 0f) * looks.z + Vector3.up * looks.y;
                m.Side(On(a, r0, y0), On(b, r0, y0), On(b, r1, y1), On(a, r1, y1), way, TowerPainter.Shade(c0, k), TowerPainter.Shade(c0, k), TowerPainter.Shade(c1, k), TowerPainter.Shade(c1, k));
            }
        }

        // One stone in the wall, two sides of the round wide: its face, and its edges cut back to the dark between the stones.
        private static void Stone(TowerPainter m, float from, float low, float high, float r, float deep, float cut, Color32 face, bool foot, bool under = true)
        {
            const float gap = 0.007f;
            Vector3 a = On(from, r, 0f), b = On(from + Each, r, 0f), c = On(from + Each * 2f, r, 0f);
            float wide = (b - a).magnitude, inner = (r - deep) / r;
            // (Along the two flats: 0 to 2.)
            Vector3 P(float s, float y, bool back)
            {
                var p = s <= 1f ? Vector3.Lerp(a, b, s) : Vector3.Lerp(b, c, s - 1f);
                return p * (back ? inner : 1f) + Vector3.up * y;
            }
            float g = gap / wide, e = (gap + cut) / wide, y0 = foot ? low : low + gap, y1 = high - gap, f0 = foot ? low : y0 + cut, f1 = y1 - cut;
            Color32 lit = TowerPainter.Mix(face, Bevel, 0.85f), dark = TowerPainter.Mix(face, Shadow, 0.65f), side = TowerPainter.Mix(face, Bevel, 0.35f);
            Color32 bright = TowerPainter.Shade(face, 1.07f), dim = TowerPainter.Shade(face, 0.88f);
            Vector3 l = (a + b) * 0.5f, q = (b + c) * 0.5f, mid = b;
            m.Side(P(e, f0, false), P(1f, f0, false), P(1f, f1, false), P(e, f1, false), l, dim, dim, bright, bright);
            m.Side(P(1f, f0, false), P(2f - e, f0, false), P(2f - e, f1, false), P(1f, f1, false), q, dim, dim, bright, bright);
            m.Side(P(e, f1, false), P(1f, f1, false), P(1f, y1, true), P(g, y1, true), l + Vector3.up, lit);
            m.Side(P(1f, f1, false), P(2f - e, f1, false), P(2f - g, y1, true), P(1f, y1, true), q + Vector3.up, lit);
            if (!foot && under)
            {
                m.Side(P(e, f0, false), P(1f, f0, false), P(1f, y0, true), P(g, y0, true), l + Vector3.down, dark);
                m.Side(P(1f, f0, false), P(2f - e, f0, false), P(2f - g, y0, true), P(1f, y0, true), q + Vector3.down, dark);
            }
            var along = (c - a).normalized;
            m.Side(P(e, f0, false), P(e, f1, false), P(g, y1, true), P(g, y0, true), mid - along * 2f, side);
            m.Side(P(2f - e, f0, false), P(2f - e, f1, false), P(2f - g, y1, true), P(2f - g, y0, true), mid + along * 2f, dark);
        }

        /// <summary>
        /// All of it that never changes: foot, wall, windows, flags, the deck's edge, and flush in the deck its gold rim and the
        /// clover in the middle. High: from the ground to the deck. Deck: the deck's half width.
        /// </summary>
        public static Mesh Tower(float high, float deck) => TowerShapes.Once($"Round Tower {high:0.00}", () =>
        {
            var m = new TowerPainter();
            var dice = new TowerDice(429);
            float crown = high - 0.55f, soffit = high - 0.25f, tall = (crown - FootHigh) / Courses;

            // Its foot: a ring of twelve stones.
            for (int i = 0; i < Sides / 2; i++)
                Stone(m, i * Each * 2f - Half, -0.05f, FootHigh, Foot, 0.03f, 0.03f, TowerPainter.Shade(Face, dice.Between(0.84f, 0.97f)), true);
            Band(m, Foot - 0.03f, FootHigh - 0.008f, Wall - 0.03f, FootHigh - 0.008f, Vector3.up, TowerPainter.Shade(Face, 0.95f), TowerPainter.Shade(Face, 0.62f));

            // The dark between the stones, and up into the crown's shadow.
            Band(m, Wall - 0.024f, FootHigh - 0.02f, Wall - 0.024f, soffit, Vector3.forward, Shadow, TowerPainter.Shade(Shadow, 0.85f));
            // Six courses, each half a stone on from the one below.
            for (int j = 0; j < (int)Courses; j++)
                for (int i = 0; i < Sides / 2; i++)
                {
                    var face = TowerPainter.Shade(Face, dice.Between(0.9f, 1.09f) * Mathf.Lerp(0.93f, 1f, Mathf.Min(j, 2) * 0.5f) * (j == 5 ? 0.88f : 1f));
                    if (dice.Roll() < 0.22f) face = TowerPainter.Mix(face, Bevel, 0.16f);
                    Stone(m, (i * 2 + j % 2) * Each - Half, FootHigh + j * tall, FootHigh + (j + 1) * tall, Wall + dice.Between(0f, 0.008f), 0.032f, 0.026f, face, false, j > 1);
                }

            // The crown: dark under it, oak with gold studs round it, a gold rim on it.
            Band(m, deck - 0.04f, soffit, Wall - 0.03f, soffit, Vector3.down, TowerPainter.Mix(Under, OakDark, 0.5f), Under);
            Band(m, deck - 0.04f, soffit, deck - 0.01f, high - 0.08f, Vector3.forward, OakDark, Oak, 0.07f);
            Band(m, deck - 0.01f, high - 0.082f, deck + 0.03f, high - 0.055f, new Vector3(0f, -1f, 0.4f), GoldDark, Gold, 0f, Fine);
            Band(m, deck + 0.03f, high - 0.055f, deck + 0.02f, high - 0.006f, Vector3.forward, Gold, Shine, 0f, Fine);
            Band(m, deck + 0.02f, high - 0.006f, deck - 0.095f, high + 0.002f, Vector3.up, Shine, Gold, 0f, Fine);
            // (What shows between the planks.)
            for (int i = 0; i < Sides; i++) m.Three(new Vector3(0f, high - 0.012f, 0f), On(i * Each - Half, deck - 0.05f, high - 0.012f), On((i + 1) * Each - Half, deck - 0.05f, high - 0.012f), Vector3.up, TowerPainter.Hex(0x23140C));

            for (int i = 0; i < 12; i++)
            {
                m.place = Matrix4x4.Rotate(Quaternion.Euler(0f, 15f + i * 30f, 0f));
                Hang(m, soffit, deck);
            }
            for (int i = 0; i < Sides; i++)
            {
                m.place = Matrix4x4.Rotate(Quaternion.Euler(0f, i * Each, 0f)) * Matrix4x4.Translate(new Vector3(0f, (soffit + high - 0.08f) * 0.5f, (deck - 0.025f) * Mathf.Cos(Half * Mathf.Deg2Rad)));
                Stud(m, i % 2 == 1 ? 0.048f : 0.03f);
            }
            for (int i = 0; i < 6; i++)
            {
                m.place = Matrix4x4.Rotate(Quaternion.Euler(0f, 30f + i * 60f, 0f));
                Window(m, crown);
                m.place = Matrix4x4.Rotate(Quaternion.Euler(0f, i * 60f, 0f)) * Matrix4x4.Translate(new Vector3(0f, soffit, Wall + 0.028f));
                Flag(m);
            }

            // The clover in the deck's middle, lying in it.
            m.place = Matrix4x4.Translate(Vector3.up * (high + 0.002f));
            for (int leaf = 0; leaf < 4; leaf++) Heart(m, 45f + leaf * 90f, 0.9f, 0f, Gold, Gold);
            for (int leaf = 0; leaf < 4; leaf++) Heart(m, 45f + leaf * 90f, 0.8f, 0.003f, TowerPainter.Mix(Jade, TowerPainter.Hex(0x57D956), 0.32f), TowerPainter.Mix(Jade, TowerPainter.Hex(0x57D956), 0.12f));
            m.Side(new Vector3(-0.022f, 0.004f, -0.2f), new Vector3(0.022f, 0.004f, -0.2f), new Vector3(0.05f, 0.004f, -0.46f), new Vector3(0f, 0.004f, -0.47f), Vector3.up, Gold);
            return m.Made("Round Tower");
        });

        // A stone that carries the deck's edge, seen from +Z: straight above, slanting in below.
        private static void Hang(TowerPainter m, float top, float deck)
        {
            float z0 = deck - 0.07f, z1 = 1.42f, z2 = Wall - 0.02f, y1 = top - 0.12f, y2 = top - 0.36f, w0 = 0.145f, w1 = 0.1f;
            Vector3 P(float x, float y, float z) => new(x, y, z);
            m.Side(P(-w0, top, z0), P(w0, top, z0), P(w0, y1, z0), P(-w0, y1, z0), Vector3.forward, TowerPainter.Shade(Corbel, 0.82f), TowerPainter.Shade(Corbel, 0.82f), Corbel, Corbel);
            m.Side(P(-w0, y1, z0), P(w0, y1, z0), P(w1, y2, z1), P(-w1, y2, z1), new Vector3(0f, -1f, 1f), TowerPainter.Shade(Corbel, 0.9f), TowerPainter.Shade(Corbel, 0.9f), CorbelDark, CorbelDark);
            m.Side(P(-w1, y2, z1), P(w1, y2, z1), P(w1, y2, z2), P(-w1, y2, z2), Vector3.down, TowerPainter.Shade(CorbelDark, 0.8f));
            foreach (float s in new[] { -1f, 1f })
            {
                var c = s < 0f ? TowerPainter.Shade(Corbel, 0.8f) : CorbelDark;
                m.Side(P(w0 * s, top, z0), P(w0 * s, y1, z0), P(w0 * s, y1, z2), P(w0 * s, top, z2), Vector3.right * s, c, c, TowerPainter.Shade(c, 0.6f), TowerPainter.Shade(c, 0.6f));
                m.Side(P(w0 * s, y1, z0), P(w1 * s, y2, z1), P(w1 * s, y2, z2), P(w0 * s, y1, z2), Vector3.right * s, c, c, TowerPainter.Shade(c, 0.6f), TowerPainter.Shade(c, 0.6f));
            }
        }

        private static void Stud(TowerPainter m, float r)
        {
            const int n = 6;
            var tip = Vector3.forward * (r * 0.7f);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / n, b = (i + 1) * 2f * Mathf.PI / n;
                Vector3 p = new(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f), q = new(Mathf.Sin(b) * r, Mathf.Cos(b) * r, 0f);
                float up = (p.y + q.y) / (2f * r);
                m.Three(tip, p, q, tip + p + q, TowerPainter.Mix(Gold, Shine, 0.5f + 0.5f * up), TowerPainter.Mix(GoldDark, Shine, 0.5f + 0.5f * up), TowerPainter.Mix(GoldDark, Shine, 0.5f + 0.5f * up));
            }
        }

        // One narrow window, seen from +Z: pale stones round it, dark in its reveal, warm glass.
        private static void Window(TowerPainter m, float crown)
        {
            const float sill = 0.98f, spring = 1.5f, outer = 0.205f, inner = 0.11f;
            const float front = Wall + 0.075f, glass = Wall + 0.012f, back = Wall - 0.04f;
            // The line of its opening (and of its frame's outside), from the left foot over the arch to the right one.
            var line = new Vector2[11];
            line[0] = new Vector2(-1f, sill);
            line[1] = new Vector2(-1f, sill + 0.2f);
            line[2] = new Vector2(-1f, sill + 0.37f);
            line[8] = new Vector2(1f, sill + 0.37f);
            line[9] = new Vector2(1f, sill + 0.2f);
            line[10] = new Vector2(1f, sill);
            Vector3 P(int i, float r, float z)
            {
                if (i <= 2 || i >= 8) return new Vector3(line[i].x * r, line[i].y, z);
                float a = Mathf.Lerp(-90f, 90f, (i - 2) / 6f) * Mathf.Deg2Rad;
                // (A little pointed.)
                return new Vector3(Mathf.Sin(a) * r, spring - 0.15f + Mathf.Cos(a) * r * (1.12f + 0.1f * Mathf.Cos(a)), z);
            }
            Color32 reveal = TowerPainter.Hex(0x4A2614, 0.1f), rim = TowerPainter.Hex(0xE0781C, 1f), bright = TowerPainter.Hex(0xFFCB52, 1f);
            var middle = new Vector3(0f, sill + 0.24f, glass);
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var c = TowerPainter.Shade(Pale, i % 2 == 0 ? 1.03f : 0.88f);
                Vector3 o0 = P(i, outer, front), o1 = P(i + 1, outer, front), i0 = P(i, inner, front), i1 = P(i + 1, inner, front);
                var away = (o0 + o1) * 0.5f - new Vector3(0f, spring - 0.15f, front);
                away.z = 0f;
                m.Side(i0, o0, o1, i1, Vector3.forward, TowerPainter.Shade(c, 0.86f), c, c, TowerPainter.Shade(c, 0.86f));
                m.Side(o0, o1, P(i + 1, outer, back), P(i, outer, back), away, away.y > 0.05f ? c : PaleDark);
                m.Side(i0, i1, P(i + 1, inner, glass), P(i, inner, glass), -away, reveal);
                m.Three(middle, P(i, inner, glass), P(i + 1, inner, glass), Vector3.forward, bright, rim, rim);
            }
            m.Three(middle, P(0, inner, glass), P(10, inner, glass), Vector3.forward, bright, rim, rim);
            // The bar down its middle, and the sill.
            m.Side(new Vector3(-0.009f, sill, glass + 0.008f), new Vector3(0.009f, sill, glass + 0.008f), new Vector3(0.009f, spring + 0.08f, glass + 0.008f), new Vector3(-0.009f, spring + 0.08f, glass + 0.008f), Vector3.forward, reveal);
            const float w = 0.24f, low = sill - 0.085f, z = front + 0.03f;
            Vector3 S(float x, float y, float d) => new(x, y, d);
            m.Side(S(-w, low, z), S(w, low, z), S(w, sill, z), S(-w, sill, z), Vector3.forward, TowerPainter.Shade(Pale, 0.9f), TowerPainter.Shade(Pale, 0.9f), Pale, Pale);
            m.Side(S(-w, sill, z), S(w, sill, z), S(w, sill, back), S(-w, sill, back), Vector3.up, TowerPainter.Shade(Pale, 1.12f), TowerPainter.Shade(Pale, 1.12f), PaleDark, PaleDark);
            m.Side(S(-w, low, z), S(w, low, z), S(w, low, back), S(-w, low, back), Vector3.down, PaleDark);
            foreach (float s in new[] { -1f, 1f }) m.Side(S(w * s, low, z), S(w * s, sill, z), S(w * s, sill, back), S(w * s, low, back), Vector3.right * s, PaleDark);
        }

        // A flag with two points, hanging from its top, seen from +Z: gold, green on it, a gold clover on that.
        private static void Flag(TowerPainter m)
        {
            void Cloth(float w, float top, float low, float cut, float z, Color32 up, Color32 down)
            {
                Vector3 a = new(-w, top, z), b = new(w, top, z), c = new(w, low, z), d = new(-w, low, z), n = new(0f, low + cut, z);
                m.Three(n, d, a, Vector3.forward, down, down, up);
                m.Three(n, a, b, Vector3.forward, down, up, up);
                m.Three(n, b, c, Vector3.forward, down, up, down);
            }
            Cloth(0.15f, 0f, -0.86f, 0.11f, 0f, GoldDark, Gold);
            Cloth(0.115f, 0f, -0.785f, 0.09f, 0.006f, TowerPainter.Shade(Jade, 0.75f), TowerPainter.Shade(Jade, 1.25f));
            var at = new Vector3(0f, -0.54f, 0.012f);
            for (int leaf = 0; leaf < 4; leaf++)
            {
                var q = Quaternion.Euler(0f, 0f, 45f + leaf * 90f);
                Vector3 l = at + q * new Vector3(-0.044f, 0.044f, 0f), r = at + q * new Vector3(0.044f, 0.044f, 0f), tl = at + q * new Vector3(-0.028f, 0.094f, 0f), tr = at + q * new Vector3(0.028f, 0.094f, 0f), dip = at + q * new Vector3(0f, 0.073f, 0f);
                m.Three(at, l, tl, Vector3.forward, Gold, Gold, Shine);
                m.Three(at, tl, dip, Vector3.forward, Gold, Shine, Gold);
                m.Three(at, dip, tr, Vector3.forward, Gold, Gold, Shine);
                m.Three(at, tr, r, Vector3.forward, Gold, Shine, Gold);
            }
            m.Three(at, at + new Vector3(-0.014f, -0.14f, 0f), at + new Vector3(0.016f, -0.14f, 0f), Vector3.forward, Gold);
        }

        // One leaf of the deck's clover, lying flat.
        private static void Heart(TowerPainter m, float degrees, float size, float y, Color32 middle, Color32 rim)
        {
            const int n = 10;
            var turn = Quaternion.Euler(0f, degrees, 0f);
            Vector3 At(int i)
            {
                float t = Mathf.Lerp(-1f, 1f, i / (float)n), a = t * 112f * Mathf.Deg2Rad;
                float r = 0.225f * (1.02f + 0.14f * Mathf.Cos(2f * a)) * (1f - 0.36f * Mathf.Exp(-t * t * 22f));
                // (Smaller round its own middle: the gold goes all round the green.)
                return turn * (new Vector3(0f, 0f, 0.23f) + (new Vector3(Mathf.Sin(a) * r, 0f, 0.025f + Mathf.Cos(a) * r)) * size) + Vector3.up * y;
            }
            Vector3 mid = turn * new Vector3(0f, 0f, 0.23f) + Vector3.up * y, point = turn * new Vector3(0f, 0f, 0.23f * (1f - size)) + Vector3.up * y;
            for (int i = 0; i < n; i++) m.Three(mid, At(i), At(i + 1), Vector3.up, middle, rim, rim);
            m.Three(mid, At(n), point, Vector3.up, middle, rim, rim);
            m.Three(mid, point, At(0), Vector3.up, middle, rim, rim);
        }

        /// <summary>Christmas only: a few heaps of snow on its foot, against the wall.</summary>
        public static Mesh SnowAtFoot => TowerShapes.Once("Tower Foot Snow", () =>
        {
            var m = new TowerPainter();
            var dice = new TowerDice(24);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 8f + dice.Between(-9f, 9f), wide = dice.Between(0.19f, 0.32f);
                m.Heap(On(a, Wall + 0.055f, FootHigh - 0.02f), new Vector3(wide, dice.Between(0.07f, 0.12f), 0.1f), a, 7, 2, 0.08f, Snow, SnowLow);
            }
            return m.Made("Tower Foot Snow");
        });

        /// <summary>A shield to lie in the deck, a metre high, its top to +Z: white, for a colour of its own.</summary>
        public static Mesh Shield => TowerShapes.Once("Tower Inlay", () =>
        {
            var m = new TowerPainter();
            Vector2[] rim = { new(-0.42f, 0.44f), new(0f, 0.5f), new(0.42f, 0.44f), new(0.41f, 0.02f), new(0.27f, -0.28f), new(0f, -0.5f), new(-0.27f, -0.28f), new(-0.41f, 0.02f) };
            for (int i = 0; i < rim.Length; i++)
            {
                Vector2 a = rim[i], b = rim[(i + 1) % rim.Length];
                m.Three(Vector3.zero, new Vector3(a.x, 0f, a.y), new Vector3(b.x, 0f, b.y), Vector3.up, TowerPainter.Hex(0xFFFFFF));
            }
            return m.Made("Tower Inlay");
        });

        // A crooked line along these points, so wide, thin at its ends, looking this way.
        private static void Split(TowerPainter m, float wide, Vector3 looks, Color32 ink, params Vector3[] way)
        {
            for (int i = 0; i + 1 < way.Length; i++)
            {
                Vector3 a = way[i], b = way[i + 1], side = Vector3.Cross(looks, b - a).normalized;
                float wa = (i == 0 ? 0.1f : 0.5f) * wide, wb = (i + 2 == way.Length ? 0.1f : 0.5f) * wide;
                m.Side(a - side * wa, b - side * wb, b + side * wb, a + side * wa, looks, ink);
            }
        }

        /// <summary>The split across a shield in the deck, from half its health on: a metre long along Z, as the shield.</summary>
        public static Mesh InlaySplit => TowerShapes.Once("Tower Inlay Split", () =>
        {
            var m = new TowerPainter();
            Vector3 P(float x, float z) => new(x, 0f, z);
            Split(m, 0.085f, Vector3.up, Black, P(0.1f, 0.56f), P(-0.1f, 0.26f), P(0.11f, 0.05f), P(-0.08f, -0.2f), P(0.05f, -0.56f));
            Split(m, 0.06f, Vector3.up, Black, P(0.11f, 0.05f), P(0.26f, 0.15f), P(0.45f, 0.08f));
            Split(m, 0.055f, Vector3.up, Black, P(-0.08f, -0.2f), P(-0.22f, -0.14f), P(-0.34f, -0.2f));
            return m.Made("Tower Inlay Split");
        });

        /// <summary>The wall under a side that's lost, seen from +Z: a long crack between its flag and its foot, and a stone gone out of it.</summary>
        public static Mesh WallCrack(float high) => TowerShapes.Once("Tower Wall Crack", () =>
        {
            var m = new TowerPainter();
            float flat = Mathf.Cos(Half * Mathf.Deg2Rad), z = (Wall + 0.008f) * flat + 0.012f;
            Vector3 P(float x, float y) => new(x, y, z);
            var hole = new[] { P(-0.13f, 1.02f), P(-0.05f, 1.1f), P(0.09f, 1.07f), P(0.14f, 0.94f), P(0.07f, 0.8f), P(-0.08f, 0.82f), P(-0.14f, 0.92f) };
            for (int i = 0; i < hole.Length; i++) m.Three(P(0f, 0.95f), hole[i], hole[(i + 1) % hole.Length], Vector3.forward, TowerPainter.Hex(0x080A16), Black, Black);
            Split(m, 0.055f, Vector3.forward, Black, P(0.03f, 1.76f), P(-0.07f, 1.52f), P(0.05f, 1.34f), P(-0.04f, 1.18f), P(0.02f, 1f));
            Split(m, 0.055f, Vector3.forward, Black, P(0f, 0.9f), P(0.07f, 0.68f), P(-0.05f, 0.52f), P(0.03f, 0.3f));
            Split(m, 0.035f, Vector3.forward, Black, P(0.05f, 1.34f), P(0.12f, 1.4f), P(0.145f, 1.5f));
            Split(m, 0.035f, Vector3.forward, Black, P(-0.05f, 0.52f), P(-0.12f, 0.56f), P(-0.145f, 0.66f));
            return m.Made("Tower Wall Crack");
        });

        /// <summary>One loose stone, a metre each way (the fall).</summary>
        public static Mesh Loose => TowerShapes.Once("Tower Loose Stone", () =>
        {
            var m = new TowerPainter();
            Block(m, Vector3.zero, Vector3.one, Quaternion.identity, Face);
            return m.Made("Tower Loose Stone");
        });

        // A plain block with its upper edges light.
        private static void Block(TowerPainter m, Vector3 middle, Vector3 size, Quaternion turn, Color32 face)
        {
            var h = size * 0.5f;
            float cut = Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.22f;
            Vector3 P(float x, float y, float z) => middle + turn * new Vector3(x, y, z);
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0f, k * 90f, 0f);
                float w = k % 2 == 0 ? h.x : h.z, d = k % 2 == 0 ? h.z : h.x;
                Vector3 S(float x, float y, float z) { var p = q * new Vector3(x, 0f, z); return P(p.x, y, p.z); }
                var out_ = turn * (q * Vector3.forward);
                var c = TowerPainter.Shade(face, k % 2 == 0 ? 1f : 0.82f);
                m.Side(S(-w, -h.y, d), S(w, -h.y, d), S(w, h.y - cut, d), S(-w, h.y - cut, d), out_, TowerPainter.Shade(c, 0.8f), TowerPainter.Shade(c, 0.8f), c, c);
                m.Side(S(-w, h.y - cut, d), S(w, h.y - cut, d), S(w - cut, h.y, d - cut), S(-w + cut, h.y, d - cut), out_ + turn * Vector3.up, Bevel);
            }
            m.Side(P(-h.x + cut, h.y, -h.z + cut), P(-h.x + cut, h.y, h.z - cut), P(h.x - cut, h.y, h.z - cut), P(h.x - cut, h.y, -h.z + cut), turn * Vector3.up, TowerPainter.Shade(face, 1.12f));
            m.Side(P(-h.x, -h.y, -h.z), P(-h.x, -h.y, h.z), P(h.x, -h.y, h.z), P(h.x, -h.y, -h.z), turn * Vector3.down, Shadow);
        }

        /// <summary>What's left of it after the fall: low stones in a ring round where it stood, the middle clear.</summary>
        public static Mesh Rubble(float inner, float outer) => TowerShapes.Once("Round Tower Rubble", () =>
        {
            var m = new TowerPainter();
            var dice = new TowerDice(77);
            for (int i = 0; i < 26; i++)
            {
                float a = dice.Between(-180f, 180f), r = dice.Between(inner + 0.25f, outer), big = 0.25f * dice.Between(0.7f, 1.2f);
                Block(m, On(a, r, big * 0.24f), new Vector3(big * 1.4f, big * 0.8f, big), Quaternion.Euler(dice.Between(-18f, 18f), dice.Between(0f, 180f), dice.Between(-16f, 16f)), TowerPainter.Shade(Face, dice.Between(0.82f, 1.05f)));
            }
            return m.Made("Round Tower Rubble");
        });
    }
}
