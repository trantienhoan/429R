using Game.Story;

namespace HutongGames.PlayMaker.Actions
{
    [ActionCategory("Story")]
    [Tooltip("Remembers a story step in the save slot for good (a save unlock): Met The Fairy (Story_Met_Fairy) or Beat " +
             "The Boss (Story_Boss_Beaten, in GAMESTAGES \"Thank For Playing\"; it also counts a win, Boss_Win_N, and the " +
             "next Pumpkin boss is stronger: Boss Win Power). The start rooftop goes by them (Story Start).")]
    public class StoryRemember : FsmStateAction
    {
        public enum What
        {
            MetTheFairy,
            BeatTheBoss,
        }

        [Tooltip("What to remember.")]
        public What what;

        public override void Reset()
        {
            what = What.BeatTheBoss;
        }

        public override void OnEnter()
        {
            // A boss win is counted too (before Story_Boss_Beaten, which counts as the first win in older saves): the next
            // Pumpkin boss is stronger (Boss Win Power).
            if (what == What.BeatTheBoss) Game.Enemies.BossWinPower.AddWin();
            StoryStart.Remember(what == What.BeatTheBoss ? StoryStart.BossBeaten : StoryStart.MetFairy);
            Finish();
        }
    }
}
