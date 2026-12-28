using System;
using System.Collections.Generic;
using System.Text;
using Game.Runner;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The riddle gates without a scene: thousands of riddles worked out a second time from what's on the panel, and hundreds of
    /// roads with walls on them. Tools > 429 Game > Runner > Riddle Gates > Test The Riddles And Roads runs it; the road
    /// pacing's own test does too.
    /// </summary>
    public static class RiddleGateTests
    {
        private static int bad;
        private static readonly StringBuilder faults = new();

        private static void Fault(string what)
        {
            if (++bad <= 25) faults.Append("\n  FAULT ").Append(what);
        }

        public static string Run(RunnerPacing pacing, int riddles, int roads, float metres, out int faulty)
        {
            bad = 0;
            faults.Clear();
            metres = Mathf.Floor(metres / 60f) * 60f;
            var text = new StringBuilder();
            Riddles(text, riddles);
            Lanes(text);
            Roads(text, pacing, roads, metres);
            faulty = bad;
            return text + (bad == 0 ? "\nAll right." : "\n" + bad + " FAULTS" + faults);
        }

        // ---------- the riddles ----------

        // The answer from the panel alone, written apart from the game's own check: adds up group by group.
        private static string Answer(RunnerPuzzle p)
        {
            var words = p.ToString().Split('[')[0].Trim().Split(' ');
            if (p.Cards)
            {
                if (words.Length != 5 || words[4] != "?") return "bad row";
                if (int.TryParse(words[0], out int first))
                {
                    int second = int.Parse(words[1]), third = int.Parse(words[2]), fourth = int.Parse(words[3]), step = second - first;
                    if (step < 1 || step > 2 || third != first + 2 * step || fourth != first + 3 * step) return "bad steps";
                    return (first + 4 * step).ToString();
                }
                return words[0] == words[2] && words[1] == words[3] && words[0] != words[1] ? words[0] : "bad pattern";
            }
            if (words.Length < 3 || words[^1] != "?" || words[^2] != "=") return "no question";
            var sides = new List<int> { 0 };
            string sign = "", icon = "";
            for (int i = 0; i < words.Length - 2; i++)
            {
                if ("+-x/".Contains(words[i]))
                {
                    if (sign != "") return "two signs";
                    sign = words[i];
                    sides.Add(0);
                }
                else if (int.TryParse(words[i], out int n))
                {
                    if (sides[^1] != 0) return "two numbers";
                    if (n < 1 || n > 20) return "out of bounds";
                    sides[^1] = n;
                }
                else
                {
                    if (icon != "" && icon != words[i]) return "two pictures";
                    icon = words[i];
                    sides[^1]++;
                }
            }
            foreach (int side in sides) if (side == 0) return "an empty side";
            int a = sides[0], b = sides.Count > 1 ? sides[1] : 0;
            if (sign == "/" && a % b != 0) return "a remainder";
            int right = sign == "+" ? a + b : sign == "-" ? a - b : sign == "x" ? a * b : sign == "/" ? a / b : a;
            return right < 1 || right > 20 ? "out of bounds" : right.ToString();
        }

        private static void Riddles(StringBuilder text, int count)
        {
            var kinds = new int[4, 8];
            var lanes = new int[3];
            var middle = 0;
            int made = 0, seeds = 0, sums = 0, pictures = 0, patterns = 0, first23 = 0, firsts = 0, numbers = 0;
            var p = new RunnerPuzzle();
            var again = new RunnerPuzzle();
            var bandAt = new[] { 100f, 299f, 300f, 599f, 600f, 999f, 1000f, 5000f };
            while (made < count)
            {
                int seed = 1 + seeds++ * 7919;
                var maker = new RunnerPuzzles(seed);
                var twin = new RunnerPuzzles(seed);
                int last = 0, run = 0, before = -1;
                var bag = new int[3];
                for (int gate = 0; gate < 24; gate++)
                {
                    float metres = bandAt[(gate + seeds) % bandAt.Length];
                    bool first = gate == 0;
                    maker.Make(p, gate, metres, first, last);
                    twin.Make(again, gate, metres, first, last);
                    string shown = p.ToString();
                    if (shown != again.ToString()) Fault($"seed {seed} gate {gate}: not the same twice: {shown} and {again}");
                    if (gate > 0 && p.Key == last) Fault($"seed {seed} gate {gate}: the same question twice in a row: {shown}");
                    last = p.Key;
                    made++;
                    int band = RunnerPuzzles.Band(metres);
                    if (!first) kinds[band, (int)p.kind]++;
                    if (first)
                    {
                        firsts++;
                        if (shown.StartsWith("2 + 3 =")) first23++;
                        else if (!shown.StartsWith("star star star =")) Fault($"seed {seed}: the first is {shown}");
                    }
                    else if (!RunnerPuzzles.Open(p.kind, band)) Fault($"{p.kind} at {metres} m");
                    if (!p.Verify()) Fault($"the game's own check says no: {shown}");
                    // Worked out again.
                    string right = Answer(p);
                    var answers = shown.Split('[')[1].TrimEnd(']').Split(' ');
                    int found = 0;
                    for (int i = 0; i < 3; i++)
                    {
                        string a = answers[i].TrimEnd('*');
                        if (a == right)
                        {
                            found++;
                            if (i != p.lane || !answers[i].EndsWith("*")) Fault($"the wrong door is right: {shown}, it is {right}");
                        }
                        if (a == answers[(i + 1) % 3].TrimEnd('*')) Fault($"two doors alike: {shown}");
                        if (int.TryParse(a, out int n))
                        {
                            numbers++;
                            if (n < 1 || n > 20 || p.Pictures) Fault($"an answer out of bounds: {shown}");
                            if (Mathf.Abs(n - int.Parse(right)) > 2) Fault($"a far answer: {shown}");
                        }
                        else if (!p.Pictures) Fault($"mixed answers: {shown}");
                    }
                    if (found != 1) Fault($"{found} right doors: {shown}, it is {right}");
                    // Bounds of the kinds.
                    int icons = 0;
                    for (int i = 0; i < p.count; i++) if (RunnerPuzzle.IsIcon(p.parts[i])) icons++;
                    if (icons > 5) Fault($"{icons} pictures: {shown}");
                    if (band == 0 && p.kind == PuzzleKind.Add && p.Right > 10) Fault($"too big for {metres} m: {shown}");
                    if (p.kind == PuzzleKind.Multiply && (p.parts[0] < 2 || p.parts[0] > 5 || p.parts[2] < 2 || p.parts[2] > 5)) Fault($"factors: {shown}");
                    if (p.kind == PuzzleKind.Divide && (p.parts[2] < 2 || p.Right < 2)) Fault($"division: {shown}");
                    if (band == 3 && !first)
                    {
                        if (p.kind is PuzzleKind.Count or PuzzleKind.PictureAdd) pictures++;
                        else if (p.Cards) patterns++;
                        else sums++;
                    }
                    if (!p.Pictures)
                    {
                        int lower = 0;
                        for (int i = 0; i < 3; i++) if (p.answers[i] < p.Right) lower++;
                        if (lower == 1) middle++;
                    }
                    // The lanes.
                    lanes[p.lane]++;
                    bag[p.lane]++;
                    run = p.lane == before ? run + 1 : 1;
                    before = p.lane;
                    if (run > 2) Fault($"seed {seed}: lane {p.lane} three times in a row at gate {gate}");
                    if (gate % 6 == 5)
                    {
                        if (bag[0] != 2 || bag[1] != 2 || bag[2] != 2) Fault($"seed {seed}: gates {gate - 5}-{gate}: lanes {bag[0]} {bag[1]} {bag[2]}");
                        bag = new int[3];
                    }
                }
                // Asked in any order, the lane is the same.
                if (maker.LaneOf(3) != twin.LaneOf(3)) Fault("the bag changes");
            }
            int all3 = Mathf.Max(1, sums + pictures + patterns);
            text.Append($"{made} riddles of {seeds} runs, worked out again: right door left {lanes[0]}, middle {lanes[1]}, right {lanes[2]}.");
            text.Append($"\nFrom 1,000 m on: {100f * sums / all3:0}% sums, {100f * pictures / all3:0}% pictures, {100f * patterns / all3:0}% patterns. ");
            text.Append($"The first is 2 + 3 in {first23} of {firsts}, else three stars. The answer is the number in between in {300f * middle / Mathf.Max(1, numbers):0}%.");
            for (int band = 0; band < 4; band++)
            {
                text.Append($"\n  band {band}:");
                for (int k = 0; k < 8; k++) if (kinds[band, k] > 0) text.Append($" {(PuzzleKind)k} {kinds[band, k]}");
            }
            // Every kind on demand (the tests in Play ask for one), and the fallback.
            var only = new RunnerPuzzles(5);
            for (int k = 0; k < 8; k++)
                for (int gate = 0; gate < 400; gate++)
                {
                    only.Make(p, gate, 1200f, false, 0, (PuzzleKind)k);
                    if (p.kind != (PuzzleKind)k || !p.Verify() || Answer(p) != p.ToString().Split('[')[1].TrimEnd(']').Split(' ')[p.lane].TrimEnd('*'))
                        Fault($"only {(PuzzleKind)k}: {p}");
                }
        }

        // ---------- the lane the head is in ----------

        private static void Lanes(StringBuilder text)
        {
            const float hold = 0.05f;
            void Is(float x, int shown, int want)
            {
                int got = RunnerGatePlan.LaneAt(x, shown, hold);
                if (got != want) Fault($"lane at {x} with {shown} shown: {got}, wanted {want}");
            }
            Is(-1.6f, -1, 0); Is(0f, -1, 1); Is(1.6f, -1, 2); Is(-0.79f, -1, 1); Is(-0.81f, -1, 0); Is(0.81f, -1, 2);
            Is(-0.8f, 0, 0); Is(-0.8f, 1, 1); Is(0.8f, 1, 1); Is(0.8f, 2, 2);          // a tie keeps the one shown
            Is(-0.84f, 1, 1); Is(-0.86f, 1, 0); Is(-0.76f, 0, 0); Is(-0.74f, 0, 1);     // and a little past it
            Is(0.84f, 1, 1); Is(0.86f, 1, 2); Is(0.76f, 2, 2); Is(0.74f, 2, 1);
            Is(1.6f, 0, 2); Is(-1.6f, 2, 0); Is(-3f, 1, 0); Is(3f, 1, 2);               // a jump across
            text.Append("\nThe lane shown: 24 places, ties and all.");
        }

        // ---------- the roads ----------

        private static void Roads(StringBuilder text, RunnerPacing pacing, int roads, float metres)
        {
            const float top = 5.3f, dodge = 1.5f, far = 2.4f, quiet = 24f;
            var rules = pacing.riddle;
            int gates = 0, before300 = 0, rowsAll = 0, candiesAll = 0, candiesPlain = 0;
            float least = float.MaxValue, most = 0f, sum = 0f, shortRead = float.MaxValue, shortAfter = float.MaxValue, firstLeast = float.MaxValue, firstMost = 0f;
            var kindsOf = new Dictionary<int, int>();
            for (int seed = 1; seed <= roads; seed++)
            {
                float speed = seed % 5 == 0 ? 6.2f : top;   // (now and then a player who runs hard)
                var a = Plan(pacing, seed, quiet, dodge, far, speed, metres, 12f, out var rows, out var candies, out var walls);
                var b = Plan(pacing, seed, quiet, dodge, far, speed, metres, 60f, out var rows2, out var candies2, out var walls2);
                if (!Same(rows, rows2) || candies.Count != candies2.Count || walls.Count != walls2.Count) Fault($"road {seed}: another one when it's planned in long steps");
                for (int i = 0; i < walls.Count && i < walls2.Count; i++) if (walls[i].s != walls2[i].s) Fault($"road {seed}: wall {i} at {walls[i].s} and {walls2[i].s}");
                gates += walls.Count;
                rowsAll += rows.Count;
                candiesAll += candies.Count;
                Plan(null, pacing, seed, quiet, dodge, far, speed, metres, 12f, out _, out var plain);
                candiesPlain += plain.Count;
                for (int i = 0; i < walls.Count; i++)
                {
                    var w = walls[i];
                    if (w.id != i) Fault($"road {seed}: wall {i} is called {w.id}");
                    if (w.s < 300f) before300++;
                    if (i == 0) { firstLeast = Mathf.Min(firstLeast, w.s); firstMost = Mathf.Max(firstMost, w.s); }
                    else
                    {
                        float gap = w.s - walls[i - 1].s;
                        least = Mathf.Min(least, gap);
                        most = Mathf.Max(most, gap);
                        sum += gap;
                        if (gap < rules.every.x - 0.01f) Fault($"road {seed}: walls {gap:0.0} m apart at {w.s:0} m");
                    }
                    if (w.s < 100f) Fault($"road {seed}: a wall at {w.s:0} m");
                    float want = Mathf.Max(4f, w.s < 300f ? 6f : w.s < 600f ? 5.5f : w.s < 1000f ? 5f : 4.5f);
                    float read = (w.plane - w.readFrom) / speed;
                    shortRead = Mathf.Min(shortRead, read - want);
                    if (read < want - 0.01f) Fault($"road {seed}: {read:0.00} s to read at {w.s:0} m, wanted {want}");
                    // The 100 m candies, and the roar.
                    float mark = Mathf.Floor(w.readFrom / 100f) * 100f;
                    if (mark > 0f && w.readFrom < mark + pacing.clearMetres - 0.01f) Fault($"road {seed}: the question at {w.readFrom:0.0} m is in the candies of {mark:0} m");
                    if (Mathf.Floor(w.resume / 100f) != Mathf.Floor(w.readFrom / 100f)) Fault($"road {seed}: the wall at {w.s:0.0} m takes the next candies");
                    if (w.readFrom < pacing.safeMetres + 2.5f * speed && w.s > pacing.safeMetres - 5f) Fault($"road {seed}: the roar comes at the wall of {w.s:0.0} m");
                    foreach (var c in candies)
                        if (c.s > w.readFrom + 0.001f && c.s < w.resume - 0.001f) { Fault($"road {seed}: a candy at {c.s:0.0} m tells about the wall at {w.s:0.0} m"); break; }
                    // The row before, the row after, from every door.
                    int next = rows.FindIndex(r => r.s > w.s);
                    if (next > 0 && w.readFrom - rows[next - 1].s < rules.settle * speed) Fault($"road {seed}: a row {w.readFrom - rows[next - 1].s:0.0} m before the question at {w.s:0} m");
                    if (next >= 0)
                    {
                        float after = (rows[next].s - w.s) / speed;
                        shortAfter = Mathf.Min(shortAfter, after);
                        if (after < far) Fault($"road {seed}: {after:0.00} s from the wall at {w.s:0} m to the next row");
                        for (int lane = 0; lane < 3; lane++) if (!RunnerRows.OpenNear(rows[next].shut, lane)) Fault($"road {seed}: no way on from door {lane} at {w.s:0} m");
                        if (Mathf.Abs(rows[next].free - 1) > 1) Fault($"road {seed}: candies lead away from the middle at {w.s:0} m");
                    }
                    // Candies: into the question and out of the wall in the middle, whatever the answer.
                    foreach (var c in candies)
                        if ((c.s > w.readFrom - 1.6f && c.s <= w.readFrom || c.s >= w.resume && c.s < w.resume + 0.5f) && Mathf.Abs(c.x) > 0.85f)
                        { Fault($"road {seed}: the trail is at {c.x:0.0} by the wall at {w.s:0} m"); break; }
                    // Blasts: none behind it, none with a bug still about.
                    for (int i2 = 0; i2 + 1 < rows.Count; i2++)
                    {
                        float zb = rows[i2 + 1].s, zm = rows[i2].s + speed * 1.2f, me = rows[i2].s - 10f;
                        if (me > w.s || zb < w.readFrom - 60f || zb > w.s + 40f) continue;
                        bool fits = Fits(a, walls, me, zb, zm, speed);
                        if (fits && zb > w.s && me < w.s) Fault($"road {seed}: a blast behind the wall at {w.s:0} m");
                        if (fits && zm < w.s && zm + 2.9f * speed > w.readFrom && me < w.s) Fault($"road {seed}: a bug at the question of {w.s:0} m");
                    }
                }
                // The rows themselves, walls or not: what the pacing test asks.
                for (int i = 1; i < rows.Count; i++)
                {
                    bool over = false;
                    foreach (var w in walls) if (rows[i - 1].s < w.s && rows[i].s > w.s) over = true;
                    float gap = rows[i].s - rows[i - 1].s;
                    if (gap < dodge * speed - 0.01f) Fault($"road {seed}: rows {gap:0.0} m apart at {rows[i].s:0} m");
                    if (over) continue;
                    if (rows[i].gap >= far * speed && rows[i].s >= pacing.farJumpsFrom) continue;
                    for (int lane = 0; lane < 3; lane++)
                        if ((rows[i - 1].shut & (1 << lane)) == 0 && !RunnerRows.OpenNear(rows[i].shut, lane)) Fault($"road {seed}: no way from lane {lane} at {rows[i].s:0} m");
                }
                foreach (var r in rows)
                {
                    float mark = Mathf.Floor(r.s / 100f) * 100f;
                    if (mark > 0f && r.s < mark + pacing.clearMetres) Fault($"road {seed}: a row at {r.s:0.0} m, in the candies' stretch");
                    if (r.shut == 7 || r.shut == 0) Fault($"road {seed}: a row with lanes {r.shut} shut");
                    foreach (var w in walls) if (r.s > w.clearFrom && r.s < w.clearTo) Fault($"road {seed}: a row at {r.s:0.0} m in the stretch of the wall at {w.s:0} m");
                }
                // Candies of every 100 m stretch are as many as without walls.
                for (float mark = 100f; mark + 15f < metres; mark += 100f)
                {
                    int with = 0, without = 0;
                    foreach (var c in candies) if (c.s >= mark && c.s < mark + 15f) with++;
                    foreach (var c in plain) if (c.s >= mark && c.s < mark + 15f) without++;
                    if (Mathf.Abs(with - without) > 1) Fault($"road {seed}: {with} candies after {mark:0} m, {without} without walls");
                }
            }
            text.Append($"\n{roads} roads of {metres:0} m with walls: {gates} walls, {rowsAll} rows. The first at {firstLeast:0.0} to {firstMost:0.0} m, then {least:0.0} to {most:0.0} m apart ({sum / Mathf.Max(1, gates - roads):0} on average).");
            text.Append($"\n  Time to read: never less than asked (spare {shortRead:0.00} s at least); from a wall to the next row {shortAfter:0.00} s at least.");
            text.Append($"\n  Candies on the road {candiesAll} against {candiesPlain} without walls ({100f * candiesAll / Mathf.Max(1, candiesPlain):0}%); right answers put {pacing.riddle.candies} to {pacing.riddle.moreCandies} a wall on top.");
        }

        private static bool Fits(RunnerGatePlan plan, List<RunnerGatePlan.Gate> walls, float me, float zb, float zm, float v)
        {
            // (The plan keeps only the near walls: the same rule over all of them.)
            foreach (var w in walls)
                if (w.s > me) return zb <= w.s && zm + 3f * v <= w.readFrom;
            return true;
        }

        private static bool Same(List<RunnerRows.Row> a, List<RunnerRows.Row> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i].s != b[i].s || a[i].shut != b[i].shut || a[i].free != b[i].free) return false;
            return true;
        }

        private static RunnerGatePlan Plan(RunnerPacing pacing, int seed, float quiet, float dodge, float far, float speed, float metres, float step,
            out List<RunnerRows.Row> rows, out List<RunnerRows.Candy> candies, out List<RunnerGatePlan.Gate> walls)
        {
            var plan = new RunnerGatePlan(pacing);
            walls = Plan(plan, pacing, seed, quiet, dodge, far, speed, metres, step, out rows, out candies);
            return plan;
        }

        public static List<RunnerGatePlan.Gate> Plan(RunnerGatePlan plan, RunnerPacing pacing, int seed, float quiet, float dodge, float far, float speed, float metres, float step,
            out List<RunnerRows.Row> rows, out List<RunnerRows.Candy> candies)
        {
            rows = new List<RunnerRows.Row>();
            candies = new List<RunnerRows.Candy>();
            var walls = new List<RunnerGatePlan.Gate>();
            var road = new RunnerRows(pacing, seed, quiet, dodge, far, plan);
            for (float to = step; to <= metres; to += step)
            {
                road.PlanTo(to, speed);
                while (road.TakeRow(to, out var row)) rows.Add(row);
                while (road.TakeCandy(to, out var candy)) candies.Add(candy);
                if (plan == null) continue;
                foreach (var g in plan.Fixed) if (g.id == walls.Count && g.s < to) walls.Add(g);
            }
            return walls;
        }
    }
}
