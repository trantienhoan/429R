using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The ghost balloon: petted, it follows the player about at their side; waved at (a quick hand in the air), it floats home.
    /// </summary>
    public class DreamGhost : DreamFriend
    {
        [Header("Following")]
        [Tooltip("At the player's side: right, and forward, of the head, in metres.")]
        public Vector2 beside = new(1f, 0.55f);
        [Min(0.1f)] public float followSpeed = 1.5f;
        [Tooltip("Floats this high at home, and when it follows, in metres.")]
        public float homeHigh = 0.75f, followHigh = 1f;
        [Min(0f)] public float sway = 0.06f;
        [Header("Waved off")]
        [Min(0.3f)] public float waveRange = 1.7f;
        [Min(0.1f)] public float waveSpeed = 1.2f;
        [Min(0.05f)] public float waveSeconds = 0.35f;
        public AudioClip[] byeSounds = System.Array.Empty<AudioClip>();

        public bool Following { get; private set; }

        private float high, waved, side = 1f, startedAt;

        protected override void Awake()
        {
            high = homeHigh;
            base.Awake();
        }

        protected override bool Walks => false;
        protected override float Float() => high + sway * Mathf.Sin(Time.time * 1.3f);

        protected override void OnPetted(Game.Combat.Fist hand)
        {
            if (Following) return;
            Following = Busy = true;
            startedAt = Time.time;
            waved = 0f;
        }

        protected override void Think(float dt)
        {
            high = Mathf.MoveTowards(high, Following ? followHigh : homeHigh, dt * 0.5f);
            var head = DreamHands.Head;
            if (!Following || head == null) { GoRest(dt); return; }
            var ahead = head.forward;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 0.001f ? ahead.normalized : Vector3.forward;
            var right = new Vector3(ahead.z, 0f, -ahead.x);
            var from = transform.position - head.position;
            // Stays on the side it's on, so it never crosses the view.
            float s = Vector3.Dot(from, right);
            if (Mathf.Abs(s) > 0.5f) side = Mathf.Sign(s);
            var to = head.position + right * (side * beside.x) + ahead * beside.y;
            float far = DreamHands.Flat(to, transform.position);
            if (WalkTo(to, 0.25f, dt, followSpeed * Mathf.Clamp(far, 0.3f, 2.2f))) Face(-from, dt);
            Wave(head, dt);
        }

        private void Wave(Transform head, float dt)
        {
            bool waving = false;
            if (Time.time - startedAt > 1.5f)
                for (int i = 0; i < DreamHands.Count; i++)
                {
                    var hand = DreamHands.Get(i);
                    if (hand == null || hand.IsHolding) continue;
                    var at = DreamHands.At(hand);
                    float d = Vector3.Distance(at, Middle);
                    // (Right on it is petting, not waving; low hands just swing along.)
                    if (d < waveRange && d > radius + 0.14f && at.y > head.position.y - 0.5f && DreamHands.Speed(hand) > waveSpeed) waving = true;
                }
            waved = Mathf.Max(0f, waved + (waving ? dt : -dt * 0.6f));
            if (waved >= waveSeconds) Bye();
        }

        public void Bye()
        {
            if (!Following) return;
            Following = Busy = false;
            waved = 0f;
            Joy(0.7f);
            DreamSound.Play(byeSounds, Middle, volume, pitch);
        }

        public override void Recall()
        {
            Following = false;
            base.Recall();
        }
    }
}
