using System;
using Clover429;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Leveling
{
    /// <summary>
    /// One stat's line on the Level Up menu: its name, what it gives now (only when the menu's Show Effects is on), its
    /// points, and the + button.
    /// </summary>
    public class LevelUpStatRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text effect;
        [SerializeField] private TMP_Text points;
        [SerializeField] private Button plusButton;
        [Tooltip("The row's background colour for a bonus stat.")]
        [SerializeField] private Color highlightColor = new(1f, 0.78f, 0.25f, 0.22f);

        // The Clover look (Wear, on the template: its copies keep them). Null: the plain look.
        [SerializeField, HideInInspector] private CloverFrame plate;
        [SerializeField, HideInInspector] private CloverTouch touch;
        [SerializeField, HideInInspector] private GameObject key, star;
        [SerializeField, HideInInspector] private TMP_Text sign;

        private Action onPlus;
        private Image background;
        private Color normalColor;

        private void Awake()
        {
            if (plusButton != null) plusButton.onClick.AddListener(() => onPlus?.Invoke());
            if (TryGetComponent(out background)) normalColor = background.color;
        }

        public void Set(string statName, string gives, int have, int most, bool canRaise, Action plus)
        {
            if (label != null) label.text = statName;
            if (effect != null)
            {
                // No effect: the line is off and the name sits in the middle of the row.
                effect.text = plate != null ? CloverLook.Together(gives) : gives;
                effect.gameObject.SetActive(!string.IsNullOrEmpty(gives));
            }
            if (points != null) points.text = have >= most ? "MAX" : $"{have} / {most}";
            if (plusButton != null) plusButton.interactable = canRaise;
            onPlus = plus;
            if (plate != null) Stand(have >= most, canRaise);
        }

        /// <summary>Gold background for a bonus stat, the normal one otherwise.</summary>
        public void Highlight(bool on)
        {
            if (background != null) background.color = on ? highlightColor : normalColor;
            if (plate != null) plate.Show(on ? CloverFrame.State.Lit : CloverFrame.State.Idle);
        }

        /// <summary>
        /// Puts the Clover look on the row (once, on the template): a card behind it, a gold key for its +, and a star in the
        /// key's place once the stat is as high as it goes. The button and its box stay as they were.
        /// </summary>
        public void Wear()
        {
            if (plate != null) return;
            if (TryGetComponent(out Image old)) old.enabled = false;
            plate = CloverFrame.Make(transform, "Plate", CloverFrame.Kind.Card, 16f);
            plate.transform.SetAsFirstSibling();
            plate.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            CloverLook.Dress(label, true, CloverLook.Gold);
            CloverLook.Dress(points, true, CloverLook.Ivory);
            CloverLook.Dress(effect, false, CloverLook.Ivory);
            if (effect != null) effect.fontSizeMin = 15f;
            if (plusButton == null) return;

            var box = plusButton.GetComponent<Image>();
            sign = plusButton.GetComponentInChildren<TMP_Text>(true);
            CloverLevelUp.Key(plusButton, box, sign, out var frame, out touch);
            frame.Gold = true;
            if (sign != null)
            {
                sign.fontSizeMax = 72f;
                sign.alignment = TextAlignmentOptions.CenterGeoAligned;
            }
            key = frame.transform.parent.gameObject;
            var full = CloverIcon.Make(plusButton.transform, "Full", CloverIcon.Kind.Star, CloverLook.Gold);
            full.rectTransform.sizeDelta = new Vector2(44f, 44f);
            star = full.gameObject;
            star.SetActive(false);
        }

        // To spend on: a raised gold key. No points: a flat grey one. As far as it goes: no key, a star and MAX in gold.
        private void Stand(bool full, bool canRaise)
        {
            if (points != null) points.color = full ? CloverLook.Gold : CloverLook.Ivory;
            if (touch == null) return;
            key.SetActive(!full);
            star.SetActive(full);
            if (sign != null) sign.color = canRaise ? CloverLook.StepDark : CloverLook.Ivory;
            touch.Refresh();
        }
    }
}
