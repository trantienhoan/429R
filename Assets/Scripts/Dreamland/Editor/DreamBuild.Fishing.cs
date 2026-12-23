using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using D = Game.Dreamland.EditorTools.DreamMesh;
using K = Game.Dreamland.EditorTools.DreamKit;

namespace Game.Dreamland.EditorTools
{
    // The pier: the rod, the seven catches, the nests and the pond.
    public static partial class DreamBuild
    {
        static partial void LastStations()
        {
            Stations.Add(new("Cloud Fishing", 0.8f, 19.8f, 0f, Fishing));
            Stations.Add(new("Nests", -3f, 10.5f, -14f, Nests));
            Stations.Add(new("Cloud Pond", 3.6f, 9.8f, 20f, Pond));
        }

        // ------------------------------------------------------------------------------------------------ the clouds' height

        private static void CloudHeights(GameObject clouds)
        {
            var sea = clouds.AddComponent<DreamCloudSea>();
            sea.half = 27f;
            sea.side = 55;
            sea.heights = new float[sea.side * sea.side];
            var probe = new GameObject("Probe") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                probe.transform.position = new Vector3(0f, -500f, 0f);
                var c = probe.AddComponent<MeshCollider>();
                c.sharedMesh = clouds.GetComponent<MeshFilter>().sharedMesh;
                Physics.SyncTransforms();
                float step = sea.half * 2f / (sea.side - 1);
                for (int k = 0; k < sea.side; k++)
                    for (int i = 0; i < sea.side; i++)
                    {
                        var at = new Vector3(i * step - sea.half, -480f, k * step - sea.half);
                        sea.heights[k * sea.side + i] = c.Raycast(new Ray(at, Vector3.down), out var hit, 60f) ? hit.point.y + 500f : -0.5f;
                    }
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        // ------------------------------------------------------------------------------------------------ the rod

        private static GameObject Rod() => K.Toy("Dream_Rod", go =>
        {
            var m = new D();
            m.Stick(new Vector3(0f, -0.16f, 0f), new Vector3(0f, 0.14f, 0f), 0.019f, 0.017f, 8, D.Wood, 0.35f, 0.7f);
            m.Ball(new Vector3(0f, -0.165f, 0f), Vector3.one * 0.022f, 7, 5, D.Red, 0.4f, 0.8f);
            foreach (float y in new[] { 0.13f, 0.26f }) m.Stick(new Vector3(0f, y, 0f), new Vector3(0f, y + 0.02f, 0f), 0.021f, 0.021f, 8, D.Gold);
            // The pole bends a little forwards.
            var last = new Vector3(0f, 0.14f, 0f);
            for (int i = 1; i <= 6; i++)
            {
                float k = i / 6f;
                var at = new Vector3(0f, Mathf.Lerp(0.14f, 1.32f, k), 0.1f * k * k);
                m.Stick(last, at, Mathf.Lerp(0.015f, 0.006f, (i - 1) / 6f), Mathf.Lerp(0.015f, 0.006f, k), 7, i % 2 == 0 ? D.Brown : D.Bark, 0.5f, 0.85f);
                if (i % 2 == 0) m.At(at + new Vector3(0f, 0f, 0.012f), new Vector3(90f, 0f, 0f)).Ring(Vector3.zero, 0.012f, 0.0025f, 8, 4, D.Gold).At(Vector3.zero);
                last = at;
            }
            K.Shape(go.transform, "Rod", K.Save("Dream_Rod", m));
            K.Place(go.transform, "Tip", last + new Vector3(0f, 0f, 0.012f));
            var reel = K.Child(go.transform, "Reel", new Vector3(0f, 0.205f, 0.055f));
            var r = new D();
            r.At(new Vector3(-0.022f, 0f, 0f), new Vector3(0f, 0f, -90f)).Lathe(12, D.Slate, 0.5f, 0.9f, new Vector2(0f, 0f), new Vector2(0.044f, 0f), new Vector2(0.044f, 0.008f), new Vector2(0.024f, 0.009f), new Vector2(0.024f, 0.036f), new Vector2(0.044f, 0.037f), new Vector2(0.044f, 0.045f), new Vector2(0f, 0.045f));
            r.At(Vector3.zero).Stick(new Vector3(0f, 0f, -0.05f), new Vector3(0f, 0f, 0f), 0.009f, 0.009f, 5, D.Gold);
            K.Shape(reel.transform, "Spool", K.Save("Dream_Reel", r));
            var c = new D();
            c.Stick(new Vector3(0.022f, 0f, 0f), new Vector3(0.036f, 0f, 0f), 0.008f, 0.008f, 6, D.Gold);
            c.Stick(new Vector3(0.036f, -0.012f, 0f), new Vector3(0.036f, 0.055f, 0f), 0.006f, 0.006f, 5, D.Gold);
            c.Stick(new Vector3(0.036f, 0.055f, 0f), new Vector3(0.07f, 0.055f, 0f), 0.011f, 0.012f, 7, D.Red, 0.5f, 0.9f);
            K.Shape(reel.transform, "Crank", K.Save("Dream_Crank", c));
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.2f, 0.01f);
            col.height = 0.78f;
            col.radius = 0.034f;
        }, 0.5f, new[] { "wood_get_hit_1" }, false, go =>
        {
            K.HeldAt(go, Vector3.zero, InTheFist);
            var toy = go.GetComponent<DreamToy>();
            toy.stillAtHome = true;
            toy.homeAfter = 6f;
            var rod = go.AddComponent<DreamRod>();
            Transform Find(string n) => go.GetComponentsInChildren<Transform>(true).First(x => x.name == n);
            rod.tip = Find("Tip");
            rod.reel = Find("Reel");
            rod.crank = Find("Crank");
            rod.castSounds = new[] { K.Own("Cast_Whoosh") };
            rod.plopSounds = new[] { K.Own("Bloop") };
            rod.chimes = new[] { K.Own("Chime_Nibble") };
            rod.clicks = new[] { K.Own("Reel_Click") };
            rod.revealSounds = new[] { K.Own("Chime_Catch") };
            rod.revealEffect = MakeHappy();
        });

