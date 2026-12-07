using System.Collections.Generic;
using System.Linq;
using Game.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > Pumpkin Boss: Roar And Killer Moves (user, 2026-12-07: "the Pumpkin_Boss_Z should have
    /// more minions fight with him ... more killer moves"). Re-runnable: it sets the same values every time.
    /// 1. Builds three effects in Prefabs/Enemies/Boss_FX from the game's own cartoon smoke (the Lana sprites and their
    ///    Circles_AB material, like Build Pumpkin Boss Smoke FX; the dust as the shared 3D puffs), each under 3 s for the
    ///    Effect Pool:
    ///    - Boss_Roar_Blast: two rings racing out along the floor, dust rolling out, bits flying, and at its mouth ("Mouth",
    ///      placed by the brain) sound rings flying out with its breath.
    ///    - Boss_Rain_Mark: the glowing mark where a rain pumpkin will land: a ring closing in, a glow, quick pulses
    ///      (built for 1.2 s; the brain plays it faster or slower to fit Rain Warning).
    ///    - Boss_Clap_Wave: the dust the thunder clap's shockwave kicks up as it rolls (a 1.6 m wide burst and a ripple).
    /// 2. pumpkin_boss_Z's Pumpkin Boss Brain: the roar's kinds (Spider_Normal 50 / 20, Cockroach_Normal 40 / 40,
    ///    Bee_Normal 10 / 40, at most 8 / 8 / 6), the three effects, and the cyclone's hit x2 (the user's numbers).
    /// 3. pumpkin_boss_Z_Doom (gate 1's chaos boss) inherits them: any override of these fields on it is reverted.
    /// No haptics anywhere (user rule).
    /// </summary>
    public static class PumpkinBossRoarMenu
    {
        private const string Folder = "Assets/Prefabs/Enemies/Boss_FX";
        private const string BossPath = "Assets/Prefabs/Enemies/pumpkin_boss_Z.prefab";
        private const string DoomPath = "Assets/Prefabs/Enemies/pumpkin_boss_Z_Doom.prefab";
        private const string Bugs = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private const string MaterialPath = "Assets/Lana Studio/Hyper Casual FX/Materials/Circles_AB.mat";
        private const string Textures = "Assets/Lana Studio/Hyper Casual FX/Textures/";
        private const float MaxScreen = 0.5f;

        // The fields this menu sets on the brain (reverted on the Doom copy so it inherits them).
        private static readonly string[] Fields = { "roarKinds", "roarBlast", "rainMark", "clapWave", "cycloneDamageShare" };

        // The user's roar table (2026-12-07): kind, chance at 40% health or more, chance under it, most per roar.
        private static readonly (string name, float odds, float oddsLow, int most)[] Kinds =
        {
            ("Spider_Normal", 50f, 20f, 8),
            ("Cockroach_Normal", 40f, 40f, 8),
            ("Bee_Normal", 10f, 40f, 6),
        };

        private static Material material;

        [MenuItem("Tools/429 Game/Enemies/Pumpkin Boss: Roar And Killer Moves")]
        public static void Run() => Debug.Log(SetUp());

        /// <summary>Builds the effects and sets the boss up. What was done, as a sentence.</summary>
        public static string SetUp()
        {
            if (EditorApplication.isPlaying) return "[Pumpkin Boss Roar] Stop play mode first.";
            material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) return "[Pumpkin Boss Roar] No " + MaterialPath;
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs/Enemies", "Boss_FX");
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && (stage.assetPath == BossPath || stage.assetPath == DoomPath))
                return "[Pumpkin Boss Roar] Close the boss's Prefab Mode first, then run this again.";

            var roar = Save(MakeRoarBlast(), "Boss_Roar_Blast");
            var mark = Save(MakeRainMark(), "Boss_Rain_Mark");
            var wave = Save(MakeClapWave(), "Boss_Clap_Wave");
            string boss = SetUpBoss(roar, mark, wave);
            string doom = InheritOnDoom();
            return $"[Pumpkin Boss Roar] Effects built in {Folder} (Boss_Roar_Blast, Boss_Rain_Mark, Boss_Clap_Wave). {boss} {doom}";
        }

        // ---------- the boss ----------

        private static string SetUpBoss(GameObject roar, GameObject mark, GameObject wave)
        {
            var root = PrefabUtility.LoadPrefabContents(BossPath);
            try
            {
                var brain = root.GetComponent<PumpkinBossBrain>();
                if (brain == null) return "pumpkin_boss_Z has no Pumpkin Boss Brain!";
                var so = new SerializedObject(brain);
                var kinds = so.FindProperty("roarKinds");
                kinds.arraySize = Kinds.Length;
                var missing = new List<string>();
                for (int i = 0; i < Kinds.Length; i++)
                {
                    var k = kinds.GetArrayElementAtIndex(i);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Bugs + Kinds[i].name + ".prefab");
                    if (prefab == null) missing.Add(Kinds[i].name);
                    k.FindPropertyRelative("name").stringValue = Kinds[i].name;
                    k.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                    k.FindPropertyRelative("odds").floatValue = Kinds[i].odds;
                    k.FindPropertyRelative("oddsLow").floatValue = Kinds[i].oddsLow;
                    k.FindPropertyRelative("most").intValue = Kinds[i].most;
                }
                so.FindProperty("roarBlast").objectReferenceValue = roar;
                so.FindProperty("rainMark").objectReferenceValue = mark;
                so.FindProperty("clapWave").objectReferenceValue = wave;
                so.FindProperty("cycloneDamageShare").floatValue = 2f;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, BossPath);
                return "pumpkin_boss_Z: roar kinds 50/40/10 (under 40% health 20/40/40), at most 8/8/6, effects set, cyclone hit x2" +
                       (missing.Count > 0 ? " (MISSING bug prefabs: " + string.Join(", ", missing) + ")." : ".");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The Doom copy keeps none of its own values for these fields.
        private static string InheritOnDoom()
        {
            var doom = AssetDatabase.LoadAssetAtPath<GameObject>(DoomPath);
            if (doom == null) return "No pumpkin_boss_Z_Doom.";
            var brain = doom.GetComponent<PumpkinBossBrain>();
            if (brain == null) return "pumpkin_boss_Z_Doom has no brain.";
            var mods = PrefabUtility.GetPropertyModifications(doom) ?? new PropertyModification[0];
            var reverted = new List<string>();
            var so = new SerializedObject(brain);
            foreach (var field in Fields)
            {
                bool own = mods.Any(m => m.target != null && m.propertyPath != null &&
                                         (m.propertyPath == field || m.propertyPath.StartsWith(field + ".")) &&
                                         m.target is PumpkinBossBrain);
                if (!own) continue;
                var p = so.FindProperty(field);
                if (p == null) continue;
                PrefabUtility.RevertPropertyOverride(p, InteractionMode.AutomatedAction);
                reverted.Add(field);
            }
            if (reverted.Count > 0) AssetDatabase.SaveAssets();
            return reverted.Count > 0
                ? "pumpkin_boss_Z_Doom: reverted its own " + string.Join(", ", reverted) + " (it inherits them now)."
                : "pumpkin_boss_Z_Doom inherits them (no overrides).";
        }

        // ---------- the effects ----------

        // At the boss's base, built for its upper body (size 1.7; the brain scales it with the boss). Its "Mouth" child is
        // moved to the boss's mouth and turned the way it roars by the brain.
        private static GameObject MakeRoarBlast()
        {
            var root = new GameObject("Boss_Roar_Blast");

            var ring = Child(root.transform, "Shockwave", new Vector3(0f, 0.06f, 0f));
            Main(ring, life: (0.7f, 0.7f), size: (12f, 12f), speed: (0f, 0f), color: (C(1f, 0.88f, 0.62f), C(1f, 0.88f, 0.62f)), rotate: false);
            Burst(ring, 1);
            Shape(ring, null);
            SizeOver(ring, Curve((0f, 0.08f), (0.35f, 0.7f), (1f, 1f)));
            FadeOver(ring, Alpha((0f, 1f), (0.5f, 0.7f), (1f, 0f)));
            Look(ring, ParticleSystemRenderMode.HorizontalBillboard, Sprites("Circle06"));

            var ring2 = Child(root.transform, "Shockwave 2", new Vector3(0f, 0.08f, 0f));
            Main(ring2, life: (0.6f, 0.6f), size: (9f, 9f), speed: (0f, 0f), color: (C(1f, 0.7f, 0.35f), C(1f, 0.7f, 0.35f)), rotate: false);
            Burst(ring2, 1, 0.22f);
            Shape(ring2, null);
            SizeOver(ring2, Curve((0f, 0.08f), (0.35f, 0.7f), (1f, 1f)));
            FadeOver(ring2, Alpha((0f, 0.9f), (0.5f, 0.6f), (1f, 0f)));
            Look(ring2, ParticleSystemRenderMode.HorizontalBillboard, Sprites("Circle06"));

            // Dust blown out along the floor all round it.
            var dust = Child(root.transform, "Dust Ring", new Vector3(0f, 0.5f, 0f));
            Main(dust, life: (1.1f, 1.6f), size: (0.7f, 1.1f), speed: (6f, 9f), color: (C(0.55f, 0.5f, 0.45f), C(0.74f, 0.69f, 0.62f)), gravity: -0.03f);
            Burst(dust, 16);
            Shape(dust, s => { s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.9f; s.rotation = new Vector3(90f, 0f, 0f); });
            EaseOut(dust);
            SizeOver(dust, Curve((0f, 0.6f), (0.45f, 1.5f), (1f, 0.6f)));
            FadeOver(dust, Alpha((0f, 0f), (0.05f, 1f), (0.8f, 1f), (1f, 0f)));
            Look(dust, ParticleSystemRenderMode.VerticalBillboard, Sprites("Dust01"));

            var dirt = Child(root.transform, "Dirt", new Vector3(0f, 0.2f, 0f));
            Main(dirt, life: (0.6f, 0.9f), size: (0.12f, 0.28f), speed: (5f, 9f), color: (C(0.24f, 0.15f, 0.08f), C(0.9f, 0.48f, 0.12f)), gravity: 2.2f);
            Burst(dirt, 12);
            Shape(dirt, s => { s.shapeType = ParticleSystemShapeType.Cone; s.angle = 60f; s.radius = 1f; s.rotation = new Vector3(-90f, 0f, 0f); });
            Spin(dirt, 360f);
            FadeOver(dirt, Alpha((0f, 1f), (0.85f, 1f), (1f, 0f)));
            Look(dirt, ParticleSystemRenderMode.Billboard, Sprites("Dust01"));

            // At its mouth: rings of sound flying out the way it roars (local Z), and its breath.
            var mouth = new GameObject("Mouth").transform;
            mouth.SetParent(root.transform, false);
            mouth.localPosition = new Vector3(0f, 2.5f, 0.6f);

            var rings = Child(mouth, "Sound Rings", Vector3.zero);
            Main(rings, life: (0.7f, 0.7f), size: (2.6f, 2.6f), speed: (5f, 5f), color: (C(1f, 0.95f, 0.8f), C(1f, 0.95f, 0.8f)), rotate: false);
            Burst(rings, 1);
            Burst(rings, 1, 0.18f);
            Burst(rings, 1, 0.36f);
            Burst(rings, 1, 0.54f);
            Shape(rings, null);
            SizeOver(rings, Curve((0f, 0.25f), (0.5f, 0.75f), (1f, 1f)));
            FadeOver(rings, Alpha((0f, 0.9f), (0.6f, 0.6f), (1f, 0f)));
            Look(rings, ParticleSystemRenderMode.Billboard, Sprites("Circle06"));
            rings.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Local;

            var breath = Child(mouth, "Breath", Vector3.zero);
            Main(breath, life: (0.6f, 0.9f), size: (0.35f, 0.7f), speed: (4f, 7f), color: (C(0.72f, 0.7f, 0.66f), C(0.85f, 0.83f, 0.78f)), gravity: -0.02f);
            Burst(breath, 8);
            Burst(breath, 6, 0.25f);
            Shape(breath, s => { s.shapeType = ParticleSystemShapeType.Cone; s.angle = 18f; s.radius = 0.15f; });
            EaseOut(breath);
            SizeOver(breath, Curve((0f, 0.5f), (0.5f, 1.4f), (1f, 0.8f)));
            FadeOver(breath, Alpha((0f, 0f), (0.06f, 1f), (0.8f, 1f), (1f, 0f)));
            Look(breath, ParticleSystemRenderMode.VerticalBillboard, Sprites("Dust01"));

            Puffs3D(dust, breath);
            return root;
        }

        // On the floor (1 = metres), 1.2 s long: a red ring closing in on where it lands, a glow growing there, quick pulses.
        private static GameObject MakeRainMark()
        {
            var root = new GameObject("Boss_Rain_Mark");

            var ring = Child(root.transform, "Ring", Vector3.zero);
            Main(ring, life: (1.25f, 1.25f), size: (2.8f, 2.8f), speed: (0f, 0f), color: (C(1f, 0.32f, 0.08f), C(1f, 0.32f, 0.08f)), rotate: false);
            Burst(ring, 1);
            Shape(ring, null);
            SizeOver(ring, Curve((0f, 1f), (1f, 0.62f)));
            FadeOver(ring, Alpha((0f, 0f), (0.12f, 0.9f), (0.9f, 1f), (1f, 0f)));
            Look(ring, ParticleSystemRenderMode.HorizontalBillboard, Sprites("Circle06"));

            var glow = Child(root.transform, "Glow", new Vector3(0f, 0.01f, 0f));
            Main(glow, life: (1.25f, 1.25f), size: (1.8f, 1.8f), speed: (0f, 0f), color: (C(1f, 0.45f, 0.12f), C(1f, 0.45f, 0.12f)), rotate: false);
            Burst(glow, 1);
            Shape(glow, null);
            SizeOver(glow, Curve((0f, 0.3f), (1f, 1f)));
            FadeOver(glow, Alpha((0f, 0f), (0.3f, 0.35f), (0.9f, 0.7f), (1f, 0f)));
            Look(glow, ParticleSystemRenderMode.HorizontalBillboard, Sprites("Circle01"));

            var pulse = Child(root.transform, "Pulses", new Vector3(0f, 0.02f, 0f));
            Main(pulse, life: (0.35f, 0.35f), size: (1.9f, 1.9f), speed: (0f, 0f), color: (C(1f, 0.6f, 0.2f), C(1f, 0.6f, 0.2f)), rotate: false);
            Burst(pulse, 1, 0.2f);
            Burst(pulse, 1, 0.5f);
            Burst(pulse, 1, 0.75f);
            Burst(pulse, 1, 0.95f);
            Shape(pulse, null);
            SizeOver(pulse, Curve((0f, 0.15f), (1f, 1f)));
            FadeOver(pulse, Alpha((0f, 0.8f), (1f, 0f)));
            Look(pulse, ParticleSystemRenderMode.HorizontalBillboard, Sprites("Circle06"));
            return root;
        }

        // One burst of the thunder clap's rolling front (1 = metres), turned the way it rolls (local Z): dust and bits
        // across its 1.6 m width, and a ripple on the floor.
        private static GameObject MakeClapWave()
        {
            var root = new GameObject("Boss_Clap_Wave");

            var dust = Child(root.transform, "Dust", new Vector3(0f, 0.15f, 0f));
            Main(dust, life: (0.5f, 0.75f), size: (0.5f, 0.85f), speed: (0f, 0f), color: (C(0.55f, 0.5f, 0.45f), C(0.74f, 0.69f, 0.62f)));
            Burst(dust, 2);
            Shape(dust, s => { s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(1.6f, 0.05f, 0.3f); });
            Rise(dust, (1.2f, 2.6f), (0.4f, 1.4f));
            SizeOver(dust, Curve((0f, 0.6f), (0.5f, 1.4f), (1f, 0.7f)));
            FadeOver(dust, Alpha((0f, 0f), (0.08f, 1f), (0.8f, 1f), (1f, 0f)));
            Look(dust, ParticleSystemRenderMode.VerticalBillboard, Sprites("Dust01"));

            var dirt = Child(root.transform, "Dirt", new Vector3(0f, 0.1f, 0f));
            Main(dirt, life: (0.4f, 0.6f), size: (0.08f, 0.18f), speed: (0f, 0f), color: (C(0.24f, 0.15f, 0.08f), C(0.9f, 0.48f, 0.12f)), gravity: 2f);
            Burst(dirt, 2);
            Shape(dirt, s => { s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(1.6f, 0.05f, 0.3f); });
            Rise(dirt, (2.5f, 4.5f), (0.5f, 2f));
            Spin(dirt, 360f);
            FadeOver(dirt, Alpha((0f, 1f), (0.85f, 1f), (1f, 0f)));
            Look(dirt, ParticleSystemRenderMode.Billboard, Sprites("Dust01"));

            var ripple = Child(root.transform, "Ripple", new Vector3(0f, 0.05f, 0f));
            Main(ripple, life: (0.35f, 0.35f), size: (2.2f, 2.2f), speed: (0f, 0f), color: (C(1f, 0.9f, 0.7f), C(1f, 0.9f, 0.7f)), rotate: false);
            Burst(ripple, 1);
            Shape(ripple, null);
            SizeOver(ripple, Curve((0f, 0.5f), (1f, 1f)));
            FadeOver(ripple, Alpha((0f, 0.7f), (1f, 0f)));
            Look(ripple, ParticleSystemRenderMode.HorizontalBillboard, Sprites("Circle06"));

            Puffs3D(dust);
            return root;
        }

        // ---------- building blocks (as Build Pumpkin Boss Smoke FX) ----------

        private static void Puffs3D(params ParticleSystem[] systems)
        {
            foreach (var system in systems) Smoke3DMenu.UseSharedPuffs(system);
        }

        private static GameObject Save(GameObject root, string name)
        {
            try { return PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab"); }
            finally { Object.DestroyImmediate(root); }
        }

        private static ParticleSystem Child(Transform parent, string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go.AddComponent<ParticleSystem>();
        }

        private static void Main(ParticleSystem ps, (float, float) life, (float, float) size, (float, float) speed,
            (Color, Color) color, float gravity = 0f, bool rotate = true)
        {
            var main = ps.main;
            main.duration = 1.5f;
            main.loop = false;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.Item1, life.Item2);
            main.startSize = new ParticleSystem.MinMaxCurve(size.Item1, size.Item2);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.Item1, speed.Item2);
            main.startColor = new ParticleSystem.MinMaxGradient(color.Item1, color.Item2);
            main.startRotation = rotate ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f) : new ParticleSystem.MinMaxCurve(0f);
            main.gravityModifier = gravity;
            main.maxParticles = 48;
            main.stopAction = ParticleSystemStopAction.None;
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[0]);
        }

        private static void Burst(ParticleSystem ps, int count, float at = 0f)
        {
            var emission = ps.emission;
            var bursts = new ParticleSystem.Burst[emission.burstCount + 1];
            emission.GetBursts(bursts);
            bursts[^1] = new ParticleSystem.Burst(at, (short)count);
            emission.SetBursts(bursts);
        }

        private static void Shape(ParticleSystem ps, System.Action<ParticleSystem.ShapeModule> set)
        {
            var shape = ps.shape;
            shape.enabled = set != null;
            set?.Invoke(shape);
        }

        // Up (local Y) and on ahead (local Z) at these speeds, whatever the shape.
        private static void Rise(ParticleSystem ps, (float, float) up, (float, float) ahead)
        {
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.y = new ParticleSystem.MinMaxCurve(up.Item1, up.Item2);
            v.z = new ParticleSystem.MinMaxCurve(ahead.Item1, ahead.Item2);
        }

        // Slows it to a stop the same at any frame rate: its speed times a curve over its life (1, a quarter by 25%, a
        // twentieth by half way, 0 at the end), so it goes about a fifth of speed x life. (2026-12-07: a Limit Velocity
        // dampen works per frame, and in a slow Editor the dust rolled 7-9 m out; Unity's drag 2.5 only took 8.6 m/s to 6.4
        // in 0.9 s.)
        private static void EaseOut(ParticleSystem ps)
        {
            var move = ps.velocityOverLifetime;
            move.enabled = true;
            move.space = ParticleSystemSimulationSpace.Local;
            move.x = new ParticleSystem.MinMaxCurve(0f);
            move.y = new ParticleSystem.MinMaxCurve(0f);
            move.z = new ParticleSystem.MinMaxCurve(0f);
            move.speedModifier = new ParticleSystem.MinMaxCurve(1f, Curve((0f, 1f), (0.25f, 0.25f), (0.5f, 0.05f), (1f, 0f)));
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = false;
        }

        private static void Spin(ParticleSystem ps, float degreesPerSecond)
        {
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            float r = degreesPerSecond * Mathf.Deg2Rad;
            spin.z = new ParticleSystem.MinMaxCurve(-r, r);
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

        private static void Look(ParticleSystem ps, ParticleSystemRenderMode mode, List<Sprite> sprites)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = mode;
            r.maxParticleSize = MaxScreen;
            r.minParticleSize = 0f;
            r.sortMode = ParticleSystemSortMode.Distance;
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
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f, sprites.Count > 1 ? 0.999f : 0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f);
            sheet.cycleCount = 1;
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
