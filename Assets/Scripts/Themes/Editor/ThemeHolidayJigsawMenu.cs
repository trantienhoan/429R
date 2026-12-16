using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 29 Holiday Jigsaw. Holiday pictures on two jigsaws at Christmas
    /// (user 2026-12-16: "help me create 2 new image for jigsaw puzzle, holiday theme, fun vibe", then "do the big jigsaw
    /// image"; the user picked from two each). Made in Exports/Puzzle_Pictures/Holiday (holiday_jigsaw.py in Blender, then
    /// holiday_compose.py):
    /// - the small jigsaw (Picture_Hang_4_Broken, the storage room's puzzle): "Tangled", a cross-eyed snowman wrapped up
    ///   in Christmas lights (Textures/Holiday_Jigsaw_Tangled.png). Holiday_Jigsaw_Mat is a copy of the Lair portrait's
    ///   material, whose tiling already frames the canvas;
    /// - the big jigsaw (Picture_Hang_8_Broken): "Sled Ride", three snowmen racing downhill on a red sled
    ///   (Textures/Holiday_Jigsaw_Sled_Ride.png, 2048 x 1024, turned 90 degrees clockwise: the frame's painting lies
    ///   sideways on the atlas, picture up = atlas +u, picture right = atlas -v). Holiday_Jigsaw_Big_Mat is a copy of
    ///   its atlas material, tiled to the canvas's patch of the atlas (read from Picture_Hang_8_Complete's UVs).
    /// Both materials are plain matte paintings, as RandomPuzzlePicture makes them (the atlas's normal and gloss maps
    /// would land on the wrong spots), their faint glow from the picture. Every slot of the puzzle that wears the
    /// painting (the whole canvas and every piece share its UVs) wears the picture. Halloween keeps the old paintings;
    /// the plain Picture_Hang_4 keeps the Lair portrait at Christmas too. Theme rows (note "Holiday Jigsaw"),
    /// re-runnable.
    /// </summary>
    public static class ThemeHolidayJigsawMenu
    {
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/29 Holiday Jigsaw";
        public const string Note = "Holiday Jigsaw";
        private const string Textures = ChristmasThemeSetup.Folder + "/Textures/";
        private const string Materials = ChristmasThemeSetup.MaterialsFolder + "/";

        [MenuItem(MenuPath, false, 68)]
        private static void Menu() => Build();

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Build()
        {
            var report = new StringBuilder("[Holiday Jigsaw]:");
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log(report + " not in Play mode.");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            Dress(pack, "Assets/Prefabs/Items/Deco/Picture_Hang_4_Broken.prefab", "Assets/Materials/Lair/Lair_Portrait_Mat.mat",
                  null, Textures + "Holiday_Jigsaw_Tangled.png", 1024, Materials + "Holiday_Jigsaw_Mat.mat", report);
            Dress(pack, "Assets/Prefabs/Items/Deco/Picture_Hang_8_Broken.prefab", "Assets/Materials/Bedroom_Set_2_Mat.mat",
                  "Picture_Hang_8_Complete", Textures + "Holiday_Jigsaw_Sled_Ride.png", 2048, Materials + "Holiday_Jigsaw_Big_Mat.mat",
                  report);
            AssetDatabase.SaveAssets();
            report.Append($" theme now {ThemeMenu.Current}; the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        /// <summary>
        /// The picture on one puzzle: a copy of the painting's material wearing it (framed to canvasPart's UVs, or the
        /// source's own tiling when canvasPart is null), and a row on every slot that wears the painting.
        /// </summary>
        private static void Dress(ThemePack pack, string puzzlePath, string sourcePath, string canvasPart, string texturePath,
            int maxSize, string matPath, StringBuilder report)
        {
            string name = Path.GetFileNameWithoutExtension(puzzlePath);
            if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer &&
                (importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize != maxSize))
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = maxSize;
                importer.SaveAndReimport();
            }
            var source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (source == null || texture == null || AssetDatabase.LoadAssetAtPath<GameObject>(puzzlePath) == null)
            {
                report.Append($" {name}: missing {sourcePath}, {texturePath} or the prefab, left;");
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool made = mat == null;
            if (made) mat = new Material(source) { name = Path.GetFileNameWithoutExtension(matPath) };
            else mat.CopyPropertiesFromMaterial(source);   // the source's settings again on every run

            var specs = new List<ThemeSwap>();
            var root = PrefabUtility.LoadPrefabContents(puzzlePath);
            try
            {
                if (canvasPart != null && !Frame(root, canvasPart, source, mat, out string why))
                {
                    report.Append($" {name}: {why}, left;");
                    if (made) Object.DestroyImmediate(mat);
                    return;
                }
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var slots = r.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++)
                        if (slots[i] == source || slots[i] == mat)
                            specs.Add(new ThemeSwap
                            {
                                path = ThemeMenu.PathOf(r.transform, root.transform), component = "Renderer",
                                property = $"m_Materials.Array.data[{i}]", kind = ThemeValueKind.Object, themeObject = mat,
                                note = Note + ": " + name,
                            });
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            Matte(mat, texture);
            if (made) AssetDatabase.CreateAsset(mat, matPath);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            if (specs.Count == 0)
            {
                report.Append($" {name}: no painting slot, left;");
                return;
            }
            ThemeMenu.SetRows(pack, puzzlePath, specs);
            EditorUtility.SetDirty(pack);
            report.Append($" {name}: {Path.GetFileName(texturePath)} on {specs.Count} slots;");
        }

        // Tiling and offset that stretch the picture over the canvas's patch of the atlas (canvasPart's slot of source).
        private static bool Frame(GameObject root, string canvasPart, Material source, Material mat, out string why)
        {
            why = null;
            var part = ThemeMenu.FindPart(root.transform, canvasPart);
            if (part == null)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == canvasPart) { part = t; break; }
            var r = part != null ? part.GetComponent<Renderer>() : null;
            var mesh = r != null && r.TryGetComponent(out MeshFilter mf) ? mf.sharedMesh : null;
            int slot = r != null ? System.Array.FindIndex(r.sharedMaterials, m => m == source || m == mat) : -1;
            if (mesh == null || slot < 0 || slot >= mesh.subMeshCount)
            {
                why = $"no {source.name} canvas on {canvasPart}";
                return false;
            }
            var uv = mesh.uv;
            float u0 = 1, u1 = 0, v0 = 1, v1 = 0;
            foreach (var i in mesh.GetTriangles(slot))
            {
                u0 = Mathf.Min(u0, uv[i].x); u1 = Mathf.Max(u1, uv[i].x);
                v0 = Mathf.Min(v0, uv[i].y); v1 = Mathf.Max(v1, uv[i].y);
            }
            var tiling = new Vector2(1f / (u1 - u0), 1f / (v1 - v0));
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetTextureOffset("_BaseMap", new Vector2(-u0 * tiling.x, -v0 * tiling.y));
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTextureScale("_MainTex", tiling);
                mat.SetTextureOffset("_MainTex", new Vector2(-u0 * tiling.x, -v0 * tiling.y));
            }
            return true;
        }

        // A plain matte painting (as RandomPuzzlePicture.Painting): the picture, no atlas normal, gloss or occlusion.
        private static void Matte(Material m, Texture2D picture)
        {
            m.SetTexture("_BaseMap", picture);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", picture);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", null);
            m.DisableKeyword("_NORMALMAP");
            if (m.HasProperty("_MetallicGlossMap")) m.SetTexture("_MetallicGlossMap", null);
            m.DisableKeyword("_METALLICSPECGLOSSMAP");
            if (m.HasProperty("_OcclusionMap")) m.SetTexture("_OcclusionMap", null);
            m.DisableKeyword("_OCCLUSIONMAP");
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", picture);
        }

        private static string Log(string text)
        {
            Debug.Log(text);
            return text;
        }
    }
}
