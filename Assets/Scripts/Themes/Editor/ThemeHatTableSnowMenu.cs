using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 14 Hat Table Snow (user, 2026-12-09: the magic hat tables "go up from
    /// the snow, help me snow the table surface"). Run it on Halloween (it records the Halloween values); safe to run again.
    /// - The bedroom's Lair_Hat_Table and the living room's Lair_LR_Hat_Table wear snowy copies of their materials at
    ///   Christmas (429/Xmas Snow Lit with "Snow On Top" on): snow on the table top only. Their lower shelf (0.16 m) and the
    ///   rails under the top (0.52 m) face up too, so the copies have "Only Above" 0.555 m (the top is at 0.58 m).
    ///   Materials: Hat_Table_Wood_Snow_Mat_Xmas (Lair_Wood_Aged_Mat) and Hat_Table_Cloth_Snow_Mat_Xmas (Sofa_Furniture_Mat,
    ///   the living room table's inlay).
    /// - Their broken pieces (Lair_Hat_Table_Drop, Lair_LR_Hat_Table_Drop): the top piece (Livingroom_Table_2_Drop.000)
    ///   wears Hat_Table_Top_Snow_Mat_Xmas (no height limit: its only up face is the top); the rails, legs and shelf
    ///   stay wood, as they were under the top.
    /// - Rows: note "Hat Table Snow". Theme > Christmas puts them on.
    /// </summary>
    public static class ThemeHatTableSnowMenu
    {
        private const string Tag = "[Hat Table Snow]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/14 Hat Table Snow";
        public const string Note = "Hat Table Snow";
        private const string WoodPath = "Assets/Materials/Lair/Lair_Wood_Aged_Mat.mat";
        private const string ClothPath = "Assets/Materials/Sofa_Furniture_Mat.mat";
        public const string WoodSnowPath = ChristmasThemeSetup.MaterialsFolder + "/Hat_Table_Wood_Snow_Mat_Xmas.mat";
        public const string ClothSnowPath = ChristmasThemeSetup.MaterialsFolder + "/Hat_Table_Cloth_Snow_Mat_Xmas.mat";
        public const string TopPieceSnowPath = ChristmasThemeSetup.MaterialsFolder + "/Hat_Table_Top_Snow_Mat_Xmas.mat";
        private static readonly string[] Tables = { "Assets/Prefabs/Lair/Lair_Hat_Table.prefab", "Assets/Prefabs/Lair/Lair_LR_Hat_Table.prefab" };
        private static readonly string[] Drops = { "Assets/Prefabs/Lair/Lair_Hat_Table_Drop.prefab", "Assets/Prefabs/Lair/Lair_LR_Hat_Table_Drop.prefab" };
        private const string TopPiece = ".000";

        public const float TopFrom = 0.55f;   // starts where the surface faces 57 degrees from straight up
        public const float TopTo = 0.7f;      // full where it faces within 46 degrees of straight up
        public const float TopNoise = 0.3f;   // how ragged the edge is
        public const float OnlyAbove = 0.555f; // object height (m): the top is at 0.58, the rails at 0.52, the shelf at 0.16
        private static readonly Color TopColour = new(0.88f, 0.91f, 0.96f, 1f);

        [MenuItem(MenuPath, false, 53)]
        private static void Menu() => Build(false);

        /// <summary>Makes the snowy table materials and the rows (DryRun: only reports). Returns the report.</summary>
        public static string Build(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween).");
            var report = new StringBuilder($"{Tag}{(dryRun ? " (dry run)" : "")}:\n");
            var wood = FindMaterial(WoodPath, "Lair_Wood_Aged_Mat");
            var cloth = FindMaterial(ClothPath, "Sofa_Furniture_Mat");
            if (wood == null) return Log("missing Lair_Wood_Aged_Mat");
            if (cloth == null) return Log("missing Sofa_Furniture_Mat");
            if (Shader.Find(XmasSnowSetup.ShaderName) == null) return Log("missing shader " + XmasSnowSetup.ShaderName);
            var pack = ThemeMenu.Pack(ThemeState.Christmas);

            // what goes where: (prefab, part, slot, which snowy copy)
            var plans = new List<(string prefab, string part, int slot, string matPath)>();
            foreach (var path in Tables)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (root == null) { report.AppendLine("  missing " + path); continue; }
                foreach (var s in ThemeTreePiecesSnowMenu.SlotsWearing(root, wood)) plans.Add((path, s.part, s.slot, WoodSnowPath));
                foreach (var s in ThemeTreePiecesSnowMenu.SlotsWearing(root, cloth)) plans.Add((path, s.part, s.slot, ClothSnowPath));
            }
            foreach (var path in Drops)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (root == null) { report.AppendLine("  missing " + path); continue; }
                foreach (var s in ThemeTreePiecesSnowMenu.SlotsWearing(root, wood, r => r.name.EndsWith(TopPiece)))
                    plans.Add((path, s.part, s.slot, TopPieceSnowPath));
            }
            foreach (var g in plans.GroupBy(p => p.prefab))
                report.AppendLine($"  {g.Key}: " + string.Join(", ", g.Select(p => $"{p.part}[{p.slot}] -> {System.IO.Path.GetFileNameWithoutExtension(p.matPath)}")));
            if (plans.Count == 0) return Log(report + "  nothing to do.");
            if (dryRun)
            {
                report.AppendLine($"  would make 3 materials and {plans.Count} rows");
                Debug.Log(report.ToString());
                return report.ToString();
            }

            var mats = new Dictionary<string, Material>
            {
                [WoodSnowPath] = Copy(pack, wood, WoodSnowPath, OnlyAbove, report),
                [ClothSnowPath] = Copy(pack, cloth, ClothSnowPath, OnlyAbove, report),
                [TopPieceSnowPath] = Copy(pack, wood, TopPieceSnowPath, -1000f, report),
            };

            var want = new HashSet<string>();
            var specsBy = new List<(string prefab, List<ThemeSwap> specs)>();
            foreach (var g in plans.GroupBy(p => p.prefab))
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(g.Key);
                var specs = g.Select(p => new ThemeSwap
                {
                    path = p.part, component = "Renderer", property = $"m_Materials.Array.data[{p.slot}]",
                    kind = ThemeValueKind.Object, themeObject = mats[p.matPath], note = Note
                }).ToList();
                foreach (var s in specs) want.Add(ThemeTreePiecesSnowMenu.KeyOf(asset, s.path, s.component, s.property));
                specsBy.Add((g.Key, specs));
            }
            var old = pack.swaps.Where(r => r.note == Note && !want.Contains(ThemeTreePiecesSnowMenu.KeyOf(r.asset, r.path, r.component, r.property))).ToList();
            if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
            foreach (var p in specsBy) ThemeMenu.SetRows(pack, p.prefab, p.specs);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {plans.Count} rows. The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            Debug.Log(report.ToString());
            return report.ToString();
        }

        /// <summary>A snow-on-top copy of source with the Christmas textures its own rows give it (the menus run on Halloween).</summary>
        private static Material Copy(ThemePack pack, Material source, string path, float onlyAbove, StringBuilder report)
        {
            var textures = new Dictionary<string, Texture>();
            foreach (var r in pack.swaps)
                if (r.asset == source && r.themeObject is Texture t && string.IsNullOrEmpty(r.path)) textures[r.property] = t;
            var mat = ThemeTreePiecesSnowMenu.SnowTopCopy(source, path, TopFrom, TopTo, TopNoise, TopColour, textures, out bool created);
            mat.SetFloat("_SnowTopAbove", onlyAbove);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            report.AppendLine($"  {(created ? "made" : "updated")} {path} (from {source.name}, only above {onlyAbove} m" +
                              (textures.Count > 0 ? ", Christmas " + string.Join(", ", textures.Keys) : "") + ")");
            return mat;
        }

        private static Material FindMaterial(string path, string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var guid = AssetDatabase.FindAssets(name + " t:Material").FirstOrDefault(g =>
                System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static string Log(string message)
        {
            string s = message.StartsWith(Tag) ? message : $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
