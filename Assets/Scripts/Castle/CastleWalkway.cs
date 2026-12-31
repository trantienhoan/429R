using System.Collections.Generic;
using UnityEngine;

namespace Game.Castle
{
    /// <summary>
    /// The way through an open doorway: loose things that lie in it for a moment go gently to its side, so a box or a piece of
    /// a broken door never shuts the player in.
    /// </summary>
    public class CastleWalkway
    {
        private const float Half = 0.55f, Deep = 1.1f;

        private readonly Dictionary<Rigidbody, float> since = new();
        private readonly List<Rigidbody> gone = new();
        private readonly Collider[] found = new Collider[64];
        private float next;

        /// <summary>Things eased aside so far (for tests).</summary>
        public int Eased { get; private set; }

        /// <summary>Call it every frame while the doorway is open. The doorway's own forward leads through it.</summary>
        public void Clear(Vector3 doorway, Quaternion turn, Transform player, float wait)
        {
            if (Time.time < next) return;
            next = Time.time + 0.1f;
            int n = Physics.OverlapBoxNonAlloc(doorway + Vector3.up * 0.7f, new Vector3(Half, 0.65f, Deep), found, turn, ~0, QueryTriggerInteraction.Ignore);
            var now = new HashSet<Rigidbody>();
            for (int i = 0; i < n; i++)
            {
                var thing = found[i].attachedRigidbody;
                if (thing == null || thing.isKinematic || (player != null && thing.transform.IsChildOf(player)) || CastleDoor.IsHeld(thing) || thing.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() != null) continue;
                now.Add(thing);
                if (!since.TryGetValue(thing, out float from)) { since[thing] = Time.time; Eased++; continue; }
                if (Time.time - from < wait) continue;
                var at = Quaternion.Inverse(turn) * (thing.worldCenterOfMass - doorway);
                // (Under the door itself it goes back into its room first: the walls are at the sides there.)
                var way = Mathf.Abs(at.z) < 0.45f ? new Vector3(0f, 0f, at.z > 0f ? 1f : -1f) : new Vector3(at.x > 0f ? 1f : -1f, 0f, 0f);
                thing.WakeUp();
                var push = turn * way * 1.1f;
                thing.linearVelocity = new Vector3(push.x, Mathf.Min(0.6f, Mathf.Max(0.25f, thing.linearVelocity.y)), push.z);
            }
            gone.Clear();
            foreach (var thing in since.Keys) if (thing == null || !now.Contains(thing)) gone.Add(thing);
            foreach (var thing in gone) since.Remove(thing);
        }
    }
}
