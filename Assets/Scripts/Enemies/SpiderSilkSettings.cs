using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// How the spiders' silk moves (user, 2026-12-31, plan/game/429-Followup-2026-12-31.md): short threads behind a flying
    /// web shot, a few strips that come off when it's swatted, and a cocoon with spiders in it that stirs now and then.
    /// Three switches, all only looks: hits, flight, spawns and timing know nothing of it.
    /// Lives in Resources as "Spider Silk"; Tools > 429 Game > Enemies > Spider Silk Look > Put On makes it.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Enemies/Spider Silk", fileName = "Spider Silk")]
    public class SpiderSilkSettings : ScriptableObject
    {
        public const string ResourceName = "Spider Silk";

        [Header("Threads behind a flying shot")]
        public bool trails = true;
        [Tooltip("What they're drawn with: one for all of them, white and purple.")]
        public Material thread;
        [Range(1, 3)] public int threadsEach = 2;
        [Tooltip("The most at once, for all shots together; a shot more flies without.")]
        [Range(1, 24)] public int most = 10;
        [Tooltip("How long, in metres, for a shot of the usual size, however fast it flies.")]
        [Range(0.1f, 1.5f)] public float length = 0.45f;
        [Tooltip("How thick at the ball, against its radius.")]
        [Range(0.02f, 0.5f)] public float width = 0.22f;

        [Header("Strips off a swatted shot")]
        public bool shreds = true;

        [Header("A cocoon with spiders in it stirs")]
        public bool wiggles = true;
        [Tooltip("One of the cocoons in sight, every so many seconds.")]
        public Vector2 every = new(2.8f, 5.5f);
        [Tooltip("Only this near the player, in metres.")]
        [Min(0.5f)] public float near = 6f;
        [Min(0.1f)] public float seconds = 0.75f;
        [Range(0f, 30f)] public float degrees = 9f;
        [Range(0f, 0.2f)] public float squash = 0.05f;

        private static SpiderSilkSettings instance;
        private static bool looked;

        /// <summary>The game's settings; null: no such asset, the silk lies still.</summary>
        public static SpiderSilkSettings Instance
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<SpiderSilkSettings>(ResourceName);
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
