using UnityEditor;
using UnityEngine;

namespace Game.VFX.Editor
{
    /// <summary>
    /// Tools > 429 Game > Player > Set Up Web On View (user 2026-12-03, "C: Splat + Frame"): the spider web on the
    /// player's view that shows the Player Web meter like the heart does (Web On View). Re-runnable, no scene change:
    /// - imports the pictures in Assets/Images/Web_On_View (web_splat_1..3.png, web_frame_1..3.png; drawn by
    ///   K:/WORK_2026/08_04/_claude/web_on_view/draw_web_pictures.py, repaint them freely);
    /// - makes Assets/Materials/Web_On_View/Web_On_View_Splat_Mat and _Frame_Mat (429/Particles Overlay: drawn over the
    ///   scene like the heart HUD, just under it: queues 3990 and 3989, the HUD is 3998);
    /// - makes or updates Resources/Web On View Settings (pictures and materials; numbers you changed are kept) and
    ///   ticks Show. "Web On View: Off" unticks it (the heart keeps its web).
    /// </summary>
    public static class WebOnViewSetupMenu
    {
        private const string PictureFolder = "Assets/Images/Web_On_View";
        private const string MaterialFolder = "Assets/Materials/Web_On_View";
        private const string SplatMaterialPath = MaterialFolder + "/Web_On_View_Splat_Mat.mat";
        private const string FrameMaterialPath = MaterialFolder + "/Web_On_View_Frame_Mat.mat";
        private const string SettingsPath = "Assets/Resources/Web On View Settings.asset";
        private const string ShaderName = "429/Particles Overlay";
        private const int Pictures = 3;

        [MenuItem("Tools/429 Game/Player/Set Up Web On View")]
        public static void SetUp()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[Web On View] No shader '{ShaderName}' (Assets/Shader/ParticlesOverlayAlpha.shader). Nothing changed.");
                return;
            }
            var splats = new Texture2D[Pictures];
            var frames = new Texture2D[Pictures];
            for (int i = 0; i < Pictures; i++)
            {
                splats[i] = Prepare($"{PictureFolder}/web_splat_{i + 1}.png", 512, false);
                frames[i] = Prepare($"{PictureFolder}/web_frame_{i + 1}.png", 2048, true);
                if (splats[i] != null && frames[i] != null) continue;
                Debug.LogError($"[Web On View] Missing {PictureFolder}/web_splat_{i + 1}.png or web_frame_{i + 1}.png " +
                               "(draw_web_pictures.py makes them). Nothing changed.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "Web_On_View");
            var splatMaterial = MakeMaterial(SplatMaterialPath, shader, splats[0], 3990);
            var frameMaterial = MakeMaterial(FrameMaterialPath, shader, frames[0], 3989);

            var settings = AssetDatabase.LoadAssetAtPath<WebOnViewSettings>(SettingsPath);
            bool made = settings == null;
            if (made)
            {
                settings = ScriptableObject.CreateInstance<WebOnViewSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            Undo.RecordObject(settings, "Set Up Web On View");
            settings.show = true;
            settings.splatMaterial = splatMaterial;
            settings.frameMaterial = frameMaterial;
            settings.splatPictures = splats;
            settings.framePictures = frames;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Web On View] {(made ? "Made" : "Updated")} {SettingsPath}: {Pictures} splat + {Pictures} frame pictures, " +
                      "materials in " + MaterialFolder + ". No scene change. Web On View puts itself on the XR Origin in Play.", settings);
        }

        [MenuItem("Tools/429 Game/Player/Set Up Web On View", true)]
        private static bool CanSetUp() => !EditorApplication.isPlaying;

        [MenuItem("Tools/429 Game/Player/Web On View: Off")]
        public static void Off()
        {
            var settings = AssetDatabase.LoadAssetAtPath<WebOnViewSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.Log("[Web On View] No settings yet, so it's off already.");
                return;
            }
            Undo.RecordObject(settings, "Web On View: Off");
            settings.show = false;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[Web On View] Off (the heart still shows the web). Set Up Web On View turns it back on.", settings);
        }

        // See-through picture, no mipmaps (it's always seen at about the same size, head-locked), sharp enough at its
        // size; the frame wraps round (left edge meets right edge).
        private static Texture2D Prepare(string path, int maxSize, bool wrapsRound)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return null;
            var wrapU = wrapsRound ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (importer.textureType != TextureImporterType.Default || !importer.alphaIsTransparency || importer.mipmapEnabled ||
                importer.maxTextureSize != maxSize || importer.wrapModeU != wrapU || importer.wrapModeV != TextureWrapMode.Clamp ||
                importer.filterMode != FilterMode.Bilinear || !importer.sRGBTexture)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapModeU = wrapU;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.maxTextureSize = maxSize;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material MakeMaterial(string path, Shader shader, Texture2D picture, int queue)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.mainTexture = picture;
            material.color = Color.white;
            material.renderQueue = queue;
            material.enableInstancing = false;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
