using System.Collections.Generic;
using System.Linq;
using Game.Adventure;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Spider Barrels (plan/game/429-Spider-Barrels.md, 2026-12-26) in Adventure Settings: Tools > 429 Game > Adventure >
    /// Spider Barrels. Set Up fills what's empty and leaves every number the user changed; On and Off are the switch. Packs
    /// (plan/game/429-Spider-Barrel-Packs.md, 2026-12-28): always in twos and threes, or single ones as before. Force ... (in
    /// Play, Editor only) gives the next room with a corner its layout and that pack; every safety check stays.
    /// </summary>
    public static class SpiderBarrelMenu
    {
        private const string Root = "Tools/429 Game/Adventure/Spider Barrels/", Tag = "[Spider Barrel] ";
        private const string Barrel = "Assets/Prefabs/BedRoom/Wood_Barrel.prefab", Spider = "Assets/Prefabs/Enemies/Enemies_Smarter/Spider_Normal.prefab";

        [MenuItem(Root + "Set Up", false, 60)]
        public static void SetUpMenu() => Debug.Log(Tag + SetUp());

        [MenuItem(Root + "On", false, 61)]
        public static void On() => Debug.Log(Tag + Switch(true));

        [MenuItem(Root + "Off", false, 62)]
        public static void Off() => Debug.Log(Tag + Switch(false));

        [MenuItem(Root + "On or Off: Packs (off: single ones, as before)", false, 64)]
        public static void PacksOnOff()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AdventureMenu.AssetPath);
            if (settings == null) return;
            settings.spiderBarrels.packs.on = !settings.spiderBarrels.packs.on;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            Debug.Log(Tag + (settings.spiderBarrels.packs.on ? "packs: always two or three." : "single ones, as before."));
        }

        [MenuItem(Root + "Force Pair (Play Mode)", false, 80)]
        public static void ForcePair() => Force(SpiderBarrelDirector.Pack.Pair, "two with a spider");
        [MenuItem(Root + "Force Trio (Play Mode)", false, 81)]
        public static void ForceTrio() => Force(SpiderBarrelDirector.Pack.Trio, "three with a spider, or two where a third has no way out");
        [MenuItem(Root + "Decoration Only (Play Mode)", false, 82)]
        public static void ForceNone() => Force(SpiderBarrelDirector.Pack.Ordinary, "barrels and no spider");
        [MenuItem(Root + "Show Corner Candidates (Play Mode)", false, 83)]
        public static void ShowCorners()
        {
            SpiderBarrelDirector.ShowCorners = !SpiderBarrelDirector.ShowCorners;
            Debug.Log(Tag + (SpiderBarrelDirector.ShowCorners ? "the corners' places show in the Scene view (Gizmos on): green can be used, red says why not." : "the corners' places are hidden."));
        }

        [MenuItem(Root + "Force Pair (Play Mode)", true), MenuItem(Root + "Force Trio (Play Mode)", true), MenuItem(Root + "Decoration Only (Play Mode)", true), MenuItem(Root + "Show Corner Candidates (Play Mode)", true)]
        private static bool CanForce() => Application.isPlaying;

        private static void Force(SpiderBarrelDirector.Pack pack, string what)
        {
            SpiderBarrelDirector.ForcePack = pack;
            Debug.Log(Tag + $"the next room with a corner ({string.Join(", ", SpiderBarrelDirector.Rooms)}): {what}.");
        }

        [MenuItem(Root + "Check 1000 Seeds", false, 100)]
        public static void CheckSeedsMenu() => Debug.Log(Tag + CheckSeeds(1000));

        /// <summary>What so many runs roll in every corner, before and after a win (how hard the run is plays no part in it), and whether asking twice gives the same.</summary>
        public static string CheckSeeds(int seeds)
        {
            var settings = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AdventureMenu.AssetPath);
            if (settings == null) return "no " + AdventureMenu.AssetPath + ".";
            var packs = settings.spiderBarrels.packs;
            var lines = new List<string>();
            foreach (var corner in packs.corners)
                foreach (bool won in new[] { false, true })
                {
                    var count = new int[4];
                    int changed = 0;
                    string room = corner.variant.Substring(0, corner.variant.IndexOf('.'));
                    for (int seed = 1; seed <= seeds; seed++)
                    {
                        var pack = SpiderBarrelDirector.RollPack(seed, room, corner.variant, won, packs);
                        count[(int)pack]++;
                        if (SpiderBarrelDirector.RollPack(seed, room, corner.variant, won, packs) != pack) changed++;
                    }
                    lines.Add($"{corner.variant}{(corner.on ? "" : " (off)")}, {(won ? "after a win" : "no win yet")}: ordinary {count[1] * 100f / seeds:F1}%, pair {count[2] * 100f / seeds:F1}%, trio {count[3] * 100f / seeds:F1}%, with a spider {(count[2] + count[3]) * 100f / seeds:F1}%, not the same twice {changed}");
                }
            return $"{seeds} seeds:\n{string.Join("\n", lines)}";
        }

        // (Places in the room's set, 2026-12-28. The one that runs first comes first.)
        private static AdventureSettings.BarrelCorner[] Corners() => new[]
        {
            new AdventureSettings.BarrelCorner
            {
                name = "Living Room's own barrels", on = true, variant = "living.stuffs", roomsOwn = true, searchState = "LR - Stuffs", fightState = "Enemy2 - Wait",
                // (The other front one carries a box. So one of the two under the top barrel comes out to the front, and the top one
                // stands on the one that's left: the same five, and nothing leans on a barrel that runs.)
                places = new[] { new Vector3(-2.92f, 0f, 2.96f), new Vector3(-2.06f, 0f, 3.35f) },
                moves = new[]
                {
                    new AdventureSettings.BarrelMove { from = new Vector3(-2.98f, 0f, 3.75f), to = new Vector3(-2.06f, 0f, 3.35f) },
                    new AdventureSettings.BarrelMove { from = new Vector3(-3.39f, 1.35f, 3.72f), to = new Vector3(-3.78f, 0.75f, 3.69f) },
                },
            },
            new AdventureSettings.BarrelCorner
            {
                name = "Bedroom corner", on = true, variant = "bedroom.stuffs", turn = 7f, searchState = "BR_Stuffs", fightState = "Enemy1 - Wait",
                // (The front one stands between the other two: at (-2.75, 2.10) the broom is in its way.)
                places = new[] { new Vector3(-2.32f, 0f, 2.14f), new Vector3(-1.90f, 0f, 2.95f), new Vector3(-2.75f, 0f, 2.95f) },
            },
            // (Not tried out in their rooms yet: off.)
            new AdventureSettings.BarrelCorner
            {
                name = "Storage corner", variant = "storage.classic", turn = 7f, notFirstRun = true, searchState = "Mini Stuffs", fightState = "Mini Enemy",
                places = new[] { new Vector3(-3.00f, 0f, 2.15f), new Vector3(-2.15f, 0f, 3.00f), new Vector3(-3.00f, 0f, 3.00f) },
            },
            new AdventureSettings.BarrelCorner
            {
                name = "Playroom corner", variant = "playroom.jenga", turn = 7f, searchState = "Jenga Tower", fightState = "Enemy 3 Stuffs",
                places = new[] { new Vector3(-3.80f, 0f, -2.45f), new Vector3(-2.95f, 0f, -3.30f), new Vector3(-3.80f, 0f, -3.30f) },
            },
        };

        public static string SetUp()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AdventureMenu.AssetPath);
            if (settings == null) return "no " + AdventureMenu.AssetPath + ".";
            var set = settings.spiderBarrels;
            var report = new List<string>();
            if (set.prefabs.Length == 0 || set.prefabs.All(p => p == null)) set.prefabs = new[] { Load<GameObject>(Barrel, report) };
            if (set.spider == null) set.spider = Load<GameObject>(Spider, report);
            if (set.knock == null) set.knock = Load<AudioClip>("Assets/Audio/SFX/wood_get_hit_1.wav", report);
            if (set.patter == null && BugSoundSettings.Instance != null && BugSoundSettings.Instance.WalkLoops.Length > 0) set.patter = BugSoundSettings.Instance.WalkLoops[0];
            if (set.puff == null) set.puff = Load<GameObject>("Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab", report);
            // The Bedroom has no barrel of its own: one stands here on the runs that picked it (Living Room: its own five).
            if (set.spots.Length == 0) set.spots = new[] { new AdventureSettings.BarrelSpot { variant = "bedroom.stuffs", at = new Vector3(-2.75f, 0f, 2.95f), turn = 20f } };
            if (set.packs.corners.Length == 0) set.packs.corners = Corners();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            return $"set up ({(set.on ? "on" : "off")}): {string.Join(", ", set.variants)}, {set.chance:P0} a room, at most {set.mostPerRun} a run. {string.Join(" ", report)}";
        }

        public static string Switch(bool on)
        {
            var settings = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AdventureMenu.AssetPath);
            if (settings == null) return "no " + AdventureMenu.AssetPath + ".";
            settings.spiderBarrels.on = on;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            return on ? "on." : "off: every barrel is only a barrel.";
        }

        private static T Load<T>(string path, List<string> report) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            report.Add(asset != null ? asset.name + "." : "MISSING " + path + ".");
            return asset;
        }
    }
}
