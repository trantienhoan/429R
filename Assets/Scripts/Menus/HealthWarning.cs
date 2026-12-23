using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Menus
{
    /// <summary>
    /// Health and safety notice shown in front of the player when the game starts, once per launch, before the opening
    /// (Opening Cutscene, whose camera jolts and flashes come after it has been read; Warning First): the start menu
    /// (Save Slot Menu) waits until both are over. After a few seconds of reading time a trigger (or Enter/Space) closes
    /// it, and it fades away. If the player looks away it glides back in front of them. The pause menu can't be opened
    /// with the button while it shows (the trigger that would press Resume would close it too).
    /// Tools > 429 Game > Menu > Set Up Health Warning builds it.
    /// </summary>
    public class HealthWarning : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [Tooltip("Shown once the reading time is over.")]
        [SerializeField] private TMP_Text continueText;
        [Tooltip("The headset camera. Left empty, Camera.main is used.")]
        [SerializeField] private Transform head;

        [Tooltip("Seconds before the notice can be closed, so it gets read.")]
        [SerializeField] private float readingTime = 4f;
        [Tooltip("Defaults to either trigger, and Enter or Space on the keyboard. (A and the menu button open the pause menu.)")]
        [SerializeField] private InputActionProperty continueButton = new(CreateDefaultButton());
        [Tooltip("Where the notice sits, in metres from your head (x right, y up, z forward).")]
        [SerializeField] private Vector3 panelOffset = new(0f, 0f, 1.5f);
        [Tooltip("Looking further away than this (degrees), the notice glides back in front of you.")]
        [SerializeField] private float followAngle = 35f;
        [Tooltip("Seconds to fade in and out.")]
        [SerializeField] private float fadeTime = 0.6f;
        [Tooltip("Show the warning before the opening (its camera jolts, flashes and shaking come after the safety text). " +
                 "Off = after it, as before 2026-12-23.")]
        [SerializeField] private bool warningFirst = true;
        [Tooltip("Grow the panel so the whole text shows at its biggest size (it shrank to 18 px, 12 mm at 1.5 m). Off = " +
                 "the panel's own size.")]
        [SerializeField] private bool fitToText = true;
        [Tooltip("The warning's text. Empty = the panel's child called Body.")]
        [SerializeField] private TMP_Text bodyText;
        [Tooltip("Panel units kept under the text for the footer line.")]
        [Min(0f)]
        [SerializeField] private float footerRoom = 98f;

        // The game scene can reload (the loop restarts after the boss); the notice is for the start of a play session.
        private static bool shownThisLaunch;

        private float shownAt;
        private bool closing;
        private bool gliding;
        private bool waitingForOpening;
        private bool openingDone;
        private bool blocking;

        // The scene's notice, so others can wait for it (IsShowing).
        private static HealthWarning current;

        /// <summary>
        /// Whether the notice is up, or about to show as the game starts (it switches itself off once closed, or straight
        /// away when it was already shown this launch). The start menu waits for it.
        /// </summary>
        public static bool IsShowing => current != null && current.isActiveAndEnabled && current.panel != null;

        /// <summary>The scene's warning while it shows (or waits for the opening), else null.</summary>
        public static HealthWarning Current => IsShowing ? current : null;

        /// <summary>
        /// How much of the reading time is over (0..1): at 1 a trigger closes it. 0 while it isn't on screen.
        /// </summary>
        public float ReadProgress => panel == null || !panel.gameObject.activeSelf || closing ? 0f
            : readingTime <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - shownAt) / readingTime);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            shownThisLaunch = false;
            current = null;
        }

        private void Awake()
        {
            current = this;
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
            Unblock();
        }

        /// <summary>The notice shows again (the game was reset to a new install).</summary>
        public static void ForgetShown() => shownThisLaunch = false;

        private static InputAction CreateDefaultButton()
        {
            var action = new InputAction("Continue", InputActionType.Button);
            action.AddBinding("<XRController>{LeftHand}/triggerPressed");
            action.AddBinding("<XRController>{RightHand}/triggerPressed");
            action.AddBinding("<Keyboard>/enter");
            action.AddBinding("<Keyboard>/space");
            return action;
        }

        private void OnEnable()
        {
            continueButton.action?.Enable();
        }

        private void OnDisable()
        {
            Unblock();
            // Only switch off our own button; a referenced action may be used elsewhere.
            if (continueButton.reference == null) continueButton.action?.Disable();
        }

        private void Start()
        {
            if (panel == null || shownThisLaunch)
            {
                if (panel != null) panel.gameObject.SetActive(false);
                enabled = false;
                return;
            }

            shownThisLaunch = true;
            if (warningFirst)
            {
                Show();
                return;
            }
            openingDone = true;
            // The opening comes first (the start menu keeps waiting, as this is still on).
            if (OpeningCutscene.TryStart())
            {
                waitingForOpening = true;
                panel.gameObject.SetActive(false);
                return;
            }
            Show();
        }

        private void Show()
        {
            shownAt = Time.unscaledTime;
            // A punch shatters it once it can be closed (after its reading time): gone at once, the shards take its place.
            PunchToShatter.Add((RectTransform)panel.transform, () => { panel.alpha = 0f; closing = true; },
                () => Time.unscaledTime - shownAt >= readingTime);
            panel.alpha = 0f;
            panel.interactable = false;
            panel.blocksRaycasts = false;
            if (continueText != null) continueText.enabled = false;
            if (fitToText) FitText();
            panel.gameObject.SetActive(true);
            if (!blocking)
            {
                blocking = true;
                PauseMenu.BlockOpening(this);
            }
            if (TryGetPlacement(out var position, out var rotation)) panel.transform.SetPositionAndRotation(position, rotation);
        }

        private void Update()
        {
            if (waitingForOpening)
            {
                if (OpeningCutscene.IsPlaying) return;
                waitingForOpening = false;
                // Warning First: it was read before the opening, which is over now; the start menu goes on.
                if (warningFirst)
                {
                    enabled = false;
                    return;
                }
                Show();
            }
            // Unscaled time: the notice works the same if something pauses the game underneath it.
            float step = fadeTime > 0f ? Time.unscaledDeltaTime / fadeTime : 1f;
            bool ready = Time.unscaledTime - shownAt >= readingTime;
            if (continueText != null) continueText.enabled = ready;
            // The game paused (the headset taken off): the trigger is the pause menu's.
            if (ready && !closing && !PauseMenu.IsPaused && continueButton.action != null && continueButton.action.WasPressedThisFrame())
                closing = true;

            panel.alpha = Mathf.MoveTowards(panel.alpha, closing ? 0f : 1f, step);
            if (closing && panel.alpha <= 0f)
            {
                panel.gameObject.SetActive(false);
                Unblock();
                // Read: now the opening (it starts black), and the start menu waits for it as this stays on.
                if (!openingDone)
                {
                    openingDone = true;
                    if (OpeningCutscene.TryStart())
                    {
                        waitingForOpening = true;
                        return;
                    }
                }
                enabled = false;
                return;
            }

            FollowGaze();
        }

        private void Unblock()
        {
            if (!blocking) return;
            blocking = false;
            PauseMenu.AllowOpening(this);
        }

        // The panel grows (or shrinks) round the whole text at its biggest size, its top where it was; the footer stays
        // at the bottom (it's held there).
        private void FitText()
        {
            if (bodyText == null)
            {
                var found = panel.transform.Find("Body");
                if (found != null) bodyText = found.GetComponent<TMP_Text>();
            }
            if (bodyText == null || !(panel.transform is RectTransform rect)) return;
            var b = bodyText.rectTransform;
            // Held to the top, the box's top as built (it moves with the panel's top only).
            if (b.anchorMin.y < 0.99f || b.anchorMax.y < 0.99f) return;
            float width = b.rect.width;
            if (width <= 0f) return;
            float top = -b.offsetMax.y;
            float lines = Mathf.Ceil(bodyText.GetPreferredValues(bodyText.text, width, float.PositiveInfinity).y) + 6f;
            b.offsetMin = new Vector2(b.offsetMin.x, -top - lines);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, top + lines + footerRoom);
        }

        // Stays put while you read, and glides back (no snapping, which is uncomfortable in VR) once you look away.
        private void FollowGaze()
        {
            if (!TryGetPlacement(out var position, out var rotation)) return;

            var toPanel = panel.transform.position - head.position;
            var wanted = position - head.position;
            if (!gliding && (Vector3.Angle(toPanel, wanted) > followAngle || Mathf.Abs(toPanel.magnitude - wanted.magnitude) > 0.5f))
                gliding = true;
            if (!gliding) return;

            float blend = 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime);
            panel.transform.SetPositionAndRotation(
                Vector3.Lerp(panel.transform.position, position, blend),
                Quaternion.Slerp(panel.transform.rotation, rotation, blend));
            if (Vector3.Distance(panel.transform.position, position) < 0.02f) gliding = false;
        }

        private bool TryGetPlacement(out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = default;
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return false;

            // Face the way the head looks, ignoring up/down tilt (looking down, the head's up points forward).
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;

            var yaw = Quaternion.LookRotation(forward.normalized, Vector3.up);
            position = head.position + yaw * panelOffset;
            // A world-space canvas is readable when its forward points away from the viewer.
            rotation = Quaternion.LookRotation(position - head.position, Vector3.up);
            return true;
        }
    }
}
