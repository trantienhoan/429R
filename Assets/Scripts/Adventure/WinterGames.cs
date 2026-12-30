using System.Collections;
using System.Linq;
using Game.Bowling;
using Game.Coins;
using Game.Runner;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Adventure
{
    /// <summary>
    /// Ball Valley on the gate's list (docs/429-All-Gates-and-Runner.md section 5A, 2026-12-25): one card, and on it Peaceful
    /// or Battle. The pick stands on a small field of snow; then the valley is made for it. AGAIN is the same at once, the
    /// other button on the results is the other one. Bests: Battle's quickest win; Peaceful's fewest strokes, on the results.
    /// </summary>
    public class WinterValleyGame : FreeGame, ICoinGame
    {
        private static string next;
        private Balls.BallValleyGate gate;
        private ChoiceBoard board;
        private string mode;
        private int strokes = -1, bestStrokes;
        // The crash lane, a trial inside Peaceful (Smash Lane, 2026-12-28): with its own bests.
        private Balls.SmashLane lane;
        private int bestSmashed, bestChain;
        private static Balls.SmashLane.Rules Trial => GateGameSettings.I.smash;
        private static bool Offered => !Trial.on && Trial.offer && Trial.Ready && CoinLog.Playtest;
        private string LaneKey => A.id + " lane";
        private bool Lane => Trial.Ready && (Trial.on || (Offered && FreePlayBests.Setting(LaneKey) == "1"));
        private string LaneWords => Lane ? "PEACEFUL: CRASH LANE" : "PEACEFUL: AS BEFORE";

        public override bool NeedsMiddle => true;
        private bool Calm => mode == "peaceful";
        // (In the crash lane every ball that rolls in counts, so its points have a list of their own.)
        public string RankingKey => !Calm ? BestKey : gate != null && gate.Lane != null ? FreePlayBests.LanePoints : FreePlayBests.ValleyPoints;
        public bool RankingFastest => !Calm;
        public string RankingMode => Calm ? gate != null && gate.Lane != null ? "CRASH LANE" : "PEACEFUL" : gate != null && gate.Helped ? "BATTLE + HELP" : "BATTLE";
        private string pointsLine;

        protected override string Start()
        {
            mode = next;
            next = null;
            if (mode == null)
            {
                Floor(Vector3.zero, 14f, solid: true);
                Put(Vector3.zero, 0f);
                return null;
            }
            Balls.BallValleyGate.Free = Calm ? Balls.BallValleyGate.FreeMode.Peaceful : Balls.BallValleyGate.FreeMode.Classic;
            Balls.BallValleyGate.Club = GateGameSettings.I.valley;
            bool smash = Calm && Lane;
            Balls.BallValleyGate.Smash = smash ? Trial : null;
            // (Where the campaign puts it.)
            gate = Make<Balls.BallValleyGate>(A.prefab, Vector3.zero);
            Balls.BallValleyGate.Free = Balls.BallValleyGate.FreeMode.No;
            Balls.BallValleyGate.Club = null;
            Balls.BallValleyGate.Smash = null;
            if (gate == null) return "no Ball Valley Gate";
            Put(Vector3.zero, 0f);
            var cue = AdventureSettings.I.games.cue;
            if (cue != null)
            {
                var stand = new GameObject("Free Play Cue");
                stand.transform.SetParent(FreePlay.Holder(), false);
                var supply = stand.AddComponent<FreeSupply>();
                supply.most = 1;
                // (Not in the run-up to the crash lane's balls.)
                supply.Add(cue, smash ? new Vector3(1f, 1.05f, -4.6f) : new Vector3(0.7f, 1.05f, 0.35f));
            }
            return null;
        }

        public override IEnumerator Settle() { yield return new WaitForSeconds(mode == null ? 0.2f : 0.8f); }

        public override void Tick()
        {
            if (mode == null)
            {
                if (board == null && !Menus.PauseMenu.IsPaused) Ask();
                return;
            }
            RecordRack();
        }

        private void RecordRack()
        {
            if (!Calm || !Won || strokes >= 0) return;
            strokes = gate.Strokes;
            int points = gate.ChainPoints;
            int before = FreePlayBests.Most(RankingKey, points);
            pointsLine = before == 0 ? $"{points} PTS  /  First score!" :
                points > before ? $"{points} PTS  /  New best by {points - before}!" : $"{points} PTS  /  Best {before}";
            // (Kept as the most left of a thousand: the bests know no "fewest" beside a game's own.)
            if (gate.Lane != null)
            {
                lane = gate.Lane;
                bestSmashed = FreePlayBests.Most("crash lane 1 things in " + A.id, lane.Smashed);
                bestChain = FreePlayBests.Most("crash lane 1 chain in " + A.id, lane.LongestChain);
            }
            else bestStrokes = 1000 - FreePlayBests.Most("strokes under 1000 in " + A.id, 1000 - Mathf.Min(999, strokes));
        }

        private void Ask()
        {
            var pay = CoinSettings.I;
            var best = FreePlayBests.Best(A.id);
            var points = FreePlayBests.Best(Lane ? FreePlayBests.LanePoints : FreePlayBests.ValleyPoints);
            string last = FreePlayBests.Setting(A.id);
            board = ChoiceBoard.Open(A.title, "Punch them, or take the cue.", new[]
            {
                new ChoiceBoard.Choice { id = "peaceful", title = "PEACEFUL", line = points.HasValue ? $"Best {points} PTS. Chain all six!" : "Six balls. No clock, no danger.", tag = Tag(pay != null ? pay.rackPays : 0, last == "peaceful"), colour = new Color(0.16f, 0.42f, 0.16f) },
                new ChoiceBoard.Choice { id = "battle", title = "BATTLE", line = best is int b ? "Best: " + FreePlayBests.Say(A, b) : "15 balls, then the black ball.", tag = Tag(pay != null ? pay.bossPays : 0, last == "battle"), colour = new Color(0.5f, 0.12f, 0.1f) },
            }.Concat(Offered ? new[] { new ChoiceBoard.Choice { id = "lane", title = LaneWords, small = true } } : new ChoiceBoard.Choice[0]).ToArray(), id =>
            {
                if (id == "lane")
                {
                    FreePlayBests.Setting(LaneKey, Lane ? "0" : "1");
                    board.Allow("lane", true, LaneWords);
                    return false;
                }
                FreePlayBests.Setting(A.id, id);
                next = id;
                Play.Again();
                return true;
            });

            static string Tag(int coins, bool lastTime) => coins <= 0 ? lastTime ? "LAST TIME" : "" : coins + " COINS";
        }

        public override void End()
        {
            if (board != null) board.Close();
            if (gate != null && gate.Board_ != null) gate.Board_.Close();
        }

        private bool Done => gate != null && gate.FreeDone;
        private bool Won => Done && gate.FreeWon;
        public override bool Over => mode != null && (gate == null || gate.FreeDone);
        public override bool PlayedOut => Done;
        public override bool Scored => Won && !Calm;
        public override int Score => gate != null ? Mathf.CeilToInt(gate.Clock) : 0;
        public override string BestKey => gate != null && gate.Helped ? A.id + ":helped" : A.id;
        public override void OnAgain()
        {
            // (Again from the question itself: what was picked there stays.)
            if (mode != null) next = mode;
        }

        public override string Extra => Calm ? "PLAY BATTLE" : "PLAY PEACEFUL";
        public override void OnExtra() => next = Calm ? "battle" : "peaceful";

        /// <summary>One whole rack, or a won battle. Leaving, or time up, pays nothing.</summary>
        public CoinClaim? Claim => !Done ? null : Calm ? CoinClaim.Rack(gate.Pocketed, gate.balls) : CoinClaim.Battle(gate.FreeWon);

        public override string Line
        {
            get
            {
                if (gate == null) return "";
                if (Calm)
                {
                    // The final coroutine can finish after Tick but before Results.
                    RecordRack();
                    if (lane != null)
                        return $"{pointsLine}\nAll six in! {lane.Smashed} of {lane.Of} things smashed.\nLongest chain: {lane.LongestChain}. " +
                               (bestSmashed == 0 ? "" : lane.Smashed > bestSmashed || lane.LongestChain > bestChain ? "New best!" : $"Best: {bestSmashed}, chain {bestChain}.");
                    return $"{pointsLine}\nAll six in, {strokes} {(strokes == 1 ? "stroke" : "strokes")}.\n" + (bestStrokes >= 1000 ? "Your first rack here." : strokes < bestStrokes ? $"New best! Before: {bestStrokes}" : $"Best: {bestStrokes} strokes");
                }
                return (gate.FreeWon ? "All in, and the black ball too!" : "The holes met.") + $"\nBalls in: {gate.Pocketed} of {gate.balls} \u2022 {Clock(gate.Clock)}";
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => next = null;
    }

    /// <summary>
    /// Snow Bowling on the gate's list (docs/429-All-Gates-and-Runner.md section 5B, 2026-12-25): one lane and straight in; a
    /// small button beside the stands changes the lanes till the first ball rolls. Its best is the points, for each number of
    /// lanes. The arena stands far out, as the campaign's bonus does.
    /// </summary>
    public class SnowBowlingGame : FreeGame, ICoinGame
    {
        private static bool sameAgain;
        private SnowBowling game;
        private ChoiceBoard side;
        private int lanes = 1;
        private bool asked;

        protected override string Start()
        {
            if (!int.TryParse(FreePlayBests.Setting(A.id), out lanes)) lanes = 1;
            asked = sameAgain;
            sameAgain = false;
            game = SnowBowling.Open(A.prefab, A.at, FreePlay.Holder(), GateGameSettings.I.bowling, lanes, out string why);
            if (game == null) return why;
            WorldEdgeHold.Hold(game);
            Put(game.Middle, 45f);
            return null;
        }

        // (Its lanes are laid out in its first frames: then the player looks down the middle of them.)
        public override IEnumerator Settle()
        {
            yield return null;
            yield return null;
            Turn();
            yield return new WaitForSeconds(0.6f);
        }

        private void Turn() => Put(game.Middle, Quaternion.LookRotation(game.Facing).eulerAngles.y);

        public override void Tick()
        {
            if (game == null) return;
            if (game.Begun || Menus.PauseMenu.IsPaused)
            {
                if (side != null) side.Close();
                side = null;
                return;
            }
            if (asked || side != null || ChoiceBoard.IsOpen) return;
            var way = Quaternion.LookRotation(game.Facing);
            side = ChoiceBoard.Open(A.title, "Roll a ball to begin.", new[] { new ChoiceBoard.Choice { id = "lanes", title = Words, small = true } }, id =>
            {
                lanes = lanes % 3 + 1;
                FreePlayBests.Setting(A.id, lanes.ToString());
                game.UseLanes(lanes);
                side.Allow("lanes", true, Words);
                return false;
            }, game.Middle + way * new Vector3(-1.5f, 1.35f, 1.1f));
        }

        private string Words => "LANES: " + lanes;

        public override void End()
        {
            if (side != null) side.Close();
            if (game != null) WorldEdgeHold.Release(game);
        }

        private bool Done => game != null && game.Over;
        public override bool Over => game == null || game.Over;
        public override bool PlayedOut => Done;
        public override bool Scored => Done;
        public override int Score => game != null ? game.Points : 0;
        public override string BestKey => A.id + ":" + (game != null ? game.Lanes : lanes);
        public string RankingMode => game != null && game.Lanes == 1 ? "1 LANE" : $"{(game != null ? game.Lanes : lanes)} LANES";
        public override string Extra => "OTHER LANES";
        public override void OnExtra() => sameAgain = false;
        public override void OnAgain() => sameAgain = true;

        /// <summary>One set, all three rounds of it, paid once.</summary>
        public CoinClaim? Claim
        {
            get
            {
                if (!Done) return null;
                var claim = CoinClaim.Bowling(game.RoundsWon, game.RoundsPlayed >= 3, game.Strikes > 0, game.Spares > 0);
                claim.mode = game.Lanes + (game.Lanes == 1 ? " lane" : " lanes");
                return claim;
            }
        }

        public override string Line => game == null ? "" :
            $"Rounds won {game.RoundsWon} of 3\n{game.Strikes} {(game.Strikes == 1 ? "strike" : "strikes")} \u2022 {game.Spares} {(game.Spares == 1 ? "spare" : "spares")} \u2022 {game.Points} points";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => sameAgain = false;
    }
}
