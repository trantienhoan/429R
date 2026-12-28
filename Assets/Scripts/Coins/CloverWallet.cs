using System;
using System.Collections.Generic;
using Game.Saving;
using UnityEngine;

namespace Game.Coins
{
    /// <summary>
    /// The one way Clover Coins are earned and counted (docs/429-All-Gates-and-Runner.md §7). Each game takes a ticket as it
    /// starts, and settles it once at its real end.
    /// - A ticket belongs to the slot it was taken in: it never pays into another slot, or into the same slot begun anew.
    /// - The same ticket pays once, however often it's settled, also after a restart (the receipt is in the file).
    /// - Couldn't be written: nothing is shown as paid. It's Pending, and tried again every few seconds with the same ticket,
    ///   as long as that slot is being played.
    /// - It never asks Practice or touches the campaign's save: the coins have a file of their own (Coin Book).
    /// - A Back Road run's active metres (Knight's Endurance) go with its coins, in the same write. A run too short for coins,
    ///   or with the coins switched off, is written for its metres alone: no coins, and the first win is still to come.
    /// Nothing here spends coins: there is no shop yet.
    /// </summary>
    public static class CloverWallet
    {
        public enum Status
        {
            Paid,
            /// <summary>This ticket was paid before: the same receipt again, no more coins.</summary>
            Already,
            /// <summary>Earned, but not in the file yet.</summary>
            Pending,
            /// <summary>Nothing earned.</summary>
            Nothing,
            /// <summary>Not a ticket for this slot, too old, or the coins are switched off.</summary>
            Refused,
        }

        /// <summary>Who plays and which try it is. Taken at the start, handed back at the end.</summary>
        public readonly struct Ticket
        {
            public readonly string Attempt, Folder, SlotId;
            public readonly int Slot, Number;
            public bool Valid => !string.IsNullOrEmpty(Attempt) && !string.IsNullOrEmpty(SlotId);

            internal Ticket(string attempt, string folder, int slot, string slotId, int number)
            {
                Attempt = attempt;
                Folder = folder;
                Slot = slot;
                SlotId = slotId;
                Number = number;
            }
        }

        public readonly struct Receipt
        {
            public readonly Status Status;
            public readonly CoinClaim Claim;
            public readonly CoinPay Pay;
            /// <summary>What went in: the game's own, the extra, the first win; and what's in it now.</summary>
            public readonly int Match, Extra, First, Balance;
            /// <summary>What the run adds to the Knight's Endurance (Metres 0: nothing). Pending: not in the file yet.</summary>
            public readonly EnduranceStep Road;
            public readonly string Attempt, Why;
            public int Total => Match + Extra + First;
            /// <summary>Written (or waiting) for its metres alone: no coins in it, so whatever shows coins stays quiet.</summary>
            public bool OnlyMetres => Road.Metres > 0 && Total <= 0 && Pay.Total <= 0;

            /// <summary>The same receipt, with what the run really added (it was written later).</summary>
            internal Receipt As(in EnduranceStep road) => new(Status.Paid, Claim, Pay, Match, Extra, First, Balance, Attempt, Why, road);

            internal Receipt(Status status, in CoinClaim claim, in CoinPay pay, int match, int extra, int first, int balance, string attempt, string why, in EnduranceStep road = default)
            {
                Status = status;
                Claim = claim;
                Pay = pay;
                Match = match;
                Extra = extra;
                First = first;
                Balance = balance;
                Attempt = attempt;
                Why = why ?? "";
                Road = road;
            }
        }

        private const float RetryEvery = 4f;

        private static CoinBook book;
        private static int number;
        private static readonly List<(Ticket ticket, CoinClaim claim)> waiting = new();
        private static float nextTry;
        private static bool busy;

        /// <summary>Goes up whenever what's in the book may be another: a payout, another slot, a slot deleted.</summary>
        public static int Turn { get; private set; }

        /// <summary>The balance changed, or another slot's is read.</summary>
        public static event Action Changed;
        /// <summary>A payout that had to wait is in the file now.</summary>
        public static event Action<Receipt> PaidLate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            book = null;
            number = 0;
            waiting.Clear();
            nextTry = 0f;
            busy = false;
            Changed = null;
            PaidLate = null;
        }

        /// <summary>The slot being played's coins, or null (no slot yet).</summary>
        public static CoinBook Book
        {
            get
            {
                string folder = SaveManager.SaveFolder, id = SaveManager.SlotId;
                int slot = SaveManager.CurrentSlot;
                if (!SaveManager.IsLoaded || !SaveManager.IsValidSlot(slot) || string.IsNullOrEmpty(id)) return null;
                if (book == null || book.Slot != slot || book.SlotId != id || book.Folder != folder)
                {
                    book = new CoinBook(folder, slot, id);
                    number = Mathf.Max(number, book.LastNumber);
                    Tell();
                }
                return book;
            }
        }

        public static int Balance => Book?.Balance ?? 0;
        public static bool Has(CoinGame game) => Book != null && Book.HasFirst(game);
        /// <summary>How many payouts wait to be written for the slot being played.</summary>
        public static int Waiting => Book == null ? 0 : waiting.FindAll(w => w.ticket.SlotId == book.SlotId).Count;

        /// <summary>A game starts: its ticket. Attempt: the game's own id for this try (empty: a new one is made).</summary>
        public static Ticket Begin(string attempt = null)
        {
            var now = Book;
            if (now == null) return default;
            // (Locked: how many there were isn't known, so it has no number yet. It gets one as it's paid.)
            bool known = now.Now == CoinBook.State.Ready;
            if (known) number = Mathf.Max(number, now.LastNumber) + 1;
            return new Ticket(string.IsNullOrEmpty(attempt) ? Guid.NewGuid().ToString("N") : attempt, now.Folder, now.Slot, now.SlotId, known ? number : 0);
        }

