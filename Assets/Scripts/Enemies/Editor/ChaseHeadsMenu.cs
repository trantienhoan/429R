using System.Collections.Generic;
using System.Linq;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// User 2026-12-30 (plan/game/429-Candy-Chase-Snow-Heads.md): the good chase pumpkins (snowballs at Christmas) can be
    /// hit, thrown at, shot and blasted, answer it, and pay for a clever finish.
    /// Tools > 429 Game > Enemies > Set Up Chase Heads (re-runnable; prefabs only, no scene change):
    /// - Resources/Chase Heads: the numbers and the three switches (made once; a re-run fills only what is empty).
    /// - Prefabs/Items/Breakable/Pumpkin_3, _5, _7 get Chase Head. Their FSMs, colliders and children stay as they are.
    /// The bad twins never get it (Set Up Bad Pumpkins takes it off the copies).
    /// Tools > 429 Game > Enemies > Remove Chase Heads takes it off again. To only switch it off, untick Damage, Reactions
    /// or Rewards in Resources/Chase Heads.
    /// </summary>
    public static class ChaseHeadsMenu
    {
        private const string Tag = "[Chase Heads]";
        private const string AssetPath = "Assets/Resources/Chase Heads.asset";
        private const string Folder = "Assets/Prefabs/Items/Breakable/";
        private const string RunnerPath = Folder + "Pumpkin_1.prefab";
        private const string GlintPath = "Assets/Lana Studio/Hyper Casual FX/Prefabs/Sparkle/Sparkle_ellow.prefab";
        private const string CarvedPath = "Assets/Models/Bedroom_Stuffs/pumpkin_evil.fbx";
        // Its shocked and dizzy twins, made out of it (Tools/Art/Chase_Faces/make_faces.py; user, 2026-12-31).
        private const string CarvedFacesPath = "Assets/Models/Bedroom_Stuffs/pumpkin_evil_faces.fbx";
        private static readonly string[] Heads = { "Pumpkin_3", "Pumpkin_5", "Pumpkin_7" };
        // The runners' "ouch".
        private static readonly string[] Squeaks =
        {
            "Assets/Audio/SFX/ouch_pumpkin_1.wav", "Assets/Audio/SFX/ouch_pumpkin_2.wav",
            "Assets/Audio/SFX/ouch_pumpkin_3.wav", "Assets/Audio/SFX/ouch_pumpkin_4.wav"
        };

        [MenuItem("Tools/429 Game/Enemies/Set Up Chase Heads")]
        public static void SetUp()
        {
            var notes = new List<string>();
            Settings(notes);
            foreach (string head in Heads) Change(head, root =>
            {
                if (root.GetComponent<ChaseHead>() != null) return "had it";
                root.AddComponent<ChaseHead>();
                return "Chase Head added";
            }, notes);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} {string.Join("; ", notes)}");
        }

        [MenuItem("Tools/429 Game/Enemies/Remove Chase Heads")]
        public static void Remove()
        {
            var notes = new List<string>();
            foreach (string head in Heads) Change(head, root =>
            {
                var chase = root.GetComponent<ChaseHead>();
                if (chase == null) return "had none";
                Object.DestroyImmediate(chase);
                return "Chase Head removed";
            }, notes);
            Debug.Log($"{Tag} {string.Join("; ", notes)}. {AssetPath} stays (unused).");
        }

        [MenuItem("Tools/429 Game/Enemies/Set Up Chase Heads", true)]
        [MenuItem("Tools/429 Game/Enemies/Remove Chase Heads", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Change(string head, System.Func<GameObject, string> change, List<string> notes)
        {
            string path = Folder + head + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                notes.Add($"WARNING: {path} missing");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                string what = change(root);
                if (!what.StartsWith("had")) PrefabUtility.SaveAsPrefabAsset(root, path);
                notes.Add($"{head}: {what}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Settings(List<string> notes)
        {
            var set = AssetDatabase.LoadAssetAtPath<ChaseHeadSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ChaseHeadSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
                notes.Add("made " + AssetPath);
            }
            if (set.glint == null) set.glint = AssetDatabase.LoadAssetAtPath<GameObject>(GlintPath);
            if (set.squeaks.Length == 0)
                set.squeaks = Squeaks.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(clip => clip != null).ToArray();
            var runner = AssetDatabase.LoadAssetAtPath<GameObject>(RunnerPath);
            var mood = runner != null ? runner.GetComponentInChildren<SnowMood>(true) : null;
            if (mood != null)
            {
                if (set.surprised == null) set.surprised = mood.scared;
                if (set.dizzy == null) set.dizzy = mood.dizzy;
            }
            Mesh Carved(string path, string mesh) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(m => m.name == mesh);
            if (set.carved == null) set.carved = Carved(CarvedPath, "pumpkin_evil");
            if (set.carvedSurprised == null) set.carvedSurprised = Carved(CarvedFacesPath, "pumpkin_evil_surprised");
            if (set.carvedDizzy == null) set.carvedDizzy = Carved(CarvedFacesPath, "pumpkin_evil_dizzy");
            if (set.roomThings.Length == 0)
            {
                var things = new List<string>();
                for (int i = 1; i <= 13; i++) things.Add("Bedroom_Book_" + i);
                for (int i = 1; i <= 5; i++) things.Add("Empty_Bottle_" + i);
                for (int i = 0; i <= 5; i++) things.Add("Paper_Box_" + i);
                things.AddRange(new[]
                {
                    "Wood_Cup", "Candy_Box", "Wood_Box", "Candle_Fat", "Candle_Land", "Skull_2", "Skull_3", "Bedroom_Candy_Basket",
                    "Bedroom_Work_Table_Chair", "Livingroom_Chair", "LivingRoom_Stool", "Livingroom_Wood_Holder"
                });
                set.roomThings = things.ToArray();
            }
            notes.Add($"glint {(set.glint != null ? set.glint.name : "MISSING")}, {set.squeaks.Length} squeaks, faces " +
                      $"{(set.surprised != null ? set.surprised.name : "MISSING")} / {(set.dizzy != null ? set.dizzy.name : "MISSING")}, carved " +
                      $"{(set.carved != null && set.carvedSurprised != null && set.carvedDizzy != null ? "all three" : "MISSING")}, " +
                      $"{set.roomThings.Length} room things");
            EditorUtility.SetDirty(set);
        }
    }
}
