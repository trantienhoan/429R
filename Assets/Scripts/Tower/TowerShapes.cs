using System.Collections.Generic;
using UnityEngine;

namespace Game.Tower
{
    /// <summary>
    /// The few simple meshes of the tower, made once in code: stones, the deck, braces, the clover, rings on the ground. Stone and
    /// wood lie on them by the metre, so every block has the same grain. (The round tower is in Tower Masonry, the dunes in Tower Drifts.)
    /// </summary>
    public static class TowerShapes
    {
        /// <summary>Puts corners and sides together.</summary>
        public class Maker
        {
            private readonly List<Vector3> at = new(), up = new();
            private readonly List<Vector2> uv = new();
            private readonly List<int> tri = new();
            /// <summary>Where the next parts go: they're made as if it were here, and put there.</summary>
            public Matrix4x4 place = Matrix4x4.identity;

            public void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float tile, Vector2 off = default)
            {
                (a, b, c, d) = (place.MultiplyPoint3x4(a), place.MultiplyPoint3x4(b), place.MultiplyPoint3x4(c), place.MultiplyPoint3x4(d));
                var n = Vector3.Cross(b - a, d - a).normalized;
                int k = at.Count;
                // (By the metre, along the side's own two ways.)
                var x = (b - a).normalized;
                var y = Vector3.Cross(n, x);
                // (On a wall always level: stones never stand on their ends.)
                if (Mathf.Abs(n.y) < 0.7f && Mathf.Abs(x.y) > Mathf.Abs(y.y)) (x, y) = (y, -x);
                foreach (var p in new[] { a, b, c, d })
                {
                    at.Add(p);
                    up.Add(n);
                    uv.Add(new Vector2(Vector3.Dot(p, x), Vector3.Dot(p, y)) / tile + off);
                }
                tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }

            /// <summary>A block, its edges cut off a little so they catch the light.</summary>
            public void Block(Vector3 middle, Vector3 size, Quaternion turn, float cut, float tile)
            {
                var h = size * 0.5f;
                cut = Mathf.Min(cut, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.8f);
                var off = new Vector2(Frac(middle.x * 0.37f + middle.z * 0.71f), Frac(middle.y * 0.53f + middle.z * 0.17f));
                Vector3 P(float x, float y, float z) => middle + turn * new Vector3(x, y, z);
                for (int axis = 0; axis < 3; axis++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int u = (axis + 1) % 3, v = (axis + 2) % 3;
                        Vector3 C(float su, float sv)
                        {
                            var p = Vector3.zero;
                            p[axis] = s * h[axis];
                            p[u] = su * (h[u] - cut);
                            p[v] = sv * (h[v] - cut);
                            return P(p.x, p.y, p.z);
                        }
                        if (s > 0) Side(C(-1, -1), C(1, -1), C(1, 1), C(-1, 1), tile, off);
                        else Side(C(-1, -1), C(-1, 1), C(1, 1), C(1, -1), tile, off);
                        // The cut edges between this side and the next one round (each once).
                        for (int t = -1; t <= 1; t += 2)
                        {
                            Vector3 E(float along, bool mine)
                            {
                                var p = Vector3.zero;
                                p[axis] = s * (mine ? h[axis] : h[axis] - cut);
                                p[u] = t * (mine ? h[u] - cut : h[u]);
                                p[v] = along * (h[v] - cut);
                                return P(p.x, p.y, p.z);
                            }
                            if (s * t > 0) Side(E(-1, true), E(-1, false), E(1, false), E(1, true), tile, off);
                            else Side(E(-1, true), E(1, true), E(1, false), E(-1, false), tile, off);
                        }
                    }
                // The eight corners.
                for (int i = 0; i < 8; i++)
                {
                    float x = (i & 1) == 0 ? -1 : 1, y = (i & 2) == 0 ? -1 : 1, z = (i & 4) == 0 ? -1 : 1;
                    Vector3 a = P(x * h.x, y * (h.y - cut), z * (h.z - cut)), b = P(x * (h.x - cut), y * h.y, z * (h.z - cut)), c = P(x * (h.x - cut), y * (h.y - cut), z * h.z);
                    if (x * y * z > 0) Three(a, b, c);
                    else Three(a, c, b);
                }
            }

