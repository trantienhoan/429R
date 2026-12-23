using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using D = Game.Dreamland.EditorTools.DreamMesh;
using K = Game.Dreamland.EditorTools.DreamKit;

namespace Game.Dreamland.EditorTools
{
    // The firework workshop, in the north-east.
    public static partial class DreamBuild
    {
        static partial void StillMoreStations()
        {
            Stations.Add(new("Firework Workshop", 9.7f, 5.9f, 58f, Workshop));
            LastStations();
        }

        static partial void LastStations();

        private static readonly Quaternion InTheFist = new(0.13040188f, -0.005693471f, -0.043246232f, -0.9905012f);

        private static D FlameShape(D m, float size)
        {
            m.Lathe(6, D.GlowOrange, 0.35f, 0.9f, new Vector2(0.2f * size, 0f), new Vector2(0.34f * size, 0.3f * size), new Vector2(0.2f * size, 0.7f * size), new Vector2(0f, 1.15f * size));
            return m.Lathe(6, D.GlowYellow, 0.6f, 1f, new Vector2(0.35f * size, 0.1f * size), new Vector2(0.36f * size, 0.28f * size), new Vector2(0f, 0.6f * size));
        }

        /// <summary>A burst cap, its foot at the origin.</summary>
        private static D CapShape(int i)
        {
            var m = new D();
            m.Stick(new Vector3(0f, -0.012f, 0f), new Vector3(0f, 0.02f, 0f), 0.013f, 0.01f, 6, D.Brown);
            switch (i)
            {
                case 0: m.At(new Vector3(0f, 0.06f, 0f)).Plate(D.Star(5, 0.058f, 0.027f), 0.026f, D.Gold, 0.95f); break;
                case 1: m.At(new Vector3(0f, 0.062f, 0f)).Ring(Vector3.zero, 0.04f, 0.012f, 14, 6, D.GlowBlue, 0.05f, 0.5f); break;
                default: m.PumpkinShape(new Vector3(0f, 0.052f, 0f), 0.044f); break;
            }
            return m;
        }

        private static GameObject Cap(int i, string name, DreamBurstShape shape) => K.Toy(name, go => K.Shape(go.transform, "Look", K.Save("Dream_Cap_" + (i + 1), CapShape(i)), new Vector3(0f, -0.05f, 0f)), 0.12f, new[] { "bubble_pop_1" }, true, go =>
        {
            var c = go.AddComponent<DreamRocketCap>();
            c.shape = shape;
            c.snapSounds = K.Clips("wood_get_hit_1");
        });

        private static GameObject Rocket() => K.Toy("Dream_Rocket", go =>
        {
            var m = new D();
            m.Lathe(10, D.Cream, 0.55f, 0.95f, new Vector2(0f, -0.15f), new Vector2(0.036f, -0.15f), new Vector2(0.036f, 0.01f));
            m.Lathe(10, D.Cream, 0.95f, 1f, new Vector2(0.036f, 0.045f), new Vector2(0.036f, 0.06f));
            m.Lathe(10, D.Red, 0.6f, 0.8f, new Vector2(0.038f, -0.15f), new Vector2(0.038f, -0.132f));
            m.Lathe(10, D.Red, 0.8f, 0.9f, new Vector2(0.038f, 0.0f), new Vector2(0.038f, 0.012f));
            m.Lathe(10, D.Red, 0.8f, 0.9f, new Vector2(0.038f, 0.043f), new Vector2(0.038f, 0.055f));
            for (int i = 0; i < 4; i++) m.At(Vector3.zero, new Vector3(0f, i * 90f + 45f, 0f)).Plate(new Vector2[] { new(0.034f, -0.07f), new(0.07f, -0.125f), new(0.072f, -0.168f), new(0.034f, -0.145f) }, 0.007f, D.Red, 0.75f);
            K.Shape(go.transform, "Look", K.Save("Dream_Rocket_Body", m));
            K.Shape(go.transform, "Paint Tip", K.Save("Dream_Rocket_Tip", new D().Lathe(10, D.White, 0.8f, 1f, new Vector2(0.041f, 0.058f), new Vector2(0.036f, 0.09f), new Vector2(0.02f, 0.125f), new Vector2(0f, 0.142f))), default, default, PaintMat);
            K.Shape(go.transform, "Paint Band", K.Save("Dream_Rocket_Band", new D().Lathe(10, D.White, 0.85f, 1f, new Vector2(0.0365f, 0.01f), new Vector2(0.0365f, 0.046f))), default, default, PaintMat);
            for (int i = 0; i < 3; i++) K.Shape(go.transform, "Cap " + (i + 1), K.Save("Dream_Cap_" + (i + 1), CapShape(i)), new Vector3(0f, 0.142f, 0f)).SetActive(false);
            var f = K.Shape(go.transform, "Fuse", K.Save("Dream_Fuse", new D().Stick(Vector3.zero, new Vector3(0f, 0.075f, 0f), 0.006f, 0.005f, 5, D.Stone).Ball(new Vector3(0f, 0.078f, 0f), Vector3.one * 0.009f, 6, 4, D.GlowOrange, 0.5f, 0.9f)), new Vector3(0f, -0.125f, -0.034f), new Vector3(-72f, 0f, 0f));
            K.Place(f.transform, "Fuse End", new Vector3(0f, 0.08f, 0f));
            K.Place(go.transform, "Nose", new Vector3(0f, 0.15f, 0f));
            var c = go.AddComponent<CapsuleCollider>();
            c.height = 0.32f;
            c.radius = 0.042f;
            c.center = new Vector3(0f, -0.005f, 0f);
        }, 0.25f, new[] { "wood_get_hit_1" }, false, go =>
        {
            K.HeldAt(go, new Vector3(0f, -0.07f, 0f), InTheFist);
            var r = go.AddComponent<DreamRocket>();
            Transform Find(string n) => go.GetComponentsInChildren<Transform>(true).First(x => x.name == n);
            r.bands = new[] { Find("Paint Tip").GetComponent<Renderer>(), Find("Paint Band").GetComponent<Renderer>() };
            r.caps = new[] { Find("Cap 1").gameObject, Find("Cap 2").gameObject, Find("Cap 3").gameObject };
            r.nose = Find("Nose");
            r.fuse = Find("Fuse End");
            r.fuseLook = Find("Fuse");
            r.fizz = new[] { K.Own("Fuse_Fizz") };
            r.whooshes = K.Clips("firework_launch");
        });

