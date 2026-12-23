using Game.Bonus;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bonus > Practice (docs/429-Special-Stages.md P2): one special stage straight from the start
    /// rooftop, in Play mode, on the practice save; nothing it gives is kept. See Stage Practice.
    /// </summary>
    public static class StagePracticeMenu
    {
        private const string Root = "Tools/429 Game/Bonus/Practice/";
        private const string Use = Root + "Use The Practice Save";

        [MenuItem(Use, false, 0)]
        private static void Toggle()
        {
            bool on = !EditorPrefs.GetBool(StagePractice.UseKey, false);
            EditorPrefs.SetBool(StagePractice.UseKey, on);
            Debug.Log(on
                ? "[Practice] ON: the next Play uses the practice save (its own folder; pick any slot). Your own slots aren't read or written. Turn it off to play your own saves again."
                : "[Practice] OFF: the next Play uses your own saves.");
        }

        [MenuItem(Use, true)]
        private static bool ToggleTick()
        {
            Menu.SetChecked(Use, EditorPrefs.GetBool(StagePractice.UseKey, false));
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem(Root + "1 Totem Tower", false, 20)] private static void Tower() => Go(StagePractice.Stage.TotemTower);
        [MenuItem(Root + "2 Pumpkin Sparring", false, 21)] private static void Sparring() => Go(StagePractice.Stage.Sparring);
        [MenuItem(Root + "3 Whack-a-Pumpkin", false, 22)] private static void Whack() => Go(StagePractice.Stage.Whack);
        [MenuItem(Root + "4 Shooting Slimes", false, 23)] private static void Slimes() => Go(StagePractice.Stage.ShootingSlimes);
        [MenuItem(Root + "5 Snowman Bridge", false, 24)] private static void Bridge() => Go(StagePractice.Stage.SnowmanBridge);
        [MenuItem(Root + "6 Snowball Bowling", false, 25)] private static void Bowling() => Go(StagePractice.Stage.Bowling);
        [MenuItem(Root + "7 Back Road Runner", false, 26)] private static void Runner() => Go(StagePractice.Stage.BackRoad);

        [MenuItem(Root + "Again", false, 40)] private static void Again() { if (StagePractice.Instance != null) StagePractice.Instance.Again(); }
        [MenuItem(Root + "Leave", false, 41)] private static void Leave() { if (StagePractice.Instance != null) StagePractice.Instance.Leave(); }

        [MenuItem(Root + "1 Totem Tower", true)]
        [MenuItem(Root + "2 Pumpkin Sparring", true)]
        [MenuItem(Root + "3 Whack-a-Pumpkin", true)]
        [MenuItem(Root + "4 Shooting Slimes", true)]
        [MenuItem(Root + "5 Snowman Bridge", true)]
        [MenuItem(Root + "6 Snowball Bowling", true)]
        [MenuItem(Root + "7 Back Road Runner", true)]
        [MenuItem(Root + "Again", true)]
        [MenuItem(Root + "Leave", true)]
        private static bool Playing() => EditorApplication.isPlaying;

        private static void Go(StagePractice.Stage stage)
        {
            string why = StagePractice.WhyNot();
            if (why != null) Debug.LogWarning("[Practice] Not now: " + why + ".");
            else StagePractice.Find().Go(stage);
        }
    }
}
