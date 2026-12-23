using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>The little cloud pond the pumpkin fish live in.</summary>
    public class DreamPond : MonoBehaviour
    {
        public static DreamPond Current { get; private set; }

        [Tooltip("The water's middle, at its surface.")]
        public Transform water;
        [Min(0.2f)] public float radius = 0.7f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
