using UnityEngine;

namespace Game.VFX
{
    /// <summary>
    /// The pictures, materials and numbers of the spider web on the player's view (Web On View). Lives in
    /// Resources/Web On View Settings; Tools > 429 Game > Player > Set Up Web On View makes it and fills in the
    /// pictures and materials (it keeps the numbers you changed). Without it there's no web on the view.
    /// </summary>
    public class WebOnViewSettings : ScriptableObject
    {
        [Tooltip("Untick: no web on the view (the heart still shows it).")]
        public bool show = true;

        [Header("Pictures (Assets/Images/Web_On_View; repaint them freely)")]
        [Tooltip("The web splats (429/Particles Overlay, drawn over the scene like the heart HUD, just under it).")]
        public Material splatMaterial;
        [Tooltip("The web at the edge of the view (same shader, just under the splats).")]
        public Material frameMaterial;
        [Tooltip("Web splat pictures (white, see-through round them): each splat picks one at random.")]
        public Texture2D[] splatPictures = new Texture2D[0];
        [Tooltip("The web at the edge of the view, wrapped round it: left to right = once round the view (starting " +
                 "on the right, going up), bottom to top = Frame Inner to Frame Outer degrees off the middle. " +
                 "1: the outer ring, 2: two rings, 3: webbed (three thicker rings, the splat spots linked, a soft rim).")]
        public Texture2D[] framePictures = new Texture2D[0];

        [Header("Where")]
        [Tooltip("Metres from the eyes, like the heart HUD (closer than about half a metre is tiring to focus on).")]
        [Range(0.3f, 2f)]
        public float distance = 0.5f;
        [Tooltip("How big a web splat looks, in degrees across.")]
        [Range(5f, 40f)]
        public float splatDegrees = 21f;
        [Tooltip("The five spots a splat can land on: degrees right (+) / left (-) and up (+) / down (-) of the middle " +
                 "of the view. Keep them 25 degrees or more off the middle and off the heart (16 left, 9 up). The " +
                 "webbed frame picture's threads link these spots: redraw it if you move them.")]
        public Vector2[] spots =
        {
            new(33f, 1f), new(24f, -17f), new(-2f, -27f), new(-27f, -16f), new(25f, 17f),
        };
        [Tooltip("Degrees off the middle of the view where the frame pictures start (their bottom row) and end (top).")]
        public float frameInnerDegrees = 22f;
        public float frameOuterDegrees = 68f;

        [Header("Look")]
        [Range(0f, 1f)] public float splatOpacity = 0.8f;
        [Range(0f, 1f)] public float webbedSplatOpacity = 0.9f;
        [Range(0f, 1f)] public float frameOpacity = 0.62f;
        [Range(0f, 1f)] public float webbedFrameOpacity = 0.82f;
        [Tooltip("The edge of the view starts to web over at this many rings of web (one frame ring), two at one more; " +
                 "webbed (all five) the frame closes in.")]
        [Range(1, 5)]
        public int frameFromRings = 3;

        [Header("Timing (seconds)")]
        [Tooltip("A new splat grows in this fast, then pops (Pop Size bigger) and settles over Pop Seconds, like a new " +
                 "ring on the heart.")]
        public float growSeconds = 0.06f;
        public float popSeconds = 0.25f;
        [Range(0f, 0.5f)] public float popSize = 0.15f;
        [Tooltip("A giant web lands all five splats one after the other this far apart.")]
        public float giantStagger = 0.06f;
        [Tooltip("As the web melts (one ring every 2 s), the oldest splat fades away over this, sliding down a little.")]
        public float meltSeconds = 0.5f;
        public float meltSlide = 0.02f;
        [Tooltip("The edge web fades from one picture to the next over this.")]
        public float frameFadeSeconds = 0.3f;
        [Tooltip("When being webbed ends, everything tears away outwards over this.")]
        public float tearSeconds = 0.4f;
        [Range(0f, 2f)] public float tearPush = 0.5f;
        [Tooltip("Going down or a new run clears the web: it fades over this.")]
        public float clearSeconds = 0.3f;
        [Tooltip("A splat lands on the side its web ball came from when the ball reported itself this recently.")]
        public float hitReportSeconds = 0.5f;

        private static WebOnViewSettings instance;
        private static bool looked;

        /// <summary>Resources/Web On View Settings, or null (then there's no web on the view).</summary>
        public static WebOnViewSettings Instance
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<WebOnViewSettings>("Web On View Settings");
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }
    }
}
