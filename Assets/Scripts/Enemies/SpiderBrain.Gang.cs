using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// The main Adventure's spiders and bees in a group (Adventure Spiders and Bees; user, 2026-12-24,
    /// docs/429-Spider-and-Bee.md). This part: joining a group, the small acts between attacks (State.Gang), how they look
    /// (its model and a few bones only, after the Animator), and the spiders: the copycat feet, the startled hop and the web
    /// shot with a small helper. The bees' dive and angry sting: SpiderBrain.Duel. Without a group nothing here runs.
    /// </summary>
    public partial class SpiderBrain
    {
        // What it does in State.Gang. Spiders: the helper wiggles, recoils, scuttles aside or taps a foot. Bees: it banks away,
        // hangs in reach, or is stuck in the floor.
        private enum Act { None, Wiggle, Recoil, Scuttle, Tap, Bank, Hover, Stuck, Ready }

        private BugGang gang;
        private Act act;
        private float actAt;
        private Vector3 actWay;
        private float actLeft;
        private float nextGangLook;
        // Its front feet go up at this time (the copycat), and the startled hop.
        private float feetAt = -1f;
        private float hopAt = -1f;
        private Vector3 hopWay;
        private float hopLeft;
        // Its web shot has no helper yet: it looks for one till the ball leaves.
        private bool wantsHelper;
        private static readonly List<SpiderBrain> mates = new();

        /// <summary>It's in an encounter's group (its spawner put it there).</summary>
        public bool InGang => gang != null;

        /// <summary>Its small act right now, or None (for tests).</summary>
        public string GangAct => act.ToString();

        /// <summary>It's winding up a shot that hasn't left yet.</summary>
        public bool IsWindingUpShot => isShooting && !webLaunched;

        /// <summary>
        /// Puts it in its encounter's group (Adventure Spiders and Bees), from what spawned it, before its Start. False if it's
        /// too late, it's in one already, or it's the white bug.
        /// </summary>
        public bool JoinGang(BugGang with)
        {
            if (with == null || gang != null || anomaly || kind == null) return false;
            if (hasStarted)
            {
                Debug.LogWarning($"[Spider Brain] {name} was put in a group after its Start: it stays as it was.", this);
                return false;
            }
            gang = with;
            gang.members.RemoveAll(m => m == null);
            gang.members.Add(this);
            return true;
        }

        // The settings while it may take part, else null: in a group, its kind's switch on, and an ordinary bug after the player.
        private AdventureSpidersAndBees GangOn
        {
            get
            {
                if (gang == null || kindName == SizeClass.Boss || merged || calledMinion || bossMinion || rare || rarePending || chaos || anomaly || GoesForObject) return null;
                var settings = AdventureSpidersAndBees.Settings;
                return settings != null && (flies ? settings.Bees : settings.Spiders) ? settings : null;
            }
        }

        // Before its state runs.
        private void UpdateGang()
        {
            var settings = GangOn;
            if (settings == null)
            {
                // Switched off, or about to turn into a rare one: whatever it was in the middle of is over.
                LeavePair();
                if (state == State.Gang && act != Act.Ready) OutOfAct();
                return;
            }
            if (flies)
            {
                UpdateDuel(settings);
                return;
            }
            if (gang.shooter != null && Time.time >= gang.pairUntil) gang.EndPair();
            DoHop(settings);
            if (!gang.copied && Time.time >= nextGangLook)
            {
                nextGangLook = Time.time + 0.2f;
                TryCopycat(settings);
            }
        }

        // A small one (they have no webs).
        private bool IsSmallSpider => !flies && kindName == SizeClass.Small && !kind.webs;

        // (A fat one is Normal size too: it's the one that's slow to wind up.)
        private bool IsFat => kind.windUp > 1f;

        private bool IsNormalSpider => !flies && kindName == SizeClass.Normal && !IsFat;

        // A small one of its group is still alive (one that can take part: not a rare one, nor one gone into a merge).
        private bool SmallOnesLeft()
        {
            foreach (var other in gang.members)
                if (other != null && other.IsSmallSpider && other.isActiveAndEnabled && other.HealthNow > 0f && other.GangOn != null) return true;
            return false;
        }

        // Up and about, with nothing under way: not winding up, biting, hit, frozen, nor on its way in to bite.
        private bool Idles(bool waiting)
        {
            if (!isActiveAndEnabled || GangOn == null || hasTurn || weakFlinching || hopAt >= 0f || HealthNow <= 0f || !agent.isOnNavMesh || IsFrozen) return false;
            if (state == State.Chase || state == State.Circle) return true;
            return !waiting && (state == State.Idle || state == State.Wander || state == State.Notice);
        }

        // Walking back from its own bite: of its attack only the turn is left (not running off, nor showing a blocked bite).
        private bool JustBit => state == State.Retreat && !runningAway && Time.time >= hitShownUntil && isActiveAndEnabled && GangOn != null &&
                                !weakFlinching && hopAt < 0f && HealthNow > 0f && agent.isOnNavMesh && !IsFrozen;

        // Hit a moment ago: the player is busy with this one, and would break up its pair at once. (Leaving out every one in the
        // player's reach was tried too: then hardly any helped.)
        private bool JustHurt => TryGetComponent(out Game.Combat.EnemyHitDamage hurt) && hurt.LastHurtAt > 0f && Time.time - hurt.LastHurtAt < 1f;

        // How far round from where the player looks this spot is, in degrees (flat).
        private float OffPlayersView(Vector3 at) => Vector3.Angle(PlayersLook(), Flat(at - PlayerFloor()));

        // Where the player looks, flat (looking straight down, the top of their view points that way).
        private static Vector3 PlayersLook()
        {
            var eyes = player.Camera.transform;
            var look = Flat(eyes.forward);
            if (look.sqrMagnitude < 0.01f) look = Flat(eyes.up);
            return look.sqrMagnitude > 0.0001f ? look.normalized : Vector3.forward;
        }

        // ---- Copycat feet and the startled hop ----

        // The first small one on its way in lifts its front feet, and one or two friends by it do the same, one after another.
        private void TryCopycat(AdventureSpidersAndBees settings)
        {
            if (!IsSmallSpider || (state != State.Chase && state != State.Circle) || PlayerDistance() > settings.CopycatNear) return;
            if (OffPlayersView(transform.position) > settings.PairViewAngle) return;
            FindMates(settings.CopycatFriends, false);
            if (mates.Count == 0) return;
            gang.copied = true;
            feetAt = Time.time;
            Signalled?.Invoke(this, "Copycat");
            for (int i = 0; i < mates.Count && i < 2; i++)
            {
                mates[i].feetAt = Time.time + settings.CopycatGap * (i + 1);
                mates[i].Signalled?.Invoke(mates[i], "CopycatFriend");
            }
            mates.Clear();
        }

        // Its small friends this close, on their way in or waiting (Free: with nothing under way), nearest first, into Mates.
        private void FindMates(float range, bool free)
        {
            mates.Clear();
            foreach (var other in gang.members)
            {
                if (other == null || other == this || !other.IsSmallSpider || !other.isActiveAndEnabled || other.HealthNow <= 0f || other.GangOn == null) continue;
                if (free ? !other.Idles(false) : other.state != State.Chase && other.state != State.Circle) continue;
                if (FlatDistance(other.transform.position, transform.position) > range) continue;
                int at = 0;
                float mine = FlatDistance(other.transform.position, transform.position);
                while (at < mates.Count && FlatDistance(mates[at].transform.position, transform.position) <= mine) at++;
                mates.Insert(at, other);
            }
        }

        // It died: the first time this happens near friends, one or two small ones hop aside. Never the last one left.
        private void StartleMates()
        {
            var settings = AdventureSpidersAndBees.Settings;
            if (gang.startled || flies || settings == null || !settings.Spiders || player == null || player.Camera == null) return;
            int left = 0;
            foreach (var other in gang.members) if (other != null && other != this && other.isActiveAndEnabled && other.HealthNow > 0f) left++;
            if (left < 2) return;
            FindMates(settings.StartleRange, true);
            int hopped = 0;
            foreach (var mate in mates)
            {
                if (hopped >= settings.StartleCount) break;
                if (mate.StartHop(settings, transform.position)) hopped++;
            }
            mates.Clear();
            if (hopped > 0) gang.startled = true;
        }

        // A little hop to one side, across from what frightened it. False: no room.
        private bool StartHop(AdventureSpidersAndBees settings, Vector3 from)
        {
            var away = Flat(transform.position - from);
            var across = Vector3.Cross(Vector3.up, away.sqrMagnitude > 0.0001f ? away.normalized : transform.forward);
            if (Random.value < 0.5f) across = -across;
            if (!HasStep(across, settings.StartleHop) && !HasStep(across = -across, settings.StartleHop)) return false;
            hopWay = across;
            hopLeft = settings.StartleHop;
            hopAt = Time.time;
            Signalled?.Invoke(this, "Startled");
            return true;
        }

        // Its state runs on meanwhile.
        private void DoHop(AdventureSpidersAndBees settings)
        {
            if (hopAt < 0f) return;
            bool free = !hasTurn && (state == State.Chase || state == State.Circle || state == State.Idle || state == State.Wander || state == State.Notice);
            if (!free || Time.time - hopAt >= settings.StartleSeconds)
            {
                hopAt = -1f;
                return;
            }
            float step = Mathf.Min(hopLeft, settings.StartleHop / settings.StartleSeconds * Time.deltaTime);
            // (Its walk waits: the hop is all it moves.)
            agent.velocity = Vector3.zero;
            agent.Move(hopWay * step);
            hopLeft -= step;
        }

        // A short step that way stays on its floor, off the player and off the other bugs.
        private bool HasStep(Vector3 way, float distance)
        {
            var to = transform.position + way * distance;
            if (agent.Raycast(to, out _) || FlatDistance(to, PlayerFloor()) < 0.5f) return false;
            float size = Size();
            foreach (var other in spiders)
            {
                if (other == null || other == this || other.state == State.Dead) continue;
                if (FlatDistance(other.transform.position, to) < 0.25f * (size + other.Size())) return false;
            }
            return true;
        }

        // ---- The web shot with a helper ----

        // A web shot is winding up: the nearest small one in the player's view with nothing to do, or done with its bite, backs
        // it up (user, 2026-12-24: more often), but not the one the player is hitting. No small one left alive: a normal one does
        // (user, the same night), never a fat one. One helper a shot: if it's hit, nobody takes over.
        private void PairUp()
        {
            var settings = GangOn;
            if (settings == null || flies || gang.shooter != null || Time.time < gang.nextPairAt || Game.Locomotion.PlayerWeb.Locked) return;
            bool small = SmallOnesLeft();
            SpiderBrain best = null;
            float nearest = settings.PairRange;
            foreach (var other in gang.members)
            {
                if (other == null || other == this || !(small ? other.IsSmallSpider : other.IsNormalSpider) || (!other.Idles(true) && !other.JustBit)) continue;
                float away = FlatDistance(other.transform.position, transform.position);
                if (away > nearest || other.OffPlayersView(other.transform.position) > settings.PairViewAngle || other.JustHurt || !other.CanWalkIn() || !other.CanSeePlayer()) continue;
                nearest = away;
                best = other;
            }
            if (best == null) return;
            wantsHelper = false;
            // Its walk back is cut short: its turn goes to the next one, and it rests as it would have.
            if (best.hasTurn)
            {
                best.GiveUpTurn();
                best.nextAttack = Time.time + Random.Range(best.attackCooldown.x, best.attackCooldown.y) * best.Recovery;
            }
            gang.EndPair();
            gang.shooter = this;
            gang.helper = best;
            gang.pairUntil = Time.time + webDuration + 0.5f;
            best.StartAct(Act.Wiggle, webDuration + 6f);
            Signalled?.Invoke(this, "PairShooter");
            best.Signalled?.Invoke(best, "PairHelper");
        }

        // A straight walk in to where it would bite from: no wall, hole or edge on the way.
        private bool CanWalkIn()
        {
            var to = PlayerFloor();
            return !agent.Raycast(to, out var edge) || FlatDistance(edge.position, to) <= WindUpDistance();
        }

        // Its ball has left: it reports back how it ends, under this shot's number.
        private void WebLeft(WebBall web)
        {
            var settings = GangOn;
            if (settings == null || gang.shooter != this || gang.webOut) return;
            gang.webOut = true;
            gang.nextPairAt = Time.time + settings.PairEvery;
            gang.pairUntil = Time.time + web.Lifetime + 0.5f;
            web.TellEnd(this, gang.shot);
        }

        /// <summary>Its web ball is gone, and how (Web Ball tells it once). An old or cancelled shot's ball changes nothing.</summary>
        public void WebEnded(int shot, WebEnd end)
        {
            if (gang == null || gang.shooter != this || gang.shot != shot) return;
            var helper = gang.helper;
            gang.EndPair();
            var settings = GangOn;
            if (settings == null || helper == null || helper.GangOn == null) return;
            switch (end)
            {
                case WebEnd.Swatted:
                    Signalled?.Invoke(this, "PairSwatted");
                    StartRecoil(settings.ShooterRecoil);
                    helper.StartRecoil(settings.HelperRecoil);
                    break;
                case WebEnd.Missed:
                    Signalled?.Invoke(this, "PairMissed");
                    // (Slowed by the web of another shot: nobody rushes the player then.)
                    if (!Game.Locomotion.PlayerWeb.Locked)
                    {
                        helper.StartScuttle(settings);
                        FollowMissedWeb(helper);
                    }
                    break;
                case WebEnd.HitPlayer:
                    Signalled?.Invoke(this, "PairHit");
                    if (!FollowsWeb(helper) && helper.act == Act.Wiggle) helper.StartAct(Act.Tap, settings.TapSeconds);
                    break;
                default:
                    Signalled?.Invoke(this, "PairOff");
                    break;
            }
        }

        // Out of the pair (hit, dead, switched off, merged, its shot stopped before it left): it's off for both.
        private void LeavePair()
        {
            if (gang != null && gang.shooter != null && (gang.shooter == this || gang.helper == this)) gang.EndPair();
        }

        // Its own web was swatted: it rocks back, and doesn't attack till that's over. An attack of its own that's under way
        // goes on.
        private void StartRecoil(float seconds)
        {
            if (!isActiveAndEnabled || HealthNow <= 0f || hasTurn) return;
            bool shot = state == State.WebShot && webLaunched;
            if (!shot && state != State.Chase && state != State.Circle && act != Act.Wiggle) return;
            if (shot) StopShooting();
            nextAttack = Mathf.Max(nextAttack, Time.time + seconds);
            nextWeb = Mathf.Max(nextWeb, Time.time + seconds);
            StartAct(Act.Recoil, seconds);
            // (Its hit animation presses it flat: standing, the lean and the feet show.)
            Play(IdleLook, true);
            Signalled?.Invoke(this, "Recoil");
        }

        private void StartScuttle(AdventureSpidersAndBees settings)
        {
            if (act != Act.Wiggle) return;
            StartAct(Act.Scuttle, settings.ScuttleSeconds);
            var across = Vector3.Cross(Vector3.up, Flat(PlayerFloor() - transform.position).normalized);
            if (Random.value < 0.5f) across = -across;
            if (!HasStep(across, settings.ScuttleDistance)) across = HasStep(-across, settings.ScuttleDistance) ? -across : Vector3.zero;
            actWay = across;
            actLeft = across == Vector3.zero ? 0f : settings.ScuttleDistance;
            Signalled?.Invoke(this, "Scuttle");
        }

        // ---- The acts ----

        private void StartAct(Act what, float seconds)
        {
            Enter(State.Gang, seconds);
            act = what;
            actAt = Time.time;
            Stop();
        }

        // Enter calls it when anything else takes over.
        private void LeaveAct()
        {
            act = Act.None;
            LeavePair();
        }

        private void DoGang()
        {
            // Frozen: the rest of it waits.
            if (IsFrozen)
            {
                stateUntil += Time.deltaTime;
                actAt += Time.deltaTime;
                return;
            }
            if (flies)
            {
                DoDuelAct();
                return;
            }
            var settings = GangOn;
            Face(PlayerFloor());
            switch (act)
            {
                case Act.Wiggle:
                    Play(IdleLook);
                    if (gang.helper != this) OutOfAct();
                    break;
                case Act.Scuttle:
                    if (actLeft > 0f && settings != null)
                    {
                        float step = Mathf.Min(actLeft, settings.ScuttleDistance / 0.3f * Time.deltaTime);
                        agent.Move(actWay * step);
                        actLeft -= step;
                        Play(RunLook);
                        if (animator != null) animator.speed = legSpeedRange.y;
                    }
                    else Play(IdleLook);
                    if (Time.time < stateUntil) break;
                    // It asks for its turn now; refused, it goes after the player as ever.
                    nextAttack = Mathf.Min(nextAttack, Time.time);
                    Signalled?.Invoke(this, "ScuttleOver");
                    OutOfAct();
                    break;
                case Act.Tap:
                    Play(IdleLook);
                    if (Time.time >= stateUntil) OutOfAct();
                    break;
                case Act.Ready:
                    DoReady();
                    break;
                default:
                    if (Time.time >= stateUntil) OutOfAct();
                    break;
            }
        }

        // Back to what it does otherwise.
        private void OutOfAct()
        {
            if (IsFlying)
            {
                GoHigh();
                return;
            }
            Enter(noticed ? State.Chase : State.Idle, 1f);
        }

        // A knock-back takes it out of its act.
        private void KnockedOutOfAct()
        {
            hopAt = -1f;
            if (state == State.Gang) OutOfAct();
        }

        // Dying: its friends may start, the pair is free again, and its model is as it was before anything squashes it.
        private void DiedInGang()
        {
            LeavePair();
            StartleMates();
            LeaveGang();
        }

        // Dead or switched off (merging, hiding in a pumpkin): nothing of it is left under way.
        private void LeaveGang()
        {
            LeavePair();
            feetAt = hopAt = -1f;
            StopPose();
        }

        // ---- How it looks: its model leans about the middle of its body, and its front feet and back end turn ----

        // Pitch: nose down. Tail: the bee's back end up. Lift and Back in metres; Squash: a share of its height.
        private struct Pose
        {
            public float pitch, roll, yaw, lift, back, squash, feet, tail;

            public static Pose Towards(in Pose a, in Pose b, float k) => new()
            {
                pitch = Mathf.Lerp(a.pitch, b.pitch, k), roll = Mathf.Lerp(a.roll, b.roll, k), yaw = Mathf.Lerp(a.yaw, b.yaw, k),
                lift = Mathf.Lerp(a.lift, b.lift, k), back = Mathf.Lerp(a.back, b.back, k), squash = Mathf.Lerp(a.squash, b.squash, k),
                feet = Mathf.Lerp(a.feet, b.feet, k), tail = Mathf.Lerp(a.tail, b.tail, k),
            };

            public bool Nothing => Mathf.Abs(pitch) + Mathf.Abs(roll) + Mathf.Abs(yaw) + Mathf.Abs(feet) + Mathf.Abs(tail) < 0.3f &&
                                   Mathf.Abs(lift) + Mathf.Abs(back) + Mathf.Abs(squash) < 0.003f;
        }

        // A bone it turns on top of the Animator's own pose, never on top of its own last turn (when the Animator hasn't
        // written it, e.g. culled).
        private struct TurnedBone
        {
            public Transform bone;
            private Quaternion own, shown;
            private bool on;

            public void Turn(Vector3 axis, float degrees)
            {
                if (bone == null) return;
                if (!on || bone.localRotation != shown) own = bone.localRotation;
                bone.localRotation = own;
                bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
                shown = bone.localRotation;
                on = true;
            }

            public void Leave()
            {
                if (on && bone != null && bone.localRotation == shown) bone.localRotation = own;
                on = false;
            }
        }

        private Pose poseNow;
        private bool poseShown, poseBonesFound;
        private Vector3 modelsHomeScale = Vector3.one;
        private TurnedBone footL, footR, tailBone;

        // After the Animator (and after a flier's height): the look of what it's at.
        private void GangLateUpdate()
        {
            if (models == null) return;
            var settings = state != State.Dead ? GangOn : null;
            var want = default(Pose);
            var beat = default(Pose);
            if (settings != null)
            {
                if (flies) DuelPose(settings, ref want, ref beat);
                else SpiderPose(settings, ref want, ref beat);
            }
            poseNow = Pose.Towards(poseNow, want, 1f - Mathf.Exp(-16f * Time.deltaTime));
            var show = poseNow;
            show.pitch += beat.pitch;
            show.roll += beat.roll;
            show.yaw += beat.yaw;
            show.lift += beat.lift;
            show.squash += beat.squash;
            show.feet += beat.feet;
            show.tail += beat.tail;
            if (show.Nothing)
            {
                if (poseShown) StopPose();
                return;
            }
            ShowPose(show, settings);
        }

        private void SpiderPose(AdventureSpidersAndBees settings, ref Pose want, ref Pose beat)
        {
            float t = Time.time - actAt;
            switch (state == State.Gang ? act : Act.None)
            {
                case Act.Wiggle:
                    want.pitch = 5f;
                    beat.yaw = Mathf.Sin(t * 16f) * 9f;
                    beat.roll = Mathf.Sin(t * 16f + 1f) * 4f;
                    break;
                case Act.Recoil:
                    // Back with its front feet up, then down again.
                    float gone = Mathf.Clamp01(t / Mathf.Max(0.05f, stateUntil - actAt));
                    float back = 1f - gone * gone * gone;
                    want.pitch = -26f * back;
                    want.back = 0.09f * back;
                    want.lift = 0.04f * back;
                    want.feet = settings.FeetUp * 0.7f * back;
                    break;
                case Act.Ready:
                    // Its front feet up at the player, trembling: it comes next (Defence).
                    want.pitch = -14f;
                    want.feet = settings.FeetUp * 0.8f;
                    beat.feet = Mathf.Sin(t * 22f) * settings.FeetUp * 0.12f;
                    break;
                case Act.Scuttle:
                    if (actLeft > 0f) want.roll = -10f * Mathf.Sign(Vector3.Dot(actWay, transform.right));
                    break;
                case Act.Tap:
                    beat.feet = Mathf.Abs(Mathf.Sin(t / Mathf.Max(0.05f, settings.TapSeconds) * Mathf.PI * 2f)) * settings.FeetUp * 0.4f;
                    break;
            }
            // The shooter of a pair raises its front feet as it winds up; a fat one (slow to wind up) squashes down instead,
            // deeper and slower.
            if (state == State.WebShot && !webLaunched && gang.shooter == this)
            {
                float up = Mathf.Clamp01((Time.time - webStart) / Mathf.Max(0.1f, webReleaseTime * 0.8f));
                if (IsFat)
                {
                    want.squash = 0.22f * up;
                    want.feet = settings.FeetUp * 0.3f * up;
                }
                else
                {
                    want.pitch = -9f * up;
                    want.feet = settings.FeetUp * 0.6f * up;
                }
            }
            if (feetAt >= 0f && Time.time >= feetAt)
            {
                float k = (Time.time - feetAt) / settings.CopycatSeconds;
                if (k >= 1f) feetAt = -1f;
                else
                {
                    beat.feet += Mathf.Sin(k * Mathf.PI) * settings.FeetUp;
                    beat.pitch -= Mathf.Sin(k * Mathf.PI) * 24f;
                    beat.lift += Mathf.Sin(k * Mathf.PI) * 0.04f;
                }
            }
            if (hopAt >= 0f) beat.lift += Mathf.Sin(Mathf.Clamp01((Time.time - hopAt) / settings.StartleSeconds) * Mathf.PI) * 0.08f;
        }

        // Its model where the brain has it (a flier's height included), leaning about the middle of its body: its NavMesh agent
        // and what it hits with stay where they are.
        private void ShowPose(in Pose pose, AdventureSpidersAndBees settings)
        {
            if (!poseShown) modelsHomeScale = models.localScale;
            poseShown = true;
            float metres = 1f / Mathf.Max(0.01f, transform.lossyScale.y);
            var at = ModelsAt();
            var middle = Vector3.up * (settings == null ? 0.2f : flies ? settings.BeeBodyHeight : settings.SpiderBodyHeight);
            var turn = Quaternion.Euler(pose.pitch, pose.yaw, pose.roll);
            var moved = Vector3.up * (pose.lift * metres) + Vector3.back * (pose.back * metres);
            models.SetLocalPositionAndRotation(at + middle - turn * middle + moved, turn * modelsHomeRotation);
            models.localScale = Vector3.Scale(modelsHomeScale, new Vector3(1f + pose.squash * 0.5f, 1f - pose.squash, 1f + pose.squash * 0.5f));
            FindPoseBones();
            var right = transform.right;
            if (Mathf.Abs(pose.feet) > 0.2f)
            {
                footL.Turn(right, -pose.feet);
                footR.Turn(right, -pose.feet);
            }
            else
            {
                footL.Leave();
                footR.Leave();
            }
            if (Mathf.Abs(pose.tail) > 0.2f) tailBone.Turn(right, pose.tail);
            else tailBone.Leave();
        }

        // Where Show Leap has it.
        private Vector3 ModelsAt() => modelsHome + Vector3.up * ((leapLift + flyLift) / Mathf.Max(0.01f, transform.lossyScale.y) - animationDrop);

        private void FindPoseBones()
        {
            if (poseBonesFound || animator == null) return;
            poseBonesFound = true;
            if (flies)
            {
                tailBone.bone = FindBone(animator.transform, "Butt");
                return;
            }
            // (A spider's front feet are its M legs, from the knee: the F ones are the little pair at its mouth.)
            footL.bone = FindBone(animator.transform, "M_Up_02.L");
            footR.bone = FindBone(animator.transform, "M_Up_02.R");
        }

        // Its model exactly as it was.
        private void StopPose()
        {
            poseNow = default;
            if (!poseShown) return;
            poseShown = false;
            if (models != null)
            {
                models.SetLocalPositionAndRotation(ModelsAt(), modelsHomeRotation);
                models.localScale = modelsHomeScale;
            }
            footL.Leave();
            footR.Leave();
            tailBone.Leave();
        }
    }
}
