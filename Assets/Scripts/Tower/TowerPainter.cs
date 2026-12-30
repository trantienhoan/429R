using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Tower
{
    /// <summary>
    /// Puts painted corners and sides together for the "429/Tower Paint" shader: every corner has its colour (as it looks) and,
    /// for a dune's cap, its share of the lift. Which way a side looks is said, so nothing is ever inside out.
    /// </summary>
    public class TowerPainter
    {
        private readonly List<Vector3> at = new(), up = new();
        private readonly List<Color32> ink = new();
        private readonly List<Vector2> share = new();
        private readonly List<int> tri = new();
        /// <summary>Where the next parts go: they're made as if it were here, and put there.</summary>
        public Matrix4x4 place = Matrix4x4.identity;
        /// <summary>The share of the lift of a corner, by where it's made (or null: nothing lifts).</summary>
        public Func<Vector3, float> lifts;

        public int Triangles => tri.Count / 3;

        /// <summary>A colour as it's written (0xRRGGBB), and how much it shines by itself (0-1).</summary>
        public static Color32 Hex(uint rgb, float shines = 0f) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)Mathf.RoundToInt(Mathf.Clamp01(shines) * 255f));

        /// <summary>Lighter (over 1) or darker.</summary>
        public static Color32 Shade(Color32 c, float k)
        {
            static byte One(float f) => (byte)Mathf.Clamp(Mathf.RoundToInt(f), 0, 255);
            return new Color32(One(c.r * k), One(c.g * k), One(c.b * k), c.a);
        }

        public static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);

        private int Corner(Vector3 p, Vector3 n, Color32 c)
        {
            at.Add(place.MultiplyPoint3x4(p));
            up.Add(place.MultiplyVector(n).normalized);
            ink.Add(c);
            share.Add(new Vector2(lifts?.Invoke(p) ?? 0f, 0f));
            return at.Count - 1;
        }

        /// <summary>A flat side with a colour at each corner; it looks this way.</summary>
        public void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 looks, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
        {
            var n = Vector3.Cross(c - a, d - b);
            if (Vector3.Dot(n, looks) < 0f)
            {
                (b, d) = (d, b);
                (cb, cd) = (cd, cb);
                n = -n;
            }
            int k = Corner(a, n, ca);
            Corner(b, n, cb);
            Corner(c, n, cc);
            Corner(d, n, cd);
            tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }

        public void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 looks, Color32 all) => Side(a, b, c, d, looks, all, all, all, all);

        public void Three(Vector3 a, Vector3 b, Vector3 c, Vector3 looks, Color32 ca, Color32 cb, Color32 cc)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, looks) < 0f)
            {
                (b, c) = (c, b);
                (cb, cc) = (cc, cb);
                n = -n;
            }
            int k = Corner(a, n, ca);
            Corner(b, n, cb);
            Corner(c, n, cc);
            tri.AddRange(new[] { k, k + 1, k + 2 });
        }

        public void Three(Vector3 a, Vector3 b, Vector3 c, Vector3 looks, Color32 all) => Three(a, b, c, looks, all, all, all);

        /// <summary>A soft bent sheet, so many corners by so many: its light goes round it without edges. Looks: which way it looks at a corner, roughly.</summary>
        public void Sheet(int across, int along, Func<int, int, Vector3> where, Func<int, int, Vector3> looks, Func<int, int, Color32> colour)
        {
            var p = new Vector3[across * along];
            var n = new Vector3[p.Length];
            for (int j = 0; j < along; j++)
                for (int i = 0; i < across; i++) p[j * across + i] = where(i, j);
            var faces = new List<int>();
            void One(int a, int b, int c)
            {
                var f = Vector3.Cross(p[b] - p[a], p[c] - p[a]);
                if (f.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(f, looks(a % across, a / across) + looks(b % across, b / across) + looks(c % across, c / across)) < 0f)
                {
                    (b, c) = (c, b);
                    f = -f;
                }
                n[a] += f;
                n[b] += f;
                n[c] += f;
                faces.Add(a);
                faces.Add(b);
                faces.Add(c);
            }
            for (int j = 0; j + 1 < along; j++)
                for (int i = 0; i + 1 < across; i++)
                {
                    int a = j * across + i, b = a + 1, c = b + across, d = a + across;
                    // (Along the shorter way across: no fold where it bends most.)
                    if ((p[a] - p[c]).sqrMagnitude <= (p[b] - p[d]).sqrMagnitude)
                    {
                        One(a, b, c);
                        One(a, c, d);
                    }
                    else
                    {
                        One(a, b, d);
                        One(b, c, d);
                    }
                }
            int first = at.Count;
            for (int i = 0; i < p.Length; i++) Corner(p[i], n[i].sqrMagnitude > 1e-12f ? n[i] : Vector3.up, colour(i % across, i / across));
            foreach (int f in faces) tri.Add(first + f);
        }

        /// <summary>A soft low heap: its foot on the ground, so far to the sides, up and along.</summary>
        public void Heap(Vector3 foot, Vector3 size, float turn, int sides, int rings, float uneven, Color32 top, Color32 low)
        {
            var q = Quaternion.Euler(0f, turn, 0f);
            Vector3 P(int i, int j)
            {
                float a = i % sides * 2f * Mathf.PI / sides, h = j * Mathf.PI * 0.5f / rings;
                float r = Mathf.Cos(h) * (1f + uneven * Mathf.Sin(i % sides * 2.4f + turn));
                return foot + q * new Vector3(Mathf.Sin(a) * r * size.x, Mathf.Sin(h) * size.y, Mathf.Cos(a) * r * size.z);
            }
            Sheet(sides + 1, rings + 1, P, (i, j) => P(i, j) - foot + Vector3.up * 0.02f, (i, j) => Mix(low, top, j / (float)rings));
        }

        public Mesh Made(string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.SetVertices(at);
            m.SetNormals(up);
            m.SetColors(ink);
            if (lifts != null) m.SetUVs(0, share);
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
