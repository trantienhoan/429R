using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The one riddle wall of the back road, used again for every riddle: three doors, the question over them, an answer on each
    /// door's shield, the gold frame round the door the player is in line with, and the short sign down the road after it.
    /// Everything is made once (the road opening is a calm moment); a run only moves parts and writes numbers into meshes
    /// that are already there. Runner Riddles says what happens; this only shows it.
    /// </summary>
    public class RunnerGateWall
    {
        private enum Act { Hidden, Standing, Burst, Bonk, Down }

        private static readonly Color32 Ivory = new(255, 246, 222, 255), Gold = new(255, 214, 84, 255), Ink = new(20, 92, 60, 255);
        private static readonly Color32 White = new(255, 255, 255, 255), Green = new(120, 232, 84, 255), Red = new(255, 92, 72, 255);

        // The model's measures (Tools/Art/Riddle_Gate/model.py).
        private const float Lane = 1.6f, Hinge = 0.60f, Foot = 0.02f, High = 4.5f;
        private const float PanelY = 3.24f, PanelWide = 4.5f, PanelCell = 1.22f, PanelOut = -0.07f;
        private const float ShieldY = 1.27f, ShieldWide = 0.74f, ShieldCell = 0.84f, ShieldOut = -0.115f;
        private const float FrameOut = 0f, PointerY = 2.21f, PointerOut = -0.27f;
        // Seconds: a door out of the way, the boards in the air, the wall down, the sign after it.
        private const float ClearSeconds = 0.16f, BoardSeconds = 0.6f, DownSeconds = 0.4f, CueSeconds = 1.3f, NodSeconds = 1.5f;
        private const float CueAhead = 9f, CueY = 2.45f, CueCell = 0.95f;

        private readonly Transform root, frame, pointer, lowHinge, topHinge, cue;
        private readonly Transform posts;
        private readonly Transform[] leaves = new Transform[3], planks;
        private readonly Vector3[] plankHome;
        private readonly Strip panel = new(18), cueStrip = new(8), stars = new(18);
        private readonly Strip[] shields = { new(2), new(2), new(2) };
        private readonly Strip bent = new(2);
        private readonly GameObject bentLow, bentTop;
        private readonly Transform starsAt;
        private readonly int[] words = new int[5];
        private Act act = Act.Hidden;
        private float since, downSince = -1f, cueSince = -1f, nodSince = -1f, starsSince = -1f;
        private int lane = -1, warm, starCount;
        private bool dizzy;

        /// <summary>Nothing of it is to be seen (the sign after it may still be).</summary>
        public bool Free => act == Act.Hidden && warm == 0;
        public Vector3 PanelAt => root.TransformPoint(new Vector3(0f, PanelY, 0f));
        public int Renderers { get; private set; }

        public RunnerGateWall(Transform road, RiddleGateLook look, bool snow)
        {
            root = Holder("Riddle Gate", road);
            Part("Wall", look.wall, look.wood, root);
            if (snow && look.snow != null) Part("Snow", look.snow, look.wood, root);
            posts = Part("Posts", look.posts, look.wood, root);
            panel.Make("Question", look.signs, root, new Vector3(0f, PanelY, PanelOut));
            for (int i = 0; i < 3; i++)
            {
                leaves[i] = Holder("Door " + (i + 1), root);
                Part("Leaf", look.leaf, look.wood, leaves[i]);
                shields[i].Make("Answer", look.signs, leaves[i], new Vector3(0f, ShieldY, ShieldOut));
            }
            // The door that says no: it folds at its strap and falls flat, away from the player.
            lowHinge = Holder("Bent Door", root);
            bentLow = Part("Low", look.low, look.wood, lowHinge).gameObject;
            topHinge = Holder("Bent Door Top", lowHinge);
            topHinge.localPosition = new Vector3(0f, Hinge - Foot, 0f);
            bentTop = Part("Top", look.top, look.wood, topHinge).gameObject;
            bent.Make("Answer", look.signs, topHinge, new Vector3(0f, ShieldY - Hinge, ShieldOut));
            planks = new Transform[look.planks.Length];
            plankHome = look.plankAt;
            for (int i = 0; i < planks.Length; i++) planks[i] = Part("Board " + (i + 1), look.planks[i], look.wood, root);
            frame = Part("Frame", look.frame, look.wood, root);
            pointer = Part("Pointer", look.pointer, look.wood, root);
            pointer.localScale = Vector3.one * 0.85f;
            cue = Holder("Riddle Cue", road);
            cueStrip.Make("Sign", look.signs, cue, Vector3.zero);
            // (No particle system: the dark first walk of the story switches those off.)
            starsAt = Holder("Riddle Stars", road);
            stars.Make("Stars", look.signs, starsAt, Vector3.zero, 12f);
            Renderers = root.GetComponentsInChildren<Renderer>(true).Length + 2;
            Hide();
        }

        /// <summary>The meshes it made go.</summary>
        public void Dispose()
        {
            panel.Dispose();
            cueStrip.Dispose();
            stars.Dispose();
            bent.Dispose();
            foreach (var s in shields) s.Dispose();
        }

        // ---------- what happens ----------

        /// <summary>Drawn small in front of the eyes for a few frames, so the first wall on the road costs nothing new.</summary>
        public void Warm() => warm = 4;

        /// <summary>It stands at s, whole, with a clover where the question will be.</summary>
        public void Stand(float s)
        {
            act = Act.Standing;
            since = 0f;
            downSince = nodSince = -1f;
            lane = -1;
            root.localPosition = new Vector3(0f, 0f, s);
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one;
            posts.localPosition = Vector3.zero;
            for (int i = 0; i < 3; i++)
            {
                leaves[i].localPosition = new Vector3((i - 1) * Lane, 0f, 0f);
                leaves[i].gameObject.SetActive(true);
                shields[i].Show(false);
            }
            posts.gameObject.SetActive(true);
            lowHinge.gameObject.SetActive(false);
            foreach (var p in planks) p.gameObject.SetActive(false);
            frame.gameObject.SetActive(false);
            pointer.gameObject.SetActive(false);
            words[0] = RunnerPuzzle.Of(GateSign.Clover);
            panel.Write(words, 1, PanelWide, PanelCell * 0.9f, false);
            panel.Show(true);
            root.gameObject.SetActive(true);
        }

        /// <summary>The question and the three answers are up. Nod: the pointer hops for a moment (the run's first).</summary>
        public void Ask(RunnerPuzzle puzzle, bool nod)
        {
            panel.Write(puzzle.parts, puzzle.count, PanelWide, PanelCell, puzzle.Cards);
            for (int i = 0; i < 3; i++)
            {
                words[0] = puzzle.answers[i];
                shields[i].Write(words, 1, ShieldWide, ShieldCell, false);
                shields[i].Show(true);
            }
            nodSince = nod ? 0f : -1f;
        }

        /// <summary>The frame and the pointer are at this door: the same for each, it says nothing about the answer.</summary>
        public void Light(int door)
        {
            lane = door;
            float x = (door - 1) * Lane;
            frame.localPosition = new Vector3(x, 0f, FrameOut);
            pointer.localPosition = new Vector3(x, PointerY, PointerOut);
            frame.gameObject.SetActive(true);
            pointer.gameObject.SetActive(true);
        }

        /// <summary>The right door bursts open.</summary>
        public void Burst(int door, int streak, bool gold)
        {
            Resolve(Act.Burst, door);
            float x = (door - 1) * Lane;
            for (int i = 0; i < planks.Length; i++)
            {
                planks[i].gameObject.SetActive(true);
                planks[i].localPosition = plankHome[i] + new Vector3(x, 0f, 0f);
                planks[i].localRotation = Turned;
                planks[i].localScale = Vector3.one;
            }
            int n = 0;
            words[n++] = RunnerPuzzle.Of(GateSign.Check);
            words[n++] = RunnerPuzzle.Of(GateSign.Flame);
            words[n++] = Mathf.Min(streak, 99);
            Cue(n, x);
            Shine(root.localPosition + new Vector3(x, 1.5f, 1.2f), gold ? 18 : 7, false);
        }

        /// <summary>The wrong door: BONK. It folds away, and the sign shows the right answer.</summary>
        public void Bonk(int door, int answer)
        {
            Resolve(Act.Bonk, door);
            float x = (door - 1) * Lane;
            lowHinge.localPosition = new Vector3(x, Foot, 0f);
            lowHinge.localRotation = topHinge.localRotation = Quaternion.identity;
            lowHinge.gameObject.SetActive(true);
            bent.Copy(shields[door]);
            int n = 0;
            words[n++] = RunnerPuzzle.Of(GateSign.Cross);
            words[n++] = answer;
            words[n++] = RunnerPuzzle.Of(GateSign.Check);
            Cue(n, x);
            Shine(cue.localPosition + new Vector3(0f, 0.75f, 0f), 5, true);
        }

        /// <summary>It just goes, and nothing happened (no fair chance to answer).</summary>
        public void Down()
        {
            if (act == Act.Hidden || downSince >= 0f) return;
            frame.gameObject.SetActive(false);
            pointer.gameObject.SetActive(false);
            if (act == Act.Standing) act = Act.Down;
            downSince = 0f;
        }

        public void Hide()
        {
            act = Act.Hidden;
            warm = 0;
            cueSince = downSince = starsSince = -1f;
            root.gameObject.SetActive(false);
            cue.gameObject.SetActive(false);
            starsAt.gameObject.SetActive(false);
        }

        private void Resolve(Act what, int door)
        {
            act = what;
            since = 0f;
            lane = door;
            frame.gameObject.SetActive(false);
            pointer.gameObject.SetActive(false);
            leaves[door].gameObject.SetActive(false);
        }

        private void Cue(int count, float x)
        {
            cueStrip.Write(words, count, 4f, CueCell, false);
            cue.localPosition = root.localPosition + new Vector3(x * 0.6f, CueY, CueAhead);
            cue.localScale = Vector3.one * 0.01f;
            cue.gameObject.SetActive(true);
            cueSince = 0f;
        }

        private void Shine(Vector3 at, int count, bool ring)
        {
            starsAt.localPosition = at;
            starCount = count;
            dizzy = ring;
            starsSince = 0f;
            starsAt.gameObject.SetActive(true);
            Twinkle();
        }

        // Right: a handful of gold stars fly ahead of the player and out. Wrong: five go round over the sign, a bit dizzy.
        private void Twinkle()
        {
            float t = starsSince;
            bool any = false;
            stars.Empty();
            for (int i = 0; i < starCount; i++)
            {
                float a = i * 0.618f % 1f, b = (i * 0.37f + 0.2f) % 1f, life = dizzy ? 1.1f : 0.5f + 0.35f * b, k = t / life;
                if (k >= 1f) continue;
                any = true;
                float size = Mathf.Min(1f, 0.3f + k * 5f) * Mathf.Min(1f, (1f - k) * 3.5f);
                if (dizzy)
                {
                    float turn = i * Mathf.PI * 0.4f + t * 5f;
                    stars.Star(new Vector3(Mathf.Cos(turn) * 0.62f, Mathf.Sin(turn * 2f) * 0.05f, Mathf.Sin(turn) * 0.62f), 0.3f * size, Mathf.Sin(turn) * 0.4f);
                }
                else
                {
                    float way = a * Mathf.PI * 2f, fast = 2f + 2.6f * b;
                    var speed = new Vector3(Mathf.Cos(way) * fast, Mathf.Sin(way) * fast * 0.8f + 1.4f, 7f + 2f * a);
                    stars.Star(speed * t + Vector3.down * (3.5f * t * t), (0.22f + 0.16f * b) * size, (a - 0.5f) * 2f + t * 4f * (b - 0.5f));
                }
            }
            stars.End();
            if (any) return;
            starsSince = -1f;
            starsAt.gameObject.SetActive(false);
        }

        /// <summary>Moves what moves (dt 0: the game is paused, everything keeps).</summary>
        public void Tick(float dt)
        {
            if (warm > 0)
            {
                Warming();
                return;
            }
            if (cueSince >= 0f)
            {
                cueSince += dt;
                float k = Mathf.Clamp01(cueSince / 0.16f), gone = Mathf.Clamp01((cueSince - CueSeconds + 0.15f) / 0.15f);
                cue.localScale = Vector3.one * Mathf.Max(0.01f, (k < 1f ? Mathf.Sin(k * Mathf.PI * 0.5f) * 1.12f : 1f) * (1f - gone));
                if (cueSince >= CueSeconds)
                {
                    cueSince = -1f;
                    cue.gameObject.SetActive(false);
                }
            }
            if (starsSince >= 0f)
            {
                starsSince += dt;
                Twinkle();
            }
            if (act == Act.Hidden) return;
            since += dt;
            if (nodSince >= 0f)
            {
                nodSince += dt;
                float hop = nodSince < NodSeconds ? Mathf.Abs(Mathf.Sin(nodSince / NodSeconds * Mathf.PI * 3f)) * 0.22f : 0f;
                pointer.localPosition = new Vector3((lane - 1) * Lane, PointerY + hop, PointerOut);
                if (nodSince >= NodSeconds) nodSince = -1f;
            }
            if (act is Act.Burst or Act.Bonk)
            {
                // The other doors and the posts between them are under the road before the eyes are there.
                float k = Mathf.Clamp01(since / ClearSeconds);
                if (posts.gameObject.activeSelf)
                {
                    float y = -2.45f * k;
                    posts.localPosition = new Vector3(0f, y, 0f);
                    for (int i = 0; i < 3; i++) if (i != lane) leaves[i].localPosition = new Vector3((i - 1) * Lane, y, 0f);
                    if (k >= 1f)
                    {
                        posts.gameObject.SetActive(false);
                        for (int i = 0; i < 3; i++) leaves[i].gameObject.SetActive(false);
                    }
                }
                if (act == Act.Burst) Boards();
                else
                {
                    lowHinge.localRotation = Quaternion.Euler(87f * k * (0.4f + 0.6f * k), 0f, 0f);
                    topHinge.localRotation = Quaternion.Euler(-38f * Mathf.Sin(k * Mathf.PI), 0f, 0f);
                }
            }
            if (downSince >= 0f)
            {
                downSince += dt;
                float k = Mathf.Clamp01(downSince / DownSeconds);
                var p = root.localPosition;
                root.localPosition = new Vector3(p.x, -High * k * k, p.z);
                if (k >= 1f)
                {
                    act = Act.Hidden;
                    downSince = -1f;
                    root.gameObject.SetActive(false);
                }
            }
        }

        // The boards fly ahead, out to the sides and up, faster than the player runs: none ever comes nearer to the eyes than the
        // door was. They are gone in half a second.
        private void Boards()
        {
            float x = (lane - 1) * Lane, t = since;
            bool all = t >= BoardSeconds;
            for (int i = 0; i < planks.Length; i++)
            {
                if (all)
                {
                    planks[i].gameObject.SetActive(false);
                    continue;
                }
                var home = plankHome[i];
                float side = Mathf.Abs(home.x) > 0.1f ? Mathf.Sign(home.x) : i % 2 == 0 ? 1f : -1f;
                bool shield = i == planks.Length - 1;
                var speed = new Vector3(side * (3.8f + 0.5f * (i % 3)), shield ? 7f : 1.2f + home.y * 1.7f, 7f + 0.6f * (i % 4));
                planks[i].localPosition = home + new Vector3(x + speed.x * t, speed.y * t - 5.5f * t * t, speed.z * t);
                planks[i].localRotation = Quaternion.Euler(t * 300f * (0.6f + 0.2f * (i % 3)), t * 160f * side, -t * 420f * side) * Turned;
                planks[i].localScale = Vector3.one * Mathf.Clamp01((BoardSeconds - t) / 0.3f);
            }
        }

        private void Warming()
        {
            var eyes = Camera.main;
            if (eyes == null) return;
            if (warm == 4)
            {
                root.gameObject.SetActive(true);
                cue.gameObject.SetActive(true);
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.SetActive(true);
                starsAt.gameObject.SetActive(true);
            }
            root.position = cue.position = starsAt.position = eyes.transform.position + eyes.transform.forward * 1.5f;
            root.localScale = cue.localScale = Vector3.one * 0.002f;
            if (--warm == 0) Hide();
        }

        // ---------- building it ----------

        // The model looks along +z; the wall looks at the player, who comes from -z.
        private static readonly Quaternion Turned = Quaternion.Euler(0f, 180f, 0f);

        private static Transform Holder(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static Transform Part(string name, Mesh mesh, Material material, Transform parent)
        {
            var t = Holder(name, parent);
            t.localRotation = Turned;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            Plain(t.gameObject.AddComponent<MeshRenderer>(), material);
            return t;
        }

        private static void Plain(Renderer r, Material material)
        {
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        // ---------- a row of signs in one mesh ----------

        /// <summary>
        /// Numbers, signs and pictures side by side, in one mesh that is made once: writing moves its corners. It looks at -z.
        /// </summary>
        private class Strip
        {
            public const int Across = 8, Down = 4;
            // How wide each sign is drawn in its cell (Tools/Art/Riddle_Gate/sheet.py prints them).
            private static readonly float[] Widths =
            {
                0.498f, 0.502f, 0.561f, 0.518f, 0.652f, 0.559f, 0.49f, 0.43f, 0.416f, 0.457f, 0.586f, 0.609f, 0.613f, 0.68f, 0.619f, 0.51f,
                0.818f, 0.57f, 0.83f, 0.777f, 0.752f, 0.689f, 0.67f, 0.654f, 0.877f, 1f,
            };
            private const float Gap = 0.2f, IconGap = 0.09f, DigitGap = 0.05f, CardGap = 0.1f, CardScale = 0.72f;

            private readonly Vector3[] corners;
            private readonly Vector2[] uvs;
            private readonly Color32[] colours;
            private readonly int most;
            private Mesh mesh;
            private GameObject go;
            private int used;

            public Strip(int most)
            {
                this.most = most;
                corners = new Vector3[most * 4];
                uvs = new Vector2[most * 4];
                colours = new Color32[most * 4];
            }

            public void Make(string name, Material material, Transform parent, Vector3 at, float around = 0f)
            {
                mesh = new Mesh { name = "Riddle " + name, hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                var corner = new int[most * 6];
                for (int i = 0; i < most; i++)
                {
                    int v = i * 4, c = i * 6;
                    corner[c] = v;
                    corner[c + 1] = corner[c + 4] = v + 1;
                    corner[c + 2] = corner[c + 3] = v + 2;
                    corner[c + 5] = v + 3;
                }
                mesh.SetVertices(corners);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(colours);
                mesh.SetTriangles(corner, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, around > 0f ? Vector3.one * around : new Vector3(6f, 2f, 0.1f));
                var t = Holder(name, parent);
                t.localPosition = at;
                go = t.gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                Plain(go.AddComponent<MeshRenderer>(), material);
            }

            public void Show(bool on)
            {
                if (go.activeSelf != on) go.SetActive(on);
            }

            public void Dispose()
            {
                if (mesh != null) Object.Destroy(mesh);
                mesh = null;
            }

            private static bool Digits(int part, out int tens, out int ones)
            {
                tens = part / 10;
                ones = part % 10;
                return part >= 0;
            }

            // In cells. (Every card is as wide as a cell.)
            private static float Wide(int part)
            {
                if (!Digits(part, out int tens, out int ones)) return Widths[(int)RunnerPuzzle.Sign(part)];
                return Widths[ones] + (tens > 0 ? (tens > 9 ? 0f : Widths[tens]) + DigitGap : 0f);
            }

            /// <summary>Writes these in the middle, as large as fits (cell: the height of a sign's cell, metres, at most).</summary>
            public void Write(int[] parts, int count, float wide, float cell, bool cards)
            {
                used = 0;
                float all = 0f;
                for (int i = 0; i < count; i++) all += (cards ? 1f : Wide(parts[i])) + (i > 0 ? Between(parts[i - 1], parts[i], cards) : 0f);
                cell = Mathf.Min(cell, wide / Mathf.Max(0.1f, all));
                float x = -all * cell * 0.5f;
                for (int i = 0; i < count; i++)
                {
                    if (i > 0) x += Between(parts[i - 1], parts[i], cards) * cell;
                    float w = (cards ? 1f : Wide(parts[i])) * cell;
                    if (cards) Put((int)GateSign.Card, x + w * 0.5f, cell * 1.12f, parts[i] == RunnerPuzzle.Of(GateSign.Question) ? Gold : Ivory);
                    Part(parts[i], x + w * 0.5f, cards ? cell * CardScale * Mathf.Min(1f, 1.05f / Mathf.Max(0.1f, Wide(parts[i]))) : cell, cards);
                    x += w;
                }
                End();
            }

            private static float Between(int before, int next, bool cards)
            {
                if (cards) return CardGap;
                return RunnerPuzzle.IsIcon(before) && RunnerPuzzle.IsIcon(next) ? IconGap : Gap;
            }

            private void Part(int part, float x, float cell, bool dark)
            {
                if (!Digits(part, out int tens, out int ones))
                {
                    var sign = RunnerPuzzle.Sign(part);
                    Put((int)sign, x, cell, sign switch
                    {
                        GateSign.Check => Green,
                        GateSign.Cross => Red,
                        GateSign.Question => dark ? Ink : Gold,
                        >= GateSign.Plus and <= GateSign.Equals => Gold,
                        _ => White,
                    });
                    return;
                }
                var colour = dark ? Ink : Ivory;
                if (tens == 0 || tens > 9)
                {
                    Put(ones, x, cell, colour);
                    return;
                }
                float left = x - Wide(part) * cell * 0.5f;
                Put(tens, left + Widths[tens] * cell * 0.5f, cell, colour);
                Put(ones, left + (Widths[tens] + DigitGap + Widths[ones] * 0.5f) * cell, cell, colour);
            }

            private void Put(int sign, float x, float cell, Color32 colour)
            {
                if (used >= most) return;
                int v = used++ * 4;
                float h = cell * 0.5f, z = -0.002f * used;   // (each a hair before the last one)
                corners[v] = new Vector3(x - h, -h, z);
                corners[v + 1] = new Vector3(x - h, h, z);
                corners[v + 2] = new Vector3(x + h, -h, z);
                corners[v + 3] = new Vector3(x + h, h, z);
                float u = sign % Across / (float)Across, w = 1f - (sign / Across + 1) / (float)Down;
                uvs[v] = new Vector2(u, w);
                uvs[v + 1] = new Vector2(u, w + 1f / Down);
                uvs[v + 2] = new Vector2(u + 1f / Across, w);
                uvs[v + 3] = new Vector2(u + 1f / Across, w + 1f / Down);
                colours[v] = colours[v + 1] = colours[v + 2] = colours[v + 3] = colour;
            }

            public void Empty() => used = 0;

            /// <summary>One star of its own, turned a little (after Empty; End draws them).</summary>
            public void Star(Vector3 at, float size, float turn)
            {
                if (used >= most) return;
                int v = used * 4;
                Put((int)GateSign.Star, 0f, size, White);
                float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
                for (int i = v; i < v + 4; i++)
                {
                    var c = corners[i];
                    corners[i] = at + new Vector3(c.x * cos - c.y * sin, c.x * sin + c.y * cos, 0f);
                }
            }

            public void End()
            {
                for (int i = used * 4; i < corners.Length; i++) corners[i] = Vector3.zero;
                mesh.SetVertices(corners);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(colours);
            }

            public void Copy(Strip from)
            {
                System.Array.Copy(from.corners, corners, corners.Length);
                System.Array.Copy(from.uvs, uvs, uvs.Length);
                System.Array.Copy(from.colours, colours, colours.Length);
                used = from.used;
                End();
            }
        }
    }
}
