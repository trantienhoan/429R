using System.Collections.Generic;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Makes Resources/Adventure Spiders and Bees, the early rooms' spiders and the Living Room's barrel bees with some
    /// character (user, 2026-12-24, docs/429-Spider-and-Bee.md). Re-runnable: an asset that's there keeps its numbers and
    /// switches; only a missing prefab link is filled in again. It changes no prefab and no scene.
    /// Tools > 429 Game > Enemies > Set Up Adventure Spiders And Bees.
    /// </summary>
    public static class AdventureSpidersAndBeesSetupMenu
    {
        private const string AssetPath = "Assets/Resources/" + AdventureSpidersAndBees.ResourceName + ".asset";
        private const string BugFolder = "Assets/Prefabs/Enemies/Enemies_Smarter/";

        [MenuItem("Tools/429 Game/Enemies/Set Up Adventure Spiders And Bees")]
        public static void SetUp() => Debug.Log(Apply());

        /// <summary>Does it; returns what it did, for the Console.</summary>
        public static string Apply()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AdventureSpidersAndBees>(AssetPath);
            bool made = settings == null;
            if (made)
            {
                settings = ScriptableObject.CreateInstance<AdventureSpidersAndBees>();
                AssetDatabase.CreateAsset(settings, AssetPath);
            }
            settings.SpiderPrefabs = Fill(settings.SpiderPrefabs, "Spider_Small", "Spider_Normal", "Spider_Fat");
            settings.BeePrefabs = Fill(settings.BeePrefabs, "Bee_Small", "Bee_Normal");
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            return $"[Adventure Spiders and Bees] {(made ? "Made" : "Checked")} {AssetPath}: spiders {OnOff(settings.Spiders)} ({Names(settings.SpiderPrefabs)}), " +
                   $"bees {OnOff(settings.Bees)} ({Names(settings.BeePrefabs)}).";
        }

        // What's there stays; a prefab that's missing is added.
        private static GameObject[] Fill(GameObject[] there, params string[] names)
        {
            var list = new List<GameObject>();
            foreach (var prefab in there) if (prefab != null) list.Add(prefab);
            foreach (var name in names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BugFolder + name + ".prefab");
                if (prefab == null) Debug.LogWarning($"[Adventure Spiders and Bees] No {BugFolder}{name}.prefab.");
                else if (!list.Contains(prefab)) list.Add(prefab);
            }
            return list.ToArray();
        }

        private static string Names(GameObject[] prefabs) => string.Join(", ", System.Array.ConvertAll(prefabs, p => p != null ? p.name : "missing"));
        private static string OnOff(bool on) => on ? "ON" : "off";
    }
}
