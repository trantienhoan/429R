using System;
using System.Collections;
using System.Collections.Generic;
using Game.Enemies;
using Game.Gates;
using Game.Locomotion;
using Game.Weapons;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Random = UnityEngine.Random;

namespace Game.Bonus
{
    /// <summary>
    /// Shooting Slimes, gate 1's special stage (user 2026-12-10; it takes the place of the Paint Bees round). Every dish is
    /// cooked and the pot breaks: a big smoke, and the player stands on a round snowfield far off (Stage At), two Magic Bows
    /// floating in front of them:
    /// - the EASY bow: the big slimes' flying slimes as they come; each big slime left at the end gives Easy Pieces (1);
    /// - the HARD bow: Hard Times (2) as many flying slimes out at once and twice as fast; each gives Hard Pieces (2).
    /// Taking one starts the round (the other bow goes): a big slime falls out of the sky, hops round the field and spits
    /// flying slimes; they fly round the player a while, then come to the face and slam into it (a bite, paint on the
    /// view). Shoot them (or punch them). Round Seconds (90); at each of More Giants At (30, 60 s) a big slime splits in
    /// two, so the last 30 s have 3. Surviving to the end: every big slime gives its pieces (3 Easy, 6 Hard), on top of
    /// the gate's own (SeedsIntoSoil.AddBonusPieces), then back to the yard: The_Seed drops where the pot stood and Gate
    /// Exit takes the player on. A death is the game's own (revive, coins, Game Over): while the player is down the clock
    /// and the slimes wait. Tools > 429 Game > Gates > Set Up Shooting Slimes builds Prefabs/Bonus/Shooting_Slimes and
    /// hooks it to the cauldron (Cauldron Defence's Shooting Slimes).
    /// </summary>
    public class ShootingSlimesStage : MonoBehaviour
    {
        [Header("The round")]
        [Tooltip("Seconds to survive.")]
        [Min(5f)] [SerializeField] private float roundSeconds = 90f;
        [Tooltip("Seconds into the round when a big slime splits in two (one more each time).")]
        [SerializeField] private float[] moreGiantsAt = { 30f, 60f };
        [Tooltip("Seed pieces each big slime gives at the end: the Easy bow, the Hard bow.")]
        [Min(0)] [SerializeField] private int easyPieces = 1;
        [Min(0)] [SerializeField] private int hardPieces = 2;
        [Tooltip("Each big slime spits a flying slime every this many seconds (random between; the Easy bow).")]
        [SerializeField] private Vector2 spitEvery = new(16f, 22f);
        [Tooltip("Each big slime keeps at most this many of its flying slimes out at once (the Easy bow).")]
        [Min(1)] [SerializeField] private int mostOutEach = 3;
        [Tooltip("The Hard bow: this many times the flying slimes (out at once, and spat this much more often).")]
        [Min(1f)] [SerializeField] private float hardTimes = 2f;
        [Tooltip("The first spit, this long after a big slime lands (seconds).")]
        [Min(0f)] [SerializeField] private float firstSpitAfter = 2.5f;

        [Header("Flying slimes")]
        [Tooltip("What a big slime spits (Prefabs/Enemies/Slime_Bomber: one arrow pops it).")]
        [SerializeField] private SlimeBomber bomber;
        [SerializeField] private Color[] slimeColours =
        {
            new(0.35f, 0.95f, 0.35f), new(1f, 0.45f, 0.75f), new(0.4f, 0.75f, 1f), new(1f, 0.85f, 0.25f), new(0.75f, 0.45f, 1f),
        };
        [Tooltip("It flies round the player this long first (seconds), this far out (metres), this high over the floor.")]
        [SerializeField] private Vector2 roamSeconds = new(2.5f, 4.5f);
        [SerializeField] private Vector2 roamRadius = new(3f, 5.5f);
        [SerializeField] private Vector2 roamHeight = new(1.4f, 3.2f);
        [Tooltip("It hovers this far in front of the face before it slams (metres).")]
        [Min(0.5f)] [SerializeField] private float hoverDistance = 1.8f;
        [Tooltip("How hard it's spat out of the mouth (metres a second).")]
        [Min(0f)] [SerializeField] private float spitPush = 3.5f;

