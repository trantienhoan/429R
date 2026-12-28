using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using Game.Locomotion;
using Game.Menus;
using Game.Saving;
using Game.Story;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Game.Runner
{
    /// <summary>
    /// The back road runner on the start rooftop's long south arm (user 2026-12-01), in place of its "NOTHING HERE YET"
    /// note while the tutorial fight is on (GAMESTAGES in Run In States, on the run's start rooftop only):
    /// 1. Walking deep into the arm (past Open At Z) opens it: the middle of the end wall sinks into the floor, a wide
    ///    green road (Runner Road) rolls out of it, and the tutorial board tells what is about to happen (once per save).
    /// 2. On the arm and the road the player can't teleport, arm swinging is on by itself (no button, it walks down the
    ///    road), and the road carries them (gently, a little faster the further they get). The stick and the arm
    ///    swing both add to it.
    /// 3. At the end of the arm (the note's old spot) or stepping onto the road: a big roar, the giant Fat Pumpkin
    ///    drops on the Fairy's spot and hops after them (Runner Giant). Nobody outruns it. The ground shakes more the
    ///    closer it is, and the road's lights turn red.
    /// By itself (Gate Games' Road switch, 2026-12-25; Back Road Runner.Solo): a line on the road starts the run, the catch is
    /// a playful one, then RETRY or HOME. With that switch off:
    /// 4. Caught = dead, the usual death with its HEE HEE, then the run starts over. Nothing is lost and there is no
    ///    revive (Death Without Loss). The run goes on the shared scoreboard (Runner Scores; a board in the arm shows
    ///    it), and a little EXP for playing comes on the next start.
    /// How hard it is goes by distance only (Runner Pacing, 2026-12-24): nobody is caught in the first 250 m, then he roars and
    /// the chase is real. Going back to the rooftop calls the run off. The numbers here by the clock are the old pacing's.
    /// Candies (only the Move Speed one, Candy_4) make the road carry the player faster for the rest of the run (Carry Per
    /// Candy). Score = metres down the road + Candy Points a candy. On Rooftop_Base_Z, put there with its look by
    /// Tools > 429 Game > Runner > Set Up Back Road Runner.
    /// </summary>
    [DisallowMultipleComponent]
    public partial class BackRoadRunner : MonoBehaviour
    {
        public enum Phase
        {
            Waiting,
            Opening,
            Board,
            Ready,
            Chasing,
            Caught,
        }

        [Header("When")]
        [Tooltip("GAMESTAGES states this rooftop must have come in (the run's start rooftop).")]
        [SerializeField] private string[] onlyWhenSpawnedIn = { "Walk Tuttorial" };
        [Tooltip("GAMESTAGES states the back road opens in: from the start of the run (the dark walk to the Fairy, user " +
                 "2026-12-16: \"unlock at the start of the game instead of waiting to free the fairy\") through the " +
                 "tutorial fight, before the seed piece is taken.")]
        [SerializeField] private string[] runInStates = { "Walk Tuttorial", "Move to Fairy", "Send death", "Stage 1 - The Start" };

        [Header("Where (the rooftop's own space)")]
        [Tooltip("The head past this Z (going south down the arm) opens the road.")]
        [SerializeField] private float openAtZ = -20f;
        [Tooltip("Half the arm's inside width.")]
        [SerializeField] private float armHalfWidth = 5.15f;
        [Tooltip("The arm starts here (south of it: no teleport, arm swing on, once the road is open).")]
        [SerializeField] private float armMouthZ = -8f;
        [Tooltip("The end of the arm (the old note's spot): the head in it drops the giant.")]
        [SerializeField] private Bounds end = new(new Vector3(0f, 2f, -31f), new Vector3(10.6f, 6f, 3.6f));
        [Tooltip("The road starts here, on the floor at the end wall's inside face ...")]
        [SerializeField] private Vector3 roadStart = new(0f, 0.02f, -32.78f);
        [Tooltip("... and goes out this way.")]
        [SerializeField] private Vector3 roadOutward = new(0f, 0f, -1f);
        [Tooltip("The Fairy's spot, if she can't be found.")]
        [SerializeField] private Vector3 fairySpot = Vector3.zero;

        [Header("The end wall")]
        [SerializeField] private Mesh wholeBattlements;
        [Tooltip("The battlements with the middle of the end wall cut out (made by the menu).")]
        [SerializeField] private Mesh openedBattlements;
        [Tooltip("The cut-out middle, which sinks into the floor.")]
        [SerializeField] private Mesh wallMiddle;
        [SerializeField] private string wallCollider = "Wall South End";
        [Tooltip("A whole end wall piece that sinks into the floor instead of the battlements' cut copy (the kit " +
                 "rooftop's end battlement; set by Build Kit Rooftop). It comes back when the road goes. Empty: as above.")]
        [SerializeField] private Transform endWallPiece;
        [SerializeField] private float doorWidth = 5.2f;
        [SerializeField] private float sinkSeconds = 1.2f;
        [SerializeField] private float sinkDepth = 3.2f;
        [SerializeField] private AudioClip sinkSound;
        [Range(0f, 1f)] [SerializeField] private float sinkVolume = 0.7f;

        [Header("The tutorial board")]
        [Tooltip("Shown once per save slot (it remembers this unlock).")]
        [SerializeField] private string boardUnlock = "Tutorial_Back_Road";
        [SerializeField] private string boardTitle = "THE BACK ROAD";
        [TextArea]
        [SerializeField] private string boardBody = "Something big is coming for you. RUN down the green road!\n" +
                                                    "The road carries you. Swing your arms or push the stick to go faster. No teleport here.\n" +
                                                    "Barrels block the way. Candies make you faster and give points.";
        [SerializeField] private string boardCloseLine = "Pull a trigger to go";

        [Header("The road")]
        [SerializeField] private float roadWidth = 4.8f;
        [SerializeField] private float tileLength = 12f;
        [SerializeField] private int tilesAhead = 4;
        [SerializeField] private int tilesBehind = 2;
        [Tooltip("The first pieces have no barrels.")]
        [SerializeField] private int quietTiles = 2;
        [SerializeField] private Material roadFloor;
        [Tooltip("The green lines and dots (a copy is tinted red as the giant comes close).")]
        [SerializeField] private Material roadLights;
        [SerializeField] private Color safeColour = new(0.55f, 1f, 0.45f, 1f);
        [SerializeField] private Color dangerColour = new(1f, 0.12f, 0.08f, 1f);
        [Tooltip("The lights are fully red with the giant this close (metres) ...")]
        [SerializeField] private float dangerNear = 5f;
        [Tooltip("... and start turning at this far.")]
        [SerializeField] private float dangerFar = 18f;

        [Header("Barrels (the whack barrels' look) and candies (the Move Speed candy's look, kept as it is)")]
        [SerializeField] private Mesh barrelMesh;
        [SerializeField] private Material[] barrelMaterials;
        [SerializeField] private Vector3 barrelScale = Vector3.one;
        [SerializeField] private float barrelRadius = 0.43f;
        [SerializeField] private float barrelHeight = 0.85f;
        [SerializeField] private int candiesOnBarrel = 2;
        [Tooltip("The candies on the road (user 2026-12-09: only the one that makes the player move faster, Candy_4): " +
                 "Runner > Back Road Speed Candies Only fills it.")]
        [SerializeField] private RunnerRoad.CandyLook[] candies;
        [SerializeField] private float candyScale = 1.4f;
        [SerializeField] private float candyHeight = 0.8f;
        [SerializeField] private float pickRadius = 0.6f;
        [SerializeField] private AudioClip candySound;
        [Range(0f, 1f)] [SerializeField] private float candyVolume = 0.5f;

        [Header("Moving")]
        [Tooltip("Metres a second the road carries the player as the chase starts ...")]
        [SerializeField] private float carrySpeed = 1.2f;
        [Tooltip("... up to this ...")]
        [SerializeField] private float carryMaxSpeed = 2.2f;
        [Tooltip("... after this many seconds of the chase (old pacing; by distance: Back Road Pacing).")]
        [SerializeField] private float carryRampSeconds = 60f;
        [Tooltip("Arm swinging on by itself here (no button), walking down the road.")]
        [SerializeField] private bool armSwingOn = true;
        [Tooltip("Bumping a barrel: walking slows to this share (old pacing; by distance: Back Road Pacing) ...")]
        [Range(0f, 1f)] [SerializeField] private float stumbleShare = 0.35f;
        [Tooltip("... for this long (the road's carry too).")]
        [SerializeField] private float stumbleSeconds = 0.7f;
        [SerializeField] private AudioClip bumpSound;
        [Range(0f, 1f)] [SerializeField] private float bumpVolume = 0.8f;
        [Tooltip("Each candy picked (user 2026-12-09: \"when Player eat more candies = moving faster\"): the road carries " +
                 "the player this many metres a second faster, until caught ...")]
        [SerializeField] private float carryPerCandy = 0.1f;
        [Tooltip("... but never more than this much faster (metres a second). 0 = candies give no speed.")]
        [SerializeField] private float candyCarryMost = 2f;

        [Header("Barrel rows (user 2026-12-09: time to move and dodge; closer further on, never too close)")]
        [Tooltip("Metres between barrel rows at the start of the road (old pacing; by distance: Back Road Pacing) ...")]
        [SerializeField] private float rowGapStart = 14f;
        [Tooltip("... coming down to this ...")]
        [SerializeField] private float rowGapEnd = 8f;
        [Tooltip("... over this many metres of road.")]
        [SerializeField] private float rowGapMetres = 500f;
        [Tooltip("Never closer than this many seconds of running at the player's top speed (road carry most + candy speed " +
                 "most + Walk Allowance, or faster if they go faster).")]
        [SerializeField] private float dodgeSeconds = 1.5f;
        [Tooltip("The free lane only jumps from one side of the road to the other when the rows are this many seconds " +
                 "apart at top speed; closer, it moves one lane at most.")]
        [SerializeField] private float farJumpSeconds = 2.4f;
        [Tooltip("Metres a second the player adds by walking (arm swing or stick), for the top speed above.")]
        [SerializeField] private float walkAllowance = 1.1f;

        [Header("Barrel blasts (user 2026-12-09: after a minute, a barrel row blows up on the player's path, bugs run at them)")]
        [Tooltip("Seconds into the chase before barrels start blowing up (old pacing; by distance: Back Road Pacing says where, " +
                 "how often and how many). -1 = never, in either.")]
        [SerializeField] private float blastAfterSeconds = 60f;
        [Tooltip("User 2026-12-09: \"they can barely dodge them bugs\". The path = the free lane of the next barrel row; the " +
                 "row after it blows up in that lane, timed so the first bug meets the player this many seconds after they " +
                 "come through the next row (time to step aside, or punch).")]
        [SerializeField] private float bugDodgeSeconds = 0.8f;
        [Tooltip("Never a blast further ahead than this (metres).")]
        [SerializeField] private float blastMostAhead = 32f;
        [Tooltip("Each row that could blow up does so with this chance ...")]
        [Range(0f, 1f)] [SerializeField] private float blastChance = 0.8f;
        [Tooltip("... but at most one blast every this many seconds.")]
        [SerializeField] private float blastEvery = 3f;
        [Tooltip("The bug that runs out (its look and run only: Cockroach). Empty = no blasts.")]
        [SerializeField] private GameObject bugLook;
        [SerializeField] private float bugScale = 1.6f;
        [Tooltip("Metres a second a bug runs down its lane at the player (on top of the player coming at it).")]
        [SerializeField] private float bugSpeed = 2.5f;
        [Tooltip("Bugs out of one blast (from, to).")]
        [SerializeField] private Vector2Int bugsPerBlast = new(2, 3);
        [Tooltip("Running into a bug: within this many metres of its middle (it pops, the player stumbles as on a barrel).")]
        [SerializeField] private float bugRadius = 0.35f;
        [Tooltip("User 2026-12-09: \"Player can still make a fist and punch them bugs\". A closed hand moving at least Punch " +
                 "Speed (metres a second, the hand's own speed) with its knuckles within Punch Reach of a bug (metres across " +
                 "the road) and no higher than Punch Height over the road pops it: no stumble.")]
        [SerializeField] private float punchReach = 0.55f;
        [SerializeField] private float punchHeight = 1.3f;
        [SerializeField] private float punchSpeed = 1f;
        [SerializeField] private AudioClip punchSound;
        [Range(0f, 1f)] [SerializeField] private float punchVolume = 0.9f;
        [Tooltip("User 2026-12-09: \"if Player hit them cockroaches, make them jump on Player's face\". A bug run into leaps " +
                 "onto the face (as the house roaches' cling: Face Offset from the eyes, belly to the player) and bites every " +
                 "Face Bite Seconds (a stumble each; no health lost) until any hand slaps or punches it off (Slap Speed or " +
                 "faster within Slap Reach). One at a time. Off = it pops on the spot (just the stumble).")]
        [SerializeField] private bool bugFaceJump = true;
        [SerializeField] private Vector3 faceOffset = new(0f, -0.13f, 0.4f);
        [SerializeField] private float faceScale = 1.1f;
        [SerializeField] private float faceBiteSeconds = 2f;
        [SerializeField] private float slapReach = 0.25f;
        [SerializeField] private float slapSpeed = 1.2f;
        [SerializeField] private AudioClip faceLandSound;
        [SerializeField] private AudioClip biteSound;
        [SerializeField] private AudioClip knockSound;
        [Tooltip("The blast's look (pooled effects: flash, burst, smoke; the last one is also the bug's pop).")]
        [SerializeField] private GameObject[] blastEffects;
        [SerializeField] private float blastEffectScale = 1f;
        [SerializeField] private AudioClip blastSound;
        [Range(0f, 1f)] [SerializeField] private float blastVolume = 0.8f;

        [Header("The giant")]
        [SerializeField] private RunnerGiant giantPrefab;

        [Header("The ground shakes")]
        [Tooltip("Its landings shake the road fully this close (metres) ...")]
        [SerializeField] private float shakeNear = 3f;
        [Tooltip("... and not at all from this far.")]
        [SerializeField] private float shakeFar = 30f;
        [Tooltip("How high a full shake bounces the road (metres).")]
        [SerializeField] private float shakeHeight = 0.07f;
        [Tooltip("A low rumble that gets louder the closer it is.")]
        [SerializeField] private AudioClip rumble;
        [Range(0f, 1f)] [SerializeField] private float rumbleVolume = 0.8f;

        [Header("Score")]
        [SerializeField] private int candyPoints = 5;
        [Tooltip("EXP for playing (user: \"not much though\"): this much a metre ...")]
        [SerializeField] private float expPerMetre = 0.05f;
        [Tooltip("... and a candy ...")]
        [SerializeField] private float expPerCandy = 0.2f;
        [Tooltip("... never more than this. Given as the next run starts.")]
        [SerializeField] private int mostExp = 30;
        [SerializeField] private float hudSize = 1.6f;
        [Tooltip("The score line: metres in front of the eyes, and below them.")]
        [SerializeField] private Vector2 hudPlace = new(2.4f, 0.6f);
        [SerializeField] private Color hudColour = new(0.75f, 1f, 0.6f, 1f);
        [Tooltip("A third line on the score: the player's speed now, metres a second (user 2026-12-09: \"show the speed " +
                 "on the HUD\"). The road's carry, the candies' speed-up and arm swinging all count.")]
        [SerializeField] private bool hudSpeed = true;
        [Tooltip("The score sits just above the health heart, fixed in the view (user 2026-12-09: \"Move the HUD to the " +
                 "Heart's placement, so it not blocks Player's view\"). Off = the old line floating in front, below the eyes.")]
        [SerializeField] private bool hudByHeart = true;
        [Tooltip("By the heart: the text's size (the heart's number is about 0.38).")]
        [SerializeField] private float hudByHeartSize = 0.26f;
        [Tooltip("By the heart: metres from the heart's left edge (x) and above its top (y), at the heart's 0.5 m.")]
        [SerializeField] private Vector2 hudByHeartOffset = new(0.004f, 0.002f);

        [Header("Sparkles, fireworks and milestones (user picks R1 + R2, 2026-12-15)")]
        [Tooltip("Little stars twinkling in the air over the road ahead during the chase (gold to ice blue). Empty: none.")]
        [SerializeField] private Material sparkleMaterial;
        [Min(0f)] [SerializeField] private float sparklesPerSecond = 30f;
        [Tooltip("A firework burst in the sky by the road ahead now and then (Firework_Big; one side, every third a pair). " +
                 "Empty: none.")]
        [SerializeField] private GameObject fireworks;
        [Tooltip("Seconds between fireworks (at random between the two).")]
        [SerializeField] private Vector2 fireworkEvery = new(6f, 10f);
        [Tooltip("The first one this many seconds after the giant's drop.")]
        [Min(0f)] [SerializeField] private float fireworkFirstAfter = 8f;
        [SerializeField] private float fireworkScale = 1f;
        [SerializeField] private AudioClip fireworkSound;
        [Range(0f, 1f)] [SerializeField] private float fireworkVolume = 0.5f;
        [Tooltip("Every this many metres: a big \"100 m!\" over the road ahead and a little candy shower. 0: none.")]
        [Min(0)] [SerializeField] private int milestoneEvery = 100;
        [Tooltip("Candies in a milestone's shower (picked like the others: points, and the speed-up).")]
        [Min(0)] [SerializeField] private int milestoneCandies = 6;
        [Tooltip("The sign's text size (about a metre and a half high at 14, 14 m ahead).")]
        [SerializeField] private float milestoneSize = 14f;
        [SerializeField] private Color milestoneColour = new(1f, 0.85f, 0.3f, 1f);
        [Tooltip("The sign's font. Empty: TextMesh Pro's default.")]
        [SerializeField] private TMP_FontAsset milestoneFont;
        [SerializeField] private AudioClip milestoneSound;
        [Range(0f, 1f)] [SerializeField] private float milestoneVolume = 0.8f;

        [Header("The scoreboard (all saves share it)")]
        [SerializeField] private Vector3 boardSpot = new(-4.55f, 1.55f, -18f);
        [Tooltip("The way the board faces (the rooftop's space).")]
        [SerializeField] private Vector3 boardFacing = new(0.6f, 0f, 0.8f);
        [SerializeField] private Material boardMaterial;

        // EXP earned on the back road, given when the next start rooftop comes (a level-up note mid-death would stop it), to
        // the slot that earned it.
        private static int pendingExp, pendingSlot;

        // The states before a run's first one: a rooftop that starts in one of them waits for the next.
        private static readonly string[] BeforeTheRun = { "", "Init - Stage1", "Resume?", "Recreate", "Checkpoint?" };

        private bool spawnedOk, tooEarly, told;
        private Phase phase = Phase.Waiting;
        // A practice run just ended, the player still out here: no opening before they were back on the rooftop.
        private bool practised;
        private float phaseAt;
        private RunnerRoad road;
        private RunnerGiant giant;
        private Transform roadForward;
        private Camera cam;
        private XROrigin origin;
        private CharacterController body;

        // The wall.
        private MeshFilter battlements;
        private MeshRenderer battlementsLook;
        private Transform middle;
        private Vector3 middleFrom;
        private readonly List<Collider> shut = new();
        private readonly List<(BoxCollider box, Vector3 center, Vector3 size, BoxCollider added)> splits = new();

        // The player.
        private Vector3 lastFeet;
        private bool hasLast;
        private Vector3 velocity;
        private float stumbleUntil, stumbleNow = 1f;
        private int seenBites;
        // By distance: the table for this run (null: the old pacing), its numbers here, the player's speed along the road
        // (smoothed), and when he roared (-1: not yet).
        private RunnerPacing pace;
        private RunnerPacing.Point here;
        private float progress, lastS, roaredAt = -1f;
        private int bumps;
        private string firstBump = "none";
        private bool carrying, locoTaken;

        // Score.
        private float bestS;
        private int picked;
        private float chaseStart;
        private int finalScore = -1, finalPlace = -1;
        private string caughtText = "";

        // Sounds and the score line.
        private AudioSource rumbleSource, popSource;
        private Transform hudRoot;
        private TextMeshPro hud;
        private Transform boardRoot;
        private GameObject entranceSign;
        private TextMeshPro boardText;

        // Teleport, taken off the player's rays while here.
        private readonly Dictionary<XRRayInteractor, int> takenTeleport = new();
        private int teleportLayers;
        private float nextTeleportCheck;

        // Arm swinging, switched on here.
        private ArmSwingMoveProvider swing;
        private bool swingWasEnabled;

        // The pick-ups and the stumble gag (Stage Trials > Runner; null: neither).
        private RunnerExtras extras;
        public RunnerExtras Extras => extras;
        private RunnerRiddles riddles;
        /// <summary>The run's riddle gates (null: none).</summary>
        public RunnerRiddles Riddles => riddles;

        // The open sky and the night fog during the chase (Back Road Look; user 2026-12-09).
        private readonly RunnerSky sky = new();

        /// <summary>Where the run is.</summary>
        public Phase Now => phase;

        /// <summary>Whether this rooftop takes the road's end (no "NOTHING HERE YET" note).</summary>
        public bool TakesTheRoadEnd => spawnedOk && isActiveAndEnabled && (phase != Phase.Waiting || Available());

        /// <summary>For tests and the board.</summary>
        public RunnerRoad Road => road;
        public RunnerGiant Giant => giant;
        public RunnerSky Sky => sky;
        public int Metres => Mathf.Max(0, Mathf.FloorToInt(bestS));
        /// <summary>The player's eyes (the rooftop's own spot before the player is found).</summary>
        public Vector3 HeadPosition => cam != null ? cam.transform.position : transform.position;
        public Vector3 HeadForward => cam != null ? cam.transform.forward : transform.forward;
        /// <summary>When he roared this run (-1: not yet).</summary>
        public float RoaredAt => roaredAt;
        public int Candies => picked;

        /// <summary>
        /// The player's top speed for spacing the barrel rows (metres a second): the road's carry at its most, the candy
        /// speed at its most and Walk Allowance.
        /// </summary>
        public float TopSpeed => carryMaxSpeed + Mathf.Max(0f, candyCarryMost) + Mathf.Max(0f, walkAllowance);

        /// <summary>How much faster the road carries the player now for the candies picked this run (metres a second).</summary>
        public float CandySpeed => Mathf.Min(Mathf.Max(0f, candyCarryMost), picked * Mathf.Max(0f, carryPerCandy));

        /// <summary>The road's carry now (metres a second), for tests.</summary>
        public float CarryNow { get; private set; }
        public int Score => finalScore >= 0 ? finalScore : Metres + picked * candyPoints;
        public static int PendingExp => pendingExp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => pendingExp = pendingSlot = 0;

        private void Start()
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.EndsWith("Battlements") || !r.TryGetComponent(out MeshFilter f)) continue;
                battlements = f;
                battlementsLook = r;
                break;
            }
            Arm();
        }

        // Whether this is the run's start rooftop: decided once, by the state it came in. Too early (GAMESTAGES still on its way
        // to the first state): asked again each frame until it's there. A slow frame may bring it in the next tutorial state.
        private void Arm()
        {
            string state = GameStages.ActiveState();
            bool start = onlyWhenSpawnedIn == null || onlyWhenSpawnedIn.Length == 0 || onlyWhenSpawnedIn.Contains(state) ||
                         (runInStates != null && runInStates.Contains(state));
            if (!start && BeforeTheRun.Contains(state))
            {
                if (!tooEarly) Debug.Log($"[Back Road] {name} came in '{state}': waiting for the run's first state.");
                tooEarly = true;
                return;
            }
            tooEarly = false;
            spawnedOk = start;
            Debug.Log($"[Back Road] {name} in '{state}': {(start ? "the back road is there" : "no back road (not the start rooftop)")}.");
            if (!start) return;
            // The EXP from the last back road run, now that the new run has started.
            PayExp();
            MakeBoard();
        }

        // Once, the first moment the player can move here: how the back road stands (for the log).
        private void Tell(Vector3 local)
        {
            var fade = HeadsetFade.Find();
            if (Time.timeScale <= 0f || OpeningCutscene.IsPlaying || (fade != null && (fade.IsFading || fade.Alpha > 0.01f))) return;
            told = true;
            Debug.Log($"[Back Road] The player can move: '{GameStages.ActiveState()}', {name}, {phase}, open to them {Available()}, " +
                      $"sign {(entranceSign != null && entranceSign.activeSelf)}, head at {local} (it opens past z {openAtZ:0}).");
        }

        private bool Available()
        {
            if (!spawnedOk || Checkpoints.IsDying) return false;
            string state = GameStages.ActiveState();
            return runInStates == null || runInStates.Length == 0 || runInStates.Contains(state);
        }

        private bool FindPlayer()
        {
            if (cam == null) cam = Camera.main;
            if (origin == null)
            {
                origin = FindAnyObjectByType<XROrigin>();
                body = origin != null ? origin.GetComponent<CharacterController>() : null;
            }
            return cam != null && origin != null;
        }

        private void Update()
        {
            if (tooEarly) Arm();
            if (!spawnedOk) return;
            // The route is open from the first tutorial, even on a save with no scores (the sign only if it's asked for).
            if (entranceSign != null)
            {
                bool show = phase == Phase.Waiting && !Game.Bonus.Practice.On && Available();
                if (entranceSign.activeSelf != show) entranceSign.SetActive(show);
            }
            // Only once there's a run on it (user 2026-12-03: "Only show when Player does it at least 1 time").
            if (boardRoot != null)
                boardRoot.gameObject.SetActive(RunnerScores.Best.Count > 0 && (phase != Phase.Waiting || Available()));
            // From the giant's drop until the run is over: the open sky and the night fog (user 2026-12-09).
            sky.Tick(phase is Phase.Chasing or Phase.Caught, Time.unscaledDeltaTime);
            if (!FindPlayer()) return;
            var head = cam.transform.position;
            var local = transform.InverseTransformPoint(head);
            float dt = Time.deltaTime;
            TrackPlayer(dt);
            if (!told) Tell(local);

            switch (phase)
            {
                case Phase.Waiting:
                    if (local.z >= openAtZ) practised = false;
                    PayExp();
                    if (!practised && !Game.Bonus.Practice.On && Available() && local.z < openAtZ && Mathf.Abs(local.x) < armHalfWidth)
                    {
                        simulated = false;
                        Open();
                    }
                    break;
                case Phase.Opening:
                    Sink();
                    if (Time.time - phaseAt >= sinkSeconds + 0.2f) ShowBoard();
                    break;
                case Phase.Board:
                    Sink();
                    var notice = TutorialNotice.Find();
                    if (notice == null || !notice.IsShowing) Go(Phase.Ready);
                    break;
                case Phase.Ready:
                    Sink();
                    // Left the fight (the seed piece was taken): the road goes and the wall stands again.
                    if (!Available())
                    {
                        Close();
                        break;
                    }
                    if (solo)
                    {
                        // Back on the rooftop before the line: as if the road had never been out.
                        if (local.z > armMouthZ + 1f) Again();
                        else if (OnRoad(head, StartLine)) Drop();
                    }
                    else if (end.Contains(local) || OnRoad(head, -0.3f)) Drop();
                    break;
                case Phase.Chasing:
                    Chase(head, dt);
                    break;
                case Phase.Caught:
                    // Walked home past the results: the road goes, as after HOME.
                    if (solo && !leaving && local.z > armMouthZ + 2f)
                    {
                        if (giant != null) giant.Leave();
                        giant = null;
                        Again();
                    }
                    break;
            }
            if (solo) SoloTick(head, dt);

            bool here = (phase is Phase.Opening or Phase.Board or Phase.Ready or Phase.Chasing || (solo && phase == Phase.Caught)) &&
                        (local.z < armMouthZ || OnRoad(head, -1f));
            TakeLocomotion(here);
            Carry(head, dt);
            if (road != null && phase != Phase.Chasing && (phase != Phase.Caught || solo)) road.Tick(RoadS(head), RoadS(head));
            UpdateHud();
        }

        private void Go(Phase next)
        {
            phase = next;
            phaseAt = Time.time;
        }

        // ---------- opening ----------

        private void Open()
        {
            Go(Phase.Opening);
            // Everyone runs the road at the same pace, from here till the player is back in the Adventure: the scores stay fair.
            Game.Coins.Endurance.Hold(this);
            solo = Game.Adventure.GateGameSettings.Road && !Game.Bonus.Practice.On;
            // The road goes far past the world's edge (the Skydome's 75 m FIREKILL sphere): held open while it's out.
            WorldEdgeHold.Hold(this);
            OpenWall();
            var start = transform.TransformPoint(roadStart);
            var outward = transform.TransformDirection(roadOutward);
            outward.y = 0f;
            roadForward = new GameObject("Back Road Forward").transform;
            roadForward.SetParent(transform, false);
            roadForward.rotation = Quaternion.LookRotation(outward.normalized, Vector3.up);
            // The road's look (user 2026-12-09): the theme's floor (snow at Christmas) and the lamp posts.
            var look = BackRoadLook.Instance;
            pace = RunnerPacing.ForThisRun();
            here = pace != null ? pace.At(0f) : default;
            var setup = new RunnerRoad.Setup
            {
                pacing = pace,
                width = roadWidth,
                tileLength = tileLength,
                tilesAhead = tilesAhead,
                tilesBehind = tilesBehind,
                quietTiles = quietTiles,
                floor = look != null && look.Floor != null ? look.Floor : roadFloor,
                lights = roadLights,
                safeColour = safeColour,
                dangerColour = dangerColour,
                barrelMesh = barrelMesh,
                barrelMaterials = barrelMaterials,
                barrelScale = barrelScale,
                barrelRadius = barrelRadius,
                barrelHeight = barrelHeight,
                candiesOnBarrel = candiesOnBarrel,
                candies = candies,
                candyScale = candyScale,
                candyHeight = candyHeight,
                pickRadius = pickRadius,
                bodyRadius = body != null ? body.radius + 0.1f : 0.25f,
                shakeHeight = shakeHeight,
                rowGapStart = rowGapStart,
                rowGapEnd = rowGapEnd,
                rowGapMetres = rowGapMetres,
                dodgeSeconds = dodgeSeconds,
                farJumpSeconds = farJumpSeconds,
                topSpeed = TopSpeed,
                bugLook = blastAfterSeconds >= 0f ? bugLook : null,
                bugScale = bugScale,
                bugSpeed = bugSpeed,
                bugRadius = bugRadius,
                bugsMin = bugsPerBlast.x,
                bugsMax = bugsPerBlast.y,
                bugDodgeSeconds = bugDodgeSeconds,
                blastMostAhead = blastMostAhead,
                punchReach = punchReach,
                punchHeight = punchHeight,
                punchSpeed = punchSpeed,
                punchSound = punchSound,
                punchVolume = punchVolume,
                faceJump = bugFaceJump,
                faceOffset = faceOffset,
                faceScale = faceScale,
                faceBiteSeconds = faceBiteSeconds,
                slapReach = slapReach,
                slapSpeed = slapSpeed,
                faceLandSound = faceLandSound,
                biteSound = biteSound,
                knockSound = knockSound,
                blastChance = blastChance,
                blastEvery = blastEvery,
                blastEffects = blastEffects,
                blastEffectScale = blastEffectScale,
                blastSound = blastSound,
                blastVolume = blastVolume,
            };
            if (look != null && look.Lamps)
            {
                setup.lampPairs = look.LampPairsPerPiece;
                setup.lampPost = look.PostMaterial;
                setup.lampGlow = look.GlowMaterial;
                setup.postHeight = look.PostHeight;
                setup.postOut = look.PostOut;
                setup.armReach = look.ArmReach;
                setup.bulbColour = look.BulbColour;
                setup.bulbSize = look.BulbSize;
                setup.haloColour = look.HaloColour;
                setup.haloSize = look.HaloSize;
                setup.poolColour = look.PoolColour;
                setup.poolSize = look.PoolSize;
            }
            // The Christmas roadside (snow field, bulbs, candy canes, trees, gifts): only when the theme gives one.
            if (look != null && look.Roadside != null) setup.roadside = look.Roadside.pieces;
            if (Game.Bonus.StageTrials.I.runner.scenery) setup.scenery = RunnerExtras.SceneryFor(setup.roadside != null && setup.roadside.Length > 0);
            // The riddle gates (2026-12-26): only the run by itself, by distance, with their switch on in Back Road Pacing.
            if (solo && pace != null && pace.Riddles) setup.gates = new RunnerGatePlan(pace);
            road = RunnerRoad.Make(transform, start, outward, setup, Random.Range(1, int.MaxValue));
            riddles = RunnerRiddles.Begin(this, road, setup.roadside != null && setup.roadside.Length > 0);
            if (solo) SoloLine();
            if (sinkSound != null) AudioSource.PlayClipAtPoint(sinkSound, transform.TransformPoint(roadStart) + Vector3.up, sinkVolume);
            Debug.Log("[Back Road] Open: the end wall sinks, the road rolls out.");
        }

        // The battlements swap to their cut copy; the cut-out middle sinks into the floor; the end wall's collider opens.
        private void OpenWall()
        {
            // A kit end wall: the whole piece sinks (Sink) and its colliders open; Close puts it back.
            if (endWallPiece != null)
            {
                if (middle == null)
                {
                    middle = endWallPiece;
                    middleFrom = endWallPiece.localPosition;
                }
                foreach (var c in endWallPiece.GetComponentsInChildren<Collider>())
                {
                    if (c.isTrigger || !c.enabled) continue;
                    c.enabled = false;
                    shut.Add(c);
                }
                Physics.SyncTransforms();
                return;
            }
            if (battlements != null && openedBattlements != null &&
                (wholeBattlements == null || battlements.sharedMesh == wholeBattlements))
            {
                if (wholeBattlements == null) wholeBattlements = battlements.sharedMesh;
                battlements.sharedMesh = openedBattlements;
                if (wallMiddle != null)
                {
                    var go = new GameObject("Back Road Wall Middle");
                    middle = go.transform;
                    middle.SetParent(battlements.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = wallMiddle;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterials = battlementsLook.sharedMaterials;
                    middleFrom = middle.localPosition;
                }
            }
            if (battlements == null) return;
            var door = new Bounds(transform.TransformPoint(roadStart) + Vector3.up * 1.2f, Vector3.one * 0.1f);
            door.Expand(new Vector3(doorWidth, 2f, 3f));
            foreach (var c in battlements.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                if (c is BoxCollider box && box.name == wallCollider)
                {
                    Split(box, door);
                    continue;
                }
                // The battlements' own mesh collider (the walls' boxes do the blocking, as for the green path's doorways).
                if (c is MeshCollider && c.bounds.Intersects(door))
                {
                    c.enabled = false;
                    shut.Add(c);
                }
            }
            Physics.SyncTransforms();
        }

        // The wall's box splits in two round the door: the rest of the wall still stands.
        private void Split(BoxCollider wall, Bounds door)
        {
            var t = wall.transform;
            var across = Vector3.Cross(Vector3.up, transform.TransformDirection(roadOutward)).normalized;
            int axis = -1;
            float best = 0f;
            for (int i = 0; i < 3; i++)
            {
                var dir = i == 0 ? t.right : i == 1 ? t.up : t.forward;
                float along = Mathf.Abs(Vector3.Dot(dir, across));
                if (along > 0.9f && along > best)
                {
                    best = along;
                    axis = i;
                }
            }
            var oldCenter = wall.center;
            var oldSize = wall.size;
            if (axis < 0)
            {
                wall.enabled = false;
                shut.Add(wall);
                return;
            }
            float scale = Mathf.Max(0.0001f, Mathf.Abs(t.lossyScale[axis]));
            float doorAt = t.InverseTransformPoint(door.center)[axis];
            float gap = doorWidth * 0.5f / scale;
            float min = oldCenter[axis] - oldSize[axis] * 0.5f, max = oldCenter[axis] + oldSize[axis] * 0.5f;
            float aMax = Mathf.Clamp(doorAt - gap, min, max), bMin = Mathf.Clamp(doorAt + gap, min, max);
            BoxCollider added = null;
            if (max - bMin > 0.05f)
            {
                added = wall.gameObject.AddComponent<BoxCollider>();
                added.sharedMaterial = wall.sharedMaterial;
                var c = oldCenter;
                var s = oldSize;
                c[axis] = (bMin + max) * 0.5f;
                s[axis] = max - bMin;
                added.center = c;
                added.size = s;
            }
            if (aMax - min > 0.05f)
            {
                var c = oldCenter;
                var s = oldSize;
                c[axis] = (min + aMax) * 0.5f;
                s[axis] = aMax - min;
                wall.center = c;
                wall.size = s;
            }
            else wall.enabled = false;
            splits.Add((wall, oldCenter, oldSize, added));
        }

        // The cut-out middle goes down into the floor, then hides.
        private void Sink()
        {
            if (middle == null || !middle.gameObject.activeSelf) return;
            float u = Mathf.Clamp01((Time.time - phaseAt) / Mathf.Max(0.05f, sinkSeconds));
            if (phase != Phase.Opening) u = 1f;
            var down = middle.parent != null ? middle.parent.InverseTransformVector(Vector3.down * sinkDepth) : Vector3.down * sinkDepth;
            middle.localPosition = middleFrom + down * (u * u);
            if (u >= 1f) middle.gameObject.SetActive(false);
        }

        private void ShowBoard()
        {
            Sink();
            var notice = TutorialNotice.Find();
            var levelUp = FindAnyObjectByType<Game.Leveling.LevelUpNotice>();
            bool seen = !string.IsNullOrEmpty(boardUnlock) && Unlocks.Has(boardUnlock);
            if (seen || notice == null)
            {
                Go(Phase.Ready);
                return;
            }
            // Another note is up (a tutorial, a level up): wait for it.
            if (notice.IsShowing || (levelUp != null && levelUp.IsShowing)) return;
            // Board first: the road waits for the board to be closed whatever happens while it comes up.
            Go(Phase.Board);
            if (!string.IsNullOrEmpty(boardUnlock)) Unlocks.Add(boardUnlock);
            notice.Show(new[] { new TutorialNotice.Page(boardTitle, boardBody, null) }, boardCloseLine);
            Debug.Log("[Back Road] The tutorial board is up.");
        }

        // Out of the fight before the chase: the road goes, the wall stands again.
        private void Close()
        {
            Debug.Log("[Back Road] Closed (the fight is over): the road goes, the wall stands again.");
            if (hud != null) hud.text = "";   // the score by the heart goes with the road
            TakeLocomotion(false);
            SetCarrying(false);
            if (road != null) Destroy(road.gameObject);
            road = null;
            if (roadForward != null) Destroy(roadForward.gameObject);
            if (battlements != null && wholeBattlements != null && battlements.sharedMesh == openedBattlements)
                battlements.sharedMesh = wholeBattlements;
            // The kit end wall stands again where it was; the cut-out middle was made here, so it goes.
            if (middle != null && middle == endWallPiece)
            {
                middle.localPosition = middleFrom;
                middle.gameObject.SetActive(true);
            }
            else if (middle != null) Destroy(middle.gameObject);
            middle = null;
            foreach (var c in shut)
                if (c != null) c.enabled = true;
            shut.Clear();
            foreach (var s in splits)
            {
                if (s.box == null) continue;
                s.box.center = s.center;
                s.box.size = s.size;
                s.box.enabled = true;
                if (s.added == null) continue;
                s.added.enabled = false;   // (gone only at the end of the frame: a road opened again now mustn't split it too)
                Destroy(s.added);
            }
            splits.Clear();
            Physics.SyncTransforms();
            Go(Phase.Waiting);
            spawnedOk = false;
            if (boardRoot != null) boardRoot.gameObject.SetActive(false);
            WorldEdgeHold.Release(this);
            SoloOver();
            if (!retrying) Game.Coins.Endurance.LetGo(this);
        }

        // ---------- the drop and the chase ----------

        private void Drop()
        {
            if (giantPrefab == null)
            {
                Debug.LogWarning("[Back Road] No Runner Giant: run Tools > 429 Game > Runner > Set Up Back Road Runner.", this);
                spawnedOk = false;
                return;
            }
            var fairy = FindAnyObjectByType<StoryFairyActs>();
            var spot = fairy != null ? fairy.transform.position : transform.TransformPoint(fairySpot);
            // (By itself the run leaves the rooftop as it is: he comes down in the arm, not on her.)
            if (solo) spot = transform.TransformPoint(new Vector3(0f, 0f, armMouthZ - 1f));
            spot.y = transform.TransformPoint(roadStart).y;
            // She is there (the boss beaten): she dodges it with her teleport, as at the first meeting.
            if (!solo && fairy != null && !fairy.Gone && StoryStart.Current == StoryStart.Mode.FairyFree) fairy.Teleport();
            giant = Instantiate(giantPrefab, spot + Vector3.up * 30f, Quaternion.identity, transform);
            giant.name = "Back Road Giant";
            giant.Begin(this, spot, PlayerFeet);
            chaseStart = Time.time;
            bestS = 0f;
            picked = 0;
            seenBites = 0;
            bumps = 0;
            firstBump = "none";
            progress = 0f;
            lastS = RoadS(PlayerFeet);
            roaredAt = -1f;
            Go(Phase.Chasing);
            MakeHud();
            extras = RunnerExtras.Begin(this, road);
            Game.Bonus.StageLog.Begin(this, "Back Road Runner");
            // Sparkles, fireworks and the 100 m milestones (user picks R1 + R2, 2026-12-15): on the road, gone with it.
            RunnerShow.Begin(this, road, new RunnerShow.Setup
            {
                sparkleMaterial = sparkleMaterial,
                sparklesPerSecond = sparklesPerSecond,
                fireworks = fireworks,
                fireworkEvery = fireworkEvery,
                fireworkFirstAfter = fireworkFirstAfter,
                fireworkScale = fireworkScale,
                fireworkSound = fireworkSound,
                fireworkVolume = fireworkVolume,
                milestoneEvery = milestoneEvery,
                milestoneCandies = milestoneCandies,
                milestoneSize = milestoneSize,
                milestoneColour = milestoneColour,
                milestoneFont = milestoneFont,
                milestoneSound = milestoneSound,
                milestoneVolume = milestoneVolume,
                bestAt = solo ? RunnerScores.BestMetres() : 0,
            });
            if (solo) SoloBegin();
            if (rumble != null && rumbleSource == null)
            {
                rumbleSource = gameObject.AddComponent<AudioSource>();
                rumbleSource.clip = rumble;
                rumbleSource.loop = true;
                rumbleSource.spatialBlend = 0f;
                rumbleSource.volume = 0f;
                rumbleSource.Play();
            }
            Debug.Log($"[Back Road] The giant drops on {spot} ({Vector3.Distance(spot, PlayerFeet):0.0} m behind). Pacing: {(pace != null ? "by distance" : "the old one")}.");
        }

        private void Chase(Vector3 head, float dt)
        {
            if (road == null || giant == null) return;
            float s = RoadS(head);
            // Back on the rooftop: nobody is caught there, so the run is off (the adventure goes on).
            if (pace != null && !Game.Bonus.Practice.On && transform.InverseTransformPoint(head).z > armMouthZ + 2f)
            {
                CallOff();
                return;
            }
            bestS = Mathf.Max(bestS, s);
            road.TopSpeed = Mathf.Max(TopSpeed, PlayerSpeed);
            if (pace != null)
            {
                here = pace.At(bestS);
                road.Blasts = blastAfterSeconds >= 0f;   // (where and how often: the table)
                float moved = dt > 0f ? (s - lastS) / dt : 0f;
                if (dt > 0f && Mathf.Abs(moved) < 20f) progress = Mathf.Lerp(progress, moved, 1f - Mathf.Exp(-dt / 1.2f));
                lastS = s;
                if (roaredAt < 0f && bestS >= pace.safeMetres)
                {
                    roaredAt = Time.time;
                    giant.Warn();
                    Debug.Log($"[Back Road] {Metres} m after {Time.time - chaseStart:0} s: he roars, the chase is real from {pace.safeMetres + pace.blendMetres:0} m.");
                }
            }
            else
            {
                road.Difficulty = giant.ChaseSeconds / 90f;
                road.Blasts = blastAfterSeconds >= 0f && giant.ChaseSeconds >= blastAfterSeconds;
            }
            road.PlayerSpeed = Mathf.Max(0f, Vector3.Dot(velocity, road.transform.forward));
            road.PlayerX = road.transform.InverseTransformPoint(head).x;
            road.Tick(s, RoadS(giant.Feet));
            if (dt <= 0f) return;
            var local = road.transform.InverseTransformPoint(head);
            bool shielded = extras != null && extras.Shielded;
            road.PopBugs = shielded;
            int n = road.Pick(local);
            if (n > 0)
            {
                picked += n;
                if (candySound != null)
                {
                    if (popSource == null)
                    {
                        popSource = gameObject.AddComponent<AudioSource>();
                        popSource.spatialBlend = 0f;
                    }
                    popSource.pitch = Random.Range(0.95f, 1.15f);
                    popSource.PlayOneShot(candySound, candyVolume);
                }
            }
            // A bug on the face bites: a stumble each bite (no health lost).
            bool bitten = road.Bites != seenBites;
            if (bitten)
            {
                seenBites = road.Bites;
                Game.Bonus.StageLog.Count("bites");
                Stumble();
            }
            // A barrel, or a bug out of a blown-up barrel (it leaps on the face): the same stumble.
            var bumped = road.Bumped(local, pace != null && !shielded) ?? road.BugHit(local);
            if (bumped.HasValue && shielded)
            {
                extras.Took(bumped.Value);
                road.BreakBumped();
            }
            else if (bumped.HasValue)
            {
                CountBump();
                if (pace != null) EffectPool.Play(pace.bumpPuff, bumped.Value + Vector3.up * 0.7f, pace.bumpPuffSize);
                if (bumpSound != null) AudioSource.PlayClipAtPoint(bumpSound, bumped.Value + Vector3.up * 0.5f, bumpVolume);
            }
            if (riddles != null) riddles.Tick(local, dt, bitten || bumped.HasValue);
            float gap = Gap;
            // (While nobody can be caught, the red and the rumble only hint at him.)
            float threat = pace != null ? Mathf.Lerp(pace.safeThreat, 1f, pace.Danger(bestS)) : 1f;
            road.SetColour(threat * (1f - Mathf.Clamp01((gap - dangerNear) / Mathf.Max(0.1f, dangerFar - dangerNear))));
            if (rumbleSource != null)
            {
                float want = Closeness(gap);
                rumbleSource.volume = Mathf.MoveTowards(rumbleSource.volume, want * want * threat * rumbleVolume, dt * 0.8f);
            }
        }

        private void CountBump()
        {
            Game.Bonus.StageLog.Count("bumps");
            if (bumps == 0) firstBump = $"{Metres} m, {Time.time - chaseStart:0} s";
            Stumble();
            bumps++;
        }

        /// <summary>A riddle's wrong door: a bump like a barrel's (it makes its own noise).</summary>
        public void DoorBump() => CountBump();

        // A bump or a bite: slower for a moment. By distance it starts soft, and the run's first is always the softest.
        private void Stumble()
        {
            var soft = pace != null && bumps == 0 ? pace.At(0f) : here;
            float share = pace != null ? soft.stumbleShare : stumbleShare, seconds = pace != null ? soft.stumbleSeconds : stumbleSeconds;
            stumbleNow = share;
            stumbleUntil = Time.time + seconds;
            PlayerSlow.Apply(share, seconds);
        }

        // The player went back to the rooftop: he gives up, the road goes, and the back road can be taken again later.
        private void CallOff()
        {
            Debug.Log($"[Back Road] Back on the rooftop after {Metres} m: the run is off, nothing lost.");
            if (extras != null) extras.Stop();
            Game.Bonus.StageLog.End("back on the rooftop");
            if (giant != null) giant.Leave();
            giant = null;
            Again();
        }

        private float Closeness(float gap) => 1f - Mathf.Clamp01((gap - shakeNear) / Mathf.Max(0.1f, shakeFar - shakeNear));

        // ---------- what the giant asks ----------

        /// <summary>The run's pacing by distance (null: the old one), and its numbers where the player got to.</summary>
        public RunnerPacing Pacing => pace;
        public RunnerPacing.Point Pace => here;

        /// <summary>The player's speed along the road, metres a second (smoothed; swaying and going sideways don't count).</summary>
        public float Progress => Mathf.Max(0f, progress);

        /// <summary>Whether a landing on the player catches them now.</summary>
        public bool CanCatch => pace == null || (roaredAt >= 0f && pace.CanCatch(bestS, Time.time - roaredAt));

        /// <summary>The closest he may land to the player now, metres (reach: how close a catch is). 0: as close as he likes.</summary>
        public float KeepOff(float reach) => CanCatch ? 0f : pace.KeepOff(bestS, reach);

        /// <summary>By itself the catch is a playful one: over the player's head, never on it.</summary>
        public bool Playful => solo;

        /// <summary>Along the road, from the player towards a spot.</summary>
        public Vector3 BackAlong(Vector3 spot)
        {
            if (road == null) return Vector3.zero;
            return RoadS(spot) > RoadS(PlayerFeet) ? road.transform.forward : -road.transform.forward;
        }

        /// <summary>The player's feet: under the head, on the road's floor.</summary>
        public Vector3 PlayerFeet
        {
            get
            {
                if (!FindPlayer()) return transform.TransformPoint(roadStart);
                var h = cam.transform.position;
                return new Vector3(h.x, transform.TransformPoint(roadStart).y, h.z);
            }
        }

        /// <summary>The player's speed across the floor (smoothed).</summary>
        public Vector3 PlayerVelocity => velocity;
        public float PlayerSpeed => velocity.magnitude;

        /// <summary>Metres between the giant and the player, across the floor.</summary>
        public float Gap
        {
            get
            {
                if (giant == null) return float.PositiveInfinity;
                var d = PlayerFeet - giant.Feet;
                d.y = 0f;
                return d.magnitude;
            }
        }

        /// <summary>Whether the player is within r of a spot, across the floor.</summary>
        public bool PlayerWithin(Vector3 spot, float r)
        {
            var d = PlayerFeet - spot;
            d.y = 0f;
            return d.sqrMagnitude <= r * r;
        }

        /// <summary>Keeps a landing spot on the way: near the road's middle on the road, inside the arm in the arm.</summary>
        public Vector3 KeepOnTheWay(Vector3 world, float radius)
        {
            if (road != null)
            {
                var r = road.transform.InverseTransformPoint(world);
                if (r.z > 0f)
                {
                    r.x = Mathf.Clamp(r.x, -1f, 1f);
                    return road.transform.TransformPoint(r);
                }
            }
            var local = transform.InverseTransformPoint(world);
            if (local.z < armMouthZ)
            {
                float most = Mathf.Max(0f, armHalfWidth - radius * 0.6f);
                local.x = Mathf.Clamp(local.x, -most, most);
                return transform.TransformPoint(local);
            }
            return world;
        }

        /// <summary>The giant hopped from a to b: the barrels under it are eaten. How many.</summary>
        public int EatBarrels(Vector3 a, Vector3 b, float reach, Transform mouth) => road != null ? road.Eat(a, b, reach, mouth) : 0;

        /// <summary>The giant landed: the ground shakes (all of it for the drop).</summary>
        public void GiantLanded(Vector3 at, bool drop)
        {
            if (road == null) return;
            float strength = drop ? 1f : Closeness(Gap);
            road.Shake(at, strength);
        }

        /// <summary>The giant landed on the player: caught. Dead, no revive, nothing lost; the score goes on the board.</summary>
        public void Catch()
        {
            if (phase == Phase.Caught || leaving) return;
            Go(Phase.Caught);
            if (road != null) road.DropFace();
            TakeLocomotion(false);
            SetCarrying(false);
            finalScore = Metres + picked * candyPoints;
            int seconds = Mathf.RoundToInt(Time.time - chaseStart);
            // (A run that took a pick-up has its own best list: the board stays fair.)
            bool helped = extras != null && extras.Taken > 0;
            int furthest = RunnerScores.BestMetres(helped);
            finalPlace = RunnerScores.Add(finalScore, Metres, picked, seconds, helped);
            Game.Bonus.StageLog.Count("metres", Metres);
            Game.Bonus.StageLog.Count("candies", picked);
            Game.Bonus.StageLog.Count("score", finalScore);
            Game.Bonus.StageLog.Count("pick-ups", extras != null ? extras.Taken : 0);
            if (riddles != null && !finishing) riddles.Caught();
            Game.Bonus.StageLog.End(finishing ? "finished" : "caught");
            if (extras != null) extras.Stop();
            int exp = Mathf.Min(mostExp, Mathf.RoundToInt(Metres * expPerMetre + picked * expPerCandy));
            if (!Game.Bonus.Practice.On)
            {
                if (pendingSlot != SaveManager.CurrentSlot) pendingExp = 0;
                pendingSlot = SaveManager.CurrentSlot;
                pendingExp += Mathf.Max(0, exp);
            }
            caughtText = Results(helped, furthest);
            RefreshBoard();
            if (rumbleSource != null) rumbleSource.volume = rumbleVolume;
            Debug.Log($"[Back Road] {(finishing ? "FINISHED" : "CAUGHT")} after {seconds} s: {Metres} m, {picked} candies, score {finalScore}, board place {finalPlace + 1}, +{exp} EXP next start. Bumps {bumps} (first: {firstBump}).");
            // Practice: no death, no new run (Stage Practice takes the player back).
            if (Game.Bonus.Practice.On) return;
            if (solo)
            {
                SoloCaught(helped, furthest);
                return;
            }
            DeathWithoutLoss.Begin("Back Road");
            // User 2026-12-09: the frozen view cracks like glass after the HEE HEE and falls away as the new run starts.
            DeathGlass.Next("Back Road");
            StartCoroutine(Kill());
        }

        private IEnumerator Kill()
        {
            string here = GameStages.ActiveState();
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                for (float until = Time.unscaledTime + 12f; Time.unscaledTime < until && PlayerBusy();) yield return null;
                if (!KillPlayer())
                {
                    Debug.LogWarning("[Back Road] No PlayerHealth FSM on the XR Origin: the player isn't killed.", this);
                    DeathWithoutLoss.End();
                    yield break;
                }
                for (float until = Time.unscaledTime + 10f; Time.unscaledTime < until;)
                {
                    if (GameStages.ActiveState() != here) yield break;   // the death goes on: Game Over, a new start
                    yield return null;
                }
                Debug.LogWarning($"[Back Road] Caught, but the death didn't go on (kill {attempt}): again.", this);
                DeathWithoutLoss.Begin("Back Road");
            }
        }

        private static bool PlayerBusy()
        {
            var revive = PlayerRevive.Instance;
            var o = FindAnyObjectByType<XROrigin>();
            var launch = o != null ? o.GetComponent<PlayerLaunch>() : null;
            var fade = HeadsetFade.Find();
            return Time.timeScale <= 0f || Checkpoints.IsDying || (revive != null && revive.IsReviving) ||
                   (launch != null && launch.Flying) || (fade != null && fade.IsFading);
        }

        private static bool KillPlayer()
        {
            var o = FindAnyObjectByType<XROrigin>();
            if (o == null) return false;
            PlayMakerFSM health = null;
            foreach (var fsm in o.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != "PlayerHealth") continue;
                health = fsm;
                break;
            }
            if (health == null) return false;
            var launch = o.GetComponent<PlayerLaunch>();
            if (launch != null) launch.Stop();
            var hp = health.FsmVariables.FindFsmFloat("PlayerHealth");
            if (hp != null) hp.Value = 0f;
            health.SendEvent("DamageToPlayer");
            return true;
        }

        // ---------- the player ----------

        private float RoadS(Vector3 world) => road != null ? road.transform.InverseTransformPoint(world).z : -999f;

        private bool OnRoad(Vector3 world, float fromS)
        {
            if (road == null) return false;
            var l = road.transform.InverseTransformPoint(world);
            return l.z >= fromS && l.z <= road.FormedTo && Mathf.Abs(l.x) <= road.HalfWidth + 0.2f;
        }

        private void TrackPlayer(float dt)
        {
            if (dt <= 0f) return;
            var feet = PlayerFeet;
            if (hasLast)
            {
                var v = (feet - lastFeet) / dt;
                v.y = 0f;
                // A teleport or a reset isn't running.
                if (v.magnitude > 20f) v = velocity;
                velocity = Vector3.Lerp(velocity, v, 1f - Mathf.Exp(-dt / 0.4f));
            }
            lastFeet = feet;
            hasLast = true;
        }

        // On the road the floor carries the player out (user: "standing in the green road already moving you"),
        // a little faster as the chase goes on and faster for every candy picked (Carry Per Candy); a stumble holds it
        // back.
        private void Carry(Vector3 head, float dt)
        {
            // (By itself the road waits for the player to cross the line on their own feet.)
            bool want = (phase == Phase.Ready ? !solo : phase == Phase.Chasing) && dt > 0f && body != null && OnRoad(head, 0f);
            SetCarrying(want);
            if (!want)
            {
                CarryNow = 0f;
                return;
            }
            float k = phase == Phase.Chasing ? Mathf.Clamp01((Time.time - chaseStart) / Mathf.Max(1f, carryRampSeconds)) : 0f;
            if (pace != null) k = phase == Phase.Chasing ? here.carry : 0f;
            float speed = Mathf.Lerp(carrySpeed, carryMaxSpeed, k);
            if (phase == Phase.Chasing) speed += CandySpeed;
            if (Time.time < stumbleUntil) speed *= stumbleNow;
            CarryNow = speed;
            var step = road.transform.forward * (speed * dt);
            // Ran into a barrel: it carries them round it, not into it again (two barrels side by side hold a player fast).
            float round = pace != null ? road.WayRound(road.transform.InverseTransformPoint(head)) : 0f;
            carriedAside = round != 0f;
            if (round != 0f) step = road.transform.right * (round * Mathf.Min(speed, RoundSpeed) * dt);
            if (body.enabled) body.Move(step);
            else origin.transform.position += step;
        }

        private const float RoundSpeed = 1.6f;

        private void SetCarrying(bool on)
        {
            if (on == carrying) return;
            carrying = on;
            if (on) ScriptedMoveVignette.Begin(this);
            else ScriptedMoveVignette.End(this);
        }

        // No teleport and arm swinging on, while here (the arm and the road).
        private void TakeLocomotion(bool on)
        {
            if (on)
            {
                BlockTeleport();
                if (!locoTaken && armSwingOn)
                {
                    if (swing == null) swing = FindAnyObjectByType<ArmSwingMoveProvider>(FindObjectsInactive.Include);
                    if (swing != null)
                    {
                        swingWasEnabled = swing.enabled;
                        swing.TemporaryMode = ArmSwingMoveProvider.SwingMode.NoButton;
                        swing.TemporaryForward = roadForward;
                        swing.enabled = true;
                    }
                }
                locoTaken = true;
                return;
            }
            if (!locoTaken) return;
            locoTaken = false;
            GiveTeleportBack();
            if (swing != null)
            {
                swing.TemporaryMode = null;
                swing.TemporaryForward = null;
                if (roadForward != null && swing.forwardSource == roadForward) swing.forwardSource = null;
                swing.enabled = swingWasEnabled;
            }
        }

        // The teleport layers come off the player's teleport rays (they find nowhere to land); checked again now and
        // then, in case something else gave them back meanwhile.
        private void BlockTeleport()
        {
            if (Time.unscaledTime < nextTeleportCheck) return;
            nextTeleportCheck = Time.unscaledTime + 0.5f;
            if (origin == null) return;
            if (teleportLayers == 0)
            {
                foreach (var area in FindObjectsByType<BaseTeleportationInteractable>(FindObjectsSortMode.None))
                    teleportLayers |= area.interactionLayers.value;
                if (teleportLayers == 0) teleportLayers = 1 << 31;
            }
            foreach (var ray in origin.GetComponentsInChildren<XRRayInteractor>(true))
            {
                int has = ray.interactionLayers.value & teleportLayers;
                if (has == 0) continue;
                takenTeleport[ray] = (takenTeleport.TryGetValue(ray, out int had) ? had : 0) | has;
                ray.interactionLayers = ray.interactionLayers.value & ~has;
            }
        }

        private void GiveTeleportBack()
        {
            foreach (var pair in takenTeleport)
                if (pair.Key != null) pair.Key.interactionLayers = pair.Key.interactionLayers.value | pair.Value;
            takenTeleport.Clear();
            nextTeleportCheck = 0f;
        }

        private void OnEnable()
        {
            if (phase != Phase.Waiting) Game.Coins.Endurance.Hold(this);
        }

        private void OnDisable()
        {
            Game.Coins.Endurance.LetGo(this);
            if (entranceSign != null) entranceSign.SetActive(false);
            TakeLocomotion(false);
            SetCarrying(false);
            sky.Release();
        }

        private void OnDestroy()
        {
            SoloOver();
            PauseMenu.AllowOpening(this);
            TakeLocomotion(false);
            SetCarrying(false);
            sky.Release();
            if (hudRoot != null) Destroy(hudRoot.gameObject);
            RunnerScores.Changed -= RefreshBoard;
            WorldEdgeHold.Release(this);
        }

        // ---------- the score line and the board ----------

        private void MakeHud()
        {
            if (hudRoot != null) return;
            hudRoot = new GameObject("Back Road Score").transform;   // not under the rooftop: it follows the head
            var go = new GameObject("Text");
            go.transform.SetParent(hudRoot, false);
            hud = go.AddComponent<TextMeshPro>();
            hud.textWrappingMode = TextWrappingModes.NoWrap;
            hud.fontStyle = FontStyles.Bold;
            hud.color = hudColour;
            hud.text = "";
            heartHud = hudByHeart ? FindAnyObjectByType<PlayerHealthHUD>(FindObjectsInactive.Include) : null;
            if (heartHud != null)
            {
                // By the heart: the heart number's font and its see-through-everything material, so it reads the same
                // and is never hidden behind the road, the trees or the giant.
                var number = heartHud.NumberText;
                if (number != null && number.font != null)
                {
                    hud.font = number.font;
                    hud.fontSharedMaterial = number.fontSharedMaterial;
                }
                hud.alignment = TextAlignmentOptions.BottomLeft;
                hud.fontSize = Mathf.Max(0.05f, hudByHeartSize);
                hud.rectTransform.pivot = new Vector2(0f, 0f);
                hud.rectTransform.sizeDelta = new Vector2(0.3f, 0.12f);
                go.layer = heartHud.gameObject.layer;
                PlaceByHeart();
                return;
            }
            hud.alignment = TextAlignmentOptions.Center;
            hud.fontSize = hudSize;
            hud.outlineWidth = 0.2f;
            hud.outlineColor = new Color32(10, 30, 0, 255);
            hud.rectTransform.sizeDelta = new Vector2(3f, 0.8f);
        }

        private PlayerHealthHUD heartHud;

        // Just above the heart's canvas (its top-left corner), in the same spot of the view: a child of the camera it
        // hangs under, at its place and turn.
        private void PlaceByHeart()
        {
            var canvas = heartHud.transform as RectTransform;
            var parent = heartHud.transform.parent;
            if (canvas == null || parent == null) return;
            if (hudRoot.parent != parent) hudRoot.SetParent(parent, false);
            var size = canvas.rect.size * canvas.localScale.x;
            // The offset and the text size are for the heart at 0.5 m: they grow with the heart's distance, as it does.
            float far = Mathf.Max(0.2f, canvas.localPosition.magnitude / 0.5f);
            var corner = new Vector3(-size.x * canvas.pivot.x + hudByHeartOffset.x * far, size.y * (1f - canvas.pivot.y) + hudByHeartOffset.y * far, 0f);
            hudRoot.localRotation = canvas.localRotation;
            hudRoot.localPosition = canvas.localPosition + canvas.localRotation * corner;
            hudRoot.localScale = Vector3.one * far;
            hud.alignment = TextAlignmentOptions.BottomLeft;
            hud.rectTransform.pivot = new Vector2(0f, 0f);
        }

        // Caught: the HEE HEE fills the middle of the view, so the results stand in the middle just under it.
        private void PlaceResults()
        {
            PlaceByHeart();
            var canvas = heartHud.transform;
            if (hudRoot.parent == null || hudRoot.parent != canvas.parent) return;
            hudRoot.localPosition = new Vector3(0f, -ResultsDown, 1f) * Mathf.Max(0.1f, canvas.localPosition.magnitude);
            hudRoot.localRotation = Quaternion.LookRotation(hudRoot.localPosition, Vector3.up);
            hud.alignment = TextAlignmentOptions.Top;
            hud.rectTransform.pivot = new Vector2(0.5f, 1f);
        }

        // How far under the middle, for every metre ahead.
        private const float ResultsDown = 0.42f;

        // The speed the HUD shows: the player's speed, eased a little so the number doesn't flicker.
        private float shownSpeed;

        private void UpdateHud()
        {
            if (hud == null || cam == null) return;
            if (KnightHud()) { }
            else if (phase == Phase.Caught)
            {
                string end = solo ? "" : caughtText;   // (by itself: the results board says it)
                if (hud.text != end) hud.text = end;
            }
            else if (phase == Phase.Chasing)
            {
                bool start = Time.time - chaseStart < 2.5f || (roaredAt >= 0f && Time.time - roaredAt < 2.5f);
                shownSpeed = Mathf.Lerp(shownSpeed, PlayerSpeed, 1f - Mathf.Exp(-Time.unscaledDeltaTime / 0.3f));
                string speed = hudSpeed ? $"\nSPEED {shownSpeed:0.0} m/s" : "";
                string help = extras != null ? extras.Line : "";
                hud.text = start ? "RUN!" : $"{Score}\n<size=60%>{Metres} m   {picked} candies{speed}{help}{SoloLineOfCoins()}</size>";
            }
            if (heartHud != null)
            {
                // The heart's spot can change (its menu): follow it.
                // (Free Play has no HEE HEE, and its own board opens in the middle.)
                if (phase == Phase.Caught && !Game.Bonus.Practice.On && !solo) PlaceResults();
                else PlaceByHeart();
                return;
            }
            var fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (fwd.sqrMagnitude < 0.0001f) fwd = hudRoot.forward;
            fwd.Normalize();
            var want = cam.transform.position + fwd * hudPlace.x - Vector3.up * hudPlace.y;
            float k = 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime);
            hudRoot.position = hudRoot.position == Vector3.zero ? want : Vector3.Lerp(hudRoot.position, want, k);
            var look = hudRoot.position - cam.transform.position;
            if (look.sqrMagnitude > 0.0001f) hudRoot.rotation = Quaternion.LookRotation(look, Vector3.up);
        }

        // Caught: how far, the furthest before, the score, and what comes further on.
        private string Results(bool helped, int furthest)
        {
            string place = helped ? (finalPlace == 0 ? "BEST WITH PICK-UPS!" : "with pick-ups")
                : finalPlace == 0 ? "NEW BEST!" : finalPlace > 0 ? $"#{finalPlace + 1} on the board" : "";
            string far = Metres > furthest ? "FURTHEST YET!" : $"best {furthest} m";
            string next = RunnerExtras.NextScenery(Metres);
            return $"CAUGHT!\n<size=80%>{Metres} m  {far}</size>\n<size=60%>SCORE {finalScore}  {place}" +
                   (next.Length > 0 ? $"\nNEXT: {next}" : "") + "</size>";
        }

        // The shared scoreboard, on the arm's wall: every save's best runs.
        private void MakeBoard()
        {
            boardRoot = new GameObject("Back Road Board").transform;
            boardRoot.SetParent(transform, false);
            boardRoot.localPosition = boardSpot;
            var facing = boardFacing;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.0001f) facing = Vector3.right;
            // The text's front faces back along its forward: it looks out along Board Facing.
            boardRoot.localRotation = Quaternion.LookRotation(-facing.normalized, Vector3.up);
            if (boardMaterial != null)
            {
                var back = new GameObject("Back");
                back.transform.SetParent(boardRoot, false);
                back.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                back.transform.localScale = new Vector3(1.9f, 1.45f, 1f);
                back.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
                var r = back.AddComponent<MeshRenderer>();
                r.sharedMaterial = boardMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var go = new GameObject("Text");
            go.transform.SetParent(boardRoot, false);
            boardText = go.AddComponent<TextMeshPro>();
            boardText.alignment = TextAlignmentOptions.TopLeft;
            boardText.textWrappingMode = TextWrappingModes.NoWrap;
            boardText.fontSize = 0.75f;
            boardText.color = safeColour;
            boardText.rectTransform.sizeDelta = new Vector2(1.75f, 1.35f);
            KnightBoard();
            RunnerScores.Changed += RefreshBoard;
            RefreshBoard();
            boardRoot.gameObject.SetActive(false);

            // A secret (user 2026-12-26): no sign and no candies, whoever wanders down there finds it.
            if (Game.Adventure.GateGameSettings.I == null || !Game.Adventure.GateGameSettings.I.backRoad.invite) return;
            // The same board across the path from the best runs, for a new Knight too: they start looking down this path (the
            // Fairy is behind them), so it's in view at once. The centre stays clear on both rooftops.
            entranceSign = Instantiate(boardRoot.gameObject, transform, false);
            entranceSign.name = "Back Road Entrance";
            entranceSign.transform.localPosition = new Vector3(-boardSpot.x, boardSpot.y, boardSpot.z);
            entranceSign.transform.localRotation = Quaternion.LookRotation(-new Vector3(-facing.x, 0f, facing.z).normalized, Vector3.up);
            var label = entranceSign.GetComponentInChildren<TextMeshPro>(true);
            label.alignment = TextAlignmentOptions.Top;
            label.fontSize = 1.45f;
            label.text = "<size=145%><b>ENDLESS RUN</b></size>\nTHE BACK ROAD\nFollow this path";
            if (SoloInvite(entranceSign.transform, label)) return;
            if (roadLights == null) return;
            // The arrow: straight on, down the path.
            var arrow = new GameObject("Arrow");
            arrow.transform.SetParent(entranceSign.transform, false);
            arrow.transform.localPosition = new Vector3(0f, -0.33f, 0f);
            arrow.AddComponent<MeshFilter>().sharedMesh = ArrowMesh();
            var lit = arrow.AddComponent<MeshRenderer>();
            lit.sharedMaterial = roadLights;
            lit.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Mesh arrowMesh;

        // A flat arrow, 0.65 m high, pointing up.
        private static Mesh ArrowMesh()
        {
            if (arrowMesh != null) return arrowMesh;
            arrowMesh = new Mesh { name = "Back Road Arrow" };
            arrowMesh.vertices = new[]
            {
                new Vector3(0f, 0.325f, 0f), new Vector3(0.143f, 0.1f, 0f), new Vector3(-0.143f, 0.1f, 0f),
                new Vector3(-0.052f, 0.1f, 0f), new Vector3(0.052f, 0.1f, 0f), new Vector3(0.052f, -0.325f, 0f), new Vector3(-0.052f, -0.325f, 0f),
            };
            arrowMesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            arrowMesh.triangles = new[] { 0, 1, 2, 3, 4, 5, 3, 5, 6 };
            arrowMesh.RecalculateBounds();
            return arrowMesh;
        }

        private void RefreshBoard()
        {
            if (boardText == null)
            {
                RunnerScores.Changed -= RefreshBoard;
                return;
            }
            var sb = new System.Text.StringBuilder();
            sb.Append(BoardTitle);
            var best = RunnerScores.Best;
            if (best.Count == 0) sb.Append("\nNo runs yet.\nGo down the back road!");
            for (int i = 0; i < best.Count; i++)
            {
                var e = best[i];
                sb.Append(i + 1).Append(".<pos=10%>").Append(e.score)
                  .Append("<pos=34%>").Append(e.metres).Append(" m")
                  .Append("<pos=58%>").Append(e.slot > 0 ? "Save " + e.slot : "-")
                  .Append("<pos=82%>Lv ").Append(e.level).Append('\n');
            }
            boardText.text = sb.ToString();
        }

        private static Mesh quad;

        private static Mesh QuadMesh()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "Back Road Board Quad" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateBounds();
            return quad;
        }

        // ---------- practice ----------

        /// <summary>The gap the road starts at, and which way it goes.</summary>
        public void StartOfTheRoad(out Vector3 at, out Vector3 outward)
        {
            at = transform.TransformPoint(roadStart);
            outward = Vector3.ProjectOnPlane(transform.TransformDirection(roadOutward), Vector3.up).normalized;
        }

        /// <summary>The player has a run on the road now, wherever the campaign stands (Stage Practice): false if it can't.</summary>
        public bool StartPractice()
        {
            if (!Game.Bonus.Practice.On || !spawnedOk || phase != Phase.Waiting) return false;
            finalScore = finalPlace = -1;
            Open();
            Drop();
            return phase == Phase.Chasing;
        }

        /// <summary>The practice run is over (caught, or called off): the giant and the road go, the wall stands again.</summary>
        public void EndPractice()
        {
            if (phase == Phase.Waiting) return;
            StopAllCoroutines();
            if (giant != null) Destroy(giant.gameObject);
            giant = null;
            Again();
        }

        // The road goes and the wall stands; the back road can be opened again once the player has been back on the rooftop.
        private void Again()
        {
            if (road != null) road.DropFace();
            Close();
            finalScore = finalPlace = -1;
            sky.Tick(false, 100f);
            spawnedOk = true;
            practised = true;
            // (The catch leaves the rumble on for the view to break; no new start follows here.)
            if (rumbleSource != null) rumbleSource.volume = 0f;
        }

        // ---------- tests ----------

        /// <summary>Test: opens the back road now (as if the player walked deep into the arm).</summary>
        [ContextMenu("Test: Open Now")]
        public void TestOpen()
        {
            if (phase == Phase.Waiting)
            {
                simulated = true;
                spawnedOk = true;
                FindPlayer();
                Open();
            }
        }

        /// <summary>Test: the giant drops now.</summary>
        [ContextMenu("Test: Drop Now")]
        public void TestDrop()
        {
            if (phase == Phase.Waiting) TestOpen();
            if (phase != Phase.Chasing && phase != Phase.Caught) Drop();
        }
    }
}
