using System.Collections;
using System.Linq;
using Game.Bonus;
using Game.PlayGround;
using Game.Runner;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Adventure
{
    /// <summary>Shooting Slimes by itself: no pot, no seed. The bow taken is the difficulty; slams in the face, fewer is better.</summary>
    public class ShootingSlimesGame : FreeGame
    {
        private ShootingSlimesStage stage;

        public override bool OwnTravel => true;

        protected override string Start()
        {
            var here = Play.Origin.transform.position;
            stage = ShootingSlimesStage.StartStage(A.prefab.GetComponent<ShootingSlimesStage>(), A.at, null, here, here + Vector3.forward * 40f);
            return stage != null ? null : "one is running";
        }

        // (Its numbers are read after it has gone: they're its own fields, not the engine's.)
        private bool Was => !ReferenceEquals(stage, null);

        public override bool Over => stage == null;
        public override bool Scored => Was && stage.Won;
        public override int Score => Was ? stage.FaceHits : 0;
        public override string BestKey => A.id + (Was && stage.Hard ? ":Hard" : ":Easy");
        public override string Line => !Was ? "" :
            $"SURVIVED {Clock(stage.Elapsed)}   {(stage.Hard ? "HARD" : "EASY")} BOW\nIN THE FACE {stage.FaceHits}   SHOTS STOPPED {stage.Interrupts}";
    }

    /// <summary>The snowman's bridge by itself: seconds left at the end of it.</summary>
    public class BridgeGame : FreeGame
    {
        private DarumaStage stage;
        private float left;

        public override bool OwnTravel => true;

        protected override string Start()
        {
            stage = SpecialStage3Trigger.StartStage(A.prefab.GetComponent<DarumaStage>(), A.at, null, 0.3f);
            if (stage == null) return "one is running";
            stage.BackWhenDone = true;
            stage.WinPieces = 0;
            return null;
        }

        public override void Tick()
        {
            if (stage != null && !stage.Over && stage.Started) left = stage.TimeLeft;
        }

        private bool Won => !ReferenceEquals(stage, null) && stage.Won;
        public override bool Over => stage == null || stage.Finished;
        public override bool Scored => Won;
        public override int Score => Won ? Mathf.CeilToInt(left) : 0;
        public override string Line => (Won ? $"ACROSS!   {Mathf.CeilToInt(left)} SECONDS LEFT" : "NOT THIS TIME") +
                                       $"\nFALLS {(ReferenceEquals(stage, null) ? 0 : stage.Falls)}";
    }

    /// <summary>The snowball bowling by itself: the lanes picked are the difficulty; rounds won, times the lanes.</summary>
    public class BowlingGame : FreeGame
    {
        private Balls.BallValleyGate gate;
        private GameObject off;
        private Coroutine run;
        private bool done;
        private int won, played, lanes = 1;

        public override bool OwnTravel => true;

        protected override string Start()
        {
            // The gate itself never wakes up (it's made under something switched off): only its bowling runs, here.
            off = new GameObject("Free Play Bowling");
            off.SetActive(false);
            gate = Object.Instantiate(A.prefab, off.transform).GetComponentInChildren<Balls.BallValleyGate>(true);
            if (gate == null) return "no Ball Valley Gate";
            run = Play.StartCoroutine(Bowl());
            return null;
        }

        private IEnumerator Bowl()
        {
            yield return gate.PracticeBowling(Play);
            done = true;
        }

        public override void Tick()
        {
            if (gate == null) return;
            won = gate.BowlingWon;
            played = gate.BowlingPlayed;
            if (Bowling.BowlingStage.Running != null) lanes = Bowling.BowlingStage.Running.PickTimes;
        }

        public override void End()
        {
            if (run != null) Play.StopCoroutine(run);
            if (gate != null)
            {
                if (gate.BowlingArena != null) Object.Destroy(gate.BowlingArena);
                WorldEdgeHold.Release(gate);
            }
            BowlingRollAssist.HelpShare = 1f;
            if (off != null) Object.Destroy(off);
        }

        public override bool Over => done;
        public override int Score => won * lanes;
        public override string Line => $"ROUNDS WON {won} OF {played}\nLANES {lanes}";
    }

    /// <summary>The back road by itself, from its gap: the score as its own board counts it. Caught ends it; nobody dies.</summary>
    public class BackRoadGame : FreeGame
    {
        private BackRoadRunner runner;
        private int score, metres, candies;
        private string line;

        protected override string Start()
        {
            runner = Object.FindObjectsByType<BackRoadRunner>(FindObjectsSortMode.None).FirstOrDefault(r => r.isActiveAndEnabled);
            if (runner == null) return "no back road here";
            runner.StartOfTheRoad(out var at, out var outward);
            Put(at + outward * 1.5f, Quaternion.LookRotation(outward).eulerAngles.y);
            return runner.StartPractice() ? null : "the back road won't open";
        }

        public override void Tick()
        {
            if (runner == null) return;
            score = Mathf.Max(score, runner.Score);
            metres = Mathf.Max(metres, runner.Metres);
            candies = Mathf.Max(candies, runner.Candies);
        }

        public override void End()
        {
            if (runner != null) runner.EndPractice();
        }

        public override float ResultsAfter => 2.2f;
        public override bool Over => runner == null || runner.Now == BackRoadRunner.Phase.Caught;
        public override int Score => score;
        // Its results: how far, the furthest before (here or on the board), and what comes further on.
        public override string Line
        {
            get
            {
                if (line != null) return line;
                int best = Mathf.Max(FreePlayBests.Most("metres of " + A.id, metres), RunnerScores.BestMetres());
                string next = RunnerExtras.NextScenery(metres);
                line = $"{metres} METRES   {(metres > best ? "FURTHEST YET!" : "BEST " + best)}\nSCORE {score}   {candies} CANDIES";
                if (next.Length > 0) line += "\nNEXT: " + next;
                return line;
            }
        }
    }

    /// <summary>
    /// Ball Valley by itself. Classic: all its rules, against the closing field; less time is better. Peaceful: nothing rolls
    /// unless the player makes it, nothing closes, nothing hurts, no clock.
    /// The valley is built round the world's middle, so the rooftop stands aside meanwhile (Free Play does that).
    /// </summary>
    public class BallValleyGame : FreeGame
    {
        private readonly bool peaceful;
        private Balls.BallValleyGate gate;
        private int pocketed;
        private float clock, from;

        public BallValleyGame(bool peaceful) => this.peaceful = peaceful;

        public override bool NeedsMiddle => true;

        protected override string Start()
        {
            Balls.BallValleyGate.Free = peaceful ? Balls.BallValleyGate.FreeMode.Peaceful : Balls.BallValleyGate.FreeMode.Classic;
            // (Where the campaign puts it.)
            gate = Make<Balls.BallValleyGate>(A.prefab, Vector3.zero);
            Balls.BallValleyGate.Free = Balls.BallValleyGate.FreeMode.No;
            if (gate == null) return "no Ball Valley Gate";
            Put(Vector3.zero, 0f);
            from = Time.time;
            var cue = AdventureSettings.I.games.cue;
            if (peaceful && cue != null)
            {
                var stand = new GameObject("Free Play Cue");
                stand.transform.SetParent(FreePlay.Holder(), false);
                var supply = stand.AddComponent<FreeSupply>();
                supply.most = 1;
                supply.Add(cue, new Vector3(0.7f, 1.05f, 0.35f));
            }
            return null;
        }

        public override IEnumerator Settle() { yield return new WaitForSeconds(0.8f); }

        public override void Tick()
        {
            // The quiet game's own board, where it began: it has no end but the player's.
            if (peaceful && !enough && side == null && !ChoiceBoard.IsOpen && !Menus.PauseMenu.IsPaused)
                side = ChoiceBoard.Open(A.title, "Take your time.", new[]
                {
                    new ChoiceBoard.Choice { id = "rack", title = "SET THEM UP AGAIN", small = true },
                    new ChoiceBoard.Choice { id = "done", title = "DONE", small = true },
                }, id =>
                {
                    if (id == "rack") Play.Again();
                    else enough = true;
                    return true;
                }, new Vector3(-1.2f, 1.4f, 0.5f));
            if (gate == null || gate.FreeDone) return;
            pocketed = gate.Pocketed;
            clock = peaceful ? Time.time - from : gate.Clock;
        }

        private bool enough;
        private ChoiceBoard side;

        public override void End()
        {
            if (side != null) side.Close();
        }

        private bool Won => gate != null && gate.FreeWon;
        public override bool Over => gate == null || gate.FreeDone || enough;
        public override bool Endless => peaceful;
        public override bool Scored => Won && !peaceful;
        public override int Score => Mathf.CeilToInt(clock);
        public override string Line => (Won ? "ALL IN!" : peaceful ? "A QUIET GAME" : "THE HOLES MET") +
                                       $"\nBALLS IN {(gate != null ? gate.Pocketed : pocketed)}   TIME {Clock(clock)}";
    }
}
