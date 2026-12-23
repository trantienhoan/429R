using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using D = Game.Dreamland.EditorTools.DreamMesh;
using K = Game.Dreamland.EditorTools.DreamKit;

namespace Game.Dreamland.EditorTools
{
    // The physics range in the east: launcher, bat, bottles, toy shooter, slingshot, blocks, trampoline, furniture to break.
    public static partial class DreamBuild
    {
        /// <summary>A copy of a toy prefab where it lives.</summary>
        private static GameObject Put(Transform parent, GameObject prefab, Vector3 at, Vector3 euler = default, string name = null)
        {
            if (prefab == null) return K.Child(parent, "Missing", at);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = at;
            go.transform.localEulerAngles = euler;
            if (name != null) go.name = name;
            return go;
        }

        private static GameObject Post(Transform parent, string name, Vector3 at, float high = 0.92f)
        {
            var m = new D();
            m.Lathe(8, D.Brown, 0.3f, 0.75f, new Vector2(0.15f, 0f), new Vector2(0.11f, 0.05f), new Vector2(0.055f, 0.09f), new Vector2(0.05f, high));
            var p = K.Shape(parent, name, K.Save("Dream_Post_" + Mathf.RoundToInt(high * 100f), m), at);
            K.Solid(p, 14);
            return p;
        }

        /// <summary>A round button on a tilted board, with its sign; a hand near it presses it.</summary>
        private static DreamTouch RoundButton(Transform parent, string name, Vector3 at, Vector3 euler, float r, int column, System.Action<D> icon, params string[] sounds)
        {
            var m = new D();
            m.At(Vector3.zero, new Vector3(-90f, 0f, 0f)).Lathe(14, column, 0.55f, 0.92f, new Vector2(r, 0f), new Vector2(r * 0.94f, r * 0.45f), new Vector2(r * 0.8f, r * 0.55f), new Vector2(0f, r * 0.55f));
            m.At(new Vector3(0f, 0f, -r * 0.55f - 0.003f));
            icon(m);
            var go = K.Shape(parent, name, K.Save("Dream_Button_" + name.Replace(' ', '_'), m), at, euler);
            return K.Touch(go, r + 0.045f, r + 0.02f, sounds);
        }

        private static GameObject Ball() => K.Toy("Dream_Ball", go => K.Centre(K.Model(go.transform, "Look", K.M + "PlayGround/Ball_Yellow.fbx", 0.13f), false), 0.15f,
            new[] { "bubble_pop_1" }, true, go =>
            {
                Bouncy(go, 0.62f);
                var toy = go.GetComponent<DreamToy>();
                toy.knockVolume = 0.25f;
                toy.knockPitch = new Vector2(0.7f, 0.85f);
                // It comes in slowly enough to catch; drag would drop it short.
                go.GetComponent<Rigidbody>().linearDamping = 0f;
            });

        private static void Bouncy(GameObject go, float bounce)
        {
            string path = $"{K.Root}/Materials/Dream_Bounce_{Mathf.RoundToInt(bounce * 100f)}.asset";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (mat == null)
            {
                mat = new PhysicsMaterial { bounciness = bounce, dynamicFriction = 0.4f, staticFriction = 0.4f, bounceCombine = PhysicsMaterialCombine.Maximum };
                AssetDatabase.CreateAsset(mat, path);
            }
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.sharedMaterial = mat;
        }

        /// <summary>A breakable toy out of a model and its broken twin, both as big as in the rooms (or Size).</summary>
        private static GameObject Breakable(string name, string whole, string broken, float mass, float breakSpeed, float backAfter, string[] knocks, string[] breaks, float size = 0f) =>
            K.Toy("Dream_" + name, go =>
            {
                var w = K.Model(go.transform, "Whole", whole, size);
                var b = K.Model(go.transform, "Broken", broken, size);
                // Both stand on their middle.
                K.Centre(w, true);
                K.Centre(b, true);
                b.SetActive(false);
                var box = K.Bounds(w);
                var c = go.AddComponent<BoxCollider>();
                c.center = box.center;
                c.size = box.size * 0.96f;
            }, mass, knocks, false, go =>
            {
                var x = go.AddComponent<DreamBreakable>();
                x.whole = go.transform.Find("Whole").gameObject;
                x.broken = go.transform.Find("Broken").gameObject;
                x.breakSpeed = breakSpeed;
                x.backAfter = backAfter;
                x.breakSounds = K.Clips(breaks);
                x.backSounds = K.Clips("bubble_pop_1");
            });

