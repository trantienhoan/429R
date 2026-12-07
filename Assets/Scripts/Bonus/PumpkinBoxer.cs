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
    /// The Sparring Round runs it (Difficulty, Begin, Round, Fighting, Leave) and pays out its Candies.
    /// </summary>
    [DisallowMultipleComponent]
    public class PumpkinBoxer : MonoBehaviour
    {
        // (Swing last: the numbers of the others stay as they were.)
        public enum Move { Jab, Hook, Uppercut, Haymaker, Swing }

        /// <summary>How good a boxer it is (picked before the fight).</summary>
        public enum Level { Easy, Hard, Devil }

        private enum GuardKind { High, Closed, Low }

        /// <summary>Its faces, in the order Set Up Pumpkin Sparring makes them.</summary>
        public enum Face { Fight, Taunt, Hurt, Tired, Crazy, Scared, Dizzy }

        public enum Outcome { Hit, Blocked, Parried, Caught, Dodged }

        private enum Mode { Waiting, Guard, WindUp, Throw, Recover, Open, Taunt, LowGuard, Down, Gone }

        private enum Part { Head, Body, Glove }

        // As the fist measures punches (Fist: Min Punch Speed, Impact Top Speed).
        private const float SoftestPunch = 1f;
        private const float HardestPunch = 9f;
        private const float MaxStep = 1f / 120f;
        // Every punch glows at least this long before it's thrown (its tell), however quick the combination.
        private const float ShortestWindUp = 0.2f;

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
        [SerializeField] private Style easy = new()
        {
            combos = new[] { "J", "J", "J", "J", "S", "H", "LJ LJ" },
            counters = new[] { "J" },
            longestCombo = new[] { 1, 1, 2 },
            windUp = new[] { 0.95f, 0.85f, 0.75f },
            gap = new[] { new Vector2(1.7f, 2.7f), new Vector2(1.5f, 2.4f), new Vector2(1.3f, 2.1f) },
            blockChance = new[] { 0.15f, 0.2f, 0.25f },
            slipChance = new[] { 0f, 0.03f, 0.05f },
            counterChance = new[] { 0.1f, 0.15f, 0.2f },
            knockdownAt = new[] { 5f, 6f, 6f },
            followWindUp = 0.7f,
            travelTimes = 1.15f,
            recover = 0.3f,
            haymakerFrom = 99,
            defenceRest = 0.6f,
            tauntEvery = new Vector2(8f, 12f),
            guard = GuardKind.High,
            moveSpeed = 1.3f,
            footSmooth = 0.12f,
            stamina = 5,
            breathSeconds = 3f,
            candyTimes = 1,
            bounce = 0.025f,
            bouncesPerSecond = 1.6f,
            glow = new Color(1f, 0.42f, 0.02f, 1f),
        };
        [Tooltip("Hard: real combinations (1-2, 1-1-2, 1-2-3, 2-3-2, jab jab swing hook ...), both gloves up in front of " +
                 "its face, more blocks and counters, feints, a little head movement, it circles a little; the haymaker " +
                 "from round 2.")]
        [SerializeField] private Style hard = new()
        {
            combos = new[]
            {
                "LJ", "RJ", "LH", "LJ RJ", "LJ LJ", "LH RJ", "RJ LH", "LJ RJ LH", "LJ LJ RJ", "LJ RU LH", "RJ LH RJ",
                "LJ RS LH", "LJ LJ RS LH", "LJ LJ RS LH", "LJ LJ RS LH", "LJ RJ LH RJ", "LJ RJ LU RH", "RY",
            },
            counters = new[] { "LJ", "RJ", "LH", "LJ RJ" },
            // (3 punches from round 1, so its own jab jab swing hook comes from round 2.)
            longestCombo = new[] { 3, 4, 4 },
            windUp = new[] { 0.75f, 0.65f, 0.55f },
            gap = new[] { new Vector2(1.3f, 2.1f), new Vector2(1.1f, 1.9f), new Vector2(0.9f, 1.6f) },
            blockChance = new[] { 0.35f, 0.42f, 0.5f },
            slipChance = new[] { 0.08f, 0.12f, 0.15f },
            counterChance = new[] { 0.35f, 0.45f, 0.55f },
            knockdownAt = new[] { 6f, 7f, 8f },
            followWindUp = 0.38f,
            travelTimes = 0.9f,
            recover = 0.08f,
            haymakerFrom = 2,
            haymakerWindUp = 1.3f,
            defenceRest = 0.45f,
            feintEvery = new Vector2(2.5f, 5f),
            tauntEvery = new Vector2(11f, 16f),
            guard = GuardKind.Closed,
            weave = 4f,
            duck = 0.04f,
            weaveSpeed = new Vector2(0.4f, 0.8f),
            circle = 15f,
            circleSpeed = 25f,
            circleEvery = new Vector2(2.5f, 4.5f),
            moveSpeed = 1.6f,
            footSmooth = 0.15f,
            stamina = 8,
            breathSeconds = 2.5f,
            candyTimes = 2,
            bounce = 0.025f,
            bouncesPerSecond = 1.8f,
            glow = new Color(1f, 0.16f, 0f, 1f),
        };
        [Tooltip("Devil: hands low, its head and body always moving (it weaves and ducks), it circles and steps off to the " +
                 "other side after punching, steps in with fast long combinations, and dashes to the player's side for " +
                 "left-right-left-right; smooth quick feet, a light bounce (float like a butterfly, sting like a bee).")]
        [SerializeField] private Style devil = new()
        {
            combos = new[]
            {
                "LJ RJ", "LJ RJ LH", "LJ RJ LJ RJ", "LH RJ LH", "RU LH RJ", "LJ LJ RJ LH", "LJ RJ LH RJ", "RJ LH RJ LH",
                "LJ RS LH RU", "LJ LJ RJ LH RJ", "LJ RJ LJ RJ LJ RJ", "LJ RY", "RY",
            },
            counters = new[] { "LJ RJ", "LH RJ", "RU LH", "LJ RJ LJ" },
            longestCombo = new[] { 4, 5, 6 },
            windUp = new[] { 0.55f, 0.5f, 0.45f },
            gap = new[] { new Vector2(0.9f, 1.5f), new Vector2(0.8f, 1.35f), new Vector2(0.7f, 1.2f) },
            blockChance = new[] { 0.2f, 0.25f, 0.3f },
            slipChance = new[] { 0.3f, 0.38f, 0.45f },
            counterChance = new[] { 0.5f, 0.6f, 0.7f },
            knockdownAt = new[] { 7f, 8f, 9f },
            followWindUp = 0.38f,
            travelTimes = 0.8f,
            recover = 0.05f,
            haymakerFrom = 1,
            haymakerWindUp = 1.05f,
            defenceRest = 0.35f,
            feintEvery = new Vector2(1.5f, 3.5f),
            tauntEvery = new Vector2(9f, 14f),
            guard = GuardKind.Low,
            weave = 12f,
            // (Its roll at the ends of a weave lowers the head too: this is the U of its bob and weave.)
            duck = 0.12f,
            weaveSpeed = new Vector2(0.7f, 1.4f),
            circle = 40f,
            circleSpeed = 75f,
            circleEvery = new Vector2(0.9f, 2.2f),
            pivot = true,
            stepIn = 0.08f,
            stayOut = 0.12f,
            moveSpeed = 2.6f,
            footSmooth = 0.22f,
            sideEvery = new Vector2(6f, 10f),
            sideAngle = 55f,
            sidePunches = new[] { 4, 5, 6 },
            stamina = 10,
            breathSeconds = 2f,
            candyTimes = 3,
            bounce = 0.03f,
            bouncesPerSecond = 2.3f,
            shuffle = true,
            glow = new Color(1f, 0.02f, 0f, 1f),
        };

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

        [Header("Its defence (its level says how often)")]
        [Tooltip("A fist this fast (m/s) coming at its head within Notice Distance of it is a punch it sees.")]
        [Min(0.5f)] [SerializeField] private float noticeSpeed = 1f;
        [Min(0.1f)] [SerializeField] private float noticeDistance = 0.5f;
        [Min(0.1f)] [SerializeField] private float blockSeconds = 0.45f;
        [Tooltip("A slip: degrees it leans to the side (or back), and for how long.")]
        [SerializeField] private float slipSide = 13f;
        [SerializeField] private float slipBack = 12f;
        [Min(0.1f)] [SerializeField] private float slipSeconds = 0.42f;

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

        // One punch of a combination: the move, and its hand (-1 left, 1 right, 0 the other one from the last).
        private struct Step
        {
            public Move move;
            public int hand;
        }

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
                    rangeWant = style.stayOut;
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
            combos = Read(style.combos);
            counters = Read(style.counters);
            breath = StaminaMax;
            winded = false;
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
            if ((mode == Mode.Open || mode == Mode.Taunt || mode == Mode.LowGuard) && Time.time >= modeUntil)
                mode = fighting ? Mode.Guard : Mode.Waiting;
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
                if (!slipHit) MaybeCounter();
            }
            // A counter it meant to throw is dropped once it's out of its guard (opened, knocked down, the bell).
            if (mode != Mode.Guard) quickNext = false;
            if (building || mode == Mode.Down || !fighting) return;
            // Walked past as it winds up (out of the player's view; a side attack's well behind them): that punch is
            // called off, and it squares up again.
            if (mode == Mode.WindUp && Mathf.Abs(bearingNow) > (Time.time < sideUntil ? 100f : 75f))
            {
                StopAttack();
                mode = Mode.Guard;
                nextActionAt = Time.time + 0.3f;
            }
            Defend(e);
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
                for (int i = 0; i < steps; i++)
                {
                    Spring(ref headOff, ref headVel, Vector3.zero, headSpring, h);
                    Spring(ref headTilt, ref headTiltVel, Vector3.zero, headSpring, h);
                    Spring(ref rock, ref rockVel, Vector3.zero, bodySpring, h);
                    // A slip is quick and sure: no wobble.
                    slipVel += ((slipWant - slip) * (22f * 22f) - slipVel * (2f * 0.9f * 22f)) * h;
                    slip += slipVel * h;
                }
                headOff = Vector3.ClampMagnitude(headOff, headMost.x);
                headTilt = Vector3.ClampMagnitude(headTilt, headMost.y);
                rock = Vector3.ClampMagnitude(rock, 30f);
                ApplyBody();
                ApplyHead();
            }
            if (down) return;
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
                    var target = GloveTarget(g);
                    bool blocking = Time.time < g.blockUntil;
                    // Snapping into the way of a punch: much quicker, no wobble.
                    var spring = blocking ? new Vector2(7f, 0.85f) : gloveSpring;
                    for (int i = 0; i < steps; i++) Spring(ref g.pos, ref g.vel, target, spring, h);
                    // (A spent glove goes dim fast: in a quick combination only the next one glows.)
                    g.glow = Mathf.MoveTowards(g.glow, 0f, dt * 8f);
                    g.size = Mathf.MoveTowards(g.size, 1f, dt * 2f);
                }
                for (int i = 0; i < steps; i++) Spring(ref g.spin, ref g.spinVel, Vector3.zero, new Vector2(2.2f, 0.32f), h);
                g.spin = Vector3.ClampMagnitude(g.spin, 80f);
                g.lastPos = g.pos;
                Show(g);
            }
            // The shoulders after the gloves: they follow where the gloves are now.
            foreach (var sh in shoulders)
            {
                if (sh?.t == null) continue;
                for (int i = 0; i < steps; i++) Spring(ref sh.off, ref sh.vel, Vector3.zero, ShoulderSpring, h);
                sh.off = Vector3.ClampMagnitude(sh.off, 0.12f);
                ApplyShoulder(sh, dt);
            }
        }

        // ---------- Where it stands ----------

        // In front of the player's eyes at Distance (walking round to stay in front of the face; its level may circle off
        // to an angle, step in and out, or dash to the player's side), facing them; planted while it punches (its feet
        // coast to a stop). A shove pushes it back first.
        private void Place(Transform e, float dt)
        {
            bool planted = mode == Mode.WindUp || mode == Mode.Throw;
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
            range = Mathf.MoveTowards(range, !fighting ? 0f : IsOpen ? Mathf.Min(range, 0f) : rangeWant, dt * 0.9f);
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
                float speed = style.moveSpeed * (dashing ? 1.7f : 1f);
                var pos = style.footSmooth > 0f
                    ? Vector3.SmoothDamp(transform.position, target, ref footVel, style.footSmooth * (dashing ? 0.6f : 1f), speed, dt)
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
            if (style.weave <= 0f && style.duck <= 0f)
            {
                weaveNow = Vector2.zero;
                duckNow = 0f;
                return;
            }
            float t = Time.time;
            float speed = Mathf.Lerp(style.weaveSpeed.x, Mathf.Max(style.weaveSpeed.x, style.weaveSpeed.y), Mathf.PerlinNoise(t * 0.35f, weaveSeed));
            // (Half a turn is one weave, side to side.)
            weavePhase += dt * speed * Mathf.PI;
            float most = Mathf.Lerp(0.55f, 1f, Mathf.PerlinNoise(t * 0.27f, weaveSeed + 3.7f)) * weaveShare;
            float s = Mathf.Sin(weavePhase);
            weaveNow = new Vector2(Mathf.Cos(weavePhase) * style.weave * most, 0f);
            duckNow = -s * s * style.duck * most;
        }

        // The boxer's bounce and lean: back as it winds up a haymaker, in as it throws, rocking when open, wiggling as it
        // taunts. (Applied with the springs in Late Update.)
        private void Bob(float dt)
        {
            if (mode == Mode.Down || mode == Mode.Gone || building) return;
            float t = Time.time;
            float bounce = style.bounce;
            float up = Mathf.Sin(t * style.bouncesPerSecond * Mathf.PI * 2f) * bounce;
            float roll = Mathf.Sin(t * style.bouncesPerSecond * Mathf.PI) * 3f;
            float side = 0f;
            float want = lean;
            switch (mode)
            {
                case Mode.WindUp:
                    want = CurrentMove == Move.Haymaker ? -10f : lean - 4f;
                    break;
                case Mode.Throw:
                    want = lean + 10f;
                    break;
                case Mode.Open:
                    want = -6f + Mathf.Sin(t * 9f) * 4f;
                    roll = Mathf.Sin(t * 5f) * 9f;
                    break;
                case Mode.Taunt:
                    roll = Mathf.Sin(t * 11f) * 12f;
                    up *= 2f;
                    // (Its level's foot shuffle: quick little steps from side to side, gloves down.)
                    if (style.shuffle)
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
            body.localRotation = AngleAxis(rock) * Quaternion.Euler(leanNow + slip.y, 0f, bobRoll + slip.x);
            // Its duck squashes the stack (knees bending): the bottom pumpkin stays on the floor, the middle comes down
            // half as far as the head. (Not while it lies in pieces: they're where they fell.)
            if (mode == Mode.Down) return;
            if (bottom != null) bottom.localPosition = bottomRest.pos - Vector3.up * (duckNow / s);
            if (middle != null) middle.localPosition = middleRest.pos - Vector3.up * (duckNow * 0.5f / s);
        }

        // The head's knock on top of the stack's pose: back (root space) and tipped round its neck; its face's own pose on
        // top of that.
        private void ApplyHead()
        {
            if (head == null || body == null) return;
            var inverse = Quaternion.Inverse(body.localRotation);
            head.localPosition = headRest.pos + inverse * (headOff / Mathf.Max(0.01f, scale));
            head.localRotation = inverse * AngleAxis(headTilt) * body.localRotation * headRest.rot *
                                 Quaternion.Euler(headPose.x, 0f, headPose.y);
        }

        // A shoulder on the stack: knocked back by a punch, rolling with its glove (in with a punch, back with a wind-up),
        // shrugging, hunching or drooping with the face.
        private void ApplyShoulder(Shoulder sh, float dt)
        {
            if (body == null) return;
            float t = Time.time;
            var follow = Vector3.zero;
            if (sh.glove != null)
            {
                var away = Quaternion.Inverse(transform.rotation) * (sh.glove.pos - GuardPoint(sh.glove)) / Mathf.Max(0.01f, scale);
                follow = Vector3.ClampMagnitude(away * shoulderFollow.x, shoulderFollow.y);
            }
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
            pose.x *= sh.side;
            sh.pose = Vector3.Lerp(sh.pose, pose, 1f - Mathf.Exp(-14f * dt));
            var inverse = Quaternion.Inverse(body.localRotation);
            sh.t.localPosition = sh.rest.pos + inverse * (sh.off / Mathf.Max(0.01f, scale) + follow) + sh.pose;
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
        }

        // A glove knocked away (and spinning) the way the punch went; the head behind takes some of a punch on its guard.
        private void KnockGlove(Glove g, Vector3 direction, Vector3 at, float s)
        {
            if (g == null) return;
            s = Mathf.Clamp01(s);
            g.vel += direction * (Mathf.Lerp(gloveKnock.x, gloveKnock.y, s) * knockShare);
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

        // A fist coming at its head (fast, close, pointed at it): it blocks (a glove into the way) or slips (leans out of
        // the way), by chance, at most once in Defence Rest; a punch it doesn't take on gets through. Hard and Devil
        // defend while winding up too (with the glove that isn't punching).
        private void Defend(Transform e)
        {
            if ((mode != Mode.Guard && (mode != Mode.WindUp || level == Level.Easy)) || Time.time < nextDefenceAt || e == null) return;
            var face = RestHeadPoint();
            float reach = headRadius * scale + noticeDistance;
            foreach (var fist in Fist.All)
            {
                if (fist == null || !fist.isActiveAndEnabled || !fist.IsFist) continue;
                var v = WorldVelocity(fist);
                if (v.sqrMagnitude < noticeSpeed * noticeSpeed) continue;
                var knuckles = fist.Knuckles;
                var to = face - knuckles;
                if (to.magnitude > reach || Vector3.Angle(v, to) > 28f) continue;
                if (noticed.TryGetValue(fist, out var until) && Time.time < until) continue;
                noticed[fist] = Time.time + 0.5f;
                int r = round - 1;
                float block = Pick(style.blockChance, r, 0.3f);
                float slipping1 = Pick(style.slipChance, r, 0.1f);
                float roll = Random.value;
                if (roll < block) Block(knuckles, face);
                else if (roll < block + slipping1) Slip(knuckles, face);
                else
                {
                    // Not stopping this one: it flinches.
                    flinchUntil = Time.time + flinchSeconds;
                    continue;
                }
                nextDefenceAt = Time.time + style.defenceRest;
                return;
            }
        }

        // The glove on the fist's side snaps into its way, in front of the face.
        private void Block(Vector3 knuckles, Vector3 face)
        {
            float x = Vector3.Dot(knuckles - face, transform.right);
            var g = x >= 0f ? gloves[1] : gloves[0];
            if (g == null || g.free) g = g == null ? null : Other(g);
            if (g == null || g.free) return;
            var way = knuckles - face;
            way = way.sqrMagnitude > 0.0001f ? way.normalized : transform.forward;
            var at = face + way * ((headRadius + gloveRadius * 0.85f) * scale);
            g.blockLocal = transform.InverseTransformPoint(at);
            g.blockUntil = Time.time + blockSeconds;
            ItsBlocks++;
        }

        // Leans away from the fist's side (a straight one: either way), now and then straight back.
        private void Slip(Vector3 knuckles, Vector3 face)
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
            nextFeintAt = Time.time + Every(style.feintEvery);
            if (e == null || Time.time > nextActionAt - 0.4f) return;
            var g = gloves[Random.Range(0, 2)];
            if (g == null || g.free) return;
            var at = e.position - g.pos;
            if (at.sqrMagnitude > 0.0001f) g.vel += at.normalized * 2.2f;
        }

        // ---------- Its punches ----------

        // Its next move: a taunt when it's time, else a combination (one punch is one too): straight back after a block or
        // a slip, from the player's side when its level does side attacks and it's time, else one of its level's.
        private void Act(Transform e)
        {
            if (e == null) return;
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
                nextActionAt = Time.time + 0.25f;
                return;
            }
            if (!quickNext && Time.time >= nextTauntAt)
            {
                mode = Mode.Taunt;
                modeUntil = Time.time + tauntSeconds;
                nextActionAt = modeUntil + 0.4f;
                nextTauntAt = Time.time + Every(style.tauntEvery);
                Play(tauntSound, HeadPoint, volume);
                return;
            }
            bool counter = quickNext;
            quickNext = false;
            // (A side attack only with the breath for all of it, or all its breath if it has less: else it waits till
            // after its rest.)
            int sideCost = Mathf.Min(StaminaMax, Mathf.Max(2, Pick(style.sidePunches, round - 1, 4)));
            bool side = !counter && Time.time >= nextSideAt && (StaminaMax <= 0 || breath >= sideCost);
            if (side) nextSideAt = Time.time + Every(style.sideEvery);
            var steps = counter ? PickCombo(counters) : side ? Flurry() : PickCombo(combos);
            LastCombo = Words(steps);
            pressOn = false;
            routine = StartCoroutine(Attack(steps, counter, side));
        }

        // An attack: a dash to the player's side first (a side attack) or a quick step in (its level's), the punches one
        // after the other (each told by its wind-up's glow), then the gap before the next, and a step off to the other
        // side and back out.
        private IEnumerator Attack(Step[] steps, bool counter, bool side)
        {
            // (Never over before StartCoroutine hands back the routine: Act keeps it, and only a running one is cleared.)
            yield return null;
            var e = Eyes();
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
            else if (!counter && style.stepIn > 0f)
            {
                rangeWant = -style.stepIn;
                yield return new WaitForSeconds(0.15f);
            }

            int r = round - 1;
            Glove last = null;
            for (int i = 0; i < steps.Length; i++)
            {
                // An opening the player made while it stepped in or dashed (a broken guard, body shots) stands; the player
                // turned away from it (past 75 degrees; a side attack, meant to be off their front, past 90): the rest is
                // dropped.
                if (!fighting || mode != Mode.Guard || Mathf.Abs(bearingNow) > (side ? 90f : 75f)) break;
                var move = steps[i].move;
                int hand = steps[i].hand;
                var g = hand < 0 ? gloves[0] : hand > 0 ? gloves[1] : move == Move.Haymaker ? gloves[1] :
                    last != null ? Other(last) : gloves[Random.Range(0, 2)];
                if (g == null || g.t == null) break;
                float w = move == Move.Haymaker ? style.haymakerWindUp : Pick(style.windUp, r, 0.6f) + Slower(move);
                // (A haymaker always has its full tell: it can only be dodged.)
                if (i > 0) w *= move == Move.Haymaker ? 1f : style.followWindUp;
                else if (counter) w *= 0.5f;
                // (Driven from here, so stopping the attack stops the punch too.)
                var punch = Punch(move, g, Mathf.Max(ShortestWindUp, w * quick));
                while (punch.MoveNext()) yield return punch.Current;
                if (mode != Mode.Guard) break;
                last = g;
            }
            EndAttack();
            routine = null;
            if (mode == Mode.Guard)
            {
                var between = Pick(style.gap, r, new Vector2(1f, 2f));
                // Broke the player's guard: it presses on at once.
                float wait = pressOn ? 0.35f : Random.Range(between.x, Mathf.Max(between.x, between.y)) * quick;
                pressOn = false;
                nextActionAt = Mathf.Max(nextActionAt, Time.time + wait);
                // Off the line after punching: it steps round to the other side.
                if (style.pivot) Turn(true);
            }
        }

        // An attack over (or stopped): no side spot (its side angle back within its circle), back out to its level's
        // range.
        private void EndAttack()
        {
            sideUntil = 0f;
            dashing = false;
            if (style != null)
            {
                float most = Mathf.Max(0f, style.circle);
                orbitWant = Mathf.Clamp(orbitWant, -most, most);
            }
            rangeWant = style != null && fighting ? style.stayOut : 0f;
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
                    foreach (var word in line.ToUpperInvariant().Split(new[] { ' ', ',', '-', '+', '/' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var w = word;
                        int hand = 0;
                        if (w.Length > 1 && (w[0] == 'L' || w[0] == 'R'))
                        {
                            hand = w[0] == 'L' ? -1 : 1;
                            w = w.Substring(1);
                        }
                        switch (w)
                        {
                            case "J": steps.Add(new Step { move = Move.Jab, hand = hand }); break;
                            case "H": steps.Add(new Step { move = Move.Hook, hand = hand }); break;
                            case "S": steps.Add(new Step { move = Move.Swing, hand = hand }); break;
                            case "U": steps.Add(new Step { move = Move.Uppercut, hand = hand }); break;
                            case "Y": steps.Add(new Step { move = Move.Haymaker, hand = hand }); break;
                        }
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
        private IEnumerator Punch(Move move, Glove g, float wind)
        {
            attacking = g;
            CurrentMove = move;
            g.free = true;
            g.blockUntil = 0f;
            g.lastPos = g.pos;
            punchStopped = false;
            caughtMet = false;
            mode = Mode.WindUp;
            ThrowAt = Time.time + wind;
            Punches++;
            if (move == Move.Haymaker)
            {
                lastHaymakerAt = Time.time;
                Play(laughSounds, HeadPoint, volume);
            }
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
                g.pos = Vector3.Lerp(from, WindUpPoint(move, g), Smooth(Mathf.Min(1f, k * 1.7f)));
                if (move == Move.Haymaker)
                {
                    g.pos += Random.insideUnitSphere * (0.012f * k * scale);
                    g.size = Mathf.Lerp(1f, haymakerGloveSize, k);
                }
                g.glow = k * k * (move == Move.Haymaker ? 1.5f : 1f);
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
            var side = transform.right * g.side;
            if (!punchStopped) Play(whooshSounds, start, volume * 0.8f);
            float flight = Mathf.Max(0.05f, style.travelTimes * move switch
            {
                Move.Hook => travel.y,
                Move.Uppercut => travel.z,
                Move.Haymaker => travel.w,
                Move.Swing => swingTravel,
                _ => travel.x,
            });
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
                    Score(-(move == Move.Haymaker ? haymakerCost : hitCost), "hit");
                    // A small jolt (a bug's bite), a haymaker more; never cutting a stronger shake short.
                    ViewShake.Send(move == Move.Haymaker ? ViewShake.Med : ViewShake.Small);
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
                        Open(outcome == Outcome.Parried ? openSeconds.y : openSeconds.z, false);
                    break;
                case Outcome.Dodged:
                    Dodges++;
                    // Nothing there: it carries on past, off balance, and springs back.
                    g.vel = going * 0.6f;
                    bool big = move == Move.Haymaker;
                    Open(big ? openSeconds.w : openSeconds.x, big);
                    if (big) Play(fallSounds, HeadPoint, volume * 0.5f);
                    break;
            }
            // Each punch costs it one of its stamina, a dodged one two (missing tires it).
            Tire(outcome == Outcome.Dodged ? 2f : 1f);
            PunchEnded?.Invoke(move, outcome);
            if (mode == Mode.Throw)
            {
                mode = Mode.Recover;
                yield return new WaitForSeconds(style.recover);
                if (mode == Mode.Recover) mode = fighting ? Mode.Guard : Mode.Waiting;
            }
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
                });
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
            nextActionAt = modeUntil + 0.35f;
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
            // way passes it on (a hook brushing the shoulder still lands on the jaw).
            if (p.By != null)
            {
                if (lastBy.TryGetValue(p.By, out var last) &&
                    ((p.Stroke != 0 && p.Stroke == last.stroke && Time.time - last.at < 0.35f) || Time.time - last.at < 0.12f))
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
                    if (g != null && Time.time < g.blockUntil) MaybeCounter();
                    if (p.Speed >= guardBreakSpeed && (mode == Mode.Guard || mode == Mode.Recover) && g != null && !g.free)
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
                    // (Winded, a head hit is a plain one once the opening it was in is over: its rest is the player's
                    // breather, not a jackpot.)
                    bool counter = mode == Mode.Open || mode == Mode.Taunt || mode == Mode.WindUp || mode == Mode.Throw ||
                                   mode == Mode.Recover ||
                                   (mode == Mode.LowGuard && (!winded || Time.time < counterUntil));
                    KnockHead(direction, at, s, scoring && counter ? counterHarder : 1f);
                    if (hit.jiggle != null) hit.jiggle.Hit(Mathf.Lerp(1f, 1.8f, s), by);
                    hurtUntil = Mathf.Max(hurtUntil, Time.time + Mathf.Lerp(hurtFaceSeconds.x, hurtFaceSeconds.y, scoring && counter ? 1f : s));
                    if (hitEffect != null) EffectPool.Play(hitEffect, at, hitEffectSize * scale * Mathf.Lerp(0.7f, 1.2f, s));
                    Play(hitSounds, at, volume * Mathf.Lerp(0.4f, 1f, s));
                    if (((scoring && counter) || s >= 0.45f) && Time.time - lastHurtAt >= hurtEvery)
                    {
                        // A good one: it grunts.
                        lastHurtAt = Time.time;
                        Play(hurtSounds, HeadPoint, volume);
                    }
                    if (slipping) slipHit = true;
                    if (!scoring) return;
                    if (mode == Mode.WindUp && s >= 0.3f)
                    {
                        // Caught winding up by a real punch (about 3.4 m/s on; a tap still scores): that punch is off,
                        // and it reels.
                        StopAttack();
                        Open(0.7f, false);
                    }
                    else if (mode == Mode.Taunt)
                    {
                        mode = Mode.Open;
                        modeUntil = Time.time + 0.6f;
                        nextActionAt = modeUntil + 0.35f;
                    }
                    HeadHits++;
                    if (counter) Counters++;
                    Score((counter ? counterCandies : headCandies) * CandyTimes, counter ? "counter" : "head");
                    // (It hurt it: the damage buzz, as the game's whole-number damage: a punch 1, a hard one 2, a counter
                    // one more.)
                    if (p.By != null) p.By.DamageBuzz((s >= 0.45f ? 2f : 1f) + (counter ? 1f : 0f));
                    daze += (counter ? 2f : 1f) * Mathf.Lerp(0.8f, 1.4f, s);
                    // It hits back sooner after a clean one.
                    if (mode == Mode.Guard) nextActionAt = Mathf.Min(nextActionAt, Time.time + 0.6f);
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
                    if (bodyCandies != 0) Score(bodyCandies * CandyTimes, "body");
                    if (p.By != null) p.By.DamageBuzz(1f);
                    daze += 0.5f * Mathf.Lerp(0.8f, 1.4f, s);
                    if (Time.time - bodyRunSince > 4f)
                    {
                        bodyRunSince = Time.time;
                        bodyRun = 0;
                    }
                    if (++bodyRun >= bodyShotsToDrop && mode == Mode.Guard)
                    {
                        bodyRun = 0;
                        mode = Mode.LowGuard;
                        modeUntil = Time.time + lowGuardSeconds;
                        nextActionAt = modeUntil + 0.3f;
                    }
                    // A body shot takes its breath too.
                    Tire(1f);
                    break;
            }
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
            ShowStars(downSeconds + 0.6f);
            KnockedDown?.Invoke(Knockdowns);
            yield return new WaitForSeconds(downSeconds);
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
            foreach (var sh in shoulders) if (sh != null) sh.off = sh.vel = sh.pose = Vector3.zero;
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
            }
            Puff(transform.position + Vector3.up * (0.6f * scale), 1.2f * scale);
            HideStars();
            // (Angrier, but never more than 20% quicker: it stays at its level.)
            quick = Mathf.Max(0.8f, quick * angrierAfterKnockdown);
            // (Up again with all its breath.)
            breath = StaminaMax;
            routine = null;
            mode = fighting ? Mode.Guard : Mode.Waiting;
            nextActionAt = Time.time + 0.8f;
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
                for (float k = 0f; k < 1f; k += Time.deltaTime / 0.42f)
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
                yield return new WaitForSeconds(0.12f);
            }
            foreach (var g in gloves)
            {
                if (g?.t == null) continue;
                g.t.gameObject.SetActive(true);
                var to = GuardPoint(g);
                var from = to + transform.right * (g.side * 1.2f) + Vector3.up * 0.4f;
                for (float k = 0f; k < 1f; k += Time.deltaTime / 0.3f)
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
            building = false;
            Ready = true;
            mode = fighting ? Mode.Guard : Mode.Waiting;
            routine = null;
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
            if (((mode == Mode.WindUp || mode == Mode.Throw) && CurrentMove == Move.Haymaker) || dashing) return Face.Crazy;
            if (mode == Mode.Taunt || t < laughUntil) return Face.Taunt;
            if (t < crazyUntil) return Face.Crazy;
            if (mode == Mode.Open || t < flinchUntil) return Face.Scared;
            if (mode == Mode.LowGuard || (mode == Mode.Waiting && fought)) return Face.Tired;
            if (fighting && daze >= Pick(style.knockdownAt, round - 1, 8f) * tiredAtDaze) return Face.Tired;
            return Face.Fight;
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

        // Its head's middle without the head's own knock (the guard follows the stack, not the snap).
        private Vector3 RestHeadPoint() => body != null ? body.TransformPoint(faceInBody) : HeadPoint;

        private Vector3 GloveTarget(Glove g) =>
            Time.time < g.blockUntil ? transform.TransformPoint(g.blockLocal) : GuardPoint(g);

        // Where a glove waits: its level's fighting guard (pumping a little, like a boxer's hands), down at the belly
        // (low guard), or out to the side (open, taunting).
        private Vector3 GuardPoint(Glove g)
        {
            var offset = mode switch
            {
                Mode.Open or Mode.Taunt => openGuard,
                Mode.LowGuard => lowGuard,
                Mode.Waiting => restGuard,
                _ => style.guard switch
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
                    local.y += Mathf.Sin(t * 9f + g.side) * 0.06f;
                    break;
                case Mode.Waiting:
                    local.y += Mathf.Sin(t * 2f + g.side * 1.3f) * 0.03f;
                    break;
                default:
                    // (A closed guard pumps less: the gloves are almost touching.)
                    float pump = style.guard == GuardKind.Closed ? 0.5f : 1f;
                    local.y += Mathf.Sin(t * beat * Mathf.PI * 2f + g.side * 1.6f) * 0.018f * pump;
                    local.z += Mathf.Sin(t * beat * Mathf.PI + g.side * 2.1f) * 0.02f * pump;
                    break;
            }
            return RestHeadPoint() + transform.rotation * (local * scale);
        }

        // Where the glove pulls back to before it throws: the tell.
        private Vector3 WindUpPoint(Move move, Glove g)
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
            return RestHeadPoint() + transform.rotation * (local * scale);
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
            g.t.position = g.pos;
            var e = Eyes();
            var at = e != null ? e.position - g.pos : transform.forward;
            if (at.sqrMagnitude < 0.0001f) at = transform.forward;
            // Its stem points half up, half at the player, like a knuckle; turned by any knock.
            g.t.rotation = AngleAxis(g.spin) * Quaternion.LookRotation(at.normalized, Vector3.up) * Quaternion.Euler(45f, 0f, 0f);
            g.t.localScale = g.restScale * g.size;
            Tint(g);
        }

        // Its glow (its level's colour) over its skin, which fades as it glows.
        private void Tint(Glove g)
        {
            if (g?.mat == null) return;
            // (Winded: its gloves' rest glow goes out; a punch's tell is never touched.)
            var colour = glowColour.a > 0f ? glowColour : style.glow;
            g.mat.SetColor(EmissionId, colour * (Mathf.Max(g.glow, winded ? 0f : glowAtRest) * glowStrength));
            var skin = g.skin * (1f - glowHidesSkin * Mathf.Clamp01(g.glow));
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
