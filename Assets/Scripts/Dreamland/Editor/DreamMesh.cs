using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland.EditorTools
{
    /// <summary>
    /// Simple low-poly shapes in the bowling kit's own palette (SlimeBowl_Palette: 32 colour columns, each light at the top and dark
    /// at the bottom), for the things the project has no model of. One material for all of them, so they batch.
    /// </summary>
    public class DreamMesh
    {
        // The palette's columns.
        public const int Wood = 0, Brown = 1, DarkWood = 2, Red = 3, Cream = 4, Stone = 5, Slate = 6, Leaf = 7, Moss = 8, Bark = 9,
            Rock = 10, Coal = 11, Pumpkin = 12, Olive = 13, Grass = 14, DeepGrass = 15, Lime = 16, Night = 17, Gold = 18, GlowYellow = 19,
            GlowPurple = 20, GlowFire = 21, GlowOrange = 22, GlowPeach = 23, GlowGreen = 24, GlowRed = 25, GlowBlue = 26, GlowGold = 27,
            Lavender = 28, White = 29, Black = 30, Grey = 31;

        private readonly List<Vector3> points = new();
        private readonly List<Vector2> uvs = new();
        private readonly List<Color> colours = new();
        private readonly List<int> tris = new();
        private Matrix4x4 at = Matrix4x4.identity;

        public int Triangles => tris.Count / 3;

        /// <summary>What's added next is placed so.</summary>
        public DreamMesh At(Vector3 position, Vector3 euler = default, float scale = 1f)
        {
            at = Matrix4x4.TRS(position, Quaternion.Euler(euler), Vector3.one * scale);
            return this;
        }

        public DreamMesh At(Matrix4x4 m)
        {
            at = m;
            return this;
        }

        public static Vector2 Uv(int column, float light) => new((column + 0.5f) / 32f, Mathf.Lerp(0.04f, 0.96f, light));

        public DreamMesh Tri(Vector3 a, Vector3 b, Vector3 c, int column, float la, float lb, float lc)
        {
            int n = points.Count;
            points.Add(at.MultiplyPoint3x4(a));
            points.Add(at.MultiplyPoint3x4(b));
            points.Add(at.MultiplyPoint3x4(c));
            uvs.Add(Uv(column, la));
            uvs.Add(Uv(column, lb));
            uvs.Add(Uv(column, lc));
            tris.Add(n);
            tris.Add(n + 1);
            tris.Add(n + 2);
            return this;
        }

        /// <summary>a b c d round the face, clockwise seen from its front.</summary>
        public DreamMesh Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int column, float la, float lb, float lc, float ld)
        {
            Tri(a, b, c, column, la, lb, lc);
            return Tri(a, c, d, column, la, lc, ld);
        }

        public DreamMesh Box(Vector3 centre, Vector3 size, int column, float top = 0.95f, float bottom = 0.35f, float taper = 0f)
        {
            var h = size * 0.5f;
            float tx = h.x * (1f - taper), tz = h.z * (1f - taper);
            Vector3 P(float x, float y, float z) => centre + new Vector3(x, y, z);
            Vector3 a = P(-h.x, -h.y, -h.z), b = P(h.x, -h.y, -h.z), c = P(h.x, -h.y, h.z), d = P(-h.x, -h.y, h.z);
            Vector3 e = P(-tx, h.y, -tz), f = P(tx, h.y, -tz), g = P(tx, h.y, tz), i = P(-tx, h.y, tz);
            Quad(i, g, f, e, column, top, top, top, top);
            Quad(a, b, c, d, column, bottom * 0.6f, bottom * 0.6f, bottom * 0.6f, bottom * 0.6f);
            float m = Mathf.Lerp(bottom, top, 0.75f), m2 = Mathf.Lerp(bottom, top, 0.6f);
            Quad(a, e, f, b, column, bottom, m, m, bottom);
            Quad(c, g, i, d, column, bottom, m, m, bottom);
            Quad(b, f, g, c, column, bottom, m2, m2, bottom);
            Quad(d, i, e, a, column, bottom, m2, m2, bottom);
            return this;
        }

        /// <summary>Rings of (radius, height) round Y, from bottom to top; flat faces. A radius of 0 closes it to a point.</summary>
        public DreamMesh Lathe(int sides, int column, float bottomLight, float topLight, params Vector2[] rings) =>
            Lathe(sides, _ => column, bottomLight, topLight, rings);

        public DreamMesh Lathe(int sides, System.Func<int, int> column, float bottomLight, float topLight, params Vector2[] rings)
        {
            float lo = rings[0].y, hi = lo;
            foreach (var r in rings) { lo = Mathf.Min(lo, r.y); hi = Mathf.Max(hi, r.y); }
            float Light(float y) => hi - lo < 0.0001f ? topLight : Mathf.Lerp(bottomLight, topLight, (y - lo) / (hi - lo));
            for (int k = 0; k + 1 < rings.Length; k++)
            {
                Vector2 p = rings[k], q = rings[k + 1];
                float lp = Light(p.y), lq = Light(q.y);
                for (int s = 0; s < sides; s++)
                {
                    float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
                    Vector3 u0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), u1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    Vector3 p0 = u0 * p.x + Vector3.up * p.y, p1 = u1 * p.x + Vector3.up * p.y;
                    Vector3 q0 = u0 * q.x + Vector3.up * q.y, q1 = u1 * q.x + Vector3.up * q.y;
                    if (p.x > 0.00001f) Tri(p0, q0, p1, column(k), lp, lq, lp);
                    if (q.x > 0.00001f) Tri(p1, q0, q1, column(k), lp, lq, lq);
                }
            }
            return this;
        }

        public DreamMesh Ball(Vector3 centre, Vector3 radii, int sides, int rings, int column, float low = 0.35f, float high = 0.95f)
        {
            var was = at;
            at *= Matrix4x4.TRS(centre, Quaternion.identity, radii);
            var line = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.PI * (i / (float)rings - 0.5f);
                line[i] = new Vector2(i == 0 || i == rings ? 0f : Mathf.Cos(a), Mathf.Sin(a));
            }
            Lathe(sides, column, low, high, line);
            at = was;
            return this;
        }

        /// <summary>A stick from a to b, r0 thick at a and r1 at b, closed at both ends.</summary>
        public DreamMesh Stick(Vector3 a, Vector3 b, float r0, float r1, int sides, int column, float low = 0.35f, float high = 0.9f)
        {
            var was = at;
            var way = b - a;
            at *= Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, way), Vector3.one);
            float l = way.magnitude;
            Lathe(sides, column, low, high, new Vector2(0f, 0f), new Vector2(r0, 0f), new Vector2(r1, l), new Vector2(0f, l));
            at = was;
            return this;
        }

        public DreamMesh Ring(Vector3 centre, float radius, float thick, int sides, int tube, int column, float low = 0.35f, float high = 0.95f, float from = 0f, float to = 360f)
        {
            Vector3 P(int s, int t)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(from, to, s / (float)sides), b = t * Mathf.PI * 2f / tube;
                var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                return centre + o * (radius + Mathf.Cos(b) * thick) + Vector3.forward * (Mathf.Sin(b) * thick);
            }
            float L(int t) => Mathf.Lerp(low, high, Mathf.Cos(t * Mathf.PI * 2f / tube) * 0.5f + 0.5f);
            for (int s = 0; s < sides; s++)
                for (int t = 0; t < tube; t++)
                    Quad(P(s, t), P(s + 1, t), P(s + 1, t + 1), P(s, t + 1), column, L(t), L(t), L(t + 1), L(t + 1));
            return this;
        }

        /// <summary>A flat shape cut out of the XY plane (corners clockwise seen from -Z), Thick deep.</summary>
        public DreamMesh Plate(Vector2[] corners, float thick, int column, float front = 0.9f, float side = 0.5f)
        {
            var mid = Vector2.zero;
            foreach (var c in corners) mid += c;
            mid /= corners.Length;
            float z = thick * 0.5f;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 a = corners[i], b = corners[(i + 1) % corners.Length];
                Tri(new(mid.x, mid.y, -z), new(a.x, a.y, -z), new(b.x, b.y, -z), column, front, front, front);
                Tri(new(mid.x, mid.y, z), new(b.x, b.y, z), new(a.x, a.y, z), column, front, front, front);
                Quad(new(a.x, a.y, -z), new(a.x, a.y, z), new(b.x, b.y, z), new(b.x, b.y, -z), column, side, side, side, side);
            }
            return this;
        }

        public static Vector2[] Star(int tips, float outer, float inner)
        {
            var p = new Vector2[tips * 2];
            for (int i = 0; i < p.Length; i++)
            {
                float a = Mathf.PI * 0.5f - i * Mathf.PI / tips, r = i % 2 == 0 ? outer : inner;
                p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return p;
        }

        /// <summary>A pumpkin: ribs, a stem.</summary>
        public DreamMesh PumpkinShape(Vector3 centre, float r, int column = Pumpkin, int sides = 12)
        {
            var was = at;
            at *= Matrix4x4.Translate(centre);
            const int rings = 6;
            Vector3 P(int s, int k)
            {
                float a = s * Mathf.PI * 2f / sides, e = Mathf.PI * (k / (float)rings - 0.5f);
                float rib = s % 2 == 0 ? 1f : 0.88f;
                float w = Mathf.Cos(e) * r * rib;
                float dip = (k == 0 || k == rings) ? 0.72f : 1f;
                return new Vector3(Mathf.Cos(a) * w, Mathf.Sin(e) * r * 0.78f * dip, Mathf.Sin(a) * w);
            }
            float L(int s, int k) => Mathf.Lerp(0.25f, 0.95f, k / (float)rings) * (s % 2 == 0 ? 1f : 0.7f);
            for (int s = 0; s < sides; s++)
                for (int k = 0; k < rings; k++)
                {
                    if (k > 0) Tri(P(s, k), P(s, k + 1), P(s + 1, k), column, L(s, k), L(s, k + 1), L(s + 1, k));
                    if (k < rings - 1) Tri(P(s + 1, k), P(s, k + 1), P(s + 1, k + 1), column, L(s + 1, k), L(s, k + 1), L(s + 1, k + 1));
                }
            Stick(new(0f, r * 0.5f, 0f), new(r * 0.12f, r * 0.95f, 0f), r * 0.12f, r * 0.08f, 5, Olive);
            at = was;
            return this;
        }

        /// <summary>Everything after Mark (a point count) gets this vertex colour (for the materials that read it).</summary>
        public int Mark => points.Count;
        public DreamMesh Paint(int from, Color colour)
        {
            while (colours.Count < points.Count) colours.Add(Color.white);
            for (int i = from; i < points.Count; i++) colours[i] = colour;
            return this;
        }

        /// <summary>Colour red = how high it is, for the cloud material.</summary>
        public DreamMesh PaintByHeight(float low, float high)
        {
            colours.Clear();
            foreach (var p in points) colours.Add(new Color(Mathf.InverseLerp(low, high, p.y), 0f, 0f, 1f));
            return this;
        }

        public DreamMesh Roughen(float amount, int seed)
        {
            // The same nudge for the same place, so nothing tears.
            var moved = new Dictionary<Vector3Int, Vector3>();
            var rnd = new System.Random(seed);
            for (int i = 0; i < points.Count; i++)
            {
                var key = Vector3Int.RoundToInt(points[i] * 500f);
                if (!moved.TryGetValue(key, out var by))
                    moved[key] = by = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * (2f * amount);
                points[i] += by;
            }
            return this;
        }

        public Mesh Make(Mesh into)
        {
            into.Clear();
            into.indexFormat = points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            into.SetVertices(points);
            into.SetUVs(0, uvs);
            if (colours.Count > 0)
            {
                Paint(points.Count, Color.white);
                into.SetColors(colours);
            }
            into.SetTriangles(tris, 0);
            into.RecalculateNormals();
            into.RecalculateBounds();
            return into;
        }
    }
}
