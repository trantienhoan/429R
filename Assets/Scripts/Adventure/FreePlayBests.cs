using System;
using System.Collections.Generic;
using System.IO;
using Game.Saving;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>A game whose medals go by something else than its score (the slime field: slimes, not points).</summary>
    public interface ICountsForMedal
    {
        int MedalCount { get; }
    }

    /// <summary>
    /// The best of each Free Play game, per save slot, in a file of its own (FreePlay.json next to the slots): never in the
    /// campaign's save, its scores or Steam. Kept apart by game, difficulty and help (the game's Best Key). A medal is only a
    /// look on the board.
    /// </summary>
    public static class FreePlayBests
    {
        [Serializable]
        private class Entry
        {
            public int slot;
            public string key;
            public int best;
            public int plays;
        }

        [Serializable]
        private class Kept
        {
            public List<Entry> list = new();
            // "slot:gate" -> the last game played there.
            public List<string> last = new();
            // "slot:game" -> how the player set it up the last time.
            public List<string> set = new();
        }

        public const string FileName = "FreePlay.json";
        private static Kept now;
        private static string readFrom;
        // The file is there, but couldn't be read.
        private static bool unread;

        private static string Path_ => Path.Combine(SaveManager.SaveFolder, FileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => now = null;

        private static Kept Now
        {
            get
            {
                if (now != null && readFrom == Path_) return now;
                readFrom = Path_;
                now = null;
                unread = File.Exists(readFrom);
                try
                {
                    if (unread) now = JsonUtility.FromJson<Kept>(File.ReadAllText(readFrom));
                    if (now != null) unread = false;
                }
                catch (Exception e) { Debug.LogWarning("[Free Play] Couldn't read the bests: " + e.Message); }
                now ??= new Kept();
                now.list ??= new List<Entry>();
                now.last ??= new List<string>();
                now.set ??= new List<string>();
                return now;
            }
        }

        /// <summary>
        /// A save slot goes, or a new game begins in it: its bests, medals, last games and settings go with it. The other slots'
        /// stay as they are. Folder: the player's folder under Saves.
        /// </summary>
        public static void Delete(string folder, int slot)
        {
            string path = Path.Combine(folder, FileName);
            if (now == null || readFrom != path)
            {
                if (!File.Exists(path)) return;
                Kept other = null;
                // (Unreadable: it's left as it is.)
                try { other = JsonUtility.FromJson<Kept>(File.ReadAllText(path)); }
                catch (Exception e) { Debug.LogWarning("[Free Play] Couldn't read the bests: " + e.Message); }
                if (other == null) return;
                now = other;
                readFrom = path;
            }
            string head = slot + ":";
            int gone = (now.list?.RemoveAll(e => e.slot == slot) ?? 0) + (now.last?.RemoveAll(s => s.StartsWith(head, StringComparison.Ordinal)) ?? 0) +
                       (now.set?.RemoveAll(s => s.StartsWith(head, StringComparison.Ordinal)) ?? 0);
            if (gone > 0)
            {
                Write();
                Debug.Log($"[Free Play] Slot {slot}'s bests and medals are gone with it ({gone}).");
            }
            // (Read again, whole, the next time.)
            now = null;
        }

        private static void Write()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(readFrom));
                File.WriteAllText(readFrom, JsonUtility.ToJson(now, true));
                unread = false;
            }
            catch (Exception e) { Debug.LogWarning("[Free Play] Couldn't write the bests: " + e.Message); }
        }

        private static Entry Find(string key) => Now.list.Find(e => e.slot == SaveManager.CurrentSlot && e.key == key);

        /// <summary>The best so far, or null.</summary>
        public static int? Best(string key) => Find(key)?.best;
        public static int Plays(string key) => Find(key)?.plays ?? 0;

        // This key must stay outside sport.valley:* because those records are times.
        public const string ValleyPoints = "points in sport.valley";
        /// <summary>...and the crash lane's own (a trial, its balls go in more easily).</summary>
        public const string LanePoints = "points in crash lane 1";

        public static int? WinterLeader(string key, bool fastest = false)
        {
            int? best = null;
            foreach (var e in Now.list)
                if (e.key == key && SaveManager.IsValidSlot(e.slot) &&
                    (!best.HasValue || (fastest ? e.best < best.Value : e.best > best.Value))) best = e.best;
            return best;
        }

        // The three save slots share a profile. Use their existing records so a deleted
        // slot vanishes automatically and opening the board never grants a second payout.
        public static string WinterRanks(string key, string mode, bool fastest)
        {
            var entries = Now.list.FindAll(e => e.key == key && SaveManager.IsValidSlot(e.slot));
            entries.Sort((a, b) =>
            {
                int order = fastest ? a.best.CompareTo(b.best) : b.best.CompareTo(a.best);
                return order != 0 ? order : a.slot.CompareTo(b.slot);
            });
            var lines = new List<string> { "LOCAL TOP 3  /  " + mode };
            int place = 0;
            for (int i = 0; i < entries.Count && i < 3; i++)
            {
                var row = entries[i];
                if (i == 0 || row.best != entries[i - 1].best) place = i + 1;
                string who = row.slot == SaveManager.CurrentSlot ? "YOU" : $"SLOT {row.slot}";
                string value = fastest ? $"{row.best / 60}:{row.best % 60:00}" : $"{row.best} PTS";
                lines.Add($"{place}.   {who}     {value}");
            }
            if (entries.Count == 0) lines.Add("Win to set the first record.");
            else if (entries.Count < 3) lines.Add("Play another slot to challenge.");
            return string.Join("\n", lines);
        }

        /// <summary>A try is over: the line about its best and medal for the results ("" when it isn't scored). Counts: what its
        /// medal goes by when that isn't the score; its best medal is kept beside it.</summary>
        public static string Note(AdventureSettings.Activity a, string key, int score, bool scored, int? counts = null)
        {
            RememberLast(a);
            if (!scored)
            {
                Write();
                return "";
            }
            var e = Find(key);
            bool first = e == null;
            if (first) Now.list.Add(e = new Entry { slot = SaveManager.CurrentSlot, key = key, best = score });
            bool better = first || (a.lowerIsBetter ? score < e.best : score > e.best);
            int was = e.best;
            if (better) e.best = score;
            e.plays++;
            Write();
            if (counts.HasValue) Most(MedalKey + a.id, MedalOf(a, counts.Value));
            string medal = Medal(a, counts ?? score);
            string line = better && !first ? "NEW BEST! Before: " + Say(a, was) : first ? "Your first one here." : "Best: " + Say(a, was);
            return medal.Length > 0 ? medal + "  " + line : line;
        }

        /// <summary>A number kept beside a game's best (the back road's metres): the most before this one (0: none), and the
        /// new most is kept. Key: not one that starts like a game's own.</summary>
        public static int Most(string key, int value)
        {
            var e = Find(key);
            int was = e?.best ?? 0;
            if (value <= was) return was;
            if (e == null) Now.list.Add(e = new Entry { slot = SaveManager.CurrentSlot, key = key });
            e.best = value;
            Write();
            return was;
        }

        /// <summary>What a card says of a game's best, whatever its difficulty ("BEST 42 POINTS"), or "".</summary>
        public static string BestLine(AdventureSettings.Activity a) => BestOf(a) is int best ? "BEST " + Say(a, best) : "";

        /// <summary>A game's best, whatever its difficulty, or null.</summary>
        public static int? BestOf(AdventureSettings.Activity a)
        {
            Entry found = null;
            foreach (var e in Now.list)
            {
                if (e.slot != SaveManager.CurrentSlot || (e.key != a.id && !e.key.StartsWith(a.id + ":", StringComparison.Ordinal))) continue;
                if (found == null || (a.lowerIsBetter ? e.best < found.best : e.best > found.best)) found = e;
            }
            return found?.best;
        }

        /// <summary>How a game was set up the last time (its own words), or "".</summary>
        public static string Setting(string id) => Value(Now.set, id) ?? "";

        public static void Setting(string id, string value)
        {
            if (Setting(id) == value) return;
            Put(Now.set, id, value);
            Write();
        }

        private static string Value(List<string> list, string key)
        {
            string head = SaveManager.CurrentSlot + ":" + key + "=";
            string found = list.Find(s => s.StartsWith(head, StringComparison.Ordinal));
            return found != null ? found.Substring(head.Length) : null;
        }

        private static void Put(List<string> list, string key, string value)
        {
            string head = SaveManager.CurrentSlot + ":" + key + "=";
            list.RemoveAll(s => s.StartsWith(head, StringComparison.Ordinal));
            list.Add(head + value);
        }

        public static string Say(AdventureSettings.Activity a, int score) =>
            a.unit == "time" ? $"{score / 60}:{score % 60:00}" : score + (string.IsNullOrEmpty(a.unit) ? "" : " " + a.unit);

        /// <summary>GOLD, SILVER, BRONZE or "" (Medals: bronze, silver, gold; all 0: none).</summary>
        public static string Medal(AdventureSettings.Activity a, int score) => MedalOf(a, score) switch
        {
            3 => "<color=#FFD54A>GOLD!</color>",
            2 => "<color=#D8E0EA>SILVER!</color>",
            1 => "<color=#E0A06A>BRONZE!</color>",
            _ => "",
        };

        /// <summary>3 gold, 2 silver, 1 bronze, 0 none.</summary>
        public static int MedalOf(AdventureSettings.Activity a, int score)
        {
            var m = a.medals;
            if (m == Vector3Int.zero) return 0;
            bool At(int mark) => a.lowerIsBetter ? score <= mark : score >= mark;
            return At(m.z) ? 3 : At(m.y) ? 2 : At(m.x) ? 1 : 0;
        }

        private const string MedalKey = "medal of ";

        /// <summary>The best medal ever won in a game: 3 gold, 2 silver, 1 bronze, 0 none.</summary>
        public static int BestMedal(AdventureSettings.Activity a) =>
            Find(MedalKey + a.id)?.best ?? (!WinterRangeSettings.IsRange(a.kind) && BestOf(a) is int best ? MedalOf(a, best) : 0);

        // ------------------------------------------------------------------------------------------------ Dreamland's way in

        // One entry a slot: Best holds a bit for each gate where a round was played to its end. That it's there also says the
        // slot's older records were looked through.
        private const string GatesKey = "gates played to the end";
        public const int AllGates = 0b111;

        // The games on the gates' list today. Not the retired ones, a warm-up, or the painting booth.
        private static bool CountsForGate(AdventureSettings.Activity a) => a != null && a.gate is >= 1 and <= 3 &&
            a.kind is AdventureSettings.Kind.RangeBow or AdventureSettings.Kind.RangeHammer or AdventureSettings.Kind.Arsenal or AdventureSettings.Kind.LastTower or
                AdventureSettings.Kind.BoxingArena or AdventureSettings.Kind.FightClub or AdventureSettings.Kind.WinterValley or AdventureSettings.Kind.SnowBowling;

        /// <summary>The gates this save has played a real round at (bits 1, 2, 4). 0 with no save picked.</summary>
        public static int GatesDone => Gates()?.best & AllGates ?? 0;

        // This save's entry; made once, from what the slot's records say of rounds before there was one. Null: no save is picked,
        // or the file can't be read now (nothing is written over it then).
        private static Entry Gates()
        {
            if (!SaveManager.IsLoaded || !SaveManager.IsValidSlot(SaveManager.CurrentSlot)) return null;
            var e = Find(GatesKey);
            if (e != null || unread) return e;
            int before = 0;
            for (int gate = 1; gate <= 3; gate++)
                if (PlayedBefore(gate)) before |= 1 << (gate - 1);
            Now.list.Add(e = new Entry { slot = SaveManager.CurrentSlot, key = GatesKey, best = before });
            Write();
            Debug.Log($"[Free Play] Slot {SaveManager.CurrentSlot}: gates played before, by its old records: {before}.");
            return e;
        }

        // An old record of this slot: the last game there, or a best with tries. (A last game may have been stopped early: it
        // counts all the same.)
        private static bool PlayedBefore(int gate)
        {
            string last = LastAt(gate);
            foreach (var a in AdventureSettings.I != null ? AdventureSettings.I.gates.list : Array.Empty<AdventureSettings.Activity>())
            {
                if (!CountsForGate(a) || a.gate != gate) continue;
                if (a.id == last || Now.list.Exists(e => e.slot == SaveManager.CurrentSlot && e.plays > 0 &&
                    (e.key == a.id || e.key.StartsWith(a.id + ":", StringComparison.Ordinal)))) return true;
            }
            return false;
        }

        /// <summary>Before a game is played: the slot's old records are looked through, if they never were.</summary>
        public static void SettleGates() => Gates();

        /// <summary>A round was played to its own end: its gate is kept at once. True: it was the last of the three.</summary>
        public static bool FinishGate(AdventureSettings.Activity a)
        {
            if (!CountsForGate(a) || !SaveManager.IsLoaded || !SaveManager.IsValidSlot(SaveManager.CurrentSlot)) return false;
            var e = Gates();
            if (e == null) Now.list.Add(e = new Entry { slot = SaveManager.CurrentSlot, key = GatesKey });
            int was = e.best;
            e.best |= 1 << (a.gate - 1);
            if (e.best == was) return false;
            Write();
            Debug.Log($"[Free Play] {a.id}: gate {a.gate} is played (gates {e.best} of {AllGates}).");
            return (e.best & AllGates) == AllGates;
        }

        private static void RememberLast(AdventureSettings.Activity a) => Put(Now.last, a.gate.ToString(), a.id);

        /// <summary>The last game played at a gate, or null.</summary>
        public static string LastAt(int gate) => Value(Now.last, gate.ToString());
    }
}
