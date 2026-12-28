using System.Collections.Generic;
using System.Reflection;
using FsmState = HutongGames.PlayMaker.FsmState;
using OwnerDefaultOption = HutongGames.PlayMaker.OwnerDefaultOption;
using HutongGames.PlayMaker.Actions;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Story
{
    /// <summary>
    /// On every piece of the Seed (Seed_*, The_Seed, The_Boss_Seed) and every seed chest (Treasure_Chest_and_Seed_*,
    /// Treasure_Chest_GAMEOVER). User 2026-12-07: "sometimes that thing gets stuck in the air and Player will have a hard
    /// time to get it down and take it". Pieces and chests are held still (kinematic), so they stay wherever they are made:
    /// up where a flying mini boss died, on a junk pile, inside a prop, over the void.
    /// Every quarter second it looks: out of reach (more than Most Above over the floor under it, on top of something
    /// tall, over a Fall Edge or with no floor under it, inside something solid, or with no way to it on the NavMesh) for
    /// Wait Seconds, it glides to the nearest floor spot within Search Radius that is in reach (Rest Height over it), or,
    /// if there is none, to In Front metres in front of the player. Its glow, stars and bob go on (the bob is its FSM's own
    /// TweenPosition, moved along with it); taking it works as before, also while it glides.
    /// Nothing to do for a drop: any copy of these prefabs has it. Look-only copies (their FSM switched off: the boss's
    /// seed, the seal flight, the shower) are left alone.
    /// Put on the prefabs by Tools > 429 Game > Story > Seed Pieces: Keep In Reach.
    /// </summary>
    [DisallowMultipleComponent]
    public class KeepInReach : MonoBehaviour
    {
        [Tooltip("Height over the floor where it settles (its pivot): a piece 0.7 m (its bob takes it to 0.9 m), a " +
                 "chest 0 (its pivot is its bottom).")]
        [Min(0f)]
        [SerializeField] private float restHeight = 0.7f;
        [Tooltip("More than this over the floor under it (or over the player's floor, when it sits on something that " +
                 "isn't floor, like a junk pile or a wardrobe) is out of reach, in metres. For a small or seated player " +
                 "it's their own eye height instead (never under 0.9 m).")]
        [Min(0.3f)]
        [SerializeField] private float mostAbove = 1.5f;
        [Tooltip("Seconds it has been out of reach before it glides.")]
        [Min(0f)]
        [SerializeField] private float waitSeconds = 1f;
        [Tooltip("How far round it looks for a floor spot in reach, in metres. None: it comes to the player.")]
        [Min(0.5f)]
        [SerializeField] private float searchRadius = 8f;
        [Tooltip("Metres in front of the player it comes to when no floor spot is found.")]
        [Min(0.3f)]
        [SerializeField] private float inFront = 1f;
        [Tooltip("Gliding speed, metres a second (it never takes longer than 3 s, nor less than 0.6 s).")]
        [Min(0.5f)]
        [SerializeField] private float glideSpeed = 3f;
        [Tooltip("Where 'inside something' is looked for, this far over its pivot: 0 for a piece (its middle), 0.3 for " +
                 "a chest (its pivot is its bottom).")]
        [Min(0f)]
        [SerializeField] private float probeUp;

        private const float LookEvery = 0.25f;
        private const float ProbeRadius = 0.08f;
        private const float MinGlide = 0.6f, MaxGlide = 3f;
        private const int MostMoves = 6;
        private const int Teleport = 31, Ground = 21;
        // Rings it looks round on (metres from it, flat).
        private static readonly float[] Rings = { 0f, 0.6f, 1.2f, 1.8f, 2.5f, 3.3f, 4.2f, 5.2f, 6.5f, 8f, 10f, 12f };

        private static readonly RaycastHit[] rayHits = new RaycastHit[24];
        private static readonly Collider[] overlaps = new Collider[16];
        private static readonly List<KeepInReach> all = new();
        private static MethodInfo setStart, setEnd;
        private static readonly object[] oneArg = new object[1];
        private static int spiderAgent = int.MinValue;
        private static NavMeshPath path;
        private static int solidMask;

        private PlayMakerFSM fsm;
        private TweenPosition tween;
        private FsmState tweenState;
        private float nextLook;
        private float outSince = -1f;
        private int moves;
        private bool gliding;
        private Vector3 glideFrom, glideBend, glideTo, anchor;
        private float glideStarted, glideSeconds;
        private int pathChecks;
        private bool hasPlayerNav;
        private Vector3 playerNav;

        /// <summary>Glides started (all of them, since the game started; for tests).</summary>
        public static int Glides { get; private set; }
        /// <summary>Every live one (for tests).</summary>
        public static IReadOnlyList<KeepInReach> All => all;
        /// <summary>Why it last moved ("" = never), where from and to, and how long the glide takes (for tests).</summary>
        public string LastReason { get; private set; } = "";
        public Vector3 LastFrom { get; private set; }
        public Vector3 LastTo { get; private set; }
        public float LastSeconds { get; private set; }
        public bool Gliding => gliding;
        public int Moves => moves;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Glides = 0;
            all.Clear();
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Start()
        {
            fsm = GetComponent<PlayMakerFSM>();
            if (fsm != null)
            {
                foreach (var state in fsm.FsmStates)
                foreach (var action in state.Actions)
                {
                    if (action is TweenPosition t && t.gameObject != null && t.gameObject.OwnerOption == OwnerDefaultOption.UseOwner)
                    {
                        tween = t;
                        tweenState = state;
                    }
                }
            }
            if (setStart == null)
            {
                setStart = typeof(TweenPosition).GetProperty("StartPosition")?.GetSetMethod(true);
                setEnd = typeof(TweenPosition).GetProperty("EndPosition")?.GetSetMethod(true);
            }
            if (solidMask == 0)
            {
                // Everything solid but the player, their hands and weapons, and the see-through helpers.
                solidMask = Physics.DefaultRaycastLayers & ~((1 << 3) | (1 << 5) | (1 << 7) | (1 << 9) | (1 << 29) | (1 << 30));
            }
            // Its maker may still place it this frame.
            nextLook = Time.time + LookEvery;
        }

        /// <summary>
        /// Moves a piece (or chest) to a new spot for good: its FSM's bob goes on round the new spot. Without Keep In Reach
        /// it is just put there (and a piece's bob would pull it back).
        /// </summary>
        public static void MoveTo(GameObject thing, Vector3 spot)
        {
            if (thing == null) return;
            if (thing.TryGetComponent(out KeepInReach keep)) keep.Shift(spot - keep.Anchor());
            else thing.transform.position = spot;
        }

        // Waiting to be taken (a piece) or opened (a chest): its FSM on and not yet in a state that destroys it.
        private bool Waiting()
        {
            if (fsm == null) return true;
            if (!fsm.enabled) return false;   // a look-only copy
            var state = fsm.Fsm != null ? fsm.Fsm.ActiveState : null;
            if (state == null) return false;
            foreach (var action in state.Actions)
                if (action is DestroySelf || action is DestroyObject) return false;
            return true;
        }

        private bool TweenRunning => tween != null && tween.Enabled && !tween.Finished && fsm.Fsm != null &&
                                     fsm.Fsm.ActiveState == tweenState;

        // Where it rests (the bob's bottom while its tween runs).
        private Vector3 Anchor() => TweenRunning ? tween.StartPosition : transform.position;

        // Moves the rest spot (and the bob with it) by this much.
        private void Shift(Vector3 by)
        {
            if (by.sqrMagnitude < 1e-10f) return;
            if (TweenRunning)
            {
                if (setStart != null && setEnd != null)
                {
                    oneArg[0] = tween.StartPosition + by;
                    setStart.Invoke(tween, oneArg);
                    oneArg[0] = tween.EndPosition + by;
                    setEnd.Invoke(tween, oneArg);
                }
                else tween.Enabled = false;   // no bob rather than one that pulls it back
            }
            transform.position += by;
        }

        private void LateUpdate()
        {
            if (!Waiting())
            {
                gliding = false;
                return;
            }
            if (gliding)
            {
                float k = Mathf.Clamp01((Time.time - glideStarted) / glideSeconds);
                float e = k * k * (3f - 2f * k);
                var p = Bezier(glideFrom, glideBend, glideTo, e);
                Shift(p - anchor);
                anchor = p;
                if (k >= 1f)
                {
                    gliding = false;
                    nextLook = Time.time + 0.5f;
                }
                return;
            }
            Adopt();
            if (Time.time < nextLook) return;
            Look();
        }

        // Something else moved it (its maker, a moving parent): the bob goes on from there instead of pulling it back.
        private void Adopt()
        {
            if (!TweenRunning || tween.time == null || tween.time.Value <= 0f) return;
            var start = tween.StartPosition;
            var expected = Vector3.Lerp(start, tween.EndPosition, tween.easingFunction(0f, 1f, tween.normalizedTime));
            var off = transform.position - expected;
            if (off.sqrMagnitude < 0.05f * 0.05f) return;
            oneArg[0] = start + off;
            setStart?.Invoke(tween, oneArg);
            oneArg[0] = tween.EndPosition + off;
            setEnd?.Invoke(tween, oneArg);
        }

        private void Look()
        {
            pathChecks = 0;
            hasPlayerNav = PlayerOnNavMesh(out playerNav);
            var at = Anchor();
            if (InReach(at, out var why))
            {
                outSince = -1f;
                nextLook = Time.time + LookEvery * 2f;
                return;
            }
            nextLook = Time.time + LookEvery;
            if (outSince < 0f) outSince = Time.time;
            if (Time.time - outSince < waitSeconds) return;
            outSince = -1f;

            // After Most Moves (the world keeps changing under it), straight to the player.
            Vector3 to;
            bool found = false;
            if (moves < MostMoves && FindSpot(at, out var near))
            {
                to = near;
                found = true;
            }
            else if (!PlayerSpot(out to))
            {
                nextLook = Time.time + 1f;
                return;
            }
            moves++;
            Glides++;
            glideFrom = anchor = at;
            glideTo = to;
            float top = Mathf.Max(at.y, to.y);
            glideBend = new Vector3(to.x, top, to.z);
            float length = Vector3.Distance(at, glideBend) + Vector3.Distance(glideBend, to);
            glideSeconds = Mathf.Clamp(length / glideSpeed, MinGlide, MaxGlide);
            glideStarted = Time.time;
            gliding = true;
            LastReason = why + (found ? "" : " (no floor spot: to the player)");
            LastFrom = at;
            LastTo = to;
            LastSeconds = glideSeconds;
            Debug.Log($"[Keep In Reach] {name}: {LastReason} at {at:F2}; glides {length:F1} m to {to:F2} in {glideSeconds:F1} s.", this);
        }

        private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        // ---------------------------------------------------------------- in reach?

        private bool InReach(Vector3 at, out string why)
        {
            var probe = at + Vector3.up * probeUp;
            if (Game.Locomotion.FallEdge.Covers(probe)) { why = "over a fall edge"; return false; }
            if (Inside(probe)) { why = "inside something"; return false; }
            if (!FloorUnder(at, out var floor)) { why = "no floor under it"; return false; }
            float above = at.y - floor.point.y, most = MostAbove();
            if (above > most) { why = $"{above:F1} m over the floor"; return false; }
            if (!Standable(floor) && PlayerFloor(out float playerFloor) && at.y - playerFloor > most)
            {
                why = $"on top of {floor.collider.name}, {at.y - playerFloor:F1} m over the player's floor";
                return false;
            }
            if (!WayTo(floor.point)) { why = "no way to it"; return false; }
            why = "";
            return true;
        }

        // (A piece over the player's own eyes is out of reach too: their Height lowered, or seated.)
        private float MostAbove() =>
            PlayerFloor(out float y) ? Mathf.Min(mostAbove, Mathf.Max(0.9f, Head.position.y - y)) : mostAbove;

        private bool Inside(Vector3 probe)
        {
            int count = Physics.OverlapSphereNonAlloc(probe, ProbeRadius, overlaps, solidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Solid(overlaps[i])) return true;
            return false;
        }

        // The first solid thing straight under this point.
        private bool FloorUnder(Vector3 at, out RaycastHit floor)
        {
            floor = default;
            int count = Physics.RaycastNonAlloc(at + Vector3.up * 0.05f, Vector3.down, rayHits, 80f, solidMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (rayHits[i].distance >= best || !Solid(rayHits[i].collider)) continue;
                best = rayHits[i].distance;
                floor = rayHits[i];
                found = true;
            }
            return found;
        }

        // Solid level: not loose (a Rigidbody that isn't kinematic), not an enemy, not the player, not a seed or chest.
        private bool Solid(Collider part)
        {
            if (part == null || part.isTrigger) return false;
            if (part.transform.IsChildOf(transform)) return false;
            var body = part.attachedRigidbody;
            if (body != null && !body.isKinematic) return false;
            if (part.GetComponentInParent<NavMeshAgent>() != null) return false;
            if (part.GetComponentInParent<KeepInReach>() != null) return false;
            if (part.GetComponentInParent<XROrigin>() != null) return false;
            return true;
        }

        // Floor the player stands on: the floors (Teleport, Ground) or anything with the enemies' NavMesh on it.
        private static bool Standable(RaycastHit floor)
        {
            if (floor.normal.y < 0.6f) return false;
            int layer = floor.collider.gameObject.layer;
            if (layer == Teleport || layer == Ground) return true;
            return NavMesh.SamplePosition(floor.point, out var on, 0.25f, Filter()) && Mathf.Abs(on.position.y - floor.point.y) < 0.2f;
        }

        // A way there on the NavMesh from where the player stands. Asked only when the player is on the NavMesh; then a
        // spot with no NavMesh within 1 m is out of reach too (the 2026-12-07 test settled two pieces on the ground past
        // the start rooftop's fall edge, 45-65 m out), and after 10 asks in one look the rest count as out of reach (the
        // piece then comes to the player instead).
        private bool WayTo(Vector3 floorPoint)
        {
            if (!hasPlayerNav) return true;
            if (pathChecks >= 10) return false;
            pathChecks++;
            if (!NavMesh.SamplePosition(floorPoint, out var there, 1f, Filter())) return false;
            path ??= new NavMeshPath();
            return NavMesh.CalculatePath(playerNav, there.position, Filter(), path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private static NavMeshQueryFilter Filter()
        {
            if (spiderAgent == int.MinValue)
            {
                spiderAgent = 0;
                for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
                {
                    var id = NavMesh.GetSettingsByIndex(i).agentTypeID;
                    if (NavMesh.GetSettingsNameFromID(id) == "Spider") spiderAgent = id;
                }
            }
            return new NavMeshQueryFilter { agentTypeID = spiderAgent, areaMask = NavMesh.AllAreas };
        }

        // ---------------------------------------------------------------- the player

        private static Transform Head => Camera.main != null ? Camera.main.transform : null;

        private static bool PlayerFloor(out float y)
        {
            var head = Head;
            if (head == null) { y = 0f; return false; }
            var origin = head.GetComponentInParent<XROrigin>();
            y = origin != null ? origin.transform.position.y : head.position.y - 1.6f;
            return true;
        }

        private static bool PlayerOnNavMesh(out Vector3 at)
        {
            at = default;
            if (!PlayerFloor(out float y)) return false;
            var head = Head.position;
            if (!NavMesh.SamplePosition(new Vector3(head.x, y, head.z), out var on, 1.5f, Filter())) return false;
            at = on.position;
            return true;
        }

        // ---------------------------------------------------------------- where to

        // The nearest floor spot in reach, ring by ring round it (flat), looked for from up high down.
        private bool FindSpot(Vector3 from, out Vector3 spot)
        {
            spot = default;
            float top = from.y;
            if (PlayerFloor(out float playerFloor)) top = Mathf.Max(top, playerFloor + 2f);
            top += 0.2f;
            for (int ring = 0; ring < Rings.Length; ring++)
            {
                float r = Rings[ring];
                if (r > searchRadius) break;
                int dirs = r <= 0f ? 1 : Mathf.Clamp(Mathf.CeilToInt(2f * Mathf.PI * r / 0.6f), 8, 24);
                float turn = ring * 17f;
                for (int d = 0; d < dirs; d++)
                {
                    float a = (turn + d * 360f / dirs) * Mathf.Deg2Rad;
                    var column = new Vector3(from.x + Mathf.Cos(a) * r, top, from.z + Mathf.Sin(a) * r);
                    if (ColumnSpot(column, out var s) && InReach(s, out _))
                    {
                        spot = s;
                        return true;
                    }
                }
            }
            return false;
        }

        // Down this column: the first floor with room for it (Rest Height over the floor, not inside anything).
        private bool ColumnSpot(Vector3 top, out Vector3 spot)
        {
            spot = default;
            int count = Physics.RaycastNonAlloc(top, Vector3.down, rayHits, 80f, solidMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(rayHits, 0, count, HitOrder.Instance);
            for (int i = 0; i < count; i++)
            {
                var hit = rayHits[i];
                if (!Solid(hit.collider) || !Standable(hit)) continue;
                var s = hit.point + Vector3.up * restHeight;
                if (Inside(s + Vector3.up * probeUp) || Game.Locomotion.FallEdge.Covers(s + Vector3.up * probeUp)) continue;
                spot = s;
                return true;
            }
            return false;
        }

        private sealed class HitOrder : IComparer<RaycastHit>
        {
            public static readonly HitOrder Instance = new();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        // In front of the player (or beside or behind them), on their floor.
        private bool PlayerSpot(out Vector3 spot)
        {
            spot = default;
            var head = Head;
            if (head == null || !PlayerFloor(out float floor)) return false;
            var ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.forward;
            var feet = new Vector3(head.position.x, floor, head.position.z);
            float[] turns = { 0f, 40f, -40f, 80f, -80f, 130f, -130f, 180f };
            foreach (float metres in new[] { inFront, inFront * 0.6f })
            foreach (float turn in turns)
            {
                var s = feet + Quaternion.Euler(0f, turn, 0f) * ahead * metres + Vector3.up * restHeight;
                var probe = s + Vector3.up * probeUp;
                if (Inside(probe) || Game.Locomotion.FallEdge.Covers(probe)) continue;
                spot = s;
                return true;
            }
            spot = feet + ahead * inFront + Vector3.up * restHeight;
            return true;
        }
    }
}