        /// <summary>The stick with a cloth end that catches fire in the campfire.</summary>
        private static GameObject Torch() => K.Toy("Dream_Torch", go =>
        {
            var m = new D();
            m.Stick(Vector3.zero, new Vector3(0f, 0.5f, 0f), 0.018f, 0.015f, 6, D.Bark, 0.4f, 0.75f);
            m.Ball(new Vector3(0f, 0.54f, 0f), new Vector3(0.036f, 0.05f, 0.036f), 8, 5, D.Stone, 0.3f, 0.8f);
            foreach (float y in new[] { 0.52f, 0.55f }) m.At(new Vector3(0f, y, 0f), new Vector3(90f, 0f, 14f)).Ring(Vector3.zero, 0.035f, 0.006f, 9, 4, D.Brown);
            K.Shape(go.transform, "Stick", K.Save("Dream_Torch", m));
            K.Shape(go.transform, "Flame", K.Save("Dream_Small_Flame", FlameShape(new D(), 0.14f)), new Vector3(0f, 0.55f, 0f)).SetActive(false);
            K.Place(go.transform, "Flame Point", new Vector3(0f, 0.58f, 0f));
            var c = go.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0f, 0.29f, 0f);
            c.height = 0.6f;
            c.radius = 0.034f;
        }, 0.3f, new[] { "wood_get_hit_1" }, false, go =>
        {
            K.HeldAt(go, new Vector3(0f, 0.1f, 0f), InTheFist);
            var toy = go.GetComponent<DreamToy>();
            toy.stillAtHome = true;
            toy.homeAfter = 60f;
            var f = go.AddComponent<DreamFlame>();
            f.point = go.transform.Find("Flame Point");
            f.flame = go.transform.Find("Flame").gameObject;
            f.catchSounds = new[] { K.Own("Sizzle") };
        });

        private static GameObject HandLantern() => K.Toy("Dream_Hand_Lantern", go =>
        {
            var m = new D();
            m.Lathe(6, D.Night, 0.6f, 0.9f, new Vector2(0f, -0.09f), new Vector2(0.062f, -0.09f), new Vector2(0.066f, -0.07f), new Vector2(0f, -0.068f));
            m.Lathe(6, D.Night, 0.6f, 0.9f, new Vector2(0.066f, 0.05f), new Vector2(0.07f, 0.062f), new Vector2(0.028f, 0.1f), new Vector2(0f, 0.104f));
            for (int i = 0; i < 6; i++) { var a = Quaternion.Euler(0f, i * 60f + 30f, 0f) * new Vector3(0f, 0f, 0.056f); m.Stick(a + Vector3.up * -0.07f, a + Vector3.up * 0.055f, 0.005f, 0.005f, 4, D.Night, 0.5f, 0.8f); }
            m.At(new Vector3(0f, 0.125f, 0f)).Ring(Vector3.zero, 0.03f, 0.006f, 10, 4, D.Gold);
            K.Shape(go.transform, "Look", K.Save("Dream_Hand_Lantern", m));
            K.Shape(go.transform, "Flame", K.Save("Dream_Lantern_Flame", FlameShape(new D(), 0.085f)), new Vector3(0f, -0.055f, 0f));
        }, 0.35f, new[] { "glass_get_hit_1" }, true, go =>
        {
            var toy = go.GetComponent<DreamToy>();
            toy.stillAtHome = true;
            toy.homeAfter = 15f;
            var f = go.AddComponent<DreamFlame>();
            f.always = true;
            f.flame = go.transform.Find("Flame").gameObject;
        });

