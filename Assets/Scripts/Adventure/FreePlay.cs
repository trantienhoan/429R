using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Bonus;
using Game.Combat;
using Game.Dreamland;
using Game.Locomotion;
using Game.Menus;
using Game.Runner;
using Game.Saving;
using HutongGames.PlayMaker;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Adventure
{
    /// <summary>
    /// Free Play at a gate (docs/429-Adventure-and-Gates.md §4): one game by itself, outside the campaign, as often as the
    /// player likes. Picked on the Gate Picker, from the quiet start rooftop only (nothing of an Adventure is left behind there).
    /// - One session owns it from the fade out to the player's return: Entering, Playing, Results, Leaving. Each try has its own
    ///   number, so nothing late from the try before reaches the next one.
    /// - Nothing counts: Practice is on the whole time (candies, EXP, unlocks, scores, achievements and the save file ask it
    ///   first), GAMESTAGES' road is held where it is, 0 health can't kill, and the player's health is topped up as they play.
    /// - Results: AGAIN, OTHER GAMES, HOME. The pause menu has the same two ways out while playing.
    /// - On the way home all a game made goes, what it changed on the rig is put back, and the campaign is compared with what
    ///   it was; a difference is an error in the log and holds the save file until the save is read again.
    /// </summary>
    public class FreePlay : MonoBehaviour
    {
        public enum Phase { Outside, Entering, Playing, Results, Leaving }

        // (The Fairy still caged, or the story's idle state: nothing moves on by itself in either.)
        private static readonly string[] IdleStates = { "Move to Fairy", "Stage 1 - The Start" };

        public static FreePlay Instance { get; private set; }
        /// <summary>A Free Play game is on (or on its way in or out).</summary>
        public static bool On => Instance != null && Instance.Now != Phase.Outside;

        public Phase Now { get; private set; }
        public AdventureSettings.Activity Which { get; private set; }
        public FreeGame Game_ { get; private set; }
        /// <summary>This try's number (for whatever must not touch the next one).</summary>
        public int Session { get; private set; }
        public XROrigin Origin { get; private set; }
        /// <summary>For tests: how the last try ended, what was refused, what differed in the campaign ("" = nothing).</summary>
        public string LastResult { get; private set; } = "";
        public string LastDifference { get; private set; } = "";
        public int Tries { get; private set; }

        private enum Next { None, Again, Other, Home }

        private Next next;
        private AdventureSettings.Activity nextActivity;
        private bool stop, leaveNow, changed;
        private bool earned;   // (this very round opened the way to Dreamland)
        private Vector3 marker;
        private float markerYaw, healthWas;
        private string before;
        private readonly DreamSuspend asleep = new();
        private readonly FreePlayAside aside = new();
        private readonly HashSet<GameObject> there = new();
        private readonly List<(FsmTransition t, string to, FsmState state)> deaths = new();
        private readonly List<(FsmFloat kept, float value)> bars = new();
        private readonly List<(Behaviour b, bool on)> rig = new();
        private readonly List<(FsmBool b, bool was)> flags = new();
        private readonly List<(GameObject go, bool was)> managers = new();
        private FsmState heldState;
        private FsmTransition[] heldRoads;
        private (Vector3? spot, float yaw) fallWas;
        private bool darkWas;
        private PauseMenu menu;
        private Button homeButton, otherButton;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        /// <summary>Why no Free Play game can start now; null when one can.</summary>
        public static string WhyNot()
        {
            if (!AdventureSettings.On) return "it's switched off";
            if (Practice.Broken != null) return "an earlier game wasn't clean: " + Practice.Broken;
            if (!SaveManager.IsLoaded) return "no save slot is picked";
            if (On || Practice.On) return "one is on";
            if (Game.FaceWorkshop.FaceBout.Running != null) return "a Face Workshop fight is on";
            string state = GameStages.ActiveState();
            var roof = Gates.GateExit.Global("Rooftop_Base");
            if (!IdleStates.Contains(state) || roof == null || !roof.activeInHierarchy) return "only from the quiet start rooftop (now: " + state + ")";
            if (DreamSession.IsAway) return "the player is in Dreamland";
            if (!Checkpoints.HasResumed || OpeningCutscene.IsPlaying || HealthWarning.IsShowing) return "the opening is on";
            if (Checkpoints.IsDying || Enemies.BoxBomb.IsPlayerDown) return "the player is down";
            if (Gates.GateExit.Running) return "a gate is running";
            var fade = HeadsetFade.Find();
            if (fade != null && (fade.IsFading || fade.Alpha > 0.01f)) return "the view is fading";
            var road = FindAnyObjectByType<BackRoadRunner>();
            if (road != null && road.Now != BackRoadRunner.Phase.Waiting) return "the back road is open";
            return null;
        }

        /// <summary>Starts a game. Home: where the player comes back to (outside any trigger), facing Yaw.</summary>
        public static bool Go(AdventureSettings.Activity activity, Vector3 home, float yaw)
        {
            string why = activity == null ? "no game" : Arsenal.WhyNot(activity) ?? WhyNot();
            if (why != null)
            {
                Debug.LogWarning("[Free Play] Not now: " + why + ".");
                return false;
            }
            var play = new GameObject("Free Play").AddComponent<FreePlay>();
            Instance = play;
            play.marker = home;
            play.markerYaw = yaw;
            play.Which = activity;
            play.StartCoroutine(play.Flow());
            return true;
        }

        /// <summary>Ends the game now (the pause menu, tests): again, the other games, or home.</summary>
        public void Leave()
        {
            leaveNow = true;
            Choose(Next.Home);
        }
        public void Again() => Choose(Next.Again);
        public void Other() => Choose(Next.Other);

        private void Choose(Next what)
        {
            if (Now is not (Phase.Playing or Phase.Results) || next != Next.None) return;
            next = what;
            stop = true;
        }

        private void Awake() => PauseMenu.PauseChanged += OnPause;

        private void OnDestroy()
        {
            PauseMenu.PauseChanged -= OnPause;
            if (homeButton != null) Destroy(homeButton.gameObject);
            if (otherButton != null) Destroy(otherButton.gameObject);
            // The scene goes in the middle of it (Re-Dream, stopping Play): nothing was written.
            if (Now != Phase.Outside) Finish();
            PauseMenu.AllowOpening(this);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Now is not (Phase.Playing or Phase.Results)) return;
            // Harmless: hits show and sound as ever, and take nothing for good.
            if (PlayerBoosts.TryGetHealth(out float health) && health < healthWas) PlayerBoosts.SetHealth(healthWas);
            // (Not while it's being left: a game's own first board would push the list of other games away.)
            if (Now == Phase.Playing && !stop) Game_?.Tick();
            aside.Tick();
        }

        // ------------------------------------------------------------------------------------------------ the session

        private IEnumerator Flow()
        {
            Now = Phase.Entering;
            PauseMenu.BlockOpening(this);
            Origin = FindAnyObjectByType<XROrigin>();
            var fade = HeadsetFade.Find();
            Enter();
            while (Which != null)
            {
                Session++;
                next = Next.None;
                stop = false;
                Falls(false);
                Game_ = FreeGame.Make(Which);
                bool own = Game_.OwnTravel;   // (it fades and travels itself, from where the player stands)
                if (own)
                {
                    DreamTravel.Place(Origin, marker, markerYaw);
                    if (fade != null && fade.Alpha > 0.01f) fade.FadeIn(0.4f);
                }
                else if (fade != null && fade.Alpha < 0.99f)
                {
                    fade.FadeOut(0.4f);
                    yield return new WaitForSeconds(0.5f);
                }
                // (Else it paints over the light the game sets, and the game would keep a dimmed one as the rooftop's.)
                if (Game.Story.StoryDarkWalk.On) yield return Game.Story.StoryDarkWalk.Gone();
                if (Game_.NeedsMiddle) aside.Hide(OnTheRoof());
                string failed;
                try { failed = Game_.Begin(this); }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    failed = e.Message;
                }
                if (failed == null) yield return Game_.Settle();
                PauseMenu.AllowOpening(this);
                if (!own && fade != null) fade.FadeIn(0.5f);
                string how;
                if (failed != null) how = "couldn't start: " + failed;
                else
                {
                    Now = Phase.Playing;
                    Falls(true);
                    Debug.Log($"[Free Play] {Which.id}: on (try {Session}).");
                    while (!stop && !Game_.Over) yield return null;
                    how = stop ? "left" : "finished";
                    // (Before anything else is asked of it: a round that really ran out counts, won or lost.)
                    earned = Game_.PlayedOut && FreePlayBests.FinishGate(Which);
                    // A game played to its end (or one without an end, left): its results, and what next.
                    if (stop && next == Next.Home && Game_.Endless && !leaveNow)
                    {
                        stop = false;
                        next = Next.None;
                    }
                    if (!stop) yield return Results();
                }
                if (failed != null)
                {
                    Debug.LogError($"[Free Play] {Which.id} {how}.");
                    next = Next.Home;
                }
                if (next == Next.Other)
                {
                    if (Game_.Switch != null) nextActivity = Game_.Switch;
                    else yield return PickOther();
                }
                if (next == Next.Again && !changed) Game_.OnAgain();
                changed = false;

                Now = Phase.Leaving;
                PauseMenu.BlockOpening(this);
                if (fade != null)
                {
                    fade.FadeOut(0.4f);
                    yield return new WaitForSeconds(0.5f);
                }
                Falls(false);
                int score = Game_.Score;   // (before its round goes)
                try { Game_.End(); }
                catch (Exception e) { Debug.LogException(e); }
                Clear();
                aside.Show();
                yield return null;
                yield return null;
                Tries++;
                LastResult = $"{Which.id}: {how}; score {score}; refused " +
                             (Practice.Refused.Count > 0 ? string.Join(", ", Practice.Refused.Select(r => $"{r.Key} {r.Value}")) : "nothing");
                Debug.Log("[Free Play] " + LastResult + ".");
                Game_ = null;
                if (next == Next.Other && nextActivity != null) Which = nextActivity;
                else if (next != Next.Again) Which = null;
            }
            DreamTravel.Place(Origin, marker, markerYaw);
            yield return null;
            Finish();
            yield return null;
            PauseMenu.AllowOpening(this);
            if (fade != null) fade.FadeIn(0.5f);
            Destroy(gameObject);
        }

        private IEnumerator Results()
        {
            Now = Phase.Results;
            string line = Game_.Line;
            bool arsenal = Arsenal.Open;
            string best = FreePlayBests.Note(Which, Game_.BestKey, Game_.Score, Game_.Scored, (Game_ as ICountsForMedal)?.MedalCount);
            if (best.Length > 0) line += "\n" + best;
            // (This very medal was the second one: said once, and nothing starts by itself.)
            if (!arsenal && Arsenal.Open)
            {
                line += "\n" + Arsenal.Unlocked;
                Debug.Log("[Free Play] The Knight's Arsenal is open.");
            }
            if (earned && DreamSettings.Instance.InThisBuild && DreamSettings.Instance.requireAllGates) line += "\n<color=#FFD54A>" + DreamSession.Earned + "</color>";
            earned = false;
            yield return new WaitForSeconds(Game_.ResultsAfter);
            while (PauseMenu.IsPaused) yield return null;
            if (stop) yield break;
            var choices = new List<ChoiceBoard.Choice> { new() { id = "again", title = "AGAIN", line = Game_.AgainLine ?? Which.time, model = Which.model } };
            if (Game_.Extra != null) choices.Add(new ChoiceBoard.Choice { id = "extra", title = Game_.Extra, small = true });
            choices.Add(new ChoiceBoard.Choice { id = "other", title = Game_.Switch != null ? "SWITCH WEAPON" : "OTHER GAMES", small = true });
            choices.Add(new ChoiceBoard.Choice { id = "home", title = "HOME", small = true });
            string ranks = null;
            if (Game_ is WinterValleyGame valley)
                ranks = FreePlayBests.WinterRanks(valley.RankingKey, valley.RankingMode, valley.RankingFastest);
            else if (Game_ is SnowBowlingGame bowling)
                ranks = FreePlayBests.WinterRanks(bowling.BestKey, bowling.RankingMode, false);
            if (ranks != null)
            {
                choices.Insert(0, new ChoiceBoard.Choice { id = "ranks", title = "TOP 3", small = true });
                // Reserve enough space for either view, without rebuilding the coin receipt.
                while (line.Split('\n').Length < ranks.Split('\n').Length) line += "\n ";
            }
            bool ranking = false;
            ChoiceBoard board = null;
            board = ChoiceBoard.Open(Which.title, line, choices, id =>
            {
                if (id == "ranks")
                {
                    ranking = !ranking;
                    board.Say(ranking ? ranks : line);
                    board.Allow("ranks", true, ranking ? "RESULTS" : "TOP 3");
                    return false;
                }
                if (id == "extra") Changed();
                else Choose(id == "again" ? Next.Again : id == "other" ? Next.Other : Next.Home);
                return true;
            });
            GatePicker.Light(board);
            GateLobby.Open(Which.gate, board, "BANG IT: AGAIN", () => Choose(Next.Again));
            while (!stop) yield return null;
            if (board != null) board.Close();
        }

        /// <summary>The results' own button (or a game's, while it's played): another try with something changed (its level picked
        /// again, other terms). While it's played the game has made its change itself.</summary>
        public void Changed()
        {
            if (Now == Phase.Results) Game_.OnExtra();
            changed = true;
            Choose(Next.Again);
        }

        // The gate's other games, picked where the player stands; nothing picked: home.
        private IEnumerator PickOther()
        {
            nextActivity = null;
            bool done = false;
            GatePicker.OtherGames(Which.gate, a =>
            {
                nextActivity = a;
                done = true;
            });
            while (!done && GatePicker.IsOpen) yield return null;
            if (nextActivity == null) next = Next.Home;
        }

        // ------------------------------------------------------------------------------------------------ in and out

        private void Enter()
        {
            // The campaign as it is now goes to its file first; then nothing more is written till this is over.
            SaveManager.Instance.SaveIfChanged();
            before = SaveManager.Instance.Snapshot();
            FreePlayBests.SettleGates();
            Practice.Begin();
            PlayerBoosts.TryGetHealth(out healthWas);
            fallWas = (FallOutOfWorld.ReturnSpot, FallOutOfWorld.ReturnYaw);
            DreamTravel.LetGo(Origin);
            HoldRoad(true);
            HoldDeath(true);
            // The first walk's dark (the Fairy still caged): off meanwhile, back after it. A later run's light still coming up too.
            darkWas = Game.Story.StoryDarkWalk.StepAside(0.3f);
            // No gloves on this save yet: the Fairy's first pair, only lent (bare fists do 1).
            if (!Gloves.Has && Gloves.Kinds != null) Gloves.Lend(Gloves.Find("Boxing"), this);
            // The start pumpkin's 5-minute boss, as for a visit to Dreamland.
            foreach (var fsm in FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                if (fsm.FsmName == "Wait and Transform") asleep.Off(fsm);
            foreach (var b in Origin.GetComponentsInChildren<Behaviour>(true)) if (b != null) rig.Add((b, b.enabled));
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects()) there.Add(go);
            var holder = Holder();
            if (holder != null) foreach (Transform t in holder) there.Add(t.gameObject);
            WorldEdgeHold.Hold(this);
        }

        // Puts everything back and compares the campaign with what it was.
        private void Finish()
        {
            if (Now == Phase.Outside) return;
            if (Game_ != null)
            {
                try { Game_.End(); }
                catch (Exception e) { Debug.LogException(e); }
                Game_ = null;
            }
            Clear();
            aside.Show();
            asleep.Restore();
            foreach (var (b, on) in rig)
                if (b != null && b.enabled != on) b.enabled = on;
            rig.Clear();
            there.Clear();
            Falls(true);
            HoldDeath(false);
            HoldRoad(false);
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
            LastSeen = (LastResult, LastDifference, Tries);
            if (LastDifference.Length > 0)
            {
                Practice.Break(LastDifference);
                Debug.LogError("[Free Play] The campaign changed (" + LastDifference + "): nothing more is saved until the scene is loaded again.");
            }
            Practice.End();
            Now = Phase.Outside;
        }

        /// <summary>The last session's result, difference and number of tries (it's gone by then).</summary>
        public static (string result, string difference, int tries) LastSeen { get; private set; } = ("", "", 0);

        /// <summary>It was here before this visit (the rooftop, its furniture, the managers): never a game's to clear.</summary>
        public bool WasThere(GameObject go) => there.Contains(go);

        // What a try left: under the stages' holder, and at the top of the scene (loose props, bombers, candies).
        private void Clear()
        {
            StageLog.End("left");
            if (ChoiceBoard.Current != null) ChoiceBoard.Current.Close();
            if (Origin != null) DreamTravel.LetGo(Origin);
            GuardShield.Clear();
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

        // No floor under the player for a moment, between two places: that's no fall.
        private void Falls(bool count)
        {
            var falls = Origin != null ? Origin.GetComponent<FallOutOfWorld>() : null;
            if (falls != null) falls.Off = !count;
        }

        // GAMESTAGES stays where it is, whatever a game sets: the state it waits in has no way out till the player is home,
        // and its bools are then what they were (a gear seed or Pumpkin_0 taken in a game must not start a run).
        private void HoldRoad(bool hold)
        {
            if (!hold)
            {
                foreach (var (b, was) in flags) b.Value = was;
                flags.Clear();
                foreach (var (go, was) in managers)
                    if (go != null && go.activeSelf != was) go.SetActive(was);
                managers.Clear();
                if (heldState != null) heldState.Transitions = heldRoads;
                heldState = null;
                return;
            }
            var stages = GameStages.Fsm();
            if (stages == null) return;
            foreach (var b in stages.FsmVariables.BoolVariables) flags.Add((b, b.Value));
            // (The rooms' bug nests and the like: none of them wakes for a game.)
            foreach (Transform t in stages.transform.parent) managers.Add((t.gameObject, t.gameObject.activeSelf));
            heldState = stages.Fsm.ActiveState;
            if (heldState == null) return;
            heldRoads = heldState.Transitions;
            heldState.Transitions = Array.Empty<FsmTransition>();
        }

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
                foreach (var (kept, value) in bars) kept.Value = value;
                bars.Clear();
                return;
            }
            var fsm = Origin.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "PlayerHealth");
            if (fsm == null) return;
            // (Its bar's own numbers, worked out at each hit: as they were after it.)
            foreach (var f in fsm.FsmVariables.FloatVariables)
                if (f.Name is "HealthNormalized" or "SliderValue") bars.Add((f, f.Value));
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

        // The start rooftop and what stands on it by itself (its boxes and chairs, the painting booth, the way into Dreamland).
        private IEnumerable<Transform> OnTheRoof()
        {
            var holder = Holder();
            if (holder != null)
                foreach (Transform t in holder) yield return t;
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.GetComponent<DreamEntrance>() != null || go.GetComponent<Game.FaceWorkshop.FaceBooth>() != null || go.GetComponent<OncePerInstall>() != null ||
                    go.name.EndsWith("(Clone)") && go.GetComponentInChildren<Collider>(true) != null && go.transform.position.sqrMagnitude < 900f) yield return go.transform;
        }

        /// <summary>DRAW YOUR OPPONENT: only the way there. The painting booth stands on the same rooftop and has its own fight.</summary>
        public static void VisitWorkshop()
        {
            var booth = FindAnyObjectByType<Game.FaceWorkshop.FaceBooth>();
            var origin = FindAnyObjectByType<XROrigin>();
            if (booth == null || origin == null) return;
            var runner = new GameObject("To The Painting Booth").AddComponent<Walk>();
            var ahead = Vector3.ProjectOnPlane(booth.transform.forward, Vector3.up).normalized;
            runner.StartCoroutine(runner.Go(origin, booth.transform.position - ahead * 0.75f, Quaternion.LookRotation(ahead).eulerAngles.y));
        }

        private class Walk : MonoBehaviour
        {
            public IEnumerator Go(XROrigin origin, Vector3 to, float yaw)
            {
                var fade = HeadsetFade.Find();
                if (fade != null)
                {
                    fade.FadeOut(0.3f);
                    yield return new WaitForSeconds(0.4f);
                }
                DreamTravel.Place(origin, to, yaw);
                yield return null;
                if (fade != null) fade.FadeIn(0.4f);
                Destroy(gameObject);
            }
        }

        public static Transform Holder()
        {
            var holder = FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
            return holder != null && holder.Value != null ? holder.Value.transform : null;
        }

        // ------------------------------------------------------------------------------------------------ the pause menu

        private void OnPause()
        {
            bool show = PauseMenu.IsPaused && Now == Phase.Playing;
            if (show && homeButton == null)
            {
                menu = FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
                if (menu != null)
                {
                    homeButton = menu.ExtraButton("Leave the Game", new Color(0.8f, 0.3f, 0.25f, 1f), () => FromMenu(Next.Home));
                    otherButton = menu.ExtraButton("Other Games", new Color(0.25f, 0.5f, 0.75f, 1f), () => FromMenu(Next.Other));
                    if (otherButton != null) ((RectTransform)otherButton.transform).anchoredPosition = new Vector2(0f, -84f);
                }
            }
            if (homeButton != null) homeButton.gameObject.SetActive(show);
            if (otherButton == null) return;
            otherButton.gameObject.SetActive(show);
            var words = show ? otherButton.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
            if (words != null) words.text = Game_ != null && Game_.Switch != null ? "Switch Weapon" : "Other Games";
        }

        private void FromMenu(Next what)
        {
            if (menu != null) menu.Resume();
            Choose(what);
        }
    }
}
