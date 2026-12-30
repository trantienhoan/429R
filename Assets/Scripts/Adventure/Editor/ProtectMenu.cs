using System.Collections.Generic;
using System.Linq;
using Game.Adventure;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The Knight protects the Green (plan/game/429-Knight-Protects-the-Green.md, 2026-12-26): Tools > 429 Game > Adventure >
    /// Protect The Green. Set Up makes its settings (Assets/Resources/Protect The Green.asset), fills what's empty and adds the
    /// rooms' rows that are missing in Adventure Settings; every number the user changed stays. The switches turn a part on or
    /// off; All Of It off is the game from before. Next (in Play, Editor only): the next such room has that one.
    /// </summary>
    public static class ProtectMenu
    {
        private const string Root = "Tools/429 Game/Adventure/Protect The Green/", Tag = "[Protect The Green] ";
        private const string AssetPath = "Assets/Resources/" + ProtectSettings.ResourceName + ".asset";
        private const string Sfx = "Assets/Audio/SFX/", Smoke = "Assets/Prefabs/Effects/Smoke/";

        [MenuItem(Root + "Set Up", false, 70)]
        public static void SetUpMenu() => Debug.Log(Tag + SetUp());

        [MenuItem(Root + "On or Off: All Of It", false, 81)]
        public static void All() => Flip("all of it", s => s.on = !s.on);
        [MenuItem(Root + "On or Off: The Rooms", false, 82)]
        public static void Rooms() => Flip("the rooms", s => s.rooms = !s.rooms);
        [MenuItem(Root + "On or Off: The Rooftop's Tree", false, 83)]
        public static void Echo() => Flip("the rooftop's tree", s => s.treeEcho = !s.treeEcho);

        [MenuItem(Root + "On or Off: The Small Signs", false, 84)]
        public static void Signs() => Flip("the small signs", s => s.signs = !s.signs);
        [MenuItem(Root + "On or Off: Defence After A Win", false, 85)]
        public static void Levels() => Flip("Defence I to III after a win", s => s.challenge = !s.challenge);
        [MenuItem(Root + "On or Off: The Boss After A Win", false, 86)]
        public static void Boss() => Flip("the boss by these levels (off: stronger with every win, as before)", s => s.boss = !s.boss);

        [MenuItem(Root + "Next (Play Mode)/Bedroom: Take Cover", false, 101)]
        public static void NextCover() => Next("bedroom.cover");
        [MenuItem(Root + "Next (Play Mode)/Storage: Under The Crates", false, 100)]
        public static void NextUncover() => Next("storage.uncover");
        [MenuItem(Root + "Next (Play Mode)/Living Room: Snowball War", false, 102)]
        public static void NextReturn() => Next("living.return");
        [MenuItem(Root + "Next (Play Mode)/Playroom: Build It Back", false, 103)]
        public static void NextBridge() => Next("playroom.bridge");
        [MenuItem(Root + "Next (Play Mode)/Bedroom: Take Cover", true), MenuItem(Root + "Next (Play Mode)/Storage: Under The Crates", true)]
        [MenuItem(Root + "Next (Play Mode)/Living Room: Snowball War", true), MenuItem(Root + "Next (Play Mode)/Playroom: Build It Back", true)]
        private static bool InPlay() => Application.isPlaying;

        private static void Next(string id)
        {
            string room = id.Substring(0, id.IndexOf('.'));
            AdventureRun.SetVariant(room, id);
            Debug.Log(Tag + $"the next {room} of this run is {id} (its hat table then has that one hat).");
        }

        private static void Flip(string what, System.Func<ProtectSettings, bool> change)
        {
            var set = AssetDatabase.LoadAssetAtPath<ProtectSettings>(AssetPath);
            if (set == null) { Debug.LogWarning(Tag + "no settings yet: Set Up first."); return; }
            bool now = change(set);
            Keep(set);
            Debug.Log(Tag + what + (now ? ": ON." : ": OFF."));
        }

        private static void Keep(Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        /// <summary>The settings and the rooms' rows. Not Others: only the Bedroom's.</summary>
        public static string SetUp(bool others = true)
        {
            var report = new List<string>();
            var set = AssetDatabase.LoadAssetAtPath<ProtectSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ProtectSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
                report.Add("made " + AssetPath + ".");
            }
            var main = AssetDatabase.LoadAssetAtPath<AdventureSettings>(AdventureMenu.AssetPath);
            if (main == null) return "no " + AdventureMenu.AssetPath + ".";
            Fill(ref set.leaf, "Assets/Materials/Magical_Leaf_Mat.mat", report);
            Fill(ref set.soil, "Assets/Prefabs/Items/The_Soil.prefab", report);
            if (set.stand == null) set.stand = main.rooftop.pedestal;
            Fill(ref set.greenPuff, Smoke + "Smoke_Flash_Small_Puff_Green.prefab", report);
            Fill(ref set.shadowPuff, Smoke + "Smoke_Flash_Small_Puff_Purple.prefab", report);
            Fill(ref set.saveSound, Sfx + "A_magical_glowing.wav", report);
            Fill(ref set.openSound, Sfx + "Clear,_resonant_bell_1.wav", report);
            Fill(ref set.growSound, Sfx + "magic_hat_spit_card.wav", report);
            Fill(ref set.gatherSound, Sfx + "whoosh.wav", report);
            Fill(ref set.missSound, Sfx + "sofa_hit_1.wav", report);
            Fill(ref set.tapSound, Sfx + "wood_get_hit_1.wav", report);
            // (The spider's model, not the spider: its prefab keeps the models switched off till it spawns.)
            var spider = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemies_Smarter/Spider_Normal.prefab");
            var model = spider != null ? spider.transform.Find("Jiggle/Spider_Models/Spider_Smol") : null;
            foreach (var t in spider != null ? spider.GetComponentsInChildren<Transform>(true) : new Transform[0]) if (model == null && t.name == "Spider_Smol") model = t;
            if (model != null && (set.coverBug == null || set.coverBug == spider)) { set.coverBug = model.gameObject; report.Add("the seals' bug."); }
            Fill(ref set.band, "Assets/Data/Effects/Fairy Hands/Fairy Beam Line.mat", report);
            if (set.warn == null) { set.warn = WarnLook(); report.Add("the boss's warning look."); }
            if (set.pillow == null) set.pillow = main.rooms.pillow;
            Keep(set);

            Row(main.rooms, report, RoomPlan.Bedroom, "cover", AdventureSettings.EncounterKind.Cover, "TAKE COVER", "Shield the little shoot.", "Catch the dark shots!", "Five bugs after", 1, v =>
            {
                v.defence = "From two sides now"; v.goalCount = 3; v.pumpkinHealth = 4; v.wave = 5; v.candies = 15; v.leaveOut = new[] { "Pumpkin_2_Random_Pos" };
            }, "Assets/Prefabs/Items/The_Seed_Start.prefab");
            if (others) Others(main.rooms, report);
            Keep(main);
            return $"set up ({(set.on ? "on" : "off")}; rooms {(set.rooms ? "on" : "off")}, tree {(set.treeEcho ? "on" : "off")}). " + string.Join(" ", report);
        }

        private static void Others(AdventureSettings.Rooms rooms, List<string> report)
        {
            Row(rooms, report, RoomPlan.Storage, "uncover", AdventureSettings.EncounterKind.Uncover, "UNDER THE CRATES", "Free the two little shoots.", "Lift the boxes off them!", "", 1, v =>
            {
                v.defence = "One box comes back"; v.goalCount = 2; v.pumpkinHealth = 3; v.wave = 3; v.candies = 10; v.leaveOut = new[] { "Pumpkin_1_Pos", "Paper_Box_4_Pos", "Paper_Box_5_Pos" };
            }, "Assets/Prefabs/Items/Breakable/Paper_Box_3.prefab");
            // (Snowball War since 2026-12-28: its own numbers are in Hunt And War.)
            Row(rooms, report, RoomPlan.Living, "return", AdventureSettings.EncounterKind.Return, HuntMenu.WarTitle, HuntMenu.WarLine, "Throw anything at them!", HuntMenu.WarRisk, 3, v =>
            {
                v.defence = HuntMenu.WarDefence; v.goalCount = 2; v.pumpkinHealth = 4; v.wave = 4; v.candies = 20; v.leaveOut = new[] { "Pumpkin_4_Pos" };
            }, "Assets/Prefabs/Items/The_Seed_Start.prefab");
            Row(rooms, report, RoomPlan.Playroom, "bridge", AdventureSettings.EncounterKind.Bridge, "BUILD IT BACK", "Mend the bridge for the light.", "Put a block in each gap!", "", 1, v =>
            {
                v.defence = "The bridge has a fork"; v.goalCount = 2; v.pumpkinHealth = 5; v.wave = 4; v.candies = 15; v.leaveOut = new[] { "Jenga_Tower_Pos", "Block_Gate_Pos" };
            }, "Assets/Prefabs/Items/Metal_Block/Jenga_Block.002.prefab");
        }

        // A plain see-through colour, tinted by who uses it.
        private static Material WarnLook()
        {
            const string folder = "Assets/Data/Effects/Protect The Green", path = folder + "/Boss Warning.mat";
            var made = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (made != null) return made;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Data/Effects", "Protect The Green");
            made = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { renderQueue = 3050 };
            made.SetFloat("_Surface", 1f);
            made.SetFloat("_Blend", 0f);
            made.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            made.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            made.SetFloat("_ZWrite", 0f);
            made.SetFloat("_Cull", 0f);
            made.SetOverrideTag("RenderType", "Transparent");
            made.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            AssetDatabase.CreateAsset(made, path);
            return made;
        }

        // A room's row: added when its id isn't there; one that is keeps its words and numbers.
        private static void Row(AdventureSettings.Rooms rooms, List<string> report, string room, string id, AdventureSettings.EncounterKind kind, string title, string line, string goal, string risk,
            int tired, System.Action<AdventureSettings.Variant> more, string look)
        {
            id = room + "." + id;
            var v = rooms.Find(id);
            if (v == null)
            {
                v = new AdventureSettings.Variant { id = id, room = room, kind = kind, title = title, line = line, goal = goal, risk = risk, tired = tired, newOne = true };
                more(v);
                rooms.list = rooms.list.Append(v).ToArray();
                report.Add("room " + id + ".");
            }
            Fill(ref v.look, look, report);
        }

        private static void Fill<T>(ref T slot, string path, List<string> report) where T : Object
        {
            if (slot != null) return;
            slot = AssetDatabase.LoadAssetAtPath<T>(path);
            if (slot == null) report.Add("MISSING " + path + ".");
        }
    }
}
