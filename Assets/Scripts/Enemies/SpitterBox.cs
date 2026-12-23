using System.Collections.Generic;
using Game.Combat;
using Game.Weapons;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using FsmFloat = HutongGames.PlayMaker.FsmFloat;

namespace Game.Enemies
{
    /// <summary>
    /// A paper box that spits things at the player (user, 2026-12-22). One box in ten (Box Roll: a bomb, a spitter or a plain
    /// box, never two). Asleep it looks, weighs and breaks like any box. The player within 5 m and in plain sight: it shakes
    /// and hops with a muffled giggle and a purple glow, squashes down, lifts its lid with two eyes in the gap, and spits a
    /// book at the player's chest (Spitter Projectile), three times, 2-3 s apart. Then a last little cough, the eyes go out
    /// and it's a plain box for good.
    /// The player's answers: hit it while it's awake (it breaks at once, normal drop), grab it (a plain box for good), get out
    /// of sight or 7 m away (it goes back to sleep), come closer than 1.5 m (it doesn't fire), and for its shots: step aside,
    /// block, catch, knock back. Its own shot thrown back into it breaks it, also after it's exhausted.
    /// It shares the Box Bombs' one attack slot and their rest after an attack. The numbers, looks and sounds are all in
    /// Resources/Spitter Box Settings; only the chance is here. The look that moves is a stand-in under the box (its broken
    /// model's body and lid, or halves): the box itself, its collider and its grab never move or change size, and Is
    /// Kinematic and Use Gravity are never touched. Tools > 429 Game > Enemies > Spitter Box > Set Up Spitter Boxes puts it on
    /// Paper_Box_1-5. Never on Paper_Box_0 or Candy_Box (paid), nor on what falls out of a Paper_Box_0 (Paid Box); Keep Box
    /// Plain on a box or its parent keeps it out too. Its look is in SpitterBox.Look.cs.
    /// </summary>
    [DisallowMultipleComponent]
    public partial class SpitterBox : MonoBehaviour
    {
        [Tooltip("The chance a box is a Spitter Box (user, 2026-12-22: 0.10), on the same roll as the Box Bomb's Chance (0.15): " +
                 "the rest are plain boxes.")]
        [Range(0f, 1f)]
        [SerializeField] private float chance = 0.10f;
        [SerializeField] private string healthFsm = "Health";
        [SerializeField] private string healthVariable = "health";
        [Tooltip("The fairy shield's tag: its clean-up stops the attack (as the Box Bomb's).")]
        [SerializeField] private string shieldTag = "Fairy_Shield";

        private enum State { Sleeping, Awakening, Preparing, Spitting, Recovering, Reloading, Exhausted, Done }

        private const int RaysPerCheck = 3;
        // One that couldn't see the player isn't tried again for this long.
        private const float BlockedRecheck = 1f;
        // It wakes only this much farther away than it can fire.
        private const float NearMargin = 0.2f;
        // Awake and moving this many times faster than Still Speed: knocked over or falling.
        private const float MovedTimes = 4f;

        private static readonly List<SpitterBox> all = new();
        private static readonly List<SpitterBox> candidates = new();
        private static readonly RaycastHit[] rayHits = new RaycastHit[32];
        private static readonly Collider[] overlap = new Collider[32];
        private static float nextCheck;

        /// <summary>Test only: writes what the boxes and their shots do in the Console.</summary>
        public static bool Talk { get; set; }

        /// <summary>How many Spitter Boxes there are now.</summary>
        public static int Count => all.Count;

        /// <summary>The chance it is a spitter (Box Roll uses it).</summary>
        public float Chance => chance;

        /// <summary>What Box Roll decided for this box (null: not rolled yet).</summary>
        internal BoxKind? Rolled { get; set; }

        /// <summary>What it's doing now (for tests).</summary>
        public string Doing => state.ToString();
        public int ShotsFired => fired;
        public bool IsAwake => state != State.Sleeping && state != State.Done;

        /// <summary>It may be a spitter: not kept plain, not spat out itself, not out of a paid box.</summary>
        internal bool MaySpit => !fromPaid && !TryGetComponent<PaidBox>(out _) && !TryGetComponent<SpitterProjectile>(out _) &&
                                 GetComponentInParent<KeepBoxPlain>() == null;

