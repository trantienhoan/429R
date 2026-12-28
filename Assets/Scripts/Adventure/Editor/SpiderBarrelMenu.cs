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
    /// Spider Barrels. Set Up fills what's empty and leaves every number the user changed; On and Off are the switch; Force
    /// The Next Room (in Play, Editor only) gives the next Bedroom or Living Room the layout that may have one, and one in it.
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

        [MenuItem(Root + "Force The Next Room (Play Mode)", false, 63)]
        public static void Force()
        {
            SpiderBarrelDirector.ForceNext = true;
            Debug.Log(Tag + "the next Bedroom or Living Room has one (the first room of a run never does).");
        }

        [MenuItem(Root + "Force The Next Room (Play Mode)", true)]
        private static bool CanForce() => Application.isPlaying;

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
