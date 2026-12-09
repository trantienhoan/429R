using System.Linq;
using Game.Menus;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Runner > Set Up Glass Break Death (user 2026-12-09: the back road runner's death freezes the
    /// view, cracks it like glass and lets the pieces fall as the new run starts; see Death Glass). Re-runnable; assets
    /// only, no scene and no prefab:
    /// - Data/Effects/Death Glass.mat (429/Death Glass);
    /// - Resources/Death Glass Settings.asset (On, the material, the glass hit sounds for the cracks, the glass break
    ///   sounds for the fall and Kenney's glass ticks for the creaks). Numbers already set on it stay.
    /// Glass Break Death Off / On only tick its On box.
    /// </summary>
    public static class DeathGlassMenu
    {
        private const string Tag = "[Death Glass]";
        private const string SettingsPath = "Assets/Resources/" + DeathGlassSettings.ResourcePath + ".asset";
        private const string MaterialPath = "Assets/Data/Effects/Death Glass.mat";
        private const string ShaderName = "429/Death Glass";
        private static readonly string[] CrackPaths =
        {
            "Assets/Audio/SFX/glass_hit_1.wav", "Assets/Audio/SFX/glass_hit_2.wav", "Assets/Audio/SFX/glass_hit_3.wav",
        };
        private static readonly string[] ShatterPaths =
        {
            "Assets/Audio/SFX/glass_break_1.wav", "Assets/Audio/SFX/glass_break_2.wav",
        };
        private const string Kenney = "Assets/Audio/Kenney Audio/kenney_interface-sounds/Audio/";
        private static readonly string[] CreakPaths =
        {
            Kenney + "glass_002.ogg", Kenney + "glass_003.ogg", Kenney + "glass_005.ogg", Kenney + "glass_006.ogg",
        };

        [MenuItem("Tools/429 Game/Runner/Set Up Glass Break Death")]
        public static void SetUp()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"{Tag} Shader {ShaderName} not found (Assets/Shader/DeathGlass.shader).");
                return;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "Death Glass" };
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            else if (mat.shader != shader) mat.shader = shader;
            mat.color = Color.white;
            EditorUtility.SetDirty(mat);

            var settings = Settings(true);
            var cracks = CrackPaths.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            var shatters = ShatterPaths.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            var creaks = CreakPaths.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            settings.Set(true, mat, cracks, shatters, creaks);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Set up: {SettingsPath} (On), {MaterialPath}, {cracks.Length} crack sounds, {shatters.Length} break sounds, {creaks.Length} creak ticks.");
            Selection.activeObject = settings;
        }

        [MenuItem("Tools/429 Game/Runner/Glass Break Death Off")]
        public static void Off() => Switch(false);

        [MenuItem("Tools/429 Game/Runner/Glass Break Death On")]
        public static void On() => Switch(true);

        private static void Switch(bool on)
        {
            var settings = Settings(false);
            if (settings == null)
            {
                if (on) SetUp();
                else Debug.Log($"{Tag} Not set up: nothing to turn off.");
                return;
            }
            settings.SetOn(on);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Glass break death {(on ? "ON" : "OFF")} ({SettingsPath}).");
        }

        private static DeathGlassSettings Settings(bool make)
        {
            var settings = AssetDatabase.LoadAssetAtPath<DeathGlassSettings>(SettingsPath);
            if (settings != null || !make) return settings;
            settings = ScriptableObject.CreateInstance<DeathGlassSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            return settings;
        }
    }
}
