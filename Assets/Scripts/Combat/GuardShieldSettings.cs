using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The guard shield's numbers (Guard Shield): how much it takes, the pose that makes it, and how it breaks. The game
    /// reads the one at Assets/Resources/Guard Shield Settings.asset; without it, these defaults.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Combat/Guard Shield Settings", fileName = "Guard Shield Settings")]
    public class GuardShieldSettings : ScriptableObject
    {
        [Header("The shield")]
        [Tooltip("How much damage a new shield takes before it breaks (user 2026-11-29: \"can take 10 damage at start\").")]
        [Min(1f)]
        [SerializeField] private float strength = 10f;
        [Tooltip("How much more it takes for every Toughness point (user: \"raise more with Player toughness\"): 2 = +2 a " +
                 "point, 30 at 10 points. Candies', gloves', armor's and a boong's Toughness count too.")]
        [Min(0f)]
        [SerializeField] private float strengthPerToughness = 2f;

        [Header("The pose: both fists up in front of the face")]
        [Tooltip("Seconds both fists must stay up before the shield is made, so a punch passing the face doesn't make one.")]
        [Min(0f)]
        [SerializeField] private float holdSeconds = 0.35f;
        [Tooltip("How far in front of the eyes each fist must be, in metres: nearest, farthest.")]
        [SerializeField] private Vector2 ahead = new Vector2(0.05f, 0.45f);
        [Tooltip("How far to either side of the middle of the face a fist may be, in metres.")]
        [Min(0.05f)]
        [SerializeField] private float side = 0.3f;
        [Tooltip("How far below and above the eyes a fist may be, in metres: below (the chin), above (the forehead).")]
        [SerializeField] private Vector2 height = new Vector2(0.32f, 0.15f);

        [Header("Breaking (nothing shows when it's made: user)")]
        [Tooltip("How many shards it breaks into, in front of the face.")]
        [Min(1)]
        [SerializeField] private int shards = 44;
        [Tooltip("Seconds the shards fly, spinning and fading, before they're gone.")]
        [Min(0.1f)]
        [SerializeField] private float shardSeconds = 0.8f;
        [Tooltip("The shield where it breaks: metres across, and metres in front of the eyes.")]
        [Min(0.1f)]
        [SerializeField] private float breakSize = 0.6f;
        [Min(0.1f)]
        [SerializeField] private float breakDistance = 0.5f;
        [Tooltip("Its glass, and the bright shards among them (Bright Share of them).")]
        [SerializeField] private Color glass = new Color(0.62f, 0.9f, 1f, 0.85f);
        [SerializeField] private Color bright = new Color(1f, 0.86f, 0.45f, 0.95f);
        [Range(0f, 1f)]
        [SerializeField] private float brightShare = 0.3f;
        [Tooltip("A quick soft flash of the whole shield as it breaks: how bright (0 = none).")]
        [Range(0f, 1f)]
        [SerializeField] private float flash = 0.22f;
        [Tooltip("The breaking sound; empty = the punched pop-ups' (Shatter Settings: glass_break_1).")]
        [SerializeField] private AudioClip sound;
        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.8f;

        private const string ResourcePath = "Guard Shield Settings";
        private static GuardShieldSettings instance;

        /// <summary>The settings in Resources (or the defaults).</summary>
        public static GuardShieldSettings Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<GuardShieldSettings>(ResourcePath);
                if (instance == null)
                {
                    instance = CreateInstance<GuardShieldSettings>();
                    instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return instance;
            }
        }

        public float Strength => strength;
        public float StrengthPerToughness => strengthPerToughness;
        public float HoldSeconds => holdSeconds;
        public Vector2 Ahead => ahead;
        public float Side => side;
        public Vector2 Height => height;
        public int Shards => shards;
        public float ShardSeconds => shardSeconds;
        public float BreakSize => breakSize;
        public float BreakDistance => breakDistance;
        public Color Glass => glass;
        public Color Bright => bright;
        public float BrightShare => brightShare;
        public float Flash => flash;
        public AudioClip Sound => sound != null ? sound : Game.Menus.ShatterSettings.Instance.Sound;
        public float Volume => volume;
    }
}
