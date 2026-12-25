using System;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Gate 1's slime field (docs/429-Gate1-Winter-Range.md): one decorated field and two ways to play it, Archery and the
    /// Infinity Hammer. Score only: it's Free Play, nothing of it counts for the campaign.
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
        [Range(4, 24)] public int hammers = 12;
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
        [Tooltip("Slower than this it's a drop, not a throw (metres a second, the hand's).")]
        [Min(0f)] public float dropBelow = 0.9f;
        public AudioClip throwSound;
        [Range(0f, 1f)] public float throwVolume = 0.35f;

        [Header("The field")]
        public Dress christmas = new();
        public Dress halloween = new();
        public Chunks[] chunks = Array.Empty<Chunks>();
        [Tooltip("The puff of a hit that only rattles, and of a hammer that's spent.")]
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
        /// retired, whatever is switched off). Everything that lists a gate's games asks here (the boards, the pan, the last game, the shelf of medals).
        /// </summary>
        public static bool Shows(AdventureSettings.Activity a) =>
            a.gate == 1 ? IsRange(a.kind) && On :
            // (Gates 2 and 3, 2026-12-25: their two games each, never the old ones.)
            a.kind is AdventureSettings.Kind.BoxingArena or AdventureSettings.Kind.FightClub or AdventureSettings.Kind.WinterValley or AdventureSettings.Kind.SnowBowling;
    }
}
