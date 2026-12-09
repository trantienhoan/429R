using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 24 No Rugs (user 2026-12-09: "In this snowy floor, remove the matts in
    /// every rooms that have"). The four rugs (the bedroom's round rug and door mat, the living room's rug and welcome
    /// mat) are off at Christmas: their prefabs are switched off, so the rooms' spawn points (Bedroom_Matt_Pos,
    /// Bedroom_Matt_2_Pos, Livingroom_Matt_Pos, WhaleCome_Matt_Pos) make them switched off, in every room. Halloween keeps
    /// them. Theme rows (note "No Rugs"), re-runnable.
    /// </summary>
    public static class ThemeNoRugsMenu
    {
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/24 No Rugs";
        public const string Note = "No Rugs";

        private static readonly string[] Rugs =
        {
            "Assets/Prefabs/BedRoom/Bedroom_Matt.prefab",
            "Assets/Prefabs/BedRoom/Bedroom_Matt_2.prefab",
            "Assets/Prefabs/BedRoom/LivingRoom_Matt.prefab",
            "Assets/Prefabs/BedRoom/Livingroom_WhaleCome_Matt.prefab",
        };

        [MenuItem(MenuPath, false, 63)]
        private static void Menu() => Build();

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Build()
        {
            var report = new StringBuilder("[No Rugs]:");
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log(report + " not in Play mode.");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            foreach (var path in Rugs)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    report.Append(" no ").Append(path).Append(';');
                    continue;
                }
                ThemeMenu.SetActive(pack, path, "", false, Note);
                report.Append(' ').Append(System.IO.Path.GetFileNameWithoutExtension(path)).Append(" off;");
            }
            AssetDatabase.SaveAssets();
            report.Append($" theme now {ThemeMenu.Current}; the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        private static string Log(string text)
        {
            Debug.Log(text);
            return text;
        }
    }
}
