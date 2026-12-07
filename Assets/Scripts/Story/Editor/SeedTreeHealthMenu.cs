using Game.Story;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Story > Pumpkin Tree: Health From Seed Pieces (user 2026-12-03: "for each extra seed +20% more
    /// health for the Tree"). Adds SeedTreeHealth to the Pumpkin_Tree prefab. Re-runnable (an existing one keeps its
    /// numbers).
    /// </summary>
    public static class SeedTreeHealthMenu
    {
        private const string TreePath = "Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab";

        [MenuItem("Tools/429 Game/Story/Pumpkin Tree: Health From Seed Pieces")]
        public static void Apply()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TreePath) == null)
            {
                Debug.LogError("[Seed Tree Health] No " + TreePath + ": nothing changed.");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(TreePath);
            bool added = root.GetComponent<SeedTreeHealth>() == null;
            if (added) root.AddComponent<SeedTreeHealth>();
            if (added) PrefabUtility.SaveAsPrefabAsset(root, TreePath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[Seed Tree Health] Pumpkin_Tree " + (added ? "got" : "already has") + " Seed Tree Health (5 pieces = 100%, +-20% a piece, at least 20%).");
        }

        [MenuItem("Tools/429 Game/Story/Pumpkin Tree: Health From Seed Pieces", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
