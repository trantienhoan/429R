using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The pumpkin boxer: near it, it holds out a glove for a fist bump. After the bump it spars, gently: it holds its gloves up as
    /// pads to tap, and now and then taps back towards a hand, always short of the head. No damage, no push, no score; it stops
    /// when the player walks away.
    /// </summary>
    public class DreamBoxer : DreamFriend
    {
        [Header("Gloves (left, right)")]
        public Transform[] gloves = new Transform[2];
        [Tooltip("Where the right one rests; the left is mirrored. Its own space.")]
        public Vector3 restAtHip = new(0.34f, 0.5f, 0.16f);
        public Vector3 bumpAt = new(0.14f, 0.92f, 0.44f);
        [Tooltip("Where it holds a pad: right side ones; the left is mirrored.")]
        public Vector3[] pads = { new(0.24f, 1.02f, 0.36f), new(0.36f, 0.82f, 0.36f), new(0.12f, 1.15f, 0.34f) };
        [Tooltip("A hand this near a glove taps it, in metres.")]
        [Min(0.03f)] public float tapReach = 0.16f;
        [Min(0.5f)] public float gloveSpeed = 2.5f;
        [Tooltip("Never nearer to the head than this, in metres.")]
        [Min(0.2f)] public float gloveClear = 0.42f;

        [Header("Sparring")]
        [Min(0.5f)] public float offerRange = 1.9f;
        [Tooltip("Stands this far from the player's head, in metres.")]
        [Min(0.6f)] public float standOff = 1.05f;
        [Tooltip("Further away than this from it, they've walked off: it stops.")]
        [Min(1f)] public float stopRange = 2.8f;
        [Min(1f)] public float sparSeconds = 60f;
        [Tooltip("A pad stays up this long, in seconds.")]
        [Min(0.3f)] public float padSeconds = 2.4f;
        [Tooltip("Every so many pads it taps back.")]
        [Min(2)] public int tapsBackEvery = 4;
        public AudioClip[] tapSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] bumpSounds = System.Array.Empty<AudioClip>();

        public bool Sparring { get; private set; }
        public int Taps { get; private set; }
        public int Bumps { get; private set; }
        public int TapsBack { get; private set; }

        private readonly Vector3[] at = new Vector3[2], want = new Vector3[2], punched = new Vector3[2];
        private readonly bool[] inside = new bool[2];
        private float since, padAt, wait;
        private int pad = -1, padSide, padCount;
        private bool back;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < 2; i++) at[i] = want[i] = Side(restAtHip, i);
        }

        private static Vector3 Side(Vector3 v, int i) => i == 0 ? new Vector3(-v.x, v.y, v.z) : v;

        protected override void Think(float dt)
        {
            var head = DreamHands.Head;
            float near = head != null ? DreamHands.Flat(head.position, transform.position) : 100f;
            for (int i = 0; i < 2; i++) want[i] = Side(restAtHip, i);
            if (Sparring)
            {
                if (near > stopRange || Time.time - since > sparSeconds) End();
                else Spar(head, dt);
            }
            else if (near < offerRange)
            {
                // Hello: turns to them, one glove out.
                Face(head.position - transform.position, dt);
                want[1] = bumpAt + Vector3.up * (0.02f * Mathf.Sin(Time.time * 3f));
                if (Touched(1) && Time.time > wait)
                {
                    Bumps++;
                    Punched(1);
                    DreamSound.Play(bumpSounds, gloves[1].position, volume, Vector2.one);
                    Sparring = Busy = true;
                    since = Time.time;
                    pad = -1;
                    padAt = Time.time + 0.9f;
                }
            }
            else GoRest(dt);
            Gloves(head, dt);
        }

        private void Spar(Transform head, float dt)
        {
            if (WalkTo(head.position, standOff + 0.1f, dt)) Face(head.position - transform.position, dt);
            for (int i = 0; i < 2; i++) want[i] = Side(new Vector3(0.24f, 0.78f, 0.24f), i);
            if (pad < 0)
            {
                if (Time.time < padAt) return;
                padSide = Random.value < 0.5f ? 0 : 1;
                pad = Random.Range(0, Mathf.Max(1, pads.Length));
                back = ++padCount % tapsBackEvery == 0;
                padAt = Time.time;
                return;
            }
            float t = Time.time - padAt;
            if (back)
            {
                // A slow tap towards the nearest hand, and home again.
                float d = DreamHands.Nearest(transform.TransformPoint(pads[0]), out var hand);
                var to = hand != null && d < 1.2f ? transform.InverseTransformPoint(DreamHands.At(hand)) : pads[0] + Vector3.forward * 0.15f;
                if (t < 0.8f) want[padSide] = to;
                bool met = Touched(padSide);
                if (met) { TapsBack++; Tapped(padSide); }
                if (met || t > 1.1f) Next(0.5f);
                return;
            }
            want[padSide] = Side(pads[pad], padSide);
            if (Touched(padSide))
            {
                Taps++;
                Tapped(padSide);
                Next(0.35f);
            }
            else if (t > padSeconds) Next(0.3f);
        }

        private void Next(float after)
        {
            pad = -1;
            padAt = Time.time + after;
        }

        private void Tapped(int i)
        {
            Punched(i);
            Joy(0.8f);
            DreamSound.Play(tapSounds, gloves[i].position, volume, new Vector2(0.95f, 1.15f));
        }

        private void Punched(int i) => punched[i] = Vector3.back * 0.12f;

        // A hand came to that glove (one touch until it has left again).
        private bool Touched(int i)
        {
            float d = DreamHands.Nearest(gloves[i].position, out _);
            bool now = d < tapReach;
            bool hit = now && !inside[i];
            inside[i] = now || (inside[i] && d < tapReach * 1.3f);
            return hit;
        }

        private void Gloves(Transform head, float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                if (gloves[i] == null) continue;
                at[i] = Vector3.Lerp(at[i], want[i], 1f - Mathf.Exp(-9f * dt));
                punched[i] = Vector3.Lerp(punched[i], Vector3.zero, 1f - Mathf.Exp(-7f * dt));
                var p = transform.TransformPoint((at[i] + punched[i]) * Grown);
                if (head != null)
                {
                    var off = p - head.position;
                    if (off.sqrMagnitude < gloveClear * gloveClear) p = head.position + off.normalized * gloveClear;
                }
                gloves[i].position = Vector3.MoveTowards(gloves[i].position, p, gloveSpeed * dt);
            }
        }

        private void End()
        {
            Sparring = Busy = false;
            wait = Time.time + 1.5f;
            pad = -1;
            Joy(1f);
            DreamSound.Play(petSounds, Middle, volume, pitch);
        }

        public override void Recall()
        {
            if (Sparring) End();
            base.Recall();
        }
    }
}
