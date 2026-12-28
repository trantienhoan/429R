using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Enemies;
using Game.Locomotion;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The back road itself (user 2026-12-01): one big straight green road out of the start rooftop's south end, 3 lanes
    /// wide, but the player moves freely across it. It never ends: Tile Length pieces are kept from just behind the
    /// player (or the giant, whichever is further back) to Tiles Ahead pieces in front, and the piece left behind is
    /// moved to the front with new barrels and candies. Everything is pooled: nothing is made during the chase.
    /// - Barrels (the whack barrels' look, filled with candies) block one or two lanes, never all three.
    ///   They are solid. Bumping one is a stumble.
    /// - Candies float in lines; running through one picks it up (points, and Back Road Runner carries the player faster).
    /// - One floor box and two side walls follow the player (no falling off). The floor is a Fall Edge safe walk.
    /// - The ground shakes: Shake bounces the pieces near the giant's landing, in a wave towards the player. The road's
    ///   lights go from green to red as the giant gets close (Danger).
    /// Made at runtime by Back Road Runner; its space is the road's: x across, z out along the road (0 = the doorway).
    /// </summary>
    public class RunnerRoad : MonoBehaviour
    {
        /// <summary>A candy look: one of the 6 candies' mesh and materials (their look is the user's, kept as it is).</summary>
        [Serializable]
        public struct CandyLook
        {
            public Mesh mesh;
            public Material[] materials;
        }

        /// <summary>The look and sizes, from Back Road Runner.</summary>
        public class Setup
        {
            public float width = 4.8f;
            public float tileLength = 12f;
            public int tilesAhead = 6;
            public int tilesBehind = 2;
            public int quietTiles = 2;
            public Material floor;
            public Material lights;
            public Color safeColour = new(0.55f, 1f, 0.45f, 1f);
            public Color dangerColour = new(1f, 0.12f, 0.08f, 1f);
            public Mesh barrelMesh;
            public Material[] barrelMaterials;
            public Vector3 barrelScale = Vector3.one;
            public float barrelRadius = 0.43f;
            public float barrelHeight = 0.85f;
            public int candiesOnBarrel = 2;
            public CandyLook[] candies;
            public float candyScale = 1.4f;
            public float candyHeight = 0.8f;
            public float pickRadius = 0.6f;
            public float bodyRadius = 0.25f;
            public float shakeHeight = 0.07f;
            public float shakeWaveSpeed = 30f;
            // Lamp posts (Back Road Look 4): 0 pairs = none.
            public int lampPairs;
            public Material lampPost;
            public Material lampGlow;
            public float postHeight = 2.9f;
            public float postOut = 0.45f;
            public float armReach = 0.7f;
            public Color bulbColour = Color.white;
            public float bulbSize = 0.3f;
            public Color haloColour = Color.white;
            public float haloSize = 1.3f;
            public Color poolColour = Color.white;
            public Vector2 poolSize = new(3.2f, 4.5f);
            // The Christmas roadside (Back Road Look 5): baked pieces, one picked for every road piece. Null = none.
            public BackRoadSide.Piece[] roadside;
            // The scenery further on (Stage Trials > Runner, 2026-12-22): for a road piece that starts at these metres, the
            // ground and the props beside it (null, null = as it was). Null = off.
            public Func<float, (BackRoadSide.Piece ground, BackRoadSide.Piece props)> scenery;
            // Barrel rows (user 2026-12-09: "make the obstacle barrels placement longer so Player can at least have time
            // to move and dodge ... The further the Player go, distant between barrels placement can get shorter, but
            // don't let them too short"): metres from one row to the next, Row Gap Start at the first row down to Row
            // Gap End after Row Gap Metres of road, never under Dodge Seconds at Top Speed. The free lane only jumps
            // across two lanes when the rows are Far Jump Seconds apart.
            public float rowGapStart = 14f;
            public float rowGapEnd = 8f;
            public float rowGapMetres = 500f;
            public float dodgeSeconds = 1.5f;
            public float farJumpSeconds = 2.4f;
            public float topSpeed = 5.3f;
            // The pacing by distance (Runner Pacing, 2026-12-24): rows, candies and blasts come from its table (Runner Rows).
            // Null: the numbers here, as before.
            public RunnerPacing pacing;
            /// <summary>The riddle walls' places (null: none, and the road is what it was).</summary>
            public RunnerGatePlan gates;
            // The road test's own clock (now, seconds a tick): Unity's stands still in the Editor. Null: the game's.
            public Func<(float now, float step)> clock;
            // Barrel blasts (user 2026-12-09: "sometime them barrels can be exploded from afar and bugs come out and run
            // toward Player's direction, stay on its lane" ... "the bugs would spawn on the path which Player will have
            // to choose to safe travel, and make it so they can barely dodge them bugs, Player can still make a fist and
            // punch them bugs"), once Back Road Runner turns Blasts on. The math: the player has to go through the free
            // lane of the next barrel row (the path). The row after it blows up in that lane, timed so the first bug
            // meets the player Bug Dodge Seconds after they come through the next row: just time to step aside. Blast
            // Chance a row (at most one blast every Blast Every seconds, never further than Blast Most Ahead metres).
            // Bugs Min to Bugs Max bugs, Bug Gap apart, run down that lane. A fist punch (hand closed, moving at least
            // Punch Speed) within Punch Reach of a bug, up to Punch Height over the road, pops it.
            public float bugDodgeSeconds = 0.8f;
            public float blastMostAhead = 32f;
            public float punchReach = 0.55f;
            public float punchHeight = 1.3f;
            public float punchSpeed = 1f;
            public AudioClip punchSound;
            public float punchVolume = 0.9f;
            public GameObject bugLook;
            public float bugScale = 1.6f;
            public float bugSpeed = 2.5f;
            public float bugRadius = 0.35f;
            public int bugsMin = 2;
            public int bugsMax = 3;
            public float bugGap = 1.1f;
            public float blastChance = 0.8f;
            public float blastEvery = 3f;
            public GameObject[] blastEffects;
            public float blastEffectScale = 1f;
            public AudioClip blastSound;
            public float blastVolume = 0.8f;
            // Face jump (user 2026-12-09: "if Player hit them cockroaches, make them jump on Player's face"): a bug the
            // player runs into leaps onto the face (Face Leap Seconds) like the house roaches' cling: Face Offset from the
            // eyes, belly to the player, Face Scale. It bites every Face Bite Seconds (the runner: a stumble each bite;
            // no health lost) until a hand slap or punch (any hand, Slap Speed or faster, within Slap Reach) knocks it off.
            // One at a time: the others pop as before.
            public bool faceJump = true;
            public Vector3 faceOffset = new(0f, -0.13f, 0.4f);
            public float faceScale = 1.1f;
            public float faceLeapSeconds = 0.3f;
            public float faceBiteSeconds = 2f;
            public float slapReach = 0.25f;
            public float slapSpeed = 1.2f;
            public AudioClip faceLandSound;
            public AudioClip biteSound;
            public AudioClip knockSound;
            public float faceVolume = 0.8f;
        }

        private class Barrel
        {
            public GameObject go;
            public Transform t;
            public readonly List<Piece> tops = new();
            public bool bumped;
            // The row it shuts and its lane in it (-1: none).
            public Row row;
            public int lane = -1;
            // A wobble (bumped, or about to blow up): from then, for so long, tipping this far. Yaw: how it stands.
            public float yaw, wobbleAt, wobbleFor, wobbleBy;
        }

        // A row of barrels across the road: where (along its piece) and which lanes it shuts (bits 0-2).
        private class Row
        {
            public float z;
            public int shut;
            public bool asked;
        }

        // A bug out of a blown-up barrel, running down its lane at the player (the bug's look only: no AI, no colliders).
        private class Bug
        {
            public GameObject go;
            public Transform t;
            public Animator anim;
            public float x, z, born;
            public bool live;
            // 0 = in its lane, 1 = leaping to the face, 2 = on the face, 3 = knocked off (flying).
            public int mode;
            public float modeAt, nextBite;
            public Vector3 from, fling, lastAt;
            public Quaternion fromTurn;
        }

        private class Piece
        {
            public GameObject go;
            public Transform t;
            public MeshFilter filter;
            public MeshRenderer renderer;
            public float y;
            public float spin;
            // A candy shower's fall (Shower): from this height, started at Drop At (long ago = resting).
            public float dropFrom;
            public float dropAt = -10f;
        }

        private class Tile
        {
            public Transform root;
            public float start;
            public float shownAt;
            public float shakeAt = -10f;
            public float shake;
            public readonly List<Barrel> barrels = new();
            public readonly List<Piece> candies = new();
            public readonly List<Row> rows = new();
            // Its own roadside, and the scenery's (switched with it as the run goes on).
            public BackRoadSide.Piece own;
            public GameObject side, props;
        }

        private class Flyer
        {
            public Piece piece;
            public Vector3 from;
            public Transform to;
            public float start;
        }

        private const float FlySeconds = 0.4f;
        // A shower candy falls this long, then bounces this long.
        private const float DropSeconds = 0.6f;
        private const float DropBounceSeconds = 0.35f;
        private const float UnrollSeconds = 0.25f;

        private Setup setup;
        private readonly List<Tile> tiles = new();
        private readonly Stack<Barrel> spareBarrels = new();
        private readonly Stack<Piece> spareCandies = new();
        private readonly List<Flyer> flyers = new();
        // The planned rows and candies (null: the old way, piece by piece), and the barrels wobbling now.
        private RunnerRows plan;
        private readonly List<Barrel> wobbling = new();
        // The blast that has been told (its barrels shake): where, which lane, when it goes.
        private Tile warnedTile;
        private Row warnedRow;
        private int warnedLane;
        private float warnedAt;
        private Mesh floorMesh, lightsMesh, postsMesh, glowMesh;
        private Material lightsMaterial;
        private BoxCollider floorBox, leftWall, rightWall;
        private Transform colliders;
        private float danger;
        private int laneFreeLast = 1;
        private float collidersFrom = float.NaN, collidersTo = float.NaN;
        private System.Random random;
        // Barrel rows: where the next one goes (road metres), the gap before it, and the lanes free in the last one.
        private float nextRowZ = float.NaN;
        private float gapBefore = float.MaxValue;
        private int lastFreeMask = 7;
        // Barrel blasts and their bugs.
        private readonly List<Bug> bugs = new();
        private AudioSource blastSource;
        private float nextBlastAt;
        private const int BugsMost = 12;
        // The bug on the face (leaping or clinging), the head it sits on, and the hands' last spots (slap check).
        private Bug onFace;
        private Transform faceHead;
        private readonly Vector3[] handLast = new Vector3[4];
        private readonly bool[] handTouching = new bool[4];
        private readonly bool[] handKnown = new bool[4];

        /// <summary>How far the road reaches now (metres from the doorway).</summary>
        public float FormedTo { get; private set; }

        /// <summary>Difficulty for new pieces: 0 (a calm start) to 1 (two lanes shut more often, the free lane jumps).</summary>
        public float Difficulty { get; set; }

        /// <summary>The fastest the player may go (metres a second): rows are never closer than Dodge Seconds at it.</summary>
        public float TopSpeed { get; set; }

        /// <summary>Barrel blasts on (Back Road Runner: after a minute of the chase).</summary>
        public bool Blasts { get; set; }

        /// <summary>For tests: rows made, the shortest gap between two rows so far (metres), barrels blown up, bugs out.</summary>
        public int Rows { get; private set; }
        public float ShortestGap { get; private set; } = float.MaxValue;
        public float LastGap { get; private set; }
        public int BlastCount { get; private set; }
        public int BugsPunched { get; private set; }
        /// <summary>Face jumps: bugs that leapt on the face, bites while there, bugs slapped off.</summary>
        public int FaceJumps { get; private set; }
        public int Bites { get; private set; }
        public int SlappedOff { get; private set; }
        /// <summary>A bug is on the player's face now (or leaping there).</summary>
        public bool BugOnFace => onFace != null;
        /// <summary>For tests: the last blast's path lane (0-2), where its first bug was to meet the player (road metres).</summary>
        public int LastBlastLane { get; private set; } = -1;
        public float LastMeetZ { get; private set; }

        /// <summary>The player's speed along the road now (metres a second), for timing the blasts (Back Road Runner).</summary>
        public float PlayerSpeed { get; set; }

        /// <summary>The player's place across the road now (metres from the middle), for guessing their lane.</summary>
        public float PlayerX { get; set; }
        public int BugsOut
        {
            get
            {
                int n = 0;
                foreach (var bug in bugs) if (bug.live) n++;
                return n;
            }
        }

        /// <summary>For tests: barrels and candies on the road now.</summary>
        public int BarrelCount
        {
            get
            {
                int n = 0;
                foreach (var tile in tiles) n += tile.barrels.Count;
                return n;
            }
        }

        public int CandyCount
        {
            get
            {
                int n = 0;
                foreach (var tile in tiles) n += tile.candies.Count;
                return n;
            }
        }

        /// <summary>For tests (a bot that runs well): no barrel blocks across x between fromZ and toZ (road space).</summary>
        public bool LaneClear(float x, float fromZ, float toZ)
        {
            float reach = setup.barrelRadius + setup.bodyRadius + 0.1f;
            foreach (var tile in tiles)
            {
                foreach (var barrel in tile.barrels)
                {
                    var p = tile.root.localPosition + barrel.t.localPosition;
                    if (p.z < fromZ || p.z > toZ) continue;
                    if (Mathf.Abs(p.x - x) < reach) return false;
                }
            }
            return true;
        }

        /// <summary>A barrel the player ran into and is still behind (road space): which way round it, -1 or 1 across the road,
        /// to the nearest lane open in its row. 0: nothing in the way (a barrel not hit yet is the player's to dodge).</summary>
        public float WayRound(Vector3 local)
        {
            float reach = setup.barrelRadius + setup.bodyRadius;
            foreach (var tile in tiles)
            {
                if (local.z < tile.start - 2f || local.z > tile.start + setup.tileLength) continue;
                foreach (var barrel in tile.barrels)
                {
                    if (!barrel.bumped) continue;
                    var p = tile.root.localPosition + barrel.t.localPosition;
                    float dz = p.z - local.z, dx = local.x - p.x;
                    if (dz < 0f || dz > reach + 0.15f || Mathf.Abs(dx) >= reach) continue;
                    float best = dx, bestD = float.MaxValue;
                    for (int lane = 0; lane < 3 && barrel.row != null; lane++)
                    {
                        float d = Mathf.Abs(Lanes[lane] - local.x);
                        if ((barrel.row.shut & (1 << lane)) != 0 || d >= bestD) continue;
                        bestD = d;
                        best = Lanes[lane] - local.x;
                    }
                    return best < 0f ? -1f : 1f;
                }
            }
            return 0f;
        }

        /// <summary>Half the road's width.</summary>
        public float HalfWidth => setup.width * 0.5f;

        /// <summary>Makes the road (under parent, at the doorway, going out along outward) and unrolls it.</summary>
        public static RunnerRoad Make(Transform parent, Vector3 worldStart, Vector3 outward, Setup setup, int seed)
        {
            var go = new GameObject("Back_Road");
            go.transform.SetParent(parent, true);
            outward.y = 0f;
            go.transform.SetPositionAndRotation(worldStart, Quaternion.LookRotation(outward.normalized, Vector3.up));
            var road = go.AddComponent<RunnerRoad>();
            road.setup = setup;
            road.random = new System.Random(seed);
            road.Build();
            return road;
        }

        private void Build()
        {
            if (setup.pacing != null)
                plan = new RunnerRows(setup.pacing, random.Next(), setup.quietTiles * setup.tileLength, setup.dodgeSeconds, setup.farJumpSeconds, setup.gates);
            floorMesh = FloorMesh(setup.width, setup.tileLength);
            lightsMesh = LightsMesh(setup.width, setup.tileLength);
            if (setup.lampPairs > 0 && setup.lampPost != null && setup.lampGlow != null)
            {
                postsMesh = LampPostsMesh(setup);
                glowMesh = LampGlowMesh(setup);
            }
            lightsMaterial = setup.lights != null ? new Material(setup.lights) : null;
            if (lightsMaterial != null) lightsMaterial.name = setup.lights.name + " (Back Road)";
            SetColour(0f);
            TopSpeed = setup.topSpeed;
            if (setup.pacing != null && setup.pacing.bumpPuff != null && Application.isPlaying) EffectPool.Warm(setup.pacing.bumpPuff);
            if (setup.bugLook != null)
            {
                // The bugs are made now (the road opening is a calm moment), so a blast makes nothing new.
                for (int i = 0; i < setup.bugsMax * 2; i++) MakeBug();
                if (setup.blastEffects != null)
                    foreach (var fx in setup.blastEffects)
                        if (fx != null) EffectPool.Warm(fx);
                if (setup.blastSound != null || setup.punchSound != null || setup.faceLandSound != null || setup.biteSound != null)
                {
                    var sound = new GameObject("Blast Sound");
                    sound.transform.SetParent(transform, false);
                    blastSource = sound.AddComponent<AudioSource>();
                    blastSource.playOnAwake = false;
                    blastSource.spatialBlend = 1f;
                    blastSource.rolloffMode = AudioRolloffMode.Linear;
                    blastSource.minDistance = 8f;
                    blastSource.maxDistance = 60f;
                    blastSource.dopplerLevel = 0f;
                }
            }

            colliders = new GameObject("Colliders").transform;
            colliders.SetParent(transform, false);
            floorBox = Box("Floor", Vector3.zero, Vector3.one);
            leftWall = Box("Side Left", Vector3.zero, Vector3.one);
            rightWall = Box("Side Right", Vector3.zero, Vector3.one);
            FallEdge.AddSafeWalk(floorBox);

            // The road rolls out of the doorway, piece by piece.
            int count = setup.tilesAhead + 1;
            for (int i = 0; i < count; i++)
            {
                var tile = NewTile(i * setup.tileLength);
                tile.shownAt = Now + i * 0.12f;
                tiles.Add(tile);
            }
            FormedTo = count * setup.tileLength;
            FitColliders(0f, true);
        }

        private BoxCollider Box(string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(colliders, false);
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            return box;
        }

        private void OnDestroy()
        {
            if (floorBox != null) FallEdge.RemoveSafeWalk(floorBox);
            if (floorMesh != null) Destroy(floorMesh);
            if (lightsMesh != null) Destroy(lightsMesh);
            if (postsMesh != null) Destroy(postsMesh);
            if (glowMesh != null) Destroy(glowMesh);
            if (lightsMaterial != null) Destroy(lightsMaterial);
        }

        // ---------- each frame (Back Road Runner calls it) ----------

        /// <summary>
        /// Keeps the pieces from behind <paramref name="backS"/> to Tiles Ahead past <paramref name="playerS"/>, the
        /// colliders under the player, and the candies spinning.
        /// </summary>
        public void Tick(float playerS, float backS)
        {
            float tileLength = setup.tileLength;
            // The road always reaches Tiles Ahead pieces past the player. A piece behind everyone (the player and the
            // giant, with Tiles Behind to spare) goes to the front with new things on it; with none free, one behind
            // the player goes once the pool is full, else a new piece is made.
            float keepFrom = Mathf.Min(playerS, backS) - setup.tilesBehind * tileLength;
            float aheadTo = Mathf.Max(0f, playerS) + setup.tilesAhead * tileLength;
            int most = setup.tilesAhead + setup.tilesBehind + 5;
            for (int guard = 0; guard < 20 && FormedTo < aheadTo; guard++)
            {
                var first = tiles.Count > 0 ? tiles[0] : null;
                bool free = first != null && (first.start + tileLength < keepFrom ||
                                              (tiles.Count >= most && first.start + tileLength < playerS - 6f));
                Tile tile;
                if (free)
                {
                    tiles.RemoveAt(0);
                    Clear(first);
                    tile = first;
                    tile.start = FormedTo;
                    tile.root.localPosition = new Vector3(0f, 0f, tile.start);
                    Fill(tile);
                }
                else tile = NewTile(FormedTo);
                tile.shownAt = Now;
                tile.root.localScale = new Vector3(1f, 1f, 0.001f);
                tiles.Add(tile);
                FormedTo += tileLength;
            }
            FitColliders(playerS, false);

            float now = Now;
            foreach (var tile in tiles)
            {
                // Unrolling: grows out along the road.
                float u = Mathf.Clamp01((now - tile.shownAt) / UnrollSeconds);
                var scale = new Vector3(1f, 1f, Mathf.Max(0.001f, u * u * (3f - 2f * u)));
                if (tile.root.localScale != scale) tile.root.localScale = scale;
                // The ground shake: a quick bounce that dies away.
                float y = 0f;
                float since = now - tile.shakeAt;
                if (since >= 0f && since < 0.6f) y = -tile.shake * Mathf.Sin(since * 30f) * Mathf.Exp(-since * 7f);
                var p = tile.root.localPosition;
                if (!Mathf.Approximately(p.y, y)) tile.root.localPosition = new Vector3(p.x, y, p.z);
                foreach (var candy in tile.candies)
                {
                    candy.spin += 120f * Step;
                    candy.t.localRotation = Quaternion.Euler(0f, candy.spin, 0f);
                    var cp = candy.t.localPosition;
                    cp.y = candy.y + 0.05f * Mathf.Sin(now * 2.5f + candy.spin * 0.01f);
                    // A shower candy: falls (gathering speed), then a little bounce, then bobs like the rest.
                    float dropped = now - candy.dropAt;
                    if (dropped < DropSeconds)
                    {
                        float fall = Mathf.Clamp01(dropped / DropSeconds);
                        cp.y = Mathf.Lerp(candy.dropFrom, cp.y, fall * fall);
                    }
                    else if (dropped < DropSeconds + DropBounceSeconds)
                    {
                        float v = (dropped - DropSeconds) / DropBounceSeconds;
                        cp.y += 0.3f * Mathf.Sin(Mathf.PI * v) * (1f - v);
                    }
                    candy.t.localPosition = cp;
                }
            }
            Fly(now);
            Wobble(now);
            if (Blasts && setup.bugLook != null) TryBlast(playerS, now);
            MoveBugs(playerS, now);
        }

        // The floor and side walls: along the road around the player (from the doorway at the nearest), moved only
        // when the player has gone a good way (so physics isn't rebuilt every frame).
        private void FitColliders(float playerS, bool force)
        {
            float from = Mathf.Max(-0.6f, playerS - 40f);
            float to = Mathf.Min(FormedTo, playerS + 120f);
            if (!force && !float.IsNaN(collidersFrom) && Mathf.Abs(from - collidersFrom) < 8f && to <= collidersTo + 0.01f &&
                to > playerS + 30f) return;
            to = Mathf.Max(to, from + 1f);
            collidersFrom = from;
            collidersTo = to;
            float mid = (from + to) * 0.5f, length = to - from;
            floorBox.center = new Vector3(0f, -0.25f, mid);
            floorBox.size = new Vector3(setup.width, 0.5f, length);
            leftWall.center = new Vector3(-HalfWidth - 0.1f, 1.25f, mid);
            leftWall.size = new Vector3(0.2f, 2.5f, length);
            rightWall.center = new Vector3(HalfWidth + 0.1f, 1.25f, mid);
            rightWall.size = new Vector3(0.2f, 2.5f, length);
        }

        // ---------- pieces ----------

        private Tile NewTile(float start)
        {
            var tile = new Tile { start = start };
            tile.root = new GameObject("Piece").transform;
            tile.root.SetParent(transform, false);
            tile.root.localPosition = new Vector3(0f, 0f, start);
            tile.root.localScale = new Vector3(1f, 1f, 0.001f);
            var floor = new GameObject("Floor");
            floor.transform.SetParent(tile.root, false);
            floor.AddComponent<MeshFilter>().sharedMesh = floorMesh;
            var fr = floor.AddComponent<MeshRenderer>();
            fr.sharedMaterial = setup.floor;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lights = new GameObject("Lights");
            lights.transform.SetParent(tile.root, false);
            lights.AddComponent<MeshFilter>().sharedMesh = lightsMesh;
            var lr = lights.AddComponent<MeshRenderer>();
            lr.sharedMaterial = lightsMaterial;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            if (postsMesh != null)
            {
                Part(tile.root, "Lamp Posts", postsMesh, setup.lampPost);
                Part(tile.root, "Lamp Glow", glowMesh, setup.lampGlow);
            }
            if (setup.roadside != null && setup.roadside.Length > 0)
            {
                // One of the baked roadsides; the piece keeps it when it moves to the front.
                var side = setup.roadside[random.Next(0, setup.roadside.Length)];
                if (side != null && side.mesh != null)
                {
                    tile.own = side;
                    tile.side = Part(tile.root, "Roadside", side.mesh, side.materials);
                }
            }
            Fill(tile);
            return tile;
        }

        // The scenery for where this piece lies now: only meshes and materials change hands, nothing is made after the
        // piece's first time out there.
        private void Scenery(Tile tile)
        {
            if (setup.scenery == null) return;
            var (ground, props) = setup.scenery(tile.start);
            Show(tile, ref tile.side, "Roadside", props != null ? ground : tile.own);
            Show(tile, ref tile.props, "Scenery", props);
        }

        private static void Show(Tile tile, ref GameObject part, string name, BackRoadSide.Piece piece)
        {
            if (piece == null || piece.mesh == null)
            {
                if (part != null) part.SetActive(false);
                return;
            }
            if (part == null) part = Part(tile.root, name, piece.mesh, piece.materials);
            part.SetActive(true);
            var filter = part.GetComponent<MeshFilter>();
            if (filter.sharedMesh == piece.mesh) return;
            filter.sharedMesh = piece.mesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = piece.materials;
        }

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material material) =>
            Part(parent, name, mesh, new[] { material });

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = materials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        private void Clear(Tile tile)
        {
            foreach (var barrel in tile.barrels) PutAway(barrel);
            tile.barrels.Clear();
            foreach (var candy in tile.candies) PutAway(candy);
            tile.candies.Clear();
            tile.rows.Clear();
        }

        private float Rand => (float)random.NextDouble();

        private float Now => setup.clock != null ? setup.clock().now : Time.time;
        private float Step => setup.clock != null ? setup.clock().step : Time.deltaTime;

        private static readonly float[] Lanes = { -1.6f, 0f, 1.6f };

        // New barrels and candies on a piece (user: obstacles that can't be walked through, candies on the road). The rows
        // go by road metres, not by piece (pieces are filled in order, front last): Row Gap apart, see Setup.
        private void Fill(Tile tile)
        {
            Scenery(tile);
            if (plan != null)
            {
                FillPlanned(tile);
                return;
            }
            float d = Mathf.Clamp01(Difficulty);
            float length = setup.tileLength;
            float quietTo = setup.quietTiles * length;
            if (tile.start + length <= quietTo + 0.01f)
            {
                // The first pieces: no barrels, a candy line down the middle to show the way.
                CandyLine(tile, 1, 2f, length - 1f, 1.2f);
                return;
            }
            if (float.IsNaN(nextRowZ)) nextRowZ = Mathf.Max(quietTo, tile.start) + 2f;
            while (nextRowZ < tile.start + length)
            {
                if (nextRowZ >= tile.start) PlaceRow(tile, nextRowZ - tile.start, d);
                gapBefore = RowGap(nextRowZ);
                nextRowZ += gapBefore;
            }
            // Now and then an extra line somewhere.
            if (Rand < 0.35f)
            {
                int lane = random.Next(0, 3);
                float a = Rand * (length * 0.5f);
                CandyLine(tile, lane, a, a + 3f, 1f, true);
            }
        }

        // The planned rows and candies that lie on this piece.
        private void FillPlanned(Tile tile)
        {
            float end = tile.start + setup.tileLength;
            plan.PlanTo(end, TopSpeed);
            while (plan.TakeRow(end, out var planned))
            {
                Count(planned.gap);
                Shut(tile, new Row { z = planned.s - tile.start }, planned.shut);
            }
            while (plan.TakeCandy(end, out var candy)) PlaceCandy(tile, new Vector3(candy.x, setup.candyHeight, candy.s - tile.start));
        }

        // Metres to the next row after one at road metre z: shorter further on, never under Dodge Seconds at Top Speed.
        private float RowGap(float z)
        {
            float quietTo = setup.quietTiles * setup.tileLength;
            float k = Mathf.Clamp01((z - quietTo) / Mathf.Max(1f, setup.rowGapMetres));
            float gap = Mathf.Lerp(setup.rowGapStart, setup.rowGapEnd, k) + (Rand - 0.5f) * 2f;
            return Mathf.Max(gap, MinGap);
        }

        /// <summary>The shortest gap between two rows now (metres): Dodge Seconds at Top Speed.</summary>
        public float MinGap => Mathf.Max(0.5f, setup.dodgeSeconds) * Mathf.Max(1f, TopSpeed);

        private void PlaceRow(Tile tile, float z, float d)
        {
            Count(gapBefore);
            // The free lane: anywhere, and harder further on (it jumps from side to side) ... but when this row comes
            // soon after the last (under Far Jump Seconds at Top Speed), only a lane one step from every lane that was
            // free there: nobody has to cross the whole road in no time.
            int free = random.Next(0, 3);
            bool far = gapBefore >= setup.farJumpSeconds * Mathf.Max(1f, TopSpeed);
            if (far)
            {
                if (d > 0.5f && Rand < d && free == laneFreeLast) free = (free + 1 + random.Next(0, 2)) % 3;
            }
            else
            {
                var near = new List<int>();
                for (int lane = 0; lane < 3; lane++)
                {
                    bool ok = true;
                    for (int was = 0; was < 3; was++)
                        if ((lastFreeMask & (1 << was)) != 0 && Mathf.Abs(lane - was) > 1) ok = false;
                    if (ok) near.Add(lane);
                }
                if (near.Count > 0 && !near.Contains(free)) free = near[random.Next(0, near.Count)];
            }
            laneFreeLast = free;
            int shut = d < 0.25f ? 1 : (Rand < 0.35f + 0.5f * d ? 2 : 1);
            var shutLanes = new List<int>();
            for (int lane = 0; lane < 3; lane++) if (lane != free) shutLanes.Add(lane);
            while (shutLanes.Count > shut) shutLanes.RemoveAt(random.Next(0, shutLanes.Count));
            var row = new Row { z = z };
            int lanes = 0;
            foreach (int lane in shutLanes) lanes |= 1 << lane;
            Shut(tile, row, lanes);
            lastFreeMask = 7 & ~row.shut;
            // Candies down the free lane, through the gap.
            CandyLine(tile, free, z - 2.4f, z + 2.4f, 1.2f);
        }

        private void Count(float gap)
        {
            Rows++;
            if (gap >= float.MaxValue) return;
            LastGap = gap;
            ShortestGap = Mathf.Min(ShortestGap, gap);
        }

        // The row's barrels: two side by side shut a lane.
        private void Shut(Tile tile, Row row, int lanes)
        {
            row.shut = lanes;
            for (int lane = 0; lane < 3; lane++)
            {
                if ((lanes & (1 << lane)) == 0) continue;
                PlaceBarrel(tile, Lanes[lane] - setup.barrelRadius, row.z, row, lane);
                PlaceBarrel(tile, Lanes[lane] + setup.barrelRadius, row.z, row, lane);
            }
            tile.rows.Add(row);
        }

        private void CandyLine(Tile tile, int lane, float fromZ, float toZ, float step, bool avoidBarrels = false)
        {
            for (float z = Mathf.Max(0.4f, fromZ); z <= Mathf.Min(setup.tileLength - 0.4f, toZ) + 0.001f; z += step)
            {
                var at = new Vector3(Lanes[lane], setup.candyHeight, z);
                if (avoidBarrels && NearBarrel(tile, at, setup.barrelRadius + 0.5f)) continue;
                PlaceCandy(tile, at);
            }
        }

        private void PlaceCandy(Tile tile, Vector3 at)
        {
            var candy = TakeCandy(tile.root);
            candy.t.localPosition = at;
            candy.y = at.y;
            candy.t.localScale = Vector3.one * setup.candyScale;
            tile.candies.Add(candy);
        }

        private static bool NearBarrel(Tile tile, Vector3 at, float within)
        {
            foreach (var b in tile.barrels)
            {
                var p = b.t.localPosition;
                float dx = p.x - at.x, dz = p.z - at.z;
                if (dx * dx + dz * dz < within * within) return true;
            }
            return false;
        }

        private void PlaceBarrel(Tile tile, float x, float z, Row row = null, int lane = -1)
        {
            Barrel barrel;
            if (spareBarrels.Count > 0) barrel = spareBarrels.Pop();
            else
            {
                barrel = new Barrel();
                barrel.go = new GameObject("Barrel");
                barrel.t = barrel.go.transform;
                var look = new GameObject("Look");
                look.transform.SetParent(barrel.t, false);
                look.transform.localScale = setup.barrelScale;
                look.AddComponent<MeshFilter>().sharedMesh = setup.barrelMesh;
                var r = look.AddComponent<MeshRenderer>();
                r.sharedMaterials = setup.barrelMaterials;
                var capsule = barrel.go.AddComponent<CapsuleCollider>();
                capsule.radius = setup.barrelRadius;
                capsule.height = Mathf.Max(setup.barrelHeight, setup.barrelRadius * 2f);
                capsule.center = new Vector3(0f, setup.barrelHeight * 0.5f, 0f);
                // Candies piled on top: a barrel of candies (user: "Fill the obstacle barrel with candies").
                for (int i = 0; i < setup.candiesOnBarrel; i++)
                {
                    var top = TakeCandy(barrel.t);
                    barrel.tops.Add(top);
                }
            }
            barrel.go.SetActive(true);
            barrel.t.SetParent(tile.root, false);
            barrel.t.localPosition = new Vector3(x, 0f, z);
            barrel.yaw = Rand * 360f;
            barrel.t.localRotation = Quaternion.Euler(0f, barrel.yaw, 0f);
            barrel.t.localScale = Vector3.one;
            barrel.bumped = false;
            barrel.row = row;
            barrel.lane = lane;
            for (int i = 0; i < barrel.tops.Count; i++)
            {
                var top = barrel.tops[i];
                if (top.t.parent != barrel.t) top.t.SetParent(barrel.t, false);
                top.go.SetActive(true);
                Dress(top);
                float a = i * Mathf.PI * 2f / Mathf.Max(1, barrel.tops.Count) + Rand;
                top.t.localPosition = new Vector3(Mathf.Cos(a) * setup.barrelRadius * 0.35f, setup.barrelHeight + 0.06f, Mathf.Sin(a) * setup.barrelRadius * 0.35f);
                top.t.localRotation = Quaternion.Euler(Rand * 40f - 20f, Rand * 360f, Rand * 40f - 20f);
                top.t.localScale = Vector3.one * setup.candyScale * 0.9f;
            }
            tile.barrels.Add(barrel);
        }

        private Piece TakeCandy(Transform parent)
        {
            Piece piece;
            if (spareCandies.Count > 0) piece = spareCandies.Pop();
            else
            {
                piece = new Piece();
                piece.go = new GameObject("Candy");
                piece.t = piece.go.transform;
                piece.filter = piece.go.AddComponent<MeshFilter>();
                piece.renderer = piece.go.AddComponent<MeshRenderer>();
                piece.renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            piece.t.SetParent(parent, false);
            piece.go.SetActive(true);
            piece.spin = Rand * 360f;
            piece.dropAt = -10f;
            Dress(piece);
            return piece;
        }

        // One of the candy looks (Back Road Runner's Candies), at random.
        private void Dress(Piece piece)
        {
            if (setup.candies == null || setup.candies.Length == 0) return;
            var look = setup.candies[random.Next(0, setup.candies.Length)];
            piece.filter.sharedMesh = look.mesh;
            piece.renderer.sharedMaterials = look.materials;
        }

        private void PutAway(Piece piece)
        {
            piece.go.SetActive(false);
            piece.t.SetParent(transform, false);
            spareCandies.Push(piece);
        }

        private void PutAway(Barrel barrel)
        {
            barrel.row = null;
            barrel.lane = -1;
            wobbling.Remove(barrel);
            barrel.go.SetActive(false);
            barrel.t.SetParent(transform, false);
            spareBarrels.Push(barrel);
        }

        // ---------- barrel blasts and bugs ----------

        // The bug math (one look a frame, no allocations). R1 = the next row ahead, Rb = the row after it. Path = R1's
        // free lane (of two, the one nearest the player). The first bug comes out of Rb at zb and runs at the player at
        // Bug Speed (sb); the player comes on at v. They meet Bug Dodge Seconds (td) after the player is through R1:
        //   meet zm = z1 + v * td;   the bug runs zb - zm, the player zm - p, in the same time t:
        //   t = (zb - zm) / sb   =>   blow Rb up when it is D = (zb - zm) * (v + sb) / sb ahead of the player.
        // Rb is asked once, when it comes into D (Blast Chance); it must shut the path lane (a barrel there to blow).
        // Too short a gap (zm past Rb) = no blast at that row.
        // By distance (Runner Pacing): only from Blast From on, one blast at a time; a lane next to the path must have been
        // open there already (the way round the bug), the row after must be within reach from both, and the barrels shake
        // for a moment before they go.
        private void TryBlast(float playerS, float now)
        {
            if (warnedRow != null)
            {
                if (now < warnedAt) return;
                Blast(warnedTile, warnedRow, warnedLane);
                warnedRow = null;
                return;
            }
            if (now < nextBlastAt) return;
            Tile t1 = null, tb = null;
            Row r1 = null, rb = null, rc = null;
            foreach (var tile in tiles)
            {
                foreach (var row in tile.rows)
                {
                    float z = tile.start + row.z;
                    if (z <= playerS + 0.3f) continue;
                    if (r1 == null) { r1 = row; t1 = tile; }
                    else if (rb == null) { rb = row; tb = tile; }
                    else { rc = row; break; }
                }
                if (rc != null) break;
            }
            if (rb == null || rb.asked) return;
            var pacing = setup.pacing;
            var here = default(RunnerPacing.Point);
            if (pacing != null)
            {
                if (tb.start + rb.z < pacing.blastFrom || BugsOut > 0) return;
                here = pacing.At(tb.start + rb.z);
            }
            float v = Mathf.Max(1f, PlayerSpeed), sb = Mathf.Max(0.5f, setup.bugSpeed);
            float z1 = t1.start + r1.z, zb = tb.start + rb.z;
            float zm = z1 + v * Mathf.Max(0f, pacing != null ? here.bugDodge : setup.bugDodgeSeconds);
            if (zm > zb - 0.5f)
            {
                rb.asked = true;   // the rows are too close for this speed: no bugs here
                return;
            }
            if (setup.gates != null && !setup.gates.BlastFits(playerS, zb, zm, v, out bool never))
            {
                if (never) rb.asked = true;   // (no bugs at a riddle)
                return;
            }
            float d = Mathf.Min(setup.blastMostAhead, (zb - zm) * (v + sb) / sb);
            float ahead = zb - playerS;
            // (The shaking comes first: it starts that much earlier.)
            float warn = pacing != null ? pacing.blastWarn : 0f;
            if (ahead > d + v * warn) return;
            rb.asked = true;
            if (ahead < d - 2.5f) return;   // came in late (a stumble, a jump in speed): skip this row
            if (pacing == null && Rand >= setup.blastChance) return;
            int path = PathLane(r1);
            if (path < 0 || (rb.shut & (1 << path)) == 0) return;   // the path is open at Rb too: nothing there to blow
            if (pacing != null)
            {
                int escape = RunnerRows.Escape(rb.shut, path);
                if (escape < 0 || (rc != null && (!RunnerRows.OpenNear(rc.shut, escape) || !RunnerRows.OpenNear(rc.shut, path)))) return;
                if (Rand >= here.blastChance) return;
                warnedTile = tb;
                warnedRow = rb;
                warnedLane = path;
                // (Come in a little late: a shorter shake, never none.)
                float shake = Mathf.Clamp((ahead - d) / v, warn * 0.5f, warn);
                warnedAt = now + shake;
                foreach (var b in tb.barrels)
                    if (b.row == rb && b.lane == path) Shaking(b, now, shake + 0.1f, 7f);
                LastBlastLane = path;
                LastMeetZ = zm;
                nextBlastAt = now + here.blastEvery;
                return;
            }
            if (Blast(tb, rb, path))
            {
                LastBlastLane = path;
                LastMeetZ = zm;
                nextBlastAt = now + setup.blastEvery;
            }
        }

        // The lane the player goes through a row by: its free lane; of two, the one nearest the player.
        private int PathLane(Row row)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int lane = 0; lane < 3; lane++)
            {
                if ((row.shut & (1 << lane)) != 0) continue;
                float d = Mathf.Abs(Lanes[lane] - PlayerX);
                if (d < bestD) { bestD = d; best = lane; }
            }
            return best;
        }

        // One lane of the row blows up: its barrels go (with a flash, smoke and a bang), the lane is open, and bugs run
        // out of it down that lane at the player.
        private bool Blast(Tile tile, Row row, int at)
        {
            bool any = false;
            for (int i = tile.barrels.Count - 1; i >= 0; i--)
            {
                var b = tile.barrels[i];
                if (b.row != row || b.lane != at) continue;
                tile.barrels.RemoveAt(i);
                PutAway(b);
                any = true;
            }
            if (!any) return false;
            float now = Now;
            row.shut &= ~(1 << at);
            float z = tile.start + row.z;
            var world = transform.TransformPoint(new Vector3(Lanes[at], 0f, z));
            if (setup.blastEffects != null)
                foreach (var fx in setup.blastEffects)
                    if (fx != null) EffectPool.Play(fx, world + Vector3.up * 0.5f, setup.blastEffectScale);
            if (blastSource != null && setup.blastSound != null)
            {
                blastSource.transform.position = world;
                blastSource.pitch = 0.9f + Rand * 0.2f;
                blastSource.PlayOneShot(setup.blastSound, setup.blastVolume);
            }
            int count = setup.pacing != null
                ? Mathf.Clamp(Mathf.FloorToInt(setup.pacing.At(z).bugs + 0.001f), 1, BugsMost)
                : random.Next(Mathf.Max(1, setup.bugsMin), Mathf.Max(setup.bugsMin, setup.bugsMax) + 1);
            // The first right where the barrels were (it runs at once), the rest behind it.
            for (int k = 0; k < count; k++) SpawnBug(Lanes[at], z + k * setup.bugGap, now + k * 0.12f);
            BlastCount++;
            return true;
        }

        private void SpawnBug(float x, float z, float born)
        {
            Bug bug = null;
            foreach (var b in bugs)
                if (!b.live)
                {
                    bug = b;
                    break;
                }
            bug ??= MakeBug();
            if (bug == null) return;
            bug.live = true;
            bug.x = x;
            bug.z = z;
            bug.born = born;
            bug.mode = 0;
            bug.t.localRotation = Quaternion.Euler(0f, 180f, 0f);
            bug.t.localPosition = new Vector3(x, 0f, z);
            bug.t.localScale = Vector3.one * (setup.bugScale * 0.2f);
            bug.go.SetActive(true);
            if (bug.anim != null) bug.anim.Play("run", 0, Rand);
        }

        // The bug's look: its model and Animator only (copied while switched off, so none of its own scripts ever
        // wake up), facing back down the road.
        private Bug MakeBug()
        {
            if (setup.bugLook == null || bugs.Count >= BugsMost) return null;
            var animator = setup.bugLook.GetComponentInChildren<Animator>(true);
            var source = animator != null ? animator.gameObject : setup.bugLook;
            var holder = new GameObject("Bug");
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            holder.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var copy = Instantiate(source, holder.transform, false);
            // Its smoke puffs go (a puff on a bone with bones under it keeps the bone, loses the puff).
            foreach (var ps in copy.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps == null) continue;
                if (ps.transform.childCount == 0) DestroyImmediate(ps.gameObject);
                else
                {
                    if (ps.TryGetComponent(out ParticleSystemRenderer psr)) DestroyImmediate(psr);
                    DestroyImmediate(ps);
                }
            }
            foreach (var mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (var rb in copy.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
            foreach (var a in copy.GetComponentsInChildren<AudioSource>(true)) DestroyImmediate(a);
            // Its body: the bug prefab switches on one of its looks at random; so does this.
            var bodies = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            bool anyOn = false;
            foreach (var r in bodies) if (r.gameObject.activeSelf) anyOn = true;
            if (!anyOn && bodies.Length > 0) bodies[random.Next(0, bodies.Length)].gameObject.SetActive(true);
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            }
            var anim = copy.GetComponent<Animator>();
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
            var bug = new Bug { go = holder, t = holder.transform, anim = anim };
            bugs.Add(bug);
            return bug;
        }

        // The bugs run down their lanes at Bug Speed, hop over barrels in the way, and go once well behind the player.
        private void MoveBugs(float playerS, float now)
        {
            float dt = Step;
            foreach (var bug in bugs)
            {
                if (!bug.live) continue;
                if (bug.mode == 3)
                {
                    Fling(bug, now, dt);
                    continue;
                }
                if (bug.mode != 0) continue;
                float age = now - bug.born;
                if (age > 0f) bug.z -= setup.bugSpeed * dt;
                // Out of the blast: small to full size, with a jump.
                float grow = Mathf.Clamp01(age / 0.25f);
                bug.t.localScale = Vector3.one * (setup.bugScale * Mathf.Lerp(0.2f, 1f, grow));
                float y = age > 0f && age < 0.45f ? 0.6f * Mathf.Sin(age / 0.45f * Mathf.PI) : 0f;
                foreach (var tile in tiles)
                {
                    if (bug.z < tile.start - 1.5f || bug.z > tile.start + setup.tileLength + 1.5f) continue;
                    foreach (var barrel in tile.barrels)
                    {
                        var p = tile.root.localPosition + barrel.t.localPosition;
                        float dz = (p.z - bug.z) / 1.1f;
                        if (Mathf.Abs(p.x - bug.x) > 0.9f || Mathf.Abs(dz) >= 1f) continue;
                        y = Mathf.Max(y, (setup.barrelHeight + 0.1f) * (1f - dz * dz));
                    }
                }
                bug.t.localPosition = new Vector3(bug.x, y, bug.z);
                if (bug.z < playerS - 10f || bug.z < -2f) Retire(bug);
                else if (age > 0.1f && Punched(bug)) Retire(bug);
            }
            if (onFace != null) OnFace(onFace, now, dt);
        }

        // ---------- the face jump ----------

        // The bug leaps from the road to the face, then clings: belly to the player, head up, wiggling a little (as
        // the house roaches' cling); bites every Face Bite Seconds; a slap or punch knocks it off.
        private void OnFace(Bug bug, float now, float dt)
        {
            if (faceHead == null)
            {
                Knock(bug, false, now);
                return;
            }
            float wiggle = Mathf.Sin((now + bug.x * 3.1f) * 1.7f) * 12f;
            float sway = Mathf.Sin((now + bug.x) * 2.3f) * 0.02f;
            var o = setup.faceOffset;
            var spot = faceHead.position + faceHead.right * (o.x + sway) + faceHead.up * o.y + faceHead.forward * o.z;
            var turn = Quaternion.LookRotation(faceHead.up, faceHead.forward) * Quaternion.AngleAxis(wiggle, Vector3.up);
            if (bug.mode == 1)
            {
                float u = Mathf.Clamp01((now - bug.modeAt) / Mathf.Max(0.05f, setup.faceLeapSeconds));
                var at = Vector3.Lerp(bug.from, spot, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.35f);
                bug.t.SetPositionAndRotation(at, Quaternion.Slerp(bug.fromTurn, turn, u));
                bug.t.localScale = Vector3.one * Mathf.Lerp(setup.bugScale, setup.faceScale, u);
                if (u >= 1f)
                {
                    bug.mode = 2;
                    bug.nextBite = now + setup.faceBiteSeconds;
                    if (bug.anim != null) bug.anim.speed = 0.35f;   // crawling on the face
                }
            }
            else
            {
                bug.t.SetPositionAndRotation(spot, turn);
                bug.t.localScale = Vector3.one * setup.faceScale;
                if (now >= bug.nextBite)
                {
                    bug.nextBite = now + setup.faceBiteSeconds;
                    Bites++;
                    FaceSound(setup.biteSound, spot);
                    if (bug.anim != null) bug.anim.Play("bite", 0, 0f);
                }
                else if (bug.anim != null && now - (bug.nextBite - setup.faceBiteSeconds) > 0.6f &&
                         !bug.anim.GetCurrentAnimatorStateInfo(0).IsName("run"))
                    bug.anim.Play("run", 0, 0f);
            }
            // A slap: a hand coming into reach of its body fast enough (its own speed, the bug's moving taken off).
            var body = bug.t.position + faceHead.forward * (0.1f * setup.faceScale);
            var moved = body - bug.lastAt;
            bool first = bug.lastAt == Vector3.zero;
            bug.lastAt = body;
            var fists = Fist.All;
            float reach2 = setup.slapReach * setup.slapReach;
            for (int i = 0; i < fists.Count && i < handLast.Length; i++)
            {
                var fist = fists[i];
                if (fist == null || !fist.isActiveAndEnabled) continue;
                var hand = fist.Knuckles;
                bool touching = (hand - body).sqrMagnitude <= reach2;
                if (handKnown[i] && !first && bug.mode == 2 &&
                    SpiderBrain.SlapsFace(handLast[i], hand, moved, dt, body, setup.slapReach, handTouching[i], setup.slapSpeed))
                {
                    SlappedOff++;
                    Knock(bug, true, now);
                    handLast[i] = hand;
                    handTouching[i] = true;
                    return;
                }
                handLast[i] = hand;
                handKnown[i] = true;
                handTouching[i] = touching;
            }
        }

        // Off the face: flung away from the player (slapped) or just dropped, spinning; it pops when it lands.
        private void Knock(Bug bug, bool slapped, float now)
        {
            if (onFace == bug) onFace = null;
            bug.mode = 3;
            bug.modeAt = now;
            var away = faceHead != null ? bug.t.position - faceHead.position : transform.forward;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = transform.forward;
            bug.fling = away.normalized * (slapped ? 3f : 1f) + Vector3.up * (slapped ? 2f : 0.5f);
            if (bug.anim != null) bug.anim.speed = 1f;
            if (slapped) FaceSound(setup.knockSound, bug.t.position);
        }

        private void Fling(Bug bug, float now, float dt)
        {
            bug.fling += Physics.gravity * dt;
            bug.t.position += bug.fling * dt;
            bug.t.Rotate(Vector3.right, 540f * dt, Space.Self);
            float floor = transform.position.y;
            if (now - bug.modeAt > 0.25f && (bug.t.position.y <= floor + 0.05f || now - bug.modeAt > 1.2f))
            {
                if (setup.blastEffects != null && setup.blastEffects.Length > 0 && setup.blastEffects[setup.blastEffects.Length - 1] != null)
                    EffectPool.Play(setup.blastEffects[setup.blastEffects.Length - 1], bug.t.position + Vector3.up * 0.2f, setup.blastEffectScale * 0.5f);
                Retire(bug);
            }
        }

        private void FaceSound(AudioClip clip, Vector3 at)
        {
            if (clip == null || blastSource == null) return;
            blastSource.transform.position = at;
            blastSource.pitch = 0.95f + Rand * 0.15f;
            blastSource.PlayOneShot(clip, setup.faceVolume);
        }

        /// <summary>The run is over (caught): a bug on the face pops off at once.</summary>
        public void DropFace()
        {
            var bug = onFace;
            if (bug == null) return;
            onFace = null;
            if (setup.blastEffects != null && setup.blastEffects.Length > 0 && setup.blastEffects[setup.blastEffects.Length - 1] != null)
                EffectPool.Play(setup.blastEffects[setup.blastEffects.Length - 1], bug.t.position, setup.blastEffectScale * 0.5f);
            Retire(bug);
        }

        // A fist punch on the bug: a closed hand moving at Punch Speed or more (the hand's own speed, not the road's
        // carry), its knuckles within Punch Reach of the bug across the road and no higher than Punch Height over it.
        private bool Punched(Bug bug)
        {
            var fists = Fist.All;
            for (int i = 0; i < fists.Count; i++)
            {
                var fist = fists[i];
                if (fist == null || !fist.isActiveAndEnabled || !fist.IsFist) continue;
                if (fist.HandVelocity.magnitude < setup.punchSpeed) continue;
                var k = transform.InverseTransformPoint(fist.Knuckles);
                float dx = k.x - bug.x, dz = k.z - bug.z;
                if (dx * dx + dz * dz > setup.punchReach * setup.punchReach || k.y > setup.punchHeight || k.y < -0.3f) continue;
                var at = bug.t.position + Vector3.up * 0.3f;
                if (setup.blastEffects != null && setup.blastEffects.Length > 0 && setup.blastEffects[setup.blastEffects.Length - 1] != null)
                    EffectPool.Play(setup.blastEffects[setup.blastEffects.Length - 1], at, setup.blastEffectScale * 0.6f);
                if (setup.punchSound != null && blastSource != null)
                {
                    blastSource.transform.position = at;
                    blastSource.pitch = 0.95f + Rand * 0.15f;
                    blastSource.PlayOneShot(setup.punchSound, setup.punchVolume);
                }
                BugsPunched++;
                return true;
            }
            return false;
        }

        private static void Retire(Bug bug)
        {
            bug.live = false;
            bug.mode = 0;
            bug.lastAt = Vector3.zero;
            if (bug.anim != null) bug.anim.speed = 1f;
            bug.go.SetActive(false);
        }

        /// <summary>
        /// A bug the player just ran into (road space, across the floor): it pops; its spot (world), or null. The
        /// runner treats it like a barrel bump.
        /// </summary>
        public Vector3? BugHit(Vector3 local)
        {
            float reach = setup.bugRadius + setup.bodyRadius;
            foreach (var bug in bugs)
            {
                if (!bug.live || bug.mode != 0 || Now < bug.born) continue;
                if (Mathf.Abs(bug.x - local.x) > reach || Mathf.Abs(bug.z - local.z) > reach) continue;
                var at = bug.t.position;
                var cam = Camera.main;
                if (setup.faceJump && onFace == null && cam != null && !PopBugs)
                {
                    // Onto the face.
                    onFace = bug;
                    faceHead = cam.transform;
                    bug.mode = 1;
                    bug.modeAt = Now;
                    bug.from = at;
                    bug.fromTurn = bug.t.rotation;
                    bug.lastAt = Vector3.zero;
                    FaceJumps++;
                    FaceSound(setup.faceLandSound, at);
                    return at;
                }
                if (setup.blastEffects != null && setup.blastEffects.Length > 0 && setup.blastEffects[setup.blastEffects.Length - 1] != null)
                    EffectPool.Play(setup.blastEffects[setup.blastEffects.Length - 1], at + Vector3.up * 0.3f, setup.blastEffectScale * 0.5f);
                Retire(bug);
                return at;
            }
            return null;
        }

        /// <summary>
        /// A little candy shower (user pick R2, 2026-12-15: the 100 m milestones): Count candies fall from Height metres
        /// above the candy height onto the road between From S and From S + Spread (road metres), over the three lanes,
        /// not on a barrel. They are picked like the others (points, speed). Returns how many fell (only on road pieces
        /// already there).
        /// </summary>
        public int Shower(float fromS, int count, float spread = 6f, float height = 3.5f)
        {
            int fell = 0;
            float now = Now;
            for (int i = 0; i < count * 3 && fell < count; i++)
            {
                float s = fromS + Rand * Mathf.Max(0.5f, spread);
                Tile tile = null;
                foreach (var t in tiles)
                    if (s >= t.start + 0.4f && s <= t.start + setup.tileLength - 0.4f) { tile = t; break; }
                if (tile == null) continue;
                var at = new Vector3(Lanes[random.Next(0, Lanes.Length)] + (Rand - 0.5f) * 0.6f, setup.candyHeight, s - tile.start);
                if (NearBarrel(tile, at, setup.barrelRadius + 0.4f)) continue;
                var candy = TakeCandy(tile.root);
                candy.t.localPosition = at + Vector3.up * height;
                candy.y = at.y;
                candy.dropFrom = at.y + height;
                candy.dropAt = now + fell * 0.08f;
                candy.t.localScale = Vector3.one * setup.candyScale;
                tile.candies.Add(candy);
                fell++;
            }
            return fell;
        }

        // Half the way between two of a riddle's candies side by side, in metres.
        private const float TreatSide = 0.25f;

        /// <summary>
        /// A riddle's candies: Count of them in one lane, from From S to To S (road metres), dropping a little as they show.
        /// More than five lie two by two, close enough to run through both.
        /// They are the road's own (points, speed, the magnet). Returns how many there are.
        /// </summary>
        public int Treat(int lane, float fromS, float toS, int count)
        {
            int fell = 0;
            float now = Now;
            int wide = count > 5 ? 2 : 1, rows = (count + wide - 1) / wide;
            for (int i = 0; i < count; i++)
            {
                float s = rows > 1 ? Mathf.Lerp(fromS, toS, i / wide / (rows - 1f)) : fromS;
                // (An odd last one lies in the middle.)
                float side = wide == 1 || (i == count - 1 && count % 2 == 1) ? 0f : (i % 2 == 0 ? -TreatSide : TreatSide);
                Tile tile = null;
                foreach (var t in tiles)
                    if (s >= t.start && s < t.start + setup.tileLength) { tile = t; break; }
                if (tile == null) continue;
                var candy = TakeCandy(tile.root);
                candy.y = setup.candyHeight;
                candy.dropFrom = candy.y + 0.9f;
                candy.dropAt = now + i * 0.05f;
                candy.t.localPosition = new Vector3(Lanes[Mathf.Clamp(lane, 0, 2)] + side, candy.dropFrom, s - tile.start);
                candy.t.localScale = Vector3.one * setup.candyScale;
                tile.candies.Add(candy);
                fell++;
            }
            return fell;
        }

        /// <summary>Where the riddle walls stand (null: a road without them).</summary>
        public RunnerGatePlan Gates => setup.gates;

        // ---------- the player and the giant ----------

        /// <summary>How far candies come flying to the player from now, in metres (0: they don't; Runner Extras).</summary>
        public float Magnet { get; set; }
        private const float MagnetSpeed = 11f;

        /// <summary>The next bug the player runs into pops instead of leaping on the face (the shield; Runner Extras).</summary>
        public bool PopBugs { get; set; }

        private Barrel lastBumped;

        private void Shaking(Barrel barrel, float now, float seconds, float degrees)
        {
            barrel.wobbleAt = now;
            barrel.wobbleFor = Mathf.Max(0.05f, seconds);
            barrel.wobbleBy = degrees;
            if (!wobbling.Contains(barrel)) wobbling.Add(barrel);
        }

        // The barrels wobbling: tipping to and fro, less and less.
        private void Wobble(float now)
        {
            for (int i = wobbling.Count - 1; i >= 0; i--)
            {
                var b = wobbling[i];
                float u = (now - b.wobbleAt) / b.wobbleFor;
                float tip = u >= 1f ? 0f : b.wobbleBy * (1f - u) * Mathf.Sin((now - b.wobbleAt) * 24f);
                b.t.localRotation = Quaternion.Euler(tip * 0.4f, 0f, tip) * Quaternion.Euler(0f, b.yaw, 0f);
                if (u >= 1f) wobbling.RemoveAt(i);
            }
        }

        /// <summary>The barrel bumped last goes (the shield smashed it): its lane is open.</summary>
        public void BreakBumped()
        {
            if (lastBumped == null) return;
            foreach (var tile in tiles)
            {
                if (!tile.barrels.Remove(lastBumped)) continue;
                PutAway(lastBumped);
                break;
            }
            lastBumped = null;
        }

        /// <summary>Candies within Pick Radius of the player (road space, across the floor) are picked: how many.</summary>
        public int Pick(Vector3 local)
        {
            int picked = 0;
            float r2 = setup.pickRadius * setup.pickRadius;
            float wide = Mathf.Max(1f, Magnet);
            foreach (var tile in tiles)
            {
                if (local.z < tile.start - wide || local.z > tile.start + setup.tileLength + wide) continue;
                for (int i = tile.candies.Count - 1; i >= 0; i--)
                {
                    var candy = tile.candies[i];
                    var p = tile.root.localPosition + candy.t.localPosition;
                    float dx = p.x - local.x, dz = p.z - local.z;
                    if (dx * dx + dz * dz > r2)
                    {
                        // The magnet: it comes flying, and is picked once, when it's here.
                        if (Magnet > 0f && dx * dx + dz * dz < Magnet * Magnet)
                            candy.t.localPosition = Vector3.MoveTowards(candy.t.localPosition,
                                new Vector3(local.x, candy.t.localPosition.y, local.z - tile.root.localPosition.z), MagnetSpeed * Step);
                        continue;
                    }
                    tile.candies.RemoveAt(i);
                    PutAway(candy);
                    picked++;
                }
            }
            return picked;
        }

        /// <summary>
        /// A barrel the player just ran into (touching it, once a barrel): its spot (world), or null. Whole Row: the rest of its
        /// row doesn't count again (sliding along it is one bump), and the barrel wobbles.
        /// </summary>
        public Vector3? Bumped(Vector3 local, bool wholeRow = false)
        {
            lastBumped = null;
            float reach = setup.barrelRadius + setup.bodyRadius + 0.08f;
            foreach (var tile in tiles)
            {
                if (local.z < tile.start - 1.5f || local.z > tile.start + setup.tileLength + 1.5f) continue;
                foreach (var barrel in tile.barrels)
                {
                    if (barrel.bumped) continue;
                    var p = tile.root.localPosition + barrel.t.localPosition;
                    float dx = p.x - local.x, dz = p.z - local.z;
                    if (dx * dx + dz * dz > reach * reach) continue;
                    barrel.bumped = true;
                    lastBumped = barrel;
                    if (wholeRow)
                    {
                        foreach (var other in tile.barrels) if (other.row == barrel.row) other.bumped = true;
                        if (setup.pacing != null) Shaking(barrel, Now, setup.pacing.wobbleSeconds, setup.pacing.wobbleDegrees);
                    }
                    return barrel.t.position;
                }
            }
            return null;
        }

        /// <summary>
        /// The giant hopped from a to b (world): every barrel within reach of that line is eaten. Its candies fly to
        /// the mouth. Returns how many.
        /// </summary>
        public int Eat(Vector3 a, Vector3 b, float reach, Transform mouth)
        {
            var la = transform.InverseTransformPoint(a);
            var lb = transform.InverseTransformPoint(b);
            int eaten = 0;
            foreach (var tile in tiles)
            {
                if (Mathf.Max(la.z, lb.z) + reach < tile.start || Mathf.Min(la.z, lb.z) - reach > tile.start + setup.tileLength) continue;
                for (int i = tile.barrels.Count - 1; i >= 0; i--)
                {
                    var barrel = tile.barrels[i];
                    var p = tile.root.localPosition + barrel.t.localPosition;
                    if (DistanceToLine(new Vector2(p.x, p.z), new Vector2(la.x, la.z), new Vector2(lb.x, lb.z)) > reach) continue;
                    tile.barrels.RemoveAt(i);
                    foreach (var top in barrel.tops)
                    {
                        // Off the barrel and into the air (the barrel takes it back when it comes out of the pool again).
                        var piece = TakeCandy(transform);
                        piece.filter.sharedMesh = top.filter.sharedMesh;
                        piece.renderer.sharedMaterials = top.renderer.sharedMaterials;
                        piece.t.position = top.t.position;
                        piece.t.localScale = top.t.lossyScale;
                        flyers.Add(new Flyer { piece = piece, from = top.t.position, to = mouth, start = Now + UnityEngine.Random.value * 0.12f });
                    }
                    PutAway(barrel);
                    eaten++;
                }
            }
            return eaten;
        }

        private static float DistanceToLine(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        private void Fly(float now)
        {
            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                var f = flyers[i];
                float u = Mathf.Clamp01((now - f.start) / FlySeconds);
                if (f.to == null || u >= 1f)
                {
                    flyers.RemoveAt(i);
                    PutAway(f.piece);
                    continue;
                }
                var p = Vector3.Lerp(f.from, f.to.position, u * u);
                p.y += Mathf.Sin(u * Mathf.PI) * 0.8f;
                f.piece.t.position = p;
                f.piece.t.localScale = Vector3.one * Mathf.Lerp(setup.candyScale * 0.9f, setup.candyScale * 0.3f, u);
            }
        }

        /// <summary>
        /// The ground shakes from a landing at <paramref name="world"/>: every piece bounces, later and less further
        /// away (a wave at Shake Wave Speed). Strength 0 to 1 (1 = Shake Height).
        /// </summary>
        public void Shake(Vector3 world, float strength)
        {
            if (strength <= 0f) return;
            float at = transform.InverseTransformPoint(world).z;
            foreach (var tile in tiles)
            {
                float d = Mathf.Abs(tile.start + setup.tileLength * 0.5f - at);
                tile.shakeAt = Now + d / Mathf.Max(1f, setup.shakeWaveSpeed);
                tile.shake = setup.shakeHeight * strength / (1f + d / 25f);
            }
        }

        /// <summary>The road's lights: green (0, the giant far) to red (1, right behind).</summary>
        public void SetColour(float dangerNow)
        {
            danger = Mathf.Clamp01(dangerNow);
            if (lightsMaterial == null) return;
            var c = Color.Lerp(setup.safeColour, setup.dangerColour, danger);
            if (lightsMaterial.HasProperty("_BaseColor")) lightsMaterial.SetColor("_BaseColor", c);
            if (lightsMaterial.HasProperty("_Color")) lightsMaterial.SetColor("_Color", c);
            if (lightsMaterial.HasProperty("_EmissionColor")) lightsMaterial.SetColor("_EmissionColor", c);
        }

        // ---------- meshes ----------

        // A slab: the top at y 0, thick, with its sides (seen from above at the edges).
        private static Mesh FloorMesh(float width, float length)
        {
            float w = width * 0.5f, t = 0.3f;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 size)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, size.y)); uv.Add(new Vector2(size.x, size.y)); uv.Add(new Vector2(size.x, 0f));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            Quad(new Vector3(-w, 0f, 0f), new Vector3(-w, 0f, length), new Vector3(w, 0f, length), new Vector3(w, 0f, 0f), Vector3.up, new Vector2(width * 0.5f, length * 0.5f));
            Quad(new Vector3(-w, -t, 0f), new Vector3(-w, -t, length), new Vector3(-w, 0f, length), new Vector3(-w, 0f, 0f), Vector3.left, new Vector2(t, length * 0.5f));
            Quad(new Vector3(w, 0f, 0f), new Vector3(w, 0f, length), new Vector3(w, -t, length), new Vector3(w, -t, 0f), Vector3.right, new Vector2(t, length * 0.5f));
            var mesh = new Mesh { name = "Back Road Floor" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // The green lights on the floor: an edge line each side, runway dots along them every 1.5 m, and faint dashes
        // between the 3 lanes. Flat (no particles: user, "with less particles").
        private static Mesh LightsMesh(float width, float length)
        {
            float w = width * 0.5f;
            var v = new List<Vector3>();
            var tris = new List<int>();
            const float y = 0.012f;
            void Rect(float x0, float x1, float z0, float z1)
            {
                int i = v.Count;
                v.Add(new Vector3(x0, y, z0)); v.Add(new Vector3(x0, y, z1)); v.Add(new Vector3(x1, y, z1)); v.Add(new Vector3(x1, y, z0));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            void Dot(float x, float z, float r)
            {
                int c = v.Count;
                v.Add(new Vector3(x, y + 0.002f, z));
                const int sides = 8;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(x + Mathf.Cos(a) * r, y + 0.002f, z + Mathf.Sin(a) * r));
                }
                for (int k = 0; k < sides; k++)
                {
                    tris.Add(c);
                    tris.Add(c + 1 + (k + 1) % sides);
                    tris.Add(c + 1 + k);
                }
            }
            // Edge lines.
            Rect(-w + 0.04f, -w + 0.12f, 0f, length);
            Rect(w - 0.12f, w - 0.04f, 0f, length);
            // Runway dots inside the lines.
            for (float z = 0.75f; z < length; z += 1.5f)
            {
                Dot(-w + 0.32f, z, 0.07f);
                Dot(w - 0.32f, z, 0.07f);
            }
            // Lane dashes.
            for (float z = 0.3f; z < length; z += 2.4f)
            {
                Rect(-0.82f, -0.78f, z, z + 1f);
                Rect(0.78f, 0.82f, z, z + 1f);
            }
            var mesh = new Mesh { name = "Back Road Lights" };
            mesh.SetVertices(v);
            var n = new Vector3[v.Count];
            for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
            mesh.normals = n;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Where the lamps stand on a piece: Lamp Pairs along it, one each side.
        private static IEnumerable<(float side, float z)> Lamps(Setup s)
        {
            int n = Mathf.Max(1, s.lampPairs);
            for (int i = 0; i < n; i++)
            {
                float z = (i + 0.5f) * s.tileLength / n;
                yield return (-1f, z);
                yield return (1f, z);
            }
        }

        // The bulb's spot over the road's edge.
        private static float BulbX(Setup s, float side) => side * (s.width * 0.5f + s.postOut - s.armReach);
        private static float BulbY(Setup s) => s.postHeight - 0.24f;

        // The lamp posts of one piece: a bracket off the road's side, a post standing on it, an arm in over the road and
        // a hood over the bulb. Flat-shaded boxes and an 8-sided post (about 76 triangles a lamp).
        private static Mesh LampPostsMesh(Setup s)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) n.Add(normal);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            void Box(Vector3 c, Vector3 size)
            {
                var h = size * 0.5f;
                Vector3 P(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
                Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), Vector3.up);
                Face(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), Vector3.down);
                Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), Vector3.back);
                Face(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), Vector3.forward);
                Face(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), Vector3.left);
                Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), Vector3.right);
            }
            void Post(float x, float z, float r, float y0, float y1)
            {
                const int sides = 8;
                for (int k = 0; k < sides; k++)
                {
                    float a0 = (k + 0.5f) * Mathf.PI * 2f / sides, a1 = (k + 1.5f) * Mathf.PI * 2f / sides;
                    var p0 = new Vector3(x + Mathf.Cos(a0) * r, 0f, z + Mathf.Sin(a0) * r);
                    var p1 = new Vector3(x + Mathf.Cos(a1) * r, 0f, z + Mathf.Sin(a1) * r);
                    float am = (k + 1f) * Mathf.PI * 2f / sides;
                    var normal = new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am));
                    Face(p0 + Vector3.up * y0, p0 + Vector3.up * y1, p1 + Vector3.up * y1, p1 + Vector3.up * y0, normal);
                }
            }
            float half = s.width * 0.5f;
            foreach (var (side, z) in Lamps(s))
            {
                float px = side * (half + s.postOut);
                float bx = BulbX(s, side);
                // The bracket: out of the road's side, under the post (the road's slab is 0.3 m thick).
                float b0 = half - 0.05f, b1 = half + s.postOut + 0.15f;
                Box(new Vector3(side * (b0 + b1) * 0.5f, -0.15f, z), new Vector3(b1 - b0, 0.3f, 0.4f));
                Box(new Vector3(px, 0.1f, z), new Vector3(0.18f, 0.2f, 0.18f));
                Post(px, z, 0.055f, 0f, s.postHeight);
                Box(new Vector3(px, s.postHeight, z), new Vector3(0.14f, 0.08f, 0.14f));
                Box(new Vector3((px + bx) * 0.5f, s.postHeight - 0.1f, z), new Vector3(Mathf.Abs(px - bx) + 0.06f, 0.06f, 0.06f));
                Box(new Vector3(bx, s.postHeight - 0.16f, z), new Vector3(0.34f, 0.07f, 0.24f));
            }
            var mesh = new Mesh { name = "Back Road Lamp Posts" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // The lamps' painted light (no real lights): a bulb, a halo round it (both face down the road, the way the
        // player looks) and a pool of light on the road under it that stops at the road's edge. The colours are in the
        // mesh; the material is an additive soft dot.
        private static Mesh LampGlowMesh(Setup s)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var tris = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color colour)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                for (int k = 0; k < 4; k++) col.Add(colour);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            void Facing(Vector3 c, float size, Color colour)
            {
                float h = size * 0.5f;
                Quad(c + new Vector3(-h, -h, 0f), c + new Vector3(-h, h, 0f), c + new Vector3(h, h, 0f), c + new Vector3(h, -h, 0f),
                     new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), colour);
            }
            float half = s.width * 0.5f;
            foreach (var (side, z) in Lamps(s))
            {
                float bx = BulbX(s, side);
                var bulb = new Vector3(bx, BulbY(s), z);
                Facing(bulb, s.haloSize, s.haloColour);
                Facing(bulb, s.bulbSize, s.bulbColour);
                // The pool: centred a little in from under the bulb, cut at the road's edge (its UVs cut with it).
                float cx = bx - side * 0.35f;
                float x0 = cx - s.poolSize.x * 0.5f, x1 = cx + s.poolSize.x * 0.5f;
                float cut0 = Mathf.Max(x0, -half), cut1 = Mathf.Min(x1, half);
                if (cut1 <= cut0) continue;
                float u0 = (cut0 - x0) / s.poolSize.x, u1 = (cut1 - x0) / s.poolSize.x;
                float z0 = z - s.poolSize.y * 0.5f, z1 = z + s.poolSize.y * 0.5f;
                const float y = 0.02f;
                Quad(new Vector3(cut0, y, z0), new Vector3(cut0, y, z1), new Vector3(cut1, y, z1), new Vector3(cut1, y, z0),
                     new Vector2(u0, 0f), new Vector2(u0, 1f), new Vector2(u1, 1f), new Vector2(u1, 0f), s.poolColour);
            }
            var mesh = new Mesh { name = "Back Road Lamp Glow" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            var normals = new Vector3[v.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.back;
            mesh.normals = normals;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
