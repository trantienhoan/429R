using System.Collections;
using System.Collections.Generic;
using Game.Bonus;
using Game.Combat;
using Game.Leveling;
using Game.VFX;
using TMPro;
using UnityEngine;

namespace Game.Gates
{
    /// <summary>
    /// Gate 2, the Boxing Gate (user 2026-12-07: "bowling gate arena will be removed and we will modify the boss area into
    /// a boxing ring, where Player have to defend themself in the ring with Pumpkin Man keep coming, beat all the 5 Pumpkin
    /// Man and the Pumpkin Super Man will come, beat the Pumpkin Super Man will drop a piece of the seed ... easy = 4
    /// pieces, hard = 6 pieces, expert = 9 pieces. After get them pieces of a seed, the rooftop will come, pieces of the
    /// seed will join and summon the tree, like in the main game"). On the Boxing_Gate stage (the Boss Area with a ring on
    /// it), made by GAMESTAGES Path 2 ON at the origin:
    /// - the card (after any other notice), then the chest in front of the player; opening it floats up three of the man's
    ///   heads: EASY (4 pieces), HARD (6), EXPERT (9); the one punched is the pick (none in time: EASY);
    /// - 5 Pumpkin Men, one at a time, each out after one knockdown (his pumpkins burst away), a few candies each; they get
    ///   harder one after another, up to the pick's level (user's pick "Men get harder 1 to 5": Men By Pick);
    /// - then the Pumpkin Super Man: the pick's level at its hardest, bigger, heavier (takes half the knocks), tankier
    ///   (more hits to knock down), his punches hurt twice as much and push the player back; out after 3 knockdowns;
    /// - his knock-out drops the pieces round the player (the seed pieces' own prefabs: each one taken is a Yellow Seed
    ///   and its gear flag); all taken (or after Piece Wait Seconds, taken for the player), Gate Exit takes them to the
    ///   rooftop, and the seal there shows exactly that many pieces joining into the Seed (Seeds Into Soil: Gate Pieces).
    /// The player boxes in the Red (Boxing) gloves (user, 2026-12-07: "In gate 2, Player will always recieve the Red
    /// Gloves to fight"): lent as the card goes (Gloves.Lend; both hands show them for a moment), the player's own pair
    /// back once the pieces are taken (Gloves.Give Back); a player who had none keeps the Red pair (user, 2026-12-07). The
    /// save keeps their own pair meanwhile, and a Game Over's new run takes the lent pair off with everything else.
    /// The men's punches take HEALTH here (user: "Health, you can die"): the PlayerHealth FSM's events, as every enemy's.
    /// A man the revive's purple hole eats before he's out comes again. Everything it makes goes under
    /// CurrentlySpawnedStuffs (a Game Over clears it). Built by Tools > 429 Game > Gates > Set Up Boxing Gate.
    /// </summary>
    [DisallowMultipleComponent]
    public class BoxingGate : MonoBehaviour
    {
        /// <summary>Where the gate is (for tests).</summary>
        public enum Step { Card, Chest, Pick, Men, SuperMan, Pieces, Bridge, Exit }

        [Header("The ring")]
        [Tooltip("The ring's middle on the mat (none: this object).")]
        [SerializeField] private Transform ringMiddle;
        [Tooltip("Half the mat inside the ropes (metres): the men come and the pieces land inside it.")]
        [Min(1f)] [SerializeField] private float ringHalf = 2.6f;
        [Tooltip("The ring's own parts: hidden when the rooftop comes (the player waits in the black meanwhile).")]
        [SerializeField] private GameObject ring;

        [Header("The start")]
        [SerializeField] private string cardTitle = "BOXING GATE";
        [TextArea(2, 4)] [SerializeField] private string cardLine = "Knock out 5 Pumpkin Men.\nThen the Pumpkin Super Man.";
        [Tooltip("What comes first (the nesting round's chest, Treasure_Chest_PUMPKIN_EXTRA): opening it brings the pick.")]
        [SerializeField] private GameObject chest;
        [Tooltip("Metres in front of the player it lands.")]
        [Min(0.5f)] [SerializeField] private float chestAhead = 1.4f;
        [Tooltip("Not opened this long (seconds): it opens by itself.")]
        [Min(5f)] [SerializeField] private float chestWaitSeconds = 45f;
        [Tooltip("The pumpkin man (Pumpkin_Man).")]
        [SerializeField] private PumpkinBoxer boxer;
        [SerializeField] private GameObject puffEffect;
        [Min(0f)] [SerializeField] private float puffSize = 1f;
        [SerializeField] private AudioClip riseSound;

        [Header("The Red gloves")]
        [Tooltip("The pair the player fights in, by its Glove Kinds Id (Boxing: the red ones). Lent as the card goes (both " +
                 "hands show it for a moment); the player's own pair comes back once the pieces are taken (with none, " +
                 "they keep it). The " +
                 "save keeps their own meanwhile. Empty: they fight in their own.")]
        [SerializeField] private string fightGloves = "Boxing";
        [Tooltip("Under the card when the player gets them (not when they wear them already). Empty: nothing.")]
        [SerializeField] private string glovesLine = "Red gloves on for the fight!";

        [Header("The snowman bridge (user 2026-12-10)")]
        [Tooltip("After the Super Man's pieces: the Daruma game with a snowman (Prefabs/Bonus/Snowman_Bridge; Tools > 429 " +
                 "Game > Gates > Set Up Snowman Bridge). A win gives Bridge Pieces more seed pieces, a time-up none; either " +
                 "way the player comes back to the ring and Gate Exit takes them on. Empty: straight out, as before.")]
        [SerializeField] private Game.Bonus.DarumaStage snowmanBridge;
        [SerializeField] private Vector3 bridgeAt = new(0f, 0f, 400f);
        [Min(0)] [SerializeField] private int bridgePieces = 3;
        [Min(0f)] [SerializeField] private float bridgeDelay = 1.5f;

