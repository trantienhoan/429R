using System.Collections.Generic;
using System.Diagnostics;
using Game.Combat;
using Game.Enemies;
using Game.Locomotion;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Debug = UnityEngine.Debug;

namespace Game.Adventure
{
    /// <summary>
    /// Spider Barrels (plan/game/429-Spider-Barrels.md, 2026-12-26), beside Room Sets: whether this room has one (rolled once
    /// a run from the run's seed, never touching the rooms' own picks), which of its ordinary barrels it is, the fair moment
    /// in its fight for it to wake, and the one dizzy spider that's in it. One try a room, two a run, never two rooms in a
    /// row. The spider is an extra: the wave, the bonus and the seed don't count it. The room over, the player dead or the
    /// run gone: everything is called off first of all (Leave). Off (Adventure Settings, Spider Barrels): it isn't there.
    /// Since 2026-12-28 they come as packs instead (Packs, on: Spider Barrel Director.Packs); this file is what both use, and
    /// the single barrel as it was (Packs off).
    /// </summary>
    [DisallowMultipleComponent]
    public partial class SpiderBarrelDirector : MonoBehaviour
    {
        public enum Step { Off, Room, Fight, Window, Awake, Out, Over, Quiet, Hint }

        private const float Tick = 0.1f, CatchSeconds = 5f, FootRoom = 0.42f, SpotStep = 0.85f, SpiderRadius = 0.21f, PiecesSeconds = 0.7f, PiecesRadius = 0.42f, PiecesSpeed = 1.9f;
        private const string PieceName = "Wood_Barrel_Drop";

        private class Prop
        {
            public GameObject go;
            public EnemyHitDamage hits;
            public XRGrabInteractable grab;
            public Rigidbody body;
            public Vector3 stood;
            public float health;
            public bool touched, settled;
        }

        public static SpiderBarrelDirector Instance { get; private set; }

        /// <summary>The next room that may have one has one, whatever the roll says (Editor tests: only the luck is skipped).</summary>
        public static bool ForceNext;

        // This run's own memory: never saved (a run picked up again rolls the same way from its seed).
        private static readonly HashSet<string> tried = new();
        private static string run = "";
        private static int reveals, lastRevealRoom = -10;

        private static readonly Collider[] near = new Collider[48];
        private static readonly RaycastHit[] seen = new RaycastHit[32];
        private static NavMeshPath path;

        public Step Now { get; private set; }
        /// <summary>Why it ended, or what it waits for (for tests and the log).</summary>
        public string Why { get; private set; } = "";
        public SpiderBarrelCharge Charge { get; private set; }
        public SpiderBrain Spider { get; private set; }
        public float SpiderAt { get; private set; }
        public static int Reveals => reveals;

        private AdventureSettings.SpiderBarrels set;
        private PlayMakerFSM stages, manager;
        private XROrigin player;
        private Transform holder;
        private string room = "", fight = "";
        private int roomIndex;
        private float since, setAt, nextTick;
        private FsmInt waveCount, waveSize;
        private GameObject own;
        private readonly List<Prop> props = new();
        private readonly List<PlayMakerFSM> points = new();
        private AdventureSettings.BarrelSpot spot;
        private Prop chosen;
        // Every room has its own number: whatever was asked for in an earlier one finds it changed.
        private int ticket;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            ForceNext = false;
            ForcePack = Pack.None;
            ShowCorners = false;
            Told.Clear();
            ForgetRun();
        }

        private static void ForgetRun()
        {
            tried.Clear();
            run = "";
            reveals = 0;
            lastRevealRoom = -10;
        }

        public static void Begin(PlayMakerFSM stages)
        {
            if (Instance != null) return;
            Instance = stages.gameObject.AddComponent<SpiderBarrelDirector>();
            Instance.stages = stages;
        }

        private void OnEnable()
        {
            PlayerEvents.Died += OnPlayerDied;
            AdventureRun.Reloaded += OnReloaded;
        }

        private void OnDisable()
        {
            PlayerEvents.Died -= OnPlayerDied;
            AdventureRun.Reloaded -= OnReloaded;
            Leave("switched off");
            ClearExtras();
            if (Instance == this) Instance = null;
        }

