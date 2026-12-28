using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Clover429.EditorTools
{
    /// <summary>
    /// The pause screen's Knight, his chest piece and boots with the rig's weights (user 2026-12-27: "seems not to have weight
    /// of the rig"). The armor files (Models/Knight_Armors) came out of Blender without them. They are read from the user's own
    /// Knight_429.blend (Tools/Art/KnightArmor/read_weights.py, armor_weights.txt) and put on copies of the same meshes, on the
    /// bones of his bare body. Tools > 429 Game > Clover Knight > Weight The Armor makes them again and gives them to the open
    /// scene's Knight (then save the scene). The helmet and the two cuffs go with one bone each, as in the .blend. And his body
    /// without the feet, for while he wears the boots: his heels bend with the shins, the boots don't.
    /// </summary>
    public static class CloverArmorWeights
    {
        // One file each: Unity names a file's first mesh after the file.
        private static string FileOf(string id) => "Assets/Clover429/Generated/Clover Armor " + id + ".asset";
        private const string Weights = "Tools/Art/KnightArmor/armor_weights.txt";
        private const string Body = "Assets/Models/Knight_Armors/Pie_Knight.fbx";

        // Off: pushed out this far (metres, he is 0.94 tall), so the body under it never comes through.
        private static readonly (string id, string model, string part, float off)[] Pieces =
        {
            ("Chest", "Assets/Models/Knight_Armors/Pie_Knight_Chest_Piece.fbx", "Pie_Knight_Chest_Piece", 0.006f),
            ("Boots", "Assets/Models/Knight_Armors/Pie_Knight_Boots.fbx", "Pie_Knight_Boots", 0.006f),
        };

        private struct Point
        {
            public Vector3 at;
            public Dictionary<string, float> on;
        }

        [MenuItem("Tools/429 Game/Clover Knight/Weight The Armor", false, 20)]
        public static void Menu() => Debug.Log("[Clover] " + Run());

        public static string Run()
        {
            var body = AssetDatabase.LoadAssetAtPath<GameObject>(Body);
            var skin = body != null ? body.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (skin == null || !File.Exists(Weights)) return "no " + (skin == null ? Body : Weights);
            var report = new List<string>();
            var points = Read();
            foreach (var (id, model, part, off) in Pieces)
            {
                var filter = AssetDatabase.LoadAssetAtPath<GameObject>(model).GetComponentInChildren<MeshFilter>(true);
                var made = Bake(filter, skin, points[part], off, out string said);
                if (made == null) return id + ": " + said;
                Store(id, made);
                report.Add(id + " " + said);
            }
            var feetless = Object.Instantiate(skin.sharedMesh);
            report.Add("Body In Boots without " + CutFeet(feetless, skin) + " triangles");
            Store("Body In Boots", feetless);
            AssetDatabase.SaveAssets();
            int given = 0;
            foreach (var knight in Object.FindObjectsByType<CloverKnight>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(knight);
                so.FindProperty("bodyInBoots").objectReferenceValue = Of("Body In Boots");
                var armor = so.FindProperty("armor");
                for (int i = 0; i < armor.arraySize; i++)
                {
                    var e = armor.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("skinned").objectReferenceValue = Of(e.FindPropertyRelative("id").stringValue);
                }
                if (!so.ApplyModifiedProperties()) continue;
                given++;
                EditorSceneManager.MarkSceneDirty(knight.gameObject.scene);
            }
            return string.Join("; ", report) + $". Given to {given} Knight(s) in the open scene" + (given > 0 ? ": save it." : ".");
        }

        /// <summary>The weighted mesh of an armor piece, or null (it hangs on one bone).</summary>
        public static Mesh Of(string id) => AssetDatabase.LoadAssetAtPath<Mesh>(FileOf(id));

        private static void Store(string id, Mesh made)
        {
            made.name = "Clover Armor " + id;
            var old = Of(id);
            if (old != null)
            {
                EditorUtility.CopySerialized(made, old);
                Object.DestroyImmediate(made);
            }
            else AssetDatabase.CreateAsset(made, FileOf(id));
        }

        // The file is in the armature's space: centimetres, his left at +x (Unity's import has it at -x).
        private static Dictionary<string, List<Point>> Read()
        {
            var all = new Dictionary<string, List<Point>>();
            List<Point> now = null;
            foreach (string line in File.ReadAllLines(Weights))
            {
                if (line.StartsWith("#"))
                {
                    all[line.Substring(1).Trim()] = now = new List<Point>();
                    continue;
                }
                var words = line.Split(' ');
                float N(int i) => float.Parse(words[i], CultureInfo.InvariantCulture) * 0.01f;
                var on = new Dictionary<string, float>();
                foreach (string word in words.Skip(3).Where(w => w.Contains("=")))
                {
                    int cut = word.LastIndexOf('=');
                    on[word.Substring(0, cut)] = float.Parse(word.Substring(cut + 1), CultureInfo.InvariantCulture);
                }
                now.Add(new Point { at = new Vector3(-N(0), N(1), N(2)), on = on });
            }
            return all;
        }

        private static Mesh Bake(MeshFilter filter, SkinnedMeshRenderer skin, List<Point> points, float off, out string said)
        {
            var toModel = filter.transform.root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var toSkin = (skin.transform.root.worldToLocalMatrix * skin.transform.localToWorldMatrix).inverse;
            var mesh = Object.Instantiate(filter.sharedMesh);
            var at = mesh.vertices.Select(v => toModel.MultiplyPoint3x4(v)).ToArray();
            var normals = mesh.normals.Select(n => toModel.MultiplyVector(n).normalized).ToArray();
            var names = skin.bones.Select(b => b.name).ToList();
            var weights = new BoneWeight[at.Length];
            float farthest = 0f;
            int mirrored = 0;
            for (int i = 0; i < at.Length; i++)
            {
                var near = Nearest(points, at[i], out float away);
                farthest = Mathf.Max(farthest, away);
                var on = near.on;
                // His left side goes by the right one's: in the .blend the left shoulder plate was tied to the right shoulder (until 2026-12-27).
                if (at[i].x < -0.005f)
                {
                    var other = Nearest(points, new Vector3(-at[i].x, at[i].y, at[i].z), out float apart);
                    var swapped = (apart < 0.01f ? other.on : near.on).ToDictionary(x => Swap(x.Key, apart < 0.01f), x => x.Value);
                    if (swapped.Any(x => Mathf.Abs(x.Value - (near.on.TryGetValue(x.Key, out float w) ? w : 0f)) > 0.1f)) mirrored++;
                    on = swapped;
                }
                weights[i] = Four(on, names);
            }
            if (farthest > 0.003f)
            {
                said = $"a vertex is {farthest * 1000f:0.0} mm from the file's nearest: not the same model, nothing made";
                Object.DestroyImmediate(mesh);
                return null;
            }
            // Out along the corner's own middle normal, so its split edges stay closed.
            var push = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 10000f);
            for (int i = 0; i < at.Length; i++)
            {
                push.TryGetValue(Key(at[i]), out var sum);
                push[Key(at[i])] = sum + normals[i];
            }
            mesh.vertices = at.Select(p => toSkin.MultiplyPoint3x4(p + push[Key(p)].normalized * off)).ToArray();
            mesh.normals = normals.Select(n => toSkin.MultiplyVector(n).normalized).ToArray();
            mesh.tangents = mesh.tangents.Select(t =>
            {
                var d = toSkin.MultiplyVector(toModel.MultiplyVector(t)).normalized;
                return new Vector4(d.x, d.y, d.z, t.w);
            }).ToArray();
            mesh.boneWeights = weights;
            mesh.bindposes = skin.sharedMesh.bindposes;
            mesh.RecalculateBounds();
            said = $"{at.Length} vertices, at most {farthest * 1000f:0.00} mm off the file, {mirrored} on the left by the right side's weights";
            return mesh;
        }

        // What is inside the boots (they reach up to 9 cm): every triangle wholly under this height. The hands are higher.
        private const float InBoots = 0.065f;

        private static int CutFeet(Mesh mesh, SkinnedMeshRenderer skin)
        {
            var toModel = skin.transform.root.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            var up = mesh.vertices.Select(v => toModel.MultiplyPoint3x4(v).y).ToArray();
            int gone = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var tris = mesh.GetTriangles(s);
                var kept = new List<int>(tris.Length);
                for (int k = 0; k + 2 < tris.Length; k += 3)
                {
                    if (up[tris[k]] < InBoots && up[tris[k + 1]] < InBoots && up[tris[k + 2]] < InBoots) { gone++; continue; }
                    kept.Add(tris[k]);
                    kept.Add(tris[k + 1]);
                    kept.Add(tris[k + 2]);
                }
                mesh.SetTriangles(kept, s);
            }
            return gone;
        }

        private static Point Nearest(List<Point> points, Vector3 p, out float away)
        {
            var best = points[0];
            float least = float.MaxValue;
            foreach (var x in points)
            {
                float d = (x.at - p).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = x;
            }
            away = Mathf.Sqrt(least);
            return best;
        }

        private static string Swap(string bone, bool both) =>
            bone.Contains("Right") ? bone.Replace("Right", "Left") : both && bone.Contains("Left") ? bone.Replace("Left", "Right") : bone;

        private static BoneWeight Four(Dictionary<string, float> on, List<string> names)
        {
            var most = on.Where(x => names.Contains(x.Key) && x.Value > 0f).OrderByDescending(x => x.Value).Take(4).ToList();
            float sum = most.Sum(x => x.Value);
            var w = new BoneWeight();
            if (sum <= 0f)
            {
                w.boneIndex0 = Mathf.Max(0, names.IndexOf("mixamorig:Spine"));
                w.weight0 = 1f;
                return w;
            }
            for (int i = 0; i < most.Count; i++)
            {
                int bone = names.IndexOf(most[i].Key);
                float share = most[i].Value / sum;
                if (i == 0) { w.boneIndex0 = bone; w.weight0 = share; }
                else if (i == 1) { w.boneIndex1 = bone; w.weight1 = share; }
                else if (i == 2) { w.boneIndex2 = bone; w.weight2 = share; }
                else { w.boneIndex3 = bone; w.weight3 = share; }
            }
            return w;
        }
    }
}
