using System.Collections.Generic;
using Game.Adventure;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The Last Garden (plan/game/429-Last-Garden-Direction.md, 2026-12-28): Tools > 429 Game > Adventure > The Last Garden.
    /// Set Up makes its settings (Assets/Resources/The Last Garden.asset) and fills what's empty; every number the user
    /// changed stays. Each switch turns one part off; All Of It off is the rooftop from before. Nothing in a scene or a
    /// prefab is touched.
    /// </summary>
    public static class GardenMenu
    {
        private const string Root = "Tools/429 Game/Adventure/The Last Garden/", Tag = "[The Last Garden] ";
        private const string AssetPath = "Assets/Resources/" + GardenSettings.ResourceName + ".asset";
        private const string ShieldPath = "Assets/Materials/Leaf_Shield_Mat.mat";
        private const string Kit = "Assets/Prefabs/Bowling/Kit/", Smoke = "Assets/Prefabs/Effects/Smoke/", Sfx = "Assets/Audio/SFX/";

        [MenuItem(Root + "Set Up", false, 70)]
        public static void SetUpMenu() => Debug.Log(Tag + SetUp());

        [MenuItem(Root + "On or Off: All Of It", false, 81)]
        public static void All() => Flip("all of it", s => s.on = !s.on);
        [MenuItem(Root + "On or Off: Watering The Tree", false, 82)]
        public static void Water() => Flip("the warm bowls and watering the tree", s => s.water = !s.water);
        [MenuItem(Root + "On or Off: The Knight Stays On The Ground", false, 83)]
        public static void Grounded() => Flip("the Knight stays on the ground when the tree saves them", s => s.grounded = !s.grounded);
        [MenuItem(Root + "On or Off: The Last Gift", false, 84)]
        public static void Gift() => Flip("the tree's last fruits in the final arena", s => s.gift = !s.gift);

        [MenuItem(Root + "On or Off: The Tiny Bud (Christmas)", false, 85)]
        public static void Bud() => Flip("the tree's ball stays a tiny bud until the branches open", s => s.bud = !s.bud);

        [MenuItem(Root + "On or Off: The Leaf Shield", false, 86)]
        public static void Shield() => Flip("the tree's leaf shield over the Knight", s => s.shield = !s.shield);

        [MenuItem(Root + "On or Off: The Thieving Bee", false, 87)]
        public static void Thief() => Flip("the bee that steals a fruit", s => s.thief = !s.thief);

        [MenuItem(Root + "On or Off: The Web Spider", false, 88)]
        public static void Web() => Flip("the spider that webs a branch", s => s.webSpider = !s.webSpider);

        private static GardenSettings Load() => AssetDatabase.LoadAssetAtPath<GardenSettings>(AssetPath);

        private static void Flip(string what, System.Func<GardenSettings, bool> change)
        {
            var set = Load();
            if (set == null) { Debug.LogWarning(Tag + "no settings yet: Set Up first."); return; }
            bool now = change(set);
            Keep(set);
            Debug.Log(Tag + what + (now ? ": ON." : ": OFF.") + (set.on ? "" : " (All Of It is off.)"));
        }

        private static void Keep(Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        public static string SetUp()
        {
            var report = new List<string>();
            var set = Load();
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<GardenSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
                report.Add("made " + AssetPath + ".");
            }
            Fill(ref set.bowl, Kit + "SlimeBowl_Kit_Brazier.prefab", report);
            Fill(ref set.flame, Kit + "SlimeBowl_Kit_Flame.prefab", report);
            Fill(ref set.facets, "Assets/Themes/Christmas/Materials/Greenheart_Mat.mat", report);
            Fill(ref set.fruit, "Assets/Prefabs/Items/Breakable/Pumpkin_On_Tree.prefab", report);
            Fill(ref set.steam, Smoke + "Smoke_Flash_Small_Puff.prefab", report);
            Fill(ref set.splash, "Assets/Prefabs/Enemies/Hit_FX/Enemy_Hit_Splash.prefab", report);
            Fill(ref set.meltSound, Sfx + "bubble_pop_1.wav", report);
            Fill(ref set.splashSound, Sfx + "Slime_Splat_Cartoon.wav", report);
            Fill(ref set.shieldHitSound, Sfx + "glass_hit_1.wav", report);
            Fill(ref set.shieldBreakSound, Sfx + "glass_break_1.wav", report);
            Fill(ref set.thiefBee, "Assets/Prefabs/Enemies/Enemies_Smarter/Bee_Small.prefab", report);
            Fill(ref set.webRound, "Assets/Prefabs/Lair/Lair_Web_Round.prefab", report);
            Fill(ref set.webStrand, "Assets/Prefabs/Lair/Lair_Web_Strand.prefab", report);
            Fill(ref set.snatchSound, Sfx + "whoosh.wav", report);
            Fill(ref set.tearSound, Sfx + "bubble_pop_1.wav", report);
            if (set.shieldPaint == null) set.shieldPaint = ShieldPaint(report);
            var protect = AssetDatabase.LoadAssetAtPath<ProtectSettings>("Assets/Resources/" + ProtectSettings.ResourceName + ".asset");
            if (protect != null)
            {
                if (set.waterSound == null) set.waterSound = protect.growSound;
                if (set.landSound == null) set.landSound = protect.openSound;
                if (set.shieldSound == null) set.shieldSound = protect.growSound;
            }
            Keep(set);
            return $"set up (all {On(set.on)}, watering {On(set.water)}, on the ground {On(set.grounded)}, last gift {On(set.gift)}, tiny bud {On(set.bud)}, leaf shield {On(set.shield)}, thieving bee {On(set.thief)}, web spider {On(set.webSpider)}). " + string.Join(" ", report);
        }

        private static Material ShieldPaint(List<string> report)
        {
            var paint = AssetDatabase.LoadAssetAtPath<Material>(ShieldPath);
            if (paint != null) return paint;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shader/LeafShield.shader");
            if (shader == null) { report.Add("NO Assets/Shader/LeafShield.shader!"); return null; }
            paint = new Material(shader);
            AssetDatabase.CreateAsset(paint, ShieldPath);
            report.Add("made " + ShieldPath + ".");
            return paint;
        }

        private static string On(bool on) => on ? "on" : "off";

        private static void Fill<T>(ref T field, string path, List<string> report) where T : Object
        {
            if (field != null) return;
            field = AssetDatabase.LoadAssetAtPath<T>(path);
            if (field == null) report.Add("NO " + path + "!");
        }
    }
}
