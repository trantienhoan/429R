using Game.VFX;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Effects > Set Up High Exhale: makes Assets/Resources/High Exhale Settings.asset (once; its numbers
    /// are kept on a re-run) with the shared 3D Smoke_Puff, so the player breathes out a big smoke right after a boong's
    /// buff (High Exhale). Delete the asset to turn the exhale off.
    /// </summary>
    public static class HighExhaleMenu
    {
        private const string SettingsPath = "Assets/Resources/" + HighExhaleSettings.ResourcePath + ".asset";
        private const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Puff.prefab";

        [MenuItem("Tools/429 Game/Effects/Set Up High Exhale")]
        private static void Menu() => Build();

        public static string Build()
        {
            var puff = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
            if (puff == null) return Log("no " + PuffPath + ": nothing made.");
            var settings = AssetDatabase.LoadAssetAtPath<HighExhaleSettings>(SettingsPath);
            bool made = settings == null;
            if (made)
            {
                settings = ScriptableObject.CreateInstance<HighExhaleSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            settings.SetPuff(puff);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return Log($"{(made ? "made" : "updated")} {SettingsPath} (smoke: Smoke_Puff).");
        }

        private static string Log(string text)
        {
            Debug.Log("[High Exhale] " + text);
            return "[High Exhale] " + text;
        }
    }
}
