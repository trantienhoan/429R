using System.Linq;
using Game.Runner;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 20 Back Road Snow (user, 2026-12-09: the back road runner's road under
    /// snow, picked from the road mock-ups). One row on Resources/Back Road Look.asset: its Floor is empty on Halloween
    /// (the runner's own Green Hallway Floor) and Room_Snow_Floor_Mat_Xmas (the rooms' snow floor, Christmas Setup 5) on
    /// Christmas. The Halloween value is known (empty), so this one runs on either theme; on Christmas it puts the snow
    /// on at once. Safe to run again. Makes the look asset first if it isn't there (Runner > Set Up Back Road Look).
    /// </summary>
    public static class ThemeBackRoadSnowMenu
    {
        private const string Tag = "[Back Road Snow]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/20 Back Road Snow";
        public const string Note = "Back Road Snow";
        private const string Property = "floor";

        [MenuItem(MenuPath, false, 59)]
        private static void Menu() => Build();

        /// <summary>Adds (or updates) the row. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var snow = AssetDatabase.LoadAssetAtPath<Material>(ChristmasThemeSetup.RoomSnowFloorMatPath);
            if (snow == null) return Log($"missing {ChristmasThemeSetup.RoomSnowFloorMatPath} (Christmas Setup 5 makes it).");
            var look = BackRoadLookMenu.Settings(false, out _);
            if (look == null)
            {
                Debug.Log(BackRoadLookMenu.Build());
                look = BackRoadLookMenu.Settings(false, out _);
            }
            if (look == null) return Log("couldn't make " + BackRoadLookMenu.SettingsPath);

            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            bool had = pack.swaps.Any(r => r.asset == look && r.property == Property);
            if (!had)
            {
                // The row records what's there now as the Halloween value: that's always empty (the runner's own floor).
                var so = new SerializedObject(look);
                var p = so.FindProperty(Property);
                if (p == null) return Log($"Back Road Look has no '{Property}'.");
                if (p.objectReferenceValue != null)
                {
                    p.objectReferenceValue = null;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            ThemeMenu.SetOnAsset(pack, look, Property, ThemeValueKind.Object, snow, note: Note + ": the road's floor");
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            var now = new SerializedObject(look).FindProperty(Property).objectReferenceValue;
            return Log($"{(had ? "updated" : "added")} the row (Back Road Look Floor: Halloween empty, Christmas {snow.name}). " +
                       $"Theme now {ThemeMenu.Current}: Floor = {(now != null ? now.name : "empty")}. The Christmas pack has {pack.swaps.Count} rows.");
        }

        private static string Log(string message)
        {
            string s = $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
