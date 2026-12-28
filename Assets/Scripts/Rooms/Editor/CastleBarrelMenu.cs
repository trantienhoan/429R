using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The castle barrels (plan/art/Furniture/Barrels/README.md, 2026-12-26): every wooden barrel wears the new model, oak
    /// or cursed, whole and broken. Tools > 429 Game > Art > Castle Barrels > Put Them In: only meshes and materials change;
    /// colliders, bodies, FSMs, loot and places stay. The scripted barrels (1 to 9) keep their open top, and the cursed ones
    /// break into cursed pieces (a copy of the Jack drop: barrel 9 still breaks into oak). What each part wore before is
    /// written down in Tools/Art/Castle_Barrels/old_looks.json, and Back To The Old Barrels puts it back from there: the old
    /// models and materials are all still in the project. Safe to run again.
    /// </summary>
    public static class CastleBarrelMenu
    {
        private const string Menu = "Tools/429 Game/Art/Castle Barrels/";
        private const string ModelPath = "Assets/Models/Castle_Barrels/Castle_Barrels.fbx", Textures = "Assets/M_Textures/Castle_Barrels/", Materials = "Assets/Materials/Castle_Barrels/";
        private const string RecordPath = "Tools/Art/Castle_Barrels/old_looks.json";
        private const string BedRoom = "Assets/Prefabs/BedRoom/", Broken = "Assets/Prefabs/Items/Broken_Stuffs/", House = "Assets/Prefabs/PlayGround/House_Pieces/", Bases = "Assets/Prefabs/Bases/";
        private const string JackDrop = Broken + "Wood_Barrel_Jack_Drop.prefab", CursedDrop = Broken + "Wood_Barrel_Jack_Drop_Cursed.prefab";

        // The old models. The Jack one's top is dark: things come out of it, so its new one is open.
        private static readonly string[] WholeModels = { "Assets/Models/Livingroom_Stuffs/Wood_Barrel.fbx", "Assets/Models/PlayGround/Wood_Barrel_2.fbx" };
        private const string OpenModel = "Assets/Models/Bedroom_Stuffs/Wood_Barrel_Jack.fbx";
        private static readonly string[] PieceModels = { "Assets/Models/Bedroom_Stuffs/Furniture_Drops/Wood_Barrel_Drop.fbx", "Assets/Models/Bedroom_Stuffs/Furniture_Drops/Wood_Barrel_2_drop.fbx" };

        private static IEnumerable<(string path, bool cursed)> Prefabs()
        {
            yield return (BedRoom + "Wood_Barrel.prefab", false);
            yield return (BedRoom + "Wood_Barrel2.prefab", false);
            yield return ("Assets/Prefabs/PlayGround/Wood_Barrel2.prefab", false);
            yield return (BedRoom + "Wood_Barrel_9.prefab", false);
            for (int i = 1; i <= 8; i++) yield return (BedRoom + $"Wood_Barrel_{i}.prefab", true);
            yield return (Broken + "Wood_Barrel_Drop.prefab", false);
            yield return (Broken + "Wood_Barrel2_Drop.prefab", false);
            yield return (JackDrop, false);
            yield return (CursedDrop, true);
            yield return (House + "House_Wood_Barrel.prefab", false);
            yield return (House + "House_Wood_Barrel_Jack.prefab", false);
            yield return (Bases + "Play_Ground_Z.prefab", false);
            yield return ("Assets/Dreamland/Prefabs/Dream_Barrel.prefab", false);
        }

        [Serializable]
        private class Look
        {
            public string prefab, part, name, mesh;
            public string[] materials;
        }

        [Serializable]
        private class Record
        {
            public List<Look> looks = new();
            public List<string> runners = new();
        }

        [MenuItem(Menu + "Put Them In")]
        public static void PutInMenu() => Debug.Log("[Castle Barrels] " + PutIn());

        [MenuItem(Menu + "Back To The Old Barrels")]
        public static void BackMenu() => Debug.Log("[Castle Barrels] " + Back());

        public static string PutIn()
        {
            if (EditorApplication.isPlaying) return "Stop Play first.";
            var notes = new List<string>();
            var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
            if (!meshes.TryGetValue("Castle_Barrel", out var whole) || !meshes.TryGetValue("Castle_Barrel_Open", out var open)) return "No barrels in " + ModelPath + ".";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var pieces = model.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("Castle_Barrel_Drop"))
                .Select(f => (mesh: f.sharedMesh, at: model.transform.InverseTransformPoint(f.transform.position))).ToList();
            if (pieces.Count != 12) return $"{pieces.Count} pieces in the model, not 12.";
            SetTextures();
            var oak = Material("Castle_Barrel_Oak_Mat", "Castle_Barrel_Oak", "Castle_Barrel_Oak", 0.15f);
            var cursed = Material("Castle_Barrel_Cursed_Mat", "Castle_Barrel_Cursed", "Castle_Barrel_Cursed_Glow", 1.35f);

            var old = OldMeshes();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CursedDrop) == null)
            {
                AssetDatabase.CopyAsset(JackDrop, CursedDrop);
                notes.Add("made " + CursedDrop);
            }
            var record = ReadRecord();
            foreach (var (path, isCursed) in Prefabs())
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    notes.Add("no " + path);
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(path);
                int changed = 0;
                string off = "";
                try
                {
                    foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (filter.sharedMesh == null || !old.TryGetValue(filter.sharedMesh, out var kind) || !filter.TryGetComponent(out MeshRenderer look)) continue;
                        var before = filter.sharedMesh.bounds;
                        Mesh now;
                        if (kind.isPiece)
                        {
                            // Its place in the barrel tells which piece it is, whatever the prefab calls it.
                            var nearest = pieces.OrderBy(p => (p.at - kind.at).sqrMagnitude).First();
                            if ((nearest.at - kind.at).magnitude > 0.05f)
                            {
                                notes.Add($"{path}: no new piece near {filter.name}");
                                continue;
                            }
                            now = nearest.mesh;
                        }
                        else now = kind.isOpen ? open : whole;
                        if ((now.bounds.center - before.center).magnitude > 0.03f || (now.bounds.size - before.size).magnitude > 0.05f)
                            off += $" {filter.name} was {before.size.ToString("F3")} at {before.center.ToString("F3")}, is {now.bounds.size.ToString("F3")} at {now.bounds.center.ToString("F3")};";
                        string part = PartOf(root.transform, filter.transform);
                        record.looks.RemoveAll(l => l.prefab == path && l.part == part);
                        record.looks.Add(new Look { prefab = path, part = part, name = filter.name, mesh = IdOf(filter.sharedMesh), materials = look.sharedMaterials.Select(IdOf).ToArray() });
                        filter.sharedMesh = now;
                        look.sharedMaterials = new[] { isCursed ? cursed : oak };
                        changed++;
                    }
                    if (isCursed && path != CursedDrop && Repoint(root, JackDrop, CursedDrop)) changed++;
                    if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                notes.Add($"{Path.GetFileNameWithoutExtension(path)} {changed}{(off.Length > 0 ? " (SIZE:" + off + ")" : "")}");
            }

            // The Back Road's obstacle: a closed one, its candies lie on the lid.
            foreach (string path in new[] { Bases + "Rooftop_Base_Z.prefab", Bases + "Rooftop_Base_Kit.prefab" })
                if (Runner(path, whole, new[] { cursed }, old, record)) notes.Add(Path.GetFileNameWithoutExtension(path) + "'s Back Road");
            WriteRecord(record);
            AssetDatabase.SaveAssets();
            return string.Join(", ", notes) + ".";
        }

        public static string Back()
        {
            if (EditorApplication.isPlaying) return "Stop Play first.";
            var record = ReadRecord();
            if (record.looks.Count == 0) return "Nothing written down in " + RecordPath + ".";
            var notes = new List<string>();
            foreach (var group in record.looks.GroupBy(l => l.prefab))
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(group.Key) == null) continue;
                var root = PrefabUtility.LoadPrefabContents(group.Key);
                int changed = 0;
                try
                {
                    foreach (var look in group)
                    {
                        var part = PartAt(root.transform, look.part);
                        if (part == null || part.name != look.name || !part.TryGetComponent(out MeshFilter filter) || !part.TryGetComponent(out MeshRenderer renderer))
                        {
                            notes.Add($"{group.Key}: {look.name} isn't where it was");
                            continue;
                        }
                        filter.sharedMesh = At<Mesh>(look.mesh);
                        renderer.sharedMaterials = look.materials.Select(At<Material>).ToArray();
                        changed++;
                    }
                    if (group.Key.StartsWith(BedRoom)) Repoint(root, CursedDrop, JackDrop);
                    if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, group.Key);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                notes.Add($"{Path.GetFileNameWithoutExtension(group.Key)} {changed}");
            }
            foreach (string line in record.runners)
            {
                var bits = line.Split('>');
                if (Runner(bits[0], At<Mesh>(bits[1]), bits[2].Split(',').Select(At<Material>).ToArray(), null, null)) notes.Add(Path.GetFileNameWithoutExtension(bits[0]) + "'s Back Road");
            }
            AssetDatabase.SaveAssets();
            return "Back: " + string.Join(", ", notes) + ".";
        }

        // ---- The old ones ----

        private struct Old
        {
            public bool isPiece, isOpen;
            public Vector3 at;
        }

        private static Dictionary<Mesh, Old> OldMeshes()
        {
            var old = new Dictionary<Mesh, Old>();
            foreach (string path in WholeModels) Add(path, false, false);
            Add(OpenModel, false, true);
            foreach (string path in PieceModels) Add(path, true, false);
            return old;

            void Add(string path, bool piece, bool open)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
                    if (f.sharedMesh != null && f.sharedMesh.vertexCount > 0)
                        old[f.sharedMesh] = new Old { isPiece = piece, isOpen = open, at = model.transform.InverseTransformPoint(f.transform.position) };
            }
        }

        // The prefab every FSM in here makes when it breaks: another one instead.
        private static bool Repoint(GameObject root, string from, string to)
        {
            var was = AssetDatabase.LoadAssetAtPath<GameObject>(from);
            var now = AssetDatabase.LoadAssetAtPath<GameObject>(to);
            if (was == null || now == null) return false;
            bool any = false;
            foreach (var fsm in root.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                var so = new SerializedObject(fsm);
                bool mine = false;
                for (var p = so.GetIterator(); p.Next(true);)
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == was)
                    {
                        p.objectReferenceValue = now;
                        mine = true;
                    }
                if (mine) so.ApplyModifiedPropertiesWithoutUndo();
                any |= mine;
            }
            return any;
        }

        private static bool Runner(string path, Mesh mesh, Material[] materials, Dictionary<Mesh, Old> old, Record record)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var runner = asset != null ? asset.GetComponentInChildren<Game.Runner.BackRoadRunner>(true) : null;
            if (runner == null || mesh == null) return false;
            var so = new SerializedObject(runner);
            var m = so.FindProperty("barrelMesh");
            var list = so.FindProperty("barrelMaterials");
            if (record != null)
            {
                if (m.objectReferenceValue is not Mesh before || !old.ContainsKey(before)) return false;
                var mats = Enumerable.Range(0, list.arraySize).Select(i => IdOf(list.GetArrayElementAtIndex(i).objectReferenceValue));
                record.runners.RemoveAll(l => l.StartsWith(path + ">"));
                record.runners.Add(path + ">" + IdOf(before) + ">" + string.Join(",", mats));
            }
            m.objectReferenceValue = mesh;
            list.arraySize = materials.Length;
            for (int i = 0; i < materials.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = materials[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(runner);
            AssetDatabase.SaveAssetIfDirty(asset);
            return true;
        }

        // ---- The new ones' textures and materials ----

        private static void SetTextures()
        {
            foreach (string file in new[] { "Castle_Barrel_Oak", "Castle_Barrel_Cursed", "Castle_Barrel_Cursed_Glow", "Castle_Barrel_Normal" })
            {
                if (AssetImporter.GetAtPath(Textures + file + ".png") is not TextureImporter importer) continue;
                bool normal = file.EndsWith("Normal");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 1024;
                importer.anisoLevel = 2;
                var android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 512;
                android.format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                if (EditorUtility.IsDirty(importer) || importer.textureType == TextureImporterType.NormalMap) importer.SaveAndReimport();
            }
        }

        private static Material Material(string name, string albedo, string glow, float strength)
        {
            string path = Materials + name + ".mat";
            var made = AssetDatabase.LoadAssetAtPath<Material>(path);
            // (There already: its numbers are the user's to change.)
            if (made != null) return made;
            Directory.CreateDirectory(Materials);
            made = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            made.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + albedo + ".png"));
            made.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "Castle_Barrel_Normal.png"));
            made.EnableKeyword("_NORMALMAP");
            made.SetFloat("_Smoothness", 0.22f);
            made.SetFloat("_Metallic", 0f);
            made.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + glow + ".png"));
            made.SetColor("_EmissionColor", new Color(strength, strength, strength, 1f));
            made.EnableKeyword("_EMISSION");
            made.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(made, path);
            return made;
        }

        // ---- Written down ----

        private static Record ReadRecord() => File.Exists(RecordPath) ? JsonUtility.FromJson<Record>(File.ReadAllText(RecordPath)) : new Record();
        private static void WriteRecord(Record record) => File.WriteAllText(RecordPath, JsonUtility.ToJson(record, true));

        private static string PartOf(Transform root, Transform part)
        {
            string path = "";
            for (var t = part; t != root; t = t.parent) path = t.GetSiblingIndex() + (path.Length > 0 ? "/" + path : "");
            return path;
        }

        private static Transform PartAt(Transform root, string path)
        {
            if (path.Length == 0) return root;
            foreach (string bit in path.Split('/'))
            {
                int i = int.Parse(bit);
                if (i >= root.childCount) return null;
                root = root.GetChild(i);
            }
            return root;
        }

        private static string IdOf(UnityEngine.Object thing) =>
            thing != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(thing, out string guid, out long id) ? guid + ":" + id : "";

        private static T At<T>(string id) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(id)) return null;
            var bits = id.Split(':');
            long file = long.Parse(bits[1]);
            return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(bits[0])).OfType<T>()
                .FirstOrDefault(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out _, out long other) && other == file);
        }
    }
}