        [Header("The pick (punch one of his heads)")]
        [SerializeField] private string[] levelNames = { "EASY", "HARD", "EXPERT" };
        [Tooltip("The seed pieces the Super Man drops at each level.")]
        [SerializeField] private int[] pieces = { 4, 6, 9 };
        [Min(5f)] [SerializeField] private float pickWaitSeconds = 60f;
        [Min(0.4f)] [SerializeField] private float pickDistance = 0.75f;
        [Min(0.2f)] [SerializeField] private float pickSpread = 0.5f;
        [SerializeField] private float pickBelowEyes = 0.32f;
        [Min(0.2f)] [SerializeField] private float pickSize = 0.8f;

        [Header("The men")]
        [Min(1)] [SerializeField] private int men = 5;
        [Tooltip("Each pick's men in order (EASY, HARD, EXPERT): his level (E easy, H hard, D devil) and round (1-3: " +
                 "how quick and tricky), e.g. \"E1 E1 E2 E2 E3\". Fewer than Men: the last one again.")]
        [SerializeField] private string[] menByPick = { "E1 E1 E2 E2 E3", "E2 E3 H1 H2 H3", "E3 H2 H3 D2 D3" };
        [Tooltip("Metres from the player's eyes a man comes (towards the ring's middle).")]
        [Min(0.8f)] [SerializeField] private float comeAt = 1.6f;
        [Tooltip("The first bell rings when the player puts the guard up or punches the first man, or after this long.")]
        [Min(0f)] [SerializeField] private float firstBellAfter = 8f;
        [Tooltip("Seconds between a man out and the next one coming.")]
        [Min(0f)] [SerializeField] private float nextManSeconds = 2.5f;
        [Tooltip("Candies that pop out of a man knocked out, and the EXP he gives.")]
        [Min(0)] [SerializeField] private int manCandies = 6;
        [Min(0)] [SerializeField] private int manExp = 5;

        [Header("The Pumpkin Super Man")]
        [Tooltip("Times a man's size (sized to the player first): his head's middle is over the player's eyes.")]
        [Min(1f)] [SerializeField] private float superSize = 1.15f;
        [Tooltip("The share of every knock he takes (0.5: he's moved half as far, heavy).")]
        [Range(0.1f, 1f)] [SerializeField] private float superKnockShare = 0.5f;
        [Tooltip("Times his level's daze to knock him down (more head hits each time), on top of the pick's (Pumpkin Boxer's " +
                 "Daze By Pick: Easy 1, Hard 1.4, Expert 1.8).")]
        [Min(1f)] [SerializeField] private float superDaze = 1.5f;
        [Tooltip("How much of what the pick adds he gets (1 = all; if he drags on, try 0.5).")]
        [Range(0f, 1f)] [SerializeField] private float superPickShare = 1f;
        [Tooltip("Times his level's glove guard health (more blocked punches to break a glove's guard).")]
        [Min(1f)] [SerializeField] private float superGuard = 1.3f;
        [Min(1)] [SerializeField] private int superKnockdowns = 3;
        [Tooltip("His punches hurt this many times a man's.")]
        [Min(1f)] [SerializeField] private float superHits = 2f;
        [Tooltip("His landed punch throws the player back this far (metres; a haymaker 1.5 times), and this high.")]
        [Min(0f)] [SerializeField] private float superPush = 1.2f;
        [Min(0f)] [SerializeField] private float superPushUp = 0.3f;
        [Tooltip("His gloves' glow.")]
        [ColorUsage(false)] [SerializeField] private Color superGlow = new(0.7f, 0.12f, 1f, 1f);
        [Min(0)] [SerializeField] private int superCandies = 42;
        [Min(0)] [SerializeField] private int superExp = 30;
        [Tooltip("As he comes (none: the man's rise sound).")]
        [SerializeField] private AudioClip superSound;

        [Header("His punches on the player (PlayerHealth: Damage 6-9, DamageHeavy 40-50, before Toughness)")]
        [SerializeField] private string jabEvent = "Damage";
        [Min(0f)] [SerializeField] private float jabShare = 1f;
        [Tooltip("Hooks, uppercuts, swings.")]
        [SerializeField] private string punchEvent = "Damage";
        [Min(0f)] [SerializeField] private float punchShare = 1.5f;
        [Tooltip("A power punch (a hook or a swing its level loads up: Pumpkin Boxer's Power Chance) hurts this many times " +
                 "a normal one (user 2026-12-10: \"strong punch like a swing or hook\").")]
        [Min(1f)] [SerializeField] private float powerHits = 1.5f;
        [SerializeField] private string haymakerEvent = "DamageHeavy";
        [Min(0f)] [SerializeField] private float haymakerShare = 0.5f;

        [Header("The seed pieces")]
        [Tooltip("The pieces he drops, in turn (Seed_Bracer, Seed_Chest, Seed_Head, Seed_Shield): one taken = a Yellow " +
                 "Seed and its gear flag.")]
        [SerializeField] private GameObject[] piecePrefabs = System.Array.Empty<GameObject>();
        [Tooltip("Metres round the player's eyes (flat) they float, and over the floor.")]
        [Min(0.4f)] [SerializeField] private float pieceRing = 0.9f;
        [Min(0.3f)] [SerializeField] private float pieceHeight = 1.0f;
        [Tooltip("Not all taken this long (seconds): the rest are taken for the player.")]
        [Min(5f)] [SerializeField] private float pieceWaitSeconds = 40f;

