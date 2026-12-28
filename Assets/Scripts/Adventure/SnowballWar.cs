using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Weapons;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Adventure
{
    /// <summary>
    /// Living Room: a snowball fight (plan/game/429-Hunt-Plan-Final.md, Step 3A, 2026-12-28; in Return To Sender's place, the
    /// variant is still "living.return"). Snowmen, or pumpkin men on Halloween, hide behind the room's own furniture, peek, wave
    /// a ball and throw it at the Knight. Anything of the player's knocks one out: a fist, a weapon, a thrown book, a chair, a
    /// ball caught or knocked back. Their cover breaks or is taken away: they stand there embarrassed, then look for another.
    /// All out: the laughing head comes out dizzy, as after every encounter.
    /// - One scheduler for all of them: never two balls closer than the level's gap, never more than two in the air.
    /// - A ball is aimed at the player's head as it leaves and then keeps its way: a step aside is enough. A duck too.
    /// - Nothing here is an enemy of the room: no kills, no loot, no bug counted. What it makes is gone with it.
    /// </summary>
    public class SnowballWar : Encounter
    {
        public enum State { Down, Peek, WindUp, Open, CaughtOut, Dizzy, Out }

        /// <summary>One of them. It keeps its health when it changes places; only a hit of the player's takes it out.</summary>
        public class Thrower
        {
            public int number, health = 1;
            public State state;
            public float since, until, launchAt, outOfView, blocked;
            public Transform root, head, body, hat, helmet;
            public SphereCollider headBall;
            public CapsuleCollider bodyBall;
            public ThrowAssistTarget aim;
            public HitTarget target;
            public Cover cover;
            public Stance stance;
            // 0: down behind it, 1: all out.
            public float shown;
            public int throws, misses;
            public float placedAt;
            public bool feinted, big, intro, joke;
            public WarBall ball;
            public Transform book;
            public Vector3 HeadAt => headBall != null ? headBall.bounds.center : root.position + Vector3.up;
            public bool Up => state != State.Out;
        }

        /// <summary>A piece of furniture to hide behind.</summary>
        public class Cover
        {
            public Transform thing;
            public Bounds box;
            public Vector3 pos;
            public Quaternion turn;
            public EnemyHitDamage hits;
            public XRGrabInteractable grab;
            public Thrower by;
            public float usedAt = -100f;
            public bool light;
            public bool Gone => thing == null || !thing.gameObject.activeInHierarchy || (hits != null && hits.IsDead) || (grab != null && grab.isSelected);
            public bool Moved => (thing.position - pos).sqrMagnitude > 0.12f || Quaternion.Angle(thing.rotation, turn) > 30f;
        }

        /// <summary>Where it stands, down and out: over the top of its cover, or beside it.</summary>
        public struct Stance
        {
            public Vector3 down, up;
            public float downHigh, upHigh;
        }

        private const float HeadRadius = 0.17f, LeastBody = 0.12f;

        private HuntSettings.War war;
        private HuntSettings.WarLevel row;
        private readonly List<Thrower> throwers = new();
        private readonly List<Cover> covers = new();
        private readonly List<WarBall> balls = new();
        private readonly List<GameObject> books = new();
        private static readonly Collider[] found = new Collider[256];
        private static readonly RaycastHit[] rays = new RaycastHit[24];
        private Transform player;
        private GameHud board;
        private int sent, bucketsLeft, bigLeft, lastSide;
        private float noPlaceSince = -1f;
        private float nextLaunch, nextComes, stepAt, hurtAt = -100f, hurtBefore = -100f, nothingNearAt, checkNearAt, laughAt;
        private Vector3 lastOut;
        private bool readied;

        // ---- for the tests and the bot
        public IReadOnlyList<Thrower> Throwers => throwers;
        public IReadOnlyList<WarBall> Balls => balls;
        public IReadOnlyList<Cover> Covers => covers;
        public int Level { get; private set; }
        public int Waiting => Goal - sent;
        public int Launched { get; private set; }
        public int HitsOnPlayer { get; private set; }
        public int MostUp { get; private set; }
        public int MostInAir { get; private set; }
        public float LeastGap { get; private set; } = float.MaxValue;
        public GameHud Board => board;
        private float lastLaunch = -100f;

        /// <summary>Balls of theirs in the air now.</summary>
        public int InAir { get { int n = 0; foreach (var b in balls) if (b != null && b.Hostile) n++; return n; } }

        protected override Vector3 OutAt() => Clear(lastOut == default ? Feet + Ahead * 2f : new Vector3(lastOut.x, 0f, lastOut.z), 0.4f);

        protected override IEnumerator Play()
        {
            war = HuntSettings.I != null ? HuntSettings.I.war : null;
            if (war == null || war.ball == null || war.heads.Length == 0)
            {
                GiveUp("no Hunt And War settings");
                yield break;
            }
            Level = GreenChallenge.Now;
            row = war.Level(Level);
            Goal = Mathf.Max(1, row.throwers);
            bucketsLeft = row.buckets;
            bigLeft = row.bigBalls;
            var rig = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            player = rig != null ? rig.transform : Camera.main != null ? Camera.main.transform.root : null;
            LookForCovers();
            Debug.Log($"[Snowball War] {row.name}: {Goal} throwers, {row.atOnce} at once, {covers.Count} pieces of furniture to hide behind.");
            board = GameHud.Open(Variant.title, "LEFT", clock: false, lines: 0, size: 1.1f);
            board.At(BoardAt());
            board.Count(Goal);
            Ready();
            stepAt = Time.time;
            nextLaunch = Time.time;
            while (Done < Goal)
            {
                Come();
                for (int i = throwers.Count - 1; i >= 0; i--) Go(throwers[i]);
                Help();
                Tidy();
                Counted();
                yield return null;
            }
            // The last one is out: nothing of theirs is thrown or flies any more.
            foreach (var b in balls) if (b != null && (!b.IsPlayers || b.Hanging)) b.Crumble();
            foreach (var b in books) if (b != null && b.TryGetComponent(out HangsInReach hangs)) hangs.LetFall();
            yield return new WaitForSeconds(0.6f);
            if (board != null) board.Close();
            board = null;
        }

        protected override void Update()
        {
            // (Its own clock instead of the encounters' one: a long fight that goes on isn't stuck.)
            if (Over || Won || GaveUp || stepAt <= 0f) { if (stepAt <= 0f) base.Update(); return; }
            Game.Enemies.BoxBomb.RestAll(0.5f);
            Game.Rooms.BugHorde.RestAll(0.5f);
            if (Time.time - stepAt < war.mostQuietSeconds) return;
            StopAllCoroutines();
            GiveUp($"{Done} of {Goal}, nobody knocked out for {war.mostQuietSeconds:0} s");
        }

        private void Counted()
        {
            int up = 0;
            foreach (var t in throwers) if (t.Up) up++;
            MostUp = Mathf.Max(MostUp, up);
            MostInAir = Mathf.Max(MostInAir, InAir);
        }

        // In front of the player, over the furniture.
        private Vector3 BoardAt()
        {
            var look = Ahead;
            float far = 3.4f;
            float most = Half - 0.35f;
            while (far > 1.6f && (Mathf.Abs((Feet + look * far).x) > most || Mathf.Abs((Feet + look * far).z) > most)) far -= 0.2f;
            return Feet + look * far + Vector3.up * (Mathf.Max(1.1f, Eyes.y) + 0.75f);
        }

        // ------------------------------------------------------------------------------------------------ who comes

        private void Come()
        {
            int up = 0;
            foreach (var t in throwers) if (t.Up) up++;
            // (The first one is alone till he has thrown once, or is out.)
            int most = Done == 0 && (throwers.Count == 0 || throwers[0].throws == 0) ? 1 : row.atOnce;
            if (up >= most || sent >= Goal || Time.time < nextComes) return;
            // (Nothing left to hide behind: after a moment he stands in the open, and the fight goes on.)
            bool open = noPlaceSince >= 0f && Time.time - noPlaceSince > (up == 0 ? 1.5f : 5f);
            var made = Make(sent, open);
            if (made == null)
            {
                if (noPlaceSince < 0f) noPlaceSince = Time.time;
                nextComes = Time.time + 0.5f;
                return;
            }
            noPlaceSince = -1f;
            sent++;
            nextComes = Time.time + war.nextSeconds;
        }

        private Thrower Make(int number, bool open)
        {
            var t = new Thrower { number = number, intro = number == 0 };
            // The one joke of the fight: the second one hides behind a tiny book, out in the open.
            t.joke = number == 1 && Goal >= 3 && war.books.Length > 0;
            if (!t.joke && !Settle(t, number == 0 ? war.firstAngle : war.throwAngle) && !(open && InTheOpen(t))) return null;
            if (t.joke && !InTheOpen(t)) return null;
            var root = new GameObject("Thrower " + (number + 1)).transform;
            root.SetParent(Things, false);
            t.root = root;
            root.position = t.stance.down;
            Turn(t, 1f);

            var bodyAt = new GameObject("Body").transform;
            bodyAt.SetParent(root, false);
            t.body = bodyAt;
            var ball = ModelLook.Make(war.ball, bodyAt, -1f, true);
            if (ball != null)
            {
                ball.Turn = 0f;
                // (One metre high: Pose stretches it from the floor up to the head.)
                float high = Mathf.Max(0.05f, BoundsOf(ball).size.y);
                ball.transform.localScale = new Vector3(0.36f / high, 1f / high, 0.36f / high) * ball.transform.localScale.x;
            }
            t.bodyBall = bodyAt.gameObject.AddComponent<CapsuleCollider>();
            t.bodyBall.radius = 0.16f;
            t.bodyBall.height = 1f;
            t.bodyBall.center = Vector3.up * 0.5f;

            var headAt = new GameObject("Head").transform;
            headAt.SetParent(root, false);
            t.head = headAt;
            var head = ModelLook.Make(war.heads[(number + Dice(war.heads.Length)) % war.heads.Length], headAt, -war.headScale, true);
            if (head != null)
            {
                head.Turn = 0f;
                t.hat = HatOf(head.transform);
            }
            t.headBall = headAt.gameObject.AddComponent<SphereCollider>();
            t.headBall.radius = HeadRadius;
            t.headBall.center = Vector3.up * HeadRadius;
            if (bucketsLeft > 0 && number >= Mathf.Min(2, Goal - 1))
            {
                bucketsLeft--;
                t.health = 2;
                var helmet = ModelLook.Make(war.bucket, headAt, HeadRadius * 2.35f);
                if (helmet != null)
                {
                    helmet.Turn = 0f;
                    helmet.transform.localPosition = Vector3.up * (HeadRadius * 1.75f);
                    helmet.transform.localRotation = Quaternion.Euler(172f, 20f, 6f);
                    t.helmet = helmet.transform;
                    if (t.hat != null) t.hat.gameObject.SetActive(false);
                }
            }
            t.target = HitTarget.Make(root.gameObject, hit => Struck(t, hit));
            t.aim = headAt.gameObject.AddComponent<ThrowAssistTarget>();
            t.aim.enabled = false;
            if (t.joke)
            {
                var book = ModelLook.Make(war.books[0], root, -0.55f);
                if (book != null)
                {
                    book.Turn = 0f;
                    t.book = book.transform;
                }
            }
            throwers.Add(t);
            t.placedAt = Time.time;
            t.shown = t.joke ? 1f : 0f;
            Pose(t);
            Puff(root.position + Vector3.up * 0.25f, 0.6f);
            To(t, State.Peek, 0f);
            if (t.intro || t.joke) Sound(Laugh(), t.HeadAt, 0.9f);
            return t;
        }

        // The part that isn't the head or the face.
        private static Transform HatOf(Transform head)
        {
            foreach (Transform part in head)
            {
                string n = part.name.ToLowerInvariant();
                if (n.Contains("hat") || n.Contains("beanie") || n.Contains("mask")) return part;
            }
            return null;
        }

        // ------------------------------------------------------------------------------------------------ what one does

        private void To(Thrower t, State state, float seconds)
        {
            t.state = state;
            t.since = Time.time;
            t.until = Time.time + seconds;
        }

        private bool Hard => (Time.time - hurtBefore < 14f && hurtAt > hurtBefore) || Time.time - stepAt > 20f;
        private float Gap => row.gap * (Hard ? war.easier : 1f);

        private void Go(Thrower t)
        {
            if (!t.Up || t.root == null) return;
            // Its cover is gone, or was carried off: out in the open, embarrassed.
            if (t.cover != null && t.state != State.CaughtOut && (t.cover.Gone || t.cover.Moved)) CaughtOut(t);
            float to = t.state switch
            {
                State.Down => 0f,
                State.Peek => t.joke ? 1f : 0.62f,
                _ => 1f,
            };
            // (Down: from where the player is now, he goes round his cover.)
            if (t.state == State.Down && t.cover != null && t.shown < 0.1f && StanceAt(t.cover, out var now, false)) t.stance = now;
            t.shown = Mathf.MoveTowards(t.shown, to, Time.deltaTime * (to < t.shown ? 5f : 3.2f));
            Turn(t, 9f * Time.deltaTime);
            Pose(t);
            if (t.aim.enabled != t.shown > 0.45f) t.aim.enabled = t.shown > 0.45f;
            switch (t.state)
            {
                case State.Down:
                    if (Time.time < t.until) return;
                    // (Up there for long and never hit: something may lie in the player's way. Somewhere else, then.)
                    if (t.cover != null && Time.time - t.placedAt > 16f) { t.placedAt = Time.time; if (Move(t)) return; }
                    if (t.misses > 0 && row.moves && t.cover != null) { t.misses = 0; if (Move(t)) return; }
                    if (t.cover != null && !Seen(t.stance.up + Vector3.up * (t.stance.upHigh + HeadRadius), t)) { if (Move(t)) return; }
                    To(t, State.Peek, war.peekSeconds);
                    return;
                case State.Peek:
                    Peek(t);
                    return;
                case State.WindUp:
                    WindUp(t);
                    return;
                case State.Open:
                    if (Time.time < t.until) return;
                    To(t, State.Down, war.downSeconds * Dice(0.85f, 1.2f));
                    return;
                case State.CaughtOut:
                    if (Time.time < t.until) return;
                    if (!Move(t)) InTheOpen(t);
                    return;
                case State.Dizzy:
                    if (Time.time < t.until) return;
                    To(t, State.Down, 0.4f);
                    return;
            }
        }

        private void Peek(Thrower t)
        {
            if (Time.time < t.since + (t.intro && t.throws == 0 ? 1.8f : t.joke && t.throws == 0 ? 1.6f : war.peekSeconds)) return;
            // Never from behind, or out of the player's sight: he laughs till he's looked at, then comes round.
            if (!InView(t.HeadAt, war.throwAngle))
            {
                t.outOfView += Time.deltaTime;
                if (Time.time > laughAt) { laughAt = Time.time + 4f; Sound(Laugh(), t.HeadAt, 1f); }
                if (t.outOfView > 5f) { t.outOfView = 0f; Move(t); }
                return;
            }
            t.outOfView = 0f;
            if (Game.Enemies.BoxBomb.IsPlayerDown || Time.time < hurtAt + war.mercySeconds) return;
            bool big = bigLeft > 0 && Done >= 2 && !t.feinted;
            float wind = WindOf(t) * (big ? 1.7f : 1f);
            if (InAir >= 2 || Time.time + wind < nextLaunch) return;
            // (Nobody else winds up for a big one.)
            foreach (var other in throwers) if (other != t && other.state == State.WindUp && (big || other.big)) return;
            if (!WayFree(Hand(t), Aim(t, out _), t))
            {
                t.blocked += Time.deltaTime;
                if (t.blocked > 1.5f) { t.blocked = 0f; if (!Move(t)) To(t, State.Down, 0.8f); }
                return;
            }
            t.blocked = 0f;
            t.big = big;
            if (big) bigLeft--;
            t.launchAt = Time.time + wind;
            nextLaunch = t.launchAt + Gap;
            t.ball = Ball(big ? war.bigSize : war.ballSize);
            t.ball.Hold(t);
            To(t, State.WindUp, wind);
            if (t.throws == 0) Sound(Laugh(), t.HeadAt, 0.8f);
            else if (big) Sound(Laugh(), t.HeadAt, 1f, 0.75f);
        }

        // (The first throw of the whole fight: never quicker than this.)
        private float WindOf(Thrower t) => Mathf.Max(row.windUp, Launched == 0 ? 1.2f : 0f);

        private void WindUp(Thrower t)
        {
            float k = Mathf.Clamp01((Time.time - t.since) / Mathf.Max(0.05f, t.until - t.since));
            if (t.ball == null) { To(t, State.Open, 0.5f); return; }
            // It waves the ball, then draws it back.
            var hand = Hand(t);
            if (k < 0.7f) hand += Vector3.up * (0.06f * Mathf.Sin(Time.time * 14f));
            else hand += (t.root.position - Feet).normalized * (0.16f * (k - 0.7f) / 0.3f);
            t.ball.transform.position = hand;
            t.ball.transform.Rotate(0f, 240f * Time.deltaTime, 0f);
            // (A slow frame never brings two closer than the level's gap.)
            // (Nor right after the player was hit: he waits, the ball drawn back.)
            if (k < 1f || (lastLaunch > 0f && Time.time < lastLaunch + row.gap) || Time.time < hurtAt + war.mercySeconds) return;
            var ball = t.ball;
            t.ball = null;
            if (!t.big && !t.intro && !t.feinted && row.feint > 0f && Dice(0f, 1f) < row.feint)
            {
                // Only pretended: the ball's dropped, and he finds that very funny.
                t.feinted = true;
                nextLaunch = Mathf.Min(nextLaunch, Time.time + Gap * 0.6f);
                ball.Crumble();
                Sound(Laugh(), t.HeadAt, 0.9f, 1.15f);
                To(t, State.Down, war.downSeconds);
                return;
            }
            t.feinted = false;
            Vector3 at = Aim(t, out bool harmless);
            float seconds = row.flight * (t.big ? 1.55f : 1f);
            ball.Launch(at, seconds, war.arc * (t.big ? 0.75f : 1f), harmless);
            Launched++;
            if (lastLaunch > 0f) LeastGap = Mathf.Min(LeastGap, Time.time - lastLaunch);
            lastLaunch = Time.time;
            t.throws++;
            t.big = false;
            Sound(war.throwSound, hand, 0.7f, Dice(0.95f, 1.1f));
            To(t, State.Open, war.openSeconds * (Hard ? 1.3f : 1f) * Dice(0.95f, 1.2f));
        }

        private Vector3 Hand(Thrower t)
        {
            var side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(Eyes - t.HeadAt, Vector3.up).normalized);
            float big = t.big ? war.bigSize : war.ballSize;
            return t.HeadAt + side * ((t.number % 2 == 0 ? 1f : -1f) * (HeadRadius + big * 0.45f)) + Vector3.up * (0.1f + big * 0.35f);
        }

        // At the player's face or chest as they are now. The very first ball only shows how it goes: it lands beside them.
        private Vector3 Aim(Thrower t, out bool harmless)
        {
            harmless = Launched == 0;
            var eyes = Eyes;
            if (!harmless) return eyes + Vector3.down * Dice(0.08f, 0.3f) + new Vector3(Dice(-war.off, war.off), 0f, Dice(-war.off, war.off));
            var way = Vector3.ProjectOnPlane(t.HeadAt - eyes, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, way) * (t.number % 2 == 0 ? 1f : -1f);
            var best = Feet + way * 0.7f + side * 0.85f;
            // (On a piece of furniture near there, if one is.)
            float near = 1.2f;
            foreach (var c in covers)
            {
                if (c.Gone || c == t.cover) continue;
                var p = c.box.center;
                var flat = Vector3.ProjectOnPlane(p - eyes, Vector3.up);
                if (Vector3.Dot(flat, way) < 0.2f || Vector3.Cross(way, flat).magnitude < 0.75f || flat.magnitude > 2.6f) continue;
                float d = Vector3.ProjectOnPlane(p - best, Vector3.up).magnitude;
                if (d >= near) continue;
                near = d;
                best = p;
            }
            return best;
        }

        private void CaughtOut(Thrower t)
        {
            if (t.ball != null) { t.ball.Crumble(); t.ball = null; }
            t.cover.by = null;
            t.cover = null;
            // (He stands where he was, all of him to be seen.)
            t.stance.down = t.stance.up;
            t.stance.downHigh = t.stance.upHigh = Mathf.Min(t.stance.upHigh, 0.75f);
            To(t, State.CaughtOut, war.caughtOutSeconds);
            Sound(war.bonkSound, t.HeadAt, 0.7f, 1.3f);
        }

        // To another hiding place, with what health is left. Never a win for anybody.
        private bool Move(Thrower t)
        {
            var was = t.cover;
            var from = t.root.position;
            if (!Settle(t, war.throwAngle)) return false;
            if (was != null && was != t.cover) was.by = null;
            if (t.ball != null) { t.ball.Crumble(); t.ball = null; }
            if (t.book != null) { Destroy(t.book.gameObject); t.book = null; }
            t.joke = false;
            Puff(from + Vector3.up * 0.3f, 0.5f);
            t.shown = 0f;
            t.root.position = t.stance.down;
            t.placedAt = Time.time;
            Turn(t, 1f);
            Pose(t);
            To(t, State.Down, 0.35f);
            return true;
        }

        private void Turn(Thrower t, float share)
        {
            var to = Vector3.ProjectOnPlane(Eyes - t.root.position, Vector3.up);
            if (to.sqrMagnitude < 0.01f) return;
            t.root.rotation = Quaternion.Slerp(t.root.rotation, Quaternion.LookRotation(to), Mathf.Clamp01(share));
        }

        private void Pose(Thrower t)
        {
            float k = Mathf.SmoothStep(0f, 1f, t.shown);
            var at = Vector3.Lerp(t.stance.down, t.stance.up, k);
            float high = Mathf.Lerp(t.stance.downHigh, t.stance.upHigh, k);
            float roll = 0f, bob = 0f;
            float s = Time.time - t.since;
            if (t.state == State.WindUp) roll = 9f * Mathf.Sin(Time.time * 14f);
            else if (t.state == State.CaughtOut) { at += t.root.right * (0.02f * Mathf.Sin(Time.time * 45f)); roll = 4f * Mathf.Sin(Time.time * 31f); }
            else if (t.state == State.Dizzy) roll = 22f * Mathf.Sin(Time.time * 7f);
            else if (t.state == State.Open) bob = 0.05f * Mathf.Abs(Mathf.Sin(s * 9f));
            else if (t.state == State.Peek) roll = 7f * Mathf.Sin(s * 3f);
            t.root.position = at;
            high = Mathf.Max(LeastBody, high + bob);
            t.body.localScale = new Vector3(1f, high + 0.05f, 1f);
            t.head.localPosition = Vector3.up * high;
            t.head.localRotation = Quaternion.Euler(0f, 0f, roll);
            if (t.book != null)
            {
                // The tiny book before his face; he looks out over it, and lowers it to throw.
                float hide = t.state == State.Peek ? 1f : t.state == State.Down ? 1f : 0f;
                var want = new Vector3(0f, high + HeadRadius * Mathf.Lerp(-0.6f, 0.75f + 0.25f * Mathf.Sin(s * 2.4f), hide), HeadRadius + 0.08f);
                t.book.localPosition = Vector3.Lerp(t.book.localPosition, want, 10f * Time.deltaTime);
                t.book.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
        }

        // ------------------------------------------------------------------------------------------------ hits

        private void Struck(Thrower t, HitTarget.Hit hit)
        {
            if (!t.Up || Won || GaveUp || Over) return;
            stepAt = Time.time;
            // (A ball of theirs that came back, a blast or a mighty blow: through the bucket at once.)
            bool mighty = hit.speed >= 9f || (hit.fist == null && hit.speed == 8f);
            foreach (var b in balls) mighty |= b != null && b.CameBack && (b.transform.position - t.HeadAt).sqrMagnitude < 0.5f;
            t.health -= mighty ? 2 : 1;
            if (t.health > 0)
            {
                Sound(war.bonkSound, t.HeadAt, 1f, 0.8f);
                LoseHelmet(t, hit.way);
                if (t.ball != null) { t.ball.Crumble(); t.ball = null; }
                To(t, State.Dizzy, 0.9f);
                return;
            }
            Down(t, hit.way);
        }

        private void LoseHelmet(Thrower t, Vector3 way)
        {
            if (t.helmet == null) return;
            var helmet = t.helmet;
            t.helmet = null;
            helmet.SetParent(Things, true);
            if (t.hat != null) t.hat.gameObject.SetActive(true);
            StartCoroutine(FlyOff(helmet, way, 2.6f, 1.1f));
        }

        private void Down(Thrower t, Vector3 way)
        {
            t.state = State.Out;
            if (t.cover != null) t.cover.by = null;
            t.cover = null;
            if (t.ball != null) { t.ball.Crumble(); t.ball = null; }
            t.target.enabled = false;
            t.aim.enabled = false;
            // (Asked now: a collider that's off has no place.)
            var headAt = t.HeadAt;
            t.headBall.enabled = t.bodyBall.enabled = false;
            throwers.Remove(t);
            lastOut = t.root.position;
            Done++;
            stepAt = Time.time;
            nextComes = Mathf.Max(nextComes, Time.time + war.nextSeconds);
            if (board != null) board.Count(Goal - Done);
            Sound(war.downSound, headAt, 1f, 0.9f + 0.35f * Done / Mathf.Max(1, Goal));
            if (t.helmet != null) LoseHelmet(t, way);
            if (t.book != null) { t.book.SetParent(Things, true); StartCoroutine(FlyOff(t.book, way, 2f, 0.8f)); }
            StartCoroutine(Tumble(t, way));
        }

        // The hat goes askew, then he goes over, head over heels, and is gone in a puff.
        private IEnumerator Tumble(Thrower t, Vector3 way)
        {
            if (t.hat != null)
            {
                var askew = t.hat.localRotation * Quaternion.Euler(0f, 0f, 38f);
                for (float s = 0f; s < 0.12f; s += Time.deltaTime)
                {
                    t.hat.localRotation = Quaternion.Slerp(t.hat.localRotation, askew, 0.4f);
                    yield return null;
                }
                t.hat.SetParent(Things, true);
                StartCoroutine(FlyOff(t.hat, way, 3f, 1f));
            }
            Puff(t.root.position + Vector3.up * 0.2f, 0.6f);
            if (t.body != null) t.body.gameObject.SetActive(false);
            if (t.head != null) yield return FlyOff(t.head, way, 2.4f, 1.6f);
            if (t.root != null) Destroy(t.root.gameObject);
        }

        private readonly List<Transform> flying = new();

        private IEnumerator FlyOff(Transform t, Vector3 way, float up, float along)
        {
            flying.Add(t);
            way.y = 0f;
            if (way.sqrMagnitude < 0.2f) way = Vector3.ProjectOnPlane(t.position - Eyes, Vector3.up);
            var speed = way.normalized * along + Vector3.up * up;
            var axis = Vector3.Cross(Vector3.up, way).normalized;
            for (float s = 0f; s < 1f && t != null && t.position.y > 0.04f; s += Time.deltaTime)
            {
                speed += Physics.gravity * Time.deltaTime;
                t.position += speed * Time.deltaTime;
                t.Rotate(axis, 540f * Time.deltaTime, Space.World);
                yield return null;
            }
            if (t == null) yield break;
            Puff(t.position + Vector3.up * 0.08f, 0.45f);
            Destroy(t.gameObject);
        }

        /// <summary>A ball of theirs got to the player.</summary>
        public void HitThePlayer(WarBall ball, Vector3 from)
        {
            if (LegendaryGear.TryBlock(from) || GuardShield.Up) return;
            HitsOnPlayer++;
            hurtBefore = hurtAt;
            hurtAt = Time.time;
            nextLaunch = Mathf.Max(nextLaunch, Time.time + war.mercySeconds);
            DefenceNow.Share(row.hurt);
            Blast.SendToPlayer(war.playerEvent);
            DamageVignette.HitFrom(from);
        }

        /// <summary>A ball of theirs hit one of them: he's dizzy a moment, no more.</summary>
        public void HitOwn(Collider part, WarBall ball)
        {
            foreach (var t in throwers)
            {
                if (!t.Up || (part != t.headBall && part != t.bodyBall)) continue;
                if (t.ball != null) { t.ball.Crumble(); t.ball = null; }
                To(t, State.Dizzy, 1f);
                Sound(war.bonkSound, t.HeadAt, 0.8f, 1.2f);
                return;
            }
        }

        /// <summary>It never got to the player: a miss of whoever threw it.</summary>
        public void Missed(Thrower by)
        {
            if (by != null && by.Up) by.misses++;
        }

        /// <summary>A caught ball the player threw hit something light one of them hides behind: it goes through.</summary>
        public void Through(Transform thing, Vector3 way)
        {
            foreach (var t in throwers)
            {
                if (!t.Up || t.cover == null || t.cover.thing != thing || !t.cover.light) continue;
                t.health = 0;
                Down(t, way);
                return;
            }
        }

        /// <summary>Who a ball knocked back flies at: roughly where the swing goes, or whoever threw it.</summary>
        public Thrower SentTo(Vector3 from, Vector3 swing, Thrower by)
        {
            Thrower best = null;
            float least = 60f;
            foreach (var t in throwers)
            {
                if (!t.Up) continue;
                float off = Vector3.Angle(Vector3.ProjectOnPlane(swing, Vector3.up), Vector3.ProjectOnPlane(t.HeadAt - from, Vector3.up)) - (t == by ? 20f : 0f) - (t.shown > 0.5f ? 10f : 0f);
                if (off >= least) continue;
                least = off;
                best = t;
            }
            return best;
        }

        // ------------------------------------------------------------------------------------------------ where they hide

        // The room's furniture as it stands now. Not each frame: as the fight begins, and when somebody needs a new place.
        private void LookForCovers()
        {
            var were = new Dictionary<Transform, Cover>();
            foreach (var c in covers) if (!c.Gone) were[c.thing] = c;
            covers.Clear();
            int n = Physics.OverlapBoxNonAlloc(Vector3.up * 1.2f, new Vector3(Half, 1.3f, Half), found, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            var boxes = new Dictionary<Rigidbody, Bounds>();
            for (int i = 0; i < n; i++)
            {
                var body = found[i].attachedRigidbody;
                if (body == null || (player != null && body.transform.IsChildOf(player)) || body.transform.IsChildOf(Things)) continue;
                if (boxes.TryGetValue(body, out var b)) { b.Encapsulate(found[i].bounds); boxes[body] = b; }
                else boxes[body] = found[i].bounds;
            }
            foreach (var pair in boxes)
            {
                var body = pair.Key;
                var box = pair.Value;
                float wide = Mathf.Max(box.size.x, box.size.z);
                if (box.size.y < 0.38f || wide < 0.34f || wide > 3.2f || box.max.y > 2.7f || box.min.y > 0.35f) continue;
                if (body.TryGetComponent(out Game.Enemies.SpiderBrain _) || body.TryGetComponent(out Game.PlayGround.RunAwayPumpkin _)) continue;
                if (!were.TryGetValue(body.transform, out var c)) c = new Cover { thing = body.transform };
                body.TryGetComponent(out c.hits);
                body.TryGetComponent(out c.grab);
                c.box = box;
                c.pos = body.transform.position;
                c.turn = body.transform.rotation;
                c.light = wide < 0.8f && box.size.y < 1.2f;
                covers.Add(c);
            }
        }

        // A place for him: seen from the player's eyes when he's out, hidden when he's down, his throw's way free.
        private bool Settle(Thrower t, float angle)
        {
            LookForCovers();
            Cover best = null;
            Stance at = default;
            float most = float.MinValue;
            var look = Ahead;
            foreach (var c in covers)
            {
                if (c.Gone || (c.by != null && c.by != t && c.by.Up) || (c == t.cover)) continue;
                var flat = Vector3.ProjectOnPlane(c.box.center - Eyes, Vector3.up);
                float off = Vector3.Angle(look, flat);
                if (off > angle || !StanceAt(c, out var stance, true)) continue;
                var up = stance.up + Vector3.up * (stance.upHigh + HeadRadius);
                float far = Vector3.ProjectOnPlane(up - Eyes, Vector3.up).magnitude;
                if (far < war.far.x || far > war.far.y) continue;
                bool close = false;
                foreach (var other in throwers) close |= other != t && other.Up && Vector3.ProjectOnPlane(other.root.position - stance.up, Vector3.up).sqrMagnitude < 0.8f;
                if (close || !Seen(up, t)) continue;
                int side = Vector3.Cross(look, flat).y > 0f ? 1 : -1;
                // Big things in the middle distance, not the ones just used, by turns left and right.
                float worth = Mathf.Min(1.2f, Mathf.Max(c.box.size.x, c.box.size.z)) - Mathf.Abs(far - 2.8f) * 0.3f - (t.intro ? off * 0.04f : 0f)
                              - Mathf.Max(0f, 8f - (Time.time - c.usedAt)) * 0.15f + (side != lastSide && !t.intro ? 0.35f : 0f) + (ThrowFree(up) ? 0f : -1.2f) + Dice(0f, 0.6f);
                if (worth <= most) continue;
                most = worth;
                best = c;
                at = stance;
            }
            if (best == null) return false;
            if (t.cover != null) t.cover.by = null;
            t.cover = best;
            best.by = t;
            best.usedAt = Time.time;
            t.stance = at;
            lastSide = Vector3.Cross(look, Vector3.ProjectOnPlane(best.box.center - Eyes, Vector3.up)).y > 0f ? 1 : -1;
            return true;
        }

        // Nothing left to hide behind (or the joke): on the floor before the player, and he fights on.
        private bool InTheOpen(Thrower t)
        {
            var look = Ahead;
            for (int i = 0; i < 10; i++)
            {
                float turn = (i % 2 == 0 ? 1f : -1f) * (12f + i * 6f) * (lastSide >= 0 ? -1f : 1f);
                float far = 2.6f - (i % 3) * 0.35f;
                var at = Feet + Quaternion.Euler(0f, turn, 0f) * look * far;
                float most = Half - 0.4f;
                if (Mathf.Abs(at.x) > most || Mathf.Abs(at.z) > most || !Free(at, 0.18f, 0.8f, 0.9f)) continue;
                if (!Seen(at + Vector3.up * 0.65f, t)) continue;
                bool close = false;
                foreach (var other in throwers) close |= other != t && other.Up && (other.root.position - at).sqrMagnitude < 0.6f;
                if (close) continue;
                if (t.cover != null) { t.cover.by = null; t.cover = null; }
                t.stance = new Stance { down = at, up = at, downHigh = t.joke ? 0.5f : 0.3f, upHigh = 0.5f };
                if (t.root != null)
                {
                    Puff(t.root.position + Vector3.up * 0.3f, 0.5f);
                    t.shown = 0f;
                    To(t, State.Down, 0.4f);
                }
                return true;
            }
            // (No free floor in sight: where he is.)
            if (t.root != null) To(t, State.Down, 0.6f);
            return false;
        }

        private bool StanceAt(Cover c, out Stance s, bool whole)
        {
            s = default;
            if (c.Gone) return false;
            var box = c.box;
            var way = Vector3.ProjectOnPlane(box.center - Eyes, Vector3.up);
            if (way.sqrMagnitude < 0.5f) return false;
            way.Normalize();
            var side = Vector3.Cross(Vector3.up, way);
            float deep = box.extents.x * Mathf.Abs(way.x) + box.extents.z * Mathf.Abs(way.z);
            float wide = box.extents.x * Mathf.Abs(side.x) + box.extents.z * Mathf.Abs(side.z);
            var middle = new Vector3(box.center.x, 0f, box.center.z);
            var behind = middle + way * (deep + HeadRadius + 0.05f);
            float top = box.max.y;
            float eyes = Mathf.Max(0.7f, Eyes.y);
            // Over the top, if the player sees over it (more so sitting: only as high as that needs).
            if (top <= Mathf.Min(1.35f, eyes + 0.35f))
            {
                s.down = s.up = behind;
                s.downHigh = Mathf.Max(LeastBody, top - HeadRadius * 2.4f);
                s.upHigh = Mathf.Max(top - HeadRadius * 0.35f, 0.4f);
                if (Good(s, c, whole)) return true;
            }
            // Beside it.
            foreach (float hand in new[] { Mathf.Sign(Vector3.Dot(side, Ahead) + 0.01f), -Mathf.Sign(Vector3.Dot(side, Ahead) + 0.01f) })
            {
                s.down = behind + side * (hand * Mathf.Max(0f, wide - HeadRadius));
                s.up = middle + way * (deep * 0.4f) + side * (hand * (wide + HeadRadius + 0.08f));
                float high = Mathf.Clamp(eyes * 0.62f, 0.45f, 0.95f);
                s.downHigh = Mathf.Min(high, Mathf.Max(LeastBody, top - HeadRadius * 2.2f));
                s.upHigh = high;
                if (Good(s, c, whole)) return true;
            }
            return false;
        }

        // Inside the room, and nothing else stands there.
        private bool Good(Stance s, Cover own, bool whole)
        {
            float most = Half - 0.28f;
            if (Mathf.Abs(s.down.x) > most || Mathf.Abs(s.down.z) > most || Mathf.Abs(s.up.x) > most || Mathf.Abs(s.up.z) > most) return false;
            return !whole || (Empty(s.up + Vector3.up * (s.upHigh + HeadRadius), HeadRadius * 0.85f, null) && Empty(s.down + Vector3.up * (s.downHigh + HeadRadius), HeadRadius * 0.7f, own));
        }

        private bool Empty(Vector3 at, float radius, Cover but)
        {
            int n = Physics.OverlapSphereNonAlloc(at, radius, found, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Counts(found[i], but)) return false;
            return true;
        }

        private bool Counts(Collider c, Cover but) =>
            !Mine(c) && !(but != null && but.thing != null && c.transform.IsChildOf(but.thing)) && !(c.attachedRigidbody != null && c.bounds.size.sqrMagnitude < 0.09f);

        // The player's own, or this fight's.
        private bool Mine(Collider c)
        {
            if (c.transform.IsChildOf(Things) || (player != null && c.transform.IsChildOf(player)) || Fist.IsFistBall(c)) return true;
            var grab = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<XRGrabInteractable>() : null;
            return grab != null && grab.isSelected;
        }

        /// <summary>The player can see this point.</summary>
        private bool Seen(Vector3 point, Thrower t)
        {
            var eyes = Eyes;
            var way = point - eyes;
            float far = way.magnitude;
            if (far < 0.3f) return true;
            int n = Physics.SphereCastNonAlloc(eyes, 0.05f, way / far, rays, far - HeadRadius, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Counts(rays[i].collider, null)) return false;
            return true;
        }

        // A low throw gets there too: nothing (books on the sofa) between the player's throwing hand and his face.
        private bool ThrowFree(Vector3 point)
        {
            var hand = Eyes + Vector3.down * 0.25f;
            var way = point - hand;
            float far = way.magnitude;
            if (far < 0.5f) return true;
            int n = Physics.SphereCastNonAlloc(hand, 0.07f, way / far, rays, far - HeadRadius, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Mine(rays[i].collider)) return false;
            return true;
        }

        private static bool InView(Vector3 point, float angle)
        {
            var cam = Camera.main;
            return cam == null || Vector3.Angle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), Vector3.ProjectOnPlane(point - cam.transform.position, Vector3.up)) <= angle;
        }

        // The ball's own way from his hand, a few points of it.
        private bool WayFree(Vector3 from, Vector3 to, Thrower t)
        {
            var pull = Physics.gravity * war.arc;
            float seconds = row.flight;
            var speed = (to - from) / seconds - pull * (0.5f * seconds);
            for (int i = 1; i <= 7; i++)
            {
                float s = seconds * i / 9f;
                if (!Empty(from + speed * s + pull * (0.5f * s * s), war.ballSize * 0.45f, null)) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------------------------------------ things to throw

        // A book on one side and a ball on the other, at the height of the hands, before anybody has thrown.
        private void Ready()
        {
            readied = true;
            var look = Ahead;
            var side = Vector3.Cross(Vector3.up, look);
            Hang(Reach(look, side, 1f), war.books.Length > 0 ? war.books[Dice(war.books.Length)] : null);
            Hang(Reach(look, side, -1f), null);
            nothingNearAt = Time.time;
        }

        private static Vector3 Reach(Vector3 look, Vector3 side, float hand) =>
            new Vector3(Eyes.x, Mathf.Max(0.5f, Eyes.y - 0.5f), Eyes.z) + look * 0.42f + side * (hand * 0.42f);

        private void Hang(Vector3 at, GameObject book)
        {
            if (book != null)
            {
                var made = Instantiate(book, at, Quaternion.LookRotation(Ahead) * Quaternion.Euler(-60f, 0f, 0f), Things);
                HangsInReach.Make(made, at);
                books.Add(made);
            }
            else
            {
                var ball = Ball(war.ballSize);
                ball.HangAt(at);
            }
            BallPuff(at, 0.3f);
        }

        // Both hands empty and nothing near to throw: another ball hangs ready.
        private void Help()
        {
            if (!readied || Time.time < checkNearAt) return;
            checkNearAt = Time.time + 0.5f;
            bool near = false;
            foreach (var b in balls) near |= b != null && b.AtHand(Eyes, 1.1f);
            foreach (var b in books) near |= b != null && Vector3.ProjectOnPlane(b.transform.position - Eyes, Vector3.up).magnitude < 1f && b.transform.position.y > 0.25f;
            if (near) nothingNearAt = Time.time;
            if (Time.time - nothingNearAt < war.helpSeconds) return;
            nothingNearAt = Time.time;
            var look = Ahead;
            Hang(Reach(look, Vector3.Cross(Vector3.up, look), Dice(2) == 0 ? 1f : -1f), null);
        }

        // Never more than a few lying about: the oldest one goes.
        private void Tidy()
        {
            int loose = 0;
            WarBall oldest = null;
            foreach (var b in balls)
            {
                if (b == null || !b.Lying) continue;
                loose++;
                if (oldest == null || b.BusyAt < oldest.BusyAt) oldest = b;
            }
            if (loose > war.mostLoose && oldest != null && Time.time - oldest.BusyAt > 1f) oldest.Crumble();
            // (And never more than three hanging: a player who walks about leaves them behind.)
            int hanging = 0;
            oldest = null;
            foreach (var b in balls)
            {
                if (b == null || !b.Hanging || b.Grab.isSelected) continue;
                hanging++;
                if (oldest == null || b.BusyAt < oldest.BusyAt) oldest = b;
            }
            if (hanging > 3 && oldest != null) oldest.Crumble();
            books.RemoveAll(b => b == null);
        }

        // One out of those put away, or a new one.
        private WarBall Ball(float size)
        {
            balls.RemoveAll(b => b == null);
            foreach (var b in balls)
                if (b.Away && !b.Hung && Mathf.Approximately(b.Size, size)) { b.Again(); return b; }
            var made = WarBall.Make(this, war.ball, Things, size);
            balls.Add(made);
            return made;
        }

        // ------------------------------------------------------------------------------------------------ the end

        internal void BallSound(Vector3 at, float volume) => Sound(war.splatSound, at, volume, UnityEngine.Random.Range(0.9f, 1.15f));
        // (Small near the eyes: a puff there would be all the player sees.)
        internal void BallPuff(Vector3 at, float size)
        {
            float far = Vector3.Distance(at, Eyes);
            if (far > 0.45f) Puff(at, size * Mathf.Clamp01((far - 0.2f) / 1.3f));
        }

        internal HuntSettings.War Rules => war;

        protected override void StepAside()
        {
            foreach (var t in throwers)
            {
                if (t.root == null) continue;
                t.state = State.Out;
                Puff(t.root.position + Vector3.up * 0.3f, 0.6f);
                Destroy(t.root.gameObject);
            }
            throwers.Clear();
            // (A hat or a head still in the air: nothing moves it any more.)
            foreach (var f in flying) if (f != null) Destroy(f.gameObject);
            flying.Clear();
            foreach (var b in balls) if (b != null) b.Leave();
            balls.Clear();
            if (board != null) board.Close();
            board = null;
        }

        protected override void OnDestroy()
        {
            // (Cleared, quit or loaded again: a ball still in a hand is let go of the fight and goes by itself.)
            foreach (var b in balls) if (b != null) b.Leave();
            balls.Clear();
            if (board != null) board.Close();
            base.OnDestroy();
        }
    }

    /// <summary>
    /// A snowball of the fight. In his hand; on its way (its own arc, fixed as it left); the player's from the moment they
    /// touch it: caught, it's harmless and theirs to throw; knocked away, it flies back. On scenery it falls apart.
    /// </summary>
    [DisallowMultipleComponent]
    public class WarBall : MonoBehaviour
    {
        private enum State { Away, Held, Flying, Players, Hanging }

        public Rigidbody Body { get; private set; }
        public XRGrabInteractable Grab { get; private set; }
        public float Size { get; private set; }
        public float BusyAt { get; private set; }
        public SnowballWar.Thrower By { get; private set; }

        /// <summary>One of theirs, in the air.</summary>
        public bool Hostile => state == State.Flying;
        public bool IsPlayers => state == State.Players || state == State.Hanging;
        /// <summary>It was thrown at the player, and the player sent or threw it back.</summary>
        public bool CameBack => state == State.Players && wasTheirs && (HeldThings.InUse(Grab) && !Grab.isSelected);
        public bool Away => state == State.Away;
        public bool Hung => hung;
        public bool Hanging => state == State.Hanging;
        public bool Lying => state == State.Players && !Grab.isSelected && !HeldThings.InUse(Grab);

        /// <summary>In the player's hand, or lying or hanging where they can take it.</summary>
        public bool AtHand(Vector3 eyes, float reach) =>
            IsPlayers && (Grab.isSelected || (Vector3.ProjectOnPlane(transform.position - eyes, Vector3.up).magnitude < reach && transform.position.y > 0.3f));

        private SnowballWar war;
        private State state;
        private Collider own;
        private Vector3 speed, pull, last;
        private float flown, flight;
        private bool wasTheirs, harmless, answered, hung;

        public static WarBall Make(SnowballWar war, GameObject looks, Transform parent, float size)
        {
            var grab = LooseProp.Make("War Ball", looks, parent, Vector3.down * 5f, size, true, 8f);
            var made = grab.gameObject.AddComponent<WarBall>();
            made.war = war;
            made.Grab = grab;
            made.Size = size;
            made.Body = grab.GetComponent<Rigidbody>();
            made.own = grab.GetComponent<Collider>();
            // (Its hits never hurt a bug or a chair more than any light thing's.)
            // (Left over in a hand after the fight it is no War Ball any more: Leave.)
            grab.selectEntered.AddListener(_ => { if (made != null) made.OnTaken(); });
            grab.selectExited.AddListener(_ => { if (made != null) made.BusyAt = Time.time; });
            made.Again();
            return made;
        }

        /// <summary>Out of the store: as new.</summary>
        public void Again()
        {
            if (war != null && transform.parent != war.transform) transform.SetParent(war.transform, true);
            gameObject.SetActive(true);
            state = State.Held;
            wasTheirs = harmless = answered = false;
            By = null;
            own.enabled = false;
            Body.isKinematic = true;
            Grab.enabled = false;
            HeldThings.NotThrown(Grab);
            BusyAt = Time.time;
        }

        /// <summary>In his hand (only looks).</summary>
        public void Hold(SnowballWar.Thrower by)
        {
            By = by;
            wasTheirs = true;
            transform.position = by.HeadAt;
        }

        private void Loose()
        {
            own.enabled = true;
            Body.isKinematic = false;
            Body.useGravity = true;
            Grab.enabled = true;
        }

        /// <summary>It hangs ready for the player's hand.</summary>
        public void HangAt(Vector3 at)
        {
            transform.position = at;
            Body.position = at;
            Loose();
            state = State.Hanging;
            hung = true;
            HangsInReach.Make(gameObject, at);
        }

        /// <summary>Off, to where that is now. Harmless: the first one, which only shows how it goes.</summary>
        public void Launch(Vector3 to, float seconds, float arc, bool harmless)
        {
            Loose();
            this.harmless = harmless;
            state = State.Flying;
            flight = Mathf.Max(0.2f, seconds);
            flown = 0f;
            pull = Physics.gravity * arc;
            last = transform.position;
            Body.position = last;
            Body.useGravity = false;
            speed = (to - last) / flight - pull * (0.5f * flight);
            Body.linearVelocity = speed;
            Body.angularVelocity = Random.onUnitSphere * 6f;
            PassThrower(true);
        }

        // Not on whoever threw it, until it's the player's.
        private void PassThrower(bool on)
        {
            if (By == null || By.root == null) return;
            if (By.headBall != null) Physics.IgnoreCollision(own, By.headBall, on);
            if (By.bodyBall != null) Physics.IgnoreCollision(own, By.bodyBall, on);
        }

        private void FixedUpdate()
        {
            if (state != State.Flying) return;
            BusyAt = Time.time;
            var now = Body.worldCenterOfMass;
            // (Any hand that moves near it answers it: no need to hit it square.)
            foreach (var fist in Fist.All)
            {
                if (fist == null || !fist.isActiveAndEnabled || fist.IsHolding || fist.HandVelocity.magnitude < 0.9f || (fist.Knuckles - now).magnitude > 0.13f + Size * 0.5f) continue;
                SendBack(fist.transform.parent != null ? fist.transform.parent.TransformDirection(fist.HandVelocity) : fist.HandVelocity, Fist.HandOf(fist));
                return;
            }
            var rules = war.Rules;
            if (!harmless && !Game.Enemies.BoxBomb.IsPlayerDown && Camera.main != null)
            {
                var eyes = Camera.main.transform.position;
                float reach = rules.hitRadius + (Size > rules.ballSize * 1.5f ? 0.08f : 0f);
                if (Apart(last, now, eyes, eyes + Vector3.down * rules.bodyLength) <= reach * reach)
                {
                    war.HitThePlayer(this, now - Body.linearVelocity.normalized);
                    Crumble();
                    return;
                }
            }
            last = now;
            flown += Time.fixedDeltaTime;
            if (flown > flight + 0.8f) { Miss(); return; }
            Body.linearVelocity = speed + pull * flown;
        }

        private void OnCollisionEnter(Collision c)
        {
            if (state == State.Flying)
            {
                if (HeldThings.ByPlayer(c))
                {
                    var thing = c.rigidbody;
                    var at = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
                    var swing = thing.GetPointVelocity(at);
                    IXRSelectInteractor hand = thing.TryGetComponent(out XRGrabInteractable held) ? held.isSelected ? held.firstInteractorSelecting : HeldThings.ThrownBy(thing) : null;
                    if (swing.magnitude > 1.4f) SendBack(swing, hand);
                    else
                    {
                        // Held in its way: stopped, and it's the player's.
                        if (thing.TryGetComponent<LegendaryGear>(out _)) LegendaryGear.TryBlock(at - speed.normalized);
                        war.BallSound(at, 0.6f);
                        Take();
                        Body.linearVelocity = -speed.normalized * 0.8f;
                    }
                    return;
                }
                // (Their body met before the look for it, at a fast ball's pace: a hit all the same.)
                if (!harmless && !Game.Enemies.BoxBomb.IsPlayerDown && Blast.IsPlayer(c.collider))
                {
                    war.HitThePlayer(this, transform.position - speed.normalized);
                    Crumble();
                    return;
                }
                if (c.collider.GetComponentInParent<HitTarget>() != null && c.collider.transform.IsChildOf(war.transform)) war.HitOwn(c.collider, this);
                Miss();
                return;
            }
            if (state != State.Players || Grab.isSelected || c.relativeVelocity.magnitude < 2.2f || !HeldThings.InUse(Grab)) return;
            // Thrown by the player: on one of them, or on anything hard, it falls apart (after the hit was told).
            if (wasTheirs && c.rigidbody != null) war.Through(c.rigidbody.transform, -c.relativeVelocity);
            if (!answered) StartCoroutine(FallApart());
            answered = true;
        }

        private System.Collections.IEnumerator FallApart()
        {
            yield return new WaitForFixedUpdate();
            Crumble();
        }

        private void Miss()
        {
            war.Missed(By);
            Crumble();
        }

        private void OnTaken()
        {
            BusyAt = Time.time;
            if (TryGetComponent(out HangsInReach _)) { state = State.Players; return; }
            Take();
        }

        // The player's from now on: it can't hurt them any more.
        private void Take()
        {
            if (state == State.Flying) PassThrower(false);
            state = State.Players;
            answered = false;
            BusyAt = Time.time;
            if (!Grab.isSelected) Body.useGravity = true;
        }

        // Knocked away: back at whoever is there, as if thrown by that hand.
        private void SendBack(Vector3 swing, IXRSelectInteractor hand)
        {
            Take();
            HeldThings.Released(Grab, hand);
            var here = Body.worldCenterOfMass;
            float fast = Mathf.Clamp(swing.magnitude * 1.4f, 7f, 13f);
            var to = war.SentTo(here, swing, By);
            var velocity = swing.normalized * fast;
            if (to != null)
            {
                float seconds = Mathf.Max(0.05f, (to.HeadAt - here).magnitude / fast);
                velocity = (to.HeadAt - here) / seconds - Physics.gravity * (0.5f * seconds);
            }
            Body.linearVelocity = velocity;
            war.BallSound(here, 0.8f);
        }

        /// <summary>It falls apart (and waits in the store for the next throw).</summary>
        public void Crumble()
        {
            if (state == State.Away) return;
            if (war != null && gameObject.activeInHierarchy)
            {
                war.BallPuff(transform.position, Size * 1.8f);
                if (state != State.Held) war.BallSound(transform.position, 0.5f);
            }
            PutAway();
        }

        private void PutAway()
        {
            LooseProp.LetGo(Grab);
            StopAllCoroutines();
            // (One that hung keeps what hanging added to it: not used again.)
            if (hung) { state = State.Away; Destroy(gameObject); return; }
            PassThrower(false);
            state = State.Away;
            Body.isKinematic = true;
            own.enabled = false;
            gameObject.SetActive(false);
        }

        /// <summary>The fight is over: one in a hand stays the player's till they let go, the others are gone.</summary>
        public void Leave()
        {
            if (this == null) return;
            if (state != State.Away && Grab != null && (Grab.isSelected || HeldThings.InUse(Grab)) && gameObject.activeInHierarchy)
            {
                state = State.Players;
                if (war != null && transform.IsChildOf(war.transform)) transform.SetParent(war.transform.parent, true);
                war = null;
                StopAllCoroutines();
                gameObject.AddComponent<GoneAfterUse>();
                Destroy(this);
                return;
            }
            Destroy(gameObject);
        }

        // The square of the smallest distance between two line pieces.
        private static float Apart(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1)
        {
            Vector3 u = a1 - a0, v = b1 - b0, w = a0 - b0;
            float a = Vector3.Dot(u, u), b = Vector3.Dot(u, v), c = Vector3.Dot(v, v), d = Vector3.Dot(u, w), e = Vector3.Dot(v, w);
            float under = a * c - b * b;
            float s = under > 1e-6f ? Mathf.Clamp01((b * e - c * d) / under) : 0f;
            float t = c > 1e-6f ? Mathf.Clamp01((b * s + e) / c) : 0f;
            if (a > 1e-6f) s = Mathf.Clamp01((b * t - d) / a);
            return (a0 + u * s - (b0 + v * t)).sqrMagnitude;
        }
    }

    /// <summary>A loose thing left over in a hand: gone a few seconds after the hand let go of it.</summary>
    [DisallowMultipleComponent]
    public class GoneAfterUse : MonoBehaviour
    {
        private const float Seconds = 6f;
        private XRGrabInteractable grab;
        private float freeAt;

        private void Start()
        {
            TryGetComponent(out grab);
            freeAt = Time.time;
        }

        private void Update()
        {
            if (grab != null && grab.isSelected) { freeAt = Time.time; return; }
            if (Time.time - freeAt > Seconds) Destroy(gameObject);
        }
    }
}
