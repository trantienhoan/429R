using Game.Adventure;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// The lantern on its hook: a blow makes it swing about the hook and come to rest, a really hard one knocks it off, once (the
    /// hook stays on the wall; from then on it's the ordinary fallen lantern that can be picked up: Wall Hung Prop). Only a sum on
    /// the lantern's own transform, asleep while it hangs still: no joint, no moving body. Only with Cup And Candles > Lanterns Swing
    /// (and Fall) on. Goes on the lantern's root, next to its Wall Hung Prop.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WallHungProp))]
    public class LanternSwing : MonoBehaviour
    {
        [Tooltip("Where it hangs: the inside of its ring, from the root (metres). The root looks out from the wall.")]
        [SerializeField] private Vector3 pivot = new(0f, 0.4f, 0.205f);

        // Towards the wall it swings only this far.
        private const float ToWall = 4f;
        private WallHungProp hung;
        private HitTarget target;
        // Out from the wall and sideways, in degrees.
        private Vector2 tilt, speed;
        private Vector3 restAt, mountAt;
        private Quaternion restTurn, mountTurn;
        private bool swinging;

        /// <summary>For tests.</summary>
        public Vector2 Tilt => tilt;
        public int Blows { get; private set; }

        private void Awake()
        {
            hung = GetComponent<WallHungProp>();
            enabled = false;
        }

        // (Told by Unity even while this is switched off, which is how it sleeps.)
        private void Start() { }

        private void OnCollisionEnter(Collision c)
        {
            // Its first touch: from now on the player's blows are told to it (Hit Target), one stroke once.
            if (target == null && !hung.Dropped && CupAndCandles.LanternsSwing) Listen(c);
        }

        private void Listen(Collision c)
        {
            target = HitTarget.Make(gameObject, Hit);
            if (Game.Combat.HeldThings.ByPlayer(c)) Hit(new HitTarget.Hit { at = c.contactCount > 0 ? c.GetContact(0).point : transform.position, speed = c.relativeVelocity.magnitude, worth = 2, way = -c.relativeVelocity });
        }

        private void Hit(HitTarget.Hit hit)
        {
            if (hung.Dropped || !CupAndCandles.LanternsSwing) return;
            Blows++;
            var set = CupAndCandles.I;
            Begin();
            var way = Quaternion.Inverse(restTurn) * hit.way;
            var push = new Vector2(way.z, way.x);
            if (push.sqrMagnitude < 0.01f) push = Vector2.up;
            push.Normalize();
            if (CupAndCandles.LanternsFall && hit.worth >= 2 && hit.speed >= set.fallSpeed)
            {
                Fall(hit.way);
                return;
            }
            // As fast as it takes to swing that far: a tap a little, a good punch all the way.
            float far = Mathf.Lerp(3f, set.swingMost, Mathf.InverseLerp(0.8f, 5f, hit.speed));
            speed += push * (far * 2f * Mathf.PI * set.swingEvery);
            enabled = true;
        }

        private void Begin()
        {
            if (swinging) return;
            swinging = true;
            transform.GetPositionAndRotation(out restAt, out restTurn);
            if (hung.Mount != null) hung.Mount.GetPositionAndRotation(out mountAt, out mountTurn);
        }

        private void Fall(Vector3 way)
        {
            Rest();
            if (target != null) Destroy(target);
            hung.Drop(true);
            if (TryGetComponent(out Rigidbody body)) body.linearVelocity = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(way, Vector3.up), 1.5f) + restTurn * Vector3.forward * 0.6f;
        }

        private void Rest()
        {
            tilt = speed = Vector2.zero;
            Place();
            swinging = false;
            enabled = false;
        }

        private void Update()
        {
            if (hung.Dropped)
            {
                // The wall went: it falls from where it is.
                swinging = false;
                enabled = false;
                if (target != null) Destroy(target);
                return;
            }
            var set = CupAndCandles.I;
            float dt = Mathf.Min(Time.deltaTime, 0.05f), w = 2f * Mathf.PI * set.swingEvery;
            speed += (-w * w * tilt - 2f * (3f / set.swingSeconds) * speed) * dt;
            tilt += speed * dt;
            tilt.x = Mathf.Clamp(tilt.x, -ToWall, set.swingMost);
            tilt.y = Mathf.Clamp(tilt.y, -set.swingMost, set.swingMost);
            if (tilt.sqrMagnitude < 0.02f && speed.sqrMagnitude < 1f) Rest();
            else Place();
        }

        private void Place()
        {
            var turn = restTurn * Quaternion.Euler(-tilt.x, 0f, tilt.y);
            var arm = Vector3.Scale(pivot, transform.lossyScale);
            transform.SetPositionAndRotation(restAt + restTurn * arm - turn * arm, turn);
            if (hung.Mount != null) hung.Mount.SetPositionAndRotation(mountAt, mountTurn);
        }

        private void OnDisable()
        {
            // (Put away in the middle of a swing: it hangs straight when it's back.)
            if (swinging && !hung.Dropped && !gameObject.activeInHierarchy) { tilt = speed = Vector2.zero; Place(); swinging = false; }
        }
    }
}