        private static void Range(Transform t)
        {
            var range = t.gameObject.AddComponent<DreamRange>();
            string[] glass = { "glass_break_1", "glass_break_2", "glass_break_3" }, clink = { "glass_hit_1", "glass_hit_2", "glass_hit_3" };
            string[] wood = { "wood_furniture_break_1", "wood_furniture_break_2", "wood_furniture_break_3" }, knock = { "wood_get_hit_1", "wood_get_hit_2" };

            // The plate, with room for feet on both sides of it.
            var plate = new D();
            plate.At(new Vector3(0f, 0.012f, 0f), new Vector3(90f, 0f, 0f)).Plate(new Vector2[] { new(-0.22f, 0.2f), new(0.22f, 0.2f), new(0.22f, -0.04f), new(0f, -0.24f), new(-0.22f, -0.04f) }, 0.02f, D.White, 0.95f, 0.6f);
            foreach (int s in new[] { -1, 1 })
                foreach (float z in new[] { -0.16f, 0.16f })
                    plate.At(new Vector3(s * 0.62f, 0.008f, z), new Vector3(0f, s * -8f, 0f)).Ball(Vector3.zero, new Vector3(0.13f, 0.012f, 0.06f), 8, 4, D.Cream, 0.6f, 0.8f);
            K.Shape(t, "Plate", K.Save("Dream_Plate", plate));
            var over = K.Place(t, "Plate Middle", Vector3.zero, new Vector3(0f, 180f, 0f));

            // ---------------------------------------------------------------- the launcher: a pumpkin with a wide mouth on wheels
            var launcher = K.Child(t, "Launcher", new Vector3(1.15f, 0f, 4.5f), new Vector3(0f, 180f + 14f, 0f));
            var cart = new D();
            cart.Box(new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.1f, 0.7f), D.Wood, 0.8f, 0.4f);
            foreach (int s in new[] { -1, 1 })
            {
                cart.At(Vector3.zero).Box(new Vector3(s * 0.25f, 0.6f, 0f), new Vector3(0.07f, 0.34f, 0.3f), D.Brown, 0.8f, 0.4f, 0.03f);
                foreach (float z in new[] { -0.22f, 0.22f })
                    cart.At(new Vector3(s * 0.37f, 0.24f, z), new Vector3(0f, 0f, 90f)).Lathe(11, D.DarkWood, 0.5f, 0.9f, new Vector2(0f, -0.035f), new Vector2(0.22f, -0.035f), new Vector2(0.24f, 0f), new Vector2(0.22f, 0.035f), new Vector2(0f, 0.035f));
            }
            var cartGo = K.Shape(launcher.transform, "Cart", K.Save("Dream_Launcher_Cart", cart));
            var body = cartGo.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.6f, -0.05f);
            body.size = new Vector3(0.75f, 1.2f, 0.8f);
            cartGo.layer = 14;
            var head = K.Child(launcher.transform, "Head", new Vector3(0f, 0.92f, 0f), new Vector3(-12f, 0f, 0f));
            K.Centre(K.Model(head.transform, "Pumpkin", K.M + "Bedroom_Stuffs/pumpkin_1.fbx", 0.62f), false);
            K.Shape(head.transform, "Eyes", K.Save("Dream_Launcher_Eyes", FaceShape(0.31f, false, false, 0.15f).At(Vector3.zero)), new Vector3(0f, 0.07f, 0f));
            var mouth = new D();
            mouth.At(new Vector3(0f, 0f, 0f), new Vector3(90f, 0f, 0f)).Lathe(12, D.Brown, 0.35f, 0.85f, new Vector2(0.09f, 0f), new Vector2(0.12f, 0.16f), new Vector2(0.15f, 0.2f), new Vector2(0.12f, 0.2f), new Vector2(0.085f, 0.06f), new Vector2(0f, 0.05f));
            var mouthGo = K.Shape(head.transform, "Mouth", K.Save("Dream_Launcher_Mouth", mouth), new Vector3(0f, -0.06f, 0.24f));
            K.Child(launcher.transform, "Keep Clear").AddComponent<DreamBlock>().radius = 0.6f;

