using System.Linq;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The Christmas snowball grows with the seed tree (plan/art/Pumpkin-Tree/Snow-Fruit/Growth-Fix.md, 2026-12-26): it used
    /// to come out of the soil at nearly its full size, long before the branches. Now it's a small seed in the soil that the
    /// folded branches lift and that fills out as they wrap round it, at its full size just before the shell shakes.
    /// - Only what is drawn grows: a copy of the shell's picture, as its child, while the shell itself (Stone_Pumpkin) isn't
    ///   drawn. The shell's own movement, its Wait and Break FSM, its drop and its place stay as they were.
    /// - Its ball collider keeps to the ball that's drawn, so no hand or throw meets an invisible wall, and has its own
    ///   size and place back when the ball is full.
    /// - The size follows the growth clip, not a clock; if the clip were slowed, the ball would still be full before the shake.
    /// - Since 2026-12-28 (plan/game/429-Last-Garden-Direction.md) it stays a tiny bud until the branches open and blooms
    ///   last, in their middle; the shell waits those few seconds longer before it shakes. The Last Garden's switch for the
    ///   bud; off, or without its settings, it's as before.
    /// On Snow_Core, which is only there at Christmas (Christmas Setup > 44 Snow Fruit Tree puts it on). Halloween's stone
    /// pumpkin is unchanged.
    /// </summary>
    [DisallowMultipleComponent]
    public class ShellGrows : MonoBehaviour
    {
        [Tooltip("The shell that cracks (Stone_Pumpkin).")]
        [SerializeField] private MeshRenderer shell;
        [Tooltip("The tree's animator: its growth clip sets the size.")]
        [SerializeField] private Animator tree;
        [Tooltip("The ball's size by the growth clip's frame (30 a second in the game): the seed in the soil 0.2, the " +
                 "branches break through 0.4, the fork holds it 0.7, full just before the shake.")]
        [SerializeField] private AnimationCurve size = Smooth((70f, 0.2f), (158f, 0.4f), (246f, 0.7f), (312f, 1f));
        [Tooltip("The same with The Last Garden's bud: a tiny bud on the folded branches, and the middle blooms as they open.")]
        [SerializeField] private AnimationCurve lateSize = Smooth((70f, 0.12f), (158f, 0.17f), (322f, 0.22f), (402f, 1f));
        [Tooltip("With that bud the shell waits this many seconds longer before it shakes.")]
        [Min(0f)] [SerializeField] private float later = 3f;
        [Tooltip("The seed comes up out of the soil between these frames.")]
        [SerializeField] private Vector2 emerges = new(66f, 96f);
        [Tooltip("While it sits in the soil, this share of it is in the ground.")]
        [Range(0f, 0.9f)] [SerializeField] private float sunk = 0.3f;
        [Tooltip("The soil's height over the tree's own place, in metres.")]
        [SerializeField] private float soil;
        [Tooltip("The folded branches stand this far up inside the full ball, in metres of the grown tree: a smaller one rides " +
                 "that much higher.")]
        [Min(0f)] [SerializeField] private float cup = 0.4f;
        [Tooltip("Seconds until the shell shakes (its Wait and Break FSM's, in real time; the menu reads it).")]
        [Min(1f)] [SerializeField] private float shakesAfter = 11f;

        private const float ReadyBefore = 0.5f; // full at least this long before the shake
        private const string WaitState = "Wait";

        private MeshFilter shellShape, shape;
        private MeshRenderer drawn;
        private SphereCollider ball;
        private PlayMakerFSM breaks;
        private Vector3 ballCenter;
        private float ballRadius, fullFrame, waited, lastReal, clipFrames, solidSize;
        private bool growing, drawingWasOff, late, askedLater;
        private Vector3 drawnAt;
        private float drawnRadius;
        private bool drawnNow;

        /// <summary>The ball's size now, as a share of its full one (1 = done; for tests).</summary>
        public float Share { get; private set; } = 1f;

        /// <summary>The soil's height, in the world.</summary>
        public float Ground => (tree != null ? tree.transform.position.y : 0f) + soil;

        /// <summary>The growing ball exactly as it's drawn this frame, in the world (what's solid follows it in small steps).
        /// False when nothing grows: before it, after it, or switched off.</summary>
        public bool TryGetVisualSphere(out Vector3 center, out float radius)
        {
            center = drawnAt;
            radius = drawnRadius;
            return drawnNow;
        }

        /// <summary>Set up by the menu.</summary>
        public void SetUp(MeshRenderer theShell, Animator theTree, float shakeSeconds)
        {
            shell = theShell;
            tree = theTree;
            if (shakeSeconds > 1f) shakesAfter = shakeSeconds;
        }

        private static AnimationCurve Smooth(params (float frame, float share)[] points)
        {
            // Eased at both ends, never back down between them.
            var keys = points.Select(p => new Keyframe(p.frame, p.share)).ToArray();
            for (int i = 1; i < keys.Length - 1; i++)
            {
                float before = (keys[i].value - keys[i - 1].value) / (keys[i].time - keys[i - 1].time);
                float after = (keys[i + 1].value - keys[i].value) / (keys[i + 1].time - keys[i].time);
                float slope = Mathf.Min((keys[i + 1].value - keys[i - 1].value) / (keys[i + 1].time - keys[i - 1].time), 3f * Mathf.Min(before, after));
                keys[i].inTangent = keys[i].outTangent = slope;
            }
            return new AnimationCurve(keys);
        }

        private void OnEnable()
        {
            if (shell == null || tree == null || !shell.TryGetComponent(out shellShape) || !shell.TryGetComponent(out ball)) return;
            breaks = shell.GetComponent<PlayMakerFSM>();
            ballCenter = ball.center;
            ballRadius = ball.radius;
            late = Game.Adventure.GardenSettings.BudOn;
            askedLater = false;
            fullFrame = Curve[Curve.length - 1].time;
            waited = 0f;
            lastReal = HutongGames.PlayMaker.FsmTime.RealtimeSinceStartup;
            clipFrames = 0f;
            solidSize = -1f;

            var go = new GameObject("Growing Ball") { layer = shell.gameObject.layer };
            go.transform.SetParent(shell.transform, false);
            shape = go.AddComponent<MeshFilter>();
            drawn = go.AddComponent<MeshRenderer>();
            drawn.shadowCastingMode = shell.shadowCastingMode;
            drawn.receiveShadows = shell.receiveShadows;
            drawn.lightProbeUsage = shell.lightProbeUsage;
            drawn.reflectionProbeUsage = shell.reflectionProbeUsage;
            drawn.renderingLayerMask = shell.renderingLayerMask;
            drawingWasOff = shell.forceRenderingOff;
            growing = true;
            Follow();
        }

        private void OnDisable() => Finish();

        private void LateUpdate()
        {
            if (growing) Follow();
        }

        private void Follow()
        {
            if (shell == null || ball == null || drawn == null || Shaking())
            {
                Finish();
                return;
            }
            if (late && !askedLater) WaitLonger();
            float frame = Frame();
            if (frame >= fullFrame)
            {
                Finish();
                return;
            }
            // The theme's mesh and paint, whenever they come; seen only when the shell would be.
            if (shape.sharedMesh != shellShape.sharedMesh) shape.sharedMesh = shellShape.sharedMesh;
            if (drawn.sharedMaterial != shell.sharedMaterial) drawn.sharedMaterials = shell.sharedMaterials;
            drawn.enabled = shell.enabled;
            shell.forceRenderingOff = true;

            Share = Mathf.Clamp(Curve.Evaluate(frame), 0.01f, 1f);
            var from = shell.transform;
            float radius = ballRadius * Mathf.Abs(from.lossyScale.x);
            var center = from.TransformPoint(ballCenter);
            // Its foot: on the folded branches, but never deeper in the soil than a seed sits (it comes up out of it first).
            float foot = center.y - radius + cup * tree.transform.lossyScale.y * (1f - Share);
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(emerges.x, emerges.y, frame));
            float ground = tree.transform.position.y + soil;
            foot = Mathf.Max(foot, ground - 2f * radius * Share * (1f - up * (1f - sunk)));
            var place = new Vector3(center.x, foot + radius * Share, center.z);

            var to = drawn.transform;
            to.localScale = Vector3.one * Share;
            to.position = place - from.TransformVector(ballCenter * Share);
            KeepTo(from, place);
            drawnAt = place;
            drawnRadius = radius * Share;
            drawnNow = true;
        }

        private AnimationCurve Curve => late ? lateSize : size;

        // The shell's own wait gets the bud's seconds on top (this tree's only, once).
        private void WaitLonger()
        {
            if (breaks == null || breaks.ActiveStateName != WaitState) return;
            askedLater = true;
            foreach (var action in breaks.Fsm.GetState(WaitState).Actions)
                if (action is HutongGames.PlayMaker.Actions.Wait wait) { wait.time = new HutongGames.PlayMaker.FsmFloat(wait.time.Value + later); return; }
        }

        // The growth clip's frame; ahead of it only if the shake would come first (the clip slowed: the shell's FSM waits in
        // real time, which stands still while the game is paused; so does this clock, or a pause would fill the ball early).
        private float Frame()
        {
            if (clipFrames <= 0f)
            {
                var playing = tree.GetCurrentAnimatorClipInfo(0);
                if (playing.Length > 0 && playing[0].clip != null) clipFrames = playing[0].clip.length * playing[0].clip.frameRate;
            }
            float byClip = clipFrames > 0f ? tree.GetCurrentAnimatorStateInfo(0).normalizedTime * clipFrames : 0f;
            float real = HutongGames.PlayMaker.FsmTime.RealtimeSinceStartup;
            if (Time.timeScale != 0f) waited += real - lastReal;
            lastReal = real;
            float byShake = waited / Mathf.Max(1f, shakesAfter + (late ? later : 0f) - ReadyBefore) * fullFrame;
            return Mathf.Max(byClip, byShake);
        }

        private bool Shaking()
        {
            if (breaks == null) return false;
            var now = breaks.ActiveStateName;
            return !string.IsNullOrEmpty(now) && now != WaitState;
        }

        // What's solid keeps to what's drawn (in small steps).
        private void KeepTo(Transform from, Vector3 place)
        {
            // (Measured where the solid ball is now: its bone may have carried it on while the drawn one still sat in the soil.)
            if (Mathf.Abs(Share - solidSize) < 0.02f && (place - from.TransformPoint(ball.center)).sqrMagnitude < 0.0004f) return;
            solidSize = Share;
            ball.radius = ballRadius * Share;
            ball.center = from.InverseTransformPoint(place);
        }

        private void Finish()
        {
            drawnNow = false;
            if (!growing) return;
            growing = false;
            Share = 1f;
            if (ball != null)
            {
                ball.radius = ballRadius;
                ball.center = ballCenter;
            }
            if (shell != null) shell.forceRenderingOff = drawingWasOff;
            if (drawn != null)
            {
                drawn.enabled = false;
                Destroy(drawn.gameObject);
            }
            drawn = null;
            shape = null;
        }
    }
}
