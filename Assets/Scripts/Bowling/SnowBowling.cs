using System;
using System.Collections;
using System.Collections.Generic;
using Game.Adventure;
using Game.Gates;
using Game.PlayGround;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace Game.Bowling
{
    /// <summary>
    /// Snow Bowling (gate 3, docs/429-All-Gates-and-Runner.md section 5B, 2026-12-25): the campaign's bowling arena without its
    /// slimes, chests and boss. Three short rounds on one lane (or two, or three), snowman pins, two throws a rack, two stands
    /// at waist height: a plain snowball on the left, on the right from round two on a trick ball. All three rounds are always
    /// played; a round's clock starts with its first ball. A ball let go before the bell still counts.
    /// The arena is the campaign's own prefab, only this copy of it is changed; everything it touches is given back.
    /// </summary>
    public sealed class SnowBowling : MonoBehaviour
    {
        /// <summary>Its numbers and parts (Gate Games.asset).</summary>
        [Serializable]
        public class Rules
        {
            [Tooltip("Seconds of round 1, 2 and 3.")]
            public Vector3 seconds = new(45f, 55f, 60f);
            [Tooltip("Racks to clear in round 1, 2 and 3: on one lane, on two, on three.")]
            public Vector3Int[] goals = { new(1, 2, 2), new(2, 3, 3), new(2, 3, 4) };
            [Tooltip("The first round's clock waits for the first ball; the others' at most this long.")]
            [Min(0f)] public float waits = 6f;
            [Tooltip("Seconds between two rounds.")]
            [Min(1f)] public float between = 3.5f;
            [Tooltip("After the bell, balls already rolling have at most this long.")]
            [Min(0f)] public float lastRoll = 6f;

            [Header("A rack")]
            [Tooltip("A ball this far before the first pin is a throw (metres).")]
            [Range(1f, 10f)] public float throwLine = 4f;
            [Tooltip("The longest a throw is watched, and how long a cleared rack lies there.")]
            [Range(1.5f, 8f)] public float settleMost = 4.5f;
            [Range(0f, 3f)] public float clearSeconds = 0.7f;
            [Tooltip("A hit snowman tumbles on into the next one with this share of the hit's speed. 0: only as physics has it.")]
            [Range(0f, 1f)] public float domino = 0.5f;
            [Tooltip("How much of the player's own line is left at the front snowman (the ball is steered to him), and the most of it (metres).")]
            [Range(0f, 1f)] public float ownLine = 0.12f;
            [Range(0f, 0.4f)] public float ownLineMost = 0.22f;

            [Header("The balls")]
            [Tooltip("The two stands: this far to the side and ahead of the middle.")]
            public Vector2 stands = new(0.8f, 0.05f);
            [Tooltip("Let go with its bottom up to this high above the snow, a ball still rolls (nobody has to bend down).")]
            [Range(0.3f, 2.5f)] public float letGo = 1.5f;
            [Range(1f, 5f)] public float goldWeight = 2.5f;
            [Tooltip("The rubber ball keeps this share of its speed off a rail.")]
            [Range(0f, 1f)] public float rubberKeeps = 0.95f;
            [Tooltip("The split ball splits this far down the lane (metres).")]
            [Range(4f, 15f)] public float splitAt = 9f;
            [Tooltip("The snowburst reaches this far round itself (metres).")]
            [Range(0.3f, 2f)] public float burstReach = 1.1f;

            [Header("Its parts")]
            public SnowPin pin;
            public GameObject stand;
            [Tooltip("Where a ball rests on the stand (metres over its foot).")]
            public float standTop = 0.7f;
            public GameObject puff;
            [Tooltip("The puff of a new ball on its stand, right beside the player: small, so it hides nothing.")]
            [Range(0f, 1f)] public float newBallPuff = 0.18f;
            [Tooltip("Beside the lanes, only to break (Breakable Decor): at Christmas, otherwise. No points, never on a lane.")]
            public GameObject[] decor = System.Array.Empty<GameObject>(), decorHalloween = System.Array.Empty<GameObject>();
            [Tooltip("They stand this far down each lane, on both sides (metres).")]
            public float[] decorAt = { 5.5f, 8.5f, 11.5f };
            [Range(0.4f, 2f)] public float decorAside = 0.75f;
            [Tooltip("What each of them sits on: the lane is a bridge, there's nothing beside it (user, 2026-12-28: a cloud). Only a look, highest in its middle; empty: none.")]
            public GameObject decorCloud;
            [Tooltip("Its size (1: the kit's cloud, nearly 6 m long).")]
            [Range(0.2f, 0.6f)] public float decorCloudSize = 0.4f;
            [Tooltip("How deep a thing sits in its cloud (metres).")]
            [Range(0f, 0.3f)] public float decorSink = 0.09f;
            public AudioClip pinSound;
            [Range(0f, 1f)] public float pinVolume = 0.5f;
        }

        public enum Kind { Snow, Gold, Rubber, Split, Burst }

        /// <summary>One ball on its way (let go by the player).</summary>
        public sealed class Roll
        {
            public Rigidbody body;
            public Collider solid;
            public Kind kind;
            public SnowRack rack;
            /// <summary>It's on a lane; it was a throw; its trick is done; let go after the bell.</summary>
            public bool rolling, crossed, tricked, late;
            public float at;
            public bool Moving => body != null && !body.isKinematic && body.linearVelocity.sqrMagnitude > 0.09f;
        }

        private static readonly Color[] Tints = { Color.white, new(1f, 0.74f, 0.16f), new(1f, 0.38f, 0.55f), new(0.42f, 0.62f, 1f), new(0.5f, 1f, 0.9f) };
        private static readonly string[] Hints = { "Two throws a rack. Clear them all.", "Gold is heavy. Rubber bounces.", "Blue splits. Mint bursts." };
        private static readonly Kind[][] Tricks = { null, new[] { Kind.Gold, Kind.Rubber }, new[] { Kind.Split, Kind.Burst } };
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public Rules set;
        private BowlingStage stage;
        private BowlingBallSupply supply;
        private GameHud hud;
        private int? scoreTarget;
        private Transform parts;
        private readonly List<SnowRack> racks = new();
        private readonly List<Roll> rolls = new();
        private readonly List<(Rigidbody body, Collider solid, Kind kind, XRGrabInteractable grab)> balls = new();
        private readonly List<(Rigidbody body, float until, float side)> children = new();
        private readonly Dictionary<GameObject, Kind> kinds = new();
        private readonly Transform[] spots = new Transform[2];
        private MaterialPropertyBlock tint;
        private AudioClip startSound, wonSound, bellSound;
        private float soundVolume = 1f, bellAt = float.MaxValue, lastPin;
        private int trick, cleared, goal;
        private bool ready, open;

        public int Lanes { get; private set; } = 1;
        /// <summary>1 to 3, 0 before the first.</summary>
        public int Round { get; private set; }
        public int RoundsWon { get; private set; }
        public int RoundsPlayed { get; private set; }
        public int Strikes { get; private set; }
        public int Spares { get; private set; }
        public int Racks { get; private set; }
        /// <summary>A pin 1, a spare 5 more, a strike 10 more.</summary>
        public int Points { get; private set; }
        /// <summary>The first ball is on its way: the lanes stay as they are.</summary>
        public bool Begun { get; private set; }
        /// <summary>All three rounds are played.</summary>
        public bool Over { get; private set; }
        public float TimeLeft { get; private set; }
        public GameHud Hud => hud;
        public IReadOnlyList<SnowRack> AllRacks => racks;
        public BowlingStage Stage => stage;
        /// <summary>The way the player faces at the start (the middle of the lanes in play).</summary>
        public Vector3 Facing { get; private set; } = Vector3.forward;
        public Vector3 Middle => stage.Middle;

        /// <summary>The arena here, asleep in every other way: only its lanes, balls and look.</summary>
        public static SnowBowling Open(GameObject arena, Vector3 at, Transform parent, Rules set, int lanes, out string why)
        {
            why = null;
            // Made under something switched off, so the campaign's rounds never wake up in it.
            var off = new GameObject("Snow Bowling (asleep)");
            off.SetActive(false);
            off.transform.SetParent(parent, false);
            var made = Object.Instantiate(arena, at, Quaternion.identity, off.transform);
            var stage = made.GetComponent<BowlingStage>();
            var run = made.GetComponent<GateRun>();
            if (stage == null || stage.Supply == null || set.pin == null || set.stand == null)
            {
                why = stage == null ? "no Bowling Stage in " + arena.name : "Snow Bowling has no pin or stand (Gate Games.asset)";
                Destroy(off);
                return null;
            }
            var game = made.AddComponent<SnowBowling>();
            game.set = set;
            game.stage = stage;
            game.supply = stage.Supply;
            game.Lanes = Mathf.Clamp(lanes, 1, 3);
            stage.ArenaOnly = game.Lanes;
            if (run != null)
            {
                game.startSound = run.roundStartSound;
                game.wonSound = run.roundWonSound;
                game.bellSound = run.roundTimeUpSound;
                game.soundVolume = run.soundVolume;
                DestroyImmediate(run);
            }
            made.transform.SetParent(parent, true);
            Destroy(off);
            return game;
        }

        private IEnumerator Start()
        {
            tint = new MaterialPropertyBlock();
            parts = new GameObject("Snow Bowling Parts").transform;
            parts.SetParent(transform, false);
            supply.Made += OnMade;
            BowlingRollAssist.EasyHeight = set.letGo;
            stageAim = BowlingRollAssist.LaneAim;
            ownAim = Aim;
            BowlingRollAssist.LaneAim = ownAim;
            if (set.puff != null) EffectPool.Warm(set.puff, 3);
            yield return null;   // (the stage has put its lanes out, and only those in play are there)
            // (It hangs over the lane, some 5.5 m off: bigger than by a player's hand.)
            hud = GameHud.Open("SNOW BOWLING", "RACKS", size: 1.8f);
            LayOut();
            ready = true;
            StartCoroutine(Play());
        }

        private System.Func<Vector3, Vector3, (Vector3 point, float steer)?> stageAim, ownAim;

        // The stage steers a ball to the front snowman; a little of the player's own line is kept, so a straight throw is worth it.
        private (Vector3 point, float steer)? Aim(Vector3 from, Vector3 way)
        {
            var aim = stageAim?.Invoke(from, way);
            // (Steered all the way: only into the lane's mouth.)
            if (!aim.HasValue || aim.Value.steer >= 0f) return aim;
            // (Some are down: to the one still standing nearest to the player's line.)
            foreach (var rack in racks)
                if ((rack.lane.Aim.position - aim.Value.point).sqrMagnitude < 0.01f && rack.Left(from, way) is Vector3 left)
                    return (new Vector3(left.x, aim.Value.point.y, left.z), aim.Value.steer);
            var to = aim.Value.point - from;
            to.y = 0f;
            way.y = 0f;
            var right = Vector3.Cross(Vector3.up, to).normalized;
            float off = Vector3.Dot(way.normalized * to.magnitude, right) * set.ownLine;
            return (aim.Value.point + right * Mathf.Clamp(off, -set.ownLineMost, set.ownLineMost), aim.Value.steer);
        }

        /// <summary>One, two or three lanes, till the first ball rolls.</summary>
        public void UseLanes(int n)
        {
            if (!ready || Begun) return;
            Lanes = Mathf.Clamp(n, 1, 3);
            // (At once: the racks are put out on it now, so it can't still be on its way up.)
            stage.UseLanes(Lanes, false);
            LayOut();
        }

        // Lanes lit, a rack on each, the stands beside the middle and the board over the lanes.
        private void LayOut()
        {
            foreach (var rack in racks) rack.Gone();
            racks.Clear();
            var way = Vector3.zero;
            foreach (var lane in stage.Lanes)
            {
                lane.SetLit(true, ready);
                lane.SetCounter(null);
                racks.Add(new SnowRack(this, lane, set.pin, parts));
                way += lane.Direction;
            }
            Facing = way.sqrMagnitude > 0.01f ? way.normalized : stage.Lanes[0].Direction;
            var right = Vector3.Cross(Vector3.up, Facing);
            for (int i = 0; i < 2; i++)
            {
                if (spots[i] == null)
                {
                    spots[i] = Instantiate(set.stand, parts).transform;
                    var rests = new GameObject("Ball Spot").transform;
                    rests.SetParent(spots[i], false);
                    rests.localPosition = Vector3.up * set.standTop;
                }
                spots[i].SetPositionAndRotation(Middle + right * (i == 0 ? -set.stands.x : set.stands.x) + Facing * set.stands.y, Quaternion.LookRotation(Facing));
            }
            hud.At(Middle + Facing * 4f + Vector3.up * 1.95f);
            goal = Goal(1);
            scoreTarget = FreePlayBests.WinterLeader("sport.bowling:" + Lanes);
            Show("ROUND 1", Hints[0]);
            Decorate();
            supply.StopAndClear();
            supply.PuffScale = set.newBallPuff;
            supply.UseSpots(new[] { spots[0].GetChild(spots[0].childCount - 1), spots[1].GetChild(spots[1].childCount - 1) }, 0.25f);
            supply.Begin();
        }

        // Little trees and parcels beside the lanes, all of them whole again (each round). Never on a lane, also not on the next one.
        private readonly List<GameObject> decor = new(), clouds = new();

        private void Decorate()
        {
            foreach (var old in decor) if (old != null) Destroy(old);
            foreach (var old in clouds) if (old != null) Destroy(old);
            decor.Clear();
            clouds.Clear();
            var looks = Themes.ThemeState.Is(Themes.ThemeState.Christmas) ? set.decor : set.decorHalloween;
            if (looks.Length == 0) return;
            foreach (var lane in stage.Lanes)
                foreach (float far in set.decorAt)
                    foreach (int side in new[] { -1, 1 })
                    {
                        var head = lane.SlotPosition(0);
                        var at = head + lane.Direction * (far - lane.Along(head)) + lane.Right * (side * (lane.HalfWidth + set.decorAside) - lane.Side(head));
                        bool free = true;
                        foreach (var other in stage.Lanes) if (Mathf.Abs(other.Side(at)) < other.HalfWidth + set.decorAside - 0.05f && other.Along(at) > other.StartAlong - 1f) free = false;
                        foreach (var was in decor) if ((was.transform.position - at).sqrMagnitude < 1f) free = false;
                        if (!free) continue;
                        var look = looks[decor.Count % looks.Length];
                        if (look == null) continue;
                        decor.Add(Instantiate(look, at, Quaternion.Euler(0f, decor.Count * 67f, 0f), parts));
                        Cloud(at, lane.Direction);
                    }
        }

        // A little cloud under it, its long way along the lane; it stays when the thing on it is broken. No two beside each
        // other the same way round or the same size.
        private void Cloud(Vector3 at, Vector3 along)
        {
            if (set.decorCloud == null) return;
            int i = clouds.Count;
            var cloud = Instantiate(set.decorCloud, parts).transform;
            cloud.rotation = Quaternion.LookRotation(along) * Quaternion.Euler(0f, (i % 2 == 0 ? 90f : -90f) + (i * 5 % 3 - 1) * 9f, 0f);
            cloud.localScale = Vector3.one * (set.decorCloudSize * (1f + (i % 3 - 1) * 0.07f));
            cloud.position = at;
            if (cloud.GetComponentInChildren<Renderer>() is Renderer r) cloud.position += Vector3.up * (at.y + set.decorSink - r.bounds.max.y);
            clouds.Add(cloud.gameObject);
        }

        private int Goal(int round) => Mathf.Max(1, set.goals[Mathf.Clamp(Lanes - 1, 0, set.goals.Length - 1)][round - 1]);

        // ------------------------------------------------------------------------------------------------ the rounds

        private IEnumerator Play()
        {
            for (int round = 1; round <= 3; round++)
            {
                Round = round;
                goal = Goal(round);
                cleared = 0;
                bellAt = float.MaxValue;
                TimeLeft = set.seconds[round - 1];
                Show("ROUND " + round, Hints[round - 1]);
                if (round > 1) NewTricks();
                open = true;
                // Its clock: with the first ball (in the first round it waits as long as it takes).
                rolls.RemoveAll(r => r.body == null || r.crossed);
                int before = lets;
                for (float t = 0f; lets == before && (round == 1 || t < set.waits); t += Time.deltaTime) yield return null;
                Begun = true;
                Sound(startSound);
                hud.Say(goal == 1 ? "Clear 1 rack." : $"Clear {goal} racks.");
                while (cleared < goal && TimeLeft > 0f)
                {
                    TimeLeft -= Time.deltaTime;
                    yield return null;
                }
                bool inTime = cleared >= goal;
                if (!inTime)
                {
                    bellAt = Time.time;
                    TimeLeft = 0f;
                    Sound(bellSound);
                    if (Pending()) hud.Say("Last ball...");
                    for (float t = 0f; t < set.lastRoll && cleared < goal && Pending(); t += Time.deltaTime) yield return null;
                }
                open = false;
                RoundsPlayed = round;
                bool won = cleared >= goal;
                if (won) RoundsWon++;
                if (won) Sound(wonSound);
                hud.Title(won ? $"ROUND {round} WON" : $"ROUND {round} OVER");
                hud.Say(round < 3 ? "Get ready." : "");
                yield return new WaitForSeconds(round < 3 ? set.between : 1.2f);
                if (round < 3) foreach (var rack in racks) rack.Fresh();
                if (round < 3) Decorate();
            }
            supply.StopAndClear();
            hud.Close();
            Over = true;
        }

        // Balls that rolled onto a lane so far.
        private int lets;

        // A ball let go before the bell that may still reach the pins, or a throw being settled.
        private bool Pending()
        {
            foreach (var rack in racks) if (rack.Busy) return true;
            foreach (var roll in rolls) if (!roll.late && !roll.crossed && roll.Moving && LaneOf(roll.body.position) != null) return true;
            return false;
        }

        private void Show(string title, string line)
        {
            hud.Title(title + ScoreText());
            hud.Clock(set.seconds[Mathf.Max(0, Round - 1)], false);
            hud.Say(line);
            Tally();
        }

        private void Tally() => hud.Count(Mathf.Min(cleared, goal) + " / " + goal);

        private string ScoreText() => $"   {Points} PTS" + (scoreTarget.HasValue ? $" / TOP {scoreTarget.Value}" : "");
        private void ShowPoints() => hud.Title($"ROUND {Round}" + ScoreText());

        // ------------------------------------------------------------------------------------------------ what the racks say

        internal void PinHit(SnowPin pin, float hard)
        {
            if (set.pinSound == null || Time.time - lastPin < 0.06f) return;
            lastPin = Time.time;
            AudioSource.PlayClipAtPoint(set.pinSound, pin.Middle, set.pinVolume * Mathf.Clamp01(hard / 6f));
        }

        internal void PinDown()
        {
            if (!open) return;
            Points++;
            ShowPoints();
        }

        internal void RackCleared(SnowRack rack, bool strike)
        {
            Puff(rack.lane.SlotPosition(1) + Vector3.up * 0.3f, 0.9f);
            if (!open) return;
            cleared++;
            Racks++;
            Points += strike ? 10 : 5;
            ShowPoints();
            if (strike) Strikes++;
            else Spares++;
            stage.StrikeSound(true, strike ? 1f : 0.7f);
            hud.Say(strike ? "Strike!" : "Spare!");
            Tally();
        }

        internal void Missed(SnowRack rack, int down)
        {
            if (!open) return;
            stage.StrikeSound(false, 0.8f);
            hud.Say(rack.Throws < 2 ? "One more throw." : "A new rack.");
        }

        internal void Puff(Vector3 at, float size)
        {
            if (set.puff != null) EffectPool.Play(set.puff, at, size);
        }

        // ------------------------------------------------------------------------------------------------ the balls

        // From the sky onto its stand: the right one's are the round's tricks, one after the other.
        private void OnMade(GameObject ball)
        {
            var kind = Kind.Snow;
            var tricks = Tricks[Mathf.Clamp(Round - 1, 0, 2)];
            var at = ball.transform.position;
            if (tricks != null && (at - spots[1].position).sqrMagnitude < (at - spots[0].position).sqrMagnitude) kind = tricks[trick++ % tricks.Length];
            kinds[ball] = kind;
            var body = ball.GetComponent<Rigidbody>();
            if (kind != Kind.Snow) Tint(ball, Tints[(int)kind]);
            if (kind == Kind.Gold) body.mass *= set.goldWeight;
            var grab = ball.GetComponent<XRGrabInteractable>();
            var solid = ball.GetComponent<Collider>();
            balls.Add((body, solid, kind, grab));
            grab.selectEntered.AddListener(_ => rolls.RemoveAll(r => r.body == body));
            grab.selectExited.AddListener(_ => rolls.Add(new Roll { body = body, solid = solid, kind = kind, at = Time.time, late = Time.time > bellAt }));
        }

        private void Tint(GameObject what, Color colour)
        {
            foreach (var r in what.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(tint);
                tint.SetColor(BaseColor, colour);
                r.SetPropertyBlock(tint);
            }
        }

        // A plain ball lying on the right stand makes room for the new round's first trick.
        private void NewTricks()
        {
            foreach (var ball in new List<GameObject>(kinds.Keys))
            {
                if (ball == null)
                {
                    kinds.Remove(ball);
                    continue;
                }
                var flat = ball.transform.position - spots[1].position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.09f || ball.GetComponent<XRGrabInteractable>().isSelected) continue;
                Puff(ball.transform.position, 0.3f);
                Destroy(ball);
                kinds.Remove(ball);
            }
        }

        // A ball sent down a lane without a hand's throw (a punch, another ball): a throw like any other.
        private void Pushed()
        {
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var ball = balls[i];
                if (ball.body == null)
                {
                    balls.RemoveAt(i);
                    continue;
                }
                if (ball.grab.isSelected || ball.body.isKinematic || ball.body.linearVelocity.sqrMagnitude < 2.25f) continue;
                var rack = LaneOf(ball.body.position);
                if (rack == null || rack.lane.Along(ball.body.position) > rack.Line - 0.5f) continue;
                bool known = false;
                foreach (var roll in rolls) known |= roll.body == ball.body;
                if (!known) rolls.Add(new Roll { body = ball.body, solid = ball.solid, kind = ball.kind, at = Time.time, late = Time.time > bellAt });
            }
        }

        private SnowRack LaneOf(Vector3 at)
        {
            foreach (var rack in racks)
            {
                float along = rack.lane.Along(at);
                if (along > rack.lane.StartAlong && along < rack.lane.EndAlong && Mathf.Abs(rack.lane.Side(at)) < rack.lane.HalfWidth + 0.2f) return rack;
            }
            return null;
        }

        private void FixedUpdate()
        {
            if (!ready) return;
            Pushed();
            for (int i = rolls.Count - 1; i >= 0; i--)
            {
                var roll = rolls[i];
                if (roll.body == null || Time.time - roll.at > 20f)
                {
                    rolls.RemoveAt(i);
                    continue;
                }
                roll.rack ??= LaneOf(roll.body.position);
                if (roll.rack == null) continue;
                if (!roll.rolling)
                {
                    roll.rolling = true;
                    lets++;
                }
                Follow(roll);
            }
            for (int i = children.Count - 1; i >= 0; i--) Child(i);
            foreach (var rack in racks) rack.Tick(Time.fixedDeltaTime);
        }

        private void Follow(Roll roll)
        {
            var lane = roll.rack.lane;
            float along = lane.Along(roll.body.position);
            if (roll.kind == Kind.Split && !roll.tricked && !roll.crossed && along >= set.splitAt)
            {
                roll.tricked = true;
                Split(roll, lane);
            }
            if (roll.kind == Kind.Rubber) Bounce(roll, lane);
            if (!roll.crossed && along >= roll.rack.Line)
            {
                roll.crossed = true;
                // Let go after the bell, or a third ball at once: it rolls through them.
                if (!open || roll.late || !roll.rack.Cross(roll))
                {
                    Through(roll.solid, roll.rack);
                    roll.tricked = true;
                }
            }
            if (roll.kind == Kind.Burst && roll.crossed && !roll.tricked && roll.rack.Busy && roll.rack.Near(roll.body.position, 0.62f))
            {
                roll.tricked = true;
                Puff(roll.body.position, 1.2f);
                roll.rack.Burst(roll.body.position);
            }
        }

        private static void Through(Collider ball, SnowRack rack)
        {
            foreach (var pin in rack.Pins)
                foreach (var part in pin.Solid) Physics.IgnoreCollision(ball, part);
        }

        // Off a rail as fast as it came (the floor stays a floor: it never hops over the pins).
        private void Bounce(Roll roll, BowlingLane lane)
        {
            float side = lane.Side(roll.body.position), edge = lane.HalfWidth - 0.32f;
            var v = roll.body.linearVelocity;
            float across = Vector3.Dot(v, lane.Right);
            if (Mathf.Abs(side) < edge || across * side <= 0f || Mathf.Abs(across) < 0.2f) return;
            roll.body.linearVelocity = v - lane.Right * (across * (1f + set.rubberKeeps));
            Puff(roll.body.position, 0.25f);
        }

        // Three small ones, side by side down the same lane: all one throw.
        private void Split(Roll roll, BowlingLane lane)
        {
            var look = roll.body.GetComponentInChildren<MeshFilter>();
            var v = roll.body.linearVelocity;
            Puff(roll.body.position, 0.6f);
            foreach (int way in new[] { -1, 1 })
            {
                var child = Small(look);
                child.gameObject.SetActive(true);
                child.position = child.transform.position = roll.body.position + lane.Right * (way * 0.25f);
                child.linearVelocity = v + lane.Right * (way * 1.3f);
                child.angularVelocity = roll.body.angularVelocity;
                children.Add((child, Time.time + 8f, lane.Side(roll.body.position) + way * 0.62f));
                // (They count with the ball they came from: its rack is theirs.)
                foreach (var rack in racks) if (rack != roll.rack) Through(child.GetComponent<Collider>(), rack);
                laneOf[child] = lane;
            }
        }

        /// <summary>What the blue ball's small ones are called (the arena's edges leave them alone: they are used again).</summary>
        public const string SmallBall = "Small Ball";

        private readonly List<Rigidbody> pool = new();
        private readonly Dictionary<Rigidbody, BowlingLane> laneOf = new();

        private Rigidbody Small(MeshFilter look)
        {
            pool.RemoveAll(b => b == null);
            foreach (var b in pool) if (!b.gameObject.activeSelf) return b;
            var go = new GameObject(SmallBall);
            go.SetActive(false);
            go.transform.SetParent(parts, false);
            float size = look.sharedMesh.bounds.extents.y;
            go.AddComponent<MeshFilter>().sharedMesh = look.sharedMesh;
            var shown = go.AddComponent<MeshRenderer>();
            shown.sharedMaterials = look.GetComponent<MeshRenderer>().sharedMaterials;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Tint(go, Tints[(int)Kind.Split]);
            var ball = go.AddComponent<SphereCollider>();
            ball.radius = size;
            ball.center = look.sharedMesh.bounds.center;
            go.transform.localScale = Vector3.one * (0.13f / size);
            var body = go.AddComponent<Rigidbody>();
            body.mass = 4f;
            body.maxAngularVelocity = 100f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.includeLayers = BowlingLayout.FloorMask;
            pool.Add(body);
            return body;
        }

        // Out to its own line, then straight on; away once it's past the lane or has stopped.
        private void Child(int i)
        {
            var (body, until, line) = children[i];
            if (body == null)
            {
                children.RemoveAt(i);
                return;
            }
            var lane = laneOf[body];
            var v = body.linearVelocity;
            float to = line - lane.Side(body.position), across = Vector3.Dot(v, lane.Right);
            if (Mathf.Abs(to) < 0.08f || to * across < 0f) body.linearVelocity = v - lane.Right * across;
            if (Time.time < until && lane.Along(body.position) < lane.EndAlong + 1f && body.position.y > Middle.y - 2f && v.sqrMagnitude > 0.05f) return;
            body.gameObject.SetActive(false);
            foreach (var rack in racks)
                foreach (var pin in rack.Pins)
                    foreach (var part in pin.Solid) Physics.IgnoreCollision(body.GetComponent<Collider>(), part, false);
            children.RemoveAt(i);
        }

        private void Update()
        {
            if (ready && hud != null && Begun && open) hud.Clock(TimeLeft);
        }

        private void Sound(AudioClip clip)
        {
            if (clip != null && Camera.main != null) AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, soundVolume);
        }

        private void OnDestroy()
        {
            BowlingRollAssist.EasyHeight = 0f;
            if (ownAim != null && BowlingRollAssist.LaneAim == ownAim) BowlingRollAssist.LaneAim = null;
            Runner.WorldEdgeHold.Release(this);   // (gone with its scene: its game can't let go of the edge any more)
            if (supply != null) supply.Made -= OnMade;
            if (hud != null) hud.Close();
        }

        // ------------------------------------------------------------------------------------------------ tests

        /// <summary>A throw at a lane's rack that knocks so many over (tests).</summary>
        public void TestThrow(int lane, int down)
        {
            lets++;
            racks[lane].TestThrow(down);
        }

        public void TestClock(float left) => TimeLeft = left;
    }
}
