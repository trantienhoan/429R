using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace Game.Weapons
{
    /// <summary>
    /// Held, this thing's handle lies in the player's palm, and the hand that's seen closes round it (owner, 2026-12-27; for the
    /// legendary sword and shield). Without it a held thing's grip (the XR Grab Interactable's Attach Transform) comes to the
    /// controller's own point, which is 8 cm in front of the hand model's fist.
    /// Two things, the same for both hands: the grip goes to the palm (Palm, from the controller's point), at any size the thing
    /// has; and the hand model turns thumb up along the handle and goes with it, so it never comes off it in a fast swing. The
    /// controllers, the fists and every other weapon stay as they are, and let go, the hand model goes back to its place.
    /// Goes on the thing's root; its Attach is the middle of the fist on the handle. Not with a dynamic attach. Set up by
    /// Tools > 429 Game > Weapons > Fix Legendary Gear Grip.
    /// </summary>
    // After whatever else moves the hands in Late Update.
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HandOnHandle : XRBaseGrabTransformer
    {
        [Tooltip("The palm, from the controller's own point: right, up, forward, in metres. The middle of the handle goes there.")]
        [SerializeField] private Vector3 palm = new(0f, 0.02f, -0.077f);
        [Tooltip("Along the handle to the thumb's side, in this thing's own space.")]
        [SerializeField] private Vector3 thumbSide = Vector3.up;
        [Tooltip("How closed the hand is round it (1: a full fist, with no room for a handle).")]
        [Range(0f, 1f)]
        [SerializeField] private float closed = 0.85f;
        [Tooltip("Seconds the hand model takes to close round the handle, and to go back.")]
        [Min(0.01f)]
        [SerializeField] private float seconds = 0.12f;
        [Tooltip("The handle is further than this from the palm, in metres (it's still flying to the hand, or it's stuck): the " +
                 "hand model stays with the player's hand.")]
        [Min(0.01f)]
        [SerializeField] private float reach = 0.25f;

        // The hand models (Hand_Knight_Right, the left one is its mirror image): where a handle goes through the closed hand, from
        // the model's own point, in metres; and which way it runs, from the little finger to the thumb.
        private static readonly Vector3 Hole = new(-0.0148f, 0.0124f, 0.056f), Along = new(-0.857f, 0.515f, 0f);

        private class Model
        {
            public Transform at;
            public AnimateHandOnInput fingers;
            public Vector3 homePosition;
            public Quaternion homeRotation;
            // The thing the hand is on.
            public HandOnHandle on;
        }

        private static readonly Dictionary<Transform, Model> models = new();

        private XRGrabInteractable grab;
        private Model hand;
        private bool left;
        private float share;

        /// <summary>For tests: the hand model is all the way on the handle.</summary>
        public bool OnIt => hand != null && share >= 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => models.Clear();

        protected override RegistrationMode registrationMode => RegistrationMode.SingleAndMultiple;

        private void Awake() => grab = GetComponent<XRGrabInteractable>();

        // They're run in the order they're listed in (that of the components): XR Interaction's own works the pose out first.
        protected override void Start()
        {
            if (!TryGetComponent(out XRGeneralGrabTransformer _))
            {
                var general = gameObject.AddComponent<XRGeneralGrabTransformer>();
                grab.AddSingleGrabTransformer(general);
                grab.AddMultipleGrabTransformer(general);
            }
            base.Start();
            grab.MoveSingleGrabTransformerTo(this, grab.singleGrabTransformersCount - 1);
            grab.MoveMultipleGrabTransformerTo(this, grab.multipleGrabTransformersCount - 1);
        }

        private void OnEnable() => Application.onBeforeRender += Place;

        private void OnDisable()
        {
            Application.onBeforeRender -= Place;
            Home();
        }

        /// <inheritdoc />
        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
        {
            // (The two phases in which XR Interaction's own works the pose out anew.)
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic && updatePhase != XRInteractionUpdateOrder.UpdatePhase.OnBeforeRender) return;
            var by = Holder;
            if (by != null) targetPose.position += by.GetAttachTransform(grabInteractable).rotation * palm;
        }

        // The hand that holds it by the handle: the first one. (Something without a hand, such as a socket, holds it as before.)
        private XRBaseInputInteractor Holder => grab.interactorsSelecting.Count > 0 ? grab.interactorsSelecting[0] as XRBaseInputInteractor : null;

        private void LateUpdate()
        {
            var by = Holder;
            var model = by != null ? ModelOf(by) : null;
            if (model != null && model != hand)
            {
                Home();
                hand = model;
                // Off the thing it was on, wherever it was.
                if (hand.on != null && hand.on != this) hand.on.Home();
                hand.on = this;
                left = by.handedness == InteractorHandedness.Left;
                share = 0f;
            }
            if (hand == null) return;
            bool on = model != null && grab.attachTransform != null &&
                      (grab.attachTransform.position - Palm(by)).sqrMagnitude < reach * reach;
            share = Mathf.MoveTowards(share, on ? 1f : 0f, Time.deltaTime / seconds);
            if (hand.fingers != null) hand.fingers.heldClose = model != null ? closed : 1f;
            if (model == null && share <= 0f) Home();
            else Place();
        }

        private Vector3 Palm(XRBaseInputInteractor by)
        {
            var point = by.GetAttachTransform(grab);
            return point.position + point.rotation * palm;
        }

        // The model on the handle, or on its way. (Again just before the picture's made: the controllers' tracking moves them then.)
        private void Place()
        {
            if (hand == null || hand.at == null || grab.attachTransform == null) return;
            var parent = hand.at.parent;
            var position = parent.TransformPoint(hand.homePosition);
            var rotation = parent.rotation * hand.homeRotation;
            if (share > 0f)
            {
                var along = transform.TransformDirection(thumbSide);
                var hole = new Vector3(left ? -Hole.x : Hole.x, Hole.y, Hole.z);
                var turned = Quaternion.LookRotation(Vector3.ProjectOnPlane(grab.attachTransform.forward, along), along) *
                             Quaternion.Inverse(Quaternion.LookRotation(Vector3.forward, new Vector3(left ? -Along.x : Along.x, Along.y, Along.z)));
                float t = Mathf.SmoothStep(0f, 1f, share);
                position = Vector3.Lerp(position, grab.attachTransform.position - turned * hole, t);
                rotation = Quaternion.Slerp(rotation, turned, t);
            }
            hand.at.SetPositionAndRotation(position, rotation);
        }

        // Back in its place.
        private void Home()
        {
            if (hand == null) return;
            if (hand.on == this)
            {
                hand.on = null;
                if (hand.fingers != null) hand.fingers.heldClose = 1f;
                if (hand.at != null) hand.at.SetLocalPositionAndRotation(hand.homePosition, hand.homeRotation);
            }
            hand = null;
            share = 0f;
        }

        private static Model ModelOf(XRBaseInputInteractor by)
        {
            var controller = by.transform.parent != null ? by.transform.parent : by.transform;
            if (models.TryGetValue(controller, out var model) && model.at != null) return model;
            var fingers = controller.GetComponentInChildren<AnimateHandOnInput>(true);
            if (fingers == null) return null;
            var at = fingers.transform;
            return models[controller] = new Model { at = at, fingers = fingers, homePosition = at.localPosition, homeRotation = at.localRotation };
        }
    }
}
