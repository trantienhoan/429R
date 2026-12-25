using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Rooms;
using Game.Themes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 40 New Rooftop Gates (user, 2026-12-25: "In rooftop stage, 4 gates will
    /// appear, use the new Gate, when minions show up, just break the metal part for they to get in"): the four gates of
    /// Rooftop_Base_Z as on the card: two stone towers, an arch with the clover shield, a lantern on each tower and the metal
    /// part in the arch. "40 ... Off" gives the pumpkin gates back, as they were. Safe to run again. Run it with 2 Game
    /// Scene open and SAVE THE SCENE after: the music pumpkin's place (whack 6 and 7) moves from a pillar, now inside a
    /// tower, to the wall beside it.
    ///
    /// - Tools/Art/Reskin/Unity/Gate holds the model and its small pictures (Scripts/gate_new/export_gate.py) and
    ///   Rooftop_Base_Z_edits.txt, every line of the prefab that changes (make_edits.py): the gates keep their parts, their
    ///   names, their times (31, 62, 93, 124 s) and their FSMs.
    /// - What changes in the FSMs: "Activate Parts" (Stone_Pumpkin_Gate, Health) switches the metal part off instead of
    ///   breaking the pumpkin, "Destroy Self" is unticked, and Round_Gate_Drop_Pos makes the metal part's pieces.
    /// - The towers stand round the little pillars and the ends of the low wall, so the rooftop itself isn't touched. The
    ///   purple torches of an open gate burn on top of its towers.
    /// - The stone wears the rooftop wall's material, so the theme's rows for it still work; the snow on top is Christmas only.
    /// </summary>
    public static class ThemeNewGatesMenu
    {
        private const string Tag = "[New Gates]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/40 New Rooftop Gates";
        public const string Note = "New Rooftop Gates";
        private const string Source = "Tools/Art/Reskin/Unity/Gate/", Edits = Source + "Rooftop_Base_Z_edits.txt", Pieces = Source + "pieces.txt";
        internal const string Rooftop = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        internal const string Model = "Assets/Models/Walls/New_Gate.fbx";
        private const string Pictures = "Assets/M_Textures/Rooftop_Stone/";
        internal const string Trim = "Assets/Materials/Rooftop_Gate_Trim_Mat.mat", Iron = "Assets/Materials/Rooftop_Gate_Iron_Mat.mat";
        private const string Snow = "{fileID: 2100000, guid: 7ebb460fdf5077749bf9f899b2ee59cd, type: 2}";   // the snow caps' palette
        private const string OldDrop = "Assets/Prefabs/Items/Broken_Stuffs/Round_Gate.000_Drop.prefab";
        internal const string Drop = "Assets/Prefabs/Items/Broken_Stuffs/Rooftop_Gate_Metal_Drop.prefab";
        private static readonly (string old, string now)[] Sounds =
        {
            ("Assets/Audio/SFX/Wall_Shatter_1.wav", "Assets/Audio/SFX/gate_metal_break_1.wav"),
            ("Assets/Audio/SFX/Wall_Shatter_2.wav", "Assets/Audio/SFX/gate_metal_break_2.wav"),
        };
        private const float Glow = 1.5f, PieceMass = 15f;
        private const string MusicPlace = "Pumpkin_Player_Pos";
        private static readonly string[] MusicStages = { "--Rofftop_Whack_Pumpkin_6--", "--Rooftop_Whack_Pumpkin_7--" };
        private static readonly Vector3 OldMusic = new(2.13f, 1.5f, 5.34f), NewMusic = new(3.58f, 1.3f, 6.14f);

        [MenuItem(MenuPath, false, 92)]
        public static void Run() => EditorUtility.DisplayDialog("New Rooftop Gates", Build(), "OK");

        [MenuItem(MenuPath + " Off", false, 93)]
        public static void RunOff() => EditorUtility.DisplayDialog("New Rooftop Gates", Off(), "OK");

        [MenuItem(MenuPath, true)]
        [MenuItem(MenuPath + " Off", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>The new gates on. Returns the report.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var lost = new[] { "New_Gate.fbx", "New_Gate_Trim.png", "New_Gate_Trim_Glow.png", "Rooftop_Base_Z_edits.txt", "pieces.txt" }.Where(f => !File.Exists(Source + f)).ToList();
            if (lost.Count > 0) return Log("no " + string.Join(", ", lost) + " in " + Source + ": run export_gate.py first.");
            var report = new StringBuilder(Tag + "\n");
            Put(Source + "New_Gate.fbx", Model, report);
            foreach (string f in new[] { "New_Gate_Trim.png", "New_Gate_Trim_Glow.png" }) Put(Source + f, Pictures + f, report);
            if (AssetImporter.GetAtPath(Model) is ModelImporter m && (m.materialImportMode != ModelImporterMaterialImportMode.None || m.importAnimation || m.isReadable))
            {
                m.materialImportMode = ModelImporterMaterialImportMode.None;
                m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = m.isReadable = false;
                m.animationType = ModelImporterAnimationType.None;
                m.SaveAndReimport();
            }
            Paint();
            BuildPieces(report);
            string wrong = Swap(true, report);
            if (wrong != null) return Log("the gates aren't changed: " + wrong);
            Rows(true);
            Music(true, report);
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Mesh>().Where(x => !x.name.Contains("Piece"))) report.AppendLine($"  {mesh.name}: {mesh.triangles.Length / 3} triangles");
            return Log(report.ToString());
        }

        /// <summary>The pumpkin gates again. Returns the report.</summary>
        public static string Off()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Drop) == null) return Log("the pumpkin gates are still on.");
            var report = new StringBuilder(Tag + " off:\n");
            string wrong = Swap(false, report);
            if (wrong != null) return Log("nothing changed: " + wrong);
            Rows(false);
            Music(false, report);
            return Log(report.ToString());
        }

        // The small picture's material: gold, green, bronze, and the lanterns' glass, which shines on its own.
        private static void Paint()
        {
            foreach (string f in new[] { "New_Gate_Trim.png", "New_Gate_Trim_Glow.png" })
                if (AssetImporter.GetAtPath(Pictures + f) is TextureImporter t && (t.mipmapEnabled || t.textureCompression != TextureImporterCompression.Uncompressed || t.wrapMode != TextureWrapMode.Clamp))
                {
                    t.mipmapEnabled = false;
                    t.textureCompression = TextureImporterCompression.Uncompressed;
                    t.wrapMode = TextureWrapMode.Clamp;
                    t.SaveAndReimport();
                }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Trim);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(Shader.Find("Universal Render Pipeline/Lit")), Trim);
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(Pictures + "New_Gate_Trim.png");
            mat.SetTexture("_BaseMap", picture);
            mat.SetTexture("_MainTex", picture);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Pictures + "New_Gate_Trim_Glow.png"));
            mat.SetColor("_EmissionColor", Color.white * Glow);
            // (With the flag at None, URP takes the keyword off again.)
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.EnableKeyword("_EMISSION");
            mat.SetFloat("_Smoothness", 0.25f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
        }

        // What flies when the metal part breaks: the old arch's broken prefab (its FSMs: a sound, then every piece shrinks away),
        // with the metal part's nine pieces and sounds.
        private static void BuildPieces(StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Drop) == null) AssetDatabase.CopyAsset(OldDrop, Drop);
            var lines = File.ReadAllLines(Pieces).Where(l => l.Trim().Length > 0).Select(l => l.Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray()).ToArray();
            var materials = new[] { Load<Material>(Iron), Load<Material>(Trim) };
            var root = PrefabUtility.LoadPrefabContents(Drop);
            try
            {
                foreach (var extra in root.transform.Cast<Transform>().Skip(lines.Length).ToList()) UnityEngine.Object.DestroyImmediate(extra.gameObject);
                for (int i = 0; i < lines.Length; i++)
                {
                    var part = root.transform.GetChild(i);
                    var n = lines[i];
                    part.name = "Metal_Piece_" + i;
                    part.localPosition = new Vector3(n[0], n[1], n[2]);
                    part.localRotation = Quaternion.identity;
                    part.GetComponent<MeshFilter>().sharedMesh = MeshOf("New_Gate_Metal_Piece_" + i);
                    part.GetComponent<MeshRenderer>().sharedMaterials = materials;
                    var box = part.GetComponent<BoxCollider>();
                    box.center = Vector3.zero;
                    box.size = new Vector3(n[3], n[4], n[5]) * 0.94f;
                    var body = part.GetComponent<Rigidbody>();
                    body.mass = PieceMass;
                    body.linearDamping = 0.1f;
                    body.angularDamping = 0.3f;
                }
                if (root.GetComponent<GateBurst>() == null) root.AddComponent<GateBurst>();
                PrefabUtility.SaveAsPrefabAsset(root, Drop);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            string text = File.ReadAllText(Drop), was = text;
            foreach (var (old, now) in Sounds) text = text.Replace(Guid(old), Guid(now));
            if (text != was)
            {
                File.WriteAllText(Drop, text);
                AssetDatabase.ImportAsset(Drop, ImportAssetOptions.ForceUpdate);
            }
            report.AppendLine("  " + Drop);
        }

        // Christmas switches the gates' snow on, Halloween off.
        private static void Rows(bool on)
        {
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            int had = pack.swaps.RemoveAll(r => r.note == Note);
            if (on)
                for (int i = 0; i < 4; i++)
                    pack.swaps.Add(new ThemeSwap
                    {
                        asset = Load<GameObject>(Rooftop), path = $"Stone_Pumpkin_Gate.00{i}/Round_Gate.00{i}/Gate Snow", component = "GameObject", property = "m_IsActive",
                        kind = ThemeValueKind.Active, halloweenFloat = 0f, themeFloat = 1f, note = Note,
                    });
            else if (had == 0) return;
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssetIfDirty(pack);
        }

        // The music pumpkin's place in both whack stages: only in the open scene; the user saves it.
        private static void Music(bool on, StringBuilder report)
        {
            int moved = 0, right = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t.name != MusicPlace || !t.gameObject.scene.IsValid() || t.parent == null || !MusicStages.Contains(t.parent.name)) continue;
                Vector3 from = on ? OldMusic : NewMusic, to = on ? NewMusic : OldMusic;
                if ((t.localPosition - to).sqrMagnitude < 0.0025f) { right++; continue; }
                if ((t.localPosition - from).sqrMagnitude > 0.01f) { report.AppendLine($"  LOOK AT: {t.parent.name}/{MusicPlace} was moved by hand ({t.localPosition}); left as it is."); continue; }
                Undo.RecordObject(t, "Music pumpkin's place");
                t.localPosition = to;
                EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
                moved++;
            }
            report.AppendLine(moved > 0 ? $"  The music pumpkin's place moved in {moved} stages: SAVE THE SCENE."
                : right > 0 ? "  The music pumpkin's place is right." : "  Open 2 Game Scene, run this again and save the scene: the music pumpkin's place moves there.");
        }

        private struct Edit
        {
            public string note, block, old, now;
            public string[] after;
        }

        private static List<Edit> ReadEdits()
        {
            string text = File.ReadAllText(Edits).Replace("\r\n", "\n");
            string trim = "{fileID: 2100000, guid: " + Guid(Trim) + ", type: 2}", xmas = ThemeMenu.Current == ThemeMenu.Pack(ThemeState.Christmas).themeName ? "1" : "0";
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(Load<GameObject>(Drop), out string dropGuid, out long dropId)) throw new InvalidOperationException("no " + Drop);
            text = text.Replace("{mat:trim}", trim).Replace("{mat:snow}", Snow).Replace("{xmas}", xmas).Replace("{drop}", "{fileID: " + dropId + ", guid: " + dropGuid + ",\n            type: 3}");
            foreach (string mesh in new[] { "New_Gate_Metal", "New_Gate_Snow", "New_Gate" }) text = text.Replace("{mesh:" + mesh + "}", Id(mesh));
            var list = new List<Edit>();
            foreach (string part in text.Split(new[] { "\n## " }, StringSplitOptions.None).Skip(1))
            {
                int line = part.IndexOf("\n@", StringComparison.Ordinal), open = part.IndexOf("\n<<<<\n", StringComparison.Ordinal), mid = part.IndexOf("\n====\n", StringComparison.Ordinal), close = part.LastIndexOf("\n>>>>", StringComparison.Ordinal);
                string where = part.Substring(line + 2, open - line - 2);
                int bar = where.IndexOf('|');
                list.Add(new Edit
                {
                    note = part[..line], block = where[..bar], after = where[(bar + 1)..].Replace("\\n", "\n").Split('|').Where(a => a.Length > 0).ToArray(),
                    old = part.Substring(open + 6, mid - open - 6), now = part.Substring(mid + 6, close - mid - 6),
                });
            }
            return list;
        }

        // In the file itself, so nothing else in it is written again and Off gives back the same file. If one place isn't as
        // expected, nothing is written. Returns what is wrong, null if all went well.
        private static string Swap(bool on, StringBuilder report)
        {
            string raw = File.ReadAllText(Rooftop), text = raw.Replace("\r\n", "\n");
            foreach (var e in ReadEdits())
            {
                if (e.block == "+")
                {
                    // New parts, before the part whose first line is e.old. Off takes them out by their ids.
                    var heads = e.now.Split('\n').Where(l => l.StartsWith("--- !u!")).ToList();
                    int there = heads.Count(h => text.Contains(h + "\n"));
                    if (there != 0 && there != heads.Count) return $"{e.note}: only {there} of {heads.Count} new parts are there.";
                    if (on && there == 0)
                    {
                        int at = text.IndexOf(e.old, StringComparison.Ordinal);
                        if (at < 0) return e.note + ": its place isn't found.";
                        text = text.Insert(at, e.now);
                    }
                    else if (!on && there > 0)
                        foreach (string h in heads)
                        {
                            int at = text.IndexOf(h + "\n", StringComparison.Ordinal), stop = text.IndexOf("\n--- ", at, StringComparison.Ordinal);
                            text = stop < 0 ? text[..at] : text.Remove(at, stop + 1 - at);
                        }
                    continue;
                }
                int start = text.IndexOf(" &" + e.block + "\n", StringComparison.Ordinal);
                if (start < 0) return $"{e.note}: no part {e.block}.";
                int end = text.IndexOf("\n--- ", start, StringComparison.Ordinal);
                if (end < 0) end = text.Length - 1;
                int from = start;
                foreach (string a in e.after)
                {
                    from = text.IndexOf(a, from, StringComparison.Ordinal);
                    if (from < 0 || from > end) return $"{e.note}: '{a.Trim()}' isn't found.";
                    from += a.Length;
                }
                string part = text.Substring(from, end + 1 - from);
                int old = part.IndexOf(e.old, StringComparison.Ordinal), now = part.IndexOf(e.now, StringComparison.Ordinal);
                // (One text can hold the other: then the longer one says which state it is in. Else the nearer one counts.)
                bool isOn = e.now.Contains(e.old) ? now >= 0 : e.old.Contains(e.now) ? old < 0 : now >= 0 && (old < 0 || now < old);
                if (isOn == on) { if (isOn || old >= 0) continue; }
                int spot = isOn ? now : old;
                if (spot < 0) return $"{e.note}: not as expected. Was it changed by hand?";
                text = text[..(from + spot)] + (on ? e.now : e.old) + text[(from + spot + (isOn ? e.now : e.old).Length)..];
            }
            if (raw.Contains("\r\n")) text = text.Replace("\n", "\r\n");
            if (text == raw) return null;
            File.WriteAllText(Rooftop, text);
            AssetDatabase.ImportAsset(Rooftop, ImportAssetOptions.ForceUpdate);
            report.AppendLine("  " + Rooftop);
            return null;
        }

        // A file in another's place: its .meta (so everything that uses it) stays.
        private static void Put(string from, string to, StringBuilder report)
        {
            if (File.Exists(to) && File.ReadAllBytes(from).SequenceEqual(File.ReadAllBytes(to))) return;
            File.Copy(from, to, true);
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceUpdate);
            report.AppendLine("  " + to);
        }

        private static Mesh MeshOf(string mesh) => AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Mesh>().FirstOrDefault(x => x.name == mesh) ?? throw new InvalidOperationException("no " + mesh + " in " + Model);

        private static string Id(string mesh)
        {
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(MeshOf(mesh), out string guid, out long id)) throw new InvalidOperationException("no " + mesh + " in " + Model);
            return "{fileID: " + id + ", guid: " + guid + ", type: 3}";
        }

        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("no " + path);

        private static string Guid(string path) => AssetDatabase.AssetPathToGUID(path) is { Length: 32 } g ? g : throw new InvalidOperationException("no " + path);

        private static string Log(string text)
        {
            Debug.Log(text.StartsWith(Tag) ? text : Tag + " " + text);
            return text;
        }
    }
}
