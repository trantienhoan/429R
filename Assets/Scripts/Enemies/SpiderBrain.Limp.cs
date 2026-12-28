using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The mini bosses limp under 30% health (user, 2026-12-25: "create and add limping (a move animation when their health
    /// drop below 30%) animation for them (spider, cockroach). Bee don't need it because walking is Bee's limping"): one
    /// leg curled up, one dragged behind, a quick heave forward and a slow, sagging drag. Only how it runs: its bites, leaps,
    /// charges and backing off are as quick as ever. The clip is made by Tools/Art/Limp/limp.py and put on the spider's and
    /// cockroach's Animators by Tools > 429 Game > Enemies > Mini Boss Limp.
    /// </summary>
    public partial class SpiderBrain
    {
        [Header("Limping (mini bosses, not the bees)")]
        [Tooltip("The Animator state of its limp. Empty or not in the Animator: it never limps.")]
        [SerializeField] private string limpAnimation = "limp";
        [Tooltip("It limps from this share of its health down (0 = never).")]
        [Range(0f, 1f)]
        [SerializeField] private float limpBelowHealth = 0.3f;
        [Tooltip("How fast it still gets about while it limps (x its running speed, on average).")]
        [Range(0.3f, 1f)]
        [SerializeField] private float limpSpeed = 0.85f;
        [Tooltip("The speed the clip is made for at size 1, metres a second (two or three of its steps in the clip's second).")]
        [Min(0.1f)]
        [SerializeField] private float limpAnimationSpeed = 1.1f;

        // How uneven the clip's steps are and when in it they're quickest (limp.py: PACE, PACE_AT): it moves with them.
        private const float LimpPace = 0.62f, LimpPaceAt = 0.2f;
        private float wantedSpeed;
        private float limpMean, limpedAt = -1f;

        /// <summary>A mini boss nearly beaten: it limps after the player.</summary>
        public bool IsLimping => IsBoss && !flies && !anomaly && limpBelowHealth > 0f && health != null && health.Value > 0f &&
                                 health.Value <= startHealth * limpBelowHealth && state != State.Special && state != State.Gang &&
                                 HasAnimationQuiet(limpAnimation);

        // The heave and the drag: it moves faster and slower with its legs, and its legs keep pace with how fast it gets on on average.
        private void LimpAlong()
        {
            var look = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            float pace = look.IsName(limpAnimation) ? 1f + LimpPace * Mathf.Cos(2f * Mathf.PI * (look.normalizedTime - LimpPaceAt)) : 1f;
            agent.speed = wantedSpeed * limpSpeed * pace;
            // (Setting off: as if it had been going a while, not legs that hang behind for the first half second.)
            if (Time.time - limpedAt > 0.3f) limpMean = wantedSpeed * limpSpeed;
            limpedAt = Time.time;
            limpMean = Mathf.Lerp(limpMean, agent.velocity.magnitude, 1f - Mathf.Exp(-Time.deltaTime / 0.5f));
            animator.speed = Mathf.Clamp(limpMean / (limpAnimationSpeed * Size()), legSpeedRange.x, legSpeedRange.y);
        }
    }
}
