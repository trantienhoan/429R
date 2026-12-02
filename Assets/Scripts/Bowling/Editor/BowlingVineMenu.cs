using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.Bowling.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Bowling > Hand Set Up > the ball vine (gate 2). Re-runnable, out of Play, never the scene.
    /// Each item points SlimeBowl_Kit_Vine.prefab (the 8 ball sprouts on the island) at one vine mesh and puts the 8
    /// cradles and ball spots in Bowling_Arena.prefab at that vine's ball height. Backup of both prefabs each run.
    /// - Low Ball Vine On The Dirt (v3), 2026-12-02 (user: "make the vine to go near to floor instead of growing high like
    ///   a flower", then picked "On the dirt"): Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit_Vine_v3.fbx, a vine that
    ///   creeps along the dirt from a mound towards the island's middle and coils round the ball's foot; big low pumpkin
    ///   leaves, a glowing flower (1,234 tris; tops under 0.2 m). The ball lies in the coil on the dirt: the cradle sits at
    ///   the holder (the dirt top), the ball's middle 0.2 m up. Made by Exports/Gates/gate2/tools/vine3_low.py (its .blend:
    ///   Exports/Gates/gate2/SlimeBowl_Kit_Vine_v3.blend). Also (user: "check Pumpkin_Tree, see how normal pumpkin grow,
    ///   reuse it") the Ball Supply's Growing Pumpkin = the tree's pumpkin_growing: each ball grows there as the tree's
    ///   pumpkins do (green, a tenth of its size to the ball's, straight), then a puff and the ball takes its place.
    ///   The other two items clear it (the ball itself grows, as before).
    /// - New Ball Vine (lively, v2), 2026-12-02 (user: "Re-do the pumpkin vine for Bowling Pumpkin, the current vine looks
    ///   sad"): SlimeBowl_Kit_Vine_v2.fbx, a tall stem holding the ball in a leafy cup at hand height (ball middle 1.0 m).
    /// - Back To Old Ball Vine: SlimeBowl_Kit.fbx's own vine, the cup at hand height.
    /// Each vine is its own FBX, so a later re-export of SlimeBowl_Kit.fbx never touches it.
    /// </summary>
    public static class BowlingVineMenu
    {
        private const string Log = "[Bowling]";
        private const string Root = "Tools/429 Game/Bowling/Hand Set Up/";
        private const string LowItem = Root + "Low Ball Vine On The Dirt (v3)";
        private const string NewItem = Root + "New Ball Vine (lively, v2)";
        private const string OldItem = Root + "Back To Old Ball Vine (undo the new vine)";
        private const string VinePrefab = "Assets/Prefabs/Bowling/Kit/SlimeBowl_Kit_Vine.prefab";
        private const string ArenaPath = "Assets/Prefabs/Bowling/Bowling_Arena.prefab";
        private const string BallPath = "Assets/Prefabs/Bowling/Bowling_Ball.prefab";
        private const string TreeGrowingPath = "Assets/Prefabs/Items/Breakable/pumpkin_growing.prefab";
        private const string LowFbx = "Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit_Vine_v3.fbx";
        private const string NewFbx = "Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit_Vine_v2.fbx";
        private const string OldFbx = "Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit.fbx";
        private const string MeshName = "SlimeBowl_Kit_Vine";

        // The cradle's height over the holder (the dirt top): hand height = SlimeBowlKitMenu's CupUp 0.80 + CradleUp 0.03;
        // on the dirt = at the holder (the ball's bottom then 1.6 cm over the dirt). Its 3 spheres as SlimeBowlKitMenu.
        private const float HandCradle = 0.83f, DirtCradle = 0f;
        private const float CradleRing = 0.085f, CradleBall = 0.035f;
        private const int Sprouts = 8;

        [MenuItem(LowItem)]
        public static void UseLow() => Apply(LowFbx, DirtCradle, true);

        [MenuItem(NewItem)]
        public static void UseNew() => Apply(NewFbx, HandCradle, false);

        [MenuItem(OldItem)]
        public static void UseOld() => Apply(OldFbx, HandCradle, false);

        [MenuItem(LowItem, true)]
        [MenuItem(NewItem, true)]
        [MenuItem(OldItem, true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        private static void Apply(string fbx, float cradle, bool treeGrowth)
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop Play mode first; nothing changed."); return; }
            GameObject growing = null;
            if (treeGrowth)
            {
                growing = AssetDatabase.LoadAssetAtPath<GameObject>(TreeGrowingPath);
                if (growing == null || !growing.TryGetComponent(out MeshFilter gm) || gm.sharedMesh == null)
                {
                    Debug.LogError($"{Log} No growing pumpkin with a mesh at {TreeGrowingPath}; nothing changed.");
                    return;
                }
            }
            if (fbx != OldFbx) FixImport(fbx);
            Mesh mesh = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                var m = o as Mesh;
                if (m != null && m.name == MeshName) { mesh = m; break; }
            }
            if (mesh == null) { Debug.LogError($"{Log} No mesh '{MeshName}' in {fbx}; nothing changed."); return; }

            string stamp = System.DateTime.Now.ToString("yyyy-MM-dd_HHmmss");
            string backups = Backup(VinePrefab, stamp) + ", " + Backup(ArenaPath, stamp);

            var root = PrefabUtility.LoadPrefabContents(VinePrefab);
            try
            {
                var mf = root.GetComponentInChildren<MeshFilter>(true);
                if (mf == null) { Debug.LogError($"{Log} {VinePrefab} has no Mesh Filter; nothing changed."); return; }
                mf.sharedMesh = mesh;
                PrefabUtility.SaveAsPrefabAsset(root, VinePrefab, out bool saved);
                if (!saved) { Debug.LogError($"{Log} Could not save {VinePrefab}; nothing changed."); return; }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            string heights = Cradles(cradle, growing);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Log} Ball vine: {VinePrefab} now shows '{mesh.name}' from {fbx} ({mesh.triangles.Length / 3} tris, " +
                      $"{mesh.bounds.size.x:0.00} x {mesh.bounds.size.y:0.00} x {mesh.bounds.size.z:0.00} m). {heights} " +
                      $"Backups: {backups}");
        }

        // Puts each Kit Sprout's cradle at this height and its ball spot where a ball resting on it has its bottom (the
        // supply grows a ball there), as Build SlimeBowl Kit does; sets the Ball Supply's Growing Pumpkin (null = none).
        private static string Cradles(float cradle, GameObject growing)
        {
            float ballRadius = BallRadius();
            float centre = cradle + Mathf.Sqrt(Mathf.Max(0f, (ballRadius + CradleBall) * (ballRadius + CradleBall) - CradleRing * CradleRing));
            var root = PrefabUtility.LoadPrefabContents(ArenaPath);
            var missing = new List<string>();
            int cradles = 0, spots = 0;
            try
            {
                var x = root.transform.Find("X");
                var kit = x != null ? x.Find("SlimeBowl Kit") : null;
                var supply = x != null ? x.Find("Ball Sprouts") : null;
                if (kit == null || supply == null)
                {
                    Debug.LogError($"{Log} {ArenaPath} has no X/SlimeBowl Kit or X/Ball Sprouts; the ball heights are unchanged.");
                    return "Ball heights UNCHANGED.";
                }
                for (int i = 0; i < Sprouts; i++)
                {
                    var c = kit.Find($"Kit Sprout {i}/Cradle");
                    if (c != null) { c.localPosition = new Vector3(c.localPosition.x, cradle, c.localPosition.z); cradles++; }
                    else missing.Add($"Kit Sprout {i}/Cradle");
                    var spot = supply.Find("Spot " + i);
                    if (spot != null)
                    {
                        spot.localPosition = new Vector3(spot.localPosition.x, BowlingLayout.DirtTop + centre - ballRadius, spot.localPosition.z);
                        spots++;
                    }
                    else missing.Add("Spot " + i);
                }
                var ballSupply = supply.GetComponent<BowlingBallSupply>();
                if (ballSupply != null)
                {
                    var so = new SerializedObject(ballSupply);
                    so.FindProperty("growingPumpkin").objectReferenceValue = growing;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                else missing.Add("Ball Sprouts' Bowling Ball Supply");
                PrefabUtility.SaveAsPrefabAsset(root, ArenaPath, out bool saved);
                if (!saved) { Debug.LogError($"{Log} Could not save {ArenaPath}; the ball heights are unchanged."); return "Ball heights UNCHANGED."; }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            if (missing.Count > 0) Debug.LogWarning($"{Log} Not found in {ArenaPath}: {string.Join(", ", missing)}.");
            return $"{cradles} cradles at {cradle:0.00} m, {spots} ball spots: balls wait with their middle " +
                   $"{BowlingLayout.DirtTop + centre:0.00} m up; they grow " +
                   (growing != null ? $"like the Pumpkin_Tree's pumpkins ({growing.name})." : "by themselves (no tree look).");
        }

        private static float BallRadius()
        {
            var ball = AssetDatabase.LoadAssetAtPath<GameObject>(BallPath);
            if (ball != null && ball.TryGetComponent(out SphereCollider sphere))
            {
                var s = ball.transform.lossyScale;
                return sphere.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            }
            return 0.16f;
        }

        private static string Backup(string asset, string stamp)
        {
            try
            {
                string dir = System.IO.Path.GetFullPath("Exports/Gates/gate2/backups");
                System.IO.Directory.CreateDirectory(dir);
                string name = System.IO.Path.GetFileNameWithoutExtension(asset);
                string file = System.IO.Path.Combine(dir, $"{name}_{stamp}_before_vine.prefab");
                System.IO.File.Copy(System.IO.Path.GetFullPath(asset), file, true);
                return "Exports/Gates/gate2/backups/" + System.IO.Path.GetFileName(file);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"{Log} No backup of {asset} ({e.Message}).");
                return "none";
            }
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
