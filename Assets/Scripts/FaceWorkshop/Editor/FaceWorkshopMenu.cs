using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Bonus;
using Game.EditorTools;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.FaceWorkshop.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Face Workshop (docs/429-Face-Workshop.md): makes everything the workshop needs that isn't code -
    /// the whole-face meshes, the settings, the snowman that stays a snowman on Halloween, the booth's prefab - and checks
    /// it. Safe to run again: what's there is kept, meshes are made over in place, the booth only by Rebuild. It never
    /// touches the game scene, the game's own face sheet, meshes or materials, nor any player's drawings.
    /// </summary>
    public static class FaceWorkshopMenu
    {
        public const string Root = "Assets/FaceWorkshop";
        public const string SettingsPath = "Assets/Resources/" + FaceWorkshopSettings.ResourceName + ".asset";
        private const string Tag = "[Face Workshop]";
        private const string Menu = "Tools/429 Game/Face Workshop/";
        private const string PatchesPath = "Assets/Themes/Christmas/Models/Faces/Snow_Face_Patches.asset";
        // The faceted snowballs (Christmas Setup > 32 New Snow Pumpkins): the same faces on new shapes.
        private const string NewPatchesPath = "Assets/Themes/Christmas/Models/Snowballs/New_Snow_Faces.asset";
        private const string StockPath = "Assets/Themes/Christmas/Materials/Snow_Face_Mat.mat";
        private const string ManPath = "Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab";
        private const string RoundPath = "Assets/Prefabs/Bonus/Sparring/Sparring_Round.prefab";
        private const string VariantPath = Root + "/Prefabs/Snow_Boxer_Any_Theme.prefab";
        // The face sheet: 4 x 4 cells, numbered from the top left (Theme Snow Faces Menu; the boxer's in his Face order).
        private const int Grid = 4;
        private static readonly int[] ManCells = { 8, 1, 9, 10, 11, 12, 13 };

        private static string ResourceFolder => Path.GetDirectoryName(SettingsPath).Replace('\\', '/');

        [MenuItem(Menu + "Set Up Or Refresh", false, 0)]
        private static void SetUpMenu() => SetUp(false);

        [MenuItem(Menu + "Rebuild The Booth", false, 1)]
        private static void RebuildMenu() => SetUp(true);

        [MenuItem(Menu + "Check", false, 2)]
        private static void CheckMenu() => Debug.Log(Check(out _));

        [MenuItem(Menu + "Set Up Or Refresh", true)]
        [MenuItem(Menu + "Rebuild The Booth", true)]
        private static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string SetUp(bool rebuildBooth)
        {
            var report = new StringBuilder(Tag + " Set up:\n");
            foreach (string f in new[] { Root, Root + "/Meshes", Root + "/Prefabs", Root + "/Materials", ResourceFolder }) Folder(f);
            var settings = AssetDatabase.LoadAssetAtPath<FaceWorkshopSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<FaceWorkshopSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                report.AppendLine("  settings made: " + SettingsPath);
            }
            Import(report);
            settings.shapes = Bake(report);
            settings.stockMaterial = AssetDatabase.LoadAssetAtPath<Material>(StockPath);
            var man = AssetDatabase.LoadAssetAtPath<GameObject>(ManPath);
            settings.boxer = man != null ? man.GetComponent<PumpkinBoxer>() : null;
            settings.boxerAnyTheme = AnyTheme(man, report);
            Borrow(settings, report);
            Stickers(settings, report);
            if (settings.booth == null || rebuildBooth) settings.booth = FaceBoothBuilder.Build(settings, report);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            report.Append(Check(out _));
            Debug.Log(report.ToString());
            return report.ToString();
        }

        /// <summary>Only the head shapes again (after new snowballs came in): the player's own drawings fit them too.</summary>
        public static string BakeShapes()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FaceWorkshopSettings>(SettingsPath);
            if (settings == null) return "  no Face Workshop here";
            var report = new StringBuilder();
            settings.shapes = Bake(report);
            EditorUtility.SetDirty(settings);
            return report.ToString();
        }

        /// <summary>Only the snowman for both themes again (after the boxer got a new look).</summary>
        public static string RefreshAnyTheme()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FaceWorkshopSettings>(SettingsPath);
            if (settings == null) return "";
            var report = new StringBuilder();
            settings.boxerAnyTheme = AnyTheme(AssetDatabase.LoadAssetAtPath<GameObject>(ManPath), report);
            EditorUtility.SetDirty(settings);
            return report.ToString();
        }

        public static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string up = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(up);
            AssetDatabase.CreateFolder(up, Path.GetFileName(path));
        }

        // ------------------------------------------------------------------------------------------------ the shapes

        // Each head shape's patch once more with the whole picture on it (the game's own have it on one cell of the sheet).
        private static FaceWorkshopSettings.Shape[] Bake(StringBuilder report)
        {
            var shapes = new List<FaceWorkshopSettings.Shape>();
            // (Unity gives a file's first mesh the file's own name, so one face has lost its: those come last and are told by
            // what they are.)
            foreach (var m in new[] { PatchesPath, NewPatchesPath, Game.EditorTools.ThemeNewBoxingSnowmanMenu.FacesPath }.SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Mesh>().OrderBy(m => CellOf(m) < 0).ThenBy(m => m.name))
            {
                int cell = CellOf(m);
                var points = m.vertices;
                var uv = m.uv;
                // All of a shape's faces are the same patch on another cell (checked), so one whole mesh does for all.
                var shape = cell >= 0 ? shapes.Find(s => s.name == ShapeName(m)) : shapes.Find(s => Same(points, s.full.vertices, 1e-8f));
                if (cell < 0 && shape != null) cell = Enumerable.Range(0, Grid * Grid).Where(c => Same(Whole(uv, c), shape.full.uv, 1e-6f)).DefaultIfEmpty(-1).First();
                var whole = cell >= 0 ? Whole(uv, cell) : null;
                if (m.vertexCount == 0) continue;
                if (whole == null || whole.Any(p => p.x < -0.001f || p.x > 1.001f || p.y < -0.001f || p.y > 1.001f) ||
                    (shape != null && (!Same(points, shape.full.vertices, 1e-8f) || !Same(whole, shape.full.uv, 1e-6f))))
                {
                    report.AppendLine($"  {m.name}: not a face this can stand in for: left out.");
                    continue;
                }
                if (shape == null)
                {
                    shapes.Add(shape = new FaceWorkshopSettings.Shape { name = ShapeName(m), full = Keep(m, whole) });
                    Directions(points, whole, out shape.right, out shape.up);
                }
                shape.stock = shape.stock.Append(m).ToArray();
            }
            foreach (var s in shapes) report.AppendLine($"  head shape {s.name}: {s.stock.Length} of the game's faces, {s.full.vertexCount} points, right {s.right:F2} up {s.up:F2}");
            return shapes.ToArray();
        }

        // Over the mesh that's there (so everything that points at it still does).
        private static Mesh Keep(Mesh from, Vector2[] whole)
        {
            string path = $"{Root}/Meshes/Face_Full_{ShapeName(from)}.asset";
            var made = Object.Instantiate(from);
            made.name = Path.GetFileNameWithoutExtension(path);
            made.uv = whole;
            var kept = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (kept == null)
            {
                AssetDatabase.CreateAsset(made, path);
                return made;
            }
            EditorUtility.CopySerialized(made, kept);
            EditorUtility.SetDirty(kept);
            Object.DestroyImmediate(made);
            return kept;
        }

        private static bool Same(Vector3[] a, Vector3[] b, float most)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if ((a[i] - b[i]).sqrMagnitude > most) return false;
            return true;
        }

        private static bool Same(Vector2[] a, Vector2[] b, float most)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if ((a[i] - b[i]).sqrMagnitude > most) return false;
            return true;
        }

        // "pumpkin_0_Face_14" -> pumpkin_0; "Man_Face_Hurt" -> Man.
        private static string ShapeName(Mesh m)
        {
            int at = m.name.LastIndexOf("_Face_", StringComparison.Ordinal);
            return at > 0 ? m.name[..at] : m.name;
        }

        private static int CellOf(Mesh m)
        {
            string last = m.name[(m.name.LastIndexOf('_') + 1)..];
            if (int.TryParse(last, out int cell)) return cell is >= 0 and < Grid * Grid ? cell : -1;
            return Enum.TryParse(last, out PumpkinBoxer.Face face) && (int)face < ManCells.Length ? ManCells[(int)face] : -1;
        }

        /// <summary>A sheet cell's part of the picture as a whole one: 4 u - column, 4 v - (3 - row).</summary>
        public static Vector2[] Whole(Vector2[] uv, int cell)
        {
            int col = cell % Grid, row = cell / Grid;
            return uv.Select(p => new Vector2(Grid * p.x - col, Grid * p.y - (Grid - 1 - row))).ToArray();
        }

        // Which way the picture's right and up run over the patch.
        private static void Directions(Vector3[] v, Vector2[] uv, out Vector3 right, out Vector3 up)
        {
            right = up = Vector3.zero;
            for (int i = 0; i < v.Length; i++)
            {
                right += v[i] * (uv[i].x - 0.5f);
                up += v[i] * (uv[i].y - 0.5f);
            }
            right.Normalize();
            up.Normalize();
        }

        // ------------------------------------------------------------------------------------------------ the snowman for both themes

        // A prefab variant of the campaign's boxer whose Christmas values (the theme pack's rows for him) are its own
        // overrides: on Halloween the base goes back to a pumpkin man, this one stays a snowman. Everything else - how he
        // fights - comes from the base, always as it is now.
        private static PumpkinBoxer AnyTheme(GameObject man, StringBuilder report)
        {
            if (man == null) { report.AppendLine("  no " + ManPath); return null; }
            var pack = ThemeMenu.Pack(ThemeState.Christmas, false);
            var rows = pack != null ? pack.swaps.Where(r => r.asset == man && r.IsComplete && r.HasThemeValue).ToList() : new List<ThemeSwap>();
            if (rows.Count == 0) { report.AppendLine("  the Christmas pack has no rows for the boxer: no Halloween snowman."); return null; }
            string N(float f) => f.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            var mods = new List<PropertyModification>();
            var lost = new List<string>();
            foreach (var row in rows)
            {
                var part = ThemeMenu.FindPart(man.transform, row.path);
                var target = part == null ? null : row.component == nameof(GameObject) ? (Object)part.gameObject : part.GetComponents<Component>().FirstOrDefault(c => c != null && Is(c.GetType(), row.component));
                var p = target != null ? new SerializedObject(target).FindProperty(row.property) : null;
                if (p == null) { lost.Add(row.Label); continue; }
                PropertyModification One(string path, string value, Object o = null) => new() { target = target, propertyPath = path, value = value, objectReference = o };
                switch (row.kind)
                {
                    case ThemeValueKind.Object: mods.Add(One(row.property, "", row.themeObject)); break;
                    case ThemeValueKind.Color:
                        mods.Add(One(row.property + ".r", N(row.themeColor.r)));
                        mods.Add(One(row.property + ".g", N(row.themeColor.g)));
                        mods.Add(One(row.property + ".b", N(row.themeColor.b)));
                        mods.Add(One(row.property + ".a", N(row.themeColor.a)));
                        break;
                    case ThemeValueKind.Active: mods.Add(One(row.property, row.themeFloat > 0.5f ? "1" : "0")); break;
                    default: mods.Add(One(row.property, p.propertyType == SerializedPropertyType.Float ? N(row.themeFloat) : Mathf.RoundToInt(row.themeFloat).ToString())); break;
                }
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(man);
            try
            {
                go.name = Path.GetFileNameWithoutExtension(VariantPath);
                var all = (PrefabUtility.GetPropertyModifications(go) ?? Array.Empty<PropertyModification>()).ToList();
                foreach (var m in mods)
                {
                    all.RemoveAll(o => o.target == m.target && o.propertyPath == m.propertyPath);
                    all.Add(m);
                }
                PrefabUtility.SetPropertyModifications(go, all.ToArray());
                var saved = PrefabUtility.SaveAsPrefabAsset(go, VariantPath);
                var now = PrefabUtility.GetPropertyModifications(saved) ?? Array.Empty<PropertyModification>();
                int kept = mods.Count(m => now.Any(o => o.propertyPath == m.propertyPath && o.target == m.target));
                report.AppendLine($"  the snowman for both themes: {rows.Count} rows of the Christmas pack, {kept} of {mods.Count} values his own{(lost.Count > 0 ? "; NOT FOUND: " + string.Join(", ", lost) : "")}");
                return saved != null ? saved.GetComponent<PumpkinBoxer>() : null;
            }
            finally { Object.DestroyImmediate(go); }
        }

        private static bool Is(Type t, string name)
        {
            for (; t != null; t = t.BaseType) if (t.Name == name) return true;
            return false;
        }

        // ------------------------------------------------------------------------------------------------ what it borrows

        // The sparring round's own ring, puff, bells and songs, and the menus' sounds: only where nothing is set yet.
        private static void Borrow(FaceWorkshopSettings s, StringBuilder report)
        {
            var round = AssetDatabase.LoadAssetAtPath<GameObject>(RoundPath);
            var from = round != null ? round.GetComponent<SparringRound>() : null;
            if (from == null) { report.AppendLine("  no Sparring_Round: no ring, bells or songs."); return; }
            var so = new SerializedObject(from);
            T Of<T>(string field) where T : Object => so.FindProperty(field)?.objectReferenceValue as T;
            if (s.ring == null) s.ring = Of<GameObject>("christmasRing");
            if (s.puff == null) s.puff = Of<GameObject>("puffEffect");
            if (s.bell == null) s.bell = Of<AudioClip>("bellSound");
            if (s.endBell == null) s.endBell = Of<AudioClip>("endBellSound");
            if (s.tick == null) s.tick = Of<AudioClip>("tickSound");
            if (s.rise == null) s.rise = Of<AudioClip>("riseSound");
            if (s.font == null) s.font = Of<TMPro.TMP_FontAsset>("font");
            if (s.music.Length == 0)
            {
                var list = so.FindProperty("music");
                s.music = Enumerable.Range(0, list?.arraySize ?? 0).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue as AudioClip).Where(c => c != null).ToArray();
            }
            AudioClip Sfx(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/" + name + ".wav");
            if (s.press == null) s.press = Sfx("ui_notice_pop");
            if (s.saved == null) s.saved = Sfx("shop_buy_success");
            if (s.wrong == null) s.wrong = Sfx("ui_menu_close");
            if (s.pick == null) s.pick = Sfx("glove_pickup");
            if (s.stamp == null) s.stamp = Sfx("bubble_pop_1");
            var none = new (string name, Object what)[]
            {
                ("ring", s.ring), ("puff", s.puff), ("bell", s.bell), ("end bell", s.endBell), ("tick", s.tick), ("rise", s.rise), ("font", s.font),
                ("press", s.press), ("saved", s.saved), ("wrong", s.wrong), ("pick", s.pick), ("stamp", s.stamp),
            }.Where(x => x.what == null).Select(x => x.name).ToArray();
            report.AppendLine($"  borrowed from the sparring round and the menus: {s.music.Length} songs{(none.Length > 0 ? "; NOT FOUND: " + string.Join(", ", none) : "")}");
        }

        // ------------------------------------------------------------------------------------------------ stickers

        // Name, height of its middle, width, and for pairs how far apart (all of the face).
        private static readonly (string name, float y, float width, float apart)[] StickerList =
        {
            ("Star_Eyes", 0.62f, 0.2f, 0.32f), ("Googly_Eyes", 0.62f, 0.25f, 0.34f), ("Sleepy_Eyes", 0.6f, 0.22f, 0.32f), ("Swirl_Eyes", 0.61f, 0.22f, 0.32f),
            ("Squeezed_Eyes", 0.61f, 0.17f, 0.34f), ("Happy_Eyes", 0.61f, 0.21f, 0.34f), ("Angry_Brows", 0.77f, 0.22f, 0.34f), ("Worried_Brows", 0.78f, 0.17f, 0.34f),
            ("Big_Grin", 0.34f, 0.46f, 0f), ("Laugh", 0.32f, 0.36f, 0f), ("Teeth", 0.33f, 0.34f, 0f), ("Tongue_Out", 0.31f, 0.28f, 0f),
            ("Cat_Mouth", 0.38f, 0.26f, 0f), ("Rosy_Cheeks", 0.44f, 0.13f, 0.56f), ("Carrot_Nose", 0.53f, 0.32f, 0f), ("Moustache", 0.4f, 0.42f, 0f),
        };

        private static void Import(StringBuilder report)
        {
            int changed = 0;
            foreach (string folder in new[] { Root + "/Stickers", Root + "/Textures" })
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                bool sticker = folder.EndsWith("Stickers");
                // (Stickers are read as they are; the board's own pictures only shown.)
                var packed = sticker ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is not TextureImporter t) continue;
                    if (t.isReadable == sticker && t.alphaIsTransparency && t.mipmapEnabled == !sticker && t.npotScale == TextureImporterNPOTScale.None &&
                        t.textureCompression == packed && t.wrapMode == TextureWrapMode.Clamp) continue;
                    t.textureType = TextureImporterType.Default;
                    t.sRGBTexture = true;
                    t.isReadable = sticker;   // (stamped into the drawing on the processor)
                    t.alphaIsTransparency = true;
                    t.mipmapEnabled = !sticker;
                    t.npotScale = TextureImporterNPOTScale.None;
                    t.textureCompression = packed;
                    t.wrapMode = TextureWrapMode.Clamp;
                    t.SaveAndReimport();
                    changed++;
                }
            }
            if (changed > 0) report.AppendLine($"  {changed} pictures' import settings set");
        }

        private static void Stickers(FaceWorkshopSettings s, StringBuilder report)
        {
            var list = s.stickers.Where(x => x != null && x.picture != null).ToList();
            int had = list.Count;
            foreach (var (name, y, width, apart) in StickerList)
            {
                if (list.Any(x => x.picture.name == name)) continue;
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Stickers/{name}.png");
                if (picture == null) { report.AppendLine("  no sticker " + name + " (Exports/FaceWorkshop/tools/cut_stickers.py makes them)"); continue; }
                list.Add(new FaceWorkshopSettings.Sticker { name = name.Replace('_', ' '), picture = picture, at = new Vector2(0.5f, y), width = width, apart = apart });
            }
            s.stickers = list.ToArray();
            report.AppendLine($"  {list.Count} stickers ({list.Count - had} new)");
        }

        // ------------------------------------------------------------------------------------------------ check

        /// <summary>Everything the workshop leans on, and which of the game's snowballs can wear a drawing.</summary>
        public static string Check(out int problems)
        {
            var sb = new StringBuilder(Tag + " Check:\n");
            int bad = 0;
            void Ok(bool ok, string what)
            {
                if (ok) return;
                bad++;
                sb.AppendLine("  PROBLEM: " + what);
            }
            var s = AssetDatabase.LoadAssetAtPath<FaceWorkshopSettings>(SettingsPath);
            if (s == null)
            {
                problems = 1;
                return sb + "  no settings: run Set Up Or Refresh.\n";
            }
            Ok(s.shapes.Length > 0 && s.shapes.All(x => x.full != null && x.stock.Length > 0 && x.stock.All(m => m != null)), "head shapes missing");
            Ok(s.stockMaterial != null && s.stockMaterial.HasProperty("_BaseMap") && s.stockMaterial.IsKeywordEnabled("_ALPHATEST_ON"), "the snow face material isn't the cut-out one");
            foreach (var man in new[] { s.boxer, s.boxerAnyTheme })
            {
                Ok(man != null, "a snowman is missing");
                if (man == null) continue;
                var parts = man.GetComponentsInChildren<MeshFilter>(true).Where(f => s.ShapeOf(f.sharedMesh) != null).ToList();
                int want = Enum.GetValues(typeof(PumpkinBoxer.Face)).Length;
                bool any = man == s.boxerAnyTheme;
                Ok(parts.Count == want, $"{man.name}: {parts.Count} face parts instead of {want}");
                if (any) Ok(parts.All(p => p.gameObject.activeSelf), man.name + ": a face part is off");
                sb.AppendLine($"  {man.name}: {parts.Count} face parts" + (any ? " (stays a snowman on Halloween)" : ""));
            }
            Ok(s.stickers.All(x => x.picture != null && x.picture.isReadable), "a sticker's picture is missing or not readable");
            Ok(s.booth != null, "no booth (Rebuild The Booth)");
            if (s.booth != null)
            {
                foreach (Component part in new Component[] { s.booth.GetComponent<FaceBooth>(), s.booth.GetComponentInChildren<FaceBoard>(true) })
                {
                    Ok(part != null, "the booth has lost a script");
                    if (part == null) continue;
                    var p = new SerializedObject(part).GetIterator();
                    while (p.NextVisible(true))
                        if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null) Ok(false, $"{part.GetType().Name}.{p.propertyPath} is empty");
                }
                var buttons = s.booth.GetComponentsInChildren<FaceButton>(true);
                foreach (FaceAction a in Enum.GetValues(typeof(FaceAction)))
                    if (a != FaceAction.None) Ok(buttons.Any(b => b.action == a), "no button for " + a);
                sb.AppendLine($"  the booth: {buttons.Length} buttons");
            }

            // The game's snowballs (Random Face): prefab, part, shape.
            int can = 0;
            var table = new StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs", "Assets/Themes" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (root == null) continue;
                foreach (var face in root.GetComponentsInChildren<RandomFace>(true))
                {
                    var shape = face.faces.Length > 0 ? s.ShapeOf(face.faces[0]) : null;
                    bool all = shape != null && face.faces.All(m => s.ShapeOf(m) == shape);
                    if (all && !face.gameFacesOnly) can++;
                    table.AppendLine($"    {path[(path.LastIndexOf('/') + 1)..]} | {ThemeMenu.PathOf(face.transform, root.transform)} | {(all ? shape.name : "NO SHAPE")}{(face.gameFacesOnly ? " | game's faces only" : "")}{(face.gameObject.activeSelf ? "" : " | off now")}");
                }
            }
            sb.AppendLine($"  snowballs that can wear a drawing: {can}");
            sb.Append(table);
            sb.AppendLine($"  availability: {s.availability}; {bad} problems.");
            problems = bad;
            return sb.ToString();
        }

        // ------------------------------------------------------------------------------------------------ availability, removal

        private const string Who = Menu + "Availability/";
        [MenuItem(Who + "Off", false, 60)] private static void Off() => Switch(FaceWorkshopSettings.Availability.Off);
        [MenuItem(Who + "Editor Only", false, 61)] private static void EditorOnly() => Switch(FaceWorkshopSettings.Availability.EditorOnly);
        [MenuItem(Who + "Everyone", false, 62)] private static void Everyone() => Switch(FaceWorkshopSettings.Availability.Everyone);

        [MenuItem(Who + "Off", true)]
        [MenuItem(Who + "Editor Only", true)]
        [MenuItem(Who + "Everyone", true)]
        private static bool Ticks()
        {
            var s = AssetDatabase.LoadAssetAtPath<FaceWorkshopSettings>(SettingsPath);
            UnityEditor.Menu.SetChecked(Who + "Off", s != null && s.availability == FaceWorkshopSettings.Availability.Off);
            UnityEditor.Menu.SetChecked(Who + "Editor Only", s != null && s.availability == FaceWorkshopSettings.Availability.EditorOnly);
            UnityEditor.Menu.SetChecked(Who + "Everyone", s != null && s.availability == FaceWorkshopSettings.Availability.Everyone);
            return s != null;
        }

        private static void Switch(FaceWorkshopSettings.Availability to)
        {
            var s = AssetDatabase.LoadAssetAtPath<FaceWorkshopSettings>(SettingsPath);
            Undo.RecordObject(s, "Face Workshop Availability");
            s.availability = to;
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
            Debug.Log($"{Tag} {to}: " + (to == FaceWorkshopSettings.Availability.Off ? "no booth, and every snowball keeps the game's own faces." :
                to == FaceWorkshopSettings.Availability.EditorOnly ? "the booth is there when you play in the Editor, never in a build." : "the booth is in every build from now on."));
        }

        [MenuItem(Menu + "Remove The Workshop's Assets...", false, 80)]
        private static void Remove()
        {
            if (!EditorUtility.DisplayDialog("Face Workshop", "Deletes " + Root + " and the settings from the project. The game then plays as if the workshop had never been there (its scripts stay and do nothing).\n\nPlayers' drawings are NOT touched: they're in the save folder, FaceWorkshop.", "Delete the assets", "Keep them")) return;
            RemoveAssets();
            Debug.Log(Tag + " Removed. To have it back: run Exports/FaceWorkshop/tools/cut_stickers.py (stickers and board pictures), then Set Up Or Refresh.");
        }

        public static void RemoveAssets()
        {
            AssetDatabase.DeleteAsset(SettingsPath);
            AssetDatabase.DeleteAsset(ResourceFolder);
            AssetDatabase.DeleteAsset(Root);
        }

        // ------------------------------------------------------------------------------------------------ trying it

        [MenuItem(Menu + "Open The Drawings Folder", false, 22)]
        private static void OpenFolder()
        {
            Directory.CreateDirectory(FaceGallery.RootFolder);
            EditorUtility.RevealInFinder(FaceGallery.RootFolder);
        }

        [MenuItem(Menu + "Fill The Practice Gallery (16 Test Faces)", false, 21)]
        private static void FillPractice() => Debug.Log(Tag + " " + Fill(StagePractice.PracticeProfile, 16));

        /// <summary>Test drawings into a throwaway profile's gallery (never a real one).</summary>
        public static string Fill(string profile, int count)
        {
            if (!profile.StartsWith("_")) return "not a test profile: " + profile;
            var g = new FaceGallery(profile);
            for (int i = 0; i < count; i++) g.Save(null, "Test " + (i + 1), FaceTestPictures.Make(i), 1);
            g.Finish(20000);
            return $"{g.Faces.Count} faces in {g.Folder}";
        }

        [MenuItem(Menu + "In Play/Go To The Booth", false, 40)]
        private static void GoToBooth()
        {
            var booth = FaceWorkshopSession.Instance != null ? FaceWorkshopSession.Instance.Booth : null;
            var rig = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (booth == null || rig == null) { Debug.LogWarning(Tag + " The booth isn't there now: it stands on the start rooftop while the game waits there."); return; }
            Dreamland.DreamTravel.Place(rig, booth.transform.position - booth.transform.forward * 0.65f, booth.transform.eulerAngles.y);
        }

        [MenuItem(Menu + "In Play/Draw A Test Face", false, 41)]
        private static void DrawTest()
        {
            var booth = FaceWorkshopSession.Instance != null ? FaceWorkshopSession.Instance.Booth : null;
            if (booth != null) booth.board.Canvas.Load(FaceTestPictures.Make(0));
        }

        [MenuItem(Menu + "In Play/Go To The Booth", true)]
        [MenuItem(Menu + "In Play/Draw A Test Face", true)]
        private static bool Playing() => EditorApplication.isPlaying;
    }

    /// <summary>Drawings for tests: number 0 is the check face (one eye, a smile to the right, an F the right way round).</summary>
    public static class FaceTestPictures
    {
        public static Color32[] Make(int n)
        {
            var c = new FaceCanvas(1);
            var ink = new Color32(18, 15, 23, 255);
            void Line(Color32 colour, float width, params Vector2[] points)
            {
                c.Begin(points[0], colour, width, false, false);
                foreach (var p in points.Skip(1)) c.Add(p);
                c.End();
            }
            Vector2 V(float x, float y) => new(x, y);
            Vector2[] Round(float x, float y, float r) => Enumerable.Range(0, 33).Select(i => V(x + r * Mathf.Cos(i * Mathf.PI / 16f), y + r * Mathf.Sin(i * Mathf.PI / 16f))).ToArray();
            if (n == 0)
            {
                // One big eye on the picture's left, the smile off to its right, F at the upper right.
                Line(Color.white, 120f, V(170, 320), V(171, 320));
                Line(ink, 14f, Round(170, 320, 62));
                Line(ink, 44f, V(182, 312), V(183, 312));
                Line(new Color32(220, 30, 40, 255), 22f, Enumerable.Range(0, 17).Select(i => V(230 + i * 11, 190 - 46 * Mathf.Sin(i * Mathf.PI / 16f))).ToArray());
                Line(new Color32(20, 90, 220, 255), 14f, V(330, 270), V(330, 372), V(392, 372));
                Line(new Color32(20, 90, 220, 255), 14f, V(330, 324), V(376, 324));
                return (Color32[])c.Pixels.Clone();
            }
            var rnd = new System.Random(n * 7919);
            var inks = FaceWorkshopSettings.Instance.inks;
            Color32 Any() => inks[rnd.Next(2, inks.Length)];
            float eye = 20 + rnd.Next(50), apart = 70 + rnd.Next(50), high = 290 + rnd.Next(60);
            foreach (int side in new[] { -1, 1 })
            {
                float x = 256 + side * apart;
                Line(Color.white, eye * 2.2f, V(x, high), V(x + 1, high));
                Line(Any(), 16f, Round(x, high, eye));
                Line(ink, 26f, V(x + rnd.Next(-9, 9), high + rnd.Next(-9, 9)), V(x + 1, high));
            }
            float bend = rnd.Next(-60, 70), wide = 20f + rnd.Next(14);
            Line(Any(), wide, Enumerable.Range(0, 17).Select(i => V(150 + i * 13, 170 - bend * Mathf.Sin(i * Mathf.PI / 16f))).ToArray());
            return (Color32[])c.Pixels.Clone();
        }
    }
}
