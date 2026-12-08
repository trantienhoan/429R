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
    /// Tools > 429 Game > Theme > Christmas Setup > 10 Candy Basket Presents (user, 2026-12-08: "Some Candy basket,
    /// remove it and swap with a box of present. Still keep candies inside."). Run on Halloween; safe to run again.
    /// - The house's candy baskets (Bedroom_Candy_Basket and Bedroom_Candy_Basket_P, spawned in the rooms) are an open
    ///   present at Christmas: the present box's base without its lid (Present_Box_Pieces.fbx Present_Piece_006, made to
    ///   stand centred on the floor: Themes/Christmas/Models/Present_Candy_Box.asset), wearing Xmas_Present_Mat (made by
    ///   9 Present Boxes). The candies stay in it as they are (never change the candy look), and so do the candy drops.
    /// - Random colours like the presents (red, blue, gold, green, white): a ThemeRandomLook (group "Candy Present") on
    ///   each basket, and one on the bottom piece that takes the colour of the basket that broke there (on the piece:
    ///   the pieces' root comes 3.3 m away, at the basket's Candy_Basket_Drop_Pos).
    /// - Broken (Candy_Basket_Drop): the bottom panel (.000) is the same open box, tumbling away as the candies spill;
    ///   the 4 wall panels are hidden at Christmas (renderer off only: they still fall and each still turns into a tree
    ///   snowball when it goes, so a basket gives as many as on Halloween). Colliders refitted to the box (same padding).
    /// - Prefab variants of these in the PlayGround (PG_Candy_Basket, PG_Candy_Basket_Drop) keep their baskets: their rows
    ///   pin their Halloween values. The PlayGround's spawn spots that make the house basket itself get the present.
    /// The metal basket (only in the PlayGround) isn't touched. After the present model changes (Present_Box.blend ->
    /// xmas_present.py), run this again on Halloween.
    /// </summary>
    public static class ThemeCandyPresentMenu
    {
        private const string Tag = "[Candy Basket Presents]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/10 Candy Basket Presents";
        private const string Note = "Candy Basket Presents";
        public static readonly string[] Baskets =
        {
            "Assets/Prefabs/BedRoom/Bedroom_Candy_Basket.prefab",
            "Assets/Prefabs/BedRoom/Bedroom_Candy_Basket_P.prefab",
        };
        public const string Drop = "Assets/Prefabs/Items/Broken_Stuffs/Candy_Basket_Drop.prefab";
        private const string BasketModel = "Assets/Models/Bedroom_Stuffs/Candy_Basket.fbx";
        private const string PiecesFbx = ChristmasThemeSetup.ModelsFolder + "/Present_Box_Pieces.fbx";
        private const string BaseMesh = "_006";                   // Present_Piece[_Colour]_006: the open base
        private const string BoxPath = ChristmasThemeSetup.ModelsFolder + "/Present_Candy_Box.asset";
        private const string BoxName = "Present_Candy_Box";
        private const string PiecePrefix = "Candy_Basket_Drop.";  // .000 the bottom, .001 - .004 the walls
        private const string BottomPiece = "000";
        private const string Group = "Candy Present";
        // Variants under these keep their baskets (the gates and the PlayGround stay Halloween).
        private static readonly string[] KeepUnder = { "/Gates/", "PlayGround", "Play_Ground" };

        [MenuItem(MenuPath, false, 49)]
        private static void RunMenu() => Run();

        public static string Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween): the rows record the baskets as Halloween.");
            var report = new StringBuilder($"{Tag}\n");
            var basketMeshes = AssetDatabase.LoadAllAssetsAtPath(BasketModel).OfType<Mesh>().ToList();
            var drop = AssetDatabase.LoadAssetAtPath<GameObject>(Drop);
            if (basketMeshes.Count == 0 || drop == null) return Log($"missing {BasketModel} or {Drop}.");
            foreach (var path in Baskets.Append(Drop))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) return Log($"missing {path}.");
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith("Assets/Themes/"))
                        return Log($"{go.name} wears a theme mesh: switch to Halloween first.");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ThemePresentBoxMenu.PresentMatPath);
            if (mat == null) return Log($"missing {ThemePresentBoxMenu.PresentMatPath}: run 9 Present Boxes first.");

            // 1. The open box in every colour, standing centred on the floor.
            ChristmasThemeSetup.PrepareImports(report);
            var pieces = AssetDatabase.LoadAllAssetsAtPath(PiecesFbx).OfType<Mesh>().ToDictionary(m => m.name);
            var suffixes = new List<string> { "" };
            suffixes.AddRange(pieces.Keys.Where(n => n.StartsWith("Present_Piece_") && n.EndsWith(BaseMesh) && n != "Present_Piece" + BaseMesh)
                .Select(n => n.Substring("Present_Piece".Length, n.Length - "Present_Piece".Length - BaseMesh.Length)).OrderBy(n => n));
            if (!pieces.ContainsKey("Present_Piece" + BaseMesh))
                return Log($"missing {PiecesFbx}: run blender -b --factory-startup --python Exports/Xmas/tools/xmas_present.py");
            var looks = BuildBoxes(pieces, suffixes, report);
            var box = looks[0];

            // 2. The rows: the baskets, then the pieces.
            var plans = new List<(string prefab, List<ThemeSwap> specs)>();
            foreach (var path in Baskets)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var filter = go.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => basketMeshes.Contains(f.sharedMesh));
                if (filter == null) { report.AppendLine($"  {go.name}: no part shows {BasketModel}: skipped"); continue; }
                var specs = new List<ThemeSwap>();
                AddLook(specs, ThemeMenu.PathOf(filter.transform, go.transform), filter, box, mat, Note + ": the open present");
                plans.Add((path, specs));
            }
            var dropSpecs = new List<ThemeSwap>();
            int off = 0;
            foreach (var mf in drop.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !mf.name.StartsWith(PiecePrefix)) continue;
                string part = ThemeMenu.PathOf(mf.transform, drop.transform);
                if (mf.name.Substring(PiecePrefix.Length) == BottomPiece)
                    AddLook(dropSpecs, part, mf, box, mat, Note + ": piece " + mf.name + " (the open present)");
                else if (mf.TryGetComponent(out MeshRenderer wall))
                {
                    // Hidden, not off: each wall still turns into a tree snowball when it goes (its Drop and Gone FSM).
                    dropSpecs.Add(Spec(part, "Renderer", "m_Enabled", ThemeValueKind.Active, null, 0f, Note + ": piece " + mf.name + " hidden"));
                    off++;
                }
            }
            plans.Add((Drop, dropSpecs));
            report.AppendLine($"  Candy_Basket_Drop: the bottom wears the open present, {off} walls are hidden at Christmas (they still turn into tree snowballs).");

            // 3. Variants: the PlayGround's keep their baskets (pinned to their own values); others follow (reported).
            var keepPlans = new List<(string prefab, List<ThemeSwap> specs)>();
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (path.Contains("/_Recovery/") || plans.Any(p => p.prefab == path)) continue;
                var deps = AssetDatabase.GetDependencies(path, false);
                if (!plans.Any(p => deps.Contains(p.prefab))) continue; // cheap: only prefabs built on ours get loaded
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null || PrefabUtility.GetPrefabAssetType(go) != PrefabAssetType.Variant) continue;
                var baseOf = plans.FirstOrDefault(p => IsVariantOf(go, p.prefab));
                if (baseOf.prefab == null) continue;
                if (!KeepUnder.Any(k => path.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    report.AppendLine($"  variant {path} follows {System.IO.Path.GetFileNameWithoutExtension(baseOf.prefab)} (a present at Christmas)");
                    continue;
                }
                var pins = new List<ThemeSwap>();
                foreach (var s in baseOf.specs)
                    if (Current(go, s, out var pin)) pins.Add(pin);
                keepPlans.Add((path, pins));
                report.AppendLine($"  variant {path}: keeps its basket ({pins.Count} rows pin its own values)");
            }

            // 4. The random colours.
            AddPickers(looks, suffixes.Count, report);

            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var all = plans.Concat(keepPlans).ToList();
            var want = new HashSet<string>(all.SelectMany(p => p.specs.Select(s => Key(AssetDatabase.LoadAssetAtPath<GameObject>(p.prefab), s))));
            var old = pack.swaps.Where(r => r.note != null && r.note.StartsWith(Note) && !want.Contains(Key(r.asset, r))).ToList();
            if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
            foreach (var p in all)
            {
                ThemeMenu.SetRows(pack, p.prefab, p.specs);
                report.AppendLine($"    {p.prefab}: {p.specs.Count} rows");
            }
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            Debug.Log(report.ToString());
            return report.ToString();
        }

        // Mesh, material slots (one per part of the box) and the box collider refitted with the same padding.
        private static void AddLook(List<ThemeSwap> specs, string part, MeshFilter filter, Mesh box, Material mat, string note)
        {
            specs.Add(Spec(part, "MeshFilter", "m_Mesh", ThemeValueKind.Object, box, 0f, note));
            var r = filter.GetComponent<MeshRenderer>();
            if (r != null)
            {
                int slots = Mathf.Max(r.sharedMaterials.Length, box.subMeshCount);
                if (slots > r.sharedMaterials.Length)
                    specs.Add(Spec(part, "Renderer", "m_Materials.Array.size", ThemeValueKind.Float, null, slots, note));
                for (int i = 0; i < slots; i++)
                    specs.Add(Spec(part, "Renderer", $"m_Materials.Array.data[{i}]", ThemeValueKind.Object, mat, 0f, note));
            }
            if (filter.TryGetComponent(out BoxCollider col))
            {
                Bounds hb = filter.sharedMesh.bounds, xb = box.bounds;
                var c = xb.center + (col.center - hb.center);
                var s = Vector3.Max(xb.size + (col.size - hb.size), Vector3.one * 0.01f);
                for (int a = 0; a < 3; a++)
                {
                    string ax = "xyz"[a].ToString();
                    if (Mathf.Abs(c[a] - col.center[a]) > 1e-4f) specs.Add(Spec(part, "BoxCollider", "m_Center." + ax, ThemeValueKind.Float, null, c[a], note + " collider"));
                    if (Mathf.Abs(s[a] - col.size[a]) > 1e-4f) specs.Add(Spec(part, "BoxCollider", "m_Size." + ax, ThemeValueKind.Float, null, s[a], note + " collider"));
                }
            }
        }

        /// <summary>The open present in each colour: Present_Piece[_Colour]_006 moved to stand centred on the floor.</summary>
        private static Mesh[] BuildBoxes(Dictionary<string, Mesh> pieces, List<string> suffixes, StringBuilder report)
        {
            var red = pieces["Present_Piece" + BaseMesh];
            var b = red.bounds;
            var shift = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            var existing = AssetDatabase.LoadAllAssetsAtPath(BoxPath).OfType<Mesh>().ToDictionary(m => m.name);
            var made = new Mesh[suffixes.Count];
            for (int i = 0; i < suffixes.Count; i++)
            {
                string name = BoxName + suffixes[i];
                if (!pieces.TryGetValue("Present_Piece" + suffixes[i] + BaseMesh, out var src)) src = red;
                bool fresh = !existing.TryGetValue(name, out var mesh);
                if (fresh) mesh = new Mesh();
                ChristmasThemeSetup.CopyMeshInto(src, mesh);
                var v = new List<Vector3>();
                mesh.GetVertices(v);
                for (int k = 0; k < v.Count; k++) v[k] += shift;
                mesh.SetVertices(v);
                mesh.RecalculateBounds();
                mesh.name = name;
                if (fresh)
                {
                    if (i == 0 && !System.IO.File.Exists(BoxPath)) AssetDatabase.CreateAsset(mesh, BoxPath);
                    else AssetDatabase.AddObjectToAsset(mesh, BoxPath);
                }
                else EditorUtility.SetDirty(mesh);
                made[i] = mesh;
            }
            AssetDatabase.SaveAssets();
            var mb = made[0].bounds;
            report.AppendLine($"  {BoxPath}: {made.Length} colours, {made[0].subMeshCount} parts, size {mb.size.x:F3} x {mb.size.y:F3} x {mb.size.z:F3} m (moved {shift.x:F3}, {shift.y:F3}, {shift.z:F3})");
            return made;
        }

        // A ThemeRandomLook on each basket (its box part) and on the bottom piece itself (the pieces' root spawns 3.3 m
    // away, out of the Match Radius), every run.
        private static void AddPickers(Mesh[] looks, int count, StringBuilder report)
        {
            var basketMeshes = AssetDatabase.LoadAllAssetsAtPath(BasketModel).OfType<Mesh>().ToList();
            foreach (var path in Baskets.Append(Drop))
            {
                bool isDrop = path == Drop;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var filters = root.GetComponentsInChildren<MeshFilter>(true)
                        .Where(f => isDrop ? f.name == PiecePrefix + BottomPiece : basketMeshes.Contains(f.sharedMesh)).ToList();
                    if (filters.Count == 0) { report.AppendLine($"  {root.name}: no box part: no colours"); continue; }
                    var holder = isDrop ? filters[0].gameObject : root;
                    if (isDrop && root.TryGetComponent(out ThemeRandomLook onRoot)) Object.DestroyImmediate(onRoot, true); // the first run's place
                    var picker = holder.GetComponent<ThemeRandomLook>();
                    if (picker == null) picker = holder.AddComponent<ThemeRandomLook>();
                    picker.group = Group;
                    picker.matchBroken = isDrop;
                    picker.parts = filters.Select(f => new ThemeRandomLook.Part { filter = f, looks = looks.ToArray() }).ToArray();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine($"  {root.name}: ThemeRandomLook with {count} colours{(isDrop ? " (the pieces take their basket's)" : "")}");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        private static bool IsVariantOf(GameObject variant, string basePath)
        {
            var src = PrefabUtility.GetCorrespondingObjectFromSource(variant);
            while (src != null)
            {
                if (AssetDatabase.GetAssetPath(src) == basePath) return true;
                src = PrefabUtility.GetCorrespondingObjectFromSource(src);
            }
            return false;
        }

        // A row that keeps a variant's own value (what it shows on Halloween) for a base row.
        private static bool Current(GameObject variant, ThemeSwap s, out ThemeSwap pin)
        {
            pin = null;
            var part = ThemeMenu.FindPart(variant.transform, s.path);
            if (part == null) return false;
            Object target = s.component switch
            {
                "GameObject" => part.gameObject,
                "MeshFilter" => part.GetComponent<MeshFilter>(),
                "Renderer" => part.GetComponent<Renderer>(),
                "BoxCollider" => part.GetComponent<BoxCollider>(),
                _ => null,
            };
            if (target == null) return false;
            var p = new SerializedObject(target).FindProperty(s.property);
            if (p == null) return false; // a slot the variant doesn't have
            string note = Note + ": PlayGround keeps its basket";
            switch (s.kind)
            {
                case ThemeValueKind.Object: pin = Spec(s.path, s.component, s.property, s.kind, p.objectReferenceValue, 0f, note); break;
                case ThemeValueKind.Active: pin = Spec(s.path, s.component, s.property, s.kind, null, p.boolValue ? 1f : 0f, note); break;
                case ThemeValueKind.Float:
                    pin = Spec(s.path, s.component, s.property, s.kind, null, p.propertyType == SerializedPropertyType.Integer || p.propertyType == SerializedPropertyType.ArraySize ? p.intValue : p.floatValue, note);
                    break;
                default: return false;
            }
            return true;
        }

        private static ThemeSwap Spec(string part, string component, string property, ThemeValueKind kind, Object obj, float number, string note) =>
            new() { path = part, component = component, property = property, kind = kind, themeObject = obj, themeFloat = number, note = note };

        private static string Key(Object asset, ThemeSwap s) =>
            (asset != null ? asset.GetInstanceID().ToString() : "null") + "|" + s.path + "|" + s.component + "|" + s.property;

        private static string Log(string why)
        {
            Debug.LogWarning($"{Tag} {why}");
            return $"{Tag} {why}";
        }
    }
}
