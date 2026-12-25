using Game.Menus;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Menu > Add Bonus Round Tip (user pick A1, 2026-12-15: "Tell the player" how a bonus round is
    /// earned). Adds one tip and its hint to the knight's Tip Board (Knight.prefab), at the end of its list, if that tip
    /// isn't there yet; the user's own tips are never changed. Re-runnable: a second run finds the tip and does nothing.
    /// Not per theme (the board has no theme lines).
    /// Since 2026-12-24 the card that shows is the Tip Catalog's (bonus-round); this one is for when the catalog is off.
    /// </summary>
    public static class BonusRoundTipMenu
    {
        private const string KnightPath = "Assets/Prefabs/Player/Knight.prefab";
        public const string Tip = "Beat every bug in a room before you take its seed";
        public const string Hint = "You get a BONUS ROUND!";

        [MenuItem("Tools/429 Game/Menu/Add Bonus Round Tip")]
        public static void Add()
        {
            var root = PrefabUtility.LoadPrefabContents(KnightPath);
            string result;
            try
            {
                var board = root.GetComponentInChildren<TipBoard>(true);
                if (board == null)
                {
                    Debug.LogWarning("[Tip Board] No Tip Board on " + KnightPath + ": run Set Up Knight Tip Board first.");
                    return;
                }
                var so = new SerializedObject(board);
                var tips = so.FindProperty("tips");
                var hints = so.FindProperty("hints");
                if (tips == null || hints == null)
                {
                    Debug.LogError("[Tip Board] The Tip Board script is missing its tip fields.", board);
                    return;
                }
                for (int i = 0; i < tips.arraySize; i++)
                {
                    if (tips.GetArrayElementAtIndex(i).stringValue != Tip) continue;
                    Debug.Log("[Tip Board] The bonus round tip is there already (tip " + (i + 1) + "): nothing changed.");
                    return;
                }
                int at = tips.arraySize;
                tips.arraySize++;
                tips.GetArrayElementAtIndex(at).stringValue = Tip;
                // Hints go by the same place as their tip (an empty hint for any tip before it that has none).
                if (hints.arraySize < at + 1) hints.arraySize = at + 1;
                hints.GetArrayElementAtIndex(at).stringValue = Hint;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, KnightPath);
                result = "added tip " + (at + 1) + ": \"" + Tip + "\" (hint \"" + Hint + "\")";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Tip Board] " + result);
            if (AssetDatabase.LoadAssetAtPath<TipCatalog>(TipCatalogSetup.AssetPath) != null) TipCatalogSetup.SetUp();
        }
    }
}
