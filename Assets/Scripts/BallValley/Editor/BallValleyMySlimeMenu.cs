using UnityEditor;
using UnityEngine;

namespace Balls.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Ball Valley > Use My Slime Model (user 2026-12-03: "there are few slime that made by AI, which is
    /// not good enough to use also. I want to fix them all. only use my model"). Gate 3's slimes (Balls.Slime, built in
    /// code) loaded Resources/BALLS/Models/Giant_Slime.fbx (a rebuilt copy, 2,250 verts, not the user's file) and wore
    /// Resources/BALLS/Slime_Mat (the "429/Slime Lit" shader on Claude-painted Slime_Paint / Slime_Glow textures). Now:
    /// - Resources/BALLS/Models/Giant_Slime.prefab = a variant of the user's Assets/Models/Enemies/Giant_Slime.fbx (968 verts,
    ///   the model every other slime uses), so an edit of the user's model shows in gate 3 too;
    /// - Slime_Mat takes Slime_Candy_1_Mat's textures and settings (the user's Flying_Slime_Paint + Flying_Slime_Emission,
    ///   the look of the PlayGround's big slimes); each slime still tints it with its own colour;
    /// - the copy FBX is removed from Assets (backup with the old material in Exports/Gates/gate3/backups/).
    /// Re-runnable: a second run only re-copies the material.
    /// </summary>
    public static class BallValleyMySlimeMenu
    {
        private const string Log = "[BallValley]";
        private const string UserModel = "Assets/Models/Enemies/Giant_Slime.fbx";
        private const string CopyModel = "Assets/BallValley/Resources/BALLS/Models/Giant_Slime.fbx";
        public const string ModelPrefab = "Assets/BallValley/Resources/BALLS/Models/Giant_Slime.prefab";
        private const string SlimeMat = "Assets/BallValley/Resources/BALLS/Slime_Mat.mat";
        private const string LookSource = "Assets/Materials/Flying_Slime/Slime_Candy_1_Mat.mat";

        [MenuItem("Tools/429 Game/Ball Valley/Use My Slime Model")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop Play mode first; nothing changed."); return; }
            var user = AssetDatabase.LoadAssetAtPath<GameObject>(UserModel);
            var look = AssetDatabase.LoadAssetAtPath<Material>(LookSource);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SlimeMat);
            if (user == null || look == null || mat == null)
            {
                Debug.LogError($"{Log} Missing {UserModel}, {LookSource} or {SlimeMat}; nothing changed.");
                return;
            }
            string backup = System.IO.Path.GetFullPath($"Exports/Gates/gate3/backups/slime_before_my_model_{System.DateTime.Now:yyyy-MM-dd_HHmmss}");
            System.IO.Directory.CreateDirectory(backup);
            var notes = new System.Collections.Generic.List<string>();

            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPrefab) == null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(user);
                try
                {
                    inst.name = "Giant_Slime";
                    PrefabUtility.SaveAsPrefabAsset(inst, ModelPrefab, out bool saved);
                    if (!saved) { Debug.LogError($"{Log} Could not save {ModelPrefab}; nothing else changed."); return; }
                }
                finally { Object.DestroyImmediate(inst); }
                notes.Add($"{ModelPrefab} = variant of {UserModel}");
            }
            else notes.Add($"{ModelPrefab} already there");

            if (AssetDatabase.LoadAssetAtPath<GameObject>(CopyModel) != null)
            {
                foreach (var f in new[] { CopyModel, CopyModel + ".meta" })
                    System.IO.File.Copy(System.IO.Path.GetFullPath(f), System.IO.Path.Combine(backup, System.IO.Path.GetFileName(f)), true);
                AssetDatabase.DeleteAsset(CopyModel);
                notes.Add("the copy Giant_Slime.fbx removed (backed up)");
            }

            System.IO.File.Copy(System.IO.Path.GetFullPath(SlimeMat), System.IO.Path.Combine(backup, "Slime_Mat.mat"), true);
            var shader = mat.shader;
            mat.CopyPropertiesFromMaterial(look);
            if (mat.shader != shader) notes.Add($"shader {shader.name} -> {mat.shader.name}");
            EditorUtility.SetDirty(mat);
            notes.Add($"Slime_Mat now looks like {look.name} ({string.Join(", ", TextureNames(mat))})");

            AssetDatabase.SaveAssets();
            Debug.Log($"{Log} Use My Slime Model:\n" + string.Join("\n", notes) + $"\nBackup: {backup}");
        }

        [MenuItem("Tools/429 Game/Ball Valley/Use My Slime Model", true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        private static System.Collections.Generic.IEnumerable<string> TextureNames(Material m)
        {
            foreach (var p in m.GetTexturePropertyNames())
            {
                var t = m.GetTexture(p);
                if (t != null) yield return p + "=" + t.name;
            }
        }
    }
}
