using System.Collections.Generic;
using System.Diagnostics;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Debug = UnityEngine.Debug;

namespace Game.Rooms
{
    /// <summary>What came of a laughing pumpkin that got lost (Stage Pumpkin Rescue, Lost).</summary>
    public enum RescueOutcome
    {
        /// <summary>Not the pumpkin the room waits for: the caller does what it always did.</summary>
        NotObjective,
        /// <summary>Back in the room, with the health it had.</summary>
        Returned,
        /// <summary>No good spot right now (the room is still building), or a hand holds it: it hangs still and is tried again.</summary>
        Pending,
        /// <summary>The player broke it already: its own FSM finishes the break, once.</summary>
        AlreadyDefeated,
    }

    /// <summary>
    /// The laughing pumpkin (a snowball at Christmas) the room waits for never gets lost (user 2026-12-24,
    /// docs/429-Runner-Rescue.md: "Getting lost costs zero HP and grants zero progress"). It replaces the rule that a lost
    /// one is killed. Run Away Pumpkin (Pumpkin_0/1/2/4/6) and Lost Out Of Room (Pumpkin_3/5/7) add it by themselves.
    ///
    /// Which one: this very pumpkin, once the state GAMESTAGES is in waits for it (its Pumpkin_N bool, or the state that
    /// made it), until GAMESTAGES leaves that state. Any other pumpkin keeps the old rule (one early second chance, Try
    /// Save: user 2026-12-03).
    ///
    /// Lost (fallen, over a Fall Edge, behind the walls, made inside something): Fall Edge, Lost Out Of Room and Run Away
    /// Pumpkin ask Lost first, and it looks by itself 4 times a second, so a caught one (Run Away Pumpkin off) is seen too.
    /// The same pumpkin is put on a tested spot in the room with the health it had, however old, hurt or often saved. No
    /// spot: it hangs still and tries again twice a second, after Pad Seconds on any clear floor, NavMesh or not. Never while
    /// a hand holds it.
    /// Lost again within Again Seconds: where the player sees it, and it stays put for Calm Seconds.
    /// Only the player breaks it: rolling out of a fire (FIREKILL) or a clean-up's Fairy_Shield doesn't, while the room waits.
    /// Editor and development builds log each step as [Runner Rescue].
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public class StagePumpkinRescue : MonoBehaviour
    {
        private const float LookEvery = 0.25f;
        private const float FellBelow = 2f;
        // Behind the walls this long: a flyer or a caught one; one that can run back in by itself (Run Away Pumpkin).
        private const float BehindSeconds = 1f, BehindSecondsRunner = 14f;
        private const float InsideSeconds = 1f;
        private const float RetryEvery = 0.5f, PadSeconds = 2f;
        private const float AgainSeconds = 10f, CalmSeconds = 1.5f, CalmSpeed = 1.5f;
        private const float ClearOfPlayer = 2f, CloseToPlayer = 1.5f;
        private const float Spread = 6f, SpreadNoRoom = 1.5f;
        private const float PlayersPart = 3f;
        private const string Fire = "FIREKILL", Shield = "Fairy_Shield";

        /// <summary>The puff (Run Away Pumpkin's blink smoke, set by the first one that has it).</summary>
        public static GameObject Puff;
        public static float PuffSize = 1f;

        private static readonly Collider[] around = new Collider[48];
        private static readonly RaycastHit[] under = new RaycastHit[24];
        private static PlayMakerFSM stages;
        // The state whose pumpkin broke last (Broke In).
        private static string brokenStage;

        private XRGrabInteractable grab;
        private Rigidbody body;
        private Collider[] parts;
        private Game.PlayGround.RunAwayPumpkin runner;
        private PlayMakerFSM damageFsm;
        private FsmFloat health;
        private string stage;               // the GAMESTAGES state that waits for it (null: none, so far)
        private bool stageOver;
        private string flag;                // the GAMESTAGES bool it sets when it breaks
        private bool flagRead;
        private float nextLook, behindSince = -1f, insideSince = -1f, pendingSince = -1f, nextTry;
        private float floorY, returnedAt = -100f, calmUntil = -1f;
        private int returns, streak;
        private float lastHealth = -1f, playersPartAt = -100f, reach = -1f;
        private bool wreckMoved, brokeSeen;
        private readonly List<(FsmString tag, string was)> hushed = new();
        private PlayMakerFSM[] fsms;
        private int hushedFsms;
        private NavMeshPath path;

        /// <summary>How often it was put back (Play tests).</summary>
        public int Returns => returns;
        /// <summary>The GAMESTAGES state that waits for this pumpkin, or null (Play tests).</summary>
        public string Stage => stageOver ? null : stage;
        public bool IsPending => pendingSince >= 0f;

        /// <summary>Puts one on this pumpkin (once).</summary>
        public static void Ensure(GameObject pumpkin)
        {
            if (pumpkin != null && !pumpkin.TryGetComponent<StagePumpkinRescue>(out _)) pumpkin.AddComponent<StagePumpkinRescue>();
        }

        /// <summary>
        /// This thing got lost: what happens to it. Ask before touching its health, colliders or drops; only Not Objective
        /// goes on to the old way.
        /// </summary>
        public static RescueOutcome Lost(GameObject thing, string why)
        {
            return thing != null && thing.TryGetComponent<StagePumpkinRescue>(out var rescue) ? rescue.Handle(why) : RescueOutcome.NotObjective;
        }

        /// <summary>
        /// Whether the pumpkin this GAMESTAGES state waits for was really broken, for a state whose Pumpkin_N bool is
        /// missing (Room Variant Stop).
        /// </summary>
        public static bool BrokeIn(string state) => !string.IsNullOrEmpty(state) && brokenStage == state;

        /// <summary>A state starts to wait: an older break doesn't count for it.</summary>
        public static void StartWaiting() => brokenStage = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => brokenStage = null;

        private void Awake()
        {
            bornAt = Time.time;
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            parts = GetComponentsInChildren<Collider>(true);
            runner = GetComponent<Game.PlayGround.RunAwayPumpkin>();
            fsms = GetComponents<PlayMakerFSM>();
            Game.Weapons.Blast.HasHealth(gameObject, out health, out damageFsm);
            floorY = transform.position.y;
        }

        // Before its first physics step. One that breaks by touch and is made right where the player stands (the room's
        // middle) would break with nobody's doing: a few steps away with it.
        private void Start()
        {
            Look();
            if (returns > 0 || !Waited() || runner != null || Broken) return;
            var eyes = Camera.main;
            if (eyes == null) return;
            var away = Middle() - eyes.transform.position;
            away.y = 0f;
            if (away.magnitude < Clear(0)) Handle("made on top of the player");
        }

        private void Update()
        {
            if (Held) lastHeld = Time.time;
            if (health != null)
            {
                if (fullHealth < 0f && health.Value > 0f) fullHealth = health.Value;
                if (lastHealth >= 0f && health.Value < lastHealth) playersPartAt = Time.time;
                lastHealth = health.Value;
            }
            if (Game.Combat.HeldThings.InUse(grab)) playersPartAt = Time.time;
            if (Time.time < nextLook) return;
            nextLook = Time.time + LookEvery;
            Look();
        }

        private void FixedUpdate()
        {
            if (body == null || body.isKinematic || Held) return;
            // No spot yet: it hangs where it is.
            if (IsPending)
            {
                body.linearVelocity = -Physics.gravity * Time.fixedDeltaTime;
                body.angularVelocity = Vector3.zero;
            }
            // Lost twice in a row: it stays where it was put for a moment, whatever pushes it.
            else if (Time.time < calmUntil && !Broken)
            {
                var v = body.linearVelocity;
                var flat = Vector3.ClampMagnitude(new Vector3(v.x, 0f, v.z), CalmSpeed);
                body.linearVelocity = new Vector3(flat.x, Mathf.Min(v.y, CalmSpeed), flat.z);
            }
        }

        // Out of a fire: only when the player threw, held or hit it there does it break, as before.
        private void OnTriggerExit(Collider other)
        {
            if (hushed.Count == 0 || damageFsm == null || !other.CompareTag(Fire) || Time.time - returnedAt < 0.2f) return;
            // (The sky has the fire's tag too: out of the world is lost, not broken. And a body that turns kinematic "leaves"
            // everything it is in.)
            if (other.bounds.extents.x > 10f || other.bounds.Contains(Middle())) return;
            if (Time.time - playersPartAt > PlayersPart) Trace($"came out of a fire ({other.name}) by itself at {transform.position}: it doesn't break");
            else if (damageFsm.ActiveStateName == "Wait for Collision") damageFsm.SendEvent("FINISHED");
        }

        private void OnDestroy()
        {
            if (Broken && Stage != null && stages != null && stages.ActiveStateName == stage) brokenStage = stage;
        }

        private bool Held => grab != null && grab.isSelected;
        private bool Broken => health != null && health.Value <= 0f;

        // ------------------------------------------------------------------------------------------------ is it the one?

        // The room waits for this pumpkin now. Found while GAMESTAGES is in the state that waits for it; over for good
        // once it has left that state.
        private bool Waited()
        {
            if (stageOver) return false;
            if (stages == null) stages = GameStages.Fsm();
            string now = stages != null ? stages.ActiveStateName : null;
            if (stage != null)
            {
                if (now == stage) return true;
                stageOver = true;
                Hush(false);
                Trace($"its room is over (GAMESTAGES went on to {now}), {(health != null ? health.Value : 0f):0.#} HP left");
                return false;
            }
            if (stages == null || !stages.Fsm.Initialized) return false;
            var state = stages.Fsm.ActiveState;
            if (state == null || !WaitsFor(state)) return false;
            stage = now;
            Trace($"is what '{stage}' waits for, {(health != null ? health.Value : 0f):0.#} HP, made at {transform.position}, in {(transform.parent != null ? transform.parent.name : "no parent")}{(runner == null ? "" : runner.enabled ? ", runs" : ", caught")}");
            return true;
        }

        private bool WaitsFor(FsmState state)
        {
            string flag = Flag();
            foreach (var action in state.Actions)
            {
                switch (action)
                {
                    case BoolTest test when flag != null && test.boolVariable != null && test.boolVariable.Name == flag: return true;
                    case BoolAllTrue all when flag != null && all.boolVariables != null:
                        foreach (var one in all.boolVariables) if (one != null && one.Name == flag) return true;
                        break;
                    // (No such bool: any laughing pumpkin made in that state.)
                    case RoomVariantStop stop when stop.NoBool || flag != null && stop.pumpkinBool == flag: return true;
                    // (Pumpkin_7 sets no bool: what it drops opens the next room, in the state that made it.)
                    case CreateObject make when flag == null && make.gameObject != null && make.gameObject.Value != null && name.Contains(make.gameObject.Value.name): return true;
                }
            }
            return false;
        }

        // The GAMESTAGES bool its own Health FSM sets when it breaks, or null.
        private string Flag()
        {
            if (flagRead) return flag;
            foreach (var fsm in fsms)
            {
                if (fsm == null || fsm.FsmName != "Health") continue;
                foreach (var state in fsm.FsmStates)
                    foreach (var action in state.Actions)
                        if (action is SetFsmVariable set && set.fsmName != null && set.fsmName.Value == "GAMESTAGES") flag = set.variableName.Value;
                flagRead = true;
            }
            return flag;
        }

        // While the room waits for it, coming out of a fire or touching a clean-up's shield is no break (its FSMs would set
        // the room's bool with nobody's hand in it). The fire is asked for in On Trigger Exit.
        private void Hush(bool on)
        {
            if (!on)
            {
                foreach (var (tag, was) in hushed) tag.Value = was;
                hushed.Clear();
                hushedFsms = 0;
                return;
            }
            // (Its Health FSM is switched on a moment after it's made. The events wait for a tag nothing has: switched off,
            // their state would have nothing left to do and would finish, which is the fire's own way out.)
            for (int f = 0; f < fsms.Length; f++)
            {
                if ((hushedFsms & 1 << f) != 0 || !fsms[f].Fsm.Initialized || (fsms[f].FsmName != "Health" && fsms[f].FsmName != "Damage")) continue;
                hushedFsms |= 1 << f;
                foreach (var state in fsms[f].FsmStates)
                    foreach (var action in state.Actions)
                    {
                        if (action is not TriggerEvent touch || touch.collideTag == null || (touch.collideTag.Value != Fire && touch.collideTag.Value != Shield)) continue;
                        hushed.Add((touch.collideTag, touch.collideTag.Value));
                        touch.collideTag.Value = "EditorOnly";
                    }
            }
        }

        // ------------------------------------------------------------------------------------------------ is it lost?

        private void Look()
        {
            if (!Waited()) return;
            Hush(true);
            if (Broken)
            {
                if (!brokeSeen)
                {
                    brokeSeen = true;
                    pendingSince = -1f;
                    // (A chase pumpkin's break waits for its last laugh to end, and every more touch plays a hit sound on the
                    // same Audio Source: with the player standing by it, it never ended.)
                    if (runner == null && damageFsm != null) damageFsm.enabled = false;
                    Trace($"BROKEN by the player ({Time.time - playersPartAt:0.0} s after their last part in it), {returns} times put back before");
                }
                if (!wreckMoved && Gone(Middle(), out string where)) Handle(where);
                return;
            }
            if (Held)
            {
                behindSince = insideSince = pendingSince = -1f;
                return;
            }
            if (IsPending)
            {
                if (Time.time >= nextTry) TryReturn("still waiting for a spot");
                return;
            }

            var at = Middle();
            if (Gone(at, out string why))
            {
                if (why != Behind || Since(ref behindSince) >= (Fresh ? 0f : Runs ? BehindSecondsRunner : BehindSeconds)) Handle(why);
                return;
            }
            behindSince = -1f;
            if (RoomKit.RoomMiddle(at, out _)) seenInside = true;
            if (!Inside(at)) insideSince = -1f;
            else if (Since(ref insideSince) >= InsideSeconds) Handle("stuck inside something");
        }

        private const string Behind = "behind the room's walls";

        // Out of the room: below its floor, over an edge's spot at any height (there's no floor there), or past its walls.
        private bool Gone(Vector3 at, out string why)
        {
            why = null;
            float floor = Floor();
            if (at.y < floor - FellBelow) why = "fell out of the room";
            for (float y = -6f; y <= 3f && why == null; y += 1.5f)
                if (Game.Locomotion.FallEdge.Covers(new Vector3(at.x, floor + y, at.z))) why = "over a fall edge";
            if (why == null && RoomKit.BehindWall(at)) why = Behind;
            return why != null;
        }

        // Not in the room once since it was made.
        private bool seenInside;
        private bool Fresh => !seenInside && returns == 0;
        private bool Runs => runner != null && runner.enabled;

        // Seconds this has been so.
        private static float Since(ref float since)
        {
            if (since < 0f) since = Time.time;
            return Time.time - since;
        }

        // Its middle in a wall or a piece of furniture. (A little above it: one still growing sits right on the floor.)
        private bool Inside(Vector3 at)
        {
            at.y += 0.12f;
            int count = Physics.OverlapSphereNonAlloc(at, 0.03f, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Fixed(around[i])) return true;
            return false;
        }

        // ------------------------------------------------------------------------------------------------ back it comes

        private RescueOutcome Handle(string why)
        {
            if (!Waited()) return Save(why) ? RescueOutcome.Returned : RescueOutcome.NotObjective;
            if (Broken)
            {
                // Its last hit was legal: it breaks once, and what it drops lands in the room.
                if (!wreckMoved && Spot(false, true, out var there))
                {
                    wreckMoved = true;
                    Put(there);
                    Trace($"was broken as it got lost ({why}): it finishes breaking at {there}");
                }
                return RescueOutcome.AlreadyDefeated;
            }
            if (Held || IsPending) return RescueOutcome.Pending;
            // (Two edges, or two of its colliders, in the same step.)
            if (Time.time - returnedAt < 0.1f) return RescueOutcome.Returned;
            return TryReturn(why);
        }

        private RescueOutcome TryReturn(string why)
        {
            bool again = Time.time - returnedAt < AgainSeconds;
            bool pad = IsPending && Time.time - pendingSince >= PadSeconds;
            var from = transform.position;
            if (!Spot(again, pad, out var land))
            {
                if (!IsPending)
                {
                    pendingSince = Time.time;
                    Trace($"is lost ({why}) at {from}, {Condition()}: PENDING, no spot yet");
                }
                nextTry = Time.time + RetryEvery;
                return RescueOutcome.Pending;
            }
            float waited = IsPending ? Time.time - pendingSince : 0f;
            pendingSince = behindSince = insideSince = -1f;
            streak = again ? streak + 1 : 1;
            returns++;
            returnedAt = Time.time;
            calmUntil = again ? Time.time + CalmSeconds : -1f;
            var smoke = Middle();
            Put(land);
            if (Puff != null)
            {
                EffectPool.Play(Puff, smoke, PuffSize);
                EffectPool.Play(Puff, land + Vector3.up * 0.3f, PuffSize);
            }
            var jiggle = GetComponentInChildren<Game.VFX.Jiggle>();
            if (jiggle != null) jiggle.Hit(0.35f);
            if (Runs) runner.PutBack(again ? CalmSeconds : 0f);
            Trace($"was lost ({why}) at {from}, {Condition()}: RETURNED to {land} (number {returns}, {streak} in a row{(waited > 0f ? $", after {waited:0.0} s" : "")}{(again ? ", calm" : "")})");
            return RescueOutcome.Returned;
        }

        // Its bottom just over the floor there, standing still.
        private void Put(Vector3 land)
        {
            var from = transform.position;
            var to = new Vector3(land.x, land.y + 0.05f + (from.y - Shape().min.y), land.z);
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            if (body != null) body.position = to;
            transform.position = to;
            floorY = land.y;
            Physics.SyncTransforms();
        }

        private Bounds Shape()
        {
            var bounds = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            foreach (var part in parts)
            {
                if (part == null || part.isTrigger || !part.enabled || !part.gameObject.activeInHierarchy) continue;
                if (!any) { bounds = part.bounds; any = true; }
                else bounds.Encapsulate(part.bounds);
            }
            return bounds;
        }

        private Vector3 Middle() => Shape().center;

        // How far from the player it has to come back. The chase pumpkins (3, 5, 7) lose a health and hop off when the
        // player only gets close (their trigger, 2.6 m): out of its reach, or coming back would cost them one.
        private float Clear(int pass)
        {
            if (pass == 2) return CloseToPlayer;
            if (reach < 0f)
            {
                reach = 0f;
                if (GetComponent<Game.Combat.TouchOnlyDamage>() != null)
                    foreach (var part in GetComponentsInChildren<SphereCollider>(true))
                        if (part.isTrigger) reach = Mathf.Max(reach, part.radius * transform.lossyScale.x + 0.35f);
            }
            return Mathf.Max(reach, pass == 0 ? ClearOfPlayer : CloseToPlayer);
        }

        // (It grows in over 3 seconds: never less than its full size.)
        private float Radius()
        {
            var e = Shape().extents;
            return Mathf.Clamp(Mathf.Max(e.x, e.z), 0.28f, 0.6f);
        }

        // The room's floor. (No kit room: the one the player stands on.)
        private float Floor()
        {
            if (RoomKit.RoomFloor(out float room)) return room;
            var eyes = Camera.main;
            var rig = eyes != null ? eyes.GetComponentInParent<XROrigin>() : null;
            return rig != null && Mathf.Abs(rig.transform.position.y - floorY) < 6f ? rig.transform.position.y : floorY;
        }

        // ------------------------------------------------------------------------------------------------ a good spot

        // A tested floor spot in the room standing now. In Sight: in front of the player. Pad: any clear floor will do, on
        // the NavMesh or not.
        private bool Spot(bool inSight, bool pad, out Vector3 land)
        {
            float floor = Floor(), radius = Radius();
            // While the walls still rise nobody knows where they'll stand: close to the middle, in every room.
            bool room = RoomKit.RoomMiddle(new Vector3(0f, floor, 0f), out var middle);
            float spread = room ? Spread : SpreadNoRoom;
            var eyes = Camera.main;
            var head = eyes != null ? eyes.transform.position : middle + Vector3.forward * 100f;
            for (int pass = 0; pass < (pad ? 3 : 2); pass++)
            {
                if (inSight && eyes != null)
                {
                    var ahead = Vector3.ProjectOnPlane(eyes.transform.forward, Vector3.up).normalized;
                    for (int i = 0; i < 27; i++)
                    {
                        // Straight ahead first, then further and further to the sides.
                        float side = (i % 9 + 1) / 2 * (i % 2 == 0 ? 20f : -20f);
                        var guess = head + Quaternion.Euler(0f, side, 0f) * ahead * (Clear(0) + 0.1f + i / 9 * 0.5f);
                        if (Good(guess, floor, radius, pass, head, out land) && Seen(head, land + Vector3.up * radius)) return true;
                    }
                }
                for (int i = 0; i < 30; i++)
                {
                    var guess = middle + new Vector3(Random.Range(-spread, spread), 0f, Random.Range(-spread, spread));
                    if (Good(guess, floor, radius, pass, head, out land)) return true;
                }
                // The spots round the room's middle.
                for (int i = 0; i < 25; i++)
                {
                    var guess = middle + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * ((i + 7) / 8 * 0.7f);
                    if (Good(guess, floor, radius, pass, head, out land)) return true;
                }
            }
            land = default;
            return false;
        }

        /// <summary>
        /// Clear floor of the room under Guess, for a hop of its own (Chase Head): the tests a good spot passes, at least
        /// Clear Of Player metres from them. Loose things may lie there.
        /// </summary>
        public bool SafeLanding(Vector3 guess, float clearOfPlayer, out Vector3 land)
        {
            var eyes = Camera.main;
            return Good(guess, Floor(), Radius(), 1, eyes != null ? eyes.transform.position : guess + Vector3.forward * 100f, out land, clearOfPlayer);
        }

        /// <summary>Level floor of the room under a spot, with this much room round it free of standing things (a sweet's).</summary>
        public bool ClearFloor(Vector3 guess, float radius, out Vector3 land)
        {
            if (!Ground(guess, Floor(), out land) || !RoomKit.InRoom(land) || Game.Locomotion.FallEdge.Covers(land + Vector3.up * 0.3f)) return false;
            int count = Physics.OverlapSphereNonAlloc(land + Vector3.up * (radius + 0.03f), radius, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!Own(around[i]) && Fixed(around[i])) return false;
            return true;
        }

        // Pass 0: on the NavMesh, the player can walk to it, nothing at all in the way. 1: loose things may lie there.
        // 2: without the NavMesh.
        private bool Good(Vector3 guess, float floor, float radius, int pass, Vector3 head, out Vector3 land, float clear = -1f)
        {
            land = default;
            var flat = guess - head;
            flat.y = 0f;
            if (flat.magnitude < (clear >= 0f ? clear : Clear(pass))) return false;
            if (!Ground(guess, floor, out land)) return false;
            if (!RoomKit.InRoom(land)) return false;
            // Floor under all of it, and no edge close by.
            for (int i = 0; i < 8; i++)
            {
                var way = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                if (Game.Locomotion.FallEdge.Covers(land + way * (radius + 0.25f) + Vector3.up * 0.3f)) return false;
                if (i % 2 == 0 && (!Ground(land + way * (radius * 0.8f), land.y, out var side) || Mathf.Abs(side.y - land.y) > 0.12f)) return false;
            }
            if (Game.Locomotion.FallEdge.Covers(land + Vector3.up * 0.3f)) return false;
            int count = Physics.OverlapSphereNonAlloc(land + Vector3.up * (radius + 0.06f), radius, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Own(around[i])) continue;
                if (pass == 0 || Fixed(around[i]) || around[i].GetComponentInParent<XROrigin>() != null) return false;
            }
            if (pass == 2) return true;
            if (!NavMesh.SamplePosition(land, out var onMesh, 0.35f, NavMesh.AllAreas)) return false;
            // (The player off the NavMesh, e.g. by a wall: no telling.)
            if (!NavMesh.SamplePosition(new Vector3(head.x, floor, head.z), out var feet, 1f, NavMesh.AllAreas)) return true;
            path ??= new NavMeshPath();
            return NavMesh.CalculatePath(feet.position, onMesh.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        // The floor (fixed, level, at the room's floor height) under this spot, through loose things lying on it.
        private bool Ground(Vector3 at, float floor, out Vector3 land)
        {
            land = default;
            float best = float.MinValue;
            int count = Physics.RaycastNonAlloc(new Vector3(at.x, floor + 1f, at.z), Vector3.down, under, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!Fixed(under[i].collider) || under[i].point.y <= best) continue;
                best = under[i].point.y;
                land = under[i].point;
                if (under[i].normal.y < 0.7f) best = float.MaxValue;
            }
            return Mathf.Abs(best - floor) <= 0.35f;
        }

        private bool Seen(Vector3 head, Vector3 at)
        {
            var to = at - head;
            int count = Physics.RaycastNonAlloc(head, to.normalized, under, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Fixed(under[i].collider)) return false;
            return true;
        }

        private bool Own(Collider other) => other.attachedRigidbody == body && body != null || other.transform.IsChildOf(transform);

        // A wall, a floor, furniture that stands: not the pumpkin, the player or a loose thing.
        private bool Fixed(Collider other)
        {
            if (Own(other) || other.GetComponentInParent<XROrigin>() != null) return false;
            var its = other.attachedRigidbody;
            return its == null || its.isKinematic;
        }

        // ------------------------------------------------------------------------------------------------ the log

        private string Condition() =>
            $"{(health != null ? health.Value : 0f):0.#} HP, {Time.time - bornAt:0.0} s old, {(lastHeld < 0f ? "never held" : $"held {Time.time - lastHeld:0.0} s ago")}, room {(RoomKit.RoomMiddle(Vector3.zero, out _) ? "standing" : "not standing")}";

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private void Trace(string what) => Debug.Log($"[Runner Rescue] {Time.time:0.00} {name}#{GetInstanceID()} {what}", this);

        // ------------------------------------------------------------------------------------------------ the old rule

        // Any other pumpkin (user 2026-12-03): young, unhurt and not just held, it gets another chance at a random spot; a
        // later death stands.
        private const float Window = 17f, HeldGrace = 3f;
        private const int MostSaves = 4;
        private float bornAt, lastHeld = -100f, fullHealth = -1f;
        private int saves;

        private bool Save(string why)
        {
            if (Time.time - bornAt > Window || saves >= MostSaves) return false;
            if (Time.time - lastHeld < HeldGrace || Held) return false;
            if (health != null)
            {
                if (health.Value <= 0f) return false;
                if (fullHealth > 0f && health.Value < fullHealth - 0.01f) return false;
            }
            if (!AnySpot(out var land)) return false;
            saves++;
            var from = transform.position;
            Put(land);
            if (Puff != null)
            {
                EffectPool.Play(Puff, from, PuffSize);
                EffectPool.Play(Puff, transform.position + Vector3.up * 0.3f, PuffSize);
            }
            Debug.Log($"[Stage Pumpkin Rescue] {name} ({why}, {Time.time - bornAt:0.0} s old): put back in the room at {land} (save {saves}).");
            return true;
        }

        // A random floor spot in the room standing now (the rooms sit at the world's middle).
        private bool AnySpot(out Vector3 land)
        {
            land = default;
            var here = transform.position;
            if (!RoomKit.RoomMiddle(here, out var middle)) middle = new Vector3(0f, here.y, 0f);
            var eyes = Camera.main;
            var player = eyes != null ? eyes.transform.position : middle + Vector3.forward * 100f;
            for (int i = 0; i < 40; i++)
            {
                var guess = middle + new Vector3(Random.Range(-Spread, Spread), 0f, Random.Range(-Spread, Spread));
                if (!NavMesh.SamplePosition(guess, out var onMesh, 2f, NavMesh.AllAreas)) continue;
                var p = onMesh.position;
                if (RoomKit.BehindWall(p) || Game.Locomotion.FallEdge.Covers(p + Vector3.up * 0.3f)) continue;
                var flat = p - player;
                flat.y = 0f;
                if (flat.magnitude < ClearOfPlayer) continue;
                land = p;
                return true;
            }
            return false;
        }
    }
}
