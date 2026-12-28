using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Game.Coins
{
    /// <summary>
    /// For balancing the coins: one line per finished or left game in Playtest/Clover_Coins.csv, next to the Saves folder.
    /// Only in the Editor, in development builds, and in a build with the file playtest_log.txt beside the game (PC VR Build puts
    /// it there; it stays out of an upload to Steam). No player, no slot, nothing is sent anywhere.
    /// </summary>
    public static class CoinLog
    {
        private const string Header = "when,game,mode,level,result,won,count,minutes,chances,hits,active_s,wall_s,coins,first_win,coins_per_active_min";

        public static string FilePath => Path.Combine(Application.persistentDataPath, "Playtest", "Clover_Coins.csv");

        private static bool? asked;
        private static bool Asked => asked ??= File.Exists(Path.Combine(Application.dataPath, "..", Ask));

        /// <summary>This file beside the game turns the log on in a normal build.</summary>
        public const string Ask = "playtest_log.txt";

        /// <summary>Somebody is testing: the Editor, a development build, or a build with that file beside it.</summary>
        public static bool Playtest => Debug.isDebugBuild || Asked;

        private static bool On => Playtest && CoinSettings.I != null && CoinSettings.I.log;

        public static void Write(in CloverWallet.Receipt receipt)
        {
            if (!On || receipt.Status is CloverWallet.Status.Refused or CloverWallet.Status.Already) return;
            var c = receipt.Claim;
            // (Written for its metres alone: for the coins that is a run that earned nothing; with them switched off, no line.)
            if (!CoinSettings.I.Pays(c.game)) return;
            var how = receipt.OnlyMetres ? CloverWallet.Status.Nothing : receipt.Status;
            int coins = receipt.Match + receipt.Extra;
            float active = c.active > 0f ? c.active : c.wall;
            Line(c.game.ToString(), c.mode ?? "", c.level.ToString(), how.ToString(), c.won ? "1" : "0", c.count.ToString(), c.minutes.ToString(),
                c.chances.ToString(), c.hits.ToString(), F(c.active), F(c.wall), coins.ToString(), receipt.First.ToString(), active > 1f ? F(coins / active * 60f) : "");
        }

        /// <summary>Left before its end: no coins, but its time counts in coins a minute over all tries.</summary>
        public static void Left(string game, float wall)
        {
            if (On) Line(game, "", "", "Left", "0", "", "", "", "", "", F(wall), "0", "0", "0");
        }

        private static string F(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);

        private static void Line(params string[] cells)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                if (!File.Exists(FilePath)) File.WriteAllText(FilePath, Header + "\n");
                File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "," + string.Join(",", cells) + "\n");
            }
            catch (Exception e) { Debug.LogWarning($"[Clover Coins] The playtest log couldn't be written ({e.Message})."); }
        }
    }
}
