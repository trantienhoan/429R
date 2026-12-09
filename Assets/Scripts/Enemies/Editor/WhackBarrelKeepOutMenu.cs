using System.Collections.Generic;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Whack > Barrels Keep Bugs Out (user 2026-12-09: "I saw Fat Snowball walk through the whack pumpkin
    /// barrel, fix that also"). The whack barrels (Prefabs/BedRoom/Wood_Barrel_1-8, made by the rooftop's
    /// Wood_Barrel_Random_Pos) had a NavMesh Obstacle that only steers walkers that steer round things, and the fat
    /// snowball (Fat_Pumpkin_Enemy) doesn't: it walked its path straight through. Now each barrel has a NavMesh Keep Out:
    /// a round hole cut out of the enemies' NavMesh round it, so every walker paths round it.
    /// Radius 0.45 m: the barrel is 0.86 m across; with the NavMesh's 0.5 m a walker's middle stays 0.95 m from the
    /// barrel's. Whack 7's barrels stand 2.15 m apart round the player, so 0.25 m of way in is left between two holes;
    /// past 0.5 the ring would close and the bugs couldn't reach the player.
    /// Re-runnable (sets the radius again); "Back As Before" takes it off. Prefabs only, no scene change.
    /// </summary>
    public static class WhackBarrelKeepOutMenu
    {
        private const string Tag = "[Barrels Keep Bugs Out]";
        private const string PathFormat = "Assets/Prefabs/BedRoom/Wood_Barrel_{0}.prefab";
        private const float Radius = 0.45f;

        [MenuItem("Tools/429 Game/Whack/Barrels Keep Bugs Out")]
        private static void Menu() => Run(false);

        [MenuItem("Tools/429 Game/Whack/Barrels Keep Bugs Out: Back As Before")]
        private static void UndoMenu() => Run(true);

        [MenuItem("Tools/429 Game/Whack/Barrels Keep Bugs Out", true)]
        [MenuItem("Tools/429 Game/Whack/Barrels Keep Bugs Out: Back As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Run(bool undo)
        {
            var notes = new List<string>();
            for (int i = 1; i <= 8; i++)
            {
                string path = string.Format(PathFormat, i);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    notes.Add($"no Wood_Barrel_{i}");
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var keep = root.GetComponent<NavMeshKeepOut>();
                    if (undo)
                    {
                        if (keep == null) continue;
                        Object.DestroyImmediate(keep, true);
                    }
                    else
                    {
                        if (keep == null) keep = root.AddComponent<NavMeshKeepOut>();
                        var so = new SerializedObject(keep);
                        so.FindProperty("radius").floatValue = Radius;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    notes.Add($"Wood_Barrel_{i}");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            string text = undo
                ? $"{Tag} took the Keep Out off: {string.Join(", ", notes)}"
                : $"{Tag} NavMesh Keep Out (radius {Radius} m) on {string.Join(", ", notes)}";
            Debug.Log(text);
            return text;
        }
    }
}
