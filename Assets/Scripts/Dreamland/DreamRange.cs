using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The physics range: its marked button puts this station (and only it) back as it was. What a hand holds stays in the hand:
    /// it goes home a little after it's let go, so a throw is still a whole throw.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamRange : MonoBehaviour, IDreamRestore
    {
        [Tooltip("The marked button.")]
        public DreamTouch button;
        [Tooltip("Something held at the restore goes home this long after it's let go, in seconds.")]
        [Min(0f)] public float heldGoesAfter = 3f;
        public AudioClip[] doneSounds = System.Array.Empty<AudioClip>();

        public int Restores { get; private set; }
        public int Waiting => waiting.Count;

        private DreamToy[] toys;
        private IDreamRestore[] stations;
        private readonly List<DreamToy> waiting = new();

        private void Start()
        {
            toys = GetComponentsInChildren<DreamToy>(true);
            stations = GetComponentsInChildren<IDreamRestore>(true);
            if (button != null) button.Touched += OnButton;
        }

        private void OnDestroy()
        {
            if (button != null) button.Touched -= OnButton;
        }

        private void OnButton(DreamTouch _) => Restore();

        public void Restore()
        {
            Restores++;
            foreach (var s in stations) if (!ReferenceEquals(s, this)) s.Restore();
            foreach (var t in toys)
            {
                if (t == null) continue;
                if (t.IsHeld) { if (!waiting.Contains(t)) waiting.Add(t); }
                else if (t.isActiveAndEnabled) t.GoHome(true);
            }
            if (button != null) DreamSound.Play(doneSounds, button.transform.position, 0.5f, Vector2.one);
        }

        private void Update()
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var t = waiting[i];
                if (t != null && (t.IsHeld || Time.time - t.FreeSince < heldGoesAfter)) continue;
                if (t != null) t.GoHome(true);
                waiting.RemoveAt(i);
            }
        }
    }
}
