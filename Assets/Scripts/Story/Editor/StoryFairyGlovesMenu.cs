using Game.Combat;
using Game.Story;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Story > Set Up Fairy Gloves (user 2026-12-22: on the first meeting the Fairy leaves a pair of
    /// gloves where she stood; the first run has no Knight to bring them). Re-runnable; no scene and no FSM change.
    /// 1. Prefabs/Story/Gloves_From_Fairy (if missing): a Glove Pickup with Lie Down ticked, its sound, puff and tutorial taken
    ///    from the Knight's pair (Knight.prefab, Hanging Gloves); left alone, the purple hole eats it (Purple
    ///    Hole Food; the hole keeps every name that starts with "Fairy" or "Knight", so this one starts with neither).
    /// 2. Resources/Story Fairy Settings: Gloves Prefab filled if it's empty (Story Fairy Acts makes it when she goes).
    /// To switch it off: empty Gloves Prefab there.
    /// </summary>
    public static class StoryFairyGlovesMenu
    {
        private const string Tag = "[Story Fairy Gloves]";
        private const string PrefabPath = "Assets/Prefabs/Story/Gloves_From_Fairy.prefab";
        private const string KnightPath = "Assets/Prefabs/Player/Knight.prefab";
        private const string SettingsPath = "Assets/Resources/Story Fairy Settings.asset";
        // Half the way between the two gloves' cuffs, in metres.
        private const float Apart = 0.13f;

        // Taken over from the Knight's pair.
        private static readonly string[] FromKnight =
        {
            "hangSize", "handReach", "bodyRadius", "pickupSound", "pickupVolume", "puff", "puffSize", "goneSeconds",
            "showTutorial", "tutorialTitle", "tutorialText", "tutorialPicture",
        };

        [MenuItem("Tools/429 Game/Story/Set Up Fairy Gloves")]
        public static void SetUp()
        {
            var settings = AssetDatabase.LoadAssetAtPath<StoryFairySettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"{Tag} Missing {SettingsPath}: run Set Up Fairy Acts first. Nothing changed.");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                prefab = Make();
                if (prefab == null) return;
                Debug.Log($"{Tag} Made {PrefabPath}.");
            }
            else Debug.Log($"{Tag} {PrefabPath} is there already: kept.");

            if (settings.FillGloves(prefab))
            {
                EditorUtility.SetDirty(settings);
                Debug.Log($"{Tag} Story Fairy Settings: Gloves Prefab = {prefab.name}.");
            }
            else Debug.Log($"{Tag} Story Fairy Settings: Gloves Prefab is set already: kept.");
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        [MenuItem("Tools/429 Game/Story/Set Up Fairy Gloves", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static GameObject Make()
        {
            var knight = AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath);
            var his = knight != null ? knight.GetComponentInChildren<GlovePickup>(true) : null;
            if (his == null)
            {
                Debug.LogError($"{Tag} {KnightPath} has no Glove Pickup: run Combat > Set Up Gloves first. Nothing changed.");
                return null;
            }
            var root = new GameObject("Gloves_From_Fairy");
            try
            {
                var pivot = Child(root.transform, "Pivot", Vector3.zero);
                var left = Child(pivot, "Left Slot", new Vector3(-Apart, 0f, 0f));
                var right = Child(pivot, "Right Slot", new Vector3(Apart, 0f, 0f));
                root.AddComponent<Game.Rooms.PurpleHoleFood>();
                var so = new SerializedObject(root.AddComponent<GlovePickup>());
                var from = new SerializedObject(his);
                foreach (var name in FromKnight)
                {
                    var property = from.FindProperty(name);
                    if (property != null) so.CopyFromSerializedProperty(property);
                    else Debug.LogWarning($"{Tag} Glove Pickup has no {name} any more: left at its default.");
                }
                so.FindProperty("pivot").objectReferenceValue = pivot;
                so.FindProperty("leftSlot").objectReferenceValue = left;
                so.FindProperty("rightSlot").objectReferenceValue = right;
                so.FindProperty("lieDown").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Transform Child(Transform under, string name, Vector3 at)
        {
            var child = new GameObject(name).transform;
            child.SetParent(under, false);
            child.localPosition = at;
            return child;
        }
    }
}
