using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The fairy hands' numbers (Fairy Hand, Fairy Shape). An empty hand:
    /// - grip only (the index points): the fingertip lights up (lights boongs, like a candle), and once fully charged it
    ///   paints a glowing line in the air; the shape floats a few seconds, and a punch sends it flying as one piece;
    /// - trigger only (the index curls): the palm charges up; let go, the charge stays a few seconds, and the player's
    ///   next hit that hurts (a punch, a throw, a weapon, either hand) does more and stuns longer.
    /// The game reads the one at Assets/Resources/Fairy Hands Settings.asset (Tools > 429 Game > Player > Build Fairy
    /// Hands makes it); without it, these defaults with no looks or sounds.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Combat/Fairy Hands Settings", fileName = "Fairy Hands Settings")]
    public class FairyHandsSettings : ScriptableObject
    {
        public const string ResourcePath = "Fairy Hands Settings";

        [Header("The poses")]
        [Tooltip("How far a button must be squeezed (0 to 1) to count as pressed.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float squeeze = 0.6f;
        [Tooltip("The other button must be below this (0 to 1) to count as let go: grip only = trigger below this, " +
                 "trigger only = grip below this.")]
        [Range(0f, 0.9f)]
        [SerializeField] private float loose = 0.25f;

        [Header("Finger light (grip only, an empty hand pointing)")]
        [Tooltip("Untick to turn the finger light (and the painting) off.")]
        [SerializeField] private bool fingerLight = true;
        [Tooltip("Seconds pointing before the fingertip lights up; lit, it lights a boong like a candle.")]
        [Min(0f)]
        [SerializeField] private float lightAfter = 0.4f;
        [Tooltip("Seconds pointing before it's fully charged: then it paints.")]
        [Min(0.1f)]
        [SerializeField] private float fullAfter = 1.5f;
        [Tooltip("How big the light is at the fingertip, of the light prefab's size (lit / fully charged).")]
        [SerializeField] private Vector2 fingerSize = new Vector2(0.3f, 0.45f);
        [Tooltip("How far around the fingertip light reaches for a boong's bowl, in metres.")]
        [Min(0f)]
        [SerializeField] private float lightReach = 0.05f;

        [Header("Painting (a fully charged finger)")]
        [Tooltip("How long a line one charge paints, in metres. Then the grip must be let go and squeezed again.")]
        [Min(0.1f)]
        [SerializeField] private float ink = 1.5f;
        [Tooltip("The line's width, in metres.")]
        [Min(0.002f)]
        [SerializeField] private float lineWidth = 0.025f;
        [Tooltip("A new point every this many metres the fingertip moves.")]
        [Min(0.002f)]
        [SerializeField] private float pointSpacing = 0.015f;
        [Tooltip("Seconds a finished shape floats in the air before it's gone (user 2026-12-03: \"about 3 seconds\").")]
        [Min(0.5f)]
        [SerializeField] private float shapeSeconds = 3f;
        [Tooltip("A shape shorter than this (metres) is just dropped.")]
        [Min(0f)]
        [SerializeField] private float minShapeLength = 0.08f;

        [Header("Punching a shape")]
        [Tooltip("How fast a fist must move to send a shape flying, in metres per second.")]
        [Min(0.1f)]
        [SerializeField] private float punchSpeed = 1.5f;
        [Tooltip("How fast the shape flies off, in metres per second, and how long before it's gone if it hits nothing.")]
        [Min(1f)]
        [SerializeField] private float flySpeed = 12f;
        [Min(0.2f)]
        [SerializeField] private float flySeconds = 1.5f;
        [Tooltip("Its Weapon Power: hit speed x this / the enemy's Toughness is the hit's power (3 to hurt, 8 for a hard hit). " +
                 "0.65 at 12 m/s = a normal hit, its exact damage, on enemies up to Toughness 2.5 (bugs are 1-2); mini bosses shrug it off.")]
        [Min(0.01f)]
        [SerializeField] private float shapePower = 0.65f;
        [Tooltip("Its damage (Weapon Power): 1, and 1 more for every this many metres of line, up to Max Shape Damage.")]
        [Min(0.05f)]
        [SerializeField] private float metresPerDamage = 0.4f;
        [Min(1)]
        [SerializeField] private int maxShapeDamage = 5;
        [Tooltip("TRIAL 2026-12-24, off: 1 more damage for every Trial Metres instead, so the most (5) comes at 1.4 m; with " +
                 "0.4 it needs 1.6 m, more than one charge's ink. Same shortest line, seed bonus and most damage.")]
        [SerializeField] private bool shorterTiersTrial;
        [Min(0.05f)]
        [SerializeField] private float trialMetresPerDamage = 0.35f;

        [Header("Palm charge (trigger only)")]
        [Tooltip("Untick to turn the palm charge off.")]
        [SerializeField] private bool palmCharge = true;
        [Tooltip("Seconds of holding to charge fully.")]
        [Min(0.1f)]
        [SerializeField] private float chargeSeconds = 2f;
        [Tooltip("Less charge than this (0 to 1) when let go is lost at once.")]
        [Range(0f, 1f)]
        [SerializeField] private float minCharge = 0.2f;
        [Tooltip("Seconds the charge stays after letting go (user 2026-12-03: \"only stays for 3\").")]
        [Min(0.2f)]
        [SerializeField] private float keepSeconds = 3f;
        [Tooltip("The next hit's damage times this at full charge (less charge, less).")]
        [Min(1f)]
        [SerializeField] private float maxDamageTimes = 2f;
        [Tooltip("Seconds that hit stuns at full charge (less charge, less). Bosses aren't stunned.")]
        [Min(0f)]
        [SerializeField] private float maxStunSeconds = 1.5f;
        [Tooltip("How big the palm light is at full charge, of the light prefab's size.")]
        [Min(0.05f)]
        [SerializeField] private float palmSize = 1f;

        [Header("Two-hand beam (palms together, trigger only, then open both hands)")]
        [Tooltip("User 2026-12-03: both empty hands in the trigger-only pose with the palms this close (metres) charge a " +
                 "green ball between them; opening both hands while they're still together shoots a beam from the palms. " +
                 "No name, no tutorial: a fun extra that does real damage.")]
        [SerializeField] private bool beam = true;
        [Tooltip("Palms at most this far apart (metres) to charge.")]
        [Min(0.05f)] [SerializeField] private float beamTouch = 0.2f;
        [Tooltip("Seconds from empty to a full charge.")]
        [Min(0.1f)] [SerializeField] private float beamChargeSeconds = 2f;
        [Tooltip("Opening the hands below this charge (0-1) just lets it fade, no beam.")]
        [Range(0f, 1f)] [SerializeField] private float beamMinCharge = 0.35f;
        [Tooltip("How long a full charge's beam lasts (seconds); a smaller charge lasts less (at least 1 s).")]
        [Min(0.2f)] [SerializeField] private float beamSeconds = 3f;
        [Tooltip("Hands further apart than this (metres) end the beam at once.")]
        [Min(0.1f)] [SerializeField] private float beamBreakGap = 0.45f;
        [Tooltip("How far the beam reaches (metres), and how thick it is (its hit radius and look, at full charge).")]
        [Min(1f)] [SerializeField] private float beamRange = 15f;
        [Min(0.02f)] [SerializeField] private float beamRadius = 0.15f;
        [Min(0.02f)] [SerializeField] private float beamWidth = 0.2f;
        [Tooltip("Damage to the first thing in the beam every Beam Tick seconds (the blast rule: Toughness counts).")]
        [Min(1)] [SerializeField] private int beamDamage = 1;
        [Min(0.05f)] [SerializeField] private float beamTick = 0.2f;
        [Tooltip("The beam goes through what it hits (user 2026-12-25: \"be able to penetrate, just the more stuffs it goes " +
                 "through, the less damage it does\"): this many things at most, enemies, furniture and loose props alike. " +
                 "Walls and the floor always stop it. 0 = it stops at the first thing, as before.")]
        [Range(0, 12)] [SerializeField] private int beamThrough = 5;
        [Tooltip("Each thing it has gone through leaves this share of its damage for the next one (0.7: 100%, 70%, 49% ...). " +
                 "Damage stays whole numbers: a weaker beam hits as hard, less often.")]
        [Range(0.1f, 1f)] [SerializeField] private float beamThroughLeft = 0.7f;
        [Tooltip("The beam turned up this many degrees from its aim (user 2026-12-03: it pointed at the ground; 'rotate is up 35 degree').")]
        [Range(0f, 60f)] [SerializeField] private float beamLift = 35f;
        [Tooltip("User 2026-12-07: the beam shoots the way the hands' pick-up lines point (the two rays' average, from " +
                 "between the palms; no Beam Lift). Off, or rays pointing more than ~150 degrees apart: the old aim (head " +
                 "look + hands, palms, Beam Lift).")]
        [SerializeField] private bool beamAlongRays = true;
        [Tooltip("The beam's look (Prefabs/Player/Fairy_Beam_Glow): the charging ball, weak at first and flashy when full " +
                 "(user 2026-12-04), and the fired beam with its white-hot core. Empty: the plain light ball and line.")]
        [SerializeField] private FairyBeamGlow beamGlow;

        [Header("Seed Power (pieces of the seed picked up since the last HEE HEE)")]
        [Tooltip("User 2026-12-04: \"the more pieces of the seed Player obtains will increase the beam output, damage of " +
                 "drawn thing that hit by punch also ... kept until the Player dies or the game be restarted\"; \"a death " +
                 "only count when heehee show up\" (a revive keeps it). Pieces past this many add nothing (a run has 5-9).")]
        [Min(0)] [SerializeField] private int seedPowerCap = 6;
        [Tooltip("Per piece: the beam reaches this much further (metres), is this much wider (share: 0.1 = +10%), and a " +
                 "full charge lasts this much longer (seconds).")]
        [Min(0f)] [SerializeField] private float seedBeamRange = 1f;
        [Min(0f)] [SerializeField] private float seedBeamWidth = 0.1f;
        [Min(0f)] [SerializeField] private float seedBeamSeconds = 0.25f;
        [Tooltip("The beam's damage per tick goes up by 1 for every this many pieces (2: 1 -> 4 at 6 pieces).")]
        [Min(1)] [SerializeField] private int seedPiecesPerBeamDamage = 2;
        [Tooltip("A punched shape's damage goes up by this much per piece (its most damage too: 5 -> 11 at 6 pieces).")]
        [Min(0)] [SerializeField] private int seedShapeDamage = 1;
        [Tooltip("Picking up a piece: the flash on both palms (Prefabs/Player/Fairy_Seed_Flash; user 2026-12-04: \"make " +
                 "the seed pickup flash flashier too\"). Empty: the plain Fairy burst.")]
        [SerializeField] private SeedFlash seedFlash;
        [Tooltip("Losing it at the HEE HEE: the lost pieces' rings shatter on the black right after (Prefabs/Player/" +
                 "Fairy_Seed_Loss; user 2026-12-04: \"make the seed loss at heehee flashier too\"). Empty: nothing shows.")]
        [SerializeField] private SeedLoss seedLoss;
        [Tooltip("And this sound, a little higher for every piece of Seed Power (the piece's own holy_seed_2 plays too), " +
                 "and its volume.")]
        [SerializeField] private AudioClip seedSound;
        [Range(0f, 1f)]
        [SerializeField] private float seedVolume = 0.5f;

        [Header("Looks and sounds")]
        [Tooltip("The light (Prefabs/Player/Fairy_Light): fingertip and palm.")]
        [SerializeField] private GameObject lightPrefab;
        [Tooltip("The painted line's material.")]
        [SerializeField] private Material lineMaterial;
        [Tooltip("The burst where a flying shape hits, and where a charged hit lands (Prefabs/Player/Fairy_Dart_Hit).")]
        [SerializeField] private GameObject burst;
        [Tooltip("When the finger or the palm is fully charged, and its volume.")]
        [SerializeField] private AudioClip chargedSound;
        [Range(0f, 1f)]
        [SerializeField] private float chargedVolume = 0.35f;
        [Tooltip("When a shape is punched away (one picked at random), its volume.")]
        [SerializeField] private AudioClip[] shotSounds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)]
        [SerializeField] private float shotVolume = 0.6f;
        [Tooltip("When a flying shape or a charged hit lands, its volume.")]
        [SerializeField] private AudioClip hitSound;
        [Range(0f, 1f)]
        [SerializeField] private float hitVolume = 0.8f;
        [Tooltip("When the fingertip lights a boong, its volume.")]
        [SerializeField] private AudioClip boongSound;
        [Range(0f, 1f)]
        [SerializeField] private float boongVolume = 0.6f;

        private static FairyHandsSettings instance;

        public bool Beam => beam;
        public float BeamTouch => beamTouch;
        public float BeamChargeSeconds => beamChargeSeconds;
        public float BeamMinCharge => beamMinCharge;
        public float BeamSeconds => beamSeconds;
        public float BeamBreakGap => beamBreakGap;
        public float BeamRange => beamRange;
        public float BeamRadius => beamRadius;
        public float BeamWidth => beamWidth;
        public int BeamDamage => beamDamage;
        public float BeamTick => beamTick;
        public int BeamThrough => beamThrough;
        public float BeamThroughLeft => beamThroughLeft;
        public float BeamLift => beamLift;
        public bool BeamAlongRays => beamAlongRays;
        public FairyBeamGlow BeamGlow => beamGlow;
        public int SeedPowerCap => seedPowerCap;
        public SeedFlash SeedFlash => seedFlash;
        public SeedLoss SeedLoss => seedLoss;
        public AudioClip SeedSound => seedSound;
        public float SeedVolume => seedVolume;

        /// <summary>The beam's reach (metres) with this much Seed Power.</summary>
        public float BeamRangeFor(int seeds) => beamRange + Mathf.Max(0, seeds) * seedBeamRange;

        /// <summary>The beam's thickness times (1 = none) with this much Seed Power: its hit radius and its look.</summary>
        public float BeamWidthTimes(int seeds) => 1f + Mathf.Max(0, seeds) * seedBeamWidth;

        /// <summary>A full charge's beam seconds with this much Seed Power.</summary>
        public float BeamSecondsFor(int seeds) => beamSeconds + Mathf.Max(0, seeds) * seedBeamSeconds;

        /// <summary>The beam's damage per tick with this much Seed Power.</summary>
        public int BeamDamageFor(int seeds) => beamDamage + Mathf.Max(0, seeds) / Mathf.Max(1, seedPiecesPerBeamDamage);
        public float Squeeze => squeeze;
        public float Loose => loose;
        public bool FingerLight => fingerLight;
        public float LightAfter => lightAfter;
        public float FullAfter => Mathf.Max(fullAfter, lightAfter);
        public Vector2 FingerSize => fingerSize;
        public float LightReach => lightReach;
        public float Ink => ink;
        public float LineWidth => lineWidth;
        public float PointSpacing => pointSpacing;
        public float ShapeSeconds => shapeSeconds;
        public float MinShapeLength => minShapeLength;
        public float PunchSpeed => punchSpeed;
        public float FlySpeed => flySpeed;
        public float FlySeconds => flySeconds;
        public float ShapePower => shapePower;
        public bool PalmCharge => palmCharge;
        public float ChargeSeconds => chargeSeconds;
        public float MinCharge => minCharge;
        public float KeepSeconds => keepSeconds;
        public float PalmSize => palmSize;
        public GameObject LightPrefab => lightPrefab;
        public Material LineMaterial => lineMaterial;
        public GameObject Burst => burst;
        public AudioClip ChargedSound => chargedSound;
        public float ChargedVolume => chargedVolume;
        public AudioClip[] ShotSounds => shotSounds;
        public float ShotVolume => shotVolume;
        public AudioClip HitSound => hitSound;
        public float HitVolume => hitVolume;
        public AudioClip BoongSound => boongSound;
        public float BoongVolume => boongVolume;

        /// <summary>A shape's damage for this much line (metres), with this much Seed Power on top (its most too).</summary>
        public int ShapeDamage(float length, int seeds = 0)
        {
            int extra = Mathf.Max(0, seeds) * seedShapeDamage;
            // (The small extra: a line of exactly 4 steps counts as 4, however it was added up.)
            float steps = shorterTiersTrial ? length / trialMetresPerDamage + 0.001f : length / metresPerDamage;
            return Mathf.Clamp(1 + Mathf.FloorToInt(steps) + extra, 1, maxShapeDamage + extra);
        }

        /// <summary>The damage times for this much palm charge (0 to 1).</summary>
        public float DamageTimes(float charge) => 1f + Mathf.Clamp01(charge) * (maxDamageTimes - 1f);

        /// <summary>The stun seconds for this much palm charge (0 to 1).</summary>
        public float StunSeconds(float charge) => Mathf.Clamp01(charge) * maxStunSeconds;

        /// <summary>The settings in Resources, or the defaults.</summary>
        public static FairyHandsSettings Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<FairyHandsSettings>(ResourcePath);
                if (instance == null)
                {
                    instance = CreateInstance<FairyHandsSettings>();
                    instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

#if UNITY_EDITOR
        /// <summary>For the setup menu: fills in what it built.</summary>
        public void SetUp(GameObject light, Material line, GameObject hitBurst, AudioClip charged, AudioClip[] shots,
            AudioClip hit, AudioClip boong, FairyBeamGlow glow = null, AudioClip seed = null, SeedFlash seedLook = null,
            SeedLoss lossLook = null)
        {
            if (lossLook != null) seedLoss = lossLook;
            if (glow != null) beamGlow = glow;
            if (seed != null) seedSound = seed;
            if (seedLook != null) seedFlash = seedLook;
            lightPrefab = light;
            lineMaterial = line;
            burst = hitBurst;
            chargedSound = charged;
            shotSounds = shots ?? System.Array.Empty<AudioClip>();
            hitSound = hit;
            boongSound = boong;
        }
#endif
    }
}
