using System.Collections.Generic;
using System.Linq;
using Game.Adventure;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Hide and seek and Snowball War (plan/game/429-Hunt-Plan-Final.md, 2026-12-28): Tools > 429 Game > Adventure > Hunt And
    /// War. Set Up makes the settings (Assets/Resources/Hunt And War.asset), fills what's empty, and writes Snowball War's words
    /// over Return To Sender's in its row of Adventure Settings (its id and kind stay); numbers the user changed stay. Each
    /// switch turns one part on or off. Next (in Play): the next such room has that one.
    /// </summary>
    public static class HuntMenu
    {
        private const string Root = "Tools/429 Game/Adventure/Hunt And War/", Tag = "[Hunt And War] ";
        private const string AssetPath = "Assets/Resources/" + HuntSettings.ResourceName + ".asset";
        private const string Sfx = "Assets/Audio/SFX/";
        public const string WarId = "living.return", MidnightId = "bedroom.midnight";
        // (Halloween's words: Theme Words makes them snow's at Christmas.)
        public const string WarTitle = "PUMPKIN WAR", WarLine = "Knock out the pumpkins. Throw anything!", WarRisk = "Four bugs after", WarDefence = "More of them now";

        [MenuItem(Root + "Set Up", false, 70)]
        public static void SetUpMenu() => Debug.Log(Tag + SetUp());

        [MenuItem(Root + "Set Up: Midnight Reading's Furniture Again", false, 71)]
        public static void LayAgain()
        {
            var set = AssetDatabase.LoadAssetAtPath<HuntSettings>(AssetPath);
            if (set == null) { Debug.LogWarning(Tag + "no settings yet: Set Up first."); return; }
            var report = new List<string>();
            set.layouts = set.layouts.Where(l => l.variant != MidnightId).Append(Midnight(report)).ToArray();
            Keep(set);
            Debug.Log(Tag + "Midnight Reading's furniture as it was drawn. " + string.Join(" ", report));
        }

        [MenuItem(Root + "On or Off: One Hat Always Hide And Seek", false, 79)]
        public static void Picks() => Flip("one hat always hide and seek (and its 20 Wraps)", s => s.picks.on = !s.picks.on);
        [MenuItem(Root + "On or Off: Midnight Reading", false, 80)]
        public static void Hunt() => Flip("Midnight Reading (off: never among the hats)", s => s.hunt.on = !s.hunt.on);
        [MenuItem(Root + "On or Off: Living Room Boxing Terms", false, 82)]
        public static void Box() => Flip("the Living Room bonus's boxing terms", s => s.box.on = !s.box.on);
        [MenuItem(Root + "On or Off: Living Room Boxing, Hard's Counter Rule", false, 82)]
        public static void HardCounters() => Flip("the Living Room bonus's Hard counter rule (off: a head hit counts double whenever he's open)", s => s.box.hardCounters = !s.box.hardCounters);
        [MenuItem(Root + "On or Off: Living Room Boxing, Expert's K.O. On Five Knockdowns", false, 82)]
        public static void ExpertStops() => Flip("the Living Room bonus's K.O. on so many knockdowns in all, Expert only (off: only three in one round)", s => s.box.expertStops = !s.box.expertStops);
        [MenuItem(Root + "On or Off: Living Room Boxing, Fewer Candies After 120", false, 82)]
        public static void FewerCandies() => Flip("the Living Room bonus's smaller payout (off: every earned candy, as before)", s => s.box.fewerCandies = !s.box.fewerCandies);
        [MenuItem(Root + "On or Off: Rooftop Gates Open Sooner After A Win", false, 84)]
        public static void Roof() => Flip("the rooftop's gates sooner after a win", s => s.bigger.roof = !s.bigger.roof);
        [MenuItem(Root + "On or Off: Bigger Challenges After A Win", false, 83)]
        public static void Bigger() => Flip("Bigger challenges after a win", s => s.bigger.on = !s.bigger.on);
        [MenuItem(Root + "On or Off: Snowball War", false, 81)]
        public static void War() => Flip("Snowball War (off: the Living Room's other challenges only)", s => s.war.on = !s.war.on);

        [MenuItem(Root + "Next (Play Mode)/Living Room: Snowball War", false, 101)]
        public static void NextWar() => Next(WarId);
        [MenuItem(Root + "Next (Play Mode)/Bedroom: Midnight Reading", false, 100)]
        public static void NextMidnight() => Next(MidnightId);
        [MenuItem(Root + "Next (Play Mode)/Bedroom: The Imposter", false, 110)]
        public static void NextImposter() => Next("bedroom.imposter");
        [MenuItem(Root + "Next (Play Mode)/Bedroom: Pillow Fight", false, 111)]
        public static void NextPillows() => Next("bedroom.pillows");
        [MenuItem(Root + "Next (Play Mode)/Storage: Barrel Surprise", false, 112)]
        public static void NextBarrels() => Next("storage.barrels");
        [MenuItem(Root + "Next (Play Mode)/Playroom: Toy Fortress", false, 113)]
        public static void NextFortress() => Next("playroom.fortress");
        [MenuItem(Root + "Next (Play Mode)/Playroom: Paint Panic", false, 114)]
        public static void NextPaint() => Next("playroom.paint");
        [MenuItem(Root + "Next (Play Mode)/Living Room: Snowball War", true), MenuItem(Root + "Next (Play Mode)/Bedroom: Midnight Reading", true),
         MenuItem(Root + "Next (Play Mode)/Bedroom: The Imposter", true), MenuItem(Root + "Next (Play Mode)/Bedroom: Pillow Fight", true),
         MenuItem(Root + "Next (Play Mode)/Storage: Barrel Surprise", true), MenuItem(Root + "Next (Play Mode)/Playroom: Toy Fortress", true),
         MenuItem(Root + "Next (Play Mode)/Playroom: Paint Panic", true)]
        private static bool InPlay() => Application.isPlaying;

        internal static void Next(string id)
        {
            string room = id.Substring(0, id.IndexOf('.'));
            // (Also one that's switched off.)
            HuntSettings.Trying = id;
            AdventureRun.SetVariant(room, id);
            Debug.Log(Tag + $"the next {room} of this run is {id}.");
        }

        internal static void Flip(string what, System.Func<HuntSettings, bool> change)
        {
            var set = AssetDatabase.LoadAssetAtPath<HuntSettings>(AssetPath);
            if (set == null) { Debug.LogWarning(Tag + "no settings yet: Set Up first."); return; }
            bool now = change(set);
            Keep(set);
            Debug.Log(Tag + what + (now ? ": ON." : ": OFF."));
        }

        internal static void Keep(Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        public static string SetUp()
        {
            var report = new List<string>();
            var main = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AdventureMenu.AssetPath);
            if (main == null) return "no " + AdventureMenu.AssetPath + ".";
            var set = AssetDatabase.LoadAssetAtPath<HuntSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<HuntSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
                report.Add("made " + AssetPath + ".");
            }
            var war = set.war;
            if (war.heads.Length == 0)
                war.heads = new[] { "Pumpkin_4", "Pumpkin_2", "Pumpkin_1" }.Select(n => Find("Assets/Prefabs", n, report)).Where(p => p != null).ToArray();
            if (war.ball == null) war.ball = Find("Assets/Prefabs", "Pumpkin_On_Tree", report);
            if (war.bucket == null && main.rooms.bucket != null) war.bucket = main.rooms.bucket.gameObject;
            if (war.books.Length == 0)
                war.books = Enumerable.Range(1, 6).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Items/Breakable/Bedroom_Book_{i}.prefab")).Where(p => p != null).ToArray();
            Fill(ref war.throwSound, Sfx + "whoosh.wav", report);
            Fill(ref war.downSound, Sfx + "Snowman_Punch_Cartoon.wav", report);
            Fill(ref war.bonkSound, Sfx + "Snowman_Punch_Cartoon_Small.wav", report);
            Fill(ref war.splatSound, Sfx + "pumpkin_face_splat.wav", report);
            var hunt = set.hunt;
            if (hunt.surprises.Length == 0 || (hunt.surprises[0] != null && main.rewards.candies.Contains(hunt.surprises[0])))
            {
                var green = AssetDatabase.LoadAssetAtPath<ProtectSettings>("Assets/Resources/" + ProtectSettings.ResourceName + ".asset");
                hunt.surprises = new[]
                {
                    Find("Assets/Prefabs/Items/Breakable", "Candy_2", report), Find("Assets/Prefabs/Items/Breakable", "Skull_2", report), green != null ? green.coverBug : null,
                }.Where(p => p != null).ToArray();
            }
            if (hunt.carved.Length == 0)
                hunt.carved = new[] { "pumpkin_evil", "pumpkin_0", "pumpkin_3" }
                    .Select(n => AssetDatabase.LoadAllAssetsAtPath($"Assets/Models/Bedroom_Stuffs/{n}.fbx").OfType<Mesh>().FirstOrDefault()).Where(m => m != null).ToArray();
            if (set.layouts.All(l => l.variant != MidnightId)) set.layouts = set.layouts.Append(Midnight(report)).ToArray();
            Keep(set);
            WarRow(main.rooms, report);
            MidnightRow(main.rooms, report);
            Keep(main);
            return $"set up. Hats {(set.picks.on ? "on" : "off")}, Midnight Reading {(hunt.on ? "on" : "off")}, {hunt.surprises.Length} surprises, {hunt.carved.Length} carved heads. Snowball War {(war.on ? "on" : "off")}: {war.heads.Length} heads, {war.books.Length} books, ball {(war.ball != null ? war.ball.name : "MISSING")}. " + string.Join(" ", report);
        }

        /// <summary>Return To Sender's row with Snowball War's words: only words still the old ones (or none) are written over.</summary>
        public static void WarRow(AdventureSettings.Rooms rooms, List<string> report)
        {
            var v = rooms.Find(WarId);
            if (v == null) { report.Add("MISSING " + WarId + ": run Protect The Green's Set Up first."); return; }
            bool Old(string now, params string[] were) => string.IsNullOrEmpty(now) || were.Contains(now);
            if (Old(v.title, "RETURN TO SENDER")) { v.title = WarTitle; report.Add("its title."); }
            if (Old(v.line, "Send his shots back at the seals.")) v.line = WarLine;
            if (Old(v.goal, "Knock them back at the seals!")) v.goal = "Throw anything at them!";
            if (Old(v.defence, "A bug guards the seals")) v.defence = WarDefence;
            var look = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Items/The_Seed_Start.prefab");
            var war = AssetDatabase.LoadAssetAtPath<HuntSettings>(AssetPath);
            if ((v.look == null || v.look == look) && war != null && war.war.ball != null) { v.look = war.war.ball; report.Add("its hat shows a ball."); }
        }

        private static void MidnightRow(AdventureSettings.Rooms rooms, List<string> report)
        {
            if (rooms.Find(MidnightId) != null) return;
            var row = new AdventureSettings.Variant
            {
                id = MidnightId, room = RoomPlan.Bedroom, kind = AdventureSettings.EncounterKind.Hunt, tired = 2, weight = 2f, newOne = false,
                title = "MIDNIGHT READING", line = "He hides, and hides again.", goal = "Find him among the books!", risk = "Eight bugs after",
                wave = 8, candies = 20, leaveOut = new[] { "Pumpkin_2_Random_Pos" },
                look = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Items/Breakable/Bedroom_Book_1.prefab"),
            };
            // (Beside the Bedroom's others.)
            int at = System.Array.FindLastIndex(rooms.list, v => v.room == RoomPlan.Bedroom) + 1;
            rooms.list = rooms.list.Take(at).Append(row).Concat(rooms.list.Skip(at)).ToArray();
            report.Add("room " + MidnightId + ".");
        }

        // Midnight Reading: the bed, the reading stool and a low chest make a triangle in the room; every tall shelf is at a wall
        // (one beside the bed, two along the left wall, clear of the doors; owner, 2026-12-29: no shelf in the middle), a few crates
        // at the walls. The desk stays, both doors and the middle are free. (The Bedroom is 7.4 m each way; the hat table and the
        // player's spot are at x -0.1, z -1.7 and -0.9.)
        private static HuntSettings.Layout Midnight(List<string> report)
        {
            HuntSettings.Move To(string point, int which, float x, float y, float z, float turn) =>
                new() { point = point, which = which, at = new Vector3(x, y, z), turn = turn };
            HuntSettings.Point No(string name, int which = 0) => new() { name = name, which = which };
            HuntSettings.Extra Put(GameObject prefab, float x, float y, float z, float turn = 0f) => new() { prefab = prefab, at = new Vector3(x, y, z), turn = turn };
            var bookShelf = Find("Assets/Prefabs/Lair", "Lair_Book_Shelf", report);
            var shelf = Find("Assets/Prefabs/Lair", "Lair_Bedroom_Shelf_03", report);
            var crate = Find("Assets/Prefabs/BedRoom", "Wood_Box", report);
            var layout = new HuntSettings.Layout
            {
                variant = MidnightId,
                moves = new[]
                {
                    To("Bedroom_Shelf_Pos ", 0, -3.35f, 0f, 0.9f, 0f), To("Bedroom_Bed_Stool_Pos", 0, 1.55f, 0f, 0.25f, 0f),
                    To("Bedroom_Coffer_Pos", 0, -0.05f, 0f, 1.75f, 90f), To("Bedroom_Candy_Basket_Pos (3)", 0, -3.32f, 0f, -1.9f, 90f),
                    To("Lair_Jar_Huddle_Pos", 0, -2.2f, 0f, 3.3f, 90f), To("Lair_Glow_Jar_Pos", 0, -3.31f, 2.28f, 1.17f, 20f),
                    To("FlipflopL_Pos", 0, 1.95f, -0.02f, 1.5f, 0f), To("FlipflopR_Pos", 0, 2.25f, -0.02f, 1.52f, 12f),
                },
                leaveOut = new[]
                {
                    No("Box_5_Pos (2)"), No("Box_4_Pos (2)"), No("Box_3_Pos (4)"), No("Box_2_Pos (4)"), No("Box_1_Pos (4)"), No("Box_1_Pos (5)"), No("Box_1_Pos (6)"),
                    No("Bedroom_Work_Table_Chair_Pos", 1),
                },
                extras = new[]
                {
                    Put(bookShelf, -3.31f, 0f, -0.55f, 180f), Put(shelf, 0.6f, 0f, 3.36f, 90f), Put(crate, -3.45f, 0f, 2.2f), Put(crate, -3.45f, 0.345f, 2.2f),
                    Put(crate, -3.04f, 0f, 2.2f), Put(crate, -3.04f, 0.345f, 2.2f), Put(crate, -2.63f, 0f, 2.2f), Put(crate, -2.63f, 0.345f, 2.2f),
                    Put(crate, 1.9f, 0f, -2.5f), Put(crate, 1.9f, 0.345f, -2.5f), Put(crate, 2.31f, 0f, -2.5f), Put(crate, 2.31f, 0.345f, -2.5f),
                    Put(crate, 2.75f, 0f, -0.6f), Put(crate, 2.75f, 0.345f, -0.6f), Put(crate, 2.75f, 0f, -1.01f), Put(crate, 2.75f, 0.345f, -1.01f),
                    Put(crate, -2.1f, 0f, -2.9f), Put(crate, -2.1f, 0.345f, -2.9f), Put(crate, -2.1f, 0f, -3.31f), Put(crate, -2.1f, 0.345f, -3.31f),
                },
                hides = new[]
                {
                    new Vector3(-0.05f, 0f, 2.35f), new Vector3(3.3f, 0f, -0.8f), new Vector3(-2.75f, 0f, 2.8f), new Vector3(2.5f, 0f, -3.1f),
                    new Vector3(1.43f, 0f, 3.3f), new Vector3(-2.6f, 0f, -3.2f), new Vector3(0f, 0f, 1.1f),
                },
            };
            report.Add("Midnight Reading's furniture.");
            return layout;
        }

        internal static GameObject Find(string folder, string name, List<string> report)
        {
            foreach (var guid in AssetDatabase.FindAssets($"{name} t:Prefab", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            report.Add("MISSING " + name + ".");
            return null;
        }

        private static void Fill<T>(ref T slot, string path, List<string> report) where T : Object
        {
            if (slot != null) return;
            slot = AssetDatabase.LoadAssetAtPath<T>(path);
            if (slot == null) report.Add("MISSING " + path + ".");
        }
    }
}
