using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 12 Tree Pieces Snow (user, 2026-12-08 night: "Snow the tree's broken
    /// pieces too"). Run it on Halloween (it records the Halloween values); safe to run again.
    /// - Material: Themes/Christmas/Materials/Pumpkin_Tree_Drop_Snow_Mat_Xmas, a copy of the tree's own bark
    ///   (Materials/Pumpkin_Tree_Green_Mat: same textures, normal map and glow) drawn with 429/Xmas Snow Lit with its
    ///   "Snow On Top" on: snow lies wherever a piece's surface faced up on the standing tree, with a ragged edge, and it
    ///   stays on the piece as it tumbles (the pieces keep the tree's own up). The bark shows on the sides and below.
    ///   The snow covers the bark's glow; the rest still glows.
    /// - Rows (note "Tree Pieces Snow"): every renderer slot of Prefabs/Items/Broken_Stuffs/Pumpkin_Tree_Drop that wears the
    ///   bark gets the snowy copy at Christmas. The standing tree is not touched.
    /// Tune the look on the material (Snow On Top: Starts At / Full At / Ragged Edge / Colour) or here, then run again.
    /// </summary>
    public static class ThemeTreePiecesSnowMenu
    {
        private const string Tag = "[Tree Pieces Snow]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/12 Tree Pieces Snow";
        public const string Note = "Tree Pieces Snow";
        public const string DropPrefab = "Assets/Prefabs/Items/Broken_Stuffs/Pumpkin_Tree_Drop.prefab";
        public const string BarkMatPath = "Assets/Materials/Pumpkin_Tree_Green_Mat.mat";
        public const string SnowMatPath = ChristmasThemeSetup.MaterialsFolder + "/Pumpkin_Tree_Drop_Snow_Mat_Xmas.mat";

        // The snow on top (the shader's defaults, written down so a re-run puts them back).
        public const float TopFrom = 0.6f;   // starts where the surface faces 53 degrees from straight up (the trunk, leaning back ~25 degrees, stays bare)
        public const float TopTo = 0.72f;    // full where it faces within 44 degrees of straight up (a crisp edge: snowy or bare, little grey)
        public const float TopNoise = 0.3f;  // how ragged the edge is
        private static readonly Color TopColour = new(0.88f, 0.91f, 0.96f, 1f);

        [MenuItem(MenuPath, false, 51)]
        private static void Menu() => Build(false);

        /// <summary>Makes the snowy bark and the rows (DryRun: only reports). Returns the report.</summary>
        public static string Build(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween).");
            var report = new StringBuilder($"{Tag}{(dryRun ? " (dry run)" : "")}:\n");
            var bark = AssetDatabase.LoadAssetAtPath<Material>(BarkMatPath);
            var drop = AssetDatabase.LoadAssetAtPath<GameObject>(DropPrefab);
            var shader = Shader.Find(XmasSnowSetup.ShaderName);
            if (bark == null) return Log("missing " + BarkMatPath);
            if (drop == null) return Log("missing " + DropPrefab);
            if (shader == null) return Log("missing shader " + XmasSnowSetup.ShaderName);

            // the slots that wear the bark
            var slots = SlotsWearing(drop, bark);
            report.AppendLine($"  {DropPrefab}: {slots.Count} slots wear {bark.name}");
            if (slots.Count == 0) return Log(report + "  nothing to do.");
            if (dryRun)
            {
                report.AppendLine($"  would make {SnowMatPath} and {slots.Count} rows");
                Debug.Log(report.ToString());
                return report.ToString();
            }

            var mat = SnowTopCopy(bark, SnowMatPath, TopFrom, TopTo, TopNoise, TopColour, null, out bool create);
            report.AppendLine($"  {(create ? "made" : "updated")} {SnowMatPath} ({shader.name}, snow on top {TopFrom}..{TopTo}, ragged {TopNoise})");

            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var specs = slots.Select(s => new ThemeSwap
            {
                path = s.part, component = "Renderer", property = $"m_Materials.Array.data[{s.slot}]",
                kind = ThemeValueKind.Object, themeObject = mat, note = Note
            }).ToList();
            var want = new HashSet<string>(specs.Select(s => KeyOf(drop, s.path, s.component, s.property)));
            var old = pack.swaps.Where(r => r.note == Note && !want.Contains(KeyOf(r.asset, r.path, r.component, r.property))).ToList();
            if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
            ThemeMenu.SetRows(pack, DropPrefab, specs);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {specs.Count} rows. The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            Debug.Log(report.ToString());
            return report.ToString();
        }

        /// <summary>Every (part, slot) of the prefab whose material is m (filter: which renderers count; null = all).</summary>
        public static List<(string part, int slot)> SlotsWearing(GameObject prefab, Material m, System.Func<Renderer, bool> filter = null)
        {
            var slots = new List<(string part, int slot)>();
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (filter != null && !filter(r)) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == m) slots.Add((ThemeMenu.PathOf(r.transform, prefab.transform), i));
            }
            return slots;
        }

        /// <summary>Makes or refreshes a copy of source at path on 429/Xmas Snow Lit with its Snow On Top on (no palette
        /// snow). textures: shader texture properties to set on the copy (e.g. the Christmas look of a material that a
        /// theme row re-textures; the menus run on Halloween, so the copy would get the Halloween ones). Saved.</summary>
        public static Material SnowTopCopy(Material source, string path, float from, float to, float noise, Color colour,
                                           IDictionary<string, Texture> textures, out bool created)
        {
            var shader = Shader.Find(XmasSnowSetup.ShaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            created = mat == null;
            if (created) mat = new Material(source);
            else mat.CopyPropertiesFromMaterial(source);
            mat.name = System.IO.Path.GetFileNameWithoutExtension(path);
            int queue = source.renderQueue;
            mat.shader = shader;
            mat.renderQueue = queue;
            if (textures != null) foreach (var kv in textures) if (mat.HasProperty(kv.Key)) mat.SetTexture(kv.Key, kv.Value);
            XmasSnowSetup.FixImports();
            mat.SetTexture("_SnowMask", null);   // black: no palette snow, only the snow on top
            mat.SetTexture("_SnowDetail", AssetDatabase.LoadAssetAtPath<Texture2D>(XmasSnowSetup.TilePng));
            mat.SetTexture("_SnowNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(XmasSnowSetup.TileNormalPng));
            mat.SetFloat("_SnowTiling", XmasSnowSetup.Tiling);
            mat.SetFloat("_SnowStrength", XmasSnowSetup.Strength);
            mat.SetFloat("_SnowNormalStrength", XmasSnowSetup.Bumps);
            mat.SetFloat("_SnowSparkle", XmasSnowSetup.Sparkle);
            mat.SetFloat("_SnowUseRest", 0f);  // plain meshes: their empty uv4/uv5 can read back other data (the tangents)
            mat.SetFloat("_SnowTop", 1f);
            mat.SetVector("_SnowTopUp", new Vector4(0f, 1f, 0f, 0f));
            mat.SetFloat("_SnowTopFrom", from);
            mat.SetFloat("_SnowTopTo", to);
            mat.SetFloat("_SnowTopNoise", noise);
            mat.SetColor("_SnowTopColor", colour);
            if (!AssetDatabase.IsValidFolder(ChristmasThemeSetup.MaterialsFolder))
                AssetDatabase.CreateFolder(ChristmasThemeSetup.Folder, "Materials");
            if (created) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        internal static string KeyOf(Object asset, string path, string component, string property) =>
            (asset != null ? asset.GetInstanceID().ToString() : "null") + "|" + path + "|" + component + "|" + property;

        private static string Log(string message)
        {
            string s = message.StartsWith(Tag) ? message : $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
