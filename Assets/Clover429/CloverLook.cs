using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Clover429
{
    /// <summary>
    /// The Clover pieces the game's own panels are built from (the choice boards, the hats' signs, the Level Up menu): the
    /// colours, a gold-rimmed panel face with its clover crest, texts, icons and badges. The pause menu and the notices have
    /// their own (Clover Pause, Clover Notice Skin). Only draws: nothing here opens, closes, asks or saves, and nothing it
    /// makes can be hit by a pointer.
    /// </summary>
    public static class CloverLook
    {
        public static readonly Color Deep = Hex(0x073A27), Enamel = Hex(0x0B4A33), Shade = Hex(0x04301F), Emerald = Hex(0x0D664C), EmeraldLight = Hex(0x14805F);
        public static readonly Color Gold = Hex(0xFFD34D), GoldDark = Hex(0xA8781A), GoldLight = Hex(0xFFE9A0), GoldWarm = Hex(0xE0A92C), GoldLine = Hex(0x5E4210);
        public static readonly Color Ivory = Hex(0xFFF3D4), Leaf = Hex(0x5CC93B), LeafDark = Hex(0x174F14), LeafLight = Hex(0x9BE878);
        public static readonly Color Step = Hex(0x032418), StepDark = Hex(0x021A11), Dull = Hex(0x5A8573);
        public static readonly Color Peach = Hex(0xFFB48C), Danger = Hex(0xB5382E), DangerDark = Hex(0x55140F);

        /// <summary>How far inside a panel's edge its gold rim and dark step reach.</summary>
        public const float Rim = 10.5f;

        private const string ResourceName = "Clover Look";
        private static CloverLookSettings settings;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            settings = null;
            looked = false;
        }

        public static CloverLookSettings Settings
        {
            get
            {
                if (settings == null && !looked)
                {
                    looked = true;
                    settings = Resources.Load<CloverLookSettings>(ResourceName);
                }
                return settings;
            }
        }

        /// <summary>The Clover look, or (false) the old one.</summary>
        public static bool On => Settings == null || Settings.on;

        public static TMP_FontAsset TitleFont => Settings != null && Settings.titleFont != null ? Settings.titleFont : TMP_Settings.defaultFontAsset;
        public static TMP_FontAsset BodyFont => Settings != null && Settings.bodyFont != null ? Settings.bodyFont : TMP_Settings.defaultFontAsset;

        /// <summary>A panel's face behind everything on it, and (crest) the clover on its top edge.</summary>
        public static CloverFrame Panel(RectTransform panel, bool crest, float cut = 30f, float crestSize = 58f)
        {
            var face = CloverFrame.Make(panel, "Clover Face", CloverFrame.Kind.Panel, cut);
            face.transform.SetAsFirstSibling();
            if (!crest) return face;
            var clover = CloverIcon.Make(panel, "Clover Crest", CloverIcon.Kind.Crest, Color.white);
            var at = clover.rectTransform;
            at.anchorMin = at.anchorMax = new Vector2(0.5f, 1f);
            at.sizeDelta = new Vector2(crestSize * 1.16f, crestSize);
            at.anchoredPosition = new Vector2(0f, crestSize * 0.12f);
            clover.transform.SetSiblingIndex(1);
            return face;
        }

        /// <summary>A text: Title in the names' font, else in the reading font. It shrinks to its least size, and is never cut off.</summary>
        public static TMP_Text Text(string name, Transform parent, string words, bool title, float size, float least, Color colour,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool wrap = true)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            Dress(text, title, colour);
            text.text = Safe(text.font, words);
            text.fontSize = size;
            text.alignment = align;
            text.raycastTarget = false;
            text.enableAutoSizing = true;
            text.fontSizeMin = least;
            text.fontSizeMax = size;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        /// <summary>Font and colour only (a text that was there already).</summary>
        public static void Dress(TMP_Text text, bool title, Color colour)
        {
            if (text == null) return;
            var font = title ? TitleFont : BodyFont;
            if (font != null && text.font != font) text.font = font;
            text.color = colour;
        }

        /// <summary>The theme's words (snowballs for pumpkins on Christmas). The fonts have no round dot: a raised full stop
        /// stands in for it.</summary>
        public static string Safe(TMP_FontAsset font, string words)
        {
            words = Game.Themes.ThemeWords.Text(words);
            return string.IsNullOrEmpty(words) || words.IndexOf('\u2022') < 0 || font == null || font.HasCharacter('\u2022') ? words
                : words.Replace("\u2022", "<voffset=0.22em><b>.</b></voffset>");
        }

        /// <summary>The last two words stay on one line: no lonely number at the end.</summary>
        public static string Together(string words)
        {
            if (string.IsNullOrEmpty(words)) return words;
            int last = words.LastIndexOf(' ');
            int from = last > 0 ? words.LastIndexOf(' ', last - 1) : -1;
            return from < 0 ? words : words.Substring(0, from + 1) + "<nobr>" + words.Substring(from + 1) + "</nobr>";
        }

        /// <summary>How tall these words are in this text's font, this size and width (it isn't changed).</summary>
        public static float Tall(TMP_Text like, string words, float size, float width)
        {
            if (string.IsNullOrEmpty(words)) return 0f;
            // (It measures at its own largest size: the same shape, scaled.)
            float by = like.fontSizeMax / size;
            return like.GetPreferredValues(Safe(like.font, words), width * by, float.PositiveInfinity).y / by;
        }

        /// <summary>The narrowest width that keeps these words on as few lines: no single word left alone on the last one.</summary>
        public static float Even(TMP_Text like, string words, float size, float width)
        {
            float tall = Tall(like, words, size, width);
            if (tall < size * 1.6f) return width;
            float least = width * 0.5f, most = width;
            for (int i = 0; i < 6; i++)
            {
                float middle = (least + most) * 0.5f;
                if (Tall(like, words, size, middle) > tall + 1f) least = middle;
                else most = middle;
            }
            return Mathf.Min(width, most + 2f);
        }

        /// <summary>
        /// A small icon and its words after it, in one row this far in from the parent's top left corner (centred: in the
        /// middle of the width). Returns how tall it is: at least High, more when the words need a second line.
        /// </summary>
        public static float IconRow(Transform parent, CloverIcon.Kind kind, string words, bool title, float size, Color colour,
            float left, float top, float width, float high, bool centred)
        {
            const float gap = 9f;
            float icon = high * (kind == CloverIcon.Kind.Candy ? 1.3f : 1f), room = width - icon - gap;
            var text = Text(kind + " Text", parent, words, title, size, size * 0.7f, colour, TextAlignmentOptions.Left);
            float tall = Mathf.Max(high, Tall(text, words, size, room));
            if (centred)
            {
                float own = Mathf.Min(room, text.GetPreferredValues(text.text, float.PositiveInfinity, float.PositiveInfinity).x + 2f);
                left += (room - own) * 0.5f;
                room = own;
            }
            var sign = CloverIcon.Make(parent, kind + " Icon", kind, Color.white);
            Place(sign, left, top + (tall - high) * 0.5f, icon, high);
            Place(text, left + icon + gap, top, room, tall);
            return tall;
        }

        /// <summary>A white sign on a round gold-ringed badge.</summary>
        public static CloverIcon Badge(Transform parent, Sprite sign, float size, Color colour)
        {
            Color.RGBToHSV(colour, out float h, out float s, out float v);
            var badge = CloverIcon.Make(parent, "Sign", CloverIcon.Kind.Badge, Color.HSVToRGB(h, s, Mathf.Clamp(v, 0.35f, 0.62f)));
            badge.rectTransform.sizeDelta = new Vector2(size, size);
            var go = new GameObject("Picture", typeof(RectTransform));
            go.layer = badge.gameObject.layer;
            go.transform.SetParent(badge.transform, false);
            var picture = go.AddComponent<Image>();
            picture.sprite = sign;
            picture.raycastTarget = false;
            picture.rectTransform.sizeDelta = new Vector2(size * 0.56f, size * 0.56f);
            return badge;
        }

        public static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>This far in from its parent's top left corner.</summary>
        public static void Place(Graphic graphic, float left, float top, float width, float height)
        {
            var rect = graphic.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
