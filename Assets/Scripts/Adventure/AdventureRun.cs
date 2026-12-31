using System;
using System.Collections.Generic;
using Game.Saving;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// What one run has decided so far, kept with the save slot (docs/429-Adventure-and-Gates.md P0): which run it is, its
    /// route, the variants and hats it committed to, its powers, a bonus still waiting for an answer, the rewards it paid, and
    /// the seed pieces at the last checkpoint. Only names (stable IDs), never object references. A save from before has none
    /// of it (Version 0): the pieces are then worked out from its checkpoint.
    /// What stays for good (items, level, unlocks, scores) is not in here.
    /// - A new run (the start, Re-Dream, beating the game): all of it goes, a new ID and a new seed number.
    /// - A reward won and not (all) in the pocket yet is owed: "room.storage=15/15" (what's left / all of it), until it's paid
    ///   (Wrap Pay). Only then is its key used up. A game over takes it along (Wrap Loss).
    /// - A game over back to a checkpoint: the powers go, as the candy points, gloves and armor do; what was decided and paid stays.
    /// </summary>
    public static class AdventureRun
    {
        [Serializable]
        public class Saved
        {
            // 0: a save from before this was kept.
            public int version;
            public string id = "";
            // "main", "gate1", "gate2", "gate3"; "" = not decided yet.
            public string route = "";
            public string room = "";
            // Picks this run's variants and offers (not the fights' luck).
            public int seed;
            // How many runs this slot has set out on (its route picked).
            public int runs;
            // "room=variant", in the order they were committed.
            public List<string> variants = new();
            // "offer=choice" (hats, candies).
            public List<string> choices = new();
            public List<string> powers = new();
            // The magic candies taken more than once, "chain=2" (Magic Candy Ranks). One that isn't in here has rank 1.
            public List<string> ranks = new();
            // Candy Finds: magic candies taken this run (ranks too), fights over since the last one, and one found and not eaten yet.
            public int gains, dry;
            public string lying = "";
            // Reward and one-time keys used up this run ("bonus.tower", "rest.heal").
            public List<string> settled = new();
            // Palm Colours: the stat sweets eaten this run, by kind (Candy_N), and the one in front (0: none; older saves: none).
            public List<Sweet> sweets = new();
            public int sweetLeader;
            // The bonus round earned and not answered yet: its offer's key ("" = none).
            public string pending = "";
            // The last runs' variants, newest first (fresh ones are preferred).
            public List<string> recent = new();
            // The seed pieces as they were at the checkpoint (Run Seed Pieces), and The_Seed itself.
            public List<string> pieces = new();
            public int gatePieces;
            public int bonusPieces;
            // The Seed Power at the checkpoint (older saves: 0, as it was then).
            public int seedPower;
            // Rewards won and not in the pocket yet, "key=left/all" (Wrap Pay; older saves: none).
            public List<string> owed = new();
            // Protect The Green (older saves: none of these). The level this run set out with + 1 (0: before there were any), and
            // the rooms that came in their changed form.
            public int challenge;
            public List<string> defends = new();
            // The slot's own choice for the next runs + 1 (0: the newest level), and how many levels there were then.
            public int wanted, wantedOf;
        }

        [Serializable]
        public struct Sweet
        {
            public int kind, count;
        }

        private const int CurrentVersion = 1;
        private const int RecentKept = 12;

        private static Saved now = new();

        /// <summary>Something here changed, so the save is written soon.</summary>
        public static event Action Changed;
        /// <summary>It's another run now, or another one's data was read: whatever shows it looks again.</summary>
        public static event Action Reloaded;
        /// <summary>A magic candy was just taken (its ID): the same run goes on, nothing it has is set back.</summary>
        public static event Action<string> PowerAdded;
        /// <summary>One the run had already was taken again (its ID): it's a rank higher now.</summary>
        public static event Action<string> PowerRaised;

        /// <summary>A magic candy goes no higher than this.</summary>
        public const int MostRank = 3;

        public static string Id => now.id;
        public static string Route => now.route;
        public static string Room => now.room;
        public static int Seed => now.seed;
        /// <summary>This run is the slot's first one.</summary>
        public static bool FirstRun => now.runs <= 1;
        public static int Runs => now.runs;
        public static string Pending => now.pending;
        public static IReadOnlyList<string> Powers => now.powers;
        public static IReadOnlyList<string> Recent => now.recent;
        public static IReadOnlyList<string> Variants => now.variants;
        /// <summary>The level this run set out with (Green Challenge), or -1: not out yet, or a run from before the levels.</summary>
        public static int Challenge => now.challenge - 1;
        public static int DefenceRooms => now.defends.Count;
        public static bool Defends(string room) => now.defends.Contains(room);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            now = new Saved();
            Changed = null;
            Reloaded = null;
            PowerAdded = null;
            PowerRaised = null;
            Checkpoints.RunStarted -= OnRunStarted;
            Checkpoints.RunStarted += OnRunStarted;
        }

        // Also raised at a game over that goes back to a checkpoint: the same run then.
        private static void OnRunStarted()
        {
            if (string.IsNullOrEmpty(Checkpoints.Current)) NewRun();
            else
            {
                now.powers.Clear();
                now.ranks.Clear();
                now.lying = "";
                now.sweets.Clear();
                now.sweetLeader = 0;
                // (A choice that was earned and never made is gone with them.)
                foreach (var (earned, board) in new[] { ("find.thief", "candy.thief"), ("find.mini", "candy.mini") })
                    if (now.settled.Contains(earned) && !now.settled.Contains(board)) now.settled.Add(board);
                now.pending = "";
                RunSeedPieces.LosePower();
                Tell();
                Reloaded?.Invoke();
            }
        }

        private static void NewRun()
        {
            foreach (string s in now.owed) Debug.LogWarning($"[Wraps] A new run starts with this still owed from the last one: {s}.");
            var recent = now.recent;
            for (int i = now.variants.Count - 1; i >= 0; i--) recent.Insert(0, now.variants[i]);
            if (recent.Count > RecentKept) recent.RemoveRange(RecentKept, recent.Count - RecentKept);
            now = new Saved { version = CurrentVersion, id = NewId(), seed = NewSeed(), runs = now.runs, recent = recent, wanted = now.wanted, wantedOf = now.wantedOf };
            Tell();
            Reloaded?.Invoke();
        }

        private static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 8);
        private static int NewSeed() => Guid.NewGuid().GetHashCode() & 0x7fffffff;

        private static bool Refused(string what) => Game.Bonus.Practice.Refuse("run " + what);
        private static void Tell() => Changed?.Invoke();

        /// <summary>Writes the slot now: a choice and what it changed go into the save together.</summary>
        public static void SaveNow()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.SaveNow();
        }

        public static void SetRoute(string route)
        {
            if (now.route == route || Refused("route")) return;
            if (now.route == "")
            {
                now.challenge = GreenChallenge.Next + 1;
                now.runs++;
            }
            now.route = route;
            Tell();
        }

        public static void SetRoom(string room)
        {
            if (now.room == room || Refused("room")) return;
            now.room = room;
            Tell();
        }

        /// <summary>The level for the next run: the slot's choice, or the newest (also when there's a new one since the choice).</summary>
        public static int WantedChallenge(int most) => now.wanted <= 0 || most > now.wantedOf ? most : Mathf.Min(now.wanted - 1, most);

        public static void WantChallenge(int level, int most)
        {
            if ((now.wanted == level + 1 && now.wantedOf == most) || Refused("level")) return;
            now.wanted = level + 1;
            now.wantedOf = most;
            Tell();
        }

        /// <summary>This room comes in its changed form, for the rest of the run.</summary>
        public static void SetDefends(string room)
        {
            if (now.defends.Contains(room) || Refused("defence")) return;
            now.defends.Add(room);
            Tell();
        }

        // ------------------------------------------------------------------------------------------------ one-time keys

        public static bool IsSettled(string key) => now.settled.Contains(key);

        /// <summary>Uses up a one-time key: true the first time this run, false ever after.</summary>
        public static bool Settle(string key)
        {
            if (string.IsNullOrEmpty(key) || now.settled.Contains(key) || Refused("reward")) return false;
            now.settled.Add(key);
            if (now.pending == key) now.pending = "";
            Tell();
            return true;
        }

        /// <summary>A key used up a moment ago whose reward went nowhere: it can be paid again (Wrap Pay only).</summary>
        internal static void Unsettle(string key)
        {
            if (now.settled.Remove(key)) Tell();
        }

        // ------------------------------------------------------------------------------------------------ owed rewards

        public static bool OwesAny => now.owed.Count > 0;
        /// <summary>The keys of the rewards still owed (a copy).</summary>
        public static List<string> OwedKeys => now.owed.ConvertAll(s => s.Substring(0, s.LastIndexOf('=')));

        /// <summary>What's still owed of this reward (0: nothing), and how much all of it was.</summary>
        public static int Owed(string key, out int all)
        {
            all = 0;
            string[] two = Read(now.owed, key)?.Split('/');
            if (two == null || two.Length != 2 || !int.TryParse(two[0], out int left) || !int.TryParse(two[1], out all)) return 0;
            return Mathf.Max(0, left);
        }

        /// <summary>Won, but not (all) in the pocket: kept with this run until it is. Left 0: nothing is owed any more.</summary>
        internal static void Owe(string key, int left, int all)
        {
            if (Read(now.owed, key) == (left > 0 ? $"{left}/{all}" : null)) return;
            // (Taken instead of a bonus round: that question is answered.)
            if (left > 0 && now.pending == key) now.pending = "";
            now.owed.RemoveAll(s => s.StartsWith(key + "=", StringComparison.Ordinal));
            if (left > 0) now.owed.Add($"{key}={left}/{all}");
            Tell();
        }

        /// <summary>The run is lost: what it still owed goes with it (Checkpoints, after a last try to pay it).</summary>
        internal static void ForgetOwed(string why)
        {
            if (now.owed.Count == 0) return;
            foreach (string s in now.owed) Debug.LogWarning($"[Wraps] {why}: still owed, and lost with the run: {s}.");
            now.owed.Clear();
            Tell();
        }

        /// <summary>A bonus was earned and is being offered: kept until it's settled, also over a quit.</summary>
        public static void SetPending(string key)
        {
            key ??= "";
            if (now.pending == key || (key != "" && now.settled.Contains(key)) || Refused("offer")) return;
            now.pending = key;
            Tell();
        }

        // ------------------------------------------------------------------------------------------------ variants, choices, powers

        /// <summary>The variant this run committed to for a room, or null.</summary>
        public static string VariantOf(string room) => Read(now.variants, room);
        public static void SetVariant(string room, string variant) => Write(now.variants, room, variant, "variant");
        public static string ChoiceOf(string offer) => Read(now.choices, offer);
        public static void SetChoice(string offer, string choice) => Write(now.choices, offer, choice, "choice");

        private static string Read(List<string> list, string key)
        {
            foreach (string s in list)
                if (s.StartsWith(key + "=", StringComparison.Ordinal)) return s.Substring(key.Length + 1);
            return null;
        }

        private static void Write(List<string> list, string key, string value, string what)
        {
            if (Read(list, key) == value || Refused(what)) return;
            list.RemoveAll(s => s.StartsWith(key + "=", StringComparison.Ordinal));
            if (value != null) list.Add(key + "=" + value);
            Tell();
        }

        public static bool HasPower(string id) => now.powers.Contains(id);

        public static bool AddPower(string id)
        {
            if (string.IsNullOrEmpty(id) || now.powers.Contains(id) || Refused("power")) return false;
            now.powers.Add(id);
            Gained();
            Tell();
            PowerAdded?.Invoke(id);
            return true;
        }

        /// <summary>How often this run took it: 0 (not yet) to 3. What counts in play is Run Powers' Rank Of.</summary>
        public static int RankOf(string id) =>
            !now.powers.Contains(id) ? 0 : int.TryParse(Read(now.ranks, id), out int rank) ? Mathf.Clamp(rank, 1, MostRank) : 1;

        /// <summary>One it has already, a rank higher (never past Most). False: it isn't there, or it's as high as it goes.</summary>
        public static bool RaisePower(string id, int most)
        {
            int rank = RankOf(id);
            if (rank < 1 || rank >= Mathf.Min(most, MostRank) || Refused("power")) return false;
            now.ranks.RemoveAll(s => s.StartsWith(id + "=", StringComparison.Ordinal));
            now.ranks.Add($"{id}={rank + 1}");
            Gained();
            Tell();
            PowerRaised?.Invoke(id);
            return true;
        }

        private static void Gained()
        {
            now.gains++;
            now.dry = 0;
        }

        /// <summary>Candy Finds: magic candies taken this run, fights over since the last one, and the one found and not eaten ("" = none).</summary>
        public static int Gains => now.gains;
        public static int Dry => now.dry;
        public static string Lying => now.lying;

        /// <summary>Rooms where a bug, a fat one or a barrel's spider left one this run.</summary>
        public static int Drops()
        {
            int n = 0;
            foreach (string s in now.settled) if (s.StartsWith(FindBook.Dropped, StringComparison.Ordinal)) n++;
            return n;
        }

        public static void SetLying(string id)
        {
            if (now.lying == id || Refused("find")) return;
            now.lying = id;
            Tell();
        }

        /// <summary>A fight is over, once a run for each room.</summary>
        public static void CountDry(string key)
        {
            if (!Settle(key)) return;
            now.dry++;
            Tell();
        }

        // ------------------------------------------------------------------------------------------------ the sweets eaten

        /// <summary>The kind of stat sweet (Candy_N) eaten most this run; 0: none yet. One that only draws level isn't in front.</summary>
        public static int SweetLeader => now.sweetLeader;

        public static int SweetsEaten(int kind)
        {
            foreach (var s in now.sweets) if (s.kind == kind) return s.count;
            return 0;
        }

        /// <summary>One more of this kind was eaten (Eaten Candies). False: it doesn't count.</summary>
        public static bool AddSweet(int kind)
        {
            if (!Game.Inventory.CandyKinds.InGame(kind) || Refused("sweet")) return false;
            int at = -1;
            for (int i = 0; i < now.sweets.Count; i++) if (now.sweets[i].kind == kind) at = i;
            var sweet = new Sweet { kind = kind, count = at < 0 ? 1 : now.sweets[at].count + 1 };
            if (at < 0) now.sweets.Add(sweet);
            else now.sweets[at] = sweet;
            if (sweet.count > SweetsEaten(now.sweetLeader)) now.sweetLeader = kind;
            Tell();
            return true;
        }

        // From a save: only kinds in the game, once each. The one in front stays in front while nothing has more; else the lowest number.
        private static void CheckSweets()
        {
            now.sweets ??= new List<Sweet>();
            for (int i = now.sweets.Count - 1; i >= 0; i--)
            {
                var s = now.sweets[i];
                if (s.count <= 0 || !Game.Inventory.CandyKinds.InGame(s.kind) || now.sweets.FindIndex(o => o.kind == s.kind) < i) now.sweets.RemoveAt(i);
            }
            int most = 0;
            foreach (var s in now.sweets) most = Mathf.Max(most, s.count);
            if (most > 0 && SweetsEaten(now.sweetLeader) == most) return;
            now.sweetLeader = 0;
            foreach (int kind in Game.Inventory.CandyKinds.Numbers)
                if (most > 0 && now.sweetLeader == 0 && SweetsEaten(kind) == most) now.sweetLeader = kind;
        }

        // ------------------------------------------------------------------------------------------------ the save

        /// <summary>For the save. Dying: as a game over would leave it (Checkpoints.IsDying): nothing is owed any more.</summary>
        public static Saved ToSaveData(bool dying = false)
        {
            if (now.version == 0) StartKeeping();
            var copy = JsonUtility.FromJson<Saved>(JsonUtility.ToJson(now));
            if (dying) copy.owed.Clear();
            RunSeedPieces.Write(copy);
            return copy;
        }

        // (A slot that had nothing of this yet: the run it's in counts as this one.)
        private static void StartKeeping()
        {
            now.version = CurrentVersion;
            if (now.id == "") now.id = NewId();
            if (now.seed == 0) now.seed = NewSeed();
        }

        /// <summary>A slot was read (null: an empty one). Checkpoint: where it goes on from ("" = the start).</summary>
        public static void LoadSaveData(Saved saved, string checkpoint)
        {
            now = saved != null ? JsonUtility.FromJson<Saved>(JsonUtility.ToJson(saved)) : new Saved();
            now.variants ??= new List<string>();
            now.choices ??= new List<string>();
            now.powers ??= new List<string>();
            now.ranks ??= new List<string>();
            now.lying ??= "";
            // (A save from before Gains: what it has was taken once each.)
            now.gains = Mathf.Max(now.gains, now.powers.Count);
            now.settled ??= new List<string>();
            now.recent ??= new List<string>();
            now.pieces ??= new List<string>();
            now.owed ??= new List<string>();
            now.defends ??= new List<string>();
            now.owed.RemoveAll(s => string.IsNullOrEmpty(s) || s.LastIndexOf('=') <= 0);
            now.pending ??= "";
            CheckSweets();
            bool old = now.version == 0;
            // At the very start (nothing reached yet, or the boss was left: Re-Dream): a fresh run.
            if (string.IsNullOrEmpty(checkpoint))
            {
                // (What it still owed is paid first: the Wraps are read by now, and all of it is written together.)
                WrapPay.PayOwed("the save's last run");
                NewRun();
                return;
            }
            // (An old save past its first checkpoint: not a new player.)
            if (old) now.runs = 2;
            StartKeeping();
            RunSeedPieces.Read(now, old ? checkpoint : null);
            Reloaded?.Invoke();
        }

        /// <summary>For tests: a copy of it all.</summary>
        public static string Dump() => JsonUtility.ToJson(ToSaveData());
    }
}
