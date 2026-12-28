using System;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Greenheart (owner, 2026-12-27; plan/art/Pumpkin-Tree/Snow-Fruit/Greenheart/Claude-Implementation.md): at Christmas the
    /// seed tree holds its snowball like a fruit. A stem grows out of the green pool in the fork, eight snow-tipped leaves
    /// lie under the ball, sparks climb the trunk's green lines into it, and when the shell bursts the leaves open into a
    /// cup round the ball that stays. The look is GreenheartShape's; this follows the ball and draws it.
    /// - Only a look: one mesh, no collider, light, timer or event, so growth, shake, drops and the way on are as before.
    /// - It reads the ball that's drawn (ShellGrows), then the shell where the bone holds it (the ball shakes inside the
    ///   leaves, they don't shake with it), then the ball that stays (CoreAfterShell). It never writes to any of them.
    /// - The sparks of the break come only after a shell that was seen, like CoreAfterShell's swell; otherwise the cup is
    ///   simply there. Once the tree has grown it isn't touched again: it rides on the core.
    /// On Snow_Core, which is only there at Christmas. Switch this component off to have the tree as it was; Christmas
    /// Setup > 44 Snow Fruit Tree puts it on and keeps that switch.
    /// </summary>
    [DefaultExecutionOrder(250)] // after ShellGrows and CoreAfterShell
    [RequireComponent(typeof(ShellGrows), typeof(CoreAfterShell))]
    [DisallowMultipleComponent]
    public sealed class GreenheartBloom : MonoBehaviour
    {
        /// <summary>A place on a green line of the trunk, as the skin has it: between the two bones that carry the trunk.</summary>
        [Serializable]
        public struct Sap
        {
            public Vector3 onTrunk, onFork; // in each bone's own space
            [Range(0f, 1f)] public float fork; // the fork bone's part
        }

        [Tooltip("The shell that cracks (Stone_Pumpkin), the same as Shell Grows has.")]
        [SerializeField] private MeshRenderer shell;
        [Tooltip("Greenheart_Mat, one for all trees.")]
        [SerializeField] private Material facets;
        [Tooltip("The bone of the lower trunk (Bone).")]
        [SerializeField] private Transform trunkBone;
        [Tooltip("The bone that carries the fork (Bone.001).")]
        [SerializeField] private Transform forkBone;
        [Tooltip("The middle of the fork's green pool, in the fork bone's own space: the stem stands there.")]
        [SerializeField] private Vector3 pool;
        [Tooltip("The green lines on the trunk, four places each from below: the sparks' way up.")]
        [SerializeField] private Sap[] lines = Array.Empty<Sap>();

        private enum Step { Growing, Opening, Settled }

        private ShellGrows growth;
        private Renderer core;
        private SphereCollider solid;
        private Transform tree;
        private Animator growing;
        private Matrix4x4 shellRests; // the shell's own place under its bone, before anything shakes or shrinks it

        private Mesh mesh;
        private MeshRenderer view;
        private readonly Vector3[] points = new Vector3[GreenheartShape.MostTriangles * 3];
        private readonly Color32[] colours = new Color32[GreenheartShape.MostTriangles * 3];
        private int[] order;
        private int used;
        private Vector3[] way;
        private GreenheartShape.Face put;
        private Matrix4x4 toMesh;

        private Step step;
        private GreenheartShape.Pose pose;
        private Vector3 heldAt;
        private float heldRadius;
        private bool shellSeen, failed;

        /// <summary>For tests: what it does now, and how many triangles it drew last.</summary>
        public string Doing => step.ToString();
        public int Triangles => used / 3;

        /// <summary>Set up by the menu.</summary>
        public void SetUp(MeshRenderer theShell, Material theFacets, Transform theTrunk, Transform theFork, Vector3 thePool, Sap[] theLines)
        {
            shell = theShell;
            facets = theFacets;
            trunkBone = theTrunk;
            forkBone = theFork;
            pool = thePool;
            lines = theLines;
        }

        private void Awake()
        {
            // As the prefab has it: its FSM shakes it and shrinks it away later.
            if (shell == null || !shell.TryGetComponent(out solid)) return;
            var at = shell.transform;
            shellRests = Matrix4x4.TRS(at.localPosition, at.localRotation, at.localScale);
        }

        private void OnEnable()
        {
            step = Step.Growing;
            shellSeen = false;
            heldRadius = 0f;
            if (view != null) view.enabled = false;
        }

        private void OnDisable()
        {
            if (view != null) view.enabled = false;
        }

        private void OnDestroy()
        {
            if (view != null) Destroy(view.gameObject);
            if (mesh != null) Destroy(mesh);
        }

        private void LateUpdate()
        {
            if (step == Step.Settled || failed) return;
            if (view == null && !Begin()) return;

            bool intact = shell != null && shell.enabled && shell.gameObject.activeInHierarchy;
            if (intact)
            {
                shellSeen = true;
                step = Step.Growing;
                if (!growth.TryGetVisualSphere(out heldAt, out heldRadius)) Rest(out heldAt, out heldRadius);
                pose.ball = heldAt;
                pose.radius = heldRadius;
                pose.share = growth.Share;
                pose.open = -1f;
                // Out of the soil: the leaves' tips come up with the ball.
                pose.bud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 1.3f * heldRadius, heldAt.y + heldRadius - growth.Ground));
            }
            else
            {
                // A frame between the two balls keeps the last picture.
                if (!core.enabled) return;
                if (step != Step.Opening)
                {
                    step = Step.Opening;
                    pose.open = shellSeen ? 0f : GreenheartShape.SparksGone;
                    pose.sparks = shellSeen;
                }
                else pose.open += Time.deltaTime;
                var box = core.bounds; // (wider than the ball sideways: it stands turned)
                float to = heldRadius > 0f ? Mathf.SmoothStep(0f, 1f, pose.open / 0.32f) : 1f;
                pose.ball = Vector3.Lerp(heldAt, box.center, to);
                pose.radius = Mathf.Lerp(heldRadius, box.extents.y, to);
                pose.share = 1f;
                pose.bud = 1f;
            }
            pose.age = Age;
            Draw();
            // Done when the last spark is gone and the tree has grown: until then the wood still rises round the ball.
            if (step == Step.Opening && pose.open >= GreenheartShape.SparksGone && pose.age >= GreenheartShape.GrowsIn) step = Step.Settled;
        }

        // The growth clip is the tree's only one and plays once.
        private float Age => growing == null || !growing.isActiveAndEnabled ? GreenheartShape.GrowsIn
            : Mathf.Clamp01(growing.GetCurrentAnimatorStateInfo(0).normalizedTime) * GreenheartShape.GrowsIn;

        private void Draw()
        {
            view.enabled = pose.bud > 0.01f && pose.radius > 0.005f;
            if (!view.enabled) return;
            pose.fork = forkBone.TransformPoint(pool);
            pose.north = tree.forward;
            pose.soil = growth.Ground;
            pose.clock = Time.time;
            for (int i = 0; i < way.Length; i++)
                way[i] = Vector3.Lerp(trunkBone.TransformPoint(lines[i].onTrunk), forkBone.TransformPoint(lines[i].onFork), lines[i].fork);
            pose.way = way;

            // Made in the world, kept in its own space: the bones above it are turned and stretched.
            toMesh = view.transform.worldToLocalMatrix;
            used = 0;
            GreenheartShape.Build(put, pose);
            mesh.Clear();
            mesh.SetVertices(points, 0, used);
            mesh.SetColors(colours, 0, used);
            mesh.SetIndices(order, 0, used, MeshTopology.Triangles, 0);
        }

        private void Put(Vector3 a, Vector3 b, Vector3 c, Color32 colour)
        {
            if (used + 3 > points.Length) return;
            colours[used] = colour;
            points[used++] = toMesh.MultiplyPoint3x4(a);
            colours[used] = colour;
            points[used++] = toMesh.MultiplyPoint3x4(b);
            colours[used] = colour;
            points[used++] = toMesh.MultiplyPoint3x4(c);
        }

        // The full shell where its bone holds it (ShellGrows has given its ball the full size back by then).
        private void Rest(out Vector3 at, out float radius)
        {
            var world = shell.transform.parent.localToWorldMatrix * shellRests;
            at = world.MultiplyPoint3x4(solid.center);
            radius = solid.radius * ((Vector3)world.GetColumn(0)).magnitude;
        }

        private bool Begin()
        {
            if (!TryGetComponent(out growth) || !TryGetComponent(out core) || facets == null || trunkBone == null || forkBone == null)
            {
                failed = true;
                Debug.LogWarning("[Greenheart] " + name + " has no material or bones linked, so the tree grows without it. " +
                                 "Tools > 429 Game > Theme > Christmas Setup > 44 Snow Fruit Tree links them.", this);
                return false;
            }
            growing = GetComponentInParent<Animator>();
            tree = growing != null ? growing.transform : transform.root;
            way = new Vector3[lines.Length];
            put = Put;
            order = new int[points.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            mesh = new Mesh { name = "Greenheart" };
            mesh.MarkDynamic();
            var go = new GameObject("Greenheart") { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = go.AddComponent<MeshRenderer>();
            view.sharedMaterial = facets;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            view.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            view.enabled = false;
            return true;
        }
    }
}
