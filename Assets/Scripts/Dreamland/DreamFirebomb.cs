using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>The firework bomb: a harmless thing while it's held or in a nest. Let go, it rises and is a burst in the sky.</summary>
    [RequireComponent(typeof(DreamCatch))]
    public class DreamFirebomb : MonoBehaviour
    {
        [Tooltip("Fizzes this long before it rises, in seconds.")]
        [Min(0f)] public float wait = 0.9f;
        [Min(1f)] public float high = 15f;
        [Min(0f)] public float away = 7f;
        [Min(0.2f)] public float flightSeconds = 1.5f;
        [Tooltip("Where it sparkles.")]
        public Transform fuse;
        public AudioClip[] fizz = System.Array.Empty<AudioClip>();
        public AudioClip[] whooshes = System.Array.Empty<AudioClip>();

        public bool Rising { get; private set; }

        private DreamCatch me;
        private Vector3 from, over;
        private float since, nextSpark;
        private Color one, two;

        private void Awake()
        {
            me = GetComponent<DreamCatch>();
            me.Changed += c =>
            {
                since = Time.time;
                if (c.Now == DreamCatch.Place.Loose) DreamSound.Play(fizz, transform.position, 0.4f, new Vector2(1f, 1.15f));
            };
        }

        private void Update()
        {
            if (me.Now != DreamCatch.Place.Loose) return;
            if (!Rising)
            {
                Sparks(Random.insideUnitSphere * 0.5f + Vector3.up * 0.3f, 0.03f, 0.3f, 0.03f);
                if (Time.time - since < wait) return;
                // Not from right under somebody's face.
                var head = DreamHands.Head;
                if (head != null && head.position.y > transform.position.y && DreamHands.Flat(head.position, transform.position) < 0.4f) return;
                Rising = true;
                since = Time.time;
                me.Toy.IsStill = true;
                me.Toy.Grab.enabled = false;
                from = transform.position;
                var way = head != null ? from - head.position : Vector3.forward;
                way.y = 0f;
                over = way.normalized * away;
                var paints = DreamSettings.Instance.paints;
                int i = Random.Range(0, paints.Length);
                one = paints[i];
                two = paints[(i + Random.Range(1, paints.Length)) % paints.Length];
                DreamSound.Play(whooshes, from, 0.4f, new Vector2(1.1f, 1.25f));
                return;
            }
            float k = (Time.time - since) / flightSeconds;
            if (k >= 1f)
            {
                if (DreamFireworks.Current != null) DreamFireworks.Current.Burst(transform.position, (DreamBurstShape)Random.Range(0, 4), one, two, Random.value < 0.25f, 1.15f);
                me.Used();
                return;
            }
            transform.position = from + Vector3.up * (high * (1f - (1f - k) * (1f - k))) + over * (k * k);
            transform.Rotate(0f, 500f * Time.deltaTime, 0f, Space.World);
            Sparks(Vector3.down * 1.2f + Random.insideUnitSphere * 0.4f, 0.24f, 0.9f, 0.01f);
        }

        private void Sparks(Vector3 speed, float size, float life, float every)
        {
            var f = DreamFireworks.Current;
            if (f == null || Time.time < nextSpark) return;
            nextSpark = Time.time + every * (f.Calm ? 2.5f : 1f);
            f.Trail(fuse.position, speed, new Color(1f, 0.8f, 0.45f), size, life);
        }
    }
}
