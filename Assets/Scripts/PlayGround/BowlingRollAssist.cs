using Game.Combat;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.PlayGround
{
    /// <summary>
    /// Makes the bowling ball easy to bowl. Let go of it low, near the floor, and it rolls: flat along the floor the way
    /// it was swung, at least fast enough to reach the pins, already turning like a rolling ball so it doesn't skid,
    /// and with some of the wrist's twist kept as hook, which curves it. Let go of it higher up and it's an ordinary
    /// throw, or, with Heaviest Throw set, too heavy to throw: it just thuds down. Runs once, the moment the ball leaves
    /// the hand. Goes on the ball (pumpkin_bowling, Bowling_Ball), next to its XR Grab Interactable.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)] // after XRI's interaction manager, which throws the ball in its LateUpdate
    [RequireComponent(typeof(XRGrabInteractable))]
    public class BowlingRollAssist : MonoBehaviour, IThrowAssistOptOut
    {
        [Tooltip("Let go with the bottom of the ball at most this high above the floor, in metres, and it's bowled. " +
                 "Higher up it's an ordinary throw.")]
        [Min(0f)]
        [SerializeField] private float maxReleaseHeight = 0.6f;
        [Tooltip("Let go slower than this, in metres per second, and it's just put down.")]
        [Min(0f)]
        [SerializeField] private float dropSpeed = 1f;
        [Tooltip("Slowest bowl, in metres per second: softer bowls are sped up to this so the ball reaches the pins.")]
        [Min(0f)]
        [SerializeField] private float minRollSpeed = 3f;
        [Tooltip("Fastest bowl, in metres per second.")]
        [Min(0f)]
        [SerializeField] private float maxRollSpeed = 10f;
        [Tooltip("Too heavy to throw: a let-go that isn't a bowl (lifted, put down or lobbed) leaves the hand at most " +
                 "this fast, in metres per second, and never upward, so it thuds down. 0 = off: it's an ordinary throw.")]
        [Min(0f)]
        [SerializeField] private float heaviestThrow = 0f;

        [Header("Aim")]
        [Tooltip("Optional: the head pin (or the middle of the pins). Bowls heading roughly that way are steered a " +
                 "little toward it. A stage's Aim Finder, when there is one, picks the aim instead.")]
        [SerializeField] private Transform aimAt;
        [Tooltip("How much it steers toward the aim: 0 = not at all, 1 = straight at it.")]
        [Range(0f, 1f)]
        [SerializeField] private float straighten = 0.3f;
        [Tooltip("Only bowls heading within this many degrees of the aim are steered.")]
        [Range(0f, 90f)]
        [SerializeField] private float aimAngle = 25f;

        [Header("Hook")]
        [Tooltip("How much of the wrist's twist as you let go is kept as hook, which curves the ball: 0 = it always " +
                 "rolls straight, 1 = all of it.")]
        [Range(0f, 1f)]
        [SerializeField] private float hook = 0.5f;
        [Tooltip("Most hook spin, in turns per second.")]
        [Min(0f)]
        [SerializeField] private float maxHookSpin = 1.5f;
        [Tooltip("User 2026-12-17 (\"it misses too much\"): after a bowl that was steered (above), it keeps turning " +
                 "toward that aim as it rolls, at most this many degrees a second, until it runs into something that " +
                 "moves (a pin) or comes within Homing Stops metres of the aim. 0 = off.")]
        [Min(0f)]
        [SerializeField] private float homing;
        [Min(0f)]
        [SerializeField] private float homingStops = 1.2f;

        [Tooltip("Layers that count as floor.")]
        [SerializeField] private LayerMask floorLayers = Physics.DefaultRaycastLayers;

        /// <summary>
        /// Set by a stage while it runs (e.g. the bowling arena): given the ball's position and its flat rolling
        /// direction, the point to steer toward (the nearest lane's aim), or null for none. Used before Aim At.
        /// </summary>
        public static System.Func<Vector3, Vector3, Vector3?> AimFinder;

        /// <summary>
        /// Set by a stage while it runs, before Aim Finder (gate 2, 2026-11-23): given the ball's position and its flat
        /// rolling direction, the point to steer toward and how much (0..1; below 0: this ball's Straighten), or null for
        /// none. The stage has already checked the bowl heads that lane's way (no Aim Angle check here), so it can steer a
        /// ball bowled from beside a lane's mouth into the lane instead of off the dirt.
        /// </summary>
        public static System.Func<Vector3, Vector3, (Vector3 point, float steer)?> LaneAim;

        /// <summary>
        /// Set by a stage while it runs (gate 2's giant pumpkin, 2026-11-23): a ball ran into something (its body, the
        /// collision, its velocity just before the hit), whoever let it go and however long ago.
        /// </summary>
        public static System.Action<Rigidbody, Collision, Vector3> BallHit;

        /// <summary>
        /// Set by a stage while it runs (gate 3's bonus bowling, Stage Trials > Bowling > Help): how much of the steering
        /// at the let-go is used; under 1 it doesn't home on the way either (the homing alone brings every ball onto the
        /// head pin, so half of it felt no different). 1 = as tuned, 0 = it rolls exactly as thrown.
        /// </summary>
        public static float HelpShare { get; set; } = 1f;

        /// <summary>
        /// Set by a game while it runs (gate 3's Snow Bowling, 2026-12-25): let go with the bottom of the ball up to this high
        /// above the floor still bowls it (nobody has to bend down). 0: each ball's own Max Release Height.
        /// </summary>
        public static float EasyHeight { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHelp()
        {
            HelpShare = 1f;
            EasyHeight = 0f;
        }

        // Its velocity at the last physics step (the collision has already changed it by the time it's reported).
        private Vector3 lastVelocity;

        // Most spin after a let-go that isn't a bowl, in radians per second.
        private const float HeavySpin = 6f;

        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        private XRGrabInteractable grab;
        private Rigidbody body;
        private float radius;
        private bool released;
        private bool bowled;
        private Vector3 floorNormal = Vector3.up;
        // Homing: on, and the point it turns toward.
        private bool homingOn;
        private Vector3 homeTo;

        /// <summary>The point bowls are steered toward when no Aim Finder gives one.</summary>
        public Transform AimAt { get => aimAt; set => aimAt = value; }

        // A bowl gets no Throw Assist: this rolls it instead. A heavy ball gets none at all: this drops it.
        public bool OptOutOfThrowAssist => heaviestThrow > 0f ? released : bowled;

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            // The default cap (7 rad/s) is only about 1 m/s of rolling: a bumped or punched ball would skid.
            if (body != null) body.maxAngularVelocity = 100f;
            var scale = transform.lossyScale;
            if (TryGetComponent(out SphereCollider sphere))
                radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            else if (GetComponentInChildren<Collider>() is { } other)
                radius = other.bounds.extents.y;
            radius = Mathf.Max(radius, 0.01f);
        }

        private void OnEnable()
        {
            grab.selectExited.AddListener(OnReleased);
        }

        private void OnDisable()
        {
            grab.selectExited.RemoveListener(OnReleased);
            released = false;
            bowled = false;
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            released = !grab.isSelected;
            bowled = released && IsNearFloor();
        }

        // XRI has thrown the ball by now; turn that throw into a roll, or, when it's too heavy, into a drop.
        private void LateUpdate()
        {
            if (!released) return;
            released = false;
            bool wasBowled = bowled;
            bowled = false;
            homingOn = false;
            if (body == null || grab.isSelected || body.isKinematic) return;

            var along = Vector3.ProjectOnPlane(body.linearVelocity, floorNormal);
            float speed = along.magnitude;
            bool lobbed = Vector3.Dot(body.linearVelocity, floorNormal) > speed;
            if (!wasBowled || speed < dropSpeed || lobbed) // put down, lifted, or lobbed up
            {
                if (heaviestThrow > 0f) Thud();
                return;
            }
            var direction = along / speed;
            var lane = LaneAim?.Invoke(body.position, direction);
            var aim = lane.HasValue ? lane.Value.point
                : AimFinder?.Invoke(body.position, direction) ?? (aimAt != null ? aimAt.position : (Vector3?)null);
            if (aim.HasValue)
            {
                float steer = lane.HasValue && lane.Value.steer >= 0f ? Mathf.Clamp01(lane.Value.steer) : straighten;
                var toPins = Vector3.ProjectOnPlane(aim.Value - body.position, floorNormal);
                if (toPins.sqrMagnitude > 0.01f && (lane.HasValue || Vector3.Angle(direction, toPins) <= aimAngle))
                {
                    direction = Vector3.Slerp(direction, toPins.normalized, steer * HelpShare).normalized;
                    homingOn = homing > 0f && HelpShare >= 1f;
                    homeTo = aim.Value;
                }
            }
            Game.Bonus.StageLog.Count("bowls");
            speed = Mathf.Clamp(speed, minRollSpeed, Mathf.Max(minRollSpeed, maxRollSpeed));

            float mostHook = maxHookSpin * 2f * Mathf.PI;
            float twist = Mathf.Clamp(Vector3.Dot(body.angularVelocity, direction) * hook, -mostHook, mostHook);
            var spin = Vector3.Cross(floorNormal, direction) * (speed / radius) + direction * twist;
            if (body.maxAngularVelocity < spin.magnitude) body.maxAngularVelocity = spin.magnitude;
            body.linearVelocity = direction * speed;
            body.angularVelocity = spin;
        }

        private void FixedUpdate()
        {
            if (body != null) lastVelocity = body.isKinematic ? Vector3.zero : body.linearVelocity;
            if (homingOn) Home();
        }

        // Turns its roll (and its spin with it, so it doesn't skid) a little more toward its aim.
        private void Home()
        {
            if (body == null || body.isKinematic || grab.isSelected)
            {
                homingOn = false;
                return;
            }
            var v = body.linearVelocity;
            var flat = Vector3.ProjectOnPlane(v, floorNormal);
            var to = Vector3.ProjectOnPlane(homeTo - body.position, floorNormal);
            if (flat.sqrMagnitude < 0.25f || to.sqrMagnitude <= homingStops * homingStops || Vector3.Dot(flat, to) <= 0f)
            {
                homingOn = false;
                return;
            }
            var turned = Vector3.RotateTowards(flat, to.normalized * flat.magnitude, homing * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f);
            var turn = Quaternion.FromToRotation(flat, turned);
            body.linearVelocity = turned + (v - flat);
            body.angularVelocity = turn * body.angularVelocity;
        }

        private void OnCollisionEnter(Collision collision)
        {
            // Into a pin (anything that moves): the homing is over. Off a rail it keeps going.
            if (homingOn && collision.rigidbody != null && !collision.rigidbody.isKinematic) homingOn = false;
            if (BallHit != null && body != null) BallHit(body, collision, lastVelocity);
        }

        // Too heavy to throw: it leaves the hand slowly and never upward.
        private void Thud()
        {
            var v = body.linearVelocity;
            v.y = Mathf.Min(v.y, 0f);
            body.linearVelocity = Vector3.ClampMagnitude(v, heaviestThrow);
            body.angularVelocity = Vector3.ClampMagnitude(body.angularVelocity, HeavySpin);
        }

        private bool IsNearFloor()
        {
            int count = Physics.RaycastNonAlloc(body.worldCenterOfMass, Vector3.down, Hits, radius + Mathf.Max(maxReleaseHeight, EasyHeight),
                floorLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.rigidbody == body || hit.normal.y < 0.7f || hit.distance >= nearest) continue;
                if (hit.collider.GetComponentInParent<XROrigin>() != null) continue; // the player's own body
                nearest = hit.distance;
                floorNormal = hit.normal;
            }
            return nearest < float.MaxValue;
        }
    }
}