        private void OnPlayerDied(bool _) => Leave("the player died");
        private void OnReloaded()
        {
            Leave("the run was loaded again");
            ClearExtras();
        }

        // ------------------------------------------------------------------------------------------------ a room

        /// <summary>A room starts (Room Sets, before its set comes on): what the last one left is gone first.</summary>
        public void Enter(string newRoom, AdventureSettings.Variant variant, string holderName, string managerName)
        {
            Leave("a new room");
            if (own != null) Destroy(own);
            own = null;
            ClearExtras();
            set = AdventureSettings.I.spiderBarrels;
            if (set == null || !set.on || variant == null) return;
            if (run != AdventureRun.Id)
            {
                ForgetRun();
                run = AdventureRun.Id;
            }
            room = newRoom;
            roomIndex = System.Array.IndexOf(RoomPlan.Rooms, newRoom);
            if (set.packs.on)
            {
                EnterPack(variant, holderName, managerName);
                return;
            }
            string no = NotHere(variant);
            if (no != null)
            {
                Say(variant.id + ": none here, " + no + ".");
                return;
            }
            float roll = RoomPlan.Roll(AdventureRun.Seed, "spiderbarrel." + newRoom + "." + variant.id);
            bool forced = ForceNext;
            ForceNext = false;
            if (roll >= set.chance && !forced)
            {
                Say($"{variant.id}: rolled {roll:F2} of {set.chance:F2}, none this run.");
                return;
            }
            if (!FindRoom(variant.id, holderName, managerName)) return;
            points.Clear();
            foreach (var fsm in holder.GetComponentsInChildren<PlayMakerFSM>(true)) points.Add(fsm);
            spot = null;
            foreach (var s in set.spots) if (s.variant == variant.id) spot = s;
            setAt = -1f;
            Go(Step.Room, $"rolled {roll:F2}{(forced ? " (forced)" : "")}, waits for its fight");
        }

        // The room's own things: its set, its enemy manager and the player.
        private bool FindRoom(string id, string holderName, string managerName)
        {
            holder = stages.transform.Find(holderName);
            var managers = stages.transform.parent != null ? stages.transform.parent.Find(managerName) : null;
            manager = null;
            if (managers != null)
                foreach (var fsm in managers.GetComponents<PlayMakerFSM>())
                    if (fsm.FsmVariables.FindFsmInt("waveSize") != null) manager = fsm;
            player = FindAnyObjectByType<XROrigin>();
            if (holder == null || manager == null || player == null || player.Camera == null)
            {
                Debug.LogError($"[Spider Barrel] {id}: no {(holder == null ? holderName : manager == null ? managerName : "player")}, so none.");
                return false;
            }
            // (-EnemyManager 1 fights in Enemy1 - Wait.)
            fight = "Enemy" + managerName.Substring(managerName.Length - 1) + " - Wait";
            waveCount = manager.FsmVariables.FindFsmInt("numberOfEnemies");
            waveSize = manager.FsmVariables.FindFsmInt("waveSize");
            return true;
        }

        private string NotHere(AdventureSettings.Variant variant)
        {
            if (System.Array.IndexOf(set.variants, variant.id) < 0 || variant.barrels) return "not one of its rooms";
            if (roomIndex < 1) return "it's the first room";
            if (reveals >= set.mostPerRun) return $"{reveals} this run already";
            if (roomIndex == lastRevealRoom + 1) return "the room before had one";
            if (tried.Contains(room)) return "it had its try";
            if (set.spider == null || set.prefabs.Length == 0) return "no spider or barrels set";
            return null;
        }

        /// <summary>
        /// The room is over, in whatever way. First its number changes, so nothing it asked for happens any more; then a
        /// barrel that woke is an ordinary one again and a spider that's left goes in a puff: no kill, no loot.
        /// </summary>
        public void Leave(string why)
        {
            ticket++;
            if (packed) LeavePack();
            if (Charge != null)
            {
                Charge.Broke -= OnBroke;
                Charge.CallOff(true);
                Charge = null;
            }
            TakeAway(Spider);
            Spider = null;
            props.Clear();
            points.Clear();
            chosen = null;
            if (Now != Step.Off) Go(Step.Off, why);
        }

