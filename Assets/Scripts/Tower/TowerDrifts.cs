using UnityEngine;

namespace Game.Tower
{
    /// <summary>
    /// The shapes of the dunes round the Last Tower (plan/art/429-Last-Tower.md, 2026-12-28): 3 m wide, 1.3 m high, 2 m deep, the
    /// front (towards the tower) to -Z. The cap is one soft sheet of snow that stays joined to the ground at both sides: only its
    /// middle opens (the share of every corner; the shader turns them, round the cap's own middle, which is its back edge). Under
    /// it a bent hollow, and what never moves: a bank over each of its ends, blue ice in the corners, a few lumps. Two looks: snow,
    /// and earth with moss (Halloween). All six dunes use the same few meshes.
    /// </summary>
    public static class TowerDrifts
    {
        /// <summary>Where the cap's own middle is, from the dune's.</summary>
        public static readonly Vector3 Hinge = Vector3.forward;

        private class Inks
        {
            public Color32 top, body, low, under, ice, floor, hollow, deep, crack;
        }

        private static readonly Inks snow = new()
        {
            top = TowerPainter.Hex(0xF4F8FF), body = TowerPainter.Hex(0xC6D2F0), low = TowerPainter.Hex(0x98A5CE), under = TowerPainter.Hex(0x8AA9DF), ice = TowerPainter.Hex(0x75ACE6, 0.1f),
            floor = TowerPainter.Hex(0x8794C4), hollow = TowerPainter.Hex(0x213968), deep = TowerPainter.Hex(0x14234A), crack = TowerPainter.Hex(0x5F80C0),
        };

        // (On dark ground at night: a little light of their own.)
        private static readonly Inks earth = new()
        {
            top = TowerPainter.Hex(0x6F8A36, 0.16f), body = TowerPainter.Hex(0x7A5534, 0.16f), low = TowerPainter.Hex(0x4E3522, 0.16f), under = TowerPainter.Hex(0x35231A, 0.16f), ice = TowerPainter.Hex(0x4F6B2A, 0.16f),
            floor = TowerPainter.Hex(0x3A2838, 0.2f), hollow = TowerPainter.Hex(0x2D1748, 0.3f), deep = TowerPainter.Hex(0x190B2C, 0.3f), crack = TowerPainter.Hex(0x23140E, 0.1f),
        };

        private const int Across = 11, Along = 8;
        private const float Wide = 1.5f;

        private static float Bump(float x, float middle, float wide) => Mathf.Exp(-(x - middle) * (x - middle) / (wide * wide));