            // The buttons: one, slow and steady, stop.
            var post = Post(t, "Button Post", new Vector3(-0.95f, 0f, 0.55f));
            var board = K.Child(t, "Button Board", new Vector3(-0.95f, 0.98f, 0.53f), new Vector3(38f, 0f, 0f));
            K.Shape(board.transform, "Board", K.Save("Dream_Button_Board", new D().Box(new Vector3(0f, 0f, 0.02f), new Vector3(0.62f, 0.24f, 0.035f), D.Wood, 0.85f, 0.5f)));
            static void Dot(D m, float x) => m.Ball(new Vector3(x, 0f, 0f), new Vector3(0.014f, 0.014f, 0.006f), 8, 4, D.White, 0.9f, 1f);
            var one = RoundButton(board.transform, "One Ball", new Vector3(-0.2f, 0f, 0f), default, 0.068f, D.Gold, m => Dot(m, 0f), "bubble_pop_1");
            var slow = RoundButton(board.transform, "Slow Pitches", new Vector3(0f, 0f, 0f), default, 0.068f, D.Leaf, m => { Dot(m, -0.034f); Dot(m, 0f); Dot(m, 0.034f); }, "bubble_pop_1");
            var stop = RoundButton(board.transform, "Stop", new Vector3(0.2f, 0f, 0f), default, 0.075f, D.Red, m => m.Box(Vector3.zero, new Vector3(0.055f, 0.055f, 0.008f), D.White, 1f, 0.9f), "wood_get_hit_1");
            K.Child(post.transform, "Keep Clear").AddComponent<DreamBlock>().radius = 0.35f;

            var l = launcher.AddComponent<DreamLauncher>();
            l.ballPrefab = Ball();
            l.mouth = K.Place(mouthGo.transform, "Ball Out", new Vector3(0f, 0f, 0.26f));
            l.plate = over;
            l.swells = head.transform;
            l.one = one;
            l.slow = slow;
            l.stop = stop;
            l.warnSounds = new[] { K.Own("Fuse_Fizz") };
            l.launchSounds = K.Clips("bubble_pop_1");

