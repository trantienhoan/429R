using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The Spitter Box's look while it's awake (user, 2026-12-22: "animate visual children separately from physics roots"): a
    /// stand-in under the box, made the first time it wakes, from the box's own broken model (Pieces: a body and a lid, or two
    /// halves) in the box's own material, with two glowing eyes in the gap. The box's own renderer is off meanwhile. It hops,
    /// squashes, stretches and opens; nothing with a collider ever moves. The glow goes through a Material Property Block.
    /// </summary>
    public partial class SpitterBox
    {
        /// <summary>A piece of its look: the body, a lid (it opens towards the player), or half of a box that opens in two.</summary>
        public enum PieceKind { Body, Lid, Half }

        [System.Serializable]
        public struct Piece
        {
            public Mesh mesh;
            [Tooltip("Where it sits on the closed box.")]
            public Vector3 position;
            [Tooltip("Its middle and size, from Position.")]
            public Bounds bounds;
            public PieceKind kind;
        }

        [Tooltip("Its look while awake: the box's broken model, put together. The setup menu fills it in. Empty: its own mesh " +
                 "in one piece (it can't open).")]
        [SerializeField] private Piece[] pieces = System.Array.Empty<Piece>();

        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static Mesh ball;

        private Transform model;
        private Transform[] parts;
        private MeshRenderer[] partLooks;
        private Transform eyeLeft, eyeRight;
        private MeshRenderer eyeLeftLook, eyeRightLook;
        private Transform pupilLeft, pupilRight;
        private MeshRenderer pupilLeftLook, pupilRightLook;
        private MaterialPropertyBlock block;
        private Color plainGlow;
        private bool showing;

        private void FaceThePlayer()
        {
            var head = SlimeKit.Head;
            if (head == null) return;
            var way = Vector3.ProjectOnPlane(body.worldCenterOfMass - head.position, Vector3.up);
            if (way.sqrMagnitude > 0.0001f) away = way.normalized;
        }

        private void ShowLook()
        {
            if (look == null) return;
            if (model == null) MakeLook();
            showing = true;
            look.enabled = false;
            model.gameObject.SetActive(true);
            Pose();
        }

        private void HideLook()
        {
            if (!showing) return;
            showing = false;
            if (look != null) look.enabled = true;
            if (model != null) model.gameObject.SetActive(false);
        }

        private void MakeLook()
        {
            block = new MaterialPropertyBlock();
            var material = look.sharedMaterial;
            plainGlow = material != null && material.HasProperty(EmissionColor) ? material.GetColor(EmissionColor) : Color.black;
            model = Child("Spitter Look", look.transform);
            if (pieces == null || pieces.Length == 0)
            {
                var mesh = look.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                pieces = new[] { new Piece { mesh = mesh, kind = PieceKind.Body, bounds = mesh != null ? mesh.bounds : default } };
            }
            parts = new Transform[pieces.Length];
            partLooks = new MeshRenderer[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                parts[i] = Child("Part", model);
                partLooks[i] = Show(parts[i], pieces[i].mesh, material);
            }
            if (settings.eyeMaterial == null) return;
            if (ball == null) ball = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            eyeLeft = Child("Eye", model);
            eyeRight = Child("Eye", model);
            eyeLeftLook = Show(eyeLeft, ball, settings.eyeMaterial);
            eyeRightLook = Show(eyeRight, ball, settings.eyeMaterial);
            block.SetColor(EmissionColor, settings.eyeGlow);
            eyeLeftLook.SetPropertyBlock(block);
            eyeRightLook.SetPropertyBlock(block);
            // The pupils: the same material, all dark.
            pupilLeft = Child("Pupil", model);
            pupilRight = Child("Pupil", model);
            pupilLeftLook = Show(pupilLeft, ball, settings.eyeMaterial);
            pupilRightLook = Show(pupilRight, ball, settings.eyeMaterial);
            block.SetColor(BaseColor, settings.pupilColour);
            block.SetColor(EmissionColor, Color.black);
            pupilLeftLook.SetPropertyBlock(block);
            pupilRightLook.SetPropertyBlock(block);
            block.Clear();
        }

        private void OnDestroy()
        {
            if (model != null) Destroy(model.gameObject);
        }

        private Transform Child(string called, Transform under)
        {
            var go = new GameObject(called) { layer = gameObject.layer };
            go.transform.SetParent(under, false);
            return go.transform;
        }

        private MeshRenderer Show(Transform on, Mesh mesh, Material material)
        {
            on.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = on.gameObject.AddComponent<MeshRenderer>();
            shown.sharedMaterial = material;
            shown.shadowCastingMode = look.shadowCastingMode;
            return shown;
        }

        // Every frame while it's awake: how tall, how high, how far open and how wide-eyed it is now.
        private void Pose()
        {
            if (!showing) return;
            float t = stateFor > 0f ? Mathf.Clamp01((Time.time - stateAt) / stateFor) : 1f;
            float tall = 1f, hop = 0f, back = 0f, shake = 0f, open = 0f, eyes = 0f, lids = 1f, glow = 1f;
            switch (state)
            {
                case State.Awakening:
                    shake = Mathf.Sin(Time.time * 48f) * 4f * (1f - t * 0.6f);
                    hop = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * settings.wakeHop;
                    tall = 1f + Mathf.Sin(t * Mathf.PI * 4f) * 0.05f;
                    glow = t;
                    break;
                case State.Preparing:
                    tall = Mathf.Lerp(1f, settings.squash, Smooth(t));
                    open = Mathf.Lerp(fired > 0 ? 0.35f : 0f, 0.65f, Smooth(Mathf.Clamp01(t * 1.8f)));
                    eyes = fired > 0 ? 1f : Pop(Mathf.Clamp01((t - 0.15f) * 2.2f));
                    shake = t > 0.6f ? Mathf.Sin(Time.time * 60f) * 1.5f : 0f;
                    break;
                case State.Spitting:
                    tall = Mathf.Lerp(settings.squash, settings.stretch, Smooth(Mathf.Clamp01(t * 2f)));
                    open = 1f;
                    eyes = 1f;
                    lids = 1.25f;
                    back = Mathf.Sin(t * Mathf.PI * 0.5f) * settings.recoil;
                    hop = back * 0.6f;
                    break;
                case State.Recovering:
                    tall = 1f + (settings.stretch - 1f) * Mathf.Cos(t * Mathf.PI * 3f) * (1f - t) * (1f - t);
                    open = Mathf.Lerp(1f, 0.35f, Smooth(t));
                    eyes = 1f;
                    lids = Mathf.Lerp(1.25f, 0.6f, t) * Blink(t, 0.45f, 0.25f);
                    back = (1f - Smooth(t)) * settings.recoil;
                    hop = Mathf.Max(0f, 1f - t * 3f) * settings.recoil * 0.6f;
                    break;
                case State.Reloading:
                    // Tired: half shut eyes, breathing.
                    tall = 1f + Mathf.Sin(Time.time * 5f) * 0.02f;
                    open = 0.35f;
                    eyes = 1f;
                    lids = 0.6f * Blink(Mathf.Repeat(Time.time * 0.9f, 1f), 0.5f, 0.12f);
                    glow = 0.5f;
                    break;
                case State.Exhausted:
                    // Two little coughs, then the eyes go out and the lid falls shut.
                    float cough = t < 0.6f ? Mathf.Abs(Mathf.Sin(t / 0.6f * Mathf.PI * 2f)) : 0f;
                    tall = 1f - cough * 0.12f;
                    open = Mathf.Max(cough * 0.5f, 0.35f * (1f - Smooth(Mathf.Clamp01((t - 0.5f) * 2f))));
                    eyes = 1f - Smooth(Mathf.Clamp01((t - 0.4f) * 2.2f));
                    lids = 0.4f;
                    glow = 0.5f * (1f - t);
                    break;
            }
            Place(tall, hop, back, shake, open, eyes, lids);
            Glow(glow);
        }

        private void Place(float tall, float hop, float back, float shake, float open, float eyes, float lids)
        {
            var root = look.transform;
            // Flat and wide, tall and thin: about the same room. Its foot (the box's own origin) stays where it is.
            float wide = 1f / Mathf.Sqrt(Mathf.Max(0.2f, tall));
            var awayHere = root.InverseTransformDirection(away);
            awayHere.y = 0f;
            awayHere = awayHere.sqrMagnitude > 0.0001f ? awayHere.normalized : Vector3.forward;
            model.localScale = new Vector3(wide, tall, wide);
            model.localPosition = root.InverseTransformVector(Vector3.up * hop + away * back);
            model.localRotation = Quaternion.AngleAxis(shake, awayHere);

            // The side the player is on: one of the box's four.
            bool alongX = Mathf.Abs(awayHere.x) > Mathf.Abs(awayHere.z);
            var backSide = alongX ? new Vector3(Mathf.Sign(awayHere.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(awayHere.z));
            float rim = 0f, reach = 0.1f;
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = pieces[i];
                var box = piece.bounds;
                var centre = piece.position + box.center;
                var hinge = Vector3.zero;
                var turn = Quaternion.identity;
                if (piece.kind == PieceKind.Lid)
                {
                    // Hinged on the side away from the player, so it gapes at them.
                    hinge = centre + Vector3.Scale(backSide, box.extents) + Vector3.down * box.extents.y;
                    turn = Quaternion.AngleAxis(-settings.lidAngle * open, Vector3.Cross(backSide, Vector3.up));
                }
                else if (piece.kind == PieceKind.Half)
                {
                    // The two halves lean apart on their outer bottom edges.
                    float side = Mathf.Sign(centre.x);
                    hinge = centre + new Vector3(side * box.extents.x, -box.extents.y, 0f);
                    turn = Quaternion.AngleAxis(-side * settings.lidAngle * 0.35f * open, Vector3.forward);
                }
                parts[i].localRotation = turn;
                parts[i].localPosition = hinge + turn * (piece.position - hinge);
                if (piece.kind == PieceKind.Lid) continue;
                rim = Mathf.Max(rim, centre.y + box.extents.y);
                // (The middle of the box is over its origin: a half reaches from there out to its far side.)
                reach = Mathf.Max(reach, alongX ? Mathf.Abs(centre.x) + box.extents.x : box.extents.z);
            }

            if (eyeLeft == null) return;
            bool seen = eyes > 0.02f;
            eyeLeftLook.enabled = eyeRightLook.enabled = pupilLeftLook.enabled = pupilRightLook.enabled = seen;
            if (!seen) return;
            // In the gap on the player's side, peeking over the rim. The same size on every box, whatever its scale.
            var scale = root.lossyScale;
            float size = settings.eyeSize * eyes;
            var at = -backSide * (reach * 0.8f) + Vector3.up * (rim + settings.eyeSize * 0.35f / Mathf.Max(0.01f, scale.y));
            var apart = Vector3.Cross(Vector3.up, backSide) * (settings.eyeSize * 0.8f / Mathf.Max(0.01f, alongX ? scale.z : scale.x));
            var eye = new Vector3(size * (alongX ? 0.45f : 0.85f) / Mathf.Max(0.01f, scale.x),
                size * 1.25f * lids / Mathf.Max(0.01f, scale.y),
                size * (alongX ? 0.85f : 0.45f) / Mathf.Max(0.01f, scale.z));
            eyeLeft.localPosition = at - apart;
            eyeRight.localPosition = at + apart;
            eyeLeft.localScale = eyeRight.localScale = eye;
            // A little cross-eyed, on the front of each eye.
            var front = -backSide * (0.5f * (alongX ? eye.x : eye.z)) - Vector3.up * (eye.y * 0.05f);
            pupilLeft.localPosition = eyeLeft.localPosition + front + apart * 0.14f;
            pupilRight.localPosition = eyeRight.localPosition + front - apart * 0.14f;
            pupilLeft.localScale = pupilRight.localScale = Vector3.Scale(eye, alongX ? new Vector3(0.3f, 0.5f, 0.45f) : new Vector3(0.45f, 0.5f, 0.3f));
        }

        private void Glow(float amount)
        {
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * settings.glowPulse * 2f * Mathf.PI);
            block.SetColor(EmissionColor, Color.Lerp(plainGlow, settings.glowColour, amount * pulse));
            foreach (var part in partLooks) part.SetPropertyBlock(block);
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        // 0 to 1 with a little overshoot.
        private static float Pop(float t) => 1f - (1f - t) * (1f - t) + 0.35f * Mathf.Sin(t * Mathf.PI);

        // 1, but nearly shut for a moment around At.
        private static float Blink(float t, float at, float wide) => 0.1f + 0.9f * Mathf.Clamp01(Mathf.Abs(t - at) * 2f / wide);

        // On the box, so it goes with it. Muffled: only what's under that many Hz comes out.
        private void Sound(AudioClip[] clips, float volume, Vector2 pitch, float muffled)
        {
            var source = SlimeKit.PlayOn(clips, transform, volume, pitch);
            if (source != null && muffled > 0f) source.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = muffled;
        }
    }
}