        private Rigidbody body;
        private XRGrabInteractable grab;
        private Renderer look;
        private Collider solid;
        private FsmFloat health;
        private SpitterBoxSettings settings;
        private bool started, fromPaid, broken, listening, forced;
        private State state = State.Sleeping;
        private float stateAt, stateFor, bornAt, stillSince, blockedUntil, readySince, healthAtWake;
        private int fired;
        // The way from the player to it, flat, when it last turned to them.
        private Vector3 away = Vector3.forward;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            candidates.Clear();
            nextCheck = 0f;
            Talk = false;
        }

        private void Awake()
        {
            // Asked now, while it's still exactly where it was made.
            fromPaid = PaidBox.BrokeNear(transform.position);
            if (fromPaid && !TryGetComponent<PaidBox>(out _)) gameObject.AddComponent<PaidBox>();
        }

        // After every FSM has set itself up (as the Box Bomb).
        private void Start()
        {
            started = true;
            if (BoxRoll.KindOf(gameObject) != BoxKind.Spitter || !TryGetComponent(out body))
            {
                state = State.Done;
                Destroy(this);
                return;
            }
            settings = SpitterBoxSettings.Instance;
            TryGetComponent(out grab);
            TryGetComponent(out solid);
            if (!TryGetComponent(out look)) look = GetComponentInChildren<Renderer>();
            foreach (var fsm in GetComponents<PlayMakerFSM>())
                if (fsm.FsmName == healthFsm) health = fsm.FsmVariables.FindFsmFloat(healthVariable);
            bornAt = Time.time;
            EffectPool.Warm(settings.spitPuff);
            EffectPool.Warm(settings.hitPuff);
            Join();
        }

        private void OnEnable()
        {
            if (started && state != State.Done) Join();
        }

        private void OnDisable()
        {
            all.Remove(this);
            // Cleared away with its room (not broken): its shots go too.
            if (body != null && !broken && state != State.Done && (health == null || health.Value > 0f)) SpitterProjectile.ClearFrom(body);
            if (IsAwake) Stop(State.Sleeping);
            if (listening && grab != null) grab.selectEntered.RemoveListener(OnGrabbed);
            listening = false;
        }

        private void Join()
        {
            if (!all.Contains(this)) all.Add(this);
            stillSince = Time.time;
            if (listening || grab == null) return;
            grab.selectEntered.AddListener(OnGrabbed);
            listening = true;
        }

        // ---------------------------------------------------------------- waking up

        // One look around for all the sleeping spitters.
        private static void CheckAll(SpitterBoxSettings s)
        {
            float now = Time.time;
            foreach (var box in all) box.TrackStill(now);
            if (!BoxBomb.CanStartAttack(s.maxAttacking) || BoxBomb.IsPlayerDown) return;
            var head = SlimeKit.Head;
            if (head == null) return;
            var eyes = head.position;
            candidates.Clear();
            foreach (var box in all)
                if (box.CanWake(now, eyes)) candidates.Add(box);
            // Nearest first; one that can't see the player, or with something on its lid, stays asleep.
            for (int tries = 0; tries < RaysPerCheck && candidates.Count > 0; tries++)
            {
                int best = 0;
                for (int i = 1; i < candidates.Count; i++)
                    if (candidates[i].FlatDistance(eyes) < candidates[best].FlatDistance(eyes)) best = i;
                var box = candidates[best];
                candidates.RemoveAt(best);
                if (box.RoomAbove(eyes) && box.ClearShot(eyes))
                {
                    box.Wake(false);
                    break;
                }
                box.blockedUntil = now + BlockedRecheck;
            }
            candidates.Clear();
        }

        private void TrackStill(float now)
        {
            if (state != State.Sleeping || body == null) return;
            if (body.linearVelocity.sqrMagnitude > settings.stillSpeed * settings.stillSpeed || InHands) stillSince = now;
        }

        private bool InHands => grab != null && (grab.isSelected || HeldThings.InUse(grab));

