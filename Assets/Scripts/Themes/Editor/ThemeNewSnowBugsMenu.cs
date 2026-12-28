using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Enemies;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 30 New Snow Bugs (user, 2026-12-25: the re-skinned Christmas spider,
    /// cockroach and bee, one look each, with drawn faces that swap). Safe to run again, on either theme; run it again
    /// after a new export. "30 New Snow Bugs Off" takes it all back out (the bugs wear their old Christmas look again).
    ///
    /// Models/Bugs/&lt;Bug&gt;_Snow.fbx and Textures/Bugs/&lt;Bug&gt;_Snow_Body/_Faces.png come from the user's own Blender file
    /// (Tools/Art/Reskin/429_Reskin.blend, saved; Scripts/to_unity/export_snow_bugs.py). Each mesh is fitted onto the
    /// bone list the game's prefabs already have (same skeleton, clips and brains: nothing about how a bug acts
    /// changes) and saved as Models/Bugs/&lt;Bug&gt;_Snow.asset: slot 0 the body, slot 1 the face patch (BugFace swaps it).
    /// All 3 model versions of a bug wear the same new mesh, so whichever SpiderBrain picks is the new one.
    /// The rows (note "New Snow Bugs") go on the normal, small, tree and fat bugs. Small and fat ones keep their green:
    /// &lt;Bug&gt;_Snow_Body_Green.png (green_bodies.py: only the snow turns green).
    ///
    /// 31 New Snow Mini Bosses (user, 2026-12-25: "Red mini bosses") does the same for the red ones: the three
    /// *_Boss_PumpkinButt and the two giants wear &lt;Bug&gt;_Snow_Boss (red shell under snow, a gold crown as on the card,
    /// longer fangs) with the small bug's faces. Its rows (note "New Snow Mini Bosses") take over menu 16's red ones, and
    /// "Off" gives those back. The spider keeps its Santa hat, fitted to the new head (_Boss_Hat.asset).
    /// The green ones (user, 2026-12-25: "Green mini bosses": the three *_Boss) wear &lt;Bug&gt;_Snow_Boss_Green: the same in
    /// green, with a skull mask round the drawn eyes instead of the crown. The mask is part of the model, so the old
    /// Skull_Mask_Boss of the cockroach and the bee is hidden on Christmas; the bee keeps its Santa hat, fitted too.
    /// </summary>
    public static class ThemeNewSnowBugsMenu
    {
        private const string Tag = "[New Snow Bugs]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/30 New Snow Bugs";
        public const string Note = "New Snow Bugs";
        private const string Models = ChristmasThemeSetup.ModelsFolder + "/Bugs";
        private const string Textures = "Assets/Themes/Christmas/Textures/Bugs";
        private const string NoGlow = Textures + "/Bug_No_Glow.png";
        private const string Prefabs = "Assets/Prefabs/Enemies/Enemies_Smarter/";
        private static readonly string[] Bugs = { "Spider", "Cockroach", "Bee" };
        private const int TextureSize = 512;

        private const string BossPath = "Tools/429 Game/Theme/Christmas Setup/31 New Snow Mini Bosses";
        public const string BossNote = "New Snow Mini Bosses";
        private static readonly string[] RedOnes = { "Boss_PumpkinButt", "Giant" };
        private static readonly string[] GreenOnes = { "Boss" };
        private const string RedLook = "_Snow_Boss", GreenLook = "_Snow_Boss_Green";

        [MenuItem(MenuPath, false, 72)]
        private static void Menu() => Build();

        [MenuItem(MenuPath + " Off", false, 73)]
        private static void OffMenu() => Off();

        [MenuItem(BossPath, false, 74)]
        private static void BossMenu() => BuildBosses();

        [MenuItem(BossPath + " Off", false, 75)]
        private static void BossOffMenu() => BossesOff();

        /// <summary>The mini bosses, red and green: their meshes, materials and rows. Returns the report.</summary>
        public static string BuildBosses()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + " mini bosses:\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            int rows = 0;
            // The red ones first: they're variants of the green ones, and their Halloween values are read before those change.
            foreach (var (look, sizes) in new[] { (RedLook, RedOnes), (GreenLook, GreenOnes) })
                foreach (var bug in Bugs)
                {
                    try { rows += BuildBoss(pack, bug, look, sizes, report); }
                    catch (Exception e) { report.AppendLine($"  {bug}{look}: STOPPED, {e.Message}"); }
                }
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {rows} rows, note '{BossNote}' (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        /// <summary>The mini bosses wear their old looks again (the red ones menu 16's, the green spider's model 3 menu 17's).</summary>
        public static string BossesOff()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            // The hats' rows were there before (the snowball menu's): they get their old mesh back.
            var old = AssetDatabase.LoadAllAssetsAtPath(OldHat).OfType<Mesh>().First();
            foreach (var bug in Bugs)
                foreach (var size in RedOnes.Concat(GreenOnes))
                {
                    string path = $"{Prefabs}{bug}_{size}.prefab";
                    var hat = HatRow(pack, AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    if (hat == null || hat.note == null || !hat.note.StartsWith(BossNote)) continue;
                    ThemeMenu.SetRows(pack, path, new[] { Row(hat.path, hat.component, hat.property, ThemeValueKind.Object, old, 0f, "Snowballs") });
                }
            int rows = ThemeMenu.RemoveRows(pack, pack.swaps.Where(r => r.note != null && r.note.StartsWith(BossNote)).ToList());
            AssetDatabase.SaveAssets();
            string red = ThemeMiniBossMenu.Build(), third = ThemeSpiderModel3Menu.Build();
            return Log($"{Tag} mini bosses off: {rows} rows taken out.\n{red}\n{third}");
        }

        private static int BuildBoss(ThemePack pack, string bug, string look, string[] sizes, StringBuilder report)
        {
            var made = Model(bug + look);
            var paint = BodyMaterial($"{bug}{look}_Mat", SetUpTexture($"{Textures}/{bug}{look}_Body.png", false));
            var face = FaceMaterial($"{bug}_Snow_Faces_Mat", SetUpTexture($"{Textures}/{bug}_Snow_Faces.png", true));
            Mesh mesh = null;
            int rows = 0;
            foreach (var size in sizes)
            {
                string path = $"{Prefabs}{bug}_{size}.prefab";
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) continue; // no giant bee
                var specs = new List<ThemeSwap>();
                foreach (var skin in asset.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!IsBody(skin)) continue;
                    string part = ThemeMenu.PathOf(skin.transform, asset.transform);
                    if (mesh == null) mesh = Fit(made, skin, $"{Models}/{bug}{look}.asset", report);
                    specs.Add(Row(part, "SkinnedMeshRenderer", "m_Mesh", ThemeValueKind.Object, mesh, 0f, BossNote));
                    specs.Add(Row(part, "Renderer", "m_Materials.Array.size", ThemeValueKind.Float, null, 2f, BossNote));
                    specs.Add(Row(part, "Renderer", "m_Materials.Array.data[0]", ThemeValueKind.Object, paint, 0f, BossNote));
                    specs.Add(Row(part, "Renderer", "m_Materials.Array.data[1]", ThemeValueKind.Object, face, 0f, BossNote));
                }
                if (look == GreenLook) HideOldMask(pack, asset, specs);
                Hat(pack, bug, asset, mesh, specs);
                ThemeMenu.SetRows(pack, path, specs);
                rows += specs.Count;
                report.AppendLine($"  {asset.name}: {specs.Count} rows, {paint.name}");
            }
            return rows;
        }

        // The new model has its own skull mask, fitted round the drawn eyes.
        private static void HideOldMask(ThemePack pack, GameObject asset, List<ThemeSwap> specs)
        {
            foreach (var t in asset.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Skull_Mask")) continue;
                string part = ThemeMenu.PathOf(t, asset.transform);
                bool hasRow = pack.swaps.Any(r => r.asset == asset && r.path == part && r.property == "m_IsActive");
                if (!hasRow && !t.gameObject.activeSelf) continue; // off already
                specs.Add(new ThemeSwap { path = part, component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 0f, note = BossNote + ": hide" });
            }
        }

        // The red spider and the green bee keep their Santa hats (user, 2026-12-09), the same model, turned and sized for the new
        // round head: the brim sits level round the top of the head, clear of the eyes, the mask and the feelers. A copy of the
        // mesh carries that, not the part's transform: a rotation can't be a theme row (Unity evens it out after every number).
        private const string HatPart = "pumpkin_crown";
        private const string OldHat = ChristmasThemeSetup.ModelsFolder + "/Santa_Hat.fbx";
        private const float LeanBack = 6f, LeanAside = 10f;
        private static readonly Dictionary<string, (Vector3 centre, float radius, float brim)> Heads = new() // of the models, metres
        {
            { "Spider", (new(0f, .218f, .074f), .106f, .072f) },
            { "Bee", (new(0f, .268f, .147f), .112f, .066f) },
        };

        private static void Hat(ThemePack pack, string bug, GameObject asset, Mesh mesh, List<ThemeSwap> specs)
        {
            var row = HatRow(pack, asset);
            var old = AssetDatabase.LoadAllAssetsAtPath(OldHat).OfType<Mesh>().FirstOrDefault();
            if (row == null || old == null || !Heads.TryGetValue(bug, out var head)) return; // only two have one
            var hat = ThemeMenu.FindPart(asset.transform, row.path);
            if (!hat.gameObject.activeSelf) return; // the red bee's spare one
            var skin = asset.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(IsBody);
            var toHead = mesh.bindposes[Array.IndexOf(skin.bones, hat.parent)];
            // the brim is the hat's lowest ring
            float brimY = old.bounds.min.y + old.bounds.size.y * .07f, size = head.brim / old.bounds.extents.x;
            var up = toHead.MultiplyVector(Vector3.up);
            var turn = Quaternion.LookRotation(toHead.MultiplyVector(Vector3.forward), up) * Quaternion.Euler(-LeanBack, 0f, LeanAside);
            float brimUp = Mathf.Sqrt(head.radius * head.radius - head.brim * head.brim);
            var at = toHead.MultiplyPoint3x4(head.centre) + turn * Vector3.up * ((brimUp - brimY * size) * up.magnitude);
            var move = Matrix4x4.TRS(hat.localPosition, hat.localRotation, hat.localScale).inverse
                       * Matrix4x4.TRS(at, turn, Vector3.one * (size * up.magnitude));

            var made = UnityEngine.Object.Instantiate(old);
            made.name = bug + "_Snow_Boss_Hat";
            made.vertices = old.vertices.Select(move.MultiplyPoint3x4).ToArray();
            made.normals = old.normals.Select(n => move.MultiplyVector(n).normalized).ToArray();
            made.tangents = old.tangents.Select(t => { Vector3 v = move.MultiplyVector(t).normalized; return new Vector4(v.x, v.y, v.z, t.w); }).ToArray();
            made.RecalculateBounds();
            specs.Add(Row(row.path, row.component, row.property, ThemeValueKind.Object, Keep(made, $"{Models}/{made.name}.asset"), 0f, BossNote));
        }

        private static ThemeSwap HatRow(ThemePack pack, GameObject asset) =>
            pack.swaps.FirstOrDefault(r => r.asset == asset && r.property == "m_Mesh" && r.path.EndsWith("/" + HatPart));

        // The model versions SpiderBrain picks from.
        private static bool IsBody(SkinnedMeshRenderer skin) =>
            skin.sharedMesh != null && skin.name.IndexOf("_Smol", StringComparison.OrdinalIgnoreCase) >= 0;

        private static SkinnedMeshRenderer Model(string name)
        {
            string fbx = $"{Models}/{name}.fbx";
            SetUpModel(fbx);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var made = source != null ? source.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (made == null) throw new FileNotFoundException("no skinned mesh in " + fbx + " (export_snow_bugs.py)");
            if (made.sharedMesh.subMeshCount != 2) throw new InvalidDataException($"{fbx}: {made.sharedMesh.subMeshCount} material slots, 2 wanted (body, face)");
            return made;
        }

        /// <summary>Makes the meshes and materials and adds the rows. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + ":\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            int rows = 0;
            foreach (var bug in Bugs)
            {
                try { rows += BuildBug(pack, bug, report); }
                catch (Exception e) { report.AppendLine($"  {bug}: STOPPED, {e.Message}"); }
            }
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {rows} rows, note '{Note}' (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        /// <summary>Takes the rows out again (the made meshes and materials stay in the folder).</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            int rows = ThemeMenu.RemoveRows(pack, pack.swaps.Where(r => r.note != null && r.note.StartsWith(Note)).ToList());
            AssetDatabase.SaveAssets();
            // The small and fat spiders' third model had a row of menu 17 before.
            string third = ThemeSpiderModel3Menu.Build();
            return Log($"{Tag} off: {rows} rows taken out.\n{third}");
        }

        private static int BuildBug(ThemePack pack, string bug, StringBuilder report)
        {
            var made = Model($"{bug}_Snow");
            var body = SetUpTexture($"{Textures}/{bug}_Snow_Body.png", false);
            var faces = SetUpTexture($"{Textures}/{bug}_Snow_Faces.png", true);
            var white = BodyMaterial($"{bug}_Snow_Mat", body);
            var green = BodyMaterial($"{bug}_Snow_Green_Mat", SetUpTexture($"{Textures}/{bug}_Snow_Body_Green.png", false));
            var face = FaceMaterial($"{bug}_Snow_Faces_Mat", faces);

            // One mesh for each different bone list the prefabs' renderers have (normally one for all).
            var meshes = new Dictionary<string, Mesh>();
            int rows = 0;
            foreach (var size in new[] { "Normal", "Small", "Tree", "Fat" })
            {
                string path = $"{Prefabs}{bug}_{size}.prefab";
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) continue;
                var paint = size == "Small" || size == "Fat" ? green : white;
                bool follows = size == "Fat"; // a variant of the normal one: only its own colour
                var specs = new List<ThemeSwap>();
                foreach (var skin in asset.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!IsBody(skin)) continue;
                    string part = ThemeMenu.PathOf(skin.transform, asset.transform);
                    if (!follows)
                    {
                        string key = string.Join("|", skin.bones.Select(b => b != null ? b.name : "-"));
                        if (!meshes.TryGetValue(key, out var mesh))
                            meshes[key] = mesh = Fit(made, skin, $"{Models}/{bug}_Snow{(meshes.Count > 0 ? "_" + (meshes.Count + 1) : "")}.asset", report);
                        specs.Add(Row(part, "SkinnedMeshRenderer", "m_Mesh", ThemeValueKind.Object, mesh));
                        specs.Add(Row(part, "Renderer", "m_Materials.Array.size", ThemeValueKind.Float, null, 2f));
                        specs.Add(Row(part, "Renderer", "m_Materials.Array.data[1]", ThemeValueKind.Object, face));
                    }
                    specs.Add(Row(part, "Renderer", "m_Materials.Array.data[0]", ThemeValueKind.Object, paint));
                }
                // The white one's look (SpiderBrain puts it on the body).
                if (!follows) specs.Add(Row("", "SpiderBrain", "anomalyMaterial", ThemeValueKind.Object, white));
                ThemeMenu.SetRows(pack, path, specs);
                rows += specs.Count;
                report.AppendLine($"  {asset.name}: {specs.Count} rows, {paint.name}");
            }
            return rows;
        }

        private static ThemeSwap Row(string part, string component, string property, ThemeValueKind kind, UnityEngine.Object to, float number = 0f, string note = Note) =>
            new() { path = part, component = component, property = property, kind = kind, themeObject = to, themeFloat = number, note = note + ": " + (to != null ? to.name : "slots") };

        // Saves a mesh asset. One that's there keeps its GUID: a new file goes over it. (EditorUtility.CopySerialized left a
        // changed model with the old one's points and the new one's triangles, 2026-12-25.)
        private static Mesh Keep(Mesh mesh, string path, bool readable = false)
        {
            if (!readable) mesh.UploadMeshData(true);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            int verts = mesh.vertexCount;
            string name = mesh.name, temp = AssetDatabase.GenerateUniqueAssetPath(Models + "/_New_Mesh.asset");
            try
            {
                AssetDatabase.CreateAsset(mesh, temp);
                mesh.name = name; // CreateAsset names it after the file
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
                File.Copy(temp, path, true);
            }
            finally { AssetDatabase.DeleteAsset(temp); }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (asset == null || asset.vertexCount != verts) throw new InvalidDataException($"{path} wasn't replaced ({asset?.vertexCount} points, {verts} wanted)");
            return asset;
        }

        /// <summary>
        /// The new mesh in the old one's space, on its bone list. Both hang on the same skeleton, so for every bone
        /// "old bind pose x old vertex = new bind pose x new vertex": the move between them is worked out from the bones
        /// and must be the same for all of them, or the skeletons differ (stops).
        /// </summary>
        internal static Mesh Fit(SkinnedMeshRenderer made, SkinnedMeshRenderer worn, string path, StringBuilder report, bool readable = false)
        {
            var from = made.sharedMesh;
            var bones = worn.bones;
            var binds = worn.sharedMesh.bindposes;
            if (binds.Length != bones.Length) throw new InvalidDataException($"{worn.name}: {bones.Length} bones, {binds.Length} bind poses");
            var place = new Dictionary<string, int>();
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null) place[bones[i].name] = i;

            var fromBones = made.bones;
            var fromBinds = from.bindposes;
            var map = new int[fromBones.Length];
            var move = Matrix4x4.identity;
            bool first = true;
            float off = 0f;
            for (int i = 0; i < fromBones.Length; i++)
            {
                if (!place.TryGetValue(fromBones[i].name, out map[i])) throw new InvalidDataException($"{worn.name} has no bone {fromBones[i].name}");
                var m = binds[map[i]].inverse * fromBinds[i];
                if (first) move = m;
                first = false;
                foreach (var p in new[] { from.bounds.min, from.bounds.max, from.bounds.center })
                    off = Mathf.Max(off, (m.MultiplyPoint3x4(p) - move.MultiplyPoint3x4(p)).magnitude);
            }
            float size = worn.sharedMesh.bounds.size.magnitude;
            if (off > size * 0.002f) throw new InvalidDataException($"the skeletons differ: {off / size:P2} of its size");

            var mesh = UnityEngine.Object.Instantiate(from);
            mesh.name = Path.GetFileNameWithoutExtension(path);
            mesh.vertices = from.vertices.Select(v => move.MultiplyPoint3x4(v)).ToArray();
            var turn = move.inverse.transpose;
            mesh.normals = from.normals.Select(n => turn.MultiplyVector(n).normalized).ToArray();
            mesh.tangents = null;
            mesh.boneWeights = from.boneWeights.Select(w =>
            {
                w.boneIndex0 = map[w.boneIndex0]; w.boneIndex1 = map[w.boneIndex1];
                w.boneIndex2 = map[w.boneIndex2]; w.boneIndex3 = map[w.boneIndex3];
                return w;
            }).ToArray();
            mesh.bindposes = binds;
            if (move.determinant < 0f)
                for (int s = 0; s < mesh.subMeshCount; s++) mesh.SetTriangles(mesh.GetTriangles(s).Reverse().ToArray(), s);
            mesh.RecalculateBounds();

            var asset = Keep(mesh, path, readable);
            var was = worn.sharedMesh.bounds;
            report.AppendLine($"  {asset.name}: {asset.vertexCount} verts, {(asset.GetIndexCount(0) + asset.GetIndexCount(1)) / 3} triangles on {fromBones.Length} of {bones.Length} bones " +
                              $"({off / size:P3} off); size {asset.bounds.size.x / was.size.x:F2} x {asset.bounds.size.y / was.size.y:F2} x {asset.bounds.size.z / was.size.z:F2} of the old");
            return asset;
        }

        // ---------------------------------------------------------------- imports and materials

        private static void SetUpModel(string path)
        {
            if (AssetImporter.GetAtPath(path) == null) AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is not ModelImporter model) throw new FileNotFoundException("missing " + path);
            if (model.isReadable && !model.importAnimation && model.materialImportMode == ModelImporterMaterialImportMode.None &&
                model.animationType == ModelImporterAnimationType.Generic && !model.optimizeBones) return;
            model.isReadable = true; // only read here: the game uses the .asset
            model.importAnimation = false;
            model.importCameras = model.importLights = model.importBlendShapes = false;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.animationType = ModelImporterAnimationType.Generic;
            model.importNormals = ModelImporterNormals.Import;
            model.importTangents = ModelImporterTangents.None;
            model.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            model.optimizeBones = false;
            model.SaveAndReimport();
        }

        private static Texture2D SetUpTexture(string path, bool cutOut)
        {
            if (AssetImporter.GetAtPath(path) == null) AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is not TextureImporter texture) throw new FileNotFoundException("missing " + path);
            if (texture.maxTextureSize != TextureSize || texture.mipMapsPreserveCoverage != cutOut || texture.alphaIsTransparency != cutOut ||
                texture.wrapMode != TextureWrapMode.Clamp && !cutOut)
            {
                texture.textureType = TextureImporterType.Default;
                texture.sRGBTexture = true;
                texture.mipmapEnabled = true;
                texture.maxTextureSize = TextureSize;
                texture.textureCompression = TextureImporterCompression.CompressedHQ; // flat colours show blocky compression
                texture.wrapMode = cutOut ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                texture.alphaIsTransparency = cutOut;
                texture.mipMapsPreserveCoverage = cutOut;
                texture.alphaTestReferenceValue = 0.5f;
                texture.anisoLevel = 2;
                texture.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material BodyMaterial(string name, Texture2D texture)
        {
            var mat = MakeMaterial(name);
            mat.SetTexture("_BaseMap", texture);
            mat.SetTexture("_MainTex", texture);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.15f);
            // Glow on, with a black glow picture: a rare bug's red glow then shows on its face only, not all over it.
            if (!File.Exists(NoGlow))
            {
                var black = new Texture2D(4, 4, TextureFormat.RGB24, false);
                black.SetPixels(new Color[16]);
                File.WriteAllBytes(NoGlow, black.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(black);
                AssetDatabase.ImportAsset(NoGlow);
            }
            mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NoGlow));
            mat.SetColor("_EmissionColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material FaceMaterial(string name, Texture2D texture)
        {
            var mat = MakeMaterial(name);
            mat.SetTexture("_BaseMap", texture);
            mat.SetTexture("_MainTex", texture);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.2f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            // The drawing glows a little, so a face can be read in the dark rooms (as the old bugs' eyes did).
            mat.SetTexture("_EmissionMap", texture);
            mat.SetColor("_EmissionColor", new Color(0.55f, 0.55f, 0.55f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeMaterial(string name)
        {
            string path = $"{ChristmasThemeSetup.MaterialsFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(shader), path);
            mat.shader = shader;
            mat.SetFloat("_Metallic", 0f);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return mat;
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
