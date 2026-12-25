using Game.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Player > Hands Feedback (docs/429-Hands-and-Tips.md, 2026-12-24): makes the settings (Resources/
    /// Hands Feedback, a tick for each look) and their line material, and sets the two trials: Hot Hands 5 hits in 3.5 s (or
    /// back to 7 in 3 s) on the open scene's own component, and the shorter drawing steps (or back). Each changes only its
    /// own fields and says what it did; running it again changes nothing. Scenes are left for the user to save.
    /// </summary>
    public static class HandsFeedbackMenu
    {
        private const string Root = "Tools/429 Game/Player/Hands Feedback/";
        private const string SettingsPath = "Assets/Resources/Hands Feedback.asset";
        private const string LinePath = "Assets/Materials/Hands_Feedback_Line.mat";

        [MenuItem(Root + "Make The Settings")]
        public static void Make()
        {
            var line = AssetDatabase.LoadAssetAtPath<Material>(LinePath);
            bool made = false;
            if (line == null)
            {
                var from = FairyHandsSettings.Instance.LineMaterial;
                if (from == null)
                {
                    Debug.LogError("[Hands Feedback] The fairy line's material is missing (Fairy Hands Settings): nothing made.");
                    return;
                }
                if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
                line = new Material(from) { name = "Hands_Feedback_Line" };
                // White, no picture: it takes the line's own colour.
                line.SetColor("_BaseColor", Color.white);
                if (line.HasProperty("_BaseMap")) line.SetTexture("_BaseMap", null);
                if (line.HasProperty("_EmissionColor")) line.SetColor("_EmissionColor", Color.black);
                line.DisableKeyword("_EMISSION");
                AssetDatabase.CreateAsset(line, LinePath);
                made = true;
            }
            var settings = AssetDatabase.LoadAssetAtPath<HandsFeedbackSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<HandsFeedbackSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                made = true;
            }
            if (settings.line == null)
            {
                settings.line = line;
                EditorUtility.SetDirty(settings);
                made = true;
            }
            AssetDatabase.SaveAssetIfDirty(line);
            AssetDatabase.SaveAssetIfDirty(settings);
            Debug.Log(made ? $"[Hands Feedback] Made {SettingsPath}: a tick for each look." : "[Hands Feedback] All there already: nothing changed.");
        }

        [MenuItem(Root + "Hot Hands: Trial 5 Hits In 3.5 s")]
        public static void Trial() => SetHotHands(5, 3.5f);

        [MenuItem(Root + "Hot Hands: Back To 7 Hits In 3 s")]
        public static void Back() => SetHotHands(7, 3f);

        [MenuItem(Root + "Hot Hands: Trial 5 Hits In 3.5 s", true)]
        [MenuItem(Root + "Hot Hands: Back To 7 Hits In 3 s", true)]
        private static bool Stopped() => !EditorApplication.isPlaying;

        // Only these two fields of the open scene's Hot Hands.
        private static void SetHotHands(int hits, float seconds)
        {
            var all = Object.FindObjectsByType<HotHands>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (all.Length == 0)
            {
                Debug.LogWarning("[Hands Feedback] No Hot Hands in the open scene (open 2 Game Scene): nothing changed.");
                return;
            }
            foreach (var hands in all)
            {
                var so = new SerializedObject(hands);
                var needed = so.FindProperty("punchesNeeded");
                var within = so.FindProperty("withinSeconds");
                string was = $"{needed.intValue} in {within.floatValue} s";
                if (needed.intValue == hits && Mathf.Approximately(within.floatValue, seconds))
                {
                    Debug.Log($"[Hands Feedback] '{hands.name}': Hot Hands is {was} already, nothing changed.", hands);
                    continue;
                }
                needed.intValue = hits;
                within.floatValue = seconds;
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(hands.gameObject.scene);
                Debug.Log($"[Hands Feedback] '{hands.name}': Hot Hands {was} -> {hits} in {seconds} s. SAVE THE SCENE to keep it.", hands);
            }
        }

        [MenuItem(Root + "Drawing: Trial 0.35 m A Step")]
        public static void DrawingTrial() => SetDrawing(true);

        [MenuItem(Root + "Drawing: Back To 0.4 m A Step")]
        public static void DrawingBack() => SetDrawing(false);

        private static void SetDrawing(bool on)
        {
            var settings = Resources.Load<FairyHandsSettings>(FairyHandsSettings.ResourcePath);
            if (settings == null)
            {
                Debug.LogWarning("[Hands Feedback] No Fairy Hands Settings in Resources: nothing changed.");
                return;
            }
            var so = new SerializedObject(settings);
            var trial = so.FindProperty("shorterTiersTrial");
            if (trial.boolValue == on)
            {
                Debug.Log($"[Hands Feedback] The drawing trial is {(on ? "on" : "off")} already: nothing changed.");
                return;
            }
            trial.boolValue = on;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(settings);
            Debug.Log($"[Hands Feedback] The drawing trial is {(on ? "ON: 0.35 m a step" : "off: 0.4 m a step")}.");
        }
    }
}
