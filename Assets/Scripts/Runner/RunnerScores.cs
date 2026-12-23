using System;
using System.Collections.Generic;
using System.IO;
using Game.Saving;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The back road runner's scoreboard (user 2026-12-01: "a score system and global score board for this endless
    /// game. Mean any save can access to the scoreboard"). It's one file next to the save slots
    /// (Saves/&lt;Profile&gt;/Back_Road_Scores.json), not inside a slot, so all 3 saves share it. Each run on it says
    /// which save and level played it. Test profiles (_claude_test, the bot's) have their own folder, so tests never
    /// touch the player's board. Written the moment a run ends.
    /// </summary>
    public static class RunnerScores
    {
        /// <summary>One run.</summary>
        [Serializable]
        public class Entry
        {
            public int score;
            public int metres;
            public int candies;
            public int seconds;
            public int slot;
            public int level;
            public string playedAtUtc;
        }

        [Serializable]
        private class Board
        {
            public List<Entry> best = new();
        }

        /// <summary>How many runs the board keeps.</summary>
        public const int Kept = 10;

        private const string FileName = "Back_Road_Scores.json";
        // Runs that took a pick-up (Stage Trials > Runner): their own list, so the board compares like with like.
        private const string HelpedFileName = "Back_Road_Scores_Pickups.json";

        private static readonly List<Entry> best = new();
        // The save folder the board in memory was read from (another profile = read again).
        private static string readFrom;

        /// <summary>Raised when a run makes the board.</summary>
        public static event Action Changed;

        /// <summary>The file, in the current player's save folder (shared by their 3 slots).</summary>
        public static string FilePath => Path.Combine(SaveManager.SaveFolder, FileName);

        /// <summary>The best runs, best first.</summary>
        public static IReadOnlyList<Entry> Best
        {
            get
            {
                Read();
                return best;
            }
        }

        /// <summary>The best score so far (0: no run yet).</summary>
        public static int BestScore => Best.Count > 0 ? best[0].score : 0;

        /// <summary>The furthest run on the board, or of the runs with pick-ups (0: none yet).</summary>
        public static int BestMetres(bool helped = false)
        {
            IReadOnlyList<Entry> runs = helped ? Load(Path.Combine(SaveManager.SaveFolder, HelpedFileName)) : Best;
            int most = 0;
            foreach (var run in runs) most = Mathf.Max(most, run.metres);
            return most;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            best.Clear();
            readFrom = null;
            Changed = null;
        }

        /// <summary>
        /// Adds a run and writes the file: its place on the board (0 = the best), or -1 if it didn't make it. A run as
        /// good as one already there goes after it. Helped (a run with pick-ups): on its own list, never on the board.
        /// </summary>
        public static int Add(int score, int metres, int candies, int seconds, bool helped = false)
        {
            if (Game.Bonus.Practice.Refuse("score")) return -1;
            if (!helped) Read();
            var entry = new Entry
            {
                score = score,
                metres = metres,
                candies = candies,
                seconds = seconds,
                slot = SaveManager.CurrentSlot,
                level = Game.Leveling.PlayerLevel.Instance != null ? Game.Leveling.PlayerLevel.Instance.Level : 0,
                playedAtUtc = DateTime.UtcNow.ToString("o"),
            };
            int place = 0;
            if (helped)
            {
                var list = Load(Path.Combine(SaveManager.SaveFolder, HelpedFileName));
                while (place < list.Count && list[place].score >= entry.score) place++;
                if (place >= Kept) return -1;
                list.Insert(place, entry);
                if (list.Count > Kept) list.RemoveRange(Kept, list.Count - Kept);
                Write(HelpedFileName, list);
                return place;
            }
            while (place < best.Count && best[place].score >= entry.score) place++;
            if (place >= Kept) return -1;
            best.Insert(place, entry);
            if (best.Count > Kept) best.RemoveRange(Kept, best.Count - Kept);
            Write(FileName, best);
            Changed?.Invoke();
            return place;
        }

        // Reads the file once per save folder (a missing or broken file = an empty board).
        private static void Read()
        {
            string folder = SaveManager.SaveFolder;
            if (readFrom == folder) return;
            readFrom = folder;
            best.Clear();
            best.AddRange(Load(Path.Combine(folder, FileName)));
        }

        private static List<Entry> Load(string path)
        {
            var list = new List<Entry>();
            try
            {
                if (!File.Exists(path)) return list;
                var board = JsonUtility.FromJson<Board>(File.ReadAllText(path));
                if (board?.best == null) return list;
                foreach (var e in board.best)
                    if (e != null && list.Count < Kept) list.Add(e);
                list.Sort((a, b) => b.score.CompareTo(a.score));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Back Road] The scoreboard couldn't be read, it starts empty: " + e.Message);
            }
            return list;
        }

        private static void Write(string name, List<Entry> list)
        {
            try
            {
                Directory.CreateDirectory(SaveManager.SaveFolder);
                string path = Path.Combine(SaveManager.SaveFolder, name);
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(new Board { best = new List<Entry>(list) }, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Back Road] The scoreboard couldn't be written: " + e.Message);
            }
        }
    }
}
