using System;
using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FsmFloat = HutongGames.PlayMaker.FsmFloat;

namespace Game.Combat
{
    /// <summary>
    /// Turns hits into damage for an enemy made in PlayMaker (or, with Furniture ticked, a breakable thing: furniture and
    /// props). Hit power = hit speed x the weapon's Power / Toughness: too weak does nothing (the enemy just flinches), a
    /// normal hit does the weapon's Damage (a punch 1, a hammer 2), a hard hit twice that and knocks it back (Hit
    /// Settings), always whole numbers. It lowers the "health" variable of the enemy's Health FSM, which
    /// already watches it, sends "Damage" (or "ShakeSmall" for weak hits) so the enemy's hit reactions play, and
    /// switches off the enemy's old "Damage" FSM so hits aren't counted twice. Where a hit of the player's hurts an enemy,
    /// a small pop shows (set in the Hit Settings asset; a big hit gets the bigger one). Blasts come in through Take
    /// Blast by the same rule (Toughness counts), with more push than damage. A really big swing is a smash (three
    /// times, farther knock-back, a crunch), and the player's hits that hurt freeze the enemy a moment (Hit Freeze; the
    /// knock-back waits for it). Each fist or thing waits out its own Hit Cooldown (user, 2026-11-19).
    /// A part of it with a Hit Zone (on that collider) loses only its Damage Share of a hit's damage from the health
    /// (whole numbers: the fractions add up from hit to hit); Part Hit tells the part and the full hit first, e.g. the
    /// pumpkin boss's pumpkin butt takes a fifth but cracks by the full hits (user, 2026-11-11).
    /// Once the health runs out, however it happened, more hits are ignored and the enemy's NavMesh agent is held
    /// still: the death states switch off the FSM that walks the enemy, but not the agent, which would carry the body
    /// on along its last path.
    /// Tools > 429 Game > Combat > Set Up Hit Damage adds it.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHitDamage : MonoBehaviour
    {
        // Weak hits make the enemy flinch at most this often, so a weapon resting against it doesn't shake it nonstop.
        private const float FlinchInterval = 0.25f;
        // Slower touches than this don't even make it flinch.
        private const float MinFlinchPower = 1f;

        [Tooltip("How hits turn into damage, shared by all enemies. Left empty, the default numbers are used.")]
        [SerializeField] private HitSettings settings;
        [Tooltip("Divides the hit power: 1 = a normal bug, 1.5 = needs harder hits (the mini-bosses).")]
        [Min(0.1f)]
        [SerializeField] private float toughness = 1f;
        [Tooltip("After a hit that hurts, more hits by the same fist or thing are ignored this long, in seconds, so one " +
                 "swing counts once. Each fist or thing waits on its own (user, 2026-11-19): the other fist's punch, and " +
                 "every fist of a Double Punch, still lands.")]
        [Min(0f)]
        [SerializeField] private float hitCooldown = 0.3f;
        [Tooltip("Every hit of the player's counts (user, 2026-10-29, the bonus round's pumpkins): one too soft to hurt " +
                 "still takes its weapon's damage (at least 1).")]
        [SerializeField] private bool everyHitCounts;
        [Tooltip("The run's bonus on a weapon in the hand (Weapon Efficiency, Weapon Master) counts once a hit: a hard hit " +
                 "or a smash multiplies only the weapon's own damage, as for a throw (boss balance plan, 2026-12-26). Off = " +
                 "the bonus is multiplied too. On only for the last giant.")]
        [SerializeField] private bool heldBonusOnce;
        [Tooltip("With Held Bonus Once: this many points of the bonus are still multiplied, as everywhere else; only what's " +
                 "above them counts once. So a strong Knight's sword is tamed and an ordinary one's stays as it was.")]
        [Min(0)] [SerializeField] private int heldPointsMultiplied = 3;
        [Tooltip("With Held Bonus Once: two weapons at once, one of them the legendary sword. This many seconds after one " +
                 "hand's hit, the other hand's only taps: 1, never a hard hit (user, 2026-12-27: \"tame the two legendary swords " +
                 "too\": he was down in nine seconds). 0 = off.")]
        [Min(0f)] [SerializeField] private float otherHandSeconds = 0.8f;

        [Header("Big hits")]
        [Tooltip("Knock the enemy back, away from the player, on a big hit.")]
        [SerializeField] private bool knockBack = true;
        [Tooltip("How far a big hit knocks it back, in metres.")]
        [Min(0f)]
        [SerializeField] private float knockBackDistance = 2f;
        [Tooltip("How long the slide back takes, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float knockBackTime = 0.45f;
        [Tooltip("How high it hops during the slide, in metres.")]
        [Min(0f)]
        [SerializeField] private float knockBackHop = 0.25f;
        [Tooltip("How long it stays still after landing, in seconds.")]
        [Min(0f)]
        [SerializeField] private float knockBackStun = 0.3f;

        [Header("Mini boss")]
        [Tooltip("Enemies only: extra Toughness against knocks the player didn't make (a chair tipping over, a book " +
                 "falling, something it shoved itself, a thing a blast threw). 1 = they count like any hit. 4 = they count " +
                 "4 times weaker: one too weak to hurt doesn't even make it shake, and none knocks it back. The player's own " +
                 "hits (a fist, a thing they hold or just threw, a shot) count as before. 0 counts as 1.")]
        [Min(0f)]
        [SerializeField] private float strayToughness = 1f;

        [Header("Hit effect")]
        [Tooltip("Enemies only: how big the pop is where a hit hurts it (the pops are set in the Hit Settings asset). " +
                 "1 = normal, 1.5 = half as big again (a big enemy). 0 counts as 1.")]
        [Min(0f)]
        [SerializeField] private float hitEffectSize = 1f;
        [Tooltip("Tick for an enemy that shows its hits in its own way, or for a thing that isn't an enemy (a room door, " +
                 "the start pumpkin): no pop, and a good punch shows the fist's own puff as on any breakable.")]
        [SerializeField] private bool hideHitEffect;

        [Header("Level")]
        [Tooltip("EXP the player gets when it dies: 1 for a small enemy, 2 for a normal one, 5 for a mini boss, 50 for " +
                 "pumpkin_boss_Z. 0 = none. Tools > 429 Game > Player > Set Up Level System fills it in where it's 0.")]
        [Min(0)]
        [SerializeField] private int exp;
        [Tooltip("Little gold EXP orbs fly from it into the player's chest when it dies, one per EXP point (EXP Orbs on " +
                 "'Player Level'). For the bugs; untick it for an enemy that isn't a bug (the pumpkin boss, the big pumpkin).")]
        [SerializeField] private bool expOrbs = true;

        [Header("PlayMaker")]
        [Tooltip("The FSM holding the enemy's health. Left empty, the FSM whose name ends in \"Health\".")]
        [SerializeField] private string healthFsm = "";
        [Tooltip("The float variable in that FSM that holds the health.")]
        [SerializeField] private string healthVariable = "health";
        [Tooltip("Sent to the enemy's FSMs on a hit that hurts, to play its hit reaction.")]
        [SerializeField] private string hitEvent = "Damage";
        [Tooltip("Sent to the enemy's FSMs on a hit too weak to hurt, to play its small shake.")]
        [SerializeField] private string weakHitEvent = "ShakeSmall";
        [Tooltip("The enemy's old collision-damage FSM, switched off so hits aren't counted twice. Empty = leave every FSM on.")]
        [SerializeField] private string oldDamageFsm = "Damage";

        [Header("Furniture")]
        [Tooltip("A piece of furniture or a prop (a book, a pumpkin, a weapon), not an enemy: only the player's hits count in full " +
                 "(a fist, or a thing they hold or just threw); falls, tumbles and things lying around that slide or drop " +
                 "into it count only Bump Share as hard. A launched player can land on it, the level-up burst pushes it like " +
                 "any loose thing, and it never gives EXP. Tools > 429 Game > Rooms > Set Up Breakable Furniture sets it.")]
        [SerializeField] private bool furniture;
        [Tooltip("Only the player's hits, throws and blasts hurt it (user, 2026-11-11: every pumpkin): knocks they didn't make " +
                 "(another pumpkin's pieces and candies, a bug bumping it, a stray blast) do nothing. Furniture the player " +
                 "holds or has just thrown still breaks on what it hits.")]
        [SerializeField] private bool playerHitsOnly;
        [Tooltip("Furniture only: how hard a bump from something the player isn't using counts (0.35 = a fall or a " +
                 "tumble hurts a little, only when it's hard).")]
        [Range(0f, 1f)]
        [SerializeField] private float bumpShare = 0.35f;
        [Tooltip("Furniture the player picks up and uses as a weapon (a chair): how hard its own knocks count while it's " +
                 "held or flying from a throw, so it lasts as a weapon (0.15 = only the hardest throws wear it down).")]
        [Range(0f, 1f)]
        [SerializeField] private float wieldedShare = 0.15f;
        [Tooltip("Furniture only: for this many seconds after it appears nothing hurts it, while the room is set up " +
                 "(it lands, and the things spawned on it drop into place).")]
        [Min(0f)]
        [SerializeField] private float settleSeconds = 2f;

        private readonly List<PlayMakerFSM> fsms = new();
        private FsmFloat health;
        private Knockback knockback;
        private NavMeshAgent agent;
        private SpiderBrain brain;
        // The pumpkin boss's brain, if this is it: within its Stun Guard its hits don't freeze it.
        private PumpkinBossBrain giant;
        // When each fist or thing may hurt it again (Hit Cooldown).
        private readonly Dictionary<UnityEngine.Object, float> nextHitBy = new();
        // The weapon in the hand whose hit counted in full last, and when (Other Hand Seconds).
        private WeaponPower lastFull;
        private float lastFullAt;
        // The hit freeze: its own, and until when the one running now holds it (a knock-back waits for it).
        private HitFreeze freezer;
        private float frozenUntil = -1f;
        private float nextFlinch;
        private bool dead;
        private float scaledUntil = -1f;
        private float scaledDistance = 1f;
        private float scaledHop = 1f;
        private float scaledStun;
        private Transform head;
        private bool headSearched;
        // Where the stun stars sit (a point on the head bone, in the middle of the face), how wide, and how far up the
        // face's top is from there.
        private Transform stunPoint;
        private float stunPointRing;
        private float stunPointLift;
        private float settledAt;
        // Its colliders, when some part has a Hit Zone (blasts and knock-outs find the part nearest them); and what the Hit
        // Zones' shares left over (a fifth of a 1 is no whole point yet: the fractions add up).
        private Collider[] zoneParts;
        private float zoneCarry;
        // Furniture the player can pick up (chairs, boxes).
        private XRGrabInteractable grab;

        // A hit this close to the head counts as on it: this share of the enemy's size, at least Min Head Reach metres.
        private const float HeadShare = 0.3f;
        private const float MinHeadReach = 0.12f;
        // A throw counts as in the face (a headshot) this far to the front of its body (share of half its depth) and
        // this high up it (share of its height).
        private const float FaceFront = 0.35f;
        private const float FaceUp = 0.4f;
        // A bug's own knock-back (Knock Back Distance), what a combo punch's distance is measured against.
        private const float BugKnockBack = 1.5f;

        /// <summary>Raised after every hit that hurts an enemy: the enemy, and what the hit did.</summary>
        public static event Action<EnemyHitDamage, HitResult> AnyHit;

        /// <summary>Raised for a hit too weak to hurt (but more than a touch), at most every Flinch Interval: the enemy.</summary>
        public static event Action<EnemyHitDamage> WeakHit;
        /// <summary>An enemy's health has run out (once each), however that happened.</summary>
        public static event Action<EnemyHitDamage> Died;

        /// <summary>What a hit came from (Last Hit Source): for the achievements and stats.</summary>
        public enum HitSource { None, Fist, Weapon, Thrown, Arrow, Blast, FairyBeam, Crush, Other }

        /// <summary>
        /// Set by the Fairy Beam around its damage tick, so the blast it makes counts as the beam's (Last Hit Source).
        /// </summary>
        public static bool BeamTick;

        /// <summary>
        /// Set by a magic candy around the hurt it adds to a hit (Chain Zap, ice, a shoved bug): Last Hit Secondary, no hit of
        /// the player's own.
        /// </summary>
        public static bool SecondaryHit;

        /// <summary>Set by Chain Zap around its own (with Secondary Hit): Last Hit Zap.</summary>
        public static bool ZapHit;

        /// <summary>
        /// Raised for every hit that would hurt an enemy, before its part's Hit Zone share is taken off: the enemy, the
        /// part (the collider the hit landed on; for a blast the one nearest its middle, for a knock-out the one nearest
        /// where it landed, those two only on an enemy with a Hit Zone; else null) and the hit at its FULL damage. The
        /// health then goes down by the part's share (Any Hit tells that, when it's a whole point or more). Last Hit By
        /// Player is already set. E.g. the pumpkin boss cracks its pumpkin butt by the full hits on it (user, 2026-11-11).
        /// </summary>
        public static event Action<EnemyHitDamage, Collider, HitResult> PartHit;

        /// <summary>The part the last hit landed on (one of its colliders, see Part Hit), or null.</summary>
        public Collider LastHitCollider { get; private set; }

        /// <summary>What the last hit came from (its Rigidbody, e.g. a chair), or null (a shot without one, a crush).</summary>
        public Rigidbody LastHitBody { get; private set; }

        /// <summary>Where the last hit touched it; none for a blast with a reach, or a crush.</summary>
        public Vector3? LastHitPoint { get; private set; }

        /// <summary>The last hit came out of another one (Secondary Hit): a zap jumping over, ice, a bump.</summary>
        public bool LastHitSecondary { get; private set; }

        /// <summary>The last hit was a Chain Zap jumping over (a secondary hit too): it wears a roach's shell a little.</summary>
        public bool LastHitZap { get; private set; }

        /// <summary>The most recent hit on this enemy, whether it hurt or not.</summary>
        public HitResult LastHit { get; private set; }

        /// <summary>
        /// The last of the player's hits that hurt it came down on it from above (a swing or a stamp on its back: touching
        /// its top, what hit it above), and when (Time.time; -1 before any). A bug killed so is flattened (Spider Brain).
        /// </summary>
        public bool LastHurtFromAbove { get; private set; }
        public float LastHurtAt { get; private set; } = -1f;

        /// <summary>When the player first hurt it (Time.time; -1 before): a mini boss killed fast after it may come back as
        /// its chaos version (Mini Boss Chaos's Fast Kill).</summary>
        public float FirstHurtByPlayerAt { get; private set; } = -1f;

        private void NoteHurtByPlayer() { if (FirstHurtByPlayerAt < 0f) FirstHurtByPlayerAt = Time.time; }

        /// <summary>Asked when the player's blow would take its last health: true leaves it on 1 health instead (a mini
        /// boss killed too fast, Spider Brain; it may have turned chaos with full health meanwhile).</summary>
        public Func<EnemyHitDamage, bool> SpareKillingBlow;

        /// <summary>Asked just before a hit that hurts takes its health (the hit, what hit it, whether it's the player's):
        /// gives the hit back, stronger on a soft spot (the Totem Tower's, Tower Weak Spot). Null: the hit as it is.</summary>
        public Func<EnemyHitDamage, HitResult, Collision, bool, HitResult> Precise;

        private void MaybeSpare(bool wasAlive)
        {
            if (wasAlive && health.Value <= 0f && SpareKillingBlow != null && SpareKillingBlow(this)) health.Value = Mathf.Max(health.Value, 1f);
        }

        /// <summary>
        /// The player's hit, blast or knock-out took the last of its health (false for a fall, a crush, a stage clean-up,
        /// a blast that wasn't theirs). Read it in Died, e.g. a mini boss's chaos rebirth.
        /// </summary>
        public bool KilledByPlayer { get; private set; }

        /// <summary>True once its health has run out (its body may still be playing the death).</summary>
        public bool IsDead => dead || (health != null && health.Value <= 0f);

        /// <summary>Its health now (-1 before its FSM is found), e.g. to tell unbreakable blocks (9999) apart.</summary>
        public float HealthLeft => health != null ? health.Value : -1f;

        /// <summary>A piece of furniture rather than an enemy (see Furniture in the Inspector).</summary>
        public bool IsFurniture => furniture;

        /// <summary>
        /// It shows its own pop where a hit hurts it (an enemy without Hide Hit Effect), so a fist shows no puff there.
        /// Room doors and the start pumpkin have Hide Hit Effect ticked: they keep the fist's puff.
        /// </summary>
        public bool ShowsOwnHitPop => !furniture && !hideHitEffect;

        /// <summary>
        /// Its death is a kill the player should feel (the kill thump): an enemy that gives EXP. Room doors and the start
        /// pumpkin give none, so breaking them doesn't thump.
        /// </summary>
        public bool CountsAsKill => !furniture && exp > 0;

        /// <summary>The EXP the player gets when it dies (set while the game runs, e.g. by the bonus round; not saved).</summary>
        public int Exp
        {
            get => exp;
            set => exp = Mathf.Max(0, value);
        }

        /// <summary>
        /// Set while the game runs (not saved): it dies without the player earning it (a Fall Edge), so no EXP and no
        /// orbs. See PlayerLevel.NoRewardFor.
        /// </summary>
        [NonSerialized] public bool noReward;

        /// <summary>
        /// Multiplies the damage it takes from hits, knock-outs and blasts (set while the game runs, not saved), e.g. 2
        /// while a bee boss's bomb ticks. 1 = as usual.
        /// </summary>
        [NonSerialized] public float damageTaken = 1f;

        /// <summary>
        /// Whether the last hit that hurt it (or tried to) was the player's: a fist, a thing they hold or just threw, a
        /// shot, their blast or knock-out. False for knocks they didn't make (a bug's or a box's blast, a prop tumbling
        /// into it). Read it in Any Hit, e.g. a kamikaze bee swatted out of its dive dies for the player's EXP only then.
        /// </summary>
        public bool LastHitByPlayer { get; private set; }

        /// <summary>
        /// What the last hit that hurt it (or tried to) came from: a fist (a punch, a flying fist, an uppercut's
        /// knock-out), a weapon in the player's hand (or this furniture swung), a thrown thing (or this furniture thrown),
        /// a light arrow, a blast, the Fairy Beam, a crush, or something else. For the achievements and stats: read it in
        /// Died. None until it's hit.
        /// </summary>
        public HitSource LastHitSource { get; private set; }

        /// <summary>Its Toughness (set while the game runs, e.g. for the white bug; not saved).</summary>
        public float Toughness
        {
            get => toughness;
            set => toughness = Mathf.Max(0.1f, value);
        }

        /// <summary>Gold EXP orbs fly from it when it dies: an enemy (not furniture) that gives EXP, with EXP Orbs ticked.</summary>
        public bool ShowsExpOrbs => expOrbs && !furniture && exp > 0 && !noReward;

        /// <summary>The middle of its body (its solid colliders, or its renderers), e.g. where its EXP orbs start.</summary>
        public Vector3 BodyCenter => TryGetBodyBounds(out var body) ? body.center : transform.position;

        /// <summary>How far a big hit knocks it back, in metres (e.g. less for a big spider).</summary>
        public float KnockBackDistance
        {
            get => knockBackDistance;
            set => knockBackDistance = Mathf.Max(0f, value);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AnyHit = null;
            WeakHit = null;
            Died = null;
            BeamTick = false;
            SecondaryHit = false;
            ZapHit = false;
            PartHit = null;
        }

        // Its Spider Brain, if it has one: with a Stun Guard the brain decides whether a knock-back may stop it. In
        // Awake, so a knock-back in the frame it spawns (a fist, a level-up burst) already asks it.
        private void Awake()
        {
            TryGetComponent(out brain);
            TryGetComponent(out giant);
        }

        private void OnEnable()
        {
            settledAt = furniture ? Time.time + settleSeconds : 0f;
            if (furniture && grab == null) TryGetComponent(out grab);
        }

        /// <summary>Nothing hurts it for this many seconds from now, e.g. a pumpkin room's pumpkins while they drop and land.</summary>
        public void SettleFor(float seconds) => settledAt = Mathf.Max(settledAt, Time.time + seconds);

        /// <summary>
        /// Only the player's hits, throws and blasts hurt it; knocks they didn't make (another pumpkin's flying pieces and
        /// candies, a bug bumping it) do nothing. A pumpkin room sets it on its pumpkins and its stage pumpkin (play test
        /// 2026-11-11: packed that tight, one broken pumpkin's pieces broke its neighbours in a chain, and hit the stage
        /// pumpkin).
        /// </summary>
        public bool PlayerHitsOnly { get => playerHitsOnly; set => playerHitsOnly = value; }

        /// <summary>Furniture the player is holding, or threw a moment ago: it's being used as a weapon.</summary>
        public bool InPlayersHands => HeldThings.InUse(grab);

        private HitSettings Settings => settings != null ? settings : HitSettings.Defaults;

        // In Start, so every PlayMakerFSM has set itself up in Awake first.
        private void Start()
        {
            GetComponents(fsms);
            PlayMakerFSM healthOwner = null;
            foreach (var fsm in fsms)
            {
                if (!string.IsNullOrEmpty(oldDamageFsm) && fsm.FsmName == oldDamageFsm) fsm.enabled = false;

                bool holdsHealth = string.IsNullOrEmpty(healthFsm) ? fsm.FsmName.EndsWith("Health") : fsm.FsmName == healthFsm;
                if (health == null && holdsHealth)
                {
                    health = fsm.FsmVariables.FindFsmFloat(healthVariable);
                    healthOwner = fsm;
                }
            }

            if (health == null)
                Debug.LogWarning($"[Hit Damage] '{name}' has no Health FSM with a \"{healthVariable}\" variable, so hits can't hurt it.", this);
            // A health FSM that's switched off (the pumpkin boss keeps its health in one) still shows its damage numbers.
            else if (!healthOwner.enabled) DamageNumbers.Watch(healthOwner, health);

            TryGetComponent(out agent);
            // Parts that take only a share of hits (Hit Zone): blasts and knock-outs look for the part nearest them.
            if (GetComponentsInChildren<HitZone>(true).Length > 0) zoneParts = GetComponentsInChildren<Collider>(true);
            // The hit pops are made ready once, by the first enemy, so the first hit doesn't stutter.
            if (!furniture && !hideHitEffect) Settings.WarmEffects();
        }

        // The Health FSM plays the death itself (it watches the health every frame); this only keeps the body still.
        private void Update()
        {
            if (!dead)
            {
                if (health == null || health.Value > 0f) return;
                Die();
            }
            HoldStill();
        }

        // The enemy's Rigidbody gets the collisions of all its colliders, so any part of it can be hit.
        private void OnCollisionEnter(Collision collision)
        {
            if (health == null || dead || Time.time < settledAt) return;
            // A thing on its way to the player's hand (Gentle Far Grab's ghost) hurts nothing, and isn't hurt (user
            // 2026-11-26: the broom smashed everything on its way to the hand).
            if (GentleFarGrab.OnTheWay(collision.rigidbody) || (TryGetComponent(out Rigidbody own) && GentleFarGrab.OnTheWay(own))) return;
            // What hit it: each one waits out its own Hit Cooldown (user, 2026-11-19: until then one shared wait ate a
            // left-right combo's second punch and two of a Triple Punch's three fists, with no number and no buzz).
            UnityEngine.Object hitter = collision.rigidbody != null ? collision.rigidbody : collision.collider;
            if (Time.time < NextHitBy(hitter)) return;

            float power = collision.relativeVelocity.magnitude * WeaponPower.Of(collision) / toughness;
            bool stray = false;
            // The player's hit: a fist, a thing they hold or just threw, or a shot.
            bool byPlayer = HeldThings.ByPlayer(collision);
            // (Furniture in the player's hands or just thrown by them: the hit is theirs too.)
            if (PlayerHitsOnly && !byPlayer && !(furniture && (InPlayersHands || WeaponPower.IsThrown(this)))) return;
            LastHitByPlayer = byPlayer;
            // The part it landed on (one of its colliders: the enemy's Rigidbody gets all their collisions).
            var part = collision.contactCount > 0 ? collision.GetContact(0).thisCollider : null;
            LastHitCollider = part;
            LastHitBody = collision.rigidbody;
            LastHitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : null;
            LastHitSecondary = LastHitZap = false;
            // Furniture takes its knocks from the player: a fist, or a thing they hold or just threw. Tumbling over,
            // landing, or a thing lying around falling or sliding into it hurts it only a little, and a chair the player
            // swings or throws wears down slowly.
            if (furniture)
            {
                if (InPlayersHands) power *= wieldedShare;
                else if (!byPlayer) power *= bumpShare;
            }
            // A mini boss shrugs off knocks the player didn't make (Stray Toughness): they hurt only when very hard, one
            // too weak to hurt doesn't even make it shake, and none knocks it back.
            else if (strayToughness > 1f && !byPlayer)
            {
                power /= strayToughness;
                stray = true;
            }
            // A thrown thing in the hit (what hit it, or this thing itself flying from a throw): a hard one counts the most.
            bool thrown = IsThrown(collision) || (furniture && WeaponPower.IsThrown(this));
            LastHitSource = SourceOf(collision, thrown, byPlayer);
            // Throw Power makes a throw count as hard sooner (a tree pumpkin bursts, a hit counts three times).
            if (thrown) power /= Game.Leveling.PlayerLevel.HardThrowShare;
            // A flying jab: the skill move, its hard hit one more (not twice).
            bool flyingFist = Fist.IsFlyingFist(collision.rigidbody);
            // The bonus a hard hit's or a smash's times leave alone: a throw's always, a held weapon's on the last giant.
            float flat = thrown ? WeaponPower.ThrowBonusOf(collision) : heldBonusOnce ? WeaponPower.HeldBonusOf(collision, heldPointsMultiplied) : 0f;
            float damage = heldBonusOnce ? WeaponPower.SwingDamageOf(collision) : WeaponPower.DamageOf(collision);
            var judged = Settings.Evaluate(power, damage, flat, thrown, flyingFist);
            var inHand = heldBonusOnce ? WeaponPower.InHand(collision) : null;
            bool otherHand = inHand != null && IsOtherHand(inHand);
            if (otherHand) judged = Tap(judged);
            // Every Hit Counts: the player's hit too soft to hurt (but more than a touch) takes its weapon's damage.
            if (everyHitCounts && byPlayer && !furniture && judged.Damage <= 0f && power >= MinFlinchPower)
                judged = new HitResult(power, Mathf.Max(1f, HitSettings.Whole(damage)), false);
            // A bare fist (no gloves on) only taps: 1, never a hard hit, no Hot Hands bonus (user, 2026-11-18).
            bool bare = Fist.IsBareFist(collision.rigidbody);
            if (bare) judged = Tap(judged);
            var hit = Taken(judged, byPlayer && !bare ? HotHandsBonus(collision) : 0);
            // A Fairy palm charge (Fairy Hand, user 2026-12-03): the player's next hit that hurts an enemy uses it all,
            // more damage and a longer stun.
            float charged = 0f;
            if (byPlayer && !furniture && hit.Damage > 0f && FairyHand.StoredCharge > 0f)
            {
                charged = FairyHand.SpendCharge(collision.contactCount > 0 ? collision.GetContact(0).point : transform.position);
                float times = FairyHandsSettings.Instance.DamageTimes(charged);
                hit = hit.WithDamage(Mathf.Max(hit.Damage + 1f, HitSettings.Whole(hit.Damage * times)));
            }
            // The Fairy's strength after she saved the player: last, once, on what the hit does. (1 stays 1: see below.)
            float plain = hit.Damage;
            hit = Boosted(hit, byPlayer);
            bool small = byPlayer && giant != null && plain == 1f && hit.Damage == 1f && TapsOne(collision);
            LastHit = hit;
            // Punches are the last resort (user, 2026-10-27): little damage, but every one shoves the enemy back and stuns
            // it; a flying jab shoves it much farther.
            bool punch = byPlayer && !furniture && knockBack && Fist.IsFistBall(collision.rigidbody);

            if (hit.Damage <= 0f)
            {
                if (!stray && power >= MinFlinchPower && Time.time >= nextFlinch)
                {
                    nextFlinch = Time.time + FlinchInterval;
                    Send(weakHitEvent);
                    WeakHit?.Invoke(this);
                    if (punch) PunchBack(Settings.PunchKnock(false, false), true);
                }
                return;
            }

            // A part that takes only a share (Hit Zone): Part Hit gets the full hit, the health loses the share. Under a
            // whole point so far, it landed but took nothing off yet: it waits out its cooldown like any hit and counts as a
            // light knock (no pop, no number).
            if (Precise != null) hit = Precise(this, hit, collision, byPlayer);
            hit = Zoned(hit, part);
            LastHit = hit;
            if (hit.Damage <= 0f)
            {
                WaitOut(hitter);
                Send(weakHitEvent);
                WeakHit?.Invoke(this);
                return;
            }

            bool wasAlive = health.Value > 0f;
            health.Value -= hit.Damage;
            // A fist's or an air blade's 1 on the giant: its share of the Fairy's strength is saved up, a point now and then. Only
            // off the health: the hit itself stays a 1 (its buzz, its stun, and whoever listens).
            if (small && wasAlive && hit.Damage == 1f) health.Value -= Game.Story.FairyBoost.SmallHit(this);
            LastHurtAt = Time.time;
            if (inHand != null && !otherHand) (lastFull, lastFullAt) = (inHand, Time.time);
            if (byPlayer && hit.Damage > 0f) NoteHurtByPlayer();
            if (byPlayer) MaybeSpare(wasAlive);
            // (Not a weapon's wear: the player hit the thing itself. One they swing keeps the wear rules.)
            if (byPlayer && (!InPlayersHands || Fist.IsFistBall(collision.rigidbody))) Game.Leveling.WeaponWear.RealHit(this);
            LastHurtFromAbove = byPlayer && FromAbove(collision);
            WaitOut(hitter);
            bool killed = wasAlive && health.Value <= 0f;
            // The hand behind it (a fist, or a hand holding what hit) buzzes as hard as it hurt.
            HitBuzz.Dealt(collision, hit.Damage);
            // The killing blow on an enemy: that hand gets one more, strong thump just after.
            if (killed && CountsAsKill) HitBuzz.Killed(collision, hit.Damage);
            // Its damage number (Damage Numbers watches the health) shows big.
            if (hit.IsBig) DamageNumbers.NoteBigHit(gameObject);
            // The killing blow still plays the hit reaction (sound and sparks); the Health FSM's death state switches
            // that FSM off later this frame.
            Send(hitEvent);
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
            // A small pop where it hurt (enemies only; by default only the player's hits, see the Hit Settings); a smash
            // crunches too.
            if (!furniture)
            {
                ShowHitEffect(at, hit, byPlayer);
                if (hit.IsSmash && byPlayer) Settings.PlaySmash(at);
            }
            // It blinks red (Hit Blink), whoever hurt it.
            BlinkRed(hit);
            if (health.Value <= 0f)
            {
                if (!dead) KilledByPlayer = byPlayer;
                Die();
                HoldStill();
            }
            // The player's hit stops it dead a moment (before any knock-back, which waits for it).
            if (byPlayer && !furniture) Freeze(hit, killed);
            // A held weapon's trick (user, 2026-11-20): its hit sound, and on every hit that hurts, its own stun (the frying
            // pan: dizzy stars) and knock-back (the baseball bat); a hard hit 1.5x, a smash farther still.
            var trick = byPlayer && !furniture ? WeaponPower.HeldTrick(collision) : null;
            if (trick != null) trick.PlayHitSound(at);
            bool tricked = trick != null && knockBack && !stray && (trick.StunSeconds > 0f || trick.KnockBackTimes > 0f);
            // A thrown thing that hurt it on the head: a headshot (it's knocked out, instead of the big hit's knock-back).
            bool headshot = !furniture && !stray && Settings.Headshots && IsThrown(collision) && (IsHead(at) || IsFace(at));
            if (headshot) Headshot();
            // A charged hit (Fairy Hand): knocked back and stunned for its charge's Stun Seconds, with stars (not bosses).
            else if (charged > 0f && knockBack && !stray)
            {
                scaledUntil = Time.time + 0.1f;
                scaledDistance = 1f + charged;
                scaledHop = 1f;
                scaledStun = Mathf.Max(knockBackStun, FairyHandsSettings.Instance.StunSeconds(charged));
                KnockBackFromPlayer();
                if (!dead && brain != null && !brain.IsBoss) ShowStunned(knockBackTime + scaledStun);
            }
            else if (tricked)
            {
                float hard = hit.IsBig ? 1.5f : 1f;
                float times = trick.KnockBackTimes > 0f ? trick.KnockBackTimes : 0.4f;
                scaledUntil = Time.time + 0.1f;
                scaledDistance = times * hard * (hit.IsSmash ? 1.5f : 1f);
                scaledHop = Mathf.Max(0.5f, times) * (hit.IsSmash ? 1.4f : 1f);
                scaledStun = Mathf.Max(knockBackStun, trick.StunSeconds * hard);
                KnockBackFromPlayer();
                // Any enemy it stuns sees stars (Knock Back shows them on mini bosses only).
                if (trick.StunSeconds > 0f && !dead && brain != null && !brain.IsBoss) ShowStunned(knockBackTime + scaledStun);
            }
            // Any punch that hurt knocks it back (a hard one farther, a smash farther still), for longer.
            else if (punch)
            {
                var knock = Settings.PunchKnock(true, hit.IsBig, flyingFist);
                PunchBack(hit.IsSmash ? Settings.SmashKnock(knock) : knock, !flyingFist);
            }
            // A big killing blow still knocks the body back: Knockback moves the agent itself, which works while it's held.
            // A smash throws it farther and higher, and it lies stunned longer.
            else if (hit.IsBig && knockBack && !stray)
            {
                if (hit.IsSmash)
                {
                    var knock = Settings.SmashKnock(new Vector3(1f, 1f, knockBackStun));
                    scaledUntil = Time.time + 0.1f;
                    scaledDistance = knock.x;
                    scaledHop = knock.y;
                    scaledStun = knock.z;
                }
                KnockBackFromPlayer();
            }
            AnyHit?.Invoke(this, hit);
        }

        // The hit blink (Hit Settings' Hit Blink): an enemy goes red a moment when it's hurt. Not furniture, nor a thing
        // with Hide Hit Effect ticked (a room door, the start pumpkin).
        private void BlinkRed(HitResult hit)
        {
            if (!furniture && !hideHitEffect) Settings.Blink(this, hit);
        }

        // The hit freeze (Hit Settings' Hit Freeze): it stops dead a moment, longer for a hard hit, a smash or a killing
        // blow; a knock-back that starts now waits for it.
        private void Freeze(HitResult hit, bool killed)
        {
            float seconds = Settings.FreezeSeconds(hit, killed);
            if (seconds <= 0f) return;
            // A mini boss stopped or guarded by an earlier hit isn't frozen again (its attack goes on); a killing blow is.
            if (!killed && !dead && brain != null && brain.StunProtected) return;
            // The pumpkin boss within its Stun Guard: its moves keep their timing.
            if (!killed && !dead && giant != null && giant.StunProtected) return;
            if (freezer == null && !TryGetComponent(out freezer)) freezer = gameObject.AddComponent<HitFreeze>();
            if (freezer.Freeze(seconds, Settings.FreezeRest, killed)) frozenUntil = freezer.FrozenUntil;
        }

        // A hit that hurts, on this part: Part Hit hears the full hit, then the part's Hit Zone share of its damage is what
        // the health loses. Whole numbers: the fraction left over is kept for the next hit on a zone (five punches of 1 on a
        // fifth zone take 1 off). No Hit Zone: the hit as it is.
        private HitResult Zoned(HitResult hit, Collider part)
        {
            if (hit.Damage <= 0f) return hit;
            PartHit?.Invoke(this, part, hit);
            float share = HitZone.ShareOf(part);
            if (share >= 1f) return hit;
            zoneCarry += hit.Damage * share;
            float dealt = Mathf.Floor(zoneCarry + 0.0001f);
            zoneCarry = Mathf.Max(0f, zoneCarry - dealt);
            return dealt > 0f ? hit.WithDamage(dealt) : new HitResult(hit.Power, 0f, false);
        }

        // The part nearest a point (a blast's middle, where a knock-out landed), on an enemy with a Hit Zone; else null.
        private Collider NearestPart(Vector3 point)
        {
            if (zoneParts == null) return null;
            Collider best = null;
            float bestSqr = float.MaxValue;
            foreach (var part in zoneParts)
            {
                if (part == null || !part.enabled || part.isTrigger || !part.gameObject.activeInHierarchy) continue;
                // (Closest Point needs a convex shape.)
                if (part is MeshCollider mesh && !mesh.convex) continue;
                float sqr = (part.ClosestPoint(point) - point).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; best = part; }
            }
            return best;
        }

        private float NextHitBy(UnityEngine.Object hitter) => hitter != null && nextHitBy.TryGetValue(hitter, out float at) ? at : 0f;

        // The other hand's weapon, just after a full hit by the first one's (two weapons, one the legendary sword).
        private bool IsOtherHand(WeaponPower weapon) =>
            lastFull != null && lastFull != weapon && Time.time < lastFullAt + otherHandSeconds &&
            (weapon.IsLegendarySword || lastFull.IsLegendarySword);

        // This hitter may hurt it again after Hit Cooldown; the ones long done are forgotten.
        private void WaitOut(UnityEngine.Object hitter)
        {
            if (hitter == null) return;
            if (nextHitBy.Count > 16)
            {
                var done = new List<UnityEngine.Object>();
                foreach (var pair in nextHitBy)
                {
                    if (pair.Key == null || pair.Value < Time.time) done.Add(pair.Key);
                }
                foreach (var key in done) nextHitBy.Remove(key);
            }
            nextHitBy[hitter] = Time.time + hitCooldown;
        }

        // A punch's knock-back (Hit Settings' Punch Knock: the distance and hop as shares, the stun in seconds). Combo: the
        // fist's own punch, its distance a share of Fist.ComboReach (the flying jab's old reach, kept as it was when jabs
        // started flying their own size: user, 2026-11-10); an enemy heavier than a bug (a smaller Knock Back Distance,
        // e.g. a boss) goes that much less.
        private void PunchBack(Vector3 knock, bool combo)
        {
            if (knock.x <= 0f) return;
            scaledUntil = Time.time + 0.1f;
            scaledDistance = combo ? knock.x * Fist.ComboReach / BugKnockBack : knock.x;
            scaledHop = knock.y;
            scaledStun = Mathf.Max(knockBackStun, knock.z);
            KnockBackFromPlayer();
        }

        // The hit's damage times Damage Taken, plus Hot Hands' bonus (an overheated hand hits harder: its punches and
        // throws). Whole numbers.
        private HitResult Taken(HitResult hit, int hotBonus)
        {
            if (hit.Damage <= 0f) return hit;
            float damage = Mathf.Max(1f, HitSettings.Whole(hit.Damage * damageTaken) + hotBonus);
            return damage == hit.Damage ? hit : hit.WithDamage(damage);
        }

        // The player's hit with the strength the Fairy left them (Fairy Boost), a whole number, never less than it was.
        private static HitResult Boosted(HitResult hit, bool byPlayer)
        {
            if (!byPlayer || hit.Damage <= 0f) return hit;
            float damage = Mathf.Max(hit.Damage, HitSettings.Whole(Game.Story.FairyBoost.On(hit.Damage)));
            return damage == hit.Damage ? hit : hit.WithDamage(damage);
        }

        // A fist, or a sword's air blade.
        private static bool TapsOne(Collision collision)
        {
            var source = collision.rigidbody;
            return Fist.IsFistBall(source) || Fist.IsFlyingFist(source) || (source != null && source.TryGetComponent<Game.Weapons.AirBlade>(out _));
        }

        // A bare fist's hit (Fist.IsBareFist) and the other hand's weapon: 1 if it hurt at all, never a hard one.
        private static HitResult Tap(HitResult hit) => hit.Damage > 0f ? new HitResult(hit.Power, 1f, false) : hit;

        // Hot Hands' bonus is for punches (the fist's own and flying ones) and throws (user, 2026-10-28): not for a weapon
        // in the hand, a shot, or a blast; and only from the hand that's hot (user, 2026-11-01).
        private static int HotHandsBonus(Collision collision)
        {
            var source = collision.rigidbody;
            if (Fist.IsFistBall(source) || Fist.IsFlyingFist(source)) return HotHands.BonusFor(Fist.OwnerOf(source));
            return IsThrown(collision) ? HotHands.BonusForThrower(HeldThings.ThrownBy(source)) : 0;
        }

        /// <summary>
        /// What a collision does by the one rule, as on an enemy of this Toughness: its power (hit speed x the weapon's
        /// Power / Toughness, a throw counting harder with Throw Power) and its whole damage (the weapon's Damage, more for
        /// a hard hit), plus Hot Hands' bonus for the player's punches and throws. For things that use the rule for
        /// something other than health (a laughing pumpkin's stamina). By Player: the player made it. Speed: as fast as this
        /// instead of the collision's own speed (a head that hops into a thing brings half of it: Chase Head).
        /// </summary>
        public static HitResult Judge(Collision collision, float toughness, HitSettings settings, out bool byPlayer, float speed = -1f)
        {
            settings = settings != null ? settings : HitSettings.Shared;
            byPlayer = HeldThings.ByPlayer(collision);
            float power = (speed >= 0f ? speed : collision.relativeVelocity.magnitude) * WeaponPower.Of(collision) / Mathf.Max(0.1f, toughness);
            bool thrown = IsThrown(collision);
            if (thrown) power /= Game.Leveling.PlayerLevel.HardThrowShare;
            var hit = settings.Evaluate(power, WeaponPower.DamageOf(collision), thrown ? WeaponPower.ThrowBonusOf(collision) : 0f, thrown, Fist.IsFlyingFist(collision.rigidbody));
            // A bare fist (no gloves on) only taps (user, 2026-11-18).
            if (Fist.IsBareFist(collision.rigidbody)) return Tap(hit);
            int bonus = hit.Damage > 0f && byPlayer ? HotHandsBonus(collision) : 0;
            return Boosted(bonus == 0 ? hit : hit.WithDamage(hit.Damage + bonus), byPlayer);
        }

        /// <summary>
        /// A blast at Center reaching Radius (the one rule, with more push than damage): its Damage in the middle, less
        /// towards the edge (Hit Settings' Blasts), divided by the Toughness like a hit's and made whole; it throws an enemy
        /// away from the middle and stuns it. By Player: the player's blast (a grenade, a Boong, an exploding punch); any
        /// other counts as a knock the player didn't make (Stray Toughness; furniture's Bump Share). Plays the hit reaction,
        /// or the flinch if it did no damage. No Hot Hands bonus. Strength In It: the damage comes from a hit that had the
        /// Fairy's strength already (Chain Zap). True if it hurt.
        /// </summary>
        public bool TakeBlast(float damage, Vector3 center, float radius, bool byPlayer, bool strengthInIt = false)
        {
            if (health == null || dead || Time.time < settledAt) return false;
            if (PlayerHitsOnly && !byPlayer) return false;
            LastHitByPlayer = byPlayer;
            LastHitSource = BeamTick ? HitSource.FairyBeam : HitSource.Blast;
            LastHitPoint = radius <= 0.01f ? center : null;
            LastHitSecondary = SecondaryHit;
            LastHitZap = ZapHit;

            float edge = radius > 0f ? Mathf.Clamp01(DistanceFrom(center) / radius) : 0f;
            float share = 1f;
            bool stray = false;
            if (furniture)
            {
                if (!byPlayer) share = bumpShare;
            }
            else if (!byPlayer && strayToughness > 1f)
            {
                share = 1f / strayToughness;
                stray = true;
            }
            // (The Fairy's strength too, before the one rounding; not on what the player holds: that's wear.)
            float dealt = damage * share * damageTaken;
            if (byPlayer && !InPlayersHands && !strengthInIt) dealt = Game.Story.FairyBoost.On(dealt);
            float amount = Settings.BlastDamage(dealt, edge, toughness);
            // A blast hits no one part: the one nearest its middle counts (its Hit Zone, Part Hit).
            var part = NearestPart(center);
            LastHitCollider = part;
            var hit = Zoned(new HitResult(0f, amount, false), part);
            amount = hit.Damage;
            LastHit = hit;

            if (amount <= 0f)
            {
                if (!stray)
                {
                    Send(weakHitEvent);
                    WeakHit?.Invoke(this);
                }
            }
            else
            {
                bool wasAlive = health.Value > 0f;
                health.Value -= amount;
                if (byPlayer && amount > 0f) NoteHurtByPlayer();
                if (byPlayer) MaybeSpare(wasAlive);
                if (byPlayer && !InPlayersHands) Game.Leveling.WeaponWear.RealHit(this);
                Send(hitEvent);
                BlinkRed(hit);
                if (health.Value <= 0f)
                {
                    // Killed by a blast that wasn't the player's: they didn't earn it (no EXP, no orbs).
                    if (!byPlayer) noReward = true;
                    if (!dead) KilledByPlayer = byPlayer;
                    Die();
                    HoldStill();
                }
                // The player's blast stops it dead a moment too (before it's thrown).
                if (byPlayer && !furniture) Freeze(hit, wasAlive && health.Value <= 0f);
            }
            if (!furniture && !stray) BlastBack(center, edge);
            if (amount > 0f) AnyHit?.Invoke(this, hit);
            return amount > 0f;
        }

        // Thrown away from the blast's middle (Hit Settings' Blast Knock Back), less the farther out it was.
        private void BlastBack(Vector3 center, float edge)
        {
            if (!knockBack) return;
            var knock = Settings.BlastKnock(edge);
            if (knock.x <= 0f) return;
            if (!dead && brain != null && !brain.TryStun(knockBackTime + knock.z)) return;
            if (knockback == null && !TryGetComponent(out knockback)) knockback = gameObject.AddComponent<Knockback>();
            knockback.Push(center, knockBackDistance * knock.x, knockBackTime, knockBackHop * knock.y, Mathf.Max(knockBackStun, knock.z));
            knockback.Hold(frozenUntil);
            // A mini boss's Stun Cap: the whole stop (freeze, flight and stand) fits in it, and so do its stars.
            if (!dead && brain != null) knockback.FitWithin(brain.StunEndBy);
            if (!dead && brain != null && brain.IsBoss) ShowStunned(Mathf.Min(knockBackTime + knock.z, knockback.EndsAt - Time.time));
        }

        // How far its body is from a point (0 inside it).
        private float DistanceFrom(Vector3 point)
        {
            return TryGetBodyBounds(out var body) ? Mathf.Sqrt(body.SqrDistance(point)) : Vector3.Distance(transform.position, point);
        }

        // In its face: the front third of its body, from its middle up (small bugs' head bones sit mid-body, and a throw
        // at the face lands on their front legs).
        private bool IsFace(Vector3 point)
        {
            if (!TryGetBodyBounds(out var body)) return false;
            var forward = transform.forward;
            float frontExtent = Vector3.Dot(body.extents, new Vector3(Mathf.Abs(forward.x), Mathf.Abs(forward.y), Mathf.Abs(forward.z)));
            float front = Vector3.Dot(point - body.center, forward) / Mathf.Max(0.01f, frontExtent);
            float up = (point.y - body.min.y) / Mathf.Max(0.01f, body.size.y);
            return front >= FaceFront && up >= FaceUp;
        }

        // Came down on it from above: at one of the points where they touch, the surface faces up or down (within 60
        // degrees; which way Unity's contact normal points doesn't matter), and what hit it is above that point.
        private static bool FromAbove(Collision collision)
        {
            var hitter = collision.rigidbody != null ? collision.rigidbody.worldCenterOfMass : collision.transform.position;
            for (int i = 0; i < collision.contactCount; i++)
            {
                var contact = collision.GetContact(i);
                if (Mathf.Abs(contact.normal.y) >= 0.5f && hitter.y > contact.point.y) return true;
            }
            return false;
        }

        // Let go a moment ago and still flying: a throw (not a fist, not a weapon in the hand, not a shot).
        // What hit it (Last Hit Source): a fist, a thrown thing, a light arrow, a weapon in the player's hand, or else.
        private HitSource SourceOf(Collision collision, bool thrown, bool byPlayer)
        {
            var rb = collision.rigidbody;
            if (Fist.IsFistBall(rb) || Fist.IsFlyingFist(rb)) return HitSource.Fist;
            if (thrown) return HitSource.Thrown;
            if (rb != null && rb.TryGetComponent<Game.Weapons.LightArrow>(out _)) return HitSource.Arrow;
            if (furniture && InPlayersHands) return HitSource.Weapon;
            if (rb != null && rb.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(out var held) && held.isSelected)
                return HitSource.Weapon;
            return byPlayer ? HitSource.Other : HitSource.None;
        }

        private static bool IsThrown(Collision collision)
        {
            var source = collision.rigidbody;
            return source != null && source.TryGetComponent<XRGrabInteractable>(out var thrown) && !thrown.isSelected &&
                   HeldThings.InUse(thrown);
        }

        // Its words and bonk, the bonus EXP, and the knock-out (no extra damage; a dead body is just thrown back).
        private void Headshot()
        {
            var head = FindHeadPoint();
            Settings.PlayHeadshot(head);
            if (Settings.HeadshotExp > 0f && exp > 0 && !noReward) Game.Leveling.PlayerLevel.AddExp(Settings.HeadshotExp);
            var push = Settings.HeadshotPush;
            if (dead) KnockBack(push.x, push.y);
            else KnockOut(0f, push.x, push.y, Settings.HeadshotStunSeconds);
        }

        // Where its head is (its "Head" child), or the top of its body.
        private Vector3 FindHeadPoint()
        {
            if (!headSearched)
            {
                headSearched = true;
                head = FindHead();
            }
            if (head != null) return head.position;
            return TryGetBodyBounds(out var body) ? new Vector3(body.center.x, body.max.y, body.center.z) : transform.position;
        }

        // Its health has run out, however that happened: the player gets its EXP, once (not when No Reward is set).
        private void Die()
        {
            if (dead) return;
            dead = true;
            if (exp > 0 && !noReward) Game.Leveling.PlayerLevel.AddExp(exp);
            Game.VFX.StunStars.Hide(transform);
            Died?.Invoke(this);
        }

        // Every frame once dead, in case an FSM that's still running sets the agent walking again.
        private void HoldStill()
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

            if (!agent.isStopped)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            agent.velocity = Vector3.zero;
        }

        /// <summary>
        /// Knocks it back away from the player as a big hit does, whatever the hit did, e.g. a fist's uppercut: this
        /// many times as far, hopping this many times as high. Not if Knock Back is off (bosses that stand their ground).
        /// </summary>
        public void KnockBack(float distanceScale = 1f, float hopScale = 1f)
        {
            if (!knockBack) return;
            // A big hit landing in the same moment keeps these, whichever of the two comes first.
            scaledUntil = Time.time + 0.1f;
            scaledDistance = distanceScale;
            scaledHop = hopScale;
            scaledStun = knockBackStun;
            KnockBackFromPlayer();
        }

        /// <summary>
        /// Crushed by something heavy rolling over it or landing on it (the pumpkin boss's giant pumpkin butt, user
        /// 2026-11-11: "crush stuffs on hit path"): all its health goes at once, as from above (a bug is squashed flat), and
        /// its hit reaction and its death or break play as for any killing blow. No knock-back, and no EXP (not the
        /// player's doing). True if it was still standing.
        /// </summary>
        public bool Crush()
        {
            if (health == null || dead || health.Value <= 0f) return false;
            LastHitByPlayer = false;
            LastHitSource = HitSource.Crush;
            LastHitCollider = null;
            LastHitBody = null;
            LastHitPoint = null;
            LastHitSecondary = LastHitZap = false;
            LastHurtFromAbove = true;
            LastHurtAt = Time.time;
            noReward = true;
            var hit = new HitResult(0f, Mathf.Max(1f, health.Value), true);
            LastHit = hit;
            health.Value = 0f;
            Send(hitEvent);
            Die();
            HoldStill();
            AnyHit?.Invoke(this, hit);
            return true;
        }

        /// <summary>
        /// A knock-out blow, e.g. a fist's uppercut to the head: an extra hit of this power on top of the one that just
        /// landed (Toughness still counts), then it's knocked back this many times as far and hopping this many times as
        /// high, and lies stunned for this many seconds (enemies with Knock Back off only take the damage). Damage Scale
        /// multiplies its damage like a weapon's Damage (WeaponPower.DamageOf the punch, e.g. 2 under the Elon Boong).
        /// At: where the blow landed, for the big hit pop (none if not given). True if the blow did damage.
        /// </summary>
        public bool KnockOut(float power, float distanceScale, float hopScale, float stunSeconds, float damageScale = 1f,
            Vector3? at = null)
        {
            if (health == null || dead || furniture) return false;
            // A knock-out is always the player's (a fist's uppercut, a thrown thing's headshot or splat).
            LastHitByPlayer = true;
            // A thrown thing's knock-out already set Thrown in its own hit; else it's a fist's uppercut.
            if (LastHitSource != HitSource.Thrown) LastHitSource = HitSource.Fist;

            // No Hot Hands bonus: the punch that landed it already had it. The part nearest where it landed counts (its Hit
            // Zone, Part Hit).
            var part = at.HasValue ? NearestPart(at.Value) : null;
            LastHitCollider = part;
            LastHitPoint = at;
            LastHitSecondary = LastHitZap = false;
            var hit = Zoned(Boosted(Taken(Settings.Evaluate(power / toughness, damageScale), 0), true), part);
            bool hurt = hit.Damage > 0f;
            if (hurt)
            {
                bool wasAlive = health.Value > 0f;
                health.Value -= hit.Damage;
                NoteHurtByPlayer();
                MaybeSpare(wasAlive);
                // A knock-out blow's damage number shows big, and so does its pop.
                DamageNumbers.NoteBigHit(gameObject);
                Send(hitEvent);
                var big = new HitResult(hit.Power, hit.Damage, true, hit.IsSmash);
                BlinkRed(big);
                if (at.HasValue)
                {
                    ShowHitEffect(at.Value, big, true);
                    if (hit.IsSmash) Settings.PlaySmash(at.Value);
                }
                if (health.Value <= 0f)
                {
                    if (!dead) KilledByPlayer = true;
                    Die();
                    HoldStill();
                }
                // It stops dead a moment, as a hard hit does, before it flies.
                Freeze(big, wasAlive && health.Value <= 0f);
                AnyHit?.Invoke(this, hit);
            }

            if (!knockBack) return hurt;
            scaledUntil = Time.time + 0.1f;
            scaledDistance = distanceScale;
            scaledHop = hopScale;
            scaledStun = Mathf.Max(knockBackStun, stunSeconds);
            KnockBackFromPlayer();
            return hurt;
        }

        /// <summary>
        /// Whether a point on it is on its head: near its head (the child named "Head"), or, for an enemy without one,
        /// in the top or the front part of its body.
        /// </summary>
        public bool IsHead(Vector3 point)
        {
            if (!headSearched)
            {
                headSearched = true;
                head = FindHead();
            }
            if (!TryGetBodyBounds(out var body)) return head != null;

            float size = Mathf.Max(body.size.x, Mathf.Max(body.size.y, body.size.z));
            if (head != null)
            {
                float reach = Mathf.Max(MinHeadReach, size * HeadShare);
                return (point - head.position).sqrMagnitude <= reach * reach;
            }

            var forward = transform.forward;
            float frontExtent = Vector3.Dot(body.extents, new Vector3(Mathf.Abs(forward.x), Mathf.Abs(forward.y), Mathf.Abs(forward.z)));
            float front = Vector3.Dot(point - body.center, forward) / Mathf.Max(0.01f, frontExtent);
            float up = (point.y - body.min.y) / Mathf.Max(0.01f, body.size.y);
            return front > 0.4f || up > 0.7f;
        }

        // A point riding on the head bone in the middle of the face (its eye and jaw bones), with a ring as wide as the
        // face. False when the head has no such bones.
        private bool MakeStunPoint()
        {
            var face = new List<Vector3>();
            foreach (var bone in head.GetComponentsInChildren<Transform>(true))
            {
                if (bone == head) continue;
                if (bone.name.StartsWith("Eye", StringComparison.OrdinalIgnoreCase) ||
                    bone.name.StartsWith("Jaw", StringComparison.OrdinalIgnoreCase)) face.Add(bone.position);
            }
            if (face.Count == 0) return false;
            var middle = Vector3.zero;
            foreach (var at in face) middle += at;
            middle /= face.Count;
            float spread = 0f, top = middle.y;
            foreach (var at in face)
            {
                spread = Mathf.Max(spread, new Vector2(at.x - middle.x, at.z - middle.z).magnitude);
                top = Mathf.Max(top, at.y);
            }
            stunPointRing = Mathf.Clamp(spread * 1.6f, 0.05f, 0.16f);
            stunPointLift = top - middle.y;
            stunPoint = new GameObject("Stun Point").transform;
            stunPoint.SetParent(head, false);
            stunPoint.position = middle;
            return true;
        }

        private Transform FindHead()
        {
            Transform contains = null;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t == transform) continue;
                if (string.Equals(t.name, "Head", StringComparison.OrdinalIgnoreCase)) return t;
                if (contains == null && t.name.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0) contains = t;
            }
            return contains;
        }

        // Its solid colliders together (its renderers if it has none).
        private bool TryGetBodyBounds(out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (var c in GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                if (any) bounds.Encapsulate(c.bounds);
                else bounds = c.bounds;
                any = true;
            }
            if (any) return true;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (any) bounds.Encapsulate(r.bounds);
                else bounds = r.bounds;
                any = true;
            }
            return any;
        }

        /// <summary>
        /// Shows the hit pop at a point, e.g. where a bee's wings come off: the big one if Big. Not on furniture, nor on
        /// an enemy with Hide Hit Effect ticked.
        /// </summary>
        public void PlayHitEffect(Vector3 at, bool big)
        {
            ShowHitEffect(at, new HitResult(0f, big ? 5f : 1f, big), true);
        }

        private void ShowHitEffect(Vector3 at, HitResult hit, bool byPlayer)
        {
            if (furniture || hideHitEffect || !Settings.ShowsEffect(hit, byPlayer)) return;
            Settings.PlayEffect(at, hit, hitEffectSize > 0f ? hitEffectSize : 1f, this);
        }

        private void KnockBackFromPlayer()
        {
            var eyes = Camera.main;
            if (eyes == null) return;

            bool scaled = Time.time < scaledUntil;
            float stun = scaled ? scaledStun : knockBackStun;
            // A boss with a Stun Guard shrugs it off while its guard is up (the hit's damage already counted). A killing
            // blow still throws the body.
            if (!dead && brain != null && !brain.TryStun(knockBackTime + stun)) return;
            if (knockback == null && !TryGetComponent(out knockback)) knockback = gameObject.AddComponent<Knockback>();
            knockback.Push(eyes.transform.position, knockBackDistance * (scaled ? scaledDistance : 1f), knockBackTime,
                knockBackHop * (scaled ? scaledHop : 1f), stun);
            // A hit freeze running now: it stops dead first, then flies.
            knockback.Hold(frozenUntil);
            // A mini boss's Stun Cap: the whole stop (freeze, flight and stand) fits in it, and so do its stars.
            if (!dead && brain != null) knockback.FitWithin(brain.StunEndBy);
            // A mini boss knocked back and stunned sees stars until it's back on its feet.
            if (!dead && brain != null && brain.IsBoss) ShowStunned(Mathf.Min(knockBackTime + stun, knockback.EndsAt - Time.time));
        }

        /// <summary>
        /// Stars circling over its head for this many seconds (Hit Settings' Stun Stars), e.g. a mini boss knocked back and
        /// stunned, or the pumpkin boss dizzy. Head: the bone to follow (left empty: its "Head" child, or itself). Lift and
        /// Radius, in metres: how far above the head and how wide (below 0: worked out from its body).
        /// </summary>
        public void ShowStunned(float seconds, Transform head = null, float lift = -1f, float radius = -1f)
        {
            if (lift >= 0f && radius > 0f && head != null)
            {
                if (Settings.StunStars != null && seconds > 0f && !dead)
                    Game.VFX.StunStars.Show(Settings.StunStars, transform, head, lift, radius, seconds);
                return;
            }
            var prefab = Settings.StunStars;
            if (prefab == null || seconds <= 0f || dead) return;
            if (head == null)
            {
                if (!headSearched)
                {
                    headSearched = true;
                    this.head = FindHead();
                }
                head = this.head != null ? this.head : transform;
            }
            // On its head (user, 2026-10-27), and only its head (2026-10-29: "make it smaller, don't let the circle run over
            // its back"): the head bone sits at the neck, so the ring goes over the face (its eye and jaw bones), as wide
            // as the face, floating just over it. Without them, over the head bone; without a head bone, over its body.
            float width = 0.3f, top = transform.position.y;
            if (TryGetBodyBounds(out var body))
            {
                width = body.extents.x;
                top = body.max.y;
            }
            if (head != transform && (stunPoint != null || MakeStunPoint()))
            {
                float ringOnFace = stunPointRing * Settings.StunStarsSize;
                Game.VFX.StunStars.Show(prefab, transform, stunPoint, stunPointLift + ringOnFace * 0.7f, ringOnFace, seconds);
                return;
            }
            float ring = Mathf.Clamp(width * 0.45f, 0.14f, 0.45f) * Settings.StunStarsSize;
            float over = head != transform ? ring * 0.9f : Mathf.Max(0f, top - head.position.y) + ring * 0.35f;
            Game.VFX.StunStars.Show(prefab, transform, head, over, ring, seconds);
        }

        private void Send(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return;

            foreach (var fsm in fsms)
            {
                if (fsm != null && fsm.enabled) fsm.SendEvent(eventName);
            }
        }
    }
}