        // How high it is over this line across it (-1 left end, 1 right end): a broad back, highest a little to the right, a
        // shoulder on the left.
        private static float Crest(float s)
        {
            float d = Mathf.Abs(s - 0.08f) / (s < 0.08f ? 1.1f : 0.95f);
            return 0.09f + 1.14f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(d, 2.3f)), 1.05f) + 0.12f * Bump(s, -0.62f, 0.17f);
        }

        private static float Front(float s) => -0.97f * Mathf.Sqrt(1f - 0.74f * s * s) + 0.045f * Mathf.Sin(s * 6.3f + 0.7f);
        private static float Back(float s) => 0.98f * Mathf.Sqrt(1f - 0.62f * s * s);

        /// <summary>How much this line lifts: all of it in the middle, nothing at both ends.</summary>
        private static float Share(float x)
        {
            float s = (x / Wide + 0.02f) / 0.9f;
            return Mathf.Pow(Mathf.Clamp01(1f - s * s), 0.85f);
        }

        // On the cap: from its lip (0) over the crest to its back edge (1). Steep and round in front, a long slope behind.
        private static Vector3 On(float s, float t)
        {
            float a = t * Mathf.PI, z0 = Front(s), z1 = Back(s), high = Crest(s);
            float y = high * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), t < 0.5f ? 0.8f : 1.3f), z = Mathf.Lerp(z0, z1, 0.5f - 0.5f * Mathf.Cos(a));
            // (It leans out over its lip a little.)
            z -= 0.13f * Mathf.Sin(a) * high * (1f - t * 0.6f);
            return new Vector3(s * Wide, y - 0.05f * Mathf.Abs(Mathf.Cos(a)), z);
        }

        private static readonly float[] outside = { 0f, 0.07f, 0.17f, 0.29f, 0.42f, 0.57f, 0.76f, 1f }, inside = { 0.02f, 0.14f, 0.34f, 0.6f, 0.9f };

        private static float Line(int i) => Mathf.Lerp(-1f, 1f, i / (Across - 1f));

        // The same from inside, a hand and a half thick.
        private static Vector3 Lining(float s, float t)
        {
            var p = On(s, t);
            return new Vector3(p.x * 0.97f, p.y * 0.87f, p.z * 0.87f);
        }

        public static Mesh Cap(bool dark) => TowerShapes.Once(dark ? "Dune Cap Earth" : "Dune Cap", () =>
        {
            var c = dark ? earth : snow;
            var m = new TowerPainter { place = Matrix4x4.Translate(-Hinge), lifts = p => Share(p.x) };
            m.Sheet(Across, Along, (i, j) => On(Line(i), outside[j]), (i, j) => On(Line(i), outside[j]) - new Vector3(Line(i) * 0.9f, 0.1f, 0.15f), (i, j) =>
            {
                var p = On(Line(i), outside[j]);
                float up = Mathf.Clamp01(p.y / 1.25f);
                // Lightest along the crest, in the shade under its bulge; one bright patch right of the middle.
                var ink = up < 0.4f ? TowerPainter.Mix(c.low, c.body, up / 0.4f) : TowerPainter.Mix(c.body, c.top, (up - 0.4f) / 0.6f * 0.65f);
                if (j is 3 or 4 && i is 6 or 7) ink = c.top;
                return j == 0 ? c.under : ink;
            });
            // Its lip: a soft underside from the outer edge to the lining.
            m.Sheet(Across, 2, (i, j) => j == 0 ? On(Line(i), 0f) : Lining(Line(i), inside[0]), (_, _) => new Vector3(0f, -1f, -0.2f), (_, j) => j == 0 ? c.under : TowerPainter.Mix(c.under, c.hollow, 0.55f));
            m.Sheet(Across, inside.Length, (i, j) => Lining(Line(i), inside[j]), (i, j) => new Vector3(0f, 0.2f, 0.1f) - Lining(Line(i), inside[j]),
                (_, j) => j == 0 ? TowerPainter.Mix(c.under, c.hollow, 0.55f) : j == 1 ? c.hollow : c.deep);
            var mesh = m.Made("Dune Cap");
            // (Room for it to open: the shader moves it, Unity doesn't know.)
            mesh.bounds = new Bounds(new Vector3(0f, 0.9f, -1f), new Vector3(3.4f, 2.2f, 2.6f));
            return mesh;
        });

        /// <summary>What stays: a bank over each end of the cap, ice in the corners, lumps; and the bent hollow behind them.</summary>
        public static Mesh Bed(bool dark) => TowerShapes.Once(dark ? "Dune Bed Earth" : "Dune Bed", () =>
        {
            var c = dark ? earth : snow;
            var m = new TowerPainter();
            var top = TowerPainter.Mix(c.body, c.top, 0.55f);
            m.Heap(new Vector3(-1.44f, -0.05f, -0.18f), new Vector3(0.5f, 0.56f, 0.9f), 20f, 9, 3, 0.07f, top, c.low);
            m.Heap(new Vector3(1.47f, -0.05f, -0.12f), new Vector3(0.52f, 0.44f, 0.94f), -24f, 9, 3, 0.07f, top, c.low);
            m.Heap(new Vector3(-1.05f, -0.03f, -1.16f), new Vector3(0.19f, 0.13f, 0.14f), 20f, 6, 1, 0.1f, c.top, c.low);
            m.Heap(new Vector3(1.12f, -0.03f, -1.12f), new Vector3(0.22f, 0.15f, 0.16f), 70f, 6, 1, 0.1f, c.top, c.low);
            // Ice where the cap comes down behind the banks: a glint at rest, the opening's two sides when it's up.
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 P(float x, float y, float z) => new(x * s, y, z);
                Vector3 a = P(0.83f, -0.02f, -0.9f), f = P(1.16f, -0.02f, -0.94f), b = P(0.95f, 0.3f, -0.66f), d = P(1.05f, 0.52f, -0.2f), e = P(0.98f, 0f, 0.14f);
                var looks = new Vector3(-0.8f * s, 0.2f, -1f);
                m.Three(a, f, b, looks, c.ice, TowerPainter.Shade(c.ice, 0.85f), TowerPainter.Shade(c.ice, 1.15f));
                m.Three(f, d, b, looks, TowerPainter.Shade(c.ice, 0.85f), c.ice, TowerPainter.Shade(c.ice, 1.15f));
                m.Three(a, b, e, looks, TowerPainter.Shade(c.ice, 0.75f), TowerPainter.Shade(c.ice, 0.9f), TowerPainter.Shade(c.ice, 0.4f));
                m.Three(b, d, e, looks, TowerPainter.Shade(c.ice, 0.9f), TowerPainter.Shade(c.ice, 0.75f), TowerPainter.Shade(c.ice, 0.4f));
            }
            // The hollow: out of the trodden snow in front it goes down into the dark, and up behind the eyes.
            const int lines = 9;
            float[] far = { -0.9f, -0.6f, -0.2f, 0.36f, 0.58f, 0.5f }, up = { 0.015f, 0.02f, 0.025f, 0.05f, 0.36f, 0.62f };
            float S(int i) => Mathf.Lerp(-0.86f, 0.86f, i / (lines - 1f));
            Vector3 In(int i, int j)
            {
                float s = S(i), deep = Mathf.Sqrt(1f - 0.75f * s * s), high = Mathf.Min(1f, Crest(s) / 1.24f);
                return new Vector3(s * Wide * (j >= 4 ? 0.9f : 0.97f), j >= 4 ? up[j] * high : up[j], far[j] * deep);
            }
            m.Sheet(lines, far.Length, In, (_, j) => j <= 2 ? Vector3.up : new Vector3(0f, 0.3f, -1f), (i, j) =>
            {
                bool end = i == 0 || i == lines - 1;
                return j switch
                {
                    0 => c.floor,
                    1 => end ? TowerPainter.Mix(c.floor, c.hollow, 0.6f) : TowerPainter.Mix(c.floor, c.hollow, 0.85f),
                    2 => c.hollow,
                    _ => TowerPainter.Mix(c.hollow, c.deep, j == 3 ? 0.5f : 1f),
                };
            });
            return m.Made("Dune Bed");
        });

        /// <summary>The cracks in the cap (its own middle, and it opens with it): First: the short one that comes before the slit.</summary>
        public static Mesh Cracks(bool dark, bool first) => TowerShapes.Once((dark ? "Dune Cracks Earth" : "Dune Cracks") + (first ? " First" : ""), () =>
        {
            var c = dark ? earth : snow;
            var m = new TowerPainter { place = Matrix4x4.Translate(-Hinge), lifts = p => Share(p.x) };
            // (A hair over the snow: that's in flat bits between its lines.)
            Vector3 P(float s, float t) => Skin(s, t);
            void Line(float wide, params Vector2[] way)
            {
                // (In short bits: it lies on the round snow.)
                for (int i = 0; i + 1 < way.Length; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        Vector2 u = Vector2.Lerp(way[i], way[i + 1], k * 0.5f), v = Vector2.Lerp(way[i], way[i + 1], (k + 1) * 0.5f);
                        Vector3 a = P(u.x, u.y), b = P(v.x, v.y), looks = (a + b) * 0.5f - new Vector3(0f, 0.1f, 0.2f), side = Vector3.Cross(looks, b - a).normalized;
                        float wa = i == 0 && k == 0 ? 0.004f : wide * 0.5f, wb = i + 2 == way.Length && k == 1 ? 0.004f : wide * 0.5f;
                        m.Side(a - side * wa, b - side * wb, b + side * wb, a + side * wa, looks, c.crack);
                    }
            }
            if (first) Line(0.042f, new Vector2(-0.06f, 0.44f), new Vector2(-0.2f, 0.3f), new Vector2(0.04f, 0.19f), new Vector2(-0.08f, 0.1f));
            else
            {
                Line(0.036f, new Vector2(-0.2f, 0.3f), new Vector2(-0.42f, 0.25f), new Vector2(-0.5f, 0.14f));
                Line(0.036f, new Vector2(0.04f, 0.19f), new Vector2(0.24f, 0.23f), new Vector2(0.4f, 0.15f));
                Line(0.028f, new Vector2(0.24f, 0.23f), new Vector2(0.34f, 0.34f));
            }
            var mesh = m.Made("Dune Cracks");
            mesh.bounds = new Bounds(new Vector3(0f, 0.9f, -1f), new Vector3(3.4f, 2.2f, 2.6f));
            return mesh;
        });

        // On the flat bits of the cap as it's really drawn, a finger's breadth out.
        private static Vector3 Skin(float s, float t)
        {
            float u = (s + 1f) * 0.5f * (Across - 1);
            int i = Mathf.Clamp((int)u, 0, Across - 2), j = 0;
            while (j + 2 < Along && t > outside[j + 1]) j++;
            float fu = u - i, fv = Mathf.InverseLerp(outside[j], outside[j + 1], t);
            Vector3 a = On(Line(i), outside[j]), b = On(Line(i + 1), outside[j]), c = On(Line(i + 1), outside[j + 1]), d = On(Line(i), outside[j + 1]);
            var n = Vector3.Cross(c - a, d - b).normalized;
            var p = Vector3.Lerp(Vector3.Lerp(a, b, fu), Vector3.Lerp(d, c, fu), fv);
            if (Vector3.Dot(n, p - new Vector3(p.x, 0.1f, 0.2f)) < 0f) n = -n;
            return p + n * 0.022f;
        }

        /// <summary>Two cross eyes, looking to -Z, half a metre from one's end to the other's.</summary>
        public static Mesh Eyes => TowerShapes.Once("Dune Eyes", () =>
        {
            var m = new TowerPainter();
            Color32 rim = TowerPainter.Hex(0xFFCB32, 1f), bright = TowerPainter.Hex(0xFFE850, 1f);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 P(float x, float y, float z = 0f) => new(x * s, y, z);
                // (Cut off slanting above: they're up to something.)
                var round = new[] { P(0.27f, 0.12f), P(0.07f, 0.035f), P(0.055f, -0.06f), P(0.12f, -0.125f), P(0.22f, -0.115f), P(0.28f, -0.02f) };
                for (int i = 0; i < round.Length; i++) m.Three(P(0.16f, -0.01f, -0.05f), round[i], round[(i + 1) % round.Length], Vector3.back, bright, rim, rim);
            }
            return m.Made("Dune Eyes");
        });

        /// <summary>One crumb of it, a metre across.</summary>
        public static Mesh Crumb(bool dark) => TowerShapes.Once(dark ? "Dune Crumb Earth" : "Dune Crumb", () =>
        {
            var c = dark ? earth : snow;
            var m = new TowerPainter();
            const int n = 5;
            Vector3 P(int i, int ring) => ring == 0 ? Vector3.up * 0.5f : ring == 3 ? Vector3.down * 0.5f
                : new Vector3(Mathf.Sin((i + ring * 0.5f) * 2f * Mathf.PI / n) * 0.47f, ring == 1 ? 0.2f : -0.22f, Mathf.Cos((i + ring * 0.5f) * 2f * Mathf.PI / n) * 0.47f);
            for (int i = 0; i < n; i++)
            {
                void One(Vector3 a, Vector3 b, Vector3 d, Color32 ink) => m.Three(a, b, d, a + b + d, ink);
                One(P(i, 0), P(i, 1), P(i + 1, 1), c.top);
                One(P(i, 1), P(i + 1, 1), P(i, 2), i % 2 == 0 ? c.top : c.body);
                One(P(i + 1, 1), P(i, 2), P(i + 1, 2), c.body);
                One(P(i, 3), P(i, 2), P(i + 1, 2), c.low);
            }
            return m.Made("Dune Crumb");
        });

        /// <summary>The king's wave: a ridge of thrown-up snow on its way to -Z, a metre and a half wide, its foot on the ground.</summary>
        public static Mesh Ridge(bool dark) => TowerShapes.Once(dark ? "King's Ridge Earth" : "King's Ridge", () =>
        {
            var c = dark ? earth : snow;
            var m = new TowerPainter();
            const int across = 9;
            float[] z = { -0.36f, -0.46f, -0.24f, 0.08f, 0.46f, 0.95f }, y = { -0.03f, 0.3f, 0.58f, 0.46f, 0.2f, -0.03f };
            Vector3 P(int i, int j)
            {
                float s = Mathf.Lerp(-1f, 1f, i / (across - 1f)), high = Mathf.Pow(Mathf.Max(0f, 1f - s * s * 0.99f), 0.7f) * (1f + 0.17f * Mathf.Sin(i * 2.6f + 1f));
                return new Vector3(s * 0.8f, j is 0 or 5 ? y[j] : y[j] * high, z[j] * (j >= 3 ? 1f - 0.35f * s * s : 1f) + 0.34f * s * s);
            }
            m.Sheet(across, z.Length, P, (i, j) => P(i, j) - new Vector3(P(i, j).x * 0.6f, -0.05f, 0.2f), (_, j) => j switch { 0 => c.low, 1 => TowerPainter.Mix(c.ice, c.body, 0.5f), 2 => c.top, 3 => TowerPainter.Mix(c.top, c.body, 0.5f), 4 => c.body, _ => c.low });
            return m.Made("King's Ridge");
        });
    }
}