        [Header("Big slimes")]
        [Tooltip("The big slime (Prefabs/Bonus/Paint_Giant_Slime).")]
        [SerializeField] private GiantSlime giant;
        [Min(0.1f)] [SerializeField] private float giantSize = 2.2f;
        [Tooltip("They hop about this far from the player's spot (metres, random between).")]
        [SerializeField] private Vector2 giantRing = new(7f, 11f);
        [Tooltip("The first falls from this high (metres) over this many seconds.")]
        [Min(1f)] [SerializeField] private float dropHeight = 30f;
        [Min(0.1f)] [SerializeField] private float dropSeconds = 1.4f;
        [Tooltip("Between hops to a new spot they sit this long (seconds, random between).")]
        [SerializeField] private Vector2 sitBetween = new(0.6f, 2.2f);
        [Tooltip("Played where a big slime splits (Effect Pool), this size times the slime.")]
        [SerializeField] private GameObject splitEffect;
        [Min(0.01f)] [SerializeField] private float splitEffectSize = 1f;

        [Header("The bows")]
        [SerializeField] private WeaponStand easyStand;
        [SerializeField] private WeaponStand hardStand;

        [Header("The place")]
        [Tooltip("Where the player stands, facing its forward.")]
        [SerializeField] private Transform startSpot;
        [Tooltip("The round snowfield's size (metres from the middle) and its look (its texture repeats every Floor Tile metres).")]
        [Min(5f)] [SerializeField] private float floorRadius = 20f;
        [SerializeField] private Material floorMaterial;
        [Min(0.5f)] [SerializeField] private float floorTile = 3f;
        [Tooltip("The stars and sparkles round the stage (Prefabs/Bases/Bonus_Stage_Sky).")]
        [SerializeField] private GameObject sky;
        [Tooltip("Fog start and end while here (metres).")]
        [SerializeField] private Vector2 fog = new(18f, 60f);
        [Tooltip("The light while here (the gate's night is dark): flat ambient light of this colour.")]
        [SerializeField] private Color ambient = new(0.5f, 0.52f, 0.62f);
        [SerializeField] private TMP_FontAsset font;

        [Header("Effects and sounds")]
        [Tooltip("The big smoke where the pot breaks, round the player, this size.")]
        [SerializeField] private GameObject bigSmoke;
        [Min(0.01f)] [SerializeField] private float bigSmokeSize = 3f;
        [Tooltip("Seconds from the pot's break starting (it swells first) to the big smoke, and from the smoke to the fade.")]
        [Min(0f)] [SerializeField] private float smokeAfter = 1.9f;
        [Min(0f)] [SerializeField] private float leaveAfterSmoke = 1.3f;
        [Tooltip("What a won seed piece looks like (a Seed_* prefab: it only shows).")]
        [SerializeField] private GameObject piece;
        [SerializeField] private GameObject pieceEffect;
        [Tooltip("Fireworks for a win (Prefabs/Light/Firework_Win).")]
        [SerializeField] private GameObject winEffect;
        [SerializeField] private AudioClip song;
        [Range(0f, 1f)] [SerializeField] private float songVolume = 0.55f;
        [SerializeField] private AudioClip countSound;
        [SerializeField] private AudioClip goSound;
        [SerializeField] private AudioClip splitSound;
        [SerializeField] private AudioClip pieceSound;
        [SerializeField] private AudioClip winSound;

        /// <summary>The stage now (one at a time).</summary>
        public static ShootingSlimesStage Running { get; private set; }

        /// <summary>Raised when it's over and the player is back: the stage, the seed pieces it gave (0 = none).</summary>
        public static event Action<ShootingSlimesStage, int> Ended;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Running = null;

        /// <summary>The Hard bow was taken.</summary>
        public bool Hard { get; private set; }
        /// <summary>A bow was taken (the round started).</summary>
        public bool Picked { get; private set; }
        /// <summary>Seconds of the round gone (only while the player is up).</summary>
        public float Elapsed { get; private set; }
        /// <summary>Survived to the end.</summary>
        public bool Won { get; private set; }
        /// <summary>The seed pieces given.</summary>
        public int PiecesWon { get; private set; }
        /// <summary>Big slimes on the field now.</summary>
        public int Giants => giants.Count;
        /// <summary>Flying slimes out now.</summary>
        public int SlimesOut => CountOut();
        /// <summary>Flying slimes that slammed into the face, and that were popped by the player.</summary>
        public int FaceHits { get; private set; }
        /// <summary>Flying slimes spat, and shots stopped by an arrow into the mouth.</summary>
        public int Shots { get; private set; }
        public int Interrupts { get; private set; }
        /// <summary>Big slimes with a shot on its way now.</summary>
        public int Telling
        {
            get
            {
                int n = 0;
                foreach (var t in tells) if (t != null && t.Active) n++;
                return n;
            }
        }

