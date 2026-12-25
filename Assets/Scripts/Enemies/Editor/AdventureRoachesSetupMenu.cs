using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Makes Resources/Adventure Roaches, the later rooms' cockroaches (user, 2026-12-24, docs/429-Cockroach-Upgrade.md):
    /// more health and a little faster, with a Panic Run or Play Dead low on health. Re-runnable: an asset that's there
    /// keeps its numbers and switches; only a missing row or prefab link is filled in again. It changes no prefab.
    /// Tools > 429 Game > Enemies > Set Up Adventure Roaches.
    /// </summary>
    public static class AdventureRoachesSetupMenu
    {
        private const string AssetPath = "Assets/Resources/" + AdventureRoaches.ResourceName + ".asset";
        private const string BugFolder = "Assets/Prefabs/Enemies/Enemies_Smarter/";

        [MenuItem("Tools/429 Game/Enemies/Set Up Adventure Roaches")]
        public static void SetUp()
        {
            Debug.Log(Apply());
        }

        /// <summary>Does it; returns what it did, for the Console.</summary>
        public static string Apply()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AdventureRoaches>(AssetPath);
            bool made = settings == null;
            if (made)
            {
                settings = ScriptableObject.CreateInstance<AdventureRoaches>();
                AssetDatabase.CreateAsset(settings, AssetPath);
            }
            // Small and Normal: the plan's softer health (with 12-16 and 18-24 a Playroom wave took 34% longer, with these 14%).
            var rows = new[]
            {
                Row(settings, AdventureRoaches.Role.Small, "Cockroach_Small", new Vector2Int(10, 14), 1.25f, true, true),
                Row(settings, AdventureRoaches.Role.Normal, "Cockroach_Normal", new Vector2Int(16, 20), 1.3f, true, true),
                Row(settings, AdventureRoaches.Role.Fat, "Cockroach_Fat", new Vector2Int(24, 32), 0.8f, true, false),
                // Out of the Living Room's secret pumpkin: health only.
                Row(settings, AdventureRoaches.Role.Giant, "Cockroach_Giant", new Vector2Int(45, 55), 0f, false, false),
            };
            settings.Rows = rows;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            var text = $"[Adventure Roaches] {(made ? "Made" : "Checked")} {AssetPath}: numbers {OnOff(settings.Stats)}, Panic Run {OnOff(settings.PanicRun)}, Play Dead {OnOff(settings.PlayDead)}.";
            foreach (var row in rows)
                text += $"\n{row.role}: {(row.prefab != null ? row.prefab.name : "PREFAB MISSING")}, health {row.health.x}-{row.health.y}, speed {(row.speed > 0f ? row.speed.ToString("0.##") : "its prefab's")}";
            return text;
        }

        // The asset's own row if it has one (its numbers kept, its prefab found again if the link is gone), else a new one.
        private static AdventureRoaches.Row Row(AdventureRoaches settings, AdventureRoaches.Role role, string prefab, Vector2Int health, float speed, bool panics, bool playsDead)
        {
            AdventureRoaches.Row row = null;
            foreach (var there in settings.Rows)
            {
                if (there != null && there.role == role) row = there;
            }
            row ??= new AdventureRoaches.Row { role = role, health = health, speed = speed, panics = panics, playsDead = playsDead };
            if (row.prefab == null) row.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BugFolder + prefab + ".prefab");
            return row;
        }

        private static string OnOff(bool on) => on ? "ON" : "off";
    }
}
