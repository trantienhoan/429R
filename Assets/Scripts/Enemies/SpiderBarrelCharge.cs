using System;
using Game.Combat;
using Game.Rooms;
using Game.Weapons;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Set = Game.Adventure.AdventureSettings.SpiderBarrels;

namespace Game.Enemies
{
    /// <summary>
    /// One ordinary barrel while it's a spider barrel (plan/game/429-Spider-Barrels.md, 2026-12-26). Put on that one barrel
    /// by Spider Barrel Director, never on the prefab. Tell: two knocks, eyes, eight legs, it stands up and turns to the
    /// player, then its heading is fixed. Rush: straight, moved by nothing but this (kinematic, a box swept ahead of it each
    /// physics step). The first thing in its way breaks it: a wall, a bug, a fist, a weapon, a shield, a thrown thing or the
    /// player, whom it hurts like one light bug bite. A miss trips and breaks where it stops. It breaks once, the barrel's own
    /// way (its Health FSM), and tells the director, which makes the spider. Called off, everything it changed is put back.
    /// </summary>
    [DisallowMultipleComponent]
    public class SpiderBarrelCharge : MonoBehaviour
    {
        public enum Phase { Dormant, Tell, Rush, Fold, Broken, Over }
        public enum Cause { None, Player, Blocked, Struck, Bug, Wall, Ledge, Miss, WaveOver }

        // The barrel is round and the box isn't: a little narrower than the barrel's half width, and its foot off the floor.
        private const float BoxShare = 0.9f, FootGap = 0.05f, Skin = 0.02f, FloorSlack = 0.14f, FoldSeconds = 0.25f, TurnSpeed = 460f, SmallHalf = 0.36f, LightMass = 400f, FeatherMass = 60f;

        private static readonly RaycastHit[] ahead = new RaycastHit[48];
        private static readonly RaycastHit[] below = new RaycastHit[24];

        public Phase Now { get; private set; }
        public Cause BrokeBy { get; private set; }
        /// <summary>What it broke on (its name), for the log.</summary>
        public string BrokeOn { get; private set; } = "";
        /// <summary>The player took the hit (never when a shield stopped it).</summary>
        public bool HurtPlayer { get; private set; }
        public Vector3 Heading { get; private set; }
        /// <summary>The last place on the floor its middle stood where a bug can walk.</summary>
        public Vector3 LastSafe { get; private set; }
        public float FloorY { get; private set; }
        public float HalfWidth { get; private set; }
        public float Travelled { get; private set; }
        public float TellSeconds => Time.time - since;
        public SpiderBarrelPuppet Puppet { get; private set; }
        public string Look => Puppet != null ? Puppet.Look : "";

        /// <summary>Things that count as gone while it's asleep and its way is looked at: the pack's barrels that run before it.</summary>
        public System.Collections.Generic.List<Transform> Vacated { get; set; }

        /// <summary>Raised once, before the barrel's own break runs.</summary>
        public event Action<SpiderBarrelCharge> Broke;

        private Set set;
        private XROrigin player;
        private Rigidbody body;
        private BoxCollider box;
        private MeshRenderer look;
        private XRGrabInteractable grab;
        private WeaponPower weapon;
        private EnemyHitDamage hits;
        private HutongGames.PlayMaker.FsmFloat health;
        private NavMeshQueryFilter walk;
        private float since, lockedAt, yaw, healthThen, halfHeight, peekFrom, peekFor;
        private bool resolved, taken, knockedTwice, peeking;
        private int lastHeld;

        // What it changed, to put back.
        private bool wasKinematic, lookWas;
        private RigidbodyInterpolation interpolationWas;
        private CollisionDetectionMode detectionWas;
        private InteractionLayerMask layersWas;
        private float powerWas;

