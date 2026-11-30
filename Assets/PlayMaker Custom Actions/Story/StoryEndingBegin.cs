using Game.Story;
using UnityEngine;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Story")]
    [Tooltip("The ending after the final boss (user 2026-11-30): a few seconds later a spiral of green dust comes in " +
             "front of the player and the Fairy pops out of it, congratulates them, says \"We will meet again very " +
             "soooooooon\" (her recording) and teleports away; then the end chest drops where she was. Opened, it gives the " +
             "seed (taken: its green smoke) and its own Thank You For Playing (banner, song, CONGRATULATIONS notice); as " +
             "the banner flies up the view fades to black and the next run starts. See Story Ending and Story Ending " +
             "Settings. In GAMESTAGES \"wait\"; finishes at once.")]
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
