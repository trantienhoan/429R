using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 13 Rooftop Gate Snow (user, 2026-12-08 night: "snow the pumpkin gate.
    /// leave the tree"). Run it on Halloween (it records the Halloween values); safe to run again.
    /// - Material: Themes/Christmas/Materials/Rooftop_Gate_Snow_Mat_Xmas, a copy of Materials/Rooftop_Wall_Mat with its
    ///   Christmas textures (the crack-free rooftop_wall_albedo_Xmas + rooftop_wall_normal_Xmas, read from the wall
    ///   material's own theme rows) on 429/Xmas Snow Lit with "Snow On Top" on: snow on the stone pumpkin's top, the
    ///   arch's crown and the tops of the bars, where they face up.
    /// - Rows (note "Rooftop Gate Snow"): the 4 pumpkin gates (Stone_Pumpkin_Gate.000-.003: the pumpkin, its Round_Gate arch
    ///   and its Gate bars) in Rooftop_Base_Kit and Rooftop_Base_Z, and the arch's broken pieces (Round_Gate.000_Drop; the
    ///   snow stays on the side that was up, like the tree's pieces). The pumpkin's own broken pieces are already snowball
    ///   chunks (Christmas Setup > 1). The walls keep Rooftop_Wall_Mat (they have their snow caps).
    /// </summary>
    public static class ThemeGateSnowMenu
    {
        private const string Tag = "[Rooftop Gate Snow]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/13 Rooftop Gate Snow";
        public const string Note = "Rooftop Gate Snow";
        public const string WallMatPath = "Assets/Materials/Rooftop_Wall_Mat.mat";
        public const string SnowMatPath = ChristmasThemeSetup.MaterialsFolder + "/Rooftop_Gate_Snow_Mat_Xmas.mat";
        private static readonly string[] Rooftops = { "Assets/Prefabs/Bases/Rooftop_Base_Kit.prefab", "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab" };
        private const string ArchDrop = "Assets/Prefabs/Items/Broken_Stuffs/Round_Gate.000_Drop.prefab";
        private const string GatePart = "Stone_Pumpkin_Gate";

        // The snow on top (the stone's flat tops and the arch's crown).
        public const float TopFrom = 0.55f;  // starts where the surface faces 57 degrees from straight up
        public const float TopTo = 0.7f;     // full where it faces within 46 degrees of straight up
        public const float TopNoise = 0.3f;  // how ragged the edge is
        private static readonly Color TopColour = new(0.88f, 0.91f, 0.96f, 1f);

        [MenuItem(MenuPath, false, 52)]
        private static void Menu() => Build(false);

        /// <summary>Makes the snowy gate stone and the rows (DryRun: only reports). Returns the report.</summary>
        public static string Build(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween).");
            var report = new StringBuilder($"{Tag}{(dryRun ? " (dry run)" : "")}:\n");
            var wall = AssetDatabase.LoadAssetAtPath<Material>(WallMatPath);
            if (wall == null) return Log("missing " + WallMatPath);
            if (Shader.Find(XmasSnowSetup.ShaderName) == null) return Log("missing shader " + XmasSnowSetup.ShaderName);
            var pack = ThemeMenu.Pack(ThemeState.Christmas);

            // the wall's Christmas textures, from its own rows
            var textures = new Dictionary<string, Texture>();
            foreach (var r in pack.swaps)
                if (r.asset == wall && r.themeObject is Texture t && string.IsNullOrEmpty(r.path)) textures[r.property] = t;
            report.AppendLine("  Christmas wall textures: " + (textures.Count == 0 ? "none (the copy keeps the Halloween ones)"
                : string.Join(", ", textures.Select(kv => kv.Key + " = " + kv.Value.name))));

            // where the gates are
            var plans = new List<(string prefab, List<(string part, int slot)> slots)>();
            foreach (var path in Rooftops)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (root == null) { report.AppendLine("  missing " + path); continue; }
                var slots = ThemeTreePiecesSnowMenu.SlotsWearing(root, wall,
                    r => ThemeMenu.PathOf(r.transform, root.transform).Split('/').Any(p => p.StartsWith(GatePart)));
                plans.Add((path, slots));
            }
            var drop = AssetDatabase.LoadAssetAtPath<GameObject>(ArchDrop);
            if (drop != null) plans.Add((ArchDrop, ThemeTreePiecesSnowMenu.SlotsWearing(drop, wall)));
            else report.AppendLine("  missing " + ArchDrop);
            foreach (var p in plans) report.AppendLine($"  {p.prefab}: {p.slots.Count} slots wear {wall.name}");
            int total = plans.Sum(p => p.slots.Count);
            if (total == 0) return Log(report + "  nothing to do.");
            if (dryRun)
            {
                report.AppendLine($"  would make {SnowMatPath} and {total} rows");
                Debug.Log(report.ToString());
                return report.ToString();
            }

            var mat = ThemeTreePiecesSnowMenu.SnowTopCopy(wall, SnowMatPath, TopFrom, TopTo, TopNoise, TopColour, textures, out bool created);
            report.AppendLine($"  {(created ? "made" : "updated")} {SnowMatPath} (snow on top {TopFrom}..{TopTo}, ragged {TopNoise})");

            var want = new HashSet<string>();
            var specsBy = new List<(string prefab, List<ThemeSwap> specs)>();
            foreach (var p in plans)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p.prefab);
                var specs = p.slots.Select(s => new ThemeSwap
                {
                    path = s.part, component = "Renderer", property = $"m_Materials.Array.data[{s.slot}]",
                    kind = ThemeValueKind.Object, themeObject = mat, note = Note
                }).ToList();
                foreach (var s in specs) want.Add(ThemeTreePiecesSnowMenu.KeyOf(asset, s.path, s.component, s.property));
                specsBy.Add((p.prefab, specs));
            }
            var old = pack.swaps.Where(r => r.note == Note && !want.Contains(ThemeTreePiecesSnowMenu.KeyOf(r.asset, r.path, r.component, r.property))).ToList();
            if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
            foreach (var p in specsBy) if (p.specs.Count > 0) ThemeMenu.SetRows(pack, p.prefab, p.specs);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {total} rows. The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            Debug.Log(report.ToString());
            return report.ToString();
        }

        private static string Log(string message)
        {
            string s = message.StartsWith(Tag) ? message : $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
