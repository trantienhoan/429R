using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Menus
{
    /// <summary>
    /// A tutorial in pages: each page has a title, a picture (or none) and a few lines. A page can float above something
    /// in the world (Above, e.g. the enemy it's about), facing the player, with an arrow bobbing under it that points down
    /// at it; the other pages show in front of the player and follow the head round (smoothly, upright, a little under the
    /// eye line, always as far away; user 2026-12-03: one sat inside the start pumpkin when the player ran up to it), and
    /// come in front of anything solid in the way (an enemy, a pumpkin, a wall) instead of sitting inside it. The game
    /// pauses while it's up (time and sound). A trigger turns the page once it has been read for a moment; on the last
    /// page it closes the tutorial. While the pause menu is open it hides and waits. A title too long for one line wraps
    /// onto two. The Show Notice action (PlayMaker, Menus) shows it, e.g. when StartGamePumpkin lands. Tools > 429 Game >
    /// Menu > Set Up Tutorial Notice builds it.
    /// </summary>
    public class TutorialNotice : MonoBehaviour
    {
        /// <summary>
        /// One page: a title, a picture (none = a short page without one), the text under it, and something to float above
        /// (none = in front of the player).
        /// </summary>
        public struct Page
        {
            public string Title;
            public string Body;
            public Texture Picture;
            public Transform Above;

            public Page(string title, string body, Texture picture, Transform above = null)
            {
                Title = title;
                Body = body;
                Picture = picture;
                Above = above;
            }
        }

        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private RawImage picture;
        [SerializeField] private TMP_Text body;
        [Tooltip("Shown once the page has been read for Reading Time.")]
        [SerializeField] private TMP_Text continueText;
        [Tooltip("\"1 / 3\".")]
        [SerializeField] private TMP_Text pageText;
        [Tooltip("Under the panel, pointing down at what a page floats above.")]
        [SerializeField] private RectTransform arrow;
        [Tooltip("The panel's dark background, for pages in front of the player.")]
        [SerializeField] private Graphic background;
        [Tooltip("A wooden board's frame and planks (like the Knight's tip board), for pages floating above something.")]
        [SerializeField] private Graphic boardFrame;
        [SerializeField] private Graphic boardWood;
        [Tooltip("The headset camera. Left empty, Camera.main is used.")]
        [SerializeField] private Transform head;

        [Header("Text")]
        [SerializeField] private string nextPageLine = "Pull a trigger for the next page";
        [SerializeField] private string lastPageLine = "Pull a trigger to FIGHT!";

        [Header("Layout (canvas units)")]
        [Tooltip("The panel's height with a picture, and without one.")]
        [SerializeField] private float tallHeight = 800f;
        [SerializeField] private float shortHeight = 240f;
        [Tooltip("The panel's height with only a title (no picture, no text).")]
        [SerializeField] private float titleOnlyHeight = 175f;
        [Tooltip("Where the text starts, down from the top, with a picture and without one.")]
        [SerializeField] private float bodyTopTall = 542f;
        [SerializeField] private float bodyTopShort = 104f;
        [Tooltip("A title too long for one line (even at its smallest size) wraps onto a second line: the page grows by this " +
                 "much and everything under the title moves down.")]
        [SerializeField] private float titleSecondLine = 56f;
        [Tooltip("Size each page to its text: the text's box as tall as its lines, the footer (the trigger line and page " +
                 "number) under it, the panel round both. Off = the fixed heights above (before 2026-12-23, when a page " +
                 "with no picture and 3+ lines printed its footer over its text).")]
        [SerializeField] private bool fitToText = true;
        [Tooltip("Kept under the text for the footer: the trigger line and the page number sit in it, a gap above them.")]
        [Min(0f)]
        [SerializeField] private float footerRoom = 80f;
        [Tooltip("The text's box never grows taller than this; longer text gets smaller (down to its smallest auto size).")]
        [Min(40f)]
        [SerializeField] private float bodyMostHeight = 330f;

        [Header("Timing")]
        [Tooltip("Seconds a page shows before a trigger can turn it, so it gets read.")]
        [Min(0f)]
        [SerializeField] private float readingTime = 1.5f;
        [Tooltip("The tutorial goes away by itself after this many seconds on one page.")]
        [Min(1f)]
        [SerializeField] private float pageSeconds = 90f;
        [Tooltip("Defaults to either trigger, and Enter or Space on the keyboard.")]
        [SerializeField] private InputActionProperty continueButton = new(CreateDefaultButton());
        [Tooltip("Seconds to fade in and out.")]
        [SerializeField] private float fadeTime = 0.35f;

        [Header("In front of the player (follows the head)")]
        [Tooltip("Where a page in front of the player sits, in metres from the head (x right, y up, z forward).")]
        [SerializeField] private Vector3 panelOffset = new(0f, 0f, 1.4f);
        [Tooltip("Metres under the eye line (added to Panel Offset), so it's read with the eyes a little down.")]
        [SerializeField] private float belowEyes = 0.15f;
        [Tooltip("How quickly it follows the head round, per second (4 = most of the way in a quarter of a second). It " +
                 "turns round the head only: it stays upright at the same height and distance, whatever the head's tilt.")]
        [Min(0.1f)]
        [SerializeField] private float followSpeed = 4f;
        [Tooltip("Something solid between the eyes and the page (an enemy, a pumpkin, a wall): the page comes in front of " +
                 "it at once, as big to the eye as before, but never nearer than this (metres). It goes back out smoothly.")]
        [Min(0.2f)]
        [SerializeField] private float closestDistance = 0.5f;
        [Tooltip("Metres kept between the page and what it comes in front of.")]
        [Min(0f)]
        [SerializeField] private float keepClear = 0.12f;
        [Tooltip("How quickly it goes back out to its distance once nothing is in the way, per second.")]
        [Min(0.1f)]
        [SerializeField] private float backOutSpeed = 3f;

        [Header("Floating above something")]
        [Tooltip("Metres between the top of what a page floats above and the tip of the arrow.")]
        [SerializeField] private float aboveGap = 0.15f;
        [Tooltip("A board further away than this is made bigger, so it looks as big as it does from here (metres). Up to " +
                 "Board Most Growth times. User 2026-12-03 (\"hard to read from far\"): 1.3 m, up to 8 times (= that size out to " +
                 "10 m); was 2 m, up to 3 times (smaller again past 6 m).")]
        [Min(0.1f)]
        [SerializeField] private float boardReadsLikeAt = 1.3f;
        [Min(1f)]
        [SerializeField] private float boardMostGrowth = 8f;

        [Header("Sound (heard while the game's sound is paused)")]
        [SerializeField] private AudioClip pageSound;
        [Range(0f, 1f)]
        [SerializeField] private float pageVolume = 0.6f;
        [Tooltip("Played as it pops up and the game stops (ui_notice_pop). Empty = none.")]
        [SerializeField] private AudioClip showSound;
        [Range(0f, 1f)]
        [SerializeField] private float showVolume = 0.7f;

        private readonly List<Page> pages = new();
        // The last page's line telling how to close it: Last Page Line, or the one Show was given.
        private string closeLine;
        private int page;
        private float shownAt;
        private float buttonFrom;
        private bool showing;
        private bool closing;
        // Fading out to show the next page somewhere else (above something / in front of the player).
        private bool moving;
        private bool holding;
        private AudioSource sound;
        private Vector3 baseScale;
        private Vector2 arrowHome;
        // The title's band as built (one line) and the picture's place under it.
        private Vector2 titleMin;
        private Vector2 titleMax;
        private Vector2 pictureHome;
        // The text's box height as built (the fixed layout's).
        private float bodyTall;
        // In front of the player: the way the page is (yaw round the head, degrees) and how much of its distance it is
        // out (1 = all; less while something is in the way).
        private float followYaw;
        private float followShare = 1f;
        private readonly RaycastHit[] hits = new RaycastHit[16];
        // Whether a collider can be seen (has a renderer); invisible blockers don't push the page in.
        private readonly Dictionary<Collider, bool> seen = new();

        /// <summary>Whether the tutorial is up (or still fading out).</summary>
        public bool IsShowing => showing;

        /// <summary>
        /// How much of this page's reading time is over (0..1): at 1 a trigger turns the page. 0 while it isn't showing.
        /// </summary>
        public float ReadProgress => !showing || moving ? 0f
            : readingTime <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - shownAt) / readingTime);

        /// <summary>Whether the page showing floats above something (a board with an arrow), not in front of the player.</summary>
        public bool IsAbove => showing && page < pages.Count && pages[page].Above != null;

        /// <summary>The scene's tutorial notice, or null.</summary>
        public static TutorialNotice Find() => FindAnyObjectByType<TutorialNotice>(FindObjectsInactive.Include);

        private static InputAction CreateDefaultButton()
        {
            var action = new InputAction("Continue", InputActionType.Button);
            action.AddBinding("<XRController>{LeftHand}/triggerPressed");
            action.AddBinding("<XRController>{RightHand}/triggerPressed");
            action.AddBinding("<Keyboard>/enter");
            action.AddBinding("<Keyboard>/space");
            return action;
        }

        private void Awake()
        {
            if (panel != null)
            {
                baseScale = panel.transform.localScale;
                panel.gameObject.SetActive(false);
                // A punch shatters it (whatever page it's on): gone at once, the shards take its place.
                PunchToShatter.Add((RectTransform)panel.transform, () => { panel.alpha = 0f; Close(); });
            }
            if (arrow != null) arrowHome = arrow.anchoredPosition;
            if (title != null)
            {
                titleMin = title.rectTransform.offsetMin;
                titleMax = title.rectTransform.offsetMax;
            }
            if (picture != null) pictureHome = picture.rectTransform.anchoredPosition;
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            sound.ignoreListenerPause = true;
        }

        private void OnEnable()
        {
            continueButton.action?.Enable();
        }

        private void OnDisable()
        {
            // Only switch off our own button; a referenced action may be used elsewhere.
            if (continueButton.reference == null) continueButton.action?.Disable();
            // Never leave the game paused (e.g. the scene closing while the tutorial is up).
            Unpause();
            showing = false;
            if (panel != null) panel.gameObject.SetActive(false);
        }

        /// <summary>
        /// Fades the tutorial in at its first page and pauses the game until its last page is closed. Last Line: the last
        /// page's line telling how to close it (none: Last Page Line, "Pull a trigger to FIGHT!").
        /// </summary>
        public void Show(IList<Page> newPages, string lastLine = null)
        {
            if (panel == null || newPages == null || newPages.Count == 0) return;
            // Its pop, only when it comes up (not when new pages replace the ones showing).
            if (!showing && sound != null && showSound != null) sound.PlayOneShot(showSound, showVolume);
            closeLine = string.IsNullOrEmpty(lastLine) ? lastPageLine : lastLine;
            pages.Clear();
            // In the theme's words and pictures (Christmas: snowballs, not pumpkins).
            foreach (var p in newPages)
                pages.Add(new Page(Game.Themes.ThemeWords.Text(p.Title), Game.Themes.ThemeWords.Text(p.Body),
                                   Game.Themes.ThemeWords.Picture(p.Picture), p.Above));
            page = 0;
            seen.Clear();
            ShowPage();
            showing = true;
            closing = false;
            moving = false;
            panel.alpha = 0f;
            panel.interactable = false;
            panel.blocksRaycasts = false;
            panel.gameObject.SetActive(true);
            Place(true);
            if (!holding)
            {
                holding = true;
                PauseMenu.Hold(this);
            }
        }

        /// <summary>Fades it out (whatever page it's on).</summary>
        public void Close()
        {
            if (showing) closing = true;
        }

        /// <summary>As a trigger does: the next page, or on the last page, closes it.</summary>
        public void Next()
        {
            if (!showing || closing || moving) return;
            if (sound != null && pageSound != null) sound.PlayOneShot(pageSound, pageVolume);
            if (page >= pages.Count - 1)
            {
                closing = true;
                return;
            }
            bool elsewhere = pages[page + 1].Above != pages[page].Above;
            page++;
            // Somewhere else: it fades out where it is first, then comes back there.
            if (elsewhere) moving = true;
            else ShowPage();
        }

        private void ShowPage()
        {
            var p = pages[page];
            if (title != null) title.text = p.Title;
            if (body != null) body.text = p.Body;
            float extra = FitTitle(p.Title);
            bool hasPicture = p.Picture != null;
            if (picture != null)
            {
                picture.texture = p.Picture;
                picture.enabled = hasPicture;
                // (Redrawn 2026-12-24, with its labels: Tutorial Pictures.)
                TutorialPictures.Dress(picture);
                picture.rectTransform.anchoredPosition = pictureHome + Vector2.down * extra;
            }
            // Without a picture the panel is short and the text moves up.
            var rect = (RectTransform)panel.transform;
            float height = hasPicture ? tallHeight : string.IsNullOrEmpty(p.Body) ? titleOnlyHeight : shortHeight;
            height += extra;
            if (body != null)
            {
                var b = body.rectTransform;
                if (bodyTall <= 0f) bodyTall = b.offsetMax.y - b.offsetMin.y;
                float tall = bodyTall;
                float top = (hasPicture ? bodyTopTall : bodyTopShort) + extra;
                // As tall as its lines (at its biggest size), the footer under it and the panel round them.
                if (fitToText && !string.IsNullOrEmpty(p.Body))
                {
                    tall = BodyHeight(p.Body, b.rect.width);
                    height = Mathf.Max(hasPicture ? height : 0f, top + tall + footerRoom);
                }
                b.offsetMax = new Vector2(b.offsetMax.x, -top);
                b.offsetMin = new Vector2(b.offsetMin.x, -top - tall);
            }
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            // Above something it's a wooden sign with an arrow; in front of the player, the dark panel.
            bool board = p.Above != null;
            if (arrow != null) arrow.gameObject.SetActive(board);
            if (background != null) background.enabled = !board || boardWood == null;
            if (boardFrame != null) boardFrame.enabled = board;
            if (boardWood != null) boardWood.enabled = board;
            if (pageText != null) pageText.text = pages.Count > 1 ? $"{page + 1} / {pages.Count}" : "";
            if (continueText != null)
            {
                continueText.text = page < pages.Count - 1 ? nextPageLine : closeLine;
                continueText.enabled = false;
            }
            shownAt = Time.unscaledTime;
        }

        // The height the text's lines take at its biggest size, from one line up to Body Most Height (past that, auto
        // size makes it smaller to fit).
        private float BodyHeight(string text, float width)
        {
            if (width <= 0f) return bodyTall;
            float size = body.enableAutoSizing && body.fontSizeMax > 0f ? body.fontSizeMax : body.fontSize;
            float lines = body.GetPreferredValues(text, width, float.PositiveInfinity).y;
            return Mathf.Clamp(Mathf.Ceil(lines) + 4f, size * 1.3f, bodyMostHeight);
        }

        // A title that won't go on one line even at its smallest size (e.g. a whole sentence) wraps onto a second line:
        // its band grows by Title Second Line, and that is returned (0 for a title that fits on one line, as before).
        private float FitTitle(string text)
        {
            if (title == null) return 0f;
            var band = title.rectTransform;
            band.offsetMin = titleMin;
            band.offsetMax = titleMax;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            if (string.IsNullOrEmpty(text)) return 0f;
            // With auto size on, the preferred width is at its biggest size; it shrinks down to its smallest.
            float oneLine = title.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x;
            if (title.enableAutoSizing && title.fontSizeMax > 0f) oneLine *= title.fontSizeMin / title.fontSizeMax;
            if (oneLine <= band.rect.width) return 0f;
            title.textWrappingMode = TextWrappingModes.Normal;
            band.offsetMin = titleMin + Vector2.down * titleSecondLine;
            return titleSecondLine;
        }

        private void Unpause()
        {
            if (!holding) return;
            holding = false;
            PauseMenu.Release(this);
        }

        private void Update()
        {
            if (!showing) return;

            // The pause menu sits in front: the tutorial hides and its clock stops (and the trigger that picks a menu
            // button doesn't turn the page too) until the menu is closed.
            if (PauseMenu.IsPaused)
            {
                shownAt += Time.unscaledDeltaTime;
                buttonFrom = Time.unscaledTime + 0.3f;
                panel.alpha = 0f;
                return;
            }

            // Unscaled time: the game is paused underneath it.
            float shown = Time.unscaledTime - shownAt;
            bool ready = shown >= readingTime && !moving;
            if (continueText != null) continueText.enabled = ready && !closing;
            bool pressed = Time.unscaledTime >= buttonFrom && continueButton.action != null && continueButton.action.WasPressedThisFrame();
            if (!closing && ready && pressed) Next();
            // Left alone too long on one page: it goes away.
            else if (!closing && shown >= pageSeconds) closing = true;

            float step = fadeTime > 0f ? Time.unscaledDeltaTime / fadeTime : 1f;
            panel.alpha = Mathf.MoveTowards(panel.alpha, closing || moving ? 0f : 1f, step);
            if (closing && panel.alpha <= 0f)
            {
                panel.gameObject.SetActive(false);
                showing = false;
                Unpause();
                return;
            }
            if (moving && panel.alpha <= 0f)
            {
                moving = false;
                ShowPage();
                Place(true);
            }

            // Fading out to show the next page elsewhere: it stays where it is meanwhile.
            if (!moving) Place(false);
            if (arrow != null && arrow.gameObject.activeSelf)
                arrow.anchoredPosition = arrowHome + Vector2.down * (18f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.5f)));
        }

        // A page above something stays above it, facing the player. A page in front of the player follows the head.
        // 'now' puts it there at once (as it comes up).
        private void Place(bool now)
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return;
            var above = pages.Count > 0 ? pages[page].Above : null;
            if (above != null)
            {
                PlaceAbove(above);
                return;
            }
            FollowHead(now);
        }

        // Round the head at the head's yaw (trailing it smoothly; unscaled time, the game is paused), upright, Panel Offset
        // and Below Eyes from the eyes. Anything solid in the way: in front of it, scaled so it looks just as big.
        private void FollowHead(bool now)
        {
            float headYaw = HeadYaw();
            followYaw = now ? headYaw : Mathf.LerpAngle(followYaw, headYaw, 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime));
            var yaw = Quaternion.Euler(0f, followYaw, 0f);
            var offset = panelOffset + Vector3.down * belowEyes;

            // The way it is now, at its full distance and size: what's in the way?
            panel.transform.localScale = baseScale;
            float clear = ClearShare(yaw, offset);
            // In at once (never inside what's in the way), back out smoothly.
            if (now || clear < followShare) followShare = clear;
            else followShare = Mathf.MoveTowards(followShare, clear, backOutSpeed * Time.unscaledDeltaTime);

            // A world-space canvas is readable when its forward points away from the viewer.
            panel.transform.SetPositionAndRotation(head.position + yaw * (offset * followShare), yaw);
            panel.transform.localScale = baseScale * followShare;
        }

        // The way the head looks, flat (looking down, the head's up points forward).
        private float HeadYaw()
        {
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) return followYaw;
            return Quaternion.LookRotation(forward.normalized, Vector3.up).eulerAngles.y;
        }

        // How much of its distance the page can be out (1 = all of it): rays from the eyes to its middle, corners and edge
        // middles at full distance; the nearest solid thing one hits, less Keep Clear, is as far as it may come. Not the
        // player or what they hold, not triggers or invisible blockers. Never under Closest Distance.
        private float ClearShare(Quaternion yaw, Vector3 offset)
        {
            var rect = ((RectTransform)panel.transform).rect;
            var lossy = panel.transform.lossyScale;
            float halfWidth = rect.width * 0.5f * lossy.x;
            float halfHeight = rect.height * 0.5f * lossy.y;
            var middle = new Vector3(rect.center.x * lossy.x, rect.center.y * lossy.y, 0f);
            var eyes = head.position;
            var player = head.root;
            float share = 1f;
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    var point = eyes + yaw * (offset + middle + new Vector3(x * halfWidth, y * halfHeight, 0f));
                    var toPoint = point - eyes;
                    float length = toPoint.magnitude;
                    if (length < 0.01f) continue;
                    int count = Physics.RaycastNonAlloc(eyes, toPoint / length, hits, length + keepClear,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < count; i++)
                    {
                        var hit = hits[i];
                        if (!InTheWay(hit.collider, player)) continue;
                        share = Mathf.Min(share, (hit.distance - keepClear) / length);
                    }
                }
            }
            float closest = offset.z > 0.01f ? Mathf.Clamp01(closestDistance / offset.z) : 1f;
            return Mathf.Clamp(share, closest, 1f);
        }

        private bool InTheWay(Collider collider, Transform player)
        {
            if (collider == null || collider.transform.IsChildOf(player) || collider.transform.IsChildOf(transform)) return false;
            var body = collider.attachedRigidbody;
            // What the player holds (a weapon in front of the face) doesn't count.
            if (body != null && body.TryGetComponent(out XRBaseInteractable grab) && grab.isSelected) return false;
            if (!seen.TryGetValue(collider, out bool visible))
            {
                visible = collider.GetComponentInChildren<Renderer>() != null
                          || (body != null && body.GetComponentInChildren<Renderer>() != null);
                seen[collider] = visible;
            }
            return visible;
        }

        // Over the top of its meshes, turned to the player, as big as if it were Board Reads Like At metres away.
        private void PlaceAbove(Transform target)
        {
            float top = target.position.y;
            var middle = target.position;
            bool any = false;
            foreach (var r in target.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                var b = r.bounds;
                if (!any)
                {
                    top = b.max.y;
                    middle = b.center;
                    any = true;
                }
                else top = Mathf.Max(top, b.max.y);
            }

            var flat = Vector3.ProjectOnPlane(middle - head.position, Vector3.up);
            float distance = Mathf.Max(0.5f, flat.magnitude);
            float grow = Mathf.Clamp(distance / Mathf.Max(0.1f, boardReadsLikeAt), 1f, Mathf.Max(1f, boardMostGrowth));
            panel.transform.localScale = baseScale * grow;

            // The panel's pivot is its middle; the arrow hangs under its bottom edge.
            var rect = (RectTransform)panel.transform;
            float unit = panel.transform.lossyScale.y;
            float arrowLength = arrow != null && arrow.gameObject.activeSelf ? -arrowHome.y + arrow.rect.height : 0f;
            float lift = aboveGap + (rect.rect.height * 0.5f + arrowLength) * unit;
            var position = new Vector3(middle.x, top + lift, middle.z);
            // Readable from where the player is: its forward points away from them.
            var away = Vector3.ProjectOnPlane(position - head.position, Vector3.up);
            if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
            panel.transform.SetPositionAndRotation(position, Quaternion.LookRotation(away.normalized, Vector3.up));
        }
    }
}
