using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Adventure;
using Game.Combat;
using Game.Rooms;
using Game.Story;
using HutongGames.PlayMaker;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Castle
{
    /// <summary>
    /// The castle of one run (plan/game/429-Connected-Castle.md): both rooms stand, one is awake. It is the one that says which
    /// room is active and unlocks its door when its own piece was really picked up. The dark hallway behind it is the loading
    /// place (the owner, 31 December): the door shuts behind the player; as they come near the next room, all of the old one is
    /// cleared away and the new one gets its floor and its light, a piece of the work each frame; in it, its door shuts too, and
    /// then its runner head comes, its hat table, and with the hat its furniture.
    /// Every room system of the game takes its room to be at the world's middle. So at the hand-over the whole castle moves, with
    /// the player and all they carry, in one frame: the next room is then at the middle. Nobody sees it, all moves alike.
    /// (Before Carry Held Things, -200: what the hands hold comes along in the same frame.)
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public class CastleRun : MonoBehaviour
    {
        public const string RoadKey = "castle.road", Castle = "castle", OldRoad = "old";

        public static CastleRun I { get; private set; }

        /// <summary>The road this run is on, as it was pinned at its start ("" = none yet).</summary>
        public static string Road => AdventureRun.ChoiceOf(RoadKey) ?? "";
        public static bool OnCastle => CastleSettings.Allowed && Road == Castle;

        /// <summary>The room that is awake: the only one that may make enemies.</summary>
        public string Active { get; private set; }
        /// <summary>Goes up with every hand-over: what was asked for in an older one is not wanted any more.</summary>
        public int Generation { get; private set; }
        public CastleShell Storage { get; private set; }
        public CastleShell Bedroom { get; private set; }
        /// <summary>The hallway between the two rooms; null in a run that goes on in the Bedroom.</summary>
        public CastleHall Hall { get; private set; }
        /// <summary>Storage's way out into the hallway (null in a run that goes on in the Bedroom), the Bedroom's way in, its way out.</summary>
        public CastleDoor Door { get; private set; }
        public CastleDoor Entry { get; private set; }
        public CastleDoor WayOut { get; private set; }
        /// <summary>The player walked out by the Bedroom's door (the end of the prototype).</summary>
        public bool WentOut { get; private set; }
        public int Commits { get; private set; }
        /// <summary>Pieces taken, doors unlocked, and rooms paid, each counted (for tests: never more than one a room).</summary>
        public int PiecesTaken { get; private set; }
        public int Unlocks { get; private set; }
        public int Paid { get; private set; }
        /// <summary>Things of the room behind still to be taken away.</summary>
        public int Leftover => behind.Count;
        /// <summary>The move's own work, all in one frame (milliseconds).</summary>
        public double ShiftMs { get; private set; }
        public float SealedAt { get; private set; } = -1f;
        /// <summary>The next room is awake: GAMESTAGES goes on there, and its door unlocks. When that was.</summary>
        public bool RoomReady { get; private set; }
        public float ReadyAt { get; private set; } = -1f;
        /// <summary>The player is in the next room, its door shut behind them; and when that was.</summary>
        public bool Arrived { get; private set; }
        public float ArrivedAt { get; private set; } = -1f;
        public event Action<string> Entered;

        private readonly HashSet<string> taken = new();
        private readonly List<GameObject> behind = new();
        private readonly List<GameObject> switchedOff = new();
        // The big furniture both hats bring: its spawn points, and where each piece stands in the castle. (And those that have come.)
        private readonly Dictionary<Transform, CastleSettings.Furniture> places = new();
        private readonly HashSet<Transform> placed = new();
        private static HashSet<GameObject> firstRoots;
        private Transform stub, clouds;
        private CastleBattleLight battle;
        private PlayMakerFSM stages;
        private bool shut, inside, latched;
        private float nextLook, lostSince = -1f, lightTo = -1f;
        private (EnemyHitDamage hit, PlayMakerFSM[] fsms) secretDoor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            I = null;
            firstRoots = null;
        }

        /// <summary>The scene's own things stay where they are when the castle moves: noted before the game makes any.</summary>
        public static void NoteScene(UnityEngine.SceneManagement.Scene scene) => firstRoots = new HashSet<GameObject>(scene.GetRootGameObjects());

        // ------------------------------------------------------------------------------------------------ the road

        /// <summary>
        /// The run's road, picked once and kept for all of the run. Begins: at its start (a run that is only loaded again and has
        /// no road yet began before there was a castle). No castle can be built: the old road, now, before anyone has left.
        /// </summary>
        public static bool PickRoad(bool begins)
        {
            if (Road == "")
            {
                string why = !begins ? "the run began on it" : !CastleSettings.On ? "the switch is off" : CanBuild();
                AdventureRun.SetChoice(RoadKey, why == null ? Castle : OldRoad);
                if (why == null) Plan();
                AdventureRun.SaveNow();
                if (CastleSettings.On || why == null) Debug.Log($"[Castle] This run takes the {(why == null ? "castle" : "old road: " + why)}.");
            }
            return OnCastle;
        }

        // The prototype's rooms are fixed.
        private static void Plan()
        {
            var set = CastleSettings.I;
            var rooms = AdventureSettings.I.rooms;
            if (rooms.Find(set.storageRoom) is { Plays: true }) AdventureRun.SetVariant(RoomPlan.Storage, set.storageRoom);
            var hats = set.bedroomHats.Where(id => rooms.Find(id) is { Plays: true }).ToArray();
            if (hats.Length < 2) return;
            AdventureRun.SetVariant(RoomPlan.Bedroom, "");
            AdventureRun.SetChoice("hats." + RoomPlan.Bedroom, string.Join(",", hats));
        }

        /// <summary>Null: it can. Otherwise what is missing.</summary>
        public static string CanBuild()
        {
            if (Game.GameStages.Fsm() == null) return "no GAMESTAGES";
            var point = CastleShell.FindPoint("Bedroom_Base_Pos");
            var kit = point != null ? CastleShell.Made(point) : null;
            if (kit == null || kit.GetComponent<RoomKit>() == null) return "no room kit";
            foreach (string part in new[] { "Mini", "Big", "Teleport Area", "Fall Edges" }) if (kit.transform.Find(part) == null) return "the room kit has no " + part;
            if (!kit.transform.Find("Mini").Cast<Transform>().Any(t => t.name.StartsWith("BR_Kit_Door_Wide"))) return "the room kit has no door";
            return null;
        }

        // ------------------------------------------------------------------------------------------------ building it

        private static CastleRun Make()
        {
            if (I != null) return I;
            I = new GameObject("Castle Run").AddComponent<CastleRun>();
            I.stages = Game.GameStages.Fsm();
            I.battle = I.gameObject.AddComponent<CastleBattleLight>();
            return I;
        }

        private void OnEnable()
        {
            StorySeed.Shown += OnSeed;
            StorySeed.Taken += OnTaken;
            StaggeredSpawn.AlsoSkip = LeftOut;
            StaggeredSpawn.KeepOut = InDoorway;
        }

        private void OnDisable()
        {
            StorySeed.Shown -= OnSeed;
            StorySeed.Taken -= OnTaken;
            StaggeredSpawn.AlsoSkip = null;
            StaggeredSpawn.KeepOut = null;
            if (I == this) I = null;
        }

        /// <summary>Storage stands (the game has just made its kit); behind its locked door the dark hallway, and at its end the Bedroom.</summary>
        public static void StandStorage()
        {
            var kit = Game.Gates.GateExit.Global("Bedroom_Base");
            if (kit == null) { Debug.LogError("[Castle] No room kit was made."); return; }
            var run = Make();
            var set = CastleSettings.I;
            run.Active = RoomPlan.Storage;
            // (The kit has only begun to rise: all is measured from where it will stand.)
            var rising = kit.transform.position;
            var point = CastleShell.FindPoint("Bedroom_Base_Pos");
            if (point != null) kit.transform.position = point.position;
            run.Storage = CastleShell.Storage(kit);
            var other = CastleShell.MakeKit(kit.transform.position + set.BedroomStands + Vector3.down * 0.003f);
            if (other == null) { Debug.LogError("[Castle] The second room couldn't be made."); return; }
            other.transform.SetParent(kit.transform.parent, true);
            run.Bedroom = CastleShell.Bedroom(other);
            run.Bedroom.Sleep();
            run.clouds = kit.transform.Find("Cloud Sea 429");
            run.CloudsOff(other);
            run.Door = run.DoorAt(kit.transform, run.Storage.Forward);
            var rear = run.Bedroom.Rear;
            run.Entry = run.DoorAt(other.transform, new Pose(rear.position, rear.rotation * Quaternion.Euler(0f, 180f, 0f)));
            run.Hall = CastleHall.Make(run.Bedroom, run.Door.transform, set.HallLong);
            if (run.Storage.EdgesOff(run.Bedroom.transform, Vector3.zero, 4.1f, 4.1f) + run.EdgesOffHall(run.Storage) == 0) Debug.LogWarning("[Castle] No Fall Edge lies over the hallway and the Bedroom.");
            run.Door.Shut += run.Behind;
            run.Entry.Shut += () => run.inside = true;
            run.Exits();
            run.Places();
            run.LatchSecret();
            run.NoDebris();
            foreach (var shell in new[] { run.Storage, run.Bedroom })
                foreach (string p in shell.Problems) Debug.LogError("[Castle] " + p);
            kit.transform.position = rising;
            Physics.SyncTransforms();
            Debug.Log("[Castle] Storage and the Bedroom stand.");
        }

        /// <summary>A run that goes on in the Bedroom: that room alone, the door it was entered by sealed.</summary>
        public static void StandBedroom()
        {
            var kit = Game.Gates.GateExit.Global("Bedroom_Base");
            if (kit == null) { Debug.LogError("[Castle] No room kit was made."); return; }
            var run = Make();
            run.Active = RoomPlan.Bedroom;
            var rising = kit.transform.position;
            var point = CastleShell.FindPoint("Bedroom_Base_Pos");
            if (point != null) kit.transform.position = point.position;
            run.Bedroom = CastleShell.Bedroom(kit);
            run.clouds = kit.transform.Find("Cloud Sea 429");
            var rear = run.Bedroom.Rear;
            run.Entry = run.DoorAt(kit.transform, new Pose(rear.position, rear.rotation * Quaternion.Euler(0f, 180f, 0f)));
            run.Entry.SealNow();
            run.RoomReady = run.Arrived = true;
            run.Exits();
            run.Places();
            run.LatchSecret();
            run.NoDebris();
            foreach (string p in run.Bedroom.Problems) Debug.LogError("[Castle] " + p);
            kit.transform.position = rising;
            Physics.SyncTransforms();
        }

        private CastleDoor DoorAt(Transform room, Pose at)
        {
            var frame = room.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Chained_Door");
            var look = frame != null ? frame.Find("Castle_Look") : null;
            return CastleDoor.Make(room.parent, room.TransformPoint(at.position), room.rotation * at.rotation, look != null ? look.gameObject : null, null);
        }

        // The Bedroom's way out, and the dark landing behind it: the next wing isn't built.
        private void Exits()
        {
            WayOut = DoorAt(Bedroom.transform, Bedroom.Forward);
            WayOut.StaysOpen = true;
            WayOut.Through += () => WentOut = true;
            stub = CastleShell.Landing(Bedroom, WayOut.transform);
        }

        private int EdgesOffHall(CastleShell room) => Hall == null ? 0 : room.EdgesOff(Hall.transform, new Vector3(0f, 0f, Hall.Long * 0.5f), 1.5f, Hall.Long * 0.5f);

        private void CloudsOff(GameObject kit)
        {
            var more = kit.transform.Find("Cloud Sea 429");
            if (more != null) more.gameObject.SetActive(false);
        }

        // The managers' own door debris lies where the old doors were.
        private void NoDebris()
        {
            var all = stages.transform.parent;
            foreach (string manager in new[] { "-EnemyManager 0", "-EnemyManager 1" })
            {
                var m = all != null ? all.Find(manager) : null;
                if (m == null) continue;
                foreach (Transform t in m)
                    if (t.name.StartsWith("Door_Break") && t.gameObject.activeSelf)
                    {
                        t.gameObject.SetActive(false);
                        switchedOff.Add(t.gameObject);
                    }
            }
        }

        // The Bedroom is empty till a hat is picked, as in the Adventure from before (the owner, 31 December). Its big furniture
        // comes with the rest then, but where the castle's doors leave room for it.
        private void Places()
        {
            var holder = stages.transform.Find("--Bedroom--");
            foreach (var f in CastleSettings.I.bedroomShared)
            {
                var point = PointOf(holder, f.point, f.which);
                if (point != null && CastleShell.Made(point) != null) places[point] = f;
                else Debug.LogError($"[Castle] No {f.point} ({f.which}) in --Bedroom--.");
            }
        }

        private void Put(Transform point)
        {
            if (Bedroom == null || !placed.Add(point)) return;
            var f = places[point];
            var home = Game.Gates.GateExit.Global("CurrentlySpawnedStuffs");
            Instantiate(CastleShell.Made(point), Bedroom.transform.TransformPoint(f.at), Bedroom.transform.rotation * Quaternion.Euler(0f, f.turn, 0f), home != null ? home.transform : Bedroom.transform.parent);
        }

        /// <summary>Big pieces of furniture that have come into the Bedroom (for tests).</summary>
        public int Placed => placed.Count;

        private static Transform PointOf(Transform holder, string name, int which)
        {
            if (holder == null) return null;
            foreach (Transform t in holder)
                if (t.name.Trim() == name.Trim() && which-- == 0) return t;
            return null;
        }

        // ------------------------------------------------------------------------------------------------ what a room leaves out

        private bool LeftOut(GameObject point)
        {
            if (point == null) return false;
            if (Active == RoomPlan.Bedroom && places.ContainsKey(point.transform))
            {
                Put(point.transform);
                return true;
            }
            return point.transform.parent != null && point.transform.parent.name.StartsWith("--") && InDoorway(point.transform.position);
        }

        private bool InDoorway(Vector3 at)
        {
            var set = CastleSettings.I;
            foreach (var r in Active == RoomPlan.Storage ? set.storageKeepOut : set.bedroomKeepOut)
                if (r.Contains(new Vector2(at.x, at.z))) return true;
            return false;
        }

        // ------------------------------------------------------------------------------------------------ the piece

        private static string PieceOf(string room) => room == RoomPlan.Storage ? "Seed_Shield" : "Seed_Head";
        private static string FlagOf(string room) => room == RoomPlan.Storage ? "Shield_Gear" : "Head_Gear";
        private static string FightOf(string room) => room == RoomPlan.Storage ? "Mini Enemy" : "Enemy1 - Wait";
        private static string DoorOf(string room) => room == RoomPlan.Storage ? CastleFlow.StorageDoor : CastleFlow.BedroomDoor;
        private bool InFight => stages.ActiveStateName == FightOf(Active) || stages.ActiveStateName == DoorOf(Active);
        /// <summary>GAMESTAGES' flag of the room's piece is up.</summary>
        public static bool FlagUp(string room) => Game.GameStages.GetBool(FlagOf(room));
        private static string KeyOf(string room) => "castle.piece." + room;

        /// <summary>This room's piece was picked up in this run.</summary>
        public static bool HasPiece(string room) => AdventureRun.IsSettled(KeyOf(room));

        // A piece lies there until it's picked up: the old road takes it as taken after five minutes.
        private void OnSeed(StorySeed seed)
        {
            if (seed == null || !seed.name.StartsWith(PieceOf(Active))) return;
            foreach (var fsm in seed.GetComponents<PlayMakerFSM>())
                foreach (var state in fsm.FsmStates)
                    foreach (var action in state.Actions)
                        if (action is HutongGames.PlayMaker.Actions.Wait wait && wait.time.Value > 60f) wait.time.Value = 1e7f;
        }

        private void OnTaken(StorySeed seed)
        {
            if (seed == null || !InFight || !seed.name.StartsWith(PieceOf(Active)) || !taken.Add(Active)) return;
            PiecesTaken++;
        }

        /// <summary>
        /// The room's piece is in the pocket: its rewards are paid, once a run, and its door is unlocked. False: the flag came up
        /// without a pick-up (nothing in the castle does that), so the door stays shut.
        /// </summary>
        public bool RoomDone(string room)
        {
            var door = room == RoomPlan.Storage ? Door : WayOut;
            bool had = HasPiece(room);
            if (!had && !taken.Contains(room))
            {
                Debug.LogWarning($"[Castle] {room}: its flag is up, but its piece wasn't picked up. The door stays locked.");
                Game.GameStages.SetBool(FlagOf(room), false, this);
                return false;
            }
            if (!had)
            {
                AdventureRun.Settle(KeyOf(room));
                Paid++;
                CandyFinds.RoomDone(room);
                if (RoomSets.Instance != null) RoomSets.Instance.RoomWon(room, true);
                GreenSigns.Passed(FightOf(room), room == RoomPlan.Storage ? "Green Path - Storage" : "Green Path - Bedroom");
                AdventureRun.SaveNow();
            }
            else Game.GameStages.SetBool(FlagOf(room), true, this);
            if (door != null && door.Unlock()) Unlocks++;
            if (room == RoomPlan.Bedroom) UnlatchSecret();
            return true;
        }

        // The chest or the piece is gone and nobody picked it up (broken, or lost out of the room): there's another.
        private void WatchPiece()
        {
            if (!InFight || taken.Contains(Active)) { lostSince = -1f; return; }
            var manager = stages.transform.parent.Find(Active == RoomPlan.Storage ? "-EnemyManager 0" : "-EnemyManager 1");
            if (manager == null || manager.gameObject.activeSelf) { lostSince = -1f; return; }
            string chest = "Treasure_Chest_and_" + PieceOf(Active);
            foreach (var fsm in FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (fsm.name.StartsWith(chest) || fsm.name.StartsWith(PieceOf(Active)) || fsm.name.StartsWith("Seed_Pos")) { lostSince = -1f; return; }
            if (lostSince < 0f) { lostSince = Time.time; return; }
            if (Time.time - lostSince < 2.5f) return;
            lostSince = -1f;
            GameObject prefab = null;
            foreach (var makes in CastleShell.Makes(manager)) if (makes.name.StartsWith(chest)) prefab = makes;
            if (prefab == null) return;
            var parent = Game.Gates.GateExit.Global("CurrentlySpawnedStuffs");
            Instantiate(prefab, new Vector3(0f, 1.2f, 0f), Quaternion.identity, parent != null ? parent.transform : null);
            Restored++;
            Debug.Log($"[Castle] {Active}: its piece was lost and is back in the room's middle.");
        }

        /// <summary>Lost pieces brought back (for tests).</summary>
        public int Restored { get; private set; }

        // ------------------------------------------------------------------------------------------------ the secret

        // The Bedroom's secret opens once its piece is taken: no second fight in the middle of the first. Paid once a run.
        private void LatchSecret()
        {
            var door = Bedroom != null ? Bedroom.SecretDoor : null;
            if (door == null) return;
            var fsms = door.GetComponents<PlayMakerFSM>();
            foreach (var fsm in fsms) fsm.enabled = false;
            door.TryGetComponent(out EnemyHitDamage hit);
            if (hit != null) hit.enabled = false;
            secretDoor = (hit, fsms);
            latched = true;
        }

        private void UnlatchSecret()
        {
            if (!latched || AdventureRun.IsSettled(SecretKey)) return;
            latched = false;
            foreach (var fsm in secretDoor.fsms)
            {
                if (fsm == null) continue;
                var health = fsm.FsmVariables.FindFsmFloat("health");
                if (health != null) health.Value = 300f;
                fsm.enabled = true;
            }
            if (secretDoor.hit != null) secretDoor.hit.enabled = true;
        }

        public const string SecretKey = "castle.secret.bedroom";
        public bool SecretLatched => latched;

        private void WatchSecret()
        {
            if (Bedroom == null || latched || AdventureRun.IsSettled(SecretKey) || !Bedroom.TryGetComponent(out SecretRoom secret) || string.IsNullOrEmpty(secret.Outcome)) return;
            AdventureRun.Settle(SecretKey);
            AdventureRun.SaveNow();
        }

        /// <summary>The broken secret door's own pieces fall in its opening: they go aside as at any castle door.</summary>
        public readonly CastleWalkway SecretWay = new();
        private SecretRoom secretRoom;
        private XROrigin rig;

        private void ClearSecret()
        {
            if (Bedroom == null || latched || Active != RoomPlan.Bedroom) return;
            if (secretRoom == null && !Bedroom.TryGetComponent(out secretRoom)) return;
            if (!secretRoom.IsOpen) return;
            if (rig == null) rig = FindAnyObjectByType<XROrigin>();
            SecretWay.Clear(Bedroom.transform.TransformPoint(CastleShell.SecretDoorway), Bedroom.transform.rotation, rig != null ? rig.transform : null, CastleSettings.I.debrisSeconds);
        }

        // ------------------------------------------------------------------------------------------------ the hand-over

        private void Update()
        {
            if (stages == null) { Destroy(gameObject); return; }
            string now = stages.ActiveStateName ?? "";
            if (now is "BR_GO" or "Game Over" or "clean all" or "Walk Tuttorial" or "Move to Fairy" or "Stage 1 - The Start" or "Door Shortcut" or "Clean Stage 1" or "CP Bedroom")
            {
                TakeDown();
                return;
            }
            if (shut && !HandedOver && Hall != null && Head() is { } head && Hall.transform.InverseTransformPoint(head).z > Hall.Long - CastleSettings.I.loadsAt)
            {
                HandOver();
                StartCoroutine(BringOut());
            }
            if (inside)
            {
                inside = false;
                Arrive();
            }
            if (Hall != null && Door != null && Door.Now is not (CastleDoor.State.Locked or CastleDoor.State.Unlocked)) Hall.Kindle();
            Clean();
            if (lightTo >= 0f && Bedroom != null && Bedroom.RoomLight != null)
            {
                Bedroom.RoomLight.intensity = Mathf.MoveTowards(Bedroom.RoomLight.intensity, lightTo, lightTo * Time.deltaTime / CastleSettings.I.lightSeconds);
                if (Bedroom.RoomLight.intensity >= lightTo) lightTo = -1f;
            }
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.5f;
            WatchPiece();
            WatchSecret();
            ClearSecret();
        }

        private Vector3? Head()
        {
            if (rig == null) rig = FindAnyObjectByType<XROrigin>();
            return rig != null && rig.Camera != null ? rig.Camera.transform.position : null;
        }

        // Storage's door is shut behind the player: they are in the hallway, and nothing of Storage makes anything any more. A bug
        // that got through with them goes in a puff: the hallway is a rest.
        private void Behind()
        {
            shut = true;
            SealedAt = Time.time;
            QuietManagers();
            Door.Dim();
            if (Storage.RoomLight != null) Storage.RoomLight.enabled = false;
            foreach (var agent in FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
            {
                var bug = agent.GetComponentInParent<EnemyHitDamage>();
                if (bug == null || !Hall.Holds(bug.transform.position)) continue;
                StorySeed.GreenPoof(agent.transform.position + Vector3.up * 0.2f, CastleSettings.I.puff);
                bug.gameObject.SetActive(false);
                behind.Add(bug.gameObject);
            }
        }

        /// <summary>The player nears the next room: the old one is out, and the castle has moved.</summary>
        public bool HandedOver { get; private set; }
        /// <summary>When that was.</summary>
        public float HandedAt { get; private set; } = -1f;

        // In the hallway, in one frame: what is on this side of the shut door comes along, what is on the other is put away. Both
        // its doors are shut then and it has no window.
        private void HandOver()
        {
            if (Active != RoomPlan.Storage || Door == null || Bedroom == null || HandedOver) return;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Active = RoomPlan.Bedroom;
            Generation++;
            Commits++;
            HandedAt = Time.time;
            if (RoomSets.Instance != null) RoomSets.Instance.Cleared();
            var by = -Bedroom.transform.position;
            var origin = FindAnyObjectByType<XROrigin>();
            var home = Game.Gates.GateExit.Global("CurrentlySpawnedStuffs");
            var mine = new HashSet<Transform> { Storage.transform, Bedroom.transform, Hall.transform, Door.transform, Entry.transform, WayOut.transform };
            if (stub != null) mine.Add(stub);
            // (The sky stays at the world's middle, where the next room will be: nobody sees it from in here.)
            var dome = Game.Gates.GateExit.Global("Skydome");
            var all = new List<Transform>();
            if (home != null) foreach (Transform t in home.transform) if (dome == null || t != dome.transform) all.Add(t);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root == home || root == gameObject || root == dome || (origin != null && root.transform == origin.transform.root) || (firstRoots != null && firstRoots.Contains(root))) continue;
                all.Add(root.transform);
            }
            foreach (var t in all)
                if (t != null && !mine.Contains(t) && IsBehind(t)) behind.Add(t.gameObject);
            // All of it is out at once, unseen behind the shut door: no late kill, sting or reward of the old room, and nothing
            // breaks there. (Left on, the Bedroom's own Fall Edge broke every shelf and box of Storage in the next frames: 600 new
            // things, a frame of 1.3 s.)
            foreach (var thing in behind) thing.SetActive(false);
            // What the hands hold stays put here: Carry Held Things takes it along with the rig, later in this frame.
            var held = new List<(Rigidbody body, Vector3 at, Quaternion turn)>();
            foreach (var body in Held(origin)) held.Add((body, body.position, body.rotation));
            foreach (var t in all) if (t != null) Shift(t, by);
            foreach (var (body, at, turn) in held)
            {
                body.transform.SetPositionAndRotation(at, turn);
                body.position = at;
                body.rotation = turn;
            }
            if (origin != null)
            {
                if (origin.TryGetComponent(out PlayerLaunch launch)) launch.Stop();
                origin.transform.position += by;
            }
            if (clouds != null) clouds.SetParent(Bedroom.transform, false);
            Door.Moved();
            Entry.Moved();
            WayOut.Moved();
            Storage.gameObject.SetActive(false);
            SetBase(Bedroom.gameObject);
            Physics.SyncTransforms();
            HandedOver = true;
            ShiftMs = watch.Elapsed.TotalMilliseconds;
            Debug.Log($"[Castle] In the hallway: Storage is out, {behind.Count} of its things go, {ShiftMs:0.0} ms.");
        }

        // The next room comes out behind its locked door, a piece a frame; then the game goes on in it and the door unlocks: the
        // light at the end of the hallway.
        private IEnumerator BringOut()
        {
            var watch = new System.Diagnostics.Stopwatch();
            void Did() { WakeMs = Math.Max(WakeMs, watch.Elapsed.TotalMilliseconds); watch.Restart(); }
            yield return null;
            watch.Restart();
            EdgesOffHall(Bedroom);
            Bedroom.Wake();
            Physics.SyncTransforms();
            Did();
            yield return null;
            watch.Restart();
            LightUp();
            RoomReady = true;
            ReadyAt = Time.time;
            Entered?.Invoke(Active);
            Entry.Unlock();
            Did();
            Debug.Log($"[Castle] The Bedroom is out and starts, {WakeMs:0.0} ms at most a frame.");
        }

        // The Bedroom's door is shut behind the player as well: the hallway goes, with what was left lying in it.
        private void Arrive()
        {
            if (Arrived || !RoomReady || Bedroom == null) return;
            Arrived = true;
            ArrivedAt = Time.time;
            Entry.Dim();
            var home = Game.Gates.GateExit.Global("CurrentlySpawnedStuffs");
            var left = new List<Transform>();
            if (home != null) foreach (Transform t in home.transform) left.Add(t);
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root != home && root != gameObject && (firstRoots == null || !firstRoots.Contains(root))) left.Add(root.transform);
            foreach (var t in left)
            {
                if (t == null || t.GetComponentInParent<XROrigin>() != null || !t.TryGetComponent(out Rigidbody body)) continue;
                if (!Hall.Holds(body.worldCenterOfMass) || Entry.transform.InverseTransformPoint(body.worldCenterOfMass).z > 0f) continue;
                bool held = false;
                foreach (var grab in t.GetComponentsInChildren<XRGrabInteractable>()) held |= grab.isSelected;
                if (held) continue;
                t.gameObject.SetActive(false);
                behind.Add(t.gameObject);
            }
            Hall.gameObject.SetActive(false);
            Door.gameObject.SetActive(false);
            Bedroom.EdgesBack();
            Physics.SyncTransforms();
            Debug.Log($"[Castle] The Bedroom's door is shut behind the player.");
        }

        /// <summary>The next room's waking's own work, the longest frame of it (milliseconds).</summary>
        public double WakeMs { get; private set; }

        private static HashSet<Rigidbody> Held(XROrigin origin)
        {
            var held = new HashSet<Rigidbody>();
            if (origin == null) return held;
            foreach (var hand in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor>())
                foreach (var thing in hand.interactablesSelected)
                    if (thing != null && thing.transform.TryGetComponent(out Rigidbody body) && !body.transform.IsChildOf(origin.transform)) held.Add(body);
            return held;
        }

        // On the other side of the door, and not in the player's hands.
        private bool IsBehind(Transform t, float deep = -2f)
        {
            if (t.GetComponent<RectTransform>() != null) return false;
            // (A huddle of jars has nothing on its own top object, only on its parts.)
            bool any = (t.parent != null && t.GetComponentInChildren<Collider>() != null) || t.GetComponent<Collider>() != null || t.GetComponent<Rigidbody>() != null || t.GetComponent<PlayMakerFSM>() != null || t.GetComponent<EnemyHitDamage>() != null || t.GetComponent<NavMeshAgent>() != null;
            if (!any) return false;
            foreach (var grab in t.GetComponentsInChildren<XRGrabInteractable>()) if (grab.isSelected) return false;
            // (A bug of the old room stays with it, also one that stood in the doorway or got through.)
            if (t.GetComponentInChildren<NavMeshAgent>(true) != null && t.GetComponentInChildren<EnemyHitDamage>(true) != null) return true;
            var at = t.TryGetComponent(out Rigidbody body) ? body.worldCenterOfMass : t.TryGetComponent(out Renderer look) ? look.bounds.center : t.position;
            var there = Storage.transform.InverseTransformPoint(at);
            if (Mathf.Abs(there.x) > 4.7f || Mathf.Abs(there.z) > 4.7f || there.y < deep || there.y > 5f) return false;
            return Door.transform.InverseTransformPoint(at).z < 0f;
        }

        private static ParticleSystem.Particle[] dust;

        private static void Shift(Transform t, Vector3 by)
        {
            t.position += by;
            if (t.TryGetComponent(out Rigidbody body)) body.position = t.position;
            foreach (var trail in t.GetComponentsInChildren<TrailRenderer>()) trail.Clear();
            foreach (var smoke in t.GetComponentsInChildren<ParticleSystem>())
            {
                if (smoke.main.simulationSpace != ParticleSystemSimulationSpace.World || smoke.particleCount == 0) continue;
                if (dust == null || dust.Length < smoke.particleCount) dust = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(smoke.particleCount)];
                int n = smoke.GetParticles(dust);
                for (int i = 0; i < n; i++) dust[i].position += by;
                smoke.SetParticles(dust, n);
            }
        }

        // Nothing of Storage makes anything any more.
        private void QuietManagers()
        {
            var manager = stages.transform.parent != null ? stages.transform.parent.Find("-EnemyManager 0") : null;
            if (manager != null) manager.gameObject.SetActive(false);
            foreach (Transform t in stages.transform)
                if (t.name.StartsWith("--MiniBedroom") || t.name == "--Bedroom--MagicTable--" || t.name == "Chaos Darkness") t.gameObject.SetActive(false);
        }

        private static void SetBase(GameObject room)
        {
            var global = FsmVariables.GlobalVariables.FindFsmGameObject("Bedroom_Base");
            if (global != null) global.Value = room;
        }

        private void LightUp()
        {
            var light = Bedroom.RoomLight;
            if (light == null) return;
            lightTo = light.intensity;
            light.intensity *= CastleSettings.I.sleepLight;
            light.gameObject.SetActive(true);
        }

        private int sweeps;

        // The room behind goes a few things at a time.
        private void Clean()
        {
            for (int n = 0; n < CastleSettings.I.cleanPerFrame && behind.Count > 0; n++)
            {
                var thing = behind[^1];
                behind.RemoveAt(behind.Count - 1);
                if (thing != null) Destroy(thing);
            }
            // What the old room's things still dropped as they went (a chair's weapon) goes too, looked for twice.
            if (!HandedOver || Storage == null || Door == null || sweeps >= 2 || behind.Count > 0 || Time.time < HandedAt + (sweeps == 0 ? 0.5f : 3f)) return;
            sweeps++;
            var home = Game.Gates.GateExit.Global("CurrentlySpawnedStuffs");
            if (home == null) return;
            foreach (Transform t in home.transform)
                if (IsBehind(t, -200f)) { t.gameObject.SetActive(false); behind.Add(t.gameObject); }
        }

        // ------------------------------------------------------------------------------------------------ the end

        /// <summary>The player walked out: the walls fold as on the old road, and the old road goes on from here.</summary>
        public void HandBack()
        {
            if (Bedroom != null && Bedroom.Kit != null) Bedroom.Kit.Play("Big", false, 3f);
            foreach (var t in new[] { Storage != null ? Storage.transform : null, Hall != null ? Hall.transform : null, Door != null ? Door.transform : null, Entry != null ? Entry.transform : null, WayOut != null ? WayOut.transform : null })
                if (t != null) t.gameObject.SetActive(false);
            CastleShell.OpenLanding(stub);
        }

        /// <summary>The castle goes, and what it had switched off comes back.</summary>
        public void TakeDown()
        {
            foreach (var go in switchedOff) if (go != null) go.SetActive(true);
            foreach (var thing in behind) if (thing != null) Destroy(thing);
            foreach (var t in new[] { Storage != null ? Storage.transform : null, Hall != null ? Hall.transform : null, Door != null ? Door.transform : null, Entry != null ? Entry.transform : null, WayOut != null ? WayOut.transform : null, stub })
                if (t != null) Destroy(t.gameObject);
            enabled = false;
            Destroy(gameObject);
        }
    }
}
