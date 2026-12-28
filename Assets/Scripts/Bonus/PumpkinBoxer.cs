using System;
using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.VFX;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Bonus
{
    /// <summary>
    /// The pumpkin man, the sparring partner of the Pumpkin Sparring bonus (user, 2026-12-05: "a sparring pumpkin partner
    /// ... to hit, block, dodge, counter and stuffs ... stack them and create a snow man like, but actually a pumpkin man,
    /// and give it 2 pumpkins as gloves"; then: "without the stick arm and the hat ... the head movement and hand movement
    /// are only important things ... when getting punch at head, the head fly back a bit or hit at gloves, gloves react
    /// with the punch and how heavy we do to it. Give good feeling"). Three Pumpkin_On_Tree pumpkins stacked like a
    /// snowman, two more floating as gloves (no arms).
    /// - Every punch moves it, as hard as the punch was (its speed, 1-9 m/s like the fist's): its head snaps back on
    ///   springs (back and tipping, turning on an off-middle hit) and wobbles back; its gloves are knocked away, spinning,
    ///   and spring back to its guard (a hard one on its guard still rocks the head behind; a very hard one knocks the
    ///   gloves apart: open); a body shot rocks the stack; it's shoved back a little and steps in again.
    /// - It fights back like the VR boxing games' opponents (Knockout League, Creed, Thrill of the Fight): every punch of
    ///   its own is told first (the glove pulls back and glows), and defending well opens it up: guard (both fists up:
    ///   the guard shield) blocks, raised just in time it parries; one hand in the way catches it, or punch its glove away;
    ///   the head out of the way dodges it. It blocks (a glove into the way) and slips (leaning out of the way) some of the
    ///   player's punches, more each round, never two quickly in a row (combos get in), and may counter after.
    /// - Head hits win a candy (a counter, while it's open, taunting, winding up or just after its punch: 2); body shots
    ///   lower its guard; enough head hits knock it down (the stack topples, stars) and it builds itself again, quicker.
    /// - Its face shows how it feels (user, 2026-12-05: "a few more expressions, like when he's taunting or when he's
    ///   getting hurt or when he's tired or feeling crazy or even scared"), and so tells the player what's coming: the
    ///   bleh grin fighting, its tongue out taunting (and laughing when its punch lands), squeezed shut when hit, tired
    ///   (body shots, winded, between rounds, near a knockdown), crazy (a haymaker winding up, just back up from a
    ///   knockdown), scared (open for a counter, a punch it can't stop), dizzy (knocked down). Its two shoulder pumpkins
    ///   (user: "Add 2 more pumpkins to be his shoulder part") roll with its punches and shrug, hunch or droop with its
    ///   face.
    /// - Three levels, picked before the fight (user, 2026-12-05): Easy "only know basic move and punch simple, jab
    ///   sometime swing or hook"; Hard "know advance boxing move, guard with both gloves, combo jab jab swing hook and
    ///   some more combinations of hit"; Devil "can move head, move body, rotate position like an expert, do faster
    ///   combination combo, move to side of Player and do left right left right, make him move smooth like butterfly,
    ///   sting like a bee". Harder pays more candies.
    /// - Stamina (user, 2026-12-06: "add stamina meter for all them easy hard and expert Pumpkin man, so they can't spam
    ///   attack forever, let Player breath also"): it throws 5 / 8 / 10 punches (Easy / Hard / Devil; a dodged one costs
    ///   2, a body shot 1), then stands winded, gloves low, for 3 / 2.5 / 2 s: the player's breather (plain hits, once any
    ///   opening it was in is over).
    /// - Levels reworked (user, 2026-12-07: "make them more aggressive, the more aggressive they be, the more they can
    ///   make mistake, especially the easy one ... The hard one even with aggressive trait will still know how to block,
    ///   add health block for each gloves ... The expert one even when aggressive will still know to dodge, to move back
    ///   and move inside and hit our Player and do combo and taunt Player"): every level attacks more, and its mistakes
    ///   are rolled per attack (Easy most: over-committed punches that stumble or spin it, guard drops, cocky taunts);
    ///   each glove of Hard (and, lighter, the Expert) has guard health that the player's punches wear down and break;
    ///   the Expert steps in and out, slips, ducks and pulls back, reads the player and lays trap taunts. Every punch is
    ///   still told (its glow), never thrown from out of the player's view.
    /// The Sparring Round runs it (Difficulty, Begin, Round, Fighting, Leave) and pays out its Candies.
    /// </summary>
    [DisallowMultipleComponent]
    public partial class PumpkinBoxer : MonoBehaviour
    {
        // (Swing last: the numbers of the others stay as they were.)
        public enum Move { Jab, Hook, Uppercut, Haymaker, Swing }

        /// <summary>How good a boxer it is (picked before the fight).</summary>
        public enum Level { Easy, Hard, Devil }

        /// <summary>How he fights in Free Play: as his level does, never a punch, fewer, or more of them.</summary>
        public enum Temper { Normal, Passive, Defensive, Aggressive }

        /// <summary>His temper (Normal: the game's own).</summary>
        public Temper Mood { get; set; }

        private enum GuardKind { High, Closed, Low }

        /// <summary>Its faces, in the order Set Up Pumpkin Sparring makes them.</summary>
        public enum Face { Fight, Taunt, Hurt, Tired, Crazy, Scared, Dizzy }

        public enum Outcome { Hit, Blocked, Parried, Caught, Dodged }

        private enum Mode { Waiting, Guard, WindUp, Throw, Recover, Open, Taunt, LowGuard, Down, Gone }

        private enum Part { Head, Body, Glove }

        // A real taunt's kind (2026-12-07 acting, see Acting): the wiggle (gloves out wide), the flex (a glove pumped up
        // by its head), the shimmy (shoulders and jazz hands), the chin (stuck out, gloves behind its back).
        private enum TauntKind { Wiggle, Flex, Shimmy, Chin }

        // As the fist measures punches (Fist: Min Punch Speed, Impact Top Speed).
        private const float SoftestPunch = 1f;
        private const float HardestPunch = 9f;
        private const float MaxStep = 1f / 120f;
        // Every punch glows at least this long before it's thrown (its tell), however quick the combination.
        private const float ShortestWindUp = 0.2f;
        // (2026-12-10) A snap jab's tell at the least, how far it pulls back (share of a jab's), and a power punch's glove
        // size and arc (x a hook's or swing's).
        private const float ShortestSnap = 0.1f;
        private const float SnapPull = 0.3f;
        private const float PowerGloveSize = 1.15f;
        private const float PowerArc = 1.35f;

        // How it fights at one level: its punches and combinations, its guard, its head movement and footwork, how quick.
        // (Per round: 1st, 2nd, 3rd; the last one for any after.)
        [Serializable]
        private class Style
        {
            [Tooltip("Its combinations, one at random each attack. A punch is its hand, L or R (none: the other hand from " +
                     "the last punch), and the move: J jab, H hook, S swing, U uppercut, Y haymaker. \"LJ LJ RS LH\" = " +
                     "jab, jab, swing, hook. Ones longer than Longest Combo aren't picked that round, a haymaker not " +
                     "before Haymaker From (and Haymaker Every apart). Put one in twice to pick it more.")]
            public string[] combos = { "J" };
            [Tooltip("What it hits straight back with after a block or a slip (a quicker wind-up).")]
            public string[] counters = { "J" };
            public int[] longestCombo = { 1 };
            [Tooltip("Seconds a jab winds up (hooks +0.15, swings +0.2, uppercuts +0.1).")]
            public float[] windUp = { 0.8f };
            [Tooltip("Seconds between its attacks (random between).")]
            public Vector2[] gap = { new(1.4f, 2.4f) };
            [Tooltip("The chance it blocks a punch coming at its head (a glove into the way).")]
            public float[] blockChance = { 0.25f };
            [Tooltip("The chance it slips one instead (leans out of the way).")]
            public float[] slipChance = { 0.05f };
            [Tooltip("The chance it hits straight back after a block or a slip.")]
            public float[] counterChance = { 0.2f };
            [Tooltip("Daze to knock it down: a head hit adds 1, a counter 2, a body shot 0.5 (harder punches up to 40% more).")]
            public float[] knockdownAt = { 6f };
            [Tooltip("A combination's next punches wind up this share of the first's (not a haymaker: it keeps its full tell).")]
            [Range(0.1f, 1f)] public float followWindUp = 0.6f;
            [Tooltip("Its punches fly Travel times this (lower = faster).")]
            [Range(0.5f, 1.5f)] public float travelTimes = 1f;
            [Tooltip("Seconds after each punch before the next one (or its guard).")]
            [Min(0f)] public float recover = 0.25f;
            [Min(1)] public int haymakerFrom = 3;
            [Min(0.2f)] public float haymakerWindUp = 1.3f;
            [Tooltip("Seconds after a block or a slip before it can do another: a quick second punch gets in.")]
            [Min(0f)] public float defenceRest = 0.45f;
            [Tooltip("Seconds between its feints (random between; 0 = none): a glove jumps at the player, no glow.")]
            public Vector2 feintEvery;
            [Tooltip("Seconds between its taunts (random between): gloves down, a free shot.")]
            public Vector2 tauntEvery = new(9f, 14f);
            [Tooltip("High: gloves at its cheeks. Closed: both gloves up in front of its face, its eyes peeking over (go " +
                     "round it, over it, to the body, or break it). Low: hands down at its chest; it moves its head instead.")]
            public GuardKind guard;
            [Tooltip("Head and body movement: degrees it weaves from side to side, and metres it ducks as it passes the " +
                     "middle (0 = none); less as it punches, none when it's open.")]
            public float weave;
            public float duck;
            [Tooltip("Weaves (side to side) a second, random between.")]
            public Vector2 weaveSpeed = new(0.5f, 1f);
            [Tooltip("Footwork: degrees off the player's front it circles to (0 = it stays in front), degrees a second, " +
                     "and seconds between turns (random between).")]
            public float circle;
            public float circleSpeed;
            public Vector2 circleEvery = new(2f, 4f);
            [Tooltip("It steps off to the other side after its combinations.")]
            public bool pivot;
            [Tooltip("It steps in this far to punch (metres), and keeps this much farther out between its attacks.")]
            public float stepIn;
            public float stayOut;
            [Min(0.1f)] public float moveSpeed = 1.6f;
            [Tooltip("Seconds its feet take to speed up and slow down (0 = sharp): smooth footwork.")]
            [Min(0f)] public float footSmooth = 0.12f;
            [Tooltip("Side attacks: seconds between (random between; 0 = none), degrees off the player's front it dashes " +
                     "to, and its left-right-left-right punches from there.")]
            public Vector2 sideEvery;
            public float sideAngle = 55f;
            public int[] sidePunches = { 4 };
            [Tooltip("Its stamina: the punches it throws before it runs out of breath (a dodged one costs 2, a body shot it " +
                     "takes 1; 0 = no limit), then the seconds it stands winded, gloves down, getting it all back.")]
            [Min(0)] public int stamina = 8;
            [Min(0.5f)] public float breathSeconds = 2.5f;
            [Tooltip("User 2026-12-17: its stamina also comes back all the time while it fights, this much a second (a " +
                     "punch costs 1), not only once it is winded: it punches more and runs out later. 0 = only when winded.")]
            [Min(0f)] public float staminaRegen = 0.5f;
            [Tooltip("The candies it gives (not the ones it takes) times this.")]
            [Min(1)] public int candyTimes = 1;
            [Tooltip("Its boxer's bounce: metres up and down, and bounces a second.")]
            [Min(0f)] public float bounce = 0.025f;
            [Min(0.1f)] public float bouncesPerSecond = 1.8f;
            [Tooltip("Its taunt is a quick foot shuffle (Ali's).")]
            public bool shuffle;
            [Tooltip("The glow of a glove about to punch (its material's emission): the tell's colour. Keep its green and " +
                     "blue low: the night grading fades a bright orange to cream.")]
            [ColorUsage(false)] public Color glow = new(1f, 0.16f, 0f, 1f);

            // ----- 2026-12-07: mistakes, guard health, footwork, defence and reads (0 / off = as before) -----
            [Header("Mistakes (rolled per attack: the more it attacks, the more it blunders)")]
            [Tooltip("A dodged punch opens it this many times as long (Open Seconds x this; a haymaker too).")]
            [Min(0f)] public float missOpenTimes = 1f;
            [Tooltip("A dodged swing (or an over-committed hook) spins it round, dizzy, Spin Degrees.")]
            public bool missSpin;
            [Min(0f)] public float spinDegrees = 90f;
            [Tooltip("Seconds it's open when the player's guard shield stops its punch and holds (0 = none).")]
            [Min(0f)] public float blockedOpen;
            [Tooltip("The chance an attack is over-committed (per round): its biggest punch (never a haymaker) winds up " +
                     "Over Wind Up longer and wider, with a crazy face and a laugh, and it lunges in; if that punch " +
                     "doesn't land it stumbles on past, open at least Stumble Seconds (a block, a parry, a catch: 80%).")]
            public float[] overCommit = { 0f };
            [Min(0f)] public float overWindUp = 0.25f;
            [Min(0f)] public float stumbleSeconds = 1.4f;
            [Tooltip("The chance (per round) it drops its guard to its belly after a combination of at least Drop From " +
                     "punches, for Drop Seconds (not winded: head hits there are counters).")]
            public float[] dropChance = { 0f };
            [Min(1)] public int dropFrom = 1;
            [Min(0.1f)] public float dropSeconds = 0.8f;
            [Tooltip("The chance it taunts after an attack that landed a punch (cocky: always a free shot).")]
            [Range(0f, 1f)] public float tauntOnHit;

            [Header("Guard health (per glove; 0 = none: one hard punch knocks its guard apart instead)")]
            [Tooltip("Each glove's guard health (per round). The player's punches on a glove that guards wear it down " +
                     "(the man's Guard Damage), a step darker each quarter; at 0 that glove drops to its belly and can't " +
                     "block or punch for Guard Broken Seconds, then comes back at Guard Back At. Both broken: open " +
                     "Shatter Seconds.")]
            public float[] guardHp = { 0f };
            public float[] guardBrokenSeconds = { 3f };
            [Range(0.1f, 1f)] public float guardBackAt = 0.5f;
            [Tooltip("Seconds after its last hit before a glove's guard health comes back, and how much a second.")]
            [Min(0f)] public float guardRegenDelay = 1.2f;
            [Min(0f)] public float guardRegen = 22f;
            [Min(0f)] public float shatterSeconds = 1.6f;
            [Tooltip("A body shot takes this off each glove's guard health too.")]
            [Min(0f)] public float bodyGuardDrain = 6f;

            [Header("Footwork and defence")]
            [Tooltip("Metres a second it steps in and out (Step In, Stay Out).")]
            [Min(0.1f)] public float rangeSpeed = 0.9f;
            [Tooltip("The chance (per round) it pulls back out of reach from a punch at its head, then may counter.")]
            public float[] pullChance = { 0f };
            [Tooltip("It ducks under a punch coming across (a hook, a swing) instead of slipping it.")]
            public bool duckHooks;
            [Tooltip("The chance (per round) a taunt is a trap: a crazy face, gloves kept in (a real one: tongue out, " +
                     "gloves out wide); a punch into a trap is dodged for sure and countered.")]
            public float[] tauntTrap = { 0f };
            [Tooltip("It taunts from out of reach, planted, beckoning: the free shot costs the player a step in.")]
            public bool tauntOutside;
            [Tooltip("The chance (per round) it taunts after dodging two punches within 3 s (missed me: a free shot).")]
            public float[] missedMe = { 0f };

            [Header("Reading the player (0 = off)")]
            [Tooltip("Seconds after a feint in which a punch at it is dodged for sure and countered (it baited it).")]
            [Min(0f)] public float baitSeconds;
            [Tooltip("The chance (per round) its other glove follows a feint for real (feint and go; still told).")]
            public float[] feintAndGo = { 0f };
            [Tooltip("Seconds the player's hands may hang low before it punishes it (armed again once a hand comes up), " +
                     "and seconds the guard shield may stay up before it throws a guard breaker.")]
            [Min(0f)] public float punishGuardDown;
            [Min(0f)] public float breakTurtle;
            [Tooltip("A fast punch at it that falls short (out of its reach): it may step in and counter.")]
            public bool punishWhiffs;

            // ----- 2026-12-10 (user: "sometime do faster punch like jab or strong punch like a swing or hook, make the
            // hard and expert move more and do fake more, right now their punches look so obvious"; 0 / off = as before) -----
            [Header("Snap jabs, power punches, fakes (0 = off)")]
            [Tooltip("The chance (per round) a jab is a snap jab: hardly pulled back (a third of the way), a short tell " +
                     "(Snap Wind Up seconds) and a quicker flight (Snap Travel x a jab's).")]
            public float[] snapChance = { 0f };
            [Min(0.05f)] public float snapWindUp = 0.16f;
            [Range(0.3f, 1f)] public float snapTravel = 0.7f;
            [Tooltip("The chance (per round) a hook or a swing is a power punch: its shoulders turn away and then into it, " +
                     "pulled back wider, a bigger glove on a wider arc; it hurts more (Boxing Gate's Power Hits, a candy more " +
                     "in the sparring), shakes more and costs the guard shield Power Shield times as much.")]
            public float[] powerChance = { 0f };
            [Tooltip("The chance (per round) a punch of a combination comes after a fake: its other glove pulls back as a " +
                     "punch's does (glow and all) for Fake Seconds, then this one goes, quicker.")]
            public float[] fakeChance = { 0f };
            [Min(0.05f)] public float fakeSeconds = 0.25f;
            [Tooltip("The share of its feints (between attacks) that are fake wind-ups (a real punch's pull-back and glow, " +
                     "then back to its guard) instead of a quick glove jump.")]
            [Range(0f, 1f)] public float fakeFeints;
            [Tooltip("Each wind-up of its combinations is this much longer or shorter at random (0.3 = 70% to 130%; not a " +
                     "haymaker's): no steady beat to read.")]
            [Range(0f, 0.6f)] public float rhythmJitter;

            // ----- 2026-12-16 (user: "make them AI fight better, move - block - combo - fake - counter. Make them
            // dangerous"; 0 / off = as before) -----
            [Header("Ring smarts (0 = off)")]
            [Tooltip("It learns the player's habits: the chance (per round) added to stopping a punch from the hand they " +
                     "throw most (of their last 8 punches at it: all from one hand = all of it, half and half = none). A " +
                     "read that strong (3 in 4 or more) is countered for sure.")]
            public float[] habitRead = { 0f };
            [Tooltip("Its counters come over the top: the first punch from its glove on the side of the player's punching " +
                     "hand (that side of their face is open as the arm comes back).")]
            public bool counterOverTop;
            [Tooltip("The chance (per round) a counter's first punch is a power punch (a hook or a swing) or a snap jab.")]
            public float[] counterPower = { 0f };
            [Tooltip("The chance (per round) it aims a combination at the open side: one of the player's hands away from " +
                     "their face, its big punch (a hook, a swing, an uppercut) comes from its glove on that side.")]
            public float[] openSide = { 0f };
            [Tooltip("It smells blood: the chance (per round) a punch that lands brings one more straight after it (the " +
                     "other glove, a hook or a jab, quick), at most Blood Most more an attack (each costs its stamina).")]
            public float[] smellBlood = { 0f };
            [Min(0)] public int bloodMost = 2;
            [Tooltip("While the player holds the guard shield up, its feints come this much sooner (0.5 = twice as often): " +
                     "it works the shell open.")]
            [Range(0.2f, 1f)] public float shellFeints = 1f;
            [Tooltip("The chance (per round) it gets out after two head hits within Escape Window seconds (in its guard: " +
                     "not in an opening the player earned): it pulls back out of reach and steps round to the other side, " +
                     "then comes straight back in with a counter. No standing there eating a combination.")]
            public float[] escapeChance = { 0f };
            [Min(0.2f)] public float escapeWindow = 1.2f;
            [Tooltip("Against a busy player (3 or more punches at it within 2 s) it times them: it waits (1.2 s at most) " +
                     "for their next punch and counters into the gap as their arm comes back (a counter's quick tell, " +
                     "over the top), this chance (per round). A spammer no longer catches every one of its wind-ups.")]
            public float[] gapCounter = { 0f };
        }

        [Header("Parts (Set Up Pumpkin Sparring fills them)")]
        [Tooltip("The stack's pivot on the floor: it leans, bounces, sways and slips.")]
        [SerializeField] private Transform body;
        [SerializeField] private Transform bottom;
        [SerializeField] private Transform middle;
        [Tooltip("The head's pivot at its base (its neck): it tips back around it.")]
        [SerializeField] private Transform head;
        [Tooltip("The middle of its head (it aims, guards and is hit round it).")]
        [SerializeField] private Transform facePoint;
        [SerializeField] private Transform leftGlove;
        [SerializeField] private Transform rightGlove;
        [Tooltip("The shoulder pumpkins' pivots (their middles), on the stack.")]
        [SerializeField] private Transform leftShoulder;
        [SerializeField] private Transform rightShoulder;
        [Tooltip("Its faces on the head, by Face (Fight, Taunt, Hurt, Tired, Crazy, Scared, Dizzy): one shows at a time.")]
        [SerializeField] private GameObject[] faces = Array.Empty<GameObject>();

        [Header("Size and place")]
        [Tooltip("Its head's middle over the floor at scale 1 (metres): it's scaled so that's the player's eyes less Below " +
                 "Eyes (within Scale Range).")]
        [Min(0.1f)] [SerializeField] private float headHeight = 1.06f;
        [SerializeField] private float belowEyes = 0.08f;
        [SerializeField] private Vector2 scaleRange = new(0.85f, 1.45f);
        [Tooltip("How far its head's middle keeps from the player's eyes while it fights (metres, flat).")]
        [Min(0.3f)] [SerializeField] private float distance = 0.85f;
        [Tooltip("...and between rounds.")]
        [Min(0.3f)] [SerializeField] private float restDistance = 1.4f;
        [Tooltip("It leans its head towards the player this much (degrees).")]
        [Range(0f, 25f)] [SerializeField] private float lean = 8f;
        [Tooltip("Its head's skin never comes nearer the player's eyes than this, even leaning into a punch (metres; its " +
                 "feet give way).")]
        [Min(0.1f)] [SerializeField] private float headRoom = 0.3f;
        [Min(0f)] [SerializeField] private float turnSpeed = 270f;
        [Tooltip("Degrees a second it walks round to stay in front of the player's face (its level's circling on top).")]
        [Min(0f)] [SerializeField] private float frontPull = 35f;
        [Tooltip("It stays this near where it came (metres); a player who walks out after it takes it past (it keeps its " +
                 "distance); when they look back at the edge, it waits there.")]
        [Min(0.5f)] [SerializeField] private float stayWithin = 3.5f;

        [Header("Its levels (picked before the fight)")]
        [Tooltip("Easy: jabs, now and then a swing or a hook, one at a time (a double jab in the last round); slow tells, " +
                 "gloves at its cheeks, no feints, it stands in front.")]
        [SerializeField] private Style easy = EasyStyle();
        [Tooltip("Hard: real combinations (1-2, 1-1-2, 1-2-3, 2-3-2, jab jab swing hook ...), both gloves up in front of " +
                 "its face, more blocks and counters, feints, a little head movement, it circles a little; the haymaker " +
                 "from round 2.")]
        [SerializeField] private Style hard = HardStyle();
        [Tooltip("Devil: hands low, its head and body always moving (it weaves and ducks), it circles and steps off to the " +
                 "other side after punching, steps in with fast long combinations, and dashes to the player's side for " +
                 "left-right-left-right; smooth quick feet, a light bounce (float like a butterfly, sting like a bee).")]
        [SerializeField] private Style devil = DevilStyle();

        // The levels' numbers (user 2026-12-07; static, so Tools > 429 Game > Bonus > Pumpkin Man Level Styles can write
        // them into the prefab: run it after changing them).
        // EASY: busy and sloppy. Twice as many attacks, the same slow tells; it lunges in, over-commits, stumbles, spins
        // on a missed swing, bounces off a guard, drops its guard, taunts after landing one, gasses out (5, 3.5 s).
        private static Style EasyStyle() => new()
        {
            combos = new[] { "J", "J", "J", "LJ LJ", "RS", "LH", "LJ RS", "RS LS", "LJ RJ", "RY" },
            counters = new[] { "J", "LJ RJ" },
            longestCombo = new[] { 2, 2, 3 },
            windUp = new[] { 0.95f, 0.85f, 0.75f },
            gap = new[] { new Vector2(1f, 1.6f), new Vector2(0.9f, 1.5f), new Vector2(0.8f, 1.3f) },
            blockChance = new[] { 0.12f, 0.15f, 0.18f },
            slipChance = new[] { 0f, 0.03f, 0.05f },
            counterChance = new[] { 0.1f, 0.15f, 0.2f },
            knockdownAt = new[] { 5f, 6f, 6f },
            followWindUp = 0.7f,
            travelTimes = 1.15f,
            recover = 0.35f,
            // (User 2026-12-07: keep its haymaker from round 3, the longest tell in the game.)
            haymakerFrom = 3,
            haymakerWindUp = 1.5f,
            defenceRest = 0.6f,
            tauntEvery = new Vector2(7f, 11f),
            guard = GuardKind.High,
            stepIn = 0.12f,
            moveSpeed = 1.3f,
            footSmooth = 0.12f,
            stamina = 5,
            breathSeconds = 3.5f,
            staminaRegen = 0.4f,
            candyTimes = 1,
            bounce = 0.025f,
            bouncesPerSecond = 1.6f,
            glow = new Color(1f, 0.42f, 0.02f, 1f),
            missOpenTimes = 1.5f,
            missSpin = true,
            spinDegrees = 90f,
            blockedOpen = 0.5f,
            overCommit = new[] { 0.35f, 0.45f, 0.55f },
            overWindUp = 0.25f,
            stumbleSeconds = 1.4f,
            dropChance = new[] { 0.4f, 0.35f, 0.3f },
            dropFrom = 1,
            dropSeconds = 1.1f,
            tauntOnHit = 0.2f,
            rangeSpeed = 0.9f,
            // (2026-12-10: now and then a quicker jab, still told, and a power swing or hook; no fakes at Easy.)
            snapChance = new[] { 0.15f, 0.2f, 0.25f },
            snapWindUp = 0.35f,
            snapTravel = 0.85f,
            powerChance = new[] { 0.25f, 0.3f, 0.35f },
        };

        // HARD: a pressure fighter behind a closed guard. More and longer combinations, more blocks and counters, and a
        // guard health bar per glove (90 / 100 / 110) that the player wears down and breaks (3 / 2.7 / 2.4 s without it).
        private static Style HardStyle() => new()
        {
            combos = new[]
            {
                "LJ", "RJ", "LH", "LJ RJ", "LJ LJ", "LH RJ", "RJ LH", "LJ RJ LH", "LJ LJ RJ", "LJ RU LH", "RJ LH RJ",
                "LJ RS LH", "LJ LJ RS LH", "LJ LJ RS LH", "LJ LJ RS LH", "LJ RJ LH RJ", "LJ RJ LU RH", "RY",
                "LH RH", "RJ LH RU", "LJ RJ LH RU", "LJ RJ LH RJ LH",
                // (2026-12-10: more swings in the mix.)
                "LJ RS", "RS LH", "LJ LJ RS",
            },
            counters = new[] { "LJ", "RJ", "LH", "LJ RJ" },
            longestCombo = new[] { 4, 4, 5 },
            windUp = new[] { 0.75f, 0.65f, 0.55f },
            gap = new[] { new Vector2(0.9f, 1.4f), new Vector2(0.8f, 1.25f), new Vector2(0.65f, 1.05f) },
            blockChance = new[] { 0.4f, 0.48f, 0.55f },
            slipChance = new[] { 0.08f, 0.12f, 0.15f },
            // (2026-12-16: 0.45 / 0.55 / 0.65, was 0.4 / 0.5 / 0.6.)
            counterChance = new[] { 0.45f, 0.55f, 0.65f },
            knockdownAt = new[] { 6f, 7f, 8f },
            followWindUp = 0.38f,
            travelTimes = 0.9f,
            recover = 0.08f,
            haymakerFrom = 2,
            haymakerWindUp = 1.3f,
            defenceRest = 0.45f,
            // (2026-12-10: feints, head movement and footwork up: was feints every 2-4 s, weave 4, duck 0.04, weave speed
            // 0.4-0.8, circle 15 at 25 a second every 2.5-4.5 s, step in 0.08, no stay out, no pivot, move speed 1.6.)
            feintEvery = new Vector2(1.2f, 2.6f),
            tauntEvery = new Vector2(11f, 16f),
            guard = GuardKind.Closed,
            weave = 8f,
            duck = 0.07f,
            weaveSpeed = new Vector2(0.6f, 1.1f),
            circle = 30f,
            circleSpeed = 50f,
            circleEvery = new Vector2(1.5f, 3f),
            pivot = true,
            stepIn = 0.14f,
            stayOut = 0.1f,
            moveSpeed = 2f,
            footSmooth = 0.15f,
            // (User 2026-12-07: 10, was 8.)
            stamina = 10,
            breathSeconds = 2.5f,
            staminaRegen = 0.5f,
            candyTimes = 2,
            bounce = 0.03f,
            bouncesPerSecond = 2f,
            glow = new Color(1f, 0.16f, 0f, 1f),
            missOpenTimes = 1f,
            overCommit = new[] { 0.06f, 0.08f, 0.1f },
            stumbleSeconds = 1f,
            spinDegrees = 50f,
            dropChance = new[] { 0.1f, 0.08f, 0.06f },
            dropFrom = 1,
            dropSeconds = 0.5f,
            guardHp = new[] { 90f, 100f, 110f },
            guardBrokenSeconds = new[] { 3f, 2.7f, 2.4f },
            guardBackAt = 0.5f,
            guardRegenDelay = 1.2f,
            guardRegen = 22f,
            shatterSeconds = 1.6f,
            bodyGuardDrain = 6f,
            rangeSpeed = 1.5f,
            punishGuardDown = 1.5f,
            breakTurtle = 3f,
            // (2026-12-10: snap jabs, power hooks/swings, fakes, an uneven beat.)
            snapChance = new[] { 0.3f, 0.35f, 0.4f },
            snapWindUp = 0.16f,
            snapTravel = 0.7f,
            powerChance = new[] { 0.35f, 0.4f, 0.45f },
            fakeChance = new[] { 0.15f, 0.2f, 0.25f },
            fakeSeconds = 0.25f,
            fakeFeints = 0.4f,
            rhythmJitter = 0.3f,
            // (2026-12-16 ring smarts: reads habits, counters over the top, finds the open side, follows up a landed
            // punch once, baits and feints and goes, works a held shell.)
            habitRead = new[] { 0.2f, 0.25f, 0.3f },
            counterOverTop = true,
            counterPower = new[] { 0.25f, 0.3f, 0.35f },
            openSide = new[] { 0.4f, 0.5f, 0.6f },
            smellBlood = new[] { 0.35f, 0.4f, 0.45f },
            bloodMost = 1,
            shellFeints = 0.6f,
            escapeChance = new[] { 0.3f, 0.35f, 0.4f },
            gapCounter = new[] { 0.4f, 0.5f, 0.6f },
            baitSeconds = 0.3f,
            feintAndGo = new[] { 0.2f, 0.25f, 0.3f },
        };

        // EXPERT (Devil): the menace. Waits out of reach, steps in to strike and back out, long fast combinations with
        // rhythm breaks, side attacks; slips, ducks hooks and pulls back, then counters; punishes dropped hands, a held
        // guard and whiffs; feints that bait or go; taunts, a quarter to 40% of them traps; light guard health.
        // Beatable: caught stepping in, real taunts, missed haymakers, tail drops, smothered flurries, winded (13, 2 s).
        private static Style DevilStyle() => new()
        {
            combos = new[]
            {
                "LJ RJ", "LJ RJ LH", "LJ RJ LJ RJ", "LH RJ LH", "RU LH RJ", "LJ LJ RJ LH", "LJ RJ LH RJ", "RJ LH RJ LH",
                "LJ RS LH RU", "LJ LJ RJ LH RJ", "LJ RJ LJ RJ LJ RJ", "LJ RY", "RY",
                "LJ RJ LH RU LH", "LH RH LH", "RJ LU RH LJ", "LJ . RJ LH", "LJ RJ . LH RJ",
                // (2026-12-10: more swings in the mix.)
                "LJ RS LH", "RS LH RJ",
            },
            counters = new[] { "LJ RJ", "LH RJ", "RU LH", "LJ RJ LJ", "LJ RJ LH" },
            longestCombo = new[] { 4, 5, 6 },
            windUp = new[] { 0.55f, 0.5f, 0.45f },
            gap = new[] { new Vector2(0.7f, 1.15f), new Vector2(0.6f, 1f), new Vector2(0.5f, 0.9f) },
            blockChance = new[] { 0.18f, 0.2f, 0.22f },
            slipChance = new[] { 0.3f, 0.35f, 0.4f },
            counterChance = new[] { 0.6f, 0.7f, 0.8f },
            knockdownAt = new[] { 7f, 8f, 9f },
            followWindUp = 0.38f,
            travelTimes = 0.8f,
            recover = 0.05f,
            haymakerFrom = 1,
            haymakerWindUp = 1.05f,
            defenceRest = 0.35f,
            // (2026-12-10: feints, head movement and footwork up: was feints every 1.5-3.5 s, weave 12, duck 0.12, weave
            // speed 0.7-1.4, circle 40 at 75 a second every 0.9-2.2 s, move speed 2.6, bounce 0.03 x 2.3.)
            feintEvery = new Vector2(0.9f, 2.2f),
            tauntEvery = new Vector2(8f, 12f),
            guard = GuardKind.Low,
            weave = 15f,
            // (Its roll at the ends of a weave lowers the head too: this is the U of its bob and weave.)
            duck = 0.14f,
            weaveSpeed = new Vector2(0.9f, 1.6f),
            circle = 55f,
            circleSpeed = 100f,
            circleEvery = new Vector2(0.7f, 1.6f),
            pivot = true,
            stepIn = 0.15f,
            stayOut = 0.3f,
            moveSpeed = 3f,
            footSmooth = 0.22f,
            sideEvery = new Vector2(5f, 8f),
            sideAngle = 55f,
            sidePunches = new[] { 4, 5, 6 },
            // (User 2026-12-07: 13, was 10.)
            stamina = 13,
            breathSeconds = 2f,
            staminaRegen = 0.6f,
            candyTimes = 3,
            bounce = 0.035f,
            bouncesPerSecond = 2.6f,
            shuffle = true,
            glow = new Color(1f, 0.02f, 0f, 1f),
            missOpenTimes = 0.7f,
            overCommit = new[] { 0.03f, 0.04f, 0.05f },
            stumbleSeconds = 0.8f,
            spinDegrees = 40f,
            dropChance = new[] { 0.15f, 0.2f, 0.25f },
            dropFrom = 4,
            dropSeconds = 0.45f,
            tauntOnHit = 0.15f,
            guardHp = new[] { 60f, 60f, 70f },
            guardBrokenSeconds = new[] { 1.8f, 1.6f, 1.4f },
            guardBackAt = 0.6f,
            guardRegenDelay = 0.8f,
            guardRegen = 35f,
            shatterSeconds = 1.2f,
            bodyGuardDrain = 4f,
            rangeSpeed = 2.4f,
            pullChance = new[] { 0.12f, 0.15f, 0.18f },
            duckHooks = true,
            tauntTrap = new[] { 0.25f, 0.35f, 0.4f },
            tauntOutside = true,
            missedMe = new[] { 0.4f, 0.5f, 0.5f },
            baitSeconds = 0.45f,
            feintAndGo = new[] { 0.4f, 0.5f, 0.6f },
            punishGuardDown = 0.8f,
            breakTurtle = 2f,
            punishWhiffs = true,
            // (2026-12-10: snap jabs, power hooks/swings, fakes, an uneven beat.)
            snapChance = new[] { 0.4f, 0.45f, 0.5f },
            snapWindUp = 0.13f,
            snapTravel = 0.65f,
            powerChance = new[] { 0.4f, 0.45f, 0.5f },
            fakeChance = new[] { 0.25f, 0.3f, 0.35f },
            fakeSeconds = 0.22f,
            fakeFeints = 0.5f,
            rhythmJitter = 0.4f,
            // (2026-12-16 ring smarts: the most of each.)
            habitRead = new[] { 0.3f, 0.35f, 0.4f },
            counterOverTop = true,
            counterPower = new[] { 0.4f, 0.45f, 0.5f },
            openSide = new[] { 0.7f, 0.8f, 0.9f },
            smellBlood = new[] { 0.5f, 0.55f, 0.6f },
            bloodMost = 2,
            shellFeints = 0.5f,
            escapeChance = new[] { 0.5f, 0.55f, 0.6f },
            gapCounter = new[] { 0.6f, 0.7f, 0.8f },
        };

#if UNITY_EDITOR
        /// <summary>Editor (the Pumpkin Man Level Styles menu): its three levels set to the numbers in this file.</summary>
        public void WriteLevelStylesFromCode()
        {
            easy = EasyStyle();
            hard = HardStyle();
            devil = DevilStyle();
        }
#endif

        [Header("Feel: how it takes a punch (x = the softest punch, y = the hardest)")]
        [Tooltip("How fast its head is knocked back (m/s): how far it flies back.")]
        [SerializeField] private Vector2 headKnock = new(0.8f, 4.5f);
        [Tooltip("How fast its head tips back and turns (degrees a second).")]
        [SerializeField] private Vector2 headTip = new(110f, 800f);
        [Tooltip("Its head's spring: x = wobbles a second, y = damping (0 = wobbles on, 1 = no wobble).")]
        [SerializeField] private Vector2 headSpring = new(2.2f, 0.36f);
        [Tooltip("The farthest its head goes: x = metres, y = degrees.")]
        [SerializeField] private Vector2 headMost = new(0.32f, 55f);
        [Tooltip("How fast a glove is knocked away (m/s).")]
        [SerializeField] private Vector2 gloveKnock = new(0.9f, 5.5f);
        [Tooltip("How fast a glove spins when it's hit (degrees a second).")]
        [SerializeField] private Vector2 gloveSpin = new(150f, 900f);
        [Tooltip("The gloves' spring back to the guard: x = wobbles a second, y = damping.")]
        [SerializeField] private Vector2 gloveSpring = new(2.8f, 0.5f);
        [Tooltip("The share of a punch on its guard that the head behind it takes.")]
        [Range(0f, 1f)] [SerializeField] private float guardRock = 0.3f;
        [Tooltip("A punch this hard on its guard (m/s) knocks the gloves apart: open for Guard Break Seconds.")]
        [Min(1f)] [SerializeField] private float guardBreakSpeed = 7f;
        [Min(0f)] [SerializeField] private float guardBreakSeconds = 0.8f;
        [Tooltip("How fast the stack rocks from a body shot (degrees a second; a head hit a fifth of that).")]
        [SerializeField] private Vector2 bodyRock = new(40f, 170f);
        [Tooltip("The stack's spring: x = wobbles a second, y = damping.")]
        [SerializeField] private Vector2 bodySpring = new(1.4f, 0.3f);
        [Tooltip("How fast the whole man is shoved back (m/s): it staggers back (about a sixth of it in metres), then steps " +
                 "in again.")]
        [SerializeField] private Vector2 shove = new(0.2f, 1f);
        [Tooltip("A counter knocks it this much harder.")]
        [Min(1f)] [SerializeField] private float counterHarder = 1.3f;
        [Tooltip("How fast a punch on a shoulder knocks that shoulder back (m/s).")]
        [SerializeField] private Vector2 shoulderKnock = new(0.5f, 2.2f);
        [Tooltip("How much a shoulder follows its glove: x = its share of the glove's way off its guard, y = the most " +
                 "(metres at scale 1). It rolls in with a punch and back with a wind-up.")]
        [SerializeField] private Vector2 shoulderFollow = new(0.22f, 0.07f);
        [Tooltip("Its punching shoulder drives with the punch (2026-12-09, \"improve the realism of his pose\"): x = its " +
                 "share of the glove's way off its guard, y = the most (metres at scale 1), instead of Shoulder Follow's " +
                 "while that glove punches (back with a wind-up, through with the throw); z = the other shoulder goes the " +
                 "other way, this share of it (its shoulders turn round its spine). Looks only: its gloves fly as before.")]
        [SerializeField] private Vector3 shoulderDrive = new(0.4f, 0.15f, 0.6f);
        [Tooltip("Its weight into its punches (degrees; 2026-12-09): x = a hook or swing tips its top away from the " +
                 "punching side as it throws (its weight onto the other foot); y = an uppercut dips to its punching side " +
                 "as it winds up, and rises the other way, half as far, as it throws. Looks only.")]
        [SerializeField] private Vector2 punchWeight = new(5f, 8f);
        [Tooltip("Its guard glove at its chin while the other one punches (2026-12-09): how much its guard spot turns with " +
                 "the stack's twist, lean and roll (0 = stays square to the player, its arm stretching as it turns away; " +
                 "1 = turns right round with it). Moves where that glove guards during its own punches.")]
        [Range(0f, 1f)] [SerializeField] private float chinRide = 1f;

        [Header("Faces (how long each shows)")]
        [Tooltip("The hurt face after a head hit: x = the softest punch, y = the hardest (and a counter). A hard body shot " +
                 "shows it for x.")]
        [SerializeField] private Vector2 hurtFaceSeconds = new(0.35f, 0.8f);
        [Tooltip("It laughs at the player (the taunt face) after its punch lands.")]
        [Min(0f)] [SerializeField] private float laughFaceSeconds = 1.2f;
        [Tooltip("It looks crazy after it builds itself again from a knockdown.")]
        [Min(0f)] [SerializeField] private float crazyAfterKnockdown = 2.5f;
        [Tooltip("It looks scared at a punch it sees coming and doesn't block or slip.")]
        [Min(0f)] [SerializeField] private float flinchSeconds = 0.3f;
        [Tooltip("It looks tired from this share of the daze that knocks it down.")]
        [Range(0f, 1f)] [SerializeField] private float tiredAtDaze = 0.65f;

        [Header("Tougher by the level the player picked (user plan 429-UI-Slots-Boxing, 2026-12-23)")]
        [Tooltip("Times the daze that knocks it down, by the level the PLAYER picked, not its own: x Easy, y Hard, z Expert. " +
                 "The Boxing Gate and the Sparring Round set it once as it comes (Daze Times For); anything else keeps 1.")]
        [SerializeField] private Vector3 dazeByPick = new(1f, 1.4f, 1.8f);

        [Header("Its defence (its level says how often)")]
        [Tooltip("A fist this fast (m/s) coming at its head within Notice Distance of it is a punch it sees.")]
        [Min(0.5f)] [SerializeField] private float noticeSpeed = 1f;
        [Min(0.1f)] [SerializeField] private float noticeDistance = 0.5f;
        [Min(0.1f)] [SerializeField] private float blockSeconds = 0.45f;
        [Tooltip("A slip: degrees it leans to the side (or back), and for how long.")]
        [SerializeField] private float slipSide = 13f;
        [SerializeField] private float slipBack = 12f;
        [Min(0.1f)] [SerializeField] private float slipSeconds = 0.42f;
        [Tooltip("A pull back (its level's Pull Chance): how fast its feet jump back from the punch (m/s; it goes about " +
                 "a sixth of it in metres). A duck (Duck Hooks): metres its head goes down.")]
        [Min(0f)] [SerializeField] private float pullSpeed = 1.9f;
        [Min(0f)] [SerializeField] private float duckDeep = 0.16f;

        [Header("Guard health (its level's Guard Hp, per glove)")]
        [Tooltip("What the player's punch on a guarding glove takes off: x = the softest punch, y = the hardest.")]
        [SerializeField] private Vector2 guardDamage = new(6f, 34f);
        [Tooltip("A flying fist's share of that (and it never knocks a guard apart in one punch).")]
        [Range(0f, 1f)] [SerializeField] private float flyingGuardShare = 0.5f;
        [Tooltip("A flying fist landing on its head this soon after it dodged that hand's punch only grazes it (no score).")]
        [Min(0f)] [SerializeField] private float grazeWindow = 0.6f;
        [Tooltip("Reading the player: both hands this far under the eyes (metres) is a dropped guard.")]
        [Min(0f)] [SerializeField] private float readHandsLow = 0.35f;

        [Header("Guard (metres from its head's middle at scale 1: x out to the glove's side, y up, z towards the player)")]
        [Tooltip("Fighting (Easy): up at its cheeks, its face open (it blocks with a glove when it sees a punch coming).")]
        [SerializeField] private Vector3 highGuard = new(0.33f, -0.04f, 0.1f);
        [Tooltip("Fighting (Hard): both gloves up in front of its face, its eyes peeking over (all 0: worked out from the " +
                 "sizes of its head and gloves).")]
        [SerializeField] private Vector3 closedGuard;
        [Tooltip("Fighting (Devil): hands low at its chest, its face open (all 0: worked out from the cheeks' guard).")]
        [SerializeField] private Vector3 lowHands;
        [Tooltip("After body shots: down in front of its belly, its face open.")]
        [SerializeField] private Vector3 lowGuard = new(0.17f, -0.33f, 0.33f);
        [Tooltip("Open (after a miss, a parry, a catch) and taunting: out wide and low.")]
        [SerializeField] private Vector3 openGuard = new(0.45f, -0.38f, 0f);
        [Tooltip("Before the bell and between rounds: down by its sides.")]
        [SerializeField] private Vector3 restGuard = new(0.38f, -0.35f, 0.06f);

        [Header("Its punches (its level says which, how quick and how many)")]
        [Tooltip("The fewest seconds from one haymaker to the next.")]
        [Min(0f)] [SerializeField] private float haymakerEvery = 9f;
        [Tooltip("Seconds a punch flies: jab, hook, uppercut, haymaker (times its level's Travel Times). It's aimed where " +
                 "the eyes are late in its wind-up (60%), so a slip started on the tell counts; a step back out of its " +
                 "reach makes it fall short.")]
        [SerializeField] private Vector4 travel = new(0.25f, 0.3f, 0.28f, 0.32f);
        [Tooltip("...and a swing (wide and round, from farther out than a hook).")]
        [Min(0.05f)] [SerializeField] private float swingTravel = 0.36f;
        [Tooltip("A power punch (its level's Power Chance: a hook or a swing) costs the guard shield this many times a " +
                 "normal one's.")]
        [Min(1f)] [SerializeField] private float powerShield = 1.5f;
        [Tooltip("A punch that lands flinches the player's view (View Flinch: a few degrees away from it, then back; user " +
                 "2026-12-10: \"make getting punch by snowman flinch Player's view a bit\"): this times the sizes in the " +
                 "code (a jab 2.5 degrees, a hook or swing 3 and turned 4-5, a haymaker 6; a power punch 1.5x). 0 = off.")]
        [Range(0f, 3f)] [SerializeField] private float playerFlinch = 1f;
        [Tooltip("A punch the player blocks, parries or catches with a glove buzzes that hand (user 2026-12-10: \"if Player " +
                 "successfully block punches with glove, send buzz to that glove\"): this times the strengths in the code " +
                 "(a jab 0.5, a hook, swing or uppercut 0.65, a parry 0.8, a haymaker 1; a power punch +0.2). 0 = off.")]
        [Range(0f, 1.5f)] [SerializeField] private float blockBuzz = 1f;
        [Tooltip("Each knockdown makes its wind-ups and gaps this much shorter (0.92 = 8%; 20% at most).")]
        [Range(0.5f, 1f)] [SerializeField] private float angrierAfterKnockdown = 0.92f;
        [Min(0.1f)] [SerializeField] private float tauntSeconds = 1.3f;

        [Header("The player's defence")]
        [Tooltip("What a punch blocked by the guard shield costs it: jab, hook, uppercut, haymaker. The shield holds 10 at " +
                 "level 0 (Guard Shield Settings), so a guard held up all along breaks on the 4th jab; a haymaker smashes it.")]
        [SerializeField] private Vector4 shieldCost = new(3f, 4f, 4f, 99f);
        [Tooltip("...and a swing.")]
        [Min(0f)] [SerializeField] private float swingShieldCost = 4f;
        [Tooltip("Both fists raised in front of the face (the guard shield's pose) this soon before the punch lands: a " +
                 "parry (no cost, and it's open), shield up or not.")]
        [Min(0f)] [SerializeField] private float parryWindow = 0.45f;
        [Tooltip("One hand this close to the punch's last 30 cm catches it (metres from the glove's middle; not a haymaker).")]
        [Min(0f)] [SerializeField] private float catchRadius = 0.16f;
        [Tooltip("The eyes this far off the punch's line, or back along it, as it lands: dodged (metres; stepping straight " +
                 "in along its line never is).")]
        [Min(0.05f)] [SerializeField] private float dodgeDistance = 0.22f;
        [Tooltip("How far a flying punch follows the head (metres): a dodge must be a real move.")]
        [Min(0f)] [SerializeField] private float follow = 0.06f;
        [Tooltip("Seconds it's open for a counter after a dodge, a parry, a catch by a moving hand (or its glove punched " +
                 "away), and a dodged haymaker (with stars).")]
        [SerializeField] private Vector4 openSeconds = new(1.1f, 1f, 0.8f, 2.2f);

        [Header("The player's punches (its level says how many knock it down)")]
        [Tooltip("Body shots within 4 s that make it drop its guard to its belly (its head open) for Low Guard Seconds.")]
        [Min(1)] [SerializeField] private int bodyShotsToDrop = 3;
        [Min(0.1f)] [SerializeField] private float lowGuardSeconds = 1.5f;
        [Tooltip("Seconds it lies in pieces when knocked down, before it builds itself again.")]
        [Min(0.5f)] [SerializeField] private float downSeconds = 2.4f;

        [Header("Candies (paid out at the end; its level's Candy Times on the ones it gives)")]
        [SerializeField] private int headCandies = 1;
        [SerializeField] private int counterCandies = 2;
        [SerializeField] private int bodyCandies;
        [SerializeField] private int knockdownCandies = 3;
        [Tooltip("Taken off when its punch lands (never below 0).")]
        [SerializeField] private int hitCost = 2;
        [SerializeField] private int haymakerCost = 3;

        [Header("Look")]
        [Tooltip("How bright a glove about to punch glows (its level's colour; much over 1 washes the colour out to " +
                 "yellow-white).")]
        [Min(0f)] [SerializeField] private float glowStrength = 1.1f;
        [Tooltip("A faint glow its gloves always have (share of the full glow): easy to see in a dark room, in its " +
                 "level's colour.")]
        [Range(0f, 0.5f)] [SerializeField] private float glowAtRest = 0.12f;
        [Tooltip("How much of a glove's own skin fades as it glows, so the glow shows its level's colour (gold, orange, " +
                 "red) and not a washed-out cream.")]
        [Range(0f, 1f)] [SerializeField] private float glowHidesSkin = 0.8f;
        [Min(1f)] [SerializeField] private float haymakerGloveSize = 1.45f;
        [Tooltip("Where its head is hit (Whack_Hit_Pumpkin).")]
        [SerializeField] private GameObject hitEffect;
        [Min(0.05f)] [SerializeField] private float hitEffectSize = 1.2f;
        [Tooltip("A puff where pieces land (Smoke_Flash_Small_Puff).")]
        [SerializeField] private GameObject puffEffect;
        [Tooltip("Dizzy stars over its head when it's knocked down or misses a haymaker (Stun_Stars).")]
        [SerializeField] private GameObject starsEffect;
        [Min(0.05f)] [SerializeField] private float starsSize = 1f;
        [Tooltip("Goo on the player's view when its punch lands: the first of a run, and every haymaker (Paint_Splat_Mat, " +
                 "as the slimes').")]
        [SerializeField] private Material splatMaterial;
        [SerializeField] private Color splatColour = new(1f, 0.55f, 0.1f, 1f);

        [Header("Acting (2026-12-07: funny, yet professional)")]
        [Tooltip("How lively it acts (looks only: never how it fights or where its gloves guard). Its bounce squashes " +
                 "and stretches its pumpkins; it coils before a punch and twists into it, its eyes on the player; its " +
                 "feet waddle and its head lags as it moves; it chuckles when it lands one; it flexes, shimmies or " +
                 "sticks its chin out to taunt; its gloves windmill as it stumbles; it wobbles dizzy and shakes it off; " +
                 "its belly heaves when it's tired; a hard counter may spin its head right round; it taps its gloves " +
                 "when it's built. 0 = its plain moves of before.")]
        [Range(0f, 1f)] [SerializeField] private float acting = 1f;

        [Header("Sounds (the user's clips)")]
        [Tooltip("The player's punch landing on its head or body (louder the harder).")]
        [SerializeField] private AudioClip[] hitSounds = Array.Empty<AudioClip>();
        [Tooltip("Its grunt on a hard head hit or a counter (at most one in Hurt Every).")]
        [SerializeField] private AudioClip[] hurtSounds = Array.Empty<AudioClip>();
        [Min(0f)] [SerializeField] private float hurtEvery = 0.8f;
        [SerializeField] private AudioClip[] whooshSounds = Array.Empty<AudioClip>();
        [Tooltip("A punch on its gloves, and its punches blocked.")]
        [SerializeField] private AudioClip[] gloveSounds = Array.Empty<AudioClip>();
        [Tooltip("Its punch landing on the player.")]
        [SerializeField] private AudioClip[] landSounds = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] laughSounds = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip tauntSound;
        [SerializeField] private AudioClip[] fallSounds = Array.Empty<AudioClip>();
        [Tooltip("Its pumpkins landing on each other.")]
        [SerializeField] private AudioClip[] thumpSounds = Array.Empty<AudioClip>();
        [Range(0f, 1f)] [SerializeField] private float volume = 0.9f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColourId = Shader.PropertyToID("_BaseColor");
        // How fast its feet give way for the player's face (m/s): a shake of the view or its own spring never makes them hop.
        private const float HeadRoomSpeed = 2.5f;

        private class Glove
        {
            public Transform t;
            public float side;
            public Material mat;
            public Color skin = Color.white;
            public Jiggle jiggle;
            // Where it is and how fast it goes (world), and its knocked-round turn (axis x degrees, world).
            public Vector3 pos, vel, lastPos;
            public Vector3 spin, spinVel;
            // Flown by its own punch (not by the spring).
            public bool free;
            public float glow;
            public float size = 1f;
            public Vector3 restScale;
            // Moving into the way of a punch until then, to there (in the man's space).
            public float blockUntil;
            public Vector3 blockLocal;
            // Its guard health (see Style.guardHp), when it was last hit, and broken (hanging low) until then.
            public float hp, hpHitAt = -99f, brokenUntil;
            public bool broken;
            // Its knuckles turned onto the player (0 in guard, 1 punching), and turned until then (a feint).
            public float aim, aimUntil;
            // At its chin: how much its guard turns with the stack while the other glove punches (0-1; see Chin Ride).
            public float ride;
            // A fake wind-up until then (see Fake): pulled back as this punch's tell, then back to its guard.
            public float fakeUntil;
            public Move fakeMove;
        }

        private class PartInfo
        {
            public Part part;
            public Jiggle jiggle;
            public Glove glove;
            public Shoulder shoulder;
        }

        private class Shoulder
        {
            public Transform t;
            public float side;
            public Glove glove;
            public Rest rest;
            // Knocked back by a punch (root space metres, on a spring), and its face's shrug (body space, at scale 1).
            public Vector3 off, vel, pose;
            // Following its glove (root space, at scale 1), and how much that glove is punching now (0-1: Shoulder Drive).
            public Vector3 follow;
            public float drive;
        }

        private struct Rest
        {
            public Vector3 pos;
            public Quaternion rot;
        }

        private readonly Glove[] gloves = new Glove[2];
        private readonly Shoulder[] shoulders = new Shoulder[2];
        private readonly Dictionary<Collider, PartInfo> parts = new();
        private readonly Dictionary<Fist, float> noticed = new();
        private readonly List<GameObject> stars = new();
        private Rest bottomRest, middleRest, headRest;
        // Its head's middle at rest, in the body's space (the guard follows the body, not the head's snap).
        private Vector3 faceInBody;
        // Sizes at scale 1 (metres), measured from the pumpkins.
        private float headRadius = 0.23f;
        private float gloveRadius = 0.12f;
        private Mode mode = Mode.Waiting;
        private float modeUntil;
        private Coroutine routine;
        private Vector3 home;
        private bool fighting;
        private bool building;
        private int round = 1;
        private float quick = 1f;
        private float nextActionAt;
        // A punch of this attack broke the player's guard: the next comes at once.
        private bool pressOn;
        private float nextTauntAt;
        private float nextFeintAt;
        private float nextDefenceAt;
        private float lastHaymakerAt = -99f;
        private bool quickNext;
        private float daze;
        private int bodyRun;
        private float bodyRunSince = -99f;
        // Its stamina (punches left, see Style) and whether it's winded (out of breath: gloves down, getting it back).
        private float breath;
        private bool winded;
        // Winded straight out of an opening the player earned (a dodge, a parry, a catch, a taunt, its low guard): its
        // counters still count till this time; only the rest after it is plain.
        private float counterUntil;
        private float poseSince = -99f;
        private bool wasPosed;
        private float scale = 1f;
        private float scaleWant = 1f;
        // The springs: the head's knock (root space metres) and tip (axis x degrees), the stack's rock, the slip (roll,
        // pitch degrees), the shove (world m/s).
        private Vector3 headOff, headVel, headTilt, headTiltVel;
        private Vector3 rock, rockVel;
        private Vector2 slip, slipVel, slipTarget;
        private float slipUntil;
        private bool slipping, slipHit;
        private Vector3 shoveVel;
        private float leanNow;
        private float bobUp, bobRoll, bobSide;
        // Each hand's last punch on it (its stroke, when): one punch counts once.
        private readonly Dictionary<Fist, (int stroke, float at)> lastBy = new();
        // Each held weapon's last knock on it (when): one swing counts once.
        private readonly Dictionary<Rigidbody, float> weaponAt = new();
        private float lastHurtAt = -99f;
        private Glove attacking;
        private bool punchStopped;
        // The hand that caught its punch was moving (it met the glove): that opens it, a hand held still doesn't.
        private bool caughtMet;
        private Vector3 stopDir;
        private float stopStrength;
        private Transform eyes;
        private Jiggle headJiggle;
        // The faces: until when each passing one shows; fought = a bell has rung (resting after it, it's tired).
        private float hurtUntil, laughUntil, crazyUntil, flinchUntil, dizzyUntil;
        private bool fought;
        // The head's own pose for its face (degrees: x = nodding forward, y = tipping to the side).
        private Vector2 headPose;
        // Its level: how it fights, and its combinations read from it.
        private Level level = Level.Easy;
        private Style style;
        private Step[][] combos;
        private Step[][] counters;
        private Vector3 closedAt, lowAt;
        // Footwork: degrees off the player's front it circles to (now, wanted, speed), where it is now (degrees off the
        // player's front), its feet's speed, in and out.
        private float orbit, orbitWant, orbitVel, nextTurnAt, bearingNow;
        // Which way round the player its feet are heading (flat, from the eyes): turned a little each frame towards where
        // it wants to be, and kept from frame to frame (so it really walks round), back on where it is while it can't step.
        private Vector3 footBearing;
        // An opening's hold: where the player's eyes were when it opened, and last frame (walked on 0.6 m, it lets go;
        // back within 0.45 m of there, it holds again).
        private Vector3 openFrom, eyesWere;
        private bool wasOpen, wasHolding, walkedOff;
        // The spot round the player it circles to (flat, from the eyes, in the room), set when it picks its angle: it
        // steps there and holds it while the player turns to square up (none: it follows the player's front).
        private Vector3 circleTo;
        private Vector3 footVel;
        private float range, rangeWant;
        // A side attack: the spot by the player's side it dashes to and holds until then (kept off their eyes, so it goes
        // along with a player who walks).
        private Vector3 sideOff;
        private float sideUntil, nextSideAt;
        private bool dashing;
        // The meters' words, and what they were made from (see Meters).
        private string meters = "";
        private (int all, int left, int ko, int downs, int of, int inAll, int ofAll, bool white, Color lit) metersFrom = (-1, 0, 0, 0, 0, 0, 0, false, default);
        private const int KoBars = 10;
        // The Boxing Gate's knobs (see Size Times, Knock Share, Daze Times, Glow Colour).
        private float sizeTimes = 1f, knockShare = 1f, dazeTimes = 1f;
        private Color glowColour = Color.clear;
        // Its fighting and resting distances (a bigger man keeps farther off).
        private float Distance => distance * sizeTimes;
        private float RestDistance => restDistance * sizeTimes;
        // Head and body movement: where the weave is, how much of it now, and the lean (roll, pitch) and duck it wants.
        private float weavePhase, weaveShare, weaveSeed;
        private Vector2 weaveNow;
        private float duckNow;
        // 2026-12-07 levels: the punch now is over-committed; stepping in to punch; the taunt now is a trap; a forced
        // counter (bait, trap); its reads (hands low since, armed, guard shield up since, next read, next whiff); a
        // missed-me taunt coming; the stumble; a spun miss (degrees: wanted, now, speed, until); its duck; the dodges in a
        // row; the hand it just dodged (a graze); the attack it must throw next (a read, feint and go); the feet's gap to
        // where they're going; the gate's guard health knob.
        private bool powerPunch;
        private bool overPunch, stepping, trapTaunt, forceCounter, readArmed, missedMeNext;
        private float stumbleUntil, baitUntil, handsLowSince = -1f, turtleSince = -1f, nextReadAt, nextWhiffAt;
        private float spinWant, spinNow, spinVel, spinUntil;
        private float duckUntil, duckExtra;
        private int dodgesRun;
        private float dodgesSince = -99f;
        private Fist dodgedBy, whiffBy;
        private float dodgedUntil, whiffClosest;
        private Step[] forcedNext;
        // 2026-12-16 ring smarts: the player's last punches at it (by hand, oldest first), when each hand last counted,
        // and the last one (for a counter over the top).
        private const int HabitMemory = 8;
        private const float OpenHandFar = 0.4f;
        private readonly List<Fist> habit = new();
        private readonly Dictionary<Fist, float> habitAt = new();
        private Fist lastFist;
        private float lastFistAt = -99f;
        // Its last head hit taken in its guard (for an escape); the player's punches at it lately (times, for a busy
        // player) and since when it waits for their next one (a gap counter; -1 = not waiting).
        private float lastHeadHitAt = -99f;
        private readonly List<float> punchTimes = new();
        private float gapWaitSince = -1f;
        private float footGap;
        private float guardTimes = 1f;
        // 2026-12-07 acting (see Acting): the bottom and middle pumpkins' rest sizes and how high on each the pumpkin
        // above sits (body space: a squash takes the stack above down with it); their squash now and wanted (height
        // times, on springs; narrower when taller); the twist into its punches (degrees, + = turned to its right, on a
        // spring); its feet (step phase, share, the bottom pumpkin's waddle in degrees, their speed last frame in its own
        // space); its head's look (degrees), a shake (from, until) and a big hit's spin (from, which way); its taunt now
        // and its flexing glove's side; dizzy last frame; its gloves turned for a tap (0-1).
        private Vector3 bottomScale = Vector3.one, middleScale = Vector3.one;
        private float bottomLever, middleLever;
        private float squashB = 1f, squashBVel, squashBWant = 1f, squashM = 1f, squashMVel, squashMWant = 1f;
        private float twist, twistVel, twistWant;
        // Its weight into a punch now (degrees of roll; Punch Weight).
        private float weightRoll;
        private float stepPhase, stepShare, waddle;
        private Vector3 lastFeet;
        private float headLook, shakeFrom = -99f, shakeUntil = -99f, headSpinFrom = -99f, headSpinWay = 1f;
        private TauntKind tauntKind;
        private float flexSide = 1f;
        private bool wasDizzy;
        private float tapTurn;
        private static readonly Vector2 TwistSpring = new(3.2f, 0.5f);
        private static readonly Vector2 SquashBottomSpring = new(7f, 0.45f);
        private static readonly Vector2 SquashMiddleSpring = new(4.5f, 0.32f);
        private const float ShakeSeconds = 0.45f;
        private const float HeadSpinSeconds = 0.55f;
        // Metres a step (its waddle).
        private const float StepLength = 0.16f;
        // A broken glove's size; an over-committed punch's lunge (metres on its step in); a "." in a combination (seconds).
        private const float BrokenSize = 0.82f;
        private const float Lunge = 0.08f;
        private const float RhythmHold = 0.3f;

        // A boxing glove's turn in guard, in its look-at-the-player frame (user 2026-12-07: "they look wrong. like you are
        // using left glove for the right hand"): knuckles (+Z) 60 degrees up from the player, the palm in (to the other
        // glove) and the thumb (+Y) back toward his face, turned in 25 degrees, as a boxer's guard looks from the front; a
        // closed guard turns in 60 degrees, so its gloves meet thumb to thumb in front of the face (a tight shell, no gap).
        // (It was the palm to his face and the thumb out: the laced back and an outside thumb read as the other hand's.)
        private static readonly Quaternion GuardTurnL = GuardTurn(-1f, 25f);
        private static readonly Quaternion GuardTurnR = GuardTurn(1f, 25f);
        private static readonly Quaternion ClosedTurnL = GuardTurn(-1f, 60f);
        private static readonly Quaternion ClosedTurnR = GuardTurn(1f, 60f);
        // Its forced attacks: on the player's dropped hands, on a guard held up too long (with a haymaker when it may),
        // and its other glove after a feint (feint and go).
        private static readonly Step[] GuardDownCombo = Read(new[] { "LJ RH" })[0];
        private static readonly Step[] TurtleCombo = Read(new[] { "LJ LJ LJ RY" })[0];
        private static readonly Step[] TurtleComboNoHaymaker = Read(new[] { "LJ LJ LJ LJ" })[0];
        private static readonly Step[] GoAfterLeftFeint = Read(new[] { "RJ LH" })[0];
        private static readonly Step[] GoAfterRightFeint = Read(new[] { "LJ RH" })[0];

        // One punch of a combination: the move, and its hand (-1 left, 1 right, 0 the other one from the last).
        private struct Step
        {
            public Move move;
            public int hand;
            // A "." before it: its glow held this much longer (a break in the rhythm).
            public float hold;
        }

        private static readonly Step[] SlowJab = Read(new[] { "RJ" })[0];

        /// <summary>
        /// Set by the Sparring Round (Stage Trials > Sparring; docs/429-Special-Stages.md, 2026-12-22): what makes a parry's
        /// opening plain, and one slow jab first on Easy. Nothing here changes an opening's length or a punch's damage.
        /// None (the Boxing Gate): it boxes as ever.
        /// </summary>
        public StageTrials.SparringTrial Teach { get; set; }

        /// <summary>Counters landed in the opening a parry made (for the log).</summary>
        public int ParryCounters { get; private set; }

        // Open from a parry until then; setting its head straight until then (back up after a knockdown).
        private float parryOpenUntil, straightenUntil;

        /// <summary>Waiting for the bell with one glove held out for the player's (Sparring Round).</summary>
        public bool OfferGlove { get; set; }

        private Glove Offered => gloves[1];

        // Out in front of its chest, an easy reach (about 0.6 m) from the player.
        private Vector3 OfferPoint() =>
            RestHeadPoint() + transform.rotation * (new Vector3(0.1f, -0.36f, 0f) * scale) + transform.forward * Mathf.Clamp(Distance - 0.62f, 0.3f, 1.2f);

        /// <summary>One of the player's fists is on the glove it holds out: it claps back.</summary>
        public bool TouchedOffer()
        {
            var g = Offered;
            if (!OfferGlove || g?.t == null || mode != Mode.Waiting) return false;
            float reach = gloveRadius * scale + 0.09f;
            foreach (var fist in Fist.All)
            {
                if (fist == null || !fist.isActiveAndEnabled || (fist.Knuckles - g.pos).sqrMagnitude > reach * reach) continue;
                Play(gloveSounds, g.pos, volume * 0.7f);
                g.vel -= transform.forward * 1.5f;
                if (g.jiggle != null) g.jiggle.Hit(0.7f);
                return true;
            }
            return false;
        }

        // Both gloves at the sides of its head.
        private Vector3 StraightenPoint(Glove g) =>
            RestHeadPoint() + transform.rotation * (new Vector3(g.side * (gloveRadius + 0.16f + 0.03f * Mathf.Sin(Time.time * 18f)), 0.06f, 0.05f) * scale);

        /// <summary>The man now (the last one made).</summary>
        public static PumpkinBoxer Running { get; private set; }

        /// <summary>Built (after Begin's drop) and ready to fight.</summary>
        public bool Ready { get; private set; }

        /// <summary>Candies won so far (the round pays these out).</summary>
        public int Candies { get; private set; }

        public int HeadHits { get; private set; }
        public int Counters { get; private set; }
        public int BodyShots { get; private set; }
        public int GloveHits { get; private set; }
        public int GuardBreaks { get; private set; }
        public int Knockdowns { get; private set; }
        public int Punches { get; private set; }
        public int Landed { get; private set; }
        public int Blocks { get; private set; }
        public int Parries { get; private set; }
        public int Catches { get; private set; }
        public int Dodges { get; private set; }
        public int ShieldsBroken { get; private set; }
        /// <summary>The player's punches it blocked (a glove into the way) and slipped.</summary>
        public int ItsBlocks { get; private set; }
        public int ItsSlips { get; private set; }

        /// <summary>Any punch of the player's on it (even before the first bell: the round starts on it).</summary>
        public int Touched { get; private set; }

        /// <summary>A punch of its own is winding up (the tell), flying, or neither.</summary>
        public bool WindingUp => mode == Mode.WindUp;
        public bool Throwing => mode == Mode.Throw;
        public bool IsOpen => mode == Mode.Open || mode == Mode.Taunt || mode == Mode.LowGuard;
        public bool IsDown => mode == Mode.Down;
        public Move CurrentMove { get; private set; }
        public float Daze => daze;

        /// <summary>Its stamina: the punches it has left (whole while it fights, filling while it's winded) of Stamina
        /// Max (0 = no limit), and whether it's winded (out of breath, gloves down).</summary>
        public float Stamina => breath;
        public int StaminaMax => style != null ? Mathf.Max(0, style.stamina) : 0;
        public bool Winded => winded;

        /// <summary>The face it shows now.</summary>
        public Face FaceNow { get; private set; } = Face.Fight;

        /// <summary>How far its head is knocked back now (metres) and tipped (degrees): the feel, for tests.</summary>
        public float HeadKnocked => headOff.magnitude;
        public float HeadTipped => headTilt.magnitude;

        /// <summary>How far a glove is from its guard now (metres): 0 = left, 1 = right.</summary>
        public float GloveOff(int i) => gloves[i] == null ? 0f : (gloves[i].pos - GuardPoint(gloves[i])).magnitude;

        /// <summary>When the punch winding up now is thrown (Time.time).</summary>
        public float ThrowAt { get; private set; }

        /// <summary>Its level (set it before Begin; Easy if never set).</summary>
        public Level Difficulty
        {
            get => level;
            set
            {
                level = value;
                UseStyle();
            }
        }

        /// <summary>Its level's candies times (what it gives, not what it takes).</summary>
        public int CandyTimes => style != null ? Mathf.Max(1, style.candyTimes) : 1;

        /// <summary>A level's candies times (works on the prefab too).</summary>
        public int CandyTimesFor(Level l)
        {
            var s = l switch
            {
                Level.Hard => hard,
                Level.Devil => devil,
                _ => easy,
            };
            return s != null ? Mathf.Max(1, s.candyTimes) : 1;
        }

        /// <summary>Its side attacks so far, and its last combination ("LJ RJ LH"): for tests.</summary>
        public int SideAttacks { get; private set; }
        public string LastCombo { get; private set; } = "";

        /// <summary>Times it ran out of breath (winded) so far: for tests.</summary>
        public int TimesWinded { get; private set; }

        /// <summary>Degrees off the player's front it has circled to now, its lean to the side now (its weave and slips,
        /// degrees), and its duck now (metres, below 0): for tests.</summary>
        public float Circling => orbit;
        public float Sway => slip.x;
        public float Ducking => duckNow;

        /// <summary>2026-12-07 levels, for tests: over-committed attacks, the stumbles and spins after them, its punches
        /// bounced off a guard that held, guard drops, taunts (traps among them, and traps sprung), feints that baited a
        /// punch or went on for real, reads of the player, glove breaks (both at once: shatters), ducks, pull backs,
        /// grazes, step-ins and smothered side attacks.</summary>
        public int OverCommits { get; private set; }
        public int Stumbles { get; private set; }
        public int Spins { get; private set; }
        public int Bounces { get; private set; }
        public int Drops { get; private set; }
        public int Taunts { get; private set; }
        public int TrapTaunts { get; private set; }
        public int TrapsSprung { get; private set; }
        public int Baited { get; private set; }
        public int FeintGoes { get; private set; }
        // (2026-12-10) Snap jabs, power punches and fake wind-ups thrown; the last punch a power punch (Boxing Gate's
        // Power Hits, read in Punch Ended).
        public int SnapJabs { get; private set; }
        public int PowerPunches { get; private set; }
        public int Fakes { get; private set; }
        public bool LastPower { get; private set; }
        // (2026-12-10) Block buzzes sent, and the last one (the fist, its strength): for tests.
        public int BlockBuzzes { get; private set; }
        public string LastBlockBuzz { get; private set; } = "";
        public int Reads { get; private set; }
        public int GloveBreaks { get; private set; }
        public int Shatters { get; private set; }
        public int Ducks { get; private set; }
        public int ItsPulls { get; private set; }
        public int Grazes { get; private set; }
        public int StepIns { get; private set; }
        public int Smothered { get; private set; }

        /// <summary>2026-12-16 ring smarts, for tests: punches stopped on a read of the player's habit (and the strong
        /// reads it countered for sure), counters thrown over the top, combinations aimed at the open side, punches added
        /// after one landed (smells blood).</summary>
        public int HabitReads { get; private set; }
        public int HabitCounters { get; private set; }
        public int OverTop { get; private set; }
        public int OpenSides { get; private set; }
        public int SmellBlood { get; private set; }
        public int Escapes { get; private set; }
        public int GapCounters { get; private set; }

        /// <summary>Its level has guard health; a glove's share of it left (0 = left, 1 = right; 1 with none) and whether
        /// that glove is broken.</summary>
        public bool GuardOn => GuardMax > 0f;
        public float GuardLeft(int i) => i >= 0 && i < 2 ? GuardShare(gloves[i]) : 1f;
        public bool GloveBroken(int i) => i >= 0 && i < 2 && Broken(gloves[i]);

        /// <summary>Its guard health times this (the gate's Super Man is tankier); its gloves are full again.</summary>
        public float GuardTimes
        {
            get => guardTimes;
            set
            {
                guardTimes = Mathf.Max(0.2f, value);
                ResetGuard();
            }
        }

        /// <summary>Taunting now, and whether it's a trap: for tests.</summary>
        public bool Taunting => mode == Mode.Taunt;
        public bool TrapTaunting => mode == Mode.Taunt && trapTaunt;

        /// <summary>Its head's pumpkin with its faces (the level pick floats copies of it). Works on the prefab too.</summary>
        public GameObject HeadPumpkin
        {
            get
            {
                var j = head != null ? head.GetComponentInChildren<Jiggle>(true) : null;
                return j != null ? j.gameObject : null;
            }
        }

        /// <summary>One of its punched sounds here (works on the prefab too).</summary>
        public void PlayHitSound(Vector3 at, float loudness) => Play(hitSounds, at, volume * loudness);

        /// <summary>Its head's middle (where it aims from, and where the board goes above).</summary>
        public Vector3 HeadPoint => facePoint != null ? facePoint.position : transform.position + Vector3.up * headHeight * scale;

        /// <summary>Its size now (times the prefab's).</summary>
        public float Size => scale;

        /// <summary>Over its head's middle by this much (metres at scale 1), where it stands (not knocked about).</summary>
        public Vector3 Above(float metres) => transform.position + Vector3.up * ((headHeight + metres) * scale);

        /// <summary>Each punch of its own as it ends: the move and what came of it.</summary>
        public event Action<Move, Outcome> PunchEnded;

        /// <summary>A punch that landed on its head: which way, where, and how strong (0 to 1).</summary>
        public readonly struct HeadPunch
        {
            public readonly Vector3 Direction, At;
            public readonly float Strength;
            public readonly bool Counter;

            public HeadPunch(Vector3 direction, Vector3 at, float strength, bool counter)
            {
                Direction = direction;
                At = at;
                Strength = strength;
                Counter = counter;
            }
        }

        /// <summary>Each punch on its head, once (after one stroke's second touch was sorted out; not the grazes). Only for
        /// looks: the Face Workshop's drawn face squashes with it.</summary>
        public event Action<HeadPunch> HeadPunched;

        /// <summary>Candies won or lost and why ("head", "counter", "body", "knockdown", "hit").</summary>
        public event Action<string, int> Scored;

        // ---------- The Boxing Gate (user 2026-12-07: gate 2's men "keep coming", and the Pumpkin Super Man "hit stronger,
        // heavier and tankier"). Set by the gate before Begin; the bonus round never sets them, so it fights as before. ----------

        /// <summary>Knockdowns that beat it for good (0 = never: it builds itself again, as in the bonus round). At the last
        /// one it stays down and its pumpkins burst away where they lie (Beaten, then Knocked Out).</summary>
        public int KnockdownsToBeat { get; set; }

        /// <summary>Beaten for good (Knockdowns To Beat reached).</summary>
        public bool Beaten { get; private set; }

        /// <summary>Its pieces have burst away after its last knockdown (it's Gone).</summary>
        public event Action KnockedOut;

        /// <summary>Each knockdown as it falls (its knockdowns so far).</summary>
        public event Action<int> KnockedDown;

        /// <summary>Times its usual size (sized to the player's eyes first): the Super Man is bigger. Its fighting and
        /// resting distances grow with it. Set before Begin.</summary>
        public float SizeTimes
        {
            get => sizeTimes;
            set => sizeTimes = Mathf.Max(0.5f, value);
        }

        /// <summary>The share of every knock it takes (1 = all of it; 0.5 = heavy: its head, gloves, shoulders and stack
        /// move half as far, and it's shoved back half as much).</summary>
        public float KnockShare
        {
            get => knockShare;
            set => knockShare = Mathf.Clamp(value, 0.1f, 1f);
        }

        /// <summary>Its level's daze to knock it down, times this (1.5 = tankier: half as many head hits again).</summary>
        public float DazeTimes
        {
            get => dazeTimes;
            set => dazeTimes = Mathf.Max(0.2f, value);
        }

        /// <summary>The Daze Times for the level the player picked (Daze By Pick). Share: how much of what it adds (1 = all;
        /// 0.5 of Expert's 1.8 = 1.4). Works on the prefab too.</summary>
        public float DazeTimesFor(Level picked, float share = 1f)
        {
            float times = picked == Level.Devil ? dazeByPick.z : picked == Level.Hard ? dazeByPick.y : dazeByPick.x;
            return 1f + (times - 1f) * share;
        }

        /// <summary>Its gloves glow this colour instead of its level's (alpha 0 = its level's).</summary>
        public Color GlowColour
        {
            get => glowColour;
            set
            {
                glowColour = value;
                foreach (var g in gloves) Tint(g);
            }
        }

        /// <summary>The daze that knocks it down now (its level and round, times Daze Times): for the gate's meter.</summary>
        public float KnockdownDaze => style != null ? Pick(style.knockdownAt, round - 1, 8f) * dazeTimes : 8f;

        /// <summary>
        /// Two lines for the board over it: STAMINA, a bar for each punch it has left (the used ones dim; white while it's
        /// winded), and KO, filling up to its next knockdown (Daze of Knockdown Daze; empty again once it's down), with
        /// the knockdowns beside it when more than one counts ("DOWN 1/3"), and those of all the rounds when they may end it
        /// too ("ALL 4/5"). Made again only when something in it changes.
        /// </summary>
        public string Meters(Color lit, int downs, int downsToEnd, int inAll = 0, int inAllToEnd = 0)
        {
            int all = StaminaMax;
            int left = Mathf.Clamp(Mathf.FloorToInt(breath + 0.01f), 0, all);
            float share = Mathf.Clamp01(daze / Mathf.Max(0.01f, KnockdownDaze));
            // (A first hit shows; full only as it goes down.)
            int ko = share <= 0f ? 0 : Mathf.Clamp(Mathf.FloorToInt(share * KoBars + 0.01f), 1, KoBars);
            var from = (all, left, ko, downs, downsToEnd, inAll, inAllToEnd, winded, lit);
            if (from.Equals(metersFrom)) return meters;
            metersFrom = from;
            string line = "";
            if (all > 0) line = "\n" + BarLine("STAMINA", ColorUtility.ToHtmlStringRGB(winded ? Color.white : lit), left, all);
            line += "\n" + BarLine("KO", "FFD240", ko, KoBars);
            if (downsToEnd > 1) line += "  <size=70%>DOWN " + downs + "/" + downsToEnd + "</size>";
            if (inAllToEnd > 1) line += "  <size=70%>ALL " + inAll + "/" + inAllToEnd + "</size>";
            return meters = line;
        }

        private static string BarLine(string label, string lit, int on, int all) =>
            "<size=70%>" + label + "</size> <cspace=0.12em><color=#" + lit + ">" + new string('|', on) + "</color><color=#FFFFFF18>" +
            new string('|', all - on) + "</color></cspace>";

        /// <summary>For tests (right-click in Play too): knocked down now, as if its daze ran out (built and standing only).</summary>
        [ContextMenu("Test: Knock It Down")]
        public void TestKnockDown()
        {
            if (Ready && !building && mode != Mode.Down && mode != Mode.Gone) KnockDown();
        }

        /// <summary>The round (1, 2, 3 ...): how quick and tricky it is. Its daze starts over and its breath is full.</summary>
        public int Round
        {
            get => round;
            set
            {
                round = Mathf.Max(1, value);
                daze = 0f;
                breath = StaminaMax;
                ResetGuard();
            }
        }

        /// <summary>On between the bells: it attacks and defends, and the player's punches count. Off: it backs off and
        /// bounces (punches still move it).</summary>
        public bool Fighting
        {
            get => fighting;
            set
            {
                if (fighting == value) return;
                fighting = value;
                circleTo = Vector3.zero;
                ClearTricks();
                if (fighting)
                {
                    fought = true;
                    if (mode == Mode.Waiting) mode = Mode.Guard;
                    nextActionAt = Time.time + 1f;
                    nextTauntAt = Time.time + Every(style.tauntEvery);
                    nextFeintAt = Time.time + Every(style.feintEvery);
                    // (Its first side attack a little sooner.)
                    nextSideAt = Time.time + Every(style.sideEvery) * 0.6f;
                    nextTurnAt = Time.time + Every(style.circleEvery) * 0.5f;
                    rangeWant = style.stayOut * sizeTimes;
                    return;
                }
                // The bell: a punch winding up stops (one in the air still lands, then it waits).
                if (mode == Mode.WindUp) StopAttack();
                EndAttack();
                orbitWant = 0f;
                slipUntil = 0f;
                foreach (var g in gloves) if (g != null) g.blockUntil = 0f;
                if (mode != Mode.Throw && mode != Mode.Down && mode != Mode.Gone) mode = Mode.Waiting;
            }
        }

        private void Awake()
        {
            Running = this;
            bottomRest = RestOf(bottom);
            middleRest = RestOf(middle);
            headRest = RestOf(head);
            bottomScale = bottom != null ? bottom.localScale : Vector3.one;
            middleScale = middle != null ? middle.localScale : Vector3.one;
            bottomLever = bottom != null && middle != null ? Mathf.Max(0f, middleRest.pos.y - bottomRest.pos.y) : 0f;
            middleLever = middle != null && head != null ? Mathf.Max(0f, headRest.pos.y - middleRest.pos.y) : 0f;
            if (body != null && facePoint != null) faceInBody = body.InverseTransformPoint(facePoint.position);
            float unit = Mathf.Max(0.0001f, transform.lossyScale.x);
            headRadius = Radius(head, headRadius * unit) / unit;
            gloveRadius = Radius(leftGlove, gloveRadius * unit) / unit;
            gloves[0] = MakeGlove(leftGlove, -1f);
            gloves[1] = MakeGlove(rightGlove, 1f);
            shoulders[0] = MakeShoulder(leftShoulder, -1f, gloves[0]);
            shoulders[1] = MakeShoulder(rightShoulder, 1f, gloves[1]);
            Map(head, Part.Head, null);
            Map(middle, Part.Body, null);
            Map(bottom, Part.Body, null);
            Map(leftGlove, Part.Glove, gloves[0]);
            Map(rightGlove, Part.Glove, gloves[1]);
            Map(leftShoulder, Part.Body, null, shoulders[0]);
            Map(rightShoulder, Part.Body, null, shoulders[1]);
            headJiggle = head != null ? head.GetComponentInChildren<Jiggle>(true) : null;
            leanNow = lean;
            // Hard's closed guard: the gloves side by side on its chin, pressed together (its eyes over them; not in the
            // player's face). Devil's low hands: at its chest, out in front of its shoulders.
            closedAt = closedGuard != Vector3.zero ? closedGuard : new Vector3(gloveRadius * 0.92f, -0.1f, headRadius + gloveRadius * 0.25f);
            lowAt = lowHands != Vector3.zero ? lowHands : new Vector3(highGuard.x, highGuard.y - 0.2f, highGuard.z + 0.13f);
            weaveSeed = Random.Range(0f, 100f);
            UseStyle();
            ShowFace(Face.Fight);
        }

        // Its level's way of fighting, and its combinations read.
        private void UseStyle()
        {
            style = level switch
            {
                Level.Hard => hard,
                Level.Devil => devil,
                _ => easy,
            } ?? new Style();
            // (A fighter of the boxing club has his own way on top of it: Pumpkin Boxer.Manners.)
            style = Shaped(style);
            combos = Read(style.combos);
            counters = Read(style.counters);
            breath = StaminaMax;
            winded = false;
            // (The club's Expert trial shapes it again, see .Pressure.)
            pressedMinute = 0;
            ResetGuard();
            ClearTricks();
        }

        private void OnEnable() => Fist.Landed += OnLanded;

        private void OnDisable() => Fist.Landed -= OnLanded;

        private void OnDestroy()
        {
            if (Running == this) Running = null;
            foreach (var g in gloves) if (g?.mat != null) Destroy(g.mat);
            HideStars();
        }

        /// <summary>Comes at this spot on the floor, facing that way: its pumpkins drop in one by one and stack up.</summary>
        public void Begin(Vector3 at, Vector3 facing)
        {
            home = at;
            transform.position = at;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(facing.normalized, Vector3.up);
            Fit(true);
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Build());
        }

        /// <summary>The end: a little bow, then its pumpkins pop away one by one. The round destroys it after.</summary>
        public IEnumerator Leave()
        {
            fighting = false;
            StopAttack();
            if (routine != null) StopCoroutine(routine);
            routine = null;
            mode = Mode.Gone;
            HideStars();
            // Worn out if it was knocked down, else cheeky to the end.
            ShowFace(Knockdowns > 0 ? Face.Tired : Face.Taunt);
            // A step back first (it may still be at fighting distance), so its head bows down at Rest Distance from the
            // player's eyes, never into their face (the gloves are its children: they come along).
            const float bow = 20f;
            var e = Eyes();
            if (e != null)
            {
                var from = transform.position;
                var away = Flat(from - e.position);
                away = away.sqrMagnitude > 0.0001f ? away.normalized : -Flat(transform.forward).normalized;
                float back = RestDistance + headHeight * scale * Mathf.Sin(bow * Mathf.Deg2Rad);
                var to = new Vector3(e.position.x, home.y, e.position.z) + away * back;
                if ((to - from).magnitude > 0.05f)
                {
                    for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                    {
                        transform.position = Vector3.Lerp(from, to, Smooth(t / 0.45f));
                        yield return null;
                    }
                    transform.position = to;
                }
            }
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                if (body != null) body.localRotation = Quaternion.Euler(Mathf.Lerp(leanNow, bow, t / 0.5f), 0f, 0f);
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            foreach (var t in new[] { leftGlove, rightGlove, head, leftShoulder, rightShoulder, middle, bottom })
            {
                if (t == null) continue;
                Puff(Middle(t), 0.6f * scale);
                Play(thumpSounds, Middle(t), volume * 0.6f);
                t.gameObject.SetActive(false);
                yield return new WaitForSeconds(0.12f);
            }
        }

        /// <summary>Sized to the player's eyes again (at once, or growing to it; 'grow Only': never smaller, so a player
        /// who was bent over then stands up gets a taller man, one who ducks keeps him).</summary>
        public void Fit(bool now, bool growOnly = false)
        {
            var e = Eyes();
            float floor = home.y;
            float want = e != null ? (e.position.y - floor - belowEyes) / Mathf.Max(0.1f, headHeight) : 1f;
            // (The gate's Size Times on top: the Super Man is bigger than the player's own size.)
            float fit = Mathf.Clamp(want, scaleRange.x, Mathf.Max(scaleRange.x, scaleRange.y)) * sizeTimes;
            scaleWant = growOnly ? Mathf.Max(scaleWant, fit) : fit;
            if (now)
            {
                scale = scaleWant;
                transform.localScale = Vector3.one * scale;
            }
        }

        private void Update()
        {
            if (mode == Mode.Gone) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            TrackPose();
            if (!Mathf.Approximately(scale, scaleWant))
            {
                scale = Mathf.MoveTowards(scale, scaleWant, dt * 0.4f);
                transform.localScale = Vector3.one * scale;
            }
            var e = Eyes();
            if (!building && mode != Mode.Down && e != null) Place(e, dt);
            var want = WantedFace();
            if (want != FaceNow) ShowFace(want);
            Bob(dt);
            // Winded (or down, or between rounds): its stamina comes back, all of it in its Breath Seconds.
            if (winded || mode == Mode.Down || !fighting)
                breath = Mathf.MoveTowards(breath, StaminaMax, dt * StaminaMax / Mathf.Max(0.1f, style.breathSeconds));
            // User 2026-12-17: "Make the Snowman's stamina can regen all the time, not just when the stamina is out":
            // fighting, it gets Stamina Regen back every second as well.
            else if (style.staminaRegen > 0f && mode != Mode.Gone)
                breath = Mathf.MoveTowards(breath, StaminaMax, dt * style.staminaRegen);
            RegenGuard(dt);
            if ((mode == Mode.Open || mode == Mode.Taunt || mode == Mode.LowGuard) && Time.time >= modeUntil)
                mode = fighting ? Mode.Guard : Mode.Waiting;
            if (mode != Mode.Taunt) trapTaunt = false;
            // Its breath back (or the bell, or knocked down): full again (and its guard back up after a rest).
            if (winded && mode != Mode.LowGuard)
            {
                winded = false;
                breath = StaminaMax;
            }
            if (slipping && Time.time >= slipUntil)
            {
                // Slipped it clean: it may come straight back.
                slipping = false;
                // (Its bait or its trap sprung: it counters for sure, through its told punches as ever.)
                if (!slipHit && forceCounter && fighting && mode == Mode.Guard && routine == null)
                {
                    quickNext = true;
                    nextActionAt = Mathf.Min(nextActionAt, Time.time + 0.05f);
                }
                else if (!slipHit) MaybeCounter();
                forceCounter = false;
            }
            // A counter it meant to throw is dropped once it's out of its guard (opened, knocked down, the bell).
            if (mode != Mode.Guard)
            {
                quickNext = false;
                forcedNext = null;
            }
            if (building || mode == Mode.Down || !fighting) return;
            // Walked past as it winds up (out of the player's view; a side attack's well behind them): that punch is
            // called off, and it squares up again.
            if (mode == Mode.WindUp && Mathf.Abs(bearingNow) > (Time.time < sideUntil ? 100f : 75f))
            {
                StopAttack();
                mode = Mode.Guard;
                nextActionAt = Time.time + 0.3f;
            }
            PressureTick();
            Defend(e);
            ReadPlayer(e);
            if (mode == Mode.Guard && Time.time >= nextFeintAt) Feint(e);
            if (Time.time >= nextTurnAt && Time.time >= sideUntil) Turn(false);
            if (mode == Mode.Guard && Time.time >= nextActionAt && routine == null) Act(e);
        }

        private void LateUpdate()
        {
            if (mode == Mode.Gone || building) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            bool down = mode == Mode.Down;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / MaxStep));
            float h = dt / steps;
            if (!down)
            {
                // A slip, else its weave (head and body movement).
                var slipWant = Time.time < slipUntil ? slipTarget : weaveNow;
                // A spun miss: round, then back (see Spin).
                float spinTo = Time.time < spinUntil ? spinWant : 0f;
                for (int i = 0; i < steps; i++)
                {
                    spinVel += ((spinTo - spinNow) * (9f * 9f) - spinVel * (2f * 0.75f * 9f)) * h;
                    spinNow += spinVel * h;
                    Spring(ref headOff, ref headVel, Vector3.zero, headSpring, h);
                    Spring(ref headTilt, ref headTiltVel, Vector3.zero, headSpring, h);
                    Spring(ref rock, ref rockVel, Vector3.zero, bodySpring, h);
                    // A slip is quick and sure: no wobble.
                    slipVel += ((slipWant - slip) * (22f * 22f) - slipVel * (2f * 0.9f * 22f)) * h;
                    slip += slipVel * h;
                    // Its acting's springs: the twist (a little past, and back), the squashes (the middle softer).
                    Spring(ref twist, ref twistVel, twistWant, TwistSpring, h);
                    Spring(ref squashB, ref squashBVel, squashBWant, SquashBottomSpring, h);
                    Spring(ref squashM, ref squashMVel, squashMWant, SquashMiddleSpring, h);
                }
                twist = Mathf.Clamp(twist, -40f, 40f);
                squashB = Mathf.Clamp(squashB, 0.8f, 1.2f);
                squashM = Mathf.Clamp(squashM, 0.8f, 1.2f);
                headOff = Vector3.ClampMagnitude(headOff, headMost.x);
                headTilt = Vector3.ClampMagnitude(headTilt, headMost.y);
                rock = Vector3.ClampMagnitude(rock, 30f);
                ApplyBody();
                ApplyHead();
            }
            if (down) return;
            // (After a glove tap: back to its guard's turn within a fifth of a second.)
            tapTurn = Mathf.MoveTowards(tapTurn, 0f, dt * 5f);
            foreach (var g in gloves)
            {
                if (g == null || g.t == null) continue;
                if (g.free)
                {
                    // Flown by its punch: the spring takes over from how it's going when the punch ends.
                    g.vel = (g.pos - g.lastPos) / dt;
                }
                else
                {
                    // (Its guard glove rides with its head while the other one punches: see Chin Ride.)
                    g.ride = Mathf.MoveTowards(g.ride, attacking != null && g != attacking ? chinRide : 0f, dt * 5f);
                    var target = GloveTarget(g);
                    bool blocking = Time.time < g.blockUntil;
                    bool faking = !blocking && Faking(g);
                    // Snapping into the way of a punch (or back into a fake wind-up): much quicker, no wobble.
                    var spring = blocking || faking ? new Vector2(7f, 0.85f) : gloveSpring;
                    for (int i = 0; i < steps; i++) Spring(ref g.pos, ref g.vel, target, spring, h);
                    // (A spent glove goes dim fast: in a quick combination only the next one glows. A fake glows up as a
                    // real wind-up does.)
                    g.glow = faking ? Mathf.MoveTowards(g.glow, 1f, dt / Mathf.Max(0.05f, style.fakeSeconds))
                                    : Mathf.MoveTowards(g.glow, 0f, dt * 8f);
                    g.size = Mathf.MoveTowards(g.size, g.broken ? BrokenSize : 1f, dt * 2f);
                }
                for (int i = 0; i < steps; i++) Spring(ref g.spin, ref g.spinVel, Vector3.zero, new Vector2(2.2f, 0.32f), h);
                g.spin = Vector3.ClampMagnitude(g.spin, 80f);
                g.lastPos = g.pos;
                // Punching (or feinting), its knuckles turn onto the player within 1/6 s; back to its guard after.
                g.aim = Mathf.MoveTowards(g.aim, g.free || Time.time < g.aimUntil ? 1f : 0f, dt * 6f);
                Show(g);
            }
            // The shoulders after the gloves: they follow where the gloves are now (both first: a punching one turns the
            // other back).
            foreach (var sh in shoulders)
            {
                if (sh?.t == null) continue;
                for (int i = 0; i < steps; i++) Spring(ref sh.off, ref sh.vel, Vector3.zero, ShoulderSpring, h);
                sh.off = Vector3.ClampMagnitude(sh.off, 0.12f);
                FollowGlove(sh, dt);
            }
            foreach (var sh in shoulders)
                if (sh?.t != null) ApplyShoulder(sh, dt);
        }

        // ---------- Where it stands ----------

        // In front of the player's eyes at Distance (walking round to stay in front of the face; its level may circle off
        // to an angle, step in and out, or dash to the player's side), facing them; planted while it punches (its feet
        // coast to a stop). A shove pushes it back first.
        private void Place(Transform e, float dt)
        {
            // (A taunt from out of reach stands planted too: the free shot costs the player a step in.)
            bool tauntOut = mode == Mode.Taunt && style.tauntOutside;
            bool planted = mode == Mode.WindUp || mode == Mode.Throw || tauntOut;
            if (shoveVel.sqrMagnitude > 0.0001f)
            {
                var pushed = transform.position + shoveVel * dt;
                var out1 = Flat(pushed - home);
                // (Never pulled back in past where it stands: keeping its distance may take it past Stay Within.)
                float edge = Mathf.Max(stayWithin, Flat(transform.position - home).magnitude);
                if (out1.magnitude > edge) pushed = home + out1.normalized * edge;
                pushed.y = home.y;
                transform.position = pushed;
                shoveVel *= Mathf.Exp(-6f * dt);
            }
            // (Open, taunting or its guard low, it stays in reach: the player's counter, or their free shots while it's
            // winded, land.)
            range = Mathf.MoveTowards(range, !fighting ? 0f : IsOpen && !tauntOut ? Mathf.Min(range, 0f) : rangeWant,
                                      dt * Mathf.Max(0.1f, style.rangeSpeed));
            var look = Flat(e.position - transform.position);
            bool staggering = shoveVel.sqrMagnitude > 0.05f * 0.05f;
            // Where it is round the player's front now (degrees, + = the player's right): its footwork goes on from here.
            var facingThem = Flat(e.forward);
            bearingNow = facingThem.sqrMagnitude > 0.01f && look.sqrMagnitude > 0.0001f ? Vector3.SignedAngle(facingThem, -look, Vector3.up) : 0f;
            // Open, taunting or its guard low in the player's view: it holds its angle (the player's punch lands on a
            // still target); walked past (out of their view), or walked on 0.6 m since it opened, it comes round as ever
            // (till they're back within 0.45 m of there: a sway at the edge never flips it on and off).
            if (IsOpen && !wasOpen) openFrom = e.position;
            wasOpen = IsOpen;
            float walked = Flat(e.position - openFrom).magnitude;
            walkedOff = walked >= 0.6f || (walkedOff && walked >= 0.45f);
            bool holding = IsOpen && Mathf.Abs(bearingNow) <= 65f && !walkedOff;
            if (style.circle <= 0f || !fighting)
            {
                orbit = Mathf.SmoothDamp(orbit, 0f, ref orbitVel, 0.3f, 90f, dt);
            }
            else if (planted || staggering || Time.time < sideUntil || holding)
            {
                // It can't step round now (or it holds its angle): its circling starts again from where it is.
                orbit = Mathf.Clamp(bearingNow, -style.circle, style.circle);
                orbitVel = 0f;
            }
            else orbit = Mathf.SmoothDamp(orbit, orbitWant, ref orbitVel, 0.3f, style.circleSpeed, dt);
            // Its heading round the player starts again from where it is whenever it can't step round. Holding its angle,
            // it stays put in the room as the player slips or leans to the side (the player's punch lands on a still
            // target), and comes along their line of sight as they step in or back.
            var where = -look;
            if (holding && wasHolding && !staggering && facingThem.sqrMagnitude > 0.01f && where.sqrMagnitude > 0.0001f)
            {
                var moved = Flat(e.position - eyesWere);
                var line = footBearing * where.magnitude - (moved - Vector3.Project(moved, facingThem));
                if (line.sqrMagnitude > 0.0001f) footBearing = line.normalized;
            }
            else if (where.sqrMagnitude > 0.0001f && (footBearing.sqrMagnitude < 0.5f || planted || staggering || Time.time < sideUntil || holding))
                footBearing = where.normalized;
            wasHolding = holding;
            eyesWere = e.position;
            if (staggering) footVel = Vector3.zero;
            else if (planted)
            {
                footVel *= Mathf.Exp(-14f * dt);
                transform.position += Flat(footVel) * dt;
                look = Flat(e.position - transform.position);
            }
            else
            {
                Vector3 target;
                if (Time.time < sideUntil)
                {
                    // To the side spot round the player on an arc, never through them: while it's well off, it aims a
                    // little way on round.
                    var eyesFlat = new Vector3(e.position.x, home.y, e.position.z);
                    var fromEyes = Flat(transform.position - eyesFlat);
                    var spot = SideSpot(e);
                    var toSpot = Flat(spot - eyesFlat);
                    if (fromEyes.sqrMagnitude > 0.0001f && toSpot.sqrMagnitude > 0.0001f && Vector3.Angle(fromEyes, toSpot) > 20f)
                        target = eyesFlat + Vector3.RotateTowards(fromEyes.normalized, toSpot.normalized, 40f * Mathf.Deg2Rad, 0f) *
                                 Mathf.Max(fromEyes.magnitude, toSpot.magnitude);
                    else target = spot;
                }
                else
                {
                    // Round the player on its circle: the heading turns towards its circling angle off the player's
                    // front (staying in front of the face as the player turns) at most Front Pull + its level's Circle
                    // Speed, and the feet follow it round (an arc, never through the player). The spot it picked holds
                    // in the room while it's still near the player's front, so the player can turn to square up to it.
                    if (footBearing.sqrMagnitude < 0.5f) footBearing = Flat(e.forward).sqrMagnitude > 0.0001f ? Flat(e.forward).normalized : Vector3.forward;
                    var front = Flat(e.forward);
                    // (Holding its angle: its feet only step in and out.)
                    if (front.sqrMagnitude > 0.01f && !holding)
                    {
                        front.Normalize();
                        // (Only once it's back round near the player's front: from farther round it comes at full speed.)
                        bool hold = fighting && style.circle > 0f && circleTo.sqrMagnitude > 0.5f &&
                                    Vector3.Angle(circleTo, front) <= style.circle + 10f && Vector3.Angle(footBearing, front) <= style.circle + 10f;
                        var want = hold ? circleTo : Quaternion.AngleAxis(fighting ? orbit : 0f, Vector3.up) * front;
                        footBearing = Vector3.RotateTowards(footBearing, want, (hold ? style.circleSpeed : frontPull + style.circleSpeed) * Mathf.Deg2Rad * dt, 0f);
                    }
                    float leanShift = headHeight * scale * Mathf.Sin(leanNow * Mathf.Deg2Rad);
                    float keep = fighting ? Distance + range : RestDistance;
                    target = new Vector3(e.position.x, home.y, e.position.z) + footBearing * (keep + leanShift);
                }
                var off = Flat(target - home);
                if (off.magnitude > stayWithin)
                {
                    // Held at Stay Within while that's in the player's view, on its side of them and no nearer their eyes
                    // than its distance; else it keeps its distance where it's going (past Stay Within): never into them,
                    // and never to a spot out of their view or on their far side.
                    var eyesFlat = new Vector3(e.position.x, home.y, e.position.z);
                    var held = home + off.normalized * stayWithin;
                    var toHeld = Flat(held - eyesFlat);
                    var ahead = Flat(target - eyesFlat);
                    float least = Mathf.Min(ahead.magnitude, (fighting ? Distance : RestDistance) + headHeight * scale * Mathf.Sin(leanNow * Mathf.Deg2Rad));
                    bool inView = facingThem.sqrMagnitude < 0.01f || Vector3.Angle(facingThem, toHeld) <= 65f;
                    target = ahead.sqrMagnitude < 0.0001f ||
                             (inView && Vector3.Dot(toHeld, ahead) > 0f && toHeld.magnitude >= least)
                        ? held
                        : eyesFlat + ahead.normalized * least;
                }
                target.y = home.y;
                footGap = Flat(target - transform.position).magnitude;
                // (Stepping in to punch: quick feet, as a dash's.)
                float speed = style.moveSpeed * (dashing ? 1.7f : stepping ? 1.5f : 1f);
                var pos = style.footSmooth > 0f
                    ? Vector3.SmoothDamp(transform.position, target, ref footVel, style.footSmooth * (dashing || stepping ? 0.6f : 1f), speed, dt)
                    : Vector3.MoveTowards(transform.position, target, speed * dt);
                pos.y = home.y;
                transform.position = pos;
                look = Flat(e.position - transform.position);
            }
            // Room for the player's face: its head (leaning into a punch, stepping in, weaving) comes no nearer their eyes
            // than Head Room past its own round; its feet give way (smoothly, at Head Room Speed at most): away from their
            // eyes, straight back down their line of sight while it's within 60 degrees of their front (walked into there,
            // it backs off ahead of them rather than sliding round), farther round partly to the side.
            var toHead = Flat(HeadPoint - e.position);
            float room = headRadius * scale + headRoom;
            if (fighting && toHead.sqrMagnitude > 0.0001f && toHead.magnitude < room)
            {
                var away = toHead.normalized;
                if (facingThem.sqrMagnitude > 0.01f)
                {
                    var down = facingThem.normalized;
                    away = Vector3.Lerp(away, down, Mathf.Clamp01(2f * Vector3.Dot(away, down))).normalized;
                }
                transform.position += away * Mathf.Min(room - toHead.magnitude, HeadRoomSpeed * dt);
                look = Flat(e.position - transform.position);
            }
            if (look.sqrMagnitude > 0.0001f && mode != Mode.Throw)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look.normalized, Vector3.up), turnSpeed * dt);
        }

        // Its footwork: a new angle off the player's front to circle to, well away from where it is (a pivot: to the other
        // side of the player's front).
        private void Turn(bool pivot)
        {
            nextTurnAt = Time.time + Every(style.circleEvery);
            float most = style.circle;
            if (most <= 0f)
            {
                orbitWant = 0f;
                return;
            }
            float at = Mathf.Clamp(bearingNow, -most, most);
            float want = Random.Range(-most, most);
            if (pivot || Mathf.Abs(want - at) < most * 0.5f)
                want = (at > 0f ? -1f : 1f) * Random.Range(most * 0.5f, most);
            orbitWant = want;
            // That angle off the player's front now, as a spot in the room (see Place); none while it's out of their view
            // (as Act's): it comes round at its full Front Pull first.
            var eye = Eyes();
            var f = eye != null ? Flat(eye.forward) : Vector3.zero;
            circleTo = f.sqrMagnitude > 0.01f && Mathf.Abs(bearingNow) <= 65f
                ? Quaternion.AngleAxis(orbitWant, Vector3.up) * f.normalized
                : Vector3.zero;
        }

        // Head and body movement (its level's weave): rolling from side to side, ducking as it passes the middle, at a
        // speed that drifts (smooth, never a metronome); less as it punches, none when it's open, taunting or resting.
        private void Weave(float dt)
        {
            float share = !fighting ? 0f : mode == Mode.Guard || mode == Mode.Recover ? 1f : mode == Mode.WindUp || mode == Mode.Throw ? 0.3f : 0f;
            weaveShare = Mathf.MoveTowards(weaveShare, share, dt * 2.5f);
            // A duck under a punch coming across (see Duck): quick down, back up.
            duckExtra = Mathf.MoveTowards(duckExtra, Time.time < duckUntil ? duckDeep * scale : 0f, dt * 1.6f);
            if (style.weave <= 0f && style.duck <= 0f)
            {
                weaveNow = Vector2.zero;
                duckNow = -duckExtra;
                return;
            }
            float t = Time.time;
            float speed = Mathf.Lerp(style.weaveSpeed.x, Mathf.Max(style.weaveSpeed.x, style.weaveSpeed.y), Mathf.PerlinNoise(t * 0.35f, weaveSeed));
            // (Half a turn is one weave, side to side.)
            weavePhase += dt * speed * Mathf.PI;
            float most = Mathf.Lerp(0.55f, 1f, Mathf.PerlinNoise(t * 0.27f, weaveSeed + 3.7f)) * weaveShare;
            float s = Mathf.Sin(weavePhase);
            weaveNow = new Vector2(Mathf.Cos(weavePhase) * style.weave * most, 0f);
            duckNow = -s * s * style.duck * most - duckExtra;
        }

        // The boxer's bounce and lean: back as it winds up a haymaker, in as it throws, rocking when open, wiggling as it
        // taunts. (Applied with the springs in Late Update.)
        private void Bob(float dt)
        {
            if (mode == Mode.Down || mode == Mode.Gone || building)
            {
                // (Down, it's dizzy: once it's built again it shakes it off, see Acting.)
                wasDizzy = mode == Mode.Down;
                return;
            }
            float t = Time.time;
            float bounce = style.bounce;
            float up = Mathf.Sin(t * style.bouncesPerSecond * Mathf.PI * 2f) * bounce;
            float roll = Mathf.Sin(t * style.bouncesPerSecond * Mathf.PI) * 3f;
            float side = 0f;
            float want = lean;
            switch (mode)
            {
                case Mode.WindUp:
                    // (An uppercut crouches over its dip; 2026-12-09.)
                    want = CurrentMove == Move.Haymaker || overPunch ? -10f : CurrentMove == Move.Uppercut ? lean + 4f : lean - 4f;
                    break;
                case Mode.Throw:
                    // In behind a straight one; a round one turns more than it leans; an uppercut rises (2026-12-09).
                    want = lean + (CurrentMove == Move.Hook || CurrentMove == Move.Swing ? 6f : CurrentMove == Move.Uppercut ? 2f : 10f);
                    break;
                case Mode.Open:
                    if (t < stumbleUntil)
                    {
                        // Stumbling on past its missed punch: pitched forward, off balance.
                        want = lean + 10f + Mathf.Sin(t * 9f) * 3f;
                        roll = Mathf.Sin(t * 6f) * 7f;
                    }
                    else
                    {
                        want = -6f + Mathf.Sin(t * 9f) * 4f;
                        roll = Mathf.Sin(t * 5f) * 9f;
                    }
                    break;
                case Mode.Taunt:
                    roll = Mathf.Sin(t * 11f) * 12f;
                    up *= 2f;
                    // (Its level's foot shuffle: quick little steps from side to side, gloves down; a wiggle's.)
                    if (style.shuffle && !trapTaunt && tauntKind == TauntKind.Wiggle)
                    {
                        side = Mathf.Sin(t * 25f) * 0.03f;
                        roll *= 0.5f;
                    }
                    break;
                case Mode.LowGuard:
                    want = lean + 6f;
                    break;
                case Mode.Waiting:
                    up *= 0.6f;
                    break;
            }
            // Its face's body language: slumped and heaving when tired, pulled back and shaking when scared, lolling when
            // crazy; and the head's own pose (nodding, tipping).
            var pose = Vector2.zero;
            switch (FaceNow)
            {
                case Face.Tired:
                    want += 5f;
                    up = up * 0.4f + Mathf.Sin(t * 3.6f) * bounce * 0.9f;
                    pose = new Vector2(10f + Mathf.Sin(t * 3.6f) * 3f, 5f);
                    break;
                case Face.Scared:
                    want -= 4f;
                    roll += Mathf.Sin(t * 41f) * 1.4f;
                    pose = new Vector2(-8f, Mathf.Sin(t * 38f) * 2f);
                    break;
                case Face.Crazy:
                    roll += Mathf.Sin(t * 4.3f) * 5f;
                    pose = new Vector2(Mathf.Sin(t * 2.6f) * 7f, Mathf.Sin(t * 4.3f) * 15f);
                    break;
                case Face.Taunt:
                    pose = new Vector2(-4f, Mathf.Sin(t * 6f) * 8f);
                    break;
                case Face.Dizzy:
                    pose = new Vector2(Mathf.Cos(t * 5f) * 8f, Mathf.Sin(t * 5f) * 12f);
                    break;
            }
            Acting(dt, t, ref up, ref roll, ref want, ref pose);
            headPose = Vector2.Lerp(headPose, pose, 1f - Mathf.Exp(-12f * dt));
            leanNow = Mathf.Lerp(leanNow, want, 1f - Mathf.Exp(-10f * dt));
            Weave(dt);
            bobUp = up + duckNow;
            bobRoll = roll;
            bobSide = Mathf.Lerp(bobSide, side, 1f - Mathf.Exp(-30f * dt));
        }

        private void ApplyBody()
        {
            if (body == null) return;
            float s = Mathf.Max(0.01f, scale);
            body.localPosition = new Vector3(bobSide, bobUp, 0f) / s;
            // (A positive roll tips its top to its left; a positive lean tips it towards the player.)
            // (Its twist into its punches turns it on its spin: see Acting.)
            body.localRotation = AngleAxis(rock) * Quaternion.Euler(leanNow + slip.y, spinNow + twist, bobRoll + slip.x);
            // Its duck squashes the stack (knees bending): the bottom pumpkin stays on the floor, the middle comes down
            // half as far as the head. (Not while it lies in pieces: they're where they fell.) Its acting squashes and
            // stretches the bottom and middle pumpkins (the stack above rides on them) and waddles its bottom one.
            if (mode == Mode.Down) return;
            if (bottom != null)
            {
                bottom.localPosition = bottomRest.pos - Vector3.up * (duckNow / s);
                bottom.localRotation = bottomRest.rot * Quaternion.Euler(0f, 0f, waddle);
                SetScale(bottom, Squashed(bottomScale, squashB));
            }
            if (middle != null)
            {
                middle.localPosition = middleRest.pos + Vector3.up * (LiftB - duckNow * 0.5f / s);
                SetScale(middle, Squashed(middleScale, squashM));
            }
        }

        // The head's knock on top of the stack's pose: back (root space) and tipped round its neck; its face's own pose on
        // top of that.
        private void ApplyHead()
        {
            if (head == null || body == null) return;
            var inverse = Quaternion.Inverse(body.localRotation);
            head.localPosition = headRest.pos + inverse * (headOff / Mathf.Max(0.01f, scale)) + Vector3.up * LiftHead;
            head.localRotation = inverse * AngleAxis(headTilt) * body.localRotation * headRest.rot *
                                 Quaternion.Euler(headPose.x, HeadYaw(), headPose.y);
        }

        // How far a shoulder follows its glove off its guard: a little (Shoulder Follow), and further with a punch that
        // glove throws (Shoulder Drive: back with the wind-up, through with the throw, easing off after it).
        private void FollowGlove(Shoulder sh, float dt)
        {
            sh.drive = Mathf.MoveTowards(sh.drive, sh.glove != null && sh.glove == attacking ? acting : 0f, dt * 4f);
            sh.follow = Vector3.zero;
            if (sh.glove == null) return;
            var away = Quaternion.Inverse(transform.rotation) * (sh.glove.pos - GuardPoint(sh.glove)) / Mathf.Max(0.01f, scale);
            sh.follow = Vector3.ClampMagnitude(away * Mathf.Lerp(shoulderFollow.x, shoulderDrive.x, sh.drive),
                                               Mathf.Lerp(shoulderFollow.y, shoulderDrive.y, sh.drive));
        }

        // A shoulder on the stack: knocked back by a punch, rolling with its glove (in with a punch, back with a wind-up),
        // shrugging, hunching or drooping with the face.
        private void ApplyShoulder(Shoulder sh, float dt)
        {
            if (body == null) return;
            float t = Time.time;
            var follow = sh.follow;
            // Its shoulders turn round its spine: the other one's punch takes this one the other way (back as it throws,
            // in as it winds up).
            var other = shoulders[0] == sh ? shoulders[1] : shoulders[0];
            if (other != null && other.drive > 0f) follow.z -= other.follow.z * shoulderDrive.z * other.drive;
            // (x out to its side, y up, z towards the player)
            var pose = FaceNow switch
            {
                // Shrugging, one then the other: "come on".
                Face.Taunt => new Vector3(0f, Mathf.Max(0f, Mathf.Sin(t * 11f + sh.side * 1.6f)) * 0.05f, 0f),
                // Hunched up and in, shaking.
                Face.Scared => new Vector3(-0.025f, 0.05f + Mathf.Sin(t * 40f + sh.side) * 0.005f, -0.02f),
                // Drooped, heaving with its breath.
                Face.Tired => new Vector3(0f, -0.035f + Mathf.Sin(t * 3.6f) * 0.018f, 0.01f),
                Face.Crazy => new Vector3(0f, 0.025f + Mathf.Sin(t * 23f + sh.side * 2f) * 0.008f, 0f),
                // A flinch.
                Face.Hurt => new Vector3(-0.015f, 0.03f, -0.01f),
                _ => Vector3.zero,
            };
            // (Its acting's own: a chuckle, a taunt's, a shiver as it shakes off a daze; see Shoulder Acting.)
            if (acting > 0f && ShoulderActing(sh, t, out var acted)) pose = Vector3.Lerp(pose, acted, acting);
            if (t < shakeUntil) pose.y += Mathf.Sin((t - shakeFrom) * 47f + sh.side) * 0.015f * ((shakeUntil - t) / ShakeSeconds) * acting;
            pose.x *= sh.side;
            sh.pose = Vector3.Lerp(sh.pose, pose, 1f - Mathf.Exp(-14f * dt));
            var inverse = Quaternion.Inverse(body.localRotation);
            sh.t.localPosition = sh.rest.pos + inverse * (sh.off / Mathf.Max(0.01f, scale) + follow) + sh.pose +
                                 Vector3.up * LiftShoulder(sh);
        }

        // ---------- Acting (2026-12-07: "make it funny, yet professionally") ----------

        // Its acting on top of its moves, Acting times (looks only: its guard, its punches and where it's hit never move
        // for it). Its bounce is mostly in its knees: the bottom pumpkin squashes and stretches, the middle softer, and
        // less of it is a hop. It coils down and turns its punching shoulder back as it winds up, then stretches up and
        // twists into the punch (its eyes stay on the player). Walking, its bottom pumpkin waddles and it leans into the
        // way it goes, its head a little behind. It chuckles when its punch lands, flexes, shimmies or sticks its chin out
        // to taunt, wobbles when dizzy (and shakes it off after), and its belly heaves when it's tired.
        private void Acting(float dt, float t, ref float up, ref float roll, ref float want, ref Vector2 pose)
        {
            float a = acting;
            float s = Mathf.Max(0.01f, scale);
            // Its knees: its bounce bends the stack instead of hopping it (its bottom stays on the floor), the bottom
            // pumpkin most; its head bobs a little more than the old hop did (1.4 times), so the squash reads.
            float bend = up * a;
            up -= bend;
            float wantB = 1f + bend * 1f / Mathf.Max(0.05f, bottomLever * s);
            float wantM = 1f + bend * 0.4f / Mathf.Max(0.05f, middleLever * s);
            float twistTo = 0f, look = 0f, weight = 0f;
            var g = attacking;
            bool big = CurrentMove == Move.Haymaker || overPunch;
            switch (mode)
            {
                case Mode.WindUp:
                    // Coiling: down on its knees, its punching shoulder back, its chin tucked.
                    wantB -= (big ? 0.08f : 0.05f) * a;
                    wantM -= 0.03f * a;
                    if (g != null) twistTo = g.side * (big ? 24f : 14f);
                    pose.x += 6f * a;
                    // An uppercut dips to its punching side, loading that leg.
                    if (g != null && CurrentMove == Move.Uppercut) weight = -g.side * punchWeight.y;
                    break;
                case Mode.Throw:
                    // Uncoiling: up, and its shoulder into it (round ones turn the most).
                    wantB += 0.06f * a;
                    wantM += 0.05f * a;
                    if (g != null)
                        twistTo = -g.side * (CurrentMove == Move.Hook || CurrentMove == Move.Swing ? 24f
                                             : CurrentMove == Move.Uppercut ? 12f : big ? 26f : 17f);
                    // Its weight: a round one tips it away from the punching side (onto the other foot); an uppercut
                    // rises out of its dip, the other way.
                    if (g != null && (CurrentMove == Move.Hook || CurrentMove == Move.Swing)) weight = g.side * punchWeight.x;
                    else if (g != null && CurrentMove == Move.Uppercut) weight = g.side * punchWeight.y * 0.5f;
                    break;
                case Mode.Open:
                    // Stumbling on: its legs wobble (its gloves windmill, see Guard Point).
                    if (t < stumbleUntil) wantB += Mathf.Sin(t * 13f) * 0.05f * a;
                    break;
                case Mode.Taunt:
                    if (trapTaunt || tauntKind == TauntKind.Wiggle) break;
                    // A taunt's own body instead of the wiggle (its gloves: see Taunt Glove).
                    up *= Mathf.Lerp(1f, 0.5f, a);
                    switch (tauntKind)
                    {
                        case TauntKind.Flex:
                            // Leaning back, chest out, tipped to its flexed glove and admiring it.
                            roll = Mathf.Lerp(roll, -flexSide * 6f, a);
                            want -= 7f * a;
                            wantM += (0.04f + Mathf.Sin(t * 7f) * 0.015f) * a;
                            pose = Vector2.Lerp(pose, new Vector2(-6f, -flexSide * 8f), a);
                            look = flexSide * 28f;
                            break;
                        case TauntKind.Shimmy:
                            // Its shoulders shimmy (its head steady), a little sway.
                            roll = Mathf.Lerp(roll, Mathf.Sin(t * 8.5f) * 4f, a);
                            pose = Vector2.Lerp(pose, new Vector2(-3f, Mathf.Sin(t * 8.5f) * 7f), a);
                            twistTo = Mathf.Sin(t * 17f) * 12f;
                            break;
                        case TauntKind.Chin:
                            // Its chin up and out, a slow sway: "hit me".
                            roll = Mathf.Lerp(roll, Mathf.Sin(t * 4f) * 5f, a);
                            wantM += 0.03f * a;
                            pose = Vector2.Lerp(pose, new Vector2(-15f, Mathf.Sin(t * 5f) * 7f), a);
                            look = Mathf.Sin(t * 2.5f) * 8f;
                            break;
                    }
                    break;
            }
            // Its feelings in its body.
            if (FaceNow == Face.Taunt && mode != Mode.Taunt && t < laughUntil)
            {
                // A chuckle (its punch landed): quick little bounces from its belly, its head thrown back and wagging.
                float c = Mathf.Abs(Mathf.Sin(t * 15f));
                up += c * 0.012f * a;
                wantM += c * 0.04f * a;
                pose += new Vector2(-9f, Mathf.Sin(t * 7.5f) * 5f) * a;
            }
            bool dizzy = FaceNow == Face.Dizzy;
            if (dizzy)
            {
                // A figure of eight on wobbly legs (slower than its rocking: drunk, not shaking).
                roll = Mathf.Lerp(roll, Mathf.Sin(t * 3.4f) * 9f, a);
                want = Mathf.Lerp(want, -6f + Mathf.Sin(t * 6.8f) * 4f, a);
                wantB += Mathf.Sin(t * 6.8f + 1f) * 0.03f * a;
            }
            else if (wasDizzy)
            {
                // Its head clears (or it's built again after a knockdown): it shakes it off, "brrr".
                shakeFrom = t;
                shakeUntil = t + ShakeSeconds;
            }
            wasDizzy = dizzy;
            // Tired: its belly swells and sinks with each breath.
            if (FaceNow == Face.Tired) wantM += Mathf.Sin(t * 3.6f) * 0.045f * a;
            // Its feet: the bottom pumpkin waddles from side to side and gives a little each step as it moves (its head
            // stays steady); it leans into the way it goes; its head lags behind a change of pace and catches up.
            var feet = Quaternion.Inverse(transform.rotation) * Flat(footVel);
            float speed = Mathf.Min(feet.magnitude, 2.5f);
            stepShare = Mathf.MoveTowards(stepShare, Mathf.Clamp01(speed / 0.5f) * a, dt * 4f);
            stepPhase = Mathf.Repeat(stepPhase + dt * speed / StepLength * Mathf.PI, Mathf.PI * 2f);
            waddle = Mathf.Sin(stepPhase) * 7f * stepShare;
            wantB -= Mathf.Abs(Mathf.Sin(stepPhase)) * 0.03f * stepShare;
            want += Mathf.Clamp(feet.z, -1.2f, 1.2f) * 3f * a;
            roll -= Mathf.Clamp(feet.x, -1.2f, 1.2f) * 3f * a;
            var change = feet - lastFeet;
            lastFeet = feet;
            if (change.sqrMagnitude < 4f) headVel -= change * (0.3f * a);
            twistWant = twistTo * a;
            // (Its weight shifts over a tenth of a second or so, not at once.)
            weightRoll = Mathf.Lerp(weightRoll, weight * a, 1f - Mathf.Exp(-12f * dt));
            roll += weightRoll;
            headLook = Mathf.Lerp(headLook, look, 1f - Mathf.Exp(-8f * dt));
            squashBWant = Mathf.Clamp(wantB, 0.85f, 1.15f);
            squashMWant = Mathf.Clamp(wantM, 0.85f, 1.15f);
        }

        // A shoulder's acting now, if it has one (x out, y up, z towards the player, at scale 1): a flex shrugs the
        // flexing side; the shimmy shakes them in turn; the chin pulls them back, chest out; both bounce as it chuckles.
        private bool ShoulderActing(Shoulder sh, float t, out Vector3 pose)
        {
            pose = Vector3.zero;
            if (mode == Mode.Taunt)
            {
                if (trapTaunt) return false;
                switch (tauntKind)
                {
                    case TauntKind.Flex:
                        pose.y = sh.side == flexSide ? 0.05f : -0.015f;
                        return true;
                    case TauntKind.Shimmy:
                        pose.y = Mathf.Max(0f, Mathf.Sin(t * 17f + sh.side * 1.6f)) * 0.03f;
                        return true;
                    case TauntKind.Chin:
                        pose = new Vector3(0f, 0.02f, -0.035f);
                        return true;
                    default:
                        return false;
                }
            }
            if (FaceNow != Face.Taunt || t >= laughUntil) return false;
            pose.y = Mathf.Abs(Mathf.Sin(t * 15f)) * 0.03f;
            return true;
        }

        // The head's own turn (degrees, + = to its right): its eyes stay on the player through its twist; it looks at its
        // flexed glove; it shakes off a daze; a big hit spins it right round (a little too far, and back).
        private float HeadYaw()
        {
            if (acting <= 0f) return 0f;
            float t = Time.time;
            float yaw = -twist * 0.8f + headLook * acting;
            if (t < shakeUntil) yaw += Mathf.Sin((t - shakeFrom) * 45f) * 18f * ((shakeUntil - t) / ShakeSeconds) * acting;
            float k = (t - headSpinFrom) / HeadSpinSeconds;
            if (k >= 0f && k < 1f) yaw += headSpinWay * 360f * EaseOutBack(k);
            return yaw;
        }

        // How far its squashes take the stack above up (body space): the bottom's for the middle, both for the head; a
        // shoulder rides its share of the way up the middle.
        private float LiftB => bottomLever * (squashB - 1f);

        private float LiftHead => LiftB + middleLever * (squashM - 1f);

        private float LiftShoulder(Shoulder sh) =>
            LiftB + middleLever * (squashM - 1f) * (middleLever > 0.01f ? Mathf.Clamp01((sh.rest.pos.y - middleRest.pos.y) / middleLever) : 1f);

        // A real taunt's glove spot (as Open Guard: x out to the glove's side, y up, z towards the player, at scale 1): the
        // wiggle's out wide and low; the flex's up by its head (the other on its hip); the shimmy's out at its chest; the
        // chin's behind its back. Never in front of its face: a taunt is a free shot.
        private Vector3 TauntGlove(Glove g) => tauntKind switch
        {
            TauntKind.Flex => g.side == flexSide ? new Vector3(0.33f, 0.1f, -0.06f) : new Vector3(0.42f, -0.42f, -0.06f),
            TauntKind.Shimmy => new Vector3(0.5f, -0.2f, 0.06f),
            TauntKind.Chin => new Vector3(0.36f, -0.38f, -0.3f),
            _ => openGuard,
        };

        // Where its gloves meet for a tap: in front of its chest, this far apart (metres at scale 1; 0 = touching).
        private Vector3 TapPoint(Glove g, float apart) =>
            RestHeadPoint() + transform.rotation * (new Vector3(g.side * (gloveRadius * 0.9f + apart), -0.3f, 0.26f) * scale);

        // Built (acting): it taps its gloves together twice in front of its chest, knuckles to knuckles ("let's go"); they
        // spring up to its guard as it's ready.
        private IEnumerator TapGloves()
        {
            var l = gloves[0];
            var r = gloves[1];
            if (l?.t == null || r?.t == null) yield break;
            var fromL = l.pos;
            var fromR = r.pos;
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                float k = Smooth(t / 0.2f);
                l.pos = Vector3.Lerp(fromL, TapPoint(l, 0f), k);
                r.pos = Vector3.Lerp(fromR, TapPoint(r, 0f), k);
                tapTurn = k;
                Show(l);
                Show(r);
                yield return null;
            }
            tapTurn = 1f;
            Play(gloveSounds, (TapPoint(l, 0f) + TapPoint(r, 0f)) * 0.5f, volume * 0.5f);
            for (float t = 0f; t < 0.24f; t += Time.deltaTime)
            {
                float apart = Mathf.Sin(t / 0.24f * Mathf.PI) * 0.07f;
                l.pos = TapPoint(l, apart);
                r.pos = TapPoint(r, apart);
                Show(l);
                Show(r);
                yield return null;
            }
            l.pos = l.lastPos = TapPoint(l, 0f);
            r.pos = r.lastPos = TapPoint(r, 0f);
            l.vel = r.vel = Vector3.zero;
            Show(l);
            Show(r);
            Play(gloveSounds, (l.pos + r.pos) * 0.5f, volume * 0.6f);
            yield return new WaitForSeconds(0.1f);
        }

        // Its acting stops where it is (knocked down: its pieces fall as they are at rest).
        private void ResetActing()
        {
            squashB = squashM = squashBWant = squashMWant = 1f;
            squashBVel = squashMVel = 0f;
            twist = twistVel = twistWant = weightRoll = 0f;
            waddle = stepShare = headLook = 0f;
            shakeUntil = headSpinFrom = -99f;
            if (bottom != null)
            {
                bottom.localScale = bottomScale;
                bottom.localRotation = bottomRest.rot;
            }
            if (middle != null) middle.localScale = middleScale;
        }

        // ---------- How it takes a punch ----------

        // The head flies back the way the punch went, tips back round its neck (turning if hit off the middle), and the
        // stack rocks and is shoved a little: all by how hard (s: 0 = the softest punch, 1 = the hardest).
        private void KnockHead(Vector3 direction, Vector3 at, float s, float harder)
        {
            s = Mathf.Clamp01(s);
            // (A heavy man, Knock Share under 1, takes only that share of it.)
            harder *= knockShare;
            var d = Quaternion.Inverse(transform.rotation) * direction;
            headVel += d * (Mathf.Lerp(headKnock.x, headKnock.y, s) * harder);
            float tip = Mathf.Lerp(headTip.x, headTip.y, s) * harder;
            var axis = Vector3.Cross(Vector3.up, d);
            if (axis.sqrMagnitude > 0.0001f) headTiltVel += axis.normalized * tip;
            var lever = Quaternion.Inverse(transform.rotation) * (at - HeadPoint) / Mathf.Max(0.05f, headRadius * scale);
            headTiltVel += Vector3.ClampMagnitude(Vector3.Cross(lever, d), 1f) * (tip * 0.6f);
            // (The stack only rocks a little: the head snaps back, and a quick 1-2's second punch still finds it.)
            if (axis.sqrMagnitude > 0.0001f) rockVel += axis.normalized * (Mathf.Lerp(bodyRock.x, bodyRock.y, s) * 0.2f * harder);
            ShoveBack(direction, s * harder);
            // (Acting: the stack gives a little under it.)
            squashMVel -= Mathf.Lerp(0.3f, 1.2f, s) * harder * acting;
        }

        private void KnockBody(Vector3 direction, float s)
        {
            s = Mathf.Clamp01(s);
            var d = Quaternion.Inverse(transform.rotation) * direction;
            var axis = Vector3.Cross(Vector3.up, d);
            if (axis.sqrMagnitude > 0.0001f) rockVel += axis.normalized * (Mathf.Lerp(bodyRock.x, bodyRock.y, s) * knockShare);
            // The head nods with it, a little late.
            headVel += d * (Mathf.Lerp(headKnock.x, headKnock.y, s) * 0.25f * knockShare);
            ShoveBack(direction, s * 1.2f * knockShare);
            // (Acting: it folds round the punch, oof.)
            squashMVel -= Mathf.Lerp(0.8f, 2.5f, s) * knockShare * acting;
            squashBVel -= Mathf.Lerp(0.3f, 1f, s) * knockShare * acting;
        }

        // A glove knocked away (and spinning) the way the punch went; the head behind takes some of a punch on its guard.
        private void KnockGlove(Glove g, Vector3 direction, Vector3 at, float s)
        {
            if (g == null) return;
            s = Mathf.Clamp01(s);
            g.vel += direction * (Mathf.Lerp(gloveKnock.x, gloveKnock.y, s) * knockShare * (1f + 0.6f * (1f - GuardShare(g))));
            float spin = Mathf.Lerp(gloveSpin.x, gloveSpin.y, s) * knockShare;
            var axis = Vector3.Cross(Vector3.up, direction);
            if (axis.sqrMagnitude > 0.0001f) g.spinVel += axis.normalized * spin;
            var lever = (at - g.pos) / Mathf.Max(0.03f, gloveRadius * scale);
            g.spinVel += Vector3.ClampMagnitude(Vector3.Cross(lever, direction), 1f) * (spin * 0.5f);
            if (g.jiggle != null) g.jiggle.Hit(Mathf.Lerp(1f, 1.5f, s));
            if (g.free) return;
            var toHead = RestHeadPoint() - g.pos;
            if (Vector3.Dot(toHead, direction) > 0f && toHead.magnitude < (headRadius + gloveRadius) * scale + 0.12f)
                KnockHead(direction, g.pos, s, guardRock);
            else
                ShoveBack(direction, s * 0.3f * knockShare);
        }

        // A punch on a shoulder knocks it back (it springs back) and rocks the stack as a body shot does.
        private void KnockShoulder(Shoulder sh, Vector3 direction, float s)
        {
            if (sh == null) return;
            sh.vel += Quaternion.Inverse(transform.rotation) * direction * (Mathf.Lerp(shoulderKnock.x, shoulderKnock.y, Mathf.Clamp01(s)) * knockShare);
        }

        private void ShoveBack(Vector3 direction, float s)
        {
            var flat = Flat(direction);
            if (flat.sqrMagnitude < 0.0001f) return;
            shoveVel += flat.normalized * Mathf.Lerp(shove.x, shove.y, Mathf.Clamp01(s));
            shoveVel = Vector3.ClampMagnitude(shoveVel, shove.y * 1.5f);
        }

        // ---------- Its defence ----------

        // A fist coming at its head (fast, close, pointed at it): it blocks (a glove into the way), slips (leans out of
        // the way; a punch coming across it ducks, Duck Hooks) or pulls back out of reach (Pull Chance), by chance, at
        // most once in Defence Rest; a punch it doesn't take on gets through. Hard and Devil defend while winding up too
        // (with the glove that isn't punching). A punch into its trap taunt or its feint's bait is dodged for sure, and
        // it counters.
        private void Defend(Transform e)
        {
            if (e == null || Time.time < nextDefenceAt) return;
            bool trap = mode == Mode.Taunt && trapTaunt;
            bool ready = mode == Mode.Guard || trap || (level != Level.Easy && (mode == Mode.WindUp || mode == Mode.Recover));
            if (!ready) return;
            var face = RestHeadPoint();
            // (Out at its range, it sees a punch coming from there too.)
            float reach = headRadius * scale + noticeDistance + Mathf.Max(0f, range);
            // (Fist.All by index: no enumerator each frame.)
            var all = Fist.All;
            for (int i = 0; i < all.Count; i++)
            {
                var fist = all[i];
                if (fist == null || !fist.isActiveAndEnabled || !fist.IsFist) continue;
                var v = WorldVelocity(fist);
                if (v.sqrMagnitude < noticeSpeed * noticeSpeed) continue;
                var knuckles = fist.Knuckles;
                var to = face - knuckles;
                if (Vector3.Angle(v, to) > 28f) continue;
                // (A fast one at it: how near it gets, for a whiff that falls short, see Read Player.)
                if (style.punishWhiffs && v.sqrMagnitude >= 9f)
                {
                    if (whiffBy != fist)
                    {
                        whiffBy = fist;
                        whiffClosest = float.MaxValue;
                    }
                    whiffClosest = Mathf.Min(whiffClosest, to.magnitude);
                }
                if (to.magnitude > reach) continue;
                if (noticed.TryGetValue(fist, out var until) && Time.time < until) continue;
                noticed[fist] = Time.time + 0.5f;
                Remember(fist);
                int r = round - 1;
                bool again = !trap && Time.time >= baitUntil && ReadsRepeat(fist);
                if (trap || again || Time.time < baitUntil)
                {
                    // Sprung: dodged (or pulled back from) for sure, and it counters.
                    if (trap)
                    {
                        TrapsSprung++;
                        trapTaunt = false;
                        mode = Mode.Guard;
                        modeUntil = 0f;
                    }
                    else if (!again) Baited++;
                    baitUntil = 0f;
                    if (Random.value < Pick(style.pullChance, r, 0f) * 2f) PullBack(fist);
                    else Dodge(knuckles, face, v, fist);
                    forceCounter = true;
                    nextDefenceAt = Time.time + style.defenceRest;
                    return;
                }
                float block = Pick(style.blockChance, r, 0.3f);
                float slipping1 = Pick(style.slipChance, r, 0.1f);
                float pull = Pick(style.pullChance, r, 0f);
                // Its read of the player's habit (2026-12-16): the hand they throw most is stopped more (all three ways
                // scaled up together, 92% at most).
                float share = HabitShare(fist);
                float read = Pick(style.habitRead, r, 0f) * Mathf.Max(0f, share - 0.5f) * 2f;
                float all1 = block + slipping1 + pull, added = 0f;
                if (read > 0f && all1 > 0f)
                {
                    float k = Mathf.Max(1f, Mathf.Min(0.92f, all1 + read) / all1);
                    block *= k;
                    slipping1 *= k;
                    pull *= k;
                    added = all1 * (k - 1f);
                }
                float roll = Random.value;
                bool took, blocked = false;
                if (roll < block) took = blocked = Block(knuckles, face);
                else if (roll < block + slipping1)
                {
                    Dodge(knuckles, face, v, fist);
                    took = true;
                }
                else if (roll < block + slipping1 + pull)
                {
                    PullBack(fist);
                    took = true;
                }
                else took = false;
                if (took && added > 0f && roll >= block + slipping1 + pull - added)
                {
                    // (The roll fell in the share its read added: that one was the read's.)
                    HabitReads++;
                }
                if (took && read > 0f && share >= 0.75f && fighting)
                {
                    // Read like a book (3 in 4 from that hand): it counters for sure (a slip's at its end, as a bait's).
                    HabitCounters++;
                    if (blocked && mode == Mode.Guard && routine == null)
                    {
                        quickNext = true;
                        nextActionAt = Mathf.Min(nextActionAt, Time.time + 0.2f);
                    }
                    else if (!blocked) forceCounter = true;
                }
                if (!took)
                {
                    // Not stopping this one (or its glove on that side is broken): it flinches.
                    flinchUntil = Time.time + flinchSeconds;
                    continue;
                }
                nextDefenceAt = Time.time + style.defenceRest;
                return;
            }
        }

        // The glove on the fist's side snaps into its way, in front of the face (false: it can't: that glove is broken,
        // and the other one never crosses over for it).
        private bool Block(Vector3 knuckles, Vector3 face)
        {
            float x = Vector3.Dot(knuckles - face, transform.right);
            var g = x >= 0f ? gloves[1] : gloves[0];
            if (Broken(g)) return false;
            if (g == null || g.free) g = g == null ? null : Other(g);
            if (g == null || g.free || g.broken) return false;
            var way = knuckles - face;
            way = way.sqrMagnitude > 0.0001f ? way.normalized : transform.forward;
            var at = face + way * ((headRadius + gloveRadius * 0.85f) * scale);
            g.blockLocal = transform.InverseTransformPoint(at);
            g.blockUntil = Mathf.Max(g.blockUntil, Time.time + blockSeconds);
            ItsBlocks++;
            return true;
        }

        // A slip, or (its level ducks hooks) a duck under a punch coming across.
        private void Dodge(Vector3 knuckles, Vector3 face, Vector3 v, Fist fist)
        {
            if (style.duckHooks && Mathf.Abs(Vector3.Dot(v, transform.right)) > 0.55f * v.magnitude) Duck(fist);
            else Slip(knuckles, face, fist);
        }

        // Leans away from the fist's side (a straight one: either way), now and then straight back.
        private void Slip(Vector3 knuckles, Vector3 face, Fist fist)
        {
            float x = Vector3.Dot(knuckles - face, transform.right);
            float away = Mathf.Abs(x) < 0.08f ? (Random.value < 0.5f ? -1f : 1f) : -Mathf.Sign(x);
            // (Straight back too when its weave already leans that way: a slip always moves its head.)
            float to = -away * slipSide;
            slipTarget = Random.value < 0.3f || Mathf.Abs(to - slip.x) < slipSide * 0.5f ? new Vector2(0f, -slipBack) : new Vector2(to, -slipBack * 0.3f);
            slipUntil = Time.time + slipSeconds;
            slipping = true;
            slipHit = false;
            ItsSlips++;
            MarkDodged(fist);
        }

        // Ducks under a punch coming across (a hook, a swing): its head drops, the stack squashes, a little lean in; then
        // it may come up punching (as after a slip).
        private void Duck(Fist fist)
        {
            duckUntil = Time.time + slipSeconds;
            slipTarget = new Vector2(0f, 6f);
            slipUntil = duckUntil;
            slipping = true;
            slipHit = false;
            Ducks++;
            MarkDodged(fist);
        }

        // Snaps back out of reach: its feet jump back (Pull Speed), its head leans back; then it may counter (stepping
        // back in).
        private void PullBack(Fist fist)
        {
            var e = Eyes();
            var away = e != null ? Flat(transform.position - e.position) : -transform.forward;
            if (away.sqrMagnitude < 0.0001f) away = -transform.forward;
            shoveVel = Flat(away).normalized * (pullSpeed * sizeTimes);
            slipTarget = new Vector2(0f, -slipBack * 1.3f);
            slipUntil = Time.time + slipSeconds;
            slipping = true;
            slipHit = false;
            ItsPulls++;
            MarkDodged(fist);
        }

        // Gets out (2026-12-16): its feet jump back out of reach (a pull back's, a little more), its head leans back, it
        // steps round to the other side, and it comes straight back in with a counter (told as ever).
        private void Escape()
        {
            var e = Eyes();
            var away = e != null ? Flat(transform.position - e.position) : -transform.forward;
            if (away.sqrMagnitude < 0.0001f) away = -transform.forward;
            shoveVel = Flat(away).normalized * (pullSpeed * 1.2f * sizeTimes);
            slipTarget = new Vector2(0f, -slipBack * 1.3f);
            slipUntil = Time.time + slipSeconds;
            slipping = true;
            // (Its counter comes from here, not at the slip's end.)
            slipHit = true;
            // (Caught between the punches of its own combination: the rest is dropped.)
            if (mode == Mode.Recover)
            {
                StopAttack();
                mode = Mode.Guard;
            }
            Turn(true);
            nextDefenceAt = 0f;
            if (fighting && mode == Mode.Guard)
            {
                quickNext = true;
                nextActionAt = Mathf.Min(Mathf.Max(nextActionAt, Time.time + 0.45f), Time.time + 0.6f);
            }
            Escapes++;
        }

        // It dodged that hand's punch: its own flying fist only grazes it for a moment (see On Landed); two dodges within
        // 3 s may bring a "missed me" taunt.
        private void MarkDodged(Fist fist)
        {
            dodgedBy = fist;
            dodgedUntil = Time.time + grazeWindow;
            if (Time.time - dodgesSince > 3f)
            {
                dodgesSince = Time.time;
                dodgesRun = 0;
            }
            if (++dodgesRun < 2) return;
            dodgesRun = 0;
            if (Random.value < Pick(style.missedMe, round - 1, 0f)) missedMeNext = true;
        }

        // A punch thrown at it from out of its reach (it falls short): it steps in and counters.
        private void Whiffed()
        {
            if (!fighting || mode != Mode.Guard || routine != null || quickNext || Time.time < nextWhiffAt) return;
            nextWhiffAt = Time.time + 1.2f;
            if (Random.value >= Pick(style.counterChance, round - 1, 0f)) return;
            Reads++;
            quickNext = true;
            nextActionAt = Mathf.Min(nextActionAt, Time.time + 0.25f);
        }

        // Its reads of the player: both hands hanging low too long (armed again once a hand comes up), or the guard
        // shield held up too long: its next attack comes at once, made for it (told as ever, in view, in reach).
        private void ReadPlayer(Transform e)
        {
            if (e == null) return;
            float t = Time.time;
            // A fast punch at it is over (the hand slowed) and never came near its head: it fell short, a whiff.
            if (whiffBy != null && WorldVelocity(whiffBy).sqrMagnitude < 1.5f * 1.5f)
            {
                if (whiffClosest > headRadius * scale + 0.25f) Whiffed();
                whiffBy = null;
            }
            if (style.punishGuardDown <= 0f && style.breakTurtle <= 0f) return;
            if (!HandsLow(e))
            {
                handsLowSince = -1f;
                readArmed = true;
            }
            else if (handsLowSince < 0f) handsLowSince = t;
            if (!GuardShield.Up) turtleSince = -1f;
            else if (turtleSince < 0f) turtleSince = t;
            if (!fighting || mode != Mode.Guard || routine != null || quickNext || forcedNext != null || t < nextReadAt) return;
            if (Flat(e.position - HeadPoint).magnitude > Distance + style.stayOut + 0.3f) return;
            if (style.punishGuardDown > 0f && readArmed && handsLowSince >= 0f && t - handsLowSince >= style.punishGuardDown)
            {
                readArmed = false;
                forcedNext = GuardDownCombo;
                nextReadAt = t + 4f;
            }
            else if (style.breakTurtle > 0f && turtleSince >= 0f && t - turtleSince >= style.breakTurtle)
            {
                turtleSince = t;
                bool haymakerOk = round >= style.haymakerFrom && t - lastHaymakerAt >= haymakerEvery;
                forcedNext = haymakerOk ? TurtleCombo : TurtleComboNoHaymaker;
                nextReadAt = t + 6f;
            }
            else return;
            Reads++;
            nextActionAt = Mathf.Min(nextActionAt, t + 0.05f);
        }

        // Both of the player's hands well under the eyes (Read Hands Low).
        private bool HandsLow(Transform e)
        {
            var all = Fist.All;
            int seen = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var fist = all[i];
                if (fist == null || !fist.isActiveAndEnabled) continue;
                seen++;
                if (fist.Knuckles.y - e.position.y > -readHandsLow) return false;
            }
            return seen >= 2;
        }

        // After a block or a clean slip: maybe a quick punch straight back.
        private void MaybeCounter()
        {
            if (!fighting || mode != Mode.Guard || routine != null) return;
            if (Random.value >= Pick(style.counterChance, round - 1, 0f)) return;
            quickNext = true;
            nextActionAt = Mathf.Min(nextActionAt, Time.time + 0.12f);
        }

        // A glove jumps at the player and back: no glow, so not a punch (it keeps them reading the glow).
        private void Feint(Transform e)
        {
            if (Mood == Temper.Passive)
            {
                nextFeintAt = Time.time + 2f;
                return;
            }
            // (A shell held up: it feints sooner, to work it open; 2026-12-16.)
            nextFeintAt = Time.time + Every(style.feintEvery) * (GuardShield.Up ? style.shellFeints : 1f) * FeintTimes;
            if (e == null || Time.time > nextActionAt - 0.4f) return;
            var g = gloves[Random.Range(0, 2)];
            if (g == null || g.free || g.broken) return;
            if (Random.value < style.fakeFeints)
            {
                // A fake wind-up (2026-12-10): a real punch's pull-back and glow, then nothing.
                Fake(g, Random.value < 0.6f ? Move.Jab : Move.Hook);
            }
            else
            {
                var at = e.position - g.pos;
                if (at.sqrMagnitude > 0.0001f) g.vel += at.normalized * 2.2f;
                // Its knuckles turn onto the player as a punch's do (only the glow tells a real one).
                g.aimUntil = Time.time + 0.3f;
                // (Acting: its shoulder fakes it too.)
                twistVel -= g.side * 160f * acting;
            }
            // Its bait: a punch thrown at the feint is dodged for sure and countered.
            if (style.baitSeconds > 0f) baitUntil = Time.time + style.baitSeconds;
            // Feint and go: its other glove follows for real (told as ever).
            var other = Other(g);
            if (other == null || other.broken || Random.value >= Pick(style.feintAndGo, round - 1, 0f)) return;
            FeintGoes++;
            forcedNext = g.side < 0f ? GoAfterLeftFeint : GoAfterRightFeint;
            nextActionAt = Mathf.Min(nextActionAt, Time.time + 0.12f);
        }

        // A fake (2026-12-10): the glove pulls back to a punch's wind-up spot (its glow, its knuckles on the player, its
        // shoulder turning away as for a real one) for its level's Fake Seconds, and springs back to its guard: the
        // pull-back no longer always means a punch.
        private void Fake(Glove g, Move look)
        {
            if (g == null || g.free || g.broken || style.fakeSeconds <= 0f) return;
            g.fakeMove = look;
            g.fakeUntil = Time.time + style.fakeSeconds;
            g.aimUntil = g.fakeUntil;
            twistVel += g.side * 90f * acting;
            Fakes++;
        }

        // ---------- Its punches ----------

        // Its next move: a taunt when it's time, else a combination (one punch is one too): straight back after a block or
        // a slip, from the player's side when its level does side attacks and it's time, else one of its level's.
        private void Act(Transform e)
        {
            if (e == null) return;
            if (Mood == Temper.Passive)
            {
                quickNext = false;
                forcedNext = null;
                nextActionAt = Time.time + 1f;
                return;
            }
            // Out of reach (the player walked off): it just follows.
            if (Flat(e.position - HeadPoint).magnitude > Distance + style.stayOut + 0.6f)
            {
                nextActionAt = Time.time + 0.3f;
                return;
            }
            // Out of the player's view (they turned away): it comes round first, never a punch they can't see.
            if (Mathf.Abs(bearingNow) > 65f)
            {
                quickNext = false;
                forcedNext = null;
                nextActionAt = Time.time + 0.25f;
                return;
            }
            // A busy player (2026-12-16): it waits for their next punch and counters into the gap as the arm comes back.
            if (!quickNext && forcedNext == null && Pick(style.gapCounter, round - 1, 0f) > 0f && PlayerBusy())
            {
                bool justPunched = Time.time - lastFistAt <= 0.15f;
                if (!justPunched && (gapWaitSince < 0f || Time.time - gapWaitSince < GapWait))
                {
                    if (gapWaitSince < 0f) gapWaitSince = Time.time;
                    nextActionAt = Time.time + 0.02f;
                    return;
                }
                gapWaitSince = -1f;
                if (justPunched && Random.value < Pick(style.gapCounter, round - 1, 0f))
                {
                    quickNext = true;
                    GapCounters++;
                }
            }
            else gapWaitSince = -1f;
            bool counter = quickNext;
            // Missed me (it dodged two of the player's punches in a row): a cocky taunt, a free shot.
            if (!counter && missedMeNext)
            {
                missedMeNext = false;
                StartTaunt(tauntSeconds * 0.55f, false);
                return;
            }
            if (!counter && forcedNext == null && Time.time >= nextTauntAt)
            {
                nextTauntAt = Time.time + Every(style.tauntEvery);
                StartTaunt(tauntSeconds, true);
                return;
            }
            // Both gloves broken: no punches (it waits for one to come back).
            if (Broken(gloves[0]) && Broken(gloves[1]))
            {
                quickNext = false;
                forcedNext = null;
                nextActionAt = Time.time + 0.3f;
                return;
            }
            quickNext = false;
            var forced = forcedNext;
            forcedNext = null;
            // (A side attack only with the breath for all of it, or all its breath if it has less: else it waits till
            // after its rest.)
            int sideCost = Mathf.Min(StaminaMax, Mathf.Max(2, Pick(style.sidePunches, round - 1, 4)));
            bool side = !counter && forced == null && Time.time >= nextSideAt && (StaminaMax <= 0 || breath >= sideCost);
            if (side) nextSideAt = Time.time + Every(style.sideEvery);
            var steps = counter ? PickCombo(counters) : forced ?? (side ? Flurry() : PickCombo(combos));
            // Ring smarts (2026-12-16): a counter over the top of the player's punching hand; a combination's big punch
            // at the side whose hand is away from their face.
            if (counter && style.counterOverTop && lastFist != null && Time.time - lastFistAt < 1.5f && steps.Length > 0)
            {
                int want = Vector3.Dot(lastFist.Knuckles - HeadPoint, transform.right) >= 0f ? 1 : -1;
                if (steps[0].hand != want)
                {
                    steps = steps[0].hand == 0 ? (Step[])steps.Clone() : Mirrored(steps);
                    steps[0].hand = want;
                }
                OverTop++;
            }
            else if (!counter && !side && forced == null && Random.value < Pick(style.openSide, round - 1, 0f))
            {
                int open = OpenSide(e);
                int big = open != 0 ? BigPunch(steps) : -1;
                if (big >= 0 && steps[big].hand != 0)
                {
                    if (steps[big].hand != open) steps = Mirrored(steps);
                    OpenSides++;
                }
            }
            // Over-committed (its level's chance; never a counter, a side attack or a read): see Attack and Punch.
            bool over = !counter && !side && forced == null && Random.value < Pick(style.overCommit, round - 1, 0f) &&
                        Biggest(steps) >= 0;
            if (over) OverCommits++;
            if (Teach != null && Teach.slowFirstJab && Punches == 0 && level == Level.Easy)
            {
                steps = SlowJab;
                side = over = false;
            }
            LastCombo = Words(steps);
            pressOn = false;
            routine = StartCoroutine(Attack(steps, counter, side, over));
        }

        // An attack: a dash to the player's side first (a side attack) or a quick step in (its level's), the punches one
        // after the other (each told by its wind-up's glow), then the gap before the next, and a step off to the other
        // side and back out.
        private IEnumerator Attack(Step[] steps, bool counter, bool side, bool over)
        {
            // (Never over before StartCoroutine hands back the routine: Act keeps it, and only a running one is cleared.)
            yield return null;
            var e = Eyes();
            int landedBefore = Landed;
            int stoppedBefore = Blocks + Parries + Catches;
            if (side && e != null)
            {
                SideAttacks++;
                // To the side it's on already (else either), the player's front turned that far: held till it's done.
                var front = Flat(e.forward);
                var at = Flat(transform.position - e.position);
                if (front.sqrMagnitude < 0.01f) front = at;
                front = front.sqrMagnitude > 0.0001f ? front.normalized : transform.forward;
                float on = at.sqrMagnitude > 0.0001f ? Vector3.SignedAngle(front, at, Vector3.up) : 0f;
                float way = Mathf.Abs(on) > 8f ? Mathf.Sign(on) : Random.value < 0.5f ? -1f : 1f;
                // Its near glove first (USER 12-06): from the player's right, right left right left (the glove nearer
                // their front leads, never one at the edge of their view).
                if (way > 0f)
                {
                    for (int i = 0; i < steps.Length; i++) steps[i].hand = -steps[i].hand;
                    LastCombo = Words(steps);
                }
                float leanShift = headHeight * scale * Mathf.Sin(lean * Mathf.Deg2Rad);
                sideOff = Quaternion.AngleAxis(way * style.sideAngle, Vector3.up) * front * (Distance + leanShift);
                sideUntil = Time.time + 12f;
                orbitWant = orbit = way * style.sideAngle;
                orbitVel = 0f;
                dashing = true;
                Play(whooshSounds, transform.position + Vector3.up * (headHeight * 0.5f * scale), volume * 0.6f);
                // (Opened mid-dash: it stops there, in reach.)
                for (float t = 0f; t < 0.7f && fighting && mode == Mode.Guard; t += Time.deltaTime)
                {
                    var eNow = Eyes();
                    if (eNow == null || Flat(SideSpot(eNow) - transform.position).magnitude <= 0.1f) break;
                    yield return null;
                }
                dashing = false;
            }
            else if (over || (style.stepIn > 0f && (!counter || range > 0.1f)))
            {
                // It steps in to punch (a counter too, from out at its range; an over-committed punch lunges farther) and
                // waits till its feet get there (its punch plants them); a head hit as it comes in is a counter.
                // (A bigger man steps that much farther.)
                rangeWant = -(style.stepIn + (over ? Lunge : 0f)) * sizeTimes;
                stepping = true;
                StepIns++;
                float most = counter ? 0.15f : StepMost;
                for (float t = 0f; t < most && fighting && mode == Mode.Guard; t += Time.deltaTime)
                {
                    if (t >= 0.1f && Mathf.Abs(range - rangeWant) < 0.02f && footGap < 0.06f) break;
                    yield return null;
                }
                stepping = false;
            }

            int r = round - 1;
            Glove last = null;
            // Its over-committed punch: the biggest of the combination (the last of the biggest; never a haymaker, which
            // has its own big tell).
            int overAt = over ? Biggest(steps) : -1;
            int thrown = 0;
            // (A list: smelling blood adds punches as it goes, see below.)
            var list = new List<Step>(steps);
            int extra = 0;
            for (int i = 0; i < list.Count; i++)
            {
                // An opening the player made while it stepped in or dashed (a broken guard, body shots) stands; the player
                // turned away from it (past 75 degrees; a side attack, meant to be off their front, past 90): the rest is
                // dropped.
                if (!fighting || mode != Mode.Guard || Mathf.Abs(bearingNow) > (side ? 90f : 75f)) break;
                // (The club's Expert trial: enough of them landed in a row.)
                if (thrown > 0 && Mercy()) break;
                var move = list[i].move;
                int hand = list[i].hand;
                var g = hand < 0 ? gloves[0] : hand > 0 ? gloves[1] : move == Move.Haymaker ? gloves[1] :
                    last != null ? Other(last) : gloves[Random.Range(0, 2)];
                if (g == null || g.t == null) break;
                // (Its broken glove sits it out.)
                if (g.broken) continue;
                bool overThis = i == overAt;
                // (2026-12-10) A snap jab (hardly pulled back, quick), a power hook or swing (see Punch).
                // (A counter's first punch may come hard: its level's Counter Power, 2026-12-16.)
                bool hardCounter = counter && thrown == 0 && Random.value < Pick(style.counterPower, r, 0f);
                bool snap = move == Move.Jab && !overThis && (hardCounter || Random.value < Pick(style.snapChance, r, 0f));
                bool power = !overThis && (move == Move.Hook || move == Move.Swing) &&
                             (hardCounter || Random.value < Pick(style.powerChance, r, 0f));
                float w = move == Move.Haymaker ? style.haymakerWindUp : Pick(style.windUp, r, 0.6f) + Slower(move);
                // (A haymaker always has its full tell: it can only be dodged.)
                if (thrown > 0) w *= move == Move.Haymaker ? 1f : style.followWindUp;
                else if (counter) w *= 0.5f;
                // A rhythm break holds its glow a little longer; an over-committed one winds up longer (both still told).
                w += list[i].hold + (overThis ? style.overWindUp : 0f);
                // No steady beat (its level's Rhythm Jitter; never a haymaker's tell).
                if (style.rhythmJitter > 0f && move != Move.Haymaker) w *= 1f + Random.Range(-style.rhythmJitter, style.rhythmJitter);
                // A fake first (its level's Fake Chance): its other glove pulls back as if to punch, then this one goes,
                // quicker (the fake took its tell's time).
                var faker = Other(g);
                if (move != Move.Haymaker && !overThis && faker != null && faker.t != null && !faker.broken && !faker.free &&
                    Random.value < Pick(style.fakeChance, r, 0f))
                {
                    Fake(faker, Random.value < 0.5f ? Move.Jab : Move.Hook);
                    float fakeEnds = Time.time + style.fakeSeconds * 0.85f;
                    while (Time.time < fakeEnds && fighting && mode == Mode.Guard) yield return null;
                    faker.fakeUntil = 0f;
                    if (!fighting || mode != Mode.Guard) break;
                    w *= style.followWindUp;
                }
                // (Driven from here, so stopping the attack stops the punch too.)
                int landedBeforePunch = Landed;
                moreToCome = i < list.Count - 1;
                var punch = snap
                    ? Punch(move, g, Mathf.Max(ShortestSnap, style.snapWindUp * quick), false, true)
                    : Punch(move, g, Mathf.Max(thrown > 0 ? ShortestFollow : ShortestWindUp, w * quick), overThis, false, power);
                while (punch.MoveNext()) yield return punch.Current;
                thrown++;
                if (mode != Mode.Guard) break;
                last = g;
                // It smells blood (2026-12-16): that one landed, so one more comes straight after it from the other
                // glove (a hook or a jab, told as ever), at most Blood Most more an attack.
                if (Landed > landedBeforePunch && extra < style.bloodMost && move != Move.Haymaker &&
                    Random.value < Pick(style.smellBlood, r, 0f))
                {
                    extra++;
                    SmellBlood++;
                    list.Insert(i + 1, new Step { move = Random.value < 0.55f ? Move.Hook : Move.Jab, hand = g.side < 0f ? 1 : -1 });
                    if (overAt > i) overAt++;
                }
            }
            // Its glove on that side broken, nothing thrown: one jab with the good one.
            if (thrown == 0 && fighting && mode == Mode.Guard && Mathf.Abs(bearingNow) <= 75f)
            {
                var good = !Broken(gloves[0]) ? gloves[0] : !Broken(gloves[1]) ? gloves[1] : null;
                if (good != null && good.t != null)
                {
                    float w = Pick(style.windUp, r, 0.6f) * (counter ? 0.5f : 1f);
                    var punch = Punch(Move.Jab, good, Mathf.Max(ShortestWindUp, w * quick), false);
                    while (punch.MoveNext()) yield return punch.Current;
                    thrown++;
                }
            }
            EndAttack();
            routine = null;
            if (mode == Mode.Guard)
            {
                bool pressed = pressOn;
                pressOn = false;
                // A side flurry mostly stopped (two or more blocked, parried or caught): smothered, open a moment.
                if (side && Blocks + Parries + Catches - stoppedBefore >= 2)
                {
                    Smothered++;
                    Open(0.7f, false);
                    yield break;
                }
                var between = Pick(style.gap, r, new Vector2(1f, 2f));
                // Broke the player's guard: it presses on at once.
                float wait = pressed ? 0.35f : Random.Range(between.x, Mathf.Max(between.x, between.y)) * quick * WaitTimes;
                if (Mood == Temper.Defensive) wait *= 2f;
                else if (Mood == Temper.Aggressive) wait *= 0.6f;
                nextActionAt = Mathf.Max(nextActionAt, Time.time + wait);
                // Off the line after punching: it steps round to the other side.
                if (style.pivot) Turn(true);
                // Its mistakes after a combination of its own (not a counter, not as it presses on): cocky after landing
                // one, else maybe tired arms.
                if (!counter && !pressed)
                {
                    if (Landed > landedBefore && Random.value < style.tauntOnHit) StartTaunt(tauntSeconds * 0.7f, false);
                    else if (thrown >= style.dropFrom && Random.value < Pick(style.dropChance, r, 0f)) DropGuard();
                }
            }
        }

        // The biggest punch of a combination (the last of the biggest), never a haymaker: -1 for none.
        private static int Biggest(Step[] steps)
        {
            int at = -1, most = 0;
            for (int i = 0; i < steps.Length; i++)
            {
                int size = steps[i].move switch
                {
                    Move.Swing => 3,
                    Move.Hook => 2,
                    Move.Uppercut => 2,
                    Move.Jab => 1,
                    _ => 0,
                };
                if (size <= 0 || size < most) continue;
                most = size;
                at = i;
            }
            return at;
        }

        // The first big punch of a combination (a hook, a swing, an uppercut; not a haymaker): -1 for none.
        private static int BigPunch(Step[] steps)
        {
            for (int i = 0; i < steps.Length; i++)
                if (steps[i].move is Move.Hook or Move.Swing or Move.Uppercut) return i;
            return -1;
        }

        // A combination the other way round (its left glove's punches thrown by its right): a copy.
        private static Step[] Mirrored(Step[] steps)
        {
            var copy = (Step[])steps.Clone();
            for (int i = 0; i < copy.Length; i++) copy[i].hand = -copy[i].hand;
            return copy;
        }

        // The player's open side (2026-12-16): of their two hands, one at their face (within Open Hand Far of the eyes,
        // no lower than Read Hands Low) and one away from it: its glove on the open hand's side (-1 left, 1 right; 0 =
        // both up, both away, or a hand unseen).
        private int OpenSide(Transform e)
        {
            if (e == null) return 0;
            var all = Fist.All;
            Fist away = null;
            int seen = 0, up = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var fist = all[i];
                if (fist == null || !fist.isActiveAndEnabled) continue;
                seen++;
                var d = fist.Knuckles - e.position;
                if (d.y > -readHandsLow && d.y < 0.2f && Flat(d).magnitude < OpenHandFar) up++;
                else away = fist;
            }
            if (seen != 2 || up != 1 || away == null) return 0;
            return Vector3.Dot(away.Knuckles - HeadPoint, transform.right) >= 0f ? 1 : -1;
        }

        // A punch of the player's at it (seen coming, or landed; one a hand within 0.4 s): its habit memory.
        private void Remember(Fist fist)
        {
            if (fist == null) return;
            if (habitAt.TryGetValue(fist, out var at) && Time.time - at < 0.4f) return;
            habitAt[fist] = Time.time;
            lastFist = fist;
            lastFistAt = Time.time;
            habit.Add(fist);
            if (habit.Count > HabitMemory) habit.RemoveAt(0);
            punchTimes.Add(Time.time);
            while (punchTimes.Count > 0 && Time.time - punchTimes[0] > 2f) punchTimes.RemoveAt(0);
        }

        // The player is busy: 3 or more punches at it within the last 2 s.
        private bool PlayerBusy()
        {
            while (punchTimes.Count > 0 && Time.time - punchTimes[0] > 2f) punchTimes.RemoveAt(0);
            return punchTimes.Count >= 3;
        }

        // That hand's share of the player's last punches at it (a half till it has seen 4).
        private float HabitShare(Fist fist)
        {
            if (habit.Count < 4) return 0.5f;
            int n = 0;
            foreach (var f in habit) if (f == fist) n++;
            return n / (float)habit.Count;
        }

        // An attack over (or stopped): no side spot (its side angle back within its circle), back out to its level's
        // range.
        private void EndAttack()
        {
            sideUntil = 0f;
            dashing = false;
            stepping = false;
            overPunch = false;
            if (style != null)
            {
                float most = Mathf.Max(0f, style.circle);
                orbitWant = Mathf.Clamp(orbitWant, -most, most);
            }
            rangeWant = style != null && fighting ? style.stayOut * sizeTimes : 0f;
        }

        // One of its combinations (or counters) for this round: none longer than Longest Combo, no haymaker before
        // Haymaker From or within Haymaker Every of the last one.
        private Step[] PickCombo(Step[][] list)
        {
            int most = Mathf.Max(1, Pick(style.longestCombo, round - 1, 1));
            bool haymakerOk = round >= style.haymakerFrom && Time.time - lastHaymakerAt >= haymakerEvery;
            var ok = new List<Step[]>();
            foreach (var c in list)
            {
                if (c.Length > most) continue;
                if (!haymakerOk && Array.Exists(c, s => s.move == Move.Haymaker)) continue;
                ok.Add(c);
            }
            if (ok.Count > 0) return ok[Random.Range(0, ok.Count)];
            // None fits: the start of one, its haymakers jabs.
            var any = list[Random.Range(0, list.Length)];
            var cut = new Step[Mathf.Min(most, any.Length)];
            for (int i = 0; i < cut.Length; i++)
                cut[i] = any[i].move == Move.Haymaker && !haymakerOk ? new Step { move = Move.Jab, hand = any[i].hand } : any[i];
            return cut;
        }

        // From the player's side: left, right, left, right ... (as many as the round says; from their right side it starts
        // with its right glove, see Attack).
        private Step[] Flurry()
        {
            int n = Mathf.Max(2, Pick(style.sidePunches, round - 1, 4));
            var steps = new Step[n];
            for (int i = 0; i < n; i++) steps[i] = new Step { move = Move.Jab, hand = i % 2 == 0 ? -1 : 1 };
            return steps;
        }

        // Bigger punches take longer to wind up (their tell is longer too).
        private static float Slower(Move move) => move switch
        {
            Move.Hook => 0.15f,
            Move.Swing => 0.2f,
            Move.Uppercut => 0.1f,
            _ => 0f,
        };

        // "LJ LJ RS LH" -> its punches (see Style.combos): hand L or R (or none), then J H S U or Y.
        private static Step[][] Read(string[] lines)
        {
            var made = new List<Step[]>();
            if (lines != null)
            {
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var steps = new List<Step>();
                    // (A "." holds the next punch's glow a little longer: a break in its rhythm.)
                    float hold = 0f;
                    foreach (var word in line.ToUpperInvariant().Split(new[] { ' ', ',', '-', '+', '/' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var w = word;
                        if (w == ".")
                        {
                            hold += RhythmHold;
                            continue;
                        }
                        int hand = 0;
                        if (w.Length > 1 && (w[0] == 'L' || w[0] == 'R'))
                        {
                            hand = w[0] == 'L' ? -1 : 1;
                            w = w.Substring(1);
                        }
                        Move move;
                        switch (w)
                        {
                            case "J": move = Move.Jab; break;
                            case "H": move = Move.Hook; break;
                            case "S": move = Move.Swing; break;
                            case "U": move = Move.Uppercut; break;
                            case "Y": move = Move.Haymaker; break;
                            default: continue;
                        }
                        steps.Add(new Step { move = move, hand = hand, hold = hold });
                        hold = 0f;
                    }
                    if (steps.Count > 0) made.Add(steps.ToArray());
                }
            }
            if (made.Count == 0) made.Add(new[] { new Step { move = Move.Jab } });
            return made.ToArray();
        }

        // Its punches written back ("LJ RJ LH").
        private static string Words(Step[] steps)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var s in steps)
            {
                if (sb.Length > 0) sb.Append(' ');
                if (s.hold > 0f) sb.Append(". ");
                if (s.hand != 0) sb.Append(s.hand < 0 ? 'L' : 'R');
                sb.Append(s.move switch
                {
                    Move.Hook => 'H',
                    Move.Swing => 'S',
                    Move.Uppercut => 'U',
                    Move.Haymaker => 'Y',
                    _ => 'J',
                });
            }
            return sb.ToString();
        }

        // Seconds until the next one, random between (none: never).
        private static float Every(Vector2 between) =>
            between.y <= 0f ? float.PositiveInfinity : Random.Range(Mathf.Max(0f, between.x), Mathf.Max(between.x, between.y));

        // One punch: the wind-up (the tell), the throw at the face, what came of it, the glove back on its spring.
        private IEnumerator Punch(Move move, Glove g, float wind, bool over, bool snap = false, bool power = false)
        {
            // (Its very first one on Easy: slow, to show what a guard is for.)
            if (Teach != null && Teach.slowFirstJab && Punches == 0 && level == Level.Easy) wind *= Teach.slowTimes;
            attacking = g;
            overPunch = over;
            powerPunch = power;
            if (snap) SnapJabs++;
            if (power)
            {
                PowerPunches++;
                // Its shoulders turn away as it loads up (and into the punch as it throws, below).
                twistVel += g.side * 140f * acting;
            }
            CurrentMove = move;
            g.free = true;
            g.blockUntil = 0f;
            g.lastPos = g.pos;
            punchStopped = false;
            caughtMet = false;
            mode = Mode.WindUp;
            ThrowAt = Time.time + wind;
            Punches++;
            StageLog.Count("his punches");
            if (move == Move.Haymaker) lastHaymakerAt = Time.time;
            // (A haymaker or an over-committed punch: it laughs as it pulls back, mad for it.)
            if (move == Move.Haymaker || over) Play(laughSounds, HeadPoint, volume);
            var from = g.pos;
            // Its reach: as far as the eyes are from its planted feet now (a step back out of it as it winds up: short).
            var e0 = Eyes();
            float reach = e0 != null ? Flat(e0.position - transform.position).magnitude + 0.05f : float.PositiveInfinity;
            // Aimed late in the wind-up: a slip started on the tell takes the head out of it.
            bool locked = false;
            var lockAt = Vector3.zero;
            // (Punched away as it winds up: it's off, see On Landed.)
            for (float t = 0f; t < wind && !punchStopped; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / wind);
                if (!locked && k >= 0.6f && Eyes() != null)
                {
                    lockAt = AimPoint(move, Eyes());
                    locked = true;
                }
                var back = WindUpPoint(move, g, over ? 1.25f : power ? 1.2f : 1f);
                // (A snap jab hardly pulls back: a third of the way.)
                if (snap) back = Vector3.Lerp(from, back, SnapPull);
                g.pos = Vector3.Lerp(from, back, Smooth(Mathf.Min(1f, k * 1.7f)));
                if (power) g.size = Mathf.Lerp(1f, PowerGloveSize, k);
                if (move == Move.Haymaker)
                {
                    g.pos += Random.insideUnitSphere * (0.012f * k * scale);
                    g.size = Mathf.Lerp(1f, haymakerGloveSize, k);
                }
                // (The club's Expert trial: this one comes whatever hits him, so it glows more.)
                g.glow = k * k * (move == Move.Haymaker ? 1.5f : over || ComesThrough ? 1.3f : 1f);
                yield return null;
            }

            // The throw: at where the face was late in the wind-up, following the head only a little, no farther than its
            // reach; it stops just short of the eyes (or on the player's gloves, into a guard that will take it).
            var e = Eyes();
            var impact = locked ? lockAt : e != null ? AimPoint(move, e) : HeadPoint + transform.forward * Distance;
            // Stepped back out of its reach as it wound up: it falls short (a miss, it's open, once that's past Dodge
            // Distance plus Follow; a smaller step still gets hit).
            var flat = Flat(impact - transform.position);
            if (flat.magnitude > reach) impact -= flat.normalized * (flat.magnitude - reach);
            mode = Mode.Throw;
            var start = g.pos;
            var side = transform.right * g.side * (power ? PowerArc : 1f);
            if (!punchStopped) Play(whooshSounds, start, volume * (power ? 1f : 0.8f));
            // (A power punch: its shoulders turn into it.)
            if (power && !punchStopped) twistVel -= g.side * 320f * acting;
            float flight = Mathf.Max(0.05f, style.travelTimes * move switch
            {
                Move.Hook => travel.y,
                Move.Uppercut => travel.z,
                Move.Haymaker => travel.w,
                Move.Swing => swingTravel,
                _ => travel.x,
            }) * (snap ? style.snapTravel : 1f);
            // Into a guard that will take it: the shield up, a new one made as it flies (a young pose, not one broken and
            // waiting for the fists to come down), or raised in time to parry. It stops on the player's gloves, not at the
            // eyes. (Thrown at a guard, it's looked at again as it flies: see below.)
            var shieldSettings = GuardShieldSettings.Instance;
            float age = Time.time - poseSince, hold = shieldSettings != null ? shieldSettings.HoldSeconds : 0f;
            bool guarded = Posed() && (GuardShield.Up || (move != Move.Haymaker && age + flight <= parryWindow) ||
                                       (age < hold && age + flight >= hold + 0.03f));
            float short1 = gloveRadius * scale * g.size + (guarded ? 0.3f : 0.04f);
            bool atGuard = guarded;
            var aim = impact;
            var dir = transform.forward;
            // It ends level with the eyes along its line (no more than 10 cm past its aim): a head leaning in never ends
            // up inside it, one stepping back sees it reach after them a little.
            float depth = 0f;
            for (float t = 0f; t < flight; t += Time.deltaTime)
            {
                if (punchStopped) break;
                // (Thrown at a guard: dropped before its shield came and too late to parry, the glove goes on to the face;
                // put back in time to parry, it stops on it again. Eased, so the end never jumps.)
                if (atGuard)
                {
                    bool parry = move != Move.Haymaker && Time.time + flight - t + Time.deltaTime - poseSince <= parryWindow;
                    bool posedNow = Posed();
                    if (guarded && !GuardShield.Up && !posedNow && !parry) guarded = false;
                    else if (!guarded && parry && posedNow) guarded = true;
                    short1 = Mathf.MoveTowards(short1, gloveRadius * scale * g.size + (guarded ? 0.3f : 0.04f), 5f * Time.deltaTime);
                }
                e = Eyes();
                if (e != null) aim = Vector3.MoveTowards(impact, AimPoint(move, e), follow);
                var way = aim - start;
                dir = way.sqrMagnitude > 0.0001f ? way.normalized : transform.forward;
                if (e != null) depth = Mathf.Min(Vector3.Dot(AimPoint(move, e) - aim, dir), 0.1f);
                g.pos = PathPoint(move, start, aim + dir * (depth - short1), side, Mathf.Clamp01(t / flight));
                g.glow = Mathf.Max(g.glow, 1f);
                yield return null;
            }

            Outcome outcome;
            if (punchStopped)
            {
                // The player punched its glove away in the air.
                outcome = Outcome.Caught;
            }
            else
            {
                g.pos = aim + dir * (depth - short1);
                // (A catch is judged on the punch's last 30 cm to the face, wherever the glove stopped.)
                outcome = Resolve(move, aim, dir, aim + dir * (depth - (gloveRadius * scale * g.size + 0.04f)), guarded);
            }
            // Its own speed at the end, for the glove's spring to carry on from.
            var going = dir * ((aim - start).magnitude / flight);
            g.free = false;
            attacking = null;
            // (Its openings after this punch: how long, with stars, spun round.)
            float openFor = 0f;
            bool stars = false, spun = false;
            switch (outcome)
            {
                case Outcome.Hit:
                    Landed++;
                    // (It landed, as Resolve judged it: the glove finishes level with the face along its line, wherever its
                    // aim fell a little short; a last reach of 12 cm at most, never sideways across the face.)
                    var hitEyes = Eyes();
                    if (hitEyes != null)
                    {
                        var reachTo = AimPoint(move, hitEyes) - dir * (gloveRadius * scale * g.size + 0.04f) - g.pos;
                        g.pos += dir * Mathf.Clamp(Vector3.Dot(reachTo, dir), 0f, 0.12f);
                    }
                    Score(-(move == Move.Haymaker ? haymakerCost : hitCost + (power ? 1 : 0)), "hit");
                    // A small jolt (a bug's bite), a haymaker or a power punch more; never cutting a stronger shake short.
                    ViewShake.Send(move == Move.Haymaker || power ? ViewShake.Med : ViewShake.Small);
                    // The player's view flinches away from it (2026-12-10).
                    if (playerFlinch > 0f)
                    {
                        float f = playerFlinch * (power ? 1.5f : 1f);
                        var (tiltBy, turnBy, knockBy) = move switch
                        {
                            Move.Hook => (3f, 4f, 0.025f),
                            Move.Swing => (3f, 5f, 0.03f),
                            Move.Uppercut => (4f, 1f, 0.025f),
                            Move.Haymaker => (6f, 2f, 0.05f),
                            _ => (2.5f, 0.5f, 0.02f),
                        };
                        ViewFlinch.Hit(dir, tiltBy * f, turnBy * f, knockBy * f);
                    }
                    // Goo and a laugh once a run of landed punches (still laughing: the same run), and every haymaker's
                    // goo: the player can see its next glove coming.
                    bool newRun = Time.time >= laughUntil;
                    if (splatMaterial != null && (move == Move.Haymaker || newRun)) PaintOnView.Splat(splatMaterial, splatColour);
                    Play(landSounds, aim, volume);
                    // (No laugh as its last breath goes: it slumps, winded, below.)
                    bool lastBreath = StaminaMax > 0 && fighting && !winded && breath <= 1.01f;
                    if (newRun && !lastBreath) Play(laughSounds, HeadPoint, volume * 0.9f);
                    laughUntil = Time.time + laughFaceSeconds;
                    g.vel = -dir * 1.2f;
                    break;
                case Outcome.Blocked:
                    Blocks++;
                    Play(gloveSounds, g.pos, volume);
                    // Bounced off the guard.
                    g.vel = -dir * 2.6f;
                    g.spinVel += Random.onUnitSphere * 300f;
                    if (!GuardShield.Up)
                    {
                        // Broke the guard: it presses on (its next attack comes at once, see Attack).
                        ShieldsBroken++;
                        pressOn = true;
                    }
                    else if (style.blockedOpen > 0f)
                    {
                        // The guard held: it bounces off, open a moment (its level's Blocked Open).
                        Bounces++;
                        openFor = style.blockedOpen;
                    }
                    break;
                case Outcome.Parried:
                case Outcome.Caught:
                    if (outcome == Outcome.Parried) Parries++;
                    else Catches++;
                    Play(gloveSounds, g.pos, volume);
                    g.vel = -dir * 3.2f + Random.insideUnitSphere * 0.8f;
                    g.spinVel += Random.onUnitSphere * 400f;
                    if (punchStopped) KnockGlove(g, stopDir, g.pos, stopStrength);
                    // A parry, its glove punched away, or a hand that met it opens it; a hand only held in the way just
                    // stops it (its combination goes on).
                    if (outcome == Outcome.Parried || punchStopped || caughtMet)
                        openFor = outcome == Outcome.Parried ? openSeconds.y : openSeconds.z;
                    if (outcome == Outcome.Parried && Teach != null && Teach.counterCue)
                    {
                        // Parried: a sharp sound and a spark on its glove, and its face jumps (scared while it's open).
                        Play(Teach.parrySound, g.pos, Teach.parryVolume);
                        EffectPool.Play(Teach.sparkEffect, g.pos, Teach.sparkSize * scale);
                        if (headJiggle != null) headJiggle.Hit(1f);
                    }
                    break;
                case Outcome.Dodged:
                    Dodges++;
                    bool big = move == Move.Haymaker;
                    // A wild swing (or an over-committed hook) that met nothing spins it round, dizzy.
                    spun = !big && style.missSpin && (move == Move.Swing || (over && move == Move.Hook));
                    // Nothing there: it carries on past, off balance (farther when it's careless), and springs back.
                    g.vel = going * (style.missOpenTimes > 1f || over ? 0.9f : 0.6f);
                    openFor = (big ? openSeconds.w : openSeconds.x) * style.missOpenTimes;
                    stars = big || spun;
                    if (stars) Play(fallSounds, HeadPoint, volume * 0.5f);
                    break;
            }
            // Stopped by the player's glove: that hand buzzes (2026-12-10).
            if (outcome == Outcome.Blocked || outcome == Outcome.Parried || outcome == Outcome.Caught) BlockBuzz(g.pos, move, outcome);
            // Over-committed and it didn't land: it stumbles on past its punch, open longer.
            bool stumbled = over && outcome != Outcome.Hit;
            if (stumbled) openFor = Mathf.Max(openFor, outcome == Outcome.Dodged ? style.stumbleSeconds : style.stumbleSeconds * 0.8f);
            openFor = outcome == Outcome.Parried ? openFor * ParryTimes : OpenAfter(openFor, stumbled || spun || move == Move.Haymaker);
            if (openFor > 0f)
            {
                Open(openFor, stars);
                if (outcome == Outcome.Parried) parryOpenUntil = modeUntil;
                if (spun) Spin(-g.side);
                else if (stumbled)
                {
                    Stumbles++;
                    stumbleUntil = modeUntil;
                    pressOn = false;
                }
            }
            RecoveryBegins(outcome);
            overPunch = false;
            // Each punch costs it one of its stamina, a dodged one two (missing tires it), an over-committed miss one more.
            Tire((outcome == Outcome.Dodged ? 2f : 1f) + (stumbled ? 1f : 0f));
            LastPower = power;
            PunchEnded?.Invoke(move, outcome);
            powerPunch = false;
            if (mode == Mode.Throw)
            {
                mode = Mode.Recover;
                yield return new WaitForSeconds(style.recover);
                if (mode == Mode.Recover) mode = fighting ? Mode.Guard : Mode.Waiting;
            }
        }

        // A punch the player stopped with a glove (blocked, parried, caught; user 2026-12-10: "if Player successfully block
        // punches with glove, send buzz to that glove"): the hand whose fist is nearest where it stopped buzzes, more for
        // bigger punches. (A guard block stops the glove about 30 cm before the face, a catch at the hand.)
        private void BlockBuzz(Vector3 at, Move move, Outcome outcome)
        {
            if (blockBuzz <= 0f) return;
            Fist best = null;
            float bestDistance = float.MaxValue;
            foreach (var fist in Fist.All)
            {
                if (fist == null || !fist.isActiveAndEnabled) continue;
                float d = (fist.Knuckles - at).magnitude;
                if (d >= bestDistance) continue;
                best = fist;
                bestDistance = d;
            }
            if (best == null) return;
            float strength = outcome == Outcome.Parried ? 0.8f : move switch
            {
                Move.Haymaker => 1f,
                Move.Jab => 0.5f,
                _ => 0.65f,
            };
            if (powerPunch) strength += 0.2f;
            best.BlockBuzz(Mathf.Min(1f, strength * blockBuzz), move == Move.Haymaker ? 0.15f : 0.08f);
            BlockBuzzes++;
            LastBlockBuzz = best.name + " " + Mathf.Min(1f, strength * blockBuzz).ToString("0.00") + (best.CanBuzz ? "" : " (no controller)");
        }

        // The player's defence as the punch lands: the guard shield (or a parry), one hand in the way, the head gone.
        // 'guarded': it flew at a guard that would take it and stopped on it (see Punch).
        private Outcome Resolve(Move move, Vector3 impact, Vector3 dir, Vector3 stop, bool guarded)
        {
            // The skilful answers first, shield or not: the guard raised just in time (a parry), the head out of the way
            // (a dodge: off the punch's line, or back along it; never stepping straight in along it), one hand alone in its way (a
            // catch). A haymaker can't be parried or caught: dodge it.
            bool posed = Posed();
            // (The guard the glove stopped on still counts, dropped as it flew.)
            bool guard = posed || guarded;
            if (move != Move.Haymaker && guard && Time.time - poseSince <= parryWindow) return Outcome.Parried;
            var e = Eyes();
            if (e == null) return Outcome.Dodged;
            var off = e.position - impact;
            if (Vector3.ProjectOnPlane(off, dir).magnitude > dodgeDistance || Vector3.Dot(off, dir) > dodgeDistance) return Outcome.Dodged;
            if (move != Move.Haymaker && !posed && Caught(stop, dir, out caughtMet)) return Outcome.Caught;
            // Else the guard shield takes it while the guard is up (a haymaker smashes it), or it lands.
            if (GuardShield.Up && guard)
            {
                GuardShield.Absorb(move switch
                {
                    Move.Hook => shieldCost.y,
                    Move.Uppercut => shieldCost.z,
                    Move.Haymaker => shieldCost.w,
                    Move.Swing => swingShieldCost,
                    _ => shieldCost.x,
                } * (powerPunch ? powerShield : 1f));
                return Outcome.Blocked;
            }
            return Outcome.Hit;
        }

        // A hand in the punch's last 30 cm stops it; 'met': one of them was moving (1 m/s or more), meeting the glove.
        private bool Caught(Vector3 stop, Vector3 dir, out bool met)
        {
            met = false;
            bool caught = false;
            var from = stop - dir * 0.3f;
            foreach (var fist in Fist.All)
            {
                if (fist == null || !fist.isActiveAndEnabled) continue;
                if (DistanceToSegment(fist.Knuckles, from, stop) > catchRadius) continue;
                caught = true;
                met |= WorldVelocity(fist).sqrMagnitude >= 1f;
            }
            return caught;
        }

        // Both fists up in front of the face, as the guard shield takes it (GuardShield's pose).
        private bool Posed()
        {
            var e = Eyes();
            if (e == null) return false;
            var settings = GuardShieldSettings.Instance;
            if (settings == null) return false;
            int up = 0;
            foreach (var fist in Fist.All)
            {
                if (fist == null || !fist.isActiveAndEnabled || !fist.IsMadeFist) continue;
                var d = fist.Knuckles - e.position;
                float ahead = Vector3.Dot(d, e.forward);
                float side = Vector3.Dot(d, e.right);
                float height = Vector3.Dot(d, e.up);
                if (ahead < settings.Ahead.x || ahead > settings.Ahead.y || Mathf.Abs(side) > settings.Side ||
                    height < -settings.Height.x || height > settings.Height.y) return false;
                up++;
            }
            return up >= 2;
        }

        // When both fists came up in front of the face (for the parry).
        private void TrackPose()
        {
            bool posed = Posed();
            if (posed && !wasPosed) poseSince = Time.time;
            wasPosed = posed;
        }

        // Open for a counter: gloves down, rocking (with stars for a missed haymaker).
        private void Open(float seconds, bool withStars)
        {
            mode = Mode.Open;
            modeUntil = Time.time + seconds;
            nextActionAt = modeUntil + AfterOpen;
            foreach (var g in gloves) if (g != null) g.blockUntil = 0f;
            if (!withStars) return;
            ShowStars(seconds);
            dizzyUntil = modeUntil;
        }

        // Its stamina: a punch's (or a body shot's) cost. Run out, it's winded: the rest of its combination is dropped (a
        // punch in the air lands first), and it stands with its gloves down, getting its breath back for its Breath
        // Seconds (a head hit there is a plain hit, not a counter, once any opening it was already in is over: a dodge,
        // a parry or a catch that opens it and empties it keeps its counters); then its guard comes up and it goes again.
        private void Tire(float cost)
        {
            if (StaminaMax <= 0 || winded || !fighting || mode == Mode.Down || mode == Mode.Gone) return;
            breath = Mathf.Max(0f, breath - cost);
            if (breath > 0.01f || (mode == Mode.Throw && attacking != null)) return;
            winded = true;
            TimesWinded++;
            counterUntil = IsOpen ? modeUntil : 0f;
            if (mode == Mode.WindUp) StopAttack();
            mode = Mode.LowGuard;
            modeUntil = Mathf.Max(modeUntil, Time.time + style.breathSeconds);
            nextActionAt = modeUntil + 0.3f;
            // (No taunt straight after it: it's tired.)
            nextTauntAt = Mathf.Max(nextTauntAt, modeUntil + style.breathSeconds);
            quickNext = false;
            forcedNext = null;
            missedMeNext = false;
            laughUntil = 0f;
            foreach (var g in gloves) if (g != null) g.blockUntil = 0f;
        }

        private void StopAttack()
        {
            if (routine != null && mode != Mode.Down) StopCoroutine(routine);
            if (mode != Mode.Down) routine = null;
            if (attacking != null) attacking.free = false;
            attacking = null;
            EndAttack();
        }

        // ---------- The player's punches ----------

        // A held weapon (a frying pan, a bat) swung into it knocks it about like a punch, but wins nothing (see On Landed).
        // The fists' own punches come through Fist.Landed.
        private void OnCollisionEnter(Collision c)
        {
            var rb = c.rigidbody;
            if (rb == null || c.contactCount == 0 || Fist.IsFistBall(rb)) return;
            if (!rb.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(out var grab) || !grab.isSelected) return;
            float speed = c.relativeVelocity.magnitude;
            if (speed < SoftestPunch) return;
            // One swing knocks it once (a bat touching two pumpkins, or bouncing off one).
            if (weaponAt.TryGetValue(rb, out var was) && Time.time - was < 0.12f) return;
            weaponAt[rb] = Time.time;
            OnLanded(new Fist.PunchLanded { Hit = c.GetContact(0).thisCollider, Speed = speed });
        }

        private void OnLanded(Fist.PunchLanded p)
        {
            if (p.Hit == null || !parts.TryGetValue(p.Hit, out var hit)) return;
            Touched++;
            if (building || mode == Mode.Down || mode == Mode.Gone) return;
            // One punch counts once per hand (a fist can touch two pumpkins, or bounce off one); a shoulder it clips on the
            // way passes it on (a hook brushing the shoulder still lands on the jaw). The same stroke never counts again,
            // however long it is (a push leant in); a fist with no stroke is the end of its last punch still moving (the
            // glove arriving behind its flying fist as the player steps in): not a new one for a moment.
            if (p.By != null)
            {
                if (lastBy.TryGetValue(p.By, out var last) &&
                    ((p.Stroke != 0 && p.Stroke == last.stroke) || Time.time - last.at < (p.Stroke == 0 ? 0.35f : 0.12f)))
                    return;
                if (hit.shoulder == null) lastBy[p.By] = (p.Stroke, Time.time);
            }
            var at = p.Hit.ClosestPoint(p.By != null ? p.By.Knuckles : p.Hit.bounds.center);
            var direction = PunchDirection(p, at);
            float s = Mathf.InverseLerp(SoftestPunch, HardestPunch, p.Speed);
            var by = p.By != null ? p.By.gameObject : null;
            // Its punches and its defence only count between the bells, and only the player's fists' (a held weapon knocks
            // it about but wins nothing); it takes the punches always.
            bool scoring = fighting && mode != Mode.Waiting && p.By != null;
            // (Every punch of theirs that lands on it goes in its habit memory too: 2026-12-16.)
            if (scoring && hit.shoulder == null) Remember(p.By);
            switch (hit.part)
            {
                case Part.Glove:
                {
                    var g = hit.glove;
                    Play(gloveSounds, at, volume * Mathf.Lerp(0.35f, 1f, s));
                    // A fist's real punch (about 3.4 m/s on) on the glove winding up, or any on it in the air, stops it (a
                    // haymaker keeps coming: dodge it).
                    if (g != null && g.free && g == attacking && p.By != null && CurrentMove != Move.Haymaker &&
                        (mode == Mode.Throw || (mode == Mode.WindUp && s >= 0.3f)))
                    {
                        // Punched its punch away: stopped (a catch), knocked off the way the player hit.
                        punchStopped = true;
                        stopDir = direction;
                        stopStrength = s;
                        return;
                    }
                    KnockGlove(g, direction, at, s);
                    if (!scoring) return;
                    GloveHits++;
                    bool blocking = g != null && Time.time < g.blockUntil;
                    if (GuardMax > 0f)
                    {
                        // Its guard health (Hard, the Expert): a punch on a glove that guards wears it down (a flying fist
                        // less); at 0 that glove breaks (Break Guard). It replaces the one-punch guard break.
                        bool guarding = g != null && !g.free && !g.broken &&
                                        (blocking || mode == Mode.Guard || mode == Mode.Recover || mode == Mode.WindUp || mode == Mode.Throw);
                        bool broke = guarding && HitGuard(g, s, direction, p.Flying);
                        if (blocking && !broke) AfterBlock(at);
                        Aimed(at);
                        return;
                    }
                    if (blocking) AfterBlock(at);
                    Aimed(at);
                    // (A flying fist never knocks its guard apart.)
                    if (!p.Flying && p.Speed >= guardBreakSpeed && (mode == Mode.Guard || mode == Mode.Recover) && g != null && !g.free)
                    {
                        // Knocked its guard apart: both gloves fly out, an opening.
                        GuardBreaks++;
                        var other = Other(g);
                        if (other != null && !other.free)
                        {
                            var apart = other.pos - g.pos;
                            other.vel += (apart.sqrMagnitude > 0.0001f ? apart.normalized : transform.right * other.side) * 2f;
                        }
                        Open(guardBreakSeconds, false);
                    }
                    return;
                }
                case Part.Head:
                {
                    // A dodged punch's own flying fist that still finds it (gloved punches fly on): only a graze.
                    if (p.Flying && p.By != null && p.By == dodgedBy && Time.time < dodgedUntil)
                    {
                        Grazes++;
                        KnockHead(direction, at, s * 0.3f, 1f);
                        if (hit.jiggle != null) hit.jiggle.Hit(0.8f, by);
                        Play(hitSounds, at, volume * 0.3f);
                        return;
                    }
                    // (Winded, a head hit is a plain one once the opening it was in is over: its rest is the player's
                    // breather, not a jackpot. Caught stepping in to punch: a counter.)
                    // (The Living Room bonus's Hard and Expert: only his wind-up, his punch, or right after a parry; on Hard
                    // also the first one as his punch ends. See .LivingRoom.)
                    bool counter = CounterNow();
                    if (scoring && counter) SpendRecovery();
                    KnockHead(direction, at, s, scoring && counter ? counterHarder : 1f);
                    HeadPunched?.Invoke(new HeadPunch(direction, at, s, scoring && counter));
                    if (hit.jiggle != null) hit.jiggle.Hit(Mathf.Lerp(1f, 1.8f, s), by);
                    hurtUntil = Mathf.Max(hurtUntil, Time.time + Mathf.Lerp(hurtFaceSeconds.x, hurtFaceSeconds.y, scoring && counter ? 1f : s));
                    if (hitEffect != null) EffectPool.Play(hitEffect, at, hitEffectSize * scale * Mathf.Lerp(0.7f, 1.2f, s));
                    // (Acting: now and then a hard counter spins its head right round on its neck.)
                    if (scoring && counter && s >= 0.8f && Random.value < 0.3f * acting)
                    {
                        headSpinFrom = Time.time;
                        headSpinWay = Random.value < 0.5f ? -1f : 1f;
                    }
                    Play(hitSounds, at, volume * Mathf.Lerp(0.4f, 1f, s));
                    if (((scoring && counter) || s >= 0.45f) && Time.time - lastHurtAt >= hurtEvery)
                    {
                        // A good one: it grunts.
                        lastHurtAt = Time.time;
                        Play(hurtSounds, HeadPoint, volume);
                    }
                    if (slipping) slipHit = true;
                    if (!scoring) return;
                    if (mode == Mode.WindUp && s >= 0.3f && !GoesThrough())
                    {
                        // Caught winding up by a real punch (about 3.4 m/s on; a tap still scores): that punch is off,
                        // and it reels.
                        StopAttack();
                        Open(pressure != null ? pressure.cutOpen : 0.7f, false);
                    }
                    else if (mode == Mode.Taunt)
                    {
                        mode = Mode.Open;
                        modeUntil = Time.time + 0.6f;
                        nextActionAt = modeUntil + 0.35f;
                    }
                    HeadHits++;
                    if (counter) Counters++;
                    if (counter && Time.time < parryOpenUntil) ParryCounters++;
                    // Two clean ones in its guard within its Escape Window: it may get out (2026-12-16).
                    if (!counter && (mode == Mode.Guard || mode == Mode.Recover))
                    {
                        if (Time.time - lastHeadHitAt <= style.escapeWindow && Random.value < Pick(style.escapeChance, round - 1, 0f))
                        {
                            Escape();
                            lastHeadHitAt = -99f;
                        }
                        else lastHeadHitAt = Time.time;
                    }
                    Score((counter ? counterCandies : headCandies) * CandyTimes, counter ? "counter" : "head");
                    // (It hurt it: the damage buzz, as the game's whole-number damage: a punch 1, a hard one 2, a counter
                    // one more.)
                    if (p.By != null) p.By.DamageBuzz((s >= 0.45f ? 2f : 1f) + (counter ? 1f : 0f));
                    daze += (counter ? 2f : 1f) * Mathf.Lerp(0.8f, 1.4f, s);
                    // It hits back sooner after a clean one.
                    if (mode == Mode.Guard) nextActionAt = Mathf.Min(nextActionAt, Time.time + 0.6f);
                    MaybeCloseUp();
                    Aimed(at);
                    break;
                }
                case Part.Body:
                    KnockBody(direction, s);
                    if (hit.shoulder != null) KnockShoulder(hit.shoulder, direction, s);
                    if (hit.jiggle != null) hit.jiggle.Hit(Mathf.Lerp(1f, 1.6f, s), by);
                    if (s >= 0.35f) hurtUntil = Mathf.Max(hurtUntil, Time.time + hurtFaceSeconds.x);
                    Play(hitSounds, at, volume * Mathf.Lerp(0.3f, 0.8f, s));
                    // (A shoulder only rolls back: not a body shot.)
                    if (hit.shoulder != null || !scoring) return;
                    BodyShots++;
                    // (Kill the body, the guard follows: it wears its guard health down a little too.)
                    DrainGuards(style.bodyGuardDrain, direction);
                    if (bodyCandies != 0) Score(bodyCandies * CandyTimes, "body");
                    if (p.By != null) p.By.DamageBuzz(1f);
                    daze += 0.5f * Mathf.Lerp(0.8f, 1.4f, s);
                    if (Time.time - bodyRunSince > 4f)
                    {
                        bodyRunSince = Time.time;
                        bodyRun = 0;
                    }
                    if (++bodyRun >= BodyToDrop && mode == Mode.Guard && MayDrop())
                    {
                        bodyRun = 0;
                        mode = Mode.LowGuard;
                        modeUntil = Time.time + LowNow;
                        nextActionAt = modeUntil + AfterLow;
                    }
                    // A body shot takes its breath too.
                    Tire(1f);
                    break;
            }
            ReadArea(hit.part);
            if (daze >= KnockdownDaze) KnockDown();
        }

        /// <summary>A fist's hand velocity in world space (the fist measures it in the play area's space, so a turn of the
        /// rig doesn't count as punching).</summary>
        public static Vector3 WorldVelocity(Fist fist)
        {
            if (fist == null) return Vector3.zero;
            var parent = fist.transform.parent;
            return parent != null ? parent.TransformDirection(fist.HandVelocity) : fist.HandVelocity;
        }

        // The way the punch went: the hand's way if it's moving, else from the hand to where it landed (a flying fist).
        private Vector3 PunchDirection(Fist.PunchLanded p, Vector3 at)
        {
            var d = Vector3.zero;
            if (p.By != null)
            {
                var v = WorldVelocity(p.By);
                d = v.sqrMagnitude > 0.25f ? v : at - p.By.Knuckles;
            }
            var e = Eyes();
            if (d.sqrMagnitude < 0.0001f) d = e != null ? at - e.position : -transform.forward;
            d = d.normalized;
            // Never towards the player: a punch pushes it away.
            var away = e != null ? Flat(HeadPoint - e.position) : -transform.forward;
            if (away.sqrMagnitude > 0.0001f)
            {
                away.Normalize();
                float along = Vector3.Dot(d, away);
                if (along < 0.25f) d = (d + away * (0.25f - along)).normalized;
            }
            return d;
        }

        private void KnockDown()
        {
            StopAttack();
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Down());
        }

        // Knocked down: the stack topples (real physics for a moment), dizzy stars, then it builds itself again and comes
        // back a little quicker.
        private IEnumerator Down()
        {
            mode = Mode.Down;
            Knockdowns++;
            daze = 0f;
            bool lastOne = KnockdownsToBeat > 0 && Knockdowns >= KnockdownsToBeat;
            if (lastOne) Beaten = true;
            slipping = false;
            slipUntil = 0f;
            EndAttack();
            ClearTricks();
            spinUntil = 0f;
            duckUntil = 0f;
            ResetActing();
            // (No shove or footwork left over to slide it off once it's back up.)
            footVel = Vector3.zero;
            shoveVel = Vector3.zero;
            footBearing = Vector3.zero;
            // (Knocked out of a wind-up: its gloves stop glowing as they fall.)
            foreach (var g in gloves)
            {
                if (g == null) continue;
                g.glow = 0f;
                Tint(g);
            }
            Score(knockdownCandies * CandyTimes, "knockdown");
            Play(fallSounds, HeadPoint, volume);
            var e = Eyes();
            var away = e != null ? Flat(transform.position - e.position) : -transform.forward;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward;
            var bodies = new List<Rigidbody>();
            foreach (var t in new[] { bottom, middle, leftShoulder, rightShoulder, head, leftGlove, rightGlove })
            {
                if (t == null) continue;
                var rb = t.gameObject.AddComponent<Rigidbody>();
                rb.mass = 5f;
                rb.linearDamping = 1.2f;
                rb.angularDamping = 2.5f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                float high = t == head ? 2f : t == leftShoulder || t == rightShoulder ? 1.6f : t == middle ? 1.4f : 0.6f;
                rb.AddForce(away * Random.Range(0.6f, 1.2f) + Vector3.up * Random.Range(0.6f, high) + Random.insideUnitSphere * 0.4f, ForceMode.VelocityChange);
                rb.AddTorque(Random.insideUnitSphere * 4f, ForceMode.VelocityChange);
                bodies.Add(rb);
            }
            ShowStars(DownFor + 0.6f);
            KnockedDown?.Invoke(Knockdowns);
            yield return new WaitForSeconds(DownFor);
            if (lastOne)
            {
                // Beaten for good (the Boxing Gate): it stays down, and its pumpkins burst away where they lie.
                fighting = false;
                mode = Mode.Gone;
                HideStars();
                foreach (var t in new[] { leftGlove, rightGlove, head, leftShoulder, rightShoulder, middle, bottom })
                {
                    if (t == null) continue;
                    var rb = t.GetComponent<Rigidbody>();
                    if (rb != null) Destroy(rb);
                    Puff(Middle(t), 0.8f * scale);
                    Play(thumpSounds, Middle(t), volume * 0.6f);
                    t.gameObject.SetActive(false);
                    yield return new WaitForSeconds(0.1f);
                }
                routine = null;
                KnockedOut?.Invoke();
                yield break;
            }

            foreach (var rb in bodies) if (rb != null) Destroy(rb);
            yield return null;
            // Back together: each pumpkin hops back onto the stack; the gloves spring back to its guard. The pieces stay
            // where they lie (they hop from there) while its pose resets under them: no duck or weave left over (it builds
            // itself standing, the weave eases back in), and no shove.
            var lying = new[] { bottom, middle, leftShoulder, rightShoulder, head, leftGlove, rightGlove };
            var lyingAt = new Vector3[lying.Length];
            var lyingRot = new Quaternion[lying.Length];
            for (int i = 0; i < lying.Length; i++)
            {
                if (lying[i] == null) continue;
                lyingAt[i] = lying[i].position;
                lyingRot[i] = lying[i].rotation;
            }
            headOff = headVel = headTilt = headTiltVel = rock = rockVel = Vector3.zero;
            slip = slipVel = Vector2.zero;
            bobUp = duckNow = weaveShare = 0f;
            foreach (var sh in shoulders)
                if (sh != null)
                {
                    sh.off = sh.vel = sh.pose = sh.follow = Vector3.zero;
                    sh.drive = 0f;
                }
            ApplyBody();
            // The player walked up to the pieces: it builds itself at its fighting distance, not round them.
            if (e != null)
            {
                var fromEyes = Flat(transform.position - e.position);
                float keepOut = Distance + headHeight * scale * Mathf.Sin(leanNow * Mathf.Deg2Rad);
                if (fromEyes.magnitude < keepOut)
                    transform.position = new Vector3(e.position.x, home.y, e.position.z) +
                                         (fromEyes.sqrMagnitude > 0.0001f ? fromEyes.normalized : away) * keepOut;
            }
            for (int i = 0; i < lying.Length; i++)
            {
                if (lying[i] == null) continue;
                lying[i].position = lyingAt[i];
                lying[i].rotation = lyingRot[i];
            }
            var stack = new[] { (bottom, bottomRest), (middle, middleRest), (leftShoulder, ShoulderRest(0)), (rightShoulder, ShoulderRest(1)), (head, headRest) };
            var fromPos = new Vector3[stack.Length];
            var fromRot = new Quaternion[stack.Length];
            for (int i = 0; i < stack.Length; i++)
            {
                var t = stack[i].Item1;
                if (t == null) continue;
                // Rolled far away or fell through: it comes back from just above its place.
                if ((t.position - transform.position).magnitude > 4f * scale || t.position.y < home.y - 1f)
                    t.localPosition = stack[i].Item2.pos + Vector3.up;
                fromPos[i] = t.localPosition;
                fromRot[i] = t.localRotation;
            }
            Play(thumpSounds, HeadPoint, volume * 0.6f);
            bool carried = CatchesHead();
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = Smooth(t / 0.7f);
                float hop = Mathf.Sin(k * Mathf.PI) * 0.35f;
                for (int i = 0; i < stack.Length; i++)
                {
                    var part = stack[i].Item1;
                    if (part == null) continue;
                    part.localPosition = Vector3.Lerp(fromPos[i], stack[i].Item2.pos, k) + Vector3.up * hop;
                    part.localRotation = Quaternion.Slerp(fromRot[i], stack[i].Item2.rot, k);
                }
                if (carried) CarryHead(t / 0.7f, lyingAt[5], lyingAt[6]);
                yield return null;
            }
            for (int i = 0; i < stack.Length; i++)
            {
                var part = stack[i].Item1;
                if (part == null) continue;
                part.localPosition = stack[i].Item2.pos;
                part.localRotation = stack[i].Item2.rot;
            }
            foreach (var g in gloves)
            {
                if (g?.t == null) continue;
                g.pos = g.lastPos = g.t.position;
                g.vel = g.spin = g.spinVel = Vector3.zero;
                g.free = false;
                g.ride = 0f;
            }
            Puff(transform.position + Vector3.up * (0.6f * scale), 1.2f * scale);
            HideStars();
            // (Angrier, but never more than 20% quicker: it stays at its level.)
            quick = Mathf.Max(0.8f, quick * angrierAfterKnockdown);
            // (Up again with all its breath, and its guard whole.)
            breath = StaminaMax;
            ResetGuard();
            spinNow = spinVel = 0f;
            duckExtra = 0f;
            routine = null;
            mode = fighting ? Mode.Guard : Mode.Waiting;
            nextActionAt = Time.time + (pressure != null ? pressure.upAgain : 0.8f);
            // Its head on straight first (it has no hat to straighten: user 2026-12-06).
            if (Teach != null && Teach.straightenHat)
            {
                straightenUntil = Time.time + 0.65f;
                if (headJiggle != null) headJiggle.Hit(0.5f);
            }
            // Back up and angrier: crazy for a while.
            crazyUntil = Time.time + crazyAfterKnockdown;
        }

        // ---------- Building itself ----------

        // Its pumpkins drop in and stack up (a squash as each lands): the bottom, the middle, both shoulders, the head; then
        // the gloves fly in from the sides.
        private IEnumerator Build()
        {
            building = true;
            Ready = false;
            var steps = new[]
            {
                new[] { (bottom, bottomRest) },
                new[] { (middle, middleRest) },
                new[] { (leftShoulder, ShoulderRest(0)), (rightShoulder, ShoulderRest(1)) },
                new[] { (head, headRest) },
            };
            foreach (var step in steps)
                foreach (var (t, _) in step)
                    if (t != null) t.gameObject.SetActive(false);
            foreach (var g in gloves) if (g?.t != null) g.t.gameObject.SetActive(false);
            if (body != null)
            {
                body.localPosition = Vector3.zero;
                body.localRotation = Quaternion.Euler(lean, 0f, 0f);
            }
            yield return new WaitForSeconds(0.2f);
            float drop = 2.5f / Mathf.Max(0.1f, scale);
            foreach (var step in steps)
            {
                Transform first = null;
                foreach (var (t, rest) in step)
                {
                    if (t == null) continue;
                    if (first == null) first = t;
                    t.gameObject.SetActive(true);
                    t.localRotation = rest.rot;
                    t.localPosition = rest.pos + Vector3.up * drop;
                }
                if (first == null) continue;
                for (float k = 0f; k < 1f; k += Time.deltaTime * BuildSpeed / 0.42f)
                {
                    foreach (var (t, rest) in step)
                        if (t != null) t.localPosition = Vector3.Lerp(rest.pos + Vector3.up * drop, rest.pos, k * k);
                    yield return null;
                }
                foreach (var (t, rest) in step)
                {
                    if (t == null) continue;
                    t.localPosition = rest.pos;
                    var j = t.GetComponentInChildren<Jiggle>();
                    if (j != null) j.Hit(1.3f);
                    Puff(t.position, 0.5f * scale);
                }
                Play(thumpSounds, Middle(first), volume * 0.7f);
                yield return new WaitForSeconds(0.12f / BuildSpeed);
            }
            foreach (var g in gloves)
            {
                if (g?.t == null) continue;
                g.t.gameObject.SetActive(true);
                var to = GuardPoint(g);
                var from = to + transform.right * (g.side * 1.2f) + Vector3.up * 0.4f;
                for (float k = 0f; k < 1f; k += Time.deltaTime * BuildSpeed / 0.3f)
                {
                    g.pos = Vector3.Lerp(from, GuardPoint(g), Smooth(k));
                    Show(g);
                    yield return null;
                }
                g.pos = g.lastPos = GuardPoint(g);
                g.vel = Vector3.zero;
                Show(g);
                Play(gloveSounds, g.pos, volume * 0.5f);
            }
            // Built (acting): a tap of its gloves, "let's go".
            if (acting > 0f && manner == Manner.None) yield return TapGloves();
            building = false;
            Ready = true;
            mode = fighting ? Mode.Guard : Mode.Waiting;
            routine = null;
        }

        // ---------- Its mistakes and taunts (2026-12-07) ----------

        // A taunt: gloves out wide, wiggling, tongue out (a free shot); or (its level's Taunt Trap, when it may) a trap:
        // gloves kept in, a crazy face; a punch into it is dodged for sure and countered (see Defend).
        private void StartTaunt(float seconds, bool canTrap)
        {
            mode = Mode.Taunt;
            modeUntil = Time.time + seconds;
            nextActionAt = modeUntil + 0.4f;
            trapTaunt = canTrap && Random.value < Pick(style.tauntTrap, round - 1, 0f);
            // (Its acting: a real taunt's kind, never the same twice running; a shuffler mostly shuffles. See Acting.)
            var lastKind = tauntKind;
            tauntKind = TauntKind.Wiggle;
            if (!trapTaunt && acting > 0f)
            {
                float r = Random.value;
                tauntKind = style.shuffle ? r < 0.5f ? TauntKind.Wiggle : r < 0.75f ? TauntKind.Flex : TauntKind.Chin
                                          : (TauntKind)(((int)lastKind + Random.Range(1, 4)) % 4);
                flexSide = Random.value < 0.5f ? -1f : 1f;
                if (OwnTaunt is { } own) tauntKind = own;
            }
            foreach (var g in gloves) if (g != null) g.blockUntil = 0f;
            Taunts++;
            if (trapTaunt)
            {
                TrapTaunts++;
                Play(laughSounds, HeadPoint, volume * 0.8f);
            }
            else Play(tauntSound, HeadPoint, volume);
        }

        // Tired arms after its combination: its guard drops to its belly for Drop Seconds (not winded: a head hit there
        // is a counter).
        private void DropGuard()
        {
            mode = Mode.LowGuard;
            modeUntil = Time.time + style.dropSeconds;
            nextActionAt = Mathf.Max(nextActionAt, modeUntil + 0.3f);
            foreach (var g in gloves) if (g != null) g.blockUntil = 0f;
            Drops++;
        }

        // A spun miss: it turns round on past its punch (Spin Degrees, the way it swung), then back.
        private void Spin(float way)
        {
            Spins++;
            spinWant = way * style.spinDegrees;
            spinUntil = Time.time + 0.45f;
        }

        // Its tricks and reads start over (a bell, a knockdown, a new level).
        private void ClearTricks()
        {
            trapTaunt = false;
            forceCounter = false;
            readArmed = false;
            missedMeNext = false;
            stepping = false;
            overPunch = false;
            forcedNext = null;
            baitUntil = 0f;
            stumbleUntil = 0f;
            handsLowSince = -1f;
            turtleSince = -1f;
            dodgesRun = 0;
            dodgedBy = null;
            whiffBy = null;
        }

        // ---------- Guard health (2026-12-07: Hard, and lighter the Expert) ----------

        // Its level's guard health per glove now (this round's, times Guard Times; 0 = none).
        private float GuardMax => style != null ? Mathf.Max(0f, Pick(style.guardHp, round - 1, 0f)) * guardTimes : 0f;

        private static bool Broken(Glove g) => g != null && g.broken;

        // A glove's share of its guard health left (1 with none; 0 broken).
        private float GuardShare(Glove g)
        {
            float max = GuardMax;
            if (max <= 0f || g == null) return 1f;
            return g.broken ? 0f : Mathf.Clamp01(g.hp / max);
        }

        // Its skin's brightness by guard health: a step darker each quarter lost.
        private static float GuardShade(float share) => share > 0.75f ? 1f : share > 0.5f ? 0.8f : share > 0.25f ? 0.62f : 0.45f;

        // Both gloves whole and full (a new level, a bell, back up after a knockdown).
        private void ResetGuard()
        {
            float max = GuardMax;
            foreach (var g in gloves)
            {
                if (g == null) continue;
                g.hp = max;
                g.broken = false;
                g.brokenUntil = 0f;
                g.hpHitAt = -99f;
            }
        }

        // A broken glove comes back (at Guard Back At) when its time is up; a whole one fills again once it's left alone
        // for Guard Regen Delay.
        private void RegenGuard(float dt)
        {
            float max = GuardMax;
            if (max <= 0f) return;
            foreach (var g in gloves)
            {
                if (g == null) continue;
                if (g.broken)
                {
                    if (Time.time < g.brokenUntil) continue;
                    // Back up: it pops into its guard again.
                    g.broken = false;
                    g.hp = max * style.guardBackAt;
                    g.hpHitAt = Time.time;
                    g.size = 1.12f;
                    if (g.jiggle != null) g.jiggle.Hit(1.5f);
                    Puff(g.pos, 0.4f * scale);
                    Play(gloveSounds, g.pos, volume * 0.5f);
                    continue;
                }
                if (g.hp < max && Time.time - g.hpHitAt >= style.guardRegenDelay) g.hp = Mathf.Min(max, g.hp + style.guardRegen * dt);
            }
        }

        // The player's punch on a guarding glove: its guard health goes down by how hard (a flying fist's by its share),
        // a jolt and a puff at each quarter; at 0 it breaks. True if it broke.
        private bool HitGuard(Glove g, float s, Vector3 dir, bool flying)
        {
            float max = GuardMax;
            if (max <= 0f || g == null || g.broken) return false;
            float before = g.hp / max;
            float damage = Mathf.Lerp(guardDamage.x, guardDamage.y, Mathf.Clamp01(s)) * (flying ? flyingGuardShare : 1f);
            g.hp = Mathf.Max(0f, g.hp - damage);
            g.hpHitAt = Time.time;
            if (g.hp <= 0f)
            {
                BreakGuard(g, dir);
                return true;
            }
            if (GuardShade(g.hp / max) < GuardShade(before))
            {
                if (g.jiggle != null) g.jiggle.Hit(1.4f);
                Puff(g.pos, 0.35f * scale);
                Play(thumpSounds, g.pos, volume * 0.35f);
            }
            return false;
        }

        // A body shot wears both gloves' guard health down a little (it may break one).
        private void DrainGuards(float amount, Vector3 dir)
        {
            if (amount <= 0f || GuardMax <= 0f) return;
            foreach (var g in gloves)
            {
                if (g == null || g.broken) continue;
                g.hp = Mathf.Max(0f, g.hp - amount);
                g.hpHitAt = Time.time;
                if (g.hp <= 0f) BreakGuard(g, dir);
            }
        }

        // Its guard health gone: that glove is knocked away and hangs at its belly (no blocks, no punches with it) for
        // its level's Guard Broken Seconds, dark and small; it winces. Both broken: its guard shatters, it's open.
        private void BreakGuard(Glove g, Vector3 dir)
        {
            g.hp = 0f;
            g.broken = true;
            g.brokenUntil = Time.time + Pick(style.guardBrokenSeconds, round - 1, 2.5f);
            g.blockUntil = 0f;
            g.vel += dir * 3f;
            g.spinVel += Random.onUnitSphere * 600f;
            if (g.jiggle != null) g.jiggle.Hit(1.5f);
            GloveBreaks++;
            Puff(g.pos, 0.8f * scale);
            Play(gloveSounds, g.pos, volume);
            Play(thumpSounds, g.pos, volume * 0.6f);
            if (Time.time - lastHurtAt >= hurtEvery)
            {
                lastHurtAt = Time.time;
                Play(hurtSounds, HeadPoint, volume);
            }
            flinchUntil = Mathf.Max(flinchUntil, Time.time + 0.6f);
            // (Already open, taunting or resting with its guard low: no more opening than that.)
            if (!Broken(Other(g)) || !fighting || IsOpen || mode == Mode.Down || mode == Mode.Gone || building) return;
            Shatters++;
            if (mode == Mode.WindUp) StopAttack();
            Open(style.shatterSeconds, false);
        }

        // ---------- Gloves ----------

        private Glove MakeGlove(Transform t, float side)
        {
            if (t == null) return null;
            var g = new Glove { t = t, side = side, pos = t.position, lastPos = t.position, restScale = t.localScale, jiggle = t.GetComponentInChildren<Jiggle>() };
            var look = t.GetComponentInChildren<Renderer>();
            if (look != null)
            {
                // Its own copy of the glow material (Pumpkin_Man_Glove: emission on), so each glows on its own.
                g.mat = look.material;
                g.mat.SetColor(EmissionId, Color.black);
                if (g.mat.HasProperty(BaseColourId)) g.skin = g.mat.GetColor(BaseColourId);
            }
            return g;
        }

        private Glove Other(Glove g) => g == gloves[0] ? gloves[1] : gloves[0];

        // ---------- Shoulders ----------

        private static readonly Vector2 ShoulderSpring = new(2.6f, 0.42f);

        private static Shoulder MakeShoulder(Transform t, float side, Glove glove) =>
            t == null ? null : new Shoulder { t = t, side = side, glove = glove, rest = RestOf(t) };

        private Rest ShoulderRest(int i) => shoulders[i] != null ? shoulders[i].rest : default;

        // ---------- Faces ----------

        // Its face now, the strongest feeling first: knocked silly, hurt, mad for a haymaker or dashing to the player's
        // side (the tell of a side attack), laughing at the player, mad after a knockdown, scared when open or flinching,
        // worn out (winded, resting, nearly down), else fighting.
        private Face WantedFace()
        {
            float t = Time.time;
            if (mode == Mode.Down || t < dizzyUntil) return Face.Dizzy;
            if (t < hurtUntil) return Face.Hurt;
            if (((mode == Mode.WindUp || mode == Mode.Throw) && (CurrentMove == Move.Haymaker || overPunch)) || dashing) return Face.Crazy;
            // (A trap taunt: crazy, not the tongue: the tell.)
            if (mode == Mode.Taunt && trapTaunt) return Face.Crazy;
            if (mode == Mode.Taunt || t < laughUntil) return Face.Taunt;
            if (t < crazyUntil) return Face.Crazy;
            if (mode == Mode.Open || t < flinchUntil || (Broken(gloves[0]) && Broken(gloves[1]))) return Face.Scared;
            if (mode == Mode.LowGuard || (mode == Mode.Waiting && fought)) return Face.Tired;
            if (fighting && daze >= KnockdownDaze * tiredAtDaze) return Face.Tired;
            return RestFace;
        }

        private void ShowFace(Face face)
        {
            bool changed = face != FaceNow;
            FaceNow = face;
            for (int i = 0; i < faces.Length; i++)
                if (faces[i] != null && faces[i].activeSelf != (i == (int)face)) faces[i].SetActive(i == (int)face);
            // A little pop as it changes (a hit jiggles it anyway).
            if (changed && !building && face != Face.Hurt && face != Face.Dizzy && headJiggle != null) headJiggle.Hit(0.35f);
        }

        // Its head's middle without the head's own knock (the guard follows the stack and its squash, not the snap).
        private Vector3 RestHeadPoint() => body != null ? body.TransformPoint(faceInBody + Vector3.up * LiftHead) : HeadPoint;

        private Vector3 GloveTarget(Glove g) =>
            Time.time < g.blockUntil ? transform.TransformPoint(g.blockLocal) :
            OfferGlove && mode == Mode.Waiting && g == Offered ? OfferPoint() :
            Time.time < straightenUntil && (mode == Mode.Guard || mode == Mode.Waiting) && !g.broken ? StraightenPoint(g) :
            Faking(g) ? WindUpPoint(g.fakeMove, g) : GuardPoint(g);

        // Pulled back in a fake wind-up now (never a broken glove's, never out of the fight or open).
        private bool Faking(Glove g) => Time.time < g.fakeUntil && !g.broken && fighting && mode == Mode.Guard;

        // Where a glove waits: its level's fighting guard (pumping a little, like a boxer's hands), down at the belly
        // (low guard), or out to the side (open, taunting).
        private Vector3 GuardPoint(Glove g)
        {
            var offset = mode switch
            {
                Mode.Open => openGuard,
                // (A trap taunt keeps its gloves in, ready: the tell against a real one's, out wide.)
                Mode.Taunt => trapTaunt ? lowAt : TauntGlove(g),
                Mode.LowGuard => lowGuard,
                Mode.Waiting => restGuard,
                // (A broken glove hangs at its belly.)
                _ => g.broken ? lowGuard : GuardNow switch
                {
                    GuardKind.Closed => closedAt,
                    GuardKind.Low => lowAt,
                    _ => highGuard,
                },
            };
            var local = new Vector3(offset.x * g.side, offset.y, offset.z);
            float t = Time.time;
            float beat = style.bouncesPerSecond;
            switch (mode)
            {
                case Mode.Taunt:
                    if (trapTaunt)
                    {
                        local.y += Mathf.Sin(t * beat * Mathf.PI * 2f + g.side * 1.6f) * 0.012f;
                        break;
                    }
                    switch (tauntKind)
                    {
                        case TauntKind.Flex:
                            // The flexed glove pumps; the other rests on its hip.
                            if (g.side == flexSide) local.y += Mathf.Sin(t * 7f) * 0.035f;
                            break;
                        case TauntKind.Shimmy:
                            // Jazz hands: quick little circles.
                            local += new Vector3(0f, Mathf.Sin(t * 17f + g.side), Mathf.Cos(t * 17f + g.side)) * 0.035f;
                            break;
                        case TauntKind.Chin:
                            // Behind its back, swaying a little.
                            local.y += Mathf.Sin(t * 4f + g.side) * 0.015f;
                            break;
                        default:
                            local.y += Mathf.Sin(t * 9f + g.side) * 0.06f;
                            // Beckoning from out of reach: its gloves curl in towards it, "come on".
                            if (style.tauntOutside) local.z += 0.04f - Mathf.Max(0f, Mathf.Sin(t * 8f + g.side * 1.5f)) * 0.09f;
                            break;
                    }
                    break;
                case Mode.Waiting:
                    local.y += Mathf.Sin(t * 2f + g.side * 1.3f) * 0.03f;
                    break;
                default:
                    // (A closed guard pumps less: the gloves are almost touching.)
                    float pump = GuardNow == GuardKind.Closed ? 0.5f : 1f;
                    local.y += Mathf.Sin(t * beat * Mathf.PI * 2f + g.side * 1.6f) * 0.018f * pump;
                    local.z += Mathf.Sin(t * beat * Mathf.PI + g.side * 2.1f) * 0.02f * pump;
                    break;
            }
            // Stumbling on past its missed punch (acting): its gloves windmill for its balance, opposite ways round.
            if (mode == Mode.Open && t < stumbleUntil && acting > 0f)
            {
                float w = t * 13f + (g.side > 0f ? Mathf.PI : 0f);
                local += new Vector3(0f, Mathf.Sin(w), Mathf.Cos(w)) * (0.13f * acting);
            }
            return RestHeadPoint() + transform.rotation * (ChinTurn(g) * (local * scale));
        }

        // A guard glove at its chin while the other one punches (2026-12-09, user: "glove at chin"): its spot off its face
        // turns with the stack (its twist, its lean past its guard's, its roll) by its Ride share, so it stays by its
        // face as its shoulder turns away (it used to stay square to the player, stretching that arm). Its face spot
        // already rides with the stack.
        private Quaternion ChinTurn(Glove g) =>
            g.ride <= 0f ? Quaternion.identity
                : Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.Euler(leanNow - lean, twist, bobRoll), g.ride);

        // Where the glove pulls back to before it throws: the tell.
        private Vector3 WindUpPoint(Move move, Glove g, float wide = 1f)
        {
            var local = move switch
            {
                Move.Hook => new Vector3(0.52f * g.side, 0f, -0.05f),
                // Wide out and a little back: the round one comes from farther out.
                Move.Swing => new Vector3(0.66f * g.side, 0.05f, -0.16f),
                Move.Uppercut => new Vector3(0.24f * g.side, -0.5f, 0.04f),
                Move.Haymaker => new Vector3(0.42f * g.side, 0.18f, -0.32f),
                _ => new Vector3(0.3f * g.side, -0.02f, -0.12f),
            };
            // (An over-committed punch pulls back wider: the tell.)
            return RestHeadPoint() + transform.rotation * (local * (scale * wide));
        }

        private static Vector3 AimPoint(Move move, Transform e) =>
            e.position + (move == Move.Uppercut ? Vector3.down * 0.1f : Vector3.zero);

        // The punch's path: straight (jab, haymaker), round from the side (hook), wide and round (swing), up from below
        // (uppercut); speeding up.
        private Vector3 PathPoint(Move move, Vector3 from, Vector3 to, Vector3 side, float k)
        {
            float s = k * k * (2f - k);
            switch (move)
            {
                case Move.Hook:
                    return Bezier(from, Vector3.Lerp(from, to, 0.5f) + side * (0.32f * scale), to, s);
                case Move.Swing:
                    return Bezier(from, Vector3.Lerp(from, to, 0.5f) + side * (0.55f * scale) + Vector3.up * (0.05f * scale), to, s);
                case Move.Uppercut:
                    return Bezier(from, Vector3.Lerp(from, to, 0.5f) + Vector3.down * (0.22f * scale), to, s);
                default:
                    return Vector3.LerpUnclamped(from, to, s);
            }
        }

        private void Show(Glove g)
        {
            if (g?.t == null) return;
            var shown = g.pos;
            // (Its guard health nearly gone: the glove trembles.)
            if (!g.free && !g.broken && GuardShare(g) < 0.25f)
            {
                float k = Time.time * 188f + g.side;
                shown += new Vector3(Mathf.Sin(k), Mathf.Sin(k * 0.91f + 1.3f), Mathf.Cos(k * 1.08f)) * (0.006f * scale);
            }
            g.t.position = shown;
            var e = Eyes();
            var at = e != null ? e.position - g.pos : transform.forward;
            if (at.sqrMagnitude < 0.0001f) at = transform.forward;
            // A boxing glove (knuckles +Z, thumb +Y; user 2026-12-07): in guard its knuckles point up and a little at the
            // player, its palm in and its thumb back and a little in (a boxer's guard seen from the front); punching, its
            // knuckles at the player's eyes, thumb up, palm in. Turned by any knock.
            var guard = GuardNow == GuardKind.Closed ? (g.side < 0f ? ClosedTurnL : ClosedTurnR) : g.side < 0f ? GuardTurnL : GuardTurnR;
            g.t.rotation = AngleAxis(g.spin) * Quaternion.LookRotation(at.normalized, Vector3.up) *
                           Quaternion.Slerp(guard, Quaternion.identity, g.aim);
            // (Tapping its gloves together: knuckles to knuckles, thumbs up.)
            if (tapTurn > 0f)
                g.t.rotation = Quaternion.Slerp(g.t.rotation, Quaternion.LookRotation(transform.right * -g.side, transform.up), tapTurn);
            g.t.localScale = g.restScale * g.size;
            Tint(g);
        }

        // A glove's guard turn (see Guard Turn L): its side (-1 its left), turned in this many degrees (its thumb from back
        // toward its face round to the other glove).
        private static Quaternion GuardTurn(float side, float turnIn)
        {
            float s = Mathf.Sin(turnIn * Mathf.Deg2Rad), c = Mathf.Cos(turnIn * Mathf.Deg2Rad);
            return Quaternion.LookRotation(new Vector3(0f, 0.866f, 0.5f), new Vector3(-side * s, 0.5f * c, -0.866f * c));
        }

        // Its glow (its level's colour) over its skin, which fades as it glows.
        private void Tint(Glove g)
        {
            if (g?.mat == null) return;
            // (Winded or its guard broken: its gloves' rest glow goes out; a punch's tell is never touched.)
            var colour = glowColour.a > 0f ? glowColour : style.glow;
            g.mat.SetColor(EmissionId, colour * (Mathf.Max(g.glow, winded || g.broken ? 0f : glowAtRest) * glowStrength));
            // Its guard health shows on its skin only: a step darker each quarter lost, dark when broken.
            float shade = GuardMax <= 0f ? 1f : g.broken ? 0.3f : GuardShade(GuardShare(g));
            var skin = g.skin * (shade * (1f - glowHidesSkin * Mathf.Clamp01(g.glow)));
            skin.a = g.skin.a;
            g.mat.SetColor(BaseColourId, skin);
        }

        // ---------- Look and sound ----------

        private void ShowStars(float seconds)
        {
            HideStars();
            if (starsEffect == null || head == null) return;
            var made = Instantiate(starsEffect, HeadPoint + Vector3.up * (0.28f * scale), Quaternion.identity, head);
            made.transform.localScale = starsEffect.transform.localScale * starsSize;
            stars.Add(made);
            Destroy(made, Mathf.Max(0.5f, seconds));
        }

        private void HideStars()
        {
            foreach (var s in stars) if (s != null) Destroy(s);
            stars.Clear();
        }

        private void Score(int candies, string why)
        {
            Candies = Mathf.Max(0, Candies + candies);
            Scored?.Invoke(why, candies);
        }

        private void Puff(Vector3 at, float size)
        {
            if (puffEffect != null && size > 0f) EffectPool.Play(puffEffect, at, size);
        }

        private static void Play(AudioClip clip, Vector3 at, float vol)
        {
            if (clip != null && vol > 0f) AudioSource.PlayClipAtPoint(clip, at, vol);
        }

        private static void Play(AudioClip[] clips, Vector3 at, float vol)
        {
            if (clips == null || clips.Length == 0) return;
            Play(clips[Random.Range(0, clips.Length)], at, vol);
        }

        // ---------- Helpers ----------

        private Transform Eyes()
        {
            if (eyes == null && Camera.main != null) eyes = Camera.main.transform;
            return eyes;
        }

        private void Map(Transform t, Part part, Glove glove, Shoulder shoulder = null)
        {
            if (t == null) return;
            var info = new PartInfo { part = part, jiggle = t.GetComponentInChildren<Jiggle>(true), glove = glove, shoulder = shoulder };
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) parts[c] = info;
        }

        // A spring towards a target: x = wobbles a second, y = damping (1 = no wobble).
        private static void Spring(ref Vector3 x, ref Vector3 v, Vector3 target, Vector2 spring, float dt)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.05f, spring.x);
            v += ((target - x) * (w * w) - v * (2f * Mathf.Clamp01(spring.y) * w)) * dt;
            x += v * dt;
        }

        private static void Spring(ref float x, ref float v, float target, Vector2 spring, float dt)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.05f, spring.x);
            v += ((target - x) * (w * w) - v * (2f * Mathf.Clamp01(spring.y) * w)) * dt;
            x += v * dt;
        }

        // 0 to 1, a little past 1 before it settles (a spin that comes round a bit too far, and back).
        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = Mathf.Clamp01(k) - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        // A pumpkin squashed to this height times its rest (narrower when taller: the same size).
        private static Vector3 Squashed(Vector3 rest, float height)
        {
            float w = 1f / Mathf.Sqrt(Mathf.Max(0.5f, height));
            return Vector3.Scale(rest, new Vector3(w, height, w));
        }

        // (Only when it changes: its colliders aren't updated each frame for nothing.)
        private static void SetScale(Transform t, Vector3 to)
        {
            if (t.localScale != to) t.localScale = to;
        }

        private static Quaternion AngleAxis(Vector3 v)
        {
            float a = v.magnitude;
            return a < 0.001f ? Quaternion.identity : Quaternion.AngleAxis(a, v / a);
        }

        private static float Radius(Transform t, float fallback)
        {
            if (t == null) return fallback;
            var r = t.GetComponentInChildren<Renderer>(true);
            return r != null ? Mathf.Max(r.bounds.extents.x, r.bounds.extents.z) : fallback;
        }

        private static Rest RestOf(Transform t) => t == null ? default : new Rest { pos = t.localPosition, rot = t.localRotation };

        private static Vector3 Middle(Transform t)
        {
            var r = t.GetComponentInChildren<Renderer>();
            return r != null ? r.bounds.center : t.position;
        }

        private static T Pick<T>(T[] list, int index, T fallback) =>
            list == null || list.Length == 0 ? fallback : list[Mathf.Clamp(index, 0, list.Length - 1)];

        private static float Smooth(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            float len = ab.sqrMagnitude;
            float t = len > 0.000001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len) : 0f;
            return (p - (a + ab * t)).magnitude;
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        // Its side attack's spot now: by the player's side, kept off their eyes as they walk.
        private Vector3 SideSpot(Transform e) => new Vector3(e.position.x, home.y, e.position.z) + sideOff;
    }
}
