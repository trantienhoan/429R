using Game.PlayGround;
using UnityEngine;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Enemies")]
    [Tooltip("A runner pumpkin (Run Away Pumpkin, e.g. Pumpkin_0) turns its face to the player while this state is on, " +
             "however far away they are, and for After Seconds more; then it hides its face again as before. E.g. as " +
             "Pumpkin_0 jumps out of the start pumpkin and its tutorial shows (Tools > 429 Game > Menu > Set Up Runner " +
             "Pumpkin Tutorial).")]
    public class RunnerShowFace : FsmStateAction
    {
        [RequiredField]
        [CheckForComponent(typeof(RunAwayPumpkin))]
        [Tooltip("The runner pumpkin.")]
        public FsmOwnerDefault gameObject;

        [Tooltip("Seconds (game time) it keeps facing the player after the state ends.")]
        public FsmFloat afterSeconds;

        private RunAwayPumpkin pumpkin;

        public override void Reset()
        {
            gameObject = null;
            afterSeconds = 0.6f;
        }

        public override void OnEnter()
        {
            var go = Fsm.GetOwnerDefaultTarget(gameObject);
            pumpkin = go != null ? go.GetComponent<RunAwayPumpkin>() : null;
            if (pumpkin == null)
            {
                Finish();
                return;
            }
            pumpkin.ShowFace(0.1f);
        }

        public override void OnUpdate()
        {
            if (pumpkin != null) pumpkin.ShowFace(0.1f);
        }

        public override void OnExit()
        {
            if (pumpkin != null) pumpkin.ShowFace(afterSeconds.Value);
        }
    }
}
