using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A tiny soot creature: hops out of a burnt marshmallow, round the fire for a while, squeaks when a hand comes near, and is
    /// a puff of smoke in the end. No body, no friend, only a look that hops.
    /// </summary>
    public class DreamSoot : MonoBehaviour
    {
        [Min(1f)] public float lives = 14f;
        [Min(0.1f)] public float hopHigh = 0.16f;
        [Min(0.1f)] public float hopSeconds = 0.42f;
        [Min(0.05f)] public float hopFar = 0.3f;
        [Tooltip("It keeps this far from the fire's middle, in metres.")]
        public Vector2 ring = new(1.05f, 1.9f);
        public AudioClip[] outSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] squeaks = System.Array.Empty<AudioClip>();

        private Vector3 from, to, fire, size;
        private float bornAt, hopAt, nextSqueak, side = 1f;
        private bool sized;

        public void Hop(Vector3 at, Vector3 aroundFire)
        {
            if (!sized) { size = transform.localScale; sized = true; }
            gameObject.SetActive(true);
            fire = aroundFire;
            bornAt = Time.time;
            from = at;
            side = Random.value < 0.5f ? 1f : -1f;
            // The first jump is off the stick, away from the fire.
            to = Next(at, 0.7f);
            hopAt = Time.time;
            transform.position = at;
            DreamSound.Play(outSounds, at, 0.6f, new Vector2(1.3f, 1.6f));
        }

        private Vector3 Next(Vector3 at, float far)
        {
            var out_ = at - fire;
            out_.y = 0f;
            float r = out_.magnitude;
            out_ = r > 0.01f ? out_ / r : Vector3.forward;
            var dir = Vector3.Cross(Vector3.up, out_) * side + out_ * (r < ring.x ? 1.4f : r > ring.y ? -1.4f : Random.Range(-0.5f, 0.5f));
            var p = at + dir.normalized * far;
            var island = DreamIsland.Current;
            if (island != null)
            {
                p = island.KeepOn(p, 0.08f);
                p.y = island.FloorY;
            }
            return p;
        }

        private void Update()
        {
            float age = Time.time - bornAt, t = (Time.time - hopAt) / hopSeconds;
            if (t >= 1.15f)
            {
                from = to;
                if (Random.value < 0.12f) side = -side;
                to = Next(from, hopFar);
                hopAt = Time.time;
                t = 0f;
            }
            float k = Mathf.Clamp01(t);
            var at = Vector3.Lerp(from, to, k);
            at.y += Mathf.Sin(k * Mathf.PI) * hopHigh;
            transform.position = at;
            var way = to - from;
            way.y = 0f;
            if (way.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-10f * Time.deltaTime));
            float squash = 1f + 0.25f * Mathf.Sin(k * Mathf.PI) - (t > 1f ? 0.2f : 0f), end = Mathf.Clamp01((lives - age) / 0.5f);
            transform.localScale = new Vector3(size.x / Mathf.Sqrt(squash), size.y * squash, size.z / Mathf.Sqrt(squash)) * Mathf.Max(0.01f, end);
            if (Time.time > nextSqueak && DreamHands.Nearest(transform.position, out _) < 0.3f)
            {
                nextSqueak = Time.time + 1.2f;
                side = -side;
                DreamSound.Play(squeaks, transform.position, 0.45f, new Vector2(1.5f, 1.8f));
            }
            if (age < lives) return;
            gameObject.SetActive(false);
        }
    }
}
