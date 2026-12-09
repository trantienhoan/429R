using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 15 Snowman Arm Snowballs (user, 2026-12-09: when the snowman boss
    /// "punches or shoots his fist out, there are more snowballs at the join between the fist and the shoulder ... to make
    /// his arm shoot out longer, instead of flying so weird"). Safe to run again, on either theme.
    /// - Makes Snowman_Arm_Ball (Themes/Christmas/Models): the snowman's elbow ball from Snowman_Boss_Parts.fbx, centred,
    ///   with the snow shader's rest data, so it looks like the boss's own arm balls in the palette material.
    /// - Puts SnowArmChain (see there) on the snowman's Animator object in pumpkin_boss_Z (Model; the Doom variant inherits
    ///   it) and the opening cutscene's Opening_Battle (Boss), with the shoulder (UpperArm), elbow (LowerArm) and fist (Hand) balls' centres
    ///   and sizes measured from the Snowman_Boss_Z mesh on its bones.
    /// - Makes Snow_Arm_Puff (Themes/Christmas/Effects): the puff of snow as each new ball appears (see Puff).
    /// - One row each (note "Snowman Arm Snowballs"): off on Halloween, on at Christmas.
    /// </summary>
    public static class ThemeSnowArmMenu
    {
        private const string Tag = "[Snowman Arm Snowballs]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/15 Snowman Arm Snowballs";
        public const string Note = "Snowman Arm Snowballs";
        private const string PartsFbx = ChristmasThemeSetup.ModelsFolder + "/Snowman_Boss_Parts.fbx";
        private const string SnowmanMesh = ChristmasThemeSetup.ModelsFolder + "/Snowman_Boss_Z.asset";
        public const string BallPath = ChristmasThemeSetup.ModelsFolder + "/Snowman_Arm_Ball.asset";
        private const string BallPart = "Snowman_Elbow.R";
        private const string BodyName = "pumpkin_boss";
        private static readonly string[] Prefabs = { "Assets/Prefabs/Enemies/pumpkin_boss_Z.prefab", "Assets/Resources/Opening_Battle.prefab" };
        // Ball sizes (user, 2026-12-09: "make the snowballs a bit bigger"; were 1 and 0.6): x the elbow ball at the elbow
        // end, x the fist ball at the fist end. Written on every run.
        public const float ElbowSize = 1.3f;
        public const float FistSize = 0.75f;
        // The snow puff as a new ball appears (user, 2026-12-09: "add a snow puff when the balls appear"): a copy of the
        // shared 3D Smoke_Puff, white and icy, a little burst outwards, on its own more solid material copy.
        private const string SmokePuff = "Assets/Prefabs/Effects/Smoke/Smoke_Puff.prefab";
        public const string PuffPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Arm_Puff.prefab";
        public const string PuffMatPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Arm_Puff_Mat.mat";
        // x the radius of the balls at the end they swell out of; written on every run (user, 2026-12-09: 2, then "make the
        // puff a bit smaller")
        public const float PuffSize = 1.2f; // then "make the punch puff a bit smaller too": 1.5 -> 1.2
        public const float FillPuffSize = 0.625f; // the clap puffs: 0.625 x 1.2 = 0.75 x the ball, as they were
        public const float PunchSize = 1.25f; // the punch chain's balls (user, 2026-12-09: "make the punch snowballs a bit bigger too")
        public const float SpinSize = 1.5f; // the spin's (cyclone) balls (user, 2026-12-09: "make the spin snowballs a bit bigger too")
        public const float SpinSpacing = 0.4f; // the spin fills both gaps (user, 2026-12-09: "add few more snowball chain there")
        public const float SpinRamp = 1.3f; // the spin balls grow towards the swollen fist at most this much
        public const float SlamSize = 1.5f; // the jump slam fills both gaps with these (user, 2026-12-09: "make the jump slam snowballs bigger too")
        public const float SlamSpacing = 0.6f;
        public const float SlamRamp = 1.3f;
        // Every gap fills past this (was 0.22: only punches; the shoulder-to-elbow gap, about 0.24 m, stood open in every
        // clip but the clap, spin and slam), and only stretches past Puff From Gap puff.
        public const float StartGap = 0.02f;
        public const float PuffFromGap = 0.22f;
        // The slam fill's states: the opening's jump_slam, and "attack" (the real jump on its pumpkin, the two-arm slam).
        private static readonly string[] SlamStates = { "jump_slam", "attack" };
        private static readonly Color SnowWhite = new(1f, 1f, 1f, 1f);
        private static readonly Color SnowIce = new(0.86f, 0.93f, 1f, 1f);

        [MenuItem(MenuPath, false, 54)]
        private static void Menu() => Build();

        /// <summary>Makes the ball mesh, puts the chain on both bosses and adds the rows. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + ":\n");
            var snowman = AssetDatabase.LoadAssetAtPath<Mesh>(SnowmanMesh);
            if (snowman == null) return Log("missing " + SnowmanMesh + " (run Christmas Setup first)");
            var ball = BallMesh(report, out float ballRadius);
            if (ball == null) return Log(report + "  missing " + BallPart + " in " + PartsFbx);
            var puff = Puff(report);
            var pack = ThemeMenu.Pack(ThemeState.Christmas);

            foreach (var path in Prefabs)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) { report.AppendLine("  missing " + path); continue; }
                string partPath = null;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var body = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == BodyName);
                    var animator = body != null ? body.GetComponentInParent<Animator>(true) : null;
                    if (animator == null) { report.AppendLine($"  {path}: no {BodyName} under an Animator"); continue; }
                    partPath = animator.transform == root.transform ? "" : AnimationUtility.CalculateTransformPath(animator.transform, root.transform);
                    var chain = animator.GetComponent<SnowArmChain>();
                    bool added = chain == null;
                    if (added) chain = animator.gameObject.AddComponent<SnowArmChain>();
                    bool hasRow = pack.swaps.Any(r => r.asset == asset && r.path == partPath && r.component == nameof(SnowArmChain));
                    if (!hasRow) chain.enabled = false; // the Halloween value the row records

                    var measured = new List<string>();
                    if (!Measure(snowman, body, "UpperArm.L", chain.left.shoulder, measured) | !Measure(snowman, body, "UpperArm.R", chain.right.shoulder, measured) |
                        !Measure(snowman, body, "LowerArm.L", chain.left.elbow, measured) | !Measure(snowman, body, "Hand.L", chain.left.fist, measured) |
                        !Measure(snowman, body, "LowerArm.R", chain.right.elbow, measured) | !Measure(snowman, body, "Hand.R", chain.right.fist, measured))
                    {
                        report.AppendLine($"  {path}: bones missing ({string.Join(", ", measured)})");
                        continue;
                    }
                    chain.ballMesh = ball;
                    chain.ballMeshRadius = ballRadius;
                    chain.body = body;
                    chain.elbowSize = ElbowSize;
                    chain.fistSize = FistSize;
                    chain.puff = puff;
                    chain.puffSize = PuffSize;
                    chain.fillPuffSize = FillPuffSize;
                    chain.punchSize = PunchSize;
                    chain.spinSize = SpinSize;
                    chain.spinSpacing = SpinSpacing;
                    chain.spinRamp = SpinRamp;
                    chain.slamSize = SlamSize;
                    chain.slamSpacing = SlamSpacing;
                    chain.slamRamp = SlamRamp;
                    // User, 2026-12-09: "some of it still not fill the chain of snowball arms": every move's arms filled
                    // (both gaps from StartGap), and the real jump and two-arm slam ("attack") fill like the jump slam.
                    chain.startGap = StartGap;
                    chain.puffFromGap = PuffFromGap;
                    chain.slamStates = SlamStates.ToArray();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine($"  {path}: {(added ? "added" : "updated")} on '{partPath}' (scale {animator.transform.lossyScale.x:0.###}, " +
                                      $"sizes x{ElbowSize} elbow / x{FistSize} fist); " +
                                      string.Join(", ", measured));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
                ThemeMenu.SetRows(pack, path, new List<ThemeSwap>
                {
                    new() { path = partPath, component = nameof(SnowArmChain), property = "m_Enabled", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note + ": on" },
                });
            }
            AssetDatabase.SaveAssets();
            report.AppendLine("  rows: note '" + Note + "' (theme now " + ThemeMenu.Current + ")");
            return Log(report.ToString());
        }

        /// <summary>
        /// Snow_Arm_Puff: Smoke_Puff copied (made once, then its values set on every run), 9 white-to-icy chunky puffs
        /// bursting out a little, on Snow_Arm_Puff_Mat (Smoke Puff 3D, more solid and less dark underneath than smoke).
        /// </summary>
        private static GameObject Puff(StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath) == null && !AssetDatabase.CopyAsset(SmokePuff, PuffPath))
            {
                report.AppendLine("  puff: could not copy " + SmokePuff + " (no puffs)");
                return null;
            }
            var smoke = AssetDatabase.LoadAssetAtPath<GameObject>(SmokePuff);
            var smokeMat = smoke != null ? smoke.GetComponent<ParticleSystemRenderer>()?.sharedMaterial : null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PuffMatPath);
            if (mat == null && smokeMat != null)
            {
                mat = new Material(smokeMat) { name = "Snow_Arm_Puff_Mat" };
                AssetDatabase.CreateAsset(mat, PuffMatPath);
            }
            if (mat != null)
            {
                if (mat.HasProperty("_Opacity")) mat.SetFloat("_Opacity", 0.75f);   // smoke: 0.4
                if (mat.HasProperty("_Bottom")) mat.SetFloat("_Bottom", 0.8f);      // smoke: 0.55 (darker underneath)
                if (mat.HasProperty("_Brightness")) mat.SetFloat("_Brightness", 1.1f);
                EditorUtility.SetDirty(mat);
            }

            var root = PrefabUtility.LoadPrefabContents(PuffPath);
            try
            {
                var ps = root.GetComponent<ParticleSystem>();
                if (ps == null) { report.AppendLine("  puff: no particle system on " + PuffPath); return null; }
                var main = ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(SnowWhite, SnowIce);
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.2f);
                var emission = ps.emission;
                if (emission.burstCount > 0)
                {
                    var burst = emission.GetBurst(0);
                    burst.count = 9;
                    emission.SetBurst(0, burst);
                }
                var shape = ps.shape;
                shape.radius = 0.08f;
                var life = ps.colorOverLifetime;
                if (life.enabled)
                {
                    var g = life.color.gradient ?? new Gradient();
                    var fade = g.alphaKeys.Length > 0 ? g.alphaKeys : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) };
                    var white = new Gradient();
                    white.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, fade);
                    life.color = new ParticleSystem.MinMaxGradient(white);
                }
                var renderer = root.GetComponent<ParticleSystemRenderer>();
                if (renderer != null && mat != null) renderer.sharedMaterial = mat;
                PrefabUtility.SaveAsPrefabAsset(root, PuffPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.AppendLine($"  puff: {PuffPath} (9 white/icy puffs, {PuffMatPath})");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
        }

        /// <summary>The snowman's elbow ball, centred, with the snow shader's rest data. Radius = the corners' mean distance.</summary>
        private static Mesh BallMesh(StringBuilder report, out float radius)
        {
            radius = 0f;
            var part = AssetDatabase.LoadAllAssetsAtPath(PartsFbx).OfType<Mesh>().FirstOrDefault(m => m.name == BallPart);
            if (part == null) return null;
            var v = part.vertices;
            var centre = v.Aggregate(Vector3.zero, (a, b) => a + b) / Mathf.Max(1, v.Length);
            for (int i = 0; i < v.Length; i++) v[i] -= centre;
            radius = v.Average(p => p.magnitude);

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BallPath);
            bool create = mesh == null;
            if (create) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "Snowman_Arm_Ball";
            mesh.vertices = v;
            mesh.normals = part.normals;
            if (part.tangents.Length == v.Length) mesh.tangents = part.tangents;
            mesh.uv = part.uv;
            mesh.SetTriangles(part.GetTriangles(0), 0);
            XmasSnowSetup.AddRestData(mesh);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            if (create) AssetDatabase.CreateAsset(mesh, BallPath);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            report.AppendLine($"  ball: {BallPart} centred, {v.Length} corners, radius {radius:0.###} m -> {BallPath}");
            return mesh;
        }

        /// <summary>A ball's centre and radius in its bone's space: the snowman corners that bone moves most (over 60%).</summary>
        private static bool Measure(Mesh snowman, SkinnedMeshRenderer body, string boneName, SnowArmChain.Ball into, List<string> report)
        {
            int b = System.Array.FindIndex(body.bones, t => t != null && t.name == boneName);
            var bindposes = snowman.bindposes;
            if (b < 0 || b >= bindposes.Length) { report.Add("no " + boneName); return false; }
            var v = snowman.vertices; var w = snowman.boneWeights;
            var pts = new List<Vector3>();
            for (int i = 0; i < v.Length && i < w.Length; i++)
                if (w[i].boneIndex0 == b && w[i].weight0 > 0.6f) pts.Add(bindposes[b].MultiplyPoint3x4(v[i]));
            if (pts.Count == 0) { report.Add("no corners on " + boneName); return false; }
            var c = pts.Aggregate(Vector3.zero, (a, p) => a + p) / pts.Count;
            into.bone = body.bones[b];
            into.centre = c;
            into.radius = pts.Average(p => (p - c).magnitude);
            report.Add($"{boneName} r {into.radius * Mathf.Abs(into.bone.lossyScale.x):0.###} m ({pts.Count} corners)");
            return true;
        }

        private static string Log(string message)
        {
            string s = message.StartsWith(Tag) ? message : $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
