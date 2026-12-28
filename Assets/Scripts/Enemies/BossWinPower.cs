using System.Collections.Generic;
using Game.Saving;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Enemies
{
    /// <summary>
    /// The Pumpkin boss gets stronger after every win (user 2026-11-30: "After the boss is beaten, I want to increase power
    /// of the next boss, bigger 10%, push power +15%, health +20%, the punch that hit Player will always spawn 1~5 random
    /// spiders or cockroaches"). Each win adds its share again (2 wins: +20% size, +30% push, +40% health), up to Most Wins.
    /// Wins are counted in the save slot as save unlocks Boss_Win_1, Boss_Win_2, ... (counted in GAMESTAGES "Thank For
    /// Playing" by Story Remember); a save that beat the boss before the count was kept (Story_Boss_Beaten) counts 1 win.
    /// Numbers: Assets/Resources/Boss Win Power.asset (Tools > 429 Game > Story > Ending: Set Up Fairy Ending fills it).
    /// Pumpkin Boss Brain reads it as a boss appears (every pumpkin_boss_Z: the final one, a runner pumpkin's, the Doom).
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Enemies/Boss Win Power", fileName = "Boss Win Power")]
    public class BossWinPower : ScriptableObject
    {
        private const string ResourceName = "Boss Win Power";
        private const string WinPrefix = "Boss_Win_";
        private const string BeatenBefore = "Story_Boss_Beaten";

        [Header("Each win adds (win after win)")]
        [Tooltip("Bigger by this share a win (0.1 = 10%): its model, its reach and its moves' distances all grow with it.")]
        [Min(0f)] [SerializeField] private float sizePerWin = 0.1f;
        [Tooltip("Its blows throw the player this share further a win (Push Power and the cyclone's).")]
        [Min(0f)] [SerializeField] private float pushPerWin = 0.15f;
        [Tooltip("This share more health a win (before a chaos boss's own extra).")]
        [Min(0f)] [SerializeField] private float healthPerWin = 0.2f;
        [Tooltip("Wins counted at most (0 = no limit). 5: at most +50% size, +75% push, +100% health.")]
        [Min(0)] [SerializeField] private int mostWins = 5;

        [Header("Bugs from its punches (once it has been beaten)")]
        [Tooltip("A punch (or its two-fist slam) that hits the player lets out bugs where it landed: one of these at random " +
                 "each time (Enemies_Smarter Spider_Small, Cockroach_Small).")]
        [SerializeField] private GameObject[] punchBugs = new GameObject[0];
        [Tooltip("How many bugs a punch that hits lets out: from..to, at random.")]
        [SerializeField] private Vector2Int punchBugCount = new Vector2Int(1, 5);
        [Tooltip("They come out this far round where it landed (metres).")]
        [Min(0f)] [SerializeField] private float punchBugSpread = 1.2f;
        [Tooltip("Wins before its punches let out bugs.")]
        [Min(1)] [SerializeField] private int punchBugsFromWins = 1;

        public float SizePerWin => sizePerWin;
        public float PushPerWin => pushPerWin;
        public float HealthPerWin => healthPerWin;

        private static BossWinPower instance;
        private static float lastWinAt = -1000f;

        /// <summary>For tests: counts as this many wins whatever the save says (-1 = the save's).</summary>
        public static int TestWins = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            lastWinAt = -1000f;
            TestWins = -1;
        }

        public static BossWinPower Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<BossWinPower>(ResourceName);
                return instance;
            }
        }

        /// <summary>Times the boss has been beaten in this save slot.</summary>
        public static int Wins
        {
            get
            {
                if (TestWins >= 0) return TestWins;
                int most = 0;
                foreach (var id in Unlocks.ToSaveData())
                {
                    if (!id.StartsWith(WinPrefix)) continue;
                    if (int.TryParse(id.Substring(WinPrefix.Length), out int n) && n > most) most = n;
                }
                if (most == 0 && Unlocks.Has(BeatenBefore)) most = 1;
                return most;
            }
        }

        /// <summary>
        /// One more win, kept in the save slot (GAMESTAGES "Thank For Playing", before Story_Boss_Beaten is remembered).
        /// Once a minute at most, so a second boss dying in the same ending doesn't count twice.
        /// </summary>
        public static void AddWin()
        {
            if (Time.unscaledTime - lastWinAt < 60f) return;
            lastWinAt = Time.unscaledTime;
            int next = Wins + 1;
            Unlocks.Add(WinPrefix + next);
            Game.Combat.PlayerEvents.RaiseMilestone(Game.Combat.PlayerEvents.BossBeaten);
            Debug.Log($"[Boss Win Power] Boss beaten: {next} win(s) in this save. The next boss is stronger.");
        }

        /// <summary>The wins that count (Most Wins at most).</summary>
        public int CountedWins
        {
            get
            {
                int wins = Wins;
                return mostWins > 0 ? Mathf.Min(wins, mostWins) : wins;
            }
        }

        public float SizeScale => 1f + sizePerWin * CountedWins;
        public float PushScale => 1f + pushPerWin * CountedWins;
        public float HealthScale => 1f + healthPerWin * CountedWins;

        /// <summary>Whether its punches let out bugs now.</summary>
        public bool PunchBugs => Wins >= punchBugsFromWins && punchBugs != null && punchBugs.Length > 0;

        private static readonly List<GameObject> picks = new();

        /// <summary>This many of its bugs (or fewer: the enemy limit, the NavMesh) round At; added to Made. For Defence I to III.</summary>
        public int LetOut(Vector3 at, Transform parent, int count, List<GameObject> made)
        {
            picks.Clear();
            foreach (var bug in punchBugs) if (bug != null) picks.Add(bug);
            int out_ = 0;
            for (int i = 0; i < count && picks.Count > 0; i++)
            {
                if (!EnemyLimit.TryTakeSlot()) break;
                var around = Random.insideUnitCircle * punchBugSpread;
                if (!NavMesh.SamplePosition(at + new Vector3(around.x, 0f, around.y), out var hit, 2.5f, NavMesh.AllAreas)) continue;
                var bug = Instantiate(picks[Random.Range(0, picks.Count)], hit.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
                if (bug.TryGetComponent(out SpiderBrain brain))
                {
                    brain.MarkBossMinion();
                    brain.ComeAtOnce();
                }
                made.Add(bug);
                out_++;
            }
            return out_;
        }

        /// <summary>
        /// Lets out 1..5 bugs (Punch Bug Count) on the NavMesh round At (the floor where the punch landed), under Parent,
        /// within the game's enemy limit; they come at the player at once. Returns how many came out.
        /// </summary>
        public int LetOutBugs(Vector3 at, Transform parent)
        {
            if (!PunchBugs) return 0;
            picks.Clear();
            foreach (var bug in punchBugs) if (bug != null) picks.Add(bug);
            if (picks.Count == 0) return 0;
            int count = Random.Range(Mathf.Max(0, punchBugCount.x), Mathf.Max(punchBugCount.x, punchBugCount.y) + 1);
            int made = 0;
            for (int i = 0; i < count; i++)
            {
                if (!EnemyLimit.TryTakeSlot()) break;
                var prefab = picks[Random.Range(0, picks.Count)];
                var around = Random.insideUnitCircle * punchBugSpread;
                if (!NavMesh.SamplePosition(at + new Vector3(around.x, 0f, around.y), out var hit, 2.5f, NavMesh.AllAreas)) continue;
                var bug = Instantiate(prefab, hit.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
                // The boss's bugs: they attack non-stop and never merge (Mark Boss Minion, user 2026-12-09).
                if (bug.TryGetComponent(out SpiderBrain brain))
                {
                    brain.MarkBossMinion();
                    brain.ComeAtOnce();
                }
                made++;
            }
            return made;
        }
    }
}
