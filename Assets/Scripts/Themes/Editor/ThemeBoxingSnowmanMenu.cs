using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 18 Boxing Snowman Arms (user, 2026-12-09: "check the Boxing Snowman.
    /// Give it a chain snowball arms like the Snowman_Boss has"). Safe to run again, on either theme.
    /// The Boxing Snowman is the Pumpkin Man (Prefabs/Bonus/Sparring/Pumpkin_Man: the sparring bonus and the Boxing Gate's
    /// men) on Christmas, its pumpkins made snowballs by the Snowballs rows. It had no arms: its gloves float. This puts a
    /// SnowArmChain (see there) on its root with Always Fill: each arm is a chain of the snowman boss's arm balls
    /// (Snowman_Arm_Ball, on the body's Xmas_Palette_Mat) from its shoulder snowball into its glove's wrist hole, bending
    /// to line up with the hole like a forearm (Wrist Bend), more balls as a
    /// punch stretches it, a snow puff (Snow_Arm_Puff) as new ones appear; none while it's knocked down (its parts fly
    /// apart) or its parts are hidden. Ball sizes: Shoulder End and Cuff End below. One row (note "Boxing Snowman Arms"):
    /// off on Halloween (the pumpkin man keeps its floating gloves), on at Christmas.
    /// Its gloves don't glow (user, 2026-12-09: "don't glow the glove of the Snowman"): two rows (note "Boxing Snowman
    /// Gloves") set Pumpkin Boxer's Glow Strength 0 (no rest glow, no punch-tell glow, no Super Man colour: all of it is
    /// x this) and Glow Hides Skin 0 (else the glove's skin darkens as a punch winds up). Halloween keeps 1.1 and 0.8.
    /// </summary>
    public static class ThemeBoxingSnowmanMenu
    {
        private const string Tag = "[Boxing Snowman Arms]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/18 Boxing Snowman Arms";
        public const string Note = "Boxing Snowman Arms";
        public const string GloveNote = "Boxing Snowman Gloves";
        private const string ManPath = "Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab";
        // The arm balls: x the shoulder snowball at the shoulder end, x the cuff ball at the glove end.
        public const float ShoulderEnd = 0.4f;
        public const float CuffEnd = 0.8f;
        // Their spacing, x a ball's width (under 1: they overlap into one lumpy snow arm; 1: they just touch), and their
        // size x the ends above. User, 2026-12-09: "use less snowball on that chain": 0.6 and 1 had 6 balls an arm in
        // guard, 9 on a hook; 1 and 1.15 about half as many (count = arm length / (width x spacing)).
        public const float Spacing = 1f;
        public const float BallSize = 1.15f;
        // The glove's wrist hole (the glove mesh: knuckles +Z, its cuff a ring at its back, -Z), in the glove mesh's own
        // units: the chain ends this far in from the back, in the middle of the back rim's corners, and comes in along -Z
        // (user, 2026-12-09: "make the chain of snowballs go into the wrist hole"); the balls at that end are sized from
        // Cuff Radius (the opening is about 0.05 x 0.06).
        private const float CuffIn = 0.012f;
        private const float CuffRadius = 0.045f;
        // How far out of the hole the arm lines up with it, x the shoulder-to-wrist distance (SnowArmChain.Wrist Bend).
        public const float WristBend = 0.5f;

        [MenuItem(MenuPath, false, 57)]
        private static void Menu() => Build();

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + ":\n");
            var ball = AssetDatabase.LoadAssetAtPath<Mesh>(ThemeSnowArmMenu.BallPath);
            if (ball == null) return Log("missing " + ThemeSnowArmMenu.BallPath + " (run 15 Snowman Arm Snowballs first)");
            var puff = AssetDatabase.LoadAssetAtPath<GameObject>(ThemeSnowArmMenu.PuffPath);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ManPath);
            if (asset == null) return Log("missing " + ManPath);
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var root = PrefabUtility.LoadPrefabContents(ManPath);
            try
            {
                var chain = root.GetComponent<SnowArmChain>();
                bool added = chain == null;
                if (added) chain = root.AddComponent<SnowArmChain>();
                bool hasRow = pack.swaps.Any(r => r.asset == asset && r.path == "" && r.component == nameof(SnowArmChain));
                if (!hasRow) chain.enabled = false; // the Halloween value the row records
                var measured = new List<string>();
                bool ok = Shoulder(root, "Body/Shoulder_L/Jiggle/Model", chain.left.elbow, measured)
                        & Shoulder(root, "Body/Shoulder_R/Jiggle/Model", chain.right.elbow, measured)
                        & Cuff(root, "Glove_L/Jiggle/Model", chain.left.fist, measured)
                        & Cuff(root, "Glove_R/Jiggle/Model", chain.right.fist, measured);
                if (!ok) return Log(report + "  parts missing: " + string.Join(", ", measured));
                chain.left.shoulder = new SnowArmChain.Ball();
                chain.right.shoulder = new SnowArmChain.Ball();
                chain.ballMesh = ball;
                chain.ballMeshRadius = ball.vertices.Select(v => v.magnitude).DefaultIfEmpty(0.12f).Average();
                chain.body = root.transform.Find("Body/Shoulder_L/Jiggle/Model").GetComponent<Renderer>();
                chain.alwaysFill = true;
                chain.fillStates = new string[0];
                chain.spinStates = new string[0];
                chain.slamStates = new string[0];
                chain.elbowSize = ShoulderEnd;
                chain.fistSize = CuffEnd;
                chain.fillSize = BallSize;
                chain.fillSpacing = Spacing;
                chain.fillBlend = 0.15f;
                chain.puff = puff;
                chain.puffSize = ThemeSnowArmMenu.PuffSize;
                chain.fillPuffSize = ThemeSnowArmMenu.FillPuffSize;
                chain.maxBalls = 12;
                chain.wristBend = WristBend;
                PrefabUtility.SaveAsPrefabAsset(root, ManPath);
                report.AppendLine($"  {ManPath}: {(added ? "added" : "updated")} on its root (ball radius {chain.ballMeshRadius:0.###}, " +
                                  $"sizes x{ShoulderEnd} shoulder / x{CuffEnd} cuff x{BallSize}, spacing {Spacing}); " + string.Join(", ", measured));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            ThemeMenu.SetRows(pack, ManPath, new List<ThemeSwap>
            {
                new() { path = "", component = nameof(SnowArmChain), property = "m_Enabled", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note + ": on" },
                new() { path = "", component = "PumpkinBoxer", property = "glowStrength", kind = ThemeValueKind.Float, themeFloat = 0f, note = GloveNote + ": no glow" },
                new() { path = "", component = "PumpkinBoxer", property = "glowHidesSkin", kind = ThemeValueKind.Float, themeFloat = 0f, note = GloveNote + ": skin stays" },
            });
            AssetDatabase.SaveAssets();
            report.AppendLine($"  rows: notes '{Note}', '{GloveNote}' (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        /// <summary>The shoulder snowball: its mesh's middle, its mean half-size.</summary>
        private static bool Shoulder(GameObject root, string path, SnowArmChain.Ball ball, List<string> measured)
        {
            var t = root.transform.Find(path);
            var mesh = t != null && t.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
            if (mesh == null) { measured.Add("no " + path); return false; }
            var b = mesh.bounds;
            ball.bone = t;
            ball.centre = b.center;
            ball.radius = (b.extents.x + b.extents.y + b.extents.z) / 3f;
            measured.Add($"{t.parent.parent.name} r {ball.WorldRadius:0.###} m");
            return true;
        }

        /// <summary>The glove's wrist hole: the middle of the back rim (knuckles +Z), its way out -Z.</summary>
        private static bool Cuff(GameObject root, string path, SnowArmChain.Ball ball, List<string> measured)
        {
            var t = root.transform.Find(path);
            var mesh = t != null && t.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
            if (mesh == null) { measured.Add("no " + path); return false; }
            var b = mesh.bounds;
            ball.bone = t;
            var rim = mesh.vertices.Where(v => v.z < b.min.z + 0.02f).ToList();
            var mid = rim.Count > 0 ? rim.Aggregate(Vector3.zero, (x, y) => x + y) / rim.Count : b.center;
            ball.centre = new Vector3(mid.x, mid.y, b.min.z + CuffIn);
            ball.radius = CuffRadius;
            ball.hole = Vector3.back;
            measured.Add($"{t.parent.parent.name} wrist hole at {ball.centre.ToString("F3")} ({rim.Count} rim corners), r {ball.WorldRadius:0.###} m");
            return true;
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
