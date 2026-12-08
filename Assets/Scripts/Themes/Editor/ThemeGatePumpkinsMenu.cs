using System.Collections.Generic;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 8 Gate 1 Pumpkins (user, 2026-12-08: "the gates stay Halloween", so
    /// gate 1 drops PUMPKINS at Christmas, not snowballs; the house keeps the snowballs). Run on Halloween, re-runnable:
    /// - Gate copies, out of every theme's swaps (the Christmas setup keeps "/Gates/" prefabs as they are):
    ///   Prefabs/Gates/Pumpkin_On_Tree_Gate (a copy of Pumpkin_On_Tree; same ingredient id and LiveLimit group, so the
    ///   recipe, the 42-pumpkin limit and the name checks treat it as the tree pumpkin) and Prefabs/Gates/
    ///   pumpkin_2_Drop_Gate (its broken pieces; the gate pumpkin's FSMs make these).
    /// - Gate 1's own users make the gate pumpkin: the cauldron (Fire_Woods_n_Cauldron: the recipe's pumpkin and the
    ///   spare one it spits out) and the PlayGround furniture's pieces (PG_Bench_Drop, PG_Table_2_Drop,
    ///   Wood_Barrel2_Drop, Giant_Skul_Drop: each piece becomes a pumpkin as it goes).
    /// - The house furniture in gate 1's junk piles and props breaks into the house's own pieces (shared with the house),
    ///   so Pumpkin_On_Tree and pumpkin_2_Drop get a ThemeGateTwin: made while gate 1 is out, they wear the gate copy's
    ///   look (Christmas only; on Halloween both look the same).
    /// Prefabs and new assets only, no scene change. A copy is made once; delete it to make it again.
    /// </summary>
    public static class ThemeGatePumpkinsMenu
    {
        private const string Tag = "[Gate 1 Pumpkins]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/8 Gate 1 Pumpkins";
        public const string Pumpkin = "Assets/Prefabs/Items/Breakable/Pumpkin_On_Tree.prefab";
        public const string Drop = "Assets/Prefabs/Items/Broken_Stuffs/pumpkin_2_Drop.prefab";
        public const string GatePumpkin = "Assets/Prefabs/Gates/Pumpkin_On_Tree_Gate.prefab";
        public const string GateDrop = "Assets/Prefabs/Gates/pumpkin_2_Drop_Gate.prefab";

        /// <summary>Gate 1's own prefabs (used nowhere else) that make a Pumpkin_On_Tree: they make the gate's.</summary>
        public static readonly string[] GateUsers =
        {
            "Assets/Prefabs/PlayGround/Fire_Woods_n_Cauldron.prefab",
            "Assets/Prefabs/Items/Broken_Stuffs/PG_Bench_Drop.prefab",
            "Assets/Prefabs/Items/Broken_Stuffs/PG_Table_2_Drop.prefab",
            "Assets/Prefabs/Items/Broken_Stuffs/Wood_Barrel2_Drop.prefab",
            "Assets/Prefabs/Items/Broken_Stuffs/Giant_Skul_Drop.prefab",
        };

        [MenuItem(MenuPath, false, 47)]
        private static void RunMenu() => Run();

        public static string Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween): the copies must be the Halloween pumpkin.");
            var report = new StringBuilder($"{Tag}\n");
            var pumpkin = AssetDatabase.LoadAssetAtPath<GameObject>(Pumpkin);
            var drop = AssetDatabase.LoadAssetAtPath<GameObject>(Drop);
            if (pumpkin == null || drop == null) return Log($"missing {Pumpkin} or {Drop}.");
            foreach (var source in new[] { pumpkin, drop })
                foreach (var mf in source.GetComponentsInChildren<MeshFilter>(true))
                {
                    string at = mf.sharedMesh != null ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "";
                    if (at.StartsWith("Assets/Themes/")) return Log($"{source.name} wears a theme mesh ({at}): switch to Halloween first.");
                }

            // 1. The gate copies (once).
            var gateDrop = CopyOnce(Drop, GateDrop, report);
            var gatePumpkin = CopyOnce(Pumpkin, GatePumpkin, report);
            if (gateDrop == null || gatePumpkin == null)
            {
                Debug.LogWarning(report.ToString());
                return report.ToString();
            }

            // 2. The copies: no twin of their own; the gate pumpkin breaks into the gate pieces.
            Edit(GateDrop, root => DropTwin(root), report);
            Edit(GatePumpkin, root => DropTwin(root) + Repoint(root, drop, gateDrop), report);

            // 3. The house's pumpkin and pieces wear the gate look while gate 1 is out.
            Edit(Pumpkin, root => SetTwin(root, gatePumpkin), report);
            Edit(Drop, root => SetTwin(root, gateDrop), report);

            // 4. Gate 1's own users make the gate pumpkin.
            foreach (var path in GateUsers)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    report.AppendLine($"  {path}: not found, skipped");
                    continue;
                }
                Edit(path, root => Repoint(root, pumpkin, gatePumpkin), report);
            }

            // 5. The copies must stay out of every theme pack.
            var pack = ThemeMenu.Pack(ThemeState.Christmas, false);
            int rows = 0;
            if (pack != null)
                foreach (var row in pack.swaps)
                    if (row.asset == gatePumpkin || row.asset == gateDrop) rows++;
            report.AppendLine($"  Christmas rows on the gate copies: {rows} (must be 0).");
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
            return report.ToString();
        }

        private static GameObject CopyOnce(string from, string to, StringBuilder report)
        {
            var have = AssetDatabase.LoadAssetAtPath<GameObject>(to);
            if (have != null)
            {
                report.AppendLine($"  {to}: there already (kept)");
                return have;
            }
            if (!AssetDatabase.CopyAsset(from, to))
            {
                report.AppendLine($"  {to}: copy from {from} FAILED");
                return null;
            }
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceSynchronousImport);
            report.AppendLine($"  {to}: made (a copy of {from})");
            return AssetDatabase.LoadAssetAtPath<GameObject>(to);
        }

        // Opens a prefab, runs Change (returns what changed, "" = nothing), saves only if something did.
        private static void Edit(string path, System.Func<GameObject, string> change, StringBuilder report)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                string what = change(root);
                if (string.IsNullOrEmpty(what))
                {
                    report.AppendLine($"  {path}: as wanted already");
                    return;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                report.AppendLine($"  {path}: {what.Trim()}");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static string DropTwin(GameObject root)
        {
            int n = 0;
            foreach (var twin in root.GetComponentsInChildren<ThemeGateTwin>(true))
            {
                Object.DestroyImmediate(twin, true);
                n++;
            }
            return n > 0 ? $"{n} ThemeGateTwin taken off; " : "";
        }

        private static string SetTwin(GameObject root, GameObject gateCopy)
        {
            var twin = root.GetComponent<ThemeGateTwin>();
            if (twin != null && twin.gateTwin == gateCopy) return "";
            bool added = twin == null;
            if (added) twin = root.AddComponent<ThemeGateTwin>();
            twin.gateTwin = gateCopy;
            return (added ? "ThemeGateTwin added" : "ThemeGateTwin re-set") + $" (twin {gateCopy.name}); ";
        }

        /// <summary>
        /// Every reference to From in the prefab becomes To: PlayMaker actions (Create Object ...) through PlayMaker's own
        /// action data, other components' object fields through their serialized properties.
        /// </summary>
        private static string Repoint(GameObject root, GameObject from, GameObject to)
        {
            int actions = 0, fields = 0;
            foreach (var fsm in root.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                // Only FSMs that hold From: Init preprocesses an FSM (its saved flags change), so leave the others be.
                if (!Holds(fsm, from)) continue;
                fsm.Fsm.Init(fsm);
                bool any = false;
                foreach (var state in fsm.Fsm.States)
                {
                    state.LoadActions();
                    bool changed = false;
                    foreach (var action in state.Actions)
                        foreach (var field in action.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                        {
                            if (field.FieldType != typeof(HutongGames.PlayMaker.FsmGameObject)) continue;
                            var value = field.GetValue(action) as HutongGames.PlayMaker.FsmGameObject;
                            if (value == null || value.UseVariable || value.Value != from) continue;
                            value.Value = to;
                            changed = true;
                            actions++;
                        }
                    if (!changed) continue;
                    state.SaveActions();
                    any = true;
                }
                if (any) EditorUtility.SetDirty(fsm);
            }
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null || c is PlayMakerFSM || c is Transform) continue;
                var so = new SerializedObject(c);
                var it = so.GetIterator();
                bool changed = false;
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue != from) continue;
                    it.objectReferenceValue = to;
                    changed = true;
                    fields++;
                }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (actions + fields == 0) return "";
            return $"{from.name} -> {to.name} in {actions} PlayMaker action(s), {fields} field(s); ";
        }

        // Whether the component's saved data points at the object.
        private static bool Holds(Component c, Object target)
        {
            var it = new SerializedObject(c).GetIterator();
            while (it.Next(true))
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == target) return true;
            return false;
        }

        private static string Log(string why)
        {
            Debug.LogWarning($"{Tag} {why}");
            return $"{Tag} {why}";
        }
    }
}
