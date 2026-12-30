using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Game.Bonus;
using Game.Combat;
using Game.Enemies;
using Game.Saving;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Adventure
{
    /// <summary>What can give a magic candy besides the three boards after rooms 1 to 3.</summary>
    public enum FindFrom { Bug, Fat, Barrel, Thief, MiniBoss, Secret, Tree }

    /// <summary>
    /// The rules of the finds (GPT's brief of 2026-12-30, part 5), with no scene in them: the game plays by them and so does the
    /// simulation. Never more in a run than Most A Run, the boards still to come counted in; one lies there at a time; bugs, fat
    /// ones and barrels share one a room and two a run; everything else once a run.
    /// </summary>
    public class FindBook
    {
        public const string Dropped = "find.room.";

        /// <summary>Magic candies taken, ranks too; boards still to come; choices earned and not made yet; fights since the last one.</summary>
        public int gains, boards, owed, dry;
        /// <summary>One lies somewhere, or was left behind.</summary>
        public bool lying;
        public Predicate<string> used;
        public Action<string> use;
        public Func<int> drops;

        public static string KeyOf(FindFrom from) => from switch
        {
            FindFrom.Thief => "find.thief", FindFrom.MiniBoss => "find.mini", FindFrom.Secret => "find.secret", FindFrom.Tree => "find.tree", _ => null,
        };

        public bool Fits(AdventureSettings.Finds set) => gains + boards + owed + (lying ? 1 : 0) < set.mostARun;

        /// <summary>The next bug beaten gives one for sure.</summary>
        public bool Sure(AdventureSettings.Finds set) => set.dryRooms > 0 && dry >= set.dryRooms;

        /// <summary>Does it give one? Luck: 0 to 1, small = lucky. Yes uses up what it has to.</summary>
        public bool Try(AdventureSettings.Finds set, FindFrom from, string room, float luck)
        {
            if (!set.on || !set.Has(from) || string.IsNullOrEmpty(room)) return false;
            string key = KeyOf(from);
            if (key == null)
            {
                if (lying || !Fits(set) || used(Dropped + room)) return false;
                bool sure = Sure(set);
                if (!sure && (drops() >= set.dropsARun || luck >= set.ChanceOf(from))) return false;
                use(Dropped + room);
                return true;
            }
            if (used(key) || !Fits(set)) return false;
            // (The secret room is asked once, whatever it says.)
            if (from == FindFrom.Secret && lying) return false;
            use(key);
            return luck < set.ChanceOf(from);
        }
    }

    /// <summary>
    /// Magic candies from more places than the three boards (a trial, off: Adventure Settings, Finds): now and then from a beaten
    /// bug, a fat one or a barrel's spider, from the secret room, from the Candy Thief, the first mini boss and a tree that
    /// stood by the Knight. Found ones lie on the floor, to grab and eat; earned ones are a board, once it's quiet; the tree's
    /// goes to the hands by itself, before the giant. Which ones, and whether, is the run's own number's say, so a save read
    /// again changes nothing. One that isn't taken comes again in the next room.
    /// </summary>
    public class CandyFinds : MonoBehaviour
    {
        public static CandyFinds Instance { get; private set; }

        /// <summary>For tests: what came from where this Play.</summary>
        public static readonly List<string> Log = new();

        private static AdventureSettings.Finds Set => AdventureSettings.I.finds;
        private static bool On => AdventureSettings.On && AdventureSettings.I.powers.on && Set.on;

        private readonly Dictionary<string, int> asked = new();
        private FindBook book;
        private MagicCandy candy;
        private CandyChoice choice;
        private string choiceKey = "", room = "";
        private float quietSince, nextLook, roomSince;
        private int seen;

        public MagicCandy Candy => candy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            Log.Clear();
        }

        /// <summary>Makes it (Adventure Flow). It listens always and does something only while it's on.</summary>
        public static void Begin(GameObject on)
        {
            if (Instance == null) Instance = on.AddComponent<CandyFinds>();
        }

        private void OnEnable()
        {
            EnemyHitDamage.Died += OnDied;
            FatPumpkin.Broke += OnFat;
            SpiderBrain.Started += OnStarted;
            HutongGames.PlayMaker.Actions.GiantSmash.TreeSaved += OnTree;
            AdventureRun.Reloaded += Forget;
        }

        private void OnDisable()
        {
            EnemyHitDamage.Died -= OnDied;
            FatPumpkin.Broke -= OnFat;
            SpiderBrain.Started -= OnStarted;
            HutongGames.PlayMaker.Actions.GiantSmash.TreeSaved -= OnTree;
            AdventureRun.Reloaded -= Forget;
            if (Instance == this) Instance = null;
        }

        private void Forget()
        {
            asked.Clear();
            seen = 0;
            choice?.Close();
            choice = null;
            if (candy != null) Destroy(candy.gameObject);
            candy = null;
        }

        // ------------------------------------------------------------------------------------------------ the run as the rules see it

        /// <summary>The room the player fights in now (Room Plan's name for it), or null: no room, a gate, a special stage.</summary>
        public static string RoomNow()
        {
            if (AdventureRun.Route != "main" || RunPowers.Asleep || Checkpoints.IsDying || Checkpoints.IsGameOver) return null;
            return KnightArmorHunt.RoomOf(GameStages.ActiveState()) switch
            {
                KnightArmorHunt.Storage => RoomPlan.Storage, KnightArmorHunt.Bedroom => RoomPlan.Bedroom,
                KnightArmorHunt.LivingRoom => RoomPlan.Living, KnightArmorHunt.Playroom => RoomPlan.Playroom, _ => null,
            };
        }

        private static readonly (FindFrom from, string board)[] Earns = { (FindFrom.Thief, "thief"), (FindFrom.MiniBoss, "mini") };

        /// <summary>This run's book, as it is now.</summary>
        public FindBook Book()
        {
            book ??= new FindBook { used = AdventureRun.IsSettled, use = key => AdventureRun.Settle(key), drops = AdventureRun.Drops };
            book.gains = AdventureRun.Gains;
            book.dry = AdventureRun.Dry;
            book.lying = AdventureRun.Lying != "";
            book.boards = 0;
            for (int i = 1; i <= 3; i++) if (!AdventureRun.IsSettled("candy." + i)) book.boards++;
            book.owed = 0;
            foreach (var (from, board) in Earns) if (AdventureRun.IsSettled(FindBook.KeyOf(from)) && !AdventureRun.IsSettled("candy." + board)) book.owed++;
            return book;
        }

        // The run's own number says it: the same bug of the same room says the same after a quit.
        private float Luck(string where, FindFrom from)
        {
            string key = where + "." + from;
            asked.TryGetValue(key, out int n);
            asked[key] = n + 1;
            return RoomPlan.Roll(AdventureRun.Seed, $"find.{key}.{n}");
        }

        /// <summary>The candy a find is, or null: the run can take none any more.</summary>
        public static string Which(string way)
        {
            var can = new List<string>();
            foreach (var p in AdventureSettings.I.powers.list) if (p.on && RunPowers.CanTake(p.id)) can.Add(p.id);
            return can.Count == 0 ? null : can[Mathf.Min(can.Count - 1, (int)(RoomPlan.Roll(AdventureRun.Seed, $"find.{way}.{AdventureRun.Gains}") * can.Count))];
        }

        private static void Say(string what)
        {
            Log.Add(what);
            Debug.Log("[Candy Finds] " + what);
        }

        // ------------------------------------------------------------------------------------------------ what gives one

        private void OnDied(EnemyHitDamage thing)
        {
            if (!On || thing == null || thing.IsFurniture || !thing.KilledByPlayer) return;
            string here = RoomNow();
            if (here == null) return;
            var bug = thing.GetComponentInParent<SpiderBrain>();
            if (bug == null) return;
            var at = thing.BodyCenter;
            if (bug.TryGetComponent(out CandyThief thief))
            {
                if (thief.Caught()) Earned(FindFrom.Thief, here);
                return;
            }
            // (What a boss calls comes without end: nothing from those.)
            if (bug.IsBossMinion || bug.IsCalledMinion) return;
            if (bug.IsBoss) StartCoroutine(MiniBossGone(bug, here));
            else Found(SpiderBarrelDirector.Instance != null && SpiderBarrelDirector.Instance.Spider == bug ? FindFrom.Barrel : FindFrom.Bug, here, at);
        }

        // (A moment later: one that comes back to life, green, isn't beaten yet.)
        private IEnumerator MiniBossGone(SpiderBrain bug, string here)
        {
            yield return new WaitForSeconds(0.4f);
            if (here != RoomNow()) yield break;
            foreach (var other in SpiderBrain.All)
                if (other != null && other != bug && other.IsBoss && !other.IsBossMinion && !other.IsCalledMinion && EnemyWave.IsAlive(other.gameObject)) yield break;
            Earned(FindFrom.MiniBoss, here);
        }

        private void OnFat(FatPumpkin fat)
        {
            if (!On || fat == null || fat.noReward || RoomNow() is not { } here) return;
            Found(FindFrom.Fat, here, fat.transform.position + Vector3.up * 0.3f);
        }

        /// <summary>The secret room's pumpkin was broken (Secret Room).</summary>
        public void SecretFound(Vector3 at)
        {
            if (On && RoomNow() is { } here) Found(FindFrom.Secret, here, at);
        }

        private void OnTree(GameObject tree)
        {
            if (!On || AdventureRun.Route != "main" || RunPowers.Asleep || !Book().Try(Set, FindFrom.Tree, "tree", 0f)) return;
            string id = Which("tree");
            if (id == null || !RunPowers.Give(id)) return;
            AdventureRun.SaveNow();
            Say($"the tree gives {id}");
            var head = Camera.main != null ? Camera.main.transform.position : Vector3.up;
            TrialSound.Play(AdventureSettings.I.powers.takenSound, head, 0.8f);
            RunPowers.ShowOnHands(id);
        }

        private void Found(FindFrom from, string here, Vector3 at)
        {
            string id = Which("which");
            if (id == null) return;
            var now = Book();
            bool sure = now.Sure(Set);
            if (!now.Try(Set, from, here, Luck(here, from))) return;
            AdventureRun.SetLying(id);
            Say($"{here}: {id} from {from}{(sure ? " (for sure)" : "")}");
            Lay(id, at);
        }

        private void Earned(FindFrom from, string here)
        {
            if (Which("which") == null || !Book().Try(Set, from, here, 0f)) return;
            Say($"{here}: a choice from {from}");
        }

        /// <summary>A room's fight is over (Adventure Flow).</summary>
        public static void RoomDone(string which)
        {
            if (On) AdventureRun.CountDry("find.done." + which);
        }

        // ------------------------------------------------------------------------------------------------ the thief

        // The room he comes to, and which of its bugs he is, are the run's own number's say.
        private void OnStarted(SpiderBrain bug)
        {
            if (!On || !Set.thief || RoomNow() is not { } here || AdventureRun.IsSettled("find.thief.came") || !Book().Fits(Set)) return;
            if (here != (RoomPlan.Roll(AdventureRun.Seed, "find.thief.room") < 0.5f ? RoomPlan.Bedroom : RoomPlan.Living)) return;
            if (bug.IsBoss || bug.IsBossMinion || bug.IsCalledMinion || bug.IsAnomaly || bug.IsKamikaze || bug.IsRare || bug.IsRarePending || bug.GoesForThings || bug.IsMerged) return;
            if (SpiderBarrelDirector.Instance != null && SpiderBarrelDirector.Instance.Spider == bug) return;
            if (seen++ < (int)(RoomPlan.Roll(AdventureRun.Seed, "find.thief.which") * 3f)) return;
            AdventureRun.Settle("find.thief.came");
            CandyThief.PutOn(bug, Set);
            Say($"{here}: the Candy Thief is {bug.name}");
        }

        // ------------------------------------------------------------------------------------------------ giving it

        private void Lay(string id, Vector3 at)
        {
            if (candy != null) Destroy(candy.gameObject);
            var power = AdventureSettings.I.powers.Find(id);
            // On floor the player can walk to.
            var head = Camera.main != null ? Camera.main.transform.position : at;
            if (!Reaches(at, head, out var spot)) Reaches(head + Vector3.ProjectOnPlane(Camera.main != null ? Camera.main.transform.forward : Vector3.forward, Vector3.up).normalized, head, out spot);
            candy = MagicCandy.Make(power, spot + Vector3.up * Set.height, Set);
        }

        private static bool Reaches(Vector3 at, Vector3 head, out Vector3 spot)
        {
            spot = at;
            if (!NavMesh.SamplePosition(head + Vector3.down * 0.7f, out var from, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(at, out var to, 2.5f, NavMesh.AllAreas)) return false;
            // (Not against a wall: a step in from the edge.)
            if (NavMesh.FindClosestEdge(to.position, out var edge, NavMesh.AllAreas) && edge.distance < 0.35f && NavMesh.SamplePosition(to.position + edge.normal * 0.35f, out var in_, 0.3f, NavMesh.AllAreas)) to = in_;
            spot = to.position;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private void Update()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.25f;
            string here = On ? RoomNow() : null;
            if (here != room)
            {
                room = here;
                seen = 0;
                asked.Clear();
                quietSince = roomSince = Time.time;
            }
            // (Another board took its place, or bugs came: it's owed still, and comes again.)
            if (choice != null && (choice.Over || !choice.IsOpen || here == null || Bugs()))
            {
                if (!choice.Over) choice.Close();
                choice = null;
            }
            if (here == null) return;
            if (!Quiet()) quietSince = Time.time;
            if (candy == null && AdventureRun.Lying != "" && Time.time - roomSince > 2f && Time.time - quietSince > 1f)
            {
                string id = RunPowers.CanTake(AdventureRun.Lying) ? AdventureRun.Lying : Which("which");
                AdventureRun.SetLying(id ?? "");
                if (id != null)
                {
                    Say($"{here}: {id}, left behind, lies there again");
                    Lay(id, Camera.main.transform.position + Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized * 1.2f);
                }
            }
            if (choice != null || ChoiceBoard.IsOpen || Time.time - quietSince < Set.quietSeconds) return;
            foreach (var (from, board) in Earns)
            {
                if (!AdventureRun.IsSettled(FindBook.KeyOf(from)) || !CandyChoice.Waits("candy." + board)) continue;
                choice = new CandyChoice("candy." + board);
                Say($"{here}: the board for {from}");
                break;
            }
        }

        // No bug alive, and the player isn't led along a path.
        private static bool Quiet()
        {
            if (Time.timeScale == 0f || GameStages.ActiveState().StartsWith("Green Path", StringComparison.Ordinal) || GameStages.ActiveState().StartsWith("Boss Escape", StringComparison.Ordinal)) return false;
            return !Bugs();
        }

        private static bool Bugs()
        {
            foreach (var bug in SpiderBrain.All) if (bug != null && EnemyWave.IsAlive(bug.gameObject)) return true;
            return false;
        }

        // ------------------------------------------------------------------------------------------------ the simulation

        /// <summary>How the players of the simulation do (guesses, and said to be).</summary>
        [Serializable]
        public struct Player
        {
            public float beats, catchesThief, findsSecret, savesTree, optional;
            public static Player Good => new() { beats = 1f, catchesThief = 0.6f, findsSecret = 0.5f, savesTree = 0.7f, optional = 1f };
        }

        /// <summary>
        /// This many whole runs at one Defence level, by the live rules and the live rooms (their variants, their waves): how many
        /// magic candies each gets. Rows: one line a run (tab separated), for a table.
        /// </summary>
        public static string Simulate(AdventureSettings.Finds set, int runs, int level, Player player, StringBuilder rows = null, int from = 1)
        {
            var powers = AdventureSettings.I.powers;
            int most = powers.ranks ? AdventureRun.MostRank : 1, cap = 0, sure = 0, inside = 0, boards = 0, thieves = 0;
            var got = new List<int>();
            var bySource = new SortedDictionary<string, int>();
            var byRoom = new SortedDictionary<string, int>();
            var recent = new List<string>();
            for (int n = 0; n < runs; n++)
            {
                int seed = from + n * 7919;
                var luck = new System.Random(seed);
                var run = new RoomPlan.Run { seed = seed, first = level == 0 && n == 0, recent = new List<string>(recent), challenge = level, back = level == 1 && n == 0 };
                var used = new HashSet<string>();
                var ranks = new Dictionary<string, int>();
                int drops = 0;
                var book = new FindBook { boards = 3, used = used.Contains, use = k => { used.Add(k); if (k.StartsWith(FindBook.Dropped)) drops++; }, drops = () => drops };
                string told = "";
                bool full = false;
                void Take(string source, string where)
                {
                    var can = new List<string>();
                    foreach (var p in powers.list) if (p.on && (ranks.TryGetValue(p.id, out int r) ? r : 0) < Mathf.Min(most, p.mostRank)) can.Add(p.id);
                    if (can.Count == 0) { full = true; return; }
                    string id = can[luck.Next(can.Count)];
                    ranks[id] = (ranks.TryGetValue(id, out int was) ? was : 0) + 1;
                    book.gains++;
                    book.dry = 0;
                    bySource[source] = (bySource.TryGetValue(source, out int a) ? a : 0) + 1;
                    byRoom[where] = (byRoom.TryGetValue(where, out int b) ? b : 0) + 1;
                    told += (told == "" ? "" : ", ") + where + ":" + source;
                }
                void Give(FindFrom f, string where)
                {
                    bool wasSure = f <= FindFrom.Barrel && book.Sure(set);
                    if (!book.Fits(set)) full = true;
                    if (!book.Try(set, f, where, (float)luck.NextDouble())) return;
                    if (wasSure) sure++;
                    if (f is FindFrom.Thief or FindFrom.MiniBoss) boards++;
                    Take(f.ToString(), where);
                }
                string thiefRoom = luck.NextDouble() < 0.5 ? RoomPlan.Bedroom : RoomPlan.Living;
                for (int i = 0; i < RoomPlan.Rooms.Length; i++)
                {
                    string where = RoomPlan.Rooms[i];
                    string id = where == RoomPlan.Bedroom || where == RoomPlan.Living ? RoomPlan.Offer(run, where)[luck.Next(2)] : RoomPlan.Pick(run, where);
                    run.done[where] = id;
                    var v = AdventureSettings.I.rooms.Find(id);
                    int bugs = (v != null ? v.wave + v.bees : 5);
                    if (where == thiefRoom && set.thief && set.on && book.Fits(set))
                    {
                        thieves++;
                        bugs--;
                        if (luck.NextDouble() < player.catchesThief) Give(FindFrom.Thief, where);
                    }
                    for (int k = 0; k < bugs; k++) if (luck.NextDouble() < player.beats) Give(FindFrom.Bug, where);
                    if (v != null && v.skull == AdventureSettings.Skull.Pumpkins) Give(FindFrom.Fat, where);
                    var barrels = AdventureSettings.I.spiderBarrels;
                    if (barrels.on && barrels.packs.on && Array.Exists(barrels.packs.corners, c => c.on && c.variant == id) && luck.NextDouble() < 0.8) Give(FindFrom.Barrel, where);
                    if (luck.NextDouble() < player.findsSecret * 0.5f) Give(FindFrom.Secret, where);
                    Give(FindFrom.MiniBoss, where);
                    book.dry++;
                    if (i < 3) { book.boards--; boards++; Take("Board", where); }
                }
                if (luck.NextDouble() < player.savesTree) Give(FindFrom.Tree, "rooftop");
                got.Add(book.gains);
                if (full) cap++;
                if (book.gains >= 6 && book.gains <= 8) inside++;
                rows?.AppendLine($"{level}\t{seed}\t{book.gains}\t{string.Join(" ", run.done.Values)}\t{told}");
                foreach (var pair in run.done) recent.Insert(0, pair.Value);
                if (recent.Count > 12) recent.RemoveRange(12, recent.Count - 12);
            }
            got.Sort();
            var report = new StringBuilder();
            float sum = 0f;
            foreach (int g in got) sum += g;
            report.AppendLine($"Defence {level}: {runs} runs, candies a run: median {got[runs / 2]}, {got[0]} to {got[runs - 1]}, on average {sum / runs:0.0}; 6 to 8 in {100f * inside / runs:0}%; " +
                              $"at the limit {cap}; for sure after dry rooms {sure}; boards a run {(float)boards / runs:0.0}; thieves {thieves}");
            report.Append("  from:");
            foreach (var pair in bySource) report.Append($" {pair.Key} {(float)pair.Value / runs:0.00}");
            report.Append("\n  where:");
            foreach (var pair in byRoom) report.Append($" {pair.Key} {(float)pair.Value / runs:0.00}");
            return report.AppendLine().ToString();
        }
    }
}
