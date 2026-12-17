using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Makes (or updates) Resources/Rare Bugs, the rare bugs' settings (user, 2026-12-17: "a rare version of them,
    /// scarier, faster, more unpredictable, sometime spawns from normal bugs"): the numbers for spiders, cockroaches and
    /// bees, the spider mini boss's Pounce for the rare spiders, the molt's smoke, the aura and the candies. Re-runnable:
    /// numbers already in the asset are kept; only the links are filled in again.
    /// Tools > 429 Game > Enemies > Set Up Rare Bugs.
    /// </summary>
    public static class RareBugsSetupMenu
    {
        private const string AssetPath = "Assets/Resources/" + RareBugs.ResourceName + ".asset";
        private const string BugFolder = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private const string AuraPath = "Assets/Prefabs/Effects/Chaos_Aura.prefab";
        private const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Purple.prefab";
        private const string BurstPath = "Assets/Prefabs/Story/Smoke_Bomb_Black.prefab";
        // The secret room's Giant Spider drops 3 candies: the rare bugs drop from the same list.
        private const string CandiesFrom = BugFolder + "Spider_Giant.prefab";

        [MenuItem("Tools/429 Game/Enemies/Set Up Rare Bugs")]
        public static void SetUp()
        {
            Debug.Log(Apply());
        }

        /// <summary>Does it; returns what it did, for the Console.</summary>
        public static string Apply()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RareBugs>(AssetPath);
            bool made = settings == null;
            if (made)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                settings = ScriptableObject.CreateInstance<RareBugs>();
                settings.kinds = new[] { Spider(), Cockroach(), Bee() };
                AssetDatabase.CreateAsset(settings, AssetPath);
            }

            settings.aura = AssetDatabase.LoadAssetAtPath<GameObject>(AuraPath);
            settings.moltPuff = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
            settings.moltBurst = AssetDatabase.LoadAssetAtPath<GameObject>(BurstPath);

            // The candies: the Giant Spider's list.
            int candies = 0;
            var giant = AssetDatabase.LoadAssetAtPath<GameObject>(CandiesFrom);
            var drops = giant != null ? giant.GetComponent<CandiesOnDeath>() : null;
            if (drops != null)
            {
                var list = new SerializedObject(drops).FindProperty("candies");
                settings.candies = new GameObject[list.arraySize];
                for (int i = 0; i < list.arraySize; i++) settings.candies[i] = list.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                candies = settings.candies.Length;
            }

            // The rare spiders' extra attack: the spider mini boss's Pounce (its animation, timing and sound), shorter.
            string pounce = "kept";
            var spider = settings.For("Spider");
            if (spider != null && (spider.extraAttack == null || spider.extraAttack.weight <= 0f || string.IsNullOrEmpty(spider.extraAttack.animation)))
            {
                var boss = AssetDatabase.LoadAssetAtPath<GameObject>(BugFolder + "Spider_Boss.prefab");
                var brain = boss != null ? boss.GetComponent<SpiderBrain>() : null;
                var move = brain != null ? brain.CopyAttack("Pounce") : null;
                if (move != null)
                {
                    move.name = "Rare Pounce";
                    move.weight = 1.5f;
                    move.minDistance = 1.2f;
                    move.maxDistance = 3f;
                    move.lunge = 2.6f;
                    move.unstoppable = false;
                    spider.extraAttack = move;
                    pounce = $"copied ({move.animation})";
                }
                else pounce = "MISSING (no Pounce on Spider_Boss)";
            }

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return $"[Rare Bugs] {(made ? "made" : "updated")} {AssetPath}: chance {settings.chance:0.###}, at most {settings.maxAtOnce} at once, " +
                   $"from level {settings.fromLevel}, {settings.kinds.Length} kinds, aura {(settings.aura != null ? "set" : "MISSING")}, " +
                   $"molt puff {(settings.moltPuff != null ? "set" : "MISSING")}, burst {(settings.moltBurst != null ? "set" : "MISSING")}, " +
                   $"{candies} candies, spider pounce {pounce}.";
        }

        private static RareBugs.Kind Spider()
        {
            return new RareBugs.Kind
            {
                kindTag = "Spider",
                attackRangeTimes = 2f,
                webs = true,
                webFan = 3,
                webFanAngle = 12f,
            };
        }

        private static RareBugs.Kind Cockroach()
        {
            return new RareBugs.Kind
            {
                kindTag = "Cockroach",
                speedTimes = 1.3f,
                jinkEvery = new Vector2(1f, 2.4f),
                leapTimes = 1.6f,
                leapWeightTimes = 2.5f,
                attackRangeTimes = 1.8f,
                webs = false,
                webFan = 1,
            };
        }

        private static RareBugs.Kind Bee()
        {
            return new RareBugs.Kind
            {
                kindTag = "Bee",
                healthTimes = 1.5f,
                speedTimes = 1.3f,
                restTimes = 0.6f,
                windUpTimes = new Vector2(0.6f, 1.2f),
                damageTimes = 1.25f,
                jinkEvery = Vector2.zero,
                leapWeightTimes = 1f,
                attackRangeTimes = 1f,
                webCooldownTimes = 0.5f,
                webSpeedTimes = 1.3f,
                webRangeTimes = 1.2f,
                webFan = 2,
                webFanAngle = 9f,
            };
        }

        // ---- Testing (Play mode) ----

        [MenuItem("Tools/429 Game/Enemies/Rare Bugs: Molt The Nearest Bug (Play mode)")]
        public static void MoltNearest()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Rare Bugs] Play mode only.");
                return;
            }
            var eyes = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            // The nearest one that can turn rare.
            var bugs = new System.Collections.Generic.List<SpiderBrain>();
            foreach (var bug in SpiderBrain.All)
            {
                if (bug != null && !bug.IsRare && bug.isActiveAndEnabled) bugs.Add(bug);
            }
            bugs.Sort((a, b) => (a.transform.position - eyes).sqrMagnitude.CompareTo((b.transform.position - eyes).sqrMagnitude));
            SpiderBrain best = null;
            foreach (var bug in bugs)
            {
                if (!bug.MoltNow()) continue;
                best = bug;
                break;
            }
            Debug.Log(best != null ? $"[Rare Bugs] {best.name} molts now." : "[Rare Bugs] no bug here can turn rare.");
        }

        [MenuItem("Tools/429 Game/Enemies/Rare Bugs: Next Bug Is Rare (Play mode)")]
        public static void NextIsRare()
        {
            SpiderBrain.ForceNextRare = true;
            Debug.Log("[Rare Bugs] the next bug that comes out turns rare.");
        }
    }
}