        [Header("Bell, music, board, candies")]
        [SerializeField] private AudioClip bellSound;
        [SerializeField] private AudioClip endBellSound;
        [Range(0f, 1f)] [SerializeField] private float bellVolume = 1f;
        [Tooltip("One at random, looped while the men come.")]
        [SerializeField] private AudioClip[] music = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.6f;
        [SerializeField] private TMP_FontAsset font;
        [Min(0.001f)] [SerializeField] private float boardScale = 0.1f;
        [Tooltip("Metres over a man's head's middle (at his scale 1).")]
        [SerializeField] private float boardAbove = 0.5f;
        [SerializeField] private GameObject[] candies = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject winFireworks;
        [Min(0.05f)] [SerializeField] private float fireworkScale = 1f;

        private static readonly Color Gold = new(1f, 0.82f, 0.25f, 1f);
        private static readonly Color Pale = new(1f, 1f, 1f, 1f);
        private static readonly Color[] LevelColours = { new(0.55f, 1f, 0.42f, 1f), new(1f, 0.62f, 0.15f, 1f), new(1f, 0.24f, 0.2f, 1f) };
        private static readonly PumpkinBoxer.Face[] LevelFaces = { PumpkinBoxer.Face.Taunt, PumpkinBoxer.Face.Fight, PumpkinBoxer.Face.Crazy };
        private const string PieceWaitState = "Rotate and Wait";
        // A piece's FSM past waiting: taken (Activate Stuffs, Destroy Self) or gone untaken (after its own 300 s).
        private static readonly string[] PieceGoneStates = { "Activate Stuffs", "Destroy Self", "not get picked" };
        private const string PieceTakeEvent = "next";
        private const float OtherMusicLength = 30f;

        private struct ManSpec
        {
            public PumpkinBoxer.Level level;
            public int round;
        }

        private Transform head;
        private GameObject madeChest;
        // The chest after it opened: puffed away as the first man comes (it stands where he does).
        private GameObject openedChest;
        private bool chestOpened;
        private Vector3 chestAt;
        private BoxerPick pick;
        private PumpkinBoxer man;
        private bool knockedOut;
        private Vector3 lastHead;
        private TextMeshPro board;
        private string boardText;
        // The man's name and meters over him, as last made (see Fight Words).
        private string fightWords, fightMeters;
        private Vector3 boardAt;
        private AudioSource song;
        private float nextHush;
        private readonly List<AudioSource> hushed = new();
        private readonly List<GameObject> piecesOut = new();
        private HutongGames.PlayMaker.FsmFloat playerHealth;

        /// <summary>The gate running now.</summary>
        public static BoxingGate Running { get; private set; }

        /// <summary>Where it is now.</summary>
        public Step Now { get; private set; } = Step.Card;

        /// <summary>The level picked (0 EASY, 1 HARD, 2 EXPERT; -1 before the pick) and the pieces it pays.</summary>
        public int Picked { get; private set; } = -1;
        public int PiecesToWin => Picked >= 0 && pieces.Length > 0 ? pieces[Mathf.Min(Picked, pieces.Length - 1)] : 0;

        /// <summary>The man fighting now (null between men), his number (1-5; the Super Man is Men + 1).</summary>
        public PumpkinBoxer Man => man;
        public int ManNumber { get; private set; }
        public bool IsSuperMan { get; private set; }

        /// <summary>Men knocked out so far (the Super Man too), the men's punches that landed on the player, the pieces
        /// out and taken (for tests).</summary>
        public int KnockedOutMen { get; private set; }
        public int HitsTaken { get; private set; }
        public int PiecesOut => piecesOut.Count;
        public int PiecesTaken { get; private set; }

        /// <summary>The chest made (for tests: open it), and the pick's heads (for tests: punch one).</summary>
        public GameObject Chest => madeChest;
        public BoxerPick Pick => pick;

        // A new run (a Game Over, a win) forgets pieces a gate gave but the seal never used.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ForgetPiecesOnNewRun()
        {
            Saving.Checkpoints.RunStarted -= ForgetPieces;
            Saving.Checkpoints.RunStarted += ForgetPieces;
        }

        private static void ForgetPieces() => HutongGames.PlayMaker.Actions.SeedsIntoSoil.GatePieces = 0;

        private void Awake()
        {
            Running = this;
            Menus.PauseMenu.PauseChanged += HideWhilePaused;
        }

        private void Start() => StartCoroutine(Run());

        private void OnDestroy()
        {
            Menus.PauseMenu.PauseChanged -= HideWhilePaused;
            if (Running == this) Running = null;
            // Gone before step 7: the player's own gloves back, or none (not won, so not kept; after a Game Over nothing
            // comes back: its new run has taken the lent pair off already).
            Gloves.GiveBack(this, false);
            if (song != null) song.Stop();
            Unhush();
            // Gone before it was over (a Game Over): its things go with it.
            if (man != null) Destroy(man.gameObject);
            if (madeChest != null) Destroy(madeChest);
            if (openedChest != null) Destroy(openedChest);
            if (board != null) Destroy(board.gameObject);
            if (Now < Step.Exit)
                foreach (var p in piecesOut)
                    if (p != null) Destroy(p);
        }

        // ---------------------------------------------------------------- the gate

