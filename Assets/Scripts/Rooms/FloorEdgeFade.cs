using System.Collections.Generic;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// A kit room's soft floor edge (user 2026-12-09: "the floor is too sharp, ... for all rooms except rooftop", then
    /// picked "B: edge fade"). The floor's outer Width darkens into the void and a short black skirt hangs over the slab's
    /// side, so the floor no longer ends in a hard, lit line against the dark.
    /// - It shows while the room's walls are down (the fights, and before the walls come) and fades away as they rise
    ///   (Room Kit's Walls Up): with the walls up the floor's edge is under them, so a standing room looks as before.
    /// - It follows the floor tiles showing now: the secret room's floor while it's open, the playroom's arms after they
    ///   come. A tile counts while it shows at more than half its size (they grow in and shrink away).
    /// - Only a look: no collider, nothing to stand on, bump or teleport to; the NavMesh never sees it.
    /// The black itself is off (Dark Edge; user 2026-12-23: "remove ... the black outline of the floor"), but this stays on
    /// the rooms: the sea of clouds (Cloud Sea 429) is its child and lays its bank along the outline found here.
    /// Built by Tools > 429 Game > Rooms > Floor Edge Fade (on Bedroom_Kit_Base and Livingroom_Kit_Base).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class FloorEdgeFade : MonoBehaviour
    {
        [Tooltip("The room: the fade hides while its walls stand. Empty: the kit room above this object, else always shown.")]
        [SerializeField] private RoomKit kit;
        [Tooltip("The floor tiles (the Floor Edge Fade menu fills these).")]
        [SerializeField] private Renderer[] floors = System.Array.Empty<Renderer>();
        [Tooltip("Each tile's top at rest, in this object's space: x min, z min, x max, z max (the menu fills these).")]
        [SerializeField] private Vector4[] tops = System.Array.Empty<Vector4>();
        [Tooltip("Each tile's size at rest against this object's (the menu fills these).")]
        [SerializeField] private float[] sizes = System.Array.Empty<float>();
        [Tooltip("The floor's top and the slab's underside, in this object's space (the menu fills these).")]
        [SerializeField] private float top;
        [SerializeField] private float bottom = -0.12f;

        [Header("Look (in the room's own size: the playroom is scaled 1.5, so 0.5 is 0.75 m there)")]
        [Tooltip("The black band and skirt. Off: only the outline is worked out, for the sea of clouds.")]
        [SerializeField] private bool darkEdge;
        [Tooltip("How far in from the edge the floor darkens.")]
        [Min(0.05f)]
        [SerializeField] private float width = 0.5f;
        [Tooltip("How far under the floor's top the black skirt reaches: solid down past the slab, then fading out.")]
        [Min(0f)]
        [SerializeField] private float skirtDepth = 0.45f;
        [Tooltip("Lifted this far over the floor, so it never flickers into it.")]
        [Min(0f)]
        [SerializeField] private float lift = 0.004f;
        [Tooltip("Out past the edge this far, so the skirt covers the slab's side.")]
        [Min(0f)]
        [SerializeField] private float outPast = 0.004f;

        // Tile sides closer than this (this object's space) are the same line: small gaps and overlaps between tiles.
        private const float Snap = 0.03f;
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        private MeshRenderer view;
        private Mesh mesh;
        private MaterialPropertyBlock block;
        private bool built;
        private ulong builtMask;
        private float shownFade = -1f;

        // Build scratch, kept between builds.
        private readonly List<float> xs = new();
        private readonly List<float> zs = new();
        private readonly List<int> from = new();
        private readonly List<int> to = new();
        private readonly List<Vector2> loop = new();
        private readonly List<Vector2> corners = new();
        private readonly List<Vector2> miters = new();
        private readonly List<Vector3> verts = new();
        private readonly List<Vector2> uvs = new();
        private readonly List<int> tris = new();

        /// <summary>The look's mesh now (null before the first build).</summary>
        public Mesh Mesh => mesh;

        /// <summary>The outline of the floor showing now, one per closed loop: its corners (x, z in this object's space)
        /// and, per corner, the way in over the floor (1 = one unit in from both sides). Cloud Sea lays its bank along it.</summary>
        public IReadOnlyList<(Vector2[] corners, Vector2[] inward)> Rims => rims;
        private readonly List<(Vector2[] corners, Vector2[] inward)> rims = new();

        /// <summary>Goes up each time the outline is built again.</summary>
        public int Version { get; private set; }

        /// <summary>The floor's top, in this object's space.</summary>
        public float Top => top;

        /// <summary>How much of the look shows: 1 = the walls are down, 0 = they stand.</summary>
        public float Shown => Mathf.Clamp01(shownFade);

        private void Awake()
        {
            view = GetComponent<MeshRenderer>();
            if (kit == null) kit = GetComponentInParent<RoomKit>();
            block = new MaterialPropertyBlock();
            MakeMesh();
            view.enabled = false;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        // After the Room Kit's and the secret room's moves for this frame (their coroutines run after Update).
        private void LateUpdate()
        {
            float fade = kit != null ? 1f - kit.WallsUp : 1f;
            if (fade <= 0.001f)
            {
                if (view.enabled) view.enabled = false;
                return;
            }
            ulong mask = Showing();
            if (!built || mask != builtMask) Build(mask);
            bool any = mask != 0;
            if (view.enabled != any) view.enabled = any;
            if (!Mathf.Approximately(fade, shownFade))
            {
                shownFade = fade;
                view.GetPropertyBlock(block);
                block.SetFloat(FadeId, fade);
                view.SetPropertyBlock(block);
            }
        }

        /// <summary>Builds the band and skirt round the tiles showing now (also for pictures from the Editor).</summary>
        public void BuildNow()
        {
            MakeMesh();
            Build(Showing());
        }

        private void MakeMesh()
        {
            if (mesh != null) return;
            mesh = new Mesh { name = "Floor Edge Fade" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        // Which tiles show now (bit i = floors[i]).
        private ulong Showing()
        {
            ulong mask = 0;
            float own = Size(transform);
            int n = Mathf.Min(Mathf.Min(floors.Length, tops.Length), 64);
            for (int i = 0; i < n; i++)
            {
                var r = floors[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (i < sizes.Length && own > 1e-6f && Size(r.transform) / own < 0.5f * sizes[i]) continue;
                mask |= 1UL << i;
            }
            return mask;
        }

        private static float Size(Transform t)
        {
            var s = t.lossyScale;
            return Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.z));
        }

        private void Build(ulong mask)
        {
            built = true;
            builtMask = mask;
            Version++;
            rims.Clear();
            verts.Clear();
            uvs.Clear();
            tris.Clear();
            // The grid: every showing tile's sides as lines (near ones made one), and which squares are floor.
            xs.Clear();
            zs.Clear();
            for (int i = 0; i < tops.Length && i < 64; i++)
            {
                if ((mask & (1UL << i)) == 0) continue;
                xs.Add(tops[i].x);
                xs.Add(tops[i].z);
                zs.Add(tops[i].y);
                zs.Add(tops[i].w);
            }
            Lines(xs);
            Lines(zs);
            int nx = xs.Count - 1, nz = zs.Count - 1;
            if (nx > 0 && nz > 0)
            {
                var floor = new bool[nx * nz];
                for (int j = 0; j < nz; j++)
                    for (int i = 0; i < nx; i++)
                        floor[i + j * nx] = Covered(mask, (xs[i] + xs[i + 1]) * 0.5f, (zs[j] + zs[j + 1]) * 0.5f);
                Outline(floor, nx, nz);
            }
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        private static void Lines(List<float> v)
        {
            v.Sort();
            int keep = 0;
            for (int i = 0; i < v.Count; i++)
                if (keep == 0 || v[i] - v[keep - 1] > Snap) v[keep++] = v[i];
            v.RemoveRange(keep, v.Count - keep);
        }

        private bool Covered(ulong mask, float x, float z)
        {
            for (int i = 0; i < tops.Length && i < 64; i++)
            {
                if ((mask & (1UL << i)) == 0) continue;
                var r = tops[i];
                if (x >= r.x && x <= r.z && z >= r.y && z <= r.w) return true;
            }
            return false;
        }

        // The floor's outline: every side between a floor square and no floor, going round with the floor on its left
        // (seen from above), joined into closed loops; then a band and a skirt along each loop.
        private void Outline(bool[] floor, int nx, int nz)
        {
            bool F(int i, int j) => i >= 0 && j >= 0 && i < nx && j < nz && floor[i + j * nx];
            int vw = nx + 1;
            from.Clear();
            to.Clear();
            for (int j = 0; j < nz; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    if (!F(i, j)) continue;
                    if (!F(i, j - 1)) Side(i + j * vw, i + 1 + j * vw);                     // south, going +x
                    if (!F(i + 1, j)) Side(i + 1 + j * vw, i + 1 + (j + 1) * vw);           // east, going +z
                    if (!F(i, j + 1)) Side(i + 1 + (j + 1) * vw, i + (j + 1) * vw);         // north, going -x
                    if (!F(i - 1, j)) Side(i + (j + 1) * vw, i + j * vw);                   // west, going -z
                }
            }
            // The sides leaving each grid point: two only where two floor squares touch at a corner.
            int points = vw * (nz + 1);
            var outA = new int[points];
            var outB = new int[points];
            for (int v = 0; v < points; v++) outA[v] = outB[v] = -1;
            for (int e = 0; e < from.Count; e++)
            {
                if (outA[from[e]] < 0) outA[from[e]] = e;
                else outB[from[e]] = e;
            }
            var used = new bool[from.Count];
            for (int e0 = 0; e0 < from.Count; e0++)
            {
                if (used[e0]) continue;
                loop.Clear();
                int e = e0;
                while (e >= 0 && !used[e])
                {
                    used[e] = true;
                    loop.Add(new Vector2(xs[from[e] % vw], zs[from[e] / vw]));
                    e = Next(e, outA[to[e]], outB[to[e]], used, vw);
                }
                Strips();
            }
        }

        private void Side(int a, int b)
        {
            from.Add(a);
            to.Add(b);
        }

        // The side to go on along: where two ways meet at a point, keep turning left so each floor's outline closes on
        // its own.
        private int Next(int e, int a, int b, bool[] used, int vw)
        {
            if (a >= 0 && used[a]) a = -1;
            if (b >= 0 && used[b]) b = -1;
            if (a < 0 || b < 0) return a >= 0 ? a : b;
            int dx = to[e] % vw - from[e] % vw, dz = to[e] / vw - from[e] / vw;
            int ax = to[a] % vw - from[a] % vw, az = to[a] / vw - from[a] / vw;
            return dx * az - dz * ax > 0 ? a : b;
        }

        // One loop: straight runs made one side, then per side the band on the floor (dark at the rim, clear Width in)
        // and the skirt (solid from the rim down past the slab, then fading out). Corners are mitred, so the bands and
        // skirts of two sides meet without a gap or a double-dark square.
        private void Strips()
        {
            corners.Clear();
            int n = loop.Count;
            for (int k = 0; k < n; k++)
            {
                Vector2 d1 = loop[k] - loop[(k + n - 1) % n], d2 = loop[(k + 1) % n] - loop[k];
                if (Mathf.Abs(d1.x * d2.y - d1.y * d2.x) < 1e-6f && Vector2.Dot(d1, d2) > 0f) continue;
                corners.Add(loop[k]);
            }
            int m = corners.Count;
            if (m < 3) return;
            miters.Clear();
            for (int k = 0; k < m; k++)
            {
                Vector2 a = Inward(corners[(k + m - 1) % m], corners[k]), b = Inward(corners[k], corners[(k + 1) % m]);
                float d = 1f + Vector2.Dot(a, b);
                miters.Add(d > 0.1f ? (a + b) / d : b);
            }
            rims.Add((corners.ToArray(), miters.ToArray()));
            if (!darkEdge) return;
            float y0 = top + lift;
            float y1 = Mathf.Min(bottom, top) - 0.02f;
            float y2 = Mathf.Min(top - skirtDepth, y1 - 0.05f);
            for (int k = 0; k < m; k++)
            {
                int k1 = (k + 1) % m;
                Vector2 rimA = corners[k] - miters[k] * outPast, rimB = corners[k1] - miters[k1] * outPast;
                Vector2 inA = corners[k] + miters[k] * width, inB = corners[k1] + miters[k1] * width;
                Quad(At(rimA, y0), At(rimB, y0), At(inB, y0), At(inA, y0), 1f, 0f);
                Quad(At(rimA, y0), At(rimB, y0), At(rimB, y1), At(rimA, y1), 1f, 1f);
                Quad(At(rimA, y1), At(rimB, y1), At(rimB, y2), At(rimA, y2), 1f, 0f);
            }
        }

        // A side's normal toward the floor (the floor is on its left going a to b).
        private static Vector2 Inward(Vector2 a, Vector2 b)
        {
            Vector2 d = (b - a).normalized;
            return new Vector2(-d.y, d.x);
        }

        private static Vector3 At(Vector2 p, float y) => new(p.x, y, p.y);

        // A quad a-b-c-d: a and b get darkness First, c and d Last.
        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float first, float last)
        {
            int i = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            uvs.Add(new Vector2(first, 0f));
            uvs.Add(new Vector2(first, 0f));
            uvs.Add(new Vector2(last, 0f));
            uvs.Add(new Vector2(last, 0f));
            tris.Add(i);
            tris.Add(i + 1);
            tris.Add(i + 2);
            tris.Add(i);
            tris.Add(i + 2);
            tris.Add(i + 3);
        }
    }
}
