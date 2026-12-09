using UnityEngine;

namespace Game.Menus
{
    /// <summary>
    /// The glass-break death (Death Glass; user 2026-12-09, the back road runner: "a few seconds after the hee hee, the
    /// view freezes, the frozen picture cracks like glass, and the pieces fall away as the new run starts underneath").
    /// Read from Assets/Resources/Death Glass Settings.asset (made by Tools > 429 Game > Runner > Set Up Glass Break
    /// Death); without it, nothing happens. Untick On to turn it off.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Death Glass Settings", fileName = "Death Glass Settings")]
    public class DeathGlassSettings : ScriptableObject
    {
        [Tooltip("Off: the runner's death is the plain HEE HEE and black again.")]
        [SerializeField] private bool on = true;

        [Header("When (seconds)")]
        [Tooltip("The view freezes this long after the HEE HEE comes up (the HEE HEE words go at 2.5 s).")]
        [Min(0f)]
        [SerializeField] private float freezeAfter = 2f;
        [Tooltip("The first crack, this long after the freeze.")]
        [Min(0f)]
        [SerializeField] private float crackAfter = 0.12f;
        [Tooltip("The second wave of cracks (the outer rings), this long after the first.")]
        [Min(0f)]
        [SerializeField] private float secondCrackAfter = 1.1f;
        [Tooltip("The cracks run out this fast (metres a second on the pane, which is Distance away).")]
        [Min(0.5f)]
        [SerializeField] private float crackSpeed = 6f;
        [Tooltip("The pieces fall when the new run is there (the black would go). They take this long to fall and fade.")]
        [Min(0.3f)]
        [SerializeField] private float fallSeconds = 1.6f;
        [Tooltip("If the new run never comes, the pieces fall anyway this long after the freeze.")]
        [Min(3f)]
        [SerializeField] private float mostHold = 30f;

        [Header("The frozen picture")]
        [Tooltip("Pixels across (the height follows the view's shape). More = sharper, and a longer one-frame render.")]
        [Range(512, 4096)]
        [SerializeField] private int pictureWidth = 2048;
        [Tooltip("How much of the view the pane covers, in degrees, up-down ...")]
        [Range(60f, 150f)]
        [SerializeField] private float viewHeight = 112f;
        [Tooltip("... and side to side (past any headset's view).")]
        [Range(60f, 160f)]
        [SerializeField] private float viewWidth = 128f;
        [Tooltip("The pane is this far in front of the eyes, in metres.")]
        [Range(0.3f, 3f)]
        [SerializeField] private float distance = 1f;

        [Header("The pieces")]
        [Tooltip("Cracks running out from where it breaks.")]
        [Range(5, 20)]
        [SerializeField] private int rays = 11;
        [Tooltip("Rings of cracks round it.")]
        [Range(2, 8)]
        [SerializeField] private int rings = 5;
        [Tooltip("Share of the outer pieces cut once more, corner to corner.")]
        [Range(0f, 1f)]
        [SerializeField] private float splitShare = 0.45f;
        [Tooltip("The crack lines' width on the pane, in metres.")]
        [Range(0.001f, 0.02f)]
        [SerializeField] private float lineWidth = 0.003f;
        [SerializeField] private Color lineColour = new(0.92f, 0.97f, 1f, 0.9f);
        [Tooltip("A soft glow round each crack line (its alpha), 3.5 times as wide.")]
        [Range(0f, 1f)]
        [SerializeField] private float lineGlow = 0.14f;
        [Tooltip("Share of the ring cracks drawn (the others are only seams where the picture shifts): glass rings " +
                 "don't close.")]
        [Range(0f, 1f)]
        [SerializeField] private float ringLinesShown = 0.45f;
        [Tooltip("Cracks wander off a straight line by up to this share of their length.")]
        [Range(0f, 0.1f)]
        [SerializeField] private float jagged = 0.03f;
        [Tooltip("While it waits for the new run: every this many seconds a few small cracks more (and a tick).")]
        [Min(0.3f)]
        [SerializeField] private float creakEvery = 1.3f;
        [Range(0, 10)]
        [SerializeField] private int creakLines = 4;
        [Tooltip("The bright glass edge on the falling pieces: width on the pane (metres) and alpha.")]
        [Range(0f, 0.02f)]
        [SerializeField] private float rimWidth = 0.005f;
        [Range(0f, 1f)]
        [SerializeField] private float rimAlpha = 0.5f;
        [Tooltip("Pieces fall this hard (metres a second a second).")]
        [Min(0f)]
        [SerializeField] private float gravity = 7f;
        [Tooltip("Pushed away from the eyes, metres a second (lowest, highest).")]
        [SerializeField] private Vector2 pushAway = new(0.4f, 1.4f);
        [Tooltip("Pushed out from where it broke, metres a second (lowest, highest).")]
        [SerializeField] private Vector2 pushOut = new(0.2f, 0.9f);
        [Tooltip("Spin, degrees a second (lowest, highest).")]
        [SerializeField] private Vector2 spin = new(90f, 420f);
        [Tooltip("Pieces near where it broke go first; the farthest this many seconds later.")]
        [Min(0f)]
        [SerializeField] private float fallSpread = 0.25f;

