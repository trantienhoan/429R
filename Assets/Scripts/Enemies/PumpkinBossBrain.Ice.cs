using System.Collections.Generic;
using System.Globalization;
using Game.Combat;
using Game.Locomotion;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using FsmFloat = HutongGames.PlayMaker.FsmFloat;

namespace Game.Enemies
{
    // The giant snowman's ice (plan/game/429-Snowman-Ice-Attacks.md, 2026-12-30). Only the rooftop's last giant at Christmas, in
    // his last form, and only where he'd have picked one of his ordinary moves: what his level owes, his cyclone, his roar, a
    // slam that's due and his close punches come first. Each attack is one cast: the player's spot is looked at once, its marks
    // are on the floor for a second at least, then its front runs over exactly what was marked and touches the player once at
    // most. Hurt by the line, the player is slow for a moment and he comes after them on his usual way; got away from, he stays
    // where he is for a moment. Switches and numbers: Ice Attack Settings; looks: Ice Show; the sums: Ice Hit.
    public partial class PumpkinBossBrain
    {
        public enum IceKind { None, Fissure, Avalanche, Ring, Breath, Icicles, Prison }

        private const int IceKinds = 7;

        // One attack, from its warning to its last bit of ice.
        private struct IceCast
        {
            public int id, tier, lanes, given;
            public IceKind kind;
            public string why, result;
            public bool live, struck, spent, hurt, clipOn, worn;
            // Seconds into the move: his clip starts, it hits the floor.
            public float clipAt, clipFrom, impact, warn;
            public string clip;
            public float startedAt, struckAt, hurtAt, endedAt, front, reach;
            public Vector3 from, face, spot;
        }

        private struct IceLane
        {
            public Vector3 from, dir;
            public float length, delay, front;
            public int grown;
        }

        // Where his blows come down (times his size): the throw's one fist, and how deep he sits in the snow for it (a share of
        // his upper body's depth), so it lands on the floor. When: seconds into the clips.
        private static readonly Vector2 FissureFist = new(0.12f, 1.5f);
        private const float FissureDepth = 0.6f, ThrowLands = 0.72f, ClapLands = 1.17f;
        // A player who gets further than this in a frame teleported: a start, and so many metres a second.
        private const float JumpStart = 0.15f, JumpSpeed = 6f;
        private const float BodyHalf = 0.25f;

        private IceAttackSettings iceSet;
        private bool iceOn;
        private IceShow ice;
        private IceCast cast;
        private readonly IceLane[] lanes = new IceLane[3];
        private readonly float[] iceReady = new float[IceKinds];
        private readonly float[] ringFloor = new float[IceShow.Ways];
        private readonly List<Vector3> columns = new();
        private readonly Vector3[] dropAt = new Vector3[3];
        private System.Random iceRandom;
        private float trueSince = -1f, iceRestUntil, iceAskedAt = -1f, iceChaseUntil, ringGap, ringDegrees, ringFrom, wayOut;
        private int iceIds, movesSinceIce = 1;
        private IceKind lastIce;
        private bool iceShown, iceSeen;
        private Vector3 icePlayerWas, icePlayerNow;
        private bool icePlayerJumped;
        private ContinuousMoveProvider[] walks;
        private float chaseFrom, chaseNearest;

