using Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Runner > Set Up Back Road Look (user 2026-12-09 picked "1, 2, 3, 4" from the road mock-ups: the
    /// open sky, the blue night fog, the snow floor at Christmas, lamp posts with painted light; see Back Road Look).
    /// Re-runnable; assets only, no scene and no prefab:
    /// - Data/Effects/Back Road Lamp Post.mat (URP Lit, dark metal) and Back Road Lamp Glow.mat (a copy of Danger Glow,
    ///   additive soft dot, both faces, white: the colours are in the lamp mesh);
    /// - Resources/Back Road Look.asset (On, the two materials). Numbers already set on it stay.
    /// The snow floor is a Christmas theme row: Theme > Christmas Setup > 20 Back Road Snow.
    /// Back Road Look Off / On only tick its On box.
    /// </summary>
    public static class BackRoadLookMenu
    {
        private const string Tag = "[Back Road Look]";
        public const string SettingsPath = "Assets/Resources/" + BackRoadLook.ResourcePath + ".asset";
        private const string PostPath = "Assets/Data/Effects/Back Road Lamp Post.mat";
        private const string GlowPath = "Assets/Data/Effects/Back Road Lamp Glow.mat";
        private const string GlowFrom = "Assets/Data/Effects/Danger Glow.mat";
        private static readonly Color PostColour = new(0.1f, 0.1f, 0.12f, 1f);

        [MenuItem("Tools/429 Game/Runner/Set Up Back Road Look")]
        public static void SetUp() => Debug.Log(Build());

        /// <summary>Makes or updates the materials and the look asset. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} not in Play mode.";
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var glowFrom = AssetDatabase.LoadAssetAtPath<Material>(GlowFrom);
            if (lit == null) return $"{Tag} URP Lit shader not found.";
            if (glowFrom == null) return $"{Tag} missing {GlowFrom}.";

            var post = AssetDatabase.LoadAssetAtPath<Material>(PostPath);
            bool madePost = post == null;
            if (madePost)
            {
                post = new Material(lit) { name = "Back Road Lamp Post" };
                AssetDatabase.CreateAsset(post, PostPath);
            }
            post.SetColor("_BaseColor", PostColour);
            post.color = PostColour;
            post.SetFloat("_Metallic", 0.6f);
            post.SetFloat("_Smoothness", 0.45f);
            post.enableInstancing = true;
            EditorUtility.SetDirty(post);

            var glow = AssetDatabase.LoadAssetAtPath<Material>(GlowPath);
            bool madeGlow = glow == null;
            if (madeGlow)
            {
                glow = new Material(glowFrom) { name = "Back Road Lamp Glow" };
                AssetDatabase.CreateAsset(glow, GlowPath);
            }
            if (glow.HasProperty("_BaseColor")) glow.SetColor("_BaseColor", Color.white);
            if (glow.HasProperty("_Color")) glow.SetColor("_Color", Color.white);
            if (glow.HasProperty("_Cull")) glow.SetFloat("_Cull", 0f);   // both faces: seen from the front and from behind
            EditorUtility.SetDirty(glow);

            var look = Settings(true, out bool madeLook);
            look.SetOn(true);
            look.SetLampMaterials(post, glow);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            Selection.activeObject = look;
            return $"{Tag} Set up: {SettingsPath} ({(madeLook ? "made" : "updated")}, On), {PostPath} ({(madePost ? "made" : "updated")}), " +
                   $"{GlowPath} ({(madeGlow ? "made" : "updated")}). Snow floor: Theme > Christmas Setup > 20 Back Road Snow.";
        }

        [MenuItem("Tools/429 Game/Runner/Back Road Look Off")]
        public static void Off() => Switch(false);

        [MenuItem("Tools/429 Game/Runner/Back Road Look On")]
        public static void On() => Switch(true);

        private static void Switch(bool on)
        {
            var look = Settings(false, out _);
            if (look == null)
            {
                if (on) SetUp();
                else Debug.Log($"{Tag} Not set up: nothing to turn off.");
                return;
            }
            look.SetOn(on);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Back road look {(on ? "ON" : "OFF")} ({SettingsPath}): the next road that opens uses it.");
        }

        public static BackRoadLook Settings(bool make, out bool made)
        {
            made = false;
            var look = AssetDatabase.LoadAssetAtPath<BackRoadLook>(SettingsPath);
            if (look != null || !make) return look;
            look = ScriptableObject.CreateInstance<BackRoadLook>();
            AssetDatabase.CreateAsset(look, SettingsPath);
            made = true;
            return look;
        }
    }
}
