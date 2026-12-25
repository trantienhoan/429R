using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using K = Game.Dreamland.EditorTools.DreamKit;
using D = Game.Dreamland.EditorTools.DreamMesh;

namespace Game.Dreamland.EditorTools
{
    // The homely half: the way in and out, fire, tree, cushions, gramophone, dial, lanterns, whale.
    public static partial class DreamBuild
    {
        // ------------------------------------------------------------------------------------------------ small shapes

        private static D Crescent(D m, float r, float thick, int column, float open = 0.42f)
        {
            // The outer round and a smaller one pushed aside; strips between them.
            const int n = 14;
            float z = thick * 0.5f;
            var c = new Vector2(r * open, 0f);
            float r2 = r * 0.82f;
            // Where the two rounds meet.
            float x = (r * r - r2 * r2 + c.x * c.x) / (2f * c.x), y = Mathf.Sqrt(Mathf.Max(0f, r * r - x * x));
            float a0 = Mathf.Atan2(y, x), b0 = Mathf.Atan2(y, x - c.x);
            Vector2 O(int i) { float a = Mathf.Lerp(a0, Mathf.PI * 2f - a0, i / (float)n); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
            Vector2 I(int i) { float a = Mathf.Lerp(b0, Mathf.PI * 2f - b0, i / (float)n); return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r2; }
            for (int i = 0; i < n; i++)
            {
                Vector3 oa = O(i), ob = O(i + 1), ia = I(i), ib = I(i + 1);
                Vector3 f = Vector3.back * z, b = Vector3.forward * z;
                m.Quad(ia + f, ib + f, ob + f, oa + f, column, 0.95f, 0.95f, 0.7f, 0.7f);
                m.Quad(oa + b, ob + b, ib + b, ia + b, column, 0.7f, 0.7f, 0.95f, 0.95f);
                m.Quad(oa + f, ob + f, ob + b, oa + b, column, 0.6f, 0.6f, 0.6f, 0.6f);
                m.Quad(ib + f, ia + f, ia + b, ib + b, column, 0.6f, 0.6f, 0.6f, 0.6f);
            }
            return m;
        }

        /// <summary>A little face on a round thing of radius R, looking along +Z.</summary>
        private static D FaceShape(float r, bool asleep, bool openMouth, float eyeSize = 0.17f)
        {
            var m = new D();
            foreach (int s in new[] { -1, 1 })
            {
                var dir = new Vector3(s * 0.36f, 0.16f, 1f).normalized;
                var at = Vector3.Scale(dir, new Vector3(r, r * 0.8f, r)) * 0.98f;
                float e = r * eyeSize;
                if (asleep)
                {
                    m.At(Matrix4x4.TRS(at, Quaternion.LookRotation(dir), Vector3.one));
                    m.Ring(new Vector3(0f, e * 0.5f, 0f), e, e * 0.22f, 7, 4, D.Night, 0.2f, 0.6f, 200f, 340f);
                }
                else
                {
                    m.At(Matrix4x4.TRS(at, Quaternion.LookRotation(dir), Vector3.one));
                    m.Ball(Vector3.zero, new Vector3(e * 0.8f, e * 1.1f, e * 0.35f), 8, 6, D.Black, 0.2f, 0.7f);
                    m.Ball(new Vector3(-e * 0.25f, e * 0.45f, e * 0.3f), Vector3.one * (e * 0.28f), 6, 4, D.White, 0.9f, 1f);
                }
                // Rosy cheeks.
                var cheek = new Vector3(s * 0.62f, -0.1f, 1f).normalized;
                m.At(Matrix4x4.TRS(Vector3.Scale(cheek, new Vector3(r, r * 0.8f, r)) * 0.97f, Quaternion.LookRotation(cheek), Vector3.one));
                m.Ball(Vector3.zero, new Vector3(e * 0.6f, e * 0.35f, e * 0.12f), 7, 4, D.GlowRed, 0.5f, 0.6f);
            }
            var mouth = new Vector3(0f, -0.2f, 1f).normalized;
            m.At(Matrix4x4.TRS(Vector3.Scale(mouth, new Vector3(r, r * 0.8f, r)) * 0.985f, Quaternion.LookRotation(mouth), Vector3.one));
            if (openMouth)
            {
                var grin = new Vector2[10];
                for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 8f; grin[i] = new Vector2(-Mathf.Cos(a) * r * 0.2f, r * 0.05f - Mathf.Sin(a) * r * 0.17f); }
                grin[9] = new Vector2(0f, r * 0.035f);
                System.Array.Reverse(grin);
                m.Plate(grin, r * 0.05f, D.Night, 0.3f);
                m.Ball(new Vector3(0f, -r * 0.065f, r * 0.015f), new Vector3(r * 0.09f, r * 0.04f, r * 0.03f), 7, 4, D.Red, 0.6f, 0.95f);
            }
            else m.Ring(new Vector3(0f, r * 0.06f, 0f), r * 0.12f, r * 0.03f, 7, 4, D.Night, 0.2f, 0.6f, 205f, 335f);
            return m;
        }

        private static GameObject Charm(Transform parent, Vector3 at, string mesh)
        {
            var c = K.Shape(parent, "Moon Charm", K.Save(mesh, Crescent(new D(), 0.15f, 0.045f, D.GlowYellow).At(new Vector3(0.07f, 0f, 0f))
                .Plate(D.Star(5, 0.05f, 0.022f), 0.03f, D.GlowGold)), at);
            GlowDot(c.transform, 0.85f, new Color(1f, 0.85f, 0.45f, 0.4f));
            var touch = K.Touch(c, 0.2f, 0.24f, "A_gentle_miracle_sound_1");
            touch.volume = 0.6f;
            touch.rest = 1.5f;
            return c;
        }

        /// <summary>A soft glow that always faces the player.</summary>
        private static void GlowDot(Transform parent, float size, Color colour, Vector3 at = default)
        {
            var ps = Particles(parent, "Glow", K.Glow("Dream_Glow_Mat", Color.white, K.SoftDot()), 1, at);
            var main = ps.main;
            main.startLifetime = 100000f;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = colour;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.prewarm = true;
            main.loop = true;
            var e = ps.emission;
            e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var s = ps.shape;
            s.enabled = false;
            main.prewarm = false;
        }

        // ------------------------------------------------------------------------------------------------ in and out

