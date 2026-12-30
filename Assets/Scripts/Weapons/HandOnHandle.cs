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
    /// Only Seen (GPT's second pass, 2026-12-30): only the hand model goes to the handle. The thing is held to the millimetre as
    /// without this: same reach, weight, lag and aim. For the bow and the weapons whose Attach has to stay (Tools > 429 Game >
    /// Weapons > Grip Trials).
    /// Handed over (two hands had it and one let go, so it's held wherever the other one has it: Two Handed Grip, Steady Hand Over):
    /// the hand model goes to the nearest spot of the handle, and if that's too far off it stays with the player's hand.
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

        [Header("Only the hand that's seen")]
        [Tooltip("Only the hand model goes to the handle. The thing itself is held as if this weren't here: its Attach, reach and " +
                 "aim stay. (Palm isn't used then.)")]
        [SerializeField] private bool onlySeen;
        [Tooltip("Only Seen: the middle of the fist on the handle, in this thing's own space (or in Handle Of's).")]
        [SerializeField] private Vector3 handle;
        [Tooltip("Only Seen: the part the handle belongs to, if it moves (a bone). None: this thing.")]
        [SerializeField] private Transform handleOf;
        [Tooltip("The handle lies across the hand, like a bar behind a shield: Thumb Side is for the right hand, and the left hand's " +
                 "thumb points the other way.")]
        [SerializeField] private bool across;

        [Header("Handed over")]
        [Tooltip("Handed over from the other hand: how far from the middle of the handle the fist may sit, up or down it, in metres.")]
        [Min(0f)]
        [SerializeField] private float slide = 0.02f;
        [Tooltip("This much further to the thumb's side, in metres (a bat's handle goes on past where one hand holds it). 0: the same both ways.")]
        [Min(0f)]
        [SerializeField] private float slideMore;

        // Handed over: the handle is further than this from the player's fist, in metres: the hand model stays with the player's hand.
        // (A thing held in the usual way has its handle 8 cm in front of the fist.)
        private const float Far = 0.13f;
        // The player's fist, from the controller's own point.
        private static readonly Vector3 Fist = new(0f, 0.02f, -0.077f);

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
        // Where on the handle the hand is (metres from its middle to the thumb's side), which way its thumb and its front point on
        // this thing, and whether it's near enough.
        private float slid;
        private Vector3 way, front;
        private bool near;
        // On it now, and where on the player's hand the model last was then: off the thing, it goes back from there.
        private bool on;
        private Vector3 lastAt;
        private Quaternion lastTurn;

        /// <summary>For tests: the hand model is all the way on the handle.</summary>
        public bool OnIt => hand != null && share >= 1f;

        /// <summary>For a thing made in code: only the hand that's seen goes to its handle (Only Seen). Add it before the thing wakes.</summary>
        public static void ShowOn(GameObject thing, Vector3 handle, Vector3 thumbSide, float closed)
        {
            var made = thing.AddComponent<HandOnHandle>();
            made.onlySeen = true;
            made.handle = handle;
            made.thumbSide = thumbSide;
            made.closed = closed;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => models.Clear();

        // (Only Seen: it has no say in how the thing is held.)
        protected override RegistrationMode registrationMode => onlySeen ? RegistrationMode.None : RegistrationMode.SingleAndMultiple;

        private void Awake() => grab = GetComponent<XRGrabInteractable>();

        // They're run in the order they're listed in (that of the components): XR Interaction's own works the pose out first.
        protected override void Start()
        {
            if (onlySeen)
            {
                base.Start();
                return;
            }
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
            // (Handed over, it stays where it is: the palm is in that already.)
            if (by != null && !grabInteractable.useDynamicAttach) targetPose.position += by.GetAttachTransform(grabInteractable).rotation * palm;
        }

        /// <summary>Where in the hand this one sits: from the hand's own point (turned this way) to its grip. Nothing for most things.</summary>
        public static Vector3 PalmFor(XRGrabInteractable grab, Quaternion hand) =>
            !grab.useDynamicAttach && grab.TryGetComponent(out HandOnHandle its) && its.isActiveAndEnabled && !its.onlySeen ? hand * its.palm : Vector3.zero;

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
                on = false;
                TakeHandle(by);
            }
            if (hand == null) return;
            // (Handed over, it was settled then: it doesn't change while the thing trails behind a swing.)
            if (model != null && !grab.useDynamicAttach) near = (Grip.position - Palm(by)).sqrMagnitude < reach * reach;
            on = model != null && (onlySeen || grab.attachTransform != null) && near;
            share = Mathf.MoveTowards(share, on ? 1f : 0f, Time.deltaTime / seconds);
            if (hand.fingers != null) hand.fingers.heldClose = model != null && (near || !grab.useDynamicAttach) ? closed : 1f;
            if (model == null && share <= 0f) Home();
            else Place();
        }

        // A hand new on it: by the middle of the handle; handed over, by the spot of it that's nearest to that hand.
        private void TakeHandle(XRBaseInputInteractor by)
        {
            slid = 0f;
            way = across && left ? -thumbSide : thumbSide;
            front = transform.InverseTransformDirection(Grip.forward);
            if (!grab.useDynamicAttach) return;
            // (Where that hand holds it, on the thing itself: so it's the same in the middle of a swing.)
            var point = grab.GetAttachTransform(by);
            var fist = point.position + point.rotation * Fist;
            var part = Part;
            if (Vector3.Dot(point.rotation * hand.homeRotation * new Vector3(left ? -Along.x : Along.x, Along.y, Along.z), part.TransformDirection(way)) < 0f) way = -way;
            var along = part.TransformDirection(way).normalized;
            if (Vector3.ProjectOnPlane(point.forward, along).sqrMagnitude > 0.03f) front = transform.InverseTransformDirection(point.forward);
            // (Held with the thumb the other way, the thumb's side of the thing is behind the hand.)
            bool turned = Vector3.Dot(way, thumbSide) < 0f;
            slid = Mathf.Clamp(Vector3.Dot(fist - Middle(part), along), turned ? -slide - slideMore : -slide, turned ? slide : slide + slideMore);
            near = (Middle(part) + along * slid - fist).sqrMagnitude < Far * Far;
        }

        private Transform Part => onlySeen && handleOf != null ? handleOf : transform;
        private Vector3 Middle(Transform part) => onlySeen ? part.TransformPoint(handle) : grab.attachTransform.position;

        private Vector3 Palm(XRBaseInputInteractor by)
        {
            // (From the controller itself. Taken from far away, the point it's held by comes flying along with the thing, and the hand
            // model would leave the arm and go to meet it.)
            return onlySeen ? by.transform.position : by.transform.position + by.transform.rotation * palm;
        }

        // What comes to the hand (a thing made in code may have no Attach: then it's the thing itself).
        private Transform Grip => grab.attachTransform != null ? grab.attachTransform : transform;

        // The model on the handle, or on its way. (Again just before the picture's made: the controllers' tracking moves them then.)
        private void Place()
        {
            if (hand == null || hand.at == null || (!onlySeen && grab.attachTransform == null)) return;
            var parent = hand.at.parent;
            var position = parent.TransformPoint(hand.homePosition);
            var rotation = parent.rotation * hand.homeRotation;
            if (on)
            {
                var part = Part;
                var along = part.TransformDirection(way);
                var middle = Middle(part) + along.normalized * slid;
                var hole = new Vector3(left ? -Hole.x : Hole.x, Hole.y, Hole.z);
                var turned = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.TransformDirection(front), along), along) *
                             Quaternion.Inverse(Quaternion.LookRotation(Vector3.forward, new Vector3(left ? -Along.x : Along.x, Along.y, Along.z)));
                lastAt = parent.InverseTransformPoint(middle - turned * hole);
                lastTurn = Quaternion.Inverse(parent.rotation) * turned;
            }
            if (share > 0f)
            {
                // (Thrown, the hand model doesn't fly after it.)
                float t = Mathf.SmoothStep(0f, 1f, share);
                position = Vector3.Lerp(position, parent.TransformPoint(lastAt), t);
                rotation = Quaternion.Slerp(rotation, parent.rotation * lastTurn, t);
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
            on = false;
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