        private static void Fishing(Transform t)
        {
            // The rest: a post with a fork, the rod's butt in a cup, all at a seated player's height.
            var m = new D();
            m.Stick(Vector3.zero, new Vector3(0f, 1.06f, 0.02f), 0.05f, 0.036f, 7, D.Brown);
            foreach (int s in new[] { -1, 1 }) m.Stick(new Vector3(0f, 1.03f, 0.02f), new Vector3(s * 0.075f, 1.14f, -0.05f), 0.02f, 0.016f, 5, D.Brown);
            m.Box(new Vector3(0f, 0.55f, -0.07f), new Vector3(0.15f, 0.04f, 0.15f), D.Wood, 0.95f, 0.5f);
            m.At(new Vector3(0f, 0.57f, -0.1f)).Lathe(9, D.Gold, 0.5f, 0.9f, new Vector2(0.045f, 0f), new Vector2(0.045f, 0.05f), new Vector2(0.034f, 0.05f), new Vector2(0.034f, 0.006f), new Vector2(0f, 0.006f));
            // A sign with a fish.
            m.At(new Vector3(0f, 0.86f, -0.055f), new Vector3(8f, 0f, 0f)).Box(Vector3.zero, new Vector3(0.24f, 0.15f, 0.025f), D.Wood, 0.95f, 0.6f);
            m.Ball(new Vector3(-0.015f, 0f, -0.016f), new Vector3(0.055f, 0.036f, 0.012f), 9, 5, D.Pumpkin, 0.6f, 1f);
            m.At(new Vector3(0.052f, 0.86f, -0.075f), new Vector3(8f, 0f, 0f)).Plate(new Vector2[] { new(-0.012f, 0f), new(0.03f, 0.03f), new(0.03f, -0.03f) }, 0.012f, D.Pumpkin, 0.9f);
            K.Solid(K.Shape(t, "Rod Rest", K.Save("Dream_Rod_Rest", m)), 14);
            t.gameObject.AddComponent<DreamBlock>().radius = 0.25f;

            var rodGo = Put(t, Rod(), new Vector3(0f, 0.76f, -0.1f), new Vector3(3f, 0f, 0f), "Rod");
            var rod = rodGo.GetComponent<DreamRod>();
            var works = K.Child(t, "Line");
            var bob = new D();
            bob.Lathe(10, D.White, 0.85f, 1f, new Vector2(0f, -0.075f), new Vector2(0.05f, -0.04f), new Vector2(0.068f, 0f));
            bob.Lathe(10, D.Red, 0.7f, 0.95f, new Vector2(0.069f, 0f), new Vector2(0.052f, 0.045f), new Vector2(0.018f, 0.068f), new Vector2(0f, 0.07f));
            bob.Stick(new Vector3(0f, 0.06f, 0f), new Vector3(0f, 0.13f, 0f), 0.009f, 0.007f, 5, D.GlowYellow, 0.6f, 0.9f);
            rod.bobber = K.Shape(works.transform, "Bobber", K.Save("Dream_Bobber", bob)).transform;
            rod.bobber.localScale = Vector3.one * 2.4f;
            rod.bobber.gameObject.SetActive(false);
            var line = works.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 16;
            line.widthMultiplier = 0.006f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.sharedMaterial = LineMat;
            line.enabled = false;
            rod.line = line;
            var handle = K.Child(works.transform, "Reel Handle");
            rod.handle = K.Handle(handle, 0.11f);
            handle.SetActive(false);
            rod.catches = Catches();
            var rip = Particles(works.transform, "Ripples", K.Glow("Dream_Ripple_Mat", new Color(1f, 1f, 1f, 0.5f), K.SoftDot(), false), 24);
            var main = rip.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startSpeed = 0f;
            main.startLifetime = 1.1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = rip.emission;
            e.enabled = false;
            var sh = rip.shape;
            sh.enabled = false;
            var size = rip.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(2.6f, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));
            var fade = rip.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            rip.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            rod.ripples = rip;
        }

