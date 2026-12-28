using UnityEngine;

namespace Game.Coins
{
    /// <summary>The games that pay Clover Coins. Their names are in the wallets' files: never change them.</summary>
    public enum CoinGame { Archery, Hammer, Arena, Club, Valley, Bowling, Road, Arsenal, Tower }

    /// <summary>A game that can say what it earned, once it is really over.</summary>
    public interface ICoinGame
    {
        /// <summary>What it says at its end. Null: it isn't one to pay for (left, a warm-up, not finished).</summary>
        CoinClaim? Claim { get; }
    }

    /// <summary>What really happened in one finished game: the only thing coins are worked out from.</summary>
    public struct CoinClaim
    {
        public CoinGame game;
        /// <summary>For the log and the records: "peaceful", "battle", "1 lane".</summary>
        public string mode;
        /// <summary>0 Easy, 1 Hard, 2 Expert.</summary>
        public int level;
        /// <summary>Played to its real end (the bell, the last rack, the catch).</summary>
        public bool finished;
        /// <summary>Valid targets, knockdowns, balls in, rounds won, or metres.</summary>
        public int count;
        /// <summary>Fight Club: minutes with real boxing in them (0 to 3).</summary>
        public int minutes;
        public bool won, strike, spare;
        /// <summary>The run was helped along (the metres nobody steered for don't count): the metres that do.</summary>
        public int earned;
        /// <summary>The Back Road by itself, not a practice run (Knight's Endurance counts only those).</summary>
        public bool solo;
        /// <summary>Opened by a test button on somebody's own save: its metres don't count for the Knight's Endurance.</summary>
        public bool simulated;

        /// <summary>The two ways a Back Road run really ends (its Mode).</summary>
        public const string Caught = "caught", Stopped = "finished";

        // Only for the playtest log.
        public float active, wall;
        public int chances, hits;

        public static CoinClaim Range(CoinGame game, int targets, bool fullRound) => new() { game = game, count = targets, finished = fullRound };
        public static CoinClaim Arena(int level, bool won) => new() { game = CoinGame.Arena, level = level, won = won, finished = won };
        public static CoinClaim Club(int level, int kos, int minutes, bool fullBout) => new() { game = CoinGame.Club, level = level, count = kos, minutes = minutes, finished = fullBout };
        public static CoinClaim Rack(int balls, int of) => new() { game = CoinGame.Valley, mode = "peaceful", count = balls, won = balls >= of && of > 0, finished = balls >= of && of > 0 };
        public static CoinClaim Battle(bool won) => new() { game = CoinGame.Valley, mode = "battle", won = won, finished = won };
        public static CoinClaim Bowling(int roundsWon, bool allPlayed, bool strike, bool spare) => new() { game = CoinGame.Bowling, count = roundsWon, finished = allPlayed, strike = strike, spare = spare };
        public static CoinClaim Tower(int wavesCleared) => new() { game = CoinGame.Tower, count = wavesCleared, finished = true };
        public static CoinClaim Road(int metres, int earned, bool finished) => new() { game = CoinGame.Road, count = metres, earned = earned, finished = finished };
    }

    /// <summary>What a claim is worth, before the first-win bonus.</summary>
    public readonly struct CoinPay
    {
        /// <summary>The game's own coins, and what came on top of them (knockdowns, a strike, a spare).</summary>
        public readonly int Match, Extra;
        /// <summary>What the extra is called on the receipt ("KOs"), or "".</summary>
        public readonly string ExtraName;
        /// <summary>Nothing earned: one short line that helps the next time ("" when it earned something).</summary>
        public readonly string Tip;

        public int Total => Match + Extra;

        public CoinPay(int match, int extra, string extraName, string tip)
        {
            Match = match;
            Extra = extra;
            ExtraName = extraName ?? "";
            Tip = tip ?? "";
        }
    }

