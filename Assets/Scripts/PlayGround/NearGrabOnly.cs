using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.PlayGround
{
    /// <summary>
    /// Lets this grabbable be picked up only by a hand that's right at it: no grabbing it from afar with the ray.
    /// The hand's attach point has to be within Reach (metres) of the object's colliders. Goes next to the
    /// XR Grab Interactable (e.g. the laughing pumpkins).
    /// From The Hand (the legendary sword, boss balance plan 2026-12-26): measured from the hand itself, never from the end
    /// of its ray, and only for picking it up: once it's in a hand it stays there, and a second hand is left to its Two
    /// Handed Grip.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class NearGrabOnly : MonoBehaviour, IXRSelectFilter
    {
        [Tooltip("How far from the object's surface the hand may be, in metres.")]
        [Min(0f)]
        [SerializeField] private float reach = 0.25f;
        [Tooltip("Measure from the hand itself (never the end of its ray), and only for picking it up: held, it stays in the " +
                 "hand however it's swung. For weapons.")]
        [SerializeField] private bool fromTheHand;

        private XRGrabInteractable grab;
        private Collider[] shapes;

        public bool canProcess => isActiveAndEnabled;

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            shapes = GetComponentsInChildren<Collider>(true);
        }

        private void OnEnable() => grab.selectFilters.Add(this);
        private void OnDisable() => grab.selectFilters.Remove(this);

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            if (fromTheHand)
                return grab.isSelected || interactor is not XRBaseInputInteractor || GentleFarGrab.HandDistance(interactor.transform, grab) <= reach;
            var hand = interactor.GetAttachTransform(interactable);
            if (hand == null) return true;
            var point = hand.position;
            foreach (var shape in shapes)
            {
                if (shape == null || !shape.enabled || shape.isTrigger) continue;
                var closest = shape is MeshCollider { convex: false } ? shape.bounds.ClosestPoint(point) : shape.ClosestPoint(point);
                if ((closest - point).sqrMagnitude <= reach * reach) return true;
            }
            return false;
        }
    }
}