        // In a puff: no kill, no loot.
        private void TakeAway(SpiderBrain spider)
        {
            if (spider == null) return;
            if (set != null && set.puff != null && spider.gameObject.activeInHierarchy)
                Destroy(Instantiate(set.puff, spider.transform.position + Vector3.up * 0.15f, Quaternion.identity), 4f);
            Game.VFX.StunStars.Hide(spider.transform);
            Destroy(spider.gameObject);
        }

        // ------------------------------------------------------------------------------------------------ frame by frame

        private void Update()
        {
            if (Now == Step.Off || Now == Step.Over || Time.time < nextTick) return;
            nextTick = Time.time + Tick;
            if (packed)
            {
                PackTick();
                return;
            }
            switch (Now)
            {
                case Step.Room: InRoom(); break;
                case Step.Fight: BeforeWindow(); break;
                case Step.Window: Look(); break;
                case Step.Awake: WatchBarrel(); break;
                case Step.Out: if (Spider == null || Spider.HealthNow <= 0f) { Spider = null; GiveUp("its spider is dead"); } break;
            }
        }

        // The set comes on: which barrels it makes, and one more where the room has none of its own.
        private void InRoom()
        {
            if (setAt < 0f)
            {
                if (!holder.gameObject.activeInHierarchy) return;
                setAt = Time.time;
            }
            if (points.Count > 0)
            {
                Catch();
                if (Time.time - setAt > CatchSeconds) points.Clear();
            }
            if (spot != null && Time.time - setAt > 0.3f)
            {
                PutOwn();
                spot = null;
            }
            Watch();
            if (Fighting) Go(Step.Fight, props.Count + " barrels to pick from");
        }

        // The room's fight is on, with a bug of its wave alive.
        private bool Fighting => stages.ActiveStateName == fight && EnemyWave.Alive(manager.Fsm) > 0;

        // The wave's last bug is down (between two spawns there may be none for a moment), or the room went on.
        private bool WaveOver => stages.ActiveStateName != fight || (waveCount != null && waveSize != null && waveCount.Value >= waveSize.Value && EnemyWave.Alive(manager.Fsm) == 0);

        // Its points tell what they make: only the prefabs on the list, and only what they made here.
        private void Catch()
        {
            for (int i = points.Count - 1; i >= 0; i--)
            {
                var point = points[i];
                if (point == null) { points.RemoveAt(i); continue; }
                // (Asked before it has run, a PlayMaker FSM complains.)
                if (point.Fsm == null || !point.Fsm.Initialized || !point.gameObject.activeInHierarchy && !point.Fsm.Finished) continue;
                points.RemoveAt(i);
                foreach (var state in point.FsmStates)
                    foreach (var action in state.Actions)
                        if (action is CreateObject create && create.gameObject.Value != null && System.Array.IndexOf(set.prefabs, create.gameObject.Value) >= 0)
                            Take(create.gameObject.Value, point.transform.position);
            }
        }

        private void Take(GameObject prefab, Vector3 at)
        {
            var stuff = Stuff;
            if (stuff == null) return;
            Transform best = null;
            float nearest = 0.8f;
            foreach (Transform t in stuff)
            {
                if (t.name != prefab.name + "(Clone)" || Known(t.gameObject)) continue;
                float far = Vector3.Distance(t.position, at);
                if (far >= nearest) continue;
                nearest = far;
                best = t;
            }
            if (best != null) Add(best.gameObject);
        }

        private bool Known(GameObject go)
        {
            foreach (var p in props) if (p.go == go) return true;
            return false;
        }

        private static Transform Stuff
        {
            get
            {
                var global = FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
                return global != null && global.Value != null ? global.Value.transform : null;
            }
        }

        private void Add(GameObject go)
        {
            if (!go.TryGetComponent(out EnemyHitDamage hits) || !go.TryGetComponent(out XRGrabInteractable grab) || !go.TryGetComponent(out Rigidbody body)) return;
            props.Add(new Prop { go = go, hits = hits, grab = grab, body = body, stood = go.transform.position, health = -1f });
        }

