using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The giant snowman's ice attacks (plan/game/429-Snowman-Ice-Attacks.md, 2026-12-30): their switches and numbers in one
    /// place, Assets/Resources/Snowman Ice Attacks.asset (Tools > 429 Game > Enemies > Snowman Ice Attacks). Every attack has
    /// a switch of its own; with Ice at Off, or the asset gone, he picks his moves as he did before. Only the rooftop's last
    /// giant at Christmas has them, in his last form (Pumpkin Boss Brain, Ice).
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Snowman Ice Attacks", fileName = "Snowman Ice Attacks")]
    public class IceAttackSettings : ScriptableObject
    {
        public const string ResourceName = "Snowman Ice Attacks";

        public enum Master { Off, Trial, On }

        [Header("The switches")]
        [Tooltip("Off: none of it, he fights as before. Trial: in the Editor and in test builds (Development Build) only, until " +
                 "it has been played with a headset. On: everywhere.")]
        public Master ice = Master.Trial;
        [Tooltip("A line of ice splits the floor towards the player; hit, they're slow for a moment and he comes after them.")]
        public bool frostFissure = true;
        [Tooltip("Three big snowballs roll at the player; the first two they break leave snowballs to throw.")]
        public bool avalanche = true;
        [Tooltip("Under 65% health: a ring of ice rolls out from him, with three gaps.")]
        public bool frozenRing = true;
        [Tooltip("Under 65% health: he breathes in and sneezes snow at one side.")]
        public bool snowBreath;
        [Tooltip("Under 65% health: he stomps, and three icicles fall on marks round the player.")]
        public bool icicles;
        [Tooltip("Under 30% health, Defence II and III: five ice columns come up round the player, with a way out.")]
        public bool icePrison;
        [Tooltip("Once a fight, under 30% health: the line, two lines, the ring and his jump, then he's worn out for 3 s. Not in a " +
                 "fight that has an old last stand of its own (Defence).")]
        public bool lastLaugh;
        [Tooltip("The line gets harder with Defence: I faster, II two lines, III three. Off: one line everywhere.")]
        public bool tierPatterns;

        [Header("When")]
        [Tooltip("No ice for this long after his last form begins.")]
        [Min(0f)] public float grace = 5f;
        [Tooltip("The first chance at a far player shows the line. After that, one roll each time he picks a move.")]
        [Range(0f, 1f)] public float chance = 0.35f;
        [Tooltip("Seconds after an ice attack is over before the next one (and one of his other moves in between).")]
        [Min(0f)] public float rest = 5f;
        [Tooltip("He could have used ice for this long and his other moves always came first: his next jump waits for it. 0: never.")]
        [Min(0f)] public float dueAfter = 8f;
        [Tooltip("The player hurt by ice: no blow of his lands for this long.")]
        [Min(0f)] public float mercy = 1f;
        [Tooltip("The player got away: he stays where he is this long.")]
        [Min(0f)] public float punish = 0.75f;
        [Tooltip("A fixed number: the same rolls every fight (tests). 0: different every time.")]
        public int seed;

        [Header("Frost")]
        [Tooltip("No new frost for this long after one has worn off.")]
        [Min(0f)] public float frostGuard = 1f;
        [Min(0f)] public float frostEase = 0.5f;

        [Header("Frost Fissure")]
        [Tooltip("The player this much further away than his punches reach (metres).")]
        [Min(0f)] public float fissureBuffer = 0.3f;
        [Min(1f)] public float fissureWarn = 1f;
        [Min(2f)] public float laneLength = 10f;
        [Tooltip("Half of the lane's width: the marks and the hit are both exactly this.")]
        [Min(0.2f)] public float laneHalf = 0.7f;
        [Min(1f)] public float laneSpeed = 12f;
        [Tooltip("How much of the front hurts, back from its tip (metres).")]
        [Min(0.05f)] public float laneThick = 0.35f;
        [Range(0f, 0.5f)] public float fissureHurt = 0.05f;
        [Range(0.1f, 1f)] public float fissureFrost = 0.6f;
        [Min(0f)] public float fissureFrostSeconds = 2.2f;
        [Min(0f)] public float fissureEvery = 10f;
        [Tooltip("After a hit he comes at the player for this long at most, no closer than his punches need.")]
        [Min(0f)] public float approach = 1.35f;

        [Header("Snowball Avalanche")]
        [Min(1f)] public float avalancheWarn = 1.25f;
        [Range(1, 5)] public int balls = 3;
        [Min(0.2f)] public float ballRadius = 0.45f;
        public Vector2 ballSpeed = new(3.6f, 4.6f);
        [Min(0.1f)] public float ballGap = 0.35f;
        [Tooltip("The room between two balls' ways, at the player (metres, the balls' own size taken off).")]
        [Min(0.5f)] public float corridor = 1.5f;
        [Range(0f, 0.5f)] public float ballHurt = 0.05f;
        [Tooltip("Only the first ones the player breaks leave snowballs, this many each at most.")]
        [Min(0)] public int givingBalls = 2;
        [Min(0)] public int ammoEach = 2;
        [Min(0f)] public float avalancheEvery = 15f;

        [Header("Frozen Ring")]
        [Range(0f, 1f)] public float ringBelow = 0.65f;
        [Min(1f)] public float ringWarn = 1.2f;
        [Min(0.5f)] public float ringSpeed = 4f;
        [Min(0.1f)] public float ringThick = 0.45f;
        [Tooltip("It has melted by here (metres from him), and at the floor's edge.")]
        [Min(4f)] public float ringReach = 10f;
        [Range(2, 6)] public int gaps = 3;
        [Tooltip("How wide a gap is, in degrees.")]
        [Range(20f, 80f)] public float gapDegrees = 42f;
        [Range(0f, 0.5f)] public float ringHurt = 0.06f;
        [Range(0.1f, 1f)] public float ringFrost = 0.7f;
        [Min(0f)] public float ringFrostSeconds = 2f;
        [Min(0f)] public float ringEvery = 14f;
        [Tooltip("Time a player needs to see it before they move (seconds), and the room they need in a gap (metres).")]
        [Min(0f)] public float reaction = 0.35f;
        [Min(0f)] public float clearance = 0.3f;

        [Header("Giant Snow Breath (its switch is off)")]
        [Min(1f)] public float breathWarn = 1.4f;
        [Min(1f)] public float breathReach = 6f;
        [Range(20f, 120f)] public float breathDegrees = 60f;
        [Min(0.1f)] public float breathSeconds = 0.8f;
        [Min(0f)] public float breathWobble = 1.2f;
        [Range(0f, 0.5f)] public float breathHurt = 0.03f;
        [Range(0.1f, 1f)] public float breathFrost = 0.7f;
        [Min(0f)] public float breathFrostSeconds = 1.5f;
        [Min(0f)] public float breathEvery = 18f;

        [Header("Falling Icicles (its switch is off)")]
        [Min(1f)] public float icicleWarn = 1.2f;
        [Min(0.2f)] public float icicleRadius = 0.6f;
        [Min(0.1f)] public float icicleGap = 0.4f;
        [Range(0f, 0.5f)] public float icicleHurt = 0.04f;
        [Min(0f)] public float icicleEvery = 16f;

        [Header("Ice Prison (its switch is off)")]
        [Range(0f, 1f)] public float prisonBelow = 0.3f;
        [Min(1f)] public float prisonWarn = 1.3f;
        [Min(1f)] public float prisonRadius = 2.2f;
        [Min(1f)] public float prisonWay = 2f;
        [Min(0.5f)] public float prisonSeconds = 3f;
        [Range(0f, 0.5f)] public float prisonHurt = 0.03f;
        [Range(0.1f, 1f)] public float prisonFrost = 0.75f;
        [Min(0f)] public float prisonFrostSeconds = 1.2f;
        [Min(0f)] public float prisonEvery = 22f;

        [Header("The Last Laugh (its switch is off)")]
        [Range(0f, 1f)] public float laughBelow = 0.3f;
        [Min(0f)] public float wornOut = 3f;

        [Header("Looks (made by the menu)")]
        [Tooltip("The crystals: flat colours with their light painted in, so they shine at night and cost little.")]
        public Material ice3d;
        [Tooltip("The rolling balls and the snow he gathers: lit like all the other snow.")]
        public Material snow3d;
        public Material marks;
        [Tooltip("Three clusters of ice, their feet at 0, about 1 m high.")]
        public Mesh[] clusters = System.Array.Empty<Mesh>();
        [Tooltip("An ice tooth of the ring, and the rolling ball (1 m across).")]
        public Mesh tooth;
        public Mesh ball;
        public GameObject chips;
        public GameObject puff;
        [Tooltip("At most this many ice clusters are seen at once; marks are always drawn.")]
        [Range(6, 40)] public int mostClusters = 24;

        [Header("Sounds")]
        [Tooltip("The ice splitting as the warning comes, its blow, and its end.")]
        public AudioClip crackSound;
        public AudioClip breakSound;
        public AudioClip chipSound;
        public AudioClip rollSound;
        [Range(0f, 1f)] public float volume = 0.8f;

        private static IceAttackSettings shared;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            shared = null;
            looked = false;
        }

        /// <summary>The asset, or null (then there's no ice).</summary>
        public static IceAttackSettings I
        {
            get
            {
                if (shared != null || looked) return shared;
                looked = true;
                return shared = Resources.Load<IceAttackSettings>(ResourceName);
            }
        }

        /// <summary>Ice at all, here and now (Trial: the Editor and test builds).</summary>
        public static bool Live => I != null && (I.ice == Master.On || (I.ice == Master.Trial && Debug.isDebugBuild)) && I.Whole;

        // Without its marks there's no warning, so no attack either.
        private bool Whole => marks != null && ice3d != null && snow3d != null && clusters.Length > 0 && clusters[0] != null && tooth != null && ball != null;
    }
}
