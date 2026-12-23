using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The way in on the start rooftop: a curled-up pumpkin snoring beside a short bridge, with a glowing moon charm. Touch the
    /// charm (a hand, or the ray) and the player goes to Dreamland. When it can't be now, the charm only shakes its head.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamEntrance : MonoBehaviour
    {
        [Tooltip("The glowing moon.")]
        public DreamTouch charm;
        [Tooltip("Where the player stands again after a visit, facing its forward: clear of the charm.")]
        public Transform marker;
        [Header("The sleeper")]
        public Transform sleeper;
        [Range(0f, 0.3f)] public float breath = 0.07f;
        [Min(0.5f)] public float breathSeconds = 3.6f;
        public AudioClip[] snores = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float snoreVolume = 0.25f;
        public Vector2 snorePitch = new(0.7f, 0.8f);
        [Tooltip("It snores only with the player this near, in metres.")]
        [Min(0f)] public float hearWithin = 6f;
        [Header("The charm")]
        [Min(0f)] public float bob = 0.03f;
        [Min(0f)] public float turnSpeed = 25f;

        private Vector3 sleeperSize, charmAt;
        private float phase, shake;

        private void Awake()
        {
            if (sleeper != null) sleeperSize = sleeper.localScale;
            if (charm == null) return;
            charmAt = charm.transform.localPosition;
            charm.Touched += OnTouched;
        }

        private void OnDestroy()
        {
            if (charm != null) charm.Touched -= OnTouched;
        }

        private void OnTouched(DreamTouch _)
        {
            var session = DreamSession.Instance;
            if (session == null || !session.TryEnter()) shake = 0.5f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float before = phase;
            phase += dt / breathSeconds;
            if (sleeper != null)
            {
                float s = Mathf.Sin(phase * 2f * Mathf.PI) * breath;
                sleeper.localScale = Vector3.Scale(sleeperSize, new Vector3(1f - s * 0.4f, 1f + s, 1f - s * 0.4f));
                if (Mathf.Floor(before) != Mathf.Floor(phase) && !DreamSession.IsAway && DreamHands.Head != null &&
                    DreamHands.Flat(DreamHands.Head.position, sleeper.position) < hearWithin)
                    DreamSound.Play(snores, sleeper.position, snoreVolume, snorePitch);
            }
            if (charm == null) return;
            shake = Mathf.Max(0f, shake - dt);
            charm.transform.localPosition = charmAt + new Vector3(Mathf.Sin(shake * 40f) * shake * 0.08f, Mathf.Sin(Time.time * 1.6f) * bob, 0f);
            charm.transform.Rotate(0f, turnSpeed * dt, 0f, Space.World);
        }
    }
}
