using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Game.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Rooms > Set Up Random Puzzle Pictures (user, 2026-12-03: "make them be random when in the
    /// game"): the broken jigsaw pictures pick their picture at random each time they appear (Random Puzzle Picture).
    /// - The pictures: every .png / .jpg in Exports/Puzzle_Pictures/Big (for the big frame, Picture_Hang_8: 2.75 x 1.55 m,
    ///   16:9) and Exports/Puzzle_Pictures/Small (the small frames, square). Each gets a copy in
    ///   Assets/M_Textures/Puzzle_Pictures (the source files stay as they are) with a 2-pixel wood-brown edge: the
    ///   small frames' pieces have their wooden sides and back on the painting's material, and those show that edge.
    ///   A frame whose painting lies sideways on its texture (Picture_Hang_8) needs a turned copy too (..._Turned).
    ///   They go in Assets/Data/Rooms/Puzzle Pictures.asset.
    /// - Every Picture_Hang_N_Broken prefab but the lair portrait (Picture_Hang_4_Broken, the story's) gets Random
    ///   Puzzle Picture, filled in: where its painting lies on its texture (from its whole painting, ..._Complete), its
    ///   size (a painting 1.2 m wide or more is Big), and the painting slots of the whole painting and the pieces.
    ///   Keep Own Painting is set the first time only: on for the cartoon smashed pumpkins (1-3), off for the others
    ///   (their paintings are realistic, not the game's look); with no picture in its list a frame keeps its own.
    /// Re-runnable: run it again after putting new pictures in the folders. Prefabs and assets only, no scene change.
    /// </summary>
    public static class PuzzlePicturesMenu
    {
        private const string Tag = "[Puzzle Pictures]";
        private const string SourceFolder = "Exports/Puzzle_Pictures";
        private const string BuiltFolder = "Assets/M_Textures/Puzzle_Pictures";
        private const string PoolPath = "Assets/Data/Rooms/Puzzle Pictures.asset";
        private const string DecoFolder = "Assets/Prefabs/Items/Deco";
        private const float BigWidth = 1.2f;
        private const int Edge = 2;
        private static readonly Color32 EdgeColor = new(78, 50, 30, 255);
        private static readonly string[] Skip = { "Picture_Hang_4_Broken" };
        private static readonly string[] OwnFits = { "Picture_Hang_1_Broken", "Picture_Hang_2_Broken", "Picture_Hang_3_Broken" };
        private static readonly Regex Broken = new(@"^Picture_Hang_\d+_Broken$");
        private static readonly Regex PieceName = new(@"_Puzzle_\d+$");

        private struct Frame
        {
            public string Path;
            public string Name;
            public PuzzlePicturePool.Size Size;
            public bool Turned;
        }

        [MenuItem("Tools/429 Game/Rooms/Set Up Random Puzzle Pictures")]
        public static void SetUp()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError(Tag + " Stop play mode first; nothing changed.");
                return;
            }
            var log = new List<string>();

            // The frames first: whether a turned copy of the pictures is needed for each size.
            var frames = new List<Frame>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DecoFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                if (!Broken.IsMatch(name) || System.Array.IndexOf(Skip, name) >= 0) continue;
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!Measure(asset, out _, out _, out float width, out _, out bool sideways, out string why))
                {
                    log.Add($"{name}: skipped ({why})");
                    continue;
                }
                frames.Add(new Frame
                {
                    Path = path,
                    Name = name,
                    Size = width >= BigWidth ? PuzzlePicturePool.Size.Big : PuzzlePicturePool.Size.Small,
                    Turned = sideways,
                });
            }
            frames.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

            // The pictures.
            Directory.CreateDirectory(BuiltFolder);
            var made = new HashSet<string>();
            var small = Pictures("Small", frames.Exists(f => f.Size == PuzzlePicturePool.Size.Small && f.Turned), 1024, made, log);
            var big = Pictures("Big", frames.Exists(f => f.Size == PuzzlePicturePool.Size.Big && f.Turned), 2048, made, log);
            foreach (var old in Directory.GetFiles(BuiltFolder, "*.png"))
            {
                string p = old.Replace('\\', '/');
                if (made.Contains(p)) continue;
                AssetDatabase.DeleteAsset(p);
                log.Add("removed " + p);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(PoolPath));
            var pool = AssetDatabase.LoadAssetAtPath<PuzzlePicturePool>(PoolPath);
            if (pool == null)
            {
                pool = ScriptableObject.CreateInstance<PuzzlePicturePool>();
                AssetDatabase.CreateAsset(pool, PoolPath);
                log.Add("made " + PoolPath);
            }
            pool.Set(small, big);
            EditorUtility.SetDirty(pool);
            AssetDatabase.SaveAssets();

            // The frames.
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            foreach (var f in frames)
            {
                if (stage != null && stage.assetPath == f.Path)
                {
                    log.Add($"{f.Name}: open in Prefab Mode, left (close it and run this again)");
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(f.Path);
                try
                {
                    Measure(root, out var across, out var up, out float width, out float height, out bool sideways, out _);
                    var renderers = new List<Renderer>();
                    var slots = new List<int>();
                    var canvas = CompleteOf(root).sharedMaterials[0];
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                        if (!r.name.EndsWith("_Complete") && !PieceName.IsMatch(r.name)) continue;
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] != canvas) continue;
                            renderers.Add(r);
                            slots.Add(i);
                            break;
                        }
                    }
                    var picture = root.GetComponent<RandomPuzzlePicture>();
                    bool fresh = picture == null;
                    if (fresh) picture = root.AddComponent<RandomPuzzlePicture>();
                    bool keepOwn = fresh ? System.Array.IndexOf(OwnFits, f.Name) >= 0 : picture.KeepOwnPainting;
                    picture.Fill(pool, f.Size, keepOwn, renderers.ToArray(), slots.ToArray(), across, up,
                        width / Mathf.Max(height, 0.001f), sideways);
                    PrefabUtility.SaveAsPrefabAsset(root, f.Path);
                    int count = (f.Size == PuzzlePicturePool.Size.Big ? big : small).Count;
                    log.Add($"{f.Name}: {f.Size} {width:F2} x {height:F2} m{(sideways ? " (sideways)" : "")}, {renderers.Count} " +
                            $"painting slots, keep own {keepOwn}, {count} picture(s) to pick from");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log($"{Tag} {small.Count} small, {big.Count} big picture(s). " + string.Join("; ", log) + ". No scene change.");
        }

        [MenuItem("Tools/429 Game/Rooms/Set Up Random Puzzle Pictures", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static Renderer CompleteOf(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (r.name.EndsWith("_Complete") && r.sharedMaterials.Length > 0 && r.sharedMaterials[0] != null) return r;
            return null;
        }

        // Where the painting lies on its texture, from the whole painting's first material: across and up the picture
        // (0..1, seen from the front, up = the prefab's up) as x u + y v + z, its size on the wall, and whether u runs
        // up the picture (sideways).
        private static bool Measure(GameObject root, out Vector3 across, out Vector3 up, out float width, out float height,
            out bool sideways, out string why)
        {
            across = up = Vector3.zero;
            width = height = 0f;
            sideways = false;
            why = null;
            var complete = CompleteOf(root);
            var filter = complete != null ? complete.GetComponent<MeshFilter>() : null;
            var mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null)
            {
                why = "no whole painting (..._Complete) with a mesh";
                return false;
            }
            var toRoot = root.transform.worldToLocalMatrix * complete.transform.localToWorldMatrix;
            var verts = mesh.vertices;
            var uvs = mesh.uv;
            var normals = mesh.normals;
            var used = new HashSet<int>(mesh.GetTriangles(0));
            if (uvs.Length != verts.Length || normals.Length != verts.Length || used.Count < 3)
            {
                why = "its mesh has no UVs or normals";
                return false;
            }
            var facing = Vector3.zero;
            foreach (int i in used) facing += toRoot.MultiplyVector(normals[i]);
            facing.y = 0f;
            if (facing.sqrMagnitude < 1e-6f)
            {
                why = "its painting doesn't face sideways";
                return false;
            }
            var right = Vector3.Cross(Vector3.up, -facing.normalized).normalized;

            // u = A x + B y + C, v = D x + E y + F by least squares (x across, y up, in metres).
            double sxx = 0, sxy = 0, sx = 0, syy = 0, sy = 0, n = 0, sux = 0, suy = 0, su = 0, svx = 0, svy = 0, sv = 0;
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (int i in used)
            {
                var p = toRoot.MultiplyPoint3x4(verts[i]);
                double x = Vector3.Dot(p, right), y = p.y, u = uvs[i].x, v = uvs[i].y;
                sxx += x * x; sxy += x * y; sx += x; syy += y * y; sy += y; n++;
                sux += u * x; suy += u * y; su += u; svx += v * x; svy += v * y; sv += v;
                x0 = Mathf.Min(x0, (float)x); x1 = Mathf.Max(x1, (float)x);
                y0 = Mathf.Min(y0, (float)y); y1 = Mathf.Max(y1, (float)y);
            }
            var fu = Solve(sxx, sxy, sx, syy, sy, n, sux, suy, su);
            var fv = Solve(sxx, sxy, sx, syy, sy, n, svx, svy, sv);
            double a = fu[0], b = fu[1], c = fu[2], d = fv[0], e = fv[1], f = fv[2];
            double det = a * e - b * d;
            width = x1 - x0;
            height = y1 - y0;
            if (System.Math.Abs(det) < 1e-9 || width < 0.01f || height < 0.01f)
            {
                why = "its painting's UVs don't spread over it";
                return false;
            }
            // x = (e (u - c) - b (v - f)) / det, y = (-d (u - c) + a (v - f)) / det; across = (x - x0) / width.
            across = new Vector3((float)(e / det / width), (float)(-b / det / width), (float)(((-e * c + b * f) / det - x0) / width));
            up = new Vector3((float)(-d / det / height), (float)(a / det / height), (float)(((d * c - a * f) / det - y0) / height));
            sideways = System.Math.Abs(b) > System.Math.Abs(a);
            return true;
        }

        private static double[] Solve(double xx, double xy, double x, double yy, double y, double n, double bx, double by, double b1)
        {
            double det = xx * (yy * n - y * y) - xy * (xy * n - y * x) + x * (xy * y - yy * x);
            if (System.Math.Abs(det) < 1e-12) return new double[] { 0, 0, 0 };
            double dA = bx * (yy * n - y * y) - xy * (by * n - y * b1) + x * (by * y - yy * b1);
            double dB = xx * (by * n - y * b1) - bx * (xy * n - y * x) + x * (xy * b1 - by * x);
            double dC = xx * (yy * b1 - by * y) - xy * (xy * b1 - by * x) + bx * (xy * y - yy * x);
            return new[] { dA / det, dB / det, dC / det };
        }

        // The built copies of one folder's pictures (with the wood edge; turned too when asked).
        private static List<PuzzlePicturePool.Picture> Pictures(string folder, bool turnedToo, int maxSize, HashSet<string> made,
            List<string> log)
        {
            var list = new List<PuzzlePicturePool.Picture>();
            string from = SourceFolder + "/" + folder;
            if (!Directory.Exists(from))
            {
                Directory.CreateDirectory(from);
                return list;
            }
            var files = new List<string>();
            foreach (var file in Directory.GetFiles(from))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".png" || ext == ".jpg" || ext == ".jpeg") files.Add(file.Replace('\\', '/'));
                else if (ext == ".webp") log.Add($"{file}: .webp can't be read, save it as .png");
            }
            files.Sort(string.CompareOrdinal);
            foreach (var file in files)
            {
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!source.LoadImage(File.ReadAllBytes(file)))
                {
                    log.Add(file + ": not a picture");
                    Object.DestroyImmediate(source);
                    continue;
                }
                string name = "Puzzle_" + folder + "_" + Path.GetFileNameWithoutExtension(file).Replace(' ', '_');
                int w = source.width, h = source.height;
                var px = source.GetPixels32();
                Object.DestroyImmediate(source);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (x < Edge || y < Edge || x >= w - Edge || y >= h - Edge) px[y * w + x] = EdgeColor;
                var entry = new PuzzlePicturePool.Picture { picture = Save(name, px, w, h, maxSize, made) };
                if (turnedToo)
                {
                    // Turned = x and y swapped: its column y, row x is the picture's column x, row y.
                    var t = new Color32[w * h];
                    for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        t[x * h + y] = px[y * w + x];
                    entry.turned = Save(name + "_Turned", t, h, w, maxSize, made);
                }
                list.Add(entry);
                log.Add($"{Path.GetFileName(file)} {w} x {h} -> {name}{(turnedToo ? " (+ turned)" : "")}");
            }
            return list;
        }

        private static Texture2D Save(string name, Color32[] px, int w, int h, int maxSize, HashSet<string> made)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.SetPixels32(px);
            texture.Apply();
            string path = BuiltFolder + "/" + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = maxSize;
                importer.anisoLevel = 2;
                importer.SaveAndReimport();
            }
            made.Add(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
