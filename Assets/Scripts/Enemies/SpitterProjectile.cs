using System.Collections.Generic;
using Game.Combat;
using Game.Weapons;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Enemies
{
    /// <summary>
    /// A thing a Spitter Box spat (user, 2026-12-22), put on the copy as it's spat; the prefab (a book) is not changed.
    /// Flying: it's the box's. It keeps to its own arc at a light weight (a book's 100 kg would shove things about), its hits
    /// count for nothing (Weapon Power 0: no damage to bugs, no EXP, no Box Bomb set off) and it hurts the player once,
    /// lightly, if it reaches their body. A book's Grenade can't go off: that needs a throw from the hand.
    /// The player's answers: step aside or duck, a legendary shield over the head or anything held in the way (blocked), a
    /// punch or a swing (knocked back at its box), or grab it out of the air. Taken or knocked back, it's the player's from
    /// that moment: it can't hurt them any more and is the book it always was (weight, power, its Grenade with Exploding
    /// Throws). Thrown or knocked back into its own box, it breaks the box.
    /// One nobody took is gone after Clean Up Seconds, without breaking (no drop). One the player took stays, like any book.
    /// It never touches Is Kinematic, Use Gravity or the damping: XRI saves and restores those on a grab.
    /// </summary>
    [DisallowMultipleComponent]
    public class SpitterProjectile : MonoBehaviour
    {
        private enum State { Flying, Spent, Players }

        private const string ShieldTag = "Fairy_Shield";
        private const float ShrinkSeconds = 0.3f;

        private static readonly List<SpitterProjectile> about = new();
        private static readonly List<Collider> playerParts = new();

        private SpitterBoxSettings settings;
        private Rigidbody body;
        private XRGrabInteractable grab;
        private WeaponPower weapon;
        private readonly List<Collider> own = new();
        private Rigidbody box;
        private State state;
        private Vector3 startVelocity;
        private Vector3 pull;
        private float flown;
        private float flight;
        private Vector3 lastPosition;
        private float bornAt;
        private Vector3 size;
        private float normalMass;
        private float normalPower;
        private CollisionDetectionMode normalMode;
        private bool changed;

        /// <summary>How many shots are about that the player hasn't taken (flying or lying where they fell).</summary>
        public static int About => about.Count;

        /// <summary>Still the box's shot, on its way.</summary>
        public bool IsFlying => state == State.Flying;

        /// <summary>The player took it or knocked it back.</summary>
        public bool IsPlayers => state == State.Players;

        /// <summary>The box that spat it (null once it's gone).</summary>
        public Rigidbody Box => box;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            about.Clear();
            playerParts.Clear();
        }

        /// <summary>Makes a shot out of the prefab at Muzzle and sends it at Target. Null when it can't fly (no Rigidbody).</summary>
        public static SpitterProjectile Spit(GameObject prefab, Vector3 muzzle, Vector3 target, float seconds, Rigidbody from,
            SpitterBoxSettings settings)
        {
            if (prefab == null) return null;
            var way = Vector3.ProjectOnPlane(target - muzzle, Vector3.up);
            var turn = way.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(way) * Quaternion.Euler(70f, 0f, 0f) : Quaternion.identity;
            // Under what the stage spawned, so its clean-ups take it away with the room.
            var holder = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            var parent = holder != null && holder.Value != null ? holder.Value.transform : null;
            var made = Instantiate(prefab, muzzle, turn, parent);
            if (!made.TryGetComponent<Rigidbody>(out _))
            {
                Destroy(made);
                return null;
            }
            var shot = made.AddComponent<SpitterProjectile>();
            shot.Launch(target, seconds, from, settings);
            return shot;
        }

        private void Launch(Vector3 target, float seconds, Rigidbody from, SpitterBoxSettings with)
        {
            settings = with;
            box = from;
            bornAt = Time.time;
            flight = Mathf.Max(0.1f, seconds);
            size = transform.localScale;
            TryGetComponent(out body);
            TryGetComponent(out grab);
            TryGetComponent(out weapon);
            foreach (var c in GetComponentsInChildren<Collider>())
                if (!c.isTrigger) own.Add(c);

            normalMass = body.mass;
            normalMode = body.collisionDetectionMode;
            normalPower = weapon != null ? weapon.Power : 0f;
            changed = true;
            body.mass = settings.flightMass;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (weapon != null) weapon.Power = 0f;
            // Its own bumps on the way don't wear it down.
            if (TryGetComponent<EnemyHitDamage>(out var hits)) hits.SettleFor(flight + 1f);

            var start = body.worldCenterOfMass;
            pull = Physics.gravity * settings.arc;
            startVelocity = (target - start) / flight - pull * (0.5f * flight);
            lastPosition = start;
            body.linearVelocity = startVelocity;
            var side = Vector3.Cross(Vector3.up, startVelocity);
            body.angularVelocity = (side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.right) * settings.spin;

            Ignore(from, true);
            IgnorePlayersBody(true);
            state = State.Flying;
            about.Add(this);
            if (grab != null) grab.selectEntered.AddListener(OnGrabbed);
        }

        private void OnDestroy()
        {
            about.Remove(this);
            if (grab != null) grab.selectEntered.RemoveListener(OnGrabbed);
        }

        // ---------------------------------------------------------------- flying

        private void FixedUpdate()
        {
            if (state != State.Flying) return;
            if (body.isKinematic) { Spend(0f); return; }
            var now = body.worldCenterOfMass;
            if (!BoxBomb.IsPlayerDown && ReachesPlayer(lastPosition, now))
            {
                HitPlayer(now);
                return;
            }
            lastPosition = now;
            flown += Time.fixedDeltaTime;
            // Past its aim and still in the air: from there it just falls.
            if (flown > flight + 0.6f) { Spend(0.7f); return; }
            // Its own arc: the speed is set every step, the full gravity cancelled by a force.
            body.linearVelocity = startVelocity + pull * flown;
            if (body.useGravity) body.AddForce(-Physics.gravity, ForceMode.Acceleration);
        }

        // Whether this step's way comes near enough to the line from the eyes down to the hips. The head decides, not the
        // body's collider, which stays standing while the player ducks.
        private bool ReachesPlayer(Vector3 from, Vector3 to)
        {
            var head = SlimeKit.Head;
            if (head == null) return false;
            var eyes = head.position;
            return SegmentsApart(from, to, eyes, eyes + Vector3.down * settings.bodyLength) <= settings.hitRadius * settings.hitRadius;
        }

        // The square of the smallest distance between two line pieces.
        private static float SegmentsApart(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1)
        {
            Vector3 u = a1 - a0, v = b1 - b0, w = a0 - b0;
            float a = Vector3.Dot(u, u), b = Vector3.Dot(u, v), c = Vector3.Dot(v, v), d = Vector3.Dot(u, w), e = Vector3.Dot(v, w);
            float under = a * c - b * b;
            float s = under > 1e-6f ? Mathf.Clamp01((b * e - c * d) / under) : 0f;
            float t = c > 1e-6f ? Mathf.Clamp01((b * s + e) / c) : 0f;
            if (a > 1e-6f) s = Mathf.Clamp01((b * t - d) / a);
            return (a0 + u * s - (b0 + v * t)).sqrMagnitude;
        }

        private void HitPlayer(Vector3 at)
        {
            var dir = body.linearVelocity.sqrMagnitude > 0.01f ? body.linearVelocity.normalized : startVelocity.normalized;
            var from = at - dir;
            // Once only: it's spent before the hit is told.
            Bounce(-dir * 0.8f + Vector3.up * 0.8f);
            Thud(at);
            if (LegendaryGear.TryBlock(from)) { Note("blocked by the shield"); return; }
            Note("hit the player");
            PlayerDamageShare.Next(settings.damageShare);
            Blast.SendToPlayer(settings.playerEvent);
            DamageVignette.HitFrom(from);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (state == State.Players) { CameBack(collision); return; }
            if (state != State.Flying) return;
            var thing = collision.rigidbody;
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : body.worldCenterOfMass;
            if (HeldThings.ByPlayer(collision)) { Answered(collision, thing, at); return; }
            Note("hit " + collision.gameObject.name);
            Spend(0.3f);
        }

        // A fist, a held or thrown thing, or a shot in its way: fast, it's knocked back and the player's; slow, it's blocked.
        private void Answered(Collision collision, Rigidbody thing, Vector3 at)
        {
            var fist = Fist.OwnerOf(thing);
            var swing = thing.GetPointVelocity(at);
            if (fist != null && !Fist.IsFlyingFist(thing) && fist.HandVelocity.magnitude > swing.magnitude)
                swing = fist.transform.parent != null ? fist.transform.parent.TransformDirection(fist.HandVelocity) : fist.HandVelocity;
            if (swing.magnitude < settings.deflectSpeed)
            {
                // A legendary shield clangs and buzzes as for any attack it stops.
                if (thing.TryGetComponent<LegendaryGear>(out _)) LegendaryGear.TryBlock(at - startVelocity.normalized);
                Note("blocked");
                Bounce(-startVelocity.normalized * 1.2f + Vector3.up * 0.6f);
                Thud(at);
                return;
            }
            IXRSelectInteractor hand = fist != null ? Fist.HandOf(thing) as IXRSelectInteractor : null;
            if (hand == null && thing.TryGetComponent<XRGrabInteractable>(out var held))
                hand = held.isSelected ? held.firstInteractorSelecting : HeldThings.ThrownBy(thing);
            KnockBack(swing, hand);
            Thud(at);
        }

        // Knocked back: the player's from now on, as if thrown by that hand. Roughly at its box, it flies right at it.
        private void KnockBack(Vector3 swing, IXRSelectInteractor hand)
        {
            TakeOver();
            HeldThings.Released(grab, hand);
            var here = body.worldCenterOfMass;
            float speed = Mathf.Max(settings.deflectFlySpeed, swing.magnitude);
            var velocity = swing.normalized * speed;
            if (box != null)
            {
                var way = box.worldCenterOfMass - here;
                if (Vector3.Angle(swing, way) <= settings.deflectHelp)
                {
                    float seconds = Mathf.Max(0.05f, way.magnitude / speed);
                    velocity = way / seconds - Physics.gravity * (0.5f * seconds);
                }
            }
            body.linearVelocity = velocity;
            Note($"knocked back ({swing.magnitude:0.0} m/s)");
        }

        // ---------------------------------------------------------------- the player's

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            if (state != State.Players) Note(state == State.Flying ? "caught" : "picked up");
            TakeOver();
        }

        // From this moment it's an ordinary book in the player's hands.
        private void TakeOver()
        {
            if (state == State.Players) return;
            state = State.Players;
            about.Remove(this);
            transform.localScale = size;
            Restore();
            if (weapon != null) weapon.Power = normalPower;
        }

        // Thrown or knocked back into the box that spat it.
        private void CameBack(Collision collision)
        {
            if (box == null || collision.rigidbody != box || grab == null || grab.isSelected || !HeldThings.InUse(grab)) return;
            if (collision.relativeVelocity.magnitude < settings.returnSpeed) return;
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : box.worldCenterOfMass;
            var home = box;
            box = null;
            SpitterBox.OwnShotCameBack(home, at, settings);
        }

        // ---------------------------------------------------------------- spent

        // It hit something: harmless from now on, it drops with this share of its speed.
        private void Spend(float share) => Bounce(body.isKinematic ? Vector3.zero : body.linearVelocity * share);

        private void Bounce(Vector3 velocity)
        {
            state = State.Spent;
            Restore();
            if (!body.isKinematic) body.linearVelocity = velocity;
        }

        // Its own weight and collisions again. Its power stays 0 until the player takes it.
        private void Restore()
        {
            if (!changed) return;
            changed = false;
            body.mass = normalMass;
            body.collisionDetectionMode = normalMode;
            Ignore(box, false);
            IgnorePlayersBody(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (state == State.Flying && other != null && other.CompareTag(ShieldTag)) Spend(0f);
        }

        private void Update()
        {
            if (state == State.Players)
            {
                // Its box is gone and it's lying about: an ordinary book for good.
                if (box == null && !HeldThings.InUse(grab)) Destroy(this);
                return;
            }
            float over = Time.time - bornAt - settings.cleanUpSeconds;
            if (over < 0f || (grab != null && grab.isSelected)) return;
            if (over >= ShrinkSeconds) { Destroy(gameObject); return; }
            transform.localScale = size * (1f - over / ShrinkSeconds);
        }

        /// <summary>The shots of a box that was cleared away with its room go with it (not the ones the player took).</summary>
        public static void ClearFrom(Rigidbody box)
        {
            for (int i = about.Count - 1; i >= 0; i--)
                if (about[i] != null && about[i].box == box) Destroy(about[i].gameObject);
        }

        // ---------------------------------------------------------------- helpers

        private void Ignore(Rigidbody other, bool ignore)
        {
            if (other == null) return;
            foreach (var c in other.GetComponentsInChildren<Collider>())
                foreach (var mine in own)
                    if (mine != null && !c.isTrigger) Physics.IgnoreCollision(mine, c, ignore);
        }

        // The player's own body lets it through: Reaches Player decides, so a duck counts. (The fists' balls aren't in it.)
        private void IgnorePlayersBody(bool ignore)
        {
            if (playerParts.Count == 0 || playerParts[0] == null)
            {
                playerParts.Clear();
                var player = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("Player");
                var rig = player != null && player.Value != null ? player.Value.GetComponentInParent<XROrigin>() : null;
                if (rig == null) return;
                foreach (var c in rig.GetComponents<Collider>())
                    if (!c.isTrigger) playerParts.Add(c);
            }
            foreach (var part in playerParts)
                foreach (var mine in own)
                    if (part != null && mine != null) Physics.IgnoreCollision(mine, part, ignore);
        }

        private void Thud(Vector3 at)
        {
            if (settings.hitPuff != null) EffectPool.Play(settings.hitPuff, at, settings.hitPuffSize);
            SlimeKit.Play(settings.thuds, at, settings.thudVolume, settings.thudPitch);
        }

        private void Note(string what)
        {
#if UNITY_EDITOR
            if (BoxRoll.ForceSpitter || SpitterBox.Talk) Debug.Log($"[Spitter Box] shot {name}: {what}", this);
#endif
        }
    }
}
