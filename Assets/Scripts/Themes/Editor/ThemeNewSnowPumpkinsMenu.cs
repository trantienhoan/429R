using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Enemies;
using Game.FaceWorkshop.EditorTools;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 32 New Snow Pumpkins (user, 2026-12-25: "Christmas pumpkins"): the
    /// Christmas pumpkins become the cards' snowballs with big flat facets, the same size and in the same place as the
    /// smooth ones, so hats, colliders and pieces still fit. Safe to run again, on either theme; run it again after a new
    /// export, or after menu 22. "32 New Snow Pumpkins Off" gives the smooth ones back.
    ///
    /// Models/Snowballs/New_Snow_Pumpkins.fbx and Textures/Snowballs/Snow_Pumpkins.png (64 px, colours only) come from
    /// the user's own Blender file (Tools/Art/Reskin/429_Reskin.blend, saved; Scripts/pumpkin_snow/export_snow_pumpkins.py).
    /// - Every theme row that puts a smooth snowball on a part (note "Snowballs: ...") gets its faceted one and the new
    ///   material; Halloween isn't touched. The row's old note is kept after this menu's own, so Off knows what it was.
    /// - The faces are the user's own 16 drawings (Snow_Faces.png), untouched: thin patches cut from the new facets
    ///   (New_Snow_Faces.asset). Random Face still picks a funny one; Snow Mood swaps it when something happens to it.
    /// - The fat one, the runner's giant and the whack mob (coal eyes until now) get the eyes and brows of the same
    ///   drawings, no mouth: the fat ones' mouth is the split between their halves (user, 2026-12-09), the mob keeps its
    ///   carrot and round coal smile (New_Snow_Eyes.asset, on a part named Snow_Eyes that is off on Halloween).
    /// - The pieces it breaks into (user, 2026-12-25: "Broken snow pieces") are the new ball itself cut in 7, violet inside,
    ///   each in the old piece's place (Scripts/pumpkin_snow/pieces.py); their boxes are fitted as the old ones were. A
    ///   cracked one, not broken yet, had no face at all: now it has a hurt, crazy or dizzy one with the cracks through it
    ///   (New_Snow_Crack_Faces.asset, on a part named Snow_Crack_Face that is off on Halloween). The snowman boss's pieces
    ///   are menu 33's (New Snowman Boss), the snow candle's are menu 34's (New Snow Props).
    /// </summary>
    public static class ThemeNewSnowPumpkinsMenu
    {
        private const string Tag = "[New Snow Pumpkins]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/32 New Snow Pumpkins";
        public const string Note = "New Snow Pumpkins";
        private const string Was = Note + "; was ";
        private const string Models = ChristmasThemeSetup.ModelsFolder + "/Snowballs";
        private const string ModelPath = Models + "/New_Snow_Pumpkins.fbx";
        private const string FacesPath = Models + "/New_Snow_Faces.asset";
        private const string EyesPath = Models + "/New_Snow_Eyes.asset";
        private const string CracksPath = Models + "/New_Snow_Crack_Faces.asset";
        private const string MobPath = Models + "/New_Pumpkin_Mob_Snow.asset";
        private const string TexturePath = "Assets/Themes/Christmas/Textures/Snowballs/Snow_Pumpkins.png";
        private const string MaterialPath = ChristmasThemeSetup.MaterialsFolder + "/Snow_Pumpkins_Mat.mat";
        private const string FaceMaterialPath = ChristmasThemeSetup.MaterialsFolder + "/Snow_Face_Mat.mat";
        private const string OldFolder = ChristmasThemeSetup.ModelsFolder + "/";
        private const string OldBodies = OldFolder + "Faces/Faceless_Snowballs.asset";
        private const string OldPatches = OldFolder + "Faces/Snow_Face_Patches.asset";
        private const string OldMob = OldFolder + "Pumpkin_Mob_Snow.asset";
        private const string FaceName = "Snow_Face", EyesName = "Snow_Eyes", CrackName = "Snow_Crack_Face";

        // What the old snowball meshes are called in the rows' notes ("Snowballs: <this>") -> the new mesh.
        private static readonly Dictionary<string, string> NewOf = new()
        {
            ["pumpkin_0"] = "Snow_Ball", ["pumpkin_evil"] = "Snow_Ball", ["pumpkin_bowling_enemy"] = "Snow_Bowling",
            ["pumpkin_fat_upper"] = "Snow_Fat_Upper", ["pumpkin_fat_below"] = "Snow_Fat_Below", ["Pumpkin_Mob"] = "Pumpkin_Mob",
        };

        // The pieces: "pumpkin_evil_0_drop_cell", ".001" ... ".006" and "pumpkin_0_cell.001" ... ".007" -> the new ball's 7.
        private const string EvilPiece = "pumpkin_evil_0_drop_cell", BallPiece = "pumpkin_0_cell";
        private static readonly string[] OldPieces = { OldFolder + "Snow_Chunks_Evil.fbx", OldFolder + "Snow_Chunks_Face.fbx" };
        // The snowman boss's pieces go with him (33 New Snowman Boss), the candle's with it (34 New Snow Props).
        private const string BossDrop = "Pumpkin_BOSS_Drop";
        private static readonly string[] NotMine = { BossDrop, "Pumpkin_Candle" };

        // The cracked ones (7 pieces still together): where, which part holds the pieces, whose face.
        private static readonly (string prefab, string part, string shape)[] Cracked =
        {
            ("Assets/Prefabs/Items/Broken_Stuffs/pumpkin_evil_crack.prefab", "", "Snow_Evil_Crack"),
            ("Assets/Prefabs/Items/Broken_Stuffs/pumpkin_00_crack.prefab", "", "Snow_Ball_Crack"),
            ("Assets/Prefabs/Items/Breakable/StartGamePumpkin.prefab", "pumpkin_Start/Jiggle/pumpkin_0_crack", "Snow_Ball_Crack"),
        };

        // The sheet's drawings (4 x 4, from the top left): the funny ones Random Face picks from (menu 22's list), the moods.
        internal static readonly int[] Funny = { 0, 1, 2, 3, 4, 5, 6, 7, 14, 15 }, FunnyEyes = { 0, 1, 5, 6, 7, 15 };
        internal const int Fight = 8, Laugh = 4;
        private const int Hurt = 9, Tired = 10, Scared = 12, Dizzy = 13, LaughEyes = 15;
        private static readonly int[] CrackedFaces = { Hurt, 11, Dizzy }; // (11: the crazy grin)
        private const int Grid = 4;
        // The eyes window: where a drawing's eyes end (share of the cell, from its top) and how much of the cell it shows.
        private static readonly float[] EyesEnd = { .625f, .490f, .545f, .580f, .500f, .592f, .582f, .602f, .5555f, .612f, .4915f, .575f, .6045f, .600f, .520f, .582f };
        private const float EyesHigh = 0.44f;

        [MenuItem(MenuPath, false, 76)]
        private static void Menu() => Build();

        [MenuItem(MenuPath + " Off", false, 77)]
        private static void OffMenu() => Off();

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new snowballs on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + "\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var models = Import(ModelPath, "export_snow_pumpkins.py");
            var paint = Paint(TexturePath, MaterialPath);
            var skin = AssetDatabase.LoadAssetAtPath<Material>(FaceMaterialPath);
            if (skin == null) return Log("no " + FaceMaterialPath + ": run 22 Snowball Faces first.");
            models["Pumpkin_Mob"] = Mob(models, report);

            var faces = Faces(FacesPath, models, new[] { "Snow_Ball", "Snow_Bowling" }, false);
            var eyes = Faces(EyesPath, models, new[] { "Snow_Fat", "Snow_Mob" }, true);
            var cracks = Faces(CracksPath, models, new[] { "Snow_Evil_Crack", "Snow_Ball_Crack" }, false, CrackedFaces);
            report.Append(FaceWorkshopMenu.BakeShapes());

            var boxes = Boxes(pack, r => models[PieceOf(OldName(r))], OnPiece);
            int bodies = Swap(pack, r => NewMesh(r, models) ?? (Object)(IsMaterialRow(r) ? paint : null), boxes, true, report);
            var dressed = Dress(pack, faces, eyes, skin, paint, report) + Crack(pack, cracks, skin, report);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {bodies} rows on the new snowballs, {dressed} new rows, note '{Note}' (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            foreach (var m in models.Values.Distinct().OrderBy(m => m.name)) report.AppendLine($"  {m.name}: {m.triangles.Length / 3} triangles");
            return Log(report.ToString());
        }

        /// <summary>The smooth snowballs of before, with their faces. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + " off:\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var old = AssetDatabase.LoadAllAssetsAtPath(OldBodies).OfType<Mesh>().ToList();
            var mob = AssetDatabase.LoadAssetAtPath<Mesh>(OldMob);
            var evil = AssetDatabase.LoadAssetAtPath<Mesh>(OldBodies); // the file's main mesh carries the file's name
            var palette = AssetDatabase.LoadAssetAtPath<Material>(ChristmasThemeSetup.PaletteMatPath);
            var pieces = OldPieces.SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Mesh>().ToDictionary(m => m.name);
            Mesh OldMesh(ThemeSwap r) => r.themeObject is not Mesh || !Mine(r) ? null : OldName(r) switch
            {
                // (Three pieces of each ball had a bit of the coal face: menu 22 took it off.)
                var name when PieceOf(name) != null && !r.note.Contains("faceless") => pieces[name],
                "Pumpkin_Mob" => mob,
                "pumpkin_evil" => evil,
                var name => old.FirstOrDefault(m => m.name == name && m != evil),
            };
            int bodies = Swap(pack, r => OldMesh(r) ?? (Object)(Mine(r) && r.themeObject is Material ? palette : null), Boxes(pack, r => pieces[OldName(r)], OnPiece), false, report);
            // The parts this menu made go, with their rows; the faces get their old patches back.
            var made = pack.swaps.Where(r => r.note != null && r.note.StartsWith(Note + ":")).ToList();
            var paths = made.Select(r => AssetDatabase.GetAssetPath(r.asset)).Distinct().ToList();
            int rows = ThemeMenu.RemoveRows(pack, made);
            foreach (var path in paths)
                Edit(path, root =>
                {
                    var parts = root.GetComponentsInChildren<Transform>(true).Where(t => t.name is EyesName or CrackName && !Inherited(t)).ToList();
                    foreach (var t in parts) Object.DestroyImmediate(t.gameObject);
                    return parts.Count > 0;
                });
            var patches = AssetDatabase.LoadAllAssetsAtPath(OldPatches).OfType<Mesh>().ToList();
            int faces = 0;
            foreach (var path in Wearing(pack))
                Edit(path, root =>
                {
                    bool changed = false;
                    foreach (var row in Bodies(pack, path))
                    {
                        var face = ThemeMenu.FindPart(root.transform, row.path)?.Find(FaceName);
                        if (face == null || Inherited(face)) continue;
                        var own = OldFaces(patches, OldNameIn(row.note));
                        if (own == null) { report.AppendLine($"  {path}: no old faces for {row.note}"); continue; }
                        if (face.TryGetComponent<SnowMood>(out var mood)) { Object.DestroyImmediate(mood); changed = true; }
                        changed |= Put(face.gameObject, own);
                        faces++;
                    }
                    return changed;
                });
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {bodies} rows back on the smooth snowballs, {rows} rows taken out, {faces} faces back (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        // ---------------------------------------------------------------- models and paint

        /// <summary>A model file's meshes, by name (only meshes: no materials, rig or clips).</summary>
        internal static Dictionary<string, Mesh> Import(string path, string maker)
        {
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer) throw new InvalidOperationException("no " + path + " (" + maker + " makes it)");
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importAnimation || !importer.isReadable ||
                importer.importTangents != ModelImporterTangents.None || importer.animationType != ModelImporterAnimationType.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importTangents = ModelImporterTangents.None;
                importer.importBlendShapes = false;
                importer.importCameras = importer.importLights = false;
                importer.isReadable = true; // (the pieces a whacked head breaks into, and this menu, read them)
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name);
        }

        /// <summary>The material of a small picture that is only colours.</summary>
        internal static Material Paint(string texture, string material)
        {
            AssetDatabase.ImportAsset(texture);
            if (AssetImporter.GetAtPath(texture) is TextureImporter t && (t.mipmapEnabled || t.wrapMode != TextureWrapMode.Clamp || t.textureCompression != TextureImporterCompression.Uncompressed))
            {
                // Only colours: no mip maps (they'd mix the bands), no compression (64 px).
                t.mipmapEnabled = false;
                t.wrapMode = TextureWrapMode.Clamp;
                t.textureCompression = TextureImporterCompression.Uncompressed;
                t.alphaSource = TextureImporterAlphaSource.None;
                t.SaveAndReimport();
            }
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(material);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(shader), material);
            mat.shader = shader;
            mat.SetTexture("_BaseMap", picture);
            mat.SetTexture("_MainTex", picture);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.12f);
            // A hint of its own light, so the facets don't drown in the dark rooms; the fat one's anger turns it red.
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetTexture("_EmissionMap", picture);
            mat.SetColor("_EmissionColor", new Color(0.07f, 0.07f, 0.09f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>The whack mob: the skeleton of the old Christmas mesh, the new head on the head bone, its coal smile on the jaw.</summary>
        private static Mesh Mob(Dictionary<string, Mesh> models, StringBuilder report)
        {
            var from = AssetDatabase.LoadAssetAtPath<Mesh>(OldMob);
            var bones = AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasThemeSetup.MobModel).GetComponentInChildren<SkinnedMeshRenderer>(true).bones;
            int head = Array.FindIndex(bones, b => b != null && b.name == "head"), jaw = Array.FindIndex(bones, b => b != null && b.name == "Jaw");
            if (from == null || from.subMeshCount < 2 || head < 0 || jaw < 0) throw new InvalidOperationException("the whack mob's Christmas mesh isn't as expected: " + OldMob);
            Vector3[] v = from.vertices, n = from.normals;
            var t = from.tangents;
            var uv = from.uv;
            var w = from.boneWeights;
            var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var U = new List<Vector2>(); var W = new List<BoneWeight>();
            var place = new Dictionary<int, int>();
            var body = new List<int>();
            foreach (int i in from.GetTriangles(0))
            {
                if (!place.TryGetValue(i, out int k))
                {
                    place[i] = k = V.Count;
                    V.Add(v[i]); N.Add(n[i]); T.Add(t.Length == v.Length ? t[i] : new Vector4(1, 0, 0, 1)); U.Add(uv[i]); W.Add(w[i]);
                }
                body.Add(k);
            }
            var snow = new List<int>();
            foreach (var (name, bone) in new[] { ("Snow_Mob_Head", head), ("Snow_Mob_Mouth", jaw) })
            {
                var m = models[name];
                int at = V.Count;
                V.AddRange(m.vertices); N.AddRange(m.normals); U.AddRange(m.uv);
                for (int i = 0; i < m.vertexCount; i++) { T.Add(new Vector4(1, 0, 0, 1)); W.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f }); }
                snow.AddRange(m.triangles.Select(i => at + i));
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MobPath);
            bool create = mesh == null;
            if (create) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "Pumpkin_Mob";
            mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetTangents(T); mesh.SetUVs(0, U);
            mesh.boneWeights = W.ToArray();
            mesh.bindposes = from.bindposes;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(body, 0);
            mesh.SetTriangles(snow, 1);
            mesh.RecalculateBounds();
            if (create) AssetDatabase.CreateAsset(mesh, MobPath);
            mesh.name = "Pumpkin_Mob"; // (a new file gives it the file's name)
            EditorUtility.SetDirty(mesh);
            report.AppendLine($"  mob: {mesh.vertexCount} points (was {from.vertexCount}), {body.Count / 3} + {snow.Count / 3} triangles");
            return mesh;
        }

        /// <summary>Each shape's patch once per drawing: the same points, the UVs on that cell of the sheet.</summary>
        private static Dictionary<string, Mesh[]> Faces(string path, Dictionary<string, Mesh> models, string[] shapes, bool eyes, int[] cells = null)
        {
            cells ??= Enumerable.Range(0, Grid * Grid).ToArray();
            var made = new List<Mesh>();
            foreach (var shape in shapes)
                foreach (int cell in cells)
                    made.Add(Patch(models[shape + "_Face"], cell, eyes, $"{shape}_{(eyes ? "Eyes" : "Face")}_{cell}"));
            var saved = ThemeSnowFacesMenu.SaveMeshes(path, made);
            return shapes.Select((s, i) => (s, saved.Skip(i * cells.Length).Take(cells.Length).ToArray())).ToDictionary(x => x.s, x => x.Item2);
        }

        internal static Mesh Patch(Mesh from, int cell, bool eyes, string name)
        {
            var mesh = new Mesh { name = name };
            var uv = from.uv;
            mesh.vertices = from.vertices;
            mesh.normals = from.normals;
            int col = cell % Grid, row = cell / Grid;
            mesh.uv = uv.Select(p => new Vector2((col + p.x) / Grid, (Grid - 1 - row + (eyes ? 1f - EyesEnd[cell] + p.y * EyesHigh : p.y)) / Grid)).ToArray();
            var tris = from.triangles;
            // The eyes window cuts two drawings' extras in half (the angry one's sweat drop, the hurt one's spark): those corners go.
            bool Gone(Vector2 p) => eyes && (cell == Fight ? p.x > 0.722f && p.y < 0.125f : cell == Hurt && p.x < 0.318f && p.y < 0.225f);
            var kept = new List<int>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                if (Gone((uv[tris[i]] + uv[tris[i + 1]] + uv[tris[i + 2]]) / 3f)) continue;
                kept.Add(tris[i]); kept.Add(tris[i + 1]); kept.Add(tris[i + 2]);
            }
            mesh.SetTriangles(kept, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------------------------------------------------------- rows

        private static bool Mine(ThemeSwap r) => r.note != null && r.note.StartsWith(Was);

        // "Snowballs: pumpkin_evil; Snowball Faces: faceless" -> pumpkin_evil
        internal static string OldNameIn(string note)
        {
            const string mark = "Snowballs: ";
            int at = note == null ? -1 : note.IndexOf(mark, StringComparison.Ordinal);
            if (at < 0) return null;
            string rest = note[(at + mark.Length)..];
            int end = rest.IndexOf(';');
            return end < 0 ? rest : rest[..end];
        }

        private static string OldName(ThemeSwap r) => OldNameIn(r.note);

        private static bool OnSnowball(ThemeSwap r) => r.asset is GameObject && OldName(r) is { } name && NewOf.ContainsKey(name);

        // "pumpkin_evil_0_drop_cell.001" -> "Snow_Evil_Piece_2"; null: not a piece.
        private static string PieceOf(string old)
        {
            if (old == null) return null;
            int dot = old.LastIndexOf('.');
            int number = dot > 0 && int.TryParse(old[(dot + 1)..], out int n) ? n : 0;
            return (dot > 0 ? old[..dot] : old) switch
            {
                EvilPiece => "Snow_Evil_Piece_" + (number + 1),
                BallPiece when number > 0 => "Snow_Ball_Piece_" + number,
                _ => null,
            };
        }

        private static bool OnPiece(ThemeSwap r) => r.asset is GameObject && PieceOf(OldName(r)) != null && !NotMine.Contains(r.asset.name);

        /// <summary>The snowman boss's pieces: the new ball's, or the smooth ones again (33 New Snowman Boss).</summary>
        internal static int BossPieces(ThemePack pack, bool toNew, StringBuilder report)
        {
            var paint = AssetDatabase.LoadAssetAtPath<Material>(toNew ? MaterialPath : ChristmasThemeSetup.PaletteMatPath);
            var meshes = (toNew ? new[] { ModelPath } : OldPieces).SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Mesh>().ToDictionary(m => m.name);
            var bare = AssetDatabase.LoadAllAssetsAtPath(OldBodies).OfType<Mesh>().ToList(); // three of the smooth ones lost a bit of coal face (menu 22)
            bool Boss(ThemeSwap r) => r.asset is GameObject && r.asset.name == BossDrop && PieceOf(OldName(r)) != null;
            Mesh Piece(ThemeSwap r) => toNew ? meshes[PieceOf(OldName(r))] : r.note.Contains("faceless") ? bare.First(m => m.name == OldName(r)) : meshes[OldName(r)];
            return Swap(pack, r => !Boss(r) ? null : r.themeObject is Mesh ? Piece(r) : r.themeObject is Material && (toNew || Mine(r)) ? paint : null,
                Boxes(pack, r => meshes[toNew ? PieceOf(OldName(r)) : OldName(r)], Boss), toNew, report);
        }

        private static Mesh NewMesh(ThemeSwap r, Dictionary<string, Mesh> models) => r.property != "m_Mesh" || r.themeObject is not Mesh ? null :
            OnSnowball(r) ? models[NewOf[OldName(r)]] : OnPiece(r) ? models[PieceOf(OldName(r))] : null;

        /// <summary>
        /// The pieces' box colliders on other pieces: as much bigger than the piece as the pumpkin's box is than the pumpkin's
        /// piece (the rule of the Snowballs menu), so they still rest on the floor.
        /// </summary>
        internal static Func<ThemeSwap, float?> Boxes(ThemePack pack, Func<ThemeSwap, Mesh> now, Func<ThemeSwap, bool> mine)
        {
            var pumpkins = pack.swaps.Where(r => r.property == "m_Mesh" && r.halloweenObject is Mesh && mine(r)).ToDictionary(r => (r.asset, r.path), r => ((Mesh)r.halloweenObject).bounds);
            return r =>
            {
                if (r.component != "BoxCollider" || r.kind != ThemeValueKind.Float || !mine(r)) return null;
                Bounds pumpkin = pumpkins[(r.asset, r.path)], snow = now(r).bounds;
                int axis = r.property[^1] - 'x';
                return r.property.StartsWith("m_Center.") ? snow.center[axis] + (r.halloweenFloat - pumpkin.center[axis])
                    : Mathf.Max(snow.size[axis] + (r.halloweenFloat - pumpkin.size[axis]), 0.01f);
            };
        }

        private static bool IsMaterialRow(ThemeSwap r) => (OnSnowball(r) || OnPiece(r)) && r.themeObject is Material m &&
            (AssetDatabase.GetAssetPath(m) == ChristmasThemeSetup.PaletteMatPath || AssetDatabase.GetAssetPath(m) == MaterialPath);

        /// <summary>
        /// Rows get another theme value. With the theme on, Halloween goes back on those parts first: the old snowball would
        /// be taken for their Halloween look otherwise.
        /// </summary>
        internal static int Swap(ThemePack pack, Func<ThemeSwap, Object> wanted, Func<ThemeSwap, float?> number, bool toNew, StringBuilder report, string was = Was)
        {
            var plan = pack.swaps.Select(r => (r, to: wanted(r), size: number(r)))
                .Where(x => (x.to != null && x.to != x.r.themeObject) || (x.size != null && x.size.Value != x.r.themeFloat)).ToList();
            if (plan.Count == 0) return 0;
            var rows = plan.Select(x => x.r).ToList();
            bool on = ThemeMenu.Current == pack.themeName;
            if (on) ThemeMenu.Apply(pack, false, rows);
            foreach (var (r, to, size) in plan)
            {
                if (size != null) r.themeFloat = size.Value;
                else r.themeObject = to;
                if (toNew != (r.note != null && r.note.StartsWith(was))) r.note = toNew ? was + r.note : r.note[was.Length..];
            }
            EditorUtility.SetDirty(pack);
            if (on) report.AppendLine("  " + ThemeMenu.Apply(pack, true, rows).Trim().Replace("\n", "\n  "));
            return rows.Count;
        }

        // ---------------------------------------------------------------- faces on the prefabs

        private static List<ThemeSwap> Bodies(ThemePack pack, string path) =>
            pack.swaps.Where(r => r.themeObject is Mesh && OnSnowball(r) && AssetDatabase.GetAssetPath(r.asset) == path).ToList();

        // Every prefab with a snowball, a source before the ones made from it.
        private static List<string> Wearing(ThemePack pack) =>
            pack.swaps.Where(r => r.themeObject is Mesh && OnSnowball(r)).Select(r => AssetDatabase.GetAssetPath(r.asset)).Distinct()
                .OrderBy(p => AssetDatabase.GetDependencies(p, true).Count(d => d != p && d.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))).ToList();

        private static int Dress(ThemePack pack, Dictionary<string, Mesh[]> faces, Dictionary<string, Mesh[]> eyes, Material skin, Material paint, StringBuilder report)
        {
            int swapped = 0, moods = 0, madeEyes = 0, rows = 0;
            foreach (var path in Wearing(pack))
            {
                var specs = new List<ThemeSwap>();
                Edit(path, root =>
                {
                    bool changed = false;
                    foreach (var row in Bodies(pack, path))
                    {
                        string kind = NewOf[OldName(row)];
                        if (kind == "Snow_Fat_Below") continue;
                        var part = ThemeMenu.FindPart(root.transform, row.path);
                        if (part == null) { report.AppendLine($"  {path}: no part {row.path}"); continue; }
                        // The whack machine's rainbow and time heads had the pumpkin's picture in colours of their own: the new
                        // picture instead (WhackHead tints the rainbow one), or the ball comes out chequered.
                        if (kind == "Snow_Ball" && part.TryGetComponent<MeshRenderer>(out var skinned) && skinned.sharedMaterial != null && skinned.sharedMaterial.name.StartsWith("Whack_Pumpkin_"))
                            specs.Add(new ThemeSwap { path = row.path, component = "Renderer", property = "m_Materials.Array.data[0]", kind = ThemeValueKind.Object, themeObject = paint, note = Note + ": whack head paint" });
                        if (kind is "Snow_Fat_Upper" or "Pumpkin_Mob")
                        {
                            bool mob = kind == "Pumpkin_Mob";
                            var set = eyes[mob ? "Snow_Mob" : "Snow_Fat"];
                            var holder = part;
                            if (mob) holder = part.GetComponent<SkinnedMeshRenderer>().bones.First(b => b != null && b.name == "head");
                            var on = holder.Find(EyesName);
                            if (on == null)
                            {
                                var go = new GameObject(EyesName) { layer = holder.gameObject.layer };
                                go.transform.SetParent(holder, false);
                                go.SetActive(false); // Halloween's value (the row records it)
                                on = go.transform;
                                changed = true;
                                madeEyes++;
                                if (mob) Hang(on, part.GetComponent<SkinnedMeshRenderer>(), holder);
                            }
                            changed |= Put(on.gameObject, FunnyEyes.Select(c => set[c]).ToArray(), skin, true);
                            changed |= Mood(on.gameObject, set, LaughEyes);
                            moods++;
                            specs.Add(new ThemeSwap { path = ThemeMenu.PathOf(on, root.transform), component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note + ": eyes on" });
                            continue;
                        }
                        var face = part.Find(FaceName);
                        if (face == null) { if (!path.Contains("Whack")) report.AppendLine($"  {path}: {row.path} has no {FaceName} (menu 22 makes it)"); continue; }
                        if (Inherited(face)) continue;
                        changed |= Put(face.gameObject, Funny.Select(c => faces[kind][c]).ToArray());
                        swapped++;
                        if (HasMoods(root)) { changed |= Mood(face.gameObject, faces[kind], Laugh); moods++; }
                    }
                    return changed;
                });
                if (specs.Count > 0) rows += ThemeMenu.SetRows(pack, path, specs).Count;
            }
            report.AppendLine($"  faces: {swapped} on the new shapes, {madeEyes} pairs of eyes made, {moods} change with their mood.");
            return rows;
        }

        /// <summary>The cracked ones' face, with the cracks through it. Good and bad pumpkins crack into the same prefab: nothing tells them apart.</summary>
        private static int Crack(ThemePack pack, Dictionary<string, Mesh[]> faces, Material skin, StringBuilder report)
        {
            int made = 0, rows = 0;
            foreach (var (path, holder, shape) in Cracked)
            {
                var specs = new List<ThemeSwap>();
                Edit(path, root =>
                {
                    var part = ThemeMenu.FindPart(root.transform, holder);
                    if (part == null) { report.AppendLine($"  {path}: no part {holder}"); return false; }
                    bool changed = false;
                    var face = part.Find(CrackName);
                    if (face == null)
                    {
                        var go = new GameObject(CrackName) { layer = part.gameObject.layer };
                        go.transform.SetParent(part, false);
                        go.SetActive(false); // Halloween's value (the row records it)
                        face = go.transform;
                        changed = true;
                        made++;
                    }
                    changed |= Put(face.gameObject, faces[shape], skin, true);
                    specs.Add(new ThemeSwap { path = ThemeMenu.PathOf(face, root.transform), component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note + ": cracked face on" });
                    return changed;
                });
                // Pumpkin_00's crack has two pieces nudged a little (one is bigger, too): back in line, or the face sinks into them.
                if (path.EndsWith("pumpkin_00_crack.prefab"))
                {
                    void Line(string part, string property, Vector3 at)
                    {
                        for (int a = 0; a < 3; a++)
                            specs.Add(new ThemeSwap { path = part, component = "Transform", property = property + "." + "xyz"[a], kind = ThemeValueKind.Float, themeFloat = at[a], note = Note + ": pieces in line" });
                    }
                    Line("pumpkin_0_cell.001", "m_LocalPosition", new Vector3(0.08190044f, 0.21345526f, 0.19040212f));
                    Line("pumpkin_0_cell.001", "m_LocalScale", Vector3.one);
                    Line("pumpkin_0_cell.002", "m_LocalPosition", new Vector3(-0.061563645f, 0.3665843f, 0.009469632f));
                }
                if (specs.Count > 0) rows += ThemeMenu.SetRows(pack, path, specs).Count;
            }
            report.AppendLine($"  cracked faces: {Cracked.Length}, {made} made.");
            return rows;
        }

        // Not on the room pumpkins 3, 5, 7 and their bad twins (nothing may tell them apart), nor on heads and skulls that do nothing.
        private static bool HasMoods(GameObject root) =>
            root.GetComponent<PlayGround.RunAwayPumpkin>() || root.GetComponent<PlayGround.LaughingPumpkin>() || root.GetComponent<BowlingPumpkin>() ||
            root.GetComponent<BugPumpkin>() || root.GetComponentInChildren<Combat.EnemyHitDamage>(true);

        // The eyes hang on the head bone but keep the mesh's own place.
        internal static void Hang(Transform eyes, SkinnedMeshRenderer skin, Transform bone)
        {
            var bind = skin.sharedMesh.bindposes[Array.IndexOf(skin.bones, bone)];
            eyes.localPosition = bind.GetColumn(3);
            eyes.localRotation = bind.rotation;
            eyes.localScale = bind.lossyScale;
        }

        internal static bool Put(GameObject face, Mesh[] meshes, Material skin = null, bool gameOnly = false)
        {
            bool changed = false;
            if (!face.TryGetComponent<MeshFilter>(out var filter)) { filter = face.AddComponent<MeshFilter>(); changed = true; }
            if (skin != null)
            {
                if (!face.TryGetComponent<MeshRenderer>(out var renderer)) { renderer = face.AddComponent<MeshRenderer>(); changed = true; }
                if (renderer.sharedMaterial != skin) { renderer.sharedMaterial = skin; changed = true; }
                if (renderer.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) { renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; changed = true; }
            }
            if (!face.TryGetComponent<RandomFace>(out var random)) { random = face.AddComponent<RandomFace>(); random.gameFacesOnly = gameOnly; changed = true; }
            if (filter.sharedMesh != meshes[0]) { filter.sharedMesh = meshes[0]; changed = true; }
            if (!random.faces.SequenceEqual(meshes)) { random.faces = meshes; changed = true; }
            return changed;
        }

        internal static bool Mood(GameObject face, Mesh[] all, int laugh)
        {
            bool changed = !face.TryGetComponent<SnowMood>(out var mood);
            if (changed) mood = face.AddComponent<SnowMood>();
            var want = new[] { all[laugh], all[Fight], all[Hurt], all[Tired], all[Scared], all[Dizzy] };
            if (want.SequenceEqual(new[] { mood.laugh, mood.fight, mood.hurt, mood.tired, mood.scared, mood.dizzy })) return changed;
            (mood.laugh, mood.fight, mood.hurt, mood.tired, mood.scared, mood.dizzy) = (want[0], want[1], want[2], want[3], want[4], want[5]);
            return true;
        }

        // Menu 22's ten funny faces of one old snowball (its first patch carries the file's name).
        private static Mesh[] OldFaces(List<Mesh> patches, string body)
        {
            var found = Funny.Select(c => patches.FirstOrDefault(m => m.name == $"{body}_Face_{c}")).ToArray();
            for (int i = 0; i < found.Length; i++)
                if (found[i] == null) found[i] = AssetDatabase.LoadAssetAtPath<Mesh>(OldPatches);
            return found.Distinct().Count() == found.Length ? found : null;
        }

        internal static bool Inherited(Transform t) => PrefabUtility.IsPartOfPrefabInstance(t.gameObject) && !PrefabUtility.IsAddedGameObjectOverride(t.gameObject);

        internal static void Edit(string path, Func<GameObject, bool> change)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { if (change(root)) PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
