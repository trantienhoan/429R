using System;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The special stages' improvement plan (docs/429-Special-Stages.md, user 2026-12-22): every new rule and number in one
    /// Inspector, Assets/Resources/Special Stage Trials.asset (Tools > 429 Game > Bonus > Stage Trials). The stages' own
    /// prefabs keep the tuning they had: a switch off here is the stage as it was before the plan, and with no asset at all
    /// everything is off. What is on by default only makes a stage easier to read or adds what the plan asked for first; the
    /// ones that change the balance (bowling times, coal, the whack finale, half-way restart, runner pick-ups, a sparring
    /// consolation) start as the original until the user has compared them in the headset.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Bonus/Special Stage Trials", fileName = "Special Stage Trials")]
    public class StageTrials : ScriptableObject
    {
        public const string ResourceName = "Special Stage Trials";

        [Serializable]
        public class TowerTrial
        {
            [Tooltip("A cracked soft spot on the front of the bottom pumpkin: a punch (or a held weapon) there hurts more. " +
                     "Off: every hit counts the same, as before.")]
            public bool weakSpot = true;
            [Tooltip("The damage of a hit on the spot, times its own (whole numbers: a normal punch 1 becomes 2). Once a punch: " +
                     "the fist and its flying fist can't both get it.")]
            [Range(1f, 3f)] public float times = 2f;
            [Tooltip("After a floor lands the spot flashes this long, in seconds...")]
            [Min(0f)] public float landedSeconds = 0.7f;
            [Tooltip("...and the first hit on it then does this many times its damage instead (never more than 3).")]
            [Range(1f, 3f)] public float landedTimes = 3f;
            [Tooltip("Half its width, in metres (never more than Widest Share of the pumpkin's half width).")]
            [Min(0.05f)] public float radius = 0.17f;
            [Range(0.2f, 1f)] public float widestShare = 0.55f;
            [Tooltip("Its height over the floor, in metres: a seated and a standing player both reach it. On a small pumpkin it " +
                     "goes down to Highest Share of its height.")]
            [Min(0.2f)] public float height = 0.85f;
            [Range(0.2f, 0.9f)] public float highestShare = 0.6f;
            [Tooltip("It sits this many degrees to the side of the face, left and right in turn floor by floor (both hands).")]
            [Range(0f, 45f)] public float side = 16f;
            [Tooltip("A hit counts as on it up to this much outside its edge, in metres (a fist is not a point).")]
            [Min(0f)] public float forgive = 0.05f;
            [Tooltip("A punch aimed at it from above meets the round pumpkin a little before: its line must go through the spot, " +
                     "and it may land this far from the middle, in metres.")]
            [Min(0f)] public float aimedWithin = 0.45f;
            [Tooltip("A weapon in the hand has no punch number: it gets the bonus at most once in this many seconds.")]
            [Min(0f)] public float weaponEvery = 0.3f;
            public Material material;
            public Color colour = new(1f, 0.95f, 0.75f, 0.9f);
            [Tooltip("Its colour on the white snowballs (Christmas).")]
            public Color snowColour = new(1f, 0.38f, 0.08f, 1f);
            [Tooltip("Its colour while it flashes (over 1 glows).")]
            [ColorUsage(true, true)] public Color landedColour = new(2.2f, 2.1f, 1.2f, 1f);
            public AudioClip crackSound;
            [Range(0f, 1f)] public float crackVolume = 0.8f;
            public GameObject crackEffect;
            [Min(0.05f)] public float crackEffectSize = 0.35f;
        }

        [Serializable]
        public class SlimeTrial
        {
            [Tooltip("A giant opens its mouth and breathes in before it spits: a light arrow into the mouth then stops the shot " +
                     "(it gulps, puffs up and burps confetti). Off: it spits at once, as before.")]
            public bool interrupt = true;
            [Tooltip("Seconds the mouth is open before the shot comes: easy, hard.")]
            public Vector2 tellSeconds = new(1f, 0.7f);
            [Tooltip("An arrow this near the mouth's middle counts, times the giant's size, in metres (the mouth is ~0.35 at 1).")]
            [Min(0.05f)] public float mouthRadius = 0.3f;
            [Tooltip("After a stopped shot this giant's next one comes this much later than usual, in seconds.")]
            [Min(0f)] public float calmSeconds = 2f;
            [Tooltip("Seconds the gulp takes, then the burp.")]
            [Min(0.1f)] public float gulpSeconds = 0.7f;
            [Tooltip("How far its cheeks puff out as it breathes in, and when it holds the burp (0.1 = 10%).")]
            [Range(0f, 0.5f)] public float puff = 0.14f;
            [ColorUsage(true, true)] public Color mouthGlow = new(2.4f, 1.2f, 0.35f, 1f);
            public Material glowMaterial;
            public AudioClip inhaleSound;
            public AudioClip gulpSound;
            public AudioClip burpSound;
            [Range(0f, 1f)] public float volume = 0.9f;
            [Tooltip("The burp: a burst of confetti (only a look; no candies to eat).")]
            public GameObject burpEffect;
            [Min(0.05f)] public float burpEffectSize = 1f;
        }

        public enum BowlingTimes { Original, Short }
        public enum RollHelp { Current, Reduced, None }

        [Serializable]
        public class BowlingTrial
        {
            [Tooltip("The gate 3 bonus's three rounds. Original: the times on the Ball Valley prefab (120 s each). Short: Short " +
                     "Seconds below. Only the bonus, never the gate's own rounds.")]
            public BowlingTimes times = BowlingTimes.Original;
            public float[] shortSeconds = { 45f, 55f, 60f };
            [Tooltip("With Short: what a round asks for, per lane count (1, 2, 3 lanes picked), as a share of the arena's own " +
                     "number of racks. 1 = the same: with a strike 5 s after every rack round 1 takes 38 s (EASY) to 48 s (HARD), more than 45.")]
            public Vector3 shortRacks = new(0.67f, 0.67f, 0.67f);
            [Tooltip("How much the ball is helped onto its lane's pins. Current: as tuned. Reduced: only " +
                     "straightened by Reduced Share of it as it leaves the hand, no homing. None: it rolls exactly as thrown.")]
            public RollHelp help = RollHelp.Current;
            [Range(0f, 1f)] public float reducedShare = 0.5f;
        }

        [Serializable]
        public class SparringTrial
        {
            [Tooltip("A guard raised just in time (a parry) shows it opened him: a sharp sound, a spark on his glove and a " +
                     "surprised face for as long as he can be hit. The opening and the damage are the same as before.")]
            public bool counterCue = true;
            public AudioClip parrySound;
            [Range(0f, 1f)] public float parryVolume = 0.9f;
            public GameObject sparkEffect;
            [Min(0.05f)] public float sparkSize = 0.25f;
            [Tooltip("On Easy his very first attack is one slow jab, to show what a guard and a counter are.")]
            public bool slowFirstJab = true;
            [Tooltip("How much slower that jab's wind-up is.")]
            [Range(1f, 4f)] public float slowTimes = 2f;
            [Tooltip("Before the first bell he holds a glove out: touch it with yours (or wait), then the bell rings.")]
            public bool gloveTouch = true;
            [Min(0f)] public float gloveTouchSeconds = 3f;
            [Tooltip("Back on his feet after a knock-down he sets his head straight with both hands.")]
            public bool straightenHat = true;
            [Tooltip("A separate preset: a player who boxed all the rounds gets at least this many candies. Off: 0 stays 0.")]
            public bool consolation;
            [Min(0)] public int consolationCandies = 5;
        }

        [Serializable]
        public class WhackTrial
        {
            [Tooltip("Two heads whacked by the two mallets almost together: a star burst on both, a double chime and Pair " +
                     "Candies more. Not in a gold frenzy, nor with a skull (coal).")]
            public bool pairs = true;
            [Min(0.02f)] public float pairSeconds = 0.18f;
            [Min(0)] public int pairCandies = 1;
            public AudioClip pairSound;
            [Range(0f, 1f)] public float pairVolume = 0.8f;
            public GameObject pairEffect;
            [Min(0.05f)] public float pairEffectSize = 0.5f;
            [Tooltip("The round's last seconds are a gold frenzy, once a round (frenzy candies, no misses, no skulls, no more time " +
                     "heads). It gives more candies: compare first. Off: the end as before.")]
            public bool goldFinale;
            [Min(1f)] public float finaleSeconds = 5f;
            [Tooltip("A bright jagged rim round a skull (coal at Christmas), so it can't be taken for a dark hole.")]
            public bool skullRim = true;
            public Material rimMaterial;
            [ColorUsage(true, true)] public Color rimColour = new(2f, 0.25f, 0.15f, 1f);
            [Tooltip("On: a skull costs candies, as before. Off: it only ends the row and knocks the mallet away.")]
            public bool skullCostsCandies = true;
            [Tooltip("A post whose mallet flew home (or was let go) shines till the mallet is taken again.")]
            public bool postLight = true;
            public Material postMaterial;
            [ColorUsage(true, true)] public Color postColour = new(0.6f, 1.8f, 0.7f, 1f);
        }

        [Serializable]
        public class BridgeTrial
        {
            [Tooltip("Caught: a hand, a head or a foot shows in front of the player for a moment, whatever moved first.")]
            public bool catchReason = true;
            [Min(0.2f)] public float reasonSeconds = 1.6f;
            public Texture2D handIcon;
            public Texture2D headIcon;
            public Texture2D footIcon;
            public Material iconMaterial;
            [Tooltip("The headset or a controller loses its tracking, or the view is recentred: moving doesn't count until it's " +
                     "back for this long, then the player is measured afresh.")]
            public bool trackingGuard = true;
            [Min(0f)] public float trackingRest = 0.5f;
            [Tooltip("In one frame no hand or head really moves this far, in metres: it's tracking coming back.")]
            [Min(0.05f)] public float trackingJump = 0.35f;
            [Tooltip("STOP! on the board the moment he turns, with his turn sound.")]
            public bool stopSign = true;
            [Tooltip("A separate preset: punched off past the middle, the player starts again from half-way. Off: from the start.")]
            public bool halfwayRestart;
            [Range(0.2f, 0.8f)] public float halfwayShare = 0.5f;
            [Tooltip("Now and then, while he sings, a hasty slime hops past the player and stops in a silly pose. Never in the " +
                     "player's way.")]
            public bool showOff = true;
            [Range(0f, 1f)] public float showOffChance = 0.5f;
        }

        [Serializable]
        public class RunnerTrial
        {
            [Tooltip("A candy magnet and a Fairy shield lie on the road now and then. A run that took one goes on its own best " +
                     "list, not on the board. Off: the run as before.")]
            public bool pickups;
            [Tooltip("Metres between two pick-ups (from, to), the first after First Metres.")]
            public Vector2 pickupEvery = new(90f, 140f);
            [Min(0f)] public float firstMetres = 60f;
            [Min(0.5f)] public float magnetSeconds = 6f;
            [Tooltip("How far candies come from, in metres.")]
            [Min(0.5f)] public float magnetReach = 2.6f;
            [Tooltip("The shield takes one bump; unused it goes after this long, in seconds.")]
            [Min(1f)] public float shieldSeconds = 20f;
            [Tooltip("After it took one, nothing else bumps the player for this long, in seconds.")]
            [Min(0f)] public float shieldAfter = 1.2f;
            [Tooltip("The last seconds of either blink and tick.")]
            [Min(0f)] public float warnSeconds = 2f;
            public Material iconMaterial;
            public Texture2D magnetIcon;
            public Texture2D shieldIcon;
            [Tooltip("The ring on the floor round the player while one works.")]
            public Material ringMaterial;
            public Color magnetColour = new(1f, 0.45f, 0.8f, 1f);
            public Color shieldColour = new(0.5f, 1f, 0.7f, 1f);
            public AudioClip takeSound;
            public AudioClip warnSound;
            public AudioClip shieldBreakSound;
            public GameObject takeEffect;
            public GameObject shieldBreakEffect;
            [Tooltip("The roadside changes as the run goes on: forest at 100 m, candy village at 250, clouds at 500, giant " +
                     "pumpkins at 1,000, then all of them mixed.")]
            public bool scenery = true;
            public float[] sceneryMetres = { 100f, 250f, 500f, 1000f };
            [Tooltip("From here on the parts are mixed, a different one every few road pieces.")]
            [Min(0f)] public float mixMetres = 1500f;
            [Tooltip("Each part's roadside, baked by Set Up Assets (one joined mesh a road piece). An empty part keeps the " +
                     "road as it is.")]
            public RunnerScene[] scenes = Array.Empty<RunnerScene>();
            [Tooltip("The ground beside the road under them: the theme's own (snow with bulbs at Christmas), else the green one.")]
            public Runner.BackRoadSide.Piece[] snowGround = Array.Empty<Runner.BackRoadSide.Piece>();
            public Runner.BackRoadSide.Piece[] greenGround = Array.Empty<Runner.BackRoadSide.Piece>();
            [Tooltip("Now and then the pumpkin behind stumbles: a sound from behind and its shadow falls over the road ahead " +
                     "for a moment. Only a joke: it isn't slower or faster.")]
            public bool stumbleGag = true;
            public Vector2 stumbleEvery = new(18f, 30f);
            public AudioClip stumbleSound;
            [Range(0f, 1f)] public float stumbleVolume = 0.8f;
            public Material shadowMaterial;
        }

        [Serializable]
        public class RunnerScene
        {
            public string name;
            public Runner.BackRoadSide.Piece[] pieces = Array.Empty<Runner.BackRoadSide.Piece>();
        }

        [Header("1. Totem Tower")]
        public TowerTrial tower = new();
        [Header("2. Shooting Slimes (gate 1)")]
        public SlimeTrial slimes = new();
        [Header("3. Snowball Bowling (gate 3)")]
        public BowlingTrial bowling = new();
        [Header("4. Pumpkin Sparring")]
        public SparringTrial sparring = new();
        [Header("5. Whack-a-Pumpkin")]
        public WhackTrial whack = new();
        [Header("6. Snowman Bridge (gate 2)")]
        public BridgeTrial bridge = new();
        [Header("7. Back Road Runner")]
        public RunnerTrial runner = new();

        private static StageTrials shared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => shared = null;

        /// <summary>The trials (everything off when the asset is missing: the stages as they were).</summary>
        public static StageTrials I
        {
            get
            {
                if (shared != null) return shared;
                shared = Resources.Load<StageTrials>(ResourceName);
                if (shared != null) return shared;
                shared = CreateInstance<StageTrials>();
                shared.hideFlags = HideFlags.HideAndDontSave;
                shared.Original();
                return shared;
            }
        }

        /// <summary>Every switch off: the stages exactly as before the plan.</summary>
        public void Original()
        {
            tower.weakSpot = false;
            slimes.interrupt = false;
            bowling.times = BowlingTimes.Original;
            bowling.help = RollHelp.Current;
            sparring.counterCue = sparring.slowFirstJab = sparring.gloveTouch = sparring.straightenHat = sparring.consolation = false;
            whack.pairs = whack.goldFinale = whack.skullRim = whack.postLight = false;
            whack.skullCostsCandies = true;
            bridge.catchReason = bridge.trackingGuard = bridge.stopSign = bridge.halfwayRestart = bridge.showOff = false;
            runner.pickups = runner.scenery = runner.stumbleGag = false;
        }

        /// <summary>What the plan puts in first; everything that changes the balance stays as it was.</summary>
        public void Recommended()
        {
            Original();
            tower.weakSpot = slimes.interrupt = true;
            sparring.counterCue = sparring.slowFirstJab = sparring.gloveTouch = sparring.straightenHat = true;
            whack.pairs = whack.skullRim = whack.postLight = true;
            bridge.catchReason = bridge.trackingGuard = bridge.stopSign = bridge.showOff = true;
            runner.scenery = runner.stumbleGag = true;
        }

        /// <summary>Everything, the experiments too (to try them in the headset).</summary>
        public void Everything()
        {
            Recommended();
            bowling.times = BowlingTimes.Short;
            sparring.consolation = true;
            whack.goldFinale = true;
            whack.skullCostsCandies = false;
            bridge.halfwayRestart = true;
            runner.pickups = true;
        }
    }
}
