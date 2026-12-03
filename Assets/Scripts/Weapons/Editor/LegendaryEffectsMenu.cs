using UnityEditor;
using UnityEngine;

namespace Game.Weapons.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Weapons > Legendary Gear Effects (user 2026-12-03, picked the "top picks": the sword's air blade
    /// and the shield's sparks). Re-runnable, never the scene. It:
    /// - builds Prefabs/Effects/Legendary/Legendary_Shield_Sparks (12 short gold sparks thrown off the shield's face + one
    ///   ring flash; pooled by EffectPool) and its 2 gold materials (copies of the Fairy Dart Sparkle / Flash materials);
    /// - Pie_Knight_Shield_Legendary: Block Effect = the sparks (size 1, was Hit_Blast 0.15), Sparks When Hit on;
    /// - Pie_Knight_Sword_Legendary: Sword Air Blade (the Fairy Line material, Fairy_Dart_Hit burst, magic_arrow_hit_1,
    ///   whoosh on the throw).
    /// </summary>
    public static class LegendaryEffectsMenu
    {
        private const string Log = "[Legendary]";
        private const string Folder = "Assets/Prefabs/Effects/Legendary";
        private const string SparksPath = Folder + "/Legendary_Shield_Sparks.prefab";
        private const string SparkMatPath = Folder + "/Legendary_Spark_Mat.mat";
        private const string FlashMatPath = Folder + "/Legendary_Flash_Mat.mat";
        private const string SparkSource = "Assets/Data/Effects/Fairy Hands/Fairy Dart Sparkle.mat";
        private const string FlashSource = "Assets/Data/Effects/Fairy Hands/Fairy Dart Flash.mat";
        private const string ShieldPath = "Assets/Prefabs/Items/Pie_Knight_Shield_Legendary.prefab";
        private const string SwordPath = "Assets/Prefabs/Items/Pie_Knight_Sword_Legendary.prefab";
        private const string LinePath = "Assets/Data/Effects/Fairy Hands/Fairy Line.mat";
        private const string BurstPath = "Assets/Prefabs/Player/Fairy_Dart_Hit.prefab";
        private const string HitSoundPath = "Assets/Audio/SFX/magic_arrow_hit_1.wav";
        private const string WhooshPath = "Assets/Audio/SFX/whoosh.wav";
        private static readonly Color Gold = new(1f, 0.82f, 0.32f, 1f);
        private static readonly Color Orange = new(1f, 0.55f, 0.12f, 1f);

        [MenuItem("Tools/429 Game/Weapons/Legendary Gear Effects")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop Play mode first; nothing changed."); return; }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs/Effects", "Legendary");
            var sparkMat = CopyMaterial(SparkSource, SparkMatPath, Gold);
            var flashMat = CopyMaterial(FlashSource, FlashMatPath, new Color(1f, 0.93f, 0.7f, 1f));
            if (sparkMat == null || flashMat == null) { Debug.LogError($"{Log} Missing {SparkSource} or {FlashSource}; nothing changed."); return; }
            var sparks = BuildSparks(sparkMat, flashMat);

            var root = PrefabUtility.LoadPrefabContents(ShieldPath);
            try
            {
                var gear = root.GetComponent<LegendaryGear>();
                var so = new SerializedObject(gear);
                so.FindProperty("blockEffect").objectReferenceValue = sparks;
                so.FindProperty("blockEffectSize").floatValue = 1f;
                so.FindProperty("sparksWhenHit").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, ShieldPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            root = PrefabUtility.LoadPrefabContents(SwordPath);
            try
            {
                var blade = root.GetComponent<SwordAirBlade>() ?? root.AddComponent<SwordAirBlade>();
                blade.SetUp(AssetDatabase.LoadAssetAtPath<Material>(LinePath), AssetDatabase.LoadAssetAtPath<GameObject>(BurstPath),
                            AssetDatabase.LoadAssetAtPath<AudioClip>(HitSoundPath), AssetDatabase.LoadAssetAtPath<AudioClip>(WhooshPath));
                EditorUtility.SetDirty(blade);
                PrefabUtility.SaveAsPrefabAsset(root, SwordPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            AssetDatabase.SaveAssets();
            Debug.Log($"{Log} Legendary Gear Effects: {SparksPath} built; shield block/hit sparks on; sword air blade on.");
        }

        [MenuItem("Tools/429 Game/Weapons/Legendary Gear Effects", true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        private static Material CopyMaterial(string source, string path, Color colour)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(source);
            if (src == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(src);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.CopyPropertiesFromMaterial(src);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colour);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", colour);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Sparks fly out along the effect's +Z (EffectPool turns it to face away from the shield).
        private static GameObject BuildSparks(Material sparkMat, Material flashMat)
        {
            var go = new GameObject("Legendary_Shield_Sparks");
            try
            {
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = 0.4f;
                main.loop = false;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
                main.startColor = new ParticleSystem.MinMaxGradient(Gold, Orange);
                main.gravityModifier = 0.6f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.maxParticles = 20;
                main.stopAction = ParticleSystemStopAction.None;
                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 38f;
                shape.radius = 0.03f;
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));
                var colour = ps.colorOverLifetime;
                colour.enabled = true;
                var fade = new Gradient();
                fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                             new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
                colour.color = fade;
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.035f;
                renderer.lengthScale = 1.5f;
                renderer.sharedMaterial = sparkMat;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                var flashGo = new GameObject("Flash");
                flashGo.transform.SetParent(go.transform, false);
                var flash = flashGo.AddComponent<ParticleSystem>();
                var fm = flash.main;
                fm.duration = 0.2f;
                fm.loop = false;
                fm.startLifetime = 0.14f;
                fm.startSpeed = 0f;
                fm.startSize = 0.22f;
                fm.startColor = new Color(1f, 0.95f, 0.75f, 1f);
                fm.simulationSpace = ParticleSystemSimulationSpace.World;
                fm.scalingMode = ParticleSystemScalingMode.Hierarchy;
                fm.maxParticles = 2;
                var fe = flash.emission;
                fe.rateOverTime = 0f;
                fe.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                var fs = flash.shape;
                fs.enabled = false;
                var fsize = flash.sizeOverLifetime;
                fsize.enabled = true;
                fsize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.6f)));
                var fcol = flash.colorOverLifetime;
                fcol.enabled = true;
                var ffade = new Gradient();
                ffade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                              new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                fcol.color = ffade;
                var fr = flashGo.GetComponent<ParticleSystemRenderer>();
                fr.renderMode = ParticleSystemRenderMode.Billboard;
                fr.sharedMaterial = flashMat;
                fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fr.receiveShadows = false;

                return PrefabUtility.SaveAsPrefabAsset(go, SparksPath);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
