using System.Collections.Generic;
using Game.Enemies;
using Game.Story;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Story > Ending: Set Up Fairy Ending (user 2026-11-30: "1st we need to improve health of
    /// Pumpkin_Tree +15%. Then I want to improve the ending with the Green Fairy. Make it simple, make it fun ... After the
    /// boss is beaten, I want to increase power of the next boss, bigger 10%, push power +15%, health +20%, the punch that
    /// hit Player will always spawn 1~5 random spiders or cockroaches"):
    /// - Assets/Resources/Story Ending Settings.asset (made if missing): the dust's material (Green Path Line), the spiral
    ///   sound, the chest's landing puff and thump, where still empty.
    /// - Assets/Resources/Boss Win Power.asset (made if missing): the punch bugs (Enemies_Smarter Spider_Small and
    ///   Cockroach_Small), where still empty.
    /// - Pumpkin_Tree's Health FSM health 300 -> 345 (+15%); any other value is left as it is (reported).
    /// Assets and the tree prefab only: no scene change. Running it again changes nothing. "Tree Health Back To 300" undoes
    /// the tree; the settings assets are harmless left in place.
    /// </summary>
    public static class StoryEndingSetupMenu
    {
        private const string Log = "[Story Ending Setup]";
        private const string EndingAsset = "Assets/Resources/Story Ending Settings.asset";
        private const string PowerAsset = "Assets/Resources/Boss Win Power.asset";
        private const string TreePath = "Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab";
        private const float TreeHealthBefore = 300f;
        private const float TreeHealthNow = 345f;

        [MenuItem("Tools/429 Game/Story/Ending: Set Up Fairy Ending")]
        public static void SetUp() => Debug.Log(Apply());

        [MenuItem("Tools/429 Game/Story/Ending: Tree Health Back To 300")]
        public static void TreeBack() => Debug.Log($"{Log} {SetTreeHealth(TreeHealthNow, TreeHealthBefore)}");

        [MenuItem("Tools/429 Game/Story/Ending: Set Up Fairy Ending", true)]
        [MenuItem("Tools/429 Game/Story/Ending: Tree Health Back To 300", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Log} Stop play mode first; nothing changed.";
            var done = new List<string>();

            var ending = LoadOrMake<StoryEndingSettings>(EndingAsset, done);
            var so = new SerializedObject(ending);
            Fill(so, "dustMaterial", "Assets/Data/Effects/Green Path Line.mat", done);
            Fill(so, "spiralSound", "Assets/Audio/SFX/A_magical_glowing.wav", done);
            Fill(so, "landPuff", "Assets/Lana Studio/Hyper Casual FX/Prefabs/Confetti/Smoke_Blast.prefab", done);
            Fill(so, "landSound", "Assets/Audio/SFX/chest_drop.wav", done);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ending);

            var power = LoadOrMake<BossWinPower>(PowerAsset, done);
            var ps = new SerializedObject(power);
            var bugs = ps.FindProperty("punchBugs");
            if (bugs != null && bugs.arraySize == 0)
            {
                var spider = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemies_Smarter/Spider_Small.prefab");
                var roach = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemies_Smarter/Cockroach_Small.prefab");
                var list = new List<GameObject>();
                if (spider != null) list.Add(spider);
                if (roach != null) list.Add(roach);
                bugs.arraySize = list.Count;
                for (int i = 0; i < list.Count; i++) bugs.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                done.Add($"Boss Win Power punch bugs: {string.Join(", ", list.ConvertAll(x => x.name))}");
            }
            ps.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(power);
            AssetDatabase.SaveAssets();

            done.Add(SetTreeHealth(TreeHealthBefore, TreeHealthNow));
            return $"{Log} Done: " + string.Join("; ", done) + ". No scene change.";
        }

        private static T LoadOrMake<T>(string path, List<string> done) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            done.Add($"made {path}");
            return asset;
        }

        // An object field set from this asset path, only while it's empty (the user's own picks stay).
        private static void Fill(SerializedObject so, string field, string assetPath, List<string> done)
        {
            var p = so.FindProperty(field);
            if (p == null || p.objectReferenceValue != null) return;
            var asset = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
            if (asset == null)
            {
                done.Add($"{field}: {assetPath} not found (left empty)");
                return;
            }
            p.objectReferenceValue = asset;
            done.Add($"{field} = {asset.name}");
        }

        // The tree's Health FSM 'health' From -> To (only from exactly From: running again never adds up).
        private static string SetTreeHealth(float from, float to)
        {
            var root = PrefabUtility.LoadPrefabContents(TreePath);
            try
            {
                foreach (var fsm in root.GetComponents<PlayMakerFSM>())
                {
                    if (fsm.FsmName != "Health") continue;
                    var so = new SerializedObject(fsm);
                    var floats = so.FindProperty("fsm.variables.floatVariables");
                    for (int i = 0; floats != null && i < floats.arraySize; i++)
                    {
                        var v = floats.GetArrayElementAtIndex(i);
                        if (v.FindPropertyRelative("name").stringValue != "health") continue;
                        var value = v.FindPropertyRelative("value");
                        if (Mathf.Approximately(value.floatValue, to)) return $"Pumpkin_Tree health already {to:0}";
                        if (!Mathf.Approximately(value.floatValue, from))
                            return $"Pumpkin_Tree health is {value.floatValue:0}, not {from:0}: left as it is";
                        value.floatValue = to;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        PrefabUtility.SaveAsPrefabAsset(root, TreePath);
                        return $"Pumpkin_Tree health {from:0} -> {to:0}";
                    }
                }
                return "Pumpkin_Tree has no Health FSM 'health' (nothing changed)";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
