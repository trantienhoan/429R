using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using D = Game.Dreamland.EditorTools.DreamMesh;
using K = Game.Dreamland.EditorTools.DreamKit;

namespace Game.Dreamland.EditorTools
{
    // The west: marshmallows, the kitchen, the paint pots and the friends.
    public static partial class DreamBuild
    {
        static partial void EvenMoreStations()
        {
            Stations.Add(new("Marshmallow Sticks", -1.5f, -5.15f, 20f, Sticks));
            Stations.Add(new("Kitchen", -7.6f, -3f, -90f, Kitchen));
            Stations.Add(new("Paint Pots", -10f, 2.9f, -90f, PaintPots));
            Stations.Add(new("Fetch Sticks", -8.8f, 5f, 180f, FetchSticks));
            Stations.Add(new("Spider", -10.5f, 4.7f, 110f, Spider));
            Stations.Add(new("Paint Slime", -8.75f, 1.7f, 75f, PaintSlime));
            Stations.Add(new("Baby Pumpkin Boss", -9.4f, -0.2f, 80f, BabyBoss));
            Stations.Add(new("Pumpkin Boxer", -5.3f, 1.6f, -90f, Boxer));
            Stations.Add(new("Ghost Balloon", -3.2f, 6.4f, 170f, Ghost));
            Stations.Add(new("Recall Bell", -6.1f, 4.1f, 60f, Bell));
            Stations.Add(new("Cockroach Race", -5.8f, 6.9f, 0f, Race));
            StillMoreStations();
        }

        static partial void StillMoreStations();

        // ------------------------------------------------------------------------------------------------ helpers

        /// <summary>White, tinted by the scripts: soup, slime, blobs of paint.</summary>
        private static Material PaintMat => K.Mat("Dream_Paint_Mat", "Universal Render Pipeline/Simple Lit", m =>
        {
            m.SetColor("_BaseColor", Color.white);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", Color.black);
        });

        private static Mesh PaintBall => K.Save("Dream_Paint_Ball", new D().Ball(Vector3.zero, Vector3.one, 9, 6, D.White));

        private static AnimationClip Clip(string fbx, string name)
        {
            var c = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(x => x.name == name);
            if (c == null) K.Missing.Add(fbx + " > " + name);
            return c;
        }

        /// <summary>A model with a skeleton on its feet, with its own clips.</summary>
        private static DreamClips Alive(Transform body, string fbx, float size, float yaw, bool byHeight, string idle, string walk, string happy, params string[] without)
        {
            var holder = K.Model(body, "Look", fbx, size, default, new Vector3(0f, yaw, 0f), byHeight);
            foreach (var t in holder.GetComponentsInChildren<Transform>(true)) if (without.Contains(t.name)) t.gameObject.SetActive(false);
            K.Centre(holder, true);
            var a = holder.GetComponentInChildren<Animator>(true);
            if (a == null) return null;
            a.runtimeAnimatorController = null;
            a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var c = a.gameObject.AddComponent<DreamClips>();
            c.idle = Clip(fbx, idle);
            c.walk = Clip(fbx, walk);
            c.happy = Clip(fbx, happy);
            return c;
        }

        /// <summary>One part of a gameplay prefab: its mesh and its material, nothing else.</summary>
        private static GameObject Part(Transform parent, string prefab, string child, string name, Material mat = null)
        {
            var asset = K.Load<GameObject>(prefab);
            var from = asset != null ? asset.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == child) : null;
            if (from == null) { K.Missing.Add(prefab + " > " + child); return K.Child(parent, name); }
            var go = K.Shape(parent, name, from.sharedMesh, default, default, mat != null ? mat : from.GetComponent<Renderer>().sharedMaterial);
            var m = asset.transform.worldToLocalMatrix * from.transform.localToWorldMatrix;
            go.transform.localPosition = m.GetPosition();
            go.transform.localRotation = m.rotation;
            go.transform.localScale = m.lossyScale;
            return go;
        }