        [Header("Sounds (heard in the player's head)")]
        [SerializeField] private AudioClip[] crackSounds = new AudioClip[0];
        [Range(0f, 1f)]
        [SerializeField] private float crackVolume = 0.8f;
        [Range(0f, 1f)]
        [SerializeField] private float secondCrackVolume = 0.5f;
        [SerializeField] private AudioClip[] shatterSounds = new AudioClip[0];
        [Range(0f, 1f)]
        [SerializeField] private float shatterVolume = 0.9f;
        [Tooltip("The small ticks of the creaking cracks.")]
        [SerializeField] private AudioClip[] creakSounds = new AudioClip[0];
        [Range(0f, 1f)]
        [SerializeField] private float creakVolume = 0.35f;

        [Header("Look")]
        [Tooltip("429/Death Glass (Data/Effects/Death Glass.mat).")]
        [SerializeField] private Material material;

        public bool On => on;
        public float FreezeAfter => freezeAfter;
        public float CrackAfter => crackAfter;
        public float SecondCrackAfter => secondCrackAfter;
        public float CrackSpeed => crackSpeed;
        public float FallSeconds => fallSeconds;
        public float MostHold => mostHold;
        public int PictureWidth => pictureWidth;
        public float ViewHeight => viewHeight;
        public float ViewWidth => viewWidth;
        public float Distance => distance;
        public int Rays => rays;
        public int Rings => rings;
        public float SplitShare => splitShare;
        public float LineWidth => lineWidth;
        public Color LineColour => lineColour;
        public float LineGlow => lineGlow;
        public float RingLinesShown => ringLinesShown;
        public float Jagged => jagged;
        public float CreakEvery => creakEvery;
        public int CreakLines => creakLines;
        public float RimWidth => rimWidth;
        public float RimAlpha => rimAlpha;
        public AudioClip[] CreakSounds => creakSounds;
        public float CreakVolume => creakVolume;
        public float Gravity => gravity;
        public Vector2 PushAway => pushAway;
        public Vector2 PushOut => pushOut;
        public Vector2 Spin => spin;
        public float FallSpread => fallSpread;
        public AudioClip[] CrackSounds => crackSounds;
        public float CrackVolume => crackVolume;
        public float SecondCrackVolume => secondCrackVolume;
        public AudioClip[] ShatterSounds => shatterSounds;
        public float ShatterVolume => shatterVolume;
        public Material Material => material;

        public const string ResourcePath = "Death Glass Settings";
        private static DeathGlassSettings instance;
        private static bool looked;

        /// <summary>The settings asset, or null when it hasn't been made (then there's no glass).</summary>
        public static DeathGlassSettings Instance
        {
            get
            {
                if (!looked || instance == null)
                {
                    looked = true;
                    instance = Resources.Load<DeathGlassSettings>(ResourcePath);
                }
                return instance;
            }
        }

#if UNITY_EDITOR
        /// <summary>Editor menus: on or off, the sounds and the look.</summary>
        public void Set(bool isOn, Material look, AudioClip[] cracks, AudioClip[] shatters, AudioClip[] creaks)
        {
            on = isOn;
            if (look != null) material = look;
            if (cracks != null && cracks.Length > 0) crackSounds = cracks;
            if (shatters != null && shatters.Length > 0) shatterSounds = shatters;
            if (creaks != null && creaks.Length > 0) creakSounds = creaks;
        }

        public void SetOn(bool isOn) => on = isOn;
#endif
    }
}
