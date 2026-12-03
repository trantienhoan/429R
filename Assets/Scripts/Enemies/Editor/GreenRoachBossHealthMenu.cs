using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > Green Cockroach Boss: Twice The Spider's Health (user 2026-12-03: "since the game
    /// progress, that cockroach should have at least twice the health compare to green spider"). Cockroach_Boss (the green
    /// mini boss) gets a boss health roll that starts at twice the green Spider_Boss's highest roll (Spider_Boss 100-126 ->
    /// Cockroach_Boss 252-282, its own ~12% spread). Read from Spider_Boss each run, so re-runnable after the spider changes.
    /// The random size (0.75-1.33) still goes on top in play, as on every bug.
    /// </summary>
    public static class GreenRoachBossHealthMenu
    {
        private const string Spider = "Assets/Prefabs/Enemies/Enemies_Smarter/Spider_Boss.prefab";
        private const string Roach = "Assets/Prefabs/Enemies/Enemies_Smarter/Cockroach_Boss.prefab";
        private const float Times = 2f;
        private const float Spread = 1.12f;

        [MenuItem("Tools/429 Game/Enemies/Green Cockroach Boss: Twice The Spider's Health")]
        public static void Apply()
        {
            var spider = AssetDatabase.LoadAssetAtPath<GameObject>(Spider);
            var spiderBrain = spider != null ? spider.GetComponent<Game.Enemies.SpiderBrain>() : null;
            if (spiderBrain == null || AssetDatabase.LoadAssetAtPath<GameObject>(Roach) == null)
            {
                Debug.LogError("[Green Roach Boss] Spider_Boss or Cockroach_Boss missing: nothing changed.");
                return;
            }
            var spiderHealth = new SerializedObject(spiderBrain).FindProperty("boss").FindPropertyRelative("health").vector2IntValue;
            int low = Mathf.RoundToInt(Mathf.Max(spiderHealth.x, spiderHealth.y) * Times);
            var health = new Vector2Int(low, Mathf.RoundToInt(low * Spread));

            var root = PrefabUtility.LoadPrefabContents(Roach);
            var brain = root.GetComponent<Game.Enemies.SpiderBrain>();
            var so = new SerializedObject(brain);
            var prop = so.FindProperty("boss").FindPropertyRelative("health");
            var was = prop.vector2IntValue;
            prop.vector2IntValue = health;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, Roach);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[Green Roach Boss] Cockroach_Boss health {was.x}-{was.y} -> {health.x}-{health.y} (Spider_Boss {spiderHealth.x}-{spiderHealth.y}).");
        }

        [MenuItem("Tools/429 Game/Enemies/Green Cockroach Boss: Twice The Spider's Health", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
