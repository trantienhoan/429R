using Game.Enemies;
using Game.Saving;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The Knight goes on after the win (plan/game/429-Knight-Protects-the-Green.md, 6): how hard the next run is, by the slot's
    /// own wins (Boss Win Power counts them; nothing here counts anything). 0: the run as it is for everyone. 1 to 3 (Defence
    /// I to III): one or two protection rooms in their changed form, and the final boss with one move more.
    /// The Fairy is free at every level, 0 too. The newest level is the one that's on, until the player picks a lower leaf on
    /// her card. A run keeps the level it set out with: over a quit, a checkpoint and a game over back to one.
    /// </summary>
    public static class GreenChallenge
    {
        public const int Highest = 3;
        /// <summary>The first return's own room was seen (a save unlock).</summary>
        public const string Met = "Story_Defence_Met";

        public static readonly string[] Names = { "Calm", "Defence I", "Defence II", "Defence III" };

        public static bool On => ProtectSettings.ChallengeOn;
        /// <summary>The highest level this slot has.</summary>
        public static int Most => On ? Mathf.Clamp(BossWinPower.Wins, 0, Highest) : 0;
        /// <summary>The level the next run sets out with.</summary>
        public static int Next => AdventureRun.WantedChallenge(Most);
        /// <summary>This run's level (0 as well for a run that set out before there were any).</summary>
        public static int Now => !On ? 0 : AdventureRun.Challenge >= 0 ? Mathf.Min(AdventureRun.Challenge, Highest) : AdventureRun.Route == "" ? Next : 0;
        /// <summary>How many rooms of this run come in their changed form, at most.</summary>
        public static int Rooms => Now <= 0 ? 0 : DefenceNow.RoomsOn ? DefenceNow.ScheduledRooms : Now == 1 ? 1 : 2;
        /// <summary>
        /// The final boss goes by the levels. Not: by Boss Win Power's old way (bigger, healthier, harder, more bugs with every
        /// win), as with the switch off and for a run that set out before there were levels.
        /// </summary>
        public static bool BossRules => ProtectSettings.BossOn && On && (AdventureRun.Challenge >= 0 || AdventureRun.Route == "");

        /// <summary>The first run after the first win: its Storage is Under The Crates with the sliding box, once.</summary>
        public static bool FirstReturn => Now == 1 && BossWinPower.Wins == 1 && !Unlocks.Has(Met);

        /// <summary>The leaf on the Fairy's card.</summary>
        public static void Choose(int level) => AdventureRun.WantChallenge(Mathf.Clamp(level, 0, Most), Most);

        /// <summary>
        /// This room comes in its changed form: a protection room, and the run still has one to give (or gave it to this room
        /// already). The same before a hat is lifted, after it, and after a quit.
        /// </summary>
        public static bool Defends(AdventureSettings.Variant v)
        {
            if (v == null || Now <= 0 || !ProtectSettings.Is(v.kind) || !ProtectSettings.RoomsOn) return false;
            // (By the table each level has its own rooms; without it, the first ones the run comes to.)
            return AdventureRun.Defends(v.room) || (DefenceNow.RoomsOn ? DefenceNow.Scheduled(v.room) : AdventureRun.DefenceRooms < Rooms);
        }

        /// <summary>The room starts: what it is stays with the run.</summary>
        public static void Enter(AdventureSettings.Variant v)
        {
            if (!Defends(v)) return;
            AdventureRun.SetDefends(v.room);
            // (Entered is seen, also when they fall in it.)
            if (!Unlocks.Has(Met)) Unlocks.Add(Met);
        }
    }
}
