using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// The new rooftop kit (user, 2026-12-01: "redo the rooftop stage with the new kit"; they picked
    /// Exports/Remodel/Rooftop_Cubes_Blockout.blend). Tools > 429 Game > Rooftop > Build Rooftop Kit Prefabs:
    /// - every Assets/Models/Rooftop/Kit/*.fbx (one kit piece each, exported by Exports/Remodel/tools/export_rooftop_kit.py)
    ///   gets the kit's import settings: Read/Write on (LiveNavMesh can only build from readable mesh colliders), no
    ///   animation, cameras or lights, and today's rooftop materials on the export's slots (Rooftop_Floor =
    ///   Rooftop_Cursed_Mat, Rooftop_Wall = Rooftop_Wall_Mat, Rooftop_Metal = Bedroom_Metal_Mat; user 2026-12-01:
    ///   "Today's rooftop stone");
    /// - each piece gets a prefab Assets/Prefabs/Rooftop/Kit/&lt;same name&gt;.prefab: the model (nested, so a re-export
    ///   updates it) at the user's own pivot, a collider (a box round it, or its own mesh for the gate, the ring stage
    ///   and the light pole) and a layer: Teleport for what's walked on (floor cube, ring stage, glowing rocks), Wall
    ///   for what blocks (battlements, gate, light pole, loose cubes), so the enemies' NavMesh walks the floors and goes
    ///   round the rest.
    /// Running it again only fixes the import settings and refits the box colliders to the models (after a re-export);
    /// it never rebuilds a prefab that already exists, so anything added to one is kept. Nothing in the scene changes.
    /// </summary>
    public static class RooftopKitMenu
    {
        private const string ModelFolder = "Assets/Models/Rooftop/Kit";
        private const string PrefabFolder = "Assets/Prefabs/Rooftop/Kit";

        private enum Fit { Box, Mesh }

        // Piece (FBX name without "Rooftop_Kit_") -> walked on?, collider.
        private static readonly Dictionary<string, (bool floor, Fit fit)> Pieces = new()
        {
            { "Block_0", (true, Fit.Box) },
            { "Battlement_block_0", (false, Fit.Box) },
            { "Battlement_block_1", (false, Fit.Box) },
            { "Gate", (false, Fit.Mesh) },
            { "Center", (true, Fit.Mesh) },
            { "Cube_1", (false, Fit.Box) },
            { "Cube_2", (false, Fit.Box) },
            { "Cube_3", (false, Fit.Box) },
            { "Glowing_Rock_1", (true, Fit.Box) },
            { "Glowing_Rock_2", (true, Fit.Box) },
            { "Glowing_Rock_3", (true, Fit.Box) },
            { "Light_Pole", (false, Fit.Mesh) },
            // Cut copies of Battlement_block_1 (export_rooftop_kit.py "cuts"): the plaza's corners, the start arm's holes.
            { "Battlement_Corner_Long", (false, Fit.Box) },
            { "Battlement_Corner_Short", (false, Fit.Box) },
            { "Battlement_Gap", (false, Fit.Box) },
        };

        [MenuItem("Tools/429 Game/Rooftop/Build Rooftop Kit Prefabs")]
        public static void Build()
        {
            var notes = new List<string>();
            int teleport = LayerMask.NameToLayer("Teleport"), wall = LayerMask.NameToLayer("Wall");
            if (teleport < 0 || wall < 0)
            {
                Debug.LogWarning("[Rooftop Kit] The Teleport or Wall layer is missing: nothing done.");
                return;
            }
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
            {
                Directory.CreateDirectory(PrefabFolder);
                AssetDatabase.Refresh();
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }))
            {
                string modelPath = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(modelPath);
                string piece = name.StartsWith("Rooftop_Kit_") ? name.Substring("Rooftop_Kit_".Length) : name;
                if (!Pieces.TryGetValue(piece, out var kind))
                {
                    notes.Add($"{name}: not a known kit piece, skipped (add it to RooftopKitMenu.Pieces)");
                    continue;
                }
                bool reimported = SetImport(modelPath);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (model == null)
                {
                    notes.Add($"{name}: model didn't load");
                    continue;
                }
                string prefabPath = $"{PrefabFolder}/{name}.prefab";
                bool made = !File.Exists(prefabPath);
                // A new one is put together in a preview scene, so the open scene is never touched.
                var scene = made ? EditorSceneManager.NewPreviewScene() : default;
                GameObject root;
                if (made)
                {
                    root = new GameObject(name);
                    SceneManager.MoveGameObjectToScene(root, scene);
                }
                else root = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    if (made)
                    {
                        var shown = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                        shown.transform.SetParent(root.transform, false);
                        int layer = kind.floor ? teleport : wall;
                        root.layer = layer;
                        foreach (var t in shown.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
                        if (kind.fit == Fit.Mesh)
                        {
                            foreach (var filter in shown.GetComponentsInChildren<MeshFilter>(true))
                                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                        }
                        else root.AddComponent<BoxCollider>();
                    }
                    var box = root.GetComponent<BoxCollider>();
                    var bounds = LocalBounds(root);
                    if (box != null)
                    {
                        box.center = bounds.center;
                        box.size = bounds.size;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    notes.Add($"{name}: {(made ? "made" : "refitted")}, {bounds.size.x:0.##} x {bounds.size.y:0.##} x " +
                              $"{bounds.size.z:0.##} m, {(kind.floor ? "Teleport" : "Wall")}, " +
                              $"{(kind.fit == Fit.Mesh ? "mesh" : "box")} collider{(reimported ? ", import settings set" : "")}");
                }
                finally
                {
                    if (made) EditorSceneManager.ClosePreviewScene(scene);
                    else PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log("[Rooftop Kit] " + (notes.Count == 0 ? $"no models in {ModelFolder}" : string.Join("\n", notes)));
        }

        [MenuItem("Tools/429 Game/Rooftop/Build Rooftop Kit Prefabs", true)]
        private static bool CanBuild() => !EditorApplication.isPlaying;

        // The kit's import settings; true if they had to change (it reimports then).
        private static bool SetImport(string path)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer) return false;
            bool changed = false;
            void Set<T>(T now, T want, System.Action<T> apply)
            {
                if (EqualityComparer<T>.Default.Equals(now, want)) return;
                apply(want);
                changed = true;
            }
            Set(importer.isReadable, true, v => importer.isReadable = v);
            Set(importer.importAnimation, false, v => importer.importAnimation = v);
            Set(importer.animationType, ModelImporterAnimationType.None, v => importer.animationType = v);
            Set(importer.importCameras, false, v => importer.importCameras = v);
            Set(importer.importLights, false, v => importer.importLights = v);
            Set(importer.materialImportMode, ModelImporterMaterialImportMode.ImportViaMaterialDescription,
                v => importer.materialImportMode = v);
            Set(importer.materialLocation, ModelImporterMaterialLocation.InPrefab, v => importer.materialLocation = v);
            // The export's material slots wear today's rooftop materials (user 2026-12-01: "Today's rooftop stone").
            var map = importer.GetExternalObjectMap();
            foreach (var (slot, materialPath) in TodaysLook)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null) continue;
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                if (map.TryGetValue(id, out var now) && now == material) continue;
                importer.AddRemap(id, material);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
            return changed;
        }

        // Export slot (Exports/Remodel/tools/export_rooftop_kit.py, look "stone") -> the kit's material. Since 2026-12-02
        // (user: "Quick fixes + repaint") the kit's own stone: textures painted for it (Assets/M_Textures/Rooftop_Kit: the
        // floor tile is one 8 m cube, the wall in 0.4 m courses), copies of today's rooftop materials, so the old rooftop
        // (Rooftop_Cursed_Mat, Rooftop_Wall_Mat) keeps its look.
        private static readonly (string slot, string material)[] TodaysLook =
        {
            ("Rooftop_Floor", "Assets/Materials/Rooftop_Kit_Floor_Mat.mat"),
            ("Rooftop_Wall", "Assets/Materials/Rooftop_Kit_Wall_Mat.mat"),
            ("Rooftop_Metal", "Assets/Materials/Bedroom_Metal_Mat.mat"),
        };

        // Its renderers' bounds in its own space (it sits at the origin, unturned, while this runs).
        private static Bounds LocalBounds(GameObject root)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var b = filter.sharedMesh.bounds;
                var m = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return bounds;
        }
    }
}
