using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The later rooms' cockroaches (user, 2026-12-24, docs/429-Cockroach-Upgrade.md): the ordinary roaches of the main
    /// Adventure's Living Room and Playroom waves, the fat one a merge of them makes, and the giant one out of the Living
    /// Room's secret pumpkin have more health and are a little faster, and low on health they do one trick, once: a Panic
    /// Run (a twitch, then a short dash to one side) or now and then Play Dead (over onto its back, legs wiggling, then up
    /// again). Three switches: the numbers, Panic Run, Play Dead. All three off = the roaches as they were.
    /// Only a bug its spawner gave a role (Role For, Spider Brain's Take Adventure Role) is one of these. The same prefabs
    /// anywhere else (practice, Free Play, the gates, Dreamland, bonus rounds, bosses' minions, the picture puzzle, props
    /// that let bugs out, the story without the Adventure) keep their prefab's numbers and just run off as before.
    /// Lives in Resources as "Adventure Roaches"; Tools > 429 Game > Enemies > Set Up Adventure Roaches makes it.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Enemies/Adventure Roaches", fileName = "Adventure Roaches")]
    public class AdventureRoaches : ScriptableObject
    {
        public const string ResourceName = "Adventure Roaches";

        public enum Role { Small, Normal, Fat, Giant }

        /// <summary>One kind of roach: its prefab and what it's like in these rooms.</summary>
        [Serializable]
        public class Row
        {
            public Role role;
            [Tooltip("The roach's prefab (both seasons use the same one).")]
            public GameObject prefab;
            [Tooltip("Its health at size 1, a whole number random between (both included); its random size counts on top. " +
                     "0 = its prefab's. A fat one out of a merge keeps the merged bugs' health added up.")]
            public Vector2Int health;
            [Tooltip("Multiplies its walking and running speed, instead of its prefab's number. 0 = its prefab's.")]
            [Min(0f)] public float speed;
            [Tooltip("It may do the Panic Run.")]
            public bool panics = true;
            [Tooltip("It may Play Dead.")]
            public bool playsDead = true;
        }

        [Header("Switches (all off = the roaches as they were)")]
        [Tooltip("The health and speed below. Off: their prefabs' numbers.")]
        [SerializeField] private bool stats = true;
        [Tooltip("Low on health they twitch and dash to one side, once.")]
        [SerializeField] private bool panicRun = true;
        [Tooltip("Now and then a small or normal one plays dead instead, one at a time.")]
        [SerializeField] private bool playDead = true;

        [Header("Which roaches")]
        [Tooltip("The enemy managers whose waves these are, by name: the Living Room's and the Playroom's.")]
        [SerializeField] private string[] waveManagers = { "-EnemyManager 2", "-EnemyManager 3" };
        [Tooltip("Too long a fight? The softer numbers: Small 10-14, Normal 16-20.")]
        [SerializeField] private Row[] rows = Array.Empty<Row>();

        [Header("Both tricks")]
        [Tooltip("At this share of its own starting health or below (and still alive) it does its one trick. The old " +
                 "running off waited for the same: 0.3.")]
        [Range(0f, 1f)]
        [SerializeField] private float belowHealth = 0.3f;

        [Header("Panic Run")]
        [Tooltip("Seconds it twitches on the spot first, legs scrabbling: the warning.")]
        [Min(0f)]
        [SerializeField] private float twitchSeconds = 0.2f;
        [Tooltip("How far it twitches to each side, in degrees.")]
        [Range(0f, 45f)]
        [SerializeField] private float twitchDegrees = 14f;
        [Tooltip("How far to the side it dashes, in metres, random between.")]
        [SerializeField] private Vector2 dashDistance = new(1.2f, 1.8f);
        [Tooltip("The dash lasts at least about the first (a fast one doesn't cover it quicker) and is over at the second, " +
                 "wherever it is.")]
        [SerializeField] private Vector2 dashSeconds = new(0.6f, 0.9f);
        [Tooltip("The most its dash goes, times its running speed.")]
        [Min(0.1f)]
        [SerializeField] private float dashSpeed = 1.2f;
        [Tooltip("It never dashes further round the player than this from where they look (90 = straight to their side), nor " +
                 "further behind them than it already is.")]
        [Range(10f, 180f)]
        [SerializeField] private float dashMaxAngle = 80f;

        [Header("Play Dead")]
        [Tooltip("How often a small or normal one plays dead instead of the Panic Run.")]
        [Range(0f, 1f)]
        [SerializeField] private float playDeadChance = 0.2f;
        [Tooltip("Seconds to tip over onto its back.")]
        [Min(0.05f)]
        [SerializeField] private float tipSeconds = 0.2f;
        [Tooltip("Seconds it lies there, legs wiggling.")]
        [Min(0f)]
        [SerializeField] private float wiggleSeconds = 1.2f;
        [Tooltip("...when it's the only enemy left, so the room moves on.")]
        [Min(0f)]
        [SerializeField] private float lastOneWiggleSeconds = 0.5f;
        [Tooltip("Seconds to roll up again.")]
        [Min(0.05f)]
        [SerializeField] private float rollUpSeconds = 0.3f;
        [Tooltip("How fast its legs go on its back (1 = its run at normal speed).")]
        [Min(0f)]
        [SerializeField] private float wiggleLegSpeed = 1.6f;
        [Tooltip("How far it rocks on its back, in degrees.")]
        [Range(0f, 45f)]
        [SerializeField] private float rockDegrees = 9f;
        [Tooltip("How tall its body is at scale 1, in metres: it rolls about the middle of it, so it lies on the floor.")]
        [Min(0f)]
        [SerializeField] private float bodyHeight = 0.34f;
        [Tooltip("How high it hops as it tips over and rolls up, at scale 1, in metres (or its side would dip into the floor).")]
        [Min(0f)]
        [SerializeField] private float tipHop = 0.1f;

        private static AdventureRoaches loaded;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = null;
            looked = false;
        }

        /// <summary>The settings (Resources/Adventure Roaches), or null: then every roach is as its prefab.</summary>
        public static AdventureRoaches Settings
        {
            get
            {
                if (!looked)
                {
                    looked = true;
                    loaded = Resources.Load<AdventureRoaches>(ResourceName);
                }
                return loaded;
            }
        }

        public bool Stats { get => stats; set => stats = value; }
        public bool PanicRun { get => panicRun; set => panicRun = value; }
        public bool PlayDead { get => playDead; set => playDead = value; }
        public bool AnyTrick => panicRun || playDead;
        public Row[] Rows { get => rows; set => rows = value; }
        public float BelowHealth => belowHealth;
        public float TwitchSeconds => twitchSeconds;
        public float TwitchDegrees => twitchDegrees;
        public Vector2 DashDistance => new(dashDistance.x, Mathf.Max(dashDistance.x, dashDistance.y));
        public Vector2 DashSeconds => new(dashSeconds.x, Mathf.Max(dashSeconds.x, dashSeconds.y));
        public float DashSpeed => dashSpeed;
        public float DashMaxAngle => dashMaxAngle;
        public float PlayDeadChance => playDeadChance;
        public float TipSeconds => tipSeconds;
        public float WiggleSeconds => wiggleSeconds;
        public float LastOneWiggleSeconds => lastOneWiggleSeconds;
        public float RollUpSeconds => rollUpSeconds;
        public float WiggleLegSpeed => wiggleLegSpeed;
        public float RockDegrees => rockDegrees;
        public float BodyHeight => bodyHeight;
        public float TipHop => tipHop;

        /// <summary>
        /// The main Adventure's rooms are being played: not the story without the Adventure, Free Play, practice, a special
        /// stage (bonus rounds) or a gate.
        /// </summary>
        public static bool InMainAdventure
        {
            get
            {
                if (Game.Adventure.AdventureFlow.Instance == null || Game.Adventure.FreePlay.On) return false;
                if (Game.Bonus.Practice.On || Game.Leveling.PlayerLevel.InSpecialStage) return false;
                string route = Game.Adventure.AdventureRun.Route;
                return string.IsNullOrEmpty(route) || !route.StartsWith("gate", StringComparison.Ordinal);
            }
        }

        /// <summary>This prefab's row, or null if it's no roach of these.</summary>
        public Row RowOf(GameObject prefab)
        {
            if (prefab == null) return null;
            foreach (var row in rows)
            {
                if (row != null && row.prefab == prefab) return row;
            }
            return null;
        }

        /// <summary>
        /// For a room's enemy manager (or its rush): gives the bug it has just made its role, if this is one of these roaches
        /// in the main Adventure. Call it straight after Instantiate, before the bug's Start (its health is set there).
        /// </summary>
        public static bool GiveRole(GameObject bug, GameObject prefab, GameObject manager)
        {
            var settings = Settings;
            if (settings == null || bug == null || manager == null || Array.IndexOf(settings.waveManagers, manager.name) < 0) return false;
            var row = settings.RowOf(prefab);
            // The giant isn't one of a wave.
            if (row == null || row.role == Role.Giant || !InMainAdventure) return false;
            return bug.TryGetComponent(out SpiderBrain brain) && brain.TakeAdventureRole(row);
        }

        /// <summary>For the Living Room's secret pumpkin: the giant roach out of it (any other giant bug stays as it is).</summary>
        public static bool GiveGiantRole(SpiderBrain bug, GameObject prefab)
        {
            var settings = Settings;
            var row = settings != null ? settings.RowOf(prefab) : null;
            return bug != null && row != null && row.role == Role.Giant && InMainAdventure && bug.TakeAdventureRole(row);
        }

        /// <summary>
        /// For the bug merge: the fat roach carries the role on when every bug in it had one. Its health stays the merged
        /// bugs' added up. One of them has done its trick already: the fat one won't do another.
        /// </summary>
        public static bool GiveFatRole(SpiderBrain fat, GameObject prefab, bool trickDone)
        {
            var settings = Settings;
            var row = settings != null ? settings.RowOf(prefab) : null;
            if (fat == null || row == null || row.role != Role.Fat || !fat.TakeAdventureRole(row)) return false;
            if (trickDone && settings.AnyTrick) fat.SpendTrick();
            return true;
        }
    }
}
