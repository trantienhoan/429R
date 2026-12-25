using System.Collections.Generic;
using Game.Bonus;
using Game.Gates;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Adventure
{
    /// <summary>
    /// A bout in the boxing club: the gate's own ring, crowd and floor without the gate (its flow never wakes up), and one
    /// Sparring Round with its own terms: no chest, no candies paid, no health taken, no K.O. event.
    /// </summary>
    public abstract class BoxingGame : FreeGame
    {
        protected SparringRound Round { get; private set; }
        private SparringRingKeepIn ropes;
        private Transform ring;

        // The level of the last fight in each game, so a rematch starts at once.
        protected static readonly Dictionary<string, PumpkinBoxer.Level> Picked = new();

        protected GameObject Club()
        {
            var place = Floor(A.at, 24f, false, false);
            var prefab = AdventureSettings.I.gates.club;
            if (prefab == null) return place;
            // Made under something switched off: the gate's own script goes before it ever wakes up.
            var off = new GameObject("Free Play Club");
            off.SetActive(false);
            var club = Object.Instantiate(prefab, A.at, Quaternion.identity, off.transform);
            var gate = club.GetComponent<BoxingGate>();
            if (gate != null) Object.DestroyImmediate(gate);
            ring = club.transform.Find("Ring");
            CloseMiddle(club.transform.Find("Plaza Floor"));
            club.transform.SetParent(place.transform, true);
            Object.Destroy(off);
            return place;
        }

        // The plaza floor is open in the middle (the rooftop's own round stone lies there). Here it's closed with the same stone:
        // the floor's picture has it, laid flat over its 16 m.
        private static Mesh middle;

        private static void CloseMiddle(Transform plaza)
        {
            if (plaza == null || !plaza.TryGetComponent<MeshRenderer>(out var stone)) return;
            if (middle == null)
            {
                const int Sides = 48;
                const float Radius = 2.21f, Across = 16f;
                var points = new Vector3[Sides + 1];
                var picture = new Vector2[Sides + 1];
                var up = new Vector3[Sides + 1];
                var faces = new int[Sides * 3];
                for (int i = 0; i <= Sides; i++)
                {
                    float turn = i * 2f * Mathf.PI / Sides;
                    points[i] = i == Sides ? Vector3.zero : new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * Radius;
                    picture[i] = new Vector2(points[i].x / Across + 0.5f, points[i].z / Across + 0.5f);
                    up[i] = Vector3.up;
                    if (i == Sides) continue;
                    faces[i * 3] = Sides;
                    faces[i * 3 + 1] = (i + 1) % Sides;
                    faces[i * 3 + 2] = i;
                }
                middle = new Mesh { name = "Club Middle", vertices = points, uv = picture, normals = up, triangles = faces };
                middle.RecalculateTangents();
            }
            var disc = new GameObject("Club Middle");
            disc.transform.SetParent(plaza, false);
            disc.AddComponent<MeshFilter>().sharedMesh = middle;
            disc.AddComponent<MeshRenderer>().sharedMaterial = stone.sharedMaterial;
        }

        protected string Fight(SparringRound.Bout bout)
        {
            SparringRound.Custom = bout;
            Round = Make<SparringRound>(A.prefab, A.at + Vector3.forward * 0.4f);
            SparringRound.Custom = null;
            if (Round == null) return "no Sparring Round in " + A.prefab.name;
            Round.gameObject.AddComponent<Game.Leveling.SpecialStageStats>();
            return null;
        }

        public override void Tick()
        {
            // The ropes hold him and the player in, as the Christmas ring's do.
            if (ring == null || Round == null || Round.Man == null) return;
            if (ropes == null) ropes = ring.gameObject.AddComponent<SparringRingKeepIn>();
            ropes.man = Round.Man.transform;
        }

        public override bool Over => Round == null || Round.FightOver;

        protected string Hits => $"HITS {Round.Hits}   KNOCKDOWNS {Round.Downs}";

        public static string LevelName(PumpkinBoxer.Level l) => l == PumpkinBoxer.Level.Devil ? "EXPERT" : l == PumpkinBoxer.Level.Hard ? "HARD" : "EASY";
    }

    /// <summary>
    /// Quick Fight: one man, one 28 s round, three knockdowns end it. The level's three heads come up the first time; a rematch
    /// is the same level at once. Points: a hit 1, a knockdown 5, a K.O. 20 and one for each second left.
    /// </summary>
    public class QuickFightGame : BoxingGame
    {
        protected override string Start()
        {
            Club();
            Put(A.at + Vector3.back * 1.1f, 0f);
            return Fight(new SparringRound.Bout
            {
                rounds = 1,
                seconds = 28f,
                level = Picked.TryGetValue(A.id, out var last) ? last : null,
                koKnockdowns = 3,
            });
        }

        public override void Tick()
        {
            base.Tick();
            if (Round != null && Round.Man != null) Picked[A.id] = Round.Level;
        }

        public override int Score => Round == null ? 0 : Round.Hits + Round.Downs * 5 + (Round.KnockedOut ? 20 + Mathf.CeilToInt(Round.LeftAtKnockOut) : 0);
        public override string BestKey => A.id + ":" + (Round != null ? Round.Level.ToString() : "Easy");
        public override string Line => Round == null ? "" :
            (Round.KnockedOut ? "K.O.!   " : "") + Hits + "\n" + Score + " POINTS   " + LevelName(Round.Level);
        public override string Extra => "OTHER LEVEL";
        public override void OnExtra() => Picked.Remove(A.id);
    }

    /// <summary>
    /// Sparring the player's own way: how good he is, how he fights, how many rounds, their length, the breaks. Kept for the
    /// next time. Scored when it has an end; endless rounds only count hits.
    /// </summary>
    public class WorkoutGame : BoxingGame
    {
        [System.Serializable]
        private class Terms
        {
            public int level, mood, rounds = 1, seconds, rest;
        }

        private static readonly PumpkinBoxer.Level[] Levels = { PumpkinBoxer.Level.Easy, PumpkinBoxer.Level.Hard, PumpkinBoxer.Level.Devil };
        private static readonly PumpkinBoxer.Temper[] Moods = { PumpkinBoxer.Temper.Normal, PumpkinBoxer.Temper.Passive, PumpkinBoxer.Temper.Defensive, PumpkinBoxer.Temper.Aggressive };
        private static readonly string[] MoodNames = { "HIS OWN WAY", "NEVER HITS BACK", "CAREFUL", "WILD" };
        private static readonly int[] Rounds = { 1, 3, 5, 0 };
        private static readonly int[] Seconds = { 30, 60, 90 };
        private static readonly int[] Rests = { 10, 20, 30 };
        private static bool sameAgain;

        private Terms terms;
        private ChoiceBoard board;
        private bool started, ready;

        protected override string Start()
        {
            Club();
            Put(A.at + Vector3.back * 1.1f, 0f);
            string kept = FreePlayBests.Setting(A.id);
            terms = string.IsNullOrEmpty(kept) ? new Terms() : JsonUtility.FromJson<Terms>(kept) ?? new Terms();
            ready = sameAgain;
            sameAgain = false;
            return null;
        }

        public override void Tick()
        {
            if (ready && !started)
            {
                started = true;
                FreePlayBests.Setting(A.id, JsonUtility.ToJson(terms));
                string why = Fight(new SparringRound.Bout
                {
                    rounds = At(Rounds, terms.rounds),
                    seconds = At(Seconds, terms.seconds),
                    rest = At(Rests, terms.rest),
                    level = At(Levels, terms.level),
                    mood = At(Moods, terms.mood),
                    koKnockdowns = 0,
                });
                if (why != null) Debug.LogError("[Free Play] " + why);
            }
            else if (!ready && board == null && !Menus.PauseMenu.IsPaused) Ask();
            base.Tick();
        }

        private static T At<T>(T[] of, int i) => of[Mathf.Clamp(i, 0, of.Length - 1)];

        // Each card shows what it's on; a press is the next.
        private void Ask()
        {
            board = ChoiceBoard.Open(A.title, "Press a card to change it.", new[]
            {
                new ChoiceBoard.Choice { id = "level", title = LevelWords, line = "How good he is" },
                new ChoiceBoard.Choice { id = "mood", title = MoodWords, line = "How he fights" },
                new ChoiceBoard.Choice { id = "rounds", title = RoundWords, line = "How many" },
                new ChoiceBoard.Choice { id = "seconds", title = SecondWords, line = "Each round" },
                new ChoiceBoard.Choice { id = "rest", title = RestWords, line = "Between rounds" },
                new ChoiceBoard.Choice { id = "start", title = "START", line = "Fists up!", colour = new Color(0.13f, 0.36f, 0.16f) },
            }, id =>
            {
                switch (id)
                {
                    case "level": terms.level = (terms.level + 1) % Levels.Length; board.Allow(id, true, LevelWords); break;
                    case "mood": terms.mood = (terms.mood + 1) % Moods.Length; board.Allow(id, true, MoodWords); break;
                    case "rounds": terms.rounds = (terms.rounds + 1) % Rounds.Length; board.Allow(id, true, RoundWords); break;
                    case "seconds": terms.seconds = (terms.seconds + 1) % Seconds.Length; board.Allow(id, true, SecondWords); break;
                    case "rest": terms.rest = (terms.rest + 1) % Rests.Length; board.Allow(id, true, RestWords); break;
                    default: ready = true; return true;
                }
                return false;
            });
        }

        private string LevelWords => LevelName(At(Levels, terms.level));
        private string MoodWords => At(MoodNames, terms.mood);
        private string RoundWords => At(Rounds, terms.rounds) == 0 ? "ENDLESS" : At(Rounds, terms.rounds) + (At(Rounds, terms.rounds) == 1 ? " ROUND" : " ROUNDS");
        private string SecondWords => At(Seconds, terms.seconds) + " SECONDS";
        private string RestWords => At(Rests, terms.rest) + " S BREAK";

        public override bool Over => started && base.Over;
        public override bool Endless => started && At(Rounds, terms.rounds) == 0;
        public override bool Scored => started && !Endless && Round != null;
        public override int Score => Round != null ? Round.Hits + Round.Downs * 5 : 0;
        public override string BestKey => $"{A.id}:{terms.level}.{terms.mood}.{terms.rounds}.{terms.seconds}.{terms.rest}";
        public override string Line => Round == null ? "" : Hits + "\n" + Score + " POINTS   " + LevelWords + ", " + MoodWords;
        public override string Extra => "CHANGE IT";
        public override void OnAgain() => sameAgain = true;
    }
}