        private void PutOwn()
        {
            var stuff = Stuff;
            if (stuff == null) return;
            // Its place, or a step further into the room when something lies there (a pumpkin that rolled into the corner).
            Vector3 at = Vector3.zero, aside = new Vector3(-Mathf.Sign(spot.at.x) * SpotStep, 0f, 0f), ahead = new Vector3(0f, 0f, -Mathf.Sign(spot.at.z) * SpotStep);
            string taken = null;
            for (int i = 0; i < 4; i++)
            {
                at = holder.TransformPoint(spot.at + (i % 2 == 1 ? aside : Vector3.zero) + (i > 1 ? ahead : Vector3.zero));
                if (Physics.OverlapBoxNonAlloc(at + Vector3.up * 0.4f, new Vector3(FootRoom, 0.3f, FootRoom), near, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore) == 0)
                {
                    taken = null;
                    break;
                }
                taken = near[0].name;
            }
            if (taken != null)
            {
                Debug.LogWarning($"[Spider Barrel] {room}: {taken} stands where its barrel should, so none.");
                return;
            }
            own = Instantiate(set.prefabs[0], at, holder.rotation * Quaternion.Euler(0f, spot.turn, 0f), stuff);
            Add(own);
        }

        // Grabbed, moved, hurt or gone: an ordinary barrel, never the one.
        private void Watch()
        {
            for (int i = props.Count - 1; i >= 0; i--)
            {
                var p = props[i];
                if (p.go == null || !p.go.activeInHierarchy || p.hits.IsDead) { props.RemoveAt(i); continue; }
                if (!p.settled)
                {
                    // Where it came to rest, a moment after the furniture landed.
                    if (Time.time - setAt < 1.5f) continue;
                    p.settled = true;
                    p.stood = p.go.transform.position;
                    p.health = p.hits.HealthLeft;
                }
                if (p.grab.isSelected || (p.go.transform.position - p.stood).sqrMagnitude > 0.09f || p.hits.HealthLeft < p.health - 0.001f) p.touched = true;
            }
        }

        private void BeforeWindow()
        {
            Watch();
            if (WaveOver) { GiveUp("its fight was over before it woke"); return; }
            if (!Fighting) { since = Time.time; return; }
            if (Time.time - since < set.waitSeconds) return;
            tried.Add(room);
            chosen = Pick(out string none);
            if (chosen == null)
            {
                // (What hung on the walls is still falling as the fight starts: it looks again for a moment.)
                Why = "no barrel it could be: " + none;
                if (props.Count == 0 || Time.time - since > set.waitSeconds + set.windowSeconds) GiveUp(Why);
                return;
            }
            Charge = SpiderBarrelCharge.PutOn(chosen.go, set, player);
            if (Charge == null)
            {
                Debug.LogError($"[Spider Barrel] {room}: {chosen.go.name} can't be one (a part is missing).");
                GiveUp("a part is missing");
                return;
            }
            Go(Step.Window, $"{chosen.go.name} at {chosen.go.transform.position:F2}");
        }

        // The barrels that stand free, upright and untouched; of those the one the player would see best.
        private Prop Pick(out string none)
        {
            none = props.Count == 0 ? "the room has none" : "";
            Prop best = null;
            float least = float.MaxValue;
            Vector3 head = player.Camera.transform.position, ahead = Flat(player.Camera.transform.forward);
            foreach (var p in props)
            {
                string no = Unfit(p);
                if (no != null)
                {
                    none += $"[{p.go.transform.position:F1} {no}] ";
                    continue;
                }
                Vector3 to = Flat(p.go.transform.position - head, false);
                float far = to.magnitude;
                float cost = Vector3.Angle(ahead, to) / set.viewAngle + Mathf.Max(0f, set.distance.x - far) + Mathf.Max(0f, far - set.distance.y);
                if (cost >= least) continue;
                least = cost;
                best = p;
            }
            return best;
        }

        // What can't change in a few seconds.
        private string Unfit(Prop p) => p.touched ? "touched" : Standing(p);

