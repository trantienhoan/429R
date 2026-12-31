using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Adventure;
using Game.Combat;
using Game.Rooms;
using Game.Story;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;
using TrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;

namespace Game.Castle.EditorTools
{
    /// <summary>
    /// The Connected Castle's own checks (Tools > 429 Game > Connected Castle > Tests): each one presses Play by itself, on a
    /// throwaway save (_claude_test) with Steam off, plays its part with made-up hands, writes what it measured to
    /// Exports/Tests/Castle, stops Play and deletes that save. The owner's saves and achievements are never touched.
    /// An Editor check with no headset: it says nothing about comfort or frame times on a device.
    /// </summary>
    [InitializeOnLoad]
    public static class CastleTests
    {
        private const string Profile = "_claude_test", Key = "429.CastleTest", KeepKey = "429.CastleTest.Keep", GoOnKey = "429.CastleTest.GoOn";
        private const string Root = "Tools/429 Game/Connected Castle/Tests/";
        private const string Folder = "Exports/Tests/Castle";
        private const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;

        public static string Now { get; private set; } = "";
        private static readonly StringBuilder log = new();
        private static readonly List<string> errors = new();
        private static int passed, failed;
        private static MonoBehaviour host;
        private static XROrigin origin;
        private static CharacterController body;
        private static NearFarInteractor[] hands;
        private static float startedAt;
        private static bool recorded;

        static CastleTests() => EditorApplication.playModeStateChanged += OnPlayMode;

        [MenuItem(Root + "1 Door, Carrying And Clean-Up", priority = 60)] private static void MenuDoor() => Go("door");
        [MenuItem(Root + "2 Hats", priority = 61)] private static void MenuHats() => Go("hats");
        [MenuItem(Root + "3 Hats With The Table Smashed", priority = 62)] private static void MenuSmashed() => Go("smashed");
        [MenuItem(Root + "4 Secret And Way Out", priority = 63)] private static void MenuSecret() => Go("secret");
        [MenuItem(Root + "5 Quit And Go On (Three Plays)", priority = 64)] private static void MenuSave() => Go("save");
        [MenuItem(Root + "6 Game Over And Again", priority = 65)] private static void MenuDeath() => Go("death");
        [MenuItem(Root + "7 What Can Go Wrong", priority = 66)] private static void MenuExtra() => Go("extra");
        [MenuItem(Root + "8 A Castle Save With The Switch Off (Two Plays)", priority = 67)] private static void MenuOff() => Go("save", false, "saveoff");

        /// <summary>Presses Play and runs one. Keep: the save of the last one is gone on with. Then: this one after it.</summary>
        public static string Go(string test, bool keep = false, string then = "")
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "not now";
            if (test == "save" && !keep && then == "") then = "save2";
            if (test == "save2" && then == "") then = "save3";
            SessionState.SetString(Key, test);
            SessionState.SetBool(KeepKey, keep);
            SessionState.SetString(GoOnKey, then);
            string file = FileOf(test);
            if (File.Exists(file)) File.Delete(file);
            EditorApplication.isPlaying = true;
            return "started " + test;
        }

        // The castle is on for a test, whatever the switch says (and off for the one about that). Before the game lays its flow out.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Early()
        {
            string test = SessionState.GetString(Key, "");
            if (test != "") CastleSettings.ThisPlay = test != "saveoff";
        }

        private static string FileOf(string test) => Path.Combine(Folder, test + ".md");

