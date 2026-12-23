using System;
using System.Collections.Generic;
using Game.Bonus;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Game.Adventure
{
    /// <summary>
    /// The one board every choice of the Adventure and the gates is made on (docs/429-Adventure-and-Gates.md): a title, a line,
    /// cards with a small model, a name, what it is and what it gives, and plain buttons under them. Pointed at and clicked or
    /// touched, like the game's other menus, with either hand, sitting or standing: it opens in front of the eyes at their
    /// height, and comes along when the player walks off.
    /// - It never chooses by itself: no clock, and presses in its first moment don't count (the one that opened it).
    /// - A choice with no way back asks SURE? and wants a second press.
    /// - One press is one choice: once taken, everything else on it is dead.
    /// - Only one is open at a time; it hides while the pause menu or a notice is up.
    /// </summary>
    public class ChoiceBoard : MonoBehaviour
    {
        public class Choice
        {
            public string id;
            public string title;
            public string line = "";
            // What it gives or whether it counts ("Campaign rewards", "Practice: nothing counts").
            public string tag = "";
            public GameObject model;
            // A small white sign in the card's corner, next to the model.
            public Sprite sign;
            // Asks this and wants a second press ("SURE?"). Null: one press.
            public string sure;
            // A plain button under the cards instead of a card.
            public bool small;
            public Color? colour;
        }

        /// <summary>The open board, or null.</summary>
        public static ChoiceBoard Current { get; private set; }
        public static bool IsOpen => Current != null;

        private const float Pad = 18f, Gap = 14f, CardWidth = 224f, PictureHeight = 118f, CardHeight = 240f, SmallHeight = 58f;
        private const float TitleSize = 34f, LineSize = 24f, LineStep = 30f;

        private AdventureSettings.Boards look;
        // (A board whose cards have no pictures: only their words, no empty space over them.)
        private float picture = PictureHeight, cardHigh = CardHeight;
        private RectTransform panel;
        private TMP_Text titleText, lineText;
        private readonly List<(Choice choice, Button button, Image face, TMP_Text label, Color colour)> made = new();
        private Func<string, bool> picked;
        private float openedAt, sureUntil;
        private Choice sure;
        private bool taken;
        private Vector3? anchor;
        private Transform head;
        private Vector3 at;
        private bool placed;
        private float awaySince = -1f;

        public IReadOnlyList<string> Ids => made.ConvertAll(m => m.choice.id);
        public string Title => titleText != null ? titleText.text : "";
        public string Line => lineText != null ? lineText.text : "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>
        /// Opens a board (the one before goes). Picked gets the choice's id and says whether the board closes. Anchor: its middle
        /// stands there and doesn't follow (a pedestal).
        /// </summary>
        public static ChoiceBoard Open(string title, string line, IReadOnlyList<Choice> choices, Func<string, bool> picked, Vector3? anchor = null)
        {
            if (Current != null) Current.Close();
            var go = new GameObject("Choice Board");
            var board = go.AddComponent<ChoiceBoard>();
            Current = board;
            board.look = AdventureSettings.I != null ? AdventureSettings.I.boards : new AdventureSettings.Boards();
            board.picked = picked;
            board.anchor = anchor;
            board.Build(title, line, choices);
            board.openedAt = Time.unscaledTime;
            TrialSound.Play(board.look.openSound, board.Eyes(), board.look.volume);
            return board;
        }

        /// <summary>Other words under the title.</summary>
        public void Say(string line)
        {
            if (lineText != null) lineText.text = line;
        }

        /// <summary>Shuts a choice off (it stays, dimmed), or on again; Label: other words on it.</summary>
        public void Allow(string id, bool on, string label = null)
        {
            foreach (var m in made)
            {
                if (m.choice.id != id) continue;
                m.button.interactable = on;
                if (label != null)
                {
                    m.choice.title = label;
                    m.label.text = label;
                }
            }
        }

        public void Close()
        {
            taken = true;
            if (Current == this) Current = null;
            if (this != null) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        /// <summary>A press on a choice (also for tests). False: it didn't count.</summary>
        public bool Press(string id)
        {
            if (taken || Time.unscaledTime < openedAt + look.readySeconds || !panel.gameObject.activeSelf) return false;
            foreach (var m in made)
            {
                if (m.choice.id != id || !m.button.interactable) continue;
                TrialSound.Play(look.pressSound, m.button.transform.position, look.volume);
                if (m.choice.sure != null && sure != m.choice)
                {
                    Calm();
                    sure = m.choice;
                    sureUntil = Time.unscaledTime + look.sureSeconds;
                    // (The same finger still on it isn't the second press.)
                    openedAt = Time.unscaledTime;
                    m.label.text = m.choice.sure;
                    m.face.color = look.sure;
                    return true;
                }
                taken = true;
                bool close = true;
                try { close = picked == null || picked(id); }
                catch (Exception e) { Debug.LogException(e); }
                if (this == null) return true;
                if (close) Close();
                else
                {
                    taken = false;
                    Calm();
                    openedAt = Time.unscaledTime;
                }
                return true;
            }
            return false;
        }

        // SURE? goes back to the choice's own words.
        private void Calm()
        {
            sure = null;
            foreach (var m in made)
            {
                m.label.text = m.choice.title;
                m.face.color = m.colour;
            }
        }

        private Vector3 Eyes()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            return head != null ? head.position : transform.position;
        }

        private void LateUpdate()
        {
            bool show = !Game.Menus.PauseMenu.IsPaused && !Game.Menus.PauseMenu.IsHeld;
            if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            if (!show || (head == null && Eyes() == transform.position && head == null)) return;
            if (sure != null && Time.unscaledTime > sureUntil) Calm();
            Place();
        }

        // In front of the eyes, a little under them; anchored: over its anchor.
        private void Place()
        {
            float high = panel.rect.height * look.scale;
            if (!placed) at = Wanted(high);
            else if (anchor.HasValue) at = Wanted(high);
            else
            {
                var off = at - head.position;
                off.y = 0f;
                var ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                // Walked off, turned away, sat down or stood up.
                bool away = off.magnitude > look.followBeyond || off.magnitude < 0.25f || Vector3.Angle(ahead, off) > 75f ||
                            Mathf.Abs(at.y - Wanted(high).y) > 0.3f;
                if (!away) awaySince = -1f;
                else if (awaySince < 0f) awaySince = Time.unscaledTime;
                else if (Time.unscaledTime - awaySince > 1f)
                {
                    at = Wanted(high);
                    awaySince = -1f;
                }
            }
            transform.position = placed ? Vector3.Lerp(transform.position, at, 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime)) : at;
            placed = true;
            panel.position = transform.position + Vector3.down * (high * 0.5f);
            var from = transform.position - head.position;
            if (from.sqrMagnitude < 0.0001f) return;
            // Upright, tipped a little to eyes above or under it.
            var turn = Quaternion.LookRotation(from, Vector3.up).eulerAngles;
            float tip = Mathf.Clamp(Mathf.DeltaAngle(0f, turn.x), -20f, 20f);
            panel.rotation = Quaternion.Euler(tip, turn.y, 0f);
        }

        private Vector3 Wanted(float high)
        {
            var eyes = head.position;
            if (anchor.HasValue) return new Vector3(anchor.Value.x, Mathf.Max(anchor.Value.y, eyes.y - look.underEyes), anchor.Value.z);
            var ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.ProjectOnPlane(head.up, Vector3.up);
            var spot = eyes + ahead.normalized * look.distance + Vector3.down * look.underEyes;
            // Not in the floor, sitting low.
            float floor = Floor();
            spot.y = Mathf.Max(spot.y, floor + high * 0.5f + 0.35f);
            return spot;
        }

        private float Floor()
        {
            var rig = head.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            return rig != null ? rig.transform.position.y : head.position.y - 1.6f;
        }

        // ------------------------------------------------------------------------------------------------ building it

        private void Build(string title, string line, IReadOnlyList<Choice> choices)
        {
            Eyes();
            var cards = new List<Choice>();
            var small = new List<Choice>();
            foreach (var c in choices) (c.small ? small : cards).Add(c);
            if (cards.TrueForAll(c => c.model == null))
            {
                picture = 8f;
                cardHigh = CardHeight - PictureHeight + picture;
            }
            int columns = cards.Count == 4 ? 2 : Mathf.Clamp(cards.Count, 0, 3);
            int rows = columns == 0 ? 0 : Mathf.CeilToInt(cards.Count / (float)columns);
            float width = Mathf.Max(columns * CardWidth + (columns - 1) * Gap + 2f * Pad, small.Count * 150f + 2f * Pad, 2f * CardWidth + Gap + 2f * Pad);
            // (Room for each of its lines, in full size.)
            float lines = string.IsNullOrEmpty(line) ? 0f : Mathf.Max(52f, line.Split('\n').Length * LineStep);
            float top = Pad + 42f + (lines > 0f ? lines + 2f : 0f) + 6f;
            float height = top + rows * (cardHigh + Gap) + (small.Count > 0 ? SmallHeight + Gap : 0f) + Pad - Gap;

            panel = WorldUI.CreatePanel("Panel", width, height, look.scale, look.back);
            panel.SetParent(transform, false);
            panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            panel.GetComponent<Canvas>().sortingOrder = 21;

            titleText = WorldUI.CreateText("Title", panel, title, TitleSize, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, null);
            WorldUI.Place(titleText, Pad, Pad - 4f, width - 2f * Pad, 44f);
            Fit(titleText, 16f, TitleSize);
            lineText = WorldUI.CreateText("Line", panel, line ?? "", LineSize, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.85f, 0.9f, 1f), null);
            WorldUI.Place(lineText, Pad, Pad + 42f, width - 2f * Pad, Mathf.Max(52f, lines));
            Fit(lineText, 13f, LineSize);

            for (int i = 0; i < cards.Count; i++)
            {
                int row = i / columns, inRow = Mathf.Min(columns, cards.Count - row * columns);
                float rowWidth = inRow * CardWidth + (inRow - 1) * Gap;
                float left = (width - rowWidth) * 0.5f + (i - row * columns) * (CardWidth + Gap);
                Card(cards[i], left, top + row * (cardHigh + Gap));
            }
            float y = top + rows * (cardHigh + Gap);
            float each = small.Count > 0 ? (width - 2f * Pad - (small.Count - 1) * Gap) / small.Count : 0f;
            for (int i = 0; i < small.Count; i++)
            {
                var c = small[i];
                var face = Pressable(c, Pad + i * (each + Gap), y, each, SmallHeight);
                var label = WorldUI.CreateText("Label", face.transform, c.title, 22f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, null);
                WorldUI.Stretch(label.rectTransform);
                label.margin = new Vector4(6f, 2f, 6f, 2f);
                Fit(label, 12f, 22f);
                Note(c, face, label);
            }
        }

        private void Card(Choice c, float left, float top)
        {
            var face = Pressable(c, left, top, CardWidth, cardHigh);
            var label = WorldUI.CreateText("Name", face.transform, c.title, 25f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, null);
            WorldUI.Place(label, 6f, picture + 2f, CardWidth - 18f, 34f);
            Fit(label, 12f, 25f);
            var line = WorldUI.CreateText("Line", face.transform, c.line, 19f, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.88f, 0.92f, 1f), null);
            WorldUI.Place(line, 6f, picture + 36f, CardWidth - 18f, 50f);
            Fit(line, 11f, 19f);
            var tag = WorldUI.CreateText("Tag", face.transform, c.tag, 17f, FontStyles.Bold, TextAlignmentOptions.Center, look.lit, null);
            WorldUI.Place(tag, 6f, picture + 88f, CardWidth - 18f, 26f);
            Fit(tag, 10f, 17f);
            if (c.model != null)
            {
                var holder = new GameObject("Model Holder", typeof(RectTransform));
                holder.transform.SetParent(face.transform, false);
                var rect = (RectTransform)holder.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                // A little out of the card, towards the eyes.
                rect.anchoredPosition3D = new Vector3(0f, -PictureHeight * 0.5f - 2f, -0.055f / look.scale);
                ModelLook.Make(c.model, holder.transform, PictureHeight * 0.86f * look.scale, card: true);
                if (c.sign != null)
                {
                    var sign = WorldUI.CreateImage("Sign", face.transform, Color.white);
                    sign.sprite = c.sign;
                    WorldUI.Place(sign, 8f, 8f, 46f, 46f);
                }
            }
            Note(c, face, label);
        }

        private void Note(Choice c, Image face, TMP_Text label)
        {
            made.Add((c, face.transform.parent.GetComponent<Button>(), face, label, face.color));
        }

        // The frame is the button (its edge lights when pointed at); the face lies on it.
        private Image Pressable(Choice c, float left, float top, float width, float height)
        {
            var colour = c.colour ?? look.card;
            var frame = WorldUI.CreateImage(c.id, panel, Color.white);
            frame.raycastTarget = true;
            WorldUI.Place(frame, left, top, width, height);
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            var colours = ColorBlock.defaultColorBlock;
            colours.normalColor = Color.Lerp(colour, Color.white, 0.3f);
            colours.selectedColor = colours.normalColor;
            colours.highlightedColor = look.lit;
            colours.pressedColor = Color.white;
            colours.disabledColor = new Color(0.3f, 0.3f, 0.35f, 0.6f);
            colours.fadeDuration = 0.08f;
            button.colors = colours;
            string id = c.id;
            button.onClick.AddListener(() => Press(id));
            var face = WorldUI.CreateImage("Face", frame.transform, colour);
            var rect = face.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(3f, 3f);
            rect.offsetMax = new Vector2(-3f, -3f);
            return face;
        }

        private static void Fit(TMP_Text text, float least, float most)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = least;
            text.fontSizeMax = most;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }
    }
}