        /// <summary>Puts it on this barrel, asleep, with its puppet made and hidden. Null when the barrel lacks a part.</summary>
        public static SpiderBarrelCharge PutOn(GameObject barrel, Set set, XROrigin player)
        {
            if (barrel == null || set == null || player == null) return null;
            if (!barrel.TryGetComponent(out Rigidbody body) || !barrel.TryGetComponent(out BoxCollider box) || !barrel.TryGetComponent(out MeshFilter mesh) ||
                !barrel.TryGetComponent(out MeshRenderer look) || !barrel.TryGetComponent(out EnemyHitDamage hits) || !barrel.TryGetComponent(out XRGrabInteractable grab)) return null;
            var made = barrel.AddComponent<SpiderBarrelCharge>();
            made.set = set;
            made.player = player;
            made.body = body;
            made.box = box;
            made.look = look;
            made.hits = hits;
            made.grab = grab;
            barrel.TryGetComponent(out made.weapon);
            foreach (var fsm in barrel.GetComponents<PlayMakerFSM>())
                if (fsm.FsmName == "Health") made.health = fsm.FsmVariables.FindFsmFloat("health");
            made.HalfWidth = box.size.x * 0.5f * barrel.transform.lossyScale.x;
            made.halfHeight = box.size.y * 0.5f * barrel.transform.lossyScale.y;
            made.walk = new NavMeshQueryFilter
            {
                agentTypeID = set.spider != null && set.spider.TryGetComponent(out NavMeshAgent agent) ? agent.agentTypeID : 0, areaMask = NavMesh.AllAreas,
            };
            made.Puppet = made.health != null ? SpiderBarrelPuppet.Make(set.spider, mesh) : null;
            if (made.Puppet != null) return made;
            Destroy(made);
            return null;
        }

        public NavMeshQueryFilter Walk => walk;

        /// <summary>Held, or let go a moment ago, broken or gone: nobody's spider barrel now.</summary>
        public bool InHandOrBroken => grab == null || HeldThings.InUse(grab) || hits == null || hits.IsDead;

        /// <summary>
        /// Asleep still, it looks out for a moment: the front lip lifts, two eyes, then it's shut again. Only its looks: it can
        /// be grabbed and hit all the while.
        /// </summary>
        public void Peek(float seconds)
        {
            if (Now != Phase.Dormant || peeking || InHandOrBroken || !look.enabled) return;
            peeking = true;
            peekFrom = Time.time;
            peekFor = Mathf.Max(0.1f, seconds);
            Puppet.gameObject.SetActive(true);
            PeekNow(0f);
            look.enabled = false;
        }

        /// <summary>Shut again, at once.</summary>
        public void EndPeek()
        {
            if (!peeking) return;
            peeking = false;
            look.enabled = true;
            if (Puppet == null) return;
            Puppet.transform.localPosition = Vector3.zero;
            Puppet.gameObject.SetActive(false);
        }

        // Up, a moment, down. (The barrel itself stays where it is, so its looks stand up by themselves.)
        private void PeekNow(float share)
        {
            Puppet.Tell(SpiderBarrelPuppet.SecondKnock * Mathf.Clamp01(Mathf.Min(share, 1f - share) * 3.5f), set.lift);
            Puppet.transform.position = transform.position + Vector3.up * Puppet.Lift;
        }

        /// <summary>
        /// It wakes. False when a hand has it, or it's broken (a grab in the same moment wins). Knocks: off when somebody
        /// else has knocked for it already (a pack's two knocks).
        /// </summary>
        public bool Wake(float floorY, bool knocks = true)
        {
            if (Now != Phase.Dormant || InHandOrBroken) return false;
            EndPeek();
            Vacated = null;
            knockedTwice = !knocks;
            FloorY = floorY;
            LastSafe = new Vector3(transform.position.x, floorY, transform.position.z);
            taken = true;
            wasKinematic = body.isKinematic;
            interpolationWas = body.interpolation;
            detectionWas = body.collisionDetectionMode;
            layersWas = grab.interactionLayers;
            lookWas = look.enabled;
            healthThen = health.Value;
            grab.interactionLayers = 0;
            if (weapon != null)
            {
                powerWas = weapon.Power;
                weapon.Power = 0f;
            }
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            yaw = transform.eulerAngles.y;
            Heading = transform.forward;
            since = Time.time;
            lockedAt = 0f;
            Now = Phase.Tell;
            Puppet.gameObject.SetActive(true);
            Puppet.Tell(0f, set.lift);
            look.enabled = false;
            if (knocks) Puppet.Knock(set.knock, set.knockVolume);
            EnemyHitDamage.AnyHit += OnHit;
            return true;
        }

        private void Update()
        {
            if (peeking)
            {
                float share = (Time.time - peekFrom) / peekFor;
                if (share >= 1f || InHandOrBroken) EndPeek();
                else PeekNow(share);
            }
            if (Now == Phase.Tell)
            {
                float share = (Time.time - since) / set.tellSeconds;
                if (!knockedTwice && share >= SpiderBarrelPuppet.SecondKnock)
                {
                    knockedTwice = true;
                    Puppet.Knock(set.knock, set.knockVolume);
                }
                Puppet.Tell(share, set.lift);
            }
            else if (Now == Phase.Rush) Puppet.Run(set.speed, set.lift);
            else if (Now == Phase.Fold)
            {
                float left = 1f - (Time.time - since) / FoldSeconds;
                if (left > 0f) Puppet.Fold(left, set.lift);
                else PutBack();
            }
        }

