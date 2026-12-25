using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Game.Themes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 14 Bare Tabletops (user, 2026-12-24: NO snow on any tabletop,
    /// docs/clover-choices/429-Witch-Hats.md). Until then this menu put snow on the hat tables ("14 Hat Table Snow",
    /// 2026-12-09); now it only takes it away. Works on Halloween and on Christmas; run again: nothing changes.
    /// - Check: every table, desk, bench, counter and anvil in the project's prefabs (their broken pieces, and the ones other
    ///   prefabs carry) and in the open scenes: what it wears, and whether there is snow on it. Changes nothing.
    /// - Clean Up: the Christmas rows that put snow on a table go (Theme's own step: the Halloween wood and cloth go back
    ///   first), and a table that still wears one of the three hat table snows gets its wood or cloth. Any other snow found is
    ///   reported, not touched. The open scenes are only looked at.
    /// Snow on everything else stays: floors, roofs, trees, gates, the snow in the air.
    /// </summary>
    public static class ThemeHatTableSnowMenu
    {
        private const string Tag = "[Bare Tabletops]";
        private const string MenuRoot = "Tools/429 Game/Theme/Christmas Setup/14 Bare Tabletops/";
        /// <summary>The note of the rows this menu made until 2026-12-24.</summary>
        public const string Note = "Hat Table Snow";
        private const string WoodPath = "Assets/Materials/Lair/Lair_Wood_Aged_Mat.mat";
        private const string ClothPath = "Assets/Materials/Sofa_Furniture_Mat.mat";

        // The snowy copies it made (kept, nothing wears them now) and what a table wears instead.
        private static readonly (string snow, string bare)[] Copies =
        {
            (ChristmasThemeSetup.MaterialsFolder + "/Hat_Table_Wood_Snow_Mat_Xmas.mat", WoodPath),
            (ChristmasThemeSetup.MaterialsFolder + "/Hat_Table_Cloth_Snow_Mat_Xmas.mat", ClothPath),
            (ChristmasThemeSetup.MaterialsFolder + "/Hat_Table_Top_Snow_Mat_Xmas.mat", WoodPath),
        };

        // A table by its object's name, its mesh's, or one it hangs under ("Livingroom_Table_2_Drop.000", "Dream_Table_86x60").
        private static readonly Regex TableName = new("(?<![A-Za-z])[Tt]able|(?<=[a-z0-9])Table|(?i:desk(?![a-z])|anvil|bench|coffer|counter(?![a-z])|altar|stall(?![a-z])|worktop|plinth|pedestal)");
        private static readonly Regex NotTable = new("(?i)chair|stool");
        private static readonly string[] Skipped = { "/Samples/", "/XRI_Examples/", "/Pocket Portal" };

        [MenuItem(MenuRoot + "Check (Changes Nothing)", false, 53)]
        private static void CheckMenu() => CleanUp(true);

        [MenuItem(MenuRoot + "Clean Up", false, 54)]
        private static void CleanMenu() => CleanUp(false);

        /// <summary>Takes the snow off every table (DryRun: only reports). Returns the report.</summary>
        public static string CleanUp(bool dryRun)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return Log("not in Play mode or while scripts compile.");
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (!dryRun && stage != null && stage.scene.isDirty) return Log($"save or close {stage.assetPath} in Prefab Mode first.");
            var said = new StringBuilder();
            int changes = 0, odd = 0;
            void Change(string what) { changes++; said.AppendLine((dryRun ? "  would change: " : "  changed: ") + what); }
            void Odd(string what) { odd++; said.AppendLine("  LOOK AT: " + what); }

            // 1. The Christmas rows that dress a table in snow.
            var pack = ThemeMenu.Pack(ThemeState.Christmas, false);
            var rows = pack == null ? new List<ThemeSwap>() : pack.swaps.Where(SnowsATable).ToList();
            var going = new HashSet<string>();
            foreach (var r in rows)
            {
                going.Add(AssetDatabase.GetAssetPath(r.asset) + "|" + r.path + "|" + r.property);
                Change($"row {r.Label}: {(r.themeObject != null ? r.themeObject.name : "shown")} goes, {(r.halloweenObject != null ? r.halloweenObject.name : "as on Halloween")} stays");
            }
            if (rows.Count > 0 && !dryRun)
            {
                ThemeMenu.RemoveRows(pack, rows);
                AssetDatabase.SaveAssetIfDirty(pack);
            }

            // 2. Every table in every prefab.
            var bare = Copies.ToDictionary(c => c.snow, c => AssetDatabase.LoadAssetAtPath<Material>(c.bare));
            var worn = new Dictionary<Material, string>();
            var list = new StringBuilder();
            int prefabs = 0, tables = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p))
            {
                if (Skipped.Any(path.Contains)) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                prefabs++;
                int parts = 0, snowy = 0;
                bool saved = false;
                var looks = new SortedSet<string>();
                foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || !IsTable(r.transform, prefab.transform)) continue;
                    parts++;
                    string at = ThemeMenu.PathOf(r.transform, prefab.transform);
                    if (Snowy(MeshOf(r))) { snowy++; Odd($"{path} {at}: a snow mesh ({MeshOf(r).name})"); }
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        if (!Snowy(mats[i])) { looks.Add(mats[i].name); worn[mats[i]] = path; continue; }
                        snowy++;
                        if (dryRun && going.Contains($"{path}|{at}|m_Materials.Array.data[{i}]")) continue;    // (its row, above)
                        bool mine = bare.TryGetValue(AssetDatabase.GetAssetPath(mats[i]), out var instead) && instead != null;
                        if (!mine || PrefabUtility.IsPartOfPrefabInstance(r)) { Odd($"{path} {at}[{i}]: wears {mats[i].name}"); continue; }
                        Change($"{path} {at}[{i}]: {mats[i].name} -> {instead.name}");
                        if (dryRun) continue;
                        var so = new SerializedObject(r);
                        so.FindProperty($"m_Materials.Array.data[{i}]").objectReferenceValue = instead;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(r);
                        saved = true;
                        snowy--;
                    }
                }
                if (saved) AssetDatabase.SaveAssetIfDirty(prefab);
                if (parts == 0) continue;
                tables++;
                list.AppendLine($"  {(snowy > 0 ? "SNOW" : "bare")}: {path}: {parts} part{(parts > 1 ? "s" : "")}, {string.Join(", ", looks)}");
            }

            // 3. A shared material a table wears that Christmas gives a snowy picture.
            if (pack != null)
                foreach (var r in pack.swaps)
                    if (r.asset is Material m && worn.TryGetValue(m, out string on) && Snowy(r.themeObject))
                        Odd($"{m.name} (worn by {on}) gets {r.themeObject.name} at Christmas");

            // 4. The open scenes (only looked at).
            int inScenes = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer || !IsTable(r.transform, null)) continue;
                inScenes++;
                if (Snowy(MeshOf(r)) || r.sharedMaterials.Any(Snowy) && !PrefabUtility.IsPartOfPrefabInstance(r)) Odd($"scene {r.gameObject.scene.name} {ThemeMenu.PathOf(r.transform, null)}: snow on it");
            }

            string text = $"{Tag} {(dryRun ? "Check" : "Clean up")} ({ThemeMenu.Current}): {changes} {(dryRun ? "to change" : "changed")}, {odd} to look at. {tables} of {prefabs} prefabs have a table in them, {inScenes} table parts in the open scenes.\n{said}{list}";
            if (odd > 0) Debug.LogWarning(text); else Debug.Log(text);
            return text;
        }

        /// <summary>Whether a Christmas row puts snow on a table: one of this menu's own, or any snowy thing on a table's part.</summary>
        private static bool SnowsATable(ThemeSwap row)
        {
            if (row.note == Note) return true;
            if (row.asset is not GameObject prefab || !Snowy(row.themeObject)) return false;
            var part = ThemeMenu.FindPart(prefab.transform, row.path);
            return part != null && IsTable(part, prefab.transform);
        }

        private static bool IsTable(Transform t, Transform root)
        {
            var r = t.GetComponent<Renderer>();
            var mesh = r != null ? MeshOf(r) : null;
            if (mesh != null && NotTable.IsMatch(mesh.name)) return false;
            if (mesh != null && TableName.IsMatch(mesh.name)) return true;
            for (; t != null; t = t == root ? null : t.parent)
            {
                if (NotTable.IsMatch(t.name)) return false;
                if (TableName.IsMatch(t.name)) return true;
            }
            return false;
        }

        private static Mesh MeshOf(Renderer r) =>
            r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;

        // Snow: a material with "Snow On Top" on, or anything of the Christmas theme with snow in its name.
        private static bool Snowy(Object o)
        {
            if (o == null) return false;
            if (o is Material m && m.HasProperty("_SnowTop") && m.GetFloat("_SnowTop") > 0.5f) return true;
            return o.name.Contains("Snow") && !o.name.Contains("Snow_Face") && AssetDatabase.GetAssetPath(o).StartsWith("Assets/Themes/");
        }

        private static string Log(string message)
        {
            string s = $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
