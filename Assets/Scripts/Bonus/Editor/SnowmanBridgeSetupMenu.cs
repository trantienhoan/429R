using System.Collections.Generic;
using Game.Gates;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.Bonus.Editor
{
    /// <summary>
    /// Tools > 429 Game > Gates > Set Up Snowman Bridge (user 2026-12-10: "Daruma Bridge game, let's move it to the end of
    /// Gate 2, boxing game, change the Daruma at the end = a snowman, if Player move and get caught by the Daruma, a rocket
    /// punch would fly and hit Player, make it flashy"). Re-runnable, prefabs only (never the scene or GAMESTAGES):
    /// - Prefabs/Bonus/Snowman_Bridge: a COPY of Special_Stage_3 (made once; Special Stage 3 stays as it is), its Giant
    ///   Slime host swapped for a snowman built from Themes/Christmas/Models/Snowman_Boss_Parts (the snowman boss's own
    ///   parts, Xmas_Palette_Mat), its right fist the rocket (Prefabs/Bonus/Snowman_Rocket_Fist: that fist centred, a
    ///   flame trail), snow puffs, a flash and a blast; the sign says Snowman Bridge. Once the host is a snowman a re-run
    ///   only fills empty links (hand changes stay); "Remake Snowman Host" builds it again. His arms are filled with
    ///   snowballs (Snow Arm Chain, Always Fill; measured again every run).
    ///   He punches for real (Snowman Arms: the snowman boss's punch_L / punch_R clips move his elbows and fists), left
    ///   and right in turn; at full stretch the arm keeps stretching like rubber out to what he punches, then snaps back
    ///   (user: "like Luffy"; the fly-off rocket is only the fallback). Six slime racers (Daruma Racers: the
    ///   Giant Slime in Flying_Slime_Mat, leaving paint on the snow) and a Christmas roadside (Xmas Roadside: candy canes,
    ///   bulbs, pines, the small tree, gifts; looks only, made again every run) go on the bridge.
    /// - Prefabs/Gates/Boxing_Gate: its Snowman Bridge = the copy (after the Super Man's pieces; a win +3 pieces).
    /// "Snowman Bridge Off" empties the gate's link (the prefabs stay).
    /// </summary>
    public static class SnowmanBridgeSetupMenu
    {
        private const string SourcePath = "Assets/Prefabs/Bonus/Special_Stage_3.prefab";
        private const string BridgePath = "Assets/Prefabs/Bonus/Snowman_Bridge.prefab";
        private const string FistPath = "Assets/Prefabs/Bonus/Snowman_Rocket_Fist.prefab";
        private const string GatePath = "Assets/Prefabs/Gates/Boxing_Gate.prefab";
        private const string PartsPath = "Assets/Themes/Christmas/Models/Snowman_Boss_Parts.fbx";
        internal const string PaletteMatPath = "Assets/Themes/Christmas/Materials/Xmas_Palette_Mat.mat";
        private const string TrailMatPath = "Assets/Materials/Paint_Bees/Paint_Bee_Trail_Mat.mat";
        private const string SnowPuffPath = "Assets/Themes/Christmas/Effects/Snow_Boss_Puff.prefab";
        private const string SnowHitPath = "Assets/Themes/Christmas/Effects/Snow_Boss_Hit.prefab";
        private const string FlashPath = "Assets/Lana Studio/Hyper Casual FX/Prefabs/Flash/Flash_round_yellow.prefab";
        private const string BlastPath = "Assets/Lana Studio/Hyper Casual FX/Prefabs/Confetti/Hit_Blast.prefab";
        private const string FireSoundPath = "Assets/Audio/Kenney Audio/kenney_sci-fi-sounds/Audio/thrusterFire_000.ogg";
        private const string HitSoundPath = "Assets/Audio/SFX/explosion_medium_1.wav";
        private const string WhooshPath = "Assets/Audio/SFX/whoosh.wav";
        private const string HostName = "Snowman Host";

        // The path (user 2026-12-10: "make the path in Daruma game bigger"; picked 4 m): the bridge 1.4 -> 4 m wide, the
        // start platform 3.2 -> 5.2 m (the player and 6 racers side by side), their glow and fall edges moved out with them.
        private const float BridgeWidth = 4f;
        private const float StartWidth = 5.2f;
        // Snow on the path (user 2026-12-10: "make the road path snowy also"): a copy of the rooftop gates' snow-on-top stone
        // (429/Xmas Snow Lit) with the concrete's own textures: snow on every floor top, the concrete shows on the sides.
        private const string ConcretePath = "Assets/Materials/Concrete_Mat.mat";
        internal const string GateSnowPath = "Assets/Themes/Christmas/Materials/Rooftop_Gate_Snow_Mat_Xmas.mat";
        internal const string BridgeSnowPath = "Assets/Themes/Christmas/Materials/Snowman_Bridge_Snow_Mat_Xmas.mat";
        private static readonly string[] SnowyParts = { "Bridge", "Start Platform", "Host Platform", "Back Wall", "Start Wall L", "Start Wall R" };
        // The slime racers (Daruma Racers).
        // The racers: the Giant Slime (the user's "old slime model"), in the slimes' own glossy jelly paint (Flying_Slime_Mat:
        // 429/Slime Lit, the paint + glow maps; the racer's colour goes on it), as the PlayGround slimes wear it.
        private const string SlimeModelPath = "Assets/Models/Enemies/Giant_Slime.fbx";
        private const string SlimeBodyMatPath = "Assets/Materials/Flying_Slime/Flying_Slime_Mat.mat";
        // The snowman's real punches: the boss's rig and its punch clips (Snowman Arms).
        private const string BossRigPath = "Assets/Models/Enemies/Pumpkin_Boss_Z.fbx";
        private const string BossBrainPath = "Assets/Prefabs/Enemies/Pumpkin_Boss_Z_Brain.controller";
        // The Christmas roadside (user 2026-12-10, "improve the path/road's look": the back road's Christmas props).
        private const string RoadsideName = "Xmas Roadside";
        private const string StartAreaName = "Start Area";
        // The candy cane model has a flared foot (its bottom 13%): that much of each cane goes under the snow
        // (user 2026-12-10: "make the candy cone go under the snow").
        internal const float CaneSink = 0.13f;
        private const string StartLineMeshPath = "Assets/Themes/Christmas/Snowman_Bridge_Start_Line.asset";
        private const string StartRugMeshPath = "Assets/Themes/Christmas/Snowman_Bridge_Start_Rug.asset";
        internal const string DecorPath = "Assets/Themes/Christmas/Decor/";
        internal const string BulbGlowPath = "Assets/Data/Effects/Back Road Lamp Glow.mat";
        private const string BulbMeshPath = "Assets/Themes/Christmas/Snowman_Bridge_Bulbs.asset";
        internal static readonly string[] PinePaths =
        {
            "Assets/BallValley/Resources/BALLS/Map/Pine_Tall.fbx", "Assets/BallValley/Resources/BALLS/Map/Pine_Short.fbx",
        };
        private const string PaintSplatMatPath = "Assets/Materials/Paint_Bees/Paint_Floor_Splat_Mat.mat";
        private const string Sfx = "Assets/Audio/SFX/";

        // The snowman's size (its parts are 2.74 m tall: x1.5 = about 4.1 m, the old slime host was 3.5 m) and where its
        // head turns (the neck, in the parts' own space).
        private const float SnowScale = 1.5f;
        private const float BaseLift = 0.17f;
        private const float NeckY = 1.72f;
        private static readonly string[] HeadParts = { "Snowman_Head", "Snowman_Eyes", "Snowman_Brows", "Snowman_Mouth", "Snowman_Nose", "Snowman_Hat" };

        private const string Rules =
            "<size=140%><color=#FF9EE5>SNOWMAN BRIDGE</color></size>\nWalk while he <color=#7FFFD4>SINGS</color>.\n" +
            "<color=#FF6B5E>FREEZE</color> when he LOOKS!\nTouch the Snowman\nbefore time runs out:\n" +
            "<color=#B8FF8C>+3 pieces of the Seed</color>\n<color=#D08CFF>PURPLE</color> slimes grab: keep away!";

        [MenuItem("Tools/429 Game/Gates/Set Up Snowman Bridge")]
        public static void SetUp() => Build(false);

        [MenuItem("Tools/429 Game/Gates/Remake Snowman Host")]
        public static void Remake() => Build(true);

        [MenuItem("Tools/429 Game/Gates/Snowman Bridge Racers Off")]
        private static void RacersOff()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Snowman Bridge] Stop Play mode first."); return; }
            var root = PrefabUtility.LoadPrefabContents(BridgePath);
            try
            {
                var racers = root.GetComponent<DarumaRacers>();
                if (racers == null) { Debug.Log("[Snowman Bridge] No racers on it already."); return; }
                Object.DestroyImmediate(racers);
                PrefabUtility.SaveAsPrefabAsset(root, BridgePath);
                Debug.Log("[Snowman Bridge] Racers off: the player crosses alone. Set Up Snowman Bridge puts them back.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Tools/429 Game/Gates/Snowman Bridge Off")]
        public static void Off()
        {
            var root = PrefabUtility.LoadPrefabContents(GatePath);
            try
            {
                var gate = root.GetComponent<BoxingGate>();
                if (gate == null) return;
                var so = new SerializedObject(gate);
                so.FindProperty("snowmanBridge").objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, GatePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Snowman Bridge] Off: the Boxing Gate goes straight out after the Super Man's pieces.");
        }

        private static void Build(bool remakeHost)
        {
            var log = new List<string>();
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(PartsPath);
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatPath);
            if (parts == null || palette == null)
            {
                Debug.LogWarning("[Snowman Bridge] Not set up: missing " + (parts == null ? PartsPath : PaletteMatPath));
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BridgePath) == null)
            {
                if (!AssetDatabase.CopyAsset(SourcePath, BridgePath))
                {
                    Debug.LogWarning("[Snowman Bridge] Could not copy " + SourcePath);
                    return;
                }
                log.Add(BridgePath + " copied from Special_Stage_3");
            }
            var fist = MakeFist(parts, palette, log);

            var root = PrefabUtility.LoadPrefabContents(BridgePath);
            try
            {
                var stage = root.GetComponent<DarumaStage>();
                if (stage == null)
                {
                    log.Add("NO Daruma Stage on " + BridgePath);
                    return;
                }
                var so = new SerializedObject(stage);
                var hostProperty = so.FindProperty("host");
                var oldHost = hostProperty.objectReferenceValue as GiantSlime;
                GiantSlime host = null;
                bool isSnowman = oldHost != null && oldHost.name == HostName;
                if (isSnowman && !remakeHost) host = oldHost;
                else
                {
                    host = MakeHost(oldHost, root.transform, parts, palette);
                    if (oldHost != null) Object.DestroyImmediate(oldHost.gameObject);
                    hostProperty.objectReferenceValue = host;
                    log.Add(isSnowman ? "snowman host remade" : "the Giant Slime host swapped for a snowman");
                }
                so.FindProperty("hostPaint").objectReferenceValue = null;
                so.FindProperty("tintHost").boolValue = false;
                so.FindProperty("stageTitle").stringValue = "SNOWMAN BRIDGE";
                // A flat ambient light while it runs (as Shooting Slimes has): the snowman was near black at night.
                so.FindProperty("ambient").colorValue = new Color(0.5f, 0.52f, 0.62f, 1f);
                Fill(so, "rocketFist", fist);
                ArmChain(host.transform, log);
                Widen(root.transform, log);
                Snow(root.transform, log);
                Racers(root, log);
                Roadside(root.transform, log);
                StartArea(root.transform, palette, log);
                var arm = FindChild(host.transform, "Snowman_Fist.R");
                so.FindProperty("rocketArm").objectReferenceValue = arm != null ? arm.GetComponent<Renderer>() : null;
                if (arm == null) log.Add("no Snowman_Fist.R on the host: the rocket starts at its mouth");
                var armL = FindChild(host.transform, "Snowman_Fist.L");
                so.FindProperty("rocketArmLeft").objectReferenceValue = armL != null ? armL.GetComponent<Renderer>() : null;
                so.FindProperty("arms").objectReferenceValue = Arms(host, log);
                so.FindProperty("punchGap").floatValue = 0.3f;
                // (The punch is the wind-up now: a short rattle at full stretch, then it fires.)
                so.FindProperty("rocketWindUp").floatValue = 0.12f;
                so.FindProperty("rocketFlySize").floatValue = 1.4f;
                // The fist stays on the arm, which stretches out to the target like rubber and snaps back (user 2026-12-10:
                // "like Luffy"); the fly-off rocket is the fallback without Snowman Arms.
                so.FindProperty("stretchPunch").boolValue = true;
                so.FindProperty("stretchSpeed").vector2Value = new Vector2(12f, 32f);
                so.FindProperty("snapBack").floatValue = 0.22f;
                so.FindProperty("stretchSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(WhooshPath);
                // (1.5: user 2026-12-10, "make the wobble a bit stronger".)
                so.FindProperty("rubberWobble").floatValue = 1.5f;
                // He laughs when the player falls off (user 2026-12-10): the Pumpkin Boss's own deep laughs (he's the boss in
                // his Christmas look), in turn.
                var laughs = so.FindProperty("fallLaughs");
                var laughClips = new[] { "pumpkin_boss_laugh_loud.wav", "pumpkin_boss_laugh_2_loud.wav" };
                laughs.arraySize = laughClips.Length;
                for (int i = 0; i < laughClips.Length; i++)
                    laughs.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + laughClips[i]);
                so.FindProperty("fallLaughSeconds").floatValue = 2.2f;
                so.FindProperty("fallLaughVolume").floatValue = 1f;
                // Cartoon hits (user 2026-12-10: "make the fist hit sound more cartoony"; made by
                // Exports/Special_Stages/Cartoon_Punch/make_punch.py from fist_bump_punch + bone_bonk_2 + a boing).
                so.FindProperty("punchHitSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "Snowman_Punch_Cartoon.wav");
                so.FindProperty("punchHitSoundSmall").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "Snowman_Punch_Cartoon_Small.wav");
                Fill(so, "rocketSmoke", AssetDatabase.LoadAssetAtPath<GameObject>(SnowPuffPath));
                Fill(so, "rocketFlash", AssetDatabase.LoadAssetAtPath<GameObject>(FlashPath));
                Fill(so, "rocketFireSound", AssetDatabase.LoadAssetAtPath<AudioClip>(FireSoundPath));
                Fill(so, "rocketHitSound", AssetDatabase.LoadAssetAtPath<AudioClip>(HitSoundPath));
                var hits = so.FindProperty("rocketHitEffects");
                if (hits.arraySize == 0)
                {
                    var effects = new[] { FlashPath, BlastPath, SnowHitPath };
                    foreach (var path in effects)
                    {
                        var effect = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        if (effect == null) continue;
                        hits.InsertArrayElementAtIndex(hits.arraySize);
                        hits.GetArrayElementAtIndex(hits.arraySize - 1).objectReferenceValue = effect;
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                var rules = FindChild(root.transform, "Rules");
                if (rules != null && rules.TryGetComponent(out TMP_Text words))
                {
                    words.text = Rules;
                    // (Six lines on the old five-line board: they shrink to fit.)
                    words.enableAutoSizing = true;
                    words.fontSizeMax = 3f;   // (the old board's size)
                    words.fontSizeMin = 1f;
                    EditorUtility.SetDirty(words);
                }
                // The title ("SNOWMAN BRIDGE") on one line: two would cover the clock under it.
                if (so.FindProperty("statusText").objectReferenceValue is TMP_Text status)
                {
                    status.textWrappingMode = TextWrappingModes.NoWrap;
                    EditorUtility.SetDirty(status);
                }
                root.name = "Snowman_Bridge";
                PrefabUtility.SaveAsPrefabAsset(root, BridgePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            HookGate(log);
            AssetDatabase.SaveAssets();
            Debug.Log("[Snowman Bridge] Set up (prefabs only; no scene save needed):\n- " + string.Join("\n- ", log));
        }

        // The snowman: the boss's parts under Body (it squashes and wobbles), the head's parts under Head Pivot at the neck
        // (it nods as he sings), a Mouth spot in front of the face; a body collider so the player can't walk into him.
        private static GiantSlime MakeHost(GiantSlime old, Transform stageRoot, GameObject parts, Material palette)
        {
            var hostObject = new GameObject(HostName);
            var hostRoot = hostObject.transform;
            hostRoot.SetParent(old != null ? old.transform.parent : stageRoot, false);
            hostRoot.localPosition = old != null ? old.transform.localPosition : new Vector3(0f, 0f, 29f);
            hostRoot.localRotation = old != null ? old.transform.localRotation : Quaternion.Euler(0f, 180f, 0f);
            var giant = hostObject.AddComponent<GiantSlime>();

            var body = new GameObject("Body").transform;
            body.SetParent(hostRoot, false);
            body.localScale = Vector3.one * SnowScale;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(parts, body);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Snowman";
            model.transform.localPosition = new Vector3(0f, BaseLift, 0f);
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = palette;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            var neck = new GameObject("Head Pivot").transform;
            neck.SetParent(model.transform, false);
            neck.localPosition = new Vector3(0f, NeckY, 0f);
            foreach (var name in HeadParts)
            {
                var part = model.transform.Find(name);
                if (part != null) part.SetParent(neck, true);
            }
            var mouthPart = FindChild(neck, "Snowman_Mouth");
            var mouth = new GameObject("Mouth").transform;
            mouth.SetParent(neck, false);
            mouth.position = mouthPart != null && mouthPart.TryGetComponent(out Renderer mouthLook)
                ? mouthLook.bounds.center + hostRoot.forward * 0.25f
                : neck.position + Vector3.up * 0.4f + hostRoot.forward * 0.6f;
            var block = body.gameObject.AddComponent<CapsuleCollider>();
            block.center = new Vector3(0f, 1.3f, 0f);
            block.radius = 0.62f;
            block.height = 2.7f;

            var gso = new SerializedObject(giant);
            gso.FindProperty("body").objectReferenceValue = body;
            gso.FindProperty("head").objectReferenceValue = neck;
            gso.FindProperty("mouth").objectReferenceValue = mouth;
            gso.FindProperty("mouthOpenAngle").floatValue = 12f;
            gso.FindProperty("beatThrob").floatValue = 0f;
            gso.FindProperty("breathe").floatValue = 0.012f;
            gso.FindProperty("hitSquash").floatValue = 0.05f;
            gso.FindProperty("healthFsm").stringValue = "";
            if (old != null)
            {
                // The old host's voice (its sounds) and its turn speed.
                var oso = new SerializedObject(old);
                foreach (var field in new[] { "spitSound", "landSound", "fallSound", "turnSpeed", "volume" })
                {
                    var from = oso.FindProperty(field);
                    if (from != null) gso.CopyFromSerializedProperty(from);
                }
            }
            gso.ApplyModifiedPropertiesWithoutUndo();
            return giant;
        }

        // His arms: snowballs from shoulder to elbow to fist (user 2026-12-10, on a picture of the bridge: the arm balls
        // hung apart, "not filled all the arm chain snowball"). The snowman boss's Snow Arm Chain with Always Fill, on the
        // Snowman model; each part's ball measured from its mesh. Re-run every Set Up (it's measured again). On either
        // theme: the bridge's host is always a snowman. While his right fist flies as the rocket, its renderer is off but
        // the arm's balls stay (a stump to the wrist).
        private const float ArmBallSize = 1f;     // the chain's balls, x the end balls (shoulder / elbow / fist sizes below)
        private const float ArmSpacing = 0.6f;    // x a ball's width: under 1, they overlap into one lumpy snow arm
        private const float ArmFistEnd = 0.6f;    // the fist is the biggest ball: the chain shrinks to this x it there

        private static void ArmChain(Transform host, List<string> log)
        {
            var model = FindChild(host, "Snowman");
            var ball = AssetDatabase.LoadAssetAtPath<Mesh>(Game.EditorTools.ThemeSnowArmMenu.BallPath);
            if (model == null || ball == null)
            {
                log.Add("arm snowballs NOT set: " + (model == null ? "no Snowman model on the host" : "no " + Game.EditorTools.ThemeSnowArmMenu.BallPath));
                return;
            }
            var chain = model.GetComponent<Game.Themes.SnowArmChain>();
            bool added = chain == null;
            if (added) chain = model.gameObject.AddComponent<Game.Themes.SnowArmChain>();
            var measured = new List<string>();
            bool ok = Measure(model, "Snowman_Shoulder.L", chain.left.shoulder, measured)
                      & Measure(model, "Snowman_Shoulder.R", chain.right.shoulder, measured)
                      & Measure(model, "Snowman_Elbow.L", chain.left.elbow, measured)
                      & Measure(model, "Snowman_Elbow.R", chain.right.elbow, measured)
                      & Measure(model, "Snowman_Fist.L", chain.left.fist, measured)
                      & Measure(model, "Snowman_Fist.R", chain.right.fist, measured);
            if (!ok)
            {
                if (added) Object.DestroyImmediate(chain);
                log.Add("arm snowballs NOT set: " + string.Join(", ", measured));
                return;
            }
            float radius = 0f;
            foreach (var v in ball.vertices) radius += v.magnitude;
            chain.ballMesh = ball;
            chain.ballMeshRadius = ball.vertexCount > 0 ? radius / ball.vertexCount : 0.12f;
            var waist = FindChild(model, "Snowman_Waist");
            chain.body = waist != null ? waist.GetComponent<Renderer>() : model.GetComponentInChildren<Renderer>();
            chain.alwaysFill = true;
            chain.fillStates = new string[0];
            chain.spinStates = new string[0];
            chain.slamStates = new string[0];
            chain.shoulderSize = 1f;
            chain.elbowSize = 1f;
            chain.fistSize = ArmFistEnd;
            chain.fillSize = ArmBallSize;
            chain.fillSpacing = ArmSpacing;
            chain.fillBlend = 0.15f;
            chain.puff = null; // (he stands still: no puffs)
            chain.maxBalls = 16;
            // The stretch punch: a long arm's balls stretch to stay joined, like rubber.
            chain.stretchBalls = true;
            chain.enabled = true;
            log.Add("arm snowballs " + (added ? "added" : "updated") + " (always filled; " + string.Join(", ", measured) + ")");
        }

        // A part's ball: its mesh's middle, its mean half-size (the parts sit at the model's origin).
        private static bool Measure(Transform model, string name, Game.Themes.SnowArmChain.Ball ball, List<string> measured)
        {
            var t = FindChild(model, name);
            var mesh = t != null && t.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
            if (mesh == null)
            {
                measured.Add("no " + name);
                return false;
            }
            var b = mesh.bounds;
            ball.bone = t;
            ball.centre = b.center;
            ball.radius = (b.extents.x + b.extents.y + b.extents.z) / 3f;
            ball.hole = Vector3.zero;
            measured.Add(name + " r " + ball.WorldRadius.ToString("0.###"));
            return true;
        }

        // The rocket: the snowman's right fist, centred on its own root (so it spins about its middle), with a flame trail.
        private static GameObject MakeFist(GameObject parts, Material palette, List<string> log)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(FistPath);
            if (existing != null) return existing;
            var source = FindChild(parts.transform, "Snowman_Fist.R");
            var mesh = source != null && source.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            if (mesh == null)
            {
                log.Add("no Snowman_Fist.R mesh: no rocket fist");
                return null;
            }
            var root = new GameObject("Snowman_Rocket_Fist");
            try
            {
                var look = new GameObject("Fist");
                look.transform.SetParent(root.transform, false);
                look.transform.localPosition = -mesh.bounds.center;
                look.AddComponent<MeshFilter>().sharedMesh = mesh;
                look.AddComponent<MeshRenderer>().sharedMaterial = palette;
                var trailObject = new GameObject("Flame Trail");
                trailObject.transform.SetParent(root.transform, false);
                var trail = trailObject.AddComponent<TrailRenderer>();
                trail.time = 0.35f;
                trail.minVertexDistance = 0.08f;
                trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 0f));
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 0.35f), new GradientColorKey(new Color(0.9f, 0.15f, 0.05f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = gradient;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.emitting = false;
                var trailMat = AssetDatabase.LoadAssetAtPath<Material>(TrailMatPath);
                if (trailMat != null) trail.sharedMaterial = trailMat;
                else log.Add("no trail material at " + TrailMatPath);
                PrefabUtility.SaveAsPrefabAsset(root, FistPath);
                log.Add(FistPath + " made");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(FistPath);
        }

        private static void HookGate(List<string> log)
        {
            var bridge = AssetDatabase.LoadAssetAtPath<GameObject>(BridgePath);
            var root = PrefabUtility.LoadPrefabContents(GatePath);
            try
            {
                var gate = root.GetComponent<BoxingGate>();
                if (gate == null || bridge == null)
                {
                    log.Add("NOT hooked to the Boxing Gate (" + (gate == null ? "no Boxing Gate" : "no bridge") + ")");
                    return;
                }
                var so = new SerializedObject(gate);
                so.FindProperty("snowmanBridge").objectReferenceValue = bridge.GetComponent<DarumaStage>();
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, GatePath);
                log.Add("Boxing_Gate: after the Super Man's pieces, the snowman bridge (+3 pieces for a win)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The path 4 m wide and the start platform 5.2 m (absolute sizes: safe to run again).
        private static void Widen(Transform root, List<string> log)
        {
            float half = BridgeWidth * 0.5f, startHalf = StartWidth * 0.5f;
            int done = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.parent != root) continue;
                var p = t.localPosition;
                var s = t.localScale;
                switch (t.name)
                {
                    case "Bridge": s.x = BridgeWidth; break;
                    case "Edge Glow": p.x = (p.x < 0f ? -1f : 1f) * (half - 0.025f); break;
                    case "Fall Edge Bridge L": p.x = -(half + 10f); break;
                    case "Fall Edge Bridge R": p.x = half + 10f; break;
                    case "Start Platform": s.x = StartWidth; break;
                    case "Back Wall":
                    case "Back Wall Glow": s.x = StartWidth + 0.4f; break;
                    case "Start Wall L": p.x = -(startHalf + 0.1f); break;
                    case "Start Wall R": p.x = startHalf + 0.1f; break;
                    case "Fall Edge Start L": p.x = -(startHalf + 0.2f + 10f); break;
                    case "Fall Edge Start R": p.x = startHalf + 0.2f + 10f; break;
                    case "Rules":
                        // Out past the wider path's left edge (it stood 1.4 m off the old one), turned to the start.
                        p = new Vector3(-(half + 1.3f), p.y, p.z);
                        t.localRotation = Quaternion.Euler(0f, Mathf.Atan2(p.x, p.z - 0.2f) * Mathf.Rad2Deg, 0f);
                        break;
                    default: continue;
                }
                t.localPosition = p;
                t.localScale = s;
                done++;
            }
            log.Add($"path {BridgeWidth} m wide, start platform {StartWidth} m ({done} parts set; 13 expected)");
        }

        // Snow on top of the floors and walls (the material is made again from the gate snow + the concrete each run).
        private static void Snow(Transform root, List<string> log)
        {
            var concrete = AssetDatabase.LoadAssetAtPath<Material>(ConcretePath);
            var gate = AssetDatabase.LoadAssetAtPath<Material>(GateSnowPath);
            if (concrete == null || gate == null)
            {
                log.Add("NO snow: missing " + (concrete == null ? ConcretePath : GateSnowPath));
                return;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(BridgeSnowPath);
            bool create = mat == null;
            if (create) mat = new Material(gate);
            else
            {
                mat.shader = gate.shader;
                mat.CopyPropertiesFromMaterial(gate);
                mat.shaderKeywords = gate.shaderKeywords;
            }
            mat.name = "Snowman_Bridge_Snow_Mat_Xmas";
            // The concrete underneath (its sides show).
            foreach (var name in new[] { "_BaseMap", "_BumpMap" })
            {
                if (!mat.HasProperty(name) || !concrete.HasProperty(name)) continue;
                mat.SetTexture(name, concrete.GetTexture(name));
                mat.SetTextureScale(name, concrete.GetTextureScale(name));
                mat.SetTextureOffset(name, concrete.GetTextureOffset(name));
            }
            if (concrete.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", concrete.GetColor("_BaseColor"));
            if (concrete.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", concrete.GetFloat("_Smoothness"));
            // No concrete bumps: stretched 24 m along the bridge they showed through the snow as long streaks. (The
            // keyword stays on for the snow's own bumps.)
            mat.SetTexture("_BumpMap", null);
            mat.EnableKeyword("_NORMALMAP");
            // Snow on every face that looks up; no snow from the palette mask (the concrete has no palette layout).
            mat.SetTexture("_SnowMask", null);
            mat.SetFloat("_SnowUseRest", 0f);
            mat.SetFloat("_SnowTop", 1f);
            mat.SetFloat("_SnowTopFrom", 0.55f);
            mat.SetFloat("_SnowTopTo", 0.7f);
            mat.SetFloat("_SnowTopAbove", -1000f);
            if (create) AssetDatabase.CreateAsset(mat, BridgeSnowPath);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.parent != root || System.Array.IndexOf(SnowyParts, t.name) < 0 || !t.TryGetComponent(out MeshRenderer r)) continue;
                r.sharedMaterial = mat;
                n++;
            }
            log.Add($"snow on the path: {mat.name} on {n} of {SnowyParts.Length} floors and walls");
        }

        // Six slime racers beside the player (Daruma Racers); the snowman rocket-punches the caught ones (the stage's punches).
        private static void Racers(GameObject root, List<string> log)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(SlimeModelPath);
            if (model == null)
            {
                log.Add("NO racers: missing " + SlimeModelPath);
                return;
            }
            var racers = root.GetComponent<DarumaRacers>();
            if (racers == null) racers = root.AddComponent<DarumaRacers>();
            var so = new SerializedObject(racers);
            so.FindProperty("model").objectReferenceValue = model;
            so.FindProperty("paint").objectReferenceValue = null;
            so.FindProperty("height").floatValue = 0.55f;
            so.FindProperty("bodyMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(SlimeBodyMatPath);
            so.FindProperty("faceMaterial").objectReferenceValue = null;
            so.FindProperty("hitScale").floatValue = 0.6f;
            so.FindProperty("paintMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(PaintSplatMatPath);
            so.FindProperty("paintSize").vector2Value = new Vector2(0.2f, 0.34f);
            so.FindProperty("paintChance").floatValue = 0.85f;
            so.FindProperty("bridgeHalfWidth").floatValue = BridgeWidth * 0.5f;
            so.FindProperty("startHalfWidth").floatValue = StartWidth * 0.5f;
            Fill(so, "popEffect", AssetDatabase.LoadAssetAtPath<GameObject>(SnowPuffPath));
            Fill(so, "caughtSound", AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "Special_Stage_3/gotcha.wav"));
            // Cartoon splat (user 2026-12-10: "make the racers' splat sound more cartoony too"; a wet slap, a squish, a
            // falling "bloop", a jelly wobble and bubble pops, made by Exports/Special_Stages/Cartoon_Punch/make_splat.py).
            // Set, not Fill: it replaces the old pumpkin_face_splat.
            so.FindProperty("hitSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "Slime_Splat_Cartoon.wav");
            // Cartoon fall (user 2026-12-10: "make the racers' fall sound more cartoony too"; a slide whistle "fwip" up,
            // a long wobbly "wheeeooooo" down that fades away, a tiny far-off thud + "poink"; made by
            // Exports/Special_Stages/Cartoon_Punch/make_fall.py). Set, not Fill: it replaces the old Cartoon_fall_1.
            so.FindProperty("fallSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "Slime_Fall_Cartoon.wav");
            Fill(so, "popSound", AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "bubble_pop_1.wav"));
            Fill(so, "giggleSound", AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "cute_laugh_2.wav"));
            Fill(so, "cheerSound", AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "cute_laugh.wav"));
            so.ApplyModifiedPropertiesWithoutUndo();
            log.Add("6 slime racers (2 smart, 2 hasty, 1 careful, 1 clinger): the Giant Slime in Flying_Slime_Mat, a colour each, leaving paint on the snow; caught ones get the snowman's rocket punch");
        }

        // His real punches: the boss's punch clips on a hidden rig per arm, moving each arm's elbow and fist balls (the
        // shoulders stay on the chest).
        private static SnowmanArms Arms(GiantSlime host, List<string> log)
        {
            var model = FindChild(host.transform, "Snowman");
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>(BossRigPath);
            var brain = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BossBrainPath);
            AnimationClip Clip(string name) => brain != null ? System.Array.Find(brain.animationClips, c => c.name == name) : null;
            var punchL = Clip("punch_L");
            var punchR = Clip("punch_R");
            if (model == null || rig == null || punchL == null || punchR == null)
            {
                log.Add("NO real punches: missing " + (model == null ? "the Snowman model" : rig == null ? BossRigPath : "punch_L / punch_R in " + BossBrainPath) + " (the fist rattles on the arm and fires)");
                return null;
            }
            var arms = host.GetComponent<SnowmanArms>();
            if (arms == null) arms = host.gameObject.AddComponent<SnowmanArms>();
            var so = new SerializedObject(arms);
            so.FindProperty("rig").objectReferenceValue = rig;
            so.FindProperty("model").objectReferenceValue = model;
            // (Measured from the rig's root, the boss's own fist path: from the chest the fist went up, not forward.)
            so.FindProperty("anchorBone").stringValue = "";
            bool ok = true;
            foreach (var (side, field, clip) in new[] { ("L", "left", punchL), ("R", "right", punchR) })
            {
                var arm = so.FindProperty(field);
                arm.FindPropertyRelative("clip").objectReferenceValue = clip;
                var names = new[] { "Snowman_Elbow." + side, "Snowman_Fist." + side };
                var bones = new[] { "LowerArm." + side, "Hand." + side };
                var parts = arm.FindPropertyRelative("parts");
                var boneList = arm.FindPropertyRelative("bones");
                parts.arraySize = names.Length;
                boneList.arraySize = names.Length;
                for (int i = 0; i < names.Length; i++)
                {
                    var part = FindChild(model, names[i]);
                    // (It moves in the model's space: it must hang straight off the model.)
                    if (part == null || part.parent != model) ok = false;
                    parts.GetArrayElementAtIndex(i).objectReferenceValue = part;
                    boneList.GetArrayElementAtIndex(i).stringValue = bones[i];
                }
                var fistPart = FindChild(model, "Snowman_Fist." + side);
                arm.FindPropertyRelative("fist").objectReferenceValue = fistPart != null ? fistPart.GetComponent<Renderer>() : null;
                arm.FindPropertyRelative("shoulder").objectReferenceValue = FindChild(model, "Snowman_Shoulder." + side);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            so.FindProperty("reachFistSize").floatValue = 1.6f;
            so.FindProperty("reachElbow").floatValue = 0.35f;
            // The rubber wobble: the arm's snowball chain lays its balls on the wave.
            so.FindProperty("chain").objectReferenceValue = model.GetComponent<Game.Themes.SnowArmChain>();
            // Poses (user 2026-12-10): hands over his eyes while he sings, fists up before his chest when he looks (the
            // punch clips' first frame); the cover starts from the clap's hands-together frame, moved onto his face.
            var clap = Clip("clap");
            so.FindProperty("startPose").enumValueIndex = (int)SnowmanArms.Pose.CoverFace;
            so.FindProperty("poseBlend").floatValue = 0.3f;
            so.FindProperty("guardTime").floatValue = 0f;
            so.FindProperty("coverClip").objectReferenceValue = clap;
            so.FindProperty("coverTime").floatValue = 0.83f;
            so.FindProperty("coverFist").vector3Value = new Vector3(-0.14f, 2.06f, 0.43f);
            so.FindProperty("coverElbow").vector3Value = new Vector3(-0.44f, 1.55f, 0.22f);
            // A boxer's bounce in the guard (user 2026-12-10: "make the guard pose bounce a little like a boxer"): his upper
            // body hops 2.2 times a second and sways side to side, the fists bob and poke forward in turn.
            so.FindProperty("bounceRate").floatValue = 2.2f;
            so.FindProperty("bodyBounce").floatValue = 0.05f;
            so.FindProperty("bodySway").floatValue = 0.025f;
            so.FindProperty("fistBob").floatValue = 0.03f;
            so.FindProperty("fistPump").floatValue = 0.06f;
            // A little shake while he covers his face and sings (user 2026-12-10).
            so.FindProperty("shakeRate").floatValue = 7f;
            so.FindProperty("shakeSide").floatValue = 0.02f;
            so.FindProperty("shakeUp").floatValue = 0.015f;
            so.FindProperty("shakeBody").floatValue = 0.008f;
            // The laugh at the player's fall (user 2026-12-10): hands on his belly, hopping 4.5 times a second.
            so.FindProperty("laughFist").vector3Value = new Vector3(-0.24f, 1.32f, 0.31f);
            so.FindProperty("laughElbow").vector3Value = new Vector3(-0.52f, 1.45f, 0.05f);
            so.FindProperty("laughRate").floatValue = 4.5f;
            so.FindProperty("laughBounce").floatValue = 0.04f;
            so.FindProperty("laughHands").floatValue = 0.03f;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.Add("real punches: punch_L / punch_R of the snowman boss move his elbows and fists" + (ok ? "" : " (SOME ARM PARTS MISSING)") + "; at full stretch the arm stretches out to the target like rubber and snaps back; left and right in turn; hands over his eyes while he sings, shaking a little" + (clap != null ? "" : " (NO clap clip: arms down instead)") + ", fists up before his chest when he looks, bouncing like a boxer; laughs (hands on his belly) when the player falls off");
            return arms;
        }

        // The Christmas roadside, all on the bridge (both sides are open fog): candy canes taking turns left and right along
        // its edges, a string of coloured bulbs down both edges, pines by the snowman and at the start's back corners, the
        // small Christmas tree and a gift pile behind him. The user's decor models (unpacked, their colliders off: looks
        // only); made again each Set Up.
        private static void Roadside(Transform root, List<string> log)
        {
            var old = root.Find(RoadsideName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject(RoadsideName).transform;
            holder.SetParent(root, false);
            var cane = AssetDatabase.LoadAssetAtPath<GameObject>(DecorPath + "Xmas_Candy_Cane.prefab");
            var tree = AssetDatabase.LoadAssetAtPath<GameObject>(DecorPath + "Xmas_Small_Tree.prefab");
            var gifts = AssetDatabase.LoadAssetAtPath<GameObject>(DecorPath + "Xmas_Gifts.prefab");
            var pines = System.Array.ConvertAll(PinePaths, AssetDatabase.LoadAssetAtPath<GameObject>);
            float half = BridgeWidth * 0.5f;
            int count = 0;
            void Put(GameObject model, Vector3 at, float yaw, float height)
            {
                if (model != null && Prop(model, holder, at, yaw, height)) count++;
            }
            // Canes: every 3 m, taking turns left and right, just inside the edge glow.
            for (int k = 0; k < 8; k++)
            {
                float s = k % 2 == 0 ? -1f : 1f;
                Put(cane, new Vector3(s * (half - 0.15f), -CaneSink * 1.3f, 3f + k * 3f), s > 0f ? 180f : 0f, 1.3f);
            }
            // By the snowman: pines at the front corners of his platform, the tree and the gifts in the back corners.
            Put(pines[0], new Vector3(-3.0f, 0f, 26.1f), 30f, 3.6f);
            Put(pines[1], new Vector3(3.0f, 0f, 26.2f), 200f, 3.0f);
            Put(tree, new Vector3(-2.6f, 0f, 31.7f), 20f, 1.6f);
            Put(gifts, new Vector3(2.6f, 0f, 31.6f), 210f, 0.6f);
            Put(pines[1], new Vector3(3.0f, 0f, 32.2f), 80f, 4.2f);
            // At the start: small pines in the back corners (behind the racers' line).
            Put(pines[1], new Vector3(-2.15f, 0f, -1.05f), 120f, 2.2f);
            Put(pines[0], new Vector3(2.15f, 0f, -1.05f), 300f, 2.4f);
            // The bulbs.
            var glow = AssetDatabase.LoadAssetAtPath<Material>(BulbGlowPath);
            var side = AssetDatabase.LoadAssetAtPath<Game.Runner.BackRoadSide>(Game.EditorTools.ThemeBackRoadSideMenu.SidePath);
            if (glow != null && side != null && side.bulbColours != null && side.bulbColours.Length > 0)
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BulbMeshPath);
                if (mesh == null)
                {
                    mesh = new Mesh { name = "Snowman_Bridge_Bulbs" };
                    AssetDatabase.CreateAsset(mesh, BulbMeshPath);
                }
                BulbsMesh(mesh, side, half - 0.1f, 1.5f, 25.5f);
                EditorUtility.SetDirty(mesh);
                var bulbs = new GameObject("Bulbs");
                bulbs.transform.SetParent(holder, false);
                bulbs.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = bulbs.AddComponent<MeshRenderer>();
                r.sharedMaterial = glow;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                count++;
            }
            log.Add("Christmas roadside: " + count + " pieces (8 canes, 5 pines, the small tree, gifts, bulbs down both edges)");
        }

        // The start (user 2026-12-10: "add a start crossing line. Improve the look of the waiting platform, make it cozier";
        // then "try different style": candy stripes, not checkers):
        // a candy-striped line (red and white, green edges) across the platform's front under a candy-cane arch with a garland and a
        // gold START over it; on the platform a red rug with cream and green borders, a wreath and a garland on the back
        // wall, lights along the side walls' tops, gifts by the back wall and one warm light over it all (the nearest lamp
        // was the purple one 6 m out on the bridge). All the user's Christmas decor and the palette texture; looks only.
        private static void StartArea(Transform root, Material palette, List<string> log)
        {
            var old = root.Find(StartAreaName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject(StartAreaName).transform;
            holder.SetParent(root, false);
            var cane = AssetDatabase.LoadAssetAtPath<GameObject>(DecorPath + "Xmas_Candy_Cane.prefab");
            var garland = AssetDatabase.LoadAssetAtPath<GameObject>(DecorPath + "Xmas_Garland.prefab");
            var wreath = AssetDatabase.LoadAssetAtPath<GameObject>(DecorPath + "Xmas_Wreath.prefab");
            var lights = AssetDatabase.LoadAssetAtPath<GameObject>(DecorPath + "Xmas_Lights.prefab");
            var gifts = AssetDatabase.LoadAssetAtPath<GameObject>(DecorPath + "Xmas_Gifts.prefab");
            float startHalf = StartWidth * 0.5f;
            const float lineZ0 = 0.95f, lineZ1 = 1.45f;   // on the platform, its front edge at the bridge (1.5)
            const float lineZ = (lineZ0 + lineZ1) * 0.5f;
            float lineHalf = startHalf - 0.2f;            // the canes stand on its ends
            int count = 0;
            Transform Put(GameObject model, Vector3 at, float yaw, float height)
            {
                if (model == null || !Prop(model, holder, at, yaw, height)) return null;
                count++;
                return holder.GetChild(holder.childCount - 1);
            }

            // The line: slanted red and white candy stripes between two thin green edges.
            var lineMesh = MeshAsset(StartLineMeshPath, "Snowman_Bridge_Start_Line");
            CandyStripes(lineMesh, lineHalf, lineZ0, lineZ1);
            Flat("Start Line", lineMesh);
            // The arch: candy canes at the line's ends (their feet under the snow), a garland between their tops
            // (stretched across, its lowest point 2 m up), START over it.
            // (The platform is 0.3 m thick: they sink 0.28 at most, so their feet don't poke out under it; a little heap
            // of snow round each foot covers the rest.)
            const float caneHeight = 2.8f;
            float sink = Mathf.Min(CaneSink * caneHeight, 0.28f);
            float archHeight = caneHeight - sink;
            var snow = root.Find("Start Platform") != null ? root.Find("Start Platform").GetComponent<Renderer>().sharedMaterial : null;
            foreach (float side in new[] { -1f, 1f })
            {
                var c = Put(cane, new Vector3(side * lineHalf, -sink, lineZ), side < 0f ? 0f : 180f, caneHeight);
                // (Prop centres the whole cane, hook and all; its straight part is the model's origin: put that on the spot.)
                if (c != null) c.localPosition = new Vector3(side * lineHalf, c.localPosition.y, lineZ);
                if (snow == null) continue;
                var heap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                heap.name = "Cane Snow Heap";
                Object.DestroyImmediate(heap.GetComponent<Collider>());
                heap.transform.SetParent(holder, false);
                // A low drift: the top of a flat egg (8 cm up, ~0.37 m round), its sides gentle (about 30 degrees where it
                // meets the floor, so they're lit like the floor; steep sides read as a dark stone ring), bottom inside the platform.
                heap.transform.localPosition = new Vector3(side * lineHalf, -0.1f, lineZ);
                heap.transform.localScale = new Vector3(0.9f, 0.36f, 0.7f);
                heap.GetComponent<Renderer>().sharedMaterial = snow;
                count++;
            }
            var top = Put(garland, new Vector3(0f, archHeight - 0.45f, lineZ), 180f, 0.45f);
            if (top != null)
            {
                // (Prop scales it evenly: 0.45 m tall is 2.6 m wide; stretch it to reach the canes.)
                float wide = 2f * lineHalf / (3.13f * 0.45f / 0.54f);
                top.localScale = new Vector3(top.localScale.x * wide, top.localScale.y, top.localScale.z);
            }
            var rules = root.Find("Rules") != null ? root.Find("Rules").GetComponent<TMPro.TextMeshPro>() : null;
            if (rules != null)
            {
                var sign = new GameObject("Start Sign");
                sign.transform.SetParent(holder, false);
                sign.transform.localPosition = new Vector3(0f, archHeight + 0.3f, lineZ);
                var text = sign.AddComponent<TMPro.TextMeshPro>();
                text.font = rules.font;
                text.fontSharedMaterial = rules.fontSharedMaterial;
                text.text = "START";
                text.fontSize = 5f;
                text.alignment = TMPro.TextAlignmentOptions.Center;
                text.color = new Color(1f, 0.85f, 0.3f);
                text.rectTransform.sizeDelta = new Vector2(4f, 1f);
                var sr = sign.GetComponent<MeshRenderer>();
                if (sr != null) sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                count++;
            }

            // The rug: green border, cream stripe, red middle (under the player and the racers' row).
            var rugMesh = MeshAsset(StartRugMeshPath, "Snowman_Bridge_Start_Rug");
            Rug(rugMesh, new Rect(-1.75f, -1.1f, 3.5f, 1.95f));
            Flat("Start Rug", rugMesh);
            // The back wall (its front at z -1.5, 3 m tall): a wreath in the middle, a garland along its top.
            Put(wreath, new Vector3(0f, 1.45f, -1.4f), 0f, 0.85f);
            Put(garland, new Vector3(-startHalf * 0.5f, 3f - 0.5f, -1.43f), 0f, 0.5f);
            Put(garland, new Vector3(startHalf * 0.5f, 3f - 0.5f, -1.43f), 0f, 0.5f);
            // The side walls (1.1 m tall, inner faces at x +-2.6): a string of lights hanging along each top.
            Put(lights, new Vector3(-(startHalf - 0.03f), 1.1f - 0.18f, 0f), 90f, 0.18f);
            Put(lights, new Vector3(startHalf - 0.03f, 1.1f - 0.18f, 0f), 270f, 0.18f);
            // Gifts by the back wall, either side of the wreath.
            Put(gifts, new Vector3(-1.2f, 0f, -1.15f), 20f, 0.55f);
            Put(gifts, new Vector3(1.25f, 0f, -1.2f), 200f, 0.45f);
            // One warm light over the platform.
            var warm = new GameObject("Start Warm Light").AddComponent<Light>();
            warm.transform.SetParent(holder, false);
            warm.transform.localPosition = new Vector3(0f, 2.6f, -0.4f);
            warm.type = LightType.Point;
            warm.color = new Color(1f, 0.72f, 0.45f);
            warm.range = 6f;
            warm.intensity = 2.2f;
            warm.shadows = LightShadows.None;
            count++;
            log.Add("start area: " + count + " pieces (candy-striped start line under a candy-cane arch (snow heaps at its feet) with a garland and START, rug, wreath, garlands, side-wall lights, gifts, a warm light)");

            void Flat(string name, Mesh mesh)
            {
                var go = new GameObject(name);
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = palette;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                count++;
            }
        }

        internal static Mesh MeshAsset(string path, string name)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // A colour of the Christmas palette (16 columns of colours, light at the top): its texel's UV.
        // (32 columns of 16 px; row v 0.9 = the light end.)
        private static Vector2 PaletteUv(int column) => new((column + 0.5f) / 32f, 0.9f);
        private const int PaletteRed = 8, PaletteCream = 26, PaletteGreen = 24;   // d01818, fbf6e5, 0e5722

        // Flat quads lying on the floor (a hair above it), each one palette colour.
        private class FlatMesh
        {
            public readonly List<Vector3> v = new();
            public readonly List<Vector2> uv = new();
            public readonly List<int> tris = new();
            public void Quad(float x0, float z0, float x1, float z1, int colour, float y = 0.008f)
            {
                int i = v.Count;
                v.Add(new Vector3(x0, y, z0)); v.Add(new Vector3(x0, y, z1)); v.Add(new Vector3(x1, y, z1)); v.Add(new Vector3(x1, y, z0));
                var c = PaletteUv(colour);
                for (int k = 0; k < 4; k++) uv.Add(c);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            // A convex polygon on the floor (x, z points, clockwise seen from above), as a fan.
            public void Poly(List<Vector2> pts, int colour, float y = 0.008f)
            {
                if (pts.Count < 3) return;
                int i = v.Count;
                var c = PaletteUv(colour);
                foreach (var q in pts)
                {
                    v.Add(new Vector3(q.x, y, q.y));
                    uv.Add(c);
                }
                for (int k = 1; k < pts.Count - 1; k++) { tris.Add(i); tris.Add(i + k); tris.Add(i + k + 1); }
            }
            // A frame between two rectangles (no overlaps: no flicker).
            public void Ring(Rect outer, Rect inner, int colour)
            {
                Quad(outer.xMin, outer.yMin, outer.xMax, inner.yMin, colour);
                Quad(outer.xMin, inner.yMax, outer.xMax, outer.yMax, colour);
                Quad(outer.xMin, inner.yMin, inner.xMin, inner.yMax, colour);
                Quad(inner.xMax, inner.yMin, outer.xMax, inner.yMax, colour);
            }
            public void Into(Mesh mesh)
            {
                mesh.Clear();
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(tris, 0);
                var n = new Vector3[v.Count];
                for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
                mesh.normals = n;
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
        }

        // Candy stripes slanted 45 degrees (each a parallelogram cut off at the line's ends), green edges front and back.
        private static void CandyStripes(Mesh mesh, float half, float z0, float z1)
        {
            var m = new FlatMesh();
            const float edge = 0.06f, stripe = 0.22f;
            m.Quad(-half, z0, half, z0 + edge, PaletteGreen);
            m.Quad(-half, z1 - edge, half, z1, PaletteGreen);
            float a = z0 + edge, b = z1 - edge, slant = b - a;
            int k = 0;
            for (float x = -half - slant - stripe; x < half; x += stripe, k++)
            {
                var pts = new List<Vector2> { new(x, a), new(x + slant, b), new(x + slant + stripe, b), new(x + stripe, a) };
                pts = ClipX(ClipX(pts, -half, 1f), half, -1f);
                m.Poly(pts, k % 2 == 0 ? PaletteRed : PaletteCream);
            }
            m.Into(mesh);
        }

        // Keeps the part of a polygon on one side of the line x = At (side 1: x >= At; -1: x <= At).
        private static List<Vector2> ClipX(List<Vector2> pts, float at, float side)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 p = pts[i], q = pts[(i + 1) % pts.Count];
                bool pin = (p.x - at) * side >= 0f, qin = (q.x - at) * side >= 0f;
                if (pin) o.Add(p);
                if (pin != qin) o.Add(Vector2.Lerp(p, q, (at - p.x) / (q.x - p.x)));
            }
            return o;
        }

        internal static void Rug(Mesh mesh, Rect r)
        {
            var m = new FlatMesh();
            Rect Inset(Rect a, float by) => new(a.xMin + by, a.yMin + by, a.width - 2f * by, a.height - 2f * by);
            var stripe = Inset(r, 0.12f);
            var middle = Inset(stripe, 0.07f);
            m.Ring(r, stripe, PaletteGreen);
            m.Ring(stripe, middle, PaletteCream);
            m.Quad(middle.xMin, middle.yMin, middle.xMax, middle.yMax, PaletteRed);
            m.Into(mesh);
        }

        // A model, its bottom on the floor at At, turned Yaw, Height tall (unpacked; its colliders off).
        internal static bool Prop(GameObject model, Transform holder, Vector3 at, float yaw, float height)
        {
            var made = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
            if (PrefabUtility.IsPartOfPrefabInstance(made))
                PrefabUtility.UnpackPrefabInstance(made, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            made.name = model.name;
            foreach (var c in made.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var rb in made.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
            made.transform.localPosition = Vector3.zero;
            made.transform.localRotation = Quaternion.identity;
            made.transform.localScale = Vector3.one;
            var renderers = made.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Object.DestroyImmediate(made);
                return false;
            }
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            var local = holder.InverseTransformPoint(b.center);
            float bottom = holder.InverseTransformPoint(b.min).y;
            float size = holder.InverseTransformVector(b.size).y;
            if (size <= 0.001f)
            {
                Object.DestroyImmediate(made);
                return false;
            }
            float scale = height / size;
            made.transform.localScale = Vector3.one * scale;
            made.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // Its middle over the spot, its bottom on the floor.
            var offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(local.x, 0f, local.z) * scale;
            made.transform.localPosition = new Vector3(at.x - offset.x, at.y - bottom * scale, at.z - offset.z);
            return true;
        }

        // The bulbs (as the back road's): a bright dot and a soft halo each, standing and lying, along both edges.
        internal static void BulbsMesh(Mesh mesh, Game.Runner.BackRoadSide side, float x, float z0, float z1)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            void Quad(Vector3 c, Vector3 right, Vector3 up, Vector3 normal, float size, Color colour)
            {
                int i = v.Count;
                float h = size * 0.5f;
                v.Add(c - right * h - up * h); v.Add(c - right * h + up * h); v.Add(c + right * h + up * h); v.Add(c + right * h - up * h);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f));
                for (int k = 0; k < 4; k++) { col.Add(colour); n.Add(normal); }
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            int j = 0;
            for (float z = z0 + side.bulbSpacing * 0.5f; z < z1; z += side.bulbSpacing, j++)
            {
                var colour = side.bulbColours[j % side.bulbColours.Length];
                var halo = colour;
                halo.a = side.bulbHaloAlpha;
                foreach (float s in new[] { -1f, 1f })
                {
                    var c = new Vector3(s * x, 0.12f, z);
                    Quad(c, Vector3.right, Vector3.up, Vector3.back, side.bulbHaloSize, halo);
                    Quad(c, Vector3.right, Vector3.up, Vector3.back, side.bulbSize, colour);
                    Quad(c, Vector3.right, Vector3.forward, Vector3.up, side.bulbHaloSize, halo);
                    Quad(c, Vector3.right, Vector3.forward, Vector3.up, side.bulbSize, colour);
                }
            }
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetNormals(n);
            var tangents = new List<Vector4>();
            for (int i = 0; i < v.Count; i++) tangents.Add(new Vector4(1f, 0f, 0f, -1f));
            mesh.SetTangents(tangents);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private static void Fill(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property != null && property.objectReferenceValue == null && value != null) property.objectReferenceValue = value;
        }
    }
}
