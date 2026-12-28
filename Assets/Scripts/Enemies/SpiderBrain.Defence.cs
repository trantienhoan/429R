using System.Collections.Generic;
using Game.Adventure;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// The bugs after a win, Defence I to III (plan/game/429-Defence-Rebalance.md, 2026-12-27; Protect The Green, Defence). At
    /// its Start a bug takes its run's level once: more health (on its own roll, before anything counts shares of it), shorter
    /// rests between its attacks, harder blows on the Knight. And it fights smarter, with the moves it has: every one of them
    /// shows first (raised feet, a twitch), waits its turn (at most Max Attackers at a time) and lands apart from the last.
    /// - Spiders: I open with a web; II a friend comes in after it; III after a missed web one more follows.
    /// - Roaches: I dodge more; II one comes round by the side, in view; III one plays dead, twitches, and comes.
    /// - Barrel bees (Spider Brain, Duel): I change sides before a dive; II from two angles; III two dives, then a longer hang.
    /// - Mini bosses: I back off less; II their big move earlier (one without gets its kind's); III under 30% two attacks, then a rest.
    /// - A scheduled room without its protection has one staged move in its wave: Storage a web and a partner, Bedroom a flanker,
    ///   Living Room a side route behind one in front, Playroom one marks its run and the next comes as it backs off.
    /// Calm: nothing here runs.
    /// </summary>
    public partial class SpiderBrain
    {
        private enum Lane { None, Going, Told }

        // Taken at its Start, for its whole life.
        private float defenceOften = 1f, defenceHurt = 1f;
        private int tactic;
        private string staged;

        // Holds its first bite back till its web is off (or till this time).
        private float webFirstUntil = -1f;
        // It came in by a planned move: its blow lands apart from the last one.
        private bool coordinated;
        private Lane lane;
        private Vector3 laneSpot;
        private float laneUntil;
        // The Playroom's first one has shown its mark this turn.
        private bool marked;
        // The fake death that ends in an attack.
        private bool ambush;
        // Mini boss, low on health: which of its two attacks is next.
        private int combo;

        // What the bugs of one encounter share: when the last blow is due, who's on the side route, who webs first, whose
        // follow-up may come, and whether one has played dead for it.
        private static float lastImpactAt, nextFlankAt, nextRelayAt;
        private static SpiderBrain flanker, opener;
        private static bool ambushed;

        private const float ReadySeconds = 0.75f, FlankEvery = 6f, RelayEvery = 5f, StandSeconds = 2.2f;

        /// <summary>For tests: its level's tactics, and the staged room it's in ("" = none).</summary>
        public int Tactic => tactic;
        public string Staged => staged ?? "";
        public float AttackOften => defenceOften;
        public float DamageTimesNow => defenceHurt;
        public float StartHealthNow => startHealth;
        /// <summary>For tests: a bug's strike is due to land at this time (Time.time).</summary>
        public static event System.Action<SpiderBrain, float> StrikeDue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefence()
        {
            StrikeDue = null;
            NewDefenceWave();
        }

        /// <summary>A new wave starts (Start Wave): its bugs plan afresh.</summary>
        public static void NewDefenceWave()
        {
            lastImpactAt = nextFlankAt = nextRelayAt = 0f;
            flanker = opener = null;
            ambushed = false;
        }

        // How long it rests between attacks, times the scheduled seconds. (One after the tree rests as ever: the tree takes the
        // same as in a Calm run.)
        private float Recovery => GoesForObject ? Rest : Rest / defenceOften;
        private float Often => GoesForObject ? 1f : defenceOften;

        // At its Start, after its size, kind, chaos and giant health, and before a rare one's: once.
        private void StartDefence()
        {
            if (anomaly) return;
            int stats = DefenceNow.StatsLevel;
            DefenceNow.Tell();
            if (stats > 0)
            {
                var row = DefenceNow.Row(stats);
                defenceOften = Mathf.Max(0.1f, row.often);
                defenceHurt = Mathf.Max(0f, row.enemyDamage);
                // (A fat one out of a merge has its bugs' health, and theirs has it already.)
                if (health != null && !merged)
                {
                    health.Value = Mathf.Max(1f, DefenceNow.Whole(health.Value * (kindName == SizeClass.Boss ? row.miniHealth : row.enemyHealth)));
                    startHealth = Mathf.Max(health.Value, 0.01f);
                }
                nextAttack = Time.time + (nextAttack - Time.time) / Often;
                nextWeb = Time.time + (nextWeb - Time.time) / Often;
            }
            if (GoesForObject || slides) return;
            tactic = DefenceNow.TacticsLevel;
            // (One in the air pretends more often, before it really comes.)
            if (tactic >= 1 && flies) feintChance = Mathf.Min(0.6f, feintChance * 1.4f);
            // Only a room's own wave is staged: what its spawner gave a group or a role.
            if (kindName != SizeClass.Boss && ((gang != null && !flies) || roach != null)) staged = DefenceNow.StagedRoom;
            if (kindName == SizeClass.Boss)
            {
                if (tactic >= 2 && special == SpecialMove.None && !flies)
                {
                    borrowedSpecials = 2;
                    special = roach == null && kind.webs && webBall != null && kindTag.StartsWith("Spider") ? SpecialMove.GiantWeb
                        : kindTag.StartsWith("Cockroach") ? SpecialMove.BullCharge : SpecialMove.None;
                }
                return;
            }
            // The Storage's wave has no spider with webs: its first one gets them.
            if (staged == RoomPlan.Storage && !kind.webs && webBall != null && !merged && (opener == null || !opener.isActiveAndEnabled))
            {
                kind = CopyOf(kind);
                kind.webs = true;
                opener = this;
            }
            if (!flies && kind.webs && webBall != null && (tactic >= 1 || opener == this))
            {
                nextWeb = Time.time + Random.Range(0.8f, 1.8f);
                webFirstUntil = Time.time + 6f;
            }
            if (tactic >= 1 && kindTag.StartsWith("Cockroach"))
            {
                kind = CopyOf(kind);
                kind.dodgeChance = Mathf.Min(0.75f, kind.dodgeChance * 1.5f);
            }
        }

        // It may be part of a planned move: an ordinary bug, up and about.
        private bool Plans => (tactic > 0 || staged != null) && kindName != SizeClass.Boss && !flies && !calledMinion && !bossMinion && !rare && !rarePending &&
                              !chaos && !anomaly && !GoesForObject && !peaceful && isActiveAndEnabled && HealthNow > 0f && agent.isOnNavMesh && noticed;

        // ...with nothing under way.
        private bool IsFreeToPlan => Plans && !hasTurn && !weakFlinching && hopAt < 0f && !IsFrozen && (state == State.Chase || state == State.Circle);

        // Its first attack is its web, while it could shoot one.
        private bool HoldsForWeb
        {
            get
            {
                if (webFirstUntil < 0f) return false;
                float distance = Time.time < webFirstUntil ? PlayerDistance() : 0f;
                if (distance >= webRange.x && webShootersNow < maxWebShooters && !Game.Locomotion.PlayerWeb.Locked) return true;
                if (Time.time >= webFirstUntil || distance < webRange.x) webFirstUntil = -1f;
                return false;
            }
        }

        // ---- The tell: its front feet up (a roach twitches, its nose up), then it asks for its turn ----

        private bool StartReady(float seconds = ReadySeconds)
        {
            if (!Plans || IsFrozen || weakFlinching) return false;
            coordinated = true;
            StartAct(Act.Ready, seconds);
            Play(roach != null ? RunLook : IdleLook, true);
            PlayOne(noticeSounds);
            Signalled?.Invoke(this, "Ready");
            return true;
        }

        private void DoReady()
        {
            Play(roach != null ? RunLook : IdleLook);
            if (roach != null && animator != null) animator.speed = legSpeedRange.y;
            if (Time.time < stateUntil) return;
            // The player is stuck in a web: nobody comes at them then.
            if (Game.Locomotion.PlayerWeb.Locked)
            {
                stateUntil = Time.time + 0.25f;
                return;
            }
            nextAttack = Mathf.Min(nextAttack, Time.time);
            Signalled?.Invoke(this, "ReadyOver");
            OutOfAct();
        }

        // The nearest free one of its kind in the player's view, or null.
        private SpiderBrain FindPartner(float range, SpiderBrain but = null)
        {
            SpiderBrain best = null;
            float nearest = range;
            foreach (var other in spiders)
            {
                if (other == null || other == this || other == but || other.kindTag != kindTag || !other.IsFreeToPlan || other.JustHurt) continue;
                float away = FlatDistance(other.transform.position, transform.position);
                if (away > nearest || other.OffPlayersView(other.transform.position) > 75f || !other.CanWalkIn() || !other.CanSeePlayer()) continue;
                nearest = away;
                best = other;
            }
            return best;
        }

        // ---- Spiders: after a web ----

        // It hit: II (and the staged Storage) the helper comes in after it. True: it does.
        private bool FollowsWeb(SpiderBrain helper) => (tactic >= 2 || staged == RoomPlan.Storage) && helper.act == Act.Wiggle && helper.StartReady();

        // It missed: III one more follows the helper, later.
        private void FollowMissedWeb(SpiderBrain helper)
        {
            if (tactic < 3) return;
            var other = FindPartner(6f, helper);
            if (other != null) other.StartReady(ReadySeconds + DefenceNow.Set.impactGap + 0.4f);
        }

        // ---- The side route ----

        // It has its turn: does it go round by the side first?
        private bool TryStartLane(float distance)
        {
            if (lane != Lane.None || !Plans || flanker != null && flanker.isActiveAndEnabled && flanker.lane != Lane.None || Time.time < nextFlankAt) return false;
            bool always = staged == RoomPlan.Bedroom;
            if (!always && staged != RoomPlan.Living && !(roach != null && tactic >= 2)) return false;
            if (distance < WindUpDistance() + 0.7f) return false;
            // (By the side only while another one holds the front.)
            if (!always && !AnotherInFront()) return false;
            if (!FindLane(out laneSpot)) return false;
            flanker = this;
            nextFlankAt = Time.time + FlankEvery;
            lane = Lane.Going;
            laneUntil = Time.time + 2.5f;
            Signalled?.Invoke(this, "Flank");
            return true;
        }

        private bool AnotherInFront()
        {
            foreach (var other in spiders)
                if (other != null && other != this && other.Plans && other.PlayerDistance() < 4f && other.OffPlayersView(other.transform.position) < 40f) return true;
            return false;
        }

        // Beside the player, where they still see it: on its own floor, with a straight way in. Its own side first; furniture
        // close by makes it better.
        private bool FindLane(out Vector3 spot)
        {
            spot = transform.position;
            var floor = PlayerFloor();
            var look = PlayersLook();
            float own = Vector3.SignedAngle(look, Flat(transform.position - floor), Vector3.up);
            float side = own >= 0f ? 1f : -1f;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            for (int i = 0; i < 4; i++)
            {
                float angle = (i % 2 == 0 ? side : -side) * (i < 2 ? 62f : 50f);
                var at = floor + Quaternion.AngleAxis(angle, Vector3.up) * look * (WindUpDistance() + 0.9f);
                if (!NavMesh.SamplePosition(at, out var hit, 0.4f, filter) || Mathf.Abs(hit.position.y - transform.position.y) > 0.3f) continue;
                if (NavMesh.Raycast(hit.position, floor, out var edge, filter) && FlatDistance(edge.position, floor) > WindUpDistance()) continue;
                spot = hit.position;
                return true;
            }
            return false;
        }

        // In its turn: true while it's on its way round.
        private bool DoLane()
        {
            if (lane != Lane.Going) return false;
            bool there = FlatDistance(transform.position, laneSpot) < 0.35f;
            if (!there && Time.time < laneUntil)
            {
                Run(laneSpot);
                return true;
            }
            lane = Lane.Told;
            // (Turned away from meanwhile, or never got there: straight in, as ever.)
            if (!there || OffPlayersView(transform.position) > 80f) return false;
            return StartReady();
        }

        // ---- The Playroom: one marks its run in, the next comes as it backs off ----

        private bool MarksItsRun()
        {
            if (staged != RoomPlan.Playroom || marked || !Plans || Time.time < nextRelayAt) return false;
            marked = true;
            nextRelayAt = Time.time + RelayEvery;
            return StartReady(0.6f);
        }

        // Its attack is over, and it backs off.
        private void AttackOver()
        {
            if (!marked) return;
            marked = false;
            var next = FindPartner(6f);
            if (next != null && next.StartReady()) next.Signalled?.Invoke(next, "Relay");
        }

        // Its turn is over, whatever ended it.
        private void LeavePlans()
        {
            coordinated = marked = false;
            lane = Lane.None;
            if (flanker == this) flanker = null;
        }

        // ---- Blows apart ----

        // Its wind-up is over and it would strike: not yet, if the last blow lands (or landed) too shortly before. Only the ones
        // that take turns wait, and never for long.
        private bool WaitsForGap(float hitFrom)
        {
            if (tactic <= 0 && staged == null || GoesForObject) return false;
            float at = Time.time + hitFrom, gap = DefenceNow.Set != null ? DefenceNow.Set.impactGap : 0f;
            if ((coordinated || turnCounted) && at < lastImpactAt + gap && Time.time < stateUntil + 1.2f) return true;
            lastImpactAt = at;
            StrikeDue?.Invoke(this, at);
            return false;
        }

        // ---- Roaches: the fake death ----

        // III: one of an encounter plays dead for sure.
        private bool PlaysAmbush => tactic >= 3 && !ambushed;

        // It twitches before it rolls up, then comes at once (its full wind-up still warns).
        private void AmbushOver()
        {
            coordinated = true;
            nextAttack = Time.time;
            Signalled?.Invoke(this, "Ambush");
        }

        // ---- Barrel bees: their dives ----

        private bool diveWide, switchSides;

        private float DiveAngle(AdventureSpidersAndBees settings) =>
            diveWide ? Mathf.Max(settings.DiveSide, Mathf.Min(settings.DiveSide * 1.8f, settings.DiveViewAngle - 5f)) : settings.DiveSide;

        // I: in place on one side, it goes over to the other one before it comes.
        private bool SwitchesSides(AdventureSpidersAndBees settings)
        {
            if (!switchSides) return false;
            switchSides = false;
            if (!ClearWayIn(settings, -duelSide)) return false;
            duelSide = -duelSide;
            duelAt = Time.time;
            Signalled?.Invoke(this, "DiveSwitch");
            return true;
        }

        // III: its dive is over, and the nearest free one in the air dives next, once. True: it's called.
        private bool CallsSecondDive()
        {
            bool second = gang.pair == 2;
            gang.pair = 0;
            if (tactic < 3 || second) return false;
            SpiderBrain next = null;
            float nearest = float.MaxValue;
            foreach (var other in gang.members)
            {
                if (other == null || other == this || !other.isActiveAndEnabled || !other.IsFlying || other.HealthNow <= 0f || other.hasTurn ||
                    other.weakFlinching || other.IsFrozen || (other.state != State.Chase && other.state != State.Circle) || !other.CanSeePlayer()) continue;
                float away = other.PlayerDistance();
                if (away >= nearest) continue;
                nearest = away;
                next = other;
            }
            if (next == null) return false;
            gang.pair = 1;
            gang.nextDiveAt = gang.quietUntil = Time.time;
            next.nextWeb = Time.time;
            Signalled?.Invoke(this, "DiveOver");
            next.Signalled?.Invoke(next, "SecondDive");
            return true;
        }

        // ---- Mini bosses ----

        // I: they back off less.
        private float BackOff => tactic >= 1 && kindName == SizeClass.Boss ? 0.75f : 1f;

        // II: their big move comes earlier, once; then it waits for its own mark, as ever. One that isn't theirs comes twice in
        // all. (Each is a run away from the player first: coming all the time it only made the fight longer.)
        private bool earlySpecialDone;
        private int borrowedSpecials = -1;
        private float SpecialMark =>
            borrowedSpecials == 0 ? -1f
            : tactic >= 2 && kindName == SizeClass.Boss && !earlySpecialDone ? Mathf.Max(specialBelowHealth, 0.75f) : specialBelowHealth;

        private void SpecialStarted()
        {
            earlySpecialDone = true;
            if (borrowedSpecials > 0) borrowedSpecials--;
        }

        // The rest after an attack. III, low on health: its second one comes right away (with its own warning), then it stands.
        private float RestAfterAttack()
        {
            float rest = Random.Range(attackCooldown.x, attackCooldown.y) * Recovery;
            if (tactic < 3 || kindName != SizeClass.Boss || GoesForObject || IsFlying || health == null || health.Value / startHealth >= 0.3f ||
                Game.Locomotion.PlayerWeb.Locked)
            {
                combo = 0;
                return rest;
            }
            if (++combo % 2 == 1)
            {
                Signalled?.Invoke(this, "Combo");
                return 0.15f;
            }
            nextWeb = Mathf.Max(nextWeb, Time.time + StandSeconds);
            nextSpecial = Mathf.Max(nextSpecial, Time.time + StandSeconds);
            Signalled?.Invoke(this, "ComboRest");
            return Mathf.Max(rest, StandSeconds);
        }
    }
}
