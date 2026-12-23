using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Game.Bonus
{
    /// <summary>
    /// Whether the headset and the two controllers can be trusted now (Snowman Bridge; docs/429-Special-Stages.md P1-6,
    /// 2026-12-22). A part that lost its tracking, came back, or moved farther in one frame than a body can, and all of
    /// them after the view was recentred, isn't judged until it has been fine for a moment. A hidden controller only
    /// excuses itself: the head, the other hand and walking are still watched. Asked once a frame while he looks.
    /// </summary>
    public class TrackingWatch : MonoBehaviour
    {
        public const int Head = 0, Left = 1, Right = 2;

        private static readonly XRNode[] Nodes = { XRNode.Head, XRNode.LeftHand, XRNode.RightHand };
        private readonly float[] quietUntil = new float[3];
        private readonly bool[] hadIt = new bool[3];
        private readonly bool[] known = new bool[3];
        private static readonly List<XRInputSubsystem> Systems = new();
        private readonly List<XRInputSubsystem> watched = new();

        /// <summary>Times something was lost, jumped or was recentred (for the log and tests).</summary>
        public int Times { get; private set; }

        /// <summary>Test: this part has no tracking while true.</summary>
        public static readonly bool[] TestLost = new bool[3];

        private void OnEnable()
        {
            SubsystemManager.GetSubsystems(Systems);
            foreach (var s in Systems)
            {
                if (s == null) continue;
                s.trackingOriginUpdated += OnRecentred;
                watched.Add(s);
            }
        }

        private void OnDisable()
        {
            foreach (var s in watched) if (s != null) s.trackingOriginUpdated -= OnRecentred;
            watched.Clear();
        }

        private void OnRecentred(XRInputSubsystem system) => Recentred();

        /// <summary>The view was recentred: nothing is judged for a moment.</summary>
        public void Recentred()
        {
            Times++;
            for (int i = 0; i < 3; i++) Quiet(i);
        }

        private void Quiet(int part) => quietUntil[part] = Time.unscaledTime + StageTrials.I.bridge.trackingRest;

        /// <summary>Not to be judged now: 'moved' is how far this part went since the last frame, in metres.</summary>
        public bool Quiet(int part, float moved)
        {
            bool has = Has(part);
            if ((known[part] && has != hadIt[part]) || moved > StageTrials.I.bridge.trackingJump)
            {
                Times++;
                Quiet(part);
            }
            known[part] = true;
            hadIt[part] = has;
            if (!has) Quiet(part);
            return Time.unscaledTime < quietUntil[part];
        }

        // No device at all (the Editor's keyboard play): nothing to lose. One that is there but not tracked, or was there and
        // went to sleep: lost.
        private bool Has(int part)
        {
            if (TestLost[part]) return false;
            var device = InputDevices.GetDeviceAtXRNode(Nodes[part]);
            if (!device.isValid) return !known[part] || !everThere[part];
            everThere[part] = true;
            return !device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || tracked;
        }

        private readonly bool[] everThere = new bool[3];
    }
}
