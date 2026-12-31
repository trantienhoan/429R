using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// User 2026-12-30 (plan/game/429-Roach-Wings-and-Candy-Power.md): the later rooms' cockroaches lose their shell and
    /// take to their wings.
    /// Tools > 429 Game > Enemies > Set Up Roach Wings (re-runnable; no prefab and no scene is changed):
    /// - Resources/Roach Wings: the numbers and the switches (made once; a re-run fills only its models and what is empty).
    /// - Data/Effects/Roach Shells: for each roach model, both seasons, the same one without its lids (same bones, weights,
    ///   bounds and materials) and the pieces the lids break into, cut out of the model itself.
    /// Run it again after a roach model was made anew. To switch it off: untick On in Resources/Roach Wings.
    /// </summary>
    public static class RoachWingsMenu
    {
        private const string Tag = "[Roach Wings]";
        private const string AssetPath = "Assets/Resources/Roach Wings.asset";
        private const string Folder = "Assets/Data/Effects/Roach Shells";
        private const string AnimsPath = "Assets/Models/Enemies/Cockroach_Smol_&_Anims.fbx";
        private const string Prefabs = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        // How wide and how small a lid breaks.
        private const int PiecesEach = 3;
        private static readonly string[] Roaches = { "Cockroach_Smarter", "Cockroach_Small", "Cockroach_Normal", "Cockroach_Fat", "Cockroach_Giant" };
        private static readonly string[] Snow =
        {
            "Assets/Themes/Christmas/Models/Bugs/Cockroach_Snow.asset", "Assets/Themes/Christmas/Models/Bugs/Cockroach_Snow_Boss.asset",
            "Assets/Themes/Christmas/Models/Bugs/Cockroach_Snow_Boss_Green.asset"
        };
        private static readonly string[] Cracks =
        {
            "Assets/Audio/SFX/skull_break_1.wav", "Assets/Audio/SFX/skull_break_2.wav", "Assets/Audio/SFX/skull_break_3.wav"
        };

        [MenuItem("Tools/429 Game/Enemies/Set Up Roach Wings")]
        public static void SetUp()
        {
            var notes = new List<string>();
            var set = AssetDatabase.LoadAssetAtPath<RoachWingSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<RoachWingSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
                notes.Add("made " + AssetPath);
            }

            // The bones' names by their place in the list: the same for every roach model (one rig).
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(AnimsPath);
            var skins = model != null ? model.GetComponentsInChildren<SkinnedMeshRenderer>(true) : new SkinnedMeshRenderer[0];
            if (skins.Length == 0)
            {
                Debug.LogError($"{Tag} {AnimsPath} has no roach in it: nothing done.");
                return;
            }
            var bones = new Dictionary<Mesh, string[]>();
            foreach (var skin in skins) Take(bones, skin);
            foreach (string roach in Roaches)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + roach + ".prefab");
                if (prefab == null) continue;
                foreach (var skin in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Take(bones, skin);
            }
            var rig = skins[0].bones.Select(b => b != null ? b.name : "").ToArray();
            foreach (string path in Snow)
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh != null && !bones.ContainsKey(mesh) && mesh.bindposes.Length == rig.Length) bones[mesh] = rig;
            }

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            if (set.crack.Length == 0) set.crack = Cracks.Select(FindClip).Where(clip => clip != null).ToArray();
            var looks = new List<RoachWingSettings.Look>();
            foreach (var (mesh, names) in bones.OrderBy(pair => AssetDatabase.GetAssetPath(pair.Key)).ThenBy(pair => pair.Key.name))
            {
                var look = Bake(set, mesh, names, notes);
                if (look != null) looks.Add(look);
            }
            set.looks = looks.ToArray();
            OpenPose(set, notes);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} {string.Join("; ", notes)}; {set.crack.Length} cracks");
        }

        [MenuItem("Tools/429 Game/Enemies/Set Up Roach Wings", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static AudioClip FindClip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null) return clip;
            string name = Path.GetFileNameWithoutExtension(path);
            return AssetDatabase.FindAssets($"{name} t:AudioClip").Select(AssetDatabase.GUIDToAssetPath).Where(p => Path.GetFileNameWithoutExtension(p) == name)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).FirstOrDefault();
        }

        private static void Take(Dictionary<Mesh, string[]> bones, SkinnedMeshRenderer skin)
        {
            var mesh = skin.sharedMesh;
            if (mesh == null || bones.ContainsKey(mesh) || AssetDatabase.GetAssetPath(mesh).StartsWith(Folder)) return;
            bones[mesh] = skin.bones.Select(b => b != null ? b.name : "").ToArray();
        }

        // The model without its lids, and the lids in pieces. Null: no lids of its own (all their corners on a lid bone).
        private static RoachWingSettings.Look Bake(RoachWingSettings set, Mesh mesh, string[] names, List<string> notes)
        {
            var lids = new[] { System.Array.IndexOf(names, set.lidLeft), System.Array.IndexOf(names, set.lidRight) };
            var weights = mesh.boneWeights;
            if (lids[0] < 0 || lids[1] < 0 || weights.Length == 0)
            {
                notes.Add($"{mesh.name}: no lid bones, left out");
                return null;
            }
            // Which lid each corner sits on: 0 or 1, else -1.
            var on = weights.Select(w => LidOf(w, lids)).ToArray();
            var left = new List<int[]>();
            var cut = new[] { new List<int>(), new List<int>() };
            int torn = 0, material = 0, most = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var tris = mesh.GetTriangles(s);
                var rest = new List<int>(tris.Length);
                int here = 0;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int a = on[tris[i]], b = on[tris[i + 1]], c = on[tris[i + 2]];
                    if (a >= 0 && a == b && b == c)
                    {
                        cut[a].Add(tris[i]);
                        cut[a].Add(tris[i + 1]);
                        cut[a].Add(tris[i + 2]);
                        here++;
                        continue;
                    }
                    if (a >= 0 || b >= 0 || c >= 0) torn++;
                    rest.Add(tris[i]);
                    rest.Add(tris[i + 1]);
                    rest.Add(tris[i + 2]);
                }
                left.Add(rest.ToArray());
                if (here > most)
                {
                    most = here;
                    material = s;
                }
            }
            if (cut[0].Count == 0 || cut[1].Count == 0)
            {
                notes.Add($"{mesh.name}: no lids found, left out");
                return null;
            }

            string file = $"{Folder}/{mesh.name}_Shell.asset";
            var bare = Object.Instantiate(mesh);
            // (The main thing in a file has the file's name.)
            bare.name = mesh.name + "_Shell";
            for (int s = 0; s < left.Count; s++) bare.SetTriangles(left[s], s, false);
            bare.bounds = mesh.bounds;
            var look = new RoachWingSettings.Look { whole = mesh, material = material, bare = Keep(file, bare, true) };

            var pieces = new List<RoachWingSettings.Piece>();
            var binds = mesh.bindposes;
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            var tangents = mesh.tangents;
            var uvs = mesh.uv;
            for (int lid = 0; lid < 2; lid++)
            {
                var bind = binds[lids[lid]];
                float side = lid == 0 ? -1f : 1f;
                // Across the lid, a little aslant, from its hinge to its tip.
                var tris = Enumerable.Range(0, cut[lid].Count / 3).Select(t => cut[lid].GetRange(t * 3, 3)).ToList();
                float At(List<int> t)
                {
                    var middle = bind.MultiplyPoint3x4((points[t[0]] + points[t[1]] + points[t[2]]) / 3f);
                    return middle.y + middle.x * side * 0.6f;
                }
                float first = tris.Min(At), last = tris.Max(At);
                for (int p = 0; p < PiecesEach; p++)
                {
                    var mine = tris.Where(t => Mathf.Clamp((int)((At(t) - first) / Mathf.Max(1e-9f, last - first) * PiecesEach), 0, PiecesEach - 1) == p).ToList();
                    if (mine.Count == 0) continue;
                    var place = new Dictionary<int, int>();
                    var v = new List<Vector3>();
                    var n = new List<Vector3>();
                    var g = new List<Vector4>();
                    var u = new List<Vector2>();
                    var index = new List<int>();
                    foreach (var t in mine)
                    foreach (int corner in t)
                    {
                        if (!place.TryGetValue(corner, out int now))
                        {
                            place[corner] = now = v.Count;
                            v.Add(bind.MultiplyPoint3x4(points[corner]));
                            if (normals.Length > 0) n.Add(bind.MultiplyVector(normals[corner]).normalized);
                            if (tangents.Length > 0)
                            {
                                Vector4 was = tangents[corner];
                                Vector3 along = bind.MultiplyVector(was).normalized;
                                g.Add(new Vector4(along.x, along.y, along.z, was.w));
                            }
                            if (uvs.Length > 0) u.Add(uvs[corner]);
                        }
                        index.Add(now);
                    }
                    var middle = v.Aggregate(Vector3.zero, (sum, x) => sum + x) / v.Count;
                    var piece = new Mesh { name = $"{mesh.name}_Lid_{(lid == 0 ? "L" : "R")}{p + 1}" };
                    piece.SetVertices(v.Select(x => x - middle).ToList());
                    if (n.Count > 0) piece.SetNormals(n);
                    if (g.Count > 0) piece.SetTangents(g);
                    if (u.Count > 0) piece.SetUVs(0, u);
                    piece.SetTriangles(index, 0);
                    piece.RecalculateBounds();
                    pieces.Add(new RoachWingSettings.Piece
                    {
                        mesh = Keep(file, piece, false), bone = lid == 0 ? set.lidLeft : set.lidRight, at = middle, side = side
                    });
                }
            }
            look.pieces = pieces.ToArray();
            notes.Add($"{mesh.name}: {(cut[0].Count + cut[1].Count) / 3} lid triangles off (material {material}), {torn} torn, {pieces.Count} pieces");
            return look;
        }

        private static int LidOf(BoneWeight w, int[] lids)
        {
            for (int i = 0; i < 2; i++)
            {
                float share = (w.boneIndex0 == lids[i] ? w.weight0 : 0f) + (w.boneIndex1 == lids[i] ? w.weight1 : 0f) +
                              (w.boneIndex2 == lids[i] ? w.weight2 : 0f) + (w.boneIndex3 == lids[i] ? w.weight3 : 0f);
                if (share > 0.5f) return i;
            }
            return -1;
        }

        // Into the model's file, over the one of the same name from last time, so nothing loses it.
        private static Mesh Keep(string file, Mesh made, bool main)
        {
            var old = AssetDatabase.LoadAllAssetsAtPath(file).OfType<Mesh>().FirstOrDefault(m => m.name == made.name);
            if (old == null)
            {
                if (main && AssetDatabase.LoadMainAssetAtPath(file) == null) AssetDatabase.CreateAsset(made, file);
                else AssetDatabase.AddObjectToAsset(made, file);
                old = made;
            }
            else
            {
                EditorUtility.CopySerialized(made, old);
                Object.DestroyImmediate(made);
            }
            // As the models themselves: nothing reads it back while the game runs.
            var data = new SerializedObject(old);
            data.FindProperty("m_IsReadable").boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(old);
            return old;
        }

        // How the wings stand when it warns (its alert animation, where they're furthest from rest).
        private static void OpenPose(RoachWingSettings set, List<string> notes)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Cockroach_Normal.prefab");
            var animator = prefab != null ? prefab.GetComponentInChildren<Animator>(true) : null;
            var controller = animator != null ? animator.runtimeAnimatorController as UnityEditor.Animations.AnimatorController : null;
            var state = controller != null ? controller.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "alert") : null;
            var clip = state != null ? state.motion as AnimationClip : null;
            if (clip == null)
            {
                notes.Add("WARNING: no alert animation, the wings' open pose stays as it is");
                return;
            }
            var go = Object.Instantiate(animator.gameObject);
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var all = go.GetComponentsInChildren<Transform>(true);
                var l = all.FirstOrDefault(t => t.name == set.wingLeft);
                var r = all.FirstOrDefault(t => t.name == set.wingRight);
                if (l == null || r == null) return;
                clip.SampleAnimation(go, 0f);
                var rest = l.localRotation;
                float best = -1f, when = 0f;
                for (int i = 0; i <= 30; i++)
                {
                    clip.SampleAnimation(go, clip.length * i / 30f);
                    float turned = Quaternion.Angle(rest, l.localRotation);
                    if (turned <= best) continue;
                    best = turned;
                    when = clip.length * i / 30f;
                    set.openLeft = l.localRotation;
                    set.openRight = r.localRotation;
                }
                notes.Add($"wings open {best:0} degrees (alert at {when:0.00} s)");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