        /// <summary>The game is really over: works out what it earned and writes it, once.</summary>
        public static Receipt Settle(in Ticket ticket, in CoinClaim claim)
        {
            var set = CoinSettings.I;
            var pay = CoinMath.Work(set, claim);
            if (!Allowed(set, claim, ref pay)) return Not(Status.Refused, ticket, claim, pay, "switched off");
            if (!ticket.Valid) return Not(Status.Refused, ticket, claim, pay, "no ticket");
            // (Whoever listens to the wallet may ask again in the middle of it.)
            if (busy) return Not(Status.Refused, ticket, claim, pay, "being paid");
            var now = Book;
            if (now == null || now.SlotId != ticket.SlotId || now.Slot != ticket.Slot || now.Folder != ticket.Folder)
                return Not(Status.Refused, ticket, claim, pay, "another save slot");
            busy = true;
            try { return SettleIn(now, ticket, claim, pay, set); }
            finally { busy = false; }
        }

        // The switches. The Endurance has its own: with the road's coins off its metres still count, and nothing else is paid.
        private static bool Allowed(CoinSettings set, in CoinClaim claim, ref CoinPay pay)
        {
            if (set != null && set.Pays(claim.game)) return true;
            if (!EnduranceMath.Counts(set, claim)) return false;
            pay = new CoinPay(0, 0, "", "");
            return true;
        }

        private static Receipt SettleIn(CoinBook now, in Ticket ticket, in CoinClaim claim, in CoinPay pay, CoinSettings set)
        {
            if (now.Now == CoinBook.State.Locked)
            {
                now.Read();
                Turn++;
            }
            if (now.Find(ticket.Attempt) is { } old)
                return new Receipt(Status.Already, claim, pay, old.match, old.extra, old.first, now.Balance, ticket.Attempt, "", EnduranceMath.Add(set, old.metresBefore, old.metres));
            if (now.TooOld(ticket.Number)) return Not(Status.Refused, ticket, claim, pay, "too long ago");
            // (Worked out here, from what's in the file now: a payout that waited adds to what was paid meanwhile.)
            long metres = EnduranceMath.Credit(set, claim);
            var road = EnduranceMath.Add(set, now.ActiveMetres, metres, set.Pays(claim.game));
            bool won = pay.Total > 0;
            var whole = road.Coins > 0 ? new CoinPay(pay.Match, pay.Extra + road.Coins, "Endurance", pay.Tip) : pay;
            if (whole.Total <= 0 && metres <= 0) return Not(Status.Nothing, ticket, claim, pay, "");
            int first = !won || now.HasFirst(claim.game) ? 0 : Mathf.Max(0, set.firstWin), before = now.Balance;
            var entry = now.Pay(ticket.Attempt, ticket.Number, claim, whole, first, road, won);
            if (entry == null)
            {
                string attempt = ticket.Attempt;
                if (!waiting.Exists(w => w.ticket.Attempt == attempt)) waiting.Add((ticket, claim));
                nextTry = Time.unscaledTime + RetryEvery;
                Debug.LogWarning($"[Clover Coins] {claim.game}: {whole.Total + first} coins{(metres > 0 ? $" and {metres} m" : "")} wait, slot {now.Slot} couldn't be written ({now.Problem}). Trying again.");
                return new Receipt(Status.Pending, claim, whole, whole.Match, whole.Extra, first, before, ticket.Attempt, now.Problem, road);
            }
            Debug.Log($"[Clover Coins] {claim.game} {claim.mode} | match {entry.match}, extra {entry.extra}, first {entry.first} | balance {before} > {now.Balance} | slot {now.Slot}, try {ticket.Attempt}" +
                      (metres > 0 ? $" | Endurance +{road.Metres} m = {road.After} m, level {road.OldLevel} > {road.Level}" : ""));
            Tell();
            return new Receipt(Status.Paid, claim, whole, entry.match, entry.extra, entry.first, now.Balance, ticket.Attempt, "", road);
        }

        private static Receipt Not(Status status, in Ticket ticket, in CoinClaim claim, in CoinPay pay, string why)
        {
            if (status == Status.Refused) Debug.Log($"[Clover Coins] {claim.game}: not paid ({why}).");
            return new Receipt(status, claim, pay, 0, 0, 0, status == Status.Refused && why == "another save slot" ? 0 : Balance, ticket.Attempt, why);
        }

        /// <summary>Tries again what couldn't be written (Coin Desk calls it all the time). Now: without waiting.</summary>
        public static void Tick(bool now = false)
        {
            if (waiting.Count == 0 || (!now && Time.unscaledTime < nextTry)) return;
            nextTry = Time.unscaledTime + RetryEvery;
            var current = Book;
            if (current == null) return;
            foreach (var (ticket, claim) in waiting.ToArray())
            {
                // (Another slot's waits till that one is played again, this session.)
                if (ticket.SlotId != current.SlotId) continue;
                var receipt = Settle(ticket, claim);
                if (receipt.Status == Status.Pending) return;
                waiting.RemoveAll(w => w.ticket.Attempt == ticket.Attempt);
                if (receipt.Status == Status.Already) Tell();
                if (receipt.Status != Status.Paid) continue;
                try { PaidLate?.Invoke(receipt); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>The slot's files are being deleted: nothing that waited for it may bring them back.</summary>
        public static int Delete(string folder, int slot)
        {
            waiting.RemoveAll(w => w.ticket.Slot == slot && w.ticket.Folder == folder);
            if (book != null && book.Slot == slot && book.Folder == folder) book = null;
            Turn++;
            return CoinBook.Delete(folder, slot);
        }

        private static void Tell()
        {
            Turn++;
            try { Changed?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
