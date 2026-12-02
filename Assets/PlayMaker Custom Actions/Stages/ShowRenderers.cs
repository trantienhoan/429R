using UnityEngine;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Stages")]
    [Tooltip("Shows or hides every renderer on a GameObject and on everything under it; colliders and scripts keep " +
             "working. E.g. the kit rooftop when the roof breaks (Info, End): its looks go at once, as the old rooftop's " +
             "model did, while its floor still holds the player until the rooftop is gone.")]
    public class ShowRenderers : FsmStateAction
    {
        [RequiredField]
        [Tooltip("The GameObject whose renderers (its own and its children's) are shown or hidden.")]
        public FsmOwnerDefault gameObject;

        [Tooltip("On: show them. Off: hide them.")]
        public FsmBool show;

        public override void Reset()
        {
            gameObject = null;
            show = false;
        }

        public override void OnEnter()
        {
            var go = Fsm.GetOwnerDefaultTarget(gameObject);
            if (go != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.enabled = show.Value;
            Finish();
        }
    }
}
