using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>A little trampoline for loose toys: what falls on it flies back up. Not for the player, held things or friends.</summary>
    [DisallowMultipleComponent]
    public class DreamTrampoline : MonoBehaviour
    {
        [Tooltip("The cloth, that dips.")]
        public Transform cloth;
        [Tooltip("Share of the fall that comes back.")]
        [Range(0f, 1.2f)] public float gives = 0.93f;
        [Min(0f)] public float atLeast = 2.6f;
        [Min(0.5f)] public float atMost = 6.5f;
        public AudioClip[] sounds = System.Array.Empty<AudioClip>();

        public int Bounces { get; private set; }

        private float dip, dipSpeed;
        private Vector3 size;

        private void Awake()
        {
            if (cloth != null) size = cloth.localScale;
        }

        private void OnCollisionEnter(Collision c)
        {
            if (c.rigidbody == null || !c.rigidbody.TryGetComponent<DreamToy>(out var toy) || toy.IsHeld || toy.IsStill) return;
            // Only from above, on the cloth.
            if (toy.Body.worldCenterOfMass.y < transform.position.y || Mathf.Abs(c.relativeVelocity.y) < 0.5f) return;
            var v = toy.Body.linearVelocity;
            v.y = Mathf.Clamp(Mathf.Abs(c.relativeVelocity.y) * gives, atLeast, atMost);
            // A little back to the middle, so it goes on bouncing.
            var in_ = transform.position - toy.transform.position;
            v.x = v.x * 0.5f + in_.x * 0.7f;
            v.z = v.z * 0.5f + in_.z * 0.7f;
            toy.Body.linearVelocity = v;
            Bounces++;
            dipSpeed -= 6f;
            DreamSound.Play(sounds, transform.position, Mathf.Clamp01(v.y / 7f), new Vector2(0.9f, 1.25f));
        }

        private void Update()
        {
            if (cloth == null || (Mathf.Abs(dip) < 0.001f && Mathf.Abs(dipSpeed) < 0.01f)) return;
            for (float left = Mathf.Min(Time.deltaTime, 0.1f); left > 0f; left -= 0.01f)
            {
                float s = Mathf.Min(0.01f, left);
                dipSpeed += (-dip * 400f - dipSpeed * 10f) * s;
                dip += dipSpeed * s;
            }
            // (The cloth is a shallow bowl: deeper = scaled down along Y.)
            cloth.localScale = new Vector3(size.x, size.y * (1f - dip * 5f), size.z);
        }
    }
}
