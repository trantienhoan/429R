using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// What the hands show about what they're doing (docs/429-Hands-and-Tips.md, 2026-12-24): only looks, each with its
    /// own tick. A tick off = as it was before. The game reads the one at Assets/Resources/Hands Feedback.asset (Tools >
    /// 429 Game > Player > Hands Feedback makes it); without it, nothing new shows.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Combat/Hands Feedback", fileName = "Hands Feedback")]
    public class HandsFeedbackSettings : ScriptableObject
    {
        public const string ResourcePath = "Hands Feedback";

        [Header("Hot Hands: a gold seam round the glove when one more hit makes them red")]
        public bool goldSeam = true;
        [ColorUsage(true, true)] public Color seamColour = new(1.2f, 0.68f, 0.065f, 1f);
        [Tooltip("How thick the seam is, in metres.")]
        [Min(0.001f)] public float seamThickness = 0.006f;
        [Tooltip("The seam's middle and half its width and height, in the glove's own metres (its Z is the punch, " +
                 "+Y the thumb).")]
        public Vector3 gloveSeamAt = new(0f, -0.025f, -0.083f);
        public Vector2 gloveSeamHalf = new(0.05f, 0.057f);

        [Header("Guard shield: a thin rim closes while the fists are held up")]
        public bool guardRim = true;
        public Color rimColour = new(1f, 0.82f, 0.36f, 0.75f);
        [Tooltip("The rim: metres across, metres in front of the eyes, and how thick. The view straight ahead stays clear.")]
        [Min(0.1f)] public float rimSize = 0.6f;
        [Min(0.2f)] public float rimDistance = 0.5f;
        [Min(0.001f)] public float rimThickness = 0.006f;
        [Tooltip("Seconds the fists are up before it starts, so a punch past the face shows nothing.")]
        [Min(0f)] public float rimAfter = 0.12f;
        [Tooltip("Seconds the closed rim takes to fade once the shield is up.")]
        [Min(0.05f)] public float rimFade = 0.3f;

        [Header("Guard shield: one crack at the rim below half")]
        public bool guardCrack = true;
        public Color crackColour = new(0.85f, 0.97f, 1f, 0.95f);
        [Tooltip("Seconds it shows after a hit (it also shows while both fists are up).")]
        [Min(0.2f)] public float crackSeconds = 1.2f;
        [Tooltip("How far in from the rim it runs, as a share of the rim's radius.")]
        [Range(0.1f, 0.5f)] public float crackLength = 0.34f;

        [Header("Level up: two clover marks on the notice, one filled by each bump")]
        public bool levelUpMarks = true;

        [Header("Drawing in the air")]
        [Tooltip("A white glint runs along a line that can be punched.")]
        public bool drawingGlint = true;
        [Tooltip("The line goes out from its tail in its last 0.6 s (off: all of it fades at once). A stroke too short fades too.")]
        public bool drawingTail = true;
        [Tooltip("A few sparkles at the fingertip each time the line is worth one more damage.")]
        public bool tierSparkle = true;

        [Header("Losing a controller, a menu or the face board in the middle of a gesture")]
        [Tooltip("The gesture stops (no pointing, no beam, no guard, no bump) and must be made afresh.")]
        public bool freshGesture = true;

        [Header("Looks")]
        [Tooltip("A white line material that takes the line's colour.")]
        public Material line;

        private static HandsFeedbackSettings instance;
        private static bool looked;

        /// <summary>The settings in Resources, or null (then nothing new shows).</summary>
        public static HandsFeedbackSettings I
        {
            get
            {
                if (instance == null && !looked)
                {
                    looked = true;
                    instance = Resources.Load<HandsFeedbackSettings>(ResourcePath);
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
        }

        /// <summary>A thin glowing line for these looks, off until it's drawn. Local points, no shadows, faces the eyes.</summary>
        public LineRenderer MakeLine(string name, Transform parent, float width, bool loop = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (parent != null) go.layer = parent.gameObject.layer;
            var made = go.AddComponent<LineRenderer>();
            made.useWorldSpace = false;
            made.loop = loop;
            made.widthMultiplier = width;
            made.numCornerVertices = 2;
            made.numCapVertices = 2;
            made.alignment = LineAlignment.View;
            made.textureMode = LineTextureMode.Stretch;
            made.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            made.receiveShadows = false;
            made.sharedMaterial = line != null ? line : FairyHandsSettings.Instance.LineMaterial;
            made.enabled = false;
            return made;
        }
    }
}
