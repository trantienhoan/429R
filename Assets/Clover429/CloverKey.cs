using UnityEngine;
using UnityEngine.EventSystems;

namespace Clover429
{
    /// <summary>
    /// How a Clover key moves: pointed at, its face lifts a little; pressed, it sinks. Only the face moves (the Look
    /// child); the hit area stays where it is, so a key never slips away from a ray or a finger. Pointing is debounced,
    /// so a ray brushing over the edge doesn't make it flicker. Runs on unscaled time (the menu stops the game) and only
    /// while it is moving (an idle key returns at once from Update). Reduced Motion (a player setting) skips the movement: the key's colour still changes.
    /// No controller buzz (user rule: controllers buzz only on dealing damage).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CloverKey : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private const string MotionKey = "429 Game.Clover.ReducedMotion";
        private const float Lift = 3.5f;
        private const float Sink = -3f;
        private const float PressScale = 0.975f;
        private const float EnterDelay = 0.05f;
        private const float ExitDelay = 0.1f;
        private const float Speed = 22f;

        private static bool? reducedMotion;

        [SerializeField] private RectTransform look;

        private int pointers;
        private int pressing;
        private bool hovered;
        private float changeAt = -1f;
        private Vector2 rest;
        private bool restKnown;
        private bool moving;

        /// <summary>The player's Reduced Motion setting (kept in PlayerPrefs): menus don't move, only change colour.</summary>
        public static bool ReducedMotion
        {
            get => reducedMotion ??= PlayerPrefs.GetInt(MotionKey, 0) == 1;
            set
            {
                reducedMotion = value;
                PlayerPrefs.SetInt(MotionKey, value ? 1 : 0);
            }
        }

        /// <summary>Reads the choice again next time (after Reset Options &amp; Tips deleted it).</summary>
        public static void ForgetChoice() => reducedMotion = null;

        /// <summary>The part that moves (the key's face, edge, label and icon).</summary>
        public RectTransform Look
        {
            get => look;
            set
            {
                look = value;
                restKnown = false;
            }
        }

        private void OnDisable()
        {
            // Closed or hidden mid-press: back to rest at once, nothing pointed at.
            pointers = 0;
            pressing = 0;
            hovered = false;
            changeAt = -1f;
            moving = false;
            Snap();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointers++;
            Wake();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointers = Mathf.Max(0, pointers - 1);
            if (pointers == 0) pressing = 0;
            Wake();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pressing++;
            Wake();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressing = Mathf.Max(0, pressing - 1);
            Wake();
        }

        private void Wake()
        {
            changeAt = Time.unscaledTime + (pointers > 0 ? EnterDelay : ExitDelay);
            moving = true;
        }

        private void Update()
        {
            if (!moving) return;
            if (look == null)
            {
                moving = false;
                return;
            }
            if (!restKnown)
            {
                rest = look.anchoredPosition;
                restKnown = true;
            }

            if (changeAt >= 0f && Time.unscaledTime >= changeAt)
            {
                hovered = pointers > 0;
                changeAt = -1f;
            }

            float y = pressing > 0 && pointers > 0 ? Sink : hovered ? Lift : 0f;
            float s = pressing > 0 && pointers > 0 ? PressScale : 1f;
            if (ReducedMotion)
            {
                y = 0f;
                s = 1f;
            }

            var target = rest + new Vector2(0f, y);
            float t = 1f - Mathf.Exp(-Speed * Time.unscaledDeltaTime);
            look.anchoredPosition = Vector2.Lerp(look.anchoredPosition, target, t);
            float scale = Mathf.Lerp(look.localScale.x, s, t);
            look.localScale = new Vector3(scale, scale, 1f);

            bool settled = (look.anchoredPosition - target).sqrMagnitude < 0.0025f && Mathf.Abs(scale - s) < 0.001f;
            if (settled && changeAt < 0f)
            {
                look.anchoredPosition = target;
                look.localScale = new Vector3(s, s, 1f);
                moving = false;
            }
        }

        private void Snap()
        {
            if (look == null || !restKnown) return;
            look.anchoredPosition = rest;
            look.localScale = Vector3.one;
        }
    }
}
