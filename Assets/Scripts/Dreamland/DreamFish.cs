using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>The pumpkin fish: flaps in the hand; let go on land it jumps into the cloud pond and swims its rounds there.</summary>
    [RequireComponent(typeof(DreamCatch))]
    public class DreamFish : MonoBehaviour
    {
        public Transform tail;
        public Transform[] fins = System.Array.Empty<Transform>();
        [Min(0.05f)] public float swimSpeed = 0.45f;
        [Tooltip("Lies this long before it jumps, in seconds.")]
        [Min(0f)] public float jumpAfter = 0.9f;
        [Min(0.2f)] public float jumpSeconds = 1.1f;
        public AudioClip[] flapSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] plopSounds = System.Array.Empty<AudioClip>();

        public bool Swims { get; private set; }

        private DreamCatch me;
        private Vector3 from;
        private Quaternion tailTurn;
        private Quaternion[] finTurn;
        private float since, round, nextFlap;
        private bool jumps;

        private void Awake()
        {
            me = GetComponent<DreamCatch>();
            me.Changed += _ =>
            {
                Swims = jumps = false;
                since = Time.time;
            };
            tailTurn = tail.localRotation;
            finTurn = new Quaternion[fins.Length];
            for (int i = 0; i < fins.Length; i++) finTurn[i] = fins[i].localRotation;
        }

        private void Update()
        {
            bool sleeps = me.Now == DreamCatch.Place.Nest, upset = !sleeps && !Swims;
            float s = Mathf.Sin(Time.time * (sleeps ? 1.2f : upset ? 24f : 7f)) * (sleeps ? 6f : upset ? 34f : 22f);
            tail.localRotation = tailTurn * Quaternion.Euler(0f, s, 0f);
            for (int i = 0; i < fins.Length; i++) fins[i].localRotation = finTurn[i] * Quaternion.Euler(0f, 0f, (i % 2 == 0 ? s : -s) * 0.7f);
            if (me.Now == DreamCatch.Place.Held && Time.time > nextFlap)
            {
                nextFlap = Time.time + Random.Range(0.5f, 1.3f);
                DreamSound.Play(flapSounds, transform.position, 0.25f, new Vector2(1.4f, 1.8f));
            }
            var pond = DreamPond.Current;
            if (me.Now != DreamCatch.Place.Loose || pond == null) return;
            if (Swims) { Swim(pond); return; }
            var mid = pond.water.position;
            if (jumps)
            {
                float k = Mathf.Clamp01((Time.time - since) / jumpSeconds);
                var at = Vector3.Lerp(from, mid, k);
                at.y += Mathf.Sin(k * Mathf.PI) * (0.9f + Vector3.Distance(from, mid) * 0.12f);
                transform.position = at;
                transform.Rotate(300f * Time.deltaTime, 0f, 0f, Space.Self);
                if (k >= 1f) InWater(pond);
                return;
            }
            if (DreamHands.Flat(transform.position, mid) < pond.radius && transform.position.y < mid.y + 0.12f) { InWater(pond); return; }
            // (Thrown over the edge, it's on its way back into the clouds.)
            if (Time.time - since < jumpAfter || me.Toy.Body.linearVelocity.sqrMagnitude > 0.5f || transform.position.y < mid.y - 1.2f) return;
            jumps = true;
            since = Time.time;
            from = transform.position;
            me.Toy.IsStill = true;
        }

        private void InWater(DreamPond pond)
        {
            Swims = true;
            jumps = false;
            me.Toy.IsStill = true;
            var o = transform.position - pond.water.position;
            round = Mathf.Atan2(o.x, o.z);
            DreamSound.Play(plopSounds, pond.water.position, 0.5f, new Vector2(1.1f, 1.3f));
        }

        private void Swim(DreamPond pond)
        {
            float r = pond.radius * (0.58f + 0.12f * Mathf.Sin(Time.time * 0.7f));
            round += swimSpeed / r * Time.deltaTime;
            var way = new Vector3(Mathf.Cos(round), 0f, -Mathf.Sin(round));
            var to = pond.water.position + new Vector3(Mathf.Sin(round), 0f, Mathf.Cos(round)) * r + Vector3.up * (0.03f * Mathf.Sin(Time.time * 2.3f) + 0.02f);
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, to, k), Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), k));
        }
    }
}
