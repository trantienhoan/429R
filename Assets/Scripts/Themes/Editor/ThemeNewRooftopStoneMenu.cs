using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 36 New Rooftop Stone, and its Off (user, 2026-12-25: 429-Kit-Guide.md and
    /// the "Clover Citadel" card, "after you've done with the slime and stuffs, move on this"). Works in both themes; safe to
    /// run again (it also brings in repainted pictures).
    /// - Only pictures on the materials change: no model, UV, collider, prefab part, material slot or place. The old pictures
    ///   stay in the project (other things wear them), so Off is exact.
    /// - Both rooftops: the one the game uses (Rooftop_Base_Z: Rooftop_Wall_Mat, Rooftop_Cursed_Mat, Rooftop_Pit_Cursed_Mat)
    ///   and the kit (Rooftop_Kit_Wall / _Floor / _Plaza_Mat). They share ONE wall picture: its V is the height above the
    ///   ground on both (6.4 m a tile), so its stone rows are painted at the real ledges.
    /// - The four pumpkin gates on both rooftops: iron bars and a smooth stone pumpkin (4 small materials of their own), as the
    ///   wall's rows of stones don't belong on them. After "Rooftop Gate Snow", run this again.
    /// - Christmas: the walls turn periwinkle. The live floor keeps the clean snow the user chose ("no crack lines on the snowy
    ///   floor"); the kit, which had no Christmas look, gets the same snow on its floors and snow on its wall tops (the
    ///   bowling road's Rooftop_Kit_Wall_Snow_Mat_Xmas).
    /// - Pictures: Tools/Art/Reskin/Scripts/kits/paint_rooftop.py -> Tools/Art/Reskin/Unity/Rooftop/. After "5 Rooms" (which
    ///   writes the old wall pictures into the theme again), run this again.
    /// </summary>
    public static class ThemeNewRooftopStoneMenu
    {
        private const string Tag = "[New Rooftop Stone]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/36 New Rooftop Stone";
        public const string Note = "New Rooftop Stone";
        private const string Source = "Tools/Art/Reskin/Unity/Rooftop/";
        private const string Day = "Assets/M_Textures/Rooftop_Stone/", Xmas = ChristmasThemeSetup.TexturesFolder + "/Rooftop/";
        private const string Rock = "Assets/M_Textures/Combos/Rock_Stylize_Set_1/", OldKit = "Assets/M_Textures/Rooftop_Kit/";
        private const string Mats = "Assets/Materials/", XmasMats = ChristmasThemeSetup.MaterialsFolder + "/";
        private const string KitRooftop = "Assets/Prefabs/Bases/Rooftop_Base_Kit.prefab";
        private const string KitWall = Mats + "Rooftop_Kit_Wall_Mat.mat", KitWallSnow = XmasMats + "Rooftop_Kit_Wall_Snow_Mat_Xmas.mat";

        private const string Wall = Day + "Rooftop_Stone_Wall.png", WallNormal = Day + "Rooftop_Stone_Wall_Normal.png", WallXmas = Xmas + "Rooftop_Stone_Wall_Xmas.png";
        private const string SnowFloor = Xmas + "Rooftop_Kit_Snow_Floor_Xmas.png", SnowNormal = Xmas + "rooftop_cursed_normal_Xmas.png";

        // The pumpkin gates' bars and the stone pumpkin on top wore the wall's picture: brick lines across both. They get plain
        // paints of their own (a snowy one at Christmas): dark iron, smooth stone. part {0} = the gate's number.
        private const string Iron = Day + "Rooftop_Stone_Gate_Iron.png", WallMat = Mats + "Rooftop_Wall_Mat.mat", GateSnow = XmasMats + "Rooftop_Gate_Snow_Mat_Xmas.mat";
        private const string LiveRooftop = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const int Gates = 4;
        private static readonly (string part, string day, string xmas, string picture, Color dayColour, Color xmasColour)[] GateParts =
        {
            ("Stone_Pumpkin_Gate.00{0}", Mats + "Rooftop_Gate_Pumpkin_Mat.mat", XmasMats + "Rooftop_Gate_Pumpkin_Snow_Mat_Xmas.mat", null, new Color32(0x7C, 0x86, 0xA0, 255), new Color32(0x9A, 0x9A, 0xC6, 255)),
            ("Stone_Pumpkin_Gate.00{0}/Gate.00{0}", Mats + "Rooftop_Gate_Iron_Mat.mat", XmasMats + "Rooftop_Gate_Iron_Snow_Mat_Xmas.mat", Iron, Color.white, Color.white),
        };

        // new picture, the old one whose import settings it takes, its size on the PC and on the Quest
        private static readonly (string path, string like, int pc, int quest)[] Pictures =
        {
            (Wall, Rock + "rooftop_wall_albedo.png", 2048, 1024),
            (WallNormal, Rock + "rooftop_wall_normal.png", 1024, 1024),
            (WallXmas, Xmas + "rooftop_wall_albedo_Xmas.png", 2048, 1024),
            (Day + "Rooftop_Stone_Cracked_Floor.png", Rock + "rooftop_cursed_albedo.png", 2048, 1024),
            (Day + "Rooftop_Stone_Cracked_Floor_Normal.png", Rock + "rooftop_cursed_normal.png", 1024, 1024),
            (Day + "Rooftop_Stone_Pit_Floor.png", Rock + "rooftop_pit_cursed_albedo.png", 1024, 1024),
            (Day + "Rooftop_Stone_Floor.png", OldKit + "rooftop_kit_floor_albedo.png", 2048, 1024),
            (Day + "Rooftop_Stone_Floor_Normal.png", OldKit + "rooftop_kit_floor_normal.png", 1024, 1024),
            (Day + "Rooftop_Stone_Plaza.png", OldKit + "rooftop_kit_plaza_albedo.png", 2048, 2048),
            (Day + "Rooftop_Stone_Plaza_Normal.png", OldKit + "rooftop_kit_plaza_normal.png", 2048, 1024),
            (SnowFloor, Xmas + "rooftop_cursed_albedo_Xmas.png", 1024, 1024),
            (Iron, Rock + "rooftop_pit_cursed_albedo.png", 256, 256),
        };

        // What a material wears: everyday and Christmas, before and now. No Christmas picture = no theme row for it.
        private struct Wear
        {
            public string mat, prop, oldDay, oldXmas, newDay, newXmas;
            public Wear(string mat, string prop, string oldDay, string oldXmas, string newDay, string newXmas) { this.mat = mat; this.prop = prop; this.oldDay = oldDay; this.oldXmas = oldXmas; this.newDay = newDay; this.newXmas = newXmas; }
        }

        private static readonly Wear[] Wears =
        {
            // the rooftop the game uses
            new(Mats + "Rooftop_Wall_Mat.mat", "_BaseMap", Rock + "rooftop_wall_albedo.png", Xmas + "rooftop_wall_albedo_Xmas.png", Wall, WallXmas),
            new(Mats + "Rooftop_Wall_Mat.mat", "_BumpMap", Rock + "rooftop_wall_normal.png", Xmas + "rooftop_wall_normal_Xmas.png", WallNormal, WallNormal),
            new(Mats + "Rooftop_Wall_Mat.mat", "_EmissionMap", Rock + "rock_stylize_albedo.png", null, Wall, null),
            new(Mats + "Rooftop_Cursed_Mat.mat", "_BaseMap", Rock + "rooftop_cursed_albedo.png", Xmas + "rooftop_cursed_albedo_Xmas.png", Day + "Rooftop_Stone_Cracked_Floor.png", Xmas + "rooftop_cursed_albedo_Xmas.png"),
            new(Mats + "Rooftop_Cursed_Mat.mat", "_BumpMap", Rock + "rooftop_cursed_normal.png", SnowNormal, Day + "Rooftop_Stone_Cracked_Floor_Normal.png", SnowNormal),
            new(Mats + "Rooftop_Pit_Cursed_Mat.mat", "_BaseMap", Rock + "rooftop_pit_cursed_albedo.png", Xmas + "rooftop_pit_cursed_albedo_Xmas.png", Day + "Rooftop_Stone_Pit_Floor.png", Xmas + "rooftop_pit_cursed_albedo_Xmas.png"),
            // the kit
            new(KitWall, "_BaseMap", OldKit + "rooftop_kit_wall_albedo.png", null, Wall, WallXmas),
            new(KitWall, "_BumpMap", OldKit + "rooftop_kit_wall_normal.png", null, WallNormal, WallNormal),
            new(Mats + "Rooftop_Kit_Floor_Mat.mat", "_BaseMap", OldKit + "rooftop_kit_floor_albedo.png", null, Day + "Rooftop_Stone_Floor.png", SnowFloor),
            new(Mats + "Rooftop_Kit_Floor_Mat.mat", "_BumpMap", OldKit + "rooftop_kit_floor_normal.png", null, Day + "Rooftop_Stone_Floor_Normal.png", SnowNormal),
            new(Mats + "Rooftop_Kit_Plaza_Mat.mat", "_BaseMap", OldKit + "rooftop_kit_plaza_albedo.png", null, Day + "Rooftop_Stone_Plaza.png", SnowFloor),
            new(Mats + "Rooftop_Kit_Plaza_Mat.mat", "_BumpMap", OldKit + "rooftop_kit_plaza_normal.png", null, Day + "Rooftop_Stone_Plaza_Normal.png", SnowNormal),
            // worn at Christmas only
            new(XmasMats + "Rooftop_Gate_Snow_Mat_Xmas.mat", "_BaseMap", Xmas + "rooftop_wall_albedo_Xmas.png", null, WallXmas, null),
            new(XmasMats + "Rooftop_Gate_Snow_Mat_Xmas.mat", "_BumpMap", Xmas + "rooftop_wall_normal_Xmas.png", null, WallNormal, null),
            new(XmasMats + "Rooftop_Gate_Snow_Mat_Xmas.mat", "_EmissionMap", Rock + "rock_stylize_albedo.png", null, WallXmas, null),
            new(KitWallSnow, "_BaseMap", OldKit + "rooftop_kit_wall_albedo.png", null, WallXmas, null),
            new(KitWallSnow, "_MainTex", Xmas + "rooftop_wall_albedo_Xmas.png", null, WallXmas, null),
            new(KitWallSnow, "_BumpMap", OldKit + "rooftop_kit_wall_normal.png", null, WallNormal, null),
        };

        [MenuItem(MenuPath, false, 84)]
        public static void Run() => EditorUtility.DisplayDialog("New Rooftop Stone", Build(), "OK");

        [MenuItem(MenuPath + " Off", false, 85)]
        public static void RunOff() => EditorUtility.DisplayDialog("New Rooftop Stone", Off(), "OK");

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new stone on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var lost = Pictures.Select(p => Path.GetFileName(p.path)).Where(f => !File.Exists(Source + f)).ToList();
            if (lost.Count > 0) return Log("no " + string.Join(", ", lost) + " in " + Source + ": run paint_rooftop.py first.");
            var report = new StringBuilder(Tag + "\n");
            foreach (var p in Pictures) Bring(p.path, p.like, p.pc, p.quest, report);
            report.AppendLine($"  {Dress(true)} pictures on the materials.");

            // the kit's walls get their snow on top at Christmas (the live rooftop has its snow caps)
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var wall = Load<Material>(KitWall);
            var slots = ThemeTreePiecesSnowMenu.SlotsWearing(Load<GameObject>(KitRooftop), wall);
            var snow = Load<Material>(KitWallSnow);
            var specs = slots.Select(s => new ThemeSwap { path = s.part, component = "Renderer", property = $"m_Materials.Array.data[{s.slot}]", kind = ThemeValueKind.Object, themeObject = snow, note = Note }).ToList();
            if (specs.Count > 0) ThemeMenu.SetRows(pack, KitRooftop, specs);
            report.AppendLine($"  {pack.swaps.Count(r => r.note == Note && r.asset is GameObject)} kit walls get snow at Christmas.");
            report.AppendLine($"  {GatePaint(true)} gate parts in plain iron and stone.");
            AssetDatabase.SaveAssets();
            return Log(report.ToString());
        }

        /// <summary>The old stone again. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var walls = pack.swaps.Where(r => r.note == Note && r.asset is GameObject).ToList();
            int n = ThemeMenu.RemoveRows(pack, walls), m = Dress(false), g = GatePaint(false);
            AssetDatabase.SaveAssets();
            return Log($"{Tag} off: {m} pictures as before, {n} snowy kit walls gone, {g} gate parts in the wall's stone again.");
        }

        // Puts each material's pictures on, and what the theme swaps them for.
        private static int Dress(bool now)
        {
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            bool christmas = ThemeMenu.Current == pack.themeName;
            int n = 0;
            foreach (var w in Wears)
            {
                var mat = Load<Material>(w.mat);
                var day = Load<Texture>(now ? w.newDay : w.oldDay);
                string xmasPath = now ? w.newXmas : w.oldXmas;
                var xmas = xmasPath == null ? null : Load<Texture>(xmasPath);
                foreach (string prop in w.prop == "_BaseMap" && mat.HasProperty("_MainTex") && !Wears.Any(o => o.mat == w.mat && o.prop == "_MainTex") ? new[] { "_BaseMap", "_MainTex" } : new[] { w.prop })
                {
                    var row = pack.swaps.FirstOrDefault(r => r.asset == mat && r.property == prop);
                    if (xmas == null)
                    {
                        // (A row of ours goes with the new stone; a material that never had one doesn't get one.)
                        if (row != null && row.note == Note) pack.swaps.Remove(row);
                    }
                    else
                    {
                        if (row == null) pack.swaps.Add(row = new ThemeSwap { asset = mat, property = prop, kind = ThemeValueKind.Object, note = Note });
                        row.halloweenObject = day;
                        row.themeObject = xmas;
                    }
                    var wear = christmas && xmas != null ? xmas : day;
                    if (mat.GetTexture(prop) == wear) continue;
                    mat.SetTexture(prop, wear);
                    n++;
                }
                EditorUtility.SetDirty(mat);
            }
            EditorUtility.SetDirty(pack);
            return n;
        }

        // The gates' bars and stone pumpkins on both rooftops: their own paints, or the wall's again. Their Christmas rows are
        // the ones of the gate snow menu.
        private static int GatePaint(bool now)
        {
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            bool christmas = ThemeMenu.Current == pack.themeName;
            int n = 0;
            if (now) foreach (var g in GateParts) { Paint(g.day, WallMat, g.picture, g.dayColour); Paint(g.xmas, GateSnow, g.picture, g.xmasColour); }
            foreach (string rooftop in new[] { LiveRooftop, KitRooftop })
            {
                const string slot = "m_Materials.Array.data[0]";
                var specs = new List<ThemeSwap>();
                var days = new List<Material>();
                foreach (var g in GateParts)
                    for (int i = 0; i < Gates; i++)
                    {
                        specs.Add(new ThemeSwap { path = string.Format(g.part, i), component = "Renderer", property = slot, kind = ThemeValueKind.Object, themeObject = Load<Material>(now ? g.xmas : GateSnow) });
                        days.Add(Load<Material>(now ? g.day : WallMat));
                    }
                var rows = ThemeMenu.SetRows(pack, rooftop, specs);
                for (int i = 0; i < rows.Count; i++) { rows[i].halloweenObject = days[i]; rows[i].halloweenWasOverride = now; n++; }
                EditorUtility.SetDirty(pack);
                if (christmas) continue;
                var root = PrefabUtility.LoadPrefabContents(rooftop);
                try
                {
                    for (int i = 0; i < rows.Count; i++)
                    {
                        var so = new SerializedObject(ThemeMenu.FindPart(root.transform, rows[i].path).GetComponent<Renderer>());
                        var p = so.FindProperty(slot);
                        if (!now && p.prefabOverride) PrefabUtility.RevertPropertyOverride(p, InteractionMode.AutomatedAction);
                        else { p.objectReferenceValue = days[i]; so.ApplyModifiedPropertiesWithoutUndo(); }
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, rooftop);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            return n;
        }

        // A plain paint made from another material: its picture (or none) and colour, no bumps. One that exists is left alone.
        private static void Paint(string path, string from, string picture, Color colour)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var m = new Material(Load<Material>(from));
            var tex = picture == null ? null : Load<Texture>(picture);
            foreach (string p in new[] { "_BaseMap", "_MainTex" }) if (m.HasProperty(p)) m.SetTexture(p, tex);
            foreach (string p in new[] { "_BumpMap", "_EmissionMap" }) if (m.HasProperty(p)) m.SetTexture(p, null);
            foreach (string p in new[] { "_BaseColor", "_Color" }) if (m.HasProperty(p)) m.SetColor(p, colour);
            m.DisableKeyword("_NORMALMAP");
            AssetDatabase.CreateAsset(m, path);
        }

        // A picture from the workshop, with the import settings of the one it stands in for.
        private static void Bring(string path, string like, int pc, int quest, StringBuilder report)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string from = Source + Path.GetFileName(path);
            bool changed = !File.Exists(path) || !File.ReadAllBytes(from).SequenceEqual(File.ReadAllBytes(path));
            if (changed)
            {
                File.Copy(from, path, true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                report.AppendLine("  " + path);
            }
            var to = (TextureImporter)AssetImporter.GetAtPath(path);
            var old = (TextureImporter)AssetImporter.GetAtPath(like);
            if (to.maxTextureSize == pc && to.textureType == old.textureType && to.anisoLevel == old.anisoLevel && to.GetPlatformTextureSettings("Android").maxTextureSize == quest) return;
            var settings = new TextureImporterSettings();
            old.ReadTextureSettings(settings);
            to.SetTextureSettings(settings);
            to.maxTextureSize = pc;
            foreach (string platform in new[] { "Standalone", "Android" })
            {
                var p = old.GetPlatformTextureSettings(platform);
                p.maxTextureSize = platform == "Android" ? quest : pc;
                to.SetPlatformTextureSettings(p);
            }
            to.SaveAndReimport();
        }

        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("no " + path);

        private static string Log(string s)
        {
            if (!s.StartsWith(Tag)) s = Tag + " " + s;
            Debug.Log(s);
            return s;
        }
    }
}