        private GameObject seedPrefab;
        private Vector3 seedSpot;
        private Vector3 smokeAt;
        private XROrigin origin;
        private Transform head;
        private Vector3 returnSpot;
        private float returnYaw;
        private bool away;
        private bool leaving;
        private readonly List<GiantSlime> giants = new();
        private readonly List<float> nextSpit = new();
        // Each big slime's shot under way (Stage Trials > Slimes; null: it spits at once, as before).
        private readonly List<SpitTell> tells = new();
        private readonly List<SlimeBomber> sent = new();
        private readonly List<GameObject> frozen = new();
        private AudioSource music;
        private RectTransform sign;
        private TMP_Text signText;
        private readonly List<RectTransform> labels = new();
        private GameObject floor;
        private GameObject skyMade;
        private Light stageLight;
        private HutongGames.PlayMaker.FsmFloat playerHealth;
        // The world's look while here, put back after.
        private float fogStartWas, fogEndWas;
        private UnityEngine.Rendering.AmbientMode ambientModeWas;
        private Color ambientWas;
        private bool lookSet;
        private TeleportationProvider teleport;
        private GameObject teleportRay;
        private bool teleportWas, rayWas;

        /// <summary>
        /// Builds the stage at At (under Currently Spawned Stuffs) and starts it: the big smoke at Smoke At (the pot) a
        /// moment later, then the player goes. Seed and Seed Spot: The_Seed dropped there (Gate Exit) once they're back.
        /// Null if one is already running.
        /// </summary>
        public static ShootingSlimesStage StartStage(ShootingSlimesStage prefab, Vector3 at, GameObject seed, Vector3 seedSpot, Vector3 smokeAt)
        {
            if (prefab == null || Running != null) return null;
            var holder = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            var made = Instantiate(prefab, at, Quaternion.identity, holder != null && holder.Value != null ? holder.Value.transform : null);
            made.seedPrefab = seed;
            made.seedSpot = seedSpot;
            made.smokeAt = smokeAt;
            Running = made;
            return made;
        }

        private void Awake()
        {
            // Hidden until the player comes (the bows too: a stand makes its bow when it's on).
            if (easyStand != null) easyStand.gameObject.SetActive(false);
            if (hardStand != null) hardStand.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (Running == null) Running = this;
            SlimeBomber.FaceHit += OnFaceHit;
            LightArrow.HitAt += OnArrowHit;
            StartCoroutine(Play());
        }

        private void OnDestroy()
        {
            Game.Runner.WorldEdgeHold.Release(this);
            SlimeBomber.FaceHit -= OnFaceHit;
            LightArrow.HitAt -= OnArrowHit;
            FallOutOfWorld.Fell -= OnFell;
            if (away)
            {
                // Destroyed while the player is still here: Currently Spawned Stuffs is being cleared (a Game Over), and the
                // yard creatures this stage switched off go with it. Switching them back on now is an error ("can not be
                // made active when they are being destroyed", gates check 2026-12-10), so they are left off.
                frozen.Clear();
                Restore();
                // Cleared while the player was here (not a Game Over's new run, which places them itself): back to the yard.
                if (head != null && (head.position - transform.position).magnitude < 60f) MovePlayer(returnSpot, returnYaw);
            }
            if (Running == this) Running = null;
        }

        // ------------------------------------------------------------------ the flow

