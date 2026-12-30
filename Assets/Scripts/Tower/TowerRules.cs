using System;
using UnityEngine;

namespace Game.Tower
{
    /// <summary>Who comes for the tower. (New ones at the end: the settings keep them by number.)</summary>
    public enum TowerKind { Hopper, Ram, Flyer, Gift, King, Stack }

    /// <summary>Front: the supports and the ways in lie ahead (the first greybox). Around: three sides with two dunes each.</summary>
    public enum TowerLayout { Front, Around }

    /// <summary>
    /// The Last Tower's numbers (plan/game/429-Gate1-Last-Tower.md and 429-Tower-Skills-and-Hordes.md; prototype values).
    /// Metres are from the tower's middle on the ground: x to the right, z ahead, into the field.
    /// </summary>
    [Serializable]
    public class TowerRules
    {
        [Serializable]
        public class Slime
        {
            [Min(1f)] public float health = 20f;
            [Tooltip("What one of its attacks takes from a support, and from the Knight on foot (of 100).")]
            [Min(0f)] public float hurts = 4f, hurtsKnight = 50f;
            [Tooltip("Seconds: from one attack to the next, its tell, the leap itself, and how long a stopped attack leaves it dizzy.")]
            [Min(0.1f)] public float every = 1.6f, tell = 0.7f, leap = 0.2f, dizzy = 0.6f;
            [Tooltip("Metres a second, and how high it hops.")]
            [Min(0f)] public float speed = 1.3f, hop = 0.28f;
            [Tooltip("How big it is (of the slime model), its hit ball and its middle at size 1.")]
            [Min(0.1f)] public float size = 0.85f;
            [Tooltip("Metres it stands back from a support before it attacks.")]
            [Min(0f)] public float back = 0f;
            [Tooltip("All around: seconds it's in the air (or runs) from there to the tower's wall. Its tell is as much shorter: it hits at the same moment.")]
            [Min(0.1f)] public float wall = 0.32f;
            [Min(0)] public int points = 10, xp = 1;
            [Tooltip("A big attack: only a few of these tells at once, a moment apart.")]
            public bool heavy;
        }

        [Header("The slimes")]
        public Slime hopper = new();
        public Slime ram = new() { health = 55f, hurts = 18f, hurtsKnight = 100f, every = 4f, tell = 1.2f, leap = 0.4f, dizzy = 1.5f, speed = 1.35f, hop = 0.16f, size = 1.15f, back = 2.5f, wall = 0.55f, points = 25, xp = 3, heavy = true };
        public Slime flyer = new() { health = 20f, hurts = 8f, every = 3f, tell = 1.2f, leap = 0.9f, dizzy = 0.8f, speed = 1.9f, hop = 0.12f, size = 2.4f, points = 10, xp = 1 };
        public Slime gift = new() { dizzy = 1f };
        public Slime king = new() { health = 120f, hurts = 30f, hurtsKnight = 100f, every = 8.6f, tell = 2f, leap = 0.55f, dizzy = 1.5f, speed = 0.75f, hop = 0.2f, size = 2.1f, back = 2f, wall = 0.95f, points = 100, xp = 8, heavy = true };
        [Tooltip("The Jelly Stack: its health, points and XP are its slimes' own, added up. It hurts Stack Times one Hopper's hit (3 at most).")]
        public Slime stack = new() { every = 3.4f, tell = 1.4f, leap = 0.35f, dizzy = 1.1f, speed = 0.95f, hop = 0.2f, size = 1.6f, back = 0.7f, wall = 0.5f, heavy = true };
        [Range(1f, 3f)] public float stackTimes = 2f;
        [Tooltip("The hit ball and its middle of a slime of size 1 (the ground ones; the flyer's middle is where it flies).")]
        [Min(0.01f)] public float ball = 0.34f, middle = 0.403f, flyerBall = 0.15f;

