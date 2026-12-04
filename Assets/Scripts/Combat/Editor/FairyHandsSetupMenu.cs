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
    /// - Prefabs/Player/Fairy_Beam_Glow (Fairy Beam Glow, user 2026-12-04): the two-hand beam's charging ball (weak at
    ///   first, flashy when full: core, halo, lens star, rays, rings, motes, orbiting sparkles, crackles, a pop) and its
    ///   fired beam (green with a white-hot core line, sparks along it, flares at both ends);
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
        private const string BeamGlowPath = "Assets/Prefabs/Player/Fairy_Beam_Glow.prefab";
        private const string SeedFlashPath = "Assets/Prefabs/Player/Fairy_Seed_Flash.prefab";
        private const string SeedLossPath = "Assets/Prefabs/Player/Fairy_Seed_Loss.prefab";
        private const string LanaTextures = "Assets/Lana Studio/Hyper Casual FX/Textures/";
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
            var beamGlow = BuildBeamGlow(ref materials, line);
            var seedFlash = BuildSeedFlash();
            var seedLoss = BuildSeedLoss();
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
            // Picking up a seed piece (Seed Power): a sparkle burst over the piece's own holy_seed_2.
            settings.SetUp(light, line, hit, chime, shots.ToArray(), landed, chime, beamGlow, Clip("fairy_beam_pop"), seedFlash, seedLoss);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return $"built {DartHitPath}, {LightPath}, {BeamGlowPath}, {SeedFlashPath}, {SeedLossPath}, {LineTexturePath} ({materials} materials in {MaterialFolder}); " +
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

        // The two-hand beam's look (Fairy Beam Glow): white billboards (each coloured by the glow at run time), particles,
        // a light and two lines. Its numbers live in FairyBeamGlow (sizes and rates by the charge).
        private static FairyBeamGlow BuildBeamGlow(ref int materials, Material lineMaterial)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(GlowSource);
            var dot = SaveMaterial(Tinted(source, Color.white, Lana("Circle01")), "Fairy Beam Dot");
            var soft = SaveMaterial(Tinted(source, Color.white, Lana("Circle03")), "Fairy Beam Soft");
            var flare = SaveMaterial(Tinted(source, Color.white, Lana("Flare03")), "Fairy Beam Flare");
            var rays = SaveMaterial(Tinted(source, Color.white, Lana("Ray01")), "Fairy Beam Rays");
            var ring = SaveMaterial(Tinted(source, Color.white, Lana("Circle06")), "Fairy Beam Ring");
            var spark = SaveMaterial(Tinted(source, new Color(0.85f, 1f, 0.88f), Lana("Circle01")), "Fairy Beam Spark");
            var starBig = SaveMaterial(Tinted(source, Color.white, Lana("Flare02")), "Fairy Beam Star Big");
            var shockwave = SaveMaterial(Tinted(source, Color.white, Lana("Shockwave_spiky")), "Fairy Beam Shock");
            var beamLine = SaveMaterial(Tinted(lineMaterial != null ? lineMaterial : source, Color.white, null), "Fairy Beam Line");
            var starMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Fairy Light Star.mat");
            materials += 9;

            var root = new GameObject("Fairy_Beam_Glow");
            var glow = root.AddComponent<FairyBeamGlow>();
            var boards = new Dictionary<string, Renderer>();
            foreach (var (name, material) in new[] { ("Halo", soft), ("Rays", rays), ("Rays2", rays), ("Ring", ring), ("Shock", shockwave), ("Flash", soft), ("Star2", starBig), ("Star", flare), ("Core", dot), ("Impact", flare) })
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>();
                var board = go.AddComponent<MeshRenderer>();
                board.sharedMaterial = material;
                board.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                board.receiveShadows = false;
                board.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                board.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                boards[name] = board;
            }

            var lampGo = new GameObject("Light");
            lampGo.transform.SetParent(root.transform, false);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = Green;
            lamp.intensity = 0f;
            lamp.range = 1f;
            lamp.shadows = LightShadows.None;

            // Motes of light drawn into the ball (from a 22 cm sphere to its middle).
            var motes = Quiet(MakeSystem(root, "Motes", spark, 120));
            var main = motes.main;
            main.startLifetime = 0.4f;
            main.startSpeed = -0.55f;
            main.startSize = new MinMaxCurve(0.006f, 0.014f);
            main.startColor = new MinMaxGradient(Mint, Gold);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.22f;
            shape.radiusThickness = 0f;
            var fade = motes.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(0f, 1f, 0.3f));

            // Sparkles circling the ball.
            var orbit = Quiet(MakeSystem(root, "Orbit", starMaterial != null ? starMaterial : spark, 160));
            main = orbit.main;
            main.startLifetime = new MinMaxCurve(0.5f, 0.8f);
            main.startSpeed = 0f;
            main.startSize = new MinMaxCurve(0.01f, 0.02f);
            main.startRotation = new MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new MinMaxGradient(Mint, Color.white);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            shape = orbit.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;
            shape.radiusThickness = 0f;
            var velocity = orbit.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = velocity.y = velocity.z = new MinMaxCurve(0f);
            velocity.orbitalX = new MinMaxCurve(2.5f);
            velocity.orbitalY = new MinMaxCurve(7f);
            velocity.orbitalZ = new MinMaxCurve(0f);
            velocity.radial = new MinMaxCurve(-0.05f);
            fade = orbit.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(1f, 1f, 0f));

            // Crackling: short white streaks snapping out of the ball.
            var crackle = Quiet(MakeSystem(root, "Crackle", spark, 140));
            main = crackle.main;
            main.startLifetime = new MinMaxCurve(0.06f, 0.14f);
            main.startSpeed = new MinMaxCurve(0.8f, 1.8f);
            main.startSize = new MinMaxCurve(0.006f, 0.012f);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            shape = crackle.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.02f;
            Stretch(crackle, 4f);

            // The pop when it's full: a burst of sparks flying out.
            var pop = Quiet(MakeSystem(root, "Pop", spark, 200));
            main = pop.main;
            main.startLifetime = new MinMaxCurve(0.25f, 0.5f);
            main.startSpeed = new MinMaxCurve(1.2f, 2.8f);
            main.startSize = new MinMaxCurve(0.012f, 0.025f);
            main.startColor = new MinMaxGradient(Color.white, Mint);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            shape = pop.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.03f;
            fade = pop.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(1f, 1f, 0f));
            Stretch(pop, 3f);

            // Sparks along the fired beam (its box is stretched along the beam every frame).
            var beamSparks = Quiet(MakeSystem(root, "Beam Sparks", spark, 400));
            main = beamSparks.main;
            main.startLifetime = new MinMaxCurve(0.2f, 0.35f);
            main.startSpeed = new MinMaxCurve(0.15f, 0.6f);
            main.startSize = new MinMaxCurve(0.008f, 0.018f);
            main.startColor = new MinMaxGradient(Mint, Gold);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            shape = beamSparks.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.randomDirectionAmount = 1f;
            fade = beamSparks.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(1f, 1f, 0f));

            var outer = BeamLine(root, "Beam", beamLine);
            var inner = BeamLine(root, "Beam Core", beamLine);
            // The fired beam's extras: the aura (thin at the hands), two spirals, racing blobs, impact sparks and light,
            // and three rings that shoot out of the hands along the beam.
            var aura = BeamLine(root, "Beam Aura", beamLine);
            aura.widthCurve = new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.12f, 1f), new Keyframe(1f, 0.9f));
            var spiralA = BeamLine(root, "Beam Spiral A", beamLine);
            var spiralB = BeamLine(root, "Beam Spiral B", beamLine);
            foreach (var spiral in new[] { spiralA, spiralB })
            {
                spiral.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
                spiral.numCapVertices = 2;
                spiral.numCornerVertices = 0;
            }

            var pulses = Quiet(MakeSystem(root, "Beam Pulses", soft, 80));
            main = pulses.main;
            main.startLifetime = 0.5f;
            main.startSpeed = 20f;
            main.startSize = new MinMaxCurve(0.6f, 1f);
            main.startColor = new MinMaxGradient(Color.white, Mint);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            shape = pulses.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 0f;
            shape.radius = 0.01f;
            Stretch(pulses, 2.5f);

            var impactSparks = Quiet(MakeSystem(root, "Impact Sparks", spark, 160));
            main = impactSparks.main;
            main.startLifetime = new MinMaxCurve(0.2f, 0.4f);
            main.startSpeed = new MinMaxCurve(1.5f, 4f);
            main.startSize = new MinMaxCurve(0.012f, 0.028f);
            main.startColor = new MinMaxGradient(Color.white, Gold);
            main.gravityModifier = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            shape = impactSparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 50f;
            shape.radius = 0.05f;
            fade = impactSparks.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(1f, 1f, 0f));
            Stretch(impactSparks, 3f);

            var impactLampGo = new GameObject("Impact Light");
            impactLampGo.transform.SetParent(root.transform, false);
            var impactLamp = impactLampGo.AddComponent<Light>();
            impactLamp.type = LightType.Point;
            impactLamp.color = Green;
            impactLamp.intensity = 0f;
            impactLamp.range = 2.5f;
            impactLamp.shadows = LightShadows.None;

            // The impact: billboards, a splash lying on the surface, embers and lightning arcs.
            Renderer MakeBoard(string name, Material material)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>();
                var board = go.AddComponent<MeshRenderer>();
                board.sharedMaterial = material;
                board.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                board.receiveShadows = false;
                board.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                board.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                return board;
            }
            var impactHalo = MakeBoard("Impact Halo", soft);
            var impactRays = MakeBoard("Impact Rays", rays);
            var impactRays2 = MakeBoard("Impact Rays 2", rays);
            var impactRingA = MakeBoard("Impact Ring 0", ring);
            var impactRingB = MakeBoard("Impact Ring 1", ring);
            var surfaceRing = MakeBoard("Surface Ring", shockwave);
            var impactCore = MakeBoard("Impact Core", dot);

            var embers = Quiet(MakeSystem(root, "Impact Embers", spark, 120));
            main = embers.main;
            main.startLifetime = new MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new MinMaxCurve(0.2f, 0.6f);
            main.startSize = new MinMaxCurve(0.015f, 0.03f);
            main.startColor = new MinMaxGradient(Gold, Mint);
            main.gravityModifier = -0.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            shape = embers.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;
            fade = embers.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(1f, 1f, 0f));

            var arcs = Quiet(MakeSystem(root, "Impact Arcs", spark, 160));
            main = arcs.main;
            main.startLifetime = new MinMaxCurve(0.08f, 0.16f);
            main.startSpeed = new MinMaxCurve(4f, 7f);
            main.startSize = new MinMaxCurve(0.008f, 0.016f);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            shape = arcs.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            Stretch(arcs, 6f);

            var muzzleRings = new List<Renderer>();
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("Muzzle Ring " + i);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>();
                var board = go.AddComponent<MeshRenderer>();
                board.sharedMaterial = ring;
                board.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                board.receiveShadows = false;
                board.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                board.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                muzzleRings.Add(board);
            }

            // Seed Power: up to 6 gold rings, each with a bright dot, circling the ball (the cap can't show more).
            var seedRings = new List<Renderer>();
            var seedDots = new List<Renderer>();
            for (int i = 0; i < 6; i++)
            {
                seedRings.Add(MakeBoard("Seed Ring " + i, ring));
                seedDots.Add(MakeBoard("Seed Dot " + i, dot));
            }

            var so = new SerializedObject(glow);
            foreach (var pair in boards) so.FindProperty(pair.Key.ToLowerInvariant()).objectReferenceValue = pair.Value;
            var seedRingList = so.FindProperty("seedRings");
            seedRingList.arraySize = seedRings.Count;
            for (int i = 0; i < seedRings.Count; i++) seedRingList.GetArrayElementAtIndex(i).objectReferenceValue = seedRings[i];
            var seedDotList = so.FindProperty("seedDots");
            seedDotList.arraySize = seedDots.Count;
            for (int i = 0; i < seedDots.Count; i++) seedDotList.GetArrayElementAtIndex(i).objectReferenceValue = seedDots[i];
            so.FindProperty("motes").objectReferenceValue = motes;
            so.FindProperty("orbit").objectReferenceValue = orbit;
            so.FindProperty("crackle").objectReferenceValue = crackle;
            so.FindProperty("pop").objectReferenceValue = pop;
            so.FindProperty("beamSparks").objectReferenceValue = beamSparks;
            so.FindProperty("lamp").objectReferenceValue = lamp;
            so.FindProperty("outerLine").objectReferenceValue = outer;
            so.FindProperty("coreLine").objectReferenceValue = inner;
            so.FindProperty("auraLine").objectReferenceValue = aura;
            so.FindProperty("spiralA").objectReferenceValue = spiralA;
            so.FindProperty("spiralB").objectReferenceValue = spiralB;
            so.FindProperty("pulses").objectReferenceValue = pulses;
            so.FindProperty("impactSparks").objectReferenceValue = impactSparks;
            so.FindProperty("impactLamp").objectReferenceValue = impactLamp;
            so.FindProperty("impactHalo").objectReferenceValue = impactHalo;
            so.FindProperty("impactCore").objectReferenceValue = impactCore;
            so.FindProperty("impactRays").objectReferenceValue = impactRays;
            so.FindProperty("impactRays2").objectReferenceValue = impactRays2;
            so.FindProperty("surfaceRing").objectReferenceValue = surfaceRing;
            so.FindProperty("impactEmbers").objectReferenceValue = embers;
            so.FindProperty("impactArcs").objectReferenceValue = arcs;
            var impactRingList = so.FindProperty("impactRings");
            impactRingList.arraySize = 2;
            impactRingList.GetArrayElementAtIndex(0).objectReferenceValue = impactRingA;
            impactRingList.GetArrayElementAtIndex(1).objectReferenceValue = impactRingB;
            var rings = so.FindProperty("muzzleRings");
            rings.arraySize = muzzleRings.Count;
            for (int i = 0; i < muzzleRings.Count; i++) rings.GetArrayElementAtIndex(i).objectReferenceValue = muzzleRings[i];
            // Its sounds (user 2026-12-04: "make the beam sound flashier too"): Audio/SFX/fairy_beam_*.wav. Made by code
            // for now; ElevenLabs takes saved over the same names drop straight in (Exports/Audio/FAIRY_BEAM_PROMPTS.md).
            so.FindProperty("chargeLoop").objectReferenceValue = Clip("fairy_beam_charge_loop");
            so.FindProperty("fullLoop").objectReferenceValue = Clip("fairy_beam_full_loop");
            so.FindProperty("beamLoop").objectReferenceValue = Clip("fairy_beam_loop");
            so.FindProperty("popSound").objectReferenceValue = Clip("fairy_beam_pop");
            so.FindProperty("fireSound").objectReferenceValue = Clip("fairy_beam_fire");
            so.FindProperty("endSound").objectReferenceValue = Clip("fairy_beam_end");
            var zaps = new List<AudioClip>();
            for (int i = 1; i <= 3; i++)
            {
                var zap = Clip("fairy_beam_zap_" + i);
                if (zap != null) zaps.Add(zap);
            }
            var zapList = so.FindProperty("zapSounds");
            zapList.arraySize = zaps.Count;
            for (int i = 0; i < zaps.Count; i++) zapList.GetArrayElementAtIndex(i).objectReferenceValue = zaps[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BeamGlowPath);
            Object.DestroyImmediate(root);
            return prefab != null ? prefab.GetComponent<FairyBeamGlow>() : null;
        }

        // The flash on the palms when a seed piece is picked up (Seed Power; user 2026-12-04: "make the seed pickup flash
        // flashier too"), from the beam's materials (Build Beam Glow saves them first).
        private static SeedFlash BuildSeedFlash()
        {
            Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{name}.mat");
            var dot = Mat("Fairy Beam Dot");
            var soft = Mat("Fairy Beam Soft");
            var starBig = Mat("Fairy Beam Star Big");
            var rays = Mat("Fairy Beam Rays");
            var ring = Mat("Fairy Beam Ring");
            var shockwave = Mat("Fairy Beam Shock");
            var spark = Mat("Fairy Beam Spark");

            var root = new GameObject("Fairy_Seed_Flash");
            var flash = root.AddComponent<SeedFlash>();
            Renderer MakeBoard(string name, Material material)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>();
                var board = go.AddComponent<MeshRenderer>();
                board.sharedMaterial = material;
                board.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                board.receiveShadows = false;
                board.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                board.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                return board;
            }
            // The glow, the rays, the shockwave and the ring after it, the star, the flash.
            var halo = MakeBoard("Halo", soft);
            var rayBoard = MakeBoard("Rays", rays);
            var shock = MakeBoard("Shock", shockwave);
            var ringBoard = MakeBoard("Ring", ring);
            var star = MakeBoard("Star", starBig);
            var flashBoard = MakeBoard("Flash", dot);
            var seedRings = new List<Renderer>();
            var seedDots = new List<Renderer>();
            for (int i = 0; i < 6; i++)
            {
                seedRings.Add(MakeBoard("Seed Ring " + i, ring));
                seedDots.Add(MakeBoard("Seed Dot " + i, dot));
            }

            // A burst of gold and green sparkles flying out, falling a little.
            var sparkles = Quiet(MakeSystem(root, "Sparkles", spark, 150));
            var main = sparkles.main;
            main.startLifetime = new MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new MinMaxCurve(0.8f, 2.2f);
            main.startSize = new MinMaxCurve(0.012f, 0.028f);
            main.startColor = new MinMaxGradient(Gold, Green);
            main.gravityModifier = 0.3f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = sparkles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.03f;
            var fade = sparkles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(1f, 1f, 0f));
            Stretch(sparkles, 2.5f);

            // Gold motes floating up off the hand.
            var motes = Quiet(MakeSystem(root, "Motes", spark, 50));
            main = motes.main;
            main.startLifetime = new MinMaxCurve(0.9f, 1.5f);
            main.startSpeed = new MinMaxCurve(0.1f, 0.35f);
            main.startSize = new MinMaxCurve(0.012f, 0.022f);
            main.startColor = new MinMaxGradient(Gold, Mint);
            main.gravityModifier = -0.3f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.06f;
            fade = motes.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(1f, 1f, 0f));

            var lampGo = new GameObject("Light");
            lampGo.transform.SetParent(root.transform, false);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = Color.Lerp(Gold, Green, 0.4f);
            lamp.intensity = 0f;
            lamp.range = 2.5f;
            lamp.shadows = LightShadows.None;

            var so = new SerializedObject(flash);
            so.FindProperty("flash").objectReferenceValue = flashBoard;
            so.FindProperty("halo").objectReferenceValue = halo;
            so.FindProperty("star").objectReferenceValue = star;
            so.FindProperty("rays").objectReferenceValue = rayBoard;
            so.FindProperty("shock").objectReferenceValue = shock;
            so.FindProperty("ring").objectReferenceValue = ringBoard;
            var ringList = so.FindProperty("seedRings");
            ringList.arraySize = seedRings.Count;
            for (int i = 0; i < seedRings.Count; i++) ringList.GetArrayElementAtIndex(i).objectReferenceValue = seedRings[i];
            var dotList = so.FindProperty("seedDots");
            dotList.arraySize = seedDots.Count;
            for (int i = 0; i < seedDots.Count; i++) dotList.GetArrayElementAtIndex(i).objectReferenceValue = seedDots[i];
            so.FindProperty("sparkles").objectReferenceValue = sparkles;
            so.FindProperty("motes").objectReferenceValue = motes;
            so.FindProperty("lamp").objectReferenceValue = lamp;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, SeedFlashPath);
            Object.DestroyImmediate(root);
            return prefab != null ? prefab.GetComponent<SeedFlash>() : null;
        }

        // The Seed Power lost at the HEE HEE (user 2026-12-04: "make the seed loss at heehee flashier too"): it rides on the
        // camera over the game over's black. It uses the beam's materials; SeedLoss draws its own copies of them after the
        // headset fade when the game runs (URP puts a saved material's queue back to 3000).
        private static SeedLoss BuildSeedLoss()
        {
            Material Beam(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{name}.mat");
            var dot = Beam("Fairy Beam Dot");
            var soft = Beam("Fairy Beam Soft");
            var starBig = Beam("Fairy Beam Star Big");
            var ring = Beam("Fairy Beam Ring");
            var shockwave = Beam("Fairy Beam Shock");
            var spark = Beam("Fairy Beam Spark");

            var root = new GameObject("Fairy_Seed_Loss");
            var loss = root.AddComponent<SeedLoss>();
            Renderer MakeBoard(string name, Material material)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>();
                var board = go.AddComponent<MeshRenderer>();
                board.sharedMaterial = material;
                board.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                board.receiveShadows = false;
                board.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                board.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                return board;
            }
            var glow = MakeBoard("Glow", soft);
            var shock = MakeBoard("Shock", shockwave);
            var ringBoard = MakeBoard("Ring", ring);
            var star = MakeBoard("Star", starBig);
            var flash = MakeBoard("Flash", dot);
            var seedRings = new List<Renderer>();
            var seedDots = new List<Renderer>();
            for (int i = 0; i < 6; i++)
            {
                seedRings.Add(MakeBoard("Seed Ring " + i, ring));
                seedDots.Add(MakeBoard("Seed Dot " + i, dot));
            }

            // Gold shards (streaks) bursting out of the rings and falling; it rides on the camera, so local space.
            var shards = Quiet(MakeSystem(root, "Shards", spark, 220));
            var main = shards.main;
            main.startLifetime = new MinMaxCurve(0.8f, 1.5f);
            main.startSpeed = 0f;
            main.startSize = new MinMaxCurve(0.008f, 0.022f);
            main.startColor = new MinMaxGradient(Gold, Color.white);
            main.gravityModifier = 0.35f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.useUnscaledTime = true;
            var fade = shards.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(1f, 1f, 0f));
            Stretch(shards, 2f);

            // Gold dust drifting down after.
            var dust = Quiet(MakeSystem(root, "Dust", spark, 80));
            main = dust.main;
            main.startLifetime = new MinMaxCurve(1.2f, 2f);
            main.startSpeed = new MinMaxCurve(0.02f, 0.1f);
            main.startSize = new MinMaxCurve(0.006f, 0.014f);
            main.startColor = new MinMaxGradient(Gold, Mint);
            main.gravityModifier = 0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.useUnscaledTime = true;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            fade = dust.colorOverLifetime;
            fade.enabled = true;
            fade.color = new MinMaxGradient(Alpha(0f, 1f, 0f));

            var so = new SerializedObject(loss);
            so.FindProperty("glow").objectReferenceValue = glow;
            so.FindProperty("flash").objectReferenceValue = flash;
            so.FindProperty("star").objectReferenceValue = star;
            so.FindProperty("shock").objectReferenceValue = shock;
            so.FindProperty("ring").objectReferenceValue = ringBoard;
            var ringList = so.FindProperty("seedRings");
            ringList.arraySize = seedRings.Count;
            for (int i = 0; i < seedRings.Count; i++) ringList.GetArrayElementAtIndex(i).objectReferenceValue = seedRings[i];
            var dotList = so.FindProperty("seedDots");
            dotList.arraySize = seedDots.Count;
            for (int i = 0; i < seedDots.Count; i++) dotList.GetArrayElementAtIndex(i).objectReferenceValue = seedDots[i];
            so.FindProperty("overlay").objectReferenceValue = Shader.Find("429/Particles Overlay Additive");
            so.FindProperty("shards").objectReferenceValue = shards;
            so.FindProperty("dust").objectReferenceValue = dust;
            so.FindProperty("crackSound").objectReferenceValue = Clip("glass_hit_1");
            so.FindProperty("shatterSound").objectReferenceValue = Clip("glass_break_2");
            so.FindProperty("drainSound").objectReferenceValue = Clip("fairy_beam_end");
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, SeedLossPath);
            Object.DestroyImmediate(root);
            return prefab != null ? prefab.GetComponent<SeedLoss>() : null;
        }

        private static Texture2D Lana(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(LanaTextures + name + ".png");

        // A sound in Audio/SFX by name (.wav, or the same name as .mp3/.ogg if the ElevenLabs take was saved that way).
        private static AudioClip Clip(string name)
        {
            foreach (var extension in new[] { ".wav", ".mp3", ".ogg" })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + name + extension);
                if (clip != null) return clip;
            }
            Debug.LogWarning("Build Fairy Hands: no sound " + Sfx + name + ".wav");
            return null;
        }

        // No emission of its own: the glow sets its rate every frame.
        private static ParticleSystem Quiet(ParticleSystem system)
        {
            var emission = system.emission;
            emission.rateOverTime = 0f;
            return system;
        }

        private static void Stretch(ParticleSystem system, float length)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = length;
            renderer.velocityScale = 0.05f;
        }

        private static LineRenderer BeamLine(GameObject root, string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 6;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.08f, 1f), new Keyframe(1f, 0.85f));
            line.sharedMaterial = material;
            line.enabled = false;
            return line;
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
