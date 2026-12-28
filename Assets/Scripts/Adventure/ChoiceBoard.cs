using System;
using System.Collections.Generic;
using Clover429;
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
    /// - It wears the Clover look (Clover Look.asset; off: the plain look it had before).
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
            // Instead of a model: the shop's green Wrap, drawn (it gives Wraps, nothing to eat).
            public bool wrap;
            // A small white sign on the card, shown when it has no model (a magic candy wears its sign itself).
            public Sprite sign;
            // Asks this and wants a second press ("SURE?"). Null: one press.
            public string sure;
            // A plain button under the cards instead of a card.
            public bool small;
            // A card as wide as the board, in a row of its own under the others, without a picture (gate 1's Last Tower).
            public bool wide;
            public Color? colour;
        }

        /// <summary>The open board, or null.</summary>
        public static ChoiceBoard Current { get; private set; }
        public static bool IsOpen => Current != null;

        // A magic candy rocks this many degrees to each side (user 2026-12-24), so the sign on it can always be read.
        private const float CandyRock = 25f;
        // ... and glows by this share of its colours, so it isn't dim beside the bright board (user 2026-12-24). The candy's own
        // material has 0.13; from about 0.45 the yellow and the blue wash out in a bright room.
        private const float CandyGlow = 0.35f;
        private const float Pad = 18f, Gap = 14f, CardWidth = 224f, PictureHeight = 118f, CardHeight = 240f, SmallHeight = 58f, WideHeight = 78f;
        private const float TitleSize = 34f, LineSize = 24f, LineStep = 30f;

        private AdventureSettings.Boards look;
        // (A board whose cards have no pictures: only their words, no empty space over them.)
        private float picture = PictureHeight, cardHigh = CardHeight;
        private RectTransform panel;
        private TMP_Text titleText, lineText;
        private readonly List<Made> made = new();

        // A card or a button on it. Face: the old look's. On, touch, line and warning: the Clover look's.
        private class Made
        {
            public Choice choice;
            public Button button;
            public Image face;
            public TMP_Text label, line;
            public Color colour;
            public RectTransform on;
            public CloverTouch touch;
            public GameObject warning;
        }

        private Func<string, bool> picked;
        private float openedAt, sureUntil;
        private Choice sure;
        private bool taken;
        private Vector3? anchor;
        private Transform head;
        private Vector3 at;
        private bool placed;
        private float awaySince = -1f;

        /// <summary>Where it is, for what must not hide it (a receipt): its middle, and the height of its top edge.</summary>
        public bool Placed => placed && panel != null && panel.gameObject.activeSelf;
        public Vector3 Middle => transform.position;
        public float Top => transform.position.y + panel.rect.height * look.scale * 0.5f;

        /// <summary>The room under the words (or the cards) that was asked for (Open's Strip), to put something on that only shows. Null: none.</summary>
        public RectTransform Strip { get; private set; }

        public IReadOnlyList<string> Ids => made.ConvertAll(m => m.choice.id);
        public string Title => titleText != null ? titleText.text : "";
        public string Line => lineText != null ? lineText.text : "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>
        /// Opens a board (the one before goes). Picked gets the choice's id and says whether the board closes. Anchor: its middle
        /// stands there and doesn't follow (a pedestal). Strip: this much room under the words, across the board (see Strip); Low:
        /// under the cards instead.
        /// </summary>
        public static ChoiceBoard Open(string title, string line, IReadOnlyList<Choice> choices, Func<string, bool> picked, Vector3? anchor = null, float strip = 0f, bool low = false)
        {
            if (Current != null) Current.Close();
            title = Game.Themes.ThemeWords.Text(title);
            line = Game.Themes.ThemeWords.Text(line);
            foreach (var c in choices)
            {
                c.title = Game.Themes.ThemeWords.Text(c.title);
                c.line = Game.Themes.ThemeWords.Text(c.line);
                c.tag = Game.Themes.ThemeWords.Text(c.tag);
            }
            var go = new GameObject("Choice Board");
            var board = go.AddComponent<ChoiceBoard>();
            Current = board;
            board.look = AdventureSettings.I != null ? AdventureSettings.I.boards : new AdventureSettings.Boards();
            board.picked = picked;
            board.anchor = anchor;
            board.Build(title, line, choices, strip, low);
            board.openedAt = Time.unscaledTime;
            TrialSound.Play(board.look.openSound, board.Eyes(), board.look.volume);
            return board;
        }

        /// <summary>Other words under the title.</summary>
        public void Say(string line)
        {
            if (lineText == null) return;
            lineText.text = CloverLook.Safe(lineText.font, line);
            if (CloverLook.On && panel != null) Across(panel.sizeDelta.x - 2f * Side);
        }

        /// <summary>Shuts a choice off (it stays, dimmed), or on again; Label: other words on it.</summary>
        public void Allow(string id, bool on, string label = null)
        {
            foreach (var m in made)
            {
                if (m.choice.id != id) continue;
                m.button.interactable = on;
                if (m.touch != null) m.touch.Refresh();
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
                    Asking(m, true);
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
                Asking(m, false);
            }
        }

        private void Asking(Made m, bool sure)
        {
            if (m.touch == null)
            {
                m.face.color = sure ? look.sure : m.colour;
                return;
            }
            m.touch.Sure = sure;
            if (m.warning != null) m.warning.SetActive(sure);
            if (m.line != null) m.line.text = sure ? "Press again." : m.choice.line;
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

        private void Build(string title, string line, IReadOnlyList<Choice> choices, float strip, bool low)
        {
            Eyes();
            var cards = new List<Choice>();
            var small = new List<Choice>();
            var wide = new List<Choice>();
            foreach (var c in choices) (c.small ? small : c.wide ? wide : cards).Add(c);
            if (CloverLook.On)
            {
                BuildClover(title, line, cards, wide, small, strip, low);
                return;
            }
            if (cards.TrueForAll(c => c.model == null && !c.wrap))
            {
                picture = 8f;
                cardHigh = CardHeight - PictureHeight + picture;
            }
            int columns = cards.Count == 4 ? 2 : Mathf.Clamp(cards.Count, 0, 3);
            int rows = columns == 0 ? 0 : Mathf.CeilToInt(cards.Count / (float)columns);
            float width = Mathf.Max(columns * CardWidth + (columns - 1) * Gap + 2f * Pad, small.Count * 150f + 2f * Pad, 2f * CardWidth + Gap + 2f * Pad);
            // (Room for each of its lines, in full size.)
            float lines = string.IsNullOrEmpty(line) ? 0f : Mathf.Max(52f, line.Split('\n').Length * LineStep);
            float under = Pad + 42f + (lines > 0f ? lines + 2f : 0f) + 6f;
            float room = strip > 0f ? strip + Gap : 0f, top = under + (low ? 0f : room), more = wide.Count * (WideHeight + Gap);
            float height = top + (low ? room : 0f) + rows * (cardHigh + Gap) + more + (small.Count > 0 ? SmallHeight + Gap : 0f) + Pad - Gap;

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
            if (strip > 0f) MakeStrip(Pad, low ? top + rows * (cardHigh + Gap) + more : under, width - 2f * Pad, strip);

            for (int i = 0; i < cards.Count; i++)
            {
                int row = i / columns, inRow = Mathf.Min(columns, cards.Count - row * columns);
                float rowWidth = inRow * CardWidth + (inRow - 1) * Gap;
                float left = (width - rowWidth) * 0.5f + (i - row * columns) * (CardWidth + Gap);
                Card(cards[i], left, top + row * (cardHigh + Gap));
            }
            for (int i = 0; i < wide.Count; i++)
            {
                var c = wide[i];
                var face = Pressable(c, Pad, top + rows * (cardHigh + Gap) + i * (WideHeight + Gap), width - 2f * Pad, WideHeight);
                var label = WorldUI.CreateText("Name", face.transform, c.title, 25f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, null);
                WorldUI.Place(label, 6f, 4f, width - 2f * Pad - 18f, 34f);
                Fit(label, 12f, 25f);
                var says = WorldUI.CreateText("Line", face.transform, WideLine(c), 19f, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.88f, 0.92f, 1f), null);
                WorldUI.Place(says, 6f, 38f, width - 2f * Pad - 18f, 28f);
                Fit(says, 11f, 19f);
                Note(c, face, label);
            }
            float y = top + rows * (cardHigh + Gap) + more + (low ? room : 0f);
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

        // What a wide card says under its name: what it is, and what it gives.
        private string WideLine(Choice c) => c.line + (c.tag.Length > 0 ? $"   <color=#{ColorUtility.ToHtmlStringRGB(CloverLook.On ? CloverLook.LeafLight : look.lit)}>{c.tag}</color>" : "");

        private void MakeStrip(float left, float top, float width, float height)
        {
            var go = new GameObject("Strip", typeof(RectTransform)) { layer = panel.gameObject.layer };
            Strip = (RectTransform)go.transform;
            Strip.SetParent(panel, false);
            Strip.anchorMin = Strip.anchorMax = Strip.pivot = new Vector2(0f, 1f);
            Strip.anchoredPosition = new Vector2(left, -top);
            Strip.sizeDelta = new Vector2(width, height);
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
                var shown = ModelLook.Make(c.model, holder.transform, PictureHeight * 0.86f * look.scale, card: true);
                if (c.sign != null && shown != null) Liven(shown);
            }
            else if (c.wrap) Wrap(face.transform, -PictureHeight * 0.5f - 2f);
            // (Only for a power without a model: a magic candy wears its sign itself.)
            else if (c.sign != null)
            {
                var sign = WorldUI.CreateImage("Sign", face.transform, Color.white);
                sign.sprite = c.sign;
                WorldUI.Place(sign, 8f, 8f, 46f, 46f);
            }
            Note(c, face, label);
        }

        // The green Wrap where a model would stand.
        private static void Wrap(Transform face, float down)
        {
            var at = CloverIcon.Make(face, "Wrap", CloverIcon.Kind.Candy, Color.white).rectTransform;
            at.anchorMin = at.anchorMax = new Vector2(0.5f, 1f);
            at.sizeDelta = new Vector2(96f, 74f);
            at.anchoredPosition = new Vector2(0f, down);
        }

        private static void Liven(ModelLook candy)
        {
            candy.Rock = CandyRock;
            candy.Glow(CandyGlow);
        }

        private void Note(Choice c, Image face, TMP_Text label)
        {
            made.Add(new Made { choice = c, button = face.transform.parent.GetComponent<Button>(), face = face, label = label, colour = face.color });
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

        // ------------------------------------------------------------------------------------------------ the Clover look

        private const float Side = 26f, Head = 25f, TitleHigh = 42f, NameHigh = 33f, TagHigh = 25f, LineWide = CardWidth - 28f;
        private const float NameSize = 26f, TextSize = 20f, TagSize = 18f, LabelSize = 23f;

        // As the plain one: the same scale, pivot, columns and boxes to hit. Only each row is as tall as its words need.
        private void BuildClover(string title, string line, List<Choice> cards, List<Choice> wide, List<Choice> small, float strip, bool low)
        {
            int columns = cards.Count == 4 ? 2 : Mathf.Clamp(cards.Count, 0, 3);
            int rows = columns == 0 ? 0 : Mathf.CeilToInt(cards.Count / (float)columns);
            float width = Mathf.Max(columns * CardWidth + (columns - 1) * Gap + 2f * Side, small.Count * 150f + 2f * Side, 2f * CardWidth + Gap + 2f * Side);

            panel = WorldUI.CreatePanel("Panel", width, 100f, look.scale, Color.clear);
            panel.SetParent(transform, false);
            panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            panel.GetComponent<Canvas>().sortingOrder = 21;
            CloverLook.Panel(panel, true);

            float inside = width - 2f * Side;
            var shadow = CloverLook.Text("Title Shadow", panel, title, true, 40f, 18f, new Color(0f, 0.05f, 0.03f, 0.9f), wrap: false);
            CloverLook.Place(shadow, Side + 2f, Head + 3f, inside, TitleHigh);
            titleText = CloverLook.Text("Title", panel, title, true, 40f, 18f, CloverLook.Gold, wrap: false);
            CloverLook.Place(titleText, Side, Head, inside, TitleHigh);
            lineText = CloverLook.Text("Line", panel, line ?? "", false, LineSize, 15f, CloverLook.Ivory);
            // (Room for each of its lines in full size, those that come later too: a blank line keeps its place.)
            float lines = string.IsNullOrEmpty(line) ? 0f : Mathf.Max(CloverLook.Tall(lineText, line, LineSize, inside), line.Split('\n').Length * LineStep) + 4f;
            CloverLook.Place(lineText, Side, Head + TitleHigh - 2f, inside, Mathf.Max(LineStep, lines));
            if (lines > LineStep * 1.5f && line.IndexOf('\n') < 0) Across(CloverLook.Even(lineText, line, LineSize, inside));
            float top = Head + TitleHigh + lines + 10f;
            if (strip > 0f && !low)
            {
                MakeStrip(Side, top, inside, strip);
                top += strip + Gap;
            }

            // Every card as tall as the one with the most to say.
            bool pictures = !cards.TrueForAll(c => c.model == null && !c.wrap), tags = !cards.TrueForAll(c => string.IsNullOrEmpty(c.tag));
            float words = 0f;
            foreach (var c in cards) words = Mathf.Max(words, CloverLook.Tall(lineText, c.line, TextSize, LineWide));
            picture = pictures ? PictureHeight + 4f : 10f;
            cardHigh = Mathf.Max(96f, picture + NameHigh + words + (tags ? TagHigh + 3f : 0f) + 17f);

            for (int i = 0; i < cards.Count; i++)
            {
                int row = i / columns, inRow = Mathf.Min(columns, cards.Count - row * columns);
                float rowWidth = inRow * CardWidth + (inRow - 1) * Gap;
                float left = (width - rowWidth) * 0.5f + (i - row * columns) * (CardWidth + Gap);
                CloverCard(cards[i], left, top + row * (cardHigh + Gap), words);
            }
            float y = top + rows * (cardHigh + Gap);
            foreach (var c in wide)
            {
                var m = Plate(c, Side, y, inside, WideHeight, CloverFrame.Kind.Card);
                m.label = CloverLook.Text("Name", m.on, c.title, true, NameSize, 13f, CloverLook.Gold, wrap: false);
                CloverLook.Place(m.label, 12f, 8f, inside - 24f, NameHigh);
                m.line = CloverLook.Text("Line", m.on, WideLine(c), false, TextSize, 14f, CloverLook.Ivory, wrap: false);
                CloverLook.Place(m.line, 12f, 8f + NameHigh, inside - 24f, 27f);
                y += WideHeight + Gap;
            }
            if (strip > 0f && low)
            {
                MakeStrip(Side, y, inside, strip);
                y += strip + Gap;
            }
            float each = small.Count > 0 ? (inside - (small.Count - 1) * Gap) / small.Count : 0f;
            for (int i = 0; i < small.Count; i++)
            {
                var m = Plate(small[i], Side + i * (each + Gap), y, each, SmallHeight, CloverFrame.Kind.Key);
                m.label = CloverLook.Text("Label", m.on, small[i].title, true, LabelSize, 13f, CloverLook.Ivory, wrap: false);
                CloverLook.Place(m.label, 12f, 6f, each - 24f, SmallHeight - 14f);
            }
            panel.sizeDelta = new Vector2(width, y + (small.Count > 0 ? SmallHeight + Gap : 0f) - Gap + Side);
        }

        // The line under the title this wide, in the middle.
        private void Across(float width)
        {
            var at = lineText.rectTransform;
            at.sizeDelta = new Vector2(width, at.sizeDelta.y);
            at.anchoredPosition = new Vector2((panel.sizeDelta.x - width) * 0.5f, at.anchoredPosition.y);
        }

        private void CloverCard(Choice c, float left, float top, float words)
        {
            var m = Plate(c, left, top, CardWidth, cardHigh, CloverFrame.Kind.Card);
            var face = m.on;
            // (No picture where the others have one: its words stand in the middle.)
            float at = picture, own = CloverLook.Tall(lineText, c.line, TextSize, LineWide);
            if (c.model == null && !c.wrap)
            {
                words = own;
                at = Mathf.Max(8f, (cardHigh - NameHigh - own - (c.tag.Length > 0 ? TagHigh + 3f : 0f)) * 0.5f - 2f);
            }
            float even = CloverLook.Even(lineText, c.line, TextSize, LineWide);
            m.label = CloverLook.Text("Name", face, c.title, true, NameSize, 13f, CloverLook.Gold, wrap: false);
            CloverLook.Place(m.label, 12f, at, CardWidth - 24f, NameHigh);
            m.line = CloverLook.Text("Line", face, c.line, false, TextSize, 14f, CloverLook.Ivory, TextAlignmentOptions.Top);
            CloverLook.Place(m.line, (CardWidth - even) * 0.5f, at + NameHigh, even, words + 2f);
            if (c.tag.Length > 0)
            {
                var tag = CloverLook.Text("Tag", face, c.tag, true, TagSize, 12f, CloverLook.LeafLight, wrap: false);
                CloverLook.Place(tag, 12f, at + NameHigh + words + 3f, CardWidth - 24f, TagHigh);
            }
            if (c.model != null)
            {
                var holder = new GameObject("Model Holder", typeof(RectTransform));
                holder.transform.SetParent(face, false);
                var rect = (RectTransform)holder.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                // A little out of the card, towards the eyes. A magic candy (it has a sign) wears its sign itself (user
                // 2026-12-24: no badge beside it), so it rocks and never turns its side to you. It is long and low: made bigger.
                bool candy = c.sign != null;
                rect.anchoredPosition3D = new Vector3(0f, -PictureHeight * 0.5f - 3f, (candy ? -0.07f : -0.045f) / look.scale);
                var shown = ModelLook.Make(c.model, holder.transform, PictureHeight * (candy ? 1.05f : 0.77f) * look.scale, card: true);
                if (candy && shown != null) Liven(shown);
            }
            else if (c.wrap) Wrap(face, -PictureHeight * 0.5f - 4f);
            // (Only for a power without a model.)
            else if (c.sign != null)
            {
                var badge = CloverLook.Badge(face, c.sign, 74f, m.colour).rectTransform;
                badge.anchorMin = badge.anchorMax = new Vector2(0.5f, 1f);
                badge.anchoredPosition = new Vector2(0f, -PictureHeight * 0.5f - 6f);
            }
            if (c.sure == null) return;
            var warning = CloverIcon.Make(face, "Warning", CloverIcon.Kind.Warning, Color.white);
            CloverLook.Place(warning, 16f, 15f, 42f, 40f);
            m.warning = warning.gameObject;
            m.warning.SetActive(false);
        }

        // The box is the button, all of it (clear, but hit to its corners); what shows lies on it and never takes a hit.
        private Made Plate(Choice c, float left, float top, float width, float height, CloverFrame.Kind kind)
        {
            var box = WorldUI.CreateImage(c.id, panel, Color.clear);
            box.raycastTarget = true;
            WorldUI.Place(box, left, top, width, height);
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            string id = c.id;
            button.onClick.AddListener(() => Press(id));
            box.canvasRenderer.cullTransparentMesh = true;
            var face = (RectTransform)new GameObject("Face", typeof(RectTransform)).transform;
            face.gameObject.layer = panel.gameObject.layer;
            face.SetParent(box.transform, false);
            WorldUI.Stretch(face);
            var frame = CloverFrame.Make(face, "Plate", kind, kind == CloverFrame.Kind.Card ? 20f : 14f);
            // (A magic candy's own colour is on its sign already.)
            if (c.colour.HasValue && c.sign == null) frame.Accent = c.colour.Value;
            var m = new Made { choice = c, button = button, on = face, colour = c.colour ?? look.card, touch = CloverTouch.Add(button, face, frame) };
            made.Add(m);
            return m;
        }
    }
}
