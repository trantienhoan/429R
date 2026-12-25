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
    /// Tools > 429 Game > Theme > Christmas Setup > 39 New Pan, Bow and Arrow (user, 2026-12-25: "Put them in Unity"): the frying
    /// pan, the magic bow and the light arrow as on the cards: a deep pan with a gold rim and ring, a green bow with curled gold
    /// ends and a stone, a crystal arrow with feathers. The cards show one look, so both themes have it (no theme rows).
    /// "39 ... Off" gives the old three back, line by line as they were. Safe to run again; run it again after a new export or
    /// after "Magic Bow: Use Blender Bow Model" (it puts the old bow back).
    ///
    /// Tools/Art/Reskin/Unity/Weapons holds New_Weapons.fbx and New_Weapons.png (64 px, only colours), from the user's own
    /// Blender file (Tools/Art/Reskin/429_Reskin.blend, saved; Scripts/weapons_new/export_weapons.py).
    /// - Size, grip, string points, arrow length, damage and speeds aren't touched. The pan's box and the bow's two limb hit
    ///   shapes follow the new shapes. The old light gem on the bow (Gem Rest) hides: it would sit inside the gold.
    /// - The pan breaks into its own handle and bowl, and its inventory picture is drawn again (the old one is kept).
    /// - The arrow is still light: its colours need no lamp, and the Fairy's charge still turns it green.
    /// </summary>
    public static class ThemeNewWeaponsMenu
    {
        private const string Tag = "[New Weapons]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/39 New Pan, Bow and Arrow";
        private const string Source = "Tools/Art/Reskin/Unity/Weapons/", ModelFile = "New_Weapons.fbx", PictureFile = "New_Weapons.png";
        private const string OldIcon = "Old_Weapon_Frying_Pan_Icon.png", NewIcon = "New_Weapon_Frying_Pan_Icon.png";
        internal const string Model = "Assets/Models/Weapons/" + ModelFile, Picture = "Assets/M_Textures/New_Weapons/" + PictureFile;
        internal const string Paint = "Assets/Materials/New_Weapons_Mat.mat", Light = "Assets/Data/Effects/New Light Arrow.mat";
        private const string Icon = "Assets/Data/Inventory/Icons/Weapon_Frying_Pan.png";
        internal const string Pan = "Assets/Prefabs/Weapon/Weapon_Frying_Pan.prefab", Bow = "Assets/Prefabs/Weapon/Magic_Bow.prefab", Arrow = "Assets/Prefabs/Weapon/Light_Arrow.prefab";
        internal const string Broken = "Assets/Prefabs/Items/Broken_Stuffs/Weapon_Frying_Pan_Broken_Part.prefab";
        private const float Glow = 0.16f;
        // What the old three wear.
        private const string OldPan = "{fileID: 7905953894408705848, guid: 776a0d7851ccb6940a0e2f4716dd3a48, type: 3}", OldBow = "{fileID: -1818656448022253572, guid: b31363a0baeaa58439ca72895354422c, type: 3}";
        private const string OldArrow = "{fileID: 3236729246537996754, guid: a791fd7765530224793c483dbd2cfe72, type: 3}";
        private const string OldHandle = "{fileID: 7234186766207650409, guid: 63a2711a0e68e6f4784e124c28bc3f8d, type: 3}", OldBowl = "{fileID: 7742903960438684329, guid: 63a2711a0e68e6f4784e124c28bc3f8d, type: 3}";
        private const string Wood = "  - {fileID: 2100000, guid: 9fc3c4ae449a4c940b700e75492c948c, type: 2}", Metal = "  - {fileID: 2100000, guid: 9effe8bd6b6560b4996dc2742051da1f, type: 2}";
        private const string OldLight = "  - {fileID: 2100000, guid: f7369e8279edaa64187b92020009c717, type: 2}";

        [MenuItem(MenuPath, false, 90)]
        public static void Run() => EditorUtility.DisplayDialog("New Pan, Bow and Arrow", Build(), "OK");

        [MenuItem(MenuPath + " Off", false, 91)]
        public static void RunOff() => EditorUtility.DisplayDialog("New Pan, Bow and Arrow", Off(), "OK");

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new three on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var lost = new[] { ModelFile, PictureFile }.Where(f => !File.Exists(Source + f)).ToList();
            if (lost.Count > 0) return Log("no " + string.Join(", ", lost) + " in " + Source + ": run export_weapons.py first.");
            var report = new StringBuilder(Tag + "\n");
            SetupUtility.EnsureFolder(Path.GetDirectoryName(Picture).Replace('\\', '/'));
            Put(Source + ModelFile, Model, report);
            Put(Source + PictureFile, Picture, report);
            if (AssetImporter.GetAtPath(Model) is ModelImporter m && (m.materialImportMode != ModelImporterMaterialImportMode.None || m.importAnimation || m.isReadable))
            {
                m.materialImportMode = ModelImporterMaterialImportMode.None;
                m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = m.isReadable = false;
                m.animationType = ModelImporterAnimationType.None;
                m.SaveAndReimport();
            }
            ThemeNewSnowPumpkinsMenu.Paint(Picture, Paint);
            // (A bit more light of its own than the enemies' paint: in the dark rooms the gold was brown.)
            var paint = AssetDatabase.LoadAssetAtPath<Material>(Paint);
            paint.SetColor("_EmissionColor", Color.white * Glow);
            EditorUtility.SetDirty(paint);
            Shine();
            AssetDatabase.SaveAssetIfDirty(paint);
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<Material>(Light));
            string wrong = Swap(true, report);
            if (wrong != null) return Log("nothing changed: " + wrong);
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Mesh>()) report.AppendLine($"  {mesh.name}: {mesh.triangles.Length / 3} triangles");
            DrawIcon(report);
            return Log(report.ToString());
        }

        /// <summary>The old three again. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (AssetDatabase.LoadAssetAtPath<Material>(Paint) == null) return Log("the old ones are still on.");
            var report = new StringBuilder(Tag + " off:\n");
            string wrong = Swap(false, report);
            if (wrong != null) return Log("nothing changed: " + wrong);
            if (File.Exists(Source + OldIcon)) Put(Source + OldIcon, Icon, report);
            return Log(report.ToString());
        }

        // The arrow's own material: its picture without light or shadow, so it shines in a dark room.
        private static void Shine()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Light);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(shader), Light);
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(Picture);
            mat.shader = shader;
            mat.SetTexture("_BaseMap", picture);
            mat.SetTexture("_MainTex", picture);
            // (Magic Bow and Light Arrow turn this colour to the Fairy's green while she charges the shot.)
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
        }

        // Every line that differs between the old and the new look, per prefab: the old line, the new one, how often it's there
        // ("@id line" = only in that part's block).
        private static (string path, (string old, string now, int times)[] lines)[] Lines()
        {
            string paint = "  - {fileID: 2100000, guid: " + Guid(Paint) + ", type: 2}", light = "  - {fileID: 2100000, guid: " + Guid(Light) + ", type: 2}";
            const string end = "\n  m_StaticBatchInfo:";
            return new[]
            {
                (Pan, new[]
                {
                    ("m_Mesh: " + OldPan, "m_Mesh: " + Id("New_Frying_Pan"), 1), (Wood + "\n" + Metal + end, paint + end, 1),
                    ("m_Size: {x: 0.056, y: 0.32, z: 0.32}", "m_Size: {x: 0.079, y: 0.32, z: 0.32}", 1), ("m_Center: {x: 0.0040000007, y: 0.46, z: 0}", "m_Center: {x: 0.0065, y: 0.46, z: 0}", 1),
                }),
                (Broken, new[]
                {
                    ("m_Mesh: " + OldHandle, "m_Mesh: " + Id("New_Frying_Pan_Break_0"), 1), ("m_Mesh: " + OldBowl, "m_Mesh: " + Id("New_Frying_Pan_Break_1"), 1),
                    // (Two pieces, one new material: each in its own renderer's block, so Off knows which was wood.)
                    ("@2012104350289782815 " + Wood, "@2012104350289782815 " + paint, 1), ("@2708618157022576618 " + Metal, "@2708618157022576618 " + paint, 1),
                    ("m_Size: {x: 0.056, y: 0.365, z: 0.32}", "m_Size: {x: 0.079, y: 0.365, z: 0.32}", 1), ("m_Center: {x: 0.0040000007, y: 0.4375, z: 0}", "m_Center: {x: 0.0065, y: 0.4375, z: 0}", 1),
                }),
                (Bow, new[]
                {
                    ("m_Mesh: " + OldBow, "m_Mesh: " + Id("New_Magic_Bow"), 1), (Wood + "\n" + Metal + end, paint + end, 1),
                    ("m_Mesh: " + OldArrow, "m_Mesh: " + Id("New_Light_Arrow"), 1), (OldLight + end, light + end, 1),
                    (GemRest(1), GemRest(0), 1),
                    ("m_LocalRotation: {x: -0.16018224, y: 0, z: 0, w: 0.9870875}", "m_LocalRotation: {x: -0.1502263, y: 0, z: 0, w: 0.9886516}", 1),
                    ("m_LocalPosition: {x: 0, y: 0.34375, z: -0.08125}", "m_LocalPosition: {x: 0, y: 0.395, z: -0.03}", 1),
                    ("m_LocalRotation: {x: 0.9870875, y: 0, z: 0, w: -0.16018224}", "m_LocalRotation: {x: 0.9886516, y: 0, z: 0, w: -0.1502263}", 1),
                    ("m_LocalPosition: {x: 0, y: -0.34375, z: -0.08125}", "m_LocalPosition: {x: 0, y: -0.395, z: -0.03}", 1),
                    ("m_Radius: 0.02\n  m_Height: 0.4748132", "m_Radius: 0.04\n  m_Height: 0.55", 2),
                }),
                (Arrow, new[] { ("m_Mesh: " + OldArrow, "m_Mesh: " + Id("New_Light_Arrow"), 1), (OldLight + end, light + end, 1) }),
            };
        }

        private static string GemRest(int on) => "  m_Name: Gem Rest\n  m_TagString: Untagged\n  m_Icon: {fileID: 0}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: " + on + "\n";

        // In the files themselves, so nothing else in them is written again and Off gives back the same files. All lines are
        // looked up first: if one isn't as expected, nothing is written. Returns what is wrong, null if all went well.
        private static string Swap(bool on, StringBuilder report)
        {
            var write = new List<(string path, string text)>();
            foreach (var (path, lines) in Lines())
            {
                string raw = File.ReadAllText(path), text = raw;
                bool windows = raw.Contains("\r\n");
                foreach (var (old, now, times) in lines)
                {
                    string from = on ? old : now, to = on ? now : old, part = text;
                    int start = 0;
                    if (from[0] == '@')
                    {
                        // "@id line": only in the block of the file with that id.
                        int cut = from.IndexOf(' ');
                        start = text.IndexOf(" &" + from[1..cut] + (windows ? "\r\n" : "\n"), StringComparison.Ordinal);
                        if (start < 0) return $"{path}: no part {from[1..cut]}.";
                        int stop = text.IndexOf("\n--- ", start, StringComparison.Ordinal);
                        part = text.Substring(start, (stop < 0 ? text.Length : stop) - start);
                        (from, to) = (from[(cut + 1)..], to[(cut + 1)..]);
                    }
                    if (windows) (from, to) = (from.Replace("\n", "\r\n"), to.Replace("\n", "\r\n"));
                    int found = Times(part, from), done = Times(part, to);
                    if (found == 0 && done == times) continue;
                    if (found != times || done != 0) return $"{path}: '{from.Trim()}' is there {found} times, {times} expected. Was it changed by hand?";
                    text = text[..start] + part.Replace(from, to) + text[(start + part.Length)..];
                }
                if (text != raw) write.Add((path, text));
            }
            foreach (var (path, text) in write)
            {
                File.WriteAllText(path, text);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                report.AppendLine("  " + path);
            }
            return null;
        }

        // The pan's picture in the inventory: drawn once, then kept beside the models like the old one.
        private static void DrawIcon(StringBuilder report)
        {
            if (!File.Exists(Source + OldIcon)) File.Copy(Icon, Source + OldIcon);
            if (!File.Exists(Source + NewIcon))
            {
                // (Turned as "Render Shop Gear Icons" does it, its open side to the front; the softer lamps keep the gold gold.)
                var picture = PrefabIconMaker.Render(AssetDatabase.LoadAssetAtPath<GameObject>(Pan), 270f, 1f, 35f);
                if (picture == null) { report.AppendLine("  LOOK AT: the pan's inventory picture wasn't drawn."); return; }
                File.WriteAllBytes(Source + NewIcon, picture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(picture);
            }
            Put(Source + NewIcon, Icon, report);
        }

        // A file in another's place: its .meta (so everything that uses it) stays.
        private static void Put(string from, string to, StringBuilder report)
        {
            if (File.Exists(to) && File.ReadAllBytes(from).SequenceEqual(File.ReadAllBytes(to))) return;
            File.Copy(from, to, true);
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceUpdate);
            report.AppendLine("  " + to);
        }

        private static string Id(string mesh)
        {
            var found = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Mesh>().FirstOrDefault(x => x.name == mesh);
            if (found == null || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(found, out string guid, out long id)) throw new InvalidOperationException("no " + mesh + " in " + Model);
            return "{fileID: " + id + ", guid: " + guid + ", type: 3}";
        }

        private static int Times(string text, string part) => text.Split(new[] { part }, StringSplitOptions.None).Length - 1;

        private static string Guid(string path) => AssetDatabase.AssetPathToGUID(path) is { Length: 32 } g ? g : throw new InvalidOperationException("no " + path);

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
