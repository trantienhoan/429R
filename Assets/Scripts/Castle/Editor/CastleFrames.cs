using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;

namespace Game.Castle.EditorTools
{
    /// <summary>
    /// Frame times of the Adventure, GAMESTAGES state by state (plan/game/429-Connected-Castle.md, section 10): the same
    /// numbers for the old route and for the Connected Castle, so they can be compared. Editor numbers only: never a headset's.
    /// Tools > 429 Game > Connected Castle > Play Mode > Frame Times (Play mode), again to stop and write the file.
    /// </summary>
    public static class CastleFrames
    {
        private class Row
        {
            public string state;
            public float from, till;
            public readonly List<float> ms = new(), gpu = new();
            public long gc, drawsMost, memoryMost;
            public int bodiesMost, enemiesMost;
        }

        private static readonly List<Row> rows = new();
        private static ProfilerRecorder main, gpu, draws, gc, memory;
        private static int frame = -1;
        private static float nextCount;
        private static string label = "";

        /// <summary>It's recording.</summary>
        public static bool On { get; private set; }

        public static void Begin(string what)
        {
            if (On) End(null);
            label = what;
            rows.Clear();
            frame = -1;
            main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            gpu = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GPU Frame Time");
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            On = true;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) { End(null); return; }
            if (Time.frameCount == frame) return;
            bool first = frame < 0;
            frame = Time.frameCount;
            string now = Game.GameStages.ActiveState() ?? "-";
            if (rows.Count == 0 || rows[^1].state != now) rows.Add(new Row { state = now, from = Time.unscaledTime });
            var row = rows[^1];
            row.till = Time.unscaledTime;
            if (first) return;
            row.ms.Add(Time.unscaledDeltaTime * 1000f);
            if (gpu.Valid && gpu.LastValue > 0) row.gpu.Add(gpu.LastValue / 1e6f);
            row.gc += gc.Valid ? gc.LastValue : 0;
            row.drawsMost = System.Math.Max(row.drawsMost, draws.Valid ? draws.LastValue : 0);
            row.memoryMost = System.Math.Max(row.memoryMost, memory.Valid ? memory.LastValue : 0);
            if (Time.unscaledTime < nextCount) return;
            nextCount = Time.unscaledTime + 1f;
            row.bodiesMost = Mathf.Max(row.bodiesMost, Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Count(b => !b.IsSleeping() && !b.isKinematic));
            row.enemiesMost = Mathf.Max(row.enemiesMost, Object.FindObjectsByType<Game.Enemies.SpiderBrain>(FindObjectsSortMode.None).Length);
        }

        /// <summary>Stops, and gives the table (written to the file too, when there is one).</summary>
        public static string End(string file)
        {
            if (!On) return "not recording";
            On = false;
            EditorApplication.update -= Tick;
            foreach (var r in new[] { main, gpu, draws, gc, memory }) if (r.Valid) r.Dispose();
            var sb = new StringBuilder();
            string N(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
            sb.AppendLine($"# {label}");
            sb.AppendLine($"Unity Editor, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}, theme {Game.Themes.ThemeState.Current}, {System.DateTime.Now:yyyy-MM-dd HH:mm}. Editor numbers, not a headset's.");
            sb.AppendLine();
            sb.AppendLine("| State | Seconds | Frames | Mean ms | 95 % | 99 % | Worst | GPU mean | Garbage KB/frame | Draw calls | Memory MB | Moving bodies | Bugs |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            void Line(string name, float seconds, List<float> ms, List<float> g, long garbage, long most, long mem, int bodies, int bugs)
            {
                if (ms.Count == 0) return;
                var s = ms.OrderBy(x => x).ToList();
                float At(float p) => s[Mathf.Clamp(Mathf.CeilToInt(p * s.Count) - 1, 0, s.Count - 1)];
                sb.AppendLine($"| {name} | {N(seconds)} | {ms.Count} | {N(ms.Average())} | {N(At(0.95f))} | {N(At(0.99f))} | {N(s[^1])} | {(g.Count > 0 ? N(g.Average()) : "-")} | {N(garbage / 1024f / ms.Count)} | {most} | {mem / 1048576} | {bodies} | {bugs} |");
            }
            foreach (var r in rows) Line(r.state, r.till - r.from, r.ms, r.gpu, r.gc, r.drawsMost, r.memoryMost, r.bodiesMost, r.enemiesMost);
            if (rows.Count > 0)
                Line("**All**", rows[^1].till - rows[0].from, rows.SelectMany(r => r.ms).ToList(), rows.SelectMany(r => r.gpu).ToList(), rows.Sum(r => r.gc),
                    rows.Max(r => r.drawsMost), rows.Max(r => r.memoryMost), rows.Max(r => r.bodiesMost), rows.Max(r => r.enemiesMost));
            if (!string.IsNullOrEmpty(file))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, sb.ToString());
            }
            return sb.ToString();
        }
    }
}
