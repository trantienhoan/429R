using Game.Bonus;
using Game.Combat;
using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// A decoration the player can break (user 2026-12-15: "the deco tree ... cannot be interacted with ... the Tree can
    /// be broken also"): the Christmas rooftop's little tree. Lives on a child of the decoration with its hit collider (a
    /// solid one, so the fists and weapons hit it; on a child because the decor setup strips colliders off the root).
    /// Only the player's hits count: a punch 1 (a hard one 2), a weapon swung or a thing thrown 2. At 0 Health it breaks
    /// with a puff and a crack, a few candies pop out, and the decoration is gone (the next rooftop has a new one).
    /// No jiggle (user rule for furniture). Put on by Tools > 429 Game > Theme > Christmas Setup > 28 Rooftop Tree And Gifts.
    /// </summary>
    [DisallowMultipleComponent]
    public class BreakableDecor : MonoBehaviour
    {
        [Tooltip("What disappears when it breaks (the decoration; empty: the parent).")]
        [SerializeField] private Transform look;
        [Min(1)] [SerializeField] private int health = 15;
        [Tooltip("A punch this fast (m/s) or faster counts 2.")]
        [Min(0f)] [SerializeField] private float hardPunchSpeed = 5f;
        [Tooltip("A weapon or thrown thing must hit this fast (m/s) to count.")]
        [Min(0f)] [SerializeField] private float minWeaponSpeed = 2.5f;
        [Tooltip("The same hit doesn't count twice within this many seconds.")]
        [Min(0f)] [SerializeField] private float hitGap = 0.15f;

        [Header("Break")]
        [SerializeField] private GameObject puff;
        [Min(0f)] [SerializeField] private float puffSize = 2f;
        [SerializeField] private AudioClip[] breakSounds = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] [SerializeField] private float volume = 1f;
        [SerializeField] private GameObject[] candies = System.Array.Empty<GameObject>();
        [Min(0)] [SerializeField] private int candyCount = 4;

        private Collider hitBox;
        private int left;
        private float lastHit = -99f;
        private bool broken;

        /// <summary>Health left (for tests).</summary>
        public int Left => left;
        public bool Broken => broken;

        private void Awake()
        {
            TryGetComponent(out hitBox);
            left = health;
            if (look == null) look = transform.parent != null ? transform.parent : transform;
        }

        private void OnEnable() => Fist.Landed += OnLanded;

        private void OnDisable() => Fist.Landed -= OnLanded;

        private void OnLanded(Fist.PunchLanded p)
        {
            if (broken || hitBox == null || p.Hit != hitBox) return;
            int damage = p.Speed >= hardPunchSpeed ? 2 : 1;
            if (Take(damage) && p.By != null) p.By.DamageBuzz(damage);
        }

        // A weapon swung or a thing thrown by the player (the fists come through Fist.Landed).
        private void OnCollisionEnter(Collision collision)
        {
            if (broken || collision.rigidbody == null || Fist.IsFistBall(collision.rigidbody)) return;
            if (!HeldThings.ByPlayer(collision) || collision.relativeVelocity.magnitude < minWeaponSpeed) return;
            Take(2);
        }

        private bool Take(int damage)
        {
            if (Time.time - lastHit < hitGap) return false;
            lastHit = Time.time;
            left -= damage;
            if (left <= 0) Break();
            return true;
        }

        /// <summary>Breaks it now (also for tests).</summary>
        public void Break()
        {
            if (broken) return;
            broken = true;
            left = 0;
            var middle = hitBox != null ? hitBox.bounds.center : transform.position;
            if (puff != null) EffectPool.Play(puff, middle, puffSize);
            if (breakSounds.Length > 0)
            {
                var clip = breakSounds[Random.Range(0, breakSounds.Length)];
                if (clip != null) AudioSource.PlayClipAtPoint(clip, middle, volume);
            }
            if (candies.Length > 0 && candyCount > 0)
                CandyFountain.Play(middle, candyCount, candies, 0.4f, new Vector2(2f, 3f), new Vector2(0.6f, 1.4f));
            Debug.Log($"[Breakable Decor] {look.name} broke.");
            foreach (var r in look.GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in look.GetComponentsInChildren<Collider>()) c.enabled = false;
        }
    }
}
