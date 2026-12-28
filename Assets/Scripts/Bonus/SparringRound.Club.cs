using System;
using System.Collections;
using Game.Adventure;
using Game.Combat;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The boxing club's two fights (docs/429-Gate2-and-Clover-Coins.md §4 and §5, 2026-12-25), on a bout's own terms: nothing
    /// is taken from the player's real health, no candies, no seeds, no K.O. for the achievements.
    /// - Boxing Arena: the rivals one after the other, each down as often as he's worth; the Knight has health for this match
    ///   alone (his bar on the board) and gets a little of it back between them. Out of it: the match is lost, nothing else.
    /// - Fight Club: one rival, one clock, as many knockdowns as fit in it. He builds himself up again in a moment, as strong as
    ///   he was; every minute he has a trick more. The bell ends it exactly at 0:00: a knockdown before it counts, once.
    /// The board is the shared Game Hud over his head.
    /// </summary>
    public partial class SparringRound
    {
        [Serializable]
        public class Rival
        {
            public string name = "THE CLOWN";
            [Tooltip("What beats him, in a few words (the board shows it as he comes).")]
            public string hint = "";
            public PumpkinBoxer.Manner way = PumpkinBoxer.Manner.Clown;
            [Min(1)] public int knockdowns = 1;
            [Range(0.7f, 1.4f)] public float size = 1f;
            [Tooltip("His gloves' colour (white: as they are).")]
            public Color gloves = Color.white;
            [Tooltip("Only a look, on his head (metres above its middle, its longest side).")]
            public GameObject hat;
            public float hatUp = 0.2f, hatSize = 0.3f;
            [Tooltip("Only a look, round his middle (its longest side; metres above his floor).")]
            public GameObject belt;
            public float beltUp = 0.62f, beltSize = 0.7f, beltAhead;
        }

        /// <summary>
        /// The club's Expert, as asked for in plan/game/429-Gate2-Pressure-and-Gate3-Smash.md (2026-12-28): a trial, for the
        /// fighters named here only. The numbers are first guesses: nobody has boxed against them in a headset yet.
        /// </summary>
        [Serializable]
        public class ExpertTrial
        {
            [Tooltip("In every game, for everybody. Off: only where Offer is taken.")]
            public bool on;
            [Tooltip("In the Editor and in a build for testing (playtest_log.txt beside it): a small button on Fight Club's board, EXPERT: AS BEFORE / TRIAL.")]
            public bool offer = true;
            [Tooltip("Whom it's for. (The plan: the Brawler first, the others after he has been compared in a headset.)")]
            public PumpkinBoxer.Manner[] who = { PumpkinBoxer.Manner.Brawler };
            [Tooltip("In the Boxing Arena too.")]
            public bool arena;
            [Tooltip("His rules. Tougher is for one rival alone, in Fight Club.")]
            public PumpkinBoxer.PressureRules rules = new();
            [Tooltip("In the Arena instead of Arena Tougher: the five fighters, and the Champion for each of his three knockdowns.")]
            [Range(1f, 3f)] public float specialists = 1.65f;
            [Range(1f, 3f)] public float champion = 1.25f;

            [Tooltip("Their steel bucket: only a look. Off: bare-headed.")]
            public bool bucket = true;
            public BoutBucket.Look bucketLook = new();

            public bool For(Rival rival, PumpkinBoxer.Level level) =>
                level == PumpkinBoxer.Level.Devil && rival != null && Array.IndexOf(who, rival.way) >= 0;
        }

        public class ClubTerms
        {
            public string title = "BOXING ARENA";
            public Rival[] rivals = Array.Empty<Rival>();
            /// <summary>0: no clock.</summary>
            public float seconds;
            /// <summary>The Knight's health in this match (0: he can't lose), and what he gets back between two rivals.</summary>
            public float health, back;
            /// <summary>What his jab, his other punches and his haymaker take of it, times his level's and a power punch's.</summary>
            public Vector3 hurts = new(8f, 12f, 22f), levelHurts = new(1f, 1.25f, 1.5f);
            public float powerHurts = 1.5f;
            /// <summary>All but the last rival take this many times the hits to go down.</summary>
            public float tougher = 1f;
            /// <summary>Expert's trial (null: as ever).</summary>
            public ExpertTrial trial;
            /// <summary>Seconds from a knockdown till he's up again.</summary>
            public float rebuild = 2f;
            /// <summary>He builds himself this many times as fast as he comes, and greets this long.</summary>
            public float comes = 1.9f, greets = 0.9f;
            /// <summary>So many hits, blocks, parries and dodges make a minute one of real boxing.</summary>
            public int engaged = 4;
            /// <summary>Another man than the round's own (one a drawn face fits on), and who dresses him.</summary>
            public PumpkinBoxer man;
            public Action<PumpkinBoxer> made;
        }

        // ------------------------------------------------------------------------------------------------ what happened

        /// <summary>Which rival it is now (0 the first).</summary>
        public int RivalNow { get; private set; }
        /// <summary>Every rival is beaten (Arena).</summary>
        public bool Won { get; private set; }
        /// <summary>The match was played to its own end: won, lost, or the last bell. Never when the player left.</summary>
        public bool PlayedOut { get; private set; }
        public int Kos { get; private set; }
        /// <summary>The quickest knockdown, from the bell or from the moment he stood again (seconds; 0: none).</summary>
        public float FastestKo { get; private set; }
        /// <summary>His punches that landed on the Knight.</summary>
        public int Taken { get; private set; }
        public float KnightHealth { get; private set; }
        /// <summary>Seconds played: from the first bell, without pauses.</summary>
        public float Active { get; private set; }
        /// <summary>Hits on him, and his punches blocked, parried or dodged, over all rivals.</summary>
        public int CleanHits => kept.x + (man != null ? man.HeadHits : 0);
        public int Stopped => kept.y + (man != null ? man.Blocks + man.Parries + man.Dodges : 0);
        /// <summary>Minutes with real boxing in them (0 to 3).</summary>
        public int EngagedMinutes
        {
            get
            {
                int n = 0;
                foreach (int a in acts) if (bout?.club != null && a >= bout.club.engaged) n++;
                return n;
            }
        }
        public GameHud Hud { get; private set; }

        private readonly int[] acts = new int[3];
        private Vector3Int kept;
        private int actsSeen;
        private float upAt;
        private bool rivalOut, wasDown, bellGone;
        private string metersShown;

        private IEnumerator RunClub(ClubTerms club)
        {
            Level = bout.level ?? PumpkinBoxer.Level.Easy;
            KnightHealth = club.health;
            bool timed = club.seconds > 0f;
            var colour = LevelColours[Mathf.Clamp((int)Level, 0, 2)];
            Hud = GameHud.Open(club.title, timed ? "KO" : "RIVAL", club.health > 0f ? "YOU" : null, timed, 2);
            var made = club.man != null ? club.man : boxer;
            if (made == null || club.rivals.Length == 0)
            {
                Debug.LogError("[Boxing] No man for the club.", this);
                FightOver = true;
                yield break;
            }
            for (int i = 0; i < club.rivals.Length; i++)
            {
                RivalNow = i;
                var rival = club.rivals[i];
                rivalOut = wasDown = false;
                metersShown = null;

                // 1. He comes: in front of the player, his name over him, and shows who he is.
                var spot = AheadOfPlayer();
                man = Instantiate(made, spot, Quaternion.identity, SpawnedStuff());
                man.name = rival.name;
                man.Difficulty = Level;
                // (The trial's own number takes the place of the arena's, it's never put on top of it.)
                bool trial = club.trial != null && club.trial.For(rival, Level);
                float tougher = !trial ? i < club.rivals.Length - 1 ? club.tougher : 1f
                    : timed ? club.trial.rules.tougher : rival.way == PumpkinBoxer.Manner.Champion ? club.trial.champion : club.trial.specialists;
                man.DazeTimes = man.DazeTimesFor(Level, pickShare) * tougher;
                man.Mood = bout.mood;
                man.SizeTimes = rival.size;
                man.Way = rival.way;
                man.Steady = timed;
                if (trial) man.Pressure = club.trial.rules;
                man.RebuildSeconds = club.rebuild;
                man.BuildSpeed = club.comes;
                man.KnockdownsToBeat = timed ? 0 : rival.knockdowns;
                club.made?.Invoke(man);
                if (rival.gloves != Color.white) man.GloveColour = rival.gloves;
                // (A bucket first, his crown on top of it.)
                var bucket = trial && club.trial.bucket ? BoutBucket.Put(man, club.trial.bucketLook, rival.gloves, rival.way == PumpkinBoxer.Manner.Champion) : null;
                Wear(rival, bucket);
                man.KnockedDown += OnClubDown;
                man.KnockedOut += OnClubOut;
                man.PunchEnded += OnClubPunch;
                BoutLog.Follow(this, man, club.title, trial ? "trial" : "as before");
                Hud.Over(man.transform, Vector3.up * 2f);
                Hud.Title(rival.name);
                if (!timed) Hud.Count(i + 1 + " / " + club.rivals.Length);
                else Hud.Clock(club.seconds);
                Hud.Say(rival.hint);
                Puff(spot + Vector3.up * 0.6f, puffSize * 2f);
                Play(riseSound, spot, 1f);
                var eyes = Head();
                man.Begin(spot, eyes != null ? Flat(eyes.position - spot) : -Flat(transform.forward));
                while (man != null && !man.Ready) yield return null;
                if (man == null) break;
                Hud.Over(man.transform, man.Above(boardAbove * 0.7f) - man.transform.position);
                man.Greet(club.greets);

                // 2. The bell: the first one waits for the fists (or a punch, or its seconds).
                if (i == 0)
                {
                    GuardShield.Clear();
                    Hud.Say("FISTS UP!");
                    for (float waited = 0f; waited < startAfter && man != null && man.Touched == 0 && !(GuardShield.Up && waited > 0.3f); waited += Time.deltaTime) yield return null;
                }
                else yield return new WaitForSeconds(club.greets);
                if (man == null) break;
                man.Round = 1;
                RoundNow = 1;
                Play(bellSound, man.HeadPoint, bellVolume);
                if (i == 0) StartMusic();
                man.Fit(false, true);
                man.Fighting = true;
                upAt = Active;
                actsSeen = 0;
                lastTick = -1;

                // 3. The fight.
                while (man != null && !rivalOut)
                {
                    yield return null;
                    if (man == null) break;
                    float dt = Time.deltaTime;
                    if (dt <= 0f) continue;
                    Active += dt;
                    if (wasDown && !man.IsDown) upAt = Active;
                    wasDown = man.IsDown;
                    int now = man.HeadHits + man.BodyShots + man.Blocks + man.Parries + man.Dodges;
                    acts[Mathf.Clamp((int)(Active / 60f), 0, 2)] += now - actsSeen;
                    actsSeen = now;
                    if (song != null && Time.unscaledTime >= nextHush) Hush();
                    if (timed)
                    {
                        TimeLeft = Mathf.Max(0f, club.seconds - Active);
                        man.Pace = 1 + (int)(Active / 60f);
                        Hud.Clock(TimeLeft);
                        Hud.Count(Kos);
                        Tick();
                        if (TimeLeft <= 0f) break;
                    }
                    if (club.health > 0f)
                    {
                        Hud.Bar(KnightHealth / club.health);
                        if (KnightHealth <= 0f) break;
                    }
                    // (The same words, the same string: nothing new is made for it.)
                    string meters = man.Meters(colour, man.Knockdowns, man.KnockdownsToBeat);
                    if (!ReferenceEquals(meters, metersShown))
                    {
                        metersShown = meters;
                        Hud.Say(meters.TrimStart('\n'));
                    }
                }
                if (man == null && !rivalOut) break;
                if (timed)
                {
                    bellGone = true;
                    PlayedOut = Active >= club.seconds;
                    break;
                }
                if (KnightHealth <= 0f && club.health > 0f)
                {
                    bellGone = PlayedOut = true;
                    break;
                }

                // 4. He's out: the next one.
                kept += new Vector3Int(man != null ? man.HeadHits : 0, man != null ? man.Blocks + man.Parries + man.Dodges : 0, 0);
                Play(endBellSound, spot + Vector3.up * 1.4f, bellVolume);
                bool last = i == club.rivals.Length - 1;
                if (man != null) Destroy(man.gameObject, last ? 0.5f : 0f);
                Hud.At(spot + Vector3.up * 1.75f);
                man = null;
                KnightHealth = Mathf.Min(club.health, KnightHealth + club.back);
                if (!last) continue;
                bellGone = PlayedOut = Won = true;
                StartCoroutine(Fireworks(spot, eyes != null ? Flat(spot - eyes.position) : transform.forward));
            }

            // 5. The end: his bell, his bow (or his laugh), and it's over: the results come.
            RoundNow = 0;
            StartCoroutine(FadeMusic(1.5f));
            if (!PlayedOut) Debug.LogWarning("[Boxing] The club's man went before the match was over.", this);
            Hud.Clock(0f);
            Hud.Say(Won ? "CHAMPION!" : timed ? "TIME!" : "NEXT TIME!");
            if (man != null)
            {
                man.Fighting = false;
                Play(endBellSound, man.HeadPoint, bellVolume);
            }
            FightOver = true;
            if (man != null)
            {
                for (float t = 0f; t < 4f && man != null && man.IsDown; t += Time.deltaTime) yield return null;
                if (man != null && !timed) man.Greet(2.2f);
                yield return new WaitForSeconds(timed ? 1.2f : 2.4f);
                if (man != null)
                {
                    kept += new Vector3Int(man.HeadHits, man.Blocks + man.Parries + man.Dodges, 0);
                    yield return man.Leave();
                    if (man != null) Destroy(man.gameObject);
                    man = null;
                }
            }
            Finished = true;
        }

        // In front of the player towards the ring's middle, never on top of them.
        private Vector3 AheadOfPlayer()
        {
            var spot = transform.position;
            var eyes = Head();
            if (eyes == null) return spot;
            var from = new Vector3(eyes.position.x, spot.y, eyes.position.z);
            var way = spot - from;
            if (way.sqrMagnitude < 0.01f) way = Flat(eyes.forward);
            if (way.sqrMagnitude < 0.01f) way = Vector3.forward;
            return way.magnitude < comeAt ? from + way.normalized * comeAt : spot;
        }

        // His hat and belt are only looks: they go with his head and his middle, also when he falls apart.
        private void Wear(Rival rival, BoutBucket bucket)
        {
            var on = man.transform.Find("Body/Head");
            // (With a bucket his crown sits on that, and goes with it.)
            if (rival.hat != null && bucket != null) Put(rival.hat, bucket.transform, Vector3.up * BucketTop, rival.hatSize * 1.5f);
            else if (rival.hat != null && on != null) Put(rival.hat, on, Vector3.up * rival.hatUp, rival.hatSize);
            var middle = man.transform.Find("Body/Middle");
            if (rival.belt != null && middle != null) Put(rival.belt, middle, new Vector3(0f, rival.beltUp, rival.beltAhead), rival.beltSize);
        }

        private const float BucketTop = 0.335f;   // (the bucket is 0.27 high; the crown is placed by its middle)

        private static void Put(GameObject look, Transform on, Vector3 at, float size)
        {
            var made = ModelLook.Make(look, on, size);
            if (made == null) return;
            made.Turn = 0f;
            made.transform.localPosition = at;
            made.transform.localRotation = Quaternion.identity;
        }

        private void OnClubDown(int total)
        {
            if (bellGone || RoundNow == 0) return;
            Kos++;
            DownsThisRound++;
            float took = Active - upAt;
            if (FastestKo <= 0f || took < FastestKo) FastestKo = Mathf.Max(0.1f, took);
        }

        private void OnClubOut() => rivalOut = true;

        private void OnClubPunch(PumpkinBoxer.Move move, PumpkinBoxer.Outcome outcome)
        {
            if (bellGone || RoundNow == 0 || outcome != PumpkinBoxer.Outcome.Hit) return;
            Taken++;
            var club = bout.club;
            if (club.health <= 0f) return;
            float hurt = move == PumpkinBoxer.Move.Jab ? club.hurts.x : move == PumpkinBoxer.Move.Haymaker ? club.hurts.z : club.hurts.y;
            hurt *= Level switch { PumpkinBoxer.Level.Easy => club.levelHurts.x, PumpkinBoxer.Level.Hard => club.levelHurts.y, _ => club.levelHurts.z };
            if (man != null && man.LastPower) hurt *= club.powerHurts;
            KnightHealth = Mathf.Max(0f, KnightHealth - hurt);
        }
    }
}
