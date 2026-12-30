using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The shorter Adventure and the three replayable gates (user's plan, docs/429-Adventure-and-Gates.md, 2026-12-23): every
    /// new rule and number in one Inspector, Assets/Resources/Adventure Settings.asset (Tools > 429 Game > Adventure). The
    /// scene isn't changed: Adventure Flow re-routes GAMESTAGES in memory as the scene loads, so with Where on Off (or the
    /// asset gone) the game is the one from before. Each part also has a switch of its own.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Adventure Settings", fileName = "Adventure Settings")]
    public class AdventureSettings : ScriptableObject
    {
        public const string ResourceName = "Adventure Settings";

        public enum Availability { Off, EditorOnly, Everyone }

        [Header("The switch")]
        [Tooltip("Off: the game as it was (both barrel fights on the rooftop, no offers, no gate picker). Editor Only: the new " +
                 "run in the Editor, the old one in builds. Everyone: the new run for all.")]
        public Availability where = Availability.EditorOnly;

        [Header("The run (P0)")]
        public Rooftop rooftop = new();
        public Offers offers = new();
        public Rest rest = new();
        [Tooltip("From the player's second run on, the green path goes straight to its doorway and the hallway is 10 m long " +
                 "instead of 36. Off: the full walk every run (user, 2026-12-22: \"leave the walk as it is\").")]
        public bool directGreenPath;

        [Header("The gates (P1)")]
        public Gates gates = new();
        public Games games = new();

        [Header("The rooms (P1-P2)")]
        public Rooms rooms = new();
        public Rewards rewards = new();
        public Powers powers = new();
        public Finds finds = new();
        public SpiderBarrels spiderBarrels = new();

        [Header("The look of the choice boards")]
        public Boards boards = new();

        [Serializable]
        public class Rooftop
        {
            [Tooltip("One quiet stop on the rooftop instead of the two barrel fights (Whack 6 and 7): the seed on its " +
                     "pedestal, the tree's strength, PLANT THE SEED and the run's HEAL. Off: the barrel fights.")]
            public bool quiet = true;
            [Tooltip("The final seed, as the second barrel fight's chest gave it (Seed_Whack): the same heal, item and flag. Only " +
                     "made as it's planted, and not at all when a gate gave The_Seed already.")]
            public GameObject finalSeed;
            [Tooltip("What the seed shows as on the pedestal, and the pieces round it (only looks).")]
            public GameObject seedLook;
            public GameObject pieceLook;
            [Tooltip("What stands under it (only looks, no colliders). Empty: nothing.")]
            public GameObject pedestal;
            [Min(0.1f)] public float pedestalHeight = 0.8f;
            [Tooltip("The Pumpkin Tree (its Seed Tree Health says how strong it gets).")]
            public GameObject tree;
            [Tooltip("The item a seed piece is (Yellow_Seed): the seed a gate gave counts as one when it's planted.")]
            public Game.Inventory.ItemDefinition pieceItem;
            [Tooltip("GAMESTAGES bools that are a piece each: the same list as Seeds Into Soil has on the rooftop.")]
            public string[] pieceBools = { "Bracer_Gear", "Shield_Gear", "Head_Gear", "Chest_Gear", "Boots_Gear", "The_Seed" };
            [Tooltip("Seconds after the rooftop stands before the pedestal comes up (the gates rising, the smoke).")]
            [Min(0f)] public float settleSeconds = 2.2f;
            [Tooltip("How far in front of the player it comes up, in metres, and never further than this from the rooftop's middle.")]
            [Min(0.5f)] public float ahead = 1.5f;
            [Min(1f)] public float mostFromMiddle = 4f;
            [Tooltip("The tree is guarded for this many seconds, then the boss comes (as the song's end sends it now). 0: the whole " +
                     "song, 180 s. The plan's first target: 60 to 120.")]
            [Range(0f, 180f)] public float treeSeconds = 120f;
            public GameObject puff;
            public AudioClip riseSound;
            public AudioClip plantSound;
        }

        [Serializable]
        public class Offer
        {
            [Tooltip("The round's prefab name (Bonus_Round, Sparring_Round, Whack_Round...).")]
            public string round;
            [Tooltip("Its key in the save: never change it.")]
            public string key;
            public string title;
            [Tooltip("One short line: what you do.")]
            public string line;
            [Tooltip("About how long it takes, as shown.")]
            public string time;
            [Tooltip("Wraps for not playing it: about a quarter of what a good round pays.")]
            [Min(0)] public int candies = 10;
            [Tooltip("What stands next to the choice (only looks).")]
            public GameObject model;
        }

        [Serializable]
        public class Offers
        {
            [Tooltip("An earned bonus round asks first: play it, or take a small reward and go on. Off: it starts by itself.")]
            public bool on = true;
            public Offer[] list = Array.Empty<Offer>();
            [Tooltip("The Wrap item (Candy) the rooms and the small reward are paid in, straight into the pocket: no healing, no candy buffs.")]
            public Game.Inventory.ItemDefinition candy;
            [Tooltip("Not shown any more (the card shows the shop's green Wrap): kept for old assets.")]
            public GameObject candyLook;
            public AudioClip paidSound;
            [Tooltip("In the main run's Sparring his landed punches take this share of the health they took before (1 = as before, " +
                     "0 = candies only). Not the Boxing Gate.")]
            [Range(0f, 1f)] public float sparringHealthShare = 1f;

            public Offer Find(string roundName)
            {
                foreach (var o in list)
                    if (o != null && !string.IsNullOrEmpty(o.round) && roundName != null && roundName.StartsWith(o.round)) return o;
                return null;
            }
        }

        [Serializable]
        public class Rest
        {
            [Tooltip("FIGHT ON after the Bedroom: a quiet stop with no clock. Hurt, with the run's one heal left: HEAL or FIGHT " +
                     "ON (either goes on); else it goes on by itself. An earned Totem Tower's board has the HEAL instead. The " +
                     "heal is shared with the rooftop's seed board (save key rest.heal).")]
            public bool on = true;
            public string title = "FIGHT ON";
            public string line = "Nothing hunts you here. Heal once, or fight on.";
            [Tooltip("Not shown any more (the rooftop's GET A REST card is gone): kept for old assets.")]
            public GameObject restLook;
            public GameObject healEffect;
            public AudioClip healSound;
            [Tooltip("What rests beside the board (only looks). Empty: nothing.")]
            public GameObject campfire;
        }

        [Serializable]
        public class Gates
        {
            [Tooltip("A gate asks first: the Challenge, or one of its Free Play games. Off: it starts the Challenge by itself.")]
            public bool picker = true;
            [Tooltip("After a gate's Challenge is won: Return Home, or Continue to the Tree. Off: always the Tree.")]
            public bool homeOrTree = true;
            [Tooltip("The gate's extra stage (Shooting Slimes, Snowman Bridge, Bowling) is asked about before it starts. Off: it starts by itself.")]
            public bool askExtra = true;
            [Tooltip("What each gate's own game says on the picker.")]
            public Card[] challenges = Array.Empty<Card>();
            [Tooltip("What each gate's extra stage says when it's offered.")]
            public Card[] extras = Array.Empty<Card>();
            [Tooltip("The Free Play games, by gate, in the order they're shown (Set Up Assets adds the missing ones by their id).")]
            public Activity[] list = Array.Empty<Activity>();
            [Tooltip("The boxing club round the Free Play fights: the Boxing Gate (only its looks and ropes are used).")]
            public GameObject club;
            [Tooltip("The floor under the games that have none of their own.")]
            public Material ground;
            [Tooltip("The same on the Christmas theme: snow, its picture every Snow Tile metres.")]
            public Material snowGround;
            [Min(0.5f)] public float snowTile = 3f;
            [Tooltip("What stands on the FREE PLAY, TO THE TREE and RETURN HOME cards (only looks).")]
            public GameObject freeLook;
            public GameObject treeLook;
            public GameObject homeLook;

            /// <summary>A gate's games that can be played now.</summary>
            public IEnumerable<Activity> For(int gate)
            {
                foreach (var a in list)
                    if (a != null && a.gate == gate && WinterRangeSettings.Shows(a) && FreeGame.Can(a)) yield return a;
            }

            public Card FindChallenge(int gate) => Array.Find(challenges, c => c != null && c.gate == gate);
            public Card FindExtra(int gate) => Array.Find(extras, c => c != null && c.gate == gate);
        }

        /// <summary>A gate's own game, or its extra stage, on a choice card.</summary>
        [Serializable]
        public class Card
        {
            public int gate = 1;
            public string title;
            [Tooltip("One short line: what you do (and what it can cost).")]
            public string line;
            [Tooltip("What it gives.")]
            public string gives;
            public GameObject model;
        }

        /// <summary>What a Free Play game is (Free Game makes it). New ones go at the end.</summary>
        public enum Kind
        {
            QuickFight, Workout, TotemTower, SnowmanBridge, DrawOpponent, Cooking, ShootingSlimes, Whack, Barrels6, Barrels7, PaintBees,
            BallValley, PeacefulSnooker, Bowling, BackRoad, JustPunch, Archery, Gallery, KitchenToss, DestructionYard,
            // Gate 1's slime field (2026-12-24): Winter Range Settings.
            RangeBow, RangeHammer,
            // Gates 2 and 3 (2026-12-25): Gate Games.
            BoxingArena, FightClub, WinterValley, SnowBowling,
            // Gate 1's third game, won with the other two (2026-12-27): Arsenal, Field Arsenal Game.
            Arsenal,
            // Gate 1's game without an end (2026-12-28): Last Tower (Assets/Scripts/Tower), off or a trial by its own settings.
            LastTower,
        }

        [Serializable]
        public class Activity
        {
            public bool on = true;
            [Tooltip("Its key in the bests' file: never change it.")]
            public string id;
            [Range(1, 3)] public int gate = 1;
            public Kind kind;
            public string title;
            public string line;
            [Tooltip("About how long it takes, as shown until there is a best.")]
            public string time;
            [Tooltip("What stands on its card (only looks).")]
            public GameObject model;
            [Tooltip("The game's own prefab.")]
            public GameObject prefab;
            [Tooltip("Where it's built, far from the rooftop.")]
            public Vector3 at = new(0f, 0f, 400f);
            [Tooltip("What its score is counted in; \"time\": seconds, shown as m:ss.")]
            public string unit;
            public bool lowerIsBetter;
            [Tooltip("The scores for a bronze, silver and gold medal (only a look on the board; first guesses, not balanced). 0 0 0: none.")]
            public Vector3Int medals;
        }

        /// <summary>One thing of a gate's little corner (only its look).</summary>
        [Serializable]
        public class Prop
        {
            [Range(1, 3)] public int gate = 1;
            public GameObject look;
            [Tooltip("Metres from the player: right, up, ahead.")]
            public Vector3 at;
            public float turn;
            [Tooltip("Its longest side (metres).")]
            [Min(0.05f)] public float size = 0.6f;
        }

        [Serializable]
        public class Games
        {
            [Header("Archery range and shooting gallery")]
            public GameObject bow;
            [Tooltip("The target's rings, the outermost first.")]
            public GameObject[] rings = Array.Empty<GameObject>();
            [Min(0.2f)] public float ringSize = 1.15f;
            [Min(1)] public int targetsUp = 5;
            public GameObject galleryPumpkin, galleryGhost;
            [Tooltip("She crosses the gallery too: hitting her takes points.")]
            public GameObject fairy;
            public GameObject[] bottles = Array.Empty<GameObject>();
            public AudioClip bullSound, hitSound, ghostSound, oopsSound;
            public AudioClip[] glassSounds = Array.Empty<AudioClip>();
            public GameObject puff;

            [Header("Kitchen toss")]
            public GameObject pot;
            [Min(0.2f)] public float potSize = 0.8f;
            [Tooltip("How far from the middle of a pot still goes in (metres).")]
            [Min(0.05f)] public float potMouth = 0.33f;
            public GameObject[] toss = Array.Empty<GameObject>();
            public AudioClip potSound;

            [Header("Destruction yard")]
            [Tooltip("Stacked on one another, in this order.")]
            public GameObject[] stack = Array.Empty<GameObject>();
            [Tooltip("The one that glows and goes off when it breaks (it hurts only what stands round it, never the player).")]
            public GameObject bomb;
            public Color bombGlow = new(1f, 0.45f, 0.15f);
            [Min(0.5f)] public float bombReach = 1.9f;
            [Min(0f)] public float bombDamage = 4f, bombPush = 5f;
            public GameObject[] bombEffects = Array.Empty<GameObject>();
            public AudioClip bombSound;
            public GameObject[] tools = Array.Empty<GameObject>();
            [Tooltip("Never more loose things than this: the oldest broken bits go first.")]
            [Range(20, 80)] public int mostThings = 45;
            public AudioClip stackSound;

            [Header("Just Punch")]
            [Tooltip("How tall he hangs (metres).")]
            [Min(0.5f)] public float bagHeight = 1.35f;
            public Material rope;
            public AudioClip bagSound;
            public AudioClip[] ouches = Array.Empty<AudioClip>(), bagLaughs = Array.Empty<AudioClip>();

            [Header("Peaceful Snooker")]
            [Tooltip("Hangs at the player's side: for whoever would rather not use their fists.")]
            public GameObject cue;

            [Header("The corner round a gate's board")]
            public bool lobby = true;
            public GameObject shelf;
            public float shelfSize = 1f, shelfTurn;
            [Tooltip("One for each game with medals, in the medal's colour.")]
            public GameObject cup;
            public Color gold = new(1f, 0.78f, 0.18f), silver = new(0.82f, 0.88f, 0.95f), bronze = new(0.85f, 0.5f, 0.25f), noMedal = new(0.13f, 0.12f, 0.17f);
            [Tooltip("Bang on it: the last game again.")]
            public GameObject pan;
            public Vector3 panTurn = new(90f, 0f, 0f);
            public AudioClip panSound;
            public Prop[] props = Array.Empty<Prop>();
        }

        // (Saved as numbers: new ones only at the end. Uncover to Bridge: Protect The Green.)
        public enum EncounterKind { None, BoxMountain, Barrels, Pillows, Imposter, Giant, Fortress, Paint, Uncover, Cover, Return, Bridge, Hunt }
        public enum Skull { Stuffs, Chaos, Pumpkins }

        [Serializable]
        public class Variant
        {
            [Tooltip("Its name in the save: never change it.")]
            public string id;
            [Tooltip("storage, bedroom, living or playroom.")]
            public string room;
            public bool on = true;
            [Tooltip("The room as it always was: there when nothing else may come.")]
            public bool fallback;
            [Tooltip("One of the new encounters: at least one of two hats is.")]
            public bool newOne;
            public EncounterKind kind;
            [Tooltip("How tiring it is: 1 light, 2 middling, 3 heavy. No two heavy rooms in a row, one light one a run.")]
            [Range(1, 3)] public int tired = 2;
            [Tooltip("A barrel encounter: never two in one run.")]
            public bool barrels;
            [Tooltip("How often it comes, against the room's others.")]
            [Min(0f)] public float weight = 1f;

            [Header("What the hat's card and the notice say")]
            public string title;
            [Tooltip("What you do, on the hat's card.")]
            public string line;
            [Tooltip("The goal, as it starts.")]
            public string goal;
            [Tooltip("What's the catch.")]
            public string risk;
            public GameObject look;
            public Skull skull;
            [Tooltip("Wraps, paid once a run straight into the pocket when it's won. The real candies beside the chest go by this " +
                     "number: Rewards, Tiers.")]
            [Min(0)] public int candies;

            [Header("How it plays")]
            [Tooltip("Heads to hit, targets to knock down, supports to break, slimes to pop.")]
            [Min(0)] public int goalCount;
            [Tooltip("Barrels, pillows, decoys or paint buckets.")]
            [Min(0)] public int pieces;
            [Tooltip("How many are up at once.")]
            [Min(1)] public int atOnce = 2;
            [Tooltip("How long a head stays up (seconds).")]
            [Min(0.5f)] public float upSeconds = 2.2f;
            [Tooltip("One wave of this many bees halfway. 0: none.")]
            [Min(0)] public int bees;
            [Tooltip("The laughing pumpkin comes out dizzy: at most this much health. 0: as ever.")]
            [Min(0)] public int pumpkinHealth;
            [Tooltip("Bugs before the room's boss comes. 0: the room's own number.")]
            [Min(0)] public int wave;
            [Tooltip("Spawn points of the room's set that stay empty (any whose name has one of these in it).")]
            public string[] leaveOut = Array.Empty<string>();
            [Tooltip("A protection room after a win (Green Challenge): what's different, on its sign instead of the Risk.")]
            public string defence = "";

            /// <summary>It may come up: it's on, and so is what it belongs to (Protect The Green's rooms, Snowball War and Hide And Seek have switches of their own).</summary>
            public bool Plays => on && (!ProtectSettings.Is(kind) || ProtectSettings.RoomsOn) && (kind != EncounterKind.Return || HuntSettings.WarOn) && (kind != EncounterKind.Hunt || HuntSettings.HuntPlays(id));
        }

        [Serializable]
        public class RewardTier
        {
            [Tooltip("A room that pays this many Wraps...")]
            [Min(0)] public int wraps;
            [Tooltip("... gives this many real candies too.")]
            [Min(0)] public int candies;
        }

        [Serializable]
        public class Rewards
        {
            [Tooltip("How many real candies come with a room's Wraps (user, 2026-12-24). The hat's sign and the payout both read it " +
                     "here. A number of Wraps that isn't in it gets the row under it.")]
            public RewardTier[] tiers =
            {
                new() { wraps = 0, candies = 0 }, new() { wraps = 10, candies = 1 }, new() { wraps = 15, candies = 2 },
                new() { wraps = 20, candies = 3 }, new() { wraps = 25, candies = 4 },
            };

            [Header("The receipt")]
            [Tooltip("Seconds it can be read: what went into the pocket, and what's in it now. It waits while the game is paused.")]
            [Range(1f, 5f)] public float receiptSeconds = 2.6f;

            [Header("The chest (only a show: the Wraps are in the pocket already)")]
            public bool chest = true;
            [Tooltip("Its look: the model with its lid's animation, no colliders, no loot.")]
            public GameObject chestLook;
            [Tooltip("How wide it stands (metres), how far in front of the player, and how far under the eyes its floor is: within " +
                     "reach of somebody sitting.")]
            [Range(0.15f, 0.8f)] public float chestSize = 0.28f;
            [Range(0.3f, 1.2f)] public float chestAhead = 0.62f;
            [Range(0.2f, 1f)] public float chestUnderEyes = 0.7f;
            [Tooltip("Green Wraps that fly from it to the wrist (pictures: they count for nothing).")]
            [Range(0, 16)] public int flying = 9;
            [Tooltip("Seconds from the lid to the chest's going.")]
            [Range(1f, 6f)] public float chestSeconds = 2.8f;
            [Tooltip("No flight and no hopping: the chest stands open and fades. The same Wraps, the same candies.")]
            public bool lessMotion;
            [Tooltip("The real candies (the six in the game, picked at random). They wait in the air beside the chest, and fall after " +
                     "this many seconds if nobody took them.")]
            public GameObject[] candies = Array.Empty<GameObject>();
            [Range(2f, 60f)] public float candiesWait = 14f;

            /// <summary>What a room pays when it's won: Wraps for the pocket and real candies.</summary>
            public (int wraps, int candies) Of(Variant variant) => variant == null ? (0, 0) : (HuntSettings.Pays(variant), CandiesWith(HuntSettings.Pays(variant)));

            public int CandiesWith(int wraps)
            {
                int best = 0, at = -1;
                foreach (var t in tiers)
                    if (t != null && t.wraps <= wraps && t.wraps > at) (best, at) = (t.candies, t.wraps);
                return wraps > 0 ? best : 0;
            }
        }

        /// <summary>One place a room may get an ordinary barrel of its own (it has none), on the runs that picked it.</summary>
        [Serializable]
        public class BarrelSpot
        {
            [Tooltip("The room variant's id.")]
            public string variant;
            [Tooltip("On the floor, in the room set's space (metres).")]
            public Vector3 at;
            public float turn;
        }

        /// <summary>One of the room's own barrels that's made somewhere else, so the corner has room (its spawn point's place in the set).</summary>
        [Serializable]
        public class BarrelMove
        {
            public Vector3 from, to;
        }

        /// <summary>A corner where a pack of barrels stands, measured in one room layout.</summary>
        [Serializable]
        public class BarrelCorner
        {
            [Tooltip("For the log and the menus.")]
            public string name = "";
            [Tooltip("Only corners that were tried out in this very room are on.")]
            public bool on;
            [Tooltip("The room variant it belongs to (its id).")]
            public string variant = "";
            [Tooltip("The room has barrels of its own there: these are used, none are added.")]
            public bool roomsOwn;
            [Tooltip("Where they stand on the floor (in the room's set). The one that runs first comes first: a barrel's way out may only be blocked by those before it. The room's own that aren't named here never have a spider.")]
            public Vector3[] places = Array.Empty<Vector3>();
            public BarrelMove[] moves = Array.Empty<BarrelMove>();
            public float turn;
            [Tooltip("The player's very first run: only barrels, no spider.")]
            public bool notFirstRun;
            [Tooltip("GAMESTAGES' state while the player looks round the room, before the boss runs off with the seed; and the one of its fight.")]
            public string searchState = "", fightState = "";
        }

        /// <summary>
        /// Spider barrels as packs (plan/game/429-Spider-Barrel-Packs.md, 2026-12-28): a corner of barrels in every room that
        /// has one, and one roll for all of it. On: the chance, the number a run and the spots further down aren't used.
        /// </summary>
        [Serializable]
        public class BarrelPacks
        {
            [Tooltip("On: packs. Off: now and then a single one, as before 2026-12-28.")]
            public bool on = true;

            [Header("One roll for the whole corner (shares)")]
            [Min(0f)] public float ordinary = 0.2f;
            [Min(0f)] public float pair = 0.6f;
            [Tooltip("Three with a spider. Never on a slot without a win, and only where three have a way out: else two.")]
            [Min(0f)] public float trio = 0.2f;

            [Header("Where")]
            [Tooltip("How many barrels stand in a corner (at least two, or none).")]
            [Range(2, 3)] public int props = 3;
            public BarrelCorner[] corners = Array.Empty<BarrelCorner>();

            [Header("When")]
            [Tooltip("Seconds after the room came to rest before looking at them wakes them.")]
            [Min(0f)] public float quietSeconds = 3f;
            [Tooltip("How far from the player (metres), how far off the middle of the view (degrees) and for how long (seconds) the player has to look at one.")]
            public Vector2 wakeDistance = new(3f, 5f);
            [Range(5f, 60f)] public float wakeAngle = 28f;
            [Min(0.1f)] public float lookSeconds = 0.5f;
            [Tooltip("Awake, but no fair moment for the next one: after this many seconds the rest stay barrels.")]
            [Min(1f)] public float patience = 8f;
            [Tooltip("From one's crash to the next one's warning (seconds).")]
            [Min(0f)] public float nextTell = 0.35f;
            [Tooltip("Never more of their spiders out than this: the next one waits.")]
            [Range(1, 3)] public int mostOut = 2;
        }

        /// <summary>
        /// Spider Barrels (plan/game/429-Spider-Barrels.md, 2026-12-26): now and then an ordinary barrel in a fight knocks
        /// twice, grows eight legs and rushes the player; it breaks on the first thing it hits and leaves one dizzy spider.
        /// </summary>
        [Serializable]
        public class SpiderBarrels
        {
            [Tooltip("The switch. Off: every barrel is only a barrel, as before.")]
            public bool on;
            [Tooltip("The room variants it may happen in (their ids). Never one with barrels of its own (a surprise, a boss call).")]
            public string[] variants = { "bedroom.stuffs", "living.stuffs" };
            [Tooltip("The barrels it may be: these prefabs exactly. Never Wood_Barrel_1 to 9 (their own FSMs call bugs and a boss).")]
            public GameObject[] prefabs = Array.Empty<GameObject>();
            [Tooltip("A room without a barrel gets one here, only on a run that picked it.")]
            public BarrelSpot[] spots = Array.Empty<BarrelSpot>();
            [Tooltip("What's in it: one normal spider.")]
            public GameObject spider;
            [Tooltip("Always in twos and threes (2026-12-28).")]
            public BarrelPacks packs = new();

            [Header("How often (single ones only)")]
            [Tooltip("The chance a room that may have one does (rolled once a run for each room, whatever its number of barrels).")]
            [Range(0f, 1f)] public float chance = 0.3f;
            [Min(0)] public int mostPerRun = 2;

            [Header("When")]
            [Tooltip("Seconds into the fight before it may wake, and how long it looks for a fair moment.")]
            [Min(0f)] public float waitSeconds = 1f;
            [Min(0.1f)] public float windowSeconds = 5f;
            [Tooltip("How far from the player it stands (metres).")]
            public Vector2 distance = new(3f, 6f);
            [Tooltip("How far off the middle of the player's view it may be (degrees to either side).")]
            [Range(5f, 90f)] public float viewAngle = 50f;
            [Tooltip("At least this much clear floor in front of it (metres).")]
            [Min(0f)] public float clearLane = 1.5f;

            [Header("The warning")]
            [Tooltip("From the first knock to the rush. Too fast to dodge? Raise this first.")]
            [Min(0.3f)] public float tellSeconds = 0.95f;
            [Tooltip("The last part of it, in which it no longer turns after the player.")]
            [Min(0f)] public float lockSeconds = 0.3f;
            [Tooltip("How high it stands up (metres).")]
            [Min(0f)] public float lift = 0.08f;

            [Header("The rush")]
            [Min(0.5f)] public float speed = 4.5f;
            [Min(0.5f)] public float rushDistance = 5.5f;
            [Min(0.2f)] public float rushSeconds = 1.3f;
            [Tooltip("What it does to the player, as a bug's light bite (their Damage FSM's event).")]
            public string playerEvent = "Damage";
            [Tooltip("The player's body round their head (metres): a step aside of about this much and the barrel's half width is a dodge.")]
            [Range(0.05f, 0.5f)] public float playerRadius = 0.2f;
            [Tooltip("A weapon, fist or shield no more than this far behind the player's body still stops it first (metres).")]
            [Min(0f)] public float blockTie = 0.15f;

            [Header("The spider")]
            [Min(0.1f)] public float dizzySeconds = 1.8f;
            [Tooltip("After that it only closes in for this long: no web yet.")]
            [Min(0f)] public float approachSeconds = 1.25f;

            [Header("Sounds")]
            public AudioClip knock;
            [Range(0f, 1f)] public float knockVolume = 0.9f;
            public AudioClip patter;
            [Range(0f, 1f)] public float patterVolume = 0.8f;
            [Tooltip("Where a spider that's left behind goes (the room is over).")]
            public GameObject puff;
        }

        [Serializable]
        public class Rooms
        {
            [Tooltip("Each run picks a variant for each room (Room Variants). Off: the rooms as they are.")]
            public bool variants = true;
            [Tooltip("Two hats to choose from before the Bedroom and the Living Room. Off: the hat table as it is.")]
            public bool twoHats = true;
            [Tooltip("A slot's first run has the Storage and the Playroom everybody knows.")]
            public bool firstRunAsItWas = true;
            [Tooltip("What the last run had comes up this much less (1 = as often), and what the two before it had.")]
            [Range(0f, 1f)] public float lastRunShare = 0.2f;
            [Range(0f, 1f)] public float olderRunShare = 0.6f;
            public Variant[] list = Array.Empty<Variant>();

            [Header("Every encounter")]
            [Tooltip("Seconds the room's furniture gets to land first.")]
            [Min(0f)] public float settleSeconds = 1.2f;
            [Tooltip("Safe recovery: after this long the pumpkin comes out by itself, without the reward.")]
            [Min(20f)] public float mostSeconds = 150f;
            [Tooltip("A room that asks for something its look doesn't show: nothing done after this many seconds, and its goal " +
                     "is told on a small sign, once on a save.")]
            [Min(5f)] public float tellAfter = 40f;
            [Tooltip("He laughs this often (seconds).")]
            [Min(1f)] public float laughEvery = 4f;
            [Tooltip("Half the room's floor (metres): Storage and Bedroom, Living Room, Playroom.")]
            public Vector3 halves = new(3.9f, 4.5f, 5.5f);
            [Tooltip("The laughing pumpkins: Storage, Bedroom, Living Room, Playroom (Pumpkin_1, 2, 4, 6).")]
            public GameObject[] pumpkins = Array.Empty<GameObject>();
            [Tooltip("How big a laughing pumpkin is once it has grown in, against its prefab, and how long that takes.")]
            [Min(0.1f)] public float pumpkinScale = 0.5f;
            [Min(0.1f)] public float pumpkinGrowSeconds = 3f;
            public GameObject skullStuffs, skullChaos, skullPumpkins;
            public GameObject puff;
            public AudioClip[] laughs = Array.Empty<AudioClip>();
            public AudioClip hitSound, breakSound, wrongSound;

            [Header("Box Mountain")]
            public GameObject[] boxes = Array.Empty<GameObject>();
            [Min(0.1f)] public float boxScale = 1f;
            [Tooltip("Dug out once no more than this share of the boxes is left.")]
            [Range(0f, 0.9f)] public float boxesLeftShare = 0.4f;

            [Header("Barrels")]
            public GameObject barrel;
            public GameObject headLook;
            [Min(0.05f)] public float headScale = 0.6f;
            [Tooltip("How far a head ducks into its barrel (metres).")]
            [Min(0.05f)] public float headHide = 0.4f;
            [Tooltip("How far from the player they stand (metres).")]
            [Min(0.6f)] public float barrelDistance = 1.35f;
            public GameObject bee;

            [Header("Pillow Fight")]
            public GameObject pillow;
            public GameObject[] targetLooks = Array.Empty<GameObject>();
            [Min(0.05f)] public float targetScale = 0.6f;

            [Header("The Imposter")]
            [Tooltip("What the real one breathes now and then.")]
            public GameObject clue;
            [Tooltip("What's in a wrong one.")]
            public GameObject surprise;

            [Header("The Giant")]
            [Min(1f)] public float giantSize = 1.6f;
            [Min(1f)] public float giantHealth = 1.8f;
            [Tooltip("The bonus round after him is earned within this many seconds (there's no swarm to beat).")]
            [Min(5f)] public float giantBonusSeconds = 75f;

            [Header("Toy Fortress")]
            public GameObject[] blocks = Array.Empty<GameObject>();
            [Min(0.1f)] public float blockScale = 0.7f;
            [Min(1)] public int supportHits = 3;
            public Color markColour = new(1f, 0.62f, 0.2f);

            [Header("Paint Panic (its own buckets, slimes and paint from Paint Bees)")]
            public Game.Bonus.PaintBucket bucket;
            public GameObject slime;
            public Color[] paints = { new(1f, 0.2f, 0.18f), new(0.2f, 0.45f, 1f), new(1f, 0.85f, 0.12f) };
            public Material paintDrops, paintSplat, paintCoat;
            public AudioClip dipSound, popSound;
            [Tooltip("How far from the player the buckets are, and how high they stand (metres): no bending down.")]
            [Min(0.3f)] public float bucketDistance = 0.55f;
            [Min(0f)] public float bucketHeight = 0.55f;

            public Variant Find(string id)
            {
                if (string.IsNullOrEmpty(id)) return null;
                foreach (var v in list) if (v != null && v.id == id) return v;
                return null;
            }

            public float HalfOf(string room) => room == RoomPlan.Playroom ? halves.z : room == RoomPlan.Living ? halves.y : halves.x;

            public GameObject PumpkinOf(string room)
            {
                int i = Array.IndexOf(RoomPlan.Rooms, room);
                return i >= 0 && i < pumpkins.Length ? pumpkins[i] : null;
            }

            public GameObject SkullOf(Variant v) => v.skull == Skull.Chaos ? skullChaos : v.skull == Skull.Pumpkins ? skullPumpkins : skullStuffs;
        }

        [Serializable]
        public class Power
        {
            [Tooltip("chain, freeze, push, bubble, magnet or heal: never change it.")]
            public string id;
            public bool on = true;
            public string title;
            [Tooltip("One short line: what it does. (It says some of the numbers below: change both.)")]
            public string line;
            [Tooltip("What stands on its card and over the hands (only looks).")]
            public GameObject model;
            public Color colour = new(0.16f, 0.2f, 0.32f, 1f);
            [Tooltip("With Ranks on: how often one run can take it. 1: once, as before.")]
            [Range(1, 3)] public int mostRank = 3;
            [Tooltip("The card's line for taking it a second and a third time: what that gives, and what it is now.")]
            public string line2;
            public string line3;
        }

        [Serializable]
        public class Powers
        {
            [Tooltip("One of three magic candies after rooms 1 to 3. Off: none.")]
            public bool on = true;
            public Power[] list = Array.Empty<Power>();
            [Tooltip("Of the three on offer one is for hitting (chain, freeze, push), one helps (bubble, magnet, heal) and one is " +
                     "any (trial 2026-12-23). Off: any three. An offer already made stays as it is.")]
            public bool mixOffers = true;
            public GameObject taken;
            public AudioClip takenSound;

            [Header("Chain: a hit jumps to one bug near it")]
            [Min(0.5f)] public float chainReach = 3.5f;
            [Tooltip("Of what the hit took off the first bug, in percent, rounded up (GPT's brief of 2026-12-30). 0: always 1, as before.")]
            [Range(0, 100)] public int chainPercent = 33;
            [Tooltip("Seconds between two jumps.")]
            [Min(0.1f)] public float chainRest = 0.5f;
            public Material chainLine;
            public GameObject chainSpark;
            public AudioClip chainSound;

            [Header("Freeze: quick hits on one bug (never a boss)")]
            [Min(2)] public int freezeHits = 3;
            [Min(0.2f)] public float freezeWithin = 1.6f;
            [Min(0.1f)] public float freezeSeconds = 1.8f;
            [Min(0f)] public float freezeRest = 5f;
            public GameObject freezePuff;
            public AudioClip freezeSound;

            [Header("Push: ordinary bugs fly further")]
            [Min(1f)] public float pushTimes = 2.2f;
            [Tooltip("Never further than this (metres).")]
            [Min(0.5f)] public float pushMost = 4f;

            [Header("Bubble: one hit does nothing, then it grows back")]
            [Min(3f)] public float bubbleRest = 20f;
            public GameObject bubblePop;
            public AudioClip bubbleSound;

            [Header("Magnet: loose candies fly to the mouth")]
            [Min(0.5f)] public float magnetReach = 3.5f;
            [Min(0.5f)] public float magnetSpeed = 5f;
            [Min(1)] public int magnetMost = 6;

            [Header("Heal: candies heal more")]
            [Min(1f)] public float healTimes = 1.75f;

            [Header("Ranks: the same candy a second and a third time (a trial, off)")]
            [Tooltip("On: a candy the run has already can come again, stronger. Off: each once, as before; ranks a run has already sleep.")]
            public bool ranks;
            [Tooltip("Chain, rank 2 and 3: percent of the hit...")]
            [Range(0, 100)] public int chainPercent2 = 45;
            [Range(0, 100)] public int chainPercent3 = 60;
            [Tooltip("... and how many different bugs.")]
            [Range(1, 3)] public int chainBugs2 = 2;
            [Range(1, 3)] public int chainBugs3 = 3;
            [Tooltip("Freeze, rank 2: this many quick hits are enough.")]
            [Min(1)] public int freezeHits2 = 2;
            [Tooltip("Freeze, rank 3: the next hit on a frozen bug breaks the ice and does this much more, in percent. Once a freeze.")]
            [Range(0, 200)] public int icePercent = 50;
            [Tooltip("Push, rank 2: the first bug a shoved one runs into takes this much of the hit, in percent. Once a shove.")]
            [Range(0, 100)] public int bumpPercent = 33;
            [Tooltip("Push, rank 3: so does every other bug this near (metres).")]
            [Min(0f)] public float bumpReach = 1.2f;
            [Tooltip("Bubble, rank 2: seconds until it's back.")]
            [Min(3f)] public float bubbleRest2 = 15f;
            [Tooltip("Bubble, rank 3: when it pops, small bugs this near fly back (metres), this far.")]
            [Min(0f)] public float popReach = 2.5f;
            [Min(0f)] public float popFar = 1.5f;
            [Tooltip("Magnet, rank 2: its reach (metres).")]
            [Min(0.5f)] public float magnetReach2 = 5f;
            [Tooltip("Magnet, rank 3: every so many seconds it pulls from this far, what no wall stands before. Never more than Magnet Most.")]
            [Min(3f)] public float pulseEvery = 20f;
            [Min(0.5f)] public float pulseReach = 10f;
            [Tooltip("Heal, rank 2: candies heal this many times as much.")]
            [Min(1f)] public float healTimes2 = 2f;
            [Tooltip("Heal, rank 3: healing that finds no room is a small shield, up to this share of max health, for so many seconds after the last candy.")]
            [Range(0f, 0.5f)] public float sweetShare = 0.1f;
            [Min(1f)] public float sweetSeconds = 30f;

            public Power Find(string id)
            {
                foreach (var p in list) if (p != null && p.id == id) return p;
                return null;
            }
        }

        /// <summary>Magic candies from more places than the three boards (Candy Finds; GPT's brief of 2026-12-30): a trial.</summary>
        [Serializable]
        public class Finds
        {
            [Tooltip("The switch. Off: only the three boards after rooms 1 to 3, as before.")]
            public bool on;
            [Header("What may give one (each by itself)")]
            public bool bugs = true;
            public bool fatOnes = true;
            public bool barrels = true;
            public bool thief = true;
            public bool miniBoss = true;
            public bool secretRoom = true;
            public bool tree = true;
            [Header("How often")]
            [Range(0f, 1f)] public float bugChance = 0.02f;
            [Range(0f, 1f)] public float fatChance = 0.15f;
            [Range(0f, 1f)] public float barrelChance = 0.05f;
            [Range(0f, 1f)] public float secretChance = 0.5f;
            [Tooltip("Never more in a run than this, the three boards and ranks counted in.")]
            [Min(3)] public int mostARun = 10;
            [Tooltip("Bugs, fat ones and barrels together: one a room, and this many a run.")]
            [Min(0)] public int dropsARun = 2;
            [Tooltip("After this many fights without a new one the next bug beaten gives one for sure. 0: never.")]
            [Min(0)] public int dryRooms = 2;
            [Header("How it's given")]
            [Tooltip("How high a found one floats (metres).")]
            [Range(0.1f, 1.5f)] public float height = 0.55f;
            [Tooltip("An earned board comes once no bug has been about for this long (seconds).")]
            [Min(0.5f)] public float quietSeconds = 1.5f;
            [Header("The Candy Thief")]
            [Min(1f)] public float thiefHealth = 1.5f;
            [Min(3f)] public float thiefSeconds = 10f;
            [Tooltip("The candy on its back (metres).")]
            [Range(0.1f, 0.5f)] public float thiefCandy = 0.24f;

            public bool Has(FindFrom from) => from switch
            {
                FindFrom.Bug => bugs, FindFrom.Fat => fatOnes, FindFrom.Barrel => barrels, FindFrom.Thief => thief,
                FindFrom.MiniBoss => miniBoss, FindFrom.Secret => secretRoom, _ => tree,
            };

            public float ChanceOf(FindFrom from) => from switch
            {
                FindFrom.Bug => bugChance, FindFrom.Fat => fatChance, FindFrom.Barrel => barrelChance, FindFrom.Secret => secretChance, _ => 1f,
            };
        }

        [Serializable]
        public class Boards
        {
            [Tooltip("Metres a board pixel.")]
            [Min(0.0005f)] public float scale = 0.0014f;
            [Tooltip("How far in front of the player a board opens (metres): close enough to touch, far enough to read.")]
            [Min(0.4f)] public float distance = 0.85f;
            [Tooltip("Its middle this far under the eyes (metres).")]
            public float underEyes = 0.22f;
            [Tooltip("Left behind by more than this (metres), or out of sight, it comes to the player again.")]
            [Min(1f)] public float followBeyond = 2.2f;
            [Tooltip("Presses count this long after it opened (seconds): the click or punch that opened it can't choose.")]
            [Min(0f)] public float readySeconds = 0.6f;
            [Tooltip("How long a choice that asks SURE? waits for the second press (seconds).")]
            [Min(1f)] public float sureSeconds = 5f;
            public Color back = new(0.07f, 0.09f, 0.16f, 0.94f);
            public Color card = new(0.16f, 0.2f, 0.32f, 1f);
            public Color lit = new(1f, 0.78f, 0.3f, 1f);
            public Color sure = new(0.85f, 0.2f, 0.16f, 1f);
            public AudioClip openSound;
            public AudioClip pressSound;
            [Range(0f, 1f)] public float volume = 0.7f;
        }

        // ------------------------------------------------------------------------------------------------ reading it

        private static AdventureSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        /// <summary>The asset, or null: there is none.</summary>
        public static AdventureSettings I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<AdventureSettings>(ResourceName);
                }
                return instance;
            }
        }

        /// <summary>For tests: these settings instead of the asset.</summary>
        public static void Use(AdventureSettings other)
        {
            instance = other;
            looked = true;
        }

        /// <summary>The new Adventure is in this game (the switch above).</summary>
        public static bool On => I != null && (I.where == Availability.Everyone || (I.where == Availability.EditorOnly && Application.isEditor));
    }
}
