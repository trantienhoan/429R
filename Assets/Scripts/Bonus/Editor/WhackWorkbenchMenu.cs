using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Bonus.Editor
{
    /// <summary>
    /// Whack-a-Snowman's workbench (GPT's Concept A, plan/art/429-Snowman-Workbench.png, 2026-12-28): a table and a board that
    /// match the new stool. Tools > 429 Game > Bonus > Whack Workbench: New Look gives Whack_Cabinet and Whack_Scoreboard on
    /// Whack_Machine their new meshes and the stool's material, for Halloween and Christmas alike; the holes, heads, mallets and
    /// texts aren't touched. The board keeps its old collider, so swings and candies meet what they always met. What the parts
    /// wore before is written down in Tools/Art/Whack_Workbench/old_looks.json, and Old Look puts it back from there. Both lay
    /// the Christmas lights round the board again. Made by Tools/Art/Whack_Workbench/model.py. Safe to run again.
    /// </summary>
    public static class WhackWorkbenchMenu
    {
        private const string MenuPath = "Tools/429 Game/Bonus/Whack Workbench: ";
        private const string MachinePath = "Assets/Prefabs/Bonus/Whack/Whack_Machine.prefab", RoundPath = "Assets/Prefabs/Bonus/Whack/Whack_Round.prefab";
        private const string ModelPath = "Assets/Models/Bonus/Whack/Whack_Workbench.fbx", RecordPath = "Tools/Art/Whack_Workbench/old_looks.json";
        private const string Table = "Whack_Cabinet", Board = "Whack_Scoreboard";

        [Serializable]
        private class Look
        {
            public string part, mesh, collider;
            public string[] materials;
        }

        [Serializable]
        private class Record
        {
            public List<Look> looks = new();
        }

        [MenuItem(MenuPath + "New Look")]
        private static void NewMenu() => Debug.Log("[Whack Workbench] " + NewLook());

        [MenuItem(MenuPath + "Old Look")]
        private static void OldMenu() => Debug.Log("[Whack Workbench] " + OldLook());

        [MenuItem(MenuPath + "New Look", true)]
        [MenuItem(MenuPath + "Old Look", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string NewLook()
        {
            if (!CanRun()) return "Stop Play first.";
            ImportSettings();
            var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToList();
            var round = AssetDatabase.LoadAssetAtPath<GameObject>(RoundPath);
            // The stool's own material: one finish for the table, the board and the stool.
            var finish = round != null ? new SerializedObject(round.GetComponent<WhackRound>()).FindProperty("stoolFinish").objectReferenceValue as Material : null;
            if (finish == null) return "No Stool Finish on " + RoundPath + ": nothing changed.";
            var record = File.Exists(RecordPath) ? JsonUtility.FromJson<Record>(File.ReadAllText(RecordPath)) : new Record();
            string said = Change((name, filter, look, solid) =>
            {
                var mesh = meshes.FirstOrDefault(m => m.name == name);
                if (mesh == null) return "no " + name + " in " + ModelPath;
                if (AssetDatabase.GetAssetPath(filter.sharedMesh) != ModelPath)
                {
                    record.looks.RemoveAll(l => l.part == name);
                    record.looks.Add(new Look { part = name, mesh = IdOf(filter.sharedMesh), collider = IdOf(solid.sharedMesh), materials = look.sharedMaterials.Select(IdOf).ToArray() });
                }
                filter.sharedMesh = mesh;
                look.sharedMaterials = new[] { finish };
                // (Its wells are deeper: what falls in lies on the floor you see.)
                if (name == Table) solid.sharedMesh = mesh;
                return name + " new";
            });
            File.WriteAllText(RecordPath, JsonUtility.ToJson(record, true));
            return said + ThemeWhackChristmasMenu.BoardLights();
        }

        public static string OldLook()
        {
            if (!CanRun()) return "Stop Play first.";
            if (!File.Exists(RecordPath)) return "Nothing written down in " + RecordPath + ".";
            var record = JsonUtility.FromJson<Record>(File.ReadAllText(RecordPath));
            return Change((name, filter, look, solid) =>
            {
                var was = record.looks.FirstOrDefault(l => l.part == name);
                var mesh = was != null ? At<Mesh>(was.mesh) : null;
                if (mesh == null) return name + " isn't written down";
                filter.sharedMesh = mesh;
                look.sharedMaterials = was.materials.Select(At<Material>).ToArray();
                solid.sharedMesh = At<Mesh>(was.collider);
                return name + " old";
            }) + ThemeWhackChristmasMenu.BoardLights();
        }

        private static string Change(Func<string, MeshFilter, MeshRenderer, MeshCollider, string> dress)
        {
            var root = PrefabUtility.LoadPrefabContents(MachinePath);
            string said = "";
            try
            {
                foreach (string name in new[] { Table, Board })
                {
                    var part = root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == name);
                    if (part == null || !part.TryGetComponent(out MeshRenderer look) || !part.TryGetComponent(out MeshCollider solid)) return "No " + name + " on " + MachinePath + ": nothing changed.";
                    said += dress(name, part, look, solid) + ", ";
                }
                PrefabUtility.SaveAsPrefabAsset(root, MachinePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return said;
        }

        // Vertex colours only: no materials, no animation.
        private static void ImportSettings()
        {
            if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter importer || importer.materialImportMode == ModelImporterMaterialImportMode.None) return;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = importer.importVisibility = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importTangents = ModelImporterTangents.None;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        private static string IdOf(UnityEngine.Object thing) =>
            thing != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(thing, out string guid, out long id) ? guid + ":" + id : "";

        private static T At<T>(string id) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(id)) return null;
            var bits = id.Split(':');
            return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(bits[0])).OfType<T>()
                .FirstOrDefault(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out _, out long id2) && id2 == long.Parse(bits[1]));
        }
    }
}
