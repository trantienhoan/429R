using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// A protection room (plan/game/429-Knight-Protects-the-Green.md): a little green shoot needs the Knight, and answers at
    /// once: it stands up, turns to them, opens a leaf. A mistake bends it; it's never lost, and a step that's done stays done.
    /// No clock is shown. Stuck: the shoot shows the way again, then it gets easier, then the laughing one comes out by himself
    /// (no reward). Its shoot is only a sign: no seed, no health, no item. Everything else is Encounter's: his way out, the
    /// dizzy break, the reward once a run.
    /// </summary>
    public abstract class GreenEncounter : Encounter
    {
        protected ProtectSettings P { get; private set; }
        /// <summary>The Knight has won before: the room's harder form (Defence).</summary>
        public bool Defence { get; protected set; }
        public GreenShoot Shoot { get; protected set; }

        /// <summary>What went wrong so far (it only makes things easier).</summary>
        public int Misses { get; protected set; }
        /// <summary>Hard going: slower, nearer, wider.</summary>
        protected bool Easy => Quiet > P.easierSeconds || Misses >= 2;

        /// <summary>For the bot, which has no hands: the shoot counts as touched.</summary>
        public bool TouchIt { get; set; }

        private float stepAt = -1f;
        private Transform stand;

        /// <summary>Seconds since the last step forward.</summary>
        protected float Quiet => stepAt < 0f ? 0f : Time.time - stepAt;

        protected sealed override IEnumerator Play()
        {
            P = ProtectSettings.I;
            if (P == null || P.leaf == null)
            {
                GiveUp("no Protect The Green settings");
                yield break;
            }
            stepAt = Time.time;
            Defence = GreenChallenge.Defends(Variant);
            GreenChallenge.Enter(Variant);
            yield return Protect();
            GreenSigns.Saved(Variant.room);
            if (Shoot != null) StartCoroutine(GreenSigns.Flicker(Shoot.Heart, OutAt()));
        }

        protected abstract IEnumerator Protect();

        /// <summary>One step done, for good.</summary>
        protected void Step()
        {
            Done++;
            stepAt = Time.time;
        }

        protected override void Update()
        {
            base.Update();
            if (stepAt < 0f || Over || Won || GaveUp) return;
            // One danger at a time: no box spits or rolls in while a shoot needs the Knight.
            Game.Enemies.BoxBomb.RestAll(0.5f);
            if (Quiet < P.mostQuietSeconds) return;
            StopAllCoroutines();
            GiveUp($"{Done} of {Goal}, nothing for {P.mostQuietSeconds:0} s");
        }

        /// <summary>The pillar, its soil and the shoot on it, here. The pillar is solid (a walk ends at it).</summary>
        protected void Plant(Vector3 at)
        {
            float high = Mathf.Min(P.standMost, Eyes.y * P.standShare);
            stand = new GameObject("Shoot Stand").transform;
            stand.SetParent(Things, false);
            stand.position = at;
            var pillar = ModelLook.Make(P.stand, stand, high, true);
            if (pillar != null) pillar.Turn = 0f;
            var soil = ModelLook.Make(P.soil, stand, 0.24f, true);
            if (soil != null)
            {
                soil.Turn = 0f;
                soil.transform.localPosition = Vector3.up * (high - 0.02f);
            }
            var solid = stand.gameObject.AddComponent<CapsuleCollider>();
            solid.radius = 0.13f;
            solid.height = high;
            solid.center = Vector3.up * high * 0.5f;
            Shoot = GreenShoot.Make(Things, at + Vector3.up * (high + 0.03f), P.shootHeight, P.leaf);
            Shoot.FaceTo(Eyes);
            StartCoroutine(Grow(stand, 0.45f));
            Puff(at + Vector3.up * 0.2f, 0.8f);
            Shoot.Grow();
            Sound(P.growSound, Shoot.Heart, 0.6f);
        }

        /// <summary>The shoot and its pillar go (it comes up somewhere else).</summary>
        protected void Uproot()
        {
            if (Shoot != null)
            {
                GreenPuff(Shoot.Heart, 0.5f);
                Shoot.Sink();
                Shoot = null;
            }
            if (stand == null) return;
            Puff(stand.position + Vector3.up * 0.25f, 0.6f);
            Destroy(stand.gameObject);
            stand = null;
        }

        /// <summary>The Green answers: it stands, turns to the Knight and opens a leaf.</summary>
        protected void Answer(Vector3 at)
        {
            Sound(P.saveSound, at, 0.55f, 0.95f + 0.08f * Done);
            GreenPuff(at, 0.5f);
            if (Shoot == null) return;
            Shoot.Raise();
            Shoot.FaceTo(Eyes);
            if (Shoot.OpenOne()) Sound(P.openSound, Shoot.Tip, 0.45f, 0.9f + 0.12f * Done);
        }

        protected void GreenPuff(Vector3 at, float size)
        {
            if (P.greenPuff != null) Game.EffectPool.Play(P.greenPuff, at, size);
        }

        protected void ShadowPuff(Vector3 at, float size)
        {
            if (P.shadowPuff != null) Game.EffectPool.Play(P.shadowPuff, at, size);
        }

        /// <summary>Where the hand nearest to a point is, open or a fist (far off, with none).</summary>
        protected static Vector3 NearestHand(Vector3 at)
        {
            var best = Vector3.one * 1000f;
            foreach (var fist in Fist.All)
                if (fist != null && fist.isActiveAndEnabled && (fist.Knuckles - at).sqrMagnitude < (best - at).sqrMagnitude) best = fist.Knuckles;
            return best;
        }

        /// <summary>How far the nearest hand is from a point (metres).</summary>
        protected static float Hand(Vector3 at) => (NearestHand(at) - at).magnitude;

        /// <summary>A soft line of light, off till it's drawn.</summary>
        protected LineRenderer Line(string name, float wide, int points = 2)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Things, false);
            var made = go.AddComponent<LineRenderer>();
            made.sharedMaterial = P.band;
            made.widthMultiplier = wide;
            made.positionCount = points;
            made.numCapVertices = 4;
            made.textureMode = LineTextureMode.Stretch;
            made.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            made.receiveShadows = false;
            made.enabled = false;
            return made;
        }

        protected static void Along(LineRenderer line, Vector3 a, Vector3 b, Color colour)
        {
            line.enabled = true;
            line.SetPosition(0, a);
            line.SetPosition(1, b);
            line.startColor = line.endColor = colour;
        }

        protected override void StepAside()
        {
            if (Shoot != null)
            {
                GreenPuff(Shoot.Heart, 0.5f);
                Shoot.Sink();
                Shoot = null;
            }
            if (stand == null) return;
            Puff(stand.position + Vector3.up * 0.25f, 0.8f);
            Destroy(stand.gameObject);
            stand = null;
        }
    }

    /// <summary>
    /// Bedroom: he throws dark shots out of the shadow at a little green shoot. A wide band shows each one's way before it
    /// leaves; put anything in it: a pillow, a hand, a shield, yourself. Three stopped, and the last one goes back to him.
    /// Never at the player: the shots go to the shoot, and a miss only bends it (a gentle touch raises it, and counts).
    /// Won before (Defence): they come from two sides in turn, and a green light runs along the next one's way first.
    /// </summary>
    public class TakeCover : GreenEncounter
    {
        private const int BandPoints = 18;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly RaycastHit[] hits = new RaycastHit[16];
        private static readonly Collider[] near = new Collider[16];

        private readonly List<GameObject> pillows = new();
        private readonly Vector3[] band = new Vector3[BandPoints];
        private readonly Vector3[] sides = new Vector3[2];
        private LineRenderer line, sweep;
        private Transform shot;
        private Vector3 from, over, to;
        private int side;
        private float nextPillowLook;

        /// <summary>For tests and the bot: a shot is on its way, where it is, and where to stand something in it.</summary>
        public bool Flying { get; private set; }
        public Vector3 ShotAt => shot != null ? shot.position : from;
        public Vector3 GuardAt => At(0.84f);
        public Vector3 Shadow => from;
        /// <summary>What stopped the last one: hand, body, shield, or the thing's name.</summary>
        public string StoppedBy { get; private set; } = "";
        public IReadOnlyList<GameObject> Pillows => pillows;

        // He falls out of the shadow he threw from.
        protected override Vector3 OutAt() => Clear(new Vector3(from.x, 0f, from.z), 0.4f);

        protected override IEnumerator Protect()
        {
            Goal = HuntSettings.By(b => b.coverShots, Mathf.Max(1, Variant.goalCount));
            bool wide = WideRooms.CoverOn;
            var at = Clear(Feet + Ahead * (wide ? WideRooms.I.coverAhead : P.coverAhead), 0.25f);
            Plant(at);
            yield return new WaitForSeconds(0.7f);
            PickSides();
            line = Line("Band", 0.17f, BandPoints);
            sweep = Line("Green Sweep", 0.12f, BandPoints);
            Hang(1f);
            Hang(-1f);
            // The first one only once the player has seen what stands there.
            float seen = 0f, latest = Time.time + 8f;
            while (seen < 0.8f && Time.time < latest)
            {
                seen = Sees(Shoot.Heart, 42f) && Sees(from, 70f) ? seen + Time.deltaTime : 0f;
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);
            // (Two places: over there for the second half.)
            int first = wide ? Mathf.Max(1, Goal / 2) : Goal;
            while (Done < Goal)
            {
                Pillows_();
                if (!Moved && Done >= first)
                {
                    yield return Move(at);
                    continue;
                }
                yield return One();
            }
            // The last one goes back where it came from.
            yield return Back();
            Shoot.Point(OutAt());
        }

        /// <summary>The shoot is in its second place, and where that is (tests).</summary>
        public bool Moved { get; private set; }
        public Vector3 Stands => Shoot != null ? Shoot.transform.position : Vector3.zero;

        // It goes down here, a green light runs over the floor, and it comes up again some steps away. The shots wait till the
        // player had time to come along, and to see where they'll come from.
        private IEnumerator Move(Vector3 was)
        {
            Moved = true;
            var w = WideRooms.I;
            var to_ = was;
            float best = float.MinValue;
            var look = Ahead;
            for (int i = 0; i < 12; i++)
            {
                var way = Quaternion.Euler(0f, i * 30f, 0f) * look;
                var spot = was + way * w.coverStep;
                float most = Half - 0.9f;
                if (Mathf.Abs(spot.x) > most || Mathf.Abs(spot.z) > most || !Free(spot, 0.3f, 1f)) continue;
                // (In view, and with room on both sides for the shots.)
                float worth = Vector3.Dot(way, look) - 0.25f * Mathf.Max(Mathf.Abs(spot.x), Mathf.Abs(spot.z)) + Dice(0f, 0.2f);
                if (worth <= best) continue;
                best = worth;
                to_ = spot;
            }
            // (No room: it stays where it is.)
            if (best <= float.MinValue) yield break;
            Shoot.Point(to_);
            Sound(P.tapSound, Shoot.Heart, 0.8f);
            yield return new WaitForSeconds(0.9f);
            for (float t = 0f, puff = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                if (t >= puff)
                {
                    puff += 0.2f;
                    GreenPuff(Vector3.Lerp(was, to_, t) + Vector3.up * 0.25f, 0.3f);
                }
                yield return null;
            }
            Uproot();
            Plant(to_);
            Shoot.Raise();
            PickSides();
            side = 0;
            // Seen from there: the shadow gathers where the next one will come from, so there's time to step in.
            ShadowPuff(from, 0.8f);
            Sound(Laugh(), from, 0.8f);
            float seen = 0f, until = Time.time + 8f, least = Time.time + w.coverWarn;
            while ((seen < 0.8f || Time.time < least) && Time.time < until)
            {
                Pillows_();
                seen = Sees(Shoot.Heart, 45f) && Vector3.ProjectOnPlane(Shoot.transform.position - Eyes, Vector3.up).magnitude < 1.9f ? seen + Time.deltaTime : 0f;
                yield return null;
            }
        }

        // Where the shots come from: the clearest ways to the shoot, one on each hand; the first is the clearer one.
        private void PickSides()
        {
            var look = Vector3.ProjectOnPlane(Shoot.transform.position - Eyes, Vector3.up).normalized;
            if (look.sqrMagnitude < 0.5f) look = Ahead;
            float most = Half - 0.45f;
            int first = Dice(2);
            for (int i = 0; i < 2; i++)
            {
                float hand = (i == 0) == (first == 0) ? 1f : -1f;
                float best = float.MinValue;
                foreach (float more in new[] { 0f, 12f, -12f, 24f, -24f, 36f })
                {
                    var way = Quaternion.Euler(0f, hand * (P.shotAngle + more), 0f) * look;
                    var spot = Shoot.transform.position + way * P.shotFrom;
                    spot = new Vector3(Mathf.Clamp(spot.x, -most, most), P.shotHigh, Mathf.Clamp(spot.z, -most, most));
                    Aim(spot);
                    float worth = Mathf.Min(P.shotFrom, Vector3.ProjectOnPlane(spot - Shoot.Heart, Vector3.up).magnitude) - Mathf.Abs(more) * 0.01f - Blocked() * 2f;
                    if (worth <= best) continue;
                    best = worth;
                    sides[i] = spot;
                }
            }
            Aim(sides[0]);
        }

        private void Aim(Vector3 spot)
        {
            from = spot;
            to = Shoot.Heart;
            over = (from + to) * 0.5f + Vector3.up * 0.45f;
        }

        private Vector3 At(float t) => Vector3.Lerp(Vector3.Lerp(from, over, t), Vector3.Lerp(over, to, t), t);

        // How much of the way something stands in already (0 to 1).
        private float Blocked()
        {
            int bad = 0;
            for (int i = 0; i < 8; i++)
                if (Physics.CheckSphere(At(i / 9f), P.shotSize * 0.6f, Physics.AllLayers, QueryTriggerInteraction.Ignore)) bad++;
            return bad / 8f;
        }

        private static bool Sees(Vector3 at, float within) => Camera.main != null && Vector3.Angle(Camera.main.transform.forward, at - Eyes) < within;

        // ------------------------------------------------------------------------------------------------ the pillows

        // One in reach beside the shoot, on this hand.
        private void Hang(float hand)
        {
            if (P.pillow == null) return;
            var to_ = Vector3.ProjectOnPlane(Shoot.transform.position - Eyes, Vector3.up).normalized;
            // (Low and to the side, lying flat: at the hand, out of the view.)
            var at = new Vector3(Eyes.x, Mathf.Max(0.5f, Eyes.y - 0.72f), Eyes.z) + to_ * 0.4f + Vector3.Cross(Vector3.up, to_) * (hand * 0.56f);
            // (Not Things': one in the player's hand stays theirs when the room is cleared.)
            var made = Instantiate(P.pillow, at, Quaternion.LookRotation(to_) * Quaternion.Euler(0f, 90f, 0f), transform.parent);
            HangsInReach.Make(made, at);
            pillows.Add(made);
            Puff(at, 0.18f);
        }

        // Always one the player can use: held, hanging, or lying near.
        private void Pillows_()
        {
            if (Time.time < nextPillowLook) return;
            nextPillowLook = Time.time + 1f;
            pillows.RemoveAll(p => p == null || !p.activeInHierarchy);
            foreach (var p in pillows)
                if (Vector3.ProjectOnPlane(p.transform.position - Eyes, Vector3.up).magnitude < 1.8f && p.transform.position.y > -0.3f) return;
            if (pillows.Count >= P.mostPillows)
            {
                var old = pillows.Find(p => !p.TryGetComponent(out XRGrabInteractable g) || !g.isSelected);
                if (old == null) return;
                pillows.Remove(old);
                Puff(old.transform.position, 0.5f);
                Destroy(old);
            }
            Hang(Random.value < 0.5f ? 1f : -1f);
        }

        // ------------------------------------------------------------------------------------------------ a shot

        private IEnumerator One()
        {
            float easy = Easy ? P.easierTimes : 1f;
            if (Defence && Done + Misses > 0) side = 1 - side;
            Aim(sides[side]);
            if (Defence) yield return Sweep();
            // The shadow gathers, and the band shows the way.
            shot = Ball();
            ShadowPuff(from, 0.7f);
            Sound(P.gatherSound, from, 0.7f);
            Shoot.Tremble(0.7f);
            var away = Vector3.ProjectOnPlane(to - from, Vector3.up);
            if (!Shoot.Bent) Shoot.Lean(away, 0.22f);
            float warn = P.warnSeconds * easy;
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / warn);
                Band(line, P.shadow, 0f, Mathf.Clamp01(k * 1.6f), 0.35f + 0.65f * k);
                shot.localScale = Vector3.one * (Mathf.SmoothStep(0.05f, 1f, k));
                shot.position = from + Random.insideUnitSphere * (0.012f * k);
                yield return null;
            }
            Sound(Laugh(), from, 0.6f);
            Flying = true;
            string by = "";
            var was = from;
            float puffAt = 0f;
            for (float t = 0f; t < 1f && by.Length == 0; t += Time.deltaTime / (P.flySeconds * easy))
            {
                var now = At(t);
                by = Stopped(was, now, easy);
                was = now;
                shot.position = now;
                shot.Rotate(0f, 240f * Time.deltaTime, 90f * Time.deltaTime);
                Band(line, P.shadow, t, 1f, 1f);
                if (Time.time >= puffAt)
                {
                    puffAt = Time.time + 0.22f;
                    ShadowPuff(now, 0.22f);
                }
                yield return null;
            }
            Flying = false;
            line.enabled = false;
            Shoot.Tremble(0f);
            var where = shot.position;
            Destroy(shot.gameObject);
            shot = null;
            if (by.Length > 0)
            {
                // Soft: it's caught, and what's left of it is green.
                StoppedBy = by;
                Step();
                Answer(where);
                yield return new WaitForSeconds(P.restSeconds);
                yield break;
            }
            Misses++;
            ShadowPuff(Shoot.Heart, 0.5f);
            Sound(P.missSound, Shoot.Heart, 0.8f);
            Shoot.Flatten(away);
            // A gentle touch raises it, and that counts too.
            float until = Time.time + P.touchSeconds, tap = Time.time + 0.8f;
            while (Time.time < until && Shoot.Bent)
            {
                if (Touched())
                {
                    StoppedBy = "touch";
                    Step();
                    Answer(Shoot.Tip);
                    yield return new WaitForSeconds(P.restSeconds);
                    yield break;
                }
                if (Time.time > tap)
                {
                    tap = Time.time + 1.3f;
                    Shoot.Tap();
                }
                yield return null;
            }
        }

        private bool Touched()
        {
            if (TouchIt) return true;
            foreach (var fist in Fist.All)
                if (fist != null && fist.isActiveAndEnabled && Shoot.Far(fist.Knuckles) < P.touchReach) return true;
            return false;
        }

        // What stands in the shot's way between here and here: "" for nothing.
        private string Stopped(Vector3 a, Vector3 b, float easy)
        {
            float size = P.shotSize * 0.5f;
            foreach (var fist in Fist.All)
                if (fist != null && fist.isActiveAndEnabled && FromLine(a, b, fist.Knuckles) < size + P.handReach * easy) return "hand";
            var eyes = Eyes;
            if (GuardShield.Up && FromLine(a, b, eyes + Ahead * 0.4f) < size + 0.42f) return "shield";
            // Their own body, from the head down.
            var mid = (a + b) * 0.5f;
            var body = new Vector3(eyes.x, Mathf.Clamp(mid.y, 0.2f, eyes.y), eyes.z);
            if (FromLine(a, b, body) < size + P.bodyReach) return "body";
            // Anything loose: a pillow in the hand or in the air, a box pushed there.
            int n = Physics.OverlapSphereNonAlloc(b, size * easy, near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Loose(near[i])) return near[i].attachedRigidbody.name;
            var way = b - a;
            if (way.sqrMagnitude < 0.000001f) return "";
            n = Physics.SphereCastNonAlloc(a, size * easy, way.normalized, hits, way.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Loose(hits[i].collider)) return hits[i].rigidbody.name;
            return "";
        }

        private static bool Loose(Collider c)
        {
            var body = c != null ? c.attachedRigidbody : null;
            // (One that still hangs where it came stops nothing: only what the player had a hand in.)
            if (body == null || (body.TryGetComponent(out HangsInReach hangs) && !hangs.Taken)) return false;
            return !body.isKinematic || body.TryGetComponent(out XRGrabInteractable _);
        }

        private static float FromLine(Vector3 a, Vector3 b, Vector3 p)
        {
            var d = b - a;
            float k = d.sqrMagnitude > 0.0000001f ? Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude) : 0f;
            return (a + d * k - p).magnitude;
        }

        // ------------------------------------------------------------------------------------------------ what it looks like

        // A small dark copy of him (whatever the theme dresses him as).
        private Transform Ball()
        {
            var holder = new GameObject("Dark Shot").transform;
            holder.SetParent(Things, false);
            holder.position = from;
            var look = ModelLook.Make(Set.headLook, holder, P.shotSize);
            if (look == null) return holder;
            look.Turn = 0f;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, new Color(0.2f, 0.1f, 0.32f));
            block.SetColor(EmissionColor, P.shadow * 0.35f);
            foreach (var r in look.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
            return holder;
        }

        // The way from this share of it to that one.
        private void Band(LineRenderer on, Color colour, float start, float end, float strong)
        {
            if (end - start < 0.01f)
            {
                on.enabled = false;
                return;
            }
            on.enabled = true;
            for (int i = 0; i < BandPoints; i++) band[i] = At(Mathf.Lerp(start, end, i / (BandPoints - 1f)));
            on.SetPositions(band);
            colour *= strong;
            colour.a = strong;
            on.startColor = colour * 0.55f;
            on.endColor = colour;
        }

        // Her light runs along the next one's way, from the shoot to the shadow.
        private IEnumerator Sweep()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
            {
                Band(sweep, P.green, Mathf.Clamp01(1f - t * 1.25f), Mathf.Clamp01(1.25f - t * 1.25f), 1f);
                yield return null;
            }
            sweep.enabled = false;
        }

        // The last one flies back into the shadow, green, and shakes him out of it.
        private IEnumerator Back()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                Band(sweep, P.green, Mathf.Clamp01(1f - t * 1.2f), Mathf.Clamp01(1.3f - t * 1.2f), 1.2f);
                yield return null;
            }
            sweep.enabled = false;
            ShadowPuff(from, 1.2f);
            GreenPuff(from, 0.8f);
            Sound(Set.breakSound, from, 0.9f, 0.9f);
        }

        protected override void StepAside()
        {
            Flying = false;
            if (shot != null) Destroy(shot.gameObject);
            shot = null;
            if (line != null) line.enabled = false;
            if (sweep != null) sweep.enabled = false;
            foreach (var p in pillows)
                if (p != null && p.TryGetComponent(out HangsInReach hangs)) hangs.LetFall();
            base.StepAside();
        }
    }
}
