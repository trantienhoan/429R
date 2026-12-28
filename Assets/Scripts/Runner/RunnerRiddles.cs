using Game.Bonus;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The back road's riddle gates (plan/game/429-Runner-Riddle-Gates.md, 2026-12-26): now and then a castle wall with three
    /// doors stands across the road, with a small sum, a count or a pattern over them and an answer on each door. Run through
    /// the right one: it bursts and candies lie behind it. The wrong one: BONK, one stumble, and the right answer is shown.
    /// - The answer is the lane the head is in as it passes a line a little before the wall: no hand, no button, no word.
    /// - Every right one has candies, the third in a row more; the fifth a Fairy Shield too, the tenth a Candy Magnet; and round again. A wrong one starts over.
    /// - No fair chance to read it (a bug on the face, the giant's roar, looked away, too late): the wall just goes.
    /// Only the run by itself, only with Riddles on in Back Road Pacing. It sits on the road's object and goes with it; Back
    /// Road Runner calls Tick once a frame of the chase, after the barrels and bugs.
    /// </summary>
    public class RunnerRiddles : MonoBehaviour
    {
        public enum Step { Between, Blank, Asking, After }

        private BackRoadRunner runner;
        private RunnerRoad road;
        private RunnerGatePlan plan;
        private RiddleRules rules;
        private RiddleGateLook look;
        private RunnerGateWall wall;
        private RunnerPuzzles puzzles;
        private readonly RunnerPuzzle puzzle = new();
        private RunnerGatePlan.Gate gate;
        private AudioSource voice;
        private int gateId = -1, lastKey, lane = -1;
        private float up, seen, lastX, lastZ, askedAt, answeredAt = -100f;
        private bool known, called, began, stopped;

        public Step Now { get; private set; }
        /// <summary>A question is up: nothing else goes over the road.</summary>
        public bool Asking => Now == Step.Asking;
        public RunnerPuzzle Puzzle => puzzle;
        public RunnerGatePlan.Gate Gate => gate;
        /// <summary>The door that is lit (-1: none).</summary>
        public int Lit => lane;
        /// <summary>Right answers in a row.</summary>
        public int Streak { get; private set; }
        public int Shown { get; private set; }
        public int Rights { get; private set; }
        public int Wrongs { get; private set; }
        public int Skipped { get; private set; }
        public int Saved { get; private set; }
        /// <summary>For tests: what the last wall came to ("right", "wrong", "saved", "skipped: ...").</summary>
        public string Last { get; private set; } = "";
        public float LastUp { get; private set; }
        public float LastSeen { get; private set; }
        public int WallRenderers => wall.Renderers;

#if UNITY_EDITOR
        /// <summary>Tests: only this kind of riddle, and the streak to go on from (-1: as it is). Editor only.</summary>
        public static PuzzleKind? Only;
        public static int StreakFrom = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Only = null;
            StreakFrom = -1;
        }
