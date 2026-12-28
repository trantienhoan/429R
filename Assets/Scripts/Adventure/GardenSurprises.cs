using System.Collections;
using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Adventure
{
    /// <summary>
    /// The surprises the enemies bring to the rooftop's garden (plan/game/429-Last-Garden-Direction.md, built 2026-12-28): a
    /// thieving bee plucks a ripe fruit off the tree's side and carries it low to a gate, a hit makes it drop it for the
    /// Knight; a web spider ties up a branch with fruits, a swing or a drop of water frees it. Each is one of the bugs that
    /// come out of the gates anyway (the bee instead of it), so there are never more of them. Different ones in one fight,
    /// one at a time, after the first drop was shown and never near the end of the song. Nobody has to do anything about
    /// them: the bee just leaves, the web falls by itself. (Last Garden starts it.)
    /// </summary>
    public class GardenSurprises : MonoBehaviour
    {
        public enum Kind { ThievingBee, WebSpider }

        // The tree's own fruits while they grow on their branches.
        private const string Growing = "pumpkin_growing";
        private const float GateAt = 6.6f;

        private enum Flight { Coming, Tugging, Carrying, Leaving, Gone }
        private enum Spin { Running, Turning, Making, Resting, Over }

        /// <summary>For tests: what happened, one line each, and what to do instead of the dice.</summary>
        public readonly List<string> Told = new();
        public static Kind[] ForceOrder;
        public static float? ForceFirst;
        public int Stolen { get; private set; }
        public int GivenBack { get; private set; }
        public int Freed { get; private set; }
        public bool Busy { get; private set; }
        public SpiderBrain Bee => bee;
        public Transform Carried => carried;
        public SpiderBrain Spider => spider;
        public BranchWeb Web => web;
        public string BeeDoes => bee != null ? flight.ToString() : "";

        private LastGarden garden;
        private GardenSettings set;
        private Transform tree, roof;
        private float ground, began;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ForceOrder = null;
            ForceFirst = null;
        }

        public void Begin(LastGarden of, Transform guarded, Transform rooftop, float floor)
        {
            garden = of;
            set = GardenSettings.I;
            tree = guarded;
            roof = rooftop;
            ground = floor;
            began = Time.time;
            SpiderBrain.Started += OnStarted;
            StartCoroutine(Run());
        }

        private void OnDestroy()
        {
            SpiderBrain.Started -= OnStarted;
            if (bee != null) Destroy(bee.gameObject);
        }

        /// <summary>The song is over, or the tree is gone: no new ones, and what's going on ends quietly.</summary>
        public void Over()
        {
            if (over) return;
            over = true;
            SpiderBrain.Started -= OnStarted;
            StopAllCoroutines();
            wanted = null;
            if (bee != null && !bee.IsDead) Leave();
            if (spider != null) spider.EndErrand();
            if (web != null) web.Fall(false);
            Busy = false;
        }

        private bool over;
        private bool On => !over && garden != null && garden.Guarding && garden.Alive;
        private bool Calm => GreenChallenge.Now <= 0;
        private void Tell(string what) => Told.Add($"{(Time.time - began).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} {what}");

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        private static Vector3 Eyes => Camera.main != null ? Camera.main.transform.position : Vector3.up * 1.6f;
        private static bool Seen(Vector3 at) =>
            Camera.main == null || Vector3.Angle(Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up), Vector3.ProjectOnPlane(at - Eyes, Vector3.up)) < 65f;

        // ------------------------------------------------------------------------------------------------ when

        private IEnumerator Run()
        {
            var kinds = new List<Kind>();
            if (set.ThiefOn) kinds.Add(Kind.ThievingBee);
            if (set.WebOn) kinds.Add(Kind.WebSpider);
            // (Not always in the same order.)
            if (kinds.Count > 1 && Random.value < 0.5f) kinds.Reverse();
            if (ForceOrder != null) kinds = new List<Kind>(ForceOrder);
            int most = Mathf.Min(Calm ? set.surprisesCalm : set.surprises, kinds.Count);
            // First the Knight sees one ball become a drop.
            while (On && set.showAfter > 0f && !garden.Shown && Time.time - began < 25f) yield return null;
            float next = Mathf.Max(Time.time + 5f, began + (ForceFirst ?? Random.Range(set.firstAt.x, set.firstAt.y)));
            for (int i = 0; i < most; i++)
            {
                while (On && (Time.time < next || Game.Saving.Checkpoints.IsDying)) yield return null;
                // (The tree's own fruits come late in the song: nothing to steal or to tie up before.)
                while (On && Time.time - began <= set.lastAt && !Bears(kinds[i])) yield return new WaitForSeconds(0.5f);
                if (!On || Time.time - began > set.lastAt) yield break;
                Busy = true;
                yield return kinds[i] == Kind.ThievingBee ? Theft() : Webbing();
                Busy = false;
                next = Time.time + Random.Range(set.surpriseGap.x, set.surpriseGap.y);
            }
        }

        // The next ordinary bug that climbs out by a gate is the surprise (at first only one the Knight can see).
        private System.Func<SpiderBrain, bool> wanted;
        private float wantedAt;

        private void OnStarted(SpiderBrain bug)
        {
            if (wanted == null || Game.Saving.Checkpoints.IsDying || !Fits(bug)) return;
            if (Time.time - wantedAt < 4f && !Seen(bug.transform.position)) return;
            if (wanted(bug)) wanted = null;
        }

        // (With as many bugs about as may be, no new one comes: then one that's on its way across the floor will do, if it
        // can be sent as it is.)
        private IEnumerator Wait(System.Func<SpiderBrain, bool> take, bool sent = false)
        {
            wanted = take;
            wantedAt = Time.time;
            Tell("a surprise waits for its bug");
            while (On && wanted != null && Time.time - wantedAt < 14f && Time.time - began < set.lastAt + 5f)
            {
                yield return null;
                if (!sent || wanted == null || Time.time - wantedAt < 5f) continue;
                foreach (var bug in SpiderBrain.All)
                {
                    if (!Fits(bug) || Flat(bug.transform.position - tree.position) < 3.5f || !Seen(bug.transform.position) || !wanted(bug)) continue;
                    wanted = null;
                    break;
                }
            }
            wanted = null;
        }

        private static bool Fits(SpiderBrain bug) => bug != null && !bug.IsBoss && !bug.IsFlying && !bug.OnErrand && bug.CompareTag("Enemy") && bug.GoesForThings;

        // ------------------------------------------------------------------------------------------------ the tree's fruits

        private readonly List<Transform> fruits = new();

        // Those of its sides that have grown this much (the ball in its fork isn't one of them).
        private List<Transform> Hanging(float grown)
        {
            fruits.Clear();
            foreach (var f in FindObjectsByType<FollowAnchor>(FindObjectsSortMode.None))
            {
                // (In the frame it's made it still has its full size, and at the end of its growing it's a ball at once.)
                float size = f.transform.localScale.x;
                if (f.name.StartsWith(Growing) && size >= grown && size < 0.985f && Flat(f.transform.position - tree.position) >= 0.9f) fruits.Add(f.transform);
            }
            return fruits;
        }

        // Whether the tree has fruits for this one: nearly ripe by the time the bee is there, or two on a branch for a web.
        // On the Knight's side of the tree; late in the fight any will do.
        private bool Bears(Kind kind)
        {
            int count = 0;
            foreach (var f in Hanging(kind == Kind.ThievingBee ? set.ripe - 0.15f : 0.35f)) if (Near(f)) count++;
            return count >= (kind == Kind.ThievingBee ? 1 : 2);
        }

        private bool Near(Transform fruit) => Time.time - began > 50f || Vector3.Dot(Outward(fruit.position), Outward(Eyes)) > 0.1f;

        // It hangs from its place.
        private static Vector3 Middle(Transform fruit) => fruit.position + Vector3.down * (0.23f * fruit.localScale.x);

        /// <summary>An ordinary ball from here on, on its way with this speed.</summary>
        public GameObject Ripe(Vector3 middle, Vector3 speed)
        {
            RandomSize(0.95f);
            var made = Instantiate(set.fruit, middle + Vector3.up * 0.22f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            RandomSize(null);
            // (No nasty surprise in it; and the blow that freed it doesn't break it.)
            if (made.TryGetComponent(out TurnsIntoBowler bowler)) Destroy(bowler);
            if (made.TryGetComponent(out TurnsIntoFatPumpkin fat)) Destroy(fat);
            if (made.TryGetComponent(out Game.Combat.EnemyHitDamage hits)) hits.SettleFor(0.9f);
            if (made.TryGetComponent(out Rigidbody body)) body.linearVelocity = speed;
            return made;
        }

        private static void RandomSize(float? size) => Game.Items.RandomPumpkinSize.ForceNextSize = size;

        // The speed that brings it from here to there in this many seconds.
        private static Vector3 Toss(Vector3 from, Vector3 to, float seconds) => (to - from) / seconds - Physics.gravity * (0.5f * seconds);

        // ------------------------------------------------------------------------------------------------ the thieving bee

        private SpiderBrain bee;
        private Flight flight;
        private Transform aim, carried;
        private Vector3 place, speed, gate, via, tug;
        private float flightAt, carriedSize, phase;
        private bool struck, past;

        private IEnumerator Theft()
        {
            SpiderBrain instead = null;
            yield return Wait(bug => { instead = bug; return true; });
            if (instead == null) { Tell("no bug came for the bee"); yield break; }
            var from = instead.transform.position;
            var holder = instead.transform.parent;
            Destroy(instead.gameObject);
            struck = past = false;
            aim = null;
            speed = Vector3.zero;
            phase = Random.value * 10f;
            bee = SpiderBrain.MakeForErrand(set.thiefBee, new Vector3(from.x, ground, from.z), Quaternion.LookRotation(Vector3.ProjectOnPlane(tree.position - from, Vector3.up)), holder, FlyOn);
            if (bee == null) yield break;
            place = new Vector3(from.x, ground + 0.45f, from.z);
            Go(Flight.Coming);
            Tell($"bee instead of {instead.name} at {from.x:0.0} {from.z:0.0}");
            yield return null;
            if (bee != null) bee.ErrandVoice();
            // (The Knight died, or the tree: it flies off. It's let go of only once it's gone.)
            while (bee != null && !bee.IsDead)
            {
                if (!On) Leave();
                yield return null;
            }
            bee = null;
        }

        private void Go(Flight to)
        {
            flight = to;
            flightAt = Time.time;
        }

        // Every frame the bee is free to move (its brain asks).
        private void FlyOn()
        {
            float pace = Calm ? set.calmPace : 1f, since = Time.time - flightAt;
            switch (flight)
            {
                case Flight.Coming:
                    if (aim != null && aim.localScale.x < set.ripe - 0.1f) aim = null;
                    if (aim == null) aim = Best();
                    if (aim == null)
                    {
                        // Nothing ripe yet: it waits by the crown, not for ever.
                        if (since > 7f) { Tell("bee found nothing"); Leave(); break; }
                        Fly(Beside(place, 3.3f, ground + 2.1f), set.thiefSpeed * 0.6f * pace);
                        break;
                    }
                    var over = Middle(aim) + Vector3.up * 0.3f;
                    if (Vector3.Distance(place, over) < 0.22f) { Pluck(); break; }
                    Fly(Round(over), set.thiefSpeed * pace);
                    if (since > 12f) Leave();
                    break;
                case Flight.Tugging:
                    // It pulls at it: short jerks, up and away from the branch.
                    float pull = Mathf.Abs(Mathf.Sin(since * 9f));
                    place = Vector3.MoveTowards(place, tug + Vector3.up * (0.12f * pull) + Outward(tug) * (0.1f * pull), 1.4f * Time.deltaTime);
                    bee.ErrandFly(place, tree.position - place);
                    if (since < set.thiefTug / pace) break;
                    if (tree.TryGetComponent(out Game.VFX.LeafBurst burst)) burst.Burst(6);
                    Game.Bonus.TrialSound.Play(set.snatchSound, place, 0.55f, 1.25f);
                    ChooseWay();
                    Go(Flight.Carrying);
                    bee.ErrandLook("run");
                    break;
                case Flight.Carrying:
                    if (!past && (Flat(place - via) < 0.5f || Flat(place - gate) < Flat(via - gate) - 0.2f)) past = true;
                    var to = Round(past ? gate : via);
                    // The fruit is heavy: down it goes first, then low along the floor.
                    bool high = place.y - via.y > 0.5f;
                    if (high) to = new Vector3(Mathf.Lerp(place.x, to.x, 0.35f), via.y, Mathf.Lerp(place.z, to.z, 0.35f));
                    Fly(to, set.thiefCarry * pace * (high ? 1.7f : 1f));
                    if (Flat(place - roof.position) > 4.3f && Flat(place - gate) < 2.6f || since > 12f) { Stolen++; Tell("bee got away with it"); Leave(); }
                    break;
                case Flight.Leaving:
                    Fly(gate + Outward(gate) * 6f + Vector3.up * 5f, 3.4f);
                    if (since > 3.2f || place.y > ground + 4.6f || Flat(place - roof.position) > 11f) 
                    {
                        Go(Flight.Gone);
                        if (carried != null) Destroy(carried.gameObject);
                        carried = null;
                        Destroy(bee.gameObject);
                        bee = null;
                    }
                    break;
            }
        }

        // Towards a point, turning and slowing like something light in the air, weaving a little.
        private void Fly(Vector3 to, float fast)
        {
            float dt = Time.deltaTime;
            var way = to - place;
            float far = way.magnitude;
            var want = far > 0.001f ? way / far * Mathf.Min(fast, 0.35f + far * 2.6f) : Vector3.zero;
            speed = Vector3.MoveTowards(speed, want, 6.5f * dt);
            place += speed * dt;
            place.y = Mathf.Max(place.y, ground + 0.45f);
            var side = Vector3.Cross(Vector3.up, speed).normalized;
            float t = Time.time + phase, calmer = Mathf.Clamp01(far);
            var shown = place + side * (0.09f * calmer * Mathf.Sin(t * 5.1f)) + Vector3.up * (0.05f * Mathf.Sin(t * 7.3f));
            bee.ErrandFly(shown, speed);
        }

        private Vector3 Outward(Vector3 at)
        {
            var o = Vector3.ProjectOnPlane(at - tree.position, Vector3.up);
            return o.sqrMagnitude > 0.0001f ? o.normalized : Vector3.forward;
        }

        private Vector3 Beside(Vector3 at, float off, float high)
        {
            var p = tree.position + Outward(at) * off;
            p.y = high;
            return p;
        }

        // Round the crown and the trunk, not through them.
        private Vector3 Round(Vector3 to)
        {
            float turn = Vector3.SignedAngle(Outward(place), Outward(to), Vector3.up);
            if (Mathf.Abs(turn) < 55f) return to;
            var p = tree.position + Quaternion.AngleAxis(Mathf.Clamp(turn, -45f, 45f), Vector3.up) * Outward(place) * 3.4f;
            p.y = Mathf.Lerp(place.y, to.y, 0.5f);
            return p;
        }

        // The ripest on the side the Knight sees, and not far round for the bee.
        private Transform Best()
        {
            Transform best = null;
            float most = float.MinValue;
            var knight = Outward(Eyes);
            foreach (var f in Hanging(set.ripe))
            {
                if (!Near(f)) continue;
                var o = Outward(f.position);
                float good = f.localScale.x + 0.8f * Vector3.Dot(o, knight) + 0.35f * Vector3.Dot(o, Outward(place)) + (Seen(f.position) ? 0.5f : 0f) - 0.6f * Mathf.Max(0f, f.position.y - ground - 2.8f);
                if (good > most) { most = good; best = f; }
            }
            return best;
        }

        private void Pluck()
        {
            // Its picture from here on: the branch doesn't drop this one.
            carriedSize = 0.5f * aim.localScale.x;
            tug = place;
            Hold(Middle(aim));
            Destroy(aim.gameObject);
            aim = null;
            bee.ErrandLook("alert", true);
            bee.ErrandVoice();
            Go(Flight.Tugging);
            Tell($"bee plucks one of {carriedSize:0.00} m at {tug.x:0.0} {tug.y:0.0} {tug.z:0.0}");
        }

        private void Hold(Vector3 at)
        {
            carried = new GameObject("Stolen Fruit").transform;
            carried.SetParent(transform, false);
            carried.position = at;
            var look = ModelLook.Make(set.fruit, carried, carriedSize);
            if (look != null) look.Turn = 0f;
            // Hitting what it carries is as good.
            HitTarget.Make(carried.gameObject, _ => struck = true, Mathf.Max(0.16f, carriedSize * 0.5f));
        }

        // Low, past the Knight if that's on the way, to the gate that suits it best.
        private void ChooseWay()
        {
            float low = ground + Mathf.Clamp((Eyes.y - ground) * set.thiefLow, 0.6f, 1.3f);
            float best = float.MaxValue;
            var eyes = Eyes;
            foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
            {
                var g = roof.TransformPoint(side * GateAt);
                g.y = low;
                float turn = Vector3.Angle(Outward(place), Outward(g));
                var near = Nearest(place, g, eyes);
                // Long enough to do something about it: not out by the gate right beside the fruit.
                float bad = turn / 60f + 0.35f * Flat(near - eyes) + (Seen(g) ? 0f : 0.9f) + Mathf.Max(0f, 6f - Flat(g - place)) * 0.8f;
                if (bad >= best) continue;
                best = bad;
                gate = g;
                // A step towards them, an arm's length off.
                var to = Vector3.ProjectOnPlane(eyes - near, Vector3.up);
                via = near + (to.magnitude > 1f ? to.normalized * Mathf.Min(to.magnitude - 0.95f, 1.3f) : -to.normalized * Mathf.Max(0f, 0.75f - to.magnitude));
                via.y = low;
            }
        }

        private static Vector3 Nearest(Vector3 a, Vector3 b, Vector3 p)
        {
            var way = Vector3.ProjectOnPlane(b - a, Vector3.up);
            float t = way.sqrMagnitude > 1e-6f ? Mathf.Clamp(Vector3.Dot(Vector3.ProjectOnPlane(p - a, Vector3.up), way) / way.sqrMagnitude, 0.25f, 0.8f) : 0f;
            return Vector3.Lerp(a, b, t);
        }

        private void Leave()
        {
            if (flight == Flight.Leaving || flight == Flight.Gone) return;
            if (flight != Flight.Carrying)
            {
                gate = tree.position + Outward(place) * GateAt;
                gate.y = ground + 1.5f;
            }
            if (bee != null) bee.ErrandLook("run");
            Go(Flight.Leaving);
        }

        private void Update()
        {
            if (bee == null && carried == null) return;
            bool hit = struck || bee == null || bee.IsDead || bee.ErrandHit;
            if (!hit) return;
            struck = false;
            if (carried != null) GiveBack();
            else if (flight == Flight.Coming) Tell("bee hit before it had one");
            if (bee != null && !bee.IsDead) Leave();
        }

        // It lets go: the fruit hops towards the Knight, an ordinary ball.
        private void GiveBack()
        {
            var at = carried.position;
            Destroy(carried.gameObject);
            carried = null;
            if (over) return;
            GivenBack++;
            var eyes = Eyes;
            var to = Vector3.ProjectOnPlane(at - eyes, Vector3.up);
            var lands = eyes + (to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward) * Mathf.Min(0.9f, Mathf.Max(0.6f, to.magnitude));
            lands.y = ground + 0.25f;
            // (Not further than a hop, from wherever it was hit.)
            var hop = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(lands - at, Vector3.up), 3.2f) + Vector3.up * (lands.y - at.y);
            Ripe(at, Toss(at, at + hop, 0.85f));
            Tell($"bee dropped it {Flat(at - eyes):0.0} m from the Knight");
        }

        private void LateUpdate()
        {
            if (bee == null || carried == null || flight == Flight.Tugging && Time.time - flightAt < 0.05f) return;
            // It hangs from the bee's feet (its body is well over where it stands), swinging behind it.
            var under = bee.InTheAir + Vector3.up * (0.24f - carriedSize * 0.5f);
            if (flight == Flight.Tugging) under = Vector3.Lerp(carried.position, under, 1f - Mathf.Exp(-9f * Time.deltaTime));
            carried.position = under - Vector3.ClampMagnitude(speed, 2f) * 0.05f;
            carried.rotation = Quaternion.Euler(8f * Mathf.Sin((Time.time + phase) * 6f), 0f, 8f * Mathf.Sin((Time.time + phase) * 4.7f));
        }

        // ------------------------------------------------------------------------------------------------ the web spider

        private SpiderBrain spider;
        private BranchWeb web;
        private Spin spin;
        private float spinUntil;
        private Vector3 stand, branch;
        private bool thrown;

        private IEnumerator Webbing()
        {
            spider = null;
            thrown = false;
            yield return Wait(bug =>
            {
                if (!PickBranch(bug.transform.position)) return false;
                if (!bug.SetOff(SpinOn)) return false;
                spider = bug;
                return true;
            }, true);
            if (spider == null) { Tell("no spider came"); yield break; }
            spin = Spin.Running;
            spinUntil = -1f;
            Tell($"web spider at {spider.transform.position.x:0.0} {spider.transform.position.z:0.0} for the branch at {branch.x:0.0} {branch.y:0.0} {branch.z:0.0}");
            while (On && spider != null && spider.OnErrand) yield return null;
            if (!thrown) Tell("web spider stopped in time");
            spider = null;
            // The web in the air, then on the branch: nothing else comes while it's there.
            while (On && (flying || web != null)) yield return null;
        }

        // A branch with fruits, on the side of the Knight and of the spider.
        private bool PickBranch(Vector3 from)
        {
            Transform best = null;
            float most = float.MinValue;
            var all = Hanging(0.3f);
            foreach (var f in all)
            {
                if (!Near(f)) continue;
                var o = Outward(f.position);
                float good = Vector3.Dot(o, Outward(Eyes)) + 0.8f * Vector3.Dot(o, Outward(from)) + 0.4f * Flat(f.position - tree.position) - 0.9f * Mathf.Abs(f.position.y - ground - 2.1f);
                foreach (var g in all) if (g != f && (g.position - f.position).sqrMagnitude < 0.8f) good += 0.25f;
                if (good > most) { most = good; best = f; }
            }
            if (best == null) return false;
            branch = Middle(best);
            var way = Vector3.RotateTowards(Outward(from), Outward(branch), 55f * Mathf.Deg2Rad, 0f);
            stand = tree.position + way * 4.1f;
            stand.y = ground;
            if (NavMesh.SamplePosition(stand, out var hit, 1f, NavMesh.AllAreas)) stand = hit.position;
            return true;
        }

        // Every frame the spider is free to move (its brain asks).
        private void SpinOn()
        {
            if (spinUntil < 0f) { spinUntil = Time.time + 6f; spider.ErrandVoice(); }
            switch (spin)
            {
                case Spin.Running:
                    if (!spider.ErrandRun(stand, 0.35f) && Time.time < spinUntil) break;
                    spin = Spin.Turning;
                    spinUntil = Time.time + 0.35f;
                    spider.ErrandLook("alert", true);
                    break;
                case Spin.Turning:
                    spider.ErrandFace(branch);
                    if (Time.time < spinUntil) break;
                    // It rears, and the web grows between its legs: time enough to stop it.
                    float seconds = spider.ErrandMakeWeb(set.webBallTimes);
                    if (seconds <= 0f) { spider.EndErrand(); break; }
                    spin = Spin.Making;
                    spinUntil = Time.time + seconds;
                    break;
                case Spin.Making:
                    spider.ErrandFace(branch);
                    if (Time.time < spinUntil) break;
                    var ball = spider.ErrandThrowWeb();
                    if (ball != null) { thrown = true; StartCoroutine(Throw(ball)); }
                    spin = Spin.Resting;
                    spinUntil = Time.time + 0.5f;
                    break;
                case Spin.Resting:
                    if (Time.time >= spinUntil) { spin = Spin.Over; spider.EndErrand(); }
                    break;
            }
        }

        private bool flying;

        private IEnumerator Throw(GameObject ball)
        {
            flying = true;
            var from = ball.transform.position;
            var to = BranchWeb.Hub(branch, Outward(branch));
            float seconds = 0.35f + 0.07f * Vector3.Distance(from, to);
            for (float t = 0f; t < 1f && ball != null; t += Time.deltaTime / seconds)
            {
                ball.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (0.7f * 4f * t * (1f - t));
                yield return null;
            }
            if (ball != null)
            {
                ball.transform.position = to;
                if (ball.TryGetComponent(out WebBall own)) own.Burst(); else Destroy(ball);
            }
            var held = new List<Transform>();
            foreach (var f in Hanging(0.3f)) if ((Middle(f) - branch).sqrMagnitude < 0.75f && held.Count < set.webHolds) held.Add(f);
            web = BranchWeb.Make(this, branch, Outward(branch), ground, held);
            flying = false;
            Tell($"branch webbed, {held.Count} fruits in it");
        }

        /// <summary>The web is off the branch: by a swing, by water, or by itself.</summary>
        public void WebGone(string how, bool byKnight)
        {
            if (byKnight) Freed++;
            Tell("web " + how);
        }

        /// <summary>What still grows inside the web.</summary>
        public void KeepClear(Vector3 at, float within)
        {
            foreach (var f in Hanging(0f)) if ((Middle(f) - at).sqrMagnitude < within * within) Destroy(f.gameObject);
        }

        /// <summary>A drop's way touches the web.</summary>
        public bool Wets(Vector3 a, Vector3 b) => web != null && web.Touches(a, b);

        public bool Webbed => web != null && !web.Gone;

        /// <summary>The drop that touched it has watered the tree.</summary>
        public void Wet() { if (web != null) web.Free(true); }
    }
}
