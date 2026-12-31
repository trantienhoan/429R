using System.Collections.Generic;
using System.Diagnostics;
using Game.Combat;
using Game.Inventory;
using Game.PlayGround;
using Game.Rooms;
using Game.Weapons;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Debug = UnityEngine.Debug;

namespace Game.Enemies
{
    /// <summary>What took health off a chase head.</summary>
    public enum ChaseHit { None, Approach, Fist, Weapon, Thrown, Shot, Blast, Beam, Skill }

    /// <summary>
    /// A good chase head (Pumpkin_3, 5, 7): the player may run after it for its sweets, or punch it, throw a book at it,
    /// shoot it or burst it with a power (user, 2026-12-30). Its Health FSM's "health" stays the only health, and its FSMs
    /// still do the hop, the laugh, the breaking and the GAMESTAGES flag; this only decides what counts.
    /// - Hits: every hit of the player's by the bugs' rule (Enemy Hit Damage's Judge and its blasts), once per fist or thing
    ///   and swing. The floor, the walls, bugs, falls and things nobody threw do nothing. Touch Only Damage next to it stays
    ///   as the mark other scripts look for, but no longer blocks.
    /// - Coming close: one health and a hop as ever (the Damage FSM's own state), but once each time the player comes, not
    ///   every second they stand there.
    /// - Out of health it hops no more, and its Health FSM breaks it, once.
    /// How it hops and looks is in Chase Head.Moves, its sweets in Chase Head.Sweets. Numbers and switches: Resources/Chase
    /// Heads. Never on the bad twins. Editor and development builds log each step as [Chase Head].
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    [DefaultExecutionOrder(50)]
    public partial class ChaseHead : MonoBehaviour
    {
        private const string PlayerTag = "Player", NobodysTag = "EditorOnly";
        private const string WaitState = "Wait for Collision", HurtState = "Deal 1 damage", LaughState = "Activate Parts", DropState = "Drop_Crack";

        private static readonly List<ChaseHead> all = new();
        private static readonly Dictionary<Object, float> stale = new();

        /// <summary>Every good chase head there is now.</summary>
        public static IReadOnlyList<ChaseHead> All => all;

        private Rigidbody body;
        private MeshCollider shell;
        private Collider[] solids;
        private AudioSource voice;
        private StagePumpkinRescue rescue;
        private PlayMakerFSM healthFsm, damageFsm;
        private FsmFloat health;
        private readonly List<TriggerEvent> approachEvents = new();
        private readonly Dictionary<Object, float> nextHitBy = new();
        private Vector3 velocityBefore;
        private bool ownsApproach, armed = true, defeated;
        private float insideAt = -100f, landedAt = -100f, hurtAt = -100f;
        private int approaches;

        private static ChaseHeadSettings Set => ChaseHeadSettings.Instance;

        /// <summary>The player's hits count on it now (Damage is on); else Touch Only Damage blocks them as before.</summary>
        public bool TakesHits => health != null && Set != null && Set.damage && isActiveAndEnabled;

        /// <summary>Out of health: it's breaking.</summary>
        public bool IsDefeated => defeated;

        public float HealthLeft => health != null ? health.Value : 0f;

        /// <summary>The hits that counted, coming close among them, and what the last one was (Play tests).</summary>
        public int Hits { get; private set; }
        public ChaseHit LastHit { get; private set; }
        public float LastDamage { get; private set; }

