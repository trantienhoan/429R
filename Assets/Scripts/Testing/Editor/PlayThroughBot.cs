using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Game.Combat;
using HutongGames.PlayMaker;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Game.EditorTools.Testing
{
    /// <summary>
    /// User 2026-11-26: "I want to create a bot for testing, play through like a human, check in with all the stage in
    /// GameStages so stuffs can be clean after each room."
    /// Tools > 429 Game > Test > Play-Through Bot > Start: enters Play, starts a NEW game in its own save folder
    /// (Saves/_test_bot; the three real slots are never read or written; the folder is deleted at the end) and plays
    /// the main path like a player: it WALKS (Character Controller, walls block it; stuck = a teleport, as the VR
    /// player would), walks INTO what a player touches (the Fairy, chase pumpkins, skulls, seeds), lifts the magic hats,
    /// PUNCHES what a player punches (the player's own hit: Enemy Hit Damage's player blast, so EXP, reactions and
    /// deaths are the real ones), stands on the Paint Bees ring, closes notices. God mode is on (it can't die).
    /// What it CHECKS:
    /// - every GAMESTAGES state it passes (time in it, what moved it on) and which states it never saw;
    /// - after each room (its clean-up stage: Clean ..., clean ..., Destroy PlayGroundZ..., Game Over, with the purple
    ///   hole) what is LEFT OVER: everything that room made that is still there (enemies, props, pieces, pickups...);
    /// - stalls (no stage change for a long time; then it uses a shortcut and says so) and every Console warning/error.
    /// THE GATES (retired 2026-12-25, no longer run; user 2026-11-26: "test all main game and 3 gates, take some pictures along the way"): after the main
    /// game's ending it jumps to each gate as the gate tests do (GAMESTAGES "Clean for Path N") and plays it until the
    /// rooftop's whack starts; a gate's own test buttons are used only after a stall, and said in the report.
    /// PICTURES: from the player's eyes (a copy of the main camera), 2.5 s into every stage and every 40 s in a long one
    /// (6 a stage at most), into Exports/Tests/PlayThroughBot_[date]/. The bot turns to face what it walks to.
    /// THE SHORTER ADVENTURE (2026-12-23, docs/429-Adventure-and-Gates.md): it answers the choice boards (bonus rounds played or
    /// skipped, PLANT THE SEED...). ACCEPTANCE RUN: no shortcut at all in the main game and from the rooftop on; stuck for
    /// Strict Stall Seconds in one state = the run FAILED there. Its gates go on to the tree, the boss and the ending (a
    /// gate's own test buttons are still used inside the gate, and said).
    /// START (LIKE A PERSON) (user 2026-12-25): the same run with real fists, health and deaths; see PlayThroughBot.Person.cs.
    /// Report: Exports/Tests/PlayThroughBot_[date].md (+ _log.txt). Stop: Tools > 429 Game > Test > Play-Through Bot > Stop
    /// (or leave Play). Editor only; nothing of it goes in a build.
    /// </summary>
    public static partial class PlayThroughBot
    {
        // (Another test may ask for its own throwaway folder: only names that start with "_", never a real one.)
        private const string PrefProfile = "429.PlayThroughBot.Profile";
        private static string Profile
        {
            get
            {
                string asked = SessionState.GetString(PrefProfile, "");
                return asked.StartsWith("_") ? asked : "_test_bot";
            }
        }
        private const string PrefRunning = "429.PlayThroughBot.Pending";
        private const string PrefRan = "429.PlayThroughBot.Ran";
        private const string PrefGatesOnly = "429.PlayThroughBot.GatesOnly";
        private const string PrefMainOnly = "429.PlayThroughBot.MainOnly";
        private const string PrefStrict = "429.PlayThroughBot.Strict";
        private const string PrefBoards = "429.PlayThroughBot.Boards";
        private const float StrictStallSeconds = 720f;
        private const string ReportFolder = "Exports/Tests";
        private const float WalkSpeed = 1.6f;
        private const float PunchEvery = 0.35f;
        private const float PunchDamage = 5f;
        // Punches as strong as a player's (user 2026-12-08: "play as how a normal human may play"): 1, every third one a
        // hard punch (2), whatever the enemy's Toughness (the whole-number damage rule). Off = the old 5-damage blasts.
        private const bool HumanPunches = true;
        // A player's health with no level-ups: what the god-mode bot's hurts would have done to one (Player damage).
        private const float PlayerStartHealth = 120f;
        private const float StallSeconds = 150f;
        private const float MaxMinutes = 120f;

        private static Runner runner;

        [MenuItem("Tools/429 Game/Test/Play-Through Bot/Start")]
        public static void StartBot()
        {
            if (runner != null)
            {
                Debug.Log("[Bot] already running.");
                return;
            }
            if (!EditorApplication.isPlaying)
            {
                SessionState.SetBool(PrefRunning, true);
                EditorApplication.isPlaying = true;
                return;
            }
            Begin();
        }

        // User 2026-12-08: "Do the main game only, but do it full": ends at the main game's ending, no gates.
        [MenuItem("Tools/429 Game/Test/Play-Through Bot/Start (Main Game Only)")]
        public static void StartMainOnly()
        {
            SessionState.SetBool(PrefMainOnly, true);
            StartBot();
        }

        [MenuItem("Tools/429 Game/Test/Play-Through Bot/Acceptance: Main Game, Bonuses Skipped")]
        public static void AcceptSkipped() => Accept("take", true, false);

        [MenuItem("Tools/429 Game/Test/Play-Through Bot/Acceptance: Main Game, Bonuses Played")]
        public static void AcceptPlayed() => Accept("play", true, false);

        private static void Accept(string boards, bool main, bool gates)
        {
            SessionState.SetBool(PrefStrict, true);
            SessionState.SetString(PrefBoards, boards);
            SessionState.SetBool(PrefMainOnly, main);
            SessionState.SetBool(PrefGatesOnly, gates);
            StartBot();
        }

        [MenuItem("Tools/429 Game/Test/Play-Through Bot/Stop")]
        public static void StopBot()
        {
            SessionState.SetBool(PrefRunning, false);
            if (runner != null) runner.Finish("stopped from the menu");
        }

        [MenuItem("Tools/429 Game/Test/Play-Through Bot/Stop", true)]
        private static bool CanStop() => runner != null;

        /// <summary>Is the bot playing right now.</summary>
        public static bool Running => runner != null;

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PrefRunning, false))
                {
                    SessionState.SetBool(PrefRunning, false);
                    Begin();
                }
                if (change == PlayModeStateChange.ExitingPlayMode && runner != null) runner.Finish("Play mode ended");
                // The game saves on after a finished run (back at the start): the bot's folder goes once Play is over.
                if (change == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(PrefRan, false))
                {
                    SessionState.SetBool(PrefRan, false);
                    DeleteBotSaves();
                }
            };
        }

        private static void DeleteBotSaves()
        {
            string dir = Path.Combine(Application.persistentDataPath, "Saves", Profile);
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
            catch (Exception e) { Debug.LogWarning("[Bot] couldn't delete " + dir + ": " + e.Message); }
        }

        private static void Begin()
        {
            SessionState.SetBool(PrefRan, true);
            // The old gate challenges are retired (owner, 2026-12-25): the main game only. The six games of the gates and the
            // Back Road have a bench of their own (docs/429-all-gates-progress.md).
            bool gatesOnly = false, mainOnly = true;
            SessionState.SetBool(PrefGatesOnly, false);
            SessionState.SetBool(PrefMainOnly, false);
            runner = new Runner(gatesOnly, mainOnly, SessionState.GetBool(PrefStrict, false), SessionState.GetString(PrefBoards, "play"),
                SessionState.GetBool(PrefPerson, false));
            SessionState.SetBool(PrefPerson, false);
            SessionState.SetBool(PrefStrict, false);
            SessionState.SetString(PrefBoards, "play");
            EditorApplication.update += runner.Tick;
        }

        // ------------------------------------------------------------------------------------------------------------

        private sealed partial class Runner
        {
            private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            private readonly string stamp = DateTime.Now.ToString("yyyy-MM-dd_HHmm");
            private readonly StringBuilder log = new();
            private readonly float startReal = Time.realtimeSinceStartup;
            private int boot;
            private float bootAt;

            // GAMESTAGES
            private PlayMakerFSM gs;
            private string state;
            private float stateSince;
            private string movedBy;
            private readonly List<(string name, float seconds, string by)> stages = new();
            private readonly HashSet<string> seen = new();
            private string[] allStates = Array.Empty<string>();
            private bool sawEnding;
            private bool done;
            // Gates: 0 = the main game; 1-3 = gate N, played after the main game's ending.
            private int gate;
            private float gateStartReal;
            private readonly List<string> gateResults = new();
            private int stallHooks;
            private int gateShortcuts;
            // Pictures
            private string picDir;
            private int shotNo;
            private int shotsThisStage;
            private float nextShot = -1f;
            private Unity.XR.CoreUtils.XROrigin xr;

            // Player
            private GameObject origin;
            private CharacterController cc;
            private Collider body;
            private FsmFloat hp;
            private float lastTickReal;
            private float nextSave;

            // Moving
            private Vector3 goal;
            private bool hasGoal;
            private string goalWhat;
            private Vector3 lastPos;
            private float stuckSince = -1f;
            private float nextPunch;
            private float walked;
            private int teleports, punches, touches, lifts, shortcuts;
            private readonly Dictionary<int, float> touchedAt = new();
            private readonly HashSet<int> liftedHats = new();
            private readonly Dictionary<int, float> giveUpUntil = new();
            private int teleportsAtGoal;
            private string lastAction;
            private float lastActionAt = -100f;
            // What to forget when the bot can't reach its goal (set by the one asking).
            private Action giveUp;

            // Rooms and leftovers: a room ends with a clean-up stage ("Clean ...", "clean ...", "Destroy PlayGroundZ...",
            // "Game Over"). CurrentlySpawnedStuffs itself is only made again at Game Over, the ending and the gates.
            private readonly HashSet<int> staticObjects = new();
            private GameObject stuff;
            private int room = 1;
            private string cleaning;
            private readonly List<string> roomStages = new();
            private readonly HashSet<string> checkStages = new();
            private string roomStartedIn;
            private readonly Dictionary<int, (string name, string stage)> bornIn = new();
            private readonly List<string> roomReports = new();
            private readonly List<string> endLeaks = new();

            // Console
            private readonly Dictionary<string, int> console = new();
            private readonly Dictionary<string, string> consoleWhere = new();

            private readonly bool gatesOnly;
            private readonly bool mainOnly;
            // The next gate to jump to once a fresh run has started (after Restart Loop); 0 = none waiting.
            private int gatePending;

            // Player damage: what hurt the (god-mode) player, by stage, and a 120-health player fed the same hurts and
            // heals ("downs" = times they'd have reached 0; each one starts again at full health, like a revive).
            private float lastHp = -1f;
            private float simHp = PlayerStartHealth;
            private float hurtTotal, healTotal;
            private int downs, punchNo;
            private readonly Dictionary<string, float> hurtIn = new();
            private readonly List<string> downsAt = new();

            // An acceptance run: no shortcuts; how it answers the bonus offers.
            private readonly bool strict;
            private readonly string boards;
            // In an acceptance run a gate goes on past the rooftop to the ending.
            private bool onRooftop;
            private float enteredAt;
            private float nextAnswer;
            private readonly List<string> answers = new();

            public Runner(bool gatesOnly, bool mainOnly, bool strict, string boards, bool person)
            {
                this.person = person;
                this.strict = strict;
                this.boards = boards;
                this.gatesOnly = gatesOnly;
                this.mainOnly = mainOnly;
                Application.logMessageReceived += OnLog;
                Note("bot started (profile " + Profile + ")" + (person ? ", like a person" : ""));
                if (person) PersonBegin();
            }

            // ---------- the loop ----------

            public void Tick()
            {
                if (done) return;
                if (!EditorApplication.isPlaying)
                {
                    Finish("Play mode ended");
                    return;
                }
                float now = Time.realtimeSinceStartup;
                float dt = Mathf.Clamp(now - lastTickReal, 0f, 0.1f) * Mathf.Max(Time.timeScale, 0f);
                lastTickReal = now;
                try
                {
                    if (boot < 4)
                    {
                        Boot(now);
                        return;
                    }
                    if (now - startReal > MaxMinutes * 60f)
                    {
                        Finish($"time limit ({MaxMinutes} min)");
                        return;
                    }
                    if (now >= nextSave)
                    {
                        nextSave = now + 30f;
                        Directory.CreateDirectory(ReportFolder);
                        File.WriteAllText(Path.Combine(ReportFolder, $"PlayThroughBot_{stamp}_log.txt"), log.ToString());
                    }
                    if (person) PersonKeep(); else KeepAlive();
                    if (Time.frameCount % 60 == 0) valleyHere = gate > 0 && Object.FindAnyObjectByType<Balls.BallValleyGate>() != null;
                    WatchStage();
                    WatchRooms();
                    if (done) return;
                    if (nextShot > 0f && Time.time >= nextShot && shotsThisStage < (person ? 12 : 6))
                    {
                        shotsThisStage++;
                        nextShot = Time.time + (person ? 25f : 40f);
                        Snap(state);
                    }
                    if (Time.timeScale == 0f) return;
                    if (person) { PersonAct(dt); return; }
                    Fall(dt);
                    Act(dt);
                }
                catch (Exception e)
                {
                    Note("BOT ERROR " + e.GetType().Name + ": " + e.Message + " @ " + FirstLine(e.StackTrace));
                }
            }

            // A new game in the bot's own save folder.
            private static void SkipOpening()
            {
                var cut = Object.FindAnyObjectByType<Game.Menus.OpeningCutscene>();
                var skip = typeof(Game.Menus.OpeningCutscene).GetField("skipping", Any);
                if (cut == null || skip == null || (bool)skip.GetValue(cut)) return;
                skip.SetValue(cut, true);
                cut.StopAllCoroutines();
                var skipOut = typeof(Game.Menus.OpeningCutscene).GetMethod("SkipOut", Any);
                if (skipOut != null) cut.StartCoroutine((System.Collections.IEnumerator)skipOut.Invoke(cut, null));
            }

            // A new game in the bot's own save folder.
            private void Boot(float now)
            {
                switch (boot)
                {
                    case 0:
                        Application.runInBackground = true;
                        Game.Saving.SaveManager.Profile = Profile;
                        DeleteSaves();
                        bootAt = now;
                        boot = 1;
                        break;
                    case 1:
                    {
                        if (!person) SkipOpening();
                        if (person || (!Game.Menus.OpeningCutscene.IsPlaying && now - bootAt > 1f)) { boot = 2; bootAt = now; }
                        break;
                    }
                    case 2:
                    {
                        // (The opening waits for the health warning, so it may only come now. A person watches it.)
                        if (!person) SkipOpening();
                        else if (now - lastOpeningShot > 4f)
                        {
                            lastOpeningShot = now;
                            MakePictures();
                            if (Game.Menus.OpeningCutscene.IsPlaying) { bootAt = now; Snap("opening"); }
                            else if (now - bootAt > 3f) Snap("start_menu");
                        }
                        foreach (var hw in Object.FindObjectsByType<Game.Menus.HealthWarning>(FindObjectsSortMode.None))
                        {
                            if (!hw.enabled || (person && now - bootAt < 3f)) continue;
                            typeof(Game.Menus.HealthWarning).GetField("shownAt", Any)?.SetValue(hw, -100f);
                            typeof(Game.Menus.HealthWarning).GetField("closing", Any)?.SetValue(hw, true);
                        }
                        var menu = Object.FindAnyObjectByType<Game.Menus.SaveSlotMenu>(FindObjectsInactive.Include);
                        var step = typeof(Game.Menus.SaveSlotMenu).GetField("step", Any);
                        if (menu != null && step != null && step.GetValue(menu).ToString() == "Open")
                        {
                            if (Game.Saving.SaveManager.Profile != Profile)
                            {
                                Finish("the save profile wasn't the bot's own; stopped before starting");
                                return;
                            }
                            menu.StartSlot(0);
                            Note("new game in slot 1 of Saves/" + Profile);
                            boot = 3;
                            bootAt = now;
                        }
                        else if (now - bootAt > 40f) { Finish("the save slot menu never opened"); }
                        break;
                    }
                    case 3:
                        if (Game.Saving.Checkpoints.HasResumed && now - bootAt > 2f)
                        {
                            FindPlayer();
                            gs = Game.GameStages.Fsm();
                            if (gs == null || origin == null)
                            {
                                Finish("no GAMESTAGES or player found");
                                return;
                            }
                            allStates = gs.Fsm.States.Select(s => s.Name).ToArray();
                            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                                staticObjects.Add(go.GetInstanceID());
                            var pc = Game.Locomotion.PcControls.Active;
                            if (pc != null && !person) pc.enabled = false;
                            if (person) state = null;
                            xr = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
                            MakePictures();
                            lastPos = Head();
                            boot = 4;
                            Note($"playing from '{gs.ActiveStateName}', {allStates.Length} GAMESTAGES states, {staticObjects.Count} objects at the start");
                            if (gatesOnly)
                            {
                                gateResults.Add("- **Main game:** skipped (Start (Gates Only)).");
                                NextGate();
                            }
                        }
                        break;
                }
            }

            private float lastOpeningShot = -100f;

            private void MakePictures()
            {
                if (picDir != null) return;
                picDir = Path.Combine(ReportFolder, "PlayThroughBot_" + stamp);
                Directory.CreateDirectory(picDir);
            }

            private void FindPlayer()
            {
                foreach (var f in Resources.FindObjectsOfTypeAll<PlayMakerFSM>())
                {
                    if (!f.gameObject.scene.IsValid() || f.FsmName != "PlayerHealth") continue;
                    origin = f.gameObject;
                    hp = f.FsmVariables.FindFsmFloat("PlayerHealth");
                }
                if (origin == null) return;
                cc = origin.GetComponent<CharacterController>();
                foreach (var c in origin.GetComponentsInChildren<Collider>())
                    if (c.CompareTag("Player") && !c.isTrigger) body = c;
            }

            // God mode, and no notice left waiting.
            private void KeepAlive()
            {
                if (hp != null)
                {
                    float v = hp.Value;
                    if (lastHp >= 0f && !Mathf.Approximately(v, lastHp))
                    {
                        float d = v - lastHp;
                        // From the bot's 1000 back to a new run's health: the game's reset, not a hurt.
                        if (d < -500f) Note($"health set to {v:F0} by the game (a reset, not counted)");
                        else if (d < 0f)
                        {
                            hurtTotal -= d;
                            string at = state ?? "boot";
                            hurtIn.TryGetValue(at, out float had);
                            hurtIn[at] = had - d;
                            simHp += d;
                            if (simHp <= 0f)
                            {
                                downs++;
                                downsAt.Add(at);
                                simHp = PlayerStartHealth;
                                Note($"a 120-health player would be DOWN here ({downs}) in '{at}'");
                            }
                        }
                        else
                        {
                            healTotal += d;
                            simHp += d;
                        }
                    }
                    if (v < 500f) { hp.Value = 1000f; v = 1000f; }
                    lastHp = v;
                }
                var pc = Game.Locomotion.PcControls.Active;
                if (pc != null && pc.enabled) pc.enabled = false;
                var tn = Game.Menus.TutorialNotice.Find();
                if (tn != null && tn.IsShowing) { tn.Close(); Note("closed a notice"); }
                foreach (var lv in Object.FindObjectsByType<Game.Leveling.LevelUpNotice>(FindObjectsSortMode.None))
                {
                    if (!lv.IsShowing) continue;
                    var shown = typeof(Game.Leveling.LevelUpNotice).GetField("shownAt", Any);
                    var closing = typeof(Game.Leveling.LevelUpNotice).GetField("closing", Any);
                    if (closing != null && (bool)closing.GetValue(lv)) continue;
                    if (shown != null && Time.unscaledTime - (float)shown.GetValue(lv) < 2f) continue;
                    lv.Close();
                    Note("closed a level-up card");
                }
                AnswerBoards();
            }

            // The shorter Adventure's boards: read for a moment, then one press, as a player's (SURE? gets its second).
            private void AnswerBoards()
            {
                var board = Game.Adventure.ChoiceBoard.Current;
                if (board == null) { nextAnswer = 0f; return; }
                if (nextAnswer == 0f) { nextAnswer = Time.time + (person ? 5f : 2f); Snap("board_" + board.Title); }
                if (Time.time < nextAnswer) return;
                var ids = board.Ids;
                string pick = ids.Contains(boards) ? boards : ids.Contains("go") ? "go" : ids.Contains("plant") ? "plant" : ids.Contains("tree") ? "tree" : ids[0];
                nextAnswer = Time.time + 1f;
                string said = $"board '{board.Title}' ({board.Line.Replace("\n", " ")}): {string.Join("/", ids)} -> {pick}";
                if (!board.Press(pick)) return;
                if (answers.Count == 0 || answers[answers.Count - 1] != said) { answers.Add(said); Note(said); }
                Did("answered " + pick);
            }

            // ---------- stages ----------

            private void WatchStage()
            {
                string now = gs.ActiveStateName;
                if (now == state)
                {
                    if (gate == 2) BoxTheMen();
                    if (Time.time - stateSince > StallLimit()) Unstick();
                    return;
                }
                float took0 = Time.time - enteredAt;
                enteredAt = Time.time;
                if (state != null)
                {
                    if (movedBy == null && lastAction != null && Time.time - lastActionAt < 3f) movedBy = "bot: " + lastAction;
                    stages.Add((state, took0, movedBy ?? "the game"));
                    Note($"stage '{state}' -> '{now}' after {took0:F1} s ({movedBy ?? "the game"})");
                }
                // A clean-up stage just finished: what its room made and still lies about is a leftover.
                if (cleaning != null && state == cleaning)
                {
                    CheckLeftovers(cleaning, now);
                    cleaning = null;
                }
                if (IsCleanUp(now))
                {
                    cleaning = now;
                    checkStages.Clear();
                    foreach (var st in roomStages) checkStages.Add(st);
                    roomStages.Clear();
                }
                roomStages.Add(now);
                if (roomStartedIn == null) roomStartedIn = now;
                state = now;
                stateSince = Time.time;
                movedBy = null;
                seen.Add(now);
                touchedAt.Clear();
                brokenThisStage.Clear();
                shotsThisStage = 0;
                nextShot = Time.time + 2.5f;
                stallHooks = 0;
                if (now == "Thank For Playing") sawEnding = true;
                if (gatePending > 0 && (now == "Walk Tuttorial" || now == "Move to Fairy" || now == "Stage 1 - The Start"))
                {
                    JumpToGate();
                    return;
                }
                if (gate == 0 && sawEnding && (now == "Walk Tuttorial" || now == "Stage 1 - The Start" || now == "Move to Fairy"))
                {
                    gateResults.Add($"- **Main game:** a full run, back at the start after the ending, {(Time.realtimeSinceStartup - startReal) / 60f:F1} min.");
                    if (mainOnly)
                    {
                        Finish("the main game played (Main Game Only)");
                        return;
                    }
                    NextGate();
                    return;
                }
                // An acceptance run plays each gate on to the ending; the next one starts in the fresh run after it.
                if (strict && gate > 0 && onRooftop && sawEnding && (now == "Walk Tuttorial" || now == "Stage 1 - The Start" || now == "Move to Fairy"))
                {
                    gateResults.Add($"- **Gate {gate}, on to the ending:** tree, boss, Thank For Playing and back at the start, {(Time.realtimeSinceStartup - gateStartReal) / 60f:F1} min in all.");
                    onRooftop = false;
                    sawEnding = false;
                    if (gate >= 3) { Finish("gates 1-3 played to the ending"); return; }
                    gate++;
                    JumpToGate();
                    return;
                }
                if (gate > 0 && gatePending == 0 && !onRooftop && (now == "Prepare_Whack_6" || now == "Rooftop_ON PG" || now == "Whack 6"))
                {
                    float took = Time.realtimeSinceStartup - gateStartReal;
                    gateResults.Add(took < 20f
                        ? $"- **Gate {gate}: NOT PLAYED**: the path went straight to the rooftop ('{now}') after {took:F1} s (its flags were already set)."
                        : $"- **Gate {gate}:** reached the rooftop ('{now}') {took / 60f:F1} min after 'Clean for Path {gate}' ({gateShortcuts} shortcuts).");
                    gateShortcuts = 0;
                    Note($"GATE {gate} DONE: reached '{now}'");
                    Snap("gate" + gate + "_rooftop");
                    if (strict) onRooftop = true;
                    else NextGate();
                }
            }

            // The next gate, as the gate tests start one (GAMESTAGES "Clean for Path N"), or the end.
            private void NextGate()
            {
                if (gate >= 3)
                {
                    Finish("the main game and gates 1-3 played");
                    return;
                }
                gate++;
                if (gate > 1)
                {
                    // The last gate left its gear and seed flags set (the path would go straight to the rooftop): a fresh
                    // run first, the game's own way after the ending ('clean all' clears Currently Spawned Stuffs, then
                    // recreate -> Restart Loop resets the flags), then the jump at its start. A bare 'Restart Loop' made a new
                    // Currently Spawned Stuffs without clearing the old one, and the rooftop in it stayed through the next
                    // gates (user 2026-12-02: "gate 1 does not clean the rooftop?").
                    gatePending = gate;
                    Note($"GATE {gate}: a fresh run first ('clean all'), then 'Clean for Path {gate}'");
                    gs.Fsm.SetState("clean all");
                    return;
                }
                // Gate 1 comes after the main game's ending, which already started a fresh run (the bot is at its start).
                JumpToGate();
            }

            private void JumpToGate()
            {
                gatePending = 0;
                gateStartReal = Time.realtimeSinceStartup;
                Note($"GATE {gate}: jumping to 'Clean for Path {gate}'");
                gs.Fsm.SetState("Clean for Path " + gate);
            }

            // Gate 2 is the Boxing Gate since 2026-12-07: its men aren't enemies the bot knows how to punch (2026-12-22 run:
            // stuck at MAN 1/5). Every few seconds the man in the ring goes down as if punched (his own test button).
            private void BoxTheMen()
            {
                if (Time.time < nextBox) return;
                nextBox = Time.time + 4f;
                var men = Object.FindObjectsByType<Game.Bonus.PumpkinBoxer>(FindObjectsSortMode.None);
                foreach (var man in men)
                {
                    if (!man.Ready || man.IsDown) continue;
                    if (boxed++ == 0) Note("SHORTCUT (gate 2): the men are knocked down by their test button, every 4 s");
                    man.TestKnockDown();
                    stateSince = Time.time;
                }
            }

            private float nextBox;
            private int boxed;

            // A gate stage that doesn't move on: the gate's own test buttons, one more each stall, said out loud.
            private bool GateShortcut()
            {
                stallHooks++;
                string did = null;
                var run = Game.Gates.GateRun.Current;
                var cauldron = Object.FindAnyObjectByType<Game.PlayGround.Cauldron>();
                var defence = Game.PlayGround.CauldronDefence.Current;
                var bowling = Object.FindAnyObjectByType<Game.Bowling.BowlingStage>();
                var valley = Object.FindAnyObjectByType<Balls.BallValleyGate>();
                // Each gate's own test buttons, as many times as it stalls (2026-12-01 run: gate 1 has 3 dishes and gate
                // 2's giant is beaten with bowling balls, so one press each wasn't enough). The buttons do nothing when
                // the gate isn't waiting for them.
                if (valley != null)
                {
                    // Gate 3: the bot can't roll. Every ball on the lawn goes down as the player's (balls that drop in
                    // again go at the next stall); the Black Pumpkin Ball breaks once it's out (after all 15).
                    int n = valley.TestPocketAll();
                    valley.TestBreakBlack();
                    did = $"Ball Valley: Test: Pocket All Balls ({n}) + Break The Black Pumpkin";
                }
                else if (cauldron != null && cauldron.TakingIngredients)
                {
                    // Gate 1: the bot can't cook; each dish needs its recipe.
                    cauldron.TestPutRecipeIn();
                    did = "Cauldron: Test: Put The Right Recipe In";
                }
                else if (cauldron != null && cauldron.IsCooking)
                {
                    defence?.TestSkipTo(0.98f);
                    did = "Cauldron Defence: TestSkipTo(0.98)";
                }
                // Gate 1 otherwise (a dish's mini boss to beat, or the pot broke and the chaos boss is out): nothing of
                // the gate's own; the usual shortcuts below (2026-12-01 run: pressing the skip there did nothing, forever).
                else if (bowling != null && stallHooks <= 2)
                {
                    bowling.DebugWinRound();
                    did = "Bowling: Win This Round";
                }
                else if (run != null || bowling != null)
                {
                    var parts = new List<string>();
                    if (run != null)
                    {
                        bool chest = stallHooks % 2 == 1;
                        Invoke(run, chest ? "TestSkipChest" : "TestToFinale");
                        parts.Add(chest ? "Gate Run: Test: Stop Waiting For This Chest" : "Gate Run: Test: Skip To The Finale");
                    }
                    // The bowling giant is beaten with bowling balls, which the bot can't throw.
                    if (bowling != null && stallHooks >= 4) { bowling.DebugWin(); parts.Add("Bowling: Win Now"); }
                    if (parts.Count > 0) did = string.Join(" + ", parts);
                }
                if (did == null) return false;
                movedBy = "SHORTCUT (gate " + gate + "): " + did;
                gateShortcuts++;
                Note(movedBy);
                return true;
            }

            private void Invoke(object target, string method)
            {
                var m = target.GetType().GetMethod(method, Any);
                if (m == null) { Note("no method " + method + " on " + target.GetType().Name); return; }
                m.Invoke(target, m.GetParameters().Length == 0 ? null : new object[] { 1f });
            }

            // A picture from the player's eyes (a copy of the main camera, post-processing on).
            private void Snap(string label)
            {
                var main = Camera.main;
                if (main == null || picDir == null) return;
                var go = new GameObject("TEST_BotCamera");
                try
                {
                    var cam = go.AddComponent<Camera>();
                    cam.CopyFrom(main);
                    cam.enabled = false;
                    var urp = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
                    if (urp != null) { var data = go.AddComponent(urp); urp.GetProperty("renderPostProcessing")?.SetValue(data, true, null); }
                    var rt = new RenderTexture(960, 540, 24);
                    cam.targetTexture = rt;
                    cam.Render();
                    var was = RenderTexture.active;
                    RenderTexture.active = rt;
                    var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                    tex.Apply();
                    RenderTexture.active = was;
                    cam.targetTexture = null;
                    string safe = new string((label ?? "x").Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
                    shotNo++;
                    File.WriteAllBytes(Path.Combine(picDir, $"{shotNo:000}_{(gate > 0 ? "gate" + gate + "_" : "")}{safe}.jpg"), tex.EncodeToJPG(85));
                    Object.DestroyImmediate(tex);
                    rt.Release();
                    Object.DestroyImmediate(rt);
                }
                catch (Exception e) { Note("picture failed: " + e.Message); }
                finally { Object.DestroyImmediate(go); }
            }

            // A stage that doesn't move on: the shortcut a test needs, said out loud.
            private void Unstick()
            {
                float limit = StallLimit();
                if (strict && (gate == 0 || onRooftop))
                {
                    Note($"STALL in '{state}' ({limit:F0} s): enemies alive {string.Join(", ", AliveEnemies(true).Select(e => Clean(e.name)).Take(12))}; goal {goalWhat ?? "none"}");
                    Snap("STUCK_" + state);
                    Finish($"FAILED: stuck in '{state}' for {limit:F0} s, no shortcut used");
                    return;
                }
                stateSince = Time.time - limit * 0.5f;
                shortcuts++;
                var flags = string.Join(",", gs.FsmVariables.BoolVariables.Where(b => b.Value).Select(b => b.Name));
                Note($"STALL in '{state}' ({limit:F0} s): true flags {flags}; enemies alive {AliveEnemies(true).Count()}; goal {goalWhat ?? "none"}");
                Snap("STALL_" + state);
                if (gate > 0 && GateShortcut()) return;
                if (state == "Wait For the Punch")
                {
                    gs.FsmVariables.FindFsmBool("BOSSPUNCH").Value = true;
                    movedBy = "SHORTCUT: BOSSPUNCH set";
                    Note(movedBy);
                    return;
                }
                // The boss's punches keep making spiders and roaches (user 2026-11-30), so "killed the enemies left"
                // never ended a stalled boss fight (2026-12-01 run: looped until killed by hand): the boss goes first.
                // Gates: only gate 1's chaos boss (pumpkin_boss_Z_Doom, out of a broken pot); the gate goes on once it's
                // beaten. Any other pumpkin_boss_Z there is the early punishment boss, and its death is the game's Win
                // (user 2026-10-15: keep), so killing it ended the gate at the ending (2026-12-01 run).
                if (state == "BOSS" || gate > 0)
                {
                    bool killed = false;
                    foreach (var e in Object.FindObjectsByType<EnemyHitDamage>(FindObjectsSortMode.None))
                    {
                        string n = Clean(e.name);
                        if (e.IsDead || !n.StartsWith("pumpkin_boss_Z") || (gate > 0 && !n.StartsWith("pumpkin_boss_Z_Doom"))) continue;
                        Game.Enemies.EnemyWave.Kill(e.gameObject);
                        killed = true;
                    }
                    if (killed)
                    {
                        movedBy = "SHORTCUT: killed the boss";
                        Note(movedBy);
                        return;
                    }
                }
                foreach (var target in StagePumpkins())
                {
                    var h = HealthOf(target);
                    if (h == null || h.Value <= 0f) continue;
                    // Once a stage: whack 6/7's barrel group re-arms its health, and each break lets out another swarm
                    // with a boss bee (2026-12-01 run: 4 boss bees, the stage never went on); after the first break the
                    // stage waits for its boss bee, so the enemies go next.
                    if (!brokenThisStage.Add(target.GetInstanceID())) continue;
                    h.Value = 0f;
                    movedBy = "SHORTCUT: broke " + Clean(target.name);
                    Note(movedBy);
                    return;
                }
                foreach (var e in AliveEnemies(true).ToList())
                {
                    Game.Enemies.EnemyWave.Kill(e.gameObject);
                    movedBy = "SHORTCUT: killed the enemies left";
                }
                if (movedBy != null) Note(movedBy);
            }

            // Ball Valley's field closes over 300 s and a player still on it falls (Game Over), so its stalls come
            // sooner (2026-12-01 run: the third 150 s stall came too late).
            private const float ValleyStallSeconds = 45f;
            private bool valleyHere;
            private readonly HashSet<int> brokenThisStage = new();

            private float StallLimit() => person ? (state == "BOSS" ? PersonStallSeconds * 2f : PersonStallSeconds) : valleyHere ? ValleyStallSeconds : strict && (gate == 0 || onRooftop) ? StrictStallSeconds : StallSeconds;

            // ---------- rooms and leftovers ----------

            private static bool IsCleanUp(string s) =>
                s.StartsWith("Clean ") || s.StartsWith("clean ") || s.StartsWith("Destroy PlayGroundZ") || s == "Game Over";

            private void WatchRooms()
            {
                var v = FsmVariables.GlobalVariables.FindFsmGameObject("CurrentlySpawnedStuffs");
                stuff = v != null ? v.Value : null;
                // Note where each new thing first showed up (a few times a second is plenty).
                if (Time.frameCount % 15 == 0) NoteNewThings();
            }

            private void NoteNewThings()
            {
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    if (t.parent != null && !IsTopOfThing(t)) continue;
                    int id = t.gameObject.GetInstanceID();
                    if (staticObjects.Contains(id) || bornIn.ContainsKey(id)) continue;
                    bornIn[id] = (Clean(t.name), state);
                }
            }

            // A thing worth counting: a scene root, or a child of CurrentlySpawnedStuffs / of a scene object.
            private bool IsTopOfThing(Transform t) =>
                t.parent == null || (stuff != null && t.parent == stuff.transform) || staticObjects.Contains(t.parent.gameObject.GetInstanceID());

            private void CheckLeftovers(string cleanUp, string next)
            {
                NoteNewThings();
                var left = new Dictionary<string, (int count, string stage)>();
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    var go = t.gameObject;
                    int id = go.GetInstanceID();
                    if (staticObjects.Contains(id) || !bornIn.TryGetValue(id, out var born)) continue;
                    if (!checkStages.Contains(born.stage)) continue;                   // not this room's
                    if (origin != null && t.IsChildOf(origin.transform)) continue;     // the player's own things
                    if (Ignored(born.name) || HeldByPlayer(go)) continue;
                    string where = t.parent == null ? "scene root" : stuff != null && t.parent == stuff.transform ? "CurrentlySpawnedStuffs" : Clean(t.parent.name);
                    string key = born.name + " (under " + where + ")";
                    left.TryGetValue(key, out var had);
                    left[key] = (had.count + 1, had.stage ?? born.stage);
                }
                var enemies = AliveEnemies(true).Where(e => bornIn.TryGetValue(e.gameObject.GetInstanceID(), out var bb) && checkStages.Contains(bb.stage)).ToList();
                var sb = new StringBuilder();
                sb.Append($"- **Room {room}** (`{roomStartedIn ?? "?"}` ... cleaned by `{cleanUp}`, next `{next}`): ");
                if (left.Count == 0 && enemies.Count == 0) sb.Append("clean.");
                else
                {
                    sb.Append($"{left.Values.Sum(x => x.count)} things it made are still here");
                    if (enemies.Count > 0) sb.Append($" ({enemies.Count} of them enemies still alive)");
                    sb.Append(":");
                    var kept = left.Where(k => KeptOnPurpose(k.Key)).ToList();
                    foreach (var kv in left.Where(k => !KeptOnPurpose(k.Key)).OrderByDescending(k => k.Value.count))
                        sb.Append($"\n  - {kv.Value.count} x {kv.Key}, first seen in `{kv.Value.stage}`");
                    if (kept.Count > 0)
                        sb.Append($"\n  - (kept on purpose: {kept.Sum(k => k.Value.count)} candies / room kits going on to the next room)");
                }
                roomReports.Add(sb.ToString());
                Note("leftover check: " + sb.ToString().Replace("\n", " "));
                room++;
                roomStartedIn = next;
            }

            // Candy stays for the player (the purple hole keeps it); a room kit goes on to the next room.
            private static bool KeptOnPurpose(string key) =>
                key.StartsWith("Candy_") || key.Contains("_Kit_Base") || key.StartsWith("Rooftop_Base");

            private static bool HeldByPlayer(GameObject go)
            {
                var grab = go.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
                return grab != null && grab.isSelected;
            }

            // Systems that live on their own outside the rooms (pools, one-shot sounds, the bot's helpers).
            private static bool Ignored(string name) =>
                name.StartsWith("One shot audio") || name.Contains("Pool") || name.StartsWith("[") ||
                name.StartsWith("Damage Number") || name.StartsWith("TEST_");

            // ---------- acting ----------

            private void Act(float dt)
            {
                float inState = Time.time - stateSince;
                giveUp = null;   // each goal says what to forget if it can't be reached
                // What the stage wants, in a player's order: what's right on them first, then the stage's own thing,
                // then the rest of the fight.
                if (state == "BOSS" && inState > 2f && TryBoss(dt)) return;
                if (inState > 2f && TryFight(dt, 2.5f)) return;
                if (TryStageThing(dt, inState)) return;
                if (inState > 2f && TryFight(dt, 14f)) return;
                if (inState > 2f && TryPickups(dt)) return;
                hasGoal = false;
                goalWhat = null;
            }

            private const float FightGiveUpSeconds = 25f;
            private const float WhackReach = 3.5f;
            private int whacks;
            private int fightId;
            private float fightSince, lastFightAt;

            private bool TryFight(float dt, float within)
            {
                EnemyHitDamage best = null;
                float bestD = float.MaxValue;
                var head = Head();
                foreach (var e in AliveEnemies())
                {
                    float d = Flat(e.BodyCenter - head);
                    if (d < bestD) { bestD = d; best = e; }
                }
                if (best == null || bestD > within) return false;
                int id = best.GetInstanceID();
                // One enemy that won't die (2026-12-01 run: a Slime_Bomber flying outside the battlements held the bot
                // 150 s in whack 7, away from the barrels): after Fight Give Up Seconds on it, leave it for 30 s.
                if (id != fightId || Time.time - lastFightAt > 2f) { fightId = id; fightSince = Time.time; }
                lastFightAt = Time.time;
                if (Time.time - fightSince > FightGiveUpSeconds)
                {
                    giveUpUntil[id] = Time.time + 30f;
                    Note($"gave up on '{Clean(best.name)}' for 30 s (fought it {FightGiveUpSeconds:F0} s, still alive)");
                    fightId = 0;
                    return false;
                }
                giveUp = () => giveUpUntil[id] = Time.time + 30f;
                if (WalkTo(best.BodyCenter, ReachOf(best), dt, "fight " + Clean(best.name))) { Punch(best); Did("punched " + Clean(best.name)); }
                return true;
            }

            // The boss first, as a player does: one hit in four goes to a bug that's right on them. (2026-12-23: with the bugs
            // first it lost 78 of 1,090 health in 90 s, since its punches keep making new ones.)
            private bool TryBoss(float dt)
            {
                EnemyHitDamage boss = null;
                foreach (var e in Object.FindObjectsByType<EnemyHitDamage>(FindObjectsSortMode.None))
                    if (!e.IsDead && Clean(e.name).StartsWith("pumpkin_boss_Z")) { boss = e; break; }
                if (boss == null) return false;
                if (punches % 4 == 3 && TryFight(dt, 1.6f)) return true;
                if (WalkTo(boss.BodyCenter, ReachOf(boss), dt, "the boss")) { HammerBoss(boss); Did("punched the boss"); }
                return true;
            }

            private bool TryStageThing(float dt, float inState)
            {
                // The green light path (2026-11-27): walk along it into its teleport zone, then wait for the jump.
                if (state.StartsWith("Green Path"))
                {
                    var run = Game.Story.GreenPathRun.Current;
                    if (run != null && run.Path != null && run.Path.Drawn && !run.Teleporting && Camera.main != null)
                    {
                        var goal = person ? AlongPath(run) : run.NextGoal(Camera.main.transform.position);
                        bool zone = (goal - run.Path.ZoneAt).sqrMagnitude < 0.01f;
                        WalkTo(goal, 0.25f, dt, zone ? "the green path's zone" : "the green path's doorway");
                    }
                    return true;
                }
                if (inState > 2.5f && TryEncounter(dt)) return true;
                // A slot with a win: the free Fairy waits on the start rooftop. Up to her, then The Path on her card.
                if (state == "Stage 1 - The Start" && inState > 2f)
                {
                    var hers = Object.FindAnyObjectByType<Game.Story.StoryFairyBoard>();
                    if (hers != null && !(bool)typeof(Game.Story.StoryFairyBoard).GetField("picked", Any).GetValue(hers))
                    {
                        var card = typeof(Game.Story.StoryFairyBoard).GetField("cardPicture", Any).GetValue(hers) as Component;
                        var button = card != null && card.gameObject.activeInHierarchy ? card.GetComponentInParent<UnityEngine.UI.Button>() : null;
                        // (A click on her from close by brings the card up, as well as a touch.)
                        var touch = typeof(Game.Story.StoryFairyBoard).GetField("touchTarget", Any).GetValue(hers) as Component;
                        if (button == null)
                        {
                            if (WalkTo(hers.transform.position, 1.5f, dt, "the free Fairy") && Time.time >= nextPunch && touch != null && touch.gameObject.activeInHierarchy)
                            {
                                nextPunch = Time.time + 2f;
                                touch.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
                            }
                        }
                        else if (Time.time >= nextPunch) { nextPunch = Time.time + 2f; Snap("fairy_card"); button.onClick.Invoke(); Note("picked The Path on the Fairy's card"); }
                        return true;
                    }
                }
                // The seed she leaves hangs at a standing player's chest; the bot's body, without a headset, ends at 0.7 m.
                if (state == "Stage 1 - The Start" && Game.GameStages.GetBool("Pumpkin_0"))
                {
                    var left = GameObject.Find("Seed_Bracer(Clone)");
                    if (left != null && left.transform.position.y > 1.2f)
                    {
                        if (!WalkTo(left.transform.position, 0.6f, dt, "her seed") || Time.time < nextPunch) return true;
                        nextPunch = Time.time + 2f;
                        foreach (var f in left.GetComponents<PlayMakerFSM>())
                            foreach (var a in f.FsmStates.Where(x => x.Name == f.ActiveStateName).SelectMany(x => x.Actions).OfType<HutongGames.PlayMaker.Actions.TriggerEvent>())
                                f.SendEvent(a.sendEvent.Name);
                        Did("took her seed");
                        return true;
                    }
                }
                // The Fairy (the first meeting, after the boss).
                if ((state == "Move to Fairy" || state == "wait") && inState > 2f)
                {
                    var fairy = Global("Fairy");
                    if (fairy != null && fairy.activeInHierarchy) { WalkInto(fairy, dt, "the Fairy"); return true; }
                }
                // Whack 6/7: what a player hits is the pumpkin popping up out of a barrel (whack 7's takes 2 hits); a
                // player's blast counts as a hit: its Damage FSM's "Blast" (2026-12-01 run: punching the barrel group
                // never ended whack 7).
                if (state.StartsWith("Whack") && inState > 3f)
                {
                    foreach (var f in Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                    {
                        if (f.FsmName != "Damage" || !Clean(f.gameObject.name).StartsWith("Pumpkin_Mob_Pumpkin")) continue;
                        string what = Clean(f.gameObject.name);
                        // A pumpkin is up about 4.3 s in whack 7; a player throws a flying jab at it from where they
                        // stand rather than walking over (1.2 m reach never got there in time: 2026-12-01 run).
                        if (person) { if (WalkTo(Centre(f.gameObject), 0.9f, dt, "whack " + what)) PersonHit(Centre(f.gameObject), dt, what); }
                        else if (WalkTo(Centre(f.gameObject), WhackReach, dt, "whack " + what) && Time.time >= nextPunch)
                        {
                            nextPunch = Time.time + PunchEvery;
                            punches++;
                            f.SendEvent("Blast");
                            Did("whacked " + what);
                            if (++whacks <= 4) Note("whacked " + what + " (a flying jab's Blast)");
                        }
                        return true;
                    }
                }
                // The stage pumpkin: chase pumpkins are run into, the others are punched.
                if (inState > 3f)
                {
                    foreach (var p in StagePumpkins())
                    {
                        var h = HealthOf(p);
                        if (h == null || h.Value <= 0f) continue;
                        // Whack 6/7's barrel group isn't something a player can hit (only its pop-up pumpkins, above);
                        // punching its health down after the finale re-armed it set off the finale again: another bee
                        // swarm and boss bee each time (2026-12-01 run 5). The stall shortcut still breaks it, once.
                        if (Clean(p.name).StartsWith("-Wood_Barrels")) continue;
                        if (p.GetComponent<TouchOnlyDamage>() != null || p.GetComponent<Game.Enemies.BombPumpkin>() != null)
                            WalkInto(p, dt, "run into " + Clean(p.name));
                        else if (person) Hit(Centre(p), Flat(Centre(p) - Head()) - ReachOfThing(p) + 0.7f, dt, "punch " + Clean(p.name));
                        else if (WalkTo(Centre(p), ReachOfThing(p), dt, "punch " + Clean(p.name))) { PunchThing(p); Did("punched " + Clean(p.name)); }
                        return true;
                    }
                }
                // The Connected Castle: down the dark hallway, and through the next room's door till it has sealed.
                if (Game.Castle.CastleRun.I is { Hall: not null, Arrived: false } hallway && hallway.Door.Now == Game.Castle.CastleDoor.State.Sealed)
                {
                    float before = hallway.Entry.transform.InverseTransformPoint(Head()).z;
                    WalkTo(hallway.Entry.transform.TransformPoint(new Vector3(0f, 1f, before < -1.3f ? -1.1f : 1.3f)), 0.15f, dt, "down the castle's hallway");
                    return true;
                }
                // Through the open door, and on till it has sealed.
                if (Game.Castle.CastleRun.I != null && state is Game.Castle.CastleFlow.StorageDoor or Game.Castle.CastleFlow.BedroomDoor)
                {
                    if (TryPickups(dt)) return true;
                    var door = state == Game.Castle.CastleFlow.StorageDoor ? Game.Castle.CastleRun.I.Door : Game.Castle.CastleRun.I.WayOut;
                    float past = door.transform.InverseTransformPoint(Head()).z;
                    WalkTo(door.transform.TransformPoint(new Vector3(0f, 1f, past < -1.3f ? -1.1f : 1.3f)), 0.15f, dt, past < -1.3f ? "to the castle's door" : "through the castle's door");
                    return true;
                }
                // Magic tables: lift a hat, then walk into a skull.
                if (state.Contains("Magic") || state == "Pumpkin_7")
                {
                    foreach (var name in new[] { "Skull_Chaos", "Skull_Stuffs", "Skull_Pumpkin" }.OrderBy(_ => room % 2 == 0 ? 0 : 1))
                    {
                        var skull = Global(name);
                        if (skull == null || !skull.activeInHierarchy) skull = GameObject.Find(name + "(Clone)");
                        if (skull != null && skull.activeInHierarchy && inState > 4f) { WalkInto(skull, dt, "the skull " + name); return true; }
                    }
                    foreach (var name in new[] { "Hat_Green", "Hat_Black", "Hat_Blue" })
                    {
                        var hat = Global(name);
                        if (hat == null || !hat.activeInHierarchy || liftedHats.Contains(hat.GetInstanceID()) || inState < 4f) continue;
                        if (person) { PersonLift(hat, dt); return true; }
                        if (WalkTo(hat.transform.position, 0.7f, dt, "lift " + name))
                        {
                            hat.transform.position += Vector3.up * 1.5f;
                            Physics.SyncTransforms();
                            liftedHats.Add(hat.GetInstanceID());
                            lifts++;
                            Did("lifted " + name);
                            Note("lifted " + name);
                        }
                        return true;
                    }
                }
                // A gate's giant pumpkin (its finale): punched like any player's blast.
                foreach (var giant in Object.FindObjectsByType<Game.Gates.PumpkinBallBoss>(FindObjectsSortMode.None))
                {
                    if (giant.IsBroken || !giant.gameObject.activeInHierarchy) continue;
                    float half = 1f;
                    foreach (var c in giant.GetComponentsInChildren<Collider>())
                        if (!c.isTrigger && c.enabled) half = Mathf.Max(half, Mathf.Max(c.bounds.extents.x, c.bounds.extents.z));
                    var at = giant.transform.position;
                    if (person) { Hit(at, Flat(at - Head()) - half, dt, "punch " + Clean(giant.name)); return true; }
                    if (WalkTo(at, Mathf.Clamp(half + 0.7f, 1f, 4f), dt, "punch " + Clean(giant.name)) && Time.time >= nextPunch)
                    {
                        nextPunch = Time.time + PunchEvery;
                        giant.Hit(PunchDamage * 2f, at);
                        punches++;
                        Did("punched " + Clean(giant.name));
                    }
                    return true;
                }
                // The boss and the rooftop tree.
                if (!person && (state == "BOSS" || state == "Wait For the Punch"))
                {
                    foreach (var e in Object.FindObjectsByType<EnemyHitDamage>(FindObjectsSortMode.None))
                    {
                        string n = Clean(e.name);
                        if (e.IsDead || !(n.StartsWith("pumpkin_boss_Z") || n.StartsWith("Pumpkin_Tree") || n.StartsWith("PumpkinTree"))) continue;
                        if (WalkTo(e.BodyCenter, ReachOf(e), dt, "punch " + n))
                        {
                            if (n.StartsWith("pumpkin_boss_Z")) HammerBoss(e); else Punch(e);
                            Did("punched " + n);
                        }
                        return true;
                    }
                }
                // The whack-a-pumpkin round: both mallets in the hands start it; let go once it's over.
                var whack = Game.Bonus.WhackRound.Running;
                if (whack == null) foreach (var w in Object.FindObjectsByType<Game.Bonus.WhackRound>(FindObjectsSortMode.None)) whack = w;
                if (!person && whack != null && whack.Hammers != null && whack.Hammers.Count > 0 && !whack.Finished)
                {
                    if (!whack.Playing) TakeMallets(whack, dt);
                    return true;
                }
                if (holding) LetGo();
                // The Paint Bees round: stand on its ring.
                foreach (var pb in Object.FindObjectsByType<Game.Bonus.PaintBeesRound>(FindObjectsSortMode.None))
                {
                    if (typeof(Game.Bonus.PaintBeesRound).GetField("hands", Any)?.GetValue(pb) != null) continue;
                    WalkTo(pb.transform.position, 0.2f, dt, "the Paint Bees ring");
                    return true;
                }
                return false;
            }

            // An Adventure room variant's own encounter, played as told: what it puts up is hit (a thing at a time), a paint
            // slime with a fist of its colour. The room's pumpkin, once out, is punched as always.
            private bool TryEncounter(float dt)
            {
                var enc = Game.Adventure.Encounter.Current;
                if (enc == null) return false;
                string kind = enc.GetType().Name;
                if (saidEncounter != enc) { saidEncounter = enc; Note($"encounter {kind}: goal {enc.Goal}; {Game.Adventure.AdventureRun.Dump()}"); Snap("encounter_" + kind); }
                if (enc.Won || enc.GaveUp)
                {
                    if (wonEncounter != enc) { wonEncounter = enc; Note($"encounter {kind}: {(enc.Won ? "won" : "gave up")} after {Time.time - stateSince:F0} s"); }
                    return false;
                }
                if (enc is Game.Adventure.PaintPanic paint)
                {
                    if (paint.Hands == null || !paint.Next(out var slime, out int colour)) return false;
                    if (person) { PaintHit(paint.Hands, colour, slime.Middle, dt); return true; }
                    if (WalkTo(slime.Middle, 1.3f, dt, "a slime") && Time.time >= nextPunch)
                    {
                        nextPunch = Time.time + 1.2f;   // (a dip and a punch)
                        paint.Hands.Hands[0].colour = colour;
                        Touch(slime, paint.Hands.Hands[0].fist);
                    }
                    return true;
                }
                if (enc is Game.Adventure.BoxMountain)
                {
                    EnemyHitDamage box = null;
                    float near = float.MaxValue;
                    foreach (var b in enc.GetComponentsInChildren<EnemyHitDamage>())
                    {
                        float d = Flat(b.BodyCenter - Head());
                        if (b.name.StartsWith("Paper_Box") && !b.IsDead && d < near) { near = d; box = b; }
                    }
                    if (box == null) return false;
                    if (person) Hit(box.BodyCenter, Flat(box.BodyCenter - Head()) - ReachOf(box) + 0.7f, dt, "dig");
                    else if (WalkTo(box.BodyCenter, ReachOf(box), dt, "dig")) { Punch(box); Did("dug at " + Clean(box.name)); }
                    return true;
                }
                if (enc is Game.Adventure.BoxHunt hunt)
                {
                    // (It looks behind the piles, the nearest first, till he's found.)
                    Game.Adventure.BoxHunt.Pile to = null;
                    foreach (var p in hunt.Piles) if (!p.visited && (to == null || Flat(p.at - Head()) < Flat(to.at - Head()))) to = p;
                    if (to == null) to = hunt.His;
                    if (to == null) return false;
                    if (WalkTo(to.at + to.into * 0.9f, 0.4f, dt, "look behind a pile")) { hunt.LookBehind(to); Did("looked behind a pile"); }
                    return true;
                }
                // Protect The Green: it stands in the shot's way, lifts the boxes off (a punch does), mends the bridge.
                if (enc is Game.Adventure.GreenEncounter green) green.TouchIt = green.Misses % 2 == 1;
                if (enc is Game.Adventure.TakeCover cover)
                {
                    if (cover.Shoot == null) return false;
                    WalkTo(cover.GuardAt, 0.12f, dt, "guard the shoot");
                    return true;
                }
                if (enc is Game.Adventure.UnderTheCrates crates)
                {
                    var on = crates.NextBox;
                    if (on == null || !on.TryGetComponent(out EnemyHitDamage lid)) return false;
                    if (WalkTo(on.transform.position, ReachOf(lid), dt, "free the shoot")) { Punch(lid); Did("dug at " + Clean(on.name)); }
                    return true;
                }
                if (enc is Game.Adventure.IMendBridge bridge)
                {
                    var block = bridge.NextBlock;
                    if (block == null || Time.time < nextPunch) return block != null;
                    if (!WalkTo(bridge.NextGap, 1.4f, dt, "mend the bridge")) return true;
                    nextPunch = Time.time + 2f;
                    if (block.TryGetComponent(out Game.Adventure.HangsInReach hangs)) hangs.LetFall();
                    block.transform.position = bridge.NextGap;
                    Did("put a block in");
                    return true;
                }
                Game.Adventure.HitTarget best = null;
                float bestD = float.MaxValue;
                foreach (var t in Game.Adventure.HitTarget.All)
                {
                    if (t == null || !t.isActiveAndEnabled) continue;
                    // (Snowball War: only one that shows itself.)
                    if (enc is Game.Adventure.SnowballWar war && !war.Throwers.Any(w => w.target == t && w.shown > 0.5f)) continue;
                    float d = Flat(t.Middle - Head());
                    if (d < bestD) { bestD = d; best = t; }
                }
                if (best == null) return false;
                if (person) { Hit(best.Middle, Flat(best.Middle - Head()) - 0.2f, dt, "hit " + Clean(best.name)); return true; }
                // (Pillows are thrown from where one stands.)
                if (WalkTo(best.Middle, enc is Game.Adventure.PillowFight or Game.Adventure.SnowballWar ? 4f : 1.2f, dt, "hit " + Clean(best.name)) && Time.time >= nextPunch)
                {
                    nextPunch = Time.time + (enc is Game.Adventure.PillowFight or Game.Adventure.SnowballWar ? 1.6f : PunchEvery);
                    Touch(best, null);
                }
                return true;
            }

            private Game.Adventure.Encounter saidEncounter, wonEncounter;

            private void Touch(Game.Adventure.HitTarget t, Fist by)
            {
                punches++;
                t.Tell(new Game.Adventure.HitTarget.Hit { at = t.Middle, speed = 3f, worth = 1, fist = by, way = Vector3.ProjectOnPlane(t.Middle - Head(), Vector3.up).normalized * 3f });
                Did("hit " + Clean(t.name));
            }

            private bool TryPickups(float dt)
            {
                foreach (var f in Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                {
                    int fid = f.gameObject.GetInstanceID();
                    if (giveUpUntil.TryGetValue(fid, out var until) && Time.time < until) continue;
                    if (f.FsmName == "Rotate and Wait" && f.ActiveStateName == "Rotate and Wait")
                    {
                        giveUp = () => giveUpUntil[fid] = Time.time + 30f;
                        WalkInto(f.gameObject, dt, "take " + Clean(f.gameObject.name));
                        return true;
                    }
                    if (f.FsmName == "Chest_Control" && f.ActiveStateName == "Play_Smoke_n_Wait")
                    {
                        giveUp = () => giveUpUntil[fid] = Time.time + 30f;
                        if (person) { Hit(Centre(f.gameObject), Flat(Centre(f.gameObject) - Head()) - 0.35f, dt, "open " + Clean(f.gameObject.name)); return true; }
                        if (WalkTo(f.transform.position, 1f, dt, "open " + Clean(f.gameObject.name)))
                        {
                            f.SendEvent("FINISHED");
                            Note("opened " + Clean(f.gameObject.name));
                            Did("opened " + Clean(f.gameObject.name));
                        }
                        return true;
                    }
                }
                return false;
            }

            private bool holding;
            private int malletTakes;

            private void TakeMallets(Game.Bonus.WhackRound round, float dt)
            {
                foreach (var fist in Object.FindObjectsByType<Fist>(FindObjectsSortMode.None)) fist.enabled = false;
                var hands = Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(FindObjectsSortMode.None);
                foreach (var h in round.Hammers)
                {
                    if (h == null || h.Held) continue;
                    if (!WalkTo(h.transform.position, 0.9f, dt, "the mallets")) return;
                    var hand = hands.FirstOrDefault(x => !x.hasSelection);
                    if (hand == null) return;
                    hand.selectInput.inputSourceMode = UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue;
                    hand.selectInput.QueueManualState(true, 1f, true, false);
                    hand.interactionManager.SelectEnter((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)hand,
                        (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)h.Grab);
                    holding = true;
                    Did("took a mallet");
                    if (++malletTakes <= 6) Note("took a mallet in " + (hand.transform.parent != null ? hand.transform.parent.name : hand.name));
                    else if (malletTakes == 7) Note("the mallets keep slipping out of the hands (not logged again)");
                }
            }

            private void LetGo()
            {
                holding = false;
                foreach (var fist in Object.FindObjectsByType<Fist>(FindObjectsInactive.Include, FindObjectsSortMode.None)) fist.enabled = true;
                foreach (var hand in Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(FindObjectsSortMode.None))
                {
                    hand.selectInput.QueueManualState(false, 0f, false, true);
                    foreach (var sel in hand.interactablesSelected.ToList())
                        hand.interactionManager.SelectExit((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)hand, sel);
                }
                Note("let go of what the hands held");
            }

            // ---------- body ----------

            private Vector3 Head() => Camera.main != null ? Camera.main.transform.position : origin.transform.position;

            private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

            // Falling (user 2026-12-02, watching: "bot stucks in the sky, drop down"). Walking keeps the rig's height (so it
            // never steps up onto a pumpkin or a table) and the rig has no gravity of its own, so a knock-up left it hanging
            // 3.4 m up in the bedroom fight, where it couldn't reach the seed piece. A player falls once they move: with
            // nothing under the feet and no launch going on, it falls (9.8 m/s², through its Character Controller, so it
            // lands on what's below; a fall edge puts it back as it does a player).
            private const float FallGravity = 9.8f;
            private const float FallMaxSpeed = 20f;
            private float fallSpeed;
            private float fallFrom;
            private int falls;
            private PlayerLaunch launch;

            private void Fall(float dt)
            {
                if (origin == null || cc == null || !cc.enabled || dt <= 0f) return;
                if (launch == null) launch = origin.GetComponentInChildren<PlayerLaunch>();
                if (launch != null && launch.Flying) { fallSpeed = 0f; return; }
                var p = origin.transform.position;
                bool ground = Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, 0.65f, FloorMask, QueryTriggerInteraction.Ignore);
                if (ground || cc.isGrounded)
                {
                    if (fallSpeed > 0f && fallFrom - p.y > 0.5f && ++falls <= 10)
                        Note($"fell {fallFrom - p.y:F1} m (from y {fallFrom:F2} to {p.y:F2})");
                    fallSpeed = 0f;
                    return;
                }
                if (fallSpeed <= 0f) fallFrom = p.y;
                fallSpeed = Mathf.Min(fallSpeed + FallGravity * dt, FallMaxSpeed);
                cc.Move(Vector3.down * fallSpeed * dt);
            }

            private static int floorMask;
            private static int FloorMask => floorMask != 0 ? floorMask : floorMask = LayerMask.GetMask("Teleport", "Default", "Wall");

            // Walks (at a walking pace, walls block it) until within Stop metres; true once there. Stuck for 2 s: a
            // teleport next to it, as a VR player would.
            private bool WalkTo(Vector3 target, float stop, float dt, string what)
            {
                if (person) return PersonWalk(target, stop, dt, what);
                if (!hasGoal || goalWhat != what)
                {
                    hasGoal = true;
                    goalWhat = what;
                    stuckSince = -1f;
                    teleportsAtGoal = 0;
                }
                goal = target;
                var head = Head();
                var to = target - head;
                to.y = 0f;
                float d = to.magnitude;
                if (d <= stop) { stuckSince = -1f; return true; }
                // Turn to face where it goes (as a player looks where they walk).
                if (xr != null && Camera.main != null)
                {
                    var fwd = Camera.main.transform.forward;
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude > 0.0001f)
                    {
                        float yaw = Vector3.SignedAngle(fwd, to, Vector3.up);
                        xr.RotateAroundCameraUsingOriginUp(Mathf.Clamp(yaw, -240f * dt, 240f * dt));
                    }
                }
                var move = to / d * Mathf.Min(d - stop * 0.5f, WalkSpeed * dt);
                // Walking never changes its height: the rig has no gravity, so a Character Controller that stepped up
                // onto a pumpkin or a table stayed up there (2026-11-26: head 2.28 m, so a bad pumpkin's fuse never lit).
                float footY = origin.transform.position.y;
                if (cc != null && cc.enabled) cc.Move(move);
                else origin.transform.position += move;
                if (Mathf.Abs(origin.transform.position.y - footY) > 0.001f)
                {
                    bool was = cc != null && cc.enabled;
                    if (was) cc.enabled = false;
                    var p = origin.transform.position;
                    origin.transform.position = new Vector3(p.x, footY, p.z);
                    Physics.SyncTransforms();
                    if (was) cc.enabled = true;
                }
                walked += Flat(Head() - head);
                // Stuck: it hardly moved for 2 s.
                if (Flat(Head() - lastPos) > 0.25f) { lastPos = Head(); stuckSince = -1f; }
                else if (stuckSince < 0f) stuckSince = Time.time;
                else if (Time.time - stuckSince > 2f)
                {
                    stuckSince = -1f;
                    if (++teleportsAtGoal > 3)
                    {
                        Note($"gave up on '{what}' for 30 s (can't reach it)");
                        giveUp?.Invoke();
                        teleportsAtGoal = 0;
                        hasGoal = false;
                        return false;
                    }
                    Teleport(target, stop);
                }
                return false;
            }

            // Walks into a thing's trigger (a touch only counts on the way in: back off a step first if already in).
            private void WalkInto(GameObject thing, float dt, string what)
            {
                int id = thing.GetInstanceID();
                var c = Centre(thing);
                if (touchedAt.TryGetValue(id, out var at) && Time.time - at < 1.2f)
                {
                    // Just touched: step back a little before going in again.
                    var away = Head() - c;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = Vector3.back;
                    WalkTo(c + away.normalized * 1.4f, 0.2f, dt, what + " (back off)");
                    return;
                }
                float reach = 0.15f;
                var col = thing.GetComponentInChildren<Collider>();
                if (col != null) reach = Mathf.Max(0.15f, Mathf.Min(col.bounds.extents.x, col.bounds.extents.z) * 0.8f);
                if (WalkTo(c, reach, dt, what))
                {
                    touchedAt[id] = Time.time;
                    touches++;
                    Did(what);
                }
            }

            private void Teleport(Vector3 target, float stop)
            {
                var spot = target;
                if (NavMesh.SamplePosition(target, out var hit, 2f, NavMesh.AllAreas)) spot = hit.position;
                var head = Head();
                var off = head - target;
                off.y = 0f;
                spot += off.sqrMagnitude > 0.01f ? off.normalized * Mathf.Max(0.3f, stop * 0.8f) : Vector3.back * 0.5f;
                bool was = cc != null && cc.enabled;
                if (was) cc.enabled = false;
                origin.transform.position += new Vector3(spot.x - head.x, 0f, spot.z - head.z);
                Physics.SyncTransforms();
                if (was) cc.enabled = true;
                lastPos = Head();
                teleports++;
                Note($"teleported (stuck) towards {goalWhat}");
            }

            private void Did(string what)
            {
                lastAction = what;
                lastActionAt = Time.time;
            }

            // How close to an enemy's middle a punch lands: its body's half width plus an arm.
            private static float ReachOf(EnemyHitDamage e)
            {
                float half = 0f;
                foreach (var c in e.GetComponentsInChildren<Collider>())
                {
                    if (c.isTrigger || !c.enabled) continue;
                    half = Mathf.Max(half, Mathf.Max(c.bounds.extents.x, c.bounds.extents.z));
                }
                return Mathf.Clamp(half + 0.7f, 0.8f, 3.5f);
            }

            private static float ReachOfThing(GameObject thing)
            {
                float half = 0f;
                foreach (var c in thing.GetComponentsInChildren<Collider>())
                {
                    if (c.isTrigger || !c.enabled) continue;
                    half = Mathf.Max(half, Mathf.Max(c.bounds.extents.x, c.bounds.extents.z));
                }
                return Mathf.Clamp(half + 0.7f, 0.9f, 3.5f);
            }

            private void Punch(EnemyHitDamage e)
            {
                if (Time.time < nextPunch) return;
                nextPunch = Time.time + PunchEvery;
                // The player's own hit: EXP, reactions and deaths as from a fist.
                e.TakeBlast(PunchOn(e), e.BodyCenter, 0.5f, true);
                punches++;
            }

            // The boss: a wooden hammer's hits (2, every third one a hard 4), on the part of it nearest the player, as anyone
            // hits what's in front of them. (At its middle they all landed on the pumpkin butt, whose Hit Zone lets a fifth
            // through: 2026-12-23, 720 s and it still stood.)
            private void HammerBoss(EnemyHitDamage e)
            {
                if (Time.time < nextPunch) return;
                nextPunch = Time.time + PunchEvery;
                var head = Head();
                var at = e.BodyCenter;
                float best = float.MaxValue;
                foreach (var c in e.GetComponentsInChildren<Collider>())
                {
                    if (!c.enabled || c.isTrigger || HitZone.ShareOf(c) < 0.99f) continue;
                    var near = c.bounds.ClosestPoint(head);
                    float d = (near - head).sqrMagnitude;
                    if (d < best) { best = d; at = c.bounds.center; }
                }
                e.TakeBlast(e.Toughness * (++punchNo % 3 == 0 ? 4f : 2f), at, 0.5f, true);
                punches++;
                if (Time.time < bossNote) return;
                bossNote = Time.time + 30f;
                var h = HealthOf(e.gameObject);
                Note($"the boss has {(h != null ? h.Value : -1f):F0} health left");
            }

            private float bossNote;

            // A blast's damage is divided by the Toughness and made whole: times the Toughness, it lands as 1 or 2.
            private float PunchOn(EnemyHitDamage e) =>
                HumanPunches ? e.Toughness * (++punchNo % 3 == 0 ? 2f : 1f) : PunchDamage;

            // A stage pumpkin without Enemy Hit Damage: its Health FSM loses 1 a punch (what its Damage FSM does).
            private void PunchThing(GameObject thing)
            {
                if (Time.time < nextPunch) return;
                nextPunch = Time.time + PunchEvery;
                punches++;
                var e = thing.GetComponentInParent<EnemyHitDamage>();
                if (e != null) { e.TakeBlast(PunchOn(e), e.BodyCenter, 0.5f, true); return; }
                var h = HealthOf(thing);
                if (h != null) h.Value -= 1f;
            }

            // ---------- finding things ----------

            private static readonly string[] StagePumpkinNames =
            {
                "pumpkin_Start", "Pumpkin_0", "Pumpkin_1", "Pumpkin_2", "Pumpkin_3", "Pumpkin_4", "Pumpkin_5", "Pumpkin_6",
                "Pumpkin_7", "-Wood_Barrels_Whack_Pumpkin_6-", "-Wood_Barrels_Whack_Pumpkin_7-",
            };

            private IEnumerable<GameObject> StagePumpkins()
            {
                foreach (var f in Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                {
                    if (!f.FsmName.EndsWith("Health")) continue;
                    string n = Clean(f.gameObject.name).Replace("Bad_", "").Replace("_Chaos", "");
                    if (Array.IndexOf(StagePumpkinNames, n) < 0) continue;
                    if ((n == "pumpkin_Start" || n == "Pumpkin_0") && state != "Stage 1 - The Start") continue;
                    if (n.StartsWith("-Wood_Barrels") && !state.StartsWith("Whack")) continue;
                    yield return f.gameObject;
                }
            }

            private static FsmFloat HealthOf(GameObject go)
            {
                foreach (var f in go.GetComponents<PlayMakerFSM>())
                {
                    if (!f.FsmName.EndsWith("Health")) continue;
                    var h = f.FsmVariables.FindFsmFloat("health");
                    if (h != null) return h;
                }
                return null;
            }

            private static readonly string[] NotEnemies =
            {
                "Door", "pumpkin_Start", "Pumpkin_0", "Pumpkin_1", "Pumpkin_2", "Pumpkin_3", "Pumpkin_4", "Pumpkin_5",
                "Pumpkin_6", "Pumpkin_7", "Bad_Pumpkin", "Pumpkin_On_Tree", "Pumpkin_Mob", "Pumpkin_Boss", "pumpkin_boss_Z",
                "Paint_Giant_Slime", "Pumpkin_Tree", "PumpkinTree",
            };

            // All = also the ones the bot set aside for a while (the stall shortcut and the leftover check count them:
            // 2026-12-08 run, the living room stall said "0 alive" with the roach boss still biting).
            private IEnumerable<EnemyHitDamage> AliveEnemies(bool all = false)
            {
                foreach (var e in Object.FindObjectsByType<EnemyHitDamage>(FindObjectsSortMode.None))
                {
                    if (e.IsDead || e.IsFurniture || !e.gameObject.activeInHierarchy || !e.CompareTag("Enemy")) continue;
                    if (!all && giveUpUntil.TryGetValue(e.GetInstanceID(), out var until) && Time.time < until) continue;
                    string n = Clean(e.name);
                    if (NotEnemies.Any(x => n.StartsWith(x) || n.Contains("Door"))) continue;
                    yield return e;
                }
            }

            private static GameObject Global(string name)
            {
                var v = FsmVariables.GlobalVariables.FindFsmGameObject(name);
                return v != null ? v.Value : null;
            }

            private static Vector3 Centre(GameObject go)
            {
                var rb = go.GetComponent<Rigidbody>();
                if (rb != null) return rb.worldCenterOfMass;
                var r = go.GetComponentInChildren<Renderer>();
                return r != null ? r.bounds.center : go.transform.position;
            }

            private static string Clean(string n) => n.Replace("(Clone)", "").Trim();

            private static string FirstLine(string s) => string.IsNullOrEmpty(s) ? "" : s.Split('\n')[0].Trim();

            // ---------- notes and the report ----------

            private void Note(string s)
            {
                string line = $"[{Time.time,7:F1} | {(Time.realtimeSinceStartup - startReal) / 60f,5:F1} min] {s}";
                log.AppendLine(line);
                if (s.StartsWith("STALL") || s.StartsWith("BOT ERROR") || s.StartsWith("SHORTCUT")) Debug.LogWarning("[Bot] " + s);
            }

            private void OnLog(string message, string stack, LogType type)
            {
                if (type == LogType.Log || message.StartsWith("[Bot]")) return;
                string key = type + ": " + (message.Length > 180 ? message.Substring(0, 180) : message);
                console.TryGetValue(key, out int n);
                console[key] = n + 1;
                if (n == 0) consoleWhere[key] = (state ?? "boot") + " | " + FirstLine(stack);
            }

            public void Finish(string why)
            {
                if (done) return;
                done = true;
                EditorApplication.update -= Tick;
                Application.logMessageReceived -= OnLog;
                if (person) PersonEnd();
                if (state != null) stages.Add((state, Time.time - stateSince, movedBy ?? "(still here)"));
                Note("finished: " + why);
                // What the run made that's still in the scene and outside CurrentlySpawnedStuffs (no clean-up reaches it).
                try
                {
                    endLeaks.Clear();
                    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    {
                        if (t.parent != null) continue;
                        int id = t.gameObject.GetInstanceID();
                        if (staticObjects.Contains(id) || !bornIn.TryGetValue(id, out var born) || Ignored(born.name)) continue;
                        endLeaks.Add($"{born.name} (first seen in `{born.stage}`)");
                    }
                }
                catch (Exception) { }
                try { WriteReport(why); }
                catch (Exception e) { Debug.LogError("[Bot] report failed: " + e.Message); }
                if (EditorApplication.isPlaying)
                {
                    var pc = Game.Locomotion.PcControls.Active;
                    if (pc != null) pc.enabled = true;
                }
                if (Game.Saving.SaveManager.Profile == Profile)
                {
                    DeleteSaves();
                    // The game goes on in Play on this profile and saves again (2026-12-09: the folder was back a moment
                    // after the report): delete it once more a few seconds after Play ends.
                    EditorApplication.playModeStateChanged -= DeleteAfterPlay;
                    EditorApplication.playModeStateChanged += DeleteAfterPlay;
                }
                runner = null;
            }

            private static void DeleteSaves()
            {
                string dir = Path.Combine(Application.persistentDataPath, "Saves", Profile);
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
                catch (Exception e) { Debug.LogWarning("[Bot] couldn't delete " + dir + ": " + e.Message); }
            }

            private static void DeleteAfterPlay(PlayModeStateChange change)
            {
                if (change != PlayModeStateChange.EnteredEditMode) return;
                EditorApplication.playModeStateChanged -= DeleteAfterPlay;
                double at = EditorApplication.timeSinceStartup + 5.0;
                EditorApplication.CallbackFunction wait = null;
                wait = () =>
                {
                    if (EditorApplication.timeSinceStartup < at) return;
                    EditorApplication.update -= wait;
                    DeleteSaves();
                    Debug.Log("[Bot] Saves/" + Profile + " deleted after Play.");
                };
                EditorApplication.update += wait;
            }

            private void WriteReport(string why)
            {
                Directory.CreateDirectory(ReportFolder);
                string path = Path.Combine(ReportFolder, $"PlayThroughBot_{stamp}.md");
                var sb = new StringBuilder();
                float minutes = (Time.realtimeSinceStartup - startReal) / 60f;
                sb.AppendLine($"# Play-through bot, {DateTime.Now:yyyy-MM-dd HH:mm}");
                sb.AppendLine();
                sb.AppendLine($"**Result:** {why}. {minutes:F1} real minutes, {stages.Count} stage changes, {roomReports.Count} rooms checked.");
                sb.AppendLine();
                sb.AppendLine($"Bot: walked {walked:F0} m, {teleports} teleports (stuck), {touches} touches, {punches} punches, {lifts} hats lifted, **{shortcuts} shortcuts**. Saves/{Profile} deleted.");
                sb.AppendLine();
                sb.AppendLine("## Main game and gates");
                sb.AppendLine();
                if (gateResults.Count == 0) sb.AppendLine("- (nothing finished)");
                foreach (var g in gateResults) sb.AppendLine(g);
                if (strict) sb.AppendLine($"- Acceptance run: no shortcuts outside a gate's own yard; bonus offers: {boards}. A FAILED result above = stuck there.");
                foreach (var a in answers) sb.AppendLine("- " + a);
                foreach (var old in new[] { "Prepare_Whack_6", "Whack 6", "Whack 7" }) if (seen.Contains(old)) sb.AppendLine($"- The barrel fight's state `{old}` ran.");
                if (gate > 0 && !gateResults.Any(g => g.StartsWith($"- **Gate {gate}:"))) sb.AppendLine($"- **Gate {gate}:** not finished ({why}).");
                sb.AppendLine();
                sb.AppendLine($"Pictures: {shotNo} in `{picDir}` (numbered in order, named by stage).");
                sb.AppendLine();
                if (person) PersonReport(sb);
                else {
                sb.AppendLine("## Player damage (god mode on; the bot never dodges or blocks)");
                sb.AppendLine();
                sb.AppendLine($"Punches: {(HumanPunches ? "a player's (1, every third one 2)" : PunchDamage + " a punch")}. Hurt {hurtTotal:F0} in all, healed {healTotal:F0}. A {PlayerStartHealth:F0}-health player taking the same: **{downs} downs**{(downs > 0 ? " (in " + string.Join(", ", downsAt.Select(d => "`" + d + "`")) + ")" : "")}.");
                sb.AppendLine();
                foreach (var kv in hurtIn.OrderByDescending(k => k.Value).Take(12))
                    sb.AppendLine($"- {kv.Value:F0} in `{kv.Key}`");
                sb.AppendLine();
                }
                sb.AppendLine("## Rooms: what each room made that was still there after its clean-up stage");
                sb.AppendLine();
                if (roomReports.Count == 0) sb.AppendLine("- (no room finished)");
                foreach (var r in roomReports) sb.AppendLine(r);
                sb.AppendLine();
                sb.AppendLine("## At the end: things the run made at the scene's top (outside CurrentlySpawnedStuffs: no clean-up removes them)");
                sb.AppendLine();
                if (endLeaks.Count == 0) sb.AppendLine("- none");
                foreach (var g in endLeaks.GroupBy(x => x)) sb.AppendLine($"- {g.Count()} x {g.Key}");
                sb.AppendLine();
                sb.AppendLine("## Stages in order");
                sb.AppendLine();
                sb.AppendLine("| # | Stage | Seconds | Moved on by |");
                sb.AppendLine("|---|---|---|---|");
                for (int i = 0; i < stages.Count; i++)
                    sb.AppendLine($"| {i + 1} | {stages[i].name} | {stages[i].seconds:F1} | {stages[i].by} |");
                sb.AppendLine();
                var missed = allStates.Where(s => !seen.Contains(s)).ToList();
                sb.AppendLine($"## GAMESTAGES coverage: {seen.Count} of {allStates.Length} states seen");
                sb.AppendLine();
                sb.AppendLine("Not seen this run: " + (missed.Count > 0 ? string.Join(", ", missed.Select(m => "`" + m + "`")) : "none") + ".");
                sb.AppendLine();
                sb.AppendLine($"## Console: {console.Count} different warnings/errors");
                sb.AppendLine();
                foreach (var kv in console.OrderByDescending(k => k.Key.StartsWith("Error") || k.Key.StartsWith("Exception")).ThenByDescending(k => k.Value))
                    sb.AppendLine($"- {kv.Value} x {kv.Key.Replace("\n", " ")} (first in {consoleWhere[kv.Key]})");
                File.WriteAllText(path, sb.ToString());
                File.WriteAllText(Path.ChangeExtension(path, null) + "_log.txt", log.ToString());
                Debug.Log($"[Bot] {why}. Report: {path}");
            }
        }
    }
}