        [Header("The tower")]
        [Min(0.5f)] public float deckHigh = 2.2f;
        [Min(1f)] public float deckWide = 3.6f;
        [Min(1f)] public float support = 100f;
        [Tooltip("Where they attack the left, the middle and the right support, and where they come from.")]
        public Vector2[] pads = { new(-2.9f, 4f), new(0f, 4.9f), new(2.9f, 4f) };
        public Vector2[] mouths = { new(-6f, 12f), new(0f, 15f), new(6f, 12f) };
        [Range(1, 4)] public int perSupport = 2;
        [Tooltip("Metres between the two at one support.")]
        [Min(0.2f)] public float apart = 0.8f;
        [Tooltip("Big tells at once, and seconds from the start of one to the next.")]
        [Range(1, 6)] public int heavies = 2;
        [Min(0f)] public float heavyGap = 1f;
        [Tooltip("How far out and how high the flyers stop, and their bomb's hit ball.")]
        [Min(0f)] public float anchorOut = 2.6f, anchorHigh = 3f, bombBall = 0.2f;

        [Header("All around (the layout says if these count)")]
        [Tooltip("Front: the first greybox, pads and mouths as above. Around: a support every 120 degrees with two dunes to it, a side at a time.")]
        public TowerLayout layout = TowerLayout.Front;
        [Tooltip("The round tower's deck over the ground, and half its wall's width.")]
        [Min(0.5f)] public float aroundHigh = 2.9f;
        [Min(0.3f)] public float wallOut = 1.175f;
        [Tooltip("Metres from the middle: where they wind up for their leap at the wall (in view over the deck's edge, sitting too), the two dunes of a side, the edge of the field, and how far out they go round the tower.")]
        [Min(2f)] public float padOut = 6.8f;
        [Min(2f)] public float duneOut = 11.5f, fieldRound = 13.5f, goRound = 7.6f;
        [Tooltip("The big ones stand back from there by this share of their Back.")]
        [Range(0f, 1f)] public float aroundBack = 0.5f;
        [Tooltip("Where the flyers stop: metres on from there, and how high.")]
        public Vector2 aroundAnchor = new(1.4f, 3.7f);
        [Tooltip("Degrees a dune lies to the side of its support.")]
        [Range(10f, 45f)] public float duneSide = 25f;
        [Tooltip("Seconds a dune shakes before they come out: from a new side, and from the same one. And once a new side is open, seconds in which nothing of it hits yet.")]
        [Min(0f)] public float turnWarn = 4f;
        [Min(0f)] public float sameWarn = 1.5f, turnSafe = 3f;

        public bool Around => layout == TowerLayout.Around;
        /// <summary>The deck over the ground.</summary>
        public float High => Around ? aroundHigh : deckHigh;
        /// <summary>How far back from its place a slime of this kind stands.</summary>
        public float BackOf(TowerKind kind) => Of(kind).back * (Around ? aroundBack : 1f);
        public float AnchorOut => Around ? aroundAnchor.x : anchorOut;
        public float AnchorHigh => Around ? aroundAnchor.y : anchorHigh;
        /// <summary>How many places they come out of: all around two to each side (0 and 1 are support 0's).</summary>
        public int Mouths => Around ? TowerSim.Supports * 2 : mouths.Length;
        /// <summary>Degrees to the right of ahead: support 0 ahead, 1 behind to the right, 2 behind to the left.</summary>
        public static float Bearing(int side) => side * 120f;
        public Vector3 PadAt(int i) => Around ? At(Bearing(i), padOut) : new Vector3(pads[i].x, 0f, pads[i].y);
        public Vector3 MouthAt(int i) => Around ? At(Bearing(i / 2) + (i % 2 == 0 ? -duneSide : duneSide), duneOut) : new Vector3(mouths[i].x, 0f, mouths[i].y);

        private static Vector3 At(float degrees, float far) => new(Mathf.Sin(degrees * Mathf.Deg2Rad) * far, 0f, Mathf.Cos(degrees * Mathf.Deg2Rad) * far);

