using UnityEditor;
using UnityEngine;

namespace Game.Story.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Story > Fairy's Last Chance: Set Up (owner, 2026-12-29). Makes Assets/Resources/Fairy Last
    /// Chance.asset if it's missing and fills in the Fairy; the numbers already there stay.
    /// </summary>
    public static class FairyLastChanceMenu
    {
        private const string Asset = "Assets/Resources/" + FairyLastChanceSettings.ResourceName + ".asset";
        private const string Fairy = "Assets/Prefabs/Player/Fairy.prefab";

        [MenuItem("Tools/429 Game/Story/Fairy's Last Chance: Set Up")]
        public static void SetUp()
        {
            var s = AssetDatabase.LoadAssetAtPath<FairyLastChanceSettings>(Asset);
            if (s == null)
            {
                s = ScriptableObject.CreateInstance<FairyLastChanceSettings>();
                AssetDatabase.CreateAsset(s, Asset);
            }
            if (s.fairy == null) s.fairy = AssetDatabase.LoadAssetAtPath<GameObject>(Fairy);
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
            Debug.Log($"[Fairy] Last chance: {(s.on ? "on" : "OFF")}, {s.chance:P0}, {s.healthShare:P0} health, the Fairy {(s.fairy != null ? "in" : "MISSING")}.", s);
        }

        [MenuItem("Tools/429 Game/Story/Fairy's Last Chance: Set Up", true)]
        private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