        private IEnumerator Run()
        {
            // 1. The card, after the stage's other notices (GAMESTAGES' BONUS ZONE! comes 1.5 s in); it says so when the
            // Red gloves are new on the player's hands.
            Now = Step.Card;
            yield return new WaitForSeconds(2.2f);
            while (NoticeUp()) yield return null;
            var red = Gloves.Find(fightGloves);
            if (red == null && !string.IsNullOrEmpty(fightGloves))
                Debug.LogWarning($"[Boxing] No gloves '{fightGloves}' in Glove Kinds: the player fights in their own.", this);
            bool newGloves = red != null && Gloves.Worn != red;
            var notice = Menus.TutorialNotice.Find();
            if (notice != null && !string.IsNullOrEmpty(cardTitle))
            {
                string line = newGloves && !string.IsNullOrEmpty(glovesLine) ? cardLine + "\n" + glovesLine : cardLine;
                notice.Show(new[] { new Menus.TutorialNotice.Page(cardTitle, line, null) });
                yield return null;
                while (NoticeUp()) yield return null;
            }
            // As the card goes, the Red gloves go on for the fight (both hands show them for a moment); the player's own
            // pair waits until step 7.
            if (red != null) Gloves.Lend(red, this);

            // 2. The chest, in front of the player.
            Now = Step.Chest;
            yield return OpenChest();

            // 3. The pick: three heads, the one punched is the level (and the pieces).
            Now = Step.Pick;
            MakeBoard();
            yield return PickLevel();
            Debug.Log($"[Boxing] Picked {levelNames[Picked]}: {PiecesToWin} pieces.", this);

            // 4. The men, one at a time, harder each.
            Now = Step.Men;
            var specs = Specs(Picked);
            for (int i = 0; i < men; i++)
            {
                ManNumber = i + 1;
                yield return Fight(specs[Mathf.Min(i, specs.Count - 1)], false, i == 0);
                yield return new WaitForSeconds(nextManSeconds);
            }

            // 5. The Pumpkin Super Man: the pick's level at its hardest.
            Now = Step.SuperMan;
            ManNumber = men + 1;
            IsSuperMan = true;
            var top = new ManSpec { level = (PumpkinBoxer.Level)Mathf.Clamp(Picked, 0, 2), round = 3 };
            yield return Fight(top, true, false);
            IsSuperMan = false;
            StartCoroutine(FadeMusic(2f));

            // 6. His pieces round the player: taken (or taken for them in time).
            Now = Step.Pieces;
            yield return DropPieces();

            // 7. The snowman bridge (user 2026-12-10): the Daruma game with a snowman host; a win, Bridge Pieces more.
            // The player's own gloves back first (shown on the hands for a moment; one who had none keeps the Red pair).
            Gloves.GiveBack(this);
            if (board != null) Destroy(board.gameObject);
            board = null;
            // The shorter Adventure: the bridge for more pieces, the tree with what's won, or home (Gate End).
            var next = Game.Adventure.GateEnd.Answer.Extra;
            bool asks = Game.Adventure.GateEnd.Asks;
            if (asks)
            {
                next = Game.Adventure.GateEnd.Answer.None;
                yield return Game.Adventure.GateEnd.Ask(snowmanBridge != null ? 2 : 0, Game.Adventure.GateEnd.Pieces(PiecesToWin), a => next = a);
                if (next == Game.Adventure.GateEnd.Answer.None) yield break;
            }
            if (snowmanBridge != null && next == Game.Adventure.GateEnd.Answer.Extra)
            {
                Now = Step.Bridge;
                var bridge = Game.PlayGround.SpecialStage3Trigger.StartStage(snowmanBridge, bridgeAt, null, bridgeDelay);
                if (bridge != null)
                {
                    bridge.BackWhenDone = true;
                    bridge.WinPieces = bridgePieces;
                    bridge.PieceLook = piecePrefabs.Length > 0 ? piecePrefabs[0] : null;
                    bridge.PieceEffect = puffEffect;
                    bridge.PieceSound = riseSound;
                    Debug.Log($"[Boxing] The snowman bridge: +{bridgePieces} pieces for a win.", this);
                    while (bridge != null && !bridge.Finished) yield return null;
                    yield return new WaitForSeconds(1.2f);
                }
                if (asks)
                {
                    next = Game.Adventure.GateEnd.Answer.None;
                    yield return Game.Adventure.GateEnd.Ask(0, Game.Adventure.GateEnd.Pieces(PiecesToWin), a => next = a);
                    if (next == Game.Adventure.GateEnd.Answer.None) yield break;
                }
            }
            if (next == Game.Adventure.GateEnd.Answer.Home)
            {
                Now = Step.Exit;
                Debug.Log($"[Boxing] Won and home: {PiecesToWin} pieces left, {KnockedOutMen} men out, {HitsTaken} punches landed on the player.", this);
                Game.Adventure.GateEnd.GoHome(0.5f);
                yield break;
            }

            // 8. Out: the seal will show these pieces (and the bridge's), and Gate Exit takes the player to the rooftop.
            Now = Step.Exit;
            HutongGames.PlayMaker.Actions.SeedsIntoSoil.GatePieces = PiecesToWin;
            StartCoroutine(HideRingWhenTheRoofComes());
            GateExit.Begin(gameObject, null, Floor(Eyes() != null ? Eyes().position : transform.position), "[Boxing]");
            // (No seed to eat here: the pieces were it. The gate paths wait for The_Seed with the gear flags.)
            GameStages.SetBool("The_Seed", true, this);
            Debug.Log($"[Boxing] Won: {PiecesToWin} pieces, {KnockedOutMen} men out, {HitsTaken} punches landed on the player.", this);
        }

