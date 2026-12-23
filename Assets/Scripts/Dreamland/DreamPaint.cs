using Game.Combat;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The paint on the player's hands: dipped in a pot, a hand carries its colour (a small blob shows it) until it fades. The
    /// paint slime takes it over. One on the island; it only follows the hands, nothing is put on them.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamPaint : MonoBehaviour
    {
        public static readonly int ColourId = Shader.PropertyToID("_BaseColor");
        public static readonly int GlowId = Shader.PropertyToID("_EmissionColor");

        public Mesh blobMesh;
        public Material paint;
        [Min(0.005f)] public float blobSize = 0.035f;
        [Tooltip("Where the blob sits on the hand (local to the controller).")]
        public Vector3 blobAt = new(0f, 0.02f, 0.06f);

        public static DreamPaint Current { get; private set; }

        private readonly Color[] colour = new Color[2];
        private readonly float[] until = new float[2];
        private readonly Fist[] on = new Fist[2];
        private readonly Renderer[] blobs = new Renderer[2];
        private static MaterialPropertyBlock block;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            Current = this;
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Paint On Hand");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = blobMesh;
                blobs[i] = go.AddComponent<MeshRenderer>();
                blobs[i].sharedMaterial = paint;
                blobs[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        /// <summary>One colour, over and over: rainbow things.</summary>
        public static Color Rainbow(float phase = 0f) => Color.HSVToRGB(Mathf.Repeat(Time.time * 0.22f + phase, 1f), 0.72f, 1f);

        public static void Tint(Renderer r, Color c, float glow = 0.25f)
        {
            if (r == null) return;
            block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(ColourId, c);
            block.SetColor(GlowId, c * glow);
            r.SetPropertyBlock(block);
        }

        /// <summary>Dips a hand. True if that's a new colour on it.</summary>
        public static bool Dip(Fist hand, Color c)
        {
            if (Current == null || hand == null) return false;
            return Current.Put(hand, c);
        }

        private bool Put(Fist hand, Color c)
        {
            int i = Slot(hand);
            if (i < 0) i = on[0] == null ? 0 : on[1] == null ? 1 : until[0] < until[1] ? 0 : 1;
            bool same = on[i] == hand && until[i] > Time.time && (Vector4)(colour[i] - c) == Vector4.zero;
            on[i] = hand;
            colour[i] = c;
            until[i] = Time.time + DreamSettings.Instance.handPaintSeconds;
            Tint(blobs[i], c);
            blobs[i].gameObject.SetActive(true);
            return !same;
        }

        private int Slot(Fist hand) => on[0] == hand ? 0 : on[1] == hand ? 1 : -1;

        /// <summary>The paint on that hand; false = clean.</summary>
        public static bool Of(Fist hand, out Color c)
        {
            c = Color.white;
            if (Current == null || hand == null) return false;
            int i = Current.Slot(hand);
            if (i < 0 || Current.until[i] <= Time.time) return false;
            c = Current.colour[i];
            return true;
        }

        private void LateUpdate()
        {
            for (int i = 0; i < 2; i++)
            {
                if (!blobs[i].gameObject.activeSelf) continue;
                float left = until[i] - Time.time;
                if (on[i] == null || left <= 0f)
                {
                    blobs[i].gameObject.SetActive(false);
                    on[i] = null;
                    continue;
                }
                var t = on[i].transform;
                blobs[i].transform.SetPositionAndRotation(t.TransformPoint(blobAt), t.rotation);
                blobs[i].transform.localScale = Vector3.one * (blobSize * Mathf.Clamp01(left / 3f));
            }
        }
    }
}
