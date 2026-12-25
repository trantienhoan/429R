using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Rooms;
using Game.Themes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 37 New Bedroom Walls, and its Off (user, 2026-12-25: "Start the bedroom";
    /// 429-Kit-Guide.md and the "Storage & Bedroom" card). Works in both themes; safe to run again (it also brings in
    /// repainted pictures).
    /// - Only Bedroom_Kit_Base (the storage room, the bedroom and its secret room): which material its slots wear. No model,
    ///   UV, collider, part or place changes. The old wallpaper and the old wood stay as they are (the living room, benches,
    ///   barrels and tables wear that wood), so Off is exact.
    /// - The card's two finishes: pale parchment in the storage room, night blue with gold clovers in the bedroom and the
    ///   secret room behind it. A painted timber skirting takes the place of the painted wood panels.
    /// - Warm timber: boards on the floor and the ceiling, plain wood on the posts, frames and rims, darker boards on the
    ///   doors, so their iron stands out. A broken door drops pieces of the same wood (two variants of the shared ones).
    /// - Christmas: the walls get a little snow at their foot and snowflakes between the clovers. The snow floor stays.
    /// - The walls' pictures are 3 x 3 m, so their materials tile (2, 1 / 0.522): the kit's walls lie at v 0.444-0.966 and
    ///   u 1 = 6 m, and Room Kit runs the picture on across the pieces as before (Wallpapers: both papers, still 6 m).
    /// - Pictures: Tools/Art/Reskin/Scripts/kits/paint_bedroom.py -> Tools/Art/Reskin/Unity/Bedroom/. After Build Bedroom Kit
    ///   Room, Run Kit Wallpaper On or "5 Rooms", run this again.
    /// </summary>
    public static class ThemeNewBedroomWallsMenu
    {
        private const string Tag = "[New Bedroom Walls]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/37 New Bedroom Walls";
        public const string Note = "New Bedroom Walls";
        private const string Source = "Tools/Art/Reskin/Unity/Bedroom/";
        private const string Day = "Assets/M_Textures/Bedroom_Kit/", Xmas = ChristmasThemeSetup.TexturesFolder + "/Rooms/";
        private const string Mats = "Assets/Materials/", Broken = "Assets/Prefabs/Items/Broken_Stuffs/";
        private const string Kit = KitWallpaperMenu.BedroomKit;
        private const string OldPaper = KitWallpaperMenu.BedroomPaper, OldWood = Mats + "Wood_Floor_Mat 1.mat";
        private const string Storage = Mats + "Storage_Wall_Mat.mat", Night = Mats + "Bedroom_Wall_Night_Mat.mat";
        private const string Planks = Mats + "Bedroom_Planks_Mat.mat", Timber = Mats + "Bedroom_Timber_Mat.mat", Door = Mats + "Bedroom_Door_Mat.mat";
        private const string LikePaper = "Assets/M_Textures/Combos/Wall_Stylize_Set_1/Bedroom_Wallpaper_Spooky.png";
        private const string LikeWood = "Assets/M_Textures/Combos/Wood_Floor_Stylize_Set_2/wood_floor3_albedo.png";
        private const float Low = 0.444f, High = 0.966f;    // where the kit's walls lie in the picture's height
        private static readonly Vector4 Tiles = new(2f, 1f / (High - Low), 0f, -Low / (High - Low));

        // new picture, the old one whose import settings it takes, its size (the same on the PC and on the Quest)
        private static readonly (string path, string like, int size)[] Pictures =
        {
            (Day + "Storage_Wall.png", LikePaper, 1024), (Xmas + "Storage_Wall_Xmas.png", LikePaper, 1024),
            (Day + "Bedroom_Wall_Night.png", LikePaper, 1024), (Xmas + "Bedroom_Wall_Night_Xmas.png", LikePaper, 1024),
            (Day + "Bedroom_Planks.png", LikeWood, 1024), (Day + "Bedroom_Timber.png", LikeWood, 512), (Day + "Bedroom_Door.png", LikeWood, 512),
        };

        // new material, the one it is made from, its picture every day and at Christmas (null = the same)
        private static readonly (string path, string from, string day, string xmas)[] Paints =
        {
            (Storage, OldPaper, Day + "Storage_Wall.png", Xmas + "Storage_Wall_Xmas.png"),
            (Night, OldPaper, Day + "Bedroom_Wall_Night.png", Xmas + "Bedroom_Wall_Night_Xmas.png"),
            (Planks, OldWood, Day + "Bedroom_Planks.png", null), (Timber, OldWood, Day + "Bedroom_Timber.png", null), (Door, OldWood, Day + "Bedroom_Door.png", null),
        };

        // the shared broken door pieces, and the bedroom's own
        private static readonly (string old, string mine)[] Drops =
        {
            (Broken + "Door_Break_Drop.prefab", Broken + "Bedroom_Door_Break_Drop.prefab"),
            (Broken + "Door_Break_Drop_No_Chain.prefab", Broken + "Bedroom_Door_Break_Drop_No_Chain.prefab"),
        };

        [MenuItem(MenuPath, false, 86)]
        public static void Run() => EditorUtility.DisplayDialog("New Bedroom Walls", Build(), "OK");

        [MenuItem(MenuPath + " Off", false, 87)]
        public static void RunOff() => EditorUtility.DisplayDialog("New Bedroom Walls", Off(), "OK");

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new walls and timber on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var lost = Pictures.Select(p => Path.GetFileName(p.path)).Where(f => !File.Exists(Source + f)).ToList();
            if (lost.Count > 0) return Log("no " + string.Join(", ", lost) + " in " + Source + ": run paint_bedroom.py first.");
            var report = new StringBuilder(Tag + "\n");
            foreach (var p in Pictures) Bring(Source, p.path, p.like, p.size, report);
            foreach (var p in Paints) Paint(p.path, p.from, p.day, p.xmas, p.from == OldPaper ? Tiles : null, Note);
            foreach (var d in Drops) MakeDrop(d.old, d.mine, OldWood, Door, report);
            report.AppendLine(Dress(true));
            AssetDatabase.SaveAssets();
            return Log(report.ToString());
        }

        /// <summary>The plain timber, the door boards and the doors' pieces, for the living room's doors too.</summary>
        internal static void MakeDoorWood(StringBuilder report)
        {
            foreach (var p in Pictures.Where(p => p.path == Day + "Bedroom_Timber.png" || p.path == Day + "Bedroom_Door.png")) Bring(Source, p.path, p.like, p.size, report);
            foreach (var p in Paints.Where(p => p.path == Timber || p.path == Door)) Paint(p.path, p.from, p.day, p.xmas, null, Note);
            foreach (var d in Drops) MakeDrop(d.old, d.mine, OldWood, Door, report);
        }

        /// <summary>The old wallpaper and wood again. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (AssetDatabase.LoadAssetAtPath<Material>(Storage) == null) return Log("was never on.");
            string done = Dress(false);
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            int n = pack.swaps.RemoveAll(r => r.note == Note);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            return Log($"{Tag} off:{done} {n} theme rows gone.");
        }

        // Which material each slot of the kit wears, the wallpapers Room Kit runs on, the doors' pieces, the snow floor's rows.
        private static string Dress(bool now)
        {
            Material paper = Load<Material>(OldPaper), wood = Load<Material>(OldWood), storage = Load<Material>(Storage), night = Load<Material>(Night);
            Material planks = Load<Material>(Planks), timber = Load<Material>(Timber), door = Load<Material>(Door);
            int slots = 0, drops = 0;
            var root = PrefabUtility.LoadPrefabContents(Kit);
            try
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(r)) continue;     // the lights, wreaths and webs hung on the walls
                    var mats = r.sharedMaterials;
                    bool any = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (m == null) continue;
                        var to = m;
                        if (!now) to = m == storage || m == night ? paper : m == planks || m == timber || m == door ? wood : m;
                        else if (m == paper) to = SetOf(r.transform, root.transform) == "Mini" ? storage : night;
                        else if (m == wood) to = InDoor(r.transform, root.transform) ? door : r.name.StartsWith("BR_Kit_Floor") || r.name == "BR_Kit_Roof" ? planks : timber;
                        if (to == m) continue;
                        mats[i] = to;
                        any = true;
                        slots++;
                    }
                    if (any) r.sharedMaterials = mats;
                }

                var kit = new SerializedObject(root.GetComponent<RoomKit>());
                var list = kit.FindProperty("wallpapers");
                var papers = now ? new[] { storage, night } : new[] { paper };
                list.arraySize = papers.Length;
                for (int i = 0; i < papers.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = papers[i];
                kit.FindProperty("wallpaperMetres").floatValue = KitWallpaperMenu.BedroomPaperMetres;
                kit.ApplyModifiedPropertiesWithoutUndo();

                drops = SwapDrops(root, Drops.ToDictionary(d => (Object)Load<GameObject>(now ? d.old : d.mine), d => (Object)Load<GameObject>(now ? d.mine : d.old)));
                if (slots + drops > 0) PrefabUtility.SaveAsPrefabAsset(root, Kit);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            // At Christmas the floor wears the snow; what it goes back to is the wood of now.
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var asset = Load<GameObject>(Kit);
            int floors = 0;
            foreach (var row in pack.swaps.Where(r => r.asset == asset && r.halloweenObject == (now ? wood : planks))) { row.halloweenObject = now ? planks : wood; floors++; }
            EditorUtility.SetDirty(pack);
            return $"  {slots} slots, {drops} doors' pieces, {floors} floor pieces under the snow.";
        }

        // Things that break name the pieces they drop in their FSMs: only that reference changes. How many did.
        internal static int SwapDrops(GameObject root, Dictionary<Object, Object> swap)
        {
            int drops = 0;
            foreach (var fsm in root.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                var so = new SerializedObject(fsm);
                bool any = false;
                for (var p = so.GetIterator(); p.Next(true);)
                {
                    if (p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null || !swap.TryGetValue(p.objectReferenceValue, out var to)) continue;
                    p.objectReferenceValue = to;
                    any = true;
                    drops++;
                }
                if (any) so.ApplyModifiedPropertiesWithoutUndo();
            }
            return drops;
        }

        private static string SetOf(Transform t, Transform root)
        {
            while (t.parent != null && t.parent != root) t = t.parent;
            return t.name;
        }

        private static bool InDoor(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent) if (t.name.EndsWith("_Door")) return true;
            return false;
        }

        // A flat paint made from the material it stands in for: its picture (also as the faint glow), no bumps. Tiles (scale,
        // offset) lays the picture over the kit's UVs; xmas = the picture it swaps to at Christmas.
        internal static void Paint(string path, string from, string day, string xmas, Vector4? tiles, string note)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Load<Material>(from)), path);
            foreach (string p in new[] { "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }) if (m.HasProperty(p)) m.SetTexture(p, null);
            foreach (string k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) m.DisableKeyword(k);
            m.SetFloat("_Smoothness", 0.12f);
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            bool christmas = ThemeMenu.Current == pack.themeName;
            foreach (string p in new[] { "_BaseMap", "_MainTex", "_EmissionMap" })
            {
                if (!m.HasProperty(p)) continue;
                m.SetTexture(p, Load<Texture>(christmas && xmas != null ? xmas : day));
                if (tiles is { } t)
                {
                    m.SetTextureScale(p, new Vector2(t.x, t.y));
                    m.SetTextureOffset(p, new Vector2(t.z, t.w));
                }
                if (xmas == null) continue;
                var row = pack.swaps.FirstOrDefault(r => r.asset == m && r.property == p);
                if (row == null) pack.swaps.Add(row = new ThemeSwap { asset = m, property = p, kind = ThemeValueKind.Object, note = note });
                row.halloweenObject = Load<Texture>(day);
                row.themeObject = Load<Texture>(xmas);
            }
            EditorUtility.SetDirty(m);
            EditorUtility.SetDirty(pack);
        }

        // A room's own broken pieces: a variant of the shared ones, those in one material wearing another.
        internal static void MakeDrop(string old, string mine, string oldPaint, string newPaint, StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(mine) != null) return;
            Material was = Load<Material>(oldPaint), now = Load<Material>(newPaint);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(old), scene);
                int n = 0;
                foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    if (!mats.Contains(was)) continue;
                    r.sharedMaterials = mats.Select(m => m == was ? now : m).ToArray();
                    n++;
                }
                PrefabUtility.SaveAsPrefabAsset(copy, mine);
                report.AppendLine($"  {Path.GetFileNameWithoutExtension(mine)}: {n} pieces in {now.name}.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        // A picture from the workshop, with the import settings of the one it stands in for.
        internal static void Bring(string source, string path, string like, int size, StringBuilder report)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string from = source + Path.GetFileName(path);
            if (!File.Exists(path) || !File.ReadAllBytes(from).SequenceEqual(File.ReadAllBytes(path)))
            {
                File.Copy(from, path, true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                report.AppendLine("  " + path);
            }
            var to = (TextureImporter)AssetImporter.GetAtPath(path);
            var old = (TextureImporter)AssetImporter.GetAtPath(like);
            if (to.maxTextureSize == size && to.anisoLevel == old.anisoLevel && to.GetPlatformTextureSettings("Android").maxTextureSize == size) return;
            var settings = new TextureImporterSettings();
            old.ReadTextureSettings(settings);
            to.SetTextureSettings(settings);
            to.maxTextureSize = size;
            foreach (string platform in new[] { "Standalone", "Android" })
            {
                var p = old.GetPlatformTextureSettings(platform);
                p.maxTextureSize = size;
                to.SetPlatformTextureSettings(p);
            }
            to.SaveAndReimport();
        }

        internal static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("no " + path);

        private static string Log(string s)
        {
            if (!s.StartsWith(Tag)) s = Tag + " " + s;
            Debug.Log(s);
            return s;
        }
    }
}