        // The chest drops in front of the player (inside the ring); opened by a touch or punch (its seed spot tells us), or
        // by itself after Chest Wait Seconds.
        private IEnumerator OpenChest()
        {
            chestOpened = false;
            var at = InRing(Ahead(chestAhead), 0.6f);
            if (chest == null)
            {
                ChestOpened(at);
                yield break;
            }
            madeChest = Instantiate(chest, at, Quaternion.identity, SpawnedStuff());
            var seed = FindChild(madeChest.transform, "Seed_Pos");
            if (seed != null)
            {
                foreach (var fsm in seed.GetComponents<PlayMakerFSM>()) fsm.enabled = false;
                seed.gameObject.AddComponent<WhackChestSeed>().Opened = ChestOpened;
            }
            for (float waited = 0f; !chestOpened; waited += Time.deltaTime)
            {
                if (madeChest == null && !chestOpened) ChestOpened(at);
                else if (waited > chestWaitSeconds && !Paused())
                {
                    Puff(madeChest.transform.position + Vector3.up * 0.4f, puffSize * 2f);
                    ChestOpened(madeChest.transform.position);
                    Destroy(madeChest);
                }
                yield return null;
            }
            openedChest = madeChest;
            madeChest = null;
            yield return new WaitForSeconds(0.3f);
        }

        private void ChestOpened(Vector3 at)
        {
            if (chestOpened) return;
            chestOpened = true;
            chestAt = at;
        }

        private IEnumerator PickLevel()
        {
            Picked = 0;
            if (boxer == null || boxer.HeadPumpkin == null || Eyes() == null) yield break;
            pick = gameObject.AddComponent<BoxerPick>();
            pick.SetUp(boxer, font, boardScale, puffEffect, puffSize, riseSound, pickDistance, pickSpread, pickBelowEyes,
                pickSize, FloorY());
            var choices = new BoxerPick.Choice[Mathf.Min(levelNames.Length, 3)];
            for (int i = 0; i < choices.Length; i++)
            {
                int count = pieces.Length > 0 ? pieces[Mathf.Min(i, pieces.Length - 1)] : 0;
                choices[i] = new BoxerPick.Choice
                {
                    name = levelNames[i],
                    line = count + " PIECES",
                    colour = LevelColours[i],
                    face = LevelFaces[i],
                };
            }
            yield return pick.Run(choices, chestAt, pickWaitSeconds, ShowBoard);
            Picked = Mathf.Clamp(pick.Picked, 0, choices.Length - 1);
        }

        // Each man of the pick, in order (Men By Pick: "E1 E1 E2 E2 E3").
        private List<ManSpec> Specs(int picked)
        {
            var list = new List<ManSpec>();
            string line = menByPick.Length > 0 ? menByPick[Mathf.Clamp(picked, 0, menByPick.Length - 1)] : "";
            foreach (var word in line.Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var spec = new ManSpec { level = PumpkinBoxer.Level.Easy, round = 1 };
                char c = char.ToUpperInvariant(word[0]);
                spec.level = c == 'D' || c == 'X' ? PumpkinBoxer.Level.Devil : c == 'H' ? PumpkinBoxer.Level.Hard : PumpkinBoxer.Level.Easy;
                if (word.Length > 1 && int.TryParse(word.Substring(1), out int r)) spec.round = Mathf.Clamp(r, 1, 3);
                list.Add(spec);
            }
            if (list.Count == 0) list.Add(new ManSpec { level = (PumpkinBoxer.Level)Mathf.Clamp(picked, 0, 2), round = 1 });
            return list;
        }

        // One man (or the Super Man): he comes (the first one where the picked head flies), the bell, the fight until he's
        // out; one the purple hole ate before that comes again.
        private IEnumerator Fight(ManSpec spec, bool super, bool first)
        {
            while (true)
            {
                knockedOut = false;
                var spot = InRing(ManSpot(), 0.7f);
                if (first && pick != null)
                {
                    if (openedChest != null)
                    {
                        Puff(openedChest.transform.position + Vector3.up * 0.4f, puffSize * 2f);
                        Destroy(openedChest);
                        openedChest = null;
                    }
                    yield return pick.FlyPickedTo(spot);
                    Destroy(pick);
                    pick = null;
                }
                var eyes = Eyes();
                var facing = eyes != null ? Flat(eyes.position - spot) : -Flat(transform.forward);
                man = Instantiate(boxer, spot, Quaternion.identity, SpawnedStuff());
                man.name = super ? "Pumpkin Super Man" : "Pumpkin Man " + ManNumber;
                man.Difficulty = spec.level;
                man.KnockdownsToBeat = super ? superKnockdowns : 1;
                // Tougher by the pick, whatever his own level (the first men of HARD are easy ones).
                var picked = (PumpkinBoxer.Level)Mathf.Clamp(Picked, 0, 2);
                man.DazeTimes = super ? man.DazeTimesFor(picked, superPickShare) * superDaze : man.DazeTimesFor(picked);
                fightMeters = null;
                if (super)
                {
                    man.SizeTimes = superSize;
                    man.KnockShare = superKnockShare;
                    man.GuardTimes = superGuard;
                    man.GlowColour = superGlow;
                }
                man.PunchEnded += OnPunchEnded;
                man.KnockedDown += OnKnockedDown;
                man.KnockedOut += OnKnockedOut;
                Puff(spot + Vector3.up * 0.6f, puffSize * (super ? 3f : 2f));
                Play(super && superSound != null ? superSound : riseSound, spot, 1f);
                man.Begin(spot, facing);
                // His name over him while he builds (not the last man's KO! or the pick's level).
                ShowBoard(Title(), super ? superGlow : LevelColours[(int)spec.level]);
                while (man != null && !man.Ready) yield return null;
                if (man == null) continue;
                man.Round = spec.round;

                if (first)
                {
                    // Fists up (or a punch, or the wait) rings the first bell. (A shield left up from before doesn't count.)
                    GuardShield.Clear();
                    ShowBoard("FISTS UP!", Gold);
                    for (float waited = 0f; waited < firstBellAfter && man != null; waited += Time.deltaTime)
                    {
                        if (GuardShield.Up || man.Touched > 0) break;
                        yield return null;
                    }
                    if (man == null) continue;
                }
                else ShowBoard(Title(), super ? superGlow : LevelColours[(int)spec.level]);
                Play(bellSound, man.HeadPoint, bellVolume);
                if (song == null || !song.isPlaying) StartMusic();
                man.Fit(false, true);
                man.Fighting = true;

                // The fight: he stops while the player is down (dying, the coins, getting up), and goes on after.
                while (man != null && !knockedOut)
                {
                    bool down = PlayerDown();
                    if (man.Fighting == down && !man.IsDown && !man.Beaten) man.Fighting = !down;
                    if (song != null && Time.unscaledTime >= nextHush) Hush();
                    if (man.Beaten) ShowBoard(super ? "SUPER KO!" : "KO!", Gold);
                    else if (man.IsDown) ShowBoard("DOWN! " + man.Knockdowns + "/" + man.KnockdownsToBeat, Gold);
                    else ShowBoard(FightWords(), super ? superGlow : LevelColours[(int)spec.level]);
                    yield return null;
                }
                if (!knockedOut)
                {
                    Debug.Log($"[Boxing] {(super ? "The Super Man" : "Man " + ManNumber)} went before he was out: he comes again.", this);
                    yield return new WaitForSeconds(1f);
                    continue;
                }
                break;
            }

            // Out: the bell, KO, candies and EXP; he's gone.
            KnockedOutMen++;
            Play(endBellSound, lastHead, bellVolume);
            ShowBoard(super ? "SUPER KO!" : "KO!", Gold);
            int count = super ? superCandies : manCandies;
            if (count > 0 && candies.Length > 0)
            {
                CandyFountain.Play(lastHead, count, candies, Mathf.Min(3.5f, count * 0.08f), new Vector2(2f, 3.2f), new Vector2(0.5f, 1.4f));
                PlayerBuffs.Give(Buff.CandyHelmet, super ? 20f : 8f);
            }
            int exp = super ? superExp : manExp;
            if (exp > 0) PlayerLevel.AddExp(exp);
            if (super) StartCoroutine(Fireworks(Floor(lastHead), Eyes() != null ? Flat(lastHead - Eyes().position) : transform.forward));
            if (man != null) Destroy(man.gameObject, 0.5f);
            man = null;
        }

