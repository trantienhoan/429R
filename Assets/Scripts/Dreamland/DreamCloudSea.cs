using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>How high the clouds are round the island: a small grid the builder writes, so a bobber floats on what's drawn.</summary>
    public class DreamCloudSea : MonoBehaviour
    {
        [Tooltip("Half the grid's width, in metres, and its points a side (written by the builder).")]
        public float half = 40f;
        public int side = 41;
        [HideInInspector] public float[] heights = System.Array.Empty<float>();

        private static DreamCloudSea current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        private void Awake() => current = this;

        private void OnDestroy()
        {
            if (current == this) current = null;
        }

        /// <summary>The clouds' top over or under this point, in world metres.</summary>
        public static float Height(Vector3 at)
        {
            if (current == null || current.heights.Length < current.side * current.side) return at.y - 1f;
            int side = current.side;
            var p = current.transform.InverseTransformPoint(at);
            float s = (side - 1) / (current.half * 2f);
            float x = Mathf.Clamp((p.x + current.half) * s, 0f, side - 1.001f), z = Mathf.Clamp((p.z + current.half) * s, 0f, side - 1.001f);
            int i = (int)x, k = (int)z;
            var h = current.heights;
            float a = Mathf.Lerp(h[k * side + i], h[k * side + i + 1], x - i), b = Mathf.Lerp(h[(k + 1) * side + i], h[(k + 1) * side + i + 1], x - i);
            return current.transform.position.y + Mathf.Lerp(a, b, z - k);
        }
    }
}
