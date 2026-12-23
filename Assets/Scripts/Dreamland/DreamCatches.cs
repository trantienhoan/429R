using System;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>What can hang on the rod, and how often. The builder only adds what's missing: the weights stay the user's.</summary>
    public class DreamCatches : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string name;
            public GameObject prefab;
            [Tooltip("Its share of all the weights together.")]
            [Min(0f)] public float weight = 10f;
        }

        public Entry[] entries = Array.Empty<Entry>();

        /// <summary>The next catch is this one (tests, and Tools > 429 Game > Dreamland > Force Catch). -1 = by the weights.</summary>
        public static int Force { get; set; } = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Force = -1;

        /// <summary>By the weights; Roll is 0-1.</summary>
        public Entry Pick(float roll)
        {
            float all = 0f;
            for (int i = 0; i < entries.Length; i++) if (entries[i].prefab != null) all += Mathf.Max(0f, entries[i].weight);
            float at = Mathf.Clamp01(roll) * all;
            Entry last = null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].prefab == null || entries[i].weight <= 0f) continue;
                last = entries[i];
                at -= entries[i].weight;
                if (at <= 0f) break;
            }
            return last;
        }

        public Entry Next()
        {
            int f = Force;
            Force = -1;
            return f >= 0 && f < entries.Length && entries[f].prefab != null ? entries[f] : Pick(UnityEngine.Random.value);
        }
    }
}