        private static void Workshop(Transform t)
        {
            // The bench: rockets on the left, caps on the right, six small pots behind.
            var bench = Table(t, "Workbench", new Vector3(-0.35f, 0f, 0f), 1.5f, 0.66f);
            bench.GetComponentsInChildren<DreamBlock>().ToList().ForEach(b => b.radius = 0.42f);
            var tb = bench.transform;
            for (int i = 0; i < 6; i++)
            {
                var pot = Pot(tb, i, new Vector3((i - 2.5f) * 0.235f, 0.74f, 0.19f), 0.2f, true);
                pot.name = "Rocket Paint " + (i + 1);
                pot.reach = 0.14f;
            }
            var rack = new D();
            rack.Box(new Vector3(-0.38f, 0.765f, -0.13f), new Vector3(0.62f, 0.05f, 0.17f), D.Brown, 0.9f, 0.5f);
            rack.Box(new Vector3(0.36f, 0.752f, -0.13f), new Vector3(0.62f, 0.024f, 0.26f), D.DarkWood, 0.95f, 0.5f);
            K.Shape(tb, "Rack", K.Save("Dream_Rocket_Rack", rack));
            var at = new List<Transform>();
            for (int i = 0; i < 4; i++) at.Add(K.Place(tb, "Rocket Place " + (i + 1), new Vector3(-0.605f + i * 0.15f, 0.96f, -0.13f)));
            var rockets = K.Child(tb, "Rockets").AddComponent<DreamSupply>();
            rockets.things = new[] { Rocket() };
            rockets.places = at.ToArray();
            rockets.most = 10;
            rockets.refillSeconds = 1.5f;
            rockets.takenAt = 0.12f;
            rockets.popSounds = K.Clips("bubble_pop_1");
            var capAt = new List<Transform>();
            for (int i = 0; i < 6; i++) capAt.Add(K.Place(tb, "Cap Place " + (i + 1), new Vector3(0.16f + (i % 3) * 0.2f, 0.82f, i < 3 ? -0.19f : -0.07f)));
            var caps = K.Child(tb, "Caps").AddComponent<DreamSupply>();
            var kinds = new[] { Cap(0, "Dream_Cap_Star", DreamBurstShape.Star), Cap(1, "Dream_Cap_Ring", DreamBurstShape.Ring), Cap(2, "Dream_Cap_Pumpkin", DreamBurstShape.Pumpkin) };
            caps.things = kinds.Concat(kinds).ToArray();
            caps.places = capAt.ToArray();
            caps.most = 12;
            caps.refillSeconds = 1.5f;
            caps.takenAt = 0.1f;
            caps.popSounds = K.Clips("bubble_pop_1");

            // The launch stand, a step to the right.
            var s = new D();
            s.Box(new Vector3(0f, 0.6f, 0f), new Vector3(0.95f, 0.07f, 0.34f), D.Slate, 0.95f, 0.5f);
            foreach (float x in new[] { -0.38f, 0.38f }) { s.Stick(new Vector3(x * 1.15f, 0f, -0.14f), new Vector3(x, 0.57f, 0f), 0.04f, 0.035f, 6, D.Brown); s.Stick(new Vector3(x * 1.15f, 0f, 0.16f), new Vector3(x, 0.57f, 0f), 0.04f, 0.035f, 6, D.Brown); }
            for (int i = 0; i < 3; i++)
            {
                s.At(new Vector3((i - 1) * 0.3f, 0.635f, 0f)).Lathe(10, D.Gold, 0.5f, 0.9f, new Vector2(0.062f, 0f), new Vector2(0.056f, 0.022f), new Vector2(0.044f, 0.022f), new Vector2(0.044f, 0.004f), new Vector2(0f, 0.004f));
                s.Stick(new Vector3(0f, 0f, 0.075f), new Vector3(0f, 0.22f, 0.075f), 0.008f, 0.007f, 5, D.Gold);
                s.At(new Vector3((i - 1) * 0.3f, 0.855f, 0.052f), new Vector3(90f, 0f, 0f)).Ring(Vector3.zero, 0.022f, 0.005f, 8, 4, D.Gold);
            }
            var standGo = K.Shape(t, "Launch Stand", K.Save("Dream_Launch_Stand", s), new Vector3(1.2f, 0f, -0.12f), new Vector3(0f, 24f, 0f));
            standGo.layer = 14;
            var box = standGo.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.32f, 0f);
            box.size = new Vector3(0.95f, 0.62f, 0.34f);
            standGo.AddComponent<DreamBlock>().radius = 0.55f;
            var stand = standGo.AddComponent<DreamRocketStand>();
            stand.places = Enumerable.Range(0, 3).Select(i => K.Place(standGo.transform, "Dock " + (i + 1), new Vector3((i - 1) * 0.3f, 0.81f, 0f))).ToArray();
            stand.dockSounds = K.Clips("wood_get_hit_2");