        private void FixedUpdate()
        {
            if (Now != Phase.Tell && Now != Phase.Rush && Now != Phase.Fold) return;
            // Hurt some way that isn't a hit it hears of (its own Damage FSM): the same.
            if (Now != Phase.Fold && (hits.IsDead || health.Value < healthThen - 0.001f))
            {
                Crash(Cause.Struck, "its health");
                return;
            }
            if (Now == Phase.Tell) Turn();
            else if (Now == Phase.Rush) Dash(Time.fixedDeltaTime);
            else body.MovePosition(new Vector3(body.position.x, FloorY + Puppet.Lift, body.position.z));
        }

        // ---- The warning ----

        private void Turn()
        {
            float at = Time.time - since;
            if (lockedAt <= 0f)
            {
                Vector3 to = Head() - body.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, TurnSpeed * Time.fixedDeltaTime);
                if (at >= set.tellSeconds - set.lockSeconds)
                {
                    lockedAt = Time.time;
                    // (Straight at them, even when it had half a turn to make.)
                    if (to.sqrMagnitude > 0.01f) yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    Heading = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                }
            }
            body.MovePosition(new Vector3(body.position.x, FloorY + Puppet.Lift, body.position.z));
            body.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
            if (at < set.tellSeconds) return;
            Now = Phase.Rush;
            since = Time.time;
            Travelled = 0f;
            Puppet.Patter(set.patter, set.patterVolume);
        }

        // Where the player's head really is (room-scale: not the rig's middle).
        private Vector3 Head() => player != null && player.Camera != null ? player.Camera.transform.position : transform.position;

        // ---- The rush ----

        private void Dash(float seconds)
        {
            Vector3 at = body.position;
            float step = Mathf.Min(set.speed * seconds, set.rushDistance - Travelled);
            if (step <= 0.0001f || Time.time - since >= set.rushSeconds)
            {
                Crash(Cause.Miss, "nothing");
                return;
            }

            float toPlayer = ToPlayer(at, step);
            var block = First(at, Heading, step + Skin, true, out float toBlock, out string name);
            // Something the player holds, or just threw, stops it before it gets to them.
            if (block == Cause.Blocked && toBlock <= toPlayer + set.blockTie || block != Cause.None && toBlock <= toPlayer)
            {
                Move(at, Mathf.Clamp(toBlock - Skin, 0f, step));
                Crash(block, name);
                return;
            }
            if (toPlayer <= step)
            {
                Move(at, toPlayer);
                Crash(Cause.Player, "the player");
                return;
            }
            Vector3 next = at + Heading * step;
            if (!Floor(next + Heading * (HalfWidth * 0.5f)))
            {
                Crash(Cause.Ledge, "the end of the floor");
                return;
            }
            Move(at, step);
            if (NavMesh.SamplePosition(new Vector3(next.x, FloorY, next.z), out var hit, 0.3f, walk) && Mathf.Abs(hit.position.y - FloorY) < 0.3f) LastSafe = hit.position;
        }

        private void Move(Vector3 from, float metres)
        {
            Travelled += metres;
            Vector3 to = from + Heading * metres;
            to.y = FloorY + Puppet.Lift;
            body.MovePosition(to);
        }

        // How far it can go before its round side touches the player's body (a circle under their head); infinity past it.
        private float ToPlayer(Vector3 at, float step)
        {
            Vector3 head = Head();
            // Over their head, or on another floor: not them.
            if (head.y < FloorY + 0.15f || head.y > FloorY + 2.6f) return float.PositiveInfinity;
            Vector3 to = head - at;
            to.y = 0f;
            float along = Vector3.Dot(to, Heading), reach = HalfWidth * BoxShare + set.playerRadius;
            float aside = to.sqrMagnitude - along * along;
            if (along <= 0f || aside >= reach * reach) return float.PositiveInfinity;
            float touch = along - Mathf.Sqrt(reach * reach - aside);
            return touch <= step ? Mathf.Max(0f, touch) : float.PositiveInfinity;
        }

        /// <summary>How much clear floor lies this way from where it stands, up to this many metres, and what ends it.</summary>
        public float ClearLane(Vector3 way, float metres, out string ends)
        {
            var cause = First(body.position + Vector3.up * set.lift, way, metres, false, out float distance, out ends);
            float clear = cause == Cause.None ? metres : distance;
            for (float m = HalfWidth; m <= clear; m += 0.3f)
            {
                if (Floor(body.position + way * m)) continue;
                ends = "no floor";
                return m;
            }
            return clear;
        }