            // ---------------------------------------------------------------- the bottles, behind it
            var shelf = new D();
            foreach (float x in new[] { -1.25f, 1.25f }) shelf.Box(new Vector3(x, 0.78f, 0f), new Vector3(0.09f, 1.56f, 0.32f), D.Brown, 0.8f, 0.35f);
            foreach (float y in new[] { 0.9f, 1.5f }) shelf.Box(new Vector3(0f, y, 0f), new Vector3(2.62f, 0.05f, 0.34f), D.Wood, 0.85f, 0.5f);
            shelf.Stick(new Vector3(-1.25f, 0.15f, 0.12f), new Vector3(1.25f, 0.85f, 0.12f), 0.03f, 0.03f, 5, D.Brown);
            var shelfGo = K.Shape(t, "Bottle Shelf", K.Save("Dream_Bottle_Shelf", shelf), new Vector3(-0.35f, 0f, 6.1f));
            foreach (var (c, size) in new[] { (new Vector3(-1.25f, 0.78f, 0f), new Vector3(0.09f, 1.56f, 0.32f)), (new Vector3(1.25f, 0.78f, 0f), new Vector3(0.09f, 1.56f, 0.32f)), (new Vector3(0f, 0.9f, 0f), new Vector3(2.62f, 0.05f, 0.34f)), (new Vector3(0f, 1.5f, 0f), new Vector3(2.62f, 0.05f, 0.34f)) })
            {
                var b = shelfGo.AddComponent<BoxCollider>();
                b.center = c;
                b.size = size;
            }
            shelfGo.layer = 14;
            foreach (float x in new[] { -0.7f, 0.7f }) K.Child(shelfGo.transform, "Keep Clear", new Vector3(x, 0f, 0f)).AddComponent<DreamBlock>().radius = 0.6f;
            var targets = new List<DreamBreakable>();
            string[] from = { "Bedroom_Stuffs/Empty_Bottle_1", "Bedroom_Stuffs/Empty_Bottle_2", "Bedroom_Stuffs/Empty_Bottle_3", "Livingroom_Stuffs/Empty_Bottle_4", "Livingroom_Stuffs/Empty_Bottle_5" };
            for (int i = 0; i < 6; i++)
            {
                int n = i % 5;
                var bottle = Breakable("Bottle_" + (n + 1), K.M + from[n] + ".fbx", K.M + $"Bedroom_Stuffs/Furniture_Drops/Empty_Bottle_{n + 1}_Drop.fbx", 0.3f, 2.2f, 8f, clink, glass);
                var go = Put(shelfGo.transform, bottle, new Vector3(i < 3 ? (i - 1) * 0.78f : (i - 4) * 0.78f + 0.2f, i < 3 ? 0.926f : 1.526f, 0f), new Vector3(0f, i * 50f, 0f), "Bottle " + (i + 1));
                targets.Add(go.GetComponent<DreamBreakable>());
            }

