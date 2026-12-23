using System.Collections.Generic;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Game.Saving
{
    /// <summary>
    /// The run's seed pieces as they were when the player reached the checkpoint (user, 2026-12-22: a game over goes back
    /// to the last checkpoint, the seeds are kept). GAMESTAGES' "Game Over" clears its gear bools, and a tree grown from
    /// one piece has a fifth of its health (Seed Tree Health), so going back to the rooftop without them would be a far
    /// harder fight than the one just lost. Checkpoints keeps them (Keep) as a checkpoint is reached and gives them back
    /// (Restore) after a game over. Pieces found after the checkpoint are not in it: that room is played again.
    /// With the shorter Adventure on (Adventure Settings, 2026-12-23) they're in the save file too (Adventure Run), so a slot
    /// started again at the rooftop grows the same tree; a save from before that had every room's piece up to its checkpoint.
    /// Off: a slot started again later goes on without them, as before.
    /// The Seed Power the player had at the checkpoint is kept and saved with them (user, 2026-12-24); Seed Power takes it
    /// back by itself as a slot goes on (Resumed), never after a game over.
    /// </summary>
    public static class RunSeedPieces
    {
        // The seeds taken in the rooms (Seeds Into Soil's Pieces on the rooftop).
        private static readonly string[] Bools = { "Bracer_Gear", "Shield_Gear", "Head_Gear", "Chest_Gear", "Boots_Gear" };
        // The Seed itself, eaten at a gate and not planted yet (Adventure Settings on).
        private const string TheSeed = "The_Seed";
        // The room pieces a main run has at each checkpoint.
        private static readonly string[] MainRun = { "CP Bedroom", "CP 2.5 - BR", "CP LivingRoom", "CP Scale LR", "CP Rooftop" };

        private static readonly List<string> taken = new();
        private static int gatePieces;
        private static int bonusPieces;

        /// <summary>How many room pieces are kept (for tests).</summary>
        public static int Kept => taken.Count;

        /// <summary>The Seed Power at the checkpoint (Seed Power's Pieces: all picked up, spent ones too).</summary>
        public static int Power { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Forget();

        /// <summary>A checkpoint is reached: the pieces the player has now.</summary>
        public static void Keep()
        {
            Forget();
            foreach (var name in Bools)
                if (GameStages.GetBool(name)) taken.Add(name);
            if (Game.Adventure.AdventureSettings.On && GameStages.GetBool(TheSeed)) taken.Add(TheSeed);
            gatePieces = SeedsIntoSoil.GatePieces;
            bonusPieces = SeedsIntoSoil.BonusPieces;
            Power = Game.Combat.SeedPower.Pieces;
        }

        /// <summary>Back at the checkpoint after a game over (once GAMESTAGES has cleared them): the same pieces again.</summary>
        public static void Restore()
        {
            foreach (var name in taken) GameStages.SetBool(name, true);
            SeedsIntoSoil.SetPieces(gatePieces, bonusPieces);
        }

        /// <summary>Into the save (Adventure Run).</summary>
        public static void Write(Game.Adventure.AdventureRun.Saved save)
        {
            save.pieces.Clear();
            save.pieces.AddRange(taken);
            save.gatePieces = gatePieces;
            save.bonusPieces = bonusPieces;
            save.seedPower = Power;
        }

        /// <summary>
        /// From the save; the next Restore gives them. Old Checkpoint: a save from before they were kept, at this checkpoint
        /// (null: they were kept): the pieces of the rooms before it.
        /// </summary>
        public static void Read(Game.Adventure.AdventureRun.Saved save, string oldCheckpoint)
        {
            Forget();
            if (oldCheckpoint != null)
            {
                int at = System.Array.IndexOf(MainRun, oldCheckpoint);
                for (int i = 0; i <= at; i++) taken.Add(Bools[i]);
                return;
            }
            taken.AddRange(save.pieces);
            gatePieces = save.gatePieces;
            bonusPieces = save.bonusPieces;
            // (0 in a save from before it was kept.)
            Power = Mathf.Max(0, save.seedPower);
        }

        /// <summary>A game over that goes back to a checkpoint: the pieces stay, the Seed Power doesn't.</summary>
        public static void LosePower() => Power = 0;

        /// <summary>A new run: none.</summary>
        public static void Forget()
        {
            taken.Clear();
            gatePieces = 0;
            bonusPieces = 0;
            Power = 0;
        }
    }
}
