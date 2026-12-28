using UnityEngine;

namespace Game.Runner
{
    /// <summary>What a riddle gate can ask (plan/game/429-Runner-Riddle-Gates.md part 2).</summary>
    public enum PuzzleKind { Count, Add, Subtract, PictureAdd, Shapes, Multiply, Divide, Sequence }

    /// <summary>The gate's own signs, in the order of their cells on its picture sheet (Tools/Art/Riddle_Gate/sheet.py).</summary>
    public enum GateSign
    {
        D0, D1, D2, D3, D4, D5, D6, D7, D8, D9, Plus, Minus, Times, Divide, Equals, Question,
        Candy, Clover, Pumpkin, Star, Check, Cross, Flame, Pointer, Card, Plate
    }

    /// <summary>
    /// One question and its three answers, one a lane. What the panel shows is a row of Parts: a number is itself (1 to 20), a
    /// sign or picture is -1 - its GateSign. The same goes for the answers. No words anywhere.
    /// </summary>
    public class RunnerPuzzle
    {
        public const int MostParts = 10, MostIcons = 5, Least = 1, Most = 20;

        public int gate, band;
        public PuzzleKind kind;
        public readonly int[] parts = new int[MostParts];
        public int count;
        public readonly int[] answers = new int[3];
        /// <summary>The lane of the right answer (0 left, 1 middle, 2 right).</summary>
        public int lane;

        public int Right => answers[lane];
        /// <summary>The answers are pictures, not numbers.</summary>
        public bool Pictures => answers[lane] < 0;
        /// <summary>A row of cards (a pattern to go on with), not a sum.</summary>
        public bool Cards => kind == PuzzleKind.Shapes || kind == PuzzleKind.Sequence;

        public static int Of(GateSign sign) => -1 - (int)sign;
        public static bool IsSign(int part) => part < 0;
        public static GateSign Sign(int part) => (GateSign)(-1 - part);
        public static bool IsIcon(int part) => part < 0 && Sign(part) >= GateSign.Candy && Sign(part) <= GateSign.Star;

        /// <summary>The same for the same question (its answers don't count).</summary>
        public int Key
        {
            get
            {
                int key = 17;
                for (int i = 0; i < count; i++) key = unchecked(key * 31 + parts[i]);
                return key;
            }
        }

        public void Clear()
        {
            count = 0;
            lane = 0;
        }

        public void Add(int part)
        {
            if (count < MostParts) parts[count++] = part;
        }

        public void Add(GateSign sign, int times = 1)
        {
            for (int i = 0; i < times; i++) Add(Of(sign));
        }

        /// <summary>
        /// Reads the panel as a player does and works the answer out again; true when exactly one door has it, it is the
        /// right one, and everything keeps to the rules.
        /// </summary>
        public bool Verify()
        {
            int icons = 0;
            for (int i = 0; i < count; i++)
            {
                if (IsIcon(parts[i])) icons++;
                else if (!IsSign(parts[i]) && (parts[i] < Least || parts[i] > Most)) return false;
            }
            if (count < 3 || icons > MostIcons || !Work(out int right)) return false;
            int found = 0;
            for (int i = 0; i < 3; i++)
            {
                if (answers[i] == right)
                {
                    found++;
                    if (i != lane) return false;
                }
                if (!IsSign(right) && (answers[i] < Least || answers[i] > Most)) return false;
                if (IsSign(right) && !IsIcon(answers[i])) return false;
                if (answers[i] == answers[(i + 1) % 3]) return false;
            }
            return found == 1;
        }

