using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The Knight protects the Green (plan/game/429-Knight-Protects-the-Green.md, 2026-12-26): its switches and numbers in one
    /// place, Assets/Resources/Protect The Green.asset (Tools > 429 Game > Adventure > Protect The Green). Each part has a
    /// switch of its own; with On off, or the asset gone, the game is the one from before. The rooms' own rows (Under The
    /// Crates, Take Cover, Return To Sender, Build It Back) are in Adventure Settings, Rooms, List.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Protect The Green", fileName = "Protect The Green")]
    public class ProtectSettings : ScriptableObject
    {
        public const string ResourceName = "Protect The Green";

        [Header("The switches")]
        [Tooltip("Off: none of it, the game as it was.")]
        public bool on = true;
        [Tooltip("The protection rooms may come up. Off: the rooms' other variants only (a saved run that had one picks again).")]
        public bool rooms = true;
        [Tooltip("The rooftop's tree makes the little shoot's move before it takes the giants' blow. Looks and sounds only.")]
        public bool treeEcho = true;
        [Tooltip("The small answers between the rooms: a leaf as the seed is taken, one that stands up after a game over, the free Fairy's light. Looks and sounds only.")]
        public bool signs = true;
        [Tooltip("After a win the next runs are Defence I to III (one or two rooms in their changed form), and the Fairy's card has the leaves to pick a lower one.")]
        public bool challenge = true;
        [Tooltip("The final boss goes by these levels (a little health, one more move). Off: by Boss Win Power, stronger with every win, as before.")]
        public bool boss = true;

        [Header("Every protection room")]
        [Tooltip("Seconds without a step forward before the shoot shows the way again, and before it gets easier.")]
        [Min(1f)] public float cueSeconds = 6f;
        [Min(1f)] public float easierSeconds = 12f;
        [Tooltip("Seconds without a step forward before the laughing one comes out by himself, without the reward.")]
        [Min(10f)] public float mostQuietSeconds = 45f;

        [Header("The green shoot")]
        [Tooltip("The Green Seed's own leaf (Magical_Leaf_Mat).")]
        public Material leaf;
        [Tooltip("What it grows out of, and what that stands on (only looks): the soil and the pillar of the rooftop's last seed.")]
        public GameObject soil;
        public GameObject stand;
        [Min(0.1f)] public float shootHeight = 0.4f;
        [Tooltip("The stand's height in shares of the eyes' height (somebody sitting gets a lower one), and at most (metres).")]
        [Range(0.2f, 0.7f)] public float standShare = 0.42f;
        [Min(0.2f)] public float standMost = 0.7f;
        public GameObject greenPuff;
        [Tooltip("The Green answers: a shot stopped, a blow taken. The rooftop's tree plays the same one (its Giant Smash).")]
        public AudioClip saveSound;
        public AudioClip openSound;
        public AudioClip growSound;

        [Header("The shadow")]
        public GameObject shadowPuff;
        [Tooltip("The band that shows where a shot will go (a soft line that adds light).")]
        public Material band;
        public Color shadow = new(0.55f, 0.16f, 0.95f);
        public Color green = new(0.45f, 1f, 0.4f);
        public AudioClip gatherSound;
        public AudioClip missSound;

        [Header("Take Cover (Bedroom)")]
        public GameObject pillow;
        [Tooltip("How far in front of the player the shoot stands (metres).")]
        [Min(0.4f)] public float coverAhead = 0.8f;
        [Tooltip("Where a shot comes from: this far from the shoot, this many degrees off the way the player faces, this high.")]
        [Min(1f)] public float shotFrom = 2.7f;
        [Range(20f, 110f)] public float shotAngle = 55f;
        [Min(0.5f)] public float shotHigh = 1.45f;
        [Tooltip("Seconds the band shows before a shot leaves, how long it flies, and the rest after one.")]
        [Min(0.2f)] public float warnSeconds = 1.2f;
        [Min(0.5f)] public float flySeconds = 1.8f;
        [Min(0f)] public float restSeconds = 1.1f;
        [Min(0.05f)] public float shotSize = 0.24f;
        [Tooltip("How near a hand has to be to the shot to stop it, and to the shoot to raise it (metres).")]
        [Min(0.05f)] public float handReach = 0.2f;
        [Min(0.05f)] public float touchReach = 0.17f;
        [Tooltip("The player's own body stops a shot this far from its middle (metres): never nearer to the eyes.")]
        [Min(0.2f)] public float bodyReach = 0.36f;
        [Tooltip("Seconds a bent shoot waits for a gentle touch before the next shot.")]
        [Min(1f)] public float touchSeconds = 5f;
        [Tooltip("Once it's hard going (Easier Seconds, or two misses), shots fly this much slower and are this much easier to stop.")]
        [Min(1f)] public float easierTimes = 1.35f;
        [Min(1)] public int mostPillows = 4;

        [Header("Under The Crates (Storage)")]
        [Min(0.3f)] public float crateScale = 1f;
        [Tooltip("A knock on wood: the leaf under its box, a block that's in.")]
        public AudioClip tapSound;
        [Tooltip("After a win: seconds the box takes to slide back to the second shoot.")]
        [Min(3f)] public float slideSeconds = 7f;

        [Header("Return To Sender (Living Room)")]
        [Min(0.2f)] public float sealSize = 0.42f;
        [Min(0.08f)] public float ballSize = 0.24f;
        [Tooltip("Seconds a ball flies, the rest after one, and how many may lie about.")]
        [Min(0.8f)] public float throwSeconds = 2.1f;
        [Min(0f)] public float throwRest = 2.4f;
        [Min(2)] public int mostBalls = 4;
        [Tooltip("After a win: the bug that sits on a seal (only looks), how long it stays, and how long a hit keeps it off.")]
        public GameObject coverBug;
        [Min(0.1f)] public float coverBugScale = 0.45f;
        [Min(2f)] public float swapSeconds = 6f, openSeconds = 5f;

        [Header("Build It Back (Playroom)")]
        [Tooltip("One piece of the bridge (metres), how near a block has to be to go in, and how long one lies about before it comes back.")]
        [Min(0.2f)] public float spanLength = 0.36f;
        [Min(0.05f)] public float snapReach = 0.24f;
        [Min(0.5f)] public float backSeconds = 2.5f;

        [Header("The rooftop's tree")]
        [Tooltip("How far it leans back from the giants as they come, and over the Knight before the blow (degrees).")]
        [Range(0f, 20f)] public float treeAway = 4f;
        [Range(0f, 25f)] public float treeOver = 11f;
        [Min(0)] public int treeLeaves = 16;

        [Header("After a win: Defence I to III")]
        [Tooltip("The protection rooms come up this much more often then.")]
        [Min(1f)] public float defenceWeight = 2.5f;

        [Header("After a win: the final boss")]
        [Tooltip("More health a level (0.05 = 5%). Its size and its push stay.")]
        [Min(0f)] public float bossHealth = 0.05f;
        [Tooltip("Defence I: every how many of its slams comes down a second time, how long the ring warns, and how wide it is (times its size).")]
        [Min(1)] public int secondEvery = 3;
        [Min(0.8f)] public float secondWarn = 1.2f;
        [Min(0.3f)] public float secondReach = 0.8f;
        public Color warnColour = new(1f, 0.45f, 0.12f);
        [Tooltip("What the ring and the glowing fists are drawn with: a solid colour (light alone doesn't show on snow).")]
        public Material warn;
        [Tooltip("Defence II: two slow balls: seconds each flies, seconds between two volleys, and how much of a punch's damage one does.")]
        [Min(1f)] public float volleySeconds = 1.8f;
        [Min(2f)] public float volleyEvery = 10f;
        [Range(0f, 1f)] public float volleyShare = 0.5f;
        [Tooltip("Seconds it stands still after either: the player's turn.")]
        [Min(0f)] public float punishSeconds = 2.2f;
        [Tooltip("A blow that hurts lets out a bug (Defence III: one or two): not again within these seconds, and never more alive than this.")]
        [Min(1f)] public float bossBugsEvery = 12f;
        [Min(0)] public int mostBossBugs = 2;

        [Header("After a win: the rebalance (429-Defence-Rebalance, 2026-12-27)")]
        [Tooltip("What each level asks of a fight. A switch off, or no rows: that part is as it was before.")]
        public Defence defence = new();

        /// <summary>One level's numbers, all times what a Calm run has.</summary>
        [System.Serializable]
        public class DefenceLevel
        {
            public string name = "Calm";
            [Tooltip("Ordinary enemies' health.")]
            [Min(0.1f)] public float enemyHealth = 1f;
            [Tooltip("How often enemies and mini bosses attack: their rests are divided by it, never their warnings or their speed.")]
            [Min(0.1f)] public float often = 1f;
            [Tooltip("Their blows on the Knight.")]
            [Min(0f)] public float enemyDamage = 1f;
            [Tooltip("Mini bosses' health.")]
            [Min(0.1f)] public float miniHealth = 1f;
            [Tooltip("The final boss's health.")]
            [Min(0.1f)] public float bossHealth = 1f;
            [Tooltip("The main rooms' Wraps.")]
            [Min(0f)] public float wraps = 1f;
            [Tooltip("The rooms that come in a harder form: a protection room's changed form, or one planned move in the wave.")]
            public string[] rooms = System.Array.Empty<string>();
        }

        [System.Serializable]
        public class Defence
        {
            [Tooltip("Enemies' and mini bosses' numbers.")]
            public bool stats;
            [Tooltip("Enemies use their moves better.")]
            public bool tactics;
            [Tooltip("Which rooms are harder goes by the levels' lists.")]
            public bool rooms;
            [Tooltip("The final boss's health by the levels, his moves added up, his three phases.")]
            public bool boss;
            [Tooltip("The main rooms pay more.")]
            public bool pay;
            [Tooltip("Calm, Defence I, II, III.")]
            public DefenceLevel[] levels = System.Array.Empty<DefenceLevel>();
            [Tooltip("Seconds between the blows of enemies that attack together, at least.")]
            [Min(0f)] public float impactGap = 0.55f;
            [Tooltip("The bug a giant fat one shakes loose (Defence II).")]
            public GameObject fatBug;
        }

        // ------------------------------------------------------------------------------------------------ reading it

        private static ProtectSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        public static ProtectSettings I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<ProtectSettings>(ResourceName);
                }
                return instance;
            }
        }

        /// <summary>For tests: these settings instead of the asset (null: the asset again).</summary>
        public static void Use(ProtectSettings other)
        {
            instance = other;
            looked = other != null;
        }

        public static bool On => I != null && I.on && AdventureSettings.On;
        public static bool RoomsOn => On && I.rooms;
        public static bool EchoOn => On && I.treeEcho;
        public static bool SignsOn => On && I.signs;
        public static bool ChallengeOn => On && I.challenge;
        public static bool BossOn => On && I.boss;

        /// <summary>One of the protection rooms' encounters. (Not the Living Room's: that one is Snowball War since 2026-12-28.)</summary>
        public static bool Is(AdventureSettings.EncounterKind kind) =>
            kind >= AdventureSettings.EncounterKind.Uncover && kind <= AdventureSettings.EncounterKind.Bridge && kind != AdventureSettings.EncounterKind.Return;
    }
}