    /// <summary>The one place that turns a finished game into coins. No state, no scene: the same claim always gives the same.</summary>
    public static class CoinMath
    {
        public static CoinPay Work(CoinSettings set, in CoinClaim c)
        {
            if (set == null) return None("");
            // (Whatever a game says wrongly, never a negative number of coins.)
            int count = Mathf.Max(0, c.count), level = Mathf.Clamp(c.level, 0, 2);
            switch (c.game)
            {
                case CoinGame.Archery: return Medal(set.bowMarks, set.bowPays, count, c.finished);
                case CoinGame.Hammer: return Medal(set.hammerMarks, set.hammerPays, count, c.finished);
                case CoinGame.Arsenal: return Medal(set.arsenalMarks, set.arsenalPays, count, c.finished);
                case CoinGame.Arena:
                    return c.finished && c.won ? new CoinPay(Mathf.Max(0, set.arenaPays[level]), 0, "", "") : None("Beat the Champion to earn coins.");
                case CoinGame.Club:
                    if (!c.finished) return None("");
                    if (count < set.clubLeastKos) return None(set.clubLeastKos == 1 ? "One knockdown earns coins." : set.clubLeastKos + " knockdowns earn coins.");
                    if (c.minutes < set.clubLeastMinutes) return None($"Box in {set.clubLeastMinutes} of the 3 minutes to earn.");
                    // (A hair more: 2 x 1.5 must not come out as 2.9999.)
                    return new CoinPay(Mathf.Max(0, set.clubPays), Mathf.Clamp(Mathf.FloorToInt(count * set.clubWeights[level] + 0.0001f), 0, Mathf.Max(0, set.clubMostExtra)), "KOs", "");
                case CoinGame.Valley:
                    if (!c.finished || !c.won) return None(c.mode == "battle" ? "Beat the black ball to earn coins." : "");
                    return new CoinPay(Mathf.Max(0, c.mode == "battle" ? set.bossPays : set.rackPays), 0, "", "");
                case CoinGame.Bowling:
                {
                    if (!c.finished || set.bowlingPays == null || set.bowlingPays.Length == 0) return None("");
                    int pays = Mathf.Max(0, set.bowlingPays[Mathf.Clamp(count, 0, set.bowlingPays.Length - 1)]);
                    if (pays == 0) return None("Win one round to earn coins.");
                    int more = (c.strike ? Mathf.Max(0, set.strikePays) : 0) + (c.spare ? Mathf.Max(0, set.sparePays) : 0);
                    return new CoinPay(pays, more, c.strike && c.spare ? "Bonus" : c.strike ? "Strike" : "Spare", "");
                }
                case CoinGame.Tower:
                {
                    if (!c.finished) return None("");
                    // (The highest mark reached, never several.)
                    int pays = set.TowerCoins(count), least = Mathf.RoundToInt(set.towerWaves.x);
                    return pays > 0 ? new CoinPay(pays, 0, "", "") : None($"Clear {least} waves to earn coins.");
                }
                case CoinGame.Road:
                {
                    if (!c.finished) return None("");
                    // (Only metres the player worked for; never more than were run.)
                    int metres = Mathf.Min(count, Mathf.Max(0, c.earned));
                    int coins = RoadCoins(set, metres);
                    if (coins > 0) return new CoinPay(coins, 0, "", "");
                    int first = FirstMark(set);
                    return None(first <= 0 ? "" : count >= first ? "Steer or pick up candy to earn coins." : $"Coins from {first} metres.");
                }
                default: return None("");
            }
        }

        private static CoinPay None(string tip) => new(0, 0, "", tip);

        private static CoinPay Medal(Vector3Int marks, Vector3Int pays, int count, bool full)
        {
            if (!full) return None("");
            int coins = count >= marks.z ? pays.z : count >= marks.y ? pays.y : count >= marks.x ? pays.x : 0;
            return coins > 0 ? new CoinPay(coins, 0, "", "") : None($"Hit {marks.x} targets to earn coins.");
        }

        /// <summary>What this far on the road is worth: one mark, the furthest, never several together.</summary>
        public static int RoadCoins(CoinSettings set, int metres)
        {
            int coins = 0, last = 0, most = 0;
            foreach (var mark in set.road)
            {
                if (mark == null) continue;
                if (mark.metres > last) (last, most) = (mark.metres, mark.coins);
                if (metres >= mark.metres) coins = Mathf.Max(coins, mark.coins);
            }
            if (last > 0 && metres >= last && set.furtherMetres > 0) coins = most + (metres - last) / set.furtherMetres * Mathf.Max(0, set.furtherPays);
            return Mathf.Max(0, coins);
        }

        /// <summary>The next mark after this far, and what the run is worth there.</summary>
        public static (int metres, int coins) NextMark(CoinSettings set, int metres)
        {
            int next = int.MaxValue, last = 0;
            foreach (var mark in set.road)
            {
                if (mark == null) continue;
                last = Mathf.Max(last, mark.metres);
                if (mark.metres > metres) next = Mathf.Min(next, mark.metres);
            }
            if (next == int.MaxValue) next = last + ((metres - last) / Mathf.Max(1, set.furtherMetres) + 1) * Mathf.Max(1, set.furtherMetres);
            return (next, RoadCoins(set, next));
        }

        private static int FirstMark(CoinSettings set)
        {
            int first = 0;
            foreach (var mark in set.road)
                if (mark != null && mark.coins > 0 && (first == 0 || mark.metres < first)) first = mark.metres;
            return first;
        }
    }
}
