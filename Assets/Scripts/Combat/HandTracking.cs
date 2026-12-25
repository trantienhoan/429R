using UnityEngine;
using UnityEngine.XR;

namespace Game.Combat
{
    /// <summary>
    /// Whether a controller has lost its place right now, so a gesture stops instead of going on by itself (Fairy Hand,
    /// Fairy Beam, Guard Shield, Fist Bump). Lost: a controller that was there is gone, or no longer knows where it is or
    /// how it's turned. One only guessed for a moment (hidden from the cameras, but still placed) isn't lost; no
    /// controller at all (the Editor without a headset) isn't either. Read once a frame.
    /// </summary>
    public static class HandTracking
    {
        /// <summary>Tests: this hand (0 left, 1 right) is lost while true.</summary>
        public static readonly bool[] TestLost = new bool[2];

        private static readonly bool[] everThere = new bool[2];
        private static readonly bool[] lost = new bool[2];
        private static int readAt = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            readAt = -1;
            for (int i = 0; i < 2; i++) TestLost[i] = everThere[i] = lost[i] = false;
        }

        public static bool Lost(bool left)
        {
            var settings = HandsFeedbackSettings.I;
            if (settings == null || !settings.freshGesture) return false;
            if (readAt != Time.frameCount)
            {
                readAt = Time.frameCount;
                lost[0] = Read(0, XRNode.LeftHand);
                lost[1] = Read(1, XRNode.RightHand);
            }
            return lost[left ? 0 : 1];
        }

        private static bool Read(int hand, XRNode node)
        {
            if (TestLost[hand]) return true;
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid) return everThere[hand];
            everThere[hand] = true;
            const InputTrackingState placed = InputTrackingState.Position | InputTrackingState.Rotation;
            return device.TryGetFeatureValue(CommonUsages.trackingState, out InputTrackingState state) && (state & placed) != placed;
        }
    }
}
