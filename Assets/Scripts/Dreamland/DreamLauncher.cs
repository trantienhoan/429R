using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The baseball launcher: throws only when asked. One button = one ball, one = slow pitches until the stop button (or the
    /// player walks off, or enough balls). Each ball is announced by a hiss and a swell of the mouth, and comes in a slow arc past
    /// the plate at about chest height of whoever stands or sits there. The same few balls go round and round; one that's held
    /// is never taken.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamLauncher : MonoBehaviour, IDreamRestore
    {
        public GameObject ballPrefab;
        [Tooltip("Where they fly out.")]
        public Transform mouth;
        [Tooltip("The plate on the floor the balls pass over.")]
        public Transform plate;
        [Tooltip("Swells before a ball comes.")]
        public Transform swells;
        [Header("Buttons")]
        public DreamTouch one;
        public DreamTouch slow, stop;
        [Header("Pitch")]
        [Tooltip("All the balls there ever are.")]
        [Min(1)] public int balls = 8;
        [Tooltip("The time from the mouth to the plate, in seconds: more = slower and higher.")]
        [Min(0.3f)] public float flight = 0.85f;
        [Tooltip("The seconds between slow pitches.")]
        [Min(1f)] public float every = 3.2f;
        [Min(0.1f)] public float warnSeconds = 0.6f;
        [Tooltip("How high it passes the plate, as a share of the player's head height.")]
        [Range(0.2f, 1f)] public float height = 0.68f;
        [Tooltip("How far a ball may be off, in metres.")]
        [Min(0f)] public float spread = 0.07f;
        [Tooltip("Slow pitches stop when the player is further than this from the plate, in metres.")]
        [Min(1f)] public float stopsBeyond = 4f;
        [Tooltip("...and by themselves after this many.")]
        [Min(1)] public int atMost = 20;
        public AudioClip[] warnSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] launchSounds = System.Array.Empty<AudioClip>();

        public bool Pitching { get; private set; }
        public int Thrown { get; private set; }
        public DreamToy LastBall { get; private set; }

        private readonly System.Collections.Generic.List<DreamToy> pool = new();
        private float nextAt = -1f, warned = -1f;
        private int inRow;
        private Vector3 size;

        private void Awake()
        {
            if (swells != null) size = swells.localScale;
            if (one != null) one.Touched += OnOne;
            if (slow != null) slow.Touched += OnSlow;
            if (stop != null) stop.Touched += OnStop;
        }

        private void OnDestroy()
        {
            if (one != null) one.Touched -= OnOne;
            if (slow != null) slow.Touched -= OnSlow;
            if (stop != null) stop.Touched -= OnStop;
        }

        private void OnOne(DreamTouch _)
        {
            Pitching = false;
            if (nextAt < 0f) nextAt = Time.time + warnSeconds;
        }

        private void OnSlow(DreamTouch _)
        {
            Pitching = true;
            inRow = 0;
            if (nextAt < 0f) nextAt = Time.time + warnSeconds + 0.6f;   // time to pick up the bat
        }

        private void OnStop(DreamTouch _) => Stop();

        public void Stop()
        {
            Pitching = false;
            nextAt = -1f;
            warned = -1f;
        }

        private void Update()
        {
            if (swells != null)
            {
                float t = warned >= 0f ? Mathf.Clamp01((Time.time - warned) / warnSeconds) : 0f;
                swells.localScale = Vector3.Lerp(swells.localScale, size * (1f + 0.22f * t), 1f - Mathf.Exp(-14f * Time.deltaTime));
            }
            if (nextAt < 0f) return;
            var head = DreamHands.Head;
            if (Pitching && (head == null || DreamHands.Flat(head.position, plate.position) > stopsBeyond || inRow >= atMost)) { Stop(); return; }
            if (warned < 0f && Time.time >= nextAt - warnSeconds)
            {
                warned = Time.time;
                DreamSound.Play(warnSounds, mouth.position, 0.35f, new Vector2(1f, 1.1f));
            }
            if (Time.time < nextAt) return;
            warned = -1f;
            nextAt = Pitching ? Time.time + every : -1f;
            Throw();
        }

        private void Throw()
        {
            var ball = Ball();
            if (ball == null) return;
            inRow++;
            Thrown++;
            LastBall = ball;
            var head = DreamHands.Head;
            float high = head != null ? Mathf.Clamp((head.position.y - plate.position.y) * height, 0.45f, 1.35f) : 1f;
            var off = Random.insideUnitCircle * spread;
            var to = plate.position + Vector3.up * (high + off.y) + plate.right * off.x;
            ball.gameObject.SetActive(true);
            ball.PutAt(mouth.position, mouth.rotation);
            // The arc that's over the plate after Flight seconds.
            var way = to - mouth.position;
            ball.Body.linearVelocity = way / flight - Physics.gravity * (0.5f * flight);
            ball.Body.angularVelocity = mouth.right * 8f;
            DreamSound.Play(launchSounds, mouth.position, 0.6f, new Vector2(0.95f, 1.08f));
        }

        // The next one: a new one until there are enough, then the one out of a hand the longest.
        private DreamToy Ball()
        {
            if (pool.Count < balls)
            {
                var toy = Instantiate(ballPrefab, mouth.position, mouth.rotation, transform).GetComponent<DreamToy>();
                toy.Lost += Away;
                pool.Add(toy);
                return toy;
            }
            DreamToy old = null;
            foreach (var b in pool)
                if (b != null && !b.IsHeld && (old == null || b.FreeSince < old.FreeSince)) old = b;
            return old;
        }

        private static void Away(DreamToy ball) => ball.gameObject.SetActive(false);

        public void Restore()
        {
            Stop();
            foreach (var b in pool) if (b != null && !b.IsHeld) Away(b);
        }
    }
}
