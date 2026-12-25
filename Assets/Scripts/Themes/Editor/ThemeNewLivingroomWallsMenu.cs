using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Rooms;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 38 New Living Room Walls, and its Off (user, 2026-12-25: "Start the
    /// living room"; 429-Kit-Guide.md and the "Royal Salon & Playroom" card). Works in both themes; safe to run again (it
    /// also brings in repainted pictures).
    /// - Only Livingroom_Kit_Base (the living room, the playroom and the secret room): which material its slots wear. No
    ///   model, UV, collider, part or place changes. The old wallpaper, brick and wood stay as they are, so Off is exact.
    /// - Walls: green panels with gold frames and lilies, a gold rail, sunk panels below. One panel is 0.75 m, so the walls
    ///   meet at a panel's end everywhere; Room Kit runs the 3 m picture on as before.
    /// - The walls with a door wear a picture without gold frames where the door is. The big door is wider than two panels:
    ///   its wall wears only that middle, pulled twice as wide (Tall Doors below: tiling 0.5, offset 0.25).
    /// - The four walls the player can break (the playroom's arms) show the bricks under torn plaster, as on the card, and
    ///   break into the same bricks. They lay the picture over their own height (the old Arm End tiling).
    /// - A cream ceiling with gold lines (its broken pieces too), a parquet floor under the snow, a brass lamp; doors and
    ///   their frames in the bedroom's new timber, with the same broken pieces.
    /// - Christmas: every second lily is a snowflake, and a little snow lies at the walls' foot. The snow floor stays.
    /// - Pictures: Tools/Art/Reskin/Scripts/kits/paint_living.py -> Tools/Art/Reskin/Unity/Livingroom/. After Build Living
    ///   Room Kit Room, Fit Playroom Arms or Run Kit Wallpaper On, run this again.
    /// </summary>
    public static class ThemeNewLivingroomWallsMenu
    {
        private const string Tag = "[New Living Room Walls]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/38 New Living Room Walls";
        public const string Note = "New Living Room Walls";
        private const string Source = "Tools/Art/Reskin/Unity/Livingroom/";
        private const string Day = "Assets/M_Textures/Livingroom_Kit/", Xmas = ChristmasThemeSetup.TexturesFolder + "/Rooms/";
        private const string Mats = "Assets/Materials/", Broken = "Assets/Prefabs/Items/Broken_Stuffs/";
        private const string Kit = KitWallpaperMenu.LivingroomKit;
        private const string OldPaper = KitWallpaperMenu.LivingroomPaper, OldEnd = Mats + "Livingroom_Wall_Spooky_Arm_End.mat", OldWood = Mats + "Wood_Floor_Mat 1.mat";
        private const string Wall = Mats + "Livingroom_Wall_Mat.mat", DoorWall = Mats + "Livingroom_Wall_Door_Mat.mat", BigDoorWall = Mats + "Livingroom_Wall_Door_Big_Mat.mat";
        private const string Brick = Mats + "Livingroom_Wall_Brick_Mat.mat", Ceiling = Mats + "Livingroom_Ceiling_Mat.mat", Parquet = Mats + "Livingroom_Parquet_Mat.mat", Lamp = Mats + "Livingroom_Lamp_Mat.mat";
        private const string Timber = Mats + "Bedroom_Timber_Mat.mat", Door = Mats + "Bedroom_Door_Mat.mat";     // the bedroom's (menu 37)
        private const string LikePaper = "Assets/M_Textures/Combos/Wall_Stylize_Set_1/Livingroom_Wallpaper_Spooky.png";
        private const string LikeWood = "Assets/M_Textures/Combos/Wood_Floor_Stylize_Set_2/wood_floor3_albedo.png";

        // new picture, the old one whose import settings it takes, its size (the same on the PC and on the Quest)
        private static readonly (string path, string like, int size)[] Pictures =
        {
            (Day + "Livingroom_Wall.png", LikePaper, 1024), (Xmas + "Livingroom_Wall_Xmas.png", LikePaper, 1024),
            (Day + "Livingroom_Wall_Door.png", LikePaper, 1024), (Xmas + "Livingroom_Wall_Door_Xmas.png", LikePaper, 1024),
            (Day + "Livingroom_Wall_Brick.png", LikePaper, 1024), (Xmas + "Livingroom_Wall_Brick_Xmas.png", LikePaper, 1024),
            (Day + "Livingroom_Ceiling.png", LikeWood, 512), (Day + "Livingroom_Parquet.png", LikeWood, 1024), (Day + "Livingroom_Lamp.png", LikeWood, 64),
        };

        // the shared broken pieces, the room's own, and which paint they change
        private static readonly (string old, string mine, string was, string now)[] Drops =
        {
            (Broken + "Brick_Wall_Breakable_drop.prefab", Broken + "Livingroom_Brick_Wall_Drop.prefab", OldPaper, Brick),
            (Broken + "Livingroom_Base_Z_Roof_Sub_Drop.prefab", Broken + "Livingroom_Ceiling_Drop.prefab", OldWood, Ceiling),
            (Broken + "Door_Break_Drop.prefab", Broken + "Bedroom_Door_Break_Drop.prefab", OldWood, Door),
            (Broken + "Door_Break_Drop_No_Chain.prefab", Broken + "Bedroom_Door_Break_Drop_No_Chain.prefab", OldWood, Door),
        };

        [MenuItem(MenuPath, false, 88)]
        public static void Run() => EditorUtility.DisplayDialog("New Living Room Walls", Build(), "OK");

        [MenuItem(MenuPath + " Off", false, 89)]
        public static void RunOff() => EditorUtility.DisplayDialog("New Living Room Walls", Off(), "OK");

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new walls, ceiling and floor on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var lost = Pictures.Select(p => Path.GetFileName(p.path)).Where(f => !File.Exists(Source + f)).ToList();
            if (lost.Count > 0) return Log("no " + string.Join(", ", lost) + " in " + Source + ": run paint_living.py first.");
            var report = new StringBuilder(Tag + "\n");
            foreach (var p in Pictures) ThemeNewBedroomWallsMenu.Bring(Source, p.path, p.like, p.size, report);
            var end = Load<Material>(OldEnd);     // the breakable walls' own UVs: the tiling Fit Playroom Arms worked out
            Vector2 scale = end.GetTextureScale("_BaseMap"), offset = end.GetTextureOffset("_BaseMap");
            Paint(Wall, OldPaper, "Livingroom_Wall", true, null);
            Paint(DoorWall, OldPaper, "Livingroom_Wall_Door", true, null);
            Paint(BigDoorWall, OldPaper, "Livingroom_Wall_Door", true, new Vector4(0.5f, 1f, 0.25f, 0f));
            Paint(Brick, OldPaper, "Livingroom_Wall_Brick", true, new Vector4(scale.x, scale.y, offset.x, offset.y));
            Paint(Lamp, OldPaper, "Livingroom_Lamp", false, null);
            Paint(Ceiling, OldWood, "Livingroom_Ceiling", false, null);
            Paint(Parquet, OldWood, "Livingroom_Parquet", false, null);
            ThemeNewBedroomWallsMenu.MakeDoorWood(report);
            foreach (var d in Drops) ThemeNewBedroomWallsMenu.MakeDrop(d.old, d.mine, d.was, d.now, report);
            report.AppendLine(Dress(true));
            AssetDatabase.SaveAssets();
            return Log(report.ToString());
        }

        /// <summary>The old wallpaper and wood again. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (AssetDatabase.LoadAssetAtPath<Material>(Wall) == null) return Log("was never on.");
            string done = Dress(false);
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            int n = pack.swaps.RemoveAll(r => r.note == Note);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            return Log($"{Tag} off:{done} {n} theme rows gone.");
        }

        private static void Paint(string path, string from, string picture, bool xmas, Vector4? tiles) =>
            ThemeNewBedroomWallsMenu.Paint(path, from, Day + picture + ".png", xmas ? Xmas + picture + "_Xmas.png" : null, tiles, Note);

        // Which material each slot of the kit wears, the wallpaper Room Kit runs on, the pieces things break into, the snow
        // floor's rows.
        private static string Dress(bool now)
        {
            Material paper = Load<Material>(OldPaper), end = Load<Material>(OldEnd), wood = Load<Material>(OldWood);
            Material wall = Load<Material>(Wall), door = Load<Material>(DoorWall), big = Load<Material>(BigDoorWall), brick = Load<Material>(Brick);
            Material ceiling = Load<Material>(Ceiling), parquet = Load<Material>(Parquet), lamp = Load<Material>(Lamp), timber = Load<Material>(Timber), leaf = Load<Material>(Door);
            int slots = 0, drops = 0;
            var root = PrefabUtility.LoadPrefabContents(Kit);
            try
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(r)) continue;     // the lights, garlands, wreaths and webs hung on the walls
                    var mats = r.sharedMaterials;
                    bool any = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (m == null) continue;
                        var to = m;
                        if (!now) to = m == wall || m == door || m == big || m == lamp ? paper : m == brick ? end : m == ceiling || m == parquet || m == timber || m == leaf ? wood : m;
                        else if (m == end) to = brick;
                        else if (m == paper) to = r.name.StartsWith("LR_Kit_Lamp") ? lamp : r.name.StartsWith("LR_Kit_Door_Big") ? big : r.name.StartsWith("LR_Kit_Door") ? door : wall;
                        else if (m == wood) to = r.name.StartsWith("LR_Kit_Floor") ? parquet : r.name.Contains("Roof") ? ceiling : r.name.StartsWith("LR_Kit_Door") ? timber : leaf;
                        if (to == m) continue;
                        mats[i] = to;
                        any = true;
                        slots++;
                    }
                    if (any) r.sharedMaterials = mats;
                }

                // Only the plain walls run on from piece to piece; a door's picture belongs to its own wall.
                var kit = new SerializedObject(root.GetComponent<RoomKit>());
                var list = kit.FindProperty("wallpapers");
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = now ? wall : paper;
                kit.FindProperty("wallpaperMetres").floatValue = KitWallpaperMenu.LivingroomPaperMetres;
                kit.ApplyModifiedPropertiesWithoutUndo();

                drops = ThemeNewBedroomWallsMenu.SwapDrops(root, Drops.ToDictionary(d => (Object)Load<GameObject>(now ? d.old : d.mine), d => (Object)Load<GameObject>(now ? d.mine : d.old)));
                if (slots + drops > 0) PrefabUtility.SaveAsPrefabAsset(root, Kit);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            // At Christmas the floor wears the snow; what it goes back to is the wood of now.
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var asset = Load<GameObject>(Kit);
            int floors = 0;
            foreach (var row in pack.swaps.Where(r => r.asset == asset && r.halloweenObject == (now ? wood : parquet))) { row.halloweenObject = now ? parquet : wood; floors++; }
            EditorUtility.SetDirty(pack);
            return $"  {slots} slots, {drops} broken pieces, {floors} floor pieces under the snow.";
        }

        private static T Load<T>(string path) where T : Object => ThemeNewBedroomWallsMenu.Load<T>(path);

        private static string Log(string s)
        {
            if (!s.StartsWith(Tag)) s = Tag + " " + s;
            Debug.Log(s);
            return s;
        }
    }
}
