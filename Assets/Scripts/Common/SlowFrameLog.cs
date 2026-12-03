using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Game
{
    /// <summary>
    /// Writes the game's slow frames into Player.log, so a lag in the headset can be told apart (user 2026-12-03: "sometime
    /// I get lagged, I wonder if that because of the game or the internet?").
    /// - A frame that took longer than Slow Ms: "[Slow Frame] 23:05:41 48 ms (GC) in Enemy 2 - Wait". At most one line every
    ///   Line Gap seconds; the frames in between are counted in the next line ("+3 more").
    /// - Every Summary Seconds: "[Frames] 23:06:00 last 60 s: avg 11.4 ms (88 fps), worst 48 ms, slow 4, GC 2, headset
    ///   dropped 12, in Enemy 2 - Wait". "Headset dropped" is the frames the headset's compositor had to repeat.
    /// A lag felt at a time with no slow frame and no dropped frames was not the game: it was the link to the headset
    /// (Air Link / Steam Link / Virtual Desktop Wi-Fi).
    /// Makes itself in builds (not in the Editor, where MCP calls and the inspector make slow frames).
    /// Player.log: %USERPROFILE%/AppData/LocalLow/MeLikePie/Four Twenty Knight - 429/Player.log (the run before is
    /// Player-prev.log).
    /// </summary>
    public class SlowFrameLog : MonoBehaviour
    {
        private const float SlowMs = 25f;
        private const float LineGap = 0.5f;
        private const float SummarySeconds = 60f;
        // The first seconds (loading, first JIT) are not counted.
        private const float SkipFirstSeconds = 10f;

        /// <summary>For tests in the Editor: make it there too.</summary>
        public static bool InEditor;

        private static SlowFrameLog instance;
        private readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        private float lastLine = -10f;
        private int unreported;
        private float unreportedWorst;
        private int lastGc;
        private float summaryStart;
        private int frames, slow, gcs;
        private double totalMs;
        private float worstMs;
        private int droppedAtStart = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make()
        {
            if ((Application.isEditor && !InEditor) || instance != null) return;
            var go = new GameObject("Slow Frame Log") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SlowFrameLog>();
        }

        /// <summary>For tests: make it now (in the Editor too).</summary>
        public static void MakeNow()
        {
            InEditor = true;
            Make();
        }

        private void Start()
        {
            lastGc = System.GC.CollectionCount(0);
            summaryStart = Time.realtimeSinceStartup;
            Debug.Log("[Frames] Slow frame log on: frames over " + SlowMs + " ms and a summary every " + SummarySeconds + " s.");
        }

        private void Update()
        {
            float now = Time.realtimeSinceStartup;
            float ms = Time.unscaledDeltaTime * 1000f;
            int gc = System.GC.CollectionCount(0);
            bool collected = gc != lastGc;
            lastGc = gc;
            if (now < SkipFirstSeconds) return;

            frames++;
            totalMs += ms;
            if (ms > worstMs) worstMs = ms;
            if (collected) gcs++;
            if (ms > SlowMs)
            {
                slow++;
                if (now - lastLine >= LineGap)
                {
                    lastLine = now;
                    string more = unreported > 0 ? $", +{unreported} more up to {unreportedWorst:0} ms" : "";
                    Debug.Log($"[Slow Frame] {System.DateTime.Now:HH:mm:ss} {ms:0} ms{(collected ? " (GC)" : "")} in {State()}{more}");
                    unreported = 0;
                    unreportedWorst = 0f;
                }
                else
                {
                    unreported++;
                    if (ms > unreportedWorst) unreportedWorst = ms;
                }
            }

            if (now - summaryStart >= SummarySeconds) Summary(now);
        }

        private void Summary(float now)
        {
            float avg = frames > 0 ? (float)(totalMs / frames) : 0f;
            int dropped = Dropped();
            string headset = dropped >= 0 && droppedAtStart >= 0 ? $", headset dropped {dropped - droppedAtStart}" : "";
            Debug.Log($"[Frames] {System.DateTime.Now:HH:mm:ss} last {now - summaryStart:0} s: avg {avg:0.0} ms " +
                      $"({(avg > 0f ? 1000f / avg : 0f):0} fps), worst {worstMs:0} ms, slow {slow}, GC {gcs}{headset}, in {State()}");
            droppedAtStart = dropped;
            summaryStart = now;
            frames = slow = gcs = 0;
            totalMs = 0;
            worstMs = 0f;
        }

        // The headset compositor's dropped (repeated) frames so far, or -1 if it can't tell.
        private int Dropped()
        {
            displays.Clear();
            SubsystemManager.GetSubsystems(displays);
            foreach (var display in displays)
                if (display != null && display.running && display.TryGetDroppedFrameCount(out int count)) return count;
            return -1;
        }

        private static string State()
        {
            string state = GameStages.ActiveState();
            return string.IsNullOrEmpty(state) ? "-" : state;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
