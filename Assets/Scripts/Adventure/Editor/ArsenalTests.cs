using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Game.Saving;
using UnityEditor;
using UnityEngine;

namespace Game.Adventure.Editor
{
    /// <summary>
    /// The Knight's Arsenal's lock, tried out on a player folder of its own (made for it, and gone after it; no real save is
    /// touched, no Play mode), with a stand-in for the game that isn't made yet:
    /// Tools > 429 Game > Adventure > Test The Arsenal's Lock.
    /// </summary>
    public static class ArsenalTests
    {
        private const string Folder = "_arsenal_test";
        private static readonly StringBuilder log = new();
        private static int good, bad;

        /// <summary>Stands in for the game: nothing but its name.</summary>
        private class StandIn : FreeGame
        {
            public override bool Over => true;
            protected override string Start() => null;
        }

        [MenuItem("Tools/429 Game/Adventure/Test The Arsenal's Lock", true)]
        private static bool Can() => !EditorApplication.isPlaying;

        [MenuItem("Tools/429 Game/Adventure/Test The Arsenal's Lock")]
        public static void RunMenu() => Debug.Log(Run());

        public static string Run()
        {
            log.Clear();
            good = bad = 0;
            var set = AdventureSettings.I;
            if (Application.isPlaying || set == null) return "Not in Play, and not without the Adventure Settings.";
            string profile = SaveManager.Profile, path = Path.Combine(SaveManager.SavesRoot, Folder);
            if (Directory.Exists(path)) return $"'{path}' is there already: look at it first.";
            int slot = SaveManager.CurrentSlot;
            var list = set.gates.list;
            Real(list);
            // (The stand-in takes the real one's place for the tests.)
            // (Nor the Last Tower: it's no part of this lock, and Tower Tests looks after its place on the board.)
            set.gates.list = list.Where(a => a.kind is not (AdventureSettings.Kind.Arsenal or AdventureSettings.Kind.LastTower)).ToArray();
            bool had = FreeGame.More.TryGetValue(AdventureSettings.Kind.Arsenal, out var real);
            try
            {
                SaveManager.Profile = Folder;
                All(set, path);
            }
            catch (Exception e) { Check("no exception", false, e.ToString()); }
            finally
            {
                set.gates.list = list;
                if (had) FreeGame.More[AdventureSettings.Kind.Arsenal] = real;
                else FreeGame.More.Remove(AdventureSettings.Kind.Arsenal);
                Slot(slot);
                SaveManager.Profile = profile;
                Again();
                if (Directory.Exists(path)) Directory.Delete(path, true);
            }
            return $"[Arsenal] Tests: {good} good, {bad} bad.\n{log}";
        }

        // The game itself (2026-12-27): in the list once, with all it needs.
        private static void Real(AdventureSettings.Activity[] list)
        {
            var all = list.Where(a => a.kind == AdventureSettings.Kind.Arsenal).ToArray();
            Check("the game is in the list once, for gate 1", all.Length == 1 && all[0].gate == 1 && all[0].on && all[0].id == "range.arsenal", string.Join(" ", all.Select(a => a.id)));
            if (all.Length == 0) return;
            var range = WinterRangeSettings.I;
            Check("its sword and its shield are there", range != null && range.arsenalSword != null && range.arsenalShield != null);
            var m = all[0].medals;
            Check("three medals, each more than the last", m.x > 0 && m.y > m.x && m.z > m.y, m);
            var coins = Game.Coins.CoinSettings.I;
            Check("coins at the same marks", coins != null && coins.arsenalMarks == m, coins != null ? coins.arsenalMarks : default);
        }

        private static void Check(string what, bool ok, object more = null)
        {
            if (ok) good++;
            else bad++;
            log.AppendLine($"{(ok ? "ok  " : "BAD ")} {what}{(more != null ? " | " + more : "")}");
        }

        private static void Slot(int n) => typeof(SaveManager).GetProperty("CurrentSlot").GetSetMethod(true).Invoke(null, new object[] { n });
        // The bests' file is read again, as when the game starts.
        private static void Again() => typeof(FreePlayBests).GetField("now", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null);

