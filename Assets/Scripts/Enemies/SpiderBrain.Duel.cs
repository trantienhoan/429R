using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// The Living Room's barrel bees (Adventure Spiders and Bees; user, 2026-12-24, docs/429-Spider-and-Bee.md). In the air: now
    /// and then a bee's turn to shoot is a dive instead, one bee of the group at a time and another one each time. It gets in
    /// place in front of the player, a little to one side, comes down, dips its nose with its back end up (where it stings is
    /// fixed from then on: leaning out of the line dodges it) and darts in. Missed or blocked, it banks off to the side and
    /// hangs in reach for a moment. Nobody shoots poison meanwhile, nor just after. Its kamikaze dive stays as rare as it was,
    /// takes the same place, and is never the group's first. On foot: without its wings it wobbles and stomps, and its
    /// first sting (and one every few seconds) is a short straight step that sticks in the floor if it misses.
    /// Without a group nothing here runs.
    /// </summary>
    public partial class SpiderBrain
    {
        private enum Duel { None, LineUp, Down }

        private Duel duel;
        private float duelAt;
        private int duelSide = 1;
        // Banking off: from where, to where.
        private Vector3 bankFrom, bankTo;
        // Without wings: since when it's been on the floor (-1: still falling), and its angry sting.
        private bool tumbling;
        private float landedAt = -1f;
        private bool stingStep;
        private float nextStingStep;

        private const float DiveGiveUpSeconds = 5f;
        private const float WobbleSeconds = 0.45f, StompAt = 0.5f, StompSeconds = 0.3f;

        /// <summary>It's on the group's dive, on its way down or stinging (for tests).</summary>
        public bool IsDuelDiving => gang != null && gang.diver == this && duel == Duel.Down && !kamikaze;

        // Getting in place for its dive: still up high.
        private bool LiningUp => gang != null && gang.diver == this && duel == Duel.LineUp;

        // ---- The dive: whose, and when ----

        // Another one is diving, or did a moment ago: this shot is off (it doesn't wait up: the next one comes in its own time,
        // so no shots pile up).
        private bool HoldsFire()
        {
            if (GangOn == null || !gang.diveOn && Time.time >= gang.quietUntil) return false;
            nextWeb = Mathf.Max(nextWeb, Time.time + Random.Range(0.8f, 2f));
            return true;
        }

        // Its kamikaze dive takes the group's place too, and the first dive the player sees is an ordinary one.
        private bool MayKamikaze => GangOn == null || (gang.diver == null && gang.dives > 0 && Time.time >= gang.nextDiveAt);

        private void TakeDive()
        {
            if (GangOn == null) return;
            gang.diver = this;
            gang.diveOn = true;
            gang.dives++;
            duel = Duel.None;
        }

        // Its turn to shoot is a dive instead: nobody else is on one, it isn't the one who dived last (unless it's alone), and
        // there's a clear way in from in front of the player. Too Close to shoot, it's a dive or nothing.
        private bool TryStartDive(bool tooClose)
        {
            var settings = GangOn;
            if (settings == null || !IsFlying || gang.diver != null || Time.time < gang.nextDiveAt) return false;
            if (gang.lastDiver == this && gang.AnotherFlies(this)) return false;
            if (!tooClose && gang.dives > 0 && gang.pair != 1 && Random.value >= settings.DiveShare) return false;
            // After a win: every other one from a wider angle (II), and it may change sides first (I).
            diveWide = tactic >= 2 && gang.dives % 2 == 1;
            if (!ClearWayIn(settings, gang.side))
            {
                if (!ClearWayIn(settings, -gang.side))
                {
                    if (tooClose) nextWeb = Time.time + 0.5f;
                    return false;
                }
                gang.side = -gang.side;
            }
            duelSide = gang.side;
            gang.side = -gang.side;
            switchSides = tactic >= 1 && Random.value < 0.6f;
            if (gang.pair == 1)
            {
                gang.pair = 2;
                coordinated = true;
            }
            gang.diver = this;
            gang.diveOn = false;
            duel = Duel.LineUp;
            duelAt = Time.time;
            hasTurn = true;
            turnCounted = false;
            feinting = strikeBack = quickWindUp = calledIn = false;
            nextWeb = Time.time + Random.Range(webCooldown.x, Mathf.Max(webCooldown.x, webCooldown.y)) / Often;
            Enter(State.Chase, 0f);
            Signalled?.Invoke(this, "DiveLineUp");
            return true;
        }

        private Vector3 DiveSpot(AdventureSpidersAndBees settings, float side) =>
            PlayerFloor() + Quaternion.AngleAxis(side * DiveAngle(settings), Vector3.up) * PlayersLook() * settings.DiveFrom;

        private bool ClearWayIn(AdventureSpidersAndBees settings, int side)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(DiveSpot(settings, side), out var spot, 0.5f, filter)) return false;
            var to = PlayerFloor();
            return !NavMesh.Raycast(spot.position, to, out var edge, filter) || FlatDistance(edge.position, to) <= WindUpDistance();
        }

        // Every frame: a dive that can't get there is over.
        private void UpdateDuel(AdventureSpidersAndBees settings)
        {
            if (gang.diver == this && duel == Duel.Down && state == State.Chase && Time.time - duelAt > DiveGiveUpSeconds) GoHigh();
        }

        // Chase, while it gets in place: round the player (never over their head) to its spot in front of them. True: it's
        // still at it.
        private bool DoLineUp()
        {
            if (!LiningUp) return false;
            var settings = GangOn;
            if (settings == null)
            {
                GoHigh();
                return true;
            }
            var floor = PlayerFloor();
            var look = PlayersLook();
            var away = Flat(transform.position - floor);
            float now = Vector3.SignedAngle(look, away, Vector3.up);
            float waited = Time.time - duelAt;
            bool inPlace = Mathf.Abs(Mathf.DeltaAngle(now, duelSide * DiveAngle(settings))) < 14f || waited > 1.5f;
            if (inPlace && Mathf.Abs(now) <= settings.DiveViewAngle && away.magnitude <= settings.DiveFrom + 1f)
            {
                if (SwitchesSides(settings)) return true;
                // One already winding up a shot gets it off first.
                if (!gang.ShotComing(this))
                {
                    duel = Duel.Down;
                    duelAt = Time.time;
                    gang.diveOn = true;
                    gang.dives++;
                    Signalled?.Invoke(this, "Dive");
                    return false;
                }
            }
            else if (waited > settings.LineUpSeconds)
            {
                Signalled?.Invoke(this, "DiveOff");
                GoHigh();
                return true;
            }
            float next = Mathf.MoveTowardsAngle(now, duelSide * DiveAngle(settings), 45f);
            Run(floor + Quaternion.AngleAxis(next, Vector3.up) * look * settings.DiveFrom);
            return true;
        }

        // Its turn is over, whatever ended it (Give Up Turn): the dive is free, after a while.
        private void LeaveDive()
        {
            if (gang.diver != this) return;
            var settings = AdventureSpidersAndBees.Settings;
            gang.diver = null;
            duel = Duel.None;
            if (!gang.diveOn)
            {
                gang.nextDiveAt = Mathf.Max(gang.nextDiveAt, Time.time + 0.4f);
                return;
            }
            gang.diveOn = false;
            gang.lastDiver = this;
            if (CallsSecondDive()) return;
            gang.nextDiveAt = Time.time + (settings != null ? settings.DiveGap / Often : 0f);
            gang.quietUntil = Time.time + (settings != null ? settings.QuietAfterDive : 0f);
            Signalled?.Invoke(this, "DiveOver");
        }

        // ---- The dive: its wind-up, its touch and its miss ----

        private float DiveWindUp(float seconds)
        {
            var settings = IsDuelDiving ? GangOn : null;
            return settings != null ? Mathf.Max(seconds, settings.DiveWindUp) : seconds;
        }

        // Its sting reaches the middle of the player's body as it is now: under their head, no higher than it.
        private bool TouchesBody(Vector3 mouth)
        {
            var settings = GangOn;
            float reach = settings != null ? settings.DiveTouch : 0.25f;
            return FlatDistance(mouth, PlayerFloor()) <= reach && mouth.y - 0.1f <= player.Camera.transform.position.y;
        }

        // Its strike touched nobody. True: it does what comes next itself (banks off; its sting is stuck).
        private bool MissedInDuel()
        {
            var settings = GangOn;
            if (settings == null) return false;
            if (IsDuelDiving) return StartBank(settings, false);
            if (!stingStep) return false;
            stingStep = false;
            StartAct(Act.Stuck, settings.StuckSeconds);
            Play(IdleLook);
            Signalled?.Invoke(this, "StingStuck");
            return true;
        }

        // Its dive was blocked: the same, knocked aside.
        private bool BlockedInDuel()
        {
            var settings = GangOn;
            return settings != null && IsDuelDiving && StartBank(settings, true);
        }

        // Off to one side of the player and away from their head, on its floor (a wall stops it): the side they see best.
        private bool StartBank(AdventureSpidersAndBees settings, bool blocked)
        {
            var floor = PlayerFloor();
            var way = Flat(transform.position - floor);
            way = way.sqrMagnitude > 0.0025f ? way.normalized : -transform.forward;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            float best = float.MinValue;
            bankFrom = bankTo = transform.position;
            for (int side = -1; side <= 1; side += 2)
            {
                var to = floor + Quaternion.AngleAxis(side * settings.BankAngle, Vector3.up) * way * settings.BankDistance;
                if (NavMesh.Raycast(bankFrom, to, out var wall, filter)) to = wall.position + Flat(bankFrom - wall.position).normalized * 0.15f;
                float seen = OffPlayersView(to), room = FlatDistance(to, floor);
                float worth = room - (seen > 60f ? 1f : 0f) - seen * 0.002f;
                if (worth <= best) continue;
                best = worth;
                bankTo = to;
                duelSide = side;
            }
            StartAct(Act.Bank, settings.BankSeconds);
            Play(blocked ? HitLook : RunLook, true);
            Signalled?.Invoke(this, blocked ? "DiveBlocked" : "DiveMissed");
            return true;
        }

        private void DoDuelAct()
        {
            Stop();
            var settings = GangOn;
            switch (act)
            {
                case Act.Bank:
                    Face(PlayerFloor());
                    float k = settings == null ? 1f : Mathf.Clamp01((Time.time - actAt) / settings.BankSeconds);
                    var at = Vector3.Lerp(bankFrom, bankTo, 1f - (1f - k) * (1f - k));
                    agent.Move(Flat(at - transform.position));
                    if (Time.time < stateUntil) return;
                    // (The second of two dives hangs there longer: the player's turn.)
                    StartAct(Act.Hover, (settings != null ? settings.MissedPause : 0f) * (gang.pair == 2 ? 2f : 1f));
                    Play(RunLook);
                    return;
                case Act.Hover:
                    Face(PlayerFloor());
                    if (Time.time < stateUntil) return;
                    GoHigh();
                    return;
                case Act.Stuck:
                    Play(IdleLook);
                    if (Time.time < stateUntil) return;
                    Signalled?.Invoke(this, "StingFree");
                    StartRetreat(retreatDistance * Rest, 0.6f * Rest);
                    return;
                default:
                    OutOfAct();
                    return;
            }
        }

        // ---- Without wings ----

        // Its wings have just come off (Lose Wings gave up its turn, its shot and its dive): it falls, wobbles, stomps, and
        // rests before its first wind-up.
        private void StartTumble()
        {
            var settings = GangOn;
            if (settings == null) return;
            tumbling = true;
            landedAt = -1f;
            nextAttack = Mathf.Max(nextAttack, Time.time + Mathf.Max(wingsOffSeconds, flyLift / 6f + settings.LandingRest));
            nextStingStep = 0f;
        }

        // Do Prepare has picked its attack: on the floor its sting may be the angry one: a short straight step down the line it
        // wound up on, no further than its floor goes nor into the player.
        private void StartStingStep(float distance)
        {
            stingStep = false;
            var settings = GangOn;
            if (settings == null || !flies || !grounded || move == null || move.usedWhen != When.Grounded || Time.time < nextStingStep) return;
            float step = Mathf.Clamp(distance - move.reach * Size() - 0.05f, 0f, settings.StingStep);
            if (agent.Raycast(transform.position + transform.forward * step, out var edge)) step = Mathf.Max(0f, edge.distance - 0.05f);
            stingStep = true;
            nextStingStep = Time.time + settings.StingStepEvery;
            lungeTotal = lungeLeft = step;
            Signalled?.Invoke(this, "StingStep");
        }

        // When its step runs: over Sting Step Seconds, from just before it can touch.
        private void StingStepWindow(ref float from, ref float to)
        {
            from = Mathf.Max(0f, move.hitFrom - 0.05f);
            var settings = AdventureSpidersAndBees.Settings;
            to = from + (settings != null ? settings.StingStepSeconds : 0.18f);
        }

        // ---- How it looks ----

        private void DuelPose(AdventureSpidersAndBees settings, ref Pose want, ref Pose beat)
        {
            float t = Time.time - actAt;
            if (state == State.Gang)
            {
                switch (act)
                {
                    case Act.Bank:
                        want.roll = 32f * duelSide;
                        break;
                    case Act.Hover:
                        want.pitch = 10f;
                        beat.roll = Mathf.Sin(t * 9f) * 12f;
                        break;
                    case Act.Stuck:
                        // Its back end down in the floor, wriggling, its nose up in the air.
                        want.pitch = -30f;
                        want.tail = -28f;
                        beat.yaw = Mathf.Sin(t * 24f) * 10f;
                        beat.roll = Mathf.Sin(t * 24f + 1.3f) * 6f;
                        break;
                }
            }
            else if (LiningUp) beat.roll = Mathf.Sin((Time.time - duelAt) * 14f) * 8f;
            else if (IsDuelDiving && state == State.Prepare)
            {
                want.pitch = 24f;
                want.tail = 42f;
            }
            else if (gang.diveOn && gang.diver != this && state == State.Circle) want.roll = 18f * orbitDirection;
            else if (grounded && state == State.Prepare && Time.time >= nextStingStep)
            {
                want.pitch = 12f;
                want.tail = 40f;
            }
            if (!tumbling) return;
            if (landedAt < 0f)
            {
                want.pitch = 25f;
                if (flyLift > 0.02f) return;
                landedAt = Time.time;
            }
            float since = Time.time - landedAt;
            if (since < WobbleSeconds) beat.roll += Mathf.Sin(since * 24f) * 18f * (1f - since / WobbleSeconds);
            // Two quick stomps.
            float stomp = (since - StompAt) / StompSeconds;
            if (stomp >= 0f && stomp < 1f)
            {
                float up = Mathf.Abs(Mathf.Sin(stomp * Mathf.PI * 2f));
                beat.lift += 0.06f * up;
                beat.squash += 0.12f * (1f - up);
            }
            else if (stomp >= 1f) tumbling = false;
        }
    }
}
