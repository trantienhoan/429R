using System;
using System.Collections;
using System.Collections.Generic;
using Game.Adventure;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Random = UnityEngine.Random;

namespace Balls
{
    /// <summary>
    /// Ball Valley as the Winter Sports Club plays it (docs/429-All-Gates-and-Runner.md section 5A, 2026-12-25), in the same
    /// field with the same balls, holes and black ball:
    /// - Peaceful: six balls lie in a loose rack. Nothing hunts, closes or hurts, and there's no clock. All six holes count.
    ///   With Smash set too it's the crash lane, a trial (Smash Lane, 2026-12-28): things to run into, and whatever goes in counts.
    /// - Battle: 15 balls drop in in groups, the field closes, then the black ball. Time up ends only this game.
    /// What the Knight touched wears a gold rim that gets thinner as the credit runs out. A hole flashes gold for his pocket and
    /// spits a ball back that nobody of his sent. A line on the lawn shows where the edge will be.
    /// Only on with Club set when the valley is made (Winter Games does): the campaign's gate has none of this.
    /// </summary>
    public partial class BallValleyGate
    {
        /// <summary>Its numbers and parts (Gate Games.asset).</summary>
        [Serializable]
        public class ClubRules
        {
            [Header("Peaceful")]
            [Tooltip("Where the six balls lie (x, z in metres from the middle, the player looks along +z): a rack is six in a row of this list.")]
            public Vector2[] racks =
            {
                new(0f, 5f), new(-1.9f, 7.1f), new(1.9f, 7.1f), new(-5.6f, 6.2f), new(5.6f, 6.2f), new(0f, 9f),
                new(-1.6f, 6.6f), new(1.6f, 6.6f), new(-4.6f, 5.4f), new(4.6f, 5.4f), new(-6.9f, 3f), new(6.9f, 3f),
                new(-4.8f, 4.8f), new(-1.6f, 4.8f), new(1.6f, 4.8f), new(4.8f, 4.8f), new(-1.7f, 7.8f), new(1.7f, 7.8f),
            };

            [Header("Battle")]
            [Tooltip("Seconds the six holes light up before the first balls.")]
            [Min(0f)] public float preview = 3f;
            [Tooltip("Balls in a group, and seconds between two groups.")]
            [Min(1)] public int group = 5;
            [Min(0f)] public float groupEvery = 5f;
            [Tooltip("Seconds till a ball that isn't the Knight's flies back out of its hole.")]
            [Min(0f)] public float spitAfter = 0.9f;
            [Tooltip("The line on the lawn: where the edge will be in this many seconds; red in the last ones.")]
            [Min(0f)] public float edgeAhead = 8f;
            [Min(0f)] public float lateSeconds = 60f;
            [Tooltip("Seconds the crown's shadow shows before the black ball falls.")]
            [Min(0f)] public float blackWarning = 2f;
            [Tooltip("A trial, off (0): the black ball always leaves the player at least this many seconds; such a win has its own best.")]
            [Min(0f)] public float blackAtLeast;

            [Header("Its parts")]
            [Tooltip("The gold rim round a ball (draws only its back faces) and the lines on the lawn (unlit, both sides).")]
            public Material rim, lines;
            public CaveFace face;
            [Tooltip("The face stands this far behind the hole's edge.")]
            public float faceBehind = 0.35f;
            [Tooltip("The Champion's crown: its shadow is the black ball's.")]
            public GameObject crown;
        }

        /// <summary>The next valley made plays by these (set it with Free, make it, set it back to null).</summary>
        public static ClubRules Club;
        /// <summary>...and a peaceful one of them has a crash lane (null: as ever).</summary>
        public static SmashLane.Rules Smash;
        /// <summary>The rack the next peaceful game lies in (they take turns), and the crash lane's next places.</summary>
        private static int rackNow, laneNow;

