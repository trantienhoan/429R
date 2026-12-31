using System;
using System.Collections.Generic;
using Game.Combat;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FsmFloat = HutongGames.PlayMaker.FsmFloat;
using FsmVariables = HutongGames.PlayMaker.FsmVariables;
using Random = UnityEngine.Random;

namespace Game.Enemies
{
    /// <summary>
    /// A smarter spider, in place of the old "Spider" FSM. It wanders until it sees the player (within Sight Range, not
    /// through walls) or hears them (within Hear Range), and tells the spiders around it. Then it skitters in, in short
    /// bursts, and circles at a distance; only Max Attackers spiders attack at a time, the rest wait their turn. An
    /// attack starts with a wind-up (it rears up: the player's chance to step back or block), then it picks one of its
    /// Attacks that fits the distance, lunges and bites. The bite only hurts if its mouth actually touches the player's
    /// body collider; a weapon held in the way, or a fist, blocks it (a held thing takes the bite instead, losing health
    /// by how hard it would have hurt: Block Wear Per; a bare fist stops only half: Fist Block Share). An attack can also
    /// slow the player's walking for a
    /// moment when it lands (Slow Player To, e.g. the cockroach's face leap). Afterwards it backs off and circles again.
    /// A hit makes it flinch (not again for Flinch Cooldown; with a Stun Guard nothing stops it again for that many
    /// seconds after any stop, so a boss can't be stun-locked); low on health it runs away once.
    /// Size picks Small, Normal or Boss (or one at random by Weight): each has its own size range, health, speed and
    /// bite. It can first play an appearing animation (e.g. climbing out of the ground) before it does anything.
    /// While it waits for its turn it may shoot a web ball (Web Shot) that hurts the player and adds web to them (a full
    /// web slows them and stops teleporting for a while: Player Web). A flier (Flies,
    /// e.g. the bee) flies at heights the brain sets (its animations stay at the root): it circles up high, dives to the
    /// player's chest to sting whenever it's ready (no waiting for a turn), and after a sting, a hit or a dodge goes
    /// back up, flies around a little and dives again. Low on health it loses its wings, drops to the floor and from
    /// then on walks like a spider, but still attacks without waiting for a turn (Flying section). A flying boss that
    /// Stays High (the bee bosses) keeps up there instead, shooting its Web Shot (a poison sting), and dives only now and
    /// then (Bee tactics). A flier with a Kamikaze Chance (the normal bees) never dives the usual way: it stays up and
    /// shoots that sting too, and about one attack in six is a suicide dive that blows up on the player (Kamikaze dives).
    /// Once its dodge
    /// animations are added it dodges swings (back) and things thrown or shot at it (to the side), now and then.
    /// Health, death and hits stay with its Health FSM and Enemy Hit Damage. It sends events to its own FSMs (Noticed,
    /// Attack, Bite, Blocked, Missed, Flinch, WeakFlinch, Flee, CallMinions, Died) for sounds and effects made in
    /// PlayMaker, and when it dies it can set bools in other FSMs, like the old bosses' Set Fsm Variable (e.g.
    /// BigSpiderDown in an EnemyManager).
    /// A mini boss's attacks are unstoppable (Unstoppable Attacks): once it winds up, punches and blocks don't stop it,
    /// and they hurt less to make up for it.
    /// A boss with a Minion (Calling minions) calls for help once, low on health or as it runs away: the enemies around
    /// it come for the player and its minions come out around it (with Minions Fill Limit, as many as the Enemy Limit
    /// has room for). A mini boss (Aggressive Boss) hunts the player down from the moment it's out, never waits its turn
    /// and never circles; the others make way for it.
    /// A boss with a Special Move uses it low on health (Special Below Health), and again every Special Cooldown: it
    /// gets away from the player, then either rears up and charges in a straight line through where they stand (Bull
    /// Charge: a hit throws them high and far and hurts a lot; a step aside or a teleport dodges it), or makes and spits
    /// a giant web ball that webs them at once (Giant Web). Nothing stops it while it does. A charge knocks the bugs
    /// in its way flying. Or it becomes a Ticking Bomb: it flashes and beeps, faster and faster, while it keeps after the
    /// player, taking double damage meanwhile, and Bomb Seconds later blows up (killed first, it doesn't).
    /// Now and then (Anomaly Chance; 0.003 = about 1 in 333) a bug appears as the rare white one, always a small white cockroach (a
    /// spider or bee becomes one, Anomaly Body): it never bites, only runs, fast, among the other bugs and from tree
    /// pumpkin to tree pumpkin, always keeping away from the player; one good throw kills it (Anomaly Health), for the
    /// Candy Helmet for a few seconds. After
    /// Anomaly Lifetime it dives into the closest tree pumpkin and is gone.
    /// A cockroach low on health may hide in a tree pumpkin instead of running away (Hiding in pumpkins): it rots black
    /// and bursts into small roaches (Rotting Pumpkin).
    /// With Target on Tagged Object it ignores the player and goes for the nearest object with that tag instead (the
    /// tree spiders: the PumpkinTree, whose Damage FSM its bites hurt). Code can also switch it between the player and an
    /// object while it runs (Go For: the PlayGround's cauldron defence; a Bite Target on the object takes the bites).
    /// Goes on the spider's root, next to its NavMesh Agent; Tools > 429 Game > Enemies > Set Up Smarter Spider adds it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public partial class SpiderBrain : MonoBehaviour
    {
        /// <summary>Which sizes of spider (for attacks only some sizes use).</summary>
        [Flags]
        public enum Sizes
        {
            Small = 1,
            Normal = 2,
            Boss = 4,
        }

        /// <summary>One way of attacking. The spider picks one each time its wind-up ends.</summary>
        [Serializable]
        public class AttackMove
        {
            [Tooltip("Just a name, for you.")]
            public string name = "Bite";
            [Tooltip("Which sizes of spider use this attack, e.g. a heavy slam only for the boss.")]
            public Sizes usedBy = Sizes.Small | Sizes.Normal | Sizes.Boss;
            [Tooltip("The Animator state it plays.")]
            public string animation = "attack";
            [Tooltip("How often it's picked, compared to the other attacks that fit the distance.")]
            [Min(0f)]
            public float weight = 1f;
            [Tooltip("It's only used when the player is between these distances (metres) as the wind-up ends.")]
            [Min(0f)]
            public float minDistance;
            [Min(0f)]
            public float maxDistance = 1.8f;
            [Tooltip("The furthest it hops at the player during the attack, in metres. It hops just far enough to reach " +
                     "where the player was as the attack started, so stepping back then makes it miss (a flier with Homing " +
                     "Sting follows them instead).")]
            [Min(0f)]
            public float lunge = 1f;
            [Tooltip("When the bite can hurt, in seconds after the attack starts: from...")]
            [Min(0f)]
            public float hitFrom = 0.25f;
            [Tooltip("...until. Match these to the bite in the animation.")]
            [Min(0f)]
            public float hitUntil = 0.5f;
            [Tooltip("How long the whole attack takes, in seconds.")]
            [Min(0.1f)]
            public float duration = 0.9f;
            [Tooltip("How far in front of the spider its mouth is, in metres (at size 1).")]
            [Min(0f)]
            public float reach = 0.3f;
            [Tooltip("How big the bite is (radius, metres at size 1).")]
            [Min(0.01f)]
            public float biteRadius = 0.25f;
            [Tooltip("Sent to the player's Damage FSM when the bite lands: Damage, DamageHeavy, ...")]
            public string playerEvent = "Damage";
            [Tooltip("Played as the attack starts.")]
            public AudioClip sound;
            [Tooltip("Played when the attack lands on the player, e.g. a screech as it grabs their face. Empty: none.")]
            public AudioClip landSound;
            [Tooltip("Optional: also sent to the spider's own FSMs as this attack starts.")]
            public string fsmEvent = "";
            [Tooltip("A leap at the player's face: it springs up to their face (Lunge is how far it jumps), clings there " +
                     "biting from Hit From to Hit Until, then drops off. It can be swatted out of the air.")]
            public bool leapToFace;
            [Tooltip("Boss size with Unstoppable Attacks: once it winds up this attack, nothing stops it until it's over (the " +
                     "jumps: a pounce, a face leap, a dive bomb). Off: hits make it flinch and knock it back, and a fist or a " +
                     "held weapon blocks it, as for any bug (user, 2026-10-27: only some attacks can't be stopped).")]
            public bool unstoppable;
            [Tooltip("Afterwards it turns and runs away (Run Away Distance) instead of backing off facing the player.")]
            public bool runAwayAfter;
            [Tooltip("A face leap that doesn't drop back off the face: as it lets go it carries on through the player's " +
                     "head and lands Through Distance behind them (never through a wall), then turns round to face them. " +
                     "Instead of Run Away After and backing off.")]
            public bool throughPlayer;
            [Tooltip("How far behind the player it lands, in metres, with Through Player.")]
            [Min(0f)]
            public float throughDistance = 1.2f;
            [Tooltip("A face leap that holds on: it clings to the player's face, crawling, biting every Cling Bite " +
                     "Seconds, until a hand slaps or punches it off (or it's hit or dies, or the player goes down, is " +
                     "teleported or falls). One spider at a time: while one clings, the others leap the usual way " +
                     "(Through Player). How it sits and how hard a slap must be: Face Cling.")]
            public bool clingToFace;
            [Tooltip("While it clings, seconds between bites.")]
            [Min(0.2f)]
            public float clingBiteSeconds = 2f;
            [Tooltip("When this attack lands, the player walks at this share of their speed (0.35 = 35%) for Slow " +
                     "Seconds. Only with Slow Seconds above 0.")]
            [Range(0.1f, 1f)]
            public float slowPlayerTo = 1f;
            [Tooltip("How long the slow lasts, in seconds; it eases back to normal over the last half second. 0 = none.")]
            [Min(0f)]
            public float slowSeconds;
            [Tooltip("Poison: when this attack lands, the player also loses this much health every second for Poison " +
                     "Seconds (Player Poison: cut by Toughness like any hit, never below 1 health; user, 2026-11-10: the " +
                     "bee bosses' sting). Only with Poison Seconds above 0.")]
            [Min(0f)]
            public float poisonPerSecond;
            [Tooltip("How long the poison lasts, in seconds. 0 = none.")]
            [Min(0f)]
            public float poisonSeconds;
            [Tooltip("How hard this attack shoves the player when it lands: multiplies its size's Launch Height and Launch " +
                     "Distance (2 = twice as far). 0 or 1 = as the size says. A face leap shoves as it lets go of the face " +
                     "(at Hit Until); swatted off before that, it doesn't shove.")]
            [Min(0f)]
            public float pushPower = 1f;
            [Tooltip("How much farther along the floor (not higher) this attack's shove throws the player, on top of Push " +
                     "Power: 1.75 = 75% farther (user, 2026-11-02: the mini bosses' jump attacks push further). 0 or 1 = " +
                     "as Push Power says.")]
            [Min(0f)]
            public float pushFarther = 1f;
            [Tooltip("For fliers (Flies): Always, only while Flying, or only once Grounded (wings lost). A Flying attack " +
                     "is still used on the ground while no Grounded attack has its animation yet.")]
            public When usedWhen = When.Always;

            /// <summary>Push Power as used: 0 (attacks saved before it existed) counts as 1.</summary>
            public float PushPower => pushPower > 0f ? pushPower : 1f;

            /// <summary>Push Farther as used: 0 (attacks saved before it existed) counts as 1.</summary>
            public float PushFarther => pushFarther > 0f ? pushFarther : 1f;
        }

        /// <summary>When a flier uses an attack.</summary>
        public enum When
        {
            Always,
            Flying,
            Grounded,
        }

        /// <summary>What it goes for.</summary>
        public enum TargetKind
        {
            Player,
            TaggedObject,
        }

        public enum SizeClass
        {
            Random,
            Small,
            Normal,
            Boss,
        }

        /// <summary>A boss's big move, low on health.</summary>
        public enum SpecialMove
        {
            None,
            BullCharge,
            GiantWeb,
            TickingBomb,
        }

        private enum SpecialPhase
        {
            GetAway,
            WindUp,
            Charge,
            Rest,
            // Not a special move: the stuck watchdog's leap at the player (Stuck Leap), run like one so nothing stops it.
            StuckLeap,
        }

        /// <summary>
        /// A bool to set when it dies, in the FSM called Fsm on the object in the PlayMaker global Global Object, like a
        /// Set Fsm Variable action (the old bosses set e.g. EnemyManager / EnemyManager / BigSpiderDown this way).
        /// </summary>
        [Serializable]
        public class DeathFlag
        {
            [Tooltip("The PlayMaker global GameObject holding it: EnemyManager (-EnemyManager 1), EnemyManager0, " +
                     "EnemyManager2, EnemyManager3, EnemyManager4, or GAMESTAGES.")]
            public string globalObject = "EnemyManager";
            [Tooltip("The FSM on that object: EnemyManager (or GAMESTAGES on GAMESTAGES).")]
            public string fsm = "EnemyManager";
            [Tooltip("The bool variable, e.g. BigSpiderDown, WhiteSpiderDown, BigRoachDown, BigBeeDown.")]
            public string boolName = "";
            [Tooltip("What it's set to.")]
            public bool value = true;
        }

        /// <summary>What one size of spider is like.</summary>
        [Serializable]
        public class SizeSettings
        {
            [Tooltip("With Size on Random: how often this size is picked, compared to the others.")]
            [Min(0f)]
            public float weight = 1f;
            [Tooltip("Its size (scale), random between.")]
            public Vector2 scale = new(0.4f, 0.75f);
            [Tooltip("Its health, a whole number random between (both included).")]
            public Vector2Int health = new(4, 5);
            [Tooltip("Multiplies its walking and running speed.")]
            [Min(0.1f)]
            public float speed = 1f;
            [Tooltip("Multiplies how long its wind-up lasts: a big spider warns longer before its heavy bite.")]
            [Min(0.1f)]
            public float windUp = 1f;
            [Tooltip("Sent to the player's Damage FSM when it bites, instead of the attack's own event (Damage takes 1-3 " +
                     "health, DamageHeavy 6-12). Empty: the attack's.")]
            public string playerEvent = "";
            [Tooltip("Multiplies how far a big hit knocks it back.")]
            [Min(0f)]
            public float knockBack = 1f;
            [Tooltip("Pitch of its sounds: higher for little ones, lower for big ones.")]
            [Range(0.3f, 3f)]
            public float pitch = 1f;
            [Tooltip("Chance (0 to 1) that it dodges a swing or something thrown at it, when it can.")]
            [Range(0f, 1f)]
            public float dodgeChance = 0.35f;
            [Tooltip("Whether this size shoots web balls.")]
            public bool webs = true;
            [Tooltip("Multiplies the rest between its attacks (Attack Cooldown) and how far it backs off after one: " +
                     "below 1 it comes back sooner and attacks more often.")]
            [Range(0.1f, 2f)]
            public float rest = 1f;
            [Tooltip("A bite that lands throws the player this high, in metres (0 = not at all), times the attack's Push " +
                     "Power. The Pumpkin boss's slam throws about 3 m; boss bugs about a quarter of that.")]
            [Min(0f)]
            public float launchHeight;
            [Tooltip("...and this far away along the floor, in metres.")]
            [Min(0f)]
            public float launchDistance;
            [Tooltip("Multiplies the damage its bites do to the player: bites, claws, face leaps and cling bites, dive " +
                     "bombs, stings, a bite a bare fist half blocks, and its web balls and sting shots. Not its special " +
                     "move (Bull Charge, Ticking Bomb), stuck leap or kamikaze blast. User 2026-12-04: the run meets " +
                     "spiders first, then cockroaches, then bees, each time with more candy health and Toughness, so " +
                     "spiders 1, cockroaches and bees 1.5; mini bosses: roach 1.2, bee 1.4 (Tools > 429 Game > Enemies > " +
                     "Bug Bite Damage). 0 counts as 1.")]
            [Min(0f)]
            public float damageTimes = 1f;
            [Tooltip("The share of the player's Toughness its bites get through (same bites as Damage Times): 0.5 = " +
                     "Toughness cuts them only half as much (user 2026-12-04: cockroaches 0.5, bees 0.25). 0 = Toughness " +
                     "cuts them fully, as any hit.")]
            [Range(0f, 1f)]
            public float toughnessPierce;

            /// <summary>Damage Times as used: 0 (sizes saved before it existed) counts as 1.</summary>
            public float DamageTimes => damageTimes > 0f ? damageTimes : 1f;
        }

        private enum State
        {
            Appear,
            Idle,
            Wander,
            Notice,
            Chase,
            Circle,
            Prepare,
            Attack,
            Retreat,
            Flinch,
            Flee,
            Dodge,
            WebShot,
            WingsOff,
            Hide,
            Special,
            Cling,
            Panic,
            PlayDead,
            Gang,
            // A roach with a broken back: SpiderBrain.Shell runs it.
            Winged,
            Dead,
        }

        [Header("Size")]
        [Tooltip("Which size this spider is. Random: one of the three, picked by their Weight each time one appears.")]
        [SerializeField] private SizeClass size = SizeClass.Random;
        [SerializeField] private SizeSettings small = new() { weight = 45f, scale = new Vector2(0.3f, 0.5f), health = new Vector2Int(2, 3), speed = 1f, pitch = 1.3f, dodgeChance = 0.5f, webs = false };
        [SerializeField] private SizeSettings normal = new() { weight = 45f, scale = new Vector2(0.4f, 0.75f), health = new Vector2Int(4, 5), speed = 1.15f, pitch = 1f, dodgeChance = 0.35f };
        [SerializeField] private SizeSettings boss = new()
        {
            weight = 10f, scale = new Vector2(1.25f, 1.5f), health = new Vector2Int(10, 13), speed = 0.9f, windUp = 1.3f,
            playerEvent = "DamageHeavy", knockBack = 0.35f, pitch = 0.7f, dodgeChance = 0.15f, rest = 0.4f, launchHeight = 0.8f, launchDistance = 1.6f,
        };

        [Header("Appearing")]
        [Tooltip("Animator state it plays when it appears, e.g. climbing out of the ground. Empty, or not in the " +
                 "Animator yet: it skips appearing.")]
        [SerializeField] private string appearAnimation = "";
        [Tooltip("How long appearing takes, in seconds. 0 = as long as that animation.")]
        [Min(0f)]
        [SerializeField] private float appearSeconds;
        [Tooltip("For an animation that climbs on the spot: the model starts this far underground (metres at size 1) " +
                 "and rises while it plays. 0 = off.")]
        [Min(0f)]
        [SerializeField] private float appearRise;

        [Header("Target")]
        [Tooltip("What it goes for: the player, or the nearest object with Target Tag (the tree spiders go for the " +
                 "PumpkinTree and leave the player alone).")]
        [SerializeField] private TargetKind target = TargetKind.Player;
        [Tooltip("With Target on Tagged Object: the tag of what it goes for.")]
        [SerializeField] private string targetTag = "PumpkinTree";
        [Tooltip("With Target on Tagged Object: how far from the object's middle it stops and bites, in metres at the " +
                 "object's scale 1. The Pumpkin_Tree's thick roots reach ~1.9 m, so Spider_Tree stops outside them " +
                 "(not hidden between them). 0 = from the object's collider, as before.")]
        [Min(0f)]
        [SerializeField] private float targetStandOff;
        [Tooltip("When its bite lands on that object, Target Event is sent to the object's FSM called Target Fsm (the " +
                 "tree's Damage FSM takes 1 health per Damage). Empty Target Fsm: every FSM on it. An object with a Bite " +
                 "Target script (the PlayGround's cauldron) takes the bite there instead.")]
        [SerializeField] private string targetFsm = "Damage";
        [SerializeField] private string targetEvent = "Damage";

        [Header("Senses")]
        [Tooltip("It notices the player this far away, in metres, if nothing blocks its view.")]
        [Min(0f)]
        [SerializeField] private float sightRange = 8f;
        [Tooltip("It notices the player this close, in metres, even without seeing them.")]
        [Min(0f)]
        [SerializeField] private float hearRange = 2.5f;
        [Tooltip("When it notices the player, spiders this close to it, in metres, notice too.")]
        [Min(0f)]
        [SerializeField] private float alertFriendsRange = 6f;
        [Tooltip("It loses interest when the player is further than this, in metres...")]
        [Min(1f)]
        [SerializeField] private float loseInterestRange = 14f;
        [Tooltip("...and out of sight for this many seconds.")]
        [Min(0f)]
        [SerializeField] private float loseInterestSeconds = 6f;
        [Tooltip("Tick to have it come for the player as soon as it appears (e.g. dropped right next to them).")]
        [SerializeField] private bool noticeOnSpawn;

        [Header("Moving")]
        [Tooltip("Speed while wandering, in metres per second.")]
        [Min(0.1f)]
        [SerializeField] private float walkSpeed = 0.6f;
        [Tooltip("Speed while running at or around the player, in metres per second.")]
        [Min(0.1f)]
        [SerializeField] private float runSpeed = 2.8f;
        [Tooltip("Every walk and run (wandering, coming for the player, running away) is this share as fast: 0.7 = 30% " +
                 "slower (user, 2026-10-27: the game is about throwing). Leaps, charges and knock-backs aren't changed.")]
        [Range(0.1f, 2f)]
        [SerializeField] private float moveSpeedScale = 0.7f;
        [Tooltip("Runs in short bursts with tiny stops, like a spider, instead of gliding.")]
        [SerializeField] private bool skitter = true;
        [Tooltip("How long each burst lasts, in seconds (random between).")]
        [SerializeField] private Vector2 burstSeconds = new(0.5f, 1.2f);
        [Tooltip("How long each stop lasts, in seconds (random between).")]
        [SerializeField] private Vector2 pauseSeconds = new(0.12f, 0.3f);
        [Tooltip("How far from the player it circles while it waits for its turn, in metres.")]
        [Min(0.5f)]
        [SerializeField] private float circleDistance = 2.3f;
        [Tooltip("How fast it circles, in degrees per second.")]
        [Min(0f)]
        [SerializeField] private float circleSpeed = 40f;
        [Tooltip("How far from where it appeared it wanders, in metres.")]
        [Min(0f)]
        [SerializeField] private float wanderRadius = 3f;

        [Header("Attacking")]
        [Tooltip("It starts its wind-up this close to the player, in metres, or closer for a small spider whose hop " +
                 "wouldn't reach from there.")]
        [Min(0.3f)]
        [SerializeField] private float attackRange = 1.3f;
        [Tooltip("How long the wind-up lasts, in seconds: the player's warning.")]
        [Min(0f)]
        [SerializeField] private float prepareSeconds = 0.6f;
        [Tooltip("The player's body for bites: a standing cylinder this wide (radius, metres) under their head, from " +
                 "the floor up. A bite that reaches it hurts, even where the player's own colliders are thinner.")]
        [Min(0f)]
        [SerializeField] private float playerBodyRadius = 0.2f;
        [Tooltip("Face leaps: seconds to spring up to the player's face (x), and to drop back down after the bite (y).")]
        [SerializeField] private Vector2 leapRiseFall = new(0.2f, 0.3f);

        [Header("Face Cling")]
        [Tooltip("Where a face leap with Cling To Face sits on the player's face, from their eyes, in metres: x right, " +
                 "y up, z forward. Its belly is towards them and its head up; it covers part of the view, never all of it.")]
        [SerializeField] private Vector3 clingOffset = new(0f, -0.13f, 0.4f);
        [Tooltip("How fast its legs scurry while it clings (its run animation's speed: 1 = as when it runs).")]
        [Range(0.05f, 2f)]
        [SerializeField] private float clingCrawlSpeed = 0.35f;
        [Tooltip("Its body's radius for slaps, in metres at size 1: a hand coming within this (plus 8 cm) slaps it.")]
        [Min(0.02f)]
        [SerializeField] private float clingSlapRadius = 0.12f;
        [Tooltip("A hand moving into it at least this fast (metres a second) knocks it off; slower hands near the face " +
                 "(eating a candy) don't.")]
        [Min(0.1f)]
        [SerializeField] private float clingSlapSpeed = 1.2f;
        [Tooltip("Knocked off, it's stunned this long on the floor (its hit look) before it fights on, in seconds.")]
        [Min(0f)]
        [SerializeField] private float clingStunSeconds = 0.8f;
        [Tooltip("The player's head moving this far in one frame (a teleport, a fall off an edge) makes it let go, in metres.")]
        [Min(0.1f)]
        [SerializeField] private float clingLetGoJump = 0.75f;
        [Tooltip("Played on each bite while it clings (then it crawls on). Empty or not in the Animator: it just crawls.")]
        [SerializeField] private string clingBiteAnimation = "bite";
        [Tooltip("Goo it leaves on the player's view while it clings (user 2026-12-17: \"the longer it stays, the more goo " +
                 "it leaves on Player's face, just like them slime's stuff\"): a soft blob material, as the slimes' " +
                 "Paint_Splat_Mat. Empty: no goo.")]
        [SerializeField] private Material clingGoo;
        [Tooltip("The goo's colour.")]
        [SerializeField] private Color clingGooColour = new(0.62f, 0.68f, 0.2f, 1f);
        [Tooltip("A new splat of goo this often while it clings, in seconds.")]
        [Min(0.2f)]
        [SerializeField] private float clingGooEvery = 1f;
        [Tooltip("Blobs in each splat: at the start of the cling, and after Cling Goo Full After seconds on the face.")]
        [SerializeField] private Vector2 clingGooBlobs = new(1f, 4f);
        [Tooltip("How long each splat stays on the view, in seconds: at the start, and after Cling Goo Full After.")]
        [SerializeField] private Vector2 clingGooSeconds = new(3f, 9f);
        [Tooltip("After this many seconds on the face the goo comes thickest, in seconds.")]
        [Min(0.5f)]
        [SerializeField] private float clingGooFullAfter = 8f;
        [Tooltip("A face leap that misses (the player stepped away) no longer hangs in the air waiting (user 2026-12-17): " +
                 "it flies on along its track for this long, in seconds, fluttering, then lands and runs on.")]
        [Min(0.2f)]
        [SerializeField] private float missFlySeconds = 0.9f;
        [Tooltip("Its speed then: as it leaves the leap, and as it lands (metres a second).")]
        [SerializeField] private Vector2 missFlySpeed = new(4.5f, 2f);
        [Tooltip("How much it wobbles from side to side as it flutters (degrees).")]
        [Range(0f, 60f)]
        [SerializeField] private float missFlutter = 28f;
        [Tooltip("The player's head this far past its bite reach (metres) when it reaches face height counts as a miss.")]
        [Min(0.05f)]
        [SerializeField] private float missMargin = 0.4f;
        [Tooltip("How far it runs away after an attack that runs away, in metres.")]
        [Min(0f)]
        [SerializeField] private float runAwayDistance = 3f;
        [Tooltip("What it does when the wind-up ends: one of these that fits the distance, picked by Weight.")]
        [SerializeField] private List<AttackMove> attacks = new() { new AttackMove() };
        [Tooltip("At most this many spiders attack at the same time; the others circle and wait.")]
        [Min(1)]
        [SerializeField] private int maxAttackers = 2;
        [Tooltip("Bravery in numbers (user, 2026-11-03): more than this many of its kind at once (spiders, cockroaches or bees, " +
                 "any size but the bosses; the white bug doesn't count) and none of them waits for a turn: they may all " +
                 "charge the player together. (Fliers never wait for one anyway.)")]
        [Min(1)]
        [SerializeField] private int braveAbove = 7;
        [Tooltip("...brave at least this long, in seconds; after that, once fewer than Lose Nerve Below are left, the rest " +
                 "lose their nerve: they all run off (Flee Seconds), then carry on as usual, waiting for turns again.")]
        [Min(0f)]
        [SerializeField] private float braveAtLeast = 3f;
        [Min(1)]
        [SerializeField] private int loseNerveBelow = 3;
        [Tooltip("Seconds between its attacks (random between).")]
        [SerializeField] private Vector2 attackCooldown = new(1.2f, 2.4f);
        [Tooltip("How far it backs off after an attack, in metres.")]
        [Min(0f)]
        [SerializeField] private float retreatDistance = 1.2f;
        [Tooltip("How fast it backs off, in metres per second, when it has a Walk Back Animation (without one it runs back).")]
        [Min(0.1f)]
        [SerializeField] private float walkBackSpeed = 0.7f;
        [Tooltip("A weapon held in the way of the bite, or a fist, blocks it.")]
        [SerializeField] private bool heldThingsBlock = true;
        [Tooltip("A held thing that blocks a bite takes it instead: it loses 1 health for every this much damage the bite " +
                 "would have done to the player (a bite of 6-9: 1, so a tree pumpkin breaks on the 4th; a heavy one of " +
                 "40-50: 6). Fists and legendary gear don't wear. 0 = blocking costs nothing.")]
        [Min(0f)]
        [SerializeField] private float blockWearPer = 7.5f;
        [Tooltip("A bare fist that blocks a bite only stops part of it: the player still takes this share of its damage " +
                 "(0.5 = half; the bite's push and slow are stopped). 0 = a fist stops all of it.")]
        [Range(0f, 1f)]
        [SerializeField] private float fistBlockShare = 0.5f;

        [Header("Dodging")]
        [Tooltip("Animator states for hopping back, left and right. It only dodges once at least one is set and in the " +
                 "Animator; a missing one is swapped for another direction that has one.")]
        [SerializeField] private string dodgeBackAnimation = "";
        [SerializeField] private string dodgeLeftAnimation = "";
        [SerializeField] private string dodgeRightAnimation = "";
        [Tooltip("How far a dodge hops, in metres.")]
        [Min(0f)]
        [SerializeField] private float dodgeDistance = 1f;
        [Tooltip("How long a dodge takes, in seconds.")]
        [Min(0.05f)]
        [SerializeField] private float dodgeSeconds = 0.35f;
        [Tooltip("Seconds before it can dodge again.")]
        [Min(0f)]
        [SerializeField] private float dodgeCooldown = 2.5f;
        [Tooltip("A hand or held weapon moving at least this fast (metres per second) towards it counts as a swing.")]
        [Min(0.1f)]
        [SerializeField] private float swingSpeed = 2.5f;
        [Tooltip("Something flying at least this fast (metres per second) towards it counts as thrown or shot.")]
        [Min(0.1f)]
        [SerializeField] private float throwSpeed = 4f;

        [Header("Slide (slimes, user 2026-11-27)")]
        [Tooltip("Slimes: \"walk slowly but can slide fast, but slide will have cooldown\". Its dodge is a slide (no dodge " +
                 "animations needed: Slime Body squashes it flat), and Slide() sends it sliding (Slime Mood: a playful " +
                 "slime's fun slides, a hunter's lunge). A Bulldozer on it shoves loose things out of the way. A slide that " +
                 "runs into the player hits them (Slide Hit Event) and pushes them on.")]
        [SerializeField] private bool slides;
        [Tooltip("How far a slide goes, in metres.")]
        [Min(0.5f)]
        [SerializeField] private float slideDistance = 3.5f;
        [Tooltip("How long a slide takes, in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float slideSeconds = 0.45f;
        [Tooltip("Seconds before it can slide again (a dodge is a slide too).")]
        [Min(0f)]
        [SerializeField] private float slideCooldown = 4f;
        [Tooltip("The player event a slide that runs into the player sends (Damage = a light hit). Empty: only the push.")]
        [SerializeField] private string slideHitEvent = "Damage";
        [Tooltip("How a slide that runs into the player pushes them: how high, how far (metres).")]
        [SerializeField] private Vector2 slidePush = new(0.3f, 1.2f);
        [Tooltip("Never notices the player by itself (a playful slime): it wanders and plays; being hit doesn't make it " +
                 "come for them either.")]
        [SerializeField] private bool peaceful;

        [Header("Web shot")]
        [Tooltip("What it shoots (Spider_Web_Ball; the bee bosses: Bee_Poison_Sting, which flies straight, without " +
                 "gravity). Empty: no web shots.")]
        [SerializeField] private GameObject webBall;
        [Tooltip("Animator state for making and shooting the web. Empty: it rears up (Alert Animation) instead.")]
        [SerializeField] private string webAnimation = "";
        [Tooltip("When the ball leaves its mouth, in seconds after the shot starts.")]
        [Min(0f)]
        [SerializeField] private float webReleaseTime = 0.5f;
        [Tooltip("Bone in the model the ball is made on before it's shot: it follows the bone, and the bone's scale is " +
                 "how big the ball is so far (Spider_Shoot_Web_Ball grows it). Empty or not in the model: the ball " +
                 "appears at its mouth when it shoots.")]
        [SerializeField] private string webHoldBone = "Web_Ball";
        [Tooltip("How long the whole shot takes, in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float webDuration = 1f;
        [Tooltip("It shoots when the player is between these distances, in metres, and in sight.")]
        [SerializeField] private Vector2 webRange = new(2f, 7f);
        [Tooltip("Seconds between its web shots (random between).")]
        [SerializeField] private Vector2 webCooldown = new(5f, 9f);
        [Tooltip("How fast the ball flies, in metres per second.")]
        [Min(1f)]
        [SerializeField] private float webSpeed = 9f;
        [Tooltip("At most this many spiders shoot at the same time.")]
        [Min(1)]
        [SerializeField] private int maxWebShooters = 1;
        [SerializeField] private AudioClip webSound;

        [Header("Flying")]
        [Tooltip("It flies, at the heights below (the brain lifts its model; its animations stay at the root). It " +
                 "circles up high, dives to sting whenever its cooldown is over, without waiting for a turn (Max Attackers " +
                 "doesn't count it), and goes back up after a sting, a hit or a dodge. It doesn't skitter. It can dodge " +
                 "without dodge animations (it darts away on its fly animation). Off: a walker, like the spider.")]
        [SerializeField] private bool flies;
        [Tooltip("How high it flies while it waits for its chance, in metres above the floor (random between, changing " +
                 "now and then): out of the player's reach.")]
        [SerializeField] private Vector2 cruiseHeight = new(2f, 2.5f);
        [Tooltip("How high it hovers and flies around before it has noticed the player, in metres. A flier never lands " +
                 "while it has its wings: it only comes down when it loses them.")]
        [Min(0f)]
        [SerializeField] private float wanderHeight = 0.8f;
        [Tooltip("It dives to this far below the player's head to sting (their chest), in metres.")]
        [Min(0f)]
        [SerializeField] private float attackBelowHead = 0.6f;
        [Tooltip("How fast it climbs, and how fast it dives, in metres per second.")]
        [Min(0.1f)]
        [SerializeField] private float climbSpeed = 2f;
        [Min(0.1f)]
        [SerializeField] private float diveSpeed = 3.5f;
        [Tooltip("It darts further than its lunge, up to Homing Reach, and drifts in during the wind-up to keep its gap. " +
                 "With Lock Aim At Wind-Up (the default) it darts at the spot picked when the wind-up began; without it, " +
                 "it keeps turning to the player and darts to where they are now. Off: it lunges like the spider.")]
        [SerializeField] private bool homingSting = true;
        [Tooltip("How much further than the attack's Lunge it may chase a player who backs off, in metres.")]
        [Min(0f)]
        [SerializeField] private float homingReach = 0.7f;
        [Tooltip("When a wind-up starts (a bite, a leap, a sting dive, a web or sting shot, a charge, the giant web) it " +
                 "picks the spot it will strike, where the player is then, and keeps it: it faces that spot through the " +
                 "wind-up and lunges, dives or shoots there. So stepping away during the wind-up makes it miss; a player " +
                 "still there is hit as before (user, 2026-11-20). A homing sting darts at that spot, not at the player. " +
                 "Off: it follows the player until it strikes, the old way.")]
        [SerializeField] private bool lockAimAtWindUp = true;
        [Tooltip("With Lock Aim At Wind-Up: a player who is walking (thumbstick or arm swing) as the wind-up starts is " +
                 "led. It locks the spot where they'll be when the strike lands if they keep walking the same way, times " +
                 "this share. 0 = where they are, the old way. A player who stops, turns or steps aside during the wind-up " +
                 "still makes it miss; one who just walks on doesn't. Bites, leaps, dives and the Bull Charge (user " +
                 "2026-12-04, the cockroach mini bosses: \"increase their accuracy\").")]
        [Range(0f, 1f)]
        [SerializeField] private float leadWalkingPlayer;
        [Tooltip("It leads a walking player by this many metres at most (never past the NavMesh's edge).")]
        [Min(0f)]
        [SerializeField] private float leadReach = 2.5f;
        [Tooltip("After a sting, a hit or a dodge it flies around up high for this many seconds (random between) " +
                 "before it dives again.")]
        [SerializeField] private Vector2 highWait = new(2f, 4f);
        [Tooltip("How much it bobs up and down while flying, in metres.")]
        [Min(0f)]
        [SerializeField] private float bob = 0.08f;
        [Tooltip("With this share of its health left or less (0.4 = 40%), it loses its wings: it drops to the floor " +
                 "and from then on walks and stings with its Grounded animations (Ground Speed; it skitters only if " +
                 "Skitter is on), still without waiting for a turn. 0 = never.")]
        [Range(0f, 1f)]
        [SerializeField] private float groundBelowHealth = 0.4f;
        [Tooltip("Losing its wings makes it a menace (user, 2026-11-11: \"they would be so weak right there\"): as the " +
                 "wings come off, its Toughness (Enemy Hit Damage) is multiplied by this, once. 2 = a hit has to be twice " +
                 "as hard to hurt it (or to count as a hard hit) and blasts do half; a hit that hurts still does its " +
                 "weapon's damage. The normal bees 2, the Pumpkin Butt bee boss 3. 1 = no change. Never the white bug.")]
        [Min(1f)]
        [SerializeField] private float winglessToughness = 1f;
        [Tooltip("And from then on every hit that hurts it does this share of its damage (Enemy Hit Damage's Damage Taken; " +
                 "user 2026-11-27 for the Pumpkin Butt bee boss: \"reduce its health, but increase its toughness when it " +
                 "loses its wings\": 0.5 = half, so its last stretch on the floor takes twice the hits). 1 = no change.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float winglessDamageTaken = 1f;
        [Tooltip("The wing bones in its model: they shrink away when the wings are lost.")]
        [SerializeField] private string[] wingBones = Array.Empty<string>();
        [Tooltip("Animator state for losing its wings and falling. Empty or not in the Animator: its hit animation.")]
        [SerializeField] private string wingsOffAnimation = "";
        [Tooltip("How long losing its wings stops it, in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float wingsOffSeconds = 0.8f;
        [Tooltip("For animations that still lift it themselves: how high, in metres at size 1 (the bee's old flying " +
                 "clips: 0.65). Every animation not in On Floor Animations and not a Grounded one is lowered by this much, " +
                 "so the brain alone decides the height. 0 once all its animations stay at the root.")]
        [Min(0f)]
        [FormerlySerializedAs("hoverHeight")]
        [SerializeField] private float animationHover;
        [Tooltip("Its animations that already stay at the root (e.g. the bee's idle): never lowered.")]
        [SerializeField] private string[] onFloorAnimations = Array.Empty<string>();
        [Tooltip("Multiplies its walking and running speed once it's on the ground.")]
        [Min(0.1f)]
        [SerializeField] private float groundSpeed = 0.7f;
        [Tooltip("Animator states once it's on the ground. Empty or not in the Animator: its flying ones (lowered).")]
        [SerializeField] private string groundIdleAnimation = "";
        [SerializeField] private string groundWalkAnimation = "";
        [SerializeField] private string groundRunAnimation = "";
        [SerializeField] private string groundAlertAnimation = "";
        [SerializeField] private string groundHitAnimation = "";
        [Tooltip("The speed (m/s) at which the ground walk and run animations look right.")]
        [Min(0.1f)]
        [SerializeField] private float groundRunAnimationSpeed = 1f;

        [Header("Bee tactics (fliers)")]
        [Tooltip("Swarm dives: when it dives, up to Swarm Join other fliers with Swarm Dives that are circling near it and " +
                 "nearly ready dive too, a moment later and from other sides of the player, so blocking one leaves them " +
                 "open to the others. Bosses don't lead or join these (they have the Boss Rush).")]
        [SerializeField] private bool swarmDives;
        [Tooltip("At most this many fliers dive with it.")]
        [Min(0)]
        [SerializeField] private int swarmJoin = 2;
        [Tooltip("How near it they must be, in metres.")]
        [Min(0f)]
        [SerializeField] private float swarmRange = 7f;
        [Tooltip("Seconds after it that each one starts its dive (random between).")]
        [SerializeField] private Vector2 swarmDelay = new(0.1f, 0.45f);
        [Tooltip("How far round the player (degrees) from it one must be to join, so they come from other sides.")]
        [Range(0f, 180f)]
        [SerializeField] private float swarmSpread = 50f;
        [Tooltip("Feint dives: the chance (0 to 1) that a dive is a feint. Swung at on its way in or in its wind-up, it " +
                 "always pulls up out of reach (whatever its Dodge Chance), then comes straight back down and strikes " +
                 "with a quick wind-up (Feint Wind Up) while the arm is still out. 0 = never.")]
        [Range(0f, 1f)]
        [SerializeField] private float feintChance;
        [Tooltip("The strike-back's wind-up, as a share of its normal one.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float feintWindUp = 0.4f;
        [Tooltip("Boss Rush (Boss size): every Rush Every seconds it orders every flier within Rush Range to dive at " +
                 "once. First the warning (Rush Sound, Rush Shake): they all climb and hang for Rush Warning seconds; " +
                 "then they all come down together, the boss too. Only with at least 2 fliers about.")]
        [SerializeField] private bool bossRush;
        [Tooltip("Seconds between rushes (random between).")]
        [SerializeField] private Vector2 rushEvery = new(9f, 12f);
        [Min(0f)]
        [SerializeField] private float rushRange = 15f;
        [Min(0f)]
        [SerializeField] private float rushWarning = 1.2f;
        [Tooltip("Its warning buzz (played by the boss, so a big one sounds deeper).")]
        [SerializeField] private AudioClip rushSound;
        [Tooltip("The camera shake with the warning (ShakeSmall, ShakeMed, ShakeBig). Empty: none.")]
        [SerializeField] private string rushShake = "ShakeMed";
        [Tooltip("Stays High (Boss size fliers; user, 2026-11-10: the bee bosses were easy at chest height): it keeps up at " +
                 "its Cruise Height, circling, and shoots its Web Shot from there (the bee bosses: a poison sting). It " +
                 "dives only after a full High Wait (never halved for an Aggressive Boss), also the first time, climbs " +
                 "straight back up after any hit (even with a Stun Guard), hovers at Cruise Height before it has noticed " +
                 "the player, and calls its Boss Rush without diving in it. A Ticking Bomb still makes it dive.")]
        [SerializeField] private bool staysHigh;

        [Header("Kamikaze dives (normal bees)")]
        [Tooltip("Kamikaze bees (user, 2026-11-11: \"Bee Dive Sting would kill the Bee, but do poison and explode " +
                 "damage\"). A flier that isn't a boss never dives the usual way: it stays up, keeps its distance and " +
                 "shoots its Web Shot (the poison sting), and this share of those attacks (0.17 = about 1 in 6) is a " +
                 "suicide dive instead: it flashes and beeps, comes down at the chest the usual way (wind-up, homing " +
                 "sting) and blows up on the player (Kamikaze Event at Kamikaze Share, the poison dose and a small shove). " +
                 "Blocked (a held weapon, a fist, the legendary shield) it still blows up, but the player takes nothing; " +
                 "dodged, it blows up where its dive ends. It dies in its own blast: no EXP, no orbs. Swatted by the " +
                 "player during the dive (any hit that hurts) it dies the normal way: their EXP, no blast. A boss's rush " +
                 "makes it shoot with the others (a volley), never dive. Without its wings it walks and stings as before " +
                 "and doesn't shoot. No feints and no swarm dives with it. 0 = off (spiders, cockroaches, the bee bosses).")]
        [Range(0f, 1f)]
        [SerializeField] private float kamikazeChance;
        [Tooltip("Sent to the player's Damage FSM when its blast lands on them: DamageHeavy (40-50 before Toughness)...")]
        [SerializeField] private string kamikazeEvent = "DamageHeavy";
        [Tooltip("...doing this share of it (0.5 = 20-25, the box bomb's face hit).")]
        [Range(0f, 3f)]
        [SerializeField] private float kamikazeShare = 0.5f;
        [Tooltip("A blast that missed (the player stepped aside or ran) still hurts with this (Damage: 6-9), poison " +
                 "included, when the player's body is within Kamikaze Radius. Empty: a miss never hurts.")]
        [SerializeField] private string kamikazeNearEvent = "Damage";
        [Tooltip("How far the blast reaches, in metres: the player when it missed, and the bugs around (Kamikaze Bug Damage).")]
        [Min(0.1f)]
        [SerializeField] private float kamikazeRadius = 0.9f;
        [Tooltip("The poison dose its blast gives the player: this much health a second (Player Poison: cut by Toughness, " +
                 "never below 1 health)...")]
        [Min(0f)]
        [SerializeField] private float kamikazePoisonPerSecond = 2f;
        [Tooltip("...for this many seconds. 0 = no poison.")]
        [Min(0f)]
        [SerializeField] private float kamikazePoisonSeconds = 5f;
        [Tooltip("A blast that lands shoves the player this high (X) and this far back (Y), in metres (the box bomb's " +
                 "shove; no camera shake).")]
        [SerializeField] private Vector2 kamikazeShove = new(0.15f, 0.6f);
        [Tooltip("What its blast does to the bugs in reach (the one blast rule; not the player's blast, so a bug it kills " +
                 "gives no EXP). 1, like the box bomb.")]
        [Min(0f)]
        [SerializeField] private float kamikazeBugDamage = 1f;
        [Tooltip("A dive that hasn't reached the player after this many seconds (they ran or teleported away) blows up " +
                 "where it is.")]
        [Min(1f)]
        [SerializeField] private float kamikazeMaxSeconds = 8f;
        [Tooltip("The blast's effects (Effect Pool: the box bomb's Smoke_Flash_Small_Puff + Flash_round_yellow, never " +
                 "Smoke_Blast), how big they are, and its sound.")]
        [SerializeField] private GameObject[] kamikazeEffects = Array.Empty<GameObject>();
        [Min(0.01f)]
        [SerializeField] private float kamikazeEffectSize = 0.5f;
        [SerializeField] private AudioClip kamikazeSound;
        [Range(0f, 1f)]
        [SerializeField] private float kamikazeVolume = 0.8f;
        [Tooltip("Played as the dive starts (the box bomb's beep), so the player hears which bee is coming. Empty: none.")]
        [SerializeField] private AudioClip kamikazeWarning;
        [Tooltip("While it dives its body flashes this colour (its own texture tinted, and its glow), Kamikaze Blinks " +
                 "times a second. Off: no flash.")]
        [SerializeField] private bool kamikazeFlash = true;
        [SerializeField] private Color kamikazeFlashColour = new(1f, 0.35f, 0.1f);
        [Min(0.5f)]
        [SerializeField] private float kamikazeBlinks = 5f;

        [Header("Getting hit")]
        [Tooltip("How long a hit stops it, in seconds.")]
        [Min(0f)]
        [SerializeField] private float flinchSeconds = 0.4f;
        [Tooltip("After a flinch, more hits don't stop it for this long, in seconds (they still hurt).")]
        [Min(0f)]
        [SerializeField] private float flinchCooldown = 1f;
        [Tooltip("Stun guard: after something stops it (a flinch, a knock-back, a knock-out), nothing can stop it again " +
                 "for this many seconds, counted from when it's back on its feet. Light taps never make it jerk, and a " +
                 "flier comes straight back at the player after a hit instead of flying up (not one that Stays High). " +
                 "Hits still hurt. 0 = off (minions can be stun-locked). White mini bosses: 4; Pumpkin Butt mini bosses: 6 " +
                 "(boss stun plan, 2026-12-23; were 0.5 and 2).")]
        [Min(0f)]
        [SerializeField] private float stunGuardSeconds;
        [Tooltip("Stun cap (needs a Stun Guard; the six mini bosses: 1, boss stun plan 2026-12-23): the longest one hit can " +
                 "stop it, in seconds, its flight, the stand after it, its flinch and the hit freeze counted together (the " +
                 "stand is cut first, a flight never midair). While it's stopped more hits don't stop it again or longer; " +
                 "its Stun Guard starts when it's really back on its feet, and while that's up hits don't freeze it or count " +
                 "towards a stun-lock escape. Hits always hurt and kill. 0 = off (as before).")]
        [Min(0f)]
        [SerializeField] private float maxStunSeconds;
        [Tooltip("A hit too weak to hurt it (a soft throw, a light tap) still makes it flinch this long, in seconds: it " +
                 "jerks back a little with its hit look and hit sound, then carries on with what it was doing. A sting, " +
                 "bite or web shot already under way isn't stopped. 0 = no reaction.")]
        [Min(0f)]
        [SerializeField] private float weakFlinchSeconds = 0.25f;
        [Tooltip("How far a weak hit pushes it back, in metres.")]
        [Min(0f)]
        [SerializeField] private float weakFlinchPush = 0.15f;
        [Tooltip("With this share of its health left or less (0.3 = 30%), it runs away once. 0 = never.")]
        [Range(0f, 1f)]
        [SerializeField] private float fleeBelowHealth = 0.3f;
        [Tooltip("How long it runs away, in seconds.")]
        [Min(0f)]
        [SerializeField] private float fleeSeconds = 2.5f;

        [Header("Looks")]
        [Tooltip("Holds the model variants; one hidden variant is switched on at random.")]
        [SerializeField] private Transform models;
        [SerializeField] private Animator animator;
        [Tooltip("Seconds to blend from one animation to the next.")]
        [Min(0f)]
        [SerializeField] private float crossFade = 0.12f;
        [SerializeField] private string idleAnimation = "idle";
        [SerializeField] private string walkAnimation = "Spider_Walk";
        [SerializeField] private string runAnimation = "run";
        [Tooltip("Backing off after an attack, still facing the player. Empty or not in the Animator: it runs back instead.")]
        [SerializeField] private string walkBackAnimation = "walk_back";
        [Tooltip("Its wind-up (rearing up) and the hiss when it notices the player.")]
        [SerializeField] private string alertAnimation = "alert";
        [SerializeField] private string hitAnimation = "hit";
        [Tooltip("Played when it dies (its Health FSM still does the rest: smoke, sound, shrinking away). A flier killed " +
                 "in the air falls to the floor while it plays. Empty or not in the Animator: none.")]
        [SerializeField] private string deathAnimation = "";
        [Tooltip("The speed (m/s) at which the run animation looks right; it plays faster or slower to match.")]
        [Min(0.1f)]
        [SerializeField] private float runAnimationSpeed = 2.2f;
        [Tooltip("The speed (m/s) at which the walk-back animation looks right; it plays faster or slower to match.")]
        [Min(0.1f)]
        [SerializeField] private float walkBackAnimationSpeed = 0.61f;
        [Tooltip("How much slower and faster than normal its walk and run animations may play to keep pace with its " +
                 "feet (0.6 = 60%, 2.5 = 250%). Past these its feet slide.")]
        [SerializeField] private Vector2 legSpeedRange = new(0.6f, 2.5f);
        [Tooltip("It appears at this share of its full size (0.6 = 60%)...")]
        [Range(0.05f, 1f)]
        [SerializeField] private float growFrom = 0.6f;
        [Tooltip("...and grows to full size over this many seconds. 0 = full size at once.")]
        [Min(0f)]
        [SerializeField] private float growSeconds = 7f;

        [Header("Random size (user, 2026-11-20)")]
        [Tooltip("Each one comes out a random size on top of its size class's: bigger = more health and slower, smaller = " +
                 "less health and faster. Off for the secret-room giants and the pumpkin-butt bosses.")]
        [SerializeField] private bool randomSize = true;
        [Tooltip("Times its size, random between (even odds of smaller and bigger). Its health goes with it (whole numbers).")]
        [SerializeField] private Vector2 sizeRoll = new(0.75f, 1.33f);
        [Tooltip("Times its walking and running speed at the smallest and the biggest roll (1 at size 1).")]
        [SerializeField] private Vector2 sizeRollSpeed = new(1.2f, 0.8f);
        [Tooltip("A flier never rolls bigger than this (the rooms are 3 m high).")]
        [Min(1f)]
        [SerializeField] private float flierMaxRoll = 1.15f;

        /// <summary>Test hook: the next one made rolls this size (times); null rolls.</summary>
        public static float? ForceNextSizeRoll;
        /// <summary>Its random size roll (times its size class's), 1 when off.</summary>
        public float SizeRoll => sizeRollNow;
        private float sizeRollNow = 1f, sizeRollPace = 1f;
        // Its walking and running speed: its size class's, times its size roll's.
        private float Pace => kind.speed * sizeRollPace;

        [Tooltip("Switched on when it's hurt, e.g. a puff of smoke (it switches itself off). Usually empty: Enemy Hit " +
                 "Damage shows the small hit pop from the Hit Settings where a hit hurts it.")]
        [SerializeField] private GameObject hitEffect;

        [Header("When it dies")]
        [Tooltip("Bools it sets when it dies, e.g. on Spider_Boss only: EnemyManager / EnemyManager / BigSpiderDown, so " +
                 "that EnemyManager knows its boss is down. Empty: none.")]
        [SerializeField] private List<DeathFlag> setOnDeath = new();

        // The chaos rebirth (Mini Boss Chaos, user 2026-11-19): whether its blows have hurt the player since it appeared,
        // whether it's a chaos one (and is to be made one in Start), the chaos one it came back as, and its red aura.
        private bool hurtPlayer;
        private bool chaos;
        private bool chaosPending;
        private GameObject rebornAs;
        private GameObject chaosAura;
        private static readonly List<object> rebirthSpawners = new();

        [Header("Boss")]
        [Tooltip("Boss size only (the mini bosses): it goes for the player as soon as it's out and never gives up on " +
                 "them, wherever they are. It never waits for a turn (no boss does), the other enemies make way for it, " +
                 "it runs straight at the player (no skittering), and between attacks it stays close, facing the player, " +
                 "instead of circling; after a leap it doesn't run off. A flier waits up high half as long (not one that " +
                 "Stays High). Off: it acts " +
                 "like the others (still without waiting for a turn).")]
        [SerializeField] private bool aggressiveBoss = true;
        [Tooltip("Boss size only: once it winds up an attack ticked Unstoppable (its jumps; its special moves always), " +
                 "nothing stops it until the attack is over. Hits still hurt but don't make it flinch or knock it back, and " +
                 "a fist or a held weapon in the way doesn't block it (a legendary shield still does). A step back or aside " +
                 "still dodges it. Its other attacks can be stopped and blocked. All its attacks hurt less to make up for it " +
                 "(Unstoppable Player Event).")]
        [SerializeField] private bool unstoppableAttacks = true;
        [Tooltip("Sent to the player's PlayerHealth FSM when an unstoppable attack lands, instead of its size's event: " +
                 "DamageStrongZ (25-50), DamageHeavy (40-50), Damage (6-9). Empty: its size's event, as usual.")]
        [SerializeField] private string unstoppablePlayerEvent = "DamageStrongZ";
        [Tooltip("Boss size only: killed by the player, it gives them this many seconds of the bonus round's Candy Helmet " +
                 "(every candy around flies into their mouth), on top of any time it has left. 0 = none: the user took it out " +
                 "(2026-10-29).")]
        [Min(0f)]
        [SerializeField] private float bossHelmetSeconds;

        [Header("Calling minions (bosses)")]
        [Tooltip("The minion a boss calls when it gets low on health: Spider_Small for the white Spider_Boss, " +
                 "Spider_Normal for Spider_Boss_PumpkinButt, and so on. Empty: it never calls (every regular enemy).")]
        [SerializeField] private GameObject minion;
        [Tooltip("With this share of its health left or less (0.4 = 40%) it calls, once: it cries out, every enemy " +
                 "within Rally Range comes for the player, and Minion Count minions come out around it.")]
        [Range(0f, 1f)]
        [SerializeField] private float callBelowHealth = 0.4f;
        [Tooltip("How many minions come, random between (both included).")]
        [SerializeField] private Vector2Int minionCount = new(3, 5);
        [Tooltip("Seconds between one minion and the next (random between).")]
        [SerializeField] private Vector2 minionGap = new(0.4f, 0.9f);
        [Tooltip("How far from it they come out, in metres (random between), on floor it can walk to.")]
        [SerializeField] private Vector2 minionSpread = new(2f, 4.5f);
        [Tooltip("They never come out closer to the player than this, in metres.")]
        [Min(0f)]
        [SerializeField] private float minionMinPlayerDistance = 2f;
        [Tooltip("Made where each minion comes out, e.g. Smoke_Blast (removed after 3 s). Empty: none.")]
        [SerializeField] private GameObject minionEffect;
        [Tooltip("When it calls, every enemy this close to it, in metres, comes for the player too (the stage's " +
                 "minions already there). 0 = none.")]
        [Min(0f)]
        [SerializeField] private float rallyRange = 20f;
        [Tooltip("Each minion waits for room in the Enemy Limit (12 on Quest, 20 on PC): with the game full, the next " +
                 "one comes as soon as another enemy dies. Off: they all come regardless.")]
        [SerializeField] private bool minionsUseEnemyLimit = true;
        [Tooltip("As many minions come as the Enemy Limit has room for when it calls (12 on Quest, 20 on PC, less the " +
                 "enemies already out), at least the smaller Minion Count. Off: Minion Count.")]
        [SerializeField] private bool minionsFillLimit;
        [Tooltip("With Minions Fill Limit: the share of that room it fills (0.5 = half). White mini bosses: 0.5; " +
                 "Pumpkin Butt mini bosses: 1.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float minionFillShare = 1f;
        [Tooltip("It also calls as soon as it runs away (Flee Below Health), if that comes first.")]
        [SerializeField] private bool callWhenFleeing = true;

        [Header("Special move (bosses)")]
        [Tooltip("Its big move, low on health: None; Bull Charge (gets away, rears up, then charges in a straight line " +
                 "through where the player stands; a step aside or a teleport dodges it); Giant Web (gets away, makes a " +
                 "giant web ball and spits it at the player: it hurts and webs them at once, then it chases as " +
                 "usual). Nothing stops it while it does it: hits still hurt. Ticking Bomb (it flashes and beeps, faster " +
                 "and faster, while it keeps after the player, and blows up Bomb Seconds later; killed first, it doesn't).")]
        [SerializeField] private SpecialMove special = SpecialMove.None;
        [Tooltip("With this share of its health left or less (0.3 = 30%, when it runs away and calls its minions) it " +
                 "starts using it...")]
        [Range(0f, 1f)]
        [SerializeField] private float specialBelowHealth = 0.3f;
        [Tooltip("...and uses it again every this many seconds (random between), counted from when the last one ended.")]
        [SerializeField] private Vector2 specialCooldown = new(10f, 15f);
        [Tooltip("Sent to the player's PlayerHealth FSM when the move hits them: DamageHeavy (40-50), PumpkinBossHit " +
                 "(70-90), PumpkinBossHitHeavy (110-140), FallDamage (55).")]
        [SerializeField] private string specialPlayerEvent = "PumpkinBossHit";
        [Tooltip("How far from the player it gets before it starts, in metres (less in a small room). It picks a spot " +
                 "with a clear run at the player.")]
        [Min(1f)]
        [SerializeField] private float specialDistance = 7f;
        [Tooltip("Bull Charge: how long it rears up before it charges, in seconds (its Alert Animation): the player's " +
                 "warning. It aims at where they stand when this ends.")]
        [Min(0f)]
        [SerializeField] private float chargeWindUp = 1.4f;
        [Tooltip("How fast it charges, in metres per second.")]
        [Min(1f)]
        [SerializeField] private float chargeSpeed = 10f;
        [Tooltip("How far it carries on past where the player stood, in metres (it stops at walls).")]
        [Min(0f)]
        [SerializeField] private float chargePast = 3f;
        [Tooltip("How wide its charge hits: this far either side of its path, in metres at size 1, plus the player's body.")]
        [Min(0.05f)]
        [SerializeField] private float chargeHitRadius = 0.3f;
        [Tooltip("A charge that hits throws the player this high (x) and this far (y), in metres, on along its path " +
                 "(the player's Toughness cuts both).")]
        [SerializeField] private Vector2 chargeLaunch = new(3f, 6f);
        [Tooltip("How long it stands, worn out, after a charge, in seconds (half as long again if it ran into a wall): " +
                 "the player's chance to hit back.")]
        [Min(0f)]
        [SerializeField] private float chargeRest = 2f;
        [Tooltip("The roar as it rears up, the sound as it sets off, and the sound when it hits the player.")]
        [SerializeField] private AudioClip chargeRoar;
        [SerializeField] private AudioClip chargeStartSound;
        [SerializeField] private AudioClip chargeHitSound;
        [Tooltip("Puffs of dust it kicks up along its charge (Effect Pool), e.g. Boss_Scrape_Dust: one every Charge Dust " +
                 "Every metres behind it, a bigger one where it sets off and where it stops. Empty: none.")]
        [SerializeField] private GameObject chargeDust;
        [Min(0.1f)]
        [SerializeField] private float chargeDustEvery = 0.8f;
        [Tooltip("How big the puffs are, times the effect's own size, at size 1 (a bigger boss kicks up bigger puffs).")]
        [Min(0f)]
        [SerializeField] private float chargeDustSize = 0.3f;
        [Tooltip("Giant Web: how big the ball is, times its normal web ball.")]
        [Min(1f)]
        [SerializeField] private float giantWebSize = 2.5f;
        [Tooltip("How fast its web animation plays while it makes the giant ball (0.55 = slower than a normal shot, so " +
                 "the player sees it coming).")]
        [Range(0.1f, 1f)]
        [SerializeField] private float giantWebAnimationSpeed = 0.55f;
        [Tooltip("How fast the giant ball flies, in metres per second (it arcs: 8 reaches about 6.5 m, so Special " +
                 "Distance must be less). It's aimed at where the player is (not ahead of them), so a step aside or a " +
                 "teleport dodges it; fists and held weapons don't stop it.")]
        [Min(1f)]
        [SerializeField] private float giantWebSpeed = 8f;
        [Tooltip("Giant Web: it keeps turning to the player while it makes the ball and spits it at where they are at that " +
                 "moment (user 2026-11-26: \"make that move aim to the Player till the moment the boss shoot that web " +
                 "ball\"). Off: aimed at where they stood when it started making it.")]
        [SerializeField] private bool giantWebTracks = true;
        [Tooltip("Bull Charge: the bugs in its way (its own minions too) are knocked flying aside, this far (x) and this " +
                 "high (y), in metres; they're not hurt. 0, 0 = it runs through them.")]
        [SerializeField] private Vector2 chargeKnockBugs = new(3.5f, 1.2f);
        [Tooltip("Ticking Bomb: seconds from when it starts flashing to the blast. Killed before then, it doesn't go off.")]
        [Min(0.5f)]
        [SerializeField] private float bombSeconds = 4f;
        [Tooltip("It blows itself up, and that beats it (its Set On Death bools are set as usual). Off: it lives on, " +
                 "and the bomb comes again after Special Cooldown.")]
        [SerializeField] private bool bombKillsItself = true;
        [Tooltip("How far the blast reaches, in metres: the player within it is hurt (Special Player Event) and thrown " +
                 "away (x high, y far); loose things are blown away and bugs knocked flying (not hurt).")]
        [Min(0.5f)]
        [SerializeField] private float bombRadius = 3f;
        [SerializeField] private Vector2 bombLaunch = new(2.5f, 5f);
        [Tooltip("How hard loose things are blown away (like a thrown blast's push).")]
        [Min(0f)]
        [SerializeField] private float bombPush = 6f;
        [Tooltip("The blast's effects (Effect Pool) and how big they are, and its sound.")]
        [SerializeField] private GameObject[] bombEffects = Array.Empty<GameObject>();
        [Min(0f)]
        [SerializeField] private float bombEffectSize = 2.5f;
        [SerializeField] private AudioClip bombSound;
        [Tooltip("The beep with each flash.")]
        [SerializeField] private AudioClip bombBeep;
        [Tooltip("The colour it flashes.")]
        [SerializeField] private Color bombFlash = new(1f, 0.12f, 0.05f);
        [Tooltip("Flashes per second as it starts (x) and just before the blast (y).")]
        [SerializeField] private Vector2 bombBlinks = new(2f, 10f);
        [Tooltip("How much bigger it swells by the end, as a share of its size (0.15 = 15%).")]
        [Range(0f, 1f)]
        [SerializeField] private float bombSwell = 0.15f;
        [Tooltip("While it ticks, it takes this many times the damage from hits, knock-outs and blasts (2 = double), so " +
                 "the player has a real chance to beat it before it goes off.")]
        [Min(0.1f)]
        [SerializeField] private float bombDamageTaken = 2f;

        [Header("Hiding in pumpkins")]
        [Tooltip("Chance (0 to 1) that, when it would run away low on health, it hides in the nearest tree pumpkin " +
                 "lying on the floor instead (within Hide Range): the pumpkin rots black and bursts into Hide Burst Count " +
                 "Hide Bursts; the roach has eaten its candies. Smashed first, the roach dies inside. 0 = never. Normal " +
                 "cockroaches 1 in 5 (0.2), small ones 1 in 17.")]
        [Range(0f, 1f)]
        [SerializeField] private float hideChance;
        [Tooltip("How far it looks for a tree pumpkin to hide in, in metres.")]
        [Min(1f)]
        [SerializeField] private float hideRange = 6f;
        [Tooltip("What bursts out of the rotten pumpkin: a Prefab Link to e.g. Cockroach_Small (a prefab can't link to itself).")]
        [SerializeField] private PrefabLink hideBurst;
        [Min(0)]
        [SerializeField] private int hideBurstCount = 3;
        [Tooltip("How long the pumpkin takes to rot black and burst, in seconds.")]
        [Min(0.5f)]
        [SerializeField] private float rotSeconds = 5.5f;
        [Tooltip("Dark puffs from the rotting pumpkin, and the burst's effects (Effect Pool).")]
        [SerializeField] private GameObject[] rotPuffs = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] rotBurstEffects = Array.Empty<GameObject>();
        [Tooltip("The hissing from inside it (one at random, more often as it rots), the burst, and the squelch when it's smashed first.")]
        [SerializeField] private AudioClip[] rotHiss = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip rotBurstSound;
        [SerializeField] private AudioClip rotSquashSound;
        [Tooltip("The tree pumpkin's pieces, spawned without its candy (Pumpkin_On_Tree: pumpkin_2_Drop).")]
        [SerializeField] private GameObject rotPieces;

        [Header("White anomaly (rare)")]
        [Tooltip("Chance (0 to 1) that a bug turns out to be the rare white one as it appears: 0.003 = about 1 in 333 " +
                 "(user, 2026-11-10: rarer, was 0.01). Never a " +
                 "boss or a tree spider. It's small and white and never bites: it only runs, Anomaly Speed times as fast, " +
                 "keeping away from the player. Killing it gives the player the bonus round's Candy Helmet for Anomaly " +
                 "Helmet Seconds. It isn't part of its spawner's wave, and the bonus round doesn't wait for it.")]
        [Range(0f, 1f)]
        [SerializeField] private float anomalyChance = 0.003f;
        [Min(0.1f)]
        [SerializeField] private float anomalySpeed = 1.5f;
        [Min(0f)]
        [SerializeField] private float anomalyHelmetSeconds = 10f;
        [Tooltip("It keeps at least this far from the player, in metres: closer, it runs off to the furthest spot it can " +
                 "reach; further, it scurries about, but never to a spot (a bug, a pumpkin) nearer the player than this, " +
                 "or past them on the way.")]
        [Min(1f)]
        [SerializeField] private float anomalyKeepAway = 6f;
        [Tooltip("Its white look: the white mini boss's painted material for its kind, put on its body.")]
        [SerializeField] private Material anomalyMaterial;
        [Tooltip("Sparkles it carries (made as its child).")]
        [SerializeField] private GameObject anomalyGlow;
        [Tooltip("Played where it dies (Effect Pool) when the player kills it.")]
        [SerializeField] private GameObject anomalyPop;
        [SerializeField] private AudioClip anomalyRewardSound;
        [Tooltip("The white bug is always a small white cockroach: a bug of another kind (a spider, a bee) that turns " +
                 "out white becomes one of these instead, where it appeared. Empty: it stays its own kind (the roaches).")]
        [SerializeField] private GameObject anomalyBody;
        [Tooltip("The rare one is THIS instead, for every kind (user 2026-11-05: the white cockroach swapped for the " +
                 "rainbow flying slime, Rainbow_Slime): made where the bug appeared, and the bug is gone. Empty: the " +
                 "white bug as above.")]
        [SerializeField] private GameObject anomalySwap;
        [Tooltip("Seconds it runs about (random between) before it dives into the closest tree pumpkin and is gone.")]
        [SerializeField] private Vector2 anomalyLifetime = new(25f, 40f);
        [Tooltip("Its health. It takes hits like a normal bug (Toughness 1): 2 = one good throw of a tree pumpkin kills " +
                 "it, a soft lob does half. It keeps away, so a throw (or a flying punch) is the way to catch it.")]
        [Min(1f)]
        [SerializeField] private float anomalyHealth = 1f;

        [Header("Stuck leap (user 2026-11-26: \"when the cockroach feel stucked, make them fly a bit and jump on Player\")")]
        [Tooltip("When the stuck watchdog finds it stuck (still for Stuck Leap After seconds while it should be coming or " +
                 "circling), it springs up and flies in an arc over whatever held it, landing next to the player: a hit if " +
                 "they're still there. Off: it is put back on the NavMesh, as before.")]
        [SerializeField] private bool stuckLeap;
        [Tooltip("Seconds it must stand stuck first (the watchdog's usual is 6).")]
        [Min(1f)]
        [SerializeField] private float stuckLeapAfter = 3f;
        [Tooltip("How high the arc goes over the higher of its two ends, in metres.")]
        [Min(0.2f)]
        [SerializeField] private float stuckLeapHeight = 1.3f;
        [Tooltip("How fast it flies across, in metres a second (the flight takes 0.6-1.6 s).")]
        [Min(1f)]
        [SerializeField] private float stuckLeapSpeed = 7f;

        [Header("Sounds")]
        [SerializeField] private AudioClip[] noticeSounds = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] hitSounds = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip blockedSound;
        [Range(0f, 1f)]
        [SerializeField] private float volume = 1f;
        [Tooltip("Squashed flat (a killing hit from above on the ground): one of these, at random and never the same twice in " +
                 "a row, a little higher or lower each time (Squash Pitch).")]
        [SerializeField] private AudioClip[] squashSounds = Array.Empty<AudioClip>();
        [Tooltip("...and now and then (Squash Extra Chance) one of these on top. Not Cartoon_pancake_flat_1/2: despite " +
                 "the name they're falling whistles (user, 2026-11-03: the flattening used a falling sound).")]
        [SerializeField] private AudioClip[] squashExtras = Array.Empty<AudioClip>();
        [Range(0f, 1f)]
        [SerializeField] private float squashExtraChance = 0.5f;
        [Range(0f, 1f)]
        [SerializeField] private float squashVolume = 0.9f;
        [SerializeField] private Vector2 squashPitch = new(0.9f, 1.12f);
        [Tooltip("At most this many alert, attack and web sounds play at once, counting every enemy (a swarm doesn't " +
                 "pile them up). Hit and blocked sounds always play.")]
        [Min(1)]
        [SerializeField] private int maxVoices = 3;
        [Tooltip("The same sound isn't started again, by any enemy, within this many seconds.")]
        [Min(0f)]
        [SerializeField] private float sameSoundGap = 0.3f;
        [Tooltip("Winding up to strike while the player looks away (beside or behind them), it hisses one of its Notice " +
                 "Sounds, which always plays, so they can turn round and dodge. In view it winds up silently, as before. " +
                 "Off: never.")]
        [SerializeField] private bool warnWhenUnseen = true;
        [Tooltip("How far from where the player is looking, in degrees, it counts as unseen (70 = beside or behind " +
                 "them). 0 counts as 70.")]
        [Range(0f, 180f)]
        [SerializeField] private float unseenAngle = 70f;

        private const string PlayerVariable = "Player";
        private const string PlayerDamageFsm = "Damage";
        private const string PlayerHealthFsm = "PlayerHealth";
        // A held thing's Damage FSM state that takes one point off its health with its hit look and sound.
        private const string OwnHitState = "Deal 1 damage";
        private const string SpawnedStuffVariable = "CurrentlySpawnedStuffs";
        private const float SensesEvery = 0.2f;
        private const float RepathEvery = 0.25f;
        // Faster than this (m/s) it's surely moving...
        private const float MovingSpeed = 0.5f;
        // ...slower, it only counts as moving if it got this far (m) over the last Still Window seconds: one pressing
        // against a wall or the others jitters about on the spot.
        private const float StillDistance = 0.06f;
        private const float StillWindow = 0.25f;
        // Standing still this many seconds, its legs stop: no running on the spot (e.g. it can't get any closer).
        private const float StillGrace = 0.2f;
        private const float NoticeSeconds = 0.5f;
        private const float TurnSpeed = 540f;
        private const float LungeLead = 0.15f;
        // An unseen bug further from the player than this (metres) doesn't hiss before it strikes.
        private const float WarnRange = 6f;

        private static readonly List<SpiderBrain> spiders = new();
        private static readonly Collider[] touching = new Collider[32];
        private static readonly RaycastHit[] sightHits = new RaycastHit[16];
        private static readonly List<PlayMakerFSM> fsmBuffer = new();
        private static int attackersNow;
        private static int webShootersNow;
        // Bravery in numbers, for each kind (Spider, Cockroach, Bee): how many are about, and since when they're brave.
        private sealed class Courage
        {
            public int count;
            public bool brave;
            public float since;
        }
        private static readonly Dictionary<string, Courage> courage = new();
        private static int courageFrame = -1;
        // The squash sounds played last (by any bug), so the next isn't the same.
        private static AudioClip lastSquash;
        private static AudioClip lastSquashExtra;
        // Flattened by a killing hit from above (user, 2026-11-03): its height and width as shares of what they were, and how
        // quickly, in seconds.
        private const float FlatHeight = 0.15f;
        private const float FlatWidth = 1.3f;
        private const float FlatSeconds = 0.06f;
        // The killing hit has to be this recent, in seconds, to flatten it.
        private const float FlatHitSeconds = 0.5f;
        private string kindTag;
        // The one spider on the player's face (Cling To Face), if any.
        private static SpiderBrain clinger;
        // Every enemy's sounds together: when the ones playing end, and when each sound last started.
        private static readonly List<float> voiceEnds = new();
        private static readonly Dictionary<AudioClip, float> soundStarted = new();
        private static readonly Collider[] nearby = new Collider[48];
        private static XROrigin player;
        // The player's walking (the thumbstick's Dynamic Move Provider and the Arm Swing Move Provider), looked up when a
        // shot is aimed and let go of straight after.
        private static readonly List<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.ContinuousMoveProvider> playerMovers = new();

        private NavMeshAgent agent;
        private AudioSource speaker;
        private Knockback knockback;
        private readonly List<PlayMakerFSM> fsms = new();
        private PlayMakerFSM healthFsm;
        private FsmFloat health;
        private float startHealth;

        private State state;
        private float stateUntil;
        private bool noticed;
        private Transform targetObject;
        private float targetRadius;
        // Go For (the PlayGround's cauldron defence, 2026-11-16): the object was handed over by code, not found by Target
        // Tag, so when it's gone it goes back to the player. A change asked for mid attack waits (Switch Waiting).
        private bool targetFromCode;
        private bool switchWaiting;
        private Transform switchTo;
        private float switchStandOff;
        // The stuck watchdog: when it last looked, since when it hasn't moved, and from where.
        private float nextStuckCheck;
        private float stuckSince = -1f;
        private Vector3 stuckFrom;
        private float nextTargetSearch;
        private bool hasTurn;
        private bool turnCounted;
        private bool grounded;
        private float wingsOffAt;
        private float animationDrop;
        private bool dropShown;
        // A flier's height above the floor (metres), what it cruises at now, and its bob's phase.
        private float flyLift;
        private float cruiseNow;
        private float nextCruiseChange;
        private float bobPhase;
        private readonly List<Transform> wings = new();
        // Its Toughness has been multiplied by Wingless Toughness (only ever once).
        private bool winglessTough;
        private bool fled;
        // The rare white bug: it only runs. Until when it keeps its way, when it may pick a new one, and whether it's
        // running away from the player.
        private bool anomaly;
        private float scurryUntil;
        private float nextScurryPick;
        private bool scurryAway;
        private float anomalyLeaveAt;
        // A white bug being made in place of a bug of another kind: it doesn't turn into another one.
        private static bool makingWhite;
        // The tree pumpkin it's running to, to hide in.
        private Transform hideTarget;
        private float nextHidePath;
        // Calling minions: done (once), how many are still to come, and when the next one may.
        private bool called;
        private int minionsLeft;
        private float nextMinion;
        private float lastSeen;
        private float nextSenses;
        private float nextRepath;
        private float nextAttack;
        private float nextFlinch;
        private float weakFlinchUntil;
        private float nextWeakFlinch;
        private Vector3 weakFlinchAway;
        private bool weakFlinching;
        private State weakFlinchState;
        // Stun guard: until when nothing can stop it, and the frame of the last stop (one hit's knock-back and flinch
        // come in the same frame and count as one stop).
        private float stunGuardUntil;
        private int stunFrame = -1;
        // Stun cap on: a stop running now (from its hit until it's back on its feet), and by when it must be over.
        private bool stunActive;
        private float stunCapUntil;
        private HitFreeze freezer;
        // A low-health boss shrugged off the hit of that frame (Hit Settings > Low Health Stun Chance, one roll per hit).
        private bool stunResisted;
        // Stun-lock escape (a boss; Hit Settings, user 2026-12-17): when its recent hits and stops came, until when it runs
        // off after a fart (nothing stops it), and when it may do that again.
        private readonly List<float> lockHits = new();
        private readonly List<float> lockStops = new();
        private float escapeUntil;
        private float nextEscape;
        // Where its agent was going before a weak flinch stopped it, so it carries on afterwards.
        private bool resumeAgent;
        private bool resumeTurning;
        private float burstUntil;
        private bool pausing;
        // When it last stopped moving while it meant to walk or run (-1: it's moving).
        private float stillSince = -1f;
        // How far it got over the last Still Window (checked every Still Window seconds).
        private Vector3 movedFrom;
        private float movedCheckAt;
        private float movedLately = 1f;
        private float orbitAngle;
        private float orbitDirection = 1f;
        private float nextOrbitFlip;
        private Vector3 home;
        private Vector3 fullScale;
        private float bornAt;
        private string playing;
        private SizeSettings kind;
        private SizeClass kindName;
        private float appearStart;
        private Vector3 modelsHome;
        private bool appearTimed;
        // Until then it hangs where it came out, facing the player (Hold Off).
        private float holdUntil;
        // Bee tactics: this dive is a feint; swung at, it pulls up and strikes back (with a quick wind-up); it was called
        // into a swarm dive or a rush (so it doesn't call others); a boss's next rush; hanging for a rush until then.
        private bool feinting;
        private bool strikeBack;
        private bool quickWindUp;
        private bool calledIn;
        private float nextRush;
        private float rushHoldUntil;
        // Kamikaze dives: this dive is its last (it blows up at the end), when it gives up and blows up anyway, how far
        // through its flashes it is and whether it's lit; and a boss's rush volley: its sting goes at this time (0: none).
        private bool kamikaze;
        private float kamikazeUntil;
        private float kamikazePhase;
        private bool kamikazeLit;
        private float volleyAt;
        // A rush volley's sting still goes this many seconds late (it was dodging or flinching as the rush came), then not.
        private const float VolleyGrace = 1.5f;
        private readonly HashSet<string> missingAnimations = new();

        private AttackMove move;
        private float attackStart;
        private bool attackResolved;
        // A face leap's shove (height, distance), given as it lets go of the face.
        private Vector2 pendingPush;
        // A face leap going on through the player (Through Player): which way, how far is left, and how long it takes.
        private bool passStarted;
        private Vector3 passDirection;
        private float passLeft;
        private float passSeconds;
        // A face leap that missed (user 2026-12-17): it flies on along its track, fluttering, then lands and runs on.
        private bool missFlying;
        private float missStart;
        private Vector3 missDirection;
        private float missDropFrom;
        // Goo on the face while it clings (user 2026-12-17): when it started clinging and when the next goo comes.
        private float clingStart;
        private float clingGooAt;
        // How far the face leap's shove sent the player (metres): one going through flies that much further.
        private float shoveDistance;
        private float lungeLeft;
        private float lungeTotal;
        private float hitShownUntil;

        private float nextDodge;
        // Slides: sliding now (its Dodge state is a slide), and whether this slide has hit the player yet.
        private bool sliding;
        private bool slideHit;
        private float nextThreatScan;
        private float lastThreatScan = -1f;
        private Vector3 dodgeVelocity;
        private readonly List<Transform> hands = new();
        private readonly Dictionary<Transform, Vector3> lastThreatPoints = new();

        private float nextWeb;
        private bool isShooting;
        private bool webLaunched;
        private float webStart;
        private Transform webHold;
        private GameObject heldWeb;
        private Vector3 heldWebScale;

        // Its special move: which part of it is under way, and when it may come again.
        private SpecialPhase specialPhase;
        private float nextSpecial;
        // A charge: which way, how far is left, whether it has hit, and how long it has been stuck against something.
        private Vector3 chargeDirection;
        private float chargeLeft;
        private bool chargeHit;
        private float chargeStuck;
        // How far it has run since its last puff of dust, and the bugs it has knocked flying this charge.
        private float chargeDustGap;
        private readonly HashSet<SpiderBrain> knockedThisCharge = new();
        // Ticking Bomb: when it goes off (-1: not ticking), how far through its flashes it is, whether it's lit, the
        // renderers that flash, and its models' size before it swelled.
        private float bombAt = -1f;
        private float bombPhase;
        private bool bombLit;
        private readonly List<Renderer> bombRenderers = new();
        private MaterialPropertyBlock bombBlock;
        private Vector3 bombModelsScale;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        // Face leap: how high (metres) its model is lifted right now, and how fast it's falling when it lets go.
        private float leapLift;
        private float leapDropFrom;
        private float leapFallSpeed;
        private bool leapShown;
        // Clinging to the player's face (Cling To Face): the next bite and when it crawls again after one, the hands it
        // watches for slaps (where each was, and whether it was on it), where it was itself, the head's last position (a
        // jump = a teleport or a fall), and the models' own turn to give back when it lets go.
        private float clingBiteAt;
        private float clingCrawlAt;
        private Transform[] clingHands = Array.Empty<Transform>();
        private readonly Vector3[] clingLastHand = new Vector3[2];
        private readonly bool[] clingHandTouching = new bool[2];
        private Vector3 clingLastAt;
        private Vector3 clingLastHead;
        private float clingWiggleSeed;
        private bool posedOnFace;
        // Slapped off the face, it's flung away from the player as it falls: which way, and how much further.
        private Vector3 flungAway;
        private float flungLeft;
        private Quaternion modelsHomeRotation = Quaternion.identity;
        private Game.Locomotion.DeathCameraFall deathFall;
        private bool runningAway;
        private readonly List<Collider> bodyColliders = new();
        private readonly List<Vector3> bodyColliderCentres = new();

        /// <summary>What it's doing right now (for debugging and FSMs that want to know).</summary>
        public string Doing => state.ToString();

        /// <summary>The rare white bug (White anomaly): small, never bites, only runs.</summary>
        public bool IsAnomaly => anomaly;

        /// <summary>Whether this is the rare white bug (not part of waves; the bonus round doesn't wait for it).</summary>
        public static bool IsAnomalyBug(GameObject enemy) =>
            enemy != null && enemy.TryGetComponent(out SpiderBrain brain) && brain.anomaly;

        /// <summary>For testing: the next bug that appears is a white one (if it can be).</summary>
        public static bool ForceNextAnomaly;

        /// <summary>For testing: every kamikaze bee's next attack is its kamikaze dive (until set back to false).</summary>
        public static bool ForceKamikaze;

        /// <summary>
        /// For testing: the next mini boss the player beats without it hurting them comes back as its chaos version
        /// (Mini Boss Chaos), whatever the chance.
        /// </summary>
        public static bool ForceNextChaosRebirth;

        /// <summary>On its kamikaze dive right now (it blows up at the end of it).</summary>
        public bool IsKamikaze => kamikaze;

        /// <summary>Which size it turned out to be: Small, Normal or Boss.</summary>
        public string SizeName => kindName.ToString();
        /// <summary>True while its Stun Guard is up: hits hurt but don't stop it (for debugging and FSMs).</summary>
        public bool IsStunGuarded => stunGuardSeconds > 0f && Time.time < stunGuardUntil;

        // A Stun Cap is set (the mini bosses): stops are capped, and its guard starts on its real recovery.
        private bool CapsStun => maxStunSeconds > 0f && stunGuardSeconds > 0f;

        /// <summary>
        /// When the stop running now must be over (Time.time): its Stun Cap. Infinity without one or when it isn't
        /// stopped. Enemy Hit Damage and Run Powers fit their knock-backs, stands and freezes inside it.
        /// </summary>
        public float StunEndBy => CapsStun && stunActive ? stunCapUntil : float.PositiveInfinity;

        /// <summary>
        /// With a Stun Cap: already stopped, or its Stun Guard up, from an earlier hit (not this frame's). Hits then
        /// hurt (and kill) but don't freeze it or count towards a stun-lock escape.
        /// </summary>
        public bool StunProtected => CapsStun && stunFrame != Time.frameCount && (stunActive || Time.time < stunGuardUntil);

        // Seconds left of the stop running now (infinity without a Stun Cap).
        private float StunLeft => Mathf.Max(0f, StunEndBy - Time.time);

        private float WalkSpeed => walkSpeed * Pace * (grounded ? groundSpeed : 1f);
        private float RunSpeed => runSpeed * Pace * (grounded ? groundSpeed : 1f);
        // The big boss's bugs (Boss Minion) rest only a tenth as long after an attack: they come again at once.
        private float Rest => bossMinion ? BossMinionRest : kind != null ? kind.rest : 1f;
        private const float BossMinionRest = 0.1f;
        // A mini boss that hunts the player down (Aggressive Boss); the big boss's bugs hunt too (Boss Minion).
        private bool Aggressive => (aggressiveBoss && kindName == SizeClass.Boss || bossMinion) && !GoesForObject && !anomaly;
        // A mini boss winding up or attacking, with Unstoppable Attacks: its bites use Unstoppable Player Event.
        private bool BossAttacking => unstoppableAttacks && kindName == SizeClass.Boss && !GoesForObject && !anomaly &&
                                      (state == State.Prepare || state == State.Attack);
        // ...and in the middle of one of its unstoppable attacks (its jumps; the attack is only picked as its wind-up
        // ends, so the wind-up itself can still be stopped): nothing stops it now.
        private bool Unstoppable => BossAttacking && state == State.Attack && move != null && move.unstoppable;

        /// <summary>Flying right now (a flier that hasn't lost its wings).</summary>
        public bool IsFlying => flies && !grounded;

        /// <summary>A boss (its Size is Boss).</summary>
        public bool IsBoss => kindName == SizeClass.Boss;

        /// <summary>
        /// A chaos mini boss: it came back after the player beat it without it hurting them (Mini Boss Chaos): more
        /// health, harder blows, more EXP, a red aura.
        /// </summary>
        public bool IsChaos => chaos;
        /// <summary>The object it goes for now instead of the player (the tree, the cauldron); null while it's after the player.</summary>
        public Transform GoingFor => GoesForObject ? targetObject : null;
        // A flying boss with Stays High (the bee bosses): up high, shooting, diving only now and then.
        private bool StaysHigh => staysHigh && kindName == SizeClass.Boss && IsFlying && !anomaly;
        // How much further it may chase a backing-off player while it stings (fliers with Homing Sting; 0 otherwise).
        private float HomingExtra => flies && homingSting ? homingReach : 0f;

        // On the ground a flier uses its Grounded animations, or its flying ones while those aren't made yet.
        private string Look(string ground, string flying) => grounded && HasAnimationQuiet(ground) ? ground : flying;
        private string IdleLook => Look(groundIdleAnimation, idleAnimation);
        private string WalkLook => Look(groundWalkAnimation, walkAnimation);
        private string RunLook => IsLimping ? limpAnimation : Look(groundRunAnimation, runAnimation);
        private string AlertLook => Look(groundAlertAnimation, alertAnimation);
        private string HitLook => Look(groundHitAnimation, hitAnimation);

        /// <summary>
        /// Raised with the same names as the events it sends its FSMs (Noticed, Attack, Bite, Blocked, ...), and with
        /// "Warned" (not sent to its FSMs) when it hisses before striking a player who looks away.
        /// </summary>
        public event Action<SpiderBrain, string> Signalled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            spiders.Clear();
            attackersNow = 0;
            webShootersNow = 0;
            courage.Clear();
            courageFrame = -1;
            lastSquash = null;
            lastSquashExtra = null;
            clinger = null;
            playingDead = null;
            ForcePlayDeadChance = null;
            voiceEnds.Clear();
            soundStarted.Clear();
            player = null;
            ForceNextAnomaly = false;
            makingWhite = false;
            ForceKamikaze = false;
            ForceNextChaosRebirth = false;
            Started = null;
        }

        /// <summary>
        /// An enemy has started: its size and health are set and it is about to appear. Story Boss Escape uses it to
        /// bring a room's mini boss up out of the hole it dug, carrying its seed piece. Moving it here is safe.
        /// </summary>
        public static event Action<SpiderBrain> Started;

        // ---- For a look-only copy (Story Boss Escape: the room's mini boss running off before its fight) ----
        public Transform LookModels => models;
        public Animator LookAnimator => animator;
        public string LookRun => winging ? alertAnimation : runAnimation;
        public float LookRunSpeed => runAnimationSpeed;
        public string LookAppear => appearAnimation;
        public string LookAlert => alertAnimation;
        public AudioClip[] LookNoticeSounds => noticeSounds;

        /// <summary>Its middle size for its Size setting (a Random one counts as Normal).</summary>
        public float LookScale
        {
            get
            {
                var k = size == SizeClass.Boss ? boss : size == SizeClass.Small ? small : normal;
                return 0.5f * (k.scale.x + Mathf.Max(k.scale.x, k.scale.y));
            }
        }

        // ---- For the bug merge (Bug Merge, user 2026-12-04/05: too many of one kind merge into one big fat green bug) ----

        /// <summary>Every bug that's switched on right now (a dead one, or one merging, is switched off). Read only.</summary>
        public static IReadOnlyList<SpiderBrain> All => spiders;

        /// <summary>Its kind: its prefab's name up to the first '_' (Spider_Small: Spider).</summary>
        public string KindTag => kindTag;

        /// <summary>A fat bug out of a bug merge (it never merges again).</summary>
        public bool IsMerged => merged;

        /// <summary>
        /// A minion a mini boss called out low on health (Calling minions): it never merges, even after its boss dies
        /// (user, 2026-12-06: "keep them as small one").
        /// </summary>
        public bool IsCalledMinion => calledMinion;

        /// <summary>
        /// Makes it a called minion (Is Called Minion): it never merges. For bugs another boss calls (Pumpkin Boss Brain's
        /// roar and vomit, user 2026-12-07). Safe to call straight after Instantiate.
        /// </summary>
        public void MarkCalledMinion() => calledMinion = true;

        /// <summary>True for a bug a boss let out (Mark Boss Minion): the big boss's, or a mini boss's called minion.</summary>
        public bool IsBossMinion => bossMinion;

        /// <summary>
        /// A bug the big boss (Pumpkin Boss Brain: the pumpkin boss, the Christmas snowman) let out: its roar, its vomit,
        /// its punch bugs (user, 2026-12-09: "Minion summoned by Boss has maximum aggressive, don't have to wait turn to
        /// attack and keep attacking non stop"). It never waits for a turn (nor takes one from the other bugs), hunts like
        /// an Aggressive mini boss (no circling or backing off) and rests a tenth as long between attacks (each still with
        /// its wind-up). It is a called minion too (never merges). The mini bosses' called minions get it too (Call Minion;
        /// user, 2026-12-10: "Yes, non-stop"). Safe to call straight after Instantiate.
        /// </summary>
        public void MarkBossMinion()
        {
            bossMinion = true;
            calledMinion = true;
        }

        /// <summary>It goes for something other than the player (a tree spider going for its tree pumpkins).</summary>
        public bool GoesForThings => GoesForObject;

        /// <summary>
        /// A small or normal bug free to merge right now: not a boss, giant or fat one, a mini boss's minion, the white bug,
        /// a tree spider, a kamikaze bee on its dive, nor one appearing, hanging back, winding up, biting, hit, dodging,
        /// shooting, clinging or dying.
        /// </summary>
        public bool CanMerge =>
            enabled && !merged && !calledMinion && kindName != SizeClass.Boss && !anomaly && !chaos && !kamikaze && !GoesForObject && !Holding &&
            !rare && !rarePending &&
            health != null && health.Value > 0f &&
            (state == State.Idle || state == State.Wander || state == State.Notice || state == State.Chase ||
             state == State.Circle || state == State.Retreat || SitsOnWings);

        /// <summary>Its health now (0 without a Health FSM).</summary>
        public float HealthNow => health != null ? Mathf.Max(0f, health.Value) : 0f;

        /// <summary>
        /// Right after a bug merge makes it (before its Start): it starts with this much health instead of its size's (0 =
        /// its size's), at this point of its size's scale range (0 = the smallest, 1 = the biggest) instead of a random
        /// one, and it never merges.
        /// </summary>
        public void MadeByMerge(float value, float sizeAt)
        {
            merged = true;
            startWithHealth = value;
            mergedSizeAt = Mathf.Clamp01(sizeAt);
        }

        /// <summary>
        /// The one giant of a room without a swarm (Adventure's THE GIANT): this many times as big and as tough. It never comes
        /// back as a chaos one (it's the room's only fight). Call it from Started.
        /// </summary>
        public void MakeGiant(float bigger, float tougher)
        {
            giant = true;
            fullScale *= Mathf.Max(1f, bigger);
            transform.localScale *= Mathf.Max(1f, bigger);
            // (The secret pumpkin's giant roach with its own health, Adventure Roaches: never both.)
            if (health == null || HasGiantHealth) return;
            health.Value = Mathf.Max(1f, Mathf.Round(health.Value * Mathf.Max(1f, tougher)));
            startHealth = health.Value;
        }

        private bool giant;
        private bool merged, calledMinion, bossMinion;
        private float startWithHealth, mergedSizeAt;

        private void Awake()
        {
            // Its kind for Bravery in numbers: the prefab's name up to the first '_' (Spider_Small: Spider).
            var named = gameObject.name;
            int cut = named.IndexOf('_');
            kindTag = cut > 0 ? named.Substring(0, cut) : named.Replace("(Clone)", "").Trim();
            agent = GetComponent<NavMeshAgent>();
            TryGetComponent(out speaker);
            anomaly = RollAnomaly();
            if (anomaly && anomalySwap != null && !makingWhite)
            {
                BecomeSwap();
                return;
            }
            if (anomaly && anomalyBody != null && !makingWhite)
            {
                BecomeWhiteRoach();
                return;
            }
            ChooseSize();
            PickModel();
            if (models != null)
            {
                modelsHome = models.localPosition;
                modelsHomeRotation = models.localRotation;
            }
        }

        private void Start()
        {
            hasStarted = true;
            GetComponents(fsms);
            foreach (var fsm in fsms)
            {
                if (!fsm.FsmName.EndsWith("Health")) continue;
                healthFsm = fsm;
                health = fsm.FsmVariables.FindFsmFloat("health");
                break;
            }
            if (health != null) health.Value = Random.Range(kind.health.x, Mathf.Max(kind.health.x, kind.health.y) + 1);
            // Its health goes with its random size (whole numbers, at least 1).
            if (health != null && !Mathf.Approximately(sizeRollNow, 1f)) health.Value = Mathf.Max(1f, Mathf.Round(health.Value * sizeRollNow));
            // A fat bug out of a bug merge: the merged bugs' health added up, and bigger the more went in (Bug Merge).
            if (health != null && startWithHealth > 0f) health.Value = Mathf.Max(1f, Mathf.Round(startWithHealth));
            if (merged)
            {
                fullScale = Vector3.one * Mathf.Lerp(kind.scale.x, Mathf.Max(kind.scale.x, kind.scale.y), mergedSizeAt) * sizeRollNow;
                transform.localScale = fullScale * (growSeconds > 0f ? growFrom : 1f);
            }
            startHealth = health != null ? Mathf.Max(health.Value, 0.01f) : 1f;
            if (speaker != null) speaker.pitch = kind.pitch;
            if (TryGetComponent(out EnemyHitDamage hits))
            {
                hits.KnockBackDistance *= kind.knockBack;
                hits.SpareKillingBlow = SpareTooFastKill;
            }
            // It came back as a chaos one (a mini boss beaten without it hurting the player): after its health is set.
            if (chaosPending) BecomeChaos();
            // Story Boss Escape may move it to its hole here (before its home is taken).
            Started?.Invoke(this);

            home = transform.position;
            bornAt = Time.time;
            orbitAngle = Random.Range(0f, 360f);
            orbitDirection = Random.value < 0.5f ? -1f : 1f;
            bobPhase = Random.Range(0f, 10f);
            agent.avoidancePriority = Random.Range(35, 65);
            nextAttack = Time.time + Random.Range(0f, attackCooldown.y) * Rest;
            nextWeb =Time.time + Random.Range(2f, Mathf.Max(2f, webCooldown.y));
            EnemyHitDamage.AnyHit += OnAnyHit;
            EnemyHitDamage.WeakHit += OnWeakHit;
            EnemyHitDamage.Died += OnEnemyDied;
            if (special == SpecialMove.BullCharge) EffectPool.Warm(chargeDust, 4);
            if (KamikazeKind) Game.Weapons.Blast.Warm(kamikazeEffects);

            if (anomaly)
            {
                BecomeAnomaly();
                anomalyLeaveAt = Time.time + Random.Range(anomalyLifetime.x, Mathf.Max(anomalyLifetime.x, anomalyLifetime.y));
                // A good throw kills it.
                if (health != null) health.Value = startHealth = anomalyHealth;
                if (hits != null) hits.Toughness = 1f;
            }
            // After a win: this run's Defence level (429-Defence-Rebalance, 2026-12-27).
            StartDefence();
            // Now and then picked to molt into a rare one (Rare Bugs, user 2026-12-17).
            RollRare();
            if (Aggressive)
            {
                noticeOnSpawn = true;
                // The others make way for it (lower goes first).
                agent.avoidancePriority = 5;
            }

            // Out of a spider barrel: it sits dizzy where the barrel broke.
            if (barrelDizzy)
            {
                SitDizzy();
                return;
            }
            if (StartAppearing()) return;
            if (noticeOnSpawn && !Holding) Notice(true);
            else Enter(State.Idle, Random.Range(0.5f, 2f));
        }

        private void OnEnable()
        {
            spiders.Add(this);
            ForgetBarrel();
            WingsOnEnable();
            // A new spawn (or one back from a pool) starts with no stop and no guard.
            if (CapsStun)
            {
                stunActive = false;
                stunGuardUntil = 0f;
                stunFrame = -1;
                stunResisted = false;
            }
        }

        private void OnDisable()
        {
            EndDizzy();
            spiders.Remove(this);
            if (clinger == this) clinger = null;
            LeaveTrick();
            // (Dying, it turns upright by itself: Died In Trick.)
            if (state != State.Dead || !gameObject.activeInHierarchy) StandUpright();
            if (gang != null) LeaveGang();
            GiveUpTurn();
            StopShooting();
            Land();
            WingsOnDisable();
        }

        private void OnDestroy()
        {
            EnemyHitDamage.AnyHit -= OnAnyHit;
            EnemyHitDamage.WeakHit -= OnWeakHit;
            EnemyHitDamage.Died -= OnEnemyDied;
            RareCleanUp();
        }

        // ---- Walking and flying sound (Resources/Bug Sounds, user 2026-11-25) ----

        private AudioSource loopSource;
        private bool loopFlies;

        // A skitter loop while it walks (louder the faster) and a buzz loop while it flies: fades out when it stops or
        // dies, and swaps (after fading out) when it takes off or lands. No Bug Sounds asset: silent, as before.
        private void UpdateLoopSound()
        {
            var sounds = BugSoundSettings.Instance;
            if (sounds == null || Time.timeScale <= 0f) return;
            bool flying = IsFlying || winging;
            float want = 0f;
            if (state != State.Dead)
            {
                if (winging) want = WingVolume(sounds.FlyVolume);
                else if (flying) want = sounds.FlyVolume;
                else if (agent != null && agent.enabled && agent.isOnNavMesh)
                {
                    var velocity = agent.velocity;
                    velocity.y = 0f;
                    want = sounds.WalkVolume * Mathf.Clamp01(velocity.magnitude / sounds.WalkFullSpeed);
                }
            }
            if (loopSource != null && loopSource.clip != null && loopFlies != flying)
            {
                if (loopSource.volume > 0.01f)
                {
                    loopSource.volume = Mathf.MoveTowards(loopSource.volume, 0f, Time.deltaTime * 6f);
                    return;
                }
                loopSource.Stop();
                loopSource.clip = null;
            }
            if (loopSource == null || loopSource.clip == null)
            {
                var clips = flying ? sounds.FlyLoops : sounds.WalkLoops;
                if (want <= 0.001f || !BugSoundSettings.Has(clips)) return;
                if (loopSource == null) loopSource = MakeLoopSource(sounds);
                loopSource.clip = BugSoundSettings.Pick(clips);
                loopFlies = flying;
                if (winging && RoachWingSettings.Instance != null) loopSource.pitch *= RoachWingSettings.Instance.flutterPitch;
                loopSource.volume = 0f;
                // Each bug starts somewhere in the loop, so a crowd doesn't skitter in step.
                loopSource.time = Random.Range(0f, loopSource.clip.length * 0.9f);
                loopSource.Play();
            }
            loopSource.volume = Mathf.MoveTowards(loopSource.volume, want, Time.deltaTime * 4f);
            bool silent = loopSource.volume <= 0.001f && want <= 0.001f;
            if (silent && loopSource.isPlaying) loopSource.Pause();
            else if (!silent && !loopSource.isPlaying) loopSource.UnPause();
        }

        private AudioSource MakeLoopSource(BugSoundSettings sounds)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = sounds.NearDistance;
            source.maxDistance = sounds.FarDistance;
            source.dopplerLevel = 0f;
            source.priority = sounds.Priority;
            if (speaker != null) source.outputAudioMixerGroup = speaker.outputAudioMixerGroup;
            float pitch = Random.Range(sounds.PitchRange.x, sounds.PitchRange.y);
            if (kindName == SizeClass.Boss) pitch *= sounds.BossPitch;
            else if (kindName == SizeClass.Small) pitch *= sounds.SmallPitch;
            source.pitch = pitch;
            return source;
        }

        private void Update()
        {
            UpdateLoopSound();
            if (state == State.Dead) return;
            if (IsDying())
            {
                Die();
                return;
            }
            if (stunActive) UpdateStunRecovery();

            Grow();
            UpdateCourage();
            if (player == null) player = FindAnyObjectByType<XROrigin>();
            UpdateStuck();
            // On the face it never waits on the rest of the brain: no player or no NavMesh under it, it lets go.
            if (state == State.Cling && (player == null || player.Camera == null || !agent.isOnNavMesh)) LetGo(false);
            if (player == null || player.Camera == null || !agent.isOnNavMesh) return;

            // Low on health a boss calls its minions, even while it's knocked back or knocked out, and a bomb ticks.
            UpdateCall();
            UpdateBomb();
            UpdateRush();

            // Knockback moves the agent itself; wait until it's done. Knocked back while on the face (a big hit, a level-up
            // burst), it lets go; and a lifted one falls as it slides (the knock-back is its fling).
            if (knockback != null || TryGetComponent(out knockback))
            {
                if (knockback.IsKnockedBack)
                {
                    if (state == State.Cling) LetGo(true);
                    KnockedOutOfTrick();
                    if (gang != null) KnockedOutOfAct();
                    if (winging) KnockedOnWings();
                    flungLeft = 0f;
                    FallIfLifted();
                    return;
                }
            }

            if (StaysDizzy()) return;
            // On an errand of the rooftop's garden (a thieving bee, a web spider): that, instead of all of its own.
            if (errand != null && RunErrand()) return;
            // A roach with a broken back: from now on only its wings (Roach Wings, user 2026-12-30).
            if (shellBroken && UpdateWings()) return;

            // Its wait is over: now it comes.
            if (holdUntil > 0f && Time.time >= holdUntil)
            {
                holdUntil = 0f;
                if (noticeOnSpawn || Aggressive) Notice(true);
            }
            // A target change asked for mid attack (Go For) is made once the attack is over.
            if (switchWaiting) TrySwitchTarget();
            if (Time.time >= nextSenses) Sense();
            if (Time.time >= nextThreatScan) ScanThreats();
            if (IsFlying && groundBelowHealth > 0f && state != State.Appear && health != null && health.Value / startHealth <= groundBelowHealth)
                LoseWings();

            // A weak hit's flinch: a short jerk back, then whatever it was doing carries on.
            // Something bigger (a real hit, a dodge) took over: that state handles the agent from here.
            if (weakFlinching && state != weakFlinchState) weakFlinching = false;
            if (weakFlinching)
            {
                if (Time.time < weakFlinchUntil)
                {
                    agent.Move(weakFlinchAway * (weakFlinchPush / Mathf.Max(0.05f, weakFlinchSeconds) * Time.deltaTime));
                    FallIfLifted();
                    if (flies) UpdateHeight();
                    return;
                }
                weakFlinching = false;
                agent.isStopped = !resumeAgent;
                agent.updateRotation = resumeTurning;
            }

            // A rare bug's molt (nothing else runs while it shakes) and its jinks (Rare Bugs, user 2026-12-17).
            if (UpdateRare())
            {
                FallIfLifted();
                if (flies) UpdateHeight();
                return;
            }

            if (anomaly && Scurries(state))
            {
                DoScurry();
                FallIfLifted();
                if (flies) UpdateHeight();
                return;
            }

            if (kamikaze)
            {
                UpdateKamikaze();
                if (state == State.Dead) return;
            }

            // The later rooms' roaches, low on health: their one trick (Adventure Roaches, user 2026-12-24).
            UpdateTrick();
            // The early rooms' spiders and the barrel bees, in their group (Adventure Spiders and Bees, user 2026-12-24).
            if (gang != null) UpdateGang();

            switch (state)
            {
                case State.Appear: DoAppear(); break;
                case State.Idle: DoIdle(); break;
                case State.Wander: DoWander(); break;
                case State.Notice: DoNotice(); break;
                case State.Chase: DoChase(); break;
                case State.Circle: DoCircle(); break;
                case State.Prepare: DoPrepare(); break;
                case State.Attack: DoAttack(); break;
                case State.Retreat: DoRetreat(); break;
                case State.Flinch: DoFlinch(); break;
                case State.Flee: DoFlee(); break;
                case State.Dodge: DoDodge(); break;
                case State.WebShot: DoWebShot(); break;
                case State.WingsOff: DoWingsOff(); break;
                case State.Hide: DoHide(); break;
                case State.Special: DoSpecial(); break;
                case State.Cling: DoCling(); break;
                case State.Panic: DoPanic(); break;
                case State.PlayDead: DoPlayDead(); break;
                case State.Gang: DoGang(); break;
            }
            FallIfLifted();
            if (flies) UpdateHeight();
        }

        // ---- Senses ----

        private void Sense()
        {
            nextSenses = Time.time + SensesEvery;
            if (GoesForObject)
            {
                SenseObject();
                return;
            }
            float distance = PlayerDistance();
            bool hears = distance <= hearRange;
            bool sees = !hears && distance <= sightRange && CanSeePlayer();

            if (!noticed)
            {
                if (hears || sees || Aggressive) Notice(true);
                return;
            }

            if (Aggressive || hears || sees || distance <= sightRange) lastSeen = Time.time;
            else if (distance > loseInterestRange && Time.time - lastSeen > loseInterestSeconds) CalmDown();
        }

        private bool GoesForObject => target == TargetKind.TaggedObject;

        // Its object (e.g. the tree) is all it cares about: it goes for it as soon as one is there, and calms down if
        // it's gone.
        private void SenseObject()
        {
            if (targetObject == null || !targetObject.gameObject.activeInHierarchy)
            {
                targetObject = null;
                // Handed over by Go For and gone now (the cauldron broke): back after the player, not after a tag.
                if (targetFromCode)
                {
                    BackToPlayer();
                    return;
                }
                if (Time.time >= nextTargetSearch)
                {
                    nextTargetSearch = Time.time + 1f;
                    FindTargetObject();
                }
                if (targetObject == null)
                {
                    if (noticed) CalmDown();
                    return;
                }
            }
            if (!noticed) Notice(false);
            lastSeen = Time.time;
        }

        private void FindTargetObject()
        {
            if (string.IsNullOrEmpty(targetTag)) return;
            GameObject[] found;
            try { found = GameObject.FindGameObjectsWithTag(targetTag); }
            catch (UnityException) { return; }    // the tag doesn't exist in this project
            float best = float.MaxValue;
            foreach (var candidate in found)
            {
                if (candidate == null || !candidate.activeInHierarchy) continue;
                float d = (candidate.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; targetObject = candidate.transform; }
            }
            if (targetObject == null) return;
            // How far from its middle its surface is: its sphere's radius (most of it: the tree's sphere is generous),
            // otherwise its bounds.
            var scale = targetObject.lossyScale;
            if (targetStandOff > 0f)
                targetRadius = targetStandOff * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            else if (targetObject.TryGetComponent(out SphereCollider sphere))
                targetRadius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)) * 0.7f;
            else if (targetObject.TryGetComponent(out Collider any))
                targetRadius = Mathf.Max(any.bounds.extents.x, any.bounds.extents.z) * 0.8f;
            else targetRadius = 0.3f;
            targetRadius = Mathf.Max(0.2f, targetRadius);
            // One that keeps bugs out (the Pumpkin_Tree's NavMesh Keep Out): it stops just outside the hole that cuts, or
            // it could never get there, nor bite.
            if (agent != null && targetObject.TryGetComponent(out NavMeshKeepOut keepOut))
                targetRadius = Mathf.Max(targetRadius, keepOut.Reach(agent.agentTypeID) + 0.2f);
        }

        /// <summary>
        /// Changes what it goes for while it runs (the PlayGround's cauldron defence, user 2026-11-16: a player near the
        /// cauldron is attacked, a player far from it leaves the cauldron to the monsters). An object: it runs to it,
        /// stops Stand Off metres from its middle and bites it (the bite goes to the object's Bite Target, or to its FSM
        /// like the tree's); it never bites the player meanwhile. Null: it's after the player again. Mid wind-up, attack,
        /// face cling, special move, dodge, flight or hiding it changes once that's over. The white bug and the tree
        /// spiders (Target on Tagged Object in their prefab) keep what they go for.
        /// </summary>
        public void GoFor(Transform thing, float standOff = 0f)
        {
            if (anomaly || state == State.Dead || (target == TargetKind.TaggedObject && !targetFromCode)) return;
            switchTo = thing;
            switchStandOff = standOff;
            switchWaiting = true;
            TrySwitchTarget();
        }

        // The change Go For asked for, once it's free to turn to something else.
        private void TrySwitchTarget()
        {
            if (!switchWaiting) return;
            switch (state)
            {
                case State.Prepare:
                case State.Attack:
                case State.Cling:
                case State.Special:
                case State.WebShot:
                case State.Dodge:
                case State.Flee:
                case State.Hide:
                case State.WingsOff:
                    return;
            }
            switchWaiting = false;
            var thing = switchTo;
            switchTo = null;
            if (thing == null || !thing.gameObject.activeInHierarchy)
            {
                if (targetFromCode) BackToPlayer();
                return;
            }
            if (GoesForObject && targetObject == thing) return;
            target = TargetKind.TaggedObject;
            targetFromCode = true;
            targetObject = thing;
            targetRadius = Mathf.Max(0.2f, switchStandOff);
            // Already after the player: it carries on, now after the object (the chase and the circling follow it).
            if (noticed) lastSeen = Time.time;
        }

        // Go For's object is gone or given back: after the player again, at once if it was after the object (it's angry
        // already; a spider that lost interest calms down by itself as usual).
        private void BackToPlayer()
        {
            bool wasAfter = noticed;
            target = TargetKind.Player;
            targetFromCode = false;
            targetObject = null;
            if (!wasAfter) return;
            lastSeen = Time.time;
            if (state == State.Circle) Enter(State.Chase, 0f);
        }

        // Nothing solid between its eyes and the player's head. Loose things (props, other enemies, the player's own
        // body) don't block the view.
        private bool CanSeePlayer()
        {
            var eyes = transform.position + Vector3.up * (0.3f * Size() + flyLift);
            var head = player.Camera.transform.position;
            var toHead = head - eyes;
            int count = Physics.RaycastNonAlloc(eyes, toHead.normalized, sightHits, toHead.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = sightHits[i];
                if (hit.collider.transform.IsChildOf(transform) || IsPlayer(hit.collider)) continue;
                var body = hit.collider.attachedRigidbody;
                if (body != null && (!body.isKinematic || body.GetComponent<NavMeshAgent>() != null)) continue;
                return false;
            }
            return true;
        }

        /// <summary>Makes it notice the player now (e.g. from an FSM); it tells the spiders around it.</summary>
        public void Notice()
        {
            Notice(true);
        }

        /// <summary>
        /// For an enemy just made by a boss or a spawner: it comes for the player as soon as it's out (like Notice On
        /// Spawn) instead of looking around first. Safe to call straight after Instantiate.
        /// </summary>
        public void ComeAtOnce()
        {
            noticeOnSpawn = true;
            // Until Start has run, and while it climbs out, its state is Appear: Start, or the end of appearing, does it.
            if (state != State.Appear) Notice(true);
        }

        /// <summary>
        /// For a boss that just came out (Spawn From Barrels' Boss Wait): it hangs there facing the player for this many
        /// seconds before it comes for them; hitting it ends the wait at once. Safe to call straight after Instantiate.
        /// </summary>
        public void HoldOff(float seconds)
        {
            if (seconds > 0f) holdUntil = Time.time + seconds;
        }

        private bool Holding => holdUntil > 0f && Time.time < holdUntil;

        private void Notice(bool tellFriends)
        {
            // Holding off (Hold Off): it doesn't come yet, whoever calls (its senses, the bees around it).
            if (Holding) return;
            // A playful slime (Peaceful) never comes for the player.
            if (peaceful) return;
            if (state == State.Dead || noticed) return;
            if (GoesForObject && targetObject == null) return;
            noticed = true;
            lastSeen = Time.time;
            // One that Stays High shoots first: its first dive waits a full High Wait.
            if (StaysHigh) nextAttack = Mathf.Max(nextAttack, Time.time + Random.Range(highWait.x, Mathf.Max(highWait.x, highWait.y)));
            // Still climbing out: it goes for the player once it's out.
            if (state == State.Appear)
            {
                if (tellFriends) TellFriends();
                return;
            }
            Enter(State.Notice, NoticeSeconds);
            Stop();
            Play(AlertLook);
            PlayOne(noticeSounds);
            SendToOwnFsms("Noticed");
            if (tellFriends) TellFriends();
        }

        private void TellFriends()
        {
            if (alertFriendsRange <= 0f || GoesForObject) return;
            foreach (var other in spiders)
            {
                if (other != this && !other.noticed &&
                    (other.transform.position - transform.position).sqrMagnitude <= alertFriendsRange * alertFriendsRange)
                    other.Notice(false);
            }
        }

        private void CalmDown()
        {
            if (Aggressive) return;
            noticed = false;
            GiveUpTurn();
            Enter(State.Idle, Random.Range(1f, 3f));
        }

        // ---- States ----

        private bool StartAppearing()
        {
            if (string.IsNullOrEmpty(appearAnimation) || !HasAnimation(appearAnimation)) return false;
            Enter(State.Appear, 5f);
            appearStart = Time.time;
            appearTimed = appearSeconds > 0f;
            if (appearTimed) stateUntil = Time.time + appearSeconds;
            if (models != null)
            {
                modelsHome = models.localPosition;
                modelsHomeRotation = models.localRotation;
            }
            Stop();
            Play(appearAnimation, true);
            SendToOwnFsms("Appear");
            return true;
        }

        // Plays the appearing animation to its end (or for Appear Seconds), rising from underground if set.
        private void DoAppear()
        {
            Stop();
            bool done = Time.time >= stateUntil;
            if (!appearTimed && animator != null && Time.time - appearStart > 0.1f)
            {
                var current = animator.GetCurrentAnimatorStateInfo(0);
                if (current.IsName(appearAnimation) && current.normalizedTime >= 1f) done = true;
                else if (!current.IsName(appearAnimation) && !animator.IsInTransition(0)) done = true;
            }

            if (models != null && appearRise > 0f)
            {
                float length = appearTimed ? appearSeconds : Mathf.Max(0.1f, animator != null ? animator.GetCurrentAnimatorStateInfo(0).length : 1f);
                float t = Mathf.Clamp01((Time.time - appearStart) / length);
                // In the models' parent space (the spider's root), so the rise is in metres at size 1.
                models.localPosition = modelsHome - Vector3.up * (appearRise * (1f - t));
            }
            if (!done) return;

            if (models != null && appearRise > 0f) models.localPosition = modelsHome;
            playing = null;
            // Out of the Appear state first, so noticing goes ahead.
            Enter(State.Idle, Random.Range(0.3f, 1.5f));
            if (noticed)
            {
                noticed = false;
                Notice(false);
            }
            else if (noticeOnSpawn) Notice(true);
        }

        private void DoIdle()
        {
            Stop();
            Play(IdleLook);
            // Its idle may be the same animation as its walk (a flier hovering), sped up or slowed down for walking.
            if (animator != null) animator.speed = 1f;
            // Holding off: it stays where it came out and stares the player down.
            if (Holding)
            {
                Face(PlayerFloor());
                return;
            }
            if (Time.time < stateUntil) return;
            var point = home + Random.insideUnitSphere * wanderRadius;
            if (NavMesh.SamplePosition(point, out var hit, wanderRadius, NavMesh.AllAreas)) GoTo(hit.position, WalkSpeed, true);
            Enter(State.Wander, 8f);
        }

        private void DoWander()
        {
            PlayMoving(WalkLook, false);
            if (Time.time >= stateUntil || (!agent.pathPending && agent.remainingDistance <= 0.2f))
                Enter(State.Idle, Random.Range(1f, 3f));
        }

        private void DoNotice()
        {
            Face(PlayerFloor());
            if (Time.time >= stateUntil) Enter(State.Chase, 0f);
        }

        // Runs at the player; close enough, it attacks if it's its turn, or circles.
        private void DoChase()
        {
            if (TryStartSpecial()) return;
            float distance = PlayerDistance();
            if (hasTurn || TryTakeTurn())
            {
                // A barrel bee first gets in place for its dive.
                if (DoLineUp()) return;
                // After a win: round by the side first.
                if (TryStartLane(distance) || DoLane()) return;
                if (distance <= WindUpDistance())
                {
                    // A flier first comes down to the player's chest.
                    if (IsFlying && Mathf.Abs(flyLift - AttackHeight()) > 0.2f)
                    {
                        Stop();
                        Face(PlayerFloor());
                        Play(RunLook);
                        return;
                    }
                    if (MarksItsRun()) return;
                    StartPrepare();
                    return;
                }
                Run(PlayerFloor());
                return;
            }

            if (TryStartWebShot(distance)) return;
            if (Aggressive && !IsFlying)
            {
                PressIn(distance);
                return;
            }
            if (distance <= circleDistance + 0.6f)
            {
                var orbit = OrbitCenter();
                orbitAngle = Mathf.Atan2(transform.position.z - orbit.z, transform.position.x - orbit.x) * Mathf.Rad2Deg;
                Enter(State.Circle, 0f);
                return;
            }
            Run(PlayerFloor());
        }

        // A mini boss resting between attacks doesn't circle: it stays right in front of the player, facing them.
        private void PressIn(float distance)
        {
            if (distance > WindUpDistance() + 0.4f)
            {
                Run(PlayerFloor());
                return;
            }
            Stop();
            Face(PlayerFloor());
            Play(IdleLook);
        }

        // Circles the player at a distance, now and then turning round, until it may attack.
        private void DoCircle()
        {
            if (TryStartSpecial()) return;
            if (TryTakeTurn() || (Aggressive && !IsFlying))
            {
                Enter(State.Chase, 0f);
                return;
            }
            if (PlayerDistance() > circleDistance + 2.5f)
            {
                Enter(State.Chase, 0f);
                return;
            }
            if (TryStartWebShot(PlayerDistance())) return;

            if (Time.time >= nextOrbitFlip)
            {
                nextOrbitFlip = Time.time + Random.Range(2f, 4.5f);
                if (Random.value < 0.4f) orbitDirection = -orbitDirection;
            }
            orbitAngle += orbitDirection * circleSpeed * Time.deltaTime;
            float radians = orbitAngle * Mathf.Deg2Rad;
            var center = OrbitCenter();
            var point = center + new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians)) * OrbitRadius();
            Run(point, 0.7f);
        }

        // Lock Aim At Wind-Up: the spot its strike goes to is where the player is now (their floor spot under the head, and
        // the head's height); it keeps that spot until the strike is over.
        private bool aimLocked;
        private Vector3 lockedFloor;
        private float lockedHeadY;

        // A bite, leap or dive lands about this long after its wind-up ends (Lead Walking Player).
        private const float LeadStrikeSeconds = 0.6f;

        // Strike In: seconds from now till the strike lands, for Lead Walking Player (0 = no lead).
        private void LockAim(float strikeIn = 0f)
        {
            aimLocked = lockAimAtWindUp && player != null && player.Camera != null;
            if (!aimLocked) return;
            lockedFloor = PlayerFloor();
            lockedHeadY = player.Camera.transform.position.y;
            if (leadWalkingPlayer > 0f && strikeIn > 0f && !GoesForObject) lockedFloor = LedSpot(lockedFloor, strikeIn);
        }

        // Lead Walking Player: where a walking player will be in this many seconds if they keep on the same way (a share
        // of it, at most Lead Reach, never past the NavMesh's edge). Not walking: where they are. Like the web shot's
        // lead, only while a move provider walks them this frame (a shove's stale Character Controller speed isn't).
        private Vector3 LedSpot(Vector3 floor, float seconds)
        {
            if (!PlayerWalking() || !player.TryGetComponent(out CharacterController body) || !body.enabled) return floor;
            var ahead = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(body.velocity, Vector3.up) * (seconds * leadWalkingPlayer), leadReach);
            if (ahead.sqrMagnitude < 0.0025f) return floor;
            var to = floor + ahead;
            if (NavMesh.SamplePosition(floor, out var from, 1f, NavMesh.AllAreas) && NavMesh.Raycast(from.position, from.position + ahead, out var edge, NavMesh.AllAreas))
                to = new Vector3(edge.position.x, floor.y, edge.position.z);
            return new Vector3(to.x, floor.y, to.z);
        }

        // Where it aims: the locked spot (at its own height, like Player Floor) while a strike is locked, else the player.
        private Vector3 AimFloor() => aimLocked ? new Vector3(lockedFloor.x, transform.position.y, lockedFloor.z) : PlayerFloor();

        // The head height it aims at: the locked one while a strike is locked, else the player's now.
        private float AimHeadY() => aimLocked ? lockedHeadY
            : player != null && player.Camera != null ? player.Camera.transform.position.y : transform.position.y + 1.6f;

        private void StartPrepare()
        {
            // A feinting flier's strike-back winds up quickly, while the arm that swung is still out.
            // A rare one's lasts a random share of that (Rare Bugs): sometimes it hardly warns.
            float windUp = prepareSeconds * kind.windUp * (quickWindUp ? feintWindUp : 1f) * RareWindUp();
            windUp = DiveWindUp(windUp);
            Enter(State.Prepare, windUp);
            LockAim(windUp + LeadStrikeSeconds);
            quickWindUp = false;
            Stop();
            Play(AlertLook);
            SendToOwnFsms("Prepare");
            WarnIfUnseen();
        }

        // About to strike from beside or behind the player: it hisses, so they hear where it is and can turn in time.
        private void WarnIfUnseen()
        {
            // A bug going for an object (the tree) never bites the player: no warning for them.
            if (!warnWhenUnseen || GoesForObject || noticeSounds == null || noticeSounds.Length == 0) return;
            var eyes = player.Camera.transform;
            var toBug = transform.position - eyes.position;
            toBug.y = 0f;
            if (toBug.sqrMagnitude > WarnRange * WarnRange || toBug.sqrMagnitude < 0.0001f) return;
            // Where the player looks, flat; looking straight down, the top of their view points that way.
            var look = eyes.forward;
            look.y = 0f;
            if (look.sqrMagnitude < 0.01f)
            {
                look = eyes.up;
                look.y = 0f;
            }
            if (Vector3.Angle(look, toBug) <= (unseenAngle > 0f ? unseenAngle : 70f)) return;

            // A sound that isn't held back by Same Sound Gap (another bug may have just used one).
            int first = Random.Range(0, noticeSounds.Length);
            for (int i = 0; i < noticeSounds.Length; i++)
            {
                var clip = noticeSounds[(first + i) % noticeSounds.Length];
                if (clip == null || (soundStarted.TryGetValue(clip, out float started) && Time.time - started < sameSoundGap)) continue;
                PlayOne(clip, true);
                Signalled?.Invoke(this, "Warned");
                return;
            }
        }

        // The wind-up: stands still and rears up at the player. Then it picks its attack.
        private void DoPrepare()
        {
            Face(AimFloor());
            if (HomingExtra > 0f)
            {
                // Keeps the gap it wound up at, so backing off a little during the warning doesn't throw it off (with Lock
                // Aim At Wind-Up, the gap to the locked spot).
                var to = AimFloor() - transform.position;
                float gap = to.magnitude - WindUpDistance();
                if (gap > 0.05f) agent.Move(to.normalized * Mathf.Min(gap, RunSpeed * moveSpeedScale * 0.6f * Time.deltaTime));
            }
            if (Time.time < stateUntil) return;

            var aimFlat = AimFloor() - transform.position;
            aimFlat.y = 0f;
            float distance = aimFlat.magnitude;
            move = PickAttack(distance);
            if (move == null)
            {
                // The player got away; run after them (it keeps its turn).
                Enter(State.Chase, 0f);
                return;
            }
            if (WaitsForGap(move.hitFrom)) return;

            Enter(State.Attack, move.duration);
            attackStart = Time.time;
            attackResolved = false;
            pendingPush = Vector2.zero;
            // Just far enough to put its mouth on the spot it aims at (a face leap stops just in front of the face).
            lungeTotal = lungeLeft = Mathf.Clamp(distance - move.reach * Size() - (move.leapToFace ? 0.1f : 0.05f), 0f, move.lunge);
            passStarted = false;
            passLeft = 0f;
            missFlying = false;
            shoveDistance = 0f;
            // A homing sting may go further, up to its whole budget, if the player backs off.
            if (HomingExtra > 0f && !move.leapToFace) lungeLeft = move.lunge + HomingExtra;
            // A barrel bee without wings: its angry sting, a short straight step instead.
            StartStingStep(distance);
            Play(move.animation, true);
            if (move.sound != null) PlayOne(move.sound);
            SendToOwnFsms("Attack");
            if (!string.IsNullOrEmpty(move.fsmEvent)) SendToOwnFsms(move.fsmEvent);
        }

        // The attack: turns to the player, lunges, and the bite counts only while it's in the bite window and its mouth
        // touches the player's body (a weapon or fist in the way blocks it).
        private void DoAttack()
        {
            float t = Time.time - attackStart;
            // A face leap that missed flies on along its track (user 2026-12-17).
            if (missFlying)
            {
                MissFly();
                return;
            }
            var target = AimFloor();
            bool homing = HomingExtra > 0f && !move.leapToFace && !stingStep;
            if (t < move.hitFrom || (homing && t <= move.hitUntil)) Face(target);

            // A face leap covers the distance while it springs up; a bite lunges until its bite window ends.
            float lungeStart = move.leapToFace ? Mathf.Max(0f, move.hitFrom - leapRiseFall.x) : Mathf.Max(0f, move.hitFrom - LungeLead);
            float lungeEnd = move.leapToFace ? move.hitFrom : move.hitUntil;
            if (stingStep) StingStepWindow(ref lungeStart, ref lungeEnd);
            if (t >= lungeStart && t <= lungeEnd && lungeLeft > 0f)
            {
                float window = Mathf.Max(0.05f, lungeEnd - lungeStart);
                if (homing)
                {
                    // Darts at where the player is now, stopping with its sting on them, fast enough to cover its
                    // whole budget in the window.
                    var to = target - transform.position;
                    float need = to.magnitude - move.reach * Size() - 0.05f;
                    float step = Mathf.Min(lungeLeft, Mathf.Max(0f, need), (move.lunge + HomingExtra) / window * Time.deltaTime);
                    if (step > 0f) agent.Move(to.normalized * step);
                    lungeLeft -= step;
                }
                else
                {
                    float step = Mathf.Min(lungeLeft, lungeTotal / window * Time.deltaTime);
                    agent.Move(transform.forward * step);
                    lungeLeft -= step;
                }
            }
            // A face leap kicks off the face as it lets go.
            if (pendingPush != Vector2.zero && t >= move.hitUntil)
            {
                Push(pendingPush.x, pendingPush.y);
                shoveDistance = pendingPush.y * Game.Leveling.PlayerLevel.PushShare;
                pendingPush = Vector2.zero;
            }
            // ...and with Through Player it carries on through them instead of dropping back.
            bool through = move.leapToFace && move.throughPlayer;
            if (through && t >= move.hitUntil)
            {
                if (!passStarted) StartPass();
                PassThrough();
            }
            if (move.leapToFace) Leap(t);

            // User 2026-12-17: "if that jump misses, the cockroach should keep on its track instead of stopping in the
            // air". Up at face height with the face out of reach (the player stepped away): it flies on at once.
            if (move.leapToFace && !kamikaze && !attackResolved && t >= move.hitFrom && FaceOutOfReach())
            {
                StartMissFlight(true);
                return;
            }

            if (!attackResolved && t >= move.hitFrom && t <= move.hitUntil && TryBite() && CanCling())
            {
                StartCling();
                return;
            }
            // A kamikaze bee's blast has ended it.
            if (state == State.Dead) return;
            if (!attackResolved && t > move.hitUntil)
            {
                attackResolved = true;
                SendToOwnFsms("Missed");
                // Dodged: a kamikaze bee blows up where its dive ends.
                if (kamikaze)
                {
                    KamikazeBlast(KamikazeMissPoint(), false, false);
                    return;
                }
                // A barrel bee banks off, or its sting is stuck in the floor.
                if (gang != null && MissedInDuel()) return;
                // A face leap that missed flies on instead of passing on and stopping to turn round.
                if (move.leapToFace)
                {
                    StartMissFlight(false);
                    return;
                }
            }

            // A leaper waits until it's back on the floor (one going through, until it has landed behind the player).
            if (Time.time < stateUntil || leapLift > 0.001f || (through && passLeft > 0.001f)) return;
            if (through)
            {
                TurnRound();
                return;
            }
            // A mini boss (Aggressive Boss) never runs off after a leap: it backs off a step and comes again.
            if (move.runAwayAfter && !Aggressive) StartRunAway();
            else StartRetreat(retreatDistance * Rest * BackOff, 0.6f * Rest * BackOff);
        }

        // Through Player: from the face on past the player, landing Through Distance behind where its shove sends them
        // (or short of a wall): it overtakes them as they're thrown back.
        private void StartPass()
        {
            passStarted = true;
            var across = AimFloor() - transform.position;
            across.y = 0f;
            passDirection = across.sqrMagnitude > 0.0001f ? across.normalized : transform.forward;
            var from = transform.position;
            var to = AimFloor() + passDirection * (shoveDistance + move.throughDistance);
            to.y = from.y;
            if (NavMesh.Raycast(from, to, out var wall, NavMesh.AllAreas)) to = wall.position - passDirection * 0.15f;
            var flat = to - from;
            flat.y = 0f;
            passLeft = Mathf.Max(0f, Vector3.Dot(flat, passDirection));
            // Fast, like the leap in: about 6 m/s, and never quicker than its normal drop.
            passSeconds = Mathf.Max(leapRiseFall.y, passLeft / 6f);
        }

        private void PassThrough()
        {
            if (passLeft <= 0f) return;
            float step = Mathf.Min(passLeft, passLeft / Mathf.Max(0.02f, passSeconds - (Time.time - attackStart - move.hitUntil)) * Time.deltaTime);
            if (float.IsNaN(step) || step <= 0f) step = passLeft;
            agent.Move(passDirection * step);
            passLeft -= step;
        }

        // Up at the leap's height, its mouth is too far from the player's head to bite it: a miss.
        private bool FaceOutOfReach()
        {
            if (player == null || player.Camera == null) return false;
            float size = Size();
            var mouth = transform.position + transform.forward * (move.reach * size);
            var head = player.Camera.transform.position;
            mouth.y = head.y = 0f;
            float reach = move.biteRadius * size + missMargin;
            return (head - mouth).sqrMagnitude > reach * reach;
        }

        // A face leap that missed: it carries on along its track, fluttering, then lands (MissFly).
        private void StartMissFlight(bool tellMissed)
        {
            attackResolved = true;
            if (tellMissed) SendToOwnFsms("Missed");
            missFlying = true;
            missStart = Time.time;
            var forward = transform.forward;
            forward.y = 0f;
            missDirection = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            missDropFrom = leapLift;
            pendingPush = Vector2.zero;
            passLeft = 0f;
        }

        // Flies on, wobbling from side to side and bobbing, slowing and sinking to the floor; landed, it runs on (it
        // runs away if its leap runs away after, a mini boss comes again) and its turn is over.
        private void MissFly()
        {
            float since = Time.time - missStart;
            float s = Mathf.Clamp01(since / missFlySeconds);
            float size = Size();
            var dir = Quaternion.Euler(0f, Mathf.Sin(since * 11f + clingWiggleSeed) * missFlutter * (1f - 0.5f * s), 0f) * missDirection;
            if (agent != null && agent.isOnNavMesh)
                agent.Move(dir * (Mathf.Lerp(missFlySpeed.x, missFlySpeed.y, s) * Time.deltaTime));
            Face(transform.position + dir);
            leapLift = Mathf.Max(0f, missDropFrom * (1f - s * s) + Mathf.Sin(s * Mathf.PI) * 0.18f * size +
                                     Mathf.Sin(since * 26f) * 0.02f * size * (1f - s));
            leapFallSpeed = 0f;
            if (s < 1f) return;
            missFlying = false;
            leapLift = 0f;
            GiveUpTurn();
            nextAttack = Time.time + RestAfterAttack();
            if (move != null && move.runAwayAfter && !Aggressive) StartRunAway();
            else Enter(State.Chase, 0f);
        }

        // Landed behind the player: it whips round to face them, and its turn is over.
        private void TurnRound()
        {
            GiveUpTurn();
            nextAttack = Time.time + RestAfterAttack();
            Stop();
            Enter(State.Notice, 0.35f);
        }

        // Up to the player's face (it follows their head height while it clings), then a quickening drop (over the
        // pass, for one going on through the player).
        private void Leap(float t)
        {
            float takeoff = Mathf.Max(0f, move.hitFrom - leapRiseFall.x);
            float face = Mathf.Max(0f, AimHeadY() - 0.1f - transform.position.y - 0.15f * Size());
            if (t < takeoff)
            {
                leapLift = 0f;
            }
            else if (t < move.hitFrom)
            {
                float s = (t - takeoff) / Mathf.Max(0.01f, leapRiseFall.x);
                leapLift = face * (1f - (1f - s) * (1f - s));
            }
            else if (t < move.hitUntil)
            {
                leapLift = face;
                leapDropFrom = face;
            }
            else
            {
                float fall = move.throughPlayer && passStarted ? passSeconds : leapRiseFall.y;
                float s = Mathf.Clamp01((t - move.hitUntil) / Mathf.Max(0.01f, fall));
                leapLift = leapDropFrom * (1f - s * s);
            }
            leapFallSpeed = 0f;
        }

        // Anything that ends an attack early (a hit, a block, a dodge) lets a leaper fall from where it is.
        private void FallIfLifted()
        {
            if (leapLift <= 0f || (state == State.Attack && move != null && move.leapToFace)) return;
            leapFallSpeed += 9.81f * Time.deltaTime;
            leapLift = Mathf.Max(0f, leapLift - leapFallSpeed * Time.deltaTime);
        }

        // Its model (and its body's collider, so it can be swatted out of the air) at the leap's height.
        private void ShowLeap()
        {
            if (models == null) return;
            float lift = leapLift + flyLift;
            bool lifted = leapShown || lift > 0f;
            if (!lifted && !dropShown && animationDrop <= 0f) return;
            float local = lift / Mathf.Max(0.01f, transform.lossyScale.y);
            models.localPosition = modelsHome + Vector3.up * (local - animationDrop);
            dropShown = animationDrop > 0f;
            if (!lifted) return;
            EnsureBodyColliders();
            for (int i = 0; i < bodyColliders.Count; i++) SetCentre(bodyColliders[i], bodyColliderCentres[i] + Vector3.up * local);
            leapShown = lift > 0f;
        }

        // Its own solid colliders and where they sit at rest (they're moved along when it leaps or clings).
        private void EnsureBodyColliders()
        {
            if (bodyColliders.Count > 0 || bodyColliderCentres.Count > 0) return;
            foreach (var c in GetComponents<Collider>())
            {
                if (c.isTrigger) continue;
                bodyColliders.Add(c);
                bodyColliderCentres.Add(Centre(c));
            }
        }

        // ---- Clinging to the face (Cling To Face) ----

        /// <summary>Whether it's clinging to the player's face right now (a face leap with Cling To Face).</summary>
        public bool IsClinging => state == State.Cling;

        // How close a hand must come to slap it off, in metres.
        private float ClingSlapReach => clingSlapRadius * Size() + 0.08f;

        // Slapped off, it's flung this far from the player (metres along the floor), this fast (metres a second).
        private const float ClingFlingDistance = 0.7f;
        private const float ClingFlingSpeed = 2.5f;

        // This face leap holds on: nobody else is on the face, and the player is up.
        private bool CanCling() =>
            move != null && move.leapToFace && move.clingToFace && (clinger == null || clinger == this) && !PlayerDown();

        // The player is down: falling dead, or the revive coins are in the air.
        private bool deathFallSearched;
        private bool PlayerDown()
        {
            if (Game.Saving.Checkpoints.IsDying) return true;
            if (!deathFallSearched)
            {
                deathFallSearched = true;
                deathFall = FindAnyObjectByType<Game.Locomotion.DeathCameraFall>(FindObjectsInactive.Include);
            }
            return deathFall != null && deathFall.IsDown;
        }

        // Landed on the face with Cling To Face: it holds on, crawling, and watches the hands for a slap.
        private void StartCling()
        {
            clinger = this;
            // No shove: it stays on the face.
            pendingPush = Vector2.zero;
            Enter(State.Cling, 0f);
            Stop();
            clingBiteAt = Time.time + Mathf.Max(0.2f, move.clingBiteSeconds);
            clingCrawlAt = 0f;
            clingWiggleSeed = Random.value * 10f;
            clingStart = Time.time;
            clingGooAt = Time.time + 0.25f;
            var head = player.Camera.transform;
            clingLastHead = head.position;
            clingHands = new[] { XRRig.FindController(left: true), XRRig.FindController(left: false) };
            var at = ClingPoint(head);
            clingLastAt = at;
            float reach = ClingSlapReach;
            for (int i = 0; i < clingHands.Length && i < clingLastHand.Length; i++)
            {
                clingLastHand[i] = clingHands[i] != null ? clingHands[i].position : Vector3.zero;
                // A hand already on it as it lands doesn't slap it until it has come away first.
                clingHandTouching[i] = clingHands[i] != null && (clingLastHand[i] - at).sqrMagnitude <= reach * reach;
            }
            Crawl();
            SendToOwnFsms("Cling");
        }

        // On the face: it bites now and then, and lets go when it's slapped off, or the player goes down or jumps away
        // (a teleport, a fall off an edge).
        private void DoCling()
        {
            if (player == null || player.Camera == null || PlayerDown())
            {
                LetGo(false);
                return;
            }
            var head = player.Camera.transform;
            bool jumped = (head.position - clingLastHead).magnitude > clingLetGoJump;
            clingLastHead = head.position;
            if (jumped)
            {
                LetGo(false);
                return;
            }
            // Its body keeps under its spot on the face, turned to the player: a knock-back throws it away from them, and
            // its bites and sounds come from there.
            var under = ClingPoint(head);
            under.y = transform.position.y;
            var follow = under - transform.position;
            if (follow.sqrMagnitude > 0.0001f) agent.Move(follow);
            Face(PlayerFloor());
            if (CheckClingSlaps(head))
            {
                LetGo(true);
                return;
            }
            if (Time.time >= clingBiteAt)
            {
                clingBiteAt = Time.time + Mathf.Max(0.2f, move.clingBiteSeconds);
                BitePlayer(false, false);
                if (HasAnimationQuiet(clingBiteAnimation))
                {
                    Play(clingBiteAnimation, true);
                    clingCrawlAt = Time.time + 0.6f;
                }
            }
            if (clingCrawlAt > 0f && Time.time >= clingCrawlAt)
            {
                clingCrawlAt = 0f;
                Crawl();
            }
            // Goo on the view, more and longer-lasting the longer it holds on (user 2026-12-17).
            if (clingGoo != null && Time.time >= clingGooAt)
            {
                clingGooAt = Time.time + clingGooEvery;
                float k = Mathf.Clamp01((Time.time - clingStart) / clingGooFullAfter);
                int blobs = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(clingGooBlobs.x, clingGooBlobs.y, k)));
                Game.VFX.PaintOnView.Splat(clingGoo, clingGooColour, false, blobs,
                    Mathf.Max(0.5f, Mathf.Lerp(clingGooSeconds.x, clingGooSeconds.y, k)));
            }
        }

        // Its legs scurry on the face: the run animation, slowed down.
        private void Crawl()
        {
            Play(runAnimation, true);
            if (animator != null) animator.speed = clingCrawlSpeed;
        }

        // A hand that has just come onto it, moving into it fast enough, slaps it off.
        private bool CheckClingSlaps(Transform head)
        {
            var at = ClingPoint(head);
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            var moved = at - clingLastAt;
            clingLastAt = at;
            float reach = ClingSlapReach;
            bool slapped = false;
            for (int i = 0; i < clingHands.Length && i < clingLastHand.Length; i++)
            {
                var hand = clingHands[i];
                if (hand == null) continue;
                var now = hand.position;
                if (SlapsFace(clingLastHand[i], now, moved, dt, at, reach, clingHandTouching[i], clingSlapSpeed)) slapped = true;
                clingHandTouching[i] = (now - at).sqrMagnitude <= reach * reach;
                clingLastHand[i] = now;
            }
            return slapped;
        }

        /// <summary>
        /// Whether a hand slaps a spider clinging to the face this frame: it has just come within Reach of it (it wasn't
        /// on it the frame before), moving into it at Min Speed or more, with the spider's own movement taken off (it
        /// rides along with the head).
        /// </summary>
        public static bool SlapsFace(Vector3 handBefore, Vector3 handNow, Vector3 spiderMoved, float dt, Vector3 spiderAt,
            float reach, bool wasTouching, float minSpeed)
        {
            if (wasTouching || (handNow - spiderAt).sqrMagnitude > reach * reach) return false;
            float speed = (handNow - handBefore - spiderMoved).magnitude / Mathf.Max(dt, 0.0001f);
            return speed >= minSpeed;
        }

        // Where it sits on the face: in front of the eyes (Cling Offset), swaying a little as it crawls.
        private Vector3 ClingPoint(Transform head)
        {
            float sway = Mathf.Sin((Time.time + clingWiggleSeed) * 2.3f) * 0.02f;
            return head.position + head.right * (clingOffset.x + sway) + head.up * clingOffset.y + head.forward * clingOffset.z;
        }

        // On the face: belly to the player, head up, turning a little as it crawls. Its body's colliders come along, so
        // it can be punched off.
        private void PoseOnFace()
        {
            if (models == null || player == null || player.Camera == null) return;
            var head = player.Camera.transform;
            var at = ClingPoint(head);
            float turn = Mathf.Sin((Time.time + clingWiggleSeed) * 1.7f) * 12f;
            models.SetPositionAndRotation(at, Quaternion.LookRotation(head.up, head.forward) * Quaternion.AngleAxis(turn, Vector3.up));
            posedOnFace = true;
            EnsureBodyColliders();
            var shift = transform.InverseTransformPoint(at) - modelsHome;
            for (int i = 0; i < bodyColliders.Count; i++) SetCentre(bodyColliders[i], bodyColliderCentres[i] + shift);
        }

        // Lets go of the face: it falls from where it was, upright, stunned a moment, then fights on after its usual
        // cooldown. Knocked off (slapped, punched, hit): its hit sound, and it's flung away from the player as it falls.
        private void LetGo(bool knocked)
        {
            if (state != State.Cling) return;
            if (knocked) Game.Combat.PlayerEvents.RaiseMilestone(Game.Combat.PlayerEvents.ClingKnockedOff);
            flungLeft = 0f;
            if (knocked && player != null && player.Camera != null && models != null)
            {
                var away = models.position - player.Camera.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.0001f) away = player.Camera.transform.forward;
                away.y = 0f;
                flungAway = away.normalized;
                flungLeft = ClingFlingDistance;
            }
            LeaveFace();
            GiveUpTurn();
            nextAttack = Time.time + Random.Range(attackCooldown.x, attackCooldown.y) * Recovery;
            Enter(State.Flinch, clingStunSeconds);
            Stop();
            Play(HitLook, true);
            if (knocked) PlayOne(hitSounds, true);
            SendToOwnFsms(knocked ? "KnockedOff" : "LetGo");
        }

        // Off the face: its body goes under where it was and its model is turned back upright at that height, so it falls
        // from there (Fall If Lifted, Show Leap).
        private void LeaveFace()
        {
            if (clinger == this) clinger = null;
            if (!posedOnFace || models == null)
            {
                posedOnFace = false;
                return;
            }
            posedOnFace = false;
            var at = models.position;
            if (agent.isOnNavMesh && NavMesh.SamplePosition(new Vector3(at.x, transform.position.y, at.z), out var floor, 1.5f, NavMesh.AllAreas))
                agent.Warp(floor.position);
            models.localRotation = modelsHomeRotation;
            leapLift = Mathf.Max(0f, at.y - transform.position.y - modelsHome.y * transform.lossyScale.y);
            leapFallSpeed = 0f;
            if (animator != null) animator.speed = 1f;
            ShowLeap();
        }

        private static Vector3 Centre(Collider c) => c switch
        {
            SphereCollider s => s.center,
            CapsuleCollider k => k.center,
            BoxCollider b => b.center,
            _ => Vector3.zero,
        };

        private static void SetCentre(Collider c, Vector3 centre)
        {
            switch (c)
            {
                case SphereCollider s: s.center = centre; break;
                case CapsuleCollider k: k.center = centre; break;
                case BoxCollider b: b.center = centre; break;
            }
        }

        // Killed in the air: it still falls (the brain is switched off by then).
        private System.Collections.IEnumerator FallWhenDead()
        {
            while (leapLift > 0f || flyLift > 0f)
            {
                leapFallSpeed += 9.81f * Time.deltaTime;
                leapLift = Mathf.Max(0f, leapLift - leapFallSpeed * Time.deltaTime);
                flyLift = Mathf.Max(0f, flyLift - leapFallSpeed * Time.deltaTime);
                ShowLeap();
                yield return null;
            }
        }

        // Turns tail and runs off (after a face leap), then its turn is over.
        private void StartRunAway()
        {
            Enter(State.Retreat, runAwayDistance / Mathf.Max(0.5f, RunSpeed) + 0.4f);
            runningAway = true;
            var away = transform.position - PlayerFloor();
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            var point = transform.position + away.normalized * runAwayDistance;
            if (NavMesh.SamplePosition(point, out var hit, runAwayDistance + 0.5f, NavMesh.AllAreas)) GoTo(hit.position, RunSpeed, true);
        }

        // True when it bit the player.
        private bool TryBite()
        {
            float size = Size();
            var mouth = transform.position + transform.forward * (move.reach * size) + Vector3.up * (0.15f * size + leapLift + flyLift);
            int count = Physics.OverlapSphereNonAlloc(mouth, move.biteRadius * size, touching, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            bool bitPlayer = false, bitObject = false;
            for (int i = 0; i < count; i++)
            {
                var other = touching[i];
                if (other.transform.IsChildOf(transform)) continue;
                if (heldThingsBlock && !Unstoppable && IsHeldOrFist(other))
                {
                    // A kamikaze bee blows up on what blocks it: the player takes nothing.
                    if (kamikaze)
                    {
                        attackResolved = true;
                        KamikazeBlast(mouth, false, true);
                        return false;
                    }
                    if (Fist.IsFistBall(other.attachedRigidbody)) FistBlocked();
                    else WearBlocker(other.attachedRigidbody);
                    BiteBlocked();
                    return false;
                }
                if (!other.isTrigger && IsPlayer(other)) bitPlayer = true;
                if (GoesForObject && targetObject != null && other.transform.IsChildOf(targetObject)) bitObject = true;
            }
            if (GoesForObject)
            {
                if (targetObject == null) return false;
                if (!bitObject)
                {
                    var flat = mouth - targetObject.position;
                    flat.y = 0f;
                    bitObject = flat.magnitude <= targetRadius + move.biteRadius * size + 0.15f;
                }
                if (!bitObject) return false;
                attackResolved = true;
                SendToTarget();
                SendToOwnFsms("Bite");
                return false;
            }
            // The player's colliders sit on the rig, not always under their head (room-scale), and a small spider's
            // bite is small: the body around where they stand counts too.
            if (!bitPlayer) bitPlayer = ReachesBody(mouth, move.biteRadius * size);
            // A barrel bee's dive must reach the middle of their body: leaning out of its line dodges it.
            if (bitPlayer && IsDuelDiving) bitPlayer = TouchesBody(mouth);
            if (!bitPlayer) return false;
            // A legendary shield held between it and the player's head stops it, even if the bite missed the shield.
            if (heldThingsBlock && Game.Weapons.LegendaryGear.TryBlock(mouth))
            {
                if (kamikaze)
                {
                    attackResolved = true;
                    KamikazeBlast(mouth, false, true);
                    return false;
                }
                BiteBlocked();
                return false;
            }

            attackResolved = true;
            // A kamikaze bee's sting is its blast.
            if (kamikaze)
            {
                KamikazeBlast(mouth, true, false);
                return false;
            }
            BitePlayer(true, true);
            return true;
        }

        // The bite lands on the player: their damage (and slow), the land sound, and with Shove the attack's push (a face
        // leap's comes as it lets go of the face).
        private void BitePlayer(bool shove, bool landSound)
        {
            DamageVignette.HitFrom(transform);
            LandOnPlayer(BiteShare());
            if (BossAttacking && !string.IsNullOrEmpty(unstoppablePlayerEvent)) SendToPlayer(unstoppablePlayerEvent, PlayerHealthFsm);
            else SendToPlayer(BiteEvent);
            if (move.slowSeconds > 0f) Game.Locomotion.PlayerSlow.Apply(move.slowPlayerTo, move.slowSeconds);
            if (move.poisonSeconds > 0f && move.poisonPerSecond > 0f) PlayerPoison.Add(move.poisonPerSecond, move.poisonSeconds);
            if (landSound && move.landSound != null) PlayOne(move.landSound, true);
            // The size's push, times this attack's Push Power (a jump attack shoves harder), and the distance times Push
            // Farther.
            float height = kind.launchHeight * move.PushPower, distance = kind.launchDistance * move.PushPower * move.PushFarther;
            if (shove && (height > 0f || distance > 0f))
            {
                if (move.leapToFace) pendingPush = new Vector2(height, distance);
                else Push(height, distance);
            }
            SendToOwnFsms("Bite");
        }

        // Shoves the player away from it. Small shoves (under a metre, after Toughness cuts it) don't shake the view.
        private void Push(float height, float distance)
        {
            Game.Combat.PlayerLaunch.Launch(transform.position, height, distance, distance * Game.Leveling.PlayerLevel.PushShare >= 1f);
        }

        // The event this bite sends the player (its size's, or the attack's own).
        private string BiteEvent => kind != null && !string.IsNullOrEmpty(kind.playerEvent) ? kind.playerEvent : move != null ? move.playerEvent : "Damage";

        // Bit a held thing instead of the player: it takes the bite, losing 1 health for every Block Wear Per of damage the
        // bite would have done, through its own Health FSM (it breaks the usual way at 0). One point goes through its
        // Damage FSM's own hit, so it shows its hit look and sound; the rest come straight off. Fists and legendary gear
        // block for free.
        private void WearBlocker(Rigidbody body)
        {
            if (blockWearPer <= 0f || body == null || Fist.IsFistBall(body) || body.GetComponent<Game.Weapons.LegendaryGear>() != null) return;
            if (!Game.Weapons.Blast.HasHealth(body.gameObject, out var health, out var damageFsm) || health == null) return;
            // Weapon Master (a bonus stat) makes it wear less. Whole points, at least 1.
            float wear = Mathf.Max(1f, Mathf.Round(PlayerDamageOf(BiteEvent) / blockWearPer));
            wear = Mathf.Max(1f, Mathf.Round(wear * Game.Leveling.PlayerLevel.WeaponMasterBlockShare));
            bool ownHit = damageFsm != null && damageFsm.Fsm.GetState(OwnHitState) != null;
            // Its own hit takes exactly one point, so the rest goes straight off; with Enemy Hit Damage counting its hits
            // (furniture, props) that hit only shows, and all of it goes straight off.
            bool ownCounts = ownHit && !body.TryGetComponent<EnemyHitDamage>(out _);
            health.Value -= ownCounts ? wear - 1f : wear;
            if (ownHit) damageFsm.SetState(OwnHitState);
        }

        // A bare fist only stops part of a bite: the player still takes Fist Block Share of its damage (no push, no slow).
        private void FistBlocked()
        {
            if (fistBlockShare <= 0f) return;
            LandOnPlayer(fistBlockShare * BiteShare());
            DamageVignette.HitFrom(transform);
            SendToPlayer(BiteEvent);
        }

        // How much a player event takes off the player's health (the middle of the PlayerHealth FSM's range).
        private static float PlayerDamageOf(string playerEvent)
        {
            switch (playerEvent)
            {
                case "DamageStrongZ": return 37.5f;
                case "DamageHeavy": return 45f;
                case "FallDamage": return 55f;
                case "PumpkinBossHit": return 80f;
                case "Pumpkin_Boss_Damage": return 240f;
                case "PumpkinBossHitHeavy": return 125f;
                default: return 7.5f;
            }
        }

        // Bit a held weapon or a fist (or a shield covered the player): it flinches and backs off.
        private void BiteBlocked()
        {
            attackResolved = true;
            if (blockedSound != null) PlayOne(blockedSound, true);
            SendToOwnFsms("Blocked");
            Play(HitLook, true);
            hitShownUntil = Time.time + flinchSeconds;
            if (gang != null && BlockedInDuel()) return;
            if (winging)
            {
                WingBlocked();
                return;
            }
            StartRetreat(retreatDistance + 0.5f, 0.8f);
        }

        private bool ReachesBody(Vector3 mouth, float radius)
        {
            var flat = mouth - PlayerFloor();
            float headHeight = player.Camera.transform.position.y;
            flat.y = 0f;
            return flat.magnitude <= radius + playerBodyRadius && mouth.y - radius <= headHeight;
        }

        private void StartRetreat(float distance, float seconds)
        {
            AttackOver();
            // Walking back is slower than running back, so it gets the time to cover the distance.
            bool walkBack = HasAnimationQuiet(walkBackAnimation);
            float speed = walkBack ? walkBackSpeed * Pace : RunSpeed * 0.8f;
            if (walkBack) seconds = Mathf.Max(seconds, distance / speed);
            Enter(State.Retreat, seconds);
            runningAway = false;
            var away = transform.position - PlayerFloor();
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            var point = transform.position + away.normalized * distance;
            if (NavMesh.SamplePosition(point, out var hit, distance + 0.5f, NavMesh.AllAreas)) GoTo(hit.position, speed, false);
        }

        // Backs off still facing the player, then its turn is over.
        private void DoRetreat()
        {
            if (runningAway)
            {
                PlayMoving(RunLook, false);
            }
            else
            {
                Face(PlayerFloor());
                // A blocked bite shows its recoil (the hit animation) before it walks back.
                if (Time.time >= hitShownUntil) PlayMoving(HasAnimationQuiet(walkBackAnimation) ? walkBackAnimation : RunLook, true);
                else SetLegs();
            }
            if (Time.time < stateUntil) return;
            runningAway = false;
            if (IsFlying)
            {
                GoHigh();
                return;
            }
            GiveUpTurn();
            nextAttack = Time.time + RestAfterAttack();
            Enter(State.Circle, 0f);
        }

        private void DoFlinch()
        {
            Stop();
            // Slapped off the face: flung away from the player as it falls.
            if (flungLeft > 0f)
            {
                float step = Mathf.Min(flungLeft, ClingFlingSpeed * Time.deltaTime);
                agent.Move(flungAway * step);
                flungLeft -= step;
            }
            if (Time.time < stateUntil) return;

            if (LowEnoughToFlee)
            {
                if (TrickMustWait) return;
                FleeOnce();
                return;
            }
            // A flier goes back up after a hit; one with a Stun Guard (a Pumpkin Butt boss) comes straight back instead,
            // unless it Stays High (user, 2026-11-10: the bee bosses always climb back up).
            if (IsFlying && noticed && (stunGuardSeconds <= 0f || StaysHigh))
            {
                GoHigh();
                return;
            }
            Enter(noticed ? State.Chase : State.Idle, 1f);
        }

        // Low enough on health to run away (Flee Below Health, or an Adventure roach's trick at its own mark), and it hasn't
        // yet.
        private bool LowEnoughToFlee => !fled && fleeBelowHealth > 0f && health != null && health.Value / startHealth <= FleeMark;
        private float FleeMark { get { var tricks = Tricks; return tricks != null ? tricks.BelowHealth : fleeBelowHealth; } }

        // It runs away, once; now and then it hides in a tree pumpkin instead (Hiding in pumpkins).
        private void FleeOnce()
        {
            fled = true;
            if (hideChance > 0f && !anomaly && Random.value < hideChance && StartHide(true)) return;
            // The later rooms' roaches: a Panic Run, or playing dead (Adventure Roaches, user 2026-12-24).
            if (StartTrick()) return;
            StartFlee();
        }

        private void StartFlee()
        {
            var away = transform.position - PlayerFloor();
            away.y = 0f;
            var point = transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward) * 5f;
            if (NavMesh.SamplePosition(point, out var hit, 3f, NavMesh.AllAreas)) GoTo(hit.position, RunSpeed * 1.1f, true);
            Enter(State.Flee, fleeSeconds);
            SendToOwnFsms("Flee");
        }

        private void DoFlee()
        {
            PlayMoving(RunLook, false);
            if (Time.time >= stateUntil || (!agent.pathPending && agent.remainingDistance <= 0.3f)) Enter(State.Chase, 0f);
        }

        // ---- Calling minions (bosses) ----

        // Low on health (or as it runs away) a boss calls for help, once: a cry, every enemy around comes for the player,
        // and its minions come out around it one after another, each waiting for room in the Enemy Limit. Nothing more once it's dead
        // (Update no longer runs).
        private void UpdateCall()
        {
            if (minion == null || callBelowHealth <= 0f || health == null) return;
            if (!called)
            {
                if (state == State.Appear) return;
                if (health.Value / startHealth > callBelowHealth && !(callWhenFleeing && fled)) return;
                // (User 2026-12-28: "when the mini boss comes back ... don't summon more minions, that skill should only work 1
                // time a room": no cry and no rally either.)
                if (!Game.Adventure.WideRooms.TakeCall()) return;
                called = true;
                minionsLeft = Random.Range(minionCount.x, Mathf.Max(minionCount.x, minionCount.y) + 1);
                // As many as there's room for in the game (or a share of it).
                if (minionsFillLimit)
                    minionsLeft = Mathf.Max(minionCount.x,
                        Mathf.RoundToInt((EnemyLimit.Max - EnemyLimit.AliveCount) * minionFillShare));
                nextMinion = Time.time + 0.3f;
                PlayOne(noticeSounds, true);
                SendToOwnFsms("CallMinions");
                RallyMinions();
                return;
            }
            if (minionsLeft <= 0 || Time.time < nextMinion) return;
            // The game is full: it tries again next frame, so the next one comes as soon as another enemy dies.
            if (minionsUseEnemyLimit && !EnemyLimit.TryTakeSlot()) return;
            minionsLeft--;
            nextMinion = Time.time + Random.Range(minionGap.x, Mathf.Max(minionGap.x, minionGap.y));
            CallMinion();
        }

        // The stage's enemies already around it stop wandering and come for the player (not the tree spiders).
        private void RallyMinions()
        {
            if (rallyRange <= 0f) return;
            foreach (var other in spiders)
            {
                if (other == this || other.GoesForObject || other.state == State.Dead) continue;
                if ((other.transform.position - transform.position).sqrMagnitude <= rallyRange * rallyRange) other.Notice(false);
            }
        }

        private void CallMinion()
        {
            var spot = MinionSpot();
            var parent = SpawnedStuff();
            if (parent == null) parent = transform.parent;
            var made = Instantiate(minion, spot, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
            // It comes for the player as soon as it's out (a spider or roach still climbs out of the ground first), it
            // never merges (it stays small, even after its boss dies), and it attacks non-stop like the big boss's bugs
            // (Mark Boss Minion; user 2026-12-10: "Yes, non-stop" for the mini bosses' minions too).
            if (made.TryGetComponent(out SpiderBrain brain))
            {
                brain.MarkBossMinion();
                brain.ComeAtOnce();
            }
            // The effect (Smoke_Blast) doesn't remove itself.
            if (minionEffect != null) Destroy(Instantiate(minionEffect, spot, Quaternion.identity, parent), 3f);
        }

        // On floor around it that it can walk to in a straight line (not behind a wall or up on a table), and not on top
        // of the player. Its own spot when nothing else fits.
        private Vector3 MinionSpot()
        {
            // From its own spot on the NavMesh: a knockback's hop lifts it off the floor.
            var from = NavMesh.SamplePosition(transform.position, out var own, 2f, NavMesh.AllAreas) ? own.position : transform.position;
            var playerFloor = PlayerFloor();
            for (int i = 0; i < 10; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(minionSpread.x, Mathf.Max(minionSpread.x, minionSpread.y));
                var point = from + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                if (!NavMesh.SamplePosition(point, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                if (NavMesh.Raycast(from, hit.position, out _, NavMesh.AllAreas)) continue;
                var fromPlayer = hit.position - playerFloor;
                fromPlayer.y = 0f;
                if (fromPlayer.sqrMagnitude < minionMinPlayerDistance * minionMinPlayerDistance) continue;
                return hit.position;
            }
            return from;
        }

        // Where spawned things go (PlayMaker global CurrentlySpawnedStuffs), so the stage clean-up removes them too.
        private static Transform SpawnedStuff()
        {
            var holder = FsmVariables.GlobalVariables.FindFsmGameObject(SpawnedStuffVariable);
            return holder != null && holder.Value != null ? holder.Value.transform : null;
        }

        // ---- Special move (bosses) ----

        // Low on health, once its cooldown is over: it runs to a spot Special Distance from the player with a clear run at
        // them, then does its move. Its minions (called at the same health) keep the player busy meanwhile.
        private bool TryStartSpecial()
        {
            if (special == SpecialMove.None || special == SpecialMove.TickingBomb || GoesForObject || anomaly || IsFlying ||
                health == null) return false;
            if (health.Value / startHealth > SpecialMark || Time.time < nextSpecial) return false;
            if (special == SpecialMove.GiantWeb && webBall == null) return false;

            GiveUpTurn();
            StopShooting();
            SpecialStarted();
            specialPhase = SpecialPhase.GetAway;
            Enter(State.Special, 4f);
            GoTo(SpecialSpot(), RunSpeed * 1.2f, true);
            SendToOwnFsms("Special");
            return true;
        }

        // A spot about Special Distance from the player (less in a small room) with nothing in the way of a straight run
        // at them, on its own side of them first. Where it is if none fits.
        private Vector3 SpecialSpot()
        {
            var playerFloor = PlayerFloor();
            if (NavMesh.SamplePosition(playerFloor, out var onFloor, 2f, NavMesh.AllAreas)) playerFloor = onFloor.position;
            var away = transform.position - playerFloor;
            float start = Mathf.Atan2(away.z, away.x);
            for (float distance = specialDistance; distance >= 3f; distance -= 1.5f)
            {
                for (int i = 0; i < 12; i++)
                {
                    // 0, +30, -30, +60, -60, ... degrees from its own side.
                    float angle = start + (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 30f * Mathf.Deg2Rad;
                    var point = playerFloor + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                    if (!NavMesh.SamplePosition(point, out var hit, 1f, NavMesh.AllAreas)) continue;
                    if (NavMesh.Raycast(hit.position, playerFloor, out _, NavMesh.AllAreas)) continue;
                    return hit.position;
                }
            }
            return transform.position;
        }

        private void DoSpecial()
        {
            switch (specialPhase)
            {
                case SpecialPhase.GetAway:
                    PlayMoving(RunLook, false);
                    if (Time.time < stateUntil && (agent.pathPending || agent.remainingDistance > 0.4f)) return;
                    StartSpecialWindUp();
                    return;
                case SpecialPhase.WindUp:
                    Face(AimFloor());
                    if (special == SpecialMove.BullCharge)
                    {
                        if (Time.time >= stateUntil) StartCharge();
                        return;
                    }
                    if (!webLaunched && Time.time - webStart >= webReleaseTime / giantWebAnimationSpeed)
                    {
                        webLaunched = true;
                        LaunchWeb(true);
                    }
                    if (Time.time >= stateUntil) EndSpecial();
                    return;
                case SpecialPhase.Charge:
                    DoCharge();
                    return;
                case SpecialPhase.Rest:
                    Stop();
                    if (Time.time >= stateUntil) EndSpecial();
                    return;
                case SpecialPhase.StuckLeap:
                    DoStuckLeap();
                    return;
            }
        }

        // There: it faces the player and rears up (a charge), or starts making the giant web, slowly.
        private void StartSpecialWindUp()
        {
            specialPhase = SpecialPhase.WindUp;
            Stop();
            // A charge lands after its wind-up and its run to the player (Lead Walking Player).
            var toPlayer = PlayerFloor() - transform.position;
            toPlayer.y = 0f;
            LockAim(special == SpecialMove.BullCharge ? chargeWindUp + toPlayer.magnitude / chargeSpeed : 0f);
            if (special == SpecialMove.BullCharge)
            {
                Enter(State.Special, chargeWindUp);
                Play(AlertLook, true);
                // Its rear-up (about a second, then the Animator goes on to its attack) stretched over the wind-up.
                if (animator != null) animator.speed = Mathf.Clamp(0.7f / Mathf.Max(0.01f, chargeWindUp), 0.25f, 1f);
                if (chargeRoar != null) PlayOne(chargeRoar, true);
                else PlayOne(noticeSounds, true);
            }
            else
            {
                // It follows the player until the ball is spat (Giant Web Tracks): no spot locked at the start.
                if (giantWebTracks) aimLocked = false;
                Enter(State.Special, webDuration / giantWebAnimationSpeed);
                webStart = Time.time;
                webLaunched = false;
                Play(!string.IsNullOrEmpty(webAnimation) && HasAnimation(webAnimation) ? webAnimation : AlertLook, true);
                if (animator != null) animator.speed = giantWebAnimationSpeed;
                if (playing == webAnimation) StartMakingWeb(giantWebSize);
                PlayOne(noticeSounds, true);
            }
            SendToOwnFsms("SpecialWindUp");
        }

        // Aims at where the player stood when the wind-up began (Lock Aim At Wind-Up; else where they stand now) and
        // charges on through, until Charge Past beyond it or a wall.
        private void StartCharge()
        {
            var from = transform.position;
            var target = AimFloor();
            var way = target - from;
            way.y = 0f;
            chargeDirection = way.sqrMagnitude > 0.0001f ? way.normalized : transform.forward;
            var end = target + chargeDirection * chargePast;
            end.y = from.y;
            if (NavMesh.Raycast(from, end, out var wall, NavMesh.AllAreas)) end = wall.position;
            var length = end - from;
            length.y = 0f;
            chargeLeft = Mathf.Max(0f, Vector3.Dot(length, chargeDirection));
            chargeHit = false;
            chargeStuck = 0f;
            chargeDustGap = 0f;
            knockedThisCharge.Clear();
            KickDust(1.4f);
            specialPhase = SpecialPhase.Charge;
            Enter(State.Special, chargeLeft / chargeSpeed + 1f);
            transform.rotation = Quaternion.LookRotation(chargeDirection);
            Play(RunLook, true);
            if (animator != null) animator.speed = Mathf.Clamp(chargeSpeed / (runAnimationSpeed * Size()), 1f, 3f);
            if (chargeStartSound != null) PlayOne(chargeStartSound, true);
            SendToOwnFsms("Charge");
        }

        private void DoCharge()
        {
            transform.rotation = Quaternion.LookRotation(chargeDirection);
            float step = Mathf.Min(chargeLeft, chargeSpeed * Time.deltaTime);
            var before = transform.position;
            agent.Move(chargeDirection * step);
            chargeLeft -= step;
            if (!chargeHit) TryChargeHit(before, transform.position);
            KnockBugsAside(before, transform.position);

            // Ran into something (a wall, big furniture): it stops short, dazed.
            var moved = transform.position - before;
            moved.y = 0f;
            float progress = Vector3.Dot(moved, chargeDirection);
            if (step > 0.001f && progress < step * 0.3f) chargeStuck += Time.deltaTime;
            else chargeStuck = 0f;
            bool crashed = chargeStuck > 0.12f;
            chargeDustGap += Mathf.Max(0f, progress);
            if (chargeDustGap >= chargeDustEvery)
            {
                chargeDustGap = 0f;
                KickDust(1f);
            }
            if (chargeLeft > 0.01f && !crashed && Time.time < stateUntil) return;

            KickDust(crashed ? 1.7f : 1.2f);
            specialPhase = SpecialPhase.Rest;
            Stop();
            Enter(State.Special, crashed ? chargeRest * 1.5f : chargeRest);
            Play(crashed ? HitLook : IdleLook, true);
            if (!chargeHit) SendToOwnFsms("Missed");
        }

        // A puff of dust at its back legs, on the floor.
        private void KickDust(float times)
        {
            if (chargeDust == null) return;
            float size = Size();
            EffectPool.Play(chargeDust, transform.position - chargeDirection * (0.3f * size), chargeDustSize * size * times);
        }

        // Every other bug its path passes this frame (its own minions too) is knocked flying aside and ahead.
        private void KnockBugsAside(Vector3 from, Vector3 to)
        {
            if (chargeKnockBugs.x <= 0f && chargeKnockBugs.y <= 0f) return;
            float size = Size();
            var path = to + chargeDirection * (0.5f * size) - from;
            path.y = 0f;
            foreach (var other in spiders)
            {
                if (other == this || other.state == State.Dead || other.IsFlying || knockedThisCharge.Contains(other)) continue;
                var offset = other.transform.position - from;
                offset.y = 0f;
                float t = path.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(offset, path) / path.sqrMagnitude) : 0f;
                if ((offset - path * t).magnitude > chargeHitRadius * size + 0.3f * other.Size()) continue;
                knockedThisCharge.Add(other);
                // Away from a point on its path just behind the bug: thrown to the side and on ahead.
                other.KnockedFlying(from + path * t - chargeDirection, chargeKnockBugs.x, chargeKnockBugs.y);
            }
        }

        // Thrown through the air (a charge or a blast): off its feet, its turn and its shot lost, then it carries on.
        private void KnockedFlying(Vector3 awayFrom, float distance, float height)
        {
            if (state == State.Dead || state == State.Appear) return;
            if (knockback == null && !TryGetComponent(out knockback)) knockback = gameObject.AddComponent<Knockback>();
            GiveUpTurn();
            StopShooting();
            const float flight = 0.7f, stunned = 0.5f;
            // A mini boss with a Stun Cap asks first like any hit (stopped already or guarded: it isn't thrown), and its
            // stand is cut to fit the cap (never the flight).
            if (CapsStun && !TryStun(flight + stunned)) return;
            weakFlinching = false;
            float stand = Mathf.Min(stunned, Mathf.Max(0f, StunLeft - flight));
            Enter(State.Flinch, Mathf.Min(flight + stand + 0.2f, Mathf.Max(flight, StunLeft)));
            Stop();
            Play(HitLook, true);
            PlayOne(hitSounds, true);
            knockback.Push(awayFrom, distance, flight, height, stand);
            SendToOwnFsms("Flinch");
        }

        // Its path this frame (from its middle to its head) passing within Charge Hit Radius of the player's body.
        private void TryChargeHit(Vector3 from, Vector3 to)
        {
            float size = Size();
            var head = to + chargeDirection * (0.5f * size);
            var path = head - from;
            path.y = 0f;
            var toPlayer = PlayerFloor() - from;
            toPlayer.y = 0f;
            float t = path.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(toPlayer, path) / path.sqrMagnitude) : 0f;
            if ((toPlayer - path * t).magnitude > chargeHitRadius * size + playerBodyRadius) return;

            chargeHit = true;
            DamageVignette.HitFrom(transform);
            LandOnPlayer();
            SendToPlayer(specialPlayerEvent, PlayerHealthFsm);
            if (chargeHitSound != null) PlayOne(chargeHitSound, true);
            // Thrown on along its path, high and far.
            Game.Combat.PlayerLaunch.Launch(PlayerFloor() - chargeDirection, chargeLaunch.x, chargeLaunch.y);
            SendToOwnFsms("SpecialHit");
        }

        // Back to hunting the player; the move comes again after Special Cooldown.
        private void EndSpecial()
        {
            if (animator != null) animator.speed = 1f;
            nextSpecial = Time.time + Random.Range(specialCooldown.x, Mathf.Max(specialCooldown.x, specialCooldown.y)) / Often;
            // (After a win its charge is one of the two attacks on end, its web isn't: nothing comes right after that.)
            nextAttack = Time.time + (special == SpecialMove.BullCharge ? RestAfterAttack() : Random.Range(attackCooldown.x, attackCooldown.y) * Recovery);
            Enter(State.Chase, 0f);
        }

        // ---- Ticking Bomb ----

        // Low on health (Special Below Health) it starts ticking: flashes and beeps, faster and faster, and swells, while it
        // keeps after the player without resting between attacks. At Bomb Seconds it blows up. Killed first, nothing
        // happens: Update no longer runs.
        private void UpdateBomb()
        {
            if (special != SpecialMove.TickingBomb || health == null) return;
            if (bombAt < 0f)
            {
                if (state == State.Appear || Time.time < nextSpecial || health.Value / startHealth > specialBelowHealth) return;
                ArmBomb();
                return;
            }
            float left = bombAt - Time.time;
            if (left <= 0f)
            {
                BombBlast();
                return;
            }
            nextAttack = Mathf.Min(nextAttack, Time.time);

            float u = 1f - left / bombSeconds;
            bombPhase += Mathf.Lerp(bombBlinks.x, bombBlinks.y, u * u) * Time.deltaTime;
            bool lit = bombPhase % 1f < 0.5f;
            // Every beep plays (Play One would hold back the same sound this soon).
            if (lit && !bombLit && bombBeep != null && speaker != null) speaker.PlayOneShot(bombBeep, volume);
            if (lit != bombLit) ShowBombFlash(lit);
            if (models != null) models.localScale = bombModelsScale * (1f + bombSwell * u);
        }

        private void ArmBomb()
        {
            bombAt = Time.time + bombSeconds;
            bombPhase = 0f;
            FindFlashRenderers();
            if (models != null) bombModelsScale = models.localScale;
            if (TryGetComponent(out EnemyHitDamage hits)) hits.damageTaken = bombDamageTaken * BaseDamageTaken;
            PlayOne(noticeSounds, true);
            SendToOwnFsms("BombArmed");
        }

        // The renderers that flash (the Ticking Bomb, a kamikaze dive): its body's, not its particles.
        private void FindFlashRenderers()
        {
            bombRenderers.Clear();
            var under = models != null ? models : transform;
            foreach (var r in under.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.sharedMaterial == null || !r.sharedMaterial.HasProperty(BaseColorId)) continue;
                bombRenderers.Add(r);
            }
        }

        // Its own colours, or the flash colour on its body and its glow.
        private void ShowBombFlash(bool lit)
        {
            bombLit = lit;
            ShowFlash(lit, bombFlash);
        }

        private void ShowFlash(bool lit, Color colour)
        {
            bombBlock ??= new MaterialPropertyBlock();
            foreach (var r in bombRenderers)
            {
                if (r == null) continue;
                var material = r.sharedMaterial;
                if (material == null) continue;
                r.GetPropertyBlock(bombBlock);
                bombBlock.SetColor(BaseColorId, lit ? colour : material.GetColor(BaseColorId));
                if (material.HasProperty(EmissionColorId))
                    bombBlock.SetColor(EmissionColorId, lit ? colour * 2f : material.GetColor(EmissionColorId));
                r.SetPropertyBlock(bombBlock);
            }
        }

        private void StopBomb()
        {
            bombAt = -1f;
            if (TryGetComponent(out EnemyHitDamage hits)) hits.damageTaken = BaseDamageTaken;
            if (bombLit) ShowBombFlash(false);
            if (models != null && bombModelsScale != Vector3.zero) models.localScale = bombModelsScale;
        }

        // The blast: the player in reach is hurt and thrown, loose things are blown away, bugs knocked flying.
        private void BombBlast()
        {
            StopBomb();
            var point = transform.position + Vector3.up * (0.2f * Size() + flyLift);
            foreach (var effect in bombEffects)
            {
                if (effect != null) EffectPool.Play(effect, point, bombEffectSize);
            }
            if (bombSound != null) AudioSource.PlayClipAtPoint(bombSound, point, volume);

            int count = Physics.OverlapSphereNonAlloc(point, bombRadius, nearby, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var body = nearby[i].attachedRigidbody;
                if (body == null || body.isKinematic || body.transform.IsChildOf(transform) || IsPlayer(nearby[i])) continue;
                if (PushWeight.IsImmovable(body)) continue;
                if (body.TryGetComponent(out XRGrabInteractable held) && held.isSelected) continue;
                body.AddExplosionForce(bombPush, point, bombRadius, 0.5f, ForceMode.VelocityChange);
            }
            foreach (var other in spiders.ToArray())
            {
                if (other == this || other.IsFlying || (other.transform.position - point).sqrMagnitude > bombRadius * bombRadius) continue;
                other.KnockedFlying(point, chargeKnockBugs.x, chargeKnockBugs.y);
            }
            if (PlayerInBlast(point))
            {
                DamageVignette.HitFrom(point);
                LandOnPlayer();
                SendToPlayer(specialPlayerEvent, PlayerHealthFsm);
                PlayerLaunch.Launch(point, bombLaunch.x, bombLaunch.y);
                SendToOwnFsms("SpecialHit");
            }
            SendToOwnFsms("BombBlast");

            if (bombKillsItself) health.Value = 0f;
            else nextSpecial = Time.time + Random.Range(specialCooldown.x, Mathf.Max(specialCooldown.x, specialCooldown.y)) / Often;
        }

        // The player's body (a standing line from their feet to their head) within Bomb Radius.
        private bool PlayerInBlast(Vector3 point) => PlayerWithin(point, bombRadius);

        // The player's body (a standing line from their feet to their head) within this many metres of the point.
        private bool PlayerWithin(Vector3 point, float radius)
        {
            var head = player.Camera.transform.position;
            float feet = player.transform.position.y;
            var closest = new Vector3(head.x, Mathf.Clamp(point.y, feet, head.y), head.z);
            float reach = radius + playerBodyRadius;
            return (closest - point).sqrMagnitude <= reach * reach;
        }

        // ---- Kamikaze dives ----

        // A bee with Kamikaze Chance (never a boss, the white bug or a tree bug)...
        private bool KamikazeKind => kamikazeChance > 0f && flies && kindName != SizeClass.Boss && !anomaly && !GoesForObject;
        // ...while it has its wings: it shoots, and now and then dives to blow up.
        private bool KamikazeMode => KamikazeKind && !grounded;

        // Its attack is the suicide dive this time: it takes its turn (no feint, no swarm with it) and comes down at the
        // chest the usual way, flashing; the dive ends in its blast (Try Bite, Do Attack, Update Kamikaze).
        private void StartKamikaze()
        {
            kamikaze = true;
            kamikazeUntil = Time.time + kamikazeMaxSeconds;
            hasTurn = true;
            turnCounted = false;
            feinting = strikeBack = quickWindUp = calledIn = false;
            if (gang != null) TakeDive();
            if (kamikazeFlash)
            {
                FindFlashRenderers();
                kamikazePhase = 0f;
                ShowKamikazeFlash(true);
            }
            if (kamikazeWarning != null) PlayOne(kamikazeWarning, true);
            Enter(State.Chase, 0f);
            SendToOwnFsms("Kamikaze");
        }

        // While it dives: its flash, and a dive that takes too long (the player got away) blows up where it is.
        private void UpdateKamikaze()
        {
            if (Time.time >= kamikazeUntil && state != State.Attack)
            {
                KamikazeBlast(KamikazeMissPoint(), false, false);
                return;
            }
            if (!kamikazeFlash) return;
            kamikazePhase += kamikazeBlinks * Time.deltaTime;
            bool lit = kamikazePhase % 1f < 0.5f;
            if (lit != kamikazeLit) ShowKamikazeFlash(lit);
        }

        private void ShowKamikazeFlash(bool lit)
        {
            kamikazeLit = lit;
            ShowFlash(lit, kamikazeFlashColour);
        }

        // The dive is off without a blast (a hit, a flinch, lost wings, calming down, dying the normal way): its own
        // colours back.
        private void EndKamikaze()
        {
            if (!kamikaze) return;
            kamikaze = false;
            if (kamikazeLit) ShowKamikazeFlash(false);
        }

        // Where it blows up when it never reached the player: at its sting, where it flies.
        private Vector3 KamikazeMissPoint()
        {
            float size = Size();
            return transform.position + transform.forward * (0.3f * size) + Vector3.up * (0.15f * size + flyLift);
        }

        // The end of its dive. Landed on the player: Kamikaze Event at Kamikaze Share, the poison and the shove. Blocked
        // (a held weapon, a fist, the legendary shield): nothing for the player. Missed: Kamikaze Near Event and the
        // poison if the player is within Kamikaze Radius. It dies in its own blast (no EXP, no orbs, no damage number), its
        // body gone in the bang, and the bugs around take the blast by the one rule (not the player's: no EXP for them).
        private void KamikazeBlast(Vector3 point, bool landed, bool blocked)
        {
            if (!kamikaze || state == State.Dead) return;
            EndKamikaze();
            Signalled?.Invoke(this, landed ? "KamikazeHit" : blocked ? "KamikazeBlocked" : "KamikazeMissed");

            bool near = !landed && !blocked && !string.IsNullOrEmpty(kamikazeNearEvent) && player != null &&
                        player.Camera != null && PlayerWithin(point, kamikazeRadius);
            if (near && Game.Weapons.LegendaryGear.TryBlock(point)) near = false;
            if (landed || near)
            {
                DamageVignette.HitFrom(point);
                if (landed)
                {
                    PlayerDamageShare.Next(kamikazeShare * defenceHurt, defenceHurt);
                    SendToPlayer(kamikazeEvent);
                    if (kamikazeShove.x > 0f || kamikazeShove.y > 0f) PlayerLaunch.Launch(point, kamikazeShove.x, kamikazeShove.y, false);
                }
                else
                {
                    if (!Mathf.Approximately(defenceHurt, 1f)) PlayerDamageShare.Next(defenceHurt, defenceHurt);
                    SendToPlayer(kamikazeNearEvent);
                }
                if (kamikazePoisonPerSecond > 0f && kamikazePoisonSeconds > 0f) PlayerPoison.Add(kamikazePoisonPerSecond, kamikazePoisonSeconds);
            }
            SendToOwnFsms("KamikazeBlast");

            Game.Leveling.PlayerLevel.NoRewardFor(gameObject);
            if (health != null) health.Value = 0f;
            Die();
            if (models != null) models.gameObject.SetActive(false);
            TryGetComponent(out Rigidbody own);
            Game.Weapons.Blast.Explode(point, kamikazeRadius, kamikazeBugDamage, 0f, own, kamikazeEffects, kamikazeSound,
                kamikazeVolume, null, false, kamikazeEffectSize, -1f, false);
        }

        // ---- The white anomaly ----

        // A small chance (Anomaly Chance; 0.003 = about 1 in 333) for each bug that goes for the player; never a boss.
        private bool RollAnomaly()
        {
            if (makingBarrelSpider || makingErrand) return false;
            if (size == SizeClass.Boss || target != TargetKind.Player) return false;
            if (ForceNextAnomaly)
            {
                ForceNextAnomaly = false;
                return true;
            }
            return anomalyChance > 0f && Random.value < anomalyChance;
        }

        // White all over, with its sparkles.
        private void BecomeAnomaly()
        {
            noticeOnSpawn = false;
            if (anomalyMaterial != null)
            {
                // Its body (the model variants); anything else it wears keeps its own look.
                foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var materials = r.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        if (!BugFace.IsFaces(materials[i])) materials[i] = anomalyMaterial;
                    r.sharedMaterials = materials;
                }
            }
            if (anomalyGlow != null) Instantiate(anomalyGlow, transform.position + Vector3.up * 0.15f, Quaternion.identity, transform);
            name += " (White)";
        }

        private static bool Scurries(State s) =>
            s == State.Idle || s == State.Wander || s == State.Notice || s == State.Chase || s == State.Circle ||
            s == State.Prepare || s == State.Attack || s == State.Retreat || s == State.WebShot;

        // It never bites: it runs about, fast, among the other bugs and from tree pumpkin to tree pumpkin, away from the
        // player when they come close. Its time up, it dives into the closest pumpkin and is gone.
        private void DoScurry()
        {
            GiveUpTurn();
            if (Time.time >= anomalyLeaveAt)
            {
                if (StartHide(true)) return;
                // No pumpkin about: a little longer, then it slips away anyway.
                if (Time.time >= anomalyLeaveAt + 4f)
                {
                    Vanish();
                    return;
                }
            }
            var fromPlayer = transform.position - PlayerFloor();
            fromPlayer.y = 0f;
            bool near = fromPlayer.sqrMagnitude < anomalyKeepAway * anomalyKeepAway;
            bool arrived = !agent.pathPending && agent.remainingDistance <= 0.4f;
            // Chased, and the player has got round in front of where it's running: it picks again at once.
            bool headingIn = near && scurryAway && agent.hasPath &&
                             FlatDistance(agent.destination, PlayerFloor()) < fromPlayer.magnitude;
            if (Time.time >= nextScurryPick && (Time.time >= scurryUntil || arrived || (near && !scurryAway) || headingIn))
            {
                nextScurryPick = Time.time + 0.3f;
                scurryAway = near;
                Vector3 point;
                if (near) point = AwayFromPlayer();
                else
                {
                    // Not chased: it darts to another bug or to a tree pumpkin (a random one), to throw the player off,
                    // but never towards the player.
                    point = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(3f, 6f);
                    float pick = Random.value;
                    if (pick < 0.45f && RandomOtherBug(out var other)) point = other + Random.insideUnitSphere.normalized * 0.8f;
                    else if (pick < 0.8f && FindPumpkin(false, 12f, out var pumpkin)) point = pumpkin.position + Random.insideUnitSphere.normalized * 0.5f;
                    if (!KeepsAway(point)) point = AwayFromPlayer();
                }
                if (NavMesh.SamplePosition(point, out var hit, 2.5f, NavMesh.AllAreas)) GoTo(hit.position, RunSpeed * anomalySpeed, true);
                scurryUntil = Time.time + (near ? Random.Range(0.6f, 1.2f) : Random.Range(1f, 2.2f));
            }
            PlayMoving(RunLook, false);
        }

        // Where the white bug runs when the player comes close: of a ring of spots round it (cut short by walls), the one
        // furthest from the player, not past them on the way. Cornered, that's along the wall.
        private Vector3 AwayFromPlayer()
        {
            var from = transform.position;
            var playerAt = PlayerFloor();
            var best = from;
            float bestScore = float.MinValue;
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < 10; i++)
            {
                var to = from + Quaternion.Euler(0f, turn + i * 36f, 0f) * Vector3.forward * Random.Range(3f, 6f);
                if (NavMesh.Raycast(from, to, out var wall, NavMesh.AllAreas)) to = wall.position;
                float score = FlatDistance(to, playerAt) + 0.5f * Mathf.Min(PassesBy(from, to, playerAt), anomalyKeepAway) +
                              Random.value * 0.5f;
                if (score <= bestScore) continue;
                bestScore = score;
                best = to;
            }
            return best;
        }

