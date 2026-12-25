using Game.Inventory;
using Clover429;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.Shopping
{
    /// <summary>One line of the shop panel: icon, name and price. Clicking the line buys the item.</summary>
    public class ShopItemRow : MonoBehaviour
    {
        private static readonly Color CantAffordColor = new(1f, 0.45f, 0.45f);

        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image priceIcon;
        [SerializeField] private TMP_Text price;
        [Tooltip("Buys the item when clicked, normally the row itself. Left empty, the first button in the row is used.")]
        [SerializeField] private Button button;
        private CloverTouch touch;
        private CloverIcon wrap;
        private Color ink;

        // Keep the original XR target stationary. Only the visible row lifts with the pointer.
        internal void Dress(Color accent)
        {
            if (touch != null || !TryGetComponent(out Image hit)) return;
            if (button == null) button = GetComponent<Button>();
            if (button == null) return;
            if (TryGetComponent(out HorizontalLayoutGroup old)) old.enabled = false;
            hit.color = Color.clear;
            var face = new GameObject("Shop Face", typeof(RectTransform));
            face.layer = gameObject.layer;
            face.transform.SetParent(transform, false);
            var rect = (RectTransform)face.transform;
            CloverLook.Stretch(rect);
            var plate = CloverFrame.Make(rect, "Plate", CloverFrame.Kind.Card, 12f);
            plate.Accent = accent;
            ink = accent.a > 0f ? accent : CloverLook.Ivory;

            // Reserve the end of the row for prices, including the two-word sold-out state.
            void Place(Graphic graphic, float left, float right, float start, float end)
            {
                if (graphic == null) return;
                var r = graphic.rectTransform;
                r.SetParent(rect, false);
                r.anchorMin = new Vector2(start, 0f);
                r.anchorMax = new Vector2(end, 1f);
                r.offsetMin = new Vector2(left, 6f);
                r.offsetMax = new Vector2(right, -6f);
                graphic.raycastTarget = false;
            }
            Place(icon, 12f, 52f, 0f, 0f);
            Place(label, 60f, -104f, 0f, 1f);
            Place(priceIcon, -91f, -65f, 1f, 1f);
            wrap = MakeWrap(priceIcon);
            Place(price, -62f, -15f, 1f, 1f);
            CloverLook.Dress(label, false, ink);
            CloverLook.Dress(price, false, CloverLook.GoldLight);
            foreach (var t in new[] { label, price })
            {
                if (t == null) continue;
                t.fontStyle = FontStyles.Normal;
                t.enableAutoSizing = true;
                t.fontSizeMin = 13f;
                t.fontSizeMax = 21f;
                t.textWrappingMode = TextWrappingModes.NoWrap;
            }
            touch = CloverTouch.Add(button, rect, plate);
        }

        internal static CloverIcon MakeWrap(Image slot)
        {
            if (slot == null) return null;
            var candy = CloverIcon.Make(slot.transform, "Wrap", CloverIcon.Kind.Candy, Color.white);
            var rect = candy.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(30f, 30f);
            rect.anchoredPosition = Vector2.zero;
            return candy;
        }

        // Leave the original Image's layout slot intact. Other currencies keep their own artwork.
        internal static void CurrencyIcon(Image slot, CloverIcon candy, ItemDefinition currency, bool visible)
        {
            if (slot == null) return;
            bool useWrap = candy != null && currency != null && currency.Id == "Candy";
            slot.sprite = currency != null ? currency.Icon : null;
            slot.enabled = visible && !useWrap && slot.sprite != null;
            if (candy != null) candy.enabled = visible && useWrap;
        }

        public void Set(ItemDefinition item, int cost, ItemDefinition currency, bool soldOut, bool canAfford, UnityAction onBuy)
        {
            Show(item.Icon, Color.white, item.DisplayName, cost, currency, soldOut, canAfford, onBuy);
        }

        /// <summary>Any line: e.g. the locked special offer shows its item as a dark shape (iconTint black).</summary>
        public void Show(Sprite picture, Color iconTint, string text, int cost, ItemDefinition currency, bool soldOut, bool canAfford, UnityAction onBuy)
        {
            if (icon != null)
            {
                icon.sprite = picture;
                icon.color = iconTint;
                icon.enabled = picture != null;
            }
            if (label != null)
            {
                label.text = text;
                if (touch != null) label.color = soldOut ? CloverLook.Ivory : ink;
            }

            CurrencyIcon(priceIcon, wrap, currency, cost > 0 && !soldOut);
            if (price != null)
            {
                if (soldOut) price.text = "Sold out";
                else price.text = cost > 0 ? cost.ToString() : "Free";
                bool shortfall = !soldOut && !canAfford && cost > 0;
                if (touch != null)
                {
                    price.rectTransform.offsetMin = new Vector2(soldOut || cost <= 0 ? -102f : -62f, 6f);
                    price.color = soldOut ? CloverLook.Ivory : shortfall ? CloverLook.Peach : CloverLook.GoldLight;
                }
                else price.color = shortfall ? CantAffordColor : Color.white;
            }

            if (button == null) button = GetComponentInChildren<Button>(true);
            if (button != null)
            {
                // Still clickable when too expensive, so clicking can say how much more is needed.
                button.interactable = !soldOut;
                if (touch != null) touch.Refresh();
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(onBuy);
            }
        }

        /// <summary>Tints the row's faint background (its button's colours, each keeping its see-through), e.g. a candy row.</summary>
        public void Tint(Color tint)
        {
            if (button == null) button = GetComponentInChildren<Button>(true);
            if (button == null) return;
            var colors = button.colors;
            colors.normalColor = Recolor(colors.normalColor, tint);
            colors.highlightedColor = Recolor(colors.highlightedColor, tint);
            colors.pressedColor = Recolor(colors.pressedColor, tint);
            colors.selectedColor = Recolor(colors.selectedColor, tint);
            colors.disabledColor = Recolor(colors.disabledColor, tint);
            button.colors = colors;
        }

        private static Color Recolor(Color from, Color tint) => new(tint.r, tint.g, tint.b, from.a);
    }
}
