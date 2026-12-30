using System;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Gate 1's slime field (docs/429-Gate1-Winter-Range.md): one decorated field and three ways to play it, Archery, the
    /// Infinity Hammer and, once it's won, the Knight's Arsenal. Score only: it's Free Play, nothing of it counts for the campaign.
    /// - On: gate 1 asks only for those two (and BACK). Off: gate 1 is closed for now. Nothing of the old games, their bests
    ///   or their assets is gone either way.
    /// - Defend the Pot is retired (user, 2026-12-25) and has no way in, on or off.
    /// Tools > 429 Game > Adventure > Slime Field sets it up and switches it.
    /// </summary>
    public class WinterRangeSettings : ScriptableObject
    {
        public const string ResourceName = "Winter Range Settings";

        /// <summary>What a piece of the field breaks into.</summary>
        public enum Stuff { Snow, Parcel, Cane, Wood, Pine, Gold, Paper, Needles }

        /// <summary>What the field is dressed in, in one theme.</summary>
        [Serializable]
        public class Dress
        {
            [Tooltip("The boxes of the two piles on the left (any number of looks), and their size (metres).")]
            public GameObject[] boxes = Array.Empty<GameObject>();
            [Min(0.1f)] public float boxSize = 0.5f;
            public Stuff boxStuff = Stuff.Parcel;
            [Tooltip("One block of the low wall on the right.")]
            public GameObject block;
            public Stuff blockStuff = Stuff.Snow;
            [Tooltip("The posts at the wall's ends and under the bell's arch.")]
            public GameObject post;
            public Stuff postStuff = Stuff.Cane;
            [Tooltip("The arch is two tall posts leaning into each other. Off: pillars of blocks with a beam across.")]
            public bool archOfPosts;
            [Tooltip("The arch's beam (stretched across), and the bell in it and on the giant's hat.")]
            public GameObject beam;
            public GameObject bell;
            [Tooltip("The short trees and the things in the far corners.")]
            public GameObject[] trees = Array.Empty<GameObject>();
            public Stuff treeStuff = Stuff.Pine;
            public GameObject sled, crate;
            public Stuff sledStuff = Stuff.Wood;
            [Tooltip("The far trees all round (they don't break).")]
            public GameObject farTree;
            [Tooltip("The ground. Empty: Free Play's own (the snow at Christmas).")]
            public Material ground;
            [Tooltip("The low hills behind them, all round.")]
            public GameObject hills;
            [Tooltip("The giant's hat.")]
            public GameObject hat;
            [Tooltip("What a slime tosses.")]
            public GameObject ball;
        }

        /// <summary>The chunks a kind of thing breaks into: small meshes in one shared material.</summary>
        [Serializable]
        public class Chunks
        {
            public Stuff stuff;
            public Mesh[] meshes = Array.Empty<Mesh>();
            public Material material;
            [Tooltip("How big a chunk is against its mesh (random between), and how many at once.")]
            public Vector2 size = new(0.7f, 1.1f);
            [Range(1, 24)] public int count = 8;
            public AudioClip[] sounds = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float volume = 0.7f;
        }

        [Header("On or off")]
        [Tooltip("Gate 1 is the slime field: Archery and the Infinity Hammer. Off: gate 1 is closed for now.")]
        public bool on = true;

        [Header("A round")]
        [Min(10f)] public float seconds = 60f;
        [Min(0)] public int pop = 10, flyingPop = 15, windUpPop = 25, bonus = 5;
        [Tooltip("Slimes about at once: hopping, flying, giant.")]
        [Range(0, 4)] public int hoppers = 2, flyers = 1, giants = 1;
        [Tooltip("The first giant comes this long after the start, and the second flyer (seconds).")]
        [Min(0f)] public float giantAfter = 8f, secondFlyerAfter = 25f;
        [Tooltip("A popped slime is back this long after (seconds).")]
        [Min(0f)] public float backAfter = 0.9f;
        [Tooltip("Nobody in sight for this long: the nearest one comes to the middle (seconds).")]
        [Min(0.05f)] public float unseenMost = 0.35f;
        [Tooltip("Once no more than this share of the cover stands, one fresh pile of boxes drops in (once a round).")]
        [Range(0f, 0.9f)] public float freshPileShare = 0.35f;

        [Header("Slimes (the user's own two models)")]
        public Game.Bonus.GiantSlime slime;
        public Game.Enemies.FlyingSlime flyer;
        [Min(0.1f)] public float hopperSize = 0.85f, giantSize = 1.9f, flyerSize = 2.4f;
        [Tooltip("The hoppers' jelly paint, a colour each time one comes (none: the slime's own look, as the giant has).")]
        public Material hopperPaint;
        public Color[] hopperColours = { new(0.3f, 0.9f, 0.35f), new(1f, 0.4f, 0.7f), new(0.35f, 0.7f, 1f), new(1f, 0.75f, 0.2f) };
        public Color[] flyerColours = { new(0.35f, 0.95f, 0.35f), new(1f, 0.45f, 0.75f), new(0.4f, 0.75f, 1f), new(1f, 0.85f, 0.25f) };
        public GameObject popEffect;
        [Min(0.01f)] public float popEffectSize = 0.8f;
        public AudioClip[] popSounds = Array.Empty<AudioClip>();
        public AudioClip[] laughs = Array.Empty<AudioClip>();
        public AudioClip[] hopSounds = Array.Empty<AudioClip>();
        public AudioClip bellSound;

        [Header("The hammer")]
        [Tooltip("Only a look: a mesh whose middle is the grip.")]
        public GameObject hammer;
        [Tooltip("The outline waiting at an empty hand.")]
        public GameObject outline;
        [Tooltip("All of them, in the hands and in the air. Two are always kept for the hands.")]
        [Range(4, 32)] public int hammers = 22;
        [Tooltip("A thrown one is gone this long after it left the hand (seconds). It hits something once at most; till then it " +
                 "falls and lies in the snow.")]
        [Range(1f, 15f)] public float gone = 7f;
        [Tooltip("The hand's speed times this (the game's own hammers have 1.4), and never faster than this (metres a second).")]
        [Min(0.1f)] public float throwTimes = 1.4f;
        [Min(1f)] public float throwMost = 16f;
        [Tooltip("Share of gravity that pulls a thrown one down.")]
        [Range(0f, 1.5f)] public float throwGravity = 0.8f;
        [Min(0.02f)] public float hammerRadius = 0.16f;
        [Tooltip("Help for short throws (trial): a throw that isn't a drop flies at least this fast, and is turned this many " +
                 "degrees at most towards a slime it nearly points at (within this many degrees). 0: none.")]
        [Min(0f)] public float helpSpeed = 8f;
        [Range(0f, 30f)] public float helpTurn = 9f;
        [Range(0f, 45f)] public float helpWithin = 16f;
        [Tooltip("A throw that isn't a drop leaves at least this many degrees upward, unless a slime is nearly in line lower " +
                 "down (a grip let go late sends it at the player's own feet). 0: just as the hand went.")]
        [Range(0f, 30f)] public float throwUp = 10f;
        [Tooltip("Slower than this it's a drop, not a throw (metres a second, the hand's).")]
        [Min(0f)] public float dropBelow = 0.9f;
        public AudioClip throwSound;
        [Range(0f, 1f)] public float throwVolume = 0.35f;

        [Header("The Infinity Hammer, a trial (user 2026-12-28: \"this is how I want the throwing hammer game be like\")")]
        [Tooltip("The next hammer waits whole in the empty hand, and one that hit a slime goes at once in a flash and splinters. " +
                 "One that missed still lies in the snow as long as above. Only the Infinity Hammer; the Last Tower's stay as they are. Off: as before.")]
        public bool hammerFlash = true;
        [Tooltip("The hand that's seen goes onto the hammer's handle (a trial, GPT 2026-12-30; needs the slim grip: Tools > 429 Game > " +
                 "Weapons > Grip Trials > Slim Grip). In both games. How it's held and how it flies stay the same.")]
        public bool handOnHammer;
        [Range(0.05f, 0.5f)] public float flashSeconds = 0.12f;
        [Tooltip("Faster throws (trial): up to this many metres a second, all throws in the same measure. Off: as above.")]
        public bool fastThrow;
        [Min(1f)] public float throwFast = 19f;
        [Tooltip("Five in a row (trial, GPT 2026-12-29): a button on the Infinity Hammer's own board plays a round against five slimes " +
                 "in one line that slides from side to side. Its score counts for nothing: no best, no medal, no coins. Off: no button.")]
        public bool hammerRow = true;
        [Min(10f)] public float rowSeconds = 45f;
        [Tooltip("Metres to the line, from one slime to the next, and how far the line slides to either side; seconds there and back.")]
        [Min(2f)] public float rowFar = 6f;
        [Min(0.5f)] public float rowApart = 1.5f;
        [Min(0f)] public float rowSlide = 0.55f;
        [Min(0.5f)] public float rowSwing = 4f;
        [Tooltip("The next one stands in a popped one's place this long after (seconds).")]
        [Min(0f)] public float rowBack = 0.8f;

        [Header("Knight's Arsenal (2026-12-27): the sword and the shield it lends out")]
        [Tooltip("The legendary ones: the game takes their time limit and their wear away, only on its own copies.")]
        public GameObject arsenalSword;
        public GameObject arsenalShield;
        [Tooltip("The lent shield's plate, so the field can be seen past it: this share of its size, how much bigger with the " +
                 "trigger held, and metres lower on its handle. The handle stays as it is.")]
        [Range(0.3f, 1f)] public float shieldSize = 0.65f;
        [Min(1f)] public float shieldBig = 1.45f;
        [Range(0f, 0.2f)] public float shieldLower = 0.05f;
        [Tooltip("Rows and towers: how big a small slime is, and metres from one to the next, side by side and up.")]
        [Min(0.2f)] public float smallSize = 0.6f;
        [Min(0.2f)] public float rowGap = 0.55f, towerGap = 0.42f;
        [Tooltip("Seconds a row or a tower stays, and from one gone to the next.")]
        [Min(1f)] public float groupStays = 4.5f;
        [Min(0f)] public float groupGap = 0.6f;
        [Tooltip("Seconds into the round: the first snowball, the giant.")]
        [Min(0f)] public float ballsFrom = 8f, giantFrom = 40f;
        [Tooltip("Seconds a slime swells before it throws, a ball is on its way, and from one ball done to the next slime that throws.")]
        [Min(0.5f)] public float swellSeconds = 1.2f;
        [Min(0.8f)] public float ballSeconds = 2.1f;
        [Min(0f)] public float ballGap = 2f;
        [Tooltip("Snowballs of the small ones in a round, at most.")]
        [Min(0)] public int ballsMost = 5;
        [Tooltip("The same for the giant's own, and while practising.")]
        [Min(0f)] public float giantGap = 2.2f;
        [Tooltip("No new row or tower comes in these last seconds of a ball on its way.")]
        [Min(0f)] public float quietBefore = 0.8f;
        [Tooltip("From every side of the player and out of the sky. Off: only from the front, as it was first.")]
        public bool allAround = true;
        [Tooltip("The small ones in the sky: their size, and metres above the player's eyes and away from them.")]
        [Min(0.3f)] public float skySize = 1.8f;
        [Min(0.5f)] public float skyHigh = 2.2f, skyFar = 2.9f;
        [Tooltip("One that throws waits this long (seconds) for the player to have it in view, then it starts anyhow.")]
        [Min(0f)] public float seenWithin = 1.6f;
        [Min(0.1f)] public float ballSize = 0.26f, giantBallSize = 0.7f;
        [Tooltip("Small cuts the giant takes (a big one, or his own snowball, is enough).")]
        [Min(1)] public int giantCuts = 3;
        [Tooltip("A cut: the blade's tip moves at least this fast (metres a second), towards the front at least this much (0 to 1), " +
                 "and the next one comes this long after (seconds).")]
        [Min(0.5f)] public float cutSpeed = 3f;
        [Range(-1f, 1f)] public float cutFacing = 0.25f;
        [Min(0f)] public float cutRest = 0.45f;
        [Tooltip("The air blade: metres a second, seconds, half its length, how near counts (metres), and how much bigger with the " +
                 "trigger held.")]
        [Min(1f)] public float bladeSpeed = 12f;
        [Min(0.1f)] public float bladeSeconds = 0.5f;
        [Min(0.1f)] public float bladeHalf = 0.65f, bladeThick = 0.1f;
        [Min(1f)] public float bladeBig = 1.6f;
        [Tooltip("It flies at what the player looks at, within this many degrees to the side.")]
        [Range(0f, 60f)] public float bladeTurn = 25f;
        [Tooltip("A shield pushed forward this fast as the ball lands (metres a second): it goes back faster, through a whole row.")]
        [Min(0.2f)] public float bashSpeed = 1f;
        [Tooltip("The shield's front may point this many degrees off the slime that threw.")]
        [Range(10f, 90f)] public float returnWithin = 60f;
        [Tooltip("A bash through a row: seconds from one slime's squelch to the next one's (they're all gone at once).")]
        [Range(0f, 0.3f)] public float popAfterPop = 0.06f;
        [Tooltip("The signs without words: the gold of the little shield that shows the push, and the controller beside the giant.")]
        public Material signGold;
        public GameObject signController;

        [Header("The field")]
        public Dress christmas = new();
        public Dress halloween = new();
        public Chunks[] chunks = Array.Empty<Chunks>();
        [Tooltip("The puff of a hit that only rattles, and of a hammer that lands.")]
        public GameObject puff;
        [Min(0.01f)] public float puffSize = 0.4f;
        public AudioClip[] knockSounds = Array.Empty<AudioClip>();
        [Tooltip("Fog from and to while there (metres), and the flat light of each theme (no lamp is added).")]
        public Vector2 fog = new(16f, 38f);
        public Color christmasLight = new(0.62f, 0.66f, 0.78f);
        public Color halloweenLight = new(0.52f, 0.46f, 0.5f);
        public GameObject sky;

        public Dress Now => Themes.ThemeState.Is(Themes.ThemeState.Christmas) ? christmas : halloween;

        public Chunks Of(Stuff stuff)
        {
            foreach (var c in chunks) if (c != null && c.stuff == stuff) return c;
            return null;
        }

        // ------------------------------------------------------------------------------------------------ reading it

        private static WinterRangeSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        /// <summary>The asset, or null: there is none.</summary>
        public static WinterRangeSettings I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<WinterRangeSettings>(ResourceName);
                }
                return instance;
            }
        }

        /// <summary>Gate 1 is the slime field now.</summary>
        public static bool On => I != null && I.on;

        /// <summary>This gate is one of the two-choice kind now.</summary>
        public static bool Owns(int gate) => gate == 1 && On;

        public static bool IsRange(AdventureSettings.Kind kind) => kind is AdventureSettings.Kind.RangeBow or AdventureSettings.Kind.RangeHammer;

        /// <summary>
        /// A gate's list shows this game now: each gate has its two new games and nothing else (user, 2026-12-25: the old ones are
        /// retired, whatever is switched off), and gate 1 the Knight's Arsenal once it's won (user, 2026-12-27) and the Last Tower while it's on (2026-12-28). Everything that lists a gate's games asks here (the boards, the pan, the last game, the shelf of medals).
        /// </summary>
        public static bool Shows(AdventureSettings.Activity a) =>
            a.gate == 1 ? On && (IsRange(a.kind) || a.kind == AdventureSettings.Kind.Arsenal && Arsenal.Open || a.kind == AdventureSettings.Kind.LastTower && Game.Tower.TowerSettings.Offered) :
            // (Gates 2 and 3, 2026-12-25: their two games each, never the old ones.)
            a.kind is AdventureSettings.Kind.BoxingArena or AdventureSettings.Kind.FightClub or AdventureSettings.Kind.WinterValley or AdventureSettings.Kind.SnowBowling;
    }
}
