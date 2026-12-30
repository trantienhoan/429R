using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 41 New Weapon Paint (user, 2026-12-25: "Check new model for the Broom, Hammer
    /// and many thing in 429_reskin.blend"): the other weapons as on the cards: broom, tool hammer, bat, wooden sword and shield,
    /// the Boongs, skull gun and skull bullet, flip-flops, pillow, whack mallet and Gate 1's hammer. The cards show one look, so
    /// both themes have it. "41 ... Off" gives every old line back. Safe to run again, and after a new export.
    ///
    /// Only the paint is new. Tools/Art/Reskin/Unity/Weapons/Paint (Scripts/weapons_new/export_paint.py) holds a picture per weapon
    /// and how it lies on the faces; this menu lays it on a copy of the game's own mesh. So shape, size, bones, colliders, grip,
    /// damage and wear aren't touched. The pieces a weapon breaks into get the same picture, laid over them from the whole one.
    /// The inventory pictures are drawn again (the old ones are kept in Old_Icons).
    /// The snowball and the bowling ball are in "New Snow Props", the pan, bow and arrow in 39.
    /// </summary>
    public static class ThemeWeaponPaintMenu
    {
        private const string Tag = "[Weapon Paint]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/41 New Weapon Paint";
        private const string Source = "Tools/Art/Reskin/Unity/Weapons/Paint/", OldLines = Source + "Old_Lines.txt";
        private const string Icons = "Assets/Data/Inventory/Icons/", Meshes = "Assets/Models/Weapons/New_Paint/", Pictures = "Assets/M_Textures/New_Weapons/", Materials = "Assets/Materials/New_Weapons/";
        private const string Wp = "Assets/Prefabs/Weapon/", Bk = "Assets/Prefabs/Items/Broken_Stuffs/", Bed = "Assets/Models/Bedroom_Stuffs/", Wm = "Assets/Models/Weapons/";
        private const float Glow = 0.16f;
        private const string Pillow = Wp + "Hammer_Pillow.prefab", PillowOld = "Assets/Materials/Bedroom_Set_1_Mat.mat";

        private class Look
        {
            public string key;
            public string[] models;              // the files the meshes come from
            public string[] prefabs;             // who wears it (the first one also shows how the whole weapon lies)
            public string pieces;                // the prefab it breaks into
            public float least = 0.995f;         // how much of the Blender shape has to be the game's
            public bool fresh;                   // the Blender shape itself instead of the game's (its colliders stay)
            public (string item, float yaw, float roll)[] icons = Array.Empty<(string, float, float)>();
        }

        private static readonly Look[] Looks =
        {
            new() { key = "Broom", models = new[] { Bed + "Broom.fbx" }, prefabs = new[] { Wp + "Hammer_Broom.prefab" }, pieces = Bk + "Broom_Broken_Part.prefab", icons = new[] { ("Hammer_Broom", 0f, 145f) } },
            new() { key = "Tool_Hammer", models = new[] { Bed + "Tool_Hammer.fbx" }, prefabs = new[] { Wp + "Hammer_Tool.prefab" }, pieces = Bk + "Tool_Hammer_Drop.prefab", icons = new[] { ("Hammer_Tool", 90f, -36f) } },
            new() { key = "Baseball_Bat", least = 0.65f, models = new[] { Wm + "Weapon_Baseball_Bat.fbx" }, prefabs = new[] { Wp + "Weapon_Baseball_Bat.prefab" }, pieces = Bk + "Weapon_Baseball_Bat_Broken_Part.prefab", icons = new[] { ("Weapon_Baseball_Bat", 0f, 35f) } },
            new() { key = "Wooden_Sword", models = new[] { Wm + "Weapon_Wooden_Sword.fbx" }, prefabs = new[] { Wp + "Weapon_Wooden_Sword.prefab" }, pieces = Bk + "Weapon_Wooden_Sword_Broken_Part.prefab", icons = new[] { ("Weapon_Wooden_Sword", 90f, 145f) } },
            new() { key = "Wooden_Shield", models = new[] { Wm + "Weapon_Wooden_Shield.fbx" }, prefabs = new[] { Wp + "Weapon_Wooden_Shield.prefab" }, pieces = Bk + "Weapon_Wooden_Shield_Broken_Part.prefab", icons = new[] { ("Weapon_Wooden_Shield", 270f, 0f) } },
            new() { key = "Boong_Hammer", models = new[] { Bed + "Boong_E031.fbx" }, prefabs = new[] { Wp + "Hammer_Boong.prefab", Wp + "Hammer_Boong 2ND.prefab" }, pieces = Bk + "Boong_E031_Drop.prefab", icons = new[] { ("Hammer_Boong", 0f, 0f) } },
            new() { key = "Boong_Bone", models = new[] { Bed + "Boong_Bone.fbx" }, prefabs = new[] { Wp + "Hammer_Boong_Bone.prefab" }, icons = new[] { ("Hammer_Boong_Bone", 0f, 0f) } },
            new() { key = "Bus_Boong", models = new[] { Bed + "Boong_V01.fbx" }, prefabs = new[] { Wp + "Bus_Boong.prefab" }, pieces = Bk + "Boong_V01_Drop.prefab", icons = new[] { ("Bus_Boong", 0f, 0f) } },
            new() { key = "Elon_Boong", models = new[] { Bed + "Elon_Boong.fbx" }, prefabs = new[] { Wp + "Elon_Boong.prefab", Wp + "Elon_Bullet.prefab" }, icons = new[] { ("Elon_Boong", 90f, 0f) } },
            new() { key = "Skull_Gun", models = new[] { Bed + "Boong_Bone_Gun.fbx" }, prefabs = new[] { Wp + "Boong_Gun.prefab" }, icons = new[] { ("Boong_Gun", 90f, -36f) } },
            new() { key = "Skull_Bullet", models = new[] { "Assets/Models/Livingroom_Stuffs/Skull_2.fbx" }, prefabs = new[] { Wp + "Boong_Skull_Bullet.prefab" } },
            new() { key = "Flip_Flops", models = new[] { Bed + "flip_flop.fbx" }, prefabs = new[] { Wp + "Flip_Flop_L.prefab", Wp + "Flip_Flop_R.prefab" }, icons = new[] { ("Flip_Flop_L", 0f, 0f), ("Flip_Flop_R", 0f, 0f) } },
            new() { key = "Flip_Flops_2", least = 0.85f, models = new[] { Bed + "flip_flop2.L.fbx", Bed + "flip_flop2.R.fbx" }, prefabs = new[] { Wp + "Flip_Flop2_L.prefab", Wp + "Flip_Flop2_R.prefab" }, icons = new[] { ("Flip_Flop2_L", 0f, 0f), ("Flip_Flop2_R", 0f, 0f) } },
            new() { key = "Pillow", fresh = true, models = new[] { Bed + "Bedroom_Bed_Pillow.fbx" }, prefabs = new[] { Pillow }, icons = new[] { ("Hammer_Pillow", 90f, 0f) } },
            new() { key = "Whack_Mallet", models = new[] { "Assets/Models/Bonus/Whack/Whack_Mallet.fbx" }, prefabs = new[] { "Assets/Prefabs/Bonus/Whack/Whack_Hammer.prefab" } },
            new() { key = "Range_Hammer", models = new[] { "Assets/Prefabs/Bonus/Slime_Field/Range_Hammer.asset" }, prefabs = new[] { "Assets/Prefabs/Bonus/Slime_Field/Range_Hammer.prefab" } },
        };

        [MenuItem(MenuPath, false, 94)]
        public static void Run() => EditorUtility.DisplayDialog("New Weapon Paint", Build(), "OK");

        [MenuItem(MenuPath + " Off", false, 95)]
        public static void RunOff() => EditorUtility.DisplayDialog("New Weapon Paint", Off(), "OK");

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new paint on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var lost = Looks.SelectMany(l => new[] { l.key + ".txt", "W_" + l.key + ".png" }).Where(f => !File.Exists(Source + f)).ToList();
            if (lost.Count > 0) return Log("no " + string.Join(", ", lost) + " in " + Source + ": run export_paint.py first.");
            // (The wooden sword and shield may wear their new shapes: those step aside, and come back at the end.)
            bool newGear = ThemeNewWoodenGearMenu.IsOn;
            if (newGear) ThemeNewWoodenGearMenu.Off();
            foreach (string folder in new[] { Meshes, Pictures, Materials }) SetupUtility.EnsureFolder(folder.TrimEnd('/'));
            var report = new StringBuilder(Tag + "\n");
            var kept = ReadOld();
            foreach (var look in Looks)
            {
                try { Paint(look, kept, report); }
                catch (Exception e) { report.AppendLine($"  LOOK AT: {look.key} stays as it was: {e.Message}"); }
            }
            WriteOld(kept);
            PillowRow(true);
            AssetDatabase.SaveAssets();
            foreach (var look in Looks) DrawIcons(look, report);
            if (newGear) report.AppendLine(ThemeNewWoodenGearMenu.Build());
            return Log(report.ToString());
        }

        /// <summary>The old paint again. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var kept = ReadOld();
            if (kept.Count == 0) return Log("the old paint is still on.");
            var report = new StringBuilder(Tag + " off:\n");
            bool newGear = ThemeNewWoodenGearMenu.IsOn;
            if (newGear) ThemeNewWoodenGearMenu.Off();
            foreach (var file in kept.GroupBy(k => k.Key.path).ToList())
            {
                var parts = Split(file.Key, out string raw);
                foreach (var row in file)
                {
                    int i = parts.FindIndex(p => p.StartsWith("--- !u!") && Id(p) == row.Key.id);
                    if (i < 0) { report.AppendLine($"  LOOK AT: {file.Key}: no part {row.Key.id}."); continue; }
                    parts[i] = row.Key.field == "m_Mesh" ? SetMesh(parts[i], row.Value) : SetMaterials(parts[i], row.Value);
                }
                Write(file.Key, raw, parts, report);
            }
            File.Delete(OldLines);
            PillowRow(false);
            AssetDatabase.SaveAssets();
            foreach (string item in Looks.SelectMany(l => l.icons).Select(i => i.item).Where(i => File.Exists(Source + "Old_Icons/" + i + ".png")))
                Put(Source + "Old_Icons/" + item + ".png", Icons + item + ".png");
            if (newGear) report.AppendLine(ThemeNewWoodenGearMenu.Build());
            return Log(report.ToString());
        }

        // ---------------------------------------------------------------- one weapon

        private static void Paint(Look look, Dictionary<(string path, string id, string field), string> kept, StringBuilder report)
        {
            var material = MaterialOf(look.key);
            var shapes = ReadShapes(Source + look.key + ".txt");
            string box = Meshes + look.key + ".asset";
            var swap = new Dictionary<string, string>();       // old mesh line -> new mesh line
            var notes = new List<string>();
            string first = null;                               // (Unity names the first mesh of a file after the file.)
            foreach (string model in look.models)
                foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(model).OfType<Mesh>().OrderBy(m => m.name, StringComparer.Ordinal))
                {
                    // (Only the left second flip-flop is in the Blender file; the right one is the same shape the other way round.)
                    var shape = shapes.FirstOrDefault(s => s.name == mesh.name) ?? (shapes.Count == 1 ? shapes[0] : null);
                    if (shape == null) throw new InvalidOperationException($"no {mesh.name} in {look.key}.txt");
                    var fit = Fit(mesh.vertices, shape, look.fresh ? 0f : look.least, out float good, look.fresh);
                    if (look.fresh && fit != null)
                    {
                        var made = Fresh(shape, fit.Value);
                        notes.Add($"{mesh.name} {mesh.vertexCount} -> {made.vertexCount} points, the Blender shape itself ({good:P0} of it the old one's)");
                        swap[Line(mesh)] = Line(Keep(made, box, (first ??= mesh.name) == mesh.name ? look.key : mesh.name));
                        continue;
                    }
                    if (fit == null) throw new InvalidOperationException($"{mesh.name} isn't the shape of the Blender file ({good:P0} fits)");
                    var painted = Lay(new[] { (mesh, Matrix4x4.identity) }, shape, fit.Value, out int strays, out bool same)[0];
                    notes.Add($"{mesh.name} {mesh.vertexCount} -> {(same ? mesh.vertexCount : painted.vertexCount)} points{(strays > 0 ? $", {strays} faces laid by hand" : "")}{(same ? " (its own layout)" : "")}");
                    if (same) { UnityEngine.Object.DestroyImmediate(painted); swap[Line(mesh)] = Line(mesh); continue; }
                    swap[Line(mesh)] = Line(Keep(painted, box, (first ??= mesh.name) == mesh.name ? look.key : mesh.name));
                }
            if (look.pieces != null) Pieces(look, shapes, box, swap, notes);
            AssetDatabase.SaveAssets();
            string mat = Line(material);
            int done = 0;
            foreach (string path in look.prefabs.Concat(look.pieces != null ? new[] { look.pieces } : Array.Empty<string>())) done += Dress(path, swap, mat, kept, report);
            report.AppendLine($"  {look.key}: {string.Join("; ", notes)}; {done} parts dressed");
        }

        // The pieces: all of them together are the whole weapon, so they're laid over it as they stand in their prefab.
        private static void Pieces(Look look, List<Shape> shapes, string box, Dictionary<string, string> swap, List<string> notes)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(look.pieces);
            var parts = prefab.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null).ToList();
            // (Run again: the pieces wear the new meshes, the old ones have the same names in the model.)
            var meshes = parts.Select(f => (own: Original(f.sharedMesh, look.pieces), at: prefab.transform.worldToLocalMatrix * f.transform.localToWorldMatrix)).ToList();
            if (meshes.Any(m => m.own == null)) { notes.Add("LOOK AT: a piece without its old mesh"); return; }
            var all = meshes.SelectMany(m => m.own.vertices.Select(v => m.at.MultiplyPoint3x4(v))).ToArray();
            var fit = Fit(all, shapes[0], 0.55f, out float good);
            if (fit == null) { notes.Add($"LOOK AT: its pieces don't fit it ({good:P0}): they keep the old paint"); return; }
            var painted = Lay(meshes.Select(m => (m.own, m.at)).ToArray(), shapes[0], fit.Value, out _, out _, true);
            for (int i = 0; i < painted.Count; i++) swap[Line(meshes[i].own)] = Line(Keep(painted[i], box, meshes[i].own.name));
            notes.Add($"{painted.Count} pieces ({good:P0} on it)");
        }

        // The Blender shape as a mesh, smooth all over, laid where the old one was.
        private static Mesh Fresh(Shape shape, Matrix4x4 fit)
        {
            var made = new Dictionary<(int, Vector2Int), int>();
            var (points, uvs, from, order) = (new List<Vector3>(), new List<Vector2>(), new List<int>(), new List<int>());
            var smooth = new Vector3[shape.points.Count];
            var at = shape.points.Select(p => fit.MultiplyPoint3x4(p)).ToArray();
            bool mirrored = fit.determinant > 0f;
            foreach (var face in shape.faces)
            {
                var corners = mirrored ? face.Reverse().ToArray() : face;
                var index = new int[corners.Length];
                for (int i = 0; i < corners.Length; i++)
                {
                    var key = (corners[i].point, Vector2Int.RoundToInt(corners[i].uv * 20000f));
                    if (!made.TryGetValue(key, out index[i]))
                    {
                        made[key] = index[i] = points.Count;
                        points.Add(at[corners[i].point]);
                        uvs.Add(corners[i].uv);
                        from.Add(corners[i].point);
                    }
                }
                for (int i = 1; i + 1 < index.Length; i++)
                {
                    // (Unity counts clockwise, Blender the other way round.)
                    order.AddRange(new[] { index[0], index[i + 1], index[i] });
                    var n = Vector3.Cross(points[index[i + 1]] - points[index[0]], points[index[i]] - points[index[0]]);
                    foreach (int k in new[] { 0, i, i + 1 }) smooth[corners[k].point] += n;
                }
            }
            var mesh = new Mesh { vertices = points.ToArray(), uv = uvs.ToArray(), triangles = order.ToArray(), normals = from.Select(f => smooth[f].normalized).ToArray() };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A piece's mesh before the paint.
        private static Mesh Original(Mesh now, string prefab)
        {
            string path = AssetDatabase.GetAssetPath(now);
            if (!path.StartsWith(Meshes)) return now;
            foreach (string model in AssetDatabase.GetDependencies(prefab, false).Concat(AssetDatabase.FindAssets("t:Model", new[] { Bed + "Furniture_Drops", Wm.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath)))
                if (model.EndsWith(".fbx") && AssetDatabase.LoadAllAssetsAtPath(model).OfType<Mesh>().FirstOrDefault(m => m.name == now.name) is { } old) return old;
            return null;
        }

        // ---------------------------------------------------------------- shapes

        private class Shape
        {
            public string name;
            public readonly List<Vector3> points = new();
            public readonly List<(int point, Vector2 uv)[]> faces = new();
        }

        private static List<Shape> ReadShapes(string path)
        {
            var list = new List<Shape>();
            foreach (string line in File.ReadLines(path))
            {
                var w = line.Split(' ');
                if (w[0] == "mesh") list.Add(new Shape { name = line[5..] });
                else if (w[0] == "v") list[^1].points.Add(new Vector3(F(w[1]), F(w[2]), F(w[3])));
                else if (w[0] == "f") list[^1].faces.Add(Enumerable.Range(0, (w.Length - 1) / 3).Select(i => (int.Parse(w[1 + i * 3]), new Vector2(F(w[2 + i * 3]), F(w[3 + i * 3])))).ToArray());
            }
            return list;
        }

        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        // How the Blender shape lies in these points: turned by quarter turns (Blender counts the other way round, so always
        // one mirror), sized and moved. Null if fewer than 'least' of its points are there.
        // The same shape the other way round (a right shoe for a left one) is found too. 'loose': a new edge round it may make
        // it a bit bigger; it keeps its own size then.
        private static Matrix4x4? Fit(Vector3[] points, Shape shape, float least, out float best, bool loose = false)
        {
            best = 0f;
            Matrix4x4? found = null;
            var bounds = Box(points);
            float near = bounds.size.magnitude * (loose ? 0.012f : 0.0012f);
            var grid = new HashSet<Vector3Int>(points.SelectMany(p => Cells(p, near)));
            foreach (var turn in Turns())
            {
                var turned = shape.points.Select(p => turn.MultiplyVector(p)).ToArray();
                var b = Box(turned);
                float size = loose ? 1f : bounds.size.magnitude / b.size.magnitude;
                if ((b.size * size - bounds.size).magnitude > bounds.size.magnitude * (loose ? 0.08f : 0.02f)) continue;
                var matrix = Matrix4x4.Translate(bounds.center - b.center * size) * Matrix4x4.Scale(Vector3.one * size) * turn;
                float good = turned.Count(p => grid.Contains(Cell(bounds.center + (p - b.center) * size, near))) / (float)turned.Length;
                if (good <= best + 0.001f) continue;
                best = good;
                found = matrix;
            }
            return best >= least ? found : null;
        }

        private static Bounds Box(Vector3[] points)
        {
            var b = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) b.Encapsulate(p);
            return b;
        }

        private static Vector3Int Cell(Vector3 p, float size) => Vector3Int.FloorToInt(p / size);

        private static IEnumerable<Vector3Int> Cells(Vector3 p, float size)
        {
            var c = Cell(p, size);
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++) yield return c + new Vector3Int(x, y, z);
        }

        // The 24 mirrored quarter turns, the two that Unity's importer makes first; then the 24 plain ones.
        private static IEnumerable<Matrix4x4> Turns()
        {
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            var all = new List<Matrix4x4>();
            for (int a = 0; a < 3; a++)
                for (int b = 0; b < 3; b++)
                    for (int signs = 0; signs < 8 && a != b; signs++)
                    {
                        var m = Matrix4x4.identity;
                        m.SetColumn(0, axes[a] * ((signs & 1) == 0 ? 1 : -1));
                        m.SetColumn(1, axes[b] * ((signs & 2) == 0 ? 1 : -1));
                        m.SetColumn(2, axes[3 - a - b] * ((signs & 4) == 0 ? 1 : -1));
                        all.Add(m);
                    }
            bool Is(Matrix4x4 m, Vector3 x, Vector3 y, Vector3 z) => (Vector3)m.GetColumn(0) == x && (Vector3)m.GetColumn(1) == y && (Vector3)m.GetColumn(2) == z;
            return all.OrderBy(m => m.determinant > 0f ? 9 : Is(m, Vector3.left, Vector3.back, Vector3.up) ? 0 : Is(m, Vector3.left, Vector3.up, Vector3.forward) ? 1 : Is(m, Vector3.right, Vector3.forward, Vector3.up) ? 2 : 3);
        }

        // The meshes again as one part each, with the picture where the Blender shape has it. 'pieces': bits of the whole one:
        // their outsides take the picture of the face they lie on, their broken insides the colour of the nearest outside.
        private static List<Mesh> Lay((Mesh mesh, Matrix4x4 at)[] meshes, Shape shape, Matrix4x4 fit, out int strays, out bool same, bool pieces = false)
        {
            strays = 0;
            same = !pieces;
            var points = shape.points.Select(p => fit.MultiplyPoint3x4(p)).ToArray();
            float span = Box(points).size.magnitude, near = span * 0.0012f;
            var at = new Dictionary<Vector3Int, List<(int face, int corner)>>();
            var fans = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc)>();
            var normals = new Vector3[shape.faces.Count];
            for (int f = 0; f < shape.faces.Count; f++)
            {
                var face = shape.faces[f];
                for (int i = 0; i < face.Length; i++)
                    foreach (var cell in Cells(points[face[i].point], near))
                    {
                        if (!at.TryGetValue(cell, out var list)) at[cell] = list = new List<(int, int)>();
                        list.Add((f, i));
                        var (p, q) = (points[face[i].point], points[face[(i + 1) % face.Length].point]);
                        if (cell == Cell(p, near)) normals[f] += Vector3.Cross(p, q);
                    }
                // (A fit that mirrors: the faces run the other way round.)
                normals[f] = normals[f].normalized * (fit.determinant < 0f ? -1f : 1f);
                for (int i = 1; i + 1 < face.Length; i++)
                {
                    var (a, b, c) = (points[face[0].point], points[face[i].point], points[face[i + 1].point]);
                    if (Vector3.Cross(b - a, c - a).sqrMagnitude > 1e-20f) fans.Add((a, b, c, normals[f], face[0].uv, face[i].uv, face[i + 1].uv));
                }
            }

            var result = new List<Mesh>();
            foreach (var (mesh, place) in meshes)
            {
                var own = mesh.vertices;
                var here = own.Select(v => place.MultiplyPoint3x4(v)).ToArray();
                var triangles = mesh.triangles;
                var made = new Dictionary<(int, Vector2Int), int>();
                var from = new List<int>();
                var uvs = new List<Vector2>();
                var order = new int[triangles.Length];
                for (int t = 0; t < triangles.Length; t += 3)
                {
                    var (a, b, c) = (here[triangles[t]], here[triangles[t + 1]], here[triangles[t + 2]]);
                    var n = Vector3.Cross(b - a, c - a).normalized;
                    var uv = pieces ? null : Corners(at, normals, shape, near, n, a, b, c);
                    if (uv == null)
                    {
                        if (!pieces) strays++;
                        uv = Nearest(fans, span, n, a, b, c);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        var key = (triangles[t + k], Vector2Int.RoundToInt(uv[k] * 20000f));
                        if (!made.TryGetValue(key, out int index))
                        {
                            made[key] = index = from.Count;
                            from.Add(triangles[t + k]);
                            uvs.Add(uv[k]);
                        }
                        order[t + k] = index;
                    }
                }
                if (same)
                {
                    var before = mesh.uv;
                    same = before.Length == own.Length && !from.Where((v, i) => (before[v] - uvs[i]).sqrMagnitude > 1e-5f).Any();
                }
                result.Add(Copy(mesh, from, uvs, order));
            }
            return result;
        }

        // The face of the shape that has these three corners, and its picture there. Null: no such face.
        private static Vector2[] Corners(Dictionary<Vector3Int, List<(int face, int corner)>> at, Vector3[] normals, Shape shape, float near, Vector3 n, params Vector3[] corners)
        {
            var lists = corners.Select(p => at.TryGetValue(Cell(p, near), out var l) ? l : null).ToArray();
            if (lists.Any(l => l == null)) return null;
            int best = -1;
            float close = 0.3f;
            foreach (int face in lists[0].Select(x => x.face).Distinct())
            {
                if (!lists[1].Any(x => x.face == face) || !lists[2].Any(x => x.face == face)) continue;
                float d = Vector3.Dot(normals[face], n);
                if (d <= close) continue;
                close = d;
                best = face;
            }
            return best < 0 ? null : lists.Select(l => shape.faces[best][l.First(x => x.face == best).corner].uv).ToArray();
        }

        // The picture of the outside that a bit lies on, or, for a broken inside, one colour from the nearest outside.
        private static Vector2[] Nearest(List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc)> fans, float span, Vector3 n, params Vector3[] corners)
        {
            var middle = (corners[0] + corners[1] + corners[2]) / 3f;
            float best = float.MaxValue;
            int pick = -1;
            Vector3 share = default;
            for (int i = 0; i < fans.Count; i++)
            {
                var f = fans[i];
                var bary = Closest(middle, f.a, f.b, f.c);
                float far = (f.a * bary.x + f.b * bary.y + f.c * bary.z - middle).magnitude + (1f - Vector3.Dot(f.n, n)) * span * 0.004f;
                if (far >= best) continue;
                (best, pick, share) = (far, i, bary);
            }
            var o = fans[pick];
            Vector2 At(Vector3 w) => o.ua * w.x + o.ub * w.y + o.uc * w.z;
            if (best < span * 0.0025f)
                return corners.Select(p => At(Weights(p, o.a, o.b, o.c))).ToArray();
            return new[] { At(share), At(share), At(share) };
        }

        private static Vector3 Weights(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 u = b - a, v = c - a, w = p - a;
            float uu = Vector3.Dot(u, u), uv = Vector3.Dot(u, v), vv = Vector3.Dot(v, v), wu = Vector3.Dot(w, u), wv = Vector3.Dot(w, v), d = uv * uv - uu * vv;
            if (Mathf.Abs(d) < 1e-20f) return new Vector3(1f, 0f, 0f);
            float s = (uv * wv - vv * wu) / d, t = (uv * wu - uu * wv) / d;
            return new Vector3(1f - s - t, s, t);
        }

        // The shares of the corners in the triangle's nearest point.
        private static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var w = Weights(p, a, b, c);
            if (w.x >= 0f && w.y >= 0f && w.z >= 0f) return w;
            float Along(Vector3 s, Vector3 e) => Mathf.Clamp01(Vector3.Dot(p - s, e - s) / Mathf.Max(1e-20f, (e - s).sqrMagnitude));
            float ab = Along(a, b), bc = Along(b, c), ca = Along(c, a);
            float dab = (Vector3.Lerp(a, b, ab) - p).sqrMagnitude, dbc = (Vector3.Lerp(b, c, bc) - p).sqrMagnitude, dca = (Vector3.Lerp(c, a, ca) - p).sqrMagnitude;
            if (dab <= dbc && dab <= dca) return new Vector3(1f - ab, ab, 0f);
            return dbc <= dca ? new Vector3(0f, 1f - bc, bc) : new Vector3(ca, 0f, 1f - ca);
        }

        private static Mesh Copy(Mesh mesh, List<int> from, List<Vector2> uvs, int[] order)
        {
            T[] Take<T>(T[] all) => all.Length == mesh.vertexCount ? from.Select(i => all[i]).ToArray() : null;
            var copy = new Mesh { name = mesh.name, indexFormat = from.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            copy.vertices = Take(mesh.vertices);
            copy.normals = Take(mesh.normals);
            copy.uv = uvs.ToArray();
            if (mesh.tangents.Length > 0) copy.tangents = Take(mesh.tangents);
            if (mesh.colors32.Length > 0) copy.colors32 = Take(mesh.colors32);
            if (mesh.boneWeights.Length > 0)
            {
                copy.boneWeights = Take(mesh.boneWeights);
                copy.bindposes = mesh.bindposes;
            }
            copy.triangles = order;
            for (int s = 0; s < mesh.blendShapeCount; s++)
                for (int f = 0; f < mesh.GetBlendShapeFrameCount(s); f++)
                {
                    Vector3[] v = new Vector3[mesh.vertexCount], n = new Vector3[mesh.vertexCount], t = new Vector3[mesh.vertexCount];
                    mesh.GetBlendShapeFrameVertices(s, f, v, n, t);
                    copy.AddBlendShapeFrame(mesh.GetBlendShapeName(s), mesh.GetBlendShapeFrameWeight(s, f), Take(v), Take(n), Take(t));
                }
            copy.bounds = mesh.bounds;
            return copy;
        }

        // Into the weapon's mesh file; one that's there already is filled again, so what uses it stays.
        private static Mesh Keep(Mesh mesh, string path, string name)
        {
            mesh.name = name;
            var old = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(m => m.name == name);
            if (old != null)
            {
                EditorUtility.CopySerialized(mesh, old);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = old;
            }
            else if (AssetDatabase.LoadMainAssetAtPath(path) == null) AssetDatabase.CreateAsset(mesh, path);
            else AssetDatabase.AddObjectToAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material MaterialOf(string key)
        {
            string picture = Pictures + "W_" + key + ".png", path = Materials + key + ".mat";
            Put(Source + "W_" + key + ".png", picture);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(shader), path);
            mat.shader = shader;
            mat.SetTexture("_BaseMap", texture);
            mat.SetTexture("_MainTex", texture);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.12f);
            // A little light of its own, like the new pan: in the dark rooms the gold was brown.
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetTexture("_EmissionMap", texture);
            mat.SetColor("_EmissionColor", Color.white * Glow);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------------------------------------------------------------- prefabs, in the files themselves

        // Every mesh line of a renderer that has an old mesh, and that renderer's materials. The old lines are kept for Off.
        private static int Dress(string path, Dictionary<string, string> swap, string material, Dictionary<(string path, string id, string field), string> kept, StringBuilder report)
        {
            var parts = Split(path, out string raw);
            var now = new HashSet<string>(swap.Values);
            int done = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                if (!parts[i].StartsWith("--- !u!33 ") && !parts[i].StartsWith("--- !u!137 ")) continue;
                string mesh = MeshOf(parts[i]);
                if (mesh == null || !swap.ContainsKey(mesh) && !now.Contains(mesh)) continue;
                int skin = i;
                if (parts[i].StartsWith("--- !u!33 "))
                {
                    string owner = Regex.Match(parts[i], @"m_GameObject: \{fileID: (-?\d+)\}").Groups[1].Value;
                    skin = parts.FindIndex(p => p.StartsWith("--- !u!23 ") && p.Contains("m_GameObject: {fileID: " + owner + "}"));
                    if (skin < 0) continue;
                }
                if (swap.TryGetValue(mesh, out string fresh) && fresh != mesh)
                {
                    kept.TryAdd((path, Id(parts[i]), "m_Mesh"), mesh);
                    parts[i] = SetMesh(parts[i], fresh);
                }
                string wears = MaterialsOf(parts[skin]);
                if (wears != material)
                {
                    kept.TryAdd((path, Id(parts[skin]), "m_Materials"), wears);
                    parts[skin] = SetMaterials(parts[skin], material);
                }
                done++;
            }
            if (done == 0) report.AppendLine($"  LOOK AT: nothing to dress in {path}");
            Write(path, raw, parts, null);
            return done;
        }

        private static readonly Regex MeshLine = new(@"(\n  m_Mesh: )(\{[^}]*\})"), MaterialLines = new(@"(\n  m_Materials:\r?\n)((?:  - \{[^}]*\}\r?\n)+)");

        internal static string MeshOf(string part) => MeshLine.Match(part) is { Success: true } m ? Regex.Replace(m.Groups[2].Value, @"\s+", " ") : null;

        internal static string SetMesh(string part, string mesh) => MeshLine.Replace(part, m => m.Groups[1].Value + mesh, 1);

        internal static string MaterialsOf(string part) => string.Join(";", Regex.Matches(MaterialLines.Match(part).Groups[2].Value, @"\{[^}]*\}").Select(m => Regex.Replace(m.Value, @"\s+", " ")));

        internal static string SetMaterials(string part, string materials)
        {
            string end = part.Contains("\r\n") ? "\r\n" : "\n";
            return MaterialLines.Replace(part, m => m.Groups[1].Value + string.Concat(materials.Split(';').Select(x => "  - " + x + end)), 1);
        }

        internal static List<string> Split(string path, out string raw)
        {
            raw = File.ReadAllText(path);
            return Regex.Split(raw, @"(?m)^(?=--- !u!)").ToList();
        }

        internal static string Id(string part) => Regex.Match(part, @"^--- !u!\d+ &(-?\d+)").Groups[1].Value;

        internal static void Write(string path, string raw, List<string> parts, StringBuilder report)
        {
            string text = string.Concat(parts);
            if (text == raw) return;
            File.WriteAllText(path, text);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            report?.AppendLine("  " + path);
        }

        internal static string Line(UnityEngine.Object asset)
        {
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id)) throw new InvalidOperationException("no id for " + asset.name);
            string path = AssetDatabase.GetAssetPath(asset);
            return "{fileID: " + id + ", guid: " + guid + ", type: " + (path.EndsWith(".asset") || path.EndsWith(".mat") ? 2 : 3) + "}";
        }

        private static Dictionary<(string path, string id, string field), string> ReadOld() =>
            !File.Exists(OldLines) ? new() : File.ReadAllLines(OldLines).Select(l => l.Split('|')).Where(w => w.Length == 4).ToDictionary(w => (w[0], w[1], w[2]), w => w[3]);

        private static void WriteOld(Dictionary<(string path, string id, string field), string> kept) =>
            File.WriteAllText(OldLines, string.Concat(kept.Select(k => $"{k.Key.path}|{k.Key.id}|{k.Key.field}|{k.Value}\n")));

        // The pillow had a Christmas print from the theme: with the new paint both themes have the same one.
        private static void PillowRow(bool on)
        {
            var pack = ThemeMenu.Pack(ThemeState.Christmas, false);
            var row = pack == null ? null : pack.swaps.FirstOrDefault(r => r.note == "Prints: Hammer_Pillow");
            if (row == null) return;
            var paint = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Pillow.mat");
            var plain = AssetDatabase.LoadAssetAtPath<Material>(PillowOld);
            var print = AssetDatabase.LoadAssetAtPath<Material>("Assets/Themes/Christmas/Materials/Bedroom_Set_1_Mat_Xmas.mat") ?? row.themeObject;
            if (on && paint == null || !on && (plain == null || print == paint)) return;
            row.halloweenObject = on ? paint : plain;
            row.themeObject = on ? paint : print;
            EditorUtility.SetDirty(pack);
            if (on) return;
            var parts = Split(Pillow, out string raw);
            var mine = Line(ThemeMenu.Current == ThemeState.Christmas ? print : plain);
            for (int i = 0; i < parts.Count; i++)
                if (parts[i].StartsWith("--- !u!23 ") && (MaterialsOf(parts[i]) == Line(plain) || MaterialsOf(parts[i]) == Line(print))) parts[i] = SetMaterials(parts[i], mine);
            Write(Pillow, raw, parts, null);
        }

        // ---------------------------------------------------------------- inventory pictures

        private static void DrawIcons(Look look, StringBuilder report)
        {
            Directory.CreateDirectory(Source + "Old_Icons");
            foreach (var (item, yaw, roll) in look.icons)
            {
                string path = Icons + item + ".png", old = Source + "Old_Icons/" + item + ".png";
                var prefab = look.prefabs.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == item);
                if (prefab == null || !File.Exists(path)) { report.AppendLine($"  LOOK AT: no inventory picture {item}"); continue; }
                if (!File.Exists(old)) File.Copy(path, old);
                var picture = PrefabIconMaker.Render(AssetDatabase.LoadAssetAtPath<GameObject>(prefab), yaw, 1f, roll);
                if (picture == null) { report.AppendLine($"  LOOK AT: {item}'s inventory picture wasn't drawn"); continue; }
                File.WriteAllBytes(path, picture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(picture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        // A file in another's place: its .meta (so everything that uses it) stays.
        internal static void Put(string from, string to)
        {
            if (File.Exists(to) && File.ReadAllBytes(from).SequenceEqual(File.ReadAllBytes(to))) return;
            File.Copy(from, to, true);
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceUpdate);
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
