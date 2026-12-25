using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A glowing shape painted in the air by a fully charged fairy finger (Fairy Hand; user, 2026-12-03: "draw thing on
    /// air and that drawed shape will stay on air for a few seconds before disappears, hit that drawed shape with a punch
    /// will turn that shape into a projectile"). While it's drawn it follows the fingertip (Add) up to Ink metres; once
    /// finished it floats where it is for Shape Seconds, fading at the end. A fist (either hand) moving at Punch Speed
    /// or more that touches it sends it flying as one piece, along the punch, at Fly Speed: it hurts what it hits like a
    /// thrown thing (Weapon Power, Damage by its length) and bursts green on the first thing it hits, or goes out after
    /// Fly Seconds. It never hits the player. Numbers: Fairy Hands Settings.
    /// </summary>
    [DisallowMultipleComponent]
    public class FairyShape : MonoBehaviour
    {
        // Pieces (capsules) a flying shape is made of, at most, and how long one is.
        private const int MaxPieces = 12;
        private const float PieceLength = 0.12f;
        // Its end fades over this many seconds.
        private const float FadeSeconds = 0.6f;
        // The player's own parts are looked for this far around the eyes.
        private const float PlayerSearchRadius = 2.5f;
        // How much farther than the fist ball and the line's own width a punch still counts, in metres.
        private const float PunchSlack = 0.03f;

        // A stroke too short to punch goes out this quickly.
        private const float ShortFadeSeconds = 0.25f;
        // The glint: how long it takes along the line, how long a rest between two, how much of the line it covers.
        private const float GlintSeconds = 0.45f;
        private const float GlintRest = 0.55f;
        private const float GlintShare = 0.16f;
        private const int GlintPoints = 6;

        private enum State { Drawing, Floating, Flying, Fading, Done }

        private static readonly Collider[] nearby = new Collider[64];

        private FairyHandsSettings settings;
        private LineRenderer line;
        private readonly List<Vector3> points = new();
        private readonly List<Collider> pieces = new();
        private float length;
        private State state;
        private float since;
        private Rigidbody body;
        private bool stopPending;
        private Vector3 flyVelocity;
        private bool restoreVelocity;
        private static readonly List<Collider> fistColliders = new();
        private LineRenderer glint;
        // When the glint started its first run, or -1 while the line is too short to punch.
        private float glintFrom = -1f;
        // The tail's fade, shared by every shape (set again each frame it's used).
        private static readonly Gradient tail = new();
        private static readonly Gradient whole = new();
        private static readonly GradientColorKey[] tailColour = { new(Color.white, 0f), new(Color.white, 1f) };
        private static readonly GradientAlphaKey[] tailAlpha = { new(0f, 0f), new(0f, 0f), new(1f, 1f), new(1f, 1f) };

        /// <summary>A finished shape was punched away.</summary>
        public static event System.Action Punched;

        /// <summary>A shape long enough to punch was finished (false), or went out with nobody punching it (true).</summary>
        public static event System.Action<bool> Drawn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Punched = null;
            Drawn = null;
        }

        /// <summary>What it would hurt now without Seed Power: 0 while it's too short to punch.</summary>
        public int Worth => settings != null && length >= settings.MinShapeLength ? settings.ShapeDamage(length) : 0;

        /// <summary>How much more line it may still take, in metres.</summary>
        public float InkLeft => settings != null ? settings.Ink - length : 0f;

        /// <summary>A new shape, its first point at 'at' (world space).</summary>
        public static FairyShape Begin(Vector3 at, FairyHandsSettings settings)
        {
            var go = new GameObject("Fairy Shape");
            go.transform.SetPositionAndRotation(at, Quaternion.identity);
            var shape = go.AddComponent<FairyShape>();
            shape.settings = settings;
            shape.MakeLine();
            shape.points.Add(Vector3.zero);
            shape.line.positionCount = 1;
            shape.line.SetPosition(0, Vector3.zero);
            return shape;
        }

        /// <summary>While it's drawn: the fingertip is at 'world' now (a point is added once it has moved far enough).</summary>
        public void Add(Vector3 world)
        {
            if (state != State.Drawing || settings == null) return;
            var point = transform.InverseTransformPoint(world);
            var last = points[points.Count - 1];
            float step = (point - last).magnitude;
            if (step < settings.PointSpacing) return;
            float left = settings.Ink - length;
            if (left <= 0f) return;
            if (step > left)
            {
                point = last + (point - last) * (left / step);
                step = left;
            }
            points.Add(point);
            length += step;
            line.positionCount = points.Count;
            line.SetPosition(points.Count - 1, point);
        }

        /// <summary>Drawing's over: it floats for Shape Seconds (or is dropped if it's too short).</summary>
        public void Finish()
        {
            if (state != State.Drawing) return;
            since = Time.time;
            if (length < settings.MinShapeLength)
            {
                // Too short: it goes out quietly.
                var looks = HandsFeedbackSettings.I;
                bool quiet = looks != null && looks.drawingTail && points.Count > 1;
                state = quiet ? State.Fading : State.Done;
                if (!quiet) Destroy(gameObject);
                return;
            }
            state = State.Floating;
            Drawn?.Invoke(false);
        }

        private void MakeLine()
        {
            line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.widthMultiplier = settings.LineWidth;
            line.numCapVertices = 4;
            line.numCornerVertices = 3;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            if (settings.LineMaterial != null) line.sharedMaterial = settings.LineMaterial;
            line.startColor = line.endColor = Color.white;
        }

        // A white glint runs along a line that can be punched: once as it gets long enough, then again and again while it
        // floats. A short bright piece on top of the line, nothing that can be hit.
        private void Glint()
        {
            var looks = HandsFeedbackSettings.I;
            bool usable = (state == State.Drawing || state == State.Floating) && length >= settings.MinShapeLength;
            float at = -1f;
            if (looks != null && looks.drawingGlint && usable)
            {
                if (glintFrom < 0f) glintFrom = Time.time;
                float age = Time.time - glintFrom;
                if (state == State.Floating) age = Mathf.Repeat(Time.time - since, GlintSeconds + GlintRest);
                if (age < GlintSeconds) at = age / GlintSeconds;
                // None on the way out.
                if (state == State.Floating && Time.time - since > settings.ShapeSeconds - FadeSeconds) at = -1f;
            }
            if (at < 0f)
            {
                if (glint != null && glint.enabled) glint.enabled = false;
                return;
            }
            if (glint == null)
            {
                glint = looks.MakeLine("Glint", transform, settings.LineWidth * 0.75f);
                glint.positionCount = GlintPoints;
                glint.widthCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0.3f));
            }
            glint.enabled = true;
            float covers = length * GlintShare, start = at * (length + covers) - covers;
            for (int i = 0; i < GlintPoints; i++)
                glint.SetPosition(i, Along(Mathf.Clamp(start + covers * i / (GlintPoints - 1), 0f, length)));
        }

        // The point this many metres along the line (its own space).
        private Vector3 Along(float metres)
        {
            for (int i = 1; i < points.Count; i++)
            {
                float step = (points[i] - points[i - 1]).magnitude;
                if (metres <= step && step > 0f) return Vector3.Lerp(points[i - 1], points[i], metres / step);
                metres -= step;
            }
            return points[points.Count - 1];
        }

        private void Update()
        {
            Glint();
            switch (state)
            {
                case State.Fading:
                    float gone = Time.time - since;
                    line.startColor = line.endColor = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - gone / ShortFadeSeconds));
                    if (gone < ShortFadeSeconds) break;
                    state = State.Done;
                    Destroy(gameObject);
                    break;
                case State.Floating:
                    float age = Time.time - since;
                    if (!Tail(age)) Fade(age, settings.ShapeSeconds);
                    if (age >= settings.ShapeSeconds)
                    {
                        state = State.Done;
                        Drawn?.Invoke(true);
                        Destroy(gameObject);
                        return;
                    }
                    WatchPunches();
                    break;
                case State.Flying:
                    float flown = Time.time - since;
                    Fade(flown, settings.FlySeconds);
                    if (flown >= settings.FlySeconds)
                    {
                        state = State.Done;
                        Destroy(gameObject);
                    }
                    break;
            }
        }

        // Floating, its last Fade Seconds: it goes out from where it was started to where it ended. False: not with this look.
        private bool Tail(float age)
        {
            var looks = HandsFeedbackSettings.I;
            if (looks == null || !looks.drawingTail) return false;
            float left = Mathf.Clamp01((settings.ShapeSeconds - age) / FadeSeconds);
            if (left >= 1f) return true;
            const float soft = 0.25f;
            float edge = (1f - left) * (1f + soft);
            // (Its start is out at 'edge - soft' along the line, still whole from 'edge' on.)
            tailAlpha[2] = new GradientAlphaKey(edge <= 1f ? 1f : Mathf.Clamp01((1f - edge + soft) / soft), Mathf.Clamp01(edge));
            tailAlpha[0] = new GradientAlphaKey(edge >= soft ? 0f : 1f - edge / soft, 0f);
            tailAlpha[1] = new GradientAlphaKey(tailAlpha[0].alpha, Mathf.Clamp01(edge - soft));
            tailAlpha[3] = new GradientAlphaKey(tailAlpha[2].alpha, 1f);
            tail.SetKeys(tailColour, tailAlpha);
            line.colorGradient = tail;
            return true;
        }

        // Thinner and fainter over the last Fade Seconds of its life.
        private void Fade(float age, float life)
        {
            float left = Mathf.Clamp01((life - age) / FadeSeconds);
            line.widthMultiplier = settings.LineWidth * (0.4f + 0.6f * left);
            var colour = new Color(1f, 1f, 1f, left);
            line.startColor = line.endColor = colour;
        }

        // A closed fist moving fast enough that touches the line sends it flying.
        private void WatchPunches()
        {
            foreach (var fist in Fist.All)
            {
                if (fist == null || !fist.isActiveAndEnabled || !fist.IsFist) continue;
                var parent = fist.transform.parent;
                var velocity = parent != null ? parent.TransformDirection(fist.HandVelocity) : fist.HandVelocity;
                if (velocity.magnitude < settings.PunchSpeed) continue;
                if (Distance(fist.Knuckles) > fist.BallSize + settings.LineWidth * 0.5f + PunchSlack) continue;
                Launch(velocity.normalized);
                return;
            }
        }

        // From a world point to the nearest point of the line.
        private float Distance(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            if (points.Count == 1) return (p - points[0]).magnitude;
            float best = float.MaxValue;
            for (int i = 1; i < points.Count; i++)
            {
                var a = points[i - 1];
                var ab = points[i] - a;
                float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
            }
            return best;
        }

        private void Launch(Vector3 direction)
        {
            state = State.Flying;
            since = Time.time;
            Punched?.Invoke();
            // Whole again, if its tail was going out.
            line.colorGradient = whole;
            line.startColor = line.endColor = Color.white;
            line.widthMultiplier = settings.LineWidth;
            gameObject.tag = "Weapon";
            MakePieces();
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = 0.3f;
            body.useGravity = false;
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var weapon = gameObject.AddComponent<WeaponPower>();
            weapon.Power = settings.ShapePower;
            // Seed Power: +1 per seed piece picked up since the last HEE HEE (user 2026-12-04).
            weapon.Damage = settings.ShapeDamage(length, SeedPower.Level);
            IgnorePlayer();
            flyVelocity = direction * settings.FlySpeed;
            body.linearVelocity = flyVelocity;

            var sounds = settings.ShotSounds;
            if (sounds != null && sounds.Length > 0)
            {
                var clip = sounds[Random.Range(0, sounds.Length)];
                if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, settings.ShotVolume);
            }
        }

        // Capsules along the line, each covering an equal share of it.
        private void MakePieces()
        {
            int count = Mathf.Clamp(Mathf.CeilToInt(length / PieceLength), 1, MaxPieces);
            float share = length / count;
            float radius = Mathf.Max(settings.LineWidth, 0.02f);
            float walked = 0f, target = share;
            var start = points[0];
            for (int i = 1; i < points.Count; i++)
            {
                float step = (points[i] - points[i - 1]).magnitude;
                while (step > 0f && walked + step >= target - 1e-5f && pieces.Count < count)
                {
                    float t = Mathf.Clamp01((target - walked) / step);
                    var end = Vector3.Lerp(points[i - 1], points[i], t);
                    AddPiece(start, end, radius);
                    start = end;
                    target += share;
                }
                walked += step;
            }
            // The rest of the line (rounding can leave the last share short).
            if (pieces.Count < count) AddPiece(start, points[points.Count - 1], radius);
        }

        private void AddPiece(Vector3 a, Vector3 b, float radius)
        {
            var go = new GameObject("Piece");
            go.transform.SetParent(transform, false);
            var axis = b - a;
            go.transform.localPosition = (a + b) * 0.5f;
            if (axis.sqrMagnitude > 1e-8f) go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = radius;
            capsule.height = axis.magnitude + radius * 2f;
            pieces.Add(capsule);
        }

        // The player's body, hands and fists never stop it: every fist's ball and flying fists (also the ones waiting
        // switched off in their pool, which a nearby search can't find: a hard punch throws one right after the shape,
        // and it used to hit the shape and burst it at once), and the player's parts near the eyes.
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
                if (other.GetComponentInParent<XROrigin>() == null && (otherBody == null || !Fist.IsFistBall(otherBody))) continue;
                foreach (var piece in pieces) Physics.IgnoreCollision(piece, other);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (state != State.Flying || stopPending) return;
            // A fist (or flying fist) made after the launch, or a part of the player: fly on through it.
            var other = collision.collider;
            if (other != null && (Fist.IsFistBall(other) || other.GetComponentInParent<XROrigin>() != null ||
                                  (collision.rigidbody != null && collision.rigidbody.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(out var held) && held.isSelected)))
            {
                foreach (var piece in pieces) Physics.IgnoreCollision(piece, other);
                restoreVelocity = true;
                return;
            }
            var at = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            if (settings.Burst != null) EffectPool.Play(settings.Burst, at, 1.2f);
            if (settings.HitSound != null) AudioSource.PlayClipAtPoint(settings.HitSound, at, settings.HitVolume);
            // Stopped on the next physics step, so what it hit still hears about the hit.
            stopPending = true;
        }

        private void FixedUpdate()
        {
            if (restoreVelocity && !stopPending && state == State.Flying && body != null)
            {
                restoreVelocity = false;
                body.linearVelocity = flyVelocity;
            }
            if (!stopPending || state == State.Done) return;
            state = State.Done;
            foreach (var piece in pieces) piece.enabled = false;
            if (body != null) body.isKinematic = true;
            if (line != null) line.enabled = false;
            Destroy(gameObject, 0.5f);
        }
    }
}
