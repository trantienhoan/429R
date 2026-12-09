using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Combat > Knight Colours Match Gloves (user, 2026-12-09: "green knight gives green gloves, red
    /// knight gives red gloves, blue knight gives blue gloves"): gives each kind in Resources/Glove Kinds its Knight paint,
    /// Throwing (green) Knight_Mat, Boxing (red) Knight_Red_Mat, Soldier (blue) Knight_Blue_Mat. The Knight at the start
    /// then wears the colour of the pair he carries (picked at random each run), and a hard hit on him changes both
    /// (Glove Pickup's Next Kind, from the Tip Board). Re-runnable.
    /// </summary>
    public static class KnightColoursMenu
    {
        private const string KindsPath = "Assets/Resources/Glove Kinds.asset";
        private static readonly (string id, string material)[] Paints =
        {
            ("Throwing", "Assets/Materials/Knight_Mat.mat"),
            ("Boxing", "Assets/Materials/Knight_Red_Mat.mat"),
            ("Soldier", "Assets/Materials/Knight_Blue_Mat.mat"),
        };

        [MenuItem("Tools/429 Game/Combat/Knight Colours Match Gloves")]
        private static void Menu() => Build();

        public static string Build()
        {
            var report = new StringBuilder("[Knight Colours]");
            var kinds = AssetDatabase.LoadAssetAtPath<Game.Combat.GloveKinds>(KindsPath);
            if (kinds == null) return Log(report.Append(" no ").Append(KindsPath).ToString());
            var so = new SerializedObject(kinds);
            var list = so.FindProperty("kinds");
            foreach (var (id, path) in Paints)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    report.Append(" | no ").Append(path);
                    continue;
                }
                bool found = false;
                for (int i = 0; i < list.arraySize; i++)
                {
                    var kind = list.GetArrayElementAtIndex(i);
                    if (kind.FindPropertyRelative("id").stringValue != id) continue;
                    kind.FindPropertyRelative("knight").objectReferenceValue = material;
                    found = true;
                }
                report.Append(" | ").Append(id).Append(found ? " -> " + material.name : ": no such kind");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(kinds);
            AssetDatabase.SaveAssets();
            return Log(report.ToString());
        }

        private static string Log(string text)
        {
            Debug.Log(text);
            return text;
        }
    }
}
