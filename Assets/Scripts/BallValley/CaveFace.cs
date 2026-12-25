using UnityEngine;

namespace Balls
{
    /// <summary>
    /// A snowman's face behind one of the valley's holes: the hole is his mouth (docs/429-All-Gates-and-Runner.md section 5A,
    /// 2026-12-25). His lip lifts as a ball comes near, his cheeks bounce when he swallows one, then he puffs snow. Only a
    /// look: no colliders, and what counts as a pocket never moves with it.
    /// </summary>
    public class CaveFace : MonoBehaviour
    {
        public Transform lip, left, right;
        [Tooltip("How far his lip lifts (metres), and how much bigger his cheeks get.")]
        [Min(0f)] public float opens = 0.45f;
        [Min(0f)] public float bounces = 0.35f;

        private Vector3 lipRest, cheek;
        private float open, want, chew = -1f;

        private void Awake()
        {
            if (lip != null) lipRest = lip.localPosition;
            if (left != null) cheek = left.localScale;
        }

        /// <summary>0 shut to 1 wide open: how near a ball is.</summary>
        public void Open(float share) => want = Mathf.Clamp01(share);

        public void Swallow() => chew = 0f;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (chew >= 0f)
            {
                chew += dt;
                float s = 1f + bounces * Mathf.Sin(chew * 16f) * Mathf.Exp(-chew * 3.2f);
                if (chew > 1.4f)
                {
                    chew = -1f;
                    s = 1f;
                }
                left.localScale = cheek * s;
                right.localScale = cheek * (2f - s);
            }
            float to = chew >= 0f && chew < 0.5f ? 0f : want;
            if (Mathf.Approximately(open, to)) return;
            open = Mathf.MoveTowards(open, to, dt * 4f);
            lip.localPosition = lipRest + Vector3.up * (opens * Mathf.SmoothStep(0f, 1f, open));
        }
    }
}
