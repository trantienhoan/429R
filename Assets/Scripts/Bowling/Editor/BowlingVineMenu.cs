using UnityEditor;
using UnityEngine;

namespace Game.Bowling.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bowling > Hand Set Up > New Ball Vine (gate 2, 2026-12-02; user: "Re-do the pumpkin vine for
    /// Bowling Pumpkin, the current vine looks sad"). Re-runnable, out of Play, never the scene.
    /// Points SlimeBowl_Kit_Vine.prefab (the 8 ball sprouts on the island) at the new mesh in
    /// Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit_Vine_v2.fbx: a thick ribbed stem curling up from root flares, a cup of
    /// five leaves holding the ball at the same 0.8 m, four big lobed pumpkin leaves to the sides and back, two coiled
    /// tendrils and a glowing orange flower (1,212 tris, the same SlimeBowl_Palette swatches, same pivot and frame).
    /// The FBX is its own file, so a later re-export of SlimeBowl_Kit.fbx never touches it.
    /// Made by K:/WORK_2026/08_04/_claude/gate2_kit_2026-12-02/vine2.py (its .blend: vine2/vine2.blend).
    /// Back To Old Ball Vine points the prefab at SlimeBowl_Kit.fbx's vine again. Backup of the prefab each run.
    /// </summary>
    public static class BowlingVineMenu
    {
        private const string Log = "[Bowling]";
        private const string Root = "Tools/429 Game/Bowling/Hand Set Up/";
        private const string NewItem = Root + "New Ball Vine (lively, v2)";
        private const string OldItem = Root + "Back To Old Ball Vine (undo the new vine)";
        private const string VinePrefab = "Assets/Prefabs/Bowling/Kit/SlimeBowl_Kit_Vine.prefab";
        private const string NewFbx = "Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit_Vine_v2.fbx";
        private const string OldFbx = "Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit.fbx";
        private const string MeshName = "SlimeBowl_Kit_Vine";

        [MenuItem(NewItem)]
        public static void UseNew() => Apply(NewFbx);

        [MenuItem(OldItem)]
        public static void UseOld() => Apply(OldFbx);

        [MenuItem(NewItem, true)]
        [MenuItem(OldItem, true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        private static void Apply(string fbx)
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop Play mode first; nothing changed."); return; }
            if (fbx == NewFbx) FixImport(fbx);
            Mesh mesh = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                var m = o as Mesh;
                if (m != null && m.name == MeshName) { mesh = m; break; }
            }
            if (mesh == null) { Debug.LogError($"{Log} No mesh '{MeshName}' in {fbx}; nothing changed."); return; }

            string backup = "none";
            try
            {
                string dir = System.IO.Path.GetFullPath("Exports/Gates/gate2/backups");
                System.IO.Directory.CreateDirectory(dir);
                string file = System.IO.Path.Combine(dir, $"SlimeBowl_Kit_Vine_{System.DateTime.Now:yyyy-MM-dd_HHmmss}.prefab");
                System.IO.File.Copy(System.IO.Path.GetFullPath(VinePrefab), file, true);
                backup = "Exports/Gates/gate2/backups/" + System.IO.Path.GetFileName(file);
            }
            catch (System.Exception e) { Debug.LogWarning($"{Log} No backup made ({e.Message})."); }

            var root = PrefabUtility.LoadPrefabContents(VinePrefab);
            try
            {
                var mf = root.GetComponentInChildren<MeshFilter>(true);
                if (mf == null) { Debug.LogError($"{Log} {VinePrefab} has no Mesh Filter; nothing changed."); return; }
                mf.sharedMesh = mesh;
                PrefabUtility.SaveAsPrefabAsset(root, VinePrefab, out bool saved);
                if (!saved) { Debug.LogError($"{Log} Could not save {VinePrefab}; nothing changed."); return; }
                Debug.Log($"{Log} Ball vine: {VinePrefab} now shows '{mesh.name}' from {fbx} ({mesh.triangles.Length / 3} tris, " +
                          $"{mesh.bounds.size.x:0.00} x {mesh.bounds.size.y:0.00} x {mesh.bounds.size.z:0.00} m). Backup: {backup}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
        }

        // The kit FBX's import recipe: no materials (the prefabs use SlimeBowl_Palette), file units, no axis bake, no
        // animation, cameras or lights.
        private static void FixImport(string path)
        {
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) return;
            bool dirty = false;
            if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
            if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
            if (mi.importCameras) { mi.importCameras = false; dirty = true; }
            if (mi.importLights) { mi.importLights = false; dirty = true; }
            if (mi.bakeAxisConversion) { mi.bakeAxisConversion = false; dirty = true; }
            if (!mi.useFileUnits) { mi.useFileUnits = true; dirty = true; }
            if (mi.animationType != ModelImporterAnimationType.None) { mi.animationType = ModelImporterAnimationType.None; dirty = true; }
            if (dirty) mi.SaveAndReimport();
        }
    }
}
