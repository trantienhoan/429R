using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// A drop for the rooftop's tree (The Last Garden, 2026-12-28): what a ball becomes in the warm bowl. It hops in to the
    /// Knight, waits at chest height for either hand, and waters the tree when it's thrown at it. Too late, or thrown past:
    /// it splashes and hurts nothing. It touches nothing on its way (it looks for the tree and the ground itself), so it can't
    /// push a bug, a hand or the Knight. Only its picture wobbles, never what a hand holds.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaterDrop : MonoBehaviour, IThrowAssistOptOut
    {
        public enum Step { Hopping, Waiting, Held, Thrown, Gone }

        public Step Now { get; private set; }
        /// <summary>Seconds left to use it.</summary>
        public float Left => Mathf.Max(0f, until - Time.time);
        public XRGrabInteractable Grab { get; private set; }
        /// <summary>It never turns towards an enemy in the air: it's for the tree.</summary>
        public bool OptOutOfThrowAssist => true;

        private LastGarden garden;
        private GardenSettings set;
        private Rigidbody body;
        private Transform look;
        private Vector3 from, to, over, last;
        private float hopSeconds, at, until, born;
        private bool reached;

        private static readonly RaycastHit[] hits = new RaycastHit[24];
        // A soft let-go (not a throw) leaves it waiting where it is.
        private const float Soft = 0.9f;

        public static WaterDrop Make(LastGarden garden, Vector3 at, Vector3 waits, bool forShow = false)
        {
            var set = GardenSettings.I;
            var go = new GameObject("Water Drop");
            // (Off while it's put together: the grab reads its collider as it wakes.)
            go.SetActive(false);
            go.transform.SetParent(garden.transform, false);
            go.transform.position = at;
            var drop = go.AddComponent<WaterDrop>();
            drop.garden = garden;
            drop.set = set;
            drop.look = DropShape.Look(go.transform, set.dropSize);
            if (!forShow)
            {
                var ball = go.AddComponent<SphereCollider>();
                ball.radius = set.dropSize * 0.95f;
                // Found by a hand, touched by nothing.
                ball.excludeLayers = ~0;
                drop.body = go.AddComponent<Rigidbody>();
                drop.body.mass = 1f;
                drop.body.useGravity = false;
                drop.body.linearDamping = 0f;
                drop.body.interpolation = RigidbodyInterpolation.Interpolate;
                var grab = drop.Grab = go.AddComponent<XRGrabInteractable>();
                grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
                grab.useDynamicAttach = true;
                grab.throwOnDetach = true;
                grab.throwVelocityScale = 1.4f;
                grab.forceGravityOnDetach = false;
                grab.trackScale = false;
                grab.retainTransformParent = false;
                grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
                grab.selectEntered.AddListener(drop.OnTaken);
                grab.selectExited.AddListener(drop.OnLetGo);
            }
            drop.from = at;
            drop.to = waits;
            float way = Vector3.Distance(at, waits);
            drop.over = (at + waits) * 0.5f + Vector3.up * Mathf.Min(1.1f, 0.35f + 0.18f * way);
            drop.hopSeconds = 0.4f + 0.12f * way;
            drop.until = Time.time + drop.hopSeconds + set.seconds;
            drop.born = Time.time;
            go.SetActive(true);
            return drop;
        }

        private void OnTaken(SelectEnterEventArgs args)
        {
            if (Now == Step.Gone) return;
            // Caught on its way: its time starts now.
            if (!reached) { reached = true; until = Time.time + set.seconds; }
            Now = Step.Held;
            garden.Took(this);
        }

        private void OnLetGo(SelectExitEventArgs args)
        {
            if (Now != Step.Held) return;
            Now = Step.Thrown;
            at = 0f;
            last = transform.position;
        }

        private void FixedUpdate()
        {
            if (Now == Step.Gone) return;
            float dt = Time.fixedDeltaTime;
            if (Now == Step.Hopping)
            {
                at += dt / hopSeconds;
                float t = Mathf.Clamp01(at);
                var next = Vector3.Lerp(Vector3.Lerp(from, over, t), Vector3.Lerp(over, to, t), t);
                if (body != null) body.linearVelocity = (next - body.position) / dt;
                else transform.position = next;
                if (t < 1f) return;
                if (body == null) { Finish(false); return; }
                reached = true;
                until = Time.time + set.seconds;
                Stay();
                return;
            }
            if (Now == Step.Thrown)
            {
                at += dt;
                // XRI gives it the throw's speed a moment after the hand opened.
                if (at <= dt * 2.5f) return;
                if (at <= dt * 3.5f && body.linearVelocity.magnitude < Soft && Time.time < until) { Stay(); return; }
                body.useGravity = false;
                body.linearVelocity += Physics.gravity * (0.75f * dt);
                Way(last, transform.position);
                last = transform.position;
            }
            if (Now != Step.Gone && Time.time > until + (Now == Step.Thrown ? set.grace : 0f)) Finish(true);
        }

        private void Stay()
        {
            Now = Step.Waiting;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        // What it flew through since the last step: the tree first, then ground and walls.
        private void Way(Vector3 a, Vector3 b)
        {
            var way = b - a;
            float far = way.magnitude;
            if (garden.Reaches(a, b)) { Water(); return; }
            if (far < 0.0001f) return;
            int n = Physics.SphereCastNonAlloc(a, set.dropSize * 0.5f, way / far, hits, far, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (garden.IsTree(c)) { Water(); return; }
                // Through bugs, balls, hands and the Knight; it ends on what stands still.
                if (c.attachedRigidbody != null || c is CharacterController || Game.Weapons.Blast.IsPlayer(c) || Fist.IsFistBall(c)) continue;
                Finish(true);
                return;
            }
        }

        private void Water()
        {
            if (Now == Step.Gone) return;
            Now = Step.Gone;
            garden.Watered(this, transform.position);
            End();
        }

        /// <summary>Over, without the tree: a splash that does nothing.</summary>
        public void Finish(bool splash)
        {
            if (Now == Step.Gone) return;
            Now = Step.Gone;
            if (splash)
            {
                set.Splash(transform.position, 0.6f);
                Game.Bonus.TrialSound.Play(set.splashSound, transform.position, 0.35f, 1.35f);
            }
            garden.Lost(this);
            End();
        }

        private void End()
        {
            LooseProp.LetGo(Grab);
            Destroy(gameObject);
        }

        private void LateUpdate()
        {
            if (look == null || Now == Step.Gone) return;
            // Its picture only: it pops up, bobs while it waits, and shivers faster and faster at the end.
            float age = Time.time - born;
            float pop = age < 0.28f ? Mathf.Lerp(0.3f, 1.12f, age / 0.28f) : Mathf.Lerp(1.12f, 1f, (age - 0.28f) / 0.14f);
            float wide = 1f, tall = 1f;
            var shift = Vector3.zero;
            if (Now == Step.Waiting) shift = Vector3.up * (0.018f * Mathf.Sin(Time.time * 3f));
            float left = Left;
            if (reached && left < set.wobble)
            {
                float late = 1f - left / Mathf.Max(0.01f, set.wobble);
                shiver += Time.deltaTime * Mathf.Lerp(9f, 30f, late);
                float s = Mathf.Sin(shiver) * Mathf.Lerp(0.06f, 0.2f, late);
                tall = 1f + s;
                wide = 1f - s * 0.6f;
            }
            else if (Now == Step.Hopping || Now == Step.Thrown) { tall = 1.12f; wide = 0.94f; }
            look.localScale = new Vector3(wide, tall, wide) * (pop * set.dropSize);
            look.position = transform.position + shift;
            look.rotation = Quaternion.identity;
        }

        private float shiver;
    }

    /// <summary>The drop's chunky shape: eight sides, a point, flat colours and one white glint.</summary>
    public static class DropShape
    {
        private static readonly Dictionary<bool, Mesh> made = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => made.Clear();

        /// <summary>Its picture under Parent, Size metres from its middle to its side.</summary>
        public static Transform Look(Transform parent, float size)
        {
            var go = new GameObject("Drop Look");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = Shape();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = GardenSettings.I.facets;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go.transform;
        }

        private static Mesh Shape()
        {
            bool winter = GardenSettings.Christmas;
            if (made.TryGetValue(winter, out var mesh) && mesh != null) return mesh;
            var set = GardenSettings.I;
            Color light = winter ? set.water1 : set.sap1, deep = winter ? set.water2 : set.sap2;
            const int Sides = 8;
            // Up its side: height and width, as shares of its size.
            var side = new[] { (-1f, 0f), (-0.82f, 0.56f), (-0.32f, 0.96f), (0.22f, 0.86f), (0.8f, 0.42f), (1.55f, 0f) };
            var points = new List<Vector3>();
            var colours = new List<Color32>();
            void Face(Vector3 a, Vector3 b, Vector3 c, Color32 colour)
            {
                points.Add(a); points.Add(b); points.Add(c);
                colours.Add(colour); colours.Add(colour); colours.Add(colour);
            }
            Vector3 On(int ring, int k)
            {
                float turn = (k + 0.5f * (ring % 2)) * 2f * Mathf.PI / Sides;
                return new Vector3(Mathf.Cos(turn) * side[ring].Item2, side[ring].Item1, Mathf.Sin(turn) * side[ring].Item2);
            }
            Color32 Paint(Vector3 a, Vector3 b, Vector3 c)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                float lit = Mathf.Clamp01(0.5f + 0.42f * n.y + 0.18f * n.x);
                var colour = Color.Lerp(deep, light, lit);
                colour.a = 0.8f;
                return colour;
            }
            for (int ring = 0; ring < side.Length - 1; ring++)
                for (int k = 0; k < Sides; k++)
                {
                    int odd = ring % 2;
                    Vector3 a = On(ring, k), b = On(ring, k + 1), c = On(ring + 1, k + odd), d = On(ring + 1, k + odd + 1);
                    if (ring < side.Length - 2) Face(a, c, b, Paint(a, c, b));
                    else Face(a, new Vector3(0f, side[ring + 1].Item1, 0f), b, Paint(a, new Vector3(0f, side[ring + 1].Item1, 0f), b));
                    if (ring > 0 && ring < side.Length - 2) Face(b, c, d, Paint(b, c, d));
                    else if (ring == 0) Face(b, c, d, Paint(b, c, d));
                }
            // The glint: two little white faces on each of two opposite sides, a touch proud of the skin.
            var white = new Color32(255, 255, 255, 255);
            foreach (float turn in new[] { 0.9f, 0.9f + Mathf.PI })
            {
                var outward = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                var across = new Vector3(-outward.z, 0f, outward.x);
                var mid = outward * 0.97f + Vector3.up * 0.2f;
                var up = (Vector3.up - outward * 0.32f).normalized;
                Vector3 p = mid - across * 0.13f, q = mid + across * 0.13f;
                Face(p - up * 0.12f, p + up * 0.26f, q + up * 0.2f, white);
                Face(p - up * 0.12f, q + up * 0.2f, q - up * 0.06f, white);
            }
            mesh = new Mesh { name = winter ? "Water Drop" : "Sap Drop" };
            mesh.SetVertices(points);
            mesh.SetColors(colours);
            var order = new int[points.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            mesh.SetTriangles(order, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            made[winter] = mesh;
            return mesh;
        }
    }
}
