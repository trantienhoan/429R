using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// A toy that breaks when it's hit hard enough and comes back whole at its home after a while: bottles, boxes, furniture.
    /// Nothing drops out of it and nobody is paid. The pieces are its own (made once, looks only: they fly and bounce by a few
    /// lines of maths, no bodies), so there is never more debris than one set each.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DreamToy))]
    public class DreamBreakable : MonoBehaviour, IDreamRestore
    {
        [Tooltip("The broken model (a child, off): each of its parts is a piece.")]
        public GameObject broken;
        [Tooltip("What's hidden while it's broken.")]
        public GameObject whole;
        [Tooltip("Hit at this speed or faster it breaks, in m/s.")]
        [Min(0.2f)] public float breakSpeed = 2.6f;
        [Tooltip("Whole again after this long, in seconds.")]
        [Min(0.5f)] public float backAfter = 7f;
        [Tooltip("The pieces shrink away after this long, in seconds.")]
        [Min(0.2f)] public float piecesSeconds = 2.6f;
        public AudioClip[] breakSounds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float breakVolume = 0.7f;
        public AudioClip[] backSounds = System.Array.Empty<AudioClip>();

        public bool IsBroken { get; private set; }
        public DreamToy Toy { get; private set; }
        public int Breaks { get; private set; }

        private Transform[] parts;
        private Vector3[] home, speed, size;
        private Quaternion[] homeTurn;
        private Vector3[] spin;
        private Collider[] solids;
        private float brokenAt, popAt = -1f, floor;
        private Vector3 full;

        private void Awake()
        {
            Toy = GetComponent<DreamToy>();
            solids = GetComponentsInChildren<Collider>();
            full = transform.localScale;
            if (broken != null) broken.SetActive(false);
        }

        private void OnEnable() => Toy.Knocked += OnKnock;
        private void OnDisable() => Toy.Knocked -= OnKnock;

        private void OnKnock(DreamToy _, Collision c)
        {
            // Set down or bumped in the hand it stays whole; hit, dropped from high or thrown it breaks.
            if (c.relativeVelocity.magnitude >= breakSpeed) Break(c.relativeVelocity);
        }

        /// <summary>Hit by something without a body (a toy shot).</summary>
        public void Hit(Vector3 velocity)
        {
            if (velocity.magnitude >= breakSpeed) Break(velocity);
        }

        private void Break(Vector3 push)
        {
            if (IsBroken) return;
            IsBroken = true;
            Breaks++;
            brokenAt = Time.time;
            DreamSound.Play(breakSounds, transform.position, breakVolume, new Vector2(0.92f, 1.1f));
            if (Toy.IsHeld) Toy.Grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)Toy.Grab);
            Toy.Grab.enabled = false;
            Toy.IsStill = true;
            foreach (var c in solids) c.enabled = false;
            if (whole != null) whole.SetActive(false);
            if (broken == null) return;
            if (parts == null) FindParts();
            broken.SetActive(true);
            floor = DreamIsland.Current != null && DreamIsland.Current.On(transform.position, -0.4f) ? DreamIsland.Current.FloorY + 0.02f : -1000f;
            var middle = transform.TransformPoint(Toy.Body.centerOfMass);
            push = Vector3.ClampMagnitude(push, 6f) * 0.35f;
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].localPosition = home[i];
                parts[i].localRotation = homeTurn[i];
                parts[i].localScale = size[i];
                var out_ = parts[i].position - middle;
                speed[i] = push + out_.normalized * Random.Range(0.8f, 2f) + Vector3.up * Random.Range(1f, 2.4f) + Random.insideUnitSphere * 0.6f;
                spin[i] = Random.insideUnitSphere * 420f;
            }
        }

        private void FindParts()
        {
            var all = broken.GetComponentsInChildren<Renderer>(true);
            int n = all.Length;
            parts = new Transform[n];
            home = new Vector3[n];
            speed = new Vector3[n];
            size = new Vector3[n];
            spin = new Vector3[n];
            homeTurn = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                parts[i] = all[i].transform;
                home[i] = parts[i].localPosition;
                homeTurn[i] = parts[i].localRotation;
                size[i] = parts[i].localScale;
            }
        }

        private void Update()
        {
            if (popAt >= 0f)
            {
                float t = (Time.time - popAt) / 0.25f;
                transform.localScale = t >= 1f ? full : full * Mathf.Max(0.05f, Mathf.Sin(t * Mathf.PI * 0.5f) * (1f + 0.25f * (1f - t)));
                if (t >= 1f) popAt = -1f;
            }
            if (!IsBroken) return;
            float dt = Time.deltaTime, since = Time.time - brokenAt;
            if (broken != null && broken.activeSelf)
            {
                if (since > piecesSeconds + 0.4f) broken.SetActive(false);
                else
                {
                    float left = Mathf.Clamp01((piecesSeconds + 0.4f - since) / 0.4f);
                    for (int i = 0; i < parts.Length; i++)
                    {
                        speed[i].y -= 9.8f * dt;
                        var at = parts[i].position + speed[i] * dt;
                        if (at.y < floor && speed[i].y < 0f)
                        {
                            at.y = floor;
                            speed[i] = new Vector3(speed[i].x * 0.55f, -speed[i].y * 0.35f, speed[i].z * 0.55f);
                            if (speed[i].y < 0.4f) speed[i].y = 0f;
                            spin[i] *= 0.4f;
                        }
                        parts[i].position = at;
                        parts[i].Rotate(spin[i] * dt, Space.World);
                        parts[i].localScale = size[i] * left;
                    }
                }
            }
            if (since >= backAfter) Back();
        }

        /// <summary>Whole, at home.</summary>
        public void Back()
        {
            if (!IsBroken) return;
            IsBroken = false;
            if (broken != null) broken.SetActive(false);
            if (whole != null) whole.SetActive(true);
            Toy.GoHome();
            foreach (var c in solids) c.enabled = true;
            Toy.Grab.enabled = true;
            Toy.IsStill = false;
            Toy.Body.Sleep();
            popAt = Time.time;
            DreamSound.Play(backSounds, transform.position, 0.3f, new Vector2(0.95f, 1.1f));
        }

        public void Restore() => Back();
    }
}
