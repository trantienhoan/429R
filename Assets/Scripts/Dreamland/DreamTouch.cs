using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Dreamland
{
    /// <summary>
    /// Something a hand can touch: near it (either hand, open or closed), or pointed at and picked with the ray, so it's
    /// reachable seated and from a distance too. One touch until the hand has left again. It shines a little when a hand is near.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamTouch : MonoBehaviour
    {
        [Tooltip("A hand this near its middle touches it, in metres.")]
        [Min(0.02f)] public float reach = 0.16f;
        [Tooltip("Not touched again sooner than this, in seconds.")]
        [Min(0f)] public float rest = 0.6f;
        [Tooltip("Grows by this share while a hand is near (0 = no).")]
        [Range(0f, 0.5f)] public float nearGrow = 0.12f;
        public AudioClip[] sounds = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.6f;
        public Vector2 pitch = new(0.96f, 1.04f);

        public event Action<DreamTouch> Touched;
        public float LastTouched { get; private set; } = -100f;

        private XRBaseInteractable pointed;
        private bool inside = true;
        private Vector3 size;
        private float grown;

        private void Awake()
        {
            size = transform.localScale;
            if (TryGetComponent(out pointed)) pointed.selectEntered.AddListener(OnPicked);
        }

        private void OnDestroy()
        {
            if (pointed != null) pointed.selectEntered.RemoveListener(OnPicked);
        }

        // A hand already there when it appears doesn't count.
        private void OnEnable() => inside = true;

        private void OnPicked(SelectEnterEventArgs args) => Touch();

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            float nearest = DreamHands.Nearest(transform.position, out _);
            bool now = nearest <= reach;
            if (now && !inside) Touch();
            inside = now || (inside && nearest <= reach * 1.25f);
            float want = nearest < reach * 3f ? 1f : 0f;
            if (Mathf.Approximately(grown, want)) return;
            grown = Mathf.MoveTowards(grown, want, Time.deltaTime * 6f);
            transform.localScale = size * (1f + nearGrow * grown);
        }

        public void Touch()
        {
            if (!isActiveAndEnabled || Time.unscaledTime - LastTouched < rest) return;
            LastTouched = Time.unscaledTime;
            DreamSound.Play(sounds, transform.position, volume, pitch);
            Touched?.Invoke(this);
        }
    }
}
