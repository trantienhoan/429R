using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Game.Coins
{
    /// <summary>
    /// One save slot's Clover Coins in a file of its own, slot1.coins.json next to slot1.json: the balance, the first wins, the
    /// last receipts, and the lifetime of active metres on the Back Road (Knight's Endurance). Free Play holds the campaign's
    /// save back and compares it, so the coins never go through that.
    /// - One write holds all of it: the balance, the first win, the metres and the receipt. It goes to a temporary file, is read back, and
    ///   only then takes the old one's place; a second copy (.bak) is made after it. The newest copy that is whole counts.
    /// - It says whose it is (the slot's own id, Save Manager's Slot Id). A slot deleted and begun again has another id, so it
    ///   never gets the old one's coins: that file is set aside (.old).
    /// - Every copy damaged: they are kept as .damaged, the player is told, and it begins again at 0. A file that can't be
    ///   opened just now isn't damaged: nothing is written over it, and it's tried again.
    /// </summary>
    public sealed class CoinBook
    {
        /// <summary>1: coins. 2 (2026-12-27): the active metres too; a file of 1 is read as one with 0 of them.</summary>
        public const int Version = 2;
        /// <summary>Receipts kept. Older tickets than the oldest one that went are refused.</summary>
        public const int MostReceipts = 64;
        public const int MostCoins = 9_999_999;

        public enum State
        {
            /// <summary>Read (or there was none yet: 0).</summary>
            Ready,
            /// <summary>There, but it can't be opened now, or it's from a newer game: nothing is written over it.</summary>
            Locked,
        }

        [Serializable]
        public class Entry
        {
            public string attempt;
            public int number;
            public string game, mode;
            public int match, extra, first, after;
            // Knight's Endurance: the metres this run added, the lifetime before and after, and the levels they made.
            public long metres, metresBefore, metresAfter;
            public int levels;
            public string at;
            public int Total => match + extra + first;
        }

        [Serializable]
        private class Data
        {
            public string check = "";
            public int version = Version;
            public string slotId = "";
            // Goes up with every write: the newest whole copy counts.
            public int revision;
            public int balance;
            public int earned;
            // Active metres on the Back Road, ever (the receipts go after a while, this doesn't).
            public long activeMetres;
            // The numbers of tickets: the highest one paid, and the highest one whose receipt went.
            public int last;
            public int floor;
            public List<string> firsts = new();
            public List<Entry> receipts = new();
        }

        public string Folder { get; }
        public int Slot { get; }
        public string SlotId { get; }
        public State Now { get; private set; }
        /// <summary>Every copy was damaged, so it began again (the player is told once).</summary>
        public bool WasDamaged { get; private set; }
        /// <summary>The newest copy was damaged and another one took its place.</summary>
        public bool WasRepaired { get; private set; }
        /// <summary>Why it's Locked, or why the last write failed.</summary>
        public string Problem { get; private set; } = "";

        public int Balance => data.balance;
        public int Earned => data.earned;
        /// <summary>The lifetime of active metres on the Back Road.</summary>
        public long ActiveMetres => data.activeMetres;
        public int Revision => data.revision;
        public int LastNumber => data.last;
        public IReadOnlyList<Entry> Receipts => data.receipts;

        /// <summary>For tests: called before each write (throw: the disk is full).</summary>
        public static Action<string> BeforeWrite;

        private Data data = new();

        public static string FileName(int slot) => $"slot{slot}.coins.json";
        private static readonly string[] Copies = { "", ".bak", ".tmp" };
        private static readonly string[] All = { "", ".bak", ".tmp", ".damaged", ".old" };
        private string FilePath => Path.Combine(Folder, FileName(Slot));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => BeforeWrite = null;

        public CoinBook(string folder, int slot, string slotId)
        {
            Folder = folder;
            Slot = slot;
            SlotId = slotId ?? "";
            Read();
        }

        public bool HasFirst(CoinGame game) => data.firsts.Contains(game.ToString());

        public Entry Find(string attempt) => string.IsNullOrEmpty(attempt) ? null : data.receipts.Find(r => r.attempt == attempt);

        /// <summary>This number's receipt has gone already: too long ago to know whether it was paid.</summary>
        public bool TooOld(int number) => number > 0 && number <= data.floor;

        // ------------------------------------------------------------------------------------------------ reading

        /// <summary>Reads the newest whole copy. Also tried again while it's Locked.</summary>
        public void Read()
        {
            Now = State.Ready;
            Problem = "";
            data = new Data { slotId = SlotId };
            Data best = null;
            bool damaged = false, other = false, main = false, noCopy = false;
            int bestAt = -1;
            for (int i = 0; i < Copies.Length; i++)
            {
                string path = FilePath + Copies[i];
                if (!File.Exists(path)) continue;
                string text;
                try { text = File.ReadAllText(path); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    // (Another program has it, the cloud is writing it: not damaged. The temporary one never counts so much.)
                    if (i == 2) continue;
                    if (i == 1) noCopy = true;
                    else Now = State.Locked;
                    Problem = e.Message;
                    continue;
                }
                var read = Parse(text);
                // (A temporary file may be half written: that's what it's for.)
                if (read == null)
                {
                    damaged |= i != 2;
                    continue;
                }
                if (read.slotId != SlotId)
                {
                    other = true;
                    continue;
                }
                if (read.version > Version)
                {
                    Now = State.Locked;
                    Problem = "it's from a newer version of the game";
                }
                main |= i == 0;
                if (best == null || read.revision > best.revision) (best, bestAt) = (read, i);
            }
            // (The second copy is never newer than a whole first one: then it doesn't matter that it can't be opened.)
            if (noCopy && !main) Now = State.Locked;
            if (best != null)
            {
                data = best;
                WasRepaired |= bestAt != 0;
                if (bestAt != 0) Debug.LogWarning($"[Clover Coins] Slot {Slot}: read from its copy ({FileName(Slot)}{Copies[bestAt]}), {data.balance} coins.");
                if (bestAt == 2 && Now == State.Ready) Finish();
                return;
            }
            if (Now == State.Locked) return;
            try
            {
                if (damaged)
                {
                    WasDamaged = true;
                    if (File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".damaged", true);
                    else File.Copy(FilePath + ".bak", FilePath + ".damaged", true);
                    Debug.LogError($"[Clover Coins] Slot {Slot}: its coins couldn't be read, and no copy is whole. Kept as {FileName(Slot)}.damaged; it begins again at 0.");
                }
                else if (other)
                {
                    SetAside();
                    Debug.LogWarning($"[Clover Coins] Slot {Slot}: the coins there belong to a save that was deleted. Set aside as {FileName(Slot)}.old.");
                }
            }
            catch (Exception e)
            {
                // Can't even be copied: nothing may be written over it.
                Now = State.Locked;
                Problem = e.Message;
            }
        }

        // Cut off just before the swap: only the temporary file has the last payout. It takes its place now, before the next
        // write goes over it.
        private void Finish()
        {
            try
            {
                if (File.Exists(FilePath)) File.Replace(FilePath + ".tmp", FilePath, null);
                else File.Move(FilePath + ".tmp", FilePath);
            }
            catch (Exception e)
            {
                Now = State.Locked;
                Problem = e.Message;
            }
        }

        private void SetAside()
        {
            bool kept = false;
            foreach (string copy in Copies)
            {
                string path = FilePath + copy;
                if (!File.Exists(path)) continue;
                if (!kept) File.Copy(path, FilePath + ".old", true);
                kept = true;
                File.Delete(path);
            }
        }

        // Null: not a whole file.
        private static Data Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            try
            {
                var read = JsonUtility.FromJson<Data>(text);
                if (read == null || string.IsNullOrEmpty(read.check) || read.version < 1) return null;
                if (Sum(text.Replace(Quoted(read.check), Quoted(""))) != read.check) return null;
                if (read.balance < 0 || read.earned < 0 || read.activeMetres < 0) return null;
                read.firsts ??= new List<string>();
                read.receipts ??= new List<Entry>();
                return read;
            }
            catch (Exception) { return null; }
        }

        private static string Quoted(string check) => "\"check\": \"" + check + "\"";

        // (Line ends don't count: a cloud or an editor may change them.)
        private static string Sum(string text)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text.Replace("\r\n", "\n")));
            var sum = new StringBuilder(24);
            for (int i = 0; i < 12; i++) sum.Append(bytes[i].ToString("x2"));
            return sum.ToString();
        }

        // ------------------------------------------------------------------------------------------------ paying

        /// <summary>
        /// Writes a payout: the coins, the first win, the metres and the receipt in one file. Null: it couldn't (Problem), and
        /// nothing changed, on the disk or here. Whether it may be paid at all is Clover Wallet's to say. Won false: the game's
        /// own marks weren't reached (only metres), so its first win is still to come.
        /// </summary>
        public Entry Pay(string attempt, int number, in CoinClaim claim, in CoinPay pay, int first, in EnduranceStep road = default, bool won = true)
        {
            if (Now != State.Ready) return null;
            // (Its ticket was taken while the file couldn't be opened.)
            if (number <= 0) number = data.last + 1;
            var next = JsonUtility.FromJson<Data>(JsonUtility.ToJson(data));
            // (Full: only what still fits, and the receipt says so.)
            int room = MostCoins - next.balance;
            int match = Mathf.Clamp(pay.Match, 0, room), extra = Mathf.Clamp(pay.Extra, 0, room - match);
            first = Mathf.Clamp(first, 0, room - match - extra);
            var entry = new Entry
            {
                attempt = attempt,
                number = number,
                game = claim.game.ToString(),
                mode = claim.mode ?? "",
                match = match,
                extra = extra,
                first = first,
                metres = road.Metres,
                metresBefore = road.Before,
                metresAfter = road.After,
                levels = road.Gained,
                at = DateTime.UtcNow.ToString("o"),
            };
            next.balance += entry.Total;
            next.earned = Mathf.Min(MostCoins, next.earned + entry.Total);
            entry.after = next.balance;
            string name = claim.game.ToString();
            if (won && !next.firsts.Contains(name)) next.firsts.Add(name);
            if (road.Metres > 0) next.activeMetres = road.After;
            next.receipts.Add(entry);
            while (next.receipts.Count > MostReceipts)
            {
                next.floor = Mathf.Max(next.floor, next.receipts[0].number);
                next.receipts.RemoveAt(0);
            }
            next.last = Mathf.Max(next.last, number);
            next.version = Version;
            next.revision++;
            if (!Write(next)) return null;
            data = next;
            return entry;
        }

        private bool Write(Data next)
        {
            Problem = "";
            next.check = "";
            string plain = JsonUtility.ToJson(next, true).Replace("\r\n", "\n");
            next.check = Sum(plain);
            int at = plain.IndexOf(Quoted(""), StringComparison.Ordinal);
            string text = plain.Remove(at, Quoted("").Length).Insert(at, Quoted(next.check));
            string path = FilePath, temp = path + ".tmp";
            try
            {
                BeforeWrite?.Invoke(temp);
                Directory.CreateDirectory(Folder);
                var bytes = new UTF8Encoding(false).GetBytes(text);
                using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (Parse(File.ReadAllText(temp)) is not { } back || back.revision != next.revision || back.activeMetres != next.activeMetres) throw new IOException("it didn't read back as written");
                BeforeWrite?.Invoke(path);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            catch (Exception e)
            {
                // (It may have got there all the same, just before the error.)
                if (OnDisk(path) == next.revision) return true;
                Problem = e.Message;
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch (Exception) { }
                return false;
            }
            // The second copy, of the same: a damaged file loses nothing. (Not there: only a warning, the coins are safe.)
            try
            {
                BeforeWrite?.Invoke(path + ".bak");
                File.Copy(path, path + ".bak", true);
            }
            catch (Exception e) { Debug.LogWarning($"[Clover Coins] Slot {Slot}: no second copy this time ({e.Message})."); }
            return true;
        }

        private int OnDisk(string path)
        {
            try { return File.Exists(path) && Parse(File.ReadAllText(path)) is { } read && read.slotId == SlotId ? read.revision : -1; }
            catch (Exception) { return -1; }
        }

        // ------------------------------------------------------------------------------------------------ the files

        /// <summary>
        /// Whose coins lie there: a save from an older build has lost its id. "": there are none. Null: there are some, but they
        /// can't be opened just now.
        /// </summary>
        public static string IdOnDisk(string folder, int slot)
        {
            string id = "";
            int revision = -1;
            bool shut = false;
            foreach (string copy in Copies)
            {
                try
                {
                    string path = Path.Combine(folder, FileName(slot) + copy);
                    if (!File.Exists(path) || Parse(File.ReadAllText(path)) is not { } read || read.revision <= revision) continue;
                    (id, revision) = (read.slotId, read.revision);
                }
                catch (Exception) { shut = true; }
            }
            return id.Length == 0 && shut ? null : id;
        }

        /// <summary>The slot is being deleted: its coins go with it. Returns how many files went.</summary>
        public static int Delete(string folder, int slot)
        {
            int deleted = 0;
            foreach (string copy in All)
            {
                string path = Path.Combine(folder, FileName(slot) + copy);
                if (!File.Exists(path)) continue;
                File.Delete(path);
                deleted++;
            }
            return deleted;
        }

        /// <summary>A player's slots are copied into another folder (the demo's, or Local's): their coins too.</summary>
        public static void Copy(string from, string to, int slot)
        {
            foreach (string copy in new[] { "", ".bak" })
            {
                string path = Path.Combine(from, FileName(slot) + copy);
                if (File.Exists(path)) File.Copy(path, Path.Combine(to, FileName(slot) + copy), true);
            }
        }
    }
}