        // Nobody's hand on it, upright, on the floor, with room for its feet and nothing on it.
        private string Standing(Prop p)
        {
            var t = p.go.transform;
            if (HeldThings.InUse(p.grab)) return "touched";
            if (KnightArmorHider.Instance != null && KnightArmorHider.Instance.Hides(p.hits)) return "hides armor";
            if (t.up.y < 0.97f) return "not upright";
            if (p.body.linearVelocity.sqrMagnitude > 0.01f) return "not settled";
            if (!FloorUnder(t.position, t, out float floor) || Mathf.Abs(floor - t.position.y) > 0.08f) return "not on the floor";
            var box = p.go.GetComponent<BoxCollider>();
            float half = box.size.x * 0.5f * t.lossyScale.x, tall = box.size.y * t.lossyScale.y;
            // Room for its feet all round, and nothing on it.
            if (Touches(new Vector3(t.position.x, floor + 0.24f, t.position.z), new Vector3(half + 0.1f, 0.12f, half + 0.1f), t, true)) return "something at its feet";
            if (Touches(new Vector3(t.position.x, floor + tall + 0.12f, t.position.z), new Vector3(half * 0.8f, 0.08f, half * 0.8f), t, packed)) return "something on it";
            if (FallEdge.Covers(t.position)) return "over the edge";
            return null;
        }

        private bool Touches(Vector3 at, Vector3 half, Transform but, bool smallMayBe)
        {
            int count = Physics.OverlapBoxNonAlloc(at, half, near, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = near[i];
                if (c.transform.IsChildOf(but) || c.transform.IsChildOf(player.transform)) continue;
                // (A candy, or a bug running by.)
                if (smallMayBe && (SpiderBarrelCharge.SmallAndLoose(c) || c.GetComponentInParent<SpiderBrain>() != null)) continue;
                return true;
            }
            return false;
        }

