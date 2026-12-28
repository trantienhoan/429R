using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 28 Rooftop Tree And Gifts (user 2026-12-15: "the deco tree and gift
    /// boxes cannot be interacted with, make them box be grabbable and breakable, the Tree can be broken also").
    /// - Xmas_Small_Tree gets a child "Break" with a solid capsule round the tree and Breakable Decor (15 hits; a puff,
    ///   a wood crack, 4 candies; it's gone).
    /// - Xmas_Gifts gets Decor Gift Boxes: once the rooftop has risen, the pile turns into 3 real present boxes (the
    ///   candy Wood_Box, which wears a present at Christmas: grab, throw, break).
    /// Only the two decoration prefabs change (they show on the rooftop at Christmas only). Safe to run again; the decor
    /// setup (7 Decor) keeps both (it only strips colliders off a decoration's root).
    /// </summary>
    public static class ThemeRooftopTreeGiftsMenu
    {
        private const string Tag = "[Rooftop Tree And Gifts]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/28 Rooftop Tree And Gifts";
        private const string TreePath = ChristmasThemeSetup.DecorFolder + "/Xmas_Small_Tree.prefab";
        private const string GiftsPath = ChristmasThemeSetup.DecorFolder + "/Xmas_Gifts.prefab";
        internal const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab";
        private const string CandiesFrom = "Assets/Prefabs/Bonus/Sparring/Sparring_Round.prefab";
        private static readonly string[] BreakSounds =
        {
            "Assets/Audio/SFX/wood_furniture_break_1.wav",
            "Assets/Audio/SFX/wood_furniture_break_2.wav",
            "Assets/Audio/SFX/wood_furniture_break_3.wav",
        };
        private const string BreakChild = "Break";

        // The tree's hit capsule, in the tree's own space (its pot to its tip: 1.72 m, the bottom tier 0.56 m round).
        private static readonly Vector3 CapsuleCentre = new(0f, 0.86f, 0f);
        private const float CapsuleRadius = 0.42f;
        private const float CapsuleHeight = 1.72f;

        [MenuItem(MenuPath, false, 67)]
        private static void Menu() => Build();

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder($"{Tag}\n");
            var puff = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
            var box = AssetDatabase.LoadAssetAtPath<GameObject>(ThemePresentBoxMenu.Box);
            var sounds = BreakSounds.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            var candies = Candies();
            if (box == null || puff == null) return Log($"missing {ThemePresentBoxMenu.Box} or {PuffPath}.");

            // The tree.
            var tree = PrefabUtility.LoadPrefabContents(TreePath);
            try
            {
                var child = tree.transform.Find(BreakChild);
                if (child == null)
                {
                    child = new GameObject(BreakChild).transform;
                    child.SetParent(tree.transform, false);
                }
                child.gameObject.layer = tree.layer;
                child.localPosition = Vector3.zero;
                child.localRotation = Quaternion.identity;
                child.localScale = Vector3.one;
                if (!child.TryGetComponent(out CapsuleCollider cap)) cap = child.gameObject.AddComponent<CapsuleCollider>();
                cap.center = CapsuleCentre;
                cap.radius = CapsuleRadius;
                cap.height = CapsuleHeight;
                cap.direction = 1;
                cap.isTrigger = false;
                if (!child.TryGetComponent(out BreakableDecor breakable)) breakable = child.gameObject.AddComponent<BreakableDecor>();
                var so = new SerializedObject(breakable);
                so.FindProperty("look").objectReferenceValue = tree.transform;
                so.FindProperty("puff").objectReferenceValue = puff;
                Fill(so.FindProperty("breakSounds"), sounds);
                Fill(so.FindProperty("candies"), candies);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(tree, TreePath);
                report.AppendLine($"  {TreePath}: Break capsule r {CapsuleRadius} h {CapsuleHeight}, {sounds.Length} sounds, {candies.Length} candy kinds");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(tree);
            }

            // The gifts.
            var gifts = PrefabUtility.LoadPrefabContents(GiftsPath);
            try
            {
                if (!gifts.TryGetComponent(out DecorGiftBoxes boxes)) boxes = gifts.AddComponent<DecorGiftBoxes>();
                var so = new SerializedObject(boxes);
                so.FindProperty("box").objectReferenceValue = box;
                so.FindProperty("puff").objectReferenceValue = puff;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(gifts, GiftsPath);
                report.AppendLine($"  {GiftsPath}: Decor Gift Boxes ({box.name})");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(gifts);
            }
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
            return report.ToString();
        }

        // The bonus rounds' candies (the sparring round's list).
        private static Object[] Candies()
        {
            var from = AssetDatabase.LoadAssetAtPath<GameObject>(CandiesFrom);
            var round = from != null ? from.GetComponent<Game.Bonus.SparringRound>() : null;
            if (round == null) return new Object[0];
            var list = new SerializedObject(round).FindProperty("candies");
            var found = new Object[list.arraySize];
            for (int i = 0; i < list.arraySize; i++) found[i] = list.GetArrayElementAtIndex(i).objectReferenceValue;
            return found.Where(c => c != null).ToArray();
        }

        private static void Fill(SerializedProperty list, Object[] things)
        {
            list.arraySize = things.Length;
            for (int i = 0; i < things.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = things[i];
        }

        private static string Log(string message)
        {
            Debug.LogWarning($"{Tag} {message}");
            return $"{Tag} {message}";
        }
    }
}
