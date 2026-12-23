using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The toy bat: a ball it meets flies off the way it was swung, bent a little towards a whole target that's nearly in line, so
    /// a fair swing often finds a bottle. The swing's own speed decides (capped). It hurts nobody: it has no Weapon Power.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DreamToy))]
    public class DreamBat : MonoBehaviour
    {
        [Tooltip("The hit part, from the handle to the tip.")]
        public Transform tip;
        [Min(0f)] public float power = 1.15f;
        [Min(1f)] public float topSpeed = 13f;
        [Tooltip("A target this near the line is helped, in degrees (0 = no help).")]
        [Range(0f, 45f)] public float helpAngle = 16f;
        [Tooltip("How far the ball's way bends towards it.")]
        [Range(0f, 1f)] public float help = 0.6f;
        [Tooltip("The targets (the range's breakables).")]
        public DreamBreakable[] targets = System.Array.Empty<DreamBreakable>();
        public AudioClip[] hitSounds = System.Array.Empty<AudioClip>();

        public int Hits { get; private set; }

        private DreamToy toy;
        private float nextHit;
        private Vector3 lastTip, tipSpeed;

        private void Awake() => toy = GetComponent<DreamToy>();
        private void OnEnable() => toy.Knocked += OnKnock;
        private void OnDisable() => toy.Knocked -= OnKnock;

        private void FixedUpdate()
        {
            if (tip == null) return;
            tipSpeed = Vector3.Lerp(tipSpeed, (tip.position - lastTip) / Time.fixedDeltaTime, 0.5f);
            lastTip = tip.position;
        }

        private void OnKnock(DreamToy _, Collision c)
        {
            if (!toy.IsHeld || Time.time < nextHit || c.rigidbody == null || !c.rigidbody.TryGetComponent<DreamToy>(out var ball) || ball.IsHeld || ball.IsStill) return;
            if (ball.Body.mass > 0.6f) return;   // the light things fly; furniture just gets a knock
            var swing = tipSpeed;
            if (swing.sqrMagnitude < 1f) return;
            nextHit = Time.time + 0.15f;
            Hits++;
            var v = Vector3.ClampMagnitude(swing * power + Vector3.up * (swing.magnitude * 0.12f), topSpeed);
            // A chop still flies level.
            v.y = Mathf.Max(v.y, v.magnitude * 0.1f);
            v = Help(ball.transform.position, v);
            ball.Body.linearVelocity = v;
            ball.Body.angularVelocity = Random.insideUnitSphere * 12f;
            DreamSound.Play(hitSounds, ball.transform.position, Mathf.Clamp01(0.35f + swing.magnitude / 9f), new Vector2(0.95f, 1.08f));
        }

        private Vector3 Help(Vector3 from, Vector3 v)
        {
            float best = helpAngle, speed = v.magnitude;
            Vector3 way = default;
            foreach (var t in targets)
            {
                if (t == null || t.IsBroken) continue;
                var to = t.Toy.Body.worldCenterOfMass - from;
                float time = to.magnitude / speed;
                to += Vector3.up * (4.9f * time * time);   // over the drop
                float a = Vector3.Angle(v, to);
                if (a >= best) continue;
                best = a;
                way = to;
            }
            return way == default ? v : Vector3.Slerp(v.normalized, way.normalized, help) * speed;
        }
    }
}
