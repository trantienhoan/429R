using Game.Story;
using UnityEngine;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Story")]
    [Tooltip("The green light path (user 2026-11-27). To Exit Zone (a room's way on, the state right after the seed piece " +
             "is taken): a glowing green path from the player's feet to a teleport zone at Exit Position; standing in it, " +
             "everything goes dark but the path, a poof, a teleport tube runs round them and they are moved to Centre; " +
             "then Finish Event (empty: FINISHED) and the room goes and the next one comes as before. With Finish When " +
             "Once It Shows (user 2026-11-28: the purple hole cleans up as the path shows, and the next room is ready " +
             "when the player is teleported back) it finishes as soon as the path shows and the path keeps going by " +
             "itself: Story Green Path Wait states then wait for the player to be out of the room (before the room goes) " +
             "and for the teleport (once the next room is ready). Lead To Target (the start of the game): the path leads " +
             "from their feet up to Target (the Fairy) until the state ends; it never finishes by itself. Off the path for " +
             "a while, it draws again from their feet. Settings and looks: Resources/Green Path Settings (Tools > 429 " +
             "Game > Story > Set Up Green Path).")]
    public class StoryGreenPath : FsmStateAction
    {
        public enum Mode
        {
            ToExitZone,
            LeadToTarget,
        }

        public enum FinishWhen
        {
            [Tooltip("After the teleport (the room changes after it).")]
            AfterTheTeleport,
            [Tooltip("As soon as the path shows: the game goes on while the player walks (Story Green Path Wait).")]
            OnceItShows,
        }

        [Tooltip("To Exit Zone: a path to the teleport zone, which moves the player to Centre. Lead To Target: a path up to " +
                 "Target, no zone.")]
        public Mode mode;

        [Tooltip("To Exit Zone: where the zone is, in the world (the rooms sit at the world's middle). It moves to the " +
                 "nearest walkable floor within the settings' Exit Snap, so furniture never hides it.")]
        public FsmVector3 exitPosition;

        [Tooltip("Optional: an object to go to instead of Exit Position (Lead To Target: who to lead to, e.g. Fairy_Pos).")]
        public FsmGameObject target;

        [Tooltip("To Exit Zone: where the zone sends the player (the room's middle, on its floor).")]
        public FsmVector3 centre;

        [Tooltip("To Exit Zone: sent once the player stands in the middle, or with Once It Shows once the path shows " +
                 "(empty: FINISHED).")]
        public FsmEvent finishEvent;

        [Tooltip("To Exit Zone: finish after the teleport (as before), or Once It Shows: the room changes while the player " +
                 "walks; Story Green Path Wait states wait for them to be out and for the teleport.")]
        public FinishWhen finishWhen;

        [Tooltip("To Exit Zone, optional: the way out through the doorway (e.g. (1,0,0) for a door in an east wall). None: " +
                 "the world axis nearest the exit's way from Centre (an end wall).")]
        public FsmVector3 outward;

        private GreenPathRun run;

        public override void Reset()
        {
            mode = Mode.ToExitZone;
            exitPosition = new FsmVector3 { Value = new Vector3(3f, 0f, 0f) };
            target = null;
            centre = new FsmVector3 { Value = Vector3.zero };
            finishEvent = null;
            finishWhen = FinishWhen.AfterTheTeleport;
            outward = new FsmVector3 { UseVariable = true };
        }

        public override void OnEnter()
        {
            var to = target != null && target.Value != null ? target.Value.transform : null;
            var spot = to != null ? to.position : exitPosition.IsNone ? Vector3.zero : exitPosition.Value;
            var middle = centre.IsNone ? Vector3.zero : centre.Value;
            var way = outward == null || outward.IsNone ? Vector3.zero : outward.Value;
            run = GreenPathRun.Begin(mode == Mode.LeadToTarget ? GreenPathRun.Kind.Lead : GreenPathRun.Kind.ExitZone, spot, middle, to, way);
        }

        public override void OnUpdate()
        {
            if (run == null || mode == Mode.LeadToTarget) return;
            if (finishWhen == FinishWhen.OnceItShows && !run.Done)
            {
                // Shown with its hallway: it goes on by itself from here (without one it keeps the old way). Cleaning the room
                // first (user 2026-11-29: "just clean the room 1st"): it goes on at once, so the clean-up's purple hole comes
                // while the path waits for it (Green Path Settings, Clean First).
                if (!GreenPathSettings.Instance.CleanFirst && (run.Path == null || run.Hallway == null)) return;
                run.Release();
            }
            else if (!run.Done) return;
            run = null;
            if (finishEvent != null) Fsm.Event(finishEvent);
            else Finish();
        }

        public override void OnExit()
        {
            if (run == null) return;
            run.Stop();
            run = null;
        }
    }
}
