using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// How a cockroach with a broken back looks (Roach Wings; its brain adds this when it needs it): its lids are gone (the
    /// same model without them), the pieces fly off, and its two inner wings stand open, longer than at rest, and beat. Looks
    /// only: where it goes is its brain's. Runs after the Animator and always from the pose that one gave this frame.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(60)]
    public class RoachWings : MonoBehaviour
    {
        private struct Worn
        {
            public SkinnedMeshRenderer renderer;
            public Mesh whole;
        }

        private class Wing
        {
            public Transform bone;
            public Quaternion open;
            public float side;
            // What was set last, and the Animator's own pose under it (one that stands still doesn't pose it again).
            public Quaternion setTo, rest;
            public Vector3 sizeTo, size;
            public bool posed;
        }

        private readonly List<Worn> worn = new();
        private readonly List<Wing> wings = new();
        private static readonly List<SkinnedMeshRenderer> found = new();
        private RoachWingSettings set;
        private Transform body;
        private float open, openTo, beat, degrees, clock, beatNow, degreesNow;

        /// <summary>The wings stay as they are for now (a hit freeze).</summary>
        public bool Held { get; set; }

        /// <summary>Its lids are gone.</summary>
        public bool Bare { get; private set; }

        /// <summary>How far the wings are open: 0 folded, 1 open.</summary>
        public float Open => open;

        /// <summary>Whether this model has lids that can come off.</summary>
        public static bool Fits(RoachWingSettings set, Transform models)
        {
            if (set == null || models == null) return false;
            models.GetComponentsInChildren(false, found);
            foreach (var r in found) if (set.LookOf(r.sharedMesh) != null) return true;
            return false;
        }

        /// <summary>Both lids off, in pieces, away from what hit it.</summary>
        public void Break(RoachWingSettings settings, Transform models, Vector3 away)
        {
            if (Bare) return;
            set = settings;
            body = models;
            Bare = true;
            worn.Clear();
            wings.Clear();
            models.GetComponentsInChildren(true, found);
            foreach (var r in found)
            {
                var look = set.LookOf(r.sharedMesh);
                if (look == null) continue;
                if (r.enabled && r.gameObject.activeInHierarchy) ShellPieces.Throw(set, look, r, models, away);
                worn.Add(new Worn { renderer = r, whole = look.whole });
                r.sharedMesh = look.bare;
            }
            AddWing(set.wingLeft, set.openLeft, -1f);
            AddWing(set.wingRight, set.openRight, 1f);
            open = openTo = beatNow = degreesNow = 0f;
            clock = Random.value;
            enabled = true;
        }

        private void AddWing(string bone, Quaternion to, float side)
        {
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != bone) continue;
                wings.Add(new Wing { bone = t, open = to, side = side });
                return;
            }
        }

        /// <summary>The wings open this far, beating so often a second, so many degrees to each side.</summary>
        public void Show(float far, Vector2 beats)
        {
            openTo = far;
            beat = beats.x;
            degrees = beats.y;
        }

        /// <summary>A new life: its lids and its folded wings back.</summary>
        public void PutBack()
        {
            foreach (var w in worn) if (w.renderer != null) w.renderer.sharedMesh = w.whole;
            foreach (var w in wings)
            {
                if (w.bone == null || !w.posed) continue;
                w.bone.localRotation = w.rest;
                w.bone.localScale = w.size;
            }
            worn.Clear();
            wings.Clear();
            Bare = Held = false;
            open = openTo = 0f;
            enabled = false;
        }

        private void LateUpdate()
        {
            if (!Bare || set == null || body == null) return;
            if (!Held)
            {
                float dt = Time.deltaTime;
                open = Mathf.MoveTowards(open, openTo, dt / set.openSeconds);
                beatNow = Mathf.Lerp(beatNow, beat, dt * 14f);
                degreesNow = Mathf.Lerp(degreesNow, degrees, dt * 14f);
                clock = Mathf.Repeat(clock + beatNow * dt, 1f);
            }
            float swing = Mathf.Sin(clock * Mathf.PI * 2f) * degreesNow * open;
            float eased = Mathf.SmoothStep(0f, 1f, open);
            var bigger = new Vector3(set.chord, set.span, 1f);
            foreach (var w in wings)
            {
                if (w.bone == null) continue;
                if (!w.posed || w.bone.localRotation != w.setTo) w.rest = w.bone.localRotation;
                if (!w.posed || w.bone.localScale != w.sizeTo) w.size = w.bone.localScale;
                w.posed = true;
                w.bone.localRotation = Quaternion.Slerp(w.rest, w.open, eased);
                // Up and down about the body's length: the tips of both sides together.
                w.bone.rotation = Quaternion.AngleAxis(swing * w.side, body.forward) * w.bone.rotation;
                w.bone.localScale = Vector3.Lerp(w.size, bigger, eased);
                w.setTo = w.bone.localRotation;
                w.sizeTo = w.bone.localScale;
            }
        }
    }

    /// <summary>
    /// The pieces of broken roach shells in the air: a few chunks a shell, out and up in an arc, gone within a second. No
    /// colliders, no lights; the shells are used again, and the oldest one makes way when too many fly.
    /// </summary>
    public class ShellPieces : MonoBehaviour
    {
        private class Chunk
        {
            public Transform t;
            public MeshFilter filter;
            public MeshRenderer renderer;
            public Vector3 speed, spin, size;
            public float seconds;
        }

        private class Shell
        {
            public readonly List<Chunk> chunks = new();
            public float at = -1f;
            public bool flying;
        }

        private static ShellPieces instance;
        private static readonly List<Transform> bones = new();
        private readonly List<Shell> shells = new();
        private int flying;

        /// <summary>For tests: shells made so far, and flying now.</summary>
        public static int Made => instance != null ? instance.shells.Count : 0;
        public static int Flying => instance != null ? instance.flying : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        public static void Throw(RoachWingSettings set, RoachWingSettings.Look look, SkinnedMeshRenderer from, Transform body, Vector3 away)
        {
            if (look.pieces.Length == 0) return;
            if (instance == null) instance = new GameObject("Roach Shell Pieces").AddComponent<ShellPieces>();
            instance.Fly(set, look, from, body, away);
        }

        private void Fly(RoachWingSettings set, RoachWingSettings.Look look, SkinnedMeshRenderer from, Transform body, Vector3 away)
        {
            Shell shell = null;
            foreach (var s in shells) if (!s.flying) { shell = s; break; }
            if (shell == null && shells.Count < set.mostShells) shells.Add(shell = new Shell());
            if (shell == null)
            {
                shell = shells[0];
                foreach (var s in shells) if (s.at < shell.at) shell = s;
            }
            if (!shell.flying) flying++;
            shell.flying = true;
            shell.at = Time.time;
            var materials = from.sharedMaterials;
            var material = look.material < materials.Length ? materials[look.material] : from.sharedMaterial;
            body.GetComponentsInChildren(true, bones);
            for (int i = 0; i < Mathf.Max(look.pieces.Length, shell.chunks.Count); i++)
            {
                if (i >= shell.chunks.Count) shell.chunks.Add(MakeChunk());
                var c = shell.chunks[i];
                bool used = i < look.pieces.Length;
                c.renderer.enabled = used;
                if (!used) continue;
                var piece = look.pieces[i];
                Transform bone = null;
                foreach (var b in bones) if (b.name == piece.bone) { bone = b; break; }
                if (bone == null) { c.renderer.enabled = false; continue; }
                c.filter.sharedMesh = piece.mesh;
                c.renderer.sharedMaterial = material;
                c.t.SetPositionAndRotation(bone.TransformPoint(piece.at), bone.rotation);
                c.t.localScale = c.size = bone.lossyScale;
                c.seconds = Random.Range(set.pieceSeconds.x, set.pieceSeconds.y);
                c.speed = body.right * (piece.side * Random.Range(set.pieceOut.x, set.pieceOut.y)) + Vector3.up * Random.Range(set.pieceUp.x, set.pieceUp.y) +
                          away * Random.Range(0.1f, 0.7f) - body.forward * Random.Range(-0.2f, 0.5f);
                c.spin = Random.onUnitSphere * Random.Range(300f, 620f);
            }
            enabled = true;
        }

        private Chunk MakeChunk()
        {
            var go = new GameObject("Shell Piece");
            go.transform.SetParent(transform, false);
            var c = new Chunk { t = go.transform, filter = go.AddComponent<MeshFilter>(), renderer = go.AddComponent<MeshRenderer>() };
            c.renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            c.renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            return c;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            flying = 0;
            foreach (var shell in shells)
            {
                if (!shell.flying) continue;
                float t = Time.time - shell.at;
                bool any = false;
                foreach (var c in shell.chunks)
                {
                    if (!c.renderer.enabled) continue;
                    if (t >= c.seconds)
                    {
                        c.renderer.enabled = false;
                        continue;
                    }
                    any = true;
                    c.speed += Physics.gravity * (0.75f * dt);
                    c.t.position += c.speed * dt;
                    c.t.Rotate(c.spin * dt, Space.World);
                    c.t.localScale = c.size * (1f - Mathf.SmoothStep(0f, 1f, (t / c.seconds - 0.6f) / 0.4f));
                }
                shell.flying = any;
                if (any) flying++;
            }
            if (flying == 0) enabled = false;
        }
    }
}
