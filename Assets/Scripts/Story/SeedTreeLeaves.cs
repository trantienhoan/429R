using System.Collections.Generic;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The Pumpkin Tree's leaves follow the seed pieces that grew it (user 2026-12-07: "the more pieces of the seed to create
    /// the Tree, the more leaf the tree has"; the user picked rule C: 40% of the model's leaves for each piece over or under
    /// 5). On Pumpkin_Tree, next to SeedTreeHealth: when it grows right after the seed pieces went into the soil
    /// (StorySeedsFlight, within Fresh Seconds), the tree shows
    ///   the model's leaves x (1 + Per Piece x (pieces - Normal Pieces)), kept between Fewest and Most
    /// = 4 pieces 102 of the model's 170 leaves, 5 = 170 (the model as it is), 6 = 238, 9 = 442 (the most).
    /// Fewer: the model's own leaves go in a fixed, evenly spread order (each next leaf is the one farthest from those
    /// kept), so a thinner tree has no bare patches. More: copies of the model's own leaves (same mesh, texture, bone)
    /// grow from the same bud (the leaf's point nearest the bark), turned round the tree's up by Copy Turns, at Copy Size.
    /// The tree's skinned mesh is swapped for a copy made from the model (needs the FBX's Read/Write on); a tree grown
    /// anywhere else keeps the model's leaves. Nothing is animated by code: the tree's own grow clip grows them.
    /// Tools > 429 Game > Story > Pumpkin Tree: Leaves From Seed Pieces adds it.
    /// </summary>
    [DisallowMultipleComponent]
    public class SeedTreeLeaves : MonoBehaviour
    {
        [Tooltip("Pieces that show the model's own leaves (100%).")]
        [Min(1)]
        [SerializeField] private int normalPieces = 5;
        [Tooltip("Leaves added or taken away for each piece over or under Normal Pieces (0.4 = 40% of the model's leaves).")]
        [Min(0f)]
        [SerializeField] private float perPiece = 0.4f;
        [Tooltip("Never fewer leaves than this part of the model's (0.2 = 20%).")]
        [Range(0.05f, 1f)]
        [SerializeField] private float fewest = 0.2f;
        [Tooltip("Never more leaves than this many times the model's (2.6 = 9 pieces at 40% a piece).")]
        [Range(1f, 4f)]
        [SerializeField] private float most = 2.6f;
        [Tooltip("Extra leaves are copies of the model's leaves turned round their bud by these angles (degrees), in turn.")]
        [SerializeField] private float[] copyTurns = { 110f, 140f, 165f, 125f };
        [Tooltip("A copied leaf's size next to its own leaf.")]
        [Range(0.5f, 1.2f)]
        [SerializeField] private float copySize = 0.9f;
        [Tooltip("The flight counts only if it played this many seconds before the tree grew (the tree comes ~6 s after).")]
        [Min(1f)]
        [SerializeField] private float freshSeconds = 30f;

        /// <summary>For tests: the pieces counted (-1: none), the model's leaves and the leaves shown.</summary>
        public int Pieces { get; private set; } = -1;
        public int ModelLeaves { get; private set; } = -1;
        public int ShownLeaves { get; private set; } = -1;

        private int waitFrames = 1;
        private SkinnedMeshRenderer leafRenderer;
        private Mesh modelMesh, made;
        private Bounds modelBounds;

        /// <summary>The leaves for this many pieces when the model has Model Leaves.</summary>
        public int LeavesFor(int pieces, int modelLeaves)
        {
            float part = Mathf.Clamp(1f + perPiece * (pieces - normalPieces), fewest, most);
            return Mathf.Max(1, Mathf.RoundToInt(modelLeaves * part));
        }

        // One frame after it is made, with SeedTreeHealth.
        private void Update()
        {
            if (waitFrames-- > 0) return;
            enabled = false;
            int pieces = StorySeedsFlight.LastPieces;
            if (pieces < 0 || Time.time - StorySeedsFlight.LastPiecesAt > freshSeconds) return;
            ShowForPieces(pieces);
        }

        /// <summary>Shows the leaves for this many seed pieces (the model's own count again for Normal Pieces).</summary>
        public void ShowForPieces(int pieces)
        {
            if (leafRenderer == null && !FindLeaves()) return;
            var data = Leaves.Of(modelMesh, LeafSubmesh(leafRenderer));
            if (data == null) return;
            Pieces = pieces;
            ModelLeaves = data.Count;
            int count = LeavesFor(pieces, data.Count);
            var mesh = count == data.Count ? modelMesh : data.Build(count, Up(), copyTurns, copySize);
            if (mesh == null) return;
            if (made != null && made != mesh) Destroy(made);
            made = mesh == modelMesh ? null : mesh;
            leafRenderer.sharedMesh = mesh;
            // Copies stand round their own buds: a little room for them in the culling box.
            var box = modelBounds;
            if (count > data.Count) box.Expand(box.size * 0.1f);
            leafRenderer.localBounds = box;
            ShownLeaves = count;
            Debug.Log($"[Seed Tree Leaves] {pieces} seed pieces: the tree shows {count} leaves (its model has {data.Count}).");
        }

        // The tree's up, in its skinned mesh's own space (where the leaves were made).
        private Vector3 Up()
        {
            var up = leafRenderer.transform.InverseTransformDirection(transform.up);
            return up.sqrMagnitude > 1e-8f ? up.normalized : Vector3.up;
        }

        private bool FindLeaves()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh == null || LeafSubmesh(r) < 0) continue;
                leafRenderer = r;
                modelMesh = r.sharedMesh;
                modelBounds = r.localBounds;
                return true;
            }
            Debug.LogWarning("[Seed Tree Leaves] " + name + " has no skinned mesh with a leaves material: leaves left as they are.");
            return false;
        }

        // The submesh drawn with the leaves material (its name has "Lea"), else the second one.
        public static int LeafSubmesh(SkinnedMeshRenderer r)
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length && i < r.sharedMesh.subMeshCount; i++)
                if (mats[i] != null && mats[i].name.IndexOf("Lea", System.StringComparison.OrdinalIgnoreCase) >= 0) return i;
            return r.sharedMesh.subMeshCount >= 2 ? 1 : -1;
        }

        private void OnDestroy()
        {
            if (made != null) Destroy(made);
        }

        [ContextMenu("Test: 4 Pieces")] private void Test4() => ShowForPieces(4);
        [ContextMenu("Test: 5 Pieces")] private void Test5() => ShowForPieces(5);
        [ContextMenu("Test: 6 Pieces")] private void Test6() => ShowForPieces(6);
        [ContextMenu("Test: 9 Pieces")] private void Test9() => ShowForPieces(9);

        /// <summary>
        /// The model's leaves, read once per mesh: each leaf = triangles of the leaf submesh joined by shared corners
        /// (welded by position), its middle, its bud (its corner nearest the bark) and the order they go in.
        /// </summary>
        public sealed class Leaves
        {
            private static readonly Dictionary<Mesh, Leaves> Cache = new Dictionary<Mesh, Leaves>();

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
            private static void ResetStatics() => Cache.Clear();

            public int Count => order.Length;
            public int SubmeshIndex { get; private set; }

            private Mesh mesh;
            private int vertexCount;
            private int[] subTris;          // the leaf submesh's indices
            private List<int>[] leafTris;    // per leaf: start of each of its triangles in subTris
            private int[][] leafVerts;       // per leaf: its vertices
            private Vector3[] buds;          // per leaf: where it grows from
            private int[] order;             // leaves in the order they are kept

            /// <summary>Null when the mesh can't be read (Read/Write off) or has no leaves. Fresh: read it again.</summary>
            public static Leaves Of(Mesh mesh, int submesh, bool fresh = false)
            {
                if (mesh == null || submesh < 0 || submesh >= mesh.subMeshCount) return null;
                if (!fresh && Cache.TryGetValue(mesh, out var done) && done.SubmeshIndex == submesh && done.vertexCount == mesh.vertexCount) return done;
                if (!mesh.isReadable)
                {
                    Debug.LogWarning("[Seed Tree Leaves] " + mesh.name + " can't be read: run Tools > 429 Game > Story > Pumpkin Tree: Leaves From Seed Pieces (it turns its Read/Write on).");
                    return null;
                }
                var made = new Leaves();
                if (!made.Read(mesh, submesh)) return null;
                Cache[mesh] = made;
                return made;
            }

            private bool Read(Mesh m, int submesh)
            {
                mesh = m;
                vertexCount = m.vertexCount;
                SubmeshIndex = submesh;
                var verts = m.vertices;
                subTris = m.GetTriangles(submesh);
                if (subTris.Length < 3) return false;

                // Weld corners by position (seams split them), then join triangles that share a corner.
                float weld = Mathf.Max(m.bounds.size.magnitude * 1e-5f, 1e-7f);
                var spot = new Dictionary<Vector3Int, int>();
                var welded = new int[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    var key = new Vector3Int(Mathf.RoundToInt(verts[i].x / weld), Mathf.RoundToInt(verts[i].y / weld), Mathf.RoundToInt(verts[i].z / weld));
                    if (!spot.TryGetValue(key, out int id)) spot[key] = id = spot.Count;
                    welded[i] = id;
                }
                var parent = new int[spot.Count];
                for (int i = 0; i < parent.Length; i++) parent[i] = i;
                int Root(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
                for (int t = 0; t < subTris.Length; t += 3)
                {
                    int a = Root(welded[subTris[t]]), b = Root(welded[subTris[t + 1]]), c = Root(welded[subTris[t + 2]]);
                    parent[b] = a;
                    parent[Root(c)] = Root(a);
                }
                var leafOf = new Dictionary<int, int>();
                var tris = new List<List<int>>();
                for (int t = 0; t < subTris.Length; t += 3)
                {
                    int r = Root(welded[subTris[t]]);
                    if (!leafOf.TryGetValue(r, out int leaf)) { leafOf[r] = leaf = tris.Count; tris.Add(new List<int>()); }
                    tris[leaf].Add(t);
                }
                int n = tris.Count;
                leafTris = tris.ToArray();
                leafVerts = new int[n][];
                // Each corner position once (seams split corners into several vertices).
                var weldPos = new Vector3[spot.Count];
                for (int i = 0; i < verts.Length; i++) weldPos[welded[i]] = verts[i];
                var leafSpots = new int[n][];
                var middles = new Vector3[n];
                float size = 0f;
                for (int l = 0; l < n; l++)
                {
                    var set = new HashSet<int>();
                    foreach (int t in leafTris[l]) { set.Add(subTris[t]); set.Add(subTris[t + 1]); set.Add(subTris[t + 2]); }
                    leafVerts[l] = new int[set.Count];
                    set.CopyTo(leafVerts[l]);
                    var spots = new HashSet<int>();
                    foreach (int v in leafVerts[l]) spots.Add(welded[v]);
                    leafSpots[l] = new int[spots.Count];
                    spots.CopyTo(leafSpots[l]);
                    Vector3 sum = Vector3.zero;
                    foreach (int w in leafSpots[l]) sum += weldPos[w];
                    middles[l] = sum / leafSpots[l].Length;
                    foreach (int w in leafSpots[l]) size = Mathf.Max(size, (weldPos[w] - middles[l]).magnitude);
                }

                // Buds: each leaf's corner nearest a corner of the other submeshes (the bark), found on a grid of the bark's
                // corners; none within about a leaf's size: the leaf's middle.
                var onLeaf = new bool[spot.Count];
                foreach (int i in subTris) onLeaf[welded[i]] = true;
                var onBark = new bool[spot.Count];
                float cell = Mathf.Max(size * 0.5f, weld * 10f);
                var grid = new Dictionary<Vector3Int, List<int>>();
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    if (s == submesh) continue;
                    foreach (int i in m.GetTriangles(s))
                    {
                        int w = welded[i];
                        if (onLeaf[w] || onBark[w]) continue;
                        onBark[w] = true;
                        var key = Cell(weldPos[w], cell);
                        if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<int>();
                        list.Add(w);
                    }
                }
                buds = new Vector3[n];
                for (int l = 0; l < n; l++)
                {
                    float best = float.MaxValue;
                    buds[l] = middles[l];
                    foreach (int w in leafSpots[l])
                    {
                        var p = weldPos[w];
                        var c = Cell(p, cell);
                        for (int x = -1; x <= 1; x++)
                        for (int y = -1; y <= 1; y++)
                        for (int z = -1; z <= 1; z++)
                        {
                            if (!grid.TryGetValue(new Vector3Int(c.x + x, c.y + y, c.z + z), out var list)) continue;
                            foreach (int b in list)
                            {
                                float d = (weldPos[b] - p).sqrMagnitude;
                                if (d < best) { best = d; buds[l] = p; }
                            }
                        }
                    }
                }

                // Order: start at the leaf nearest the crown's middle, then always the leaf farthest from those taken.
                Vector3 crown = Vector3.zero;
                foreach (var p in middles) crown += p;
                crown /= n;
                order = new int[n];
                var taken = new bool[n];
                var gap = new float[n];
                int first = 0;
                for (int l = 1; l < n; l++) if ((middles[l] - crown).sqrMagnitude < (middles[first] - crown).sqrMagnitude) first = l;
                for (int l = 0; l < n; l++) gap[l] = float.MaxValue;
                int next = first;
                for (int k = 0; k < n; k++)
                {
                    order[k] = next;
                    taken[next] = true;
                    int far = -1;
                    for (int l = 0; l < n; l++)
                    {
                        if (taken[l]) continue;
                        float d = (middles[l] - middles[next]).sqrMagnitude;
                        if (d < gap[l]) gap[l] = d;
                        if (far < 0 || gap[l] > gap[far]) far = l;
                    }
                    next = far;
                }
                return true;
            }

            private static Vector3Int Cell(Vector3 p, float cell) =>
                new Vector3Int(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell), Mathf.FloorToInt(p.z / cell));

            /// <summary>
            /// A new mesh with Count leaves: the first in Order of the model's own, or all of them and copies after.
            /// </summary>
            public Mesh Build(int count, Vector3 up, float[] turns, float copySize)
            {
                int n = Count;
                int extra = Mathf.Max(0, count - n);
                if (extra > 0 && mesh.blendShapeCount > 0) extra = 0;
                var leafIndex = new List<int>(subTris.Length + extra * 12);
                for (int k = 0; k < Mathf.Min(count, n); k++)
                    foreach (int t in leafTris[order[k]]) { leafIndex.Add(subTris[t]); leafIndex.Add(subTris[t + 1]); leafIndex.Add(subTris[t + 2]); }

                var copy = new Mesh { name = mesh.name + " (" + count + " leaves)", indexFormat = mesh.indexFormat };
                var verts = new List<Vector3>(mesh.vertices);
                var normals = new List<Vector3>(mesh.normals);
                var tangents = new List<Vector4>(mesh.tangents);
                var colors = new List<Color>(mesh.colors);
                var weights = new List<BoneWeight>(mesh.boneWeights);
                var uvs = new List<Vector2>[4];
                for (int ch = 0; ch < 4; ch++)
                {
                    if (!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0 + ch)) continue;
                    uvs[ch] = new List<Vector2>();
                    mesh.GetUVs(ch, uvs[ch]);
                }
                int[] newIndex = new int[mesh.vertexCount];
                for (int k = 0; k < extra; k++)
                {
                    int leaf = order[k % n], round = k / n;
                    float angle = turns != null && turns.Length > 0 ? turns[(k * 7 + round * 3) % turns.Length] : 120f;
                    if (k % 2 == 1) angle = -angle;
                    var turn = Quaternion.AngleAxis(angle, up);
                    var bud = buds[leaf];
                    foreach (int v in leafVerts[leaf])
                    {
                        newIndex[v] = verts.Count;
                        verts.Add(bud + turn * ((verts[v] - bud) * copySize));
                        if (normals.Count > 0) normals.Add(turn * normals[v]);
                        if (tangents.Count > 0) { var t = tangents[v]; var d = turn * new Vector3(t.x, t.y, t.z); tangents.Add(new Vector4(d.x, d.y, d.z, t.w)); }
                        if (colors.Count > 0) colors.Add(colors[v]);
                        if (weights.Count > 0) weights.Add(weights[v]);
                        for (int ch = 0; ch < 4; ch++) if (uvs[ch] != null) uvs[ch].Add(uvs[ch][v]);
                    }
                    foreach (int t in leafTris[leaf]) { leafIndex.Add(newIndex[subTris[t]]); leafIndex.Add(newIndex[subTris[t + 1]]); leafIndex.Add(newIndex[subTris[t + 2]]); }
                }
                if (verts.Count > 65535) copy.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                copy.SetVertices(verts);
                if (normals.Count > 0) copy.SetNormals(normals);
                if (tangents.Count > 0) copy.SetTangents(tangents);
                if (colors.Count > 0) copy.SetColors(colors);
                for (int ch = 0; ch < 4; ch++) if (uvs[ch] != null) copy.SetUVs(ch, uvs[ch]);
                if (weights.Count > 0) copy.boneWeights = weights.ToArray();
                copy.bindposes = mesh.bindposes;
                copy.subMeshCount = mesh.subMeshCount;
                for (int s = 0; s < mesh.subMeshCount; s++)
                    if (s == SubmeshIndex) copy.SetTriangles(leafIndex, s, false);
                    else copy.SetTriangles(mesh.GetTriangles(s), s, false);
                if (extra == 0 && mesh.blendShapeCount > 0) CopyBlendShapes(mesh, copy);
                copy.RecalculateBounds();
                return copy;
            }

            private static void CopyBlendShapes(Mesh from, Mesh to)
            {
                var dv = new Vector3[from.vertexCount]; var dn = new Vector3[from.vertexCount]; var dt = new Vector3[from.vertexCount];
                for (int s = 0; s < from.blendShapeCount; s++)
                    for (int f = 0; f < from.GetBlendShapeFrameCount(s); f++)
                    {
                        from.GetBlendShapeFrameVertices(s, f, dv, dn, dt);
                        to.AddBlendShapeFrame(from.GetBlendShapeName(s), from.GetBlendShapeFrameWeight(s, f), dv, dn, dt);
                    }
            }
        }
    }
}