        // The answer, from what's on the panel only.
        private bool Work(out int right)
        {
            right = 0;
            if (parts[count - 1] != Of(GateSign.Question)) return false;
            if (Cards)
            {
                int a = parts[0], b = parts[1];
                if (kind == PuzzleKind.Shapes)
                {
                    right = a;
                    return count == 5 && IsIcon(a) && IsIcon(b) && a != b && parts[2] == a && parts[3] == b;
                }
                int step = b - a;
                right = parts[3] + step;
                return count == 5 && a > 0 && (step == 1 || step == 2) && parts[2] - b == step && parts[3] - parts[2] == step;
            }
            if (parts[count - 2] != Of(GateSign.Equals)) return false;
            // A picture counts as one of its kind.
            int left = 0, now = 0;
            bool any = false;
            var sign = GateSign.Equals;
            for (int i = 0; i < count - 2; i++)
            {
                int part = parts[i];
                if (IsIcon(part))
                {
                    if (part != parts[0]) return false;
                    now++;
                    any = true;
                }
                else if (!IsSign(part))
                {
                    if (any) return false;
                    now = part;
                    any = true;
                }
                else
                {
                    if (!any || sign != GateSign.Equals) return false;   // one sign at most
                    sign = Sign(part);
                    left = now;
                    now = 0;
                    any = false;
                }
            }
            if (!any) return false;
            switch (sign)
            {
                case GateSign.Equals: right = now; return IsIcon(parts[0]);
                case GateSign.Plus: right = left + now; return true;
                case GateSign.Minus: right = left - now; return right >= Least;
                case GateSign.Times: right = left * now; return true;
                case GateSign.Divide: right = now > 0 ? left / now : 0; return now > 0 && left % now == 0;
                default: return false;
            }
        }

