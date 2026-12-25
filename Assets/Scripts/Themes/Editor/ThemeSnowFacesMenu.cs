using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 22 Snowball Faces (user, 2026-12-09). Safe to run again, on either
    /// theme.
    /// 1. The snowballs' coal faces become drawn faces: "I want the face of them snow ball be 2D image, make them
    ///    punchable, make them so people get annoyed just by looking at it, make at least 6 of them and swap randomly".
    ///    The laughing snowball (Snowball_Evil: the breakable pumpkins), the friendly one (Snowball_Face: the whack heads,
    ///    Bug_Pumpkin, Pumpkin_00, the start pumpkin) and the bowling one lose their coal stones and carrot (copies of
    ///    their meshes without the palette's COAL and CARROT triangles, in Faceless_Snowballs.asset) and get a Snow_Face
    ///    child: a patch laid on the snowball's front (rays onto its skin, lifted Lift), one mesh per face, each on its own
    ///    cell of Snow_Faces.png (drawn by Exports/Xmas/tools/faces/faces.py), worn by Snow_Face_Mat (cut-out, no
    ///    shadows). Random Face picks one each time it shows. Their snow chunks lose the coal and carrot too.
    /// 2. The fat snowball (Fat_Pumpkin_Enemy, Runner_Giant): "only need face with only Eyes and eyebrows, remove the coal
    ///    tooth": its upper half loses the carrot, its lower half the coal teeth; the coal eyes and brows stay.
    /// 3. The Pumpkin Man (the Boxing Snowman and its level-pick heads): "Fix the face Hard uses, the tongue is broken and
    ///    not look at Player, at least the eye should look straight, create new faces is really important". Each of its
    ///    faces (Face_Fight ... Face_Dizzy, which Pumpkin Boxer turns on and off) gets a drawn one (Snow_Face_2D, the same
    ///    atlas, eyes straight ahead) laid on its snowball head; its ink face (made for the bigger pumpkin head, so it
    ///    floated off the snowball and its tongue was cut) is hidden.
    /// Rows (note "Snowball Faces"): the faceless meshes on the snowball rows' parts, the faces on, the man's ink off.
    /// Halloween is as before (the face parts off).
    /// </summary>
    public static class ThemeSnowFacesMenu
    {
        private const string Tag = "[Snowball Faces]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/22 Snowball Faces";
        public const string Note = "Snowball Faces";
        private const string ModelsDir = "Assets/Themes/Christmas/Models/";
        public const string AtlasPath = "Assets/Themes/Christmas/Textures/Faces/Snow_Faces.png";
        public const string MatPath = "Assets/Themes/Christmas/Materials/Snow_Face_Mat.mat";
        private const string MatFrom = "Assets/Materials/Bedroom_Set_1_Mat.mat";
        private const string FacelessPath = "Assets/Themes/Christmas/Models/Faces/Faceless_Snowballs.asset";
        private const string PatchesPath = "Assets/Themes/Christmas/Models/Faces/Snow_Face_Patches.asset";
        private const string ManPath = "Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab";
        private const string ManModelPath = "Body/Head/Jiggle/Model";
        private const string ManFacesPath = "Body/Head/Jiggle/Faces";
        public const string FaceName = "Snow_Face";
        public const string ManFaceName = "Snow_Face_2D";

        // The atlas: Grid x Grid cells, numbered from the top left (faces.py's order). Since 2026-12-17 the atlas is the
        // user's own GPT sheet ("naughtier, funnier, cuter"), cut by Exports/Xmas/tools/faces/cut_faces.py in the same order.
        private const int Grid = 4;
        // The snowballs' faces: cheeky, nyah, gremlin, kissy, laugh, side-eye, derp, flirty wink, sleepy, cat (14 and 15
        // came with the 12-17 sheet).
        private static readonly int[] SnowballCells = { 0, 1, 2, 3, 4, 5, 6, 7, 14, 15 };
        // The man's, in Pumpkin Boxer's Face order (Fight, Taunt, Hurt, Tired, Crazy, Scared, Dizzy). Taunt is nyah.
        private static readonly int[] ManCells = { 8, 1, 9, 10, 11, 12, 13 };

        // The palette's swatches (Exports/Xmas/tools/xmas_models.py SW): 32 columns.
        private const int Swatches = 32;
        private const int Coal = 2;
        private const int Carrot = 3;

        // The face's cell on the snowball. The Pumpkin Man's: its side x the head's half-width. The snowballs': where their
        // coal face was (its hats and sunglasses were made to fit it), the drawings' brows-to-chin (Feature Share of the
        // cell) over the coal's top-to-bottom, the side kept between Min and Max x the half-width.
        private const float FaceSize = 1.8f;
        private const float FeatureShare = 0.62f;
        private const float MinFace = 1.4f;
        private const float MaxFace = 1.8f;
        // How far the face sits off the snow (mesh units, about metres), and its grid.
        private const float Lift = 0.004f;
        private const int Steps = 16;

        private class Body
        {
            public string file, mesh;
            public int[] drop;
            public bool face;
            public float raise; // the face's middle above the body's, x the half-width (null: the nose decides)
            public Mesh source, faceless;
            public Mesh[] patches;
        }

        [MenuItem(MenuPath, false, 61)]
        private static void Menu() => Build();

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + ":\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var mat = FaceMaterial(report);
            if (mat == null) return Log(report.ToString());

            // 1. The faceless meshes.
            var bodies = new List<Body>
            {
                new() { file = "Snowball_Evil.fbx", mesh = "pumpkin_evil", drop = new[] { Coal, Carrot }, face = true },
                new() { file = "Snowball_Face.fbx", mesh = "pumpkin_0", drop = new[] { Coal, Carrot }, face = true },
                new() { file = "Snowball_Bowling.fbx", mesh = "pumpkin_bowling_enemy", drop = new[] { Coal, Carrot }, face = true },
                new() { file = "Snowball_Fat.fbx", mesh = "pumpkin_fat_upper", drop = new[] { Carrot } },
                new() { file = "Snowball_Fat.fbx", mesh = "pumpkin_fat_below", drop = new[] { Coal } },
            };
            foreach (var chunks in new[] { "Snow_Chunks_Evil.fbx", "Snow_Chunks_Face.fbx" })
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(ModelsDir + chunks).OfType<Mesh>().OrderBy(m => m.name))
                    bodies.Add(new Body { file = chunks, mesh = m.name, drop = new[] { Coal, Carrot } });
            foreach (var b in bodies)
                b.source = AssetDatabase.LoadAllAssetsAtPath(ModelsDir + b.file).OfType<Mesh>().FirstOrDefault(m => m.name == b.mesh);
            var missing = bodies.Where(b => b.source == null).Select(b => b.file + "/" + b.mesh).ToList();
            if (missing.Count > 0) return Log(report + "  missing meshes: " + string.Join(", ", missing));

            var faceless = new List<Mesh>();
            var stripped = new List<Body>(); // the bodies with a faceless copy, in Faceless's order
            foreach (var b in bodies)
            {
                int dropped = Dropped(b.source, b.drop);
                if (dropped == 0) continue; // nothing to take off (a plain chunk): its rows stay
                b.faceless = Strip(b.source, b.drop, b.source.name);
                faceless.Add(b.faceless);
                stripped.Add(b);
                report.AppendLine($"  {b.file}/{b.mesh}: {dropped} coal/carrot triangles off ({b.source.triangles.Length / 3} -> {b.faceless.triangles.Length / 3})");
            }
            var oldFaceless = AssetDatabase.LoadAllAssetsAtPath(FacelessPath).OfType<Mesh>().ToList();
            faceless = SaveMeshes(FacelessPath, faceless);
            // (Not by "faceless != null": on a re-run Save Meshes destroys the new copies once copied into the kept ones, and a
            // destroyed mesh reads as null.)
            for (int i = 0; i < stripped.Count; i++) stripped[i].faceless = faceless[i];

            // 2. The face patches (on the faceless skins).
            var patches = new List<Mesh>();
            foreach (var b in bodies.Where(b => b.face))
            {
                if (!Frame(b.source, b.faceless, out var centre, out var dir, out var up, out float half, out float side, report, b.mesh)) continue;
                b.patches = SnowballCells.Select(c => Patch(b.faceless, centre, dir, up, side, c, b.mesh + "_Face_" + c)).ToArray();
                patches.AddRange(b.patches);
                report.AppendLine($"  {b.mesh}: face along {dir.ToString("F2")}, middle at {centre.y:0.###}, cell {side:0.###} (x{side / half:0.##} the half-width {half:0.###}), " +
                                  $"{b.patches[0].vertexCount} points a face");
            }
            var man = AssetDatabase.LoadAllAssetsAtPath(ModelsDir + "Snowball_Plain.fbx").OfType<Mesh>().FirstOrDefault(m => m.name == "pumpkin_1");
            Mesh[] manFaces = null;
            if (man != null)
            {
                var c = man.bounds.center;
                float half = man.bounds.extents.x;
                var names = Enum.GetNames(typeof(Game.Bonus.PumpkinBoxer.Face));
                manFaces = names.Select((n, i) => Patch(man, c, Vector3.forward, Vector3.up, half * FaceSize, ManCells[i], "Man_Face_" + n)).ToArray();
                patches.AddRange(manFaces);
            }
            else report.AppendLine("  no Snowball_Plain/pumpkin_1: the Pumpkin Man's faces skipped");
            patches = SaveMeshes(PatchesPath, patches);
            int pi = 0;
            foreach (var b in bodies.Where(b => b.patches != null))
                for (int i = 0; i < b.patches.Length; i++) b.patches[i] = patches[pi++];
            if (manFaces != null)
                for (int i = 0; i < manFaces.Length; i++) manFaces[i] = patches[pi++];

            // 3. Rows: the faceless meshes (the old snowball meshes and this menu's own earlier copies).
            var map = new Dictionary<Mesh, Mesh>();
            foreach (var b in bodies.Where(b => b.faceless != null))
            {
                map[b.source] = b.faceless;
                foreach (var old in oldFaceless.Where(o => o != null && o.name == b.faceless.name && o != b.faceless)) map[old] = b.faceless;
            }
            int moved = Retheme(pack, map);
            report.AppendLine($"  {moved} rows now put on the faceless meshes.");

            // 4. The face parts.
            var faceBodies = bodies.Where(b => b.patches != null).ToDictionary(b => b.faceless, b => b);
            AddFaces(pack, faceBodies, mat, report);
            if (manFaces != null) ManFaces(pack, manFaces, mat, report);

            AssetDatabase.SaveAssets();
            report.AppendLine($"  theme now {ThemeMenu.Current}; the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        // ---------------------------------------------------------------- the material

        private static Material FaceMaterial(StringBuilder report)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            var from = AssetDatabase.LoadAssetAtPath<Material>(MatFrom);
            if (tex == null || from == null)
            {
                report.AppendLine($"  missing {AtlasPath} or {MatFrom}.");
                return null;
            }
            if (AssetImporter.GetAtPath(AtlasPath) is TextureImporter import)
            {
                var android = import.GetPlatformTextureSettings("Android");
                if (!import.alphaIsTransparency || !import.mipMapsPreserveCoverage || !Mathf.Approximately(import.alphaTestReferenceValue, 0.5f) ||
                    import.maxTextureSize != 2048 || !android.overridden || android.maxTextureSize != 1024)
                {
                    import.textureType = TextureImporterType.Default;
                    import.sRGBTexture = true;
                    import.alphaSource = TextureImporterAlphaSource.FromInput;
                    import.alphaIsTransparency = true;
                    import.mipmapEnabled = true;
                    import.mipMapsPreserveCoverage = true;
                    import.alphaTestReferenceValue = 0.5f;
                    import.maxTextureSize = 2048;
                    import.wrapMode = TextureWrapMode.Clamp;
                    android.overridden = true;
                    android.maxTextureSize = 1024; // 256 a face on the headset
                    import.SetPlatformTextureSettings(android);
                    import.SaveAndReimport();
                    tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
                }
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            bool made = mat == null;
            if (made) mat = new Material(from) { name = "Snow_Face_Mat" };
            mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", null);
            mat.DisableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", null);
            mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.15f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            // A little of its own light, like the snow (the palette's snow glows 6%): the whites read in the dark.
            mat.SetTexture("_EmissionMap", tex);
            mat.SetColor("_EmissionColor", new Color(0.08f, 0.08f, 0.08f));
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // (EmissiveIsBlack made Unity switch _EMISSION off again)
            mat.enableInstancing = true;
            if (made)
            {
                MakeFolders(MatPath);
                AssetDatabase.CreateAsset(mat, MatPath);
            }
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------------------------------------------------------------- meshes

        private static int SwatchOf(Vector2[] uv, int[] tris, int t) =>
            Mathf.Clamp(Mathf.FloorToInt((uv[tris[t]].x + uv[tris[t + 1]].x + uv[tris[t + 2]].x) / 3f * Swatches), 0, Swatches - 1);

        private static int Dropped(Mesh m, int[] drop)
        {
            var uv = m.uv;
            var tris = m.triangles;
            int n = 0;
            for (int t = 0; t < tris.Length; t += 3)
                if (Array.IndexOf(drop, SwatchOf(uv, tris, t)) >= 0) n++;
            return n;
        }

        /// <summary>A copy of the mesh without the triangles of these swatches (every vertex channel kept).</summary>
        private static Mesh Strip(Mesh src, int[] drop, string name)
        {
            var uv = src.uv;
            var keep = new List<int>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var tris = src.GetTriangles(s);
                for (int t = 0; t < tris.Length; t += 3)
                    if (Array.IndexOf(drop, SwatchOf(uv, tris, t)) < 0) keep.AddRange(new[] { tris[t], tris[t + 1], tris[t + 2] });
            }
            var map = Enumerable.Repeat(-1, src.vertexCount).ToArray();
            var used = new List<int>();
            for (int i = 0; i < keep.Count; i++)
            {
                if (map[keep[i]] < 0) { map[keep[i]] = used.Count; used.Add(keep[i]); }
                keep[i] = map[keep[i]];
            }
            var mesh = new Mesh { name = name, indexFormat = used.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            var v = src.vertices;
            mesh.SetVertices(used.Select(i => v[i]).ToList());
            if (src.HasVertexAttribute(VertexAttribute.Normal)) { var a = src.normals; mesh.SetNormals(used.Select(i => a[i]).ToList()); }
            if (src.HasVertexAttribute(VertexAttribute.Tangent)) { var a = src.tangents; mesh.SetTangents(used.Select(i => a[i]).ToList()); }
            if (src.HasVertexAttribute(VertexAttribute.Color)) { var a = src.colors; mesh.SetColors(used.Select(i => a[i]).ToList()); }
            for (int ch = 0; ch < 8; ch++)
            {
                var attr = VertexAttribute.TexCoord0 + ch;
                if (!src.HasVertexAttribute(attr)) continue;
                switch (src.GetVertexAttributeDimension(attr))
                {
                    case 2: { var a = new List<Vector2>(); src.GetUVs(ch, a); mesh.SetUVs(ch, used.Select(i => a[i]).ToList()); break; }
                    case 3: { var a = new List<Vector3>(); src.GetUVs(ch, a); mesh.SetUVs(ch, used.Select(i => a[i]).ToList()); break; }
                    default: { var a = new List<Vector4>(); src.GetUVs(ch, a); mesh.SetUVs(ch, used.Select(i => a[i]).ToList()); break; }
                }
            }
            mesh.SetTriangles(keep, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Where the snowball looks: from its snow's middle out through its nose (the carrot), level. The face's middle and
        /// size come from the coal face it replaces (its top to bottom); half-width = how far the snow reaches sideways.
        /// </summary>
        private static bool Frame(Mesh source, Mesh body, out Vector3 centre, out Vector3 dir, out Vector3 up, out float half,
            out float side, StringBuilder report, string label)
        {
            centre = dir = up = Vector3.zero;
            half = side = 0f;
            var uv = source.uv;
            var tris = source.triangles;
            var v = source.vertices;
            Vector3 snow = Vector3.zero, nose = Vector3.zero;
            int ns = 0, nn = 0;
            float top = float.MinValue, bottom = float.MaxValue;
            for (int t = 0; t < tris.Length; t += 3)
            {
                var mid = (v[tris[t]] + v[tris[t + 1]] + v[tris[t + 2]]) / 3f;
                int s = SwatchOf(uv, tris, t);
                if (s == Carrot) { nose += mid; nn++; }
                else if (s != Coal) { snow += mid; ns++; }
                if (s != Coal && s != Carrot) continue;
                for (int k = 0; k < 3; k++)
                {
                    top = Mathf.Max(top, v[tris[t + k]].y);
                    bottom = Mathf.Min(bottom, v[tris[t + k]].y);
                }
            }
            if (nn == 0 || ns == 0) { report.AppendLine($"  {label}: no nose to face by: skipped"); return false; }
            snow /= ns;
            nose /= nn;
            up = Vector3.up;
            dir = Vector3.ProjectOnPlane(nose - snow, up);
            if (dir.sqrMagnitude < 1e-8f) { report.AppendLine($"  {label}: its nose is on top: skipped"); return false; }
            dir.Normalize();
            var right = Vector3.Cross(dir, up);
            foreach (var p in body.vertices) half = Mathf.Max(half, Mathf.Abs(Vector3.Dot(p - snow, right)));
            if (half <= 0f) return false;
            // The drawings' brows-to-chin runs from about 0.22 to 0.84 of the cell (its middle at 0.53): on the coal's.
            side = Mathf.Clamp((top - bottom) / FeatureShare, half * MinFace, half * MaxFace);
            float middle = (top + bottom) * 0.5f + side * 0.03f;
            centre = snow + up * (middle - snow.y);
            return true;
        }

        /// <summary>
        /// The face's patch: a grid in front of the snowball (its picture's right on the viewer's right), each point dropped
        /// onto the skin along -Dir and lifted off it; its UVs on atlas cell Cell. Triangles off the skin's edge are left out.
        /// </summary>
        private static Mesh Patch(Mesh body, Vector3 centre, Vector3 dir, Vector3 up, float side, int cell, string name)
        {
            int n = Steps + 1;
            var right = Vector3.Cross(dir, up).normalized;
            up = Vector3.Cross(right, dir).normalized;
            var points = new Vector3[n * n];
            var normals = new Vector3[n * n];
            var hits = new bool[n * n];
            var grid = new Vector2[n * n];
            float reach = body.bounds.extents.magnitude * 3f + side;
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var probe = new GameObject("Face Probe");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(probe, preview);
                probe.AddComponent<MeshCollider>().sharedMesh = body;
                Physics.SyncTransforms();
                var physics = preview.GetPhysicsScene();
                var skinNormals = body.normals;
                var skinTris = body.triangles;
                for (int iy = 0; iy < n; iy++)
                {
                    for (int ix = 0; ix < n; ix++)
                    {
                        int i = iy * n + ix;
                        float gx = ix / (float)Steps, gy = iy / (float)Steps;
                        grid[i] = new Vector2(gx, gy);
                        var from = centre + right * ((gx - 0.5f) * side) + up * ((gy - 0.5f) * side) + dir * reach;
                        if (!physics.Raycast(from, -dir, out RaycastHit hit, reach * 2f)) continue;
                        int t = hit.triangleIndex * 3;
                        var bc = hit.barycentricCoordinate;
                        var normal = skinNormals.Length == body.vertexCount && t >= 0 && t + 2 < skinTris.Length
                            ? (skinNormals[skinTris[t]] * bc.x + skinNormals[skinTris[t + 1]] * bc.y + skinNormals[skinTris[t + 2]] * bc.z).normalized
                            : hit.normal;
                        points[i] = hit.point + normal * Lift + dir * (Lift * 0.5f);
                        normals[i] = normal;
                        hits[i] = true;
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            var triangles = new List<int>();
            for (int iy = 0; iy < Steps; iy++)
            {
                for (int ix = 0; ix < Steps; ix++)
                {
                    int a = iy * n + ix, r = a + 1, u = a + n, ur = u + 1;
                    if (!hits[a] || !hits[r] || !hits[u] || !hits[ur]) continue;
                    triangles.AddRange(new[] { a, u, r, r, u, ur });
                }
            }
            int col = cell % Grid, row = cell / Grid;
            var mesh = new Mesh { name = name };
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.uv = grid.Select(g => new Vector2((col + g.x) / Grid, (Grid - 1 - row + g.y) / Grid)).ToArray();
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Saves meshes into one asset file (the first is the file's main mesh), replacing what was in it. Returns the saved ones.</summary>
        internal static List<Mesh> SaveMeshes(string path, List<Mesh> meshes)
        {
            if (meshes.Count == 0) return meshes;
            MakeFolders(path);
            var old = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToList();
            if (old.Count == 0)
            {
                AssetDatabase.CreateAsset(meshes[0], path);
                for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], meshes[0]);
                AssetDatabase.SaveAssets();
                return meshes;
            }
            // Re-run: the same mesh objects keep their file ids (rows and prefabs keep pointing at them), new data copied in.
            // The file's main object was Meshes[0] when the file was made, but Unity names a main object after its file:
            // it is matched by place, and keeps the file's name.
            var saved = new List<Mesh>();
            var main = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
            string firstName = meshes[0].name; // (the copies are destroyed once copied in)
            for (int i = 0; i < meshes.Count; i++)
            {
                var m = meshes[i];
                var keep = i == 0 && main != null && main.name == fileName ? main : old.FirstOrDefault(o => o.name == m.name && o != main);
                if (keep == null)
                {
                    keep = m;
                    AssetDatabase.AddObjectToAsset(keep, main);
                }
                else
                {
                    keep.Clear();
                    EditorUtility.CopySerialized(m, keep);
                    keep.name = keep == main ? fileName : m.name;
                    Object.DestroyImmediate(m);
                }
                EditorUtility.SetDirty(keep);
                saved.Add(keep);
            }
            // A re-run before this fix added a second Meshes[0] next to the main one: nothing points at it.
            foreach (var o in old)
                if (o != main && !saved.Contains(o) && o.name == firstName)
                {
                    AssetDatabase.RemoveObjectFromAsset(o);
                    Object.DestroyImmediate(o, true);
                }
            AssetDatabase.SaveAssets();
            return saved;
        }

        // ---------------------------------------------------------------- rows and parts

        /// <summary>
        /// Points every row that puts one of Map's meshes on a part at its faceless copy. With the theme on, Halloween goes
        /// back on those parts first: putting the new mesh straight over the old one would record the old snowball as the
        /// part's Halloween look.
        /// </summary>
        private static int Retheme(ThemePack pack, Dictionary<Mesh, Mesh> map)
        {
            var rows = pack.swaps.Where(r => r.kind == ThemeValueKind.Object && r.themeObject is Mesh m && map.ContainsKey(m)).ToList();
            if (rows.Count == 0) return 0;
            bool on = ThemeMenu.Current == pack.themeName;
            if (on) ThemeMenu.Apply(pack, false, rows);
            foreach (var r in rows)
            {
                r.themeObject = map[(Mesh)r.themeObject];
                if (string.IsNullOrEmpty(r.note) || !r.note.Contains(Note)) r.note = (string.IsNullOrEmpty(r.note) ? "" : r.note + "; ") + Note + ": faceless";
            }
            EditorUtility.SetDirty(pack);
            if (on) ThemeMenu.Apply(pack, true, rows);
            return rows.Count;
        }

        /// <summary>
        /// A Snow_Face child on every part a row dresses in a faceless snowball (prefabs in order, so one made from another
        /// finds the face its source already has and only follows it), off on Halloween, on at Christmas.
        /// </summary>
        private static void AddFaces(ThemePack pack, Dictionary<Mesh, Body> bodies, Material mat, StringBuilder report)
        {
            var rows = pack.swaps.Where(r => r.asset is GameObject && r.component == "MeshFilter" && r.property == "m_Mesh" &&
                                             r.themeObject is Mesh m && bodies.ContainsKey(m)).ToList();
            var prefabs = rows.GroupBy(r => AssetDatabase.GetAssetPath(r.asset))
                .OrderBy(g => AssetDatabase.GetDependencies(g.Key, true).Count(d => d != g.Key && d.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)))
                .ToList();
            int made = 0, kept = 0, followed = 0;
            foreach (var g in prefabs)
            {
                string path = g.Key;
                var specs = new List<ThemeSwap>();
                bool dirty = false;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var row in g)
                    {
                        var part = ThemeMenu.FindPart(root.transform, row.path);
                        if (part == null) { report.AppendLine($"  {path}: no part {row.path}"); continue; }
                        var body = bodies[(Mesh)row.themeObject];
                        var face = part.Find(FaceName);
                        bool inherited = face != null && PrefabUtility.IsPartOfPrefabInstance(face.gameObject) &&
                                         !PrefabUtility.IsAddedGameObjectOverride(face.gameObject);
                        if (face == null)
                        {
                            var go = new GameObject(FaceName) { layer = part.gameObject.layer };
                            go.transform.SetParent(part, false);
                            go.SetActive(false); // Halloween's value (the row records it)
                            face = go.transform;
                            dirty = true;
                            made++;
                        }
                        else if (inherited) followed++;
                        else kept++;
                        dirty |= Dress(face.gameObject, body.patches, mat, true);
                        if (!inherited)
                            specs.Add(new ThemeSwap
                            {
                                path = string.IsNullOrEmpty(row.path) ? FaceName : row.path + "/" + FaceName,
                                component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 1f,
                                note = Note + ": face on",
                            });
                    }
                    if (dirty) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                if (specs.Count > 0) ThemeMenu.SetRows(pack, path, specs);
            }
            report.AppendLine($"  faces: {made} made, {kept} already there, {followed} follow their source prefab, in {prefabs.Count} prefabs.");
        }

        /// <summary>The Pumpkin Man: a drawn face on each Face_*, its ink one hidden at Christmas.</summary>
        private static void ManFaces(ThemePack pack, Mesh[] faces, Material mat, StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ManPath) == null) { report.AppendLine("  no " + ManPath); return; }
            var specs = new List<ThemeSwap>();
            var names = Enum.GetNames(typeof(Game.Bonus.PumpkinBoxer.Face));
            bool dirty = false;
            var root = PrefabUtility.LoadPrefabContents(ManPath);
            try
            {
                var holder = root.transform.Find(ManFacesPath);
                var model = root.transform.Find(ManModelPath);
                if (holder == null || model == null) { report.AppendLine($"  {ManPath}: no {ManFacesPath} or {ManModelPath}"); return; }
                for (int i = 0; i < names.Length; i++)
                {
                    var kind = holder.Find("Face_" + names[i]);
                    if (kind == null) { report.AppendLine($"  {ManPath}: no Face_{names[i]}"); continue; }
                    var face = kind.Find(ManFaceName);
                    if (face == null)
                    {
                        var go = new GameObject(ManFaceName) { layer = kind.gameObject.layer };
                        go.transform.SetParent(kind, false);
                        go.SetActive(false);
                        face = go.transform;
                        dirty = true;
                    }
                    // In the head model's own space (the faces' holder and the model share their place).
                    face.position = model.position;
                    face.rotation = model.rotation;
                    var ls = model.lossyScale;
                    var ps = kind.lossyScale;
                    face.localScale = new Vector3(ls.x / ps.x, ls.y / ps.y, ls.z / ps.z);
                    dirty |= Dress(face.gameObject, new[] { faces[i] }, mat, false);
                    string at = ManFacesPath + "/Face_" + names[i];
                    specs.Add(new ThemeSwap { path = at + "/" + ManFaceName, component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note + ": man's drawn face on" });
                    if (kind.GetComponent<MeshRenderer>() != null)
                        specs.Add(new ThemeSwap { path = at, component = "MeshRenderer", property = "m_Enabled", kind = ThemeValueKind.Active, themeFloat = 0f, note = Note + ": man's ink face off" });
                }
                if (dirty) PrefabUtility.SaveAsPrefabAsset(root, ManPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            ThemeMenu.SetRows(pack, ManPath, specs);
            report.AppendLine($"  {ManPath}: {names.Length} drawn faces ({specs.Count} rows).");
        }

        /// <summary>Gives a face part its mesh, material and (Random: the snowballs) its pick. True if anything changed.</summary>
        private static bool Dress(GameObject go, Mesh[] faces, Material mat, bool random)
        {
            bool changed = false;
            if (!go.TryGetComponent(out MeshFilter filter)) { filter = go.AddComponent<MeshFilter>(); changed = true; }
            if (Array.IndexOf(faces, filter.sharedMesh) < 0) { filter.sharedMesh = faces[0]; changed = true; }
            if (!go.TryGetComponent(out MeshRenderer r)) { r = go.AddComponent<MeshRenderer>(); changed = true; }
            if (r.sharedMaterial != mat || r.sharedMaterials.Length != 1) { r.sharedMaterials = new[] { mat }; changed = true; }
            if (r.shadowCastingMode != ShadowCastingMode.Off) { r.shadowCastingMode = ShadowCastingMode.Off; changed = true; }
            if (r.receiveShadows) { r.receiveShadows = false; changed = true; }
            if (r.reflectionProbeUsage != ReflectionProbeUsage.Off) { r.reflectionProbeUsage = ReflectionProbeUsage.Off; changed = true; }
            go.TryGetComponent(out RandomFace pick);
            if (random)
            {
                if (pick == null) { pick = go.AddComponent<RandomFace>(); changed = true; }
                if (pick.faces == null || !pick.faces.SequenceEqual(faces)) { pick.faces = faces.ToArray(); changed = true; }
            }
            else if (pick != null) { Object.DestroyImmediate(pick, true); changed = true; }
            return changed;
        }

        private static void MakeFolders(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(dir) || AssetDatabase.IsValidFolder(dir)) return;
            MakeFolders(dir);
            AssetDatabase.CreateFolder(Path.GetDirectoryName(dir)?.Replace('\\', '/'), Path.GetFileName(dir));
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
