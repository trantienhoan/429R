using System.Collections.Generic;
using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// The Christmas rooftop's gift pile becomes real present boxes (user 2026-12-15: "the deco tree and gift boxes cannot
    /// be interacted with, make them box be grabbable and breakable"). On the Xmas_Gifts decoration: once its rooftop has
    /// risen (its Animator's clip done) and stood Settle Seconds, the pile's mesh hides and Box (the candy Wood_Box, a
    /// present at Christmas: grab it, throw it, break it for its candies) is made at each Spot, with a puff. When the
    /// rooftop goes, the boxes still there go with a puff (the next rooftop makes its own). Put on by
    /// Tools > 429 Game > Theme > Christmas Setup > 28 Rooftop Tree And Gifts.
    /// </summary>
    [DisallowMultipleComponent]
    public class DecorGiftBoxes : MonoBehaviour
    {
        [SerializeField] private GameObject box;
        [Tooltip("Where the boxes go, in the decoration's own space (x, y, z), and each one's turn (w, degrees).")]
        [SerializeField] private Vector4[] spots =
        {
            new(-0.25f, 0f, 0f, 8f),
            new(0.27f, 0f, 0.05f, -15f),
            new(0f, 0.38f, 0.02f, 30f),
        };
        [Tooltip("The rooftop has stood this long (after its rise) before the boxes come.")]
        [Min(0f)] [SerializeField] private float settleSeconds = 1.5f;
        [SerializeField] private GameObject puff;
        [Min(0f)] [SerializeField] private float puffSize = 1f;

        private readonly List<GameObject> made = new();
        private Animator rise;
        private float standingSince = -1f, next;
        private bool done;

        /// <summary>The boxes made and still there (for tests).</summary>
        public int Standing
        {
            get
            {
                int n = 0;
                foreach (var b in made) if (b != null) n++;
                return n;
            }
        }

        public bool Done => done;

        private void OnEnable()
        {
            done = false;
            standingSince = -1f;
            rise = GetComponentInParent<Animator>();
            Show(true);
        }

        private void Update()
        {
            if (done || box == null || Time.time < next) return;
            next = Time.time + 0.25f;
            if (Rising())
            {
                standingSince = -1f;
                return;
            }
            if (standingSince < 0f) standingSince = Time.time;
            if (Time.time - standingSince < settleSeconds) return;
            Make();
        }

        private bool Rising()
        {
            if (rise == null || !rise.isActiveAndEnabled || rise.runtimeAnimatorController == null) return false;
            return rise.IsInTransition(0) || rise.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f;
        }

        private void Make()
        {
            done = true;
            Show(false);
            float yaw = transform.eulerAngles.y;
            foreach (var s in spots)
            {
                var at = transform.TransformPoint(new Vector3(s.x, s.y, s.z));
                var made1 = Instantiate(box, at, Quaternion.Euler(0f, yaw + s.w, 0f));
                made.Add(made1);
                if (puff != null) EffectPool.Play(puff, at + Vector3.up * 0.25f, puffSize);
            }
            Debug.Log($"[Decor Gift Boxes] {spots.Length} present boxes on {transform.root.name}.");
        }

        private void Show(bool on)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        }

        // The rooftop goes (or the game stops): the boxes still there go with it.
        private void OnDisable()
        {
            bool tidy = gameObject.scene.isLoaded && Application.isPlaying;
            foreach (var b in made)
            {
                if (b == null) continue;
                if (tidy && puff != null) EffectPool.Play(puff, b.transform.position + Vector3.up * 0.25f, puffSize);
                Destroy(b);
            }
            made.Clear();
        }
    }
}
