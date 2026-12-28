using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// What Greenheart looks like at one moment, as flat coloured facets (from GPT's prototype of 2026-12-27,
    /// plan/art/Pumpkin-Tree/Snow-Fruit/Greenheart): the stem out of the fork's green pool, the eight leaves that hold the
    /// snowball from below, and the lights. Everything is in the world's metres. It keeps nothing and makes nothing:
    /// GreenheartBloom draws it.
    /// - The leaves lie on the ball, from its foot to the lower third of what is seen, so most of it stays white.
    /// - They keep their length while the ball swells: a bud round the small seed, a cup under the full fruit.
    /// - The tree's branches grow through the ball and out of it. Each leaf stands in a gap between them, turns with that gap
    ///   and is only as long as the gap is (the tables below), so no twig comes through it.
    /// - Opening bends them out from the foot, which stays where it is.
    /// - Where the wood rises round the ball at the end, their foot goes up with it: the cup stands on the green pool.
    /// </summary>
    public static class GreenheartShape
    {
        /// <summary>Never more than this, whatever the moment.</summary>
        public const int MostTriangles = 256;
        /// <summary>Seconds from the shell's break until the leaves are open, and until the last spark is gone.</summary>
        public const float OpensIn = 0.64f, SparksGone = 1.15f;
        /// <summary>Points of one green line on the trunk (Pose.way holds them one line after the other, from below).</summary>
        public const int LinePoints = 4;
        /// <summary>Seconds the tree's growth clip takes in the game: what Pose.age and When count in.</summary>
        public const float GrowsIn = 14f;

        public delegate void Face(Vector3 a, Vector3 b, Vector3 c, Color32 colour);

        /// <summary>One moment.</summary>
        public struct Pose
        {
            public Vector3 ball;    // the snowball drawn now: its middle
            public float radius;    // and its radius
            public Vector3 fork;    // where the stem stands in the wood
            public Vector3 north;   // the tree's own front, so the leaves don't turn
            public float share;     // the ball's size, 0.2 to 1 of its full one
            public float age;       // the tree's growth in seconds, 0 to GrowsIn, however fast it runs
            public float bud;       // 0 while the seed is under the soil, 1 when it's out
            public float open;      // seconds since the shell broke; under 0 while it holds
            public bool sparks;     // a real break: with its sparks
            public float clock;     // seconds, for the lights' way
            public float soil;      // the soil's height: no light under it
            public Vector3[] way;   // the green lines on the trunk
        }

        private const int Leaves = 8, Sides = 6, Seeds = 6, Climbers = 5, Sparks = 12;
        private const float FootAngle = 12f;    // degrees from the ball's foot where the leaves begin

        // The leaves' way through the tree's growth, measured on the tree itself (2026-12-27): it's one clip, the same every time.
        // At 5.2 s the twigs push the bud open; until 9 s most leaves wait short under them; then three big branches hold the
        // ball and the leaves grow up between them. One line a leaf, round the ball; one column a moment of When.
        private static readonly float[] When =
            { 4f, 5.1f, 5.4f, 5.7f, 6.3f, 7f, 7.8f, 8.5f, 9f, 9.5f, 10f, 10.6f, 11.4f, 12f, 12.6f, 13.3f };
        // Where it stands, in degrees round the ball (0 = the tree's front). They stay in this order.
        private static readonly float[] Turn =
        {
            285, 267, 267, 270, 274, 289, 303, 317, 326, 336, 343, 345, 345, 345, 338, 330,
            330, 313, 309, 306, 307, 320, 355, 375, 375, 370, 372, 375, 375, 375, 375, 375,
            375, 349, 357, 365, 380, 389, 396, 401, 402, 396, 402, 405, 405, 405, 405, 400,
            420, 438, 436, 433, 430, 428, 432, 434, 435, 435, 435, 435, 435, 435, 430, 422,
            465, 465, 466, 468, 470, 470, 467, 463, 463, 470, 479, 486, 491, 498, 504, 510,
            510, 491, 496, 501, 509, 517, 523, 529, 533, 542, 548, 554, 560, 560, 560, 560,
            555, 569, 570, 570, 576, 584, 585, 585, 590, 593, 599, 601, 609, 608, 608, 605,
            600, 600, 600, 603, 607, 612, 613, 612, 616, 619, 625, 631, 639, 635, 635, 635
        };
        // How far up the ball it may reach at most, in degrees from its own foot.
        private static readonly float[] Reach =
        {
            110,  88,  33,  41,  51,  51,  51,  51,  51,  51,  51,  51,  51,  51,  51,  51,
            110,  45,   9,  20,  22,  22,  51,  51,  51,  51,  51,  51,  51,  51,  51,  51,
             78,  62,   6,   6,   6,   6,   6,   9,  17,  30,  34,  35,  36,  36,  36,  36,
             78,  62,  12,  10,  10,  10,  12,  12,  14,  15,  16,  18,  24,  36,  36,  36,
            110,  88,  24,  12,  12,  12,  12,  15,  25,  46,  51,  51,  51,  51,  51,  51,
             78,  45,  12,  12,  12,  12,  12,  12,  15,  18,  24,  36,  36,  36,  36,  36,
             78,  62,  19,   9,   9,   9,   9,   9,   9,   9,  10,  21,  25,  25,  36,  36,
            110,  88,  49,  15,  15,  15,  17,  20,  50,  51,  51,  51,  51,  51,  51,  51
        };
        private static readonly bool[] Long = { true, true, false, false, true, false, false, true };

        private static readonly Color32 SapLight = Rgb(0xA6E455), SapDark = Rgb(0x79C24A), StemLight = Rgb(0x46B563), StemDark = Rgb(0x2C9457),
            DeepLight = Rgb(0x17805A), DeepDark = Rgb(0x0F6148), LeafLight = Rgb(0x3CC480), LeafDark = Rgb(0x1C9A6A),
            Snow = Rgb(0xF5FFFF), SnowShade = Rgb(0xB9E6FA), Gold = Rgb(0xE9AE45), GoldLight = Rgb(0xF6DC86);
        // (Alpha: they shine by themselves, see the shader.)
        private static readonly Color32[] Light =
            { Rgb(0xFFF4A0, 255), Rgb(0xE4FFC4, 255), Rgb(0x9BF58A, 255), Rgb(0x4FDCA0, 255) };

        public static void Build(Face put, in Pose p)
        {
            Cradle(put, p);
            if (p.open >= 0f)
            {
                if (p.sparks) Burst(put, p);
                return;
            }
            Climb(put, p);
            Gather(put, p);
        }

        // The stem and the leaves.
        private static void Cradle(Face put, in Pose p)
        {
            if (p.bud <= 0.01f) return;
            float r = p.radius;
            var down = p.fork - p.ball;
            float reach = down.magnitude;
            down = reach > 0.01f ? down / reach : Vector3.down;
            var north = Vector3.ProjectOnPlane(p.north, down).normalized;
            var east = Vector3.Cross(down, north);

            // The stem: broad in the pool, thin, then as wide as the leaves' foot. None once the ball sits in the wood.
            float gap = reach - r;
            float stands = Ease(0f, 0.08f, gap);
            float grown = Mathf.Lerp(0.4f, 1f, p.share);
            if (stands > 0.01f)
            {
                var foot = p.fork + down * 0.05f;
                var neck = Vector3.Lerp(p.ball + down * r, p.fork, 0.42f);
                var top = p.ball + down * (r * Mathf.Cos(FootAngle * Mathf.Deg2Rad));
                float wide = 0.17f * grown * stands, thin = 0.075f * grown * stands, cup = r * Mathf.Sin(FootAngle * Mathf.Deg2Rad) * p.bud;
                for (int i = 0; i < Sides; i++)
                {
                    float a = i * Mathf.PI * 2f / Sides, b = (i + 1) * Mathf.PI * 2f / Sides;
                    Vector3 ra = north * Mathf.Cos(a) + east * Mathf.Sin(a), rb = north * Mathf.Cos(b) + east * Mathf.Sin(b);
                    bool lit = i % 2 == 0;
                    Quad(put, foot + ra * wide, foot + rb * wide, neck + ra * thin, neck + rb * thin, lit ? SapLight : SapDark);
                    Quad(put, neck + ra * thin, neck + rb * thin, top + ra * cup, top + rb * cup, lit ? StemLight : StemDark);
                }
            }

            // How far up the ball the long leaves reach, in degrees from its foot: a bud round the seed, then the lower third.
            float young = 1f - Ease(0.32f, 0.72f, p.share);
            float rise = 24f * (1f - Ease(-0.04f, 0.1f, gap));
            float foot0 = FootAngle + rise, tip = Mathf.Lerp(63f, 122f, young) * p.bud;
            int key = Key(p.age, out float past);
            float before = Way(Turn, Leaves - 1, key, past) - 360f, turn = Way(Turn, 0, key, past);
            for (int i = 0; i < Leaves; i++)
            {
                bool big = Long[i];
                float after = i + 1 < Leaves ? Way(Turn, i + 1, key, past) : Way(Turn, 0, key, past) + 360f;
                // Each opens a breath after the one before it.
                float open = p.open < 0f ? 0f : Out(Mathf.Clamp01((p.open - i % 4 * 0.03f) / (OpensIn - 0.09f)));
                float bend = 1f + 0.55f * open;
                float at = turn * Mathf.Deg2Rad;
                float length = Mathf.Max(0f, Mathf.Min(tip * (big ? 1f : 0.74f) - FootAngle, Way(Reach, i, key, past)));
                float end = foot0 + length;
                // (Neighbours lie one over the other where they meet.)
                float lift = r * ((i % 2 == 0 ? 0.045f : 0.025f) + 0.05f * young);
                // Slim between the branches, and slimmer while it's short.
                float full = r * p.bud * Mathf.Lerp(0.75f, 1f, young) * Mathf.Clamp(length / 30f, 0.5f, 1f);

                // Its rows from the foot up: across the ring of leaves, its widest, where the snow begins, the tip.
                float t1 = foot0 + length * 0.4f, t2 = foot0 + length * Mathf.Lerp(0.77f, 0.9f, young);
                float toLeft = Mathf.Min((turn - before) * 0.5f * Mathf.Deg2Rad, 0.5f), toRight = Mathf.Min((after - turn) * 0.5f * Mathf.Deg2Rad, 0.5f);
                Row(p.ball, down, north, east, r, bend, foot0, at, toLeft, toRight, lift * 0.5f, 0f, out var l0, out var c0, out var r0);
                float half1 = Half(r, bend, t1, full * (big ? 0.31f : 0.27f)), half2 = Half(r, bend, t2, full * (big ? 0.2f : 0.17f));
                Row(p.ball, down, north, east, r, bend, t1, at, half1, half1, lift, r * 0.045f, out var l1, out var c1, out var r1);
                Row(p.ball, down, north, east, r, bend, t2, at, half2, half2, lift, r * 0.03f, out var l2, out var c2, out var r2);
                var out_ = north * Mathf.Cos(at) + east * Mathf.Sin(at);
                var top = On(p.ball, down, out_, r, bend, end, lift + r * 0.07f * open);

                Quad(put, l0, c0, l1, c1, DeepLight);
                Quad(put, c0, r0, c1, r1, DeepDark);
                Quad(put, l1, c1, l2, c2, LeafLight);
                Quad(put, c1, r1, c2, r2, LeafDark);
                put(l2, top, c2, Snow);
                put(c2, top, r2, SnowShade);

                // A thin gold vein on its fold.
                var side = (r1 - l1).normalized * (0.02f * full);
                var off = (c1 - p.ball).normalized * (r * 0.012f);
                put(c0 + off, c1 + off - side, c1 + off + side, Gold);
                put(c1 + off - side, c2 + off, c1 + off + side, GoldLight);
                before = turn;
                turn = after;
            }
        }

        // Between which two moments of When this is, and how far past the first (0 to 1).
        private static int Key(float age, out float past)
        {
            int k = 0;
            while (k < When.Length - 2 && age >= When[k + 1]) k++;
            past = Mathf.Clamp01((age - When[k]) / (When[k + 1] - When[k]));
            return k;
        }

        // One leaf's line of a table at that moment: a soft curve through its columns.
        private static float Way(float[] table, int leaf, int key, float past)
        {
            int line = leaf * When.Length;
            float a = table[line + key], b = table[line + key + 1], time = When[key + 1] - When[key], u = past;
            return a + (b - a) * u * u * (3f - 2f * u)
                     + time * u * (1f - u) * ((1f - u) * Slope(table, line, key) - u * Slope(table, line, key + 1));
        }

        private static float Slope(float[] table, int line, int key) => key == 0 || key == When.Length - 1 ? 0f
            : (table[line + key + 1] - table[line + key - 1]) / (When[key + 1] - When[key - 1]);

        // Half a leaf's width at this height, as an angle round the ball.
        private static float Half(float r, float bend, float angle, float wide)
        {
            float round = r * bend * Mathf.Sin(angle * Mathf.Deg2Rad / bend);
            return Mathf.Min(Mathf.Atan2(wide, Mathf.Max(0.001f, round)), 0.62f);
        }

        // One row across a leaf: its two edges on the ball and its fold a little higher.
        private static void Row(Vector3 ball, Vector3 down, Vector3 north, Vector3 east, float r, float bend, float angle, float at,
            float toLeft, float toRight, float lift, float fold, out Vector3 left, out Vector3 mid, out Vector3 right)
        {
            left = On(ball, down, north * Mathf.Cos(at - toLeft) + east * Mathf.Sin(at - toLeft), r, bend, angle, lift);
            mid = On(ball, down, north * Mathf.Cos(at) + east * Mathf.Sin(at), r, bend, angle, lift + fold);
            right = On(ball, down, north * Mathf.Cos(at + toRight) + east * Mathf.Sin(at + toRight), r, bend, angle, lift);
        }

        // A place on the ball, so many degrees from its foot; bent, on a wider ball that has the same foot (the same length
        // along it).
        private static Vector3 On(Vector3 ball, Vector3 down, Vector3 out_, float r, float bend, float angle, float lift)
        {
            float a = angle * Mathf.Deg2Rad / bend, wide = r * bend;
            return ball + down * (r - wide) + (down * Mathf.Cos(a) + out_ * Mathf.Sin(a)) * (wide + lift);
        }

        // Sparks run up the green lines on the trunk and into the fruit; what is still in the soil runs along the top of it.
        private static void Climb(Face put, in Pose p)
        {
            float shine = Ease(0.205f, 0.24f, p.share) * (1f - Ease(0.74f, 0.9f, p.share));
            int lines = p.way != null ? p.way.Length / LinePoints : 0;
            if (shine <= 0.01f || lines == 0) return;
            for (int i = 0; i < Climbers; i++)
            {
                float t = Mathf.Repeat(p.clock * 0.42f + i * 0.382f, 1f);
                int line = i % lines * LinePoints;
                Vector3 last = p.way[line + LinePoints - 1], at;
                if (t < 0.6f)
                {
                    float along = t / 0.6f * (LinePoints - 1);
                    int k = Mathf.Min((int)along, LinePoints - 2);
                    at = Vector3.Lerp(p.way[line + k], p.way[line + k + 1], along - k);
                }
                else
                {
                    // From the line's end round the outside of the wood into the ball's lower side.
                    float u = (t - 0.6f) / 0.4f;
                    var away = new Vector3(last.x - p.ball.x, 0f, last.z - p.ball.z).normalized;
                    var into = p.ball + (Vector3.down * 0.6f + away * 0.6f) * p.radius;
                    var over = Vector3.Lerp(last, into, 0.5f) + away * 0.22f;
                    at = Vector3.Lerp(Vector3.Lerp(last, over, u), Vector3.Lerp(over, into, u), u);
                }
                Star(put, Above(at, p.soil), 0.05f * shine * Mathf.Sqrt(Mathf.Sin(Mathf.PI * t)), i);
            }
        }

        // Six small lights drift in round the ball and are gone into it before it's full.
        private static void Gather(Face put, in Pose p)
        {
            float shine = Ease(0.205f, 0.26f, p.share);
            for (int i = 0; i < Seeds; i++)
            {
                float t = Ease(0.3f + 0.03f * i, 0.7f + 0.045f * i, p.share);
                float k = shine * (1f - Ease(0.8f, 1f, t));
                if (k <= 0.01f) continue;
                float a = p.clock * 1.1f + i * Mathf.PI / 3f + 2.2f * t;
                float far = Mathf.Lerp(p.radius + 0.4f, p.radius * 0.7f, t);
                float up = Mathf.Lerp(0.16f + 0.1f * Mathf.Sin(p.clock * 1.7f + i * 2f), -0.45f * p.radius, t);
                Star(put, Above(p.ball + new Vector3(Mathf.Sin(a) * far, up, Mathf.Cos(a) * far), p.soil), 0.055f * k, i);
            }
        }

        // The shell's break: one short shower from the cup's rim, up and out, gone well above anyone's eyes.
        private static void Burst(Face put, in Pose p)
        {
            float b = p.open;
            float k = Ease(0f, 0.12f, b) * (1f - Ease(0.42f, SparksGone, b));
            if (k <= 0.01f) return;
            for (int i = 0; i < Sparks; i++)
            {
                float a = i * Mathf.PI * 2f / Sparks + i % 3 * 0.14f;
                float far = p.radius * 1.05f + b * (0.8f + 0.2f * (i % 3));
                float up = -0.2f * p.radius + b * (1f + 0.4f * (i % 4)) - 1.05f * b * b;
                Star(put, p.ball + new Vector3(Mathf.Sin(a) * far, up, Mathf.Cos(a) * far), 0.075f * k, i);
            }
        }

        // A small bright eight-sided gem, taller than wide.
        private static void Star(Face put, Vector3 at, float size, int turn)
        {
            if (size < 0.002f) return;
            float a = turn * 0.7f;
            Vector3 up = Vector3.up * size, x = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (size * 0.5f), z = new Vector3(-x.z, 0f, x.x);
            for (int j = 0; j < 4; j++)
            {
                put(at + up, at + x, at + z, Light[j % 2]);
                put(at - up, at + z, at + x, Light[2 + j % 2]);
                var was = x;
                x = z;
                z = -was;
            }
        }

        // Left and right, below and above.
        private static void Quad(Face put, Vector3 l, Vector3 r, Vector3 topL, Vector3 topR, Color32 colour)
        {
            put(l, topL, topR, colour);
            put(l, topR, r, colour);
        }

        private static Vector3 Above(Vector3 at, float soil) => new Vector3(at.x, Mathf.Max(at.y, soil + 0.06f), at.z);

        private static float Ease(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        // Quick, then soft, a touch past its end and back.
        private static float Out(float t)
        {
            float u = t - 1f;
            return 1f + 1.9f * u * u * u + 0.9f * u * u;
        }

        private static Color32 Rgb(int hex, byte shines = 0) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, shines);
    }
}
