using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 46 New Wooden Sword And Shield (user, 2026-12-30: "help me remodel and re-paint
    /// this", "I've saved, do it"): the two as on the cards. A broad green blade with gold sides and a clover on the guard; a pointed
    /// shield with a gold rim, a raised clover, planks behind and a real bar for the hand. The cards show one look, so both themes
    /// have it (no theme rows). "46 ... Off" gives back what they wore before. Safe to run again, and after a new export.
    ///
    /// Only what is seen is new: the models and their picture. Hit boxes, grip, reach, weight, damage, wear and blocking stay the
    /// old ones, in the whole weapons and in the pieces they break into. The inventory pictures are drawn again.
    /// Tools/Art/Reskin/Unity/Weapons holds New_Wooden_Gear.fbx and .png (64 px, only colours), from the user's own Blender file
    /// (Tools/Art/Reskin/429_Reskin.blend, saved; Scripts/weapons_new/export_gear.py).
    /// "41 New Weapon Paint" (and Off) and "Set Up Wooden Sword And Shield" take this off first and put it on again themselves.
    /// </summary>
    public static class ThemeNewWoodenGearMenu
    {
        private const string Tag = "[New Wooden Gear]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/46 New Wooden Sword And Shield";
        private const string Source = "Tools/Art/Reskin/Unity/Weapons/", Name = "New_Wooden_Gear", OldLines = Source + "Old_Wooden_Gear_Lines.txt";
        private const string Model = "Assets/Models/Weapons/" + Name + ".fbx", Picture = "Assets/M_Textures/New_Weapons/" + Name + ".png", Paint = "Assets/Materials/New_Weapons/" + Name + ".mat";
        private const string Icons = "Assets/Data/Inventory/Icons/", Wp = "Assets/Prefabs/Weapon/", Bk = "Assets/Prefabs/Items/Broken_Stuffs/";
        private const float Glow = 0.16f;

        // Every part that changes: its prefab, the ids of its Mesh Filter and Mesh Renderer there, and its new mesh.
        private static readonly (string path, string filter, string skin, string mesh)[] Parts =
        {
            (Wp + "Weapon_Wooden_Sword.prefab", "4598464444358604728", "2689430776340711734", "New_Wooden_Sword"),
            (Bk + "Weapon_Wooden_Sword_Broken_Part.prefab", "8465634202597988225", "7182264915950626915", "New_Wooden_Sword_Break_0"),
            (Bk + "Weapon_Wooden_Sword_Broken_Part.prefab", "5481375844025246511", "1022197543114974097", "New_Wooden_Sword_Break_1"),
            (Wp + "Weapon_Wooden_Shield.prefab", "4598464444358604728", "2689430776340711734", "New_Wooden_Shield"),
            (Bk + "Weapon_Wooden_Shield_Broken_Part.prefab", "3735755448710829932", "5049042573481197595", "New_Wooden_Shield_Break_0"),
            (Bk + "Weapon_Wooden_Shield_Broken_Part.prefab", "3956966700845909674", "8893823045642908776", "New_Wooden_Shield_Break_1"),
        };
        // (Turned as "41 New Weapon Paint" does it.)
        private static readonly (string item, float yaw, float roll)[] Drawn = { ("Weapon_Wooden_Sword", 90f, 145f), ("Weapon_Wooden_Shield", 270f, 0f) };

        /// <summary>The new two are on.</summary>
        internal static bool IsOn => File.Exists(OldLines);

        [MenuItem(MenuPath, false, 104)]
        private static void Run() => EditorUtility.DisplayDialog("New Wooden Sword And Shield", Build(), "OK");

        [MenuItem(MenuPath + " Off", false, 105)]
        private static void RunOff() => EditorUtility.DisplayDialog("New Wooden Sword And Shield", Off(), "OK");

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new two on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var lost = new[] { ".fbx", ".png" }.Where(f => !File.Exists(Source + Name + f)).ToList();
            if (lost.Count > 0) return Log($"no {Name}{string.Join(", ", lost)} in {Source}: run export_gear.py first.");
            var report = new StringBuilder(Tag + "\n");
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
            paint.SetColor("_EmissionColor", Color.white * Glow);
            EditorUtility.SetDirty(paint);
            AssetDatabase.SaveAssetIfDirty(paint);

            var meshes = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Mesh>().ToDictionary(x => x.name);
            var missing = Parts.Select(p => p.mesh).Where(n => !meshes.ContainsKey(n)).ToList();
            if (missing.Count > 0) return Log($"nothing changed: no {string.Join(", ", missing)} in {Model}.");
            var old = ReadOld();
            var write = new List<(string path, string raw, List<string> parts)>();
            foreach (var file in Parts.GroupBy(p => p.path))
            {
                var parts = ThemeWeaponPaintMenu.Split(file.Key, out string raw);
                foreach (var part in file)
                {
                    int filter = Find(parts, part.filter), skin = Find(parts, part.skin);
                    if (filter < 0 || skin < 0) return Log($"nothing changed: {file.Key} has no part {part.filter} or {part.skin}.");
                    // (Run again: what it wore before is already written down.)
                    old.TryAdd((part.path, part.filter), ThemeWeaponPaintMenu.MeshOf(parts[filter]));
                    old.TryAdd((part.path, part.skin), ThemeWeaponPaintMenu.MaterialsOf(parts[skin]));
                    parts[filter] = ThemeWeaponPaintMenu.SetMesh(parts[filter], ThemeWeaponPaintMenu.Line(meshes[part.mesh]));
                    parts[skin] = ThemeWeaponPaintMenu.SetMaterials(parts[skin], ThemeWeaponPaintMenu.Line(paint));
                }
                write.Add((file.Key, raw, parts));
            }
            foreach (var (path, raw, parts) in write) ThemeWeaponPaintMenu.Write(path, raw, parts, report);
            File.WriteAllText(OldLines, string.Concat(old.Select(k => $"{k.Key.path}|{k.Key.id}|{k.Value}\n")));
            foreach (var part in Parts) report.AppendLine($"  {part.mesh}: {meshes[part.mesh].GetIndexCount(0) / 3} triangles");
            DrawIcons(report);
            return Log(report.ToString());
        }

        /// <summary>What they wore before. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (!IsOn) return Log("the new ones aren't on.");
            var report = new StringBuilder(Tag + " off:\n");
            var old = ReadOld();
            foreach (var file in Parts.GroupBy(p => p.path))
            {
                var parts = ThemeWeaponPaintMenu.Split(file.Key, out string raw);
                foreach (var part in file)
                {
                    int filter = Find(parts, part.filter), skin = Find(parts, part.skin);
                    if (filter < 0 || skin < 0 || !old.TryGetValue((part.path, part.filter), out string mesh) || !old.TryGetValue((part.path, part.skin), out string wore)) { report.AppendLine($"  LOOK AT: {file.Key}: no part {part.filter}."); continue; }
                    parts[filter] = ThemeWeaponPaintMenu.SetMesh(parts[filter], mesh);
                    parts[skin] = ThemeWeaponPaintMenu.SetMaterials(parts[skin], wore);
                }
                ThemeWeaponPaintMenu.Write(file.Key, raw, parts, report);
            }
            File.Delete(OldLines);
            foreach (var (item, _, _) in Drawn) if (File.Exists(OldIcon(item))) { ThemeWeaponPaintMenu.Put(OldIcon(item), Icons + item + ".png"); File.Delete(OldIcon(item)); }
            return Log(report.ToString());
        }

        private static string OldIcon(string item) => Source + "Old_" + item + "_Icon.png";

        private static void DrawIcons(StringBuilder report)
        {
            foreach (var (item, yaw, roll) in Drawn)
            {
                string path = Icons + item + ".png";
                if (!File.Exists(OldIcon(item))) File.Copy(path, OldIcon(item));
                var picture = PrefabIconMaker.Render(AssetDatabase.LoadAssetAtPath<GameObject>(Wp + item + ".prefab"), yaw, 1f, roll);
                if (picture == null) { report.AppendLine($"  LOOK AT: {item}'s inventory picture wasn't drawn."); continue; }
                File.WriteAllBytes(path, picture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(picture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        private static int Find(List<string> parts, string id) => parts.FindIndex(p => p.StartsWith("--- !u!") && ThemeWeaponPaintMenu.Id(p) == id);

        private static Dictionary<(string path, string id), string> ReadOld() =>
            !File.Exists(OldLines) ? new() : File.ReadAllLines(OldLines).Select(l => l.Split('|')).Where(w => w.Length == 3).ToDictionary(w => (w[0], w[1]), w => w[2]);

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
