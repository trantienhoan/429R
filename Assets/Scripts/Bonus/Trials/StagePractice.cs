#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using Game.Dreamland;
using Game.Locomotion;
using Game.Runner;
using Game.Saving;
using HutongGames.PlayMaker;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.Bonus
{
    /// <summary>
    /// Plays one special stage straight from the start rooftop, outside the campaign, and brings the player back
    /// (docs/429-Special-Stages.md P2; Tools > 429 Game > Bonus > Practice, in Play mode). In the Editor only, and only on
    /// the practice save (Practice > Use The Practice Save) or a test profile: never on a real slot.
    /// - The stages are the campaign's own prefabs with the campaign's own settings; what they'd give is refused (Practice).
    /// - House rounds get a floor of their own far out (their field copied from the scene); the gate bonuses and the back road
    ///   bring their own. Each stage's own pick (heads, bows, snowballs) is the difficulty.
    /// - 0 health doesn't kill the player here (the PlayerHealth FSM's Dead transition is held): it ends the practice.
    /// - On the way out everything the stage made goes, and the campaign is compared with what it was: anything different
    ///   stops saving for good this session (Practice.Broken), said in the Console.
    /// </summary>
    public class StagePractice : MonoBehaviour
    {
        public enum Stage { TotemTower, Sparring, Whack, ShootingSlimes, SnowmanBridge, Bowling, BackRoad }
        public enum Phase { Outside, Entering, Playing, Leaving }

        public const string PracticeProfile = "_practice";
        public const string UseKey = "429.StagePractice.UseProfile";
        private static readonly string[] SafeProfiles = { PracticeProfile, "_claude_test", "_test_bot" };
        // (The Fairy still caged, or the story's idle state: nothing moves on by itself in either.)
        private static readonly string[] IdleStates = { "Move to Fairy", "Stage 1 - The Start" };
        private const string P = "Assets/Prefabs/";
        private static readonly Vector3 HouseAt = new(0f, 0f, 400f);

        public static StagePractice Instance { get; private set; }

        public Phase Now { get; private set; }
        public Stage Which { get; private set; }
        /// <summary>How the last one ended, and what was refused.</summary>
        public string LastResult { get; private set; } = "";
        /// <summary>What was different after the last one (empty: nothing).</summary>
        public string LastDifference { get; private set; } = "";
        public int Played { get; private set; }

        private XROrigin origin;
        private Coroutine flow, sub;
        private GameObject place;
        private Component running;
        private BackRoadRunner runner;
        private bool again, called, down;
        private Vector3 marker;
        private float markerYaw, healthWas;
        private string before;
        private readonly DreamSuspend asleep = new();
        private readonly HashSet<GameObject> there = new();
        private readonly List<(FsmTransition t, string to, FsmState state)> deaths = new();
        private readonly List<(Behaviour b, bool on)> rig = new();
        private (Vector3? spot, float yaw) fallWas;
        private bool darkWas;

        // The practice save: its own folder, picked before the start menu reads the slots.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void UsePracticeSave()
        {
            Instance = null;
            if (!EditorPrefs.GetBool(UseKey, false) || SaveManager.CurrentSlot != 0) return;
            SaveManager.Profile = PracticeProfile;
            Debug.Log("[Practice] The practice save is on: the real slots aren't read or written.");
        }

        public static StagePractice Find()
        {
            if (Instance == null) Instance = new GameObject("Stage Practice").AddComponent<StagePractice>();
            return Instance;
        }

        /// <summary>Why a stage can't be practised now; null when it can.</summary>
        public static string WhyNot()
        {
            if (!Application.isPlaying) return "press Play first";
            if (Practice.Broken != null) return "an earlier practice wasn't clean: " + Practice.Broken;
            if (!SaveManager.IsLoaded) return "pick a save slot first";
            if (!SafeProfiles.Contains(SaveManager.Profile)) return "this is a real save (turn on Practice > Use The Practice Save, then press Play)";
            if (Practice.On) return "one is on";
            string state = GameStages.ActiveState();
            var roof = Gates.GateExit.Global("Rooftop_Base");
            if (!IdleStates.Contains(state) || roof == null || !roof.activeInHierarchy) return "only on the quiet start rooftop (now: " + state + ")";
            if (DreamSession.IsAway) return "the player is in Dreamland";
            if (!Checkpoints.HasResumed || Menus.OpeningCutscene.IsPlaying || Menus.HealthWarning.IsShowing) return "the opening is on";
            if (Menus.PauseMenu.IsPaused || Menus.PauseMenu.IsHeld || Menus.PauseMenu.IsOpeningBlocked) return "a menu or notice is open";
            if (Checkpoints.IsDying || Enemies.BoxBomb.IsPlayerDown) return "the player is down";
            if (Gates.GateExit.Running) return "a gate is running";
            var fade = HeadsetFade.Find();
            if (fade != null && (fade.IsFading || fade.Alpha > 0.01f)) return "the view is fading";
            var road = FindAnyObjectByType<BackRoadRunner>();
            if (road != null && road.Now != BackRoadRunner.Phase.Waiting) return "the back road is open";
            return null;
        }

        public bool Go(Stage stage)
        {
            string why = WhyNot();
            if (why != null)
            {
                Debug.LogWarning("[Practice] Not now: " + why + ".");
                return false;
            }
            Which = stage;
            flow = StartCoroutine(Flow());
            return true;
        }

        /// <summary>Back to the rooftop now.</summary>
        public void Leave() => called = true;

        /// <summary>The same stage again from its start.</summary>
        public void Again()
        {
            if (Now != Phase.Playing) return;
            again = called = true;
        }

        private void Update()
        {
            if (Now != Phase.Playing || down) return;
            if (PlayerBoosts.TryGetHealth(out float health) && health <= 0f)
            {
                // Down: here it ends the practice, nothing else.
                down = called = true;
                PlayerBoosts.HealToFull();
            }
        }

        private void OnDestroy()
        {
            // The scene goes in the middle of it (Re-Dream, stopping Play): nothing was written.
            if (Now != Phase.Outside) Finish();
            if (Instance == this) Instance = null;
        }

        private IEnumerator Flow()
        {
            Now = Phase.Entering;
            SaveManager.Instance.SaveIfChanged();
            before = SaveManager.Instance.Snapshot();
            Practice.Begin();
            Menus.PauseMenu.BlockOpening(this);
            origin = FindAnyObjectByType<XROrigin>();
            PlayerBoosts.TryGetHealth(out healthWas);
            marker = Feet();
            markerYaw = DreamTravel.Yaw(origin.Camera.transform);
            fallWas = (FallOutOfWorld.ReturnSpot, FallOutOfWorld.ReturnYaw);
            DreamTravel.LetGo(origin);
            HoldDeath(true);
            // The first walk's dark (the Fairy still caged): off for the stage, back after it.
            darkWas = Game.Story.StoryDarkWalk.StepAside(0.3f);
            // No gloves on this save yet: the Fairy's first pair, only lent (bare fists do 1).
            if (!Gloves.Has && Gloves.Kinds != null) Gloves.Lend(Gloves.Find("Boxing"), this);
            // The start pumpkin's 5-minute boss, as for a visit to Dreamland.
            foreach (var fsm in FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                if (fsm.FsmName == "Wait and Transform") asleep.Off(fsm);
            foreach (var b in origin.GetComponentsInChildren<Behaviour>(true)) if (b != null) rig.Add((b, b.enabled));
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects()) there.Add(go);
            var holder = Holder();
            if (holder != null) foreach (Transform t in holder) there.Add(t.gameObject);
            var fade = HeadsetFade.Find();
            string how;
            do
            {
                again = called = down = false;
                bool own = Which is Stage.ShootingSlimes or Stage.SnowmanBridge or Stage.Bowling;   // (they fade and travel themselves)
                if (!own && fade != null)
                {
                    fade.FadeOut(0.4f);
                    yield return new WaitForSeconds(0.5f);
                }
                if (Game.Story.StoryDarkWalk.On) yield return Game.Story.StoryDarkWalk.Gone();
                string failed = null;
                try { failed = Make(); }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    failed = e.Message;
                }
                Menus.PauseMenu.AllowOpening(this);
                if (!own && fade != null) fade.FadeIn(0.5f);
                how = failed != null ? "couldn't start: " + failed : "";
                if (failed == null)
                {
                    Now = Phase.Playing;
                    Debug.Log($"[Practice] {Which}: on.");
                    while (!called && !Over()) yield return null;
                    how = down ? "down" : called ? (again ? "again" : "left") : "finished";
                }
                Now = Phase.Leaving;
                Menus.PauseMenu.BlockOpening(this);
                // Out: the view goes dark, all it made goes, the player is back where they stood.
                if (fade != null)
                {
                    fade.FadeOut(0.4f);
                    yield return new WaitForSeconds(0.5f);
                }
                Clear();
                yield return null;
                yield return null;
                DreamTravel.Place(origin, marker, markerYaw);
                yield return null;
                Played++;
                LastResult = $"{Which}: {how}; {Practice.Candies} candies eaten; refused " +
                             (Practice.Refused.Count > 0 ? string.Join(", ", Practice.Refused.Select(r => $"{r.Key} {r.Value}")) : "nothing");
                Debug.Log("[Practice] " + LastResult + ".");
            } while (again);
            Finish();
            yield return null;
            Menus.PauseMenu.AllowOpening(this);
            if (fade != null) fade.FadeIn(0.5f);
            Now = Phase.Outside;
            flow = null;
        }

        // Puts everything back and compares the campaign with what it was.
        private void Finish()
        {
            Clear();
            asleep.Restore();
            foreach (var (b, on) in rig)
                if (b != null && b.enabled != on) b.enabled = on;
            rig.Clear();
            there.Clear();
            HoldDeath(false);
            if (darkWas) Game.Story.StoryDarkWalk.Begin(0.3f);
            darkWas = false;
            Gloves.GiveBack(this, false);
            FallOutOfWorld.ReturnSpot = fallWas.spot;
            FallOutOfWorld.ReturnYaw = fallWas.yaw;
            WorldEdgeHold.Release(this);
            if (PlayerBoosts.TryGetHealth(out float health) && Mathf.Abs(health - healthWas) > 0.01f) PlayerBoosts.SetHealth(healthWas);
            LastDifference = "";
            if (SaveManager.Instance != null && before != null)
            {
                var a = before.Split('\n');
                var b = SaveManager.Instance.Snapshot().Split('\n');
                for (int i = 0; i < Mathf.Max(a.Length, b.Length) && LastDifference.Length < 400; i++)
                {
                    string x = i < a.Length ? a[i].Trim() : "-", y = i < b.Length ? b[i].Trim() : "-";
                    if (x != y) LastDifference += $"{x} -> {y}; ";
                }
            }
            before = null;
            if (LastDifference.Length > 0)
            {
                Practice.Break(LastDifference);
                Debug.LogError("[Practice] The campaign changed (" + LastDifference + "): nothing more is saved until the scene is loaded again.");
            }
            Practice.End();
            Now = Phase.Outside;
        }

        // ------------------------------------------------------------------------------------------------ the stages

        private string Make()
        {
            WorldEdgeHold.Hold(this);
            var ahead = Vector3.ProjectOnPlane(origin.Camera.transform.forward, Vector3.up).normalized;
            switch (Which)
            {
                case Stage.TotemTower: return House(P + "Bases/Bonus_Round.prefab", "--Bedroom--MiniGame--");
                case Stage.Sparring: return House(P + "Bonus/Sparring/Sparring_Round.prefab", null);
                case Stage.Whack: return House(P + "Bonus/Whack/Whack_Round.prefab", null);
                case Stage.ShootingSlimes:
                {
                    var from = Part<Game.PlayGround.CauldronDefence>(P + "PlayGround/Fire_Woods_n_Cauldron.prefab");
                    var stage = Value<ShootingSlimesStage>(from, "shootingSlimes");
                    if (stage == null) return "no Shooting Slimes on the pot";
                    running = ShootingSlimesStage.StartStage(stage, Spot(from, "shootingSlimesAt"), null, marker, marker + ahead * 2.5f);
                    return running != null ? null : "one is running";
                }
                case Stage.SnowmanBridge:
                {
                    var from = Part<Game.Gates.BoxingGate>(P + "Gates/Boxing_Gate.prefab");
                    var stage = Value<DarumaStage>(from, "snowmanBridge");
                    if (stage == null) return "no bridge on the boxing gate";
                    var bridge = Game.PlayGround.SpecialStage3Trigger.StartStage(stage, Spot(from, "bridgeAt"), null, 0.5f);
                    if (bridge == null) return "one is running";
                    bridge.BackWhenDone = true;
                    var so = new SerializedObject(from);
                    bridge.WinPieces = so.FindProperty("bridgePieces").intValue;
                    var pieces = so.FindProperty("piecePrefabs");
                    bridge.PieceLook = pieces.arraySize > 0 ? pieces.GetArrayElementAtIndex(0).objectReferenceValue as GameObject : null;
                    bridge.PieceEffect = so.FindProperty("puffEffect").objectReferenceValue as GameObject;
                    bridge.PieceSound = so.FindProperty("riseSound").objectReferenceValue as AudioClip;
                    running = bridge;
                    return null;
                }
                case Stage.Bowling:
                {
                    // The gate itself never wakes up (it's made under something switched off): only its bowling bonus runs, here.
                    place = new GameObject("Practice Gate");
                    place.SetActive(false);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + "BallValley/Ball_Valley.prefab");
                    var gate = prefab != null ? Instantiate(prefab, place.transform).GetComponentInChildren<Balls.BallValleyGate>(true) : null;
                    if (gate == null) return "no Ball Valley";
                    running = gate;
                    sub = StartCoroutine(Bowl(gate));
                    return null;
                }
                default:
                {
                    runner = FindObjectsByType<BackRoadRunner>(FindObjectsSortMode.None).FirstOrDefault(r => r.isActiveAndEnabled);
                    if (runner == null) return "no back road here";
                    var so = new SerializedObject(runner);
                    var start = runner.transform.TransformPoint(so.FindProperty("roadStart").vector3Value);
                    var outward = Vector3.ProjectOnPlane(runner.transform.TransformDirection(so.FindProperty("roadOutward").vector3Value), Vector3.up).normalized;
                    DreamTravel.Place(origin, start + outward * 1.5f, Quaternion.LookRotation(outward).eulerAngles.y);
                    if (!runner.StartPractice()) return "the back road won't open";
                    running = runner;
                    return null;
                }
            }
        }

        private bool bowled;

        private IEnumerator Bowl(Balls.BallValleyGate gate)
        {
            bowled = false;
            yield return gate.PracticeBowling(this);
            bowled = true;
        }

        private bool Over() => Which switch
        {
            Stage.ShootingSlimes => running == null,
            Stage.SnowmanBridge => running == null || ((DarumaStage)running).Finished,
            Stage.Bowling => bowled,
            Stage.BackRoad => running == null || runner.Now == BackRoadRunner.Phase.Caught,
            _ => running == null || ((IBonusGame)running).Finished,
        };

        // A house round on a floor far out, its field copied from the scene, with level-0 stats as Play Bonus Round gives it.
        private string House(string path, string field)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return "no " + path;
            place = new GameObject("Practice Room");
            place.transform.position = HouseAt;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Practice Floor";
            floor.transform.SetParent(place.transform, false);
            floor.transform.localScale = new Vector3(16f, 1f, 16f);
            floor.transform.localPosition = Vector3.down * 0.5f;
            floor.layer = LayerMask.NameToLayer("Teleport");
            var look = StageTrials.I.runner.greenGround;
            if (look != null && look.Length > 0 && look[0].materials.Length > 0) floor.GetComponent<MeshRenderer>().sharedMaterial = look[0].materials[0];
            var lamp = new GameObject("Practice Lamp").AddComponent<Light>();
            lamp.transform.SetParent(place.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 4.5f, -3f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.85f, 0.65f);
            lamp.range = 16f;
            lamp.intensity = 25f;
            if (field != null)
            {
                var from = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t => t.name == field && t.gameObject.scene == SceneManager.GetActiveScene());
                if (from == null) return "no " + field + " in the scene";
                var copy = Instantiate(from.gameObject, HouseAt, from.rotation, place.transform);
                copy.name = field;
                copy.SetActive(true);
            }
            running = Instantiate(prefab, HouseAt, Quaternion.identity, Holder()).GetComponentInChildren<IBonusGame>() as Component;
            if (running == null) return "no round in " + path;
            running.gameObject.AddComponent<Game.Leveling.SpecialStageStats>();
            DreamTravel.Place(origin, HouseAt + Vector3.back * 2f, 0f);
            FallOutOfWorld.ReturnSpot = HouseAt + Vector3.back * 2f;
            FallOutOfWorld.ReturnYaw = 0f;
            return null;
        }

        private void Clear()
        {
            if (sub != null) StopCoroutine(sub);
            StageLog.End("left");
            sub = null;
            if (origin != null) DreamTravel.LetGo(origin);
            if (Which == Stage.Bowling && running != null)
            {
                var gate = (Balls.BallValleyGate)running;
                if (gate.BowlingArena != null) Destroy(gate.BowlingArena);
                WorldEdgeHold.Release(gate);
                Game.PlayGround.BowlingRollAssist.HelpShare = 1f;
            }
            if (Which == Stage.BackRoad && runner != null) runner.EndPractice();
            else if (running != null) Destroy(Which is Stage.Bowling ? running.transform.root.gameObject : running.gameObject);
            running = null;
            runner = null;
            if (place != null) Destroy(place);
            place = null;
            GuardShield.Clear();
            // What the stage left: under the stages' holder, and at the top of the scene (loose props, bombers, candies).
            var holder = Holder();
            if (holder != null)
                foreach (Transform t in holder)
                    if (!there.Contains(t.gameObject)) Destroy(t.gameObject);
            if (there.Count == 0) return;
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (there.Contains(go) || go == gameObject || go.name == "Effect Pool" || go.GetComponent<DreamEntrance>() != null) continue;
                Destroy(go);
            }
        }

        // ------------------------------------------------------------------------------------------------ helpers

        // 0 health sends the PlayerHealth FSM to DEAD (coins, game over, checkpoints): held off here.
        private void HoldDeath(bool hold)
        {
            if (!hold)
            {
                foreach (var (t, to, state) in deaths)
                {
                    t.ToState = to;
                    t.ToFsmState = state;
                }
                deaths.Clear();
                return;
            }
            var fsm = origin.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "PlayerHealth");
            if (fsm == null) return;
            var start = fsm.Fsm.GetState(fsm.Fsm.StartState);
            foreach (var state in fsm.FsmStates)
                foreach (var t in state.Transitions)
                {
                    if (t.EventName != "Dead") continue;
                    deaths.Add((t, t.ToState, t.ToFsmState));
                    t.ToState = start.Name;
                    t.ToFsmState = start;
                }
        }

        private Vector3 Feet()
        {
            var head = origin.Camera.transform.position;
            return new Vector3(head.x, origin.transform.position.y, head.z);
        }

        private static Transform Holder()
        {
            var holder = FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            return holder != null && holder.Value != null ? holder.Value.transform : null;
        }

        private static T Part<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab.GetComponentInChildren<T>(true) : null;
        }

        private static T Value<T>(Object from, string field) where T : Object =>
            from != null ? new SerializedObject(from).FindProperty(field)?.objectReferenceValue as T : null;

        private static Vector3 Spot(Object from, string field) => new SerializedObject(from).FindProperty(field).vector3Value;
    }
}
#endif
