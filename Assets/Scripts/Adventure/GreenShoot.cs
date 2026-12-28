using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The little green shoot of the protection rooms (plan/game/429-Knight-Protects-the-Green.md, 2026-12-26): a stem and three
    /// folded leaves in the Green Seed's own leaf material, made here (no model, no texture of its own). It only shows things:
    /// it bends away from danger, straightens, turns to the Knight, opens a leaf for each good deed and points where the laugh
    /// is. It has no health and can't be lost, and it isn't an item. The rooftop's tree makes the same move (Tree Guard).
    /// </summary>
    public class GreenShoot : MonoBehaviour
    {
        private const int Rings = 7, Sides = 5;
        // How far over it lies when flattened (degrees at its tip), and the spring it stands up on.
        private const float Flat = 118f, Stiff = 70f, Damp = 8.5f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");
        // Where the leaf picture is light green (the fold) and dark green (the rim). All along its top: its middle is orange.
        private static readonly Vector2 Light = new(0.5f, 0.92f), Dark = new(0.05f, 0.95f), Middle = new(0.22f, 0.94f);

        private static Mesh leafMesh;

        private class Leaf
        {
            public Transform hinge;
            public MeshRenderer look;
            // Where on the stem (0 to 1), which way round, how far down when it's folded and when it's open, and its size.
            public float along, round, folded, wide, size;
            public float open, wants, speed, lit;
        }

        private readonly List<Leaf> leaves = new();
        private Mesh stem;
        private MeshRenderer stemLook;
        private float colour = 1f;
        private Vector3[] points;
        private readonly Vector3[] spine = new Vector3[Rings];
        private readonly Quaternion[] turns = new Quaternion[Rings];
        private MaterialPropertyBlock block;
        private float height;

        private Vector3 way = Vector3.right;
        private float bend, wantBend, bendSpeed, tap, shiver, grown = 1f, glow;
        private float yaw, wantYaw;
        private Vector3? pointAt;

        /// <summary>It lies flat (a touch raises it).</summary>
        public bool Bent => wantBend > 0.5f;
        /// <summary>How many leaves are open.</summary>
        public int OpenLeaves { get { int n = 0; foreach (var l in leaves) if (l.wants > 0.5f) n++; return n; } }
        /// <summary>Its tip now.</summary>
        public Vector3 Tip => transform.TransformPoint(spine[Rings - 1]);
        /// <summary>What's aimed at: its middle when it stands.</summary>
        public Vector3 Heart => transform.position + Vector3.up * (height * 0.62f);
        public float Height => height;
        /// <summary>1: its own green; 0: grey, drained of it.</summary>
        public float Colour { get; set; } = 1f;
        /// <summary>A little more light of its own, where it's dark (0 = as in the rooms).</summary>
        public float Shine { get; set; }

        /// <summary>One on this spot, this tall (metres), in the seed's leaf material. It starts folded and out of sight: Grow.</summary>
        public static GreenShoot Make(Transform parent, Vector3 at, float height, Material leaf)
        {
            var go = new GameObject("Green Shoot");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.identity);
            var made = go.AddComponent<GreenShoot>();
            made.height = height;
            made.Build(leaf);
            return made;
        }

        private void Build(Material mat)
        {
            block = new MaterialPropertyBlock();
            stem = new Mesh { name = "Green Shoot Stem" };
            stem.MarkDynamic();
            points = new Vector3[Rings * (Sides + 1)];
            var uv = new Vector2[points.Length];
            var tris = new int[(Rings - 1) * Sides * 6];
            int t = 0;
            for (int r = 0; r < Rings; r++)
                for (int s = 0; s <= Sides; s++)
                {
                    uv[r * (Sides + 1) + s] = Vector2.Lerp(Middle, Light, r / (Rings - 1f));
                    if (r == Rings - 1 || s == Sides) continue;
                    int a = r * (Sides + 1) + s, b = a + Sides + 1;
                    tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                    tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
                }
            Bow();
            stem.vertices = points;
            stem.uv = uv;
            stem.triangles = tris;
            stem.RecalculateNormals();
            stem.bounds = new Bounds(Vector3.up * height * 0.5f, Vector3.one * height * 2.4f);
            stemLook = Part("Stem", transform, stem, mat);
            // Two that spread like arms, and the crown that bows to the Knight.
            Add(0.62f, 88f, 12f, 74f, 0.46f, mat);
            Add(0.74f, -88f, 10f, 70f, 0.5f, mat);
            Add(0.985f, 0f, 4f, 40f, 0.56f, mat);
            grown = 0f;
            Pose();
        }

        private void Add(float along, float round, float folded, float wide, float size, Material mat)
        {
            var hinge = new GameObject("Leaf").transform;
            hinge.SetParent(transform, false);
            leaves.Add(new Leaf { hinge = hinge, look = Part("Look", hinge, LeafMesh(), mat), along = along, round = round, folded = folded, wide = wide, size = size * height });
        }

        private static MeshRenderer Part(string name, Transform under, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterial = mat;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            return look;
        }

        // One leaf, a metre long along Z, folded along its middle, both sides, every facet flat (like the rooftop tree's).
        private static Mesh LeafMesh()
        {
            if (leafMesh != null) return leafMesh;
            float[] along = { 0f, 0.24f, 0.56f, 1f }, half = { 0.03f, 0.25f, 0.27f, 0f }, up = { 0f, 0.05f, 0.045f, -0.06f }, fold = { 0f, 0.09f, 0.1f, 0f };
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                for (int side = 0; side < 2; side++)
                {
                    int n = v.Count;
                    v.Add(a); v.Add(side == 0 ? b : c); v.Add(side == 0 ? c : b);
                    uv.Add(ua); uv.Add(side == 0 ? ub : uc); uv.Add(side == 0 ? uc : ub);
                    tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
                }
            }
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++)
                {
                    Vector3 m0 = new(0f, up[i], along[i]), m1 = new(0f, up[i + 1], along[i + 1]);
                    Vector3 e0 = new(s * half[i], up[i] + fold[i], along[i] + 0.04f), e1 = new(s * half[i + 1], up[i + 1] + fold[i + 1], along[i + 1] + (i < 2 ? 0.04f : 0f));
                    if (s < 0f) { Tri(m0, e0, m1, Light, Dark, Light); if (i < 2) Tri(e0, e1, m1, Dark, Dark, Light); }
                    else { Tri(m0, m1, e0, Light, Light, Dark); if (i < 2) Tri(e0, m1, e1, Dark, Light, Dark); }
                }
            leafMesh = new Mesh { name = "Green Shoot Leaf" };
            leafMesh.SetVertices(v);
            leafMesh.SetUVs(0, uv);
            leafMesh.SetTriangles(tris, 0);
            leafMesh.RecalculateNormals();
            leafMesh.RecalculateBounds();
            return leafMesh;
        }

        // ------------------------------------------------------------------------------------------------ what it does

        /// <summary>Up out of the soil.</summary>
        public void Grow(float seconds = 0.9f)
        {
            StopAllCoroutines();
            StartCoroutine(To(1f, seconds, false));
        }

        /// <summary>Back into the soil, and gone.</summary>
        public void Sink(float seconds = 0.6f)
        {
            if (!isActiveAndEnabled) return;
            StopAllCoroutines();
            StartCoroutine(To(0f, seconds, true));
        }

        private IEnumerator To(float size, float seconds, bool gone)
        {
            float from = grown;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, seconds))
            {
                float k = 1f - (1f - t) * (1f - t);
                grown = Mathf.Lerp(from, size, k) + (size > from ? 0.12f * Mathf.Sin(t * Mathf.PI) : 0f);
                yield return null;
            }
            grown = size;
            if (gone) Destroy(gameObject);
        }

        /// <summary>Struck: down flat, this way.</summary>
        public void Flatten(Vector3 toward)
        {
            Lean(toward, 1f);
            bendSpeed += 6f;
        }

        /// <summary>Leans this way (0 stands, 1 lies flat): away from what's coming.</summary>
        public void Lean(Vector3 toward, float share)
        {
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.0001f && share > 0.01f) way = transform.InverseTransformDirection(toward.normalized);
            wantBend = Mathf.Clamp01(share);
        }

        /// <summary>It stands up again, with a little swing.</summary>
        public void Raise() => wantBend = 0f;

        /// <summary>One more leaf opens and shines. False: all of them are open.</summary>
        public bool OpenOne()
        {
            foreach (var l in leaves)
            {
                if (l.wants > 0.5f) continue;
                l.wants = 1f;
                l.lit = 1f;
                glow = 1f;
                return true;
            }
            return false;
        }

        /// <summary>Its front turns to this.</summary>
        public void FaceTo(Vector3 at)
        {
            var d = Vector3.ProjectOnPlane(at - transform.position, Vector3.up);
            if (d.sqrMagnitude > 0.0001f) wantYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        /// <summary>It leans over and shows the way there.</summary>
        public void Point(Vector3 at) => pointAt = at;

        /// <summary>A small twitch: look here.</summary>
        public void Tap()
        {
            tap = 1f;
            glow = Mathf.Max(glow, 0.7f);
        }

        /// <summary>It trembles (0 = still).</summary>
        public void Tremble(float share) => shiver = Mathf.Clamp01(share);

        /// <summary>How far a point is from its stem and leaves (metres).</summary>
        public float Far(Vector3 at)
        {
            float best = float.MaxValue;
            for (int i = 1; i < Rings; i++) best = Mathf.Min(best, (transform.TransformPoint(spine[i]) - at).sqrMagnitude);
            return Mathf.Sqrt(best);
        }

        // ------------------------------------------------------------------------------------------------ how it moves

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            float want = wantBend;
            if (pointAt.HasValue)
            {
                FaceTo(pointAt.Value);
                way = transform.InverseTransformDirection(Vector3.ProjectOnPlane(pointAt.Value - transform.position, Vector3.up).normalized);
                want = 0.4f + 0.05f * Mathf.Sin(Time.time * 7f);
            }
            bendSpeed += ((want - bend) * Stiff - bendSpeed * Damp) * dt;
            bend = Mathf.Clamp(bend + bendSpeed * dt, -0.35f, 1.08f);
            yaw = Mathf.LerpAngle(yaw, wantYaw, 1f - Mathf.Exp(-5f * dt));
            tap = Mathf.MoveTowards(tap, 0f, dt / 0.7f);
            glow = Mathf.MoveTowards(glow, 0f, dt / 1.2f);
            colour = Mathf.MoveTowards(colour, Colour, dt / 0.8f);
            foreach (var l in leaves)
            {
                l.speed += ((l.wants * (1f - 0.6f * Mathf.Clamp01(bend)) - l.open) * 90f - l.speed * 10f) * dt;
                l.open += l.speed * dt;
            }
            Pose();
        }

        private void Pose()
        {
            Bow();
            stem.vertices = points;
            stem.RecalculateNormals();
            float size = Mathf.Max(0.001f, grown);
            transform.localScale = Vector3.one * size;
            var round = Quaternion.Euler(0f, yaw, 0f);
            foreach (var l in leaves)
            {
                float at = l.along * (Rings - 1);
                int i = Mathf.Min((int)at, Rings - 2);
                l.hinge.localPosition = Vector3.Lerp(spine[i], spine[i + 1], at - i);
                float down = Mathf.LerpUnclamped(l.folded, l.wide, l.open);
                // Up along the stem, then out by the hinge.
                l.hinge.localRotation = Quaternion.Slerp(turns[i], turns[i + 1], at - i) * round * Quaternion.Euler(0f, l.round, 0f) * Quaternion.Euler(-90f + down, 0f, 0f);
                l.hinge.localScale = Vector3.one * (l.size * (0.72f + 0.28f * Mathf.Clamp01(l.open)));
                Paint(l.look, 0.55f + 0.75f * l.lit * Mathf.Clamp01(l.open) + 0.8f * glow + 0.08f * Mathf.Sin(Time.time * 3f + l.round));
            }
            Paint(stemLook, 0.4f + 0.5f * glow);
        }

        private void Paint(MeshRenderer look, float shine)
        {
            shine = (shine + Shine) * (0.12f + 0.88f * colour);
            block.SetColor(BaseColor, Color.Lerp(new Color(0.55f, 0.5f, 0.62f), Color.white, colour));
            block.SetVector(EmissionColor, new Vector4(shine * 0.8f, shine, shine * 0.7f, 1f));
            look.SetPropertyBlock(block);
        }

        // The stem's line, bent more and more towards its tip, and its skin round it.
        private void Bow()
        {
            float step = height / (Rings - 1);
            var axis = Vector3.Cross(Vector3.up, way);
            float wobble = (tap > 0f ? 9f * tap * Mathf.Sin(Time.time * 34f) : 0f) + shiver * 5f * Mathf.Sin(Time.time * 41f) + 1.6f * Mathf.Sin(Time.time * 1.7f);
            var at = Vector3.zero;
            for (int r = 0; r < Rings; r++)
            {
                float s = r / (Rings - 1f);
                var turn = Quaternion.AngleAxis(bend * Flat * Mathf.Sqrt(s) + wobble * s, axis);
                if (r > 0) at += Quaternion.Slerp(turns[r - 1], turn, 0.5f) * Vector3.up * step;
                spine[r] = at;
                turns[r] = turn;
                float thick = height * Mathf.Lerp(0.042f, 0.018f, s);
                for (int k = 0; k <= Sides; k++)
                {
                    float a = k * Mathf.PI * 2f / Sides;
                    points[r * (Sides + 1) + k] = at + turn * new Vector3(Mathf.Cos(a) * thick, 0f, Mathf.Sin(a) * thick);
                }
            }
        }

        private void OnDestroy()
        {
            if (stem != null) Destroy(stem);
        }
    }

    /// <summary>
    /// Something grabbable that hangs in reach until a hand takes it, then falls like any other thing (its throw counts from the
    /// first one on). Punched away, it comes back to its place.
    /// </summary>
    [DisallowMultipleComponent]
    public class HangsInReach : MonoBehaviour
    {
        private Vector3 home;
        private Rigidbody body;
        private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grab;
        private float drag, turnDrag, from;

        /// <summary>A hand had it.</summary>
        public bool Taken { get; private set; }

        public static HangsInReach Make(GameObject thing, Vector3 home)
        {
            var made = thing.AddComponent<HangsInReach>();
            made.home = home;
            return made;
        }

        private void Start()
        {
            from = Time.time;
            if (!TryGetComponent(out body) || !TryGetComponent(out grab))
            {
                Destroy(this);
                return;
            }
            drag = body.linearDamping;
            turnDrag = body.angularDamping;
            body.useGravity = false;
            body.linearDamping = 5f;
            body.angularDamping = 5f;
            // (The grab gives back what it found: without gravity. It falls from now on.)
            grab.forceGravityOnDetach = true;
            grab.selectEntered.AddListener(OnTaken);
        }

        private void OnTaken(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
        {
            Taken = true;
            grab.selectExited.AddListener(OnLetGo);
        }

        private void OnLetGo(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs args) => LetFall();

        /// <summary>It hangs no more.</summary>
        public void LetFall()
        {
            if (body != null)
            {
                body.useGravity = true;
                body.linearDamping = drag;
                body.angularDamping = turnDrag;
            }
            Destroy(this);
        }

        private void FixedUpdate()
        {
            if (Taken || body == null || body.isKinematic) return;
            var want = home + Vector3.up * (0.03f * Mathf.Sin((Time.time - from) * 2.2f));
            body.AddForce((want - body.position) * 30f, ForceMode.Acceleration);
            body.AddTorque(Vector3.up * 0.6f, ForceMode.Acceleration);
        }

        private void OnDestroy()
        {
            if (grab == null) return;
            grab.selectEntered.RemoveListener(OnTaken);
            grab.selectExited.RemoveListener(OnLetGo);
        }
    }
}
