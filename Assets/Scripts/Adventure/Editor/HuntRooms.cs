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
            var blocks = Enumerable.Range(0, 6).Select(i => HuntMenu.Find(Blocks, $"Jenga_Block.00{i}", report)).ToArray();

            // (A crate is 0.4 m each way and 0.34 high, a block 0.5 x 0.5 x 1.5.)
            IEnumerable<HuntSettings.Extra> Crates(float x, float z, int high) => Enumerable.Range(0, high).Select(i => Put(crate, x, 0.345f * i, z));
            int nextBlock = 0;
            HuntSettings.Extra Block(float x, int row, float z, float turn) => Put(blocks[nextBlock++ * 5 % 6], x, 0.255f + 0.505f * row, z, turn);

            return new[]
            {
                // Two lanes behind long rows of bookshelves, and a stack of crates between them. The wardrobes stay at the wall.
                new HuntSettings.Layout
                {
                    variant = Lanes,
                    moves = new[] { To("Pumpkin_Light_Pos", 0, -2.45f, 0.39f, -2.55f, 308f), To("Lair_Jar_Huddle_Pos", 0, 3.3f, 0f, -2f, 30f) },
                    extras = new[]
                    {
                        Put(bookShelf, -1.62f, 0f, -0.91f), Put(bookShelf, -1.62f, 0f, 0.61f), Put(bookShelf, 1.42f, 0f, -0.06f, 180f), Put(bookShelf, 1.42f, 0f, 1.46f, 180f),
                    }.Concat(Crates(0.16f, 2.05f, 3)).Concat(Crates(0.57f, 2.05f, 3)).ToArray(),
                    hides = new[] { At(-2.5f, 0.8f), At(-2.5f, -0.55f), At(2.4f, 1.5f), At(2.4f, 0.2f), At(0.36f, 2.68f) },
                },
                // Two of the wardrobes stand out in the room with crates beside them, barrels at the shelf.
                new HuntSettings.Layout
                {
                    variant = Moving,
                    moves = new[]
                    {
                        To("Livingroom_Shelf_01_Pos (2)", 0, 1.25f, 0f, 1.6f, 90f), To("Livingroom_Shelf_01_Pos", 0, -1.75f, 0f, 1.9f, 90f),
                        To("Lair_Jar_Huddle_Pos", 0, 3.15f, 0f, 3.25f, 30f),
                    },
                    extras = new[] { Put(barrel, -2.88f, 0f, -0.4f), Put(barrel, -2.25f, 0f, -0.4f), Put(barrel, -3f, 0f, -3.2f) }
                        .Concat(Crates(2.12f, 1.5f, 3)).Concat(Crates(2.54f, 1.52f, 2)).Concat(Crates(2.96f, 1.5f, 1))
                        .Concat(Crates(-2.62f, 1.85f, 2)).Concat(Crates(-3.04f, 1.87f, 1)).ToArray(),
                    hides = new[] { At(1.25f, 2.45f), At(2.2f, 2.35f), At(-1.75f, 2.7f), At(-2.65f, 2.6f), At(1.7f, 0.8f), At(-1.9f, 1.1f), At(-2.6f, -1.1f) },
                },
                // Two chests with a row of pillows on them (a second row slides off the lids), the bed out beside it with its head to
                // him, a shelf on the other side.
                new HuntSettings.Layout
                {
                    variant = Fort,
                    moves = new[]
                    {
                        To("Bedroom_Bed_Pos", 0, 1.85f, -0.02f, 0f, 0f), To("FlipflopL_Pos", 0, 0.95f, -0.02f, -0.3f, 0f), To("FlipflopR_Pos", 0, 0.98f, -0.02f, 0.1f, 12f),
                        To("Bedroom_Shelf_03_Pos", 0, -1.62f, 0f, -0.25f, 0f), To("Lair_Glow_Jar_Pos", 1, -1.62f, 1.85f, -0.25f, 60f),
                        To("Bedroom_Matt_Pos", 0, -0.08f, 0.01f, -0.2f, 25f), To("Lair_Jar_Huddle_Pos", 0, -3.4f, 0f, 2.4f, 90f), To("Book_3_Pos", 0, -0.75f, 0.3f, 0.6f, 12f),
                    },
                    extras = new[]
                    {
                        Put(coffer, -0.28f, 0f, 1.25f, 90f), Put(coffer, 0.9f, 0f, 1.25f, 90f),
                        Put(pillow, -0.5f, 0.77f, 1.25f), Put(pillow, 0.31f, 0.77f, 1.25f), Put(pillow, 1.12f, 0.77f, 1.25f),
                    },
                    hides = new[] { At(1.95f, 1.9f), At(0.75f, 2.1f), At(-0.35f, 2.1f), At(-2.45f, 0.1f), At(0.3f, 0.55f), At(1.85f, -1.4f), At(2.95f, -0.1f) },
                },
                // The big sofa and an armchair with their backs to him, books to the left, a shelf behind to the right.
                new HuntSettings.Layout
                {
                    variant = Nook,
                    moves = new[]
                    {
                        To("Livingroom_Sofa_Couple_Pos", 0, 0f, 0f, 0.6f, 180f), To("Livingroom_Sofa_Small_Pos", 1, 1.42f, 0f, 0.6f, 0f),
                        To("Livingroom_Sofa_Small_Pos", 0, 2.35f, 0f, -1.75f, 0f), To("Livingroom_Stool_Pos", 0, 0.9f, 0f, -3f, 0f),
                        To("Random_Candle_Pos", 0, 0.9f, 0.53f, -3f, 105f), To("Lair_Jar_Huddle_Pos", 0, -4.05f, 0f, 1.1f, 90f),
                    },
                    leaveOut = new[]
                    {
                        No("Livingroom_Table_3_Pos"), No("Livingroom_Table_2_Pos", 1), No("Livingroom_Chair_Pos", 1), No("Livingroom_Chair_Pos", 2),
                        No("Box_4_Pos (8)"), No("Box_4_Pos (10)"), No("Box_1_Pos (10)"), No("Box_3_Pos (10)"), No("Box_2_Pos (8)"), No("Box_1_Pos (8)"), No("Candle_Pos (1)"),
                    },
                    extras = new[] { Put(bookShelf, -2.55f, 0f, -1.49f), Put(shelf, -2.55f, 0f, -0.31f), Put(shelf, 2.3f, 0f, 1.6f, 90f) },
                    hides = new[] { At(0.1f, 1.6f), At(-0.6f, 1.6f), At(-3.45f, -0.5f), At(-3.45f, -1.7f), At(2.85f, 2.35f), At(2.35f, -2.75f), At(-1.8f, -0.9f) },
                },
                // A long table with its chairs along the far side, the sofa and two shelves at its ends.
                new HuntSettings.Layout
                {
                    variant = Dinner,
                    moves = new[]
                    {
                        To("Livingroom_Sofa_Couple_Pos", 0, -2.95f, 0f, 1.6f, 90f), To("Lair_Jar_Huddle_Pos", 0, 3.95f, 0f, 0.75f, 90f),
                        To("Wood_Box_Pos", 0, -3.95f, 0.07f, 1.05f, 0f), To("Wood_Box_Pos", 3, -3.95f, 1.15f, 1.07f, 0f),
                        To("Livingroom_Matt_Pos", 1, -0.2f, 0f, 3.3f, 340f),
                    },
                    leaveOut = new[] { No("Livingroom_Table_3_Pos") },
                    extras = new[] { Put(table, -0.68f, 0f, 0.55f), Put(table, 0.68f, 0f, 0.55f), Put(shelf, 2.87f, 0f, 1.1f, 180f), Put(shelf, 2.87f, 0f, 2.1f, 180f) }
                        .Concat(Enumerable.Range(-2, 5).Select(i => Put(chair, i * 0.54f, 0f, 1.25f))).ToArray(),
                    hides = new[] { At(-0.45f, 2.05f), At(0.5f, 2.05f), At(-3.8f, 1.9f), At(3.75f, 1.7f) },
                },
                // A wall of blocks on either side and a low one behind the player.
                new HuntSettings.Layout
                {
                    variant = Forts,
                    extras = new[]
                    {
                        Block(-2.3f, 0, -1.15f, 0f), Block(-2.3f, 0, 0.36f, 0f), Block(-2.3f, 1, -1.15f, 0f), Block(-2.3f, 1, 0.36f, 0f), Block(-2.3f, 2, -0.4f, 0f),
                        Block(2.3f, 0, -1.15f, 0f), Block(2.3f, 0, 0.36f, 0f), Block(2.3f, 1, -1.15f, 0f), Block(2.3f, 1, 0.36f, 0f), Block(2.3f, 2, -0.4f, 0f),
                        Block(0f, 0, -2.85f, 90f), Block(0f, 1, -2.85f, 90f),
                    },
                    hides = new[] { At(-3.2f, -1.1f), At(-3.2f, 0.3f), At(3.2f, -1.1f), At(3.2f, 0.3f), At(0f, -3.6f) },
                },
                // Three crooked walls. (The right one stands along the room, 1.4 m from the player: across it was drawn at 0.95.)
                new HuntSettings.Layout
                {
                    variant = Castle,
                    extras = new[]
                    {
                        Block(-2.48f, 0, 1.1f, 94f), Block(-0.93f, 0, 1.1f, 87f), Block(-2.4f, 1, 1.1f, 88f), Block(-0.85f, 1, 1.1f, 93f), Block(-1.7f, 2, 1.1f, 80f),
                        Block(1.75f, 0, -0.65f, 7f), Block(1.75f, 0, 0.9f, -5f), Block(1.75f, 1, -0.62f, -4f), Block(1.75f, 1, 0.93f, 6f), Block(1.75f, 2, 0.15f, 14f),
                        Block(1.1f, 0, 3.1f, 95f), Block(1.1f, 1, 3.1f, 84f),
                    },
                    hides = new[] { At(-1.7f, 2.1f), At(-2.6f, 2f), At(2.7f, 0.6f), At(2.7f, -0.5f), At(1.2f, 3.8f), At(-1.7f, 0.4f) },
                },
            };
        }
    }
}