        private void OnKnockedDown(int knockdowns)
        {
            if (man == null) return;
            lastHead = man.HeadPoint;
        }

        private void OnKnockedOut()
        {
            if (man != null) lastHead = man.HeadPoint;
            knockedOut = true;
        }

        // His punch landed on the player: it hurts (health, as every enemy's hit), the Super Man's twice and throws them.
        private void OnPunchEnded(PumpkinBoxer.Move move, PumpkinBoxer.Outcome outcome)
        {
            if (outcome != PumpkinBoxer.Outcome.Hit || man == null || PlayerDown()) return;
            string healthEvent;
            float share;
            switch (move)
            {
                case PumpkinBoxer.Move.Jab:
                    healthEvent = jabEvent;
                    share = jabShare;
                    break;
                case PumpkinBoxer.Move.Haymaker:
                    healthEvent = haymakerEvent;
                    share = haymakerShare;
                    break;
                default:
                    healthEvent = punchEvent;
                    share = punchShare;
                    break;
            }
            if (IsSuperMan) share *= superHits;
            if (man.LastPower) share *= powerHits;
            if (string.IsNullOrEmpty(healthEvent) || share <= 0f) return;
            HitsTaken++;
            PlayerDamageShare.Next(share);
            Weapons.Blast.SendToPlayer(healthEvent);
            if (IsSuperMan && superPush > 0f)
            {
                bool big = move == PumpkinBoxer.Move.Haymaker;
                PlayerLaunch.Launch(man.HeadPoint, superPushUp, superPush * (big ? 1.5f : 1f), big, true, 0.5f, man.gameObject);
            }
        }

        // ---------------------------------------------------------------- the pieces

        // The Super Man's pieces pop out round the player (in front, towards where he fell), floating to be taken.
        private IEnumerator DropPieces()
        {
            int count = PiecesToWin;
            piecesOut.Clear();
            PiecesTaken = 0;
            if (count <= 0 || piecePrefabs.Length == 0) yield break;
            var eyes = Eyes();
            var centre = eyes != null ? Floor(eyes.position) : RingMiddle();
            var ahead = Flat(lastHead - centre);
            if (ahead.sqrMagnitude < 0.01f) ahead = eyes != null ? Flat(eyes.forward) : transform.forward;
            ahead = ahead.sqrMagnitude > 0.0001f ? ahead.normalized : Vector3.forward;
            float arc = Mathf.Min(220f, 35f * (count - 1));
            for (int i = 0; i < count; i++)
            {
                var prefab = piecePrefabs[i % piecePrefabs.Length];
                if (prefab == null) continue;
                float angle = count == 1 ? 0f : Mathf.Lerp(-arc * 0.5f, arc * 0.5f, i / (float)(count - 1));
                var flat = InRing(centre + Quaternion.AngleAxis(angle, Vector3.up) * ahead * pieceRing, 0.3f);
                var at = new Vector3(flat.x, FloorY() + pieceHeight, flat.z);
                var made = Instantiate(prefab, at, Quaternion.identity, SpawnedStuff());
                // (A death meanwhile: the revive's purple hole leaves them.)
                if (made.GetComponent<Rooms.KeepFromPurpleHole>() == null) made.AddComponent<Rooms.KeepFromPurpleHole>();
                piecesOut.Add(made);
                Puff(at, puffSize * 0.8f);
                Play(riseSound, at, 0.5f);
                yield return new WaitForSeconds(0.15f);
            }
            ShowPiecesBoard();
            for (float waited = 0f; Waiting() > 0; waited += Time.deltaTime)
            {
                ShowPiecesBoard();
                if (waited > pieceWaitSeconds && !Paused() && !PlayerDown())
                {
                    TakeTheRest();
                    yield return new WaitForSeconds(0.5f);
                    break;
                }
                yield return null;
            }
            PiecesTaken = count;
            yield return new WaitForSeconds(1f);
        }