        // ------------------------------------------------------------------------------------------------ the seven catches

        private static DreamCatch Caught(GameObject go, string name, float petReach = 0.24f)
        {
            var c = go.AddComponent<DreamCatch>();
            c.catchName = name;
            c.petReach = petReach;
            c.friend = go.GetComponent<DreamFriend>();
            c.byeSounds = K.Clips("cute_laugh_2");
            c.splashSounds = new[] { K.Own("Cloud_Splash") };
            c.splashEffect = MakeHappy();
            c.shownSounds = K.Clips("cute_laugh");
            // On its feet its friend moves it; until then it's a toy.
            if (c.friend != null) c.friend.enabled = false;
            return c;
        }

        // (A ball round its middle, so it's easy to take and stands on its feet.)
        private static void Round(GameObject go, float r)
        {
            var s = go.AddComponent<SphereCollider>();
            s.center = new Vector3(0f, r, 0f);
            s.radius = r;
        }

        private static GameObject Fish() => K.Toy("Dream_Catch_Pumpkin_Fish", go =>
        {
            K.Centre(K.Model(go.transform, "Look", K.M + "Bedroom_Stuffs/pumpkin_1.fbx", 0.21f), false);
            K.Shape(go.transform, "Face", K.Save("Dream_Fish_Face", FaceShape(0.106f, false, true, 0.2f)), new Vector3(0f, -0.004f, 0f));
            D Fin() => new D().Plate(new Vector2[] { new(-0.02f, 0f), new(0f, 0.03f), new(0.075f, 0.055f), new(0.06f, 0f), new(0.075f, -0.055f), new(0f, -0.03f) }, 0.012f, D.Pumpkin, 1f, 0.7f);
            K.Shape(go.transform, "Tail", K.Save("Dream_Fish_Tail", Fin().Stick(new Vector3(-0.02f, 0f, 0f), new Vector3(0.03f, 0f, 0f), 0.02f, 0.008f, 6, D.Leaf)), new Vector3(0f, 0f, -0.1f), new Vector3(0f, 90f, 0f));
            var side = K.Save("Dream_Fish_Fin", new D().Plate(new Vector2[] { new(0f, 0.02f), new(0.06f, 0.028f), new(0.075f, -0.006f), new(0.045f, -0.03f), new(0f, -0.02f) }, 0.01f, D.Pumpkin, 1f, 0.7f));
            K.Shape(go.transform, "Fin Right", side, new Vector3(0.095f, -0.01f, 0f), new Vector3(25f, 0f, 0f));
            K.Shape(go.transform, "Fin Left", side, new Vector3(-0.095f, -0.01f, 0f), new Vector3(25f, 0f, 180f));
        }, 0.35f, new[] { "Slime_Splat_Cartoon" }, true, go =>
        {
            Caught(go, "Pumpkin Fish");
            var f = go.AddComponent<DreamFish>();
            f.tail = go.transform.Find("Tail");
            f.fins = new[] { go.transform.Find("Fin Right"), go.transform.Find("Fin Left") };
            f.flapSounds = K.Clips("glove_fwump");
            f.plopSounds = new[] { K.Own("Cloud_Splash") };
        });

