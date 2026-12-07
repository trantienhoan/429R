using System.Collections.Generic;
using System.IO;
using Game.Story;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Story > Seed Pieces: Keep In Reach (user, 2026-12-07: "sometimes that thing gets stuck in the
    /// air and Player will have a hard time to get it down and take it"). Re-runnable; prefabs only (no scene, no FSM
    /// change). Puts Keep In Reach on every piece of the Seed and every seed chest in Prefabs/Items/Chest:
    /// - pieces (Seed_*, The_Seed, The_Boss_Seed): Rest Height 0.7 m, looked at in their middle;
    /// - chests (Treasure_Chest_and_Seed_*, Treasure_Chest_GAMEOVER): Rest Height 0 (their pivot is their bottom),
    ///   looked at 0.3 m up.
    /// One already there keeps its values (tune them on the prefab). The chests are variants of the chest model (FBX), so
    /// it is added on each of them; their own variants (PG_Treasure_Chest_*) get it from them. "... Keep In Reach Off"
    /// takes it off them all again.
    /// </summary>
    public static class KeepInReachMenu
    {
        private const string Dir = "Assets/Prefabs/Items/Chest";

        [MenuItem("Tools/429 Game/Story/Seed Pieces: Keep In Reach")]
        public static void SetUp() => Run(true);

        [MenuItem("Tools/429 Game/Story/Seed Pieces: Keep In Reach Off")]
        public static void Off() => Run(false);

        /// <summary>Piece, chest, or neither (by name).</summary>
        public static bool IsPiece(string name) => name.StartsWith("Seed_") || name == "The_Seed" || name == "The_Boss_Seed";
        public static bool IsChest(string name) => name.StartsWith("Treasure_Chest_and_Seed") || name == "Treasure_Chest_GAMEOVER";

        private static void Run(bool on)
        {
            var notes = new List<string>();
            int added = 0, kept = 0, removed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { Dir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var name = Path.GetFileNameWithoutExtension(path);
                bool piece = IsPiece(name), chest = IsChest(name);
                if (!piece && !chest) continue;
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) continue;
                if (asset.GetComponent<PlayMakerFSM>() == null)
                {
                    notes.Add(name + ": no FSM on its root, skipped");
                    continue;
                }
                // The chests are variants of the chest model (an FBX): it goes on each variant itself. One it gets from
                // a base prefab is left to that base.
                var had = asset.GetComponent<KeepInReach>();
                bool inherited = had != null && PrefabUtility.GetCorrespondingObjectFromSource(had) != null;
                if (on && had != null)
                {
                    kept++;
                    continue;
                }
                if (!on && (had == null || inherited)) continue;

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (on)
                    {
                        var keep = root.AddComponent<KeepInReach>();
                        var so = new SerializedObject(keep);
                        so.FindProperty("restHeight").floatValue = piece ? 0.7f : 0f;
                        so.FindProperty("probeUp").floatValue = piece ? 0f : 0.3f;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        added++;
                    }
                    else
                    {
                        Object.DestroyImmediate(root.GetComponent<KeepInReach>());
                        removed++;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log(on
                ? $"[Keep In Reach] Added to {added} prefabs, already on {kept}." + (notes.Count > 0 ? " " + string.Join(" | ", notes) : "")
                : $"[Keep In Reach] Taken off {removed} prefabs.");
        }
    }
}
