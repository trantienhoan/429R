using System.Text;
using Game.Story;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Story > Pumpkin Tree: Leaves From Seed Pieces (user 2026-12-07: "the more pieces of the seed to
    /// create the Tree, the more leaf the tree has"; rule C: +-40% of the model's leaves a piece from 5; with it the
    /// health rule's -20% a missing piece). Re-runnable:
    /// 1. turns Read/Write on for the tree's model (Pumpkin_Tree.fbx), which SeedTreeLeaves needs to copy leaves;
    /// 2. adds SeedTreeLeaves (and SeedTreeHealth, if missing) to the Pumpkin_Tree prefab; ones already there keep their
    ///    numbers;
    /// 3. writes the leaves and health for 1-9 pieces to the Console.
    /// </summary>
    public static class SeedTreeLeavesMenu
    {
        private const string TreePath = "Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab";

        [MenuItem("Tools/429 Game/Story/Pumpkin Tree: Leaves From Seed Pieces")]
        public static void Apply()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TreePath) == null)
            {
                Debug.LogError("[Seed Tree Leaves] No " + TreePath + ": nothing changed.");
                return;
            }

            // 1. The model must be readable.
            var root = PrefabUtility.LoadPrefabContents(TreePath);
            string modelPath = null;
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh != null && SeedTreeLeaves.LeafSubmesh(r) >= 0) { modelPath = AssetDatabase.GetAssetPath(r.sharedMesh); break; }
            PrefabUtility.UnloadPrefabContents(root);
            if (string.IsNullOrEmpty(modelPath) || !(AssetImporter.GetAtPath(modelPath) is ModelImporter importer))
            {
                Debug.LogError("[Seed Tree Leaves] Pumpkin_Tree has no skinned mesh with a leaves material from a model: nothing changed.");
                return;
            }
            bool madeReadable = !importer.isReadable;
            if (madeReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            // 2. The components.
            root = PrefabUtility.LoadPrefabContents(TreePath);
            bool addedLeaves = root.GetComponent<SeedTreeLeaves>() == null;
            bool addedHealth = root.GetComponent<SeedTreeHealth>() == null;
            if (addedHealth) root.AddComponent<SeedTreeHealth>();
            if (addedLeaves) root.AddComponent<SeedTreeLeaves>();
            if (addedLeaves || addedHealth) PrefabUtility.SaveAsPrefabAsset(root, TreePath);

            // 3. The numbers.
            var leaves = root.GetComponent<SeedTreeLeaves>();
            var health = root.GetComponent<SeedTreeHealth>();
            float own = -1f;
            foreach (var fsm in root.GetComponents<PlayMakerFSM>())
                if (fsm.FsmName == "Health") { var h = fsm.FsmVariables.FindFsmFloat("health"); if (h != null) own = h.Value; }
            int model = -1;
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int sub = r.sharedMesh != null ? SeedTreeLeaves.LeafSubmesh(r) : -1;
                if (sub < 0) continue;
                var data = SeedTreeLeaves.Leaves.Of(r.sharedMesh, sub, true);
                if (data != null) model = data.Count;
                break;
            }
            var table = new StringBuilder();
            for (int p = 1; p <= 9; p++)
                table.Append($"\n  {p} pieces: {(model > 0 ? leaves.LeavesFor(p, model).ToString() : "?")} leaves, health {(own > 0f ? health.HealthFor(p, own).ToString() : "?")}");
            PrefabUtility.UnloadPrefabContents(root);

            Debug.Log("[Seed Tree Leaves] " + modelPath + (madeReadable ? ": Read/Write turned on" : ": Read/Write already on")
                      + "; Pumpkin_Tree " + (addedLeaves ? "got" : "already has") + " Seed Tree Leaves"
                      + (addedHealth ? " and got Seed Tree Health" : "") + ". The model has " + model + " leaves, health " + own + "." + table);
        }

        [MenuItem("Tools/429 Game/Story/Pumpkin Tree: Leaves From Seed Pieces", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
