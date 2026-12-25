using System;
using System.Collections.Generic;
using Clover429;
using Game.Themes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Menus
{
    /// <summary>
    /// The tutorial pictures drawn again on 2026-12-24 (docs/429-Hands-and-Tips.md): Tutorial Notice's pages and the walk's
    /// two signs show these in place of the old pictures of the same name, with the words on them as live text (so no word
    /// is part of a picture). The old pictures stay where they were. Resources/Tutorial Pictures; On off: the old ones.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Menu/Tutorial Pictures", fileName = "Tutorial Pictures")]
    public class TutorialPictures : ScriptableObject
    {
        public const string ResourcePath = "Tutorial Pictures";
        // What the labels' places are measured on.
        private const float Wide = 1024f, High = 576f;
        private const string LabelName = "Picture Label";

        [Serializable]
        public class Label
        {
            public string words;
            [Tooltip("Its middle on the picture (1024 x 576), from the top left.")]
            public Vector2 at;
            public float size = 44f;
            public Color colour = new(1f, 0.784f, 0.275f);
        }

        [Serializable]
        public class Entry
        {
            [Tooltip("The old picture's name.")]
            public string replaces;
            public Texture2D picture;
            [Tooltip("On Christmas. Empty: the same one.")]
            public Texture2D christmas;
            public List<Label> labels = new();
        }

        [Tooltip("Untick to go back to the old pictures.")]
        public bool on = true;
        public List<Entry> pictures = new();

        private static TutorialPictures instance;
        private static bool looked;
        private static Material outlined;
        private static TMP_FontAsset outlinedFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            looked = false;
            outlined = null;
            outlinedFont = null;
        }

        /// <summary>This picture as it's drawn now (its texture swapped, its labels put on), or left as it is.</summary>
        public static void Dress(RawImage image)
        {
            if (image == null) return;
            for (int i = image.transform.childCount - 1; i >= 0; i--)
            {
                var old = image.transform.GetChild(i);
                if (old.name != LabelName) continue;
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            if (instance == null && !looked)
            {
                looked = true;
                instance = Resources.Load<TutorialPictures>(ResourcePath);
            }
            if (instance == null || !instance.on || image.texture == null) return;
            foreach (var entry in instance.pictures)
            {
                if (entry.replaces != image.texture.name || entry.picture == null) continue;
                image.texture = entry.christmas != null && ThemeState.Is("Christmas") ? entry.christmas : entry.picture;
                foreach (var label in entry.labels) Put(image, label);
                return;
            }
        }

        private static void Put(RawImage image, Label label)
        {
            if (string.IsNullOrEmpty(label.words)) return;
            float scale = image.rectTransform.rect.height / High;
            var text = CloverLook.Text(LabelName, image.transform, label.words, true, label.size * scale, label.size * scale * 0.6f, label.colour,
                TextAlignmentOptions.Center, false);
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(label.at.x / Wide, 1f - label.at.y / High);
            rect.sizeDelta = new Vector2(360f * scale, label.size * 1.4f * scale);
            rect.anchoredPosition = Vector2.zero;
            // Dark round the letters, so they read on any part of the picture.
            if (Outlined(text.font) != null) text.fontSharedMaterial = outlined;
        }

        // The letters' font with a dark edge, one for all labels. (Text.outlineWidth fails while the notice is still off.)
        private static Material Outlined(TMP_FontAsset font)
        {
            if (font == null || font.material == null) return null;
            if (outlined != null && outlinedFont == font) return outlined;
            if (outlined != null) Destroy(outlined);
            outlinedFont = font;
            outlined = new Material(font.material) { name = "Picture Label" };
            outlined.EnableKeyword("OUTLINE_ON");
            outlined.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            outlined.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(24, 16, 10, 255));
            return outlined;
        }
    }
}