        private static readonly Color Gold = new(1f, 0.78f, 0.2f), Red = new(1f, 0.25f, 0.15f), Shade = new(0.03f, 0.03f, 0.06f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private const float RimWide = 0.16f;

        private ClubRules club;
        private SmashLane.Rules smash;
        private SmashLane lane;
        private GameHud board;
        private readonly CaveFace[] faces = new CaveFace[6];
        private readonly Ring[] rings = new Ring[6];
        private readonly Dictionary<BallPlayer, (Transform rim, float seen)> rims = new();
        private LineRenderer edge;
        private MaterialPropertyBlock block;
        private float lastStroke = -9f;
        private bool helped, lastBall;

        /// <summary>How often the Knight went at a ball (pushing one along is one stroke).</summary>
        public int Strokes { get; private set; }
        public int ChainPoints { get; private set; }
        private float lastPocketTime;
        private int pocketChain;
        private int? pointsTarget;

        private void ShowChainScore()
        {
            if (board == null) return;
            string target = pointsTarget.HasValue ? $"TOP {pointsTarget.Value}" : "GOAL 750";
            board.Title($"{ChainPoints} PTS  /  {target}");
        }
        /// <summary>The black ball got more time than the song had left (Black At Least).</summary>
        public bool Helped => helped;
        public GameHud Board_ => board;
        /// <summary>The crash lane, or null.</summary>
        public SmashLane Lane => lane;

        private bool Calm => free == FreeMode.Peaceful;

        // (After Awake has set the valley up for a free game.)
        private void ClubAwake()
        {
            club = free != FreeMode.No ? Club : null;
            Club = null;
            smash = club != null && Calm && Smash != null && Smash.Ready ? Smash : null;
            Smash = null;
            if (club == null) return;
            var t = stage.tune;
            if (smash != null) t.dampingSmall = smash.ballDamping;
            t.spawnClear = 5f;   // (no ball drops onto the player)
            if (!Calm) return;
            balls = 6;
            boulders = trees = 0;
            t.rockCount = t.treeCount = 0;
        }

        private IEnumerator RunClub()
        {
            Now = Step.Balls;
            block = new MaterialPropertyBlock();
            var valley = stage.valley;
            for (int i = 0; i < 6 && i < valley.caves.Count; i++)
            {
                rings[i] = new Ring(this, "Cave Ring " + (i + 1));
                if (club.face == null) continue;
                faces[i] = Instantiate(club.face, valley.transform);
                faces[i].name = "Cave Face " + (i + 1);
            }
            StartSong();
            if (smash != null)
            {
                lane = new GameObject("Crash Lane").AddComponent<SmashLane>();
                lane.transform.SetParent(stage.valley.transform, false);
                lane.Build(this, stage, smash, ++laneNow);
                LayBalls(SmashLane.Heap(lane.Seed), 0);
                board = GameHud.Open("BALL VALLEY", "BALLS LEFT", clock: false);
                board.Ahead();
                pointsTarget = FreePlayBests.WinterLeader(FreePlayBests.LanePoints);
                ShowChainScore();
                while (Pocketed < balls)
                {
                    board.Say(lane.Words);
                    yield return null;
                }
                board.Say("All in!");
                lane.Finish();
                yield return new WaitForSeconds(0.8f);
                board.Close();
                EndFree(true);
                yield break;
            }
            if (Calm)
            {
                LayRack();
                board = GameHud.Open("BALL VALLEY", "BALLS LEFT", clock: false);
                board.Ahead();
                pointsTarget = FreePlayBests.WinterLeader(FreePlayBests.ValleyPoints);
                ShowChainScore();
                board.Say("Chain shots within 4s!");
                while (Pocketed < balls) yield return null;
                yield return new WaitForSeconds(0.8f);
                board.Close();
                EndFree(true);
                yield break;
            }

            board = GameHud.Open("BALL VALLEY", "BALLS LEFT");
            if (FreePlayBests.WinterLeader("sport.valley", true) is int fastest)
                board.Title($"BEST TIME   {fastest / 60}:{fastest % 60:00}");
            board.Ahead();
            board.Clock(songSeconds);
            board.Say($"{balls} balls, then the black ball.");
            for (float t = 0f; t < club.preview; t += Time.deltaTime)
            {
                foreach (var ring in rings) ring?.Glow(0.15f, Gold);
                yield return null;
            }
            MakeEdge();
            clockAt = Time.time;
            clockOn = true;
            StartCoroutine(Groups());
            while (!blackDead)
            {
                if (Clock >= songSeconds)
                {
                    board.Close();
                    yield return Collapse();
                    yield break;
                }
                if (Pocketed >= balls && !lastBall) StartCoroutine(LastBall());
                yield return null;
            }
            foreach (var ring in rings) ring?.Glow(1f, Gold);
            yield return new WaitForSeconds(0.6f);
            board.Close();
            EndFree(true);
        }

        // Six balls at rest, each its own colour: they only roll when something hits them.
        private void LayRack()
        {
            int racks = Mathf.Max(1, club.racks.Length / balls);
            LayBalls(club.racks, rackNow++ % racks * balls);
        }

        private void LayBalls(Vector2[] places, int from)
        {
            for (int i = 0; i < balls; i++)
            {
                var b = stage.CreateBot();
                b.brain = null;
                b.neverGrows = true;
                var at = places[(from + i) % places.Length];
                stage.SpawnAt(b, new Vector3(at.x, b.SizeRadius(1) + 0.02f, at.y));
                // (The crash lane begins with its colours: not white in a new ball's shield.)
                if (lane != null) b.shieldUntil = 0f;
            }
        }

        private IEnumerator Groups()
        {
            for (int left = balls; left > 0; left -= club.group)
            {
                stage.DropBalls(Mathf.Min(club.group, left), Mathf.Min(2.5f, club.groupEvery));
                if (left > club.group) yield return new WaitForSeconds(club.groupEvery);
            }
        }

        // ------------------------------------------------------------------------------------------------ every frame

        private void ClubUpdate()
        {
            if (rings[0] == null || stage.valley == null) return;
            var caves = stage.valley.caves;
            Vector3 nearBall = Vector3.zero;
            float nearest = float.MaxValue;
            int lit = -1;
            for (int c = 0; c < caves.Count && c < 6; c++)
            {
                var cave = caves[c];
                var pit = cave.mouth + cave.openingOffset;
                float radius = cave.openingRadius > 0f ? cave.openingRadius : cave.width * 0.4f;
                float close = float.MaxValue;
                foreach (var b in stage.players)
                {
                    if (b == null || b.isHuman || !b.alive || b.head == null) continue;
                    close = Mathf.Min(close, (BallValleyStage.Flat(b.Position) - BallValleyStage.Flat(pit)).magnitude - radius);
                }
                rings[c].Place(pit, radius + 0.12f);
                if (faces[c] != null)
                {
                    faces[c].transform.SetPositionAndRotation(BallValleyStage.Flat(pit) + cave.outward * (radius + club.faceBehind), Quaternion.LookRotation(-cave.outward));
                    faces[c].Open(1f - (close - 0.5f) / 4f);
                }
                if (close < nearest)
                {
                    nearest = close;
                    lit = c;
                    nearBall = pit;
                }
            }
            // The first shot: the hole nearest to a ball glows softly (every other one counts just as much).
            if (Calm && Pocketed == 0 && lit >= 0) rings[lit].Glow(0.12f, Gold, 0.55f + 0.2f * Mathf.Sin(Time.time * 2.4f));
            foreach (var ring in rings) ring?.Tick();
            Touches();
            if (board == null) return;
            bool blackNow = Now == Step.BlackPumpkin;
            int number = blackNow ? Mathf.CeilToInt(BlackHealth) : Mathf.Max(0, balls - Pocketed);
            board.Count(number);
            board.Unit(blackNow ? "HEALTH" : number == 1 ? "BALL LEFT" : "BALLS LEFT");
            if (blackNow) board.Title("THE BLACK BALL");
            if (!clockOn) return;
            float left = songSeconds - Clock;
            // The trial: more time for the black ball, let out a little at a time (the field opens again slowly with it).
            if (Now == Step.BlackPumpkin && club.blackAtLeast > 0f && !grown)
            {
                if (left < club.blackAtLeast)
                {
                    helped = true;
                    songSeconds += Time.deltaTime * 6f;
                }
                else grown = true;
            }
            board.Clock(left);
            ShowEdge(left);
        }

        private bool grown;

        // Gold rims on what the Knight touched, thinner and thinner till it's nobody's again; and his strokes.
        private void Touches()
        {
            float now = Time.time;
            foreach (var b in stage.players)
            {
                if (b == null || b.isHuman) continue;
                rims.TryGetValue(b, out var r);
                if (!b.alive || b.head == null)
                {
                    if (r.rim != null) r.rim.gameObject.SetActive(false);
                    continue;
                }
                if (b.head.GetComponent<ClubTouch>() == null) b.head.gameObject.AddComponent<ClubTouch>().ball = b;
                float credit = Calm ? (b.lastHumanTouch > 0f ? 1f : 0f) : 1f - (now - b.lastHumanTouch) / Mathf.Max(0.1f, creditSeconds);
                if (b.lastHumanTouch > r.seen)
                {
                    // His own touch is now; a ball another one sent on has that one's.
                    if (now - b.lastHumanTouch < 0.05f)
                    {
                        if (now - lastStroke > 0.6f) Strokes++;
                        lastStroke = now;
                    }
                    r.seen = b.lastHumanTouch;
                }
                if (credit <= 0f)
                {
                    if (r.rim != null) r.rim.gameObject.SetActive(false);
                }
                else
                {
                    if (r.rim == null) r.rim = Rim(b.head.transform);
                    if (!r.rim.gameObject.activeSelf) r.rim.gameObject.SetActive(true);
                    r.rim.localScale = Vector3.one * (1f + RimWide * Mathf.Sqrt(Mathf.Clamp01(credit)));
                }
                rims[b] = r;
            }
        }

        private Transform Rim(Transform ball)
        {
            var go = new GameObject("Credit Rim");
            go.transform.SetParent(ball, false);
            go.AddComponent<MeshFilter>().sharedMesh = Gfx.SmallSphere;
            var shown = go.AddComponent<MeshRenderer>();
            shown.sharedMaterial = club.rim;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
            return go.transform;
        }

        // ------------------------------------------------------------------------------------------------ pockets

        private void ClubPocket(BallPlayer p, BallPlayer by)
        {
            if (p.TryGetComponent(out ClubOut _)) return;   // (each ball counts once)
            var cave = stage.valley.NearestCave(p.lastPosition);
            int c = stage.valley.caves.IndexOf(cave);
            if (c >= 0 && faces[c] != null) faces[c].Swallow();
            bool mine = lane != null ? lane.Begun : Calm ? p.lastHumanTouch > 0f : (by != null && by.isHuman) || Time.time - p.lastHumanTouch < creditSeconds;
            if (!mine || Now != Step.Balls)
            {
                StartCoroutine(Spit(p, cave, c));
                return;
            }
            p.gameObject.AddComponent<ClubOut>();
            Pocketed++;
            if (Calm)
            {
                pocketChain = pocketChain > 0 && Time.time - lastPocketTime <= 4f ? pocketChain + 1 : 1;
                lastPocketTime = Time.time;
                ChainPoints += 100 + (pocketChain - 1) * 50;
                ShowChainScore();
            }
            rims.Remove(p);
            if (c >= 0) rings[c].Glow(0.9f, Gold);
            Gfx.Sparks(cave.mouth + cave.openingOffset + Vector3.up * 0.5f, Gold, 18, 5f, false);
            Sfx.Play(Sfx.Sound.PlayerPocket, cave.mouth + Vector3.up);
            stage.RemovePlayer(p);
            StartCoroutine(SnowPuff(cave));
            if (lane != null) lane.Cheer(cave.mouth);
            int left = balls - Pocketed;
            if (board != null) board.Say(left == 0 ? "All in!" : Calm ? (pocketChain > 1 ? $"Chain {pocketChain}   +{100 + (pocketChain - 1) * 50}" : "+100") : left == 1 ? "One more." : "");
            Debug.Log($"[BallValley] Club: the player pocketed {p.displayName}: {Pocketed}/{balls} ({(Calm ? Strokes + " strokes" : Clock.ToString("0.0") + " s")}).", this);
        }

        private IEnumerator SnowPuff(Cave cave)
        {
            yield return new WaitForSeconds(0.45f);
            Gfx.Puff(cave.mouth + cave.openingOffset + Vector3.up * 0.4f, new Color(0.95f, 0.97f, 1f, 0.9f), 14, 1.1f, 4f);
        }

        // Not the Knight's pocket: the cave spits it out again, high over its edge and away from the player.
        private IEnumerator Spit(BallPlayer p, Cave cave, int c)
        {
            for (float t = 0f; t < club.spitAfter; t += Time.deltaTime) yield return null;
            if (p == null || p.alive || FreeDone || Now == Step.Collapsed) yield break;
            var from = cave.mouth + cave.openingOffset + Vector3.up * 1.6f;
            var inward = -BallValleyStage.Flat(from);
            float far = Mathf.Clamp(inward.magnitude * 0.55f, 1.5f, 12f);
            inward.Normalize();
            var head = HeadCam();
            var way = inward;
            for (int i = 0; head != null && i < 5; i++)
            {
                way = Quaternion.Euler(0f, new[] { 0f, 25f, -25f, 45f, -45f }[i], 0f) * inward;
                if ((BallValleyStage.Flat(from + way * far) - BallValleyStage.Flat(head.position)).magnitude > 3.5f) break;
            }
            const float up = 7f;
            float seconds = 2f * up / -Physics.gravity.y;
            stage.SpawnAt(p, from);
            if (p.head != null) p.head.rb.linearVelocity = way * (far / seconds) + Vector3.up * up;
            if (c >= 0 && faces[c] != null) faces[c].Swallow();
            Gfx.Puff(from, new Color(0.95f, 0.97f, 1f, 0.9f), 12, 1f, 4f);
        }

        // ------------------------------------------------------------------------------------------------ the black ball

        private Vector3 blackAt;

        // The nearest hole lights up, a crown's shadow shows where the black ball will land, then it falls.
        private IEnumerator LastBall()
        {
            lastBall = true;
            var head = HeadCam();
            var player = head != null ? BallValleyStage.Flat(head.position) : Vector3.zero;
            var valley = stage.valley;
            float room = float.MinValue;
            for (int i = 0; i < 24; i++)
            {
                var at = new Vector3(Random.Range(-valley.SafeHalfX, valley.SafeHalfX) * 0.75f, 0f, Random.Range(-valley.SafeHalfZ, valley.SafeHalfZ) * 0.75f);
                float good = Mathf.Min(4f, valley.DistanceToNearestPit(at)) * 2f + Mathf.Min(6f, (at - player).magnitude);
                if (good <= room) continue;
                room = good;
                blackAt = at;
            }
            board.Say("Break it, or push it in.");
            Transform shadow = null;
            if (club.crown != null)
            {
                shadow = Game.Adventure.ModelLook.Make(club.crown, valley.transform, 1f).transform;
                foreach (var r in shadow.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = club.lines;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    block.SetColor(BaseColor, Shade);
                    r.SetPropertyBlock(block);
                }
            }
            int cave = valley.caves.IndexOf(valley.NearestCave(blackAt));
            float fall = Mathf.Sqrt(2f * stage.tune.spawnDropHeight / -Physics.gravity.y);
            for (float t = 0f; t < club.blackWarning + fall && !blackDead; t += Time.deltaTime)
            {
                if (t >= club.blackWarning && Black == null && Now == Step.Balls) DropBlack();
                if (shadow != null)
                {
                    float size = Mathf.Lerp(0.6f, 2.6f, t / (club.blackWarning + fall));
                    shadow.position = blackAt + Vector3.up * 0.04f;
                    shadow.localScale = new Vector3(size, 0.01f, size);
                }
                if (cave >= 0) rings[cave].Glow(0.15f, Gold);
                yield return null;
            }
            if (Black == null && Now == Step.Balls && !blackDead) DropBlack();
            if (shadow != null) Destroy(shadow.gameObject);
        }

        private bool ClubDropsBlack(BallPlayer b)
        {
            stage.SpawnAt(b, blackAt + Vector3.up * stage.tune.spawnDropHeight);
            return true;
        }

        // ------------------------------------------------------------------------------------------------ lines on the lawn

        private void MakeEdge()
        {
            edge = Line("Where The Edge Will Be", 0.14f, 4);
            edge.loop = true;
        }

        private void ShowEdge(float left)
        {
            if (edge == null) return;
            float s = SizeAt(Mathf.Clamp01((Clock + club.edgeAhead) / songSeconds));
            float x = stage.tune.halfX * s, z = stage.tune.halfZ * s;
            edge.SetPosition(0, new Vector3(-x, 0.05f, -z));
            edge.SetPosition(1, new Vector3(x, 0.05f, -z));
            edge.SetPosition(2, new Vector3(x, 0.05f, z));
            edge.SetPosition(3, new Vector3(-x, 0.05f, z));
            bool late = left < club.lateSeconds;
            edge.widthMultiplier = late ? 0.16f + 0.08f * Mathf.Sin(Time.time * 6f) : 0.12f;
            block.SetColor(BaseColor, late ? Red : Gold);
            edge.SetPropertyBlock(block);
        }

        private LineRenderer Line(string called, float wide, int points)
        {
            var go = new GameObject(called);
            go.transform.SetParent(stage.valley.transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // flat on the lawn
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.alignment = LineAlignment.TransformZ;
            line.sharedMaterial = club.lines;
            line.widthMultiplier = wide;
            line.positionCount = points;
            line.numCornerVertices = 0;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        // A ring round a hole: there while it glows, thinner and thinner as that ends.
        private class Ring
        {
            private const int Points = 28;
            private readonly BallValleyGate gate;
            private readonly LineRenderer line;
            private Color colour = Color.white;
            private Vector3 at;
            private float until, seconds = 1f, strong = 1f, radius;

            public Ring(BallValleyGate gate, string called)
            {
                this.gate = gate;
                line = gate.Line(called, 0.2f, Points);
                line.loop = true;
                line.enabled = false;
            }

            public void Place(Vector3 pit, float wide)
            {
                at = pit;
                radius = wide;
            }

            public void Glow(float forSeconds, Color c, float share = 1f)
            {
                if (Time.time + forSeconds < until) return;
                until = Time.time + forSeconds;
                seconds = Mathf.Max(0.3f, forSeconds);
                strong = share;
                colour = c;
            }

            public void Tick()
            {
                float left = until - Time.time;
                line.enabled = left > 0f;
                if (left <= 0f) return;
                for (int i = 0; i < Points; i++)
                {
                    float a = i * Mathf.PI * 2f / Points;
                    line.SetPosition(i, new Vector3(at.x + radius * Mathf.Cos(a), 0.06f, at.z + radius * Mathf.Sin(a)));
                }
                line.widthMultiplier = 0.3f * strong * Mathf.Clamp01(seconds > 0.35f ? left / seconds * 1.5f : 1f);
                gate.block.SetColor(BaseColor, colour);
                line.SetPropertyBlock(gate.block);
            }
        }
    }

    /// <summary>A ball already counted (Ball Valley's club).</summary>
    public class ClubOut : MonoBehaviour { }

    /// <summary>Something the Knight holds or threw (the cue) hit this ball: it's his, as a punch is.</summary>
    public class ClubTouch : MonoBehaviour
    {
        public BallPlayer ball;

        private void OnCollisionEnter(Collision collision)
        {
            if (ball == null || collision.rigidbody == null || collision.relativeVelocity.sqrMagnitude < 0.04f) return;
            if (collision.rigidbody.GetComponentInParent<XRGrabInteractable>() != null) ball.lastHumanTouch = Time.time;
        }
    }
}
