using Game.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// The later rooms' cockroaches with a broken back (Roach Wings; user, 2026-12-30,
    /// plan/game/429-Roach-Wings-and-Candy-Power.md): a hit of the player's on its back, two hits anywhere or one heavy one
    /// breaks both lids off (an explosion counts half a hit, a Chain Zap a quarter; user, 2026-12-31), and from then on it never walks again: it springs aside, settles, hops round the player and
    /// dives at them after a clear warning, each dive with its normal bite, then sits a moment where it landed. A hit in
    /// the air drops it to the floor. It stays on its Nav Mesh all the way (only its model and its body's collider go up,
    /// as in a face leap), so no wall, edge or hole lets it through. Without a role (Adventure Roaches), or with Roach Wings
    /// off, nothing here runs.
    /// </summary>
    public partial class SpiderBrain
    {
        private enum Wing { None, Recoil, Flutter, Settle, Wait, Hop, Tell, Dive, Recover, Drop, Flinch }

        // Several hits within this many seconds (a punch and its uppercut, a bottle and its blast) are one.
        private const float SameMoment = 0.1f;
        // A long freeze doesn't hold it in the air: hit there, it falls after this many seconds.
        private const float FrozenFallAfter = 0.12f;
        // Kept off the floor's and the furniture's surface: the ball it feels its way with, at size 1.
        private ObstacleAvoidanceType walkingAvoidance;
        private const float FeelRadius = 0.15f, FeelHeight = 0.2f;

        private RoachWings shellLook;
        private bool shellBroken, winging;
        private int shellStroke;
        // How far it's broken, in direct hits, and the share the latest one counted.
        private float shellWear, shellShare;
        private float shellHitAt = -1f;
        private Object shellHitBy;
        private Wing wing;
        private float wingAt, wingUntil, dropAt;
        private Vector3 hopFrom, hopTo, diveAt;
        private float hopSeconds, hopApex;
        private float hopSide = 1f;
        private bool hoppedLast;
        private int wingBlocked;
        private float nearestYet, nearerAt, nextRescue;
        private NavMeshPath wingPath;
        private Vector3 wingTilt;
        private bool wingTilted;

        /// <summary>Its lids have come off.</summary>
        public bool ShellBroken => shellBroken;

        /// <summary>How far its shell is worn, in direct hits (for tests): it breaks at Roach Wings' Hits.</summary>
        public float ShellWear => shellWear;

        /// <summary>It lives on its wings now: it hops and dives, never walks.</summary>
        public bool OnWings => winging;

        /// <summary>What its wings are doing (for tests), and how high it is, in metres.</summary>
        public string WingAct => wing.ToString();
        public float HeightNow => leapLift + flyLift;

        /// <summary>The last part of its flight it can be merged out of (Can Merge): sitting on the floor.</summary>
        private bool SitsOnWings => winging && leapLift <= 0.001f && wing is Wing.Settle or Wing.Wait or Wing.Recover;

        // The settings while its back can break, else null.
        private RoachWingSettings Shells
        {
            get
            {
                if (roach == null || anomaly || GoesForObject) return null;
                var set = RoachWingSettings.Instance;
                if (set == null || !set.on) return null;
                bool isSpecial = rare || rarePending || chaos || chaosPending || (kindName == SizeClass.Boss && roach.role != AdventureRoaches.Role.Giant);
                if (isSpecial && !set.special) return null;
                return set.For(roach.role) && RoachWings.Fits(set, transform) ? set : null;
            }
        }

        // ---- The hits that break it ----

        // A hit that hurt it. True: it's dealt with here (it's on its wings, or has just taken to them).
        // On Its Back: where it landed, looked at before anything moved it (Hit Its Back).
        private bool HitShell(EnemyHitDamage enemy, HitResult hit, bool onItsBack)
        {
            if (winging)
            {
                HitOnWings();
                return true;
            }
            if (shellBroken || hit.Damage <= 0f || !enemy.LastHitByPlayer || (enemy.LastHitSecondary && !enemy.LastHitZap)) return false;
            var set = Shells;
            if (set == null || !BreaksShell(set, enemy, hit, onItsBack)) return false;
            BreakShell(set, enemy);
            // Dead of it: only its shell flies.
            if (IsDying() || !CanTakeOff()) return false;
            TakeOff(set);
            return true;
        }

        private bool HitItsBack(EnemyHitDamage enemy)
        {
            var set = RoachWingSettings.Instance;
            return set != null && !shellBroken && enemy.LastHitPoint.HasValue && ShellShare(set, enemy) >= 1f && IsOnItsBack(set, enemy.LastHitPoint.Value);
        }

        // What this hit does to its shell, against one of a hand, a weapon, a thrown thing, a shot or the beam (user,
        // 2026-12-31): the player's explosions half of it, a Chain Zap a quarter.
        private static float ShellShare(RoachWingSettings set, EnemyHitDamage enemy) =>
            enemy.LastHitZap ? set.zapShare : enemy.LastHitSource == EnemyHitDamage.HitSource.Blast ? set.blastShare : 1f;

        private bool BreaksShell(RoachWingSettings set, EnemyHitDamage enemy, HitResult hit, bool onItsBack)
        {
            float share = ShellShare(set, enemy);
            if (share <= 0f) return false;
            // The same punch, swing, thrown thing or beam counts once.
            int stroke = enemy.LastHitSource switch
            {
                EnemyHitDamage.HitSource.Fist => Fist.StrokeOf(enemy.LastHitBody),
                EnemyHitDamage.HitSource.FairyBeam => -FairyBeam.Shots,
                _ => 0,
            };
            bool noBody = enemy.LastHitSource is EnemyHitDamage.HitSource.Blast or EnemyHitDamage.HitSource.FairyBeam;
            Object by = noBody ? null : enemy.LastHitBody;
            float since = Time.time - shellHitAt;
            bool same = shellHitAt >= 0f && (since < SameMoment || (stroke != 0 ? stroke == shellStroke : by != null && by == shellHitBy && since < set.sameStroke));
            // Of several at one moment only the strongest counts (a bottle that hits it and then blows up: one hit).
            if (!same) shellShare = 0f;
            if (share > shellShare)
            {
                shellWear += share - shellShare;
                shellShare = share;
            }
            shellHitAt = Time.time;
            shellHitBy = by;
            shellStroke = stroke;
            return onItsBack || shellWear >= set.hits - 0.001f || hit.Damage * share >= set.heavyShare * startHealth - 0.001f;
        }

        // The point in its model's own space, as it stands now (up in a leap, over on its back), at size 1.
        private bool IsOnItsBack(RoachWingSettings set, Vector3 point)
        {
            var at = point;
            if (models != null && models.parent != null)
            {
                var local = Quaternion.Inverse(models.localRotation) * (models.parent.InverseTransformPoint(point) - models.localPosition);
                at = models.parent.TransformPoint(modelsHome + modelsHomeRotation * local);
            }
            at = transform.InverseTransformPoint(at) - set.backCentre;
            return Mathf.Abs(at.x) <= set.backSize.x * 0.5f && Mathf.Abs(at.y) <= set.backSize.y * 0.5f && Mathf.Abs(at.z) <= set.backSize.z * 0.5f;
        }

        private void BreakShell(RoachWingSettings set, EnemyHitDamage enemy)
        {
            shellBroken = true;
            var from = player != null && player.Camera != null ? player.Camera.transform.position : enemy.LastHitPoint ?? transform.position - transform.forward;
            var away = Flat(transform.position - from);
            away = away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward;
            if (shellLook == null && !TryGetComponent(out shellLook)) shellLook = gameObject.AddComponent<RoachWings>();
            shellLook.Break(set, transform, away);
            if (set.crack.Length > 0)
                Game.Bonus.TrialSound.Play(set.crack[Random.Range(0, set.crack.Length)], enemy.BodyCenter, set.crackVolume,
                    Random.Range(set.crackPitch.x, set.crackPitch.y));
            Signalled?.Invoke(this, "ShellBroken");
        }

        // Not yet: in the air, on a face, climbing out, playing dead or in something nothing may stop.
        private bool CanTakeOff() =>
            enabled && player != null && player.Camera != null && agent.enabled && agent.isOnNavMesh && leapLift <= 0.01f && flungLeft <= 0f &&
            !molting && !Unstoppable && !(state is State.Appear or State.Cling or State.PlayDead or State.Special or State.Hide or State.WingsOff or State.Dead);

        // ---- On its wings ----

        private void TakeOff(RoachWingSettings set)
        {
            winging = true;
            // (Sitting there, the others' crowd doesn't nudge it along: they walk round it.)
            walkingAvoidance = agent.obstacleAvoidanceType;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            GiveUpTurn();
            StopShooting();
            weakFlinching = missFlying = false;
            pendingPush = Vector2.zero;
            passLeft = 0f;
            Enter(State.Winged, 0f);
            KeepOffLegs();
            nextFlinch = Time.time + flinchCooldown;
            nextAttack = Mathf.Max(nextAttack, Time.time + Random.Range(attackCooldown.x, attackCooldown.y) * Recovery);
            lastSeen = nearerAt = Time.time;
            nearestYet = float.MaxValue;
            wingBlocked = 0;
            hoppedLast = false;
            Play(HitLook, true);
            SetWing(Wing.Recoil, Random.Range(set.recoil.x, set.recoil.y));
            Signalled?.Invoke(this, "TakesOff");
        }

        // Its legs are done for this life: nothing walks it on.
        private void KeepOffLegs()
        {
            if (!agent.isOnNavMesh) return;
            Stop();
            if (agent.hasPath) agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        private void SetWing(Wing next, float seconds)
        {
            wing = next;
            wingAt = Time.time;
            wingUntil = Time.time + seconds;
        }

        // Its whole brain once its back is broken, in place of everything else. False: not yet, it lies or falls first.
        private bool UpdateWings()
        {
            var set = RoachWingSettings.Instance;
            if (!winging)
            {
                if (set == null || !CanTakeOff() || IsFrozen) return false;
                TakeOff(set);
            }
            if (!agent.isStopped || agent.hasPath) KeepOffLegs();
            // Frozen: the rest of it waits, wings and all (hit in the air it only stops a moment, then falls).
            bool frozen = IsFrozen;
            shellLook.Held = frozen;
            if (frozen && !(wing == Wing.Drop && Time.time - dropAt > FrozenFallAfter))
            {
                wingAt += Time.deltaTime;
                wingUntil += Time.deltaTime;
                return true;
            }
            bool over = Time.time >= wingUntil;
            switch (wing)
            {
                case Wing.Recoil:
                    // A twitch, then they spring open.
                    shellLook.Show(Time.time - wingAt < 0.07f ? 0.25f : 1f, set.tellBeat);
                    if (over && !Spring(set)) UpAndDown(set);
                    break;
                case Wing.Flutter:
                case Wing.Hop:
                    shellLook.Show(1f, set.airBeat);
                    Face(PlayerFloor());
                    if (!Fly()) break;
                    if (wing == Wing.Flutter) Sit(Wing.Settle, set.settle);
                    else Sit(Wing.Wait, hoppedLast ? set.wait : set.wait * 0.35f);
                    break;
                case Wing.Settle:
                case Wing.Wait:
                case Wing.Recover:
                    shellLook.Show(1f, set.floorBeat);
                    if (wing != Wing.Recover) Face(PlayerFloor());
                    if (over) NextMove(set);
                    break;
                case Wing.Tell:
                    shellLook.Show(1f, set.tellBeat);
                    Face(diveAt);
                    if (over) Launch(set);
                    break;
                case Wing.Dive:
                    shellLook.Show(1f, set.airBeat);
                    Dive(set);
                    break;
                case Wing.Drop:
                    shellLook.Show(0.8f, set.floorBeat);
                    leapFallSpeed += 9.81f * Time.deltaTime;
                    leapLift = Mathf.Max(0f, leapLift - leapFallSpeed * Time.deltaTime);
                    if (leapLift <= 0f) Sit(Wing.Recover, set.recovery);
                    break;
                case Wing.Flinch:
                    shellLook.Show(0.8f, set.floorBeat);
                    if (over) NextMove(set);
                    break;
                default:
                    SetWing(Wing.Wait, 0f);
                    break;
            }
            return true;
        }

        private void Sit(Wing how, Vector2 seconds)
        {
            leapLift = leapFallSpeed = 0f;
            Play(IdleLook);
            SetWing(how, Random.Range(seconds.x, seconds.y));
        }

        // What next: a scared hop aside (once, low on health, in place of its Panic Run), its dive when it may, else a hop
        // closer, round them or away.
        private void NextMove(RoachWingSettings set)
        {
            float distance = PlayerDistance();
            if (distance < nearestYet - 0.3f || distance < set.dive.y + 1f)
            {
                nearestYet = distance;
                nearerAt = Time.time;
            }
            if (LowEnoughToFlee)
            {
                fled = true;
                if (HopAside(set, 80f, set.hop))
                {
                    hoppedLast = true;
                    Signalled?.Invoke(this, "PanicHop");
                    return;
                }
            }
            var bite = WingBite();
            float reach = bite != null ? bite.reach * Size() + 0.05f : 0f;
            float travel = distance - reach;
            // (A hop between two dives, unless there's no room for one.)
            bool may = bite != null && Time.time >= nextAttack && (hoppedLast || wingBlocked > 0) && travel <= set.dive.y && Divers() < set.divers && CanSeePlayer();
            if (may && travel < set.dive.x && wingBlocked == 0 && HopAway(set, set.dive.x - travel))
            {
                hoppedLast = true;
                return;
            }
            if (may && FindDive(bite, out _, out _) && TryTakeTurn())
            {
                StartTell(set);
                return;
            }
            // (The next hop is a short stop away while it's still coming closer, a longer one round them.)
            bool far = travel > set.dive.y;
            hoppedLast = !far;
            if (far ? HopCloser(set, travel) : HopAside(set, travel < set.dive.x ? 40f : 85f, set.hop)) return;
            hoppedLast = true;
            UpAndDown(set);
        }

        // ---- Hops ----

        // Out of the way of the hit, aslant.
        private bool Spring(RoachWingSettings set)
        {
            if (!FindHop(set, Outward(), 45f, set.flutter, set.flutter.x * 0.6f, out var to, out float apex)) return false;
            StartHop(Wing.Flutter, to, apex, Random.Range(set.flutterSeconds.x, set.flutterSeconds.y));
            return true;
        }

        private bool HopAside(RoachWingSettings set, float turn, Vector2 far)
        {
            if (!FindHop(set, Outward(), turn, far, far.x * 0.5f, out var to, out float apex)) return false;
            StartHop(Wing.Hop, to, apex, HopSeconds(set, to));
            return true;
        }

        private bool HopAway(RoachWingSettings set, float gap)
        {
            var far = new Vector2(Mathf.Clamp(gap, 0.5f, set.hop.y), Mathf.Clamp(gap + 0.3f, 0.6f, set.hop.y));
            return HopAside(set, 30f, far);
        }

        // Towards the player, zigzag; where something stands in between, along the way its legs would have gone.
        private bool HopCloser(RoachWingSettings set, float travel)
        {
            float most = Mathf.Clamp(travel - set.dive.x, set.hop.x * 0.6f, set.hop.y);
            var far = new Vector2(Mathf.Min(set.hop.x, most), most);
            if (FindHop(set, -Outward(), 25f, far, far.x * 0.5f, out var to, out float apex))
            {
                StartHop(Wing.Hop, to, apex, HopSeconds(set, to));
                return true;
            }
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(PlayerFloor(), out var goal, 1.5f, filter)) return false;
            wingPath ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(transform.position, goal.position, filter, wingPath) || wingPath.corners.Length < 2) return false;
            var corner = wingPath.corners[1];
            var way = Flat(corner - transform.position);
            float along = Mathf.Min(way.magnitude, set.hop.y);
            if (along < 0.05f) return false;
            apex = Random.Range(set.hopApex.x, set.hopApex.y);
            if (!CanFlyTo(set, transform.position + way.normalized * along, Mathf.Min(0.25f, along * 0.9f), false, true, ref apex, out to)) return false;
            StartHop(Wing.Hop, to, apex, HopSeconds(set, to));
            return true;
        }

        // Boxed in: up and down on the spot, then it looks again.
        private void UpAndDown(RoachWingSettings set)
        {
            wingBlocked++;
            // Cut off from the player for good: back onto floor it can get to them from, as any bug that's stuck.
            if (Time.time - nearerAt > 8f && Time.time >= nextRescue)
            {
                nextRescue = Time.time + 6f;
                nearerAt = Time.time;
                nearestYet = float.MaxValue;
                Unstick(false);
                KeepOffLegs();
                return;
            }
            float apex = UnderTheLid(transform.position, set.hopApex.x * (wingBlocked % 2 == 0 ? 0.6f : 1f), Size());
            StartHop(Wing.Hop, transform.position, apex, 0.42f);
        }

        private void StartHop(Wing how, Vector3 to, float apex, float seconds)
        {
            hopFrom = transform.position;
            hopTo = to;
            hopApex = apex;
            hopSeconds = Mathf.Max(0.2f, seconds);
            if (FlatDistance(hopFrom, to) > 0.2f) wingBlocked = 0;
            hopSide = -hopSide;
            // Its body leans into the way it goes, as it sees it.
            var way = transform.InverseTransformDirection(Flat(to - hopFrom).normalized);
            string side = way.x > 0.35f ? "dodge_right" : way.x < -0.35f ? "dodge_left" : AlertLook;
            Play(HasAnimationQuiet(side) ? side : AlertLook, true);
            SetWing(how, hopSeconds);
        }

        // One step of the hop or dive running now; true when it's down.
        private bool Fly()
        {
            float s = Mathf.Clamp01((Time.time - wingAt) / hopSeconds);
            var step = Vector3.Lerp(hopFrom, hopTo, s) - transform.position;
            step.y = 0f;
            agent.Move(step);
            leapLift = 4f * hopApex * s * (1f - s);
            leapFallSpeed = 0f;
            return s >= 1f;
        }

        private float HopSeconds(RoachWingSettings set, Vector3 to) =>
            Mathf.Clamp(FlatDistance(transform.position, to) / Mathf.Max(0.1f, set.hopSpeed), 0.32f, 0.7f);

        private Vector3 Outward()
        {
            var out_ = Flat(transform.position - PlayerFloor());
            return out_.sqrMagnitude > 0.0001f ? out_.normalized : -transform.forward;
        }

        // A landing spot that way: turned by Turn to one side then the other, a bit more and a bit less, then closer by.
        private bool FindHop(RoachWingSettings set, Vector3 way, float turn, Vector2 far, float shortest, out Vector3 to, out float apex)
        {
            to = transform.position;
            float high = Random.Range(set.hopApex.x, set.hopApex.y);
            if (roach.role == AdventureRoaches.Role.Fat) high *= set.fatApex;
            apex = high;
            float full = Random.Range(far.x, far.y);
            for (int i = 0; i < 8; i++)
            {
                float angle = turn + (i >= 6 ? -20f : i % 4 >= 2 ? 30f : 0f);
                var there = Quaternion.AngleAxis(angle * (i % 2 == 0 ? hopSide : -hopSide), Vector3.up) * way;
                float distance = i < 4 ? full : Mathf.Lerp(shortest, far.x, 0.4f);
                apex = high;
                if (CanFlyTo(set, transform.position + there * distance, shortest, false, false, ref apex, out to)) return true;
            }
            return false;
        }

        // Down there on its own floor, reached in a straight line, with room for its arc (lower if there's little above).
        private bool CanFlyTo(RoachWingSettings set, Vector3 to, float shortest, bool dives, bool anySide, ref float apex, out Vector3 at)
        {
            at = to;
            var from = transform.position;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(to, out var hit, dives ? 0.6f : 0.3f, filter) || Mathf.Abs(hit.position.y - from.y) > 0.3f) return false;
            at = hit.position;
            if (FlatDistance(from, at) < shortest) return false;
            if (!dives)
            {
                var floor = PlayerFloor();
                // Not onto the player, nor past them.
                float clear = Mathf.Min(set.clearOfPlayer, FlatDistance(from, floor)) - 0.02f;
                if (FlatDistance(at, floor) < clear || GapOnTheWay(from, at, floor) < Mathf.Min(0.55f, clear)) return false;
                // Where they can see it, not round behind them.
                var look = Flat(player.Camera.transform.forward);
                if (!anySide && look.sqrMagnitude > 0.01f &&
                    Vector3.Angle(look, Flat(at - floor)) > Mathf.Max(set.mostAngle, Vector3.Angle(look, Flat(from - floor))) + 1f) return false;
            }
            if (agent.Raycast(at, out _)) return false;
            float size = Size();
            foreach (var other in spiders)
            {
                if (other == null || other == this || other.state == State.Dead) continue;
                var there = other.winging && other.wing is Wing.Hop or Wing.Flutter or Wing.Dive ? other.hopTo : other.transform.position;
                if (FlatDistance(there, at) < 0.3f * (size + other.Size())) return false;
            }
            // Boxed in twice: anywhere its legs could have gone will do, as high as there's room.
            if (wingBlocked >= 2)
            {
                apex = UnderTheLid((from + at) * 0.5f, UnderTheLid(at, UnderTheLid(from, apex, size), size), size);
                return true;
            }
            for (int i = 0; i < 3; i++, apex *= 0.5f)
            {
                if (ArcIsClear(from, at, apex, size)) return true;
            }
            return false;
        }

        private static float GapOnTheWay(Vector3 a, Vector3 b, Vector3 p)
        {
            var way = Flat(b - a);
            float along = way.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(Flat(p - a), way) / way.sqrMagnitude) : 0f;
            return Flat(p - a - way * along).magnitude;
        }

        // So high with nothing over its head there, else lower.
        private float UnderTheLid(Vector3 at, float apex, float size)
        {
            var middle = at + Vector3.up * (FeelHeight * size);
            for (int i = 0; i < 4 && apex > 0.04f; i++, apex *= 0.5f)
            {
                if (!SomethingSolid(middle, middle + Vector3.up * (apex + 0.15f * size), FeelRadius * size)) return apex;
            }
            return 0.04f;
        }

        private bool ArcIsClear(Vector3 from, Vector3 to, float apex, float size)
        {
            var last = from + Vector3.up * (FeelHeight * size);
            for (int i = 1; i <= 4; i++)
            {
                float s = i * 0.25f;
                var next = Vector3.Lerp(from, to, s) + Vector3.up * (FeelHeight * size + 4f * apex * s * (1f - s));
                if (SomethingSolid(last, next, FeelRadius * size)) return false;
                if (i == 2 && SomethingSolid(next, next + Vector3.up * (0.25f * size), FeelRadius * size)) return false;
                last = next;
            }
            return true;
        }

        // A wall, furniture or the ceiling between the two (only things that give way are fine, as for its dash).
        private bool SomethingSolid(Vector3 a, Vector3 b, float radius)
        {
            var way = b - a;
            int count = Physics.SphereCastNonAlloc(a, radius, way.normalized, dashHits, way.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var thing = dashHits[i].collider;
                if (dashHits[i].distance <= 0f || thing.transform.IsChildOf(transform) || IsPlayer(thing)) continue;
                var body = thing.attachedRigidbody;
                if (body != null && (!body.isKinematic || body.TryGetComponent(out NavMeshAgent _))) continue;
                return true;
            }
            return false;
        }

        // ---- Its dive ----

        // Its ordinary bite: never a face leap (no clinging any more).
        private AttackMove WingBite()
        {
            foreach (var attack in attacks)
            {
                if (attack != null && attack.weight > 0f && !attack.leapToFace && !attack.unstoppable && UsedByMe(attack)) return attack;
            }
            return null;
        }

        // Winding up or diving right now, all of them together.
        private static int Divers()
        {
            int count = 0;
            foreach (var bug in spiders) if (bug != null && bug.winging && bug.wing is Wing.Tell or Wing.Dive) count++;
            return count;
        }

        // Down with its mouth on the spot it goes for; from close by only a warned bite with hardly a hop.
        private bool FindDive(AttackMove bite, out Vector3 to, out float apex)
        {
            var set = RoachWingSettings.Instance;
            var target = wing == Wing.Tell ? diveAt : PlayerFloor();
            var way = Flat(target - transform.position);
            float travel = Mathf.Clamp(way.magnitude - bite.reach * Size() - 0.05f, 0f, set.dive.y);
            apex = Mathf.Lerp(set.apex.x, set.apex.y, Mathf.InverseLerp(set.dive.x, set.dive.y, travel));
            if (travel < set.dive.x) apex *= Mathf.Lerp(0.3f, 1f, travel / set.dive.x);
            if (roach.role == AdventureRoaches.Role.Fat) apex *= set.fatApex;
            to = transform.position;
            if (travel < 0.15f) return true;
            return CanFlyTo(set, transform.position + way.normalized * travel, 0f, true, true, ref apex, out to);
        }

        private void StartTell(RoachWingSettings set)
        {
            diveAt = PlayerFloor();
            // (Never a shorter warning than the same bite gave on foot.)
            SetWing(Wing.Tell, Mathf.Max(set.tell, prepareSeconds * kind.windUp * RareWindUp()));
            Play(AlertLook, true);
            SendToOwnFsms("Prepare");
            WarnIfUnseen();
        }

        private void Launch(RoachWingSettings set)
        {
            move = WingBite();
            if (move == null || !FindDive(move, out var to, out float apex))
            {
                GiveUpTurn();
                SetWing(Wing.Wait, 0.2f);
                return;
            }
            float travel = FlatDistance(transform.position, to);
            StartHop(Wing.Dive, to, apex, Mathf.Lerp(set.diveSeconds.x, set.diveSeconds.y, Mathf.InverseLerp(set.dive.x, set.dive.y, travel)));
            attackStart = Time.time;
            attackResolved = false;
            pendingPush = Vector2.zero;
            Play(move.animation, true);
            if (move.sound != null) PlayOne(move.sound);
            SendToOwnFsms("Attack");
        }

        private void Dive(RoachWingSettings set)
        {
            bool down = Fly();
            float s = (Time.time - wingAt) / hopSeconds;
            if (!attackResolved && s >= set.biteWindow.x && s <= set.biteWindow.y + 0.02f)
            {
                TryBite();
                // (Blocked: it has dropped already.)
                if (wing != Wing.Dive) return;
            }
            if (!down) return;
            if (!attackResolved)
            {
                attackResolved = true;
                SendToOwnFsms("Missed");
            }
            DiveOver();
            Sit(Wing.Recover, set.recovery);
        }

        private void DiveOver()
        {
            AttackOver();
            GiveUpTurn();
            nextAttack = Time.time + RestAfterAttack();
            hoppedLast = false;
        }

        // A weapon, fist or shield in the way of its dive (Bite Blocked): it drops where it is.
        private void WingBlocked()
        {
            DiveOver();
            Fall();
        }

        // ---- What stops it ----

        private void Fall()
        {
            if (wing != Wing.Drop) dropAt = Time.time;
            leapFallSpeed = 0f;
            SetWing(Wing.Drop, 0f);
        }

        // Hit in the air it always drops, and sits a moment; on the floor it flinches as a walking one does.
        private void HitOnWings()
        {
            if (wing == Wing.Recoil) return;
            bool up = leapLift > 0.02f;
            if (up ? wing == Wing.Drop : Time.time < nextFlinch) return;
            if (!TryStun(flinchSeconds)) return;
            nextFlinch = Time.time + flinchCooldown;
            GiveUpTurn();
            hoppedLast = false;
            if (up) Fall();
            else SetWing(Wing.Flinch, Mathf.Min(flinchSeconds, StunLeft));
            Play(HitLook, true);
            SendToOwnFsms("Flinch");
            if (up) Signalled?.Invoke(this, "Swatted");
        }

        // While a knock-back slides it along (it falls as it slides).
        private void KnockedOnWings()
        {
            if (shellLook != null) shellLook.Held = IsFrozen;
            if (wing == Wing.Recoil)
            {
                // (The push that broke it is over with its recoil: no long stand after it. Frozen, both wait.)
                if (IsFrozen)
                {
                    wingAt += Time.deltaTime;
                    wingUntil += Time.deltaTime;
                }
                else knockback.FitWithin(wingUntil);
                return;
            }
            GiveUpTurn();
            hoppedLast = false;
            if (wing != Wing.Drop && wing != Wing.Flinch) Play(HitLook, true);
            if (leapLift > 0f)
            {
                if (wing != Wing.Drop) dropAt = Time.time;
                wing = Wing.Drop;
            }
            else SetWing(Wing.Flinch, 0.05f);
        }

        // Something of the walking brain wants it in one of its states: it stays on its wings.
        private void StayOnWings()
        {
            if (wing is Wing.Flutter or Wing.Hop or Wing.Dive or Wing.Drop or Wing.Recoil) return;
            GiveUpTurn();
            SetWing(Wing.Wait, 0.3f);
        }

        // Switched off (merging, a stage clean-up): it comes down first; its lids stay off.
        private void WingsOnDisable()
        {
            if (!winging) return;
            wing = leapLift > 0f ? Wing.Drop : Wing.Wait;
            wingUntil = 0f;
            if (shellLook == null) return;
            shellLook.Held = false;
            var set = RoachWingSettings.Instance;
            if (set != null) shellLook.Show(1f, set.airBeat);
        }

        // Used again with all its health (a pool): a new life has a whole back.
        private void WingsOnEnable()
        {
            if (!shellBroken || health == null || health.Value < startHealth) return;
            LevelOut();
            if (winging) agent.obstacleAvoidanceType = walkingAvoidance;
            shellBroken = winging = false;
            shellStroke = 0;
            shellWear = shellShare = 0f;
            shellHitAt = -1f;
            shellHitBy = null;
            wing = Wing.None;
            leapLift = leapFallSpeed = 0f;
            if (shellLook != null) shellLook.PutBack();
            if (loopSource != null)
            {
                loopSource.Stop();
                loopSource.clip = null;
            }
            if (state == State.Winged) Enter(State.Idle, 0.5f);
        }

        private void WingsDied()
        {
            if (!shellBroken) return;
            LevelOut();
            wing = Wing.None;
            if (shellLook == null) return;
            shellLook.Held = false;
            shellLook.Show(winging ? 0.75f : 0f, Vector2.zero);
        }

        // ---- How it sounds and leans ----

        // Its wings' part of the loop sound: loud in the air, a little as they flare.
        private float WingVolume(float full) => state == State.Dead ? 0f : wing switch
        {
            Wing.Flutter or Wing.Hop or Wing.Dive => full,
            Wing.Tell => full * 0.6f,
            Wing.Recoil => full * 0.8f,
            _ => 0f,
        };

        // After Show Leap has put its model at its height: nose up as it rises, down as it dives, leaning into a side hop,
        // crouched on the floor.
        private void WingsLateUpdate()
        {
            if (models == null || !winging || overShown) return;
            // (X pitch and Z roll in degrees, Y how deep it crouches in metres at size 1.)
            var want = Vector3.zero;
            float s = hopSeconds > 0f ? Mathf.Clamp01((Time.time - wingAt) / hopSeconds) : 0f;
            switch (wing)
            {
                case Wing.Hop:
                case Wing.Flutter:
                    float side = transform.InverseTransformDirection(Flat(hopTo - hopFrom).normalized).x;
                    want = new Vector3(Mathf.Lerp(-12f, 6f, s), 0f, -16f * side * Mathf.Sin(s * Mathf.PI));
                    break;
                case Wing.Dive: want = new Vector3(Mathf.Lerp(-22f, 26f, s), 0f, 0f); break;
                case Wing.Tell: want = new Vector3(-9f, 0.035f, 0f); break;
                case Wing.Wait: want = new Vector3(0f, 0.015f, 0f); break;
                case Wing.Drop: want = new Vector3(14f, 0f, 0f); break;
            }
            if (!IsFrozen) wingTilt = Vector3.Lerp(wingTilt, want, 1f - Mathf.Exp(-14f * Time.deltaTime));
            wingTilted = true;
            float local = (leapLift + flyLift) / Mathf.Max(0.01f, transform.lossyScale.y);
            models.SetLocalPositionAndRotation(modelsHome + Vector3.up * (local - wingTilt.y),
                Quaternion.Euler(wingTilt.x, 0f, wingTilt.z) * modelsHomeRotation);
        }

        private void LevelOut()
        {
            wingTilt = Vector3.zero;
            if (!wingTilted || models == null) return;
            wingTilted = false;
            float local = (leapLift + flyLift) / Mathf.Max(0.01f, transform.lossyScale.y);
            models.SetLocalPositionAndRotation(modelsHome + Vector3.up * local, modelsHomeRotation);
        }

#if UNITY_EDITOR
        // The box on its back a hit breaks it by.
        private void DrawBack()
        {
            var set = Resources.Load<RoachWingSettings>(RoachWingSettings.ResourceName);
            if (set == null || !set.on || !RoachWings.Fits(set, transform)) return;
            var was = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireCube(set.backCentre, set.backSize);
            Gizmos.matrix = was;
        }
#endif
    }
}
