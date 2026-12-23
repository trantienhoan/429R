using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Dreamland
{
    /// <summary>The player's two hands and head, for the island's toys (from the game's own Fists: nothing is searched for).</summary>
    public static class DreamHands
    {
        private static Camera cam;

        public static Transform Head
        {
            get
            {
                if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
                return cam != null ? cam.transform : null;
            }
        }

        public static int Count => Fist.All.Count;
        public static Fist Get(int i) => Fist.All[i];
        public static Vector3 At(Fist hand) => hand.transform.position;

        /// <summary>How far the nearest hand is from Point (a big number with no hands), and which.</summary>
        public static float Nearest(Vector3 point, out Fist hand)
        {
            float best = float.MaxValue;
            hand = null;
            var all = Fist.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null) continue;
                float d = (all[i].transform.position - point).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                hand = all[i];
            }
            return hand != null ? Mathf.Sqrt(best) : 1000f;
        }

        /// <summary>The hand's own speed (in the play area: walking doesn't count).</summary>
        public static float Speed(Fist hand) => hand != null ? hand.HandVelocity.magnitude : 0f;

        /// <summary>The hand that holds this (null: none).</summary>
        public static Fist Holding(XRGrabInteractable grab)
        {
            if (grab == null || !grab.isSelected) return null;
            if (grab.firstInteractorSelecting is not Component by) return null;
            var all = Fist.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && by.transform.IsChildOf(all[i].transform)) return all[i];
            return null;
        }

        /// <summary>The other hand of the two (null with one).</summary>
        public static Fist Other(Fist hand)
        {
            var all = Fist.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && all[i] != hand) return all[i];
            return null;
        }

        /// <summary>A tap in the hand, only with Haptics on in the Dreamland Settings.</summary>
        public static void Tap(Fist hand, float strength = 0.3f, float seconds = 0.06f)
        {
            if (hand == null || !DreamSettings.Instance.haptics) return;
            var by = Fist.HandOf(hand);
            if (by is XRBaseInputInteractor input) input.SendHapticImpulse(strength, seconds);
        }

        public static float Flat(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