            // The buttons and the lantern's hook on a post beside it.
            var post = new D();
            post.Stick(Vector3.zero, new Vector3(0f, 1.42f, 0f), 0.045f, 0.035f, 7, D.Brown);
            post.Stick(new Vector3(0f, 1.36f, 0f), new Vector3(0f, 1.36f, -0.2f), 0.02f, 0.016f, 5, D.Brown);
            post.At(new Vector3(0f, 0.98f, -0.05f), new Vector3(18f, 0f, 0f)).Box(Vector3.zero, new Vector3(0.36f, 0.2f, 0.04f), D.Wood, 0.95f, 0.55f);
            var postGo = K.Shape(t, "Button Post", K.Save("Dream_Rocket_Post", post), new Vector3(1.88f, 0f, -0.45f), new Vector3(0f, 50f, 0f));
            K.Solid(postGo, 14);
            postGo.AddComponent<DreamBlock>().radius = 0.2f;
            void RocketIcon(D m) { m.Plate(new Vector2[] { new(0f, 0.045f), new(0.018f, 0.015f), new(0.018f, -0.018f), new(0.034f, -0.038f), new(-0.034f, -0.038f), new(-0.018f, -0.018f), new(-0.018f, 0.015f) }, 0.008f, D.White, 1f); }
            void MoonIcon(D m)
            {
                var p = new List<Vector2>();
                for (int i = 0; i <= 8; i++) { float a = (60f + i * 30f) * Mathf.Deg2Rad; p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.034f); }
                for (int i = 0; i < 8; i++)
                {
                    // The crescent as a row of small plates (it isn't convex).
                    Vector2 a = p[i], b = p[i + 1], c = b * 0.62f + new Vector2(0.012f, 0f), d = a * 0.62f + new Vector2(0.012f, 0f);
                    m.Plate(new[] { d, c, b, a }, 0.008f, D.GlowYellow, 0.8f);
                }
            }
            stand.button = RoundButton(postGo.transform, "Launch All", new Vector3(-0.09f, 0.98f, -0.076f), new Vector3(18f, 0f, 0f), 0.062f, D.Red, RocketIcon, "bubble_pop_1");
            var calm = RoundButton(postGo.transform, "Calm Fireworks", new Vector3(0.09f, 0.98f, -0.076f), new Vector3(18f, 0f, 0f), 0.05f, D.Night, MoonIcon, "bubble_pop_1");
            var mark = K.Shape(postGo.transform, "Calm Mark", K.Save("Dream_Calm_Mark", new D().Ball(Vector3.zero, Vector3.one * 0.013f, 7, 5, D.GlowYellow, 0.8f, 1f)), new Vector3(0.15f, 1.045f, -0.095f));
            var lantern = HandLantern();
            Put(postGo.transform, lantern, new Vector3(0f, 1.19f, -0.2f));

            // All the sparks of the island.
            var works = t.gameObject.AddComponent<DreamFireworks>();
            works.calmButton = calm;
            works.calmMark = mark;
            works.bangs = K.Clips("firework_bang_1", "firework_bang_2");
            var glow = K.Glow("Dream_Spark_Mat", Color.white, K.SoftDot());
            works.sparks = Particles(t, "Sparks", glow, 620);
            works.trail = Particles(t, "Rocket Trail", glow, 320);
            foreach (var ps in new[] { works.sparks, works.trail })
            {
                var main = ps.main;
                main.playOnAwake = true;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startSpeed = 0f;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                var e = ps.emission;
                e.enabled = false;
                var sh = ps.shape;
                sh.enabled = false;
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                bool burst = ps == works.sparks;
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, burst
                    ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.09f), new GradientAlphaKey(0.95f, 0.55f), new GradientAlphaKey(0f, 1f) }
                    : new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, burst ? 0.55f : 0.2f));
                if (!burst) continue;
                // Fast out, then it hangs there: DreamFireworks counts on this curve (its area is Slow).
                var v = ps.velocityOverLifetime;
                v.enabled = true;
                v.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f, -2f / 0.45f, -2f / 0.45f), new Keyframe(0.45f, 0f, 0f, 0f), new Keyframe(1f, 0f, 0f, 0f)));
            }
        }
    }
}
