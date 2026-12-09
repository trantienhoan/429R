using UnityEngine;

namespace Game.VFX
{
    /// <summary>
    /// The big smoke the player breathes out right after getting high (High Exhale). The game reads the one at
    /// Assets/Resources/High Exhale Settings.asset; without it (or with no Puff in it) there is no exhale.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Effects/High Exhale Settings", fileName = "High Exhale Settings")]
    public class HighExhaleSettings : ScriptableObject
    {
        [Tooltip("The smoke: the shared 3D Smoke_Puff (a burst of chunky see-through puffs). Empty = no exhale.")]
        [SerializeField] private GameObject puff;
        [Tooltip("Seconds after the buff before the breath comes out (the boong's bang goes first).")]
        [Min(0f)]
        [SerializeField] private float delay = 0.35f;
        [Tooltip("How long the breath lasts, in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float seconds = 1.3f;
        [Tooltip("A puff this often, in seconds, along the breath.")]
        [Min(0.02f)]
        [SerializeField] private float puffEvery = 0.065f;
        [Tooltip("How far the breath reaches from the mouth, in metres: where it starts, where it ends.")]
        [SerializeField] private Vector2 reach = new(0.1f, 1.5f);
        [Tooltip("The puffs' size, x Smoke_Puff's (its puffs are up to 17 cm): at the mouth, at the end of the breath.")]
        [SerializeField] private Vector2 size = new(2.5f, 6f);
        [Tooltip("The breath points this far down from where the player looks, in degrees.")]
        [Range(-45f, 45f)]
        [SerializeField] private float down = 10f;
        [Tooltip("How far the end of the breath floats up, in metres (warm smoke rises).")]
        [Min(0f)]
        [SerializeField] private float rise = 0.25f;

        public GameObject Puff => puff;
        public float Delay => delay;
        public float Seconds => seconds;
        public float PuffEvery => puffEvery;
        public Vector2 Reach => reach;
        public Vector2 Size => size;
        public float Down => down;
        public float Rise => rise;

        public const string ResourcePath = "High Exhale Settings";
        private static HighExhaleSettings instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        /// <summary>The settings in Resources, or null (no exhale).</summary>
        public static HighExhaleSettings Instance
        {
            get
            {
                if (!looked)
                {
                    looked = true;
                    instance = Resources.Load<HighExhaleSettings>(ResourcePath);
                }
                return instance;
            }
        }

#if UNITY_EDITOR
        /// <summary>For the setup menu: the smoke it uses.</summary>
        public void SetPuff(GameObject prefab) => puff = prefab;
#endif
    }
}
