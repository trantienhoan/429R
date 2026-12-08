using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// A theme look with colour variants (user, 2026-12-08: the Christmas present boxes get "random colors like the
    /// rooftop gifts"). Each Part is a MeshFilter with its looks; the first look is the one the theme pack puts on. If
    /// the parts show that first look when the object appears (so only in that theme: on Halloween they show their own
    /// meshes and this does nothing), one look is picked at random and every part takes it. Pieces (Match Broken on)
    /// take the look of the box of the same Group that broke where they appear, so a green present breaks into green
    /// pieces. Set up by Tools > 429 Game > Theme > Christmas Setup > 9 Present Boxes.
    /// </summary>
    [DisallowMultipleComponent]
    public class ThemeRandomLook : MonoBehaviour
    {
        [Serializable]
        public class Part
        {
            public MeshFilter filter;
            [Tooltip("The looks; the first is the theme pack's own.")]
            public Mesh[] looks = Array.Empty<Mesh>();
        }

        [Tooltip("Boxes and their pieces with the same group share looks.")]
        public string group = "Present";
        public Part[] parts = Array.Empty<Part>();
        [Tooltip("Pieces: take the look of the box of the same group that broke here (the nearest within Match Radius), " +
                 "else a random one.")]
        public bool matchBroken;
        [Min(0.05f)]
        public float matchRadius = 0.75f;

        /// <summary>The look picked (-1: none, e.g. on Halloween).</summary>
        public int Look { get; private set; } = -1;

        private struct Gone
        {
            public string group;
            public Vector3 at;
            public int look;
            public float time;
        }

        // Boxes with a look, and the ones that went in the last Gone Seconds (their pieces may come a moment later).
        private static readonly List<ThemeRandomLook> live = new();
        private static readonly List<Gone> gone = new();
        private const float GoneSeconds = 2f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            live.Clear();
            gone.Clear();
        }

        private void Awake()
        {
            int count = Count();
            if (count <= 1 || !ShowsFirstLook()) return;
            int look = matchBroken ? BrokenHere() : -1;
            if (look < 0 || look >= count) look = UnityEngine.Random.Range(0, count);
            Apply(look);
            if (!matchBroken) live.Add(this);
        }

        private void OnDestroy()
        {
            if (!live.Remove(this)) return;
            Prune();
            gone.Add(new Gone { group = group, at = transform.position, look = Look, time = Time.time });
        }

        private int Count()
        {
            int n = int.MaxValue;
            foreach (var p in parts)
                if (p != null && p.filter != null) n = Mathf.Min(n, p.looks != null ? p.looks.Length : 0);
            return n == int.MaxValue ? 0 : n;
        }

        private bool ShowsFirstLook()
        {
            bool any = false;
            foreach (var p in parts)
            {
                if (p == null || p.filter == null) continue;
                if (p.looks[0] == null || p.filter.sharedMesh != p.looks[0]) return false;
                any = true;
            }
            return any;
        }

        private void Apply(int look)
        {
            Look = look;
            foreach (var p in parts)
                if (p != null && p.filter != null && p.looks[look] != null) p.filter.sharedMesh = p.looks[look];
        }

        // The look of the box of this group nearest to here (still there or gone a moment ago), -1 if none is close.
        private int BrokenHere()
        {
            Prune();
            var here = transform.position;
            float best = matchRadius * matchRadius;
            int look = -1;
            foreach (var box in live)
            {
                if (box == null || box == this || box.group != group || box.Look < 0) continue;
                float d = (box.transform.position - here).sqrMagnitude;
                if (d > best) continue;
                best = d;
                look = box.Look;
            }
            foreach (var g in gone)
            {
                if (g.group != group) continue;
                float d = (g.at - here).sqrMagnitude;
                if (d > best) continue;
                best = d;
                look = g.look;
            }
            return look;
        }

        private static void Prune()
        {
            float old = Time.time - GoneSeconds;
            gone.RemoveAll(g => g.time < old);
            live.RemoveAll(b => b == null);
        }
    }
}
