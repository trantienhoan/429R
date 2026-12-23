using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A small flame that lights fuses: a torch stick held in the campfire catches fire and burns a while, the lantern at the
    /// stand always burns. It never hurts anybody.
    /// </summary>
    public class DreamFlame : MonoBehaviour
    {
        public static readonly List<DreamFlame> All = new();

        [Tooltip("Where the flame is.")]
        public Transform point;
        [Tooltip("Shown while it burns.")]
        public GameObject flame;
        [Tooltip("Always lit (the lantern). Off: lit at the campfire.")]
        public bool always;
        [Tooltip("Seconds in the fire until it catches...")]
        [Min(0f)] public float catchSeconds = 0.7f;
        [Tooltip("...and seconds it burns.")]
        [Min(1f)] public float burnSeconds = 60f;
        public AudioClip[] catchSounds = System.Array.Empty<AudioClip>();

        public bool Lit { get; private set; }
        public Vector3 At => point != null ? point.position : transform.position;

        private float heat, until;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void OnEnable()
        {
            All.Add(this);
            Set(always);
        }

        private void OnDisable() => All.Remove(this);

        private void Set(bool on)
        {
            Lit = on;
            heat = 0f;
            if (flame != null) flame.SetActive(on);
        }

        private void Update()
        {
            if (Lit && flame != null)
            {
                float s = 1f + 0.16f * Mathf.Sin(Time.time * 17f + GetInstanceID()) * Mathf.Sin(Time.time * 7.3f);
                flame.transform.localScale = new Vector3(1f, s, 1f);
                flame.transform.rotation = Quaternion.identity;
            }
            if (always) return;
            var fire = DreamFire.Current;
            float hot = fire != null ? fire.Heat(At) : 0f;
            if (hot > 0.3f)
            {
                heat += Time.deltaTime;
                until = Time.time + burnSeconds;
                if (Lit || heat < catchSeconds) return;
                Set(true);
                DreamSound.Play(catchSounds, At, 0.4f, new Vector2(0.95f, 1.1f));
                return;
            }
            heat = 0f;
            if (Lit && Time.time > until) Set(false);
        }

        /// <summary>A flame within Reach of this point?</summary>
        public static bool Near(Vector3 at, float reach)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].Lit && (All[i].At - at).sqrMagnitude <= reach * reach) return true;
            return false;
        }
    }
}
