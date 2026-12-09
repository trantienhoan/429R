using System.Collections.Generic;
using Game.Runner;
using Game.VFX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Runner > Set Up Back Road Runner (user 2026-12-01: the endless runner on the start rooftop's
    /// back road). Re-runnable; it changes prefabs and assets only, no scene:
    /// - cuts the middle of the rooftop's south end wall out of its battlements mesh (Data/Effects/Back Road - ...:
    ///   the opened battlements and the middle that sinks);
    /// - builds Prefabs/Runner/Runner_Giant (the Fat Pumpkin's model, Animator and jiggle, scaled to a giant, with
    ///   Runner Giant, its roar, thud and nom nom);
    /// - makes the scoreboard's backing material;
    /// - puts Back Road Runner on Rooftop_Base_Z and fills it: the opened wall, the giant, the road's materials (the
    ///   green hallway's floor and lights), the whack barrels' look, the Move Speed candy's look (user 2026-12-09: only
    ///   the candy that makes the player faster; Back Road Speed Candies Only sets just that) and the sounds. Numbers
    ///   already set on it stay.
    /// "Remove Back Road Runner" takes the component off again (the note "NOTHING HERE YET" comes back).
    /// </summary>
    public static class BackRoadRunnerMenu
    {
        private const string Tag = "[Back Road]";
        private const string RooftopPath = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const string GiantPath = "Assets/Prefabs/Runner/Runner_Giant.prefab";
        private const string FatPumpkinPath = "Assets/Prefabs/Enemies/Fat_Pumpkin_Enemy.prefab";
        private const string BarrelPath = "Assets/Prefabs/BedRoom/Wood_Barrel_1.prefab";
        private const string HallwayPath = "Assets/Prefabs/Story/Green_Hallway.prefab";
        private const string OpenedPath = "Assets/Data/Effects/Back Road - Battlements Opened.asset";
        private const string MiddlePath = "Assets/Data/Effects/Back Road - Wall Middle.asset";
        private const string BoardMaterialPath = "Assets/Data/Effects/Back Road Board.mat";
        private const string WallName = "Wall South End";
        private const float DoorWidth = 5.2f;
        private const float GiantHeight = 3.2f;
        // Only the Move Speed candy (user 2026-12-09: "only use the one that make Player move faster").
        private static string[] CandyNames => new[] { "Candy_" + BackRoadSpeedCandyMenu.SpeedCandy };

        [MenuItem("Tools/429 Game/Runner/Set Up Back Road Runner")]
        public static void SetUp()
        {
            var notes = new List<string>();
            var (whole, opened, middle) = CutWall(notes);
            var giant = BuildGiant(notes);
            var boardMaterial = BoardMaterial();

            var root = PrefabUtility.LoadPrefabContents(RooftopPath);
            try
            {
                var runner = root.GetComponent<BackRoadRunner>();
                bool added = runner == null;
                if (added) runner = root.AddComponent<BackRoadRunner>();
                var so = new SerializedObject(runner);
                Set(so, "wholeBattlements", whole);
                Set(so, "openedBattlements", opened);
                Set(so, "wallMiddle", middle);
                so.FindProperty("wallCollider").stringValue = WallName;
                so.FindProperty("doorWidth").floatValue = DoorWidth;
                Set(so, "giantPrefab", giant);
                Set(so, "boardMaterial", boardMaterial);
                Set(so, "sinkSound", Clip("earth_rumble"));
                Set(so, "rumble", Clip("earth_rumble"));
                Set(so, "candySound", Clip("bubble_pop_1"));
                Set(so, "bumpSound", Clip("bone_bonk_1"));

                // The road: the green hallway's floor and its green dots' material.
                var hallway = AssetDatabase.LoadAssetAtPath<GameObject>(HallwayPath);
                if (hallway != null)
                {
                    var floor = hallway.transform.Find("Floor");
                    var dot = hallway.transform.Find("Light Dot/Dot");
                    if (floor != null && floor.TryGetComponent(out MeshRenderer fr)) Set(so, "roadFloor", fr.sharedMaterial);
                    if (dot != null && dot.TryGetComponent(out MeshRenderer dr)) Set(so, "roadLights", dr.sharedMaterial);
                }
                else notes.Add("no Green_Hallway prefab: the road has no materials");

                // The barrels: the whack barrels' look (Wood_Barrel_1), no FSMs, no seal.
                var barrel = AssetDatabase.LoadAssetAtPath<GameObject>(BarrelPath);
                if (barrel != null && barrel.TryGetComponent(out MeshFilter bf) && barrel.TryGetComponent(out MeshRenderer br))
                {
                    var scale = barrel.transform.localScale;
                    var b = bf.sharedMesh.bounds;
                    Set(so, "barrelMesh", bf.sharedMesh);
                    var mats = so.FindProperty("barrelMaterials");
                    mats.arraySize = br.sharedMaterials.Length;
                    for (int i = 0; i < br.sharedMaterials.Length; i++) mats.GetArrayElementAtIndex(i).objectReferenceValue = br.sharedMaterials[i];
                    so.FindProperty("barrelScale").vector3Value = scale;
                    float radius = Mathf.Max(b.extents.x * scale.x, b.extents.z * scale.z);
                    so.FindProperty("barrelRadius").floatValue = radius;
                    so.FindProperty("barrelHeight").floatValue = b.max.y * scale.y;
                    notes.Add($"barrel {radius * 2f:0.00} m wide, {b.max.y * scale.y:0.00} m tall (mesh centre {b.center})");
                }
                else notes.Add("no Wood_Barrel_1 look: no barrels");

                // The candies: the Move Speed candy's mesh and materials, as they are (the look is the user's).
                var looks = so.FindProperty("candies");
                var found = new List<(Mesh, Material[])>();
                foreach (var name in CandyNames)
                {
                    var candy = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Items/Breakable/{name}.prefab");
                    if (candy == null || !candy.TryGetComponent(out MeshFilter cf) || !candy.TryGetComponent(out MeshRenderer cr)) continue;
                    found.Add((cf.sharedMesh, cr.sharedMaterials));
                }
                looks.arraySize = found.Count;
                for (int i = 0; i < found.Count; i++)
                {
                    var e = looks.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("mesh").objectReferenceValue = found[i].Item1;
                    var m = e.FindPropertyRelative("materials");
                    m.arraySize = found[i].Item2.Length;
                    for (int k = 0; k < found[i].Item2.Length; k++) m.GetArrayElementAtIndex(k).objectReferenceValue = found[i].Item2[k];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, RooftopPath);
                notes.Add($"Rooftop_Base_Z: Back Road Runner {(added ? "added" : "refreshed")} ({found.Count} candy looks)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Set up: " + string.Join("; ", notes) + ". No scene change.");
        }

        [MenuItem("Tools/429 Game/Runner/Set Up Back Road Runner", true)]
        private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/429 Game/Runner/Remove Back Road Runner")]
        public static void Remove()
        {
            var root = PrefabUtility.LoadPrefabContents(RooftopPath);
            try
            {
                var runner = root.GetComponent<BackRoadRunner>();
                if (runner == null)
                {
                    Debug.Log($"{Tag} Rooftop_Base_Z has no Back Road Runner.");
                    return;
                }
                Object.DestroyImmediate(runner, true);
                PrefabUtility.SaveAsPrefabAsset(root, RooftopPath);
                Debug.Log($"{Tag} Removed from Rooftop_Base_Z: the back road shows \"NOTHING HERE YET\" again.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Tools/429 Game/Runner/Remove Back Road Runner", true)]
        private static bool CanRemove() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Set(SerializedObject so, string field, Object value)
        {
            var p = so.FindProperty(field);
            if (p == null) Debug.LogWarning($"{Tag} No field '{field}' on Back Road Runner.");
            else p.objectReferenceValue = value;
        }

        private static AudioClip Clip(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:AudioClip"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            Debug.LogWarning($"{Tag} No sound '{name}'.");
            return null;
        }

        private static GameObject Effect(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            Debug.LogWarning($"{Tag} No effect '{name}'.");
            return null;
        }

        // ---------- the wall ----------

        // The battlements in their prefab pose, cut round the end wall's middle (Door Width along the wall, its whole
        // height and thickness): the opened copy, and the middle on its own (it sinks).
        private static (Mesh whole, Mesh opened, Mesh middle) CutWall(List<string> notes)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RooftopPath);
            var preview = EditorSceneManager.NewPreviewScene();
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            try
            {
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!r.name.EndsWith("Battlements") || !r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                    BoxCollider wall = null;
                    foreach (var c in r.GetComponentsInChildren<BoxCollider>(true))
                        if (c.name == WallName) wall = c;
                    if (wall == null)
                    {
                        notes.Add($"{r.name} has no '{WallName}': the wall isn't cut");
                        return (null, null, null);
                    }
                    var whole = filter.sharedMesh;
                    if (whole.name.StartsWith("Back Road"))
                    {
                        notes.Add("the battlements in the prefab are already a Back Road copy: not cut again");
                        return (null, AssetDatabase.LoadAssetAtPath<Mesh>(OpenedPath), AssetDatabase.LoadAssetAtPath<Mesh>(MiddlePath));
                    }
                    var wallToBat = r.transform.worldToLocalMatrix * wall.transform.localToWorldMatrix;
                    // The wall's long axis (in its own space) and the door's middle on it: the wall's own middle, which is
                    // the arm's middle line. (Not the rooftop's origin: the prefab's resting pose has the battlements 2.2 m
                    // aside of where its Animator holds them in the game; only the wall's own space is pose-proof.)
                    int axis = wall.size.x >= wall.size.z ? 0 : 2;
                    var doorMiddle = wall.center;
                    float scale = Mathf.Abs(wall.transform.lossyScale[axis]);
                    // The wall's box with room round it (its merlons over it, its thickness), only Door Width along it.
                    var min = wall.center - wall.size * 0.5f - new Vector3(0.3f, 3f, 0.3f);
                    var max = wall.center + wall.size * 0.5f + new Vector3(0.3f, 3f, 0.3f);
                    min[axis] = doorMiddle[axis] - DoorWidth * 0.5f / scale;
                    max[axis] = doorMiddle[axis] + DoorWidth * 0.5f / scale;
                    Cut(whole, wallToBat.inverse, min, max, axis, out var opened, out var middle, out int moved);
                    // Named as their files (Unity warns otherwise).
                    opened.name = System.IO.Path.GetFileNameWithoutExtension(OpenedPath);
                    middle.name = System.IO.Path.GetFileNameWithoutExtension(MiddlePath);
                    Save(opened, OpenedPath);
                    Save(middle, MiddlePath);
                    notes.Add($"{whole.name}: {moved} of {whole.triangles.Length / 3} triangles in the {DoorWidth} m middle of '{WallName}' -> {MiddlePath}");
                    return (whole, AssetDatabase.LoadAssetAtPath<Mesh>(OpenedPath), AssetDatabase.LoadAssetAtPath<Mesh>(MiddlePath));
                }
                notes.Add("no battlements on Rooftop_Base_Z: the wall isn't cut");
                return (null, null, null);
            }
            finally
            {
                Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static void Save(Mesh mesh, string path)
        {
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null)
            {
                // Keep the asset (and its references): its data is rewritten through the Mesh API, which also refreshes
                // what the Editor draws (CopySerialized changed the data but the old shape kept showing).
                old.Clear();
                old.indexFormat = mesh.indexFormat;
                old.vertices = mesh.vertices;
                if (mesh.normals.Length == mesh.vertexCount) old.normals = mesh.normals;
                if (mesh.tangents.Length == mesh.vertexCount) old.tangents = mesh.tangents;
                if (mesh.uv.Length == mesh.vertexCount) old.uv = mesh.uv;
                if (mesh.uv2.Length == mesh.vertexCount) old.uv2 = mesh.uv2;
                if (mesh.colors.Length == mesh.vertexCount) old.colors = mesh.colors;
                old.subMeshCount = mesh.subMeshCount;
                for (int s = 0; s < mesh.subMeshCount; s++) old.SetTriangles(mesh.GetTriangles(s), s);
                old.RecalculateBounds();
                old.name = mesh.name;
                EditorUtility.SetDirty(old);
                Object.DestroyImmediate(mesh);
                return;
            }
            AssetDatabase.CreateAsset(mesh, path);
        }

        // Splits the mesh at the box (in the wall's space; toWall takes the mesh's points there): triangles crossing the
        // box's two faces across Axis are cut there. What lies in the box goes to Middle, the rest to Opened.
        private static void Cut(Mesh whole, Matrix4x4 toWall, Vector3 min, Vector3 max, int axis, out Mesh opened, out Mesh middle, out int moved)
        {
            moved = 0;
            var pos = new List<Vector3>(whole.vertices);
            var nrm = new List<Vector3>(whole.normals);
            var tan = new List<Vector4>(whole.tangents);
            var uv = new List<Vector2>(whole.uv);
            var uv2 = new List<Vector2>(whole.uv2);
            var col = new List<Color>(whole.colors);
            var outSubs = new List<List<int>>();
            var inSubs = new List<List<int>>();
            int other1 = axis == 0 ? 1 : 0, other2 = axis == 2 ? 1 : 2;

            Vector3 W(int i) => toWall.MultiplyPoint3x4(pos[i]);
            int Between(int a, int b, float at)
            {
                float va = W(a)[axis], vb = W(b)[axis];
                float t = Mathf.Approximately(va, vb) ? 0.5f : Mathf.Clamp01((at - va) / (vb - va));
                pos.Add(Vector3.Lerp(pos[a], pos[b], t));
                if (nrm.Count > 0) nrm.Add(Vector3.Lerp(nrm[a], nrm[b], t).normalized);
                if (tan.Count > 0) { var tt = Vector4.Lerp(tan[a], tan[b], t); tt.w = tan[a].w; tan.Add(tt); }
                if (uv.Count > 0) uv.Add(Vector2.Lerp(uv[a], uv[b], t));
                if (uv2.Count > 0) uv2.Add(Vector2.Lerp(uv2[a], uv2[b], t));
                if (col.Count > 0) col.Add(Color.Lerp(col[a], col[b], t));
                return pos.Count - 1;
            }
            List<int> Clip(List<int> poly, float at, bool keepBelow)
            {
                var result = new List<int>();
                for (int i = 0; i < poly.Count; i++)
                {
                    int a = poly[i], b = poly[(i + 1) % poly.Count];
                    float va = W(a)[axis], vb = W(b)[axis];
                    bool ina = keepBelow ? va <= at : va >= at, inb = keepBelow ? vb <= at : vb >= at;
                    if (ina) result.Add(a);
                    if (ina != inb) result.Add(Between(a, b, at));
                }
                return result;
            }
            void Fan(List<int> poly, List<int> into)
            {
                for (int i = 1; i + 1 < poly.Count; i++)
                {
                    into.Add(poly[0]);
                    into.Add(poly[i]);
                    into.Add(poly[i + 1]);
                }
            }

            for (int sub = 0; sub < whole.subMeshCount; sub++)
            {
                var tris = whole.GetTriangles(sub);
                var keep = new List<int>(tris.Length);
                var inside = new List<int>();
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    Vector3 pa = W(a), pb = W(b), pc = W(c);
                    var mid = (pa + pb + pc) / 3f;
                    float lo = Mathf.Min(pa[axis], Mathf.Min(pb[axis], pc[axis]));
                    float hi = Mathf.Max(pa[axis], Mathf.Max(pb[axis], pc[axis]));
                    bool inCross = mid[other1] >= min[other1] && mid[other1] <= max[other1] &&
                                   mid[other2] >= min[other2] && mid[other2] <= max[other2];
                    if (!inCross || hi < min[axis] || lo > max[axis])
                    {
                        keep.Add(a); keep.Add(b); keep.Add(c);
                        continue;
                    }
                    var tri = new List<int> { a, b, c };
                    var before = Clip(tri, min[axis], true);
                    var after = Clip(tri, max[axis], false);
                    var midPart = Clip(Clip(tri, min[axis], false), max[axis], true);
                    if (before.Count >= 3) Fan(before, keep);
                    if (after.Count >= 3) Fan(after, keep);
                    if (midPart.Count >= 3) Fan(midPart, inside);
                    moved++;
                }
                outSubs.Add(keep);
                inSubs.Add(inside);
            }
            opened = Build(pos, nrm, tan, uv, uv2, col, outSubs);
            middle = Build(pos, nrm, tan, uv, uv2, col, inSubs);
        }

        // A mesh of only the points its triangles use.
        private static Mesh Build(List<Vector3> pos, List<Vector3> nrm, List<Vector4> tan, List<Vector2> uv, List<Vector2> uv2,
                                  List<Color> col, List<List<int>> subs)
        {
            var map = new Dictionary<int, int>();
            var p = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<Vector4>();
            var u = new List<Vector2>();
            var u2 = new List<Vector2>();
            var c = new List<Color>();
            var newSubs = new List<List<int>>();
            foreach (var sub in subs)
            {
                var list = new List<int>(sub.Count);
                foreach (int i in sub)
                {
                    if (!map.TryGetValue(i, out int j))
                    {
                        j = p.Count;
                        map[i] = j;
                        p.Add(pos[i]);
                        if (nrm.Count == pos.Count) n.Add(nrm[i]);
                        if (tan.Count == pos.Count) t.Add(tan[i]);
                        if (uv.Count == pos.Count) u.Add(uv[i]);
                        if (uv2.Count == pos.Count) u2.Add(uv2[i]);
                        if (col.Count == pos.Count) c.Add(col[i]);
                    }
                    list.Add(j);
                }
                newSubs.Add(list);
            }
            var mesh = new Mesh();
            if (p.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(p);
            if (n.Count == p.Count) mesh.SetNormals(n);
            if (t.Count == p.Count) mesh.SetTangents(t);
            if (u.Count == p.Count) mesh.SetUVs(0, u);
            if (u2.Count == p.Count) mesh.SetUVs(1, u2);
            if (c.Count == p.Count) mesh.SetColors(c);
            mesh.subMeshCount = newSubs.Count;
            for (int s = 0; s < newSubs.Count; s++) mesh.SetTriangles(newSubs[s], s);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------- the giant ----------

        // The Fat Pumpkin's Model (its Animator, jiggle and look) under a new root, scaled to Giant Height, with Runner
        // Giant and its sounds. Rebuilt each run.
        private static RunnerGiant BuildGiant(List<string> notes)
        {
            var source = PrefabUtility.LoadPrefabContents(FatPumpkinPath);
            GameObject root = null;
            try
            {
                var model = source.transform.Find("Model");
                if (model == null)
                {
                    notes.Add("Fat_Pumpkin_Enemy has no Model: no giant");
                    return null;
                }
                root = new GameObject("Runner_Giant");
                var copy = Object.Instantiate(model.gameObject, root.transform, false);
                copy.name = "Model";
                copy.transform.localPosition = Vector3.zero;
                copy.transform.localRotation = Quaternion.identity;
                var bounds = new Bounds();
                bool any = false;
                foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
                {
                    if (!any) bounds = r.bounds;
                    else bounds.Encapsulate(r.bounds);
                    any = true;
                }
                float scale = any && bounds.size.y > 0.01f ? GiantHeight / bounds.size.y : 6.8f;
                root.transform.localScale = Vector3.one * scale;
                float radius = any ? Mathf.Max(bounds.extents.x, bounds.extents.z) * scale * 0.9f : 2.2f;

                var voice = root.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.minDistance = 8f;
                voice.maxDistance = 90f;
                voice.rolloffMode = AudioRolloffMode.Linear;
                voice.dopplerLevel = 0f;

                var giant = root.AddComponent<RunnerGiant>();
                var so = new SerializedObject(giant);
                so.FindProperty("model").objectReferenceValue = copy.transform;
                so.FindProperty("jiggle").objectReferenceValue = copy.GetComponentInChildren<Jiggle>(true);
                so.FindProperty("animator").objectReferenceValue = copy.GetComponent<Animator>();
                var mouth = copy.transform.Find("Jiggle/Mouth");
                so.FindProperty("mouth").objectReferenceValue = mouth;
                so.FindProperty("radius").floatValue = radius;
                so.FindProperty("voice").objectReferenceValue = voice;
                so.FindProperty("roar").objectReferenceValue = Clip("pumpkin_roar_big");
                so.FindProperty("thud").objectReferenceValue = Clip("chest_drop");
                so.FindProperty("nom").objectReferenceValue = Clip("boss_nom_nom");
                so.FindProperty("growl").objectReferenceValue = Clip("pumpkin_roar");
                var land = so.FindProperty("landEffects");
                land.arraySize = 1;
                land.GetArrayElementAtIndex(0).objectReferenceValue = Effect("Smoke_Flash_Small_Puff");
                var eat = so.FindProperty("eatEffects");
                eat.arraySize = 1;
                eat.GetArrayElementAtIndex(0).objectReferenceValue = Effect("Hit_Blast");
                so.ApplyModifiedPropertiesWithoutUndo();

                if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Runner")) AssetDatabase.CreateFolder("Assets/Prefabs", "Runner");
                var saved = PrefabUtility.SaveAsPrefabAsset(root, GiantPath);
                notes.Add($"Runner_Giant: scale {scale:0.00} ({GiantHeight} m tall, radius {radius:0.00} m)");
                return saved != null ? saved.GetComponent<RunnerGiant>() : null;
            }
            finally
            {
                if (root != null) Object.DestroyImmediate(root);
                PrefabUtility.UnloadPrefabContents(source);
            }
        }

        // The scoreboard's dark backing.
        private static Material BoardMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(BoardMaterialPath);
            if (material != null) return material;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return null;
            material = new Material(shader) { name = "Back Road Board" };
            material.SetColor("_BaseColor", new Color(0.03f, 0.07f, 0.03f, 1f));
            AssetDatabase.CreateAsset(material, BoardMaterialPath);
            return material;
        }
    }
}
