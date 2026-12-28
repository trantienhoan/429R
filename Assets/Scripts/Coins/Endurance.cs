using System;
using System.Collections.Generic;
using Game.Saving;
using UnityEngine;

namespace Game.Coins
{
    /// <summary>What one run adds to a save slot's lifetime of active metres.</summary>
    public readonly struct EnduranceStep
    {
        /// <summary>Metres credited, and the lifetime before and after them.</summary>
        public readonly long Metres, Before, After;
        public readonly int OldLevel, Level;
        /// <summary>Clover Coins for full kilometres past the last level (only with their own switch on).</summary>
        public readonly int Coins;
        public int Gained => Level - OldLevel;

        public EnduranceStep(long metres, long before, long after, int oldLevel, int level, int coins)
        {
            Metres = metres;
            Before = before;
            After = after;
            OldLevel = oldLevel;
            Level = level;
            Coins = coins;
        }
    }

    /// <summary>
    /// The numbers of the Knight's Endurance (plan/game/429-Knight-Endurance.md, 2026-12-27): every 1,000 active metres on the
    /// Back Road, all runs together, are one level, and each level is one percent of the normal walking speed. 25 levels at
    /// most. No state, no scene: the same claim always gives the same.
    /// </summary>
    public static class EnduranceMath
    {
        /// <summary>
        /// The metres of this run that count: only a run by itself on the Back Road that was really finished (caught, or Finish
        /// the Run), and of it only the parts the player played, as for its coins. 0: none.
        /// </summary>
        public static long Credit(CoinSettings set, in CoinClaim c) => Counts(set, c) ? Math.Min(Math.Max(0, c.count), Math.Max(0, c.earned)) : 0;

        /// <summary>Whether it's such a run at all, also one nobody steered in (0 metres).</summary>
        public static bool Counts(CoinSettings set, in CoinClaim c) =>
            set != null && set.endurance.on && c.game == CoinGame.Road && c.solo && !c.simulated && c.finished && c.mode is CoinClaim.Caught or CoinClaim.Stopped;

        public static EnduranceStep Add(CoinSettings set, long before, long metres, bool coins = false)
        {
            before = Math.Max(0, before);
            metres = Math.Max(0, metres);
            long after = before + Math.Min(metres, long.MaxValue - before);
            int pays = 0;
            if (coins && set.endurance.coinsPastTheTop)
                pays = (int)Math.Min(CoinBook.MostCoins, (Past(set, after) - Past(set, before)) * Math.Max(0, set.endurance.coinsEach));
            return new EnduranceStep(after - before, before, after, Level(set, before), Level(set, after), pays);
        }

        public static int Level(CoinSettings set, long metres) => (int)Math.Min(Most(set), Math.Max(0, metres) / Each(set));

        /// <summary>Metres into the next level.</summary>
        public static int Progress(CoinSettings set, long metres) => (int)(Math.Max(0, metres) % Each(set));

        /// <summary>The share of the normal walking speed that many levels add (0.07 = 7%).</summary>
        public static float Speed(CoinSettings set, int level) => Mathf.Clamp(level, 0, Most(set)) * Mathf.Max(0f, set.endurance.speedEach);

        public static int Each(CoinSettings set) => Mathf.Max(1, set.endurance.metresEach);
        public static int Most(CoinSettings set) => Mathf.Max(0, set.endurance.levels);

        // Full kilometres after the one that filled the last level.
        private static long Past(CoinSettings set, long metres) => Math.Max(0, metres - (long)Most(set) * Each(set)) / Each(set);
    }

    /// <summary>
    /// The Knight's Endurance of the save slot being played, to read only: the metres are in its Coin Book and come there only
    /// through the Clover Wallet, so nothing here is ever ahead of the file. Player Level adds Now to the walking speed.
    /// It rests (Rests) wherever the walk isn't the Adventure's own: on the Back Road itself, so its scores stay fair, in the
    /// gates' games, practice, Dreamland and every scored or stat-less round.
    /// </summary>
    public static class Endurance
    {
        private static readonly HashSet<UnityEngine.Object> holders = new();
        // Whose metres these are, and which reading of them: asked every frame, so without touching the file or making garbage.
        private static string profile, slotId;
        private static int slot, turn = -1;
        private static long metres;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            holders.Clear();
            Forget();
        }

        private static void Forget()
        {
            profile = slotId = null;
            slot = 0;
            turn = -1;
            metres = 0;
        }

        /// <summary>The slot's lifetime of active metres, as its file has them (0: no slot).</summary>
        public static long Metres
        {
            get
            {
                if (!SaveManager.IsLoaded || string.IsNullOrEmpty(SaveManager.SlotId))
                {
                    if (turn >= 0) Forget();
                    return 0;
                }
                if (turn == CloverWallet.Turn && slot == SaveManager.CurrentSlot && slotId == SaveManager.SlotId && profile == SaveManager.Profile) return metres;
                metres = 0;   // (never the slot before's, whatever happens now)
                var book = CloverWallet.Book;
                metres = book != null ? book.ActiveMetres : 0;
                (profile, slotId, slot, turn) = (SaveManager.Profile, SaveManager.SlotId, SaveManager.CurrentSlot, CloverWallet.Turn);
                return metres;
            }
        }

        public static bool On => CoinSettings.I != null && CoinSettings.I.endurance.on;
        public static int Level => On ? EnduranceMath.Level(CoinSettings.I, Metres) : 0;

        /// <summary>What it's worth in the Adventure: this share of the normal walking speed on top (0.07 = 7%).</summary>
        public static float Speed => On ? EnduranceMath.Speed(CoinSettings.I, EnduranceMath.Level(CoinSettings.I, Metres)) : 0f;

        /// <summary>What it adds right now: 0 while it rests.</summary>
        public static float Now => Rests ? 0f : Speed;

        /// <summary>The walk isn't the Adventure's own now, so everyone walks at the same pace.</summary>
        public static bool Rests
        {
            get
            {
                foreach (var by in holders)
                    if (by != null) return true;
                return Bonus.Practice.On || Leveling.PlayerLevel.InSpecialStage || Adventure.FreePlay.On || Dreamland.DreamSession.IsAway ||
                       Bonus.BonusRound.Running != null || Bonus.WhackRound.Running != null || Bonus.SparringRound.Running != null ||
                       FaceWorkshop.FaceBout.Running != null || Gates.GateRun.Current != null || Gates.BoxingGate.Running != null;
            }
        }

        /// <summary>It rests till this one lets go (the Back Road, from its opening till the player is back). At once.</summary>
        public static void Hold(UnityEngine.Object by)
        {
            holders.RemoveWhere(h => h == null);
            if (by != null && holders.Add(by)) Leveling.PlayerLevel.EnduranceChanged();
        }

        public static void LetGo(UnityEngine.Object by)
        {
            if (holders.Remove(by)) Leveling.PlayerLevel.EnduranceChanged();
        }
    }
}
