using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Enemies > Small Bugs: Green Pumpkin Look (user 2026-12-03: "small_Spider, small_cockroach and
    /// small_bee should use Green Pumpkin material for each kind"). On Spider_Small, Cockroach_Small and Bee_Small
    /// (Enemies_Smarter) every &lt;Bug&gt;_Smol_Pumpkin_Mat slot becomes that kind's &lt;Bug&gt;_Smol_Pumpkin_Green_Mat (the
    /// white mini bosses' green). Normal bugs keep the orange pumpkin. Re-runnable; saves the prefabs.
    /// </summary>
    public static class SmallBugsGreenMenu
    {
        private const string Folder = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private static readonly string[] Bugs = { "Spider", "Cockroach", "Bee" };

        [MenuItem("Tools/429 Game/Enemies/Small Bugs: Green Pumpkin Look")]
        public static void Apply()
        {
            foreach (var bug in Bugs)
            {
                string path = Folder + bug + "_Small.prefab";
                var orange = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + bug + "_Smol_Pumpkin_Mat.mat");
                var green = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + bug + "_Smol_Pumpkin_Green_Mat.mat");
                if (orange == null || green == null || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    Debug.LogError($"[Small Bugs Green] {bug}: prefab or material missing, skipped.");
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(path);
                int swapped = 0;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != orange) continue;
                        mats[i] = green;
                        changed = true;
                        swapped++;
                    }
                    if (changed) r.sharedMaterials = mats;
                }
                if (swapped > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                Debug.Log($"[Small Bugs Green] {bug}_Small: {swapped} slot(s) set to {green.name}.");
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/429 Game/Enemies/Small Bugs: Green Pumpkin Look", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
