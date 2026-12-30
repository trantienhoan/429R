using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Menus;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Adventure
{
    /// <summary>
    /// The endless hammers of gate 1's field: a see-through hammer waits at each empty hand. A fresh squeeze of the grip there
    /// gives a real one (a normal grab wins: then the hand holds that), letting go throws it, and the see-through one is back at
    /// once. Each hand by itself; a grip that stays held never throws or takes another.
    /// - The one in the hand is a real XR thing picked up in the usual way, but it has no collider, no FSM and no health: nothing
    ///   else can take it, wear it or keep it. One for each hand, for good; it's only ever hidden.
    /// - The ones in the air are looks moved here (no bodies): they break one piece of cover and go on, and are spent on the
    ///   first slime, the floor, a second piece or the field's edge. A spent one hits nothing more, but it bounces off, falls and
    ///   lies in the snow till it's gone (user 2026-12-26: "the hammer should fly out and gone after few seconds (7 seconds)").
    ///   The oldest goes first when they run out.
    /// - The throw is worked out here on purpose, not by Throw Assist: the game's own throwing help and the Throw Power upgrade
    ///   stay out of it, so everyone's score is worth the same.
    /// - While it's on, a hand is never a fist, a finger light, a beam or half a shield; all of it is back when it stops.
    /// </summary>
    public class RangeHammers : MonoBehaviour
    {
        /// <summary>One thrown hammer.</summary>
        public class Thrown
        {
            public Transform look;
            public Renderer[] parts;
            /// <summary>It can still hit something.</summary>
            public bool on;
            /// <summary>It's there to be seen: flying, falling or lying.</summary>
            public bool shown;
            public bool lies;
            public Vector3 at, speed;
            public Vector3 axis;
            public float spin, since;
            public int attack;
            // It went through a piece of cover: the next slime gives a little more.
            public bool smashed;
            public RangePiece last;
            public XRBaseInputInteractor hand;
            /// <summary>It hit, and goes in a flash: since when (below 0: it doesn't).</summary>
            public float flash = -1f;
        }

        private class Hand
        {
            public XRBaseInputInteractor by;
            public bool left, was, armed;
            public GameObject held, ghost;
            public XRGrabInteractable grab;
            public readonly Vector3[] at = new Vector3[Kept];
            public readonly float[] when = new float[Kept];
            public int next;
            public float ghostAt;
        }

        private const int Kept = 24;
        // The fastest stretch this long, of the last moment this long (seconds): people let go a little late.
        private const float Stretch = 0.045f, Moment = 0.13f;

        /// <summary>A thrown one hit something that counts: which, where, and whether it had gone through cover.</summary>
        public Action<RangeMark, Vector3, Thrown> Struck;
        /// <summary>A thrown one is spent without having hit anything that counts.</summary>
        public Action<Thrown> Wasted;
        /// <summary>One left a hand.</summary>
        public Action<Thrown> Threw;

        /// <summary>For the checks.</summary>
        public int Throws { get; private set; }
        public int Given { get; private set; }
        public int PutAway { get; private set; }
        public int Flying
        {
            get
            {
                int n = 0;
                foreach (var f in flying) if (f.on) n++;
                return n;
            }
        }
        /// <summary>Thrown ones to be seen: in the air, falling or lying.</summary>
        public int Shown
        {
            get
            {
                int n = 0;
                foreach (var f in flying) if (f.shown) n++;
                return n;
            }
        }
        public int Held
        {
            get
            {
                int n = 0;
                foreach (var h in hands) if (h.grab != null && h.grab.isSelected) n++;
                return n;
            }
        }
        /// <summary>This hand, while it holds one (null: it doesn't).</summary>
        public Transform HandWith(bool left)
        {
            foreach (var h in hands) if (h.left == left && h.by != null && h.grab != null && h.grab.isSelected) return h.by.transform;
            return null;
        }
        public int Ghosts
        {
            get
            {
                int n = 0;
                foreach (var h in hands) if (h.ghost != null && h.ghost.activeSelf) n++;
                return n;
            }
        }
        public Vector3 LastSpeed { get; private set; }
        public IReadOnlyList<Thrown> All => flying;

        private readonly List<Hand> hands = new();
        private readonly List<Thrown> flying = new();
        private readonly List<(Behaviour part, bool on)> hushed = new();
        private WinterField field;
        private WinterRangeSettings set;
        private Transform rig;
        private bool on, quietWas, resting, quick;

        private float Faster => quick && set.fastThrow ? set.throwFast / Mathf.Max(1f, set.throwMost) : 1f;
        /// <summary>How many have gone in a flash (tests).</summary>
        public int Flashed { get; private set; }

        /// <summary>Quick: the Infinity Hammer's trial (Winter Range Settings, Hammer Flash).</summary>
        public static RangeHammers Make(WinterField field, XROrigin origin, bool quick = false)
        {
            var made = new GameObject("Hammers").AddComponent<RangeHammers>();
            made.transform.SetParent(field.transform, false);
            made.field = field;
            made.set = field.Set;
            made.quick = quick;
            made.rig = origin.transform;
            foreach (var by in origin.GetComponentsInChildren<NearFarInteractor>(true)) made.Add(by);
            for (int i = 0; i < Mathf.Max(2, made.set.hammers - made.hands.Count); i++)
            {
                var look = made.Look("Thrown Hammer", made.transform, made.set.hammer);
                made.flying.Add(new Thrown { look = look, parts = look.GetComponentsInChildren<Renderer>() });
            }
            made.Measure();
            foreach (var f in made.flying) f.look.gameObject.SetActive(false);
            return made;
        }

        private Transform Look(string name, Transform under, GameObject prefab)
        {
            var look = prefab != null ? Instantiate(prefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            look.name = name;
            foreach (var c in look.GetComponentsInChildren<Collider>()) Destroy(c);
            if (prefab == null) look.transform.localScale = new Vector3(0.1f, 0.1f, 0.3f);
            look.transform.SetParent(under, false);
            foreach (var r in look.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return look.transform;
        }

        private void Add(NearFarInteractor by)
        {
            var hand = new Hand { by = by, left = by.handedness == InteractorHandedness.Left };
            // Made while it's off, so it wakes knowing how it's held.
            var held = new GameObject(hand.left ? "Left Hammer" : "Right Hammer");
            held.SetActive(false);
            held.transform.SetParent(transform, false);
            var body = held.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var grab = held.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.attachEaseInTime = 0f;
            grab.useDynamicAttach = false;
            grab.retainTransformParent = false;
            grab.trackScale = false;
            grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
            grab.selectExited.AddListener(args => LetGo(hand, args.isCanceled));
            Look("Look", held.transform, set.hammer);
            if (set.handOnHammer) Game.Weapons.HandOnHandle.ShowOn(held, Vector3.zero, new Vector3(0f, 1f, 1f).normalized, 0.7f);
            hand.held = held;
            hand.grab = grab;
            held.SetActive(true);
            Park(hand);
            hand.ghost = Look(hand.left ? "Left Hammer Outline" : "Right Hammer Outline", by.transform, quick ? set.hammer : set.outline).gameObject;
            hand.ghost.SetActive(false);
            hands.Add(hand);
        }

        // ------------------------------------------------------------------------------------------------ on and off

        /// <summary>The hands give hammers from now on.</summary>
        public void Open()
        {
            if (on) return;
            on = true;
            Hush(true);
            foreach (var h in hands)
            {
                // (Already squeezed: let go first.)
                h.was = true;
                h.armed = true;
                h.next = 0;
                for (int i = 0; i < Kept; i++) h.when[i] = -9f;
            }
        }

        /// <summary>No more: what's held is put away unthrown, and the hands are the player's own again.</summary>
        public void Shut()
        {
            if (!on) return;
            on = false;
            foreach (var h in hands)
            {
                PutBack(h);
                if (h.ghost != null) h.ghost.SetActive(false);
            }
            Hush(false);
        }

        private void OnDestroy()
        {
            Shut();
            foreach (var f in flying) f.on = f.shown = false;
            foreach (var h in hands) if (h.ghost != null) Destroy(h.ghost);
            // (Taken once, they aren't under this any more: they'd stay behind, unseen, till the gate is left.)
            foreach (var h in hands) if (h.held != null) Destroy(h.held);
        }

        private void OnDisable() => Shut();

        // A grip here is a hammer and nothing else.
        private void Hush(bool hush)
        {
            if (hush)
            {
                hushed.Clear();
                foreach (var part in rig.GetComponentsInChildren<Behaviour>(true))
                {
                    if (!(part is Fist || part is FistBump || part is GuardShield)) continue;
                    hushed.Add((part, part.enabled));
                    part.enabled = false;
                }
                GuardShield.Clear();
                quietWas = FairyHand.Quiet;
                FairyHand.Quiet = true;
                return;
            }
            foreach (var (part, was) in hushed) if (part != null) part.enabled = was;
            hushed.Clear();
            FairyHand.Quiet = quietWas;
        }

        // ------------------------------------------------------------------------------------------------ the hands

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt > 0f)
                foreach (var f in flying)
                {
                    if (!f.shown) continue;
                    if (f.flash >= 0f)
                    {
                        // Up a little, then gone.
                        float t = (Time.time - f.flash) / set.flashSeconds;
                        f.look.localScale = Vector3.one * (t < 0.3f ? 1f + t : Mathf.Max(0.01f, 1.3f * (1f - t) / 0.7f));
                        if (t >= 1f) Vanish(f, false);
                        continue;
                    }
                    if (f.on) Move(f, dt);
                    else if (!f.lies) Fall(f, dt);
                    if (!f.on && Time.time - f.since >= set.gone) Vanish(f);
                }
            if (!on) return;
            bool paused = PauseMenu.IsPaused || PauseMenu.IsHeld;
            foreach (var h in hands) Tick(h, paused);
        }

        // (After the XR manager has given this frame's squeeze to whatever was in reach: it runs first.)
        private void Tick(Hand h, bool paused)
        {
            if (h.by == null) return;
            bool lost = HandTracking.Lost(h.left) || !h.by.isActiveAndEnabled;
            bool squeezed = h.by.logicalSelectState.isPerformed;
            bool holds = h.by.hasSelection;
            if (paused || lost)
            {
                // Nothing is thrown by a menu or a controller that went to sleep; a new squeeze is needed after.
                PutBack(h);
                h.armed = false;
            }
            else
            {
                if (!squeezed) h.armed = true;
                else if (!h.was && h.armed && !holds) Give(h);
            }
            h.was = squeezed;
            var at = h.by.attachTransform;
            h.at[h.next] = rig.InverseTransformPoint(Swung(h));
            h.when[h.next] = Time.time;
            h.next = (h.next + 1) % Kept;

            bool show = !paused && !lost && !h.by.hasSelection;
            if (h.ghost.activeSelf != show)
            {
                h.ghost.SetActive(show);
                h.ghostAt = Time.time;
            }
            if (!show) return;
            h.ghost.transform.SetPositionAndRotation(at.position, at.rotation);
            h.ghost.transform.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, (Time.time - h.ghostAt) / 0.12f) * (1f + 0.03f * Mathf.Sin(Time.time * 4f)));
        }

        private void Give(Hand h)
        {
            var manager = h.by.interactionManager;
            if (manager == null || h.grab == null || h.grab.isSelected) return;
            var at = h.by.attachTransform;
            h.held.transform.SetPositionAndRotation(at.position, at.rotation);
            Show(h, true);
            manager.SelectEnter((IXRSelectInteractor)h.by, (IXRSelectInteractable)h.grab);
            if (h.grab.isSelected) Given++;
            else Park(h);
        }

        // Out of the hand without a throw.
        private void PutBack(Hand h)
        {
            if (h.grab == null || !h.grab.isSelected) return;
            resting = true;
            if (h.grab.interactionManager != null) h.grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)h.grab);
            resting = false;
            PutAway++;
            Park(h);
        }

        private void Park(Hand h)
        {
            Show(h, false);
            h.held.transform.localPosition = Vector3.down * 30f;
        }

        private static void Show(Hand h, bool show)
        {
            foreach (Transform t in h.held.transform) if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
        }

        private void LetGo(Hand h, bool cancelled)
        {
            var at = h.held.transform.position;
            var turn = h.held.transform.rotation;
            Show(h, false);
            if (!on || resting || cancelled || HandTracking.Lost(h.left)) return;
            Throw(h, at, turn, Speed(h));
            h.held.transform.localPosition = Vector3.down * 30f;
        }

        // What a throw is measured by: a spot a little up the handle, so a flick of the wrist counts. The controller's own place,
        // not the grip point: that one follows a frame late.
        private static Vector3 Swung(Hand h) => h.by.transform.TransformPoint(0f, 0.06f, 0.06f);

        // The hand's own speed as it let go, in the world (the rig's own moves and turns aren't in it).
        private Vector3 Speed(Hand h)
        {
            var now = rig.InverseTransformPoint(Swung(h));
            float time = Time.time;
            // The fastest stretch of the last moment. Never the drawing back before it: only what goes the way it went at the end.
            Vector3 best = Vector3.zero, last = Vector3.zero;
            for (int end = 0; end < Kept; end++)
            {
                var to = end == 0 ? now : h.at[(h.next - end + Kept * 2) % Kept];
                float at = end == 0 ? time : h.when[(h.next - end + Kept * 2) % Kept];
                if (time - at > Moment) break;
                for (int k = end + 1; k < Kept; k++)
                {
                    int i = (h.next - k + Kept * 2) % Kept;
                    float d = at - h.when[i];
                    if (d < Stretch) continue;
                    if (time - h.when[i] > Moment) break;
                    var v = (to - h.at[i]) / d;
                    if (end == 0) last = v;
                    if (v.sqrMagnitude > best.sqrMagnitude && Vector3.Dot(v, last) >= 0f) best = v;
                    break;
                }
            }
            return rig.TransformVector(best);
        }

        /// <summary>Throws one from here at the hand's speed (tests call it too).</summary>
        private void Throw(Hand h, Vector3 at, Quaternion turn, Vector3 hand)
        {
            var f = Free();
            f.on = f.shown = true;
            f.lies = false;
            f.flash = -1f;
            f.look.localScale = Vector3.one;
            f.at = at;
            f.since = Time.time;
            f.smashed = false;
            f.last = null;
            f.hand = h.by;
            f.attack = ++Throws;
            f.speed = Help(at, hand);
            LastSpeed = f.speed;
            var flat = Vector3.ProjectOnPlane(f.speed, Vector3.up);
            f.axis = flat.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, flat.normalized) : Vector3.right;
            f.spin = Mathf.Clamp(f.speed.magnitude * 75f, 60f, 900f);
            f.look.SetPositionAndRotation(at, turn);
            f.look.gameObject.SetActive(true);
            if (f.speed.magnitude > 3f) field.Sound(set.throwSound, at, set.throwVolume, UnityEngine.Random.Range(1.05f, 1.25f));
            Threw?.Invoke(f);
        }

        private Thrown Free()
        {
            Thrown oldest = null;
            foreach (var f in flying)
            {
                if (!f.shown) return f;
                // (A spent one before one that still flies.)
                if (oldest == null || (f.on == oldest.on ? f.since < oldest.since : oldest.on)) oldest = f;
            }
            oldest.on = false;
            return oldest;
        }

        // The hand's throw, a little faster if it's short and a little truer if it nearly points at a slime (a trial).
        private Vector3 Help(Vector3 at, Vector3 hand)
        {
            var v = Vector3.ClampMagnitude(hand * (set.throwTimes * Faster), set.throwMost * Faster);
            float speed = v.magnitude;
            if (hand.magnitude < set.dropBelow) return v;
            if (speed < set.helpSpeed) speed = Mathf.Lerp(speed, set.helpSpeed, Mathf.InverseLerp(set.dropBelow, 2.2f, hand.magnitude));
            v = v.normalized * speed;
            // A grip let go late sends it at the player's own feet: it leaves at least this much upward, unless a slime is nearly
            // in line lower down.
            var level = Vector3.ProjectOnPlane(v, Vector3.up);
            float pitch = Mathf.Atan2(v.y, level.magnitude) * Mathf.Rad2Deg, lifted = pitch;
            if (set.throwUp > 0f && pitch > -70f) lifted = Mathf.Max(pitch, set.throwUp);
            Vector3 Raised(float to) => (level.normalized * Mathf.Cos(to * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(to * Mathf.Deg2Rad)) * speed;
            if (lifted > pitch) v = Raised(lifted);
            if (set.helpTurn <= 0f || set.helpWithin <= 0f) return v;
            float g = -Physics.gravity.y * set.throwGravity;
            float least = set.helpWithin;
            Vector3 best = v, from = v;
            foreach (var m in field.marks)
            {
                if (m == null || !m.Open || m.what == RangeMark.What.Bell || (m.slime != null && !m.slime.Seen)) continue;
                var to = m.Middle - at;
                float seconds = to.magnitude / speed;
                to += (m.slime != null ? m.slime.Going : m.going) * seconds;
                var flat = Vector3.ProjectOnPlane(to, Vector3.up);
                float x = flat.magnitude, y = to.y, vv = speed * speed;
                float root = vv * vv - g * (g * x * x + 2f * y * vv);
                if (x < 0.3f || root < 0f) continue;
                float up = Mathf.Atan((vv - Mathf.Sqrt(root)) / (g * x));
                var wanted = flat / x * (Mathf.Cos(up) * speed) + Vector3.up * (Mathf.Sin(up) * speed);
                // (Anywhere between the way the hand went and the raised one.)
                var near = lifted > pitch ? Raised(Mathf.Clamp(up * Mathf.Rad2Deg, pitch, lifted)) : v;
                float off = Vector3.Angle(near, wanted);
                if (off >= least) continue;
                least = off;
                best = wanted;
                from = near;
            }
            v = from;
            return Vector3.RotateTowards(v, best, set.helpTurn * Mathf.Deg2Rad, 0f);
        }

        // ------------------------------------------------------------------------------------------------ in the air

        private void Move(Thrown f, float dt)
        {
            f.speed += Physics.gravity * (set.throwGravity * dt);
            var step = f.speed * dt;
            float far = step.magnitude;
            var way = far > 0.0001f ? step / far : Vector3.down;
            // At most: through one piece, then a slime or a second piece.
            for (int i = 0; i < 3 && far > 0.0001f; i++)
            {
                var piece = field.OnTheWay(f.at, way, far, set.hammerRadius, out float toPiece);
                RangeMark mark = null;
                float toMark = far;
                foreach (var m in field.marks)
                {
                    if (m == null || !m.Open || !Meets(f.at, way, far, set.hammerRadius + m.radius, m.Middle, out float t) || t > toMark) continue;
                    toMark = t;
                    mark = m;
                }
                if (mark != null && (piece == null || toMark <= toPiece))
                {
                    f.at += way * toMark;
                    Struck?.Invoke(mark, f.at, f);
                    if (quick) Flash(f, way);
                    else Spend(f, way, true);
                    return;
                }
                if (piece == null) break;
                f.at += way * toPiece;
                far -= toPiece;
                bool broke = field.Hit(piece, f.at + way * set.hammerRadius, f.speed);
                if (f.smashed || !broke)
                {
                    // The second one, or one that held: spent.
                    if (!broke) f.smashed = false;
                    Wasted?.Invoke(f);
                    Spend(f, way, true);
                    return;
                }
                f.smashed = true;
                f.last = piece;
                f.speed *= 0.86f;
            }
            f.at += way * far;
            f.look.position = f.at;
            f.look.rotation = Quaternion.AngleAxis(f.spin * dt, f.axis) * f.look.rotation;
            var off = f.at - field.transform.position;
            bool down = off.y < 0.1f, gone = off.x * off.x + off.z * off.z > 15f * 15f || Time.time - f.since > 4f;
            // (Never back down through the player's own head.)
            bool back = field.Head != null && f.speed.y < 0f && (f.at - field.Head.position).sqrMagnitude < 0.2f && Time.time - f.since > 0.25f;
            if (!down && !gone && !back) return;
            Wasted?.Invoke(f);
            if (back)
            {
                f.on = false;
                Vanish(f, false);
                return;
            }
            f.on = false;
            if (down) Land(f);
        }

        // It hit something: it hits nothing more, and comes back off it a little.
        private void Spend(Thrown f, Vector3 way, bool puff)
        {
            if (puff) field.Puff(f.at, 0.8f);
            f.on = false;
            f.look.position = f.at;
            var flat = Vector3.ProjectOnPlane(way, Vector3.up) * Mathf.Min(f.speed.magnitude, 8f);
            f.speed = flat * -0.2f + Vector3.up * 1.6f;
            f.spin *= -0.45f;
        }

        // It hit a slime: gone at once, a few splinters where it was. The hand has the next one already.
        private void Flash(Thrown f, Vector3 way)
        {
            f.on = false;
            f.flash = Time.time;
            f.look.position = f.at;
            Flashed++;
            field.Splinter(WinterRangeSettings.Stuff.Wood, f.at, Vector3.ProjectOnPlane(way, Vector3.up) * -2f, 0.6f);
            field.Splinter(WinterRangeSettings.Stuff.Gold, f.at, Vector3.up * 2f, 0.4f);
        }

        // A spent one on its way down.
        private void Fall(Thrown f, float dt)
        {
            f.speed += Physics.gravity * dt;
            var step = f.speed * dt;
            // (It doesn't go through what still stands.)
            float far = step.magnitude;
            if (far > 0.0001f && field.OnTheWay(f.at, step / far, far, 0.05f, out _) != null)
            {
                f.speed = new Vector3(f.speed.x * -0.3f, Mathf.Min(0f, f.speed.y), f.speed.z * -0.3f);
                step = f.speed * dt;
                if (field.OnTheWay(f.at, step.normalized, step.magnitude, 0.05f, out _) != null)
                {
                    // On top of something: it stays there.
                    f.lies = true;
                    return;
                }
            }
            f.at += step;
            f.look.position = f.at;
            f.look.rotation = Quaternion.AngleAxis(f.spin * dt, f.axis) * f.look.rotation;
            if (f.speed.y < 0f && Low(f) < field.transform.position.y) Land(f);
        }

        // On the snow: a short hop on, the first time or two, then it lies down flat.
        private void Land(Thrown f)
        {
            field.Puff(f.at, 0.8f);
            float hit = -f.speed.y;
            if (hit > 2.2f)
            {
                f.speed = new Vector3(f.speed.x * 0.4f, Mathf.Min(hit * 0.3f, 2f), f.speed.z * 0.4f);
                f.spin *= 0.5f;
                return;
            }
            f.lies = true;
            var turn = f.look.rotation;
            var along = Vector3.ProjectOnPlane(turn * longest, Vector3.up);
            if (along.sqrMagnitude < 0.001f) along = Vector3.ProjectOnPlane(turn * thinnest, Vector3.up);
            var up = (turn * thinnest).y >= 0f ? Vector3.up : Vector3.down;
            f.look.rotation = Quaternion.LookRotation(along.normalized, up) * Quaternion.Inverse(Quaternion.LookRotation(longest, thinnest));
            f.look.position = f.at;
            // (A little into the snow.)
            f.at.y += field.transform.position.y - 0.015f - Low(f);
            f.look.position = f.at;
        }

        // Its lowest point.
        private static float Low(Thrown f)
        {
            float low = f.at.y;
            foreach (var r in f.parts) low = Mathf.Min(low, r.bounds.min.y);
            return low;
        }

        private Vector3 longest = Vector3.forward, thinnest = Vector3.up;

        // Which way a hammer is long and which way it's thin, in its own space (its handle points half up, half forward).
        private void Measure()
        {
            if (flying.Count == 0) return;
            var look = flying[0].look;
            var filter = look.GetComponentInChildren<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            var b = filter.sharedMesh.bounds;
            var way = look.InverseTransformPoint(filter.transform.TransformPoint(b.center));
            var side = b.extents.x <= Mathf.Min(b.extents.y, b.extents.z) ? Vector3.right : b.extents.y <= b.extents.z ? Vector3.up : Vector3.forward;
            side = look.InverseTransformDirection(filter.transform.TransformDirection(side));
            way = Vector3.ProjectOnPlane(way, side);
            if (way.sqrMagnitude < 0.0001f) return;
            longest = way.normalized;
            thinnest = side.normalized;
        }

        private static bool Meets(Vector3 a, Vector3 way, float far, float r, Vector3 c, out float t)
        {
            var m = a - c;
            float b = Vector3.Dot(m, way), q = m.sqrMagnitude - r * r;
            t = 0f;
            if (q <= 0f) return true;
            if (b > 0f) return false;
            float d = b * b - q;
            if (d < 0f) return false;
            t = -b - Mathf.Sqrt(d);
            return t <= far;
        }

        private void Vanish(Thrown f, bool puff = true)
        {
            if (puff) field.Puff(f.look.position, 0.6f);
            f.on = f.shown = false;
            f.look.gameObject.SetActive(false);
        }

        /// <summary>The round is over: what's in the air hits nothing any more, it only falls.</summary>
        public void Sweep()
        {
            foreach (var f in flying) f.on = false;
        }
    }
}
