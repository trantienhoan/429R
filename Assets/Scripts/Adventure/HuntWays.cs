using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The ways through a hide and seek's furniture (the rooms' NavMesh is one flat sheet: it knows no furniture). The floor in
    /// squares, free or not for him, looked at a few squares a frame; then how far every square is from him, and the way there.
    /// </summary>
    public class HuntWays
    {
        // (A loose thing up to this big, corner to corner, he pushes past: a book, a small paper box. A crate he goes round.)
        private const float Size = 0.2f, Small = 0.55f;
        private const byte Shut = 0, Open = 1, Loose = 3;
        private static readonly Collider[] hits = new Collider[24];
        private static readonly RaycastHit[] rays = new RaycastHit[16];

        private readonly int side;
        private readonly float edge;
        private readonly byte[] floor;
        private readonly float[] far;
        private readonly int[] from;
        private readonly Queue<int> next = new();
        private readonly List<Vector3> squares = new();

        /// <summary>The room's floor, this far from its middle each way.</summary>
        public HuntWays(float half)
        {
            side = Mathf.Max(3, Mathf.FloorToInt(half * 2f / Size) + 1);
            edge = (side - 1) * Size * 0.5f;
            floor = new byte[side * side];
            far = new float[floor.Length];
            from = new int[floor.Length];
        }

        public int Squares => floor.Length;
        public Vector3 At(int i) => new(i % side * Size - edge, 0f, i / side * Size - edge);
        public bool Free(int i) => floor[i] != Shut;
        public float FarTo(int i) => far[i];

        private Transform self;

        private int IndexOf(Vector3 at)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt((at.x + edge) / Size), 0, side - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt((at.z + edge) / Size), 0, side - 1);
            return z * side + x;
        }

        /// <summary>Looks at the whole floor (himself and the player don't count; small loose things he can push past).</summary>
        public IEnumerator Look(Transform him, float radius, int aFrame = 260)
        {
            self = him;
            for (int i = 0; i < floor.Length; i++)
            {
                if (i > 0 && i % aFrame == 0) yield return null;
                if (him == null) yield break;
                floor[i] = Kind(At(i), him, radius);
            }
        }

        private static byte Kind(Vector3 at, Transform him, float radius)
        {
            byte kind = Open;
            int n = Physics.OverlapCapsuleNonAlloc(at + Vector3.up * (radius + 0.08f), at + Vector3.up * (radius + 0.25f), radius, hits,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i];
                if (Nothing(c, him)) continue;
                if (!IsLoose(c)) return Shut;
                kind = Loose;
            }
            return kind;
        }

        private static bool Nothing(Collider c, Transform him) => (him != null && c.transform.IsChildOf(him)) || Weapons.Blast.IsPlayer(c) || Fist.IsFistBall(c);

        /// <summary>Small and not fixed: he pushes past it.</summary>
        public static bool IsLoose(Collider c) => c.attachedRigidbody is { } body && body != null && !body.isKinematic && c.bounds.size.magnitude <= Small;

        // Nothing solid between him and there, as high as he is now.
        private bool Clear(Vector3 here, Vector3 to)
        {
            here.y += 0.12f;
            to.y = here.y;
            var line = to - here;
            int n = Physics.RaycastNonAlloc(here, line.normalized, rays, line.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!Nothing(rays[i].collider, self) && !IsLoose(rays[i].collider)) return false;
            return true;
        }

        /// <summary>How far every square is from here, keeping this far off the player (nearly as far costs more).</summary>
        public void Flood(Vector3 here, Vector3 player, float keepOff)
        {
            for (int i = 0; i < far.Length; i++) { far[i] = float.MaxValue; from[i] = -1; }
            next.Clear();
            // (Squeezed in behind something, his own square may be shut: from the free ones round him.)
            bool shut = !Free(IndexOf(here));
            // (On top of something, or wedged: straight out of it, then, whatever's in the way.)
            for (int turn = shut ? 0 : 1; turn < 2 && next.Count == 0; turn++)
                for (int i = 0; i < floor.Length; i++)
                {
                    float d = Flat(At(i) - here);
                    float reach = !shut ? Size * 0.75f : turn == 0 ? 0.75f : 1.3f;
                    if (d > reach || !Free(i) || (turn == 0 && !Clear(here, At(i)))) continue;
                    far[i] = d;
                    next.Enqueue(i);
                }
            while (next.Count > 0)
            {
                int i = next.Dequeue();
                int x = i % side, z = i / side;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        int u = x + dx, v = z + dz;
                        if ((dx == 0 && dz == 0) || u < 0 || v < 0 || u >= side || v >= side) continue;
                        int j = v * side + u;
                        if (!Free(j)) continue;
                        // (Never round a corner through the corner.)
                        if (dx != 0 && dz != 0 && (!Free(z * side + u) || !Free(v * side + x))) continue;
                        float off = Flat(At(j) - player);
                        if (off < keepOff && off < Flat(At(i) - player)) continue;
                        float step = (dx != 0 && dz != 0 ? 1.414f : 1f) * Size * floor[j] * (off < keepOff + 0.7f ? 3f : 1f);
                        if (far[i] + step >= far[j] - 0.0001f) continue;
                        far[j] = far[i] + step;
                        from[j] = i;
                        next.Enqueue(j);
                    }
            }
        }

        /// <summary>The free square he can reach that's nearest to this spot (-1: none within half a metre).</summary>
        public int Nearest(Vector3 to)
        {
            int best = -1;
            float least = 0.5f;
            for (int i = 0; i < floor.Length; i++)
            {
                if (far[i] >= float.MaxValue) continue;
                float d = Flat(At(i) - to);
                if (d >= least) continue;
                least = d;
                best = i;
            }
            return best;
        }

        /// <summary>The way to that square, straight wherever it can be.</summary>
        public void WayTo(int to, List<Vector3> points)
        {
            points.Clear();
            squares.Clear();
            for (int i = to, n = 0; i >= 0 && n < floor.Length; i = from[i], n++) squares.Add(At(i));
            squares.Reverse();
            int at = 0;
            while (at < squares.Count - 1)
            {
                int on = squares.Count - 1;
                while (on > at + 1 && !Straight(squares[at], squares[on])) on--;
                points.Add(squares[on]);
                at = on;
            }
            if (points.Count == 0 && squares.Count > 0) points.Add(squares[0]);
        }

        private bool Straight(Vector3 a, Vector3 b)
        {
            float length = Flat(b - a);
            int steps = Mathf.CeilToInt(length / 0.1f);
            for (int i = 0; i <= steps; i++)
                if (floor[IndexOf(Vector3.Lerp(a, b, i / (float)Mathf.Max(1, steps)))] != Open) return false;
            return true;
        }

        private static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);
    }
}