        private static string Board() => string.Join(" ", AdventureSettings.I.gates.For(1).Select(a => a.id));

        private static void Is(string what, bool open, string board = null)
        {
            string shown = Board();
            board ??= open ? "range.bow range.hammer test.arsenal" : "range.bow range.hammer";
            Check(what, Arsenal.Open == open && Arsenal.Sealed == !open && shown == board, $"{(Arsenal.Open ? "open" : "sealed")}, the board: {shown}");
        }

        // A round's end, as Free Play notes it.
        private static void Round(AdventureSettings.Activity a, int slimes, bool whole = true, int points = -1, bool begun = true) =>
            FreePlayBests.Note(a, a.id, points >= 0 ? points : slimes * 10, begun, whole ? slimes : 0);

        private static void Clear(string path)
        {
            if (File.Exists(Path.Combine(path, FreePlayBests.FileName))) File.Delete(Path.Combine(path, FreePlayBests.FileName));
            Again();
        }

        private static void All(AdventureSettings set, string path)
        {
            var bow = Arsenal.Bow;
            var hammer = Arsenal.Hammer;
            Check("both range games found by their ids", bow != null && hammer != null, $"{bow?.id} {bow?.medals}, {hammer?.id} {hammer?.medals}");
            Slot(1);
            FreeGame.More.Remove(AdventureSettings.Kind.Arsenal);

            // Not there: gate 1 is as it was, medals or not.
            Check("no Arsenal: not installed, no seal", !Arsenal.Installed && !Arsenal.Sealed && !Arsenal.Open);
            Round(bow, 11);
            Round(hammer, 11);
            Check("no Arsenal, both gold: the same two games, no seal", Board() == "range.bow range.hammer" && !Arsenal.Sealed && !Arsenal.Open, Board());
            Clear(path);

            var game = new AdventureSettings.Activity { id = "test.arsenal", gate = 1, kind = AdventureSettings.Kind.Arsenal, title = "ARSENAL", medals = new Vector3Int(3, 7, 11) };
            set.gates.list = set.gates.list.Append(game).ToArray();
            Check("in the list but nothing to play: not installed", !Arsenal.Installed && !Arsenal.Sealed && Arsenal.WhyNot(game) == "it isn't there", Arsenal.WhyNot(game));
            FreeGame.More[AdventureSettings.Kind.Arsenal] = (a => true, () => new StandIn());

            Is("neither", false);
            Check("a start by itself while sealed is refused", !FreePlay.Go(game, Vector3.zero, 0f) && FreePlay.Instance == null, Arsenal.WhyNot(game));
            Check("the other games aren't its business", Arsenal.WhyNot(bow) == null && Arsenal.WhyNot(null) == null);
            Round(bow, 3);
            Is("Archery's Bronze alone", false);
            Round(hammer, 3);
            Is("then the hammer's", true);
            Check("open: nothing against a start", Arsenal.WhyNot(game) == null);
            Clear(path);
            Round(hammer, 3);
            Is("the hammer's Bronze alone", false);
            Round(bow, 3);
            Is("then Archery's", true);

            foreach (int b in new[] { 3, 7, 11 })
                foreach (int h in new[] { 3, 7, 11 })
                {
                    Clear(path);
                    Round(bow, b);
                    Round(hammer, h);
                    Is($"{b} and {h} slimes", true);
                }

            Clear(path);
            Round(bow, 11);
            Round(hammer, 2);
            Is("one short of Bronze", false);
            Round(hammer, 2, points: 900);
            Is("many points, two slimes", false);
            Round(hammer, 11, whole: false);
            Is("left before the bell", false);
            Round(hammer, 11, begun: false);
            Is("only practised, the ring never hit", false);
            Round(hammer, 4);
            Is("a whole round at last", true);
            Round(hammer, 0);
            Round(bow, 0, whole: false);
            Is("a bad round later takes nothing back", true);
            Again();
            Is("the game started again", true);

            // The retired Archery has the same name and must not count.
            Clear(path);
            var old = Array.Find(set.gates.list, a => a.kind == AdventureSettings.Kind.Archery);
            if (old != null)
            {
                Round(hammer, 11);
                Round(old, 500, points: 500);
                Is($"the old Archery ('{old.id}') doesn't count", false);
            }

            // Slots.
            Clear(path);
            Round(bow, 7);
            Round(hammer, 3);
            Slot(2);
            Is("another slot", false);
            Round(bow, 3);
            Is("it has its own", false);
            Slot(1);
            Is("back in the first", true);
            FreePlayBests.Note(game, game.id, 5, true);
            FreePlayBests.Setting(game.id, "sword");
            Check("the last game here is the Arsenal", FreePlayBests.LastAt(1) == game.id, FreePlayBests.LastAt(1));
            Slot(0);
            Check("no slot picked: sealed", !Arsenal.Open && Arsenal.Medal(bow) == 0);

            // Slot 1 is deleted from the start menu and begun again.
            File.WriteAllText(SaveManager.SlotPath(1), "{}");
            File.WriteAllText(SaveManager.SlotPath(2), "{}");
            Check("slot 1 deleted", SaveManager.DeleteSlot(1) && !File.Exists(SaveManager.SlotPath(1)) && File.Exists(SaveManager.SlotPath(2)));
            foreach (bool fresh in new[] { false, true })
            {
                if (fresh) Again();
                string when = fresh ? " (the game started again)" : "";
                Slot(1);
                Is("the new slot 1 starts with nothing" + when, false);
                Check("no last game, best or setting of the old one" + when,
                    FreePlayBests.LastAt(1) == null && FreePlayBests.BestOf(bow) == null && FreePlayBests.BestOf(game) == null && FreePlayBests.Setting(game.id) == "");
                Slot(2);
                Check("slot 2 keeps its own" + when, Arsenal.Medal(bow) == 1 && FreePlayBests.BestOf(bow) == 30 && FreePlayBests.LastAt(1) == bow.id, $"medal {Arsenal.Medal(bow)}, best {FreePlayBests.BestOf(bow)}");
            }
            Slot(1);
            Round(bow, 3);
            Round(hammer, 3);
            Is("the new slot 1 wins it for itself", true);

            // Deleted for another player than the one playing: only that player's file.
            string other = Path.Combine(path, "other");
            Directory.CreateDirectory(other);
            File.Copy(Path.Combine(path, FreePlayBests.FileName), Path.Combine(other, FreePlayBests.FileName));
            FreePlayBests.Delete(other, 1);
            Is("another player's slot 1 deleted: mine stays", true);
            Check("and theirs is gone, their slot 2 isn't", !File.ReadAllText(Path.Combine(other, FreePlayBests.FileName)).Contains("\"slot\": 1") &&
                                                            File.ReadAllText(Path.Combine(other, FreePlayBests.FileName)).Contains("\"slot\": 2"));
            FreePlayBests.Delete(Path.Combine(path, "nobody"), 1);
            Check("no file, nothing made", !Directory.Exists(Path.Combine(path, "nobody")));
            File.WriteAllText(Path.Combine(other, FreePlayBests.FileName), "not a file of ours");
            FreePlayBests.Delete(other, 1);
            Check("a file that can't be read is left as it is", File.ReadAllText(Path.Combine(other, FreePlayBests.FileName)) == "not a file of ours");
            Is("mine still stays", true);

            // Switched off again: the old board, and the medals wait.
            game.on = false;
            Check("switched off: the two games, no seal", !Arsenal.Installed && !Arsenal.Sealed && Board() == "range.bow range.hammer", Board());
            Check("the Arsenal as the last game then points at nothing on the board", set.gates.For(1).All(a => a.id != game.id));
            game.on = true;
            Is("on again", true);
            var without = set.gates.list;
            set.gates.list = without.Where(a => a.id != Arsenal.HammerId).ToArray();
            Check("one of the two games is gone from the list: not installed", !Arsenal.Installed && !Arsenal.Open && Board() == "range.bow", Board());
            set.gates.list = without;
        }
    }
}