        /// <summary>For tests: what his ice did so far.</summary>
        public int IceCasts => iceIds;
        public int IceHits { get; private set; }
        public int IceStopped { get; private set; }
        public int IceDodged { get; private set; }
        public int IceCancelled { get; private set; }
        public int IceAmmo { get; private set; }
        public bool IceOn => iceOn;
        public string IceNow => cast.live ? cast.kind.ToString() : "";
        internal IceShow IceLooks => ice;
        /// <summary>He has just thought of something (his cackling face).</summary>
        internal bool IsCackling => act == Act.Ice && !cast.struck && Time.time - actStarted < 0.55f;

#if UNITY_EDITOR
        /// <summary>Editor only: his next choice is this one, whatever the rolls and the times say (its marks and its fairness
        /// stay), with this many lines (0: as the level has it); ice for the next giant wherever he comes from; and a note of
        /// every cast.</summary>
        public static IceKind ForceIce;
        public static int ForceLanes;
        public static bool ForceNextIce, ForceLaugh;
        public static readonly List<string> IceNotes = new();
        public static void ForgetIceForces()
        {
            ForceIce = IceKind.None;
            ForceLanes = 0;
            ForceNextIce = ForceLaugh = false;
            IceNotes.Clear();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetIceForces() => ForgetIceForces();
#endif

        // As he appears: is this the fight that has it?
        private void SetUpIce(bool finalGiant)
        {
            iceSet = IceAttackSettings.I;
            bool here = finalGiant;
#if UNITY_EDITOR
            here |= ForceNextIce;
            ForceNextIce = false;
#endif
            iceOn = here && IceAttackSettings.Live && !Game.Bonus.Practice.On && slideOnPumpkin;
            if (!iceOn) return;
            iceRandom = new System.Random(iceSet.seed != 0 ? iceSet.seed : Random.Range(1, int.MaxValue));
            ice = IceShow.Make(iceSet, speaker);
            foreach (var ball in ice.balls)
            {
                var own = ball;
                ball.target.Taken = _ => BallStruck(own);
            }
        }

        private void ForgetIce()
        {
            if (!iceOn) return;
            CancelIce("he's gone");
            PlayerSlow.EndFrost();
            if (ice != null) Destroy(ice.gameObject);
            ice = null;
            iceOn = false;
        }

        // ---------- choosing ----------

        // One of his ordinary moves is about to be picked (Close: a punch): ice instead? Asked once per choice.
        private bool IceInstead(float distance, float reach, bool close)
        {
            if (!iceOn || laughOn) return false;
#if UNITY_EDITOR
            if (ForceIce != IceKind.None)
            {
                if (!IceSafe() || !StartIce(ForceIce, distance, "forced")) return false;
                ForceIce = IceKind.None;
                return true;
            }
#endif
            if (Mathf.Approximately(iceAskedAt, nextAct) || !IceTime() || !IceSafe()) return false;
            // (What his level owes comes with a punch.)
            if (close && (rageOwed || comboOwed || newNext || SecondOwed)) return false;
            bool first = !iceShown && !close && IceFits(IceKind.Fissure, distance, reach, close);
            var pick = first ? IceKind.Fissure : PickIce(distance, reach, close);
            if (pick == IceKind.None) return false;
            iceAskedAt = nextAct;
            if (!first && iceRandom.NextDouble() >= iceSet.chance) return false;
            return StartIce(pick, distance, first ? "first far chance" : close ? "roll, near" : "roll, far");
        }

        // Ice could have come for Due After seconds, and something else always came first.
        private bool IceDue(float distance, float reach)
        {
            if (!iceOn || laughOn || iceSet.dueAfter <= 0f || !IceTime() || Time.time < Mathf.Max(trueSince + iceSet.grace, iceRestUntil) + iceSet.dueAfter || !IceSafe()) return false;
            bool close = distance <= reach;
            if (close && (rageOwed || comboOwed || newNext || SecondOwed)) return false;
            var pick = !iceShown && !close && IceFits(IceKind.Fissure, distance, reach, close) ? IceKind.Fissure : PickIce(distance, reach, close);
            return pick != IceKind.None && StartIce(pick, distance, close ? "due, near" : "due, far");
        }

        // Long enough in his last form, long enough since the last one, and another move in between.
        private bool IceTime() => trueSince >= 0f && Time.time >= trueSince + iceSet.grace && Time.time >= iceRestUntil && movesSinceIce > 0;

        // Nothing else on the floor or in the air to look out for, the player on their feet, and he can get about.
        private bool IceSafe() =>
            phase == Phase.True && act == Act.None && hopStep == HopStep.None && !cast.live && !waveOn && rain.Count == 0 && volley.Count == 0 &&
            !secondDue && !waitingForPumpkins && !PlayerIsDown && !PlayerFlying() &&
            agent != null && agent.enabled && agent.isOnNavMesh;

        // Being saved, the coins in the air, or the run is over: nothing of his goes on.
        private static bool PlayerIsDown => PlayerRevive.Unhurt || Game.Saving.Checkpoints.IsDying || Game.Saving.Checkpoints.IsGameOver;

        private bool IceFits(IceKind kind, float distance, float reach, bool close)
        {
            if (Time.time < iceReady[(int)kind]) return false;
            float health = HealthShare;
            switch (kind)
            {
                case IceKind.Fissure: return iceSet.frostFissure && !close && distance > reach + iceSet.fissureBuffer;
                case IceKind.Avalanche: return iceSet.avalanche && !close && distance > reach;
                case IceKind.Ring: return iceSet.frozenRing && health < iceSet.ringBelow && distance > RingStart + 1.2f && distance < iceSet.ringReach - 1f;
                case IceKind.Breath: return iceSet.snowBreath && health < iceSet.ringBelow && distance > RingStart && distance < iceSet.breathReach + 0.5f;
                case IceKind.Icicles: return iceSet.icicles && health < iceSet.ringBelow;
                case IceKind.Prison: return iceSet.icePrison && health < iceSet.prisonBelow && Challenge >= 2 && distance > RingStart + iceSet.prisonRadius + 0.5f;
                default: return false;
            }
        }

        // The avalanche counts double while there's little to throw; the same twice in a row only if nothing else would do.
        private IceKind PickIce(float distance, float reach, bool close)
        {
            for (int again = 0; again < 2; again++)
            {
                float all = 0f;
                for (int pass = 0; pass < 2; pass++)
                {
                    float at = pass == 0 ? 0f : (float)iceRandom.NextDouble() * all;
                    for (int k = 1; k < IceKinds; k++)
                    {
                        var kind = (IceKind)k;
                        if ((again == 0 && kind == lastIce) || !IceFits(kind, distance, reach, close)) continue;
                        float weight = kind == IceKind.Avalanche && friendlyOn && UsableBalls(PlayerFloor()) < 2 ? 2f : 1f;
                        if (pass == 0) { all += weight; continue; }
                        at -= weight;
                        if (at <= 0f) return kind;
                    }
                    if (all <= 0f) break;
                }
            }
            return IceKind.None;
        }

        // ---------- starting ----------

        private float RingStart => pumpkinRadius * Size + 0.3f;

        // The way there is off the floor's edge: nothing starts, and he does what he'd have done.
        private bool StartIce(IceKind kind, float distance, string why)
        {
            cast = new IceCast { kind = kind, why = why, tier = Challenge, spot = PlayerFloor(), startedAt = Time.time, result = "" };
            cast.face = cast.spot - transform.position;
            cast.face.y = 0f;
            if (cast.face.sqrMagnitude < 0.25f) return false;
            cast.face.Normalize();
            bool fine = kind switch
            {
                IceKind.Fissure => PlanFissure(),
                IceKind.Avalanche => PlanAvalanche(),
                IceKind.Ring => PlanRing(distance),
                IceKind.Breath => PlanBreath(),
                IceKind.Icicles => PlanIcicles(),
                IceKind.Prison => PlanPrison(),
                _ => false,
            };
            if (!fine)
            {
                cast.kind = IceKind.None;
                return false;
            }
            cast.id = ++iceIds;
            cast.live = true;
            iceShown = true;
            lastIce = kind;
            movesSinceIce = 0;
            iceReady[(int)kind] = Time.time + EveryOf(kind);
            // Under way with his clip, or a moment of cackling first when the marks need longer than it.
            float lands = cast.clip == ThrowState || cast.clip == leftThrowState ? ThrowLands : cast.clip == Clap ? ClapLands : cast.clip == Slam ? SlamLandsAt : cast.impact;
            cast.clipAt = Mathf.Max(0f, cast.impact - lands);
            cast.clipFrom = Mathf.Max(0f, lands - cast.impact);
            float fade = kind is IceKind.Fissure or IceKind.Avalanche or IceKind.Icicles ? SinkFor(FissureDepth) : SinkDown(PumpkinBossFx.Blast.Small);
            Begin(Act.Ice, StandingIdle(true), cast.impact + 5f, fade);
            LaughNow();
            ice.Sound(iceSet.crackSound, cast.from, 1f, 0.8f);
            return true;
        }

        private float EveryOf(IceKind kind) => kind switch
        {
            IceKind.Fissure => iceSet.fissureEvery,
            IceKind.Avalanche => iceSet.avalancheEvery,
            IceKind.Ring => iceSet.ringEvery,
            IceKind.Breath => iceSet.breathEvery,
            IceKind.Icicles => iceSet.icicleEvery,
            _ => iceSet.prisonEvery,
        };

        // Down in the snow, but only so far that his one fist lands on it.
        private float SinkFor(float share)
        {
            if (buttBroken || targetBuried > 0f) return 0.15f;
            targetBuried = UpperDepth * share;
            quickBury = true;
            return 0.2f;
        }

        // How far the player can walk in this many seconds, once they have seen it, with the slows they have now ending as they
        // will (they may teleport, lean and step aside as well: that's extra).
        private float WalkIn(float seconds)
        {
            seconds = Mathf.Max(0f, seconds - iceSet.reaction);
            walks ??= player.GetComponentsInChildren<ContinuousMoveProvider>(true);
            float full = PlayerSlow.FullSpeed(walks);
            return (full > 0f ? full : 1f) * PlayerSlow.ShareOver(seconds) * seconds;
        }

        // How far the floor goes from here this way (0: there's none).
        private static float FloorAhead(Vector3 from, Vector3 dir, float most)
        {
            if (!NavMesh.SamplePosition(from, out var start, 1.2f, NavMesh.AllAreas)) return 0f;
            return NavMesh.Raycast(start.position, start.position + dir * most, out var edge, NavMesh.AllAreas) ? Mathf.Min(most, edge.distance + 0.5f) : most;
        }

        private static bool Walkable(Vector3 from, Vector3 to) =>
            NavMesh.SamplePosition(from, out var a, 0.8f, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out var b, 0.3f, NavMesh.AllAreas) &&
            !NavMesh.Raycast(a.position, b.position, out _, NavMesh.AllAreas);

        private static Vector2 On(Vector3 p) => new(p.x, p.z);

        // ---------- the line ----------

        private bool PlanFissure()
        {
            var right = Vector3.Cross(Vector3.up, cast.face);
            var from = transform.position + cast.face * (FissureFist.y * Size) + right * (FissureFist.x * Size);
            from.y = cast.spot.y = transform.position.y;
            var dir = cast.spot - from;
            dir.y = 0f;
            float along = dir.magnitude;
            if (along < 0.8f || Vector3.Dot(dir, cast.face) <= 0f) return false;
            dir /= along;
            cast.from = from;
            int want = iceSet.tierPatterns ? Mathf.Clamp(cast.tier, 0, 3) switch { 2 => 2, 3 => 3, _ => 1 } : 1;
#if UNITY_EDITOR
            if (ForceLanes > 0) want = Mathf.Clamp(ForceLanes, 1, 3);
#endif
            if (laughOn) want = laughLanes;
            float speed = LaneSpeed(want);
            for (; want >= 1; want = want > 1 ? 1 : 0)
            {
                speed = LaneSpeed(want);
                LayLanes(want, from, dir, along);
                if (cast.lanes < want) continue;
                // One at least gets to them, and they can get out of all of them in time, at the pace they have now.
                float warn = Mathf.Max(iceSet.fissureWarn, want == 3 ? 1.35f : want == 2 ? 1.2f : 1f);
                for (float more = 0f; more <= 0.81f; more += 0.2f)
                {
                    if (!CanLeaveLanes(warn + more + along / speed)) continue;
                    cast.warn = warn + more;
                    cast.impact = 0.15f + cast.warn;
                    cast.clip = ThrowState;
                    cast.reach = speed;
                    for (int i = 0; i < cast.lanes; i++) ice.Lane(i, lanes[i].from, lanes[i].dir, lanes[i].length, iceSet.laneHalf, cast.impact);
                    return true;
                }
            }
            return false;
        }

        private float LaneSpeed(int count) => iceSet.laneSpeed + (iceSet.tierPatterns && cast.tier == 1 && count == 1 ? 2f : 0f);

        // One at the player; two to either side of them, with room between; or all three, one after another.
        private void LayLanes(int count, Vector3 from, Vector3 dir, float along)
        {
            float aside = Mathf.Atan2(iceSet.laneHalf + (count == 2 ? 0.75f : iceSet.laneHalf + 1.1f), along) * Mathf.Rad2Deg;
            cast.lanes = 0;
            for (int i = 0; i < count; i++)
            {
                float turn = count == 1 ? 0f : count == 2 ? (i == 0 ? -aside : aside) : i == 0 ? 0f : i == 1 ? -aside : aside;
                var way = Quaternion.Euler(0f, turn, 0f) * dir;
                float length = FloorAhead(from, way, iceSet.laneLength);
                if (length < 2f || (turn == 0f && length < along)) continue;
                lanes[cast.lanes] = new IceLane { from = from, dir = way, length = length, delay = count == 3 ? i * 0.25f : 0f, front = 0f, grown = 0 };
                cast.lanes++;
            }
        }

        private bool InLanes(Vector3 p, float room)
        {
            for (int i = 0; i < cast.lanes; i++)
            {
                var d = p - lanes[i].from;
                float along = Vector3.Dot(d, lanes[i].dir), side = Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, lanes[i].dir)));
                if (along > -room && along < lanes[i].length + room && side < iceSet.laneHalf + room) return true;
            }
            return false;
        }

        // Somewhere out of the marks they can walk to in this many seconds, after a moment to see it.
        private bool CanLeaveLanes(float seconds)
        {
            var at = cast.spot;
            if (!InLanes(at, 0.1f)) return true;
            float far = WalkIn(seconds);
            for (int ring = 1; ring <= 4; ring++)
                for (int i = 0; i < 16; i++)
                {
                    var to = at + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * (Mathf.Min(far, 2.4f) * ring / 4f);
                    if (!InLanes(to, 0.1f) && Walkable(at, to)) return true;
                }
            return false;
        }

        // The front runs on: ice shoots up behind its tip, and it touches the player at most once.
        private void RunLanes()
        {
            bool on = false;
            float close = cast.lanes == 1 ? 0.8f : cast.lanes == 2 ? 1f : 1.2f;
            for (int i = 0; i < cast.lanes; i++)
            {
                ref var lane = ref lanes[i];
                float was = lane.front, now = (Time.time - cast.struckAt - lane.delay) * cast.reach;
                if (now <= 0f) { on = true; continue; }
                lane.front = now;
                if (!cast.spent && !PlayerFlying() &&
                    IceHit.Lane(On(lane.from), On(lane.dir), lane.length, iceSet.laneHalf, iceSet.laneThick, was, now, On(icePlayerWas), On(icePlayerNow), icePlayerJumped))
                    Touch(iceSet.fissureHurt, lane.dir, iceSet.fissureFrost, iceSet.fissureFrostSeconds);
                var eyes = icePlayerNow;
                while ((lane.grown + 0.5f) * close < Mathf.Min(now, lane.length))
                {
                    float at = (lane.grown + 0.5f) * close;
                    int n = lane.grown++ + i * 7;
                    var side = Vector3.Cross(Vector3.up, lane.dir) * ((IceJitter(n) - 0.5f) * 0.3f);
                    var spot = lane.from + lane.dir * at + side;
                    float high = Mathf.Lerp(0.85f, 1.55f, IceJitter(n + 40));
                    if (Flat(spot - eyes) < 1.2f) high = 0.5f;
                    float turn = Quaternion.LookRotation(lane.dir).eulerAngles.y + (IceJitter(n + 80) - 0.5f) * 50f;
                    ice.Grow(spot, turn, high, iceSet.laneHalf * 1.75f);
                }
                if (now < lane.length + iceSet.laneThick) on = true;
                else ice.MarkOff(i);
            }
            if (!on) EndIce();
        }

        private static float IceJitter(int n) => Mathf.Repeat(Mathf.Sin(n * 78.233f + 1.7f) * 43758.547f, 1f);

        // ---------- the avalanche ----------

        private bool PlanAvalanche()
        {
            float start = RingStart + iceSet.ballRadius + 0.1f, far = Flat(cast.spot - transform.position);
            if (far < start + 1.5f) return false;
            // Two balls and the room between them, as the player's distance needs it.
            float apart = Mathf.Max(18f, 2f * Mathf.Asin(Mathf.Clamp01((iceSet.corridor * 0.5f + iceSet.ballRadius + BodyHalf) / far)) * Mathf.Rad2Deg);
            int n = 0, want = Mathf.Min(iceSet.balls, IceShow.MostBalls);
            for (int i = 0; i < want; i++)
            {
                // The middle, then left and right of it.
                float turn = apart * ((i + 1) / 2) * (i % 2 == 0 ? 1f : -1f);
                if (Mathf.Abs(turn) > 60f) break;
                var way = Quaternion.Euler(0f, turn, 0f) * cast.face;
                var from = transform.position + way * start;
                float length = FloorAhead(from, way, 12f);
                if (length < 2.2f) continue;
                var ball = ice.balls[n];
                ball.from = from;
                ball.way = way;
                ball.length = length;
                ball.speed = Mathf.Lerp(iceSet.ballSpeed.x, iceSet.ballSpeed.y, IceJitter(iceIds * 5 + i));
                ball.leaves = n * iceSet.ballGap;
                ball.rolled = 0f;
                ball.gone = false;
                ball.mark = n;
                ice.AsBall(ball);
                n++;
            }
            if (n == 0) return false;
            cast.lanes = n;
            cast.from = transform.position + cast.face * start;
            cast.warn = iceSet.avalancheWarn;
            cast.impact = 0.15f + cast.warn;
            // (The other arm than the line's, with the snow he gathers in its hand.)
            cast.clip = HasState(leftThrowState) ? leftThrowState : ThrowState;
            for (int i = 0; i < n; i++)
            {
                var ball = ice.balls[i];
                ice.Track(i, ball.from, ball.way, ball.length, iceSet.ballRadius + BodyHalf, cast.impact);
            }
            return true;
        }

        private readonly Collider[] ballNear = new Collider[24];
        private CharacterController playerBody;

        private void RollBalls()
        {
            int on = 0;
            var middle = Vector3.zero;
            float t = Time.time - cast.struckAt;
            for (int i = 0; i < cast.lanes; i++)
            {
                var ball = ice.balls[i];
                if (ball.gone) continue;
                if (t < ball.leaves) { on++; continue; }
                float r = iceSet.ballRadius;
                if (!ball.on)
                {
                    ball.on = true;
                    ball.spot = ball.from;
                    ball.at.SetPositionAndRotation(ball.from + Vector3.up * r, Quaternion.LookRotation(ball.way));
                    ball.go.SetActive(true);
                    // It never stands in the player's way: it bursts on them.
                    if (playerBody == null) playerBody = player.GetComponentInChildren<CharacterController>();
                    if (playerBody != null) Physics.IgnoreCollision(ball.round, playerBody, true);
                    foreach (var part in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(ball.round, part, true);
                    EffectPool.Play(iceSet.puff, ball.at.position, 1f, 1.2f);
                }
                float step = Mathf.Min(ball.speed * Time.deltaTime, ball.length - ball.rolled);
                var was = ball.spot;
                ball.rolled += step;
                ball.spot = ball.from + ball.way * ball.rolled;
                LeaveBe(ball, r);
                ball.at.SetPositionAndRotation(ball.spot + Vector3.up * r,
                    Quaternion.AngleAxis(step / r * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, ball.way)) * ball.at.rotation);
                if (Time.time >= ball.nextWake)
                {
                    ball.nextWake = Time.time + 0.28f;
                    EffectPool.Play(iceSet.puff, ball.spot + Vector3.up * 0.1f, 0.55f, 1f);
                }
                if (!PlayerFlying() && IceHit.Nearest(On(was), On(ball.spot), On(icePlayerWas), On(icePlayerNow), icePlayerJumped) <= r + BodyHalf)
                {
                    if (!cast.spent) Touch(iceSet.ballHurt, ball.way, 1f, 0f);
                    BurstBall(ball);
                    continue;
                }
                if (ball.rolled >= ball.length - 0.001f) { BurstBall(ball); continue; }
                on++;
                middle += ball.spot;
            }
            ice.Rolling(on > 0 && t > 0f, on > 0 ? middle / on : transform.position);
            if (on == 0) EndIce();
        }

        // Things lying about are none of its business: it rolls past them as if they weren't there. Only what the player holds,
        // threw or shot can touch it.
        private void LeaveBe(IceShow.Ball ball, float radius)
        {
            int n = Physics.OverlapSphereNonAlloc(ball.at.position, radius + 0.9f, ballNear, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var other = ballNear[i];
                var body = other.attachedRigidbody;
                if (other == ball.round || body == null || other == playerBody || body.transform.IsChildOf(transform) || Fist.IsFistBall(body) || Fist.IsFlyingFist(body)) continue;
                // (Told each time: a snowball it rolled past once may come flying the next.)
                bool theirs = body.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(out var grab) ? HeldThings.InUse(grab) : other.GetComponentInParent<WeaponPower>() != null;
                Physics.IgnoreCollision(ball.round, other, !theirs);
            }
        }

        private void BurstBall(IceShow.Ball ball)
        {
            ball.gone = true;
            var at = ball.at.position;
            ice.BallOff(ball);
            ice.MarkOff(ball.mark);
            EffectPool.Play(iceSet.chips, at, 1.2f, 1f);
            EffectPool.Play(iceSet.puff, at, 1.3f, 1.2f);
            ice.Sound(iceSet.chipSound, at);
        }

        // The player broke it: snow to throw, the first two times.
        private void BallStruck(IceShow.Ball ball)
        {
            if (!cast.live || !ball.on || ball.gone) return;
            if (cast.kind == IceKind.Prison) { BreakColumn(ball); return; }
            if (cast.kind != IceKind.Avalanche) return;
            var spot = ball.spot;
            BurstBall(ball);
            cast.worn = true;
            if (cast.given >= iceSet.givingBalls || !friendlyOn) return;
            cast.given++;
            var feet = PlayerFloor();
            for (int i = 0; i < iceSet.ammoEach; i++)
            {
                if (friendlies.Count >= friendlyMostLive && !RecycleFriendly(feet)) break;
                var out1 = Quaternion.Euler(0f, 90f + i * 180f, 0f) * ball.way * 0.35f;
                if (!NavMesh.SamplePosition(spot + out1, out var floor, 0.8f, NavMesh.AllAreas)) continue;
                MakeFriendly(floor.position + Vector3.up * 0.5f, out1 * 1.6f + Vector3.up * 1.8f);
                IceAmmo++;
            }
        }

        // ---------- the ring ----------

        private bool PlanRing(float distance)
        {
            var middle = transform.position;
            if (!NavMesh.SamplePosition(middle, out var own, 2f, NavMesh.AllAreas)) return false;
            float every = 360f / IceShow.Ways, reach = iceSet.ringReach;
            float most = 0f;
            for (int w = 0; w < IceShow.Ways; w++)
            {
                var way = Quaternion.Euler(0f, (w + 0.5f) * every, 0f) * Vector3.forward;
                ringFloor[w] = NavMesh.Raycast(own.position, own.position + way * reach, out var edge, NavMesh.AllAreas) ? Mathf.Min(reach, edge.distance + 0.5f) : reach;
                most = Mathf.Max(most, ringFloor[w]);
            }
            cast.from = middle;
            cast.front = RingStart;
            cast.warn = iceSet.ringWarn;
            cast.impact = 0.15f + cast.warn;
            cast.reach = most;
            cast.clip = Clap;
            // The gap: a step or two aside, never further than they get in time at the pace they have now (or right on them).
            float degrees = laughOn ? iceSet.gapDegrees + 8f : iceSet.gapDegrees;
            cast.warn = Mathf.Max(cast.warn, 1f);
            float at = IceHit.Angle(On(cast.spot) - On(middle));
            float seconds = cast.warn + Mathf.Max(0f, distance - RingStart) / iceSet.ringSpeed;
            float walk = WalkIn(seconds) * 0.75f / Mathf.Max(1f, distance) * Mathf.Rad2Deg;
            float room = Mathf.Max(2f, degrees * 0.5f - iceSet.clearance / Mathf.Max(1f, distance) * Mathf.Rad2Deg);
            float side = iceRandom.NextDouble() < 0.5 ? 1f : -1f;
            float least = room + 6f, furthest = Mathf.Min(room + walk, 180f / iceSet.gaps);
            bool found = false;
            ringGap = at;
            for (int i = 0; i < 6 && furthest > least && !found; i++)
            {
                float off = Mathf.Lerp(furthest, least, 0.15f + 0.4f * (i / 2)) * side;
                side = -side;
                var to = middle + Quaternion.Euler(0f, at + off - Mathf.Sign(off) * room, 0f) * Vector3.forward * distance;
                if (!Walkable(cast.spot, to)) continue;
                ringGap = at + off;
                found = true;
            }
            ringDegrees = degrees;
            ringFrom = RingStart;
            ice.Ring(0, middle, RingStart, ringFloor, iceSet.gaps, degrees, ringGap, distance, cast.impact);
            return true;
        }

        private void GrowRing()
        {
            float was = cast.front, now = ringFrom + (Time.time - cast.struckAt) * iceSet.ringSpeed;
            cast.front = now;
            var middle = On(cast.from);
            if (!cast.spent && !PlayerFlying() &&
                IceHit.Ring(middle, was, now, iceSet.ringThick, iceSet.gaps, ringDegrees, ringGap, On(icePlayerWas), On(icePlayerNow), icePlayerJumped))
            {
                var way = icePlayerNow - cast.from;
                way.y = 0f;
                Touch(iceSet.ringHurt, way.normalized, iceSet.ringFrost, iceSet.ringFrostSeconds);
            }
            if (now > cast.reach) { ice.Teeth(cast.from, 0f, iceSet.gaps, ringDegrees, ringGap, ringFloor, icePlayerNow); EndIce(); return; }
            ice.Teeth(cast.from, now, iceSet.gaps, ringDegrees, ringGap, ringFloor, icePlayerNow);
        }

        // ---------- the breath ----------

        private bool PlanBreath()
        {
            cast.from = transform.position;
            cast.warn = iceSet.breathWarn;
            cast.impact = 0.15f + cast.warn;
            cast.clip = TransformState;
            // The player is in it, but near one of its sides: near enough to walk out in time, at the pace they have now.
            float far = Flat(cast.spot - cast.from), half = iceSet.breathDegrees * 0.5f;
            var toPlayer = cast.face;
            for (float more = 0f; more <= 0.81f; more += 0.2f)
            {
                float walk = WalkIn(iceSet.breathWarn + more) * 0.85f;
                float edge = Mathf.Min(half, Mathf.Asin(Mathf.Clamp01((walk - 0.2f) / Mathf.Max(0.5f, far))) * Mathf.Rad2Deg);
                if (edge < 6f) continue;
                float side = iceRandom.NextDouble() < 0.5 ? 1f : -1f;
                for (int i = 0; i < 2; i++, side = -side)
                {
                    var outside = cast.from + Quaternion.Euler(0f, side * (edge + 3f), 0f) * toPlayer * far;
                    if (!Walkable(cast.spot, outside)) continue;
                    cast.face = Quaternion.Euler(0f, side * (edge - half), 0f) * toPlayer;
                    cast.warn = iceSet.breathWarn + more;
                    cast.impact = 0.15f + cast.warn;
                    ice.Fan(0, cast.from, cast.face, iceSet.breathReach, half, cast.impact);
                    return true;
                }
            }
            return false;
        }

        private void Breathe()
        {
            float t = Time.time - cast.struckAt;
            float front = Mathf.Min(iceSet.breathReach, 1f + t * 18f);
            if (t < iceSet.breathSeconds)
            {
                if (!cast.spent && !PlayerFlying() && IceHit.Fan(On(cast.from), On(cast.face), iceSet.breathDegrees * 0.5f, front, On(icePlayerNow)))
                    Touch(iceSet.breathHurt, cast.face, iceSet.breathFrost, iceSet.breathFrostSeconds);
                if (Time.time < nextBreathPuff) return;
                nextBreathPuff = Time.time + 0.07f;
                float turn = Mathf.Lerp(-0.42f, 0.42f, IceJitter(Time.frameCount)) * iceSet.breathDegrees;
                var way = Quaternion.Euler(0f, turn, 0f) * cast.face;
                float far = Mathf.Lerp(2f, front - 0.4f, IceJitter(Time.frameCount + 9));
                var at = cast.from + way * far + Vector3.up * 0.7f;
                // (Not in their face.)
                if (Flat(at - icePlayerNow) > 1f) EffectPool.Play(iceSet.puff, at, 1.5f, 1f);
                return;
            }
            EndIce();
            PlayState(BeingHit, true, 0.2f);
        }

        private float nextBreathPuff;

        // ---------- the icicles ----------

        private bool PlanIcicles()
        {
            cast.from = cast.spot;
            cast.warn = iceSet.icicleWarn;
            // (His fist on the floor first, then the marks: each is there Icicle Warn before its icicle.)
            cast.impact = 0.9f;
            cast.clip = ThrowState;
            cast.lanes = 0;
            float turn = (float)iceRandom.NextDouble() * 360f;
            for (int i = 0; i < 3; i++)
            {
                var want = i == 0 ? cast.spot : cast.spot + Quaternion.Euler(0f, turn + i * 125f, 0f) * Vector3.forward * (1.5f + 0.4f * i);
                if (!NavMesh.SamplePosition(want, out var floor, 0.6f, NavMesh.AllAreas)) continue;
                dropAt[cast.lanes++] = floor.position;
            }
            return cast.lanes > 0;
        }

        private void DropIcicles()
        {
            float t = Time.time - cast.struckAt;
            bool on = false;
            for (int i = 0; i < cast.lanes; i++)
            {
                ref var lane = ref lanes[i];
                float seen = i * iceSet.icicleGap, down = seen + iceSet.icicleWarn;
                if (t < seen) { on = true; continue; }
                if (lane.grown == 0)
                {
                    lane.grown = 1;
                    ice.Round(i, dropAt[i], iceSet.icicleRadius, iceSet.icicleWarn);
                }
                if (t < down)
                {
                    on = true;
                    float left = down - t;
                    ice.Falling(i, dropAt[i], left < 0.45f ? left / 0.45f : -1f, iceSet.icicleRadius);
                    continue;
                }
                if (lane.grown != 1) continue;
                lane.grown = 2;
                ice.MarkOff(i);
                ice.Falling(i, dropAt[i], -1f, 0f);
                ice.Grow(dropAt[i], i * 70f, Flat(dropAt[i] - icePlayerNow) < 1.2f ? 0.45f : 0.9f, iceSet.icicleRadius * 1.8f);
                ice.Sound(iceSet.breakSound, dropAt[i], 0.8f, 1.1f);
                if (!cast.spent && !PlayerFlying() && Flat(icePlayerNow - dropAt[i]) <= iceSet.icicleRadius) Touch(iceSet.icicleHurt, cast.face, 1f, 0f);
            }
            if (!on) EndIce();
        }

        // ---------- the prison ----------

        private const float ColumnRadius = 0.42f;

        private bool PlanPrison()
        {
            // The way out is where the floor goes on furthest, and not past him.
            float best = 0f;
            for (int i = 0; i < 16; i++)
            {
                var way = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                float far = FloorAhead(cast.spot, way, 6f);
                if (Vector3.Dot(way, cast.face) < -0.6f) far *= 0.5f;
                if (far <= best) continue;
                best = far;
                wayOut = i * 22.5f;
            }
            if (best < iceSet.prisonRadius + 1f) return false;
            float open = 2f * Mathf.Asin(Mathf.Clamp01((iceSet.prisonWay * 0.5f + ColumnRadius) / iceSet.prisonRadius)) * Mathf.Rad2Deg;
            columns.Clear();
            for (int i = 0; i < 5; i++)
            {
                var way = Quaternion.Euler(0f, wayOut + open * 0.5f + i * (360f - open) / 4f, 0f) * Vector3.forward;
                var at = cast.spot + way * iceSet.prisonRadius;
                if (NavMesh.SamplePosition(at, out var floor, 0.35f, NavMesh.AllAreas) && Flat(floor.position - transform.position) > RingStart + 0.3f) columns.Add(floor.position);
            }
            // (By a wall or by him: not a prison any more.)
            if (columns.Count < 4) return false;
            cast.from = cast.spot;
            cast.warn = iceSet.prisonWarn;
            cast.impact = 0.15f + cast.warn;
            cast.clip = Clap;
            cast.lanes = columns.Count;
            ice.Prison(0, cast.spot, columns, ColumnRadius, wayOut, iceSet.prisonRadius, cast.impact);
            return true;
        }

        private void RaisePrison()
        {
            ice.MarksOff();
            for (int i = 0; i < columns.Count; i++) ice.Column(ice.balls[i], columns[i], i, ColumnRadius);
            if (playerBody == null) playerBody = player.GetComponentInChildren<CharacterController>();
            for (int i = 0; i < columns.Count; i++) if (playerBody != null) Physics.IgnoreCollision(ice.balls[i].round, playerBody, true);
        }

        private void KeepPrison()
        {
            float t = Time.time - cast.struckAt;
            bool on = false;
            for (int i = 0; i < columns.Count; i++)
            {
                var ball = ice.balls[i];
                if (!ball.on || ball.gone) continue;
                on = true;
                float k = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((iceSet.prisonSeconds - t) / 0.3f);
                ice.ColumnGrown(ball, k);
                if (t > 0.12f && !cast.spent && IceHit.Nearest(On(columns[i]), On(columns[i]), On(icePlayerWas), On(icePlayerNow), icePlayerJumped) <= ColumnRadius)
                {
                    var way = icePlayerNow - columns[i];
                    way.y = 0f;
                    Touch(iceSet.prisonHurt, way.sqrMagnitude > 0.001f ? way.normalized : cast.face, iceSet.prisonFrost, iceSet.prisonFrostSeconds);
                    BreakColumn(ball);
                }
            }
            if (!on || t >= iceSet.prisonSeconds) { foreach (var ball in ice.balls) ice.BallOff(ball); EndIce(); }
        }

        private void BreakColumn(IceShow.Ball ball)
        {
            if (ball.gone) return;
            ball.gone = true;
            EffectPool.Play(iceSet.chips, ball.at.position + Vector3.up * 0.6f, 1.2f, 1f);
            ice.Sound(iceSet.chipSound, ball.at.position);
            ice.BallOff(ball);
        }

        // ---------- every frame ----------

        // The move itself: he winds up facing where he looked, and the blow comes as the marks said.
        private void UpdateIceAct(float t)
        {
            if (cast.kind == IceKind.None) { actUntil = Time.time; return; }
            Face(transform.position + cast.face, 260f);
            if (cast.live && !cast.struck)
            {
                if (!cast.clipOn && t >= cast.clipAt)
                {
                    cast.clipOn = true;
                    PlayState(cast.clip, true, 0.15f, cast.clipFrom);
                }
                WindUp(Mathf.Clamp01(t / cast.impact));
                if (t < cast.impact) return;
                Strike();
            }
            if (cast.live && !(cast.hurt && cast.kind is (IceKind.Fissure or IceKind.Ring or IceKind.Breath)))
            {
                actUntil = Time.time + 1f;
                // (Never for ever, whatever happened to it.)
                if (t > cast.impact + 8f) CancelIce("took too long");
                return;
            }
            // Hurt: he's off as soon as his arm is up again. Got away: he stands there.
            if (cast.hurt) actUntil = Mathf.Max(cast.hurtAt + 0.1f, cast.struckAt + 0.35f);
            else actUntil = cast.endedAt + (cast.kind == IceKind.Breath ? iceSet.breathWobble : iceSet.punish);
        }

        private void WindUp(float k)
        {
            float glow = Mathf.SmoothStep(0f, 1f, k * 1.6f);
            var down = Vector3.down * 0.8f + cast.face * 0.6f;
            if (cast.kind == IceKind.Fissure || cast.kind == IceKind.Icicles)
                ice.Fist(1, glow, FistPoint(handR), down, 0.62f * Size);
            else if (cast.kind == IceKind.Ring || cast.kind == IceKind.Prison)
            {
                ice.Fist(0, glow, FistPoint(handL), down, 0.62f * Size);
                ice.Fist(1, glow, FistPoint(handR), down, 0.62f * Size);
            }
            else if (cast.kind == IceKind.Avalanche)
            {
                var hand = cast.clip == ThrowState ? handR : handL;
                ice.Gathered(Mathf.SmoothStep(0f, 1f, k * 1.4f) * 0.62f * Size, FistPoint(hand) + Vector3.up * (0.42f * Size));
            }
        }

        // It lands: one crunch, one puff of snow.
        private void Strike()
        {
            cast.struck = true;
            cast.struckAt = Time.time;
            ice.FistsOff();
            ice.Gathered(0f, Vector3.zero);
            if (cast.kind == IceKind.Breath)
            {
                PlayState(VomitState, true, 0.1f, 0.5f);
                Say(roarSound);
                return;
            }
            var at = cast.kind == IceKind.Ring || cast.kind == IceKind.Prison ? transform.position : cast.kind == IceKind.Icicles ? FistPoint(handR) : cast.from;
            // (A small one: the marks and the ice are what to look at.)
            LandingBlast(at, PumpkinBossFx.Blast.Small);
            ice.Sound(iceSet.breakSound, at, 1f, 0.75f);
            if (cast.kind == IceKind.Icicles) for (int i = 0; i < 3; i++) lanes[i].grown = 0;
            if (cast.kind == IceKind.Prison) RaisePrison();
        }

        // Every frame, whatever he's doing: the front runs on after his move, and a cast that was cut off leaves nothing.
        private void UpdateIce()
        {
            if (!iceOn || ice == null) return;
            if (phase == Phase.True && trueSince < 0f) trueSince = Time.time;
            var now = PlayerFloor();
            if (Time.deltaTime <= 0f || !iceSeen)
            {
                icePlayerWas = icePlayerNow = now;
                iceSeen = true;
                return;
            }
            icePlayerWas = icePlayerNow;
            icePlayerNow = now;
            icePlayerJumped = Flat(now - icePlayerWas) > JumpStart + JumpSpeed * Time.deltaTime;
            if (cast.live)
            {
                if (phase != Phase.True) CancelIce("his last form is over");
                else if (PlayerIsDown) CancelIce("the player is down or being saved");
                else if (!cast.struck && act != Act.Ice) CancelIce("cut short by " + act);
                else if (cast.struck)
                {
                    switch (cast.kind)
                    {
                        case IceKind.Fissure: RunLanes(); break;
                        case IceKind.Avalanche: RollBalls(); break;
                        case IceKind.Ring: GrowRing(); break;
                        case IceKind.Breath: Breathe(); break;
                        case IceKind.Icicles: DropIcicles(); break;
                        case IceKind.Prison: KeepPrison(); break;
                    }
                }
            }
            KeepLaugh();
            if (phase == Phase.Dying || PlayerRevive.Unhurt) PlayerSlow.EndFrost();
            ice.Tick(transform.position, BodyRadius + 0.35f);
        }

        // Over by itself: did they get away?
        private void EndIce()
        {
            if (!cast.live) return;
            cast.live = false;
            cast.endedAt = Time.time;
            ice.MarksOff();
            ice.Rolling(false, transform.position);
            if (cast.result == "")
            {
                cast.result = "dodged";
                IceDodged++;
            }
            if (cast.kind == IceKind.Fissure) ice.Sound(iceSet.chipSound, lanes[0].from + lanes[0].dir * lanes[0].length, 0.8f);
            NoteIce();
        }

        /// <summary>Called off: its marks, its balls, its hit: everything of it is gone at once.</summary>
        private void CancelIce(string why)
        {
            if (!cast.live) return;
            cast.live = false;
            cast.endedAt = Time.time;
            cast.result = (cast.result != "" ? cast.result + ", then " : "") + "called off: " + why;
            IceCancelled++;
            if (ice != null) ice.Clear();
            NoteIce();
            if (act == Act.Ice) actUntil = Time.time;
        }

        // His move is over (Update Act).
        private void AfterIce()
        {
            iceRestUntil = Time.time + iceSet.rest;
            nextAct = Time.time + 0.15f;
            if (!cast.hurt) return;
            // (Hurt in the Last Laugh: the next beat waits a moment, and he doesn't come after them.)
            nextAct = Mathf.Max(nextAct, cast.hurtAt + iceSet.mercy);
            if (cast.kind != IceKind.Fissure || laughOn) return;
            iceChaseUntil = Time.time + iceSet.approach;
            chaseFrom = chaseNearest = Flat(PlayerFloor() - transform.position);
        }

        // Hurt by the line: he comes after them as he always gets about, and stops where his punches reach.
        private bool IceChase()
        {
            if (iceChaseUntil <= 0f) return false;
            var target = PlayerFloor();
            float distance = Flat(target - transform.position), reach = Reach(true);
            chaseNearest = Mathf.Min(chaseNearest, distance);
            if (Time.time >= iceChaseUntil || distance <= reach * 0.85f || PlayerRevive.Unhurt)
            {
                iceChaseUntil = 0f;
                AddNote($"#{cast.id} came after them: {chaseFrom:0.0} m to {distance:0.0} m away (nearest {chaseNearest:0.0})");
                return false;
            }
            if (Sunk) StandUp();
            agent.isStopped = false;
            agent.speed = FormSpeed;
            agent.stoppingDistance = reach * 0.6f;
            agent.SetDestination(target);
            Face(agent.desiredVelocity.sqrMagnitude > 0.04f ? transform.position + agent.desiredVelocity : target, slideTurnSpeed);
            PlayState(TrueMoveState, false, MoveBlend);
            return true;
        }

        // ---------- the last laugh ----------

        // Once a fight, the first time he may pick a move under Laugh Below: a line, two lines, the ring, his jump, and he's worn
        // out. Every beat waits for the one before to be over and safe; one that can't be done fairly is left out. What cuts one
        // of his moves short ends it, and it doesn't come back. A fight by Defence's table has a last stand of its own: that one.
        private bool laughOn, laughUsed, laughFrosted;
        private int laughStep, laughLanes;
        private float laughWaitUntil;

        /// <summary>For tests: where the Last Laugh is (0: not on; 1 to 5).</summary>
        public int LaughBeat => laughOn ? laughStep + 1 : 0;

        private bool LaughNext(float distance)
        {
            if (!iceOn) return false;
            if (!laughOn)
            {
                bool forced = false;
#if UNITY_EDITOR
                forced = ForceLaugh;
#endif
                if (laughUsed || (!forced && (!iceSet.lastLaugh || HealthShare >= iceSet.laughBelow)) || !IceSafe()) return false;
#if UNITY_EDITOR
                ForceLaugh = false;
#endif
                laughUsed = true;
                if (byTable && !forced)
                {
                    AddNote("no Last Laugh: this fight has Defence's last stand");
                    return false;
                }
                laughOn = true;
                laughFrosted = false;
                laughStep = 0;
                laughWaitUntil = 0f;
                AddNote($"the Last Laugh at {HealthShare:0%} health");
            }
            // What's still running out has to be over, and a player just hurt gets their moment: he stands there and waits.
            if (!IceSafe()) return LaughHolds(4f);
            if (laughStep < 3)
            {
                laughLanes = laughStep + 1;
                if (StartIce(laughStep < 2 ? IceKind.Fissure : IceKind.Ring, distance, "Last Laugh " + (laughStep + 1)))
                {
                    laughStep++;
                    laughWaitUntil = 0f;
                    return true;
                }
                if (LaughHolds(1.5f)) return true;
                AddNote($"Last Laugh {++laughStep} left out: no fair way out of it here");
                laughWaitUntil = 0f;
                return true;
            }
            laughWaitUntil = 0f;
            if (laughStep++ == 3)
            {
                if (!buttBroken) StartJumpSlam();
                else StartClap(false);
                return true;
            }
            laughOn = false;
            nextRage = Mathf.Max(nextRage, Time.time + 15f);
            iceRestUntil = Time.time + iceSet.wornOut + iceSet.rest;
            StartDizzy(BeingHit, iceSet.wornOut);
            AddNote("worn out");
            return true;
        }

        // Stands facing them, this long at most for one beat.
        private bool LaughHolds(float most)
        {
            if (laughWaitUntil <= 0f) laughWaitUntil = Time.time + most;
            if (Time.time >= laughWaitUntil) return false;
            Stop();
            Face(PlayerFloor(), 240f);
            PlayState(StandingIdle(true), false, MoveBlend);
            return true;
        }

        // Something else took over (a stun, his cyclone), or the player went down: it's over for good.
        private void KeepLaugh()
        {
            if (!laughOn) return;
            bool own = act == Act.None || act == Act.Ice || act == Act.JumpSlam || (act == Act.Clap && laughStep >= 4);
            if (phase == Phase.True && own && !PlayerIsDown) return;
            laughOn = false;
            AddNote($"the Last Laugh is over at {laughStep}: {(phase != Phase.True ? "he's beaten" : own ? "the player is down" : act.ToString())}");
        }

        // ---------- the hit ----------

        // It reached them, once for the whole attack: a shield in the way, or a share of their health through everything that
        // guards it. Only a blow that really hurt makes them cold.
        private void Touch(float share, Vector3 way, float frostTo, float frostSeconds)
        {
            cast.spent = true;
            var chest = PlayerChest();
            if (PlayerRevive.Unhurt) { cast.result = "touched, unhurt"; return; }
            if (Game.Weapons.LegendaryGear.TryBlock(chest - way * 1.4f))
            {
                IceStopped++;
                cast.result = "blocked by a shield";
                if (fx != null) fx.Hit(chest, chest - way, Size * 0.4f);
                return;
            }
            Game.Saving.PlayerBoosts.TryGetHealthAndCap(out float before, out float most);
            float armor = KnightArmor.Armor;
            bool guarded = GuardShield.Up;
            float amount = Mathf.Max(1f, most * share);
            PlayerDamageShare.Exactly(amount);
            FsmFloat now = null;
            player.gameObject.GetComponents(fsmBuffer);
            foreach (var fsm in fsmBuffer)
            {
                if (fsm.FsmName != playerHealthFsm) continue;
                now ??= fsm.FsmVariables.FindFsmFloat("PlayerHealth");
                fsm.SendEvent(iceHitEvent);
            }
            // (Nobody took it: it mustn't wait for the next bite.)
            PlayerDamageShare.TakeExactly(out _);
            float lost = now != null ? before - now.Value : 0f;
            if (fx != null) fx.Hit(chest - way * 0.3f, chest - way, Size * 0.4f);
            bool down = (now != null && now.Value <= 0f) || Game.Saving.Checkpoints.IsDying || (PlayerRevive.Instance != null && PlayerRevive.Instance.IsReviving);
            if (lost <= 0.01f)
            {
                IceStopped++;
                cast.result = guarded ? "stopped by the guard" : KnightArmor.Armor < armor ? $"taken by the armor ({armor:0} to {KnightArmor.Armor:0})" : "stopped (Bubble)";
                return;
            }
            BlowsLanded++;
            IceHits++;
            cast.hurt = true;
            cast.hurtAt = Time.time;
            nextSpamAnswer = Mathf.Max(nextSpamAnswer, Time.time + iceSet.mercy);
            bool cold = !down && frostSeconds > 0f && frostTo < 1f && !(laughOn && laughFrosted) && PlayerSlow.Frost(frostTo, frostSeconds, iceSet.frostEase, iceSet.frostGuard);
            if (cold) laughFrosted = true;
            cast.result = string.Format(CultureInfo.InvariantCulture, "hit: {0:0.#} of {1:0} asked, health {2:0} to {3:0}, armor {4:0} to {5:0}{6}", amount, most, before,
                now.Value, armor, KnightArmor.Armor, cold ? $", frost {frostTo:0.##} for {frostSeconds:0.#} s" : ", no frost");
        }

        [Tooltip("The PlayerHealth event of an ice hit: an ordinary bite's look and sound, with the ice's own amount. No throw, no daze.")]
        [SerializeField] private string iceHitEvent = "Damage";

        private void NoteIce()
        {
            if (!Debug.isDebugBuild) return;
            AddNote(string.Format(CultureInfo.InvariantCulture, "#{0} {1}{2}, level {3}, {4}: warned {5:0.00} s, locked at ({6:0.0}, {7:0.0}), {8:0.0} m away; {9}{10}",
                cast.id, cast.kind, cast.lanes > 1 ? " x" + cast.lanes : "", cast.tier, cast.why, (cast.struck ? cast.struckAt : Time.time) - cast.startedAt - 0.15f,
                cast.spot.x, cast.spot.z, Flat(cast.spot - transform.position), cast.result, cast.given > 0 ? $"; {cast.given} balls gave snow" : ""));
        }

        private void AddNote(string note)
        {
            if (!Debug.isDebugBuild) return;
            Debug.Log("[Snowman Ice] " + note, this);
#if UNITY_EDITOR
            IceNotes.Add(Time.time.ToString("0.0", CultureInfo.InvariantCulture) + " " + note);
#endif
        }
    }
}