        private bool CanWake(float now, Vector3 eyes)
        {
            if (state != State.Sleeping || broken || body == null || body.isKinematic || fired >= settings.maxShots) return false;
            if (now - bornAt < settings.spawnGrace || now - stillSince < settings.stillSeconds || now < blockedUntil) return false;
            if (InHands || (health != null && health.Value <= 0f)) return false;
            if (Vector3.Angle(transform.up, Vector3.up) > settings.maxTilt) return false;
            if (Mathf.Abs(eyes.y - body.worldCenterOfMass.y) > settings.activationHeight) return false;
            // One too near to fire would only hold the attack slot.
            float distance = FlatDistance(eyes);
            return distance <= settings.activationRange && distance >= settings.minFiringDistance + NearMargin;
        }

        private float FlatDistance(Vector3 eyes)
        {
            var way = eyes - body.worldCenterOfMass;
            return Mathf.Sqrt(way.x * way.x + way.z * way.z);
        }

        // Just over its lid, where its shots come out: a little to the player's side, so off the wall behind it.
        private Vector3 Mouth(Vector3 eyes)
        {
            var from = solid != null ? solid.bounds.center : body.worldCenterOfMass;
            var side = Vector3.ProjectOnPlane(eyes - from, Vector3.up).normalized * settings.muzzleForward;
            float top = solid != null ? solid.bounds.max.y : from.y;
            return new Vector3(from.x + side.x, top + 0.06f, from.z + side.z);
        }

        private Vector3 AimAt(Vector3 eyes) => eyes + Vector3.down * settings.aimBelowEyes;

        private float FlightSeconds(Vector3 eyes) => Mathf.Lerp(settings.flightSeconds.x, settings.flightSeconds.y,
            Mathf.InverseLerp(settings.minFiringDistance, settings.activationRange, FlatDistance(eyes)));

