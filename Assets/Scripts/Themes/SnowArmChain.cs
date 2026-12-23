using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// The Christmas snowman boss's arms (user, 2026-12-09: "every time he punches or shoots his fist out, there are more
    /// snowballs at the join between the fist and the shoulder, to make it look like he's creating more snowballs on his
    /// arm to make his arm shoot out longer"). The snowman's fist is its own ball on the Hand bone, and a punch throws it
    /// up to 2.2 m from the elbow ball with nothing between them. Here, while an arm is stretched past its normal reach,
    /// a chain of snowballs grows out of the elbow ball and fills the gap to the fist: the newest one swells out of the
    /// elbow, the older ones slide towards the fist, small at the elbow and bigger near the fist. When the fist comes home
    /// they shrink back into the elbow. Each new ball comes with a puff of snow where it swells out (pooled,
    /// Snow_Arm_Puff).
    /// While he claps (user: "add more snowball when the snowball man clapping"; the Fill States) both gaps of each arm,
    /// shoulder to elbow and elbow to fist, fill up with snowballs too, blending in and out. The spin ("cyclone") fills
    /// both gaps the same way, with its own bigger balls packed tighter (user: "add few more snowball chain there"), and so
    /// does the jump slam ("jump_slam", user: "make the jump slam snowballs bigger too").
    /// Looks only (no colliders). The balls wear the body's first material and copy its hit blink. Off on Halloween; the
    /// Christmas theme row switches it on. Set up (bones, ball places and sizes, the ball mesh, the puff) by
    /// Tools > 429 Game > Theme > Christmas Setup > 15 Snowman Arm Snowballs; it sits on the boss's Animator object.
    /// The Boxing Snowman (the Pumpkin Man on Christmas, user 2026-12-09: "Give it a chain snowball arms like the
    /// Snowman_Boss has") wears one too (Christmas Setup > 18 Boxing Snowman Arms): no Animator and no elbow, so its
    /// shoulder snowball is the 'elbow' ball, its glove's cuff the fist, and Always Fill keeps the arm filled; a punch
    /// stretches it with more balls. A gap whose two ends are hidden, or on Rigidbodies of their own (its knockdown flings
    /// its parts apart), shows no balls.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after PumpkinBossBrain's LateUpdate arm aim, so the chain follows the aimed fist
    public class SnowArmChain : MonoBehaviour
    {
        [System.Serializable]
        public class Ball
        {
            public Transform bone;
            [Tooltip("The ball's centre, in the bone's own space.")]
            public Vector3 centre;
            [Tooltip("Its radius, in the bone's own units.")]
            public float radius;

            [Tooltip("Optional (the Boxing Snowman's glove): the way out of this part's hole, in the bone's own space " +
                     "(its wrist: -Z). A chain coming to this ball then ends at its Centre, lined up with the hole, bending " +
                     "on its way like a forearm (Wrist Bend).")]
            public Vector3 hole;

            public bool Ok => bone != null && radius > 0f;
            public bool HasHole => hole.sqrMagnitude > 1e-6f;
            public Vector3 World => bone.TransformPoint(centre);
            public float WorldRadius => radius * Mathf.Abs(bone.lossyScale.x);
        }

        [System.Serializable]
        public class Arm
        {
            [Tooltip("The shoulder ball (UpperArm bone): the clap fills from it to the elbow.")]
            public Ball shoulder = new();
            [Tooltip("The elbow ball (LowerArm bone): the chain grows out of it.")]
            public Ball elbow = new();
            [Tooltip("The fist ball (Hand bone).")]
            public Ball fist = new();
        }

        public Arm left = new(), right = new();

        [Tooltip("The snowball: a copy of the snowman's elbow ball, centred (Snowman_Arm_Ball).")]
        public Mesh ballMesh;
        [Tooltip("The ball mesh's radius in its own units.")]
        public float ballMeshRadius = 0.12f;
        [Tooltip("The snowman's body: the balls wear its first material, its shadows, layer and hit blink.")]
        public Renderer body;

        [Header("Look")]
        [Tooltip("A gap between two balls (shoulder-elbow or elbow-fist) up to this (in this object's own units: m at its " +
                 "scale 1) grows nothing; at twice this the chain fills the whole gap. Walking and the clap reach about 0.2 m, " +
                 "the spin 0.4-0.6 m, a punch 1.4-1.6 m. 0.02 (user, 2026-12-09: \"some of it still not fill the chain of " +
                 "snowball arms\"): every move's arms are filled (was 0.22: only punches).")]
        public float startGap = 0.02f;
        [Tooltip("New balls puff snow only when their gap is wider than this (same units), or in the clap, spin and slam: " +
                 "the idle sway grows and shrinks the small chains all the time.")]
        public float puffFromGap = 0.22f;
        [Tooltip("Ball size at the shoulder end (the clap's shoulder-to-elbow fill), x the shoulder ball.")]
        public float shoulderSize = 1f;
        [Tooltip("Ball size at the elbow end, x the elbow ball.")]
        public float elbowSize = 1.3f;
        [Tooltip("Ball size at the fist end, x the fist ball.")]
        public float fistSize = 0.75f;
        [Tooltip("The punch chain's ball size, x the sizes above (user, 2026-12-09: \"make the punch snowballs a bit " +
                 "bigger too\"); bigger balls: the gap holds fewer of them. The clap uses its own Fill Size.")]
        public float punchSize = 1.25f;
        [Tooltip("Ball spacing, x a ball's width (under 1: they overlap into one lumpy snow arm).")]
        public float spacing = 0.75f;
        [Tooltip("At most this many balls in one gap.")]
        public int maxBalls = 12;
        [Tooltip("Off: a gap too long for Max Balls spreads them apart. On: they stretch along the arm to stay joined, like " +
                 "rubber (the Snowman Bridge's stretch punch, user 2026-12-10: the fist stays on the arm, which stretches out).")]
        public bool stretchBalls;

        /// <summary>
        /// A rubber wobble along one arm, shoulder to fist (Snowman Arms sets it every frame for the Snowman Bridge's
        /// stretch punch, user 2026-12-10: "make the stretched arm wobble more like rubber"; zero = none, as for everyone
        /// else). A wave runs from the shoulder to the fist, pinned at both ends, swinging up-down and side-side a little
        /// out of step (a twist); a long arm sags and thins.
        /// </summary>
        public struct Wave
        {
            public float amount; // metres across the arm, at its middle
            public float phase;  // radians: the wave runs along the arm as this grows
            public float count;  // waves along the arm
            public float sag;    // metres down at the middle
            public float thick;  // ball size x this (0 = 1)
            public bool On => amount > 0.0001f || sag > 0.0001f || (thick > 0f && thick < 0.999f);
        }

        [System.NonSerialized] public Wave leftWave, rightWave;

        /// <summary>Where the wave puts the arm's point at U (0 = shoulder, 1 = fist), off the straight arm (Way).</summary>
        public static Vector3 WaveOffset(in Wave w, Vector3 way, float u)
        {
            u = Mathf.Clamp01(u);
            float pinned = Mathf.Sin(Mathf.PI * u);
            var side = Vector3.Cross(Vector3.up, way);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
            side.Normalize();
            var up = Vector3.Cross(way, side);
            float a = w.phase - 2f * Mathf.PI * w.count * u;
            return pinned * (up * (w.amount * Mathf.Sin(a) - w.sag) + side * (w.amount * 0.6f * Mathf.Sin(a + 1.9f)));
        }

        [Header("Clap")]
        [Tooltip("Animator states (base layer) in which both gaps of each arm fill up with snowballs, however small.")]
        public string[] fillStates = { "clap" };
        [Tooltip("Always filled, as in the Fill States (the Boxing Snowman: no Animator; its arms are these balls).")]
        public bool alwaysFill;
        [Tooltip("Their ball spacing (smaller = more balls).")]
        public float fillSpacing = 0.6f;
        [Tooltip("Their ball size, x the punch chain's (user, 2026-12-09: \"make the clap snowballs a bit bigger\").")]
        public float fillSize = 1.3f;
        [Tooltip("Seconds to grow the fill in (and to shrink it away after).")]
        public float fillBlend = 0.15f;
        [Tooltip("The clap fill's puffs: one per gap, this share of the punch puff's size (all four gaps puff at once; 0.625 x 1.2 = 0.75, as before the punch puff shrank).")]
        public float fillPuffSize = 0.625f;

        [Header("Spin")]
        [Tooltip("Animator states (base layer) in which the arm chain's balls take the Spin Size instead of Punch Size.")]
        public string[] spinStates = { "cyclone" };
        [Tooltip("The spin's ball size, x the elbow/fist sizes (user, 2026-12-09: \"make the spin snowballs a bit bigger " +
                 "too\"); blends in and out over Fill Blend.")]
        public float spinSize = 1.5f;
        [Tooltip("In the spin both gaps of each arm fill up (shoulder to elbow too), the balls this far apart, x a ball's " +
                 "width (user, 2026-12-09, on a spin picture: \"add few more snowball chain there\").")]
        public float spinSpacing = 0.4f;
        [Tooltip("In the spin the fist swells to about 4x the elbow; the chain's balls grow towards it at most this much, " +
                 "x the elbow-end ball (more, smaller balls instead of one huge one).")]
        public float spinRamp = 1.3f;

        [Header("Jump slam")]
        [Tooltip("Animator states (base layer) in which both gaps of each arm fill up with the Slam Size balls. \"attack\" " +
                 "too: the real jump (Slide On Pumpkin) and the two-arm slam play it, not jump_slam (only the opening does).")]
        public string[] slamStates = { "jump_slam", "attack" };
        [Tooltip("The jump slam's ball size, x the elbow/fist sizes (user, 2026-12-09: \"make the jump slam snowballs " +
                 "bigger too\"). The slam stretches the arm only a little, so it fills both gaps: at least one full ball " +
                 "each, never a half-grown one.")]
        public float slamSize = 1.5f;
        [Tooltip("Its ball spacing, x a ball's width (smaller = more balls).")]
        public float slamSpacing = 0.6f;
        [Tooltip("The fist swells in the slam too (about 3x the elbow); the balls grow towards it at most this much.")]
        public float slamRamp = 1.3f;

        [Header("Wrist")]
        [Tooltip("For a fist with a Hole (user, 2026-12-09: \"make the chain of snowballs go into the wrist hole\"): how far " +
                 "out of the hole the chain lines up with it, x the elbow-to-fist distance (the bend's pull; 0 = straight at it).")]
        public float wristBend = 0.5f;

        [Header("Snow puff")]
        [Tooltip("A puff of snow where a new ball swells out (user, 2026-12-09: \"add a snow puff when the balls " +
                 "appear\"). Snow_Arm_Puff; none = no puffs.")]
        public GameObject puff;
        [Tooltip("The puff's size, x the radius of the balls at the end they swell out of (several new balls in one " +
                 "puff: up to 1.7 times that).")]
        public float puffSize = 1.2f;
        [Tooltip("At least this long (s) between two puffs in one gap (a punch grows 5 balls in about 0.1 s).")]
        public float puffGap = 0.04f;
        private const float PuffRadius = 0.2f;  // Snow_Arm_Puff's cloud at scale 1 (m)
        private const float PuffSeconds = 1.2f; // its copy is handed out again after this
        private const float MaxBurst = 1.7f;

        // Gaps: 0 = left elbow-fist, 1 = right elbow-fist, 2 = left shoulder-elbow, 3 = right shoulder-elbow.
        private const int Gaps = 4;
        private Transform[][] balls;
        private MeshRenderer[][] rends;
        private readonly System.Collections.Generic.HashSet<Renderer> made = new();

        /// <summary>One of the balls it makes for a stretched arm.</summary>
        public bool IsBall(Renderer look) => made.Contains(look);

        private MaterialPropertyBlock blink;
        private readonly int[] lastShown = new int[Gaps];
        private readonly float[] nextPuff = new float[Gaps];
        private readonly int[] puffOwed = new int[Gaps]; // new balls not puffed yet (they came within Puff Gap)
        private Animator animator;
        private int[] fillHashes, spinHashes, slamHashes;
        private float fill; // 0..1: how far the clap fill has grown
        private float spin; // 0..1: how far the spin size has blended in
        private float slam; // 0..1: how far the jump slam fill has grown

        private void OnEnable()
        {
            if (ballMesh == null || body == null || !left.elbow.Ok || !left.fist.Ok || !right.elbow.Ok || !right.fist.Ok)
            {
                enabled = false;
                return;
            }
            if (balls == null)
            {
                balls = new Transform[Gaps][];
                rends = new MeshRenderer[Gaps][];
                for (int g = 0; g < Gaps; g++)
                {
                    balls[g] = new Transform[maxBalls];
                    rends[g] = new MeshRenderer[maxBalls];
                }
            }
            animator = GetComponent<Animator>();
            fillHashes = new int[fillStates?.Length ?? 0];
            for (int i = 0; i < fillHashes.Length; i++) fillHashes[i] = Animator.StringToHash(fillStates[i]);
            spinHashes = new int[spinStates?.Length ?? 0];
            for (int i = 0; i < spinHashes.Length; i++) spinHashes[i] = Animator.StringToHash(spinStates[i]);
            slamHashes = new int[slamStates?.Length ?? 0];
            for (int i = 0; i < slamHashes.Length; i++) slamHashes[i] = Animator.StringToHash(slamStates[i]);
            if (puff != null) EffectPool.Warm(puff, 4);
        }

        private void OnDisable()
        {
            fill = 0f;
            spin = 0f;
            slam = 0f;
            for (int g = 0; g < Gaps; g++) { lastShown[g] = 0; puffOwed[g] = 0; }
            if (rends == null) return;
            foreach (var gap in rends)
                foreach (var r in gap)
                    if (r != null) r.enabled = false;
        }

        private void LateUpdate()
        {
            float blendStep = Time.deltaTime / Mathf.Max(0.01f, fillBlend);
            fill = Mathf.MoveTowards(fill, alwaysFill || InState(fillHashes) ? 1f : 0f, blendStep);
            spin = Mathf.MoveTowards(spin, InState(spinHashes) ? 1f : 0f, blendStep);
            slam = Mathf.MoveTowards(slam, InState(slamHashes) ? 1f : 0f, blendStep);
            Place(0, left.elbow, left.fist, elbowSize, fistSize, false);
            Place(1, right.elbow, right.fist, elbowSize, fistSize, false);
            if (left.shoulder.Ok) Place(2, left.shoulder, left.elbow, shoulderSize, elbowSize, true);
            if (right.shoulder.Ok) Place(3, right.shoulder, right.elbow, shoulderSize, elbowSize, true);
        }

        /// <summary>True while the Animator plays (or blends into) one of these states.</summary>
        private bool InState(int[] hashes)
        {
            if (animator == null || hashes == null || hashes.Length == 0 || !animator.isActiveAndEnabled) return false;
            var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            foreach (int h in hashes)
                if (state.shortNameHash == h) return true;
            return false;
        }

        /// <summary>
        /// The balls of one gap, from ball A (the body end) to ball B. A stretch past Start Gap grows them (both gaps, the
        /// shoulder-to-elbow one with the shoulder-to-elbow sizes); the clap fill fills the whole gap, at least one ball,
        /// however small it is.
        /// </summary>
        private void Place(int g, Ball from, Ball to, float sizeA, float sizeB, bool upper)
        {
            if (!Joined(from, to))
            {
                Hide(g);
                return;
            }
            var a = from.World;
            var b = to.World;
            float rA = from.WorldRadius, rB = to.WorldRadius;
            var d = b - a;
            float dist = d.magnitude;
            float gap = dist - rA - rB;
            // Into a hole (the Boxing Snowman's wrist): a bend from A's surface that lines up with the hole's way out and
            // ends at its centre; the gap is the length along the bend.
            bool bent = to.HasHole && wristBend > 0f && dist > 0.0001f;
            var startDir = d / Mathf.Max(dist, 0.0001f);
            if (bent)
            {
                var ctrl = b + to.bone.TransformDirection(to.hole).normalized * (dist * wristBend);
                var toCtrl = ctrl - a;
                if (toCtrl.sqrMagnitude > 1e-8f) startDir = toCtrl.normalized;
                gap = Arc(a + startDir * rA, ctrl, b);
            }
            float ra = Mathf.Max(0.005f, rA * sizeA), rb = Mathf.Max(0.005f, rB * sizeB);
            // The spin and the slam swell the fist: cap how much the balls grow towards it.
            if (spin > 0f) rb = Mathf.Lerp(rb, Mathf.Min(rb, ra * Mathf.Max(1f, spinRamp)), spin);
            if (slam > 0f) rb = Mathf.Lerp(rb, Mathf.Min(rb, ra * Mathf.Max(1f, slamRamp)), slam);
            // Balls grow from A's end (ra) to B's (rb), each one's gap to the next its own width x spacing: along the gap,
            // ball sizes go up as q^u (u 0..1, q = rb/ra), and the gap holds ln(q)/(rb-ra) widths per metre.
            float q = rb / ra;
            float perMetre = Mathf.Abs(q - 1f) < 0.001f ? 1f / ra : Mathf.Log(q) / (rb - ra);
            float widths = Mathf.Max(0f, gap) * perMetre / 2f;
            float scale = Mathf.Abs(transform.lossyScale.x);
            float k = 0f, big = 1f; // big: the balls' size x ra..rb (bigger balls: the gap holds fewer of them)
            {
                // Both gaps (2026-12-09: the shoulder-to-elbow one stood open, about 0.24 m, in every clip but the clap,
                // spin and slam). Upper = the shoulder-to-elbow gap: its sizes come in as Size A/B already.
                float start = startGap * scale;
                float grow = Mathf.Clamp01((gap - start) / Mathf.Max(0.01f, start)); // nothing at startGap, the full chain at 2x it
                big = Mathf.Max(0.1f, Mathf.Lerp(Mathf.Lerp(punchSize, spinSize, spin), slamSize, slam));
                k = widths / big / Mathf.Max(0.1f, Mathf.Lerp(Mathf.Lerp(spacing, spinSpacing, spin), slamSpacing, slam)) * grow;
            }
            bool byFill = false;
            float puffBase = ra; // the puffs keep their size, whatever the balls are
            // The clap, the spin and the jump slam fill both gaps, however small, each with its own ball size and spacing
            // (the one most blended in wins).
            float fillWeight = Mathf.Max(fill, Mathf.Max(spin, slam));
            if (fillWeight > 0f && gap > 0.03f * scale)
            {
                float fillBig = fillSize, fillGap = fillSpacing;
                if (fillWeight == spin && spin > fill) { fillBig = spinSize; fillGap = spinSpacing; }
                if (fillWeight == slam && slam > fill && slam > spin) { fillBig = slamSize; fillGap = slamSpacing; }
                fillBig = Mathf.Max(0.1f, fillBig);
                float kFill = fillWeight * Mathf.Max(1f, widths / fillBig / Mathf.Max(0.1f, fillGap));
                byFill = kFill > k;
                if (byFill)
                {
                    k = kFill;
                    big = fillBig;
                }
            }
            ra *= big;
            rb *= big;
            // Stretch Balls: more balls wanted than Max Balls stretch long, each by the share it stands for.
            float stretch = stretchBalls && maxBalls > 0 && k > maxBalls ? k / maxBalls : 1f;
            k = dist > 0.0001f ? Mathf.Clamp(k, 0f, maxBalls) : 0f;
            int shown = Mathf.CeilToInt(k);
            int before = lastShown[g];
            lastShown[g] = shown;
            // Only a real stretch (or the clap, spin, slam) puffs: the small chains of the idle sway come and go quietly.
            bool puffs = gap > puffFromGap * scale || fillWeight > 0f;
            if (shown > before) { if (puffs) puffOwed[g] += shown - before; }
            else if (shown == 0) puffOwed[g] = 0;
            var row = rends[g];
            if (shown == 0 && (row[0] == null || !row[0].enabled)) return;

            var dir = startDir;
            var look = Look(dir);
            // New balls: a puff of snow where they swell out (A's surface, towards B); several at once (a fast punch, a
            // low frame rate) make one bigger puff. The clap fill: one small puff per gap, then none until it's over.
            // No puffs in the jump slam: it leaps away from them and they'd hang in the air (user, 2026-12-09: its take-off
            // has a snow ring on the floor instead, PumpkinBossFx Take Off Blast).
            if (slam > 0f) puffOwed[g] = 0;
            if (puff != null && puffOwed[g] > 0 && Time.time >= nextPuff[g])
            {
                float burst = byFill ? fillPuffSize : Mathf.Min(MaxBurst, 1f + 0.3f * (puffOwed[g] - 1));
                puffOwed[g] = 0;
                nextPuff[g] = Time.time + (byFill ? fillBlend + 0.5f : puffGap);
                EffectPool.Play(puff, a + dir * rA, look, puffBase * puffSize * burst / PuffRadius, PuffSeconds);
            }
            else if (byFill && Time.time < nextPuff[g]) puffOwed[g] = 0; // the fill's later balls don't puff
            float parentScale = Mathf.Max(0.0001f, scale);
            bool copyBlink = shown > 0;
            if (copyBlink)
            {
                blink ??= new MaterialPropertyBlock();
                body.GetPropertyBlock(blink);
            }
            var material = body.sharedMaterial;
            // Ball i sits at u = 1 - (i + 0.5) / k along the gap (0 = A's surface, 1 = B's), placed so each sits one of its
            // own widths x spacing from the next: as k grows, the old ones slide towards B and the newest swells out of A
            // (its size k - i, up to 1). A first ball still growing (k under 1) swells in the gap's middle, not against A.
            float kk = Mathf.Max(k, 1f);
            bool even = Mathf.Abs(q - 1f) < 0.001f;
            // The rubber wave (Snowman Arms): the balls sit on the curve, which passes through both of the gap's ends (the
            // elbow rides it already), and thin with the stretch.
            var wave = g % 2 == 0 ? leftWave : rightWave;
            var arm = g % 2 == 0 ? left : right;
            bool waved = !bent && wave.On && arm.shoulder.Ok && dist > 0.0001f;
            Vector3 way = Vector3.forward, offA = Vector3.zero, offB = Vector3.zero;
            float uA = 0f, uB = 1f;
            if (waved)
            {
                var s = arm.shoulder.World;
                var e = arm.elbow.World;
                var f = arm.fist.World;
                float l1 = Vector3.Distance(s, e), total = l1 + Vector3.Distance(e, f);
                var span = f - s;
                if (total < 0.01f || span.sqrMagnitude < 1e-6f) waved = false;
                else
                {
                    way = span.normalized;
                    uA = upper ? 0f : l1 / total;
                    uB = upper ? l1 / total : 1f;
                    offA = WaveOffset(wave, way, uA);
                    offB = WaveOffset(wave, way, uB);
                }
            }
            float thick = waved && wave.thick > 0f ? wave.thick : 1f;
            Vector3 OnCurve(float length)
            {
                float fr = Mathf.Clamp01(length / dist);
                return a + dir * length + WaveOffset(wave, way, Mathf.Lerp(uA, uB, fr)) - Vector3.Lerp(offA, offB, fr);
            }
            for (int i = 0; i < maxBalls; i++)
            {
                var r = row[i];
                if (i >= shown)
                {
                    if (r != null && r.enabled) r.enabled = false;
                    continue;
                }
                if (r == null) r = Make(g, i);
                float u = Mathf.Clamp01(1f - (i + 0.5f) / kk);
                float share = even ? u : (Mathf.Pow(q, u) - 1f) / (q - 1f);
                float radius = Mathf.Lerp(ra, rb, share) * Mathf.Clamp01(k - i) * thick;
                if (radius < 0.003f)
                {
                    if (r.enabled) r.enabled = false;
                    continue;
                }
                var t = balls[g][i];
                var at = a + dir * (rA + share * gap);
                var turn = look;
                if (bent)
                {
                    at = ArcPoint(share * gap, out var along);
                    turn = Look(along);
                }
                else if (waved)
                {
                    float here = rA + share * gap;
                    at = OnCurve(here);
                    var tangent = OnCurve(here + 0.05f) - OnCurve(here - 0.05f);
                    if (tangent.sqrMagnitude > 1e-8f) turn = Look(tangent.normalized);
                }
                t.SetPositionAndRotation(at, turn * Quaternion.AngleAxis(i * 67f + g * 23f, Vector3.forward));
                // (Its z runs along the arm: Stretch Balls lengthens it there.)
                t.localScale = new Vector3(1f, 1f, stretch) * (radius / Mathf.Max(0.0001f, ballMeshRadius) / parentScale);
                if (r.sharedMaterial != material) r.sharedMaterial = material;
                r.SetPropertyBlock(copyBlink && !blink.isEmpty ? blink : null);
                if (!r.enabled) r.enabled = true;
            }
        }

        private const int ArcSteps = 12;
        private readonly Vector3[] arcPoints = new Vector3[ArcSteps + 1];
        private readonly float[] arcLengths = new float[ArcSteps + 1];

        /// <summary>The bend from s to e pulled towards c (a quadratic curve), kept as points; returns its length.</summary>
        private float Arc(Vector3 s, Vector3 c, Vector3 e)
        {
            float total = 0f;
            for (int j = 0; j <= ArcSteps; j++)
            {
                float u = j / (float)ArcSteps, w = 1f - u;
                arcPoints[j] = w * w * s + 2f * w * u * c + u * u * e;
                if (j > 0) total += Vector3.Distance(arcPoints[j - 1], arcPoints[j]);
                arcLengths[j] = total;
            }
            return total;
        }

        /// <summary>The point this far along the last Arc, and the way the bend goes there.</summary>
        private Vector3 ArcPoint(float length, out Vector3 along)
        {
            int j = 1;
            while (j < ArcSteps && arcLengths[j] < length) j++;
            float seg = arcLengths[j] - arcLengths[j - 1];
            float f = seg > 1e-6f ? Mathf.Clamp01((length - arcLengths[j - 1]) / seg) : 0f;
            along = arcPoints[j] - arcPoints[j - 1];
            along = along.sqrMagnitude > 1e-10f ? along.normalized : transform.forward;
            return Vector3.Lerp(arcPoints[j - 1], arcPoints[j], f);
        }

        private Quaternion Look(Vector3 v) =>
            Quaternion.LookRotation(v, Mathf.Abs(Vector3.Dot(v, transform.up)) > 0.98f ? transform.forward : transform.up);

        /// <summary>Both ends there, shown and moving together (not flung apart on Rigidbodies of their own). A bone that
        /// was destroyed (2026-12-16: a test run spammed MissingReferenceExceptions here) just hides the gap.</summary>
        private static bool Joined(Ball a, Ball b) =>
            a.Ok && b.Ok && a.bone.gameObject.activeInHierarchy && b.bone.gameObject.activeInHierarchy &&
            a.bone.GetComponentInParent<Rigidbody>() == b.bone.GetComponentInParent<Rigidbody>();

        private void Hide(int g)
        {
            lastShown[g] = 0;
            puffOwed[g] = 0;
            if (rends == null) return;
            foreach (var r in rends[g])
                if (r != null && r.enabled) r.enabled = false;
        }

        private MeshRenderer Make(int g, int i)
        {
            string name = $"Snow Arm Ball {(g % 2 == 0 ? "L" : "R")}{(g >= 2 ? " Up" : "")} {i + 1}";
            var go = new GameObject(name) { layer = body.gameObject.layer };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = ballMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = body.shadowCastingMode;
            r.receiveShadows = body.receiveShadows;
            r.lightProbeUsage = body.lightProbeUsage;
            r.enabled = false;
            balls[g][i] = go.transform;
            rends[g][i] = r;
            made.Add(r);
            return r;
        }
    }
}
