using UnityEngine;

namespace Game.Bowling
{
    /// <summary>
    /// One snowman pin of Snow Bowling: a stacked snowman with his hat, nose and grin as pieces of their own. He stands like a
    /// post until a rolled ball is close (nothing else can knock him over), then he's a physics pin (the slime pins' own foot,
    /// body and weight). Hit, his hat and nose fly off, away from the player; the last one standing wobbles and grins.
    /// His rack makes him once and stands him up again and again.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class SnowPin : MonoBehaviour
    {
        [Tooltip("Everything seen (pivot at the foot): it grows and wobbles, the root never does.")]
        [SerializeField] private Transform look;
        [Tooltip("They fly off when he's hit.")]
        [SerializeField] private Transform[] loose = System.Array.Empty<Transform>();
        [Tooltip("Only when he's the last one standing.")]
        [SerializeField] private GameObject grin;

        private const float FlySeconds = 1.3f;

        private Rigidbody body;
        private Collider[] solid;
        private Vector3 spot;
        private Quaternion upright;
        private (Vector3 at, Quaternion turn)[] rest;
        private Vector3[] speed, spin;
        private float flying = -1f, rising = -1f, wobble = -1f;
        private Vector3 away = Vector3.forward;

        public Rigidbody Body => body;
        public Collider[] Solid => solid;
        /// <summary>He's there (standing, or lying about till he's cleared away).</summary>
        public bool Here { get; private set; }
        /// <summary>Knocked over in this throw.</summary>
        public bool Fell { get; private set; }
        public Vector3 Middle => transform.position + transform.up * 0.3f;
        /// <summary>He was hit (his point, how hard: metres a second, by what).</summary>
        public System.Action<SnowPin, float, Rigidbody> Hit;
        /// <summary>He has tumbled on already in this throw.</summary>
        private bool tumbled;

        public void Init(Vector3 at, Quaternion turn, Vector3 awayFromPlayer)
        {
            body = GetComponent<Rigidbody>();
            body.includeLayers = body.includeLayers.value | BowlingLayout.FloorMask;   // he stands on the lane
            solid = GetComponentsInChildren<Collider>();
            spot = at;
            upright = turn;
            away = awayFromPlayer;
            rest = new (Vector3, Quaternion)[loose.Length];
            speed = new Vector3[loose.Length];
            spin = new Vector3[loose.Length];
            for (int i = 0; i < loose.Length; i++) rest[i] = (loose[i].localPosition, loose[i].localRotation);
            Away();
        }

        /// <summary>Up out of the snow, after this long.</summary>
        public void Rise(float after)
        {
            Straight();
            Here = true;
            Fell = false;
            rising = -after;
            wobble = -1f;
            Dress();
            look.localScale = Vector3.one * 0.001f;
            gameObject.SetActive(true);
        }

        /// <summary>Not there.</summary>
        public void Away()
        {
            Here = false;
            Hold();
            Dress();
            gameObject.SetActive(false);
        }

        /// <summary>A ball is coming: he can fall from now on.</summary>
        public void Free()
        {
            if (!Here || Fell || !body.isKinematic) return;
            Done();
            wobble = -1f;
            tumbled = false;
            look.localRotation = Quaternion.identity;
            body.isKinematic = false;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
        }

        /// <summary>Still standing after a throw: straight again on his own spot. Last: he wobbles, and grins about it.</summary>
        public void Stay(bool last)
        {
            Straight();
            Dress();
            wobble = last ? 0f : -1f;
            if (grin != null) grin.SetActive(last);
        }

        private void Straight()
        {
            Hold();
            transform.SetPositionAndRotation(spot, upright);
            body.position = spot;
            body.rotation = upright;
            look.localRotation = Quaternion.identity;
            look.localScale = Vector3.one;
        }

        private void Hold()
        {
            if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
        }

        private void Dress()
        {
            flying = -1f;
            for (int i = 0; i < loose.Length; i++)
            {
                loose[i].SetParent(look, false);
                loose[i].SetLocalPositionAndRotation(rest[i].at, rest[i].turn);
                loose[i].localScale = Vector3.one;
                loose[i].gameObject.SetActive(true);
            }
            if (grin != null) grin.SetActive(false);
        }

        private void Done()
        {
            if (rising < 0f && look.localScale.x > 0.99f) return;
            rising = -1f;
            look.localScale = Vector3.one;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (body == null || body.isKinematic || collision.rigidbody == null) return;
            float hard = collision.relativeVelocity.magnitude;
            if (hard < 0.8f) return;
            Hit?.Invoke(this, hard, collision.rigidbody);
            Loose(hard);
        }

        /// <summary>He tumbles that way over the snow, into whoever stands there (once a throw).</summary>
        public void Tumble(Vector3 way, float speed)
        {
            if (tumbled || !Here || body.isKinematic) return;
            tumbled = true;
            body.linearVelocity = way * speed + Vector3.up * (speed * 0.12f);
            body.angularVelocity = Vector3.Cross(Vector3.up, way) * (speed * 1.6f);
        }

        /// <summary>His hat and nose go flying (once a stand).</summary>
        public void Loose(float hard)
        {
            if (flying >= 0f || !Here) return;
            flying = 0f;
            float push = Mathf.Clamp(hard * 0.35f, 0.8f, 2.6f);
            var side = Vector3.Cross(Vector3.up, away);
            for (int i = 0; i < loose.Length; i++)
            {
                // (Looks only, never towards the player.)
                loose[i].SetParent(transform.parent, true);
                speed[i] = away * (push * Random.Range(0.4f, 1f)) + side * Random.Range(-1.2f, 1.2f) + Vector3.up * Random.Range(2.2f, 3.6f);
                spin[i] = Random.onUnitSphere * Random.Range(200f, 520f);
            }
        }

        private void FixedUpdate()
        {
            if (!Here || body.isKinematic) return;
            var off = body.position - spot;
            float down = off.y;
            // Over the lane's edge: gone from here till the next rack.
            if (down < -1f)
            {
                Fell = true;
                Away();
                return;
            }
            if (Fell) return;
            off.y = 0f;
            Fell = transform.up.y < 0.72f || off.sqrMagnitude > 0.35f * 0.35f || down < -0.3f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (look.localScale.x < 0.999f || rising > 0f)
            {
                rising += dt;
                float k = Mathf.Clamp01(rising / 0.35f), back = k - 1f;
                look.localScale = Vector3.one * (rising <= 0f ? 0.001f : 1f + 2.7f * back * back * back + 1.7f * back * back);
                if (k >= 1f)
                {
                    rising = -1f;
                    look.localScale = Vector3.one;
                }
            }
            if (wobble >= 0f)
            {
                wobble += dt;
                look.localRotation = Quaternion.Euler(Mathf.Sin(wobble * 5.1f) * 4f, 0f, Mathf.Sin(wobble * 7.3f) * 8f);
            }
            if (flying < 0f || flying > FlySeconds) return;
            flying += dt;
            for (int i = 0; i < loose.Length; i++)
            {
                speed[i] += Physics.gravity * dt;
                loose[i].position += speed[i] * dt;
                loose[i].Rotate(spin[i] * dt, Space.World);
                if (flying > FlySeconds || loose[i].position.y < spot.y - 1f) loose[i].gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            foreach (var piece in loose)
                if (piece != null && piece.parent != look) Destroy(piece.gameObject);
        }
    }
}
