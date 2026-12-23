using System.Collections.Generic;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The start rooftop out of the way of a Free Play game that's built round the world's middle (Ball Valley): not seen, not
    /// touched, not heard, but still there and still running, exactly where it was. Nothing is moved or switched off as a
    /// whole: an FSM that's off and on again starts from its beginning. What shows up on it meanwhile is put away too.
    /// </summary>
    public class FreePlayAside
    {
        private readonly List<Transform> roots = new();
        private readonly HashSet<Object> done = new();
        private readonly List<Renderer> looks = new();
        private readonly List<Collider> solids = new();
        private readonly List<(Rigidbody body, RigidbodyInterpolation how)> bodies = new();
        private readonly List<Canvas> boards = new();
        private readonly List<Light> lights = new();
        private readonly List<AudioSource> sounds = new();
        private float nextLook;

        public bool Away => roots.Count > 0;
        /// <summary>For tests: how many looks and solids are put away.</summary>
        public int Looks => looks.Count;
        public int Solids => solids.Count;

        public void Hide(IEnumerable<Transform> these)
        {
            foreach (var t in these)
                if (t != null && !roots.Contains(t)) roots.Add(t);
            Look();
            Physics.SyncTransforms();
        }

        /// <summary>Every frame while it's away: what has shown up on it since.</summary>
        public void Tick()
        {
            if (!Away || Time.unscaledTime < nextLook) return;
            Look();
        }

        private void Look()
        {
            nextLook = Time.unscaledTime + 0.5f;
            foreach (var root in roots)
            {
                if (root == null) continue;
                // Bodies first: one that isn't held falls the moment its floor is gone.
                foreach (var b in root.GetComponentsInChildren<Rigidbody>(true))
                {
                    if (b.isKinematic || !done.Add(b)) continue;
                    bodies.Add((b, b.interpolation));
                    b.isKinematic = true;
                }
                foreach (var c in root.GetComponentsInChildren<Collider>(true))
                {
                    if (!c.enabled || !done.Add(c)) continue;
                    solids.Add(c);
                    c.enabled = false;
                }
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.forceRenderingOff || !done.Add(r)) continue;
                    looks.Add(r);
                    r.forceRenderingOff = true;
                }
                foreach (var c in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (!c.enabled || !done.Add(c)) continue;
                    boards.Add(c);
                    c.enabled = false;
                }
                foreach (var l in root.GetComponentsInChildren<Light>(true))
                {
                    if (!l.enabled || !done.Add(l)) continue;
                    lights.Add(l);
                    l.enabled = false;
                }
                foreach (var a in root.GetComponentsInChildren<AudioSource>(true))
                {
                    if (a.mute || !done.Add(a)) continue;
                    sounds.Add(a);
                    a.mute = true;
                }
            }
        }

        public void Show()
        {
            foreach (var r in looks) if (r != null) r.forceRenderingOff = false;
            foreach (var c in solids) if (c != null) c.enabled = true;
            foreach (var c in boards) if (c != null) c.enabled = true;
            foreach (var l in lights) if (l != null) l.enabled = true;
            foreach (var a in sounds) if (a != null) a.mute = false;
            Physics.SyncTransforms();
            foreach (var (b, how) in bodies)
            {
                if (b == null) continue;
                b.isKinematic = false;
                b.interpolation = how;
            }
            looks.Clear();
            solids.Clear();
            boards.Clear();
            lights.Clear();
            sounds.Clear();
            bodies.Clear();
            done.Clear();
            roots.Clear();
        }
    }
}
