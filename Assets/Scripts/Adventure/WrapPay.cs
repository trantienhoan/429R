using System;
using System.Collections.Generic;
using Game.Bonus;
using Game.Inventory;
using Game.Saving;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The one way a reward's Wraps get into the pocket (user, 2026-12-24, docs/429-Room-Rewards.md): the rooms (Room Reward)
    /// and the small prize instead of a bonus round (Bonus Offer).
    /// - Once a run for each key ("room.storage", "bonus.tower"). The Wraps and the claim go into the same save: no save is
    ///   written between them.
    /// - Nothing went in: the claim is open again and the reward is owed (Adventure Run keeps it with the slot and the run). It's
    ///   paid as soon as it can be, also after a reload. Only a part went in: only the rest is owed.
    /// - A save that couldn't be written is tried again by the Save Manager; the Wraps are never added twice for it.
    /// - Never in Practice or Free Play, with no slot or run, or after a game over (until the new run is there).
    /// Every payout is one line in the log: what was asked for, what went in, and the balance before and after.
    /// </summary>
    public static class WrapPay
    {
        public enum Status
        {
            /// <summary>All of it is in the pocket.</summary>
            Paid,
            /// <summary>A part of it is; the rest is owed.</summary>
            Part,
            /// <summary>None of it is; all of it is owed.</summary>
            Owed,
            AlreadyPaid,
            /// <summary>Nothing to pay.</summary>
            Nothing,
            /// <summary>Not now (Practice, no slot, game over): nothing changed.</summary>
            Refused,
        }

        /// <summary>What really happened.</summary>
        public readonly struct Receipt
        {
            public readonly Status Status;
            public readonly string Key, From, Source;
            /// <summary>All of the reward, what was asked for now, and what went in.</summary>
            public readonly int All, Asked, Credited;
            public readonly int Before, After;
            /// <summary>The first Wraps of this reward (a rest paid later isn't).</summary>
            public readonly bool First;
            public readonly int Slot;
            public readonly string Run;

            public Receipt(Status status, string key, string from, string source, int all, int asked, int credited, int before, int after)
            {
                Status = status;
                Key = key;
                From = from;
                Source = source;
                All = all;
                Asked = asked;
                Credited = credited;
                Before = before;
                After = after;
                First = credited > 0 && asked == all;
                Slot = SaveManager.CurrentSlot;
                Run = AdventureRun.Id;
            }

            /// <summary>The same slot and the same run are still being played.</summary>
            public bool Current => Slot == SaveManager.CurrentSlot && Run == AdventureRun.Id;
        }

        /// <summary>Wraps went into the pocket (and into the save): the receipt and the chest.</summary>
        public static event Action<Receipt> Credited;

        /// <summary>The last one asked for, for tests.</summary>
        public static Receipt Last { get; private set; }

        // Being paid right now (whoever listens to the pocket may ask again).
        private static readonly HashSet<string> busy = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Credited = null;
            Last = default;
            busy.Clear();
        }

        /// <summary>Already in the pocket, or owed: not promised again.</summary>
        public static bool Taken(string key) => AdventureRun.IsSettled(key) || AdventureRun.Owed(key, out _) > 0;

        /// <summary>Pays a reward. From: what won it (a variant, an offer). Source: what said so, for the log.</summary>
        public static Receipt Pay(string key, int amount, string from, string source)
        {
            if (string.IsNullOrEmpty(key) || amount <= 0) return Last = new Receipt(Status.Nothing, key, from, source, amount, amount, 0, 0, 0);
            if (Practice.On || Practice.HoldsSaves || FreePlay.On) return Refuse("practice");
            if (!SaveManager.IsLoaded || !SaveManager.IsValidSlot(SaveManager.CurrentSlot) || string.IsNullOrEmpty(AdventureRun.Id)) return Refuse("no save slot or run");
            // (A pillow still in the air when the player died: the run is over, and the claim would be the next one's.)
            if (Checkpoints.IsGameOver) return Refuse("the game is over");
            if (AdventureRun.IsSettled(key)) return Last = new Receipt(Status.AlreadyPaid, key, from, source, amount, amount, 0, Balance(), Balance());

            string mine = $"{SaveManager.CurrentSlot}|{AdventureRun.Id}|{key}";
            if (!busy.Add(mine)) return Refuse("it is being paid");
            try { return PayNow(key, amount, from, source); }
            finally { busy.Remove(mine); }

            Receipt Refuse(string why)
            {
                Debug.Log($"[Wraps] {from} | {key} | {source} | asked {amount} | refused: {why}");
                return Last = new Receipt(Status.Refused, key, from, source, amount, amount, 0, Balance(), Balance());
            }
        }

        private static Receipt PayNow(string key, int amount, string from, string source)
        {
            // (Owed already: only what's left of it.)
            int all = amount, asked = amount, owed = AdventureRun.Owed(key, out int wasAll);
            if (owed > 0) (all, asked) = (Mathf.Max(owed, wasAll), owed);

            var inventory = PlayerInventory.Instance;
            var item = AdventureSettings.I != null ? AdventureSettings.I.offers.candy : null;
            string problem = inventory == null ? "no inventory" : item == null ? "no Wrap item in the settings"
                : WrapLoss.Item != item ? "the shop takes another item" : !inventory.CanAdd(item) ? "no room for more" : null;
            int before = Balance(), credited = 0;
            bool saved;
            SaveManager.HoldSaves();
            try
            {
                if (problem == null && AdventureRun.Settle(key))
                {
                    try { credited = inventory.Add(item, asked); }
                    catch (Exception e)
                    {
                        // Somebody listening to the pocket failed: what's in it is what counts.
                        Debug.LogException(e);
                        credited = Mathf.Clamp(inventory.GetCount(item) - before, 0, asked);
                    }
                    if (credited < asked) AdventureRun.Unsettle(key);
                }
                AdventureRun.Owe(key, asked - credited, all);
            }
            finally { saved = SaveManager.LetSavesGo(credited > 0 || owed != asked); }

            var status = credited >= asked ? Status.Paid : credited > 0 ? Status.Part : Status.Owed;
            Last = new Receipt(status, key, from, source, all, asked, credited, before, Balance());
            // (Still owed as it was: said once.)
            if (credited > 0 || owed == 0)
                Debug.Log($"[Wraps] {from} | {key} | {source} | asked {asked} | credited {credited} | balance {before} > {Last.After} | " +
                          $"{status}{(problem != null ? $" ({problem})" : "")}, {(saved ? "saved" : "save waits")} | slot {Last.Slot}, run {Last.Run}");
            if (credited > 0) Tell(Last);
            return Last;
        }

        private static void Tell(Receipt receipt)
        {
            try { Credited?.Invoke(receipt); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Tries again what's still owed (Adventure Flow, every other second; before a run ends).</summary>
        public static void PayOwed(string source)
        {
            if (!AdventureRun.OwesAny) return;
            foreach (string key in AdventureRun.OwedKeys)
            {
                int left = AdventureRun.Owed(key, out int all);
                if (left > 0) Pay(key, all, key, source);
            }
        }

        private static int Balance() => PlayerInventory.Instance != null ? PlayerInventory.Instance.GetCount(WrapLoss.Item) : 0;
    }
}
