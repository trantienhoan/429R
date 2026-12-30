using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Enemies;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 33 New Snowman Boss (user, 2026-12-25: "Snowman boss next", "the snowman
    /// boss should be chubby look like in the concept art"): the Christmas snowman boss after his card: a fat belly right on
    /// the floor (no feet: "remove the boss's legs too"), a chest nearly as wide, a big head and fists as big as it, all snowballs with big flat facets; a gold
    /// crown on his Santa hat, a crimson scarf, a gem on his chest, and a drawn face that follows what he does. Same bones,
    /// same moves, same hits. Safe to run again, on either theme; run it again after a new export, or after menus 1, 15 or
    /// 16. "33 New Snowman Boss Off" gives the old snowman back.
    ///
    /// Models/New_Snowman_Boss_Parts.fbx, Textures/Snowman_Boss/Snowman_Boss.png (64 px, colours only) and
    /// Snowman_Boss_Faces.png (8 drawings) come from the user's own Blender file (Tools/Art/Reskin/429_Reskin.blend, saved;
    /// Scripts/snowman_boss/export_snowman_boss.py).
    /// - New_Snowman_Boss_Z.asset: the parts on the old boss's bones, each ball on one bone (Christmas Theme Setup's Build
    ///   Boss Mesh, chubby). The bottom ball slides, cracks, hides and bursts as one.
    /// - In pumpkin_boss_Z (the Doom one inherits it) and the opening's Opening_Battle: his mesh and paint; Snow Boss Body on
    ///   his Animator object (it keeps his arms out of the belly, and carries his new sizes: arm chain, hit parts, bursts;
    ///   off on Halloween); Snow_Boss_Face (Snow Boss Face) on the Head bone, off on Halloween.
    /// - New_Snowman_Boss_Head.asset: the same without anything that isn't on his Head bone, for his first form (user: "show
    ///   only the head"); Snow Boss Body swaps the two.
    /// - What he bursts into (New_Snow_Boss_Break, and Pumpkin_BOSS_Drop's pieces): the new snowball's pieces, violet inside.
    /// - The opening's has a bottom ball a little bigger, so he stands on the ground there (33b Opening Snowman On The Ground).
    /// </summary>
    public static class ThemeNewSnowmanBossMenu
    {
        private const string Tag = "[New Snowman Boss]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/33 New Snowman Boss";
        public const string Note = "New Snowman Boss";
        private const string Was = Note + "; was ";
        internal const string PartsPath = ChristmasThemeSetup.ModelsFolder + "/New_Snowman_Boss_Parts.fbx";
        private const string MeshPath = ChristmasThemeSetup.ModelsFolder + "/New_Snowman_Boss_Z.asset";
        private const string HeadPath = ChristmasThemeSetup.ModelsFolder + "/New_Snowman_Boss_Head.asset";
        private const string FacesPath = ChristmasThemeSetup.ModelsFolder + "/Faces/New_Snowman_Boss_Faces.asset";
        private const string Textures = "Assets/Themes/Christmas/Textures/Snowman_Boss";
        private const string MaterialPath = ChristmasThemeSetup.MaterialsFolder + "/Snowman_Boss_Mat.mat";
        private const string FaceMaterialPath = ChristmasThemeSetup.MaterialsFolder + "/Snowman_Boss_Face_Mat.mat";
        private const string Effects = ChristmasThemeSetup.Folder + "/Effects";
        private const string OldBreak = Effects + "/Snow_Boss_Break.prefab", NewBreak = Effects + "/New_Snow_Boss_Break.prefab";
        private const string Pieces = "Assets/Prefabs/Items/Broken_Stuffs/Pumpkin_BOSS_Drop.prefab";
        private const string PiecesPath = ChristmasThemeSetup.ModelsFolder + "/Snowballs/New_Snow_Pumpkins.fbx";
        private const string PiecesPaint = ChristmasThemeSetup.MaterialsFolder + "/Snow_Pumpkins_Mat.mat";
        private const string OldMesh = ChristmasThemeSetup.ModelsFolder + "/Snowman_Boss_Z.asset";
        private const string BodyName = "pumpkin_boss", HeadBone = "Head", FaceName = "Snow_Boss_Face";
        private static readonly string[] Prefabs = { "Assets/Prefabs/Enemies/pumpkin_boss_Z.prefab", "Assets/Resources/Opening_Battle.prefab" };
        private const int Across = 4, Down = 2;

        [MenuItem(MenuPath, false, 78)]
        private static void Menu() => Build();

        [MenuItem(MenuPath + " Off", false, 79)]
        private static void OffMenu() => Off();

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new snowman on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + "\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var parts = ThemeNewSnowPumpkinsMenu.Import(PartsPath, "export_snowman_boss.py");
            var paint = Paint();
            var skin = FacePaint();
            var mesh = ChristmasThemeSetup.BuildBossMesh(report, PartsPath, MeshPath, true);
            var headOnly = HeadOnly(mesh, report);
            var faces = Faces(parts["Snowman_Face"], FacesPath, "Snowman_Boss_Face_");
            var mean = MeanFaces(parts["Snowman_Face"]);
            var meanSkin = MeanPaint();
            var gemSkin = GemPaint();
            var burst = Burst(report);

            int rows = ThemeNewSnowPumpkinsMenu.Swap(pack, r => !OnBoss(r) ? null : r.property switch
            {
                "m_Mesh" => mesh,
                "pumpkinBreak" => burst,
                _ => paint,
            }, _ => null, true, report, Was);
            rows += ThemeNewSnowPumpkinsMenu.BossPieces(pack, true, report);

            foreach (var path in Prefabs)
            {
                var specs = new List<ThemeSwap>();
                ThemeNewSnowPumpkinsMenu.Edit(path, root =>
                {
                    var body = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == BodyName);
                    int head = body == null ? -1 : Array.FindIndex(body.bones, b => b != null && b.name == HeadBone);
                    var animator = body != null ? body.GetComponentInParent<Animator>(true) : null;
                    if (head < 0 || animator == null) { report.AppendLine($"  {path}: no {BodyName} with a {HeadBone} bone under an Animator"); return false; }
                    if (!animator.TryGetComponent<SnowArmChain>(out _)) report.AppendLine($"  {path}: no arm snowballs (15 Snowman Arm Snowballs makes them)");
                    bool changed = Fit(animator, body, headOnly, mesh.bindposes, parts, report, path) | Face(body, head, faces, skin, mean, meanSkin, out var face);
                    int chest = Array.FindIndex(body.bones, b => b != null && b.name == "Chest");
                    changed |= SnowBossGemBuilder.Put(body, chest, parts["Snowman_Buttons"], gemSkin, out var gem);
                    specs.Add(new ThemeSwap { path = ThemeMenu.PathOf(gem, root.transform), component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note + ": his gem's light" });
                    specs.Add(new ThemeSwap { path = ThemeMenu.PathOf(animator.transform, root.transform), component = nameof(SnowBossBody), property = "m_Enabled", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note + ": fat body on" });
                    specs.Add(new ThemeSwap { path = ThemeMenu.PathOf(face, root.transform), component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note + ": face on" });
                    return changed;
                });
                if (specs.Count > 0) rows += ThemeMenu.SetRows(pack, path, specs).Count;
            }
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {rows} rows, note '{Note}' (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows. {mesh.triangles.Length / 3} triangles + {faces[0].triangles.Length / 3} of face, " +
                              $"was {AssetDatabase.LoadAssetAtPath<Mesh>(OldMesh).triangles.Length / 3}.");
            // The opening's own: his bottom ball on the ground there.
            report.AppendLine(ThemeOpeningSnowmanMenu.Build());
            return Log(report.ToString());
        }

        /// <summary>The old snowman again. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + " off:\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(OldMesh);
            var palette = AssetDatabase.LoadAssetAtPath<Material>(ChristmasThemeSetup.PaletteMatPath);
            var burst = AssetDatabase.LoadAssetAtPath<GameObject>(OldBreak);
            int rows = ThemeNewSnowPumpkinsMenu.Swap(pack, r => !OnBoss(r) || !r.note.StartsWith(Was) ? null : r.property switch
            {
                "m_Mesh" => mesh,
                "pumpkinBreak" => burst,
                _ => palette,
            }, _ => null, false, report, Was);
            rows += ThemeNewSnowPumpkinsMenu.BossPieces(pack, false, report);
            int gone = ThemeMenu.RemoveRows(pack, pack.swaps.Where(r => r.note != null && r.note.StartsWith(Note + ":")).ToList());
            foreach (var path in Prefabs)
                ThemeNewSnowPumpkinsMenu.Edit(path, root =>
                {
                    var made = root.GetComponentsInChildren<Transform>(true).Where(t => (t.name == FaceName || t.name == SnowBossGemBuilder.Name) && !ThemeNewSnowPumpkinsMenu.Inherited(t)).ToList();
                    foreach (var t in made) Object.DestroyImmediate(t.gameObject);
                    var fat = root.GetComponentsInChildren<SnowBossBody>(true).ToList();
                    foreach (var b in fat) Object.DestroyImmediate(b);
                    return made.Count + fat.Count > 0;
                });
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {rows} rows back on the old snowman, {gone} rows taken out (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        // His mesh, his two paints and what his balls burst into ("Snowballs: pumpkin_boss", "Snowman Snow Blasts: death bursts ...").
        private static bool OnBoss(ThemeSwap r) => r.asset is GameObject && r.note != null && r.themeObject != null &&
            ((r.note.EndsWith("Snowballs: " + BodyName) && (r.property == "m_Mesh" || r.property.StartsWith("m_Materials."))) ||
             (r.property == "pumpkinBreak" && r.component == nameof(PumpkinBossBrain)));

        // ---------------------------------------------------------------- models and paint

        private static Texture2D Picture(string path, bool faces)
        {
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is not TextureImporter t) throw new InvalidOperationException("no " + path);
            // The body's picture is only colours: no mip maps (they'd mix the bands), no compression (64 px).
            var compression = faces ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            var alpha = faces ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            if (t.mipmapEnabled != faces || t.wrapMode != TextureWrapMode.Clamp || t.textureCompression != compression || t.alphaSource != alpha || t.alphaIsTransparency != faces)
            {
                t.mipmapEnabled = faces;
                t.wrapMode = TextureWrapMode.Clamp;
                t.textureCompression = compression;
                t.alphaSource = alpha;
                t.alphaIsTransparency = faces;
                t.maxTextureSize = 1024;
                if (faces) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = 0.5f; }
                t.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Made(string path, Texture2D picture, float smoothness, Color glow)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(shader), path);
            mat.shader = shader;
            mat.SetTexture("_BaseMap", picture);
            mat.SetTexture("_MainTex", picture);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetTexture("_EmissionMap", picture);
            mat.SetColor("_EmissionColor", glow);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // (As the new snowballs': a hint of its own light, so the facets don't drown in the dark.)
        internal static Material Paint() => Made(MaterialPath, Picture(Textures + "/Snowman_Boss.png", false), 0.12f, new Color(0.07f, 0.07f, 0.09f));

        // His gem: the same paint, clearer and with a light of its own (Snow Boss Gem drives it).
        private static Material GemPaint() => Made(ChristmasThemeSetup.MaterialsFolder + "/Snowman_Boss_Gem_Mat.mat", Picture(Textures + "/Snowman_Boss.png", false), 0.85f, new Color(1.5f, 0.35f, 2.6f));

        // His mean drawings (user 2026-12-25: "he is a mean one"): 4 across, made by Scripts/snowman_boss/mean_faces.py.
        private static Material MeanPaint() => CutOut(ChristmasThemeSetup.MaterialsFolder + "/Snowman_Boss_Mean_Mat.mat", Textures + "/Snowman_Boss_Mean.png");
        private static readonly string[] MeanNames = { "Glare", "Smirk", "Grin", "Cackle" };

        private static Mesh[] MeanFaces(Mesh patch)
        {
            var uv = patch.uv;
            var made = MeanNames.Select((name, i) => new Mesh
            {
                name = "Snowman_Boss_Mean_" + name, vertices = patch.vertices, normals = patch.normals, triangles = patch.triangles,
                uv = uv.Select(p => new Vector2((i + p.x) / MeanNames.Length, p.y)).ToArray(),
            }).ToList();
            foreach (var m in made) m.RecalculateBounds();
            return ThemeSnowFacesMenu.SaveMeshes(ChristmasThemeSetup.ModelsFolder + "/Faces/New_Snowman_Boss_Mean.asset", made).ToArray();
        }

        // Cut out, and it glows a little: his eyes are the first thing seen in the dark.
        internal static Material FacePaint() => CutOut(FaceMaterialPath, Textures + "/Snowman_Boss_Faces.png");

        private static Material CutOut(string path, string picture)
        {
            var mat = Made(path, Picture(picture, true), 0.2f, new Color(0.7f, 0.7f, 0.7f));
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_AlphaToMask", 1f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            return mat;
        }

        // The patch once per drawing: the same points, the UVs on that cell of the picture.
        internal static Mesh[] Faces(Mesh patch, string path, string name)
        {
            var made = new List<Mesh>();
            var uv = patch.uv;
            for (int i = 0; i < Across * Down; i++)
            {
                int col = i % Across, row = i / Across;
                made.Add(new Mesh
                {
                    name = name + (SnowBossFace.Mood)i,
                    vertices = patch.vertices, normals = patch.normals, triangles = patch.triangles,
                    uv = uv.Select(p => new Vector2((col + p.x) / Across, (Down - 1 - row + p.y) / Down)).ToArray(),
                });
                made[i].RecalculateBounds();
            }
            return ThemeSnowFacesMenu.SaveMeshes(path, made).ToArray();
        }

        // His first form: the whole model's corners on the Head bone alone. As many parts (submeshes) as the whole one, the
        // bottom ball's empty: Pumpkin Boss Brain hides and cracks that one by its place.
        private static Mesh HeadOnly(Mesh whole, StringBuilder report)
        {
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[0]).GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == BodyName);
            int head = Array.FindIndex(old.bones, b => b != null && b.name == HeadBone);
            var weights = whole.boneWeights;
            var place = new Dictionary<int, int>();
            var corners = new List<int>();
            foreach (int i in whole.GetTriangles(0))
            {
                if (weights[i].boneIndex0 != head) continue;
                if (!place.TryGetValue(i, out int to)) place[i] = to = place.Count;
                corners.Add(to);
            }
            var from = place.OrderBy(p => p.Value).Select(p => p.Key).ToArray();
            T[] Take<T>(T[] all) => from.Select(i => all[i]).ToArray();
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(HeadPath);
            bool create = mesh == null;
            if (create) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "New_Snowman_Boss_Head";
            mesh.vertices = Take(whole.vertices);
            mesh.normals = Take(whole.normals);
            mesh.tangents = Take(whole.tangents);
            mesh.uv = Take(whole.uv);
            mesh.boneWeights = Take(weights);
            mesh.bindposes = whole.bindposes;
            mesh.subMeshCount = whole.subMeshCount;
            mesh.SetTriangles(corners, 0);
            mesh.bounds = whole.bounds;
            if (create) AssetDatabase.CreateAsset(mesh, HeadPath);
            else EditorUtility.SetDirty(mesh);
            report.AppendLine($"  only his head: {corners.Count / 3} triangles");
            return mesh;
        }

        // His balls measured on the model, in the spaces Snow Boss Body wants them. Arms: where the game holds his shoulders
        // (model.py's ARMS; Unity's x is Blender's -x, but left and right are his own there and here).
        private static readonly Vector3 ShoulderAt = new(0.690f, 1.600f, -0.020f);

        private static bool Fit(Animator animator, SkinnedMeshRenderer body, Mesh headOnly, Matrix4x4[] bind, Dictionary<string, Mesh> parts, StringBuilder report, string path)
        {
            string was = null;
            bool made = !animator.TryGetComponent<SnowBossBody>(out var fat);
            if (made) { fat = animator.gameObject.AddComponent<SnowBossBody>(); fat.enabled = false; } // off: Halloween's value (the row records it)
            else was = EditorJsonUtility.ToJson(fat);
            int At(string bone) => Array.FindIndex(body.bones, b => b != null && b.name == bone);
            Transform Bone(string bone) => body.bones[At(bone)];
            // A bone's own units are the armature's: this many to a model unit.
            float Units(string bone) => bind[At(bone)].lossyScale.x;
            Bounds Part(string part) => parts[part].bounds;
            Vector3 In(string bone, Vector3 at) => bind[At(bone)].MultiplyPoint3x4(at);
            SnowBossBody.Ball Ball(string part, string bone) => new()
            {
                bone = Bone(bone), centre = In(bone, Part(part).center), up = Part(part).extents.y, across = (Part(part).extents.x + Part(part).extents.z) * 0.5f,
            };
            fat.skin = body;
            fat.headOnly = headOnly;
            fat.belly = Ball("Snowman_Base", "Hips");
            fat.chest = Ball("Snowman_Chest", "Chest");
            fat.head = Ball("Snowman_Head", "Head");
            float Radius(string part) => parts[part].vertices.Average(v => (v - Part(part).center).magnitude);
            fat.shoulderRadius = Radius("Snowman_Shoulder.L");
            fat.elbowRadius = Radius("Snowman_Elbow.L");
            fat.fistRadius = Radius("Snowman_Fist.L");
            SnowBossBody.Arm Arm(string side)
            {
                var from = bind[At("UpperArm." + side)].inverse.MultiplyPoint3x4(Vector3.zero);
                return new SnowBossBody.Arm { shoulder = Bone("UpperArm." + side), elbow = Bone("LowerArm." + side), fist = Bone("Hand." + side), joint = In("Chest", new Vector3(Mathf.Sign(from.x) * ShoulderAt.x, ShoulderAt.y, ShoulderAt.z)) };
            }
            fat.left = Arm("L");
            fat.right = Arm("R");
            fat.hips = Bone("Hips");
            fat.waist = Bone("Waist");
            fat.hipsTurn = bind[At("Hips")].inverse.rotation;
            fat.armBall = parts["Boss_Arm_Ball"];
            fat.armBallRadius = Radius("Boss_Arm_Ball");
            // What can be hit: his chest, head, shoulders, elbows and fists as big as they look. (The bottom ball keeps its own shape.)
            SnowBossBody.Hit Hit(string bone, Vector3 centre, float radius) => new() { part = Bone(bone).GetComponent<Collider>(), centre = centre, radius = radius * Units(bone), height = radius * 2.1f * Units(bone) };
            fat.hits = new[]
            {
                Hit("Chest", fat.chest.centre, (fat.chest.across + fat.chest.up) * 0.5f), Hit("Head", fat.head.centre, (fat.head.across + fat.head.up) * 0.5f),
                Hit("UpperArm.L", Vector3.zero, fat.shoulderRadius * 1.1f), Hit("UpperArm.R", Vector3.zero, fat.shoulderRadius * 1.1f),
                Hit("LowerArm.L", Vector3.zero, fat.elbowRadius * 1.1f), Hit("LowerArm.R", Vector3.zero, fat.elbowRadius * 1.1f),
                Hit("Hand.L", Vector3.zero, fat.fistRadius), Hit("Hand.R", Vector3.zero, fat.fistRadius),
            }.Where(h => h.part != null).ToArray();
            SnowBossBody.Burst Pop(string bone, Vector3 offset, float size) => new() { bone = bone, offset = offset, size = size };
            fat.bursts = new[]
            {
                Pop("Hand.L", Vector3.zero, fat.fistRadius * 2f), Pop("Hand.R", Vector3.zero, fat.fistRadius * 2f),
                Pop("LowerArm.L", Vector3.zero, fat.elbowRadius * 2f), Pop("LowerArm.R", Vector3.zero, fat.elbowRadius * 2f),
                Pop("UpperArm.L", Vector3.zero, fat.shoulderRadius * 2f), Pop("UpperArm.R", Vector3.zero, fat.shoulderRadius * 2f),
                Pop("Head", fat.head.centre, fat.head.across * 2f), Pop("Chest", fat.chest.centre, fat.chest.across * 2f),
            };
            if (!made && EditorJsonUtility.ToJson(fat) == was) return false;
            EditorUtility.SetDirty(fat);
            report.AppendLine($"  {path}: belly {fat.belly.across * 2f:0.##} x {fat.belly.up * 2f:0.##}, chest {fat.chest.across * 2f:0.##}, head {fat.head.across * 2f:0.##}, fists {fat.fistRadius * 2f:0.##} wide; {fat.hits.Length} hit parts");
            return true;
        }

        // The face hangs on the Head bone (the ball does too), in the mesh's own place.
        private static bool Face(SkinnedMeshRenderer body, int head, Mesh[] faces, Material skin, Mesh[] mean, Material meanSkin, out Transform face)
        {
            var bone = body.bones[head];
            bool changed = false;
            face = bone.Find(FaceName);
            if (face == null)
            {
                var go = new GameObject(FaceName) { layer = body.gameObject.layer };
                go.transform.SetParent(bone, false);
                go.SetActive(false); // Halloween's value (the row records it)
                face = go.transform;
                changed = true;
            }
            var bind = body.sharedMesh.bindposes[head];
            Vector3 at = bind.GetColumn(3);
            if ((face.localPosition - at).sqrMagnitude > 1e-14f || Quaternion.Angle(face.localRotation, bind.rotation) > 0.01f || (face.localScale - bind.lossyScale).magnitude > 1e-4f * bind.lossyScale.magnitude)
            {
                face.localPosition = at;
                face.localRotation = bind.rotation;
                face.localScale = bind.lossyScale;
                changed = true;
            }
            if (!face.TryGetComponent<MeshFilter>(out var filter)) { filter = face.gameObject.AddComponent<MeshFilter>(); changed = true; }
            if (!face.TryGetComponent<MeshRenderer>(out var renderer)) { renderer = face.gameObject.AddComponent<MeshRenderer>(); changed = true; }
            if (!face.TryGetComponent<SnowBossFace>(out var mood)) { mood = face.gameObject.AddComponent<SnowBossFace>(); changed = true; }
            if (filter.sharedMesh != faces[0]) { filter.sharedMesh = faces[0]; changed = true; }
            if (renderer.sharedMaterial != skin) { renderer.sharedMaterial = skin; changed = true; }
            if (renderer.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) { renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; changed = true; }
            if (!mood.faces.SequenceEqual(faces)) { mood.faces = faces; changed = true; }
            if (!mood.mean.SequenceEqual(mean) || mood.meanSkin != meanSkin) { mood.mean = mean; mood.meanSkin = meanSkin; changed = true; }
            return changed;
        }

        // ---------------------------------------------------------------- the pieces

        // What each of his balls bursts into as he dies: Snow_Boss_Break with the new snowball's 7 pieces, as big as the old 7.
        private static GameObject Burst(StringBuilder report)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(PiecesPath).OfType<Mesh>().ToDictionary(m => m.name);
            var paint = AssetDatabase.LoadAssetAtPath<Material>(PiecesPaint);
            var places = AssetDatabase.LoadAssetAtPath<GameObject>(Pieces).transform.Find("pumpkin_0_drop");
            var root = PrefabUtility.LoadPrefabContents(OldBreak);
            try
            {
                var bits = root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.GetComponent<Rigidbody>() != null).OrderBy(f => f.name).ToList();
                if (bits.Count != 7 || places == null || paint == null) throw new InvalidOperationException($"{OldBreak} isn't as expected ({bits.Count} pieces)");
                Bounds All(Func<int, (Mesh mesh, Vector3 at)> of)
                {
                    var all = new Bounds(of(0).at + of(0).mesh.bounds.center, of(0).mesh.bounds.size);
                    for (int i = 1; i < bits.Count; i++) all.Encapsulate(new Bounds(of(i).at + of(i).mesh.bounds.center, of(i).mesh.bounds.size));
                    return all;
                }
                Mesh New(int i) => meshes["Snow_Ball_Piece_" + (i + 1)];
                Vector3 Place(int i) => places.Find("pumpkin_0_cell." + (i + 1).ToString("000")).localPosition;
                var was = All(i => (bits[i].sharedMesh, bits[i].transform.localPosition));
                var now = All(i => (New(i), Place(i)));
                float size = Mathf.Max(was.size.x, was.size.z) / Mathf.Max(now.size.x, now.size.z);
                var at = Enumerable.Range(0, bits.Count).Select(i => was.center + (Place(i) - now.center) * size).ToArray();
                for (int i = 0; i < bits.Count; i++)
                {
                    var bit = bits[i];
                    bit.sharedMesh = New(i);
                    bit.GetComponent<MeshRenderer>().sharedMaterials = new[] { paint };
                    bit.transform.localPosition = at[i];
                    bit.transform.localRotation = Quaternion.identity;
                    bit.transform.localScale = Vector3.one * size;
                    if (!bit.TryGetComponent<BoxCollider>(out var box)) continue;
                    box.center = New(i).bounds.center;
                    box.size = New(i).bounds.size;
                }
                var saved = PrefabUtility.SaveAsPrefabAsset(root, NewBreak);
                report.AppendLine($"  {saved.name}: 7 pieces, x{size:0.###} ({was.size.x:0.##} m wide, as before)");
                return saved;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
