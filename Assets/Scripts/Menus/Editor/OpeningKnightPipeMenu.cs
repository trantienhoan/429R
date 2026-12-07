using Game.Menus;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Menu > Give Intro Knight The Dieu Cay (user, 2026-12-07: "there should be a dieu cay on his hand, like
    /// the one the Tip knight holding ... a sword like thing"): puts the Tip Knight's dieu cay (the Cay_boong mesh of
    /// Models/Knight.fbx, as on Prefabs/Player/Knight) in both hands of the opening's first Knight (Resources/Opening_Battle,
    /// "Lead Knight"), held like a sword, and hands them to the Opening Cutscene. It wears the holding Knight's own material
    /// (user, 2026-12-07: "use the same material as the knight holding it"; Knight_Red_Mat = Knight_Mat's atlas re-coloured,
    /// so the pipe takes the red Knight's colours). In the game only the one in the hand that doesn't slap shows; the boss's
    /// spin knocks it out and it lands stuck in the ground.
    /// Re-runnable: a pipe that's already there keeps its place (so a grip you set by hand stays) but gets the Knight's
    /// material again; delete one to put it back as below. Set Up Opening calls this too, as it builds the opening anew.
    /// </summary>
    public static class OpeningKnightPipeMenu
    {
        private const string PrefabPath = "Assets/Resources/Opening_Battle.prefab";
        private const string TipKnightPath = "Assets/Prefabs/Player/Knight.prefab";
        private const string PipeName = "Cay_boong";
        private const string RightName = "Dieu_Cay_R";
        private const string LeftName = "Dieu_Cay_L";

        // The grips, in the hand bone's own space (Knight_Opening.fbx's bones count in centimetres): held round the pipe's
        // foot, under the bowl (the bowl is the guard), the pipe the Tip Knight's size for the Knight's size. Found 2026-12-07
        // by trying blade angles over the Knight's own clips (Get Up, Slow Run, Attack) for the one that stays clear of its
        // body and the ground: the blade leans out to its side from straight ahead (right hand 60 degrees, 15 towards the
        // fingers; left hand 60, 5).
        private static readonly Vector3 RightAt = new(-19.4383f, 15.0149f, -34.3529f);
        private static readonly Quaternion RightTurn = new(-0.127748f, 0.775689f, -0.595206f, -0.166484f);
        private static readonly Vector3 LeftAt = new(16.8629f, 8.1087f, -35.7686f);
        private static readonly Quaternion LeftTurn = new(0.120914f, 0.725373f, -0.664682f, 0.131954f);
        private const float Size = 92.1369f;

        [MenuItem("Tools/429 Game/Menu/Give Intro Knight The Dieu Cay")]
        public static void Run()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                string done = Give(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Give Intro Knight The Dieu Cay: " + done);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Puts the pipes in the Lead Knight's hands (where missing) and hands them to the cutscene; says what it did.</summary>
        public static string Give(GameObject root)
        {
            var cutscene = root.GetComponent<OpeningCutscene>();
            if (cutscene == null) return "no Opening Cutscene on " + root.name;
            var so = new SerializedObject(cutscene);
            var lead = so.FindProperty("leadKnight").objectReferenceValue as Animator;
            if (lead == null) return "no Lead Knight";
            if (!TipKnightPipe(out var mesh, out var material)) return "no " + PipeName + " on " + TipKnightPath;
            // The holding Knight's own paint (the Tip Knight's only if it has none).
            var body = lead.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (body != null && body.sharedMaterial != null) material = body.sharedMaterial;
            var right = Hold(lead.transform, so.FindProperty("rightHand").stringValue, RightName, RightAt, RightTurn, mesh, material, out bool newRight);
            var left = Hold(lead.transform, so.FindProperty("leftHand").stringValue, LeftName, LeftAt, LeftTurn, mesh, material, out bool newLeft);
            if (right == null || left == null) return "hand bones not found";
            so.FindProperty("leadPipeRight").objectReferenceValue = right;
            so.FindProperty("leadPipeLeft").objectReferenceValue = left;
            so.ApplyModifiedPropertiesWithoutUndo();
            return "right " + (newRight ? "added" : "kept") + ", left " + (newLeft ? "added" : "kept") + ", material " + material.name;
        }

        // The Tip Knight's own pipe: its mesh and material.
        private static bool TipKnightPipe(out Mesh mesh, out Material material)
        {
            mesh = null;
            material = null;
            var tip = AssetDatabase.LoadAssetAtPath<GameObject>(TipKnightPath);
            if (tip == null) return false;
            foreach (var part in tip.GetComponentsInChildren<MeshFilter>(true))
            {
                if (part.name != PipeName || part.sharedMesh == null) continue;
                mesh = part.sharedMesh;
                var paint = part.GetComponent<MeshRenderer>();
                material = paint != null ? paint.sharedMaterial : null;
                return material != null;
            }
            return false;
        }

        private static Transform Hold(Transform knight, string boneName, string name, Vector3 at, Quaternion turn, Mesh mesh, Material material, out bool added)
        {
            added = false;
            Transform hand = null;
            foreach (var part in knight.GetComponentsInChildren<Transform>(true))
            {
                if (part.name == boneName) { hand = part; break; }
            }
            if (hand == null) return null;
            var pipe = hand.Find(name);
            if (pipe == null)
            {
                pipe = new GameObject(name).transform;
                pipe.SetParent(hand, false);
                pipe.SetLocalPositionAndRotation(at, turn);
                pipe.localScale = Vector3.one * Size;
                added = true;
            }
            var shape = pipe.GetComponent<MeshFilter>();
            if (shape == null) shape = pipe.gameObject.AddComponent<MeshFilter>();
            shape.sharedMesh = mesh;
            var paint = pipe.GetComponent<MeshRenderer>();
            if (paint == null) paint = pipe.gameObject.AddComponent<MeshRenderer>();
            paint.sharedMaterial = material;
            // Like the Knight's body: casts and takes shadows as it does.
            var body = knight.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (body != null)
            {
                paint.shadowCastingMode = body.shadowCastingMode;
                paint.receiveShadows = body.receiveShadows;
            }
            return pipe;
        }
    }
}