        // Nothing over its lid, as wide as a shot: not in a shelf, under furniture, in a pile or right under a wall's edge.
        private bool RoomAbove(Vector3 eyes)
        {
            float half = settings.roomAbove * 0.5f;
            float wide = settings.clearWidth * 0.5f;
            int count = Physics.OverlapBoxNonAlloc(Mouth(eyes) + Vector3.up * (half - 0.03f), new Vector3(wide, half, wide), overlap,
                Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (InTheWay(overlap[i])) return false;
            return true;
        }

        // The way its shot would fly (its arc, in two straight pieces) is free up to the player.
        private bool ClearShot(Vector3 eyes)
        {
            var from = Mouth(eyes);
            var to = AimAt(eyes);
            float seconds = FlightSeconds(eyes);
            var middle = (from + to) * 0.5f - Physics.gravity * (settings.arc * seconds * seconds * 0.125f);
            return ClearLine(from, middle) && ClearLine(middle, to);
        }

        private bool ClearLine(Vector3 from, Vector3 to)
        {
            var way = to - from;
            float distance = way.magnitude;
            if (distance < 0.01f) return true;
            int count = Physics.SphereCastNonAlloc(from, settings.clearWidth * 0.5f, way / distance, rayHits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (InTheWay(rayHits[i].collider)) return false;
            return true;
        }

        // Anything solid but itself, the player and what the player holds. Spat things lying about don't count.
        private bool InTheWay(Collider c)
        {
            if (c == null) return false;
            var other = c.attachedRigidbody;
            if (other == body || Blast.IsPlayer(c) || Fist.IsFistBall(c)) return false;
            if (other == null) return true;
            if (other.TryGetComponent<SpitterProjectile>(out _)) return false;
            return !other.TryGetComponent<XRGrabInteractable>(out var held) || !held.isSelected;
        }

        private void Wake(bool test)
        {
            forced = test;
            BoxBomb.AttackStarted();
            healthAtWake = health != null ? health.Value : 0f;
            FaceThePlayer();
            Enter(State.Awakening, settings.awakeningSeconds);
            ShowLook();
            Sound(settings.giggles, settings.giggleVolume, settings.gigglePitch, settings.muffle);
            Note($"woke up, {FlatDistance(SlimeKit.Head.position):0.0} m away");
        }

        // ---------------------------------------------------------------- the attack

        private void Enter(State next, float seconds)
        {
            state = next;
            stateAt = Time.time;
            stateFor = seconds;
        }

        private void Update()
        {
            if (settings == null) return;
            // Paused: nothing looks for the player and the attack stands still (Time.time does too).
            if (Game.Menus.PauseMenu.IsPaused || Time.timeScale <= 0f) return;
            // The first one looks around for all of them.
            if (all.Count > 0 && all[0] == this && Time.time >= nextCheck)
            {
                nextCheck = Time.time + settings.checkEvery;
                CheckAll(settings);
            }
            if (!IsAwake) return;
            // Any health lost while awake (a weak punch, a blast): broken.
            if (health != null && health.Value < healthAtWake - 0.001f)
            {
                Break();
                return;
            }
            var head = SlimeKit.Head;
            if (head == null || BoxBomb.IsPlayerDown)
            {
                CalmDown("the player is down");
                return;
            }
            float moved = settings.stillSpeed * MovedTimes;
            if (body.isKinematic || body.linearVelocity.sqrMagnitude > moved * moved)
            {
                CalmDown("it was moved");
                return;
            }
            if (!forced && state != State.Exhausted && FlatDistance(head.position) > settings.disengageRange)
            {
                CalmDown("the player went away");
                return;
            }
            if (Time.time - stateAt >= stateFor) NextState(head.position);
            if (IsAwake) Pose();
        }

        private void NextState(Vector3 eyes)
        {
            switch (state)
            {
                case State.Awakening:
                    readySince = Time.time;
                    TryPrepare(eyes);
                    break;
                case State.Preparing:
                    // The player may have stepped out of sight meanwhile: it swallows it and waits.
                    if (Ready(eyes) && Spit(eyes)) Enter(State.Spitting, settings.spittingSeconds);
                    else Enter(State.Reloading, settings.recoverySeconds);
                    break;
                case State.Spitting:
                    Enter(State.Recovering, settings.recoverySeconds);
                    break;
                case State.Recovering:
                    if (fired >= settings.maxShots)
                    {
                        Exhaust();
                        break;
                    }
                    Enter(State.Reloading, Random.Range(settings.reloadSeconds.x, settings.reloadSeconds.y));
                    readySince = Time.time + stateFor;
                    break;
                case State.Reloading:
                    TryPrepare(eyes);
                    break;
                case State.Exhausted:
                    Note("exhausted: a plain box now");
                    Retire();
                    break;
            }
        }

        private void TryPrepare(Vector3 eyes)
        {
            if (Ready(eyes))
            {
                FaceThePlayer();
                Enter(State.Preparing, settings.preparingSeconds);
            }
            else if (Time.time - readySince > settings.waitSeconds) CalmDown("nothing to shoot at");
            else Enter(State.Reloading, settings.checkEvery);
        }

        private bool Ready(Vector3 eyes)
        {
            if (SpitterProjectile.About >= settings.maxShotsAbout) return false;
            return forced || (FlatDistance(eyes) >= settings.minFiringDistance && RoomAbove(eyes) && ClearShot(eyes));
        }

        private bool Spit(Vector3 eyes)
        {
            var mouth = Mouth(eyes);
            var shot = SpitterProjectile.Spit(settings.PickShot(), mouth, AimAt(eyes), FlightSeconds(eyes), body, settings);
            if (shot == null) return false;
            fired++;
            if (settings.spitPuff != null) EffectPool.Play(settings.spitPuff, mouth, settings.spitPuffSize);
            Sound(settings.pops, settings.popVolume, settings.popPitch, 0f);
            Sound(settings.spits, settings.spitVolume, settings.spitPitch, 0f);
            Note($"PTOO! {shot.name} ({fired} of {settings.maxShots})");
            return true;
        }

        private void Exhaust()
        {
            Enter(State.Exhausted, settings.exhaustedSeconds);
            Sound(settings.coughs, settings.coughVolume, settings.coughPitch, 0f);
            if (settings.spitPuff != null) EffectPool.Play(settings.spitPuff, Mouth(SlimeKit.Head.position), settings.spitPuffSize * 0.5f);
        }

        // ---------------------------------------------------------------- the player's answers

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsAwake || broken || !HeldThings.ByPlayer(collision) || collision.relativeVelocity.magnitude < settings.swatSpeed) return;
            // Its own shot coming back: Spitter Projectile tells it (Own Shot Came Back).
            if (collision.rigidbody.TryGetComponent<SpitterProjectile>(out var shot) && shot.Box == body && !grab.isSelected) return;
            Note("hit by the player: broken");
            Break();
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            if (broken || state == State.Done) return;
            Note("grabbed: a plain box now");
            Retire();
        }

