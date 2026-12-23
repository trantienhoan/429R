using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The secret early win (user, 2026-12-22): a laughing pumpkin left alone long enough grows into the real
    /// pumpkin_boss_Z, in a room or at gate 1, and beating it there wins the game: the Fairy's ending, the end chest and
    /// the Boss Seed. That jump is kept on purpose; this card tells the player so it reads as a secret and not a bug. It
    /// flies out like the unlock cards (no pause, a hit breaks it). The words are in Story Ending Settings.
    /// Pumpkin Boss Brain calls it as the boss bursts, just before it sends GAMESTAGES the Win.
    /// </summary>
    public static class EarlyWin
    {
        // GAMESTAGES' own boss fight, and the ending it is already in (a second boss dying then is no news).
        private static readonly string[] NotEarly = { "clean it", "BOSS", "wait", "Thank For Playing" };

        /// <summary>Whether a boss beaten in this GAMESTAGES state is an early win.</summary>
        public static bool IsEarly(string state) =>
            !string.IsNullOrEmpty(state) && System.Array.IndexOf(NotEarly, state) < 0;

        /// <summary>A boss whose death wins the game is gone, in this GAMESTAGES state: shows the card if that's early.</summary>
        public static void Tell(string state)
        {
            if (!IsEarly(state)) return;
            var settings = StoryEndingSettings.Instance;
            if (string.IsNullOrEmpty(settings.earlyWinTitle) && string.IsNullOrEmpty(settings.earlyWinText)) return;
            var notice = Object.FindAnyObjectByType<Game.Leveling.LevelUpNotice>();
            if (notice == null) return;
            notice.ShowTitleCard(settings.earlyWinTitle, settings.earlyWinText, settings.earlyWinSeconds);
            Debug.Log($"[Early Win] The Pumpkin King was beaten early, in \"{state}\".");
        }
    }
}
