using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// A pumpkin room (user, 2026-11-06): the Pumpkin Skull's room, the Stuffs room without its furniture, only the
    /// stage's laughing pumpkin and pumpkins all over the floor. Goes on a spot in the room's set (--Bedroom_Pumpkins--,
    /// --MiniBedroom_Pumpkins--). When the set comes on, a runner is made under CurrentlySpawnedStuffs (the set switches
    /// itself off after a few seconds) that:
    /// - raises the Pumpkin_On_Tree limit (Live Limit) for the room, so the room can be full;
    /// - rains Start Count pumpkins down from the ceiling over Rain Seconds, all over the floor (not on the player, the
    ///   stage pumpkin or each other);
    /// - while the room's Enemy Manager hasn't started, drops Refill Count more from the ceiling whenever fewer than
    ///   Refill Below are left;
    /// - once the room's fight is over (GAMESTAGES has left Fight State), puts the limit back and goes.
    /// The stage pumpkin (user, 2026-11-18: "spawn in the room randomly ... blend between those pumpkins"): the set's FSM
    /// still makes it at one of its spots, but with Random Stage Spot the runner moves it straight away (while it grows
    /// in) to a random free spot on the floor, away from the player and the walls, and the rain then packs the pile right
    /// up to it (Stage Gap), so it lies hidden among them instead of in a ring of empty floor.
    /// Tools > 429 Game > Rooms > Set Up Magic Hats + Pumpkin Rooms makes the sets and fills this in.
    /// </summary>
    public class PumpkinRoomFill : MonoBehaviour
    {
        [Header("The pumpkins")]
        [Tooltip("What fills the room (Pumpkin_On_Tree).")]
        [SerializeField] private GameObject fill;
        [Min(0)]
        [SerializeField] private int startCount = 180;
        [Tooltip("Fewer than this left before the enemies come: Refill Count more drop from the ceiling.")]
        [Min(0)]
        [SerializeField] private int refillBelow = 12;
        [Min(1)]
        [SerializeField] private int refillCount = 12;
        [Min(0.1f)]
        [SerializeField] private float rainSeconds = 6f;
        [Min(0.1f)]
        [SerializeField] private float refillSeconds = 1.2f;
        [Tooltip("The Live Limit group raised for the room, and to how many.")]
        [SerializeField] private string limitGroup = "Pumpkin_On_Tree";
        [Min(1)]
        [SerializeField] private int roomLimit = 560;

        [Header("The room")]
        [Tooltip("The floor's area (world space): the Stuffs room's spots, a little wider.")]
        [SerializeField] private Bounds area = new(Vector3.zero, new Vector3(6f, 1f, 6f));
        [Tooltip("The floor's height (world space).")]
        [SerializeField] private float floorY;
        [Tooltip("Dropped this far under the ceiling (found by a ray up), at most this high over the floor, in metres.")]
        [SerializeField] private float underCeiling = 0.3f;
        [SerializeField] private float highest = 2.8f;
        [Tooltip("Kept this far from the player's head, the stage pumpkin and each other, in metres (flat).")]
        [SerializeField] private float clearOfPlayer = 1f;
        [Tooltip("Rain kept this far from the stage pumpkin (flat, centre to centre): small, so it hides in the pile.")]
        [SerializeField] private float stageGap = 0.5f;
        [SerializeField] private float spacing = 0.32f;

        [Header("The stage pumpkin")]
        [Tooltip("The stage's pumpkin (its name without (Clone)), kept clear of.")]
        [SerializeField] private string stagePumpkin = "Pumpkin_2";
        [Tooltip("Move it to a random free spot on the floor as soon as it's made (off: it stays at the FSM's spot).")]
        [SerializeField] private bool randomStageSpot = true;
        [Tooltip("Its random spot is at least this far from the player (flat) and this far from the walls, in metres.")]
        [SerializeField] private float stageFromPlayer = 2f;
        [SerializeField] private float stageFromWalls = 0.7f;

        [Header("When to stop")]
        [Tooltip("The room's Enemy Manager: once it's on, no more refills.")]
        [SerializeField] private GameObject enemyManager;
        [Tooltip("GAMESTAGES' state for the room's fight; once it has moved on from it, the room is done.")]
        [SerializeField] private string fightState = "Enemy1 - Wait";
        [SerializeField] private float startDelay = 0.8f;

        private const float LandSeconds = 2.5f;
        private bool runner;
        private bool lowered;
        private float ceilingY;
        // Whether the room has a ceiling over its middle: then every spot must have one over it (not outside the walls).
        private bool roofed;
        private Transform stage;
        private readonly List<GameObject> fillers = new();
        private readonly List<Vector3> planned = new();
        private PlayMakerFSM gameStages;

        private void OnEnable()
        {
            if (runner) return;
            // The set goes off after a few seconds: the work is done by a runner of its own.
            var parentVar = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            var go = new GameObject("Pumpkin Room (" + transform.parent.name + ")");
            if (parentVar != null && parentVar.Value != null) go.transform.SetParent(parentVar.Value.transform, false);
            go.SetActive(false);
            var copy = go.AddComponent<PumpkinRoomFill>();
            copy.runner = true;
            copy.fill = fill; copy.startCount = startCount; copy.refillBelow = refillBelow; copy.refillCount = refillCount;
            copy.rainSeconds = rainSeconds; copy.refillSeconds = refillSeconds; copy.limitGroup = limitGroup; copy.roomLimit = roomLimit;
            copy.area = area; copy.floorY = floorY; copy.underCeiling = underCeiling; copy.highest = highest;
            copy.clearOfPlayer = clearOfPlayer; copy.stageGap = stageGap; copy.spacing = spacing;
            copy.randomStageSpot = randomStageSpot; copy.stageFromPlayer = stageFromPlayer; copy.stageFromWalls = stageFromWalls;
            copy.stagePumpkin = stagePumpkin; copy.enemyManager = enemyManager; copy.fightState = fightState; copy.startDelay = startDelay;
            go.SetActive(true);
        }

        private void Start()
        {
            if (runner) StartCoroutine(Run());
        }

        private void OnDestroy()
        {
            if (runner && !lowered) LiveLimit.LowerLimit(limitGroup);
            if (runner) Game.Enemies.TurnsIntoBowler.Release(this);
        }

        /// <summary>How many of its pumpkins are left (Play tests).</summary>
        public int Left => fillers.Count;

        /// <summary>How many it has dropped, and how many it couldn't find a free spot for (Play tests).</summary>
        public int Dropped { get; private set; }
        public int NoSpot { get; private set; }

        private IEnumerator Run()
        {
            LiveLimit.RaiseLimit(limitGroup, roomLimit);
            // No rolling pumpkin bombs while the room runs (user, 2026-11-11): packed this tight, their blasts break the pile.
            Game.Enemies.TurnsIntoBowler.Hold(this);
            foreach (var f in FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (f.FsmName == "GAMESTAGES" && f.gameObject.scene.IsValid()) { gameStages = f; break; }
            }
            FindCeiling();
            if (randomStageSpot) yield return MoveStagePumpkin();
            yield return new WaitForSeconds(startDelay);
            yield return Rain(startCount, rainSeconds);

            // Refilled until the enemies come.
            bool fought = false;
            while (true)
            {
                string state = gameStages != null ? gameStages.ActiveStateName : "";
                if (state == fightState) fought = true;
                bool enemies = fought || (enemyManager != null && enemyManager.activeInHierarchy);
                if (enemies) break;
                fillers.RemoveAll(Broken);
                if (fillers.Count < refillBelow) yield return Rain(refillCount, refillSeconds);
                yield return new WaitForSeconds(0.5f);
            }
            // The fight is on; once GAMESTAGES has moved on from it, the room is done: the limit goes back.
            while (gameStages != null && (gameStages.ActiveStateName == fightState || !fought))
            {
                if (gameStages.ActiveStateName == fightState) fought = true;
                fillers.RemoveAll(Broken);
                yield return new WaitForSeconds(1f);
            }
            LiveLimit.LowerLimit(limitGroup);
            Game.Enemies.TurnsIntoBowler.Release(this);
            lowered = true;
            Destroy(gameObject);
        }

        private static bool Broken(GameObject pumpkin)
        {
            if (pumpkin == null || !pumpkin.activeInHierarchy) return true;
            foreach (var fsm in pumpkin.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != "Health") continue;
                var health = fsm.FsmVariables.FindFsmFloat("health");
                return health != null && health.Value <= 0f;
            }
            return false;
        }

        private void FindCeiling()
        {
            // The real floor under the middle (the set's spots only give it roughly).
            var over = new Vector3(area.center.x, floorY + 1.5f, area.center.z);
            if (Physics.Raycast(over, Vector3.down, out var floor, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.normal.y > 0.7f)
                floorY = floor.point.y;
            var from = new Vector3(area.center.x, floorY + 1f, area.center.z);
            roofed = Physics.Raycast(from, Vector3.up, out var hit, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            ceilingY = roofed ? hit.point.y - underCeiling : floorY + highest;
            ceilingY = Mathf.Min(ceilingY, floorY + highest);
        }

        // Count pumpkins down from under the ceiling, spread over Seconds.
        private IEnumerator Rain(int count, float seconds)
        {
            if (fill == null || count <= 0) yield break;
            if (stage == null) stage = FindStagePumpkin();
            // The stage pumpkin too: the pile's flying pieces don't hurt it, only the player does.
            if (stage != null && stage.TryGetComponent(out Game.Combat.EnemyHitDamage stageHits)) stageHits.PlayerHitsOnly = true;
            planned.Clear();
            foreach (var f in fillers) if (f != null) planned.Add(f.transform.position);
            var parent = transform.parent;
            float gap = seconds / count;
            for (int i = 0; i < count; i++)
            {
                if (Pick(out var at))
                {
                    var made = Instantiate(fill, at, Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f)), parent);
                    if (made.TryGetComponent(out Rigidbody body) && !body.isKinematic)
                        body.angularVelocity = Random.insideUnitSphere * 2f;
                    // Unhurt while it drops and lands: packed this tight, falling onto the others broke a third of them
                    // (play test 2026-11-11).
                    if (made.TryGetComponent(out Game.Combat.EnemyHitDamage hits))
                    {
                        hits.SettleFor(LandSeconds);
                        // Only the player breaks them: no chain of breaks through the pile (see Player Hits Only).
                        hits.PlayerHitsOnly = true;
                    }
                    fillers.Add(made);
                    planned.Add(at);
                    Dropped++;
                }
                else NoSpot++;
                yield return new WaitForSeconds(gap);
            }
        }

        // A free spot on the floor, under the ceiling: not by the player, the stage pumpkin or another pumpkin.
        private bool Pick(out Vector3 at)
        {
            var head = Camera.main != null ? Camera.main.transform.position : new Vector3(9999f, 0f, 9999f);
            for (int tries = 0; tries < 24; tries++)
            {
                float x = Random.Range(area.min.x, area.max.x), z = Random.Range(area.min.z, area.max.z);
                var top = new Vector3(x, ceilingY, z);
                if (!Physics.Raycast(top, Vector3.down, out var hit, ceilingY - floorY + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.7f || Mathf.Abs(hit.point.y - floorY) > 0.35f) continue;
                // Inside the room: under its ceiling too (outside the walls there's none).
                if (roofed && !Physics.Raycast(hit.point + Vector3.up * 0.3f, Vector3.up, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (RoomKit.BehindWall(hit.point)) continue;
                if (Flat(top - head) < clearOfPlayer) continue;
                if (stage != null && Flat(top - stage.position) < stageGap) continue;
                bool crowded = false;
                foreach (var p in planned) if (Flat(top - p) < spacing) { crowded = true; break; }
                if (crowded) continue;
                at = top;
                return true;
            }
            at = default;
            return false;
        }

        /// <summary>Whether the stage pumpkin was moved to a random spot (Play tests).</summary>
        public bool StageMoved { get; private set; }

        // The set's FSM makes the stage pumpkin at the same time as this runner: wait for it (a second at most), then move
        // it to a random free spot while it's still growing in.
        private IEnumerator MoveStagePumpkin()
        {
            for (float waited = 0f; waited < 1f; waited += Time.deltaTime)
            {
                stage = FindStagePumpkin();
                if (stage != null) break;
                yield return null;
            }
            if (stage == null) yield break;
            // Its height over the floor as the FSM made it (its pivot), kept at the new spot.
            float overFloor = Mathf.Max(0f, stage.position.y - floorY);
            // Strict first (on the NavMesh it runs on), then without the NavMesh if the room has none there.
            if (!PickStageSpot(true, out var floor) && !PickStageSpot(false, out floor)) yield break;
            var at = floor + Vector3.up * overFloor;
            var turn = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * stage.rotation;
            if (stage.TryGetComponent(out Rigidbody body))
            {
                if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                body.position = at;
                body.rotation = turn;
            }
            stage.SetPositionAndRotation(at, turn);
            Physics.SyncTransforms();
            StageMoved = true;
        }

        // A random spot on the floor for the stage pumpkin: inside the room, away from the player and the walls.
        private bool PickStageSpot(bool onNavMesh, out Vector3 at)
        {
            var head = Camera.main != null ? Camera.main.transform.position : new Vector3(9999f, 0f, 9999f);
            for (int tries = 0; tries < 60; tries++)
            {
                float x = Random.Range(area.min.x, area.max.x), z = Random.Range(area.min.z, area.max.z);
                var top = new Vector3(x, ceilingY, z);
                if (Flat(top - head) < stageFromPlayer) continue;
                if (!Physics.Raycast(top, Vector3.down, out var hit, ceilingY - floorY + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.transform.IsChildOf(stage)) continue;
                if (hit.normal.y < 0.7f || Mathf.Abs(hit.point.y - floorY) > 0.35f) continue;
                if (roofed && !Physics.Raycast(hit.point + Vector3.up * 0.3f, Vector3.up, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                // Never behind the room's walls (user 2026-11-28: it hid behind the storage room's wall, where the
                // shared floor and the roof's edge go on past it).
                if (RoomKit.BehindWall(hit.point)) continue;
                if (NearWall(hit.point)) continue;
                if (onNavMesh && !UnityEngine.AI.NavMesh.SamplePosition(hit.point, out _, 0.3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                at = hit.point;
                return true;
            }
            at = default;
            return false;
        }

        // Anything standing (a wall, furniture) within Stage From Walls around the spot, at pumpkin height.
        private bool NearWall(Vector3 floor)
        {
            var from = floor + Vector3.up * 0.3f;
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                if (!Physics.Raycast(from, dir, out var hit, stageFromWalls, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                // Not loose things lying about, nor the stage pumpkin itself.
                if (hit.rigidbody != null && !hit.rigidbody.isKinematic && hit.collider.bounds.size.magnitude < 1f) continue;
                if (stage != null && hit.collider.transform.IsChildOf(stage)) continue;
                return true;
            }
            return false;
        }

        private Transform FindStagePumpkin()
        {
            if (string.IsNullOrEmpty(stagePumpkin) || transform.parent == null) return null;
            foreach (Transform t in transform.parent)
            {
                if (t.name.Replace("(Clone)", "").Trim() == stagePumpkin) return t;
            }
            return null;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
