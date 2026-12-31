using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Game.Inventory;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Counts out a broken chase head's sweets once, just after its shell has dropped its own: what is missing to three (and
    /// one at the end at least), and the ones for a clever finish. They pop up out of where it was and land round it on clear
    /// floor, not at the player's head. Made by Chase Head; it's on its own, as the head is gone by then.
    /// </summary>
    public class ChaseHeadSweets : MonoBehaviour
    {
        // The shell's own come within a few frames of its drop.
        private const float CountAfter = 0.2f;
        private const float Near = 2.2f;
        private const float Flight = 0.62f;
        private const float BetweenPops = 0.05f;
        private static readonly Regex Sweet = new(@"^Candy_(\d+)(\(Clone\))?$");
        private static readonly RaycastHit[] under = new RaycastHit[16];
        private static readonly Collider[] around = new Collider[16];
        private static readonly List<GameObject> kinds = new();

        /// <summary>What one head paid.</summary>
        public struct Bill
        {
            public string head, why;
            public int trail, shell, skills, extra;
            public int Total => trail + shell + extra;
        }

        /// <summary>The last one paid, and how many there have been (Play tests).</summary>
        public static Bill Last { get; private set; }
        public static int Paid { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Last = default;
            Paid = 0;
        }

        public static void Pay(Vector3 at, GameObject[] sweets, HashSet<int> before, int trail, int skills, string why, ChaseHeadSettings set, string head)
        {
            var one = new GameObject("Chase Head Sweets").AddComponent<ChaseHeadSweets>();
            one.StartCoroutine(one.Count(at, sweets, new HashSet<int>(before), trail, skills, why, set, head));
        }

        /// <summary>The rule: three in all, one at the end at least, and the clever ones on top; never past the ceiling.</summary>
        public static int Extra(int trail, int shell, int skills, int least, int leastAtTheEnd, int most)
        {
            int extra = Mathf.Max(0, Mathf.Max(least - trail - shell, leastAtTheEnd - shell)) + Mathf.Max(0, skills);
            return Mathf.Clamp(extra, 0, Mathf.Max(0, most - trail - shell));
        }

        private IEnumerator Count(Vector3 at, GameObject[] sweets, HashSet<int> before, int trail, int skills, string why, ChaseHeadSettings set, string head)
        {
            float from = Time.time;
            for (int frames = 0; frames < 4 || Time.time - from < CountAfter; frames++) yield return null;

            int shell = 0;
            var made = ChaseHead.Made();
            if (made != null)
                foreach (Transform thing in made)
                    if (!before.Contains(thing.GetInstanceID()) && Sweet.IsMatch(thing.name) && (thing.position - at).sqrMagnitude < Near * Near) shell++;
            var bill = new Bill { head = head, why = why, trail = trail, shell = shell, skills = skills };
            bill.extra = Extra(trail, shell, skills, set.leastSweets, set.leastAtTheEnd, set.most);

            kinds.Clear();
            foreach (var sweet in sweets)
            {
                var match = sweet != null ? Sweet.Match(sweet.name) : null;
                if (match != null && match.Success && CandyKinds.InGame(int.Parse(match.Groups[1].Value))) kinds.Add(sweet);
            }
            if (kinds.Count == 0) bill.extra = 0;
            Last = bill;
            Paid++;
            if (Debug.isDebugBuild)
                Debug.Log($"[Chase Head] {head} paid: trail {trail} + shell {shell} + extra {bill.extra}{(skills > 0 ? $" ({skills} for {why})" : "")} = {bill.Total}");

            // Each another colour than the last one.
            var pick = kinds.ToArray();
            int kind = Random.Range(0, Mathf.Max(1, pick.Length));
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < bill.extra; i++)
            {
                Pop(pick[kind], at, turn + i * 360f / Mathf.Max(3, bill.extra), set);
                kind = (kind + 1 + Random.Range(0, Mathf.Max(1, pick.Length - 1))) % pick.Length;
                yield return new WaitForSeconds(BetweenPops);
            }
            Destroy(gameObject);
        }

        // Up out of the middle and down onto a clear spot round it.
        private static void Pop(GameObject sweet, Vector3 at, float turn, ChaseHeadSettings set)
        {
            var from = at + Vector3.up * 0.15f;
            var velocity = Vector3.up * 1.6f;
            var eyes = Camera.main;
            for (int i = 0; i < 12; i++)
            {
                var way = Quaternion.Euler(0f, turn + (i + 1) / 2 * (i % 2 == 0 ? 30f : -30f), 0f) * Vector3.forward;
                var spot = at + way * Random.Range(set.fan.x, set.fan.y);
                if (!Floor(spot, at, out var land)) continue;
                if (eyes != null)
                {
                    var toHead = eyes.transform.position - land;
                    toHead.y = 0f;
                    if (toHead.magnitude < 0.45f) continue;
                }
                var flat = land - from;
                float down = flat.y + 0.08f;
                flat.y = 0f;
                velocity = flat / Flight + Vector3.up * (down / Flight - Physics.gravity.y * Flight * 0.5f);
                break;
            }
            var one = Instantiate(sweet, from, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), ChaseHead.Made());
            if (one.TryGetComponent(out Rigidbody body)) body.linearVelocity = velocity;
        }

        // Floor the player can reach: level, in the room, no edge, nothing standing on it or between.
        private static bool Floor(Vector3 spot, Vector3 at, out Vector3 land)
        {
            land = default;
            if (!Game.Rooms.RoomKit.InRoom(spot) || Game.Locomotion.FallEdge.Covers(spot)) return false;
            float best = float.MinValue;
            int count = Physics.RaycastNonAlloc(spot + Vector3.up * 0.5f, Vector3.down, under, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!Stands(under[i].collider) || under[i].point.y <= best) continue;
                best = under[i].point.y;
                land = under[i].point;
                if (under[i].normal.y < 0.7f) return false;
            }
            if (best == float.MinValue || Game.Locomotion.FallEdge.Covers(land + Vector3.up * 0.2f)) return false;
            count = Physics.OverlapSphereNonAlloc(land + Vector3.up * 0.2f, 0.12f, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Stands(around[i])) return false;
            return !Physics.Linecast(at + Vector3.up * 0.15f, land + Vector3.up * 0.2f, out var wall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || !Stands(wall.collider);
        }

        private static bool Stands(Collider other) => other.attachedRigidbody == null || other.attachedRigidbody.isKinematic;
    }
}
