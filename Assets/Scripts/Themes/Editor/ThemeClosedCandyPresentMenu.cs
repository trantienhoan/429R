using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 42 Closed Candy Presents (user, 2026-12-25: "The candies box, I want
    /// them to look like a closed present, just bigger, don't show its content"): the house's candy baskets, an open
    /// present since menu 10, are a closed present with its bow at Christmas, 15% bigger than the present box's model (the
    /// small present, Wood_Box, is 0.41 m; this one 0.67 m).
    /// - Models/Present_Candy_Box_Closed.asset: the closed box, its open base and its lid in the five colours, one paint
    ///   slot each, made from Present_Box.fbx and Present_Box_Pieces.fbx.
    /// - Bedroom_Candy_Basket and Bedroom_Candy_Basket_P: that box, its collider, and the candies in it not drawn (they
    ///   still spill out when it breaks, and the candies' own look is untouched).
    /// - Broken (Candy_Basket_Drop): the open base (.000) and the lid with its bow (.001) fall apart; the other three
    ///   panels stay hidden as before.
    /// - The PlayGround's own variants (PG_Candy_Basket ...) keep their wooden basket with its candies.
    /// Works with Christmas on or off; safe to run again. Running "10 Candy Basket Presents" again brings the open box
    /// back: run this after it. "42 ... Off" does the same by hand. Halloween is unchanged.
    /// </summary>
    public static class ThemeClosedCandyPresentMenu
    {
        private const string Tag = "[Closed Candy Presents]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/42 Closed Candy Presents";
        private const string Note = "Closed Candy Presents";
        private const string BoxFbx = ChristmasThemeSetup.ModelsFolder + "/Present_Box.fbx";
        private const string PiecesFbx = ChristmasThemeSetup.ModelsFolder + "/Present_Box_Pieces.fbx";
        private const string OpenPath = ChristmasThemeSetup.ModelsFolder + "/Present_Candy_Box.asset";
        private const string OutPath = ChristmasThemeSetup.ModelsFolder + "/Present_Candy_Box_Closed.asset";
        private const float Bigger = 1.15f;
        private static readonly string[] Colours = { "", "_Blue", "_Gold", "_Green", "_White" };
        private static readonly string[] Variants =
        {
            "Assets/Prefabs/PlayGround/PG_Wood/PG_Candy_Basket.prefab",
            "Assets/Prefabs/PlayGround/PG_Wood/PG_Candy_Basket_Drop.prefab",
        };
        private static string[] Baskets => ThemeCandyPresentMenu.Baskets;
        private static string Drop => ThemeCandyPresentMenu.Drop;
        private const string Bottom = "Candy_Basket_Drop.000", Lid = "Candy_Basket_Drop.001";

        [MenuItem(MenuPath, false, 82)]
        private static void OnMenu() => Debug.Log(Run(true));
        [MenuItem(MenuPath + " Off", false, 82)]
        private static void OffMenu() => Debug.Log(Run(false));

        public static string Run(bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} Stop play mode first.";
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var report = new StringBuilder(Tag + "\n");
            var open = Meshes(OpenPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ThemePresentBoxMenu.PresentMatPath);
            if (pack == null || mat == null || open.Count == 0) return $"{Tag} Run 9 Present Boxes and 10 Candy Basket Presents first.";
            var drop = AssetDatabase.LoadAssetAtPath<GameObject>(Drop);
            var bottomAt = drop.transform.Find(Bottom).localPosition;
            var lidAt = drop.transform.Find(Lid).localPosition;
            var made = Build(bottomAt, lidAt, report);
            if (made == null) return $"{Tag} missing {BoxFbx} or {PiecesFbx}.";

            Mesh Look(string kind, string colour) => made[Name(kind, colour)];
            Mesh OldLook(string colour) => open.TryGetValue("Present_Candy_Box" + colour, out var m) ? m : open["Present_Candy_Box"];

            var plans = new List<(string prefab, List<ThemeSwap> specs)>();
            foreach (var path in Baskets)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var specs = new List<ThemeSwap>();
                var box = on ? Look("", "") : OldLook("");
                specs.Add(Row("", "MeshFilter", "m_Mesh", ThemeValueKind.Object, box, 0f, "the closed present"));
                var b = box.bounds;
                // (On: the small present's collider rule, the bow left out. Off: the open box, as menu 10 fits it.)
                var size = on ? new Vector3(0.572f, 0.481f, 0.572f) * Bigger : b.size;
                Collider(specs, "", on ? Vector3.up * size.y * 0.5f : b.center, size);
                foreach (Transform t in go.transform)
                {
                    if (!t.name.StartsWith("Candy_") || t.name.Contains("Drop") || t.GetComponent<MeshRenderer>() == null) continue;
                    string part = ThemeMenu.PathOf(t, go.transform);
                    specs.Add(Row(part, "MeshRenderer", "m_Enabled", ThemeValueKind.Active, null, on ? 0f : 1f, "its candies aren't seen"));
                    if (t.GetComponent<SphereCollider>() != null)
                        specs.Add(Row(part, "SphereCollider", "m_Enabled", ThemeValueKind.Active, null, on ? 0f : 1f, "its candies aren't seen"));
                }
                plans.Add((path, specs));
            }
            var pieces = new List<ThemeSwap>();
            var foot = on ? Look("_Open", "") : OldLook("");
            pieces.Add(Row(Bottom, "MeshFilter", "m_Mesh", ThemeValueKind.Object, foot, 0f, "the open base"));
            Collider(pieces, Bottom, foot.bounds.center, foot.bounds.size);
            pieces.Add(Row(Lid, "Renderer", "m_Enabled", ThemeValueKind.Active, null, on ? 1f : 0f, "the lid"));
            var top = Look("_Lid", "");
            pieces.Add(Row(Lid, "MeshFilter", "m_Mesh", ThemeValueKind.Object, top, 0f, "the lid"));
            pieces.Add(Row(Lid, "Renderer", "m_Materials.Array.data[0]", ThemeValueKind.Object, mat, 0f, "the lid"));
            Collider(pieces, Lid, top.bounds.center, top.bounds.size);
            plans.Add((Drop, pieces));

            // The PlayGround's variants keep what they show now: pinned before the house's change, and again after it.
            var pins = new List<(string prefab, List<ThemeSwap> specs)>();
            foreach (var path in Variants)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                var from = path.Contains("Drop") ? plans.Where(p => p.prefab == Drop) : plans.Where(p => p.prefab == Baskets[0]);
                var keep = new List<ThemeSwap>();
                foreach (var s in from.SelectMany(p => p.specs))
                    if (Now(go, s, out var pin)) keep.Add(pin);
                pins.Add((path, keep));
                // (Menu 10 once took down the open box as their Halloween look: they never wear it.)
                foreach (var r in pack.swaps.Where(r => r.asset == go && r.halloweenObject is Mesh m && m.name.StartsWith("Present_")))
                    r.halloweenObject = r.themeObject;
            }

            foreach (var p in pins) ThemeMenu.SetRows(pack, p.prefab, p.specs);
            foreach (var p in plans) ThemeMenu.SetRows(pack, p.prefab, p.specs);
            foreach (var p in pins) ThemeMenu.SetRows(pack, p.prefab, p.specs);
            foreach (var path in Baskets) Picker(path, null, Colours.Select(c => on ? Look("", c) : OldLook(c)).ToArray(), true);
            Picker(Drop, Bottom, Colours.Select(c => on ? Look("_Open", c) : OldLook(c)).ToArray(), true);
            Picker(Drop, Lid, Colours.Select(c => Look("_Lid", c)).ToArray(), on);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {(on ? "closed" : "open again")}: {string.Join(", ", plans.Select(p => $"{System.IO.Path.GetFileNameWithoutExtension(p.prefab)} {p.specs.Count} rows"))}; {pins.Count} PlayGround variants kept.");
            return report.ToString();
        }

        private static string Name(string kind, string colour) => "Present_Candy_Box_Closed" + kind + colour;

        // The closed box standing on the floor, the open base as menu 10 has it, and the lid where it sits on that base,
        // seen from the panel that wears it: all Bigger, one paint slot (their two slots have the same material).
        private static Dictionary<string, Mesh> Build(Vector3 bottomAt, Vector3 lidAt, StringBuilder report)
        {
            var box = Meshes(BoxFbx);
            var pieces = Meshes(PiecesFbx);
            if (!box.TryGetValue("Present_Box", out var red) || !pieces.TryGetValue("Present_Piece_006", out var redFoot) ||
                !pieces.TryGetValue("Present_Piece_001", out var redLid)) return null;
            var old = Meshes(OutPath);
            var made = new Dictionary<string, Mesh>();
            float height = red.bounds.max.y - red.bounds.min.y;
            foreach (var c in Colours)
            {
                Mesh Of(Dictionary<string, Mesh> from, string name, Mesh other) => from.TryGetValue(name, out var m) ? m : other;
                var b = red.bounds;
                Bake(Of(box, "Present_Box" + c, red), new Vector3(-b.center.x, -b.min.y, -b.center.z), Vector3.zero, Name("", c));
                b = redFoot.bounds;
                Bake(Of(pieces, "Present_Piece" + c + "_006", redFoot), new Vector3(-b.center.x, -b.min.y, -b.center.z), Vector3.zero, Name("_Open", c));
                b = redLid.bounds;
                // Its top where the closed box's is.
                Bake(Of(pieces, "Present_Piece" + c + "_001", redLid), new Vector3(-b.center.x, height - b.max.y, -b.center.z), bottomAt - lidAt, Name("_Lid", c));
            }
            void Bake(Mesh source, Vector3 shift, Vector3 after, string name)
            {
                bool fresh = !old.TryGetValue(name, out var mesh);
                if (fresh) mesh = new Mesh();
                ChristmasThemeSetup.CopyMeshInto(source, mesh);
                var v = new List<Vector3>();
                mesh.GetVertices(v);
                for (int i = 0; i < v.Count; i++) v[i] = (v[i] + shift) * Bigger + after;
                mesh.SetVertices(v);
                if (mesh.subMeshCount > 1)
                {
                    var all = new List<int>();
                    for (int s = 0; s < mesh.subMeshCount; s++) all.AddRange(mesh.GetTriangles(s));
                    mesh.subMeshCount = 1;
                    mesh.SetTriangles(all, 0);
                }
                mesh.RecalculateBounds();
                mesh.name = name;
                if (!fresh) EditorUtility.SetDirty(mesh);
                else if (!System.IO.File.Exists(OutPath)) AssetDatabase.CreateAsset(mesh, OutPath);
                else AssetDatabase.AddObjectToAsset(mesh, OutPath);
                made[name] = mesh;
            }
            AssetDatabase.SaveAssets();
            var size = made[Name("", "")].bounds.size;
            report.AppendLine($"  {OutPath}: {made.Count} meshes, the closed box {size.x:0.00} x {size.y:0.00} x {size.z:0.00} m, {made[Name("", "")].triangles.Length / 3} triangles.");
            return made;
        }

        private static Dictionary<string, Mesh> Meshes(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First());

        // The random colours: the looks on the box (its first one is the theme's own mesh).
        private static void Picker(string path, string part, Mesh[] looks, bool on)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var holder = part == null ? root : root.transform.Find(part).gameObject;
                var picker = holder.GetComponent<ThemeRandomLook>();
                if (!on)
                {
                    if (picker == null) return;
                    Object.DestroyImmediate(picker, true);
                }
                else
                {
                    if (picker == null) picker = holder.AddComponent<ThemeRandomLook>();
                    picker.group = "Candy Present";
                    picker.matchBroken = part != null;
                    picker.parts = new[] { new ThemeRandomLook.Part { filter = holder.GetComponent<MeshFilter>(), looks = looks } };
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void Collider(List<ThemeSwap> rows, string part, Vector3 centre, Vector3 size)
        {
            for (int a = 0; a < 3; a++)
            {
                rows.Add(Row(part, "BoxCollider", "m_Center." + "xyz"[a], ThemeValueKind.Float, null, centre[a], "collider"));
                rows.Add(Row(part, "BoxCollider", "m_Size." + "xyz"[a], ThemeValueKind.Float, null, size[a], "collider"));
            }
        }

        // What a variant shows now for a house row (its own look, at Christmas too).
        private static bool Now(GameObject variant, ThemeSwap s, out ThemeSwap pin)
        {
            pin = null;
            var part = ThemeMenu.FindPart(variant.transform, s.path);
            Component target = part == null ? null : s.component == "MeshFilter" ? part.GetComponent<MeshFilter>() :
                s.component == "BoxCollider" ? part.GetComponent<BoxCollider>() :
                s.component == "SphereCollider" ? part.GetComponent<SphereCollider>() : (Component)part.GetComponent<Renderer>();
            var p = target != null ? new SerializedObject(target).FindProperty(s.property) : null;
            if (p == null) return false;
            pin = new ThemeSwap { path = s.path, component = s.component, property = s.property, kind = s.kind, note = Note + ": PlayGround keeps its basket" };
            if (s.kind == ThemeValueKind.Object) pin.themeObject = p.objectReferenceValue;
            else pin.themeFloat = s.kind == ThemeValueKind.Active ? (p.boolValue ? 1f : 0f) : p.floatValue;
            return true;
        }

        private static ThemeSwap Row(string part, string component, string property, ThemeValueKind kind, Object obj, float number, string note) =>
            new() { path = part, component = component, property = property, kind = kind, themeObject = obj, themeFloat = number, note = Note + ": " + note };
    }
}
