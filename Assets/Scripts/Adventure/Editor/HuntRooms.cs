using System.Collections.Generic;
using System.Linq;
using Game.Adventure;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The seven other hide and seek rooms (plan/game/429-Room-Layouts-Measured.md, GPT's review of 2026-12-28): Book Lanes and
    /// Moving Day in the Storage, Pillow Fort in the Bedroom, Dinner Party and Reading Nook in the Living Room, Twin Forts and
    /// Crooked Castle in the Playroom. Each is Midnight Reading's hide and seek in another set of the room's own furniture: a
    /// layout in Hunt And War and a row in Adventure Settings. They wait behind one switch (off until Midnight Reading was
    /// played in the headset); Next (Play Mode) shows any of them, switched on or not.
    /// Metres from the middle of the room, x to the right, z ahead; the player stands at x -0.1, z -0.9, looking at the hat
    /// table (z -1.7).
    /// Some hiding places are in plain sight from there: he only runs to one that hides him from where the player is by then,
    /// and someone who found him behind a wall of furniture needs one on the near side of it.
    /// </summary>
    public static class HuntRooms
    {
        private const string Root = "Tools/429 Game/Adventure/Hunt And War/", Next = Root + "Next (Play Mode)/", Tag = "[Hunt And War] ";
        private const string Lair = "Assets/Prefabs/Lair", Blocks = "Assets/Prefabs/Items/Metal_Block", Books = "Assets/Prefabs/Items/Breakable";

        public const string Lanes = "storage.lanes", Moving = "storage.moving", Fort = "bedroom.fort", Dinner = "living.dinner",
            Nook = "living.nook", Forts = "playroom.forts", Castle = "playroom.castle";
        public static readonly string[] All = { Lanes, Nook, Forts, Moving, Fort, Dinner, Castle };

        [MenuItem(Root + "Set Up: The Seven Other Hide And Seek Rooms", false, 72)]
        public static void SetUpMenu() => Debug.Log(Tag + SetUp());

        [MenuItem(Root + "On or Off: The Seven Other Hide And Seek Rooms", false, 80)]
        public static void OnOff() => HuntMenu.Flip("the seven other hide and seek rooms (off: only Midnight Reading)", s => s.hunt.moreRooms = !s.hunt.moreRooms);

        [MenuItem(Next + "Storage: Book Lanes", false, 120)] public static void NextLanes() => HuntMenu.Next(Lanes);
        [MenuItem(Next + "Storage: Moving Day", false, 121)] public static void NextMoving() => HuntMenu.Next(Moving);
        [MenuItem(Next + "Bedroom: Pillow Fort", false, 122)] public static void NextFort() => HuntMenu.Next(Fort);
        [MenuItem(Next + "Living Room: Reading Nook", false, 123)] public static void NextNook() => HuntMenu.Next(Nook);
        [MenuItem(Next + "Living Room: Dinner Party", false, 124)] public static void NextDinner() => HuntMenu.Next(Dinner);
        [MenuItem(Next + "Playroom: Twin Forts", false, 125)] public static void NextForts() => HuntMenu.Next(Forts);
        [MenuItem(Next + "Playroom: Crooked Castle", false, 126)] public static void NextCastle() => HuntMenu.Next(Castle);
        [MenuItem(Next + "Storage: Book Lanes", true), MenuItem(Next + "Storage: Moving Day", true), MenuItem(Next + "Bedroom: Pillow Fort", true),
         MenuItem(Next + "Living Room: Reading Nook", true), MenuItem(Next + "Living Room: Dinner Party", true),
         MenuItem(Next + "Playroom: Twin Forts", true), MenuItem(Next + "Playroom: Crooked Castle", true)]
        private static bool InPlay() => Application.isPlaying;

        /// <summary>Their furniture as it was drawn (again), and a row for each that has none. Rows that are there stay as they are.</summary>
        public static string SetUp()
        {
            var report = new List<string>();
            var main = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AdventureMenu.AssetPath);
            var set = AssetDatabase.LoadAssetAtPath<HuntSettings>("Assets/Resources/" + HuntSettings.ResourceName + ".asset");
            if (main == null || set == null) return "run Hunt And War's Set Up first.";
            var drawn = Layouts(report);
            set.layouts = set.layouts.Where(l => drawn.All(d => d.variant != l.variant)).Concat(drawn).ToArray();
            HuntMenu.Keep(set);
            foreach (var row in Rows(report)) Add(main.rooms, row, report);
            HuntMenu.Keep(main);
            return $"the seven other hide and seek rooms are set up, and {(set.hunt.moreRooms ? "ON" : "OFF (On or Off: The Seven Other Hide And Seek Rooms)")}. " + string.Join(" ", report);
        }

        // ------------------------------------------------------------------------------------------------ their rows

        private static void Add(AdventureSettings.Rooms rooms, AdventureSettings.Variant row, List<string> report)
        {
            if (rooms.Find(row.id) != null) return;
            int at = System.Array.FindLastIndex(rooms.list, v => v.room == row.room) + 1;
            rooms.list = rooms.list.Take(at).Append(row).Concat(rooms.list.Skip(at)).ToArray();
            report.Add("room " + row.id + ".");
        }

        // (What they pay: the Bedroom's and the Living Room's as every hide and seek there, the Storage's and the Playroom's as
        // the challenges of their rooms. The bugs after them: as many as their plain rooms have.)
        private static IEnumerable<AdventureSettings.Variant> Rows(List<string> report)
        {
            AdventureSettings.Variant Row(string id, string title, string line, string goal, string risk, int wave, int candies, GameObject look, params string[] leaveOut) => new()
            {
                id = id, room = id.Substring(0, id.IndexOf('.')), kind = AdventureSettings.EncounterKind.Hunt, tired = 2, weight = 1f, newOne = false,
                title = title, line = line, goal = goal, risk = risk, wave = wave, candies = candies, look = look, leaveOut = leaveOut,
            };
            var book = HuntMenu.Find(Books, "Bedroom_Book_2", report);
            var block = HuntMenu.Find(Blocks, "Jenga_Block.000", report);
            yield return Row(Lanes, "BOOK LANES", "He hides between the shelves.", "Find him between the shelves!", "Four bugs after", 4, 10, book, "Pumpkin_1_Pos");
            yield return Row(Moving, "MOVING DAY", "Nothing is where it was.", "Find him behind the furniture!", "Four bugs after", 4, 10, HuntMenu.Find("Assets/Prefabs/BedRoom", "Wood_Box", report), "Pumpkin_1_Pos");
            yield return Row(Fort, "PILLOW FORT", "He built himself a fort.", "Find him round the fort!", "Eight bugs after", 8, 20, HuntMenu.Find("Assets/Prefabs/Weapon", "Hammer_Pillow", report), "Pumpkin_2_Random_Pos");
            yield return Row(Nook, "READING NOOK", "Quiet, please. He giggles.", "Find him round the sofas!", "Seven bugs after", 7, 20, book, "Pumpkin_4_Pos");
            yield return Row(Dinner, "DINNER PARTY", "He never sits still at the table.", "Find him round the table!", "Seven bugs after", 7, 20, HuntMenu.Find(Lair, "Lair_Chair", report), "Pumpkin_4_Pos");
            yield return Row(Forts, "TWIN FORTS", "Two forts, and one of him.", "Find him behind the forts!", "Seven bugs after", 7, 15, block, "Jenga_Tower_Pos", "Block_Gate_Pos");
            yield return Row(Castle, "CROOKED CASTLE", "He built it himself. It shows.", "Find him behind the castle!", "Seven bugs after", 7, 15, block, "Jenga_Tower_Pos", "Block_Gate_Pos");
        }

        // ------------------------------------------------------------------------------------------------ their furniture

        private static HuntSettings.Move To(string point, int which, float x, float y, float z, float turn) =>
            new() { point = point, which = which, at = new Vector3(x, y, z), turn = turn };
        private static HuntSettings.Point No(string name, int which = 0) => new() { name = name, which = which };
        private static Vector3 At(float x, float z) => new(x, 0f, z);
        private static HuntSettings.Extra Put(GameObject prefab, float x, float y, float z, float turn = 0f) =>
            new() { prefab = prefab, at = new Vector3(x, y, z), turn = turn };
        // Clutter: left out when its place is taken. (A book lies.)
        private static HuntSettings.Extra Loose(GameObject prefab, float x, float y, float z, float turn = 0f, bool lies = false) =>
            new() { prefab = prefab, at = new Vector3(x, y, z), turn = turn, lies = lies, optional = true };

        private static HuntSettings.Layout[] Layouts(List<string> report)
        {
            var bookShelf = HuntMenu.Find(Lair, "Lair_Book_Shelf", report);
            var shelf = HuntMenu.Find(Lair, "Lair_Bedroom_Shelf_03", report);
            var crate = HuntMenu.Find("Assets/Prefabs/BedRoom", "Wood_Box", report);
            var barrel = HuntMenu.Find("Assets/Prefabs/BedRoom", "Wood_Barrel", report);
            var coffer = HuntMenu.Find(Lair, "Lair_Coffer", report);
            var pillow = HuntMenu.Find("Assets/Prefabs/Weapon", "Hammer_Pillow", report);
            var table = HuntMenu.Find(Lair, "Lair_Work_Table", report);
            var chair = HuntMenu.Find(Lair, "Lair_Chair", report);
            var couch = HuntMenu.Find("Assets/Prefabs/BedRoom", "Livingroom_Sofa_Couple", report);
            var book = HuntMenu.Find(Books, "Bedroom_Book_5", report);
            var otherBook = HuntMenu.Find(Books, "Bedroom_Book_8", report);
            var bottle = HuntMenu.Find(Books, "Empty_Bottle_1", report);
            var box = HuntMenu.Find(Books, "Paper_Box_1", report);
            var smallBox = HuntMenu.Find(Books, "Paper_Box_2", report);
            var blocks = Enumerable.Range(0, 6).Select(i => HuntMenu.Find(Blocks, $"Jenga_Block.00{i}", report)).ToArray();

            // (A crate is 0.4 m each way and 0.34 high, a block 0.5 x 0.5 x 1.5.)
            IEnumerable<HuntSettings.Extra> Crates(float x, float z, int high) => Enumerable.Range(0, high).Select(i => Put(crate, x, 0.345f * i, z));
            int nextBlock = 0;
            HuntSettings.Extra Block(float x, int row, float z, float turn) => Put(blocks[nextBlock++ * 5 % 6], x, 0.255f + 0.505f * row, z, turn);

            return new[]
            {
                // Two bookshelves along each side wall, and two short rows of crates set apart with a way across between them.
                new HuntSettings.Layout
                {
                    variant = Lanes,
                    moves = new[]
                    {
                        To("Pumpkin_Light_Pos", 0, -2.45f, 0.39f, -2.55f, 308f), To("Lair_Jar_Huddle_Pos", 0, -3.3f, 0f, 3.3f, 90f),
                        To("Lair_Specimen_Board_Pos", 0, 3.74f, 2.36f, 0.95f, 270f), To("Lair_Glow_Jar_Pos", 0, 3.4f, 1.02f, 0.72f, 0f),
                        To("Lair_Glow_Jar_Pos", 1, 3.4f, 1.02f, 1.18f, 40f), To("Lair_Glow_Jar_Pos", 2, 3.4f, 1.02f, -0.55f, 80f),
                    },
                    leaveOut = new[]
                    {
                        No("Stuffs_Shelf_Pos"), No("Stuffs_Shelf_Pos 2"), No("Stuffs_Shelf_Pos (1)"), No("Stuffs_Shelf_Pos 2 (1)"),
                    },
                    extras = new[]
                    {
                        Put(bookShelf, -3.31f, 0f, -0.62f, 180f), Put(bookShelf, -3.31f, 0f, 0.9f, 180f), Put(bookShelf, 3.31f, 0f, -0.62f), Put(bookShelf, 3.31f, 0f, 0.9f),
                    }.Concat(Crates(-1.3f, 1.4f, 2)).Concat(Crates(-1.3f, 1.81f, 2)).Concat(Crates(-1.3f, 2.22f, 2)).Concat(Crates(1.5f, 0.8f, 2)).Concat(Crates(1.5f, 1.21f, 2)).Concat(Crates(1.5f, 1.62f, 2)).Concat(Crates(2.7f, -2.1f, 2)).Concat(Crates(2.7f, -2.51f, 2)).Concat(Crates(-2.3f, -1.7f, 2)).Concat(Crates(-2.3f, -2.11f, 2)).ToArray(),
                    hides = new[] { At(-1.85f, 1.8f), At(-1.3f, 2.78f), At(2.05f, 1.2f), At(1.5f, 2.18f), At(-2.85f, -1.9f), At(-0.75f, 1.7f), At(-3.3f, 2.1f) },
                },
                // Moving day: a wardrobe at the rear of either side wall, a packing bench in the middle he fits behind, and two low
                // groups of crates set apart. Nothing tall stands in the room (owner, 2026-12-29: no shelf in the middle).
                new HuntSettings.Layout
                {
                    variant = Moving,
                    moves = new[]
                    {
                        To("Livingroom_Shelf_01_Pos", 0, -3.35f, 0f, 2.36f, 0f),
                    },
                    extras = new[]
                    {
                        Put(table, 0.35f, 0f, 1.42f), Put(barrel, -2.88f, 0f, -0.4f), Put(barrel, -2.25f, 0f, -0.4f), Put(barrel, -2.72f, 0f, -2.78f),
                    }.Concat(Crates(-1.75f, 0.85f, 2)).Concat(Crates(-1.75f, 1.26f, 2)).Concat(Crates(2.95f, 1.5f, 2)).Concat(Crates(2.54f, 1.52f, 2)).ToArray(),
                    hides = new[] { At(0.35f, 2.2f), At(-2.35f, 1.05f), At(2.5f, 2.12f), At(-3.3f, 3.36f), At(-3.2f, -3.3f), At(-2.6f, -1.1f) },
                },
                // Two chests with a row of pillows on them (a second row slides off the lids) and a low row of crates behind: a gap to
                // crawl through, open at both ends. The lone shelf is in the rear corner, crates at the right wall.
                new HuntSettings.Layout
                {
                    variant = Fort,
                    moves = new[]
                    {
                        To("Bedroom_Shelf_03_Pos", 0, -3.34f, 0f, 2.5f, 0f), To("Lair_Glow_Jar_Pos", 1, -3.34f, 1.85f, 2.5f, 60f),
                        To("Bedroom_Matt_Pos", 0, -0.08f, 0.01f, -0.2f, 25f), To("Lair_Jar_Huddle_Pos", 0, -2.3f, 0f, 3.35f, 90f),
                        To("Book_3_Pos", 0, -0.75f, 0.3f, 0.6f, 12f), To("Bedroom_Bed_Stool_Pos", 0, 1.34f, 0f, 3.47f, 0f),
                    },
                    extras = new[]
                    {
                        Put(coffer, -0.63f, 0f, 1.25f, 90f), Put(coffer, 0.55f, 0f, 1.25f, 90f), Put(pillow, -0.85f, 0.77f, 1.25f), Put(pillow, -0.04f, 0.77f, 1.25f),
                        Put(pillow, 0.77f, 0.77f, 1.25f),
                    }.Concat(Crates(-0.45f, 2.32f, 2)).Concat(Crates(-0.04f, 2.32f, 2)).Concat(Crates(0.37f, 2.32f, 2)).Concat(Crates(2.55f, -0.75f, 2)).Concat(Crates(2.55f, -1.16f, 2)).ToArray(),
                    hides = new[] { At(-0.05f, 1.84f), At(-0.85f, 1.84f), At(0.7f, 1.84f), At(-0.04f, 2.85f), At(-3.3f, 3.36f), At(3.12f, -0.95f), At(-0.05f, 0.55f) },
                },
                // Shelves at the back wall and one at the side; the sofa and an armchair turned in, a low table between them.
                new HuntSettings.Layout
                {
                    variant = Nook,
                    moves = new[]
                    {
                        To("Livingroom_Sofa_Couple_Pos", 0, -1.35f, 0f, 1.35f, 155f), To("Livingroom_Sofa_Small_Pos", 1, 1.75f, 0f, 1.25f, 295f),
                        To("Livingroom_Table_2_Pos", 1, 0.35f, 0f, 2.2f, 90f), To("Lair_Jar_Huddle_Pos", 0, -4.05f, 0f, 1.1f, 90f),
                        To("Livingroom_Matt_Pos", 1, 0.2f, 0f, 0.9f, 340f),
                    },
                    leaveOut = new[]
                    {
                        No("Livingroom_Table_3_Pos"), No("Livingroom_Chair_Pos"), No("Livingroom_Chair_Pos", 1), No("Livingroom_Chair_Pos", 2),
                    },
                    extras = new[]
                    {
                        Put(bookShelf, -1.5f, 0f, 4.11f, 270f), Put(shelf, -0.22f, 0f, 4.14f, 90f), Put(shelf, -4.14f, 0f, -2.95f),
                    },
                    hides = new[] { At(-1.75f, 2.3f), At(0.35f, 2.95f), At(2.1f, 2f), At(3.85f, -3.27f), At(2.72f, -1.04f), At(-0.6f, 0.6f) },
                },
                // A long table with two of its chairs pushed away, a shelf at the dining wall beside either end, the sofa on the left and
                // a chest as the sideboard on the right.
                new HuntSettings.Layout
                {
                    variant = Dinner,
                    moves = new[]
                    {
                        To("Livingroom_Sofa_Couple_Pos", 0, -2.6f, 0f, 1.6f, 90f), To("Lair_Jar_Huddle_Pos", 0, 3.95f, 0f, 3.6f, 90f),
                        To("Wood_Box_Pos", 0, -3.95f, 0.07f, 0.45f, 0f), To("Wood_Box_Pos", 3, -3.95f, 1.15f, 0.47f, 0f), To("Livingroom_Matt_Pos", 1, -0.2f, 0f, 0.9f, 340f),
                    },
                    leaveOut = new[]
                    {
                        No("Livingroom_Table_3_Pos"), No("Livingroom_Chair_Pos"),
                    },
                    extras = new[]
                    {
                        Put(table, -0.73f, 0f, 2.35f), Put(table, 0.63f, 0f, 2.35f), Put(shelf, -2.02f, 0f, 4.14f, 90f), Put(shelf, 1.75f, 0f, 4.14f, 90f),
                        Put(coffer, 2.8f, 0f, 1.75f), Put(chair, -0.55f, 0f, 3.07f), Put(chair, 0.55f, 0f, 3.35f, 25f), Put(chair, -0.05f, 0f, 1.6f, 200f),
                        Put(chair, 1.15f, 0f, 1.35f, 160f),
                    },
                    hides = new[] { At(-1.2f, 3.2f), At(0f, 3.25f), At(1.02f, 3.03f), At(-3.5f, 1.75f), At(3.45f, 1.8f), At(2.75f, -1.04f), At(-2.2f, -1.08f), At(-0.8f, 1.5f) },
                },
                // A siege (2026-12-29): a wall of blocks on either side and a low one behind the player, the lane between them
                // open. Past the walls: the couch along the left one with a cushion and a book, pulled out so he fits behind its
                // far arm, and two barrels with a crate across from it. Crates and boxes in the two corners behind the player.
                // (The room's own walls are at 5.6 m, its doors in the middle of each: 1.2 m to walk everywhere.)
                new HuntSettings.Layout
                {
                    variant = Forts,
                    leaveOut = new[] { No("Sofa_Couple_Pos") },
                    extras = new[]
                    {
                        Block(-2.3f, 0, -1.15f, 0f), Block(-2.3f, 0, 0.36f, 0f), Block(-2.3f, 1, -1.15f, 0f), Block(-2.3f, 1, 0.36f, 0f), Block(-2.3f, 2, -0.4f, 0f),
                        Block(2.3f, 0, -1.15f, 0f), Block(2.3f, 0, 0.36f, 0f), Block(2.3f, 1, -1.15f, 0f), Block(2.3f, 1, 0.36f, 0f), Block(2.3f, 2, -0.4f, 0f),
                        Block(0f, 0, -2.85f, 90f), Block(0f, 1, -2.85f, 90f),
                        Put(couch, -4.72f, 0f, 2.55f, 90f), Loose(pillow, -4.66f, 0.58f, 2.2f, 80f), Loose(book, -4.6f, 0.5f, 3f, 20f, true),
                        Put(barrel, 4.15f, 0f, 2.6f), Put(barrel, 4.55f, 0f, 2.07f, 40f), Loose(crate, 4.72f, 0f, 1.45f, 10f),
                        Loose(crate, -4.95f, 0f, -4.1f, 5f), Loose(crate, -4.95f, 0.345f, -4.1f, 12f), Loose(box, -4.5f, 0.01f, -4f, 25f),
                        Loose(crate, 4.82f, 0f, -3.85f, -8f), Loose(smallBox, 4.28f, 0.01f, -4.2f, 40f),
                    },
                    hides = new[] { At(-3.2f, -1.1f), At(-3.2f, 0.3f), At(3.2f, -1.1f), At(3.2f, 0.3f), At(0f, -3.6f), At(-4.85f, 3.92f), At(4.8f, 3.2f) },
                },
                // A toppled banquet (2026-12-29): three crooked walls (the right one stands along the room, 1.4 m from the player:
                // across it was drawn at 0.95). Past them the dining table, askew, with two chairs pushed away and a bottle on it; a
                // chest with books looks at it from where the couch was. From the crate in the corner two books lead to the blocks.
                // Nothing rigid stands within 1.2 m of a wall: there the blocks fall.
                new HuntSettings.Layout
                {
                    variant = Castle,
                    leaveOut = new[] { No("Sofa_Couple_Pos") },
                    extras = new[]
                    {
                        Block(-2.48f, 0, 1.1f, 94f), Block(-0.93f, 0, 1.1f, 87f), Block(-2.4f, 1, 1.1f, 88f), Block(-0.85f, 1, 1.1f, 93f), Block(-1.7f, 2, 1.1f, 80f),
                        Block(1.75f, 0, -0.65f, 7f), Block(1.75f, 0, 0.9f, -5f), Block(1.75f, 1, -0.62f, -4f), Block(1.75f, 1, 0.93f, 6f), Block(1.75f, 2, 0.15f, 14f),
                        Block(1.1f, 0, 3.1f, 95f), Block(1.1f, 1, 3.1f, 84f),
                        Put(table, 4.4f, 0f, 2.45f, 68f), Put(chair, 3.55f, 0f, 3.45f, 200f), Put(chair, 4.12f, 0f, 3.72f, 165f), Loose(bottle, 4.35f, 0.73f, 2.6f),
                        Put(coffer, -4.45f, 0f, 2.75f, 28f), Loose(book, -4.45f, 0.62f, 2.6f, 15f, true), Loose(otherBook, -4.4f, 0.62f, 3f, 60f, true),
                        Put(crate, -4.3f, 0f, -4f, 10f), Loose(book, -3.5f, 0.05f, -2.7f, 35f, true), Loose(book, -2.9f, 0.05f, -1.2f, -20f, true),
                        Loose(crate, 4.8f, 0f, -3.75f, -8f), Loose(box, 4.3f, 0.01f, -4.2f, 25f),
                    },
                    hides = new[] { At(-1.7f, 2.1f), At(-2.6f, 2f), At(2.7f, 0.6f), At(2.7f, -0.5f), At(1.2f, 3.8f), At(-1.7f, 0.4f), At(-4.75f, 3.75f), At(4.15f, 4.45f) },
                },
            };
        }
    }
}
