using Game.Story;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Story")]
    [Tooltip("Waits for the green light path let go by a Story Green Path (Finish When: Once It Shows; user 2026-11-28: " +
             "\"when ever the path is show up, the purple hole should come and clean everything ... when player reach to " +
             "teleport point and get teleported back to the room, the new room should already be ready\"). " +
             "Player Is Out: until the player is out on the hallway past every room's walls, so the old room can go and " +
             "the next come behind them (put it before the room's GO). " +
             "Teleported: tells the path the next room is ready (its zone works from now on) and waits until the player " +
             "has been teleported into it (put it right before the next room's first state that needs the player). " +
             "With no path going (a checkpoint, the old way), it finishes at once.")]
    public class StoryGreenPathWait : FsmStateAction
    {
        public enum Until
        {
            PlayerIsOut,
            Teleported,
        }

        [Tooltip("Player Is Out: before the old room goes. Teleported: once the next room is ready.")]
        public Until until;

        [Tooltip("Sent when the wait is over (empty: FINISHED).")]
        public FsmEvent finishEvent;

        private GreenPathRun run;
        private bool waiting;

        public override void Reset()
        {
            until = Until.PlayerIsOut;
            finishEvent = null;
        }

        public override void OnEnter()
        {
            run = GreenPathRun.Current;
            if (run == null || run.Done || !run.Released)
            {
                Done();
                return;
            }
            waiting = true;
            if (until == Until.Teleported) run.RoomReady = true;
            Check();
        }

        public override void OnUpdate() => Check();

        public override void OnExit() => waiting = false;

        private void Check()
        {
            if (!waiting) return;
            // Over: the teleport is done, or the run was stopped (gone, or no longer the one going), or the player is out.
            if (run == null || run.Done || GreenPathRun.Current != run || (until == Until.PlayerIsOut && run.PlayerOut)) Done();
        }

        private void Done()
        {
            waiting = false;
            run = null;
            if (finishEvent != null) Fsm.Event(finishEvent);
            else Finish();
        }
    }
}