            public void Three(Vector3 a, Vector3 b, Vector3 c)
            {
                (a, b, c) = (place.MultiplyPoint3x4(a), place.MultiplyPoint3x4(b), place.MultiplyPoint3x4(c));
                var n = Vector3.Cross(b - a, c - a).normalized;
                int k = at.Count;
                foreach (var p in new[] { a, b, c })
                {
                    at.Add(p);
                    up.Add(n);
                    // (Its picture from the side it looks to: never drawn out on a steep one.)
                    uv.Add(Mathf.Abs(n.y) >= 0.55f ? new Vector2(p.x, p.z) : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                }
                tri.AddRange(new[] { k, k + 1, k + 2 });
            }

            /// <summary>A flat round top, its picture's middle (a share of it) over it.</summary>
            public void Disc(Vector3 middle, float radius, int sides, float pictureFrom, float pictureTo)
            {
                int k = at.Count;
                at.Add(middle);
                up.Add(Vector3.up);
                uv.Add(Vector2.one * ((pictureFrom + pictureTo) * 0.5f));
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                    at.Add(middle + new Vector3(d.x, 0f, d.y) * radius);
                    up.Add(Vector3.up);
                    uv.Add(Vector2.one * ((pictureFrom + pictureTo) * 0.5f) + d * ((pictureTo - pictureFrom) * 0.5f));
                    if (i > 0) tri.AddRange(new[] { k, k + i, k + i + 1 });
                }
            }

            public Mesh Made(string name)
            {
                var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                m.SetVertices(at);
                m.SetNormals(up);
                m.SetUVs(0, uv);
                m.SetTriangles(tri, 0);
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }

            private static float Frac(float f) => f - Mathf.Floor(f);
        }

        private static readonly Dictionary<string, Mesh> made = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => made.Clear();

        /// <summary>Made the first time it's asked for.</summary>
        internal static Mesh Once(string name, System.Func<Mesh> make)
        {
            if (made.TryGetValue(name, out var m) && m != null) return m;
            return made[name] = make();
        }

