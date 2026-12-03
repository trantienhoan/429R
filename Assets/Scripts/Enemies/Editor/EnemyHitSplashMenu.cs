using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using Game.VFX;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > Build Enemy Hit Splash (user 2026-12-03: example C, the Cartoon Splat, picked; it
    /// replaces the white hit pop on every enemy). Re-runnable: it rebuilds Prefabs/Enemies/Hit_FX/Enemy_Hit_Splash (the
    /// prefab keeps its GUID; hand edits on it are lost, so change the numbers here) and puts it in the Hit Settings
    /// asset's Hit Splash slot, unless that slot holds something else chosen by hand (one of the Splash_Examples, say).
    /// - Splat: 1 upright comic splash shape (Blast_directional) popping open, 0.44-0.48 m, gone in 0.32 s.
    /// - Ring Drops: 6 round drops flung out sideways in a ring, 0.06-0.085 m, slowing, then dripping; gone in 0.44 s.
    /// 7 particles, under half a second. Every part gets the enemy's colour each time it plays (Hit Splash Tint, Hit
    /// Splash Colour: pumpkins orange, bugs lime, ghosts pale blue, slimes their own colour). Also gives the four
    /// Splash_Examples a Hit Splash Tint, so any of them can go in the slot instead.
    /// Tools > 429 Game > Enemies > Hit Splash Off (Back To Hit Pop) empties the slot: enemies show the old pop again.
    /// </summary>
    public static class EnemyHitSplashMenu
    {
        private const string Folder = "Assets/Prefabs/Enemies/Hit_FX";
        private const string SplashPath = Folder + "/Enemy_Hit_Splash.prefab";
        private const string ExamplesFolder = Folder + "/Splash_Examples";
        private const string SettingsPath = "Assets/Data/Combat/Hit Settings.asset";
        private const string MaterialPath = "Assets/Lana Studio/Hyper Casual FX/Materials/Circles_AB.mat";
        private const string Textures = "Assets/Lana Studio/Hyper Casual FX/Textures/";
        // No particle drawn bigger than this share of the view (a hit right under the eyes).
        private const float MaxScreen = 0.2f;

        private static Material material;

        [MenuItem("Tools/429 Game/Enemies/Build Enemy Hit Splash")]
        public static void Build()
        {
            material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) { Debug.LogError("Enemy hit splash: no " + MaterialPath); return; }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs/Enemies", "Hit_FX");

            var splash = Save(MakeSplash(), SplashPath);
            string examples = TintExamples();
            Debug.Log($"Enemy hit splash built: {SplashPath}. {SetUpSettings(splash)} {examples}");
        }

        [MenuItem("Tools/429 Game/Enemies/Hit Splash Off (Back To Hit Pop)")]
        public static void Off()
        {
            var asset = AssetDatabase.LoadAssetAtPath<HitSettings>(SettingsPath);
            if (asset == null) { Debug.LogError("Enemy hit splash: no " + SettingsPath); return; }
            var so = new SerializedObject(asset);
            so.FindProperty("splashEffect").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("Hit Settings: Hit Splash emptied. Enemies show the old hit pop again (Build Enemy Hit Splash puts it back).");
        }

        // ---------- the splash ----------

        private static GameObject MakeSplash()
        {
            var root = new GameObject("Enemy_Hit_Splash");

            // An upright comic splash shape popping open, a little tilted, then fading.
            var splat = Child(root, "Splat");
            Main(splat, life: (0.3f, 0.32f), size: (0.44f, 0.48f), speed: (0f, 0f),
                color: (C(1f, 0.6f, 0.08f), C(1f, 0.84f, 0.4f)), rotateDegrees: 18f);
            Burst(splat, 1);
            Shape(splat, null);
            SizeOver(splat, Curve((0f, 0.4f), (0.22f, 1f), (1f, 1.08f)));
            FadeOver(splat, Alpha((0f, 1f), (0.6f, 1f), (1f, 0f)));
            Look(splat, Sprites("Blast_directional"));

            // Six round drops flung out sideways in a ring (a wide cone, out of the hit), slowing, then dripping.
            var drops = Child(root, "Ring Drops");
            Main(drops, life: (0.36f, 0.44f), size: (0.06f, 0.085f), speed: (1.2f, 1.6f),
                color: (C(1f, 0.5f, 0f), C(1f, 0.84f, 0.4f)), gravity: 0.4f);
            Burst(drops, 6);
            Shape(drops, s => { s.shapeType = ParticleSystemShapeType.Cone; s.angle = 82f; s.radius = 0.05f; s.radiusThickness = 1f; });
            Slow(drops, 0.3f, 0.1f);
            SizeOver(drops, Curve((0f, 1f), (0.7f, 0.85f), (1f, 0.35f)));
            FadeOver(drops, Alpha((0f, 1f), (0.75f, 1f), (1f, 0f)));
            Look(drops, Sprites("Circle04"));

            root.AddComponent<HitSplashTint>();
            return root;
        }

        // ---------- the Hit Settings ----------

        // Fills Hit Splash, unless it already holds something else (chosen by hand).
        private static string SetUpSettings(GameObject splash)
        {
            var asset = AssetDatabase.LoadAssetAtPath<HitSettings>(SettingsPath);
            if (asset == null) return "No " + SettingsPath + ": put Enemy_Hit_Splash in your Hit Settings (Hit Splash) by hand.";
            var so = new SerializedObject(asset);
            var p = so.FindProperty("splashEffect");
            if (p == null) return "Hit Settings has no Hit Splash field!";
            var now = p.objectReferenceValue as GameObject;
            if (now != null && now != splash) return $"Hit Settings: Hit Splash kept as {now.name} (set by hand).";
            p.objectReferenceValue = splash;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return "Hit Settings: Hit Splash set (the pop is off on enemies while it's set).";
        }

        // The four examples get a Hit Splash Tint too, so each takes the enemy's colour if it's put in the slot.
        private static string TintExamples()
        {
            if (!AssetDatabase.IsValidFolder(ExamplesFolder)) return "";
            int added = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { ExamplesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponent<HitSplashTint>() != null) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    root.AddComponent<HitSplashTint>();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    added++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            return added > 0 ? $"Hit Splash Tint added to {added} Splash_Examples." : "";
        }

        // ---------- building blocks ----------

        private static GameObject Save(GameObject root, string path)
        {
            try { return PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { Object.DestroyImmediate(root); }
        }

        private static ParticleSystem Child(GameObject root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            return go.AddComponent<ParticleSystem>();
        }

        // RotateDegrees: turned up to this much either way (below 0: any way round).
        private static void Main(ParticleSystem ps, (float, float) life, (float, float) size, (float, float) speed,
            (Color, Color) color, float gravity = 0f, float rotateDegrees = -1f)
        {
            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            // Local: the whole splash grows and shrinks with its size (the pool never moves a copy while it plays).
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.Item1, life.Item2);
            main.startSize = new ParticleSystem.MinMaxCurve(size.Item1, size.Item2);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.Item1, speed.Item2);
            main.startColor = new ParticleSystem.MinMaxGradient(color.Item1, color.Item2);
            main.startRotation = rotateDegrees < 0f
                ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f)
                : new ParticleSystem.MinMaxCurve(-rotateDegrees * Mathf.Deg2Rad, rotateDegrees * Mathf.Deg2Rad);
            main.gravityModifier = gravity;
            main.maxParticles = 16;
            main.stopAction = ParticleSystemStopAction.None;
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[0]);
        }

        private static void Burst(ParticleSystem ps, int count)
        {
            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        private static void Shape(ParticleSystem ps, System.Action<ParticleSystem.ShapeModule> set)
        {
            var shape = ps.shape;
            shape.enabled = set != null;
            set?.Invoke(shape);
        }

        // Slows down to this speed: Dampen is how much of the speed over it goes each frame.
        private static void Slow(ParticleSystem ps, float limit, float dampen)
        {
            var slow = ps.limitVelocityOverLifetime;
            slow.enabled = true;
            slow.limit = limit;
            slow.dampen = dampen;
        }

        private static void SizeOver(ParticleSystem ps, AnimationCurve curve)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        private static void FadeOver(ParticleSystem ps, GradientAlphaKey[] alphas)
        {
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alphas);
            fade.color = new ParticleSystem.MinMaxGradient(g);
        }

        // Circles_AB, one of the sprites at random, facing the eyes.
        private static void Look(ParticleSystem ps, List<Sprite> sprites)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.maxParticleSize = MaxScreen;
            r.minParticleSize = 0f;
            r.sortMode = ParticleSystemSortMode.None;
            r.alignment = ParticleSystemRenderSpace.View;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var sheet = ps.textureSheetAnimation;
            if (sprites.Count == 0) { sheet.enabled = false; return; }
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            while (sheet.spriteCount > 0) sheet.RemoveSprite(0);
            foreach (var s in sprites) sheet.AddSprite(s);
            sheet.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
            // One sprite per particle, picked at random, kept for its life.
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f, sprites.Count > 1 ? 0.999f : 0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f);
            sheet.cycleCount = 1;
        }

        private static List<Sprite> Sprites(string texture)
        {
            return AssetDatabase.LoadAllAssetsAtPath(Textures + texture + ".png").OfType<Sprite>().OrderBy(s => s.name).ToList();
        }

        private static Color C(float r, float g, float b) => new(r, g, b, 1f);

        private static AnimationCurve Curve(params (float t, float v)[] keys)
        {
            var c = new AnimationCurve(keys.Select(k => new Keyframe(k.t, k.v)).ToArray());
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        private static GradientAlphaKey[] Alpha(params (float t, float a)[] keys) =>
            keys.Select(k => new GradientAlphaKey(k.a, k.t)).ToArray();
    }
}
