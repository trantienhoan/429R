using System.Collections.Generic;
using System.Linq;
using Game.Adventure;
using UnityEngine;

namespace Game.Tower
{
    /// <summary>
    /// The tower's own three best tries with each weapon, and the highest wave cleared with it. Kept beside the other bests of the
    /// slot (Free Play Bests), under names of its own: no other game's best, medal or lock looks at them.
    /// </summary>
    public static class TowerRecords
    {
        public struct Row
        {
            public int points, wave;
        }

        private static string TopId(string loadout) => "tower top " + loadout;
        private static string WaveId(string loadout) => "tower wave " + loadout;

        public static List<Row> Top(string loadout)
        {
            var rows = new List<Row>(4);
            foreach (string part in FreePlayBests.Setting(TopId(loadout)).Split(';'))
            {
                var two = part.Split(',');
                if (two.Length == 2 && int.TryParse(two[0], out int p) && int.TryParse(two[1], out int w)) rows.Add(new Row { points = p, wave = w });
            }
            return rows;
        }

        /// <summary>The highest wave ever cleared with it.</summary>
        public static int Wave(string loadout) => FreePlayBests.Best(WaveId(loadout)) ?? 0;

        /// <summary>One try is over: its place among the three (1-3), or 0. By points; the same points: the earlier one stays ahead.</summary>
        public static int Note(string loadout, int points, int wave)
        {
            if (wave > 0) FreePlayBests.Most(WaveId(loadout), wave);
            if (points <= 0) return 0;
            var rows = Top(loadout);
            int at = rows.FindIndex(r => points > r.points);
            if (at < 0) at = rows.Count;
            if (at >= 3) return 0;
            rows.Insert(at, new Row { points = points, wave = wave });
            FreePlayBests.Setting(TopId(loadout), string.Join(";", rows.Take(3).Select(r => r.points + "," + r.wave)));
            return at + 1;
        }
    }
}
