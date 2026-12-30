using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.Enemies.EditorTools
{
    /// <summary>
    /// The giant snowman's ice attacks (plan/game/429-Snowman-Ice-Attacks.md, 2026-12-30). Set Up makes their models, materials
    /// and Assets/Resources/Snowman Ice Attacks.asset (it can be run again: numbers and switches changed by hand stay). The
    /// switches: Off, Trial (the Editor and test builds), On, and one for each attack. Force ... is for Play mode only. No scene
    /// and no prefab is touched; way back: Ice > Off.
    /// </summary>
    public static class SnowmanIceMenu
    {
        private const string Menu = "Tools/429 Game/Enemies/Snowman Ice Attacks/";
        private const string AssetPath = "Assets/Resources/" + IceAttackSettings.ResourceName + ".asset";
        private const string Folder = "Assets/Themes/Christmas/Effects/Ice";
        private const string Kenney = "Assets/Audio/Kenney Audio/kenney_interface-sounds/Audio/";

        // ---------- set up ----------

        [MenuItem(Menu + "Set Up (Models, Materials, Settings)", priority = 0)]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Snowman Ice] Stop playing first."); return; }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Themes/Christmas/Effects", "Ice");
            var set = AssetDatabase.LoadAssetAtPath<IceAttackSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<IceAttackSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
            }
            set.ice3d = Mat("Ice", "Universal Render Pipeline/Particles/Unlit", false);
            set.snow3d = Mat("Ice Snow", "Universal Render Pipeline/Particles/Simple Lit", false);
            set.marks = Mat("Ice Marks", "Universal Render Pipeline/Particles/Unlit", true);
            set.clusters = new[] { Save("Ice Cluster 1", Cluster(1)), Save("Ice Cluster 2", Cluster(2)), Save("Ice Cluster 3", Cluster(3)) };
            set.tooth = Save("Ice Tooth", Tooth());
            set.ball = Save("Ice Snowball", Snowball());
            set.chips = Chips(set.ice3d, Save("Ice Chip", Chip()));
            set.puff = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Themes/Christmas/Effects/Snow_Arm_Puff.prefab");
            if (set.crackSound == null) set.crackSound = Clip(Kenney + "glass_005.ogg");
            if (set.breakSound == null) set.breakSound = Clip("Assets/Audio/SFX/glass_break_2.wav");
            if (set.chipSound == null) set.chipSound = Clip(Kenney + "glass_002.ogg");
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log("[Snowman Ice] Set up: " + Say(set), set);
        }

        private static AudioClip Clip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning("[Snowman Ice] No sound at " + path);
            return clip;
        }

        private static Material Mat(string name, string shader, bool mark)
        {
            string path = $"{Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                if (mat.shader.name != shader) mat.shader = Shader.Find(shader);
                return mat;
            }
            mat = new Material(Shader.Find(shader)) { name = name };
            mat.SetColor("_BaseColor", Color.white);
            // The cracks and the ball's marks are flat colours: no texture, no light of its own, seen from outside only.
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Cull", mark ? 0f : 2f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            // The marks after the floor and everything solid, so nothing behind them is drawn twice.
            if (mark) mat.renderQueue = 2460;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Mesh Save(string name, Mesh made)
        {
            string path = $"{Folder}/{name}.asset";
            made.name = name;
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null)
            {
                AssetDatabase.CreateAsset(made, path);
                return made;
            }
            // (The same asset, so nothing that uses it loses it.)
            EditorUtility.CopySerialized(made, old);
            old.name = name;
            EditorUtility.SetDirty(old);
            Object.DestroyImmediate(made);
            return old;
        }

        // ---------- models: flat faces, a dark foot, blue sides, pale tips ----------

        private static readonly Color Navy = new(0.07f, 0.13f, 0.33f), Deep = new(0.13f, 0.38f, 0.72f), Cyan = new(0.35f, 0.78f, 0.98f), Pale = new(0.9f, 0.985f, 1f),
            Violet = new(0.36f, 0.27f, 0.93f);

        private sealed class Build
        {
            /// <summary>Light from above and a little from one side, painted into the colours (the crystals' material has none).</summary>
            public bool painted = true;
            private static readonly Vector3 Light = new Vector3(0.35f, 0.75f, -0.5f).normalized;

            private readonly List<Vector3> v = new();
            private readonly List<Color> c = new();

            public void Tri(Vector3 p, Vector3 q, Vector3 r, Color a, Color b, Color d)
            {
                v.Add(p); v.Add(q); v.Add(r);
                if (painted)
                {
                    float lit = 0.74f + 0.42f * Mathf.Clamp01(Vector3.Dot(Vector3.Cross(q - p, r - p).normalized, Light) * 0.6f + 0.4f);
                    a *= lit; b *= lit; d *= lit;
                    a.a = b.a = d.a = 1f;
                }
                c.Add(a); c.Add(b); c.Add(d);
            }

            public Mesh Done()
            {
                var mesh = new Mesh();
                mesh.SetVertices(v);
                mesh.SetColors(c);
                var tris = new int[v.Count];
                var uv = new Vector2[v.Count];
                for (int i = 0; i < tris.Length; i++) tris[i] = i;
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // One crystal: a many-sided foot, wider in its middle, and a slanted tip.
        private static void Crystal(Build into, System.Random r, Vector3 foot, Vector3 lean, float high, float wide, int sides, Color middle, float pale = 0.6f)
        {
            float R(float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble());
            var up = (Vector3.up + lean).normalized;
            var turn = Quaternion.FromToRotation(Vector3.up, up);
            float start = R(0f, 360f);
            var low = new Vector3[sides];
            var mid = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                var way = Quaternion.Euler(0f, start + i * 360f / sides, 0f) * Vector3.forward;
                low[i] = foot + turn * (way * wide * 0.42f) + Vector3.down * 0.05f;
                mid[i] = foot + turn * (way * wide * R(0.47f, 0.55f) + Vector3.up * high * R(0.3f, 0.4f));
                top[i] = foot + turn * (way * wide * R(0.3f, 0.4f) + Vector3.up * high * R(0.66f, 0.76f));
            }
            var tip = foot + turn * (Vector3.up * high + new Vector3(R(-0.12f, 0.12f), 0f, R(-0.12f, 0.12f)) * wide);
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                float shade = R(0.82f, 1.1f);
                Color foot0 = Navy, m = middle * shade, t = Color.Lerp(middle, Pale, pale) * shade;
                into.Tri(low[i], mid[i], mid[n], foot0, m, m);
                into.Tri(low[i], mid[n], low[n], foot0, m, foot0);
                float shade2 = R(0.9f, 1.12f);
                into.Tri(mid[i], top[i], top[n], m * shade2, t * shade2, t * shade2);
                into.Tri(mid[i], top[n], mid[n], m * shade2, t * shade2, m * shade2);
                into.Tri(top[i], tip, top[n], t, Pale, t);
            }
        }

        // About 1 m high and across, five or six crystals leaning out.
        private static Mesh Cluster(int seed)
        {
            var r = new System.Random(429 + seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble());
            var b = new Build();
            Crystal(b, r, new Vector3(R(-0.05f, 0.05f), 0f, R(-0.05f, 0.05f)), new Vector3(R(-0.15f, 0.15f), 0f, R(-0.05f, 0.2f)), 1f, 0.42f, 5, Cyan);
            int round = 4 + seed % 2;
            for (int i = 0; i < round; i++)
            {
                var way = Quaternion.Euler(0f, i * 360f / round + R(-16f, 16f), 0f) * Vector3.forward;
                Crystal(b, r, way * R(0.2f, 0.27f), way * R(0.35f, 0.65f), R(0.45f, 0.72f), R(0.24f, 0.32f), 5, Color.Lerp(Deep, Cyan, R(0.25f, 0.95f)));
            }
            return b.Done();
        }

        // Of the ring: 1 m wide, three points in a row, the middle one highest; violet, so it isn't the line's ice.
        private static Mesh Tooth()
        {
            var r = new System.Random(4290);
            var b = new Build();
            Crystal(b, r, Vector3.zero, new Vector3(0f, 0f, 0.18f), 1f, 0.52f, 5, Color.Lerp(Violet, Cyan, 0.16f), 0.25f);
            Crystal(b, r, new Vector3(-0.31f, 0f, 0.03f), new Vector3(-0.16f, 0f, 0.22f), 0.72f, 0.42f, 5, Color.Lerp(Violet, Cyan, 0.04f), 0.25f);
            Crystal(b, r, new Vector3(0.31f, 0f, -0.03f), new Vector3(0.16f, 0f, 0.22f), 0.78f, 0.42f, 5, Color.Lerp(Violet, Cyan, 0.32f), 0.25f);
            return b.Done();
        }

        private static Mesh Chip()
        {
            var b = new Build();
            Crystal(b, new System.Random(42), Vector3.zero, new Vector3(0.1f, 0f, 0.05f), 1f, 0.6f, 4, Cyan);
            return b.Done();
        }

        // 1 m across: a ball of 80 flat faces, dark blue cracks along some of their edges.
        private static Mesh Snowball()
        {
            var r = new System.Random(4291);
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var p = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
                new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };
            for (int i = 0; i < p.Count; i++) p[i] = p[i].normalized;
            int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var mid = new Dictionary<(int, int), int>();
            int Mid(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (mid.TryGetValue(key, out int m)) return m;
                p.Add(((p[a] + p[b]) * 0.5f).normalized);
                return mid[key] = p.Count - 1;
            }
            var faces = new List<int>();
            for (int i = 0; i < f.Length; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                faces.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            for (int i = 0; i < p.Count; i++) p[i] *= 0.5f * Mathf.Lerp(0.94f, 1.04f, (float)r.NextDouble());
            // A crack is as wide on both its sides.
            var cracks = new Dictionary<(int, int), float>();
            float Crack(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (cracks.TryGetValue(key, out float w)) return w;
                return cracks[key] = r.NextDouble() < 0.42 ? Mathf.Lerp(0.05f, 0.13f, (float)r.NextDouble()) : 0f;
            }
            var build = new Build { painted = false };
            for (int i = 0; i < faces.Count; i += 3)
            {
                int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                Vector3 pa = p[a], pb = p[b], pc = p[c];
                var snow = Color.Lerp(new Color(0.72f, 0.86f, 0.98f), Color.white, (float)r.NextDouble());
                float wab = Crack(a, b), wbc = Crack(b, c), wca = Crack(c, a);
                // Inside corners: pushed in from the two edges that meet there.
                Vector3 ia = pa + (pc - pa) * wab + (pb - pa) * wca, ib = pb + (pa - pb) * wbc + (pc - pb) * wab, ic = pc + (pb - pc) * wca + (pa - pc) * wbc;
                build.Tri(ia, ib, ic, snow, snow, snow);
                void Edge(Vector3 o0, Vector3 o1, Vector3 i0, Vector3 i1)
                {
                    build.Tri(o0, o1, i1, Navy, Navy, Deep);
                    build.Tri(o0, i1, i0, Navy, Deep, Deep);
                }
                Edge(pa, pb, ia, ib);
                Edge(pb, pc, ib, ic);
                Edge(pc, pa, ic, ia);
            }
            return build.Done();
        }

        // A few bits of ice flying off, gone in under a second.
        private static GameObject Chips(Material ice, Mesh chip)
        {
            string path = Folder + "/Ice_Chips.prefab";
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (old != null) return old;
            var go = new GameObject("Ice_Chips");
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop();
            var main = particles.main;
            main.duration = 0.8f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.17f);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.3f;
            main.maxParticles = 8;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 7) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.25f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.9f), new Keyframe(1f, 0f)));
            var spin = particles.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = chip;
            look.sharedMaterial = ice;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            var made = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return made;
        }

        // ---------- switches ----------

        private static IceAttackSettings Set()
        {
            var set = AssetDatabase.LoadAssetAtPath<IceAttackSettings>(AssetPath);
            if (set == null) Debug.LogWarning("[Snowman Ice] Run Set Up first.");
            return set;
        }

        private static void Change(System.Action<IceAttackSettings> how)
        {
            var set = Set();
            if (set == null) return;
            Undo.RecordObject(set, "Snowman Ice");
            how(set);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            Debug.Log("[Snowman Ice] " + Say(set) + " (from the next fight on)", set);
        }

        private static string Say(IceAttackSettings s) =>
            $"ice {s.ice}; line {On(s.frostFissure)}, avalanche {On(s.avalanche)}, ring {On(s.frozenRing)}; breath {On(s.snowBreath)}, icicles {On(s.icicles)}, " +
            $"prison {On(s.icePrison)}, Last Laugh {On(s.lastLaugh)}, harder lines with Defence {On(s.tierPatterns)}";

        private static string On(bool on) => on ? "on" : "off";

        [MenuItem(Menu + "Ice/Off (He Fights As Before)", priority = 20)] private static void Off() => Change(s => s.ice = IceAttackSettings.Master.Off);
        [MenuItem(Menu + "Ice/Trial (Editor And Test Builds)", priority = 21)] private static void Trial() => Change(s => s.ice = IceAttackSettings.Master.Trial);
        [MenuItem(Menu + "Ice/On (Everywhere)", priority = 22)] private static void Everywhere() => Change(s => s.ice = IceAttackSettings.Master.On);

        [MenuItem(Menu + "Attacks/Frost Fissure (On Or Off)", priority = 30)] private static void A1() => Change(s => s.frostFissure = !s.frostFissure);
        [MenuItem(Menu + "Attacks/Snowball Avalanche (On Or Off)", priority = 31)] private static void A2() => Change(s => s.avalanche = !s.avalanche);
        [MenuItem(Menu + "Attacks/Frozen Ring (On Or Off)", priority = 32)] private static void A3() => Change(s => s.frozenRing = !s.frozenRing);
        [MenuItem(Menu + "Attacks/Trial - Giant Snow Breath (On Or Off)", priority = 50)] private static void A4() => Change(s => s.snowBreath = !s.snowBreath);
        [MenuItem(Menu + "Attacks/Trial - Falling Icicles (On Or Off)", priority = 51)] private static void A5() => Change(s => s.icicles = !s.icicles);
        [MenuItem(Menu + "Attacks/Trial - Ice Prison (On Or Off)", priority = 52)] private static void A6() => Change(s => s.icePrison = !s.icePrison);
        [MenuItem(Menu + "Attacks/Trial - The Last Laugh (On Or Off)", priority = 53)] private static void A7() => Change(s => s.lastLaugh = !s.lastLaugh);
        [MenuItem(Menu + "Attacks/Trial - Harder Lines With Defence (On Or Off)", priority = 54)] private static void A8() => Change(s => s.tierPatterns = !s.tierPatterns);

        [MenuItem(Menu + "Show The Switches", priority = 40)]
        private static void Show()
        {
            var set = Set();
            if (set != null) Debug.Log("[Snowman Ice] " + Say(set), set);
        }

        // ---------- Play mode ----------

        private static void Force(PumpkinBossBrain.IceKind kind, int lanes = 0)
        {
            PumpkinBossBrain.ForceIce = kind;
            PumpkinBossBrain.ForceLanes = lanes;
            Debug.Log($"[Snowman Ice] His next free move: {kind}{(lanes > 1 ? " x" + lanes : "")}.");
        }

        [MenuItem(Menu + "Play Mode/Next: Frost Fissure", priority = 60)] private static void F1() => Force(PumpkinBossBrain.IceKind.Fissure, 1);
        [MenuItem(Menu + "Play Mode/Next: Frost Fissure, Two Lines", priority = 61)] private static void F2() => Force(PumpkinBossBrain.IceKind.Fissure, 2);
        [MenuItem(Menu + "Play Mode/Next: Frost Fissure, Three Lines", priority = 62)] private static void F3() => Force(PumpkinBossBrain.IceKind.Fissure, 3);
        [MenuItem(Menu + "Play Mode/Next: Snowball Avalanche", priority = 63)] private static void F4() => Force(PumpkinBossBrain.IceKind.Avalanche);
        [MenuItem(Menu + "Play Mode/Next: Frozen Ring", priority = 64)] private static void F5() => Force(PumpkinBossBrain.IceKind.Ring);
        [MenuItem(Menu + "Play Mode/Next: Giant Snow Breath", priority = 65)] private static void F6() => Force(PumpkinBossBrain.IceKind.Breath);
        [MenuItem(Menu + "Play Mode/Next: Falling Icicles", priority = 66)] private static void F7() => Force(PumpkinBossBrain.IceKind.Icicles);
        [MenuItem(Menu + "Play Mode/Next: Ice Prison", priority = 67)] private static void F8() => Force(PumpkinBossBrain.IceKind.Prison);
        [MenuItem(Menu + "Play Mode/Next: The Last Laugh", priority = 68)] private static void F9() => PumpkinBossBrain.ForceLaugh = true;
        [MenuItem(Menu + "Play Mode/Forget The Forces", priority = 80)] private static void F0() => PumpkinBossBrain.ForgetIceForces();

        [MenuItem(Menu + "Play Mode/Write Down What He Cast", priority = 81)]
        private static void Notes()
        {
            var text = new StringBuilder("[Snowman Ice] Casts so far:");
            foreach (var note in PumpkinBossBrain.IceNotes) text.Append('\n').Append(note);
            Debug.Log(text.ToString());
        }

        [MenuItem(Menu + "Play Mode/Next: Frost Fissure", true)] private static bool V1() => EditorApplication.isPlaying;
        [MenuItem(Menu + "Play Mode/Next: Frost Fissure, Two Lines", true)] private static bool V2() => EditorApplication.isPlaying;
        [MenuItem(Menu + "Play Mode/Next: Frost Fissure, Three Lines", true)] private static bool V3() => EditorApplication.isPlaying;
        [MenuItem(Menu + "Play Mode/Next: Snowball Avalanche", true)] private static bool V4() => EditorApplication.isPlaying;
        [MenuItem(Menu + "Play Mode/Next: Frozen Ring", true)] private static bool V5() => EditorApplication.isPlaying;
        [MenuItem(Menu + "Play Mode/Next: Giant Snow Breath", true)] private static bool V6() => EditorApplication.isPlaying;
        [MenuItem(Menu + "Play Mode/Next: Falling Icicles", true)] private static bool V7() => EditorApplication.isPlaying;
        [MenuItem(Menu + "Play Mode/Next: Ice Prison", true)] private static bool V8() => EditorApplication.isPlaying;
        [MenuItem(Menu + "Play Mode/Next: The Last Laugh", true)] private static bool V9() => EditorApplication.isPlaying;

        // ---------- the sums, without playing ----------

        [MenuItem(Menu + "Check The Hit Sums", priority = 41)]
        private static void CheckMenu() => Debug.Log(Check());

        /// <summary>The line, the ring and the balls against players at their edges, on whole frames and on one long one.</summary>
        public static string Check()
        {
            var text = new StringBuilder();
            int bad = 0;
            void Want(string what, bool got, bool want)
            {
                if (got == want) return;
                bad++;
                text.Append("\n  WRONG: ").Append(what).Append(got ? " was hit" : " was not hit");
            }
            Vector2 from = new(1f, 2f), dir = new Vector2(0.6f, 0.8f), side = new(0.8f, -0.6f);
            const float half = 0.7f, thick = 0.35f, length = 10f;
            Vector2 At(float along, float aside) => from + dir * along + side * aside;
            bool Run(float dt, System.Func<float, Vector2> player, System.Func<float, bool> jumped = null)
            {
                float t = 0f;
                while (t * 12f < length + thick)
                {
                    float n = t + dt;
                    if (IceHit.Lane(from, dir, length, half, thick, t * 12f, n * 12f, player(t), player(n), jumped != null && jumped(n))) return true;
                    t = n;
                }
                return false;
            }
            foreach (float dt in new[] { 1f / 90f, 1f / 72f, 1f / 20f, 0.25f, 1.2f })
            {
                string f = $" ({dt * 1000f:0} ms a frame)";
                Want("in the middle" + f, Run(dt, _ => At(5f, 0f)), true);
                Want("just inside, right" + f, Run(dt, _ => At(5f, 0.69f)), true);
                Want("just inside, left" + f, Run(dt, _ => At(5f, -0.69f)), true);
                Want("just outside, right" + f, Run(dt, _ => At(5f, 0.71f)), false);
                Want("just outside, left" + f, Run(dt, _ => At(5f, -0.71f)), false);
                Want("at its very end" + f, Run(dt, _ => At(9.98f, 0f)), true);
                Want("just past its end" + f, Run(dt, _ => At(10.05f, 0f)), false);
                Want("behind its start" + f, Run(dt, _ => At(-0.1f, 0f)), false);
                // Walks over at 1.5 m/s: out before it comes, in after it has gone, on it as it passes.
                Want("walked out in time" + f, Run(dt, t => At(8f, 0.5f + 1.5f * t)), false);
                Want("walked in behind it" + f, Run(dt, t => At(3f, 1.4f - 1.5f * t)), false);
                Want("walked into it" + f, Run(dt, t => At(8f, 1.4f - 1.5f * t)), true);
            }
            // A teleport over the lane, in the frame the front passes.
            Want("teleported over it", IceHit.Lane(from, dir, length, half, thick, 4.8f, 5.1f, At(5f, -2f), At(5f, 2f), true), false);
            Want("teleported onto its front", IceHit.Lane(from, dir, length, half, thick, 4.8f, 5.1f, At(5f, -2f), At(5f, 0f), true), true);
            Want("teleported behind its front", IceHit.Lane(from, dir, length, half, thick, 4.8f, 5.1f, At(5f, -2f), At(4f, 0f), true), false);

            bool Ring(float dt, float first, System.Func<float, Vector2> player)
            {
                for (float t = 0f; t * 4f + 1.9f < 12f; t += dt)
                    if (IceHit.Ring(Vector2.zero, 1.9f + t * 4f, 1.9f + (t + dt) * 4f, 0.45f, 3, 42f, first, player(t), player(t + dt), false)) return true;
                return false;
            }
            Vector2 Round(float degrees, float far) => new(Mathf.Sin(degrees * Mathf.Deg2Rad) * far, Mathf.Cos(degrees * Mathf.Deg2Rad) * far);
            foreach (float dt in new[] { 1f / 90f, 1f / 72f, 1f / 20f, 0.25f })
                foreach (float first in new[] { 0f, 10f, 119f, 350f, -725f })
                    for (int gap = 0; gap < 3; gap++)
                    {
                        float at = first + gap * 120f;
                        string f = $" (gap {gap} from {first:0}, {dt * 1000f:0} ms a frame)";
                        Want("in the gap" + f, Ring(dt, first, _ => Round(at, 5f)), false);
                        Want("just inside the gap" + f, Ring(dt, first, _ => Round(at + 20.8f, 5f)), false);
                        Want("just inside the gap, left" + f, Ring(dt, first, _ => Round(at - 20.8f, 5f)), false);
                        Want("just beside the gap" + f, Ring(dt, first, _ => Round(at + 21.2f, 5f)), true);
                        Want("just beside the gap, left" + f, Ring(dt, first, _ => Round(at - 21.2f, 5f)), true);
                        Want("between two gaps" + f, Ring(dt, first, _ => Round(at + 60f, 5f)), true);
                        Want("ran in through a gap" + f, Ring(dt, first, t => Round(at, Mathf.Max(1f, 7f - 3f * t))), false);
                    }
            float near = IceHit.Nearest(new Vector2(0f, 0f), new Vector2(0f, 4f), new Vector2(0.5f, 2f), new Vector2(0.5f, 2f), false);
            Want($"a ball past them ({near:0.00} m)", Mathf.Abs(near - 0.5f) < 0.001f, true);
            near = IceHit.Nearest(new Vector2(0f, 0f), new Vector2(0f, 0.1f), new Vector2(-3f, 0f), new Vector2(3f, 0f), true);
            Want($"a teleport over a ball ({near:0.00} m)", near > 2.9f, true);
            return bad == 0 ? "[Snowman Ice] The hit sums are right." : $"[Snowman Ice] {bad} wrong:" + text;
        }
    }
}
