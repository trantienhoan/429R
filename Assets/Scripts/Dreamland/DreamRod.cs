using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace Game.Dreamland
{
    /// <summary>
    /// Cloud fishing. A flick of the rod (or the trigger) throws the bobber out on a drawn arc; it floats, something nibbles, and
    /// it waits as long as the player likes. The reel's crank turned with the other hand, or the trigger held, brings it in.
    /// The catch hangs in the air in front of the player until it's taken. Let the rod go and all of it just stops. The line
    /// is a drawn curve: nothing pulls the player.
    /// </summary>
    [RequireComponent(typeof(DreamToy))]
    public class DreamRod : MonoBehaviour, IDreamRestore
    {
        public enum Step { Idle, Cast, Float, Nibble, Back, Reveal, Show }

        [Header("The parts")]
        public Transform tip;
        [Tooltip("The reel's middle; its crank turns round the rod's side axis.")]
        public Transform reel;
        public Transform crank;
        [Tooltip("What the other hand turns (not under the rod: it follows it).")]
        public DreamHandle handle;
        public Transform bobber;
        public LineRenderer line;
        public ParticleSystem ripples;
        public DreamCatches catches;

        [Header("Casting")]
        [Tooltip("The rod's tip has to be this fast for a cast, in m/s...")]
        [Min(0.5f)] public float flickSpeed = 4.2f;
        [Tooltip("...and this much of it forwards.")]
        [Min(0f)] public float flickForward = 2.2f;
        [Tooltip("How far a cast goes: for a gentle one and for a strong one, in metres.")]
        public Vector2 castRange = new(5f, 11f);
        [Tooltip("The trigger's cast, in metres.")]
        [Min(1f)] public float triggerCast = 6.5f;
        [Min(0.1f)] public float castSeconds = 0.95f;
        [Min(0f)] public float castHigh = 1.6f;

        [Header("Waiting and reeling")]
        public Vector2 waitSeconds = new(4f, 10f);
        [Tooltip("While it nibbles, a chime this often, in seconds.")]
        [Min(1f)] public float chimeEvery = 5f;
        [Tooltip("Turns of the crank for the whole line.")]
        [Min(0.5f)] public float turns = 4f;
        [Tooltip("The trigger held: the whole line in this many seconds.")]
        [Min(0.3f)] public float triggerReel = 3f;

        [Header("The catch")]
        [Tooltip("In front of the player's eyes and under them, in metres.")]
        public Vector2 showAt = new(0.62f, 0.32f);
        [Min(0.1f)] public float revealSeconds = 0.7f;
        [Tooltip("Walk this far off and it goes back by itself, in metres.")]
        [Min(1f)] public float leaveRange = 5f;
        public GameObject revealEffect;

        [Header("Sounds")]
        public AudioClip[] castSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] plopSounds = System.Array.Empty<AudioClip>();
        public AudioClip[] chimes = System.Array.Empty<AudioClip>();
        public AudioClip[] clicks = System.Array.Empty<AudioClip>();
        public AudioClip[] revealSounds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.5f;

        public Step Now { get; private set; }
        public DreamToy Toy { get; private set; }
        /// <summary>How much of the line is in, 0-1.</summary>
        public float In { get; private set; }
        public DreamCatch Catch { get; private set; }
        public string LastName { get; private set; } = "";
        public int Casts { get; private set; }
        public int Caught { get; private set; }
        public Vector3 FloatsAt => lands;

        private const int Points = 16;
        private DreamIsland island;
        private DreamCatches.Entry hooked;
        private Vector3 lands, from, wasTip, show, tipSpeed;
        private Vector3 peak;
        private float since, waitFor, nextChime, wasTurn, clickAt, crankTurn, hush, letGoAt = -1f;
        private bool squeezed, trigger, hadTurn;

        private void Awake()
        {
            Toy = GetComponent<DreamToy>();
            island = GetComponentInParent<DreamIsland>();
        }

        private void Start()
        {
            Toy.Grab.activated.AddListener(OnPull);
            Toy.Grab.deactivated.AddListener(OnFree);
            Toy.Grabbed += OnTaken;
            Toy.Released += OnLetGo;
            Hide();
        }

        private void OnDestroy()
        {
            if (Toy == null || Toy.Grab == null) return;
            Toy.Grab.activated.RemoveListener(OnPull);
            Toy.Grab.deactivated.RemoveListener(OnFree);
            Toy.Grabbed -= OnTaken;
            Toy.Released -= OnLetGo;
        }

        private void OnPull(ActivateEventArgs _) => squeezed = trigger = true;
        private void OnFree(DeactivateEventArgs _) => squeezed = false;

        private void OnTaken(DreamToy _)
        {
            wasTip = tip.position;
            tipSpeed = peak = Vector3.zero;
            hush = Time.time + 0.5f;   // (picking it up isn't a cast)
            trigger = squeezed = false;
        }

        // (From hand to hand it leaves one and enters the other: the line stays out.)
        private void OnLetGo(DreamToy _)
        {
            squeezed = trigger = false;
            letGoAt = Time.time;
        }

        /// <summary>The line is in, whatever it did. What already hangs in the air stays there.</summary>
        public void Cancel()
        {
            squeezed = trigger = false;
            if (handle != null) handle.Drop();
            hooked = null;
            if (Now != Step.Show && Now != Step.Reveal) Set(Step.Idle);
            else if (Now == Step.Reveal && Catch != null) { Catch.transform.position = show; Set(Step.Show); }
        }

        private void Set(Step s)
        {
            Now = s;
            since = Time.time;
            if (s == Step.Idle) Hide();
        }

        private void Hide()
        {
            In = 0f;
            bobber.gameObject.SetActive(false);
            line.enabled = false;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool held = Toy.IsHeld;
            if (!held && letGoAt >= 0f && Time.time - letGoAt > 0.12f) { letGoAt = -1f; Cancel(); }
            if (handle != null)
            {
                handle.transform.position = reel.position;
                bool wants = held && Now is Step.Float or Step.Nibble or Step.Back;
                if (handle.gameObject.activeSelf != wants) { if (!wants) handle.Drop(); handle.gameObject.SetActive(wants); }
            }
            bool pulled = trigger;
            trigger = false;
            float reeled = held ? Reeled(dt) : 0f;
            switch (Now)
            {
                case Step.Idle:
                    if (held) Flick(dt, pulled);
                    break;
                case Step.Cast:
                {
                    float k = (Time.time - since) / castSeconds;
                    var at = Vector3.Lerp(from, lands, k);
                    at.y += Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * castHigh;
                    bobber.position = at;
                    if (k < 1f) break;
                    bobber.position = lands;
                    DreamSound.Play(plopSounds, lands, volume * 0.8f, new Vector2(1.2f, 1.4f));
                    Ripple(3);
                    waitFor = Random.Range(waitSeconds.x, waitSeconds.y);
                    squeezed = false;   // (the trigger that threw it doesn't reel it)
                    Set(Step.Float);
                    break;
                }
                case Step.Float:
                    bobber.position = lands + Vector3.up * (0.06f + 0.04f * Mathf.Sin(Time.time * 1.9f));
                    if (reeled > 0f) { In = 0f; Set(Step.Back); break; }
                    if (Time.time - since < waitFor) break;
                    Set(Step.Nibble);
                    nextChime = 0f;
                    break;
                case Step.Nibble:
                {
                    // Dips, and dips again, for ever.
                    float t = Mathf.Repeat(Time.time - since, 1.5f), dip = t < 0.55f ? Mathf.Sin(t / 0.55f * Mathf.PI * 2f) : 0f;
                    var at = Vector3.Lerp(lands, Under(), In);
                    bobber.position = at + Vector3.up * (-0.16f * Mathf.Abs(dip) + 0.04f * Mathf.Sin(Time.time * 1.9f));
                    if (Time.time > nextChime)
                    {
                        nextChime = Time.time + chimeEvery;
                        DreamSound.Play(chimes, Vector3.Lerp(lands, tip.position, 0.6f), volume, Vector2.one);
                        DreamHands.Tap(DreamHands.Holding(Toy.Grab));
                        Ripple(2);
                    }
                    if (reeled <= 0f) break;
                    hooked = catches != null ? catches.Next() : null;
                    In = 0f;
                    Set(Step.Back);
                    break;
                }
                case Step.Back:
                    In = Mathf.Clamp01(In + reeled);
                    bobber.position = Track(In);
                    if (hooked != null) bobber.position += new Vector3(Mathf.Sin(Time.time * 9f), 0f, Mathf.Cos(Time.time * 7f)) * (0.05f * (reeled > 0f ? 1f : 0.3f));
                    if (reeled > 0f && Time.time > clickAt)
                    {
                        clickAt = Time.time + 0.09f;
                        DreamSound.Play(clicks, reel.position, volume * 0.5f, new Vector2(0.95f, 1.1f) * (1f + In * 0.3f));
                        if (In < 0.8f && Random.value < 0.3f) Ripple(1);
                    }
                    if (In < 1f) break;
                    if (hooked == null) { Set(Step.Idle); hush = Time.time + 0.6f; }
                    else Reveal();
                    break;
                case Step.Reveal:
                {
                    if (Catch == null) { Set(Step.Idle); break; }
                    float k = Mathf.Clamp01((Time.time - since) / revealSeconds), e = 1f - (1f - k) * (1f - k);
                    var at = Vector3.Lerp(from, show, e);
                    at.y += Mathf.Sin(k * Mathf.PI) * 0.35f;
                    Carry(at);
                    if (k >= 1f) Set(Step.Show);
                    break;
                }
                case Step.Show:
                    if (Catch == null || Catch.Now != DreamCatch.Place.Hanging)
                    {
                        Catch = null;
                        Set(Step.Idle);
                        hush = Time.time + 0.8f;
                        break;
                    }
                    Carry(show + Vector3.up * (0.025f * Mathf.Sin(Time.time * 1.7f)));
                    var head = DreamHands.Head;
                    if (head != null && DreamHands.Flat(head.position, show) > leaveRange) { Catch.Leave(); Catch = null; Set(Step.Idle); }
                    break;
            }
            wasTip = tip.position;
            Draw(held);
        }

        // ------------------------------------------------------------------------------------------------ the cast

        private void Flick(float dt, bool pulled)
        {
            tipSpeed = Vector3.Lerp(tipSpeed, (tip.position - wasTip) / dt, 1f - Mathf.Exp(-30f * dt));
            if (Time.time < hush) { peak = Vector3.zero; return; }
            if (pulled)
            {
                var way = tip.position - reel.position;
                way.y = 0f;
                Throw(way, triggerCast);
                return;
            }
            float speed = tipSpeed.magnitude;
            if (speed > peak.magnitude) peak = tipSpeed;
            float strong = peak.magnitude;
            if (strong < flickSpeed) { peak = Vector3.MoveTowards(peak, Vector3.zero, dt * 12f); return; }
            // Past its fastest: out it goes, if that was forwards.
            if (speed > strong * 0.72f) return;
            var out_ = peak;
            peak = Vector3.zero;
            out_.y = 0f;
            var head = DreamHands.Head;
            var ahead = head != null ? head.forward : transform.forward;
            ahead.y = 0f;
            if (out_.magnitude < flickForward || Vector3.Dot(out_.normalized, ahead.normalized) < 0.2f) { hush = Time.time + 0.15f; return; }
            Throw(out_, Mathf.Lerp(castRange.x, castRange.y, Mathf.InverseLerp(flickSpeed, flickSpeed * 2.6f, strong)));
        }

        /// <summary>Throws the bobber that way; the clouds are never missed as long as they lie that way at all.</summary>
        public bool Throw(Vector3 way, float far)
        {
            if (Now != Step.Idle || way.sqrMagnitude < 0.0001f || island == null) return false;
            way.y = 0f;
            way.Normalize();
            var start = tip.position;
            var mid = island.transform.position;
            for (; far < 24f; far += 0.5f)
            {
                var at = start + way * far;
                if (DreamHands.Flat(at, mid) < island.radius + 2f || island.NearPier(at, 0.9f)) continue;
                from = start;
                at.y = DreamCloudSea.Height(at) + 0.03f;
                lands = at;
                Casts++;
                hooked = null;
                bobber.gameObject.SetActive(true);
                line.enabled = true;
                DreamSound.Play(castSounds, start, volume, new Vector2(0.95f, 1.1f));
                Set(Step.Cast);
                return true;
            }
            return false;   // (across the whole island: nothing happens)
        }

        // ------------------------------------------------------------------------------------------------ the reel

        // The share of the line that came in this frame, by the crank or the trigger.
        private float Reeled(float dt)
        {
            float got = 0f;
            var hand = handle != null && handle.IsHeld ? handle.Hand : null;
            if (hand != null)
            {
                var to = transform.InverseTransformPoint(DreamHands.At(hand)) - transform.InverseTransformPoint(reel.position);
                bool far = to.y * to.y + to.z * to.z > 0.0004f;
                float turn = Mathf.Atan2(to.z, to.y) * Mathf.Rad2Deg;
                if (far && hadTurn)
                {
                    float d = Mathf.DeltaAngle(wasTurn, turn);
                    // Either way round is fine.
                    got = Mathf.Min(Mathf.Abs(d), 70f) / (360f * turns);
                    if (Mathf.Abs(d) < 0.25f) got = 0f;
                    crankTurn = turn;
                }
                wasTurn = turn;
                hadTurn = far;
            }
            else hadTurn = false;
            if (squeezed && Now is Step.Float or Step.Nibble or Step.Back)
            {
                got = Mathf.Max(got, dt / triggerReel);
                if (squeezed) crankTurn += 540f * dt;
            }
            if (crank != null) crank.localRotation = Quaternion.Euler(crankTurn, 0f, 0f);
            return got;
        }

        private Vector3 Under() => tip.position + Vector3.down * 0.55f;

        // In along the clouds, up at the end.
        private Vector3 Track(float k)
        {
            var end = Under();
            var at = Vector3.Lerp(lands, end, k);
            float sea = DreamCloudSea.Height(at) + 0.03f;
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1f, k));
            at.y = Mathf.Lerp(Mathf.Min(sea, end.y), end.y, up);
            return at;
        }

        // ------------------------------------------------------------------------------------------------ the catch

        private void Reveal()
        {
            // The one before goes home, unless it has a nest or is held.
            for (int i = DreamCatch.All.Count - 1; i >= 0; i--) DreamCatch.All[i].Leave();
            from = bobber.position;
            var go = Instantiate(hooked.prefab, from, Quaternion.identity, island.transform);
            LastName = hooked.name;
            hooked = null;
            Caught++;
            Catch = go.GetComponent<DreamCatch>();
            Catch.Hang();
            var head = DreamHands.Head;
            var ahead = head != null ? head.forward : transform.forward;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : transform.forward;
            show = (head != null ? head.position : tip.position) + ahead * showAt.x + Vector3.down * showAt.y;
            bobber.gameObject.SetActive(false);
            DreamSound.Play(revealSounds, from, volume, Vector2.one);
            if (revealEffect != null) EffectPool.Play(revealEffect, from, 1f);
            Catch.Shown();
            Set(Step.Reveal);
        }

        private void Carry(Vector3 at)
        {
            var t = Catch.transform;
            var head = DreamHands.Head;
            var to = head != null ? head.position - at : -transform.forward;
            to.y = 0f;
            if (to.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(to) * Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(Time.time * 2.6f));
            t.position += at - Catch.Toy.Body.transform.TransformPoint(Catch.Toy.Body.centerOfMass);
        }

        // ------------------------------------------------------------------------------------------------ the line

        private void Draw(bool held)
        {
            bool on = Now is Step.Cast or Step.Float or Step.Nibble or Step.Back || (held && Catch != null && Now is Step.Reveal or Step.Show);
            if (line.enabled != on) line.enabled = on;
            if (!on) return;
            var a = tip.position;
            var b = Now is Step.Reveal or Step.Show ? Catch.transform.position + Vector3.up * 0.2f : bobber.position + Vector3.up * 0.05f;
            float slack = Now is Step.Back or Step.Reveal or Step.Show ? 0.04f : Now == Step.Nibble ? 0.12f : 0.3f;
            float sag = Vector3.Distance(a, b) * slack * 0.5f;
            for (int i = 0; i < Points; i++)
            {
                float k = i / (Points - 1f);
                var p = Vector3.Lerp(a, b, k);
                p.y -= Mathf.Sin(k * Mathf.PI) * sag;
                line.SetPosition(i, p);
            }
        }

        private void Ripple(int n)
        {
            if (ripples == null) return;
            var at = bobber.position;
            at.y = DreamCloudSea.Height(at) + 0.06f;
            for (int i = 0; i < n; i++)
                ripples.Emit(new ParticleSystem.EmitParams { position = at, startSize = 0.5f + 0.4f * i, applyShapeToPosition = false }, 1);
        }

        public void Restore()
        {
            if (Toy.IsHeld) return;
            Cancel();
            Toy.GoHome();
        }
    }
}