        private IEnumerator Play()
        {
            origin = FindAnyObjectByType<XROrigin>();
            head = Camera.main != null ? Camera.main.transform : null;
            // The pot swells and breaks: a big smoke over it and round the player.
            yield return new WaitForSeconds(smokeAfter);
            BigSmoke(smokeAt);
            if (head != null) BigSmoke(HeadFloor() + Vector3.up * 0.8f);
            ViewShake.Send(ViewShake.Med);
            yield return new WaitForSeconds(leaveAfterSmoke);
            while (PlayerDown() || GateExit.Paused()) yield return null;

            var fade = HeadsetFade.Find();
            if (fade != null) fade.FadeOut(0.5f);
            yield return new WaitForSeconds(0.6f);
            returnSpot = HeadFloor();
            returnYaw = HeadYaw();
            away = true;
            gameObject.AddComponent<Game.Leveling.SpecialStageStats>();
            Freeze(true);
            Teleporting(false);
            Look(true);
            BuildFloor();
            if (sky != null) skyMade = Instantiate(sky, transform.position, Quaternion.identity, transform);
            var spot = startSpot != null ? startSpot : transform;
            // Far out from the world's middle: the sky's FIREKILL sphere (75 m) is held open meanwhile.
            Game.Runner.WorldEdgeHold.Hold(this);
            MovePlayer(spot.position, spot.eulerAngles.y);
            FallOutOfWorld.ReturnSpot = spot.position;
            FallOutOfWorld.ReturnYaw = spot.eulerAngles.y;
            FallOutOfWorld.Fell += OnFell;
            MakeSign();
            ShowBows();
            if (fade != null) fade.FadeIn(0.8f);
            Debug.Log("[Shooting Slimes] The player is here: pick a bow.", this);

            // Pick a bow: the first taken.
            Status("SHOOTING SLIMES\n<size=70%>Take a bow to start</size>");
            while (!Picked)
            {
                if (Taken(easyStand)) Pick(false);
                else if (Taken(hardStand)) Pick(true);
                yield return null;
            }

            // 3, 2, 1, GO.
            for (int i = 3; i >= 1; i--)
            {
                Status((Hard ? "HARD" : "EASY") + "\n" + i);
                PlayAt(countSound, head != null ? head.position : transform.position, 0.8f);
                yield return new WaitForSeconds(1f);
            }
            Status("SURVIVE!");
            PlayAt(goSound, head != null ? head.position : transform.position, 0.9f);
            StartSong();
            StageLog.Begin(this, "Shooting Slimes", Hard ? "Hard" : "Easy");

            // The first big slime falls out of the sky in front.
            var first = MakeGiant(GroundSpot(RingSpot(0f, true)));
            if (first != null) StartCoroutine(FirstDrop(first));

            int split = 0;
            bool wasDown = false;
            while (Elapsed < roundSeconds)
            {
                bool down = PlayerDown();
                if (down && !wasDown)
                {
                    PopAll();
                    NoShots();
                }
                wasDown = down;
                if (!down && !GateExit.Paused())
                {
                    Elapsed += Time.deltaTime;
                    while (split < moreGiantsAt.Length && Elapsed >= moreGiantsAt[split])
                    {
                        Split();
                        split++;
                    }
                    Spits();
                }
                Status("SURVIVE!  " + Mathf.CeilToInt(Mathf.Max(0f, roundSeconds - Elapsed)) + "\n<size=60%>" + (Hard ? "HARD" : "EASY") +
                       "  -  big slimes " + giants.Count + "</size>");
                yield return null;
            }

            // Survived: every big slime gives its pieces.
            Won = true;
            PopAll();
            NoShots();
            StageLog.Count("shots", Shots);
            StageLog.Count("stopped", Interrupts);
            StageLog.Count("face hits", FaceHits);
            StageLog.Count("pieces", (Hard ? hardPieces : easyPieces) * giants.Count);
            StageLog.End("won");
            FadeSong(2f);
            PlayAt(winSound, head != null ? head.position : transform.position, 1f);
            if (winEffect != null && head != null)
            {
                var fw = Instantiate(winEffect, HeadFloor() + Flat(head.forward).normalized * 4f + Vector3.up * 1f, Quaternion.identity, transform);
                Destroy(fw, 8f);
            }
            int each = Hard ? hardPieces : easyPieces;
            Status("YOU MADE IT!");
            yield return new WaitForSeconds(1f);
            int total = 0;
            foreach (var g in giants) if (g != null) total += each;
            foreach (var g in giants.ToArray())
            {
                if (g == null) continue;
                yield return PiecesFrom(g, each);
            }
            // Every flight in (each takes about a second).
            for (float t = 0f; PiecesWon < total && t < 4f; t += Time.deltaTime) yield return null;
            PiecesWon = total;
            if (total > 0)
                HutongGames.PlayMaker.Actions.SeedsIntoSoil.AddBonusPieces(total, "Shooting Slimes (" + (Hard ? "Hard" : "Easy") + ")");
            Status("YOU MADE IT!\n<size=70%>+" + PiecesWon + " pieces of the Seed</size>");
            Debug.Log($"[Shooting Slimes] Won ({(Hard ? "Hard" : "Easy")}): {PiecesWon} seed pieces, {FaceHits} slams on the face.", this);
            foreach (var g in giants) if (g != null) StartCoroutine(g.Leave());
            giants.Clear();
            yield return new WaitForSeconds(3f);
            yield return Leave();
        }

        private IEnumerator FirstDrop(GiantSlime g)
        {
            var spot = g.transform.position;
            yield return g.DropAt(spot, dropHeight, dropSeconds, () =>
            {
                ViewShake.Send(ViewShake.Big);
                BigSmoke(spot);
            });
            yield return new WaitForSeconds(0.6f);
            StartCoroutine(GiantLife(g));
        }

