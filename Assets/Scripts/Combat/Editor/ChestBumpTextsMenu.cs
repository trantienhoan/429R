using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Player > Chest Bump Texts (user 2026-11-30, later: the Level Up menu opens only when the player
    /// "open up both arms to the side of body and hit the center infront of the body, open the arms up again and hit the
    /// center point"; that morning's rule was palms to the chest). Puts the gesture into the texts that teach it: the open
    /// scene's Level Up notice (teach, short and bonus texts; save the scene afterwards), the Tip Knight's tip
    /// (Prefabs/Player/Knight) and the cooking reward's close line (Prefabs/PlayGround/Fire_Woods_n_Cauldron). Only texts
    /// that read as one of the older wordings are changed, so running it again changes nothing; "Back As Before" puts
    /// the palms-to-the-chest wording back.
    /// </summary>
    public static class ChestBumpTextsMenu
    {
        private const string Tag = "[Chest Bump Texts]";
        private static readonly string[] Prefabs =
        {
            "Assets/Prefabs/Player/Knight.prefab",
            "Assets/Prefabs/PlayGround/Fire_Woods_n_Cauldron.prefab",
        };
        // Each text as it was first, with the palms-to-the-chest rule (2026-11-30 morning), and with the arms-wide rule
        // (2026-11-30 later: "open up both arms to the side of body and hit the center infront of the body ... twice").
        private static readonly (string first, string palms, string now)[] Texts =
        {
            ("You reached level {level} and have {points} points to spend.\n\nMake two fists (hold grip and trigger on both hands) and bump them together twice to open the Level Up menu.",
             "You reached level {level} and have {points} points to spend.\n\nMake two fists, palms to your chest, and bump them together in front of your chest twice to open the Level Up menu.",
             "You reached level {level} and have {points} points to spend.\n\nMake two fists, open both arms wide, then bump your fists in front of your chest. Do it twice to open the Level Up menu."),
            ("Level {level}: {points} points to spend.\nBump your fists together twice to open the Level Up menu.",
             "Level {level}: {points} points to spend.\nPalms to your chest, bump your fists twice to open the Level Up menu.",
             "Level {level}: {points} points to spend.\nArms wide, bump your fists in front of you, twice, to open the Level Up menu."),
            ("Level {level}! Bonus Stats unlocked.\n\nOpen the Level Up menu (bump your fists twice) and press the arrow on its right.",
             "Level {level}! Bonus Stats unlocked.\n\nOpen the Level Up menu (palms to your chest, bump your fists twice) and press the arrow on its right.",
             "Level {level}! Bonus Stats unlocked.\n\nOpen the Level Up menu (arms wide, bump your fists in front of you, twice) and press the arrow on its right."),
            ("Bump your fists together twice to spend your level-up points",
             "Palms to your chest, bump your fists twice to spend your level-up points",
             "Arms wide, bump your fists in front of you, twice, to spend your level-up points"),
            ("Bump your fists to spend it",
             "Palms to your chest, bump your fists twice to spend it",
             "Arms wide, bump your fists twice to spend it"),
        };

        [MenuItem("Tools/429 Game/Player/Chest Bump Texts")]
        public static void Menu() => Debug.Log(Apply(true));

        [MenuItem("Tools/429 Game/Player/Chest Bump Texts: Back As Before")]
        public static void Undo() => Debug.Log(Apply(false));

        [MenuItem("Tools/429 Game/Player/Chest Bump Texts", true)]
        [MenuItem("Tools/429 Game/Player/Chest Bump Texts: Back As Before", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Apply(bool now)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} Stop play mode first.";
            int scene = 0, prefabs = 0;
            foreach (var behaviour in Resources.FindObjectsOfTypeAll<Game.Leveling.LevelUpNotice>())
            {
                if (behaviour == null || EditorUtility.IsPersistent(behaviour) || !behaviour.gameObject.scene.IsValid()) continue;
                int changed = Swap(behaviour, now);
                if (changed == 0) continue;
                scene += changed;
                EditorSceneManager.MarkSceneDirty(behaviour.gameObject.scene);
            }
            foreach (var path in Prefabs)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int changed = 0;
                    foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                        if (behaviour != null) changed += Swap(behaviour, now);
                    if (changed == 0) continue;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    prefabs += changed;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return $"{Tag} {(now ? "arms wide" : "back to palms to the chest")}: {scene} scene text(s){(scene > 0 ? " (save the scene)" : "")}, {prefabs} prefab text(s).";
        }

        // Every string (and string in a list) on it that reads exactly as one of the texts' other side.
        private static int Swap(MonoBehaviour behaviour, bool now)
        {
            var so = new SerializedObject(behaviour);
            var property = so.GetIterator();
            int changed = 0;
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.String) continue;
                string value = property.stringValue;
                if (string.IsNullOrEmpty(value)) continue;
                string plain = value.Replace("\r\n", "\n");
                foreach (var (first, palms, after) in Texts)
                {
                    // Now: the first or the palms text -> the arms-wide one. Back: the arms-wide text -> the palms one.
                    bool match = now ? plain == first || plain == palms : plain == after;
                    if (!match) continue;
                    property.stringValue = now ? after : palms;
                    changed++;
                    break;
                }
            }
            if (changed > 0) so.ApplyModifiedProperties();
            return changed;
        }
    }
}
