using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// Dreamland's shared numbers (user, 2026-12-22: "make everything configurable in the Inspector"):
    /// Assets/Resources/Dreamland/Dreamland Settings.asset, made by Tools > 429 Game > Dreamland > Build Or Refresh. What belongs to
    /// one station (the launcher, the rod, a friend...) is on that station in the island prefab.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Dreamland Settings", fileName = "Dreamland Settings")]
    public class DreamSettings : ScriptableObject
    {
        public const string ResourceName = "Dreamland/Dreamland Settings";
        public const string IslandResource = "Dreamland/Dreamland_Island";
        public const string EntranceResource = "Dreamland/Dreamland_Entrance";

        public enum Availability { Off, EditorOnly, Everyone }

        [Header("The way in")]
        [Tooltip("Who gets the sleeping pumpkin on the start rooftop. Off = Dreamland isn't in the game at all.")]
        public Availability availability = Availability.Everyone;
        [Tooltip("Only once this save has played a real round to its end at each of the three gates, won or lost (user, 2026-12-29). " +
                 "Before that nothing shows it's there. Off: it's open from the first quiet rooftop; what was played is kept either way.")]
        public bool requireAllGates = true;
        [Tooltip("GAMESTAGES states in which the start rooftop is idle: only then the entrance is there.")]
        public string[] idleStates = { "Stage 1 - The Start" };
        [Tooltip("Where the sleeping pumpkin and its bridge stand on the start rooftop, and which way they face.")]
        public Vector3 entranceAt = new(-3.7f, 0f, -12.4f);
        public float entranceYaw = -80f;
        [Tooltip("The rooftop has been idle this long before the entrance opens, in seconds.")]
        [Min(0f)] public float idleSeconds = 1.5f;
        [Tooltip("The free Fairy's board has a Dreamland card too.")]
        public bool fairyCard = true;
        [Tooltip("Not while a living enemy is this near the player, in metres.")]
        [Min(0f)] public float enemyRange = 25f;

        [Header("The island")]
        [Tooltip("Its middle, far from every stage (they lie within 75 m of the world's middle; the bowling at z 400). Keep z " +
                 "over 0: the back road opens where the head's z is under -20.")]
        public Vector3 islandAt = new(300f, 0f, 20f);
        [Min(0f)] public float fadeOutSeconds = 0.5f;
        [Min(0f)] public float fadeInSeconds = 0.9f;
        [Tooltip("How far the head sees there, in metres (the game: 40).")]
        [Min(40f)] public float seeingDistance = 140f;
        [Tooltip("Off the island's floor by this much (metres) = put back gently where they last stood safely.")]
        [Min(0.2f)] public float recoverBelow = 1.2f;

        [Header("Sound")]
        [Range(0f, 1f)] public float effectsVolume = 1f;
        [Tooltip("The quieter effects option (the bell post by the gramophone) plays the effects this loud.")]
        [Range(0f, 1f)] public float quietEffects = 0.35f;

        [Header("Paint")]
        [Tooltip("The island's paints: the buckets, the paint slime and the rockets all use these.")]
        public Color[] paints =
        {
            new(1f, 0.22f, 0.24f), new(1f, 0.55f, 0.12f), new(1f, 0.87f, 0.2f), new(0.35f, 0.85f, 0.3f), new(0.25f, 0.6f, 1f), new(0.72f, 0.35f, 1f),
        };
        [Tooltip("Paint stays on a hand this long, in seconds.")]
        [Min(1f)] public float handPaintSeconds = 90f;

        [Header("Caps")]
        [Tooltip("Loose props awake at once; more go to sleep where they lie (never one that's held).")]
        [Min(1)] public int awakeProps = 24;
        [Min(1)] public int activeFriends = 6;
        [Min(1)] public int rocketsAtOnce = 3;

        [Header("Comfort")]
        [Tooltip("Haptic taps (a nibble, a bell). Off: the user's rule is no haptics.")]
        public bool haptics;
        [Tooltip("Fewer firework sparks and no flash.")]
        public bool reducedEffects;

        private static DreamSettings instance;

        public static DreamSettings Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<DreamSettings>(ResourceName);
                if (instance == null)
                {
                    instance = CreateInstance<DreamSettings>();
                    instance.availability = Availability.Off;
                    instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        public bool InThisBuild => availability == Availability.Everyone || (availability == Availability.EditorOnly && Application.isEditor);
    }
}
