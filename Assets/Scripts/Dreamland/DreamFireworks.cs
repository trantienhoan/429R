using UnityEngine;

namespace Game.Dreamland
{
    public enum DreamBurstShape { Round, Star, Ring, Pumpkin }

    /// <summary>
    /// Every spark of the island's fireworks: two particle systems for all of them, no objects made, nothing that can go on
    /// after the island is gone. High up and away from faces; no blast, no camera shake, no hits. Calm = fewer sparks, no
    /// glitter (starts as Dreamland Settings > Reduced Effects says; the moon button at the stand switches it).
    /// </summary>
    public class DreamFireworks : MonoBehaviour
    {
        [Tooltip("The burst's sparks (world space, room for three bursts).")]
        public ParticleSystem sparks;
        [Tooltip("The tail of a flying rocket and the fuse.")]
        public ParticleSystem trail;
        [Header("Bursts")]
        [Min(8)] public int sparksPerBurst = 150;
        [Tooltip("Of a calm burst.")]
        [Range(0.05f, 1f)] public float calmShare = 0.4f;
        [Tooltip("Metres from the middle to the outline.")]
        [Min(0.5f)] public float size = 4.8f;
        public Vector2 lives = new(1.5f, 2.3f);
        public Vector2 sparkSize = new(0.3f, 0.45f);
        [Tooltip("How bright a spark may get.")]
        [Range(0.1f, 1f)] public float brightness = 1f;
        [Header("Sounds")]
        public AudioClip[] bangs = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float bangVolume = 0.45f;
        public Vector2 bangPitch = new(1.05f, 1.3f);
        [Header("Calm")]
        public DreamTouch calmButton;
        [Tooltip("Shown while calm.")]
        public GameObject calmMark;

        public static DreamFireworks Current { get; private set; }
        public bool Calm { get; private set; }
        public int Bursts { get; private set; }
        public DreamBurstShape LastShape { get; private set; }
        public Color LastOne { get; private set; }
        public Color LastTwo { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            Current = this;
            Calm = DreamSettings.Instance.reducedEffects;
            if (calmButton != null) calmButton.Touched += _ => SetCalm(!Calm);
            SetCalm(Calm);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public void SetCalm(bool on)
        {
            Calm = on;
            if (calmMark != null) calmMark.SetActive(on);
        }

        /// <summary>A burst in the sky, its picture turned to the player.</summary>
        public void Burst(Vector3 at, DreamBurstShape shape, Color one, Color two, bool rainbow = false, float share = 1f)
        {
            Bursts++;
            LastShape = shape;
            LastOne = one;
            LastTwo = two;
            DreamSound.Play(bangs, at, bangVolume, bangPitch);
            if (sparks == null) return;
            var head = DreamHands.Head;
            var to = head != null ? at - head.position : transform.forward;
            var turn = to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : Quaternion.identity;
            float r = size * share;
            int n = Mathf.RoundToInt(sparksPerBurst * (Calm ? calmShare : 1f) * Mathf.Lerp(0.6f, 1f, share));
            for (int i = 0; i < n; i++)
            {
                float k = (i + 0.5f) / n;
                bool inner = shape != DreamBurstShape.Pumpkin && i % 3 == 0;
                var p = shape switch
                {
                    DreamBurstShape.Star => inner ? Star(k, 0.5f) : Star(k, 1f),
                    DreamBurstShape.Ring => inner ? RingAt(k, 0.55f, 0.12f) : RingAt(k, 1f, 0.04f),
                    DreamBurstShape.Pumpkin => Pumpkin(i, n, out inner),
                    _ => (Vector2)Random.insideUnitSphere.normalized * (inner ? 0.55f : 1f)
                };
                float depth = shape == DreamBurstShape.Round ? Random.Range(-1f, 1f) * 0.6f : Random.Range(-0.05f, 0.05f);
                var c = rainbow ? Color.HSVToRGB(Mathf.Repeat(k * 2f, 1f), 0.75f, 1f) : inner ? two : one;
                Spark(at, turn * new Vector3(p.x, p.y, depth) * r, c, 1f);
            }
            if (Calm || shape == DreamBurstShape.Pumpkin) return;
            // A little glitter.
            for (int i = n / 5; i > 0; i--) Spark(at, Random.insideUnitSphere * (r * 0.9f), Color.Lerp(two, Color.white, 0.6f), 0.55f);
        }

        // It flies out fast and stops at its place in the picture.
        private void Spark(Vector3 at, Vector3 to, Color c, float big)
        {
            float life = Random.Range(lives.x, lives.y);
            c *= brightness;
            c.a = 1f;
            var e = new ParticleSystem.EmitParams
            {
                position = at + to * 0.12f,
                velocity = to * (0.88f / (life * Slow)),
                startLifetime = life,
                startColor = c,
                startSize = Random.Range(sparkSize.x, sparkSize.y) * big,
                applyShapeToPosition = false
            };
            sparks.Emit(e, 1);
        }

        /// <summary>The area under the sparks' Speed Modifier curve: how much of (speed x life) a spark really flies.</summary>
        private const float Slow = 0.15f;

        private static Vector2 RingAt(float k, float r, float loose)
        {
            float a = k * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * (1f + Random.Range(-loose, loose)));
        }

        private static Vector2 Star(float k, float r)
        {
            float at = Mathf.Repeat(k, 1f) * 10f;
            int i = Mathf.FloorToInt(at);
            return Vector2.Lerp(Tip(i), Tip(i + 1), at - i) * r;
        }

        private static Vector2 Tip(int i)
        {
            float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 1.1f : 0.46f);
        }

        // Its outline and ribs in the first colour, eyes and grin (and the stem) in the second.
        private static Vector2 Pumpkin(int i, int n, out bool face)
        {
            float k = (i + 0.5f) / n;
            face = k > 0.58f;
            if (!face)
            {
                float a = k / 0.58f * Mathf.PI * 2f;
                return new Vector2(Mathf.Cos(a) * 1.08f, Mathf.Sin(a) * 0.86f) * (1f + 0.05f * Mathf.Cos(a * 8f));
            }
            k = (k - 0.58f) / 0.42f;
            if (k < 0.46f)
            {
                float s = k < 0.23f ? -1f : 1f, a = Mathf.Repeat(k / 0.23f, 1f) * 3f;
                int t = Mathf.FloorToInt(a);
                Vector2 C(int j) => (j % 3) switch { 0 => new Vector2(-0.2f, 0.08f), 1 => new Vector2(0.2f, 0.08f), _ => new Vector2(0f, 0.42f) };
                return Vector2.Lerp(C(t), C(t + 1), a - t) + new Vector2(s * 0.42f, 0f);
            }
            if (k < 0.92f)
            {
                float a = (k - 0.46f) / 0.46f;
                float x = Mathf.Lerp(-0.62f, 0.62f, a);
                return new Vector2(x, -0.5f + 0.75f * x * x + (Mathf.FloorToInt(a * 9f) % 2 == 0 ? 0.05f : -0.05f));
            }
            return new Vector2(0.06f, Mathf.Lerp(0.9f, 1.15f, (k - 0.92f) / 0.08f));
        }

        /// <summary>A few sparks behind a rocket or off a fuse.</summary>
        public void Trail(Vector3 at, Vector3 speed, Color c, float sizeOf, float life)
        {
            if (trail == null) return;
            c *= brightness;
            c.a = 1f;
            var e = new ParticleSystem.EmitParams { position = at, velocity = speed, startColor = c, startSize = sizeOf, startLifetime = life, applyShapeToPosition = false };
            trail.Emit(e, 1);
        }
    }
}
