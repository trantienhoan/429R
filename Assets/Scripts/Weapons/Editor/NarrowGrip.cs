using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// A copy of a weapon's model with a slimmer grip where the hand goes (Grip Trials): the handle keeps its thick ends, and only
    /// a stretch of it is narrowed, thinner and thicker bit by bit along its length. Everything outside that stretch, and every
    /// other piece of the model (a gun's jaw, a hammer's head), stays as it is, to the point: its shape, its picture and its bones.
    /// </summary>
    internal static class NarrowGrip
    {
        private struct Point
        {
            public Vector3 at, normal;
            public Vector2 uv;
            public BoneWeight bone;
        }

        /// <summary>
        /// Middle and Axis: the handle, in the model's own space (Units: how many of the model's units make a metre). Steps: along
        /// the handle in metres from the middle, how slim it is there: 0 as thick as it was, 1 the Radius (metres). In between it
        /// goes evenly, and outside the first and the last nothing changes.
        /// </summary>
        internal static Mesh Make(Mesh source, Vector3 middle, Vector3 axis, float units, (float at, float slim)[] steps, float radius)
        {
            axis.Normalize();
            radius *= units;
            var rings = steps.Select(s => s.at * units).ToArray();
            float first = rings[0], last = rings[^1];
            Vector3[] vs = source.vertices, ns = source.normals;
            var uvs = source.uv;
            var bones = source.boneWeights;
            Point Of(int i) => new() { at = vs[i], normal = ns[i], uv = uvs.Length > 0 ? uvs[i] : default, bone = bones.Length > 0 ? bones[i] : default };
            float Along(Vector3 p) => Vector3.Dot(p - middle, axis);
            Vector3 Out(Vector3 p) => p - middle - axis * Along(p);

            var tris = source.triangles;
            var pieces = Pieces(vs, tris, units);
            // The handle is the piece that's all round the middle: its nearest corner line is the nearest of all.
            int handle = Enumerable.Range(0, tris.Length / 3)
                .Where(t => Mathf.Min(Along(vs[tris[t * 3]]), Along(vs[tris[t * 3 + 1]]), Along(vs[tris[t * 3 + 2]])) < 0f && Mathf.Max(Along(vs[tris[t * 3]]), Along(vs[tris[t * 3 + 1]]), Along(vs[tris[t * 3 + 2]])) > 0f)
                .GroupBy(t => pieces[t]).OrderBy(g => g.Average(t => (Out(vs[tris[t * 3]]).magnitude + Out(vs[tris[t * 3 + 1]]).magnitude + Out(vs[tris[t * 3 + 2]]).magnitude) / 3f)).First().Key;

            var kept = new List<int>();
            var cut = new List<Point[]>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                float a = Along(vs[tris[i]]), b = Along(vs[tris[i + 1]]), c = Along(vs[tris[i + 2]]);
                if (pieces[i / 3] != handle || Mathf.Max(a, b, c) <= first || Mathf.Min(a, b, c) >= last) kept.AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
                else cut.Add(new[] { Of(tris[i]), Of(tris[i + 1]), Of(tris[i + 2]) });
            }
            foreach (float at in rings) cut = cut.SelectMany(t => Split(t, at, Along)).ToList();

            // Where its own middle is at each step (it may bend), and how thick it is there.
            var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var up = Vector3.Cross(axis, side);
            var centre = new Vector3[rings.Length];
            var thick = new float[rings.Length];
            for (int k = 0; k < rings.Length; k++)
            {
                float at = rings[k];
                var round = cut.SelectMany(t => t).Where(p => Mathf.Abs(Along(p.at) - at) < 1e-4f * units).Select(p => Out(p.at)).ToList();
                if (round.Count == 0) throw new System.InvalidOperationException($"{source.name}: no handle {steps[k].at * 1000f:0} mm from the grip.");
                float Half(Vector3 way) => (round.Min(p => Vector3.Dot(p, way)) + round.Max(p => Vector3.Dot(p, way))) * 0.5f;
                centre[k] = side * Half(side) + up * Half(up);
                thick[k] = round.Max(p => (p - centre[k]).magnitude);
            }
            Vector3 Slim(Vector3 p)
            {
                float a = Along(p);
                if (a <= first + 1e-5f * units || a >= last - 1e-5f * units) return p;
                int k = 0;
                while (k < rings.Length - 2 && a > rings[k + 1]) k++;
                float s = Mathf.InverseLerp(rings[k], rings[k + 1], a);
                var mid = Vector3.Lerp(centre[k], centre[k + 1], s);
                float share = Mathf.Lerp(1f, Mathf.Min(1f, radius / Mathf.Lerp(thick[k], thick[k + 1], s)), Mathf.Lerp(steps[k].slim, steps[k + 1].slim, s));
                return middle + axis * a + mid + (Out(p) - mid) * share;
            }

            List<Vector3> at2 = vs.ToList(), normal2 = ns.ToList();
            List<Vector2> uv2 = uvs.ToList();
            var bone2 = bones.ToList();
            foreach (var t in cut)
            {
                bool moved = t.Any(p => Along(p.at) > first + 1e-4f * units && Along(p.at) < last - 1e-4f * units);
                var to = t.Select(p => Slim(p.at)).ToArray();
                // (In metres: a model made at a hundredth of its size has faces too small for Normalized, and they'd go black.)
                var face = Vector3.Cross((to[1] - to[0]) / units, (to[2] - to[0]) / units);
                if (face.sqrMagnitude < 1e-16f) continue;
                for (int k = 0; k < 3; k++)
                {
                    kept.Add(at2.Count);
                    at2.Add(to[k]);
                    normal2.Add(moved ? face / face.magnitude : t[k].normal);
                    if (uvs.Length > 0) uv2.Add(t[k].uv);
                    if (bones.Length > 0) bone2.Add(t[k].bone);
                }
            }
            // Only the points still used.
            var place = new Dictionary<int, int>();
            var order = new List<int>();
            foreach (int i in kept) if (place.TryAdd(i, order.Count)) order.Add(i);
            var made = new Mesh { name = source.name + "_Grip", indexFormat = IndexFormat.UInt16 };
            made.SetVertices(order.Select(i => at2[i]).ToList());
            made.SetNormals(order.Select(i => normal2[i]).ToList());
            if (uvs.Length > 0) made.SetUVs(0, order.Select(i => uv2[i]).ToList());
            if (bones.Length > 0)
            {
                made.boneWeights = order.Select(i => bone2[i]).ToArray();
                made.bindposes = source.bindposes;
            }
            made.SetTriangles(kept.Select(i => place[i]).ToList(), 0);
            if (source.tangents.Length > 0) made.RecalculateTangents();
            made.RecalculateBounds();
            return made;
        }

        // Which piece of the model each triangle belongs to: they hang together by their corners.
        private static int[] Pieces(Vector3[] vs, int[] tris, float units)
        {
            var ids = new Dictionary<Vector3Int, int>();
            var corner = vs.Select(v => Vector3Int.RoundToInt(v / units * 100000f)).Select(v => ids.TryGetValue(v, out int i) ? i : ids[v] = ids.Count).ToArray();
            var top = Enumerable.Range(0, ids.Count).ToArray();
            int Top(int i)
            {
                while (top[i] != i) i = top[i] = top[top[i]];
                return i;
            }
            for (int i = 0; i < tris.Length; i += 3)
            {
                top[Top(corner[tris[i + 1]])] = Top(corner[tris[i]]);
                top[Top(corner[tris[i + 2]])] = Top(corner[tris[i]]);
            }
            return Enumerable.Range(0, tris.Length / 3).Select(t => Top(corner[tris[t * 3]])).ToArray();
        }

        // A triangle cut at this height along the handle: the pieces below and above it.
        private static IEnumerable<Point[]> Split(Point[] t, float at, System.Func<Vector3, float> along)
        {
            var below = new List<Point>();
            var above = new List<Point>();
            for (int i = 0; i < 3; i++)
            {
                Point p = t[i], q = t[(i + 1) % 3];
                float a = along(p.at) - at, b = along(q.at) - at;
                if (a <= 0f) below.Add(p);
                if (a >= 0f) above.Add(p);
                if (a * b >= 0f) continue;
                float s = a / (a - b);
                var mid = new Point { at = Vector3.Lerp(p.at, q.at, s), normal = Vector3.Slerp(p.normal, q.normal, s), uv = Vector2.Lerp(p.uv, q.uv, s), bone = p.bone };
                below.Add(mid);
                above.Add(mid);
            }
            foreach (var side in new[] { below, above })
                for (int i = 2; i < side.Count; i++) yield return new[] { side[0], side[i - 1], side[i] };
        }
    }
}