        private static void Entrance(Transform t)
        {
            var e = t.gameObject.AddComponent<DreamEntrance>();
            // The bridge: a few planks over a little cloud, leading off the roof.
            var b = new D();
            for (int i = 0; i < 6; i++)
            {
                float z = -0.55f + i * 0.3f, y = 0.05f + 0.13f * Mathf.Sin((i + 0.5f) / 6f * Mathf.PI);
                b.At(new Vector3(0f, y, z), new Vector3(-Mathf.Cos((i + 0.5f) / 6f * Mathf.PI) * 18f, 0f, 0f)).Box(Vector3.zero, new Vector3(1.05f, 0.05f, 0.27f), D.Wood, 0.8f - 0.12f * (i % 2), 0.3f);
            }
            foreach (int s in new[] { -1, 1 })
            {
                b.At(Vector3.zero);
                b.Stick(new Vector3(s * 0.55f, 0f, -0.55f), new Vector3(s * 0.55f, 0.62f, -0.55f), 0.045f, 0.035f, 6, D.Brown);
                b.Stick(new Vector3(s * 0.55f, 0f, 0.95f), new Vector3(s * 0.55f, 0.62f, 0.95f), 0.045f, 0.035f, 6, D.Brown);
                b.Stick(new Vector3(s * 0.55f, 0.55f, -0.55f), new Vector3(s * 0.55f, 0.55f, 0.95f), 0.025f, 0.025f, 5, D.Lavender);
            }
            // The hook the moon hangs from.
            b.Stick(new Vector3(0.78f, 0f, -0.5f), new Vector3(0.78f, 1.5f, -0.5f), 0.05f, 0.035f, 6, D.Brown);
            b.Stick(new Vector3(0.78f, 1.48f, -0.5f), new Vector3(0.42f, 1.62f, -0.5f), 0.035f, 0.022f, 6, D.Brown);
            b.Stick(new Vector3(0.44f, 1.6f, -0.5f), new Vector3(0.44f, 1.31f, -0.5f), 0.006f, 0.006f, 4, D.Gold);
            K.Shape(t, "Bridge", K.Save("Dream_Entrance_Bridge", b));
            e.charm = Charm(t, new Vector3(0.44f, 1.14f, -0.5f), "Dream_Charm").GetComponent<DreamTouch>();

            // The sleeper beside it, curled up on a cushion in a nightcap.
            var spot = K.Child(t, "Sleeper", new Vector3(-0.98f, 0f, -0.35f), new Vector3(0f, 155f, 0f));
            K.Centre(K.Model(spot.transform, "Pumpkin", K.M + "Bedroom_Stuffs/pumpkin_1.fbx", 0.62f), true);
            K.Shape(spot.transform, "Face", K.Save("Dream_Sleeper_Face", FaceShape(0.31f, true, false)), new Vector3(0f, 0.25f, 0f));
            var cap = new D();
            cap.Lathe(9, D.Lavender, 0.4f, 0.95f, new Vector2(0.17f, 0f), new Vector2(0.14f, 0.08f), new Vector2(0.09f, 0.18f), new Vector2(0.04f, 0.26f), new Vector2(0f, 0.3f));
            cap.At(new Vector3(0f, 0.015f, 0f), new Vector3(90f, 0f, 0f)).Ring(Vector3.zero, 0.165f, 0.03f, 10, 5, D.White, 0.6f, 1f);
            cap.At(new Vector3(0f, 0.31f, 0f)).Ball(Vector3.zero, Vector3.one * 0.045f, 7, 5, D.White, 0.6f, 1f);
            K.Shape(spot.transform, "Nightcap", K.Save("Dream_Nightcap", cap), new Vector3(0.03f, 0.47f, -0.02f), new Vector3(-6f, 0f, -14f));
            e.sleeper = spot.transform;
            e.snores = new[] { K.Own("Tiny_Snore") };
            var z1 = Particles(spot.transform, "Zzz", K.Glow("Dream_Glow_Mat", Color.white, K.SoftDot()), 6, new Vector3(0f, 0.75f, 0.1f));
            {
                var main = z1.main;
                main.startLifetime = 2.6f;
                main.startSpeed = 0.18f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                main.startColor = new Color(0.8f, 0.8f, 1f, 0.7f);
                var em = z1.emission;
                em.rateOverTime = 1.1f;
                var sh = z1.shape;
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = 8f;
                sh.radius = 0.02f;
                sh.rotation = new Vector3(-90f, 0f, 0f);
            }
            var solid = spot.AddComponent<SphereCollider>();
            solid.center = new Vector3(0f, 0.28f, 0f);
            solid.radius = 0.28f;
            K.Model(t, "Bed", K.M + "Bedroom_Stuffs/Bedroom_Bed_Pillow.fbx", 0.95f, new Vector3(-0.98f, 0.04f, -0.35f), new Vector3(0f, 65f, 0f));

            e.marker = K.Place(t, "Come Back Here", new Vector3(-0.1f, 0f, -1.75f), new Vector3(0f, 180f, 0f));
        }

        private static void Arch(Transform t)
        {
            var arch = Nested(t, K.P + "Bowling/Kit/SlimeBowl_Kit_Pumpkin_Arch.prefab", Vector3.zero);
            arch.transform.localScale = Vector3.one * 0.86f;
            foreach (float x in new[] { -1.35f, 1.35f })
            {
                var c = K.Child(t, "Arch Foot", new Vector3(x, 0.8f, 0f)).AddComponent<CapsuleCollider>();
                c.radius = 0.25f;
                c.height = 1.7f;
                c.gameObject.layer = 14;
            }
            var way = t.gameObject.AddComponent<DreamWayOut>();
            var line = new D();
            line.Stick(new Vector3(0f, 2.35f, 0f), new Vector3(0f, 1.44f, 0f), 0.006f, 0.006f, 4, D.Gold);
            K.Shape(t, "Charm String", K.Save("Dream_Charm_String", line));
            way.charm = Charm(t, new Vector3(0f, 1.27f, 0f), "Dream_Charm").GetComponent<DreamTouch>();
            // A rooftop on a sign, for "home".
            var sign = new D();
            sign.Stick(new Vector3(0f, 0f, 0f), new Vector3(0f, 1.05f, 0f), 0.045f, 0.04f, 6, D.Brown);
            sign.Box(new Vector3(0f, 0.98f, -0.05f), new Vector3(0.52f, 0.4f, 0.05f), D.Wood, 0.85f, 0.45f);
            sign.At(new Vector3(0f, 0.93f, -0.09f)).Box(Vector3.zero, new Vector3(0.2f, 0.16f, 0.02f), D.White, 0.9f, 0.7f);
            sign.At(new Vector3(0f, 1.05f, -0.09f)).Plate(new Vector2[] { new(-0.15f, -0.04f), new(0f, 0.09f), new(0.15f, -0.04f) }, 0.024f, D.Red, 0.9f);
            sign.At(new Vector3(0f, 0.89f, -0.102f)).Box(Vector3.zero, new Vector3(0.06f, 0.09f, 0.01f), D.Brown, 0.7f, 0.5f);
            K.Shape(t, "Home Sign", K.Save("Dream_Home_Sign", sign), new Vector3(-1.95f, 0f, -0.35f), new Vector3(0f, -12f, 0f));
            var block = K.Child(t, "Keep Clear", new Vector3(0f, 0f, -0.9f)).AddComponent<DreamBlock>();
            block.radius = 1.7f;
        }

