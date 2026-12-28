using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Cloud fishing on the green path (user 2026-12-25, plan/game/429-Green-Path-Cloud-Fishing.md): the three features'
    /// own switches and their numbers. Each one off = the path as it was before it:
    /// - Smooth Ride: the hallway carries the player out softer and faster (Green Hallway, Ride).
    /// - Fish: pumpkin fish swim and leap in the clouds beside the hallway (Cloud Fishing). Only a look.
    /// - Candy Catch: a fish tosses one real candy to grip on the way (Cloud Candy). Needs Fish.
    /// Resources/Cloud Fishing Settings; Tools > 429 Game > Story > Cloud Fishing makes it and switches them. Without the
    /// asset all three are off.
    /// </summary>
    public class CloudFishingSettings : ScriptableObject
    {
        [Header("Switches (off = as it was before)")]
        [Tooltip("The hallway carries the player softer and faster. Off: the old carry (Green Hallway, The Carry).")]
        [SerializeField] private bool smoothRide;
        [Tooltip("Pumpkin fish swim and leap in the clouds beside the hallway.")]
        [SerializeField] private bool fish;
        [Tooltip("A fish tosses a candy to grip: one a crossing at most, two tries. Needs Fish.")]
        [SerializeField] private bool candyCatch;

        [Header("The ride")]
        [Tooltip("Metres a second it eases up to at first, and over how many seconds.")]
        [Min(0.1f)] public float startSpeed = 1.35f;
        [Min(0.05f)] public float startSeconds = 0.5f;
        [Tooltip("The top speed (metres a second), and the seconds it takes to get there after the start.")]
        [Min(0.1f)] public float topSpeed = 5f;
        [Min(0.1f)] public float rampSeconds = 7.5f;
        [Tooltip("How hard it slows down into the portal (metres a second, a second): 3 = from 4.2 m out at 5 m/s.")]
        [Min(0.5f)] public float brake = 3f;

        [Header("The fish (made by the menu)")]
        [Tooltip("The fish's look only: no body, no fishing (Prefabs/Story/Cloud_Fish).")]
        public GameObject fishPrefab;
        [Tooltip("How big they are (1 = the Dreamland's).")]
        [Min(0.1f)] public float fishSize = 2.8f;
        [Tooltip("Metres to the side they swim (the hallway's edge is at 0.8), and how near they come in the leap.")]
        [Min(1f)] public float swimSide = 1.9f;
        [Min(1f)] public float leapSide = 1.45f;
        [Tooltip("How far under the player's eyes the leap's top is (metres), and how long a leap takes (seconds).")]
        [Min(0.3f)] public float leapUnderEyes = 0.6f;
        [Min(0.4f)] public float leapSeconds = 1.2f;
        [Tooltip("Metres out along the hallway where the first and the second fish show their fins, and where they leap.")]
        [Min(0f)] public float firstFin = 3f;
        [Min(0f)] public float firstLeap = 5f;
        [Min(0f)] public float secondFin = 12.5f;
        [Min(0f)] public float secondLeap = 15f;
        [Tooltip("They are up to this many metres later, at random.")]
        [Min(0f)] public float jitter = 0.4f;
        [Tooltip("The last metres before the portal stay clear.")]
        [Min(0f)] public float clearEnd = 7f;
        [Tooltip("How often a small friend leaps along with the first fish, and how often a fish is a golden one.")]
        [Range(0f, 1f)] public float pairShare = 0.25f;
        [Range(0f, 1f)] public float goldenShare = 0.12f;
        [Tooltip("How much of their colour they give off by themselves: at the hallway's start, and in the path's full dark.")]
        [Range(0f, 1f)] public float glowInTheLight = 0.3f;
        [Range(0f, 1f)] public float glowInTheDark = 0.6f;
        [Tooltip("The cloud puffs' material where a fish goes in or out.")]
        public Material splash;
        public AudioClip splashSound;
        [Range(0f, 1f)] public float splashVolume = 0.45f;

        [Header("The candy")]
        [Tooltip("The six candies in the game (Candy Kinds), one picked at random for the whole crossing.")]
        public GameObject[] candies = new GameObject[0];
        [Tooltip("Where it glides, from the player's head as the fish tosses it: to the side, under the eyes and ahead (from, to) in metres.")]
        [Min(0f)] public float catchSide = 0.3f;
        [Min(0.2f)] public float catchUnderEyes = 0.4f;
        public Vector2 catchAhead = new Vector2(0.5f, 0.3f);
        [Tooltip("Seconds it flies from the fish to there, glides beside the player (at most, at least), and takes to sink.")]
        [Min(0.2f)] public float tossSeconds = 0.6f;
        [Min(0.3f)] public float glideSeconds = 1.4f;
        [Min(0.3f)] public float glideAtLeast = 1.2f;
        [Min(0.1f)] public float sinkSeconds = 0.45f;
        [Tooltip("A hand has to be this near the candy's grab ball to grip it (metres): never from afar.")]
        [Min(0.01f)] public float handReach = 0.12f;
        [Tooltip("It can be eaten this many seconds after the grip, so it never goes straight into the mouth.")]
        [Min(0f)] public float eatAfter = 0.3f;
        [Tooltip("The catch: a short buzz in the hand and a small chime.")]
        [Range(0f, 1f)] public float buzz = 0.4f;
        [Min(0f)] public float buzzSeconds = 0.06f;
        public AudioClip catchSound;
        [Range(0f, 1f)] public float catchVolume = 0.45f;

        public bool SmoothRide => smoothRide;
        public bool Fish => fish && fishPrefab != null;
        public bool CandyCatch => candyCatch && Fish && candies != null && candies.Length > 0;

        /// <summary>For the menu and tests: sets the three switches.</summary>
        public void Switch(bool ride, bool withFish, bool withCandy)
        {
            smoothRide = ride;
            fish = withFish;
            candyCatch = withCandy;
        }

        private static CloudFishingSettings instance;

        /// <summary>Resources/Cloud Fishing Settings, or everything off if it is missing.</summary>
        public static CloudFishingSettings Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<CloudFishingSettings>("Cloud Fishing Settings");
                if (instance == null) instance = CreateInstance<CloudFishingSettings>();
                return instance;
            }
        }

        // Read while the game loads, not on the first crossing.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load() => _ = Instance;
    }
}
