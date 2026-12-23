using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Every number of the Spitter Box (user, 2026-12-22), one place for all five paper boxes: Assets/Resources/Spitter Box
    /// Settings.asset (made by Tools > 429 Game > Enemies > Spitter Box > Set Up Spitter Boxes). Only the chance is on the boxes
    /// themselves (Spitter Box > Chance, next to the Box Bomb's).
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Enemies/Spitter Box Settings", fileName = "Spitter Box Settings")]
    public class SpitterBoxSettings : ScriptableObject
    {
        private const string ResourceName = "Spitter Box Settings";

        /// <summary>A thing it can spit, and how often against the others.</summary>
        [System.Serializable]
        public class Shot
        {
            public GameObject prefab;
            [Tooltip("How often it's picked, against the others' weights. 0 = never.")]
            [Min(0f)] public float weight = 1f;
        }

        [Header("What it spits")]
        [Tooltip("One is picked at random for every shot, by weight. Each needs a Rigidbody and an XR Grab Interactable on its " +
                 "root. The prefabs are never changed: the flight is put on the copy.")]
        public Shot[] shots = System.Array.Empty<Shot>();

        [Header("Waking up")]
        [Tooltip("A box can't wake until this many seconds after it appeared (rooms drop all their boxes at once).")]
        [Min(0f)] public float spawnGrace = 3f;
        [Tooltip("...and until it has lain still this many seconds.")]
        [Min(0f)] public float stillSeconds = 1f;
        [Tooltip("Slower than this (m/s) counts as lying still. While awake, moving faster than four times this (knocked, " +
                 "falling) stops the attack.")]
        [Min(0.01f)] public float stillSpeed = 0.2f;
        [Tooltip("It wakes when the player's head is this close, in metres, flat along the floor.")]
        [Min(0.5f)] public float activationRange = 5f;
        [Tooltip("...and at most this many metres higher or lower than the box.")]
        [Min(0.5f)] public float activationHeight = 2.5f;
        [Tooltip("It doesn't fire while the player is nearer than this (it waits: the moment to smash it).")]
        [Min(0f)] public float minFiringDistance = 1.5f;
        [Tooltip("The player this far away: it goes back to sleep (its shots left are kept).")]
        [Min(1f)] public float disengageRange = 7f;
        [Tooltip("It has to stand upright, at most this many degrees over (its lid opens upwards).")]
        [Range(5f, 89f)] public float maxTilt = 40f;
        [Tooltip("Free room it needs over its lid, in metres: a box in a shelf or under another box stays asleep.")]
        [Min(0.05f)] public float roomAbove = 0.35f;
        [Tooltip("How wide a clear way it needs to the player, in metres across (about a book).")]
        [Min(0.01f)] public float clearWidth = 0.28f;
        [Tooltip("Its shots start this far from its middle, on the player's side, in metres.")]
        [Min(0f)] public float muzzleForward = 0.1f;
        [Tooltip("Boxes attacking at once, Box Bombs and Spitter Boxes together.")]
        [Min(1)] public int maxAttacking = 1;
        [Tooltip("After its attack ends no box (bomb or spitter) wakes for this many seconds.")]
        [Min(0f)] public float restSeconds = 7f;
        [Tooltip("How often the sleeping boxes look for the player, in seconds (one check for all of them).")]
        [Min(0.05f)] public float checkEvery = 0.2f;

        [Header("The attack")]
        [Min(0.05f)] public float awakeningSeconds = 0.8f;
        [Min(0.05f)] public float preparingSeconds = 0.6f;
        [Min(0.02f)] public float spittingSeconds = 0.15f;
        [Min(0.05f)] public float recoverySeconds = 0.5f;
        [Tooltip("Between two shots, a random time in seconds.")]
        public Vector2 reloadSeconds = new(2f, 3f);
        [Tooltip("Shots until it's exhausted and a plain box again.")]
        [Min(1)] public int maxShots = 3;
        [Min(0.1f)] public float exhaustedSeconds = 1.1f;
        [Tooltip("Ready but with nothing to shoot at (too near, out of sight) this many seconds: it goes back to sleep.")]
        [Min(0.5f)] public float waitSeconds = 6f;

        [Header("The shot")]
        [Tooltip("At most this many of its shots about (flying or lying where they fell) that the player hasn't taken.")]
        [Min(1)] public int maxShotsAbout = 3;
        [Tooltip("It aims this far under the eyes (the upper chest), where they are the moment it spits. It doesn't follow.")]
        [Min(0f)] public float aimBelowEyes = 0.35f;
        [Tooltip("Seconds of flight, for a near player (X, at Min Firing Distance) and a far one (Y, at Activation Range).")]
        public Vector2 flightSeconds = new(0.8f, 1.2f);
        [Tooltip("How much gravity it feels in the enemy's flight: 0 = a straight line, 1 = a high lob.")]
        [Range(0f, 1f)] public float arc = 0.35f;
        [Tooltip("How fast it spins, in radians a second.")]
        [Min(0f)] public float spin = 7f;
        [Tooltip("Its weight while the box's shot flies, in kg (books weigh 100): what it bumps into barely moves.")]
        [Min(0.01f)] public float flightMass = 2f;
        [Tooltip("It hits when its middle comes this close to the line from the player's eyes down to their hips.")]
        [Min(0.05f)] public float hitRadius = 0.25f;
        [Tooltip("How long that line is, in metres under the eyes. Ducking or stepping aside takes it out of the way.")]
        [Min(0.05f)] public float bodyLength = 0.75f;
        [Tooltip("A shot nobody took is gone this many seconds after it was spat (never while it's held).")]
        [Range(3f, 30f)] public float cleanUpSeconds = 10f;

        [Header("Hurting the player")]
        [Tooltip("Sent to the player's Damage FSM (Damage: 6-9 before Toughness).")]
        public string playerEvent = "Damage";
        [Tooltip("The share of it a shot does.")]
        [Range(0f, 3f)] public float damageShare = 1f;

        [Header("The player's answers")]
        [Tooltip("An awake box hit at least this hard (m/s) breaks at once, with its normal drop.")]
        [Min(0f)] public float swatSpeed = 1f;
        [Tooltip("A fist or a held thing moving at least this fast (m/s) knocks the shot back; slower, it only blocks it.")]
        [Min(0f)] public float deflectSpeed = 1.5f;
        [Tooltip("How fast a shot knocked back flies, in m/s, at least.")]
        [Min(1f)] public float deflectFlySpeed = 7f;
        [Tooltip("Knocked back within this many degrees of its box, it flies right at it (0: only where it was knocked).")]
        [Range(0f, 90f)] public float deflectHelp = 50f;
        [Tooltip("A shot thrown or knocked back that hits its own box at least this fast (m/s) breaks the box.")]
        [Min(0f)] public float returnSpeed = 1f;

        [Header("Looks")]
        [Tooltip("Its glow while awake (purple; the Box Bomb's is orange).")]
        [ColorUsage(false, true)] public Color glowColour = new(0.85f, 0.18f, 3.2f, 1f);
        [Min(0.1f)] public float glowPulse = 2.5f;
        [Tooltip("How flat it squashes before it spits (0.7 = 70% of its height) and how tall it stretches as it does.")]
        [Range(0.3f, 1f)] public float squash = 0.72f;
        [Range(1f, 2f)] public float stretch = 1.25f;
        [Tooltip("How high it hops as it wakes, in metres (only its look: the box itself stays put).")]
        [Min(0f)] public float wakeHop = 0.05f;
        [Tooltip("How far it jumps back as it spits, in metres (only its look).")]
        [Min(0f)] public float recoil = 0.07f;
        [Tooltip("How far its lid opens, in degrees.")]
        [Range(0f, 120f)] public float lidAngle = 48f;
        [Tooltip("The eyes' material (the flying slimes' glowing eyes) and glow.")]
        public Material eyeMaterial;
        [ColorUsage(false, true)] public Color eyeGlow = new(1.9f, 1.7f, 0.5f, 1f);
        public Color pupilColour = new(0.05f, 0.02f, 0.06f, 1f);
        [Tooltip("The size of an eye, in metres.")]
        [Min(0.005f)] public float eyeSize = 0.055f;

        [Header("Effects (Effect Pool; never Smoke_Blast)")]
        [Tooltip("The puff as it spits, and the smaller one of its last cough.")]
        public GameObject spitPuff;
        [Min(0.01f)] public float spitPuffSize = 0.4f;
        [Tooltip("Where a shot hits the player, is blocked or knocked back.")]
        public GameObject hitPuff;
        [Min(0.01f)] public float hitPuffSize = 0.3f;
        [Tooltip("Its own shot came back: the box bursts.")]
        public GameObject[] returnEffects = System.Array.Empty<GameObject>();
        [Min(0.01f)] public float returnEffectSize = 0.8f;

        [Header("Sounds")]
        [Tooltip("As it wakes, muffled (it's inside a box).")]
        public AudioClip[] giggles = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float giggleVolume = 0.9f;
        public Vector2 gigglePitch = new(1.25f, 1.45f);
        [Tooltip("How muffled: only sound under this many Hz gets out of the box.")]
        [Range(200f, 22000f)] public float muffle = 1600f;
        [Tooltip("PTOO!")]
        public AudioClip[] spits = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float spitVolume = 0.6f;
        public Vector2 spitPitch = new(1.5f, 1.75f);
        [Tooltip("The P of the PTOO!, at the same moment (empty it when Spits has a whole PTOO!).")]
        public AudioClip[] pops = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float popVolume = 0.9f;
        public Vector2 popPitch = new(0.7f, 0.85f);
        [Tooltip("Exhausted: the last little cough.")]
        public AudioClip[] coughs = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float coughVolume = 0.8f;
        public Vector2 coughPitch = new(0.62f, 0.72f);
        [Tooltip("A shot hits the player, is blocked, or is knocked back.")]
        public AudioClip[] thuds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float thudVolume = 0.8f;
        public Vector2 thudPitch = new(0.9f, 1.1f);

        private static SpitterBoxSettings instance;

        public static SpitterBoxSettings Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<SpitterBoxSettings>(ResourceName);
                if (instance == null)
                {
                    instance = CreateInstance<SpitterBoxSettings>();
                    instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        /// <summary>A shot picked by weight; null when the list has none.</summary>
        public GameObject PickShot()
        {
            float all = 0f;
            foreach (var shot in shots)
                if (shot != null && shot.prefab != null) all += Mathf.Max(0f, shot.weight);
            if (all <= 0f) return null;
            float left = Random.value * all;
            GameObject last = null;
            foreach (var shot in shots)
            {
                if (shot == null || shot.prefab == null || shot.weight <= 0f) continue;
                last = shot.prefab;
                left -= shot.weight;
                if (left <= 0f) break;
            }
            return last;
        }
    }
}
