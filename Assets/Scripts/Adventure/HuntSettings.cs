using System;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Hide and seek and Snowball War (plan/game/429-Hunt-Plan-Final.md, 2026-12-28): the switches and numbers of that plan in
    /// one place, Assets/Resources/Hunt And War.asset (Tools > 429 Game > Adventure > Hunt And War). Each part has a switch of
    /// its own; switched off, or with the asset gone, that part is the game from before. (Snowball War off: the Living Room's
    /// other challenges only. The old Return To Sender doesn't come back by itself.)
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Hunt And War", fileName = "Hunt And War")]
    public class HuntSettings : ScriptableObject
    {
        public const string ResourceName = "Hunt And War";

        [Header("1. The two hats, and what hide and seek pays")]
        public Picks picks = new();
        [Header("2. A real hide and seek (Midnight Reading)")]
        public Hunt hunt = new();
        public Layout[] layouts = Array.Empty<Layout>();
        [Header("3A. Snowball War (Living Room, in Return To Sender's place)")]
        public War war = new();
        [Header("3B. The Living Room bonus's boxing")]
        public Boxing box = new();
        [Header("6. Bigger challenges after a win")]
        public Bigger bigger = new();

        [Serializable]
        public class Picks
        {
            [Tooltip("The Bedroom's and the Living Room's hats: one a challenge, the other always hide and seek. No room has the " +
                     "same challenge twice in a row.")]
            public bool on = true;
            [Tooltip("Hide and seek there pays at least this many Wraps (as a challenge does).")]
            [Min(0)] public int hidePays = 20;
        }

        [Serializable]
        public class Hunt
        {
            public bool on = true;
            [Tooltip("The seven other rooms too (Book Lanes to Crooked Castle). Off: only Midnight Reading. Any of them can be tried from " +
                     "the menu (Next, in Play) either way.")]
            public bool moreRooms;
            [Tooltip("Times he has to be found: a first run, and after a win.")]
            [Range(1, 5)] public int finds = 2;
            [Range(1, 5)] public int findsAfterWin = 3;
            [Tooltip("How clever he is: a first run, then Defence I, II, III (GPT's plan of 2026-12-29).")]
            public Wits[] wits =
            {
                new() { notice = 2.2f, hear = 2.5f, away = 1.1f, sneaks = 1, speed = 1.4f, firstClue = 22f, secondClue = 36f },
                new() { notice = 3f, hear = 3.5f, away = 0.8f, sneaks = 1, speed = 1.7f, firstClue = 28f, secondClue = 42f },
                new() { notice = 3.5f, hear = 4f, away = 0.65f, sneaks = 2, speed = 1.9f, firstClue = 32f, secondClue = 46f },
                new() { notice = 4f, hear = 4.5f, away = 0.55f, sneaks = 2, speed = 2.1f, firstClue = 35f, secondClue = 50f },
            };
            [Tooltip("Found: nothing counts for this long (one hit, one find), then off he goes; a new hit on the way is a find again.")]
            [Range(0.1f, 2f)] public float safeSeconds = 0.3f;
            [Tooltip("What the player sees, side to side (degrees): out of it, or behind something, he may slip away.")]
            [Range(60f, 180f)] public float viewAngle = 110f;
            [Tooltip("At least this long between two times he slips away by himself.")]
            [Min(1f)] public float restSeconds = 6f;
            [Tooltip("Never to a place nearer to the player than this.")]
            [Min(0.5f)] public float leastFar = 1.9f;
            [Tooltip("Not found for this long: he comes out where he can be seen, and stays there.")]
            [Min(10f)] public float comeOutAt = 60f;
            [Min(0f)] public float peekJump = 3.4f;
            [Tooltip("Upward speed of his hops: slipping away, and running for it.")]
            [Min(0.5f)] public float sneakUp = 1.5f, runUp = 2.2f;
            [Tooltip("Little things where he isn't, to throw (the last one lies on its back).")]
            public GameObject[] surprises = Array.Empty<GameObject>();
            [Min(0.05f)] public float surpriseSize = 0.17f;
            [Tooltip("Halloween: the carved heads he changes between (all of one size, on the pumpkins' own material). At Christmas his face is drawn.")]
            public Mesh[] carved = Array.Empty<Mesh>();
        }

        /// <summary>
        /// Notice, hear: he's on his guard with the player this near, or something of the room smashed this near (metres). Away: not
        /// looked at for this long, he slips off. Sneaks: so many times till he's found again. Speed: his fastest (metres a second).
        /// Clues: seconds since the last find (something stirs beside him or he peeks; he laughs and peeks longer).
        /// </summary>
        [Serializable] public class Wits { public float notice, hear, away; public int sneaks; public float speed, firstClue, secondClue; }

        /// <summary>A room's furniture set another way: its own spawn points moved, some left out, a few pieces more.</summary>
        [Serializable]
        public class Layout
        {
            [Tooltip("The room variant it's for.")]
            public string variant = "bedroom.midnight";
            public Move[] moves = Array.Empty<Move>();
            [Tooltip("Spawn points that stay empty (name, and which of those with this name: 0 the first; -1 all).")]
            public Point[] leaveOut = Array.Empty<Point>();
            public Extra[] extras = Array.Empty<Extra>();
            [Tooltip("Places on the floor he may hide at.")]
            public Vector3[] hides = Array.Empty<Vector3>();

            /// <summary>The spawn point with this name (the Which-th of them).</summary>
            public Transform PointOf(Transform holder, string name, int which)
            {
                foreach (Transform t in holder)
                    if (t.name == name && which-- == 0) return t;
                return null;
            }

            public bool LeavesOut(Transform point)
            {
                foreach (var p in leaveOut)
                    if (p.name == point.name && (p.which < 0 || PointOf(point.parent, p.name, p.which) == point)) return true;
                return false;
            }
        }

        [Serializable] public class Point { public string name; public int which; }
        [Serializable] public class Move { public string point; public int which; public Vector3 at; public float turn; }
        /// <summary>Lies: on its back (a book). Optional: clutter, left out when something (or the player) is at its place.</summary>
        [Serializable] public class Extra { public GameObject prefab; public Vector3 at; public float turn; public bool lies, optional; }

        [Serializable]
        public class Boxing
        {
            public bool on = true;
            [Tooltip("Daze to knock him down, times this (on top of the level's own). Raised only after it was measured.")]
            [Min(0.5f)] public float easy = 1f, hard = 1.15f, expert = 1.3f;
            [Tooltip("Expert: a head hit counts double only while he winds up or throws, or right after a parry.")]
            public bool expertCounters = true;
            [Tooltip("Hard: the same, and also the first head hit within so many seconds after his punch ends (once for each of " +
                     "his punches). Off: as ever, whenever he's open, taunts, steps in or recovers.")]
            public bool hardCounters = true;
            [Range(0f, 1f)] public float hardRecoverSeconds = 0.2f;
            [Tooltip("Hard: this many head hits within these seconds, and he closes both gloves before his face for so long, then " +
                     "not again for the last one. 0: never.")]
            [Min(0)] public int hardCloseAfter = 3;
            [Min(0.2f)] public float hardCloseWithin = 2.6f, hardCloseSeconds = 1.5f, hardCloseRest = 3f;
            [Tooltip("Expert, after his first knockdown: his feints come after this share of the time.")]
            [Range(0.2f, 1f)] public float expertFeints = 0.65f;
            [Tooltip("Expert, after his second knockdown: the third punch running from one hand is slipped and answered, at most " +
                     "once in so many seconds.")]
            public bool expertReads = true;
            [Min(0f)] public float expertReadRest = 3f;
            [Tooltip("Expert: this many knockdowns over all the rounds are a K.O. too (three in one round stay one, and it's " +
                     "paid once). The board counts them.")]
            public bool expertStops = true;
            [Min(2)] public int expertDowns = 5;
            [Tooltip("The candies his bout pays: so many earned ones in full, then one for every so many more. The K.O.'s own " +
                     "come on top, in full. Off: every one, as before.")]
            public bool fewerCandies = true;
            [Min(0)] public int candiesInFull = 120;
            [Min(1)] public int thenOneFor = 4;

            /// <summary>What so many earned candies pay (before a K.O.'s own).</summary>
            public int Pays(int earned) =>
                !fewerCandies || earned <= candiesInFull ? earned : candiesInFull + (earned - candiesInFull) / Mathf.Max(1, thenOneFor);

            /// <summary>Knockdowns over all the rounds that end the bout at this level (0: only those in one round do).</summary>
            public int DownsToStop(Bonus.PumpkinBoxer.Level level) => expertStops && level == Bonus.PumpkinBoxer.Level.Devil ? expertDowns : 0;

            public float Times(Bonus.PumpkinBoxer.Level level) =>
                level == Bonus.PumpkinBoxer.Level.Devil ? expert : level == Bonus.PumpkinBoxer.Level.Hard ? hard : easy;
        }

        /// <summary>One level's fight.</summary>
        [Serializable]
        public class WarLevel
        {
            public string name = "First run";
            [Tooltip("Throwers in all, and how many are up at once.")]
            [Min(1)] public int throwers = 3;
            [Range(1, 3)] public int atOnce = 2;
            [Tooltip("At least this long between two balls leaving, whoever throws them (seconds).")]
            [Min(0.5f)] public float gap = 2.4f;
            [Tooltip("How long one winds up, and how long its ball flies (seconds).")]
            [Min(0.4f)] public float windUp = 1.2f;
            [Min(0.5f)] public float flight = 1.5f;
            [Tooltip("A ball's hurt, in shares of a light enemy hit (the Defence level's own times come on top, once).")]
            [Range(0f, 2f)] public float hurt = 0.5f;
            [Tooltip("Moves to another hiding place after a miss.")]
            public bool moves;
            [Tooltip("How often one only pretends to throw (never twice in a row).")]
            [Range(0f, 0.6f)] public float feint;
            [Tooltip("How many wear a bucket (two hits), and how many big slow balls come in the whole fight.")]
            [Min(0)] public int buckets, bigBalls;
        }

        [Serializable]
        public class War
        {
            public bool on = true;
            [Tooltip("First run, Defence I, II, III.")]
            public WarLevel[] levels =
            {
                new(),
                new() { name = "Defence I", throwers = 5, atOnce = 2, gap = 1.9f, windUp = 1f, flight = 1.35f, hurt = 1f, moves = true },
                new() { name = "Defence II", throwers = 7, atOnce = 3, gap = 1.55f, windUp = 0.9f, flight = 1.2f, hurt = 1f, moves = true, feint = 0.2f, buckets = 1 },
                new() { name = "Defence III", throwers = 9, atOnce = 3, gap = 1.3f, windUp = 0.85f, flight = 1.1f, hurt = 1f, moves = true, feint = 0.2f, buckets = 1, bigBalls = 1 },
            };

            [Header("The throwers")]
            [Tooltip("The heads (each brings its hat). Their other look comes with the theme.")]
            public GameObject[] heads = Array.Empty<GameObject>();
            [Tooltip("What they throw, and what their bodies are made of (a snowball, a pumpkin on Halloween).")]
            public GameObject ball;
            [Tooltip("The helmet of a two-hit one.")]
            public GameObject bucket;
            [Range(0.3f, 1.5f)] public float headScale = 0.8f;
            [Tooltip("How far from the player they may stand (metres).")]
            public Vector2 far = new(1.7f, 5.2f);
            [Tooltip("At most this many degrees off the way the player faces: the first one, and any that throws.")]
            [Range(10f, 90f)] public float firstAngle = 32f;
            [Range(30f, 120f)] public float throwAngle = 70f;
            [Tooltip("Seconds it peeks before its first wind-up, shows its face after a throw, and stays down.")]
            [Min(0f)] public float peekSeconds = 0.6f;
            [Min(1f)] public float openSeconds = 1.25f;
            [Min(0.2f)] public float downSeconds = 0.9f;
            [Tooltip("Its cover breaks or is taken away: it stands there, embarrassed, this long.")]
            [Min(0.3f)] public float caughtOutSeconds = 1.5f;
            [Tooltip("The next one comes this long after a place is free.")]
            [Min(0f)] public float nextSeconds = 0.7f;

            [Header("The balls")]
            [Min(0.08f)] public float ballSize = 0.2f;
            [Min(0.1f)] public float bigSize = 0.42f;
            [Range(0f, 1f)] public float arc = 0.34f;
            [Tooltip("How near the line from the eyes down it has to come to hit, and how long that line is (metres).")]
            [Min(0.05f)] public float hitRadius = 0.24f;
            [Min(0.1f)] public float bodyLength = 0.65f;
            [Tooltip("It may be off its aim by this much (metres).")]
            [Min(0f)] public float off = 0.09f;
            [Tooltip("What a hit sends to the player (as every light enemy hit).")]
            public string playerEvent = "Damage";
            [Tooltip("After a hit on the player no ball leaves for this long.")]
            [Min(0f)] public float mercySeconds = 2.2f;
            [Tooltip("Hard going (two hits taken in a short time, or nobody knocked out for a while): the gaps are this much longer.")]
            [Min(1f)] public float easier = 1.4f;

            [Header("Things to throw")]
            public GameObject[] books = Array.Empty<GameObject>();
            [Tooltip("Loose balls of the fight that may lie about.")]
            [Min(1)] public int mostLoose = 4;
            [Tooltip("With nothing to throw near the player for this long, a ball hangs ready.")]
            [Min(0.5f)] public float helpSeconds = 2.5f;

            [Header("Sounds")]
            public AudioClip throwSound;
            public AudioClip downSound, bonkSound, splatSound;
            [Tooltip("Nobody knocked out for this long: the laughing one comes out by himself, without the reward.")]
            [Min(20f)] public float mostQuietSeconds = 75f;

            public WarLevel Level(int level) => levels.Length > 0 ? levels[Mathf.Clamp(level, 0, levels.Length - 1)] : new WarLevel();
        }

        /// <summary>The other challenges by the run's level (0: a first run, as they always were). A row: first run, Defence I, II, III.</summary>
        [Serializable]
        public class Bigger
        {
            public bool on = true;
            [Tooltip("The Imposter: how often the right one has to be found, and how many stand there each time.")]
            public int[] imposterFinds = { 1, 2, 2, 3 };
            public int[] imposterHeads = { 4, 4, 5, 5 };
            [Tooltip("Take Cover: shots to stop.")]
            public int[] coverShots = { 3, 4, 5, 6 };
            [Tooltip("Under The Crates: shoots to free (its changed form always has 3).")]
            public int[] crates = { 2, 2, 3, 3 };
            [Tooltip("Barrel Surprise and Pillow Fight: heads to hit (Barrel Ambush has its own ten).")]
            public int[] heads = { 6, 7, 8, 9 };
            [Tooltip("Paint Panic: slimes, and how many colours.")]
            public int[] slimes = { 8, 10, 11, 12 };
            public int[] colours = { 2, 2, 3, 3 };
            [Tooltip("Build It Back: blocks to put in (over 2: one slips out again).")]
            public int[] gaps = { 2, 3, 3, 4 };
            [Tooltip("Toy Fortress: glowing blocks to break (the fifth stands in the middle).")]
            public int[] supports = { 4, 4, 5, 5 };
            [Tooltip("Bugs more in the wave after a challenge, never more than the plain room has.")]
            public int[] bugsStorage = { 0, 1, 1, 1 };
            public int[] bugsBedroom = { 0, 0, 0, 1 };
            public int[] bugsLiving = { 0, 1, 2, 2 };
            public int[] bugsPlayroom = { 0, 1, 1, 2 };
            [Header("The rooftop's tree fight")]
            [Tooltip("After a win the four stone gates open sooner. Seconds into the fight, gate by gate; a first run: 31, 62, 93, 124.")]
            public bool roof = true;
            public Vector4 gatesOne = new(12f, 62f, 93f, 124f), gatesTwo = new(12f, 40f, 82f, 114f), gatesThree = new(10f, 32f, 72f, 102f);
        }

        /// <summary>When the rooftop's gates open in this run, or null: as ever.</summary>
        public static Vector4? RoofGates
        {
            get
            {
                if (!On || !I.bigger.on || !I.bigger.roof) return null;
                int level = GreenChallenge.Now;
                return level <= 0 ? null : level == 1 ? I.bigger.gatesOne : level == 2 ? I.bigger.gatesTwo : I.bigger.gatesThree;
            }
        }

        // ------------------------------------------------------------------------------------------------ reading it

        private static HuntSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
            Trying = null;
        }

        /// <summary>The hide and seek room Always There (the others: Hunt's More Rooms).</summary>
        public const string FirstHunt = "bedroom.midnight";
        /// <summary>One asked for from the menu: it plays in this session, switched on or not.</summary>
        public static string Trying { get; set; }
        /// <summary>This hide and seek room may come up.</summary>
        public static bool HuntPlays(string variant) => HuntOn && (I.hunt.moreRooms || variant == FirstHunt || variant == Trying);

        public static HuntSettings I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<HuntSettings>(ResourceName);
                }
                return instance;
            }
        }

        /// <summary>For tests: these settings instead of the asset (null: the asset again).</summary>
        public static void Use(HuntSettings other)
        {
            instance = other;
            looked = other != null;
        }

        public static bool On => I != null && AdventureSettings.On;
        /// <summary>The Living Room's Return To Sender is Snowball War now.</summary>
        public static bool WarOn => On && I.war.on;
        public static bool PicksOn => On && I.picks.on;
        public static bool HuntOn => On && I.hunt.on;
        public static bool BoxOn => On && I.box.on;

        /// <summary>What this run's level asks of a challenge: the row's number, never less than its own. A first run, or switched off: its own.</summary>
        public static int By(Func<Bigger, int[]> row, int own)
        {
            int level = On && I.bigger.on ? GreenChallenge.Now : 0;
            if (level <= 0) return own;
            var r = row(I.bigger);
            return r == null || r.Length == 0 ? own : Mathf.Max(own, r[Mathf.Min(level, r.Length - 1)]);
        }

        /// <summary>How long the wave after this room's encounter is (0: the room's own). The Giant and hide and seek stay as they are.</summary>
        public static int WaveOf(AdventureSettings.Variant v)
        {
            if (v.wave <= 0 || v.kind == AdventureSettings.EncounterKind.None || v.kind == AdventureSettings.EncounterKind.Hunt ||
                v.kind == AdventureSettings.EncounterKind.Giant) return v.wave;
            return v.wave + By(b => v.room == RoomPlan.Bedroom ? b.bugsBedroom : v.room == RoomPlan.Living ? b.bugsLiving
                : v.room == RoomPlan.Playroom ? b.bugsPlayroom : b.bugsStorage, 0);
        }

        /// <summary>The Bedroom's or the Living Room's hide and seek (no challenge: he's somewhere among the furniture).</summary>
        public static bool IsHide(AdventureSettings.Variant v) =>
            v != null && (v.room == RoomPlan.Bedroom || v.room == RoomPlan.Living) &&
            (v.kind == AdventureSettings.EncounterKind.None || v.kind == AdventureSettings.EncounterKind.Hunt);

        /// <summary>The Wraps a room pays (before the Defence level's times).</summary>
        public static int Pays(AdventureSettings.Variant v) => PicksOn && IsHide(v) ? Mathf.Max(v.candies, I.picks.hidePays) : v.candies;

        /// <summary>This variant's furniture layout, or null: as the room always was.</summary>
        public Layout LayoutOf(string variant)
        {
            if (hunt.on)
                foreach (var l in layouts) if (l.variant == variant) return l;
            return null;
        }
    }
}
