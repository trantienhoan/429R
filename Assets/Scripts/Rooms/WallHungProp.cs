using System.Collections.Generic;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// A prop that hangs on a room wall (picture, banner, hanging shelf, spider web). Its Rigidbody is frozen so it
    /// stays on the wall; when the room's walls go, the room (Drop Wall Hung Props) calls <see cref="Drop"/> and it
    /// falls to the floor. Goes on the prop's root, next to its Rigidbody.
    /// </summary>
    [DisallowMultipleComponent]
    public class WallHungProp : MonoBehaviour
    {
        [Tooltip("When it drops, a heavier mass is lowered to this, so a shelf made very heavy to stay put on the wall " +
                 "doesn't crush or fling what it lands on.")]
        [Min(0.1f)] [SerializeField] private float massWhenDropped = 20f;
        [Tooltip("A prop that can be picked up once it has fallen (the hanging candle, user 2026-11-26): its XR Grab " +
                 "Interactable stays switched off on the wall and is switched on when it drops.")]
        [SerializeField] private bool grabbableWhenDropped = true;

        [Tooltip("What holds it (the lantern's hook): it stays on the wall when it's knocked off, and goes when the wall goes. Empty: nothing.")]
        [SerializeField] private Transform mount;

        /// <summary>What holds it to the wall (null: nothing of its own).</summary>
        public Transform Mount => mount;

        /// <summary>Every wall-hung prop that's in the game right now.</summary>
        public static readonly List<WallHungProp> Active = new List<WallHungProp>();

        public bool Dropped { get; private set; }

        private void OnEnable() => Active.Add(this);

        private void OnDisable() => Active.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        /// <summary>
        /// Drops every wall-hung prop within Margin metres of Area (a playroom brick wall breaking: its candle mustn't
        /// stay hanging on nothing, user 2026-12-04). Returns how many dropped.
        /// </summary>
        public static int DropNear(Bounds area, float margin)
        {
            area.Expand(margin * 2f);
            int dropped = 0;
            foreach (var prop in Active.ToArray())
            {
                if (prop == null || prop.Dropped || !area.Contains(prop.transform.position)) continue;
                prop.Drop();
                dropped++;
            }
            return dropped;
        }

        public void Drop() => Drop(false);

        /// <summary>It falls. The wall stays: so does its hook; the wall goes: the hook goes with it.</summary>
        public void Drop(bool wallStays)
        {
            if (Dropped) return;
            Dropped = true;
            if (mount != null)
            {
                if (wallStays)
                {
                    // (On its own now: it's told as well when its wall goes.)
                    mount.SetParent(transform.parent, true);
                    mount.gameObject.AddComponent<WallHungProp>().mount = mount;
                }
                else mount.gameObject.SetActive(false);
            }
            if (!TryGetComponent(out Rigidbody body)) return;
            body.isKinematic = false;
            body.useGravity = true;
            body.constraints = RigidbodyConstraints.None;
            if (body.mass > massWhenDropped) body.mass = massWhenDropped;
            body.WakeUp();
            if (grabbableWhenDropped && TryGetComponent(out UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grab) && !grab.enabled)
                grab.enabled = true;
        }
    }
}
