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
    ///    road), and the road carries them (gently, a little faster the longer the chase goes). The stick and the arm
    ///    swing both add to it.
    /// 3. At the end of the arm (the note's old spot) or stepping onto the road: a big roar, the giant Fat Pumpkin
    ///    drops on the Fairy's spot and hops after them (Runner Giant). Nobody outruns it. The ground shakes more the
    ///    closer it is, and the road's lights turn red.
    /// 4. Caught = dead, the usual death with its HEE HEE, then the run starts over. Nothing is lost and there is no
    ///    revive (Death Without Loss). The run goes on the shared scoreboard (Runner Scores; a board in the arm shows
    ///    it), and a little EXP for playing comes on the next start.
    /// Score = metres down the road + Candy Points a candy. On Rooftop_Base_Z, put there with its look by
    /// Tools > 429 Game > Runner > Set Up Back Road Runner.
    /// </summary>
    [DisallowMultipleComponent]
    public class BackRoadRunner : MonoBehaviour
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
        [Tooltip("GAMESTAGES states the back road opens in (the tutorial fight, lit, before the seed piece is taken).")]
        [SerializeField] private string[] runInStates = { "Stage 1 - The Start" };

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
                                                    "Barrels block the way. Candies give points.";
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

        [Header("Barrels (the whack barrels' look) and candies (the 6 candies' looks, kept as they are)")]
        [SerializeField] private Mesh barrelMesh;
        [SerializeField] private Material[] barrelMaterials;
        [SerializeField] private Vector3 barrelScale = Vector3.one;
        [SerializeField] private float barrelRadius = 0.43f;
        [SerializeField] private float barrelHeight = 0.85f;
        [SerializeField] private int candiesOnBarrel = 2;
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
        [Tooltip("... after this many seconds of the chase.")]
        [SerializeField] private float carryRampSeconds = 60f;
        [Tooltip("Arm swinging on by itself here (no button), walking down the road.")]
        [SerializeField] private bool armSwingOn = true;
        [Tooltip("Bumping a barrel: walking slows to this share ...")]
        [Range(0f, 1f)] [SerializeField] private float stumbleShare = 0.35f;
        [Tooltip("... for this long (the road's carry too).")]
        [SerializeField] private float stumbleSeconds = 0.7f;
        [SerializeField] private AudioClip bumpSound;
        [Range(0f, 1f)] [SerializeField] private float bumpVolume = 0.8f;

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

        [Header("The scoreboard (all saves share it)")]
        [SerializeField] private Vector3 boardSpot = new(-4.55f, 1.55f, -18f);
        [Tooltip("The way the board faces (the rooftop's space).")]
        [SerializeField] private Vector3 boardFacing = new(0.6f, 0f, 0.8f);
        [SerializeField] private Material boardMaterial;

        // EXP earned on the back road, given when the next start rooftop comes (a level-up note mid-death would stop it).
        private static int pendingExp;

        private bool spawnedOk;
        private Phase phase = Phase.Waiting;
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
        private float stumbleUntil;
        private bool carrying, locoTaken;

        // Score.
        private float bestS;
        private int picked;
        private float chaseStart;
        private int finalScore = -1, finalPlace = -1;

        // Sounds and the score line.
        private AudioSource rumbleSource, popSource;
        private Transform hudRoot;
        private TextMeshPro hud;
        private Transform boardRoot;
        private TextMeshPro boardText;

        // Teleport, taken off the player's rays while here.
        private readonly Dictionary<XRRayInteractor, int> takenTeleport = new();
        private int teleportLayers;
        private float nextTeleportCheck;

        // Arm swinging, switched on here.
        private ArmSwingMoveProvider swing;
        private bool swingWasEnabled;

        /// <summary>Where the run is.</summary>
        public Phase Now => phase;

        /// <summary>Whether this rooftop takes the road's end (no "NOTHING HERE YET" note).</summary>
        public bool TakesTheRoadEnd => spawnedOk && isActiveAndEnabled && (phase != Phase.Waiting || Available());

        /// <summary>For tests and the board.</summary>
        public RunnerRoad Road => road;
        public RunnerGiant Giant => giant;
        public int Metres => Mathf.Max(0, Mathf.FloorToInt(bestS));
        public int Candies => picked;
        public int Score => finalScore >= 0 ? finalScore : Metres + picked * candyPoints;
        public static int PendingExp => pendingExp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => pendingExp = 0;

        private void Start()
        {
            string state = GameStages.ActiveState();
            spawnedOk = onlyWhenSpawnedIn == null || onlyWhenSpawnedIn.Length == 0 || onlyWhenSpawnedIn.Contains(state);
            // The EXP from the last back road run, now that the new run has started.
            if (spawnedOk && pendingExp > 0)
            {
                Game.Leveling.PlayerLevel.AddExp(pendingExp);
                Debug.Log($"[Back Road] +{pendingExp} EXP for the last run.");
                pendingExp = 0;
            }
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.EndsWith("Battlements") || !r.TryGetComponent(out MeshFilter f)) continue;
                battlements = f;
                battlementsLook = r;
                break;
            }
            if (spawnedOk) MakeBoard();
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
            if (!spawnedOk) return;
            // Only once there's a run on it (user 2026-12-03: "Only show when Player does it at least 1 time").
            if (boardRoot != null)
                boardRoot.gameObject.SetActive(RunnerScores.Best.Count > 0 && (phase != Phase.Waiting || Available()));
            if (!FindPlayer()) return;
            var head = cam.transform.position;
            var local = transform.InverseTransformPoint(head);
            float dt = Time.deltaTime;
            TrackPlayer(dt);

            switch (phase)
            {
                case Phase.Waiting:
                    if (Available() && local.z < openAtZ && Mathf.Abs(local.x) < armHalfWidth) Open();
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
                    if (end.Contains(local) || OnRoad(head, -0.3f)) Drop();
                    break;
                case Phase.Chasing:
                    Chase(head, dt);
                    break;
                case Phase.Caught:
                    break;
            }

            bool here = (phase is Phase.Opening or Phase.Board or Phase.Ready or Phase.Chasing) &&
                        (local.z < armMouthZ || OnRoad(head, -1f));
            TakeLocomotion(here);
            Carry(head, dt);
            if (road != null && phase != Phase.Chasing && phase != Phase.Caught) road.Tick(RoadS(head), RoadS(head));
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
            // The road goes far past the world's edge (the Skydome's 75 m FIREKILL sphere): held open while it's out.
            WorldEdgeHold.Hold(this);
            OpenWall();
            var start = transform.TransformPoint(roadStart);
            var outward = transform.TransformDirection(roadOutward);
            outward.y = 0f;
            roadForward = new GameObject("Back Road Forward").transform;
            roadForward.SetParent(transform, false);
            roadForward.rotation = Quaternion.LookRotation(outward.normalized, Vector3.up);
            road = RunnerRoad.Make(transform, start, outward, new RunnerRoad.Setup
            {
                width = roadWidth,
                tileLength = tileLength,
                tilesAhead = tilesAhead,
                tilesBehind = tilesBehind,
                quietTiles = quietTiles,
                floor = roadFloor,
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
            }, Random.Range(1, int.MaxValue));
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
                if (s.added != null) Destroy(s.added);
            }
            splits.Clear();
            Physics.SyncTransforms();
            Go(Phase.Waiting);
            spawnedOk = false;
            if (boardRoot != null) boardRoot.gameObject.SetActive(false);
            WorldEdgeHold.Release(this);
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
            spot.y = transform.TransformPoint(roadStart).y;
            // She is there (the boss beaten): she dodges it with her teleport, as at the first meeting.
            if (fairy != null && !fairy.Gone && StoryStart.Current == StoryStart.Mode.FairyFree) fairy.Teleport();
            giant = Instantiate(giantPrefab, spot + Vector3.up * 30f, Quaternion.identity, transform);
            giant.name = "Back Road Giant";
            giant.Begin(this, spot, PlayerFeet);
            chaseStart = Time.time;
            bestS = 0f;
            picked = 0;
            Go(Phase.Chasing);
            MakeHud();
            if (rumble != null)
            {
                rumbleSource = gameObject.AddComponent<AudioSource>();
                rumbleSource.clip = rumble;
                rumbleSource.loop = true;
                rumbleSource.spatialBlend = 0f;
                rumbleSource.volume = 0f;
                rumbleSource.Play();
            }
            Debug.Log($"[Back Road] The giant drops on {spot} ({Vector3.Distance(spot, PlayerFeet):0.0} m behind).");
        }

        private void Chase(Vector3 head, float dt)
        {
            if (road == null || giant == null) return;
            float s = RoadS(head);
            bestS = Mathf.Max(bestS, s);
            road.Difficulty = giant.ChaseSeconds / 90f;
            road.Tick(s, RoadS(giant.Feet));
            if (dt <= 0f) return;
            var local = road.transform.InverseTransformPoint(head);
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
            var bumped = road.Bumped(local);
            if (bumped.HasValue)
            {
                stumbleUntil = Time.time + stumbleSeconds;
                PlayerSlow.Apply(stumbleShare, stumbleSeconds);
                if (bumpSound != null) AudioSource.PlayClipAtPoint(bumpSound, bumped.Value + Vector3.up * 0.5f, bumpVolume);
            }
            float gap = Gap;
            road.SetColour(1f - Mathf.Clamp01((gap - dangerNear) / Mathf.Max(0.1f, dangerFar - dangerNear)));
            if (rumbleSource != null)
            {
                float want = Closeness(gap);
                rumbleSource.volume = Mathf.MoveTowards(rumbleSource.volume, want * want * rumbleVolume, dt * 0.8f);
            }
        }

        private float Closeness(float gap) => 1f - Mathf.Clamp01((gap - shakeNear) / Mathf.Max(0.1f, shakeFar - shakeNear));

        // ---------- what the giant asks ----------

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
            if (phase == Phase.Caught) return;
            Go(Phase.Caught);
            TakeLocomotion(false);
            SetCarrying(false);
            finalScore = Metres + picked * candyPoints;
            int seconds = Mathf.RoundToInt(Time.time - chaseStart);
            finalPlace = RunnerScores.Add(finalScore, Metres, picked, seconds);
            int exp = Mathf.Min(mostExp, Mathf.RoundToInt(Metres * expPerMetre + picked * expPerCandy));
            pendingExp += Mathf.Max(0, exp);
            RefreshBoard();
            if (rumbleSource != null) rumbleSource.volume = rumbleVolume;
            Debug.Log($"[Back Road] CAUGHT after {seconds} s: {Metres} m, {picked} candies, score {finalScore}, board place {finalPlace + 1}, +{exp} EXP next start.");
            DeathWithoutLoss.Begin("Back Road");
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
        // a little faster as the chase goes on; a stumble holds it back.
        private void Carry(Vector3 head, float dt)
        {
            bool want = (phase is Phase.Ready or Phase.Chasing) && dt > 0f && body != null && OnRoad(head, 0f);
            SetCarrying(want);
            if (!want) return;
            float k = phase == Phase.Chasing ? Mathf.Clamp01((Time.time - chaseStart) / Mathf.Max(1f, carryRampSeconds)) : 0f;
            float speed = Mathf.Lerp(carrySpeed, carryMaxSpeed, k);
            if (Time.time < stumbleUntil) speed *= stumbleShare;
            var step = road.transform.forward * (speed * dt);
            if (body.enabled) body.Move(step);
            else origin.transform.position += step;
        }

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

        private void OnDisable()
        {
            TakeLocomotion(false);
            SetCarrying(false);
        }

        private void OnDestroy()
        {
            TakeLocomotion(false);
            SetCarrying(false);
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
            hud.alignment = TextAlignmentOptions.Center;
            hud.textWrappingMode = TextWrappingModes.NoWrap;
            hud.fontSize = hudSize;
            hud.fontStyle = FontStyles.Bold;
            hud.color = hudColour;
            hud.outlineWidth = 0.2f;
            hud.outlineColor = new Color32(10, 30, 0, 255);
            hud.rectTransform.sizeDelta = new Vector2(3f, 0.8f);
            hud.text = "";
        }

        private void UpdateHud()
        {
            if (hud == null || cam == null) return;
            if (phase == Phase.Caught)
            {
                string place = finalPlace == 0 ? "NEW BEST!" : finalPlace > 0 ? $"#{finalPlace + 1} on the board" : "";
                hud.text = $"CAUGHT!\n<size=80%>{finalScore}  {place}</size>";
            }
            else if (phase == Phase.Chasing)
            {
                bool start = Time.time - chaseStart < 2.5f;
                hud.text = start ? "RUN!" : $"{Score}\n<size=60%>{Metres} m   {picked} candies</size>";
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
            RunnerScores.Changed += RefreshBoard;
            RefreshBoard();
            boardRoot.gameObject.SetActive(false);
        }

        private void RefreshBoard()
        {
            if (boardText == null)
            {
                RunnerScores.Changed -= RefreshBoard;
                return;
            }
            var sb = new System.Text.StringBuilder();
            sb.Append("<size=140%><b>BACK ROAD - BEST RUNS</b></size>\n");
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

        // ---------- tests ----------

        /// <summary>Test: opens the back road now (as if the player walked deep into the arm).</summary>
        [ContextMenu("Test: Open Now")]
        public void TestOpen()
        {
            if (phase == Phase.Waiting)
            {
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
