using System.Collections;
using System.Collections.Generic;
using Game.Enemies;
using Game.Locomotion;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Game.Bonus
{
    /// <summary>
    /// Special Stage Type 3 (user, 2026-11-06), a "red light, green light" game: a narrow bridge with no way back, the
    /// Giant Slime at the far end. With its back to the player it sings a short song (its notes one by one, so it can sing
    /// at any speed: steady while they're far, changing speed in the middle, slow then suddenly very fast near it); when
    /// the song ends it whips round and looks. Moving while it looks (walking, or a big head or hand move; a short grace
    /// right after it turns) and it's caught: its mouth opens and a stream of bomber slimes flies out, and the first one
    /// to splat on the face throws the player off the bridge (if none does, it pushes them anyway). A fall puts them back
    /// at the start with the usual fall damage, and the clock keeps running (60 s). Touch the slime in time: a big
    /// firework, EXP in gold orbs and a fountain of candies, a few seconds to grab them. No teleport on the bridge. The
    /// PlayGround's own creatures and music wait meanwhile.
    /// The PlayGround's finale (user, 2026-11-07): made by Special Stage 3 Trigger (on the cauldron) when the mystery pot
    /// breaks, or (user, 2026-11-16) when the cauldron defence is won and the pot bursts. A win leaves the Green Seed
    /// (The_Seed) on the slime's platform; once it's eaten (or after 20 s) GAMESTAGES ends the PlayGround, and the player,
    /// in the black, is put on the rooftop near the Lid, facing it; or, when GAMESTAGES goes straight to the Pumpkin Boss
    /// (Boss States: gate 1's way since 2026-11-16, no rooftop and no tree), Boss Stand Off metres from where the boss
    /// comes up, facing it. The win's candies (user, 2026-11-16: more candy before the final boss) are Candies Per Kind
    /// of every candy kind, tossed out in front of the player; what they haven't eaten when Collect Seconds are up flies
    /// into their mouth (Feed Leftovers). Time running out is the end of the run: no lucky coins, a death and a new run.
    /// A pause (the menu, a notice, the coins) is like being knocked down: nothing counts, and a short grace after it.
    /// Tools > 429 Game > Bonus > Set Up Special Stage 3 builds it (Prefabs/Bonus/Special_Stage_3).
    /// </summary>
    public class DarumaStage : MonoBehaviour
    {
        [Header("Places")]
        [Tooltip("Where the player starts (and goes back to after a fall): the floor, facing the slime (+Z).")]
        [SerializeField] private Transform startSpot;
        [Tooltip("The Giant Slime (its Giant Slime component), standing at the far end.")]
        [SerializeField] private GiantSlime host;
        [Tooltip("Where the bridge begins and ends (for how close the player is: the song gets trickier).")]
        [SerializeField] private Transform pathStart;
        [SerializeField] private Transform pathEnd;

        [Header("Time")]
        [SerializeField] private float seconds = 60f;
        [Tooltip("Seconds after arriving before the first song (the sign is read).")]
        [SerializeField] private float introSeconds = 4f;

        [Header("Song")]
        [Tooltip("The song, note by note (Audio/SFX/Special_Stage_3/song_01..09).")]
        [SerializeField] private AudioClip[] notes = System.Array.Empty<AudioClip>();
        [Tooltip("Seconds a note lasts at normal speed (the last one 1.6 times).")]
        [SerializeField] private float noteSeconds = 0.42f;
        [Range(0f, 1f)]
        [SerializeField] private float songVolume = 1f;
        [Tooltip("The whole song is never longer than this, in seconds (user, 2026-11-06: \"a short song <10 seconds and " +
                 "can be fast and slow randomly while being played\").")]
        [Min(1f)]
        [SerializeField] private float maxSongSeconds = 9.5f;
        [Tooltip("Its speeds: slow stretches go this slow (x to y times normal), fast ones this fast (x to y; the top grows " +
                 "towards Fast Near as the player gets close).")]
        [SerializeField] private Vector2 slowTempo = new(0.45f, 0.8f);
        [SerializeField] private Vector2 fastTempo = new(1.4f, 2.6f);
        [Min(1f)]
        [SerializeField] private float fastNear = 3.5f;
        [Tooltip("How much a note's pitch follows its speed (0 = never, 1 = fully: twice as fast, an octave up).")]
        [Range(0f, 1f)]
        [SerializeField] private float pitchFollowsTempo = 0.25f;
        [Tooltip("Shown on it while it sings (the music notes).")]
        [SerializeField] private GameObject singEffect;

        [Header("Looking")]
        [SerializeField] private AudioClip turnSound;
        [SerializeField] private AudioClip lookSound;
        [Tooltip("How fast it turns round, degrees a second.")]
        [SerializeField] private float turnSpeed = 900f;
        [Tooltip("Seconds it looks (random between), and near the end.")]
        [SerializeField] private Vector2 lookSeconds = new(1.5f, 3f);
        [SerializeField] private Vector2 lookSecondsNear = new(2f, 3.5f);
        [Tooltip("Seconds after it has turned before moving counts (to stop).")]
        [SerializeField] private float grace = 0.35f;
        [Tooltip("Moving counts: walking further than this (metres), the head moving further than this, or a hand faster than this (m/s).")]
        [SerializeField] private float walkLimit = 0.08f;
        [SerializeField] private float headLimit = 0.25f;
        [SerializeField] private float handSpeedLimit = 1.6f;
        [Tooltip("On while it looks (red).")]
        [SerializeField] private Light lookLight;

        [Header("Caught")]
        [SerializeField] private AudioClip caughtSound;
        [Tooltip("The bomber slimes it lets out (Daruma_Bomber: fast).")]
        [SerializeField] private SlimeBomber bomber;
        [Min(1)]
        [SerializeField] private int bombers = 14;
        [Tooltip("Seconds between two of them.")]
        [SerializeField] private float bomberEvery = 0.12f;
        [SerializeField] private Color[] bomberColours = { new(0.5f, 1f, 0.85f), new(1f, 0.6f, 0.9f), new(0.8f, 0.65f, 1f), new(1f, 0.85f, 0.4f) };
        [Tooltip("How far and high a splat throws the player (over the bridge's edge).")]
        [SerializeField] private float pushDistance = 3f;
        [SerializeField] private float pushHeight = 0.9f;
        [Tooltip("Caught this long without falling: it pushes them itself (then every 1.5 s).")]
        [SerializeField] private float forceAfter = 3.5f;

        [Header("Caught: the snowman's rocket punch (gate 2, 2026-12-10)")]
        [Tooltip("Set: caught, the host's fist flies off its arm like a rocket (flame trail, smoke, a flash) and punches " +
                 "the player off the bridge, then flies back (user 2026-12-10: the Daruma at the end of gate 2 is a " +
                 "snowman, \"a rocket punch would fly and hit Player, make it flashy\"). Empty: the bomber slimes, as before. " +
                 "The fist's look (Prefabs/Bonus/Snowman_Rocket_Fist: the mesh centred, a trail), sized like Rocket Arm.")]
        [SerializeField] private GameObject rocketFist;
        [Tooltip("The host's own fist: hidden while its copy flies; the copy starts where it is.")]
        [SerializeField] private Renderer rocketArm;
        [Tooltip("The left fist: rocket punches come from both, left and right in turn.")]
        [SerializeField] private Renderer rocketArmLeft;
        [Tooltip("Set: every rocket punch is a real punch (Snowman Arms: the boss's punch clip), and the fist fires at full " +
                 "stretch. Empty: it rattles on the arm for Rocket Wind Up and fires.")]
        [SerializeField] private SnowmanArms arms;
        [Tooltip("Seconds between one rocket punch and the next in a row (left, right, left...).")]
        [Min(0f)] [SerializeField] private float punchGap = 0.3f;
        [Tooltip("The flying fist's size, times the fist's own (it starts at the punch's swollen size).")]
        [Min(0.2f)] [SerializeField] private float rocketFlySize = 1.4f;
        [Tooltip("With Snowman Arms: the fist stays on its arm, which stretches like rubber out to the target and snaps " +
                 "back (user 2026-12-10: \"like Luffy\"). Off: the fist flies off as a rocket.")]
        [SerializeField] private bool stretchPunch;
        [Tooltip("The stretching fist's speed (metres a second, from x to y over 0.3 s).")]
        [SerializeField] private Vector2 stretchSpeed = new(12f, 32f);
        [Tooltip("Seconds the stretched arm takes to snap back.")]
        [Min(0.05f)] [SerializeField] private float snapBack = 0.22f;
        [Tooltip("The whoosh as the arm shoots out and snaps back (empty: the rocket's fire sound).")]
        [SerializeField] private AudioClip stretchSound;
        [Tooltip("How hard the stretched arm wobbles like rubber (x; 0 = stiff): it shakes as it shoots out, most at the hit, " +
                 "and again as it snaps back (user 2026-12-10: \"make the stretched arm wobble more like rubber\").")]
        [Min(0f)] [SerializeField] private float rubberWobble = 1f;
        [Tooltip("The stretch punch's hit on the player, and on a racer (user 2026-12-10: \"make the fist hit sound more " +
                 "cartoony\"; Snowman_Punch_Cartoon / _Small: a thud, a bonk and a spring boing). Empty: Rocket Hit Sound.")]
        [SerializeField] private AudioClip punchHitSound;
        [SerializeField] private AudioClip punchHitSoundSmall;
        [Tooltip("Seconds the fist shakes (at the end of the punch, or on the arm without Snowman Arms) before it fires, its speed (metres a second, from x to y), and how " +
                 "much harder than a splat it throws the player.")]
        [Min(0f)] [SerializeField] private float rocketWindUp = 0.55f;
        [SerializeField] private Vector2 rocketSpeed = new(6f, 22f);
        [Min(0.1f)] [SerializeField] private float rocketPushTimes = 1.3f;
        [Tooltip("Played (Effect Pool) along the way, every Rocket Smoke Every seconds, at its size.")]
        [SerializeField] private GameObject rocketSmoke;
        [Min(0.01f)] [SerializeField] private float rocketSmokeEvery = 0.04f;
        [Min(0.01f)] [SerializeField] private float rocketSmokeSize = 0.6f;
        [Tooltip("Played as it fires (at the arm) and as it hits (at the face), at their sizes.")]
        [SerializeField] private GameObject rocketFlash;
        [SerializeField] private GameObject[] rocketHitEffects = System.Array.Empty<GameObject>();
        [Min(0.01f)] [SerializeField] private float rocketHitSize = 1.2f;
        [SerializeField] private AudioClip rocketFireSound;
        [SerializeField] private AudioClip rocketHitSound;
        [Tooltip("Off: the host keeps its own colours (the snowman); the lights show sing and look.")]
        [SerializeField] private bool tintHost = true;

        [Header("Win and lose")]
        [Tooltip("Touching it: a hand or the head this close to its skin (metres).")]
        [SerializeField] private float touchReach = 0.2f;
        [SerializeField] private int exp = 200;
        [Tooltip("Candies a win tosses out, each one of Candy Prefabs at random (only when Candies Per Kind is 0).")]
        [SerializeField] private int candies = 30;
        [SerializeField] private GameObject[] candyPrefabs = System.Array.Empty<GameObject>();
        [Tooltip("A win's prize: this many candies, each one of Candy Prefabs (the 6 kinds, one per stat) at random (user " +
                 "2026-11-16: \"42 random candies, go big feel good\", for better stats before the final boss). 42 = about 7 " +
                 "of a kind, about +3.5 candy points a stat with none of the player's own (Player Level's candy rules). All " +
                 "of it counts: what isn't caught is fed at the end. 0 = Candies at random, as before (no feeding).")]
        [Min(0)]
        [SerializeField] private int prizeCandies = 42;
        [Tooltip("Seconds the candies take to come out (all at once they'd knock each other about).")]
        [Min(0.5f)]
        [SerializeField] private float candySpread = 5f;
        [Tooltip("When Collect Seconds are up, every candy still lying on the stage flies into the player's mouth and is " +
                 "eaten (its buff and heal), one after another, so the whole prize counts.")]
        [SerializeField] private bool feedLeftovers = true;
        [Tooltip("Seconds between two candies flying in.")]
        [Min(0.02f)]
        [SerializeField] private float feedEvery = 0.12f;
        [SerializeField] private GameObject winEffect;
        [SerializeField] private AudioClip winSound;
        [SerializeField] private AudioClip laughSound;
        [Tooltip("When the player falls off (user 2026-12-10: \"make the snowman laugh when the player falls off\"): he turns " +
                 "to them, throws his head back, hands on his belly, and laughs one of these (in turn; through the singing " +
                 "voice, so it carries to the start) for Fall Laugh Seconds before he turns away to sing again. Time's up laughs " +
                 "the same way (user: \"Yes, same laugh\").")]
        [SerializeField] private AudioClip[] fallLaughs = System.Array.Empty<AudioClip>();
        [Min(0f)] [SerializeField] private float fallLaughSeconds = 2.2f;
        [Range(0f, 1f)] [SerializeField] private float fallLaughVolume = 1f;
        private int nextLaugh;
        [SerializeField] private AudioClip tickSound;
        [Tooltip("Seconds to grab the candies before the seed shows.")]
        [SerializeField] private float collectSeconds = 15f;

        [Header("After a win: the seed and the rooftop")]
        [Tooltip("Not eaten after this many seconds: it's eaten for them (as if touched).")]
        [Min(1f)]
        [SerializeField] private float seedSeconds = 20f;
        [Tooltip("The seed shows this far to the player's side, kept this close to the slime's centre (its platform is " +
                 "7 x 7 m), this high over the floor (metres).")]
        [SerializeField] private float seedBeside = 1f;
        [SerializeField] private float seedArea = 3f;
        [SerializeField] private float seedHeight = 0.5f;
        [Tooltip("Seconds in the black waiting for the rooftop before the view comes back (with a warning; it keeps " +
                 "waiting on the stage, never back to the PlayGround).")]
        [Min(1f)]
        [SerializeField] private float roofWaitSeconds = 20f;
        [Tooltip("The player is put this far from the Lid (metres), facing it.")]
        [Min(0.5f)]
        [SerializeField] private float lidStandOff = 4f;
        [Tooltip("GAMESTAGES states that mean the way goes straight to the Pumpkin Boss and no rooftop comes (gate 1 since " +
                 "2026-11-16: 'Boss PG', then 'clean it' and 'BOSS'). Reached in the black, the player is put by the boss's " +
                 "spot instead of the Lid.")]
        [SerializeField] private string[] bossStates = { "Boss PG", "clean it", "BOSS" };
        [Tooltip("The scene object the Pumpkin Boss comes up at (GAMESTAGES' -BOSS-), and how far from it the player is put " +
                 "(metres, behind it as it faces), facing it.")]
        [SerializeField] private string bossSpotName = "-BOSS-";
        [Min(1f)]
        [SerializeField] private float bossStandOff = 6f;

        [Header("Pause")]
        [Tooltip("Seconds after a pause or getting up before moving counts again.")]
        [Min(0f)]
        [SerializeField] private float resumeGrace = 1f;

        [Header("Host colour (a clear cue)")]
        [Tooltip("The host's skin while the stage runs: the flying slime's paint texture (Flying_Slime_Paint: white where it " +
                 "takes the colour, the stem, eyes and mouth as they are), so the colours below show clean. Empty: its own.")]
        [SerializeField] private Texture hostPaint;
        [Tooltip("Its colour while it sings (walk!), while it looks (freeze!), and once it's over.")]
        [SerializeField] private Color singColour = new(0.25f, 0.95f, 0.35f);
        [SerializeField] private Color lookColour = new(1f, 0.15f, 0.12f);
        [SerializeField] private Color restColour = new(1f, 0.8f, 0.3f);

        [Header("Signs and look")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text statusText;
        [Tooltip("Shown on the status sign as the stage starts.")]
        [SerializeField] private string stageTitle = "SPECIAL STAGE 3";
        [Tooltip("While the stage runs, the fog starts and ends this far (so the slime shows at the far end).")]
        [SerializeField] private Vector2 fog = new(14f, 48f);
        [Tooltip("While the stage runs, a flat ambient light this colour (gate 2's snowman bridge, 2026-12-10: its snowman " +
                 "was near black under the night's own). Alpha 0: the scene's own.")]
        [SerializeField] private Color ambient = new(0f, 0f, 0f, 0f);

        /// <summary>The stage being played (only one at a time).</summary>
        public static DarumaStage Running { get; private set; }

        /// <summary>Raised when it's over: won or not.</summary>
        public static event System.Action<DarumaStage, bool> Ended;

        /// <summary>The seed a win leaves on the slime's platform (Items/Chest/The_Seed; Special Stage 3 Trigger hands it
        /// over). Empty: a win sets GAMESTAGES The_Seed itself (no item, no heal).</summary>
        public GameObject SeedPrefab { get; set; }

        /// <summary>
        /// A gate's bonus stage (gate 2's snowman bridge, 2026-12-10): a win gives Win Pieces seed pieces and a time-up
        /// gives none, and either way the player goes back where they came from (no rooftop, no end of the run). Set it
        /// right after Special Stage 3 Trigger's Start Stage.
        /// </summary>
        public bool BackWhenDone { get; set; }
        public int WinPieces { get; set; }
        /// <summary>A seed piece's look for Win Pieces (a Seed_* prefab), its puff and chime.</summary>
        public GameObject PieceLook { get; set; }
        public GameObject PieceEffect { get; set; }
        public AudioClip PieceSound { get; set; }
        /// <summary>The seed pieces this stage gave.</summary>
        public int PiecesWon { get; private set; }
        /// <summary>Rocket punches fired (tests).</summary>
        public int RocketPunches { get; private set; }

        /// <summary>Over: the player back where they were, on the rooftop, or dying (Play tests read it).</summary>
        public bool Finished { get; private set; }
        public bool Won { get; private set; }
        public bool Caught { get; private set; }
        public bool Looking { get; private set; }
        /// <summary>Times he laughed at the player's fall, and at time's up (tests).</summary>
        public int FallLaughs { get; private set; }
        public int TimeUpLaughs { get; private set; }
        public bool Singing { get; private set; }
        public int Falls { get; private set; }

        // (2026-12-10) For the slime racers (Daruma Racers): when this song ends (Time.time), how long the turn and the
        // moment to stop take after it (then it looks), whether the game is on or over, the places and the player's head.
        public float SongEndsAt { get; private set; } = -1f;
        public float LookDelay => Mathf.Max(0.05f, 180f / Mathf.Max(1f, turnSpeed)) + grace;
        public bool Started => timing;
        public bool Over => over;
        public Transform PathStart => pathStart;
        public Transform PathEnd => pathEnd;
        public Transform StartSpot => startSpot;
        public GiantSlime Host => host;
        public Transform PlayerHead => head;
        public bool PlayerExcused => Excused();

        /// <summary>
        /// A slime racer jumped on the player while it looks (Daruma Racers' clinger, user 2026-12-10): caught, as if they
        /// moved. False (nothing happens) when it isn't looking, they're caught already, the game is over, or they're down
        /// or paused.
        /// </summary>
        public bool CatchPlayer()
        {
            if (!Looking || Caught || over || Excused()) return false;
            Caught = true;
            Why = Reason.Slime;
            return true;
        }

        /// <summary>What gave the player away, the first thing that did (Stage Trials > Bridge; for the icon and the log).</summary>
        public enum Reason { None, Foot, Head, LeftHand, RightHand, Slime }

        public Reason Why { get; private set; }

        /// <summary>Restarts from half-way (its own preset).</summary>
        public int HalfwayRestarts { get; private set; }

        private StageTrials.BridgeTrial trial;
        private TrackingWatch tracking;
        private TrialCard whyCard;
        // Where a fall puts the player back while this stage runs.
        private Vector3 fallSpot;

        // The icon of what moved, in front of the player for a moment; they fell meanwhile: in front of them again.
        private IEnumerator ShowWhy(Reason why)
        {
            var picture = why == Reason.Head ? trial.headIcon : why == Reason.Foot ? trial.footIcon : trial.handIcon;
            if (picture == null || head == null || trial.iconMaterial == null) yield break;
            if (whyCard != null) Destroy(whyCard.gameObject);
            whyCard = TrialCard.Make("Caught Why", transform, WhySpot(), trial.iconMaterial, Color.white, 0.3f, picture);
            whyCard.Pulse = 0.08f;
            whyCard.Beat = 2f;
            var card = whyCard;
            for (float t = 0f; t < trial.reasonSeconds && card != null; t += Time.deltaTime)
            {
                if (head != null && (card.transform.position - head.position).sqrMagnitude > 9f) card.Place = transform.InverseTransformPoint(WhySpot());
                yield return null;
            }
            if (card != null) Destroy(card.gameObject);
        }

        private Vector3 WhySpot()
        {
            var ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            ahead = ahead.sqrMagnitude > 0.001f ? ahead.normalized : transform.forward;
            return head.position + ahead * 1.2f + Vector3.down * 0.26f;
        }

        // Punched off past the middle: back at the middle instead of the start (Stage Trials > Bridge > Halfway Restart).
        private void PickFallSpot()
        {
            if (startSpot == null) return;
            bool half = trial.halfwayRestart && pathStart != null && pathEnd != null && Progress() >= trial.halfwayShare;
            fallSpot = startSpot.position;
            if (half)
            {
                fallSpot = Vector3.Lerp(pathStart.position, pathEnd.position, trial.halfwayShare);
                fallSpot.y = startSpot.position.y;
            }
            FallOutOfWorld.ReturnSpot = fallSpot;
        }
        public float TimeLeft => Mathf.Max(0f, endsAt - Time.time);

        private XROrigin origin;
        private Transform head, leftHand, rightHand;
        private AudioSource voice;
        private Transform away;
        private float endsAt = float.MaxValue;
        private bool over, timing;
        private Vector3 returnSpot;
        private float returnYaw;
        private readonly List<GameObject> frozen = new();
        private readonly List<SlimeBomber> sent = new();
        private TeleportationProvider teleport;
        private GameObject teleportRay;
        private bool teleportWas, rayWas;
        private float fogStartWas, fogEndWas;
        private bool fogSet;
        private UnityEngine.Rendering.AmbientMode ambientModeWas;
        private Color ambientWas;
        private bool ambientSet;
        private float caughtAt, pushedAt;
        private int lastTick = -1;
        // Where the player came from is known (they were taken in), and the host's colour override.
        private bool tookPlayer;
        private MaterialPropertyBlock hostBlock;
        private Renderer[] hostLooks;
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        // The player's health (PlayerHealth FSM), for "knocked down".
        private HutongGames.PlayMaker.FsmFloat playerHealth;
        // Moving doesn't count until then (just back from a pause or from being down).
        private float excusedUntil;
        // GAMESTAGES' bool the seed sets, and its seed FSM's state and event.
        private const string SeedBool = "The_Seed";
        private const string SeedWaitState = "Rotate and Wait";
        private const string SeedEatenEvent = "next";

        /// <summary>
        /// Takes the player in (fade, the PlayGround waits, onto the bridge) and starts the game. Running is set at once;
        /// the player is taken after Start Delay seconds, and never while down or paused.
        /// </summary>
        public void Begin(float startDelay = 0f)
        {
            if (Running != null && Running != this) { Destroy(gameObject); return; }
            Running = this;
            trial = StageTrials.I.bridge;
            if (trial.trackingGuard) tracking = gameObject.AddComponent<TrackingWatch>();
            StartCoroutine(Play(startDelay));
        }

        private void Awake()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0.5f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 8f;
            voice.maxDistance = 80f;
            if (host != null)
            {
                away = new GameObject("Host Looks Away").transform;
                away.SetParent(transform, false);
                away.position = host.transform.position + (host.transform.position - (startSpot != null ? startSpot.position : transform.position)).normalized * 6f;
            }
            if (lookLight != null) lookLight.enabled = false;
            if (singEffect != null) singEffect.SetActive(false);
            if (statusText != null) statusText.text = "";
        }

        private void OnEnable() => SlimeBomber.FaceHit += OnFaceHit;

        private void OnDisable()
        {
            SlimeBomber.FaceHit -= OnFaceHit;
            FallOutOfWorld.Fell -= OnFell;
            Game.Leveling.PlayerLevel.CandyEaten -= OnPrizeCandy;
        }

        private void OnDestroy()
        {
            // Cleared away mid-game (e.g. Game Over): give everything back, and a player still out here (within 60 m of the
            // stage) goes back where they came from instead of standing in the empty void.
            Restore();
            if (tookPlayer && !Finished && origin != null && head != null &&
                (HeadFloor() - transform.position).sqrMagnitude < 60f * 60f)
                MovePlayer(returnSpot, returnYaw);
            if (Running == this) Running = null;
        }

        // ------------------------------------------------------------------ the game

        private IEnumerator Play(float startDelay)
        {
            origin = FindAnyObjectByType<XROrigin>();
            head = origin != null && origin.Camera != null ? origin.Camera.transform : (Camera.main != null ? Camera.main.transform : null);
            leftHand = Find(origin, "Left Controller");
            rightHand = Find(origin, "Right Controller");
            // The pot's smoke first; never mid coin flip, mid revive or while paused (the rig isn't moved then).
            if (startDelay > 0f) yield return new WaitForSeconds(startDelay);
            while (PlayerDown() || Paused()) yield return null;
            var fade = HeadsetFade.Find();
            if (fade != null) fade.FadeOut(0.5f);
            yield return new WaitForSeconds(0.6f);

            // The PlayGround waits; the bridge takes the player in, no teleport here.
            returnSpot = HeadFloor();
            returnYaw = HeadYaw();
            tookPlayer = true;
            // Special Stage Type 3: level-0 stats until Restore (user, 2026-11-10).
            gameObject.AddComponent<Game.Leveling.SpecialStageStats>();
            Freeze(true);
            Teleporting(false);
            Fog(true);
            if (startSpot != null)
            {
                // Far out from the world's middle: the sky's FIREKILL sphere (75 m) is held open meanwhile (2026-12-10:
                // gate 2's bridge killed the player the moment they got there).
                Game.Runner.WorldEdgeHold.Hold(this);
                MovePlayer(startSpot.position, startSpot.eulerAngles.y);
                fallSpot = startSpot.position;
                FallOutOfWorld.ReturnSpot = fallSpot;
                FallOutOfWorld.ReturnYaw = startSpot.eulerAngles.y;
            }
            FallOutOfWorld.Fell += OnFell;
            if (host != null)
            {
                host.TurnSpeed = turnSpeed;
                host.FaceTarget = away;
            }
            HostColour(restColour);
            if (fade != null) fade.FadeIn(0.8f);
            Status(stageTitle);
            yield return new WaitForSeconds(introSeconds);
            Status("");

            endsAt = Time.time + seconds;
            timing = true;
            StageLog.Begin(this, "Snowman Bridge");
            while (!over)
            {
                // Sing with its back turned.
                yield return Sing();
                if (over) break;
                // Turn round and look.
                yield return Look();
                if (over) break;
                if (Caught)
                {
                    yield return Catch();
                    continue;
                }
                // Back to singing.
                if (host != null) host.FaceTarget = away;
                ArmsPose(SnowmanArms.Pose.CoverFace);
                if (lookLight != null) lookLight.enabled = false;
                yield return new WaitForSeconds(0.35f);
            }
        }

        private IEnumerator Sing()
        {
            Singing = true;
            Looking = false;
            if (host != null) host.FaceTarget = away;
            // Hands over his eyes while he sings (user 2026-12-10).
            ArmsPose(SnowmanArms.Pose.CoverFace);
            HostColour(singColour);
            if (singEffect != null) singEffect.SetActive(true);
            var plan = PlanSong(Progress());
            float songLength = 0f;
            foreach (var n in plan) songLength += n.seconds;
            SongEndsAt = Time.time + songLength;
            for (int i = 0; i < plan.Count && !over; i++)
            {
                var note = plan[i];
                if (notes.Length > 0 && notes[note.index % notes.Length] != null)
                {
                    voice.Stop();
                    voice.clip = notes[note.index % notes.Length];
                    voice.volume = songVolume;
                    // Fast stretches sound a little higher, slow ones a little lower.
                    voice.pitch = Mathf.Clamp(Mathf.Pow(note.tempo, pitchFollowsTempo), 0.75f, 1.45f);
                    voice.Play();
                }
                if (host != null) host.Kick(0.12f);
                float until = Time.time + note.seconds;
                while (Time.time < until && !over) yield return null;
            }
            voice.pitch = 1f;
            if (singEffect != null) singEffect.SetActive(false);
            Singing = false;
        }

        private IEnumerator Look()
        {
            if (host != null) host.FaceTarget = head;
            // Fists up before his chest as he turns, ready to punch (user 2026-12-10).
            ArmsPose(SnowmanArms.Pose.Guard);
            HostColour(lookColour);
            PlayAt(turnSound, host != null ? host.transform.position : transform.position, 1f);
            if (lookLight != null) lookLight.enabled = true;
            if (trial.stopSign) Status("STOP!");
            StageLog.Count("looks");
            // The turn, then a moment to stop.
            yield return new WaitForSeconds(Mathf.Max(0.05f, 180f / Mathf.Max(1f, turnSpeed)));
            PlayAt(lookSound, host != null ? host.Mouth : transform.position, 1f);
            yield return new WaitForSeconds(grace);
            Looking = true;
            float p = Progress();
            var range = p > 0.66f ? lookSecondsNear : lookSeconds;
            float until = Time.time + Random.Range(range.x, range.y);
            // Walking is measured where the head was in the play area: a snap turn swings the rig round the head, which
            // moved the rig itself by up to ~0.3 m and counted as walking whenever the player stood away from the play
            // area's middle (play test 2026-11-10); round the head it hardly moves. Leaning is the head check's job.
            var headAt = Local(head);
            var headLast = headAt;
            var rigAt = RigSpot(headAt);
            var leftAt = Local(leftHand);
            var rightAt = Local(rightHand);
            while (Time.time < until && !over && !Caught)
            {
                // Knocked down (health out, the lucky coins, getting back up) or paused (the menu, a notice), or only just
                // back from either: nothing counts, and getting up (or the punch that closes a notice) isn't moving.
                if (Excused())
                {
                    headAt = headLast = Local(head);
                    rigAt = origin != null ? RigSpot(headAt) : rigAt;
                    leftAt = Local(leftHand);
                    rightAt = Local(rightHand);
                    yield return null;
                    continue;
                }
                var rigNow = origin != null ? RigSpot(headAt) : rigAt;
                var walk = rigNow - rigAt;
                walk.y = 0f;
                var headNow = Local(head);
                var leftNow = Local(leftHand);
                var rightNow = Local(rightHand);
                float dt = Mathf.Max(0.0001f, Time.deltaTime);
                bool leftFine = leftHand != null, rightFine = rightHand != null;
                if (tracking != null)
                {
                    leftFine &= !tracking.Quiet(TrackingWatch.Left, (leftNow - leftAt).magnitude);
                    rightFine &= !tracking.Quiet(TrackingWatch.Right, (rightNow - rightAt).magnitude);
                    if (tracking.Quiet(TrackingWatch.Head, (headNow - headLast).magnitude))
                    {
                        // No view to judge by (lost, just back, recentred): measured afresh from here.
                        headAt = headLast = headNow;
                        rigAt = origin != null ? RigSpot(headAt) : rigAt;
                        leftAt = leftNow;
                        rightAt = rightNow;
                        yield return null;
                        continue;
                    }
                }
                var why = walk.magnitude > walkLimit ? Reason.Foot
                    : (headNow - headAt).magnitude > headLimit ? Reason.Head
                    : leftFine && (leftNow - leftAt).magnitude / dt > handSpeedLimit ? Reason.LeftHand
                    : rightFine && (rightNow - rightAt).magnitude / dt > handSpeedLimit ? Reason.RightHand
                    : Reason.None;
                headLast = headNow;
                leftAt = leftNow;
                rightAt = rightNow;
                if (why != Reason.None)
                {
                    Why = why;
                    Caught = true;
                }
                yield return null;
            }
            Looking = false;
            if (trial.stopSign && !Caught && !over) Status("");
        }

        private IEnumerator Catch()
        {
            caughtAt = Time.time;
            pushedAt = -10f;
            Status("CAUGHT!");
            StageLog.Count("caught by " + Why);
            if (trial.catchReason && Why != Reason.None && Why != Reason.Slime)
            {
                Status("CAUGHT!\n<size=60%>" + (Why == Reason.Head ? "Your head moved" : Why == Reason.Foot ? "Your feet moved" : "Your hand moved") + "</size>");
                StartCoroutine(ShowWhy(Why));
            }
            PickFallSpot();
            PlayAt(caughtSound, host != null ? host.Mouth : transform.position, 1f);
            int falls = Falls;
            if (rocketFist != null)
            {
                // The snowman's rocket punch: its fist flies off and punches them off the bridge.
                while (Excused() && !over) yield return null;
                if (!over && head != null)
                {
                    if (host != null) host.FaceTarget = head;
                    // First in the row: the player's punch before any racers'.
                    var shot = Queue(new Shot { target = head, player = true, wanted = () => !over && Falls == falls, hit = PlayerRocketHit }, true);
                    while (!shot.done) yield return null;
                }
            }
            else
            {
                // A stream of bomber slimes out of its mouth, straight at the player (it holds its fire while they're down
                // or the game is paused).
                for (int i = 0; i < bombers && Falls == falls && !over; i++)
                {
                    while (Excused() && !over) yield return null;
                    Spit(i);
                    yield return new WaitForSeconds(bomberEvery);
                }
            }
            // Until they fall: none splatted in time, it pushes them itself (never while they're down; the wait starts
            // again once they're up). Caught on the start platform (its walls keep them on it; play test 2026-12-10: it
            // waited for a fall until time ran out): they're at the start already, so the catch ends there.
            while (Falls == falls && !over)
            {
                if (OnStart()) break;
                if (Excused()) caughtAt = Time.time;
                else if (Time.time - caughtAt > forceAfter && Time.time - pushedAt > 1.5f) Push();
                yield return null;
            }
            Caught = false;
            Status("");
            ClearBombers();
            // They fell off: he laughs at them first.
            if (Falls != falls && !over) yield return Laugh(true);
            if (host != null) host.FaceTarget = away;
            ArmsPose(SnowmanArms.Pose.CoverFace);
            if (lookLight != null) lookLight.enabled = false;
            yield return new WaitForSeconds(1f);
        }

        // Ho ho ho: facing the player (after a fall: back at the start), head thrown back, hands on his belly, hopping on each
        // "ho". After a fall it stops if the game ends meanwhile (time's up laughs its own); at time's up it plays through.
        private IEnumerator Laugh(bool atFall)
        {
            if (fallLaughSeconds <= 0f) yield break;
            if (atFall) FallLaughs++;
            else TimeUpLaughs++;
            if (host != null)
            {
                host.FaceTarget = head;
                host.OpenFor(fallLaughSeconds * 0.85f);
            }
            ArmsPose(SnowmanArms.Pose.Laugh);
            var clip = fallLaughs.Length > 0 ? fallLaughs[nextLaugh++ % fallLaughs.Length] : laughSound;
            if (clip != null && voice != null)
            {
                voice.Stop();
                voice.pitch = 1f;
                voice.clip = clip;
                voice.volume = fallLaughVolume;
                voice.Play();
            }
            float until = Time.time + fallLaughSeconds;
            float nextKick = Time.time;
            while (Time.time < until && !(atFall && over))
            {
                // A little squash on every other "ho".
                if (host != null && Time.time >= nextKick && Time.time < until - 0.5f)
                {
                    host.Kick(0.15f);
                    nextKick = Time.time + 0.45f;
                }
                yield return null;
            }
        }

        private void Spit(int i)
        {
            if (bomber == null || host == null) return;
            host.Spit();
            host.OpenFor(0.5f);
            var from = host.Mouth;
            var to = head != null ? head.position : from + Vector3.back;
            var dir = (to - from).normalized;
            var made = Instantiate(bomber, from + dir * 0.4f, Quaternion.LookRotation(dir), transform);
            var colour = bomberColours.Length > 0 ? bomberColours[i % bomberColours.Length] : Color.white;
            made.Launch(colour, dir * Random.Range(5f, 8f) + Random.insideUnitSphere * 1.5f + Vector3.up * 1f);
            sent.Add(made);
        }

        private void OnFaceHit(SlimeBomber who)
        {
            if (!Caught || !sent.Contains(who) || Excused()) return;
            if (Time.time - pushedAt < 1f) return;
            Push();
        }

        // ------------------------------------------------------------------ rocket punches (gate 2)

        // A rocket punch to throw: at Target (+ Up metres), while Wanted; Hit where it lands (the fist's way); Finished
        // at the end, hit or not.
        private class Shot
        {
            public Transform target;
            public float up, hitScale = 1f;
            public bool player, done;
            public System.Func<bool> wanted;
            public System.Action<Vector3, Vector3> hit;
            public System.Action finished;
        }

        private readonly List<Shot> shots = new();
        private readonly bool[] armOut = new bool[2];
        private readonly Vector3[] fistRest = new Vector3[2];
        private readonly bool[] fistRestKnown = new bool[2];
        private bool nextLeft;
        private Coroutine puncher;

        /// <summary>
        /// A rocket punch at Target (Up metres above its pivot), from the next free arm, left and right in turn (user
        /// 2026-12-10: "left right left right if many things need to be hit with rocket punch"). Wanted false: no longer
        /// needed (it isn't thrown, or flies back). Hit: where it landed and the fist's way. Finished: at the end, hit or
        /// not. Hit Scale sizes the hit's flash and blast.
        /// </summary>
        public void RocketAt(Transform target, float up, System.Func<bool> wanted, System.Action<Vector3, Vector3> hit,
            System.Action finished = null, float hitScale = 1f)
        {
            var shot = new Shot { target = target, up = up, wanted = wanted, hit = hit, finished = finished, hitScale = hitScale };
            // (No rocket and no stretching arms on this stage: nothing is thrown.)
            if (rocketFist == null && !(stretchPunch && arms != null)) Finish(shot);
            else Queue(shot, false);
        }

        // A fist's middle, from its mesh (a hidden renderer's bounds don't follow it).
        private static Vector3 Centre(Renderer fist)
        {
            var filter = fist.GetComponent<MeshFilter>();
            return filter != null && filter.sharedMesh != null
                ? fist.transform.TransformPoint(filter.sharedMesh.bounds.center)
                : fist.bounds.center;
        }

        private Shot Queue(Shot shot, bool first)
        {
            if (first) shots.Insert(0, shot);
            else shots.Add(shot);
            if (puncher == null) puncher = StartCoroutine(Puncher());
            return shot;
        }

        // One after another, Punch Gap apart, each from the arm whose turn it is (or the other one, if that's out).
        private IEnumerator Puncher()
        {
            while (shots.Count > 0)
            {
                var shot = shots[0];
                if (shot.target == null || over || (shot.wanted != null && !shot.wanted()))
                {
                    shots.RemoveAt(0);
                    Finish(shot);
                    continue;
                }
                bool left;
                if (!armOut[nextLeft ? 0 : 1]) left = nextLeft;
                else if (!armOut[nextLeft ? 1 : 0]) left = !nextLeft;
                else
                {
                    yield return null;
                    continue;
                }
                shots.RemoveAt(0);
                nextLeft = !left;
                StartCoroutine(Throw(left, shot));
                yield return new WaitForSeconds(punchGap);
            }
            puncher = null;
        }

        private static void Finish(Shot shot)
        {
            if (shot.done) return;
            shot.done = true;
            shot.finished?.Invoke();
        }

        // The rocket punch (user 2026-12-10: "do real rocket punch"): with Arms, the snowman throws a real punch (the
        // boss's punch clip), and at full stretch the fist fires off the end of the arm; without, the fist rattles on the
        // arm (Rocket Wind Up) and fires. A flash and a whoosh, then it flies at the target with its trail and smoke,
        // shrinking from the punch's swollen size, hits with a flash and a blast, and flies back onto the arm, which then
        // finishes its punch.
        private IEnumerator Throw(bool left, Shot shot)
        {
            int side = left ? 0 : 1;
            armOut[side] = true;
            RocketPunches++;
            var fist = left ? rocketArmLeft : rocketArm;
            if (fist != null && !fistRestKnown[side])
            {
                fistRest[side] = fist.transform.lossyScale;
                fistRestKnown[side] = true;
            }
            bool real = arms != null && arms.Ready(left);
            if (host != null) host.Kick(0.5f);
            if (real)
            {
                arms.Punch(left);
                for (float t = 0f; t < 2f && !arms.AtPeak(left) && !over; t += Time.deltaTime) yield return null;
                arms.Hold(left, true);
                if (stretchPunch)
                {
                    yield return Stretch(left, shot);
                    if (host != null) host.Kick(0.3f);
                    while (arms.Busy(left)) yield return null;
                    armOut[side] = false;
                    yield break;
                }
            }
            Vector3 Home() => fist != null ? Centre(fist) : host != null ? host.Mouth : transform.position;
            var start = Home();
            var made = Instantiate(rocketFist, start, fist != null ? fist.transform.rotation : transform.rotation, transform);
            var big = fist != null ? fist.transform.lossyScale : Vector3.one;
            var small = fistRestKnown[side] ? fistRest[side] * rocketFlySize : big;
            if (left)
            {
                // (The rocket is the right fist's mesh: mirrored, it's the left.)
                big.x = -big.x;
                small.x = -small.x;
            }
            made.transform.localScale = big;
            var trails = made.GetComponentsInChildren<TrailRenderer>(true);
            foreach (var trail in trails) trail.emitting = false;
            if (fist != null) fist.enabled = false;
            // A rattle at the end of the arm, then it fires.
            for (float t = 0f; t < rocketWindUp; t += Time.deltaTime)
            {
                made.transform.position = Home() + Random.insideUnitSphere * 0.06f * (t / Mathf.Max(0.01f, rocketWindUp));
                yield return null;
            }
            start = Home();
            if (rocketFlash != null) EffectPool.Play(rocketFlash, start, rocketHitSize * 0.8f);
            PlayAt(rocketFireSound, start, shot.player ? 1f : 0.7f);
            // (Only at the player's own punch: a shake while he looks counts as the player moving.)
            if (shot.player) ViewShake.Near(start, 4f, 30f);
            foreach (var trail in trails) trail.emitting = true;
            // The flight: faster and faster, after the target, spinning, back to a fist's size.
            var pos = start;
            var way = Vector3.forward;
            float smokeAt = 0f;
            bool hit = false;
            for (float t = 0f; t < 4f && !over && shot.target != null && (shot.wanted == null || shot.wanted()); t += Time.deltaTime)
            {
                var to = shot.target.position + Vector3.up * shot.up;
                way = to - pos;
                float speed = Mathf.Lerp(rocketSpeed.x, rocketSpeed.y, Mathf.Clamp01(t / 0.6f));
                float step = speed * Time.deltaTime;
                if (way.magnitude <= Mathf.Max(0.35f, step))
                {
                    hit = true;
                    break;
                }
                pos += way.normalized * step;
                made.transform.position = pos;
                made.transform.rotation = Quaternion.LookRotation(way.normalized) * Quaternion.Euler(0f, 0f, t * 720f);
                made.transform.localScale = Vector3.Lerp(big, small, Mathf.Clamp01(t / 0.25f));
                smokeAt -= Time.deltaTime;
                if (rocketSmoke != null && smokeAt <= 0f)
                {
                    smokeAt = rocketSmokeEvery;
                    EffectPool.Play(rocketSmoke, pos - way.normalized * 0.3f, rocketSmokeSize);
                }
                yield return null;
            }
            if (hit)
            {
                var at = shot.player && head != null ? head.position + head.forward * 0.25f : pos;
                foreach (var effect in rocketHitEffects) if (effect != null) EffectPool.Play(effect, at, rocketHitSize * shot.hitScale);
                PlayAt(rocketHitSound, at, shot.player ? 1f : 0.7f);
                shot.hit?.Invoke(at, way.normalized);
            }
            Finish(shot);
            // Back onto the arm (held out where it fired).
            foreach (var trail in trails) trail.emitting = false;
            var from = made.transform.position;
            var flown = made.transform.localScale;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                float k = t / 0.8f;
                made.transform.position = Vector3.Lerp(from, Home(), k * k * (3f - 2f * k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
                made.transform.localScale = Vector3.Lerp(flown, big, k);
                yield return null;
            }
            Destroy(made);
            if (fist != null) fist.enabled = true;
            if (real) arms.Hold(left, false);
            if (host != null) host.Kick(0.3f);
            // Its arm is free again once the punch has eased back (or at once, without Arms).
            while (real && arms.Busy(left)) yield return null;
            armOut[side] = false;
        }

        // The stretch punch (user 2026-12-10: "do you know Luffy in OnePiece, when I say rocket punch, I kind of mean like
        // him"): at full stretch the fist goes on out to the target on its arm, which stretches like rubber behind it (the
        // Snow Arm Chain's Stretch Balls), punches, holds a beat, snaps back past the arm a little and wobbles; then the
        // arm finishes its punch.
        private IEnumerator Stretch(bool left, Shot shot)
        {
            var start = arms.FistCentre(left);
            var whoosh = stretchSound != null ? stretchSound : rocketFireSound;
            if (rocketFlash != null) EffectPool.Play(rocketFlash, start, rocketHitSize * 0.5f);
            PlayAt(whoosh, start, shot.player ? 1f : 0.7f);
            // (Only at the player's own punch: a shake while he looks counts as the player moving.)
            if (shot.player) ViewShake.Near(start, 4f, 30f);
            arms.Jiggle(left, 0.5f * rubberWobble);
            var tip = start;
            var way = -transform.forward;
            float smokeAt = 0f, stop = shot.player ? 0.55f : 0.3f;
            bool hit = false;
            for (float t = 0f; t < 3f && !over && shot.target != null && (shot.wanted == null || shot.wanted()); t += Time.deltaTime)
            {
                var to = shot.target.position + Vector3.up * shot.up;
                way = to - tip;
                float step = Mathf.Lerp(stretchSpeed.x, stretchSpeed.y, Mathf.Clamp01(t / 0.3f)) * Time.deltaTime;
                if (way.magnitude <= stop + step)
                {
                    hit = true;
                    if (way.magnitude > stop) tip = to - way.normalized * stop;
                    break;
                }
                tip += way.normalized * step;
                arms.Reach(left, tip, 1f);
                // (It keeps shaking while it shoots out.)
                arms.Jiggle(left, 0.35f * rubberWobble);
                smokeAt -= Time.deltaTime;
                if (rocketSmoke != null && smokeAt <= 0f)
                {
                    smokeAt = rocketSmokeEvery * 1.5f;
                    EffectPool.Play(rocketSmoke, tip - way.normalized * 0.4f, rocketSmokeSize * 0.7f);
                }
                yield return null;
            }
            arms.Reach(left, tip, 1f);
            if (hit)
            {
                // The hit shakes the whole arm.
                arms.Jiggle(left, 1f * rubberWobble);
                var at = shot.player && head != null ? head.position + head.forward * 0.25f : tip + way.normalized * stop;
                foreach (var effect in rocketHitEffects) if (effect != null) EffectPool.Play(effect, at, rocketHitSize * shot.hitScale);
                var bonk = shot.player ? punchHitSound : punchHitSoundSmall != null ? punchHitSoundSmall : punchHitSound;
                PlayAt(bonk != null ? bonk : rocketHitSound, at, shot.player ? 1f : 0.8f);
                shot.hit?.Invoke(at, way.normalized);
            }
            Finish(shot);
            // A beat at full stretch, then the snap back: faster and faster, a little past the arm, a wobble.
            for (float h = 0f; hit && h < 0.08f; h += Time.deltaTime)
            {
                arms.Reach(left, tip, 1f);
                yield return null;
            }
            PlayAt(whoosh, tip, 0.5f);
            arms.Jiggle(left, 0.8f * rubberWobble);
            for (float s = 0f; s < snapBack; s += Time.deltaTime)
            {
                float k = s / snapBack;
                arms.Reach(left, tip, 1f - k * k);
                yield return null;
            }
            // Home with a twang: it shoots a little past and wobbles.
            arms.Jiggle(left, 0.7f * rubberWobble);
            float far = Mathf.Max(0.5f, Vector3.Distance(tip, start));
            for (float s = 0f; s < 0.18f; s += Time.deltaTime)
            {
                float k = s / 0.18f;
                arms.Reach(left, tip, -0.35f / far * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            arms.Reach(left, tip, 0f);
            arms.Hold(left, false);
        }

        // The rocket at the player: the view flinches back and they're thrown off the bridge.
        private void PlayerRocketHit(Vector3 at, Vector3 way)
        {
            if (Excused() || head == null) return;
            ViewShake.Send(ViewShake.Bigger);
            // The view flinches back from the fist (2026-12-10: "make getting punch by snowman flinch Player's view a bit").
            ViewFlinch.Hit(way, 7f, 2f, 0.06f);
            Push(rocketPushTimes);
        }

        // Thrown sideways off the bridge (to the nearer edge), whatever their Toughness.
        private void Push(float times = 1f)
        {
            if (head == null) return;
            pushedAt = Time.time;
            var side = transform.right;
            float offset = Vector3.Dot(head.position - transform.position, side);
            float sign = Mathf.Abs(offset) < 0.1f ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(offset);
            var from = head.position - side * sign;
            from.y = head.position.y;
            Game.Combat.PlayerLaunch.Launch(from, pushHeight * times, pushDistance * times, true, false, 1f);
        }

        private void OnFell()
        {
            Falls++;
            ClearBombers();
            if (startSpot == null || (fallSpot - startSpot.position).sqrMagnitude < 0.01f) return;
            // Half-way only for this one.
            HalfwayRestarts++;
            fallSpot = startSpot.position;
            FallOutOfWorld.ReturnSpot = fallSpot;
        }

        private void Update()
        {
            if (!timing || over) return;
            float left = TimeLeft;
            if (timerText != null)
            {
                int s = Mathf.CeilToInt(left);
                timerText.text = s.ToString();
                timerText.color = s <= 10 ? new Color(1f, 0.35f, 0.3f) : Color.white;
                if (s <= 10 && s != lastTick && s > 0)
                {
                    lastTick = s;
                    PlayAt(tickSound, head != null ? head.position : transform.position, 0.8f);
                }
            }
            // No win while down or paused (walking in real life during a pause doesn't count).
            if (!Caught && !Excused() && Touching())
            {
                StartCoroutine(WinGame());
                return;
            }
            if (left <= 0f) StartCoroutine(LoseGame());
        }

        // The host's body (its mesh renderers' bounds); false if there's none. While an arm punches it doesn't count: stretched
        // across the bridge it made him as wide as the way to the player, so one caught on the start platform (the catch ends
        // there with the arm still out) had "touched" him and won (found 2026-12-22).
        private bool HostBody(out Bounds body)
        {
            body = new Bounds(host != null ? host.transform.position : transform.position, Vector3.zero);
            if (host == null) return false;
            bool any = false;
            bool punching = arms != null && (arms.Busy(true) || arms.Busy(false));
            foreach (var r in host.GetComponentsInChildren<MeshRenderer>())
            {
                if (punching && arms.IsArm(r)) continue;
                if (!any) { body = r.bounds; any = true; } else body.Encapsulate(r.bounds);
            }
            return any;
        }

        private bool Touching()
        {
            if (!HostBody(out var body)) return false;
            float radius = Mathf.Max(body.extents.x, body.extents.z) + touchReach;
            var centre = body.center;
            foreach (var t in new[] { leftHand, rightHand, head })
            {
                if (t == null) continue;
                var d = t.position - centre;
                d.y *= 0.6f;
                if (d.magnitude < radius) return true;
            }
            return false;
        }

        private IEnumerator WinGame()
        {
            over = true;
            Won = true;
            LogEnd("won");
            StopSinging();
            Status("YOU WIN!");
            if (host != null) { host.Kick(0.6f); host.OpenFor(1.2f); host.FaceTarget = head; }
            var at = host != null ? host.Mouth : transform.position;
            if (winEffect != null) Destroy(Instantiate(winEffect, at + Vector3.up * 1.5f, Quaternion.identity), 8f);
            EndGameJackpot.Play(at, exp, 3f, 3, winSound, null);
            // The candies at the player's feet, in front of them.
            var feet = HeadFloor();
            var forward = head != null ? Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized : transform.forward;
            WinCandies(feet + forward * 0.8f + Vector3.up * 0.6f);
            // Never shorter than the fountains take to throw every candy out (play test 2026-11-16: with a short collect
            // time the feed ran while candies were still coming, and a third of the prize was lost).
            float until = Time.time + (prizeCandies > 0 ? Mathf.Max(collectSeconds, candySpread + 0.8f) : collectSeconds);
            while (Time.time < until)
            {
                Status("YOU WIN!\n<size=50%>Grab your candies! " + Mathf.CeilToInt(until - Time.time) + "</size>");
                yield return null;
            }
            yield return FeedLeftovers();
            yield return TopUpPrize();
            if (BackWhenDone)
            {
                // A gate's bonus stage: its seed pieces fly out of the host into the player, then back to the gate.
                for (int i = 0; i < WinPieces; i++)
                {
                    StartCoroutine(BonusPieces.Fly(PieceLook, host != null ? host.Mouth : transform.position, transform, PieceEffect, PieceSound,
                        () => { PiecesWon++; Status("YOU WIN!\n<size=60%>+" + PiecesWon + " pieces of the Seed</size>"); }));
                    yield return new WaitForSeconds(0.35f);
                }
                for (float t = 0f; PiecesWon < WinPieces && t < 4f; t += Time.deltaTime) yield return null;
                PiecesWon = WinPieces;
                if (WinPieces > 0) HutongGames.PlayMaker.Actions.SeedsIntoSoil.AddBonusPieces(WinPieces, "the snowman bridge");
                yield return new WaitForSeconds(1.5f);
                yield return Leave();
                yield break;
            }
            yield return ToTheRooftop();
        }

        // The win's candies: Prize Candies, each a random kind, one fountain per kind (so each kind's count is known and
        // can be topped up), or the old Candies at random.
        private void WinCandies(Vector3 at)
        {
            var up = new Vector2(1.6f, 2.6f);
            var outward = new Vector2(0.5f, 1.3f);
            var kinds = new List<GameObject>();
            foreach (var prefab in candyPrefabs) if (prefab != null) kinds.Add(prefab);
            if (prizeCandies <= 0 || kinds.Count == 0)
            {
                CandyFountain.Play(at, candies, candyPrefabs, 2f, up, outward);
                return;
            }
            prizeCounts.Clear();
            for (int i = 0; i < prizeCandies; i++)
            {
                var kind = kinds[Random.Range(0, kinds.Count)];
                prizeCounts.TryGetValue(kind, out int n);
                prizeCounts[kind] = n + 1;
            }
            prizeEaten.Clear();
            Game.Leveling.PlayerLevel.CandyEaten -= OnPrizeCandy;
            Game.Leveling.PlayerLevel.CandyEaten += OnPrizeCandy;
            foreach (var pair in prizeCounts) CandyFountain.Play(at, pair.Value, new[] { pair.Key }, candySpread, up, outward);
        }

        // How many of each kind this win's prize has.
        private readonly Dictionary<GameObject, int> prizeCounts = new Dictionary<GameObject, int>();

        // The prize's candies eaten so far, by stat (Player Level's Candy Eaten). Play test 2026-11-16: the fountains threw
        // about half the prize off the bridge, so whatever is missing is topped up at the end (Top Up Prize).
        private readonly Dictionary<Game.Leveling.Stat, int> prizeEaten = new Dictionary<Game.Leveling.Stat, int>();

        private void OnPrizeCandy(Game.Leveling.Stat stat)
        {
            prizeEaten.TryGetValue(stat, out int n);
            prizeEaten[stat] = n + 1;
        }

        // After the feed: every kind short of its share of the prize (fallen off the bridge) gets the rest straight into
        // the mouth, so the whole prize always counts. A stat already at its candy cap doesn't count up, so it may get a
        // few extra candies, which do nothing.
        private IEnumerator TopUpPrize()
        {
            Game.Leveling.PlayerLevel.CandyEaten -= OnPrizeCandy;
            if (prizeCandies <= 0 || prizeCounts.Count == 0 || !feedLeftovers || head == null) yield break;
            var missing = new List<GameObject>();
            foreach (var pair in prizeCounts)
            {
                var prefab = pair.Key;
                if (prefab == null) continue;
                int cut = prefab.name.LastIndexOf('_');
                if (cut < 0 || !int.TryParse(prefab.name.Substring(cut + 1), out int number)) continue;
                prizeEaten.TryGetValue(Game.Inventory.CandyKinds.StatOf(number), out int eaten);
                for (int i = eaten; i < pair.Value; i++) missing.Add(prefab);
            }
            if (missing.Count == 0) yield break;
            Status("YOU WIN!\n<size=50%>Candy rush!</size>");
            foreach (var prefab in missing)
            {
                if (head == null) yield break;
                var candy = Instantiate(prefab, head.position + head.forward * 0.6f + Vector3.up * 0.2f, Random.rotation);
                StartCoroutine(FlyIntoMouth(candy));
                yield return new WaitForSeconds(feedEvery);
            }
            // The last ones land.
            yield return new WaitForSeconds(0.6f);
        }

        // Collect Seconds are up: every candy still lying on the stage flies into the player's mouth, one after another,
        // and is eaten there (Feed Leftovers). One in a hand stays there.
        private IEnumerator FeedLeftovers()
        {
            if (!feedLeftovers || head == null) yield break;
            // Twice: a candy still bouncing out of a fountain on the first sweep is caught on the second (play test
            // 2026-11-16: 2 were left behind).
            for (int sweep = 0; sweep < 2; sweep++)
            {
                var left = new List<GameObject>();
                foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    if (t != null && IsCandy(t.name) && (t.position - transform.position).sqrMagnitude < 60f * 60f && !Held(t.gameObject)) left.Add(t.gameObject);
                }
                if (left.Count == 0) yield break;
                Status("YOU WIN!\n<size=50%>Candy rush!</size>");
                foreach (var candy in left)
                {
                    if (candy == null || Held(candy)) continue;
                    StartCoroutine(FlyIntoMouth(candy));
                    yield return new WaitForSeconds(feedEvery);
                }
                // The last ones land.
                yield return new WaitForSeconds(0.6f);
            }
        }

        // Straight at the mouth (it bumps into nothing on the way), then eaten as if it had been put there: its Damage
        // FSM's mouth trigger (Wait for Collision -> FINISHED: the buff, the heal, gone).
        private IEnumerator FlyIntoMouth(GameObject candy)
        {
            if (candy.TryGetComponent<Rigidbody>(out var body))
            {
                if (!body.isKinematic) body.linearVelocity = Vector3.zero;
                body.isKinematic = true;
            }
            foreach (var part in candy.GetComponentsInChildren<Collider>())
            {
                if (!part.isTrigger) part.enabled = false;
            }
            var from = candy.transform.position;
            const float flight = 0.35f;
            for (float t = 0f; t < flight && candy != null && head != null; t += Time.deltaTime)
            {
                float k = t / flight;
                var mouth = head.position + head.forward * 0.08f - head.up * 0.1f;
                candy.transform.position = Vector3.Lerp(from, mouth, k * k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.25f);
                yield return null;
            }
            if (candy == null) yield break;
            foreach (var fsm in candy.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName == "Damage" && fsm.ActiveStateName == "Wait for Collision") fsm.SendEvent("FINISHED");
            }
        }

        private static bool Held(GameObject thing)
        {
            foreach (var grab in thing.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>())
            {
                if (grab.isSelected) return true;
            }
            return false;
        }

        // After a win (user, 2026-11-07): the Green Seed on the slime's platform. Eating it (or Seed Seconds) sets
        // GAMESTAGES' The_Seed, the last bool the PlayGround waits for: GAMESTAGES sinks the PlayGround, clears what it
        // spawned and brings up the rooftop. This stage stands alone from then on (so it isn't cleared from under the
        // player), fades to black, waits for the rooftop, puts the player near the Lid facing it and fades back in.
        private IEnumerator ToTheRooftop()
        {
            if (GameStages.Fsm() == null)
            {
                // No GAMESTAGES (a test scene): back where they came from, as before.
                Debug.LogWarning("[Daruma Stage] No GAMESTAGES: back to where the player came from.", this);
                yield return Leave();
                yield break;
            }
            var seed = SpawnSeed();
            Status("YOU WIN!\n<size=50%>Eat the seed!</size>");
            float autoAt = Time.time + seedSeconds;
            bool given = false;
            while (!GameStages.GetBool(SeedBool))
            {
                if (seed == null && !given)
                {
                    // No seed (none handed over, or gone): the bool is set for them.
                    if (SeedPrefab == null) Debug.LogWarning("[Daruma Stage] No seed prefab: GAMESTAGES The_Seed set directly.", this);
                    GameStages.SetBool(SeedBool, true, this);
                    given = true;
                }
                else if (seed != null && !given && Time.time >= autoAt)
                {
                    // Not eaten in time: eaten for them (its Activate Stuffs: the item, the heal, The_Seed).
                    foreach (var seedFsm in seed.GetComponentsInChildren<PlayMakerFSM>())
                    {
                        if (seedFsm.ActiveStateName != SeedWaitState) continue;
                        seedFsm.SendEvent(SeedEatenEvent);
                        given = true;
                        break;
                    }
                }
                yield return null;
            }

            // GAMESTAGES' Clear Spawned Stuffs only takes what's under Currently Spawned Stuffs: the bridge stays.
            transform.SetParent(null, true);
            var oldRoof = Global("Rooftop_Base");
            Status("");
            // The seed's sound and shrink, then the black (not over a notice: it would hide it).
            yield return new WaitForSeconds(1f);
            while (Paused()) yield return null;
            var fade = HeadsetFade.Find();
            if (fade != null) fade.FadeOut(0.8f);
            yield return new WaitForSeconds(0.9f);

            // In the black until the new rooftop is there (Rooftop_Base changes, about 5 s after the seed), or until
            // GAMESTAGES is on its way straight to the Pumpkin Boss (Boss States: no rooftop comes).
            GameObject roof;
            float waited = 0f;
            bool warned = false;
            bool toBoss = false;
            while (true)
            {
                if (GameStages.ActiveState() == "Game Over")
                {
                    // Died meanwhile: Game Over has the player; this stage just goes (no pull back).
                    Finished = true;
                    Destroy(gameObject);
                    yield break;
                }
                bool down = PlayerDown();
                roof = Global("Rooftop_Base");
                if (!down && roof != null && roof != oldRoof) break;
                if (!down && StraightToBoss())
                {
                    toBoss = true;
                    break;
                }
                if (!down && Paused())
                {
                    // A notice or the menu: shown, not hidden in the black; black again after.
                    if (fade != null) fade.FadeIn(0.3f);
                    while (Paused()) yield return null;
                    if (fade != null && !warned) fade.FadeOut(0.5f);
                }
                else if (!down && !warned && (waited += Time.deltaTime) > roofWaitSeconds)
                {
                    // GAMESTAGES didn't go on (a gear bool missing?): the view back, still waiting here. Never back into
                    // the PlayGround: its pot is gone, nothing is left to do there.
                    Debug.LogWarning("[Daruma Stage] The rooftop hasn't come " + roofWaitSeconds + " s after the seed (GAMESTAGES is in '" +
                                     GameStages.ActiveState() + "'): waiting on the stage.", this);
                    if (fade != null) fade.FadeIn(0.8f);
                    warned = true;
                }
                yield return null;
            }
            // A moment for the rooftop's animator to place its Lid.
            yield return new WaitForSeconds(0.3f);
            // Not while down, flying from a push, or stepping off the platform in the black: Fall Out Of World would
            // pull them back onto this stage after the move. A fall's put-back (or a notice) shows the view: black again.
            var launch = origin != null ? origin.GetComponent<Game.Combat.PlayerLaunch>() : null;
            for (float until = Time.time + 6f; Time.time < until;)
            {
                if (GameStages.ActiveState() == "Game Over")
                {
                    Finished = true;
                    Destroy(gameObject);
                    yield break;
                }
                if (!PlayerDown() && Paused())
                {
                    if (fade != null) fade.FadeIn(0.3f);
                    while (Paused()) yield return null;
                    continue;
                }
                if (PlayerDown() || (launch != null && launch.Flying) || !OverStage())
                {
                    yield return null;
                    continue;
                }
                if (fade == null || fade.Alpha >= 0.99f) break;
                fade.FadeOut(0.5f);
                yield return new WaitForSeconds(0.6f);
            }
            roof = Global("Rooftop_Base");
            var (spot, yaw) = toBoss ? BossSpot() : RooftopSpot(roof);

            ClearCandies();
            Restore();
            MovePlayer(spot, yaw);
            Finished = true;
            Ended?.Invoke(this, true);
            if (Running == this) Running = null;
            if (fade != null) fade.FadeIn(0.8f);
            Destroy(gameObject, 0.2f);
        }

        // The seed on the slime's platform: beside the player, clear of the slime's body, a little over the floor. A child
        // of the stage, so it goes with it. Not on the player: it only notices them after its 1.5 s grow.
        private GameObject SpawnSeed()
        {
            if (SeedPrefab == null) return null;
            var feet = HeadFloor();
            var centre = host != null ? host.transform.position : transform.position;
            var away = feet - centre;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = -transform.forward;
            away.Normalize();
            var side = head != null ? Vector3.ProjectOnPlane(head.right, Vector3.up) : Vector3.zero;
            if (side.sqrMagnitude < 0.0001f) side = Vector3.Cross(away, Vector3.up);
            var off = feet + side.normalized * seedBeside - centre;
            off.y = 0f;
            float clear = (HostBody(out var body) ? Mathf.Max(body.extents.x, body.extents.z) : 0f) + 0.6f;
            if (off.magnitude < clear) off = (off.sqrMagnitude > 0.0001f ? off.normalized : away) * clear;
            var local = transform.InverseTransformPoint(centre + off);
            var middle = transform.InverseTransformPoint(centre);
            local.x = Mathf.Clamp(local.x, middle.x - seedArea, middle.x + seedArea);
            local.z = Mathf.Clamp(local.z, middle.z - seedArea, middle.z + seedArea);
            local.y = seedHeight;
            return Instantiate(SeedPrefab, transform.TransformPoint(local), Quaternion.identity, transform);
        }

        // Lid Stand Off metres from the rooftop's Lid (or its middle), towards the south gate, on its floor, facing it.
        private (Vector3 spot, float yaw) RooftopSpot(GameObject roof)
        {
            var roofAt = roof != null ? roof.transform.position : Vector3.zero;
            var lid = Global("Lid");
            var centre = lid != null && roof != null && lid.transform.IsChildOf(roof.transform) ? lid.transform.position : roofAt;
            var back = roof != null ? -roof.transform.forward : Vector3.back;
            back.y = 0f;
            if (back.sqrMagnitude < 0.0001f) back = Vector3.back;
            var spot = centre + back.normalized * lidStandOff;
            spot.y = roofAt.y + 0.03f;
            if (Physics.Raycast(spot + Vector3.up * 3f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) &&
                Mathf.Abs(hit.point.y - roofAt.y) < 1.5f)
                spot.y = hit.point.y;
            var look = centre - spot;
            look.y = 0f;
            float yaw = look.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(look).eulerAngles.y : 0f;
            return (spot, yaw);
        }

        // GAMESTAGES is on its way straight to the Pumpkin Boss (one of Boss States): no rooftop is coming.
        private bool StraightToBoss()
        {
            if (bossStates == null || bossStates.Length == 0) return false;
            return System.Array.IndexOf(bossStates, GameStages.ActiveState()) >= 0;
        }

        // Boss Stand Off metres behind the spot the Pumpkin Boss comes up at (the scene's -BOSS-, switched off until the
        // fight; the world's middle if there's none), on the floor, facing it.
        private (Vector3 spot, float yaw) BossSpot()
        {
            Transform boss = null;
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t != null && t.name == bossSpotName && t.gameObject.scene.IsValid() && (t.parent == null || t.parent.name != bossSpotName))
                {
                    boss = t;
                    break;
                }
            }
            var centre = boss != null ? boss.position : Vector3.zero;
            var back = boss != null ? -boss.forward : Vector3.back;
            back.y = 0f;
            if (back.sqrMagnitude < 0.0001f) back = Vector3.back;
            var spot = centre + back.normalized * bossStandOff;
            spot.y = centre.y + 0.03f;
            if (Physics.Raycast(spot + Vector3.up * 3f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) &&
                Mathf.Abs(hit.point.y - centre.y) < 1.5f)
                spot.y = hit.point.y;
            var look = centre - spot;
            look.y = 0f;
            float yaw = look.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(look).eulerAngles.y : 0f;
            return (spot, yaw);
        }

        // Time's up (user, 2026-11-07): the end of the run. The slime laughs, then the player dies with no lucky coins
        // (Checkpoints: no revives left), so the Game Over starts a new run; it also clears this stage.
        private IEnumerator LoseGame()
        {
            over = true;
            StopSinging();
            HostColour(lookColour);
            LogEnd("time up");
            Status("TIME'S UP!");
            if (timerText != null) timerText.text = "0";
            // The same laugh as at a fall (user 2026-12-10: "Yes, same laugh"); Laugh Sound only when Fall Laughs is empty.
            if (host != null) host.Kick(0.4f);
            float laughEnds = Time.time + 2.5f;
            yield return Laugh(false);
            while (Time.time < laughEnds) yield return null;
            ArmsPose(SnowmanArms.Pose.Rest);
            // Not while down (the coins after a fall, getting up), paused, flying from a push or mid fall (its fade): then.
            var launch = origin != null ? origin.GetComponent<Game.Combat.PlayerLaunch>() : null;
            var fade = HeadsetFade.Find();
            float fadeWaitUntil = Time.unscaledTime + 6f;
            while (PlayerDown() || Paused() || (launch != null && launch.Flying) ||
                   (fade != null && (fade.IsFading || fade.Alpha > 0.01f) && Time.unscaledTime < fadeWaitUntil))
                yield return null;
            // A gate's bonus stage: no pieces, back to the gate (the run goes on).
            if (BackWhenDone)
            {
                yield return Leave();
                yield break;
            }
            // Finished first: the Game Over clears this stage, and it must not pull the player back.
            Finished = true;
            if (!KillPlayer())
            {
                Debug.LogWarning("[Daruma Stage] No PlayerHealth FSM on the XR Origin: back to where the player came from instead.", this);
                yield return Leave();
                yield break;
            }
            // The PlayGround's creatures stay asleep: the Game Over takes them.
            frozen.Clear();
            Ended?.Invoke(this, false);
        }

        // Dead at once, the way the FIREKILL kill does it (PlayerHealth's global DamageToPlayer: DEAD), with no revive left.
        private bool KillPlayer()
        {
            if (origin == null) return false;
            PlayMakerFSM health = null;
            foreach (var fsm in origin.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != "PlayerHealth") continue;
                health = fsm;
                break;
            }
            if (health == null) return false;
            var launch = origin.GetComponent<Game.Combat.PlayerLaunch>();
            if (launch != null) launch.Stop();
            Game.Saving.Checkpoints.UseAllRevives();
            var hp = health.FsmVariables.FindFsmFloat("PlayerHealth");
            if (hp != null) hp.Value = 0f;
            health.SendEvent("DamageToPlayer");
            return true;
        }

        private void StopSinging()
        {
            voice.Stop();
            Singing = false;
            Looking = false;
            HostColour(restColour);
            if (singEffect != null) singEffect.SetActive(false);
            if (lookLight != null) lookLight.enabled = false;
            ClearBombers();
            // The game is over: arms down.
            ArmsPose(SnowmanArms.Pose.Rest);
        }

        private void ArmsPose(SnowmanArms.Pose next)
        {
            if (arms != null) arms.SetPose(next);
        }

        private IEnumerator Leave()
        {
            var fade = HeadsetFade.Find();
            if (fade != null) fade.FadeOut(0.5f);
            yield return new WaitForSeconds(0.6f);
            ClearCandies();
            Restore();
            MovePlayer(returnSpot, returnYaw);
            if (fade != null) fade.FadeIn(0.8f);
            Finished = true;
            Ended?.Invoke(this, Won);
            if (Running == this) Running = null;
            Destroy(gameObject, 0.2f);
        }

        // ------------------------------------------------------------------ the song

        // Still on the start platform (before the bridge's start).
        private bool OnStart()
        {
            if (head == null || pathStart == null || pathEnd == null) return false;
            return Vector3.Dot(head.position - pathStart.position, pathEnd.position - pathStart.position) <= 0f;
        }

        // How close the player is: 0 at the start of the bridge, 1 at its end.
        private float Progress()
        {
            if (head == null || pathStart == null || pathEnd == null) return 0f;
            var path = pathEnd.position - pathStart.position;
            return Mathf.Clamp01(Vector3.Dot(head.position - pathStart.position, path) / Mathf.Max(0.01f, path.sqrMagnitude));
        }

        // One note of a song: which one, how long until the next (seconds), and the speed it's sung at.
        private struct Note
        {
            public int index;
            public float seconds;
            public float tempo;
        }

        // This time's song (user, 2026-11-06): always under Max Song Seconds, its speed changing at random while it's sung:
        // cut into 2 to 4 stretches, each slow or fast (mostly swapping), now and then a held note before a fast stretch.
        // The nearer the player (P: 0 at the start of the bridge, 1 at the slime), the faster its fast stretches can get,
        // the more stretches and the more held notes; now and then near it, only the song's end, very fast.
        private List<Note> PlanSong(float p)
        {
            int count = Mathf.Max(1, notes.Length > 0 ? notes.Length : 9);
            var plan = new List<Note>(count);
            int first = 0;
            if (p > 0.66f && Random.value < 0.15f) first = Mathf.Max(0, count - 4);
            int length = count - first;
            int stretches = Mathf.Clamp(Random.Range(2, p > 0.5f ? 5 : 4), 1, length);
            // Where each stretch starts (the first at 0), different notes, in order.
            var starts = new List<int> { 0 };
            while (starts.Count < stretches)
            {
                int at = Random.Range(1, length);
                if (!starts.Contains(at)) starts.Add(at);
            }
            starts.Sort();
            float fastTop = Mathf.Lerp(fastTempo.y, Mathf.Max(fastTempo.y, fastNear), p);
            bool fast = Random.value < 0.5f;
            float tempo = 1f;
            float holdChance = Mathf.Lerp(0.15f, 0.45f, p);
            int stretch = -1;
            for (int i = 0; i < length; i++)
            {
                if (stretch + 1 < starts.Count && starts[stretch + 1] == i)
                {
                    stretch++;
                    // Mostly the other kind than the last stretch, so the speed really changes.
                    if (i > 0 && Random.value < 0.75f) fast = !fast;
                    tempo = fast ? Random.Range(fastTempo.x, fastTop) : Random.Range(slowTempo.x, slowTempo.y);
                }
                float d = Beat(first + i, count) / tempo;
                // A fake-out: a held note right before a fast stretch starts.
                bool nextIsNewStretch = stretch + 1 < starts.Count && starts[stretch + 1] == i + 1;
                if (nextIsNewStretch && !fast && Random.value < holdChance) d += Random.Range(0.5f, 1.2f);
                plan.Add(new Note { index = first + i, seconds = d, tempo = tempo });
            }
            // Never longer than Max Song Seconds.
            float total = 0f;
            foreach (var n in plan) total += n.seconds;
            if (total > maxSongSeconds)
            {
                float k = maxSongSeconds / total;
                for (int i = 0; i < plan.Count; i++)
                {
                    var n = plan[i];
                    n.seconds *= k;
                    n.tempo /= k;
                    plan[i] = n;
                }
            }
            return plan;
        }

        private float Beat(int i, int count) => noteSeconds * (i == count - 1 ? 1.6f : 1f);

        // ------------------------------------------------------------------ the player and the world

        private Vector3 HeadFloor()
        {
            if (head == null) return transform.position;
            float y = origin != null ? origin.transform.position.y : 0f;
            return new Vector3(head.position.x, y, head.position.z);
        }

        private float HeadYaw()
        {
            if (head == null) return 0f;
            var f = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            return f.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(f).eulerAngles.y : 0f;
        }

        // The head over Spot, the feet on its floor, facing Yaw.
        private void MovePlayer(Vector3 spot, float yaw)
        {
            if (origin == null) return;
            var body = origin.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            var launch = origin.GetComponent<Game.Combat.PlayerLaunch>();
            if (launch != null) launch.Stop();
            origin.RotateAroundCameraUsingOriginUp(Mathf.DeltaAngle(HeadYaw(), yaw));
            var feet = HeadFloor();
            var to = origin.transform.position + new Vector3(spot.x - feet.x, 0f, spot.z - feet.z);
            to.y = spot.y;
            origin.transform.position = to;
            Physics.SyncTransforms();
            if (body != null) body.enabled = true;
        }

        private Vector3 Local(Transform t) => t == null || origin == null ? Vector3.zero : origin.transform.InverseTransformPoint(t.position);

        // Where a point of the play area (in the rig's own space) is in the world now.
        private Vector3 RigSpot(Vector3 local) => origin != null ? origin.transform.TransformPoint(local) : Vector3.zero;

        // The player is down: health out, the lucky coins under way, or getting back up from a revive (as Player Launch).
        private bool PlayerDown()
        {
            if (playerHealth == null && origin != null)
            {
                foreach (var fsm in origin.GetComponents<PlayMakerFSM>())
                {
                    if (fsm.FsmName == "PlayerHealth") playerHealth = fsm.FsmVariables.FindFsmFloat("PlayerHealth");
                }
            }
            return Game.Saving.Checkpoints.IsDying ||
                   (Game.Combat.PlayerRevive.Instance != null && Game.Combat.PlayerRevive.Instance.IsReviving) ||
                   (playerHealth != null && playerHealth.Value <= 0f);
        }

        private static readonly RaycastHit[] floorHits = new RaycastHit[8];

        // The head is over this stage's floor (a platform or the bridge), not off its edge or mid fall.
        private bool OverStage()
        {
            if (head == null) return true;
            int count = Physics.RaycastNonAlloc(head.position, Vector3.down, floorHits, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (floorHits[i].collider != null && floorHits[i].collider.transform.IsChildOf(transform)) return true;
            }
            return false;
        }

        // The game is stopped: the pause menu, a level-up or other notice, the lucky coins (Pause Menu holds), lost focus.
        private static bool Paused() => Time.timeScale <= 0f || Game.Menus.PauseMenu.IsPaused || Game.Menus.PauseMenu.IsHeld;

        // Down or paused (user, 2026-11-07: a pause is like being knocked down), or only just back from either (Resume
        // Grace, real seconds): moving doesn't count, it holds its fire and there's no win.
        private bool Excused()
        {
            if (PlayerDown() || Paused())
            {
                excusedUntil = Time.unscaledTime + resumeGrace;
                return true;
            }
            return Time.unscaledTime < excusedUntil;
        }

        // A PlayMaker global GameObject's object (null if it's empty or gone).
        private static GameObject Global(string name)
        {
            var global = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject(name);
            return global != null ? global.Value : null;
        }

        // A spawned candy: "Candy_<number>(Clone)", never the shop's Candy Box (review, 2026-11-10: a bought Candy Box
        // lying near the stage was deleted with the candies).
        private static bool IsCandy(string name) =>
            name.StartsWith("Candy_") && name.Length > 6 && char.IsDigit(name[6]) && name.EndsWith("(Clone)");

        // Candies left lying on the stage go with it.
        private void ClearCandies()
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t != null && IsCandy(t.name) && (t.position - transform.position).sqrMagnitude < 60f * 60f) Destroy(t.gameObject);
            }
        }

        // The host's skin: the paint texture in this colour (green sings, red looks), on its renderers only.
        private void HostColour(Color colour)
        {
            if (host == null || !tintHost) return;
            hostLooks ??= host.GetComponentsInChildren<Renderer>(true);
            hostBlock ??= new MaterialPropertyBlock();
            // Its drawn face goes with its colour: it sings, it glares.
            host.Mood = colour == lookColour ? Game.Enemies.SlimeFeeling.Attack : colour == singColour ? Game.Enemies.SlimeFeeling.Laugh : Game.Enemies.SlimeFeeling.Calm;
            foreach (var r in hostLooks)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                r.GetPropertyBlock(hostBlock);
                if (hostPaint != null && !host.Drawn) hostBlock.SetTexture(BaseMapId, hostPaint);
                hostBlock.SetColor(BaseColorId, colour);
                r.SetPropertyBlock(hostBlock);
            }
        }

        private static Transform Find(XROrigin rig, string name)
        {
            if (rig == null) return null;
            foreach (var t in rig.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        // The PlayGround's creatures, spawners and music pause while the player is away.
        private void Freeze(bool on)
        {
            if (on)
            {
                frozen.Clear();
                var seen = new HashSet<GameObject>();
                // Only what the stages spawned (CurrentlySpawnedStuffs): never the scene's own managers.
                var holder = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
                var spawned = holder != null && holder.Value != null ? holder.Value.transform : null;
                if (spawned == null) return;
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                {
                    if (mb == null || mb.transform.IsChildOf(transform) || !mb.transform.IsChildOf(spawned)) continue;
                    if (!(mb is RainbowSlime || mb is SlimeBomber || mb is SpiderBrain || mb is FatPumpkin || mb is PlayGround.GhostTree ||
                          mb is PlayGround.GhostBush || mb is PlayGround.LaughingPumpkin || mb is Audio.PlaylistPlayer)) continue;
                    if (seen.Add(mb.gameObject) && mb.gameObject.activeSelf)
                    {
                        mb.gameObject.SetActive(false);
                        frozen.Add(mb.gameObject);
                    }
                }
                return;
            }
            foreach (var go in frozen) if (go != null) go.SetActive(true);
            frozen.Clear();
        }

        private void Teleporting(bool on)
        {
            if (origin == null) return;
            if (!on)
            {
                teleport = origin.GetComponentInChildren<TeleportationProvider>(true);
                var ray = Find(origin, "Teleport Interactor");
                teleportRay = ray != null ? ray.gameObject : null;
                teleportWas = teleport != null && teleport.enabled;
                rayWas = teleportRay != null && teleportRay.activeSelf;
                if (teleport != null) teleport.enabled = false;
                if (teleportRay != null) teleportRay.SetActive(false);
                return;
            }
            if (teleport != null) teleport.enabled = teleportWas;
            if (teleportRay != null) teleportRay.SetActive(rayWas);
            teleport = null;
            teleportRay = null;
        }

        private void Fog(bool on)
        {
            if (on)
            {
                fogStartWas = RenderSettings.fogStartDistance;
                fogEndWas = RenderSettings.fogEndDistance;
                RenderSettings.fogStartDistance = fog.x;
                RenderSettings.fogEndDistance = fog.y;
                fogSet = true;
                if (ambient.a > 0f && !ambientSet)
                {
                    ambientModeWas = RenderSettings.ambientMode;
                    ambientWas = RenderSettings.ambientLight;
                    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                    RenderSettings.ambientLight = ambient;
                    ambientSet = true;
                }
                return;
            }
            if (ambientSet)
            {
                RenderSettings.ambientMode = ambientModeWas;
                RenderSettings.ambientLight = ambientWas;
                ambientSet = false;
            }
            if (!fogSet) return;
            RenderSettings.fogStartDistance = fogStartWas;
            RenderSettings.fogEndDistance = fogEndWas;
            fogSet = false;
        }

        private void Restore()
        {
            timing = false;
            Game.Runner.WorldEdgeHold.Release(this);   // (it closes once the player is back inside)
            FallOutOfWorld.Fell -= OnFell;
            if (startSpot != null && FallOutOfWorld.ReturnSpot.HasValue && (FallOutOfWorld.ReturnSpot.Value - fallSpot).sqrMagnitude < 0.01f)
                FallOutOfWorld.ReturnSpot = null;
            Fog(false);
            Teleporting(true);
            Freeze(false);
            ClearBombers();
            // The player's own stats back (switched off now; it goes with the stage).
            if (TryGetComponent(out Game.Leveling.SpecialStageStats stats)) stats.enabled = false;
        }

        private void LogEnd(string how)
        {
            StageLog.Count("falls", Falls);
            StageLog.Count("half-way restarts", HalfwayRestarts);
            StageLog.Count("tracking lost", tracking != null ? tracking.Times : 0);
            StageLog.Count("pieces", Won && BackWhenDone ? WinPieces : 0);
            StageLog.Note("left", TimeLeft.ToString("0.0") + " s");
            StageLog.End(how);
        }

        private void ClearBombers()
        {
            foreach (var b in sent) if (b != null) Destroy(b.gameObject);
            sent.Clear();
        }

        private void Status(string text)
        {
            if (statusText != null) statusText.text = text;
        }

        private void PlayAt(AudioClip clip, Vector3 at, float volume)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, at, volume);
        }
    }
}
