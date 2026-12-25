using System.Collections.Generic;
using Game.Enemies;
using Game.Weapons;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Locomotion
{
    /// <summary>
    /// Where the floor ends: a box put past an edge (e.g. the rooftop's rim), inside the base it belongs to, so it comes
    /// and goes with that base. Shown as a red box in the Scene view; nothing shows in the game.
    /// - The player stepping in (the floor under their head, so reaching or leaning out doesn't count) falls: the view
    ///   drops and blacks out, they're put back where they stood a moment before and it costs health (Fall Out Of World
    ///   on the XR Origin does that part).
    /// - Anything else that gets over it falls away and is gone: its health runs out first, so enemies and breakables
    ///   die the usual way (counts, drops; but no EXP, the player didn't earn it), then it drops out of sight and is
    ///   destroyed. Things whose name has a Keep
    ///   Names word (the seeds, the revive coin) come back next to the player instead, so nothing needed is lost.
    ///   Things in a hand, the level's own fixed parts (kinematic, frozen in place, the immovable stone blocks) and the
    ///   pumpkin boss never fall.
    /// - Enemies don't walk in: it cuts a hole in their NavMesh while it's there.
    /// - Only While Smaller Than: it counts only while Size Of (or its base) is small: the Living Room's round-1 ring
    ///   watches Livingroom_Floor, which round 2 (COME2) grows over it. The room is already 1.5 before that (and stays so
    ///   through the bonus round), so the room's own size can't tell.
    /// Keep it clear of enemy spawn points.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public class FallEdge : MonoBehaviour
    {
        [Tooltip("Things whose name has one of these words aren't lost: they come back next to the player.")]
        [SerializeField] private string[] keepNames = { "Seed", "Coin" };
        [Tooltip("Seconds something falls (out of sight) before it's destroyed.")]
        [Min(0.1f)]
        [SerializeField] private float fallSeconds = 1.5f;
        [Tooltip("Enemies don't walk in (it cuts a hole in their NavMesh).")]
        [SerializeField] private bool blockEnemies = true;
        [Tooltip("0 = always. Otherwise it only counts while Size Of is smaller than this (its scale), e.g. 2 for the " +
                 "Living Room's round-1 ring: round 2's floor grows over it (1.5 x 1.6 = 2.4).")]
        [Min(0f)]
        [SerializeField] private float onlyWhileSmallerThan;
        [Tooltip("0 = always. Otherwise it only counts once Size Of is at least this big (its scale), e.g. 2.5 for the " +
                 "playroom's black corners between its arms (user 2026-11-29: \"the black ground without texture should " +
                 "be the fall edge\"): the playroom's arm floor grows its marker to 3, the living room keeps it small.")]
        [Min(0f)]
        [SerializeField] private float onlyWhileBiggerThan;
        [Tooltip("Whose size Only While Smaller / Bigger Than measures, e.g. the floor that grows (Livingroom_Floor). Empty: this " +
                 "edge's own (its base's).")]
        [SerializeField] private Transform sizeOf;

        private const float Every = 0.1f;
        private static readonly List<FallEdge> all = new();
        // Things already falling (from any edge), so each is handled once.
        private static readonly HashSet<GameObject> falling = new();
        // Walkways out over the edges (the green path's hallway, 2026-11-27): no edge counts over their floor.
        private static readonly List<BoxCollider> safeWalks = new();
        private static readonly Collider[] hits = new Collider[128];

        private BoxCollider box;
        private NavMeshObstacle hole;
        private float nextLook;
        private bool working;
        private float workingSince;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            falling.Clear();
            safeWalks.Clear();
        }

        /// <summary>
        /// A walkway out over the edges (its floor's box, e.g. the green path's hallway, user 2026-11-27: "create a walk
        /// path for Player can safe walk on it without falling to the fall edge"): no Fall Edge counts over it (from a
        /// metre under its floor to 3 m over it) while it is there and on. Stepping off its sides still falls.
        /// </summary>
        public static void AddSafeWalk(BoxCollider floor)
        {
            if (floor != null && !safeWalks.Contains(floor)) safeWalks.Add(floor);
        }

        /// <summary>The walkway is gone (or going): the edges count over its spot again.</summary>
        public static void RemoveSafeWalk(BoxCollider floor) => safeWalks.Remove(floor);

        /// <summary>Whether this point is over a safe walkway's floor.</summary>
        public static bool OnSafeWalk(Vector3 point)
        {
            for (int i = safeWalks.Count - 1; i >= 0; i--)
            {
                var floor = safeWalks[i];
                if (floor == null)
                {
                    safeWalks.RemoveAt(i);
                    continue;
                }
                if (!floor.enabled || !floor.gameObject.activeInHierarchy) continue;
                var local = floor.transform.InverseTransformPoint(point) - floor.center;
                var half = floor.size * 0.5f;
                var scale = floor.transform.lossyScale;
                float below = scale.y != 0f ? 1f / Mathf.Abs(scale.y) : 1f;
                if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z &&
                    local.y >= -half.y - below && local.y <= half.y + 3f * below) return true;
            }
            return false;
        }

        /// <summary>Whether this point is over any Fall Edge.</summary>
        public static bool Covers(Vector3 point) => At(point) != null;

        /// <summary>
        /// The nearest point of any Fall Edge that counts right now to this point (measured flat), if one is within
        /// Within metres; e.g. where a giant fat pumpkin's stomp throws the player.
        /// </summary>
        public static bool Nearest(Vector3 point, float within, out Vector3 nearest)
        {
            nearest = default;
            float best = within * within;
            bool found = false;
            foreach (var edge in all)
            {
                if (edge == null || !edge.working || edge.box == null || !edge.box.enabled) continue;
                var p = edge.box.ClosestPoint(point);
                var gap = p - point;
                gap.y = 0f;
                if (gap.sqrMagnitude >= best) continue;
                best = gap.sqrMagnitude;
                nearest = p;
                found = true;
            }
            return found;
        }

        /// <summary>The Fall Edge over this point (the newest, if several), or null.</summary>
        public static FallEdge At(Vector3 point)
        {
            if (OnSafeWalk(point)) return null;
            FallEdge newest = null;
            foreach (var edge in all)
            {
                if (edge.Contains(point) && (newest == null || edge.WorkingFor < newest.WorkingFor)) newest = edge;
            }
            return newest;
        }

        /// <summary>
        /// Seconds since it started counting (its base appeared, or shrank below Only While Smaller Than). An edge that
        /// has only just appeared round the player didn't get stepped into.
        /// </summary>
        public float WorkingFor => Time.time - workingSince;

        private bool Working
        {
            get
            {
                float size = Mathf.Abs((sizeOf != null ? sizeOf : transform).lossyScale.x);
                return (onlyWhileSmallerThan <= 0f || size < onlyWhileSmallerThan) && (onlyWhileBiggerThan <= 0f || size >= onlyWhileBiggerThan);
            }
        }

        // Added in the editor: a see-through box (it blocks nothing); a new box reaches from under the floor to above
        // the head, a box already sized is kept.
        private void Reset()
        {
            box = GetComponent<BoxCollider>();
            box.isTrigger = true;
            if (box.size == Vector3.one && box.center == Vector3.zero)
            {
                box.center = new Vector3(0f, 0.5f, 0f);
                box.size = new Vector3(2f, 3f, 2f);
            }
            gameObject.layer = 2;   // Ignore Raycast: rays (pointing, teleporting, line of sight) go through it
        }

        private void Awake()
        {
            box = GetComponent<BoxCollider>();
            box.isTrigger = true;
            if (blockEnemies && !TryGetComponent(out hole))
            {
                hole = gameObject.AddComponent<NavMeshObstacle>();
                hole.shape = NavMeshObstacleShape.Box;
                hole.center = box.center;
                hole.size = box.size;
                hole.carving = true;
                hole.carveOnlyStationary = true;
            }
        }

        private void OnEnable()
        {
            all.Add(this);
            working = Working;
            workingSince = Time.time;
            if (hole != null) hole.enabled = working;
        }

        private void OnDisable() => all.Remove(this);

        public bool Contains(Vector3 point)
        {
            if (box == null || !working) return false;
            var local = transform.InverseTransformPoint(point) - box.center;
            var half = box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        private void FixedUpdate()
        {
            // Switched on or off by its base's size (Only While Smaller Than).
            bool now = Working;
            if (now != working)
            {
                working = now;
                if (now) workingSince = Time.time;
                if (hole != null) hole.enabled = now;
            }
            if (!working || Time.time < nextLook) return;
            nextLook = Time.time + Every;

            var scale = transform.lossyScale;
            var half = Vector3.Scale(box.size * 0.5f, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            int count = Physics.OverlapBoxNonAlloc(transform.TransformPoint(box.center), half, hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) Take(hits[i]);
        }

        private void Take(Collider part)
        {
            if (part == null || part.GetComponentInParent<XROrigin>() != null) return;
            var agent = part.GetComponentInParent<NavMeshAgent>();
            var body = part.attachedRigidbody;
            var thing = agent != null ? agent.gameObject : body != null ? body.gameObject : null;
            if (thing == null || falling.Contains(thing)) return;
            // The level's own fixed parts (kinematic, frozen in place, or the immovable stone blocks), and things held in a
            // hand or a holder, stay.
            if (agent == null && body.isKinematic) return;
            if (body != null && ((body.constraints & RigidbodyConstraints.FreezePosition) == RigidbodyConstraints.FreezePosition ||
                                 Game.Combat.PushWeight.IsImmovable(body))) return;
            if (thing.TryGetComponent<XRGrabInteractable>(out var grab) && grab.isSelected) return;
            if (thing.GetComponent<PumpkinBossBrain>() != null) return;
            // The player's own fists (the punching balls and the flying ones, which are pooled and reused) never fall.
            if (body != null && Game.Combat.Fist.IsFistBall(body)) return;
            // Ball Valley's balls (gate 3) have their own falling (its caves and lawn edge); taken here, a snake lost a
            // tail ball under its feet (2026-11-26: the rooftop's edges came while the valley's balls still rolled).
            if (thing.GetComponent<Balls.BallPart>() != null) return;
            // Snow Bowling's snowmen go by themselves once they've dropped, and stand up again for the next rack.
            if (thing.GetComponent<Game.Bowling.SnowPin>() != null || thing.name == Game.Bowling.SnowBowling.SmallBall) return;
            // Only once it's over the edge, not just touching it.
            var center = agent != null || body == null ? thing.transform.position : body.worldCenterOfMass;
            if (!Contains(center)) return;

            if (Kept(thing.name)) BringBack(thing);
            // The laughing pumpkin the room waits for is never lost: back in the room, or it waits for a spot, or it's
            // breaking already (Stage Pumpkin Rescue; also another young one that fell with no help from the player).
            else if (Game.Rooms.StagePumpkinRescue.Lost(thing, "over a fall edge") != Game.Rooms.RescueOutcome.NotObjective) return;
            else Lose(thing, agent);
        }

        private bool Kept(string name)
        {
            foreach (var word in keepNames)
            {
                if (!string.IsNullOrEmpty(word) && name.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        // Dropped next to the player instead, a little in front of them.
        private static void BringBack(GameObject thing)
        {
            var head = Camera.main != null ? Camera.main.transform : null;
            if (head == null) return;
            var ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.forward;
            var origin = head.GetComponentInParent<XROrigin>();
            float floor = origin != null ? origin.transform.position.y : head.position.y - 1.6f;
            var spot = new Vector3(head.position.x, floor + 0.8f, head.position.z) + ahead * 0.7f;
            if (thing.TryGetComponent<Rigidbody>(out var body))
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = spot;
            }
            thing.transform.position = spot;
        }

        // Its health runs out (so it dies the usual way, but gives no EXP: the player didn't earn it), then it drops
        // through the floor and is destroyed.
        private void Lose(GameObject thing, NavMeshAgent agent)
        {
            falling.Add(thing);
            RunOutOfHealth(thing);
            if (agent != null) agent.enabled = false;
            if (thing.TryGetComponent<LandOnNavMesh>(out var land)) land.enabled = false;
            foreach (var part in thing.GetComponentsInChildren<Collider>()) part.enabled = false;
            if (!thing.TryGetComponent<Rigidbody>(out var body)) body = thing.AddComponent<Rigidbody>();
            body.isKinematic = false;
            body.useGravity = true;
            Destroy(thing, fallSeconds);
        }

        /// <summary>Its health runs out (no EXP), as when it falls over an edge.</summary>
        public static void RunOut(GameObject thing) => RunOutOfHealth(thing);

        private static void RunOutOfHealth(GameObject thing)
        {
            foreach (var part in thing.GetComponentsInChildren<Transform>())
            {
                if (!Blast.HasHealth(part.gameObject, out var health, out _) || health == null) continue;
                // Still alive: the edge takes it, not the player, so no EXP (one the player already broke keeps its EXP).
                if (health.Value > 0f) Game.Leveling.PlayerLevel.NoRewardFor(thing);
                health.Value = 0f;
                return;
            }
        }

        private void OnDestroy()
        {
            falling.RemoveWhere(x => x == null);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var shape = box != null ? box : GetComponent<BoxCollider>();
            if (shape == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            // Red, or orange for one that only counts while its base is small.
            var tint = onlyWhileBiggerThan > 0f ? new Color(0.75f, 0.2f, 1f) :
                onlyWhileSmallerThan > 0f ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.12f, 0.12f);
            Gizmos.color = new Color(tint.r, tint.g, tint.b, 0.18f);
            Gizmos.DrawCube(shape.center, shape.size);
            Gizmos.color = new Color(tint.r, tint.g, tint.b, 0.9f);
            Gizmos.DrawWireCube(shape.center, shape.size);
        }
#endif
    }
}
