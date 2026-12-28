using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// The loose things the protection rooms bring along (plan/game/429-Knight-Protects-the-Green.md, 2026-12-26): a ball or a toy
    /// block with a prefab's looks that can be picked up, thrown and hit like any other thing. They're the encounter's: never
    /// counted, never worth anything, gone with it.
    /// </summary>
    public static class LooseProp
    {
        /// <summary>One here, its longest side Size metres. Round: a ball, else a box as big as its looks.</summary>
        public static XRGrabInteractable Make(string name, GameObject looks, Transform parent, Vector3 at, float size, bool round, float mass = 60f)
        {
            var go = new GameObject(name);
            // (Off while it's put together: the grab reads its colliders as it wakes.)
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.identity);
            var look = ModelLook.Make(looks, go.transform, size);
            if (look != null) look.Turn = 0f;
            var box = new Bounds(at, Vector3.one * size);
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { box = r.bounds; any = true; }
                else box.Encapsulate(r.bounds);
            }
            if (round)
            {
                var ball = go.AddComponent<SphereCollider>();
                ball.radius = Mathf.Max(0.04f, (box.extents.x + box.extents.y + box.extents.z) / 3f * 0.95f);
                ball.center = go.transform.InverseTransformPoint(box.center);
            }
            else
            {
                var solid = go.AddComponent<BoxCollider>();
                solid.size = box.size;
                solid.center = go.transform.InverseTransformPoint(box.center);
            }
            var body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            body.linearDamping = 0.08f;
            body.angularDamping = 0.4f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.useDynamicAttach = true;
            grab.throwOnDetach = true;
            grab.throwVelocityScale = 1.4f;
            grab.forceGravityOnDetach = true;
            grab.trackScale = false;
            grab.retainTransformParent = false;
            grab.farAttachMode = InteractableFarAttachMode.Near;
            go.SetActive(true);
            return grab;
        }

        /// <summary>Out of whatever hand has it, the way a hand lets go.</summary>
        public static void LetGo(XRGrabInteractable grab)
        {
            if (grab != null && grab.isSelected && grab.interactionManager != null) grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
        }
    }

    /// <summary>
    /// A slow ball on its way (Return To Sender): it flies its arc to the planter; a hand can take it out of the air, and a fist
    /// or a thing held sends it back. Afterwards it's only a ball to throw.
    /// </summary>
    [DisallowMultipleComponent]
    public class SlowBall : MonoBehaviour
    {
        /// <summary>It reached the end of its way, unhindered.</summary>
        public Action<SlowBall> Arrived;
        /// <summary>The player struck it out of its way (not: caught it).</summary>
        public Action<SlowBall> Struck;
        /// <summary>A hand took it out of the air.</summary>
        public Action<SlowBall> Caught;

        public bool Flying { get; private set; }
        /// <summary>A hand had it.</summary>
        public bool Taken { get; private set; }
        public int Mark { get; set; }
        public XRGrabInteractable Grab { get; private set; }
        public Rigidbody Body { get; private set; }
        /// <summary>When it was last held or flew.</summary>
        public float BusyAt { get; private set; }

        private Vector3 from, over, to;
        private float seconds, at, drag;
        private Collider[] through, own;

        public static SlowBall Make(GameObject looks, Transform parent, Vector3 from, float size)
        {
            return Ride(LooseProp.Make("Slow Ball", looks, parent, from, size, true).gameObject);
        }

        /// <summary>A thing that can be picked up (the game's own pumpkin or snowball) made one.</summary>
        public static SlowBall Ride(GameObject thing)
        {
            if (thing == null || !thing.TryGetComponent(out XRGrabInteractable grab) || !thing.TryGetComponent(out Rigidbody body)) return null;
            var made = thing.AddComponent<SlowBall>();
            made.Grab = grab;
            made.Body = body;
            made.drag = body.linearDamping;
            made.BusyAt = Time.time;
            grab.selectEntered.AddListener(_ => made.OnTaken());
            grab.selectExited.AddListener(_ => made.BusyAt = Time.time);
            return made;
        }

        /// <summary>It flies through these (who threw it), until it's answered or down.</summary>
        public void PassThrough(Collider[] these)
        {
            own = GetComponentsInChildren<Collider>();
            through = these;
            Pass(true);
        }

        private void Pass(bool on)
        {
            if (through == null) return;
            foreach (var a in own)
                foreach (var b in through)
                    if (a != null && b != null && a != b) Physics.IgnoreCollision(a, b, on);
            if (!on) through = null;
        }

        /// <summary>Off along an arc, over Over Seconds.</summary>
        public void Fly(Vector3 end, float overSeconds, float arc)
        {
            from = transform.position;
            to = end;
            over = (from + to) * 0.5f + Vector3.up * arc;
            seconds = Mathf.Max(0.2f, overSeconds);
            at = 0f;
            Flying = true;
            Body.useGravity = false;
            Body.linearDamping = 0f;
        }

        private void OnTaken()
        {
            bool flew = Flying;
            Taken = true;
            BusyAt = Time.time;
            Drop();
            if (flew) Caught?.Invoke(this);
        }

        private void Drop()
        {
            Flying = false;
            if (Body == null) return;
            Body.useGravity = true;
            Body.linearDamping = drag;
            Pass(false);
        }

        private void FixedUpdate()
        {
            if (!Flying) return;
            BusyAt = Time.time;
            at += Time.fixedDeltaTime / seconds;
            float t = Mathf.Clamp01(at);
            var want = Vector3.Lerp(Vector3.Lerp(from, over, t), Vector3.Lerp(over, to, t), t);
            Body.linearVelocity = Vector3.ClampMagnitude((want - Body.position) / Time.fixedDeltaTime, 12f);
            Body.angularVelocity = new Vector3(2f, 3f, 0f);
            // Any hand near it stops it: no need to hit hard, or to hit at all.
            foreach (var fist in Fist.All)
                if (fist != null && fist.isActiveAndEnabled && !fist.IsHolding && fist.HandVelocity.magnitude > 0.8f && (fist.Knuckles - Body.position).magnitude < 0.2f)
                {
                    Hit();
                    return;
                }
            if (t < 1f) return;
            Drop();
            Body.linearVelocity *= 0.2f;
            Arrived?.Invoke(this);
        }

        private void OnCollisionEnter(Collision c)
        {
            if (Flying && HeldThings.ByPlayer(c)) Hit();
        }

        private void Hit()
        {
            Drop();
            Struck?.Invoke(this);
        }
    }

    /// <summary>
    /// Flat signs made of light: a star, a diamond, a ring (Return To Sender's seals and their balls), on a material that adds
    /// light. Told apart by their shape, not their colour.
    /// </summary>
    public static class LightSign
    {
        public enum Shape { Star, Diamond, Ring }

        private static readonly Dictionary<Shape, Mesh> meshes = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => meshes.Clear();

        public static MeshRenderer Make(Shape shape, Transform parent, Material light, float size)
        {
            var go = new GameObject("Sign " + shape);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = MeshOf(shape);
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterial = light;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            return look;
        }

        // Seen from both sides, one metre across: the sign filled, and a thin line of light round it.
        private static Mesh MeshOf(Shape shape)
        {
            if (meshes.TryGetValue(shape, out var made) && made != null) return made;
            var outline = new List<Vector2>();
            if (shape == Shape.Star)
                for (int i = 0; i < 10; i++) outline.Add(Way(i * 36f) * (i % 2 == 0 ? 0.5f : 0.22f));
            else if (shape == Shape.Diamond)
                outline.AddRange(new[] { new Vector2(0f, 0.5f), new Vector2(0.3f, 0f), new Vector2(0f, -0.5f), new Vector2(-0.3f, 0f) });
            else
                for (int i = 0; i < 24; i++) outline.Add(Way(i * 15f) * 0.45f);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            // (The ring is hollow; the others shine from their middle out.)
            float inner = shape == Shape.Ring ? 0.62f : 0f;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
                Quad(a * inner, b * inner, b, a);
            }
            made = new Mesh { name = "Light Sign " + shape };
            made.SetVertices(v);
            made.SetUVs(0, uv);
            var white = new Color[v.Count];
            for (int i = 0; i < white.Length; i++) white[i] = Color.white;
            made.colors = white;
            made.SetTriangles(tris, 0);
            made.RecalculateNormals();
            made.RecalculateBounds();
            return meshes[shape] = made;

            void Quad(Vector2 p, Vector2 q, Vector2 r, Vector2 s)
            {
                for (int side = 0; side < 2; side++)
                {
                    int n = v.Count;
                    foreach (var at in new[] { p, q, r, s })
                    {
                        v.Add(at);
                        uv.Add(new Vector2(0.5f, 0.5f));
                    }
                    tris.AddRange(side == 0 ? new[] { n, n + 1, n + 2, n, n + 2, n + 3 } : new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
                }
            }
        }

        private static Vector2 Way(float degrees) => new(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));
    }
}
