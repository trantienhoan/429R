using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > Bug Bite Damage (Roaches And Bees Hurt More). The user, 2026-12-04: "since our
    /// player's stats increase in game, the cockroaches and bees should do bigger damage than spiders". The run meets
    /// spiders first (bedrooms), cockroaches next (living room), bees last (rooftop), with more candy Toughness and health
    /// each time. Sets each size's Damage Times and Toughness Pierce (Spider Brain, Size) on the three bug base prefabs;
    /// their variants (Small, Normal, Boss, PumpkinButt, Giant, Tree) inherit them, and any override of these two on a
    /// variant is taken off. Re-runnable.
    /// - Spiders: x1, Toughness as usual (bites 6-9 before Toughness).
    /// - Cockroaches: x1.5 and half of Toughness gets through (9-14); the roach mini bosses x1.2 (bites 30-60).
    /// - Bees: x1.5 and a quarter of Toughness gets through (9-14); the bee mini bosses x1.4 (stings 35-70 + poison).
    /// The mini bosses get no Toughness Pierce (not asked). Kamikaze blasts, Bull Charge and Ticking Bomb are unchanged.
    /// </summary>
    public static class BugBiteDamageMenu
    {
        private const string Folder = "Assets/Prefabs/Enemies/Enemies_Smarter/";

        private struct Plan
        {
            public string prefab;
            public float smallTimes, normalTimes, bossTimes;
            public float smallPierce, normalPierce, bossPierce;
        }

        private static readonly Plan[] Plans =
        {
            new Plan { prefab = "Spider_Smarter", smallTimes = 1f, normalTimes = 1f, bossTimes = 1f },
            new Plan { prefab = "Cockroach_Smarter", smallTimes = 1.5f, normalTimes = 1.5f, bossTimes = 1.2f, smallPierce = 0.5f, normalPierce = 0.5f },
            new Plan { prefab = "Bee_Smarter", smallTimes = 1.5f, normalTimes = 1.5f, bossTimes = 1.4f, smallPierce = 0.25f, normalPierce = 0.25f },
        };

        private static readonly string[] Sizes = { "small", "normal", "boss" };

        [MenuItem("Tools/429 Game/Enemies/Bug Bite Damage (Roaches And Bees Hurt More)")]
        public static void Apply()
        {
            var notes = new List<string>();
            var bases = new List<GameObject>();
            foreach (var plan in Plans)
            {
                string path = Folder + plan.prefab + ".prefab";
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null || asset.GetComponent<Game.Enemies.SpiderBrain>() == null)
                {
                    Debug.LogError($"[Bug Bite Damage] {path} missing or without a Spider Brain: nothing changed.");
                    return;
                }
                bases.Add(asset);
            }

            for (int i = 0; i < Plans.Length; i++)
            {
                var plan = Plans[i];
                string path = Folder + plan.prefab + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var so = new SerializedObject(root.GetComponent<Game.Enemies.SpiderBrain>());
                    float[] times = { plan.smallTimes, plan.normalTimes, plan.bossTimes };
                    float[] pierce = { plan.smallPierce, plan.normalPierce, plan.bossPierce };
                    for (int s = 0; s < Sizes.Length; s++)
                    {
                        var size = so.FindProperty(Sizes[s]);
                        var t = size.FindPropertyRelative("damageTimes");
                        var p = size.FindPropertyRelative("toughnessPierce");
                        notes.Add($"{plan.prefab} {Sizes[s]}: Damage Times {t.floatValue:0.##} -> {times[s]:0.##}, Toughness Pierce {p.floatValue:0.##} -> {pierce[s]:0.##}");
                        t.floatValue = times[s];
                        p.floatValue = pierce[s];
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            // Variants keep the bases' numbers: take off any override of the two on them.
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Plans.Any(p => path == Folder + p.prefab + ".prefab")) continue;
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null || PrefabUtility.GetPrefabAssetType(asset) != PrefabAssetType.Variant) continue;
                var brain = asset.GetComponent<Game.Enemies.SpiderBrain>();
                if (brain == null) continue;
                var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(brain);
                if (source == null || !bases.Contains(source.gameObject)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var rootBrain = root.GetComponent<Game.Enemies.SpiderBrain>();
                    var so = new SerializedObject(rootBrain);
                    bool changed = false;
                    foreach (var size in Sizes)
                    {
                        foreach (var field in new[] { "damageTimes", "toughnessPierce" })
                        {
                            var prop = so.FindProperty(size).FindPropertyRelative(field);
                            if (!prop.prefabOverride) continue;
                            PrefabUtility.RevertPropertyOverride(prop, InteractionMode.AutomatedAction);
                            notes.Add($"{asset.name} {size}.{field}: its own value taken off (now the base's)");
                            changed = true;
                        }
                    }
                    if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Bug Bite Damage] Done.\n" + string.Join("\n", notes));
        }

        [MenuItem("Tools/429 Game/Enemies/Bug Bite Damage (Roaches And Bees Hurt More)", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