            // ---------------------------------------------------------------- bat and shooter on a rack by the plate
            var rack = new D();
            rack.Box(new Vector3(0f, 0.72f, 0f), new Vector3(1.15f, 0.05f, 0.42f), D.Wood, 0.85f, 0.45f);
            foreach (float x in new[] { -0.48f, 0.48f }) foreach (float z in new[] { -0.14f, 0.14f }) rack.Box(new Vector3(x, 0.35f, z), new Vector3(0.07f, 0.7f, 0.07f), D.Brown, 0.75f, 0.35f);
            foreach (float x in new[] { -0.4f, 0.12f }) rack.Box(new Vector3(x, 0.765f, -0.1f), new Vector3(0.05f, 0.05f, 0.16f), D.Brown, 0.8f, 0.5f);
            var rackGo = K.Shape(t, "Rack", K.Save("Dream_Range_Rack", rack), new Vector3(1.75f, 0f, 0.1f), new Vector3(0f, 90f, 0f));
            K.Box(rackGo).gameObject.layer = 14;
            K.Child(rackGo.transform, "Keep Clear").AddComponent<DreamBlock>().radius = 0.6f;
            var batMat = K.LookOf(K.P + "Weapon/Weapon_Baseball_Bat.prefab");
            var bat = K.Toy("Dream_Bat", go =>
            {
                K.Model(go.transform, "Look", K.M + "Weapons/Weapon_Baseball_Bat.fbx", 0f, default, default, false, batMat);
                // Fatter than it looks at the hitting end: a fair swing should meet the ball.
                void Cap(float y, float h, float r) { var c = go.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, y, 0f); c.height = h; c.radius = r; }
                Cap(0.2f, 0.4f, 0.03f);
                Cap(0.6f, 0.56f, 0.085f);
            }, 1.2f, new[] { "wood_get_hit_1", "wood_get_hit_2" }, false, go =>
            {
                K.HeldAt(go, new Vector3(0f, 0.12f, 0f), new Quaternion(0.13040188f, -0.005693471f, -0.043246232f, -0.9905012f));
                var toy = go.GetComponent<DreamToy>();
                toy.stillAtHome = true;
                toy.homeAfter = 30f;
                var x = go.AddComponent<DreamBat>();
                x.tip = K.Place(go.transform, "Tip", new Vector3(0f, 0.66f, 0f));
                x.hitSounds = K.Clips("bat_hit_1", "bat_hit_2", "bat_hit_3");
            });
            var batGo = Put(rackGo.transform, bat, new Vector3(-0.45f, 0.86f, -0.1f), new Vector3(0f, 0f, -90f), "Bat");
            batGo.GetComponent<DreamBat>().targets = targets.ToArray();

            var shotMesh = K.Save("Dream_Shot", new D().Ball(Vector3.zero, Vector3.one, 8, 6, D.GlowOrange, 0.75f, 0.98f));
            var shooter = K.Toy("Dream_Shooter", go => K.Model(go.transform, "Look", FindModel("Boong_Bone_Gun"), 0f), 0.7f, new[] { "wood_get_hit_2" }, false, go =>
            {
                var look = go.transform.Find("Look");
                var b = K.Bounds(look.gameObject);
                K.HeldAt(go, new Vector3(0f, b.min.y + 0.07f, b.min.z + 0.12f), Quaternion.identity);
                var toy = go.GetComponent<DreamToy>();
                toy.stillAtHome = true;
                toy.homeAfter = 30f;
                var x = go.AddComponent<DreamShooter>();
                x.muzzle = K.Place(go.transform, "Muzzle", new Vector3(0f, b.max.y - 0.15f, b.max.z + 0.02f));
                x.shotMesh = shotMesh;
                x.shotMaterials = new[] { K.Palette };
                x.shotSize = 0.045f;
                x.kicks = look;
                x.shotSounds = K.Clips("bubble_pop_1");
                x.hitSounds = K.Clips("bubble_pop_1");
            });
            Put(rackGo.transform, shooter, new Vector3(-0.1f, 0.93f, 0.12f), new Vector3(0f, 90f, 0f), "Toy Shooter");

            K.Lamp(t, "Range Light", new Vector3(-1.4f, 3.2f, 3f), new Color(1f, 0.78f, 0.5f), 4.5f, 8.5f);

            // ---------------------------------------------------------------- the restore button: green, with the round arrow
            Post(t, "Restore Post", new Vector3(-1.75f, 0f, 0.1f), 1f);
            var arrow = new System.Action<D>(m =>
            {
                m.Ring(Vector3.zero, 0.05f, 0.012f, 12, 4, D.White, 0.9f, 1f, 60f, 340f);
                m.At(new Vector3(0.047f, 0.034f, -0.105f * 0.55f - 0.003f), new Vector3(0f, 0f, -52f)).Plate(new Vector2[] { new(-0.032f, 0f), new(0.032f, 0f), new(0f, -0.045f) }, 0.012f, D.White, 1f);
            });
            range.button = RoundButton(t, "Restore Button", new Vector3(-1.75f, 1.08f, 0.07f), new Vector3(28f, 0f, 0f), 0.105f, D.Lime, arrow, "bubble_pop_1");
            range.button.rest = 1.2f;
            range.doneSounds = new[] { K.Own("Bell_Ding") };

            // ---------------------------------------------------------------- the slingshot
            var sling = K.Child(t, "Slingshot", new Vector3(-6f, 0f, -0.4f));
            var fork = new D();
            fork.Stick(new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.72f, 0f), 0.14f, 0.11f, 8, D.Brown);
            foreach (int s in new[] { -1, 1 })
            {
                fork.Stick(new Vector3(0f, 0.66f, 0f), new Vector3(s * 0.34f, 0.98f, 0f), 0.1f, 0.08f, 7, D.Brown);
                fork.Stick(new Vector3(s * 0.33f, 0.95f, 0f), new Vector3(s * 0.4f, 1.42f, 0f), 0.08f, 0.055f, 7, D.Brown);
                fork.Ring(new Vector3(s * 0.392f, 1.34f, 0f), 0.001f, 0.075f, 6, 5, D.Lavender);
            }
            fork.Lathe(9, D.Stone, 0.3f, 0.75f, new Vector2(0.4f, 0f), new Vector2(0.32f, 0.1f), new Vector2(0.12f, 0.14f));
            K.Solid(K.Shape(sling.transform, "Fork", K.Save("Dream_Slingshot_Fork", fork)), 14);
            var pouchMesh = new D();
            // (Open towards the fork, the ball in front of it.)
            pouchMesh.At(new Vector3(0f, 0f, -0.075f), new Vector3(90f, 0f, 0f)).Lathe(10, D.Red, 0.45f, 0.85f, new Vector2(0f, 0f), new Vector2(0.07f, 0.012f), new Vector2(0.115f, 0.055f), new Vector2(0.105f, 0.06f), new Vector2(0.06f, 0.03f), new Vector2(0f, 0.022f));
            var pouch = K.Shape(sling.transform, "Pouch", K.Save("Dream_Slingshot_Pouch", pouchMesh), new Vector3(0f, 1.22f, -0.08f));
            var x2 = sling.AddComponent<DreamSlingshot>();
            x2.pouch = K.Handle(pouch, 0.17f);
            x2.fork = K.Place(sling.transform, "Fork Middle", new Vector3(0f, 1.3f, 0f));
            x2.tipLeft = K.Place(sling.transform, "Tip Left", new Vector3(-0.392f, 1.34f, 0f));
            x2.tipRight = K.Place(sling.transform, "Tip Right", new Vector3(0.392f, 1.34f, 0f));
            var band = K.Child(sling.transform, "Band").AddComponent<LineRenderer>();
            band.positionCount = 3;
            band.useWorldSpace = true;
            band.widthMultiplier = 0.03f;
            band.numCornerVertices = 2;
            band.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            band.sharedMaterial = K.Mat("Dream_Band_Mat", "Universal Render Pipeline/Simple Lit", m => m.SetColor("_BaseColor", new Color(0.75f, 0.2f, 0.16f)));
            band.SetPositions(new[] { new Vector3(-0.39f, 1.34f, 0f), new Vector3(0f, 1.22f, -0.08f), new Vector3(0.39f, 1.34f, 0f) });
            x2.band = band;
            var dotMesh = K.Save("Dream_Dot", new D().Ball(Vector3.zero, Vector3.one, 6, 4, D.GlowYellow, 0.9f, 1f));
            var dots = new Transform[16];
            for (int i = 0; i < dots.Length; i++)
            {
                var d = K.Shape(sling.transform, "Dot " + (i + 1), dotMesh);
                d.transform.localScale = Vector3.one * Mathf.Lerp(0.032f, 0.014f, i / 15f);
                d.SetActive(false);
                dots[i] = d.transform;
            }
            x2.dots = dots;
            x2.ballPrefab = K.Toy("Dream_Pumpkin_Ball", go => K.Centre(K.Model(go.transform, "Look", K.M + "Bedroom_Stuffs/pumpkin_1.fbx", 0.2f), false), 0.45f, knock, true, go => Bouncy(go, 0.35f));
            x2.shootSounds = K.Clips("bat_hit_2");
            x2.stretchSounds = new[] { K.Own("Boot_Squeak") };
            x2.loadSounds = K.Clips("bubble_pop_1");
            K.Child(sling.transform, "Keep Clear").AddComponent<DreamBlock>().radius = 0.75f;

            // ---------------------------------------------------------------- things to knock over
            var stand = new D();
            StumpShape(stand, 0.44f, 0.36f);
            var standGo = K.Shape(t, "Block Stump", K.Save("Dream_Block_Stump", stand), new Vector3(-6.1f, 0f, 4.7f));
            K.Solid(standGo, 14);
            standGo.AddComponent<DreamBlock>().radius = 0.6f;
            var block = K.Toy("Dream_Block", go =>
            {
                // The model is a layer of three: one of them.
                var look = K.Model(go.transform, "Look", K.M + "Bedroom_Stuffs/Jenga_Block_Wood.fbx", 0.45f);
                PrefabUtility.UnpackPrefabInstance(look.transform.GetChild(0).gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var three = look.GetComponentsInChildren<Renderer>();
                for (int i = 1; i < three.Length; i++) Object.DestroyImmediate(three[i].gameObject);
                K.Centre(look, true);
            }, 0.5f, knock);
            var bb = K.Bounds(block);
            bool alongX = bb.size.x > bb.size.z;
            float wide = Mathf.Min(bb.size.x, bb.size.z), high = bb.size.y;
            for (int i = 0; i < 12; i++)
            {
                int row = i / 3, n = i % 3 - 1;
                bool cross = row % 2 == 1;
                var at = new Vector3(cross ? 0f : n * (wide + 0.004f), 0.365f + row * (high + 0.0015f), cross ? n * (wide + 0.004f) : 0f);
                Put(standGo.transform, block, at, new Vector3(0f, cross == alongX ? 0f : 90f, 0f), "Block " + (i + 1));
            }

            var tramp = K.Child(t, "Trampoline", new Vector3(-3.9f, 0.36f, 2.6f));
            var frame = new D();
            frame.At(Vector3.zero, new Vector3(90f, 0f, 0f)).Ring(Vector3.zero, 0.62f, 0.05f, 18, 6, D.Lavender);
            for (int i = 0; i < 6; i++) { var a = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward; frame.At(Vector3.zero).Stick(a * 0.68f + Vector3.down * 0.36f, a * 0.62f, 0.035f, 0.035f, 5, D.Brown); }
            K.Shape(tramp.transform, "Frame", K.Save("Dream_Trampoline_Frame", frame));
            var cloth = new D();
            cloth.Lathe(18, D.GlowPurple, 0.55f, 0.75f, new Vector2(0.6f, 0f), new Vector2(0.4f, -0.028f), new Vector2(0.2f, -0.045f), new Vector2(0f, -0.05f));
            var clothGo = K.Shape(tramp.transform, "Cloth", K.Save("Dream_Trampoline_Cloth", cloth));
            var tc = tramp.AddComponent<BoxCollider>();
            tc.center = new Vector3(0f, -0.06f, 0f);
            tc.size = new Vector3(1.12f, 0.1f, 1.12f);
            tramp.layer = 14;
            var tr = tramp.AddComponent<DreamTrampoline>();
            tr.cloth = clothGo.transform;
            tr.sounds = new[] { K.Own("Spring_Boing") };
            tramp.AddComponent<DreamBlock>().radius = 0.8f;

            string drops = K.M + "Bedroom_Stuffs/Furniture_Drops/";
            Put(t, Breakable("Stool", K.M + "Livingroom_Stuffs/LivingRoom_Stool.fbx", drops + "LivingRoom_Stool_Drop.fbx", 2f, 3f, 9f, knock, wood), new Vector3(-3.1f, 0.005f, 4.9f), new Vector3(0f, 20f, 0f), "Stool");
            Put(t, Breakable("Crate", K.M + "Livingroom_Stuffs/Wood_Box.fbx", drops + "Wood_Box_Drop.fbx", 2.4f, 3f, 9f, knock, wood), new Vector3(-4.3f, 0.005f, 5.5f), new Vector3(0f, -12f, 0f), "Crate");
            Put(t, Breakable("Box_1", K.M + "Bedroom_Stuffs/Paper_Box_1.fbx", drops + "Paper_Box_1_Drop.fbx", 0.8f, 2.4f, 9f, new[] { "wood_get_hit_2" }, wood), new Vector3(-4.3f, 0.5f, 5.5f), new Vector3(0f, 30f, 0f), "Box On The Crate");
            Put(t, Breakable("Barrel", K.M + "Livingroom_Stuffs/Wood_Barrel.fbx", drops + "Wood_Barrel_Drop.fbx", 3f, 3.2f, 9f, knock, wood), new Vector3(-7.6f, 0.005f, 4.2f), default, "Barrel");
        }

        private static string FindModel(string file)
        {
            foreach (string g in AssetDatabase.FindAssets(file + " t:Model", new[] { "Assets/Models" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == file) return p;
            }
            return "Assets/Models/" + file + ".fbx";
        }

        static partial void MoreStations()
        {
            Stations.Add(new("Physics Range", 5.4f, -4.8f, 90f, Range));
            EvenMoreStations();
        }

        static partial void EvenMoreStations();
    }
}