        // A big slime's life: hops to a new spot round the player, sits a while, again.
        private IEnumerator GiantLife(GiantSlime g)
        {
            int index = giants.IndexOf(g);
            if (index >= 0) nextSpit[index] = Elapsed + firstSpitAfter;
            var tell = index >= 0 ? tells[index] : null;
            while (g != null && !Won && !leaving)
            {
                yield return g.RunTo(GroundSpot(RingSpot(Random.Range(-110f, 110f), false)));
                if (tell != null) tell.Sitting = true;
                yield return new WaitForSeconds(Random.Range(sitBetween.x, sitBetween.y));
                // It stays while its mouth is open (a shot on its way), and while it swallows one.
                while (tell != null && tell.Busy && !Won) yield return null;
                if (tell != null) tell.Sitting = false;
            }
        }

        // One more big slime: one of them splits in two.
        private void Split()
        {
            GiantSlime from = null;
            foreach (var g in giants) if (g != null) { from = g; }
            var at = from != null ? from.transform.position : GroundSpot(RingSpot(0f, true));
            if (from != null) from.Kick(1.2f);
            if (splitEffect != null) EffectPool.Play(splitEffect, at + Vector3.up * giantSize * 0.4f, splitEffectSize * giantSize);
            PlayAt(splitSound, at, 1f);
            ViewShake.Near(at, 6f, 16f);
            var made = MakeGiant(at);
            if (made == null) return;
            made.Kick(1.2f);
            StartCoroutine(GiantLife(made));
            Debug.Log($"[Shooting Slimes] {Elapsed:0} s: a big slime splits ({giants.Count} now).", this);
        }

        private GiantSlime MakeGiant(Vector3 at)
        {
            if (giant == null) return null;
            var face = head != null ? Flat(head.position - at) : Vector3.forward;
            var made = Instantiate(giant, at, Quaternion.LookRotation(face.sqrMagnitude > 0.001f ? face.normalized : Vector3.forward), transform);
            made.transform.localScale = Vector3.one * giantSize;
            made.FaceTarget = head;
            made.Unbreakable = true;
            giants.Add(made);
            nextSpit.Add(float.MaxValue);
            tells.Add(SpitTell.Make(made));
            return made;
        }

        // Each big slime spits on its own clock, while it has fewer than its share out.
        private void Spits()
        {
            float times = Hard ? hardTimes : 1f;
            int most = Mathf.Max(1, Mathf.RoundToInt(mostOutEach * times)) * Mathf.Max(1, giants.Count);
            for (int i = 0; i < giants.Count; i++)
            {
                var g = giants[i];
                var tell = tells[i];
                if (g != null && tell != null && tell.Busy)
                {
                    // Its shot is on its way: an arrow into the mouth stops it; else it comes, if there's still room for it.
                    if (tell.Active && Swallowed(tell)) Stopped(i);
                    else if (tell.Tick(Time.deltaTime) && CountOut() + Telling < most) Spit(g);
                    continue;
                }
                if (g == null || Elapsed < nextSpit[i]) continue;
                // (With the tell it waits till it sits: it can't be aimed at while it hops.)
                if (tell != null && !tell.Sitting) continue;
                nextSpit[i] = Elapsed + Random.Range(spitEvery.x, spitEvery.y) / times;
                // The ones on their way count too: the place is kept for them.
                if (CountOut() + Telling >= most) continue;
                if (tell != null) tell.Begin(Hard ? StageTrials.I.slimes.tellSeconds.y : StageTrials.I.slimes.tellSeconds.x);
                else Spit(g);
            }
        }

        // An arrow that flies into this open mouth now.
        private static bool Swallowed(SpitTell tell)
        {
            for (int i = LightArrow.Flying.Count - 1; i >= 0; i--)
            {
                var arrow = LightArrow.Flying[i];
                if (arrow == null || !tell.Takes(arrow.Was, arrow.transform.position)) continue;
                arrow.Swallow(arrow.transform.position);
                return true;
            }
            return false;
        }

        // One that hit the slime's face first, right in front of the mouth, counts too (its body is a box round it).
        private void OnArrowHit(LightArrow arrow, Vector3 at)
        {
            if (Won || leaving || PlayerDown() || GateExit.Paused()) return;
            for (int i = 0; i < tells.Count; i++)
            {
                if (giants.Count <= i || giants[i] == null || tells[i] == null || !tells[i].Active) continue;
                var way = (arrow.transform.position - arrow.Was).sqrMagnitude > 0.0001f ? (arrow.transform.position - arrow.Was).normalized : arrow.transform.forward;
                if (!tells[i].Takes(at, at + way * giants[i].Size * 0.6f)) continue;
                Stopped(i);
                return;
            }
        }

