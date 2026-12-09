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
    /// Tools > 429 Game > Theme > Christmas Setup > 17 Spider Model 3 Snow (user, 2026-12-09: the snow edge on the spiders
    /// stepped on a straight line; "round it", then "fix those too" for the white and green spiders). Safe to run again,
    /// on either theme.
    /// The 3 spider model versions share one texture, but Spider_Smol_3 has its own UV layout, and the snow was painted for
    /// Spider_Smol, so on model 3 the snow stopped at a mesh edge. Model 3 gets its own textures, painted for it alone
    /// (Spider_Enemy_Pumpkin_V3[_Green]_Color/_Normal_Xmas: Exports/Xmas/tools/snow_bugs_blender, see the README), on
    /// Spider_Smol_3_Pumpkin[_Green]_Mat_Xmas (copies of Spider_Smol_Pumpkin[_Green]_Mat), put on every Spider_Smol_3
    /// renderer slot of the game's prefabs that wears the white or green look, where that slot is set (Spider_Smarter,
    /// Spider_Boss, Spider_Fat, Spider_Small; their variants and copies follow). Rows: note "Spider Model 3".
    /// The red mini bosses' model 3 is menu 16's.
    /// </summary>
    public static class ThemeSpiderModel3Menu
    {
        private const string Tag = "[Spider Model 3 Snow]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/17 Spider Model 3 Snow";
        public const string Note = "Spider Model 3";
        private const string Bugs = "Assets/Themes/Christmas/Textures/Bugs";
        private const string Model3 = "Spider_Smol_3";
        private static readonly string[] Looks = { "", "_Green" };

        [MenuItem(MenuPath, false, 56)]
        private static void Menu() => Build();

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + ":\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);

            // the shared look's material (or model 3's own, on a second run) -> model 3's own
            var own = new Dictionary<Material, Material>();
            foreach (var look in Looks)
            {
                var shared = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Spider_Smol_Pumpkin{look}_Mat.mat");
                var mat = Model3Material(look, shared, report);
                if (shared == null || mat == null) continue;
                own[shared] = mat;
                own[mat] = mat;
            }
            if (own.Count == 0) return Log(report.ToString());

            int rows = 0;
            foreach (var path in ChristmasThemeSetup.UsedPrefabs())
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) continue;
                var specs = new List<ThemeSwap>();
                foreach (var r in asset.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (r.name != Model3 && (r.sharedMesh == null || r.sharedMesh.name != Model3)) continue;
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string prop = $"m_Materials.Array.data[{i}]";
                        if (mats[i] == null || !own.TryGetValue(mats[i], out var to)) continue;
                        if (!ChristmasThemeSetup.AuthoredHere(r, prop, out _)) continue; // follows the prefab it comes from
                        specs.Add(new ThemeSwap { path = ThemeMenu.PathOf(r.transform, asset.transform), component = "Renderer", property = prop,
                                                  kind = ThemeValueKind.Object, themeObject = to, note = Note + ": " + to.name });
                    }
                }
                if (specs.Count == 0) continue;
                ThemeMenu.SetRows(pack, path, specs);
                rows += specs.Count;
                report.AppendLine($"  {Path.GetFileNameWithoutExtension(path)}: {string.Join(", ", specs.Select(s => s.path + " -> " + ((Material)s.themeObject).name))}");
            }
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {rows} rows, note '{Note}' (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        /// <summary>Model 3's material for a look: made from the shared one once, its textures set on every run.</summary>
        private static Material Model3Material(string look, Material shared, StringBuilder report)
        {
            string texPath = $"{Bugs}/Spider_Enemy_Pumpkin_V3{look}_Color_Xmas.png";
            string nrmPath = $"{Bugs}/Spider_Enemy_Pumpkin_V3{look}_Normal_Xmas.png";
            string matPath = $"{ChristmasThemeSetup.MaterialsFolder}/Spider_Smol_3_Pumpkin{look}_Mat_Xmas.mat";
            if (shared == null) { report.AppendLine($"  missing Spider_Smol_Pumpkin{look}_Mat"); return null; }
            if (!File.Exists(texPath)) { report.AppendLine($"  missing {texPath} (Exports/Xmas/tools/snow_bugs_blender/README.md)"); return null; }
            foreach (var (from, to) in new[] { ($"{Bugs}/Spider_Enemy_Pumpkin{look}_Color_Xmas.png", texPath), ($"{Bugs}/Spider_Enemy_Pumpkin{look}_Normal_Xmas.png", nrmPath) })
            {
                if (!File.Exists(to)) continue;
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(to) == null) AssetDatabase.ImportAsset(to);
                if (ChristmasThemeSetup.CopyTextureSettings(from, to)) report.AppendLine("  import settings: " + Path.GetFileName(to));
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            if (tex == null) { report.AppendLine("  could not load " + texPath); return null; }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool made = mat == null;
            if (made)
            {
                mat = new Material(shared) { name = Path.GetFileNameWithoutExtension(matPath) };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shared.shader;
                mat.CopyPropertiesFromMaterial(shared);
            }
            mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (nrm != null && mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", nrm); mat.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(mat);
            report.AppendLine($"  {mat.name}: {(made ? "made" : "updated")} ({tex.name}{(nrm != null ? " + " + nrm.name : "")})");
            return mat;
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
