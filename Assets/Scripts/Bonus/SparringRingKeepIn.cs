using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The Christmas sparring ring's ropes hold (user 2026-12-17: "Make the boxing's ring can't be move past, I see Player
    /// and the snowman walk right over it like it's not there"). Added by SparringRound to the ring it makes. Every frame,
    /// after both have moved: the man is kept inside the ropes (Man Margin in from them), and so is the player (their
    /// head, with Player Margin): the whole rig is put back in, head and all, as Keep Player Out does, so a stick walk and
    /// a real step in the headset both stop at the ropes. A player who started outside the ropes isn't pulled in: they
    /// are held only once they've been inside. The ring's size comes from its own meshes (the posts' corners).
    /// </summary>
    [DisallowMultipleComponent]
    public class SparringRingKeepIn : MonoBehaviour
    {
        [Tooltip("The boxer kept inside the ropes (set by Sparring Round).")]
        public Transform man;
        [Tooltip("How far in from the ropes the man's middle stays, in metres (his body's half width).")]
        [Min(0f)]
        public float manMargin = 0.45f;
        [Tooltip("How far in from the ropes the player's head stays, in metres.")]
        [Min(0f)]
        public float playerMargin = 0.3f;

        private static XROrigin origin;
        // Half the ring's width across (its local x) and along (its local z), in metres; none found: no keeping in.
        private Vector2 half;
        private bool playerInside;

        private void Start()
        {
            half = MeasureHalf();
        }

        // Where its parts stand (the corner posts, the ropes' middles), in its own flat space; with none out there, its
        // meshes' corners (its height grows as it comes up; its width doesn't).
        private Vector2 MeasureHalf()
        {
            float x = 0f, z = 0f;
            var ring = transform;
            foreach (Transform part in ring)
            {
                var offset = part.position - ring.position;
                x = Mathf.Max(x, Mathf.Abs(Vector3.Dot(offset, Flat(ring.right))));
                z = Mathf.Max(z, Mathf.Abs(Vector3.Dot(offset, Flat(ring.forward))));
            }
            if (x >= 0.5f && z >= 0.5f) return new Vector2(x, z);
            x = z = 0f;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var offset = mf.transform.TransformPoint(corner) - ring.position;
                    x = Mathf.Max(x, Mathf.Abs(Vector3.Dot(offset, Flat(ring.right))));
                    z = Mathf.Max(z, Mathf.Abs(Vector3.Dot(offset, Flat(ring.forward))));
                }
            }
            return new Vector2(x, z);
        }

        private void LateUpdate()
        {
            if (half.x < 0.5f || half.y < 0.5f) return;
            var right = Flat(transform.right);
            var forward = Flat(transform.forward);
            var middle = transform.position;

            if (man != null)
            {
                var p = man.position;
                var kept = KeepIn(p, middle, right, forward, manMargin, out bool moved);
                if (moved) man.position = new Vector3(kept.x, p.y, kept.z);
            }

            if (origin == null) origin = FindAnyObjectByType<XROrigin>();
            if (origin == null || origin.Camera == null) return;
            var head = origin.Camera.transform.position;
            var inside = KeepIn(head, middle, right, forward, playerMargin, out bool outside);
            if (!outside)
            {
                playerInside = true;
                return;
            }
            if (!playerInside) return;
            var back = inside - head;
            back.y = 0f;
            origin.transform.position += back;
        }

        // The point moved straight in to Margin inside the ropes (Moved: it was outside that).
        private Vector3 KeepIn(Vector3 point, Vector3 middle, Vector3 right, Vector3 forward, float margin, out bool moved)
        {
            var offset = point - middle;
            float a = Vector3.Dot(offset, right), b = Vector3.Dot(offset, forward);
            float ha = Mathf.Max(0.1f, half.x - margin), hb = Mathf.Max(0.1f, half.y - margin);
            float ca = Mathf.Clamp(a, -ha, ha), cb = Mathf.Clamp(b, -hb, hb);
            moved = !Mathf.Approximately(a, ca) || !Mathf.Approximately(b, cb);
            return point + right * (ca - a) + forward * (cb - b);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }
    }
}
