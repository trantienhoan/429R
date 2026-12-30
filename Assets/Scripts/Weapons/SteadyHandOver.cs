using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace Game.Weapons
{
    /// <summary>
    /// Held in two hands, one lets go: the other goes on holding this thing just as it was, instead of pulling its grip into the
    /// palm (GPT's third pass, 2026-12-30: the pan jumped 17 cm, the legendary sword 28 cm).
    /// Why it jumped: the hand that's left becomes "the first hand", and XR Interaction holds a thing by its Attach in that one.
    /// While two hands hold it, this notes how the thing is meant to sit in each of them; when one goes, the other keeps that.
    /// Meant to, not where it is just then: in a fast swing it trails behind the hands, and would stay crooked for good.
    /// Let go altogether, or this switched off, the next hand takes it by its grip as ever. It adds no speed, damage or help.
    /// Goes on the thing's root, next to the XR Grab Interactable. Tools > 429 Game > Weapons > Grip Trials > Steady Hand-Over.
    /// </summary>
    // (Its Start after Hand On Handle's: it has to be the last to see where the thing goes.)
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class SteadyHandOver : XRBaseGrabTransformer
    {
        // How it sits in one hand: from that hand's own point.
        private struct Sit
        {
            public IXRSelectInteractor by;
            public Pose pose;
        }

        private XRGrabInteractable grab;
        private bool startDynamicAttach;
        private Sit first, second;

        protected override RegistrationMode registrationMode => RegistrationMode.SingleAndMultiple;

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            startDynamicAttach = grab.useDynamicAttach;
            // (It would measure the hold once more, from where the thing happens to be.)
            grab.reinitializeDynamicAttachEverySingleGrab = false;
        }

        protected override void Start()
        {
            if (!TryGetComponent(out XRGeneralGrabTransformer _)) gameObject.AddComponent<XRGeneralGrabTransformer>();
            base.Start();
            grab.MoveSingleGrabTransformerTo(this, grab.singleGrabTransformersCount - 1);
            grab.MoveMultipleGrabTransformerTo(this, grab.multipleGrabTransformersCount - 1);
        }

        private void OnEnable() => grab.selectExited.AddListener(OnLetGo);

        private void OnDisable()
        {
            grab.selectExited.RemoveListener(OnLetGo);
            Forget();
        }

        private void Forget()
        {
            first = second = default;
            grab.useDynamicAttach = startDynamicAttach;
        }

        /// <inheritdoc />
        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
        {
            // (The two phases in which it's worked out anew. It only looks on.)
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic && updatePhase != XRInteractionUpdateOrder.UpdatePhase.OnBeforeRender) return;
            var hands = grabInteractable.interactorsSelecting;
            if (hands.Count < 2) return;
            first = In(hands[0], targetPose);
            second = In(hands[1], targetPose);
        }

        private Sit In(IXRSelectInteractor by, Pose thing)
        {
            var point = by.GetAttachTransform(grab);
            var back = Quaternion.Inverse(point.rotation);
            return new Sit { by = by, pose = new Pose(back * (thing.position - point.position), back * thing.rotation) };
        }

        private void OnLetGo(SelectExitEventArgs args)
        {
            var hands = grab.interactorsSelecting;
            if (hands.Count == 0)
            {
                Forget();
                return;
            }
            if (hands.Count > 1) return;
            var stays = hands[0];
            // (Both within one frame: from where it is.)
            var sit = stays == first.by ? first : stays == second.by ? second : In(stays, new Pose(transform.position, transform.rotation));
            grab.useDynamicAttach = true;
            // XR Interaction's own point for this hand, on the thing: from now on it's held there, and that's all.
            var hold = grab.GetAttachTransform(stays);
            if (hold == null || hold == grab.attachTransform || hold == transform) return;
            var turn = transform.rotation * Quaternion.Inverse(sit.pose.rotation);
            hold.SetPositionAndRotation(transform.position - turn * sit.pose.position, turn);
            first = second = default;
        }
    }
}
