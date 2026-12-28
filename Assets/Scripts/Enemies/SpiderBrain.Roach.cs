using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// The later rooms' cockroaches (Adventure Roaches; user, 2026-12-24, docs/429-Cockroach-Upgrade.md): a roach its
    /// spawner gave a role has that row's health and speed, and low on health it does one trick in its life, in place of
    /// the old running off: a Panic Run (it twitches, then dashes to one side of the player and comes again, with its normal
    /// rest and full warning before it bites), or now and then Play Dead (it tips over onto its back, legs wiggling, and
    /// rolls up again; any real hit ends it, and a killing one just kills it). Without a role nothing here runs.
    /// </summary>
    public partial class SpiderBrain
    {
        private enum TrickPhase { None, Twitch, Dash, Tip, Wiggle, RollUp }

        /// <summary>For tests: the chance to play dead, instead of the settings' (null = the settings').</summary>
        public static float? ForcePlayDeadChance;

        // The one roach playing dead right now (one at a time).
        private static SpiderBrain playingDead;
        private static readonly RaycastHit[] dashHits = new RaycastHit[16];

        // Back on its feet after a hit ends its trick: seconds the turn upright takes.
        private const float UprightSeconds = 0.12f;

        private AdventureRoaches.Row roach;
        private bool hasStarted;
        private TrickPhase trickPhase;
        private float trickPhaseAt;
        private Vector3 dashTo;
        // How far over onto its back its model is (0 upright, 1 on its back), and to which side.
        private float overNow;
        private float overSide = 1f;
        private bool overShown;

        /// <summary>One of the later rooms' roaches (its spawner gave it a role).</summary>
        public bool IsAdventureRoach => roach != null;

        /// <summary>It has done its one trick (or run off, as any bug does once).</summary>
        public bool TrickDone => fled;

        /// <summary>It's on its back, playing dead.</summary>
        public bool IsPlayingDead => state == State.PlayDead;

        /// <summary>It's twitching before its Panic Run, or dashing.</summary>
        public bool IsPanicking => state == State.Panic;

        /// <summary>
        /// Its role in the later rooms (Adventure Roaches), from what spawned it, before its Start: its health and speed come
        /// from the row. False if it's too late, it has one already, or it's the white bug.
        /// </summary>
        public bool TakeAdventureRole(AdventureRoaches.Row row)
        {
            var settings = AdventureRoaches.Settings;
            if (settings == null || row == null || roach != null || anomaly || kind == null) return false;
            if (hasStarted)
            {
                Debug.LogWarning($"[Spider Brain] {name} got its Adventure role after its Start: it stays as its prefab.", this);
                return false;
            }
            roach = row;
            if (!settings.Stats) return true;
            // Its own copy, so nothing shared changes. Start rolls the health and Pace takes the speed, as for any bug.
            kind = CopyOf(kind);
            if (row.health.y > 0) kind.health = row.health;
            if (row.speed > 0f) kind.speed = row.speed;
            return true;
        }

        /// <summary>It won't do a trick any more (a fat roach made of one that had done it).</summary>
        public void SpendTrick() => fled = true;

        // The secret pumpkin's giant with its own health: THE GIANT's extra health never comes on top.
        private bool HasGiantHealth =>
            roach != null && roach.role == AdventureRoaches.Role.Giant && roach.health.y > 0 && AdventureRoaches.Settings != null && AdventureRoaches.Settings.Stats;

        // The settings while it may do a trick at all, else null: a role, a switch on, an ordinary bug after the player.
        private AdventureRoaches Tricks
        {
            get
            {
                if (roach == null || kindName == SizeClass.Boss || rare || rarePending || chaos || anomaly || GoesForObject) return null;
                var settings = AdventureRoaches.Settings;
                if (settings == null) return null;
                return (settings.PanicRun && roach.panics) || (settings.PlayDead && roach.playsDead) ? settings : null;
            }
        }

        private bool IsFrozen => (freezer != null || TryGetComponent(out freezer)) && freezer.FrozenUntil > Time.time;

        // Not yet: it's frozen, in the air or being flung.
        private bool TrickMustWait => Tricks != null && (IsFrozen || leapLift > 0f || flungLeft > 0f);

        // Before its state runs: hurt below the mark between two flinches (fast hits), it does its trick from wherever it's
        // free to; mid wind-up or bite it finishes that first.
        private void UpdateTrick()
        {
            if (roach == null || fled) return;
            if (state != State.Chase && state != State.Circle && state != State.Retreat) return;
            if (Tricks == null || !LowEnoughToFlee || TrickMustWait || health.Value <= 0f) return;
            GiveUpTurn();
            FleeOnce();
        }

        // Its one trick, in place of running off. False: no trick for this one, it runs off as before.
        private bool StartTrick()
        {
            var settings = Tricks;
            if (settings == null) return false;
            if (settings.PlayDead && roach.playsDead && models != null && NobodyPlaysDead() &&
                (PlaysAmbush || Random.value < (ForcePlayDeadChance ?? settings.PlayDeadChance)))
            {
                ambush = PlaysAmbush;
                ambushed |= ambush;
                StartPlayDead();
                return true;
            }
            if (!settings.PanicRun || !roach.panics) return false;
            StartPanic(settings);
            return true;
        }

        // ---- Panic Run ----

        private void StartPanic(AdventureRoaches settings)
        {
            // Boxed in on both sides: it just comes on.
            if (!FindDash(settings, out dashTo))
            {
                TrickOver("PanicNoRoom");
                return;
            }
            GiveUpTurn();
            StopShooting();
            Stop();
            Enter(State.Panic, settings.TwitchSeconds);
            SetPhase(TrickPhase.Twitch);
            Signalled?.Invoke(this, "Panic");
        }

        private void DoPanic()
        {
            var settings = AdventureRoaches.Settings;
            if (settings == null)
            {
                TrickOver("PanicOver");
                return;
            }
            // Frozen: the rest of it waits.
            if (IsFrozen)
            {
                stateUntil += Time.deltaTime;
                return;
            }
            if (trickPhase != TrickPhase.Dash)
            {
                Stop();
                Play(RunLook);
                if (animator != null) animator.speed = legSpeedRange.y;
                if (Time.time < stateUntil) return;
                // The player may have moved meanwhile: the same spot if it still will do, else another.
                if (!CanDashTo(settings, transform.position, dashTo, out dashTo) && !FindDash(settings, out dashTo))
                {
                    TrickOver("PanicNoRoom");
                    return;
                }
                SetPhase(TrickPhase.Dash);
                stateUntil = Time.time + settings.DashSeconds.y;
                // Quick enough to be there in the first of Dash Seconds (a little more than the average: it speeds up and
                // brakes), never faster than Dash Speed.
                float quick = FlatDistance(transform.position, dashTo) / Mathf.Max(0.1f, settings.DashSeconds.x) * 1.3f / Mathf.Max(0.05f, moveSpeedScale);
                GoTo(dashTo, Mathf.Min(RunSpeed * settings.DashSpeed, quick), true);
                Signalled?.Invoke(this, "PanicDash");
                return;
            }
            Play(RunLook);
            SetLegs();
            if (Time.time >= stateUntil || (!agent.pathPending && agent.remainingDistance <= 0.12f)) TrickOver("PanicOver");
        }

        // A spot to one side of it, as the player sees it, and a little further from them: on its own floor with nothing in
        // the way. Either side, straight across first, then more away from the player, then closer by. Six looks at most.
        private bool FindDash(AdventureRoaches settings, out Vector3 spot)
        {
            spot = transform.position;
            if (player == null || player.Camera == null || !agent.isOnNavMesh) return false;
            var from = transform.position;
            var floor = PlayerFloor();
            var outward = from - floor;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.01f) outward = -transform.forward;
            outward.Normalize();
            float side = Random.value < 0.5f ? -1f : 1f;
            var range = settings.DashDistance;
            float full = Random.Range(range.x, range.y);
            for (int i = 0; i < 6; i++)
            {
                float distance = i < 4 ? full : range.x;
                float turn = i == 2 || i == 3 ? 50f : 75f;
                var way = Quaternion.AngleAxis(turn * (i % 2 == 0 ? side : -side), Vector3.up) * outward;
                if (CanDashTo(settings, from, from + way * distance, out spot)) return true;
            }
            return false;
        }

        private bool CanDashTo(AdventureRoaches settings, Vector3 from, Vector3 to, out Vector3 at)
        {
            at = to;
            // Where the player sees it: not further round them than Dash Max Angle, or than it is now.
            var floor = PlayerFloor();
            var look = Vector3.ProjectOnPlane(player.Camera.transform.forward, Vector3.up);
            if (look.sqrMagnitude > 0.01f &&
                Vector3.Angle(look, Flat(to - floor)) > Mathf.Max(settings.DashMaxAngle, Vector3.Angle(look, Flat(from - floor))) + 1f) return false;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(to, out var hit, 0.3f, filter) || Mathf.Abs(hit.position.y - from.y) > 0.3f) return false;
            at = hit.position;
            if (FlatDistance(from, at) < settings.DashDistance.x * 0.85f) return false;
            // A straight walk there on its own NavMesh: no wall, no drop, no hole on the way.
            if (agent.Raycast(at, out _)) return false;
            float size = Size();
            foreach (var other in spiders)
            {
                if (other == null || other == this || other.state == State.Dead) continue;
                if (FlatDistance(other.transform.position, at) < 0.3f * (size + other.Size())) return false;
            }
            // Nor anything solid the NavMesh doesn't know about (furniture, a wall): only things that give way are fine.
            var start = from + Vector3.up * (0.2f * size);
            var run = at + Vector3.up * (0.2f * size) - start;
            int count = Physics.SphereCastNonAlloc(start, 0.12f * size, run.normalized, dashHits, run.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var thing = dashHits[i].collider;
                if (dashHits[i].distance <= 0f || thing.transform.IsChildOf(transform) || IsPlayer(thing)) continue;
                var body = thing.attachedRigidbody;
                if (body != null && (!body.isKinematic || body.TryGetComponent(out NavMeshAgent _))) continue;
                return false;
            }
            return true;
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        // ---- Play Dead ----

        private static bool NobodyPlaysDead() => playingDead == null || !playingDead.isActiveAndEnabled || playingDead.state != State.PlayDead;

        private void StartPlayDead()
        {
            GiveUpTurn();
            StopShooting();
            Stop();
            playingDead = this;
            overSide = Random.value < 0.5f ? -1f : 1f;
            Enter(State.PlayDead, 0f);
            SetPhase(TrickPhase.Tip);
            Play(RunLook);
            Signalled?.Invoke(this, "PlayDead");
        }

        private void DoPlayDead()
        {
            var settings = AdventureRoaches.Settings;
            if (settings == null)
            {
                TrickOver("PlayDeadOver");
                return;
            }
            Stop();
            // Frozen: the rest of it waits.
            if (IsFrozen)
            {
                trickPhaseAt += Time.deltaTime;
                return;
            }
            Play(RunLook);
            if (animator != null) animator.speed = settings.WiggleLegSpeed;
            float t = Time.time - trickPhaseAt;
            switch (trickPhase)
            {
                case TrickPhase.Tip:
                    overNow = Mathf.SmoothStep(0f, 1f, t / settings.TipSeconds);
                    if (t >= settings.TipSeconds) SetPhase(TrickPhase.Wiggle);
                    break;
                case TrickPhase.Wiggle:
                    overNow = 1f;
                    if (t >= settings.WiggleSeconds || (t >= settings.LastOneWiggleSeconds && IsLastOne())) SetPhase(TrickPhase.RollUp);
                    break;
                default:
                    overNow = 1f - Mathf.SmoothStep(0f, 1f, t / settings.RollUpSeconds);
                    if (t < settings.RollUpSeconds) break;
                    bool comes = ambush;
                    TrickOver("PlayDeadOver");
                    if (comes) AmbushOver();
                    break;
            }
        }

        // No other enemy of its kind of brain is up and about.
        private bool IsLastOne()
        {
            foreach (var other in spiders)
            {
                if (other != null && other != this && other.state != State.Dead && !other.anomaly && other.HealthNow > 0f) return false;
            }
            return true;
        }

        // ---- Both ----

        private void SetPhase(TrickPhase phase)
        {
            trickPhase = phase;
            trickPhaseAt = Time.time;
        }

        // Its trick is done: after the player again, with its normal rest before it may bite (and then its full wind-up).
        private void TrickOver(string signal)
        {
            GiveUpTurn();
            nextAttack = Mathf.Max(nextAttack, Time.time + Random.Range(attackCooldown.x, attackCooldown.y) * Recovery);
            lastSeen = Time.time;
            Enter(State.Chase, 0f);
            Signalled?.Invoke(this, signal);
        }

        // A knock-back takes it out of its trick.
        private void KnockedOutOfTrick()
        {
            if (state == State.Panic || state == State.PlayDead) TrickOver("TrickStopped");
        }

        // Whatever ends its trick (Enter, its death, switched off, destroyed): the next one may play dead, and its model turns
        // back upright (Trick Late Update).
        private void LeaveTrick()
        {
            trickPhase = TrickPhase.None;
            ambush = false;
            if (playingDead == this) playingDead = null;
        }

        // Killed on its back: it turns upright as it dies, or at once if it's squashed flat.
        private void DiedInTrick(bool flattened)
        {
            LeaveTrick();
            if (!overShown) return;
            if (flattened || !gameObject.activeInHierarchy) StandUpright();
            else StartCoroutine(TurnUpright());
        }

        private System.Collections.IEnumerator TurnUpright()
        {
            while (overNow > 0f)
            {
                overNow = Mathf.MoveTowards(overNow, 0f, Time.deltaTime / UprightSeconds);
                ShowOver();
                yield return null;
            }
            StandUpright();
        }

        private void StandUpright()
        {
            overNow = 0f;
            if (!overShown) return;
            overShown = false;
            if (models != null) models.SetLocalPositionAndRotation(modelsHome, modelsHomeRotation);
        }

        // After the Animator, only its model: the twitch, or over onto its back about the middle of its body. Its NavMesh
        // agent, its body's colliders and everything that hurts it stay where they are.
        private void TrickLateUpdate()
        {
            if (models == null) return;
            // (Its tell before a planned attack is the same twitch: Defence.)
            bool ready = state == State.Gang && act == Act.Ready;
            if (ready || state == State.Panic && trickPhase == TrickPhase.Twitch)
            {
                var settings = AdventureRoaches.Settings;
                float degrees = settings != null ? settings.TwitchDegrees : 0f;
                overShown = true;
                models.SetLocalPositionAndRotation(modelsHome, Quaternion.AngleAxis(Mathf.Sin((Time.time - (ready ? actAt : trickPhaseAt)) * 75f) * degrees, Vector3.up) * modelsHomeRotation);
                return;
            }
            if (state != State.PlayDead && overNow > 0f) overNow = Mathf.MoveTowards(overNow, 0f, Time.deltaTime / UprightSeconds);
            if (overNow > 0f) ShowOver();
            else StandUpright();
        }

        private void ShowOver()
        {
            var settings = AdventureRoaches.Settings;
            if (models == null || settings == null) return;
            overShown = true;
            float rock = state == State.PlayDead && trickPhase == TrickPhase.Wiggle ? Mathf.Sin((Time.time - trickPhaseAt) * 11f) * settings.RockDegrees : 0f;
            // One that will come at the player twitches hard just before it rolls up (Defence III).
            if (ambush && trickPhase == TrickPhase.Wiggle && Time.time - trickPhaseAt > settings.WiggleSeconds - 0.5f) rock = Mathf.Sin(Time.time * 42f) * Mathf.Max(10f, settings.RockDegrees * 1.8f);
            var turn = Quaternion.AngleAxis((180f * overNow + rock) * overSide, Vector3.forward);
            var middle = Vector3.up * (settings.BodyHeight * 0.5f);
            var at = middle + turn * (modelsHome - middle) + Vector3.up * (settings.TipHop * Mathf.Sin(overNow * Mathf.PI));
            models.SetLocalPositionAndRotation(at, turn * modelsHomeRotation);
        }
    }
}
