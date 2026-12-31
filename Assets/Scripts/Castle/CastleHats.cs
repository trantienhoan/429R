using System.Collections.Generic;
using System.Linq;
using Game.Adventure;
using HutongGames.PlayMaker.Actions;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Castle
{
    /// <summary>
    /// The hat table in the castle: it's up sooner, a thing in the player's hand can tap a hat (both hands full), and with the
    /// table smashed before a hat was picked the same hats float where they were. Picked once: GAMESTAGES leaves its hat state
    /// on the first one. A hat lifted by a free hand goes as on the old road.
    /// </summary>
    public class CastleHats : MonoBehaviour
    {
        private class Hat
        {
            public string name, take;      // the hat, and the table's event for it
            public Transform point;
            public Vector3 at;
            public GameObject prefab;
            public Transform thing;        // on the table, or floating
            public readonly HashSet<Rigidbody> near = new();
        }

        public static CastleHats Current { get; private set; }
        /// <summary>Hats picked (for tests), how the last one was, and how long the table took to be ready (seconds).</summary>
        public static int Picks { get; private set; }
        public static string LastPick { get; private set; } = "";
        public float ReadyAfter { get; private set; } = -1f;
        public bool Floating { get; private set; }
        public IEnumerable<Transform> OnOffer => hats.Where(h => h.thing != null).Select(h => h.thing);

        private readonly List<Hat> hats = new();
        private readonly List<XRBaseInteractor> hands = new();
        private readonly Dictionary<Rigidbody, (Vector3 at, Quaternion turn)> last = new();
        private PlayMakerFSM stages, table;
        private XROrigin origin;
        private Vector3 lastRig;
        private string state;
        private float began, tableAt = -1f, pickAt = -1f;
        private Vector3 rest;
        private bool popped, had;
        private Hat picked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Picks = 0;
            LastPick = "";
        }

        public static void Begin()
        {
            if (Current != null) Destroy(Current.gameObject);
            Current = new GameObject("Castle Hats").AddComponent<CastleHats>();
        }

        private void Start()
        {
            stages = Game.GameStages.Fsm();
            state = stages.ActiveStateName;
            origin = FindAnyObjectByType<XROrigin>();
            if (origin != null) origin.GetComponentsInChildren(true, hands);
            lastRig = origin != null ? origin.transform.position : Vector3.zero;
            began = Time.time;
        }

        private void OnDestroy()
        {
            if (Floating) foreach (var h in hats) if (h.thing != null) Destroy(h.thing.gameObject);
            if (Current == this) Current = null;
        }

        private void Update()
        {
            if (stages == null || stages.ActiveStateName != state)
            {
                Destroy(gameObject);
                return;
            }
            if (!had) FindTable();
            else if (table != null) Table();
            else if (!Floating && picked == null && !SkullIsOut()) Float();
            if (Floating) Bob();
            // (Not from the hallway, through the door: the room is for a player who is in it.)
            if (picked == null) { if (CastleRun.I == null || CastleRun.I.Arrived) Taps(); }
            else if (Time.time >= pickAt) Choose();
            Remember();
        }

        // ------------------------------------------------------------------------------------------------ the table

        private void FindTable()
        {
            foreach (var fsm in FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (fsm.FsmName == "Magic_Hat_GAME") table = fsm;
            if (table == null) return;
            had = true;
            tableAt = Time.time;
            foreach (var (point, name, take) in new[] { ("Hat_1_Pos", "Hat_Green", "next"), ("Hat_2_Pos", "Hat_Black", "check"), ("Hat_3_Pos", "Hat_Blue", "deck") })
            {
                var p = table.transform.Find(point);
                if (p == null) continue;
                hats.Add(new Hat { name = name, take = take, point = p, prefab = CastleShell.Made(p) });
            }
            // Up by its own way, only sooner: its place is its spawn point's.
            rest = table.transform.position;
            foreach (var fsm in table.GetComponents<PlayMakerFSM>())
                foreach (var s in fsm.FsmStates)
                    foreach (var a in s.Actions)
                        if (a is TweenPosition rise && rise.Active)
                        {
                            rest = Spawned() ?? rest;
                            rise.Finish();
                        }
            table.transform.position = rest + Vector3.down * 1.53f;
        }

        private Vector3? Spawned()
        {
            foreach (Transform t in stages.transform)
                if (t.name == "--Bedroom--MagicTable--")
                    foreach (Transform point in t)
                    {
                        var makes = CastleShell.Made(point);
                        if (makes != null && table.name.StartsWith(makes.name)) return point.position;
                    }
            return null;
        }

        private void Table()
        {
            var set = CastleSettings.I;
            float up = Mathf.Clamp01((Time.time - tableAt) / set.tableSeconds);
            if (up < 1f || table.transform.position != rest) table.transform.position = rest + Vector3.down * (1.53f * (1f - up) * (1f - up));
            if (!popped && Time.time - tableAt >= set.hatsSeconds)
            {
                popped = true;
                foreach (var h in hats)
                    if (h.point != null && h.point.gameObject.activeInHierarchy)
                        foreach (var fsm in h.point.GetComponents<PlayMakerFSM>())
                            if (fsm.ActiveStateName is "Wait" or "State 1") fsm.SendEvent("FINISHED");
            }
            foreach (var h in hats)
            {
                if (h.thing == null) h.thing = table.transform.Find(h.name + "(Clone)");
                if (h.point != null) h.at = h.point.position;
            }
            if (popped && ReadyAfter < 0f && hats.Any(h => h.thing != null)) ReadyAfter = Time.time - began;
            // (Lifted by a free hand, or knocked off its place: the old road's way from here.)
            if (picked != null || table.ActiveStateName is not { } now || !now.StartsWith("Hat_")) return;
            picked = new Hat { name = "by hand" };
            Picks++;
            LastPick = "the table's own way, " + now;
            Debug.Log($"[Castle] A hat is picked: {LastPick}.");
        }

        private static readonly string[] Skulls = { "Skull_Chaos", "Skull_Stuffs", "Skull_Pumpkin" };
        private static string EventOf(string skull) => skull.Contains("Chaos") ? "next" : skull.Contains("Pumpkin") ? "pumpkin" : "check";

        private static bool SkullIsOut()
        {
            foreach (string s in Skulls)
            {
                var skull = Game.Gates.GateExit.Global(s);
                if (skull != null && skull.activeInHierarchy) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------------------------------------ the table smashed

        // The same hats, where they were, over nothing: the choice isn't lost with the table.
        private void Float()
        {
            Floating = true;
            var offered = HatOffer.Current != null ? HatOffer.Current.Offered.Count : hats.Count;
            int shown = 0;
            foreach (var h in hats)
            {
                h.thing = null;
                bool third = hats.Count == 3 && offered == 2 && h.name == "Hat_Black";
                if (h.prefab == null || third || shown >= offered) continue;
                shown++;
                var hold = new GameObject("Castle Holder");
                hold.SetActive(false);
                var made = Instantiate(h.prefab, hold.transform);
                made.name = h.name;
                foreach (var b in made.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(b);
                foreach (var c in made.GetComponentsInChildren<Joint>(true)) DestroyImmediate(c);
                foreach (var c in made.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
                foreach (var c in made.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(c);
                made.transform.SetParent(transform, false);
                made.transform.position = h.at;
                Destroy(hold);
                h.thing = made.transform;
            }
            Debug.Log($"[Castle] The hat table is gone: {shown} hats float where they were.");
        }

        private void Bob()
        {
            for (int i = 0; i < hats.Count; i++)
                if (hats[i].thing != null && hats[i] != picked)
                    hats[i].thing.SetPositionAndRotation(hats[i].at + Vector3.up * (0.05f * Mathf.Sin(Time.time * 2f + i)), Quaternion.Euler(0f, Time.time * 30f, 0f));
        }

        // ------------------------------------------------------------------------------------------------ tapping

        private void Taps()
        {
            var set = CastleSettings.I;
            float dt = Mathf.Max(0.001f, Time.deltaTime);
            var rig = origin != null ? (origin.transform.position - lastRig) / dt : Vector3.zero;
            foreach (var h in hats)
            {
                if (h.thing == null) continue;
                var middle = MiddleOf(h.thing);
                foreach (var hand in hands)
                {
                    if (hand == null || !hand.isActiveAndEnabled) continue;
                    if (!hand.hasSelection)
                    {
                        // A free hand takes a floating hat by touching it. (A hand has more than one way to grab: with any of them
                        // busy it's a full hand, and that one taps.)
                        if (Floating && hand.handedness != InteractorHandedness.None && !hands.Any(o => o != null && o.handedness == hand.handedness && o.isActiveAndEnabled && o.hasSelection) && Vector3.Distance(hand.transform.position, middle) < set.tapReach) { Pick(h, "touched"); return; }
                        continue;
                    }
                    foreach (var held in hand.interactablesSelected)
                    {
                        if (held is not XRGrabInteractable grab || grab == null || !grab.TryGetComponent(out Rigidbody body) || grab.transform == h.thing) continue;
                        var (point, far) = Nearest(grab, middle);
                        if (far > set.tapReach) { if (far > set.tapReach + 0.06f) h.near.Remove(body); continue; }
                        // (Resting against it already, or carried along by walking: no tap.)
                        if (!last.TryGetValue(body, out var was) || h.near.Contains(body)) { h.near.Add(body); continue; }
                        var before = was.at + was.turn * (Quaternion.Inverse(body.transform.rotation) * (point - body.transform.position));
                        float speed = ((point - before) / dt - rig).magnitude;
                        if (speed < set.tapSpeed) continue;
                        Pick(h, "tapped with " + grab.name);
                        return;
                    }
                }
            }
        }

        private static Vector3 MiddleOf(Transform thing)
        {
            var look = thing.GetComponentInChildren<Renderer>();
            return look != null ? look.bounds.center : thing.position;
        }

        private static (Vector3 point, float far) Nearest(XRGrabInteractable grab, Vector3 to)
        {
            var best = grab.transform.position;
            float far = Vector3.Distance(best, to);
            foreach (var part in grab.colliders)
            {
                if (part == null || !part.enabled || part.isTrigger) continue;
                var p = part is MeshCollider { convex: false } ? part.ClosestPointOnBounds(to) : part.ClosestPoint(to);
                float d = Vector3.Distance(p, to);
                if (d < far) (best, far) = (p, d);
            }
            return (best, far);
        }

        private void Remember()
        {
            last.Clear();
            foreach (var hand in hands)
                if (hand != null && hand.hasSelection)
                    foreach (var held in hand.interactablesSelected)
                        if (held is XRGrabInteractable grab && grab != null && grab.TryGetComponent(out Rigidbody body))
                            last[body] = (body.transform.position, body.transform.rotation);
            if (origin != null) lastRig = origin.transform.position;
        }

        // ------------------------------------------------------------------------------------------------ picking

        private void Pick(Hat h, string how)
        {
            picked = h;
            Picks++;
            LastPick = h.name + " " + how;
            Debug.Log($"[Castle] {LastPick}.");
            pickAt = Time.time + 0.35f;
            if (!Floating && table != null)
            {
                // As if it was lifted: the table shows what is under it, and the offer notes the room.
                table.SendEvent(h.take);
                if (h.thing.TryGetComponent(out Rigidbody body))
                {
                    body.isKinematic = false;
                    body.linearVelocity = Vector3.up * 3f + Random.insideUnitSphere * 0.5f;
                }
                return;
            }
            if (HatOffer.Current == null) return;
            var ids = HatOffer.Current.Offered;
            int at = hats.Where(x => x.thing != null).ToList().IndexOf(h);
            if (at < 0 || at >= ids.Count) return;
            AdventureRun.SetVariant(HatOffer.Current.Room, ids[at]);
            AdventureRun.SaveNow();
        }

        private void Choose()
        {
            if (picked.name == "by hand") return;
            string send = "check";
            var rooms = AdventureSettings.I.rooms;
            var variant = HatOffer.Current != null ? rooms.Find(AdventureRun.VariantOf(HatOffer.Current.Room)) : null;
            if (variant != null && rooms.SkullOf(variant) != null) send = EventOf(rooms.SkullOf(variant).name);
            else
                foreach (string s in Skulls)
                {
                    var skull = Game.Gates.GateExit.Global(s);
                    if (skull != null && skull.activeInHierarchy) send = EventOf(s);
                }
            if (table != null) table.SendEvent("next");
            stages.SendEvent(send);
        }
    }
}