        // ------------------------------------------------------------------------------------------------ the first friend

        private static readonly (string file, string kind, Color colour)[] Sweets =
        {
            ("Candy_1", "candy", new Color(1f, 0.72f, 0.2f)), ("Candy_2", "candy", new Color(0.25f, 0.7f, 0.78f)),
            ("Candy_4", "candy", new Color(1f, 0.36f, 0.15f)), ("Candy_7", "candy", new Color(0.55f, 0.85f, 0.25f)),
            ("Candy_8", "candy", new Color(0.92f, 0.2f, 0.3f)),
        };

        private static GameObject Sweet(int i)
        {
            var (file, kind, colour) = Sweets[i];
            // The wrapped sweet (2026-12-24); its ball to hold stays the size it was with the old candies.
            int number = int.Parse(file.Substring(6));
            return K.Toy("Dream_" + file, go => K.Centre(K.Model(go.transform, "Look", Game.EditorTools.WrappedCandiesMenu.ModelPath(number), Game.EditorTools.WrappedCandiesMenu.DreamSize), false), 0.15f,
                new[] { "bubble_pop_1" }, true, go =>
                {
                    var f = go.AddComponent<DreamFood>();
                    f.kind = kind;
                    f.colour = colour;
                    go.GetComponent<DreamToy>().knockVolume = 0.12f;
                    go.GetComponent<SphereCollider>().radius = Game.EditorTools.WrappedCandiesMenu.DreamRadius;
                });
        }

        private static GameObject Happy() => K.Load<GameObject>(HappyPath);
        private static string HappyPath => K.Root + "/Prefabs/Dream_Happy.prefab";

