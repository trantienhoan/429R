using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Inventory
{
    /// <summary>One line of the wrist inventory: icon, name and count.</summary>
    public class WristInventoryRow : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text count;

        public void Set(ItemDefinition item, int amount) => Set(item.Icon, item.DisplayName, amount);

        /// <summary>A line for something that isn't an item (Clover Coins).</summary>
        public void Set(Sprite sign, string words, int amount)
        {
            if (icon != null)
            {
                icon.sprite = sign;
                icon.enabled = sign != null;
            }
            if (label != null) label.text = words;
            if (count != null) count.text = "x" + amount;
        }
    }
}
