using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Inventory;
using Game.Leveling;
using Game.VFX;
using TMPro;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// Pumpkin Sparring (user 2026-12-05, the PLAN's booth pick), the bonus after the Living room: the Play Bonus Round
    /// action makes it at the bonus stage when the player earned it (every enemy killed before taking the Yellow Seed).
    /// - The chest (the nesting round's, Treasure_Chest_PUMPKIN_EXTRA) comes; touching or punching it open brings three
    ///   of the man's heads floating up in front of the player: EASY, HARD and EXPERT (user, 2026-12-05: "Punch one to
    ///   fight that level; harder pays more candies"). The one punched flies off and becomes the pumpkin man (Pumpkin
    ///   Boxer) at that level: its pumpkins drop in where the chest was and stack up, its gloves fly in.
    /// - "FISTS UP!" over its head: the first bell rings when the player puts the guard up (both fists in front of the
    ///   face) or punches it, or after Start After.
    /// - Rounds (3 x 28 s, 3 s rests; each round it's quicker and trickier): the board over its head shows the round, the
    ///   time, the candies, its STAMINA (a bar for each punch it has left; white while it's winded) and its KO meter (fills
    ///   to the next knockdown); ticks in the last seconds; a bell at each start and end. The song (the jigsaw's 90 s songs) ends with the last bell.
    /// - After the last bell: the board shows HITS and KNOCKDOWNS, the man bows and pops away, the candies won pour out
    ///   where its head was and the Candy Helmet feeds them to the player; then the round is over (Finished).
    /// Its landed punches take candies and health (user 2026-12-15; never the last of it: no dying in here). Inside it the
    /// player plays with level-0 stats (Play
    /// Bonus Round adds Special Stage Stats).
    /// </summary>
    [DisallowMultipleComponent]
    public partial class SparringRound : MonoBehaviour, IBonusGame
    {
        [Header("Stage")]
        [Tooltip("What comes first (the nesting round's chest, Treasure_Chest_PUMPKIN_EXTRA): opening it brings the man.")]
        [SerializeField] private GameObject chest;
        [Tooltip("The pumpkin man (Pumpkin_Man).")]
        [SerializeField] private PumpkinBoxer boxer;
        [Tooltip("The man comes where the chest was, at least this far from the player (metres).")]
        [Min(0.5f)] [SerializeField] private float comeAt = 1.6f;
        [SerializeField] private GameObject puffEffect;
        [Min(0f)] [SerializeField] private float puffSize = 1f;
        [SerializeField] private AudioClip riseSound;

        [Header("Level (picked before the fight)")]
        [Tooltip("Three of the man's heads float up in front of the player: EASY, HARD and EXPERT; the one punched is his " +
                 "level (harder pays more candies). Nothing punched this long (seconds): EASY.")]
        [Min(5f)] [SerializeField] private float pickWaitSeconds = 60f;
        [Tooltip("How far in front of the player's eyes the middle one floats, and how far apart they are (metres).")]
        [Min(0.4f)] [SerializeField] private float pickDistance = 0.75f;
        [Min(0.2f)] [SerializeField] private float pickSpread = 0.5f;
        [Tooltip("How far under the player's eyes they float (metres), and how big they are (times his head).")]
        [SerializeField] private float pickBelowEyes = 0.32f;
        [Min(0.2f)] [SerializeField] private float pickSize = 0.8f;

        [Header("Rounds")]
        [Min(1)] [SerializeField] private int rounds = 3;
        [Min(5f)] [SerializeField] private float roundSeconds = 28f;
        [Min(0f)] [SerializeField] private float restSeconds = 3f;
        [Tooltip("The first bell rings when the player puts the guard up or punches the man, or after this long (seconds).")]
        [Min(0f)] [SerializeField] private float startAfter = 8f;
        [Tooltip("Ticks over a round's last seconds.")]
        [Min(0f)] [SerializeField] private float warnSeconds = 5f;
        [SerializeField] private AudioClip bellSound;
        [SerializeField] private AudioClip endBellSound;
        [Range(0f, 1f)] [SerializeField] private float bellVolume = 1f;
        [SerializeField] private AudioClip tickSound;
        [Range(0f, 1f)] [SerializeField] private float tickVolume = 0.6f;

        [Header("A real K.O. (user pick S2, 2026-12-15)")]
        [Tooltip("This many knockdowns in one round = K.O.!: the bout ends at once (no more rounds) with K.O. Candies more. " +
                 "0: only the clock ends it.")]
        [Min(0)] [SerializeField] private int koKnockdowns = 3;
        [Tooltip("Candies more for a K.O., times the level's candy times (Easy 1, Hard 2, Expert 3).")]
        [Min(0)] [SerializeField] private int koCandies = 5;
        [Tooltip("The K.O. bell: the end bell this many times, quickly (ding ding ding).")]
        [Min(1)] [SerializeField] private int koBells = 3;
        [Tooltip("A sound with the K.O. (e.g. a cheer). Empty: the bells only.")]
        [SerializeField] private AudioClip koSound;
        [Range(0f, 1f)] [SerializeField] private float koVolume = 1f;
        [Tooltip("How much of what the picked level adds to his daze counts here (Pumpkin Boxer's Daze By Pick: Easy 1, Hard " +
                 "1.4, Expert 1.8; Free Play too). 1 = all; less if a K.O. in one round is out of reach.")]
        [Range(0f, 1f)] [SerializeField] private float pickShare = 1f;

        [Header("His punches hurt (user 2026-12-15: \"the expert snowman ... I can't feel no damage he did\")")]
        [Tooltip("His landed punches take health as well as candies, as the Boxing Gate's do (the PlayerHealth FSM's " +
                 "Damage 6-9 / DamageHeavy 40-50 times the share below, before Toughness). Off: candies only, the old way.")]
        [SerializeField] private bool punchesHurt = true;
        [SerializeField] private string jabEvent = "Damage";
        [Min(0f)] [SerializeField] private float jabShare = 1f;
        [Tooltip("Hooks, uppercuts, swings.")]
        [SerializeField] private string punchEvent = "Damage";
        [Min(0f)] [SerializeField] private float punchShare = 1.5f;
        [Tooltip("A power punch hurts this many times a normal one.")]
        [Min(1f)] [SerializeField] private float powerHits = 1.5f;
        [SerializeField] private string haymakerEvent = "DamageHeavy";
        [Min(0f)] [SerializeField] private float haymakerShare = 0.5f;
        [Tooltip("The shares times this by his level: x Easy, y Hard, z Expert.")]
        [SerializeField] private Vector3 levelHurt = new(1f, 1.25f, 1.5f);
        [Tooltip("The most Damage (x) and DamageHeavy (y) take before Toughness: his punches never take the player below " +
                 "Keep Health (a bonus round: no dying in here).")]
        [SerializeField] private Vector2 mostDamage = new(9f, 50f);
        [Min(1f)] [SerializeField] private float keepHealth = 1f;

        [Header("The Christmas ring (user pick S1, 2026-12-15)")]
        [Tooltip("Posts and ropes with fairy lights round the fight, made where the man stacks up (between him and the " +
                 "player, turned to them). Filled at Christmas only (a theme row: Christmas Setup 26 Sparring Ring); empty: " +
                 "no ring. No colliders, but since 2026-12-17 its ropes hold the man and the player in (Sparring Ring Keep In, " +
                 "added as it's made).")]
        [SerializeField] private GameObject christmasRing;
        [Min(0.05f)] [SerializeField] private float ringGrowSeconds = 0.5f;

        [Header("Music")]
        [Tooltip("One at random, started where it ends with the last bell (the jigsaw's 90 s songs).")]
        [SerializeField] private AudioClip[] music = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.6f;

        [Header("Board (over the man's head)")]
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("The size of its words (the board, the level names): 0.1 = about 5 cm letters.")]
        [Min(0.001f)] [SerializeField] private float boardScale = 0.1f;
        [Tooltip("Metres over its head's middle (at its scale 1).")]
        [SerializeField] private float boardAbove = 0.5f;

        [Header("Payout")]
        [Tooltip("The candies that pour out (as the other bonus rounds').")]
        [SerializeField] private GameObject[] candies = System.Array.Empty<GameObject>();
        [Min(0.1f)] [SerializeField] private float payoutSeconds = 3.5f;
        [Tooltip("The longest wait for the candies to be eaten (seconds).")]
        [Min(1f)] [SerializeField] private float candyWaitSeconds = 20f;
        [Tooltip("Seconds the end board stays after the candies.")]
        [Min(0f)] [SerializeField] private float boardSeconds = 3f;
        [SerializeField] private GameObject winFireworks;
        [Min(0.05f)] [SerializeField] private float fireworkScale = 1f;

        private static readonly Color Gold = new(1f, 0.82f, 0.25f, 1f);
        private static readonly Color Pale = new(1f, 1f, 1f, 1f);
        private static readonly Color Red = new(1f, 0.35f, 0.25f, 1f);
        private const float CandyReach = 15f;
        // The level pick: EASY, HARD, EXPERT (Level.Devil; the user's word, 2026-12-07), their colours and the faces their
        // heads wear (cheeky, fighting, crazy).
        private static readonly string[] LevelNames = { "EASY", "HARD", "EXPERT" };
        private static readonly Color[] LevelColours = { new(0.55f, 1f, 0.42f, 1f), new(1f, 0.62f, 0.15f, 1f), new(1f, 0.24f, 0.2f, 1f) };
        private static readonly PumpkinBoxer.Face[] LevelFaces = { PumpkinBoxer.Face.Taunt, PumpkinBoxer.Face.Fight, PumpkinBoxer.Face.Crazy };

        // Music this long or longer that's playing when the song starts (a radio) is muted meanwhile (as Whack does).
        private const float OtherMusicLength = 30f;

        private GameObject madeChest;
        private PumpkinBoxer man;
        private bool chestOpened;
        private Vector3 chestAt;
        private TextMeshPro board;
        private string boardText;
        private Transform head;
        private AudioSource song;
        private float nextHush;
        private readonly List<AudioSource> hushed = new();
        private int lastTick = -1;
        // The level pick's heads (while they're up).
        private BoxerPick pick;
        private Vector3 boardAt;

        /// <summary>The round running now.</summary>
        public static SparringRound Running { get; private set; }

        /// <summary>The man's level, picked before the fight (Easy until then).</summary>
        public PumpkinBoxer.Level Level { get; private set; }

        /// <summary>The level heads are up, waiting for a punch.</summary>
        public bool Picking => pick != null && pick.Picking;

        /// <summary>A level head's collider (0 EASY, 1 HARD, 2 EXPERT) while they're up: for tests.</summary>
        public Collider PickCollider(int level) => pick != null ? pick.PickCollider(level) : null;

        /// <summary>The round is over and its candies are eaten: Play Bonus Round goes on.</summary>
        public bool Finished { get; private set; }

        /// <summary>The pumpkin man (null before the chest opens and after he's gone).</summary>
        public PumpkinBoxer Man => man;

        /// <summary>The round now (0 before the first bell), and the seconds left in it.</summary>
        public int RoundNow { get; private set; }
        public float TimeLeft { get; private set; }

        /// <summary>Between the bells.</summary>
        public bool Fighting => man != null && man.Fighting;

        /// <summary>The candies paid out at the end (0 before the end).</summary>
        public int Payout { get; private set; }

        /// <summary>
        /// A K.O. ended a bout (user pick S2, 2026-12-15), raised once per K.O. as the board shows "K.O.!" (for the Steam
        /// achievements). The round: its Level, RoundNow (the round of the K.O.) and DownsThisRound.
        /// </summary>
        public static event System.Action<SparringRound> KnockOut;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetKnockOut() => KnockOut = null;

        /// <summary>Ended by a K.O. (Knockdowns in one round), and the knockdowns in the round now.</summary>
        public bool KnockedOut { get; private set; }
        public int DownsThisRound { get; private set; }

        /// <summary>The knockdowns of all the rounds, and how many of them are a K.O. too (the room's own bonus on Expert:
        /// Hunt And War's Boxing, 2026-12-28; 0: only those in one round).</summary>
        public int DownsInAll { get; private set; }
        public int DownsToStop => man != null && man.Terms != null ? man.Terms.DownsToStop(Level) : 0;
        /// <summary>The K.O. came by those of all the rounds, not by those in one.</summary>
        public bool StoppedOnTotal { get; private set; }

        private bool RoundLost => koKnockdowns > 0 && DownsThisRound >= koKnockdowns;
        private bool BoutLost => DownsToStop > 0 && DownsInAll >= DownsToStop;

        // The candies his hits pay so far: the board's, the end board's and the fountain's are this one number. (The room's
        // own bonus may pay less than one for each: Boxing's Fewer Candies.)
        private int Earned => man == null ? 0 : man.Terms != null ? man.Terms.Pays(man.Candies) : man.Candies;

        private GameObject madeRing;

        /// <summary>
        /// A bout on its own terms (Free Play): no chest, no candies paid, no health taken, no K.O. event for the achievements;
        /// the board counts hits.
        /// </summary>
        public class Bout
        {
            /// <summary>0: no end.</summary>
            public int rounds = 1;
            public float seconds = 28f;
            public float rest = 10f;
            /// <summary>Null: picked by punching one of the three heads.</summary>
            public PumpkinBoxer.Level? level;
            public PumpkinBoxer.Temper mood;
            /// <summary>0: only the clock ends it.</summary>
            public int koKnockdowns = 3;
            /// <summary>The boxing club's own fight instead of rounds (Sparring Round.Club).</summary>
            public ClubTerms club;
        }

        /// <summary>The next Sparring Round made takes these terms (set it, make the round, set it back to null).</summary>
        public static Bout Custom;

        private Bout bout;
        private int hits, downs;

        /// <summary>Hits on his head and knockdowns so far (kept after he's gone).</summary>
        public int Hits => man != null ? hits = man.HeadHits : hits;
        public int Downs => man != null ? downs = man.Knockdowns : downs;
        /// <summary>Seconds left in the round as the K.O. came.</summary>
        public float LeftAtKnockOut { get; private set; }
        /// <summary>The last bell or the K.O. is over (he bows and leaves after it).</summary>
        public bool FightOver { get; private set; }

        private void Awake()
        {
            Running = this;
            bout = Custom;
            Custom = null;
            if (bout != null)
            {
                chest = null;
                rounds = bout.rounds > 0 ? bout.rounds : 9999;
                roundSeconds = bout.seconds;
                restSeconds = bout.rest;
                koKnockdowns = bout.koKnockdowns;
                koCandies = 0;
                punchesHurt = false;
                christmasRing = null;
            }
            Menus.PauseMenu.PauseChanged += HideWhilePaused;
        }

        private void Start() => StartCoroutine(Run());

        private void OnDestroy()
        {
            Menus.PauseMenu.PauseChanged -= HideWhilePaused;
            if (Running == this) Running = null;
            if (song != null) song.Stop();
            Unhush();
            // Gone before it was over (e.g. a game over): its things go with it.
            if (man != null) Destroy(man.gameObject);
            if (madeChest != null) Destroy(madeChest);
            if (board != null)
            {
                Destroy(board.fontMaterial);   // (its outline made it a material of its own)
                Destroy(board.gameObject);
            }
            if (madeRing != null) Destroy(madeRing);
            // (The level heads go with their Boxer Pick, on this object.)
        }

        // The pause menu opens right in front of the player's face, where the man and the level heads are: they're hidden
        // while it's up (never switched off: that would stop his coroutines).
        private void HideWhilePaused()
        {
            bool hide = Menus.PauseMenu.IsPaused;
            if (man != null)
                foreach (var r in man.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hide;
            if (pick != null) pick.Hide(hide);
        }

        /// <summary>The chest broke open here (see WhackChestSeed).</summary>
        public void ChestOpened(Vector3 at)
        {
            if (chestOpened) return;
            chestOpened = true;
            chestAt = at;
        }

        private IEnumerator Run()
        {
            if (bout?.club != null)
            {
                yield return RunClub(bout.club);
                yield break;
            }
            // 1. The chest.
            if (chest != null)
            {
                madeChest = Instantiate(chest, transform.position, Quaternion.identity, SpawnedStuff());
                PrepareChest(madeChest);
            }
            else ChestOpened(transform.position);
            while (!chestOpened) yield return null;
            madeChest = null;
            yield return new WaitForSeconds(0.3f);
            if (boxer == null)
            {
                Finished = true;
                yield break;
            }

            // 2. His level: three of his heads float up, the player punches one.
            MakeBoard();
            if (bout != null && bout.level.HasValue) Level = bout.level.Value;
            else yield return PickLevel();

            // 3. The man stacks himself up where the chest was (away from the player if they stand on it), facing them:
            // the head punched flies over there and bursts into him.
            var spot = new Vector3(chestAt.x, transform.position.y, chestAt.z);
            var eyes = Head();
            if (eyes != null)
            {
                var from = new Vector3(eyes.position.x, spot.y, eyes.position.z);
                var way = spot - from;
                if (way.sqrMagnitude < 0.01f) way = Flat(eyes.forward);
                if (way.sqrMagnitude < 0.01f) way = Vector3.forward;
                if (way.magnitude < comeAt) spot = from + way.normalized * comeAt;
            }
            if (pick != null)
            {
                // (Listened to till now: the picked head still takes a quick second punch as it wobbles.)
                yield return pick.FlyPickedTo(spot);
                Destroy(pick);
                pick = null;
            }
            var facing = eyes != null ? Flat(eyes.position - spot) : -Flat(transform.forward);
            man = Instantiate(boxer, spot, Quaternion.identity, SpawnedStuff());
            man.Difficulty = Level;
            man.DazeTimes = man.DazeTimesFor(Level, pickShare);
            if (bout != null) man.Mood = bout.mood;
            // (The room's own bonus only, never Free Play, the club or the player's drawn boxer: Hunt And War's Boxing.)
            else if (Adventure.HuntSettings.BoxOn)
            {
                man.Terms = Adventure.HuntSettings.I.box;
                man.DazeTimes *= man.Terms.Times(Level);
            }
            var trial = StageTrials.I.sparring;
            man.Teach = trial;
            StageLog.Begin(this, "Pumpkin Sparring", Level.ToString());
            Puff(spot + Vector3.up * 0.6f, puffSize * 2f);
            Play(riseSound, spot, 1f);
            man.Begin(spot, facing);
            man.KnockedDown += OnKnockedDown;
            man.PunchEnded += OnPunchEnded;
            MakeRing(spot, eyes, facing);
            while (man != null && !man.Ready) yield return null;
            if (man == null)
            {
                Finished = true;
                yield break;
            }

            // 4. Fists up (or a punch, or the wait) rings the first bell. (A shield left up from the room's fight doesn't
            // count: the guard pose makes a new one.)
            GuardShield.Clear();
            // (With Stage Trials > Glove Touch he holds a glove out meanwhile: a touch, or a punch, rings it at once; fists up
            // rings it once he has held it out Glove Touch Seconds.)
            man.OfferGlove = trial.gloveTouch;
            ShowBoard((trial.gloveTouch ? "TOUCH GLOVES!\nTHEN " : "") + "FISTS UP!" + Bar(), Gold);
            for (float waited = 0f; waited < startAfter; waited += Time.deltaTime)
            {
                if (man == null || man.Touched > 0 || (GuardShield.Up && (!man.OfferGlove || waited >= trial.gloveTouchSeconds))) break;
                if (man.TouchedOffer())
                {
                    StageLog.Count("glove touch");
                    man.OfferGlove = false;
                    yield return new WaitForSeconds(0.35f);
                    break;
                }
                yield return null;
            }
            if (man != null) man.OfferGlove = false;

            // 5. The rounds.
            for (int r = 1; r <= rounds; r++)
            {
                RoundNow = r;
                DownsThisRound = 0;
                man.Round = r;
                Play(bellSound, man.HeadPoint, bellVolume);
                if (r == 1) StartMusic();
                // (Grown to the player standing up, if they were bent over when he was built; never smaller.)
                man.Fit(false, true);
                man.Fighting = true;
                lastTick = -1;
                for (TimeLeft = roundSeconds; TimeLeft > 0f; TimeLeft -= Time.deltaTime)
                {
                    // K.O.! (user pick S2): enough knockdowns this round end the bout now, and so do enough in all.
                    if (RoundLost || BoutLost)
                    {
                        KnockedOut = true;
                        break;
                    }
                    Tick();
                    if (song != null && Time.unscaledTime >= nextHush) Hush();
                    ShowBoard("ROUND " + r + "  " + Clock(TimeLeft) + "\n" + Tally + Bar(), TimeLeft <= warnSeconds ? Red : Pale);
                    yield return null;
                }
                // (The last of them came right on the bell: it counts, not at the next round's start.)
                if (BoutLost) KnockedOut = true;
                StoppedOnTotal = KnockedOut && !RoundLost;
                if (KnockedOut) LeftAtKnockOut = Mathf.Max(0f, TimeLeft);
                TimeLeft = 0f;
                man.Fighting = false;
                if (KnockedOut)
                {
                    if (bout == null) KnockOut?.Invoke(this);
                    StartCoroutine(KoBells(man.HeadPoint));
                    ShowBoard("K.O.!" + Bar(), Gold);
                    yield return new WaitForSeconds(1.5f);
                    break;
                }
                Play(r < rounds ? bellSound : endBellSound, man.HeadPoint, bellVolume);
                if (r == rounds) break;
                for (float rest = restSeconds; rest > 0f; rest -= Time.deltaTime)
                {
                    if (song != null && Time.unscaledTime >= nextHush) Hush();
                    ShowBoard("REST " + Clock(rest) + "\n" + Tally + Bar(), Pale);
                    yield return null;
                }
            }

            // 6. The end: the board, a bow, and he pops away.
            StartCoroutine(FadeMusic(1.5f));
            hits = man.HeadHits;
            downs = man.Knockdowns;
            Payout = bout != null ? 0 : Earned + (KnockedOut ? koCandies * man.CandyTimes : 0);
            StageLog.Count("candies earned", Payout);
            if (trial.consolation && bout == null) Payout = Mathf.Max(Payout, trial.consolationCandies);
            StageLog.Count("head hits", man.HeadHits);
            StageLog.Count("counters", man.Counters);
            StageLog.Count("parries", man.Parries);
            StageLog.Count("counters after a parry", man.ParryCounters);
            StageLog.Count("knockdowns", man.Knockdowns);
            StageLog.Count("candies", Payout);
            StageLog.End(KnockedOut ? (StoppedOnTotal ? DownsInAll + " knockdowns, KO in round " : "KO in round ") + RoundNow : "all rounds");
            ShowBoard((KnockedOut ? "K.O. IN ROUND " + RoundNow + "!\n" : "") +
                      "HITS " + man.HeadHits + "  KNOCKDOWNS " + man.Knockdowns + (bout != null ? "" : "\nCANDY " + Payout), Gold);
            FightOver = true;
            yield return new WaitForSeconds(1.2f);
            // (Wait for a knockdown to finish: he bows standing.)
            for (float t = 0f; t < 4f && man.IsDown; t += Time.deltaTime) yield return null;
            var spout = man.HeadPoint;
            var where = man.transform.position;
            var away = man.transform.forward;
            yield return man.Leave();

            // 7. The candies won pour out where his head was, and the helmet feeds them to the player.
            if (Payout > 0)
            {
                CandyFountain.Play(spout, Payout, candies, Mathf.Min(payoutSeconds, Payout * 0.08f), new Vector2(2f, 3.2f), new Vector2(0.5f, 1.4f));
                PlayerBuffs.Give(Buff.CandyHelmet, candyWaitSeconds);
                StartCoroutine(Fireworks(where, -away));
                yield return new WaitForSeconds(0.3f);
                for (float waited = 0f; waited < candyWaitSeconds; waited += Time.deltaTime)
                {
                    if (FindAnyObjectByType<CandyFountain>() == null && CandyHelmet.Flying == 0 && CandyHelmet.LyingAround(spout, CandyReach) == 0) break;
                    if (!PlayerBuffs.CandyHelmet) PlayerBuffs.Give(Buff.CandyHelmet, candyWaitSeconds - waited);
                    yield return null;
                }
            }
            yield return new WaitForSeconds(boardSeconds);
            if (board != null) Destroy(board.gameObject);
            board = null;
            if (man != null) Destroy(man.gameObject);
            man = null;
            if (madeRing != null) Destroy(madeRing);
            madeRing = null;
            Finished = true;
        }

        private void LateUpdate()
        {
            if (pick != null) boardAt = pick.BoardAt;
            // The board floats over the man's head (before him, over the level heads), facing the player.
            if (board == null) return;
            var t = board.transform;
            t.position = man != null ? man.Above(boardAbove) : boardAt;
            Face(t);
        }

        // Turned to face the player's eyes (text reads the right way round).
        private void Face(Transform t)
        {
            var eyes = Head();
            if (eyes != null && (t.position - eyes.position).sqrMagnitude > 0.0001f)
                t.rotation = Quaternion.LookRotation(t.position - eyes.position, Vector3.up);
        }

        // ---------- The level pick ----------

        // Three of his heads float up in front of the player (towards where the chest was): EASY on the left, HARD, EXPERT
        // on the right, each wearing its face (cheeky, fighting, crazy) and its name and candies over it. The first one
        // punched is his level; the others sink away. (None punched for Pick Wait Seconds: EASY.) The heads are the
        // shared Boxer Pick's (the Boxing Gate picks the same way).
        private IEnumerator PickLevel()
        {
            Level = PumpkinBoxer.Level.Easy;
            if (boxer == null || boxer.HeadPumpkin == null || Head() == null) yield break;
            pick = gameObject.AddComponent<BoxerPick>();
            pick.SetUp(boxer, font, boardScale, puffEffect, puffSize, riseSound, pickDistance, pickSpread, pickBelowEyes,
                pickSize, transform.position.y);
            var choices = new BoxerPick.Choice[LevelNames.Length];
            for (int i = 0; i < choices.Length; i++)
                choices[i] = new BoxerPick.Choice
                {
                    name = LevelNames[i],
                    line = bout != null ? "" : "CANDY x" + boxer.CandyTimesFor((PumpkinBoxer.Level)i),
                    colour = LevelColours[i],
                    face = LevelFaces[i],
                };
            yield return pick.Run(choices, chestAt, pickWaitSeconds, ShowBoard);
            Level = (PumpkinBoxer.Level)Mathf.Clamp(pick.Picked, 0, LevelNames.Length - 1);
        }

        // ---------- The chest ----------

        // The nesting round's chest makes the giant from its Seed_Pos when it breaks open: here that FSM is off and
        // Whack Chest Seed tells this round instead.
        private void PrepareChest(GameObject made)
        {
            var seed = FindChild(made.transform, "Seed_Pos");
            if (seed == null)
            {
                StartCoroutine(OpenWhenGone(made));
                return;
            }
            foreach (var fsm in seed.GetComponents<PlayMakerFSM>()) fsm.enabled = false;
            seed.gameObject.AddComponent<WhackChestSeed>().Opened = ChestOpened;
        }

        // A chest with no Seed_Pos: opened = gone.
        private IEnumerator OpenWhenGone(GameObject made)
        {
            var at = made.transform.position;
            while (made != null)
            {
                at = made.transform.position;
                yield return null;
            }
            ChestOpened(at);
        }

        // ---------- The board ----------

        private void MakeBoard()
        {
            if (board != null) return;
            board = MakeText("Sparring Board", 14f);
        }

        // Words in the air (the board, the level names): the round's font, outlined.
        private TextMeshPro MakeText(string name, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(SpawnedStuff(), true);
            var text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            Game.Adventure.KnightSkin.Letters(text);
            text.fontSize = 6f;
            text.alignment = TextAlignmentOptions.Center;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(30, 10, 40, 255);
            text.rectTransform.sizeDelta = new Vector2(width, 4f);
            text.text = "";
            go.transform.localScale = Vector3.one * boardScale;
            return text;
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

        private string Tally => bout != null ? "HITS " + man.HeadHits : "CANDY " + Earned;

        private static string Clock(float seconds)
        {
            int whole = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return whole / 60 + ":" + (whole % 60).ToString("00");
        }

        // Under the board: his stamina and how near he is to going down (Pumpkin Boxer's Meters), and this round's
        // knockdowns when enough of them are a K.O.
        private string Bar() => man == null ? "" : man.Meters(LevelColours[Mathf.Clamp((int)Level, 0, LevelColours.Length - 1)], DownsThisRound, koKnockdowns, DownsInAll, DownsToStop);

        // Ticks over a round's last Warn Seconds.
        private void Tick()
        {
            if (TimeLeft > warnSeconds || tickSound == null || man == null) return;
            int whole = Mathf.CeilToInt(TimeLeft);
            if (whole == lastTick || whole <= 0) return;
            lastTick = whole;
            Play(tickSound, man.HeadPoint, tickVolume);
        }

        // ---------- The song ----------

        // One of Music at random, from where it ends with the last bell (one shorter than the fight loops). Other music
        // playing is muted meanwhile.
        private void StartMusic()
        {
            var songs = new List<AudioClip>();
            foreach (var clip in music) if (clip != null) songs.Add(clip);
            if (songs.Count == 0) return;
            var pick = songs[Random.Range(0, songs.Count)];
            if (song == null)
            {
                song = gameObject.AddComponent<AudioSource>();
                song.playOnAwake = false;
                song.spatialBlend = 0f;
                song.priority = 16;
            }
            float fight = rounds * roundSeconds + (rounds - 1) * restSeconds;
            song.clip = pick;
            song.loop = pick.length < fight;
            song.volume = musicVolume;
            Hush();
            song.Play();
            // (Set once playing: a streamed song ignores it before.)
            if (!song.loop && pick.length - fight > 0.05f) song.time = pick.length - fight;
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

        // Other music playing is muted (not paused: a radio's FSM would take a paused song for finished and play the next).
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

        // ---------- Fireworks, puffs, sounds ----------

        // Two fireworks beyond where the man stood, one each side, then one in the middle.
        // His punch landed on the player: it hurts (user 2026-12-15), as the Boxing Gate's, more by his level, but never
        // below Keep Health.
        private void OnPunchEnded(PumpkinBoxer.Move move, PumpkinBoxer.Outcome outcome)
        {
            if (!punchesHurt || outcome != PumpkinBoxer.Outcome.Hit || man == null) return;
            if (playerHealth == null)
            {
                var origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
                if (origin != null)
                    foreach (var fsm in origin.GetComponents<PlayMakerFSM>())
                        if (fsm.FsmName == "PlayerHealth") playerHealth = fsm.FsmVariables.FindFsmFloat("PlayerHealth");
            }
            if (playerHealth == null || Saving.Checkpoints.IsDying) return;
            bool heavy = move == PumpkinBoxer.Move.Haymaker;
            string healthEvent = heavy ? haymakerEvent : move == PumpkinBoxer.Move.Jab ? jabEvent : punchEvent;
            float share = heavy ? haymakerShare : move == PumpkinBoxer.Move.Jab ? jabShare : punchShare;
            if (man.LastPower) share *= powerHits;
            // The shorter Adventure's trial: less health, or none, for a bonus (1 = as before).
            if (Game.Adventure.AdventureSettings.On) share *= Game.Adventure.AdventureSettings.I.offers.sparringHealthShare;
            share *= man.Difficulty switch
            {
                PumpkinBoxer.Level.Easy => levelHurt.x,
                PumpkinBoxer.Level.Hard => levelHurt.y,
                _ => levelHurt.z,
            };
            float room = playerHealth.Value - keepHealth;
            float most = (heavy ? mostDamage.y : mostDamage.x) * share;
            if (room <= 0f || string.IsNullOrEmpty(healthEvent) || share <= 0f) return;
            if (most > room) share *= room / most;
            PlayerDamageShare.Next(share);
            Weapons.Blast.SendToPlayer(healthEvent);
        }

        private HutongGames.PlayMaker.FsmFloat playerHealth;

        // A knockdown in a round counts towards the K.O. (not in the rests).
        private void OnKnockedDown(int total)
        {
            if (man == null || RoundNow <= 0 || TimeLeft <= 0f) return;
            DownsThisRound++;
            DownsInAll++;
        }

        // The K.O. bells: ding ding ding (the end bell), and the K.O. sound if there is one.
        private IEnumerator KoBells(Vector3 at)
        {
            if (koSound != null) Play(koSound, at, koVolume);
            for (int i = 0; i < Mathf.Max(1, koBells); i++)
            {
                Play(endBellSound != null ? endBellSound : bellSound, at, bellVolume);
                yield return new WaitForSeconds(0.28f);
            }
        }

        // The Christmas ring (user pick S1): between the player and the man, turned to the player; it grows up out of
        // the floor.
        private void MakeRing(Vector3 spot, Transform eyes, Vector3 facing)
        {
            if (christmasRing == null) return;
            var middle = spot;
            if (eyes != null) middle = Vector3.Lerp(new Vector3(eyes.position.x, spot.y, eyes.position.z), spot, 0.5f);
            var turn = facing.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(facing, Vector3.up) : Quaternion.identity;
            madeRing = Instantiate(christmasRing, middle, turn, SpawnedStuff());
            madeRing.name = "Sparring Christmas Ring";
            // Its ropes hold both of them in (user 2026-12-17).
            if (!madeRing.TryGetComponent(out SparringRingKeepIn keepIn)) keepIn = madeRing.AddComponent<SparringRingKeepIn>();
            keepIn.man = man != null ? man.transform : null;
            StartCoroutine(GrowRing(madeRing.transform));
        }

        private IEnumerator GrowRing(Transform ring)
        {
            var full = ring.localScale;
            for (float t = 0f; t < ringGrowSeconds && ring != null; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / ringGrowSeconds);
                ring.localScale = new Vector3(full.x, full.y * Mathf.Max(0.01f, u * u * (3f - 2f * u)), full.z);
                yield return null;
            }
            if (ring != null) ring.localScale = full;
        }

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

        private void Puff(Vector3 at, float size)
        {
            if (puffEffect != null && size > 0f) EffectPool.Play(puffEffect, at, size);
        }

        private static void Play(AudioClip clip, Vector3 at, float volume)
        {
            if (clip != null && volume > 0f) AudioSource.PlayClipAtPoint(clip, at, volume);
        }

        // ---------- Helpers ----------

        private Transform Head()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            return head;
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        private static Transform FindChild(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var found = FindChild(child, name);
                if (found != null) return found;
            }
            return null;
        }

        // Spawned things go under the global CurrentlySpawnedStuffs, so the stages' clean-ups remove them.
        private static Transform SpawnedStuff()
        {
            var stuff = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            return stuff != null && stuff.Value != null ? stuff.Value.transform : null;
        }
    }
}
