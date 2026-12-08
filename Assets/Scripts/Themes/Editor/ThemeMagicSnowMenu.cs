using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 11 Magic Snow Glints (user, 2026-12-08 evening: "Do snow particle
    /// everywhere. It's a magic snow."). Safe to run again: it rebuilds the glints the same way each time.
    /// - The falling snow (Resources/Themes/Xmas_Snowfall, made only on Christmas by Game.Themes.ThemeSnowfall) gets a
    ///   child, Magic Glints: a copy of the snow's particle system (same box over the player, same fall, same prewarm)
    ///   making about 1 glint for every 10 flakes. A glint is the 4-point sparkle the picture twinkles use (Flare02,
    ///   additive), frost blue or soft gold, twinkling (its size pulses 4 times in its life) and slowly turning.
    /// - Its material: Themes/Christmas/Effects/Xmas_Snow_Glint_Mat (a copy of Picture Glow Twinkle). ThemeSnowfall fades
    ///   it in and out with the snow (all the prefab's particle systems).
    /// No theme rows: the prefab exists only for Christmas. The snow's own system is never changed.
    /// </summary>
    public static class ThemeMagicSnowMenu
    {
        private const string Tag = "[Magic Snow Glints]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/11 Magic Snow Glints";
        private const string SnowPrefab = "Assets/Resources/Themes/Xmas_Snowfall.prefab";
        private const string TwinkleMat = "Assets/Data/Effects/Picture Glow Twinkle.mat";
        public const string GlintMatPath = ChristmasThemeSetup.Folder + "/Effects/Xmas_Snow_Glint_Mat.mat";
        public const string ChildName = "Magic Glints";

        /// <summary>Glints per second (the snow makes 140 flakes a second).</summary>
        public const float Rate = 14f;
        private static readonly Color Frost = new(0.62f, 0.84f, 1f, 1f);
        private static readonly Color Gold = new(1f, 0.84f, 0.5f, 1f);

        [MenuItem(MenuPath, false, 50)]
        private static void Menu() => Build(false);

        /// <summary>Builds or rebuilds the glints (DryRun: only reports). Returns the report.</summary>
        public static string Build(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder($"{Tag}{(dryRun ? " (dry run)" : "")}:\n");
            var twinkle = AssetDatabase.LoadAssetAtPath<Material>(TwinkleMat);
            if (twinkle == null) return Log("missing " + TwinkleMat);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SnowPrefab) == null) return Log("missing " + SnowPrefab);
            if (dryRun)
            {
                report.AppendLine($"  would add {ChildName} ({Rate}/s) to {SnowPrefab}, material {GlintMatPath}");
                Debug.Log(report.ToString());
                return report.ToString();
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(GlintMatPath);
            bool create = mat == null;
            if (create) mat = new Material(twinkle);
            else mat.CopyPropertiesFromMaterial(twinkle);
            mat.name = "Xmas_Snow_Glint_Mat";
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (create) AssetDatabase.CreateAsset(mat, GlintMatPath);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);

            var root = PrefabUtility.LoadPrefabContents(SnowPrefab);
            try
            {
                var snow = root.GetComponent<ParticleSystem>();
                var snowRenderer = root.GetComponent<ParticleSystemRenderer>();
                if (snow == null || snowRenderer == null) return Log(SnowPrefab + ": no particle system on its root");
                var old = root.transform.Find(ChildName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var go = new GameObject(ChildName);
                go.transform.SetParent(root.transform, false);
                go.layer = root.layer;
                var ps = go.AddComponent<ParticleSystem>();
                var pr = go.GetComponent<ParticleSystemRenderer>();
                EditorUtility.CopySerialized(snow, ps);
                EditorUtility.CopySerialized(snowRenderer, pr);
                Shape(ps, pr, mat);
                PrefabUtility.SaveAsPrefabAsset(root, SnowPrefab);
                var main = ps.main;
                report.AppendLine($"  {ChildName}: {Rate}/s, life {main.startLifetime.constantMin:F1}-{main.startLifetime.constantMax:F1} s, " +
                                  $"size {main.startSize.constantMin:F3}-{main.startSize.constantMax:F3} m, max {main.maxParticles}, {mat.name}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log(report.ToString());
            return report.ToString();
        }

        // The glints' own look on top of the snow's copy.
        private static void Shape(ParticleSystem ps, ParticleSystemRenderer pr, Material mat)
        {
            var main = ps.main;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(Frost, Gold);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(Rate);

            // the twinkle: the size pulses 4 times in a glint's life, from small to full
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            var curve = new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.08f, 1f), new Keyframe(0.18f, 0.25f), new Keyframe(0.3f, 1f),
                new Keyframe(0.42f, 0.25f), new Keyframe(0.55f, 1f), new Keyframe(0.68f, 0.25f), new Keyframe(0.82f, 1f),
                new Keyframe(1f, 0f));
            for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var turn = ps.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-60f * Mathf.Deg2Rad, 60f * Mathf.Deg2Rad);

            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            colour.color = new ParticleSystem.MinMaxGradient(g);

            pr.sharedMaterial = mat;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
        }

        private static string Log(string why)
        {
            Debug.LogWarning($"{Tag} {why}");
            return $"{Tag} {why}";
        }
    }
}
