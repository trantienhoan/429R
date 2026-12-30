using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The boxes, the bottles and the broken candies in the castle's style (user, 2026-12-28: "the paper boxes, the empty
    /// bottles and the broken candy still use the old textures"). Tools > 429 Game > Art > Castle Boxes And Bottles > New Look:
    /// - Paper_Box_0-5, Candy_Box, Empty_Bottle_1-5 and what they break into wear the models of
    ///   Tools/Art/Castle_Boxes_Bottles (one picture, one material). Only meshes and materials change: colliders, bodies, FSMs,
    ///   loot, places and times stay.
    /// - The Spitter Boxes open with the new lid and body.
    /// - A broken candy: two halves of its wrapper and three splinters in the colour of the candy that broke, in the wrapped
    ///   candies' own material. Candy_Drop is Candy_1's (and the candy pumpkin's); Candy_2, 4, 5, 7 and 8 each make a variant
    ///   of it. Nothing is pooled and nothing is coloured while playing, so there is nothing to reset. Its pieces keep their
    ///   names (Candy_Drop.000 ...): the candy magnet and the candy vacuum leave those alone.
    /// - The shop's pictures of Paper_Box_0 and Candy_Box are drawn again.
    /// What each part wore before is written down in Tools/Art/Castle_Boxes_Bottles/old_looks.json (the pictures in old_icons),
    /// and Old Look puts it all back from there. The old models and materials stay in the project. Safe to run again.
    /// </summary>
    public static class CastleBoxBottleMenu
    {
        private const string Tag = "[Castle Boxes And Bottles] ";
        private const string Menu = "Tools/429 Game/Art/Castle Boxes And Bottles/";
        private const string Models = "Assets/Models/Castle_Boxes_Bottles/", GoodsModel = Models + "Castle_Boxes_Bottles.fbx", CandyModel = Models + "Castle_Candy_Broken.fbx";
        private const string PicturePath = "Assets/M_Textures/Castle_Boxes_Bottles/Castle_Boxes_Bottles.png";
        // (Never "Wood" in this name: broken wooden things drop wooden weapons.)
        private const string MaterialPath = "Assets/Materials/Castle_Boxes_Bottles/Castle_Boxes_Bottles_Mat.mat";
        private const string CandyMaterialPath = "Assets/Models/Candies/Wrapped/Wrapped_Candy_Mat.mat";
        private const string Home = "Tools/Art/Castle_Boxes_Bottles/", RecordPath = Home + "old_looks.json", OldIcons = Home + "old_icons/";
        private const string Icons = "Assets/Data/Inventory/Icons/";
        private const string Whole = "Assets/Prefabs/Items/Breakable/", Broken = "Assets/Prefabs/Items/Broken_Stuffs/";
        private const string CandyDrop = Broken + "Candy_Drop.prefab";
        private const string Prefix = "Castle_";
        // How far a new model's sides may be from the old one's.
        private const float MostOff = 0.007f;

        private static readonly string[] Lidded = { "Paper_Box_0", "Paper_Box_1", "Paper_Box_3", "Paper_Box_4", "Paper_Box_5", "Candy_Box" };
        private static readonly string[] Shown = { "Paper_Box_0", "Candy_Box" };
        private static readonly int[] OtherCandies = { 2, 4, 5, 7, 8 };

        [Serializable]
        private class Look
        {
            public string prefab, part, name, mesh;
            public string[] materials;
        }

        [Serializable]
        private class Opening
        {
            public string prefab;
            public string[] meshes;
            public Bounds[] bounds;
        }

        [Serializable]
        private class Record
        {
            public List<Look> looks = new();
            public List<Opening> openings = new();
        }

        [MenuItem(Menu + "New Look")]
        public static void NewLookMenu() => Debug.Log(Tag + NewLook());

        [MenuItem(Menu + "Old Look")]
        public static void OldLookMenu() => Debug.Log(Tag + OldLook());

        private static string CandyDropOf(int candy) => $"{Broken}Candy_Drop_{candy}.prefab";

        // The new mesh for a part: the prefab's root, or a broken piece (.000, .001 ...).
        private static string MeshFor(string prefab, bool broken, string part)
        {
            if (!broken) return Prefix + prefab;
            int dot = part.LastIndexOf('.');
            if (dot < 0 || !int.TryParse(part.Substring(dot + 1), out int i)) return null;
            if (Lidded.Contains(prefab)) return $"{Prefix}{prefab}_Drop_{(i == 0 ? "Lid" : "Body")}";
            if (prefab == "Paper_Box_2") return $"{Prefix}{prefab}_Drop_{(i == 0 ? "Left" : "Right")}";
            return $"{Prefix}{prefab}_Drop_{i}";
        }

        public static string NewLook()
        {
            if (EditorApplication.isPlaying) return "Stop Play first.";
            var notes = new List<string>();
            SetModel(GoodsModel);
            SetModel(CandyModel);
            var meshes = new[] { GoodsModel, CandyModel }.SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Mesh>().ToDictionary(m => m.name);
            var candyLook = AssetDatabase.LoadAssetAtPath<Material>(CandyMaterialPath);
            if (meshes.Count == 0 || candyLook == null || AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath) == null) return $"Missing: {GoodsModel}, {CandyModel}, {PicturePath} or {CandyMaterialPath}.";
            var goods = GoodsMaterial();
            var record = ReadRecord();
            KeepOldIcons();

            foreach (string name in Lidded.Append("Paper_Box_2").Concat(Enumerable.Range(1, 5).Select(i => "Empty_Bottle_" + i)))
            {
                notes.Add(Dress(Whole + name + ".prefab", name, false, meshes, goods, record));
                notes.Add(Dress($"{Broken}{name}_Drop.prefab", name, true, meshes, goods, record));
            }

            // The candies: one drop for Candy_1, a variant of it for each of the others.
            notes.Add(Dress(CandyDrop, "Candy_1", true, meshes, candyLook, record));
            var plain = AssetDatabase.LoadAssetAtPath<GameObject>(CandyDrop);
            foreach (int candy in OtherCandies)
            {
                string path = CandyDropOf(candy);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    var copy = (GameObject)PrefabUtility.InstantiatePrefab(plain);
                    try { PrefabUtility.SaveAsPrefabAsset(copy, path); }
                    finally { UnityEngine.Object.DestroyImmediate(copy); }
                    notes.Add("made " + Path.GetFileNameWithoutExtension(path));
                }
                notes.Add(Dress(path, "Candy_" + candy, true, meshes, candyLook, null));
                notes.Add(Repoint($"{Whole}Candy_{candy}.prefab", CandyDrop, path));
            }
            WriteRecord(record);
            foreach (string name in Shown) PrefabIconMaker.MakeSprite(AssetDatabase.LoadAssetAtPath<GameObject>(Whole + name + ".prefab"), Icons + name + ".png");
            AssetDatabase.SaveAssets();
            return "New look: " + string.Join(", ", notes.Where(n => n.Length > 0)) + ".";
        }

        public static string OldLook()
        {
            if (EditorApplication.isPlaying) return "Stop Play first.";
            var record = ReadRecord();
            if (record.looks.Count == 0) return "Nothing written down in " + RecordPath + ".";
            var notes = new List<string>();
            foreach (int candy in OtherCandies) notes.Add(Repoint($"{Whole}Candy_{candy}.prefab", CandyDropOf(candy), CandyDrop));
            foreach (var group in record.looks.GroupBy(l => l.prefab))
                notes.Add(Change(group.Key, root =>
                {
                    int changed = 0;
                    foreach (var look in group)
                    {
                        var part = PartAt(root.transform, look.part);
                        if (part == null || (look.part.Length > 0 && part.name != look.name) || !part.TryGetComponent(out MeshFilter filter) || !part.TryGetComponent(out MeshRenderer renderer))
                        {
                            notes.Add($"{group.Key}: {look.name} isn't where it was");
                            continue;
                        }
                        var mesh = At<Mesh>(look.mesh);
                        var materials = look.materials.Select(At<Material>).ToArray();
                        if (filter.sharedMesh == mesh && renderer.sharedMaterials.SequenceEqual(materials)) continue;
                        filter.sharedMesh = mesh;
                        renderer.sharedMaterials = materials;
                        changed++;
                    }
                    var opening = record.openings.FirstOrDefault(o => o.prefab == group.Key);
                    if (opening != null && root.TryGetComponent(out SpitterBox spitter) && SetPieces(spitter, opening.meshes.Select(At<Mesh>).ToArray(), opening.bounds)) changed++;
                    return changed;
                }));
            foreach (string name in Shown)
                if (File.Exists(OldIcons + name + ".png"))
                {
                    File.Copy(OldIcons + name + ".png", Icons + name + ".png", true);
                    AssetDatabase.ImportAsset(Icons + name + ".png");
                }
            AssetDatabase.SaveAssets();
            return "Old look: " + string.Join(", ", notes.Where(n => n.Length > 0)) + ".";
        }

        // Puts the new meshes on one prefab. RECORD: where what it wears now is written down (null: nowhere).
        private static string Dress(string path, string name, bool broken, Dictionary<string, Mesh> meshes, Material material, Record record)
        {
            string said = "";
            string done = Change(path, root =>
            {
                int changed = 0;
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!broken && filter.gameObject != root) continue;
                    string wanted = MeshFor(name, broken, filter.name);
                    if (wanted == null || filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer renderer)) continue;
                    if (!meshes.TryGetValue(wanted, out var mesh))
                    {
                        said += $" (no {wanted})";
                        continue;
                    }
                    if (filter.sharedMesh == mesh && renderer.sharedMaterials.Length == 1 && renderer.sharedMaterial == material) continue;
                    if (!IsNew(filter.sharedMesh))
                    {
                        var was = filter.sharedMesh.bounds;
                        float off = Mathf.Max(Most(was.min - mesh.bounds.min), Most(was.max - mesh.bounds.max));
                        if (off > MostOff) said += $" (SIZE: {filter.name} is {off * 1000f:F1} mm off)";
                        if (record != null)
                        {
                            string part = PartOf(root.transform, filter.transform);
                            record.looks.RemoveAll(l => l.prefab == path && l.part == part);
                            record.looks.Add(new Look { prefab = path, part = part, name = filter.name, mesh = IdOf(filter.sharedMesh), materials = renderer.sharedMaterials.Select(IdOf).ToArray() });
                        }
                    }
                    filter.sharedMesh = mesh;
                    renderer.sharedMaterials = new[] { material };
                    changed++;
                }
                if (!broken && root.TryGetComponent(out SpitterBox spitter) && Open(spitter, path, name, meshes, record)) changed++;
                return changed;
            });
            return done + said;
        }

        // The Spitter Box's stand-in: the clean lid and body (or the two halves), where the old ones sat.
        private static bool Open(SpitterBox spitter, string path, string name, Dictionary<string, Mesh> meshes, Record record)
        {
            var pieces = new SerializedObject(spitter).FindProperty("pieces");
            var before = Enumerable.Range(0, pieces.arraySize).Select(i => pieces.GetArrayElementAtIndex(i)).ToArray();
            var old = before.Select(p => p.FindPropertyRelative("mesh").objectReferenceValue as Mesh).ToArray();
            if (old.Length != 2 || old.Any(m => m == null)) return false;
            var now = new Mesh[2];
            for (int i = 0; i < 2; i++)
            {
                var kind = (SpitterBox.PieceKind)before[i].FindPropertyRelative("kind").enumValueIndex;
                string end = kind == SpitterBox.PieceKind.Lid ? "Lid" : kind == SpitterBox.PieceKind.Body ? "Body" : old[i].bounds.center.x + before[i].FindPropertyRelative("position").vector3Value.x < 0f ? "Left" : "Right";
                if (!meshes.TryGetValue($"{Prefix}{name}_Open_{end}", out now[i])) return false;
            }
            if (!old.Any(IsNew))
            {
                record.openings.RemoveAll(o => o.prefab == path);
                record.openings.Add(new Opening { prefab = path, meshes = old.Select(IdOf).ToArray(), bounds = before.Select(p => p.FindPropertyRelative("bounds").boundsValue).ToArray() });
            }
            return SetPieces(spitter, now, now.Select(m => m.bounds).ToArray());
        }

        private static bool SetPieces(SpitterBox spitter, Mesh[] meshes, Bounds[] bounds)
        {
            var so = new SerializedObject(spitter);
            var pieces = so.FindProperty("pieces");
            if (pieces.arraySize != meshes.Length) return false;
            for (int i = 0; i < meshes.Length; i++)
            {
                pieces.GetArrayElementAtIndex(i).FindPropertyRelative("mesh").objectReferenceValue = meshes[i];
                pieces.GetArrayElementAtIndex(i).FindPropertyRelative("bounds").boundsValue = bounds[i];
            }
            return so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Every Create Object in a prefab that makes FROM makes TO instead.
        private static string Repoint(string path, string from, string to)
        {
            var was = AssetDatabase.LoadAssetAtPath<GameObject>(from);
            var now = AssetDatabase.LoadAssetAtPath<GameObject>(to);
            if (was == null || now == null) return "";
            return Change(path, root =>
            {
                int changed = 0;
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
                    if (!mine) continue;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed++;
                }
                return changed;
            });
        }

        // Opens a prefab, changes it, and saves it only if something changed.
        private static string Change(string path, Func<GameObject, int> edit)
        {
            string label = Path.GetFileNameWithoutExtension(path);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return "NO " + path;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int changed = edit(root);
                if (changed == 0) return "";
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return $"{label} {changed}";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static bool IsNew(Mesh mesh) => AssetDatabase.GetAssetPath(mesh).StartsWith(Models);

        private static float Most(Vector3 v) => Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z)));

        // ---- The new ones' models, picture and material ----

        private static void SetModel(string path)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer || importer.materialImportMode == ModelImporterMaterialImportMode.None) return;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            // (No normal map: no tangents.)
            importer.importTangents = ModelImporterTangents.None;
            importer.SaveAndReimport();
        }

        private static Material GoodsMaterial()
        {
            if (AssetImporter.GetAtPath(PicturePath) is TextureImporter importer && importer.maxTextureSize != 1024)
            {
                importer.sRGBTexture = true;
                // The alpha is how shiny it is, not how see-through.
                importer.alphaIsTransparency = false;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 1024;
                importer.anisoLevel = 2;
                var android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 512;
                android.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            var made = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            // (There already: its numbers are the user's to change.)
            if (made != null) return made;
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath);
            made = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            made.SetTexture("_BaseMap", picture);
            made.SetFloat("_Metallic", 0f);
            made.SetFloat("_Smoothness", 0.85f);
            made.SetFloat("_SmoothnessTextureChannel", 1f);
            made.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            // The old look's faint light of its own; the Box Bombs and Spitter Boxes glow through it, so it stays on.
            made.SetTexture("_EmissionMap", picture);
            made.SetColor("_EmissionColor", new Color(0.0784f, 0.0784f, 0.0784f, 1f));
            made.EnableKeyword("_EMISSION");
            made.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(made, MaterialPath);
            return made;
        }

        // ---- Written down ----

        private static void KeepOldIcons()
        {
            Directory.CreateDirectory(OldIcons);
            foreach (string name in Shown)
                if (!File.Exists(OldIcons + name + ".png") && File.Exists(Icons + name + ".png")) File.Copy(Icons + name + ".png", OldIcons + name + ".png");
        }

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