        // This shot is off, once: it gulps, and its next one comes later.
        private void Stopped(int i)
        {
            if (!tells[i].Stop()) return;
            Interrupts++;
            nextSpit[i] = Mathf.Max(nextSpit[i], Elapsed) + StageTrials.I.slimes.calmSeconds;
        }

        private void NoShots()
        {
            foreach (var t in tells) if (t != null) t.Cancel();
        }

        private void Spit(GiantSlime g)
        {
            if (bomber == null || head == null) return;
            Shots++;
            g.Spit();
            var mouth = g.Mouth;
            var made = Instantiate(bomber, mouth, Quaternion.identity, transform);
            var colour = slimeColours != null && slimeColours.Length > 0 ? slimeColours[Random.Range(0, slimeColours.Length)] : Color.green;
            var toPlayer = Flat(head.position - mouth);
            var push = (toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : g.transform.forward) * spitPush + Vector3.up * spitPush * 0.8f;
            made.Launch(colour, push);
            float floorY = startSpot != null ? startSpot.position.y : transform.position.y;
            made.Roam(Random.Range(roamSeconds.x, roamSeconds.y), Random.Range(roamRadius.x, roamRadius.y),
                Random.Range(roamHeight.x, roamHeight.y), floorY, hoverDistance);
            sent.Add(made);
        }

        private int CountOut()
        {
            int n = 0;
            for (int i = sent.Count - 1; i >= 0; i--)
            {
                if (sent[i] == null || sent[i].Gone) sent.RemoveAt(i);
                else n++;
            }
            return n;
        }

        private void PopAll()
        {
            foreach (var b in sent) if (b != null) b.PopAway();
            sent.Clear();
        }

        private void OnFaceHit(SlimeBomber who)
        {
            if (who != null && sent.Contains(who)) FaceHits++;
        }

        private void OnFell()
        {
            PopAll();
        }

        // The pieces come out of a big slime's mouth and fly into the player, one by one.
        private IEnumerator PiecesFrom(GiantSlime g, int count)
        {
            g.Kick(1f);
            g.OpenFor(0.4f * count + 0.6f);
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(PieceFlight(g.Mouth));
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(0.4f);
        }

        private IEnumerator PieceFlight(Vector3 from)
        {
            yield return BonusPieces.Fly(piece, from, transform, pieceEffect, pieceSound, () =>
            {
                PiecesWon++;
                Status(Practice.On ? "YOU MADE IT!" : "YOU MADE IT!\n<size=70%>+" + PiecesWon + " pieces of the Seed</size>");
            });
        }

        // Back to the yard: The_Seed drops where the pot stood and Gate Exit takes the player on.
        private IEnumerator Leave()
        {
            leaving = true;
            var fade = HeadsetFade.Find();
            if (fade != null) fade.FadeOut(0.5f);
            yield return new WaitForSeconds(0.6f);
            Restore();
            MovePlayer(returnSpot, returnYaw);
            away = false;
            if (fade != null) fade.FadeIn(0.8f);
            bool home = false;
            if (Game.Adventure.GateEnd.Asks)
            {
                var next = Game.Adventure.GateEnd.Answer.None;
                yield return Game.Adventure.GateEnd.Ask(0, Game.Adventure.GateEnd.Pieces(Game.Adventure.GateEnd.PathPieces), a => next = a);
                if (next == Game.Adventure.GateEnd.Answer.None) yield break;
                home = next == Game.Adventure.GateEnd.Answer.Home;
                if (home) Game.Adventure.GateEnd.GoHome();
            }
            if (home || Practice.On)
            {
                // Home from here, or a game outside the campaign: no seed, no rooftop.
                Ended?.Invoke(this, PiecesWon);
                if (Running == this) Running = null;
                Destroy(gameObject);
                yield break;
            }
            var end = new GameObject("Shooting Slimes Seed Exit");
            var holder = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            if (holder != null && holder.Value != null) end.transform.SetParent(holder.Value.transform, false);
            end.transform.position = seedSpot;
            GateExit.Begin(end, seedPrefab, seedSpot, "[Shooting Slimes]");
            Ended?.Invoke(this, PiecesWon);
            if (Running == this) Running = null;
            Destroy(gameObject);
        }

        // ------------------------------------------------------------------ the bows

