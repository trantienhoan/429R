using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The castle skulls (plan/art/Skulls/README.md, Step 4A of plan/game/429-Hunt-Plan-Final.md, 2026-12-28): the magic
    /// hats' two skulls, the loose skulls, the skull candles, the enemies' and pumpkins' masks, the PlayGround's giant and
    /// mini skull and the pieces they break into wear the new models (Tools/Art/Castle_Skulls).
    /// Tools > 429 Game > Art > Castle Skulls: a dry run that changes nothing, one item per group, all of them, and the way
    /// back. Only the mesh and the materials of the parts listed below change; colliders, FSMs, places, children and what is
    /// on or off stay, and so do the old models. A part that comes from another prefab is changed there, one that comes from
    /// a model file gets an override here. What each part wore before is written down the first time in
    /// Tools/Art/Castle_Skulls/old_looks.json (never written over), and Back To The Old Skulls puts it back from there. Safe
    /// to run again.
    /// </summary>
    public static class CastleSkullMenu
    {
        private const string Menu = "Tools/429 Game/Art/Castle Skulls/", Tag = "[Castle Skulls] ";
        private const string ModelPath = "Assets/Models/Castle_Skulls/Castle_Skulls.fbx", Textures = "Assets/M_Textures/Castle_Skulls/", Materials = "Assets/Materials/Castle_Skulls/";
        private const string MaterialName = "Castle_Skulls_Mat", Albedo = "Castle_Skulls", GlowMap = "Castle_Skulls_Glow";
        private const float Glow = 1.2f;
        private const string RecordPath = "Tools/Art/Castle_Skulls/old_looks.json";
        private const string P = "Assets/Prefabs/", Breakable = P + "Items/Breakable/", Broken = P + "Items/Broken_Stuffs/", Light = P + "Light/";
        private const string Enemies = P + "Enemies/", Smarter = P + "Enemies/Enemies_Smarter/", Field = P + "PlayGround/";
        private const string FieldBase = P + "Bases/Play_Ground_Z.prefab", SkullDoors = P + "Player/Door_1-4_Set.prefab";

        // The materials the old skulls wear: anything else on one of them is somebody's own choice, and stays.
        private static readonly string[] OldMaterials = { "Bedroom_Set_1_Mat", "Wood_Furniture_Mat" };

        private const string Hats = "1 Magic Hats", Loose = "2 Loose Skulls", Candles = "3 Candle Skulls", Purple = "3b Purple Candles (dormant)";
        private const string Masks = "4 Enemy Masks", Playground = "5 Playground", Pieces = "6 Break Pieces", WeaponPieces = "6b Hammer And Skull Gun Break Pieces";
        private const string EyesItem = "5b Playground Eyes (violet or slime)";
        private static readonly string[] Groups = { Hats, Loose, Candles, Purple, Masks, Playground, Pieces, WeaponPieces };

        // ---- Every part: the prefab, the way to it from the prefab's root, the old mesh and the new one ----
        // (The prefab a part comes from stands before the ones that only show it.)

        private readonly struct Row
        {
            public readonly string group, prefab, path, old, now;

            public Row(string group, string prefab, string path, string old, string now)
            {
                this.group = group;
                this.prefab = prefab;
                this.path = path;
                this.old = old;
                this.now = "Castle_Skull_" + now;
            }

            public string Where => Path.GetFileNameWithoutExtension(prefab) + (path.Length > 0 ? " / " + path.Substring(path.LastIndexOf('/') + 1) : "");
        }

        private static IEnumerable<Row> Rows()
        {
            yield return new Row(Hats, Breakable + "Skull_Stuffs.prefab", "", "Skull_Blue", "Stuffs");
            yield return new Row(Hats, Breakable + "Skull_Chaos.prefab", "", "Skull", "Chaos");

            yield return new Row(Loose, Breakable + "Skull_2.prefab", "", "Skull_2", "Chip");
            yield return new Row(Loose, Breakable + "Skull_3.prefab", "", "Skull_3", "Grump");
            yield return new Row(Loose, FieldBase, "Bedroom_Models/Skull_2_10/Look (editor only)/Skull_2_10", "Skull_2", "Chip");

            yield return new Row(Candles, Light + "Skull_And_Candle.prefab", "", "Skull_and_Candle", "Candle");
            foreach (string door in Doors()) yield return new Row(Candles, SkullDoors, door, "Skull_and_Candle", "Candle");

            yield return new Row(Purple, Light + "Skull_Candle_Purple.prefab", "", "Skull_and_Candle", "Curse");
            yield return new Row(Purple, Light + "Skull_Candle_Purple_Big.prefab", "", "Skull_and_Candle_2", "Curse_Big");

            const string bee = "Bee_Models/bee_smol_armature/Root/Spine/Head/", roach = "Cockroach_Models/Cockroach_Smol_Armature/Root/Spine/";
            const string butt = "Spider_Models/Spider_Armature/Root/Butt/Skull", pumpkin = "Jiggle/pumpkin_6/";
            yield return new Row(Masks, Smarter + "Bee_Boss.prefab", "Jiggle/" + bee + "Skull_Mask_Boss", "Skull_Mask.000", "Mask_000");
            yield return new Row(Masks, Smarter + "Bee_Boss_PumpkinButt.prefab", "Jiggle/" + bee + "Skull_Mask_Boss", "Skull_Mask.000", "Mask_000");
            yield return new Row(Masks, Smarter + "Bee_Boss_PumpkinButt.prefab", "Jiggle/" + bee + "Skull_Mask.000", "Skull_Mask.000", "Mask_000");
            yield return new Row(Masks, Smarter + "Cockroach_Boss.prefab", "Jiggle/" + roach + "Head/Skull_Mask_Boss", "Skull_Mask.000", "Mask_000");
            yield return new Row(Masks, Smarter + "Cockroach_Boss_PumpkinButt.prefab", "Jiggle/" + roach + "Head/Skull_Mask_Boss", "Skull_Mask.000", "Mask_000");
            yield return new Row(Masks, Smarter + "Cockroach_Boss_PumpkinButt.prefab", "Jiggle/" + roach + "Head/Skull_Mask.000", "Skull_Mask.000", "Mask_000");
            yield return new Row(Masks, Smarter + "Cockroach_Giant.prefab", "Jiggle/" + roach + "Head/Skull_Mask_Boss", "Skull_Mask.000", "Mask_000");
            yield return new Row(Masks, Enemies + "TheBee 1.prefab", bee + "Skull_Mask.000", "Skull_Mask.000", "Mask_000");
            yield return new Row(Masks, Enemies + "TheCockroach 1.prefab", roach + "Head/Skull_Mask.000", "Skull_Mask.000", "Mask_000");
            yield return new Row(Masks, Enemies + "TheCockroach.prefab", roach + "Skull_Mask.000", "Skull_Mask.000", "Mask_000");
            // (Skull_Mask.001 is the same shape as .000, point for point: one new mesh for both.)
            yield return new Row(Masks, Breakable + "Pumpkin_6.prefab", pumpkin + "Skull_Mask.001", "Skull_Mask.001", "Mask_000");
            yield return new Row(Masks, Breakable + "Pumpkin_6_Chaos.prefab", pumpkin + "Skull_Mask.001", "Skull_Mask.001", "Mask_000");
            yield return new Row(Masks, Breakable + "Pumpkin_6 1.prefab", pumpkin + "Skull_Mask.002", "Skull_Mask.002", "Mask_002");
            yield return new Row(Masks, Breakable + "Pumpkin_6 2.prefab", pumpkin + "Skull_Mask.003", "Skull_Mask.003", "Mask_003");
            yield return new Row(Masks, Smarter + "Spider_Boss_PumpkinButt.prefab", "Jiggle/" + butt, "Skull", "Neutral");
            yield return new Row(Masks, Enemies + "TheSpider.prefab", butt, "Skull", "Neutral");
            yield return new Row(Masks, Enemies + "TheSpider 1.prefab", butt, "Skull", "Neutral");
            yield return new Row(Masks, Enemies + "Spider White.prefab", butt, "Skull", "Neutral");

            yield return new Row(Playground, Field + "Giant_Skull.prefab", "", "Giant_Skull", "Giant");
            yield return new Row(Playground, Field + "Skull_Mini.prefab", "", "Giant_Skull_Mini", "Mini");
            yield return new Row(Playground, FieldBase, "PlayGround_Phase_1/Giant_Skull_Pos/Giant_Skull", "Giant_Skull", "Giant");

            foreach (string n in Five()) yield return new Row(Pieces, Broken + "Skull_drop.prefab", "Skull_drop." + n, "Skull_drop." + n, "Drop_" + n);
            foreach (string candle in new[] { "Skull_And_Candle", "Skull_Candle_Purple", "Skull_Candle_Purple_Big" })
                foreach (string n in Five()) yield return new Row(Pieces, Light + candle + ".prefab", "Skull_drop/Skull_drop." + n, "Skull_drop." + n, "Drop_" + n);
            foreach (string door in Doors())
                foreach (string n in Five()) yield return new Row(Pieces, SkullDoors, door + "/Skull_drop/Skull_drop." + n, "Skull_drop." + n, "Drop_" + n);

            foreach (string copy in new[] { "", " (1)" })
                foreach (string n in Five()) yield return new Row(WeaponPieces, Broken + "Hammer_Skull_drop.prefab", "Skull_drop." + n + copy, "Skull_drop." + n, "Drop_" + n);
            foreach (string n in Five()) yield return new Row(WeaponPieces, P + "Weapon/Boong_Gun.prefab", "Skull_drop/Skull_drop." + n, "Skull_drop." + n, "Drop_" + n);
        }

        private static IEnumerable<string> Five() => Enumerable.Range(0, 5).Select(i => "00" + i);
        private static IEnumerable<string> Doors() => Enumerable.Range(1, 4).Select(i => $"Door_{i}_Frame/Door_{i}_Frame_Armature/Bone/Skull_And_Candle");

        // ---- The size each new one must have in Unity (validate.py): anything else was brought in turned or scaled ----

        private static readonly Dictionary<string, (Vector3 min, Vector3 max)> Sizes = new()
        {
            ["Stuffs"] = (new(-.1175f, -.0454f, -.1340f), new(.1450f, .2066f, .1340f)),
            ["Chaos"] = (new(-.1175f, -.0454f, -.1340f), new(.1450f, .2066f, .1340f)),
            ["Chip"] = (new(-.2113f, -.0618f, -.1700f), new(.1737f, .2502f, .1700f)),
            ["Grump"] = (new(-.2123f, -.0659f, -.2125f), new(.2377f, .2841f, .2125f)),
            ["Candle"] = (new(-.1269f, -.0454f, -.1410f), new(.1545f, .3847f, .1422f)),
            ["Curse"] = (new(-.1269f, -.0454f, -.1410f), new(.1545f, .3847f, .1422f)),
            ["Curse_Big"] = (new(-.1269f, -.0454f, -.1410f), new(.1545f, .3729f, .1422f)),
            ["Neutral"] = (new(-.1335f, -.0454f, -.1310f), new(.1610f, .2006f, .1310f)),
            ["Mask_000"] = (new(-.0429f, -.0340f, -.2525f), new(.1665f, .2171f, .2525f)),
            ["Mask_002"] = (new(-.0429f, -.0340f, -.2525f), new(.1665f, .2171f, .0060f)),
            ["Mask_003"] = (new(-.0428f, -.0340f, -.0441f), new(.1665f, .2171f, .2525f)),
            ["Giant"] = (new(-.8450f, -.0500f, -.9530f), new(.8450f, 1.1965f, .7750f)),
            ["Mini"] = (new(-.2999f, -.0177f, -.3382f), new(.2999f, .4246f, .2750f)),
            ["Drop_000"] = (new(-.0889f, -.1242f, -.1775f), new(.0980f, .1826f, .1279f)),
            ["Drop_001"] = (new(-.1219f, -.1226f, -.1287f), new(.1366f, .1451f, .0823f)),
            ["Drop_002"] = (new(-.1375f, -.0828f, -.1246f), new(.1309f, .1194f, .1672f)),
            ["Drop_003"] = (new(-.1364f, -.1491f, -.0993f), new(.1698f, .0795f, .1505f)),
            ["Drop_004"] = (new(-.0272f, -.0838f, -.0806f), new(.1165f, .1095f, .1087f)),
        };

        [Serializable]
        private class Look
        {
            public string prefab, path, mesh;
            public string[] materials;
        }

        [Serializable]
        private class Record
        {
            public List<Look> looks = new();
        }

        // ---- The menu ----

        [MenuItem(Menu + "What Would Change (dry run)", false, 0)]
        public static void DryRunMenu() => Say(DryRun());

        [MenuItem(Menu + Hats, false, 20)]
        public static void HatsMenu() => Say(PutIn(Hats));

        [MenuItem(Menu + Loose, false, 21)]
        public static void LooseMenu() => Say(PutIn(Loose));

        [MenuItem(Menu + Candles, false, 22)]
        public static void CandlesMenu() => Say(PutIn(Candles));

        [MenuItem(Menu + Purple, false, 23)]
        public static void PurpleMenu() => Say(PutIn(Purple));

        [MenuItem(Menu + Masks, false, 24)]
        public static void MasksMenu() => Say(PutIn(Masks));

        [MenuItem(Menu + Playground, false, 25)]
        public static void PlaygroundMenu() => Say(PutIn(Playground));

        [MenuItem(Menu + EyesItem, false, 26)]
        public static void EyesMenu() => Say(PlaygroundEyes());

        [MenuItem(Menu + Pieces, false, 27)]
        public static void PiecesMenu() => Say(PutIn(Pieces));

        [MenuItem(Menu + WeaponPieces, false, 28)]
        public static void WeaponPiecesMenu() => Say(PutIn(WeaponPieces));

        [MenuItem(Menu + "Put All In", false, 40)]
        public static void PutAllInMenu() => Say(PutAllIn());

        [MenuItem(Menu + "Back To The Old Skulls", false, 60)]
        public static void BackMenu() => Say(Back());

        private static void Say(string report) => Debug.Log(Tag + report);

        /// <summary>Every group, one after the other (a group that fails leaves the others to be done).</summary>
        public static string PutAllIn() => PutIn(Groups);

        // ---- What a part wears now ----

        private enum State { Old, New, Inherited, Missing, Unknown }

        private static State StateOf(Row row, GameObject root, HashSet<Mesh> meshes, out MeshFilter filter, out MeshRenderer look, out string why)
        {
            filter = null;
            look = null;
            why = "";
            var part = root == null ? null : row.path.Length == 0 ? root.transform : root.transform.Find(row.path);
            if (part == null || !part.TryGetComponent(out filter) || !part.TryGetComponent(out look))
            {
                why = root == null ? "no such prefab" : part == null ? "no such part" : "no mesh on it";
                return State.Missing;
            }
            var mesh = filter.sharedMesh;
            var worn = look.sharedMaterials;
            if (mesh != null && meshes.Contains(mesh))
            {
                if (mesh.name == row.now && worn.Length == mesh.subMeshCount && worn[0] != null && worn[0].name == MaterialName) return State.New;
                why = $"wears {mesh.name} with {Names(worn)}, not {row.now} with {MaterialName}";
                return State.Unknown;
            }
            if (mesh == null || mesh.name != row.old || !AssetDatabase.GetAssetPath(mesh).StartsWith("Assets/Models/"))
            {
                why = $"wears {(mesh != null ? mesh.name : "no mesh")}, not {row.old}";
                return State.Unknown;
            }
            if (worn.Length != mesh.subMeshCount || worn[0] == null || !OldMaterials.Contains(worn[0].name))
            {
                why = "wears its own material: " + Names(worn);
                return State.Unknown;
            }
            // From another prefab, nothing of its own here: that prefab's to change, this one follows.
            var source = PrefabUtility.GetCorrespondingObjectFromSource(filter);
            string from = source != null ? AssetDatabase.GetAssetPath(source) : "";
            if (from.EndsWith(".prefab") && !Overridden(filter, "m_Mesh") && !Overridden(look, "m_Materials"))
            {
                why = "comes from " + Path.GetFileNameWithoutExtension(from);
                return State.Inherited;
            }
            return State.Old;
        }

        private static bool Overridden(Component on, string property) => new SerializedObject(on).FindProperty(property) is { prefabOverride: true };
        private static string Names(IEnumerable<Material> materials) => string.Join(" + ", materials.Select(m => m != null ? m.name : "nothing"));

        // ---- Look first ----

        /// <summary>What each group would do, and whether the new models came in the right way. Changes nothing.</summary>
        public static string DryRun()
        {
            var report = new StringBuilder("What would change (nothing has):\n");
            var meshes = NewMeshes(out string problem);
            if (problem.Length > 0) report.AppendLine("  LOOK AT: " + problem);
            else report.AppendLine($"  The models are in: {meshes.Count}, all the right size.");
            foreach (string file in new[] { Albedo, GlowMap })
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + file + ".png") == null) report.AppendLine($"  LOOK AT: no {Textures}{file}.png");
            var set = new HashSet<Mesh>(meshes.Values);
            var kept = ReadRecord();
            foreach (string group in Groups)
            {
                var rows = Rows().Where(r => r.group == group).ToList();
                var states = new Dictionary<State, int>();
                var lines = new List<string>();
                foreach (var row in rows)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(row.prefab);
                    var state = StateOf(row, asset, set, out _, out _, out string why);
                    states[state] = states.GetValueOrDefault(state) + 1;
                    string says = state switch
                    {
                        State.Old => $"{row.old} -> {row.now}",
                        State.New => $"{row.now} is in",
                        State.Inherited => $"follows ({why})",
                        _ => "LOOK AT: " + why,
                    };
                    lines.Add($"      {row.Where}: {says}{(IsKept(kept, row) ? " (old look written down)" : "")}");
                }
                report.AppendLine($"  {group}: {rows.Count} parts, {Count(State.Old)} to change, {Count(State.Inherited)} follow, {Count(State.New)} in already, {Count(State.Missing)} missing, {Count(State.Unknown)} left alone");
                foreach (string line in lines) report.AppendLine(line);

                int Count(State s) => states.GetValueOrDefault(s);
            }
            return report.ToString();
        }

        // ---- In ----

        public static string PutIn(params string[] groups)
        {
            string busy = Busy();
            if (busy != null) return busy;
            var meshes = NewMeshes(out string problem);
            if (problem.Length > 0) return problem + " Nothing changed.";
            SetTextures();
            var skin = Material();
            if (skin.GetTexture("_BaseMap") == null) return $"{MaterialName} has no picture: is {Textures}{Albedo}.png there? Nothing changed.";
            var set = new HashSet<Mesh>(meshes.Values);
            var record = ReadRecord();
            var report = new StringBuilder();
            foreach (string group in groups)
            {
                try { report.AppendLine(PutGroup(group, meshes, set, skin, record)); }
                catch (Exception e)
                {
                    report.AppendLine($"{group}: STOPPED: {e.Message}");
                    Debug.LogException(e);
                }
            }
            AssetDatabase.SaveAssets();
            return report.ToString().TrimEnd();
        }

        private static string PutGroup(string group, Dictionary<string, Mesh> meshes, HashSet<Mesh> set, Material skin, Record record)
        {
            var rows = Rows().Where(r => r.group == group).ToList();
            var notes = new List<string>();
            int changed = 0;
            foreach (string path in rows.Select(r => r.prefab).Distinct())
            {
                var mine = rows.Where(r => r.prefab == path).ToList();
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null)
                {
                    notes.Add($"no {path}");
                    continue;
                }
                // (Nothing to do in it: not opened, not saved.)
                if (mine.All(r => StateOf(r, asset, set, out _, out _, out _) != State.Old)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int here = 0;
                    foreach (var row in mine)
                    {
                        if (StateOf(row, root, set, out var filter, out var look, out _) != State.Old) continue;
                        // What it wore: written down once, and kept.
                        if (!IsKept(record, row))
                        {
                            record.looks.Add(new Look { prefab = row.prefab, path = row.path, mesh = IdOf(filter.sharedMesh), materials = look.sharedMaterials.Select(IdOf).ToArray() });
                            WriteRecord(record);
                        }
                        // (The PlayGround's two have a second slot, their eyes: it keeps what it has.)
                        var worn = look.sharedMaterials;
                        worn[0] = skin;
                        Wear(filter, look, meshes[row.now], worn);
                        if (group == Hats) Face(filter, Vector3.right);
                        here++;
                    }
                    if (here > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                        if (saved) changed += here;
                        else notes.Add($"{path} was NOT saved");
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            // Read back from the prefabs themselves.
            int now = 0;
            foreach (var row in rows)
            {
                var state = StateOf(row, AssetDatabase.LoadAssetAtPath<GameObject>(row.prefab), set, out _, out _, out string why);
                if (state == State.New) now++;
                else if (state == State.Missing) notes.Add($"MISSING {row.Where} ({why})");
                else if (state == State.Unknown) notes.Add($"left alone {row.Where} ({why})");
                else notes.Add($"STILL OLD {row.Where}{(why.Length > 0 ? " (" + why + ")" : "")}");
            }
            return $"{group}: {now} of {rows.Count} wear the new skull ({changed} changed now){(notes.Count > 0 ? ". LOOK AT: " + string.Join("; ", notes) : "")}.";
        }

        // The two under the hats end their spin with their face (+X) to the player (Skull Reveal's Front).
        private static void Face(Component on, Vector3 front)
        {
            if (!on.TryGetComponent(out Game.Rooms.SkullReveal reveal)) return;
            var so = new SerializedObject(reveal);
            so.FindProperty("front").vector3Value = front;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Wear(MeshFilter filter, MeshRenderer look, Mesh mesh, Material[] materials)
        {
            filter.sharedMesh = mesh;
            look.sharedMaterials = materials;
            foreach (var c in new Component[] { filter, look })
                if (PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }

        // ---- The PlayGround skulls' eyes: the slime's own glow (what they always had), or the violet of the concept ----

        public static string PlaygroundEyes()
        {
            string busy = Busy();
            if (busy != null) return busy;
            var meshes = NewMeshes(out string problem);
            if (problem.Length > 0) return problem + " Nothing changed.";
            var set = new HashSet<Mesh>(meshes.Values);
            var skin = Material();
            var record = ReadRecord();
            var notes = new List<string>();
            foreach (var row in Rows().Where(r => r.group == Playground && r.path.Length == 0))
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(row.prefab) == null) continue;
                var root = PrefabUtility.LoadPrefabContents(row.prefab);
                try
                {
                    if (StateOf(row, root, set, out var filter, out var look, out _) != State.New)
                    {
                        notes.Add(row.Where + " hasn't the new skull yet (run " + Playground + ")");
                        continue;
                    }
                    var kept = record.looks.FirstOrDefault(l => l.prefab == row.prefab && l.path == row.path);
                    var slime = kept != null && kept.materials.Length > 1 ? At<Material>(kept.materials[1]) : null;
                    var worn = look.sharedMaterials;
                    bool violet = worn[1] != skin;
                    if (!violet && slime == null)
                    {
                        notes.Add(row.Where + ": its slime isn't written down");
                        continue;
                    }
                    worn[1] = violet ? skin : slime;
                    Wear(filter, look, filter.sharedMesh, worn);
                    PrefabUtility.SaveAsPrefabAsset(root, row.prefab);
                    notes.Add($"{row.Where}: {(violet ? "violet" : slime.name)}");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            return "Playground eyes: " + string.Join(", ", notes) + ".";
        }

        // ---- Back ----

        public static string Back()
        {
            string busy = Busy();
            if (busy != null) return busy;
            var record = ReadRecord();
            if (record.looks.Count == 0) return "Nothing written down in " + RecordPath + ".";
            var notes = new List<string>();
            int changed = 0, already = 0;
            foreach (var group in record.looks.GroupBy(l => l.prefab))
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(group.Key) == null)
                {
                    notes.Add("no " + group.Key);
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(group.Key);
                try
                {
                    int here = 0;
                    foreach (var look in group)
                    {
                        string where = Path.GetFileNameWithoutExtension(group.Key) + " / " + look.path;
                        var part = look.path.Length == 0 ? root.transform : root.transform.Find(look.path);
                        if (part == null || !part.TryGetComponent(out MeshFilter filter) || !part.TryGetComponent(out MeshRenderer renderer))
                        {
                            notes.Add(where + " isn't where it was");
                            continue;
                        }
                        var mesh = At<Mesh>(look.mesh);
                        var materials = look.materials.Select(At<Material>).ToArray();
                        if (mesh == null || materials.Any(m => m == null))
                        {
                            notes.Add(where + ": its old model or material is gone");
                            continue;
                        }
                        if (filter.sharedMesh == mesh && renderer.sharedMaterials.SequenceEqual(materials))
                        {
                            already++;
                            continue;
                        }
                        // (Something else on it by now, put there by hand or by another menu: that stays.)
                        if (AssetDatabase.GetAssetPath(filter.sharedMesh) != ModelPath)
                        {
                            notes.Add($"{where} wears {(filter.sharedMesh != null ? filter.sharedMesh.name : "no mesh")}: left alone");
                            continue;
                        }
                        Wear(filter, renderer, mesh, materials);
                        Forget(filter, renderer);
                        Face(filter, Vector3.zero);
                        here++;
                    }
                    if (here > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, group.Key, out bool saved);
                        if (saved) changed += here;
                        else notes.Add($"{group.Key} was NOT saved");
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            return $"Back: {changed} of {record.looks.Count} parts have the old skull again, {already} had it{(notes.Count > 0 ? ". LOOK AT: " + string.Join("; ", notes) : "")}.";
        }

        // A part of a model file that looks like the model again needs no override: it goes, as before the new skulls.
        private static void Forget(MeshFilter filter, MeshRenderer look)
        {
            var from = PrefabUtility.GetCorrespondingObjectFromSource(filter);
            var fromLook = PrefabUtility.GetCorrespondingObjectFromSource(look);
            if (from == null || fromLook == null) return;
            if (from.sharedMesh == filter.sharedMesh) Clear(filter, "m_Mesh");
            if (fromLook.sharedMaterials.SequenceEqual(look.sharedMaterials)) Clear(look, "m_Materials");

            static void Clear(Component on, string property)
            {
                var so = new SerializedObject(on);
                if (so.FindProperty(property) is { prefabOverride: true } p) PrefabUtility.RevertPropertyOverride(p, InteractionMode.AutomatedAction);
            }
        }

        // ---- The new ones: models, pictures, material ----

        private static string Busy() =>
            EditorApplication.isPlayingOrWillChangePlaymode ? "Stop Play first. Nothing changed."
            : EditorApplication.isCompiling ? "Unity is compiling: wait for it. Nothing changed."
            : PrefabStageUtility.GetCurrentPrefabStage() != null ? "A prefab is open in Prefab Mode: close it first. Nothing changed."
            : null;

        private static Dictionary<string, Mesh> NewMeshes(out string problem)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
            var wrong = new List<string>();
            foreach (var (name, (min, max)) in Sizes)
            {
                if (!meshes.TryGetValue("Castle_Skull_" + name, out var mesh)) wrong.Add("no Castle_Skull_" + name);
                else if (Vector3.Distance(mesh.bounds.min, min) > 0.004f || Vector3.Distance(mesh.bounds.max, max) > 0.004f)
                    wrong.Add($"{mesh.name} is {mesh.bounds.min.ToString("F4")} to {mesh.bounds.max.ToString("F4")}, not {min.ToString("F4")} to {max.ToString("F4")}");
                else if (mesh.subMeshCount != (name is "Giant" or "Mini" ? 2 : 1)) wrong.Add($"{mesh.name} has {mesh.subMeshCount} slots");
            }
            problem = wrong.Count > 0 ? $"{ModelPath}: {string.Join("; ", wrong)}." : "";
            return meshes;
        }

        private static void SetTextures()
        {
            foreach (string file in new[] { Albedo, GlowMap })
            {
                if (AssetImporter.GetAtPath(Textures + file + ".png") is not TextureImporter importer) continue;
                var android = importer.GetPlatformTextureSettings("Android");
                // (512 on Android too, not half like the barrels': it's one small picture for the whole family.)
                if (importer.mipmapEnabled && importer.maxTextureSize == 512 && importer.anisoLevel == 2 && android.overridden && android.maxTextureSize == 512 && android.format == TextureImporterFormat.ASTC_6x6) continue;
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 512;
                importer.anisoLevel = 2;
                android.overridden = true;
                android.maxTextureSize = 512;
                android.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
        }

        private static Material Material()
        {
            string path = Materials + MaterialName + ".mat";
            var made = AssetDatabase.LoadAssetAtPath<Material>(path);
            // (There already: its numbers are the user's to change.)
            if (made != null) return made;
            Directory.CreateDirectory(Materials);
            made = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = MaterialName, enableInstancing = true };
            made.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + Albedo + ".png"));
            made.SetFloat("_Smoothness", 0.22f);
            made.SetFloat("_Metallic", 0f);
            made.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + GlowMap + ".png"));
            made.SetColor("_EmissionColor", new Color(Glow, Glow, Glow, 1f));
            made.EnableKeyword("_EMISSION");
            made.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(made, path);
            return made;
        }

        // ---- Written down ----

        private static bool IsKept(Record record, Row row) => record.looks.Any(l => l.prefab == row.prefab && l.path == row.path);
        private static Record ReadRecord() => File.Exists(RecordPath) ? JsonUtility.FromJson<Record>(File.ReadAllText(RecordPath)) : new Record();

        private static void WriteRecord(Record record)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RecordPath));
            File.WriteAllText(RecordPath, JsonUtility.ToJson(record, true));
        }

        private static string IdOf(UnityEngine.Object thing) =>
            thing != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(thing, out string guid, out long id) ? guid + ":" + id : "";

        private static T At<T>(string id) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(id)) return null;
            var bits = id.Split(':');
            long file = long.Parse(bits[1]);
            return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(bits[0])).OfType<T>()
                .FirstOrDefault(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out _, out long other) && other == file);
        }
    }
}
