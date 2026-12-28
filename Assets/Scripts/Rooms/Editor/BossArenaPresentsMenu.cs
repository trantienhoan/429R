using UnityEditor;
using UnityEngine;

namespace Game.Rooms.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > Boss Arena Presents (user 2026-12-25): puts Boss Arena Presents on the Arena Border of
    /// Prefabs/Bases/Boss_Area, or takes it off. Prefab only (no scene change). Setting the border up again makes a new
    /// Arena Border: run this again after it.
    /// </summary>
    public static class BossArenaPresentsMenu
    {
        private const string Tag = "[Boss Arena Presents]";
        private const string Menu = "Tools/429 Game/Enemies/Boss Arena Presents/";
        private const string Arena = "Assets/Prefabs/Bases/Boss_Area.prefab", Box = "Assets/Prefabs/BedRoom/Wood_Box.prefab";

        [MenuItem(Menu + "On")] private static void OnMenu() => Debug.Log(Run(true));
        [MenuItem(Menu + "Off")] private static void OffMenu() => Debug.Log(Run(false));

        public static string Run(bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} Stop play mode first.";
            var box = AssetDatabase.LoadAssetAtPath<GameObject>(Box);
            var puff = AssetDatabase.LoadAssetAtPath<GameObject>(Game.EditorTools.ThemeRooftopTreeGiftsMenu.PuffPath);
            var root = PrefabUtility.LoadPrefabContents(Arena);
            try
            {
                var border = root.GetComponentInChildren<BossArenaBorder>(true);
                if (border == null || box == null) return $"{Tag} {Arena} has no Arena Border (Set Up Boss Arena Border), or {Box} is missing.";
                border.TryGetComponent(out BossArenaPresents presents);
                if (on)
                {
                    if (presents == null) presents = border.gameObject.AddComponent<BossArenaPresents>();
                    var so = new SerializedObject(presents);
                    so.FindProperty("box").objectReferenceValue = box;
                    so.FindProperty("puff").objectReferenceValue = puff;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                else if (presents != null) Object.DestroyImmediate(presents);
                PrefabUtility.SaveAsPrefabAsset(root, Arena);
                return $"{Tag} {(on ? "on" : "off")} {Arena}.";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
