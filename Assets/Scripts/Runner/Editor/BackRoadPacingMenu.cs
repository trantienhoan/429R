using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Game.Runner;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Runner > (docs/429-Endless-Runner.md, 2026-12-24)
    /// - Back Road Pacing By Distance: makes Assets/Resources/Back Road Pacing.asset (the plan's table) if it isn't there and
    ///   gives it the bump's puff if it has none. Numbers changed by hand stay. No prefab, no scene.
    /// - Back Road Plays The Old Pacing (This Editor): old against new, on this PC only, never in a build. The next run.
    /// - Test The Back Road Pacing: 100 roads through 2 km, the blasts on real roads, and simulated chases (no Play mode, no
    ///   save, no scene change). The report is in the Console.
    /// </summary>
    public static class BackRoadPacingMenu
    {
        private const string Tag = "[Back Road Pacing]";
        private const string AssetPath = "Assets/Resources/" + RunnerPacing.ResourcePath + ".asset";
        private const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab";
        private const string RooftopPath = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const string OldMenu = "Tools/429 Game/Runner/Back Road Plays The Old Pacing (This Editor)";

        [MenuItem("Tools/429 Game/Runner/Back Road Pacing By Distance")]
        public static string Make()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var pacing = AssetDatabase.LoadAssetAtPath<RunnerPacing>(AssetPath);
            bool made = pacing == null;
            if (made)
            {
                pacing = ScriptableObject.CreateInstance<RunnerPacing>();
                AssetDatabase.CreateAsset(pacing, AssetPath);
            }
            if (pacing.bumpPuff == null) pacing.bumpPuff = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
            EditorUtility.SetDirty(pacing);
            AssetDatabase.SaveAssetIfDirty(pacing);
            Selection.activeObject = pacing;
            return Log($"{AssetPath} {(made ? "made" : "kept")}, puff {(pacing.bumpPuff != null ? pacing.bumpPuff.name : "none")}.");
        }

        [MenuItem(OldMenu)]
        public static void Old()
        {
            EditorPrefs.SetBool(RunnerPacing.OldKey, !EditorPrefs.GetBool(RunnerPacing.OldKey, false));
            Log($"this Editor plays the {(EditorPrefs.GetBool(RunnerPacing.OldKey) ? "OLD pacing (by the clock)" : "new pacing (by distance)")} from the next run on.");
        }

        [MenuItem(OldMenu, true)]
        private static bool OldTicked()
        {
            Menu.SetChecked(OldMenu, EditorPrefs.GetBool(RunnerPacing.OldKey, false));
            return true;
        }

        // ------------------------------------------------------------------------------------------------ the test

        private static readonly StringBuilder report = new();
        private static readonly List<string> wrong = new();
        private static int wrongs;
        // The test never holds the Editor longer than this, whatever goes wrong.
        private const float MostSeconds = 240f;
        private static System.Diagnostics.Stopwatch clock;

        private static bool TooLong => clock.Elapsed.TotalSeconds > MostSeconds;

        [MenuItem("Tools/429 Game/Runner/Test The Back Road Pacing")]
        public static string Test() => Test(100);

        /// <summary>The same with this many real roads, from this one on. Roads Only: without the plans and the chases (to run
        /// the 100 in short parts).</summary>
        public static string Test(int real, int first = 1, bool roadsOnly = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            report.Clear();
            wrong.Clear();
            wrongs = 0;
            clock = System.Diagnostics.Stopwatch.StartNew();
            var game = Numbers.Read();
            var pacing = RunnerPacing.I;
            report.Append($"supported top speed {game.top:0.0} m/s, catch reach {game.reach:0.00} m\n");
            if (!roadsOnly)
            {
                Plans(pacing, game, 100, game.top);
                Plans(pacing, game, 100, 7.5f);
            }
            Roads(pacing, game, real, first);
            if (!roadsOnly)
            {
                Chases(pacing, game);
                // (The riddle gates' own test, with the look or without it.)
                report.Append("RIDDLE GATES: ").Append(RiddleGateTests.Run(pacing, 12000, 100, 3000f, out int faults)).Append("\n");
                Check(faults == 0, $"{faults} faults in the riddle gates (above)");
            }
            Check(!TooLong, $"stopped after {MostSeconds:0} s: not all of it ran");
            report.Append($"{(wrongs == 0 ? "ALL RIGHT" : wrongs + " WRONG:\n  " + string.Join("\n  ", wrong))} ({clock.ElapsedMilliseconds / 1000f:0.0} s)");
            return Log(report.ToString());
        }

        private static void Check(bool ok, string what)
        {
            if (ok) return;
            wrongs++;
            if (wrong.Count < 12) wrong.Add(what);
        }

        // The game's own numbers, off the rooftop and the giant.
        private class Numbers
        {
            public float top, quiet, tile, dodge, farJump, barrel, bug, bugSpeed, blastMost, carryFrom, carryTo, perCandy, candyMost, walk;
            public int ahead, behind;
            public Vector3 start;
            // The giant.
            public float radius, reach, windUp, flight, recover, longest, shortest, lead, startSpeed, gain, follow, farGap, catchUp;
            public float drop, roar, eat, eatEach, eatMost;

            public static Numbers Read()
            {
                var runner = AssetDatabase.LoadAssetAtPath<GameObject>(RooftopPath).GetComponent<BackRoadRunner>();
                var so = new SerializedObject(runner);
                float F(string n) => so.FindProperty(n).floatValue;
                int I(string n) => so.FindProperty(n).intValue;
                var giant = new SerializedObject(so.FindProperty("giantPrefab").objectReferenceValue);
                float G(string n) => giant.FindProperty(n).floatValue;
                return new Numbers
                {
                    top = runner.TopSpeed, tile = F("tileLength"), quiet = F("tileLength") * I("quietTiles"), dodge = F("dodgeSeconds"),
                    farJump = F("farJumpSeconds"), barrel = F("barrelRadius"), bug = F("bugRadius"), bugSpeed = F("bugSpeed"),
                    blastMost = F("blastMostAhead"), ahead = I("tilesAhead"), behind = I("tilesBehind"), start = so.FindProperty("roadStart").vector3Value,
                    carryFrom = F("carrySpeed"), carryTo = F("carryMaxSpeed"), perCandy = F("carryPerCandy"), candyMost = F("candyCarryMost"),
                    walk = F("walkAllowance"),
                    radius = G("radius"), reach = G("radius") + G("catchReach"), windUp = G("windUp"), flight = G("flight"), recover = G("recover"),
                    longest = G("longestHop"), shortest = G("shortestHop"), lead = G("lead"), startSpeed = G("startSpeed"), gain = G("speedGain"),
                    follow = G("followShare"), farGap = G("farGap"), catchUp = G("catchUpPerMetre"), drop = G("dropSeconds"), roar = G("roarSeconds"),
                    eat = G("eatPause"), eatEach = G("eatPauseEach"), eatMost = G("mostEatPause"),
                };
            }
        }

        private static readonly float[] Bands = { 0f, 100f, 250f, 500f, 1000f, 1600f, 2000f };

        private static int Band(float s)
        {
            int i = 0;
            while (i < Bands.Length - 2 && s >= Bands[i + 1]) i++;
            return i;
        }

        private static string PerBand(string what, System.Func<int, string> value) =>
            $"  {what}: " + string.Join("  ", Enumerable.Range(0, Bands.Length - 1).Select(i => $"[{Bands[i]:0}] {value(i)}")) + "\n";

        // The rows and candies alone: every road through 2 km.
        private static void Plans(RunnerPacing pacing, Numbers game, int roads, float speed)
        {
            int n = Bands.Length - 1;
            var rows = new int[n];
            var single = new int[n];
            var gaps = new float[n];
            var shortest = Enumerable.Repeat(float.MaxValue, n).ToArray();
            var candies = new int[n];
            int far = 0, before = wrongs;
            for (int seed = 1; seed <= roads; seed++)
            {
                var plan = new RunnerRows(pacing, seed, game.quiet, game.dodge, game.farJump);
                plan.PlanTo(2000f, speed);
                var list = new List<RunnerRows.Row>();
                while (plan.TakeRow(2000f, out var row)) list.Add(row);
                for (int i = 0; i < list.Count; i++)
                {
                    var r = list[i];
                    int b = Band(r.s);
                    string at = $"road {seed} at {r.s:0} m ({speed} m/s)";
                    rows[b]++;
                    if (Shuts(r.shut) == 2) single[b]++;
                    Check(r.shut != 0 && r.shut != 7, $"{at}: lanes shut {r.shut}");
                    Check((r.shut & (1 << r.free)) == 0, $"{at}: the candies' lane is shut");
                    Check(r.s >= game.quiet, $"{at}: a row on the clear start");
                    Check(r.s < pacing.safeMetres || Shuts(r.shut) <= 2, $"{at}: too many shut");
                    Check(r.s >= pacing.safeMetres || Shuts(r.shut) == 1, $"{at}: one lane open before {pacing.safeMetres} m");
                    float into = Mathf.Repeat(r.s, pacing.clearEvery);
                    Check(r.s < pacing.clearEvery || (into >= pacing.clearMetres && into <= pacing.clearEvery - game.barrel), $"{at}: a row on the clear road");
                    if (i == 0) continue;
                    gaps[b] += r.gap;
                    shortest[b] = Mathf.Min(shortest[b], r.gap);
                    Check(r.gap >= game.dodge * speed - 0.01f, $"{at}: only {r.gap:0.0} m after the last row");
                    bool time = r.s >= pacing.farJumpsFrom && r.gap >= game.farJump * speed;
                    for (int lane = 0; lane < 3; lane++)
                    {
                        if ((list[i - 1].shut & (1 << lane)) != 0 || RunnerRows.OpenNear(r.shut, lane)) continue;
                        far++;
                        Check(time, $"{at}: from lane {lane} no open lane in reach");
                    }
                }
                while (plan.TakeCandy(2000f, out var c))
                {
                    candies[Band(c.s)]++;
                    foreach (var r in list)
                    {
                        if (Mathf.Abs(r.s - c.s) > game.barrel + 0.2f) continue;
                        for (int lane = 0; lane < 3; lane++)
                            Check((r.shut & (1 << lane)) == 0 || Mathf.Abs(RunnerRows.Lanes[lane] - c.x) > 2f * game.barrel, $"road {seed}: a candy in a barrel at {c.s:0} m");
                    }
                }
            }
            report.Append($"{roads} ROADS THROUGH 2 KM at {speed:0.0} m/s: {rows.Sum()} rows, {far} whole-road jumps (all with {game.farJump} s for it), {wrongs - before} wrong\n");
            report.Append(PerBand("gap, mean (shortest)", i => $"{gaps[i] / Mathf.Max(1, rows[i] - (i == 0 ? roads : 0)):0.0} ({shortest[i]:0.0})"));
            report.Append(PerBand("rows with one lane open", i => $"{100f * single[i] / Mathf.Max(1, rows[i]):0}%"));
            report.Append(PerBand("candies per 100 m", i => $"{candies[i] / (float)roads / (Bands[i + 1] - Bands[i]) * 100f:0}"));
        }

        private static int Shuts(int mask) => (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);

        // ---------- real roads (Runner Road itself), a runner that keeps to the open lanes ----------

        private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static readonly Dictionary<(System.Type, string), FieldInfo> fields = new();

        private static T Get<T>(object from, string name)
        {
            var key = (from.GetType(), name);
            if (!fields.TryGetValue(key, out var field)) fields[key] = field = key.Item1.GetField(name, Hidden);
            return (T)field.GetValue(from);
        }

        private class Drive
        {
            public int blasts, chances, hits, bumps, candies;
            public readonly int[] blastsBy = new int[Bands.Length - 1], rowsBy = new int[Bands.Length - 1], candiesBy = new int[Bands.Length - 1];
            public int walls, atWalls;
            public float shortestCool = float.MaxValue, shortestShake = float.MaxValue, firstBlast = float.MaxValue;
        }

        private static void Roads(RunnerPacing pacing, Numbers game, int real, int first)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var parent = new GameObject("Back Road Test") { hideFlags = HideFlags.HideAndDontSave };
            var bug = new GameObject("Bug Stand-in") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(parent, scene);
            SceneManager.MoveGameObjectToScene(bug, scene);
            try
            {
                foreach (var (speed, roads) in new[] { (game.top, real), (5f, Mathf.CeilToInt(real / 5f)), (2f, Mathf.CeilToInt(real / 5f)) })
                {
                    int before = wrongs;
                    var d = new Drive();
                    for (int seed = first; seed < first + roads; seed++) Run(pacing, game, parent.transform, bug, seed, speed, 0f, 2000f, d);
                    report.Append($"{roads} REAL ROADS at {speed:0.0} m/s: {d.blasts} blasts, the first at {d.firstBlast:0} m, {d.shortestCool:0.0} s apart at least, " +
                                  $"shaking {d.shortestShake:0.00} s at least; bugs met {d.hits}, bumps {d.bumps}, {wrongs - before} wrong\n");
                    report.Append(PerBand("blasts per 100 rows", i => $"{100f * d.blastsBy[i] / Mathf.Max(1, d.rowsBy[i]):0.0}"));
                }
                // The same roads with riddle walls: nothing of the road's is in their stretch, and no bug.
                var riddles = new Drive();
                int wrongBefore = wrongs, walled = Mathf.CeilToInt(real / 2f);
                for (int seed = first; seed < first + walled; seed++) Run(pacing, game, parent.transform, bug, seed, game.top, 0f, 2000f, riddles, true);
                report.Append($"{walled} REAL ROADS WITH RIDDLE WALLS: {riddles.walls} walls passed, {riddles.blasts} blasts, bugs about at a question {riddles.atWalls}, bugs met {riddles.hits}, bumps {riddles.bumps}, {wrongs - wrongBefore} wrong\n");
                // 90 s on the spot, before the bugs' part of the road.
                var still = new Drive();
                foreach (float s in new[] { 60f, 240f, 440f }) Run(pacing, game, parent.transform, bug, 7, 0f, s, s, still);
                Check(still.blasts == 0, "a blast while standing still");
                report.Append($"90 s STANDING STILL at 60, 240 and 440 m: {still.blasts} blasts\n");
                var was = new Drive();
                int olds = Mathf.CeilToInt(real / 5f);
                for (int seed = first; seed < first + olds; seed++) Run(null, game, parent.transform, bug, seed, 5f, 0f, 2000f, was);
                report.Append(PerBand("THE OLD PACING at 5 m/s, candies per 100 m", i => $"{was.candiesBy[i] / (float)olds / (Bands[i + 1] - Bands[i]) * 100f:0}"));
                report.Append(PerBand("its blasts per 100 rows", i => $"{100f * was.blastsBy[i] / Mathf.Max(1, was.rowsBy[i]):0.0}"));
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(bug);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        // One road driven at one speed: what blows up, where, and whether there was a way round.
        private static void Run(RunnerPacing pacing, Numbers game, Transform parent, GameObject bug, int seed, float speed, float from, float to, Drive d, bool walls = false)
        {
            const float dt = 1f / 15f;
            float now = 1f, s = from, x = 0f;
            var road = RunnerRoad.Make(parent, Vector3.zero, Vector3.forward, new RunnerRoad.Setup
            {
                pacing = pacing, tileLength = game.tile, tilesAhead = game.ahead, tilesBehind = game.behind, dodgeSeconds = game.dodge,
                quietTiles = Mathf.RoundToInt(game.quiet / game.tile), farJumpSeconds = game.farJump, topSpeed = game.top, barrelRadius = game.barrel,
                barrelMaterials = new Material[0], candies = new[] { new RunnerRoad.CandyLook { materials = new Material[0] } },
                candiesOnBarrel = 0, bugLook = bug, bugSpeed = game.bugSpeed, bugRadius = game.bug, blastMostAhead = game.blastMost, faceJump = false,
                clock = () => (now, dt),
                gates = walls ? new RunnerGatePlan(pacing) : null,
            }, seed);
            int wall = -1;
            try
            {
                var tiles = (System.Collections.IList)Get<object>(road, "tiles");
                var bugs = (System.Collections.IList)Get<object>(road, "bugs");
                var rows = new List<(float s, int shut, object row)>();
                var seen = new HashSet<object>();
                // (Standing still: 90 s. Running: until it's there, and never longer than twice the time that takes.)
                bool still = speed <= 0f;
                float lastBlast = -100f, end = still ? 90f : 2f * (to - from) / speed + 10f, counted = 0f;
                int blasts = 0, target = 1;
                object warned = null;
                int[] hitBy = new int[32];
                while (now < end && (still || s < to) && !TooLong)
                {
                    now += dt;
                    s += speed * dt;
                    road.TopSpeed = Mathf.Max(game.top, speed);
                    road.PlayerSpeed = speed;
                    road.PlayerX = x;
                    road.Difficulty = now / 90f;
                    road.Blasts = pacing != null || now > 60f;
                    road.Tick(s, s - 10f);
                    // The road as it is now.
                    rows.Clear();
                    foreach (var tile in tiles)
                    {
                        float start = Get<float>(tile, "start");
                        if (start >= counted && start < 2000f)
                        {
                            counted = start + game.tile;
                            d.candiesBy[Band(start)] += Get<System.Collections.ICollection>(tile, "candies").Count;
                            foreach (var row in Get<System.Collections.IEnumerable>(tile, "rows")) d.rowsBy[Band(start)]++;
                        }
                        if (start + game.tile < s) continue;
                        foreach (var row in Get<System.Collections.IEnumerable>(tile, "rows"))
                        {
                            float at = start + Get<float>(row, "z");
                            if (at > s + 0.3f) rows.Add((at, Get<int>(row, "shut"), row));
                        }
                    }
                    if (walls && road.Gates.Ahead(s, out var g) && s > g.readFrom && s < g.plane)
                    {
                        string where = $"road {seed}, the riddle at {g.s:0} m";
                        if (g.id != wall)
                        {
                            wall = g.id;
                            d.walls++;
                            foreach (var row in rows) Check(row.s < g.clearFrom || row.s > g.clearTo, $"{where}: a row at {row.s:0.0} m");
                            foreach (var tile in tiles)
                                foreach (var candy in Get<System.Collections.IEnumerable>(tile, "candies"))
                                {
                                    float at = Get<float>(tile, "start") + Get<Transform>(candy, "t").localPosition.z;
                                    Check(at <= g.readFrom + 0.01f || at >= g.resume - 0.01f, $"{where}: a candy at {at:0.0} m");
                                }
                        }
                        if (road.BugsOut > 0) d.atWalls++;
                        Check(road.BugsOut == 0, $"{where}: a bug is about");
                    }
                    if (rows.Count == 0) continue;
                    var warnedNow = Get<object>(road, "warnedRow");
                    if (warnedNow != null && warnedNow != warned)
                    {
                        // About to blow up: from the row before it there's a way round the bug, and on from there.
                        int k = rows.FindIndex(r => r.row == warnedNow), lane = road.LastBlastLane;
                        string at = $"road {seed} at {(k < 0 ? s : rows[k].s):0} m ({speed} m/s)";
                        Check(k == 1, $"{at}: blows up {k} rows ahead");
                        if (k == 1)
                        {
                            Check((rows[0].shut & (1 << lane)) == 0, $"{at}: the bug's lane isn't the way through the row before");
                            Check((rows[1].shut & (1 << lane)) != 0, $"{at}: nothing to blow up in that lane");
                            int escape = RunnerRows.Escape(rows[1].shut, lane);
                            Check(escape >= 0, $"{at}: no way round the bug");
                            if (rows.Count > 2 && escape >= 0) Check(RunnerRows.OpenNear(rows[2].shut, escape), $"{at}: the way round leads nowhere");
                            Check(rows[1].s >= pacing.blastFrom, $"{at}: before {pacing.blastFrom} m");
                            Check(road.LastMeetZ >= rows[0].s + 0.5f, $"{at}: the bug is met at the row itself");
                            d.blastsBy[Band(rows[1].s)]++;
                            d.firstBlast = Mathf.Min(d.firstBlast, rows[1].s);
                            float cool = now - lastBlast, least = pacing.At(rows[1].s).blastEvery;
                            Check(cool >= least - 0.5f, $"{at}: {cool:0.0} s after the last blast");
                            if (lastBlast > 0f) d.shortestCool = Mathf.Min(d.shortestCool, cool);
                            d.shortestShake = Mathf.Min(d.shortestShake, Get<float>(road, "warnedAt") - now);
                            lastBlast = now;
                        }
                    }
                    warned = warnedNow;
                    if (road.BlastCount > blasts)
                    {
                        if (pacing == null) d.blastsBy[Band(rows[Mathf.Min(1, rows.Count - 1)].s)]++;
                        d.blasts += road.BlastCount - blasts;
                        blasts = road.BlastCount;
                    }
                    if (speed <= 0f) continue;
                    // The runner: the open lane nearest to it at the next row; round a bug that comes up its lane.
                    if (rows[0].s - s < Mathf.Max(6f, speed * 1.5f)) target = Nearest(rows[0].shut, x, target);
                    for (int b = 0; b < bugs.Count; b++)
                    {
                        if (!Get<bool>(bugs[b], "live")) { hitBy[b] = 0; continue; }
                        float bx = Get<float>(bugs[b], "x"), bz = Get<float>(bugs[b], "z") - s;
                        if (hitBy[b] == 0 && Mathf.Abs(bz) < game.bug + 0.25f && Mathf.Abs(bx - x) < game.bug + 0.25f) { hitBy[b] = 1; d.hits++; }
                        if (bz < -0.6f || bz > (speed + game.bugSpeed) * 0.9f || Mathf.Abs(bx - RunnerRows.Lanes[target]) > 0.8f || rows[0].s - s < bz) continue;
                        int round = RunnerRows.Escape(rows[0].shut, target);
                        if (round >= 0) target = round;
                    }
                    x = Mathf.MoveTowards(x, RunnerRows.Lanes[target], 2f * dt);
                    if (rows[0].s - s < 0.6f && (rows[0].shut & (1 << Lane(x))) != 0 && seen.Add(rows[0].row)) d.bumps++;
                }
            }
            finally
            {
                // (Its meshes and its lights' material: nothing cleans up after it in the Editor.)
                foreach (var name in new[] { "floorMesh", "lightsMesh", "postsMesh", "glowMesh", "lightsMaterial" })
                {
                    var own = Get<Object>(road, name);
                    if (own != null) Object.DestroyImmediate(own);
                }
                Game.Locomotion.FallEdge.RemoveSafeWalk(Get<BoxCollider>(road, "floorBox"));
                Object.DestroyImmediate(road.gameObject);
            }
        }

        private static int Lane(float x) => x < -0.8f ? 0 : x > 0.8f ? 2 : 1;

        private static int Nearest(int shut, float x, int keep)
        {
            if ((shut & (1 << keep)) == 0) return keep;
            int best = keep;
            float bestD = float.MaxValue;
            for (int lane = 0; lane < 3; lane++)
            {
                float d = Mathf.Abs(RunnerRows.Lanes[lane] - x);
                if ((shut & (1 << lane)) != 0 || d >= bestD) continue;
                bestD = d;
                best = lane;
            }
            return best;
        }

        // ---------- the chase (Runner Chase's own numbers, the giant's own times) ----------

        private class Runner
        {
            public string name;
            /// <summary>A set speed (0: the road's carry plus this walk, plus the candies).</summary>
            public float set, walk;
            public bool candies;
            /// <summary>A bump every so many rows (0: never), so many in a row, whole seconds stopped at these metres, and going back.</summary>
            public int bumpEvery, bumpRun = 1;
            public float stopAt = -1f, stopFor, backAt = -1f, backFor;
            public float seconds = 900f;
        }

        private static void Chases(RunnerPacing pacing, Numbers game)
        {
            const int runs = 20;
            report.Append($"CHASES, {runs} roads each (caught, the median and the soonest; then one of them)\n");
            var runners = new[]
            {
                new Runner { name = "2 m/s, no bumps", set = 2f },
                new Runner { name = "5 m/s, no bumps", set = 5f },
                new Runner { name = "5 m/s, bump every 4th row", set = 5f, bumpEvery = 4 },
                new Runner { name = "5 m/s, two bumps running every 8 rows", set = 5f, bumpEvery = 8, bumpRun = 2 },
                new Runner { name = "stands still, carried only", walk = 0f },
                new Runner { name = "walks, no candies, bump every row", walk = 1.1f, bumpEvery = 1 },
                new Runner { name = "walks, all candies, bump every 6th row", walk = 1.1f, candies = true, bumpEvery = 6 },
                new Runner { name = "walks, all candies, no bumps", walk = 1.1f, candies = true },
                new Runner { name = "2 m/s, 90 s held at 100 m", set = 2f, stopAt = 100f, stopFor = 90f },
                new Runner { name = "2 m/s, 90 s held at 240 m", set = 2f, stopAt = 240f, stopFor = 90f },
                new Runner { name = "2 m/s, turns back at 200 m for 60 s", set = 2f, backAt = 200f, backFor = 60f },
            };
            foreach (var r in runners)
            {
                foreach (bool old in new[] { false, true })
                {
                    string one = "";
                    var ends = new List<(float metres, float seconds)>();
                    for (int seed = 1; seed <= runs; seed++)
                    {
                        var (metres, seconds) = Chase(pacing, game, r, old, seed, out string line);
                        if (metres > 0f) ends.Add((metres, seconds));
                        if (seed == 1) one = line;
                    }
                    ends.Sort();
                    report.Append($"  {(old ? "      old" : r.name)}: {ends.Count}/{runs} caught" +
                                  (ends.Count > 0 ? $", {ends[ends.Count / 2].metres:0} m {ends[ends.Count / 2].seconds:0} s, soonest {ends[0].metres:0} m" : "") + (old ? "\n" : "; " + one));
                }
            }
        }

        // Metres and seconds it was caught at (-1: not in 2 km or its seconds).
        private static (float metres, float seconds) Chase(RunnerPacing pacing, Numbers game, Runner who, bool old, int seed, out string line)
        {
            const float dt = 1f / 72f;
            var plan = new RunnerRows(pacing, seed, game.quiet, game.dodge, game.farJump);
            var rows = new List<RunnerRows.Row>();
            var eaten = new HashSet<int>();
            int nextRow = 0;
            float t = 0f, s = -1.8f, best = 0f, progress = 0f, velocity = 0f, x = 0f, stumble = 0f, share = 1f, picked = 0f, stopped = 0f, backed = 0f, roared = -1f;
            float giant = game.start.z, giantX = 0f, to = giant, toX = 0f, from = giant, fromX = 0f;
            float phaseEnd = game.drop + game.roar + 0.05f, chaseStart = game.drop + game.roar;
            int phase = 0, bumps = 0;   // 0 resting, 1 winding up, 2 flying, 3 landed (or eating)
            float stop = game.recover, stops = game.recover;
            float hop = 0f, speedNow = 0f, closest = float.MaxValue, closestAt = 0f;
            string first = "none", borders = "";
            bool caught = false;
            var gapSum = new float[Bands.Length - 1];
            var gapCount = new int[Bands.Length - 1];
            var marks = new Queue<float>(new[] { 99f, 100f, 249f, 250f, 499f, 500f, 999f, 1000f });
            while (t < who.seconds && best < 2000f && !TooLong)
            {
                t += dt;
                var here = pacing.At(best);
                // The runner.
                float v;
                if (who.set > 0f) v = who.set;
                else
                {
                    float k = old ? Mathf.Clamp01(t / 60f) : here.carry;
                    v = Mathf.Lerp(game.carryFrom, game.carryTo, k) + (who.candies ? Mathf.Min(game.candyMost, picked * game.perCandy) : 0f) + who.walk;
                }
                if (t < stumble) v *= share;
                if (who.stopAt >= 0f && s >= who.stopAt && stopped < who.stopFor) { stopped += dt; v = 0f; }
                if (who.backAt >= 0f && best >= who.backAt && backed < who.backFor) { backed += dt; v = s > 20f ? -1.5f : 0f; }
                s += v * dt;
                best = Mathf.Max(best, s);
                picked += Mathf.Max(0f, v) * dt * 0.5f;
                progress = Mathf.Lerp(progress, v, 1f - Mathf.Exp(-dt / 1.2f));
                velocity = Mathf.Lerp(velocity, v, 1f - Mathf.Exp(-dt / 0.4f));
                plan.PlanTo(best + 60f, game.top);
                while (plan.TakeRow(best + 60f, out var row)) rows.Add(row);
                if (nextRow < rows.Count) x = Mathf.MoveTowards(x, RunnerRows.Lanes[rows[nextRow].free], 2f * dt);
                if (nextRow < rows.Count && s >= rows[nextRow].s - 0.6f)
                {
                    nextRow++;
                    if (who.bumpEvery > 0 && nextRow % who.bumpEvery < who.bumpRun)
                    {
                        var soft = bumps == 0 ? pacing.At(0f) : here;
                        share = old ? 0.35f : soft.stumbleShare;
                        stumble = t + (old ? 0.7f : soft.stumbleSeconds);
                        if (bumps++ == 0) first = $"{best:0} m {t:0} s";
                    }
                }
                if (roared < 0f && best >= pacing.safeMetres) roared = t;
                bool canCatch = old || (roared >= 0f && pacing.CanCatch(best, t - roared));
                float gap = Mathf.Sqrt((s - giant) * (s - giant) + (x - giantX) * (x - giantX));
                while (marks.Count > 0 && best >= marks.Peek())
                    borders += $" {marks.Dequeue():0}: {gap:0.0} m{(canCatch ? "!" : "")}";
                // The giant.
                if (phase == 2)
                {
                    float u = Mathf.Clamp01(1f - (phaseEnd - t) / hop);
                    giant = Mathf.Lerp(from, to, u);
                    giantX = Mathf.Lerp(fromX, toX, u);
                }
                if (t < phaseEnd) continue;
                if (phase == 0)
                {
                    from = giant;
                    fromX = giantX;
                    gapSum[Band(best)] += gap;
                    gapCount[Band(best)]++;
                    float length;
                    var player = new Vector3(x, 0f, s);
                    if (old)
                    {
                        speedNow = Mathf.Max(game.startSpeed + game.gain * (t - chaseStart), game.follow * Mathf.Abs(velocity));
                        if (gap > game.farGap) speedNow += (gap - game.farGap) * game.catchUp;
                        length = Mathf.Clamp(speedNow * (game.windUp + game.recover + game.flight) /
                                             Mathf.Max(0.05f, 1f - speedNow * game.flight * 0.5f / game.longest), game.shortest, game.longest);
                    }
                    else
                    {
                        speedNow = RunnerChase.Speed(here, progress, gap, stop, canCatch);
                        length = RunnerChase.HopLength(speedNow, game.windUp, game.flight, stops, game.longest);
                    }
                    float air = RunnerChase.FlightFor(game.flight, length, game.longest);
                    var ahead = player + Vector3.forward * (velocity * (game.windUp + air) * game.lead);
                    float keep = canCatch ? 0f : pacing.KeepOff(best, game.reach);
                    var land = RunnerChase.Landing(new Vector3(giantX, 0f, giant), player, ahead, length, game.radius, keep);
                    land.x = Mathf.Clamp(land.x, -1f, 1f);
                    if (!old) land = RunnerChase.BackOff(land, player, giant > s ? Vector3.forward : Vector3.back, keep);
                    to = land.z;
                    toX = land.x;
                    phase = 1;
                    phaseEnd = t + game.windUp;
                    hop = RunnerChase.FlightFor(game.flight, Vector2.Distance(new Vector2(fromX, from), new Vector2(toX, to)), game.longest);
                }
                else if (phase == 1)
                {
                    phase = 2;
                    phaseEnd = t + hop;
                }
                else if (phase == 2)
                {
                    giant = to;
                    giantX = toX;
                    gap = Mathf.Sqrt((s - giant) * (s - giant) + (x - giantX) * (x - giantX));
                    if (!canCatch)
                    {
                        if (gap < closest) { closest = gap; closestAt = best; }
                        if (!old) Check(gap > game.reach, $"{who.name}: lands on the runner at {best:0} m, before he may");
                    }
                    if (canCatch && gap <= game.reach)
                    {
                        caught = true;
                        if (!old) Check(best >= pacing.safeMetres + pacing.blendMetres, $"{who.name}: caught at {best:0} m");
                        break;
                    }
                    int barrels = 0;
                    for (int i = 0; i < rows.Count; i++)
                        if (rows[i].s >= Mathf.Min(from, to) - game.radius - 0.3f && rows[i].s <= Mathf.Max(from, to) + game.radius + 0.3f && eaten.Add(i)) barrels += 2 * Shuts(rows[i].shut);
                    phase = 3;
                    stop = barrels > 0 ? Mathf.Min(game.eatMost, game.eat + game.eatEach * (barrels - 1)) : game.recover;
                    stops = RunnerChase.Stops(stops, stop);
                    phaseEnd = t + stop;
                }
                else
                {
                    phase = 0;
                    phaseEnd = t + 0.09f;
                }
            }
            line = $"first stumble {first}, ran {best:0} m in {t:0} s, picked about {picked:0}" +
                   (closest < float.MaxValue ? $", nearest landing while safe {closest:0.0} m (at {closestAt:0} m)" : "") + "\n";
            if (who.set > 0f && who.bumpEvery == 0 && who.stopAt < 0f && who.backAt < 0f) line += $"      gap at{borders}\n";
            if (who.set > 0f && who.stopAt < 0f && who.backAt < 0f)
                line += "    " + PerBand("gap as he winds up, mean", i => gapCount[i] > 0 ? $"{gapSum[i] / gapCount[i]:0.0}" : "-");
            return (caught ? best : -1f, t);
        }

        private static string Log(string line)
        {
            Debug.Log($"{Tag} {line}");
            return line;
        }
    }
}