        /// <summary>For the log and the tests: "2 + 3 = ? [4 5 6]", pictures by their names.</summary>
        public override string ToString()
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++) text.Append(Name(parts[i])).Append(' ');
            text.Append('[');
            for (int i = 0; i < 3; i++) text.Append(i > 0 ? " " : "").Append(Name(answers[i])).Append(i == lane ? "*" : "");
            return text.Append(']').ToString();
        }

        private static string Name(int part)
        {
            if (!IsSign(part)) return part.ToString();
            switch (Sign(part))
            {
                case GateSign.Plus: return "+";
                case GateSign.Minus: return "-";
                case GateSign.Times: return "x";
                case GateSign.Divide: return "/";
                case GateSign.Equals: return "=";
                case GateSign.Question: return "?";
                default: return Sign(part).ToString().ToLowerInvariant();
            }
        }
    }

    /// <summary>
    /// Makes the riddles: the same ones for the same run seed and gate number, whatever the road and its candies do. The lane
    /// of the right answer comes out of a shuffled bag (two of each lane in six gates, never three alike in a row).
    /// </summary>
    public class RunnerPuzzles
    {
        // Out of 100: sums, pictures, patterns; and the kinds inside each (what isn't open yet leaves its share to the rest).
        private static readonly int[] Groups = { 60, 30, 10 };
        private static readonly (PuzzleKind kind, int group, int weight, int from)[] Kinds =
        {
            (PuzzleKind.Add, 0, 42, 0), (PuzzleKind.Subtract, 0, 34, 1), (PuzzleKind.Multiply, 0, 14, 2), (PuzzleKind.Divide, 0, 10, 3),
            (PuzzleKind.Count, 1, 50, 0), (PuzzleKind.PictureAdd, 1, 50, 1),
            (PuzzleKind.Shapes, 2, 50, 1), (PuzzleKind.Sequence, 2, 50, 3),
        };

        private struct Dice
        {
            private uint state;

            public Dice(int seed, int salt)
            {
                state = unchecked((uint)seed * 0x9E3779B9u ^ ((uint)salt + 0x7F4A7C15u) * 0x85EBCA6Bu);
                Next(2);
            }

            public int Next(int below)
            {
                unchecked
                {
                    uint z = state += 0x9E3779B9u;
                    z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
                    z = (z ^ (z >> 13)) * 0xC2B2AE35u;
                    z ^= z >> 16;
                    return (int)(((ulong)z * (uint)Mathf.Max(1, below)) >> 32);
                }
            }

            public int Range(int least, int most) => least + Next(most - least + 1);
        }

        private readonly int seed;
        private readonly int[] bag = new int[6];
        private readonly int[] near = new int[8];

        public RunnerPuzzles(int seed) => this.seed = seed;

        /// <summary>0 from 100 m, 1 from 300, 2 from 600, 3 from 1,000 (-1: nothing asked there).</summary>
        public static int Band(float metres) => metres < 100f ? -1 : metres < 300f ? 0 : metres < 600f ? 1 : metres < 1000f ? 2 : 3;

        public static bool Open(PuzzleKind kind, int band)
        {
            foreach (var k in Kinds) if (k.kind == kind) return band >= k.from;
            return false;
        }

        /// <summary>
        /// The riddle of this gate at these metres. First: the run's first one shown, the easiest there is. Last Key: the one
        /// before it (never the same twice). Only (tests): this kind.
        /// </summary>
        public void Make(RunnerPuzzle to, int gate, float metres, bool first, int lastKey, PuzzleKind? only = null)
        {
            int band = Mathf.Max(0, Band(metres));
            var dice = new Dice(seed, gate * 2 + 1);
            for (int attempt = 0; attempt < 12; attempt++)
            {
                to.gate = gate;
                to.band = band;
                if (only.HasValue) Ask(to, only.Value, Mathf.Max(band, 3), ref dice);
                else if (first) First(to, dice.Next(2) == 0);
                else Ask(to, Pick(band, ref dice), band, ref dice);
                if (to.Key == lastKey) continue;
                Answers(to, LaneOf(gate), ref dice);
                if (to.Verify()) return;
            }
            Fallback(to, gate, band, lastKey, ref dice);
        }

        // Always right: 2 + 3, or three stars when that was the last one.
        private void Fallback(RunnerPuzzle to, int gate, int band, int lastKey, ref Dice dice)
        {
            to.gate = gate;
            to.band = band;
            First(to, true);
            if (to.Key == lastKey) First(to, false);
            Answers(to, LaneOf(gate), ref dice);
        }

        private static void First(RunnerPuzzle to, bool sum)
        {
            to.Clear();
            to.kind = sum ? PuzzleKind.Add : PuzzleKind.Count;
            if (sum) Sum(to, 2, GateSign.Plus, 3);
            else
            {
                to.Add(GateSign.Star, 3);
                End(to);
            }
        }

        private static PuzzleKind Pick(int band, ref Dice dice)
        {
            int all = 0;
            for (int g = 0; g < Groups.Length; g++) if (Weight(g, band) > 0) all += Groups[g];
            int roll = dice.Next(all), group = 0;
            for (int g = 0; g < Groups.Length; g++)
            {
                if (Weight(g, band) == 0) continue;
                group = g;
                if (roll < Groups[g]) break;
                roll -= Groups[g];
            }
            roll = dice.Next(Weight(group, band));
            foreach (var k in Kinds)
            {
                if (k.group != group || band < k.from) continue;
                if (roll < k.weight) return k.kind;
                roll -= k.weight;
            }
            return PuzzleKind.Add;
        }

        private static int Weight(int group, int band)
        {
            int sum = 0;
            foreach (var k in Kinds) if (k.group == group && band >= k.from) sum += k.weight;
            return sum;
        }

        private static void Ask(RunnerPuzzle to, PuzzleKind kind, int band, ref Dice dice)
        {
            to.Clear();
            to.kind = kind;
            var icon = Icon(dice.Next(4));
            int a, b;
            switch (kind)
            {
                case PuzzleKind.Count:
                    to.Add(icon, dice.Range(1, RunnerPuzzle.MostIcons));
                    End(to);
                    return;
                case PuzzleKind.PictureAdd:
                    int all = dice.Range(2, RunnerPuzzle.MostIcons);
                    a = dice.Range(1, all - 1);
                    to.Add(icon, a);
                    to.Add(GateSign.Plus);
                    to.Add(icon, all - a);
                    End(to);
                    return;
                case PuzzleKind.Add:
                    int sum = dice.Range(band == 0 ? 3 : 4, band == 0 ? 10 : 20);
                    a = dice.Range(1, sum - 1);
                    Sum(to, a, GateSign.Plus, sum - a);
                    return;
                case PuzzleKind.Subtract:
                    a = dice.Range(3, 20);
                    b = dice.Range(1, Mathf.Min(9, a - 1));
                    Sum(to, a, GateSign.Minus, b);
                    return;
                case PuzzleKind.Multiply:
                    a = dice.Range(2, 5);
                    b = dice.Range(2, a == 5 ? 4 : 5);
                    Sum(to, a, GateSign.Times, b);
                    return;
                case PuzzleKind.Divide:
                    b = dice.Range(2, 5);
                    a = dice.Range(2, b == 5 ? 4 : 5);
                    Sum(to, a * b, GateSign.Divide, b);
                    return;
                case PuzzleKind.Shapes:
                    var other = Icon(((int)icon - (int)GateSign.Candy + dice.Range(1, 3)) % 4);
                    to.Add(icon);
                    to.Add(other);
                    to.Add(icon);
                    to.Add(other);
                    to.Add(GateSign.Question);
                    return;
                default:
                    int step = dice.Range(1, 2);
                    a = dice.Range(1, RunnerPuzzle.Most - 4 * step);
                    for (int i = 0; i < 4; i++) to.Add(a + i * step);
                    to.Add(GateSign.Question);
                    return;
            }
        }

        private static GateSign Icon(int n) => GateSign.Candy + n;

        private static void Sum(RunnerPuzzle to, int a, GateSign sign, int b)
        {
            to.Add(a);
            to.Add(sign);
            to.Add(b);
            End(to);
        }

        private static void End(RunnerPuzzle to)
        {
            to.Add(GateSign.Equals);
            to.Add(GateSign.Question);
        }

        // The right one in its lane, two near ones in the others, in any order.
        private void Answers(RunnerPuzzle to, int lane, ref Dice dice)
        {
            to.lane = lane;
            int right = Solve(to), n = 0;
            if (RunnerPuzzle.IsSign(right))
            {
                // The pattern's other picture, and one that isn't in it.
                int second = to.parts[1];
                near[n++] = second;
                int from = dice.Next(4);
                for (int i = 0; i < 4 && n < 2; i++)
                {
                    int icon = RunnerPuzzle.Of(Icon((from + i) % 4));
                    if (icon != right && icon != second) near[n++] = icon;
                }
            }
            else
            {
                // As often the smallest, the one in between and the largest of the three.
                bool down = right - 2 >= RunnerPuzzle.Least, up = right + 2 <= RunnerPuzzle.Most;
                int place = dice.Next(3);
                if (place == 0 && !up) place = 2;
                if (place == 2 && !down) place = up ? 0 : 1;
                if (place == 1 && (right <= RunnerPuzzle.Least || right >= RunnerPuzzle.Most)) place = up ? 0 : 2;
                near[n++] = place == 0 ? right + 1 : place == 2 ? right - 1 : right - (down && dice.Next(3) == 0 ? 2 : 1);
                near[n++] = place == 0 ? right + 2 : place == 2 ? right - 2 : right + (up && dice.Next(3) == 0 ? 2 : 1);
            }
            to.answers[lane] = right;
            for (int i = 1; i <= 2; i++)
            {
                int pick = dice.Next(n);
                to.answers[(lane + i) % 3] = near[pick];
                near[pick] = near[--n];
            }
        }

        private static int Solve(RunnerPuzzle p)
        {
            switch (p.kind)
            {
                case PuzzleKind.Count: return p.count - 2;
                case PuzzleKind.PictureAdd: return p.count - 3;
                case PuzzleKind.Add: return p.parts[0] + p.parts[2];
                case PuzzleKind.Subtract: return p.parts[0] - p.parts[2];
                case PuzzleKind.Multiply: return p.parts[0] * p.parts[2];
                case PuzzleKind.Divide: return p.parts[0] / p.parts[2];
                case PuzzleKind.Shapes: return p.parts[0];
                default: return p.parts[3] + p.parts[3] - p.parts[2];
            }
        }

        /// <summary>The right lane at this gate: out of its bag of six. A bag's first two differ and its last two too, so no
        /// three alike ever stand in a row.</summary>
        public int LaneOf(int gate)
        {
            var dice = new Dice(seed, (gate / 6) * 2 + 2);
            do
            {
                for (int i = 0; i < 6; i++) bag[i] = i % 3;
                for (int i = 5; i > 0; i--)
                {
                    int j = dice.Next(i + 1);
                    (bag[i], bag[j]) = (bag[j], bag[i]);
                }
            }
            while (bag[0] == bag[1] || bag[4] == bag[5]);
            return bag[gate % 6];
        }
    }
}
