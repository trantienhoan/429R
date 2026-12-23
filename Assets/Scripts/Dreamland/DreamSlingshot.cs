using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The giant slingshot: take hold of the pouch (one hand), pull back and let go. Dots show the way it will fly while it's
    /// pulled. It always has a ball of its own; a loose toy let go at the pouch goes in instead. The speed is capped, and it only
    /// ever throws what lies in the pouch: never the player, a friend or something that's held.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamSlingshot : MonoBehaviour, IDreamRestore
    {
        [Tooltip("The pouch the hand takes (moves with it).")]
        public DreamHandle pouch;
        [Tooltip("The middle between the fork's two tips; its forward is the way it shoots.")]
        public Transform fork;
        public Transform tipLeft, tipRight;
        [Tooltip("The bands: tip - pouch - tip.")]
        public LineRenderer band;
        [Tooltip("The dots of the flight, near to far (children).")]
        public Transform[] dots = System.Array.Empty<Transform>();
        public GameObject ballPrefab;
        [Min(1)] public int balls = 4;
        [Header("Pull")]
        [Min(0.1f)] public float longestPull = 0.9f;
        [Tooltip("A shorter pull just goes back.")]
        [Min(0f)] public float shortestPull = 0.12f;
        [Tooltip("The speed at the longest pull, in m/s. It can't be more.")]
        [Min(1f)] public float topSpeed = 11.5f;
        [Tooltip("It aims at most this far aside, in degrees.")]
        [Range(5f, 80f)] public float sideAngle = 42f;
        [Range(0f, 85f)] public float upAngle = 65f;
        [Range(0f, 45f)] public float downAngle = 18f;
        [Tooltip("A toy let go this near the pouch goes in, in metres.")]
        [Min(0.05f)] public float loadReach = 0.28f;
        [Min(0.1f)] public float reloadSeconds = 1.1f;
        [Min(0.02f)] public float dotSeconds = 0.075f;
        public AudioClip[] shootSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] stretchSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] loadSounds = System.Array.Empty<AudioClip>();

        public DreamToy Loaded => loaded;
        public int Shots { get; private set; }
        public float LastSpeed { get; private set; }

        private readonly System.Collections.Generic.List<DreamToy> pool = new();
        private DreamToy loaded;
        private Vector3 rest, back, backSpeed;
        private float reloadAt, stretchedAt;
        private bool stretched;

        private void Awake()
        {
            rest = pouch.transform.localPosition;
            pouch.LetGo += OnLetGo;
            band.positionCount = 3;
            band.useWorldSpace = true;
            ShowDots(false);
        }

        private void OnDestroy()
        {
            if (pouch != null) pouch.LetGo -= OnLetGo;
        }

        // How far it's pulled, kept within reach and the aim's limits (local to this).
        private Vector3 Pulled()
        {
            var p = transform.InverseTransformVector(pouch.Pull);
            float far = Mathf.Min(p.magnitude, longestPull);
            if (far < 0.01f) return Vector3.zero;
            // The way it would fly: from the pouch through the fork.
            var aim = -p.normalized;
            float side = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg, up = Mathf.Asin(Mathf.Clamp(aim.y, -1f, 1f)) * Mathf.Rad2Deg;
            // Pushed forward it isn't pulled.
            if (aim.z < 0f && Mathf.Abs(aim.y) < 0.9f) return Vector3.ClampMagnitude(p, 0.1f);
            side = Mathf.Clamp(side, -sideAngle, sideAngle);
            up = Mathf.Clamp(up, -downAngle, upAngle);
            return Quaternion.Euler(-up, side, 0f) * Vector3.back * far;
        }

        private Vector3 Velocity(Vector3 pull) => transform.TransformDirection(-pull.normalized) * (topSpeed * Mathf.Clamp01(pull.magnitude / longestPull));

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 pull;
            if (pouch.IsHeld)
            {
                pull = Pulled();
                back = pull;
                backSpeed = Vector3.zero;
                if (!stretched && pull.magnitude > longestPull * 0.6f && Time.time > stretchedAt)
                {
                    stretched = true;
                    stretchedAt = Time.time + 1f;
                    DreamSound.Play(stretchSounds, pouch.transform.position, 0.4f, new Vector2(0.7f, 0.8f));
                }
                if (pull.magnitude < longestPull * 0.3f) stretched = false;
            }
            else
            {
                // The band swings out.
                for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.01f)
                {
                    float s = Mathf.Min(0.01f, left);
                    backSpeed += (-back * 900f - backSpeed * 12f) * s;
                    back += backSpeed * s;
                }
                pull = back;
                stretched = false;
            }
            pouch.transform.localPosition = rest + pull;
            band.SetPosition(0, tipLeft.position);
            band.SetPosition(1, pouch.transform.position);
            band.SetPosition(2, tipRight.position);

            bool aims = pouch.IsHeld && loaded != null && pull.magnitude > shortestPull;
            ShowDots(aims);
            if (aims)
            {
                var v = Velocity(pull);
                var from = pouch.transform.position;
                for (int i = 0; i < dots.Length; i++)
                {
                    float t = dotSeconds * (i + 1);
                    dots[i].position = from + v * t + Physics.gravity * (0.5f * t * t);
                }
            }
            if (loaded != null)
            {
                if (loaded.IsHeld) loaded = null;   // taken out
                else loaded.PutAt(pouch.transform.position, transform.rotation);
            }
            else if (!pouch.IsHeld) Load();
        }

        private void ShowDots(bool on)
        {
            if (dots.Length == 0 || dots[0].gameObject.activeSelf == on) return;
            foreach (var d in dots) d.gameObject.SetActive(on);
        }

        private void Load()
        {
            // A toy the player lets go of here goes first.
            var toys = DreamToy.All;
            for (int i = 0; i < toys.Count; i++)
            {
                var t = toys[i];
                if (t.IsHeld || t.IsStill || !t.WasThrown || t.Body.mass > 1.5f || (t.transform.position - pouch.transform.position).sqrMagnitude > loadReach * loadReach) continue;
                Put(t);
                return;
            }
            if (Time.time < reloadAt) return;
            // Its own ball, unless a hand is bringing something.
            float near = DreamHands.Nearest(pouch.transform.position, out var hand);
            if (hand != null && hand.IsHolding && near < loadReach * 2f) return;
            var ball = Ball();
            if (ball != null) Put(ball);
        }

        private void Put(DreamToy toy)
        {
            loaded = toy;
            toy.gameObject.SetActive(true);
            toy.IsStill = true;
            toy.PutAt(pouch.transform.position, transform.rotation);
            DreamSound.Play(loadSounds, pouch.transform.position, 0.3f, new Vector2(1f, 1.2f));
        }

        private DreamToy Ball()
        {
            if (pool.Count < balls)
            {
                var toy = Instantiate(ballPrefab, pouch.transform.position, transform.rotation, transform).GetComponent<DreamToy>();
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

        private void OnLetGo(DreamHandle _)
        {
            var pull = Pulled();
            back = pull;
            backSpeed = Vector3.zero;
            if (loaded == null || pull.magnitude < shortestPull) return;
            var toy = loaded;
            loaded = null;
            reloadAt = Time.time + reloadSeconds;
            toy.IsStill = false;
            toy.PutAt(pouch.transform.position, transform.rotation);
            var v = Velocity(pull);
            toy.Body.linearVelocity = v;
            toy.Body.angularVelocity = Random.insideUnitSphere * 5f;
            LastSpeed = v.magnitude;
            Shots++;
            DreamSound.Play(shootSounds, pouch.transform.position, 0.3f + 0.5f * pull.magnitude / longestPull, new Vector2(0.95f, 1.1f));
        }

        public void Restore()
        {
            foreach (var b in pool) if (b != null && b != loaded && !b.IsHeld) Away(b);
            if (loaded == null || pool.Contains(loaded) || pouch.IsHeld) return;
            // Someone else's toy in the pouch goes home with the rest.
            loaded.IsStill = false;
            loaded = null;
            reloadAt = Time.time + 0.3f;
        }
    }
}
