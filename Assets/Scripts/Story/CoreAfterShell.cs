using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The ball that stays in the seed tree's fork shows only once the shell round it has burst: the shell shakes and is
    /// not quite round, so a ball that fits the fork would show through its sides. It comes out a little small, swells a
    /// touch past its size and settles, its foot staying in the fork (plan/art/Pumpkin-Tree/Snow-Fruit/Growth-Fix.md,
    /// 2026-12-26: it used to be there at once). Ready again each time it's switched on.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class CoreAfterShell : MonoBehaviour
    {
        [Tooltip("The shell that cracks (Stone_Pumpkin).")]
        [SerializeField] private Renderer shell;
        [Tooltip("Its size as the shell bursts, as a share of its own.")]
        [Range(0.5f, 1f)] [SerializeField] private float from = 0.9f;
        [Tooltip("It swells to this share of its size, then settles to its own.")]
        [Range(1f, 1.2f)] [SerializeField] private float swell = 1.02f;
        [Min(0.01f)] [SerializeField] private float swellSeconds = 0.2f;
        [Min(0.01f)] [SerializeField] private float settleSeconds = 0.12f;

        // Without a shell to wait for (none linked, or it never showed), it's simply there after this long.
        private const float NoShellSeconds = 1f;

        private enum Step { Hidden, Growing, Done }

        private Renderer own;
        private Vector3 fullScale, fullPlace;
        private Step step;
        private bool shellSeen;
        private float at;

        private void Awake()
        {
            own = GetComponent<Renderer>();
            fullScale = transform.localScale;
            fullPlace = transform.localPosition;
        }

        private void OnEnable()
        {
            step = Step.Hidden;
            shellSeen = false;
            at = 0f;
            own.enabled = false;
        }

        private void OnDisable() => FullSize();

        private void LateUpdate()
        {
            if (step == Step.Done) return;
            at += Time.deltaTime;
            if (step == Step.Hidden)
            {
                if (shell != null && shell.enabled && shell.gameObject.activeInHierarchy)
                {
                    shellSeen = true;
                    return;
                }
                if (!shellSeen)
                {
                    // Not a burst: the shell isn't there yet, or there's none.
                    if (shell != null && at < NoShellSeconds) return;
                    own.enabled = true;
                    step = Step.Done;
                    return;
                }
                step = Step.Growing;
                at = 0f;
                own.enabled = true;
            }
            if (at >= swellSeconds + settleSeconds)
            {
                FullSize();
                step = Step.Done;
                return;
            }
            Size(at < swellSeconds
                ? Mathf.Lerp(from, swell, Mathf.SmoothStep(0f, 1f, at / swellSeconds))
                : Mathf.Lerp(swell, 1f, Mathf.SmoothStep(0f, 1f, (at - swellSeconds) / settleSeconds)));
        }

        // Its foot stays where it is at its own size.
        private void Size(float share)
        {
            FullSize();
            var box = own.bounds;
            var foot = new Vector3(transform.position.x, box.min.y, transform.position.z);
            transform.localScale = fullScale * share;
            transform.position = foot + (transform.position - foot) * share;
        }

        private void FullSize()
        {
            transform.localScale = fullScale;
            transform.localPosition = fullPlace;
        }
    }
}
