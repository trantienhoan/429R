using UnityEditor;
using UnityEngine;

namespace Clover429
{
    /// <summary>
    /// Tools > 429 Game > Clover Knight > Boards And Level Up In Clover: ticked, the choice boards, the hats' signs and the
    /// Level Up menu wear the Clover look; unticked, their old one (Assets/Resources/Clover Look.asset, for the build too).
    /// </summary>
    public static class CloverLookMenu
    {
        private const string Item = "Tools/429 Game/Clover Knight/Boards And Level Up In Clover";
        private const string AssetPath = "Assets/Resources/Clover Look.asset";

        [MenuItem(Item, false, 60)]
        private static void Switch()
        {
            var look = AssetDatabase.LoadAssetAtPath<CloverLookSettings>(AssetPath);
            if (look == null)
            {
                Debug.LogError("[Clover] " + AssetPath + " is missing.");
                return;
            }
            Undo.RecordObject(look, "Clover look of the boards");
            look.on = !look.on;
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssetIfDirty(look);
            Debug.Log("[Clover] Boards, hat signs and Level Up: " + (look.on ? "the Clover look." : "the old look."), look);
        }

        [MenuItem(Item, true)]
        private static bool Ticked()
        {
            var look = AssetDatabase.LoadAssetAtPath<CloverLookSettings>(AssetPath);
            Menu.SetChecked(Item, look != null && look.on);
            return look != null;
        }
    }
}
