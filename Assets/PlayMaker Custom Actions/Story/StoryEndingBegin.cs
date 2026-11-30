using Game.Story;
using UnityEngine;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Story")]
    [Tooltip("The ending after the final boss (user 2026-11-30): a few seconds later the Fairy comes in front of the " +
             "player, cheers and talks (the CONGRATULATIONS notice), then teleports away leaving the end chest; the " +
             "seed from it, taken, fades to black and starts the next run (sets GAMEOVER). See Story Ending. In " +
             "GAMESTAGES \"wait\"; finishes at once.")]
    public class StoryEndingBegin : FsmStateAction
    {
        [RequiredField]
        [Tooltip("The Fairy (Assets/Prefabs/Player/Fairy.prefab).")]
        public FsmGameObject fairy;

        [RequiredField]
        [Tooltip("The end chest (Assets/Prefabs/Items/Chest/Treasure_Chest_GAMEOVER.prefab); its GAME OVER banner is left out.")]
        public FsmGameObject chest;

        [Tooltip("Where the player starts the next run (GAMESTAGES' Level RE Start Pos).")]
        public FsmVector3 restartAt;

        [Tooltip("Seconds after the boss's death before she comes.")]
        public FsmFloat arriveDelay;

        public override void Reset()
        {
            fairy = null;
            chest = null;
            restartAt = new FsmVector3 { Value = new Vector3(-0.01f, 0f, -10.9f) };
            arriveDelay = 3f;
        }

        public override void OnEnter()
        {
            StoryEnding.Begin(fairy.Value, chest.Value, restartAt.IsNone ? new Vector3(-0.01f, 0f, -10.9f) : restartAt.Value, arriveDelay.Value);
            Finish();
        }
    }
}
