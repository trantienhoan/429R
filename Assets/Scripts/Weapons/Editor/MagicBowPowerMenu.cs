using Game.Combat;
using Game.Weapons;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Weapons > Magic Bow: Stronger Arrows (user 2026-12-07: "improve its power"). Sets the light
    /// arrow's Weapon Power to 0.6 (was 0.4) and the bow's Arrow Speed to 18-50 m/s (was 14-48), on the prefabs
    /// (Light_Arrow, Magic_Bow); the gate 1 Bow_Stand makes its bow from the prefab, so it gets them too.
    /// Hit power = speed x Weapon Power / Toughness (3 = a hit, 8 = hard, 16 = smash): a weak pull on a bug (Toughness 2)
    /// was 14 x 0.4 / 2 = 2.8 = no damage; now 18 x 0.6 / 2 = 5.4 = a hit. A full pull on a Toughness 7 mini boss was 2.7
    /// = no damage; now 4.3 = a hit. Re-runnable; "Magic Bow: Arrows As Before" puts 0.4 and 14-48 back.
    /// </summary>
    public static class MagicBowPowerMenu
    {
        private const string BowPath = "Assets/Prefabs/Weapon/Magic_Bow.prefab";
        private const string ArrowPath = "Assets/Prefabs/Weapon/Light_Arrow.prefab";

        [MenuItem("Tools/429 Game/Weapons/Magic Bow: Stronger Arrows")]
        public static void Stronger() => Set(0.6f, new Vector2(18f, 50f));

        [MenuItem("Tools/429 Game/Weapons/Magic Bow: Arrows As Before")]
        public static void AsBefore() => Set(0.4f, new Vector2(14f, 48f));

        private static void Set(float power, Vector2 speed)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Magic Bow] Stop Play first: this changes the prefabs.");
                return;
            }
            var arrow = PrefabUtility.LoadPrefabContents(ArrowPath);
            try
            {
                var weapon = arrow.GetComponent<WeaponPower>();
                if (weapon == null) { Debug.LogError("[Magic Bow] No Weapon Power on " + ArrowPath); return; }
                weapon.Power = power;
                PrefabUtility.SaveAsPrefabAsset(arrow, ArrowPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(arrow); }

            var bow = PrefabUtility.LoadPrefabContents(BowPath);
            try
            {
                var magic = bow.GetComponent<MagicBow>();
                if (magic == null) { Debug.LogError("[Magic Bow] No Magic Bow on " + BowPath); return; }
                var so = new SerializedObject(magic);
                so.FindProperty("arrowSpeed").vector2Value = speed;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(bow, BowPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(bow); }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Magic Bow] Light arrow Weapon Power {power}, bow Arrow Speed {speed.x}-{speed.y} m/s.");
        }
    }
}