        [Header("The crowd")]
        [Tooltip("Slimes out at once, all kinds: Quest, PC.")]
        [Range(4, 80)] public int mostQuest = 24, mostPc = 40;
        [Tooltip("Metres round it that the field takes (x to both sides, z from, z to).")]
        public Vector3 field = new(8f, 1.2f, 16f);
        [Header("Merging: a full field with more waiting")]
        [Min(0.1f)] public float mergeLook = 0.5f;
        [Range(2, 6)] public int mergeLeast = 4, mergeMost = 6;
        [Tooltip("Metres round the middle one, seconds they bounce together, and metres from a support (or the Knight) they stay away.")]
        [Min(0.1f)] public float mergeWithin = 1.7f, mergeSeconds = 0.6f, mergeAway = 1.3f, mergeKnight = 4f;
        [Range(0, 6)] public int stacksPerLane = 1;
        [Tooltip("After a merge: this many new ones, then one for each kill, until this many seconds are over.")]
        [Range(0, 10)] public int afterMerge = 2;
        [Min(0f)] public float afterMergeSeconds = 3f;

        [Header("The waves")]
        [Min(0f)] public float between = 3f;
        [Tooltip("Seconds between two of a group, between groups, and what each block of five takes off (x), down to the least.")]
        [Min(0.05f)] public float inGroup = 0.6f, groupGap = 6.5f, groupLeast = 3.5f;
        [Range(0.5f, 1f)] public float blockTimes = 0.92f;
        [Tooltip("The next group comes early with this many or fewer still out.")]
        [Min(0)] public int early = 2;
        [Min(0)] public int waveClear = 100, standing = 25;

        [Header("On foot")]
        [Min(1f)] public float knight = 100f;
        [Tooltip("After one hit, seconds nothing else hurts the Knight.")]
        [Min(0f)] public float guard = 0.8f;
        [Tooltip("Seconds before the first tell, and metres kept clear round the Knight.")]
        [Min(0f)] public float orient = 2.5f, clear = 3f;
        [Tooltip("Where they wait round the Knight, and ordinary ones attacking at once.")]
        [Min(1f)] public float ring = 2.6f;
        [Range(1, 6)] public int footAttackers = 2;
        [Tooltip("An attack that isn't in view: seconds it waits, and how much longer its tell is.")]
        [Min(0f)] public float unseenWaits = 3f;
        [Min(1f)] public float unseenTell = 1.6f;
        [Tooltip("Degrees to each side of where the Knight looks that count as in view.")]
        [Range(20f, 120f)] public float view = 65f;
        [Tooltip("A blocked slime is dizzy for this many seconds.")]
        [Min(0f)] public float blocked = 1.3f;
        [Tooltip("How far from the Knight's middle a leap still hits, more than the slime's own ball.")]
        [Min(0f)] public float body = 0.25f;

        public Slime Of(TowerKind kind) => kind switch
        {
            TowerKind.Ram => ram,
            TowerKind.Flyer => flyer,
            TowerKind.Gift => gift,
            TowerKind.King => king,
            TowerKind.Stack => stack,
            _ => hopper,
        };
    }

    /// <summary>A small random stream of its own: the same seed gives the same waves on every machine.</summary>
    public struct TowerDice
    {
        private uint state;

        public TowerDice(int seed)
        {
            state = (uint)seed * 2654435761u + 1013904223u;
            if (state == 0) state = 1;
            Next();
            Next();
        }

        private uint Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        /// <summary>0 up to, not including, 1.</summary>
        public float Roll() => (Next() >> 8) / 16777216f;
        public float Between(float a, float b) => a + (b - a) * Roll();
        /// <summary>0 up to, not including, most.</summary>
        public int Of(int most) => most <= 1 ? 0 : (int)(Next() % (uint)most);
    }
}
