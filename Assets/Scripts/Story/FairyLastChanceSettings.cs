using UnityEngine;

namespace Game.Story
{
    /// <summary>The Fairy's last chance at the last boss (Fairy Last Chance): its numbers and looks.</summary>
    [CreateAssetMenu(menuName = "429/Fairy Last Chance")]
    public class FairyLastChanceSettings : ScriptableObject
    {
        public const string ResourceName = "Fairy Last Chance";

        [Tooltip("Off: she never comes; a death with no coin left is a game over, as before.")]
        public bool on = true;
        [Tooltip("How often she comes, the one time a boss fight asks.")]
        [Range(0f, 1f)] public float chance = 0.85f;
        [Tooltip("The health she gives back, as a share of the player's most (rounded up).")]
        [Range(0.05f, 1f)] public float healthShare = 0.85f;
        [Tooltip("Seconds before anything can hurt the player again, once they're up.")]
        [Min(0f)] public float safeSeconds = 2f;
        [Tooltip("Seconds the giant reels where it stands.")]
        [Min(0f)] public float recoilSeconds = 1f;
        [Tooltip("The player's attacks do this many times the damage once they're up (Fairy Boost). 1 = no boost.")]
        [Range(1f, 3f)] public float boostTimes = 1.35f;
        [Tooltip("Seconds that lasts, from the moment they have control again (the safe seconds are part of it).")]
        [Min(0f)] public float boostSeconds = 7f;

        [Header("Her coming (real seconds and metres)")]
        [Min(0.2f)] public float showSeconds = 1f;
        [Tooltip("How far the player falls before she's there (0 = standing, 1 = lying).")]
        [Range(0f, 0.9f)] public float fallShare = 0.4f;
        [Tooltip("How dark the view may be meanwhile.")]
        [Range(0f, 1f)] public float dark = 0.25f;
        [Tooltip("She comes in this far in front of the player's chest, and reaches in to this near.")]
        [Min(0.3f)] public float from = 1.05f;
        [Min(0.25f)] public float to = 0.55f;
        [Tooltip("Her head, this far under the player's eyes.")]
        public float underEyes = 0.02f;
        [Tooltip("Her usual flash as she comes and goes (1 = as big as ever, which fills the whole view from this near; 0 = only " +
                 "its light and sound).")]
        [Range(0f, 1f)] public float flash;
        [Tooltip("The sparkles of the puff of her dust as she comes and goes.")]
        [Min(0)] public int puff = 90;
        [Tooltip("How strong the wisps of her light are.")]
        [Range(0f, 1f)] public float wisps = 0.3f;
        [Tooltip("How far she leans in (degrees).")]
        [Range(0f, 60f)] public float lean = 24f;
        [Tooltip("Her move: both arms out.")]
        public string state = "cheer";
        [Tooltip("The Fairy. Without her, only her light comes.")]
        public GameObject fairy;

        private static FairyLastChanceSettings instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        /// <summary>The settings asset, or the defaults when it's missing.</summary>
        public static FairyLastChanceSettings Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<FairyLastChanceSettings>(ResourceName);
                if (instance == null) instance = CreateInstance<FairyLastChanceSettings>();
                return instance;
            }
        }
    }
}