        /// <summary>The middle of its shell.</summary>
        public Vector3 Middle => shell != null ? shell.bounds.center : body.worldCenterOfMass;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            shell = GetComponent<MeshCollider>();
            voice = GetComponent<AudioSource>();
            var parts = new List<Collider>();
            foreach (var part in GetComponentsInChildren<Collider>(true)) if (!part.isTrigger) parts.Add(part);
            solids = parts.ToArray();
            foreach (var fsm in GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName == "Health") healthFsm = fsm;
                else if (fsm.FsmName == "Damage") damageFsm = fsm;
            }
            FindLooks();
            FindSweets();
        }

        private void OnEnable() => all.Add(this);

        private void OnDisable() => all.Remove(this);

        private void Start()
        {
            if (healthFsm != null) health = healthFsm.FsmVariables.FindFsmFloat("health");
            TryGetComponent(out rescue);
            OwnApproach();
        }

        // ------------------------------------------------------------------------------------------------ every step

        private void FixedUpdate()
        {
            if (health == null || Set == null) return;
            if (Set.damage != ownsApproach) OwnApproach();
            CheckHealth();
            if (!defeated)
            {
                Moves();
                Rearm();
            }
            velocityBefore = body.linearVelocity;
        }

        // Out of health, whatever took it.
        private void CheckHealth()
        {
            if (defeated || health.Value > 0f) return;
            // (With Damage off, or the FSM's own state taking the last one: that was the player coming close.)
            bool close = damageFsm != null && damageFsm.ActiveStateName == HurtState;
            Defeat(close ? ChaseHit.Approach : ChaseHit.None, Middle, null);
        }

        // ------------------------------------------------------------------------------------------------ coming close

        // Its Damage FSM hears the player's body come within its wide trigger and takes one health every time it looks,
        // once a second. With Damage on, the FSM waits for a tag nobody has and is told from here.
        private void OwnApproach()
        {
            if (damageFsm == null || !damageFsm.Fsm.Initialized) return;
            if (approachEvents.Count == 0)
                foreach (var state in damageFsm.FsmStates)
                    foreach (var action in state.Actions)
                        if (action is TriggerEvent touch && touch.collideTag != null && touch.collideTag.Value == PlayerTag) approachEvents.Add(touch);
            ownsApproach = Set != null && Set.damage;
            foreach (var touch in approachEvents) touch.collideTag.Value = ownsApproach ? NobodysTag : PlayerTag;
        }

        private void OnTriggerEnter(Collider other) => Near(other);
        private void OnTriggerStay(Collider other) => Near(other);

        private void Near(Collider other)
        {
            if (!ownsApproach || defeated || health == null || !other.CompareTag(PlayerTag)) return;
            insideAt = Time.fixedTime;
            if (!armed || Busy || health.Value <= 0f || (rescue != null && rescue.IsPending)) return;
            if (!damageFsm.enabled || damageFsm.ActiveStateName != WaitState) return;
            armed = false;
            approaches++;
            Hits++;
            LastHit = ChaseHit.Approach;
            LastDamage = 1f;
            hurtAt = Time.fixedTime;
            // Its own state: one health, its smoke, a laugh, the hop, the look at the player.
            damageFsm.SendEvent("next");
            Trace($"the player came close: {health.Value:0.#} left");
            NativeHop();
            CheckHealth();
        }

        // The player's coming counts again once they have been out of its reach, are right at it, or have waited long enough.
        private void Rearm()
        {
            if (armed || Busy) return;
            if (Time.fixedTime - insideAt > 0.1f)
            {
                armed = true;
                return;
            }
            if (Time.fixedTime - landedAt < 0.5f) return;
            if (Time.fixedTime - Mathf.Max(landedAt, hurtAt) >= Set.patience) armed = true;
            else if (Eyes(out var eyes) && Flat(eyes.position - Middle).magnitude < Set.touchRange) armed = true;
        }

        // ------------------------------------------------------------------------------------------------ hits

        private void OnCollisionEnter(Collision collision)
        {
            if (!TakesHits || defeated) return;
            var by = collision.rigidbody;
            // A thing on its way to the player's hand hurts nothing.
            if (by == null || GentleFarGrab.OnTheWay(by)) return;
            // As fast as it came by itself: the head's own jump into it is no hit.
            float speed = (velocityBefore + collision.relativeVelocity).magnitude;
            if (speed < Set.hitterSpeed) return;
            var hit = EnemyHitDamage.Judge(collision, Set.toughness, null, out bool byPlayer, speed);
            if (!byPlayer || (nextHitBy.TryGetValue(by, out float next) && Time.time < next)) return;
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : Middle;
            if (hit.Damage <= 0f)
            {
                TooSoft(by);
                return;
            }
            WaitOut(by);
            // A palm charge kept for the next hit (Fairy Hand) goes into this one, as on a bug.
            if (FairyHand.StoredCharge > 0f)
                hit = hit.WithDamage(Mathf.Max(hit.Damage + 1f, HitSettings.Whole(hit.Damage * FairyHandsSettings.Instance.DamageTimes(FairyHand.SpendCharge(at)))));
            var trick = WeaponPower.HeldTrick(collision);
            if (trick != null) trick.PlayHitSound(at);
            if (TryDamage(hit, KindOf(by), at, by)) HitBuzz.Dealt(collision, hit.Damage);
        }

        /// <summary>
        /// A blast at Center, as an enemy takes it (Blast asks): less towards its edge, measured to its shell. Only the
        /// player's hurts. Radius 0: in full (the beam's ticks, a skill).
        /// </summary>
        public bool TakeBlast(float damage, Vector3 center, float radius, bool byPlayer)
        {
            if (!TakesHits || defeated || !byPlayer || damage <= 0f) return false;
            float edge = radius > 0f ? Mathf.Clamp01(DistanceTo(center, out _) / radius) : 0f;
            float amount = HitSettings.Shared.BlastDamage(Game.Story.FairyBoost.On(damage), edge, Set.toughness);
            DistanceTo(center, out var at);
            return amount > 0f && TryDamage(new HitResult(0f, amount, false), EnemyHitDamage.BeamTick ? ChaseHit.Beam : ChaseHit.Blast, at, null);
        }

        /// <summary>A skill's own hurt that looks for bugs (Chain Zap) reached it: whole points, as they are.</summary>
        public bool TakeSkill(float damage) =>
            TakesHits && !defeated && damage > 0f && TryDamage(new HitResult(0f, Mathf.Max(1f, HitSettings.Whole(damage)), false), ChaseHit.Skill, Middle, null);

        // The one way in: whole points off its health, once.
        private bool TryDamage(HitResult hit, ChaseHit kind, Vector3 at, Rigidbody by)
        {
            if (defeated || health == null || health.Value <= 0f || hit.Damage <= 0f) return false;
            health.Value -= hit.Damage;
            Hits++;
            LastHit = kind;
            LastDamage = hit.Damage;
            hurtAt = Time.fixedTime;
            // (The player stands in its reach: that hit is their coming, too.)
            if (Time.fixedTime - insideAt < 0.1f) armed = false;
            if (hit.IsBig) DamageNumbers.NoteBigHit(gameObject);
            HitSettings.Shared.PlayEffect(at, hit, 1f, this);
            Trace($"{kind} {hit.Damage:0.#}{(by != null ? " (" + by.name + ")" : "")}{(Airborne ? ", in the air" : "")}: {health.Value:0.#} left");
            if (health.Value <= 0f) Defeat(kind, at, by);
            else Answer(at, by);
            return true;
        }

        private static ChaseHit KindOf(Rigidbody by)
        {
            if (Fist.IsFistBall(by) || Fist.IsFlyingFist(by)) return ChaseHit.Fist;
            if (!by.TryGetComponent<XRGrabInteractable>(out var grab)) return ChaseHit.Shot;
            return grab.isSelected ? ChaseHit.Weapon : ChaseHit.Thrown;
        }

        // This fist or thing may hurt it again after Hit Cooldown.
        private void WaitOut(Object hitter)
        {
            if (nextHitBy.Count > 12)
            {
                stale.Clear();
                foreach (var pair in nextHitBy) if (pair.Key != null && pair.Value > Time.time) stale[pair.Key] = pair.Value;
                nextHitBy.Clear();
                foreach (var pair in stale) nextHitBy[pair.Key] = pair.Value;
            }
            nextHitBy[hitter] = Time.time + Set.hitCooldown;
        }

        /// <summary>How far a point is from its solid parts (0 inside), and the nearest point of them.</summary>
        public float DistanceTo(Vector3 point, out Vector3 nearest)
        {
            nearest = Middle;
            float best = float.MaxValue;
            foreach (var part in solids)
            {
                if (part == null || !part.enabled || !part.gameObject.activeInHierarchy) continue;
                var on = part.ClosestPoint(point);
                float far = (on - point).sqrMagnitude;
                if (far >= best) continue;
                best = far;
                nearest = on;
            }
            if (best < 1e-6f) nearest = point;
            return best == float.MaxValue ? Vector3.Distance(nearest, point) : Mathf.Sqrt(best);
        }

        // ------------------------------------------------------------------------------------------------ the end

        // Latched at once: no more hops, no more coming close. Its Health FSM sees the empty health and breaks it.
        private void Defeat(ChaseHit kind, Vector3 at, Rigidbody by)
        {
            if (defeated) return;
            bool inTheAir = Airborne;
            defeated = true;
            armed = false;
            if (damageFsm != null) damageFsm.enabled = false;
            StopMoves(kind);
            Owe(kind, at, by, inTheAir);
            Trace($"DEFEATED by {kind}{(inTheAir ? " in the air" : "")} after {Hits} hits");
        }

        private void Update()
        {
            if (health == null || Set == null) return;
            if (defeated) End();
            Looks();
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static bool Eyes(out Transform eyes)
        {
            var camera = Camera.main;
            eyes = camera != null ? camera.transform : null;
            return eyes != null;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private void Trace(string what) => Debug.Log($"[Chase Head] {Time.time:0.00} {CookingIngredient.BaseName(name)}#{GetInstanceID()} {what}", this);
    }
}
