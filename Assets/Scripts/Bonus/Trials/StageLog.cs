using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// What happened in a special stage, one line a run (docs/429-Special-Stages.md, 2026-12-22): stage, theme, difficulty,
    /// time, what the player did, rewards, health lost, how it ended and how the frames went. Only in the Editor and in
    /// development builds: it goes to the console and to "Stage Log.txt" in the game's data folder (never a save). In a
    /// release build Begin gives nothing and every call does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public class StageLog : MonoBehaviour
    {
        public static bool On => Application.isEditor || Debug.isDebugBuild;

        /// <summary>The run being logged now (null: none).</summary>
        public static StageLog Current { get; private set; }

        /// <summary>The last finished line (for tests).</summary>
        public static string LastLine { get; private set; } = "";

        public static string FilePath => Path.Combine(Application.persistentDataPath, "Stage Log.txt");

        private string stage = "";
        private string difficulty = "";
        private float began;
        private bool ended;
        private float health = -1f, healthAt, lost;
        private readonly Dictionary<string, int> counts = new();
        private readonly Dictionary<string, string> facts = new();
        // The frames: how many, how many slower than 72 a second, the worst, and the memory asked for.
        private int frames, slow;
        private float worst;
        private long bytes, worstBytes;
        private ProfilerRecorder gc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            LastLine = "";
        }

        /// <summary>A run starts (its log goes with 'owner': gone before End, it was left).</summary>
        public static void Begin(Component owner, string stage, string difficulty = "")
        {
            if (!On || owner == null) return;
            if (Current != null) Current.Finish("cut off");
            var log = owner.gameObject.AddComponent<StageLog>();
            log.stage = stage;
            log.difficulty = difficulty;
            log.began = Time.time;
            if (Game.Saving.PlayerBoosts.TryGetHealth(out float now)) log.health = log.healthAt = now;
            log.gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            Current = log;
        }

        public static void Difficulty(string name)
        {
            if (Current != null) Current.difficulty = name;
        }

        public static void Count(string what, int by = 1)
        {
            if (Current == null) return;
            Current.counts.TryGetValue(what, out int now);
            Current.counts[what] = now + by;
        }

        public static void Note(string what, string value)
        {
            if (Current != null) Current.facts[what] = value;
        }

        public static int CountOf(string what) => Current != null && Current.counts.TryGetValue(what, out int now) ? now : 0;

        /// <summary>The run is over: won, time up, ... The line is written.</summary>
        public static void End(string how)
        {
            if (Current != null) Current.Finish(how);
        }

        private void Update()
        {
            frames++;
            float dt = Time.unscaledDeltaTime;
            if (dt > 1f / 72f * 1.5f) slow++;
            worst = Mathf.Max(worst, dt);
            long got = gc.Valid ? gc.LastValue : 0;
            bytes += got;
            worstBytes = Math.Max(worstBytes, got);
            if (!Game.Saving.PlayerBoosts.TryGetHealth(out float now)) return;
            if (health >= 0f && now < health) lost += health - now;
            health = now;
        }

        private void OnDestroy()
        {
            if (!ended) Finish(Game.Saving.Checkpoints.IsDying ? "died" : "left");
        }

        private void Finish(string how)
        {
            if (ended) return;
            ended = true;
            if (Current == this) Current = null;
            var line = new StringBuilder();
            line.Append(stage).Append(" | ").Append(Game.Themes.ThemeState.Current).Append(" | ")
                .Append(difficulty.Length > 0 ? difficulty : "-").Append(" | ")
                .Append((Time.time - began).ToString("0.0")).Append(" s | ").Append(how).Append(" | health ")
                .Append(healthAt.ToString("0")).Append(" lost ").Append(lost.ToString("0")).Append(" left ").Append(health.ToString("0"));
            foreach (var pair in counts) line.Append(" | ").Append(pair.Key).Append(' ').Append(pair.Value);
            foreach (var pair in facts) line.Append(" | ").Append(pair.Key).Append(' ').Append(pair.Value);
            line.Append(" | frames ").Append(frames).Append(" slow ").Append(slow).Append(" worst ")
                .Append((worst * 1000f).ToString("0")).Append(" ms | GC ").Append(frames > 0 ? bytes / frames : 0)
                .Append(" B a frame, most ").Append(worstBytes);
            if (gc.Valid) gc.Dispose();
            LastLine = line.ToString();
            Debug.Log("[Stage Log] " + LastLine);
            try
            {
                File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + LastLine + "\n");
            }
            catch (IOException) { }
            Destroy(this);
        }
    }
}