        // The first thing that stops a barrel sliding this way. Buffer full: stopped at once.
        private Cause First(Vector3 at, Vector3 way, float metres, bool rushing, out float distance, out string name)
        {
            distance = float.PositiveInfinity;
            name = "";
            float tall = halfHeight * 2f - FootGap - 0.04f;
            var half = new Vector3(HalfWidth * BoxShare, tall * 0.5f, HalfWidth * BoxShare);
            var middle = at + Vector3.up * (FootGap + tall * 0.5f);
            int count = Physics.BoxCastNonAlloc(middle, half, way, ahead, Quaternion.LookRotation(way), metres, Physics.AllLayers, QueryTriggerInteraction.Collide);
            if (count >= ahead.Length)
            {
                distance = 0f;
                name = "too much round it";
                return Cause.Wall;
            }
            var cause = Cause.None;
            for (int i = 0; i < count; i++)
            {
                var hit = ahead[i];
                var kind = KindOf(hit.collider, out bool held);
                if (kind == Cause.None || (!rushing && (held || kind == Cause.Bug))) continue;
                // What it stands on.
                if (!held && hit.distance > 0f && hit.normal.y > 0.6f && hit.point.y < FloorBy(at) + FloorSlack) continue;
                float to = hit.distance;
                if (to <= 0f)
                {
                    // Touching from the start: it only counts when it's in front.
                    if (!held && !InFront(hit.collider, middle, half, way, FloorBy(at))) continue;
                    to = 0f;
                }
                // (A thing in the player's hand wins from anything as near.)
                float nearer = held ? to - 0.001f : to;
                if (nearer >= distance) continue;
                distance = nearer;
                cause = kind;
                name = hit.collider.name;
            }
            distance = Mathf.Max(0f, distance);
            return cause;
        }

        private float FloorBy(Vector3 at) => Now == Phase.Dormant ? at.y - set.lift : FloorY;

        private static bool InFront(Collider thing, Vector3 middle, Vector3 half, Vector3 way, float floor)
        {
            var bounds = thing.bounds;
            if (bounds.max.y < floor + FloorSlack) return false;
            // The nearest of it to a point just ahead of the barrel's face.
            Vector3 face = middle + way * half.z;
            Vector3 near = thing is MeshCollider mesh && !mesh.convex ? bounds.ClosestPoint(face) : thing.ClosestPoint(face);
            Vector3 to = near - middle;
            to.y = 0f;
            return Vector3.Dot(to.normalized, way) > 0.72f;
        }

        // What a collider is to a rushing barrel. None: it goes through (the player's own body, which is measured; candies,
        // sensors, small loose things it shoves aside).
        private Cause KindOf(Collider other, out bool held)
        {
            held = false;
            if (other == box || other.transform.IsChildOf(transform)) return Cause.None;
            if (Now == Phase.Dormant && Vacated != null)
                foreach (var gone in Vacated) if (gone != null && other.transform.IsChildOf(gone)) return Cause.None;
            var rb = other.attachedRigidbody;
            if (rb != null)
            {
                if (Fist.IsFistBall(rb)) held = true;
                else if (rb.TryGetComponent(out XRGrabInteractable thing) && HeldThings.InUse(thing) && !GentleFarGrab.OnTheWay(rb)) held = true;
                if (held) return Cause.Blocked;
            }
            if (player != null && other.transform.IsChildOf(player.transform)) return Cause.None;
            var living = rb != null ? rb.GetComponent<EnemyHitDamage>() : other.GetComponentInParent<EnemyHitDamage>();
            if (living != null && living.CountsAsKill) return other.isTrigger || living.IsDead ? Cause.None : Cause.Bug;
            if (other.isTrigger) return Cause.None;
            // Candies, books, a shoe on the floor: too small to stop it.
            if (SmallAndLoose(other)) return Cause.None;
            return Cause.Wall;
        }

        /// <summary>A candy, a book, a little pumpkin: lies loose and is too small to be in a barrel's way.</summary>
        public static bool SmallAndLoose(Collider thing)
        {
            var rb = thing.attachedRigidbody;
            if (rb == null || rb.isKinematic || rb.mass > LightMass) return false;
            // (A banner or a little shelf that fell off the wall.)
            if (rb.mass <= FeatherMass) return true;
            Vector3 half = thing.bounds.extents;
            return Mathf.Max(half.x, Mathf.Max(half.y, half.z)) < SmallHalf;
        }

