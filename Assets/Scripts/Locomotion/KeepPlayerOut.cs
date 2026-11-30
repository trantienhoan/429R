using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Locomotion
{
    /// <summary>
    /// The player can't walk into this (user 2026-11-29: "make the wood barrel in whack pumkin 6 7 cannot be walk
    /// through"). Walking with the stick already stops at its collider, but a real step in the headset moves only the head,
    /// and Body Under Head puts the body under it without asking the colliders, so a step went right into the barrel. Now,
    /// whenever the head (and the body under it) is inside its round footprint (its box's width round its middle, plus the
    /// body's own radius), the whole rig is pushed straight back out, head and all, while it stands where the player is
    /// (between their feet and their head). Goes on the whack barrels (Prefabs/BedRoom/Wood_Barrel_1-8): Tools > 429 Game
    /// > Whack > Barrels Keep The Player Out.
    /// </summary>
    [DisallowMultipleComponent]
    public class KeepPlayerOut : MonoBehaviour
    {
        [Tooltip("How much of its box's half-width counts as its footprint (1 = the whole width of the box).")]
        [Range(0.3f, 1.5f)]
        [SerializeField] private float footprint = 1f;

        private static XROrigin origin;
        private static CharacterController body;
        private BoxCollider box;

        private void Awake()
        {
            box = GetComponent<BoxCollider>();
        }

        private void LateUpdate()
        {
            if (box == null || !box.enabled || box.isTrigger) return;
            if (origin == null)
            {
                origin = FindAnyObjectByType<XROrigin>();
                body = origin != null ? origin.GetComponent<CharacterController>() : null;
                if (origin == null) return;
            }
            if (origin.Camera == null) return;
            var head = origin.Camera.transform.position;
            var bounds = box.bounds;
            float feet = origin.transform.position.y;
            if (bounds.max.y < feet + 0.15f || bounds.min.y > head.y) return;

            var middle = box.transform.TransformPoint(box.center);
            var scale = box.transform.lossyScale;
            float reach = 0.5f * Mathf.Max(Mathf.Abs(box.size.x * scale.x), Mathf.Abs(box.size.z * scale.z)) * footprint +
                          (body != null ? body.radius : 0.12f);
            float dx = head.x - middle.x, dz = head.z - middle.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d >= reach) return;
            var away = d > 0.001f
                ? new Vector3(dx / d, 0f, dz / d)
                : -Vector3.ProjectOnPlane(origin.Camera.transform.forward, Vector3.up).normalized;
            origin.transform.position += away * (reach - d);
        }
    }
}
