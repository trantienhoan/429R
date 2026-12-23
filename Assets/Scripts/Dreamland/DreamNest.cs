using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A bed for one catch, for this visit only. Let go over it, a catch sleeps there and costs nothing. On a full one the new
    /// one takes the place and the old one hops out: the player's choice, nothing is thrown away.
    /// </summary>
    public class DreamNest : MonoBehaviour
    {
        public static readonly List<DreamNest> All = new();

        public Transform place;
        [Min(0.05f)] public float reach = 0.42f;
        public AudioClip[] keepSounds = System.Array.Empty<AudioClip>();

        public DreamCatch Kept { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <summary>The nest this point is over (a free one before a full one), or null.</summary>
        public static DreamNest Near(Vector3 at)
        {
            DreamNest best = null;
            float near = float.MaxValue;
            for (int i = 0; i < All.Count; i++)
            {
                float d = Vector3.Distance(All[i].place.position, at);
                if (d > All[i].reach) continue;
                if (All[i].Kept != null) d += 0.1f;
                if (d < near) { near = d; best = All[i]; }
            }
            return best;
        }

        internal void Keep(DreamCatch c)
        {
            var old = Kept;
            Kept = c;
            c.InNest(this);
            DreamSound.Play(keepSounds, place.position, 0.45f, new Vector2(1f, 1.15f));
            if (old != null && old != c) old.OutOfNest(-transform.forward);
        }

        internal void Forget(DreamCatch c)
        {
            if (Kept == c) Kept = null;
        }
    }
}
