using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Bonus;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 34 New Snow Props (user, 2026-12-25: "continue with the rest of the x-mas
    /// set"): everything else made of snow becomes faceted like the new snowballs, the same size and in the same place. Safe
    /// to run again, on either theme; run it again after a new export, or after an older Christmas menu that puts snowballs
    /// on things. "34 New Snow Props Off" gives the old ones back.
    ///
    /// Models/Snowballs/New_Snow_Props.fbx and Textures/Snowballs/Snow_Props.png (64 px, colours only) come from the user's
    /// own Blender file (Tools/Art/Reskin/429_Reskin.blend, saved; Scripts/snow_props/export_snow_props.py).
    /// - The plain snowballs (on the tree, growing, thrown, in the candy basket, the secret giant one, the opening battle's),
    ///   the tree's boulder, the candle bowl, the music player, Santa's sack, and the pieces each breaks into: their theme
    ///   rows get the new mesh and material, the pieces' boxes are fitted as before. The boxing Snowman (Pumpkin_Man) keeps
    ///   his own plain balls (user, 2026-12-25: "leave pumpkin man").
    /// - The music player's face is one of the user's drawings (Random Face), and changes when it is hit (Snow Mood).
    /// - The rooftop's giant (Pumpkin_Boss) gets a new head: gold crown, ice horns, a grin full of icicles and the drawn
    ///   angry eyes (New_Pumpkin_Giant_Snow.asset); his skeleton and barrel keep their shape.
    /// - The bonus stages are Christmas only, so these are changed in their prefabs: the Winter Range's snowball, the snowball
    ///   to bowl with, and the Snowman Bridge's host with his rocket fist: the snowman boss's new look on the old, thin body, without feet
    ///   (Models/New_Bridge_Snowman_Parts.fbx), so his arms still fit; his face follows what he does (Snow Bridge Face).
    /// </summary>
    public static class ThemeNewSnowPropsMenu
    {
        private const string Tag = "[New Snow Props]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/34 New Snow Props";
        public const string Note = "New Snow Props";
        private const string Was = Note + "; was ";
        private const string Models = ChristmasThemeSetup.ModelsFolder + "/";
        private const string ModelPath = Models + "Snowballs/New_Snow_Props.fbx";
        private const string FacesPath = Models + "Snowballs/New_Snow_Prop_Faces.asset";
        private const string GiantPath = Models + "Snowballs/New_Pumpkin_Giant_Snow.asset";
        private const string BridgePath = Models + "New_Bridge_Snowman_Parts.fbx";
        private const string BridgeFacesPath = Models + "Faces/New_Bridge_Snowman_Faces.asset";
        private const string OldBridge = Models + "Snowman_Boss_Parts.fbx";
        private const string TexturePath = "Assets/Themes/Christmas/Textures/Snowballs/Snow_Props.png";
        private const string MaterialPath = ChristmasThemeSetup.MaterialsFolder + "/Snow_Props_Mat.mat";
        private const string FaceMaterialPath = ChristmasThemeSetup.MaterialsFolder + "/Snow_Face_Mat.mat";
        private const string OldBare = Models + "Faces/Faceless_Snowballs.asset", OldFacePieces = Models + "Snow_Chunks_Face.fbx";
        private const string GiantPrefab = "Assets/Prefabs/Enemies/Pumpkin_Boss.prefab", GiantBody = "Pumpkin_Boss";
        private const string FaceName = "Snow_Face", EyesName = "Snow_Eyes";
        private const string Music = "pumpkin_music_player", Candle = "Pumpkin_Candle", CandlePiece = "pumpkin_0_cell";
        private const string Skipped = "Pumpkin_Man";

        // What the rows' notes call the old things ("Snowballs: <this>") -> the new mesh, and where the old one is.
        private static readonly Dictionary<string, (string now, string file)> Whole = new()
        {
            ["pumpkin_1"] = ("Snow_Plain", "Snowball_Plain.fbx"), ["snowball"] = ("Snow_Plain", "Snowball_Plain.fbx"),
            ["Stone_Pumpkin"] = ("Snow_Boulder", "Snow_Boulder.fbx"), ["pumpkin_2"] = ("Snow_Candle_Bowl", "Snow_Candle_Bowl.fbx"),
            [Music] = ("Snow_Music_Player", "Snow_Music_Player.fbx"), ["pumpkin_bag"] = ("Snow_Sack", "Santa_Sack.fbx"),
            ["Pumpkin_Boss"] = (GiantBody, "Pumpkin_Giant_Snow.asset"),
        };
        // The pieces: "pumpkin_bag_cell", ".001" ... -> number 1, 2 ...
        private static readonly Dictionary<string, (string now, string file)> Pieces = new()
        {
            ["pumpkin_1_Drop_cell"] = ("Snow_Plain_Piece_", "Snow_Chunks_Plain.fbx"), ["Stone_Pumpkin_2_cell"] = ("Snow_Boulder_Piece_", "Snow_Boulder_Chunks.fbx"),
            [Music + "_cell"] = ("Snow_Music_Piece_", "Snow_Music_Player_Chunks.fbx"), ["pumpkin_bag_cell"] = ("Snow_Sack_Piece_", "Santa_Sack_Chunks.fbx"),
        };
        // The bowl's three pieces: the old ones lay beside the bowl; cut from the bowl itself they need places of their own
        // (model.py says where: inside pumpkin_0_drop).
        private static readonly (int cell, string now, Vector3 at)[] CandlePieces =
        {
            (4, "Snow_Candle_Piece_1", new Vector3(-0.0835f, -0.1832f, 0.0880f)), (5, "Snow_Candle_Piece_2", new Vector3(-0.1235f, -0.0607f, 0.0391f)),
            (7, "Snow_Candle_Piece_3", new Vector3(-0.0955f, -0.1530f, -0.1271f)),
        };

        // The bonus stages' own things: prefab, part (null: the root), new mesh, old file and mesh.
        private static readonly (string prefab, string now, string file, string old)[] Direct =
        {
            ("Assets/Prefabs/Bonus/Slime_Field/Range_Snowball.prefab", "Snow_Plain", Models + "Snowball_Plain.fbx", "pumpkin_1"),
            ("Assets/Prefabs/Bowling/Snowball_Bowling_Ball.prefab", "Snow_Round", OldBare, "pumpkin_bowling_enemy"),
        };
        private const string FistPrefab = "Assets/Prefabs/Bonus/Snowman_Rocket_Fist.prefab", FistMesh = "Snowman_Fist.R";
        private const string BridgePrefab = "Assets/Prefabs/Bonus/Snowman_Bridge.prefab", BridgeModel = "Snowman Host/Body/Snowman";
        private static readonly string[] CoalFace = { "Snowman_Eyes", "Snowman_Brows", "Snowman_Mouth" };

        [MenuItem(MenuPath, false, 80)]
        private static void Menu() => Build();

        [MenuItem(MenuPath + " Off", false, 81)]
        private static void OffMenu() => Off();

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new things on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var skin = AssetDatabase.LoadAssetAtPath<Material>(FaceMaterialPath);
            if (skin == null) return Log("no " + FaceMaterialPath + ": run 22 Snowball Faces first.");
            var report = new StringBuilder(Tag + "\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var models = ThemeNewSnowPumpkinsMenu.Import(ModelPath, "export_snow_props.py");
            var paint = ThemeNewSnowPumpkinsMenu.Paint(TexturePath, MaterialPath);
            models[GiantBody] = Giant(models, report);
            var faces = Enumerable.Range(0, 16).Select(c => ThemeNewSnowPumpkinsMenu.Patch(models["Snow_Music_Player_Face"], c, false, "Snow_Music_Player_Face_" + c)).ToList();
            faces.Add(ThemeNewSnowPumpkinsMenu.Patch(models["Snow_Giant_Eyes"], ThemeNewSnowPumpkinsMenu.Fight, true, "Snow_Giant_Eyes_" + ThemeNewSnowPumpkinsMenu.Fight));
            faces = ThemeSnowFacesMenu.SaveMeshes(FacesPath, faces);

            int bodies = ThemeNewSnowPumpkinsMenu.Swap(pack, r => !Mine(r) ? null : r.themeObject is Mesh ? models[NewName(r)] : IsPaint(r) ? paint : null,
                ThemeNewSnowPumpkinsMenu.Boxes(pack, r => models[NewName(r)], IsPiece), true, report, Was);
            int rows = CandlePlaces(pack) + Faces(pack, faces.Take(16).ToArray(), skin, report) + GiantEyes(pack, faces[16], skin, report);
            Bonus(models, paint, report);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {bodies} rows on the new things, {rows} new rows, note '{Note}' (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            foreach (var m in models.Values.Distinct().OrderBy(m => m.name)) report.AppendLine($"  {m.name}: {m.triangles.Length / 3} triangles");
            return Log(report.ToString());
        }

        /// <summary>The old smooth things again. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + " off:\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var palette = AssetDatabase.LoadAssetAtPath<Material>(ChristmasThemeSetup.PaletteMatPath);
            bool On(ThemeSwap r) => Mine(r) && r.note.StartsWith(Was);
            int bodies = ThemeNewSnowPumpkinsMenu.Swap(pack, r => !On(r) ? null : r.themeObject is Mesh ? OldMesh(r) : IsPaint(r) ? palette : null,
                ThemeNewSnowPumpkinsMenu.Boxes(pack, OldMesh, r => IsPiece(r) && (On(r) || r.property == "m_Mesh")), false, report, Was);
            // The parts this menu made go, with their rows.
            var made = pack.swaps.Where(r => r.note != null && r.note.StartsWith(Note + ":")).ToList();
            var paths = made.Where(r => r.component == "GameObject").Select(r => AssetDatabase.GetAssetPath(r.asset)).Distinct().ToList();
            int rows = ThemeMenu.RemoveRows(pack, made);
            foreach (var path in paths)
                ThemeNewSnowPumpkinsMenu.Edit(path, root =>
                {
                    var parts = root.GetComponentsInChildren<Transform>(true).Where(t => t.name is FaceName or EyesName && !ThemeNewSnowPumpkinsMenu.Inherited(t)).ToList();
                    foreach (var t in parts) Object.DestroyImmediate(t.gameObject);
                    return parts.Count > 0;
                });
            BonusOff(palette, report);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {bodies} rows back on the old things, {rows} rows taken out (theme now {ThemeMenu.Current}); the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        // ---------------------------------------------------------------- rows

        // "pumpkin_bag_cell.002" -> ("pumpkin_bag_cell", 2)
        private static (string body, int number) Split(string old)
        {
            int dot = old.LastIndexOf('.');
            return dot > 0 && int.TryParse(old[(dot + 1)..], out int n) ? (old[..dot], n) : (old, 0);
        }

        private static string NewName(ThemeSwap r)
        {
            string old = r.asset is GameObject ? ThemeNewSnowPumpkinsMenu.OldNameIn(r.note) : null;
            if (old == null || r.asset.name == Skipped) return null;
            var (body, number) = Split(old);
            if (body == CandlePiece) return r.asset.name == Candle ? CandlePieces.FirstOrDefault(p => p.cell == number).now : null;
            if (old == "snowball" && r.asset.name == "pumpkin_growing") return "Snow_Plain_Growing";
            return Whole.TryGetValue(old, out var whole) ? whole.now : Pieces.TryGetValue(body, out var piece) ? piece.now + (number + 1) : null;
        }

        private static bool Mine(ThemeSwap r) => NewName(r) != null;

        private static bool IsPiece(ThemeSwap r) => NewName(r) is { } name && name.Contains("_Piece_");

        private static bool IsPaint(ThemeSwap r) => r.themeObject is Material m && AssetDatabase.GetAssetPath(m) is ChristmasThemeSetup.PaletteMatPath or MaterialPath;

        private static Mesh OldMesh(ThemeSwap r)
        {
            string old = ThemeNewSnowPumpkinsMenu.OldNameIn(r.note);
            var (body, _) = Split(old);
            string file = body == CandlePiece ? r.note.Contains("faceless") ? OldBare : OldFacePieces
                : NewName(r) == "Snow_Plain_Growing" ? Models + "Snowball_Growing.asset"
                : Models + (Whole.TryGetValue(old, out var whole) ? whole.file : Pieces[body].file);
            return OldMesh(file, old == "snowball" ? "pumpkin_1" : old);
        }

        // (A file with one mesh gives it the file's name; the bare snowballs' first one carries it, too.)
        private static Mesh OldMesh(string file, string name)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(file).OfType<Mesh>().ToList();
            return all.FirstOrDefault(m => m.name == name) ?? (all.Count == 1 ? all[0] : null) ?? throw new InvalidOperationException("no mesh " + name + " in " + file);
        }

        private static int CandlePlaces(ThemePack pack)
        {
            var specs = new List<ThemeSwap>();
            string path = null;
            foreach (var r in pack.swaps.Where(r => r.property == "m_Mesh" && r.asset is GameObject && r.asset.name == Candle && IsPiece(r)))
            {
                path = AssetDatabase.GetAssetPath(r.asset);
                var at = CandlePieces.First(p => p.now == NewName(r)).at;
                for (int a = 0; a < 3; a++)
                    specs.Add(new ThemeSwap { path = r.path, component = "Transform", property = "m_LocalPosition." + "xyz"[a], kind = ThemeValueKind.Float, themeFloat = at[a], note = Note + ": bowl piece in place" });
            }
            return specs.Count == 0 ? 0 : ThemeMenu.SetRows(pack, path, specs).Count;
        }

        // ---------------------------------------------------------------- faces

        private static int Faces(ThemePack pack, Mesh[] all, Material skin, StringBuilder report)
        {
            int rows = 0, made = 0;
            var paths = pack.swaps.Where(r => r.property == "m_Mesh" && Mine(r) && ThemeNewSnowPumpkinsMenu.OldNameIn(r.note) == Music).Select(r => AssetDatabase.GetAssetPath(r.asset)).Distinct().ToList();
            foreach (var path in paths)
            {
                bool own = false;
                ThemeNewSnowPumpkinsMenu.Edit(path, root =>
                {
                    var face = root.transform.Find(FaceName);
                    if (face != null && ThemeNewSnowPumpkinsMenu.Inherited(face)) return false;
                    bool changed = false;
                    own = true;
                    if (face == null)
                    {
                        face = Child(root.transform, FaceName);
                        face.gameObject.SetActive(false); // Halloween's value (the row records it)
                        changed = true;
                        made++;
                    }
                    changed |= ThemeNewSnowPumpkinsMenu.Put(face.gameObject, ThemeNewSnowPumpkinsMenu.Funny.Select(c => all[c]).ToArray(), skin, true);
                    changed |= ThemeNewSnowPumpkinsMenu.Mood(face.gameObject, all, ThemeNewSnowPumpkinsMenu.Laugh);
                    return changed;
                });
                if (own) rows += ThemeMenu.SetRows(pack, path, new List<ThemeSwap> { On(FaceName, "face on") }).Count;
            }
            report.AppendLine($"  music players: {paths.Count}, {made} faces made.");
            return rows;
        }

        private static int GiantEyes(ThemePack pack, Mesh eyes, Material skin, StringBuilder report)
        {
            string at = null;
            ThemeNewSnowPumpkinsMenu.Edit(GiantPrefab, root =>
            {
                var body = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == GiantBody);
                var head = body != null ? body.bones.FirstOrDefault(b => b != null && b.name == "head") : null;
                if (head == null) { report.AppendLine("  the giant has no head bone: no eyes"); return false; }
                var on = head.Find(EyesName);
                bool changed = on == null;
                if (changed)
                {
                    on = Child(head, EyesName);
                    on.gameObject.SetActive(false); // Halloween's value (the row records it)
                    ThemeNewSnowPumpkinsMenu.Hang(on, body, head);
                }
                at = ThemeMenu.PathOf(on, root.transform);
                return changed | Wear(on.gameObject, eyes, skin);
            });
            return at == null ? 0 : ThemeMenu.SetRows(pack, GiantPrefab, new List<ThemeSwap> { On(at, "giant's eyes on") }).Count;
        }

        private static ThemeSwap On(string path, string note) =>
            new() { path = path, component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = 1f, note = Note + ": " + note };

        private static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static bool Wear(GameObject part, Mesh mesh, Material mat)
        {
            bool changed = false;
            if (!part.TryGetComponent<MeshFilter>(out var filter)) { filter = part.AddComponent<MeshFilter>(); changed = true; }
            if (!part.TryGetComponent<MeshRenderer>(out var renderer))
            {
                renderer = part.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // (only the faces come here without one)
                changed = true;
            }
            if (filter.sharedMesh != mesh) { filter.sharedMesh = mesh; changed = true; }
            if (renderer.sharedMaterial != mat) { renderer.sharedMaterial = mat; changed = true; }
            return changed;
        }

        // ---------------------------------------------------------------- the rooftop's giant

        // The old Christmas mesh without the parts on his head and jaw bones, the new head instead; what's left of its first
        // material is the skeleton, painted bone. The new head's jaw hangs open already, so it takes a quarter of the bone's swing.
        private const int BoneBand = 13;      // model.py: BANDS' place of "bone" (16 bands of 4 px, dark left, light right)
        private const float JawShare = 0.25f;

        private static Mesh Giant(Dictionary<string, Mesh> models, StringBuilder report)
        {
            var from = AssetDatabase.LoadAssetAtPath<Mesh>(Models + "Pumpkin_Giant_Snow.asset");
            var body = AssetDatabase.LoadAssetAtPath<GameObject>(GiantPrefab).GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == GiantBody);
            int head = Array.FindIndex(body.bones, b => b != null && b.name == "head"), jaw = Array.FindIndex(body.bones, b => b != null && b.name == "Jaw");
            if (from == null || from.subMeshCount != 3 || head < 0 || jaw < 0) throw new InvalidOperationException("the giant's Christmas mesh isn't as expected: Pumpkin_Giant_Snow.asset");
            Vector3[] v = from.vertices, n = from.normals;
            var t = from.tangents;
            var uv = from.uv;
            var w = from.boneWeights;
            var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var U = new List<Vector2>(); var W = new List<BoneWeight>();
            var subs = new List<int>[3];
            bool OnHead(int i) => w[i].boneIndex0 == head || w[i].boneIndex0 == jaw;
            int gone = 0;
            for (int s = 0; s < 3; s++)
            {
                subs[s] = new List<int>();
                var place = new Dictionary<int, int>();
                var tris = from.GetTriangles(s);
                for (int k = 0; k < tris.Length; k += 3)
                {
                    if (s == 0 && OnHead(tris[k]) && OnHead(tris[k + 1]) && OnHead(tris[k + 2])) { gone++; continue; }
                    for (int c = 0; c < 3; c++)
                    {
                        int i = tris[k + c];
                        if (!place.TryGetValue(i, out int at))
                        {
                            place[i] = at = V.Count;
                            V.Add(v[i]); N.Add(n[i]); T.Add(t.Length == v.Length ? t[i] : new Vector4(1, 0, 0, 1)); W.Add(w[i]);
                            float light = Mathf.Clamp01(0.62f + 0.36f * n[i].y);
                            U.Add(s > 0 ? uv[i] : new Vector2((2f + 60f * light) / 64f, (BoneBand * 4f + 2f) / 64f));
                        }
                        subs[s].Add(at);
                    }
                }
            }
            foreach (var (name, weight) in new[]
            {
                ("Snow_Giant_Head", new BoneWeight { boneIndex0 = head, weight0 = 1f }),
                ("Snow_Giant_Jaw", new BoneWeight { boneIndex0 = head, weight0 = 1f - JawShare, boneIndex1 = jaw, weight1 = JawShare }),
            })
            {
                var m = models[name];
                int at = V.Count;
                V.AddRange(m.vertices); N.AddRange(m.normals); U.AddRange(m.uv);
                for (int i = 0; i < m.vertexCount; i++) { T.Add(new Vector4(1, 0, 0, 1)); W.Add(weight); }
                subs[0].AddRange(m.triangles.Select(i => at + i));
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(GiantPath);
            bool create = mesh == null;
            if (create) mesh = new Mesh();
            mesh.Clear();
            mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetTangents(T); mesh.SetUVs(0, U);
            mesh.boneWeights = W.ToArray();
            mesh.bindposes = from.bindposes;
            mesh.subMeshCount = 3;
            for (int s = 0; s < 3; s++) mesh.SetTriangles(subs[s], s);
            mesh.RecalculateBounds();
            if (create) AssetDatabase.CreateAsset(mesh, GiantPath);
            mesh.name = GiantBody; // (a new file gives it the file's name)
            EditorUtility.SetDirty(mesh);
            report.AppendLine($"  giant: {gone} triangles of the old head out; {subs.Sum(s => s.Count) / 3} now (was {from.triangles.Length / 3})");
            return mesh;
        }

        // ---------------------------------------------------------------- the bonus stages

        private static void Bonus(Dictionary<string, Mesh> models, Material paint, StringBuilder report)
        {
            foreach (var (prefab, now, _, _) in Direct) ThemeNewSnowPumpkinsMenu.Edit(prefab, root => Wear(root, models[now], paint));
            var parts = ThemeNewSnowPumpkinsMenu.Import(BridgePath, "export_snow_props.py with THIN");
            var boss = ThemeNewSnowmanBossMenu.Paint();
            var skin = ThemeNewSnowmanBossMenu.FacePaint();
            var faces = ThemeNewSnowmanBossMenu.Faces(parts["Snowman_Face"], BridgeFacesPath, "Snowman_Bridge_Face_");
            var ball = ThemeNewSnowPumpkinsMenu.Import(ThemeNewSnowmanBossMenu.PartsPath, "export_snowman_boss.py")["Boss_Arm_Ball"];
            ThemeNewSnowPumpkinsMenu.Edit(FistPrefab, root => Fist(root, parts[FistMesh], boss));
            ThemeNewSnowPumpkinsMenu.Edit(BridgePrefab, root =>
            {
                bool changed = Host(root, parts, boss, ball, false, out var head);
                if (head == null) { report.AppendLine("  the bridge has no snowman: not changed"); return false; }
                var face = head.Find(FaceName);
                if (face == null) { face = Child(head, FaceName); changed = true; }
                changed |= Wear(face.gameObject, faces[0], skin);
                if (!face.TryGetComponent<SnowBridgeFace>(out var mood)) { mood = face.gameObject.AddComponent<SnowBridgeFace>(); changed = true; }
                if (!mood.faces.SequenceEqual(faces)) { mood.faces = faces; changed = true; }
                return changed;
            });
            report.AppendLine($"  bonus stages: {Direct.Length} snowballs, the bridge's snowman ({parts.Values.Sum(m => m.triangles.Length) / 3} triangles) and his rocket fist.");
        }

        private static void BonusOff(Material palette, StringBuilder report)
        {
            foreach (var (prefab, _, file, old) in Direct) ThemeNewSnowPumpkinsMenu.Edit(prefab, root => Wear(root, OldMesh(file, old), palette));
            var parts = AssetDatabase.LoadAllAssetsAtPath(OldBridge).OfType<Mesh>().ToDictionary(m => m.name);
            ThemeNewSnowPumpkinsMenu.Edit(FistPrefab, root => Fist(root, parts[FistMesh], palette));
            ThemeNewSnowPumpkinsMenu.Edit(BridgePrefab, root =>
            {
                bool changed = Host(root, parts, palette, AssetDatabase.LoadAssetAtPath<Mesh>(ThemeSnowArmMenu.BallPath), true, out var head);
                var face = head != null ? head.Find(FaceName) : null;
                if (face != null) { Object.DestroyImmediate(face.gameObject); changed = true; }
                return changed;
            });
            report.AppendLine("  bonus stages: the old snowballs, snowman and fist back.");
        }

        // The fist turns about its own middle.
        private static bool Fist(GameObject root, Mesh mesh, Material mat)
        {
            var look = root.transform.Find("Fist");
            bool changed = Wear(look.gameObject, mesh, mat);
            if ((look.localPosition + mesh.bounds.center).sqrMagnitude > 1e-12f) { look.localPosition = -mesh.bounds.center; changed = true; }
            return changed;
        }

        // The bridge's snowman: part for part, each in its own place; the coal face only with the old look.
        private static bool Host(GameObject root, Dictionary<string, Mesh> parts, Material mat, Mesh ball, bool coal, out Transform head)
        {
            head = null;
            var model = root.transform.Find(BridgeModel);
            if (model == null) return false;
            bool changed = false;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name == "Snowman_Head") head = filter.transform;
                if (CoalFace.Contains(filter.name))
                {
                    if (filter.gameObject.activeSelf != coal) { filter.gameObject.SetActive(coal); changed = true; }
                    if (!coal) continue;
                }
                if (parts.TryGetValue(filter.name, out var mesh)) changed |= Wear(filter.gameObject, mesh, mat);
            }
            var chain = model.GetComponent<SnowArmChain>();
            float radius = ball.vertices.Average(p => p.magnitude);
            if (chain != null && (chain.ballMesh != ball || !Mathf.Approximately(chain.ballMeshRadius, radius))) { chain.ballMesh = ball; chain.ballMeshRadius = radius; changed = true; }
            return changed;
        }

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
