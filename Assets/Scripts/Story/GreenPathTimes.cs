using System.Text;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Test builds and the Editor only: writes down when things happen on each crossing of the green path (the hallway
    /// formed, the ride began, the player out, the next room ready, the portal reached, the teleport), so the old and the
    /// new ride can be compared. One line in the log a crossing. It only looks.
    /// </summary>
    public sealed class GreenPathTimes : MonoBehaviour
    {
        /// <summary>The last crossing's times, in seconds since its path showed (-1: it didn't happen).</summary>
        public static float Formed { get; private set; } = -1f;
        public static float Ride { get; private set; } = -1f;
        public static float Out { get; private set; } = -1f;
        public static float Ready { get; private set; } = -1f;
        public static float Portal { get; private set; } = -1f;
        public static float Teleport { get; private set; } = -1f;
        public static float LongestFrame { get; private set; }
        public static int Crossings { get; private set; }
        /// <summary>Every crossing's line so far, for tests.</summary>
        public static readonly StringBuilder Log = new StringBuilder();

        private GreenPathRun run;
        private float since;
        private bool written;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Crossings = 0;
            Log.Clear();
        }

        /// <summary>Watches this run (nothing in a normal build).</summary>
        public static void Watch(GreenPathRun run)
        {
            if (!Debug.isDebugBuild) return;
            var times = run.gameObject.AddComponent<GreenPathTimes>();
            times.run = run;
            times.since = Time.time;
            Formed = Ride = Out = Ready = Portal = Teleport = -1f;
            LongestFrame = 0f;
        }

        private void LateUpdate()
        {
            if (run == null || written) return;
            float now = Time.time - since;
            var hall = run.Hallway;
            if (Formed < 0f && hall != null && hall.Formed) Formed = now;
            if (Ride < 0f && hall != null && hall.CarryingSpeed > 0f) Ride = now;
            if (Ride >= 0f && Teleport < 0f) LongestFrame = Mathf.Max(LongestFrame, Time.unscaledDeltaTime);
            if (Out < 0f && run.PlayerOut) Out = now;
            if (Ready < 0f && run.RoomReady) Ready = now;
            var eyes = Camera.main;
            if (Portal < 0f && hall != null && hall.Formed && run.Path != null && eyes != null)
            {
                var off = eyes.transform.position - run.Path.ZoneAt;
                off.y = 0f;
                if (off.magnitude <= GreenPathSettings.Instance.ZoneRadius) Portal = now;
            }
            if (Teleport < 0f && run.Teleporting) Teleport = now;
            if (Teleport < 0f) return;
            written = true;
            Crossings++;
            string line = $"formed {Formed:0.00}, ride {Ride:0.00}, out {Out:0.00}, room ready {Ready:0.00}, portal {Portal:0.00}, teleport {Teleport:0.00} s; " +
                          $"rode {Portal - Ride:0.00} s, waited {Teleport - Portal:0.00} s; longest frame {LongestFrame * 1000f:0} ms";
            Log.AppendLine(line);
            Debug.Log("[Green Path] " + line);
        }
    }
}
