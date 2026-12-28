using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Inventory;
using Game.Leveling;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The nesting pumpkin bonus round (Bonus_Round). The Play Bonus Round action makes it when the player earned it,
    /// together with the bonus stage (e.g. --Bedroom--MiniGame--: the field and the pumpkin chest):
    /// - punching the stage's chest open lets the giant laughing pumpkin out (Giant Times the start pumpkin's size). It
    ///   grows out of the chest, throwing the player clear if they stand where it grows, and the countdown (Seconds)
    ///   starts at once;
    /// - every pumpkin broken bursts, drops its candies (its Enemy Hit Damage gives the EXP), adds Bonus Seconds to the
    ///   countdown, and the next one inside it pops out where it was: smaller (Shrink Each less than the one before)
    ///   but tougher (more health, less jiggle; the giant jiggles most), down to the last one (Count);
    /// - every pumpkin broken gives the player Helmet Seconds more of the invisible Candy Helmet (a timed buff that stacks:
    ///   every candy around flies to their head, even ones still coming out of the pumpkin);
    /// - all of them broken: fireworks go up beyond where the last one burst (Win Fireworks), in front of the player;
    /// - when they're all broken or time's up (the one left blows up, throwing the player back) the player keeps what they got: the helmet eats
    ///   every candy left, then the round is over (Finished) and Play Bonus Round goes on. The Bonus Board shows how many
    ///   punches the pumpkins took and how many were perfect jabs, with the player's leaderboard (saved, Bonus Scores).
    /// A player earns it in a stage by killing every enemy before taking the Yellow Seed: the Watch Bonus Round action
    /// (in the stage's enemy-wave state) notes the seeds and the enemies; Play Bonus Round asks Earned.
    /// Tower Start (user, 2026-12-03, option A "Totem"; on): instead of one at a time, the pumpkins stand stacked up as a
    /// tower from the start, the giant at the bottom and each one smaller sitting on the one below, its green stem inside. Only
    /// the bottom one can be hurt (it glows); break it and the rest hangs a moment, then drops straight down (no push), and
    /// the one that landed is the next bottom. A witch hat (Tower Hat) sits on the top one; every floor broken, it drops to
    /// the floor and one hit pops it: Hat Candies Each of every candy kind, then the fireworks.
    /// </summary>
    [DisallowMultipleComponent]
    // After everything's LateUpdate (the pumpkins' Jiggle), so the tower's floors sit on where the stems are this frame.
    [DefaultExecutionOrder(100)]
    public class BonusRound : MonoBehaviour, IBonusGame
    {
        [Header("Stage")]
        [Tooltip("The sky over the field while the round is on (Bonus_Stage_Sky: the picture puzzle's stars, clouds and dust, " +
                 "for out in the open). Empty: none.")]
        [SerializeField] private GameObject stageSky;

        [Header("Start")]
        [Tooltip("Seconds the giant takes to burst out of the chest (it shoots up, swells past its size and lands wobbling).")]
        [Min(0.05f)]
        [SerializeField] private float growSeconds = 0.45f;
        [Tooltip("A pumpkin coming where the player stands throws them clear of it: this high, in metres. 0 = no throw.")]
        [Min(0f)]
        [SerializeField] private float launchHeight = 1.2f;
        [Tooltip("... landing this far clear of the pumpkin's side, in metres.")]
        [Min(0f)]
        [SerializeField] private float launchMargin = 1f;
        [Tooltip("The giant bursting out shoves the player back if they're within this many metres of its side (inside it: " +
                 "thrown clear as above).")]
        [Min(0f)]
        [SerializeField] private float giantPushReach = 2f;
        [Tooltip("... this high (x) and at least this far (y), in metres. Their Toughness doesn't cut it.")]
        [SerializeField] private Vector2 giantPush = new(0.7f, 2.5f);
        [Tooltip("Off (user, 2026-12-03: \"remove the push from new pumpkins when they drop down\"): every pumpkin after the " +
                 "giant comes out without pushing the player or the burst pieces lying there. One that would come where the " +
                 "player stands comes out right beside them instead (Clear Of Player). On: the old shove below.")]
        [SerializeField] private bool newOnesPush;
        [Tooltip("Only with New Ones Push on. Every pumpkin after the giant pops out and shoves a player near it back a bit " +
                 "(user, 2026-10-30): within this many metres of its side (inside it: thrown clear as above). 0 = no shove.")]
        [Min(0f)]
        [SerializeField] private float popPushReach = 1.5f;
        [Tooltip("... this high (x) and at least this far (y), in metres. Their Toughness doesn't cut it.")]
        [SerializeField] private Vector2 popPush = new(0.3f, 1.5f);
        [Tooltip("New Ones Push off: a pumpkin that would come where the player stands comes out beside them instead, its " +
                 "side this many metres from their body.")]
        [Min(0f)]
        [SerializeField] private float clearOfPlayer = 0.15f;
        [Tooltip("... and kept on the stage: its side at most this many metres from the stage's middle (the bedroom floor " +
                 "is 9.4 x 9.1 m).")]
        [Min(0.5f)]
        [SerializeField] private float stageReach = 4f;

        [Header("Pumpkins")]
        [Tooltip("The giant, the first one (Nesting_Pumpkin_1): the stage's chest makes it.")]
        [SerializeField] private NestingPumpkin giant;
        [Tooltip("Every pumpkin after the giant (Nesting_Pumpkin_2): each pops out where the last one broke.")]
        [SerializeField] private NestingPumpkin smaller;
        [Tooltip("The start pumpkin (StartGamePumpkin): the giant is Giant Times its size.")]
        [SerializeField] private GameObject startPumpkin;
        [Min(0.1f)]
        [SerializeField] private float giantTimes = 1.3f;
        [Tooltip("How many pumpkins there are: the giant and the ones inside it.")]
        [Min(1)]
        [SerializeField] private int count = 9;
        [Tooltip("Each pumpkin is this much smaller than the one before (0.1 = 10%: 100%, 90%, 81%, 73% ...).")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float shrinkEach = 0.1f;
        [Tooltip("The giant's health. The smaller, the tougher: each one after it has Tougher Per Pumpkin of this more.")]
        [Min(1f)]
        [SerializeField] private float giantHealth = 70f;
        [Tooltip("Each pumpkin has this share of the giant's health more than the one before (0.125 = +12.5%: 70, 79, " +
                 "88 ... 140 for the 9th).")]
        [Range(0f, 1f)]
        [SerializeField] private float tougherPerPumpkin = 0.125f;
        [Tooltip("The giant's Toughness (its Enemy Hit Damage's: hits count as this many times weaker, so fewer are hard " +
                 "ones that do double).")]
        [Min(0.1f)]
        [SerializeField] private float giantToughness = 1f;
        [Tooltip("Each pumpkin has this much more Toughness than the one before, on top of its health (user, 2026-10-30): " +
                 "0.25 = 1, 1.25, 1.5 ... 3 for the 9th.")]
        [Range(0f, 1f)]
        [SerializeField] private float toughnessPerPumpkin = 0.25f;
        [Tooltip("How much the giant jiggles when hit (1 = as its Jiggle is set; more = wobblier).")]
        [Min(0f)]
        [SerializeField] private float giantJiggle = 1.6f;
        [Tooltip("The giant itself (the first) jiggles this many times more on top (the ones inside it don't).")]
        [Min(0f)]
        [SerializeField] private float giantExtraJiggle = 1.5f;
        [Tooltip("... and each one after it jiggles this share of the giant's jiggle less (0.09 = 100%, 91%, 82% ...).")]
        [Range(0f, 0.3f)]
        [SerializeField] private float stifferPerPumpkin = 0.09f;
        [Tooltip("Candies each pumpkin drops (the last one: Last Candies).")]
        [Min(0)]
        [SerializeField] private int candiesEach = 3;
        [Min(0)]
        [SerializeField] private int lastCandies = 15;
        [Tooltip("EXP each pumpkin gives (the last one: Last Exp).")]
        [Min(0)]
        [SerializeField] private int expEach = 3;
        [Min(0)]
        [SerializeField] private int lastExp = 25;
        [Tooltip("The last one's laugh pitch; they go up to it from the giant's 1.")]
        [Range(0.5f, 2f)]
        [SerializeField] private float lastPitch = 1.6f;
        [Tooltip("Seconds between a pumpkin breaking and the next one popping out where it was.")]
        [Min(0f)]
        [SerializeField] private float nextPumpkinDelay = 0.8f;
        [Tooltip("One of these, picked at random, per candy.")]
        [SerializeField] private GameObject[] candies = System.Array.Empty<GameObject>();
        [Tooltip("How hard the candies pop up out of a broken pumpkin (metres per second). Candies break on a hard " +
                 "landing, so keep it low.")]
        [Min(0f)]
        [SerializeField] private float candyLaunchSpeed = 2.2f;

        [Header("Tower start")]
        [Tooltip("On (user, 2026-12-03, option A \"Totem\"): the pumpkins stand stacked up as a tower from the start, one " +
                 "per floor, each sitting on the one below with its green stem inside. Only the bottom one can be hurt (it glows); " +
                 "break it and the rest drops straight down, and the one that landed is the next bottom. The values below " +
                 "are used instead of Giant Times, Count, Shrink Each, Tougher Per Pumpkin, Toughness Per Pumpkin, " +
                 "Candies Each, Exp Each and Bonus Seconds. Off: the old way (one at a time, each popping out where the " +
                 "last one broke).")]
        [SerializeField] private bool towerStart = true;
        [Tooltip("How many floors (pumpkins) the tower has (user, 2026-12-03: 6).")]
        [Min(1)]
        [SerializeField] private int towerFloors = 6;
        [Tooltip("The bottom one's size: this many times the start pumpkin's (1.02 = 1.55, 1.7 m wide and 1.4 m tall; " +
                 "the old way's giant is Giant Times 1.3).")]
        [Min(0.1f)]
        [SerializeField] private float towerTimes = 1.02f;
        [Tooltip("Each floor is this much smaller than the one under it (0.14 = 14%; 6 floors: 4.5 m tall). Nothing hangs " +
                 "over the one below, so it all drops straight down.")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float towerShrink = 0.14f;
        [Tooltip("The bottom floor's health (user 2026-12-04: \"at least 300 good punches to break all floors\" = 40; " +
                 "user 2026-12-07: total +70% = 68, 510 for all 6; a normal punch takes 1, a hard one 2, red hands 1 more, " +
                 "a bare fist always 1. It was the giant's 70, rising to 158, 683 for all 6). Giant Health is the old way's.")]
        [Min(1f)]
        [SerializeField] private float towerHealth = 68f;
        [Tooltip("Each floor up has this share of the bottom one's health more than the one under it (0.1 with 68: 68, " +
                 "75, 82, 88, 95, 102 = 510 for 6 floors).")]
        [Range(0f, 1f)]
        [SerializeField] private float towerHealthEach = 0.1f;
        [Tooltip("... and this much more Toughness than the one under it (0.1: 1, 1.1 ... 1.5; it was 0.5, up to 3.5). " +
                 "Every punch still counts; Toughness only decides how many are hard ones that do double.")]
        [Range(0f, 2f)]
        [SerializeField] private float towerToughnessEach = 0.1f;
        [Tooltip("Candies each floor drops (the top one: Last Candies). 6 floors: 5 x 6 + 15 = 45 (and the hat's).")]
        [Min(0)]
        [SerializeField] private int towerCandiesEach = 6;
        [Tooltip("EXP each floor gives (the top one: Last Exp). 6 floors: 5 x 6 + 25 = 55.")]
        [Min(0)]
        [SerializeField] private int towerExpEach = 6;
        [Tooltip("Seconds added for every floor broken (user 2026-12-04: a time bonus for each broken floor, and the whole " +
                 "round 90 s at the most: Seconds 30 + 5 floors x 12 = 90; the 6th floor's bonus comes after the last " +
                 "break). At 2.5 punches a second that's ~220 punches, so 300 health needs red hands part of the time. " +
                 "User 2026-12-15 (\"gives too much times\"; their run: 5 floors in 32 s, 58 s left): Seconds 20 + 6 a " +
                 "floor, about 12 s spare at their pace.")]
        [Min(0f)]
        [SerializeField] private float towerBonusSeconds = 6f;
        [Tooltip("How much the bottom one jiggles when hit, as a share of the old way's (the floors above sway with it).")]
        [Range(0f, 1f)]
        [SerializeField] private float towerJiggle = 0.6f;
        [Tooltip("Seconds the floors hang in the air after the bottom one breaks...")]
        [Min(0f)]
        [SerializeField] private float towerHang = 0.25f;
        [Tooltip("... then the seconds they take to drop down. They wait while the player stands where they'd land.")]
        [Min(0.05f)]
        [SerializeField] private float towerDropSeconds = 0.35f;
        [Tooltip("The bottom one (the one that can be hurt) glows this colour, pulsing. Black: no glow.")]
        [SerializeField] private Color liveGlow = new(0.5f, 0.3f, 0.08f, 1f);
        [Tooltip("On (user, 2026-12-03): the floors that can't be hurt yet turn their backs to the player (and keep them " +
                 "turned as the player walks round); the next one turns round to face the player as it hangs and drops. " +
                 "Off: they all face the player.")]
        [SerializeField] private bool waitingFaceAway = true;
        [Tooltip("On (user, 2026-12-03): room lights over the tower's middle (the bedroom ceiling lamp at 2.7 m, the Sky " +
                 "Light at 5 m) would blow the pumpkin tops out, so while the tower stands they're lifted this many metres " +
                 "above its top pumpkin and brightened so the floor round the tower stays as lit; they come down as the " +
                 "tower does and are put back when the round ends. 0: leave the lights where they are.")]
        [Min(0f)]
        [SerializeField] private float liftLightsAbove = 3f;
        [Tooltip("A witch hat on the top pumpkin (user, 2026-12-03: \"Put a witch hat on the top of the 6th floor Pumpkin, " +
                 "break all 6 floors and 1 hit on that hat drop 12 candies each kind\"): Tower_Witch_Hat. It rides on the top " +
                 "one (no hits); every floor broken, it drops to the floor and glows; one hit from the player pops it. Empty: " +
                 "no hat.")]
        [SerializeField] private GameObject towerHat;
        [Tooltip("Candies of each kind (every one in Candies) the hat pops out: 12 x 6 kinds = 72.")]
        [Min(0)]
        [SerializeField] private int hatCandiesEach = 12;
        [Tooltip("Played when the hat pops (magic_hat_spit_card).")]
        [SerializeField] private AudioClip hatPopSound;
        [Tooltip("The hat pops by itself (candies and all) if it isn't hit in this many seconds, so the stage always goes on.")]
        [Min(1f)]
        [SerializeField] private float hatWaitSeconds = 60f;
        [Tooltip("The hat's pulsing glow while it waits on the floor to be hit (black = none). Brighter reads more " +
                 "orange than black.")]
        [SerializeField] private Color hatGlow = new(0.3f, 0.18f, 0.05f, 1f);
        [Tooltip("The countdown sign floats beside the tower (on the player's right, a little behind it), this high above " +
                 "the floor, in metres.")]
        [Min(0.5f)]
        [SerializeField] private float towerSignHeight = 2.2f;

        [Header("Time")]
        [Tooltip("The countdown, in seconds. It starts the moment the giant comes out.")]
        [Min(1f)]
        [SerializeField] private float seconds = 30f;
        [Tooltip("Seconds added for every pumpkin broken.")]
        [Min(0f)]
        [SerializeField] private float bonusSeconds = 3f;
        [Tooltip("Played when seconds are added.")]
        [SerializeField] private AudioClip bonusSound;
        [Tooltip("The countdown blinks red and ticks for this many last seconds.")]
        [Min(0f)]
        [SerializeField] private float warnSeconds = 10f;
        [SerializeField] private AudioClip tickSound;
        [Range(0f, 1f)]
        [SerializeField] private float tickVolume = 0.6f;

        [Header("Candy Helmet")]
        [Tooltip("Seconds of the Candy Helmet (the candy vacuum: every candy around flies into the player's mouth) each " +
                 "pumpkin broken gives. They add up: two pumpkins quickly one after the other, 10 s. 0 = none.")]
        [Min(0f)]
        [SerializeField] private float helmetSeconds = 5f;
        [Tooltip("Played when the helmet comes on (not when a pumpkin only adds to it).")]
        [SerializeField] private AudioClip helmetSound;

        [Header("Countdown sign")]
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("How high above the pumpkin's top the sign floats (metres); it comes down as they get smaller.")]
        [SerializeField] private float signAbove = 0.9f;
        [Tooltip("The lowest the sign goes (metres above the floor).")]
        [SerializeField] private float signLowest = 2.6f;
        [Tooltip("The sign's size (metres per panel pixel).")]
        [Min(0.0001f)]
        [SerializeField] private float signScale = 0.007f;

        [Header("End")]
        [Tooltip("At the end the helmet eats every candy left before the stage goes on: for this many seconds at the most.")]
        [Min(0f)]
        [SerializeField] private float candyWaitSeconds = 20f;
        [Tooltip("A puff where things appear and go, e.g. Smoke_Blast.")]
        [SerializeField] private GameObject puffEffect;
        [Tooltip("Seconds the board shows when the round is over: the punches the pumpkins took, the perfect jabs and the " +
                 "player's leaderboard (saved, see Bonus Scores). 0 = no board (the round still goes on the leaderboard).")]
        [Min(0f)]
        [SerializeField] private float boardSeconds = 12f;

        [Header("All broken: fireworks")]
        [Tooltip("Fireworks that go up when every pumpkin is broken (Firework_Big); none when time runs out.")]
        [SerializeField] private GameObject winFireworks;
        [Min(0.1f)]
        [SerializeField] private float fireworkScale = 1f;
        [Tooltip("How far beyond the last pumpkin (seen from the player) they go up, and how far to each side, in metres.")]
        [SerializeField] private Vector2 fireworkSpread = new(2.5f, 2.2f);

        [Header("Time's up: the pumpkin left blows up")]
        [Tooltip("Particle effects where it blows up (the grenades': Flash_round_yellow, Hit_Blast, Smoke_Blast).")]
        [SerializeField] private GameObject[] blastEffects = System.Array.Empty<GameObject>();
        [Tooltip("Size of the blast effects per metre of the pumpkin's size.")]
        [Min(0f)]
        [SerializeField] private float blastEffectSize = 1.2f;
        [SerializeField] private AudioClip blastSound;
        [Range(0f, 1f)]
        [SerializeField] private float blastVolume = 1f;
        [Tooltip("A player this close to it (metres, from its side) is thrown...")]
        [Min(0f)]
        [SerializeField] private float blastReach = 6f;
        [Tooltip("...this high (metres)... Half what it was (1.6 m, 4 m away; user, 2026-10-29: \"push the Player less, " +
                 "with 50% force\").")]
        [Min(0f)]
        [SerializeField] private float blastHeight = 0.8f;
        [Tooltip("...and this far away from it (metres). Their Toughness doesn't cut it.")]
        [Min(0f)]
        [SerializeField] private float blastDistance = 2f;
        [Tooltip("How fast its pieces fly off, in metres per second.")]
        [Min(0f)]
        [SerializeField] private float blastPush = 7f;

        private static readonly Color SignColor = new(1f, 0.82f, 0.25f, 1f);
        private static readonly Color WarnColor = new(1f, 0.25f, 0.2f, 1f);
        private static readonly Color BonusColor = new(0.45f, 1f, 0.45f, 1f);
        private const float PanelWidth = 220f;
        private const float PanelHeight = 110f;
        // Seconds a broken pumpkin gets to burst by itself before it's taken away.
        private const float BurstWait = 3f;
        // The candy fountain: ring radius and height (metres) and the time between candies (seconds).
        private const float CandyRing = 0.35f;
        // ... as wide as the pumpkin that broke (its scale times this), so they land clear of the next one.
        private const float CandyRingPerSize = 0.55f;
        // Half a nesting pumpkin's width per unit of its size (the start pumpkin's mesh), in metres.
        private const float RadiusPerSize = 0.53f;
        // Smallest share of the giant's size a pumpkin can have, and of its jiggle.
        private const float SmallestShare = 0.05f;
        private const float MinJiggle = 0.1f;
        private const float BiggestPuff = 3.5f;
        // The start pumpkin's burst pieces (Nesting_Pumpkin_N > pumpkin_Start > pumpkin_0_drop).
        private const string PiecesName = "pumpkin_0_drop";
        private const string CandyName = "Candy_";
        private const float CandyHeight = 0.3f;
        private const float CandyGap = 0.08f;
        // How far from the pumpkins the candies left at the end are looked for, in metres.
        private const float CandyReach = 15f;
        private const float PopSeconds = 1.6f;
        // The camera shake of a blast that doesn't throw the player (one that does shakes by itself).
        private const string BlastShake = "ShakeBigger";
        // The longest a throw clear of a pumpkin goes through it, in seconds.
        private const float ThrowSeconds = 3f;
        private const float DefaultBodyRadius = 0.25f;
        // The tower: the start pumpkin's mesh (pumpkin_0, in its own space; measured 2026-12-03): the seat round the foot of
        // its green stem, and the middle of its bottom. A floor's bottom middle sits on the seat of the one below, the stem
        // going up inside it (user, 2026-12-03: "make the upper Pumpkin sit lower, the green stem inside the above
        // pumpkin"): its flat bottom rests on the shoulders round the stem (they touch at 0.354; 0.35 = about 1 cm in, so
        // no gap shows). The stem's tip is at 0.4604, its foot at 0.352.
        private static readonly Vector3 StemSeat = new(0.0073f, 0.350f, 0.0053f);
        private static readonly Vector3 BottomPoint = new(-0.0034f, 0.0068f, -0.0059f);
        // The floors pop on one after another once the giant is out: this far apart and this quick, in seconds.
        private const float FloorPopGap = 0.15f;
        private const float FloorPopSeconds = 0.25f;
        // A waiting floor leans this share of the lean of the one under it (when that one wobbles), and turns (its back, or
        // its face, to the player: Waiting Face Away) this many degrees a second. The one dropping turns round to face the
        // player this fast (180 degrees in 0.45 s, about as long as it hangs and drops).
        private const float FloorLean = 0.6f;
        private const float FloorTurn = 120f;
        private const float TurnRoundSpeed = 400f;
        // A floor landing wobbles this hard (1 = a hit's), with a puff this big per size.
        private const float LandingWobble = 1.5f;
        private const float LandingPuff = 0.8f;
        // Time's up: the floors still waiting burst this many seconds apart.
        private const float FloorBurstGap = 0.15f;
        // The sign beside the tower: this far from its side (plus half the sign) and this far behind its middle (seen from
        // the player), in metres, so a player punching the bottom one sees it about 45 degrees to their right.
        private const float TowerSignGap = 0.1f;
        private const float TowerSignBack = 0.4f;
        // Lifting lights (Lift Lights Above): a light is in the tower's way when it's a point light this close to the tower's
        // middle (flat) that lights a room (range at least this; the player's own little lights are smaller). Lifted, it
        // lights the floor this far from the middle as it did (brighter, as it's higher). Up and down this fast, in metres
        // a second. The top of a pumpkin is its stem's tip (pumpkin_0 mesh space).
        private const float LightReach = 1.5f;
        private const float RoomLightRange = 6f;
        private const float LightMatchDistance = 1.5f;
        private const float LightUpSpeed = 6f;
        private const float LightDownSpeed = 2f;
        private static readonly Vector3 StemTip = new(0.0073f, 0.4604f, 0.0053f);
        // The witch hat: where it sits on the top pumpkin (pumpkin_0 mesh space: Witch_Hat was made for Pumpkin_3's same body;
        // 0.08 higher than there it rests on top, the stem inside and the face clear), the hit that counts (metres a
        // second), its hop when hit (seconds, metres) and the time between its candies (seconds).
        private static readonly Vector3 HatSeat = new(0f, 0.08f, 0f);
        private const float HatHitSpeed = 1f;
        private const float HatHopSeconds = 0.35f;
        private const float HatHop = 0.35f;
        private const float HatCandyGap = 0.05f;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");

        /// <summary>The round running now (a pumpkin the stage's chest makes asks it, see TakeGiant).</summary>
        public static BonusRound Running { get; private set; }

        /// <summary>The round is over (all broken or out of time) and the candies are eaten: Play Bonus Round goes on.</summary>
        public bool Finished { get; private set; }

        /// <summary>Pumpkins broken so far.</summary>
        public int Broken { get; private set; }

        /// <summary>Punches the pumpkins took during the countdown (a punch's flying fists count once).</summary>
        public int Punches { get; private set; }

        /// <summary>... and how many of them were perfect jabs (see Fist's Perfect Jab).</summary>
        public int PerfectJabs { get; private set; }

        /// <summary>Seconds left on the countdown.</summary>
        public float TimeLeft => timeLeft;

        /// <summary>The soft spot on the bottom one (null: Stage Trials has it off).</summary>
        public TowerWeakSpot WeakSpot => weakSpot;

        /// <summary>How many pumpkins this round has (the tower's floors with Tower Start on).</summary>
        public int PumpkinCount => Mathf.Max(1, towerStart ? towerFloors : count);

        /// <summary>The tower start is on: the pumpkins stand stacked up from the start.</summary>
        public bool TowerStart => towerStart;

        private RectTransform sign;
        private TMP_Text signText;
        private TMP_Text popText;
        private float popUntil;
        private float popFor = 1f;
        private float flashUntil;
        private AudioSource voice;
        private Transform head;
        private NestingPumpkin current;
        // The pumpkin there now: its candies and size (kept, as it can be gone the moment it breaks).
        private int currentCandies;
        private float currentSize = 1f;
        // Where the pumpkins are (where the giant came out, then where the last one broke).
        private Vector3 spot;
        // The colliders of the candies dropped so far (gone ones are cleared now and then).
        private readonly List<Collider> liveCandies = new();
        // Candy fountains still going.
        private int fountains;
        private float timeLeft;
        private int lastTick = -1;
        private float signY;
        // Punches count while the countdown runs; the strokes already counted.
        private bool counting;
        private readonly HashSet<int> countedStrokes = new();
        // The tower's floors still waiting, the lowest first (the bottom one, the one that can be hurt, is 'current').
        private readonly List<NestingPumpkin> floors = new();
        // The lowest waiting floor hangs or drops (the one under it broke): it stays where the drop puts it.
        private bool hanging;
        // ... and a new bottom is on its way (nothing to break meanwhile).
        private bool dropping;
        private Vector3 signAt;
        private bool signPlaced;
        // The bottom one's glow: its renderer and its own emission.
        private MaterialPropertyBlock glowBlock;
        private Renderer glowing;
        private Color glowFrom;
        // Lights lifted out of the tower's way: where each belongs (local), its own brightness and range (as anything else,
        // e.g. a lamp's flicker, sets them), the ones last given and how far it's lifted now.
        private sealed class LiftedLight
        {
            public Light Light;
            public Vector3 Home;
            public float BaseIntensity, BaseRange, GivenIntensity, GivenRange, Lift;
        }
        private readonly List<LiftedLight> lifted = new();
        // From the tower's build till the countdown ends.
        private bool towerUp;
        // The witch hat: riding on the top pumpkin, then loose (dropping, then waiting for its hit), then popped (gone).
        private GameObject hat;
        private Renderer hatLook;
        private Collider[] hatParts = System.Array.Empty<Collider>();
        private bool hatLoose;
        private bool hatWaiting;
        private bool hatHit;
        // The bottom one's soft spot (Stage Trials; null: off), whether the bottom one just dropped, and the floor's punches
        // so far (Stage Log).
        private TowerWeakSpot weakSpot;
        private bool justLanded;
        private int floorPunches;

        // ---------- Earning it (the Watch Bonus Round and Play Bonus Round actions) ----------

        private static int seedsAtStart = -1;
        private static int aliveAtSeed = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            seedsAtStart = -1;
            aliveAtSeed = -1;
            Running = null;
        }

        /// <summary>A stage's enemy waves start: notes the player's Yellow Seeds.</summary>
        public static void NoteStageStart()
        {
            seedsAtStart = YellowSeeds();
            aliveAtSeed = -1;
        }

        /// <summary>The stage's seed was taken (its wave state ends): notes how many enemies were still alive.</summary>
        public static void NoteSeedTaken()
        {
            aliveAtSeed = AliveEnemies();
            if (AlsoNeeds != null && !AlsoNeeds()) aliveAtSeed = Mathf.Max(aliveAtSeed, 1);
        }

        /// <summary>
        /// What else the bonus round is earned by in this room (an Adventure room variant with fewer bugs or none: never for an
        /// empty room). Null: nothing else.
        /// </summary>
        public static System.Func<bool> AlsoNeeds;

        /// <summary>
        /// The player earned the bonus round in the stage just played: they took a Yellow Seed (one that timed out
        /// doesn't count) and no enemy was alive at that moment.
        /// </summary>
        public static bool Earned => seedsAtStart >= 0 && aliveAtSeed == 0 && YellowSeeds() > seedsAtStart;

        /// <summary>Forgets the stage, so the next one starts over.</summary>
        public static void ForgetStage()
        {
            seedsAtStart = -1;
            aliveAtSeed = -1;
        }

        private static int YellowSeeds()
        {
            var inventory = PlayerInventory.Instance;
            var seed = inventory != null && inventory.Database != null ? inventory.Database.Find("Yellow_Seed") : null;
            return seed != null ? inventory.GetCount(seed) : 0;
        }

        // Enemies still alive: bugs and bosses that give EXP (not furniture, doors or the start pumpkin, not the ones a
        // broken wall's portal keeps letting in, not the rare white bug, and not the one out of a spider barrel).
        private static int AliveEnemies()
        {
            int alive = 0;
            foreach (var enemy in FindObjectsByType<EnemyHitDamage>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (enemy.enabled && enemy.CountsAsKill && !enemy.IsDead && !Game.Enemies.WallPortal.IsPortalEnemy(enemy.gameObject) &&
                    !Game.Enemies.SpiderBrain.IsAnomalyBug(enemy.gameObject) && !Game.Enemies.SpiderBrain.IsBarrelSpider(enemy.gameObject)) alive++;
            }
            return alive;
        }

        // ---------- The pumpkins ----------

        /// <summary>Pumpkin number 'index' (0 = the giant): its share of the giant's size.</summary>
        public float ShareOf(int index) => Mathf.Max(SmallestShare, Mathf.Pow(1f - shrinkEach, index));

        /// <summary>The giant's size (its scale): Giant Times the start pumpkin's.</summary>
        public float GiantSize
        {
            get
            {
                if (startPumpkin != null) return giantTimes * startPumpkin.transform.localScale.x;
                return giant != null ? giant.transform.localScale.x * giantTimes : giantTimes;
            }
        }

        /// <summary>
        /// Pumpkin number 'index' (0 = the giant, the tower's bottom)'s size (its scale): a share of the giant's, or with
        /// Tower Start Tower Times the start pumpkin's, Tower Shrink smaller each floor up.
        /// </summary>
        public float SizeOf(int index) =>
            towerStart ? StartSize * towerTimes * Mathf.Pow(1f - towerShrink, index) : GiantSize * ShareOf(index);

        // The start pumpkin's size (its scale).
        private float StartSize
        {
            get
            {
                if (startPumpkin != null) return startPumpkin.transform.localScale.x;
                return giant != null ? giant.transform.localScale.x : 1f;
            }
        }

        /// <summary>Pumpkin number 'index''s health: the smaller, the tougher (Tougher Per Pumpkin more each).</summary>
        public float HealthOf(int index) => towerStart
            ? Mathf.Round(towerHealth * (1f + towerHealthEach * index))
            : Mathf.Round(giantHealth * (1f + tougherPerPumpkin * index));

        /// <summary>Pumpkin number 'index''s Toughness: the smaller, the tougher (Toughness Per Pumpkin more each).</summary>
        public float ToughnessOf(int index) => giantToughness + (towerStart ? towerToughnessEach : toughnessPerPumpkin) * index;

        /// <summary>How much pumpkin number 'index' jiggles when hit: the giant most, the smaller ones stiffer.</summary>
        public float JiggleOf(int index)
        {
            float jiggle = Mathf.Max(MinJiggle, giantJiggle * (1f - stifferPerPumpkin * index));
            // The tower's bottom one jiggles less (the floors on it sway with it), and the giant no more than the rest.
            if (towerStart) return Mathf.Max(MinJiggle, jiggle * towerJiggle);
            return jiggle * (index == 0 ? giantExtraJiggle : 1f);
        }

        /// <summary>
        /// Called by a nesting pumpkin something else made (the bonus stage's chest), before its FSMs start: it becomes
        /// this round's giant if the round is still waiting for one (false: it isn't, and the pumpkin stays as it is). It
        /// stands up on the floor (this object's height) and grows out of where it is; the countdown starts.
        /// </summary>
        public bool TakeGiant(NestingPumpkin pumpkin)
        {
            if (pumpkin == null || current != null || Broken > 0 || Finished || !isActiveAndEnabled) return false;
            var at = pumpkin.transform.position;
            at.y = transform.position.y;
            pumpkin.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, pumpkin.transform.eulerAngles.y, 0f));
            Prepare(pumpkin, 0);
            pumpkin.GrowHere(growSeconds, true);
            pumpkin.Setup();
            // Candies already lying about (e.g. the stage's) are looked after like the pumpkins' (pumpkins go through them).
            AdoptCandies();
            Took(pumpkin);
            if (towerStart) BuildTower(pumpkin);
            return true;
        }

        // The tower: the floors above the giant pop on one by one once it has grown out of the chest, each on the one below,
        // its stem inside them (Follow Floors), their backs to the player (Waiting Face Away). They wait there, taking no
        // hits, till it's their turn.
        private void BuildTower(NestingPumpkin bottom)
        {
            if (smaller == null) return;
            var turn = Quaternion.Euler(0f, bottom.transform.eulerAngles.y, 0f);
            for (int i = 1; i < PumpkinCount; i++)
            {
                var floor = Instantiate(smaller, bottom.transform.position, turn, SpawnedStuff());
                if (FacingYaw(floor, waitingFaceAway, out float yaw)) floor.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                Prepare(floor, i);
                floor.Wait();
                floor.Setup();
                IgnoreCandies(floor.GetComponentsInChildren<Collider>(true));
                floors.Add(floor);
                StartCoroutine(PopOn(floor, growSeconds + FloorPopGap * (i - 1)));
            }
            towerUp = true;
            FindLightsInTheWay(bottom.transform.position);
            PutOnHat();
        }

        // The witch hat goes on the top pumpkin (it pops on with it). It takes no hits while it rides.
        private void PutOnHat()
        {
            if (towerHat == null || floors.Count == 0) return;
            hat = Instantiate(towerHat, floors[floors.Count - 1].transform.position, Quaternion.identity, SpawnedStuff());
            hat.name = towerHat.name;
            hatLook = hat.GetComponentInChildren<Renderer>();
            hatParts = hat.GetComponentsInChildren<Collider>(true);
            foreach (var part in hatParts) part.enabled = false;
            if (hat.TryGetComponent<Rigidbody>(out var body))
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
            hat.AddComponent<HatHits>().Round = this;
            hatLoose = false;
            hatWaiting = false;
            hatHit = false;
            RideHat();
        }

        // The hat rides on the top pumpkin (on its Shape: it wobbles, leans and turns with it, and grows with it as it pops on).
        private void RideHat()
        {
            if (hat == null || hatLoose) return;
            NestingPumpkin top = null;
            for (int i = floors.Count - 1; i >= 0 && top == null; i--)
            {
                if (floors[i] != null) top = floors[i];
            }
            if (top == null && current != null && !current.IsBroken) top = current;
            if (top == null || top.Shape == null) return;
            var shape = top.Shape;
            var t = hat.transform;
            t.SetPositionAndRotation(shape.TransformPoint(HatSeat), shape.rotation);
            var parent = t.parent != null ? t.parent.lossyScale : Vector3.one;
            var size = shape.lossyScale;
            t.localScale = new Vector3(size.x / parent.x, size.y / parent.y, size.z / parent.z);
        }

        // Every floor broken: the hat (on the last one's head) hangs a moment, drops straight down to the floor (waiting while
        // the player stands there) and glows, swaying, till the player hits it once (or Hat Wait Seconds go by): it hops,
        // spins and pops with a puff, Hat Candies Each of every candy kind come out (the Candy Helmet on), then the fireworks.
        private IEnumerator HatPrize()
        {
            if (hat == null) yield break;
            hatLoose = true;
            var t = hat.transform;
            t.localScale = Vector3.one * t.localScale.x;
            float brokeAt = Time.time;
            while (hat != null && (Time.time < brokeAt + towerHang || HatOverPlayer())) yield return null;
            if (hat == null) yield break;
            var from = t.position;
            var fromTurn = t.rotation;
            var upright = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
            float floorY = transform.position.y;
            // Where it stands: upright, its lowest point on the floor.
            t.rotation = upright;
            float standY = from.y + floorY - (hatLook != null ? hatLook.bounds.min.y : from.y);
            t.rotation = fromTurn;
            for (float s = 0f; s < towerDropSeconds; s += Time.deltaTime)
            {
                if (hat == null) yield break;
                float u = s / towerDropSeconds;
                t.SetPositionAndRotation(new Vector3(from.x, Mathf.Lerp(from.y, standY, u * u), from.z), Quaternion.Slerp(fromTurn, upright, u));
                yield return null;
            }
            if (hat == null) yield break;
            var stand = new Vector3(from.x, standY, from.z);
            t.SetPositionAndRotation(stand, upright);
            Puff(stand + Vector3.up * 0.1f, 0.8f);
            // It can be hit now (the last one's pieces and candies lying there go through it).
            foreach (var part in hatParts) part.enabled = true;
            IgnoreEach(hatParts, BurstPieces());
            IgnoreCandies(hatParts);
            hatHit = false;
            hatWaiting = true;
            float waitFrom = Time.time;
            while (hat != null && !hatHit && Time.time - waitFrom < hatWaitSeconds)
            {
                // A sway: "hit me".
                float k = Time.time - waitFrom;
                t.rotation = upright * Quaternion.Euler(Mathf.Sin(k * 5f) * 6f, 0f, Mathf.Cos(k * 4f) * 4f);
                yield return null;
            }
            hatWaiting = false;
            if (hat == null) yield break;
            foreach (var part in hatParts) part.enabled = false;
            if (hatPopSound != null) AudioSource.PlayClipAtPoint(hatPopSound, stand);
            float width = hatLook != null ? hatLook.bounds.size.x : 1f;
            for (float s = 0f; s < HatHopSeconds; s += Time.deltaTime)
            {
                if (hat == null) break;
                float u = s / HatHopSeconds;
                t.SetPositionAndRotation(stand + Vector3.up * (Mathf.Sin(u * Mathf.PI) * HatHop), upright * Quaternion.Euler(0f, 720f * u, 0f));
                yield return null;
            }
            var middle = hatLook != null ? hatLook.bounds.center : stand;
            Puff(middle, width * 1.2f);
            if (hat != null) Destroy(hat);
            hat = null;
            GiveHelmet();
            var kinds = new List<GameObject>();
            foreach (var kind in candies)
            {
                if (kind != null && !kinds.Contains(kind)) kinds.Add(kind);
            }
            var popped = new List<GameObject>();
            foreach (var kind in kinds)
            {
                for (int i = 0; i < hatCandiesEach; i++) popped.Add(kind);
            }
            for (int i = popped.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (popped[i], popped[j]) = (popped[j], popped[i]);
            }
            var ground = new Vector3(stand.x, floorY, stand.z);
            if (popped.Count > 0) StartCoroutine(CandyFountain(ground, popped.Count, width, null, popped, HatCandyGap));
            StartCoroutine(Fireworks(ground));
        }

        // The player stands where the hat would land (it would reach their body).
        private bool HatOverPlayer()
        {
            var eyes = Head();
            if (eyes == null || hatLook == null) return false;
            float reach = hatLook.bounds.extents.x + BodyRadius();
            return Flat(eyes.position - hat.transform.position).sqrMagnitude < reach * reach;
        }

        // Time's up with the hat still on: it goes with the floors (a puff, no candies), after them.
        private IEnumerator HatGoes(float after)
        {
            yield return new WaitForSeconds(after);
            if (hat == null) yield break;
            Puff(hatLook != null ? hatLook.bounds.center : hat.transform.position, 1f);
            Destroy(hat);
            hat = null;
        }

        // The hat waiting on the floor glows like the live pumpkin, pulsing.
        private void GlowHat()
        {
            if (!hatWaiting || hatLook == null || hatGlow.maxColorComponent <= 0.001f) return;
            glowBlock ??= new MaterialPropertyBlock();
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 5f);
            hatLook.GetPropertyBlock(glowBlock);
            // The hat is near black, and its glow is its own texture times the colour: over a plain white map instead,
            // so it shows as a warm glow (Hat Glow) like the live pumpkin's.
            glowBlock.SetTexture(EmissionMap, Texture2D.whiteTexture);
            glowBlock.SetColor(EmissionColor, hatGlow * pulse);
            hatLook.SetPropertyBlock(glowBlock);
        }

        // On the hat: a hit by the player (a fist, a thing they hold or just threw, a shot), fast enough, pops it.
        private sealed class HatHits : MonoBehaviour
        {
            public BonusRound Round;

            private void OnCollisionEnter(Collision collision)
            {
                if (Round == null || !Round.hatWaiting) return;
                if (collision.relativeVelocity.magnitude < HatHitSpeed || !HeldThings.ByPlayer(collision)) return;
                Round.hatHit = true;
            }
        }

        // A floor pops on: hidden till its turn, then it grows from small and swells a little past its size.
        private IEnumerator PopOn(NestingPumpkin floor, float delay)
        {
            float size = floor.transform.localScale.x;
            floor.transform.localScale = Vector3.one * (size * 0.001f);
            yield return new WaitForSeconds(delay);
            if (floor == null) yield break;
            Puff(floor.transform.position + Vector3.up * (0.3f * size), size * 0.6f);
            for (float t = 0f; t < FloorPopSeconds; t += Time.deltaTime)
            {
                if (floor == null) yield break;
                floor.transform.localScale = Vector3.one * (size * (0.2f + 0.8f * EaseOutBack(t / FloorPopSeconds)));
                yield return null;
            }
            if (floor != null) floor.transform.localScale = Vector3.one * size;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        // The waiting floors sit on the one below, its stem inside them, following its laugh, bounce and wobble (leaning a share of
        // its lean) and turning their backs to the player (Waiting Face Away; off: their faces). The lowest one stays where it
        // is while it hangs or drops (Drop Floors turns it round).
        private void FollowFloors()
        {
            if (floors.Count == 0) return;
            var below = current != null && !current.IsBroken ? current : null;
            for (int i = 0; i < floors.Count; i++)
            {
                var floor = floors[i];
                if (floor == null) continue;
                bool held = i == 0 && hanging;
                if (!held && below != null && below.Shape != null && floor.Shape != null)
                {
                    float yaw = Quaternion.LookRotation(FlatForward(floor.transform)).eulerAngles.y;
                    if (FacingYaw(floor, waitingFaceAway, out float want)) yaw = Mathf.MoveTowardsAngle(yaw, want, FloorTurn * Time.deltaTime);
                    var lean = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, below.Shape.up), FloorLean);
                    floor.transform.rotation = lean * Quaternion.Euler(0f, yaw, 0f);
                    var seat = below.Shape.TransformPoint(StemSeat);
                    var bottom = floor.Shape.TransformPoint(BottomPoint);
                    floor.transform.position += seat - bottom;
                }
                below = floor;
            }
        }

        private static Vector3 FlatForward(Transform t)
        {
            var f = Flat(t.forward);
            return f.sqrMagnitude > 0.0001f ? f : Vector3.forward;
        }

        // The turn (about the up axis) that points a pumpkin's front (its Body's forward, as the FSM's Look At does) at the
        // player, or its back when 'away'. False when there's no player to go by.
        private bool FacingYaw(NestingPumpkin pumpkin, bool away, out float yaw)
        {
            yaw = 0f;
            var eyes = Head();
            if (eyes == null || pumpkin == null || pumpkin.Body == null) return false;
            var look = Flat(eyes.position - pumpkin.transform.position);
            if (look.sqrMagnitude < 0.01f) return false;
            yaw = Quaternion.LookRotation(look).eulerAngles.y - pumpkin.Body.localEulerAngles.y + (away ? 180f : 0f);
            return true;
        }

        // The floor about to be the bottom turns round to face the player while it hangs and drops (keeping its tilt).
        private void TurnRound(NestingPumpkin floor)
        {
            if (!FacingYaw(floor, false, out float want)) return;
            var e = floor.transform.eulerAngles;
            floor.transform.rotation = Quaternion.Euler(e.x, Mathf.MoveTowardsAngle(e.y, want, TurnRoundSpeed * Time.deltaTime), e.z);
        }

        // The bottom one broke: the floors on it hang a moment (Tower Hang), then drop straight down (Tower Drop Seconds,
        // faster and faster) till the lowest stands on the floor where it was; it lands with a wobble and a puff and is the
        // next bottom (no push: the player can't be where it lands, it waits while they are).
        private IEnumerator DropFloors(float brokeAt)
        {
            // (Nothing to break meanwhile: with no floor left, which can't happen, it stays so till time's up.)
            dropping = true;
            hanging = true;
            floors.RemoveAll(f => f == null);
            var next = floors.Count > 0 ? floors[0] : null;
            if (next == null) yield break;
            // The burst's pieces and the candies go through the falling floors.
            var falling = FloorColliders();
            IgnoreEach(BurstPieces(), falling);
            IgnoreCandies(falling);
            while (counting && next != null && (Time.time < brokeAt + towerHang || PlayerUnder(next)))
            {
                TurnRound(next);
                yield return null;
            }
            if (!counting || next == null) yield break;
            var from = next.transform.position;
            float floorY = transform.position.y;
            for (float t = 0f; t < towerDropSeconds; t += Time.deltaTime)
            {
                if (!counting || next == null) yield break;
                float u = t / towerDropSeconds;
                next.transform.position = new Vector3(from.x, Mathf.Lerp(from.y, floorY, u * u), from.z);
                TurnRound(next);
                yield return null;
            }
            if (!counting || next == null) yield break;
            // Standing up straight on the floor, as the pumpkins that pop out do, facing the player (its FSM's Look At takes
            // over from here).
            float landYaw = FacingYaw(next, false, out float faceYaw) ? faceYaw : next.transform.eulerAngles.y;
            next.transform.SetPositionAndRotation(new Vector3(from.x, floorY, from.z), Quaternion.Euler(0f, landYaw, 0f));
            floors.RemoveAt(0);
            hanging = false;
            float size = next.transform.localScale.x;
            Puff(next.transform.position + Vector3.up * 0.15f, size * LandingPuff);
            foreach (var wobble in next.GetComponentsInChildren<Game.VFX.Jiggle>()) wobble.Hit(LandingWobble);
            next.Wake();
            justLanded = true;
            Took(next);
            dropping = false;
        }

        // The player stands where the floor would land (it would reach their body).
        private bool PlayerUnder(NestingPumpkin floor)
        {
            var eyes = Head();
            if (eyes == null) return false;
            float reach = RadiusPerSize * floor.transform.localScale.x + BodyRadius();
            return Flat(eyes.position - floor.transform.position).sqrMagnitude < reach * reach;
        }

        // Every collider of the floors still waiting.
        private Collider[] FloorColliders()
        {
            var found = new List<Collider>();
            foreach (var floor in floors)
            {
                if (floor != null) found.AddRange(floor.GetComponentsInChildren<Collider>(true));
            }
            return found.ToArray();
        }

        // Time's up: the floors still waiting burst too, one after another from the bottom up (no EXP, no candies), and
        // any left after Burst Wait are taken away with a puff. 'done' is called once they're gone.
        private IEnumerator BurstFloors(System.Action done)
        {
            var left = new List<NestingPumpkin>(floors);
            floors.Clear();
            hanging = false;
            foreach (var floor in left)
            {
                yield return new WaitForSeconds(FloorBurstGap);
                if (floor == null) continue;
                floor.BurstWaiting();
                if (blastSound != null) AudioSource.PlayClipAtPoint(blastSound, floor.transform.position, blastVolume * 0.5f);
            }
            for (float t = 0f; t < BurstWait && left.Exists(f => f != null); t += Time.deltaTime) yield return null;
            foreach (var floor in left)
            {
                if (floor == null) continue;
                Puff(floor.transform.position + Vector3.up * 0.5f, 1.5f);
                Destroy(floor.gameObject);
            }
            done?.Invoke();
        }

        // The bottom one (the one that can be hurt) glows, pulsing (Live Glow; its own emission plus the glow).
        private void GlowLive()
        {
            var shape = towerStart && current != null && !current.IsBroken && current.Shape != null ? current.Shape.GetComponent<Renderer>() : null;
            if (shape == null || liveGlow.maxColorComponent <= 0.001f) return;
            glowBlock ??= new MaterialPropertyBlock();
            if (shape != glowing)
            {
                glowing = shape;
                var material = shape.sharedMaterial;
                glowFrom = material != null && material.HasProperty(EmissionColor) ? material.GetColor(EmissionColor) : Color.black;
            }
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 5f);
            shape.GetPropertyBlock(glowBlock);
            glowBlock.SetColor(EmissionColor, glowFrom + liveGlow * pulse);
            shape.SetPropertyBlock(glowBlock);
        }

        // The room lights over the tower's middle (Lift Lights Above).
        private void FindLightsInTheWay(Vector3 middle)
        {
            if (liftLightsAbove <= 0f) return;
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type != LightType.Point || !light.isActiveAndEnabled || light.range < RoomLightRange) continue;
                var at = light.transform.position;
                if (at.y <= middle.y || Flat(at - middle).magnitude > LightReach) continue;
                if (light.GetComponentInParent<NestingPumpkin>() != null || lifted.Exists(l => l.Light == light)) continue;
                lifted.Add(new LiftedLight
                {
                    Light = light, Home = light.transform.localPosition, BaseIntensity = light.intensity, BaseRange = light.range,
                    GivenIntensity = light.intensity, GivenRange = light.range,
                });
            }
        }

        // While the tower stands its lights stay Lift Lights Above over the top pumpkin (never lower than their own place),
        // brightened so the floor Light Match Distance out from the middle is as lit as before; their range grows with the
        // lift. When it's gone (broken, or the round is over) they come down and are put back as they were.
        private void LiftLights()
        {
            if (lifted.Count == 0) return;
            float top = TowerTop(out bool standing);
            float floorY = transform.position.y;
            for (int i = lifted.Count - 1; i >= 0; i--)
            {
                var item = lifted[i];
                var light = item.Light;
                if (light == null)
                {
                    lifted.RemoveAt(i);
                    continue;
                }
                var t = light.transform;
                var home = t.parent != null ? t.parent.TransformPoint(item.Home) : item.Home;
                float want = standing ? Mathf.Max(0f, top + liftLightsAbove - home.y) : 0f;
                item.Lift = Mathf.MoveTowards(item.Lift, want, (want > item.Lift ? LightUpSpeed : LightDownSpeed) * Time.deltaTime);
                // Something else set them since (a lamp's flicker does every frame): those are its own now.
                if (!Mathf.Approximately(light.intensity, item.GivenIntensity)) item.BaseIntensity = light.intensity;
                if (!Mathf.Approximately(light.range, item.GivenRange)) item.BaseRange = light.range;
                if (!standing && item.Lift <= 0f)
                {
                    PutBack(item);
                    lifted.RemoveAt(i);
                    continue;
                }
                t.position = home + Vector3.up * item.Lift;
                light.intensity = item.BaseIntensity * FloorLightKept(home.y - floorY, home.y - floorY + item.Lift);
                light.range = item.BaseRange + item.Lift;
                item.GivenIntensity = light.intensity;
                item.GivenRange = light.range;
            }
        }

        private static void PutBack(LiftedLight item)
        {
            if (item.Light == null) return;
            item.Light.transform.localPosition = item.Home;
            item.Light.intensity = item.BaseIntensity;
            item.Light.range = item.BaseRange;
        }

        private void PutLightsBack()
        {
            foreach (var item in lifted) PutBack(item);
            lifted.Clear();
        }

        // How many times brighter a light lifted from h0 to h metres over the floor must be to light the floor Light Match
        // Distance (r) out from under it as before (it lights it by intensity x h / (h^2 + r^2)^1.5).
        private static float FloorLightKept(float h0, float h)
        {
            if (h0 < 0.05f || h <= h0) return 1f;
            float r2 = LightMatchDistance * LightMatchDistance;
            return h0 / h * Mathf.Pow((h * h + r2) / (h0 * h0 + r2), 1.5f);
        }

        // The tower's top (its highest stem tip), and whether it stands (built, the countdown not over, a pumpkin of it there).
        private float TowerTop(out bool standing)
        {
            standing = false;
            float top = float.MinValue;
            if (!towerUp) return top;
            if (current != null && !current.IsBroken && current.Shape != null)
            {
                top = current.Shape.TransformPoint(StemTip).y;
                standing = true;
            }
            foreach (var floor in floors)
            {
                if (floor == null || floor.Shape == null) continue;
                top = Mathf.Max(top, floor.Shape.TransformPoint(StemTip).y);
                standing = true;
            }
            return top;
        }

        // ---------- The round ----------

        private void Awake()
        {
            Running = this;
        }

        private void Start()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            MakeSign();
            // It goes with the round.
            if (stageSky != null) Instantiate(stageSky, transform.position, Quaternion.identity, transform);
            StartCoroutine(Run());
        }

        private void OnEnable()
        {
            Fist.Landed += OnPunchLanded;
        }

        private void OnDisable()
        {
            Fist.Landed -= OnPunchLanded;
            PutLightsBack();
        }

        // A punch on the pumpkin there now (the fist, or its flying fists: one punch counts once).
        private void OnPunchLanded(Fist.PunchLanded punch)
        {
            if (hatWaiting && hat != null && punch.Hit != null && punch.Hit.transform.IsChildOf(hat.transform)) hatHit = true;
            if (!counting || current == null || punch.Hit == null || punch.Hit.GetComponentInParent<NestingPumpkin>() != current) return;
            if (punch.Stroke != 0 && !countedStrokes.Add(punch.Stroke)) return;
            Punches++;
            floorPunches++;
            if (punch.Perfect) PerfectJabs++;
        }

        // The soft spot goes on the bottom one once it's out (grown, or landed), and off while floors drop.
        private void ShowWeakSpot()
        {
            if (weakSpot == null || !towerStart || dropping || current == null || current.IsBroken || !current.Ready) return;
            if (weakSpot.On == current) return;
            weakSpot.PutOn(current, Broken, justLanded);
            justLanded = false;
        }

        private void OnDestroy()
        {
            if (Running == this) Running = null;
            if (sign != null) Destroy(sign.gameObject);
            PutLightsBack();
            // Gone before it was over (the stage was left, e.g. by a shortcut): its pumpkin goes with it, and the tower's
            // floors still waiting.
            if (!Finished && current != null && !current.IsBroken) Destroy(current.gameObject);
            foreach (var floor in floors)
            {
                if (floor != null) Destroy(floor.gameObject);
            }
            if (hat != null) Destroy(hat);
            if (weakSpot != null) Destroy(weakSpot.gameObject);
        }

        private IEnumerator Run()
        {
            // The stage's chest lets the giant out (it hands itself over, see TakeGiant): the countdown starts at once.
            while (current == null) yield return null;
            timeLeft = seconds;
            sign.gameObject.SetActive(true);
            ShowTime();
            counting = true;
            StageLog.Begin(this, "Totem Tower");
            if (towerStart) weakSpot = TowerWeakSpot.Make(this);

            bool won = false;
            // The one there gets broken, bursts (its own Health FSM), then the next pops out where it was.
            bool waitingForBurst = false;
            float brokeAt = 0f;
            float nextAt = -1f;
            float floorFrom = Time.time;
            var lastSeen = spot;
            int total = PumpkinCount;
            while (true)
            {
                timeLeft -= Time.deltaTime;
                if (current != null && current.Body != null) lastSeen = current.Body.position;
                // Broken: its health ran out, or it's already gone (its FSM can burst it the same frame the hit lands).
                // (Not while the tower's next bottom is on its way down.)
                if (!waitingForBurst && nextAt < 0f && !dropping && (current == null || current.IsBroken))
                {
                    Broken++;
                    if (weakSpot != null) weakSpot.Leave();
                    StageLog.Note("floor " + Broken, floorPunches + " punches, " + (Time.time - floorFrom).ToString("0.0") + " s");
                    floorPunches = 0;
                    floorFrom = Time.time;
                    var at = lastSeen;
                    Puff(at, currentSize * 1.2f);
                    DropCandies(at, currentCandies);
                    GiveHelmet();
                    if (Broken >= total)
                    {
                        won = true;
                        Game.Combat.PlayerEvents.RaiseMilestone(Game.Combat.PlayerEvents.TotemToppled);
                        // With the hat, the fireworks go up when it pops.
                        if (hat == null) StartCoroutine(Fireworks(new Vector3(at.x, spot.y, at.z)));
                        break;
                    }
                    AddSeconds();
                    spot = new Vector3(at.x, spot.y, at.z);
                    waitingForBurst = true;
                    brokeAt = Time.time;
                }
                ShowTime();
                if (waitingForBurst && (current == null || Time.time - brokeAt > BurstWait))
                {
                    // Its FSM normally bursts it at once; one that didn't is taken away with a puff.
                    if (current != null)
                    {
                        Puff(current.transform.position + Vector3.up * 0.5f, 1.5f);
                        Destroy(current.gameObject);
                    }
                    waitingForBurst = false;
                    // The tower's floors drop down; the old way, the next one pops out after a moment.
                    if (towerStart) StartCoroutine(DropFloors(brokeAt));
                    else nextAt = Time.time + nextPumpkinDelay;
                }
                if (nextAt >= 0f && Time.time >= nextAt)
                {
                    nextAt = -1f;
                    Spawn(Broken, spot);
                }
                if (timeLeft <= 0f) break;
                yield return null;
            }

            // No end sign: the countdown just goes. Time's up: the one left blows up (meanwhile the helmet eats).
            counting = false;
            towerUp = false;
            if (weakSpot != null) weakSpot.Leave();
            StageLog.Count("floors", Broken);
            StageLog.Count("punches", Punches);
            StageLog.Note("time left", Mathf.Max(0f, timeLeft).ToString("0.0"));
            StageLog.End(won ? "won" : "time up");
            if (sign != null) sign.gameObject.SetActive(false);
            bool blowing = false;
            bool floorsBursting = false;
            if (!won)
            {
                timeLeft = 0f;
                if (current != null && !current.IsBroken)
                {
                    blowing = true;
                    StartCoroutine(BlowUp(current, () => blowing = false));
                }
                // The tower's floors still waiting burst after it, and the hat after them.
                if (hat != null) StartCoroutine(HatGoes(FloorBurstGap * (floors.Count + 1)));
                if (floors.Count > 0)
                {
                    floorsBursting = true;
                    StartCoroutine(BurstFloors(() => floorsBursting = false));
                }
            }
            // Every floor broken: the hat's turn.
            else if (hat != null) yield return HatPrize();
            yield return EatTheCandies();
            while (blowing || floorsBursting) yield return null;
            var board = ShowBoard();
            // (On its own for a moment: the next stage may open a board to choose from at once.)
            for (float seen = 0f; board != null && seen < BoardAlone; seen += Time.deltaTime) yield return null;
            Finished = true;
        }

        // Every pumpkin broken: two fireworks go up beyond where the last one burst (so the player sees them in front),
        // one to each side, then one in the middle.
        private IEnumerator Fireworks(Vector3 at)
        {
            if (winFireworks == null) yield break;
            var eyes = Head();
            var away = eyes != null ? Flat(at - eyes.position) : Vector3.forward;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            var side = Vector3.Cross(Vector3.up, away);
            Firework(at + away * fireworkSpread.x + side * fireworkSpread.y);
            Firework(at + away * fireworkSpread.x - side * fireworkSpread.y);
            yield return new WaitForSeconds(1.4f);
            Firework(at + away * (fireworkSpread.x + 1f));
        }

        private void Firework(Vector3 at)
        {
            var show = Instantiate(winFireworks, at, Quaternion.identity, SpawnedStuff());
            show.transform.localScale = Vector3.one * fireworkScale;
            Destroy(show, 5f);
        }

        // The round goes on the player's leaderboard (saved), and the board shows it: it stays a while by itself, as the
        // stages go on.
        private const float BoardAlone = 4.5f;

        private BonusBoard ShowBoard()
        {
            int place = Game.Saving.BonusScores.Add(Broken, PumpkinCount, Punches, PerfectJabs);
            if (boardSeconds <= 0f) return null;
            var board = BonusBoard.Show(Punches, PerfectJabs, place, boardSeconds, font);
            if (bonusSound != null) AudioSource.PlayClipAtPoint(bonusSound, board.transform.position);
            return board;
        }

        // The player keeps every candy they got: the ones still coming out of the last pumpkins, then the helmet eats
        // every one lying about (it comes back for that if it ran out). Candy Wait Seconds at the most.
        private IEnumerator EatTheCandies()
        {
            if (Broken == 0 || helmetSeconds <= 0f) yield break;
            for (float waited = 0f; waited < candyWaitSeconds; waited += Time.deltaTime)
            {
                if (fountains == 0 && CandyHelmet.Flying == 0 && CandyHelmet.LyingAround(spot, CandyReach) == 0) break;
                if (!PlayerBuffs.CandyHelmet) PlayerBuffs.Give(Buff.CandyHelmet, candyWaitSeconds - waited);
                yield return null;
            }
        }

        private void Spawn(int index, Vector3 at)
        {
            if (index >= PumpkinCount || smaller == null) return;
            if (!newOnesPush) at = BesidePlayer(at, RadiusPerSize * SizeOf(index));
            var pumpkin = Instantiate(smaller, at, Quaternion.identity, SpawnedStuff());
            Prepare(pumpkin, index);
            pumpkin.Setup();
            Took(pumpkin);
            Puff(at + Vector3.up * 0.5f * currentSize, currentSize);
        }

        // Its size, health, candies, laugh, EXP and jiggle as pumpkin number 'index' (before its Setup).
        private void Prepare(NestingPumpkin pumpkin, int index)
        {
            int total = PumpkinCount;
            bool last = index == total - 1;
            float pitch = total > 1 ? Mathf.Lerp(1f, lastPitch, index / (float)(total - 1)) : 1f;
            int candiesHere = last ? lastCandies : towerStart ? towerCandiesEach : candiesEach;
            int expHere = last ? lastExp : towerStart ? towerExpEach : expEach;
            pumpkin.Configure(SizeOf(index), HealthOf(index), candiesHere, pitch, expHere, JiggleOf(index), ToughnessOf(index));
        }

        // It's the one there now.
        private void Took(NestingPumpkin pumpkin)
        {
            current = pumpkin;
            spot = pumpkin.transform.position;
            currentCandies = pumpkin.Candies;
            currentSize = pumpkin.transform.localScale.x;
            // It comes out where candies may be lying: they mustn't be knocked (a hard bump breaks a candy).
            var parts = pumpkin.GetComponentsInChildren<Collider>(true);
            IgnoreCandies(parts);
            // The ones after the giant come out where the last one's pieces lie: they go through them, so it doesn't knock
            // them flying.
            if (Broken > 0 && !newOnesPush) IgnoreEach(BurstPieces(), parts);
            ThrowClear(pumpkin);
        }

        // Where a pumpkin after the giant comes out: where the last one broke, or, if the player stands there (it would
        // reach their body), right beside them, as it never pushes them: away from them, its side Clear Of Player from
        // their body, turning round them till it's on the stage (Stage Reach).
        private Vector3 BesidePlayer(Vector3 at, float radius)
        {
            var eyes = Head();
            if (eyes == null) return at;
            float need = radius + BodyRadius() + clearOfPlayer;
            var off = Flat(at - eyes.position);
            if (off.magnitude >= need) return at;
            var player = new Vector3(eyes.position.x, at.y, eyes.position.z);
            // Right under them: in front of them.
            var away = off.sqrMagnitude > 0.0001f ? off.normalized : Flat(eyes.forward).normalized;
            if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
            var middle = new Vector3(transform.position.x, at.y, transform.position.z);
            var best = player + away * need;
            float bestOut = float.MaxValue;
            // Straight away first, then 45, 90, 135 and 180 degrees round them, each way.
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + 1) / 2 * 45f * (i % 2 == 0 ? 1f : -1f);
                var place = player + Quaternion.Euler(0f, angle, 0f) * away * need;
                float outBy = Flat(place - middle).magnitude + radius - stageReach;
                if (outBy <= 0f) return place;
                if (outBy < bestOut)
                {
                    bestOut = outBy;
                    best = place;
                }
            }
            return best;
        }

        // A pumpkin coming where the player stands (it reaches their body) throws them clear of it, landing Launch Margin
        // from its side, so they can walk back up to it and punch. The giant bursting out shoves back a player standing near
        // it harder (Giant Push Reach), at least Giant Push far. The ones after it push no one (New Ones Push off, user
        // 2026-12-03); on, one that comes next to them shoves them back a bit (Pop Push Reach, Pop Push).
        private void ThrowClear(NestingPumpkin pumpkin)
        {
            var eyes = Head();
            if (eyes == null || launchHeight <= 0f) return;
            var middle = pumpkin.transform.position;
            float radius = RadiusPerSize * pumpkin.transform.localScale.x;
            float off = Flat(eyes.position - middle).magnitude;
            bool inside = off < radius + BodyRadius();
            bool giant = Broken == 0;
            // The ones after the giant never push (they come out beside a player standing where they'd come: Spawn; the
            // tower's land where the one under them was).
            if (!giant && (towerStart || !newOnesPush)) return;
            if (giant && (inside || off < radius + BodyRadius() + giantPushReach))
                StartCoroutine(Throw(pumpkin, middle, inside ? launchHeight : giantPush.x, Mathf.Max(giantPush.y, radius + launchMargin - off)));
            else if (inside) StartCoroutine(Throw(pumpkin, middle, launchHeight, radius + launchMargin - off));
            else if (!giant && popPushReach > 0f && off < radius + BodyRadius() + popPushReach)
                StartCoroutine(Throw(pumpkin, middle, popPush.x, Mathf.Max(popPush.y, radius + launchMargin - off)));
        }

        // How wide the player's body is (the XR Origin's Character Controller).
        private static float BodyRadius()
        {
            var origin = FindAnyObjectByType<XROrigin>();
            return origin != null && origin.TryGetComponent<CharacterController>(out var body) ? body.radius : DefaultBodyRadius;
        }

        // The throw goes through the pumpkin growing round the player (their Character Controller ignores it meanwhile);
        // the player's Toughness doesn't cut it, so they always land clear.
        private IEnumerator Throw(NestingPumpkin pumpkin, Vector3 middle, float height, float distance)
        {
            var origin = FindAnyObjectByType<XROrigin>();
            var body = origin != null ? origin.GetComponent<CharacterController>() : null;
            var parts = pumpkin.GetComponentsInChildren<Collider>(true);
            SetIgnored(body, parts, true);
            if (PlayerLaunch.Launch(middle, height, distance, true, false))
            {
                var flight = origin.GetComponent<PlayerLaunch>();
                yield return null;
                for (float t = 0f; t < ThrowSeconds && flight != null && flight.Flying; t += Time.deltaTime) yield return null;
            }
            SetIgnored(body, parts, false);
        }

        private static void SetIgnored(Collider body, Collider[] parts, bool ignore)
        {
            if (body == null) return;
            foreach (var part in parts)
            {
                if (part != null) Physics.IgnoreCollision(body, part, ignore);
            }
        }

        private void AddSeconds()
        {
            float add = towerStart ? towerBonusSeconds : bonusSeconds;
            if (add <= 0f) return;
            timeLeft += add;
            lastTick = -1;
            Pop($"+{add:0}", BonusColor, PopSeconds);
            flashUntil = Time.time + 0.6f;
            if (bonusSound != null) voice.PlayOneShot(bonusSound);
        }

        // Every pumpkin broken: more seconds of the candy vacuum, on top of what's left.
        private void GiveHelmet()
        {
            if (helmetSeconds <= 0f) return;
            bool was = PlayerBuffs.CandyHelmet;
            PlayerBuffs.Add(Buff.CandyHelmet, helmetSeconds);
            if (!was && helmetSound != null) voice.PlayOneShot(helmetSound);
        }

        private void DropCandies(Vector3 at, int amount)
        {
            if (candies.Length > 0 && amount > 0) StartCoroutine(CandyFountain(at, amount, currentSize, current));
        }

        // One by one, out of a ring as wide as the pumpkin that broke and low over the floor, so they land clear of the
        // next one: candies break on a hard bump (their Damage FSM), so they mustn't start inside each other or fall far.
        // The burst's pieces and the next pumpkin go through them.
        // 'kinds': the candy for each one, in order (the hat's: every kind), spread out more; else picked at random.
        private IEnumerator CandyFountain(Vector3 at, int amount, float size, NestingPumpkin broken, List<GameObject> kinds = null,
            float gap = CandyGap)
        {
            fountains++;
            try
            {
                // Once it has burst (its FSM does it at once, or after its entrance), so its pieces are there.
                float waitedFrom = Time.time;
                while (broken != null && Time.time - waitedFrom < BurstWait) yield return null;
                // One that still hasn't burst is taken away by the round: the candies go through it meanwhile.
                var stillThere = broken != null ? broken.GetComponentsInChildren<Collider>(true) : System.Array.Empty<Collider>();
                var ground = new Vector3(at.x, transform.position.y, at.z);
                float ring = Mathf.Max(CandyRing, size * CandyRingPerSize);
                // Its pieces fall on the candies already lying there too: one candy knocked breaks and its little blast
                // knocks the others, so they all go through the pieces.
                var pieces = BurstPieces();
                IgnoreCandies(pieces);
                // ... and the tower's floors dropping down past them.
                var tower = FloorColliders();
                float turn = Random.Range(0f, 360f);
                for (int i = 0; i < amount; i++)
                {
                    var prefab = kinds != null ? kinds[i % kinds.Count] : candies[Random.Range(0, candies.Length)];
                    if (prefab == null) continue;
                    // Many at once (the hat's): one after another far round the ring (the golden angle), flying further.
                    var outward = Quaternion.Euler(0f, turn + (kinds != null ? 137.5f * i : 360f * i / amount), 0f) * Vector3.forward;
                    var candy = Instantiate(prefab, ground + outward * ring + Vector3.up * CandyHeight, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), SpawnedStuff());
                    var parts = candy.GetComponentsInChildren<Collider>(true);
                    IgnoreEach(parts, pieces);
                    IgnoreEach(parts, stillThere);
                    IgnoreEach(parts, tower);
                    if (current != null && current != broken) IgnoreEach(parts, current.GetComponentsInChildren<Collider>(true));
                    liveCandies.AddRange(parts);
                    if (candy.TryGetComponent<Rigidbody>(out var body))
                        body.linearVelocity = outward * (kinds != null ? Random.Range(0.8f, 1.8f) : Random.Range(0.8f, 1.3f)) + Vector3.up * candyLaunchSpeed;
                    yield return new WaitForSeconds(gap);
                }
            }
            finally { fountains--; }
        }

        // The pieces of the pumpkins that burst (their Health FSM puts them under CurrentlySpawnedStuffs).
        private static Collider[] BurstPieces()
        {
            var stuff = SpawnedStuff();
            if (stuff == null) return System.Array.Empty<Collider>();
            var found = new List<Collider>();
            foreach (Transform child in stuff)
            {
                if (child.name.StartsWith(PiecesName)) found.AddRange(child.GetComponentsInChildren<Collider>(true));
            }
            return found.ToArray();
        }

        // Candies already lying about join the ones looked after.
        private void AdoptCandies()
        {
            var stuff = SpawnedStuff();
            if (stuff == null) return;
            foreach (Transform child in stuff)
            {
                if (child.name.StartsWith(CandyName)) liveCandies.AddRange(child.GetComponentsInChildren<Collider>(true));
            }
        }

        // The candies still lying about go through these.
        private void IgnoreCandies(Collider[] these)
        {
            liveCandies.RemoveAll(c => c == null);
            IgnoreEach(liveCandies, these);
        }

        private static void IgnoreEach(IEnumerable<Collider> a, Collider[] b)
        {
            foreach (var x in a)
            {
                if (x == null) continue;
                foreach (var y in b)
                {
                    if (y != null) Physics.IgnoreCollision(x, y);
                }
            }
        }

        // Time's up: it blows up. Its own Health FSM bursts it (pieces and smoke) with no EXP or candies (it stops
        // taking hits first), with a bang, a flash and a shake; its pieces fly off, and a player near it is thrown back
        // a few metres (their Toughness doesn't cut it). 'done' is called once it's gone.
        private IEnumerator BlowUp(NestingPumpkin pumpkin, System.Action done)
        {
            var middle = pumpkin.Body != null ? pumpkin.Body.position : pumpkin.transform.position;
            float size = pumpkin.transform.localScale.x;
            float radius = RadiusPerSize * size;
            pumpkin.StopTakingHits();
            pumpkin.Burst();
            foreach (var effect in blastEffects)
            {
                if (effect != null) EffectPool.Play(effect, middle, Mathf.Max(0.5f, size * blastEffectSize));
            }
            if (blastSound != null) AudioSource.PlayClipAtPoint(blastSound, middle, blastVolume);
            var eyes = Head();
            bool thrown = false;
            if (eyes != null && Flat(eyes.position - middle).magnitude <= radius + blastReach)
                thrown = PlayerLaunch.Launch(middle, blastHeight, blastDistance, true, false);
            if (!thrown) ShakeView(BlastShake);
            // Its FSM bursts it within a moment (from its laugh it can take up to its Wait); then the pieces fly.
            for (float t = 0f; t < BurstWait && pumpkin != null; t += Time.deltaTime) yield return null;
            if (pumpkin != null)
            {
                Puff(middle, BiggestPuff);
                Destroy(pumpkin.gameObject);
            }
            yield return null;
            PushPieces(middle, radius + blastReach);
            done?.Invoke();
        }

        // The burst pieces near the blast fly away from it (not the candies: a hard knock breaks them).
        private void PushPieces(Vector3 middle, float reach)
        {
            var stuff = SpawnedStuff();
            if (stuff == null || blastPush <= 0f) return;
            foreach (Transform child in stuff)
            {
                if (!child.name.StartsWith(PiecesName)) continue;
                foreach (var body in child.GetComponentsInChildren<Rigidbody>())
                {
                    if (body.isKinematic) continue;
                    var away = body.worldCenterOfMass - middle;
                    if (away.sqrMagnitude > reach * reach) continue;
                    away.y = Mathf.Max(away.y, 0f) + 0.6f * away.magnitude;
                    body.AddForce(away.normalized * blastPush, ForceMode.VelocityChange);
                }
            }
        }

        // A camera shake event sent to the main camera's Info FSM (ShakeSmall, ShakeMed, ShakeBigger).
        private static void ShakeView(string eventName)
        {
            var cam = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("MainCam");
            if (cam == null || cam.Value == null) return;
            foreach (var fsm in cam.Value.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName == "Info") fsm.SendEvent(eventName);
            }
        }

        // ---------- The countdown sign ----------

        // Made hidden: it shows when the giant comes out.
        private void MakeSign()
        {
            sign = WorldUI.CreatePanel("Bonus Countdown", PanelWidth, PanelHeight, signScale, new Color(0.08f, 0.05f, 0.12f, 0.7f));
            var face = font != null ? font : TMP_Settings.defaultFontAsset;
            signText = WorldUI.CreateText("Time", sign, "", 80f, FontStyles.Bold, TextAlignmentOptions.Center, SignColor, face);
            WorldUI.Stretch(signText.rectTransform);
            signText.textWrappingMode = TextWrappingModes.NoWrap;
            signText.enableAutoSizing = true;
            signText.fontSizeMin = 30f;
            signText.fontSizeMax = 80f;
            signText.margin = new Vector4(10f, 0f, 10f, 0f);

            // "+5" pops up under it.
            popText = WorldUI.CreateText("Pop", sign, "", 60f, FontStyles.Bold, TextAlignmentOptions.Center, BonusColor, face);
            var rect = popText.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(PanelWidth * 2.2f, 70f);
            rect.anchoredPosition = new Vector2(0f, -6f);
            popText.textWrappingMode = TextWrappingModes.NoWrap;
            popText.enableAutoSizing = true;
            popText.fontSizeMin = 24f;
            popText.fontSizeMax = 60f;
            popText.outlineWidth = 0.2f;
            popText.outlineColor = new Color(0.08f, 0.05f, 0.12f, 1f);
            popText.gameObject.SetActive(false);
            sign.gameObject.SetActive(false);
            // Up where the giant's top will be (it grows): it comes down as they get smaller. (Beside the tower: Tower
            // Sign Height.)
            signY = transform.position.y + (towerStart ? towerSignHeight : Mathf.Max(signLowest, RadiusPerSize * 2f * GiantSize * 0.85f + signAbove));
        }

        private void LateUpdate()
        {
            // The tower's floors (they stand while the countdown runs) and the bottom one's glow.
            if (counting)
            {
                FollowFloors();
                GlowLive();
                ShowWeakSpot();
            }
            // ... the hat on its top (or waiting on the floor) and the lights lifted over it.
            RideHat();
            GlowHat();
            LiftLights();
            if (sign == null || !sign.gameObject.activeSelf) return;
            if (towerStart) sign.position = BesideTower();
            else
            {
                // Above the pumpkin there now (once it has grown), coming down as they get smaller.
                if (current != null && current.Ready)
                {
                    float target = Mathf.Max(spot.y + signLowest, current.Top + signAbove);
                    signY = Mathf.Lerp(signY, target, 1f - Mathf.Exp(-3f * Time.deltaTime));
                }
                sign.position = new Vector3(spot.x, signY, spot.z);
            }
            WorldUI.Face(sign, Head());

            if (popText != null && popText.gameObject.activeSelf)
            {
                float left = popUntil - Time.time;
                if (left <= 0f) popText.gameObject.SetActive(false);
                else
                {
                    float age = popFor - left;
                    popText.rectTransform.localScale = Vector3.one * (1f + 0.5f * Mathf.Exp(-age * 9f));
                    var c = popText.color;
                    c.a = Mathf.Clamp01(left / 0.4f);
                    popText.color = c;
                }
            }
        }

        // With the tower start the sign floats beside the tower, on the player's right a little behind it, at Tower Sign
        // Height (above the tower it would be far too high, and in front of it in the way); it glides round as they walk.
        private Vector3 BesideTower()
        {
            var eyes = Head();
            var toTower = eyes != null ? Flat(spot - eyes.position) : Vector3.forward;
            toTower = toTower.sqrMagnitude > 0.01f ? toTower.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, toTower);
            float side = RadiusPerSize * currentSize + TowerSignGap + PanelWidth * 0.5f * signScale;
            var target = new Vector3(spot.x, transform.position.y + towerSignHeight, spot.z) + right * side + toTower * TowerSignBack;
            if (!signPlaced)
            {
                signAt = target;
                signPlaced = true;
            }
            signAt = Vector3.Lerp(signAt, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
            return signAt;
        }

        private void Pop(string text, Color color, float forSeconds)
        {
            if (popText == null) return;
            popText.text = text;
            popText.color = color;
            popFor = forSeconds;
            popUntil = Time.time + forSeconds;
            popText.gameObject.SetActive(true);
        }

        private void ShowTime()
        {
            if (signText == null) return;
            int whole = Mathf.Max(0, Mathf.CeilToInt(timeLeft));
            bool warn = timeLeft <= warnSeconds;
            // Green just after seconds were added; blinks twice a second near the end.
            if (Time.time < flashUntil) signText.color = BonusColor;
            else signText.color = warn && Mathf.Repeat(Time.time * 2f, 1f) < 0.6f ? WarnColor : SignColor;
            signText.text = whole.ToString();
            if (warn && whole != lastTick && whole > 0)
            {
                lastTick = whole;
                if (tickSound != null) voice.PlayOneShot(tickSound, tickVolume);
            }
        }

        // ---------- Helpers ----------

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private void Puff(Vector3 at, float size)
        {
            if (puffEffect != null) EffectPool.Play(puffEffect, at, Mathf.Min(size, BiggestPuff));
        }

        private Transform Head()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            return head;
        }

        // Spawned things go under the global CurrentlySpawnedStuffs, so the stages' clean-ups remove them.
        private static Transform SpawnedStuff()
        {
            var stuff = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            return stuff != null && stuff.Value != null ? stuff.Value.transform : null;
        }
    }
}