        /// <summary>The tower's own body: three rings of big stones, a wider one under the deck, without its top.</summary>
        public static Mesh Body(float high, float radius) => Once("Tower Body", () =>
        {
            var m = new Maker();
            var dice = new TowerDice(429);
            const int rings = 4;
            for (int ring = 0; ring < rings; ring++)
            {
                bool last = ring == rings - 1;
                float r = radius * (last ? 0.98f : 0.8f - 0.03f * ring), low = ring * high / rings, tall = high / rings;
                int stones = last ? 12 : 9;
                for (int i = 0; i < stones; i++)
                {
                    float a = (i + ring % 2 * 0.5f) * 360f / stones;
                    float wide = 2f * r * Mathf.Tan(Mathf.PI / stones) * 0.985f, deep = 0.42f + dice.Between(-0.03f, 0.05f);
                    m.Block(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, low + tall * 0.5f, r - deep * 0.5f + dice.Between(-0.015f, 0.03f)), new Vector3(wide, tall * 0.985f, deep), Quaternion.Euler(0f, a, 0f), 0.035f, 2.6f);
                }
            }
            return m.Made("Tower Body");
        });

        public static Mesh Top(float radius) => Once("Tower Top", () =>
        {
            var m = new Maker();
            m.Disc(Vector3.zero, radius, 24, 0.24f, 0.76f);
            return m.Made("Tower Top");
        });

        /// <summary>The low wall round the deck: stones between the open places. Gaps: where the ways to see and shoot go (degrees, half their width).</summary>
        public static Mesh Wall(float radius, params Vector2[] gaps) => Once("Tower Wall", () =>
        {
            var m = new Maker();
            var dice = new TowerDice(17);
            const int stones = 22;
            for (int i = 0; i < stones; i++)
            {
                float a = i * 360f / stones;
                bool open = false;
                foreach (var g in gaps) open |= Mathf.Abs(Mathf.DeltaAngle(a, g.x)) < g.y;
                if (open) continue;
                // (Behind the player it's higher.)
                float back = Mathf.InverseLerp(60f, 130f, Mathf.Abs(Mathf.DeltaAngle(0f, a))), tall = Mathf.Lerp(0.24f, i % 2 == 0 ? 0.72f : 0.46f, back) + dice.Between(-0.02f, 0.02f);
                float wide = 2f * radius * Mathf.Tan(Mathf.PI / stones) * 0.97f;
                m.Block(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, tall * 0.5f, radius - 0.12f), new Vector3(wide, tall, 0.26f), Quaternion.Euler(0f, a + dice.Between(-1.5f, 1.5f), 0f), 0.03f, 2.6f);
            }
            return m.Made("Tower Wall");
        });

        /// <summary>A support's stones, along +Z: a foot in front, a step, the arm up to the deck. From the deck's rim out to Reach.</summary>
        public static Mesh Arm(float rim, float reach, float high) => Once($"Tower Arm {reach:0.00}", () =>
        {
            var m = new Maker();
            float foot = reach - 0.32f;
            m.Block(new Vector3(0f, 0.26f, foot), new Vector3(0.82f, 0.52f, 0.64f), Quaternion.identity, 0.05f, 2.6f);
            m.Block(new Vector3(0.02f, 0.62f, foot - 0.14f), new Vector3(0.62f, 0.24f, 0.44f), Quaternion.Euler(0f, 4f, 0f), 0.04f, 2.6f);
            // Steps of stone between the foot and the tower.
            float length = foot - rim;
            for (int i = 0; i < 3; i++)
            {
                float t = (i + 0.7f) / 3.4f, z = foot - 0.3f - length * t, tall = Mathf.Lerp(0.55f, high * 0.78f, t);
                m.Block(new Vector3(0f, tall * 0.5f, z), new Vector3(0.44f - 0.02f * i, tall, length / 3.3f), Quaternion.Euler(0f, (i % 2 * 2 - 1) * 1.5f, 0f), 0.035f, 2.6f);
            }
            return m.Made("Tower Arm");
        });

        /// <summary>Its two wooden braces, from the foot up to the deck.</summary>
        public static Mesh Braces(float rim, float reach, float high) => Once($"Tower Braces {reach:0.00}", () =>
        {
            var m = new Maker();
            foreach (float side in new[] { -0.29f, 0.29f })
            {
                Vector3 a = new(side, 0.5f, reach - 0.4f), b = new(side * 0.85f, high - 0.1f, rim - 0.12f);
                m.Block((a + b) * 0.5f, new Vector3(0.13f, 0.15f, (b - a).magnitude), Quaternion.LookRotation(b - a), 0.02f, 1.2f);
            }
            return m.Made("Tower Braces");
        });

        // One heart of a clover, its point in the middle, on the way this turn gives.
        private static void Heart(Maker m, Quaternion turn)
        {
            const int n = 14;
            var rim = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = Mathf.Lerp(-1f, 1f, i / (float)n), a = t * 112f * Mathf.Deg2Rad;
                float r = 0.225f * (1f + 0.16f * Mathf.Cos(2f * a)) * (1f - 0.24f * Mathf.Exp(-t * t * 30f));
                rim[i] = new Vector3(Mathf.Sin(a) * r, 0f, 0.255f + Mathf.Cos(a) * r);
            }
            Vector3 mid = turn * new Vector3(0f, 0.075f, 0.24f), point = Vector3.zero;
            for (int i = 0; i < n; i++) m.Three(mid, turn * rim[i], turn * rim[i + 1]);
            m.Three(mid, turn * rim[n], point);
            m.Three(mid, point, turn * rim[0]);
        }

        private static void Stalk(Maker m)
        {
            var stem = Quaternion.Euler(0f, 180f, 0f);
            m.Block(stem * new Vector3(0.02f, 0.01f, 0.36f), new Vector3(0.05f, 0.05f, 0.34f), stem * Quaternion.Euler(0f, 8f, 0f), 0.01f, 1f);
        }

        /// <summary>Four leaves and a stem, lying flat (its face up), one metre across.</summary>
        public static Mesh Clover => Once("Tower Clover", () =>
        {
            var m = new Maker();
            for (int leaf = 0; leaf < 4; leaf++) Heart(m, Quaternion.Euler(0f, 45f + leaf * 90f, 0f));
            Stalk(m);
            return m.Made("Tower Clover");
        });

        /// <summary>One leaf of it, along +Z.</summary>
        public static Mesh Leaf => Once("Tower Leaf", () =>
        {
            var m = new Maker();
            Heart(m, Quaternion.identity);
            return m.Made("Tower Leaf");
        });

        public static Mesh Stem => Once("Tower Stem", () =>
        {
            var m = new Maker();
            Stalk(m);
            return m.Made("Tower Stem");
        });

        /// <summary>A flame, a metre high, its foot a third of that wide.</summary>
        public static Mesh Flame => Once("Tower Flame", () =>
        {
            var m = new Maker();
            const int n = 6;
            Vector3 P(int i, float r, float y, float lean) => new(Mathf.Sin(i * Mathf.PI * 2f / n) * r + lean, y, Mathf.Cos(i * Mathf.PI * 2f / n) * r);
            for (int i = 0; i < n; i++)
            {
                Vector3 a = P(i, 0.1f, 0f, 0f), b = P(i + 1, 0.1f, 0f, 0f), c = P(i, 0.17f, 0.28f, 0.01f), d = P(i + 1, 0.17f, 0.28f, 0.01f), e = P(i, 0.09f, 0.62f, 0.05f), f = P(i + 1, 0.09f, 0.62f, 0.05f), top = new(0f, 1f, 0f);
                m.Three(a, d, b);
                m.Three(a, c, d);
                m.Three(c, f, d);
                m.Three(c, e, f);
                m.Three(e, top, f);
            }
            return m.Made("Tower Flame");
        });

        /// <summary>A bud about to open (the Bloom): five petals round a point, 1 m high. A coin looks nothing like it.</summary>
        public static Mesh Bud => Once("Tower Bud", () =>
        {
            var m = new Maker();
            for (int petal = 0; petal < 5; petal++)
            {
                var turn = Quaternion.Euler(0f, petal * 72f, 0f);
                Vector3 foot = turn * new Vector3(0f, 0.12f, 0.05f), tip = turn * new Vector3(0f, 1f, 0.06f), left = turn * new Vector3(-0.24f, 0.5f, 0.22f), right = turn * new Vector3(0.24f, 0.5f, 0.22f), mid = turn * new Vector3(0f, 0.46f, 0.36f);
                m.Three(foot, mid, left);
                m.Three(left, mid, tip);
                m.Three(foot, right, mid);
                m.Three(mid, right, tip);
            }
            m.Block(new Vector3(0f, 0.05f, 0f), new Vector3(0.09f, 0.2f, 0.09f), Quaternion.identity, 0.02f, 1f);
            return m.Made("Tower Bud");
        });

        /// <summary>What's left of it all: low stones in a ring, the middle clear, the front (+Z) low.</summary>
        public static Mesh Rubble(float inner, float outer) => Once("Tower Rubble", () =>
        {
            var m = new Maker();
            var dice = new TowerDice(77);
            for (int i = 0; i < 26; i++)
            {
                float a = dice.Between(-180f, 180f), back = Mathf.InverseLerp(30f, 130f, Mathf.Abs(a)), r = dice.Between(inner + 0.25f, outer);
                float big = Mathf.Lerp(0.2f, 0.42f, back) * dice.Between(0.7f, 1.15f);
                m.Block(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, big * 0.24f, r), new Vector3(big * 1.4f, big * 0.8f, big), Quaternion.Euler(dice.Between(-18f, 18f), dice.Between(0f, 180f), dice.Between(-16f, 16f)), 0.03f, 2.6f);
            }
            return m.Made("Tower Rubble");
        });

        /// <summary>A flat ring on the ground, a metre to its outer edge (Thin: its share from the edge in), the edge up a little.</summary>
        public static Mesh Ring(float thin) => Once("Tower Ring " + thin.ToString("0.00"), () =>
        {
            const int n = 40;
            var at = new Vector3[(n + 1) * 2];
            var uv = new Vector2[at.Length];
            var up = new Vector3[at.Length];
            var tri = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                at[i * 2] = d * (1f - thin);
                at[i * 2 + 1] = d;
                uv[i * 2] = new Vector2(i / (float)n, 0f);
                uv[i * 2 + 1] = new Vector2(i / (float)n, 1f);
                up[i * 2] = up[i * 2 + 1] = Vector3.up;
                if (i == n) break;
                int k = i * 2;
                tri.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
            }
            var m = new Mesh { name = "Tower Ring", hideFlags = HideFlags.DontSave };
            m.vertices = at;
            m.normals = up;
            m.uv = uv;
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        });

        /// <summary>A flat strip along +Z from nothing to one metre, a metre wide (a ram's line on the ground).</summary>
        public static Mesh Strip => Once("Tower Strip", () =>
        {
            var m = new Mesh { name = "Tower Strip", hideFlags = HideFlags.DontSave };
            m.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(-0.5f, 0f, 0.82f), new Vector3(0.5f, 0f, 0.82f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.9f, 0f, 0.8f), new Vector3(0f, 0f, 1f), new Vector3(0.9f, 0f, 0.8f) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.uv = new Vector2[7];
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6 };
            m.RecalculateBounds();
            return m;
        });

        // ------------------------------------------------------------------------------------------------ the open deck

        /// <summary>The deck's planks, cut round, flush with each other: a hair of dark between them (what lies under them).</summary>
        public static Mesh Planks(float radius) => Once("Tower Planks", () =>
        {
            var m = new Maker();
            const int planks = 10, sides = 24;
            float wide = radius * 2f / planks;
            // How far the round deck (24 sides) goes at this x.
            float Reach(float x)
            {
                float a = Mathf.Asin(Mathf.Clamp(Mathf.Abs(x) / radius, 0f, 1f)) / (2f * Mathf.PI) * sides;
                int i = Mathf.Min(sides / 4 - 1, Mathf.FloorToInt(a));
                float a0 = i * 2f * Mathf.PI / sides, a1 = (i + 1) * 2f * Mathf.PI / sides;
                float t = Mathf.Clamp01((Mathf.Abs(x) - Mathf.Sin(a0) * radius) / ((Mathf.Sin(a1) - Mathf.Sin(a0)) * radius));
                return Mathf.Lerp(Mathf.Cos(a0), Mathf.Cos(a1), t) * radius;
            }
            for (int i = 0; i < planks; i++)
            {
                float x0 = -radius + i * wide + 0.004f, x1 = x0 + wide - 0.008f;
                // (In three parts each: the round edge stays round.)
                for (int k = 0; k < 3; k++)
                {
                    float l = Mathf.Lerp(x0, x1, k / 3f), r = Mathf.Lerp(x0, x1, (k + 1) / 3f);
                    m.Side(new Vector3(l, 0f, -Reach(l)), new Vector3(l, 0f, Reach(l)), new Vector3(r, 0f, Reach(r)), new Vector3(r, 0f, -Reach(r)), 1.2f, new Vector2(i * 0.37f, i * 0.21f));
                }
            }
            return m.Made("Tower Planks");
        });

        // ------------------------------------------------------------------------------------------------ the signs

        /// <summary>A bit of a ring on the deck, this many degrees long, its middle at +Z.</summary>
        public static Mesh Arc(float radius, float wide, float degrees) => Once($"Tower Arc {degrees:0}", () =>
        {
            var m = new Maker();
            const int n = 6;
            for (int i = 0; i < n; i++)
            {
                float a = (i / (float)n - 0.5f) * degrees * Mathf.Deg2Rad, b = ((i + 1) / (float)n - 0.5f) * degrees * Mathf.Deg2Rad;
                Vector3 P(float angle, float r) => new(Mathf.Sin(angle) * r, 0f, Mathf.Cos(angle) * r);
                m.Side(P(a, radius - wide), P(a, radius), P(b, radius), P(b, radius - wide), 1f);
            }
            return m.Made("Tower Arc");
        });

        /// <summary>Two arrow heads one after the other, pointing to +X, seen from -Z; one unit high.</summary>
        public static Mesh Chevron => Once("Tower Chevron", () =>
        {
            var m = new Maker();
            foreach (float x in new[] { -0.36f, 0.1f })
            {
                Vector3 P(float px, float py) => new(x + px, py, 0f);
                m.Side(P(-0.1f, 0.5f), P(0.12f, 0.5f), P(0.42f, 0f), P(0.2f, 0f), 1f);
                m.Side(P(0.2f, 0f), P(0.42f, 0f), P(0.12f, -0.5f), P(-0.1f, -0.5f), 1f);
            }
            return m.Made("Tower Chevron");
        });

        /// <summary>One stone, a metre each way.</summary>
        public static Mesh Chunk => Once("Tower Chunk", () =>
        {
            var m = new Maker();
            m.Block(Vector3.zero, Vector3.one, Quaternion.identity, 0.07f, 2.6f);
            return m.Made("Tower Chunk");
        });

        public static MeshRenderer Show(string name, Transform under, Mesh mesh, Material look, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = look;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            return r;
        }
    }
}