        private void ShowBows()
        {
            if (easyStand != null) easyStand.gameObject.SetActive(true);
            if (hardStand != null) hardStand.gameObject.SetActive(true);
            bool fun = Practice.On;   // (no pieces outside the campaign)
            Label(easyStand, "EASY BOW" + (fun ? "" : "\n<size=70%>+" + easyPieces * (moreGiantsAt.Length + 1) + " pieces</size>"), new Color(0.55f, 1f, 0.55f));
            Label(hardStand, "HARD BOW\n<size=70%>x" + hardTimes.ToString("0.#") + " slimes" + (fun ? "" : "  +" + hardPieces * (moreGiantsAt.Length + 1) + " pieces") + "</size>",
                new Color(1f, 0.55f, 0.45f));
        }

        private static bool Taken(WeaponStand stand) => stand != null && stand.Weapon != null && stand.Weapon.isSelected;

        private void Pick(bool hard)
        {
            Picked = true;
            Hard = hard;
            var other = hard ? easyStand : hardStand;
            if (other != null) other.Retire();
            foreach (var label in labels) if (label != null) Destroy(label.gameObject);
            labels.Clear();
            Debug.Log("[Shooting Slimes] The " + (hard ? "HARD" : "EASY") + " bow is taken: the round starts.", this);
        }

        // ------------------------------------------------------------------ the place

        // A round floor of snow, its texture repeating every Floor Tile metres, that the player stands and falls on.
        private void BuildFloor()
        {
            const int sides = 48;
            var vertices = new Vector3[sides + 1];
            var uvs = new Vector2[sides + 1];
            var triangles = new int[sides * 3];
            vertices[0] = Vector3.zero;
            uvs[0] = Vector2.zero;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * floorRadius;
                vertices[i + 1] = p;
                uvs[i + 1] = new Vector2(p.x, p.z) / floorTile;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i == sides - 1 ? 1 : i + 2;
                triangles[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = "Shooting Slimes Floor" };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            floor = new GameObject("Floor");
            floor.transform.SetParent(transform, false);
            floor.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = floor.AddComponent<MeshRenderer>();
            if (floorMaterial != null) look.sharedMaterial = floorMaterial;
            floor.AddComponent<MeshCollider>().sharedMesh = mesh;
            var lightObject = new GameObject("Stage Light");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            stageLight = lightObject.AddComponent<Light>();
            stageLight.type = LightType.Directional;
            stageLight.color = new Color(0.85f, 0.88f, 1f);
            stageLight.intensity = 0.9f;
            stageLight.shadows = LightShadows.None;
        }

        private Vector3 RingSpot(float degreesFromAhead, bool near)
        {
            var spot = startSpot != null ? startSpot : transform;
            var ahead = head != null ? Flat(head.forward) : Flat(spot.forward);
            if (ahead.sqrMagnitude < 0.001f) ahead = Vector3.forward;
            var dir = Quaternion.AngleAxis(degreesFromAhead, Vector3.up) * ahead.normalized;
            float r = near ? giantRing.x : Random.Range(giantRing.x, giantRing.y);
            return spot.position + dir * r;
        }

        private Vector3 GroundSpot(Vector3 at)
        {
            float y = startSpot != null ? startSpot.position.y : transform.position.y;
            var flat = new Vector3(at.x - transform.position.x, 0f, at.z - transform.position.z);
            float most = floorRadius - 2f;
            if (flat.magnitude > most) flat = flat.normalized * most;
            return new Vector3(transform.position.x + flat.x, y, transform.position.z + flat.z);
        }

        private void MakeSign()
        {
            var spot = startSpot != null ? startSpot : transform;
            sign = WorldUI.CreatePanel("Shooting Slimes Sign", 620f, 200f, 0.005f, new Color(0.06f, 0.05f, 0.12f, 0.72f));
            sign.SetParent(transform, true);
            sign.position = spot.position + Flat(spot.forward).normalized * 4.5f + Vector3.up * 2.4f;
            sign.rotation = Quaternion.LookRotation(Flat(spot.forward).normalized);
            if (sign.TryGetComponent(out Canvas canvas)) canvas.sortingOrder = 5;
            var face = font != null ? font : TMP_Settings.defaultFontAsset;
            signText = WorldUI.CreateText("Text", sign, "", 64f, FontStyles.Normal, TextAlignmentOptions.Center, Color.white, face);
            WorldUI.Stretch(signText.rectTransform);
            signText.textWrappingMode = TextWrappingModes.NoWrap;
            signText.enableAutoSizing = true;
            signText.fontSizeMin = 20f;
            signText.fontSizeMax = 64f;
            signText.margin = new Vector4(14f, 6f, 14f, 6f);
        }

