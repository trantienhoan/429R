using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Enemies;
using Game.Themes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 9 Present Boxes (user, 2026-12-08: "change all the candy wood box
    /// to [the] empty_box thing but use new x-mas presents box model, use the same flying to Player's face function";
    /// Christmas only, the candy box only, the paper boxes' roll). Run on Halloween; safe to run again.
    /// - The candy wood box (Prefabs/BedRoom/Wood_Box: 3 candies + a weapon) wears a red present with a gold ribbon and
    ///   bow at Christmas (Themes/Christmas/Models/Present_Box.fbx, made by Exports/Xmas/tools/xmas_present.py), the
    ///   same size, so its collider and everything else stay as they are.
    /// - It breaks in two, like the paper boxes (user, 2026-12-08: "them boxes x-mas break and drop like lego, check
    ///   Empty_Box model. Let them be top and down part"): in Wood_Box_Drop, the lid panel (.001) wears the lid with
    ///   its bow and the bottom panel (.006) the open base (Present_Box_Pieces.fbx: Present_Piece_001 / _006), their
    ///   colliders refitted (same padding); the other 16 wood pieces are off at Christmas. The candy spots stay.
    ///   The box and pieces come from the user's Exports/Xmas/Present_Box.blend: after an edit there, export again
    ///   and run this menu again (on Halloween) so the colliders follow.
    /// - It gets the paper boxes' Box Bomb (fly at the face and go off): a copy of Paper_Box_1's, with Chance 0 (on
    ///   Halloween it never arms and takes itself off at once) and, as a Christmas row, Paper_Box_1's Chance (0.15).
    ///   Max Awake, Rest and Check Every are shared by every armed box, so they're copied too.
    /// - Random colours (user, 2026-12-08: "add random colors like the rooftop gifts"): Present_Box.fbx has 5 looks
    ///   (red + gold, the rows' own, then green, blue, gold, white). A ThemeRandomLook on the box picks one as it appears,
    ///   and one on Wood_Box_Drop gives the pieces the look of the box that broke there. On Halloween they show the wood
    ///   meshes, so the picker does nothing.
    /// - Both wear Xmas_Present_Mat: the palette with the paper boxes' faint self-light (its own colours as the glow
    ///   map), so the bomb's orange warning pulse shows on the paper as it does on the paper boxes.
    /// The weapon box (Wood_Box_Weapon_Main) and its pieces (Wood_Box_Weapon_Drop) aren't touched.
    /// </summary>
    public static class ThemePresentBoxMenu
    {
        private const string Tag = "[Present Boxes]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/9 Present Boxes";
        private const string Note = "Present Boxes";
        public const string Box = "Assets/Prefabs/BedRoom/Wood_Box.prefab";
        public const string Drop = "Assets/Prefabs/Items/Broken_Stuffs/Wood_Box_Drop.prefab";
        private const string WoodModel = "Assets/Models/Livingroom_Stuffs/Wood_Box.fbx";
        private const string BombSource = "Assets/Prefabs/Items/Breakable/Paper_Box_1.prefab";
        private const string BoxFbx = ChristmasThemeSetup.ModelsFolder + "/Present_Box.fbx";
        private const string PiecesFbx = ChristmasThemeSetup.ModelsFolder + "/Present_Box_Pieces.fbx";
        private const string BoxMeshName = "Present_Box";
        private const string PiecePrefix = "Wood_Box_Drop.";   // Wood_Box_Drop.000 .. .017
        private const string PieceMeshPrefix = "Present_Piece_"; // Present_Piece_001 (the lid) and _006 (the base)
        public const string PresentMatPath = ChristmasThemeSetup.MaterialsFolder + "/Xmas_Present_Mat.mat";

        [MenuItem(MenuPath, false, 48)]
        private static void RunMenu() => Run();

        public static string Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            if (ThemeMenu.Current != ThemeState.Halloween) return Log("switch to Halloween first (Theme > Halloween): the rows record the wood box as Halloween.");
            var report = new StringBuilder($"{Tag}\n");
            var box = AssetDatabase.LoadAssetAtPath<GameObject>(Box);
            var drop = AssetDatabase.LoadAssetAtPath<GameObject>(Drop);
            var bombSource = AssetDatabase.LoadAssetAtPath<GameObject>(BombSource);
            if (box == null || drop == null || bombSource == null) return Log($"missing {Box}, {Drop} or {BombSource}.");
            var sourceBomb = bombSource.GetComponent<BoxBomb>();
            if (sourceBomb == null) return Log($"{BombSource} has no Box Bomb (Tools > 429 Game > Enemies > Set Up Box Bombs).");
            foreach (var source in new[] { box, drop })
                foreach (var mf in source.GetComponentsInChildren<MeshFilter>(true))
                {
                    string at = mf.sharedMesh != null ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "";
                    if (at.StartsWith("Assets/Themes/")) return Log($"{source.name} wears a theme mesh ({at}): switch to Halloween first.");
                }

            // 1. The models and the material.
            ChristmasThemeSetup.PrepareImports(report);
            var boxMeshes = AssetDatabase.LoadAllAssetsAtPath(BoxFbx).OfType<Mesh>().ToDictionary(m => m.name);
            var pieces = AssetDatabase.LoadAllAssetsAtPath(PiecesFbx).OfType<Mesh>().ToDictionary(m => m.name);
            if (!boxMeshes.TryGetValue(BoxMeshName, out var present) || pieces.Count == 0)
                return Log($"missing {BoxFbx} or {PiecesFbx}: run blender -b --factory-startup --python Exports/Xmas/tools/xmas_present.py");
            // The looks: "" (the rows' own, red) first, then the others by name ("_Blue", "_Gold" ...).
            var suffixes = new List<string> { "" };
            suffixes.AddRange(boxMeshes.Keys.Where(n => n.StartsWith(BoxMeshName) && n != BoxMeshName)
                .Select(n => n.Substring(BoxMeshName.Length)).OrderBy(n => n));
            var boxLooks = suffixes.Select(x => boxMeshes[BoxMeshName + x]).ToArray();
            report.AppendLine($"  looks: {string.Join(", ", boxLooks.Select(m => m.name))}");
            if (present.subMeshCount != 2) report.AppendLine($"  note: {BoxMeshName} has {present.subMeshCount} parts (2 expected: paper, ribbon)");
            var mat = PresentMaterial(report);

            // 2. The Box Bomb on the wood box: Chance 0 on Halloween.
            float chance = new SerializedObject(sourceBomb).FindProperty("chance").floatValue;
            AddBomb(sourceBomb, report);
            AddLooks(boxLooks, suffixes, pieces, report);

            // 3. The rows.
            var boxSpecs = new List<ThemeSwap>();
            var woodMesh = AssetDatabase.LoadAllAssetsAtPath(WoodModel).OfType<Mesh>().ToList();
            var boxFilter = box.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => woodMesh.Contains(f.sharedMesh));
            if (boxFilter == null) return Log($"{Box}: no part shows {WoodModel}.");
            string boxPart = ThemeMenu.PathOf(boxFilter.transform, box.transform);
            boxSpecs.Add(Spec(boxPart, "MeshFilter", "m_Mesh", ThemeValueKind.Object, present, 0f, Note + ": the present"));
            var boxRenderer = boxFilter.GetComponent<MeshRenderer>();
            for (int i = 0; i < boxRenderer.sharedMaterials.Length; i++)
                boxSpecs.Add(Spec(boxPart, "Renderer", $"m_Materials.Array.data[{i}]", ThemeValueKind.Object, mat, 0f, Note + ": the present"));
            boxSpecs.Add(Spec("", "BoxBomb", "chance", ThemeValueKind.Float, null, chance, Note + ": flies at the face (the paper boxes' roll)"));

            var dropSpecs = new List<ThemeSwap>();
            int matched = 0, off = 0;
            foreach (var mf in drop.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !mf.name.StartsWith(PiecePrefix)) continue;
                string meshName = PieceMeshPrefix + mf.name.Substring(PiecePrefix.Length);
                string part = ThemeMenu.PathOf(mf.transform, drop.transform);
                string note = Note + ": piece " + mf.name;
                if (!pieces.TryGetValue(meshName, out var twin))
                {
                    // Not one of the present's pieces: off at Christmas (the present breaks in two).
                    dropSpecs.Add(Spec(part, "GameObject", "m_IsActive", ThemeValueKind.Active, null, 0f, note + " off (the present breaks in two)"));
                    off++;
                    continue;
                }
                matched++;
                dropSpecs.Add(Spec(part, "MeshFilter", "m_Mesh", ThemeValueKind.Object, twin, 0f, note));
                var r = mf.GetComponent<MeshRenderer>();
                if (r != null)
                    for (int i = 0; i < r.sharedMaterials.Length; i++)
                        dropSpecs.Add(Spec(part, "Renderer", $"m_Materials.Array.data[{i}]", ThemeValueKind.Object, mat, 0f, note));
                // The collider was fitted to the wood piece: refit it to the present's piece (same padding).
                if (mf.TryGetComponent(out BoxCollider col))
                {
                    Bounds hb = mf.sharedMesh.bounds, xb = twin.bounds;
                    var c = xb.center + (col.center - hb.center);
                    var s = Vector3.Max(xb.size + (col.size - hb.size), Vector3.one * 0.01f);
                    for (int a = 0; a < 3; a++)
                    {
                        string ax = "xyz"[a].ToString();
                        if (Mathf.Abs(c[a] - col.center[a]) > 1e-4f) dropSpecs.Add(Spec(part, "BoxCollider", "m_Center." + ax, ThemeValueKind.Float, null, c[a], note + " collider"));
                        if (Mathf.Abs(s[a] - col.size[a]) > 1e-4f) dropSpecs.Add(Spec(part, "BoxCollider", "m_Size." + ax, ThemeValueKind.Float, null, s[a], note + " collider"));
                    }
                }
            }
            report.AppendLine($"  Wood_Box_Drop: {matched} pieces wear the present, {off} are off at Christmas.");
            if (matched * suffixes.Count != pieces.Count)
                report.AppendLine($"  note: {PiecesFbx} has {pieces.Count} meshes, {matched * suffixes.Count} matched a wood piece.");

            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var want = new HashSet<string>(boxSpecs.Select(s => Key(box, s)).Concat(dropSpecs.Select(s => Key(drop, s))));
            var old = pack.swaps.Where(r => r.note != null && r.note.StartsWith(Note) && !want.Contains(Key(r.asset, r))).ToList();
            if (old.Count > 0) report.AppendLine($"  {ThemeMenu.RemoveRows(pack, old)} old rows dropped.");
            ThemeMenu.SetRows(pack, Box, boxSpecs);
            ThemeMenu.SetRows(pack, Drop, dropSpecs);
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  rows: {boxSpecs.Count} on Wood_Box, {dropSpecs.Count} on Wood_Box_Drop. Christmas chance {chance:0.##}.");
            report.AppendLine($"  The Christmas pack has {pack.swaps.Count} rows now. Theme > Christmas puts them on.");
            Debug.Log(report.ToString());
            return report.ToString();
        }

        /// <summary>
        /// Xmas_Present_Mat: Xmas_Palette_Mat with the paper boxes' kind of glow: its own colours as the glow map, times
        /// the furniture atlas's faint glow colour. The Box Bomb's warning pulse lerps that colour to orange.
        /// </summary>
        private static Material PresentMaterial(StringBuilder report)
        {
            // Read only (1 Snowballs makes and owns it).
            var palette = AssetDatabase.LoadAssetAtPath<Material>(ChristmasThemeSetup.PaletteMatPath);
            if (palette == null) palette = ChristmasThemeSetup.PaletteMaterial();
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(ChristmasThemeSetup.AtlasMatPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PresentMatPath);
            bool create = mat == null;
            if (create) mat = new Material(palette) { name = "Xmas_Present_Mat" };
            else mat.CopyPropertiesFromMaterial(palette);
            var colours = AssetDatabase.LoadAssetAtPath<Texture2D>(ChristmasThemeSetup.PalettePng);
            mat.SetTexture("_EmissionMap", colours);
            var glow = atlas != null && atlas.HasProperty("_EmissionColor") ? atlas.GetColor("_EmissionColor") : new Color(0.13f, 0.13f, 0.13f, 1f);
            mat.SetColor("_EmissionColor", glow);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (create)
            {
                AssetDatabase.CreateAsset(mat, PresentMatPath);
                report.AppendLine($"  {PresentMatPath}: made");
            }
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        // The random looks: a ThemeRandomLook on the box (its mesh part) and on the pieces' root (each piece), every run.
        private static void AddLooks(Mesh[] boxLooks, List<string> suffixes, Dictionary<string, Mesh> pieces, StringBuilder report)
        {
            var woodMesh = AssetDatabase.LoadAllAssetsAtPath(WoodModel).OfType<Mesh>().ToList();
            var root = PrefabUtility.LoadPrefabContents(Box);
            try
            {
                var filter = root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => woodMesh.Contains(f.sharedMesh));
                if (filter == null) { report.AppendLine("  Wood_Box: no wood box mesh part: no looks"); return; }
                var picker = root.GetComponent<ThemeRandomLook>();
                if (picker == null) picker = root.AddComponent<ThemeRandomLook>();
                picker.group = "Present";
                picker.matchBroken = false;
                picker.parts = new[] { new ThemeRandomLook.Part { filter = filter, looks = boxLooks } };
                PrefabUtility.SaveAsPrefabAsset(root, Box);
                report.AppendLine($"  Wood_Box: ThemeRandomLook with {boxLooks.Length} looks");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            root = PrefabUtility.LoadPrefabContents(Drop);
            try
            {
                var parts = new List<ThemeRandomLook.Part>();
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.name.StartsWith(PiecePrefix)) continue;
                    string nnn = mf.name.Substring(PiecePrefix.Length);
                    var looks = suffixes.Select(x => pieces.TryGetValue("Present_Piece" + x + "_" + nnn, out var m) ? m : null).ToArray();
                    if (looks.All(m => m == null)) continue; // not a present piece (off at Christmas)
                    if (looks.Any(m => m == null))
                    {
                        report.AppendLine($"  {mf.name}: a look is missing in {PiecesFbx}: left out of the picker");
                        continue;
                    }
                    parts.Add(new ThemeRandomLook.Part { filter = mf, looks = looks });
                }
                var picker = root.GetComponent<ThemeRandomLook>();
                if (picker == null) picker = root.AddComponent<ThemeRandomLook>();
                picker.group = "Present";
                picker.matchBroken = true;
                picker.parts = parts.ToArray();
                PrefabUtility.SaveAsPrefabAsset(root, Drop);
                report.AppendLine($"  Wood_Box_Drop: ThemeRandomLook on {parts.Count} pieces (they take their box's look)");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // Puts a copy of the paper box's Box Bomb on the wood box, with Chance 0 (once; a later run leaves it be).
        private static void AddBomb(BoxBomb source, StringBuilder report)
        {
            var root = PrefabUtility.LoadPrefabContents(Box);
            try
            {
                if (root.GetComponent<BoxBomb>() != null)
                {
                    report.AppendLine("  Wood_Box: has its Box Bomb already (kept)");
                    return;
                }
                if (root.GetComponent<Rigidbody>() == null)
                {
                    report.AppendLine("  Wood_Box: no Rigidbody on the root: no Box Bomb added");
                    return;
                }
                var bomb = root.AddComponent<BoxBomb>();
                EditorUtility.CopySerialized(source, bomb);
                var so = new SerializedObject(bomb);
                so.FindProperty("chance").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, Box);
                report.AppendLine("  Wood_Box: Box Bomb added (a copy of Paper_Box_1's, Chance 0 = never on Halloween)");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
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
