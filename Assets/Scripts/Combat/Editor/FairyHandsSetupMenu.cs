using System.Collections.Generic;
using Game.Combat;
using Game.Weapons;
using UnityEditor;
using UnityEngine;
using static UnityEngine.ParticleSystem;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Player > Build Fairy Hands (user, 2026-12-03: the finger light that paints shapes in the air, and
    /// the palm charge). Builds, in the Fairy's green:
    /// - Prefabs/Player/Fairy_Dart_Hit: a green copy of the Magic Bow's Light_Arrow_Hit, the burst where a flying shape
    ///   hits and where a charged hit lands;
    /// - Prefabs/Player/Fairy_Light: a green Point Light with a soft glowing orb and sparkles drifting off it (the
    ///   fingertip and the palm light);
    /// - Data/Effects/Fairy Hands/Fairy Line (+ Fairy_Line.png, soft across its width): the painted line;
    /// - Resources/Fairy Hands Settings, pointing at them and at the sounds (A_magical_glowing when charged and when a
    ///   boong is lit, magic_bow_shoot_1/2 when a shape is punched away, magic_arrow_hit_1 when it or a charged hit lands).
    /// The first version's flick dart (Prefabs/Player/Fairy_Dart and its body/trail materials) is removed. Running it
    /// again rebuilds everything in place (same files). The Fists add the Fairy Hand to the controllers by themselves
    /// while the game runs: no scene change.
    /// </summary>
    public static class FairyHandsSetupMenu
    {
        private const string ArrowPath = "Assets/Prefabs/Weapon/Light_Arrow.prefab";
        private const string ArrowHitPath = "Assets/Prefabs/Weapon/Light_Arrow_Hit.prefab";
        private const string DartPath = "Assets/Prefabs/Player/Fairy_Dart.prefab";
        private const string DartHitPath = "Assets/Prefabs/Player/Fairy_Dart_Hit.prefab";
        private const string LightPath = "Assets/Prefabs/Player/Fairy_Light.prefab";
        private const string LineTexturePath = "Assets/Data/Effects/Fairy Hands/Fairy_Line.png";
        private const string MaterialFolder = "Assets/Data/Effects/Fairy Hands";
        private const string SettingsPath = "Assets/Resources/Fairy Hands Settings.asset";
        private const string GlowSource = "Assets/Data/Effects/Light Arrow Sparkle.mat";
        private const string StarTexture = "Assets/Lana Studio/Hyper Casual FX/Textures/Flare02.png";
        private const string Sfx = "Assets/Audio/SFX/";

        private const float DartSize = 0.6f;
        private const float GreenHue = 0.37f;
        private static readonly Color Green = new(0.45f, 1f, 0.55f);
        private static readonly Color Mint = new(0.8f, 1f, 0.85f);
        private static readonly Color Gold = new(1f, 0.9f, 0.55f);

        [MenuItem("Tools/429 Game/Player/Build Fairy Hands")]
        public static void Run() => Debug.Log("[Fairy Hands] " + Build());

        [MenuItem("Tools/429 Game/Player/Build Fairy Hands", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Build()
        {
            EnsureFolder(MaterialFolder);
            int materials = 0;
            var hit = Recolour(ArrowHitPath, DartHitPath, "Fairy_Dart_Hit", 1f, ref materials, null);
            var light = BuildLight(ref materials);
            var line = BuildLine();
            materials++;
            string removed = RemoveOldDart();

            var settings = AssetDatabase.LoadAssetAtPath<FairyHandsSettings>(SettingsPath);
            if (settings == null)
            {
                EnsureFolder("Assets/Resources");
                settings = ScriptableObject.CreateInstance<FairyHandsSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            var shots = new List<AudioClip>();
            foreach (var name in new[] { "magic_bow_shoot_1.wav", "magic_bow_shoot_2.wav" })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + name);
                if (clip != null) shots.Add(clip);
            }
            var chime = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "A_magical_glowing.wav");
            var landed = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "magic_arrow_hit_1.wav");
            settings.SetUp(light, line, hit, chime, shots.ToArray(), landed, chime);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return $"built {DartHitPath}, {LightPath}, {LineTexturePath} ({materials} materials in {MaterialFolder}); " +
                   $"settings {SettingsPath}: {shots.Count} shot sounds, chime {(chime != null ? chime.name : "none")}, " +
                   $"hit {(landed != null ? landed.name : "none")}; {removed}";
        }

        // The first version's flick dart and the materials only it used.
        private static string RemoveOldDart()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(DartPath) == null) return "no old dart";
            var keep = new HashSet<string>(AssetDatabase.GetDependencies(DartHitPath, true));
            var gone = new List<string>();
            foreach (var dependency in AssetDatabase.GetDependencies(DartPath, true))
            {
                if (dependency == DartPath || keep.Contains(dependency) || !dependency.StartsWith(MaterialFolder + "/")) continue;
                if (AssetDatabase.DeleteAsset(dependency)) gone.Add(System.IO.Path.GetFileName(dependency));
            }
            AssetDatabase.DeleteAsset(DartPath);
            return "removed the old Fairy_Dart" + (gone.Count > 0 ? " and " + string.Join(", ", gone) : "");
        }

        // The painted line: a soft strip (bright middle, soft edges across its width, even along it), additive green.
        private static Material BuildLine()
        {
            const int width = 4, height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                float v = Mathf.Abs((y + 0.5f) / height - 0.5f) * 2f;
                float core = Mathf.Pow(Mathf.Clamp01(1f - v), 1.6f);
                float glow = Mathf.Clamp01(1f - v * 0.85f) * 0.45f;
                float a = Mathf.Clamp01(core + glow * (1f - core));
                for (int x = 0; x < width; x++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            texture.Apply();
            System.IO.File.WriteAllBytes(LineTexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(LineTexturePath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(LineTexturePath) is TextureImporter importer)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            var stripe = AssetDatabase.LoadAssetAtPath<Texture2D>(LineTexturePath);
            var source = AssetDatabase.LoadAssetAtPath<Material>(GlowSource);
            return SaveMaterial(Tinted(source, new Color(0.55f, 1f, 0.62f), stripe), "Fairy Line");
        }

        // A green copy of a prefab: every material, colour, trail, particle and light turned the Fairy's green.
        private static GameObject Recolour(string sourcePath, string outPath, string name, float scale, ref int materials,
            System.Action<GameObject> extra)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (source == null) return AssetDatabase.LoadAssetAtPath<GameObject>(outPath);
            var go = Object.Instantiate(source);
            go.name = name;
            go.transform.localScale = source.transform.localScale * scale;
            var made = new Dictionary<Material, Material>();
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    if (!made.TryGetValue(shared[i], out var green))
                    {
                        string part = shared[i].name.Replace("Light Arrow", "").Trim();
                        green = SaveMaterial(GreenCopy(shared[i]), "Fairy Dart " + (part.Length > 0 ? part : "Body"));
                        made[shared[i]] = green;
                        materials++;
                    }
                    shared[i] = green;
                }
                renderer.sharedMaterials = shared;
                if (renderer is TrailRenderer trail)
                {
                    trail.colorGradient = Greener(trail.colorGradient);
                    trail.widthMultiplier *= scale;
                }
                else if (renderer is LineRenderer line)
                {
                    line.colorGradient = Greener(line.colorGradient);
                    line.widthMultiplier *= scale;
                }
            }
            foreach (var system in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.startColor = Greener(main.startColor);
                if (!Mathf.Approximately(scale, 1f)) main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                var colour = system.colorOverLifetime;
                if (colour.enabled) colour.color = Greener(colour.color);
                var trails = system.trails;
                if (trails.enabled) trails.colorOverLifetime = Greener(trails.colorOverLifetime);
            }
            foreach (var lamp in go.GetComponentsInChildren<Light>(true))
            {
                lamp.color = Greener(lamp.color);
                lamp.range *= scale;
            }
            extra?.Invoke(go);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, outPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // The palm light: a green Point Light, a soft orb with a brighter middle, and sparkles drifting off it.
        private static GameObject BuildLight(ref int materials)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(GlowSource);
            var star = AssetDatabase.LoadAssetAtPath<Texture2D>(StarTexture);
            var glowMaterial = SaveMaterial(Tinted(source, Green, null), "Fairy Light Glow");
            var starMaterial = SaveMaterial(Tinted(source, Mint, star), "Fairy Light Star");
            materials += 2;

            var root = new GameObject("Fairy_Light");
            var lamp = root.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = Green;
            lamp.range = 2.2f;
            lamp.intensity = 1.6f;
            lamp.shadows = LightShadows.None;

            Orb(root, "Glow", glowMaterial, 0.085f, new Color(Green.r, Green.g, Green.b, 0.85f));
            Orb(root, "Core", glowMaterial, 0.035f, new Color(0.9f, 1f, 0.92f, 1f));

            var sparkles = MakeSystem(root, "Sparkles", starMaterial, 60);
            var main = sparkles.main;
            main.startLifetime = new MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new MinMaxCurve(0.02f, 0.08f);
            main.startSize = new MinMaxCurve(0.008f, 0.018f);
            main.startRotation = new MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new MinMaxGradient(Mint, Gold);
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = sparkles.emission;
            emission.rateOverTime = 12f;
            var shape = sparkles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.025f;
            var fade = sparkles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(1f, 1f, 0f));

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, LightPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // One soft glowing ball that keeps glowing (a few long overlapping puffs, breathing in size).
        private static void Orb(GameObject root, string name, Material material, float size, Color colour)
        {
            var system = MakeSystem(root, name, material, 6);
            var main = system.main;
            main.startLifetime = 0.6f;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = colour;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = system.emission;
            emission.rateOverTime = 6f;
            var shape = system.shape;
            shape.enabled = false;
            var grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.75f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.75f)));
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(0f, 1f, 0f));
        }

        private static ParticleSystem MakeSystem(GameObject root, string name, Material material, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = max;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static Gradient Alpha(float start, float middle, float end)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(start, 0f), new GradientAlphaKey(middle, 0.35f), new GradientAlphaKey(end, 1f) });
            return gradient;
        }

        private static Material Tinted(Material source, Color colour, Texture texture)
        {
            var material = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            SetColour(material, colour);
            if (texture != null)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            }
            return material;
        }

        private static Material GreenCopy(Material source)
        {
            var material = new Material(source);
            foreach (var property in new[] { "_BaseColor", "_Color", "_TintColor", "_EmissionColor" })
            {
                if (material.HasProperty(property)) material.SetColor(property, Greener(material.GetColor(property)));
            }
            return material;
        }

        private static void SetColour(Material material, Color colour)
        {
            foreach (var property in new[] { "_BaseColor", "_Color", "_TintColor" })
            {
                if (material.HasProperty(property)) material.SetColor(property, colour);
            }
        }

        // Saved in the material folder; over the old file if there is one (same file, so links stay).
        private static Material SaveMaterial(Material material, string name)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            material.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(material, path);
                return material;
            }
            EditorUtility.CopySerialized(material, existing);
            existing.name = name;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(material);
            return existing;
        }

        // The same colour in the Fairy's green (white stays white, the gold turns green).
        private static Color Greener(Color colour)
        {
            Color.RGBToHSV(colour, out _, out float s, out float v);
            var green = Color.HSVToRGB(GreenHue, s, v, true);
            green.a = colour.a;
            return green;
        }

        private static Gradient Greener(Gradient gradient)
        {
            if (gradient == null) return null;
            var keys = gradient.colorKeys;
            for (int i = 0; i < keys.Length; i++) keys[i].color = Greener(keys[i].color);
            var result = new Gradient { mode = gradient.mode };
            result.SetKeys(keys, gradient.alphaKeys);
            return result;
        }

        private static MinMaxGradient Greener(MinMaxGradient value)
        {
            switch (value.mode)
            {
                case ParticleSystemGradientMode.Color:
                    return new MinMaxGradient(Greener(value.color));
                case ParticleSystemGradientMode.TwoColors:
                    return new MinMaxGradient(Greener(value.colorMin), Greener(value.colorMax));
                case ParticleSystemGradientMode.Gradient:
                    return new MinMaxGradient(Greener(value.gradient));
                case ParticleSystemGradientMode.TwoGradients:
                    return new MinMaxGradient(Greener(value.gradientMin), Greener(value.gradientMax));
                case ParticleSystemGradientMode.RandomColor:
                    var random = new MinMaxGradient(Greener(value.gradient)) { mode = ParticleSystemGradientMode.RandomColor };
                    return random;
                default:
                    return value;
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
