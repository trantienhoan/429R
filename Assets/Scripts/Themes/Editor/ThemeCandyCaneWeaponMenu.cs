using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Game.Combat.EditorTools;
using Game.Inventory;
using Game.Themes;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 23 Candy Cane Weapon (user, 2026-12-09: "Make the Candy cone a
    /// grabbable Weapon, can be drop from gift boxes and buy on shop like normal weapon, almost same stat as broom").
    /// - The cane: the rooftop's decor candy cane (Xmas_Decor/Xmas_Candy_Cane) without its snowy base, at 0.75 its size
    ///   (0.89 m long, 10 cm thick: as long as the bat), its end at the pivot, the hook up
    ///   (Models/Candy_Cane_Weapon.asset, with its four broken bits: three of the stick and the hook).
    /// - Prefabs/Weapon/Weapon_Candy_Cane: a copy of Hammer_Broom (grab, physics, WeaponPower, wear Health FSM, two-hand
    ///   grip, sounds) with the cane's look (Xmas_Present_Mat), colliders (the hook, the stick), the bat's grip near its
    ///   end, the broom's numbers (Weapon Balance: power 1.4, damage 2, wear 45, toughness 4) and its own broken bits
    ///   (Items/Broken_Stuffs/Weapon_Candy_Cane_Broken_Part, a copy of Broom_Broken_Part).
    /// - An item (Data/Inventory/Items/Weapon_Candy_Cane, "Candy Cane", with an icon).
    /// - Christmas only, by theme rows (note "Candy Cane Weapon"): a row of its own in the Candy Shop at the broom's 13
    ///   candies (empty on Halloween: the shop skips it), and a place in the weapon box (Random_Weapon's WeaponArray, the
    ///   Christmas gift boxes: a second broom on Halloween).
    /// Re-runnable: the prefabs, item and meshes keep their GUIDs; the rows keep their places (a shop row or weapon-box
    /// place taken out by hand is made again at the end).
    /// </summary>
    public static class ThemeCandyCaneWeaponMenu
    {
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/23 Candy Cane Weapon";
        public const string Note = "Candy Cane Weapon";
        private const string Tag = "[Candy Cane Weapon]";

        private const string DecorFbx = ChristmasThemeSetup.ModelsFolder + "/Xmas_Decor.fbx";
        private const string DecorMesh = "Xmas_Candy_Cane";
        private const string MeshesPath = ChristmasThemeSetup.ModelsFolder + "/Candy_Cane_Weapon.asset";
        private const string MaterialPath = ChristmasThemeSetup.MaterialsFolder + "/Xmas_Present_Mat.mat";

        private const string Name = "Weapon_Candy_Cane";
        private const string Display = "Candy Cane";
        private const string PrefabPath = "Assets/Prefabs/Weapon/" + Name + ".prefab";
        private const string BrokenPath = "Assets/Prefabs/Items/Broken_Stuffs/" + Name + "_Broken_Part.prefab";
        private const string ItemPath = "Assets/Data/Inventory/Items/" + Name + ".asset";
        private const string BroomPath = "Assets/Prefabs/Weapon/Hammer_Broom.prefab";
        private const string BroomKey = "Weapon/Hammer_Broom";
        private const string BroomItemPath = "Assets/Data/Inventory/Items/Hammer_Broom.asset";
        private const string BroomBrokenPath = "Assets/Prefabs/Items/Broken_Stuffs/Broom_Broken_Part.prefab";
        private const string ShopPath = "Assets/Data/Shop/Candy Shop.asset";
        private const string RandomWeaponPath = "Assets/Prefabs/Random_Item/Random_Weapon.prefab";
        private const string WeaponArray = "WeaponArray";

        // The decor cane is 1.19 m long and 14 cm thick: at 0.75, 0.89 m and 10 cm (the bat: 0.86 m, 8 cm at its end).
        private const float Scale = 0.75f;
        // The hand's spot up the stick (the bat's), in metres from its end.
        private const float GripY = 0.12f;
        // The broom's price.
        private const int Price = 13;
        // Its snowy base (Xmas_Palette swatch; 32 swatches across): taken off.
        private const int Snow = 0;
        private const int Swatches = 32;
        // The broken bits: the stick in this many, and the hook.
        private const int StickBits = 3;

        [MenuItem(MenuPath, false, 62)]
        private static void Menu() => Build();

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Build()
        {
            var report = new StringBuilder(Tag + ":\n");
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log(report + "  not in Play mode.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) return Log(report + "  no " + MaterialPath);
            if (!WeaponBalanceMenu.Now.TryGetValue(BroomKey, out var stats)) return Log(report + "  no broom numbers in Weapon Balance.");

            var meshes = MakeMeshes(report, out float headFrom);
            if (meshes == null) return Log(report.ToString());
            var broken = MakeBroken(meshes.Skip(1).ToList(), material, report);
            if (broken == null) return Log(report.ToString());
            var prefab = MakeWeapon(meshes[0], headFrom, broken, material, stats, report);
            if (prefab == null) return Log(report.ToString());
            var item = MakeItem(prefab, report);
            InventorySetupMenu.EnsureAssets();

            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            ShopRow(pack, item, report);
            WeaponBoxRow(pack, prefab, report);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  theme now {ThemeMenu.Current}; the pack has {pack.swaps.Count} rows.");
            return Log(report.ToString());
        }

        // ---------------------------------------------------------------- the meshes

        /// <summary>The cane (index 0) and its broken bits, saved in Meshes Path. Head From: where the hook begins.</summary>
        private static List<Mesh> MakeMeshes(StringBuilder report, out float headFrom)
        {
            headFrom = 0f;
            var source = AssetDatabase.LoadAllAssetsAtPath(DecorFbx).OfType<Mesh>().FirstOrDefault(m => m.name == DecorMesh);
            if (source == null)
            {
                report.AppendLine($"  no {DecorFbx}/{DecorMesh}");
                return null;
            }
            var v = source.vertices;
            var n = source.normals;
            var uv = source.uv;
            var tris = source.triangles;
            var keep = new List<int>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                float u = (uv[tris[t]].x + uv[tris[t + 1]].x + uv[tris[t + 2]].x) / 3f;
                if (Mathf.FloorToInt(u * Swatches) == Snow) continue;
                keep.Add(tris[t]);
                keep.Add(tris[t + 1]);
                keep.Add(tris[t + 2]);
            }
            // The stick's middle (x, z) a third of the way up, and its end (the lowest point left): the pivot.
            float low = keep.Min(i => v[i].y), high = keep.Max(i => v[i].y);
            float band = low + (high - low) * 0.33f;
            var stick = keep.Where(i => Mathf.Abs(v[i].y - band) < 0.03f).Select(i => v[i]).ToList();
            var middle = new Vector3(stick.Average(p => p.x), low, stick.Average(p => p.z));
            float radius = stick.Max(p => new Vector2(p.x - middle.x, p.z - middle.z).magnitude);
            // The hook: the part out past the stick's side; its lowest point is where the head begins.
            float hookBottom = keep.Where(i => Mathf.Abs(v[i].x - middle.x) > radius * 1.6f).Select(i => v[i].y).DefaultIfEmpty(high).Min();
            headFrom = (hookBottom - low) * Scale;

            var placed = v.Select(p => (p - middle) * Scale).ToArray();
            var cane = Piece(placed, n, uv, keep, Name, Vector3.zero);
            report.AppendLine($"  cane: {tris.Length / 3 - keep.Count / 3} snow triangles off ({tris.Length / 3} -> {keep.Count / 3}), " +
                              $"{(high - low) * Scale:0.###} m long, {radius * 2f * Scale * 100f:0} cm thick, the hook from {headFrom:0.###} m");

            // Broken bits by height: the stick in Stick Bits, then the hook; each one's pivot at its own middle.
            var list = new List<Mesh> { cane };
            var bits = new List<int>[StickBits + 1];
            for (int b = 0; b < bits.Length; b++) bits[b] = new List<int>();
            for (int t = 0; t < keep.Count; t += 3)
            {
                float y = (placed[keep[t]].y + placed[keep[t + 1]].y + placed[keep[t + 2]].y) / 3f;
                int b = y >= headFrom ? StickBits : Mathf.Clamp(Mathf.FloorToInt(y / headFrom * StickBits), 0, StickBits - 1);
                bits[b].AddRange(new[] { keep[t], keep[t + 1], keep[t + 2] });
            }
            BitPlaces.Clear();
            for (int b = 0; b < bits.Length; b++)
            {
                if (bits[b].Count == 0) continue;
                var centre = Centre(placed, bits[b]);
                string name = $"{Name}_Bit_{b + 1}";
                BitPlaces[name] = centre;
                list.Add(Piece(placed, n, uv, bits[b], name, centre));
            }
            report.AppendLine($"  broken: {list.Count - 1} bits ({string.Join(", ", list.Skip(1).Select(m => m.triangles.Length / 3 + " triangles"))})");
            return SaveMeshes(MeshesPath, list);
        }

        private static Vector3 Centre(Vector3[] v, List<int> tris)
        {
            var b = new Bounds(v[tris[0]], Vector3.zero);
            foreach (int i in tris) b.Encapsulate(v[i]);
            return b.center;
        }

        // A mesh of these triangles (only the corners they use), moved so Origin is its pivot.
        private static Mesh Piece(Vector3[] v, Vector3[] n, Vector2[] uv, List<int> tris, string name, Vector3 origin)
        {
            var map = new Dictionary<int, int>();
            var pv = new List<Vector3>();
            var pn = new List<Vector3>();
            var puv = new List<Vector2>();
            var pt = new List<int>();
            foreach (int i in tris)
            {
                if (!map.TryGetValue(i, out int j))
                {
                    j = pv.Count;
                    map[i] = j;
                    pv.Add(v[i] - origin);
                    pn.Add(n.Length > i ? n[i] : Vector3.up);
                    puv.Add(uv[i]);
                }
                pt.Add(j);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(pv);
            mesh.SetNormals(pn);
            mesh.SetUVs(0, puv);
            mesh.SetTriangles(pt, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>
        /// Saves the meshes in one file (Meshes[0] its main object, named after the file). On a re-run the same mesh
        /// objects keep their file ids, the new data copied in (prefabs keep pointing at them).
        /// </summary>
        private static List<Mesh> SaveMeshes(string path, List<Mesh> meshes)
        {
            var old = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToList();
            if (old.Count == 0)
            {
                AssetDatabase.CreateAsset(meshes[0], path);
                for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], meshes[0]);
                AssetDatabase.SaveAssets();
                return meshes;
            }
            var main = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
            var saved = new List<Mesh>();
            for (int i = 0; i < meshes.Count; i++)
            {
                var m = meshes[i];
                var keep = i == 0 ? main : old.FirstOrDefault(o => o != main && o.name == m.name);
                if (keep == null)
                {
                    keep = m;
                    AssetDatabase.AddObjectToAsset(keep, main);
                }
                else
                {
                    string name = i == 0 ? fileName : m.name;
                    keep.Clear();
                    EditorUtility.CopySerialized(m, keep);
                    keep.name = name;
                    Object.DestroyImmediate(m);
                }
                EditorUtility.SetDirty(keep);
                saved.Add(keep);
            }
            AssetDatabase.SaveAssets();
            return saved;
        }

        // ---------------------------------------------------------------- the prefabs

        private static GameObject CopyOnce(string from, string to)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(to) == null) AssetDatabase.CopyAsset(from, to);
            return AssetDatabase.LoadAssetAtPath<GameObject>(to);
        }

        // The broom's broken part (its root FSM picks a crack sound, then goes; each bit falls, shrinks, goes) with the
        // cane's bits.
        private static GameObject MakeBroken(List<Mesh> bits, Material material, StringBuilder report)
        {
            if (CopyOnce(BroomBrokenPath, BrokenPath) == null)
            {
                report.AppendLine("  no " + BroomBrokenPath);
                return null;
            }
            var root = PrefabUtility.LoadPrefabContents(BrokenPath);
            try
            {
                var template = root.transform.Cast<Transform>().FirstOrDefault(t => t.GetComponent<MeshFilter>() != null);
                if (template == null)
                {
                    report.AppendLine("  " + BrokenPath + ": no bit to copy");
                    return null;
                }
                var made = new List<GameObject>();
                foreach (var bit in bits)
                {
                    var existing = root.transform.Find(bit.name);
                    var go = existing != null ? existing.gameObject : Object.Instantiate(template.gameObject, root.transform);
                    go.name = bit.name;
                    // Each bit's pivot is its middle: put it back where it was on the cane (the bits' meshes say where).
                    go.transform.localPosition = BitPlace(bit);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;
                    go.GetComponent<MeshFilter>().sharedMesh = bit;
                    go.GetComponent<MeshRenderer>().sharedMaterials = new[] { material };
                    if (go.TryGetComponent(out BoxCollider box))
                    {
                        box.center = bit.bounds.center;
                        box.size = Vector3.Max(bit.bounds.size, Vector3.one * 0.02f);
                    }
                    if (go.TryGetComponent(out Rigidbody body)) body.mass = 1f;
                    made.Add(go);
                }
                foreach (var old in root.transform.Cast<Transform>().Where(t => t.GetComponent<MeshFilter>() != null && !made.Contains(t.gameObject)).ToList())
                    Object.DestroyImmediate(old.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, BrokenPath);
                report.AppendLine($"  {BrokenPath}: {made.Count} bits");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(BrokenPath);
        }

        // Where a bit sat on the cane: each bit's mesh has its middle at its pivot, and Make Meshes keeps that middle here
        // (by the bit's name, which the saved mesh keeps).
        private static Vector3 BitPlace(Mesh bit) => BitPlaces.TryGetValue(bit.name, out var at) ? at : Vector3.zero;
        private static readonly Dictionary<string, Vector3> BitPlaces = new();

        private static GameObject MakeWeapon(Mesh mesh, float headFrom, GameObject broken, Material material,
            (float power, float damage, float health, float toughness, float stun, float knockBack) stats, StringBuilder report)
        {
            if (CopyOnce(BroomPath, PrefabPath) == null)
            {
                report.AppendLine("  no " + BroomPath);
                return null;
            }
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                root.name = Name;
                root.GetComponent<MeshFilter>().sharedMesh = mesh;
                root.GetComponent<MeshRenderer>().sharedMaterials = new[] { material };

                // Colliders: the broom's two boxes, the first round the hook (and the stick's top under it), the second
                // round the stick below it.
                var v = mesh.vertices;
                Bounds Fit(Func<Vector3, bool> keep)
                {
                    var b = new Bounds();
                    bool first = true;
                    foreach (var p in v)
                    {
                        if (!keep(p)) continue;
                        if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                        else b.Encapsulate(p);
                    }
                    return b;
                }
                var boxes = root.GetComponents<BoxCollider>();
                var head = Fit(p => p.y >= headFrom);
                var handle = Fit(p => p.y < headFrom);
                if (boxes.Length >= 2)
                {
                    boxes[0].center = head.center;
                    boxes[0].size = Vector3.Max(head.size, Vector3.one * 0.03f);
                    boxes[1].center = handle.center;
                    boxes[1].size = Vector3.Max(handle.size, Vector3.one * 0.03f);
                }

                // The grip: the bat's (the broom's hold end for end: its business end is down, the cane's hook is up).
                var attach = root.transform.Find("Attach");
                var broomAttach = AssetDatabase.LoadAssetAtPath<GameObject>(BroomPath).transform.Find("Attach");
                if (attach != null && broomAttach != null)
                {
                    attach.localPosition = new Vector3(0f, GripY, 0f);
                    attach.localRotation = WeaponBalanceMenu.PanGrip(broomAttach.localRotation, false);
                }

                // The smoke where it breaks, at the hook.
                var smoke = root.transform.Find("Smoke_Blast");
                if (smoke != null) smoke.localPosition = head.center;

                // Its broken bits.
                var spot = root.transform.Find("Broom_Broken_Part_Pos") ?? root.transform.Find(Name + "_Broken_Part_Pos");
                if (spot != null)
                {
                    spot.name = Name + "_Broken_Part_Pos";
                    foreach (var fsm in spot.GetComponents<PlayMakerFSM>())
                    {
                        if (!fsm.Fsm.Initialized) fsm.Fsm.Init(fsm);
                        foreach (var state in fsm.FsmStates)
                        {
                            state.LoadActions();
                            bool edit = false;
                            foreach (var make in state.Actions.OfType<CreateObject>())
                            {
                                make.gameObject.Value = broken;
                                edit = true;
                            }
                            if (edit) state.SaveActions();
                        }
                    }
                }

                // The broom's numbers.
                if (root.TryGetComponent(out Game.Combat.WeaponPower weapon))
                {
                    var so = new SerializedObject(weapon);
                    so.FindProperty("power").floatValue = stats.power;
                    so.FindProperty("damage").floatValue = stats.damage;
                    so.FindProperty("stunSeconds").floatValue = stats.stun;
                    so.FindProperty("knockBackTimes").floatValue = stats.knockBack;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (var fsm in root.GetComponents<PlayMakerFSM>())
                {
                    if (fsm.FsmName == "Health") SetFsmFloat(fsm, "health", stats.health);
                }
                if (root.TryGetComponent(out Game.Combat.EnemyHitDamage hits))
                {
                    var so = new SerializedObject(hits);
                    so.FindProperty("toughness").floatValue = stats.toughness;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                report.AppendLine($"  {PrefabPath}: the broom's numbers (power {stats.power}, damage {stats.damage}, wear {stats.health}, " +
                                  $"toughness {stats.toughness}), grip {GripY} m up, hook box from {headFrom:0.##} m");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        private static void SetFsmFloat(PlayMakerFSM fsm, string name, float value)
        {
            var so = new SerializedObject(fsm);
            var floats = so.FindProperty("fsm.variables.floatVariables");
            for (int i = 0; floats != null && i < floats.arraySize; i++)
            {
                var v = floats.GetArrayElementAtIndex(i);
                if (v.FindPropertyRelative("name").stringValue == name) v.FindPropertyRelative("value").floatValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- the item, the shop, the weapon box

        private static ItemDefinition MakeItem(GameObject prefab, StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemPath) == null) AssetDatabase.CopyAsset(BroomItemPath, ItemPath);
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemPath);
            var so = new SerializedObject(item);
            so.FindProperty("id").stringValue = Name;
            so.FindProperty("displayName").stringValue = Display;
            so.FindProperty("worldPrefab").objectReferenceValue = prefab;
            so.FindProperty("icon").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
            bool drawn = PrefabIconMaker.MakeNow(prefab, item);
            if (!drawn) PrefabIconMaker.Queue(prefab, item);
            report.AppendLine($"  item {Display}{(drawn ? " + icon" : " (icon queued)")}");
            return item;
        }

        private static int SlotIn(string property)
        {
            var match = Regex.Match(property ?? "", @"\[(\d+)\][^\[]*$");
            return match.Success ? int.Parse(match.Groups[1].Value) : -1;
        }

        // Its own row in the Candy Shop: empty on Halloween (the shop skips empty rows), the cane at Christmas.
        private static void ShopRow(ThemePack pack, ItemDefinition item, StringBuilder report)
        {
            var shop = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ShopPath);
            if (shop == null) { report.AppendLine("  no " + ShopPath); return; }
            var row = pack.swaps.FirstOrDefault(r => r.asset == shop && r.note != null && r.note.StartsWith(Note));
            var so = new SerializedObject(shop);
            var list = so.FindProperty("entries");
            int at = row != null ? SlotIn(row.property) : -1;
            if (row != null && (at < 0 || at >= list.arraySize))
            {
                pack.swaps.Remove(row);
                row = null;
                at = -1;
            }
            if (at < 0)
            {
                at = list.arraySize;
                list.arraySize++;
                var made = list.GetArrayElementAtIndex(at);
                made.FindPropertyRelative("item").objectReferenceValue = null; // Halloween's value: the row records it
                made.FindPropertyRelative("stock").intValue = 0;
            }
            list.GetArrayElementAtIndex(at).FindPropertyRelative("price").intValue = Price;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shop);
            AssetDatabase.SaveAssetIfDirty(shop);
            ThemeMenu.SetOnAsset(pack, shop, $"entries.Array.data[{at}].item", ThemeValueKind.Object, item, note: Note + ": in the shop");
            report.AppendLine($"  shop: row {at}, {Price} candies (Christmas only)");
        }

        // A place in the weapon box (the gift boxes): a second broom on Halloween, the cane at Christmas.
        private static void WeaponBoxRow(ThemePack pack, GameObject cane, StringBuilder report)
        {
            var box = AssetDatabase.LoadAssetAtPath<GameObject>(RandomWeaponPath);
            var broom = AssetDatabase.LoadAssetAtPath<GameObject>(BroomPath);
            if (box == null || broom == null) { report.AppendLine("  no " + RandomWeaponPath); return; }
            var row = pack.swaps.FirstOrDefault(r => r.asset == box && r.note != null && r.note.StartsWith(Note));
            string property = null;
            var root = PrefabUtility.LoadPrefabContents(RandomWeaponPath);
            try
            {
                foreach (var fsm in root.GetComponents<PlayMakerFSM>())
                {
                    var so = new SerializedObject(fsm);
                    var arrays = so.FindProperty("fsm.variables.arrayVariables");
                    for (int i = 0; arrays != null && i < arrays.arraySize; i++)
                    {
                        var variable = arrays.GetArrayElementAtIndex(i);
                        if (variable.FindPropertyRelative("name").stringValue != WeaponArray) continue;
                        var refs = variable.FindPropertyRelative("objectReferences");
                        int at = row != null ? SlotIn(row.property) : -1;
                        if (row != null && (at < 0 || at >= refs.arraySize))
                        {
                            pack.swaps.Remove(row);
                            row = null;
                            at = -1;
                        }
                        if (at < 0)
                        {
                            at = refs.arraySize;
                            refs.arraySize++;
                            refs.GetArrayElementAtIndex(at).objectReferenceValue = broom; // Halloween's value
                            so.ApplyModifiedPropertiesWithoutUndo();
                            PrefabUtility.SaveAsPrefabAsset(root, RandomWeaponPath);
                        }
                        property = $"fsm.variables.arrayVariables.Array.data[{i}].objectReferences.Array.data[{at}]";
                        report.AppendLine($"  weapon box: place {at} of {refs.arraySize} (Christmas only; Halloween: the broom)");
                    }
                    if (property != null) break;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            if (property == null) { report.AppendLine($"  {RandomWeaponPath}: no {WeaponArray}"); return; }
            ThemeMenu.SetOnPrefab(pack, RandomWeaponPath, "", "PlayMakerFSM", property, ThemeValueKind.Object, cane,
                note: Note + ": in the weapon box");
        }

        private static string Log(string text)
        {
            Debug.Log(text);
            return text;
        }
    }
}