        private void Label(WeaponStand stand, string text, Color colour)
        {
            if (stand == null) return;
            var label = WorldUI.CreatePanel("Bow Label", 300f, 110f, 0.0022f, new Color(0.06f, 0.05f, 0.12f, 0.75f));
            label.SetParent(transform, true);
            var spot = startSpot != null ? startSpot : transform;
            label.position = stand.transform.position + Vector3.up * 0.42f;
            label.rotation = Quaternion.LookRotation(Flat(stand.transform.position - spot.position).sqrMagnitude > 0.01f
                ? Flat(stand.transform.position - spot.position).normalized
                : Flat(spot.forward).normalized);
            if (label.TryGetComponent(out Canvas canvas)) canvas.sortingOrder = 5;
            var face = font != null ? font : TMP_Settings.defaultFontAsset;
            var words = WorldUI.CreateText("Text", label, text, 48f, FontStyles.Normal, TextAlignmentOptions.Center, colour, face);
            WorldUI.Stretch(words.rectTransform);
            words.enableAutoSizing = true;
            words.fontSizeMin = 14f;
            words.fontSizeMax = 48f;
            words.margin = new Vector4(8f, 4f, 8f, 4f);
            labels.Add(label);
        }

        private void Status(string text)
        {
            if (signText != null && signText.text != text) signText.text = text;
        }

        private void BigSmoke(Vector3 at)
        {
            if (bigSmoke != null) EffectPool.Play(bigSmoke, at, bigSmokeSize);
        }

        private void StartSong()
        {
            if (song == null) return;
            music = gameObject.AddComponent<AudioSource>();
            music.clip = song;
            music.loop = true;
            music.spatialBlend = 0f;
            music.volume = songVolume;
            music.Play();
        }

        private void FadeSong(float seconds)
        {
            if (music != null) StartCoroutine(FadeOutSong(seconds));
        }

        private IEnumerator FadeOutSong(float seconds)
        {
            float from = music.volume;
            for (float t = 0f; t < seconds && music != null; t += Time.deltaTime)
            {
                music.volume = Mathf.Lerp(from, 0f, t / seconds);
                yield return null;
            }
            if (music != null) music.Stop();
        }

        // ------------------------------------------------------------------ the player and the world

        private void Restore()
        {
            Game.Runner.WorldEdgeHold.Release(this);   // (it closes once the player is back inside)
            FallOutOfWorld.Fell -= OnFell;
            NoShots();
            var spot = startSpot != null ? startSpot : transform;
            if (FallOutOfWorld.ReturnSpot.HasValue && (FallOutOfWorld.ReturnSpot.Value - spot.position).sqrMagnitude < 0.01f)
                FallOutOfWorld.ReturnSpot = null;
            PopAll();
            if (music != null) music.Stop();
            Look(false);
            Teleporting(true);
            Freeze(false);
            if (stageLight != null) stageLight.enabled = false;
            if (TryGetComponent(out Game.Leveling.SpecialStageStats stats)) stats.enabled = false;
        }

        private void Look(bool on)
        {
            if (on)
            {
                fogStartWas = RenderSettings.fogStartDistance;
                fogEndWas = RenderSettings.fogEndDistance;
                ambientModeWas = RenderSettings.ambientMode;
                ambientWas = RenderSettings.ambientLight;
                RenderSettings.fogStartDistance = fog.x;
                RenderSettings.fogEndDistance = fog.y;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = ambient;
                lookSet = true;
                return;
            }
            if (!lookSet) return;
            RenderSettings.fogStartDistance = fogStartWas;
            RenderSettings.fogEndDistance = fogEndWas;
            RenderSettings.ambientMode = ambientModeWas;
            RenderSettings.ambientLight = ambientWas;
            lookSet = false;
        }

        // The yard's creatures, spawners and music pause while the player is away (as Special Stage 3).
        private void Freeze(bool on)
        {
            if (on)
            {
                frozen.Clear();
                var holder = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
                var spawned = holder != null && holder.Value != null ? holder.Value.transform : null;
                if (spawned == null) return;
                var seen = new HashSet<GameObject>();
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
                Transform ray = null;
                foreach (var t in origin.GetComponentsInChildren<Transform>(true)) if (t.name == "Teleport Interactor") { ray = t; break; }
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

        // The player is down: health out, the lucky coins under way, or getting back up from a revive.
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

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        private static void PlayAt(AudioClip clip, Vector3 at, float volume)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, at, volume);
        }

        // ------------------------------------------------------------------ tests

        /// <summary>Test: takes a bow as if the player did (true = the Hard one).</summary>
        public void TestPick(bool hard)
        {
            if (!Picked) Pick(hard);
        }

        /// <summary>Test: jumps the round's clock on (seconds).</summary>
        public void TestSkip(float seconds) => Elapsed += seconds;
    }
}
