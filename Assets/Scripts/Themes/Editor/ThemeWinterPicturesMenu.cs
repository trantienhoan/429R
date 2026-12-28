using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 46/47 (plan/game/429-Hunt-Plan-Final.md, step 4B, 2026-12-28). Winter
    /// versions of the two wall pictures that still showed pumpkins, made in Tools/Art/Winter_Pictures (Blender + Pillow):
    /// - 46 Winter Specimen Card: the card over the shelves (Lair_Specimen_Board), a spider growing snowy armour. On.
    /// - 47 Winter Portrait: the snowman with the crown and the Fairy's jar on the plain Picture_Hang_4, the portrait of who
    ///   took the Fairy. ON since the owner's yes (2026-12-28): the menu takes it off, and puts it on again.
    /// Each wears a matte copy of the old picture's material, so frame, tiling and glow stay. Halloween
    /// keeps the old ones. The jigsaws (Picture_Hang_4_Broken, _8_Broken) aren't touched. Re-runnable.
    /// </summary>
    public static class ThemeWinterPicturesMenu
    {
        private const string Root = "Tools/429 Game/Theme/Christmas Setup/";
        public const string CardPrefab = "Assets/Prefabs/Lair/Lair_Specimen_Board.prefab", PortraitPrefab = "Assets/Prefabs/Items/Deco/Picture_Hang_4.prefab";
        private const string Lair = "Assets/Materials/Lair/", Source = "Tools/Art/Winter_Pictures/";

        [MenuItem(Root + "46 Winter Specimen Card", false, 85)]
        private static void CardMenu() => Debug.Log(Card(true));
        [MenuItem(Root + "47 Winter Portrait: On or Off", false, 86)]
        private static void PortraitMenu() => Debug.Log(Portrait(!PortraitOn));
        [MenuItem(Root + "46 Winter Specimen Card", true), MenuItem(Root + "47 Winter Portrait: On or Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static bool PortraitOn => Has(PortraitPrefab);

        public static string Card(bool on) => Hang(on, CardPrefab, Lair + "Lair_Specimen_Mat.mat", "Winter_Specimen_Card", "Winter Specimen Card");
        public static string Portrait(bool on) => Hang(on, PortraitPrefab, Lair + "Lair_Portrait_Mat.mat", "Winter_Portrait", "Winter Portrait");

        private static bool Has(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            return ThemeMenu.Pack(ThemeState.Christmas).swaps.Any(r => r.asset == prefab && r.note != null && r.note.StartsWith("Winter "));
        }

        private static string Hang(bool on, string prefabPath, string sourcePath, string picture, string note)
        {
            string tag = $"[{note}] ";
            if (EditorApplication.isPlayingOrWillChangePlaymode) return tag + "not in Play mode.";
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
            if (pack == null || prefab == null || source == null) return tag + "MISSING the pack, " + prefabPath + " or " + sourcePath + ".";
            if (!on)
            {
                int gone = ThemeMenu.RemoveRows(pack, pack.swaps.Where(r => r.asset == prefab && r.note == note).ToList());
                AssetDatabase.SaveAssets();
                return tag + $"off: {gone} rows out, the old picture hangs at Christmas too.";
            }
            string texturePath = ChristmasThemeSetup.Folder + "/Textures/" + picture + ".png", matPath = ChristmasThemeSetup.MaterialsFolder + "/" + picture + "_Mat.mat";
            var texture = Import(picture, texturePath);
            if (texture == null) return tag + "MISSING " + Source + picture + ".png.";

            // A copy of the old picture's material: every slot that held the old picture holds the new one.
            var old = source.GetTexture("_BaseMap");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(source) { name = picture + "_Mat" }, matPath);
            else mat.CopyPropertiesFromMaterial(source);
            foreach (var p in mat.GetTexturePropertyNames()) if (mat.GetTexture(p) == old) mat.SetTexture(p, texture);
            // (A plain matte painting, as the jigsaws': the old atlas's shine would lie on it in boxes.)
            foreach (var p in new[] { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }) if (mat.HasProperty(p)) mat.SetTexture(p, null);
            foreach (var word in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) mat.DisableKeyword(word);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);

            var specs = new List<ThemeSwap>();
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                var slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] == source || slots[i] == mat)
                        specs.Add(new ThemeSwap
                        {
                            path = ThemeMenu.PathOf(r.transform, prefab.transform), component = "Renderer", property = $"m_Materials.Array.data[{i}]",
                            kind = ThemeValueKind.Object, themeObject = mat, note = note,
                        });
            }
            if (specs.Count == 0) return tag + "no slot wears " + source.name + "; nothing changed.";
            ThemeMenu.SetRows(pack, prefabPath, specs);
            AssetDatabase.SaveAssets();
            return tag + $"on: {specs.Count} slot(s) at Christmas. Theme now {ThemeMenu.Current}.";
        }

        private static Texture2D Import(string picture, string texturePath)
        {
            string from = Path.Combine(Directory.GetParent(Application.dataPath).FullName, Source + picture + ".png");
            if (!File.Exists(texturePath) && !File.Exists(from)) return null;
            if (File.Exists(from) && (!File.Exists(texturePath) || new FileInfo(from).Length != new FileInfo(texturePath).Length))
            {
                File.Copy(from, texturePath, true);
                AssetDatabase.ImportAsset(texturePath);
            }
            if (AssetImporter.GetAtPath(texturePath) is TextureImporter t && (t.maxTextureSize != 1024 || t.wrapMode != TextureWrapMode.Clamp))
            {
                t.wrapMode = TextureWrapMode.Clamp;
                t.maxTextureSize = 1024;
                t.mipmapEnabled = true;
                t.anisoLevel = 4;
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                    { name = "Android", overridden = true, maxTextureSize = 512, format = TextureImporterFormat.ASTC_6x6 });
                t.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        }
    }
}