        /// <summary>Whether there's floor under this place, at the height it stands on.</summary>
        private bool Floor(Vector3 at)
        {
            float floor = Now == Phase.Dormant ? transform.position.y : FloorY;
            int count = Physics.RaycastNonAlloc(new Vector3(at.x, floor + 0.35f, at.z), Vector3.down, below, 0.6f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = below[i];
                if (hit.normal.y > 0.6f && Mathf.Abs(hit.point.y - floor) <= FloorSlack && !hit.collider.transform.IsChildOf(transform)) return true;
            }
            return false;
        }

        // ---- It breaks ----

        private void OnHit(EnemyHitDamage enemy, HitResult hit)
        {
            if (enemy == hits && (Now == Phase.Tell || Now == Phase.Rush)) Crash(Cause.Struck, enemy.LastHitBody != null ? enemy.LastHitBody.name : "a hit");
        }

        /// <summary>The wave is over while it rushes: it trips and breaks, and nothing comes out.</summary>
        public void Trip()
        {
            if (Now == Phase.Rush) Crash(Cause.WaveOver, "nothing");
        }

        // The one way it breaks. Whatever comes second finds it done.
        private void Crash(Cause cause, string on)
        {
            if (resolved || (Now != Phase.Tell && Now != Phase.Rush)) return;
            resolved = true;
            Now = Phase.Broken;
            BrokeBy = cause;
            BrokeOn = on;
            EnemyHitDamage.AnyHit -= OnHit;
            Puppet.gameObject.SetActive(false);
            look.enabled = lookWas;
            if (cause == Cause.Player) HitPlayer();
            Broke?.Invoke(this);
            // Its Health FSM breaks it once, as ever: its sound, its pieces, whatever it drops. (Dying already: that's it.)
            if (!hits.IsDead) hits.Crush();
        }

        // One light bite's worth, through the player's own damage: a shield, the guard, Toughness and their rests all count.
        private void HitPlayer()
        {
            Vector3 from = transform.position + Vector3.up * halfHeight;
            if (LegendaryGear.TryBlock(from))
            {
                BrokeBy = Cause.Blocked;
                BrokeOn = "a shield";
                return;
            }
            HurtPlayer = true;
            DamageVignette.HitFrom(from);
            Adventure.DefenceNow.Share();
            Blast.SendToPlayer(set.playerEvent);
        }

        // ---- Called off ----

        /// <summary>It's called off: folded away and an ordinary barrel again. At once: this moment (the room is over).</summary>
        public void CallOff(bool atOnce)
        {
            if (Now == Phase.Broken || Now == Phase.Over) return;
            resolved = true;
            if (Now == Phase.Dormant || atOnce || Now == Phase.Rush)
            {
                PutBack();
                return;
            }
            if (Now == Phase.Fold) return;
            Now = Phase.Fold;
            since = Time.time;
        }

        private void PutBack()
        {
            EnemyHitDamage.AnyHit -= OnHit;
            EndPeek();
            Now = Phase.Over;
            if (Puppet != null) Destroy(Puppet.gameObject);
            if (taken)
            {
                taken = false;
                look.enabled = lookWas;
                Vector3 at = body.position;
                at.y = FloorY + 0.005f;
                body.position = at;
                transform.position = at;
                body.isKinematic = wasKinematic;
                // (Its run stays in it otherwise, and it tips over.)
                if (!wasKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                body.interpolation = interpolationWas;
                body.collisionDetectionMode = detectionWas;
                grab.interactionLayers = layersWas;
                if (weapon != null) weapon.Power = powerWas;
            }
            Destroy(this);
        }

        private void OnDestroy()
        {
            EnemyHitDamage.AnyHit -= OnHit;
            if (Now != Phase.Broken) Now = Phase.Over;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || box == null) return;
            Gizmos.color = Now == Phase.Rush ? Color.red : lockedAt > 0f ? new Color(1f, 0.6f, 0f) : Color.yellow;
            Vector3 way = Now == Phase.Tell && lockedAt <= 0f ? Quaternion.Euler(0f, yaw, 0f) * Vector3.forward : Heading;
            Vector3 middle = transform.position + Vector3.up * halfHeight;
            if (Now == Phase.Tell || Now == Phase.Rush) Gizmos.DrawLine(middle, middle + way * (set.rushDistance - Travelled));
            Gizmos.matrix = Matrix4x4.TRS(middle, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(HalfWidth * BoxShare * 2f, halfHeight * 2f, HalfWidth * BoxShare * 2f));
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(LastSafe, 0.25f);
        }
#endif
    }
}
