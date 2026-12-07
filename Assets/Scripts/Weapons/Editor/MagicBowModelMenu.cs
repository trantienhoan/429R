using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Weapons > Magic Bow: Use Blender Bow Model (user 2026-12-07: "check the new bow. Put it in unity.
    /// We don't use the gem top and bottom anymore. Wood and metal. Keep the string and arrow as light material").
    /// The user's bow from Exports/Weapons_New/Magic_Bow/Magic_Bow.blend, exported to Assets/Models/Weapons/Magic_Bow.fbx
    /// (Limbs: wood + metal grip and tip caps) and Light_Arrow.fbx (the arrow of light, tail at its pivot, +Z).
    /// - Sets both FBX importers (no animation/cameras/lights; the Blender materials map onto Wood_Furniture_Mat,
    ///   Bedroom_Metal_Mat and the Light Arrow glow).
    /// - Magic_Bow: Model/Limbs shows the new mesh, Model/Gem Top and Gem Bottom are removed (the metal caps sit there),
    ///   Gem Rest stays. The string ends stay at the caps' middles (0, +-0.55, -0.15). The arrow line goes up from 0.09 to
    ///   ArrowHeight so the arrow lies on the new metal grip (its top is at 0.103) instead of going through it: Arrow Rest,
    ///   Nock Rest, the String handle, the Nocked Arrow and Gem Rest move with it. The three body colliders already fit
    ///   (the new limbs follow the old line within 5 mm).
    /// - The nocked arrow and Light_Arrow.prefab show the new arrow mesh with their own Light Arrow material.
    /// Everything else on the bow (charge, sounds, settings) is kept; never rerun Build Magic Bow. Re-runnable. The old
    /// code-built meshes stay in Assets/Data/Weapons/Magic Bow.
    /// </summary>
    public static class MagicBowModelMenu
    {
        private const string BowPath = "Assets/Prefabs/Weapon/Magic_Bow.prefab";
        private const string ArrowPath = "Assets/Prefabs/Weapon/Light_Arrow.prefab";
        private const string BowFbx = "Assets/Models/Weapons/Magic_Bow.fbx";
        private const string ArrowFbx = "Assets/Models/Weapons/Light_Arrow.fbx";
        private const string OldArrowMesh = "Assets/Data/Weapons/Magic Bow/Light_Arrow.asset";
        private const string WoodMat = "Assets/Materials/Wood_Furniture_Mat.mat";
        private const string MetalMat = "Assets/Materials/Bedroom_Metal_Mat.mat";
        private const string ArrowMat = "Assets/Data/Effects/Light Arrow.mat";

        private const float ArrowHeight = 0.112f;   // the metal grip's top (0.103) + the arrow shaft
        private const float TipHeight = 0.55f;      // the metal caps' middles
        private const float StringBack = -0.15f;

        [MenuItem("Tools/429 Game/Weapons/Magic Bow: Use Blender Bow Model")]
        public static void Use()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Magic Bow] Stop Play first: this changes the prefabs.");
                return;
            }
            SetImporter(BowFbx, ("Wood_Furniture", WoodMat), ("Bedroom_Metal", MetalMat));
            SetImporter(ArrowFbx, ("Light Arrow", ArrowMat));

            var limbsMesh = FindMesh(BowFbx);
            var arrowMesh = FindMesh(ArrowFbx);
            var limbsMats = Materials(BowFbx);
            if (limbsMesh == null || arrowMesh == null || limbsMats == null)
            {
                Debug.LogError("[Magic Bow] Export the FBX files first (Exports/Weapons_New/Magic_Bow).");
                return;
            }
            var oldArrow = AssetDatabase.LoadAssetAtPath<Mesh>(OldArrowMesh);
            var report = new List<string>();

            var bow = PrefabUtility.LoadPrefabContents(BowPath);
            try
            {
                var root = bow.transform;
                var model = root.Find("Model");
                if (model == null) { Debug.LogError("[Magic Bow] No Model child on " + BowPath); return; }

                var limbs = model.Find("Limbs");
                if (limbs == null) { limbs = new GameObject("Limbs").transform; limbs.SetParent(model, false); }
                limbs.localPosition = Vector3.zero; limbs.localRotation = Quaternion.identity; limbs.localScale = Vector3.one;
                var filter = limbs.GetComponent<MeshFilter>();
                if (filter == null) filter = limbs.gameObject.AddComponent<MeshFilter>();
                var renderer = limbs.GetComponent<MeshRenderer>();
                if (renderer == null) renderer = limbs.gameObject.AddComponent<MeshRenderer>();
                filter.sharedMesh = limbsMesh;
                renderer.sharedMaterials = limbsMats;
                report.Add($"Limbs = {limbsMesh.name} ({limbsMesh.vertexCount} verts, {limbsMesh.subMeshCount} parts: {string.Join(", ", System.Array.ConvertAll(limbsMats, m => m != null ? m.name : "none"))})");

                foreach (var gone in new[] { "Gem Top", "Gem Bottom" })
                {
                    var gem = model.Find(gone);
                    if (gem != null) { Object.DestroyImmediate(gem.gameObject); report.Add("removed " + gone); }
                }

                Place(root, "String Top", new Vector3(0f, TipHeight, StringBack), report);
                Place(root, "String Bottom", new Vector3(0f, -TipHeight, StringBack), report);
                Place(root, "Arrow Rest", new Vector3(0f, ArrowHeight, 0f), report);
                Place(root, "Nock Rest", new Vector3(0f, ArrowHeight, StringBack), report);
                Place(root, "String", new Vector3(0f, ArrowHeight, StringBack), report);
                Place(root, "Nocked Arrow", new Vector3(0f, ArrowHeight, StringBack), report);
                Place(model, "Gem Rest", new Vector3(0f, ArrowHeight - 0.012f, 0.022f), report);

                var line = root.Find("String Line")?.GetComponent<LineRenderer>();
                if (line != null)
                    line.SetPositions(new[]
                    {
                        new Vector3(0f, TipHeight, StringBack), new Vector3(0f, ArrowHeight, StringBack), new Vector3(0f, -TipHeight, StringBack),
                    });

                var nocked = root.Find("Nocked Arrow")?.GetComponent<MeshFilter>();
                if (nocked != null) { nocked.sharedMesh = arrowMesh; report.Add("Nocked Arrow = " + arrowMesh.name); }

                PrefabUtility.SaveAsPrefabAsset(bow, BowPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(bow); }

            var arrow = PrefabUtility.LoadPrefabContents(ArrowPath);
            try
            {
                int swapped = 0;
                foreach (var f in arrow.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.sharedMesh != oldArrow && f.sharedMesh != arrowMesh) continue;
                    f.sharedMesh = arrowMesh;
                    swapped++;
                }
                report.Add($"Light_Arrow.prefab: {swapped} arrow mesh(es) = {arrowMesh.name}");
                PrefabUtility.SaveAsPrefabAsset(arrow, ArrowPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(arrow); }

            AssetDatabase.SaveAssets();
            Debug.Log("[Magic Bow] Blender bow model in: " + string.Join(" | ", report));
        }

        [MenuItem("Tools/429 Game/Weapons/Magic Bow: Use Blender Bow Model", true)]
        private static bool CanUse() => !EditorApplication.isPlaying;

        private static void Place(Transform parent, string name, Vector3 at, List<string> report)
        {
            var t = parent.Find(name);
            if (t == null) { report.Add("MISSING " + name); return; }
            t.localPosition = at;
        }

        private static void SetImporter(string path, params (string name, string material)[] remaps)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.isReadable = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var (name, material) in remaps)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(material);
                if (mat != null) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
                else Debug.LogWarning("[Magic Bow] Missing material " + material);
            }
            importer.SaveAndReimport();
        }

        private static Mesh FindMesh(string path)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Mesh mesh) return mesh;
            return null;
        }

        private static Material[] Materials(string path)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var renderer = model != null ? model.GetComponentInChildren<MeshRenderer>(true) : null;
            return renderer != null ? renderer.sharedMaterials : null;
        }
    }
}
