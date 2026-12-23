using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A paint colour one can dip into: a bucket (hands and rocket tips), or the paint slime itself (rocket tips take its colour,
    /// so what was just painted on a friend flies as a firework).
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamPaintPot : MonoBehaviour
    {
        public static readonly List<DreamPaintPot> All = new();

        [Tooltip("Which of the Dreamland Settings' paints (-1 = the colour below).")]
        public int paint;
        public Color colour = Color.white;
        public bool rainbow;
        [Tooltip("The paint's surface.")]
        public Transform top;
        [Min(0.02f)] public float reach = 0.13f;
        [Tooltip("Hands dipped in it take the colour too.")]
        public bool hands = true;
        [Tooltip("Tinted with the colour.")]
        public Renderer surface;
        public AudioClip[] dipSounds = System.Array.Empty<AudioClip>();

        public Vector3 At => top != null ? top.position : transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Start()
        {
            var paints = DreamSettings.Instance.paints;
            if (paint >= 0 && paint < paints.Length) colour = paints[paint];
            DreamPaint.Tint(surface, colour, 0.35f);
        }

        private void Update()
        {
            if (!hands) return;
            for (int i = 0; i < DreamHands.Count; i++)
            {
                var hand = DreamHands.Get(i);
                if (hand == null || hand.IsHolding || (DreamHands.At(hand) - At).sqrMagnitude > reach * reach) continue;
                if (DreamPaint.Dip(hand, colour)) DreamSound.Play(dipSounds, At, 0.4f, new Vector2(1f, 1.25f));
            }
        }

        /// <summary>The pot this point is dipped in, or null.</summary>
        public static DreamPaintPot Under(Vector3 point)
        {
            for (int i = 0; i < All.Count; i++)
            {
                // (A slime that has just eaten is bigger.)
                float reach = All[i].reach * (All[i].top != null ? Mathf.Max(1f, All[i].top.lossyScale.x) : 1f);
                if ((All[i].At - point).sqrMagnitude <= reach * reach) return All[i];
            }
            return null;
        }
    }
}
