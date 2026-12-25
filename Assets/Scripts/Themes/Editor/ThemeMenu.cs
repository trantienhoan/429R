using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Themes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas / Halloween (user, 2026-12-07: a Christmas event before the 25th, other
    /// themes later, Halloween must come back). Christmas writes every row of Data/Themes/Christmas Theme.asset into its
    /// prefab or asset; Halloween writes the recorded Halloween values back, and where the Halloween value came from a
    /// nested prefab or a model (no override), it takes the override away again, so the prefab file is as it was.
    ///
    /// Safe both ways:
    /// - A row whose theme value isn't made yet is skipped.
    /// - Going to the theme, a value that is neither the recorded Halloween nor the theme value (someone changed the
    ///   prefab since) becomes the new Halloween value, so going back keeps that change.
    /// - Going back, a value that isn't the theme value (someone changed it during the theme) is left as it is and
    ///   reported.
    /// - Nothing is renamed or copied, so FSMs and code that find things by name don't notice.
    ///
    /// Theme > Check lists every row as Halloween, theme or changed. Setup menus add rows with the Set* helpers, which
    /// record the Halloween value the first time. A menu that rebuilds a prefab (Set Up Pumpkin Sparring ...) puts the
    /// Halloween look back on what it rebuilds: run Theme > Christmas again after it.
    /// </summary>
    public static class ThemeMenu
    {
        private const string Tag = "[Theme]";
        public const string PacksFolder = "Assets/Data/Themes";
        public const string ChristmasPackPath = PacksFolder + "/Christmas Theme.asset";
        private const string StatePath = "Assets/Resources/" + ThemeState.ResourcePath + ".asset";
        private const string MenuRoot = "Tools/429 Game/Theme/";

        // ---------------------------------------------------------------- menus

        [MenuItem(MenuRoot + "Christmas", false, 1)]
        private static void ChristmasMenu() => Switch(ThemeState.Christmas);

        [MenuItem(MenuRoot + "Halloween", false, 2)]
        private static void HalloweenMenu() => Switch(ThemeState.Halloween);

        [MenuItem(MenuRoot + "Christmas", true)]
        private static bool ChristmasValidate()
        {
            Menu.SetChecked(MenuRoot + "Christmas", Current == ThemeState.Christmas);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem(MenuRoot + "Halloween", true)]
        private static bool HalloweenValidate()
        {
            Menu.SetChecked(MenuRoot + "Halloween", Current == ThemeState.Halloween);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem(MenuRoot + "Check", false, 20)]
        public static string Check()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{Tag} Now: {Current}.");
            foreach (var pack in AllPacks())
            {
                int halloween = 0, theme = 0, notMade = 0;
                var odd = new List<string>();
                foreach (var row in pack.swaps)
                {
                    if (!row.IsComplete) { odd.Add("  incomplete: " + row.Label); continue; }
                    if (!TryRead(row, out var now, out string why)) { odd.Add("  not found: " + row.Label + " (" + why + ")"); continue; }
                    bool isH = Same(row.kind, now, HalloweenValue(row));
                    bool isT = row.HasThemeValue && Same(row.kind, now, ThemeValue(row));
                    if (!row.HasThemeValue) notMade++;
                    if (isT) theme++;
                    else if (isH) halloween++;
                    else odd.Add("  changed: " + row.Label + " = " + Show(row.kind, now));
                }
                sb.AppendLine($"{Tag} {pack.themeName}: {pack.swaps.Count} rows, {theme} on {pack.themeName}, {halloween} on Halloween, {notMade} not made yet, {odd.Count} other.");
                foreach (var line in odd) sb.AppendLine(line);
            }
            Debug.Log(sb.ToString());
            return sb.ToString();
        }

        // ---------------------------------------------------------------- state

        /// <summary>The theme the prefabs are in now (Halloween when nothing was ever switched).</summary>
        public static string Current
        {
            get
            {
                var state = AssetDatabase.LoadAssetAtPath<ThemeState>(StatePath);
                return state != null && !string.IsNullOrEmpty(state.current) ? state.current : ThemeState.Halloween;
            }
        }

        private static void SetCurrent(string theme)
        {
            var state = AssetDatabase.LoadAssetAtPath<ThemeState>(StatePath);
            if (state == null)
            {
                state = ScriptableObject.CreateInstance<ThemeState>();
                AssetDatabase.CreateAsset(state, StatePath);
            }
            state.current = theme;
            EditorUtility.SetDirty(state);
        }

        /// <summary>The pack of a theme (made when Create is on).</summary>
        public static ThemePack Pack(string theme, bool create = true)
        {
            var found = AllPacks().FirstOrDefault(p => string.Equals(p.themeName, theme, StringComparison.OrdinalIgnoreCase));
            if (found != null || !create) return found;
            if (!AssetDatabase.IsValidFolder(PacksFolder)) AssetDatabase.CreateFolder("Assets/Data", "Themes");
            var pack = ScriptableObject.CreateInstance<ThemePack>();
            pack.themeName = theme;
            AssetDatabase.CreateAsset(pack, PacksFolder + "/" + theme + " Theme.asset");
            AssetDatabase.SaveAssets();
            return pack;
        }

        private static IEnumerable<ThemePack> AllPacks() =>
            AssetDatabase.FindAssets("t:" + nameof(ThemePack), new[] { PacksFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<ThemePack>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null);

        // ---------------------------------------------------------------- switching

        /// <summary>Dresses the game in Theme (Halloween = every pack back). Returns the report.</summary>
        public static string Switch(string theme)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Fail("not in Play mode.");
            if (EditorApplication.isCompiling) return Fail("wait for the compile to end.");
            string before = Current;
            var report = new StringBuilder();
            var packs = AllPacks().ToList();
            var target = theme == ThemeState.Halloween ? null : packs.FirstOrDefault(p =>
                string.Equals(p.themeName, theme, StringComparison.OrdinalIgnoreCase));
            if (theme != ThemeState.Halloween && target == null) return Fail($"no pack for {theme} in {PacksFolder}.");

            // Every prefab the switch touches, to make sure none is open in Prefab Mode with unsaved changes.
            var touched = packs.SelectMany(p => p.swaps).Select(r => r.asset).OfType<GameObject>()
                .Select(AssetDatabase.GetAssetPath).ToHashSet();
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            string reopen = null;
            if (stage != null && touched.Contains(stage.assetPath))
            {
                if (stage.scene.isDirty) return Fail($"save or close {stage.assetPath} in Prefab Mode first.");
                reopen = stage.assetPath;
                StageUtility.GoToMainStage();
            }

            try
            {
                // The pack that's on now goes back first (only the one on, so two packs never undo each other).
                var on = packs.FirstOrDefault(p => string.Equals(p.themeName, before, StringComparison.OrdinalIgnoreCase));
                if (on != null && on != target) report.Append(Apply(on, false));
                if (target != null) report.Append(Apply(target, true));
                SetCurrent(theme);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (reopen != null) PrefabStageUtility.OpenPrefab(reopen);
            }
            string text = $"{Tag} {before} -> {theme}.\n" + report;
            Debug.Log(text);
            return text;
        }

        private static string Fail(string why)
        {
            Debug.LogError($"{Tag} Can't switch: {why}");
            return "FAILED: " + why;
        }

        /// <summary>
        /// Writes a pack's theme values (ToTheme) or its Halloween values. Rows go back in reverse order, so a slot a
        /// size row added is emptied before the size row takes it away. A prefab goes before its variants, both
        /// ways, and what a variant only inherits is never recorded as its own Halloween look: it follows the prefab it
        /// comes from (2026-12-25, the red mini bosses are variants of the green ones). Returns a short report.
        /// </summary>
        public static string Apply(ThemePack pack, bool toTheme, IList<ThemeSwap> only = null)
        {
            // Always closes its progress bar: the row setters (SetMaterials, SetOnPrefab, ...) call Apply outside Switch,
            // and their "Theme" bar once stayed up for hours (2026-12-09, Boss_Area.prefab).
            try { return ApplyRows(pack, toTheme, only); }
            finally { Replaced.Clear(); EditorUtility.ClearProgressBar(); }
        }

        private static string ApplyRows(ThemePack pack, bool toTheme, IList<ThemeSwap> only)
        {
            var rows = (only ?? pack.swaps).Where(r => r.IsComplete && r.HasThemeValue).ToList();
            if (!toTheme) rows.Reverse();
            int changed = 0, same = 0, skipped = (only ?? pack.swaps).Count - rows.Count, files = 0;
            var problems = new List<string>();
            bool packDirty = false;
            var groups = rows.GroupBy(r => r.asset).OrderBy(g => Depth(g.Key)).ToList();
            for (int g = 0; g < groups.Count; g++)
            {
                var asset = groups[g].Key;
                string path = AssetDatabase.GetAssetPath(asset);
                EditorUtility.DisplayProgressBar("Theme", (toTheme ? pack.themeName : "Halloween") + ": " + path, (float)g / groups.Count);
                int before = changed;
                if (asset is GameObject)
                {
                    var root = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        foreach (var row in groups[g])
                        {
                            var target = Find(root, row, out string why);
                            if (target == null) { problems.Add("not found: " + row.Label + " (" + why + ")"); continue; }
                            var result = SetSerialized(target, row, toTheme, ref packDirty);
                            Count(result, row, ref changed, ref same, problems);
                        }
                        if (changed > before) PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
                else
                {
                    foreach (var row in groups[g])
                    {
                        var result = asset is Material m ? SetMaterial(m, row, toTheme, ref packDirty)
                                                          : SetSerialized(asset, row, toTheme, ref packDirty);
                        Count(result, row, ref changed, ref same, problems);
                    }
                    if (changed > before) EditorUtility.SetDirty(asset);
                }
                if (changed > before) files++;
            }
            if (packDirty) EditorUtility.SetDirty(pack);
            var sb = new StringBuilder();
            sb.AppendLine($"  {pack.themeName} {(toTheme ? "on" : "off")}: {changed} values changed in {files} files, {same} already right, {skipped} not made yet, {problems.Count} problems.");
            foreach (var p in problems) sb.AppendLine("    " + p);
            return sb.ToString();
        }

        /// <summary>How many prefabs deep this one is made (a variant, or one with others inside, is deeper than its sources).</summary>
        private static int Depth(Object asset)
        {
            if (asset is not GameObject root) return 0;
            int most = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                int depth = 0;
                for (var from = PrefabUtility.GetCorrespondingObjectFromSource(t); from != null; from = PrefabUtility.GetCorrespondingObjectFromSource(from)) depth++;
                most = Mathf.Max(most, depth);
            }
            return most;
        }

        private enum Result { Changed, Same, Other, Missing }

        private static void Count(Result result, ThemeSwap row, ref int changed, ref int same, List<string> problems)
        {
            if (result == Result.Changed) changed++;
            else if (result == Result.Same) same++;
            else if (result == Result.Other) problems.Add("changed by hand during the theme, left as it is: " + row.Label);
            else problems.Add("property not found: " + row.Label);
        }

        // ---------------------------------------------------------------- values

        private struct Value { public Object o; public Color c; public float f; }

        private static Value HalloweenValue(ThemeSwap r) => new() { o = r.halloweenObject, c = r.halloweenColor, f = r.halloweenFloat };
        private static Value ThemeValue(ThemeSwap r) => new() { o = r.themeObject, c = r.themeColor, f = r.themeFloat };

        // The theme value a row had before a setup menu gave it another one, while that theme was on: the asset still holds
        // it, and it isn't a new Halloween look (2026-12-25: 4 spiders had a snow material recorded as their Halloween one).
        private static readonly Dictionary<ThemeSwap, Value> Replaced = new();

        private static void SetThemeValue(ThemeSwap row, ThemeValueKind kind, Value to)
        {
            if (row.HasThemeValue && row.kind == kind && !Same(kind, ThemeValue(row), to)) Replaced[row] = ThemeValue(row);
            row.kind = kind;
            row.themeObject = to.o; row.themeColor = to.c; row.themeFloat = to.f;
        }

        private static bool IsOldThemeValue(ThemeSwap row, Value now) =>
            Replaced.TryGetValue(row, out var was) && Same(row.kind, now, was);

        private static bool Same(ThemeValueKind kind, Value a, Value b) => kind switch
        {
            ThemeValueKind.Object => a.o == b.o,
            ThemeValueKind.Color => Mathf.Abs(a.c.r - b.c.r) < 1e-4f && Mathf.Abs(a.c.g - b.c.g) < 1e-4f &&
                                    Mathf.Abs(a.c.b - b.c.b) < 1e-4f && Mathf.Abs(a.c.a - b.c.a) < 1e-4f,
            ThemeValueKind.Active => (a.f > 0.5f) == (b.f > 0.5f),
            _ => Mathf.Abs(a.f - b.f) < 1e-5f,
        };

        private static string Show(ThemeValueKind kind, Value v) => kind switch
        {
            ThemeValueKind.Object => v.o != null ? v.o.name : "None",
            ThemeValueKind.Color => v.c.ToString(),
            ThemeValueKind.Active => v.f > 0.5f ? "on" : "off",
            _ => v.f.ToString("0.###"),
        };

        private static Value Read(SerializedProperty p, ThemeValueKind kind) => kind switch
        {
            ThemeValueKind.Object => new Value { o = p.objectReferenceValue },
            ThemeValueKind.Color => new Value { c = p.colorValue },
            ThemeValueKind.Active => new Value { f = p.boolValue ? 1f : 0f },
            _ => new Value { f = ReadNumber(p) },
        };

        // Float rows also carry whole numbers (an array's size: m_Materials.Array.size) and true/false.
        private static float ReadNumber(SerializedProperty p) => p.propertyType switch
        {
            SerializedPropertyType.Integer or SerializedPropertyType.ArraySize or SerializedPropertyType.LayerMask => p.intValue,
            SerializedPropertyType.Boolean => p.boolValue ? 1f : 0f,
            SerializedPropertyType.Enum => p.enumValueIndex,
            _ => p.floatValue,
        };

        private static void Write(SerializedProperty p, ThemeValueKind kind, Value v)
        {
            switch (kind)
            {
                case ThemeValueKind.Object: p.objectReferenceValue = v.o; break;
                case ThemeValueKind.Color: p.colorValue = v.c; break;
                case ThemeValueKind.Active: p.boolValue = v.f > 0.5f; break;
                default:
                    switch (p.propertyType)
                    {
                        case SerializedPropertyType.Integer:
                        case SerializedPropertyType.ArraySize:
                        case SerializedPropertyType.LayerMask: p.intValue = Mathf.RoundToInt(v.f); break;
                        case SerializedPropertyType.Boolean: p.boolValue = v.f > 0.5f; break;
                        case SerializedPropertyType.Enum: p.enumValueIndex = Mathf.RoundToInt(v.f); break;
                        default: p.floatValue = v.f; break;
                    }
                    break;
            }
        }

        /// <summary>An array slot ("m_Materials.Array.data[1]"): it may not exist on Halloween (a size row adds it).</summary>
        private static bool IsArraySlot(string property) => property != null && property.Contains(".Array.data[");

        private static Result SetSerialized(Object target, ThemeSwap row, bool toTheme, ref bool packDirty)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(row.property);
            if (p == null) return IsArraySlot(row.property) && !toTheme ? Result.Same : Result.Missing; // slot gone = Halloween
            var now = Read(p, row.kind);
            var halloween = HalloweenValue(row);
            var theme = ThemeValue(row);
            if (toTheme)
            {
                if (Same(row.kind, now, theme)) return Result.Same;
                // A slot that didn't exist on Halloween holds whatever the size row copied into it: not a Halloween value.
                bool newSlot = IsArraySlot(row.property) && row.kind == ThemeValueKind.Object && row.halloweenObject == null;
                if (p.isInstantiatedPrefab && !p.prefabOverride)
                {
                    // Not its own value: it follows the prefab it comes from, on Halloween too.
                    if (row.halloweenWasOverride) { row.halloweenWasOverride = false; packDirty = true; }
                }
                else if (!newSlot && !Same(row.kind, now, halloween) && !IsOldThemeValue(row, now))
                {
                    // Changed since it was recorded: that's the Halloween look now.
                    Debug.Log($"{Tag} {row.Label}: Halloween value is now {Show(row.kind, now)} (was {Show(row.kind, halloween)}).");
                    row.halloweenObject = now.o; row.halloweenColor = now.c; row.halloweenFloat = now.f;
                    row.halloweenWasOverride = p.prefabOverride;
                    packDirty = true;
                }
                Write(p, row.kind, theme);
                so.ApplyModifiedPropertiesWithoutUndo();
                return Result.Changed;
            }

            // Not its own value on Halloween: it follows the prefab it comes from (that one went back already).
            bool follows = !row.halloweenWasOverride && p.isInstantiatedPrefab;
            if (follows && !p.prefabOverride) return Result.Same;
            bool right = Same(row.kind, now, halloween);
            if (!right && !Same(row.kind, now, theme)) return Result.Other;
            if (follows)
            {
                PrefabUtility.RevertPropertyOverride(p, InteractionMode.AutomatedAction);
                return Result.Changed;
            }
            if (right) return Result.Same;
            Write(p, row.kind, halloween);
            so.ApplyModifiedPropertiesWithoutUndo();
            return Result.Changed;
        }

        private static bool ReadMaterial(Material m, ThemeSwap row, out Value v)
        {
            v = default;
            if (!m.HasProperty(row.property)) return false;
            switch (row.kind)
            {
                case ThemeValueKind.Object: v.o = m.GetTexture(row.property); break;
                case ThemeValueKind.Color: v.c = m.GetColor(row.property); break;
                default: v.f = m.GetFloat(row.property); break;
            }
            return true;
        }

        private static void WriteMaterial(Material m, ThemeSwap row, Value v)
        {
            switch (row.kind)
            {
                case ThemeValueKind.Object: m.SetTexture(row.property, v.o as Texture); break;
                case ThemeValueKind.Color: m.SetColor(row.property, v.c); break;
                default: m.SetFloat(row.property, v.f); break;
            }
        }

        private static Result SetMaterial(Material m, ThemeSwap row, bool toTheme, ref bool packDirty)
        {
            if (!ReadMaterial(m, row, out var now)) return Result.Missing;
            var halloween = HalloweenValue(row);
            var theme = ThemeValue(row);
            if (toTheme)
            {
                if (Same(row.kind, now, theme)) return Result.Same;
                if (!Same(row.kind, now, halloween) && !IsOldThemeValue(row, now))
                {
                    Debug.Log($"{Tag} {row.Label}: Halloween value is now {Show(row.kind, now)} (was {Show(row.kind, halloween)}).");
                    row.halloweenObject = now.o; row.halloweenColor = now.c; row.halloweenFloat = now.f;
                    packDirty = true;
                }
                WriteMaterial(m, row, theme);
                return Result.Changed;
            }
            if (Same(row.kind, now, halloween)) return Result.Same;
            if (!Same(row.kind, now, theme)) return Result.Other;
            WriteMaterial(m, row, halloween);
            return Result.Changed;
        }

        private static bool TryRead(ThemeSwap row, out Value v, out string why)
        {
            v = default; why = "";
            if (row.asset is Material m)
            {
                why = "no shader property";
                return ReadMaterial(m, row, out v);
            }
            if (row.asset is GameObject)
            {
                var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(row.asset));
                try
                {
                    var target = Find(root, row, out why);
                    if (target == null) return false;
                    var p = new SerializedObject(target).FindProperty(row.property);
                    if (p == null && IsArraySlot(row.property)) return true; // a slot only the theme adds: None now
                    if (p == null) { why = "no property"; return false; }
                    v = Read(p, row.kind);
                    return true;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var q = new SerializedObject(row.asset).FindProperty(row.property);
            if (q == null) { why = "no property"; return false; }
            v = Read(q, row.kind);
            return true;
        }

        /// <summary>
        /// A part by path from the root ("" = the root). A name shared by siblings carries its place among them:
        /// "Candy_1#1" is the second child called Candy_1 (<see cref="PathOf"/> writes paths that way).
        /// </summary>
        public static Transform FindPart(Transform root, string path)
        {
            if (string.IsNullOrEmpty(path)) return root;
            var t = root;
            foreach (var seg in path.Split('/'))
            {
                string name = seg;
                int index = 0, hash = seg.LastIndexOf('#');
                if (hash > 0 && int.TryParse(seg.Substring(hash + 1), out int n) && t.Find(seg) == null)
                {
                    name = seg.Substring(0, hash);
                    index = n;
                }
                Transform next = null;
                for (int i = 0, k = 0; i < t.childCount; i++)
                {
                    var c = t.GetChild(i);
                    if (c.name != name) continue;
                    if (k++ == index) { next = c; break; }
                }
                if (next == null) return null;
                t = next;
            }
            return t;
        }

        /// <summary>The path <see cref="FindPart"/> reads back (siblings with one name get "#index").</summary>
        public static string PathOf(Transform t, Transform root)
        {
            var parts = new List<string>();
            for (var x = t; x != null && x != root; x = x.parent)
            {
                var parent = x.parent;
                int index = 0, same = 0;
                if (parent != null)
                    for (int i = 0; i < parent.childCount; i++)
                    {
                        var c = parent.GetChild(i);
                        if (c.name != x.name) continue;
                        if (c == x) index = same;
                        same++;
                    }
                parts.Add(same > 1 ? x.name + "#" + index : x.name);
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        /// <summary>The object a prefab row changes: the part's GameObject or its component.</summary>
        private static Object Find(GameObject root, ThemeSwap row, out string why)
        {
            why = "";
            var part = FindPart(root.transform, row.path);
            if (part == null) { why = "no part " + row.path; return null; }
            if (row.component == "GameObject") return part.gameObject;
            foreach (var c in part.GetComponents<Component>())
            {
                if (c == null) continue;
                for (var t = c.GetType(); t != null && t != typeof(Component); t = t.BaseType)
                    if (t.Name == row.component || t.FullName == row.component) return c;
            }
            why = "no " + row.component + " on " + (row.path == "" ? "the root" : row.path);
            return null;
        }

        // ---------------------------------------------------------------- rows (for setup menus)

        /// <summary>
        /// Adds (or updates) a row on a prefab part and records its Halloween value the first time. If the pack's theme
        /// is on, the new value is written at once. Returns the row.
        /// </summary>
        public static ThemeSwap SetOnPrefab(ThemePack pack, string prefabPath, string partPath, string component,
            string property, ThemeValueKind kind, Object themeObject, Color themeColor = default, float themeFloat = 0f,
            string note = "")
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) throw new ArgumentException("No prefab at " + prefabPath);
            partPath ??= "";
            var row = pack.swaps.FirstOrDefault(r => r.asset == prefab && r.path == partPath && r.component == component && r.property == property);
            if (row == null)
            {
                row = new ThemeSwap { asset = prefab, path = partPath, component = component, property = property, kind = kind };
                var root = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    var target = Find(root, row, out string why);
                    if (target == null) throw new ArgumentException($"{prefabPath}: {why}");
                    var p = new SerializedObject(target).FindProperty(property);
                    if (p == null && !IsArraySlot(property)) throw new ArgumentException($"{prefabPath} {partPath} {component}: no property {property}");
                    if (p != null)
                    {
                        var now = Read(p, kind);
                        if (Current == pack.themeName && !Same(kind, now, new Value { o = themeObject, c = themeColor, f = themeFloat }))
                            Debug.Log($"{Tag} {row.Label}: recorded as Halloween while {pack.themeName} is on (the part wasn't swapped yet).");
                        row.halloweenObject = now.o; row.halloweenColor = now.c; row.halloweenFloat = now.f;
                        row.halloweenWasOverride = p.prefabOverride;
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                pack.swaps.Add(row);
            }
            SetThemeValue(row, kind, new Value { o = themeObject, c = themeColor, f = themeFloat });
            if (!string.IsNullOrEmpty(note)) row.note = note;
            EditorUtility.SetDirty(pack);
            if (Current == pack.themeName) Apply(pack, true, new[] { row });
            return row;
        }

        /// <summary>Swaps the mesh drawn on a part (its MeshFilter, else its SkinnedMeshRenderer).</summary>
        public static ThemeSwap SetMesh(ThemePack pack, string prefabPath, string partPath, Mesh mesh, string note = "")
        {
            string comp = PartHas<SkinnedMeshRenderer>(prefabPath, partPath) ? "SkinnedMeshRenderer" : "MeshFilter";
            return SetOnPrefab(pack, prefabPath, partPath, comp, "m_Mesh", ThemeValueKind.Object, mesh, note: note);
        }

        /// <summary>Swaps a part's materials, slot by slot (a null keeps that slot).</summary>
        public static void SetMaterials(ThemePack pack, string prefabPath, string partPath, Material[] materials, string note = "")
        {
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] != null)
                    SetOnPrefab(pack, prefabPath, partPath, "Renderer", $"m_Materials.Array.data[{i}]", ThemeValueKind.Object, materials[i], note: note);
        }

        /// <summary>Swaps a part's MeshCollider mesh (its convex setting stays).</summary>
        public static ThemeSwap SetCollider(ThemePack pack, string prefabPath, string partPath, Mesh mesh, string note = "") =>
            SetOnPrefab(pack, prefabPath, partPath, "MeshCollider", "m_Mesh", ThemeValueKind.Object, mesh, note: note);

        /// <summary>Turns a part on or off in the theme (Halloween keeps what it has now).</summary>
        public static ThemeSwap SetActive(ThemePack pack, string prefabPath, string partPath, bool on, string note = "") =>
            SetOnPrefab(pack, prefabPath, partPath, "GameObject", "m_IsActive", ThemeValueKind.Active, null, themeFloat: on ? 1f : 0f, note: note);

        /// <summary>
        /// Swaps a texture on a material asset (the material keeps its name; everything wearing it changes). A _BaseMap
        /// swap also swaps the hidden legacy _MainTex, which Unity copies _BaseMap into and doesn't copy back.
        /// </summary>
        public static ThemeSwap SetTexture(ThemePack pack, Material material, string shaderProperty, Texture texture, string note = "")
        {
            var row = SetOnAsset(pack, material, shaderProperty, ThemeValueKind.Object, texture, note: note);
            if (shaderProperty == "_BaseMap" && material.HasProperty("_MainTex"))
                SetOnAsset(pack, material, "_MainTex", ThemeValueKind.Object, texture, note: note);
            return row;
        }

        /// <summary>Adds (or updates) a row on a material (a shader property) or another asset (a serialized property).</summary>
        public static ThemeSwap SetOnAsset(ThemePack pack, Object asset, string property, ThemeValueKind kind,
            Object themeObject, Color themeColor = default, float themeFloat = 0f, string note = "")
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            var row = pack.swaps.FirstOrDefault(r => r.asset == asset && r.property == property);
            if (row == null)
            {
                row = new ThemeSwap { asset = asset, property = property, kind = kind };
                if (!TryRead(row, out var now, out string why)) throw new ArgumentException($"{asset.name}: {property} ({why})");
                row.halloweenObject = now.o; row.halloweenColor = now.c; row.halloweenFloat = now.f;
                pack.swaps.Add(row);
            }
            SetThemeValue(row, kind, new Value { o = themeObject, c = themeColor, f = themeFloat });
            if (!string.IsNullOrEmpty(note)) row.note = note;
            EditorUtility.SetDirty(pack);
            if (Current == pack.themeName) Apply(pack, true, new[] { row });
            return row;
        }

        /// <summary>Takes every row of an asset (and, on a prefab, of one part) out of the pack, putting Halloween back first.</summary>
        public static int Remove(ThemePack pack, Object asset, string partPath = null)
        {
            var rows = pack.swaps.Where(r => r.asset == asset && (partPath == null || r.path == partPath)).ToList();
            if (rows.Count == 0) return 0;
            if (Current == pack.themeName) Apply(pack, false, rows);
            foreach (var r in rows) pack.swaps.Remove(r);
            EditorUtility.SetDirty(pack);
            return rows.Count;
        }

        private static bool PartHas<T>(string prefabPath, string partPath) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return false;
            var part = FindPart(prefab.transform, partPath);
            return part != null && part.GetComponent<T>() != null;
        }

        /// <summary>
        /// Adds (or updates) many rows on one prefab with a single load (for setup menus that make dozens). Each spec
        /// gives path, component, property, kind, the theme value and a note; the asset is filled in. The Halloween
        /// value is recorded the first time; an array slot that doesn't exist yet (a size row before it adds it)
        /// records None. Specs that need each other go in order (the size row before its slot). Applied at once when
        /// the pack's theme is on.
        /// </summary>
        public static List<ThemeSwap> SetRows(ThemePack pack, string prefabPath, IList<ThemeSwap> specs)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) throw new ArgumentException("No prefab at " + prefabPath);
            var rows = new List<ThemeSwap>();
            GameObject root = null;
            try
            {
                foreach (var spec in specs)
                {
                    string partPath = spec.path ?? "";
                    var row = pack.swaps.FirstOrDefault(r => r.asset == prefab && r.path == partPath && r.component == spec.component && r.property == spec.property);
                    if (row == null)
                    {
                        if (root == null) root = PrefabUtility.LoadPrefabContents(prefabPath);
                        row = new ThemeSwap { asset = prefab, path = partPath, component = spec.component, property = spec.property, kind = spec.kind };
                        var target = Find(root, row, out string why);
                        if (target == null) throw new ArgumentException($"{prefabPath}: {why}");
                        var p = new SerializedObject(target).FindProperty(spec.property);
                        if (p != null)
                        {
                            var now = Read(p, spec.kind);
                            row.halloweenObject = now.o; row.halloweenColor = now.c; row.halloweenFloat = now.f;
                            row.halloweenWasOverride = p.prefabOverride;
                        }
                        else if (!IsArraySlot(spec.property))
                            throw new ArgumentException($"{prefabPath} {partPath} {spec.component}: no property {spec.property}");
                        pack.swaps.Add(row);
                    }
                    SetThemeValue(row, spec.kind, ThemeValue(spec));
                    if (!string.IsNullOrEmpty(spec.note)) row.note = spec.note;
                    rows.Add(row);
                }
            }
            finally
            {
                if (root != null) PrefabUtility.UnloadPrefabContents(root);
            }
            EditorUtility.SetDirty(pack);
            if (Current == pack.themeName && rows.Count > 0) Apply(pack, true, rows);
            return rows;
        }

        /// <summary>Takes rows out of a pack, putting their Halloween values back first if the theme is on.</summary>
        public static int RemoveRows(ThemePack pack, IList<ThemeSwap> rows)
        {
            if (rows == null || rows.Count == 0) return 0;
            if (Current == pack.themeName) Apply(pack, false, rows);
            foreach (var r in rows) pack.swaps.Remove(r);
            EditorUtility.SetDirty(pack);
            return rows.Count;
        }
    }
}
