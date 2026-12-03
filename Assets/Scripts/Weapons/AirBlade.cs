using System.Collections.Generic;
using Game.Combat;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// The glowing crescent a hard swing of the legendary sword throws (Sword Air Blade; user 2026-12-03: "when the sword
    /// get swung, a air blade come out"). It flies straight along the swing for Fly Seconds, hurts the first thing it
    /// hits like a thrown thing (Weapon Power: counts as the player's hit), bursts green there and is gone. It fades at
    /// the end of its flight. It never hits the player or the sword that threw it. Made in code by Sword Air Blade.
    /// </summary>
    [DisallowMultipleComponent]
    public class AirBlade : MonoBehaviour
    {
        private const int ArcPoints = 13;
        private const int MaxPieces = 7;
        private const float FadeShare = 0.35f;
        private const float PlayerSearchRadius = 2.5f;

        private static readonly Collider[] nearby = new Collider[64];

        private LineRenderer line;
        private Rigidbody body;
        private readonly List<Collider> pieces = new();
        private float born, life, width;
        private GameObject burst;
        private AudioClip hitSound;
        private float hitVolume;
        private bool stopPending, done;
        private Vector3 flyVelocity;
        private bool restoreVelocity;
        private static readonly List<Collider> fistColliders = new();

        /// <summary>
        /// Throws one: its middle at 'at', flying along 'forward' at 'speed' for 'seconds'; the crescent lies across 'side'
        /// (the blade's length), bulging forward, 'radius' wide each way.
        /// </summary>
        public static AirBlade Throw(Vector3 at, Vector3 forward, Vector3 side, float radius, float lineWidth, float speed,
                                     float seconds, Material material, float power, float damage, GameObject hitBurst,
                                     AudioClip hit, float volume, IEnumerable<Collider> ignore)
        {
            forward.Normalize();
            side = Vector3.ProjectOnPlane(side, forward);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(forward, Vector3.up);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(forward, Vector3.right);
            side.Normalize();

            var go = new GameObject("Air Blade");
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(forward, Vector3.Cross(forward, side)));
            go.tag = "Weapon";
            var blade = go.AddComponent<AirBlade>();
            blade.born = Time.time;
            blade.life = seconds;
            blade.width = lineWidth;
            blade.burst = hitBurst;
            blade.hitSound = hit;
            blade.hitVolume = volume;
            blade.Build(radius, lineWidth, material);

            var weapon = go.AddComponent<WeaponPower>();
            weapon.Power = power;
            weapon.Damage = damage;
            blade.IgnorePlayer();
            if (ignore != null)
            {
                foreach (var other in ignore)
                    if (other != null) foreach (var piece in blade.pieces) Physics.IgnoreCollision(piece, other);
            }
            blade.flyVelocity = forward * speed;
            blade.body.linearVelocity = blade.flyVelocity;
            return blade;
        }

        // The crescent in its own space: forward = +Z (the flight), side = +X; points from one tip round the front to the
        // other. A line thick in the middle and thin at the tips, and capsules along it.
        private void Build(float radius, float lineWidth, Material material)
        {
            var points = new Vector3[ArcPoints];
            for (int i = 0; i < ArcPoints; i++)
            {
                float a = Mathf.Lerp(-70f, 70f, i / (ArcPoints - 1f)) * Mathf.Deg2Rad;
                points[i] = new Vector3(Mathf.Sin(a) * radius, 0f, (Mathf.Cos(a) - 0.6f) * radius * 0.55f);
            }
            line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = ArcPoints;
            line.SetPositions(points);
            line.widthMultiplier = lineWidth;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.1f));
            line.numCapVertices = 3;
            line.numCornerVertices = 2;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            if (material != null) line.sharedMaterial = material;
            line.startColor = line.endColor = Color.white;

            int count = MaxPieces;
            for (int i = 0; i < count; i++)
            {
                int a = Mathf.RoundToInt(i * (ArcPoints - 1f) / count);
                int b = Mathf.RoundToInt((i + 1) * (ArcPoints - 1f) / count);
                AddPiece(points[a], points[b], Mathf.Max(lineWidth * 0.6f, 0.03f));
            }

            body = gameObject.AddComponent<Rigidbody>();
            body.mass = 0.3f;
            body.useGravity = false;
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void AddPiece(Vector3 a, Vector3 b, float radius)
        {
            var go = new GameObject("Piece");
            go.transform.SetParent(transform, false);
            go.layer = gameObject.layer;
            var axis = b - a;
            go.transform.localPosition = (a + b) * 0.5f;
            if (axis.sqrMagnitude > 1e-8f) go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = radius;
            capsule.height = axis.magnitude + radius * 2f;
            pieces.Add(capsule);
        }

        // The player's body, hands, fists and other air blades never stop it.
        private void IgnorePlayer()
        {
            fistColliders.Clear();
            Fist.CollidersOfAllFists(fistColliders);
            foreach (var other in fistColliders)
                if (other != null) foreach (var piece in pieces) Physics.IgnoreCollision(piece, other);
            var eyes = Camera.main;
            if (eyes == null) return;
            int count = Physics.OverlapSphereNonAlloc(eyes.transform.position, PlayerSearchRadius, nearby, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var other = nearby[i];
                if (other == null) continue;
                var otherBody = other.attachedRigidbody;
                bool player = other.GetComponentInParent<XROrigin>() != null || (otherBody != null && Fist.IsFistBall(otherBody)) ||
                              other.GetComponentInParent<AirBlade>() != null ||
                              (otherBody != null && otherBody.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(out var held) && held.isSelected);
                if (!player) continue;
                foreach (var piece in pieces) Physics.IgnoreCollision(piece, other);
            }
        }

        private void Update()
        {
            if (done) return;
            float age = Time.time - born;
            if (age >= life)
            {
                done = true;
                Destroy(gameObject);
                return;
            }
            // Fades over the last part of its flight (thinner and fainter).
            float left = Mathf.Clamp01((life - age) / (life * FadeShare));
            line.widthMultiplier = width * (0.5f + 0.5f * left);
            line.startColor = line.endColor = new Color(1f, 1f, 1f, left);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (done || stopPending) return;
            // A fist, the player or a held thing that came along after the throw: fly on through it.
            var other = collision.collider;
            if (other != null && (Fist.IsFistBall(other) || other.GetComponentInParent<XROrigin>() != null ||
                                  (collision.rigidbody != null && collision.rigidbody.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(out var held) && held.isSelected)))
            {
                foreach (var piece in pieces) Physics.IgnoreCollision(piece, other);
                restoreVelocity = true;
                return;
            }
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            if (burst != null) EffectPool.Play(burst, at, 1.2f);
            if (hitSound != null) AudioSource.PlayClipAtPoint(hitSound, at, hitVolume);
            // Stopped on the next physics step, so what it hit still hears about the hit.
            stopPending = true;
        }

        private void FixedUpdate()
        {
            if (restoreVelocity && !stopPending && !done && body != null)
            {
                restoreVelocity = false;
                body.linearVelocity = flyVelocity;
            }
            if (!stopPending || done) return;
            done = true;
            foreach (var piece in pieces) piece.enabled = false;
            if (body != null) body.isKinematic = true;
            if (line != null) line.enabled = false;
            Destroy(gameObject, 0.5f);
        }
    }
}
