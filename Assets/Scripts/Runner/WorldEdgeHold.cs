using System.Collections.Generic;
using UnityEngine;

namespace Game.Runner
{
    /// <summary>
    /// The world's edge, held open while something needs the player far out (the back road runner, user 2026-12-01:
    /// "this is an endless road, no matter how far Player run"). The player's Damage FSM kills them when they leave a
    /// trigger tagged FIREKILL (the Skydome's 75 m sphere round the world's middle). While anything holds it, every
    /// FIREKILL trigger sphere grows far out of reach. Once nothing holds it and the player is back inside its own size
    /// (e.g. put back at the start after a death), it shrinks back, so leaving it can't fire meanwhile.
    /// Added to the Skydome by Hold; nothing to set up.
    /// </summary>
    [DisallowMultipleComponent]
    public class WorldEdgeHold : MonoBehaviour
    {
        private const string Tag = "FIREKILL";
        private const float Grow = 200f;

        private static readonly HashSet<object> holders = new();

        private SphereCollider sphere;
        private float radius;
        private bool grown;

        /// <summary>Whether anything holds the edge open now.</summary>
        public static bool Held => holders.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => holders.Clear();

        /// <summary>Holds the world's edge open for <paramref name="who"/> until Release.</summary>
        public static void Hold(object who)
        {
            if (who == null) return;
            holders.Add(who);
            foreach (var c in FindObjectsByType<SphereCollider>(FindObjectsSortMode.None))
            {
                if (!c.isTrigger || !c.CompareTag(Tag)) continue;
                if (!c.TryGetComponent(out WorldEdgeHold hold)) hold = c.gameObject.AddComponent<WorldEdgeHold>();
                hold.Open(c);
            }
        }

        /// <summary><paramref name="who"/> no longer needs it: it closes once the player is back inside.</summary>
        public static void Release(object who)
        {
            if (who != null) holders.Remove(who);
        }

        private void Open(SphereCollider c)
        {
            enabled = true;
            if (grown) return;
            sphere = c;
            radius = c.radius;
            c.radius = radius * Grow;
            grown = true;
        }

        private void Update()
        {
            if (!grown || sphere == null)
            {
                enabled = false;
                return;
            }
            if (holders.Count > 0) return;
            var cam = Camera.main;
            if (cam == null) return;
            var t = sphere.transform;
            var middle = t.TransformPoint(sphere.center);
            var s = t.lossyScale;
            float size = radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
            // Back inside (with a little room): its own size again, without the player ever leaving it.
            if ((cam.transform.position - middle).magnitude > size - 2f) return;
            sphere.radius = radius;
            grown = false;
            enabled = false;
        }
    }
}
