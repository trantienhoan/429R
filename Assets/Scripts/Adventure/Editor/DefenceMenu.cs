using System.Collections.Generic;
using Game.Adventure;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The runs after a win, Defence I to III (plan/game/429-Defence-Rebalance.md, 2026-12-27): Tools > 429 Game > Adventure >
    /// Defence Rebalance. Set Up writes the levels' table into Assets/Resources/Protect The Green.asset the first time and turns
    /// it on; numbers the user changed stay. Each switch turns one part off: that part is then as it was before.
    /// </summary>
    public static class DefenceMenu
    {
        private const string Root = "Tools/429 Game/Adventure/Defence Rebalance/", Tag = "[Defence] ";
        private const string AssetPath = "Assets/Resources/" + ProtectSettings.ResourceName + ".asset";
        private const string Bug = "Assets/Prefabs/Enemies/Enemies_Smarter/Spider_Small.prefab";

        [MenuItem(Root + "Set Up", false, 70)]
        public static void SetUpMenu() => Debug.Log(Tag + SetUp());

        [MenuItem(Root + "On or Off: Enemies' Numbers", false, 81)]
        public static void Stats() => Flip("enemies' health, attacks and damage", d => d.stats = !d.stats);
        [MenuItem(Root + "On or Off: Enemies' Tactics", false, 82)]
        public static void Tactics() => Flip("enemies' tactics", d => d.tactics = !d.tactics);
        [MenuItem(Root + "On or Off: The Harder Rooms", false, 83)]
        public static void Rooms() => Flip("the harder rooms by the table", d => d.rooms = !d.rooms);
        [MenuItem(Root + "On or Off: The Last Boss", false, 84)]
        public static void Boss() => Flip("the last boss by the table (off: 5% health a level, one move more)", d => d.boss = !d.boss);
        [MenuItem(Root + "On or Off: The Rooms' Wraps", false, 85)]
        public static void Pay() => Flip("more Wraps for the rooms", d => d.pay = !d.pay);

        [MenuItem(Root + "All Of It On", false, 101)]
        public static void AllOn() => All(true);
        [MenuItem(Root + "All Of It Off", false, 102)]
        public static void AllOff() => All(false);

        private static ProtectSettings Load() => AssetDatabase.LoadAssetAtPath<ProtectSettings>(AssetPath);

        private static void All(bool on)
        {
            var set = Load();
            if (set == null) { Debug.LogWarning(Tag + "no " + AssetPath + "."); return; }
            Turn(set.defence, on);
            Keep(set);
            Debug.Log(Tag + (on ? "all of it: ON." : "all of it: OFF."));
        }

        private static void Turn(ProtectSettings.Defence d, bool on) => d.stats = d.tactics = d.rooms = d.boss = d.pay = on;

        private static void Flip(string what, System.Func<ProtectSettings.Defence, bool> change)
        {
            var set = Load();
            if (set == null) { Debug.LogWarning(Tag + "no " + AssetPath + "."); return; }
            bool now = change(set.defence);
            Keep(set);
            Debug.Log(Tag + what + (now ? ": ON." : ": OFF."));
        }

        private static void Keep(Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        /// <summary>The table, the first time (then all of it on), and the fat ones' bug.</summary>
        public static string SetUp()
        {
            var set = Load();
            if (set == null) return "no " + AssetPath + ": Protect The Green, Set Up first.";
            var report = new List<string>();
            var d = set.defence;
            if (d.levels == null || d.levels.Length < 4)
            {
                d.levels = new[]
                {
                    Row("Calm", 1f, 1f, 1f, 1f, 1f, 1f),
                    Row("Defence I", 1.1f, 1.1f, 1.05f, 1.15f, 1.15f, 1.15f, RoomPlan.Storage, RoomPlan.Playroom),
                    Row("Defence II", 1.15f, 1.2f, 1.1f, 1.25f, 1.3f, 1.3f, RoomPlan.Storage, RoomPlan.Living, RoomPlan.Playroom),
                    Row("Defence III", 1.2f, 1.3f, 1.15f, 1.4f, 1.5f, 1.5f, RoomPlan.Storage, RoomPlan.Bedroom, RoomPlan.Living, RoomPlan.Playroom),
                };
                Turn(d, true);
                report.Add("wrote the four levels and turned it on.");
            }
            if (d.fatBug == null)
            {
                d.fatBug = AssetDatabase.LoadAssetAtPath<GameObject>(Bug);
                report.Add(d.fatBug != null ? "the fat ones' bug." : "NO " + Bug + "!");
            }
            Keep(set);
            return $"set up (numbers {On(d.stats)}, tactics {On(d.tactics)}, rooms {On(d.rooms)}, boss {On(d.boss)}, Wraps {On(d.pay)}). " + string.Join(" ", report);
        }

        private static string On(bool on) => on ? "on" : "off";

        private static ProtectSettings.DefenceLevel Row(string name, float health, float often, float damage, float mini, float boss, float wraps, params string[] rooms) =>
            new() { name = name, enemyHealth = health, often = often, enemyDamage = damage, miniHealth = mini, bossHealth = boss, wraps = wraps, rooms = rooms };
    }
}
