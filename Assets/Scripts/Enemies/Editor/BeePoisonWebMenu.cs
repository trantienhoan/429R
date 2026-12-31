using System.Collections.Generic;
using Game.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > Bee Poison Web (Purple Web Shots). User 2026-12-04: "make the bee spit out purple web,
    /// with web property, like a poison web thing. make it stronger than the spider's web also."
    /// The bees' shot (Bee_Poison_Sting for the bee bosses, its variant Bee_Poison_Sting_Small for the small and normal
    /// bees) becomes a purple web ball:
    /// - the spider's web ball model and size (Spider_Web_Ball), in a purple copy of its material (Bee Poison Web: the
    ///   user's Bedroom_Set_1 atlas, tinted purple, with a soft purple glow so it reads on the dark rooftop); the purple
    ///   trail and the straight flight (no gravity) stay;
    /// - it adds web like a spider's web ball, only more: 0.4 a hit from a boss (3 hits fill it), 0.3 from a small or
    ///   normal bee (4 hits); a spider's adds 0.2 (5 hits);
    /// - a full web a bee's shot finishes holds the player 1.4 times as long (7 s, a spider's 5 s);
    /// - its web shows purple on the view and over the heart (Web Ball: Web Colour; Player Web: Tint);
    /// - it splats in a purple puff (user 2026-12-04: "make the purple splat effect purple too"):
    ///   Smoke_Flash_Small_Puff_Purple, a variant of the white Smoke_Flash_Small_Puff (which stays white everywhere else)
    ///   with its particles' start colours turned purple, light to dark as the white ones were light to dark;
    /// - the poison stays as it was: bosses 2 a second for 5 s, small and normal bees 1 a second for 4 s; its hit is the
    ///   bee's bite damage (Spider Brain's Damage Times: x1.5, bosses x1.4).
    /// Re-runnable: the numbers are absolute. Bee Bosses Stay High (Balance 2026-11-10) builds the old violet sphere, so it
    /// runs this after itself. Greyed out in Play.
    /// </summary>
    public static class BeePoisonWebMenu
    {
        private const string MenuPath = "Tools/429 Game/Enemies/Bee Poison Web (Purple Web Shots)";
        private const string LogTitle = "[Bee Poison Web]";
        private const string Smarter = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private const string WebBallPath = Smarter + "Spider_Web_Ball.prefab";
        private const string StingPath = Smarter + "Bee_Poison_Sting.prefab";
        private const string SmallStingPath = Smarter + "Bee_Poison_Sting_Small.prefab";
        private const string AtlasMaterialPath = "Assets/Materials/Bedroom_Set_1_Mat.mat";
        private const string WebMaterialPath = "Assets/Data/Effects/Bee Poison Web.mat";
        private const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab";
        private const string PurplePuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Purple.prefab";
        // The puff's whites and greys become these purples: white -> Light, black -> Dark (by brightness).
        private static readonly Color PuffLight = new(0.9f, 0.72f, 1f);
        private static readonly Color PuffDark = new(0.42f, 0.14f, 0.62f);

        /// <summary>The purple of the bees' poison web (the old violet sting's colour).</summary>
        public static readonly Color WebColour = new(0.72f, 0.3f, 1f);
        // Its glow, as a share of the colour: enough to read on the dark rooftop, not a light.
        private const float GlowShare = 0.35f;
        private const float BossWebAdded = 0.4f;
        private const float SmallWebAdded = 0.3f;
        private const float HoldTimes = 1.4f;

        [MenuItem(MenuPath)]
        private static void RunMenu()
        {
            var log = new List<string>();
            Apply(log);
            Debug.Log(LogTitle + " Done.\n" + string.Join("\n", log));
        }

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Makes the bees' shots purple poison web balls (see the class). Notes go to <paramref name="log"/>.</summary>
        public static void Apply(List<string> log)
        {
            var webBall = AssetDatabase.LoadAssetAtPath<GameObject>(WebBallPath);
            if (webBall == null || !webBall.TryGetComponent(out MeshFilter webFilter) || !webBall.TryGetComponent(out WebBall webBallScript))
            {
                log.Add("Spider_Web_Ball (or its Mesh Filter / Web Ball) is missing: nothing changed");
                return;
            }
            var material = WebMaterial(log);
            var purplePuff = PurplePuff(log);
            var spider = new SerializedObject(webBallScript);
            float spiderRadius = spider.FindProperty("radius").floatValue;
            float spiderSplat = spider.FindProperty("splatScale").floatValue;

            Edit(StingPath, log, root =>
            {
                root.transform.localScale = webBall.transform.localScale;
                if (root.TryGetComponent(out MeshFilter filter)) filter.sharedMesh = webFilter.sharedMesh;
                if (root.TryGetComponent(out MeshRenderer renderer))
                {
                    if (material != null) renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                if (root.TryGetComponent(out Rigidbody body)) body.useGravity = false;
                if (!root.TryGetComponent(out WebBall web)) return "no Web Ball";
                var so = new SerializedObject(web);
                so.FindProperty("webAdded").floatValue = BossWebAdded;
                so.FindProperty("webHoldTimes").floatValue = HoldTimes;
                so.FindProperty("webColour").colorValue = WebColour;
                so.FindProperty("radius").floatValue = spiderRadius;
                so.FindProperty("splatScale").floatValue = spiderSplat;
                if (purplePuff != null) so.FindProperty("splatEffect").objectReferenceValue = purplePuff;
                so.ApplyModifiedPropertiesWithoutUndo();
                var bounds = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds.size * root.transform.localScale.x : Vector3.zero;
                return $"web ball model at scale {root.transform.localScale.x:0.##} ({bounds.x * 100f:0}x{bounds.y * 100f:0}x{bounds.z * 100f:0} cm at size 1), " +
                       $"Bee Poison Web material, web {BossWebAdded} a hit, holds x{HoldTimes}, purple, hit radius {spiderRadius}";
            });

            Edit(SmallStingPath, log, root =>
            {
                if (!root.TryGetComponent(out WebBall web)) return "no Web Ball";
                var so = new SerializedObject(web);
                so.FindProperty("webAdded").floatValue = SmallWebAdded;
                so.ApplyModifiedPropertiesWithoutUndo();
                // The rest of the look and the web's hold and colour come from Bee_Poison_Sting.
                int reverted = 0;
                foreach (var field in new[] { "webHoldTimes", "webColour", "radius", "splatScale", "splatEffect", "lifetime", "playerEvent" })
                {
                    var property = so.FindProperty(field);
                    if (property == null || !property.prefabOverride) continue;
                    PrefabUtility.RevertPropertyOverride(property, InteractionMode.AutomatedAction);
                    reverted++;
                }
                return $"web {SmallWebAdded} a hit; the rest from Bee_Poison_Sting" + (reverted > 0 ? $" ({reverted} overrides reverted)" : "");
            });
            AssetDatabase.SaveAssets();

            foreach (var path in new[] { StingPath, SmallStingPath })
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null || !asset.TryGetComponent(out WebBall web)) continue;
                var so = new SerializedObject(web);
                log.Add($"{asset.name} now: web {so.FindProperty("webAdded").floatValue}, hold x{so.FindProperty("webHoldTimes").floatValue}, " +
                        $"colour {so.FindProperty("webColour").colorValue}, poison {so.FindProperty("poisonPerSecond").floatValue}/s for " +
                        $"{so.FindProperty("poisonSeconds").floatValue} s, mesh {(asset.TryGetComponent(out MeshFilter f) && f.sharedMesh != null ? f.sharedMesh.name : "none")}, " +
                        $"splat {(so.FindProperty("splatEffect").objectReferenceValue != null ? so.FindProperty("splatEffect").objectReferenceValue.name : "none")}");
            }
        }

        // The purple splat puff: a variant of the white one, made once; its colours set every run.
        private static GameObject PurplePuff(List<string> log)
        {
            var white = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
            if (white == null)
            {
                log.Add("Smoke_Flash_Small_Puff is missing: the splat keeps its puff");
                return null;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PurplePuffPath) == null)
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
                try
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(white, scene);
                    instance.name = "Smoke_Flash_Small_Puff_Purple";
                    PrefabUtility.SaveAsPrefabAsset(instance, PurplePuffPath);
                    log.Add("Smoke_Flash_Small_Puff_Purple made (a variant of Smoke_Flash_Small_Puff)");
                }
                finally
                {
                    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                }
            }
            var root = PrefabUtility.LoadPrefabContents(PurplePuffPath);
            var whiteSystems = white.GetComponentsInChildren<ParticleSystem>(true);
            var notes = new List<string>();
            try
            {
                // From the white puff's own colours (same systems in the same order: it's a variant), so a second run
                // gives the same purples.
                var systems = root.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < systems.Length && i < whiteSystems.Length; i++)
                {
                    var main = systems[i].main;
                    main.startColor = Purple(whiteSystems[i].main.startColor);
                    notes.Add(systems[i].name);
                }
                PrefabUtility.SaveAsPrefabAsset(root, PurplePuffPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            log.Add("Smoke_Flash_Small_Puff_Purple: start colours purple on " + string.Join(", ", notes));
            return AssetDatabase.LoadAssetAtPath<GameObject>(PurplePuffPath);
        }

        // Every colour of a start colour, whatever its mode, turned purple by its brightness; alpha kept.
        private static ParticleSystem.MinMaxGradient Purple(ParticleSystem.MinMaxGradient from)
        {
            var to = from;
            to.colorMin = Purple(from.colorMin);
            to.colorMax = Purple(from.colorMax);
            to.color = Purple(from.color);
            if (from.gradientMin != null) to.gradientMin = Purple(from.gradientMin);
            if (from.gradientMax != null) to.gradientMax = Purple(from.gradientMax);
            if (from.gradient != null) to.gradient = Purple(from.gradient);
            to.mode = from.mode;
            return to;
        }

        private static Gradient Purple(Gradient from)
        {
            var keys = from.colorKeys;
            for (int i = 0; i < keys.Length; i++) keys[i].color = Purple(keys[i].color);
            var to = new Gradient { mode = from.mode };
            to.SetKeys(keys, from.alphaKeys);
            return to;
        }

        private static Color Purple(Color from)
        {
            float brightness = Mathf.Clamp01(from.r * 0.3f + from.g * 0.59f + from.b * 0.11f);
            var c = Color.Lerp(PuffDark, PuffLight, brightness);
            c.a = from.a;
            return c;
        }

        // The purple web's material, made once: the painted purple silk (Spider Silk Look), or with the old web balls a
        // purple copy of their own material (the user's atlas); its look is set every run.
        private static Material WebMaterial(List<string> log)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(WebMaterialPath);
            if (material == null)
            {
                if (!AssetDatabase.CopyAsset(AtlasMaterialPath, WebMaterialPath))
                {
                    log.Add("couldn't copy " + AtlasMaterialPath + ": the shot keeps its material");
                    return null;
                }
                material = AssetDatabase.LoadAssetAtPath<Material>(WebMaterialPath);
                log.Add("Bee Poison Web material made (a copy of Bedroom_Set_1_Mat)");
            }
            if (material == null) return null;
            if (WebSilkMenu.IsOn) WebSilkMenu.DressPoison(material);
            else DressOld(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The old web balls' look on this material: their atlas, tinted purple, with a little glow.</summary>
        public static void DressOld(Material material)
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMaterialPath);
            if (atlas != null && material.GetTexture("_BaseMap") != atlas.GetTexture("_BaseMap")) material.CopyPropertiesFromMaterial(atlas);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", WebColour);
            if (material.HasProperty("_Color")) material.SetColor("_Color", WebColour);
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", WebColour * GlowShare);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(material);
        }

        private static void Edit(string path, List<string> log, System.Func<GameObject, string> change)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                log.Add(System.IO.Path.GetFileNameWithoutExtension(path) + ": missing");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                string note = change(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.Add(root.name + ": " + note);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
