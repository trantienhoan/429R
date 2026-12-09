using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The back road's look (user 2026-12-09 picked from the road mock-ups: "1, 2, 3, 4"):
    /// 1. Open sky: from the giant's drop until the run ends, the start rooftop's Skydome is hidden (only its renderers:
    ///    its FIREKILL trigger stays), so the moon sky shows down the road instead of a dark wall in the fog.
    /// 2. Blue night fog: the fog colour turns to Fog Colour over Fog Seconds, and back when the run ends.
    /// 3. Snow floor (Christmas): Floor, when set, is the road's floor in place of Back Road Runner's own. Set by
    ///    Tools > 429 Game > Theme > Christmas Setup > 20 Back Road Snow (a theme row: empty on Halloween).
    /// 4. Lamp posts down both sides, with painted glows (no real lights: Quest): a halo round each bulb and a pool of
    ///    light on the road under it. One post mesh and one glow mesh a road piece.
    /// 5. Roadside (Christmas; user 2026-12-09 "add the bulbs, candy canes and trees too"): Roadside, when set, puts one
    ///    baked roadside mesh on every road piece (Back Road Side). Set by Christmas Setup > 21 Back Road Roadside.
    /// Read from Assets/Resources/Back Road Look.asset (Tools > 429 Game > Runner > Set Up Back Road Look); without it,
    /// or with On unticked, the road looks as it did before.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Back Road Look", fileName = "Back Road Look")]
    public class BackRoadLook : ScriptableObject
    {
        [Tooltip("Off: the road as it was before (dark sky, dark fog, no lamps, the runner's own floor).")]
        [SerializeField] private bool on = true;

        [Header("1. Open sky")]
        [Tooltip("Hide the Skydome's renderers from the giant's drop until the run ends (its colliders stay).")]
        [SerializeField] private bool openSky = true;
        [Tooltip("The dome: a scene root, or a child of one, whose name starts with this.")]
        [SerializeField] private string domeName = "Skydome";

        [Header("2. Night fog")]
        [SerializeField] private bool tintFog = true;
        [Tooltip("The fog's colour on the road (the fog's distances stay as they are).")]
        [SerializeField] private Color fogColour = new(0.16f, 0.21f, 0.33f, 1f);
        [Tooltip("Seconds to turn the fog to its road colour, and back.")]
        [Min(0.05f)]
        [SerializeField] private float fogSeconds = 1.5f;

        [Header("3. Floor (the Christmas theme sets it)")]
        [Tooltip("The road's floor. Empty = Back Road Runner's own (Green Hallway Floor). Christmas Setup > 20 Back Road " +
                 "Snow sets the snow floor here for Christmas.")]
        [SerializeField] private Material floor;

        [Header("4. Lamp posts")]
        [SerializeField] private bool lamps = true;
        [Tooltip("Lamp pairs (one each side) on every road piece (12 m): 2 = a pair every 6 m.")]
        [Range(1, 4)]
        [SerializeField] private int lampPairsPerPiece = 2;
        [Tooltip("The posts, arms and hoods.")]
        [SerializeField] private Material postMaterial;
        [Tooltip("The glows: an additive soft dot; the colours below are put in the mesh.")]
        [SerializeField] private Material glowMaterial;
        [Tooltip("Post height (m, from the road).")]
        [SerializeField] private float postHeight = 2.9f;
        [Tooltip("Posts stand this far out past the road's edge (the side walls keep the player off them).")]
        [SerializeField] private float postOut = 0.45f;
        [Tooltip("The arm reaches this far in from the post, over the road's edge.")]
        [SerializeField] private float armReach = 0.7f;
        [SerializeField] private Color bulbColour = new(1f, 0.88f, 0.6f, 1f);
        [SerializeField] private float bulbSize = 0.3f;
        [SerializeField] private Color haloColour = new(1f, 0.75f, 0.4f, 0.55f);
        [SerializeField] private float haloSize = 1.3f;
        [Tooltip("The light on the road under each lamp. Alpha = how bright.")]
        [SerializeField] private Color poolColour = new(1f, 0.8f, 0.5f, 0.28f);
        [Tooltip("The pool's size: across and along the road (m). It stops at the road's edge.")]
        [SerializeField] private Vector2 poolSize = new(3.2f, 4.5f);

        [Header("5. Roadside (the Christmas theme sets it)")]
        [Tooltip("Off: no roadside even when the theme gives one.")]
        [SerializeField] private bool roadsideOn = true;
        [Tooltip("The roadside pieces (snow field, bulbs, candy canes, pines, small tree, gifts). Empty = none. " +
                 "Christmas Setup > 21 Back Road Roadside bakes it and sets it here for Christmas.")]
        [SerializeField] private BackRoadSide roadside;

        public bool On => on;
        public bool OpenSky => on && openSky;
        public string DomeName => domeName;
        public bool TintFog => on && tintFog;
        public Color FogColour => fogColour;
        public float FogSeconds => fogSeconds;
        public Material Floor => on ? floor : null;
        public bool Lamps => on && lamps && postMaterial != null && glowMaterial != null;
        public int LampPairsPerPiece => lampPairsPerPiece;
        public Material PostMaterial => postMaterial;
        public Material GlowMaterial => glowMaterial;
        public float PostHeight => postHeight;
        public float PostOut => postOut;
        public float ArmReach => armReach;
        public Color BulbColour => bulbColour;
        public float BulbSize => bulbSize;
        public Color HaloColour => haloColour;
        public float HaloSize => haloSize;
        public Color PoolColour => poolColour;
        public Vector2 PoolSize => poolSize;
        public BackRoadSide Roadside => on && roadsideOn && roadside != null && roadside.Count > 0 ? roadside : null;

        public const string ResourcePath = "Back Road Look";
        private static BackRoadLook instance;
        private static bool looked;

        /// <summary>The look asset, or null when it hasn't been made (the road as before).</summary>
        public static BackRoadLook Instance
        {
            get
            {
                if (!looked || instance == null)
                {
                    looked = true;
                    instance = Resources.Load<BackRoadLook>(ResourcePath);
                }
                return instance;
            }
        }

#if UNITY_EDITOR
        /// <summary>Editor menus: on or off.</summary>
        public void SetOn(bool isOn) => on = isOn;

        /// <summary>Editor menus: the lamp materials.</summary>
        public void SetLampMaterials(Material post, Material glow)
        {
            postMaterial = post;
            glowMaterial = glow;
        }
#endif
    }
}
