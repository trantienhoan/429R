using System.Collections.Generic;
using System.Linq;
using Game.Bonus;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bonus > Build Whack Hit Effects (user 2026-12-01: "add particle being hit on those pumpkins that
    /// got hit, even skulls, the gold pumpkin's hit particle should even be shinier"). Re-runnable: it rebuilds the three
    /// bursts (the prefabs keep their GUIDs; hand edits on them are lost, so change the numbers here) and fills
    /// Whack_Round's Breaking fields:
    /// - Whack_Hit_Pumpkin: a cream spiky flash, a ring, orange pulp ("Pulp": the round tints it green for a time head,
    ///   every colour for a rainbow one), pale seeds and two puffs.
    /// - Whack_Hit_Skull: a pale lilac flash, a purple ring, bone chips and grey dust.
    /// - Whack_Hit_Gold: much shinier. A glow and a lens-star glint that light up (bloom), a golden ring, a spray of
    ///   twinkling four-point sparkles, sparkles hanging on in the air after, gold flakes and the cartoon flash.
    /// - Whack_Round: Pumpkin Pieces = pumpkin_0_drop, Skull Pieces = Skull_drop (only their meshes are used), and the
    ///   three bursts.
    /// All made for a head 0.1 m tall, 0.13 m wide (the round sizes them to the head's height: Hit Effect Head Height),
    /// gone within a second; the gold one's last sparkles within 1.3 s. A gold frenzy's own heads get it 0.75 as big.
    /// </summary>
    public static class WhackHitFxMenu
    {
        public const string Folder = "Assets/Prefabs/Bonus/Whack";
        public const string PumpkinPath = Folder + "/Whack_Hit_Pumpkin.prefab";
        public const string SkullPath = Folder + "/Whack_Hit_Skull.prefab";
        public const string GoldPath = Folder + "/Whack_Hit_Gold.prefab";
        public const string PumpkinPiecesPath = "Assets/Prefabs/Items/Broken_Stuffs/pumpkin_0_drop.prefab";
        public const string SkullPiecesPath = "Assets/Prefabs/Items/Broken_Stuffs/Skull_drop.prefab";
        private const string RoundPath = Folder + "/Whack_Round.prefab";
        private const string AlphaMaterialPath = "Assets/Lana Studio/Hyper Casual FX/Materials/Circles_AB.mat";
        private const string Textures = "Assets/Lana Studio/Hyper Casual FX/Textures/";
        // No particle drawn bigger than this share of the view (a hit right under the eyes).
        private const float MaxScreen = 0.25f;

        private static Material alpha;

        [MenuItem("Tools/429 Game/Bonus/Build Whack Hit Effects")]
        public static void Run()
        {
            var log = new List<string>();
            if (!BuildEffects(log)) { Debug.LogError("Whack hit effects: " + string.Join(" | ", log)); return; }
            log.Add(FillRound());
            AssetDatabase.SaveAssets();
            Debug.Log("Whack hit effects: " + string.Join(" | ", log));
        }

        /// <summary>Builds (or rebuilds) the three bursts. False if a part is missing (said in Log).</summary>
        public static bool BuildEffects(List<string> log)
        {
            alpha = AssetDatabase.LoadAssetAtPath<Material>(AlphaMaterialPath);
            if (alpha == null) { log.Add("no " + AlphaMaterialPath); return false; }
            if (!AssetDatabase.IsValidFolder(Folder)) { log.Add("no " + Folder + ": run Set Up Whack-a-Pumpkin first"); return false; }
            Save(MakePumpkin(), PumpkinPath);
            Save(MakeSkull(), SkullPath);
            Save(MakeGold(), GoldPath);
            log.Add("built Whack_Hit_Pumpkin, Whack_Hit_Skull, Whack_Hit_Gold in " + Folder);
            return true;
        }

        // ---------- the bursts (sizes in metres for a 0.12 m head) ----------

        private static GameObject MakePumpkin()
        {
            var root = new GameObject("Whack_Hit_Pumpkin");

            // The cartoon "bonk": a spiky cream flash, gone in a blink.
            var flash = Child(root, "Flash");
            Main(flash, life: (0.08f, 0.1f), size: (0.2f, 0.24f), speed: (0f, 0f), color: (C(1f, 0.95f, 0.8f), C(1f, 0.9f, 0.7f)));
            Burst(flash, 1);
            Shape(flash, null);
            SizeOver(flash, Curve((0f, 0.5f), (1f, 1.15f)));
            FadeOver(flash, Alpha((0f, 1f), (1f, 0f)));
            Look(flash, Sprites("Blast_spiky"));

            // A thin ring racing out.
            var ring = Child(root, "Ring");
            Main(ring, life: (0.16f, 0.16f), size: (0.3f, 0.3f), speed: (0f, 0f), color: (C(1f, 0.85f, 0.6f), C(1f, 0.85f, 0.6f)), rotate: false);
            Burst(ring, 1);
            Shape(ring, null);
            SizeOver(ring, Curve((0f, 0.25f), (1f, 1f)));
            FadeOver(ring, Alpha((0f, 0.85f), (1f, 0f)));
            Look(ring, Sprites("Circle06"));

            // Orange pulp splattering out and dropping (tinted by the round for green and rainbow heads).
            var pulp = Child(root, "Pulp");
            Main(pulp, life: (0.35f, 0.5f), size: (0.016f, 0.03f), speed: (1.0f, 1.9f), color: (C(1f, 0.5f, 0.06f), C(1f, 0.7f, 0.16f)), gravity: 2f);
            Burst(pulp, 12);
            Shape(pulp, Spray(60f, 0.03f));
            SizeOver(pulp, Curve((0f, 1f), (0.7f, 0.9f), (1f, 0.3f)));
            FadeOver(pulp, Alpha((0f, 1f), (0.75f, 1f), (1f, 0f)));
            Look(pulp, Sprites("Circle04"));

            // A few pale seeds.
            var seeds = Child(root, "Seeds");
            Main(seeds, life: (0.4f, 0.5f), size: (0.012f, 0.018f), speed: (0.9f, 1.5f), color: (C(1f, 0.96f, 0.82f), C(0.98f, 0.9f, 0.7f)), gravity: 2f);
            Burst(seeds, 5);
            Shape(seeds, Spray(50f, 0.025f));
            FadeOver(seeds, Alpha((0f, 1f), (0.75f, 1f), (1f, 0f)));
            Look(seeds, Sprites("drop"));

            // Two little puffs.
            var puff = Child(root, "Puff");
            Main(puff, life: (0.3f, 0.4f), size: (0.07f, 0.1f), speed: (0.3f, 0.6f), color: (C(0.95f, 0.9f, 0.82f), C(1f, 1f, 1f)));
            Burst(puff, 2);
            Shape(puff, s => { s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.03f; });
            Slow(puff, 0.15f, 0.3f);
            SizeOver(puff, Curve((0f, 0.6f), (0.4f, 1.2f), (1f, 0.8f)));
            FadeOver(puff, Alpha((0f, 0f), (0.05f, 1f), (0.7f, 1f), (1f, 0f)));
            Look(puff, Sprites("Dust01"));
            return root;
        }

        private static GameObject MakeSkull()
        {
            var root = new GameObject("Whack_Hit_Skull");

            var flash = Child(root, "Flash");
            Main(flash, life: (0.09f, 0.11f), size: (0.2f, 0.24f), speed: (0f, 0f), color: (C(0.93f, 0.86f, 1f), C(0.98f, 0.95f, 1f)));
            Burst(flash, 1);
            Shape(flash, null);
            SizeOver(flash, Curve((0f, 0.5f), (1f, 1.15f)));
            FadeOver(flash, Alpha((0f, 1f), (1f, 0f)));
            Look(flash, Sprites("Blast_spiky"));

            // A spooky purple ring.
            var ring = Child(root, "Ring");
            Main(ring, life: (0.22f, 0.22f), size: (0.34f, 0.34f), speed: (0f, 0f), color: (C(0.62f, 0.36f, 0.95f), C(0.62f, 0.36f, 0.95f)), rotate: false);
            Burst(ring, 1);
            Shape(ring, null);
            SizeOver(ring, Curve((0f, 0.2f), (1f, 1f)));
            FadeOver(ring, Alpha((0f, 0.9f), (1f, 0f)));
            Look(ring, Sprites("Circle06"));

            // Bone chips.
            var chips = Child(root, "Chips");
            Main(chips, life: (0.35f, 0.5f), size: (0.014f, 0.026f), speed: (1.0f, 1.8f), color: (C(0.97f, 0.94f, 0.86f), C(0.8f, 0.78f, 0.74f)), gravity: 2f);
            Burst(chips, 10);
            Shape(chips, Spray(60f, 0.03f));
            Spin(chips, 400f);
            FadeOver(chips, Alpha((0f, 1f), (0.75f, 1f), (1f, 0f)));
            Look(chips, Sprites("Square01"));

            // Grey-lilac bone dust.
            var dust = Child(root, "Dust");
            Main(dust, life: (0.45f, 0.6f), size: (0.08f, 0.12f), speed: (0.25f, 0.55f), color: (C(0.62f, 0.58f, 0.7f), C(0.82f, 0.8f, 0.86f)));
            Burst(dust, 4);
            Shape(dust, s => { s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.04f; });
            Slow(dust, 0.12f, 0.25f);
            SizeOver(dust, Curve((0f, 0.6f), (0.4f, 1.2f), (1f, 0.9f)));
            FadeOver(dust, Alpha((0f, 0f), (0.05f, 0.9f), (0.6f, 0.9f), (1f, 0f)));
            Look(dust, Sprites("Dust01"));
            return root;
        }

        private static GameObject MakeGold()
        {
            // Additive (it adds light: brighter than white over the gold, so the bloom catches it).
            var glowMat = Additive("Whack Gold Glow", "Circle03", 1.6f);
            var glintMat = Additive("Whack Gold Glint", "Flare03", 2f);
            var sparkMat = Additive("Whack Gold Sparkle", "Flare01", 1.8f);
            var ringMat = Additive("Whack Gold Ring", "Circle06", 1.4f);

            var root = new GameObject("Whack_Hit_Gold");

            // A golden glow lighting up the spot.
            var glow = Child(root, "Glow");
            Main(glow, life: (0.22f, 0.22f), size: (0.42f, 0.42f), speed: (0f, 0f), color: (C(1f, 0.82f, 0.4f), C(1f, 0.82f, 0.4f)), rotate: false);
            Burst(glow, 1);
            Shape(glow, null);
            SizeOver(glow, Curve((0f, 0.55f), (0.3f, 1f), (1f, 1.15f)));
            FadeOver(glow, Alpha((0f, 1f), (0.3f, 0.9f), (1f, 0f)));
            Look(glow, glowMat);

            // A lens-star glint, turning a little as it fades.
            var glint = Child(root, "Glint");
            Main(glint, life: (0.34f, 0.34f), size: (0.42f, 0.5f), speed: (0f, 0f), color: (C(1f, 0.95f, 0.75f), C(1f, 0.98f, 0.88f)), rotate: false);
            Burst(glint, 1);
            Shape(glint, null);
            SizeOver(glint, Curve((0f, 0.3f), (0.2f, 1f), (1f, 0f)));
            FadeOver(glint, Alpha((0f, 1f), (0.6f, 1f), (1f, 0f)));
            Spin(glint, 120f, 120f);
            Look(glint, glintMat);

            // The cartoon flash, golden.
            var flash = Child(root, "Flash");
            Main(flash, life: (0.09f, 0.11f), size: (0.24f, 0.28f), speed: (0f, 0f), color: (C(1f, 0.86f, 0.42f), C(1f, 0.93f, 0.66f)));
            Burst(flash, 1);
            Shape(flash, null);
            SizeOver(flash, Curve((0f, 0.5f), (1f, 1.15f)));
            FadeOver(flash, Alpha((0f, 1f), (1f, 0f)));
            Look(flash, Sprites("Blast_spiky"));

            // A golden ring racing out.
            var ring = Child(root, "Ring");
            Main(ring, life: (0.26f, 0.26f), size: (0.5f, 0.5f), speed: (0f, 0f), color: (C(1f, 0.78f, 0.25f), C(1f, 0.78f, 0.25f)), rotate: false);
            Burst(ring, 1);
            Shape(ring, null);
            SizeOver(ring, Curve((0f, 0.15f), (1f, 1f)));
            FadeOver(ring, Alpha((0f, 1f), (1f, 0f)));
            Look(ring, ringMat);

            // A spray of twinkling four-point sparkles, drifting down.
            var sparkles = Child(root, "Sparkles");
            Main(sparkles, life: (0.55f, 0.95f), size: (0.025f, 0.055f), speed: (1.0f, 2.4f), color: (C(1f, 0.8f, 0.28f), C(1f, 0.97f, 0.75f)), gravity: 0.5f);
            Burst(sparkles, 22);
            Shape(sparkles, Spray(75f, 0.04f));
            Slow(sparkles, 0.35f, 0.12f);
            SizeOver(sparkles, Twinkle());
            Spin(sparkles, -90f, 90f);
            FadeOver(sparkles, Alpha((0f, 1f), (0.8f, 1f), (1f, 0f)));
            Look(sparkles, sparkMat);

            // Sparkles hanging on in the air round the spot a moment longer, floating up.
            var linger = Child(root, "Linger");
            Main(linger, life: (0.6f, 1.0f), size: (0.02f, 0.042f), speed: (0.05f, 0.2f), color: (C(1f, 0.88f, 0.45f), C(1f, 1f, 0.85f)), gravity: -0.04f);
            var emission = linger.emission;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.05f, (short)3), new ParticleSystem.Burst(0.15f, (short)3), new ParticleSystem.Burst(0.28f, (short)3),
            });
            Shape(linger, s => { s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.12f; });
            SizeOver(linger, Twinkle());
            FadeOver(linger, Alpha((0f, 1f), (0.8f, 1f), (1f, 0f)));
            Look(linger, sparkMat);

            // Gold flakes flying off and dropping.
            var flakes = Child(root, "Flakes");
            Main(flakes, life: (0.4f, 0.55f), size: (0.014f, 0.024f), speed: (1.1f, 2.0f), color: (C(1f, 0.72f, 0.12f), C(1f, 0.88f, 0.38f)), gravity: 2f);
            Burst(flakes, 8);
            Shape(flakes, Spray(60f, 0.03f));
            Spin(flakes, 400f);
            FadeOver(flakes, Alpha((0f, 1f), (0.75f, 1f), (1f, 0f)));
            Look(flakes, Sprites("Square01"));

            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                main.duration = 1.3f;
            }
            return root;
        }

        // ---------- Whack_Round ----------

        private static string FillRound()
        {
            var root = PrefabUtility.LoadPrefabContents(RoundPath);
            try
            {
                var round = root.GetComponent<WhackRound>();
                if (round == null) return "no WhackRound on " + RoundPath;
                var so = new SerializedObject(round);
                var missing = new List<string>();
                void Ref(string field, string path)
                {
                    var p = so.FindProperty(field);
                    var value = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (p == null || value == null) { missing.Add(field); return; }
                    p.objectReferenceValue = value;
                }
                Ref("pumpkinPieces", PumpkinPiecesPath);
                Ref("skullPieces", SkullPiecesPath);
                Ref("hitEffect", PumpkinPath);
                Ref("goldHitEffect", GoldPath);
                Ref("skullHitEffect", SkullPath);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, RoundPath);
                return "Whack_Round: pieces + bursts set" + (missing.Count > 0 ? "; MISSING " + string.Join(", ", missing) : "");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------- building blocks (as in Build Enemy Hit FX) ----------

        private static void Save(GameObject root, string path)
        {
            try { PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { Object.DestroyImmediate(root); }
        }

        private static ParticleSystem Child(GameObject root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            return go.AddComponent<ParticleSystem>();
        }

        private static void Main(ParticleSystem ps, (float, float) life, (float, float) size, (float, float) speed,
            (Color, Color) color, float gravity = 0f, bool rotate = true)
        {
            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            // Local: the whole burst grows and shrinks with its size (the pool never moves a copy while it plays).
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.Item1, life.Item2);
            main.startSize = new ParticleSystem.MinMaxCurve(size.Item1, size.Item2);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.Item1, speed.Item2);
            main.startColor = new ParticleSystem.MinMaxGradient(color.Item1, color.Item2);
            main.startRotation = rotate ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f) : new ParticleSystem.MinMaxCurve(0f);
            main.gravityModifier = gravity;
            main.maxParticles = 32;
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

        // Out and up from the hit (a cone this wide round straight up, from a small disc).
        private static System.Action<ParticleSystem.ShapeModule> Spray(float angle, float radius) => s =>
        {
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = angle;
            s.radius = radius;
            s.rotation = new Vector3(-90f, 0f, 0f);
        };

        // Slows down to this speed: Dampen is how much of the speed over it goes each frame.
        private static void Slow(ParticleSystem ps, float limit, float dampen)
        {
            var slow = ps.limitVelocityOverLifetime;
            slow.enabled = true;
            slow.limit = limit;
            slow.dampen = dampen;
        }

        // Turning as it flies (degrees per second, from .. to; one number: either way up to it).
        private static void Spin(ParticleSystem ps, float degrees, float to = float.NaN)
        {
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            float from = float.IsNaN(to) ? -degrees : degrees;
            float upTo = float.IsNaN(to) ? degrees : to;
            spin.z = new ParticleSystem.MinMaxCurve(from * Mathf.Deg2Rad, upTo * Mathf.Deg2Rad);
        }

        private static void SizeOver(ParticleSystem ps, AnimationCurve curve)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        // On, dim, on again, out: a twinkle.
        private static AnimationCurve Twinkle() =>
            Curve((0f, 0f), (0.1f, 1f), (0.3f, 0.4f), (0.5f, 1f), (0.72f, 0.35f), (0.86f, 0.8f), (1f, 0f));

        private static void FadeOver(ParticleSystem ps, GradientAlphaKey[] alphas)
        {
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alphas);
            fade.color = new ParticleSystem.MinMaxGradient(g);
        }

        // Circles_AB (alpha), one of the texture's sprites at random, facing the eyes.
        private static void Look(ParticleSystem ps, List<Sprite> sprites)
        {
            var r = Renderer(ps, alpha);
            var sheet = ps.textureSheetAnimation;
            if (sprites.Count == 0) { sheet.enabled = false; Debug.LogWarning("Whack hit effects: no sprites for " + ps.name); return; }
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            while (sheet.spriteCount > 0) sheet.RemoveSprite(0);
            foreach (var s in sprites) sheet.AddSprite(s);
            sheet.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
            // One sprite per particle, picked at random, kept for its life.
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f, sprites.Count > 1 ? 0.999f : 0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f);
            sheet.cycleCount = 1;
            r.sortingFudge = 0f;
        }

        // An additive material of its own (its texture on it, no sprite sheet).
        private static void Look(ParticleSystem ps, Material material)
        {
            Renderer(ps, material);
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = false;
        }

        private static ParticleSystemRenderer Renderer(ParticleSystem ps, Material material)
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
            return r;
        }

        // URP's unlit particle material, additive, in Assets/Data/Effects, Brightness times white (over 1: it blooms).
        private static Material Additive(string name, string texture, float brightness)
        {
            var m = DangerFlameSetupMenu.MakeMaterial(name, Textures + texture + ".png", true);
            m.SetColor("_BaseColor", new Color(brightness, brightness, brightness, 1f));
            EditorUtility.SetDirty(m);
            return m;
        }

        private static List<Sprite> Sprites(string texture) =>
            AssetDatabase.LoadAllAssetsAtPath(Textures + texture + ".png").OfType<Sprite>().OrderBy(s => s.name).ToList();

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
