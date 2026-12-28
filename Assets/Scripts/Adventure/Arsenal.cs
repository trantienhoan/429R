using System;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The Knight's Arsenal, gate 1's third game (plan/game/429-Arsenal-and-Grips.md): open once this save slot has a Bronze or
    /// better in both Archery and the Infinity Hammer, won in a whole round, in any order. This is the one place that says so:
    /// the gate's list asks it (both ways in, the board, the pan, the last game, the other games, the shelf of medals), and so
    /// does the start of a game itself.
    /// The game itself is Field Arsenal Game (Free Game's More, Kind.Arsenal). Without one in the gate's list there is nothing
    /// to open, and gate 1's board is as it was.
    /// </summary>
    public static class Arsenal
    {
        // Their keys in the bests' file (the old Archery, long retired, has another one and doesn't count).
        public const string BowId = "range.bow", HammerId = "range.hammer";
        public const string Title = "KNIGHT'S ARSENAL", Wanted = "Earn Bronze in both games.", Unlocked = "Knight's Arsenal unlocked!";

        public static AdventureSettings.Activity Bow => Find(a => a.id == BowId && a.kind == AdventureSettings.Kind.RangeBow);
        public static AdventureSettings.Activity Hammer => Find(a => a.id == HammerId && a.kind == AdventureSettings.Kind.RangeHammer);

        private static AdventureSettings.Activity Find(Predicate<AdventureSettings.Activity> which) =>
            AdventureSettings.I != null ? Array.Find(AdventureSettings.I.gates.list, a => a != null && a.gate == 1 && which(a)) : null;

        /// <summary>The game is there, switched on and can be played here, and so are the two that open it. Not in the demo.</summary>
        public static bool Installed
        {
            get
            {
                if (!AdventureSettings.On || !WinterRangeSettings.On || Steam.DemoBuild.IsDemo || Bow == null || Hammer == null) return false;
                var game = Find(a => a.kind == AdventureSettings.Kind.Arsenal);
                return game != null && FreeGame.Can(game);
            }
        }

        /// <summary>The best medal this slot has in one of the two: 3 gold, 2 silver, 1 bronze, 0 none (or no slot is played).</summary>
        public static int Medal(AdventureSettings.Activity a) => a != null && Saving.SaveManager.CurrentSlot > 0 ? FreePlayBests.BestMedal(a) : 0;

        /// <summary>It can be played: it's there, and both medals are won.</summary>
        public static bool Open => Installed && Medal(Bow) >= 1 && Medal(Hammer) >= 1;

        /// <summary>It's there and not won yet: the gate's board shows its seal.</summary>
        public static bool Sealed => Installed && !Open;

        /// <summary>Why this game can't start; null for any other game, or when it's open.</summary>
        public static string WhyNot(AdventureSettings.Activity a) =>
            a == null || a.kind != AdventureSettings.Kind.Arsenal || Open ? null : Installed ? "a Bronze in both range games comes first" : "it isn't there";
    }
}