        // Hearts of light: a small burst of stars, used by all friends.
        private static GameObject MakeHappy()
        {
            var was = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(HappyPath);
            if (was != null && !K.Fresh) return was;
            var go = new GameObject("Dream_Happy");
            var ps = Particles(go.transform, "Stars", K.Glow("Dream_Glow_Mat", Color.white, K.SoftDot()), 14);
            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.45f, 0.7f));
            main.gravityModifier = -0.05f;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var e = ps.emission;
            e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });
            var s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Hemisphere;
            s.radius = 0.1f;
            s.rotation = new Vector3(-90f, 0f, 0f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var made = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, HappyPath);
            Object.DestroyImmediate(go);
            return made;
        }

        private static void StumpShape(D m, float r, float h, int column = D.Bark)
        {
            m.Lathe(9, column, 0.35f, 0.75f, new Vector2(r * 1.25f, 0f), new Vector2(r * 1.02f, h * 0.18f), new Vector2(r, h));
            m.Lathe(9, D.Wood, 0.8f, 0.8f, new Vector2(r, h), new Vector2(r * 0.6f, h + 0.004f), new Vector2(0f, h + 0.004f));
        }

        private static void CandyStump(Transform t)
        {
            MakeHappy();
            var m = new D();
            StumpShape(m, 0.27f, 0.56f);
            var stump = K.Shape(t, "Stump", K.Save("Dream_Stump", m));
            K.Solid(stump, 14);
            K.Centre(K.Model(t, "Basket", K.M + "Bedroom_Stuffs/Candy_Basket.fbx", 0.44f, new Vector3(0f, 0.56f, 0f), new Vector3(0f, 20f, 0f)), true);
            var things = new List<GameObject>();
            for (int i = 0; i < Sweets.Length; i++) things.Add(Sweet(i));
            var spots = new List<Transform>();
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 10f;
                var at = i == 5 ? new Vector3(0f, 0.93f, 0f) : Quaternion.Euler(0f, i * 72f + 10f, 0f) * new Vector3(0f, 0.88f, 0.115f);
                spots.Add(K.Place(t, "Candy Place " + (i + 1), at, new Vector3(20f, a, 25f)));
            }
            var supply = t.gameObject.AddComponent<DreamSupply>();
            supply.things = things.ToArray();
            supply.places = spots.ToArray();
            supply.most = 14;
            supply.takenAt = 0.09f;
            supply.popSounds = K.Clips("bubble_pop_1");
            var b = t.gameObject.AddComponent<DreamBlock>();
            b.radius = 0.36f;
        }

        private static void Voice(DreamFriend f, string[] pet, Vector2 pitch)
        {
            f.petSounds = K.Clips(pet);
            f.eatSounds = K.Clips("om_nom_nom");
            f.hiccups = new[] { K.Own("Hiccup") };
            f.pitch = pitch;
            f.happyEffect = MakeHappy();
        }

        private static void TinyPumpkin(Transform t)
        {
            var body = K.Child(t, "Body");
            K.Centre(K.Model(body.transform, "Pumpkin", K.M + "Bedroom_Stuffs/pumpkin_1.fbx", 0.3f), true);
            K.Shape(body.transform, "Face", K.Save("Dream_Tiny_Face", FaceShape(0.15f, false, true, 0.2f)), new Vector3(0f, 0.125f, 0f));
            var f = t.gameObject.AddComponent<DreamFriend>();
            f.friendName = "Tiny Pumpkin";
            f.body = body.transform;
            f.radius = 0.17f;
            f.middle = 0.14f;
            f.growBy = 1.7f;
            f.smellsFood = 4f;
            f.walkSpeed = 0.8f;
            Voice(f, new[] { "cute_laugh", "cute_laugh_2" }, new Vector2(1.35f, 1.55f));
        }

        // ------------------------------------------------------------------------------------------------ fire, tree, seats

        private static void Campfire(Transform t)
        {
            var ring = new D();
            for (int i = 0; i < 11; i++)
            {
                float a = i * 360f / 11f;
                ring.At(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.08f, 0.62f), new Vector3(8f, a + 7f * (i % 3), 0f))
                    .Box(Vector3.zero, new Vector3(0.32f, 0.2f + 0.05f * (i % 2), 0.2f), i % 3 == 0 ? D.Rock : D.Stone, 0.8f, 0.25f, 0.25f);
            }
            K.Solid(K.Shape(t, "Stones", K.Save("Dream_Fire_Ring", ring)), 14);
            K.Model(t, "Logs", K.M + "PlayGround/Fire_Woods.fbx", 1f, new Vector3(0.05f, 0.05f, 0.03f));
            var flame = K.Load<GameObject>(K.P + "Light/Danger_Flame.prefab");
            if (flame != null)
            {
                var go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(flame, t);
                go.name = "Flame";
                go.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
                // A cosy fire: no black smoke (candy makes the coloured kind).
                foreach (var x in go.GetComponentsInChildren<Transform>(true)) if (x.name == "Smoke") x.gameObject.SetActive(false);
            }
            K.Lamp(t, "Fire Light", new Vector3(0f, 1.1f, 0f), new Color(1f, 0.6f, 0.28f), 5f, 7.5f);
            var b = t.gameObject.AddComponent<DreamBlock>();
            b.radius = 0.95f;
            FireExtras(t);
        }

        private static void Tree(Transform t)
        {
            var tree = Nested(t, K.P + "BallValley/Kit/BallValley_Kit_Tree_Jelly.prefab", Vector3.zero, 35f);
            tree.transform.localScale = Vector3.one * 1.45f;
            var c = K.Child(t, "Trunk", new Vector3(0f, 1.6f, 0f)).AddComponent<CapsuleCollider>();
            c.gameObject.layer = 14;
            c.radius = 0.5f;
            c.height = 3.4f;
            t.gameObject.AddComponent<DreamBlock>().radius = 1.1f;
            // Lanterns and stars hanging in it.
            (Vector3 at, float line)[] hang = { (new(1.7f, 3.5f, -1f), 1.1f), (new(-1.5f, 3.2f, -1.3f), 0.9f), (new(0.2f, 3.4f, -2f), 0.8f), (new(-0.4f, 3.7f, 1.9f), 1f), (new(2f, 3.6f, 0.9f), 0.7f) };
            var lines = new D();
            var stars = new D();
            // Tied to the leaves right over them; further in where there are none.
            Vector3 Tied(Vector3 at, float line, out float top)
            {
                for (int i = 0; i < 12; i++)
                {
                    top = LowestOver(t, tree, at.x, at.z, 3f);
                    if (top > 0f) { at.y = Mathf.Max(2.35f, top - line); return at; }
                    at.x *= 0.88f;
                    at.z *= 0.88f;
                }
                top = at.y + 1f;
                return at;
            }
            foreach (var (from, line) in hang)
            {
                var at = Tied(from, line, out float top);
                lines.At(Vector3.zero).Stick(new Vector3(at.x, top + 0.1f, at.z), at, 0.008f, 0.008f, 4, D.Gold);
                Nested(t, K.P + "Bowling/Kit/SlimeBowl_Kit_Lantern.prefab", at, at.x * 40f);
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + 15f, r = 1.7f + 0.5f * (i % 3), y = 2.75f + 0.35f * (i % 4);
                var at = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, y, r);
                at = Tied(at, 0.5f + 0.35f * (i % 4), out float top);
                lines.At(Vector3.zero).Stick(new Vector3(at.x, top + 0.1f, at.z), at, 0.006f, 0.006f, 3, D.Gold);
                stars.At(at, new Vector3(0f, a * 2f, 0f)).Plate(D.Star(5, 0.13f, 0.06f), 0.04f, i % 3 == 0 ? D.GlowBlue : i % 3 == 1 ? D.GlowGold : D.GlowPeach, 0.95f, 0.7f);
            }
            K.Shape(t, "Strings", K.Save("Dream_Tree_Strings", lines));
            K.Shape(t, "Stars", K.Save("Dream_Tree_Stars", stars));

            var flies = Particles(t, "Fireflies", K.Glow("Dream_Glow_Mat", Color.white, K.SoftDot()), 40, new Vector3(3f, 1.3f, -1f));
            var main = flies.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = 0.08f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.4f), new Color(0.7f, 1f, 0.5f));
            main.prewarm = true;
            main.loop = true;
            var e = flies.emission;
            e.rateOverTime = 5f;
            var s = flies.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(20f, 1.8f, 20f);
            var n = flies.noise;
            n.enabled = true;
            n.strength = 0.35f;
            n.frequency = 0.3f;
            n.quality = ParticleSystemNoiseQuality.Low;
            var col = flies.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.25f, 0.45f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        private static void Cushions(Transform t)
        {
            // An open half round south of the fire: from every seat the pier and the moon are over the flames.
            K.Model(t, "Rug", K.M + "Livingroom_Stuffs/LivingRoom_Matt.fbx", 2.5f, new Vector3(3.1f, 0.01f, -0.7f), new Vector3(0f, 78f, 0f));
            (float x, float z)[] at = { (-2.1f, -1.35f), (-2.75f, -0.1f), (2.7f, -0.25f), (3.5f, -1.2f), (2.55f, -1.55f) };
            for (int i = 0; i < at.Length; i++)
            {
                var p = new Vector3(at[i].x, 0f, at[i].z);
                float yaw = Quaternion.LookRotation(-p).eulerAngles.y;
                K.Centre(K.Model(t, "Cushion " + (i + 1), K.M + "Bedroom_Stuffs/Bedroom_Bed_Pillow.fbx", 0.82f, p + Vector3.up * 0.02f, new Vector3(0f, yaw + 90f * (i % 2), 0f)), true);
            }
            var bench = K.Model(t, "Bench", K.M + "PlayGround/PG_Bench.fbx", 1.6f, new Vector3(-3.6f, 0f, -1.9f), new Vector3(0f, 0f, 0f));
            bench.transform.localRotation = Quaternion.LookRotation(Quaternion.Euler(0f, -90f, 0f) * new Vector3(3.6f, 0f, 2.2f));
            K.Box(bench).gameObject.layer = 14;
            var b = K.Child(bench.transform, "Keep Clear").AddComponent<DreamBlock>();
            b.radius = 0.75f;
        }

        // ------------------------------------------------------------------------------------------------ gramophone and dial

        private static GameObject Record(string name, string title, int label, System.Action<D> icon, AudioClip[] songs, float volume, AudioClip under = null) =>
            K.Toy("Dream_Record_" + name, go =>
            {
                var m = new D();
                m.Lathe(18, D.Black, 0.5f, 0.5f, new Vector2(0f, -0.006f), new Vector2(0.15f, -0.006f), new Vector2(0.155f, 0f), new Vector2(0.15f, 0.006f), new Vector2(0f, 0.006f));
                foreach (int s in new[] { 1, -1 })
                {
                    m.At(new Vector3(0f, 0.0065f * s, 0f), new Vector3(s > 0 ? 0f : 180f, 0f, 0f));
                    m.Lathe(14, label, 0.9f, 0.9f, new Vector2(0.066f, 0f), new Vector2(0f, 0.002f));
                    m.Lathe(18, D.Grey, 0.3f, 0.3f, new Vector2(0.112f, 0f), new Vector2(0.108f, 0.001f));
                    m.At(new Vector3(0f, 0.012f * s, 0f), new Vector3(s > 0 ? 90f : -90f, 0f, 0f));
                    icon(m);
                }
                K.Shape(go.transform, "Disc", K.Save("Dream_Record_" + name, m));
                var c = go.AddComponent<BoxCollider>();
                c.size = new Vector3(0.29f, 0.03f, 0.29f);
            }, 0.25f, new[] { "wood_get_hit_1" }, false, go =>
            {
                var r = go.AddComponent<DreamRecord>();
                r.title = title;
                r.songs = System.Array.FindAll(songs, s => s != null);
                r.volume = volume;
                r.under = under;
                go.GetComponent<DreamToy>().knockVolume = 0.2f;
            });

        private static void Gramophone(Transform t)
        {
            var cab = new D();
            cab.Box(new Vector3(0f, 0.35f, 0f), new Vector3(1.7f, 0.62f, 0.55f), D.Brown, 0.75f, 0.3f);
            cab.Box(new Vector3(0f, 0.69f, 0f), new Vector3(1.82f, 0.06f, 0.64f), D.Wood, 0.8f, 0.5f);
            foreach (float x in new[] { -0.78f, 0.78f }) foreach (float z in new[] { -0.2f, 0.2f }) cab.Box(new Vector3(x, 0.03f, z), new Vector3(0.1f, 0.08f, 0.1f), D.DarkWood, 0.9f, 0.4f);
            foreach (float x in new[] { -0.42f, 0.42f }) { cab.Box(new Vector3(x, 0.36f, -0.28f), new Vector3(0.74f, 0.46f, 0.02f), D.Bark, 0.7f, 0.4f); cab.Ball(new Vector3(x * 0.25f, 0.36f, -0.3f), Vector3.one * 0.022f, 6, 4, D.Gold); }
            // The turntable, and the rack's dividers.
            cab.At(new Vector3(-0.02f, 0.72f, -0.02f)).Lathe(16, D.Gold, 0.4f, 0.8f, new Vector2(0.18f, 0f), new Vector2(0.17f, 0.045f), new Vector2(0f, 0.045f));
            cab.At(new Vector3(-0.02f, 0.765f, -0.02f)).Lathe(6, D.Gold, 0.6f, 1f, new Vector2(0.007f, 0f), new Vector2(0.005f, 0.035f), new Vector2(0f, 0.035f));
            cab.At(Vector3.zero);
            for (int i = 0; i <= 6; i++) cab.Box(new Vector3(0.265f + i * 0.098f, 0.755f, 0f), new Vector3(0.014f, 0.08f, 0.26f), D.Brown, 0.85f, 0.4f);
            var cabinet = K.Shape(t, "Cabinet", K.Save("Dream_Record_Cabinet", cab));
            var c = cabinet.AddComponent<BoxCollider>();
            c.center = new Vector3(0f, 0.36f, 0f);
            c.size = new Vector3(1.82f, 0.72f, 0.64f);
            cabinet.layer = 14;
            var player = K.Model(t, "Pumpkin Player", K.M + "Bedroom_Stuffs/pumpkin_music_player.fbx", 0.78f, new Vector3(-0.56f, 0.72f, 0.03f), new Vector3(0f, 180f, 0f), true);

            var g = t.gameObject.AddComponent<DreamGramophone>();
            g.platter = K.Place(t, "Platter", new Vector3(-0.02f, 0.785f, -0.02f));
            var horn = K.Child(t, "Horn Touch", new Vector3(-0.56f, 1.28f, -0.05f));
            g.next = K.Touch(horn, 0.2f, 0.24f, "bubble_pop_1");
            g.needleSounds = K.Clips("wood_get_hit_1");

            static void Icon(D m, Vector2[] shape, int col) => m.Plate(shape, 0.004f, col, 0.95f);
            Vector2[] Round(float r, int n) { var p = new Vector2[n]; for (int i = 0; i < n; i++) { float a = -i * Mathf.PI * 2f / n; p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; } return p; }
            var records = new[]
            {
                Record("Halloween", "Cozy Halloween", D.Pumpkin, m => Icon(m, Round(0.026f, 5), D.Black), K.Clips("Pumpkin_Pillow_Party", "Pumpkin_Playroom"), 0.6f),
                Record("Christmas", "Christmas Evening", D.Red, m => Icon(m, D.Star(5, 0.04f, 0.018f), D.GlowGold), new[] { K.Own("Music_Christmas_Evening") }, 0.6f),
                Record("Piano", "Quiet Piano", D.White, m => { for (int i = 0; i < 3; i++) m.Box(new Vector3(-0.02f + i * 0.02f, 0f, 0f), new Vector3(0.01f, 0.05f, 0.004f), D.Black); }, new[] { K.Own("Music_Quiet_Piano") }, 0.6f),
                Record("Lofi", "Lo-fi Fantasy", D.Lavender, m => Crescent(m, 0.034f, 0.004f, D.GlowYellow), K.Clips("Lovely_BG_Music.mp3", "Lovely_BG_Music2.mp3", "bedroom_bg_music"), 0.5f),
                Record("Fire_Rain", "Fire And Rain", D.Slate, m => Icon(m, new Vector2[] { new(-0.022f, -0.02f), new(-0.02f, 0.005f), new(0f, 0.04f), new(0.02f, 0.005f), new(0.022f, -0.02f), new(0f, -0.03f) }, D.GlowOrange), new AudioClip[0], 0.5f, K.Own("Fire_And_Rain_Loop")),
                Record("Silence", "Quiet", D.Grey, m => m.Box(Vector3.zero, new Vector3(0.06f, 0.012f, 0.004f), D.White), new AudioClip[0], 0f),
            };
            var made = new List<DreamRecord>();
            for (int i = 0; i < records.Length; i++)
            {
                if (records[i] == null) continue;
                var go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(records[i], t);
                go.transform.localPosition = new Vector3(0.314f + i * 0.098f, 0.872f, 0f);
                go.transform.localEulerAngles = new Vector3(0f, 0f, 84f);
                made.Add(go.GetComponent<DreamRecord>());
            }
            g.records = made.ToArray();

            AudioSource Source(string name, Vector3 at, bool loop, float near, float far)
            {
                var a = K.Child(t, name, at).AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.loop = loop;
                // Fills the island: 3D, but loud all over it.
                a.spatialBlend = 0.65f;
                a.rolloffMode = AudioRolloffMode.Linear;
                a.minDistance = near;
                a.maxDistance = far;
                a.dopplerLevel = 0f;
                a.priority = 32;
                return a;
            }
            g.voiceA = Source("Music A", new Vector3(-0.56f, 1.3f, 0f), false, 5f, 48f);
            g.voiceB = Source("Music B", new Vector3(-0.56f, 1.3f, 0f), false, 5f, 48f);
            g.voiceUnder = Source("Music Under", new Vector3(-0.56f, 1.3f, 0f), true, 8f, 60f);
            g.ambience = Source("Ambience", Vector3.up, true, 60f, 200f);
            g.ambience.spatialBlend = 0f;
            g.ambience.clip = K.Own("Night_Ambience_Loop");

            // Two buttons on the cabinet's front edge: a leaf (ambience) and a bell (quieter effects), each with its lamp.
            g.lampOn = K.Palette;
            g.lampOff = K.Mat("Dream_Lamp_Off", "Universal Render Pipeline/Simple Lit", m => m.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.16f)));
            DreamTouch Button(string name, float x, int col, System.Action<D> icon, out Renderer lamp)
            {
                var m = new D();
                m.At(Vector3.zero, new Vector3(-90f, 0f, 0f)).Lathe(12, col, 0.6f, 0.9f, new Vector2(0.05f, 0f), new Vector2(0.045f, 0.03f), new Vector2(0f, 0.034f));
                m.At(new Vector3(0f, 0f, -0.037f));
                icon(m);
                var b = K.Shape(t, name, K.Save("Dream_" + name.Replace(' ', '_'), m), new Vector3(x, 0.6f, -0.32f));
                lamp = K.Shape(t, name + " Lamp", K.Save("Dream_Lamp_Dot", new D().Ball(Vector3.zero, Vector3.one * 0.016f, 7, 5, D.GlowGreen)), new Vector3(x + 0.085f, 0.6f, -0.33f)).GetComponent<Renderer>();
                return K.Touch(b, 0.09f, 0.08f, "bubble_pop_1");
            }
            g.ambienceButton = Button("Ambience Button", 0.32f, D.Leaf, m => m.Plate(new Vector2[] { new(-0.024f, -0.024f), new(-0.016f, 0.014f), new(0.024f, 0.024f), new(0.014f, -0.016f) }, 0.006f, D.Lime, 1f), out g.ambienceLamp);
            g.quietButton = Button("Quieter Effects Button", 0.62f, D.Gold, m => m.Plate(new Vector2[] { new(-0.026f, -0.02f), new(-0.014f, 0.004f), new(-0.01f, 0.024f), new(0.01f, 0.024f), new(0.014f, 0.004f), new(0.026f, -0.02f) }, 0.006f, D.White, 1f), out g.quietLamp);
            K.Child(t, "Keep Clear").AddComponent<DreamBlock>().radius = 0.95f;
        }

        private static void Dial(Transform t)
        {
            var post = new D();
            post.Lathe(8, D.Stone, 0.3f, 0.8f, new Vector2(0.26f, 0f), new Vector2(0.2f, 0.1f), new Vector2(0.075f, 0.16f), new Vector2(0.06f, 0.92f), new Vector2(0.1f, 0.98f));
            K.Solid(K.Shape(t, "Post", K.Save("Dream_Dial_Post", post)), 14);
            var face = K.Child(t, "Face", new Vector3(0f, 1.14f, -0.02f), new Vector3(18f, 0f, 0f));
            var m = new D();
            m.At(Vector3.zero, new Vector3(-90f, 0f, 0f)).Lathe(24, D.Lavender, 0.45f, 0.8f, new Vector2(0f, -0.03f), new Vector2(0.25f, -0.03f), new Vector2(0.27f, 0f), new Vector2(0.25f, 0.025f), new Vector2(0f, 0.025f));
            m.At(Vector3.zero).Ring(new Vector3(0f, 0f, -0.02f), 0.262f, 0.018f, 24, 5, D.Gold);
            // The four skies round it: a half sun, a moon, a flake, a star. The needle goes -90, -30, 30, 90.
            Vector3 Mark(int i) { float a = (-90f + i * 60f) * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * 0.18f, Mathf.Cos(a) * 0.18f, -0.035f); }
            m.At(Mark(0)).Plate(D.Star(9, 0.055f, 0.036f), 0.012f, D.GlowOrange, 0.8f);
            m.At(Mark(1)); Crescent(m, 0.045f, 0.012f, D.GlowYellow);
            m.At(Mark(2)).Plate(D.Star(6, 0.054f, 0.016f), 0.012f, D.White, 1f);
            m.At(Mark(3)).Plate(D.Star(5, 0.052f, 0.022f), 0.012f, D.GlowPurple, 0.95f);
            K.Shape(face.transform, "Plate", K.Save("Dream_Dial_Face", m));
            var needle = new D();
            needle.Plate(new Vector2[] { new(-0.022f, -0.03f), new(-0.014f, 0.04f), new(0f, 0.125f), new(0.014f, 0.04f), new(0.022f, -0.03f) }, 0.014f, D.Red, 0.95f);
            needle.Ball(new Vector3(0f, 0f, -0.012f), new Vector3(0.036f, 0.036f, 0.022f), 9, 5, D.Gold);
            K.Shape(face.transform, "Needle", K.Save("Dream_Dial_Needle", needle), new Vector3(0f, 0f, -0.045f));
            var touch = K.Touch(face, 0.24f, 0.27f, "bubble_pop_1");
            touch.nearGrow = 0.05f;
            touch.sounds = new[] { K.Own("Reel_Click") };
            K.Child(t, "Keep Clear").AddComponent<DreamBlock>().radius = 0.35f;
        }

        // ------------------------------------------------------------------------------------------------ lanterns, plants

        private static void Lanterns(Transform t)
        {
            (float x, float z, float yaw)[] at =
            {
                (-1.5f, -9.6f, 0f), (2.4f, -7f, 180f), (-5.4f, -3.6f, 90f), (4.6f, -3.1f, 90f), (-1.35f, 8.4f, 0f), (1.9f, 11.3f, 180f), (9.4f, 2.9f, 200f), (-9.9f, 1.4f, 0f),
            };
            for (int i = 0; i < at.Length; i++)
            {
                var l = Nested(t, K.P + "BallValley/Kit/BallValley_Kit_Lantern_Post.prefab", new Vector3(at[i].x, 0f, at[i].z), at[i].yaw);
                l.name = "Lantern Post " + (i + 1);
                l.transform.localScale = Vector3.one * 0.82f;
                var c = K.Child(t, "Lantern Foot " + (i + 1), new Vector3(at[i].x, 0.7f, at[i].z));
                c.layer = 14;
                var cap = c.AddComponent<CapsuleCollider>();
                cap.radius = 0.12f;
                cap.height = 1.4f;
                c.AddComponent<DreamBlock>().radius = 0.25f;
            }
            foreach (float z in new[] { 14.7f, 18.7f })
                foreach (float x in new[] { -1.35f, 1.35f })
                    Nested(t, K.P + "Bowling/Kit/SlimeBowl_Kit_Lantern.prefab", new Vector3(x, 1.5f, z));
        }

        private static void Garnish(Transform t)
        {
            var rnd = new System.Random(29);
            float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            // Free ground: off the paths and out of the stations' own room.
            (float x, float z, float r)[] taken =
            {
                (0f, -3.2f, 4.4f), (0f, -12f, 2.4f), (4.6f, -8.8f, 2f), (3.5f, -11f, 1f), (-3.1f, 3.3f, 1.8f), (-7.6f, -3f, 3.2f), (-7.4f, 5f, 4.2f), (7.6f, 0.4f, 5.4f), (8.8f, -4.6f, 4.2f), (10.2f, 6.6f, 2.4f), (0f, 13.2f, 2f), (-9.4f, -0.2f, 1f), (-5.3f, 1.6f, 1.4f), (-3.2f, 6.4f, 0.9f), (-8f, 6.9f, 3f), (-1.5f, -5.2f, 0.7f), (-3f, 10.5f, 1.4f), (3.6f, 9.8f, 1.6f),
            };
            bool Free(float x, float z, float size)
            {
                if (new Vector2(x, z).magnitude > Radius - 0.5f - size || ToPath(new Vector2(x, z)) < 0.8f + size) return false;
                foreach (var (tx, tz, tr) in taken) if (new Vector2(x - tx, z - tz).magnitude < tr + size) return false;
                return true;
            }
            var spots = new List<Vector3>();
            Vector3? Spot(float size, float apart)
            {
                for (int i = 0; i < 400; i++)
                {
                    float a = R(0f, Mathf.PI * 2f), r = Mathf.Sqrt(R(0.04f, 1f)) * Radius;
                    var p = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                    if (!Free(p.x, p.z, size) || spots.Exists(o => (o - p).magnitude < apart)) continue;
                    spots.Add(p);
                    return p;
                }
                return null;
            }
            for (int i = 0; i < 8; i++)
                if (Spot(0.5f, 1.8f) is { } p)
                    K.Model(t, "Candy Bush", K.M + "PlayGround/bushes_01.fbx", R(0.8f, 1.25f), p, new Vector3(0f, R(0f, 360f), 0f));
            for (int i = 0; i < 16; i++)
                if (Spot(0.2f, 0.9f) is { } p)
                    K.Model(t, "Grass", K.M + "PlayGround/" + (i % 2 == 0 ? "grass_1_medium" : "grass_2_medium") + ".fbx", R(0.35f, 0.6f), p, new Vector3(0f, R(0f, 360f), 0f));
            // Glowing mushrooms and flowers: one mesh each for all of them.
            var shrooms = new D();
            for (int i = 0; i < 12; i++)
                if (Spot(0.25f, 0.8f) is { } p)
                    for (int k = 0; k < 3; k++)
                    {
                        float s = k == 0 ? R(0.8f, 1.2f) : R(0.4f, 0.7f);
                        var off = k == 0 ? Vector3.zero : Quaternion.Euler(0f, R(0f, 360f), 0f) * new Vector3(0f, 0f, 0.17f);
                        shrooms.At(p + off, new Vector3(R(-8f, 8f), R(0f, 360f), R(-8f, 8f)), s);
                        shrooms.Stick(Vector3.zero, new Vector3(0f, 0.22f, 0f), 0.04f, 0.03f, 6, D.Cream);
                        int cap = i % 3 == 0 ? D.GlowPurple : i % 3 == 1 ? D.GlowBlue : D.GlowRed;
                        shrooms.Lathe(9, cap, 0.75f, 0.98f, new Vector2(0f, 0.19f), new Vector2(0.12f, 0.18f), new Vector2(0.125f, 0.21f), new Vector2(0.085f, 0.27f), new Vector2(0f, 0.3f));
                    }
            K.Shape(t, "Mushrooms", K.Save("Dream_Mushrooms", shrooms));
            var flowers = new D();
            for (int i = 0; i < 40; i++)
                if (Spot(0.08f, 0.35f) is { } p)
                {
                    float h = R(0.12f, 0.26f);
                    flowers.At(p, new Vector3(R(-10f, 10f), R(0f, 360f), R(-10f, 10f)));
                    flowers.Stick(Vector3.zero, new Vector3(0f, h, 0f), 0.008f, 0.006f, 3, D.Leaf);
                    int col = i % 4 == 0 ? D.White : i % 4 == 1 ? D.Pumpkin : i % 4 == 2 ? D.Lavender : D.Red;
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * 72f;
                        var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                        var q = Quaternion.Euler(0f, a, 0f) * Vector3.right;
                        Vector3 c = new(0f, h, 0f), tip = c + d * 0.055f + Vector3.up * 0.014f;
                        flowers.Quad(c, c + d * 0.03f - q * 0.02f, tip, c + d * 0.03f + q * 0.02f, col, 0.7f, 0.9f, 1f, 0.9f);
                    }
                    flowers.Ball(new Vector3(0f, h + 0.008f, 0f), new Vector3(0.016f, 0.012f, 0.016f), 5, 3, D.Gold);
                }
            K.Shape(t, "Flowers", K.Save("Dream_Flowers", flowers));
        }

        // ------------------------------------------------------------------------------------------------ the whale

        private static void Whale(Transform t)
        {
            var w = t.gameObject.AddComponent<DreamWhale>();
            var whale = K.Child(t, "Cloud Whale");
            var mat = K.Mat("Dream_Whale_Mat", "429/Dreamland/Cloud", m =>
            {
                m.SetColor("_Low", new Color(0.56f, 0.5f, 0.82f));
                m.SetColor("_High", new Color(0.97f, 0.96f, 1f));
                m.SetFloat("_Rim", 0.55f);
            });
            // Paint by height: lavender belly... then white back; the stripes under the chin a little darker.
            D Part(System.Action<D> make, float lo, float hi)
            {
                var m = new D();
                make(m);
                m.PaintByHeight(lo, hi);
                return m;
            }
            var line = new[]
            {
                new Vector2(0f, -9f), new Vector2(1.7f, -8.5f), new Vector2(2.75f, -7f), new Vector2(3.3f, -4.6f), new Vector2(3.35f, -2f), new Vector2(3f, 0.8f), new Vector2(2.3f, 3.6f), new Vector2(1.5f, 6f), new Vector2(0.95f, 7.6f),
            };
            // (A lathe goes up Y; laid down, nose first.)
            var body = Part(m => m.At(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-90f, 0f, 0f), new Vector3(1f, 1f, 0.82f))).Lathe(20, 0, 0f, 1f, line), -2.6f, 2.6f);
            K.Shape(whale.transform, "Body", K.Save("Dream_Whale_Body", body), default, default, mat);
            var tail = K.Child(whale.transform, "Tail", new Vector3(0f, 0f, -7.2f));
            K.Shape(tail.transform, "Tail Stem", K.Save("Dream_Whale_Tail", Part(m => m.At(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-90f, 0f, 0f), new Vector3(1f, 1f, 0.8f)))
                .Lathe(14, 0, 0f, 1f, new Vector2(1.08f, -0.4f), new Vector2(0.75f, 1.4f), new Vector2(0.42f, 3.2f), new Vector2(0f, 3.6f)), -1f, 1f)), default, default, mat);
            var fluke = K.Child(tail.transform, "Fluke", new Vector3(0f, 0f, -3.1f));
            K.Shape(fluke.transform, "Flukes", K.Save("Dream_Whale_Fluke", Part(m =>
            {
                foreach (int s in new[] { -1, 1 })
                    m.At(new Vector3(s * 1.25f, 0f, -0.7f), new Vector3(0f, s * 28f, s * 6f)).Ball(Vector3.zero, new Vector3(1.6f, 0.17f, 0.72f), 12, 6, 0);
            }, -0.4f, 0.4f)), default, default, mat);
            Transform Fin(int s)
            {
                var f = K.Child(whale.transform, s < 0 ? "Fin L" : "Fin R", new Vector3(s * 2.9f, -1f, 3.4f));
                K.Shape(f.transform, "Fin", K.Save(s < 0 ? "Dream_Whale_Fin_L" : "Dream_Whale_Fin_R", Part(m => m.At(new Vector3(s * 1.2f, -0.35f, -0.5f), new Vector3(0f, s * 24f, s * -16f))
                    .Ball(Vector3.zero, new Vector3(1.6f, 0.2f, 0.75f), 12, 6, 0), -0.9f, 0.4f)), default, default, mat);
                return f.transform;
            }
            // Asleep: two shut eyes, a small smile, rosy cheeks.
            var face = new D();
            foreach (int s in new[] { -1, 1 })
            {
                face.At(Matrix4x4.TRS(new Vector3(s * 2.92f, 0.35f, 6.5f), Quaternion.LookRotation(new Vector3(s, 0.05f, 0.42f)), Vector3.one)).Ring(new Vector3(0f, 0.12f, 0f), 0.36f, 0.055f, 9, 4, D.Slate, 0.4f, 0.7f, 200f, 340f);
                face.At(Matrix4x4.TRS(new Vector3(s * 2.78f, -0.45f, 6.95f), Quaternion.LookRotation(new Vector3(s, 0f, 0.42f)), Vector3.one)).Ball(Vector3.zero, new Vector3(0.34f, 0.18f, 0.06f), 9, 4, D.GlowRed, 0.55f, 0.7f);
            }
            // The smile, round its nose.
            face.At(Matrix4x4.TRS(new Vector3(0f, -0.35f, 8.75f), Quaternion.Euler(8f, 0f, 0f), Vector3.one)).Ring(new Vector3(0f, 0.5f, 0f), 0.75f, 0.05f, 11, 4, D.Slate, 0.4f, 0.7f, 215f, 325f);
            K.Shape(whale.transform, "Sleeping Face", K.Save("Dream_Whale_Face", face));
            w.whale = whale.transform;
            w.tail = tail.transform;
            w.fluke = fluke.transform;
            w.finL = Fin(-1);
            w.finR = Fin(1);

            var puff = Particles(whale.transform, "Puff", K.Glow("Dream_Puff_Mat", new Color(1f, 1f, 1f, 0.5f), K.SoftDot(), false), 24, new Vector3(0f, 2.9f, 3.6f));
            var main = puff.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startColor = new Color(1f, 1f, 1f, 0.8f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var e = puff.emission;
            e.enabled = false;
            var sh = puff.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 16f;
            sh.radius = 0.2f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var size = puff.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.6f));
            var col = puff.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            w.puff = puff;
            var hum = K.Child(whale.transform, "Hum").AddComponent<AudioSource>();
            hum.clip = K.Own("Whale_Hum");
            hum.loop = true;
            hum.playOnAwake = false;
            hum.volume = 0.35f;
            hum.spatialBlend = 1f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.minDistance = 20f;
            hum.maxDistance = 90f;
            hum.dopplerLevel = 0f;
            w.hum = hum;
        }
    }
}