        private static GameObject Sleeper() => K.Toy("Dream_Catch_Sleeping_Slime", go =>
        {
            var f = FriendOn<DreamPaintSlime>(go, "Sleeping Slime", 0.2f, 0.16f, out var body);
            f.colour = new Color(0.55f, 0.72f, 1f);
            SlimeLook(f, body, 0.34f, true);
            f.asleep = true;
            f.openEyes.SetActive(false);
            f.snores = new[] { K.Own("Tiny_Snore") };
            f.hop = 0.12f;
            f.hopsASecond = 1.7f;
            f.walkSpeed = 0.65f;
            f.breath = 0.06f;
            f.growBy = 1.3f;
            Voice(f, new[] { "cute_laugh" }, new Vector2(1.05f, 1.2f));
            Round(go, 0.16f);
        }, 0.5f, new[] { "Slime_Splat_Cartoon" }, true, go =>
        {
            var c = Caught(go, "Sleeping Slime", 0.3f);
            c.shownSounds = new[] { K.Own("Tiny_Snore") };
        });

        private static GameObject Boot() => K.Toy("Dream_Catch_Old_Boot", go =>
        {
            var m = new D();
            m.Lathe(9, D.Bark, 0.4f, 0.75f, new Vector2(0f, -0.06f), new Vector2(0.052f, -0.06f), new Vector2(0.05f, 0.02f), new Vector2(0.056f, 0.12f), new Vector2(0.048f, 0.12f), new Vector2(0.04f, 0.05f), new Vector2(0f, 0.045f));
            m.Ball(new Vector3(0f, -0.055f, 0.075f), new Vector3(0.056f, 0.046f, 0.09f), 10, 6, D.Bark, 0.35f, 0.85f);
            m.Box(new Vector3(0f, -0.1f, 0.045f), new Vector3(0.108f, 0.024f, 0.235f), D.Coal, 0.8f, 0.3f);
            m.Box(new Vector3(0f, -0.115f, -0.035f), new Vector3(0.09f, 0.022f, 0.07f), D.Coal, 0.8f, 0.3f);
            m.At(new Vector3(0f, 0.115f, 0f)).Ring(Vector3.zero, 0.052f, 0.011f, 10, 5, D.Leaf).At(Vector3.zero);
            for (int i = 0; i < 3; i++) foreach (int s in new[] { -1, 1 }) m.Stick(new Vector3(-s * 0.026f, 0.075f - i * 0.032f, 0.046f), new Vector3(s * 0.026f, 0.06f - i * 0.032f, 0.052f), 0.004f, 0.004f, 4, D.Cream);
            // A patch and a daisy that grew on it.
            m.At(new Vector3(0.05f, -0.02f, 0.01f), new Vector3(0f, 90f, 12f)).Box(Vector3.zero, new Vector3(0.045f, 0.045f, 0.01f), D.Red, 0.9f, 0.6f).At(Vector3.zero);
            m.Stick(new Vector3(-0.02f, 0.05f, 0f), new Vector3(-0.03f, 0.19f, 0.01f), 0.004f, 0.003f, 4, D.Leaf);
            for (int i = 0; i < 6; i++) m.At(new Vector3(-0.03f, 0.192f, 0.01f), new Vector3(20f, i * 60f, 0f)).Ball(new Vector3(0f, 0f, 0.016f), new Vector3(0.008f, 0.004f, 0.012f), 6, 4, D.White, 0.8f, 1f);
            m.At(new Vector3(-0.03f, 0.195f, 0.01f)).Ball(Vector3.zero, Vector3.one * 0.009f, 6, 4, D.Gold, 0.7f, 1f);
            K.Shape(go.transform, "Look", K.Save("Dream_Old_Boot", m));
        }, 0.5f, new[] { "glove_fwump" }, false, go =>
        {
            var c = Caught(go, "Old Boot");
            c.shownSounds = new[] { K.Own("Boot_Squeak") };
            c.byeSounds = c.shownSounds;
            go.AddComponent<DreamFetch>();
            var b = go.AddComponent<DreamBoot>();
            b.look = go.transform.Find("Look");
            b.squeaks = new[] { K.Own("Boot_Squeak") };
        });

