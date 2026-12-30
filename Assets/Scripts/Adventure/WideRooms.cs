using System.Collections.Generic;
using Game.Combat;
using Game.Enemies;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The room games use the room (user 2026-12-28: "All the room games should use more space of the room"; the plan:
    /// plan/game/429-Evening-Playtest-Action-Plan.md). Their switches and numbers in one place, Assets/Resources/Wide Rooms.asset
    /// (Tools > 429 Game > Adventure > Wide Rooms). Each game has a switch of its own; switched off, or with the asset gone, that
    /// one is as it was before.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Wide Rooms", fileName = "Wide Rooms")]
    public class WideRooms : ScriptableObject
    {
        public const string ResourceName = "Wide Rooms";

        [Tooltip("Off: every room game as it was before 2026-12-28.")]
        public bool on = true;

        [Header("The mini bosses' call")]
        [Tooltip("In an Adventure room only one mini boss calls bugs, once: not the one that comes back, not a second one. The gates, the bonus rooms and the last boss go by their own rules.")]
        public bool oneCallARoom = true;

        [Header("Box Mountain: several piles, he is behind one")]
        public bool piles = true;
        [Tooltip("How many piles: at least, and at most if they have room.")]
        public Vector2Int pileCount = new(4, 5);
        [Tooltip("The barrel in a pile (a real one: it breaks), and how big the piles' boxes are.")]
        public GameObject pileBarrel;
        [Min(0.3f)] public float pileBoxScale = 1.35f;
        [Tooltip("Free floor between two piles, and between a pile and the player as they come up (metres).")]
        [Min(0.4f)] public float pileGap = 1.2f;
        [Min(0.3f)] public float pileFromPlayer = 0.95f;
        [Tooltip("He laughs this often (seconds). Nothing found for so long: a box at his pile shakes, then again every few seconds.")]
        [Min(1f)] public float pileLaughEvery = 4f;
        [Min(3f)] public float pileShakeAfter = 12f;
        [Min(1f)] public float pileShakeEvery = 5f;
        [Tooltip("He's found once the player sees him from this near (metres).")]
        [Min(0.5f)] public float pileSeeWithin = 2.8f;

        [Header("Barrel Surprise (Storage) and Barrel Ambush (Living Room)")]
        public bool barrels = true;
        [Tooltip("Barrels, how far from the player they stand, and how far apart their middles are at least (metres).")]
        [Min(3)] public int storageBarrels = 7;
        public Vector2 storageFar = new(1.5f, 3f);
        [Min(0.8f)] public float storageApart = 1.35f;
        [Min(3)] public int livingBarrels = 9;
        public Vector2 livingFar = new(1.5f, 3.5f);
        [Min(0.8f)] public float livingApart = 1.6f;
        [Tooltip("Seconds a head stays up on a first run; after a win it's the room's own (Adventure Settings). For one further off: a second more for so many metres of way.")]
        [Min(0.5f)] public float headSeconds = 3f;
        [Min(0.5f)] public float headWalk = 1.7f;
        [Tooltip("The barrel rattles and laughs first: this long in the player's view, and out of it.")]
        [Min(0f)] public float headTell = 0.3f;
        [Min(0f)] public float headTellBehind = 0.95f;

        [Header("Build It Back (Playroom): a long bridge")]
        public bool bridge = true;
        [Tooltip("How long it is (metres): the first of these that has room. Nine pieces, four of them missing.")]
        public float[] bridgeLengths = { 5f, 4.4f, 3.8f, 3.2f };
        [Tooltip("A new block hangs over a pile this long after the last one was taken (seconds).")]
        [Min(0.1f)] public float bridgeRefill = 0.8f;

        [Header("Toy Fortress (Playroom): two forts")]
        public bool forts = true;
        [Tooltip("How far from the player the low fort and the tower stand, and how many degrees to the left and the right.")]
        public Vector2 fortFar = new(2f, 3.6f);
        public Vector2 fortTurn = new(-30f, 32f);
        [Tooltip("Hits a glowing block of the tower takes (a throw counts double).")]
        [Min(1)] public int towerHits = 2;

        [Header("Paint Panic (Playroom): slimes from further off, and paint to throw")]
        public bool paint = true;
        [Tooltip("Where a slime starts and where it ends up (metres from the player), and how long it takes to come in: a first run, Defence I, II, III.")]
        public Vector2 slimeFar = new(3.3f, 1.05f);
        public float[] slimeSeconds = { 13f, 11f, 9.5f, 8f };

        [Header("Take Cover (Bedroom): the shoot comes up in two places")]
        public bool cover = true;
        [Tooltip("How far in front of the player the first one stands, and how far from there the second (metres).")]
        [Min(0.6f)] public float coverAhead = 1.15f;
        [Min(1f)] public float coverStep = 2.4f;
        [Tooltip("The warning before the shots go on there (seconds).")]
        [Min(0.5f)] public float coverWarn = 2.4f;

        [Header("Under The Crates (Storage): near ones and one in a corner")]
        public bool crates = true;
        [Tooltip("How far off they lie: near, to the side, in the corner (metres), and how many degrees round.")]
        public Vector3 crateFar = new(1.2f, 1.9f, 3f);
        public Vector3 crateTurn = new(-22f, 62f, -58f);

        [Header("Things to throw (Toy Fortress, Paint Panic)")]
        [Min(0.08f)] public float ballSize = 0.19f;
        [Min(0.1f)] public float ballRefill = 0.9f;

        private static WideRooms instance;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        public static WideRooms I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<WideRooms>(ResourceName);
                }
                return instance;
            }
        }

        /// <summary>For tests: these settings instead of the asset (null: the asset again).</summary>
        public static void Use(WideRooms other)
        {
            instance = other;
            looked = other != null;
        }

        private static bool On => I != null && I.on;
        public static bool PilesOn => On && I.piles && I.pileBarrel != null;
        public static bool BarrelsOn => On && I.barrels;
        public static bool BridgeOn => On && I.bridge && I.bridgeLengths.Length > 0;
        public static bool FortsOn => On && I.forts;
        public static bool PaintOn => On && I.paint;
        public static bool CoverOn => On && I.cover;
        public static bool CratesOn => On && I.crates;

        /// <summary>The run's level's number of a row (first run, Defence I, II, III).</summary>
        public static float ByLevel(float[] row, float none) => row == null || row.Length == 0 ? none : row[Mathf.Clamp(GreenChallenge.Now, 0, row.Length - 1)];

        // ------------------------------------------------------------------------------------------------ one call a room

        // The run and the room whose call was used up.
        private static string calledRun, calledRoom;

        /// <summary>
        /// A mini boss wants to call its bugs: may it? In an Adventure room, the first one only. It stays used up through a
        /// revive and when the same room is set up again; the next room, or another run, has its own.
        /// </summary>
        public static bool TakeCall()
        {
            var room = RoomSets.Now;
            if (room == null || !On || !I.oneCallARoom) return true;
            string run = AdventureRun.Id;
            if (calledRoom == room.room && calledRun == run) return false;
            calledRoom = room.room;
            calledRun = run;
            return true;
        }

        /// <summary>For tests: this room's call is used up.</summary>
        public static bool CallTaken => RoomSets.Now != null && calledRoom == RoomSets.Now.room && calledRun == AdventureRun.Id;
        /// <summary>For tests: the call is there again.</summary>
        public static void ForgetCall() => calledRoom = calledRun = null;
    }

    /// <summary>
    /// Where one can walk in the room as it stands now: a grid over its floor, shut where furniture, a wall or a hole is. What a
    /// room game means to put down is tried on it first, so nothing of it shuts the only way.
    /// </summary>
    public class RoomFloor
    {
        public const float Step = 0.25f;
        private static readonly Collider[] near = new Collider[24];
        private static readonly RaycastHit[] under = new RaycastHit[12];

        private readonly int n;
        private readonly float edge, body;
        private readonly bool[] shut;
        private readonly List<(Vector3 at, float radius)> put = new();
        private readonly Queue<int> open = new();

        /// <summary>Half: half the room's floor. Body: how wide what walks there is (its radius, metres).</summary>
        public RoomFloor(float half, float body)
        {
            this.body = body;
            int side = Mathf.FloorToInt(Mathf.Max(0.5f, half - body) / Step);
            n = side * 2 + 1;
            edge = side * Step;
            shut = new bool[n * n];
            for (int i = 0; i < shut.Length; i++) shut[i] = Solid(At(i), body);
        }

        public int Cells => n * n;
        public Vector3 At(int i) => new(i % n * Step - edge, 0f, i / n * Step - edge);

        private int Cell(Vector3 at)
        {
            int x = Mathf.RoundToInt((at.x + edge) / Step), z = Mathf.RoundToInt((at.z + edge) / Step);
            return x < 0 || z < 0 || x >= n || z >= n ? -1 : z * n + x;
        }

        /// <summary>Something of the room is in the way here (not the player, not little loose things), or there's no floor.</summary>
        public static bool Solid(Vector3 at, float radius, float high = 1.3f)
        {
            int count = Physics.OverlapCapsuleNonAlloc(at + Vector3.up * (radius + 0.14f), at + Vector3.up * Mathf.Max(radius + 0.15f, high), radius, near,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Stands(near[i])) return true;
            count = Physics.RaycastNonAlloc(at + Vector3.up * 0.4f, Vector3.down, under, 0.8f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            bool floor = false;
            for (int i = 0; i < count; i++) floor |= under[i].normal.y > 0.6f && !Weapons.Blast.IsPlayer(under[i].collider);
            return !floor || Game.Locomotion.FallEdge.Covers(at + Vector3.up * 0.5f);
        }

        private static bool Stands(Collider c) =>
            !Weapons.Blast.IsPlayer(c) && !Fist.IsFistBall(c) && (c.attachedRigidbody == null || c.bounds.size.magnitude > 0.6f);

        /// <summary>A round thing stands here from now on.</summary>
        public void Put(Vector3 at, float radius) => put.Add((at, radius));
        /// <summary>The last one put down is taken away again.</summary>
        public void TakeBack() { if (put.Count > 0) put.RemoveAt(put.Count - 1); }

        private bool Shut(int i)
        {
            if (shut[i]) return true;
            var at = At(i);
            foreach (var (spot, radius) in put)
                if (new Vector2(at.x - spot.x, at.z - spot.z).sqrMagnitude < (radius + body) * (radius + body)) return true;
            return false;
        }

        /// <summary>The way to every place from here, in steps of a quarter metre (-1: no way there).</summary>
        public int[] From(Vector3 at)
        {
            var ways = new int[shut.Length];
            for (int i = 0; i < ways.Length; i++) ways[i] = -1;
            // (Where they stand may itself be tight: the nearest open place.)
            int start = -1;
            float best = 1f;
            for (int i = 0; i < ways.Length; i++)
            {
                var p = At(i);
                float far = new Vector2(p.x - at.x, p.z - at.z).sqrMagnitude;
                if (far < best && !Shut(i)) { best = far; start = i; }
            }
            if (start < 0) return ways;
            open.Clear();
            open.Enqueue(start);
            ways[start] = 0;
            while (open.Count > 0)
            {
                int i = open.Dequeue(), x = i % n, z = i / n;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || nz < 0 || nx >= n || nz >= n) continue;
                    int j = nz * n + nx;
                    if (ways[j] >= 0 || Shut(j)) continue;
                    ways[j] = ways[i] + 1;
                    open.Enqueue(j);
                }
            }
            return ways;
        }

        /// <summary>One can get this near to a place (metres).</summary>
        public bool Reaches(int[] ways, Vector3 at, float within)
        {
            for (int i = 0; i < ways.Length; i++)
            {
                if (ways[i] < 0) continue;
                var p = At(i);
                if (new Vector2(p.x - at.x, p.z - at.z).sqrMagnitude <= within * within) return true;
            }
            return false;
        }

        /// <summary>Places one could get to before and can't now, though nothing stands on them and they're further than this from what was put there.</summary>
        public int Lost(int[] before, int[] after, Vector3 around, float within)
        {
            int lost = 0;
            for (int i = 0; i < before.Length; i++)
            {
                if (before[i] < 0 || after[i] >= 0 || Shut(i)) continue;
                var p = At(i);
                if (new Vector2(p.x - around.x, p.z - around.z).sqrMagnitude > within * within) lost++;
            }
            return lost;
        }

        /// <summary>For tests: the floor seen from above, a letter a quarter metre (# shut, . a way there, o none).</summary>
        public string Draw(int[] ways)
        {
            var text = new System.Text.StringBuilder();
            for (int z = n - 1; z >= 0; z--)
            {
                for (int x = 0; x < n; x++) text.Append(Shut(z * n + x) ? '#' : ways[z * n + x] >= 0 ? '.' : 'o');
                text.Append('\n');
            }
            return text.ToString();
        }
    }
}
