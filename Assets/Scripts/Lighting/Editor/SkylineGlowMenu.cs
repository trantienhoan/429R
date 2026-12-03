using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Look > Skyline Glow On (user 2026-12-01: "I want something like gradient light at the end of
    /// skyline, each SWNE has different light color"; colours: "Halloween"): the main game's sky material
    /// (Halloween_Skybox_Mat, the midnight sky) gets the shader 429/Skybox/Panoramic Horizon Glow: the same picture, plus a
    /// soft band of light along the horizon, a colour of its own to the north (+Z), east (+X), south (-Z) and west (-X),
    /// blending in between. A material change only (no scene change): every place that shows this sky gets it. Tune it on
    /// the material: the 4 colours, Strength, how far it reaches up and down, the horizon haze.
    /// Running On again keeps tuned colours; Skyline Glow Off puts Skybox/Panoramic back (the colours stay stored).
    /// 2026-12-03 (user: "we are almost a horror game, the sky light are too lovely, make it scarier, colder"): the first
    /// pick ("Halloween": purple, pumpkin orange, blood red, slime green) became cold and dim (the colours below).
    /// </summary>
    public static class SkylineGlowMenu
    {
        public const string GlowShader = "429/Skybox/Panoramic Horizon Glow";
        private const string PanoramicShader = "Skybox/Panoramic";
        private const string MaterialPath = "Assets/BallValley/Sky/Halloween_Skybox_Mat.mat";
        private const string Log = "[Skyline Glow]";

        // Cold and dim (2026-12-03): north cold blue, east grey-cyan, south dark blood red, west sickly green.
        private static readonly Color North = new(0.16f, 0.3f, 0.5f, 1f);
        private static readonly Color East = new(0.3f, 0.46f, 0.5f, 1f);
        private static readonly Color South = new(0.32f, 0.05f, 0.09f, 1f);
        private static readonly Color West = new(0.12f, 0.32f, 0.26f, 1f);

        [MenuItem("Tools/429 Game/Look/Skyline Glow On")]
        public static void On()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var shader = Shader.Find(GlowShader);
            if (mat == null || shader == null)
            {
                Debug.LogError($"{Log} Need {MaterialPath} and the {GlowShader} shader; nothing changed.");
                return;
            }
            bool fresh = mat.shader != shader;
            // Stored colours from an earlier On (kept by Off) win over the defaults.
            bool hadColours = mat.HasProperty("_GlowNorth") || HasSaved(mat, "_GlowNorth");
            mat.shader = shader;
            if (fresh && !hadColours)
            {
                mat.SetColor("_GlowNorth", North);
                mat.SetColor("_GlowEast", East);
                mat.SetColor("_GlowSouth", South);
                mat.SetColor("_GlowWest", West);
            }
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            Debug.Log($"{Log} On: {mat.name} uses {GlowShader} (north {Hex(mat.GetColor("_GlowNorth"))}, east " +
                      $"{Hex(mat.GetColor("_GlowEast"))}, south {Hex(mat.GetColor("_GlowSouth"))}, west {Hex(mat.GetColor("_GlowWest"))}).");
        }

        [MenuItem("Tools/429 Game/Look/Skyline Glow Off")]
        public static void Off()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var shader = Shader.Find(PanoramicShader);
            if (mat == null || shader == null) return;
            mat.shader = shader;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            Debug.Log($"{Log} Off: {mat.name} is plain {PanoramicShader} again.");
        }

        // A colour the material kept from a shader it no longer uses (Unity keeps unused saved properties).
        private static bool HasSaved(Material mat, string name)
        {
            var so = new SerializedObject(mat);
            var colours = so.FindProperty("m_SavedProperties.m_Colors");
            for (int i = 0; colours != null && i < colours.arraySize; i++)
                if (colours.GetArrayElementAtIndex(i).FindPropertyRelative("first").stringValue == name) return true;
            return false;
        }

        private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
