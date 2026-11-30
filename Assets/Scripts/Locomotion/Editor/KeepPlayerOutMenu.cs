using Game.Locomotion;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Whack > Barrels Keep The Player Out (user 2026-11-29: "make the wood barrel in whack pumkin 6 7
    /// cannot be walk through"): adds Keep Player Out to the whack barrels (Prefabs/BedRoom/Wood_Barrel_1-8, the ones the
    /// rooftop's Wood_Barrel_Random_Pos make), so a real step in the headset can't take the player into a barrel either.
    /// Re-runnable; "Back As Before" takes it off. Prefabs only, no scene change.
    /// </summary>
    public static class KeepPlayerOutMenu
    {
        private const string Tag = "[Barrels Keep Out]";
        private const string PathFormat = "Assets/Prefabs/BedRoom/Wood_Barrel_{0}.prefab";

        [MenuItem("Tools/429 Game/Whack/Barrels Keep The Player Out")]
        public static void Run() => Apply(false);

        [MenuItem("Tools/429 Game/Whack/Barrels Keep The Player Out: Back As Before")]
        public static void Undo() => Apply(true);

        [MenuItem("Tools/429 Game/Whack/Barrels Keep The Player Out", true)]
        [MenuItem("Tools/429 Game/Whack/Barrels Keep The Player Out: Back As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Apply(bool undo)
        {
            int changed = 0, missing = 0;
            for (int i = 1; i <= 8; i++)
            {
                string path = string.Format(PathFormat, i);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    missing++;
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var keep = root.GetComponent<KeepPlayerOut>();
                    if (undo && keep != null)
                    {
                        Object.DestroyImmediate(keep, true);
                        changed++;
                    }
                    else if (!undo && keep == null && root.GetComponent<BoxCollider>() != null)
                    {
                        root.AddComponent<KeepPlayerOut>();
                        changed++;
                    }
                    else continue;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log($"{Tag} {(undo ? "taken off" : "added to")} {changed} barrels{(missing > 0 ? $", {missing} not found" : "")}.");
        }
    }
}