        // A fairy shield's clean-up pops it (its Health FSM's Trigger Event does that): the attack stops at once.
        private void OnTriggerEnter(Collider other)
        {
            if (state == State.Done || broken || other == null || string.IsNullOrEmpty(shieldTag) || !other.CompareTag(shieldTag)) return;
            Retire();
        }

        /// <summary>
        /// A Spitter Box's own shot, thrown or knocked back into it: it breaks at once, with its normal drop, a burst and a
        /// crunch. Also when it's exhausted (its component is gone by then). Not while the player holds the box.
        /// </summary>
        internal static void OwnShotCameBack(Rigidbody box, Vector3 at, SpitterBoxSettings settings)
        {
            if (box == null || (box.TryGetComponent<XRGrabInteractable>(out var held) && held.isSelected)) return;
            foreach (var effect in settings.returnEffects)
                if (effect != null) EffectPool.Play(effect, at, settings.returnEffectSize);
            HitSettings.Shared.PlaySmash(at);
            DamageNumbers.NoteBigHit(box.gameObject);
            if (box.TryGetComponent<SpitterBox>(out var spitter) && spitter.state != State.Done)
            {
                spitter.Note("its own shot came back: broken");
                spitter.Break();
                return;
            }
            foreach (var fsm in box.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != "Health") continue;
                var left = fsm.FsmVariables.FindFsmFloat("health");
                if (left != null && left.Value > 0f) left.Value = 0f;
            }
        }

        // Breaks the usual way, once: its own Health FSM makes its normal drop.
        private void Break()
        {
            if (broken) return;
            broken = true;
            if (IsAwake) Stop(State.Done);
            state = State.Done;
            all.Remove(this);
            if (health == null) Destroy(gameObject);
            else if (health.Value > 0f) health.Value = 0f;
        }

        // ---------------------------------------------------------------- endings

        // Asleep again; it can wake later, with the shots it has left.
        private void CalmDown(string why)
        {
            Note("back to sleep: " + why);
            Stop(State.Sleeping);
            stillSince = Time.time;
        }

        // A plain box for good.
        private void Retire()
        {
            if (IsAwake) Stop(State.Done);
            state = State.Done;
            all.Remove(this);
            Destroy(this);
        }

        // The attack is over: its own look again, the slot free, the rest starts.
        private void Stop(State next)
        {
            state = next;
            HideLook();
            BoxBomb.AttackOver(settings.restSeconds);
        }

        // ---------------------------------------------------------------- tests

        /// <summary>
        /// Test only (Test Fire Book): the sleeping spitter nearest the head wakes and fires, whatever the distance, the
        /// sight, the slot and the rest. What happened, for the log.
        /// </summary>
        public static string TestFire()
        {
            var head = SlimeKit.Head;
            if (head == null) return "no main camera";
            SpitterBox best = null;
            foreach (var box in all)
            {
                if (box.state != State.Sleeping || box.broken || box.body.isKinematic) continue;
                if (best == null || box.FlatDistance(head.position) < best.FlatDistance(head.position)) best = box;
            }
            if (best == null) return $"no sleeping Spitter Box ({all.Count} in all): tick Force Spitter Box, then load a room";
            Talk = true;
            best.fired = 0;
            best.Wake(true);
            return $"woke {best.name}, {best.FlatDistance(head.position):0.0} m away";
        }

        private void Note(string what)
        {
#if UNITY_EDITOR
            if (Talk || BoxRoll.ForceSpitter) Debug.Log($"[Spitter Box] {name}: {what}", this);
#endif
        }
    }
}