        /// <summary>Coloured drops that fly up and fall.</summary>
        private static ParticleSystem Splash(Transform parent, string name, Vector3 at, float size, float speed)
        {
            var ps = Particles(parent, name, K.Glow("Dream_Drop_Mat", Color.white, K.SoftDot(), false), 48, at);
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.3f);
            main.gravityModifier = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission;
            e.enabled = false;
            var s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Hemisphere;
            s.radius = 0.1f;
            s.rotation = new Vector3(-90f, 0f, 0f);
            return ps;
        }

        private static GameObject Table(Transform t, string name, Vector3 at, float wide, float deep, float high = 0.74f, float yaw = 0f)
        {
            var m = new D();
            m.Box(new Vector3(0f, high - 0.03f, 0f), new Vector3(wide, 0.06f, deep), D.Wood, 0.85f, 0.45f);
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f })
                m.Box(new Vector3(x * (wide * 0.5f - 0.08f), (high - 0.06f) * 0.5f, z * (deep * 0.5f - 0.07f)), new Vector3(0.07f, high - 0.06f, 0.07f), D.Brown, 0.75f, 0.35f);
            var go = K.Shape(t, name, K.Save($"Dream_Table_{Mathf.RoundToInt(wide * 100f)}x{Mathf.RoundToInt(deep * 100f)}", m), at, new Vector3(0f, yaw, 0f));
            var c = go.AddComponent<BoxCollider>();
            c.center = new Vector3(0f, high * 0.5f, 0f);
            c.size = new Vector3(wide, high, deep);
            go.layer = 14;
            int n = Mathf.Max(1, Mathf.RoundToInt(wide / 0.7f));
            for (int i = 0; i < n; i++) K.Child(go.transform, "Keep Clear", new Vector3((i + 0.5f) / n * wide - wide * 0.5f, 0f, 0f)).AddComponent<DreamBlock>().radius = 0.45f;
            return go;
        }

        private static DreamFood Food(GameObject go, string kind, Color colour)
        {
            var f = go.AddComponent<DreamFood>();
            f.kind = kind;
            f.colour = colour;
            go.GetComponent<DreamToy>().knockVolume = 0.12f;
            return f;
        }

        // ------------------------------------------------------------------------------------------------ marshmallows at the fire

        private const string Marsh = K.M + "Bedroom_Stuffs/Candy_5.fbx";

        // (Called by the campfire.)
        private static void FireExtras(Transform t)
        {
            var f = t.gameObject.AddComponent<DreamFire>();
            f.middle = K.Place(t, "Fire Middle", new Vector3(0f, 0.36f, 0f));
            f.burnSounds = new[] { K.Own("Sizzle") };
            var smoke = Particles(t, "Candy Smoke", K.Glow("Dream_Smoke_Mat", Color.white, K.SoftDot(), false), 60, new Vector3(0f, 0.55f, 0f));
            var main = smoke.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.gravityModifier = -0.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = smoke.emission;
            e.enabled = false;
            var s = smoke.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 14f;
            s.radius = 0.18f;
            s.rotation = new Vector3(-90f, 0f, 0f);
            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.7f));
            var col = smoke.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            f.smoke = smoke;

            var soot = new D();
            soot.Ball(new Vector3(0f, 0.06f, 0f), new Vector3(0.062f, 0.058f, 0.062f), 9, 6, D.Coal, 0.1f, 0.45f).Roughen(0.005f, 3);
            foreach (int x in new[] { -1, 1 })
            {
                soot.Ball(new Vector3(x * 0.022f, 0.075f, 0.053f), new Vector3(0.016f, 0.019f, 0.01f), 7, 5, D.White, 0.9f, 1f);
                soot.Ball(new Vector3(x * 0.02f, 0.075f, 0.062f), new Vector3(0.006f, 0.008f, 0.004f), 5, 4, D.Black, 0f, 0.2f);
                soot.Stick(new Vector3(x * 0.02f, 0.015f, 0f), new Vector3(x * 0.026f, -0.002f, 0.012f), 0.006f, 0.008f, 4, D.Coal, 0.1f, 0.3f);
            }
            soot.Stick(new Vector3(0f, 0.11f, 0f), new Vector3(0.012f, 0.15f, 0f), 0.008f, 0.001f, 4, D.GlowOrange, 0.6f, 0.9f);
            var sootMesh = K.Save("Dream_Soot", soot);
            f.soots = new DreamSoot[3];
            for (int i = 0; i < 3; i++)
            {
                var go = K.Shape(t, "Soot " + (i + 1), sootMesh);
                go.SetActive(false);
                var x = go.AddComponent<DreamSoot>();
                x.outSounds = K.Clips("bubble_pop_1");
                x.squeaks = K.Clips("cute_laugh", "cute_laugh_2");
                f.soots[i] = x;
            }
        }

        private static void Sticks(Transform t)
        {
            var m = new D();
            StumpShape(m, 0.2f, 0.46f);
            K.Solid(K.Shape(t, "Stump", K.Save("Dream_Stick_Stump", m)), 14);
            t.gameObject.AddComponent<DreamBlock>().radius = 0.28f;
            var stick = K.Toy("Dream_Marshmallow_Stick", go =>
            {
                var s = new D();
                s.Stick(Vector3.zero, new Vector3(0f, 0.8f, 0f), 0.013f, 0.007f, 6, D.Bark, 0.4f, 0.8f);
                s.Stick(new Vector3(0f, 0.03f, 0f), new Vector3(0f, 0.19f, 0f), 0.017f, 0.017f, 7, D.Red, 0.4f, 0.8f);
                K.Shape(go.transform, "Stick", K.Save("Dream_Marshmallow_Stick", s));
                K.Centre(K.Model(go.transform, "Marshmallow", Marsh, 0.095f, new Vector3(0f, 0.785f, 0f)), false);
                var c = go.AddComponent<CapsuleCollider>();
                c.center = new Vector3(0f, 0.41f, 0f);
                c.height = 0.86f;
                c.radius = 0.028f;
            }, 0.25f, new[] { "wood_get_hit_1" }, false, go =>
            {
                K.HeldAt(go, new Vector3(0f, 0.11f, 0f), new Quaternion(0.13040188f, -0.005693471f, -0.043246232f, -0.9905012f));
                var toy = go.GetComponent<DreamToy>();
                toy.stillAtHome = true;
                toy.homeAfter = 45f;
                var f = Food(go, "marshmallow", new Color(1f, 0.93f, 0.9f));
                f.point = go.transform.Find("Marshmallow");
                f.staysInHand = true;
                var x = go.AddComponent<DreamStick>();
                x.marshmallow = go.transform.Find("Marshmallow").GetComponentInChildren<Renderer>();
                x.raw = Color.white;
                x.golden = new Color(1f, 0.72f, 0.28f);
                x.burnt = new Color(0.13f, 0.09f, 0.08f);
                x.sizzles = new[] { K.Own("Sizzle") };
                x.readySounds = new[] { K.Own("Bell_Ding") };
                x.freshSounds = K.Clips("bubble_pop_1");
            });
            for (int i = 0; i < 3; i++) Put(t, stick, Quaternion.Euler(0f, i * 120f + 30f, 0f) * new Vector3(0f, 0.44f, 0.09f), new Vector3(16f, i * 120f + 30f, 0f), "Marshmallow Stick " + (i + 1));
            Put(t, Torch(), new Vector3(0f, 0.44f, 0f), new Vector3(4f, 0f, 3f), "Torch");
        }

        // ------------------------------------------------------------------------------------------------ the kitchen

        /// <summary>What a dish looks like, foot at the origin, about 0.17 m wide. The renderer returned takes the dish's colour.</summary>
        private static Renderer DishLook(Transform parent, int i)
        {
            Renderer Tinted(string name, D m) => K.Shape(parent, name, K.Save("Dream_" + name.Replace(' ', '_'), m), default, default, PaintMat).GetComponent<Renderer>();
            switch (i)
            {
                case 0:   // the giggling pudding
                {
                    var r = Tinted("Pudding", new D().Lathe(12, D.White, 0.6f, 1f, new Vector2(0.082f, 0f), new Vector2(0.084f, 0.012f), new Vector2(0.074f, 0.05f), new Vector2(0.06f, 0.085f), new Vector2(0.045f, 0.094f), new Vector2(0f, 0.096f)));
                    var m = new D();
                    m.Lathe(12, D.Brown, 0.5f, 0.9f, new Vector2(0.063f, 0.082f), new Vector2(0.05f, 0.097f), new Vector2(0f, 0.101f));
                    m.At(new Vector3(0f, 0.045f, 0f));
                    K.Shape(parent, "Pudding Top", K.Save("Dream_Pudding_Top", m));
                    K.Shape(parent, "Pudding Face", K.Save("Dream_Pudding_Face", FaceShape(0.077f, false, true, 0.2f)), new Vector3(0f, 0.045f, 0f), new Vector3(0f, 180f, 0f));
                    return r;
                }
                case 1:   // the pink puff cake
                {
                    var m = new D();
                    for (int k = 0; k < 6; k++) m.Ball(Quaternion.Euler(0f, k * 60f, 0f) * new Vector3(0f, 0.03f, 0.052f), new Vector3(0.036f, 0.032f, 0.036f), 8, 5, D.White, 0.65f, 1f);
                    for (int k = 0; k < 4; k++) m.Ball(Quaternion.Euler(0f, k * 90f + 20f, 0f) * new Vector3(0f, 0.075f, 0.03f), new Vector3(0.031f, 0.027f, 0.031f), 8, 5, D.White, 0.75f, 1f);
                    var r = Tinted("Puff Cake", m);
                    var top = new D();
                    top.Ball(new Vector3(0f, 0.105f, 0f), new Vector3(0.026f, 0.02f, 0.026f), 8, 5, D.White, 0.8f, 1f);
                    top.Ball(new Vector3(0f, 0.129f, 0f), Vector3.one * 0.014f, 7, 5, D.Red, 0.5f, 1f);
                    top.Stick(new Vector3(0f, 0.14f, 0f), new Vector3(0.01f, 0.162f, 0f), 0.0025f, 0.002f, 4, D.Leaf);
                    K.Shape(parent, "Puff Cake Top", K.Save("Dream_Puff_Cake_Top", top));
                    return r;
                }
                case 2:   // the rainbow soup
                {
                    var r = Tinted("Rainbow Broth", new D().Lathe(16, D.White, 0.9f, 1f, new Vector2(0.09f, 0.02f), new Vector2(0f, 0.022f)));
                    var m = new D();
                    int[] bands = { D.GlowRed, D.GlowOrange, D.GlowYellow, D.GlowGreen, D.GlowBlue, D.GlowPurple };
                    for (int k = 0; k < bands.Length; k++)
                    {
                        float a = 0.084f - k * 0.013f, b = a - 0.013f, y = 0.026f + k * 0.0045f;
                        m.Lathe(16, bands[k], 0.04f, 0.2f, new Vector2(a, y), new Vector2(b, y + 0.0045f));
                    }
                    m.Ball(new Vector3(0f, 0.053f, 0f), new Vector3(0.008f, 0.005f, 0.008f), 6, 4, D.White, 1f, 1f);
                    K.Shape(parent, "Rainbow", K.Save("Dream_Rainbow", m));
                    return r;
                }
                default:   // the mystery stew
                {
                    var r = Tinted("Stew", new D().Lathe(12, D.White, 0.8f, 1f, new Vector2(0.09f, 0.018f), new Vector2(0.05f, 0.028f), new Vector2(0f, 0.03f)));
                    var m = new D();
                    foreach (var (x, z, s) in new[] { (-0.028f, 0.02f, 0.021f), (0.034f, -0.024f, 0.015f) })
                    {
                        m.Ball(new Vector3(x, 0.034f, z), Vector3.one * s, 8, 6, D.White, 0.7f, 1f);
                        m.Ball(new Vector3(x * 0.95f, 0.034f + s * 0.72f, z - s * 0.4f), Vector3.one * (s * 0.5f), 7, 4, D.GlowGreen, 0.6f, 0.8f);
                        m.Ball(new Vector3(x * 0.92f, 0.034f + s * 0.98f, z - s * 0.55f), Vector3.one * (s * 0.26f), 6, 4, D.Black, 0f, 0.2f);
                    }
                    m.Stick(new Vector3(0.012f, 0.02f, 0.03f), new Vector3(0.05f, 0.095f, 0.055f), 0.008f, 0.008f, 6, D.Cream, 0.6f, 0.95f);
                    foreach (int s in new[] { -1, 1 }) m.Ball(new Vector3(0.05f + s * 0.009f, 0.1f, 0.055f), Vector3.one * 0.012f, 6, 4, D.Cream, 0.7f, 1f);
                    m.At(new Vector3(-0.045f, 0.035f, -0.03f), new Vector3(60f, 40f, 0f)).Plate(new Vector2[] { new(-0.012f, -0.02f), new(-0.014f, 0.008f), new(0f, 0.032f), new(0.014f, 0.008f), new(0.012f, -0.02f) }, 0.003f, D.Lime, 0.9f);
                    K.Shape(parent, "Stew Bits", K.Save("Dream_Stew_Bits", m));
                    return r;
                }
            }
        }

        private static DreamRecipes Recipes()
        {
            string path = K.Resource + "/Dream Recipes.asset";
            var r = AssetDatabase.LoadAssetAtPath<DreamRecipes>(path);
            if (r != null) return r;   // (the user's table: never written over)
            r = ScriptableObject.CreateInstance<DreamRecipes>();
            r.dishes = new[]
            {
                new DreamRecipes.Dish { name = "Giggling Pudding", needs = new[] { "pumpkin", "candy" }, colour = new Color(1f, 0.62f, 0.2f), look = 0, sounds = K.Clips("cute_laugh", "cute_laugh_2") },
                new DreamRecipes.Dish { name = "Pink Puff Cake", needs = new[] { "berries", "marshmallow" }, colour = new Color(1f, 0.55f, 0.78f), look = 1 },
                new DreamRecipes.Dish { name = "Rainbow Soup", needs = new[] { "candy" }, colours = 2, colour = Color.white, rainbow = true, look = 2 },
            };
            r.mystery = new DreamRecipes.Dish { name = "Mystery Stew", look = 3, colour = new Color(0.5f, 0.6f, 0.3f), sounds = new[] { K.Own("Bloop") } };
            AssetDatabase.CreateAsset(r, path);
            return r;
        }

        private static GameObject Bowl() => K.Toy("Dream_Bowl", go =>
        {
            var m = new D();
            m.Lathe(14, D.Wood, 0.35f, 0.9f, new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.056f, 0.01f), new Vector2(0.1f, 0.042f), new Vector2(0.118f, 0.078f), new Vector2(0.108f, 0.079f), new Vector2(0.09f, 0.046f), new Vector2(0f, 0.024f));
            K.Shape(go.transform, "Bowl", K.Save("Dream_Bowl", m));
            var c = go.AddComponent<BoxCollider>();
            c.center = new Vector3(0f, 0.04f, 0f);
            c.size = new Vector3(0.2f, 0.08f, 0.2f);
        }, 0.25f, new[] { "wood_get_hit_1" }, false, go =>
        {
            var f = Food(go, "dish", Color.white);
            f.dish = true;
            var b = go.AddComponent<DreamBowl>();
            b.looks = new GameObject[4];
            b.tinted = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                var look = K.Child(go.transform, "Dish " + (i + 1), new Vector3(0f, i < 2 ? 0.045f : 0.038f, 0f));
                b.tinted[i] = DishLook(look.transform, i);
                look.SetActive(false);
                b.looks[i] = look;
            }
        });

        private static void Kitchen(Transform t)
        {
            // The pot, in the middle over a small fire.
            var pot = K.Centre(K.Model(t, "Cauldron", K.M + "PlayGround/Magical_Pot.fbx", 1.06f, new Vector3(0f, 0f, 0.25f), new Vector3(0f, 180f, 0f)), true);
            K.Solid(pot, 14);
            pot.AddComponent<DreamBlock>().radius = 0.75f;
            var stones = new D();
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + 12f;
                stones.At(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.06f, 0.6f), new Vector3(6f, a + 9f * (i % 3), 0f)).Box(Vector3.zero, new Vector3(0.28f, 0.16f + 0.05f * (i % 2), 0.17f), i % 3 == 0 ? D.Rock : D.Stone, 0.8f, 0.25f, 0.25f);
            }
            for (int i = 0; i < 5; i++) stones.At(new Vector3(0f, 0.05f, 0f), new Vector3(0f, i * 72f, 0f)).Stick(new Vector3(0f, 0f, 0.42f), new Vector3(0f, 0.07f, 0f), 0.045f, 0.035f, 6, D.Bark);
            for (int i = 0; i < 7; i++) stones.At(Quaternion.Euler(0f, i * 51f, 0f) * new Vector3(0f, 0.06f, 0.16f), new Vector3(0f, i * 40f, 0f)).Lathe(4, i % 2 == 0 ? D.GlowOrange : D.GlowFire, 0.5f, 0.95f, new Vector2(0.05f, 0f), new Vector2(0.035f, 0.06f), new Vector2(0f, 0.15f));
            K.Shape(t, "Hearth", K.Save("Dream_Hearth", stones), new Vector3(0f, 0f, 0.25f));
            K.Lamp(t, "Hearth Light", new Vector3(0f, 1.5f, -0.3f), new Color(1f, 0.72f, 0.42f), 3.6f, 6f);

            var c = pot.AddComponent<DreamCauldron>();
            c.recipes = Recipes();
            c.surface = K.Place(pot.transform, "Surface", new Vector3(0f, 0.74f, 0f));
            c.radius = 0.36f;
            c.soup = K.Shape(pot.transform, "Soup", K.Save("Dream_Soup", new D().Lathe(18, D.White, 0.92f, 1f, new Vector2(0.4f, 0f), new Vector2(0.2f, 0.004f), new Vector2(0f, 0.006f))), new Vector3(0f, 0.74f, 0f), default, PaintMat).GetComponent<Renderer>();
            var bub = Particles(pot.transform, "Bubbles", K.Glow("Dream_Bubble_Mat", Color.white, K.SoftDot(), false), 40, new Vector3(0f, 0.76f, 0f));
            {
                var main = bub.main;
                main.playOnAwake = true;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
                var e = bub.emission;
                e.enabled = false;
                var s = bub.shape;
                s.shapeType = ParticleSystemShapeType.Circle;
                s.radius = 0.28f;
                s.rotation = new Vector3(-90f, 0f, 0f);
                var v = bub.velocityOverLifetime;
                v.enabled = true;
                v.y = new ParticleSystem.MinMaxCurve(0.18f, 0.4f);
                v.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
                v.z = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
                var size = bub.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.25f, 1f), new Keyframe(0.9f, 1.15f), new Keyframe(1f, 0f)));
            }
            c.bubbles = bub;
            c.preview = K.Place(pot.transform, "Preview", new Vector3(0f, 1.3f, 0f));
            c.previews = new GameObject[4];
            c.previewTinted = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                var look = K.Child(c.preview, "Preview " + (i + 1), new Vector3(0f, -0.08f, 0f));
                look.transform.localScale = Vector3.one * 1.6f;
                c.previewTinted[i] = DishLook(look.transform, i);
                c.previews[i] = look;
            }
            c.plops = new[] { K.Own("Bloop") };
            c.scoops = new[] { K.Own("Cloud_Splash") };
            c.cooked = new[] { K.Own("Bell_Ding") };

            // The pantry: pumpkins, berries, marshmallows, candies, for ever.
            var pantry = Table(t, "Pantry", new Vector3(-1.55f, 0f, 0.05f), 1.6f, 0.6f, 0.74f, -14f);
            var mini = K.Toy("Dream_Mini_Pumpkin", go => K.Centre(K.Model(go.transform, "Look", K.M + "Bedroom_Stuffs/pumpkin_1.fbx", 0.17f), false), 0.3f, new[] { "wood_get_hit_1" }, true, go => Food(go, "pumpkin", new Color(1f, 0.55f, 0.15f)));
            var berries = K.Toy("Dream_Berries", go =>
            {
                var m = new D();
                (float x, float y, float z)[] at = { (0f, -0.02f, 0.032f), (0.03f, -0.02f, -0.016f), (-0.03f, -0.02f, -0.016f), (0f, 0.022f, 0f) };
                foreach (var (x, y, z) in at) m.Ball(new Vector3(x, y, z), Vector3.one * 0.033f, 8, 6, y > 0f ? D.GlowPurple : D.GlowBlue, 0f, 0.35f);
                m.Stick(new Vector3(0f, 0.05f, 0f), new Vector3(0.008f, 0.082f, 0f), 0.005f, 0.004f, 5, D.Leaf);
                m.At(new Vector3(0.016f, 0.066f, 0f), new Vector3(70f, 90f, 0f)).Plate(new Vector2[] { new(0f, -0.02f), new(-0.014f, 0.004f), new(0f, 0.034f), new(0.014f, 0.004f) }, 0.004f, D.Lime, 0.9f);
                K.Shape(go.transform, "Look", K.Save("Dream_Berries", m));
            }, 0.15f, new[] { "bubble_pop_1" }, true, go => Food(go, "berries", new Color(0.55f, 0.35f, 1f)));
            var marsh = K.Toy("Dream_Marshmallow", go => K.Centre(K.Model(go.transform, "Look", Marsh, 0.11f), false), 0.12f, new[] { "bubble_pop_1" }, true, go => Food(go, "marshmallow", new Color(1f, 0.75f, 0.8f)));
            var trays = new D();
            var foods = new List<GameObject> { mini, berries, marsh, Sweet(0), mini, berries, marsh, Sweet(1), Sweet(4), Sweet(3) };
            var spots = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                float x = -0.6f + i * 0.4f;
                trays.At(new Vector3(x, 0.752f, 0f), default).Box(Vector3.zero, new Vector3(0.36f, 0.022f, 0.5f), D.Brown, 0.8f, 0.5f);
                foreach (int s in new[] { -1, 1 }) trays.Box(new Vector3(s * 0.175f, 0.02f, 0f), new Vector3(0.014f, 0.05f, 0.5f), D.Brown, 0.95f, 0.6f);
            }
            K.Shape(pantry.transform, "Trays", K.Save("Dream_Pantry_Trays", trays));
            for (int i = 0; i < foods.Count; i++)
            {
                int col = i < 8 ? i % 4 : 3;
                float x = -0.6f + col * 0.4f, z = i < 4 ? -0.13f : 0.12f, y = foods[i] == mini ? 0.835f : 0.82f;
                if (col == 3) { x += (i % 2 == 0 ? -0.075f : 0.075f); z = i < 8 ? -0.12f : 0.1f; }
                spots.Add(K.Place(pantry.transform, "Food " + (i + 1), new Vector3(x, y, z), new Vector3(0f, 180f + (i % 3 - 1) * 14f, 0f)));
            }
            var sup = pantry.AddComponent<DreamSupply>();
            sup.things = foods.ToArray();
            sup.places = spots.ToArray();
            sup.most = 18;
            sup.takenAt = 0.12f;
            sup.popSounds = K.Clips("bubble_pop_1");

            // The bowls.
            var bench = Table(t, "Bowls", new Vector3(1.3f, 0f, 0f), 0.86f, 0.6f, 0.74f, 14f);
            var bowl = Bowl();
            var bs = new List<Transform>();
            for (int i = 0; i < 4; i++) bs.Add(K.Place(bench.transform, "Bowl Place " + (i + 1), new Vector3(i % 2 == 0 ? -0.2f : 0.2f, 0.745f, i < 2 ? -0.14f : 0.14f)));
            var bowls = bench.AddComponent<DreamSupply>();
            bowls.things = new[] { bowl };
            bowls.places = bs.ToArray();
            bowls.most = 8;
            bowls.takenAt = 0.12f;
            bowls.popSounds = K.Clips("bubble_pop_1");

            // A few ideas, in pictures only: this and this makes that.
            var board = new D();
            foreach (float x in new[] { -0.52f, 0.52f }) board.Stick(new Vector3(x, 0f, 0.03f), new Vector3(x, 1.95f, 0.03f), 0.04f, 0.032f, 6, D.Brown);
            board.Box(new Vector3(0f, 1.5f, 0f), new Vector3(1.18f, 0.8f, 0.05f), D.Wood, 0.9f, 0.55f);
            board.Box(new Vector3(0f, 1.5f, -0.028f), new Vector3(1.06f, 0.68f, 0.01f), D.Cream, 0.95f, 0.85f);
            void Plus(float x, float y) { board.Box(new Vector3(x, y, -0.04f), new Vector3(0.05f, 0.014f, 0.01f), D.Brown, 0.6f, 0.5f); board.Box(new Vector3(x, y, -0.04f), new Vector3(0.014f, 0.05f, 0.01f), D.Brown, 0.6f, 0.5f); }
            void Arrow(float x, float y) => board.At(new Vector3(x, y, -0.04f)).Plate(new Vector2[] { new(-0.035f, 0.01f), new(0.005f, 0.01f), new(0.005f, 0.03f), new(0.04f, 0f), new(0.005f, -0.03f), new(0.005f, -0.01f), new(-0.035f, -0.01f) }, 0.008f, D.Brown, 0.6f).At(Vector3.zero);
            void Candy(float x, float y, int col) { board.Ball(new Vector3(x, y, -0.05f), new Vector3(0.036f, 0.036f, 0.02f), 9, 5, col, 0.1f, 0.5f); foreach (int s in new[] { -1, 1 }) board.At(new Vector3(x + s * 0.05f, y, -0.045f)).Plate(s > 0 ? new Vector2[] { new(-0.018f, 0f), new(0.02f, 0.026f), new(0.02f, -0.026f) } : new Vector2[] { new(0.018f, 0f), new(-0.02f, -0.026f), new(-0.02f, 0.026f) }, 0.008f, col, 0.3f); board.At(Vector3.zero); }
            for (int row = 0; row < 3; row++)
            {
                float y = 1.72f - row * 0.22f;
                Plus(-0.2f, y);
                Arrow(0.17f, y);
            }
            board.PumpkinShape(new Vector3(-0.38f, 1.72f, -0.05f), 0.055f);
            Candy(-0.03f, 1.72f, D.GlowRed);
            foreach (var (x, y) in new[] { (-0.41f, 1.48f), (-0.35f, 1.48f), (-0.38f, 1.53f) }) board.Ball(new Vector3(x, y, -0.05f), new Vector3(0.034f, 0.034f, 0.02f), 8, 5, D.GlowBlue, 0f, 0.4f);
            board.At(new Vector3(-0.03f, 1.5f, -0.05f), new Vector3(0f, 0f, 0f)).Lathe(10, D.GlowPeach, 0.7f, 1f, new Vector2(0.042f, -0.045f), new Vector2(0.046f, 0.045f), new Vector2(0f, 0.05f)).At(Vector3.zero);
            Candy(-0.38f, 1.28f, D.GlowYellow);
            Candy(-0.03f, 1.28f, D.GlowBlue);
            var boardGo = K.Shape(t, "Recipe Board", K.Save("Dream_Recipe_Board", board), new Vector3(-1.5f, 0f, 0.62f), new Vector3(0f, -14f, 0f));
            for (int i = 0; i < 3; i++)
            {
                var look = K.Child(boardGo.transform, "Dish Picture " + (i + 1), new Vector3(0.37f, 1.67f - i * 0.22f, -0.06f), new Vector3(-20f, 0f, 0f));
                look.transform.localScale = new Vector3(1.05f, 1.05f, 0.5f);
                var r = DishLook(look.transform, i);
                r.sharedMaterial = K.Mat("Dream_Dish_" + (i + 1), "Universal Render Pipeline/Simple Lit", m => m.SetColor("_BaseColor", i == 0 ? new Color(1f, 0.62f, 0.2f) : i == 1 ? new Color(1f, 0.55f, 0.78f) : Color.white));
            }
        }

        // ------------------------------------------------------------------------------------------------ paint

        /// <summary>One of the user's pumpkin buckets with paint number N in it.</summary>
        private static DreamPaintPot Pot(Transform parent, int n, Vector3 at, float wide, bool hands)
        {
            var go = K.Child(parent, "Paint " + (n + 1), at, new Vector3(0f, n * 37f, 0f));
            string from = K.P + "Bonus/Paint_Bucket.prefab";
            var look = K.Child(go.transform, "Look");
            var bucket = Part(look.transform, from, "Bucket", "Bucket");
            var paint = Part(look.transform, from, "Paint", "Paint", PaintMat);
            // (The bucket's own paint is a disc of 1,984 triangles: a plain one looks the same.)
            var flat = paint.GetComponent<MeshFilter>();
            var disc = flat.sharedMesh.bounds;
            flat.sharedMesh = K.Save("Dream_Paint_Disc", new D().Lathe(16, D.White, 0.9f, 1f, new Vector2(disc.extents.x, disc.max.y), new Vector2(0f, disc.max.y + 0.002f)));
            var b = K.Bounds(bucket.transform.parent.gameObject);
            float k = wide / Mathf.Max(0.01f, b.size.x);
            look.transform.localScale = Vector3.one * k;
            look.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z) * k;
            var p = go.AddComponent<DreamPaintPot>();
            p.paint = n;
            p.surface = paint.GetComponent<Renderer>();
            p.top = K.Place(go.transform, "Paint Top", new Vector3(0f, b.size.y * k, 0f));
            p.reach = wide * 0.62f;
            p.hands = hands;
            p.dipSounds = new[] { K.Own("Bloop") };
            return p;
        }

        private static void PaintPots(Transform t)
        {
            var paint = t.gameObject.AddComponent<DreamPaint>();
            paint.blobMesh = PaintBall;
            paint.paint = PaintMat;
            var table = Table(t, "Paint Table", Vector3.zero, 1.15f, 0.66f);
            for (int i = 0; i < 6; i++) Pot(table.transform, i, new Vector3((i % 3 - 1) * 0.36f, 0.74f, i < 3 ? -0.16f : 0.16f), 0.27f, true);
        }

        // ------------------------------------------------------------------------------------------------ the friends

        private static Transform Bed(Transform t, float size)
        {
            K.Centre(K.Model(t, "Bed", K.M + "Bedroom_Stuffs/Bedroom_Bed_Pillow.fbx", size, new Vector3(0f, 0.005f, 0f)), true);
            return t;
        }

        // (The bed stays; the friend is its own child and walks.)
        private static T Friend<T>(Transform t, string name, float radius, float middle, out Transform body) where T : DreamFriend =>
            FriendOn<T>(K.Child(t, name), name, radius, middle, out body);

        private static T FriendOn<T>(GameObject go, string name, float radius, float middle, out Transform body) where T : DreamFriend
        {
            body = K.Child(go.transform, "Body").transform;
            var f = go.AddComponent<T>();
            f.friendName = name;
            f.body = body;
            f.radius = radius;
            f.middle = middle;
            return f;
        }

        private static void FetchSticks(Transform t)
        {
            var m = new D();
            m.Lathe(10, D.Wood, 0.35f, 0.85f, new Vector2(0f, 0.02f), new Vector2(0.17f, 0.02f), new Vector2(0.2f, 0.5f), new Vector2(0.18f, 0.5f), new Vector2(0.16f, 0.25f), new Vector2(0f, 0.25f));
            m.At(new Vector3(0f, 0.4f, 0f), new Vector3(90f, 0f, 0f)).Ring(Vector3.zero, 0.195f, 0.014f, 12, 5, D.Gold);
            K.Solid(K.Shape(t, "Barrel", K.Save("Dream_Fetch_Barrel", m)), 14);
            t.gameObject.AddComponent<DreamBlock>().radius = 0.28f;
            var stick = K.Toy("Dream_Fetch_Stick", go =>
            {
                var s = new D();
                s.Stick(new Vector3(0f, -0.24f, 0f), new Vector3(0.012f, 0.02f, 0f), 0.024f, 0.02f, 6, D.Bark, 0.45f, 0.75f);
                s.Stick(new Vector3(0.012f, 0.01f, 0f), new Vector3(-0.01f, 0.26f, 0.01f), 0.02f, 0.013f, 6, D.Bark, 0.55f, 0.85f);
                s.Stick(new Vector3(0.006f, 0.06f, 0f), new Vector3(0.07f, 0.14f, 0.01f), 0.011f, 0.007f, 5, D.Bark, 0.55f, 0.85f);
                s.At(new Vector3(0.085f, 0.158f, 0.01f), new Vector3(20f, 30f, -40f)).Plate(new Vector2[] { new(0f, -0.03f), new(-0.022f, 0.005f), new(0f, 0.045f), new(0.022f, 0.005f) }, 0.005f, D.Lime, 0.9f);
                K.Shape(go.transform, "Look", K.Save("Dream_Fetch_Stick", s));
                var c = go.AddComponent<CapsuleCollider>();
                c.height = 0.52f;
                c.radius = 0.035f;
            }, 0.3f, new[] { "wood_get_hit_1", "wood_get_hit_2" }, false, go =>
            {
                go.AddComponent<DreamFetch>();
                go.GetComponent<Rigidbody>().angularDamping = 4f;
                var toy = go.GetComponent<DreamToy>();
                toy.stillAtHome = true;
                toy.homeAfter = 40f;
            });
            for (int i = 0; i < 2; i++) Put(t, stick, new Vector3(i == 0 ? -0.06f : 0.07f, 0.53f, i == 0 ? 0.03f : -0.04f), new Vector3(i == 0 ? -9f : 10f, i * 100f, i == 0 ? 11f : -8f), "Fetch Stick " + (i + 1));
        }

        private static void Spider(Transform t)
        {
            var nest = K.Model(t, "Nest", K.M + "Lair/Lair_Nest_Twigs.fbx", 0.95f, default, default, false, K.LookOf(K.P + "Lair/Lair_Nest.prefab"));
            K.Centre(nest, true);
            var f = Friend<DreamSpider>(t, "Spider", 0.24f, 0.18f, out var body);
            f.clips = Alive(body, K.M + "Enemies/Spider_Smol_&_Anims.fbx", 0.5f, 0f, false, "Spider_Idle", "Spider_Run", "Spider_Alert");
            f.hop = 0f;
            f.breath = 0.01f;
            f.growBy = 1.3f;
            Voice(f, new[] { "cute_laugh_2" }, new Vector2(1.6f, 1.8f));
            f.pickSounds = K.Clips("bubble_pop_1");
            var line = K.Child(f.transform, "Thread").AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.widthMultiplier = 0.008f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.sharedMaterial = LineMat;
            line.enabled = false;
            f.thread = line;
            // A bow, so everybody sees it's a friend.
            var bow = new D();
            foreach (int s in new[] { -1, 1 }) bow.At(new Vector3(s * 0.045f, 0f, 0f), new Vector3(0f, 0f, s * 12f)).Ball(Vector3.zero, new Vector3(0.045f, 0.032f, 0.02f), 7, 5, D.Red, 0.4f, 0.9f);
            bow.At(Vector3.zero).Ball(Vector3.zero, Vector3.one * 0.018f, 6, 5, D.White, 0.7f, 1f);
            K.Shape(body, "Bow", K.Save("Dream_Bow", bow), new Vector3(0f, 0.31f, 0.08f), new Vector3(-20f, 0f, 0f));
        }

        private static Material LineMat => K.Mat("Dream_Line_Mat", "Universal Render Pipeline/Unlit", m => m.SetColor("_BaseColor", new Color(0.92f, 0.93f, 1f)));

        /// <summary>The slime's look (the flying slime's model without its wings) under Body.</summary>
        private static void SlimeLook(DreamPaintSlime f, Transform body, float size, bool sleeper)
        {
            var look = K.Model(body, "Look", K.M + "Enemies/Flying_Slime.fbx", 0f);
            PrefabUtility.UnpackPrefabInstance(look.transform.GetChild(0).gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform Find(string n) => look.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == n);
            foreach (string wing in new[] { "Slime_Wing_L", "Slime_Wing_R" }) if (Find(wing) != null) Object.DestroyImmediate(Find(wing).gameObject);
            var own = K.Load<Material>("Assets/Materials/Flying_Slime/Flying_Slime_Mat.mat");
            var coat = new List<Renderer>();
            foreach (var r in look.GetComponentsInChildren<Renderer>(true))
            {
                bool skin = r.name == "Slime_Body";
                r.sharedMaterials = Enumerable.Repeat(skin ? PaintMat : own, r.sharedMaterials.Length).ToArray();
                if (skin) coat.Add(r);
            }
            var b = K.Bounds(look);
            float k = size / b.size.x;
            foreach (Transform x in look.transform) { x.localScale *= k; x.localPosition *= k; }
            K.Centre(look, true);
            f.coat = coat.ToArray();
            var eyes = K.Child(look.transform, "Eyes Open");
            foreach (string e in new[] { "Slime_Eye_L", "Slime_Eye_R" }) if (Find(e) != null) Find(e).SetParent(eyes.transform, true);
            f.openEyes = eyes;
            if (sleeper)
            {
                var shut = K.Shape(look.transform, "Eyes Shut", K.Save("Dream_Slime_Shut", FaceShape(size * 0.5f, true, false, 0.26f)), new Vector3(0f, size * 0.42f, 0f));
                f.shutEyes = shut;
            }
            f.splash = Splash(f.transform, "Splash", new Vector3(0f, size * 0.5f, 0f), 0.07f, 1.3f);
            f.paintSounds = K.Clips("Slime_Splat_Cartoon");
            var pot = body.gameObject.AddComponent<DreamPaintPot>();
            pot.paint = -1;
            pot.colour = f.colour;
            pot.hands = false;
            pot.reach = size * 0.5f + 0.07f;   // (anywhere on its skin)
            pot.top = K.Place(body, "Dip Here", new Vector3(0f, size * 0.42f, 0f));
            f.pot = pot;
        }

        private static void PaintSlime(Transform t)
        {
            // It lies in a small puddle of paint.
            var m = new D();
            m.Lathe(14, D.Lavender, 0.8f, 0.95f, new Vector2(0.5f, 0f), new Vector2(0.42f, 0.016f), new Vector2(0f, 0.018f));
            m.At(new Vector3(0.5f, 0f, 0.22f)).Lathe(9, D.Lavender, 0.8f, 0.95f, new Vector2(0.13f, 0f), new Vector2(0.09f, 0.012f), new Vector2(0f, 0.013f));
            K.Shape(t, "Puddle", K.Save("Dream_Slime_Puddle", m), new Vector3(0f, 0.002f, 0f));
            var f = Friend<DreamPaintSlime>(t, "Paint Slime", 0.22f, 0.18f, out var body);
            SlimeLook(f, body, 0.4f, false);
            f.hop = 0.12f;
            f.hopsASecond = 1.7f;
            f.walkSpeed = 0.65f;
            f.breath = 0.06f;
            f.growBy = 1.3f;
            Voice(f, new[] { "cute_laugh" }, new Vector2(0.95f, 1.1f));
        }

        private static DreamFriend BossOn(GameObject go, string name, float high)
        {
            var f = FriendOn<DreamFriend>(go, name, high * 0.32f, high * 0.4f, out var body);
            f.clips = Alive(body, K.M + "Enemies/Pumpkin_Boss_Z.fbx", high, 0f, true, "idle_true", "move", "laugh_true");
            var crown = new D();
            crown.Lathe(10, D.Gold, 0.6f, 0.8f, new Vector2(0.2f, 0f), new Vector2(0.21f, 0.12f), new Vector2(0.18f, 0.12f), new Vector2(0.17f, 0f));
            for (int i = 0; i < 5; i++) crown.At(Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.11f, 0.195f)).Lathe(4, D.Gold, 0.7f, 1f, new Vector2(0.06f, 0f), new Vector2(0f, 0.13f));
            var top = body.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "HeadTop");
            if (top != null)
            {
                var c = K.Shape(body, "Crown", K.Save("Dream_Crown", crown));
                c.transform.localScale = Vector3.one * high * 0.42f;
                c.transform.position = top.position + Vector3.up * high * 0.012f;
                c.transform.SetParent(top, true);
            }
            f.hop = 0f;
            f.breath = 0.01f;
            f.growBy = 1.6f;
            f.smellsFood = 5f;
            f.walkSpeed = 0.7f;
            f.headClear = 0.65f;
            Voice(f, new[] { "pumpkin_laugh_1", "pumpkin_laugh_3" }, new Vector2(1.5f, 1.7f));
            f.bigSounds = new[] { K.Own("Tiny_Roar") };
            return f;
        }

        private static void BabyBoss(Transform t)
        {
            Bed(t, 0.8f);
            BossOn(K.Child(t, "Baby Pumpkin Boss"), "Baby Pumpkin Boss", 0.62f);
        }

        private static void Boxer(Transform t)
        {
            var mat = new D();
            mat.Lathe(20, D.Red, 0.55f, 0.75f, new Vector2(0.95f, 0f), new Vector2(0.92f, 0.018f), new Vector2(0.8f, 0.018f));
            mat.Lathe(20, D.White, 0.85f, 0.85f, new Vector2(0.8f, 0.018f), new Vector2(0.72f, 0.0185f));
            mat.Lathe(20, D.Slate, 0.75f, 0.75f, new Vector2(0.72f, 0.0185f), new Vector2(0f, 0.019f));
            K.Shape(t, "Mat", K.Save("Dream_Boxing_Mat", mat));
            var f = Friend<DreamBoxer>(t, "Pumpkin Boxer", 0.28f, 0.5f, out var body);
            float y = 0f;
            float[] wide = { 0.5f, 0.4f, 0.36f };
            for (int i = 0; i < 3; i++)
            {
                var p = K.Centre(K.Model(body, "Pumpkin " + (i + 1), K.M + "Bedroom_Stuffs/pumpkin_1.fbx", wide[i], new Vector3(0f, y, 0f), new Vector3(0f, i * 50f, 0f)), true);
                float h = K.Bounds(p).size.y;
                if (i == 2)
                {
                    K.Shape(body, "Face", K.Save("Dream_Boxer_Face", FaceShape(0.18f, false, true, 0.18f)), new Vector3(0f, y + h * 0.42f, 0f));
                    // A headband.
                    K.Shape(body, "Headband", K.Save("Dream_Headband", new D().At(Vector3.zero, new Vector3(90f, 0f, 0f)).Ring(Vector3.zero, 0.166f, 0.018f, 14, 5, D.Red, 0.5f, 0.85f)), new Vector3(0f, y + h * 0.66f, 0f), new Vector3(-6f, 0f, 0f));
                }
                y += h * 0.74f;
            }
            var glove = K.Load<Material>("Assets/Materials/Sparring/Pumpkin_Man_Boxing_Glove_Mat.mat");
            for (int i = 0; i < 2; i++)
            {
                var g = K.Model(f.transform, i == 0 ? "Glove Left" : "Glove Right", K.M + "Gloves/Gloves.fbx", 0f, default, default, false, glove);
                PrefabUtility.UnpackPrefabInstance(g.transform.GetChild(0).gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var x in g.GetComponentsInChildren<Transform>(true).Where(x => x.name == (i == 0 ? "Glove_R" : "Glove_L")).ToArray()) Object.DestroyImmediate(x.gameObject);
                var b = K.Bounds(g);
                foreach (Transform x in g.transform) x.localScale *= 0.24f / Mathf.Max(b.size.x, b.size.y, b.size.z);
                K.Centre(g, false);
                f.gloves[i] = g.transform;
                g.transform.localPosition = new Vector3(i == 0 ? -0.34f : 0.34f, 0.5f, 0.16f);
            }
            f.hop = 0.04f;
            f.walkSpeed = 0.9f;
            f.turnSpeed = 200f;
            f.headClear = 0.6f;
            f.growBy = 1.2f;
            Voice(f, new[] { "cute_laugh", "cute_laugh_2" }, new Vector2(0.85f, 1f));
            f.tapSounds = K.Clips("glove_fwump");
            f.bumpSounds = K.Clips("fist_bump_punch");
        }

        private static void Ghost(Transform t)
        {
            // Tied to a stone at home.
            var m = new D();
            m.Ball(new Vector3(0f, 0.08f, 0f), new Vector3(0.17f, 0.12f, 0.15f), 8, 5, D.Stone, 0.3f, 0.85f).Roughen(0.012f, 8);
            m.At(new Vector3(0f, 0.12f, 0f), new Vector3(90f, 0f, 0f)).Ring(Vector3.zero, 0.13f, 0.014f, 12, 5, D.Lavender);
            K.Shape(t, "Stone", K.Save("Dream_Ghost_Stone", m), new Vector3(0.35f, 0f, 0f));
            var f = Friend<DreamGhost>(t, "Ghost Balloon", 0.24f, 0.32f, out var body);
            K.Centre(K.Model(body, "Look", K.M + "PlayGround/Ghost_Balloon_2.fbx", 0.85f), false);
            // (Its middle = the balloon, over the string.)
            body.localPosition = new Vector3(0f, 0.16f, 0f);
            f.eats = false;
            f.hop = 0f;
            f.breath = 0.04f;
            f.headClear = 0.7f;
            Voice(f, new[] { "cute_laugh" }, new Vector2(1.7f, 1.9f));
            f.byeSounds = K.Clips("cute_laugh_2");
        }

        private static GameObject BellShape(Transform t, string name, Vector3 at, float size)
        {
            // Hangs down from its origin.
            var m = new D();
            m.At(Vector3.zero, default, size).Lathe(12, D.Gold, 0.4f, 0.95f, new Vector2(0f, -0.98f), new Vector2(0.44f, -0.98f), new Vector2(0.5f, -1f), new Vector2(0.4f, -0.8f), new Vector2(0.32f, -0.45f), new Vector2(0.24f, -0.2f), new Vector2(0f, -0.1f));
            m.Ball(new Vector3(0f, -1.03f, 0f), Vector3.one * 0.1f, 8, 5, D.Brown, 0.5f, 0.8f);
            m.At(new Vector3(0f, -0.06f * size, 0f)).Ring(Vector3.zero, 0.07f * size, 0.022f * size, 8, 5, D.Gold);
            var pivot = K.Child(t, name, at);
            K.Shape(pivot.transform, "Look", K.Save("Dream_Bell_" + Mathf.RoundToInt(size * 100f), m));
            return pivot;
        }

        private static void Bell(Transform t)
        {
            var post = new D();
            post.Stick(Vector3.zero, new Vector3(0f, 1.62f, 0f), 0.065f, 0.045f, 7, D.Brown);
            post.Stick(new Vector3(0f, 1.52f, 0f), new Vector3(0f, 1.52f, -0.34f), 0.04f, 0.03f, 6, D.Brown);
            post.Stick(new Vector3(0f, 1.3f, 0f), new Vector3(0f, 1.5f, -0.2f), 0.022f, 0.022f, 5, D.Brown);
            // A heart and a house on a small board: "friends, home".
            post.Box(new Vector3(0f, 0.98f, -0.06f), new Vector3(0.42f, 0.26f, 0.03f), D.Wood, 0.9f, 0.55f);
            post.At(new Vector3(-0.1f, 0.97f, -0.083f)).Plate(new Vector2[] { new(0f, -0.06f), new(-0.058f, 0.01f), new(-0.05f, 0.045f), new(-0.024f, 0.052f), new(0f, 0.03f), new(0.024f, 0.052f), new(0.05f, 0.045f), new(0.058f, 0.01f) }, 0.012f, D.GlowRed, 0.8f);
            post.At(new Vector3(0.1f, 0.955f, -0.083f)).Box(Vector3.zero, new Vector3(0.08f, 0.07f, 0.012f), D.White, 0.9f, 0.7f);
            post.At(new Vector3(0.1f, 1.012f, -0.083f)).Plate(new Vector2[] { new(-0.065f, -0.02f), new(0f, 0.04f), new(0.065f, -0.02f) }, 0.014f, D.Red, 0.9f);
            K.Solid(K.Shape(t, "Post", K.Save("Dream_Bell_Post", post)), 14);
            var bell = BellShape(t, "Bell", new Vector3(0f, 1.49f, -0.3f), 0.26f);
            var touchAt = K.Child(t, "Bell Touch", new Vector3(0f, 1.33f, -0.3f));
            var touch = K.Touch(touchAt, 0.2f, 0.2f, "Clear,_resonant_bell_1");
            touch.volume = 0.5f;
            touch.rest = 1f;
            var b = touchAt.AddComponent<DreamBell>();
            b.swings = bell.transform;
            t.gameObject.AddComponent<DreamBlock>().radius = 0.3f;
        }

        private static DreamFriend RoachOn(GameObject go, string name, float size, int flag)
        {
            var f = FriendOn<DreamFriend>(go, name, size * 0.42f, size * 0.32f, out var body);
            f.clips = Alive(body, K.M + "Enemies/Cockroach_Smol_&_Anims.fbx", size, 0f, false, "Cockroach_Idle", "Cockroach_Run", "Cockroach_Alert", "Cockroach_Smol_2", "Cockroach_Smol_3");
            f.hop = 0f;
            f.breath = 0.01f;
            f.turnSpeed = 420f;
            f.growBy = 1.35f;
            f.smellsFood = 2.2f;
            Voice(f, new[] { "cute_laugh_2" }, new Vector2(1.9f, 2.1f));
            f.volume = 0.45f;
            if (flag >= 0)
            {
                var m = new D();
                m.Stick(Vector3.zero, new Vector3(0f, 0.17f, -0.02f), 0.005f, 0.004f, 4, D.White);
                m.At(new Vector3(0f, 0.14f, -0.018f), new Vector3(0f, 90f, 0f)).Plate(new Vector2[] { new(0f, 0.035f), new(0.085f, 0.004f), new(0f, -0.028f) }, 0.006f, flag, 0.3f);
                K.Shape(body, "Flag", K.Save("Dream_Roach_Flag_" + flag, m), new Vector3(0f, size * 0.5f, -size * 0.25f));
            }
            return f;
        }

        private static void Race(Transform t)
        {
            const float length = 4.2f, apart = 0.42f;
            var m = new D();
            m.Box(new Vector3(-length * 0.5f - 0.05f, 0f, 0f), new Vector3(length + 0.9f, 0.024f, apart * 4f + 0.1f), D.Slate, 0.75f, 0.4f);
            for (int i = 0; i <= 4; i++) m.Box(new Vector3(-length * 0.5f - 0.05f, 0.013f, (i - 2f) * apart), new Vector3(length + 0.9f, 0.006f, 0.02f), D.Lavender, 0.9f, 0.7f);
            m.Box(new Vector3(-0.2f, 0.014f, 0f), new Vector3(0.05f, 0.006f, apart * 4f), D.Red, 0.8f, 0.7f);
            for (int i = 0; i < 16; i++)
                for (int k = 0; k < 2; k++)
                    m.Box(new Vector3(-length + (k - 0.5f) * 0.105f, 0.014f, (i - 7.5f) * apart * 0.25f), new Vector3(0.105f, 0.006f, apart * 0.25f), (i + k) % 2 == 0 ? D.Black : D.White, (i + k) % 2 == 0 ? 0.3f : 1f, 0.3f);
            // Two poles and a string of little flags over the finish.
            foreach (int s in new[] { -1, 1 }) m.Stick(new Vector3(-length, 0f, s * (apart * 2f + 0.12f)), new Vector3(-length, 0.95f, s * (apart * 2f + 0.12f)), 0.03f, 0.022f, 6, D.Brown);
            int[] col = { D.GlowRed, D.GlowYellow, D.GlowBlue, D.GlowGreen, D.GlowPurple, D.GlowOrange, D.GlowRed };
            for (int i = 0; i < 7; i++)
            {
                float k = (i + 0.5f) / 7f, z = Mathf.Lerp(-apart * 2f - 0.1f, apart * 2f + 0.1f, k), y = 0.93f - 0.14f * Mathf.Sin(k * Mathf.PI);
                m.At(new Vector3(-length, y, z), new Vector3(0f, 90f, 0f)).Plate(new Vector2[] { new(-0.09f, 0.03f), new(0.09f, 0.03f), new(0f, -0.13f) }, 0.006f, col[i], 0.3f);
                m.At(Vector3.zero);
            }
            K.Shape(t, "Track", K.Save("Dream_Race_Track", m), new Vector3(0f, 0.004f, 0f));

            var r = t.gameObject.AddComponent<DreamRace>();
            r.length = length - 0.45f;
            r.lanes = new Transform[4];
            for (int i = 0; i < 4; i++) r.lanes[i] = K.Place(t, "Lane " + (i + 1), new Vector3(-0.45f + 0.13f, 0f, (i - 1.5f) * apart), new Vector3(0f, -90f, 0f));
            int[] flags = { D.GlowRed, D.GlowBlue, D.GlowYellow };
            r.racers = new List<DreamFriend>();
            for (int i = 0; i < 3; i++)
            {
                var f = RoachOn(K.Child(t, "Cockroach " + (i + 1), new Vector3(0.75f, 0f, (i - 1f) * 0.5f)), "Cockroach " + (i + 1), 0.34f, flags[i]);
                f.transform.localEulerAngles = new Vector3(0f, -90f, 0f);
                r.racers.Add(f);
            }
            // The start bell on a low post, a chequered flag beside it.
            var post = new D();
            post.Stick(Vector3.zero, new Vector3(0f, 1.12f, 0f), 0.05f, 0.036f, 7, D.Brown);
            post.Stick(new Vector3(0f, 1.1f, 0f), new Vector3(0f, 1.1f, -0.16f), 0.026f, 0.022f, 5, D.Brown);
            post.Stick(new Vector3(0.02f, 1f, 0.02f), new Vector3(0.16f, 1.52f, 0.02f), 0.012f, 0.01f, 5, D.White);
            for (int x = 0; x < 4; x++) for (int y = 0; y < 3; y++) post.At(new Vector3(0.18f + x * 0.055f, 1.35f + y * 0.055f, 0.02f)).Box(Vector3.zero, new Vector3(0.055f, 0.055f, 0.008f), (x + y) % 2 == 0 ? D.Black : D.White, (x + y) % 2 == 0 ? 0.3f : 1f, 0.3f);
            var postGo = K.Shape(t, "Start Post", K.Save("Dream_Race_Post", post), new Vector3(0.1f, 0f, -1.12f));
            K.Solid(postGo, 14);
            postGo.AddComponent<DreamBlock>().radius = 0.2f;
            var bell = BellShape(postGo.transform, "Race Bell", new Vector3(0f, 1.08f, -0.14f), 0.16f);
            var touchAt = K.Child(postGo.transform, "Race Bell Touch", new Vector3(0f, 0.98f, -0.14f));
            var touch = K.Touch(touchAt, 0.17f, 0.16f);
            touch.sounds = new[] { K.Own("Bell_Ding") };
            touch.rest = 1f;
            var b = touchAt.AddComponent<DreamBell>();
            b.swings = bell.transform;
            b.onlyRings = true;
            r.bell = touch;
            r.readySounds = new[] { K.Own("Reel_Click") };
            r.goSounds = new[] { K.Own("Bell_Ding") };
            r.cheers = K.Clips("KO cheer_1", "KO cheer_2");
            r.winEffect = MakeHappy();
            K.Lamp(t, "Garden Light", new Vector3(-2.4f, 2.6f, -2.6f), new Color(1f, 0.82f, 0.6f), 4f, 7.5f);
        }
    }
}