        // A spot the white bug may run to: at least Anomaly Keep Away from the player, and not past them on the way.
        private bool KeepsAway(Vector3 point)
        {
            var playerAt = PlayerFloor();
            return FlatDistance(point, playerAt) >= anomalyKeepAway &&
                   PassesBy(transform.position, point, playerAt) >= anomalyKeepAway * 0.75f;
        }

        // How close a straight run from one spot to another comes to a point (flat, in metres).
        private static float PassesBy(Vector3 from, Vector3 to, Vector3 point)
        {
            var run = to - from;
            run.y = 0f;
            var off = point - from;
            off.y = 0f;
            float along = run.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(off, run) / run.sqrMagnitude) : 0f;
            return (off - run * along).magnitude;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }

        // ---- Stuck watchdog (user, 2026-11-05: roaches stood still at the Living Room's floor edge for a minute) ----

        // Checked every second. One that should be coming for the player (Chase) but is still far from them and hasn't
        // moved for 6 s, or one whose agent is off the NavMesh (its brain can't do anything then) for 3 s, is put back on
        // the NavMesh and comes again. Each time it says why in the Console, in the Editor only (user, 2026-11-06), so a
        // playtest shows the cause and Quest builds stay quiet.
        private void UpdateStuck()
        {
            if (Time.time < nextStuckCheck) return;
            nextStuckCheck = Time.time + 1f;
            if (player == null || player.Camera == null || !agent.enabled || state == State.Dead || state == State.Appear ||
                state == State.Cling)
            {
                stuckSince = -1f;
                return;
            }
            bool offMesh = !agent.isOnNavMesh;
            // Coming for the player, or circling them waiting for its turn (it should be moving either way; a cockroach
            // boss stood circling at the room's edge, user 2026-11-26).
            bool shouldCome = !offMesh && noticed && (state == State.Chase || state == State.Circle) &&
                              PlayerDistance() > WindUpDistance() + 1.5f;
            var here = transform.position;
            if (!offMesh && !shouldCome)
            {
                stuckSince = -1f;
                return;
            }
            if (stuckSince < 0f || (here - stuckFrom).sqrMagnitude > 0.09f)
            {
                stuckSince = Time.time;
                stuckFrom = here;
                return;
            }
            if (Time.time - stuckSince < (offMesh ? 3f : stuckLeap ? stuckLeapAfter : 6f)) return;
            stuckSince = -1f;
            if (stuckLeap && StartStuckLeap()) return;
            Unstick(offMesh);
        }

        // ---- Stuck leap (user 2026-11-26: a cockroach mini boss stuck at the room's edge flies at the player) ----

        private bool stuckLeaping;
        private Vector3 stuckLeapFrom, stuckLeapTo;
        private float stuckLeapStart, stuckLeapSeconds;

        // Off the ground and over whatever holds it, to a spot next to the player on its own NavMesh. The agent stays on
        // the NavMesh where it was (Update Position off) while the body flies, and is warped to the landing spot.
        private bool StartStuckLeap()
        {
            if (player == null || player.Camera == null || state == State.Dead || !agent.isOnNavMesh) return false;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            var head = player.Camera.transform.position;
            var floor = new Vector3(head.x, player.transform.position.y, head.z);
            var from = transform.position;
            var across = floor - from;
            across.y = 0f;
            float distance = across.magnitude;
            var way = distance > 0.01f ? across / distance : transform.forward;
            // Just short of the player: its head ends up at them.
            var landing = floor - way * Mathf.Min(distance, 0.45f * Size() + playerBodyRadius + 0.3f);
            if (!NavMesh.SamplePosition(landing, out var hit, 2f, filter)) return false;
#if UNITY_EDITOR
            Debug.LogWarning($"[Spider Brain] {name} was stuck in {state} at {from:F2}: leaps at the player, " +
                             $"{Vector3.Distance(from, hit.position):F1} m to {hit.position:F2}", this);
#endif
            GiveUpTurn();
            StopShooting();
            Stop();
            stuckLeapFrom = from;
            stuckLeapTo = hit.position;
            var flat = stuckLeapTo - stuckLeapFrom;
            flat.y = 0f;
            stuckLeapSeconds = Mathf.Clamp(flat.magnitude / stuckLeapSpeed, 0.6f, 1.6f);
            stuckLeapStart = Time.time;
            stuckLeaping = true;
            agent.updatePosition = false;
            specialPhase = SpecialPhase.StuckLeap;
            Enter(State.Special, stuckLeapSeconds + 0.5f);
            Play(HasAnimation("attack_leap") ? "attack_leap" : AlertLook, true);
            PlayOne(noticeSounds, true);
            SendToOwnFsms("StuckLeap");
            return true;
        }

        private void DoStuckLeap()
        {
            float s = Mathf.Clamp01((Time.time - stuckLeapStart) / Mathf.Max(0.05f, stuckLeapSeconds));
            var at = Vector3.Lerp(stuckLeapFrom, stuckLeapTo, s);
            at.y += stuckLeapHeight * 4f * s * (1f - s) + Mathf.Max(0f, Mathf.Max(stuckLeapFrom.y, stuckLeapTo.y) - at.y) * Mathf.Sin(s * Mathf.PI);
            transform.position = at;
            var face = player != null && player.Camera != null ? player.Camera.transform.position - at : stuckLeapTo - stuckLeapFrom;
            face.y = 0f;
            if (face.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(face);
            if (s < 1f) return;
            Land();
            // It lands on the player: a hit if they're still within reach.
            if (player != null && player.Camera != null && PlayerDistance() <= 0.45f * Size() + playerBodyRadius + 0.6f)
            {
                DamageVignette.HitFrom(transform);
                LandOnPlayer();
                SendToPlayer(BossLeapEvent(), PlayerHealthFsm);
                if (chargeHitSound != null) PlayOne(chargeHitSound, true);
                SendToOwnFsms("StuckLeapHit");
            }
            Play(IdleLook, true);
            EndSpecial();
        }

        // A mini boss's hit uses its Unstoppable Player Event (its jumps' heavy hit), others their size's.
        private string BossLeapEvent() =>
            kindName == SizeClass.Boss && unstoppableAttacks && !string.IsNullOrEmpty(unstoppablePlayerEvent) ? unstoppablePlayerEvent : kind.playerEvent;

        // Back on the NavMesh where it came down (also when anything ends the leap early: its death, a stage clean-up).
        private void Land()
        {
            if (!stuckLeaping) return;
            stuckLeaping = false;
            if (agent == null) return;
            agent.updatePosition = true;
            if (agent.isOnNavMesh) agent.Warp(stuckLeapTo);
        }

        // Back onto the NavMesh: next to where it is, or, if it can't walk to the player from there (a NavMesh island),
        // on the player's side a few metres from them; then it comes for the player.
        private void Unstick(bool offMesh)
        {
            var target = PlayerFloor();
            var from = transform.position;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
#if UNITY_EDITOR
            // Why, for the Console (Editor only).
            string why = $"[Spider Brain] {name} was stuck {(offMesh ? "off the NavMesh" : "in " + state)} at {from:F2}";
#endif
            bool cutOff = false;
            if (!offMesh)
            {
                var path = new NavMeshPath();
                NavMesh.CalculatePath(agent.nextPosition, target, filter, path);
                cutOff = path.status != NavMeshPathStatus.PathComplete;
#if UNITY_EDITOR
                why += $" (path to the player {path.status}, stopped {agent.isStopped}, speed {agent.speed:0.0})";
#endif
            }
            var away = from - target;
            away.y = 0f;
            var spot = cutOff ? target + (away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward) * Mathf.Min(away.magnitude, 3f) : from;
            bool placed = NavMesh.SamplePosition(spot, out var hit, 6f, filter) && agent.Warp(hit.position);
#if UNITY_EDITOR
            why += placed ? $": put back on the NavMesh at {hit.position:F2}" : ": no NavMesh near";
            Debug.LogWarning(why, this);
#endif
            if (!agent.isOnNavMesh) return;
            agent.isStopped = false;
            if (noticed) Enter(State.Chase, 0f);
            else Notice(false);
        }

        // ---- Hiding in a tree pumpkin ----

        // Off to the closest (or a random) tree pumpkin lying on the floor within reach. False if there's none.
        private bool StartHide(bool closest)
        {
            float range = anomaly ? 15f : hideRange;
            if (!FindPumpkin(closest, range, out var pumpkin) || !RottingPumpkin.Claim(pumpkin.gameObject)) return false;
            hideTarget = pumpkin;
            GiveUpTurn();
            StopShooting();
            nextHidePath = 0f;
            // Long enough to get there; it gives up (and runs off) if it can't.
            Enter(State.Hide, 3f + range / Mathf.Max(0.5f, RunSpeed));
            SendToOwnFsms("Flee");
            return true;
        }

        private void DoHide()
        {
            if (!PumpkinStillThere(hideTarget))
            {
                GiveUpHiding();
                return;
            }
            var to = hideTarget.position;
            if (Time.time >= nextHidePath)
            {
                nextHidePath = Time.time + RepathEvery;
                GoTo(NavMesh.SamplePosition(to, out var spot, 1f, NavMesh.AllAreas) ? spot.position : to,
                    RunSpeed * (anomaly ? anomalySpeed : 1.15f), true);
            }
            PlayMoving(RunLook, false);
            var flat = to - transform.position;
            flat.y = 0f;
            if (flat.magnitude <= 0.55f + 0.2f * Size())
            {
                DiveIn();
                return;
            }
            // The player got close to the white one on its way: it runs off, and tries another pumpkin in a moment.
            if (anomaly && FlatDistance(transform.position, PlayerFloor()) < anomalyKeepAway * 0.75f)
            {
                GiveUpHiding();
                return;
            }
            if (Time.time >= stateUntil) GiveUpHiding();
        }

        // The pumpkin went (broken, picked up, taken) or it couldn't get there: a roach runs off instead; the white one
        // carries on scurrying (and tries again in a moment).
        private void GiveUpHiding()
        {
            if (hideTarget != null) RottingPumpkin.Release(hideTarget.gameObject);
            hideTarget = null;
            if (anomaly)
            {
                anomalyLeaveAt = Mathf.Max(anomalyLeaveAt, Time.time + 1.5f);
                Enter(State.Idle, 0f);
                return;
            }
            StartFlee();
        }

        // Into the pumpkin: the white one is gone; a roach stays inside it (unseen) while it rots.
        private void DiveIn()
        {
            var pumpkin = hideTarget.gameObject;
            hideTarget = null;
            var at = pumpkin.transform.position;
            if (rotPuffs.Length > 0 && rotPuffs[0] != null) EffectPool.Play(rotPuffs[0], at, 0.4f);
            if (rotSquashSound != null) AudioSource.PlayClipAtPoint(rotSquashSound, at, 0.6f);
            if (anomaly)
            {
                RottingPumpkin.Release(pumpkin);
                Vanish();
                return;
            }

            Stop();
            state = State.Hide;
            // Shrunk away to nothing inside it (its colliders off, so nothing bumps it there).
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = false;
            agent.enabled = false;
            // Its own body rides along inside the pumpkin, held still.
            if (TryGetComponent(out Rigidbody own))
            {
                own.isKinematic = true;
                own.detectCollisions = false;
            }
            // Not a child of the pumpkin (it would go when the pumpkin breaks, before its death plays): the pumpkin keeps
            // it inside itself (Rotting Pumpkin).
            transform.position = at;
            transform.localScale = Vector3.one * 0.001f;
            enabled = false;
            RottingPumpkin.Begin(pumpkin, gameObject, new RottingPumpkin.Settings
            {
                burstPrefab = hideBurst != null ? hideBurst.prefab : null, burstCount = hideBurstCount, rotSeconds = rotSeconds, puffs = rotPuffs,
                burstEffects = rotBurstEffects, hiss = rotHiss, burstSound = rotBurstSound, squashSound = rotSquashSound,
                pieces = rotPieces,
            });
        }

        // The white bug slips away: a white burst, and no reward.
        private void Vanish()
        {
            var at = transform.position + Vector3.up * 0.1f;
            if (anomalyPop != null) EffectPool.Play(anomalyPop, at);
            if (TryGetComponent(out EnemyHitDamage hits)) hits.noReward = true;
            state = State.Dead;
            Destroy(gameObject);
        }

        // A tree pumpkin (it has Break On Thrown Hit) lying on the floor near its height, whole, not in a hand, not
        // taken by another roach, on floor it can walk to: the closest, or a random one, within this range.
        private bool FindPumpkin(bool closest, float range, out Transform found)
        {
            found = null;
            float best = float.MaxValue;
            int seen = 0;
            foreach (var p in FindObjectsByType<Game.Weapons.BreakOnThrownHit>(FindObjectsSortMode.None))
            {
                var t = p.transform;
                if (!PumpkinStillThere(t) || RottingPumpkin.IsTaken(p.gameObject)) continue;
                if (Mathf.Abs(t.position.y - transform.position.y) > 0.8f) continue;
                var flat = t.position - transform.position;
                flat.y = 0f;
                float d = flat.magnitude;
                // Only one it can dive into from the NavMesh (user, 2026-11-05: roaches stood at the Living Room's floor
                // edge, waiting by a pumpkin just past it that they could never reach, again and again).
                if (d > range || !NavMesh.SamplePosition(t.position, out var near, 1f, NavMesh.AllAreas) ||
                    FlatDistance(near.position, t.position) > 0.45f + 0.2f * Size()) continue;
                // The white one keeps away from the player: none near them, or past them.
                if (anomaly && !KeepsAway(t.position)) continue;
                if (closest)
                {
                    if (d < best) { best = d; found = t; }
                }
                else if (Random.Range(0, ++seen) == 0) found = t;
            }
            return found != null;
        }

        private static bool PumpkinStillThere(Transform pumpkin)
        {
            if (pumpkin == null || !pumpkin.gameObject.activeInHierarchy) return false;
            if (pumpkin.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected) return false;
            if (pumpkin.TryGetComponent(out Rigidbody body) && body.isKinematic) return false;
            foreach (var fsm in pumpkin.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != "Health") continue;
                var hp = fsm.FsmVariables.FindFsmFloat("health");
                if (hp != null && hp.Value <= 0f) return false;
            }
            return true;
        }

        // Somewhere near another bug that goes for the player (the white one runs among them), not one near the player.
        private bool RandomOtherBug(out Vector3 at)
        {
            at = default;
            int seen = 0;
            foreach (var other in spiders)
            {
                if (other == this || other.anomaly || other.state == State.Dead || other.GoesForObject) continue;
                if ((other.transform.position - transform.position).sqrMagnitude > 144f) continue;
                if (!KeepsAway(other.transform.position)) continue;
                if (Random.Range(0, ++seen) == 0) at = other.transform.position;
            }
            return seen > 0;
        }

        // A white bug of another kind (a spider, a bee): a small white roach takes its place.
        private void BecomeWhiteRoach()
        {
            var at = transform.position;
            if (NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas)) at = hit.position;
            ForceNextAnomaly = true;
            makingWhite = true;
            try
            {
                Instantiate(anomalyBody, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform.parent);
            }
            finally
            {
                makingWhite = false;
                ForceNextAnomaly = false;
            }
            state = State.Dead;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        // The rare one is something else (Anomaly Swap: the rainbow slime), made where it appeared; this bug is gone.
        private void BecomeSwap()
        {
            Instantiate(anomalySwap, transform.position + Vector3.up * 0.3f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform.parent);
            state = State.Dead;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        // Killed by the player (not by a fall): the Candy Helmet for a few seconds.
        private void AnomalyKilled()
        {
            if (!TryGetComponent(out EnemyHitDamage hits) || hits.noReward) return;
            var at = hits.BodyCenter;
            if (anomalyPop != null) EffectPool.Play(anomalyPop, at);
            if (anomalyRewardSound != null) AudioSource.PlayClipAtPoint(anomalyRewardSound, at);
            if (anomalyHelmetSeconds <= 0f) return;
            Game.Leveling.PlayerBuffs.Give(Game.Leveling.Buff.CandyHelmet, anomalyHelmetSeconds);
        }

        // A mini boss killed by the player (not by a fall or Live Limit): a few more seconds of the Candy Helmet, so its
        // candies come to them.
        private void BossKilled()
        {
            if (bossHelmetSeconds <= 0f || !TryGetComponent(out EnemyHitDamage hits) || hits.noReward) return;
            Game.Leveling.PlayerBuffs.Add(Game.Leveling.Buff.CandyHelmet, bossHelmetSeconds);
        }

        // ---- Losing its wings ----

        // The share of a hit's damage it takes outside a bomb: Wingless Damage Taken once its wings are off, else all.
        private float BaseDamageTaken => winglessTough ? winglessDamageTaken : 1f;

        /// <summary>Its wings are off and it's tougher for it (for tests).</summary>
        public bool WinglessTough => winglessTough;

        // Low on health a flier's wings come off: it stops, drops to the floor and walks from then on.
        private void LoseWings()
        {
            grounded = true;
            wingsOffAt = Time.time;
            // A kamikaze dive or a rush volley it was on is off: on the ground it walks and stings.
            GiveUpTurn();
            volleyAt = 0f;
            StopShooting();
            // Tougher without its wings (Wingless Toughness), once.
            if ((winglessToughness > 1f || winglessDamageTaken < 1f) && !winglessTough && !anomaly && TryGetComponent(out EnemyHitDamage tougher))
            {
                winglessTough = true;
                tougher.Toughness *= winglessToughness;
                // Hits do less from now on (a bomb ticking still doubles it on top).
                tougher.damageTaken = (bombAt >= 0f ? bombDamageTaken : 1f) * BaseDamageTaken;
                SendToOwnFsms("Toughened");
            }
            Stop();
            Enter(State.WingsOff, wingsOffSeconds);
            Play(HasAnimationQuiet(wingsOffAnimation) ? wingsOffAnimation : HitLook, true);
            if (hitEffect != null) hitEffect.SetActive(true);
            if (animator != null)
            {
                foreach (var bone in wingBones)
                {
                    var wing = string.IsNullOrEmpty(bone) ? null : FindBone(animator.transform, bone);
                    if (wing != null) wings.Add(wing);
                }
            }
            // Without a Hit Effect, the big hit pop where the wings break off.
            if (hitEffect == null && TryGetComponent(out EnemyHitDamage hits))
                hits.PlayHitEffect(wings.Count > 0 ? wings[0].position : transform.position + Vector3.up * 0.3f, true);
            if (gang != null) StartTumble();
            SendToOwnFsms("WingsOff");
        }

        private void DoWingsOff()
        {
            Stop();
            if (Time.time < stateUntil) return;
            playing = null;
            Enter(noticed ? State.Chase : State.Idle, Random.Range(0.5f, 1.5f));
        }

        // After the Animator: the wings shrink away.
        private void ShrinkWings()
        {
            float shrink = Mathf.Clamp01(1f - (Time.time - wingsOffAt) / 0.15f);
            foreach (var wing in wings)
            {
                if (wing != null) wing.localScale = Vector3.one * Mathf.Max(0.001f, shrink);
            }
        }

        // An animation that still lifts it itself (Animation Hover) is lowered by that much, so it's where the brain
        // puts it, flying or on the ground. During a cross-fade it follows the blend, so it never dips into the floor.
        private void DropAnimationHover()
        {
            if (animationHover <= 0f || animator == null || !animator.isActiveAndEnabled)
            {
                animationDrop = 0f;
                return;
            }
            float drop = HoverOf(animator.GetCurrentAnimatorStateInfo(0));
            if (animator.IsInTransition(0))
                drop = Mathf.Lerp(drop, HoverOf(animator.GetNextAnimatorStateInfo(0)), animator.GetAnimatorTransitionInfo(0).normalizedTime);
            animationDrop = drop;
        }

        private float HoverOf(AnimatorStateInfo info)
        {
            foreach (var name in onFloorAnimations)
            {
                if (!string.IsNullOrEmpty(name) && info.IsName(name)) return 0f;
            }
            return IsGroundState(info) ? 0f : animationHover;
        }

        // ---- Flying height ----

        // How high a flier wants to be now, in metres above the floor.
        private float TargetHeight()
        {
            if (grounded || state == State.Dead) return 0f;
            // The white bee flies at chest height, where it can be caught.
            if (anomaly && state != State.Appear) return wanderHeight + 0.5f;
            switch (state)
            {
                case State.Appear:
                    return 0f;
                case State.Idle:
                case State.Wander:
                    // One that Stays High is up there from the start (it rises during a barrel's Hold Off).
                    return StaysHigh ? CruiseHeight() : wanderHeight;
                case State.Prepare:
                case State.Attack:
                    return AttackHeight();
                case State.Chase:
                    return hasTurn && !LiningUp ? AttackHeight() : CruiseHeight();
                case State.Gang:
                    return hasTurn ? AttackHeight() : CruiseHeight();
                case State.Flinch:
                    return flyLift;
                default:
                    return CruiseHeight();
            }
        }

        // Up out of reach, changing a little now and then.
        private float CruiseHeight()
        {
            if (Time.time >= nextCruiseChange)
            {
                nextCruiseChange = Time.time + Random.Range(1.5f, 3.5f);
                cruiseNow = Random.Range(cruiseHeight.x, Mathf.Max(cruiseHeight.x, cruiseHeight.y));
            }
            return cruiseNow;
        }

        // Its sting at the player's chest: Attack Below Head under their head (a big one a little lower).
        private float AttackHeight()
        {
            float head = aimLocked || (player != null && player.Camera != null) ? AimHeadY() - transform.position.y : 1.6f;
            return Mathf.Max(0.3f, head - attackBelowHead - 0.2f * Size());
        }

        // Climbs or dives towards its height (fast when dodging up, a drop when the wings come off), bobbing in flight.
        private void UpdateHeight()
        {
            float target = TargetHeight();
            if (target > 0.3f && state != State.Prepare && state != State.Attack) target += Mathf.Sin((Time.time + bobPhase) * 3.5f) * bob;
            float speed = grounded ? 6f : state == State.Dodge ? climbSpeed * 2f : target >= flyLift ? climbSpeed : diveSpeed;
            flyLift = Mathf.MoveTowards(flyLift, target, speed * Time.deltaTime);
        }

        // After a sting, a hit or a dodge a flier goes back up, flies around a little, then dives again.
        private void GoHigh()
        {
            // Holding a turn means it was diving (a flier takes one only to dive).
            bool dived = hasTurn;
            GiveUpTurn();
            feinting = strikeBack = quickWindUp = false;
            // One that Stays High waits the full High Wait: its dives are rare (user, 2026-11-10). Only a dive starts that
            // wait again: a dodge or a hit while it's up keeps the dive it was waiting for, or throws every ~10 s would
            // keep it from ever coming down (review, 2026-11-10).
            if (!(StaysHigh && !dived && nextAttack > Time.time))
                nextAttack = Time.time + Random.Range(highWait.x, Mathf.Max(highWait.x, highWait.y)) / Often *
                             (bossMinion && !StaysHigh ? BossMinionRest : Aggressive && !StaysHigh ? 0.5f : 1f);
            // Called into a boss's rush: it comes down with the others.
            if (rushHoldUntil > Time.time) nextAttack = rushHoldUntil + Random.Range(0f, 0.2f);
            nextCruiseChange = 0f;
            var center = OrbitCenter();
            orbitAngle = Mathf.Atan2(transform.position.z - center.z, transform.position.x - center.x) * Mathf.Rad2Deg;
            Enter(State.Circle, 0f);
        }

        // ---- Bee tactics ----

        // A flier starts a dive: maybe a feint, and the swarm around it may come with it.
        private void StartDive()
        {
            feinting = feintChance > 0f && Random.value < feintChance;
            strikeBack = quickWindUp = false;
            if (swarmDives && !calledIn && kindName != SizeClass.Boss && !anomaly) CallSwarm();
            calledIn = false;
        }

        // Swarm dives: up to Swarm Join fliers circling nearby, nearly ready, from other sides of the player, dive a moment
        // after it (those furthest round go first in the list).
        private void CallSwarm()
        {
            if (swarmJoin <= 0 || player == null) return;
            float mine = AngleAroundPlayer(transform.position);
            var ready = new List<(SpiderBrain bee, float apart)>();
            foreach (var other in spiders)
            {
                if (other == this || !other.swarmDives || !other.IsFlying || !other.noticed || other.anomaly ||
                    other.KamikazeMode || other.kindName == SizeClass.Boss || other.state != State.Circle || other.hasTurn ||
                    Time.time < other.nextAttack - 1.5f || Time.time < other.rushHoldUntil) continue;
                if ((other.transform.position - transform.position).sqrMagnitude > swarmRange * swarmRange) continue;
                float apart = Mathf.Abs(Mathf.DeltaAngle(mine, AngleAroundPlayer(other.transform.position)));
                if (apart >= swarmSpread) ready.Add((other, apart));
            }
            ready.Sort((a, b) => b.apart.CompareTo(a.apart));
            for (int i = 0; i < ready.Count && i < swarmJoin; i++)
            {
                var bee = ready[i].bee;
                bee.calledIn = true;
                bee.nextAttack = Time.time + Random.Range(swarmDelay.x, Mathf.Max(swarmDelay.x, swarmDelay.y));
            }
        }

        // Where something is round the player, in degrees (flat).
        private float AngleAroundPlayer(Vector3 point)
        {
            var from = PlayerFloor();
            return Mathf.Atan2(point.z - from.z, point.x - from.x) * Mathf.Rad2Deg;
        }

        // Boss Rush: now and then the boss orders every flier about to come down at once, after a warning.
        private void UpdateRush()
        {
            if (!bossRush || kindName != SizeClass.Boss || !IsFlying || !noticed || Holding || state == State.Appear) return;
            if (nextRush <= 0f)
            {
                nextRush = Time.time + Random.Range(rushEvery.x, Mathf.Max(rushEvery.x, rushEvery.y));
                return;
            }
            if (Time.time < nextRush) return;
            nextRush = Time.time + Random.Range(rushEvery.x, Mathf.Max(rushEvery.x, rushEvery.y));

            var crew = new List<SpiderBrain>();
            foreach (var other in spiders)
            {
                // A boss that Stays High never dives in a rush, its own or another boss's.
                if (other == this || !other.flies || !other.IsFlying || other.anomaly || other.state == State.Dead ||
                    other.state == State.Appear || other.GoesForObject || other.StaysHigh) continue;
                if ((other.transform.position - transform.position).sqrMagnitude <= rushRange * rushRange) crew.Add(other);
            }
            if (crew.Count < 2) return;

            if (rushSound != null) PlayOne(rushSound, true);
            if (!string.IsNullOrEmpty(rushShake)) ViewShake.Send(rushShake);
            Signalled?.Invoke(this, "Rush");
            float go = Time.time + rushWarning;
            // The boss comes down with them, unless it Stays High: then its minions dive and it keeps shooting.
            if (!StaysHigh) crew.Add(this);
            foreach (var bee in crew) bee.JoinRush(go);
        }

        // Called into a rush: it climbs and hangs (one on its way down pulls back up, unless it's already winding up or
        // stinging), then comes down when the warning is over.
        private void JoinRush(float go)
        {
            // A kamikaze bee answers with a sting (the volley), never a dive, so a rush is no mass suicide; one already on
            // its kamikaze dive carries on.
            if (KamikazeMode)
            {
                if (kamikaze) return;
                rushHoldUntil = go;
                volleyAt = go + Random.Range(0f, 0.25f);
                if (!noticed) Notice(false);
                return;
            }
            rushHoldUntil = go;
            calledIn = true;
            if (!noticed) Notice(false);
            if (state == State.Chase && hasTurn)
            {
                GoHigh();
                return;
            }
            nextAttack = go + Random.Range(0f, 0.2f);
        }

        private bool IsGroundState(AnimatorStateInfo info) =>
            IsState(info, groundIdleAnimation) || IsState(info, groundWalkAnimation) || IsState(info, groundRunAnimation) ||
            IsState(info, groundAlertAnimation) || IsState(info, groundHitAnimation) ||
            attacks.Exists(a => a != null && a.usedWhen == When.Grounded && IsState(info, a.animation));

        private static bool IsState(AnimatorStateInfo info, string animation) => !string.IsNullOrEmpty(animation) && info.IsName(animation);

        // ---- Web shot ----

        private bool TryStartWebShot(float distance)
        {
            if (GoesForObject) return false;
            // A flier without its wings no longer shoots: its stings are a flying attack, on the floor it bites (play test
            // 2026-11-11: a wingless Bee_Boss_PumpkinButt still stung once from the floor).
            if (flies && grounded) return false;
            // A kamikaze bee called into a boss's rush holds its fire through the warning, then shoots with the others (the
            // volley: no waiting for its cooldown or for others to finish).
            bool volley = false;
            if (KamikazeKind)
            {
                if (Time.time < rushHoldUntil) return false;
                if (volleyAt > 0f && Time.time >= volleyAt)
                {
                    if (Time.time > volleyAt + VolleyGrace) volleyAt = 0f;
                    else volley = true;
                }
            }
            if (webBall == null || !kind.webs) return false;
            if (!volley && (Time.time < nextWeb || webShootersNow >= maxWebShooters)) return false;
            // (Too close to shoot, a barrel bee may still dive: they mostly circle closer than that.)
            if (distance < webRange.x && gang != null && flies) return CanSeePlayer() && !HoldsFire() && TryStartDive(true);
            if (distance < webRange.x || distance > webRange.y || !CanSeePlayer()) return false;
            if (volley) volleyAt = 0f;
            // The barrel bees: nobody shoots during one's dive.
            else if (gang != null && HoldsFire()) return false;
            // About one attack in Kamikaze Chance is its suicide dive instead of a sting.
            else if (KamikazeMode && (gang == null || MayKamikaze) && (ForceKamikaze || Random.value < kamikazeChance))
            {
                nextWeb = Time.time + Random.Range(webCooldown.x, Mathf.Max(webCooldown.x, webCooldown.y)) / Often;
                StartKamikaze();
                return true;
            }
            // ...and one of theirs may dive instead of shooting.
            else if (gang != null && TryStartDive(false)) return true;

            isShooting = true;
            webShootersNow++;
            webLaunched = false;
            webStart = Time.time;
            Enter(State.WebShot, webDuration);
            LockAim();
            Stop();
            Play(!string.IsNullOrEmpty(webAnimation) && HasAnimation(webAnimation) ? webAnimation : AlertLook, true);
            if (playing == webAnimation) StartMakingWeb();
            SendToOwnFsms("WebShot");
            wantsHelper = gang != null && !flies;
            return true;
        }

        // With a web animation and its bone, the ball is there from the start, growing on the bone until it's shot
        // (Times bigger than its web ball for the giant web).
        private void StartMakingWeb(float times = 1f)
        {
            if (webHold == null && !string.IsNullOrEmpty(webHoldBone) && animator != null) webHold = FindBone(animator.transform, webHoldBone);
            if (webHold == null) return;

            heldWebScale = webBall.transform.localScale * (Mathf.Clamp(Size(), 0.6f, 1.6f) * times);
            heldWeb = Instantiate(webBall, webHold.position, webHold.rotation);
            heldWeb.transform.localScale = Vector3.zero;
            if (heldWeb.TryGetComponent(out WebBall web)) web.Hold();
        }

        private static Transform FindBone(Transform under, string boneName)
        {
            if (under.name == boneName) return under;
            foreach (Transform child in under)
            {
                var found = FindBone(child, boneName);
                if (found != null) return found;
            }
            return null;
        }

        // After the Animator has posed the bone.
        private void LateUpdate()
        {
            if (grounded) ShrinkWings();
            if (flies) DropAnimationHover();
            if (state == State.Cling) PoseOnFace();
            else
            {
                // Something else took it off the face without letting go properly (even before it was ever posed there):
                // the face is free again, and it falls from there, upright.
                if (posedOnFace || clinger == this) LeaveFace();
                ShowLeap();
            }
            if (barrelDizzy) SwayDizzy();
            RareLateUpdate();
            if (roach != null) TrickLateUpdate();
            if (winging) WingsLateUpdate();
            if (gang != null) GangLateUpdate();
            if (heldWeb == null || webHold == null) return;
            heldWeb.transform.SetPositionAndRotation(webHold.position, webHold.rotation);
            float parentScale = webHold.parent != null ? Mathf.Max(0.0001f, webHold.parent.lossyScale.x) : 1f;
            heldWeb.transform.localScale = heldWebScale * Mathf.Max(0f, webHold.lossyScale.x / parentScale);
        }

        // Faces the player and spits the ball at Web Release Time, aimed a little ahead if they're moving.
        private void DoWebShot()
        {
            var target = AimFloor();
            Face(target);
            if (wantsHelper && !webLaunched) PairUp();
            if (!webLaunched && Time.time - webStart >= webReleaseTime)
            {
                // A dive has begun meanwhile (the barrel bees): this shot is off.
                if (gang != null && flies && HoldsFire())
                {
                    StopShooting();
                    Signalled?.Invoke(this, "HeldFire");
                    Enter(State.Circle, 0f);
                    return;
                }
                webLaunched = true;
                LaunchWeb();
            }
            if (Time.time < stateUntil) return;
            StopShooting();
            Enter(State.Circle, 0f);
        }

        // The giant web (Special Move) is aimed at where the player is, not ahead of them: a step aside dodges it.
        private void LaunchWeb(bool giant = false)
        {
            float size = Size();
            float speed = giant ? giantWebSpeed : webSpeed;
            // A flier shoots from where it flies, not from the floor under it (walkers have no lift).
            var mouth = transform.position + transform.forward * (0.35f * size) + Vector3.up * (0.25f * size + flyLift);
            // Lock Aim At Wind-Up: at where the player was when the shot began (not led: walking off dodges it).
            var head = aimLocked ? new Vector3(lockedFloor.x, lockedHeadY, lockedFloor.z) : player.Camera.transform.position;
            var chest = head + Vector3.down * 0.45f;
            // Ahead by the player's walking (thumbstick or arm swing), only while it moves them this very frame. The
            // Character Controller keeps its last move for as long as nothing moves it again (a shove's landing, the last
            // stick step), so on its own it sent every shot past a player who was standing still.
            var lead = !giant && !aimLocked && PlayerWalking() && player.TryGetComponent(out CharacterController playerBody) && playerBody.enabled
                ? Vector3.ProjectOnPlane(playerBody.velocity, Vector3.up)
                : Vector3.zero;
            chest += lead * ((chest - mouth).magnitude / speed);

            GameObject ball;
            if (heldWeb != null)
            {
                // Thrown from where its legs hold it, at full size.
                ball = heldWeb;
                heldWeb = null;
                mouth = ball.transform.position;
                ball.transform.localScale = heldWebScale;
            }
            else
            {
                ball = Instantiate(webBall, mouth, Quaternion.identity);
                ball.transform.localScale = webBall.transform.localScale * (Mathf.Clamp(size, 0.6f, 1.6f) * (giant ? giantWebSize : 1f));
            }
            // The giant ball sets off clear of the floor.
            if (giant && ball.TryGetComponent(out WebBall big) && mouth.y < transform.position.y + big.HitRadius + 0.05f)
            {
                mouth.y = transform.position.y + big.HitRadius + 0.05f;
                ball.transform.position = mouth;
            }
            // A ball without gravity (the bee's poison sting) flies straight at the player's chest.
            float gravity = ball.TryGetComponent(out Rigidbody ballBody) && !ballBody.useGravity ? 0f : -Physics.gravity.y;
            var velocity = WebBall.Aim(mouth, chest, speed, gravity);
            if (ball.TryGetComponent(out WebBall web))
            {
                if (giant) web.MakeGiant(specialPlayerEvent, PlayerHealthFsm, giantWebSize);
                web.Launch(velocity, transform);
                if (gang != null && !giant) WebLeft(web);
            }
            else if (ball.TryGetComponent(out Rigidbody body)) body.linearVelocity = velocity;
            // A rare one spits a fan (Rare Bugs).
            if (!giant) RareExtraWebs(mouth, chest, speed, gravity);
            if (webSound != null) PlayOne(webSound);
        }

        // Whether the thumbstick or arm swing is walking the player this very frame, with no throw carrying them. XRI
        // walks the player (order -210, then -205) before any enemy's Update, and a mover ends within a frame or two of the
        // last input (those last moves have no flat step), so only then is the Character Controller's velocity a real step.
        private static bool PlayerWalking()
        {
            if (player.TryGetComponent(out PlayerLaunch launch) && launch.Flying) return false;
            player.GetComponentsInChildren(playerMovers);
            bool walking = false;
            foreach (var mover in playerMovers)
            {
                if (mover.isActiveAndEnabled && mover.isLocomotionActive) walking = true;
            }
            playerMovers.Clear();
            return walking;
        }

        private void StopShooting()
        {
            // Interrupted (hit, killed, ...) before it was thrown: the half-made ball bursts.
            if (heldWeb != null)
            {
                if (heldWeb.TryGetComponent(out WebBall web)) web.Burst();
                else Destroy(heldWeb);
                heldWeb = null;
            }
            if (!isShooting) return;
            if (gang != null && !webLaunched) LeavePair();
            isShooting = false;
            webShootersNow = Mathf.Max(0, webShootersNow - 1);
            webFirstUntil = -1f;
            nextWeb = Time.time + Random.Range(webCooldown.x, Mathf.Max(webCooldown.x, webCooldown.y)) / Often;
        }

        // ---- Dodging ----

        // A flier dodges even without its dodge animations; once it has lost its wings it doesn't (they're flying ones).
        private bool HasDodge => (slides && !flies) || IsFlying || (!(flies && grounded) && (HasAnimationQuiet(dodgeBackAnimation) || HasAnimationQuiet(dodgeLeftAnimation) || HasAnimationQuiet(dodgeRightAnimation)));

        /// <summary>It slides (Slides on): a slime.</summary>
        public bool Slides => slides;

        /// <summary>Never notices the player by itself (a playful slime).</summary>
        public bool Peaceful
        {
            get => peaceful;
            set => peaceful = value;
        }

        /// <summary>It has noticed the player (it's after them, or whatever Go For gave it).</summary>
        public bool HasNoticed => noticed;

        /// <summary>After the player (noticed, and not sent at an object by Go For).</summary>
        public bool AfterPlayer => noticed && !GoesForObject;

        /// <summary>Sliding now.</summary>
        public bool IsSliding => sliding && state == State.Dodge;

        /// <summary>Slides on, its slide cooldown over, and free to go (idle, wandering, chasing, circling or backing off).</summary>
        public bool CanSlide => slides && !flies && state != State.Dead && !Holding && Time.time >= nextDodge &&
                                (state == State.Idle || state == State.Wander || state == State.Chase || state == State.Circle ||
                                 state == State.Retreat);

        /// <summary>
        /// Sends it sliding that way, Slide Distance times Distance Times metres (when it Can Slide and the NavMesh has room
        /// that way). True if it went.
        /// </summary>
        public bool Slide(Vector3 direction, float distanceTimes = 1f)
        {
            if (!CanSlide || agent == null || !agent.isOnNavMesh) return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return false;
            direction.Normalize();
            float distance = slideDistance * Mathf.Max(0.3f, distanceTimes);
            if (!HasRoom(direction, distance)) return false;
            StartSlide(direction, distance);
            return true;
        }

        // Flat out that way (Slime Body squashes it on "Dodge"), its cooldown starting now.
        private void StartSlide(Vector3 direction, float distance)
        {
            sliding = true;
            slideHit = false;
            dodgeVelocity = direction * (distance / slideSeconds);
            nextDodge = Time.time + slideCooldown;
            Enter(State.Dodge, slideSeconds);
            Stop();
            transform.rotation = Quaternion.LookRotation(direction);
            SendToOwnFsms("Dodge");
        }

        // A slide that runs into the player hits them once (Slide Hit Event) and pushes them on, the way it slides.
        private void SlideIntoPlayer()
        {
            if (slideHit || player == null) return;
            float size = Size();
            var middle = transform.position + Vector3.up * (0.3f * size);
            if (!ReachesBody(middle, 0.35f * size + 0.1f)) return;
            slideHit = true;
            if (!string.IsNullOrEmpty(slideHitEvent))
            {
                DamageVignette.HitFrom(transform);
                SendToPlayer(slideHitEvent);
            }
            if (slidePush.y > 0f || slidePush.x > 0f)
                Game.Combat.PlayerLaunch.Launch(PlayerFloor() - dodgeVelocity.normalized, slidePush.x, slidePush.y, false);
            SendToOwnFsms("SlideHit");
        }

        // About 30 times a second while it could dodge: is a swing or something thrown about to reach it? Hands and
        // held weapons are tracked by how fast they move; flying things by their velocity.
        private void ScanThreats()
        {
            nextThreatScan = Time.time + 0.033f;
            bool canDodge = !kamikaze && noticed && Time.time >= nextDodge && kind.dodgeChance > 0f && HasDodge &&
                            (state == State.Chase || state == State.Circle || state == State.Prepare || state == State.Retreat) &&
                            PlayerDistance() < 8f;
            // A feinting flier on its way in (or winding up) watches for the swing it's baiting.
            bool canFeint = feinting && IsFlying && hasTurn && noticed && (state == State.Chase || state == State.Prepare);
            float elapsed = lastThreatScan < 0f ? 0f : Time.time - lastThreatScan;
            lastThreatScan = Time.time;
            bool measure = (canDodge || canFeint) && elapsed > 0.001f && elapsed < 0.12f;

            float size = Size();
            var center = transform.position + Vector3.up * (0.2f * size + flyLift + leapLift);
            if (hands.Count == 0) FindHands();

            Vector3 threatVelocity = Vector3.zero, threatPoint = Vector3.zero;
            bool melee = false, found = false;
            foreach (var hand in hands)
            {
                if (hand == null) continue;
                var point = HandPoint(hand);
                if (measure && lastThreatPoints.TryGetValue(hand, out var before))
                {
                    var velocity = (point - before) / elapsed;
                    if (velocity.magnitude >= swingSpeed && WillPass(point - center, velocity, 0.6f + 0.3f * size, 0.25f))
                    {
                        found = melee = true;
                        threatVelocity = velocity;
                        threatPoint = point;
                    }
                }
                lastThreatPoints[hand] = point;
            }

            if (!found && canDodge)
            {
                int count = Physics.OverlapSphereNonAlloc(center, 4f, nearby, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count && !found; i++)
                {
                    var flyer = nearby[i].attachedRigidbody;
                    if (flyer == null || flyer.isKinematic || flyer.transform.IsChildOf(transform) || flyer.GetComponent<NavMeshAgent>() != null) continue;
                    var velocity = flyer.linearVelocity;
                    if (velocity.magnitude >= throwSpeed && WillPass(flyer.worldCenterOfMass - center, velocity, 0.45f + 0.25f * size, 0.45f))
                    {
                        found = true;
                        threatVelocity = velocity;
                        threatPoint = flyer.worldCenterOfMass;
                    }
                }
            }

            if (!found || !measure) return;
            // The feint pays off: swung at, it always pulls up, then strikes back while the arm is out.
            if (canFeint && melee)
            {
                feinting = false;
                StartDodge(threatPoint - center, threatVelocity, true);
                if (state == State.Dodge)
                {
                    strikeBack = true;
                    Signalled?.Invoke(this, "Feint");
                    return;
                }
            }
            if (!canDodge) return;
            // One roll per threat: if it doesn't dodge this one, it doesn't keep trying for the same swing.
            nextDodge = Time.time + 0.6f;
            if (Random.value > kind.dodgeChance) return;
            StartDodge(threatPoint - center, threatVelocity, melee);
        }

        // Whether something at 'offset' (from its middle) moving at 'velocity' comes within 'reach' in the next 'within' seconds.
        private static bool WillPass(Vector3 offset, Vector3 velocity, float reach, float within)
        {
            float speed2 = velocity.sqrMagnitude;
            if (speed2 < 0.0001f || Vector3.Dot(offset, velocity) >= 0f) return false;
            float t = Mathf.Clamp(-Vector3.Dot(offset, velocity) / speed2, 0f, within);
            return (offset + velocity * t).sqrMagnitude <= reach * reach;
        }

        // A sideways swing: hop back, out of reach. An overhead smash, a stab, or something thrown: hop to the side,
        // away from its path. A side with no room (a wall, the NavMesh edge) is swapped for the other side, then back.
        private void StartDodge(Vector3 offset, Vector3 velocity, bool melee)
        {
            var flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            var back = transform.position - PlayerFloor();
            back.y = 0f;
            back = back.sqrMagnitude > 0.0001f ? back.normalized : -transform.forward;

            bool side = !melee || -velocity.y > flat.magnitude || Vector3.Angle(flat, -Vector3.ProjectOnPlane(offset, Vector3.up)) < 35f;
            var across = flat.sqrMagnitude > 0.0001f ? Vector3.Cross(Vector3.up, flat.normalized) : transform.right;
            // Away from the side its path passes on.
            var passes = Vector3.ProjectOnPlane(offset + velocity * Mathf.Clamp(-Vector3.Dot(offset, velocity) / Mathf.Max(velocity.sqrMagnitude, 0.0001f), 0f, 0.45f), Vector3.up);
            float sign = Vector3.Dot(passes, across) > 0f ? -1f : 1f;
            if (Mathf.Abs(Vector3.Dot(passes, across)) < 0.05f) sign = Random.value < 0.5f ? -1f : 1f;

            var choices = side
                ? new[] { across * sign, -across * sign, back }
                : new[] { back, across * sign, -across * sign };
            foreach (var direction in choices)
            {
                // A slime's dodge is a slide (no animations needed).
                if (slides && !flies)
                {
                    if (!HasRoom(direction, slideDistance)) continue;
                    StartSlide(direction, slideDistance);
                    return;
                }
                var animation = DodgeAnimationFor(direction);
                // A flier without its dodge animations darts away on its fly animation (never forwards).
                if (animation == null && IsFlying && Vector3.Dot(direction, transform.forward) < 0.7f) animation = RunLook;
                if (animation == null || !HasRoom(direction)) continue;

                dodgeVelocity = direction * (dodgeDistance / dodgeSeconds);
                nextDodge = Time.time + dodgeCooldown;
                Enter(State.Dodge, dodgeSeconds);
                Stop();
                Play(animation, true);
                SendToOwnFsms("Dodge");
                return;
            }
        }

        private void DoDodge()
        {
            agent.Move(dodgeVelocity * Time.deltaTime);
            if (sliding) SlideIntoPlayer();
            if (Time.time < stateUntil) return;
            if (sliding)
            {
                sliding = false;
                // A playful slime (or one that hasn't noticed anyone) goes back to playing.
                if (!noticed)
                {
                    Enter(State.Idle, Random.Range(0.4f, 1.2f));
                    return;
                }
            }
            if (IsFlying)
            {
                // A feint's pull-up: straight back down at the player, keeping its turn, with a quick wind-up.
                if (strikeBack && hasTurn)
                {
                    strikeBack = false;
                    quickWindUp = true;
                    Enter(State.Chase, 0f);
                    return;
                }
                GoHigh();
                return;
            }
            Enter(hasTurn ? State.Chase : State.Circle, 0f);
        }

        // The animation for hopping that way, judged from where it faces: back, left or right. Null if none fits.
        private string DodgeAnimationFor(Vector3 direction)
        {
            var local = transform.InverseTransformDirection(direction);
            if (Mathf.Abs(local.x) >= Mathf.Abs(local.z))
                return local.x > 0f ? Usable(dodgeRightAnimation) : Usable(dodgeLeftAnimation);
            return local.z < 0f ? Usable(dodgeBackAnimation) : null;
        }

        private string Usable(string animation)
        {
            return HasAnimationQuiet(animation) ? animation : null;
        }

        private bool HasRoom(Vector3 direction) => HasRoom(direction, dodgeDistance);

        private bool HasRoom(Vector3 direction, float distance)
        {
            var from = transform.position;
            return !NavMesh.Raycast(from, from + direction * distance, out var hit, NavMesh.AllAreas) || hit.distance >= distance * 0.7f;
        }

        private void FindHands()
        {
            foreach (var hand in player.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(true)) hands.Add(hand.transform);
        }

        // The hand, or what it holds (a weapon reaches further than the hand).
        private static Vector3 HandPoint(Transform hand)
        {
            if (hand.TryGetComponent(out UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor interactor) && interactor.hasSelection &&
                interactor.firstInteractableSelected is Component held && held != null)
                return held.TryGetComponent(out Rigidbody body) ? body.worldCenterOfMass : held.transform.position;
            return hand.position;
        }

        // ---- Hits and death ----

        /// <summary>
        /// Asked before anything stops it for this many seconds (its flinch, and Enemy Hit Damage's knock-backs and
        /// knock-outs). Without a Stun Guard always yes. With one: no while the guard is up; otherwise yes, and the guard
        /// then lasts until Stun Guard Seconds after that stop ends. Everything one hit does (its knock-back and its
        /// flinch) happens in one frame and counts as one stop: the longest of them sets the guard. A boss low on health
        /// often shrugs a hit off (Hit Settings > Low Health Stun Chance).
        /// </summary>
        public bool TryStun(float seconds)
        {
            // Nothing stops its special move (hits still hurt).
            if (state == State.Special || Unstoppable) return false;
            if (state == State.Dead) return true;
            // Running off after a stun-lock fart: nothing stops it.
            if (Time.time < escapeUntil) return false;
            bool sameHit = stunFrame == Time.frameCount;
            if (sameHit && stunResisted) return false;
            // Low on health, a mini boss is stunned only now and then (user, 2026-11-10: below 40%). One roll per hit, so
            // its knock-back and flinch agree; a hit it shrugs off still starts its Stun Guard, or fast punches would
            // roll again on every hit and the chance would hardly matter.
            // Stun cap: a stop already running isn't started again or made longer by a later hit.
            if (!sameHit && CapsStun && stunActive) return false;
            if (!sameHit && Time.time >= stunGuardUntil && IsBoss && !anomaly && health != null)
            {
                stunFrame = Time.frameCount;
                stunResisted = HitSettings.Shared.ResistsStun(health.Value / startHealth);
                if (stunResisted)
                {
                    stunGuardUntil = Time.time + stunGuardSeconds;
                    return false;
                }
            }
            if (stunGuardSeconds <= 0f)
            {
                if (!sameHit) NoteStop();
                return true;
            }
            if (!sameHit && Time.time < stunGuardUntil) return false;
            if (!sameHit && CapsStun)
            {
                stunActive = true;
                stunCapUntil = Time.time + maxStunSeconds;
            }
            // (With a Stun Cap this guess is replaced when it's really back on its feet: UpdateStunRecovery.)
            float until = Time.time + Mathf.Min(Mathf.Max(0f, seconds), StunLeft) + stunGuardSeconds;
            stunGuardUntil = sameHit ? Mathf.Max(stunGuardUntil, until) : until;
            if (!sameHit) NoteStop();
            stunFrame = Time.frameCount;
            stunResisted = false;
            return true;
        }

        // Stun cap: the stop is over once its knock-back, flinch and freeze all are (or a moment after its cap, whatever
        // still runs); then its full Stun Guard starts, once.
        private void UpdateStunRecovery()
        {
            bool knocked = (knockback != null || TryGetComponent(out knockback)) && knockback.IsKnockedBack;
            bool flinching = state == State.Flinch && Time.time < stateUntil;
            bool frozen = (freezer != null || TryGetComponent(out freezer)) && freezer.FrozenUntil > Time.time;
            if ((knocked || flinching || frozen) && Time.time < stunCapUntil + 0.25f) return;
            stunActive = false;
            stunGuardUntil = Time.time + stunGuardSeconds;
        }

        // ---- Stun-lock escape (user 2026-12-17: "when enemy mini bosses feel like getting stun locks, make them fart
        // black smoke and run away or at least try to"; numbers in Hit Settings) ----

        private bool CountsStunLock => IsBoss && HitSettings.Shared.StunLockEscape;

        // A new stop (a flinch or knock-back that one hit gave it).
        private void NoteStop()
        {
            if (CountsStunLock) lockStops.Add(Time.time);
        }

        // Too many stops or hits lately, and not just after another escape.
        private bool StunLocked()
        {
            var s = HitSettings.Shared;
            float since = Time.time - s.StunLockWindow;
            lockStops.RemoveAll(t => t < since);
            lockHits.RemoveAll(t => t < since);
            return Time.time >= nextEscape && (lockStops.Count >= s.StunLockStops || lockHits.Count >= s.StunLockHits);
        }

        // It farts a black cloud towards the player (where its back end ends up once it turns) and runs off; nothing
        // stops it for Stun Lock Run Seconds (hits still hurt). With no NavMesh under it, only the fart (it tried).
        private void StunEscape()
        {
            var s = HitSettings.Shared;
            lockHits.Clear();
            lockStops.Clear();
            escapeUntil = Time.time + s.StunLockRunSeconds;
            nextEscape = escapeUntil + s.StunLockCooldown;
            GiveUpTurn();
            StopShooting();
            Stop();
            float size = Size();
            var toPlayer = PlayerFloor() - transform.position;
            toPlayer.y = 0f;
            var away = toPlayer.sqrMagnitude > 0.01f ? -toPlayer.normalized : -transform.forward;
            if (s.StunLockSmoke != null)
                EffectPool.Play(s.StunLockSmoke, transform.position - away * (0.35f * size) + Vector3.up * (0.2f * size),
                    s.StunLockSmokeSize * size);
            if (s.StunLockSound != null) PlayOne(s.StunLockSound, true);
            else PlayOne(hitSounds, true);
            if (agent != null && agent.isOnNavMesh &&
                NavMesh.SamplePosition(transform.position + away * s.StunLockRunDistance, out var hit, 3f, NavMesh.AllAreas))
                GoTo(hit.position, RunSpeed * s.StunLockRunSpeed, true);
            Enter(State.Flee, s.StunLockRunSeconds);
            SendToOwnFsms("Flee");
        }

        private void OnAnyHit(EnemyHitDamage enemy, HitResult hit)
        {
            // Switched off (merging into a fat bug, hiding in a pumpkin, dead): its legs are off too, nothing to do.
            if (!enabled) return;
            if (enemy == null || enemy.gameObject != gameObject || state == State.Dead) return;
            // A kamikaze bee swatted out of its dive by the player dies there the normal way (their EXP, no blast). A knock
            // the player didn't make only stops the dive, as any hit stops a sting (below).
            if (kamikaze && enemy.LastHitByPlayer)
            {
                EndKamikaze();
                PlayOne(hitSounds, true);
                Signalled?.Invoke(this, "KamikazeSwatted");
                if (health != null && health.Value > 0f) health.Value = 0f;
                return;
            }
            bool onItsBack = roach != null && HitItsBack(enemy);
            // Any hit knocks it off the face, whatever else it shrugs off.
            if (state == State.Cling) LetGo(true);
            // Hit while it plays dead: it always flinches, and the game is up.
            if (state == State.PlayDead) nextFlinch = 0f;

            if (hitEffect != null) hitEffect.SetActive(true);
            PlayOne(hitSounds, true);
            // Dizzy out of its barrel: it shows, and it sits there as long as before.
            if (barrelDizzy)
            {
                HitWhileDizzy();
                return;
            }
            if (errand != null && HitOnErrand(enemy)) return;
            // Hit while it held off: it comes now.
            holdUntil = 0f;
            if (!noticed) Notice(true);
            // A roach's back breaks, or it's on its wings already.
            if (roach != null && HitShell(enemy, hit, onItsBack)) return;
            // Running off after a stun-lock fart: hits hurt, nothing stops it.
            if (Time.time < escapeUntil) return;
            // (Stopped or guarded by an earlier hit, a capped mini boss's hits don't count: they can't break into its
            // attack with an escape.)
            bool lockCounts = CountsStunLock && !IsDying() && !StunProtected;
            if (lockCounts) lockHits.Add(Time.time);
            if (state == State.Appear || state == State.WingsOff || state == State.Special || Unstoppable) return;
            if (Time.time < nextFlinch)
            {
                if (lockCounts && StunLocked()) StunEscape();
                return;
            }
            // A boss with a Stun Guard that was stopped a moment ago shrugs this one off: it hurts, the attack goes on.
            if (!TryStun(flinchSeconds))
            {
                if (lockCounts && StunLocked())
                {
                    StunEscape();
                    return;
                }
                // Low on health it shrugs most hits off (Low Health Stun Chance), but still runs away at Flee Below
                // Health: its flee used to wait for a flinch, so a quick kill below 30% never ran (review, 2026-11-10).
                if (stunFrame == Time.frameCount && stunResisted && LowEnoughToFlee && !IsDying() && agent.isOnNavMesh)
                {
                    GiveUpTurn();
                    StopShooting();
                    Stop();
                    FleeOnce();
                }
                return;
            }
            // Stopped once too often lately: it breaks out instead of flinching again.
            if (lockCounts && StunLocked())
            {
                StunEscape();
                return;
            }

            nextFlinch = Time.time + flinchCooldown;
            GiveUpTurn();
            StopShooting();
            Enter(State.Flinch, Mathf.Min(flinchSeconds, StunLeft));
            Stop();
            Play(HitLook, true);
            SendToOwnFsms("Flinch");
        }

        // A hit too weak to hurt: it notices, flinches for a moment and is pushed back a little, then carries on (a
        // wind-up still ends in its sting). In the middle of a sting or bite only the sound: light taps can't cancel it.
        private void OnWeakHit(EnemyHitDamage enemy)
        {
            // Switched off (merging into a fat bug, hiding in a pumpkin, dead): its legs are off too, nothing to do.
            if (!enabled) return;
            // Even a tap knocks it off the face (not a rare one's: it takes a slap or a real hit).
            if (enemy != null && enemy.gameObject == gameObject && state == State.Cling)
            {
                if (!RareHoldsOn) LetGo(true);
                return;
            }
            if (enemy == null || enemy.gameObject != gameObject || state == State.Dead || weakFlinchSeconds <= 0f || barrelDizzy) return;
            if (Time.time < nextWeakFlinch) return;
            nextWeakFlinch = Time.time + Mathf.Max(0.5f, weakFlinchSeconds * 2f);

            PlayOne(hitSounds);
            // (On an errand even a tap counts for a flier; a walker shrugs it off.)
            if (errand != null)
            {
                if (flies) HitOnErrand(enemy);
                return;
            }
            holdUntil = 0f;
            if (!noticed) Notice(true);
            // A boss with a Stun Guard doesn't even jerk at a light tap (only the sound): taps can't slow it down, and
            // they don't use up its guard either.
            if (stunGuardSeconds > 0f || Unstoppable) return;
            switch (state)
            {
                case State.Appear:
                case State.Attack:
                case State.Flinch:
                case State.Dodge:
                case State.WebShot:
                case State.WingsOff:
                case State.Special:
                case State.Panic:
                case State.PlayDead:
                case State.Gang:
                case State.Winged:
                    return;
            }

            if (!weakFlinching)
            {
                resumeAgent = !agent.isStopped;
                resumeTurning = agent.updateRotation;
            }
            weakFlinching = true;
            weakFlinchState = state;
            weakFlinchUntil = Time.time + weakFlinchSeconds;
            Stop();
            weakFlinchAway = transform.position - PlayerFloor();
            weakFlinchAway.y = 0f;
            weakFlinchAway = weakFlinchAway.sqrMagnitude > 0.0001f ? weakFlinchAway.normalized : -transform.forward;
            Play(HitLook, true);
            SendToOwnFsms("WeakFlinch");
        }

        // The Health FSM leaves its first state when the spider dies or is popped by the fairy's shield.
        private bool IsDying()
        {
            if (health != null && health.Value <= 0f) return true;
            if (healthFsm == null || !healthFsm.enabled || healthFsm.Fsm == null) return false;
            var current = healthFsm.ActiveStateName;
            return !string.IsNullOrEmpty(current) && current != healthFsm.Fsm.StartState;
        }

        // The Health FSM plays the death; the brain only lets go.
        private void Die()
        {
            // Killed on the player's face: it falls from there.
            if (state == State.Cling) LetGo(false);
            if (anomaly && state != State.Dead) AnomalyKilled();
            if (kindName == SizeClass.Boss && !anomaly && state != State.Dead) BossKilled();
            if (gang != null) DiedInGang();
            bool flattened = state != State.Dead && FlattenIfStamped();
            // Beaten before its bomb went off: defused.
            if (bombAt >= 0f)
            {
                StopBomb();
                SendToOwnFsms("BombDefused");
            }
            EndDizzy();
            state = State.Dead;
            DiedInTrick(flattened);
            WingsDied();
            GiveUpTurn();
            StopShooting();
            Stop();
            if (animator != null) animator.speed = 1f;
            // Squashed flat it stays as it stood (user, 2026-11-03): its pose is held, so no death animation (its own or
            // the Health FSM's) turns it over onto its back.
            if (flattened) HoldPose();
            else if (HasAnimationQuiet(deathAnimation)) Play(deathAnimation, true);
            if (leapLift > 0f || flyLift > 0f)
            {
                leapFallSpeed = 0f;
                StartCoroutine(FallWhenDead());
            }
            // Came back as a chaos one: that one sets its flags when it dies (the stage waits for it too).
            if (rebornAs == null)
            {
                foreach (var flag in setOnDeath)
                {
                    if (flag != null && !string.IsNullOrEmpty(flag.boolName)) GameStages.SetFsmBool(flag.globalObject, flag.fsm, flag.boolName, flag.value, this);
                }
            }
            StopChaosAura();
            RareGone();
            SendToOwnFsms("Died");
            enabled = false;
        }

        // ---- Chaos rebirth (Mini Boss Chaos, user 2026-11-19) ----

        // Its blow on the player lands now (a bite, a charge, a bomb, its web ball or sting): it has hurt them, so it won't
        // come back as a chaos one; a chaos one's blows do Damage Times as much (on top of Share, e.g. a fist block's).
        private void LandOnPlayer(float share = 1f)
        {
            hurtPlayer = true;
            var settings = chaos ? MiniBossChaos.Settings : null;
            if (settings != null) share *= settings.DamageTimes;
            share *= RareDamageTimes * defenceHurt;
            if (!Mathf.Approximately(share, 1f)) PlayerDamageShare.Next(share, defenceHurt);
        }

        /// <summary>Its web ball or sting hit the player (Web Ball tells its shooter).</summary>
        public void ShotLanded() => LandOnPlayer(BiteShare());

        // The share of a bite's damage its size asks for (Damage Times, user 2026-12-04), and the part of the player's
        // Toughness it gets through (Toughness Pierce): the PlayerHealth FSM cuts every hit by Toughness, so the share also
        // gives back what the bite pierces. E.g. Toughness 20 points (only 20% of a hit left), pierce 0.5: the bite keeps
        // 60%, so the share is x3.
        private float BiteShare()
        {
            if (kind == null) return 1f;
            float share = kind.DamageTimes;
            if (kind.toughnessPierce > 0f)
            {
                float cut = Game.Leveling.PlayerLevel.DamageShare;
                if (cut > 0.01f && cut < 1f) share *= Mathf.Lerp(cut, 1f, Mathf.Clamp01(kind.toughnessPierce)) / cut;
            }
            return share;
        }

        // Its health ran out (Enemy Hit Damage's Died: the moment the killing blow lands, before anything waiting for it
        // looks again). A mini boss the player beat without it ever hurting them comes back at once, Chance of the time, as
        // its chaos version, which takes over what waited for this one: its death flags (this one sets none), its waves, a
        // Flag When All Gone, and its name (a swarm counts its bosses by name). Not for a chaos one, nor one the player
        // didn't kill (a fall, a crush, a stage clean-up).
        private void OnEnemyDied(EnemyHitDamage enemy)
        {
            if (enemy == null || enemy.gameObject != gameObject || rebornAs != null) return;
            // A rare one drops its candies (Rare Bugs).
            RareDied(enemy);
            if (kindName != SizeClass.Boss || anomaly || chaos || giant || hurtPlayer || !enemy.KilledByPlayer || enemy.noReward) return;
            var settings = MiniBossChaos.Settings;
            if (settings == null) return;
            if (!ForceNextChaosRebirth && (settings.Chance <= 0f || Random.value >= settings.Chance)) return;
            var prefab = settings.PrefabFor(name);
            if (prefab == null) return;
            ForceNextChaosRebirth = false;
            var at = transform.position;
            if (NavMesh.SamplePosition(at, out var floor, 2f, NavMesh.AllAreas)) at = floor.position;
            var born = Instantiate(prefab, at, transform.rotation, transform.parent);
            born.name = prefab.name + "(Clone)";
            rebornAs = born;
            if (born.TryGetComponent(out SpiderBrain brain))
            {
                brain.chaosPending = true;
                brain.setOnDeath = new List<DeathFlag>(setOnDeath);
                brain.ComeAtOnce();
            }
            rebirthSpawners.Clear();
            EnemyWave.SpawnersOf(gameObject, rebirthSpawners);
            foreach (var spawner in rebirthSpawners) EnemyWave.Add(spawner, born);
            FlagWhenAllGone.Replace(gameObject, born);
            // It counts at once (the answer doesn't matter: it comes back anyway).
            EnemyLimit.TryTakeSlot();
            settings.PlayRebirth(at, Size());
        }

        // Killed too fast (user, 2026-11-20: "when kill it too fast, the health of miniboss never drop to 0, it stops at 1,
        // 1 more hit and it gone, 50% chance to turn chaos at that stage, recover full health"): the player's blow that would
        // kill a mini boss within Fast Kill Seconds of first hurting it leaves it on 1 health (once); Fast Kill Chance of
        // the time it turns chaos right there, with its full health times Health Times. Not a chaos one, an anomaly, a slime.
        private bool spared;

        private bool SpareTooFastKill(EnemyHitDamage hits)
        {
            if (spared || chaos || giant || anomaly || kindName != SizeClass.Boss || hits.FirstHurtByPlayerAt < 0f) return false;
            var settings = MiniBossChaos.Settings;
            if (settings == null || settings.PrefabFor(name) == null || Time.time - hits.FirstHurtByPlayerAt >= settings.FastKillSeconds) return false;
            spared = true;
            bool turns = ForceNextChaosRebirth || (settings.FastKillChance > 0f && Random.value < settings.FastKillChance);
            Debug.Log($"[Mini Boss Chaos] {name} killed in {Time.time - hits.FirstHurtByPlayerAt:F1} s: too fast, left on 1 health" + (turns ? ", turns chaos" : ""));
            if (!turns) return true;
            ForceNextChaosRebirth = false;
            if (health != null) health.Value = startHealth;
            BecomeChaos();
            settings.PlayRebirth(transform.position, Size());
            return true;
        }

        // Made a chaos one (it came back): Health Times the health, Damage Times its blows (Land On Player), EXP Times the
        // EXP, and the red aura round its body.
        private void BecomeChaos()
        {
            chaosPending = false;
            var settings = MiniBossChaos.Settings;
            if (settings == null) return;
            chaos = true;
            if (health != null)
            {
                health.Value = Mathf.Round(health.Value * settings.HealthTimes);
                startHealth = Mathf.Max(health.Value, 0.01f);
            }
            if (TryGetComponent(out EnemyHitDamage hits)) hits.Exp = Mathf.FloorToInt(hits.Exp * settings.ExpTimes + 0.5f);
            MakeChaosAura(settings);
        }

        // The aura (made for a thing 1 m across, like the chaos pumpkins') round its body, on its model so it rises with a
        // flier and grows with it, Aura Width of its body wide.
        private void MakeChaosAura(MiniBossChaos settings)
        {
            if (settings.Aura == null) return;
            var holder = models != null ? models : transform;
            var body = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)) continue;
                if (any) body.Encapsulate(r.bounds);
                else body = r.bounds;
                any = true;
            }
            float across = any ? Mathf.Max(body.size.x, body.size.z) : 1f;
            chaosAura = Instantiate(settings.Aura, holder);
            chaosAura.name = "Chaos_Aura";
            var t = chaosAura.transform;
            t.position = any ? body.center : holder.position;
            // Upright, so its wisps rise.
            t.rotation = Quaternion.identity;
            t.localScale = Vector3.one * (across * settings.AuraWidth / Mathf.Max(0.0001f, Mathf.Abs(holder.lossyScale.x)));
        }

        // A chaos one's aura fades out as it dies (no new wisps).
        private void StopChaosAura()
        {
            if (chaosAura == null) return;
            foreach (var system in chaosAura.GetComponentsInChildren<ParticleSystem>())
                system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // ---- Taking turns ----

        private bool TryTakeTurn()
        {
            if (hasTurn) return true;
            if (Time.time < nextAttack || HoldsForWeb) return false;
            // Hanging for a boss's rush: everyone comes down together when it's over.
            if (Time.time < rushHoldUntil) return false;
            // A flier (with or without its wings) doesn't wait for a turn, and doesn't take one from the walkers. Nor does a
            // boss (only the mini bosses are Boss size), so the minions it calls can't crowd it out of attacking, nor the
            // big boss's bugs (Boss Minion: they attack non-stop).
            // A rare one doesn't wait either (Rare Bugs).
            if (flies || kindName == SizeClass.Boss || bossMinion || RareSkipsQueue)
            {
                // A kamikaze bee never dives the usual way: its one dive comes from its sting roll (Try Start Web Shot).
                if (KamikazeMode) return false;
                hasTurn = true;
                turnCounted = false;
                if (IsFlying) StartDive();
                return true;
            }
            // Brave in numbers: no queue, everyone may come.
            if (Brave && !coordinated)
            {
                hasTurn = true;
                turnCounted = false;
                return true;
            }
            // (After a win: at a player stuck in a web one at a time, and one of a planned move with one other at most.)
            int most = tactic > 0 && Game.Locomotion.PlayerWeb.Locked ? 1 : coordinated ? 2 : maxAttackers;
            if (attackersNow >= Mathf.Min(most, maxAttackers)) return false;
            hasTurn = true;
            turnCounted = true;
            attackersNow++;
            return true;
        }

        private void GiveUpTurn()
        {
            // A kamikaze dive given up (a hit, lost wings, calming down, losing its nerve, dying) is over without a blast.
            EndKamikaze();
            if (gang != null) LeaveDive();
            if (hasTurn) LeavePlans();
            if (!hasTurn) return;
            hasTurn = false;
            if (turnCounted) attackersNow = Mathf.Max(0, attackersNow - 1);
            turnCounted = false;
        }

        // ---- Bravery in numbers ----

        // Its kind are brave now (more than Brave Above of them about): it doesn't wait for a turn.
        private bool Brave => CountsForCourage && courage.TryGetValue(kindTag, out var kind) && kind.brave;

        // Counted among its kind: alive and about, not a boss, a fat one out of a bug merge (it never loses its nerve as
        // its crowd goes into it), the white bug, hiding in a pumpkin or after something else.
        private bool CountsForCourage =>
            !string.IsNullOrEmpty(kindTag) && kindName != SizeClass.Boss && !merged && !anomaly && !GoesForObject &&
            state != State.Dead && state != State.Hide;

        // Once a frame (by whichever bug comes first) every kind is counted: more than Brave Above and they get brave; brave
        // at least Brave At Least seconds and down to fewer than Lose Nerve Below, the rest lose their nerve.
        private void UpdateCourage()
        {
            if (courageFrame == Time.frameCount) return;
            courageFrame = Time.frameCount;
            foreach (var kind in courage.Values) kind.count = 0;
            foreach (var bug in spiders)
            {
                if (bug == null || !bug.CountsForCourage) continue;
                if (!courage.TryGetValue(bug.kindTag, out var kind)) courage[bug.kindTag] = kind = new Courage();
                kind.count++;
            }
            foreach (var pair in courage)
            {
                var kind = pair.Value;
                if (!kind.brave)
                {
                    if (kind.count <= braveAbove) continue;
                    kind.brave = true;
                    kind.since = Time.time;
                    Debug.Log($"[Spider Brain] {pair.Key}: brave in numbers ({kind.count}).");
                    continue;
                }
                if (kind.count == 0)
                {
                    kind.brave = false;
                    continue;
                }
                if (Time.time - kind.since < braveAtLeast || kind.count >= loseNerveBelow) continue;
                kind.brave = false;
                Debug.Log($"[Spider Brain] {pair.Key}: lost their nerve ({kind.count} left).");
                LoseNerve(pair.Key);
            }
        }

        // The few left of a brave crowd run off, then come back as usual (Flee Seconds), waiting for their turns again.
        private static void LoseNerve(string kindTag)
        {
            foreach (var bug in spiders.ToArray())
            {
                // A rare one never loses its nerve.
                if (bug == null || bug.kindTag != kindTag || !bug.CountsForCourage || bug.rare) continue;
                bug.GiveUpTurn();
                switch (bug.state)
                {
                    case State.Idle:
                    case State.Wander:
                    case State.Notice:
                    case State.Chase:
                    case State.Circle:
                    case State.Prepare:
                    case State.Retreat:
                        break;
                    default:
                        continue;
                }
                bug.StopShooting();
                bug.StartFlee();
            }
        }

        // Killed by a hit that came down on it from above (a swing, a stamp) while it was on the ground: it's squashed flat
        // and wide, and stays so while its death plays out. Its model is squashed, not the whole bug, so the death's own
        // shrink keeps the shape. True if it was.
        private bool FlattenIfStamped()
        {
            if (IsFlying || leapLift > 0.02f || state == State.Cling || state == State.Hide) return false;
            if (!TryGetComponent(out EnemyHitDamage hurt) || !hurt.LastHurtFromAbove || Time.time - hurt.LastHurtAt > FlatHitSeconds) return false;
            var squash = animator != null && animator.transform != transform && animator.transform.IsChildOf(transform) ? animator.transform : transform;
            StartCoroutine(Flatten(squash));
            PlaySquash(PickSquash(squashSounds, ref lastSquash), squashVolume);
            if (squashExtras.Length > 0 && Random.value < squashExtraChance) PlaySquash(PickSquash(squashExtras, ref lastSquashExtra), squashVolume * 0.8f);
            return true;
        }

        // One at random, not the one played last (when there's another).
        private static AudioClip PickSquash(AudioClip[] clips, ref AudioClip last)
        {
            if (clips == null || clips.Length == 0) return null;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip == last && clips.Length > 1) clip = clips[(Array.IndexOf(clips, clip) + Random.Range(1, clips.Length)) % clips.Length];
            last = clip;
            return clip;
        }

        // From where it was squashed, heard like its own sounds (its speaker's 3D settings), on a speaker of its own that
        // outlives the bug: its body is gone before a long squash ends.
        private void PlaySquash(AudioClip clip, float loudness)
        {
            if (clip == null) return;
            var go = new GameObject("Squash Sound");
            go.transform.position = transform.position;
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            if (speaker != null)
            {
                source.spatialBlend = speaker.spatialBlend;
                source.rolloffMode = speaker.rolloffMode;
                source.minDistance = speaker.minDistance;
                source.maxDistance = speaker.maxDistance;
                source.dopplerLevel = speaker.dopplerLevel;
                source.outputAudioMixerGroup = speaker.outputAudioMixerGroup;
            }
            source.clip = clip;
            source.volume = loudness;
            source.pitch = Random.Range(squashPitch.x, squashPitch.y);
            source.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, source.pitch) + 0.1f);
        }

        // Its body stays in the pose it had when it was squashed: every Animator on it stops where it is.
        private void HoldPose()
        {
            foreach (var each in GetComponentsInChildren<Animator>()) each.enabled = false;
        }

        private static System.Collections.IEnumerator Flatten(Transform squash)
        {
            var from = squash.localScale;
            var to = new Vector3(from.x * FlatWidth, from.y * FlatHeight, from.z * FlatWidth);
            for (float t = 0f; t < FlatSeconds && squash != null; t += Time.deltaTime)
            {
                squash.localScale = Vector3.Lerp(from, to, t / FlatSeconds);
                yield return null;
            }
            if (squash != null) squash.localScale = to;
        }

        private AttackMove PickAttack(float distance)
        {
            float total = 0f;
            foreach (var attack in attacks)
            {
                if (Fits(attack, distance)) total += attack.weight;
            }
            if (total <= 0f) return null;

            float roll = Random.value * total;
            foreach (var attack in attacks)
            {
                if (!Fits(attack, distance)) continue;
                roll -= attack.weight;
                if (roll <= 0f) return attack;
            }
            return null;
        }

        private bool Fits(AttackMove attack, float distance)
        {
            // An attack whose animation isn't in the Animator yet is left out (a face leap without its animation would
            // just float up in whatever pose it's in). A brain with no Animator at all (a puppet moved by code, e.g. the
            // PlayGround's slimes: Slime Body) uses every attack.
            float extra = attack != null && !attack.leapToFace ? HomingExtra : 0f;
            return attack != null && attack.weight > 0f && distance >= attack.minDistance && distance <= attack.maxDistance + extra &&
                   distance <= Reachable(attack) + extra && UsedByMe(attack) && UsedNow(attack) &&
                   (animator == null || HasAnimationQuiet(attack.animation));
        }

        private bool UsedNow(AttackMove attack)
        {
            if (!flies || attack.usedWhen == When.Always) return true;
            if (attack.usedWhen == When.Grounded) return grounded;
            // A flying attack stands in on the ground until a ground attack's animation is made.
            return !grounded || !attacks.Exists(a => a != null && a.usedWhen == When.Grounded && a.weight > 0f && UsedByMe(a) && HasAnimationQuiet(a.animation));
        }

        // The furthest the player can be for this attack to land: its hop, then its reach and bite at this size, then
        // the player's body. A short hop isn't picked from too far (it closes in and tries again).
        private float Reachable(AttackMove attack)
        {
            return attack.lunge + (attack.reach + attack.biteRadius) * Size() + playerBodyRadius;
        }

        private bool UsedByMe(AttackMove attack)
        {
            var mine = kindName switch
            {
                SizeClass.Small => Sizes.Small,
                SizeClass.Boss => Sizes.Boss,
                _ => Sizes.Normal,
            };
            // Nothing ticked counts as everyone, so an attack is never left unused by mistake.
            return attack.usedBy == 0 || (attack.usedBy & mine) != 0;
        }

        // Close enough that its longest hop still puts its mouth on the player: a small spider, with its short reach,
        // comes in closer before winding up.
        private float WindUpDistance()
        {
            float hop = 0f, reach = 0f;
            foreach (var attack in attacks)
            {
                if (attack == null || attack.weight <= 0f || !UsedByMe(attack)) continue;
                hop = Mathf.Max(hop, attack.lunge);
                reach = Mathf.Max(reach, attack.reach);
            }
            return Mathf.Min(attackRange, hop * 0.85f + reach * Size());
        }

        // ---- Moving and looks ----

        private void Run(Vector3 point, float speedShare = 1f)
        {
            // Skittering: bursts of running with tiny stops in between. A mini boss runs straight at the player.
            bool skitters = skitter && !IsFlying && !Aggressive;
            if (skitters && Time.time >= burstUntil)
            {
                pausing = !pausing;
                burstUntil = Time.time + (pausing ? Random.Range(pauseSeconds.x, pauseSeconds.y) : Random.Range(burstSeconds.x, burstSeconds.y));
            }
            if (skitters && pausing)
            {
                Stop();
                Play(IdleLook);
                return;
            }

            if (Time.time >= nextRepath || agent.isStopped)
            {
                nextRepath = Time.time + RepathEvery;
                GoTo(point, RunSpeed * speedShare, true);
            }
            PlayMoving(RunLook, noticed);
        }

        // Its walk or run while it really moves. Standing still for a moment instead (it can't get any closer to the
        // player, e.g. they stand where it can't go, or it's boxed in by the others) it shows its idle, facing the
        // player if it has seen them, and runs again the moment it moves. A flier in the air keeps flying.
        private void PlayMoving(string look, bool facePlayer)
        {
            if (Time.time >= movedCheckAt)
            {
                var step = transform.position - movedFrom;
                step.y = 0f;
                movedLately = step.magnitude;
                movedFrom = transform.position;
                movedCheckAt = Time.time + StillWindow;
            }
            bool moving = IsFlying || agent.velocity.sqrMagnitude >= MovingSpeed * MovingSpeed || movedLately >= StillDistance;
            if (moving) stillSince = -1f;
            else if (stillSince < 0f) stillSince = Time.time;
            if (!moving && Time.time - stillSince >= StillGrace)
            {
                Play(IdleLook);
                if (animator != null) animator.speed = 1f;
                if (facePlayer && player != null) Face(PlayerFloor());
                return;
            }
            Play(look);
            SetLegs();
        }

        private void GoTo(Vector3 point, float speed, bool turnToPath)
        {
            agent.speed = wantedSpeed = speed * moveSpeedScale;
            agent.updateRotation = turnToPath;
            agent.isStopped = false;
            agent.SetDestination(point);
        }

        private void Stop()
        {
            if (!agent.isOnNavMesh) return;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.updateRotation = false;
        }

        private void Face(Vector3 point)
        {
            var to = point - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), TurnSpeed * Time.deltaTime);
        }

        private void Enter(State next, float seconds)
        {
            if (winging && next != State.Winged && next != State.Dead)
            {
                StayOnWings();
                return;
            }
            // The spot picked at a wind-up's start lasts through that wind-up and its strike only.
            if (next != State.Prepare && next != State.Attack && next != State.Special && next != State.WebShot) aimLocked = false;
            // Anything that ends a stuck leap early (its death, a stage clean-up) brings it down on the NavMesh first.
            if (stuckLeaping && next != State.Special) Land();
            if (trickPhase != TrickPhase.None && next != state) LeaveTrick();
            if (act != Act.None && next != State.Gang) LeaveAct();
            state = next;
            stateUntil = Time.time + seconds;
            stillSince = -1f;
        }

        private void Play(string animation, bool restart = false)
        {
            if (animator == null || string.IsNullOrEmpty(animation)) return;
            if (!restart && playing == animation) return;
            if (!HasAnimation(animation)) return;
            playing = animation;
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(animation, crossFade, 0, 0f);
        }

        // A state the Animator doesn't have (e.g. an attack whose animation isn't added yet) is skipped, with one warning.
        private bool HasAnimation(string animation)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            if (animator.HasState(0, Animator.StringToHash(animation))) return true;
            if (missingAnimations.Add(animation))
                Debug.LogWarning($"[Spider Brain] '{name}': the Animator has no state called \"{animation}\"; skipped.", this);
            return false;
        }

        private bool HasAnimationQuiet(string animation)
        {
            return !string.IsNullOrEmpty(animation) && animator != null && animator.runtimeAnimatorController != null &&
                   animator.HasState(0, Animator.StringToHash(animation));
        }

        // The legs keep pace with how fast it actually moves.
        private void SetLegs()
        {
            if (animator == null) return;
            if (playing == limpAnimation && !string.IsNullOrEmpty(playing))
            {
                LimpAlong();
                return;
            }
            float speed = agent.velocity.magnitude;
            if (!string.IsNullOrEmpty(walkBackAnimation) && playing == walkBackAnimation)
                animator.speed = Mathf.Clamp(speed / (walkBackAnimationSpeed * Size()), legSpeedRange.x, legSpeedRange.y);
            else if (grounded && !string.IsNullOrEmpty(playing) && (playing == groundRunAnimation || playing == groundWalkAnimation))
                animator.speed = Mathf.Clamp(speed / (groundRunAnimationSpeed * Size()), legSpeedRange.x, legSpeedRange.y);
            else
                animator.speed = playing == runAnimation || playing == walkAnimation
                    ? Mathf.Clamp(speed / (runAnimationSpeed * Size()), legSpeedRange.x, legSpeedRange.y)
                    : 1f;
        }

        private void Grow()
        {
            if (growSeconds <= 0f) return;
            float t = (Time.time - bornAt) / growSeconds;
            if (t > 1.05f) return;
            t = Mathf.Clamp01(t);
            transform.localScale = fullScale * Mathf.Lerp(growFrom, 1f, t * t);
        }

        private void ChooseSize()
        {
            kindName = size;
            if (kindName == SizeClass.Random)
            {
                float total = small.weight + normal.weight + boss.weight;
                float roll = Random.value * total;
                kindName = total <= 0f || roll < normal.weight ? SizeClass.Normal
                    : roll < normal.weight + small.weight ? SizeClass.Small
                    : SizeClass.Boss;
            }
            // The white bug is always a small one.
            if (anomaly) kindName = SizeClass.Small;
            kind = kindName switch
            {
                SizeClass.Small => small,
                SizeClass.Boss => boss,
                _ => normal,
            };
            fullScale = Vector3.one * Random.Range(kind.scale.x, Mathf.Max(kind.scale.x, kind.scale.y));
            RollSize();
            transform.localScale = fullScale * (growSeconds > 0f ? growFrom : 1f);
        }

        // Its random size (user, 2026-11-20: "every enemy can have random size and health, range 33%, smaller = faster,
        // less health, bigger = more health, slower"): even odds of smaller and bigger (spread evenly in log size), its
        // speed from the roll (1 at size 1, straight to the ends). Health follows in Start. The white bug stays as it is.
        private void RollSize()
        {
            sizeRollNow = 1f;
            sizeRollPace = 1f;
            float? forced = ForceNextSizeRoll;
            ForceNextSizeRoll = null;
            if (!randomSize || anomaly) return;
            float lo = Mathf.Min(sizeRoll.x, 1f), hi = Mathf.Max(sizeRoll.y, 1f);
            if (flies) hi = Mathf.Min(hi, flierMaxRoll);
            float roll = forced ?? Mathf.Exp(Random.Range(Mathf.Log(lo), Mathf.Log(hi)));
            sizeRollNow = roll;
            sizeRollPace = roll >= 1f
                ? Mathf.Lerp(1f, sizeRollSpeed.y, Mathf.InverseLerp(1f, Mathf.Max(sizeRoll.y, 1.0001f), roll))
                : Mathf.Lerp(sizeRollSpeed.x, 1f, Mathf.InverseLerp(Mathf.Min(sizeRoll.x, 0.9999f), 1f, roll));
            fullScale *= roll;
        }

        private void PickModel()
        {
            if (models == null) return;
            var hidden = new List<GameObject>();
            foreach (Transform child in models)
            {
                if (!child.gameObject.activeSelf && child.GetComponentInChildren<Renderer>(true) != null) hidden.Add(child.gameObject);
            }
            // (Out of a spider barrel: the look that showed under it.)
            var wanted = makingBarrelSpider ? hidden.Find(h => h.name == barrelLook) : null;
            if (hidden.Count > 0) (wanted != null ? wanted : hidden[Random.Range(0, hidden.Count)]).SetActive(true);
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        // ---- The player ----

        private float Size()
        {
            return Mathf.Max(0.01f, transform.lossyScale.y);
        }

        // Where the player stands: under their head, at the spider's height. For an object goer: the point of its
        // object's surface nearest to it.
        private Vector3 PlayerFloor()
        {
            if (GoesForObject && targetObject != null)
            {
                var c = targetObject.position;
                var flat = transform.position - c;
                flat.y = 0f;
                var p = c + (flat.sqrMagnitude > 0.0001f ? flat.normalized : -transform.forward) * targetRadius;
                return new Vector3(p.x, transform.position.y, p.z);
            }
            var head = player.Camera.transform.position;
            return new Vector3(head.x, transform.position.y, head.z);
        }

        // What it circles round while it waits for its turn: the player, or its object's middle (outside the object).
        private Vector3 OrbitCenter()
        {
            if (!GoesForObject || targetObject == null) return PlayerFloor();
            return new Vector3(targetObject.position.x, transform.position.y, targetObject.position.z);
        }

        private float OrbitRadius() => circleDistance + (GoesForObject && targetObject != null ? targetRadius : 0f);

        private void SendToTarget()
        {
            if (targetObject == null) return;
            // A target with its own health in C# (the PlayGround's cauldron) takes the bite itself.
            var biteTarget = targetObject.GetComponentInParent<IBiteTarget>();
            if (biteTarget != null)
            {
                biteTarget.Bitten(this);
                return;
            }
            if (string.IsNullOrEmpty(targetEvent)) return;
            targetObject.GetComponents(fsmBuffer);
            foreach (var fsm in fsmBuffer)
            {
                if (string.IsNullOrEmpty(targetFsm) || fsm.FsmName == targetFsm) fsm.SendEvent(targetEvent);
            }
        }

        private float PlayerDistance()
        {
            var to = PlayerFloor() - transform.position;
            return to.magnitude;
        }

        private static bool IsPlayer(Collider collider)
        {
            return player != null && collider.transform.IsChildOf(player.transform);
        }

        // A weapon (or anything) held in a hand, or a fist's punching ball.
        private static bool IsHeldOrFist(Collider collider)
        {
            var body = collider.attachedRigidbody;
            if (body == null) return false;
            if (Fist.IsFistBall(body)) return true;
            return body.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected;
        }

        private static void SendToPlayer(string eventName, string fsmName = PlayerDamageFsm)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            var global = FsmVariables.GlobalVariables.FindFsmGameObject(PlayerVariable);
            var target = global != null && global.Value != null ? global.Value : player != null ? player.gameObject : null;
            if (target == null) return;
            target.GetComponents(fsmBuffer);
            foreach (var fsm in fsmBuffer)
            {
                if (fsm.FsmName == fsmName) fsm.SendEvent(eventName);
            }
        }

        private void SendToOwnFsms(string eventName)
        {
            Signalled?.Invoke(this, eventName);
            foreach (var fsm in fsms)
            {
                if (fsm != null && fsm.enabled) fsm.SendEvent(eventName);
            }
        }

        private void PlayOne(AudioClip[] clips, bool important = false)
        {
            if (clips == null || clips.Length == 0) return;
            PlayOne(clips[Random.Range(0, clips.Length)], important);
        }

        // A swarm doesn't pile up the same sounds: the same clip isn't restarted within Same Sound Gap, and at most Max
        // Voices alert/attack/web sounds play at once (important ones, hits and blocks, always play).
        private void PlayOne(AudioClip clip, bool important = false)
        {
            if (clip == null) return;
            float now = Time.time;
            if (soundStarted.TryGetValue(clip, out float started) && now - started < sameSoundGap) return;
            voiceEnds.RemoveAll(end => end <= now);
            if (!important && voiceEnds.Count >= maxVoices) return;
            soundStarted[clip] = now;
            voiceEnds.Add(now + clip.length / Mathf.Max(0.3f, speaker != null ? speaker.pitch : 1f));
            if (speaker != null) speaker.PlayOneShot(clip, volume);
            else AudioSource.PlayClipAtPoint(clip, transform.position, volume);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, sightRange);
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
            if (attacks == null || attacks.Count == 0 || attacks[0] == null) return;
            float size = Mathf.Max(0.01f, transform.lossyScale.y);
            Gizmos.color = new Color(1f, 0f, 0f, 0.8f);
            Gizmos.DrawWireSphere(transform.position + transform.forward * (attacks[0].reach * size) + Vector3.up * (0.15f * size), attacks[0].biteRadius * size);
            DrawBack();
        }
#endif
    }
}
