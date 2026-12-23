using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Runner;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 21 Back Road Roadside (user, 2026-12-09: "add the bulbs, candy canes
    /// and trees too", the back road mock-up ideas 6 and 7). Re-runnable, on either theme (the Halloween value is known:
    /// empty):
    /// - bakes Back_Road_Xmas_Side.asset (Assets/Themes/Christmas): Variants roadside pieces, each one 12 m road piece's
    ///   roadside, both sides, in ONE mesh with a submesh per material: a snow field (the rooms' snow floor, its UVs
    ///   carry on from the road's), coloured bulbs along both edges (the lamp glow material, colours in the mesh), candy
    ///   canes (Xmas_Candy_Cane, taking turns left and right between the lamp posts), pines (Ball Valley's Pine_Tall /
    ///   Pine_Short), one small Christmas tree and one gift pile (Xmas_Small_Tree, Xmas_Gifts). The user's models and
    ///   materials as they are, only placed and joined. The numbers are on the asset: change them, run it again.
    /// - one theme row: Back Road Look's Roadside = that asset on Christmas, empty on Halloween.
    /// Re-run it after a change to one of those models (it copies their meshes in).
    /// </summary>
    public static class ThemeBackRoadSideMenu
    {
        private const string Tag = "[Back Road Roadside]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/21 Back Road Roadside";
        public const string Note = "Back Road Roadside";
        private const string Property = "roadside";
        public const string SidePath = ChristmasThemeSetup.Folder + "/Back_Road_Xmas_Side.asset";
        private const string Decor = ChristmasThemeSetup.Folder + "/Decor/";
        private const string CanePath = Decor + "Xmas_Candy_Cane.prefab";
        private const string SmallTreePath = Decor + "Xmas_Small_Tree.prefab";
        private const string GiftsPath = Decor + "Xmas_Gifts.prefab";
        private static readonly string[] PinePaths =
        {
            "Assets/BallValley/Resources/BALLS/Map/Pine_Tall.fbx", "Assets/BallValley/Resources/BALLS/Map/Pine_Short.fbx",
        };
        private const string GlowPath = "Assets/Data/Effects/Back Road Lamp Glow.mat";
        private const string RunnerPrefab = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";

        [MenuItem(MenuPath, false, 60)]
        private static void Menu() => Build();

        /// <summary>Bakes the roadside and adds (or updates) the row. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder($"{Tag}\n");

            // The look asset and its glow material (Runner > Set Up Back Road Look makes them).
            var look = BackRoadLookMenu.Settings(false, out _);
            if (look == null || AssetDatabase.LoadAssetAtPath<Material>(GlowPath) == null)
            {
                report.AppendLine("  " + BackRoadLookMenu.Build());
                look = BackRoadLookMenu.Settings(false, out _);
            }
            if (look == null) return Log("couldn't make " + BackRoadLookMenu.SettingsPath);

            var side = AssetDatabase.LoadAssetAtPath<BackRoadSide>(SidePath);
            bool made = side == null;
            if (made)
            {
                side = ScriptableObject.CreateInstance<BackRoadSide>();
                AssetDatabase.CreateAsset(side, SidePath);
            }
            if (side.caneModel == null) side.caneModel = AssetDatabase.LoadAssetAtPath<GameObject>(CanePath);
            if (side.smallTreeModel == null) side.smallTreeModel = AssetDatabase.LoadAssetAtPath<GameObject>(SmallTreePath);
            if (side.giftModel == null) side.giftModel = AssetDatabase.LoadAssetAtPath<GameObject>(GiftsPath);
            if (side.pineModels == null || side.pineModels.Length == 0 || side.pineModels.All(p => p == null))
                side.pineModels = PinePaths.Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(p => p != null).ToArray();
            if (side.fieldMaterial == null) side.fieldMaterial = AssetDatabase.LoadAssetAtPath<Material>(ChristmasThemeSetup.RoomSnowFloorMatPath);
            if (side.bulbMaterial == null) side.bulbMaterial = AssetDatabase.LoadAssetAtPath<Material>(GlowPath);

            // The road's size and the lamps' spots, from the runner (so nothing stands in a lamp post).
            float width = 4.8f, length = 12f;
            var runnerRoot = AssetDatabase.LoadAssetAtPath<GameObject>(RunnerPrefab);
            var runner = runnerRoot != null ? runnerRoot.GetComponentInChildren<BackRoadRunner>(true) : null;
            if (runner != null)
            {
                var so = new SerializedObject(runner);
                width = so.FindProperty("roadWidth").floatValue;
                length = so.FindProperty("tileLength").floatValue;
            }
            report.AppendLine($"  road {width} m wide, pieces {length} m (from {(runner != null ? RunnerPrefab : "defaults")}).");

            // Old baked meshes out, new ones in.
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(SidePath))
            {
                if (o is not Mesh) continue;
                AssetDatabase.RemoveObjectFromAsset(o);
                Object.DestroyImmediate(o, true);
            }
            var pieces = new List<BackRoadSide.Piece>();
            for (int v = 0; v < Mathf.Max(1, side.variants); v++)
            {
                var piece = Bake(side, width, length, look, side.seed + v * 101, v + 1, report);
                AssetDatabase.AddObjectToAsset(piece.mesh, side);
                pieces.Add(piece);
            }
            side.pieces = pieces.ToArray();
            EditorUtility.SetDirty(side);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(SidePath);

            // The theme row (Back Road Look's Roadside: empty on Halloween).
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            bool had = pack.swaps.Any(r => r.asset == look && r.property == Property);
            if (!had)
            {
                var so = new SerializedObject(look);
                var p = so.FindProperty(Property);
                if (p == null) return Log($"Back Road Look has no '{Property}'.");
                if (p.objectReferenceValue != null)
                {
                    p.objectReferenceValue = null;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            ThemeMenu.SetOnAsset(pack, look, Property, ThemeValueKind.Object, side, note: Note + ": the road's roadside");
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            var now = new SerializedObject(look).FindProperty(Property).objectReferenceValue;
            report.AppendLine($"  {(made ? "made" : "updated")} {SidePath}; row {(had ? "updated" : "added")} (Back Road Look Roadside: " +
                              $"Halloween empty, Christmas this). Theme now {ThemeMenu.Current}: Roadside = {(now != null ? now.name : "empty")}. " +
                              $"The Christmas pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        // ---------- one roadside piece ----------

        internal static BackRoadSide.Piece Bake(BackRoadSide side, float width, float length, BackRoadLook look, int seed, int number, StringBuilder report)
        {
            var rnd = new System.Random(seed);
            float R() => (float)rnd.NextDouble();
            float half = width * 0.5f;
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var order = new List<Material>();
            var temps = new List<Mesh>();
            var counts = new Dictionary<string, int>();
            void Add(Material m, CombineInstance c)
            {
                if (m == null) return;
                // Models embed their own copy of a shared material (Pine_Tall and Pine_Short each carry BALLS_Palette):
                // the same look is one submesh, one draw call.
                var same = order.FirstOrDefault(o => o.name == m.name && o.shader == m.shader && o.mainTexture == m.mainTexture && o.color == m.color);
                if (same != null) m = same;
                if (!groups.TryGetValue(m, out var list))
                {
                    groups[m] = list = new List<CombineInstance>();
                    order.Add(m);
                }
                list.Add(c);
            }
            void Count(string what) => counts[what] = (counts.TryGetValue(what, out int n) ? n : 0) + 1;

            // 1. The snow field, each side (its UVs carry on from the road floor's: 2 m a repeat).
            if (side.fieldMaterial != null && side.fieldWidth > 0f)
            {
                var field = FieldMesh(half, side.fieldWidth, length);
                temps.Add(field);
                Add(side.fieldMaterial, new CombineInstance { mesh = field, transform = Matrix4x4.identity });
            }
            // 2. The coloured bulbs along both edges.
            if (side.bulbMaterial != null && side.bulbSpacing > 0.05f && side.bulbColours != null && side.bulbColours.Length > 0)
            {
                var bulbs = BulbsMesh(side, half, length);
                temps.Add(bulbs);
                Add(side.bulbMaterial, new CombineInstance { mesh = bulbs, transform = Matrix4x4.identity });
            }
            // 3. Candy canes: taking turns left and right, between the lamp posts (the posts stand at the middle of each
            //    stretch: the canes go at its ends).
            float postX = half + (look != null ? look.PostOut : 0.45f);
            for (int k = 0; k < side.canes; k++)
            {
                float s = k % 2 == 0 ? -1f : 1f;
                float z = k * length / side.canes;
                if (Place(side.caneModel, new Vector3(s * postX, 0f, z), s > 0f ? 180f : 0f, side.caneHeight, Add, out _)) Count("cane");
            }
            // 4. Pines: near the road (staggered, left and right) and further out.
            var pines = side.pineModels != null ? side.pineModels.Where(p => p != null).ToArray() : new GameObject[0];
            if (pines.Length > 0)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    for (int k = 0; k < side.nearPines; k++)
                    {
                        float z = (k + 0.5f + (s > 0f ? 0.5f : 0f)) * length / side.nearPines % length + (R() - 0.5f) * 2.4f;
                        var model = pines[rnd.Next(0, pines.Length)];
                        float h = Mathf.Lerp(side.nearPineHeight.x, side.nearPineHeight.y, R());
                        float r = Footprint(model, h);
                        float x = s * (half + 1.7f + r + R() * 2.5f);
                        if (Place(model, new Vector3(x, 0f, z), R() * 360f, h, Add, out _)) Count("pine near");
                    }
                    for (int k = 0; k < side.farPines; k++)
                    {
                        var model = pines[rnd.Next(0, pines.Length)];
                        float h = Mathf.Lerp(side.farPineHeight.x, side.farPineHeight.y, R());
                        float x = s * (half + 7f + R() * 6f);
                        if (Place(model, new Vector3(x, 0f, R() * length), R() * 360f, h, Add, out _)) Count("pine far");
                    }
                }
            }
            // 5. A small Christmas tree on one side, the gifts on the other (just past the lamp posts).
            float treeSide = R() < 0.5f ? -1f : 1f;
            for (int k = 0; k < side.smallTrees; k++)
            {
                float s = k % 2 == 0 ? treeSide : -treeSide;
                float r = Footprint(side.smallTreeModel, side.smallTreeHeight);
                if (Place(side.smallTreeModel, new Vector3(s * (postX + 0.45f + r), 0f, 1.5f + R() * (length - 3f)), R() * 360f, side.smallTreeHeight, Add, out _)) Count("small tree");
            }
            for (int k = 0; k < side.giftPiles; k++)
            {
                float s = k % 2 == 0 ? -treeSide : treeSide;
                float r = Footprint(side.giftModel, side.giftHeight);
                if (Place(side.giftModel, new Vector3(s * (postX + 0.35f + r), 0f, 1.5f + R() * (length - 3f)), R() * 360f, side.giftHeight, Add, out _)) Count("gifts");
            }

            // Join: one submesh a material.
            var parts = new List<Mesh>();
            int verts = 0;
            foreach (var m in order)
            {
                var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                part.CombineMeshes(groups[m].ToArray(), true, true);
                parts.Add(part);
                verts += part.vertexCount;
            }
            var mesh = new Mesh { name = $"Back Road Side {number}", indexFormat = verts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.CombineMeshes(parts.Select(p => new CombineInstance { mesh = p, transform = Matrix4x4.identity }).ToArray(), false, false);
            mesh.RecalculateBounds();
            foreach (var p in parts) Object.DestroyImmediate(p);
            foreach (var t in temps) Object.DestroyImmediate(t);
            int tris = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) tris += (int)mesh.GetIndexCount(i) / 3;
            report.AppendLine($"  piece {number}: {tris} triangles, {mesh.vertexCount} vertices, {mesh.subMeshCount} materials (" +
                              string.Join(", ", order.Select(o => o.name)) + "); " + string.Join(", ", counts.Select(c => $"{c.Value} {c.Key}")));
            return new BackRoadSide.Piece { mesh = mesh, materials = order.ToArray(), triangles = tris };
        }

        // A model's mesh renderers, in its root's space (only the parts that are on).
        private static List<(Mesh mesh, Material[] materials, Matrix4x4 m)> Parts(GameObject model, out Bounds bounds)
        {
            var list = new List<(Mesh mesh, Material[] materials, Matrix4x4 m)>();
            bounds = default;
            bool first = true;
            if (model == null) return list;
            var inv = model.transform.worldToLocalMatrix;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || !On(r.transform, model.transform)) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var m = inv * r.transform.localToWorldMatrix;
                list.Add((mf.sharedMesh, r.sharedMaterials, m));
                var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var w = m.MultiplyPoint3x4(c);
                    if (first) { bounds = new Bounds(w, Vector3.zero); first = false; }
                    else bounds.Encapsulate(w);
                }
            }
            return list;
        }

        private static bool On(Transform t, Transform root)
        {
            for (; t != null; t = t.parent)
            {
                if (!t.gameObject.activeSelf) return false;
                if (t == root) return true;
            }
            return true;
        }

        // How far the model reaches out round its middle at this height (m).
        internal static float Footprint(GameObject model, float height)
        {
            Parts(model, out var b);
            if (b.size.y <= 0.001f) return 0.3f;
            return Mathf.Max(b.extents.x, b.extents.z) * height / b.size.y;
        }

        // Puts a model on the field: its bottom on the ground at pos, turned yaw degrees, height metres tall.
        internal static bool Place(GameObject model, Vector3 pos, float yaw, float height, System.Action<Material, CombineInstance> add, out Bounds bounds)
        {
            var parts = Parts(model, out bounds);
            if (parts.Count == 0 || bounds.size.y <= 0.001f) return false;
            float scale = height / bounds.size.y;
            var place = Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale) *
                        Matrix4x4.Translate(new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z));
            foreach (var (mesh, materials, m) in parts)
            {
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var mat = materials.Length > 0 ? materials[Mathf.Min(sub, materials.Length - 1)] : null;
                    add(mat, new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = place * m });
                }
            }
            return true;
        }

        // The snow field: flat at the road's top, from its edges out Field Width each side; UVs as the road floor's.
        internal static Mesh FieldMesh(float half, float fieldWidth, float length)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            void Quad(float x0, float x1)
            {
                int i = v.Count;
                v.Add(new Vector3(x0, 0f, 0f)); v.Add(new Vector3(x0, 0f, length)); v.Add(new Vector3(x1, 0f, length)); v.Add(new Vector3(x1, 0f, 0f));
                foreach (var p in v.Skip(i)) uv.Add(new Vector2((p.x + half) * 0.5f, p.z * 0.5f));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            Quad(-half - fieldWidth, -half);
            Quad(half, half + fieldWidth);
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
            mesh.SetTangents(Enumerable.Repeat(new Vector4(1f, 0f, 0f, -1f), v.Count).ToList());
            mesh.SetColors(Enumerable.Repeat(Color.white, v.Count).ToList());
            mesh.SetTriangles(tris, 0);
            return mesh;
        }

        // The bulbs: a bright dot and a soft halo each, both standing (seen down the road) and lying (seen from above).
        private static Mesh BulbsMesh(BackRoadSide side, float half, float length)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            void Quad(Vector3 c, Vector3 right, Vector3 up, Vector3 normal, float size, Color colour)
            {
                int i = v.Count;
                float h = size * 0.5f;
                v.Add(c - right * h - up * h); v.Add(c - right * h + up * h); v.Add(c + right * h + up * h); v.Add(c + right * h - up * h);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f));
                for (int k = 0; k < 4; k++) { col.Add(colour); n.Add(normal); }
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            int j = 0;
            for (float z = side.bulbSpacing * 0.5f; z < length; z += side.bulbSpacing, j++)
            {
                var colour = side.bulbColours[j % side.bulbColours.Length];
                var halo = colour;
                halo.a = side.bulbHaloAlpha;
                foreach (float s in new[] { -1f, 1f })
                {
                    var c = new Vector3(s * (half + 0.15f), 0.12f, z);
                    Quad(c, Vector3.right, Vector3.up, Vector3.back, side.bulbHaloSize, halo);
                    Quad(c, Vector3.right, Vector3.up, Vector3.back, side.bulbSize, colour);
                    Quad(c, Vector3.right, Vector3.forward, Vector3.up, side.bulbHaloSize, halo);
                    Quad(c, Vector3.right, Vector3.forward, Vector3.up, side.bulbSize, colour);
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetNormals(n);
            mesh.SetTangents(Enumerable.Repeat(new Vector4(1f, 0f, 0f, -1f), v.Count).ToList());
            mesh.SetTriangles(tris, 0);
            return mesh;
        }

        private static string Log(string message)
        {
            string s = message.StartsWith(Tag) ? message : $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