        private static GameObject Gift(string name, string model, float size) => K.Toy(name, go => K.Centre(K.Model(go.transform, "Look", K.M + "PlayGround/House/" + model + ".fbx", size, default, default, false, K.LookOf(K.P + "PlayGround/House_Pieces/" + model + ".prefab")), false), 0.3f, new[] { "wood_get_hit_1" }, true);

        private static GameObject ChestCatch() => K.Toy("Dream_Catch_Chest", go =>
        {
            string file = K.M + "Bedroom_Stuffs/Furniture_Drops/Treasure_Chest_Drop.fbx";
            var look = K.Model(go.transform, "Look", file, 0f, default, default, false, K.LookOf(K.P + "Items/Broken_Stuffs/Treasure_Chest_Drop.prefab"));
            PrefabUtility.UnpackPrefabInstance(look.transform.GetChild(0).gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var b = K.Bounds(look);
            float k = 0.34f / Mathf.Max(b.size.x, b.size.z);
            foreach (Transform x in look.transform) { x.localScale *= k; x.localPosition *= k; }
            K.Centre(look, false);
            // The lid is the higher part; its hinge = the back of its lower edge.
            var parts = look.GetComponentsInChildren<Renderer>(true).OrderBy(r => r.bounds.center.y).ToArray();
            if (parts.Length < 2) { K.Missing.Add(file + " > a lid"); return; }
            var lid = parts[^1];
            var hinge = K.Child(go.transform, "Hinge");
            hinge.transform.position = new Vector3(lid.bounds.center.x, lid.bounds.min.y, lid.bounds.min.z + 0.01f);
            lid.transform.SetParent(hinge.transform, true);
        }, 0.8f, new[] { "wood_get_hit_1" }, false, go =>
        {
            var c = Caught(go, "Treasure Chest");
            c.shownSounds = K.Clips("wood_get_hit_2");
            c.byeSounds = c.shownSounds;
            var x = go.AddComponent<DreamChest>();
            x.lid = go.transform.Find("Hinge");
            x.gifts = new[] { Gift("Dream_Gift_Yoyo", "House_Yoyo", 0.17f), Gift("Dream_Gift_Ghost_Boy", "House_Ghost_Boy", 0.2f), Gift("Dream_Gift_Box", "House_XMas_Toy_05", 0.17f), Ball() };
            x.openSounds = new[] { K.Own("Bell_Ding") };
            x.openEffect = MakeHappy();
        });

        private static GameObject RoachCatch() => K.Toy("Dream_Catch_Cockroach", go =>
        {
            RoachOn(go, "Big Cockroach", 0.46f, D.GlowPurple);
            Round(go, 0.13f);
        }, 0.5f, new[] { "glove_fwump" }, true, go =>
        {
            var c = Caught(go, "Oversized Cockroach", 0.3f);
            c.races = c.wavesLegs = true;
            c.shownPitch = new Vector2(1.7f, 1.8f);
        });

        private static GameObject BossCatch() => K.Toy("Dream_Catch_Mini_Boss", go =>
        {
            var f = BossOn(go, "Miniature Pumpkin Boss", 0.42f);
            f.smellsFood = 7f;
            f.pitch = new Vector2(1.8f, 2f);
            Round(go, 0.16f);
        }, 0.6f, new[] { "wood_get_hit_1" }, true, go =>
        {
            var c = Caught(go, "Miniature Pumpkin Boss", 0.3f);
            c.shownSounds = new[] { K.Own("Tiny_Roar") };
            c.shownPitch = new Vector2(1.2f, 1.3f);
        });

        private static GameObject Bomb() => K.Toy("Dream_Catch_Firework_Bomb", go =>
        {
            var m = new D();
            m.Ball(Vector3.zero, Vector3.one * 0.1f, 12, 8, D.Night, 0.35f, 0.95f);
            m.Stick(new Vector3(0f, 0.09f, 0f), new Vector3(0f, 0.12f, 0f), 0.032f, 0.032f, 8, D.Gold);
            m.Stick(new Vector3(0f, 0.12f, 0f), new Vector3(0.02f, 0.165f, 0f), 0.007f, 0.006f, 5, D.Cream);
            m.Stick(new Vector3(0.02f, 0.165f, 0f), new Vector3(0.05f, 0.185f, 0f), 0.006f, 0.005f, 5, D.Cream);
            m.Ball(new Vector3(0.053f, 0.187f, 0f), Vector3.one * 0.011f, 6, 5, D.GlowOrange, 0.5f, 0.9f);
            // Stars all round: a present, not a weapon.
            int[] col = { D.GlowYellow, D.GlowRed, D.GlowBlue, D.GlowGreen, D.GlowPurple };
            for (int i = 0; i < 5; i++)
            {
                var way = Quaternion.Euler(i % 2 == 0 ? 12f : -22f, i * 72f, 0f);
                m.At(Matrix4x4.TRS(way * new Vector3(0f, 0f, 0.098f), way, Vector3.one)).Plate(D.Star(5, 0.032f, 0.014f), 0.01f, col[i], 0.4f, 0.3f);
            }
            K.Shape(go.transform, "Look", K.Save("Dream_Firework_Bomb", m));
            K.Place(go.transform, "Fuse", new Vector3(0.053f, 0.19f, 0f));
        }, 0.5f, new[] { "wood_get_hit_1" }, true, go =>
        {
            var c = Caught(go, "Firework Bomb");
            c.shownSounds = new[] { K.Own("Fuse_Fizz") };
            c.byeSounds = c.shownSounds;
            var b = go.AddComponent<DreamFirebomb>();
            b.fuse = go.transform.Find("Fuse");
            b.fizz = new[] { K.Own("Fuse_Fizz") };
            b.whooshes = K.Clips("firework_launch");
        });

        private static DreamCatches Catches()
        {
            string path = K.Resource + "/Dream Catches.asset";
            var c = AssetDatabase.LoadAssetAtPath<DreamCatches>(path);
            bool made = c == null;
            if (made) c = ScriptableObject.CreateInstance<DreamCatches>();
            var all = new (string name, GameObject prefab, float weight)[]
            {
                ("Pumpkin Fish", Fish(), 30f), ("Sleeping Slime", Sleeper(), 20f), ("Old Boot", Boot(), 16f), ("Treasure Chest", ChestCatch(), 12f),
                ("Oversized Cockroach", RoachCatch(), 10f), ("Miniature Pumpkin Boss", BossCatch(), 7f), ("Firework Bomb", Bomb(), 5f),
            };
            // Weights and extra entries stay the user's.
            var list = c.entries.ToList();
            foreach (var (name, prefab, weight) in all)
            {
                var e = list.FirstOrDefault(x => x.name == name);
                if (e == null) list.Add(e = new DreamCatches.Entry { name = name, weight = weight });
                if (e.prefab == null) e.prefab = prefab;
            }
            c.entries = list.ToArray();
            if (made) AssetDatabase.CreateAsset(c, path);
            else EditorUtility.SetDirty(c);
            return c;
        }

        // ------------------------------------------------------------------------------------------------ nests and pond

        private static void Nests(Transform t)
        {
            var bench = new D();
            bench.Box(new Vector3(0f, 0.53f, 0f), new Vector3(1.75f, 0.06f, 0.5f), D.Wood, 0.85f, 0.45f);
            foreach (float x in new[] { -0.75f, 0f, 0.75f }) bench.Box(new Vector3(x, 0.25f, 0f), new Vector3(0.09f, 0.5f, 0.34f), D.Brown, 0.7f, 0.3f);
            K.Solid(K.Shape(t, "Bench", K.Save("Dream_Nest_Bench", bench)), 14);
            foreach (float x in new[] { -0.6f, 0f, 0.6f }) K.Child(t, "Keep Clear", new Vector3(x, 0f, 0f)).AddComponent<DreamBlock>().radius = 0.36f;
            for (int i = 0; i < 3; i++)
            {
                var n = K.Child(t, "Nest " + (i + 1), new Vector3((i - 1) * 0.58f, 0.56f, 0f));
                var look = K.Model(n.transform, "Look", K.M + "Lair/Lair_Nest_Twigs.fbx", 0.5f, default, new Vector3(0f, i * 70f, 0f), false, K.LookOf(K.P + "Lair/Lair_Nest.prefab"));
                K.Centre(look, true);
                var m = new D();
                m.Lathe(10, new[] { D.Lavender, D.GlowPeach, D.Moss }[i], 0.5f, 0.75f, new Vector2(0.17f, 0.03f), new Vector2(0.14f, 0.055f), new Vector2(0f, 0.05f));
                K.Shape(n.transform, "Cushion", K.Save("Dream_Nest_Cushion_" + (i + 1), m));
                var nest = n.AddComponent<DreamNest>();
                nest.place = K.Place(n.transform, "Place", new Vector3(0f, 0.09f, 0f), new Vector3(0f, 180f, 0f));
                nest.keepSounds = K.Clips("bubble_pop_1");
            }
            // What it is, in words: these stay only until the player goes home.
            var sign = new D();
            foreach (float x in new[] { -0.42f, 0.42f }) sign.Stick(new Vector3(x, 0f, 0.3f), new Vector3(x, 1.36f, 0.3f), 0.03f, 0.025f, 6, D.Brown);
            sign.Box(new Vector3(0f, 1.17f, 0.28f), new Vector3(1.06f, 0.32f, 0.04f), D.Wood, 0.95f, 0.6f);
            K.Shape(t, "Sign", K.Save("Dream_Nest_Sign", sign));
            Words(t, "Words", "NAP NESTS\n<size=62%>for this visit only</size>", new Vector3(0f, 1.17f, 0.256f), 1f, 0.3f, 1.05f, new Color(0.24f, 0.12f, 0.07f));
        }

        private const string Font = "Assets/Fonts/socake/Socake SDF.asset";

        private static TextMeshPro Words(Transform parent, string name, string text, Vector3 at, float wide, float high, float size, Color colour)
        {
            var go = K.Child(parent, name, at);
            var w = go.AddComponent<TextMeshPro>();
            var font = K.Load<TMP_FontAsset>(Font);
            if (font != null) w.font = font;
            w.rectTransform.sizeDelta = new Vector2(wide, high);
            w.fontSize = size;
            w.alignment = TextAlignmentOptions.Center;
            w.color = colour;
            w.text = text;
            return w;
        }

        private static void Pond(Transform t)
        {
            const float r = 0.82f;
            var m = new D();
            m.Lathe(20, D.GlowBlue, 0.0f, 0.12f, new Vector2(r, 0.2f), new Vector2(r * 0.5f, 0.21f), new Vector2(0f, 0.212f));
            for (int i = 0; i < 13; i++)
            {
                float a = i * 360f / 13f, s = 0.17f + 0.05f * Mathf.Sin(i * 2.7f);
                m.Ball(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.12f, r + 0.05f), new Vector3(s * 1.35f, s * 1.05f, s), 9, 6, D.White, 0.55f, 1f);
            }
            foreach (var (x, z, s) in new[] { (0.3f, 0.25f, 0.11f), (-0.35f, -0.1f, 0.085f) }) m.At(new Vector3(x, 0.218f, z)).Lathe(9, D.Lime, 0.6f, 0.8f, new Vector2(s, 0f), new Vector2(0f, 0.006f));
            K.Shape(t, "Pond", K.Save("Dream_Pond", m));
            var c = K.Child(t, "Pond Edge", new Vector3(0f, 0.08f, 0f));
            c.layer = 14;
            var cap = c.AddComponent<CapsuleCollider>();
            cap.radius = r + 0.1f;
            cap.height = 0.1f;
            cap.enabled = false;
            Object.DestroyImmediate(cap);
            c.AddComponent<DreamBlock>().radius = r + 0.2f;
            var p = t.gameObject.AddComponent<DreamPond>();
            p.radius = r * 0.85f;
            p.water = K.Place(t, "Water", new Vector3(0f, 0.22f, 0f));
        }
    }
}