        private static void OnPlayMode(PlayModeStateChange change)
        {
            string test = SessionState.GetString(Key, "");
            if (test == "") return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                Application.runInBackground = true;
                // (Unity crashed in its own Profiler in the middle of a test on 31 December: no recording but where a test asks for it.)
                recorded = UnityEditorInternal.ProfilerDriver.enabled;
                UnityEditorInternal.ProfilerDriver.enabled = false;
                UnityEngine.Profiling.Profiler.enabled = false;
                typeof(Game.Steam.SteamBootstrap).GetProperty("Initialized")?.SetValue(null, false);
                Game.Saving.SaveManager.Profile = Profile;
                if (!SaveFolder().Contains(Profile)) { Debug.LogError("[Castle test] Wrong save folder."); EditorApplication.isPlaying = false; return; }
                if (!SessionState.GetBool(KeepKey, false)) DeleteSave();
                log.Clear();
                errors.Clear();
                passed = failed = 0;
                Application.logMessageReceived += OnLog;
                bootedAt = -1f;
                EditorApplication.update += Boot;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                Application.logMessageReceived -= OnLog;
                EditorApplication.update -= Boot;
                UnityEditorInternal.ProfilerDriver.enabled = recorded;
                SessionState.SetString(Key, "");
                string then = SessionState.GetString(GoOnKey, "");
                if (then != "") { double at = EditorApplication.timeSinceStartup + 2; EditorApplication.CallbackFunction next = null; next = () => { if (EditorApplication.timeSinceStartup < at) return; EditorApplication.update -= next; Go(then, true); }; EditorApplication.update += next; }
                else
                {
                    // (The game writes its slot a moment after Play stops.)
                    double at = EditorApplication.timeSinceStartup + 5;
                    EditorApplication.CallbackFunction clean = null;
                    clean = () => { if (EditorApplication.timeSinceStartup < at) return; EditorApplication.update -= clean; if (!EditorApplication.isPlaying) DeleteSave(); };
                    EditorApplication.update += clean;
                }
            }
        }

        private static string SaveFolder() => Path.Combine(Application.persistentDataPath, "Saves", Profile);

        private static void DeleteSave()
        {
            string folder = SaveFolder();
            if (folder.EndsWith(Profile) && Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert && !message.StartsWith("[Pipeline") && !message.Contains("operation timed out")) errors.Add(message.Split('\n')[0] + (type == LogType.Exception ? " < " + string.Join(" < ", (stack ?? "").Split('\n').Take(3)) : ""));
        }

        // Past the opening, the warning and the save menu, into the game's slot 3 of the throwaway save.
        private static float bootedAt;

        private static void Boot()
        {
            if (!EditorApplication.isPlaying) return;
            if (bootedAt >= 0f)
            {
                if (!Game.Saving.Checkpoints.HasResumed || Time.realtimeSinceStartup - bootedAt < 1.5f) return;
                EditorApplication.update -= Boot;
                Begin(SessionState.GetString(Key, ""));
                return;
            }
            var cut = Object.FindAnyObjectByType<Game.Menus.OpeningCutscene>();
            var skipping = typeof(Game.Menus.OpeningCutscene).GetField("skipping", Any);
            if (cut != null && !(bool)skipping.GetValue(cut))
            {
                skipping.SetValue(cut, true);
                cut.StopAllCoroutines();
                cut.StartCoroutine((IEnumerator)typeof(Game.Menus.OpeningCutscene).GetMethod("SkipOut", Any).Invoke(cut, null));
            }
            foreach (var warning in Object.FindObjectsByType<Game.Menus.HealthWarning>(FindObjectsSortMode.None))
            {
                if (!warning.enabled) continue;
                typeof(Game.Menus.HealthWarning).GetField("shownAt", Any)?.SetValue(warning, -100f);
                typeof(Game.Menus.HealthWarning).GetField("closing", Any)?.SetValue(warning, true);
            }
            var menu = Object.FindAnyObjectByType<Game.Menus.SaveSlotMenu>(FindObjectsInactive.Include);
            if (menu == null || typeof(Game.Menus.SaveSlotMenu).GetField("step", Any).GetValue(menu).ToString() != "Open") return;
            if (Game.Saving.SaveManager.Profile != Profile) { EditorApplication.isPlaying = false; return; }
            menu.StartSlot(2);
            bootedAt = Time.realtimeSinceStartup;
        }

        private static void Begin(string test)
        {
            Directory.CreateDirectory(Folder);
            var pc = Game.Locomotion.PcControls.Active;
            if (pc != null) pc.enabled = false;
            origin = Object.FindAnyObjectByType<XROrigin>();
            body = origin.GetComponentInChildren<CharacterController>();
            hands = origin.GetComponentsInChildren<NearFarInteractor>(true);
            foreach (var driver in origin.GetComponentsInChildren<TrackedPoseDriver>(true)) driver.enabled = false;
            foreach (var fist in Object.FindObjectsByType<Fist>(FindObjectsInactive.Include, FindObjectsSortMode.None)) fist.enabled = false;
            host = AdventureFlow.Instance;
            startedAt = Time.realtimeSinceStartup;
            log.AppendLine($"# Castle test: {test}\n\n{DateTime.Now:yyyy-MM-dd HH:mm}, Unity Editor, no headset, theme {Game.Themes.ThemeState.Current}, castle {(CastleSettings.On ? "on" : "off")}.\n");
            log.AppendLine("| | What | Measured |\n|---|---|---|");
            host.StartCoroutine(Guard(test, test switch
            {
                "door" => Door(),
                "hats" => Hats(false),
                "smashed" => Hats(true),
                "secret" => Secret(),
                "save" => Save(),
                "save2" => Save2(),
                "save3" => Save3(),
                "saveoff" => SaveOff(),
                "death" => Death(),
                "look" => Look(),
                "extra" => Extra(),
                "cross" => Cross(),
                "out" => Out(),
                _ => Nothing(),
            }));
        }

        private static IEnumerator Nothing() { Check(false, "no such test", ""); yield break; }

        // Steps the test (and the steps in it) itself, so one that breaks says so and still ends.
        private static IEnumerator Guard(string test, IEnumerator steps)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(steps);
            HutongGames.PlayMaker.FsmFloat health = null;
            foreach (var fsm in Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (fsm.FsmName == "PlayerHealth") health = fsm.FsmVariables.FindFsmFloat("PlayerHealth");
            Check(health != null, "the test player can't die", health != null ? "health kept at 1000" : "no PlayerHealth found");
            while (stack.Count > 0)
            {
                if (health != null && health.Value < 700f && test != "death") health.Value = 1000f;
                bool more;
                try { more = stack.Peek().MoveNext(); }
                catch (Exception e) { Check(false, "the test broke", e.GetType().Name + ": " + e.Message + " " + (e.StackTrace ?? "").Split('\n')[0].Trim()); break; }
                if (!more) { stack.Pop(); continue; }
                if (stack.Peek().Current is IEnumerator inner) { stack.Push(inner); continue; }
                if (Time.realtimeSinceStartup - startedAt > 170f) { Check(false, "out of time", "170 s, in " + Game.GameStages.ActiveState()); break; }
                yield return stack.Peek().Current;
            }
            var real = errors.GroupBy(e => e).Select(g => $"{g.Count()}x {g.Key}").ToList();
            Check(real.Count == 0, "no errors in the console", real.Count == 0 ? "0" : string.Join("; ", real.Take(5)));
            log.AppendLine($"\n{passed} passed, {failed} failed, {Time.realtimeSinceStartup - startedAt:0} s.");
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FileOf(test), log.ToString());
            Now = $"{test}: {passed} passed, {failed} failed";
            Debug.Log("[Castle test] " + Now);
            EditorApplication.isPlaying = false;
        }

        private static void Check(bool ok, string what, string measured)
        {
            if (ok) passed++; else failed++;
            log.AppendLine($"| {(ok ? "pass" : "**FAIL**")} | {what} | {measured} |");
            Now = what;
            File.WriteAllText(Path.Combine(Folder, "now.txt"), log.ToString());
        }

        private static void Note(string what, string measured) => log.AppendLine($"| | {what} | {measured} |");

        // ------------------------------------------------------------------------------------------------ the made-up player

        private static Vector3 Head => origin.Camera.transform.position;
        private static CastleRun Run => CastleRun.I;
        private static string State => Game.GameStages.ActiveState();

        private static IEnumerator Until(Func<bool> so, float most)
        {
            float end = Time.realtimeSinceStartup + most;
            while (!so() && Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator For(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        private static void Put(Vector3 at)
        {
            bool was = body != null && body.enabled;
            if (was) body.enabled = false;
            origin.transform.position += new Vector3(at.x - Head.x, 0f, at.z - Head.z);
            Physics.SyncTransforms();
            if (was) body.enabled = true;
        }

        private static void Face(Vector3 way)
        {
            var now = Vector3.ProjectOnPlane(origin.Camera.transform.forward, Vector3.up);
            origin.RotateAroundCameraUsingOriginUp(Vector3.SignedAngle(now, Vector3.ProjectOnPlane(way, Vector3.up), Vector3.up));
            Physics.SyncTransforms();
        }

        // Frames the game had the player's body switched off while it should walk.
        private static int offFor;

        // Walks with the game's own body, so walls and things stop it.
        private static IEnumerator Walk(Vector3 to, float most, float speed = 1.6f) => Walk(() => to, most, speed);

        // (To a place that moves along with the castle.)
        private static IEnumerator Walk(Func<Vector3> to, float most, float speed = 1.6f)
        {
            float end = Time.realtimeSinceStartup + most;
            while (Time.realtimeSinceStartup < end)
            {
                var way = to() - Head;
                way.y = 0f;
                if (way.magnitude < 0.04f) yield break;
                float y = origin.transform.position.y;
                if (!body.enabled || !body.gameObject.activeInHierarchy) { offFor++; yield return null; continue; }
                body.Move(Vector3.ClampMagnitude(way, speed * Time.deltaTime));
                var p = origin.transform.position;
                if (Mathf.Abs(p.y - y) > 0.001f) { body.enabled = false; origin.transform.position = new Vector3(p.x, y, p.z); body.enabled = true; }
                yield return null;
            }
        }

        // The first solid thing on a line that isn't the player's own.
        private static Collider Hits(Vector3 from, Vector3 to)
        {
            foreach (var hit in Physics.RaycastAll(from, (to - from).normalized, 5f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (!hit.collider.transform.IsChildOf(origin.transform) && !(hit.rigidbody != null && CastleDoor.IsHeld(hit.rigidbody))) return hit.collider;
            return null;
        }

        // What the player's body would walk into on its way there.
        private static string InTheWay(Vector3 to)
        {
            var middle = body.transform.TransformPoint(body.center);
            var up = Vector3.up * Mathf.Max(0f, body.height * 0.5f - body.radius);
            var way = Vector3.ProjectOnPlane(to - middle, Vector3.up);
            var names = Physics.CapsuleCastAll(middle - up, middle + up, body.radius, way.normalized, way.magnitude, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !h.collider.transform.IsChildOf(origin.transform)).OrderBy(h => h.distance)
                .Select(h => $"{h.collider.name} ({LayerMask.LayerToName(h.collider.gameObject.layer)}{(h.rigidbody != null ? h.rigidbody.isKinematic ? ", kinematic" : ", loose" : "")}, {h.distance:0.00} m, y {h.collider.bounds.min.y:0.00} to {h.collider.bounds.max.y:0.00})");
            return $"body radius {body.radius:0.00}, height {body.height:0.00}, foot {(middle - Vector3.up * body.height * 0.5f).y:0.00}, on {body.enabled}, {way.magnitude:0.00} m to go: " + string.Join("; ", names.Take(5));
        }

        private static float Past(CastleDoor door) => door.transform.InverseTransformPoint(Head).z;
        private static Vector3 At(CastleDoor door, float past, float side = 0f) => door.transform.TransformPoint(new Vector3(side, 0f, past));

        private static Transform HandOf(int i) => hands[i].GetComponentInParent<TrackedPoseDriver>(true) is { } driver ? driver.transform : hands[i].transform.parent;

        // A hand's place: right, up from the floor, forward of the head.
        private static void Hand(int i, Vector3 at)
        {
            var head = origin.Camera.transform;
            var turn = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            var p = head.position + turn * new Vector3(at.x, 0f, at.z);
            HandOf(i).SetPositionAndRotation(new Vector3(p.x, origin.transform.position.y + at.y, p.z), turn);
        }

        private static XRGrabInteractable Make(string prefab, Vector3 at)
        {
            var made = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapon/" + prefab + ".prefab"), at, Quaternion.identity);
            return made.GetComponentInChildren<XRGrabInteractable>();
        }

        private static void Grab(int i, XRGrabInteractable thing)
        {
            var hand = hands[i];
            hand.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            hand.selectInput.QueueManualState(true, 1f, true, false);
            hand.interactionManager.SelectEnter((IXRSelectInteractor)hand, (IXRSelectInteractable)thing);
        }

        private static void LetGo(int i)
        {
            var hand = hands[i];
            hand.selectInput.QueueManualState(false, 0f, false, true);
            foreach (var held in hand.interactablesSelected.ToList()) hand.interactionManager.SelectExit((IXRSelectInteractor)hand, held);
        }

        private static bool Holds(int i, XRGrabInteractable thing) => thing != null && hands[i].interactablesSelected.Contains(thing);

        private static Vector3 Seen(Transform t) => origin.Camera.transform.InverseTransformPoint(t.position);

        // ------------------------------------------------------------------------------------------------ the game's steps

        private static IEnumerator ToStorage()
        {
            float at = Time.time;
            Game.GameStages.Fsm().Fsm.SetState("Clean Stage 1");
            yield return Until(() => State == "MiniBR_MagicTable", 25f);
            Check(State == "MiniBR_MagicTable" && Run != null && Run.Active == RoomPlan.Storage, "the castle stands and Storage is awake", $"{State}, road {CastleRun.Road}, {Time.time - at:0.0} s from the rooftop");
            if (Run == null) yield break;
            Check(Run.Storage.Problems.Count + Run.Bedroom.Problems.Count == 0, "both rooms fit together", $"{Run.Storage.Problems.Count + Run.Bedroom.Problems.Count} problems");
            yield return For(0.3f);
            KnowsRoom("Storage");
            Check(CastleFlow.Instance.Problems.Count == 0, "the castle is laid over the game's flow", $"{CastleFlow.Instance.Done.Count} changes, {CastleFlow.Instance.Problems.Count} problems");
            yield return For(0.5f);
        }

        // Straight to a room's fight: its opening is taken as won.
        private static IEnumerator ToFight(string room)
        {
            string fight = room == RoomPlan.Storage ? "Mini Enemy" : "Enemy1 - Wait";
            string flag = room == RoomPlan.Storage ? "Pumpkin_1" : "Pumpkin_2";
            string stop = room == RoomPlan.Storage ? "MiniBR_MagicTable" : "BR_Magic_Table";
            if (State == stop)
            {
                yield return Until(() => HatOffer.Current != null || room == RoomPlan.Storage, 8f);
                Game.GameStages.Fsm().SendEvent("check");
            }
            yield return Until(() => State != stop && !State.Contains("Smoke"), 5f);
            yield return For(3f);
            Game.GameStages.SetBool(flag, true, host);
            yield return Until(() => State == fight, 15f);
        }

        // The room's reward as its last bug leaves it: the chest, opened, and the piece in it.
        private static StorySeed piece;

        private static IEnumerator Reward(string room)
        {
            var manager = Game.GameStages.Fsm().transform.parent.Find(room == RoomPlan.Storage ? "-EnemyManager 0" : "-EnemyManager 1").gameObject;
            GameObject chest = null;
            foreach (var makes in CastleShell.Makes(manager.transform)) if (makes.name.StartsWith("Treasure_Chest_and_Seed")) chest = makes;
            manager.SetActive(false);
            piece = null;
            var made = Object.Instantiate(chest, new Vector3(0f, 1f, 0f), Quaternion.identity, Game.Gates.GateExit.Global("CurrentlySpawnedStuffs").transform);
            yield return For(1f);
            float end = Time.time + 12f;
            while (piece == null && Time.time < end)
            {
                foreach (var fsm in Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                    if (fsm.FsmName == "Chest_Control" && fsm.ActiveStateName == "Play_Smoke_n_Wait") fsm.SendEvent("FINISHED");
                foreach (var seed in Object.FindObjectsByType<StorySeed>(FindObjectsSortMode.None))
                    if (seed.name.StartsWith(room == RoomPlan.Storage ? "Seed_Shield" : "Seed_Head")) piece = seed;
                yield return null;
            }
            yield return For(1.2f);
        }

        private static IEnumerator TakePiece()
        {
            for (int tries = 0; tries < 6 && piece != null && State is "Mini Enemy" or "Enemy1 - Wait"; tries++)
            {
                var at = piece.transform.position;
                Put(at + new Vector3(0.9f, 0f, 0f));
                yield return Walk(at, 1.5f);
                yield return Walk(at + new Vector3(-0.7f, 0f, 0f), 1f);
                yield return For(0.2f);
            }
        }

        // From Storage's shut door down the hallway, as a player walks, and into the Bedroom till its door has sealed.
        private static IEnumerator ToNextRoom()
        {
            yield return Until(() => Run.Door.Now == CastleDoor.State.Sealed, 5f);
            Face(Run.Door.transform.forward);
            yield return Walk(() => At(Run.Entry, -1.4f), 9f, 2f);
            yield return Until(() => Run.Entry.Now == CastleDoor.State.Open, 4f);
            yield return Walk(() => At(Run.Entry, 1.1f), 4f, 2f);
            yield return Until(() => Run.Arrived, 5f);
        }

        // The frames on both sides of a castle door that stand there now, and how wide the way through them is.
        private static (int sides, float wide) Frames(CastleDoor door)
        {
            int sides = 0;
            float wide = 9f;
            foreach (float side in new[] { -1f, 1f })
                foreach (var look in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (look.name != "Castle_Frame" || !look.enabled) continue;
                    var at = door.transform.InverseTransformPoint(look.bounds.center);
                    if (at.z * side < 0.2f || at.z * side > 0.7f || Mathf.Abs(at.x) > 0.1f || at.y < 0f || at.y > 3f) continue;
                    sides++;
                    foreach (var p in look.GetComponent<MeshFilter>().sharedMesh.vertices)
                    {
                        var q = door.transform.InverseTransformPoint(look.transform.TransformPoint(p));
                        if (q.y < 1f) wide = Mathf.Min(wide, Mathf.Abs(q.x) * 2f);
                    }
                    break;
                }
            return (sides, wide);
        }

        // The room's light through a fight: red while its bugs come and its song plays, and as it was once that's over.
        private static Color calm;
        private static CastleShell Room => Run.Active == RoomPlan.Storage ? Run.Storage : Run.Bedroom;
        private static GameObject Manager(string room) => Game.GameStages.Fsm().transform.parent.Find(room == RoomPlan.Storage ? "-EnemyManager 0" : "-EnemyManager 1").gameObject;

        private static void CalmLight(string picture, Vector3 at, float yaw)
        {
            var battle = Run.GetComponent<CastleBattleLight>();
            calm = Room.RoomLight.color;
            Check(!battle.Fighting && battle.Red == 0f && calm.g > 0.5f, "no fight: the room's light is its own", $"{ColorUtility.ToHtmlStringRGB(calm)}, red {battle.Red:0.0}");
            Shoot(picture, at, yaw, 6f, 85f);
        }

        private static IEnumerator RedLight(string picture, Vector3 at, float yaw)
        {
            var battle = Run.GetComponent<CastleBattleLight>();
            float from = Time.time;
            yield return Until(() => battle.Red >= 1f, 4f);
            var speaker = Manager(Run.Active).GetComponentsInChildren<Game.Audio.PlaylistPlayer>().Select(p => typeof(Game.Audio.PlaylistPlayer).GetField("speaker", Any).GetValue(p) as AudioSource);
            var song = speaker.FirstOrDefault(a => a != null && a.isPlaying);
            var now = Room.RoomLight.color;
            var other = Manager(Run.Active).GetComponentsInChildren<Light>().Select(l => l.color).ToList();
            Check(battle.Fighting && battle.Red >= 1f && now.r > 0.5f && now.g < 0.2f && now.b < 0.2f && other.All(c => c.g < 0.2f) && song != null, "the bugs come and the fight song plays: the light is red", $"{ColorUtility.ToHtmlStringRGB(now)} after {Time.time - from:0.0} s, song {(song != null ? song.clip.name : "none")}, {other.Count} light of the fight red too");
            // How it breathes: turns from darker to brighter, over 6 s.
            float till = Time.time + 6f, was = now.r, least = 1f, most = 0f;
            int turns = 0;
            bool up = false, first = true;
            bool shot = false;
            while (Time.time < till)
            {
                float r = Room.RoomLight.color.r;
                (least, most) = (Mathf.Min(least, r), Mathf.Max(most, r));
                if (Mathf.Abs(r - was) > 0.002f) { bool rises = r > was; if (!first && rises && !up) turns++; up = rises; first = false; }
                was = r;
                if (!shot && r > 0.95f) { shot = true; Shoot(picture, at, yaw, 6f, 85f); }
                yield return null;
            }
            Check(turns <= 4, "it breathes slowly: far below 3 flashes a second", $"{turns / 6f:0.0} a second, between {least:0.00} and {most:0.00} of its red");
        }

        private static IEnumerator LightBack()
        {
            var battle = Run.GetComponent<CastleBattleLight>();
            yield return Until(() => battle.Red <= 0f, 3f);
            Check(battle.Red == 0f && !battle.Fighting && Room.RoomLight.color == calm, "the fight won: the room's own light is back", $"{ColorUtility.ToHtmlStringRGB(Room.RoomLight.color)}");
        }

        private static int LivingBugs() => Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None).Count(a => a.GetComponentInParent<EnemyHitDamage>() != null);

        // ------------------------------------------------------------------------------------------------ 1 the door

        // The crossing alone, frame by frame: what the game does with the player on the way.
        private static IEnumerator Cross()
        {
            yield return ToStorage();
            if (Run == null) yield break;
            var door = Run.Door;
            yield return ToFight(RoomPlan.Storage);
            yield return Reward(RoomPlan.Storage);
            yield return TakePiece();
            yield return Until(() => State == CastleFlow.StorageDoor, 3f);
            Put(At(door, -1.6f));
            Face(door.transform.forward);
            yield return Until(() => door.Now == CastleDoor.State.Open, 3f);
            float began = Time.time;
            var trace = new List<string>();
            var walk = Walk(() => At(Run.Entry, -1.2f), 12f, 2f);
            float was = Past(door), next = 0f;
            while (Time.time < began + 12f && Run.Generation == 0)
            {
                walk.MoveNext();
                float now = Past(door);
                if (Mathf.Abs(now - was) > 0.25f || Time.time >= next)
                {
                    next = Time.time + 0.15f;
                    var edge = Game.Locomotion.FallEdge.At(new Vector3(Head.x, origin.transform.position.y, Head.z));
                    trace.Add($"{Time.time - began:0.00}s {now:0.00} m{(Mathf.Abs(now - was) > 0.25f ? " JUMP" : "")} y {origin.transform.position.y:0.00} body {body.enabled} edge {(edge != null ? edge.name + " of " + edge.transform.root.name + "/" + edge.transform.parent.name : "-")} door {door.Now} {door.Share:0.0}");
                }
                was = now;
                yield return null;
            }
            foreach (var line in trace) Note("", line);
            // What the frames round the hand-over cost, and on what.
            var had = new HashSet<Transform>(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            int memory = UnityEngine.Profiling.Profiler.maxUsedMemory;
            UnityEngine.Profiling.Profiler.maxUsedMemory = 512 * 1024 * 1024;
            UnityEditorInternal.ProfilerDriver.ClearAllFrames();
            UnityEngine.Profiling.Profiler.enabled = true;
            for (int i = 0; i < 25; i++)
            {
                if (i is 1 or 2 or 3 or 5 or 24)
                {
                    var fresh = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => !had.Contains(t)).ToList();
                    foreach (var t in fresh) had.Add(t);
                    Note($"made by frame {i}", string.Join(", ", fresh.Where(t => t.parent == null || !fresh.Contains(t.parent)).GroupBy(t => t.name + (t.gameObject.activeInHierarchy ? "" : " (off)") + " in " + (t.parent != null ? t.parent.name : "-")).OrderByDescending(g => g.Count()).Take(40).Select(g => $"{g.Count()}x {g.Key}")));
                }
                yield return null;
            }
            UnityEngine.Profiling.Profiler.enabled = false;
            UnityEngine.Profiling.Profiler.maxUsedMemory = memory;
            yield return null;
            Note("not counted: the frame the castle moved", $"hand-over {Run.ShiftMs:0.0} ms");
            Costs();
        }

        // The castle's save with the switch off since: that run keeps its road, and the next one takes the old road.
        private static IEnumerator SaveOff()
        {
            Check(!CastleSettings.On, "the switch is off", $"On {CastleSettings.On}");
            yield return Save2();
            Game.GameStages.Fsm().SendEvent("GameOver");
            yield return Until(() => Run == null, 6f);
            yield return Until(() => State is "Walk Tuttorial" or "Move to Fairy", 40f);
            Check(Run == null, "a game over: the castle is gone", State);
            yield return For(1f);
            Game.GameStages.Fsm().Fsm.SetState("Clean Stage 1");
            yield return Until(() => State == "MiniBR_MagicTable", 25f);
            Check(Run == null && CastleRun.Road == CastleRun.OldRoad && State == "MiniBR_MagicTable", "the next run takes the old road", $"{State}, road {CastleRun.Road}");
            yield return ToFight(RoomPlan.Storage);
            yield return Reward(RoomPlan.Storage);
            yield return For(1.2f);
            yield return TakePiece();
            yield return Until(() => State.StartsWith("Green Path") || State == "Clean Mini", 8f);
            Check(State.StartsWith("Green Path") || State == "Clean Mini", "and its piece opens the old green path", State);
        }

        // ------------------------------------------------------------------------------------------------ 7 what can go wrong

        private static IEnumerator Extra()
        {
            yield return ToStorage();
            if (Run == null) yield break;
            var door = Run.Door;
            // A blast and a punch at the locked door.
            Put(new Vector3(-3f, 0f, -3f));
            yield return For(0.3f);
            for (int i = 0; i < 2; i++)
            {
                Game.Weapons.Blast.Explode(At(door, -0.5f) + Vector3.up, 2f, 200f, 8f, null, Array.Empty<GameObject>(), null, 0f, "");
                yield return For(0.4f);
            }
            Check(door.Now == CastleDoor.State.Locked && Run.Unlocks == 0, "locked: two blasts of 200 half a metre before it", $"{door.Now}, unlocked {Run.Unlocks} times");
            // The piece is lost: gone, and thrown out of the room.
            yield return ToFight(RoomPlan.Storage);
            yield return Until(() => LivingBugs() >= 3, 12f);
            yield return Reward(RoomPlan.Storage);
            Check(piece != null, "Storage's piece is shown", piece != null ? piece.name : "none");
            if (piece != null) Object.Destroy(piece.gameObject);
            piece = null;
            float gone = Time.time;
            yield return Until(() => Run.Restored > 0, 10f);
            float back = Time.time - gone;
            float end = Time.time + 12f;
            while (piece == null && Time.time < end)
            {
                foreach (var fsm in Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                    if (fsm.FsmName == "Chest_Control" && fsm.ActiveStateName == "Play_Smoke_n_Wait") fsm.SendEvent("FINISHED");
                foreach (var seed in Object.FindObjectsByType<StorySeed>(FindObjectsSortMode.None)) if (seed.name.StartsWith("Seed_Shield")) piece = seed;
                yield return null;
            }
            Check(Run.Restored == 1 && piece != null && door.Now == CastleDoor.State.Locked, "the piece vanishes before it's taken: its chest is back, the door still locked", $"back after {back:0.0} s, {Run.Restored}x, {door.Now}");
            yield return For(1.2f);
            yield return TakePiece();
            yield return Until(() => State == CastleFlow.StorageDoor, 3f);
            yield return For(3.2f);
            Check(Run.Unlocks == 1 && Run.Paid == 1 && Run.PiecesTaken == 1 && Run.Restored == 1, "that one taken: unlocked and paid once, no third one", $"pieces {Run.PiecesTaken}, unlocked {Run.Unlocks}, paid {Run.Paid}, brought back {Run.Restored}x");
            // By teleport, over the threshold.
            Put(At(door, -1.4f));
            Face(door.transform.forward);
            yield return Until(() => door.Now == CastleDoor.State.Open, 3f);
            var way = Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationProvider>();
            var line = At(door, 1.3f) + Vector3.up * 0.4f;
            bool floor = Physics.Raycast(line, Vector3.down, out var lands, 1f, ~0, QueryTriggerInteraction.Ignore) && lands.collider.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.BaseTeleportationInteractable>() != null;
            Check(floor && way != null, "the hallway behind the open door can be teleported to", lands.collider != null ? lands.collider.name + " of " + lands.collider.transform.parent.name : "nothing");
            var deep = At(Run.Entry, 1.5f) + Vector3.up * 0.4f;
            bool far = Physics.Raycast(deep, Vector3.down, out var dark, 1f, ~0, QueryTriggerInteraction.Ignore) && dark.collider.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.BaseTeleportationInteractable>() != null;
            Check(!far && Run.Entry.Now == CastleDoor.State.Locked, "the Bedroom behind its locked door can't", $"{(dark.collider != null ? dark.collider.name : "nothing")}, {Run.Entry.Now}");
            void Teleport(Vector3 to) => way.QueueTeleportRequest(new UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportRequest { destinationPosition = to, destinationRotation = Quaternion.identity, matchOrientation = UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.MatchOrientation.None, requestTime = Time.time });
            var bugs = Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None).Where(a => a.GetComponentInParent<EnemyHitDamage>() != null).ToList();
            // (The bugs may all have died of the blasts by now: two more of its own.)
            var kind = CastleShell.Makes(Manager(RoomPlan.Storage).transform).FirstOrDefault(m => m.GetComponentInChildren<NavMeshAgent>(true) != null && m.GetComponentInChildren<EnemyHitDamage>(true) != null);
            for (int i = 0; i < 2 && kind != null && bugs.Count < 2; i++)
                bugs.Add(Object.Instantiate(kind, new Vector3(-2f + i, 0.1f, 1f), Quaternion.identity, Game.Gates.GateExit.Global("CurrentlySpawnedStuffs").transform).GetComponentInChildren<NavMeshAgent>());
            var bug = bugs.Count > 1 ? bugs[1].GetComponentInParent<EnemyHitDamage>() : null;
            // One bug of Storage is in the hallway already as the player comes through.
            var stray = bugs.Count > 0 ? bugs[0].GetComponentInParent<EnemyHitDamage>() : null;
            if (stray != null) { bugs[0].enabled = false; stray.transform.position = At(door, 4f); Physics.SyncTransforms(); }
            if (way == null) yield break;
            Teleport(At(door, 1.3f));
            yield return Until(() => door.Now == CastleDoor.State.Sealed, 6f);
            yield return For(0.6f);
            Check(door.Now == CastleDoor.State.Sealed && Run.Commits == 0 && !Run.HandedOver && Run.Active == RoomPlan.Storage && Run.Entry.Now == CastleDoor.State.Locked, "a teleport into the hallway: Storage's door shuts, nothing else yet", $"{door.Now}, hand-overs {Run.Commits}, {Run.Active}, the next door {Run.Entry.Now}, {Past(door):0.0} m in");
            Check(stray == null || !stray.gameObject.activeInHierarchy, "a bug that got into the hallway first is gone as the door shuts", stray == null ? "there was none" : stray.gameObject.activeInHierarchy ? "still there" : "gone in a puff");
            Teleport(At(Run.Entry, -1.5f));
            yield return Until(() => Run.RoomReady, 6f);
            Check(Run.RoomReady && Run.Commits == 1 && Run.Active == RoomPlan.Bedroom && !Run.Arrived, "a teleport to the hallway's end: Storage is out and the Bedroom starts, once", $"hand-overs {Run.Commits}, {Run.Active}, {Run.ReadyAt - Run.HandedAt:0.00} s of work");
            // A bug of Storage dies late.
            if (bug != null) Hit(bug.transform, 999f);
            yield return Until(() => Run.Entry.Now == CastleDoor.State.Open, 4f);
            Teleport(At(Run.Entry, 1.3f));
            yield return Until(() => Run.Arrived, 6f);
            Check(Run.Arrived && Run.Commits == 1 && Run.Entry.Now == CastleDoor.State.Sealed && !Run.Hall.gameObject.activeSelf, "a teleport through the next door: it shuts too, and the hallway is gone", $"{Run.Entry.Now}, head {Past(Run.Entry):0.0} m past it");
            yield return For(0.5f);
            Check(Run.Unlocks == 1 && Run.Paid == 1 && Run.PiecesTaken == 1 && State == "Pumpkin_5" && LivingBugs() == 0, "a bug of Storage hit after that: nothing comes of it", $"{(bug != null ? "it was there" : "it was gone already")}, paid {Run.Paid}, {State}, {LivingBugs()} bugs awake");
            yield return RunnerHead();
            // The pause menu's time stop in the middle of the hats.
            string offer = AdventureRun.ChoiceOf("hats.bedroom");
            Time.timeScale = 0f;
            for (float t = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < t;) yield return null;
            Time.timeScale = 1f;
            yield return Until(() => CastleHats.Current != null && CastleHats.Current.ReadyAfter > 0f, 8f);
            yield return For(0.8f);
            Check(CastleHats.Current != null && CastleHats.Current.OnOffer.Count() == 2 && AdventureRun.ChoiceOf("hats.bedroom") == offer && CastleHats.Picks == 0, "time stopped for 1 s while the table comes up: the same two hats", $"{CastleHats.Current?.OnOffer.Count()} hats, {offer}");
            // The hopping head: one, hit once so hard that it would die, and the room goes on once.
            var hat = CastleHats.Current.OnOffer.FirstOrDefault(h => h.name.Contains("Green")) ?? CastleHats.Current.OnOffer.First();
            string lifted = hat.name;
            hat.position += Vector3.up * 1.5f;
            Physics.SyncTransforms();
            float lift = Time.time;
            var slow = new List<string>();
            void Slow() { if (Time.unscaledDeltaTime > 0.08f) slow.Add($"{Time.unscaledDeltaTime * 1000f:0} ms at {Time.time - lift:0.0} s in {State}"); }
            yield return Until(() => { Slow(); return Object.FindObjectsByType<Game.PlayGround.RunAwayPumpkin>(FindObjectsSortMode.None).Length > 0; }, 15f);
            int most = 0;
            end = Time.time + 4f;
            while (Time.time < end) { Slow(); most = Mathf.Max(most, Object.FindObjectsByType<Game.PlayGround.RunAwayPumpkin>(FindObjectsSortMode.None).Length); yield return null; }
            Note("frames over 80 ms while the room is built", slow.Count == 0 ? "none" : string.Join(", ", slow));
            Check(most == 1, "one hopping head at a time in the Bedroom", $"{most} at most, {lifted} lifted, {AdventureRun.VariantOf(RoomPlan.Bedroom)}, {Encounter.Current?.GetType().Name ?? "no hunt"}");
            var runner = Object.FindObjectsByType<Game.PlayGround.RunAwayPumpkin>(FindObjectsSortMode.None).FirstOrDefault();
            if (runner == null) yield break;
            var was = runner.transform.position;
            var outside = new Vector3(-6.5f, 0.6f, 1f);
            if (runner.TryGetComponent(out Rigidbody headBody)) headBody.position = outside;
            runner.transform.position = outside;
            Physics.SyncTransforms();
            float left = Time.time;
            yield return For(0.3f);
            bool Inside() => runner == null || (Mathf.Abs(runner.transform.position.x) < 4.1f && Mathf.Abs(runner.transform.position.z) < 4.1f && runner.transform.position.y > -0.5f);
            yield return Until(() => Inside(), 15f);
            Check(Inside(), "the head 2.4 m behind the west wall comes back by itself", runner == null ? $"it broke, {State}" : $"in after {Time.time - left:0.0} s, at {runner.transform.position}");
            int began = 0, hits = 0;
            string before = State;
            float next = 0f;
            end = Time.time + 40f;
            while (Time.time < end && began == 0)
            {
                if (State != before) { before = State; if (before == "Enemy1 - Wait") began++; }
                if (Time.time > next && runner != null) { Hit(runner.transform, 9999f); hits++; next = Time.time + 4f; }
                yield return null;
            }
            for (float t = Time.time + 6f; Time.time < t;) { if (State != before) { before = State; if (before == "Enemy1 - Wait") began++; } yield return null; }
            Check(began == 1 && State == "Enemy1 - Wait", "hits of 9999 on the head: found and broken, and the fight begins once", $"{hits} hits, began {began}x, now {State}");
        }

        // The Bedroom's way out alone.
        private static IEnumerator Out()
        {
            yield return ToBedroom();
            if (Run == null) yield break;
            yield return ToFight(RoomPlan.Bedroom);
            yield return Reward(RoomPlan.Bedroom);
            yield return TakePiece();
            yield return Until(() => State == CastleFlow.BedroomDoor, 3f);
            yield return For(3f);
            yield return WalkOut();
        }

        private static IEnumerator WalkOut()
        {
            var way = Run.WayOut;
            Put(At(way, -1.6f));
            Face(way.transform.forward);
            yield return Until(() => way.Now == CastleDoor.State.Open, 3f);
            Shoot("way_out_open", At(way, -2.2f) + Vector3.up * 1.5f, way.transform.eulerAngles.y, 4f, 75f);
            yield return Walk(At(way, 1.3f), 4f);
            yield return Until(() => State != CastleFlow.BedroomDoor, 3f);
            bool on = State.StartsWith("Green Path - Bedroom") || State.StartsWith("Clean Enemy 1");
            Check(on, "out by the next door: the Adventure goes on from here", $"{State}, head {Past(way):0.0} m through, {way.Now}");
            if (!on) Note("in the way", InTheWay(At(way, 1.3f)));
            var floor = Hits(Head, Head + Vector3.down * 3f);
            Check(floor != null, "there is a floor under the player", floor != null ? floor.name : "none");
            yield return For(2f);
            Shoot("way_out_after", Head + Vector3.up * 0.6f, way.transform.eulerAngles.y, 0f, 80f);
            float till = Time.time + 20f;
            var seen = new List<string> { State };
            while (Time.time < till && State != "3 - LivingRoom" && !State.StartsWith("Bonus Round")) { if (seen[^1] != State) seen.Add(State); yield return null; }
            Note("the states after it (the player stands still)", string.Join(" > ", seen));
        }

        // The slow frames the profiler holds: the dearest calls of each by their own time.
        private static void Costs()
        {
            int first = UnityEditorInternal.ProfilerDriver.firstFrameIndex, last = UnityEditorInternal.ProfilerDriver.lastFrameIndex;
            for (int f = Mathf.Max(0, first); f <= last; f++)
            {
                using var view = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(f, 0, UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime, false);
                if (view == null || !view.valid || view.frameTimeMs < 150f) continue;
                var all = new List<(string path, float self, int calls)>();
                var stack = new Stack<(int id, string path)>();
                stack.Push((view.GetRootItemID(), ""));
                var kids = new List<int>();
                while (stack.Count > 0)
                {
                    var (id, path) = stack.Pop();
                    kids.Clear();
                    view.GetItemChildren(id, kids);
                    foreach (int k in kids)
                    {
                        string name = view.GetItemName(k);
                        all.Add((path + " > " + name, view.GetItemColumnDataAsFloat(k, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime), (int)view.GetItemColumnDataAsFloat(k, UnityEditor.Profiling.HierarchyFrameDataView.columnCalls)));
                        stack.Push((k, path + " > " + name));
                    }
                }
                foreach (var (path, self, calls) in all.OrderByDescending(a => a.self).Take(5))
                {
                    var parts = path.Split(" > ");
                    Note($"frame {f - first}, {view.frameTimeMs:0} ms", $"{self:0} ms, {calls} calls: {string.Join(" > ", parts.Skip(Mathf.Max(0, parts.Length - 5)))}");
                }
            }
        }

        private static IEnumerator Door()
        {
            yield return ToStorage();
            if (Run == null) yield break;
            var door = Run.Door;
            CalmLight("storage_calm", new Vector3(-3f, 1.6f, -3f), 45f);
            var framed = new[] { ("Storage's", Run.Door), ("the hallway's other", Run.Entry), ("the Bedroom's way out", Run.WayOut) }.Select(d => (d.Item1, Frames(d.Item2))).ToList();
            Check(framed.All(f => f.Item2.sides == 2 && Mathf.Abs(f.Item2.wide - (CastleSettings.I.wide - 0.06f)) < 0.03f), "every castle door has a frame on both sides", string.Join(", ", framed.Select(f => $"{f.Item1} {f.Item2.sides}, {f.Item2.wide:0.00} m wide inside")));
            // Locked.
            Put(At(door, -1.2f));
            Face(door.transform.forward);
            float furthest = -9f;
            float end = Time.time + 1.5f;
            while (Time.time < end) { body.Move(door.transform.forward * (2.5f * Time.deltaTime)); furthest = Mathf.Max(furthest, Past(door)); yield return null; }
            Check(furthest < 0f && door.Now == CastleDoor.State.Locked, "locked: walking into it 1.5 s", $"head stopped {-furthest:0.00} m before it");
            bool blocked = true;
            foreach (float x in new[] { -0.5f, 0f, 0.5f })
            {
                var from = At(door, -1.5f, x) + Vector3.up * 1.2f;
                var to = At(door, 1.2f, x);
                blocked &= Hits(from, to) is { } stops && stops.transform.IsChildOf(door.transform);
            }
            Check(blocked, "locked: teleport lines into the next room are stopped by the door", "3 of 3 lines");
            var bat = Make("Weapon_Baseball_Bat", At(door, -1.6f) + Vector3.up * 1.1f);
            var batBody = bat.GetComponent<Rigidbody>();
            yield return null;
            float mostPast = -9f;
            for (int i = 0; i < 3; i++)
            {
                batBody.position = At(door, -1.4f, 0.1f * i) + Vector3.up * 1.2f;
                bat.transform.position = batBody.position;
                batBody.linearVelocity = door.transform.forward * 12f;
                end = Time.time + 0.6f;
                while (Time.time < end) { mostPast = Mathf.Max(mostPast, door.transform.InverseTransformPoint(batBody.worldCenterOfMass).z); yield return null; }
            }
            Check(door.Now == CastleDoor.State.Locked && mostPast < 0f, "locked: a bat thrown at the seam 3 times at 12 m/s", $"still locked, it rang {door.Knocks} times, the bat got to {mostPast:0.00} m");

            // The piece.
            yield return ToFight(RoomPlan.Storage);
            Check(State == "Mini Enemy", "Storage's fight begins", State);
            yield return RedLight("storage_fight", new Vector3(-3f, 1.6f, -3f), 45f);
            yield return Until(() => LivingBugs() >= 3, 12f);
            int bugs = LivingBugs();
            yield return Reward(RoomPlan.Storage);
            yield return LightBack();
            Check(piece != null && door.Now == CastleDoor.State.Locked && !CastleRun.HasPiece(RoomPlan.Storage) && Run.Unlocks == 0, "objective done, piece shown: the door is still locked", $"{door.Now}, unlocked {Run.Unlocks} times");
            var seed = piece;
            yield return TakePiece();
            float taken = Time.time;
            yield return Until(() => State == CastleFlow.StorageDoor, 3f);
            Check(State == CastleFlow.StorageDoor && Run.Unlocks == 1 && Run.PiecesTaken == 1 && Run.Paid == 1 && CastleRun.HasPiece(RoomPlan.Storage), "piece picked up: unlocked once, paid once", $"pieces {Run.PiecesTaken}, unlocked {Run.Unlocks}, paid {Run.Paid}, {State}");
            if (seed != null) { seed.Touched(); seed.Touched(); }
            Run.RoomDone(RoomPlan.Storage);
            Run.RoomDone(RoomPlan.Storage);
            yield return null;
            Check(Run.Unlocks == 1 && Run.PiecesTaken == 1 && Run.Paid == 1 && Run.Active == RoomPlan.Storage && Run.Generation == 0, "the same piece signalled 2 more times, the room done 2 more times", $"pieces {Run.PiecesTaken}, unlocked {Run.Unlocks}, paid {Run.Paid}, still in Storage");
            Check(LivingBugs() > 0, "bugs still alive in Storage as the player leaves", $"{LivingBugs()} (were {bugs})");
            Shoot("door_unlocked", new Vector3(1.4f, 1.5f, 1.6f), 80f, 4f, 72f);

            // Both hands full: a sword and a pan.
            Put(At(door, -2.6f));
            Face(door.transform.forward);
            Hand(0, new Vector3(-0.28f, 1.05f, 0.35f));
            Hand(1, new Vector3(0.28f, 1.05f, 0.35f));
            yield return null;
            var sword = Make("Weapon_Wooden_Sword", HandOf(0).position);
            var pan = Make("Weapon_Frying_Pan", HandOf(1).position);
            yield return null;
            Grab(0, sword);
            Grab(1, pan);
            yield return For(0.6f);
            Check(Holds(0, sword) && Holds(1, pan), "a sword in one hand, a pan in the other", sword.name + ", " + pan.name);
            float near = Time.time;
            yield return Walk(At(door, -1.2f), 2f);
            yield return Until(() => door.Now == CastleDoor.State.Open, 3f);
            Check(door.Now == CastleDoor.State.Open, "hands full: it opens by walking up to it", $"open {Time.time - near:0.0} s after setting off, 2.6 m away");
            Shoot("door_open", new Vector3(1.4f, 1.5f, 1.9f), 86f, 4f, 72f);

            var inWay = new HashSet<string>();
            for (float x = -0.6f; x <= 0.61f; x += 0.15f)
                for (float y = 0.1f; y <= 2.3f; y += 0.2f)
                    if (Hits(At(door, -1f, x) + Vector3.up * y, At(door, 0.9f, x) + Vector3.up * y) is { attachedRigidbody: null or { isKinematic: true } } part && part.GetComponentInParent<NavMeshAgent>() == null && Mathf.Abs(door.transform.InverseTransformPoint(part.ClosestPointOnBounds(At(door, 0f, x) + Vector3.up * y)).z) < 0.8f) inWay.Add($"{part.name} at {x:0.00}/{y:0.0}");
            Check(inWay.Count == 0, "the open doorway is clear, 1.2 m wide and 2.3 m high", inWay.Count == 0 ? "0 things in it" : $"{inWay.Count}: {string.Join(", ", inWay.Take(6))}");

            // On the threshold, thrown things, and turning back.
            yield return Walk(At(door, 0f), 2f);
            yield return For(1.5f);
            Check(door.Now == CastleDoor.State.Open && door.Closings == 0 && Mathf.Abs(Past(door)) < 0.1f, "standing on the threshold 1.5 s", $"at {Past(door):0.00} m, open, began to close {door.Closings} times");
            if (Mathf.Abs(Past(door)) > 0.1f) Note("in the way", InTheWay(At(door, 1f)));
            yield return Walk(At(door, -0.8f), 2f);
            if (bat != null) Object.Destroy(bat.gameObject);
            bat = Make("Weapon_Baseball_Bat", At(door, -0.5f, 0.35f) + Vector3.up * 1.7f);
            batBody = bat.GetComponent<Rigidbody>();
            yield return null;
            batBody.position = At(door, -0.5f, 0.4f) + Vector3.up * 0.8f;
            bat.transform.position = batBody.position;
            batBody.linearVelocity = door.transform.forward * 5f + Vector3.up;
            float far = -9f;
            end = Time.time + 1.2f;
            var trace = new List<string>();
            float nextTrace = 0f;
            while (Time.time < end)
            {
                var p = door.transform.InverseTransformPoint(batBody.worldCenterOfMass);
                far = Mathf.Max(far, p.z);
                if (Time.time >= nextTrace && trace.Count < 12) { nextTrace = Time.time + 0.05f; trace.Add($"{p.x:0.0}/{p.y:0.0}/{p.z:0.00} v{batBody.linearVelocity.magnitude:0.0}"); }
                yield return null;
            }
            Note("trace", string.Join(", ", trace));
            Note("the bat's flight", $"kinematic {batBody.isKinematic}, as far as {far:0.0} m, held {CastleDoor.IsHeld(batBody)}");
            bool inBay = batBody != null && door.transform.InverseTransformPoint(batBody.worldCenterOfMass).z > 0.3f;
            Check(door.Closings == 0 && Run.Generation == 0 && inBay, "a bat thrown through the open door", $"lands {door.transform.InverseTransformPoint(batBody.worldCenterOfMass).z:0.0} m past it, nothing closes, still in Storage");
            Hand(0, new Vector3(-0.2f, 1.05f, 1.1f));
            Hand(1, new Vector3(0.2f, 1.05f, 1.1f));
            yield return Walk(At(door, -0.35f), 2f);
            yield return For(0.8f);
            Check(door.Closings == 0, "hands and weapons 0.75 m through, head still in Storage", $"began to close {door.Closings} times");
            Hand(0, new Vector3(-0.28f, 1.05f, 0.35f));
            Hand(1, new Vector3(0.28f, 1.05f, 0.35f));
            yield return Walk(At(door, 1.05f), 2f, 2.2f);
            if (Past(door) < 0.9f) Note("in the way", $"at {Past(door):0.00} m: " + InTheWay(At(door, 1f)));
            yield return Until(() => door.Now == CastleDoor.State.Closing, 2f);
            yield return Until(() => door.Share < 0.75f, 2f);
            yield return Walk(At(door, 0.2f), 1.2f, 3f);
            yield return Until(() => door.Now == CastleDoor.State.Open, 2f);
            Check(door.TurnedBack >= 1 && door.Now == CastleDoor.State.Open && Run.Generation == 0 && Run.Active == RoomPlan.Storage && Run.Commits == 0, "turning back while it closes", $"it opened again ({door.TurnedBack}x), hand-overs {Run.Commits}, still in Storage");
            yield return Walk(At(door, -0.9f), 2f);
            Check(State == CastleFlow.StorageDoor && Past(door) < -0.5f, "back in Storage: free to walk", $"{-Past(door):0.0} m from the door");
            if (Past(door) > -0.8f) Note("what stopped the walk back", InTheWay(At(door, -1.5f)));

            // A thing left in the door's way, and the sword held behind the back through the closing door.
            Note("things eased out of the walkway", door.Eased.ToString());
            var pillow = Make("Hammer_Tool", At(door, 0f, 0.35f) + Vector3.up * 0.15f);
            var left = pillow.GetComponent<Rigidbody>();
            yield return For(0.5f);
            yield return Walk(At(door, 0.95f, -0.3f), 3f, 2.2f);
            Hand(0, new Vector3(-0.3f, 1.05f, -0.55f));
            float closing = Time.time;
            yield return Until(() => door.Now == CastleDoor.State.Closing, 2f);
            Shoot("door_closing", At(door, 2.4f, 0.8f) + Vector3.up * 1.5f, door.transform.eulerAngles.y + 200f, 4f, 72f);
            var swordAt = Vector3.zero;
            var panAt = Vector3.zero;
            var headAt = Vector3.zero;
            float hammerAt = 0f;
            float worst = 0f, longest = 0f;
            Vector3 swordIn = Vector3.zero, panIn = Vector3.zero, eyesAt = Vector3.zero;
            float shaken = 0f;
            int frames = 0;
            int swordId = sword.GetInstanceID(), panId = pan.GetInstanceID();
            var made = new HashSet<GameObject>(Object.FindObjectsByType<EnemyHitDamage>(FindObjectsSortMode.None).Where(e => door.transform.InverseTransformPoint(e.transform.position).z < -0.3f && !e.transform.IsChildOf(Run.Storage.transform) && e.transform.root != sword.transform.root).Select(e => e.gameObject));
            yield return Until(() => door.Now == CastleDoor.State.Sealed, 6f);
            hammerAt = left != null ? door.transform.InverseTransformPoint(left.worldCenterOfMass).z : 0f;
            yield return null;
            Check(door.Now == CastleDoor.State.Sealed && Run.Commits == 0 && Run.Active == RoomPlan.Storage && State == CastleFlow.StorageDoor && Run.Entry.Now == CastleDoor.State.Locked, "into the hallway: Storage's door shuts behind the player, nothing else yet", $"shut {Time.time - closing:0.0} s after walking through, hand-overs {Run.Commits}, the next door {Run.Entry.Now}");
            Check(Mathf.Abs(hammerAt) > 0.05f, "a hammer left in the door's way", $"pushed out {door.Pushed}x, to {hammerAt:0.00} m from the middle{(hammerAt < 0f ? ", on Storage's side: it stays behind" : "")}");
            Check(!Manager(RoomPlan.Storage).activeSelf, "Storage's bug maker is off", Manager(RoomPlan.Storage).activeSelf ? "on" : "off");
            // The hallway.
            yield return Until(() => Run.Hall.Burning >= 2, 4f);
            yield return For(0.8f);
            Check(Run.Hall.Lanterns == CastleSettings.I.hallPieces && Run.Hall.Burning >= 2, "the hallway: its wall lanterns light ahead", $"{Run.Hall.Burning} of {Run.Hall.Lanterns}, {Run.Hall.Long:0.0} m from door to door");
            Shoot("hall_from_storage", At(door, 0.5f) + Vector3.up * 1.6f, door.transform.eulerAngles.y, 3f, 78f);
            var gaps = new List<string>();
            for (float z = 0.6f; z < Run.Hall.Long - 0.5f; z += 0.4f)
                foreach (var way in new[] { Vector3.left, Vector3.right, Vector3.up, Vector3.down })
                    if (Hits(At(door, z) + Vector3.up * 1.3f, At(door, z) + Vector3.up * 1.3f + door.transform.TransformDirection(way)) == null) gaps.Add($"{z:0.0} m {way}");
            Check(gaps.Count == 0, "the hallway is shut all round: walls, roof and floor", gaps.Count == 0 ? "no gap" : string.Join(", ", gaps.Take(6)));
            // Back into the sealed door.
            Face(-door.transform.forward);
            float back = 9f;
            end = Time.time + 1f;
            while (Time.time < end) { body.Move(-door.transform.forward * (2.5f * Time.deltaTime)); back = Mathf.Min(back, Past(door)); yield return null; }
            var wall = Hits(At(door, 1.4f) + Vector3.up * 1.2f, At(door, -1.5f));
            Check(back > 0f && door.Now == CastleDoor.State.Sealed && wall != null && wall.transform.IsChildOf(door.transform), "Storage's door is sealed: walking back into it 1 s, and a teleport line back", $"{door.Now}, stopped {back:0.00} m from it, the line ends at {(wall != null ? wall.name : "nothing")}");
            Face(door.transform.forward);
            Hand(0, new Vector3(-0.28f, 1.05f, 0.35f));
            Hand(1, new Vector3(0.28f, 1.05f, 0.35f));
            // Down the hallway, both hands full: Storage goes, the Bedroom comes.
            var walk = Walk(() => At(Run.Entry, -1.4f), 9f, 2f);
            end = Time.realtimeSinceStartup + 9f;
            var headIn = Vector3.zero;
            // (Held things swing a little behind a walking player always: how far, before the move.)
            var swings = new List<(Vector3 sword, Vector3 pan)>();
            float setOff = Time.time, before = 0f;
            while (Run.Generation == 0 && Time.realtimeSinceStartup < end)
            {
                (swordIn, panIn, eyesAt) = (origin.transform.InverseTransformPoint(sword.transform.position), origin.transform.InverseTransformPoint(pan.transform.position), origin.transform.InverseTransformPoint(HandOf(0).position));
                (headAt, headIn) = (Head, Run.Hall.transform.InverseTransformPoint(Head));
                if (Time.time > setOff + 0.4f) { swings.Add((swordIn, panIn)); before = Mathf.Max(before, Time.unscaledDeltaTime); }
                walk.MoveNext();
                yield return null;
            }
            float ordinary = 0f;
            if (swings.Count > 0)
            {
                (swordIn, panIn) = (swings.Aggregate(Vector3.zero, (a, s) => a + s.sword) / swings.Count, swings.Aggregate(Vector3.zero, (a, s) => a + s.pan) / swings.Count);
                ordinary = swings.Max(s => Mathf.Max(Vector3.Distance(s.sword, swordIn), Vector3.Distance(s.pan, panIn)));
            }
            float jump = Vector3.Distance(Head, headAt), slid = Vector3.Distance(Run.Hall.transform.InverseTransformPoint(Head), headIn);
            float toGo = -Past(Run.Entry);
            Check(Run.Hall.Burnt == Run.Hall.Lanterns && Run.Hall.Burning < Run.Hall.Lanterns, "the last lantern lights before the player, the first goes out behind", $"{Run.Hall.Burnt} lit so far, {Run.Hall.Burning} burn");
            Check(Run.Generation == 1 && Run.Commits == 1 && Run.Active == RoomPlan.Bedroom && !Run.Storage.gameObject.activeSelf, "nearing the next room: Storage is out, once", $"{toGo:0.0} m before the Bedroom's door, hand-overs {Run.Commits}");
            Check(slid < 0.4f, "the player doesn't notice the castle's move", $"the castle moved {jump:0.0} m, the player {slid * 100f:0} cm in the hallway in that frame (a step)");
            var slow = new List<string>();
            var steps = new List<string>();
            float reacts = -1f, opensAt = -1f, cleanAt = -1f;
            (float off, int frame, string what) later = (0f, 0, "-");
            float moved = Time.time, usual = 0f;
            for (int i = 0; Time.time < moved + 6f && (i < 90 || Run.Entry.Now != CastleDoor.State.Open || Run.Leftover > 0); i++)
            {
                walk.MoveNext();
                if (reacts < 0f && State == CastleFlow.Arrive) reacts = Time.time - moved;
                if (opensAt < 0f && Run.Entry.Now == CastleDoor.State.Open) opensAt = Time.time - moved;
                if (cleanAt < 0f && Run.Leftover == 0) cleanAt = Time.time - moved;
                if (Time.unscaledDeltaTime > 0.06f) slow.Add($"{i}: {Time.unscaledDeltaTime * 1000f:0} ms {State}");
                // In the player's rig. (The hat table's own small thump, the old road's too, shakes the whole play area, hands and all.)
                float swordOff = Vector3.Distance(origin.transform.InverseTransformPoint(sword.transform.position), swordIn), panOff = Vector3.Distance(origin.transform.InverseTransformPoint(pan.transform.position), panIn);
                shaken = Mathf.Max(shaken, Vector3.Distance(origin.transform.InverseTransformPoint(HandOf(0).position), eyesAt));
                // (A held thing is a frame's walk behind a walking player always, 2 m/s here: what is over that is a jump.)
                if (i < 2) worst = Mathf.Max(worst, Mathf.Max(swordOff, panOff) - 2f * Time.unscaledDeltaTime);
                else if (i < 22) usual = Mathf.Max(usual, Mathf.Max(swordOff, panOff) - 2f * Time.unscaledDeltaTime);
                if (i < 8) steps.Add($"{i}: sword {swordOff * 100f:0.0} pan {panOff * 100f:0.0} hand {Vector3.Distance(origin.transform.InverseTransformPoint(HandOf(0).position), eyesAt) * 100f:0.0} cm, {Time.unscaledDeltaTime * 1000f:0} ms");
                if (Mathf.Max(swordOff, panOff) > later.off) later = (Mathf.Max(swordOff, panOff), i, swordOff > panOff ? "sword" : "pan");
                longest = Mathf.Max(longest, Time.unscaledDeltaTime);
                frames++;
                yield return null;
            }
            if (opensAt < 0f && Run.Entry.Now == CastleDoor.State.Open) opensAt = Time.time - moved;
            Check(Holds(0, sword) && Holds(1, pan) && sword.GetInstanceID() == swordId && pan.GetInstanceID() == panId, "both hands still hold the same two things", $"sword {Holds(0, sword)}, pan {Holds(1, pan)}");
            Check(worst < Mathf.Min(usual, 0.04f) + 0.02f, "nothing in the hands jumped", $"{Mathf.Max(0f, worst) * 100f:0.0} cm at most in the frame of the move and the next, over the frame's own walk that a held thing is always behind. In the 20 frames after them it's {Mathf.Max(0f, usual) * 100f:0.0} cm (the walk's own swing), before the move up to {ordinary * 100f:0.0} cm");
            Note("the first frames after the move", string.Join("; ", steps));
            Note("the longest frame while walking before it", $"{before * 1000f:0} ms");
            Note("the hat table's own thump shakes the play area", $"{shaken * 100f:0.0} cm at most");
            Note("the furthest a held thing was from its place on the way", $"{later.off * 100f:0.0} cm, the {later.what}, frame {later.frame} of {frames}");
            Note("the work: the move, the longest frame of the waking, the longest frame of all", $"{Run.ShiftMs:0.0} ms, {Run.WakeMs:0.0} ms, {longest * 1000f:0} ms; over 60 ms: {string.Join(", ", slow)}");
            Check(bat != null && batBody != null && Run.Hall.Holds(batBody.worldCenterOfMass), "the bat thrown ahead is in the hallway still", bat != null ? $"{door.transform.InverseTransformPoint(batBody.worldCenterOfMass).z:0.0} m past Storage's door" : "gone");

            // What is behind, and what is ahead, before the player is in.
            int agents = 0;
            foreach (var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None)) if (a.isActiveAndEnabled && a.GetComponentInParent<EnemyHitDamage>() != null) { agents++; Note("awake", $"{a.name} in {(a.transform.parent != null ? a.transform.parent.name : "-")} at {a.transform.position}"); }
            Check(agents == 0, "no bug of Storage is awake", $"{agents}");
            yield return Until(() => Run.Leftover == 0, 10f);
            yield return null;
            int still = made.Count(m => m != null);
            if (still > 0) Note("left", string.Join(", ", made.Where(m => m != null).Take(8).Select(m => m.name + " in " + (m.transform.parent != null ? m.transform.parent.name : "-") + " " + m.transform.position)));
            Check(still == 0 && !Run.Arrived, "Storage's things are taken away while the player is in the hallway", $"{made.Count} things that can be hit, {still} left {cleanAt:0.0} s after the move");
            Check(State == CastleFlow.Arrive && reacts is >= 0f and < 0.5f && Run.RoomReady && Run.Entry.Now == CastleDoor.State.Open && Run.Bedroom.RoomLight.isActiveAndEnabled, "the Bedroom is out and has begun, and its door opens", $"{State} {reacts:0.00} s after the move, open {opensAt:0.0} s after it");
            yield return For(1.5f);
            var there = InRoom();
            Check(there.Count == 0 && State == CastleFlow.Arrive && !Run.Arrived, "seen from the hallway the Bedroom is empty, and waits", there.Count == 0 ? $"0 things, {State}" : string.Join(", ", there.Take(8)));
            Shoot("hall_to_bedroom", At(Run.Entry, -2.6f) + Vector3.up * 1.6f, Run.Entry.transform.eulerAngles.y, 3f, 78f);

            // In, and its door shuts too.
            door = Run.Entry;
            yield return Walk(() => At(door, 1.1f), 4f, 2f);
            float went = Time.time;
            if (Past(door) < 0.9f) Note("in the way", $"at {Past(door):0.00} m: " + InTheWay(At(door, 1f)));
            yield return Until(() => Run.Arrived, 5f);
            Check(Run.Arrived && door.Now == CastleDoor.State.Sealed && Run.Commits == 1 && !Run.Hall.gameObject.activeSelf && State is CastleFlow.Arrive or "Pumpkin_5", "in the Bedroom: its door shuts behind the player, the hallway is gone", $"shut {Time.time - went:0.0} s after walking through, {door.Now}, {State}");
            yield return For(0.3f);
            Check(bat == null || !bat.gameObject.activeInHierarchy, "what was left lying in the hallway goes with it", bat == null ? "the bat is gone" : bat.gameObject.activeInHierarchy ? $"the bat is at {bat.transform.position}" : "the bat is gone");
            Check(Holds(0, sword) && Holds(1, pan), "both hands still full", $"sword {Holds(0, sword)}, pan {Holds(1, pan)}");
            yield return RunnerHead("bedroom_arrival");
            Check(Holds(0, sword) && Holds(1, pan), "both hands full all the while", $"sword {Holds(0, sword)}, pan {Holds(1, pan)}");
            yield return Until(() => CastleHats.Current != null && CastleHats.Current.ReadyAfter > 0f, 8f);
            there = InRoom();
            Check(CastleHats.Current != null && CastleHats.Current.ReadyAfter is > 0f and < 3f && there.Count == 0, "then the hats are on the table, and still no furniture", CastleHats.Current != null ? $"{CastleHats.Current.ReadyAfter:0.0} s after the table began (the old road: 7.5 s); besides it {(there.Count == 0 ? "nothing" : string.Join(", ", there.Take(8)))}" : "no");
            Shoot("bedroom_hats", new Vector3(-2.2f, 1.5f, -1.2f), 60f, 8f, 80f);
            Shoot("bedroom_entry", new Vector3(0.5f, 1.6f, -2.25f), 270f, 4f, 75f);

            // The sealed door from the inside.
            Put(At(door, 1f));
            Face(-door.transform.forward);
            back = 9f;
            end = Time.time + 1.2f;
            while (Time.time < end) { body.Move(-door.transform.forward * (2.5f * Time.deltaTime)); back = Mathf.Min(back, Past(door)); yield return null; }
            Check(back > 0f && door.Now == CastleDoor.State.Sealed, "sealed: walking back into it 1.2 s", $"{door.Now}, stopped {back:0.00} m from it");
            var behind = At(door, 1.4f) + Vector3.up * 1.2f;
            wall = Hits(behind, At(door, -1.5f));
            Check(wall != null && wall.transform.IsChildOf(door.transform), "sealed: a teleport line back is stopped by the door", wall != null ? wall.name : "nothing");
            LetGo(0);
            LetGo(1);
            yield return For(0.5f);
            Put(At(door, 2.2f, 0.8f));
            yield return For(1.2f);
            Check(sword != null && pan != null && sword.transform.position.y is > -0.1f and < 1f && pan.transform.position.y is > -0.1f and < 1f, "let go in the Bedroom: they lie there", $"{door.Freed} handed back out of the shut door, {(pan != null ? $"pan kinematic {pan.GetComponent<Rigidbody>().isKinematic}, speed {pan.GetComponent<Rigidbody>().linearVelocity.magnitude:0.0}, touching {string.Join("/", Physics.OverlapSphere(pan.transform.position, 0.3f, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(pan.transform)).Select(c => c.name).Take(4))}; " : "")}sword {(sword != null ? sword.transform.position.ToString() : "gone")}, pan {(pan != null ? pan.transform.position.ToString() : "gone")}, the player {Head}");

            if (pan != null && pan.transform.position.y > 1f)
            {
                var b = pan.GetComponent<Rigidbody>();
                Note("the pan", $"gravity {b.useGravity}, asleep {b.IsSleeping()}, holds {b.constraints}, in {(pan.transform.parent != null ? pan.transform.parent.name : "-")}, held {CastleDoor.IsHeld(b)} {pan.isSelected}, let through {door.LetThrough}, moves {pan.movementType}");
                foreach (var c in pan.GetComponentsInChildren<Collider>())
                    foreach (var o in Physics.OverlapBox(c.bounds.center, c.bounds.extents + Vector3.one * 0.03f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                        if (!o.transform.IsChildOf(pan.transform))
                            Note("beside it", $"{c.name} {c.GetType().Name} {c.bounds}: {o.name} {o.GetType().Name} {o.bounds}, in it {(Physics.ComputePenetration(c, c.transform.position, c.transform.rotation, o, o.transform.position, o.transform.rotation, out var way, out float deep) ? deep.ToString("0.000") + " " + way : "no")}, ignored {Physics.GetIgnoreCollision(c, o)}");
            }

            // Two hands on one.
            yield return TwoHands();
        }

        // Two hands on one weapon through a castle move: the same move as the door's, once more on its own.
        private static IEnumerator TwoHands()
        {
            Put(new Vector3(-2f, 0f, -1f));
            Face(Vector3.right);
            Hand(0, new Vector3(-0.1f, 1.05f, 0.4f));
            Hand(1, new Vector3(0.12f, 1.05f, 0.45f));
            yield return null;
            var bat = Make("Weapon_Baseball_Bat", HandOf(1).position);
            yield return null;
            Grab(1, bat);
            yield return For(0.3f);
            Grab(0, bat);
            yield return For(0.5f);
            bool both = Holds(0, bat) && Holds(1, bat);
            var before = Seen(bat.transform);
            var turn = Quaternion.Inverse(origin.Camera.transform.rotation) * bat.transform.rotation;
            origin.transform.position += new Vector3(8.2f, 0f, 4.5f);
            yield return null;
            yield return null;
            float moved = Vector3.Distance(before, Seen(bat.transform));
            float turned = Quaternion.Angle(turn, Quaternion.Inverse(origin.Camera.transform.rotation) * bat.transform.rotation);
            Check(both && Holds(0, bat) && Holds(1, bat) && moved < 0.05f && turned < 5f, "one bat in two hands through a move of 9.4 m", $"both hands before {both}, after {Holds(0, bat) && Holds(1, bat)}, moved {moved * 100f:0.0} cm, turned {turned:0.0} degrees");
            origin.transform.position -= new Vector3(8.2f, 0f, 4.5f);
            yield return null;
            LetGo(0);
            LetGo(1);
        }

        // ------------------------------------------------------------------------------------------------ 2, 3 hats

        private static IEnumerator ToBedroom()
        {
            // A run that goes on in the Bedroom: the castle's road, Storage done.
            CastleRun.PickRoad(true);
            AdventureRun.Settle("castle.piece.storage");
            foreach (var root in new[] { "Rooftop_Base" }) { var old = Game.Gates.GateExit.Global(root); if (old != null) Object.Destroy(old); }
            Game.GameStages.Fsm().Fsm.SetState("CP 2.5 - BR");
            yield return Until(() => State == "Pumpkin_5", 10f);
            Check(State == "Pumpkin_5" && Run != null && Run.Active == RoomPlan.Bedroom && Run.Entry.Now == CastleDoor.State.Sealed && Run.Hall == null, "a run that goes on in the Bedroom: awake, the door behind sealed, no hallway", $"{State}, {(Run != null ? Run.Active + ", " + Run.Entry.Now : "no castle")}");
            if (Run != null) yield return RunnerHead("runner_head");
        }

        // Where the game thinks the room is: its rescue of lost heads, runners and furniture fills all go by it. (Found by the bot's
        // walk, 31 December: after the castle's move the Bedroom's walls were still looked up where it had stood.)
        private static void KnowsRoom(string room)
        {
            bool stands = Game.Rooms.RoomKit.RoomMiddle(Vector3.zero, out var middle);
            Check(stands && middle.magnitude < 1f && Game.Rooms.RoomKit.InRoom(Vector3.zero) && !Game.Rooms.RoomKit.BehindWall(Vector3.zero) && !Game.Rooms.RoomKit.BehindWall(new Vector3(-2.5f, 0f, 2.5f)) && Game.Rooms.RoomKit.BehindWall(new Vector3(0f, 0f, 25f)), "the game knows where the room is", $"{room}'s middle at {middle.x:0.0}, {middle.z:0.0}");
        }

        // The runner head of an empty Bedroom: alone, before the hat table. Then it's broken, and the table comes.
        private static IEnumerator RunnerHead(string picture = null)
        {
            Transform Head5()
            {
                foreach (var fsm in Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None)) if (fsm.FsmName == "Health" && fsm.name.Contains("Pumpkin_5")) return fsm.transform;
                return null;
            }
            yield return Until(() => State == "Pumpkin_5" && Head5() != null, 5f);
            var head = Head5();
            var others = InRoom();
            Check(State == "Pumpkin_5" && head != null && CastleHats.Current == null && Run.Placed == 0 && others.Count == 0, "the Bedroom is empty, and the runner head comes first", $"{(head != null ? head.name : "none")}, {(head != null ? Vector3.Distance(Vector3.ProjectOnPlane(head.position, Vector3.up), Vector3.ProjectOnPlane(Head, Vector3.up)) : 0f):0.0} m from the player; besides it {(others.Count == 0 ? "nothing" : string.Join(", ", others.Take(8)))}");
            yield return For(1f);
            if (picture != null) Shoot(picture, new Vector3(-2f, 1.55f, -2.4f), 42f, 8f, 78f);
            yield return For(1.5f);
            head = Head5();
            Check(head != null && Mathf.Abs(head.position.x) < 4.2f && Mathf.Abs(head.position.z) < 4.2f && State == "Pumpkin_5" && CastleHats.Current == null, "the hat table waits for it", head != null ? $"after 2.5 s it's at {head.position}, {State}" : $"it's gone, {State}");
            KnowsRoom("the Bedroom");
            // As a player does it: walking up to it takes one of its health (the bad twin goes off).
            var rescue = head != null ? head.GetComponentInParent<Game.Rooms.StagePumpkinRescue>() : null;
            float had = Life();
            float Life() => head != null ? head.GetComponents<PlayMakerFSM>().First(f => f.FsmName == "Health").FsmVariables.FindFsmFloat("health").Value : 0f;
            float walks = Time.time;
            while (head != null && Life() >= had && State == "Pumpkin_5" && Time.time < walks + 8f) yield return Walk(() => head != null ? head.position : Head, 1f, 2.2f);
            Check(rescue is not { IsPending: true } && (head == null || Life() < had || State != "Pumpkin_5"), "walking up to it counts", $"health {had:0} to {Life():0} after {Time.time - walks:0.0} s{(rescue is { IsPending: true } ? ", but it's taken for lost" : "")}");
            float end = Time.time + 12f, next = 0f, from = Time.time;
            while (State == "Pumpkin_5" && Time.time < end)
            {
                if (Time.time > next && Head5() is { } it) { Hit(it, 9999f); next = Time.time + 1.5f; }
                yield return null;
            }
            Check(State == "BR_Magic_Table", "the runner head is broken: the hat table comes", $"{State} {Time.time - from:0.0} s after the hit");
        }

        // What stands or lies in the Bedroom that isn't a part of it, a head (or what is left of it, or the spiders its bad twin lets out), a sweet, a hat or in the player's hands.
        private static List<string> InRoom()
        {
            var home = Game.Gates.GateExit.Global("CurrentlySpawnedStuffs").transform;
            bool In(Vector3 at) { var p = Run.Bedroom.transform.InverseTransformPoint(at); return Mathf.Abs(p.x) < 4.1f && Mathf.Abs(p.z) < 4.1f && p.y is > -0.5f and < 3f; }
            var found = new HashSet<Transform>();
            foreach (var part in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (part.isTrigger || !In(part.bounds.center) || part.transform.IsChildOf(Run.transform) || part.transform.IsChildOf(origin.transform) || part.transform.IsChildOf(Run.Bedroom.transform)) continue;
                if (part.GetComponentInParent<CastleDoor>() != null || part.GetComponentInParent<CastleHall>() != null || part.GetComponentInParent<XRGrabInteractable>() is { isSelected: true }) continue;
                var top = part.transform;
                while (top.parent != null && top.parent != home) top = top.parent;
                if (top == Run.Bedroom.transform || top.name.Contains("Pumpkin_5") || top.name.Contains("Candy") || top.name.Contains("Hat") || top.name.Contains("Landing") || top.name.Contains("_drop") || top.GetComponentInChildren<NavMeshAgent>() != null) continue;
                found.Add(top);
            }
            return found.GroupBy(f => f.name).Select(g => (g.Count() > 1 ? g.Count() + "x " : "") + g.Key).ToList();
        }

        private static IEnumerator Hats(bool smash)
        {
            yield return ToBedroom();
            if (Run == null) yield break;
            string offered = AdventureRun.ChoiceOf("hats.bedroom");
            yield return Until(() => CastleHats.Current != null && CastleHats.Current.ReadyAfter > 0f, 8f);
            yield return For(0.8f);
            Check(CastleHats.Current != null && CastleHats.Current.OnOffer.Count() == 2, "two hats on the table", $"{CastleHats.Current?.OnOffer.Count()} ({offered}), {CastleHats.Current?.ReadyAfter:0.0} s after the room woke");
            var hats = CastleHats.Current.OnOffer.ToList();
            var mid = hats.Aggregate(Vector3.zero, (a, h) => a + h.position) / hats.Count;
            var from = Vector3.ProjectOnPlane(-mid, Vector3.up).normalized;
            Put(mid + from * 1f);
            Face(-from);
            Hand(0, new Vector3(-0.35f, 1.1f, 0.1f));
            Hand(1, new Vector3(0.35f, 1.1f, 0.1f));
            yield return null;
            var sword = Make("Weapon_Wooden_Sword", HandOf(0).position);
            var pan = Make("Weapon_Frying_Pan", HandOf(1).position);
            yield return null;
            Grab(0, sword);
            Grab(1, pan);
            yield return For(0.6f);
            Shoot(smash ? "hats_before_smash" : "hats", Head + from * 0.8f + Vector3.up * 0.7f, Quaternion.LookRotation(-from).eulerAngles.y, 20f, 70f);
            if (smash)
            {
                var table = Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None).First(f => f.FsmName == "Magic_Hat_GAME").gameObject;
                var places = hats.Select(h => h.position).ToList();
                Hit(table.transform, 9999f);
                yield return Until(() => CastleHats.Current != null && CastleHats.Current.Floating, 5f);
                Check(CastleHats.Current != null && CastleHats.Current.Floating && State == "BR_Magic_Table", "the table is smashed before a hat is picked", $"{State}, nothing picked: {CastleHats.Picks}");
                if (CastleHats.Current == null) yield break;
                hats = CastleHats.Current.OnOffer.ToList();
                float off = hats.Count == places.Count ? Enumerable.Range(0, hats.Count).Max(i => Vector3.Distance(hats[i].position, places[i])) : 9f;
                Check(hats.Count == 2 && off < 0.3f && AdventureRun.ChoiceOf("hats.bedroom") == offered, "the same two float where they were", $"{hats.Count} hats, {off * 100f:0} cm from their places, offer {AdventureRun.ChoiceOf("hats.bedroom")}");
                yield return For(0.5f);
                Shoot("hats_floating", Head + from * 0.8f + Vector3.up * 0.7f, Quaternion.LookRotation(-from).eulerAngles.y, 20f, 70f);
            }

            // A slow touch isn't a pick.
            var hat = hats[1];
            yield return Reach(1, pan.transform, hat, 0.12f, 6f);
            Check(CastleHats.Picks == 0 && State == "BR_Magic_Table", "the pan laid against a hat slowly", $"picked {CastleHats.Picks}");
            Hand(1, new Vector3(0.35f, 1.1f, 0.1f));
            yield return For(0.4f);
            // A tap is.
            yield return Reach(1, pan.transform, hat, 1.6f, 1.5f);
            yield return For(0.1f);
            Check(CastleHats.Picks == 1 && !CastleHats.LastPick.Contains("touched"), "both hands full: a tap with the pan", $"picked {CastleHats.Picks}: {CastleHats.LastPick}");
            // At once another, with the other hand.
            if (hats[0] != null && CastleHats.Current != null) yield return Reach(0, sword.transform, hats[0], 1.6f, 0.6f);
            string last = State;
            int left = last is "BR_Stuffs" or "BR_Chaos" or "BR_Pumpkins" || last.StartsWith("Run BR") ? 1 : 0;
            var went = new List<string> { last };
            float end = Time.time + 6f, tapped = Time.time;
            var slow = new List<string>();
            while (Time.time < end)
            {
                if (Time.unscaledDeltaTime > 0.08f) slow.Add($"{Time.unscaledDeltaTime * 1000f:0} ms at {Time.time - tapped:0.0} s in {State}");
                if (State != last) { last = State; went.Add(last); if (last is "BR_Stuffs" or "BR_Chaos" or "BR_Pumpkins" || last.StartsWith("Run BR")) left++; }
                yield return null;
            }
            Note("frames over 80 ms while the room is built", slow.Count == 0 ? "none" : string.Join(", ", slow));
            string variant = AdventureRun.VariantOf(RoomPlan.Bedroom);
            Check(CastleHats.Picks == 1 && left == 1, "a second tap right after changes nothing", $"picked {CastleHats.Picks}, the room began {left}x: {string.Join(" > ", went)}");
            Check(offered.Split(',').Length == 2 && offered.Split(',')[1] == variant && Encounter.Current != null, "the tapped hat's room is the one that comes", $"{variant} (offered {offered}), {Encounter.Current?.GetType().Name}");
            Check(Holds(0, sword) && Holds(1, pan), "both hands still hold their things", $"{Holds(0, sword)}, {Holds(1, pan)}");
            yield return For(1f);
            int big = CastleSettings.I.bedroomShared.Length;
            Check(Run.Placed == big && InRoom().Count > big, "the furniture came with the hat", $"{Run.Placed} of {big} big pieces, {InRoom().Count} kinds of things in the room");
            var foot = body.transform.TransformPoint(body.center);
            var stuck = Physics.OverlapCapsule(foot + Vector3.up * 0.3f, foot - Vector3.up * 0.3f, body.radius * 0.8f, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(origin.transform) && c.GetComponentInParent<XRGrabInteractable>() == null && c.GetComponentInParent<NavMeshAgent>() == null && c.transform.IsChildOf(Game.Gates.GateExit.Global("CurrentlySpawnedStuffs").transform) && !c.transform.IsChildOf(Run.Bedroom.transform)).Select(c => c.name).ToList();
            Check(stuck.Count == 0, "none of it stands in the player", stuck.Count == 0 ? $"the player is at {foot.x:0.0}, {foot.z:0.0}" : string.Join(", ", stuck));
            bool Before(CastleDoor d, Transform thing) { var p = d.transform.InverseTransformPoint(thing.position); return Mathf.Abs(p.x) < 0.9f && Mathf.Abs(p.z) < 1.3f; }
            var bugsIn = Object.FindObjectsByType<EnemyHitDamage>(FindObjectsSortMode.None).Where(e => Before(Run.WayOut, e.transform) && e.transform.root.name != "Castle Door" && e.GetComponent<NavMeshAgent>() == null && e.GetComponent<XRGrabInteractable>() == null && !e.name.Contains("Door") && e.transform.IsChildOf(Game.Gates.GateExit.Global("CurrentlySpawnedStuffs").transform) && !e.transform.IsChildOf(Run.Bedroom.transform)).Select(e => e.name + " " + e.transform.position).ToList();
            Check(bugsIn.Count == 0, "no furniture stands before the way out (1.8 m wide, 1.3 m deep)", bugsIn.Count == 0 ? "0 things" : string.Join(", ", bugsIn.Take(6)));
            var atSealed = Object.FindObjectsByType<EnemyHitDamage>(FindObjectsSortMode.None).Where(e => e.GetComponent<Rigidbody>() != null && e.GetComponent<XRGrabInteractable>() == null && Before(Run.Entry, e.transform) && !e.name.Contains("Door")).Select(e => e.name);
            Note("rolled to the sealed door behind", string.Join(", ", atSealed) is { Length: > 0 } rolled ? rolled : "nothing");
            Shoot(smash ? "bedroom_after_smash" : "bedroom_room", new Vector3(-3.2f, 1.6f, -2.25f), 55f, 6f, 85f);
        }

        // Moves a hand so that the held thing goes to a target at this speed.
        private static IEnumerator Reach(int i, Transform held, Transform to, float speed, float most)
        {
            float end = Time.time + most;
            while (Time.time < end && to != null && CastleHats.Current != null)
            {
                var look = held.GetComponentInChildren<Renderer>();
                var way = to.position + Vector3.up * 0.08f - look.bounds.center;
                if (way.magnitude < 0.06f) yield break;
                HandOf(i).position += Vector3.ClampMagnitude(way, speed * Time.deltaTime);
                yield return null;
            }
        }

        // ------------------------------------------------------------------------------------------------ 4 the secret

        private static IEnumerator Secret()
        {
            yield return ToBedroom();
            if (Run == null) yield break;
            var secretDoor = Run.Bedroom.SecretDoor != null ? Run.Bedroom.SecretDoor.transform : null;
            Check(secretDoor != null, "the Bedroom has its secret door", secretDoor != null ? secretDoor.name : "none");
            if (secretDoor == null) yield break;
            var health = secretDoor.GetComponents<PlayMakerFSM>().Select(f => f.FsmVariables.FindFsmFloat("health")).FirstOrDefault(f => f != null);
            float start = health?.Value ?? -1f;
            Hit(secretDoor, 400f);
            yield return For(0.5f);
            Check(secretDoor != null && secretDoor.gameObject.activeInHierarchy && Run.SecretLatched, "before the piece: a hit of 400 doesn't open it", $"health {start:0} to {health?.Value:0}, latched {Run.SecretLatched}");
            Shoot("secret_door", new Vector3(0f, 1.5f, 0f), Quaternion.LookRotation(Vector3.ProjectOnPlane(secretDoor.position, Vector3.up)).eulerAngles.y, 4f, 75f);
            CalmLight("bedroom_calm", new Vector3(-3.2f, 1.6f, 3f), 135f);
            yield return ToFight(RoomPlan.Bedroom);
            Check(State == "Enemy1 - Wait", "the Bedroom's fight begins", State);
            yield return RedLight("bedroom_fight", new Vector3(-3.2f, 1.6f, 3f), 135f);
            yield return Until(() => LivingBugs() >= 2, 12f);
            float outside = 0f;
            foreach (var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
                if (a.GetComponentInParent<EnemyHitDamage>() != null) outside = Mathf.Max(outside, Mathf.Max(Mathf.Abs(a.transform.position.x), Mathf.Abs(a.transform.position.z)));
            Check(LivingBugs() >= 2 && outside < 4.2f, "bugs are made in the Bedroom only", $"{LivingBugs()}, the furthest {outside:0.0} m from its middle");
            yield return Reward(RoomPlan.Bedroom);
            yield return LightBack();
            Check(piece != null && Run.WayOut.Now == CastleDoor.State.Locked, "the second piece shown: the way out is still locked", Run.WayOut.Now.ToString());
            yield return TakePiece();
            yield return Until(() => State == CastleFlow.BedroomDoor, 3f);
            Check(State == CastleFlow.BedroomDoor && Run.WayOut.Now != CastleDoor.State.Locked && Run.Unlocks == 1 && Run.Paid == 1, "picked up: the next door unlocks, once", $"{Run.WayOut.Now}, unlocked {Run.Unlocks}, paid {Run.Paid}");
            Check(!Run.SecretLatched, "and the secret's latch is off", $"latched {Run.SecretLatched}");
            foreach (var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None)) if (a.GetComponentInParent<EnemyHitDamage>() is { } bug) Object.Destroy(bug.gameObject);
            Shoot("way_out_unlocked", new Vector3(1.2f, 1.5f, -1.2f), 150f, 4f, 75f);
            var secret = Run.Bedroom.GetComponent<SecretRoom>();
            Hit(secretDoor, 400f);
            yield return Until(() => secret.IsOpen, 4f);
            Check(secret.IsOpen, "now the secret door breaks", $"open {secret.IsOpen}");
            yield return Until(() => secret.Pumpkin != null, 6f);
            yield return For(1f);
            Put(new Vector3(-1.5f, 0f, 3f));
            Face(Vector3.forward);
            yield return Walk(new Vector3(-1.5f, 0f, 5.4f), 4f);
            if (Head.z <= 5f) Note("what stopped the walk in", InTheWay(new Vector3(-1.5f, 0f, 5.4f)));
            Note("things eased out of the secret's opening", Run.SecretWay.Eased.ToString());
            Check(Head.z > 5f && State == CastleFlow.BedroomDoor && Run.Active == RoomPlan.Bedroom, "walking into the secret", $"head at z {Head.z:0.0}, {State}, the Bedroom is still the room");
            yield return For(0.6f);
            Shoot("secret_room", new Vector3(-1.5f, 1.5f, 4.6f), 10f, 4f, 80f);
            if (secret.Pumpkin != null) Hit(secret.Pumpkin.transform, 999f);
            yield return Until(() => !string.IsNullOrEmpty(secret.Outcome), 6f);
            yield return For(1.2f);
            Check(!string.IsNullOrEmpty(secret.Outcome) && AdventureRun.IsSettled(CastleRun.SecretKey), "its prize, once: noted in the run", $"{secret.Outcome}, settled {AdventureRun.IsSettled(CastleRun.SecretKey)}");
            Check(Run.Unlocks == 1 && Run.PiecesTaken == 1 && Run.Paid == 1, "the secret counts for nothing on the way", $"pieces {Run.PiecesTaken}, unlocked {Run.Unlocks}");
            yield return Walk(new Vector3(-1.5f, 0f, 2.8f), 4f);
            Check(Head.z < 3.2f, "and back into the Bedroom by the same opening", $"head at z {Head.z:0.0}");
            // The way out.
            yield return WalkOut();
        }

        // As a hit does: on the thing's own damage, else its health's event.
        private static void Hit(Transform thing, float much)
        {
            foreach (var fsm in thing.GetComponents<PlayMakerFSM>())
            {
                if (!fsm.enabled) continue;
                var health = fsm.FsmVariables.FindFsmFloat("health");
                if (health != null && fsm.FsmName == "Health") health.Value -= much;
            }
        }

        // ------------------------------------------------------------------------------------------------ 5 quit and go on

        private static IEnumerator Save()
        {
            yield return ToStorage();
            if (Run == null) yield break;
            yield return ToFight(RoomPlan.Storage);
            yield return Until(() => LivingBugs() >= 1, 10f);
            yield return Reward(RoomPlan.Storage);
            yield return TakePiece();
            yield return Until(() => State == CastleFlow.StorageDoor, 3f);
            yield return For(1f);
            Check(State == CastleFlow.StorageDoor && CastleRun.HasPiece(RoomPlan.Storage), "Storage done, not walked on: quit here", AdventureRun.Dump());
            SessionState.SetString("429.CastleTest.Offer", AdventureRun.ChoiceOf("hats.bedroom") + "|" + AdventureRun.VariantOf(RoomPlan.Storage) + "|" + AdventureRun.Id);
        }

        private static IEnumerator Save2()
        {
            var was = SessionState.GetString("429.CastleTest.Offer", "||").Split('|');
            yield return Until(() => State == CastleFlow.StorageDoor, 20f);
            Check(State == CastleFlow.StorageDoor && Run != null && Run.Active == RoomPlan.Storage, "gone on: in Storage, at its open door", $"{State}, road {CastleRun.Road}");
            if (Run == null) yield break;
            Check(Run.Door.Now is CastleDoor.State.Unlocked or CastleDoor.State.Opening or CastleDoor.State.Open && Run.Paid == 0 && Game.GameStages.GetBool("Shield_Gear"), "the door is unlocked, nothing is paid twice, the piece is still had", $"{Run.Door.Now}, paid {Run.Paid}, Shield_Gear {Game.GameStages.GetBool("Shield_Gear")}");
            Check(AdventureRun.Id == was[2] && AdventureRun.ChoiceOf("hats.bedroom") == was[0] && AdventureRun.VariantOf(RoomPlan.Storage) == was[1], "the same run, the same hats on offer", $"{AdventureRun.ChoiceOf("hats.bedroom")}, {AdventureRun.VariantOf(RoomPlan.Storage)}");
            var door = Run.Door;
            Put(At(door, -1.6f));
            Face(door.transform.forward);
            yield return Until(() => door.Now == CastleDoor.State.Open, 4f);
            yield return Walk(At(door, 1.1f), 4f, 2.2f);
            yield return Until(() => door.Now == CastleDoor.State.Sealed, 5f);
            yield return Walk(() => At(Run.Entry, -1.4f), 9f, 2f);
            yield return Until(() => Run.RoomReady && State == CastleFlow.Arrive, 4f);
            Check(State == CastleFlow.Arrive && Run.Active == RoomPlan.Bedroom && !Run.Arrived, "down the hallway: the Bedroom has begun, the player is still outside it. Quit here", $"{State}, {Run.Active}, {-Past(Run.Entry):0.0} m before its door");
            var kept = AdventureRun.Dump();
            Note("the save in the hallway", $"checkpoint {Game.Saving.Checkpoints.Current}, {kept}");
        }

        // Quit in the hallway, with the Bedroom begun: the run goes on in the Bedroom.
        private static IEnumerator Save3()
        {
            var was = SessionState.GetString("429.CastleTest.Offer", "||").Split('|');
            yield return Until(() => State == "Pumpkin_5", 20f);
            Check(State == "Pumpkin_5" && Run != null && Run.Active == RoomPlan.Bedroom && Run.Arrived && Run.Entry.Now == CastleDoor.State.Sealed, "quit in the hallway, gone on: in the Bedroom, the door behind sealed", $"{State}, road {CastleRun.Road}, {(Run != null ? Run.Active + ", " + Run.Entry.Now : "no castle")}");
            if (Run == null) yield break;
            Check(AdventureRun.Id == was[2] && AdventureRun.ChoiceOf("hats.bedroom") == was[0] && Run.Paid == 0 && CastleRun.HasPiece(RoomPlan.Storage), "the same run and hats, nothing paid twice", $"{AdventureRun.ChoiceOf("hats.bedroom")}, paid {Run.Paid}");
            yield return RunnerHead();
            yield return Until(() => CastleHats.Current != null && CastleHats.Current.ReadyAfter > 0f, 8f);
            Check(CastleHats.Current != null && CastleHats.Current.OnOffer.Count() == 2, "its hats are on the table", $"{CastleHats.Current?.OnOffer.Count()}");
            var floor = Hits(Head, Head + Vector3.down * 3f);
            Check(floor != null && Mathf.Abs(Head.x) < 4f && Mathf.Abs(Head.z) < 4f, "the player stands in the room", $"{Head}, on {(floor != null ? floor.name : "nothing")}");
        }

        // ------------------------------------------------------------------------------------------------ 6 game over

        private static IEnumerator Death()
        {
            yield return ToStorage();
            if (Run == null) yield break;
            yield return ToFight(RoomPlan.Storage);
            yield return Until(() => LivingBugs() >= 1, 10f);
            string first = AdventureRun.Id;
            Game.GameStages.Fsm().SendEvent("GameOver");
            yield return Until(() => Run == null, 6f);
            yield return Until(() => State is "Walk Tuttorial" or "Move to Fairy", 40f);
            int left = Object.FindObjectsByType<CastleDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length + Object.FindObjectsByType<CastleShell>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Check(Run == null && left == 0, "a game over in Storage: the castle is gone", $"{left} parts left, {State}");
            Check(AdventureRun.Id != first && CastleRun.Road == "", "it's a new run at the first stage, with no road yet", $"road '{CastleRun.Road}', {AdventureRun.Dump()}");
            yield return For(1f);
            yield return ToStorage();
            Check(Run != null && Run.Door != null && Run.Door.Now == CastleDoor.State.Locked && !CastleRun.HasPiece(RoomPlan.Storage), "the next run's castle stands again, locked", Run != null ? Run.Door.Now.ToString() : "none");
            yield return ToFight(RoomPlan.Storage);
            Check(State == "Mini Enemy", "and plays", State);
        }

        private static IEnumerator Look()
        {
            yield return ToStorage();
            Shoot("look_locked", new Vector3(1.2f, 1.5f, 1.8f), 85f, 4f, 72f);
            Shoot("look_storage", new Vector3(-3f, 1.6f, -3f), 45f, 6f, 85f);
            // The hallway as it is: opened by hand.
            Run.Door.Unlock();
            Put(At(Run.Door, -1.2f));
            Face(Run.Door.transform.forward);
            yield return Until(() => Run.Door.Now == CastleDoor.State.Open, 3f);
            yield return For(2.5f);
            // How many lights reach each piece (a Quest takes 4).
            void Lit(string when)
            {
                var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.isActiveAndEnabled && l.type != LightType.Directional && l.intensity > 0f).ToList();
                var worst = Run.Hall.GetComponentsInChildren<MeshRenderer>().Select(r => (r, lights.Where(l => r.bounds.SqrDistance(l.transform.position) < l.range * l.range).ToList())).OrderByDescending(p => p.Item2.Count).First();
                Check(worst.Item2.Count <= 4, "at most 4 lights reach any piece of the hallway, " + when, $"{worst.Item2.Count} on {worst.r.name}: {string.Join(", ", worst.Item2.Select(l => $"{l.name} of {l.transform.parent?.name} i{l.intensity:0.0} r{l.range:0.0}"))}");
            }
            Lit("the door open");
            Shoot("look_hall_door", At(Run.Door, -2.4f) + Vector3.up * 1.6f, Run.Door.transform.eulerAngles.y, 3f, 75f);
            Shoot("look_hall", At(Run.Door, 0.6f) + Vector3.up * 1.6f, Run.Door.transform.eulerAngles.y, 3f, 78f);
            Shoot("look_hall_lantern", At(Run.Door, 1.4f, -0.8f) + Vector3.up * 1.6f, Run.Door.transform.eulerAngles.y + 60f, 0f, 65f);
            Put(At(Run.Door, 3.9f));
            yield return Until(() => Run.Door.Now == CastleDoor.State.Sealed, 4f);
            yield return For(1.5f);
            Lit("the player in its middle, the door shut");
            Shoot("look_hall_middle", Head + Vector3.up * 0.7f, Run.Door.transform.eulerAngles.y, 3f, 78f);
            Shoot("look_hall_end", At(Run.Entry, -3f) + Vector3.up * 1.6f, Run.Entry.transform.eulerAngles.y, 2f, 75f);
            Shoot("look_hall_back", At(Run.Entry, -1f) + Vector3.up * 1.6f, Run.Entry.transform.eulerAngles.y + 180f, 3f, 78f);
            Shoot("look_way_out", new Vector3(1.4f, 1.6f, 1.2f) + Run.Bedroom.transform.position, 150f, 3f, 75f);
        }

        // ------------------------------------------------------------------------------------------------ pictures

        /// <summary>A picture from a place in the room, into Exports/Tests/Castle.</summary>
        public static void Shoot(string name, Vector3 at, float yaw, float pitch, float view)
        {
            var go = new GameObject("Castle Test Camera");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.stereoTargetEye = StereoTargetEyeMask.None;
            cam.fieldOfView = view;
            cam.nearClipPlane = 0.03f;
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(pitch, yaw, 0f));
            var target = new RenderTexture(1200, 800, 24);
            cam.targetTexture = target;
            cam.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(1200, 800, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), picture.EncodeToJPG(88));
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(go);
        }
    }
}