        private void ShowPiecesBoard()
        {
            int left = Waiting();
            PiecesTaken = Mathf.Max(PiecesTaken, piecesOut.Count - left);
            boardAt = Above(Eyes() != null ? Floor(Eyes().position) + Flat(Eyes().forward).normalized * 1.3f : RingMiddle(), 1.9f);
            ShowBoard("TAKE THE PIECES\n" + PiecesTaken + " / " + piecesOut.Count, Gold);
        }

        // The pieces still waiting to be taken: there, and their FSM (the one with Rotate and Wait) not yet past it (it
        // grows in first: "tween scale"; play test 2026-12-07: counting only Rotate and Wait ended the wait at once).
        private int Waiting()
        {
            int n = 0;
            foreach (var p in piecesOut)
            {
                if (p == null) continue;
                foreach (var fsm in p.GetComponentsInChildren<PlayMakerFSM>())
                {
                    if (fsm.Fsm == null || fsm.Fsm.GetState(PieceWaitState) == null) continue;
                    if (System.Array.IndexOf(PieceGoneStates, fsm.ActiveStateName) < 0) n++;
                    break;
                }
            }
            return n;
        }

        private void TakeTheRest()
        {
            int given = 0;
            foreach (var p in piecesOut)
            {
                if (p == null) continue;
                foreach (var fsm in p.GetComponentsInChildren<PlayMakerFSM>())
                {
                    if (fsm.ActiveStateName != PieceWaitState) continue;
                    fsm.SendEvent(PieceTakeEvent);
                    given++;
                    break;
                }
            }
            Debug.Log($"[Boxing] {given} pieces not taken in {pieceWaitSeconds} s: taken for the player.", this);
        }

        // The new rooftop is up (the player waits in the black, held by Gate Exit): the ring goes (it stands where the
        // roof is) and the arena's fall edges stop (they'd kill what's on the roof).
        private IEnumerator HideRingWhenTheRoofComes()
        {
            var oldRoof = GateExit.Global("Rooftop_Base");
            while (true)
            {
                var roof = GateExit.Global("Rooftop_Base");
                if (roof != null && roof != oldRoof) break;
                yield return null;
            }
            foreach (var edge in GetComponentsInChildren<Locomotion.FallEdge>(true)) edge.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = false;
            if (ring != null) ring.SetActive(false);
        }

        // ---------------------------------------------------------------- the board

        private string Title()
        {
            if (IsSuperMan) return "SUPER MAN";
            int level = man != null ? (int)man.Difficulty : 0;
            return "MAN " + ManNumber + "/" + men + "  " + (level == 2 ? "EXPERT" : level == 1 ? "HARD" : "EASY");
        }

        // His name, his stamina and how near he is to going down (Pumpkin Boxer's Meters); the Super Man's knockdowns.
        // Made again only when the meters change.
        private string FightWords()
        {
            string now = man.Meters(IsSuperMan ? superGlow : LevelColours[Mathf.Clamp((int)man.Difficulty, 0, 2)], man.Knockdowns, man.KnockdownsToBeat);
            if (ReferenceEquals(now, fightMeters)) return fightWords;
            fightMeters = now;
            return fightWords = Title() + now;
        }

        private void MakeBoard()
        {
            if (board != null) return;
            var go = new GameObject("Boxing Board");
            go.transform.SetParent(SpawnedStuff(), true);
            board = go.AddComponent<TextMeshPro>();
            if (font != null) board.font = font;
            board.fontSize = 6f;
            board.alignment = TextAlignmentOptions.Center;
            board.outlineWidth = 0.2f;
            board.outlineColor = new Color32(30, 10, 40, 255);
            board.rectTransform.sizeDelta = new Vector2(14f, 4f);
            board.text = "";
            go.transform.localScale = Vector3.one * boardScale;
        }

        private void ShowBoard(string text, Color colour)
        {
            if (board == null) return;
            if (text != boardText)
            {
                boardText = text;
                board.text = text;
            }
            board.color = colour;
        }

        private void LateUpdate()
        {
            if (pick != null) boardAt = pick.BoardAt;
            if (board == null) return;
            var t = board.transform;
            t.position = man != null ? man.Above(boardAbove) : boardAt;
            var eyes = Eyes();
            if (eyes != null && (t.position - eyes.position).sqrMagnitude > 0.0001f)
                t.rotation = Quaternion.LookRotation(t.position - eyes.position, Vector3.up);
            if (man != null) boardAt = t.position;
        }

