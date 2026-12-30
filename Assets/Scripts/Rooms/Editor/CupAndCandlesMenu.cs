using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.EditorTools;
using Game.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Rooms.EditorTools
{
    /// <summary>
    /// The Knight's cup and candles (GPT's brief of 2026-12-30, plan/game/Cup-and-Candles). Two separate things, each with its own way back:
    /// - New Look On / Off: the new models and their one picture on Wood_Cup (and its broken pieces), Candle_Land, Candle_Land_2 and
    ///   Candle_Hang (and its fallen form). The prefabs, their hierarchy, logic, weights, grab settings and flames stay; the
    ///   shapes they're touched by, the flames' places and the grips follow the new models. What they were before is written
    ///   down in Old_Cup_And_Candles.txt, and Off puts it back. The Lairs' Green Candles is the same for the lairs' two (their
    ///   flames stay green).
    /// - Behaviour: Assets/Resources/Cup And Candles.asset, all off. Set Up puts the little scripts on the prefabs; they do nothing until
    ///   their switch is on.
    /// The models: Tools/Art/Reskin/Scripts/cup_candles (model.py, export.py). No scene is touched.
    /// </summary>
    public static class CupAndCandlesMenu
    {
        private const string Tag = "[Cup And Candles]", Menu = "Tools/429 Game/Items/Cup And Candles/";
        private const string Source = "Tools/Art/Reskin/Unity/Props/", Name = "New_Cup_And_Candles";
        private const string Old = Source + "Old_Cup_And_Candles.txt", OldLair = Source + "Old_Lair_Candles.txt";
        private const string Model = "Assets/Models/Bedroom_Stuffs/" + Name + ".fbx", Picture = "Assets/M_Textures/New_Weapons/" + Name + ".png", Paint = "Assets/Materials/New_Weapons/" + Name + ".mat";
        private const string Settings = "Assets/Resources/" + CupAndCandles.ResourceName + ".asset", Puff = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab";
        private const string Cup = "Assets/Prefabs/BedRoom/Wood_Cup.prefab", CupBroken = "Assets/Prefabs/Items/Broken_Stuffs/Wood_Cup_Drop.prefab", Land = "Assets/Prefabs/Light/Candle_Land.prefab", Land2 = "Assets/Prefabs/Light/Candle_Land_2.prefab",
            Hang = "Assets/Prefabs/Light/Candle_Hang.prefab", HangFallen = "Assets/Prefabs/Items/Broken_Stuffs/Candle_Hang_Drop.prefab", LairLand = "Assets/Prefabs/Lair/Lair_Candle_Green.prefab", LairHang = "Assets/Prefabs/Lair/Lair_Candle_Hang_Green.prefab";
        // The flame of the fat candle: orange, not pink.
        private const string FlamePaint = "Assets/XRI_Examples/Props/Materials/CandleFlame 1.mat";
        // Where the lantern hangs (the inside of its ring), and where the hand holds each of them.
        private static readonly Vector3 Hook = new(0f, 0.405f, 0.205f);

        // ------------------------------------------------------------------------------------------------ the new look

        [MenuItem(Menu + "New Look On", false, 0)]
        private static void MenuOn() => Debug.Log(On(false));
        [MenuItem(Menu + "New Look Off", false, 1)]
        private static void MenuOff() => Debug.Log(Off(false));
        [MenuItem(Menu + "The Lairs' Green Candles Too: On", false, 2)]
        private static void MenuLairOn() => Debug.Log(On(true));
        [MenuItem(Menu + "The Lairs' Green Candles Too: Off", false, 3)]
        private static void MenuLairOff() => Debug.Log(Off(true));
        [MenuItem(Menu + "New Look On", true)]
        [MenuItem(Menu + "The Lairs' Green Candles Too: On", true)]
        private static bool CanOn() => !EditorApplication.isPlayingOrWillChangePlaymode;
        [MenuItem(Menu + "New Look Off", true)]
        private static bool CanOff() => CanOn() && File.Exists(Old);
        [MenuItem(Menu + "The Lairs' Green Candles Too: Off", true)]
        private static bool CanLairOff() => CanOn() && File.Exists(OldLair);

        /// <summary>The new looks on. Safe to run again (after a new export too). Returns the report.</summary>
        public static string On(bool lairs)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not in Play mode.";
            if (!File.Exists(Source + Name + ".fbx") || !File.Exists(Source + Name + ".png")) return $"{Tag} no {Name} in {Source}: run export.py first.";
            ThemeWeaponPaintMenu.Put(Source + Name + ".fbx", Model);
            ThemeWeaponPaintMenu.Put(Source + Name + ".png", Picture);
            if (AssetImporter.GetAtPath(Model) is ModelImporter m && (m.materialImportMode != ModelImporterMaterialImportMode.None || m.importAnimation || m.isReadable))
            {
                m.materialImportMode = ModelImporterMaterialImportMode.None;
                m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = m.isReadable = false;
                m.animationType = ModelImporterAnimationType.None;
                m.SaveAndReimport();
            }
            var paint = ThemeNewSnowPumpkinsMenu.Paint(Picture, Paint);
            paint.SetColor("_EmissionColor", Color.white * 0.12f);
            EditorUtility.SetDirty(paint);
            AssetDatabase.SaveAssetIfDirty(paint);
            if (AssetImporter.GetAtPath(Picture) is TextureImporter t && !t.mipmapEnabled)
            {
                // (The clover on the cup is a picture, seen from far away too; the bands are 32 px, so the first mip maps don't mix them.)
                t.mipmapEnabled = true;
                t.anisoLevel = 4;
                t.SaveAndReimport();
            }
            var meshes = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Mesh>().ToDictionary(x => x.name);
            var lost = new[] { "Wood_Cup", "Wood_Cup_Break_0", "Wood_Cup_Break_1", "Wood_Cup_Break_2", "Wood_Cup_Break_3", "Candle_Land", "Candle_Land_2", "Candle_Hang", "Candle_Hang_Mount" }.Where(n => !meshes.ContainsKey("New_" + n)).ToList();
            if (lost.Count > 0) return $"{Tag} nothing changed: no {string.Join(", ", lost)} in {Model}.";
            Mesh Of(string n) => meshes["New_" + n];
            var book = new Book(lairs ? OldLair : Old);
            var report = new StringBuilder(Tag + (lairs ? " the lairs' candles:\n" : " new look:\n"));
            if (lairs)
            {
                Standing(book, report, LairLand, Of("Candle_Land"), paint, 0.23f, new Vector3(-0.077f, 0.076f, 0.044f), 0.27f, new Vector3(0f, 0.05f, 0f), true);
                Hanging(book, report, LairHang, Of("Candle_Hang"), Of("Candle_Hang_Mount"), paint, true);
            }
            else
            {
                Edit(book, report, Cup, root =>
                {
                    Wear(book, Cup, root, Of("Wood_Cup"), paint);
                    // (Its old box was in the model's own units, 3 mm: a cup nothing touches. The tutorial's table mends it by itself.)
                    var box = root.GetComponent<BoxCollider>();
                    book.Set(Cup, root.transform, box, "m_Center", Of("Wood_Cup").bounds.center);
                    book.Set(Cup, root.transform, box, "m_Size", new Vector3(0.262f, 0.2855f, 0.262f));
                });
                Edit(book, report, CupBroken, root =>
                {
                    int i = 0;
                    foreach (Transform cell in root.transform)
                    {
                        if (!cell.TryGetComponent(out MeshFilter _) || i > 3) continue;
                        var piece = Of("Wood_Cup_Break_" + i++);
                        Wear(book, CupBroken, cell.gameObject, piece, paint);
                        book.Set(CupBroken, cell, cell, "m_LocalPosition", Vector3.zero);
                        book.Set(CupBroken, cell, cell, "m_LocalRotation", Quaternion.identity);
                        book.Set(CupBroken, cell, cell, "m_LocalScale", Vector3.one);
                        var box = cell.GetComponent<BoxCollider>();
                        book.Set(CupBroken, cell, box, "m_Center", piece.bounds.center);
                        book.Set(CupBroken, cell, box, "m_Size", piece.bounds.size * 0.9f);
                    }
                });
                Standing(book, report, Land, Of("Candle_Land"), paint, 0.23f, new Vector3(-0.077f, 0.076f, 0.044f), 0.27f, new Vector3(0f, 0.05f, 0f));
                Standing(book, report, Land2, Of("Candle_Land_2"), paint, 0.352f, new Vector3(0f, 0.148f, 0f), 0.26f, new Vector3(0f, 0.148f, 0f));
                Hanging(book, report, Hang, Of("Candle_Hang"), Of("Candle_Hang_Mount"), paint);
                Edit(book, report, HangFallen, root =>
                {
                    Wear(book, HangFallen, root, Of("Candle_Hang"), paint);
                    book.Set(HangFallen, root.transform, root.GetComponent<MeshCollider>(), "m_Mesh", Of("Candle_Hang"));
                });
            }
            book.Write();
            AssetDatabase.SaveAssets();
            foreach (var n in new[] { "Wood_Cup", "Candle_Land", "Candle_Land_2", "Candle_Hang", "Candle_Hang_Mount" }) report.AppendLine($"  {n}: {Of(n).GetIndexCount(0) / 3} triangles, {Of(n).bounds.min:F3} to {Of(n).bounds.max:F3}");
            return report.ToString();
        }

        /// <summary>What they were before. Returns the report.</summary>
        public static string Off(bool lairs)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not in Play mode.";
            string file = lairs ? OldLair : Old;
            if (!File.Exists(file)) return Tag + " the new look isn't on.";
            var book = new Book(file);
            var report = new StringBuilder(Tag + " the old look again:\n");
            foreach (var path in book.Prefabs()) Edit(null, report, path, root => book.PutBack(path, root, report));
            File.Delete(file);
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        private static void Standing(Book book, StringBuilder report, string path, Mesh mesh, Material paint, float wick, Vector3 hold, float flame, Vector3 fist, bool lair = false) => Edit(book, report, path, root =>
        {
            Wear(book, path, root, mesh, paint);
            book.Set(path, root.transform, root.GetComponent<MeshCollider>(), "m_Mesh", mesh);
            Flame(book, path, root, new Vector3(0f, wick + 0.167f * flame, 0f), flame, !lair);
            var attach = root.transform.Find("attach");
            if (attach != null) book.Set(path, attach, attach, "m_LocalPosition", hold);
            Hand(book, path, root, fist, Vector3.up, false);
        });

        private static void Hanging(Book book, StringBuilder report, string path, Mesh mesh, Mesh mount, Material paint, bool lair = false) => Edit(book, report, path, root =>
        {
            Wear(book, path, root, mesh, paint);
            var box = root.GetComponent<BoxCollider>();
            // The bowl, the straps and the cap; not the ring, which the hook goes through.
            book.Set(path, root.transform, box, "m_Center", new Vector3(0f, 0.112f, 0.205f));
            book.Set(path, root.transform, box, "m_Size", new Vector3(0.262f, 0.368f, 0.214f));
            Flame(book, path, root, new Vector3(0f, 0.152f + 0.167f * 0.27f, 0.205f), 0.27f, !lair);
            var attach = root.transform.Find("attach");
            if (attach != null) book.Set(path, attach, attach, "m_LocalPosition", new Vector3(0f, 0.385f, 0.205f));
            // (Taken from a little way off it comes to the hand, as the other candles do since 30 December: it no longer hangs in the beam.)
            book.Set(path, root.transform, root.GetComponent<XRGrabInteractable>(), "m_FarAttachMode", 1);
            // Fallen, it's carried by its ring: the fist through it from above, the lantern under it.
            Hand(book, path, root, new Vector3(0f, 0.405f, 0.205f), Vector3.left, true);
            var hook = root.transform.Find("Mount");
            if (hook == null)
            {
                hook = new GameObject("Mount", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                hook.SetParent(root.transform, false);
                book.Made(path, "Mount");
            }
            hook.GetComponent<MeshFilter>().sharedMesh = mount;
            hook.GetComponent<MeshRenderer>().sharedMaterial = paint;
            if (root.TryGetComponent(out WallHungProp hung)) Point(hung, "mount", hook);
        });

        private static void Wear(Book book, string path, GameObject on, Mesh mesh, Material paint)
        {
            book.Set(path, on.transform, on.GetComponent<MeshFilter>(), "m_Mesh", mesh);
            book.Set(path, on.transform, on.GetComponent<MeshRenderer>(), "m_Materials.Array.data[0]", paint);
        }

        // The glove that's seen goes round it (Only Seen: the candle itself is held as always).
        private static void Hand(Book book, string path, GameObject root, Vector3 fist, Vector3 thumb, bool across)
        {
            if (!root.TryGetComponent(out HandOnHandle hand))
            {
                hand = root.AddComponent<HandOnHandle>();
                book.Made(path, ".", nameof(HandOnHandle));
            }
            var so = new SerializedObject(hand);
            so.FindProperty("onlySeen").boolValue = true;
            so.FindProperty("handle").vector3Value = fist;
            so.FindProperty("thumbSide").vector3Value = thumb;
            so.FindProperty("across").boolValue = across;
            so.FindProperty("closed").floatValue = 0.75f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Flame(Book book, string path, GameObject root, Vector3 at, float size, bool orange)
        {
            var flame = root.transform.Find("CandleFlame");
            if (flame != null)
            {
                book.Set(path, flame, flame, "m_LocalPosition", at);
                book.Set(path, flame, flame, "m_LocalScale", Vector3.one * size);
                if (orange) book.Set(path, flame, flame.GetComponent<ParticleSystemRenderer>(), "m_Materials.Array.data[0]", AssetDatabase.LoadAssetAtPath<Material>(FlamePaint));
            }
            var sparks = root.transform.Find("Sparks");
            if (sparks != null) book.Set(path, sparks, sparks, "m_LocalPosition", at);
        }

        private static void Point(Component on, string field, Object to)
        {
            var so = new SerializedObject(on);
            so.FindProperty(field).objectReferenceValue = to;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Edit(Book book, StringBuilder report, string path, System.Action<GameObject> change)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { report.AppendLine("  LOOK AT: no " + path); return; }
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                change(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                report.AppendLine("  " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // What every changed value was before, one a line: prefab | child | component | property | value. The first one written down stays.
        private sealed class Book
        {
            private readonly string file;
            private readonly List<string[]> lines = new();

            public Book(string file)
            {
                this.file = file;
                if (File.Exists(file)) foreach (var l in File.ReadAllLines(file)) if (l.Length > 0) lines.Add(l.Split('|'));
            }

            public void Write() => File.WriteAllText(file, string.Concat(lines.Select(l => string.Join("|", l) + "\n")));
            public List<string> Prefabs() => lines.Select(l => l[0]).Distinct().ToList();

            public void Made(string path, string child, string part = "") { if (!lines.Any(l => l[0] == path && l[1] == child && l[2] == "made")) lines.Add(new[] { path, child, "made", part, "" }); }

            public void Set(string path, Transform child, Component on, string field, object value)
            {
                if (on == null) return;
                var so = new SerializedObject(on);
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogWarning($"{Tag} {path}: {on.GetType().Name} has no {field}."); return; }
                string who = child.parent == null ? "." : child.name, kind = on.GetType().Name;
                if (!lines.Any(l => l[0] == path && l[1] == who && l[2] == kind && l[3] == field)) lines.Add(new[] { path, who, kind, field, Say(p) });
                switch (value)
                {
                    case int i: p.intValue = i; break;
                    case Vector3 v: p.vector3Value = v; break;
                    case Quaternion q: p.quaternionValue = q; break;
                    case Object o: p.objectReferenceValue = o; break;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            public void PutBack(string path, GameObject root, StringBuilder report)
            {
                foreach (var l in lines.Where(l => l[0] == path))
                {
                    var child = l[1] == "." ? root.transform : root.transform.Find(l[1]);
                    if (child == null) { report.AppendLine($"  LOOK AT: {path} has no {l[1]}."); continue; }
                    if (l[2] == "made" && l[3] == "") { Object.DestroyImmediate(child.gameObject); continue; }
                    var on = child.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == (l[2] == "made" ? l[3] : l[2]));
                    if (l[2] == "made") { if (on != null) Object.DestroyImmediate(on); continue; }
                    if (on == null) { report.AppendLine($"  LOOK AT: {path}, {l[1]} has no {l[2]}."); continue; }
                    var so = new SerializedObject(on);
                    var p = so.FindProperty(l[3]);
                    if (p == null) continue;
                    var n = l[4].StartsWith("ref ") ? null : l[4].Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                    if (n == null) p.objectReferenceValue = Find(l[4]);
                    else if (n.Length == 1) p.intValue = (int)n[0];
                    else if (n.Length == 4) p.quaternionValue = new Quaternion(n[0], n[1], n[2], n[3]);
                    else p.vector3Value = new Vector3(n[0], n[1], n[2]);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            private static string Say(SerializedProperty p)
            {
                string F(params float[] n) => string.Join(" ", n.Select(x => x.ToString("R", CultureInfo.InvariantCulture)));
                if (p.propertyType is SerializedPropertyType.Enum or SerializedPropertyType.Integer) return p.intValue.ToString();
                if (p.propertyType == SerializedPropertyType.Vector3) return F(p.vector3Value.x, p.vector3Value.y, p.vector3Value.z);
                if (p.propertyType == SerializedPropertyType.Quaternion) return F(p.quaternionValue.x, p.quaternionValue.y, p.quaternionValue.z, p.quaternionValue.w);
                return p.objectReferenceValue != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(p.objectReferenceValue, out string guid, out long id) ? $"ref {guid} {id}" : "ref";
            }

            private static Object Find(string value)
            {
                var part = value.Split(' ');
                if (part.Length < 3) return null;
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(part[1])))
                    if (a != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out string _, out long id) && id.ToString() == part[2]) return a;
                return null;
            }
        }

        // ------------------------------------------------------------------------------------------------ the behaviour

        private const string Doing = Menu + "Behaviour/";

        [MenuItem(Doing + "Set Up (All Switches Stay As They Are)", false, 20)]
        private static void MenuSetUp() => Debug.Log(SetUp());

        /// <summary>The settings (all off) and the little scripts on the prefabs. Returns the report.</summary>
        public static string SetUp()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not in Play mode.";
            var set = AssetDatabase.LoadAssetAtPath<CupAndCandles>(Settings);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CupAndCandles>();
                AssetDatabase.CreateAsset(set, Settings);
            }
            if (set.puff == null) set.puff = AssetDatabase.LoadAssetAtPath<GameObject>(Puff);
            EditorUtility.SetDirty(set);
            var report = new StringBuilder(Tag + " behaviour:\n");
            Edit(null, report, Cup, root => Add<CupBreak>(root));
            foreach (var path in new[] { Land, Land2 }) Edit(null, report, path, root => Add<CandleTip>(root));
            Edit(null, report, Hang, root => Point(Add<LanternSwing>(root), "pivot", Hook));
            AssetDatabase.SaveAssets();
            return report + Say();
        }

        [MenuItem(Doing + "Take It Off The Prefabs", false, 21)]
        private static void MenuTakeOff()
        {
            var report = new StringBuilder(Tag + " behaviour taken off:\n");
            Edit(null, report, Cup, root => Remove<CupBreak>(root));
            foreach (var path in new[] { Land, Land2 }) Edit(null, report, path, root => Remove<CandleTip>(root));
            Edit(null, report, Hang, root => Remove<LanternSwing>(root));
            Debug.Log(report);
        }

        private static void Point(LanternSwing on, string field, Vector3 to)
        {
            var so = new SerializedObject(on);
            so.FindProperty(field).vector3Value = to;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Add<T>(GameObject root) where T : Component => root.TryGetComponent(out T there) ? there : root.AddComponent<T>();
        private static void Remove<T>(GameObject root) where T : Component { if (root.TryGetComponent(out T there)) Object.DestroyImmediate(there); }

        [MenuItem(Doing + "Show The Switches", false, 22)]
        private static void MenuSay() => Debug.Log(Tag + " " + Say());

        private static string Say()
        {
            var s = AssetDatabase.LoadAssetAtPath<CupAndCandles>(Settings);
            return s == null ? "not set up." : $"cups break {On_(s.cupBreaks)}, candles go out when they fall over {On_(s.candlesGoOut)}, lanterns swing {On_(s.lanternsSwing)}, a hard blow knocks them down {On_(s.lanternsFall)}, candles melt snowballs {On_(s.candlesMelt)}";
        }

        private static string On_(bool on) => on ? "ON" : "off";

        [MenuItem(Doing + "Cups Break", false, 40)] private static void A() => Flip(s => s.cupBreaks = !s.cupBreaks);
        [MenuItem(Doing + "Cups Break", true)] private static bool A_() => Tick("Cups Break", s => s.cupBreaks);
        [MenuItem(Doing + "Candles Go Out When They Fall Over", false, 41)] private static void B() => Flip(s => s.candlesGoOut = !s.candlesGoOut);
        [MenuItem(Doing + "Candles Go Out When They Fall Over", true)] private static bool B_() => Tick("Candles Go Out When They Fall Over", s => s.candlesGoOut);
        [MenuItem(Doing + "Lanterns Swing", false, 42)] private static void C() => Flip(s => s.lanternsSwing = !s.lanternsSwing);
        [MenuItem(Doing + "Lanterns Swing", true)] private static bool C_() => Tick("Lanterns Swing", s => s.lanternsSwing);
        [MenuItem(Doing + "A Hard Blow Knocks Lanterns Down", false, 43)] private static void D() => Flip(s => s.lanternsFall = !s.lanternsFall);
        [MenuItem(Doing + "A Hard Blow Knocks Lanterns Down", true)] private static bool D_() => Tick("A Hard Blow Knocks Lanterns Down", s => s.lanternsFall);
        [MenuItem(Doing + "Candles Melt Snowballs (Tree Fight)", false, 44)] private static void E() => Flip(s => s.candlesMelt = !s.candlesMelt);
        [MenuItem(Doing + "Candles Melt Snowballs (Tree Fight)", true)] private static bool E_() => Tick("Candles Melt Snowballs (Tree Fight)", s => s.candlesMelt);

        private static void Flip(System.Action<CupAndCandles> change)
        {
            var s = AssetDatabase.LoadAssetAtPath<CupAndCandles>(Settings);
            if (s == null) return;
            change(s);
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
            Debug.Log(Tag + " " + Say());
        }

        private static bool Tick(string name, System.Func<CupAndCandles, bool> on)
        {
            var s = AssetDatabase.LoadAssetAtPath<CupAndCandles>(Settings);
            UnityEditor.Menu.SetChecked(Doing + name, s != null && on(s));
            return s != null;
        }
    }
}
