using System.Collections.Generic;
using Game.Adventure;
using Game.Weapons;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The room games use the room, one minion call a room, the clean landing, and the Infinity Hammer's trials
    /// (plan/game/429-Evening-Playtest-Action-Plan.md): Tools > 429 Game > Adventure > Wide Rooms. Set Up makes the settings and
    /// writes the three signs' words; numbers the user changed stay. Every switch puts one thing back as it was before.
    /// </summary>
    public static class WideRoomsMenu
    {
        private const string Root = "Tools/429 Game/Adventure/Wide Rooms/", Tag = "[Wide Rooms] ";
        private const string AssetPath = "Assets/Resources/" + WideRooms.ResourceName + ".asset";
        private const string Barrel = "Assets/Prefabs/BedRoom/Wood_Barrel.prefab";

        // Id, then the sign's line and the goal: as they were, and now.
        private static readonly string[][] words =
        {
            new[] { "storage.boxes", "Dig him out.", "He hides behind one of the piles.", "He laughs in there. Dig him out!", "He laughs behind a pile. Find him!" },
            new[] { "storage.uncover", "Free the two little shoots.", "Free the little shoots.", "Lift the boxes off them!", "Lift the boxes off them!" },
            new[] { "playroom.paint", "Dip a fist. Match the colour.", "Match the colour.", "Dip a fist. Pop that colour!", "Dip a fist, or throw paint!" },
        };

        [MenuItem(Root + "Set Up", false, 60)]
        public static void SetUpMenu() => Debug.Log(Tag + SetUp());

        public static string SetUp()
        {
            var report = new List<string>();
            var set = AssetDatabase.LoadAssetAtPath<WideRooms>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<WideRooms>();
                AssetDatabase.CreateAsset(set, AssetPath);
                report.Add("made " + AssetPath + ".");
            }
            if (set.pileBarrel == null) set.pileBarrel = AssetDatabase.LoadAssetAtPath<GameObject>(Barrel);
            if (set.pileBarrel == null) report.Add("no " + Barrel + ".");
            HuntMenu.Keep(set);
            Words(set, report);
            return report.Count > 0 ? string.Join(" ", report) : "all there already.";
        }

        private static void Words(WideRooms set, List<string> report)
        {
            var main = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AdventureMenu.AssetPath);
            if (main == null) return;
            bool changed = false;
            foreach (var w in words)
            {
                bool now = set.on && (w[0] == "storage.boxes" ? set.piles : w[0] == "storage.uncover" ? set.crates : set.paint);
                foreach (var v in main.rooms.list)
                {
                    if (v.id != w[0]) continue;
                    // (Only the words we wrote: the user's own stay.)
                    if (v.line == w[now ? 1 : 2]) { v.line = w[now ? 2 : 1]; changed = true; }
                    if (v.goal == w[now ? 3 : 4]) { v.goal = w[now ? 4 : 3]; changed = true; }
                }
            }
            if (!changed) return;
            HuntMenu.Keep(main);
            report?.Add("signs' words written.");
        }

        private static void Flip(string what, System.Func<WideRooms, bool> change)
        {
            var set = AssetDatabase.LoadAssetAtPath<WideRooms>(AssetPath);
            if (set == null) { Debug.LogWarning(Tag + "no settings yet: Set Up first."); return; }
            bool now = change(set);
            HuntMenu.Keep(set);
            Words(set, null);
            Debug.Log(Tag + what + (now ? ": ON." : ": OFF."));
        }

        [MenuItem(Root + "On or Off: All Of It", false, 70)]
        public static void All() => Flip("the wide rooms and the one call a room", s => s.on = !s.on);
        [MenuItem(Root + "On or Off: One Minion Call A Room", false, 71)]
        public static void Calls() => Flip("one minion call a room (off: every mini boss has its own)", s => s.oneCallARoom = !s.oneCallARoom);
        [MenuItem(Root + "On or Off: Box Mountain's Piles", false, 72)]
        public static void Piles() => Flip("Box Mountain's piles (off: the one pile)", s => s.piles = !s.piles);
        [MenuItem(Root + "On or Off: Barrels Further Apart", false, 73)]
        public static void Barrels() => Flip("Barrel Surprise and Barrel Ambush over the room (off: an arc before the player)", s => s.barrels = !s.barrels);
        [MenuItem(Root + "On or Off: Long Bridge", false, 74)]
        public static void Bridge() => Flip("the long bridge (off: Build It Back as it was)", s => s.bridge = !s.bridge);
        [MenuItem(Root + "On or Off: Two Forts", false, 75)]
        public static void Forts() => Flip("the two forts (off: one)", s => s.forts = !s.forts);
        [MenuItem(Root + "On or Off: Paint To Throw", false, 76)]
        public static void Paint() => Flip("Paint Panic from further off, with paint to throw", s => s.paint = !s.paint);
        [MenuItem(Root + "On or Off: Take Cover In Two Places", false, 77)]
        public static void Cover() => Flip("Take Cover in two places", s => s.cover = !s.cover);
        [MenuItem(Root + "On or Off: Crates Near And Far", false, 78)]
        public static void Crates() => Flip("Under The Crates near and far", s => s.crates = !s.crates);

        [MenuItem(Root + "On or Off: Clean Landing", false, 90)]
        public static void Landing()
        {
            var set = Resources.Load<Game.Story.GreenPathSettings>("Green Path Settings");
            Flip(set, "cleanLanding", "the clean landing (off: the green path melts away after it)");
        }

        [MenuItem(Root + "On or Off: Infinity Hammer's Flash (Trial)", false, 92)]
        public static void HammerFlash() => Flip(Range(), "hammerFlash", "the Infinity Hammer's flash and the whole one in the hand");
        [MenuItem(Root + "On or Off: Infinity Hammer 19 Metres A Second (Trial)", false, 93)]
        public static void HammerFast() => Flip(Range(), "fastThrow", "the Infinity Hammer's faster throws");

        [MenuItem(Root + "On or Off: Infinity Hammer's Five In A Row (Trial)", false, 94)]
        public static void HammerRow() => Flip(Range(), "hammerRow", "the Infinity Hammer's button for five in a row");

        private static WinterRangeSettings Range()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:WinterRangeSettings"))
                return AssetDatabase.LoadAssetAtPath<WinterRangeSettings>(AssetDatabase.GUIDToAssetPath(guid));
            return null;
        }

        private static void Flip(Object on, string field, string what)
        {
            var so = on != null ? new SerializedObject(on) : null;
            var p = so?.FindProperty(field);
            if (p == null) { Debug.LogWarning(Tag + "not found: " + field); return; }
            p.boolValue = !p.boolValue;
            so.ApplyModifiedPropertiesWithoutUndo();
            HuntMenu.Keep(on);
            Debug.Log(Tag + what + (p.boolValue ? ": ON." : ": OFF."));
        }

        [MenuItem(Root + "Next (Play Mode)/Storage: Box Mountain", false, 100)]
        public static void NextBoxes() => HuntMenu.Next("storage.boxes");
        [MenuItem(Root + "Next (Play Mode)/Storage: Barrel Surprise", false, 101)]
        public static void NextBarrels() => HuntMenu.Next("storage.barrels");
        [MenuItem(Root + "Next (Play Mode)/Storage: Under The Crates", false, 102)]
        public static void NextCrates() => HuntMenu.Next("storage.uncover");
        [MenuItem(Root + "Next (Play Mode)/Bedroom: Take Cover", false, 103)]
        public static void NextCover() => HuntMenu.Next("bedroom.cover");
        [MenuItem(Root + "Next (Play Mode)/Living Room: Barrel Ambush", false, 104)]
        public static void NextAmbush() => HuntMenu.Next("living.barrels");
        [MenuItem(Root + "Next (Play Mode)/Playroom: Build It Back", false, 105)]
        public static void NextBridge() => HuntMenu.Next("playroom.bridge");
        [MenuItem(Root + "Next (Play Mode)/Playroom: Toy Fortress", false, 106)]
        public static void NextForts() => HuntMenu.Next("playroom.fortress");
        [MenuItem(Root + "Next (Play Mode)/Playroom: Paint Panic", false, 107)]
        public static void NextPaint() => HuntMenu.Next("playroom.paint");
        [MenuItem(Root + "Next (Play Mode)/Storage: Box Mountain", true), MenuItem(Root + "Next (Play Mode)/Storage: Barrel Surprise", true),
         MenuItem(Root + "Next (Play Mode)/Storage: Under The Crates", true), MenuItem(Root + "Next (Play Mode)/Bedroom: Take Cover", true),
         MenuItem(Root + "Next (Play Mode)/Living Room: Barrel Ambush", true), MenuItem(Root + "Next (Play Mode)/Playroom: Build It Back", true),
         MenuItem(Root + "Next (Play Mode)/Playroom: Toy Fortress", true), MenuItem(Root + "Next (Play Mode)/Playroom: Paint Panic", true)]
        private static bool InPlay() => Application.isPlaying;
    }
}