        private static bool FloorUnder(Vector3 at, Transform but, out float height)
        {
            height = 0f;
            int count = Physics.RaycastNonAlloc(at + Vector3.up * 0.4f, Vector3.down, seen, 0.8f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            for (int i = 0; i < count; i++)
                if (seen[i].normal.y > 0.6f && !seen[i].collider.transform.IsChildOf(but) && seen[i].point.y > best) best = seen[i].point.y;
            height = best;
            return best > float.MinValue;
        }

        // The window: the first fair moment. None in time: it stays a barrel.
        private void Look()
        {
            if (WaveOver) { GiveUp("the last bug fell first"); return; }
            if (chosen.go == null || Charge == null || Charge.InHandOrBroken) { GiveUp("a hand had it first"); return; }
            Watch();
            if (chosen.touched) { GiveUp("it was moved or hit first"); return; }
            string no = Fighting || Game.Saving.Checkpoints.IsDying || Time.timeScale <= 0f ? Unfair(chosen, Charge) : "no bug about";
            if (no != null)
            {
                Why = no;
                if (Time.time - since > set.windowSeconds) GiveUp("no fair moment: " + no);
                return;
            }
            FloorUnder(chosen.go.transform.position, chosen.go.transform, out float floor);
            if (!Charge.Wake(floor)) { GiveUp("a hand had it first"); return; }
            Charge.Broke += OnBroke;
            reveals++;
            lastRevealRoom = roomIndex;
            Go(Step.Awake, $"wakes {Vector3.Distance(Flat(chosen.go.transform.position, false), Flat(player.Camera.transform.position, false)):F1} m away");
        }

        // What must be so in this very moment. Null: fair.
        private string Unfair(Prop p, SpiderBarrelCharge charge)
        {
            if (Game.Saving.Checkpoints.IsDying || Time.timeScale <= 0f) return "the player isn't playing";
            var barrel = p.go.transform;
            Vector3 head = player.Camera.transform.position, to = Flat(barrel.position - head, false);
            float far = to.magnitude;
            if (far < set.distance.x || far > set.distance.y) return $"{far:F1} m away";
            if (Vector3.Angle(Flat(player.Camera.transform.forward), to) > set.viewAngle) return "out of view";
            if (SpiderBrain.AnyStrikingNear(head, 2f)) return "a bug is on the player";
            if (!Sees(head, barrel)) return "something in between";
            float clear = charge.ClearLane(-to.normalized, Mathf.Min(set.clearLane, far - 0.5f), out string ends);
            if (clear < Mathf.Min(set.clearLane, far - 0.5f) - 0.01f) return $"only {clear:F1} m to {ends}";
            Vector3 lands = barrel.position - to.normalized * 0.6f;
            if (!NavMesh.SamplePosition(lands, out var start, 0.4f, charge.Walk) || !Reaches(start.position, barrel.position.y, charge.Walk)) return "no way for a spider";
            return null;
        }

        private bool Sees(Vector3 head, Transform barrel)
        {
            Vector3 to = barrel.position + Vector3.up * 0.4f - head;
            int count = Physics.RaycastNonAlloc(head, to.normalized, seen, to.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            float mine = to.magnitude;
            for (int i = 0; i < count; i++)
                if (seen[i].collider.transform.IsChildOf(barrel)) mine = Mathf.Min(mine, seen[i].distance);
            for (int i = 0; i < count; i++)
            {
                var hit = seen[i];
                if (hit.distance >= mine || hit.collider.transform.IsChildOf(barrel) || hit.collider.transform.IsChildOf(player.transform)) continue;
                // A bug running by, or what's in the player's hand, hides nothing.
                if (hit.rigidbody != null && (hit.rigidbody.TryGetComponent<SpiderBrain>(out _) || hit.rigidbody.TryGetComponent(out XRGrabInteractable held) && held.isSelected)) continue;
                return false;
            }
            return true;
        }

        // A spider can walk from there to the player (floor: the height of the floor they're on).
        private bool Reaches(Vector3 from, float floor, NavMeshQueryFilter walk)
        {
            path ??= new NavMeshPath();
            Vector3 feet = player.Camera.transform.position;
            feet.y = floor;
            return NavMesh.SamplePosition(feet, out var there, 1.5f, walk) &&
                   NavMesh.CalculatePath(from, there.position, walk, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        // Awake: the last bug of the wave dead, it folds away again, or trips if it's running already.
        private void WatchBarrel()
        {
            if (Charge == null)
            {
                GiveUp("it's gone");
                return;
            }
            if (!WaveOver) return;
            if (Charge.Now == SpiderBarrelCharge.Phase.Tell)
            {
                Charge.Broke -= OnBroke;
                Charge.CallOff(false);
                Charge = null;
                GiveUp("the last bug fell as it woke");
            }
            else Charge.Trip();
        }

        // ------------------------------------------------------------------------------------------------ it broke

        private void OnBroke(SpiderBarrelCharge barrel)
        {
            barrel.Broke -= OnBroke;
            Charge = null;
            Say($"broke on {barrel.BrokeOn} ({barrel.BrokeBy}) after {barrel.Travelled:F2} m{(barrel.HurtPlayer ? ", the player is hurt" : "")}.");
            if (barrel.BrokeBy == SpiderBarrelCharge.Cause.WaveOver)
            {
                GiveUp("the last bug fell as it ran");
                return;
            }
            if (!Landing(barrel, out Vector3 at))
            {
                Debug.LogError($"[Spider Barrel] {room}: no safe place for its spider ({barrel.BrokeBy} on {barrel.BrokeOn}, at {barrel.transform.position:F2}), so none came out.");
                GiveUp("no safe place for its spider");
                return;
            }
            Vector3 to = Flat(player.Camera.transform.position - at, false);
            var stuff = Stuff;
            Spider = SpiderBrain.MakeBarrelSpider(set.spider, barrel.Look, at, to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to) : barrel.transform.rotation, stuff, set.dizzySeconds, set.approachSeconds);
            SpiderAt = Time.time;
            if (Spider == null)
            {
                Debug.LogError($"[Spider Barrel] {set.spider.name} has no Spider Brain.");
                GiveUp("no spider brain");
                return;
            }
            Go(Step.Out, $"its spider sits at {at:F2}");
            StartCoroutine(PiecesAway(at, Vector3.Cross(Vector3.up, barrel.Heading)));
        }

        // The barrel's own pieces fall round it, not on it: for a moment those over it are pushed outwards.
        private System.Collections.IEnumerator PiecesAway(Vector3 at, Vector3 side)
        {
            var wait = new WaitForFixedUpdate();
            for (float t = 0f; t < PiecesSeconds; t += Time.fixedDeltaTime)
            {
                yield return wait;
                int count = Physics.OverlapCapsuleNonAlloc(at, at + Vector3.up * 1.6f, PiecesRadius, near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var piece = near[i].attachedRigidbody;
                    if (piece == null || piece.isKinematic || !piece.name.StartsWith(PieceName)) continue;
                    Vector3 off = Flat(piece.worldCenterOfMass - at, false), now = piece.linearVelocity;
                    off = off.sqrMagnitude > 0.01f ? off.normalized : side;
                    float outward = Vector3.Dot(now, off);
                    if (outward < PiecesSpeed) piece.linearVelocity = now + off * (PiecesSpeed - outward);
                }
            }
        }

        // Back from what it hit, on the way it came; else to either side; else the last good floor it ran over.
        private bool Landing(SpiderBarrelCharge barrel, out Vector3 at)
        {
            Vector3 middle = barrel.transform.position, way = barrel.Heading, side = Vector3.Cross(Vector3.up, way);
            middle.y = barrel.FloorY;
            float back = barrel.BrokeBy switch
            {
                SpiderBarrelCharge.Cause.Player => 0.4f,
                SpiderBarrelCharge.Cause.Blocked or SpiderBarrelCharge.Cause.Bug => 0.25f,
                SpiderBarrelCharge.Cause.Ledge => 0.3f,
                _ => 0.1f,
            };
            Vector3 first = middle - way * back;
            for (int i = 0; i < 6; i++)
            {
                Vector3 spotNow = i switch
                {
                    0 => first,
                    1 => first + side * 0.35f,
                    2 => first - side * 0.35f,
                    3 => first - way * 0.35f,
                    4 => barrel.LastSafe,
                    _ => barrel.LastSafe - way * 0.4f,
                };
                if (Good(spotNow, barrel.transform, barrel.transform.position, barrel.FloorY, barrel.Walk, out at)) return true;
            }
            at = default;
            return false;
        }

        // Broken: where the barrel was as it broke.
        private bool Good(Vector3 spotNow, Transform barrel, Vector3 broken, float floor, NavMeshQueryFilter walk, out Vector3 at)
        {
            at = default;
            if (!NavMesh.SamplePosition(spotNow, out var hit, 0.3f, walk) || Mathf.Abs(hit.position.y - floor) > 0.25f) return false;
            at = hit.position;
            Vector3 head = player.Camera.transform.position;
            if (Flat(at - head, false).magnitude < 0.55f || FallEdge.Covers(at)) return false;
            // Clear of walls and furniture. (Bugs, loose things and the barrel itself make way.)
            int count = Physics.OverlapSphereNonAlloc(at + Vector3.up * (SpiderRadius + 0.08f), SpiderRadius * 0.8f, near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = near[i];
                if (c.transform.IsChildOf(barrel) || c.transform.IsChildOf(player.transform)) continue;
                if (c.attachedRigidbody != null) continue;
                return false;
            }
            // No wall between it and where the barrel was.
            Vector3 from = new(broken.x, floor + 0.3f, broken.z), over = at + Vector3.up * 0.3f - from;
            if (over.magnitude > 0.05f)
            {
                count = Physics.RaycastNonAlloc(from, over.normalized, seen, over.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                    if (seen[i].rigidbody == null && !seen[i].collider.transform.IsChildOf(player.transform)) return false;
            }
            return Reaches(at, floor, walk);
        }

        // ------------------------------------------------------------------------------------------------

        private void GiveUp(string why)
        {
            if (Charge != null)
            {
                Charge.Broke -= OnBroke;
                Charge.CallOff(true);
                Charge = null;
            }
            props.Clear();
            points.Clear();
            chosen = null;
            Go(Step.Over, why);
        }

        private void Go(Step next, string why)
        {
            Now = next;
            Why = why;
            since = Time.time;
            Say($"{room} #{ticket} {next}: {why}.");
        }

        private static Vector3 Flat(Vector3 v, bool one = true)
        {
            v.y = 0f;
            return one ? v.normalized : v;
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private static void Say(string what)
        {
            Debug.Log("[Spider Barrel] " + what);
            if (Told.Count > 300) Told.RemoveAt(0);
            Told.Add($"{Time.time:F2} {what}");
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (packed)
            {
                DrawPack();
                return;
            }
            foreach (var p in props)
            {
                if (p.go == null) continue;
                Gizmos.color = p == chosen ? Color.red : p.touched ? Color.gray : Color.cyan;
                Gizmos.DrawWireSphere(p.go.transform.position + Vector3.up * 0.7f, 0.12f);
            }
            if (Spider == null) return;
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(Spider.transform.position, SpiderRadius);
        }

        /// <summary>Tests: the run's memory is empty again.</summary>
        public static void TestForgetRun() => ForgetRun();
#endif
    }
}
