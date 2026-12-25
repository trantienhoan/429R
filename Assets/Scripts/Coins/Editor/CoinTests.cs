using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.Coins.Editor
{
    /// <summary>
    /// The coins' numbers and files, tried out in a folder of their own in Temp (no save is touched, no Play mode):
    /// Tools > 429 Game > Clover Coins > Test The Files And Numbers.
    /// </summary>
    public static class CoinTests
    {
        private static readonly StringBuilder log = new();
        private static int good, bad;

        [MenuItem("Tools/429 Game/Clover Coins/Test The Files And Numbers")]
        public static void RunMenu() => Debug.Log(Run());

        public static string Run()
        {
            log.Clear();
            good = bad = 0;
            string root = Path.Combine(Path.GetTempPath(), "429 Clover Coin Tests");
            var set = ScriptableObject.CreateInstance<CoinSettings>();
            try
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
                Numbers(set);
                Files(set, root);
            }
            catch (Exception e) { Check("no exception", false, e.ToString()); }
            finally
            {
                CoinBook.BeforeWrite = null;
                UnityEngine.Object.DestroyImmediate(set);
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
            return $"[Clover Coins] Tests: {good} good, {bad} bad.\n{log}";
        }

        private static void Check(string what, bool ok, object more = null)
        {
            if (ok) good++;
            else bad++;
            log.AppendLine($"{(ok ? "ok  " : "BAD ")} {what}{(more != null ? " | " + more : "")}");
        }

        private static void Is(string what, int got, int want) => Check(what, got == want, got == want ? got.ToString() : $"{got}, wanted {want}");

        // ------------------------------------------------------------------------------------------------ the numbers

        private static int Coins(CoinSettings set, in CoinClaim claim) => CoinMath.Work(set, claim).Total;

        private static void Numbers(CoinSettings s)
        {
            foreach (var game in new[] { CoinGame.Archery, CoinGame.Hammer })
            {
                foreach (var (n, want) in new[] { (0, 0), (2, 0), (3, 4), (6, 4), (7, 5), (10, 5), (11, 6), (40, 6) })
                    Is($"{game} {n} targets", Coins(s, CoinClaim.Range(game, n, true)), want);
                Is($"{game} 11 targets, left early", Coins(s, CoinClaim.Range(game, 11, false)), 0);
            }
            for (int level = 0; level < 3; level++)
            {
                Is($"Arena won, level {level}", Coins(s, CoinClaim.Arena(level, true)), new[] { 10, 15, 20 }[level]);
                Is($"Arena lost, level {level}", Coins(s, CoinClaim.Arena(level, false)), 0);
            }
            foreach (var (level, kos, minutes, full, want) in new[]
                     {
                         (0, 0, 3, true, 0), (0, 1, 3, true, 11), (0, 5, 3, true, 15), (0, 8, 3, true, 18), (0, 12, 3, true, 18), (0, 5, 1, true, 0), (0, 5, 2, true, 15), (0, 5, 3, false, 0),
                         (1, 1, 3, true, 11), (1, 2, 3, true, 13), (1, 3, 3, true, 14), (1, 4, 3, true, 16), (1, 5, 3, true, 17), (1, 6, 3, true, 18), (1, 10, 3, true, 18),
                         (2, 1, 3, true, 12), (2, 3, 3, true, 16), (2, 4, 3, true, 18), (2, 10, 3, true, 18),
                     })
                Is($"Club level {level}, {kos} KOs, {minutes} min{(full ? "" : ", left early")}", Coins(s, CoinClaim.Club(level, kos, minutes, full)), want);
            Is("Peaceful 5 of 6", Coins(s, CoinClaim.Rack(5, 6)), 0);
            Is("Peaceful 6 of 6", Coins(s, CoinClaim.Rack(6, 6)), 5);
            Is("Battle won", Coins(s, CoinClaim.Battle(true)), 20);
            Is("Battle lost", Coins(s, CoinClaim.Battle(false)), 0);
            foreach (var (won, strike, spare, all, want) in new[]
                     {
                         (0, false, false, true, 0), (0, true, true, true, 0), (1, false, false, true, 6), (2, false, false, true, 11), (3, false, false, true, 15), (3, true, false, true, 16),
                         (3, true, true, true, 17), (1, false, true, true, 7), (2, true, true, false, 0),
                     })
                Is($"Bowling {won} rounds{(strike ? " strike" : "")}{(spare ? " spare" : "")}{(all ? "" : ", left early")}", Coins(s, CoinClaim.Bowling(won, all, strike, spare)), want);
            foreach (var (metres, want) in new[] { (0, 0), (99, 0), (100, 2), (249, 2), (250, 5), (499, 5), (500, 10), (999, 10), (1000, 18), (1599, 18), (1600, 25), (2099, 25), (2100, 30), (3100, 40) })
                Is($"Road {metres} m", Coins(s, CoinClaim.Road(metres, metres, true)), want);
            Is("Road 1000 m, only 260 of them played", Coins(s, CoinClaim.Road(1000, 260, true)), 5);
            Is("Road 1000 m, nobody steered", Coins(s, CoinClaim.Road(1000, 0, true)), 0);
            Is("Road 1000 m, given up without a finish", Coins(s, CoinClaim.Road(1000, 1000, false)), 0);
            Is("Road: says more than it ran", Coins(s, CoinClaim.Road(100, 5000, true)), 2);
            Is("A wrong claim: negative", Coins(s, CoinClaim.Road(-50, -50, true)) + Coins(s, CoinClaim.Range(CoinGame.Archery, -9, true)) + Coins(s, CoinClaim.Club(9, -3, 3, true)), 0);
            Is("A wrong level is the hardest one at most", Coins(s, CoinClaim.Arena(7, true)), 20);
            Check("Next mark after 0, 500, 1600, 2100 m", CoinMath.NextMark(s, 0) == (100, 2) && CoinMath.NextMark(s, 500) == (1000, 18) && CoinMath.NextMark(s, 1600) == (2100, 30) && CoinMath.NextMark(s, 2100) == (2600, 35),
                string.Join(" ", new[] { 0, 500, 1600, 2100 }.Select(m => CoinMath.NextMark(s, m).ToString())));
            Check("Nothing earned always says what helps (or it was left)", CoinMath.Work(s, CoinClaim.Club(0, 0, 3, true)).Tip.Length > 0 && CoinMath.Work(s, CoinClaim.Arena(0, false)).Tip.Length > 0 && CoinMath.Work(s, CoinClaim.Bowling(0, true, false, false)).Tip.Length > 0);
        }

        // ------------------------------------------------------------------------------------------------ the files

        private static void Files(CoinSettings s, string root)
        {
            const int slot = 2;
            var arena = CoinClaim.Arena(1, true);
            var pay = CoinMath.Work(s, arena);
            string file = Path.Combine(root, CoinBook.FileName(slot));

            var book = new CoinBook(root, slot, "A");
            Check("No file: 0 coins, ready", book.Balance == 0 && book.Now == CoinBook.State.Ready && !File.Exists(file));
            Check("Pays 15 + 3", book.Pay("t1", 1, arena, pay, 3) is { Total: 18, after: 18 } && book.Balance == 18);
            var again = new CoinBook(root, slot, "A");
            Check("Read again: balance, first win, receipt", again.Balance == 18 && again.HasFirst(CoinGame.Arena) && !again.HasFirst(CoinGame.Club) && again.Find("t1") is { Total: 18 });
            Check("Two copies, no temporary file left", File.Exists(file) && File.Exists(file + ".bak") && !File.Exists(file + ".tmp"));

            // The disk is full: before the temporary file, and just before the swap.
            foreach (string when in new[] { ".tmp", ".json" })
            {
                CoinBook.BeforeWrite = path => { if (path.EndsWith(when)) throw new IOException("the disk is full (a test)"); };
                Check($"Can't write ({when}): nothing paid", again.Pay("t2", 2, arena, pay, 0) == null && again.Balance == 18 && again.Find("t2") == null && again.Problem.Length > 0, again.Problem);
                CoinBook.BeforeWrite = null;
                Check($"Can't write ({when}): the file is as it was", new CoinBook(root, slot, "A").Balance == 18 && !File.Exists(file + ".tmp"));
            }
            Check("Tried again with the same ticket: paid once", again.Pay("t2", 2, arena, pay, 0) != null && again.Balance == 33 && new CoinBook(root, slot, "A").Balance == 33);
            CoinBook.BeforeWrite = path => { if (path.EndsWith(".bak")) throw new IOException("no second copy (a test)"); };
            Check("Only the second copy fails: paid all the same", again.Pay("t3", 3, arena, pay, 0) != null && new CoinBook(root, slot, "A").Balance == 48);
            CoinBook.BeforeWrite = null;

            // Damage: one copy, both, a power cut in the middle of writing.
            again.Pay("t4", 4, arena, pay, 0);
            string whole = File.ReadAllText(file);
            File.WriteAllText(file, whole.Substring(0, whole.Length / 2));
            var repaired = new CoinBook(root, slot, "A");
            Check("Half a file: the other copy counts", repaired.Balance == 63 && repaired.WasRepaired && !repaired.WasDamaged);
            Check("and paying mends it", repaired.Pay("t5", 5, arena, pay, 0) != null && new CoinBook(root, slot, "A") is { Balance: 78, WasRepaired: false });
            File.WriteAllText(file, File.ReadAllText(file).Replace("\"balance\": 78", "\"balance\": 9999"));
            Check("A changed number doesn't count", new CoinBook(root, slot, "A").Balance == 78);
            File.WriteAllText(file, File.ReadAllText(file + ".bak").Replace("\n", "\r\n"));
            Check("Other line ends do count (cloud, editors)", new CoinBook(root, slot, "A") is { Balance: 78, WasRepaired: false });
            File.Delete(file);
            Check("The file is gone: its copy counts", new CoinBook(root, slot, "A").Balance == 78);
            File.Copy(file + ".bak", file + ".tmp");
            File.Delete(file + ".bak");
            Check("Only a whole temporary file (cut off in the swap): it counts, and takes its place", new CoinBook(root, slot, "A").Balance == 78 && File.Exists(file) && !File.Exists(file + ".tmp"));
            File.WriteAllText(file + ".bak", "half");
            File.WriteAllText(file + ".tmp", "{ \"check\": \"");
            Check("A half temporary file is no damage", new CoinBook(root, slot, "A") is { Balance: 78, WasDamaged: false });
            File.Delete(file + ".tmp");
            File.WriteAllText(file, "not coins");
            var lost = new CoinBook(root, slot, "A");
            Check("Every copy damaged: 0, said so, and kept", lost.Balance == 0 && lost.WasDamaged && File.ReadAllText(file + ".damaged") == "not coins");

            // Somebody else has the file open: nothing may be written over it.
            CoinBook.Delete(root, slot);
            book = new CoinBook(root, slot, "A");
            book.Pay("u1", 1, arena, pay, 3);
            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                var locked = new CoinBook(root, slot, "A");
                Check("Open in another program: locked, still shows its copy's coins, pays nothing", locked.Now == CoinBook.State.Locked && locked.Balance == 18 && locked.Pay("u2", 2, arena, pay, 0) == null);
                Check("and a pay that began before waits", book.Pay("u2", 2, arena, pay, 0) == null && book.Balance == 18);
            }
            using (new FileStream(file + ".bak", FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Check("Only the second copy is open elsewhere: goes on", new CoinBook(root, slot, "A") is { Now: CoinBook.State.Ready, Balance: 18 });
                Check("and the id is found", CoinBook.IdOnDisk(root, slot) == "A");
                using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
                    Check("Both open elsewhere: locked, and the id isn't known", new CoinBook(root, slot, "A").Now == CoinBook.State.Locked && CoinBook.IdOnDisk(root, slot) == null);
            }
            Check("Closed again: paid", book.Pay("u2", 2, arena, pay, 0) != null && new CoinBook(root, slot, "A").Balance == 33);

            // The slot deleted and begun again; a save without an id.
            Check("The id on the disk", CoinBook.IdOnDisk(root, slot) == "A" && CoinBook.IdOnDisk(root, 1) == "");
            var other = new CoinBook(root, slot, "B");
            Check("Another save in the slot: 0, the old file set aside", other.Balance == 0 && other.Now == CoinBook.State.Ready && !File.Exists(file) && !File.Exists(file + ".bak") && File.Exists(file + ".old"));
            File.WriteAllText(file + ".bak", File.ReadAllText(file + ".old"));
            File.Delete(file + ".old");
            Check("Only its second copy there: kept too", new CoinBook(root, slot, "B").Balance == 0 && File.Exists(file + ".old") && !File.Exists(file + ".bak"));
            other.Pay("v1", 1, arena, pay, 3);
            Is("Deleted: files gone", CoinBook.Delete(root, slot), 3);
            Check("and nothing of it is left", !Directory.GetFiles(root, CoinBook.FileName(slot) + "*").Any() && new CoinBook(root, slot, "B").Balance == 0);

            // Slots side by side, and the copy into another player's folder.
            for (int i = 1; i <= 3; i++) new CoinBook(root, i, "S" + i).Pay("w" + i, 1, arena, new CoinPay(i, 0, "", ""), 0);
            Check("Three slots, three balances", Enumerable.Range(1, 3).All(i => new CoinBook(root, i, "S" + i).Balance == i));
            string away = Path.Combine(root, "other player");
            Directory.CreateDirectory(away);
            CoinBook.Copy(root, away, 3);
            Check("Copied into another folder", new CoinBook(away, 3, "S3").Balance == 3 && new CoinBook(away, 1, "S1").Balance == 0);

            // Many receipts: only the last ones are kept, older tickets are too old.
            CoinBook.Delete(root, slot);
            var many = new CoinBook(root, slot, "M");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 1; i <= 100; i++) many.Pay("m" + i, i, arena, pay, 0);
            double each = watch.Elapsed.TotalMilliseconds / 100;
            many = new CoinBook(root, slot, "M");
            Check("100 wins: 1500 coins, 64 receipts", many.Balance == 1500 && many.Receipts.Count == CoinBook.MostReceipts, $"{many.Receipts.Count} kept, {new FileInfo(file).Length / 1024f:0.0} KB, {each:0.0} ms each");
            Check("Old tickets are refused, late ones aren't", many.TooOld(36) && !many.TooOld(37) && many.Find("m37") != null && many.Find("m36") == null);
            Check("A ticket without a number is paid as the next one", !many.TooOld(0) && many.Pay("late", 0, arena, pay, 0) != null && many.LastNumber == 101);
            Check("Seven first wins, 21 coins", Firsts(root, s) == 21);

            // Full.
            CoinBook.Delete(root, 1);
            var full = new CoinBook(root, 1, "F");
            full.Pay("f1", 1, arena, new CoinPay(CoinBook.MostCoins - 5, 0, "", ""), 0);
            Check("Full: never more than the most, never negative", full.Pay("f2", 2, arena, pay, 3) is { Total: 5, first: 0 } && full.Balance == CoinBook.MostCoins);
        }

        private static int Firsts(string root, CoinSettings s)
        {
            CoinBook.Delete(root, 1);
            var book = new CoinBook(root, 1, "G");
            int number = 0, sum = 0;
            for (int twice = 0; twice < 2; twice++)
                foreach (CoinGame game in Enum.GetValues(typeof(CoinGame)))
                {
                    int first = book.HasFirst(game) ? 0 : s.firstWin;
                    book.Pay("g" + ++number, number, new CoinClaim { game = game }, new CoinPay(1, 0, "", ""), first);
                    sum += first;
                }
            return new CoinBook(root, 1, "G").Balance == sum + 14 ? sum : -1;
        }
    }
}