#endif

        /// <summary>Made with the road (a calm moment): the wall, its sounds and effects are ready before the chase.</summary>
        public static RunnerRiddles Begin(BackRoadRunner runner, RunnerRoad road, bool snow)
        {
            if (road == null || road.Gates == null) return null;
            var look = road.Gates.rules.look;
            if (look == null || !look.Whole)
            {
                Debug.LogWarning("[Riddle] The look isn't whole: run Tools > 429 Game > Runner > Riddle Gates > Set Up. No riddles this run.", runner);
                return null;
            }
            var riddles = road.gameObject.AddComponent<RunnerRiddles>();
            riddles.runner = runner;
            riddles.road = road;
            riddles.plan = road.Gates;
            riddles.rules = road.Gates.rules;
            riddles.look = look;
            riddles.puzzles = new RunnerPuzzles(road.Gates.Seed);
            riddles.wall = new RunnerGateWall(road.transform, look, snow);
            riddles.wall.Warm();
            var sound = new GameObject("Riddle Sound");
            sound.transform.SetParent(road.transform, false);
            riddles.voice = sound.AddComponent<AudioSource>();
            riddles.voice.playOnAwake = false;
            riddles.voice.spatialBlend = 0f;
            foreach (var clip in new[] { look.right, look.wrong, look.prize }) if (clip != null) clip.LoadAudioData();
            return riddles;
        }

        private void Update()
        {
            if (wall == null) return;
            // The run is over, however it ended: nothing stays.
            if (began && !stopped && runner.Now != BackRoadRunner.Phase.Chasing) Stop();
            wall.Tick(Time.deltaTime);
        }

        /// <summary>The run is over: the wall and its signs go at once.</summary>
        public void Stop()
        {
            stopped = true;
            Now = Step.Between;
            wall.Hide();
            if (voice != null) voice.Stop();
        }

        private void OnDestroy() => wall?.Dispose();

        /// <summary>He caught the player: was it a riddle's doing?</summary>
        public void Caught()
        {
            if (Time.time - answeredAt < 3f) StageLog.Count("caught by a riddle");
        }

        // ---------- each frame of the chase ----------

        /// <summary>Me: the head, in the road's space. Hit: something else bumped the player this very frame.</summary>
        public void Tick(Vector3 me, float dt, bool hit)
        {
            began = true;
            if (stopped || dt <= 0f) return;
            float beforeX = lastX, beforeZ = lastZ;
            // Tracking came back, or something moved the player: from here on again, and nothing in between counts.
            bool jumped = !known || Mathf.Abs(me.z - beforeZ) > 20f * dt + 1f;
            known = true;
            lastX = me.x;
            lastZ = me.z;
            switch (Now)
            {
                case Step.Between:
                    if (wall.Free) Next(me.z);
                    break;
                case Step.Blank:
                    if (me.z >= gate.plane) Skip("came in too late");
                    else if (me.z >= gate.readFrom) Ask();
                    break;
                case Step.Asking:
                    Ask(me, beforeX, beforeZ, dt, jumped, hit);
                    break;
                case Step.After:
                    // Behind the player it goes down, before the giant is there.
                    if (me.z > gate.s + 1.2f) wall.Down();
                    if (wall.Free) Now = Step.Between;
                    break;
            }
        }

        // The next wall the road has planned: it stands there long before it can be seen.
        private void Next(float z)
        {
            foreach (var g in plan.Fixed)
            {
                if (g.id <= gateId) continue;
                gateId = g.id;
                if (g.readFrom < z) continue;   // (jumped over it)
                gate = g;
                PuzzleKind? only = null;
#if UNITY_EDITOR
                only = Only;
                if (StreakFrom >= 0) Streak = StreakFrom;
                StreakFrom = -1;
#endif
                puzzles.Make(puzzle, g.id, g.s, Shown == 0, lastKey, only);
                lastKey = puzzle.Key;
                wall.Stand(g.s);
                Now = Step.Blank;
                return;
            }
        }

        private void Ask()
        {
            up = seen = 0f;
            lane = -1;
            called = false;
            askedAt = Time.time;
            wall.Ask(puzzle, Shown == 0);
            Shown++;
            StageLog.Count("riddles");
            Now = Step.Asking;
        }

        private void Ask(Vector3 me, float beforeX, float beforeZ, float dt, bool jumped, bool hit)
        {
            up += dt;
            if (!road.BugOnFace && InView()) seen += dt;
            if (runner.RoaredAt >= askedAt)
            {
                Skip("the giant's roar");
                return;
            }
            if (jumped)
            {
                if (me.z >= gate.plane) Skip("jumped past it");
                return;
            }
            if (me.z >= gate.plane)
            {
                // Through the line: the lane the head was in right there.
                float u = me.z > beforeZ ? Mathf.Clamp01((gate.plane - beforeZ) / (me.z - beforeZ)) : 1f;
                Light(Mathf.Lerp(beforeX, me.x, u));
                Answer(hit);
                return;
            }
            Light(me.x);
            float speed = Mathf.Max(1f, road.PlayerSpeed), left = (gate.plane - me.z) / speed;
            if (called || left > rules.lastCall) return;
            // The last moment it can still go without being in the way: was it fair?
            called = true;
            if (road.BugOnFace) Skip("a bug on the face");
            else if (up + left < rules.leastUp) Skip("too little time");
            else if (seen + left < rules.leastSeen) Skip("not in view");
        }

        private void Light(float x)
        {
            int now = RunnerGatePlan.LaneAt(x, lane, rules.hold);
            if (now == lane) return;
            lane = now;
            wall.Light(lane);
        }

        // Roughly ahead is enough: most of a headset's view, and a bit.
        private bool InView()
        {
            var way = wall.PanelAt - runner.HeadPosition;
            return Vector3.Dot(way.normalized, runner.HeadForward) > 0.5f;
        }

        private void Skip(string why)
        {
            Skipped++;
            StageLog.Count("riddles let go");
            wall.Down();
            Over("skipped: " + why);
        }

        private void Over(string how)
        {
            Now = Step.After;
            Last = how;
            LastUp = up;
            LastSeen = seen;
            if (StageLog.On) Debug.Log($"[Riddle] {gate.id + 1} at {gate.s:0} m: {puzzle}. Up {up:0.0} s, seen {seen:0.0} s, door {lane}: {how}. Streak {Streak}.");
        }

        private void Answer(bool hit)
        {
            // (A bug landed on the face at the very last: nobody can answer like that.)
            if (road.BugOnFace)
            {
                Skip("a bug on the face");
                return;
            }
            answeredAt = Time.time;
            if (lane == puzzle.lane) Right();
            else Wrong(hit);
        }

        // ---------- right ----------

        private void Right()
        {
            Streak++;
            Rights++;
            StageLog.Count("riddles right");
            int turn = (Streak - 1) % 10 + 1;
            bool magnet = turn == 10, shield = turn == 5;
            Play(look.right, look.rightVolume);
            string gave = "";
            if (magnet || shield)
            {
                var kind = magnet ? RunnerExtras.Kind.Magnet : RunnerExtras.Kind.Shield;
                // (The magnet starts where the road's candies go on, so none of its seconds are lost.)
                if (runner.Extras != null && runner.Extras.Give(kind, gate.resume - 1f))
                {
                    gave = kind.ToString();
                    Play(look.prize, look.prizeVolume);
                }
                else Debug.LogWarning($"[Riddle] No {kind} to give (Stage Trials > Runner has no picture or ring for it): candies instead.", this);
            }
            wall.Burst(lane, Streak, magnet);
            // Candies behind every right door, the shield's and the magnet's too. No card to give: more of them instead.
            bool more = turn == 3 || (gave == "" && (magnet || shield));
            int fell = road.Treat(lane, gate.s + rules.treats.x, gate.s + rules.treats.y, more ? rules.moreCandies : rules.candies);
            StageLog.Count("riddle candies", fell);
            Over("right, " + (gave == "" ? "" : gave + " and ") + fell + " candies");
        }

        // ---------- wrong ----------

        private void Wrong(bool hit)
        {
            Streak = 0;
            Wrongs++;
            StageLog.Count("riddles wrong");
            wall.Bonk(lane, puzzle.Right);
            var at = road.transform.TransformPoint(new Vector3((lane - 1) * 1.6f, 0f, gate.s));
            var extras = runner.Extras;
            if (extras != null && extras.Shielded)
            {
                // The shield takes it, with its own sound and sparks.
                extras.Took(at);
                Saved++;
                StageLog.Count("riddles saved by the shield");
                Over("saved");
                return;
            }
            Play(look.wrong, look.wrongVolume);
            // (One stumble a frame is enough.)
            if (!hit) runner.DoorBump();
            Over("wrong");
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null) voice.PlayOneShot(clip, volume);
        }
    }
}
