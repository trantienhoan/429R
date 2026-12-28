using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
                Metres(set);
                Road(set, root);
                Old(set, root);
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
            {
                var m = s.arsenalMarks;
                foreach (var (n, want) in new[] { (0, 0), (m.x - 1, 0), (m.x, 4), (m.y - 1, 4), (m.y, 5), (m.z - 1, 5), (m.z, 6), (99, 6) })
                    Is($"{CoinGame.Arsenal} {n} slimes", Coins(s, CoinClaim.Range(CoinGame.Arsenal, n, true)), want);
                Is($"{CoinGame.Arsenal} {m.z} slimes, left early", Coins(s, CoinClaim.Range(CoinGame.Arsenal, m.z, false)), 0);
            }
            foreach (var (n, want) in new[] { (0, 0), (2, 0), (3, 2), (4, 2), (5, 5), (9, 5), (10, 9), (14, 9), (15, 14), (60, 14) })
                Is($"The Last Tower, {n} waves", Coins(s, CoinClaim.Tower(n)), want);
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
            Check("Nine first wins, 27 coins", Firsts(root, s) == 27);

            // Full.
            CoinBook.Delete(root, 1);
            var full = new CoinBook(root, 1, "F");
            full.Pay("f1", 1, arena, new CoinPay(CoinBook.MostCoins - 5, 0, "", ""), 0);
            Check("Full: never more than the most, never negative", full.Pay("f2", 2, arena, pay, 3) is { Total: 5, first: 0 } && full.Balance == CoinBook.MostCoins);
        }

        // ------------------------------------------------------------------------------------------------ the Knight's Endurance

        private static CoinClaim Run(int count, int earned, string mode = CoinClaim.Caught, bool finished = true, bool solo = true, bool simulated = false)
        {
            var claim = CoinClaim.Road(count, earned, finished);
            claim.mode = mode;
            claim.solo = solo;
            claim.simulated = simulated;
            return claim;
        }

        private static void Is(string what, long got, long want) => Check(what, got == want, got == want ? got.ToString() : $"{got}, wanted {want}");

        private static void Metres(CoinSettings s)
        {
            foreach (var (metres, level) in new[] { (-5L, 0), (0L, 0), (999L, 0), (1000L, 1), (1001L, 1), (24999L, 24), (25000L, 25), (26000L, 25), (5_000_000_000L, 25) })
                Is($"{metres} m: level", EnduranceMath.Level(s, metres), level);
            foreach (var (before, run, level, into) in new[] { (650L, 480L, 1, 130), (950L, 2200L, 3, 150), (24950L, 2100L, 25, 50), (0L, 700L, 0, 700) })
            {
                var step = EnduranceMath.Add(s, before, run);
                Check($"{before} m + {run} m: level {level}, {into} m into the next", step.Level == level && EnduranceMath.Progress(s, step.After) == into && step.After == before + run && step.Coins == 0,
                    $"level {step.OldLevel} > {step.Level}, {step.After} m");
            }
            Check("Speed at 0, 1, 7, 25 levels: 0, 1, 7, 25 percent", Mathf.Approximately(EnduranceMath.Speed(s, 0), 0f) && Mathf.Approximately(EnduranceMath.Speed(s, 1), 0.01f) &&
                Mathf.Approximately(EnduranceMath.Speed(s, 7), 0.07f) && Mathf.Approximately(EnduranceMath.Speed(s, 25), 0.25f) && Mathf.Approximately(EnduranceMath.Speed(s, 99), 0.25f));
            Check("Never past the largest number", EnduranceMath.Add(s, long.MaxValue - 5, 100).After == long.MaxValue);

            Is("Ran 1600 m, played 700 of them", EnduranceMath.Credit(s, Run(1600, 700)), 700);
            Is("Says more than it ran", EnduranceMath.Credit(s, Run(700, 1600)), 700);
            Is("Finish the Run counts", EnduranceMath.Credit(s, Run(480, 480, CoinClaim.Stopped)), 480);
            Is("Nobody steered", EnduranceMath.Credit(s, Run(1600, 0)), 0);
            Is("Negative", EnduranceMath.Credit(s, Run(-50, -50)), 0);
            Is("No real end", EnduranceMath.Credit(s, Run(900, 900, finished: false)), 0);
            Is("Left (another mode)", EnduranceMath.Credit(s, Run(900, 900, "left")) + EnduranceMath.Credit(s, Run(900, 900, "")) + EnduranceMath.Credit(s, Run(900, 900, null)), 0);
            Is("Not the run by itself", EnduranceMath.Credit(s, Run(900, 900, solo: false)), 0);
            Is("A test button on a real save", EnduranceMath.Credit(s, Run(900, 900, simulated: true)), 0);
            var bow = CoinClaim.Range(CoinGame.Archery, 900, true);
            bow.solo = true;
            bow.mode = CoinClaim.Caught;
            bow.earned = 900;
            Is("Another game's 900", EnduranceMath.Credit(s, bow), 0);
            s.endurance.on = false;
            Is("Switched off", EnduranceMath.Credit(s, Run(900, 900)), 0);
            s.endurance.on = true;

            Is("Coins past the top: off as it ships", EnduranceMath.Add(s, 25000, 3000, true).Coins, 0);
            s.endurance.coinsPastTheTop = true;
            foreach (var (before, run, coins) in new[] { (24950L, 1049L, 0), (24950L, 1050L, 1), (25999L, 1L, 1), (26000L, 999L, 0), (25000L, 3000L, 3), (0L, 24000L, 0) })
                Is($"Coins past the top, switched on: {before} + {run} m", EnduranceMath.Add(s, before, run, true).Coins, coins);
            Is("and none while the road pays nothing", EnduranceMath.Add(s, 25000, 3000).Coins, 0);
            s.endurance.coinsPastTheTop = false;

            string Words(long before, long run, bool pending = false)
            {
                var step = EnduranceMath.Add(s, before, run);
                var w = EnduranceRow.Say(s, step, pending ? before : step.After, pending);
                return $"{w.Title} | {w.Run} | {w.Rest} | {w.Bar:0.00}";
            }
            foreach (var (got, want) in new[]
                     {
                         (Words(650, 480), "Knight's Endurance \u2022 Lv. 1 | +480 active m \u2022 +1% permanent move speed | 130 / 1,000 m to next level | 0.13"),
                         (Words(1130, 200), "Knight's Endurance \u2022 Lv. 1 \u2022 +1% | +200 active m | 330 / 1,000 m to next level | 0.33"),
                         (Words(2950, 2200), "Knight's Endurance \u2022 Lv. 5 \u2022 +5% | +2,200 active m \u2022 +3% permanent move speed | 150 / 1,000 m to next level | 0.15"),
                         (Words(24950, 2100), "Knight's Endurance \u2022 MAX \u2022 +25% | +2,100 active m \u2022 +1% permanent move speed | 27,050 active m in all | -1.00"),
                         (Words(1130, 0), "Knight's Endurance \u2022 Lv. 1 \u2022 +1% | +0 active m | 130 / 1,000 m to next level | 0.13"),
                         (Words(650, 480, true), "Knight's Endurance \u2022 Lv. 0 | Saving progress... | 650 active m saved | 0.65"),
                     })
                Check("Says: " + want, got == want, got == want ? null : got);
        }

        // As the wallet does it (its own private steps), on a book of the tests': outside Play there is no save slot.
        private static readonly MethodInfo allowed = typeof(CloverWallet).GetMethod("Allowed", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo settleIn = typeof(CloverWallet).GetMethod("SettleIn", BindingFlags.NonPublic | BindingFlags.Static);

        private static CloverWallet.Receipt? Settle(CoinSettings s, CoinBook book, string attempt, int number, CoinClaim claim)
        {
            var gate = new object[] { s, claim, CoinMath.Work(s, claim) };
            if (!(bool)allowed.Invoke(null, gate)) return null;
            var ticket = Activator.CreateInstance(typeof(CloverWallet.Ticket), BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, null,
                new object[] { attempt, book.Folder, book.Slot, book.SlotId, number }, null);
            return (CloverWallet.Receipt)settleIn.Invoke(null, new[] { book, ticket, claim, gate[2], s });
        }

        private static void Road(CoinSettings s, string root)
        {
            const int slot = 1;
            string dir = Path.Combine(root, "road");
            Directory.CreateDirectory(dir);
            CoinBook Again() => new(dir, slot, "A");
            var waits = (System.Collections.IList)typeof(CloverWallet).GetField("waiting", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            int before = waits.Count;

            var book = Again();
            Settle(s, book, "r1", 1, Run(960, 960));
            int coins = book.Balance;
            Check("960 m: the coins as ever (10 + 3), and the metres", coins == 13 && book.ActiveMetres == 960);
            CoinBook.Delete(dir, slot);
            book = Again();
            for (int i = 1; i <= 24; i++) Settle(s, book, "s" + i, i, Run(40, 40));
            Check("24 runs of 40 m: 960 m, no coins, the first win still to come", book is { Balance: 0, Earned: 0, ActiveMetres: 960 } && !book.HasFirst(CoinGame.Road) && book.Receipts.Count == 24);
            var up = Settle(s, book, "s25", 25, Run(1600, 40));
            Check("960 m + 40 played (of 1600): level 1, written, no coins", up is { Status: CloverWallet.Status.Paid, Total: 0, OnlyMetres: true } r && r.Road is { Metres: 40, OldLevel: 0, Level: 1, Gained: 1 } && book is { Balance: 0, ActiveMetres: 1000 } && !book.HasFirst(CoinGame.Road));
            var twice = Settle(s, book, "s25", 25, Run(1600, 40));
            Check("The same run again: already, nothing twice", twice is { Status: CloverWallet.Status.Already } && Again() is { ActiveMetres: 1000, Balance: 0 });
            Check("Read again (the game closed and opened)", Again() is { ActiveMetres: 1000 } a && a.Find("s25") is { metres: 40, metresBefore: 960, metresAfter: 1000, levels: 1, Total: 0 });
            Check("0 m played: nothing is written", Settle(s, book, "s26", 26, Run(300, 0)) is { Status: CloverWallet.Status.Nothing } && book.Find("s26") == null && Again().Revision == book.Revision);
            Check("The first coins later: 2 + the first win's 3", Settle(s, book, "s27", 27, Run(120, 120)) is { Match: 2, First: 3, OnlyMetres: false } && book is { Balance: 5, ActiveMetres: 1120 } && book.HasFirst(CoinGame.Road));

            // Can't be written: nothing changes, and it adds to what was paid meanwhile.
            foreach (string when in new[] { ".tmp", ".json" })
            {
                CoinBook.BeforeWrite = path => { if (path.EndsWith(when)) throw new IOException("the disk is full (a test)"); };
                var stuck = Settle(s, book, "w" + when, 28, Run(1500, 1500));
                Check($"Can't write ({when}): waits, the total as it was", stuck is { Status: CloverWallet.Status.Pending } && book is { ActiveMetres: 1120, Balance: 5 } && Again() is { ActiveMetres: 1120, Balance: 5 });
                CoinBook.BeforeWrite = null;
            }
            Settle(s, book, "s29", 29, Run(900, 900));
            var late = Settle(s, book, "w.tmp", 28, Run(1500, 1500));
            Check("Another run in between, then the one that waited: 1120 + 900 + 1500", late is { Status: CloverWallet.Status.Paid } l && l.Road is { Before: 2020, After: 3520, OldLevel: 2, Level: 3 } && Again().ActiveMetres == 3520);
            Check("and the same again: already", Settle(s, book, "w.tmp", 28, Run(1500, 1500)) is { Status: CloverWallet.Status.Already } && book.ActiveMetres == 3520);
            while (waits.Count > before) waits.RemoveAt(waits.Count - 1);

            // The switches, each by itself.
            int had = book.Balance;
            long run = book.ActiveMetres;
            s.payRoad = false;
            Check("The road's coins off: the metres count, no coins, no first win", Settle(s, book, "p1", 30, Run(2100, 2100)) is { Total: 0, OnlyMetres: true } && book.Balance == had && book.ActiveMetres == run + 2100);
            Check("and the coins past the top stay off too", Off(s, () => EnduranceMath.Add(s, 25000, 3000, s.Pays(CoinGame.Road)).Coins) == 0);
            s.payRoad = true;
            s.pay = false;
            Check("All coins off: the metres count", Settle(s, book, "p2", 31, Run(100, 100)) is { Total: 0 } && book.Balance == had && book.ActiveMetres == run + 2200);
            Check("and other games are refused, as before", Settle(s, book, "p3", 32, CoinClaim.Arena(1, true)) == null && book.Balance == had);
            s.endurance.on = false;
            Check("Both off: refused", Settle(s, book, "p4", 33, Run(900, 900)) == null && book.ActiveMetres == run + 2200);
            s.pay = true;
            Check("Only the Endurance off: the coins as ever, the metres kept", Settle(s, book, "p5", 34, Run(1000, 1000)) is { Match: 18, First: 0 } o && o.Road.Metres == 0 && book.Balance == had + 18 && Again().ActiveMetres == run + 2200);
            s.endurance.on = true;

            // Every other game pays the same and leaves the metres alone.
            Check("Another game: its coins, no metres", Settle(s, book, "q1", 35, CoinClaim.Arena(2, true)) is { Match: 20, First: 3 } q && q.Road.Metres == 0 && Again().ActiveMetres == run + 2200);

            // More runs than receipts are kept.
            run = book.ActiveMetres;
            for (int i = 0; i < 80; i++) Settle(s, book, "z" + i, 40 + i, Run(50, 50));
            Check("80 runs more: every metre there, 64 receipts", Again() is { } z && z.ActiveMetres == run + 4000 && z.Receipts.Count == CoinBook.MostReceipts, $"{Again().ActiveMetres} m, {new FileInfo(Path.Combine(dir, CoinBook.FileName(slot))).Length / 1024f:0.0} KB");
            Check("An old run asked again is refused, not added", Settle(s, book, "s25", 25, Run(1600, 40)) is { Status: CloverWallet.Status.Refused } && book.ActiveMetres == run + 4000);

            // Changed by hand, slots apart, deleted and begun again.
            string file = Path.Combine(dir, CoinBook.FileName(slot));
            File.WriteAllText(file, File.ReadAllText(file).Replace($"\"activeMetres\": {run + 4000}", "\"activeMetres\": 25000"));
            Check("A changed number doesn't count", Again().ActiveMetres == run + 4000);
            Settle(s, new CoinBook(dir, 2, "B"), "b1", 1, Run(777, 777));
            Check("Another slot has its own", new CoinBook(dir, 2, "B").ActiveMetres == 777 && Again().ActiveMetres == run + 4000);
            Check("Deleted and begun again: 0", CoinBook.Delete(dir, slot) > 0 && new CoinBook(dir, slot, "A2").ActiveMetres == 0);
            Check("A big lifetime is kept to the metre", Big(s, dir));
        }

        private static bool Big(CoinSettings s, string dir)
        {
            var book = new CoinBook(dir, 3, "C");
            book.Pay("c1", 1, Run(1, 1), new CoinPay(0, 0, "", ""), 0, EnduranceMath.Add(s, 9_007_199_254_740_992, 1), false);
            return new CoinBook(dir, 3, "C").ActiveMetres == 9_007_199_254_740_993;
        }

        private static int Off(CoinSettings s, Func<int> what)
        {
            s.endurance.coinsPastTheTop = true;
            int got = what();
            s.endurance.coinsPastTheTop = false;
            return got;
        }

        // A file as the game wrote it before the Endurance (version 1, made with that very code on 2026-12-27).
        private static void Old(CoinSettings s, string root)
        {
            string dir = Path.Combine(root, "old"), file = Path.Combine(dir, CoinBook.FileName(1));
            Directory.CreateDirectory(dir);
            string was = File.ReadAllText("Assets/Scripts/Coins/Editor/coins_v1_fixture.txt");
            File.WriteAllText(file, was);
            var book = new CoinBook(dir, 1, "v1-fixture-slot");
            Check("An old file: its coins, first wins and receipts, 0 m", book is { Balance: 39, ActiveMetres: 0, WasDamaged: false, WasRepaired: false, Now: CoinBook.State.Ready } && book.Receipts.Count == 3 && book.HasFirst(CoinGame.Road) && book.HasFirst(CoinGame.Archery));
            Check("Only read: not a letter of it changed", File.ReadAllText(file) == was);
            Check("Its old run asked again: already, no metres for it", Settle(s, book, "v1-r", 2, Run(740, 520)) is { Status: CloverWallet.Status.Already } a && a.Road.Metres == 0 && book.ActiveMetres == 0);
            Check("The next run: 2 coins, no second first win, 120 m", Settle(s, book, "n1", 4, Run(120, 120)) is { Match: 2, First: 0 } && new CoinBook(dir, 1, "v1-fixture-slot") is { Balance: 41, ActiveMetres: 120 });
            Check("Written as version 2", File.ReadAllText(file).Contains("\"version\": 2"));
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
            // (One coin a round, twice for each game.)
            return new CoinBook(root, 1, "G").Balance == sum + number ? sum : -1;
        }
    }
}
