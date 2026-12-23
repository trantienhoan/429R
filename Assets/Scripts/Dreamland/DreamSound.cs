using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The island's short sounds: a few 3D voices that take turns (the oldest gives way), so nothing is made while playing. The
    /// player's own volume isn't touched; Quiet is the island's quieter effects option.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamSound : MonoBehaviour
    {
        [Min(2)] public int voices = 14;
        [Min(0.1f)] public float nearDistance = 1.2f;
        [Min(1f)] public float farDistance = 26f;

        /// <summary>The quieter effects option, for this session.</summary>
        public static bool Quiet { get; set; }

        private static DreamSound current;
        private AudioSource[] all;
        private float[] startedAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            Quiet = false;
        }

        private void Awake()
        {
            current = this;
            all = new AudioSource[voices];
            startedAt = new float[voices];
            for (int i = 0; i < voices; i++)
            {
                var go = new GameObject("Voice");
                go.transform.SetParent(transform, false);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.spatialBlend = 1f;
                a.dopplerLevel = 0f;
                a.rolloffMode = AudioRolloffMode.Linear;
                a.minDistance = nearDistance;
                a.maxDistance = farDistance;
                all[i] = a;
                startedAt[i] = -100f;
            }
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }

        /// <summary>One of these at a point; null when there's nothing to play (or no island).</summary>
        public static AudioSource Play(AudioClip[] clips, Vector3 at, float volume, Vector2 pitch) =>
            clips == null || clips.Length == 0 ? null : Play(clips[Random.Range(0, clips.Length)], at, volume, Random.Range(pitch.x, pitch.y));

        public static AudioSource Play(AudioClip clip, Vector3 at, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || volume <= 0f) return null;
            var settings = DreamSettings.Instance;
            volume *= settings.effectsVolume * (Quiet ? settings.quietEffects : 1f);
            if (current == null)
            {
                // The entrance, on the rooftop.
                AudioSource.PlayClipAtPoint(clip, at, volume);
                return null;
            }
            int pick = 0;
            for (int i = 0; i < current.all.Length; i++)
            {
                if (!current.all[i].isPlaying) { pick = i; break; }
                if (current.startedAt[i] < current.startedAt[pick]) pick = i;
            }
            var voice = current.all[pick];
            current.startedAt[pick] = Time.unscaledTime;
            voice.Stop();
            voice.transform.position = at;
            voice.clip = clip;
            voice.volume = volume;
            voice.pitch = pitch;
            voice.Play();
            return voice;
        }
    }
}