        // The pause menu opens in front of the player's face, where the man and the heads are: hidden meanwhile.
        private void HideWhilePaused()
        {
            bool hide = Menus.PauseMenu.IsPaused;
            if (man != null)
                foreach (var r in man.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hide;
            if (pick != null) pick.Hide(hide);
        }

        // ---------------------------------------------------------------- music

        private void StartMusic()
        {
            var songs = new List<AudioClip>();
            foreach (var clip in music) if (clip != null) songs.Add(clip);
            if (songs.Count == 0) return;
            if (song == null)
            {
                song = gameObject.AddComponent<AudioSource>();
                song.playOnAwake = false;
                song.spatialBlend = 0f;
                song.priority = 16;
            }
            song.clip = songs[Random.Range(0, songs.Count)];
            song.loop = true;
            song.volume = musicVolume;
            Hush();
            song.Play();
        }

        private IEnumerator FadeMusic(float fade)
        {
            if (song != null && song.isPlaying)
            {
                float from = song.volume;
                for (float t = 0f; t < fade && song != null; t += Time.unscaledDeltaTime)
                {
                    song.volume = from * (1f - t / fade);
                    yield return null;
                }
                if (song != null) song.Stop();
            }
            Unhush();
        }

        // Other music playing (a radio) is muted meanwhile, not paused (its FSM would take it for finished).
        private void Hush()
        {
            nextHush = Time.unscaledTime + 1f;
            // (The radios and the fights at once, by name; whatever else is long and playing below.)
            Game.Audio.PlaylistPlayer.GameSong(this);
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (source == null || source == song || source.mute || !source.isPlaying || source.clip == null ||
                    source.clip.length < OtherMusicLength) continue;
                source.mute = true;
                hushed.Add(source);
            }
        }

        private void Unhush()
        {
            Game.Audio.PlaylistPlayer.GameSongOver(this);
            foreach (var source in hushed) if (source != null) source.mute = false;
            hushed.Clear();
        }

        // ---------------------------------------------------------------- helpers

        private IEnumerator Fireworks(Vector3 at, Vector3 away)
        {
            if (winFireworks == null) yield break;
            away = Flat(away).sqrMagnitude > 0.01f ? Flat(away).normalized : Vector3.forward;
            var side = Vector3.Cross(Vector3.up, away);
            Firework(at + away * 3f + side * 2.2f);
            Firework(at + away * 3f - side * 2.2f);
            yield return new WaitForSeconds(1.4f);
            Firework(at + away * 4f);
        }

        private void Firework(Vector3 at)
        {
            var show = Instantiate(winFireworks, at, Quaternion.identity, SpawnedStuff());
            show.transform.localScale = Vector3.one * fireworkScale;
            Destroy(show, 5f);
        }

        // Where a man comes: Come At metres from the player's eyes, towards the ring's middle (from near the middle: the
        // way they look).
        private Vector3 ManSpot()
        {
            var eyes = Eyes();
            if (eyes == null) return RingMiddle();
            var from = Floor(eyes.position);
            var way = RingMiddle() - from;
            if (way.magnitude < 0.8f) way = Flat(eyes.forward);
            if (way.sqrMagnitude < 0.0001f) way = transform.forward;
            return from + way.normalized * comeAt;
        }

        // A floor point this far in front of the player's eyes.
        private Vector3 Ahead(float metres)
        {
            var eyes = Eyes();
            if (eyes == null) return RingMiddle();
            var f = Flat(eyes.forward);
            if (f.sqrMagnitude < 0.0001f) f = transform.forward;
            return Floor(eyes.position) + f.normalized * metres;
        }

        // Kept inside the ring's mat (this far in from the ropes).
        private Vector3 InRing(Vector3 p, float margin)
        {
            var c = RingMiddle();
            float half = Mathf.Max(0.2f, ringHalf - margin);
            var local = Quaternion.Inverse(RingRotation()) * (p - c);
            local.x = Mathf.Clamp(local.x, -half, half);
            local.z = Mathf.Clamp(local.z, -half, half);
            var back = c + RingRotation() * local;
            return new Vector3(back.x, FloorY(), back.z);
        }

        private Vector3 RingMiddle() => ringMiddle != null ? ringMiddle.position : transform.position;

        private Quaternion RingRotation() => Quaternion.Euler(0f, (ringMiddle != null ? ringMiddle : transform).eulerAngles.y, 0f);

        private float FloorY() => RingMiddle().y;

        private Vector3 Floor(Vector3 p) => new(p.x, FloorY(), p.z);

        private Vector3 Above(Vector3 floor, float metres) => floor + Vector3.up * metres;

        private Transform Eyes()
        {
            if (head == null || !head.gameObject.activeInHierarchy)
                head = Camera.main != null ? Camera.main.transform : null;
            return head;
        }

        private static bool NoticeUp()
        {
            var notice = Menus.TutorialNotice.Find();
            return notice != null && notice.IsShowing;
        }

        private static bool Paused() => GateExit.Paused();

        // The player is down: health out, the lucky coins under way, or getting back up from a revive.
        private bool PlayerDown()
        {
            if (playerHealth == null)
            {
                var origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
                if (origin != null)
                    foreach (var fsm in origin.GetComponents<PlayMakerFSM>())
                        if (fsm.FsmName == "PlayerHealth") playerHealth = fsm.FsmVariables.FindFsmFloat("PlayerHealth");
            }
            return Saving.Checkpoints.IsDying ||
                   (PlayerRevive.Instance != null && PlayerRevive.Instance.IsReviving) ||
                   (playerHealth != null && playerHealth.Value <= 0f);
        }

        private void Puff(Vector3 at, float size)
        {
            if (puffEffect != null && size > 0f) EffectPool.Play(puffEffect, at, size);
        }

        private static void Play(AudioClip clip, Vector3 at, float volume)
        {
            if (clip != null && volume > 0f) AudioSource.PlayClipAtPoint(clip, at, volume);
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        private static Transform FindChild(Transform root, string childName)
        {
            if (root.name == childName) return root;
            foreach (Transform child in root)
            {
                var found = FindChild(child, childName);
                if (found != null) return found;
            }
            return null;
        }

        // Things made go under the global CurrentlySpawnedStuffs, so GAMESTAGES' clean-ups (and a Game Over) remove them.
        private Transform SpawnedStuff()
        {
            var stuff = GateExit.Global("CurrentlySpawnedStuffs");
            return stuff != null ? stuff.transform : transform;
        }
    }
}
