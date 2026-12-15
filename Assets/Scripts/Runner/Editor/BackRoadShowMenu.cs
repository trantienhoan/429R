using Game.Runner;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Runner > Back Road Sparkles, Fireworks And Milestones (user picks R1 + R2, 2026-12-15).
    /// Re-runnable; prefab only, no scene. Fills Back Road Runner's "Sparkles, fireworks and milestones" slots on
    /// Rooftop_Base_Z: the sparkle material (Bonus Sky Star, the 12-09 mock-up's), the fireworks (Firework_Big, with its own
    /// bang) and their launch sound, the milestone sign's font (Socake) and its bell. The numbers (how many sparkles, how
    /// often a firework, every 100 m, 6 candies) are the script's and stay as they are on the prefab.
    /// Off: "Back Road Show Off" empties the slots (no sparkles, no fireworks, no milestones).
    /// </summary>
    public static class BackRoadShowMenu
    {
        private const string Tag = "[Back Road]";
        private const string RooftopPath = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const string SparklePath = "Assets/Data/Effects/Bonus Sky Star.mat";
        private const string FireworkPath = "Assets/Prefabs/Light/Firework_Big.prefab";
        private const string LaunchPath = "Assets/Audio/SFX/firework_launch.wav";
        private const string FontPath = "Assets/Fonts/socake/Socake SDF.asset";
        private const string BellPath = "Assets/Audio/SFX/Clear,_resonant_bell_1.wav";

        [MenuItem("Tools/429 Game/Runner/Back Road Sparkles, Fireworks And Milestones")]
        public static string Apply() => Fill(true);

        [MenuItem("Tools/429 Game/Runner/Back Road Show Off")]
        public static string Off() => Fill(false);

        [MenuItem("Tools/429 Game/Runner/Back Road Sparkles, Fireworks And Milestones", true)]
        [MenuItem("Tools/429 Game/Runner/Back Road Show Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static string Fill(bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var sparkle = AssetDatabase.LoadAssetAtPath<Material>(SparklePath);
            var firework = AssetDatabase.LoadAssetAtPath<GameObject>(FireworkPath);
            var launch = AssetDatabase.LoadAssetAtPath<AudioClip>(LaunchPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var bell = AssetDatabase.LoadAssetAtPath<AudioClip>(BellPath);
            if (on && (sparkle == null || firework == null))
                return Log($"missing {(sparkle == null ? SparklePath : FireworkPath)}: nothing changed.");

            var root = PrefabUtility.LoadPrefabContents(RooftopPath);
            try
            {
                var runner = root.GetComponent<BackRoadRunner>();
                if (runner == null) return Log("Rooftop_Base_Z has no Back Road Runner: nothing changed.");
                var so = new SerializedObject(runner);
                var milestones = so.FindProperty("milestoneEvery");
                if (milestones == null) return Log("Back Road Runner has no show slots (is the script up to date?): nothing changed.");
                so.FindProperty("sparkleMaterial").objectReferenceValue = on ? sparkle : null;
                so.FindProperty("fireworks").objectReferenceValue = on ? firework : null;
                so.FindProperty("fireworkSound").objectReferenceValue = on ? launch : null;
                so.FindProperty("milestoneFont").objectReferenceValue = on ? font : null;
                so.FindProperty("milestoneSound").objectReferenceValue = on ? bell : null;
                // Off: no milestones either (the sign and the shower); on: back to every 100 m if it was off.
                if (!on) milestones.intValue = 0;
                else if (milestones.intValue <= 0) milestones.intValue = 100;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, RooftopPath);
                return on
                    ? Log($"Rooftop_Base_Z: sparkles ({sparkle.name}, {so.FindProperty("sparklesPerSecond").floatValue:0}/s), " +
                          $"fireworks ({firework.name} every {so.FindProperty("fireworkEvery").vector2Value.x:0}-{so.FindProperty("fireworkEvery").vector2Value.y:0} s), " +
                          $"milestones every {milestones.intValue} m with {so.FindProperty("milestoneCandies").intValue} candies " +
                          $"(font {(font != null ? font.name : "default")}, sound {(bell != null ? bell.name : "none")}). No scene change.")
                    : Log("Rooftop_Base_Z: no sparkles, no fireworks, no milestones. No scene change.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static string Log(string message)
        {
            string s = $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
