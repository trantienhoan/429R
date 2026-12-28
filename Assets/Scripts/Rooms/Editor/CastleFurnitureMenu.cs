using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// The castle furniture and the Playroom's blocks (plan/art/Furniture/README.md, 2026-12-26): the user's own models with
    /// a new paint layout and new textures, whole and broken, in both seasons. Tools > 429 Game > Art > Castle Furniture >
    /// Put Them In: only the meshes and materials that are drawn change; colliders, bodies, FSMs, loot, names and places
    /// stay. The new meshes are the old ones, face for face (Tools/Art/Castle_Furniture/meshes.json says where each corner
    /// lies in the painting; build.py paints, match.py writes it). The quilts and table cloths wear one material per room
    /// whose picture the Christmas theme swaps (pumpkins, snowflakes). What each part wore before, in both themes, is
    /// written down in old_looks.json, and Back To The Old puts it back from there. Safe to run again.
    /// The rooms' dark furniture (Prefabs/Lair, user 2026-12-26: "New look, darker") wears the same meshes and paintings in
    /// darker materials (Castle_..._Dark_Mat: their colours are free to tune); the dark bed keeps its own blankets.
    /// </summary>
    public static class CastleFurnitureMenu
    {
        private const string Menu = "Tools/429 Game/Art/Castle Furniture/";
        private const string Tools = "Tools/Art/Castle_Furniture/", MeshesPath = Tools + "meshes.json", RecordPath = Tools + "old_looks.json";
        private const string Models = "Assets/Models/Castle_Furniture/", Textures = "Assets/M_Textures/Castle_Furniture/", Materials = "Assets/Materials/Castle_Furniture/";
        private const string Blocks = "Blocks", Chests = "Chest", Dark = "Dark";

        [Serializable]
        private class Part
        {
            public string mat;                  // a painting ("Bedroom", "Bedroom_Cloth") or "old:2" (that slot stays as it was)
            public int[] tris;
        }

        [Serializable]
        private class Piece
        {
            public string group, old, name;     // old = guid:file id of the mesh it is made from
            public int corners;                 // how many the old mesh has: another number means the model has changed since
            public int[] from;                  // per new corner: the old one it copies (empty: the old mesh stays)
            public float[] uv;
            public Part[] parts;
        }

        [Serializable]
        private class DarkDrop
        {
            public string bright, dark;         // the broken pieces a dark one shared with the bright furniture, and its own dark copy
            public string[] usedBy;
        }

        [Serializable]
        private class Recipe
        {
            public string[] prefabs, nested;    // nested: made of the others, with materials of their own
            public string[] oldMaterials;       // only these are replaced (the junkyard's own wood stays)
            public string[] dark, darkMaterials; // the dark ones, and the aged wood only they give up
            public DarkDrop[] darkDrops;
            public Piece[] pieces;
        }

        [Serializable]
        private class Look
        {
            public string group, prefab, part, name;
            public string mesh, themeMesh;      // everyday, and what the Christmas theme puts there
            public string[] materials, themeMaterials;
        }

        [Serializable]
        private class Own
        {
            public string group, prefab, part, property;
        }

        [Serializable]
        private class Record
        {
            public List<Look> looks = new();
            public List<Own> owns = new();      // theme rows that followed the prefab inside on Halloween, and now hold their own look
        }

        private class Wear
        {
            public Mesh mesh;
            public Material[] materials;
            public bool SameAs(Wear o) => mesh == o.mesh && materials.SequenceEqual(o.materials);
        }

        [MenuItem(Menu + "Put Them In", false, 1)]
        private static void PutInMenu() => Debug.Log("[Castle Furniture] " + PutIn(null));

        [MenuItem(Menu + "Back To The Old Furniture", false, 2)]
        private static void BackMenu() => Debug.Log("[Castle Furniture] " + Back(null));

        [MenuItem(Menu + "Only The Blocks/Put Them In", false, 21)]
        private static void BlocksInMenu() => Debug.Log("[Castle Furniture] " + PutIn(Blocks));

        [MenuItem(Menu + "Only The Blocks/Back To The Old", false, 22)]
        private static void BlocksBackMenu() => Debug.Log("[Castle Furniture] " + Back(Blocks));

        [MenuItem(Menu + "Only The Treasure Chests/Put Them In", false, 23)]
        private static void ChestsInMenu() => Debug.Log("[Castle Furniture] " + PutIn(Chests));

        [MenuItem(Menu + "Only The Treasure Chests/Back To The Old", false, 24)]
        private static void ChestsBackMenu() => Debug.Log("[Castle Furniture] " + Back(Chests));

        [MenuItem(Menu + "Only The Dark Furniture/Put Them In", false, 25)]
        private static void DarkInMenu() => Debug.Log("[Castle Furniture] " + PutIn(Dark));

        [MenuItem(Menu + "Only The Dark Furniture/Back To The Old", false, 26)]
        private static void DarkBackMenu() => Debug.Log("[Castle Furniture] " + Back(Dark));

        /// <summary>Puts the new look on (only one group's when named).</summary>
        public static string PutIn(string only)
        {
            if (EditorApplication.isPlaying) return "Stop Play first.";
            if (!File.Exists(MeshesPath)) return "No " + MeshesPath + ".";
            var recipe = JsonUtility.FromJson<Recipe>(File.ReadAllText(MeshesPath));
            var notes = new List<string>();
            var pack = ThemeMenu.Pack(ThemeState.Christmas, false);
            bool dressed = pack != null && ThemeMenu.Current == pack.themeName;
            var pieces = recipe.pieces.Where(p => only is null or Dark || p.group == only).ToList();

            foreach (string mat in pieces.SelectMany(p => p.parts).Select(p => p.mat).Where(m => !m.StartsWith("old:")).Distinct())
                if (Picture("Castle_" + mat, false) == null || Picture("Castle_" + mat + "_Normal", true) == null) return "No picture for " + mat + ".";
            // Wood Weapon Drops goes by the word "Wood" in the name of a piece's first material: what was wood stays wood,
            // and what wasn't (the sofas) wears a twin without the word.
            var mats = new Dictionary<string, Material>();
            Material Paint(string mat, bool wood, bool dark)
            {
                string key = mat + (wood && !mat.EndsWith("_Cloth") && !mat.StartsWith("Block_") ? "_Wood" : "") + (dark ? "_Dark" : "");
                if (!mats.TryGetValue(key, out var m)) mats[key] = m = MakeMaterial(key, mat, dark, pack, dressed);
                return m;
            }
            var now = MakeMeshes(pieces, notes);
            var ours = pieces.Where(p => now.ContainsKey(p.old)).ToDictionary(p => p.old);
            var oldMats = new HashSet<Material>(recipe.oldMaterials.Select(p => AssetDatabase.LoadAssetAtPath<Material>(p)).Where(m => m != null));
            // (A few prefabs wear the plain material that lies in the old model itself.)
            foreach (string model in recipe.pieces.Select(p => AssetDatabase.GUIDToAssetPath(p.old.Split(':')[0])).Distinct()) oldMats.UnionWith(AssetDatabase.LoadAllAssetsAtPath(model).OfType<Material>());
            if (pack != null) foreach (var r in pack.swaps) if (r.halloweenObject is Material h && oldMats.Contains(h) && r.themeObject is Material t && r.asset is GameObject) oldMats.Add(t);

            var darkMats = new HashSet<Material>(oldMats);
            darkMats.UnionWith(recipe.darkMaterials.Select(p => AssetDatabase.LoadAssetAtPath<Material>(p)).Where(m => m != null));

            // The new look of an old one (null: nothing of ours, or in wood of its own).
            Wear Dress(Wear was, bool dark, out string group)
            {
                group = null;
                if (was.mesh == null || !ours.TryGetValue(IdOf(was.mesh), out var piece)) return null;
                var used = piece.parts.Where(p => !p.mat.StartsWith("old:")).ToList();
                var olds = dark ? darkMats : oldMats;
                if (used.Count == 0 || !was.materials.Any(olds.Contains) || was.materials.Any(m => m != null && !olds.Contains(m) && !piece.parts.Any(p => p.mat.StartsWith("old:")))) return null;
                // (The playground's iron blocks aren't the Playroom's brass ones.)
                if (used[0].mat == "Block_Brass" && was.materials[0].name != "Jenga_Brass_Spooky") return null;
                // (The dark bed keeps its own blankets, as in the picture the user chose from.)
                if (dark && used[0].mat.EndsWith("_Cloth")) return null;
                group = dark ? Dark : piece.group;
                bool wood = was.materials[0] != null && was.materials[0].name.Contains("Wood");
                return new Wear
                {
                    mesh = now[piece.old],
                    materials = piece.parts.Select(p => p.mat.StartsWith("old:") ? was.materials[Mathf.Min(int.Parse(p.mat.Substring(4)), was.materials.Length - 1)] : Paint(p.mat, wood, dark)).ToArray(),
                };
            }

            var record = ReadRecord();
            // What the nested ones wear, before the prefabs inside them change.
            var kept = new Dictionary<string, List<(string part, Wear wear)>>();
            foreach (string path in only == Dark ? new string[0] : recipe.nested)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) continue;
                kept[path] = Drawn(asset).Where(r => MeshOf(r) != null && ours.ContainsKey(IdOf(MeshOf(r)))).Select(r => (PartOf(asset.transform, r.transform), WearOf(r))).ToList();
            }
            foreach (string path in only == Dark ? recipe.dark : recipe.prefabs.Concat(recipe.dark))
            {
                bool dark = recipe.dark.Contains(path);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { notes.Add("no " + path); continue; }
                var root = PrefabUtility.LoadPrefabContents(path);
                int changed = 0;
                try
                {
                    var rows = RowsOf(pack, path);
                    foreach (var r in Drawn(root))
                    {
                        var live = WearOf(r);
                        var mine = rows.Where(x => IsLook(x) && ThemeMenu.FindPart(root.transform, x.path) == r.transform).ToList();
                        var day = With(live, mine, false);
                        var xmas = With(live, mine, true);
                        var newDay = Dress(day, dark, out string group);
                        var newXmas = Dress(xmas, dark, out string group2);
                        if (newDay == null && newXmas == null) continue;
                        string part = PartOf(root.transform, r.transform);
                        record.looks.RemoveAll(l => l.prefab == path && l.part == part);
                        record.looks.Add(new Look { group = group ?? group2, prefab = path, part = part, name = r.name, mesh = IdOf(day.mesh), themeMesh = IdOf(xmas.mesh), materials = day.materials.Select(IdOf).ToArray(), themeMaterials = xmas.materials.Select(IdOf).ToArray() });
                        SetBoth(r, mine, newDay ?? day, newXmas ?? xmas, dressed, path, notes);
                        changed++;
                    }
                    if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                if (changed > 0) notes.Add($"{Path.GetFileNameWithoutExtension(path)} {changed}");
            }
            // (On Halloween the theme lets a part follow the prefab it comes from: these must keep their old mesh instead.)
            foreach (string path in only == Dark ? new string[0] : recipe.nested)
                foreach (var row in RowsOf(pack, path).Where(x => x.property == "m_Mesh" && IsLook(x) && !x.halloweenWasOverride && x.halloweenObject is Mesh m && ours.ContainsKey(IdOf(m))))
                {
                    row.halloweenWasOverride = true;
                    record.owns.Add(new Own { group = ours[IdOf(row.halloweenObject)].group, prefab = path, part = row.path, property = row.property });
                }
            foreach (var pair in kept)
            {
                if (pair.Value.Count == 0) continue;
                var root = PrefabUtility.LoadPrefabContents(pair.Key);
                try
                {
                    foreach (var (part, was) in pair.Value)
                    {
                        var r = PartAt(root.transform, part).GetComponent<Renderer>();
                        Wear look = Dress(was, false, out string group) ?? was;
                        record.looks.RemoveAll(l => l.prefab == pair.Key && l.part == part);
                        record.looks.Add(new Look { group = group ?? ours[IdOf(was.mesh)].group, prefab = pair.Key, part = part, name = r.name, mesh = IdOf(was.mesh), themeMesh = IdOf(was.mesh), materials = was.materials.Select(IdOf).ToArray(), themeMaterials = was.materials.Select(IdOf).ToArray() });
                        SetWear(r, look);
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, pair.Key);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                notes.Add($"{Path.GetFileNameWithoutExtension(pair.Key)} {pair.Value.Count} (its own wood)");
            }
            if (only is null or Dark)
                foreach (var drop in recipe.darkDrops)
                {
                    MakeDarkDrop(drop, mats.Values.Where(m => m != null).ToList(), notes);
                    Repoint(drop.usedBy, drop.bright, drop.dark, notes);
                }
            File.WriteAllText(RecordPath, JsonUtility.ToJson(record, true));
            if (pack != null) EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            return string.Join(", ", notes) + ".";
        }

        /// <summary>Puts back what every part wore before (only one group's when named), in both themes.</summary>
        public static string Back(string only)
        {
            if (EditorApplication.isPlaying) return "Stop Play first.";
            var record = ReadRecord();
            var looks = record.looks.Where(l => only == null || l.group == only).ToList();
            if (looks.Count == 0) return "Nothing written down in " + RecordPath + ".";
            var notes = new List<string>();
            var pack = ThemeMenu.Pack(ThemeState.Christmas, false);
            bool dressed = pack != null && ThemeMenu.Current == pack.themeName;
            foreach (var group in looks.GroupBy(l => l.prefab))
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(group.Key) == null) continue;
                var root = PrefabUtility.LoadPrefabContents(group.Key);
                int changed = 0;
                try
                {
                    var rows = RowsOf(pack, group.Key);
                    foreach (var look in group)
                    {
                        var part = PartAt(root.transform, look.part);
                        if (part == null || part.name != look.name || !part.TryGetComponent(out Renderer r)) { notes.Add($"{group.Key}: {look.name} isn't where it was"); continue; }
                        var mine = rows.Where(x => IsLook(x) && ThemeMenu.FindPart(root.transform, x.path) == part).ToList();
                        SetBoth(r, mine, new Wear { mesh = At<Mesh>(look.mesh), materials = look.materials.Select(At<Material>).ToArray() }, new Wear { mesh = At<Mesh>(look.themeMesh), materials = look.themeMaterials.Select(At<Material>).ToArray() }, dressed, group.Key, notes);
                        record.looks.Remove(look);
                        changed++;
                    }
                    if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, group.Key);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                notes.Add($"{Path.GetFileNameWithoutExtension(group.Key)} {changed}");
            }
            if (only is null or Dark && File.Exists(MeshesPath))
                foreach (var drop in JsonUtility.FromJson<Recipe>(File.ReadAllText(MeshesPath)).darkDrops)
                    Repoint(drop.usedBy, drop.dark, drop.bright, notes);
            foreach (var own in record.owns.Where(o => only == null || o.group == only).ToList())
            {
                foreach (var row in RowsOf(pack, own.prefab).Where(x => x.path == own.part && x.property == own.property && IsLook(x))) row.halloweenWasOverride = false;
                record.owns.Remove(own);
            }
            File.WriteAllText(RecordPath, JsonUtility.ToJson(record, true));
            if (pack != null) EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            return "Back: " + string.Join(", ", notes) + ".";
        }

        // ---- The dark book shelf and chairs broke into the bright ones' pieces: they get dark ones of their own ----

        private static void MakeDarkDrop(DarkDrop drop, List<Material> made, List<string> notes)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(drop.dark) != null) return;
            if (!AssetDatabase.CopyAsset(drop.bright, drop.dark)) { notes.Add("PROBLEM no copy of " + drop.bright); return; }
            var root = PrefabUtility.LoadPrefabContents(drop.dark);
            try
            {
                foreach (var r in Drawn(root))
                    r.sharedMaterials = r.sharedMaterials.Select(m =>
                    {
                        if (m == null || !m.name.StartsWith("Castle_")) return m;
                        string name = m.name.Replace("_Mat", "_Dark_Mat");
                        var dark = made.FirstOrDefault(x => x.name == name) ?? AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat");
                        if (dark == null) notes.Add($"PROBLEM no {name} for {root.name}");
                        return dark != null ? dark : m;
                    }).ToArray();
                PrefabUtility.SaveAsPrefabAsset(root, drop.dark);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            notes.Add("made " + Path.GetFileNameWithoutExtension(drop.dark));
        }

        // Only the saved value changes (which prefab a Create Object makes), no action is rebuilt.
        private static void Repoint(string[] prefabs, string from, string to, List<string> notes)
        {
            var was = AssetDatabase.LoadAssetAtPath<GameObject>(from);
            var now = AssetDatabase.LoadAssetAtPath<GameObject>(to);
            if (was == null || now == null) return;
            foreach (string path in prefabs)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                int changed = 0;
                try
                {
                    foreach (var fsm in root.GetComponentsInChildren<PlayMakerFSM>(true))
                    {
                        var so = new SerializedObject(fsm);
                        for (var p = so.GetIterator(); p.Next(true);)
                            if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == was) { p.objectReferenceValue = now; changed++; }
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                if (changed > 0) notes.Add($"{Path.GetFileNameWithoutExtension(path)} breaks into {now.name}");
            }
        }

        // ---- What a part wears, in both themes ----

        private static IEnumerable<Renderer> Drawn(GameObject root) => root.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer or SkinnedMeshRenderer);

        private static Mesh MeshOf(Renderer r) => r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;

        private static Wear WearOf(Renderer r) => new() { mesh = MeshOf(r), materials = r.sharedMaterials };

        private static void SetWear(Renderer r, Wear to)
        {
            if (r is SkinnedMeshRenderer s) s.sharedMesh = to.mesh;
            else r.GetComponent<MeshFilter>().sharedMesh = to.mesh;
            r.sharedMaterials = to.materials;
        }

        private static List<ThemeSwap> RowsOf(ThemePack pack, string prefab) =>
            pack == null ? new List<ThemeSwap>() : pack.swaps.Where(r => r.asset is GameObject && AssetDatabase.GetAssetPath(r.asset) == prefab).ToList();

        private static bool IsLook(ThemeSwap r) => r.kind == ThemeValueKind.Object && (r.property == "m_Mesh" && r.component != "MeshCollider" || Slot(r) >= 0);

        private static int Slot(ThemeSwap r)
        {
            const string start = "m_Materials.Array.data[";
            return r.property.StartsWith(start) && int.TryParse(r.property.Substring(start.Length).TrimEnd(']'), out int i) ? i : -1;
        }

        private static Wear With(Wear live, List<ThemeSwap> rows, bool theme)
        {
            var w = new Wear { mesh = live.mesh, materials = live.materials.ToArray() };
            foreach (var r in rows)
            {
                var o = theme ? r.themeObject : r.halloweenObject;
                int slot = Slot(r);
                if (r.property == "m_Mesh") w.mesh = o as Mesh;
                else if (slot >= 0 && slot < w.materials.Length) w.materials[slot] = o as Material;
            }
            return w;
        }

        private static void SetBoth(Renderer r, List<ThemeSwap> rows, Wear day, Wear xmas, bool dressed, string path, List<string> notes)
        {
            foreach (var row in rows)
            {
                int slot = Slot(row);
                if (row.property == "m_Mesh") { row.halloweenObject = day.mesh; row.themeObject = xmas.mesh; }
                else
                {
                    if (slot < day.materials.Length) row.halloweenObject = day.materials[slot];
                    if (slot < xmas.materials.Length) row.themeObject = xmas.materials[slot];
                }
            }
            if (day.materials.Length != xmas.materials.Length) notes.Add($"PROBLEM {path} {r.name}: {day.materials.Length} materials every day, {xmas.materials.Length} at Christmas");
            else
                for (int i = 0; i < day.materials.Length; i++)
                    if (day.materials[i] != xmas.materials[i] && !rows.Any(x => Slot(x) == i)) notes.Add($"PROBLEM {path} {r.name}: no theme row for slot {i}");
            if (day.mesh != xmas.mesh && !rows.Any(x => x.property == "m_Mesh")) notes.Add($"PROBLEM {path} {r.name}: no theme row for its mesh");
            SetWear(r, dressed ? xmas : day);
        }

        // ---- The new meshes: the old ones with another paint layout ----

        private static Dictionary<string, Mesh> MakeMeshes(List<Piece> pieces, List<string> notes)
        {
            var made = new Dictionary<string, Mesh>();
            Directory.CreateDirectory(Models);
            AssetDatabase.Refresh();
            foreach (var group in pieces.GroupBy(p => p.group))
            {
                string path = Models + "Castle_" + group.Key + "_Meshes.asset";
                var there = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name);
                bool any = there.Count > 0;
                foreach (var p in group)
                {
                    var old = At<Mesh>(p.old);
                    if (old == null || old.vertexCount != p.corners) { notes.Add($"PROBLEM {p.name}: " + (old == null ? "its old model is gone" : "its old model has changed, run match.py again")); continue; }
                    if (p.from == null || p.from.Length == 0) { made[p.old] = old; continue; }
                    var mesh = Relaid(old, p);
                    if (there.TryGetValue(p.name, out var asset)) { EditorUtility.CopySerialized(mesh, asset); Object.DestroyImmediate(mesh); mesh = asset; }
                    else if (!any) { AssetDatabase.CreateAsset(mesh, path); any = true; }
                    else AssetDatabase.AddObjectToAsset(mesh, path);
                    var so = new SerializedObject(mesh);
                    so.FindProperty("m_IsReadable").boolValue = old.isReadable;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(mesh);
                    made[p.old] = mesh;
                }
            }
            AssetDatabase.SaveAssets();
            return made;
        }

        private static Mesh Relaid(Mesh old, Piece p)
        {
            var mesh = new Mesh { name = p.name };
            using (var all = MeshUtility.AcquireReadOnlyMeshData(old))
            {
                var data = all[0];
                int n = old.vertexCount;
                T[] Copy<T>(Action<Unity.Collections.NativeArray<T>> read) where T : struct
                {
                    using var a = new Unity.Collections.NativeArray<T>(n, Unity.Collections.Allocator.Temp);
                    read(a);
                    return p.from.Select(i => a[i]).ToArray();
                }
                mesh.vertices = Copy<Vector3>(data.GetVertices);
                mesh.normals = Copy<Vector3>(data.GetNormals);
                if (data.HasVertexAttribute(VertexAttribute.Color)) mesh.colors32 = Copy<Color32>(data.GetColors);
                if (data.HasVertexAttribute(VertexAttribute.TexCoord1)) mesh.uv2 = Copy<Vector2>(a => data.GetUVs(1, a));
            }
            var uv = new Vector2[p.from.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(p.uv[i * 2], p.uv[i * 2 + 1]);
            mesh.uv = uv;
            if (old.bindposeCount > 0)
            {
                var weights = old.boneWeights;
                mesh.boneWeights = p.from.Select(i => weights[i]).ToArray();
                mesh.bindposes = old.bindposes;
            }
            mesh.subMeshCount = p.parts.Length;
            for (int i = 0; i < p.parts.Length; i++) mesh.SetTriangles(p.parts[i].tris, i, false);
            mesh.bounds = old.bounds;
            mesh.RecalculateTangents();
            MeshUtility.Optimize(mesh);
            return mesh;
        }

        // ---- The paintings ----

        private static Material MakeMaterial(string name, string painting, bool dark, ThemePack pack, bool dressed)
        {
            bool block = painting.StartsWith("Block_"), brass = painting == "Block_Brass", cloth = painting.EndsWith("_Cloth");
            string file = "Castle_" + painting;
            var picture = Picture(file, false);
            var bumps = Picture(file + "_Normal", true);
            var winter = cloth ? Picture(file + "_Xmas", false) : null;
            if (picture == null || bumps == null) return null;
            string path = Materials + "Castle_" + name + "_Mat.mat";
            var made = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (made == null)
            {
                Directory.CreateDirectory(Materials);
                AssetDatabase.Refresh();
                made = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Castle_" + name + "_Mat", enableInstancing = true };
                made.SetTexture("_BaseMap", picture);
                made.SetTexture("_BumpMap", bumps);
                made.EnableKeyword("_NORMALMAP");
                made.SetFloat("_Smoothness", brass ? 0.45f : block ? 0.3f : 0.22f);
                made.SetFloat("_Metallic", 0f);
                float glow = brass ? 0.18f : 0.15f;
                made.SetTexture("_EmissionMap", picture);
                made.SetColor("_EmissionColor", new Color(glow, glow, glow, 1f));
                if (dark)
                {
                    // old dark wood; its cloths keep more of their colour
                    made.SetColor("_BaseColor", cloth ? new Color(0.72f, 0.68f, 0.7f, 1f) : new Color(0.46f, 0.4f, 0.42f, 1f));
                    made.SetColor("_EmissionColor", cloth ? new Color(0.09f, 0.085f, 0.09f, 1f) : new Color(0.04f, 0.035f, 0.045f, 1f));
                }
                made.EnableKeyword("_EMISSION");
                made.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                AssetDatabase.CreateAsset(made, path);
            }
            if (winter != null && pack != null)
                foreach (string property in new[] { "_BaseMap", "_MainTex", "_EmissionMap" })
                {
                    if (!made.HasProperty(property)) continue;
                    var row = pack.swaps.FirstOrDefault(r => r.asset == made && r.property == property);
                    if (row == null) pack.swaps.Add(row = new ThemeSwap { asset = made, property = property, kind = ThemeValueKind.Object, note = "castle cloth prints" });
                    row.halloweenObject = picture;
                    row.themeObject = winter;
                    made.SetTexture(property, dressed ? winter : picture);
                    EditorUtility.SetDirty(made);
                }
            return made;
        }

        private static Texture2D Picture(string file, bool normal)
        {
            string path = Textures + file + ".png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return null;
            importer.GetSourceTextureWidthAndHeight(out int w, out int h);
            // the bumps are soft boards and pads: half size looks the same and saves about half of all the memory
            int size = normal ? Mathf.Max(w, h) / 2 : Mathf.Max(w, h);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
            var android = importer.GetPlatformTextureSettings("Android");
            if (importer.textureType != type || importer.maxTextureSize != size || importer.anisoLevel != 2 || !android.overridden || android.maxTextureSize != size / 2 || android.format != format)
            {
                importer.textureType = type;
                importer.sRGBTexture = !normal;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = size;
                importer.anisoLevel = 2;
                android.overridden = true;
                android.maxTextureSize = size / 2;
                android.format = format;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---- Written down ----

        private static Record ReadRecord() => File.Exists(RecordPath) ? JsonUtility.FromJson<Record>(File.ReadAllText(RecordPath)) : new Record();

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

        private static string IdOf(Object thing) =>
            thing != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(thing, out string guid, out long id) ? guid + ":" + id : "";

        private static T At<T>(string id) where T : Object
        {
            if (string.IsNullOrEmpty(id)) return null;
            var bits = id.Split(':');
            long file = long.Parse(bits[1]);
            return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(bits[0])).OfType<T>()
                .FirstOrDefault(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out _, out long other) && other == file);
        }
    }
}
