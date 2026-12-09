using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 16 Mini Boss Look (user, 2026-12-09: "Bugs and mini bosses" get a
    /// Christmas look, and "remove the snowball and skull on Mini Bosses Pumpkinbutt"). Safe to run again, on either theme.
    /// - Makes &lt;Bug&gt;_Smol_Red_Mat_Xmas (Themes/Christmas/Materials) for the spider, cockroach and bee: a copy of the
    ///   bug's _Green snow material (its eye glow) wearing &lt;Bug&gt;_Enemy_Pumpkin_Red_Color_Xmas + _Red_Normal_Xmas,
    ///   the green snow look turned Christmas red with smooth snow caps (Exports/Xmas/tools/snow_bugs_blender/red_minibosses.py).
    /// - The two secret Giants and the three PumpkinButt mini bosses wear it on Christmas: one row per renderer slot that
    ///   wears the plain &lt;Bug&gt;_Smol_Mat (Halloween keeps the old brown look). Same meshes and UVs as the pumpkin bugs.
    /// - Spider_Smol_3 (the third spider model version) has its own UV layout, so it gets Spider_Smol_3_Red_Mat_Xmas with
    ///   Spider_Enemy_Pumpkin_Red_V3_* painted for it alone (user 2026-12-09: the snow edge stepped on a straight mesh edge;
    ///   "round it"). Any bug with a Red_V3 texture gets this for its *_3 renderers.
    /// - The PumpkinButt bosses' butt (pumpkin_4, which Christmas turns into the Snow_Butt snowball) and their skulls
    ///   (Skull, Skull_Mask.000; any object named Skull* that is on) are hidden on Christmas.
    /// Rows: note "Mini Boss Look".
    /// </summary>
    public static class ThemeMiniBossMenu
    {
        private const string Tag = "[Mini Boss Look]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/16 Mini Boss Look";
        public const string Note = "Mini Boss Look";
        private const string BugTextures = "Assets/Themes/Christmas/Textures/Bugs";
        private static readonly string[] Bugs = { "Spider", "Cockroach", "Bee" };
        private const string Smarter = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private static readonly string[] Giants = { Smarter + "Spider_Giant.prefab", Smarter + "Cockroach_Giant.prefab" };
        private static readonly string[] Butts =
        {
            Smarter + "Spider_Boss_PumpkinButt.prefab", Smarter + "Cockroach_Boss_PumpkinButt.prefab", Smarter + "Bee_Boss_PumpkinButt.prefab",
        };
        private const string ButtPart = "pumpkin_4";

        [MenuItem(MenuPath, false, 55)]
        private static void Menu() => Build();

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + ":\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);

            // plain or red material -> the red one
            var red = new Dictionary<Material, Material>();
            var v3 = new Dictionary<Material, Material>(); // red -> the *_3 version's red
            foreach (var bug in Bugs)
            {
                var mat = RedMaterial(bug, report);
                var plain = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{bug}_Smol_Mat.mat");
                if (mat == null || plain == null) { report.AppendLine($"  {bug}: skipped (missing {(mat == null ? "red material" : bug + "_Smol_Mat")})"); continue; }
                red[plain] = mat;
                red[mat] = mat;
                // the *_3 model version's own texture, when there is one
                if (System.IO.File.Exists($"{BugTextures}/{bug}_Enemy_Pumpkin_Red_V3_Color_Xmas.png"))
                {
                    var mat3 = RedMaterial(bug, report, "_V3");
                    if (mat3 != null) { v3[mat] = mat3; red[mat3] = mat; }
                }
            }

            foreach (var path in Giants.Concat(Butts))
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) { report.AppendLine("  missing " + path); continue; }
                var specs = new List<ThemeSwap>();
                var said = new List<string>();
                foreach (var r in asset.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null || !red.TryGetValue(mats[i], out var to)) continue;
                        bool own3 = r.name.EndsWith("_3") && v3.TryGetValue(to, out var to3) && (to = to3) != null;
                        specs.Add(new ThemeSwap { path = ThemeMenu.PathOf(r.transform, asset.transform), component = "Renderer", property = $"m_Materials.Array.data[{i}]",
                                                  kind = ThemeValueKind.Object, themeObject = to, note = Note + ": red" });
                        said.Add(r.name + (own3 ? " (own texture)" : ""));
                    }
                }
                if (Butts.Contains(path))
                {
                    foreach (var t in asset.GetComponentsInChildren<Transform>(true))
                    {
                        if (t == asset.transform || (t.name != ButtPart && !t.name.StartsWith("Skull"))) continue;
                        string part = ThemeMenu.PathOf(t, asset.transform);
                        bool hasRow = pack.swaps.Any(w => w.asset == asset && w.path == part && w.property == "m_IsActive");
                        if (!hasRow && !t.gameObject.activeSelf) continue; // already off (the Skull_Mask_Boss spares)
                        specs.Add(new ThemeSwap { path = part, component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 0f, note = Note + ": hide" });
                        said.Add("hide " + t.name);
                    }
                }
                if (specs.Count == 0) { report.AppendLine($"  {System.IO.Path.GetFileNameWithoutExtension(path)}: nothing to do"); continue; }
                ThemeMenu.SetRows(pack, path, specs);
                report.AppendLine($"  {System.IO.Path.GetFileNameWithoutExtension(path)}: {specs.Count} rows ({string.Join(", ", said)})");
            }
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  rows: note '{Note}' (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        /// <summary>
        /// The bug's red Christmas material: made from its _Green snow material once, then its values set on every run
        /// (the colour, the snow normal map; the green one's eye glow and settings).
        /// </summary>
        private static Material RedMaterial(string bug, StringBuilder report, string tag = "")
        {
            string greenPath = $"Assets/Materials/{bug}_Smol_Pumpkin_Green_Mat.mat";
            string texPath = $"{BugTextures}/{bug}_Enemy_Pumpkin_Red{tag}_Color_Xmas.png";
            string fromTex = $"{BugTextures}/{bug}_Enemy_Pumpkin_Green_Color_Xmas.png";
            string greenNrm = $"{BugTextures}/{bug}_Enemy_Pumpkin_Green_Normal_Xmas.png";
            // the red look's own normal map (the snow caps smoothed: user 2026-12-09 "smoothen the white snow part"); the
            // green one when it isn't there
            string nrmPath = $"{BugTextures}/{bug}_Enemy_Pumpkin_Red{tag}_Normal_Xmas.png";
            if (!System.IO.File.Exists(nrmPath)) nrmPath = greenNrm;
            string matPath = $"{ChristmasThemeSetup.MaterialsFolder}/{bug}_Smol{(tag == "_V3" ? "_3" : "")}_Red_Mat_Xmas.mat";
            var green = AssetDatabase.LoadAssetAtPath<Material>(greenPath);
            if (green == null) { report.AppendLine("  missing " + greenPath); return null; }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(texPath) == null) AssetDatabase.ImportAsset(texPath);
            if (ChristmasThemeSetup.CopyTextureSettings(fromTex, texPath)) report.AppendLine("  import settings: " + System.IO.Path.GetFileName(texPath));
            if (nrmPath != greenNrm)
            {
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath) == null) AssetDatabase.ImportAsset(nrmPath);
                if (ChristmasThemeSetup.CopyTextureSettings(greenNrm, nrmPath)) report.AppendLine("  import settings: " + System.IO.Path.GetFileName(nrmPath));
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            if (tex == null) { report.AppendLine("  missing " + texPath); return null; }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool made = mat == null;
            if (made)
            {
                mat = new Material(green) { name = System.IO.Path.GetFileNameWithoutExtension(matPath) };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = green.shader;
                mat.CopyPropertiesFromMaterial(green);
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
