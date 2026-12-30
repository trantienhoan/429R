using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The Last Garden (plan/game/429-Last-Garden-Direction.md, 2026-12-28): its switches and numbers in one place,
    /// Assets/Resources/The Last Garden.asset (Tools > 429 Game > Adventure > The Last Garden). The Knight waters the rooftop's
    /// tree while it's under attack, the tree shelters the Knight, and its last fruits land in the final fight. Every part has
    /// a switch of its own; with On off, or the asset gone, the rooftop is the one from before. All numbers are first tries.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/The Last Garden", fileName = "The Last Garden")]
    public class GardenSettings : ScriptableObject
    {
        public const string ResourceName = "The Last Garden";

        [Header("The switches")]
        [Tooltip("Off: none of it, the rooftop as it was.")]
        public bool on = true;
        [Tooltip("Two warm bowls by the gates melt a thrown snowball (Halloween: pumpkin) into a drop that waters the tree.")]
        public bool water = true;
        [Tooltip("The owner's rule: when the tree takes the giants' blow, the Knight stays on the ground: no throw, no launch " +
                 "sound, no landing, no shake of the view. Off: thrown up and landing unhurt, as before.")]
        public bool grounded = true;
        [Tooltip("A tree that saved the Knight sends its last fruits into the final boss's arena, once.")]
        public bool gift = true;
        [Tooltip("At Christmas the ball in the tree stays a tiny bud until the branches open, and blooms last. Off: it grows with the trunk, as before.")]
        public bool bud = true;
        [Tooltip("As the tree bends over the Knight, a see-through clover of light opens over them; the giants' blow makes it " +
                 "ripple and break. Only a picture. (It needs The Knight Stays On The Ground, and the tree's bend: Tree Echo in " +
                 "Protect The Green.)")]
        public bool shield = true;
        [Tooltip("A bee plucks a ripe fruit off the tree's side and carries it low to a gate; a hit makes it drop it for the " +
                 "Knight. It comes instead of one of the gate's bugs. (It needs the bowls: Water.)")]
        public bool thief = true;
        [Tooltip("One of the gate's spiders webs a branch with fruits; a swing or a drop of water frees it. (It needs the bowls: Water.)")]
        public bool webSpider = true;

        [Header("The warm bowls")]
        [Tooltip("The stone bowl and the flame in it (only their looks).")]
        public GameObject bowl;
        public GameObject flame;
        [Tooltip("Where they stand, from the rooftop's middle (metres): inside the walls, beside two opposite gates.")]
        public Vector3[] bowlAt = { new(2.3f, 0f, 4.7f), new(-2.3f, 0f, -4.7f) };
        [Min(0.2f)] public float bowlHeight = 0.75f, flameHeight = 0.65f;
        [Tooltip("A ball that passes this near the middle of the flame melts (metres).")]
        [Min(0.1f)] public float heat = 0.65f;
        [Tooltip("Seconds into the tree's growing when one ball rolls through the warmth by itself, to show it (0: never).")]
        [Min(0f)] public float showAfter = 3f;

        [Header("The drop")]
        [Tooltip("What it's drawn with (the colours are its own).")]
        public Material facets;
        [Min(0.05f)] public float dropSize = 0.13f;
        public Color water1 = new(0.36f, 0.86f, 1f), water2 = new(0.1f, 0.52f, 0.92f);
        [Tooltip("At Halloween it's glowing sap.")]
        public Color sap1 = new(0.78f, 1f, 0.3f), sap2 = new(0.25f, 0.72f, 0.16f);
        [Tooltip("How high it waits, in shares of the eyes' height, and how far from the Knight (metres).")]
        [Range(0.4f, 0.9f)] public float waitHigh = 0.72f;
        [Min(0.4f)] public float waitNear = 0.85f;
        [Tooltip("Seconds it can be used, the last ones in which it wobbles, and how long a throw in time may still fly after that.")]
        [Min(1f)] public float seconds = 6f;
        [Min(0f)] public float wobble = 2f, grace = 0.75f;
        [Tooltip("Drops at once. More balls stay balls.")]
        [Min(1)] public int most = 2;

        [Header("Watering")]
        [Tooltip("Health a drop gives, as a share of the tree's most, and all drops of one fight together.")]
        [Range(0f, 0.5f)] public float heals = 0.06f;
        [Range(0f, 1f)] public float healsInAll = 0.24f;
        [Tooltip("The first drops, even with the tree unhurt, each open more of the crown: so many times.")]
        [Range(0, 5)] public int grows = 3;
        [Tooltip("Small fruits that open each time (only looks).")]
        [Range(0, 5)] public int fruitsEach = 3;

        [Header("The last gift")]
        [Tooltip("The ordinary ball to throw (Pumpkin_On_Tree; a snowball at Christmas).")]
        public GameObject fruit;
        [Range(1, 6)] public int groups = 3;
        [Range(1, 6)] public int groupOf = 4;
        [Min(0f)] public float groupGap = 0.6f;
        [Tooltip("How far from the Knight a group lands, and what it keeps off the boss (metres).")]
        public Vector2 landsAt = new(1.9f, 3f);
        [Min(0f)] public float offBoss = 3f;

        [Header("The leaf shield")]
        [Tooltip("What it's drawn with (its colours, how see-through it is, how wide its lines are).")]
        public Material shieldPaint;
        [Tooltip("Vertical rise of the canopy above its base (metres). Width follows the rooftop floor.")]
        [Range(1.4f, 4f)] public float shieldSize = 2.1f;
        [Tooltip("Seconds the light takes from the roots to the shield.")]
        [Range(0.2f, 1.5f)] public float shieldRun = 0.7f;
        [Tooltip("A fist that comes down this near to it (metres) makes it ripple before the tree breaks.")]
        [Min(0f)] public float shieldReach = 4f;
        public AudioClip shieldSound;
        public AudioClip shieldHitSound;
        public AudioClip shieldBreakSound;

        [Header("The surprises: when")]
        [Tooltip("Different ones in one defence, one after the other; and in the first, calm one.")]
        [Range(0, 2)] public int surprises = 2, surprisesCalm = 1;
        [Tooltip("Seconds into the fight for the first (never before a ball has shown the way, nor before the tree has the " +
                 "fruits for it: about 50 s in), and seconds between two.")]
        public Vector2 firstAt = new(40f, 48f), surpriseGap = new(4f, 7f);
        [Tooltip("No new one after this many seconds (the song is about 117 long).")]
        [Min(0f)] public float lastAt = 93f;
        [Tooltip("How fast the bee is in the calm defence, as a share.")]
        [Range(0.4f, 1f)] public float calmPace = 0.85f;

        [Header("The thieving bee")]
        public GameObject thiefBee;
        [Tooltip("How much a fruit must have grown on its branch for the bee to want it.")]
        [Range(0.2f, 1f)] public float ripe = 0.65f;
        [Tooltip("Metres a second on its way in, and with the fruit. Seconds it tugs at it.")]
        [Min(0.3f)] public float thiefSpeed = 2.6f, thiefCarry = 1.25f, thiefTug = 1.2f;
        [Tooltip("How low it flies with the fruit, in shares of the eyes' height.")]
        [Range(0.4f, 1f)] public float thiefLow = 0.72f;

        [Header("The web spider")]
        [Tooltip("The web on the branch and its threads (only their looks).")]
        public GameObject webRound;
        public GameObject webStrand;
        [Min(0.4f)] public float webSize = 1.25f;
        [Tooltip("Pale, or nobody sees the threads in the night.")]
        public Color webColour = new(0.86f, 0.9f, 1f);
        [Tooltip("How big the web between its legs gets, times its own.")]
        [Range(1f, 4f)] public float webBallTimes = 1.4f;
        [Tooltip("Fruits it ties up at most, and seconds till it falls by itself.")]
        [Range(0, 4)] public int webHolds = 3;
        [Min(3f)] public float webSeconds = 16f;

        [Header("Looks and sounds (the game's own)")]
        public GameObject steam;
        public GameObject splash;
        public Color green = new(0.45f, 1f, 0.4f);
        public AudioClip meltSound;
        public AudioClip splashSound;
        public AudioClip waterSound;
        public AudioClip landSound;
        public AudioClip snatchSound;
        public AudioClip tearSound;

        private static GardenSettings loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => loaded = null;

        /// <summary>The settings; null when there are none.</summary>
        public static GardenSettings I => loaded != null ? loaded : loaded = Resources.Load<GardenSettings>(ResourceName);

        public static bool WaterOn => I != null && I.on && I.water && I.facets != null && I.fruit != null;
        public static bool Grounded => I != null && I.on && I.grounded;
        public static bool BudOn => I != null && I.on && I.bud;
        public static bool ShieldOn => Grounded && I.shield && I.shieldPaint != null;
        public bool ThiefOn => thief && thiefBee != null;
        public bool WebOn => webSpider && webRound != null && webStrand != null;
        public static bool SurprisesOn => WaterOn && (I.ThiefOn || I.WebOn);
        public static bool GiftOn => I != null && I.on && I.gift && I.fruit != null;

        /// <summary>A splash in the drop's own colour.</summary>
        public void Splash(Vector3 at, float size)
        {
            if (splash == null) return;
            var made = EffectPool.Play(splash, at, size);
            if (made != null && made.TryGetComponent(out Game.VFX.HitSplashTint tint)) tint.Tint(Christmas ? water1 : sap1);
        }

        public static bool Christmas => Game.Themes.ThemeState.Is("Christmas");
    }
}
