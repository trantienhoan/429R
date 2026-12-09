using System.Linq;
using Game.Inventory;
using Game.Leveling;
using Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Runner > Back Road Speed Candies Only (user 2026-12-09: "only use the one that make Player move
    /// faster. So that when Player eat more candies = moving faster"). Re-runnable; prefab only, no scene:
    /// - Back Road Runner's Candies on Rooftop_Base_Z = the Move Speed candy's look only (Candy_4, from Candy Kinds; its
    ///   mesh and materials as they are). Same number of candies on the road as before, all that one.
    /// - the tutorial board's last line says candies make you faster (only if it is still the old line).
    /// Each candy picked makes the road carry the player faster (Back Road Runner: Carry Per Candy, Candy Carry Most).
    /// </summary>
    public static class BackRoadSpeedCandyMenu
    {
        private const string Tag = "[Back Road]";
        private const string RooftopPath = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const string OldLine = "Candies give points.";
        private const string NewLine = "Candies make you faster and give points.";

        /// <summary>The Candy_N that gives Move Speed (Candy Kinds).</summary>
        public static int SpeedCandy => CandyKinds.Numbers.FirstOrDefault(n => CandyKinds.StatOf(n) == Stat.MoveSpeed);

        [MenuItem("Tools/429 Game/Runner/Back Road Speed Candies Only")]
        public static string Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            int number = SpeedCandy;
            var candy = AssetDatabase.LoadAssetAtPath<GameObject>(CandyKinds.PathOf(number));
            if (candy == null || !candy.TryGetComponent(out MeshFilter mf) || !candy.TryGetComponent(out MeshRenderer mr) || mf.sharedMesh == null)
                return Log($"no look on {CandyKinds.PathOf(number)}: nothing changed.");

            var root = PrefabUtility.LoadPrefabContents(RooftopPath);
            try
            {
                var runner = root.GetComponent<BackRoadRunner>();
                if (runner == null) return Log("Rooftop_Base_Z has no Back Road Runner: nothing changed.");
                var so = new SerializedObject(runner);
                var looks = so.FindProperty("candies");
                int had = looks.arraySize;
                looks.arraySize = 1;
                var e = looks.GetArrayElementAtIndex(0);
                e.FindPropertyRelative("mesh").objectReferenceValue = mf.sharedMesh;
                var mats = e.FindPropertyRelative("materials");
                mats.arraySize = mr.sharedMaterials.Length;
                for (int k = 0; k < mr.sharedMaterials.Length; k++) mats.GetArrayElementAtIndex(k).objectReferenceValue = mr.sharedMaterials[k];
                var body = so.FindProperty("boardBody");
                bool board = body != null && body.stringValue.Contains(OldLine);
                if (board) body.stringValue = body.stringValue.Replace(OldLine, NewLine);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, RooftopPath);
                float per = so.FindProperty("carryPerCandy").floatValue, most = so.FindProperty("candyCarryMost").floatValue;
                return Log($"Rooftop_Base_Z: road candies {had} looks -> 1 (Candy_{number}, Move Speed: {mf.sharedMesh.name}). " +
                           $"Board line {(board ? "updated" : "left as it is")}. Each candy picked: road carry +{per} m/s, at most +{most} m/s " +
                           $"({Mathf.CeilToInt(most / Mathf.Max(0.001f, per))} candies). No scene change.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Tools/429 Game/Runner/Back Road Speed Candies Only", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static string Log(string message)
        {
            string s = $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
