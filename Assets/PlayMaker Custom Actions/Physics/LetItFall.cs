using UnityEngine;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory(ActionCategory.Physics)]
    [Tooltip("Lets go of a physics object that was pinned in the air (its Rigidbody's Freeze Position / Rotation ticks): it " +
             "falls and rolls by itself from here. E.g. the rooftop's lantern when its post breaks (owner, 2026-12-30).")]
    public class LetItFall : FsmStateAction
    {
        [RequiredField]
        [CheckForComponent(typeof(Rigidbody))]
        [Tooltip("What falls (it needs a Rigidbody).")]
        public FsmOwnerDefault gameObject;

        public override void Reset() => gameObject = null;

        public override void OnEnter()
        {
            var go = Fsm.GetOwnerDefaultTarget(gameObject);
            if (go != null && go.TryGetComponent(out Rigidbody body))
            {
                body.isKinematic = false;
                body.useGravity = true;
                body.constraints = RigidbodyConstraints.None;
                body.WakeUp();
            }
            Finish();
        }
    }
}
