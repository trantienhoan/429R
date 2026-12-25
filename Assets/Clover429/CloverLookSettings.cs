using TMPro;
using UnityEngine;

namespace Clover429
{
    /// <summary>
    /// The Clover look of the choice boards, the hats' signs, the gates' pan label and the Level Up menu
    /// (Assets/Resources/Clover Look.asset). Off: their old look, for whatever opens next (the Level Up menu: from the next
    /// start of the game). Only the look: what they ask, give and save is the same either way.
    /// </summary>
    [CreateAssetMenu(menuName = "429 Game/Clover Look", fileName = "Clover Look")]
    public sealed class CloverLookSettings : ScriptableObject
    {
        [Tooltip("The Clover look on, or the old look (also Tools > 429 Game > Clover Knight > Boards And Level Up).")]
        public bool on = true;
        [Tooltip("Names and titles. Empty: the game's own font.")]
        public TMP_FontAsset titleFont;
        [Tooltip("What's read: lines, descriptions, numbers. Empty: the game's own font.")]
        public TMP_FontAsset bodyFont;
    }
}
