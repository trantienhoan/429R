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
    ///   of the man's heads floating up in front of the player: EASY, HARD and DEVIL (user, 2026-12-05: "Punch one to
    ///   fight that level; harder pays more candies"). The one punched flies off and becomes the pumpkin man (Pumpkin
    ///   Boxer) at that level: its pumpkins drop in where the chest was and stack up, its gloves fly in.
    /// - "FISTS UP!" over its head: the first bell rings when the player puts the guard up (both fists in front of the
    ///   face) or punches it, or after Start After.
    /// - Rounds (3 x 28 s, 3 s rests; each round it's quicker and trickier): the board over its head shows the round, the
    ///   time, the candies and its stamina (a bar for each punch it has left; white while it's winded); ticks in the last
    ///   seconds; a bell at each start and end. The song (the jigsaw's 90 s songs) ends with the last bell.
    /// - After the last bell: the board shows HITS and KNOCKDOWNS, the man bows and pops away, the candies won pour out
    ///   where its head was and the Candy Helmet feeds them to the player; then the round is over (Finished).
    /// No health is lost in here: its punches only take candies. Inside it the player plays with level-0 stats (Play
    /// Bonus Round adds Special Stage Stats).
    /// </summary>
    [DisallowMultipleComponent]
    public class SparringRound : MonoBehaviour, IBonusGame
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
        [Tooltip("Three of the man's heads float up in front of the player: EASY, HARD and DEVIL; the one punched is his " +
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
        // The level pick: EASY, HARD, DEVIL, their colours and the faces their heads wear (cheeky, fighting, crazy).
        private static readonly string[] LevelNames = { "EASY", "HARD", "DEVIL" };
        private static readonly Color[] LevelColours = { new(0.55f, 1f, 0.42f, 1f), new(1f, 0.62f, 0.15f, 1f), new(1f, 0.24f, 0.2f, 1f) };
        private static readonly PumpkinBoxer.Face[] LevelFaces = { PumpkinBoxer.Face.Taunt, PumpkinBoxer.Face.Fight, PumpkinBoxer.Face.Crazy };
        private const float PickRiseSeconds = 0.7f;
        private const float PickLabelAbove = 0.3f;
        // A fist this near a level head makes it perk up.
        private const float EagerReach = 0.35f;

        // A level's head floating up for the pick: its holder (moved, sized, punched back on a spring), the copied head
        // in it (it jiggles), its name over it.
        private class Pick
        {
            public int level;
            public Transform holder;
            public Jiggle jiggle;
            public TextMeshPro label;
            public Vector3 spot;
            public float born;
            public Vector3 knock, knockVel;
            public float spin, spinVel;
            // A fist near it (0-1): it perks up and wiggles, asking for the punch.
            public float eager;
            // Gone (sinking away, or flying off to be the man): moved by its own coroutine.
            public bool leaving;
        }

        // Music this long or longer that's playing when the song starts (a radio) is muted meanwhile (as Whack does).
        private const float OtherMusicLength = 30f;

        private GameObject madeChest;
        private PumpkinBoxer man;
        private bool chestOpened;
        private Vector3 chestAt;
        private TextMeshPro board;
        private string boardText;
        // The stamina line, as last made (see Bar).
        private string barText = "";
        private int barAll = -1, barLeft = -1, barLevel = -1;
        private bool barWhite;
        private Transform head;
        private AudioSource song;
        private float nextHush;
        private readonly List<AudioSource> hushed = new();
        private int lastTick = -1;
        private readonly List<Pick> picks = new();
        private readonly Dictionary<Collider, Pick> pickParts = new();
        private int punched = -1;
        private Vector3 boardAt;

        /// <summary>The round running now.</summary>
        public static SparringRound Running { get; private set; }

        /// <summary>The man's level, picked before the fight (Easy until then).</summary>
        public PumpkinBoxer.Level Level { get; private set; }

        /// <summary>The level heads are up, waiting for a punch.</summary>
        public bool Picking { get; private set; }

        /// <summary>A level head's collider (0 EASY, 1 HARD, 2 DEVIL) while they're up: for tests.</summary>
        public Collider PickCollider(int level)
        {
            foreach (var pair in pickParts)
                if (pair.Value.level == level && pair.Key != null) return pair.Key;
            return null;
        }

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
            Fist.Landed -= OnPickPunched;
            if (song != null) song.Stop();
            Unhush();
            // Gone before it was over (e.g. a game over): its things go with it.
            if (man != null) Destroy(man.gameObject);
            if (madeChest != null) Destroy(madeChest);
            if (board != null) Destroy(board.gameObject);
            foreach (var p in picks)
            {
                if (p.holder != null) Destroy(p.holder.gameObject);
                if (p.label != null) Destroy(p.label.gameObject);
            }
            picks.Clear();
        }

        // The pause menu opens right in front of the player's face, where the man and the level heads are: they're hidden
        // while it's up (never switched off: that would stop his coroutines).
        private void HideWhilePaused()
        {
            bool hide = Menus.PauseMenu.IsPaused;
            if (man != null)
                foreach (var r in man.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hide;
            foreach (var p in picks)
            {
                if (p.holder != null)
                    foreach (var r in p.holder.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hide;
                if (p.label != null && p.label.TryGetComponent<Renderer>(out var words)) words.forceRenderingOff = hide;
            }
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
            yield return PickLevel();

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
            var chosen = picks.Find(p => p.level == (int)Level);
            if (chosen != null) yield return FlyToMan(chosen, spot);
            ClearPicks();
            // (Listened to till now: the picked head still takes a quick second punch as it wobbles.)
            Fist.Landed -= OnPickPunched;
            var facing = eyes != null ? Flat(eyes.position - spot) : -Flat(transform.forward);
            man = Instantiate(boxer, spot, Quaternion.identity, SpawnedStuff());
            man.Difficulty = Level;
            Puff(spot + Vector3.up * 0.6f, puffSize * 2f);
            Play(riseSound, spot, 1f);
            man.Begin(spot, facing);
            while (man != null && !man.Ready) yield return null;
            if (man == null)
            {
                Finished = true;
                yield break;
            }

            // 4. Fists up (or a punch, or the wait) rings the first bell. (A shield left up from the room's fight doesn't
            // count: the guard pose makes a new one.)
            GuardShield.Clear();
            ShowBoard("FISTS UP!" + Bar(), Gold);
            for (float waited = 0f; waited < startAfter; waited += Time.deltaTime)
            {
                if (GuardShield.Up || man.Touched > 0) break;
                yield return null;
            }

            // 5. The rounds.
            for (int r = 1; r <= rounds; r++)
            {
                RoundNow = r;
                man.Round = r;
                Play(bellSound, man.HeadPoint, bellVolume);
                if (r == 1) StartMusic();
                // (Grown to the player standing up, if they were bent over when he was built; never smaller.)
                man.Fit(false, true);
                man.Fighting = true;
                lastTick = -1;
                for (TimeLeft = roundSeconds; TimeLeft > 0f; TimeLeft -= Time.deltaTime)
                {
                    Tick();
                    if (song != null && Time.unscaledTime >= nextHush) Hush();
                    ShowBoard("ROUND " + r + "  " + Clock(TimeLeft) + "\nCANDY " + man.Candies + Bar(), TimeLeft <= warnSeconds ? Red : Pale);
                    yield return null;
                }
                TimeLeft = 0f;
                man.Fighting = false;
                Play(r < rounds ? bellSound : endBellSound, man.HeadPoint, bellVolume);
                if (r == rounds) break;
                for (float rest = restSeconds; rest > 0f; rest -= Time.deltaTime)
                {
                    if (song != null && Time.unscaledTime >= nextHush) Hush();
                    ShowBoard("REST " + Clock(rest) + "\nCANDY " + man.Candies + Bar(), Pale);
                    yield return null;
                }
            }

            // 6. The end: the board, a bow, and he pops away.
            StartCoroutine(FadeMusic(1.5f));
            Payout = man.Candies;
            ShowBoard("HITS " + man.HeadHits + "  KNOCKDOWNS " + man.Knockdowns + "\nCANDY " + Payout, Gold);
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
            Finished = true;
        }

        private void LateUpdate()
        {
            UpdatePicks();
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

        // Three of his heads float up in front of the player (towards where the chest was): EASY on the left, HARD, DEVIL
        // on the right, each wearing its face (cheeky, fighting, crazy) and its name and candies over it. The first one
        // punched is his level; the others sink away. (None punched for Pick Wait Seconds: EASY.)
        private IEnumerator PickLevel()
        {
            Level = PumpkinBoxer.Level.Easy;
            var model = boxer != null ? boxer.HeadPumpkin : null;
            var eyes = Head();
            if (model == null || eyes == null) yield break;
            var ahead = Flat(chestAt - eyes.position);
            if (ahead.magnitude < 0.3f) ahead = Flat(eyes.forward);
            if (ahead.sqrMagnitude < 0.0001f) ahead = Vector3.forward;
            ahead.Normalize();
            var right = Vector3.Cross(Vector3.up, ahead);
            float floor = transform.position.y;
            float high = Mathf.Max(floor + 0.5f, eyes.position.y - pickBelowEyes);
            var middle = new Vector3(eyes.position.x, high, eyes.position.z) + ahead * pickDistance;
            boardAt = middle + Vector3.up * (PickLabelAbove + 0.2f);
            punched = -1;
            Picking = true;
            Fist.Landed += OnPickPunched;
            for (int i = 0; i < LevelNames.Length; i++)
            {
                // (The side ones a little nearer: an arc round the player.)
                var at = middle + right * ((i - 1) * pickSpread) - ahead * (Mathf.Abs(i - 1) * 0.12f);
                var pick = MakePick(model, i, at);
                if (pick == null) continue;
                picks.Add(pick);
                Puff(new Vector3(at.x, floor + 0.08f, at.z), puffSize * 0.7f);
                Play(riseSound, at, 0.6f);
                yield return new WaitForSeconds(0.18f);
            }
            if (picks.Count == 0)
            {
                Fist.Landed -= OnPickPunched;
                Picking = false;
                yield break;
            }
            ShowBoard("PUNCH ONE!", Gold);
            for (float waited = 0f; punched < 0 && waited < pickWaitSeconds; waited += Time.deltaTime) yield return null;
            // (Still listening: Run stops after the picked head has flown off.)
            Picking = false;
            int level = punched >= 0 ? punched : 0;
            Level = (PumpkinBoxer.Level)level;
            ShowBoard(LevelNames[level], LevelColours[level]);
            foreach (var p in picks)
                if (p.level != level) StartCoroutine(Sink(p));
            // (A moment to see it wobble from the punch.)
            yield return new WaitForSeconds(0.45f);
        }

        // A level's head: a copy of the man's head pumpkin (it jiggles) in a holder that floats it, wearing that level's
        // face, with its name over it; it rises from the floor (see Update Picks).
        private Pick MakePick(GameObject model, int level, Vector3 at)
        {
            var holder = new GameObject("Level Pick " + LevelNames[level]).transform;
            holder.SetParent(SpawnedStuff(), true);
            holder.position = new Vector3(at.x, transform.position.y, at.z);
            holder.localScale = Vector3.one * 0.01f;
            // (Moving colliders: a kinematic body.)
            var body = holder.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var head = Instantiate(model, holder);
            head.name = "Head";
            head.transform.localPosition = Vector3.zero;
            head.transform.localRotation = Quaternion.identity;
            head.transform.localScale = Vector3.one;
            // Its middle on the holder (the copy's pivot is at its base).
            var look = FindChild(head.transform, "Model");
            var r = look != null ? look.GetComponent<Renderer>() : head.GetComponentInChildren<Renderer>();
            if (r != null) head.transform.localPosition = -holder.InverseTransformPoint(r.bounds.center);
            var faces = FindChild(head.transform, "Faces");
            if (faces != null)
                foreach (Transform face in faces)
                    face.gameObject.SetActive(face.name == "Face_" + LevelFaces[level]);
            var pick = new Pick
            {
                level = level,
                holder = holder,
                jiggle = head.GetComponent<Jiggle>(),
                spot = at,
                born = Time.time,
            };
            foreach (var c in head.GetComponentsInChildren<Collider>(true)) pickParts[c] = pick;
            int times = boxer != null ? boxer.CandyTimesFor((PumpkinBoxer.Level)level) : level + 1;
            pick.label = MakeText("Level Pick Label " + LevelNames[level], 10f);
            pick.label.text = LevelNames[level] + "\n<size=60%>CANDY x" + times + "</size>";
            pick.label.color = LevelColours[level];
            pick.label.transform.localScale = Vector3.zero;
            return pick;
        }

        // The level heads float: rising from the floor (overshooting a little), bobbing, turned to the player with a
        // little sway, knocked back and spun by a punch (on springs); their names over them.
        private void UpdatePicks()
        {
            if (picks.Count == 0) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            float floor = transform.position.y;
            var eyes = Head();
            foreach (var p in picks)
            {
                if (p.holder == null || p.leaving) continue;
                // A player who was bent over (opening the chest) stands up: the heads rise to their eyes (never down).
                if (eyes != null)
                {
                    float want = Mathf.Max(floor + 0.5f, eyes.position.y - pickBelowEyes);
                    if (want > p.spot.y) p.spot.y = Mathf.MoveTowards(p.spot.y, want, dt * 0.6f);
                    if (p.level == 1) boardAt.y = p.spot.y + PickLabelAbove + 0.2f;
                }
                float k = Mathf.Clamp01((t - p.born) / PickRiseSeconds);
                float grown = EaseOutBack(k);
                var at = Vector3.LerpUnclamped(new Vector3(p.spot.x, floor, p.spot.z), p.spot, grown);
                at.y += Mathf.Sin(t * 2.2f + p.level * 1.7f) * 0.035f * k;
                if (dt > 0f)
                {
                    Spring(ref p.knock, ref p.knockVel, 2.6f, 0.32f, dt);
                    float w = 2f * Mathf.PI * 2.2f;
                    p.spinVel += (-p.spin * w * w - p.spinVel * (2f * 0.3f * w)) * dt;
                    p.spin += p.spinVel * dt;
                }
                p.knock = Vector3.ClampMagnitude(p.knock, 0.35f);
                p.holder.position = at + p.knock;
                // A fist coming near: it perks up (a little bigger) and wiggles, asking for the punch.
                float near = float.MaxValue;
                var fists = Fist.All;
                for (int f = 0; f < fists.Count; f++)
                    if (fists[f] != null && fists[f].isActiveAndEnabled)
                        near = Mathf.Min(near, Vector3.Distance(fists[f].Knuckles, p.holder.position));
                p.eager = Mathf.MoveTowards(p.eager, k >= 1f && near < EagerReach ? 1f : 0f, dt * 4f);
                var toEyes = eyes != null ? Flat(eyes.position - p.holder.position) : Vector3.zero;
                var facing = toEyes.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(toEyes.normalized, Vector3.up) : p.holder.rotation;
                float wiggle = Mathf.Sin(t * 18f + p.level * 2f) * 7f * p.eager;
                p.holder.rotation = facing * Quaternion.Euler(0f, Mathf.Sin(t * 1.3f + p.level * 2f) * 8f + p.spin, Mathf.Sin(t * 1.7f + p.level) * 4f + wiggle);
                p.holder.localScale = Vector3.one * (pickSize * Mathf.Max(0.01f, grown) * (1f + 0.12f * p.eager));
                if (p.label == null) continue;
                var lt = p.label.transform;
                lt.position = at + Vector3.up * (PickLabelAbove * pickSize / 0.8f);
                lt.localScale = Vector3.one * (boardScale * Mathf.Clamp01(grown));
                Face(lt);
            }
        }

        // A punch on a level head: it's knocked back and spun (as hard as the punch), jiggles, thocks; the first one
        // punched is the pick.
        private void OnPickPunched(Fist.PunchLanded hit)
        {
            if (hit.Hit == null || !pickParts.TryGetValue(hit.Hit, out var p) || p.holder == null || p.leaving) return;
            float s = Mathf.InverseLerp(1f, 9f, hit.Speed);
            var eyes = Head();
            var hand = PumpkinBoxer.WorldVelocity(hit.By);
            var dir = hand.sqrMagnitude > 0.25f ? hand.normalized :
                eyes != null ? (p.holder.position - eyes.position).normalized : -p.holder.forward;
            p.knockVel += dir * Mathf.Lerp(1.2f, 3.5f, s);
            // (It turns the way the side it was hit on goes: a punch on its left cheek turns it one way, the right the other.)
            var at = hit.Hit.ClosestPoint(hit.By != null ? hit.By.Knuckles : hit.Hit.bounds.center);
            float spinWay = Vector3.Dot(Vector3.Cross(Vector3.up, dir), p.holder.position - at) >= 0f ? 1f : -1f;
            p.spinVel += spinWay * Mathf.Lerp(250f, 800f, s);
            if (p.jiggle != null) p.jiggle.Hit(Mathf.Lerp(1f, 1.8f, s), hit.By != null ? hit.By.gameObject : null);
            if (boxer != null) boxer.PlayHitSound(p.holder.position, Mathf.Lerp(0.5f, 1f, s));
            if (Picking && punched < 0) punched = p.level;
        }

        // A level not picked: it sinks back into the floor, shrinking, and goes with a puff.
        private IEnumerator Sink(Pick p)
        {
            p.leaving = true;
            if (p.label != null) Destroy(p.label.gameObject);
            p.label = null;
            if (p.holder == null) yield break;
            var from = p.holder.position;
            var size = p.holder.localScale;
            float floor = transform.position.y;
            const float sink = 0.4f;
            for (float t = 0f; t < sink && p.holder != null; t += Time.deltaTime)
            {
                float k = t / sink;
                p.holder.position = Vector3.Lerp(from, new Vector3(from.x, floor, from.z), k * k);
                p.holder.localScale = size * (1f - 0.9f * k);
                yield return null;
            }
            if (p.holder == null) yield break;
            Puff(new Vector3(from.x, floor + 0.08f, from.z), puffSize * 0.5f);
            Destroy(p.holder.gameObject);
        }

        // The level picked: its head flies over to where the man comes, spinning and growing, and bursts there.
        private IEnumerator FlyToMan(Pick p, Vector3 spot)
        {
            p.leaving = true;
            if (p.label != null) Destroy(p.label.gameObject);
            p.label = null;
            if (p.holder == null) yield break;
            var from = p.holder.position;
            var to = spot + Vector3.up * 1.1f;
            var size = p.holder.localScale;
            var turn = p.holder.rotation;
            const float fly = 0.5f;
            for (float t = 0f; t < fly && p.holder != null; t += Time.deltaTime)
            {
                float k = t / fly;
                float eased = k * k * (3f - 2f * k);
                p.holder.position = Vector3.Lerp(from, to, eased) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.35f);
                p.holder.rotation = Quaternion.AngleAxis(540f * eased, Vector3.up) * turn;
                p.holder.localScale = size * (1f + 0.3f * eased);
                yield return null;
            }
            if (p.holder == null) yield break;
            Puff(p.holder.position, puffSize * 1.5f);
            Destroy(p.holder.gameObject);
        }

        private void ClearPicks()
        {
            foreach (var p in picks)
            {
                if (p.label != null) Destroy(p.label.gameObject);
                // (Ones still sinking go by themselves.)
                if (p.holder != null && !p.leaving) Destroy(p.holder.gameObject);
            }
            picks.Clear();
            pickParts.Clear();
        }

        private static void Spring(ref Vector3 x, ref Vector3 v, float wobbles, float damping, float dt)
        {
            float w = 2f * Mathf.PI * wobbles;
            v += (-x * (w * w) - v * (2f * damping * w)) * dt;
            x += v * dt;
        }

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            k = Mathf.Clamp01(k) - 1f;
            return 1f + c3 * k * k * k + c1 * k * k;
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

        private static string Clock(float seconds)
        {
            int whole = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return whole / 60 + ":" + (whole % 60).ToString("00");
        }

        // His stamina, a line under the board: a bar for each punch he has left in his level's colour, the used ones dim;
        // white while he's winded, coming back bar by bar. (Made again only when it changes.)
        private string Bar()
        {
            int all = man != null ? man.StaminaMax : 0;
            if (all <= 0) return "";
            int left = Mathf.Clamp(Mathf.FloorToInt(man.Stamina + 0.01f), 0, all);
            bool white = man.Winded;
            int level = (int)Level;
            if (all == barAll && left == barLeft && white == barWhite && level == barLevel) return barText;
            barAll = all;
            barLeft = left;
            barWhite = white;
            barLevel = level;
            var lit = white ? "FFFFFF" : ColorUtility.ToHtmlStringRGB(LevelColours[Mathf.Clamp(level, 0, LevelColours.Length - 1)]);
            barText = "\n<cspace=0.12em><color=#" + lit + ">" + new string('|', left) + "</color><color=#FFFFFF38>" +
                      new string('|', all - left) + "</color></cspace>";
            return barText;
        }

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
            foreach (var source in hushed) if (source != null) source.mute = false;
            hushed.Clear();
        }

        // ---------- Fireworks, puffs, sounds ----------

        // Two fireworks beyond where the man stood, one each side, then one in the middle.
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
