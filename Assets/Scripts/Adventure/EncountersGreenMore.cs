using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// Storage: two boxes fell on two little shoots. The near box rocks, a leaf taps under it. Lift it, pull it, throw it or
    /// smash it: the shoot stands up and shows where the other one is. Both free: they point at the laugh.
    /// Won before (Defence): one more box comes sliding back at the second shoot, slowly. Stop it, or move it aside; if it gets
    /// there the shoot only lies bent, and a touch raises it.
    /// </summary>
    public class UnderTheCrates : GreenEncounter
    {
        private class Spot
        {
            public GreenShoot shoot;
            public GameObject box;
            public XRGrabInteractable grab;
            public Vector3 at, home;
            public bool touched, free;
            public float since;
            public int back;
        }

        private readonly List<Spot> spots = new();
        private readonly List<GameObject> company = new();
        private GameObject slider;
        private XRGrabInteractable sliderGrab;
        private Vector3 hides;
        private float nextRock;

        /// <summary>For tests and the bot: the box to move now, and the shoot that lies bent (or null).</summary>
        public GameObject NextBox { get { foreach (var s in spots) if (!s.free) return s.box; return slider; } }
        public GreenShoot BentShoot { get { foreach (var s in spots) if (s.free && s.shoot != null && s.shoot.Bent) return s.shoot; return null; } }
        public GameObject Slider => slider;

        protected override Vector3 OutAt() => hides;

        protected override IEnumerator Protect()
        {
            Goal = Defence ? 3 : Mathf.Min(3, HuntSettings.By(b => b.crates, 2));
            var look = Ahead;
            if (WideRooms.CratesOn)
            {
                // One near, one to the side, one in a corner, each with an empty box beside it: which first is the player's choice.
                bool slides = Goal > 2;
                var w = WideRooms.I;
                foreach (var (turn, far) in new[] { (w.crateTurn.x, w.crateFar.x), (w.crateTurn.y, w.crateFar.y), (w.crateTurn.z, w.crateFar.z) })
                {
                    Under(Roomy(turn, far, null));
                    yield return new WaitForSeconds(0.2f);
                    if (spots.Count > 0) Company(spots[spots.Count - 1].at);
                }
                Goal = spots.Count + (slides ? 1 : 0);
            }
            else
            {
                var first = Roomy(-24f, 1.05f, null);
                Under(first);
                yield return new WaitForSeconds(0.25f);
                Under(Roomy(48f, 1.55f, first));
            }
            hides = Clear(Feet + Quaternion.Euler(0f, 10f, 0f) * look * 2.3f, 0.4f);
            if (spots.Count < 2)
            {
                GiveUp("no box to put on a shoot");
                yield break;
            }
            Shoot = spots[0].shoot;
            nextRock = Time.time + 1f;
            while (!spots.TrueForAll(s => s.free))
            {
                foreach (var s in spots) Watch(s);
                Rock();
                yield return null;
            }
            if (Goal > spots.Count) yield return Slide(spots[1]);
            foreach (var s in spots) if (s.shoot != null) s.shoot.Point(hides);
            Sound(Laugh(), hides + Vector3.up * 0.4f, 1f, 0.9f, 1f);
            yield return new WaitForSeconds(1.1f);
        }

        // A free spot this far round to the side, with room behind it to push the box to.
        private Vector3 Roomy(float turn, float far, Vector3? not)
        {
            foreach (float more in new[] { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f })
            {
                var way = Quaternion.Euler(0f, turn + more, 0f) * Ahead;
                var at = Feet + way * far;
                if (not != null && (at - not.Value).magnitude < 0.8f) continue;
                if (spots.Exists(s => (at - s.at).magnitude < 1.2f)) continue;
                if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)) > Half - 0.7f) continue;
                if (Free(at, 0.34f, 0.7f) && Free(at + way * 0.5f, 0.3f, 0.7f)) return at;
            }
            return Clear(Feet + Quaternion.Euler(0f, turn, 0f) * Ahead * far, 0.34f, 0.7f);
        }

        // An empty box or two beside it, a little further off: the leaves tell which is which.
        private void Company(Vector3 of)
        {
            var away = Vector3.ProjectOnPlane(of - Eyes, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, away) * (Dice(2) == 0 ? 1f : -1f);
            foreach (var at in new[] { of + side * 0.62f + away * 0.3f, of - side * 0.62f + away * 0.3f, of + away * 0.8f })
            {
                if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)) > Half - 0.45f || !Free(at, 0.24f, 0.6f)) continue;
                var box = Crate(at + Vector3.up * 0.12f, Quaternion.LookRotation(away) * Quaternion.Euler(0f, Dice(-25f, 25f), 0f));
                if (box != null) company.Add(box);
                return;
            }
        }

        // A shoot lying flat, and a box on it: its leaves stick out towards the player.
        private void Under(Vector3 at)
        {
            var s = new Spot { at = at, shoot = GreenShoot.Make(Things, at + Vector3.up * 0.01f, P.shootHeight * 1.15f, P.leaf) };
            s.shoot.Grow(0.3f);
            s.shoot.FaceTo(Eyes);
            s.shoot.Flatten(Eyes - at);
            if (!Box(s)) return;
            spots.Add(s);
        }

        private bool Box(Spot s)
        {
            var away = Vector3.ProjectOnPlane(s.at - Eyes, Vector3.up).normalized;
            s.box = Crate(s.at + away * 0.13f + Vector3.up * 0.12f, Quaternion.LookRotation(away));
            if (s.box == null) return false;
            s.box.TryGetComponent(out s.grab);
            s.home = s.box.transform.position;
            s.since = Time.time;
            s.touched = false;
            return true;
        }

        // A real paper box of the game's (it breaks, and may be thrown), but never one with a bomb or a surprise in it.
        private GameObject Crate(Vector3 at, Quaternion turn)
        {
            var prefab = Set.boxes.Length > 0 ? Set.boxes[Dice(Set.boxes.Length)] : null;
            if (prefab == null) return null;
            var nursery = new GameObject("Nursery");
            nursery.SetActive(false);
            var made = Instantiate(prefab, at, turn, nursery.transform);
            foreach (var b in made.GetComponentsInChildren<MonoBehaviour>(true))
                if (b is Game.Enemies.BoxBomb || b is Game.Enemies.SpitterBox) DestroyImmediate(b);
            made.transform.localScale = prefab.transform.localScale * P.crateScale;
            made.transform.SetParent(Things, true);
            Destroy(nursery);
            Puff(at, 0.6f);
            return made;
        }

        private void Watch(Spot s)
        {
            if (s.free) return;
            if (s.box != null)
            {
                s.touched |= Handled(s.box, s.grab);
                var moved = s.box.transform.position - s.home;
                float side = new Vector2(moved.x, moved.z).magnitude;
                bool held = s.grab != null && s.grab.isSelected;
                // (By hand a little will do: there may be something right behind it.)
                if (side < (s.touched ? 0.18f : 0.3f) && !(held && moved.y > 0.22f)) return;
                // (Pushed off by the furniture that came down with it: another one. By the player: that's it.)
                if (!s.touched && s.back < 2 && Time.time < s.since + 3f)
                {
                    s.back++;
                    Destroy(s.box);
                    if (!Box(s)) GiveUp("no box to put back");
                    return;
                }
            }
            s.free = true;
            Step();
            s.shoot.Raise();
            Shoot = s.shoot;
            Answer(s.shoot.Heart);
            foreach (var other in spots)
                if (!other.free) StartCoroutine(ShowNext(s.shoot, other.at));
        }

        private static IEnumerator ShowNext(GreenShoot shoot, Vector3 at)
        {
            yield return new WaitForSeconds(1f);
            if (shoot != null) shoot.Point(at);
        }

        // Has the player had a hand in it? Held, or a hand or fist right by it.
        private static bool Handled(GameObject thing, XRGrabInteractable grab)
        {
            if (grab != null && HeldThings.InUse(grab)) return true;
            return Hand(thing.transform.position) < 0.55f;
        }

        // The next box rocks, the leaf under it taps: every second and a half, stronger when nothing happens for a while.
        private void Rock()
        {
            if (Time.time < nextRock) return;
            nextRock = Time.time + (Quiet > P.cueSeconds ? 1.2f : 1.9f);
            foreach (var s in spots)
            {
                if (s.free || s.box == null) continue;
                s.shoot.Tap();
                if (s.box.TryGetComponent(out Rigidbody body) && !body.isKinematic && (s.grab == null || !s.grab.isSelected))
                    body.angularVelocity += s.box.transform.right * (Quiet > P.cueSeconds ? 1.7f : 1.1f);
                Sound(P.tapSound, s.box.transform.position, 0.5f, 1.1f);
                GreenPuff(s.shoot.Tip + Vector3.up * 0.05f, Quiet > P.cueSeconds ? 0.35f : 0.22f);
                return;
            }
        }

        // It slides at the shoot, slowly, with its way shown on the floor. A hand on it, something in its way, or it's gone: stopped.
        private IEnumerator Slide(Spot s)
        {
            yield return new WaitForSeconds(0.9f);
            var side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(s.at - Eyes, Vector3.up).normalized);
            var way = Vector3.zero;
            float far = 0f;
            foreach (float turn in new[] { 0f, 25f, -25f, 180f, 155f, 205f, 50f, 130f })
            {
                var d = Quaternion.Euler(0f, turn, 0f) * side;
                float clear = Physics.BoxCast(s.at + Vector3.up * 0.3f, new Vector3(0.24f, 0.12f, 0.05f), d, out var hit, Quaternion.LookRotation(d), 1.9f, Physics.AllLayers, QueryTriggerInteraction.Ignore) ? hit.distance : 1.9f;
                var end = s.at + d * clear;
                if (Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.z)) > Half - 0.4f) clear -= Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.z)) - (Half - 0.4f);
                if (clear > far + 0.2f) { far = clear; way = d; }
            }
            // (No room for it to slide: nothing to stop.)
            if (far < 0.8f)
            {
                Step();
                yield break;
            }
            far -= 0.25f;
            slider = Crate(s.at + way * far + Vector3.up * 0.12f, Quaternion.LookRotation(way));
            if (slider == null)
            {
                Step();
                yield break;
            }
            slider.TryGetComponent(out sliderGrab);
            s.shoot.FaceTo(slider.transform.position);
            s.shoot.Tremble(1f);
            s.shoot.Lean(-way, 0.25f);
            Shoot = s.shoot;
            var line = Line("Slide Way", 0.3f);
            Sound(P.gatherSound, slider.transform.position, 0.8f, 0.7f);
            yield return new WaitForSeconds(P.warnSeconds);
            var body = slider != null ? slider.GetComponent<Rigidbody>() : null;
            // (The floor doesn't hold it back while it slides.)
            var solids = slider != null ? slider.GetComponentsInChildren<Collider>() : new Collider[0];
            var grips = System.Array.ConvertAll(solids, c => c.sharedMaterial);
            var slick = new PhysicsMaterial("Slide") { staticFriction = 0f, dynamicFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
            foreach (var c in solids) c.sharedMaterial = slick;
            float speed = far / Mathf.Max(3f, P.slideSeconds), next = 0f;
            var was = slider != null ? slider.transform.position : s.at;
            float stuck = 0f;
            bool hitIt = false;
            while (slider != null && body != null)
            {
                var gap = Vector3.ProjectOnPlane(s.at - slider.transform.position, Vector3.up);
                if ((sliderGrab != null && sliderGrab.isSelected) || Hand(slider.transform.position) < 0.34f) break;
                if (Vector3.ProjectOnPlane(Feet - slider.transform.position, Vector3.up).magnitude < 0.42f) break;
                if (gap.magnitude < 0.3f) { hitIt = true; break; }
                // Something in its way, or knocked off it.
                stuck = (slider.transform.position - was).magnitude < speed * Time.deltaTime * 0.3f ? stuck + Time.deltaTime : 0f;
                was = slider.transform.position;
                if (stuck > 1f || Vector3.Cross(way, -gap).magnitude > 0.3f) break;
                var v = gap.normalized * speed;
                body.linearVelocity = new Vector3(v.x, Mathf.Min(0f, body.linearVelocity.y), v.z);
                Along(line, slider.transform.position + Vector3.up * 0.05f, s.at + Vector3.up * 0.05f, P.shadow);
                if (Time.time > next)
                {
                    next = Time.time + 0.5f;
                    ShadowPuff(slider.transform.position - gap.normalized * 0.2f, 0.25f);
                }
                yield return null;
            }
            line.enabled = false;
            for (int i = 0; i < solids.Length; i++) if (solids[i] != null) solids[i].sharedMaterial = grips[i];
            Destroy(slick);
            s.shoot.Tremble(0f);
            if (hitIt)
            {
                s.shoot.Flatten(-way);
                Sound(P.missSound, s.at, 0.8f);
                float tap = 0f;
                while (s.shoot.Bent && !TouchIt && s.shoot.Far(NearestHand(s.shoot.Tip)) > P.touchReach)
                {
                    if (Time.time > tap)
                    {
                        tap = Time.time + 1.3f;
                        s.shoot.Tap();
                    }
                    yield return null;
                }
            }
            Step();
            Answer(s.shoot.Heart);
            yield return new WaitForSeconds(0.8f);
        }

        protected override void StepAside()
        {
            foreach (var s in spots)
            {
                if (s.shoot != null)
                {
                    GreenPuff(s.shoot.Heart, 0.4f);
                    s.shoot.Sink();
                }
                Away(s.box, s.grab);
            }
            Away(slider, sliderGrab);
            foreach (var box in company) Away(box, box != null ? box.GetComponent<XRGrabInteractable>() : null);
            company.Clear();
            spots.Clear();
            Shoot = null;
            base.StepAside();
        }

        // (One in the player's hand stays a box like any other.)
        private void Away(GameObject box, XRGrabInteractable grab)
        {
            if (box == null) return;
            if (grab != null && grab.isSelected)
            {
                box.transform.SetParent(transform.parent, true);
                return;
            }
            Puff(box.transform.position, 0.5f);
            Destroy(box);
        }
    }

    /// <summary>
    /// Living Room: two seals of shadow drain a little plant of its colour, and he throws slow balls at it. Each ball wears the
    /// sign of one seal. Catch it and throw it back, knock it back with a fist, or break a seal with anything thrown or by hand.
    /// A ball that gets through only lies there: one more to throw. Each seal broken gives the plant half its colour back.
    /// Won before (Defence): a bug sits on one seal and hops over to the other now and then; hit it and the seal is open a while.
    /// </summary>
    public class ReturnToSender : GreenEncounter
    {
        private class Seal
        {
            public Transform root, sign;
            public MeshRenderer light;
            public LineRenderer drain;
            public HitTarget target;
            public LightSign.Shape shape;
            public bool broken;
            public float flash;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly List<Seal> seals = new();
        private readonly List<SlowBall> balls = new();
        private Transform thrower, bug;
        private Vector3 hides;
        private MaterialPropertyBlock block;
        private int covered = -1, turn;
        private float openUntil, swapAt, hopping = -1f, nextThrow;
        private Vector3 hopFrom;

        /// <summary>For tests and the bot.</summary>
        public IReadOnlyList<SlowBall> Balls => balls;
        public Vector3? OpenSeal { get { for (int i = 0; i < seals.Count; i++) if (!seals[i].broken && !Covered(i)) return seals[i].root.position; return null; } }
        public Vector3? AnySeal { get { foreach (var s in seals) if (!s.broken) return s.root.position; return null; } }
        public bool HasCover => covered >= 0;

        protected override Vector3 OutAt() => hides;

        protected override IEnumerator Protect()
        {
            block = new MaterialPropertyBlock();
            Goal = 2;
            var look = Ahead;
            var side = Vector3.Cross(Vector3.up, look);
            Plant(Clear(Feet + look * 0.85f - side * 0.3f, 0.25f));
            Shoot.Colour = 0.15f;
            Shoot.Lean(side, 0.35f);
            yield return new WaitForSeconds(0.5f);
            hides = Clear(Feet + look * 3.3f, 0.4f);
            var him = Look(Set.PumpkinOf(Variant.room), hides, Set.pumpkinScale);
            if (him != null)
            {
                thrower = him.transform;
                thrower.rotation = Quaternion.LookRotation(-look);
                Puff(hides + Vector3.up * 0.3f, 1f);
            }
            Put(LightSign.Shape.Star, look, -31f);
            Put(LightSign.Shape.Diamond, look, 31f);
            if (Defence) Cover(0);
            yield return new WaitForSeconds(0.8f);
            nextThrow = Time.time + 0.4f;
            while (Done < Goal)
            {
                Show();
                Tidy();
                if (Defence) Swap();
                if (Time.time >= nextThrow && !Up())
                {
                    yield return Throw();
                    nextThrow = Time.time + (Easy ? P.throwRest * 0.6f : P.throwRest);
                }
                yield return null;
            }
            Show();
            // The last one broke: it shakes him too.
            if (thrower != null)
            {
                ShadowPuff(hides + Vector3.up * 0.5f, 1.2f);
                GreenPuff(hides + Vector3.up * 0.4f, 0.8f);
                Destroy(thrower.gameObject);
            }
            Shoot.Point(hides);
            yield return new WaitForSeconds(0.4f);
        }

        // ------------------------------------------------------------------------------------------------ the seals

        // Over the furniture on that side, at a height to throw at.
        private void Put(LightSign.Shape shape, Vector3 look, float angle)
        {
            var at = Vector3.zero;
            float best = float.MinValue;
            foreach (float more in new[] { 0f, 8f, -8f, 16f, -14f })
                foreach (float far in new[] { 2.7f, 2.3f, 3.1f })
                {
                    var spot = Feet + Quaternion.Euler(0f, angle + Mathf.Sign(angle) * more, 0f) * look * far;
                    float most = Half - 0.5f;
                    if (Mathf.Abs(spot.x) > most || Mathf.Abs(spot.z) > most) continue;
                    float top = Physics.SphereCast(spot + Vector3.up * 2.2f, 0.12f, Vector3.down, out var hit, 2.2f, Physics.AllLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
                    var here = new Vector3(spot.x, Mathf.Clamp(top + 0.36f, Mathf.Min(1f, Eyes.y * 0.7f), Mathf.Min(1.5f, Eyes.y)), spot.z);
                    bool seen = !Physics.Linecast(Eyes, here, Physics.AllLayers, QueryTriggerInteraction.Ignore) || !Physics.SphereCast(Eyes, 0.1f, here - Eyes, out _, (here - Eyes).magnitude - 0.4f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                    float worth = (seen ? 3f : 0f) + (top > 0.3f && top < 1.3f ? 1f : 0f) - Mathf.Abs(more) * 0.02f - Mathf.Abs(far - 2.7f) * 0.3f;
                    if (worth <= best) continue;
                    best = worth;
                    at = here;
                }
            if (best == float.MinValue) at = new Vector3(Feet.x, 1.1f, Feet.z) + Quaternion.Euler(0f, angle, 0f) * look * 2.3f;
            var root = new GameObject("Shadow Seal " + shape).transform;
            root.SetParent(Things, false);
            root.position = at;
            root.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(at - Eyes, Vector3.up));
            var s = new Seal { root = root, shape = shape, light = LightSign.Make(shape, root, P.band, P.sealSize) };
            s.sign = s.light.transform;
            LightSign.Make(LightSign.Shape.Ring, root, P.band, P.sealSize * 1.35f).SetPropertyBlock(Lit(P.shadow * 0.6f));
            s.target = HitTarget.Make(root.gameObject, hit => Struck(s), P.sealSize * 0.62f);
            root.gameObject.AddComponent<ThrowAssistTarget>();
            s.drain = Line("Drain", 0.05f);
            seals.Add(s);
            ShadowPuff(at, 0.8f);
            StartCoroutine(Grow(root, 0.35f));
        }

        private MaterialPropertyBlock Lit(Color colour)
        {
            colour.a = 1f;
            block.SetColor(BaseColor, colour);
            return block;
        }

        private void Show()
        {
            for (int i = 0; i < seals.Count; i++)
            {
                var s = seals[i];
                if (s.broken) continue;
                s.flash = Mathf.MoveTowards(s.flash, 0f, Time.deltaTime / 0.5f);
                bool shut = Covered(i);
                float k = shut ? 0.35f : 0.9f + 0.25f * Mathf.Sin(Time.time * 3f + i) + s.flash;
                s.light.SetPropertyBlock(Lit(Color.Lerp(P.shadow, Color.white, 0.35f * s.flash + 0.15f) * k));
                s.sign.localRotation = Quaternion.Euler(0f, 0f, 6f * Mathf.Sin(Time.time * 1.3f + i * 2f));
                Along(s.drain, Shoot.Heart, s.root.position, P.shadow * (0.35f + 0.2f * Mathf.Sin(Time.time * 6f + i)));
            }
        }

        private void Struck(Seal s)
        {
            int i = seals.IndexOf(s);
            if (s.broken || Won || GaveUp || Over) return;
            if (Covered(i))
            {
                KnockCover();
                return;
            }
            Break(s);
        }

        private void Break(Seal s)
        {
            if (s.broken) return;
            s.broken = true;
            var at = s.root.position;
            Step();
            ShadowPuff(at, 1f);
            Sound(Set.breakSound, at, 0.9f);
            s.drain.enabled = false;
            Destroy(s.root.gameObject);
            Shoot.Colour = 0.15f + 0.85f * Done / Goal;
            Answer(Shoot.Heart);
            if (bug != null && Done >= Goal) BugOff();
        }

        // ------------------------------------------------------------------------------------------------ the balls

        private bool Up()
        {
            foreach (var b in balls) if (b != null && b.Flying) return true;
            return false;
        }

        private IEnumerator Throw()
        {
            // The sign of a seal that's still there: in turn, and never a covered one first.
            int mark = -1;
            for (int i = 0; i < seals.Count; i++)
            {
                int at = (turn + i) % seals.Count;
                if (seals[at].broken) continue;
                if (mark < 0 || Covered(mark)) mark = at;
            }
            if (mark < 0) yield break;
            turn = mark + 1;
            var from = hides + Vector3.up * 0.75f;
            if (thrower != null) StartCoroutine(Hop());
            seals[mark].flash = 1f;
            Sound(Laugh(), from, 0.6f);
            Shoot.Tremble(0.6f);
            var ball = SlowBall.Make(Set.headLook, Things, from, P.ballSize);
            ball.Mark = mark;
            ball.Arrived = Landed;
            ball.Struck = SentBack;
            balls.Add(ball);
            var sign = LightSign.Make(seals[mark].shape, ball.transform, P.band, P.ballSize * 1.5f / Mathf.Max(0.01f, ball.transform.lossyScale.x));
            sign.SetPropertyBlock(Lit(Color.Lerp(P.shadow, Color.white, 0.4f) * 1.2f));
            StartCoroutine(FaceEyes(sign.transform, ball));
            // (Its way ends at the planter: past the player's hands, never at the face.)
            ball.Fly(Shoot.Heart, P.throwSeconds * (Easy ? P.easierTimes : 1f), 0.5f);
            Sound(P.gatherSound, from, 0.7f);
            yield return null;
        }

        private IEnumerator Hop()
        {
            for (float t = 0f; t < 1f && thrower != null; t += Time.deltaTime / 0.5f)
            {
                thrower.position = hides + Vector3.up * (0.25f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            if (thrower != null) thrower.position = hides;
        }

        private static IEnumerator FaceEyes(Transform sign, SlowBall ball)
        {
            while (sign != null && ball != null)
            {
                var to = Eyes - ball.transform.position;
                if (to.sqrMagnitude > 0.01f)
                {
                    sign.position = ball.transform.position + to.normalized * 0.16f;
                    sign.rotation = Quaternion.LookRotation(-to);
                }
                yield return null;
            }
        }

        // It got to the plant: that shakes, and there's one more ball to throw. Nothing is lost.
        private void Landed(SlowBall ball)
        {
            Misses++;
            Shoot.Tremble(0f);
            Shoot.Lean(Shoot.transform.position - hides, 0.7f);
            ShadowPuff(Shoot.Heart, 0.5f);
            Sound(P.missSound, Shoot.Heart, 0.7f);
            StartCoroutine(StandUp());
            // It rolls off on the player's side.
            var way = Vector3.ProjectOnPlane(Eyes - Shoot.transform.position, Vector3.up).normalized;
            ball.Body.linearVelocity = way * 0.9f + Vector3.up * 0.6f;
        }

        private IEnumerator StandUp()
        {
            yield return new WaitForSeconds(1.6f);
            if (Shoot != null && !Won) Shoot.Lean(Vector3.Cross(Vector3.up, Shoot.transform.position - hides), 0.35f);
        }

        // Knocked back: it flies home to the seal whose sign it wears.
        private void SentBack(SlowBall ball)
        {
            Shoot.Tremble(0f);
            if (ball.Mark < seals.Count && !seals[ball.Mark].broken) StartCoroutine(Home(ball, seals[ball.Mark]));
        }

        private IEnumerator Home(SlowBall ball, Seal s)
        {
            Sound(Set.hitSound, ball.transform.position, 0.9f);
            var a = ball.transform.position;
            var b = s.root.position;
            var top = (a + b) * 0.5f + Vector3.up * 0.4f;
            float seconds = Mathf.Clamp((b - a).magnitude / 6f, 0.25f, 0.7f);
            foreach (var c in ball.GetComponents<Collider>()) c.enabled = false;
            ball.Body.isKinematic = true;
            for (float t = 0f; t < 1f && ball != null; t += Time.deltaTime / seconds)
            {
                ball.transform.position = Vector3.Lerp(Vector3.Lerp(a, top, t), Vector3.Lerp(top, b, t), t);
                yield return null;
            }
            if (ball != null)
            {
                Puff(ball.transform.position, 0.5f);
                Destroy(ball.gameObject);
            }
            Struck(s);
        }

        // Never more than a few lying about (the oldest goes), and always two within reach.
        private void Tidy()
        {
            balls.RemoveAll(b => b == null);
            int near = 0, loose = 0;
            SlowBall oldest = null;
            foreach (var b in balls)
            {
                if (b.Flying || b.Grab.isSelected) { near++; continue; }
                loose++;
                bool close = Vector3.ProjectOnPlane(b.transform.position - Eyes, Vector3.up).magnitude < 1.3f && b.transform.position.y > -0.3f;
                if (close) near++;
                if (Time.time - b.BusyAt > (close ? 6f : 2f) && (oldest == null || b.BusyAt < oldest.BusyAt)) oldest = b;
            }
            if (loose > P.mostBalls && oldest != null)
            {
                balls.Remove(oldest);
                Puff(oldest.transform.position, 0.4f);
                Destroy(oldest.gameObject);
                return;
            }
            // A step behind: two hang ready by the plant, at the height of the hands.
            if ((Quiet < P.cueSeconds && Misses == 0) || near >= 2 || Up()) return;
            var side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(Shoot.transform.position - Eyes, Vector3.up).normalized);
            foreach (float hand in new[] { 1f, -1f })
            {
                var at = new Vector3(Eyes.x, Mathf.Max(0.55f, Eyes.y - 0.55f), Eyes.z) + Vector3.ProjectOnPlane(Shoot.transform.position - Eyes, Vector3.up).normalized * 0.45f + side * (hand * 0.4f);
                bool taken = false;
                foreach (var b in balls) taken |= (b.transform.position - at).sqrMagnitude < 0.09f;
                if (taken) continue;
                var ball = SlowBall.Make(Set.headLook, Things, at, P.ballSize);
                HangsInReach.Make(ball.gameObject, at);
                balls.Add(ball);
                Puff(at, 0.4f);
                return;
            }
        }

        // ------------------------------------------------------------------------------------------------ the bug on a seal

        private bool Covered(int i) => i == covered && Time.time >= openUntil && hopping < 0f;

        private void Cover(int i)
        {
            var look = ModelLook.Make(P.coverBug, Things, P.coverBugScale, true);
            if (look == null) return;
            look.Turn = 0f;
            look.transform.position = seals[i].root.position;
            bug = look.transform;
            covered = i;
            swapAt = Time.time + P.swapSeconds;
            Puff(bug.position, 0.5f);
        }

        // It shakes a second, then hops over to the other one.
        private void Swap()
        {
            if (bug == null || covered < 0) return;
            bool aside = Time.time < openUntil;
            var seat = seals[covered];
            int other = 1 - covered;
            if (seat.broken)
            {
                // Its seat is gone: over to the last one.
                if (seals[other].broken) { BugOff(); return; }
                openUntil = 0f;
                HopTo(other);
                return;
            }
            var to = Quaternion.LookRotation(Vector3.ProjectOnPlane(Eyes - bug.position, Vector3.up) + Vector3.forward * 0.001f);
            bug.rotation = Quaternion.Slerp(bug.rotation, to, 6f * Time.deltaTime);
            if (hopping >= 0f)
            {
                hopping += Time.deltaTime / 0.6f;
                bug.position = Vector3.Lerp(hopFrom, Seat(covered), hopping) + Vector3.up * (0.4f * Mathf.Sin(Mathf.Clamp01(hopping) * Mathf.PI));
                if (hopping >= 1f) hopping = -1f;
                return;
            }
            if (aside)
            {
                // Knocked off: dizzy on the floor below, till it climbs back.
                bug.position = Vector3.Lerp(bug.position, new Vector3(seat.root.position.x, 0.02f, seat.root.position.z), 8f * Time.deltaTime);
                bug.Rotate(0f, 0f, 160f, Space.Self);
                swapAt = Time.time + P.swapSeconds;
                return;
            }
            float left = swapAt - Time.time;
            bug.position = Seat(covered) + (left < 1f ? Random.insideUnitSphere * 0.02f : Vector3.zero);
            if (left > 0f) return;
            // (On the last one it lets go by itself now and then: never shut for good.)
            if (seals[other].broken) openUntil = Time.time + P.openSeconds;
            else HopTo(other);
        }

        private void HopTo(int seal)
        {
            hopFrom = bug.position;
            covered = seal;
            hopping = 0f;
            swapAt = Time.time + P.swapSeconds;
            Sound(P.tapSound, hopFrom, 0.7f, 1.4f);
        }

        private Vector3 Seat(int i) => seals[i].root.position + (Eyes - seals[i].root.position).normalized * 0.12f - Vector3.up * 0.12f;

        private void KnockCover()
        {
            openUntil = Time.time + P.openSeconds;
            // (The next ball comes at once: in time for the open seal.)
            nextThrow = Mathf.Min(nextThrow, Time.time + 0.3f);
            Sound(Set.hitSound, bug != null ? bug.position : hides, 0.9f, 0.8f);
            if (bug != null) Puff(bug.position, 0.5f);
            seals[covered].flash = 1f;
        }

        private void BugOff()
        {
            if (bug != null)
            {
                Puff(bug.position, 0.6f);
                Destroy(bug.gameObject);
            }
            bug = null;
            covered = -1;
        }

        protected override void StepAside()
        {
            foreach (var s in seals)
                if (!s.broken && s.root != null)
                {
                    ShadowPuff(s.root.position, 0.6f);
                    s.drain.enabled = false;
                    Destroy(s.root.gameObject);
                    s.broken = true;
                }
            foreach (var b in balls)
            {
                if (b == null) continue;
                if (b.Grab.isSelected || HeldThings.InUse(b.Grab))
                {
                    b.transform.SetParent(transform.parent, true);
                    continue;
                }
                Puff(b.transform.position, 0.4f);
                Destroy(b.gameObject);
            }
            balls.Clear();
            BugOff();
            if (thrower != null) Destroy(thrower.gameObject);
            if (Shoot != null && !GaveUp) Shoot.Colour = 1f;
            base.StepAside();
        }
    }

    /// <summary>
    /// Playroom: a toy bridge with two gaps, and a little green light that wants across. Put a block in each gap (it needs no
    /// care: near enough is in). The light runs one piece further each time, then all the way, and shows where he hides.
    /// Won before (Defence): the second gap is a fork, and the light flashes which way it wants to go.
    /// </summary>
    public class BuildItBack : GreenEncounter, IMendBridge
    {
        private class Gap
        {
            public Vector3 at;
            public LineRenderer frame;
            public bool filled;
            public Transform block;
        }

        private readonly List<Gap> gaps = new();
        private readonly List<Vector3> way = new();
        private readonly List<XRGrabInteractable> blocks = new();
        private readonly List<Vector3> trays = new();
        private readonly List<float> restingSince = new();
        private readonly List<bool> away = new();
        private Transform bridge, glow;
        private Vector3 hides, along;
        private float thick, length, glowAt;
        private int next, wrong = -1;
        private bool going;

        /// <summary>For tests and the bot: the block to take, and where it goes (and where it doesn't).</summary>
        public XRGrabInteractable NextBlock { get { foreach (var b in blocks) if (b != null) return b; return null; } }
        public Vector3 NextGap => next < gaps.Count ? gaps[next].at : hides;
        public Vector3? WrongGap => wrong >= 0 && next == 1 ? gaps[wrong].at : null;
        public float Snap => P.snapReach * (Misses >= 2 || Easy ? P.easierTimes : 1f);

        protected override Vector3 OutAt() => hides;

        protected override IEnumerator Protect()
        {
            Goal = HuntSettings.By(b => b.gaps, 2);
            var look = Ahead;
            along = Vector3.Cross(Vector3.up, look);
            var middle = Clear(Feet + look * 0.95f, 0.5f);
            look = Vector3.ProjectOnPlane(middle - Feet, Vector3.up).normalized;
            along = Vector3.Cross(Vector3.up, look);
            float high = Mathf.Min(0.72f, Eyes.y * 0.44f);
            length = P.spanLength;
            thick = length / 3f;
            hides = Clear(Feet + look * 2.4f + along * 0.9f, 0.4f);
            bridge = new GameObject("Toy Bridge").transform;
            bridge.SetParent(Things, false);
            // Pier, gap, pier, gap, pier: from the player's left to their right.
            Vector3 At(float spans, float back = 0f) => middle + along * (spans * length) + look * back + Vector3.up * high;
            Deck(At(-2f), high);
            Deck(At(0f), high);
            AddGap(At(-1f));
            // Which of the two ways it wants (Defence), or the only one.
            float fork = thick * 1.7f;
            int right = Defence ? Dice(2) : 0;
            if (!Defence)
            {
                AddGap(At(1f));
                Deck(At(2f), high);
            }
            else
            {
                float back = right == 0 ? fork : -fork;
                Deck(At(2f, back), high);
                Deck(At(2f, -back), high);
                AddGap(At(1f, back));
                AddGap(At(1f, -back));
                wrong = 2;
            }
            float turn = Defence ? (right == 0 ? fork : -fork) : 0f;
            var up = Vector3.up * (thick * 0.5f + 0.045f);
            way.Add(At(-2f) + up);
            way.Add(At(-1.45f) + up);
            way.Add(At(0.45f) + up);
            way.Add(At(1f, turn) + up);
            way.Add(At(2f, turn) + up);
            // The shoot waits at the other end.
            Shoot = GreenShoot.Make(Things, At(2f, turn) + Vector3.up * (thick * 0.5f), P.shootHeight * 0.75f, P.leaf);
            Shoot.FaceTo(Eyes);
            Shoot.Lean(along, 0.3f);
            Shoot.Grow();
            StartCoroutine(Grow(bridge, 0.4f));
            Puff(middle + Vector3.up * high, 1f);
            Sound(P.growSound, Shoot.Heart, 0.6f);
            var spark = LightSign.Make(LightSign.Shape.Star, Things, P.band, 0.11f);
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", P.green);
            spark.SetPropertyBlock(tint);
            glow = spark.transform;
            glow.position = way[0];
            // The two blocks hang ready, one at each hand.
            for (int i = 0; i < 2; i++)
            {
                trays.Add(new Vector3(Feet.x, Mathf.Max(0.55f, Eyes.y - 0.55f), Feet.z) + look * 0.42f + along * ((i == 0 ? -1f : 1f) * 0.42f));
                blocks.Add(null);
                restingSince.Add(-1f);
                away.Add(false);
                Bring(i);
            }
            yield return Run(way[1]);
            while (Done < Goal)
            {
                Light();
                for (int i = 0; i < blocks.Count; i++) Mind(i);
                // (All in, and more to do: the last one slips out again.)
                if (!going && glowAt >= Done + 1 && Done >= 2 && gaps[1].filled)
                {
                    going = true;
                    yield return Slip();
                    going = false;
                }
                if (!going && glowAt < Done + 1)
                {
                    going = true;
                    yield return Run(way[2]);
                    glowAt = Done + 1;
                    going = false;
                }
                yield return null;
            }
            foreach (var g in gaps) if (g.frame != null) g.frame.enabled = false;
            // Across: over the last one, to the shoot, and on to where he hides.
            yield return Run(way[2]);
            yield return Run(way[3]);
            yield return Run(way[4]);
            Answer(Shoot.Heart);
            while (Shoot.OpenOne()) { }
            Shoot.Point(hides);
            yield return Run(hides + Vector3.up * 0.5f);
            GreenPuff(hides + Vector3.up * 0.4f, 1f);
        }

        // ------------------------------------------------------------------------------------------------ the bridge

        private void Deck(Vector3 at, float high)
        {
            Piece(at, Quaternion.LookRotation(along));
            // What it stands on.
            float leg = high - thick * 0.5f;
            var post = Piece(new Vector3(at.x, leg * 0.5f, at.z), Quaternion.Euler(90f, 0f, 0f));
            if (post == null) return;
            var full = post.localScale;
            post.localScale = new Vector3(full.x, full.y, full.z * (leg / length));
        }

        // A toy block, its long side along Z before the turn: solid, but only a piece of the bridge.
        private Transform Piece(Vector3 at, Quaternion turn)
        {
            var prefab = Set.blocks.Length > 0 ? Set.blocks[Dice(Set.blocks.Length)] : null;
            var look = ModelLook.Make(prefab, bridge, length);
            if (look == null) return null;
            look.Turn = 0f;
            var root = new GameObject("Piece").transform;
            root.SetParent(bridge, false);
            var box = BoundsOf(look);
            var straight = box.size.x > box.size.z && box.size.x > box.size.y ? Quaternion.Euler(0f, 90f, 0f) : box.size.y > box.size.z ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            look.transform.SetParent(root, true);
            look.transform.localPosition = Vector3.zero;
            look.transform.localRotation = straight;
            root.SetPositionAndRotation(at, turn);
            var solid = root.gameObject.AddComponent<BoxCollider>();
            solid.size = new Vector3(thick, thick, length);
            return root;
        }

        private void AddGap(Vector3 at)
        {
            var g = new Gap { at = at, frame = Line("Gap", 0.02f) };
            float a = length * 0.46f, b = thick * 0.5f;
            var look = Vector3.Cross(along, Vector3.up);
            g.frame.loop = true;
            g.frame.positionCount = 4;
            g.frame.SetPositions(new[] { at + along * a + look * b, at - along * a + look * b, at - along * a - look * b, at + along * a - look * b });
            gaps.Add(g);
        }

        // The gap that's next breathes green (both ways of a fork are drawn, the right one shines and its light flies there).
        private void Light()
        {
            for (int i = 0; i < gaps.Count; i++)
            {
                var g = gaps[i];
                bool now = i == next && i != wrong && !g.filled;
                g.frame.enabled = !g.filled && (now || i > next);
                float k = now ? 0.75f + 0.5f * Mathf.Sin(Time.time * 6f) : 0.18f;
                g.frame.widthMultiplier = now ? 0.028f : 0.014f;
                g.frame.startColor = g.frame.endColor = new Color(P.green.r * k, P.green.g * k, P.green.b * k, k);
            }
            if (next >= gaps.Count || going) return;
            // It leans out over the gap and comes back: this way.
            float reach = 0.5f - 0.5f * Mathf.Cos(Time.time * (Quiet > P.cueSeconds ? 5f : 3f));
            var home = way[next == 0 ? 1 : 2];
            var to = gaps[next].at + Vector3.up * (thick * 0.5f + 0.045f);
            glow.position = Vector3.Lerp(home, to, reach * 0.75f);
            Facing();
        }

        private void Facing()
        {
            var to = glow.position - Eyes;
            if (to.sqrMagnitude > 0.001f) glow.rotation = Quaternion.LookRotation(to);
            glow.localScale = Vector3.one * (0.11f * (1f + 0.25f * Mathf.Sin(Time.time * 8f)));
        }

        private IEnumerator Run(Vector3 to)
        {
            var from = glow.position;
            float seconds = Mathf.Clamp((to - from).magnitude / 0.9f, 0.15f, 1.6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                glow.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                Facing();
                for (int i = 0; i < blocks.Count; i++) if (Done < Goal) Mind(i);
                yield return null;
            }
            glow.position = to;
        }

        // ------------------------------------------------------------------------------------------------ the blocks

        private void Bring(int i)
        {
            var prefab = Set.blocks.Length > 0 ? Set.blocks[(i * 2 + 1) % Set.blocks.Length] : null;
            if (prefab == null) return;
            var made = LooseProp.Make("Toy Block", prefab, Things, trays[i], length * 0.94f, false, 40f);
            made.transform.rotation = Quaternion.LookRotation(along);
            HangsInReach.Make(made.gameObject, trays[i]);
            blocks[i] = made;
            restingSince[i] = -1f;
            away[i] = false;
            Puff(trays[i], 0.4f);
        }

        // In a gap: it's in. Lying somewhere for a while, or lost: back at the hand.
        private void Mind(int i)
        {
            var b = blocks[i];
            if (b == null) return;
            var at = b.transform.position;
            bool hangs = b.TryGetComponent(out HangsInReach h) && !h.Taken;
            if (hangs) return;
            if (next < gaps.Count && !gaps[next].filled && (at - gaps[next].at).magnitude < Snap * (b.isSelected ? 0.6f : 1f))
            {
                blocks[i] = null;
                Fill(b, gaps[next]);
                return;
            }
            if (wrong >= 0 && next == 1 && !b.isSelected && (at - gaps[wrong].at).magnitude < Snap * 0.8f)
            {
                // The other way: it doesn't hold, and comes back to the hand.
                Sound(P.missSound, at, 0.6f, 1.2f);
                Lost(i, b);
                return;
            }
            if (b.isSelected)
            {
                away[i] = true;
                restingSince[i] = -1f;
                return;
            }
            if (!away[i]) return;
            if (restingSince[i] < 0f) restingSince[i] = Time.time;
            if (Time.time - restingSince[i] > P.backSeconds || at.y < -0.4f || Vector3.ProjectOnPlane(at - Eyes, Vector3.up).magnitude > 4f) Lost(i, b);
        }

        private void Lost(int i, XRGrabInteractable b)
        {
            Misses++;
            Puff(b.transform.position, 0.4f);
            Destroy(b.gameObject);
            Bring(i);
        }

        private void Fill(XRGrabInteractable b, Gap g)
        {
            g.filled = true;
            g.block = b.transform;
            LooseProp.LetGo(b);
            if (b.TryGetComponent(out HangsInReach hangs)) Destroy(hangs);
            b.enabled = false;
            b.transform.SetParent(bridge, true);
            if (b.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            StartCoroutine(Settle(b.transform, g.at));
            Step();
            next++;
            Answer(g.at + Vector3.up * 0.1f);
            Sound(P.tapSound, g.at, 0.8f);
        }

        // The shadow pulls: the last block shakes, falls out, and a new one comes to the hand.
        private IEnumerator Slip()
        {
            yield return new WaitForSeconds(0.5f);
            var g = gaps[1];
            var b = g.block;
            Sound(Laugh(), g.at, 0.8f, 0.8f);
            for (float t = 0f; t < 0.9f && b != null; t += Time.deltaTime)
            {
                b.position = g.at + Random.insideUnitSphere * 0.018f;
                Facing();
                yield return null;
            }
            for (float t = 0f; t < 0.45f && b != null; t += Time.deltaTime)
            {
                b.position += Vector3.down * (3.2f * t * Time.deltaTime * 2f);
                b.Rotate(0f, 0f, 160f * Time.deltaTime, Space.Self);
                yield return null;
            }
            if (b != null)
            {
                Puff(b.position, 0.5f);
                Destroy(b.gameObject);
            }
            Sound(P.missSound, g.at, 0.6f);
            g.filled = false;
            g.block = null;
            next = 1;
            int hand = blocks.IndexOf(null);
            if (hand >= 0) Bring(hand);
        }

        private IEnumerator Settle(Transform b, Vector3 at)
        {
            var from = b.position;
            var turn = b.rotation;
            // (Its long side along the bridge, whichever way round is nearer. The box's own long side is Z or X.)
            var solid = b.GetComponent<BoxCollider>();
            var own = solid != null && solid.size.x > solid.size.z ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            var one = Quaternion.LookRotation(along) * own;
            var two = Quaternion.LookRotation(-along) * own;
            var end = Quaternion.Angle(turn, one) < Quaternion.Angle(turn, two) ? one : two;
            for (float t = 0f; t < 1f && b != null; t += Time.deltaTime / 0.18f)
            {
                b.SetPositionAndRotation(Vector3.Lerp(from, at, t), Quaternion.Slerp(turn, end, t));
                yield return null;
            }
            if (b != null) b.SetPositionAndRotation(at, end);
        }

        protected override void StepAside()
        {
            foreach (var b in blocks)
            {
                if (b == null) continue;
                if (b.isSelected)
                {
                    b.transform.SetParent(transform.parent, true);
                    continue;
                }
                Puff(b.transform.position, 0.4f);
                Destroy(b.gameObject);
            }
            blocks.Clear();
            if (glow != null) Destroy(glow.gameObject);
            foreach (var g in gaps) if (g.frame != null) g.frame.enabled = false;
            if (bridge != null)
            {
                Puff(bridge.childCount > 0 ? bridge.GetChild(0).position : bridge.position, 1f);
                Destroy(bridge.gameObject);
            }
            base.StepAside();
        }
    }
}
