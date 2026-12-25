using System.Collections.Generic;
using Game.Menus;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Menu > Tutorial Pictures (docs/429-Hands-and-Tips.md, 2026-12-24): puts the redrawn pictures (Assets/
    /// M_Textures/Tutorial/2026) in Resources/Tutorial Pictures, with their labels, and switches between them and the old ones.
    /// Run again it only adds what's missing; labels moved by hand stay.
    /// </summary>
    public static class TutorialPicturesMenu
    {
        private const string Root = "Tools/429 Game/Menu/Tutorial Pictures/";
        private const string Folder = "Assets/M_Textures/Tutorial/2026/";
        private const string AssetPath = "Assets/Resources/Tutorial Pictures.asset";
        private static readonly Color Orange = new(1f, 0.541f, 0.173f);

        private static readonly (string replaces, string picture, string christmas, TutorialPictures.Label[] labels)[] All =
        {
            ("Tutorial_1_Enemy", "Tutorial_1_Enemy_Halloween", "Tutorial_1_Enemy_Christmas", new TutorialPictures.Label[0]),
            ("Tutorial_2_Throw", "Tutorial_2_Throw_Halloween", "Tutorial_2_Throw_Christmas", new[] { Label("LET GO!", 206f, 500f, 44f) }),
            ("Tutorial_3_Fist", "Tutorial_3_Fist_New", null, new[] { Label("TRIGGER", 620f, 150f, 38f), Label("GRIP", 500f, 462f, 38f, Orange) }),
            ("Tutorial_4_Move", "Tutorial_4_Move_New", null, new[] { Label("LEFT STICK", 730f, 300f, 54f) }),
            ("Tutorial_5_Teleport", "Tutorial_5_Teleport_New", null, new[] { Label("RIGHT STICK", 446f, 430f, 42f), Label("LET GO!", 806f, 424f, 42f) }),
        };

        private static TutorialPictures.Label Label(string words, float x, float y, float size, Color? colour = null)
        {
            var label = new TutorialPictures.Label { words = words, at = new Vector2(x, y), size = size };
            if (colour.HasValue) label.colour = colour.Value;
            return label;
        }

        [MenuItem(Root + "Set Up")]
        public static void SetUp()
        {
            var done = new List<string>();
            var asset = AssetDatabase.LoadAssetAtPath<TutorialPictures>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<TutorialPictures>();
                AssetDatabase.CreateAsset(asset, AssetPath);
                done.Add("made " + AssetPath);
            }
            foreach (var (replaces, picture, christmas, labels) in All)
            {
                if (asset.pictures.Exists(e => e.replaces == replaces)) continue;
                var main = Picture(picture);
                if (main == null)
                {
                    Debug.LogWarning($"[Tutorial Pictures] {Folder}{picture}.png is missing: {replaces} keeps its old picture.");
                    continue;
                }
                asset.pictures.Add(new TutorialPictures.Entry
                    { replaces = replaces, picture = main, christmas = christmas != null ? Picture(christmas) : null, labels = new List<TutorialPictures.Label>(labels) });
                done.Add(replaces);
            }
            if (done.Count == 0)
            {
                Debug.Log("[Tutorial Pictures] All there already: nothing changed.");
                return;
            }
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log("[Tutorial Pictures] " + string.Join(", ", done) + ".");
        }

        // The picture, imported like the old ones.
        private static Texture2D Picture(string name)
        {
            string path = Folder + name + ".png";
            if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
                (importer.npotScale != TextureImporterNPOTScale.None || !importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp))
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        [MenuItem(Root + "Show The Old Pictures")]
        public static void Old() => Switch(false);

        [MenuItem(Root + "Show The New Pictures")]
        public static void New() => Switch(true);

        private static void Switch(bool on)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TutorialPictures>(AssetPath);
            if (asset == null)
            {
                Debug.LogWarning("[Tutorial Pictures] Run Set Up first.");
                return;
            }
            if (asset.on != on)
            {
                asset.on = on;
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
            }
            Debug.Log($"[Tutorial Pictures] The {(on ? "new" : "old")} pictures show.");
        }
    }
}
